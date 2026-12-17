using SpareParts.Desktop.Wpf.Helpers;
using SpareParts.Desktop.Wpf.Media;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using System.Windows.Media;

namespace SpareParts.Desktop.Wpf.ViewModels
{
    /// <summary>The big view of a chat's photos, oldest first.</summary>
    public sealed class WhatsAppPhotoViewerViewModel : WhatsAppViewModelBase
    {
        private const int ShownSide = 2400;

        private readonly WhatsAppMediaStore _store;
        private readonly string _name;
        private readonly string? _initials;
        private readonly string? _myInitials;
        private readonly Func<DateTime> _now;
        private WhatsAppPhotoViewModel _current;
        private ImageSource? _picture;
        private byte[]? _file;

        public WhatsAppPhotoViewerViewModel(
            IReadOnlyList<WhatsAppPhotoViewModel> photos,
            WhatsAppPhotoViewModel current,
            WhatsAppMediaStore store,
            string name,
            string? initials,
            string? myInitials,
            Func<DateTime> now)
        {
            Photos = photos;
            _current = current;
            _store = store;
            _name = name;
            _initials = initials;
            _myInitials = myInitials;
            _now = now;
            PreviousCommand = new RelayCommand(_ => Move(-1), _ => Index > 0);
            NextCommand = new RelayCommand(_ => Move(1), _ => Index < Photos.Count - 1);
            PickCommand = new RelayCommand(photo => Show((WhatsAppPhotoViewModel)photo!));
            Show(current);
        }

        public IReadOnlyList<WhatsAppPhotoViewModel> Photos { get; }

        public ICommand PreviousCommand { get; }

        public ICommand NextCommand { get; }

        public ICommand PickCommand { get; }

        public WhatsAppPhotoViewModel Current => _current;

        /// <summary>The small copy shows at once; the sharp one replaces it when it is ready.</summary>
        public ImageSource? Picture => _picture ?? _current.Image;

        public string WaitText => _current.WaitText;

        public bool IsWaiting => Picture == null;

        public bool CanSave => _file != null;

        public string Title => _current.IsOutbound ? $"You, to {_name}" : _name;

        public string? Initials => _current.IsOutbound ? _myInitials : _initials;

        public string TimeText => $"{WhatsAppText.DayLabel(_current.Time, _now())} {WhatsAppText.Clock(_current.Time)}";

        public string Caption => _current.Caption.Length > 0 ? _current.Caption : AlbumCaption();

        public bool IsCaptionRightToLeft => WhatsAppText.IsRightToLeft(Caption);

        public string FileName => $"whatsapp-{_current.Time:yyyy-MM-dd}-{_current.Id}.jpg";

        public byte[]? File => _file;

        private int Index => Photos.TakeWhile(photo => photo != _current).Count();

        public void Close() => _current.IsOpen = false;

        private void Move(int step)
        {
            var place = Index + step;
            if (place >= 0 && place < Photos.Count)
            {
                Show(Photos[place]);
            }
        }

        private void Show(WhatsAppPhotoViewModel photo)
        {
            _current.IsOpen = false;
            _current = photo;
            photo.IsOpen = true;
            _picture = null;
            _file = null;
            RaiseAll();
            CommandManager.InvalidateRequerySuggested();
            _ = LoadAsync(photo);
        }

        private async Task LoadAsync(WhatsAppPhotoViewModel photo)
        {
            try
            {
                var file = await _store.LoadAsync(photo.Id);
                var picture = await Task.Run(() => PhotoReader.Read(file, ShownSide));
                if (photo != _current)
                {
                    return;
                }

                _file = file;
                _picture = picture;
                RaiseAll();
            }
            catch (Exception)
            {
                // The small copy stays; when there is none either, its place says that the photo is not available.
                await photo.LoadAsync();
                RaiseAll();
            }
        }

        // Photos sent together carry their words on the first one only.
        private string AlbumCaption()
        {
            for (var place = Index - 1; place >= 0; place--)
            {
                var earlier = Photos[place];
                if (earlier.IsOutbound != _current.IsOutbound || (_current.Time - earlier.Time).Duration() > WhatsAppThread.AlbumGap)
                {
                    return string.Empty;
                }

                if (earlier.Caption.Length > 0)
                {
                    return earlier.Caption;
                }
            }

            return string.Empty;
        }
    }
}
