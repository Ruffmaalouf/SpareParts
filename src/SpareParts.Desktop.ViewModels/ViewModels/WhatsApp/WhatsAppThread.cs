using SpareParts.Domain.Communications;
using System;
using System.Collections.Generic;

namespace SpareParts.Desktop.Wpf.ViewModels
{
    /// <summary>Puts day lines between messages and shows photos sent together as one album.</summary>
    public static class WhatsAppThread
    {
        public const int AlbumSize = 4;
        public static readonly TimeSpan AlbumGap = TimeSpan.FromMinutes(2);

        public static List<WhatsAppThreadPart> Arrange(IEnumerable<CommunicationConversationMessageDto> messages, DateTime now)
        {
            var parts = new List<WhatsAppThreadPart>();
            List<CommunicationConversationMessageDto>? bubble = null;
            DateTime? day = null;
            foreach (var message in messages)
            {
                var time = WhatsAppText.TimeOf(message);
                if (time.Date != day)
                {
                    day = time.Date;
                    bubble = null;
                    parts.Add(new WhatsAppThreadPart(WhatsAppText.DayLabel(time, now), []));
                }

                if (bubble != null && BelongsToAlbum(bubble, message))
                {
                    bubble.Add(message);
                    continue;
                }

                bubble = [message];
                parts.Add(new WhatsAppThreadPart(null, bubble));
            }

            return parts;
        }

        private static bool BelongsToAlbum(List<CommunicationConversationMessageDto> album, CommunicationConversationMessageDto message)
        {
            var first = album[0];
            return album.Count < AlbumSize
                && IsPlainPhoto(message)
                && IsPlainPhoto(first)
                && first.Direction == message.Direction
                && first.Status == message.Status
                && (WhatsAppText.TimeOf(message) - WhatsAppText.TimeOf(first)).Duration() <= AlbumGap
                && WhatsAppText.Caption(message).Length == 0;
        }

        private static bool IsPlainPhoto(CommunicationConversationMessageDto message)
            => message.MediaType == "image" && message.Status is not ("Failed" or "Prepared");
    }
}
