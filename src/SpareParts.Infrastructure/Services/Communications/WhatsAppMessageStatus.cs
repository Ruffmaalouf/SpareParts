namespace SpareParts.Infrastructure.Services;

/// <summary>
/// Message statuses and their order. Providers do not deliver updates in order, so an update only
/// applies when it ranks above the stored status. Delivered outranks Failed because a message can
/// fail on one of the customer's devices and still arrive on another.
/// </summary>
public static class WhatsAppMessageStatus
{
    public const string Received = "Received";
    public const string Sent = "Sent";
    public const string Failed = "Failed";
    public const string Delivered = "Delivered";
    public const string Read = "Read";

    public static string FromProvider(string? providerStatus)
        => providerStatus?.Trim().ToLowerInvariant() switch
        {
            "delivered" => Delivered,
            "read" or "played" => Read,
            "failed" or "error" => Failed,
            _ => Sent
        };

    public static int Rank(string status)
        => status switch
        {
            Sent => 1,
            Failed => 2,
            Delivered => 3,
            Read => 4,
            _ => 0
        };
}
