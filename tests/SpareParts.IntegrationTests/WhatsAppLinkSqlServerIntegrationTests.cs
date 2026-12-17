using System.Net;
using Dapper;
using SpareParts.Domain.Communications;
using SpareParts.Infrastructure.Services;
using Xunit;

namespace SpareParts.IntegrationTests;

/// <summary>
/// The linked WhatsApp number against a real SQL Server: history and live messages land in one
/// conversation, repeats are stored once, shops stay separate, and nothing is sent automatically.
/// No-ops when no test server is available (see <see cref="WhatsAppTestDatabase"/>).
/// </summary>
public class WhatsAppLinkSqlServerIntegrationTests : IAsyncLifetime
{
    private const string Shop = "+9613000000";
    private const string Rami = "+9613884219";
    private static readonly DateTime Noon = new(2026, 12, 16, 12, 0, 0, DateTimeKind.Utc);

    private readonly WhatsAppTestDatabase _database = new();
    private readonly CountingDeliveryClient _delivery = new();

    public Task InitializeAsync() => _database.InitializeAsync();

    public async Task DisposeAsync() => await _database.DisposeAsync();

    [Fact]
    public void History_live_and_phone_sent_messages_form_one_conversation_with_the_saved_customer()
    {
        if (!_database.IsAvailable) return;

        Assert.Equal(WhatsAppSyncOutcome.Stored, Apply(Inbound("w3", "still there?", Noon)));
        Assert.Equal(WhatsAppSyncOutcome.Stored, Apply(Outbound("w2", "yes, 2 left", Noon.AddDays(-90))));
        Assert.Equal(WhatsAppSyncOutcome.Stored, Apply(Inbound("w1", "got a headlight?", Noon.AddDays(-91))));

        var conversation = Assert.Single(Service(1).GetConversations(null, 50));
        Assert.Equal("Rami", conversation.RecipientName);
        Assert.Equal("Customer", conversation.RecipientKind);
        Assert.Equal(3, conversation.MessageCount);
        Assert.Equal("still there?", conversation.LastMessagePreview);

        var thread = Service(1).GetConversationMessages(conversation.RecipientPhone, 50);
        Assert.Equal(["got a headlight?", "yes, 2 left", "still there?"], thread.Select(m => m.Body));
        Assert.Equal(["Inbound", "Outbound", "Inbound"], thread.Select(m => m.Direction));
    }

    [Fact]
    public async Task The_same_message_delivered_many_times_at_once_is_stored_once()
    {
        if (!_database.IsAvailable) return;

        var outcomes = await Task.WhenAll(
            Enumerable.Range(0, 12).Select(_ => Task.Run(() => Apply(Inbound("same", "hi", Noon)))));

        Assert.Equal(1, outcomes.Count(outcome => outcome == WhatsAppSyncOutcome.Stored));
        Assert.Equal(11, outcomes.Count(outcome => outcome == WhatsAppSyncOutcome.Duplicate));
        Assert.Single(Service(1).GetConversationMessages(Rami, 50));
    }

    [Fact]
    public async Task A_reply_typed_to_a_local_number_joins_the_whatsapp_conversation()
    {
        if (!_database.IsAvailable) return;

        Apply(Inbound("w1", "hello", Noon));
        var response = await Service(1).SendAsync(FreeText("03 884 219"), 7, CancellationToken.None);

        Assert.Equal("Sent", response.Status);
        Assert.Equal(1, _delivery.Calls);
        Assert.Equal(2, Assert.Single(Service(1).GetConversations(null, 50)).MessageCount);
    }

    [Fact]
    public void Old_conversations_saved_in_local_format_still_open()
    {
        if (!_database.IsAvailable) return;

        Execute("""
            INSERT INTO dbo.OutboundMessages
                (Channel, RecipientKind, RecipientName, RecipientPhone, TemplateKey, ReferenceType, Body, Status, TenantId)
            VALUES (N'WhatsApp', N'Manual', N'Old', N'03884219', N'FreeText', N'Conversation', N'old text', N'Prepared', 1);
            """);

        Assert.Equal("old text", Assert.Single(Service(1).GetConversationMessages("03884219", 50)).Body);
    }

    [Fact]
    public async Task Automatic_messages_and_other_shops_never_use_the_linked_number()
    {
        if (!_database.IsAvailable) return;

        var automatic = await Service(1).SendAutomatedAsync(FreeText("03 884 219"), 7, CancellationToken.None);
        var otherShop = await Service(2).SendAsync(FreeText("70 448 906"), 7, CancellationToken.None);

        Assert.Equal("Prepared", automatic.Status);
        Assert.Equal("Prepared", otherShop.Status);
        Assert.Equal(0, _delivery.Calls);
    }

