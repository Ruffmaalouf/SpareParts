using SpareParts.Desktop.Wpf.Media;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace SpareParts.Desktop.Wpf.ViewModels
{
    /// <summary>What was typed and added for one chat, but not sent yet.</summary>
    public sealed class WhatsAppDraft : WhatsAppViewModelBase
    {
        private string _text = string.Empty;

        public WhatsAppDraft()
        {
            Photos.CollectionChanged += (_, _) => RaiseAll();
        }

        public string Text
        {
            get => _text;
            set
            {
                if (Set(ref _text, value ?? string.Empty))
                {
                    Raise(nameof(CanSend));
                    Raise(nameof(IsRightToLeft));
                }
            }
        }

        public bool IsRightToLeft => WhatsAppText.IsRightToLeft(_text);

        public ObservableCollection<ChatPhotoFile> Photos { get; } = [];

        public bool HasPhotos => Photos.Count > 0;

        public bool CanSend => HasPhotos || !string.IsNullOrWhiteSpace(_text);

        public string PhotosTitle => Photos.Count == 1 ? "1 photo added" : $"{Photos.Count} photos added";

        public string PhotosHint => Photos.Count == 1 ? "It goes with your message" : "They go with your message";

        /// <summary>Puts words or photos that did not go out back in front of what was typed since.</summary>
        public void PutBack(string text, IReadOnlyList<ChatPhotoFile> photos)
        {
            Text = text.Length > 0 && _text.Length > 0 ? $"{text}\n{_text}" : text + _text;
            for (var index = 0; index < photos.Count; index++)
            {
                Photos.Insert(index, photos[index]);
            }
        }
    }
}
