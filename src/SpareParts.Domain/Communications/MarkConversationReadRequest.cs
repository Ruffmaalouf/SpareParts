namespace SpareParts.Domain.Communications
{
    public sealed class MarkConversationReadRequest
    {
        public string Phone { get; set; } = string.Empty;

        /// <summary>The newest message the person has seen; anything later stays unread.</summary>
        public int LastMessageId { get; set; }
    }
}
