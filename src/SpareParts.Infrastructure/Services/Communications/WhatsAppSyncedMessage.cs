namespace SpareParts.Infrastructure.Services;

/// <summary>
/// One WhatsApp message received from the provider, in the app's own terms. Covers customer
/// messages, messages the owner sent from the phone, and both kinds from the history import.
/// </summary>
public sealed class WhatsAppSyncedMessage
{
    public required string ProviderMessageId { get; init; }
    public required bool IsFromCustomer { get; init; }
    public string? BusinessPhone { get; init; }
    public string? CustomerPhone { get; init; }

    /// <summary>WhatsApp's own user id, the only identifier when a customer hides their number.</summary>
    public string? CustomerUserId { get; init; }
    public string? CustomerName { get; init; }
    public required string Body { get; init; }
    public required string Status { get; init; }
    public string? ProviderStatus { get; init; }
    public required DateTime SentAtUtc { get; init; }
    public WhatsAppMediaReference? Media { get; init; }
}