    [Fact]
    public void Another_shop_cannot_see_the_conversations_or_the_files()
    {
        if (!_database.IsAvailable) return;

        Apply(Inbound("w1", "[Photo]", Noon, new WhatsAppMediaReference("image", "https://api.ycloud.com/v2/f", "image/jpeg", null)));
        Execute("UPDATE dbo.WhatsAppMedia SET Content = 0x010203, Status = N'Stored';");
        var id = Assert.Single(Service(1).GetConversationMessages(Rami, 50)).Id;

        Assert.Empty(Service(2).GetConversations(null, 50));
        Assert.Empty(Service(2).GetConversationMessages(Rami, 50));
        Assert.Null(Media("x").GetContent(id, tenantId: 2, isSuperAdmin: false));
        Assert.Null(Media("x").GetContent(id, tenantId: 0, isSuperAdmin: false));
        Assert.NotNull(Media("x").GetContent(id, tenantId: 1, isSuperAdmin: false));
    }

    [Fact]
    public void Messages_for_a_different_business_number_are_ignored()
    {
        if (!_database.IsAvailable) return;

        var message = Inbound("w1", "wrong number", Noon, businessPhone: "+9613999999");
        Assert.Equal(WhatsAppSyncOutcome.Ignored, Apply(message));
        Assert.Empty(Service(1).GetConversations(null, 50));
    }

    [Fact]
    public void Delivery_updates_never_go_backwards_and_match_before_the_provider_id_is_known()
    {
        if (!_database.IsAvailable) return;

        Execute("""
            INSERT INTO dbo.OutboundMessages
                (Channel, RecipientKind, RecipientName, RecipientPhone, TemplateKey, ReferenceType, Body, Status, TenantId)
            VALUES (N'WhatsApp', N'Customer', N'Rami', N'+9613884219', N'FreeText', N'Conversation', N'x', N'Sending', 1);
            """);
        var id = Scalar<int>("SELECT MAX(Id) FROM dbo.OutboundMessages;");

        Assert.Equal(WhatsAppSyncOutcome.StatusUpdated, Apply(Status(id, "Failed", "no WhatsApp")));
        Assert.Equal("Failed|no WhatsApp", StatusOf(id));
        Assert.Equal(WhatsAppSyncOutcome.Ignored, Apply(Status(id, "Sent")));
        Assert.Equal(WhatsAppSyncOutcome.StatusUpdated, Apply(Status(id, "Read")));
        Assert.Equal(WhatsAppSyncOutcome.Ignored, Apply(Status(id, "Delivered")));
        Assert.Equal("Read|", StatusOf(id));
    }

    [Fact]
    public void A_customer_without_a_visible_number_is_kept_under_their_whatsapp_id()
    {
        if (!_database.IsAvailable) return;

        Apply(Inbound("w1", "hi", Noon, phone: null, userId: "LB.1349", name: "Nadine"));

        var conversation = Assert.Single(Service(1).GetConversations(null, 50));
        Assert.Equal("Nadine", conversation.RecipientName);
        Assert.Single(Service(1).GetConversationMessages(conversation.RecipientPhone, 50));
    }

    [Fact]
    public async Task Photos_are_downloaded_once_from_the_provider_only()
    {
        if (!_database.IsAvailable) return;

        Apply(Inbound("good", "[Photo]", Noon, new WhatsAppMediaReference("image", "https://api.ycloud.com/v2/f", "image/jpeg", null)));
        Apply(Inbound("evil", "[Photo]", Noon.AddMinutes(1), new WhatsAppMediaReference("image", "https://evil.example/f", "image/jpeg", null)));

        var first = await Media("picture").DownloadPendingAsync(CancellationToken.None);
        var second = await Media("picture").DownloadPendingAsync(CancellationToken.None);

        Assert.Equal(new WhatsAppMediaDownloadResult(1, 1), first);
        Assert.Equal(new WhatsAppMediaDownloadResult(0, 0), second);
        var thread = Service(1).GetConversationMessages(Rami, 50);
        Assert.Equal(["Stored", "Pending"], thread.Select(m => m.MediaStatus));
        Assert.Equal("picture"u8.ToArray(), Media("x").GetContent(thread[0].Id, 1, false)!.Content);
        Assert.Equal(1, Scalar<int>("SELECT Attempts FROM dbo.WhatsAppMedia WHERE Status = N'Pending';"));
    }

