using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace SpareParts.Desktop.Wpf
{
    /// <summary>The "All screens" menu that covers the screen area.</summary>
    public partial class ShellLauncher : UserControl
    {
        public ShellLauncher()
        {
            InitializeComponent();
        }

        // Typing can start as soon as the menu is open.
        private void ShellLauncher_IsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            if (IsVisible)
            {
                Dispatcher.BeginInvoke(DispatcherPriority.Input, () => FindBox.Focus());
            }
        }
    }
}
