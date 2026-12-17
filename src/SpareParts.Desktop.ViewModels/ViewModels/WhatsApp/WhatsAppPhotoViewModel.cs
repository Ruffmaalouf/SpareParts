using SpareParts.Desktop.Wpf.Media;
using SpareParts.Domain.Communications;
using System;
using System.Threading.Tasks;
using System.Windows.Media;

namespace SpareParts.Desktop.Wpf.ViewModels
{
    /// <summary>One photo of a chat, shared by its bubble, the list of photos at the side and the big view.</summary>
    public sealed class WhatsAppPhotoViewModel : WhatsAppViewModelBase
    {
        private const int ShownSide = 640;

        private readonly WhatsAppMediaStore _store;
        private string? _mediaStatus;
        private ImageSource? _image;
        private bool _isFailed;
        private bool _isOpen;
        private bool _hasStarted;

        public WhatsAppPhotoViewModel(CommunicationConversationMessageDto message, WhatsAppMediaStore store, ImageSource? image = null)
        {
            _store = store;
            _image = image;
            Id = message.Id;
            Update(message);
        }

        public int Id { get; }

        public bool IsOutbound { get; private set; }

        public DateTime Time { get; private set; }

        public string Caption { get; private set; } = string.Empty;

        public bool IsStored => _mediaStatus == "Stored";

        public bool CanOpen => IsStored && !_isFailed;

        public ImageSource? Image
        {
            get => _image;
            private set
            {
                Set(ref _image, value);
                Raise(nameof(IsWaiting));
            }
        }

        /// <summary>True for the photo that is open in the big view.</summary>
        public bool IsOpen
        {
            get => _isOpen;
            set => Set(ref _isOpen, value);
        }

        public bool IsWaiting => _image == null;

        public bool IsMissing => _isFailed || _mediaStatus == "Failed";

        public string WaitText => IsMissing ? "Photo not available" : "Loading photo";

        public void Update(CommunicationConversationMessageDto message)
        {
            IsOutbound = WhatsAppText.IsOutbound(message);
            Time = WhatsAppText.TimeOf(message);
            Caption = WhatsAppText.Caption(message);
            if (_mediaStatus == message.MediaStatus)
            {
                return;
            }

            _mediaStatus = message.MediaStatus;
            var mustLoad = _hasStarted && IsStored && _image == null;
            RaiseAll();
            if (mustLoad)
            {
                _hasStarted = false;
                _ = LoadAsync();
            }
        }

        /// <summary>Called when the photo comes into sight, so a long chat does not fetch everything at once.</summary>
        public async Task LoadAsync()
        {
            if (_hasStarted || _image != null)
            {
                return;
            }

            _hasStarted = true;
            if (!IsStored)
            {
                return;
            }

            try
            {
                var file = await _store.LoadAsync(Id);
                Image = await Task.Run(() => PhotoReader.Read(file, ShownSide));
            }
            catch (Exception)
            {
                // One broken photo must not disturb the chat; its place says that it is not available.
                _isFailed = true;
                RaiseAll();
            }
        }
    }
}