    [Fact]
    public void New_messages_are_unread_until_the_chat_is_opened_or_answered_on_the_phone()
    {
        if (!_database.IsAvailable) return;

        Apply(Inbound("w1", "hello", Noon));
        Apply(Inbound("w2", "anyone?", Noon.AddMinutes(1)));
        Assert.Equal(2, Unread());

        var seen = Service(1).GetConversationMessages(Rami, 50)[^1].Id;
        Apply(Inbound("w3", "came in while reading", Noon.AddMinutes(1)));
        Service(2).MarkConversationRead(new MarkConversationReadRequest { Phone = Rami, LastMessageId = int.MaxValue });
        Assert.Equal(3, Unread());
        Service(1).MarkConversationRead(new MarkConversationReadRequest { Phone = "03 884 219", LastMessageId = seen });
        Assert.Equal(1, Unread());

        Apply(Outbound("w4", "yes", Noon.AddMinutes(2)));
        Assert.Equal(0, Unread());
        Apply(Inbound("w5", "thanks", Noon.AddMinutes(3)));
        Assert.Equal(1, Unread());
        Assert.Equal(1, Assert.Single(Service(1).GetConversations("hello", 50)).UnreadCount);
    }

    [Fact]
    public void Imported_history_is_not_unread_and_does_not_hide_a_new_message()
    {
        if (!_database.IsAvailable) return;

        Apply(Inbound("new", "today", Noon));
        Apply(Inbound("old", "last month", Noon.AddDays(-30)), isHistory: true);

        Assert.Equal(1, Unread());
    }

    [Fact]
    public async Task A_photo_sent_from_the_app_is_kept_and_can_be_sent_again_once_when_it_failed()
    {
        if (!_database.IsAvailable) return;

        byte[] picture = [0xFF, 0xD8, 0xFF, 1, 2, 3];
        var request = FreeText("03 884 219");
        request.MessageBody = "Four of each";
        request.Attachments.Add(new CommunicationAttachmentDto { FileName = "w.jpg", Base64Content = Convert.ToBase64String(picture) });
        _delivery.NextStatus = "Failed";
        var sent = await Service(1).SendAsync(request, 7, CancellationToken.None);

        var message = Assert.Single(Service(1).GetConversationMessages(Rami, 50));
        Assert.Equal(("Failed", "[Photo] Four of each", "image", "Stored"),
            (message.Status, message.Body, message.MediaType, message.MediaStatus));
        Assert.Equal(picture, Media("x").GetContent(message.Id, 1, false)!.Content);

        await Assert.ThrowsAsync<ValidationException>(() => Service(2).RetryAsync(sent.MessageId, CancellationToken.None));
        var retried = await Service(1).RetryAsync(sent.MessageId, CancellationToken.None);
        await Assert.ThrowsAsync<ValidationException>(() => Service(1).RetryAsync(sent.MessageId, CancellationToken.None));

        Assert.Equal("Sent", retried.Status);
        Assert.Equal(2, _delivery.Calls);
        Assert.Equal("Four of each", _delivery.LastMessage!.Body);
        Assert.Equal(Convert.ToBase64String(picture), Assert.Single(_delivery.LastMessage.Attachments).Base64Content);
        Assert.Equal("Sent", Assert.Single(Service(1).GetConversationMessages(Rami, 50)).Status);
    }

    [Fact]
    public void The_version_changes_only_when_a_screen_has_something_new()
    {
        if (!_database.IsAvailable) return;

        var versions = new List<string>();
        void Note() => versions.Add(Service(1).GetChatState().Version);

        Note();
        Apply(Inbound("w1", "[Photo]", Noon, new WhatsAppMediaReference("image", "https://api.ycloud.com/v2/f", "image/jpeg", null)));
        Note();
        Execute("UPDATE dbo.WhatsAppMedia SET Content = 0x01, Status = N'Stored';");
        Note();
        Service(1).MarkConversationRead(new MarkConversationReadRequest { Phone = Rami, LastMessageId = 1 });
        Note();
        Execute("UPDATE dbo.OutboundMessages SET Status = N'Read';");
        Note();

        Assert.Equal(5, versions.Distinct().Count());
        Assert.Equal(versions[^1], Service(1).GetChatState().Version);
        Assert.True(Service(1).GetChatState().IsLinked);
        Assert.False(Service(2).GetChatState().IsLinked);
    }

