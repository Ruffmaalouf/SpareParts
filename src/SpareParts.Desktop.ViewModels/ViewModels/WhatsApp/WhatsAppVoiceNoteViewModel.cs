using SpareParts.Desktop.Wpf.Helpers;
using SpareParts.Domain.Communications;
using System;
using System.Windows.Input;

namespace SpareParts.Desktop.Wpf.ViewModels
{
    public sealed class WhatsAppVoiceNoteViewModel : WhatsAppViewModelBase
    {
        private const int StepSeconds = 5;
        private static readonly string FlatWave = new('2', 56);

        private readonly WhatsAppVoicePlayer _player;
        private string? _mediaStatus;
        private double _knownLength;
        private double _length;
        private double _position;
        private bool _isCurrent;
        private bool _isPlaying;
        private string _error = string.Empty;

        public WhatsAppVoiceNoteViewModel(CommunicationConversationMessageDto message, WhatsAppVoicePlayer player)
        {
            _player = player;
            Id = message.Id;
            ToggleCommand = new RelayCommand(_ => _player.Toggle(this), _ => IsReady);
            NextSpeedCommand = new RelayCommand(_ => _player.NextSpeed());
            Update(message);
        }

        public int Id { get; }

        public ICommand ToggleCommand { get; }

        public ICommand NextSpeedCommand { get; }

        /// <summary>Shape of the voice, one digit per bar from 0 (quiet) to 9 (loud).</summary>
        public string Levels { get; private set; } = FlatWave;

        public bool IsReady => _mediaStatus == "Stored";

        public bool IsCurrent => _isCurrent;

        public bool IsPlaying => _isPlaying;

        public double Position => _position;

        public double Length => _length > 0 ? _length : _knownLength;

        public double Played => Length > 0 ? Math.Min(1, _position / Length) : 0;

        public bool ShowsSpeed => _isCurrent && _error.Length == 0;

        public string SpeedText => $"{_player.Speed:0.#}×";

        public string TimeText => Length > 0 ? WhatsAppText.Duration(_isCurrent && _position > 0 ? _position : Length) : "–:––";

        public string PlayText => _isPlaying ? "Pause voice note" : "Play voice note";

        public bool HasNote => Note.Length > 0;

        public bool IsBad => _error.Length > 0;

        public string Note => _error.Length > 0 ? _error
            : IsReady ? string.Empty
            : _mediaStatus == "Failed" ? "This voice note could not be fetched from WhatsApp."
            : "Fetching the voice note from WhatsApp…";

        public void Update(CommunicationConversationMessageDto message)
        {
            _mediaStatus = message.MediaStatus;
            _knownLength = message.MediaDurationSeconds ?? 0;
            Levels = string.IsNullOrEmpty(message.MediaWaveform) ? FlatWave : message.MediaWaveform;
            RaiseAll();
            CommandManager.InvalidateRequerySuggested();
        }

        /// <summary>Plays from this place in the note: 0 is the start and 1 the end.</summary>
        public void Seek(double part)
        {
            if (IsReady)
            {
                _player.Seek(this, Math.Clamp(part, 0, 1));
            }
        }

        public void Step(bool forward)
        {
            if (Length > 0)
            {
                Seek((_position + (forward ? StepSeconds : -StepSeconds)) / Length);
            }
        }

        internal void Show(bool isPlaying, double position, double length)
        {
            _isCurrent = true;
            _isPlaying = isPlaying;
            _position = position;
            _length = length;
            _error = string.Empty;
            RaiseAll();
        }

        internal void ShowSpeed() => Raise(nameof(SpeedText));

        internal void ShowIdle(string error = "")
        {
            _isCurrent = false;
            _isPlaying = false;
            _position = 0;
            _error = error;
            RaiseAll();
        }
    }
}
