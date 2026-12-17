namespace SpareParts.Infrastructure.Data;

public sealed class PendingWhatsAppMedia
{
    public int Id { get; set; }
    public string MediaType { get; set; } = string.Empty;
    public string SourceUrl { get; set; } = string.Empty;
}
