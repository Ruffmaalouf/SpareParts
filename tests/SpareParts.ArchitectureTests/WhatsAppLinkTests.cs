using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using SpareParts.Api.Controllers;
using SpareParts.Domain.Communications;
using SpareParts.Infrastructure.Services;

namespace SpareParts.ArchitectureTests;

/// <summary>
/// The linked WhatsApp number, without a database: phone forms, webhook signatures, reading the
/// provider's documented event samples, and what is sent to the provider.
/// </summary>
public class WhatsAppLinkTests
{
    private const string Secret = "whsec_unit_test_only";
    private const string BusinessPhone = "+9613000000";
    private static readonly DateTimeOffset Now = new(2026, 12, 16, 12, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData("03 884 219", "+9613884219")]
    [InlineData("3884219", "+9613884219")]
    [InlineData("+961 03 884 219", "+9613884219")]
    [InlineData("+961 3 884 219", "+9613884219")]
    [InlineData("009613884219", "+9613884219")]
    [InlineData("9613884219", "+9613884219")]
    [InlineData("70 448 906", "+96170448906")]
    [InlineData("70-448906", "+96170448906")]
    [InlineData("+96170448906", "+96170448906")]
    [InlineData("+44 7901 614024", "+447901614024")]
    [InlineData("US.13491208655302741918", "")]
    [InlineData("no phone", "")]
    [InlineData(null, "")]
    public void Every_way_of_writing_a_number_becomes_one_form(string? typed, string expected)
        => Assert.Equal(expected, PhoneNumberNormalizer.Normalize(typed, "961"));

    [Fact]
    public void Without_a_country_code_local_numbers_are_left_as_digits()
        => Assert.Equal("03884219", PhoneNumberNormalizer.Normalize("03 884 219", null));

    [Fact]
    public void Signature_is_accepted_only_for_the_exact_body_secret_and_time()
    {
        var body = Encoding.UTF8.GetBytes("""{"id":"evt_1","type":"x"}""");
        var header = Sign(body, Secret, Now);

        Assert.True(YCloudSignatureVerifier.IsValid(body, header, Secret, Now));
        Assert.True(YCloudSignatureVerifier.IsValid(body, header, Secret, Now.AddMinutes(4)));
        Assert.False(YCloudSignatureVerifier.IsValid(body, header, Secret, Now.AddMinutes(6)));
        Assert.False(YCloudSignatureVerifier.IsValid(body, header, Secret, Now.AddMinutes(-6)));
        Assert.False(YCloudSignatureVerifier.IsValid(body, header, "another secret", Now));
        Assert.False(YCloudSignatureVerifier.IsValid(Encoding.UTF8.GetBytes("{}"), header, Secret, Now));
    }

    [Theory]
    [InlineData("")]
    [InlineData("t=,s=")]
    [InlineData("s=00")]
    [InlineData("t=1765886400")]
    [InlineData("t=99999999999999999999,s=00")]
    [InlineData("t=9223372036854775807,s=00")]
    [InlineData("t=1765886400,t=1765886400,s=00")]
    [InlineData("t=1765886400,s=zzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzz")]
    public void Malformed_signature_headers_are_rejected_without_throwing(string header)
        => Assert.False(YCloudSignatureVerifier.IsValid("{}"u8, header, Secret, Now));

    [Fact]
    public void An_empty_secret_never_validates()
        => Assert.False(YCloudSignatureVerifier.IsValid("{}"u8, Sign("{}"u8.ToArray(), "", Now), "", Now));

    [Fact]
    public void Customer_text_message_is_read()
    {
        var message = Parse("""
            {"id":"evt_1","type":"whatsapp.inbound_message.received","createTime":"2023-02-22T12:00:00.000Z",
             "whatsappInboundMessage":{"id":"63f8","wamid":"wamid.A","from":"+9613884219","fromUserId":"LB.1",
              "customerProfile":{"name":"Joe","username":"@JoeJoe"},"to":"+9613000000",
              "sendTime":"2023-02-22T14:00:00.000+02:00","type":"text","text":{"body":"OK"}}}
            """).Message!;

        Assert.True(message.IsFromCustomer);
        Assert.Equal("wamid.A", message.ProviderMessageId);
        Assert.Equal("+9613884219", message.CustomerPhone);
        Assert.Equal("Joe", message.CustomerName);
        Assert.Equal("OK", message.Body);
        Assert.Equal(WhatsAppMessageStatus.Received, message.Status);
        Assert.Equal(new DateTime(2023, 2, 22, 12, 0, 0, DateTimeKind.Utc), message.SentAtUtc);
        Assert.Null(message.Media);
    }

