using System.Globalization;
using System.Text.Json;

namespace SpareParts.Infrastructure.Services;

/// <summary>Translates YCloud webhook events into the app's own message model.</summary>
public static class YCloudWebhookParser
{
    public const string LocalMessageIdPrefix = "spareparts-";

    private const string InboundReceived = "whatsapp.inbound_message.received";
    private const string PhoneSentEcho = "whatsapp.smb.message.echoes";
    private const string PhoneSentCreated = "whatsapp.smb.message.created";
    private const string History = "whatsapp.smb.history";
    private const string MessageUpdated = "whatsapp.message.updated";

    /// <exception cref="JsonException">The body is not a valid event.</exception>
    public static WhatsAppWebhookEvent Parse(ReadOnlyMemory<byte> body)
    {
        using var document = JsonDocument.Parse(body);
        var root = document.RootElement;
        var id = GetString(root, "id");
        var type = GetString(root, "type");
        if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(type))
        {
            throw new JsonException("The event has no id or type.");
        }

        var inbound = GetObject(root, "whatsappInboundMessage");
        var outbound = GetObject(root, "whatsappMessage");
        var fallbackTime = ParseTime(GetString(root, "createTime")) ?? DateTime.UtcNow;

        return new WhatsAppWebhookEvent
        {
            Id = id,
            Type = type,
            Message = type switch
            {
                InboundReceived when inbound is { } message => ReadInbound(message, fallbackTime),
                PhoneSentEcho or PhoneSentCreated when outbound is { } message => ReadOutbound(message, fallbackTime),
                History when inbound is { } message => ReadInbound(message, fallbackTime),
                History when outbound is { } message => ReadOutbound(message, fallbackTime),
                _ => null
            },
            StatusUpdate = type == MessageUpdated && outbound is { } updated ? ReadStatus(updated) : null,
            IsHistory = type == History,
            HistoryProgress = type == History && GetNumber(root, "progress") is { } progress ? (int)progress : null
        };
    }

    private static WhatsAppSyncedMessage? ReadInbound(JsonElement message, DateTime fallbackTime)
    {
        var messageId = ReadMessageId(message);
        if (messageId == null)
        {
            return null;
        }

        var profile = GetObject(message, "customerProfile");
        return new WhatsAppSyncedMessage
        {
            ProviderMessageId = messageId,
            IsFromCustomer = true,
            BusinessPhone = GetString(message, "to"),
            CustomerPhone = GetString(message, "from"),
            CustomerUserId = GetString(message, "fromUserId"),
            CustomerName = ReadProfileName(profile),
            Body = ReadBody(message),
            Status = WhatsAppMessageStatus.Received,
            ProviderStatus = GetString(message, "status"),
            SentAtUtc = ParseTime(GetString(message, "sendTime")) ?? fallbackTime,
            Media = ReadMedia(message)
        };
    }

    private static WhatsAppSyncedMessage? ReadOutbound(JsonElement message, DateTime fallbackTime)
    {
        var messageId = ReadMessageId(message);
        if (messageId == null)
        {
            return null;
        }

        var providerStatus = GetString(message, "status");
        return new WhatsAppSyncedMessage
        {
            ProviderMessageId = messageId,
            IsFromCustomer = false,
            BusinessPhone = GetString(message, "from"),
            CustomerPhone = GetString(message, "to"),
            CustomerUserId = GetString(message, "toUserId"),
            CustomerName = ReadProfileName(GetObject(message, "customerProfile")),
            Body = ReadBody(message),
            Status = WhatsAppMessageStatus.FromProvider(providerStatus),
            ProviderStatus = providerStatus,
            SentAtUtc = ParseTime(GetString(message, "sendTime"))
                ?? ParseTime(GetString(message, "createTime"))
                ?? fallbackTime,
            Media = ReadMedia(message)
        };
    }

    private static WhatsAppStatusUpdate? ReadStatus(JsonElement message)
    {
        var providerStatus = GetString(message, "status");
        if (string.IsNullOrWhiteSpace(providerStatus)
            || string.Equals(providerStatus, "accepted", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        return new WhatsAppStatusUpdate
        {
            ProviderMessageId = ReadMessageId(message),
            LocalMessageId = ReadLocalMessageId(GetString(message, "externalId")),
            BusinessPhone = GetString(message, "from"),
            Status = WhatsAppMessageStatus.FromProvider(providerStatus),
            ProviderStatus = providerStatus,
            ErrorMessage = ReadErrorMessage(message)
        };
    }

    /// <summary>WhatsApp's id is preferred: it is the same in live, phone-sent and history events.</summary>
    internal static string? ReadMessageId(JsonElement message)
    {
        var wamid = GetString(message, "wamid");
        return string.IsNullOrWhiteSpace(wamid) ? NullIfBlank(GetString(message, "id")) : wamid;
    }

    internal static string? ReadErrorMessage(JsonElement element)
    {
        if (GetObject(element, "whatsappApiError") is { } apiError)
        {
            var details = GetObject(apiError, "error_data") is { } data ? GetString(data, "details") : null;
            var apiMessage = NullIfBlank(details) ?? NullIfBlank(GetString(apiError, "message"));
            if (apiMessage != null)
            {
                return apiMessage;
            }
        }

        return NullIfBlank(GetString(element, "errorMessage"))
            ?? NullIfBlank(GetString(element, "message"))
            ?? NullIfBlank(GetString(element, "errorCode"));
    }

    private static int? ReadLocalMessageId(string? externalId)
        => externalId != null
           && externalId.StartsWith(LocalMessageIdPrefix, StringComparison.Ordinal)
           && int.TryParse(externalId[LocalMessageIdPrefix.Length..], NumberStyles.None, CultureInfo.InvariantCulture, out var id)
            ? id
            : null;

    private static string ReadBody(JsonElement message)
    {
        var type = GetString(message, "type") ?? string.Empty;
        var content = GetObject(message, type);
        var text = type switch
        {
            "text" => Read(content, "body"),
            "image" => WhatsAppPhotoLabel.Create(Read(content, "caption")),
            "video" => Label("Video", Read(content, "caption")),
            "audio" => "[Voice note]",
            "sticker" => "[Sticker]",
            "document" => Label("File", Join(Read(content, "filename"), Read(content, "caption"))),
            "location" => Label("Location", ReadLocation(content)),
            "contacts" => Label("Contact", ReadContactName(message)),
            "reaction" => Label("Reaction", Read(content, "emoji")),
            "button" => Read(content, "text"),
            "interactive" => ReadInteractive(content),
            "template" => Label("Template", Read(content, "name")),
            _ => null
        };

        return NullIfBlank(text) ?? "[Message type not supported here: open it on the phone]";
    }

    private static string? ReadInteractive(JsonElement? content)
    {
        if (content is not { } interactive)
        {
            return null;
        }

        var reply = GetObject(interactive, "list_reply") ?? GetObject(interactive, "button_reply");
        return Read(reply, "title") ?? Read(GetObject(interactive, "body"), "text");
    }

    private static string? ReadLocation(JsonElement? content)
    {
        if (content is not { } location)
        {
            return null;
        }

        var place = Join(GetString(location, "name"), GetString(location, "address"));
        var latitude = GetNumber(location, "latitude");
        var longitude = GetNumber(location, "longitude");
        var position = latitude.HasValue && longitude.HasValue
            ? string.Create(CultureInfo.InvariantCulture, $"{latitude}, {longitude}")
            : null;
        return Join(place, position);
    }

    private static string? ReadContactName(JsonElement message)
    {
        if (!message.TryGetProperty("contacts", out var contacts)
            || contacts.ValueKind != JsonValueKind.Array
            || contacts.GetArrayLength() == 0
            || contacts[0].ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        return Read(GetObject(contacts[0], "name"), "formatted_name");
    }

    private static WhatsAppMediaReference? ReadMedia(JsonElement message)
    {
        var type = GetString(message, "type");
        if (type is not ("image" or "video" or "audio" or "document" or "sticker")
            || GetObject(message, type) is not { } content)
        {
            return null;
        }

        var link = GetString(content, "link");
        return string.IsNullOrWhiteSpace(link)
            ? null
            : new WhatsAppMediaReference(type, link, GetString(content, "mime_type"), GetString(content, "filename"));
    }

    private static string? ReadProfileName(JsonElement? profile)
        => NullIfBlank(Read(profile, "name")) ?? NullIfBlank(Read(profile, "username"));

    private static string Label(string label, string? detail)
        => string.IsNullOrWhiteSpace(detail) ? $"[{label}]" : $"[{label}] {detail.Trim()}";

    private static string? Join(string? first, string? second)
        => NullIfBlank(string.Join(" - ", new[] { first, second }.Where(value => !string.IsNullOrWhiteSpace(value))));

    private static string? NullIfBlank(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value;

    private static DateTime? ParseTime(string? value)
        => DateTimeOffset.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var parsed)
            ? parsed.UtcDateTime
            : null;

    private static string? Read(JsonElement? element, string name)
        => element is { } value ? GetString(value, name) : null;

    internal static string? GetString(JsonElement element, string name)
        => element.ValueKind == JsonValueKind.Object
           && element.TryGetProperty(name, out var value)
           && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;

    private static double? GetNumber(JsonElement element, string name)
        => element.ValueKind == JsonValueKind.Object
           && element.TryGetProperty(name, out var value)
           && value.ValueKind == JsonValueKind.Number
           && value.TryGetDouble(out var number)
            ? number
            : null;

    internal static JsonElement? GetObject(JsonElement element, string name)
        => element.ValueKind == JsonValueKind.Object
           && element.TryGetProperty(name, out var value)
           && value.ValueKind == JsonValueKind.Object
            ? value
            : null;
}
