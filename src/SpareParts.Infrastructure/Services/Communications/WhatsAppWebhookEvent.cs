namespace SpareParts.Infrastructure.Services;

/// <summary>One verified provider event. Both payloads are null for events the app does not use.</summary>
public sealed class WhatsAppWebhookEvent
{
    public required string Id { get; init; }
    public required string Type { get; init; }
    public WhatsAppSyncedMessage? Message { get; init; }
    public WhatsAppStatusUpdate? StatusUpdate { get; init; }

    /// <summary>True for messages from before the number was linked.</summary>
    public bool IsHistory { get; init; }

    /// <summary>History import progress from 0 to 100, when the event belongs to the import.</summary>
    public int? HistoryProgress { get; init; }
}