    [Fact]
    public void Message_sent_from_the_phone_is_read_as_the_shops_own()
    {
        var message = Parse("""
            {"id":"evt_2","type":"whatsapp.smb.message.echoes","createTime":"2026-10-09T08:00:00.000Z",
             "whatsappMessage":{"id":"M","wamid":"wamid.B","from":"+9613000000","to":"+9613884219","type":"text",
              "text":{"body":"Your order is ready for pickup."},"status":"delivered",
              "sendTime":"2026-10-08T12:00:00.000Z"}}
            """).Message!;

        Assert.False(message.IsFromCustomer);
        Assert.Equal("+9613884219", message.CustomerPhone);
        Assert.Equal("+9613000000", message.BusinessPhone);
        Assert.Equal(WhatsAppMessageStatus.Delivered, message.Status);
    }

    [Fact]
    public void History_carries_both_directions_and_progress()
    {
        var fromCustomer = Parse("""
            {"id":"e1","type":"whatsapp.smb.history","phase":1,"progress":40,
             "whatsappInboundMessage":{"wamid":"wamid.C","from":"1","to":"2","type":"text","text":{"body":"hi"}}}
            """);
        var fromShop = Parse("""
            {"id":"e2","type":"whatsapp.smb.history","phase":1,"progress":41,
             "whatsappMessage":{"wamid":"wamid.D","from":"2","to":"1","type":"text","text":{"body":"hello"},"status":"sent"}}
            """);
        var progressOnly = Parse("""{"id":"e3","type":"whatsapp.smb.history","phase":1,"progress":73}""");

        Assert.True(fromCustomer.Message!.IsFromCustomer);
        Assert.Equal(40, fromCustomer.HistoryProgress);
        Assert.False(fromShop.Message!.IsFromCustomer);
        Assert.Null(progressOnly.Message);
        Assert.Equal(73, progressOnly.HistoryProgress);
    }

    [Theory]
    [InlineData("image", """{"link":"https://api.ycloud.com/m/1","caption":"Broken light","mime_type":"image/jpeg"}""", "[Photo] Broken light", true)]
    [InlineData("image", """{"link":"https://api.ycloud.com/m/1","mime_type":"image/jpeg"}""", "[Photo]", true)]
    [InlineData("audio", """{"link":"https://api.ycloud.com/m/1","mime_type":"audio/ogg; codecs=opus"}""", "[Voice note]", true)]
    [InlineData("document", """{"link":"https://api.ycloud.com/m/1","filename":"sample.pdf","caption":"List"}""", "[File] sample.pdf - List", true)]
    [InlineData("image", """{"id":"no-link"}""", "[Photo]", false)]
    [InlineData("location", """{"latitude":1.5,"longitude":103.25,"name":"Zoo"}""", "[Location] Zoo - 1.5, 103.25", false)]
    [InlineData("reaction", """{"emoji":"👍"}""", "[Reaction] 👍", false)]
    [InlineData("button", """{"text":"Learn more"}""", "Learn more", false)]
    [InlineData("interactive", """{"type":"list_reply","list_reply":{"title":"Row 1"}}""", "Row 1", false)]
    [InlineData("contacts", """[{"name":{"formatted_name":"Sami"}}]""", "[Contact] Sami", false)]
    [InlineData("unsupported", """{"type":"poll_update"}""", "[Message type not supported here: open it on the phone]", false)]
    public void Every_message_kind_gets_readable_text(string type, string content, string expectedBody, bool hasMedia)
    {
        var message = Parse(
            """{"id":"e","type":"whatsapp.inbound_message.received","whatsappInboundMessage":{"wamid":"w","from":"1","to":"2","type":"TYPE","TYPE":CONTENT}}"""
                .Replace("TYPE", type)
                .Replace("CONTENT", content)).Message!;

        Assert.Equal(expectedBody, message.Body);
        Assert.Equal(hasMedia, message.Media != null);
    }

    [Fact]
    public void Failed_delivery_update_carries_the_reason_and_the_apps_own_id()
    {
        var update = Parse("""
            {"id":"e","type":"whatsapp.message.updated","whatsappMessage":{"id":"M","wamid":"wamid.E","externalId":"spareparts-42",
             "from":"+9613000000","to":"+9613884219","type":"text","status":"failed","errorCode":"131047",
             "whatsappApiError":{"message":"Re-engagement message","code":"131047",
              "error_data":{"details":"More than 24 hours have passed since the customer last replied."}}}}
            """).StatusUpdate!;

        Assert.Equal(42, update.LocalMessageId);
        Assert.Equal(WhatsAppMessageStatus.Failed, update.Status);
        Assert.Equal("More than 24 hours have passed since the customer last replied.", update.ErrorMessage);
    }

    [Fact]
    public void Unknown_events_are_accepted_and_ignored_and_broken_ones_rejected()
    {
        var unknown = Parse("""{"id":"e","type":"contact.created","contactCreated":{}}""");
        Assert.Null(unknown.Message);
        Assert.Null(unknown.StatusUpdate);
        Assert.Throws<JsonException>(() => Parse("""{"type":"x"}"""));
        Assert.Throws<JsonException>(() => Parse("[]"));
    }

