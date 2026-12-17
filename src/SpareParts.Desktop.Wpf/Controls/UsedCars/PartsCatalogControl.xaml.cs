using SpareParts.Desktop.Wpf.ViewModels;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace SpareParts.Desktop.Wpf
{
    /// <summary>
    /// Parts Catalog screen. All data and state live in the bound <see cref="PartsCatalogViewModel"/>;
    /// this code-behind only handles what XAML cannot: keyboard shortcuts (Ctrl+K, Esc), keeping the
    /// selected thumbnail and part row in view, and switching the diagram picture between
    /// "beside the part list" (wide) and "above the part list" (narrow).
    /// </summary>
    public partial class PartsCatalogControl : UserControl
    {
        private const double SideBySideMinWidth = 760d;
        private const double ShareBarMinWidth = 1180d;
        private const double StackedPictureHeight = 200d;

        private Window? _window;
        private bool? _isDetailWide;

        public PartsCatalogControl()
        {
            InitializeComponent();
            Loaded += OnLoaded;
            Unloaded += OnUnloaded;
        }

        private PartsCatalogViewModel? ViewModel => DataContext as PartsCatalogViewModel;

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            _window = Window.GetWindow(this);
            if (_window != null)
            {
                _window.PreviewKeyDown -= Window_PreviewKeyDown;
                _window.PreviewKeyDown += Window_PreviewKeyDown;
            }
        }

        private void OnUnloaded(object sender, RoutedEventArgs e)
        {
            if (_window != null)
            {
                _window.PreviewKeyDown -= Window_PreviewKeyDown;
                _window = null;
            }
        }

        private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            // The handler stays attached while the screen is hidden behind another one; ignore it then.
            if (!IsVisible || ViewModel == null) return;

            if (e.Key == Key.K && Keyboard.Modifiers == ModifierKeys.Control)
            {
                SearchBox.Focus();
                SearchBox.SelectAll();
                e.Handled = true;
            }
            else if (e.Key == Key.Escape && ViewModel.IsZoomOpen)
            {
                ViewModel.CloseZoomCommand.Execute(null);
                e.Handled = true;
            }
        }

        private void SearchBox_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape && ViewModel is { IsZoomOpen: false } viewModel)
            {
                viewModel.ClearSearchCommand.Execute(null);
                e.Handled = true;
            }
        }

        private void SearchTab_Click(object sender, RoutedEventArgs e)
        {
            SearchBox.Focus();
        }

        private void DiagramStrip_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (DiagramStrip.SelectedItem != null)
            {
                DiagramStrip.ScrollIntoView(DiagramStrip.SelectedItem);
            }
        }

        private void PartsList_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (PartsList.SelectedItem != null)
            {
                PartsList.ScrollIntoView(PartsList.SelectedItem);
            }
        }

        private void HeaderCard_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            // The "where the parts are" bar only fits beside the figures on a wide header.
            GroupShareHost.MaxWidth = HeaderCard.ActualWidth >= ShareBarMinWidth ? double.PositiveInfinity : 0d;
        }

        private void DetailGrid_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            var wide = DetailGrid.ActualWidth >= SideBySideMinWidth;
            if (_isDetailWide == wide) return;
            _isDetailWide = wide;

            DetailLeftColumn.Width = new GridLength(wide ? 38 : 1, GridUnitType.Star);
            DetailRightColumn.Width = wide ? new GridLength(62, GridUnitType.Star) : new GridLength(0);
            DetailTopRow.Height = wide ? new GridLength(1, GridUnitType.Star) : new GridLength(StackedPictureHeight);
            DetailBottomRow.Height = wide ? new GridLength(0) : new GridLength(1, GridUnitType.Star);
            Grid.SetRow(PartsHost, wide ? 0 : 1);
            Grid.SetColumn(PartsHost, wide ? 1 : 0);
            PartsHost.Margin = wide ? new Thickness(18, 0, 0, 0) : new Thickness(0, 14, 0, 0);
        }
    }
}
