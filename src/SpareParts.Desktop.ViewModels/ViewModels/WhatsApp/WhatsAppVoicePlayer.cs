using SpareParts.Desktop.Wpf.Media;
using System;
using System.Threading.Tasks;
using System.Windows.Media;
using System.Windows.Threading;

namespace SpareParts.Desktop.Wpf.ViewModels
{
    /// <summary>Plays one voice note at a time for the whole screen.</summary>
    public sealed class WhatsAppVoicePlayer
    {
        private const string Problem = "Could not play this voice note. Try again.";
        private static readonly double[] Speeds = [1, 1.5, 2];

        private readonly WhatsAppMediaStore _store;
        private readonly WhatsAppTempFiles _files = new();
        private MediaPlayer? _output;
        private DispatcherTimer? _timer;
        private WhatsAppVoiceNoteViewModel? _current;
        private double _startAt;
        private bool _isOpen;
        private bool _isPlaying;

        public WhatsAppVoicePlayer(WhatsAppMediaStore store)
        {
            _store = store;
        }

        public double Speed { get; private set; } = Speeds[0];

        public void Toggle(WhatsAppVoiceNoteViewModel note)
        {
            if (note != _current)
            {
                _ = PlayAsync(note, 0);
                return;
            }

            if (_isOpen)
            {
                SetPlaying(!_isPlaying);
            }
            else
            {
                Stop();
            }
        }

        public void Seek(WhatsAppVoiceNoteViewModel note, double part)
        {
            var target = part * note.Length;
            if (note != _current)
            {
                _ = PlayAsync(note, target);
                return;
            }

            _startAt = target;
            if (_isOpen)
            {
                _output!.Position = TimeSpan.FromSeconds(target);
                SetPlaying(true);
            }
        }

        public void NextSpeed()
        {
            Speed = Speeds[(Array.IndexOf(Speeds, Speed) + 1) % Speeds.Length];
            if (_output != null && _isOpen)
            {
                _output.SpeedRatio = Speed;
            }

            _current?.ShowSpeed();
        }

        public void Stop() => Finish(string.Empty);

        private async Task PlayAsync(WhatsAppVoiceNoteViewModel note, double from)
        {
            Stop();
            _current = note;
            _startAt = from;
            note.Show(isPlaying: true, from, note.Length);
            try
            {
                var file = await _store.LoadAsync(note.Id);
                var (sound, extension) = await Task.Run(() => ToPlayable(file));
                if (note != _current)
                {
                    return;
                }

                var output = Output();
                output.Open(new Uri(_files.Write(sound, extension)));
                output.Play();
            }
            catch (Exception)
            {
                if (note == _current)
                {
                    Finish(Problem);
                }
            }
        }

        // WhatsApp voice notes are Ogg Opus, which WPF cannot play. Other sound files are played as they are.
        private static (byte[] Sound, string Extension) ToPlayable(byte[] file)
        {
            var wave = VoiceNoteDecoder.ToWave(file);
            if (wave != null)
            {
                return (wave, ".wav");
            }

            var start = file.AsSpan(0, Math.Min(file.Length, 12));
            if (start.Length == 12 && start.Slice(4, 4).SequenceEqual("ftyp"u8))
            {
                return (file, ".m4a");
            }

            if (start.StartsWith("ID3"u8) || (start.Length > 1 && start[0] == 0xFF && (start[1] & 0xE0) == 0xE0))
            {
                return (file, ".mp3");
            }

            throw new NotSupportedException("Unknown sound file.");
        }

        private MediaPlayer Output()
        {
            if (_output != null)
            {
                return _output;
            }

            _output = new MediaPlayer();
            _output.MediaOpened += (_, _) =>
            {
                _isOpen = true;
                if (_startAt > 0)
                {
                    _output.Position = TimeSpan.FromSeconds(_startAt);
                }

                _output.SpeedRatio = Speed;
                SetPlaying(true);
            };
            _output.MediaEnded += (_, _) => Stop();
            _output.MediaFailed += (_, _) => Finish(Problem);
            _timer = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(80) };
            _timer.Tick += (_, _) => ShowPlace();
            return _output;
        }

        private void SetPlaying(bool isPlaying)
        {
            _isPlaying = isPlaying;
            if (isPlaying)
            {
                _output!.Play();
                _timer!.Start();
            }
            else
            {
                _output!.Pause();
                _timer!.Stop();
            }

            ShowPlace();
        }

        private void ShowPlace()
        {
            if (_current == null || _output == null)
            {
                return;
            }

            var length = _output.NaturalDuration.HasTimeSpan ? _output.NaturalDuration.TimeSpan.TotalSeconds : _current.Length;
            _current.Show(_isPlaying, _output.Position.TotalSeconds, length);
        }

        private void Finish(string error)
        {
            _timer?.Stop();
            _output?.Close();
            _files.DeleteAll();
            _isOpen = false;
            _isPlaying = false;
            var note = _current;
            _current = null;
            note?.ShowIdle(error);
        }
    }
}
