using SpareParts.Domain.Communications;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace SpareParts.Desktop.Wpf.ViewModels
{
    /// <summary>One bubble: words, a voice note, a file, or up to four photos sent together.</summary>
    public sealed class WhatsAppMessageItemViewModel : WhatsAppViewModelBase
    {
        private readonly Func<CommunicationConversationMessageDto, WhatsAppPhotoViewModel> _photoOf;
        private IReadOnlyList<CommunicationConversationMessageDto> _messages;

        public WhatsAppMessageItemViewModel(
            IReadOnlyList<CommunicationConversationMessageDto> messages,
            Func<CommunicationConversationMessageDto, WhatsAppPhotoViewModel> photoOf,
            WhatsAppMediaStore store,
            WhatsAppVoicePlayer player)
        {
            _messages = messages;
            _photoOf = photoOf;
            Voice = First.MediaType == "audio" ? new WhatsAppVoiceNoteViewModel(First, player) : null;
            File = First.MediaType is "video" or "document" ? new WhatsAppFileViewModel(First, store) : null;
            SyncPhotos();
        }

        public int Id => First.Id;

        public bool IsOutbound => WhatsAppText.IsOutbound(First);

        public bool IsFailed => First.Status == "Failed";

        public ObservableCollection<WhatsAppPhotoViewModel> Photos { get; } = [];

        public WhatsAppVoiceNoteViewModel? Voice { get; }

        public WhatsAppFileViewModel? File { get; }

        public bool HasPhotos => Photos.Count > 0;

        public bool HasVoice => Voice != null;

        public bool HasFile => File != null;

        public bool IsSticker => First.MediaType == "sticker";

        public string Text => HasFile || HasVoice ? string.Empty : WhatsAppText.Caption(First);

        public bool HasText => Text.Length > 0;

        public bool IsRightToLeft => WhatsAppText.IsRightToLeft(Text);

        /// <summary>Photos of a campaign are kept with their cars, so the chat only says how many went out.</summary>
        public string AttachedText => !string.IsNullOrEmpty(First.MediaType) || First.AttachmentCount <= 0 ? string.Empty
            : First.AttachmentCount == 1 ? "1 photo" : $"{First.AttachmentCount} photos";

        public bool HasAttachedText => AttachedText.Length > 0;

        public string TimeText => WhatsAppText.Clock(WhatsAppText.TimeOf(_messages[^1]));

        /// <summary>Sending, Sent, Delivered or Read; empty when there is nothing to show.</summary>
        public string Ticks => IsOutbound ? _messages[^1].Status : string.Empty;

        public string Problem => IsFailed ? $"Not sent: {WhatsAppText.FailureReason(First.ErrorMessage)}" : string.Empty;

        public bool CanRetry => IsFailed && First.ReferenceType == "Conversation";

        private CommunicationConversationMessageDto First => _messages[0];

        public void Update(IReadOnlyList<CommunicationConversationMessageDto> messages)
        {
            _messages = messages;
            SyncPhotos();
            Voice?.Update(First);
            File?.Update(First);
            RaiseAll();
        }

        private void SyncPhotos()
        {
            if (First.MediaType is "image" or "sticker")
            {
                WhatsAppListSync.Apply(Photos, _messages.Select(_photoOf).ToList());
            }
        }
    }
}
