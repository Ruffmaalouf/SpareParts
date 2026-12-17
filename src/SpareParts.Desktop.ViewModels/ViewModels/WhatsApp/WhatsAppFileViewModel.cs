using SpareParts.Domain.Communications;
using System;
using System.Threading.Tasks;

namespace SpareParts.Desktop.Wpf.ViewModels
{
    /// <summary>A video, which plays inside the chat, or any other file, which is saved to the computer.</summary>
    public sealed class WhatsAppFileViewModel : WhatsAppViewModelBase
    {
        private readonly WhatsAppMediaStore _store;
        private readonly WhatsAppTempFiles _files = new();
        private readonly int _id;
        private string? _mediaStatus;
        private bool _isLoading;
        private string _error = string.Empty;
        private Uri? _video;

        public WhatsAppFileViewModel(CommunicationConversationMessageDto message, WhatsAppMediaStore store)
        {
            _store = store;
            _id = message.Id;
            IsVideo = message.MediaType == "video";
            var name = WhatsAppText.Caption(message);
            Title = name.Length > 0 ? name : IsVideo ? "Video" : "File";
            Update(message);
        }

        public bool IsVideo { get; }

        public string Title { get; }

        public bool IsRightToLeft => WhatsAppText.IsRightToLeft(Title);

        public bool CanOpen => _mediaStatus == "Stored" && !_isLoading;

        /// <summary>Set while the video is open in the chat.</summary>
        public Uri? Video
        {
            get => _video;
            private set
            {
                Set(ref _video, value);
                Raise(nameof(IsShowingVideo));
            }
        }

        public bool IsShowingVideo => _video != null;

        public string Hint => _error.Length > 0 ? _error
            : _mediaStatus == "Failed" ? "Could not be fetched from WhatsApp"
            : _mediaStatus != "Stored" ? "Fetching from WhatsApp…"
            : _isLoading ? "Opening…"
            : IsVideo ? "Click to play" : "Click to save";

        public void Update(CommunicationConversationMessageDto message)
        {
            _mediaStatus = message.MediaStatus;
            RaiseAll();
        }

        public async Task PlayVideoAsync()
        {
            var content = await LoadAsync();
            if (content != null)
            {
                Video = new Uri(_files.Write(content, ".mp4"));
            }
        }

        public void CloseVideo(string error = "")
        {
            Video = null;
            _files.DeleteAll();
            _error = error;
            RaiseAll();
        }

        /// <summary>Null when the file could not be fetched; the hint then says so.</summary>
        public async Task<byte[]?> LoadAsync()
        {
            if (!CanOpen)
            {
                return null;
            }

            _isLoading = true;
            _error = string.Empty;
            RaiseAll();
            try
            {
                return await _store.LoadAsync(_id);
            }
            catch (Exception)
            {
                _error = "Could not open this file.";
                return null;
            }
            finally
            {
                _isLoading = false;
                RaiseAll();
            }
        }
    }
}
