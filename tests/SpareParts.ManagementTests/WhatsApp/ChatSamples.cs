using SpareParts.Domain.Communications;

namespace SpareParts.ManagementTests.WhatsApp;

internal static class ChatSamples
{
    public const string Phone = "+9613884219";

    /// <summary>Local time, as the clock in the shop shows it.</summary>
    public static readonly DateTime Now = new(2026, 12, 16, 15, 0, 0, DateTimeKind.Local);

    public static CommunicationConversationDto Chat(string phone = Phone, string name = "Rami Haddad", string kind = "Customer", int unread = 0)
        => new()
        {
            RecipientPhone = phone,
            RecipientName = name,
            RecipientKind = kind,
            RecipientId = kind == "Manual" ? null : 2,
            LastMessagePreview = "Hello",
            LastDirection = "Inbound",
            LastStatus = "Received",
            LastMessageAt = Utc(Now),
            UnreadCount = unread
        };

    public static CommunicationConversationMessageDto Message(int id, DateTime localTime, bool isInbound = true, string body = "Hello", string? media = null)
        => new()
        {
            Id = id,
            RecipientPhone = Phone,
            Direction = isInbound ? "Inbound" : "Outbound",
            Status = isInbound ? "Received" : "Sent",
            Body = body,
            CreatedAt = Utc(localTime),
            MediaType = media,
            MediaStatus = media == null ? null : "Stored"
        };

    // The API sends UTC times without a mark that says so.
    private static DateTime Utc(DateTime localTime) => DateTime.SpecifyKind(localTime.ToUniversalTime(), DateTimeKind.Unspecified);
}