    [Fact]
    public async Task Sending_text_calls_the_provider_once_with_the_linked_number()
    {
        var handler = new RecordingHandler("""{"id":"M","wamid":"wamid.F","status":"accepted"}""");
        var result = await Send(handler, PreparedMessage());

        var request = Assert.Single(handler.Requests);
        Assert.Equal("https://api.ycloud.com/v2/whatsapp/messages/sendDirectly", request.Url);
        Assert.Equal("unit-test-key", request.ApiKey);
        using var body = JsonDocument.Parse(request.Body);
        Assert.Equal(BusinessPhone, body.RootElement.GetProperty("from").GetString());
        Assert.Equal("+9613884219", body.RootElement.GetProperty("to").GetString());
        Assert.Equal("Hello", body.RootElement.GetProperty("text").GetProperty("body").GetString());
        Assert.Equal("spareparts-42", body.RootElement.GetProperty("externalId").GetString());
        Assert.Equal(WhatsAppMessageStatus.Sent, result.Status);
        Assert.Equal("wamid.F", result.ProviderMessageId);
    }

    [Fact]
    public async Task One_photo_is_sent_with_its_text_as_the_caption()
    {
        var handler = new RecordingHandler("""{"id":"MEDIA"}""");
        var message = PreparedMessage();
        message.Attachments.Add(Photo());

        var result = await Send(handler, message);

        Assert.Equal(2, handler.Requests.Count);
        Assert.Equal("https://api.ycloud.com/v2/whatsapp/media/%2B9613000000/upload", handler.Requests[0].Url);
        Assert.Contains($"\"image\":{{\"id\":\"MEDIA\",\"caption\":\"{message.Body}\"}}", handler.Requests[1].Body);
        Assert.Contains("\"externalId\":\"spareparts-", handler.Requests[1].Body);
        Assert.Equal(WhatsAppMessageStatus.Sent, result.Status);
    }

    [Fact]
    public async Task A_photo_without_text_has_no_caption()
    {
        var handler = new RecordingHandler("""{"id":"MEDIA"}""");
        var message = PreparedMessage();
        message.Body = string.Empty;
        message.Attachments.Add(Photo());

        await Send(handler, message);

        Assert.Contains("\"image\":{\"id\":\"MEDIA\"}", handler.Requests[1].Body);
    }

    [Fact]
    public async Task Several_photos_follow_the_text()
    {
        var handler = new RecordingHandler("""{"id":"MEDIA"}""");
        var message = PreparedMessage();
        message.Attachments.AddRange([Photo(), Photo()]);

        var result = await Send(handler, message);

        Assert.Equal(5, handler.Requests.Count);
        Assert.Contains("\"type\":\"text\"", handler.Requests[0].Body);
        Assert.Contains("\"image\":{\"id\":\"MEDIA\"}", handler.Requests[2].Body);
        Assert.Null(result.ErrorMessage);
    }

