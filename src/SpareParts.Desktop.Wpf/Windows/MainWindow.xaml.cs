using SpareParts.Desktop.Wpf.ViewModels;
using SpareParts.Domain.Sales;
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace SpareParts.Desktop.Wpf
{
    public partial class MainWindow : Window
    {
        public MainWindow(InvoiceTabsViewModel vm)
        {
            InitializeComponent();
            DataContext = vm;
        }

        private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (DataContext is not InvoiceTabsViewModel vm)
            {
                return;
            }

            if (e.Key == Key.K && Keyboard.Modifiers == ModifierKeys.Control)
            {
                TopBar.FocusSearch();
                e.Handled = true;
            }
            else if (e.Key == Key.Escape && vm.Shell.IsMenuOpen)
            {
                vm.Shell.IsMenuOpen = false;
                e.Handled = true;
            }
            else if (QuickActionFor(e.Key, vm) is { } action && action.CanExecute(null))
            {
                action.Execute(null);
                e.Handled = true;
            }
        }

        // The keys printed on the quick actions work only while those are on screen; other screens have their own use for them.
        private static ICommand? QuickActionFor(Key key, InvoiceTabsViewModel vm)
        {
            if (vm.ActiveScreen != AppScreen.CommandCenter || vm.Shell.IsMenuOpen || vm.IsManagementOpen || vm.IsInvoiceSearchOpen)
            {
                return null;
            }

            return key switch
            {
                Key.F2 => vm.CommandCenterVm.NewSaleCommand,
                Key.F3 => vm.CommandCenterVm.NewQuoteCommand,
                Key.F4 => vm.CommandCenterVm.FindPartsCommand,
                Key.F6 => vm.CommandCenterVm.ReceiveCommand,
                _ => null
            };
        }

        private void BarcodeScanBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key != Key.Enter || DataContext is not InvoiceTabsViewModel vm)
            {
                return;
            }

            if (vm.BarcodeModeVm.ResolveScanCommand.CanExecute(null))
            {
                vm.BarcodeModeVm.ResolveScanCommand.Execute(null);
                e.Handled = true;
            }
        }

        private async void InvoiceSearchResults_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (DataContext is not InvoiceTabsViewModel vm)
            {
                return;
            }

            if (sender is not DataGrid grid || grid.SelectedItem is not SalesInvoiceLookupDto selected)
            {
                return;
            }

            try
            {
                await vm.OpenInvoiceFromSearchAsync(selected);
            }
            catch (Exception ex)
            {
                CustomMessageBox.Show(ex.Message, "Invoices", "Error");
            }
        }
    }
}
