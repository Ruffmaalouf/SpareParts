using SpareParts.Desktop.Wpf.ViewModels;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace SpareParts.Desktop.Wpf
{
    /// <summary>One invoice tab of the sale screen. F2 creates the invoice from anywhere on the screen.</summary>
    public partial class SaleInvoiceControl : UserControl
    {
        public static readonly DependencyProperty FinderProperty =
            DependencyProperty.Register(nameof(Finder), typeof(PartFinderViewModel), typeof(SaleInvoiceControl));

        private Window? _window;

        public SaleInvoiceControl()
        {
            InitializeComponent();
            Loaded += OnLoaded;
            Unloaded += OnUnloaded;
        }

        /// <summary>The part search shared by every invoice tab.</summary>
        public PartFinderViewModel? Finder
        {
            get => (PartFinderViewModel?)GetValue(FinderProperty);
            set => SetValue(FinderProperty, value);
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            OnUnloaded(sender, e);
            _window = Window.GetWindow(this);
            if (_window != null) _window.PreviewKeyDown += Window_PreviewKeyDown;
        }

        private void OnUnloaded(object sender, RoutedEventArgs e)
        {
            if (_window != null) _window.PreviewKeyDown -= Window_PreviewKeyDown;
            _window = null;
        }

        private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key != Key.F2 || e.IsRepeat || !IsVisible || DataContext is not InvoiceTabViewModel { IsModifyMode: false } sale) return;
            sale.SubmitSaleCommand.Execute(null);
            e.Handled = true;
        }
    }
}
