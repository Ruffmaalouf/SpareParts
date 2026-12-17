using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using SpareParts.Domain.Communications;

namespace SpareParts.Infrastructure.Services;

/// <summary>Sends messages from the shop's linked WhatsApp number through YCloud.</summary>
public sealed class YCloudCommunicationDeliveryClient : ICommunicationDeliveryClient
{
    private const string ProviderName = CommunicationOptions.YCloudProvider;

    // WhatsApp's own limit; longer texts are sent as a message of their own.
    private const int MaxCaptionLength = 1024;
    private readonly HttpClient _client;
    private readonly YCloudOptions _options;

    public YCloudCommunicationDeliveryClient(HttpClient client, CommunicationOptions options)
    {
        _client = client;
        _options = options.YCloud;
    }

    private string BusinessPhone => PhoneNumberNormalizer.FromInternational(_options.BusinessPhone);

    public async Task<CommunicationDeliveryResult> SendAsync(
        CommunicationPreparedMessage message,
        CancellationToken cancellationToken)
    {
        if (!string.Equals(message.Channel, nameof(CommunicationChannel.WhatsApp), StringComparison.Ordinal))
        {
            return Failure("UnsupportedChannel", "Only WhatsApp messages can be sent from the linked number.");
        }

        if (!message.RecipientPhone.StartsWith('+'))
        {
            return Failure("InvalidPhone", "The phone number needs its country code, for example +961.");
        }

        // One photo travels with its text as the caption, the way the phone sends it.
        if (message.Attachments.Count == 1 && message.Body.Length <= MaxCaptionLength)
        {
            return await SendImageAsync(message, message.Attachments[0], message.Body, trackStatus: true, cancellationToken);
        }

        var text = new Dictionary<string, object?>
        {
            ["type"] = "text",
            ["text"] = new { body = message.Body }
        };
        var result = await PostMessageAsync(message, text, trackStatus: true, cancellationToken);
        if (result.Status != WhatsAppMessageStatus.Sent || message.Attachments.Count == 0)
        {
            return result;
        }

        var failedAttachments = 0;
        foreach (var attachment in message.Attachments)
        {
            var sent = await SendImageAsync(message, attachment, caption: null, trackStatus: false, cancellationToken);
            if (sent.Status != WhatsAppMessageStatus.Sent)
            {
                failedAttachments++;
            }
        }

        if (failedAttachments > 0)
        {
            result.ErrorMessage =
                $"The text was sent, but {failedAttachments} of {message.Attachments.Count} photo(s) were not.";
        }

        return result;
    }

    private async Task<CommunicationDeliveryResult> SendImageAsync(
        CommunicationPreparedMessage message,
        CommunicationAttachmentDto attachment,
        string? caption,
        bool trackStatus,
        CancellationToken cancellationToken)
    {
        var mediaId = await UploadAsync(attachment, cancellationToken);
        if (mediaId == null)
        {
            return Failure("UploadFailed", "The photo could not be sent to WhatsApp. Nothing was sent.");
        }

        var payload = new Dictionary<string, object?>
        {
            ["type"] = "image",
            ["image"] = string.IsNullOrWhiteSpace(caption)
                ? new Dictionary<string, string> { ["id"] = mediaId }
                : new Dictionary<string, string> { ["id"] = mediaId, ["caption"] = caption }
        };
        return await PostMessageAsync(message, payload, trackStatus, cancellationToken);
    }

    private async Task<string?> UploadAsync(CommunicationAttachmentDto attachment, CancellationToken cancellationToken)
    {
        try
        {
            using var file = new ByteArrayContent(Convert.FromBase64String(attachment.Base64Content));
            file.Headers.ContentType = MediaTypeHeaderValue.Parse(attachment.MimeType);
            using var form = new MultipartFormDataContent { { file, "file", attachment.FileName } };
            using var request = CreateRequest($"whatsapp/media/{Uri.EscapeDataString(BusinessPhone)}/upload");
            request.Content = form;
            using var response = await _client.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                return null;
            }

            using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
            return YCloudWebhookParser.GetString(document.RootElement, "id");
        }
        catch (Exception ex) when (
            ex is HttpRequestException or FormatException or JsonException
            || (ex is OperationCanceledException && !cancellationToken.IsCancellationRequested))
        {
            return null;
        }
    }

    private async Task<CommunicationDeliveryResult> PostMessageAsync(
        CommunicationPreparedMessage message,
        Dictionary<string, object?> payload,
        bool trackStatus,
        CancellationToken cancellationToken)
    {
        payload["from"] = BusinessPhone;
        payload["to"] = message.RecipientPhone;
        if (trackStatus && message.MessageId > 0)
        {
            payload["externalId"] = YCloudWebhookParser.LocalMessageIdPrefix + message.MessageId;
        }

        try
        {
            using var request = CreateRequest("whatsapp/messages/sendDirectly");
            request.Content = JsonContent.Create(payload);
            using var response = await _client.SendAsync(request, cancellationToken);
            var rawResponse = await response.Content.ReadAsStringAsync(cancellationToken);
            return response.IsSuccessStatusCode
                ? ReadSuccess(rawResponse)
                : Failure($"{(int)response.StatusCode}", ReadError(rawResponse));
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            // The request may still have reached WhatsApp, so it is never retried automatically.
            return Failure(
                "Timeout",
                "WhatsApp did not answer in time. Check the chat on the phone before sending again.");
        }
        catch (HttpRequestException)
        {
            return Failure(
                "Unreachable",
                "Could not reach the WhatsApp service. The message was not confirmed as sent.");
        }
    }

    private HttpRequestMessage CreateRequest(string path)
    {
        var baseUrl = _options.BaseUrl.TrimEnd('/') + "/";
        var request = new HttpRequestMessage(HttpMethod.Post, new Uri(new Uri(baseUrl), path));
        request.Headers.Add("X-API-Key", _options.ApiKey);
        return request;
    }

    private static CommunicationDeliveryResult ReadSuccess(string rawResponse)
    {
        string? messageId = null;
        string? providerStatus = null;
        try
        {
            using var document = JsonDocument.Parse(rawResponse);
            messageId = YCloudWebhookParser.ReadMessageId(document.RootElement);
            providerStatus = YCloudWebhookParser.GetString(document.RootElement, "status");
        }
        catch (JsonException)
        {
            // Accepted by the provider; later status updates still match through the local message id.
        }

        return new CommunicationDeliveryResult
        {
            Status = WhatsAppMessageStatus.Sent,
            Provider = ProviderName,
            ProviderMessageId = messageId,
            ProviderStatus = providerStatus ?? "accepted",
            SentAt = DateTime.UtcNow
        };
    }

    private static string ReadError(string rawResponse)
    {
        const string fallback = "WhatsApp did not accept the message.";
        try
        {
            using var document = JsonDocument.Parse(rawResponse);
            var error = YCloudWebhookParser.GetObject(document.RootElement, "error") ?? document.RootElement;
            return YCloudWebhookParser.ReadErrorMessage(error) ?? fallback;
        }
        catch (JsonException)
        {
            return fallback;
        }
    }

    private static CommunicationDeliveryResult Failure(string providerStatus, string errorMessage)
        => new()
        {
            Status = WhatsAppMessageStatus.Failed,
            Provider = ProviderName,
            ProviderStatus = providerStatus,
            ErrorMessage = errorMessage
        };
}
