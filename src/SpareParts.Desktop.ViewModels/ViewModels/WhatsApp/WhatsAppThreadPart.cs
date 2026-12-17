using SpareParts.Domain.Communications;
using System.Collections.Generic;

namespace SpareParts.Desktop.Wpf.ViewModels
{
    /// <summary>A day line (Day is set) or one bubble with its message, or with photos sent together.</summary>
    public sealed record WhatsAppThreadPart(string? Day, IReadOnlyList<CommunicationConversationMessageDto> Messages);
}
