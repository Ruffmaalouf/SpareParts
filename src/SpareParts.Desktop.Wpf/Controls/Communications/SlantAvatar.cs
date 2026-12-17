using System.Windows;
using System.Windows.Controls;

namespace SpareParts.Desktop.Wpf
{
    /// <summary>The slanted plate with someone's first letters, or a person when there is no name yet.</summary>
    public sealed class SlantAvatar : Control
    {
        public static readonly DependencyProperty InitialsProperty = DependencyProperty.Register(
            nameof(Initials), typeof(string), typeof(SlantAvatar), new PropertyMetadata(null));

        public static readonly DependencyProperty IsOnProperty = DependencyProperty.Register(
            nameof(IsOn), typeof(bool), typeof(SlantAvatar), new PropertyMetadata(false));

        public SlantAvatar()
        {
            Focusable = false;
        }

        public string? Initials { get => (string?)GetValue(InitialsProperty); set => SetValue(InitialsProperty, value); }

        /// <summary>Chrome instead of carbon, for the open chat.</summary>
        public bool IsOn { get => (bool)GetValue(IsOnProperty); set => SetValue(IsOnProperty, value); }
    }
}
