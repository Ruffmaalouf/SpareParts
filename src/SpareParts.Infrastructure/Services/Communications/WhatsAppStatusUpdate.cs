namespace SpareParts.Infrastructure.Services;

/// <summary>A delivery update (sent, delivered, read, failed) for a message the shop sent.</summary>
public sealed class WhatsAppStatusUpdate
{
    public string? ProviderMessageId { get; init; }

    /// <summary>The app's own message id, echoed back by the provider.</summary>
    public int? LocalMessageId { get; init; }
    public string? BusinessPhone { get; init; }
    public required string Status { get; init; }
    public string? ProviderStatus { get; init; }
    public string? ErrorMessage { get; init; }
}
