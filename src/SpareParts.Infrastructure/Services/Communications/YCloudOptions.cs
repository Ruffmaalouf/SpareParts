namespace SpareParts.Infrastructure.Services;

/// <summary>
/// Settings for the shop's WhatsApp number linked through YCloud. One linked number belongs to
/// exactly one tenant: everything received on it is stored under <see cref="TenantId"/>, and only
/// that tenant may send from it.
/// </summary>
public sealed class YCloudOptions
{
    public const string DefaultBaseUrl = "https://api.ycloud.com/v2/";

    public string? ApiKey { get; set; }
    public string? WebhookSecret { get; set; }
    public string? BusinessPhone { get; set; }
    public int TenantId { get; set; }
    public string BaseUrl { get; set; } = DefaultBaseUrl;

    public bool IsComplete =>
        !string.IsNullOrWhiteSpace(ApiKey)
        && !string.IsNullOrWhiteSpace(WebhookSecret)
        && !string.IsNullOrWhiteSpace(BusinessPhone)
        && TenantId > 0
        && Uri.TryCreate(BaseUrl, UriKind.Absolute, out var uri)
        && uri.Scheme == Uri.UriSchemeHttps;
}
