using SpareParts.Domain.Communications;
using System;

namespace SpareParts.Desktop.Wpf.ViewModels
{
    /// <summary>One line of the chat list.</summary>
    public sealed class WhatsAppConversationItemViewModel : WhatsAppViewModelBase
    {
        private CommunicationConversationDto _row;
        private WhatsAppPreview _preview;
        private bool _isOpen;

        public WhatsAppConversationItemViewModel(CommunicationConversationDto row, DateTime now)
        {
            _row = row;
            _preview = WhatsAppText.Preview(row.LastMessagePreview);
            TimeText = WhatsAppText.ListTime(WhatsAppText.ToLocal(row.LastMessageAt), now);
        }

        public string Phone => _row.RecipientPhone;

        public string Name => WhatsAppText.DisplayName(_row.RecipientName, _row.RecipientPhone);

        public string? Initials => WhatsAppText.Initials(_row.RecipientName);

        public bool IsNameRightToLeft => WhatsAppText.IsRightToLeft(Name);

        public bool IsSupplier => _row.RecipientKind == "Supplier";

        public bool IsFailed => _row.LastStatus == "Failed";

        public string Ticks => _row.LastDirection == "Outbound" ? _row.LastStatus : string.Empty;

        public string? PreviewIcon => _preview.Icon;

        public string PreviewText => _preview.Text.ReplaceLineEndings(" ");

        public string TimeText { get; private set; }

        public bool IsNew => _row.UnreadCount > 0;

        public string UnreadText => _row.UnreadCount > 99 ? "99+" : _row.UnreadCount.ToString();

        /// <summary>What a screen reader says for this line.</summary>
        public string SpokenText => IsNew ? $"{Name}, {_row.UnreadCount} unread, {PreviewText}" : $"{Name}, {PreviewText}";

        public bool IsOpen
        {
            get => _isOpen;
            set => Set(ref _isOpen, value);
        }

        public void Update(CommunicationConversationDto row, DateTime now)
        {
            _row = row;
            _preview = WhatsAppText.Preview(row.LastMessagePreview);
            TimeText = WhatsAppText.ListTime(WhatsAppText.ToLocal(row.LastMessageAt), now);
            RaiseAll();
        }
    }
}
