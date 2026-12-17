using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace SpareParts.Desktop.Wpf
{
    /// <summary>The top of a page: slashes and title, one line of explanation, the page's buttons (the content) and the status of its last action.</summary>
    public sealed class PageHead : ContentControl
    {
        public static readonly DependencyProperty TitleProperty = DependencyProperty.Register(
            nameof(Title), typeof(string), typeof(PageHead), new FrameworkPropertyMetadata(string.Empty));

        public static readonly DependencyProperty SubtitleProperty = DependencyProperty.Register(
            nameof(Subtitle), typeof(string), typeof(PageHead), new FrameworkPropertyMetadata(string.Empty));

        public static readonly DependencyProperty StatusProperty = DependencyProperty.Register(
            nameof(Status), typeof(string), typeof(PageHead), new FrameworkPropertyMetadata(string.Empty));

        public static readonly DependencyProperty StatusBrushProperty = DependencyProperty.Register(
            nameof(StatusBrush), typeof(Brush), typeof(PageHead), new FrameworkPropertyMetadata(null, null, (_, brush) => Tones.Match((Brush?)brush)));

        static PageHead()
        {
            FocusableProperty.OverrideMetadata(typeof(PageHead), new FrameworkPropertyMetadata(false));
        }

        public string? Title { get => (string?)GetValue(TitleProperty); set => SetValue(TitleProperty, value); }

        public string? Subtitle { get => (string?)GetValue(SubtitleProperty); set => SetValue(SubtitleProperty, value); }

        /// <summary>What the page just did or is doing. Nothing is shown while it is empty.</summary>
        public string? Status { get => (string?)GetValue(StatusProperty); set => SetValue(StatusProperty, value); }

        public Brush? StatusBrush { get => (Brush?)GetValue(StatusBrushProperty); set => SetValue(StatusBrushProperty, value); }
    }
}
