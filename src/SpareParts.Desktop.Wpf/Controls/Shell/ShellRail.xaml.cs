using System;
using System.Windows;
using System.Windows.Controls;

namespace SpareParts.Desktop.Wpf
{
    /// <summary>The narrow side bar of the main window.</summary>
    public partial class ShellRail : UserControl
    {
        private const double EdgeRoom = 28;
        private const double FlagRoom = 28;
        private const double FullHeight = 66;
        private const double SmallestHeight = 54;

        public ShellRail()
        {
            InitializeComponent();
        }

        // In a low window the flag goes first, then the buttons close up, so that Settings stays in sight.
        private void ShellRail_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            var buttons = RailItems.Items.Count + 2;
            Flag.Visibility = ActualHeight >= EdgeRoom + FlagRoom + (buttons * FullHeight) ? Visibility.Visible : Visibility.Collapsed;
            Resources["RailButtonHeight"] = Math.Clamp(Math.Floor((ActualHeight - EdgeRoom) / buttons), SmallestHeight, FullHeight);
        }
    }
}
