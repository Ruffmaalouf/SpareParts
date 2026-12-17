using SpareParts.Domain.Communications;
using System;
using System.Collections.Generic;
using System.Linq;

namespace SpareParts.Desktop.Wpf.ViewModels
{
    /// <summary>WhatsApp lets a shop write freely for 24 hours after the customer's last message.</summary>
    public sealed record WhatsAppReplyTime(WhatsAppReplyState State, double Hours, string Label, string Until)
    {
        private static readonly TimeSpan Window = TimeSpan.FromHours(24);
        private static readonly TimeSpan LowTime = TimeSpan.FromHours(3);

        public bool IsOpen => State is WhatsAppReplyState.Open or WhatsAppReplyState.Low;

        public bool IsLow => State != WhatsAppReplyState.Open;

        public string ClosedText => State switch
        {
            WhatsAppReplyState.Never => "They have not written to you yet. WhatsApp may refuse your message until they do.",
            WhatsAppReplyState.Closed => "Their last message is more than 24 hours old. WhatsApp may refuse yours until they write again.",
            _ => string.Empty
        };

        public static WhatsAppReplyTime From(IEnumerable<CommunicationConversationMessageDto> messages, DateTime now)
        {
            var last = messages
                .Where(message => !WhatsAppText.IsOutbound(message))
                .Select(message => (DateTime?)WhatsAppText.ToLocal(message.CreatedAt))
                .Max();
            if (last == null)
            {
                return new WhatsAppReplyTime(WhatsAppReplyState.Never, 0, "0:00", string.Empty);
            }

            var end = last.Value + Window;
            var left = end - now;
            if (left <= TimeSpan.Zero)
            {
                return new WhatsAppReplyTime(WhatsAppReplyState.Closed, 0, "0:00", string.Empty);
            }

            return new WhatsAppReplyTime(
                left <= LowTime ? WhatsAppReplyState.Low : WhatsAppReplyState.Open,
                Math.Min(Window.TotalHours, left.TotalHours),
                $"{(int)left.TotalHours}:{left.Minutes:00}",
                $"{WhatsAppText.DayLabel(end, now).ToLowerInvariant()} {WhatsAppText.Clock(end)}");
        }
    }
}