    [Fact]
    public void Two_messages_read_at_the_same_moment_change_the_version()
    {
        if (!_database.IsAvailable) return;

        Apply(Inbound("w1", "One", Noon));
        Apply(Inbound("w2", "Two", Noon.AddMinutes(1)));
        Execute("UPDATE dbo.OutboundMessages SET Status = N'Delivered';");
        var before = Service(1).GetChatState().Version;
        Execute("UPDATE dbo.OutboundMessages SET Status = N'Read';");

        Assert.NotEqual(before, Service(1).GetChatState().Version);
    }

    [Fact]
    public async Task A_reply_from_the_app_stays_with_the_client()
    {
        if (!_database.IsAvailable) return;

        Apply(Inbound("w1", "Hello", Noon));
        var before = Assert.Single(Service(1).GetConversations(null, 50));
        await Service(1).SendAsync(new SendBusinessMessageRequest
        {
            TemplateKey = CommunicationTemplateKey.FreeText,
            RecipientKind = CommunicationRecipientKind.Manual,
            RecipientNameOverride = "Someone",
            RecipientPhoneOverride = Rami,
            MessageBody = "Hi"
        }, 7, CancellationToken.None);

        var after = Assert.Single(Service(1).GetConversations(null, 50));
        Assert.Equal("Customer", after.RecipientKind);
        Assert.Equal(before.RecipientId, after.RecipientId);
        Assert.Equal(before.RecipientName, after.RecipientName);
    }

    private int Unread() => Assert.Single(Service(1).GetConversations(null, 50)).UnreadCount;

    private static CommunicationOptions Options() => new()
    {
        Provider = CommunicationOptions.YCloudProvider,
        DefaultCountryCode = "961",
        YCloud = new YCloudOptions { ApiKey = "test-key", WebhookSecret = "test-secret", BusinessPhone = Shop, TenantId = 1 }
    };

    private CommunicationsService Service(int tenantId)
        => new(_database.Factory, null!, null!, _delivery, new TenantContext { TenantId = tenantId, IsResolved = true }, Options());

    private WhatsAppMediaService Media(string content)
        => new(new HttpClient(new FixedContentHandler(content)), _database.Factory, Options());

    private WhatsAppSyncOutcome Apply(WhatsAppSyncedMessage message, bool isHistory = false)
        => new WhatsAppSyncService(_database.Factory, Options())
            .Apply(new WhatsAppWebhookEvent { Id = Guid.NewGuid().ToString("N"), Type = "test", Message = message, IsHistory = isHistory });

    private WhatsAppSyncOutcome Apply(WhatsAppStatusUpdate update)
        => new WhatsAppSyncService(_database.Factory, Options())
            .Apply(new WhatsAppWebhookEvent { Id = Guid.NewGuid().ToString("N"), Type = "test", StatusUpdate = update });

    private static WhatsAppSyncedMessage Inbound(
        string id, string body, DateTime sentAt, WhatsAppMediaReference? media = null,
        string businessPhone = Shop, string? phone = Rami, string? userId = null, string? name = null)
        => new()
        {
            ProviderMessageId = id, IsFromCustomer = true, BusinessPhone = businessPhone, CustomerPhone = phone,
            CustomerUserId = userId, CustomerName = name, Body = body, Status = "Received", SentAtUtc = sentAt, Media = media
        };

    private static WhatsAppSyncedMessage Outbound(string id, string body, DateTime sentAt)
        => new()
        {
            ProviderMessageId = id, IsFromCustomer = false, BusinessPhone = Shop, CustomerPhone = Rami,
            Body = body, Status = "Read", SentAtUtc = sentAt
        };

    private static WhatsAppStatusUpdate Status(int id, string status, string? error = null)
        => new()
        {
            ProviderMessageId = "wamid.status", LocalMessageId = id, BusinessPhone = Shop, Status = status, ErrorMessage = error
        };

    private static SendBusinessMessageRequest FreeText(string phone) => new()
    {
        Channel = CommunicationChannel.WhatsApp,
        TemplateKey = CommunicationTemplateKey.FreeText,
        RecipientKind = CommunicationRecipientKind.Manual,
        RecipientPhoneOverride = phone,
        MessageBody = "reply"
    };

    private string StatusOf(int id)
        => Scalar<string>($"SELECT Status + N'|' + ISNULL(ErrorMessage, N'') FROM dbo.OutboundMessages WHERE Id = {id};");

    private void Execute(string sql)
    {
        using var connection = _database.Factory.CreateConnection();
        connection.Execute(sql);
    }

    private T Scalar<T>(string sql)
    {
        using var connection = _database.Factory.CreateConnection();
        return connection.ExecuteScalar<T>(sql)!;
    }
}
