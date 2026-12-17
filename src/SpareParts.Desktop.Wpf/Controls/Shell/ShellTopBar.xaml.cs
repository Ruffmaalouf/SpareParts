using SpareParts.Desktop.Wpf.ViewModels;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace SpareParts.Desktop.Wpf
{
    /// <summary>The bar at the top of the main window; it also carries the window's own buttons.</summary>
    public partial class ShellTopBar : UserControl
    {
        private const double RoomForDate = 1500;
        private const double RoomForKeys = 1420;
        private const double RoomForNames = 1320;

        public ShellTopBar()
        {
            InitializeComponent();
        }

        /// <summary>Puts the cursor in the invoice search.</summary>
        public void FocusSearch()
        {
            TopSearchBox.Focus();
            TopSearchBox.SelectAll();
        }

        // On a narrow window the same texts go first as on the website.
        private void ShellTopBar_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            DateLabel.Visibility = VisibleFrom(RoomForDate);
            LinkLabel.Visibility = VisibleFrom(RoomForNames);
            UserText.Visibility = VisibleFrom(RoomForNames);
            SearchKeys.Visibility = VisibleFrom(RoomForKeys);
        }

        private Visibility VisibleFrom(double width) => ActualWidth >= width ? Visibility.Visible : Visibility.Collapsed;

        private void BrandMenuItem_Click(object sender, RoutedEventArgs e) => BrandsToggle.IsChecked = false;

        private void TopSearchBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key != Key.Enter || DataContext is not InvoiceTabsViewModel vm)
            {
                return;
            }

            if (!vm.IsInvoiceSearchOpen && vm.OpenInvoiceSearchCommand.CanExecute(null))
            {
                vm.OpenInvoiceSearchCommand.Execute(null);
            }

            e.Handled = true;
        }

        private void MinimizeButton_Click(object sender, RoutedEventArgs e) => SystemCommands.MinimizeWindow(Window.GetWindow(this));

        private void MaximizeButton_Click(object sender, RoutedEventArgs e)
        {
            var window = Window.GetWindow(this);
            if (window.WindowState == WindowState.Maximized)
            {
                SystemCommands.RestoreWindow(window);
            }
            else
            {
                SystemCommands.MaximizeWindow(window);
            }
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e) => SystemCommands.CloseWindow(Window.GetWindow(this));
    }
}
