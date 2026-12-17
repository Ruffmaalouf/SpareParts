using SpareParts.Desktop.Wpf.ViewModels;
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace SpareParts.Desktop.Wpf
{
    /// <summary>A video inside the chat. Click it to pause or go on; click the line below to jump.</summary>
    public sealed class ChatVideo : Grid
    {
        private const double LineHeight = 14;
        private const double LineThickness = 4;
        private readonly MediaElement _screen = new() { LoadedBehavior = MediaState.Manual, UnloadedBehavior = MediaState.Close, Stretch = Stretch.Uniform, MaxHeight = 420 };
        private readonly Grid _line = new() { Height = LineHeight, Background = Brushes.Transparent, Cursor = Cursors.Hand };
        private readonly Border _played = new() { Height = LineThickness, HorizontalAlignment = HorizontalAlignment.Left, Background = new SolidColorBrush(Color.FromRgb(0xFF, 0x6A, 0x4E)) };
        private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(200) };
        private bool _isPlaying;

        public ChatVideo()
        {
            Width = 380;
            FlowDirection = FlowDirection.LeftToRight;
            RowDefinitions.Add(new RowDefinition());
            RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            _line.Children.Add(new Border { Height = LineThickness, Background = new SolidColorBrush(Color.FromArgb(0x33, 0xFF, 0xFF, 0xFF)) });
            _line.Children.Add(_played);
            _screen.Cursor = Cursors.Hand;
            SetRow(_line, 1);
            Children.Add(_screen);
            Children.Add(_line);

            Loaded += (_, _) => Start();
            Unloaded += (_, _) => Close(string.Empty);
            _screen.MouseLeftButtonUp += (_, _) => Play(!_isPlaying);
            _screen.MediaEnded += (_, _) =>
            {
                Play(false);
                _screen.Position = TimeSpan.Zero;
                ShowPlace();
            };
            _screen.MediaFailed += (_, _) => Close("This video cannot be played here.");
            _line.MouseLeftButtonUp += OnLineClick;
            _timer.Tick += (_, _) => ShowPlace();
        }

        private void Start()
        {
            if (DataContext is WhatsAppFileViewModel { Video: { } video })
            {
                _screen.Source = video;
                Play(true);
            }
        }

        private void Play(bool isPlaying)
        {
            _isPlaying = isPlaying;
            if (isPlaying)
            {
                _screen.Play();
                _timer.Start();
            }
            else
            {
                _screen.Pause();
                _timer.Stop();
            }
        }

        private void Close(string error)
        {
            _timer.Stop();
            _screen.Close();
            _screen.Source = null;
            (DataContext as WhatsAppFileViewModel)?.CloseVideo(error);
        }

        private void OnLineClick(object sender, MouseButtonEventArgs e)
        {
            if (_screen.NaturalDuration.HasTimeSpan)
            {
                _screen.Position = _screen.NaturalDuration.TimeSpan * Math.Clamp(e.GetPosition(_line).X / _line.ActualWidth, 0, 1);
                ShowPlace();
            }
        }

        private void ShowPlace()
        {
            if (_screen.NaturalDuration.HasTimeSpan && _screen.NaturalDuration.TimeSpan > TimeSpan.Zero)
            {
                _played.Width = Math.Clamp(_screen.Position / _screen.NaturalDuration.TimeSpan, 0, 1) * _line.ActualWidth;
            }
        }
    }
}
