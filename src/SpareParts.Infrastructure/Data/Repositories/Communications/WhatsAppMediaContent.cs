namespace SpareParts.Infrastructure.Data;

public sealed class WhatsAppMediaContent
{
    public string MediaType { get; set; } = string.Empty;
    public string? MimeType { get; set; }
    public string? FileName { get; set; }
    public byte[] Content { get; set; } = [];
}
