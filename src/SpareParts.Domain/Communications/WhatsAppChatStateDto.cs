namespace SpareParts.Domain.Communications
{
    public sealed class WhatsAppChatStateDto
    {
        /// <summary>True when the shop's own WhatsApp number is linked, so messages are really sent.</summary>
        public bool IsLinked { get; set; }

        /// <summary>Changes whenever a message, a delivery update, a file or a read mark changes.</summary>
        public string Version { get; set; } = string.Empty;
    }
}