    [Theory]
    [InlineData(new byte[] { 0xFF, 0xD8, 0xFF, 0xE0 }, "image/jpeg")]
    [InlineData(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D }, "image/png")]
    public void A_chat_photo_gets_the_type_its_content_shows(byte[] content, string expected)
    {
        var photo = Photo(content);
        photo.MimeType = "text/html";

        ChatPhotoValidator.Validate([photo]);

        Assert.Equal(expected, photo.MimeType);
    }

    [Fact]
    public void Chat_photos_whatsapp_would_refuse_are_refused_first()
    {
        var tooLarge = new byte[ChatPhotoValidator.MaxPhotoBytes + 3];
        tooLarge[0] = 0xFF;
        tooLarge[1] = 0xD8;
        tooLarge[2] = 0xFF;

        Assert.Throws<ValidationException>(() => ChatPhotoValidator.Validate([Photo(), Photo()]));
        Assert.Throws<ValidationException>(() => ChatPhotoValidator.Validate([Photo("<html>"u8.ToArray())]));
        Assert.Throws<ValidationException>(() => ChatPhotoValidator.Validate([Photo([])]));
        Assert.Throws<ValidationException>(() => ChatPhotoValidator.Validate([Photo(tooLarge)]));
        Assert.Throws<ValidationException>(
            () => ChatPhotoValidator.Validate([new CommunicationAttachmentDto { Base64Content = "not base64!" }]));
    }

    [Theory]
    [InlineData(null, "[Photo]", "")]
    [InlineData("  ", "[Photo]", "")]
    [InlineData("Four of each", "[Photo] Four of each", "Four of each")]
    public void A_photo_label_gives_its_caption_back(string? caption, string stored, string readBack)
    {
        Assert.Equal(stored, WhatsAppPhotoLabel.Create(caption));
        Assert.Equal(readBack, WhatsAppPhotoLabel.ReadCaption(stored));
    }

    private static CommunicationAttachmentDto Photo(byte[]? content = null) => new()
    {
        FileName = "car.jpg",
        MimeType = "image/jpeg",
        Base64Content = Convert.ToBase64String(content ?? [0xFF, 0xD8, 0xFF, 1])
    };

    [Fact]
    public async Task A_refused_message_is_failed_with_whatsapps_reason()
    {
        var handler = new RecordingHandler(
            """{"error":{"status":400,"code":"X","message":"dev text","whatsappApiError":{"message":"Recipient is not on WhatsApp","code":"131026"}}}""",
            HttpStatusCode.BadRequest);

        var result = await Send(handler, PreparedMessage());

        Assert.Equal(WhatsAppMessageStatus.Failed, result.Status);
        Assert.Equal("Recipient is not on WhatsApp", result.ErrorMessage);
    }

    [Fact]
    public async Task A_number_without_a_country_code_is_never_sent()
    {
        var handler = new RecordingHandler("{}");
        var message = PreparedMessage();
        message.RecipientPhone = "03884219";

        var result = await Send(handler, message);

        Assert.Empty(handler.Requests);
        Assert.Equal(WhatsAppMessageStatus.Failed, result.Status);
    }

    [Fact]
    public async Task Webhook_does_not_exist_until_a_number_is_linked()
        => Assert.IsType<NotFoundResult>(await CallWebhook(new CommunicationOptions { Provider = "Webhook" }, "{}", null));

    [Theory]
    [InlineData(null)]
    [InlineData("t=1765886400,s=00")]
    public async Task Webhook_rejects_calls_that_are_not_signed(string? header)
        => Assert.IsType<UnauthorizedResult>(await CallWebhook(LinkedOptions(), "{}", header));

    [Fact]
    public async Task Webhook_rejects_a_signed_call_that_is_not_json()
    {
        var header = Sign("nope"u8.ToArray(), Secret, DateTimeOffset.UtcNow);
        Assert.IsType<BadRequestResult>(await CallWebhook(LinkedOptions(), "nope", header));
    }

    [Theory]
    [InlineData("", Secret, BusinessPhone, 1)]
    [InlineData("key", "", BusinessPhone, 1)]
    [InlineData("key", Secret, "", 1)]
    [InlineData("key", Secret, BusinessPhone, 0)]
    public void A_half_filled_link_stays_off(string apiKey, string secret, string phone, int tenantId)
    {
        var options = LinkedOptions();
        options.YCloud = new YCloudOptions { ApiKey = apiKey, WebhookSecret = secret, BusinessPhone = phone, TenantId = tenantId };
        Assert.False(options.HasYCloud);
    }

    private static WhatsAppWebhookEvent Parse(string json) => YCloudWebhookParser.Parse(Encoding.UTF8.GetBytes(json));

    private static string Sign(byte[] body, string secret, DateTimeOffset at)
    {
        var timestamp = at.ToUnixTimeSeconds().ToString();
        var signed = Encoding.UTF8.GetBytes(timestamp + ".").Concat(body).ToArray();
        return $"t={timestamp},s={Convert.ToHexString(HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), signed)).ToLowerInvariant()}";
    }

    private static CommunicationOptions LinkedOptions() => new()
    {
        Provider = CommunicationOptions.YCloudProvider,
        DefaultCountryCode = "961",
        YCloud = new YCloudOptions
        {
            ApiKey = "unit-test-key",
            WebhookSecret = Secret,
            BusinessPhone = BusinessPhone,
            TenantId = 1
        }
    };

    private static CommunicationPreparedMessage PreparedMessage() => new()
    {
        MessageId = 42,
        Channel = "WhatsApp",
        RecipientPhone = "+9613884219",
        Body = "Hello"
    };

    private static Task<CommunicationDeliveryResult> Send(HttpMessageHandler handler, CommunicationPreparedMessage message)
        => new YCloudCommunicationDeliveryClient(new HttpClient(handler), LinkedOptions())
            .SendAsync(message, CancellationToken.None);

    private static async Task<IActionResult> CallWebhook(CommunicationOptions options, string body, string? header)
    {
        // No database is reachable from here: a call that got past the checks would throw.
        var controller = new WhatsAppWebhookController(
            new WhatsAppSyncService(null!, options),
            new WhatsAppMediaService(new HttpClient(), null!, options),
            options,
            NullLogger<WhatsAppWebhookController>.Instance)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
        };
        controller.Request.Body = new MemoryStream(Encoding.UTF8.GetBytes(body));
        if (header != null)
        {
            controller.Request.Headers[YCloudSignatureVerifier.HeaderName] = header;
        }

        return await controller.Receive(CancellationToken.None);
    }
}
