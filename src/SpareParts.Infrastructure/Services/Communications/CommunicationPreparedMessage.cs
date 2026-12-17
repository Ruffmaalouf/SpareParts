using SpareParts.Domain.Communications;

namespace SpareParts.Infrastructure.Services
{
    public sealed class CommunicationPreparedMessage
    {
        /// <summary>The app's own message id, set once the message has been logged.</summary>
        public int MessageId { get; set; }
        public string Channel { get; set; } = string.Empty;
        public string RecipientKind { get; set; } = string.Empty;
        public int? RecipientId { get; set; }
        public string RecipientName { get; set; } = string.Empty;
        public string RecipientPhone { get; set; } = string.Empty;
        public string TemplateKey { get; set; } = string.Empty;
        public string ReferenceType { get; set; } = string.Empty;
        public int? ReferenceId { get; set; }

        /// <summary>The text the person receives. Empty when a chat photo is sent without words.</summary>
        public string Body { get; set; } = string.Empty;
        public List<CommunicationAttachmentDto> Attachments { get; set; } = new();
    }
}
