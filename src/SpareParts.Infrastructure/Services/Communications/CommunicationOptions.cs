namespace SpareParts.Infrastructure.Services
{
    public sealed class CommunicationOptions
    {
        public const string YCloudProvider = "YCloud";

        public string Provider { get; set; } = "Disabled";
        public string? WebhookUrl { get; set; }
        public string? WebhookSecret { get; set; }
        public int TimeoutSeconds { get; set; } = 15;

        /// <summary>
        /// Country calling code (digits only, e.g. "961") added to phone numbers typed in local
        /// format, so a customer has one conversation instead of one per way of writing the number.
        /// </summary>
        public string? DefaultCountryCode { get; set; }

        public YCloudOptions YCloud { get; set; } = new();

        public bool HasWebhook =>
            !string.IsNullOrWhiteSpace(WebhookUrl)
            && Uri.TryCreate(WebhookUrl, UriKind.Absolute, out _);

        public bool HasYCloud =>
            string.Equals(Provider, YCloudProvider, StringComparison.OrdinalIgnoreCase)
            && YCloud.IsComplete;
    }
}
