namespace SpareParts.Infrastructure.Data;

/// <summary>A chat message that was not sent, with what is needed to send it again.</summary>
public sealed class FailedChatMessage
{
    public int Id { get; set; }
    public string Channel { get; set; } = string.Empty;
    public string RecipientKind { get; set; } = string.Empty;
    public int? RecipientId { get; set; }
    public string RecipientName { get; set; } = string.Empty;
    public string RecipientPhone { get; set; } = string.Empty;
    public string TemplateKey { get; set; } = string.Empty;
    public string ReferenceType { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public int AttachmentCount { get; set; }
}
