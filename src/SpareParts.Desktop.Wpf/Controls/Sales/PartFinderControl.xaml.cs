using SpareParts.Desktop.Wpf.Helpers;
using SpareParts.Desktop.Wpf.ViewModels;
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Threading;

namespace SpareParts.Desktop.Wpf
{
    /// <summary>
    /// Part search of the sale screen. All data and state live in the bound <see cref="PartFinderViewModel"/>;
    /// this code-behind handles only the keyboard and where the cursor goes.
    /// </summary>
    public partial class PartFinderControl : UserControl
    {
        public PartFinderControl()
        {
            InitializeComponent();
            IsVisibleChanged += OnIsVisibleChanged;
            DataContextChanged += (_, _) => Open();
        }

        private PartFinderViewModel? ViewModel => DataContext as PartFinderViewModel;

        private void OnIsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e) => Open();

        private void Open()
        {
            if (!IsVisible || ViewModel == null) return;
            ViewModel.OpenAsync().SafeFireAndForget(Report);
            FocusSearch(selectText: false);
        }

        private void FocusSearch(bool selectText)
            => Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(() =>
            {
                if (!IsVisible) return;
                SearchBox.Focus();
                if (selectText) SearchBox.SelectAll();
            }));

        private void SearchBox_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (ViewModel == null) return;

            switch (e.Key)
            {
                case Key.Down:
                    ViewModel.MoveSelection(1);
                    e.Handled = true;
                    break;
                case Key.Up:
                    ViewModel.MoveSelection(-1);
                    e.Handled = true;
                    break;
                case Key.Enter:
                    e.Handled = true;
                    if (!e.IsRepeat) SubmitAsync(ViewModel);
                    break;
                case Key.Escape when ViewModel.HasQuery:
                    ViewModel.Query = string.Empty;
                    e.Handled = true;
                    break;
            }
        }

        private async void SubmitAsync(PartFinderViewModel viewModel)
        {
            try
            {
                // After an exact number the text is selected, so the next scan replaces it.
                if (await viewModel.SubmitAsync() && SearchBox.IsKeyboardFocused) SearchBox.SelectAll();
            }
            catch (Exception ex)
            {
                Report(ex);
            }
        }

        private void ClearButton_Click(object sender, RoutedEventArgs e) => ClearAndFocus();

        private void ScanButton_Click(object sender, RoutedEventArgs e)
        {
            ClearAndFocus();
            AppNotificationCenter.Instance.Publish("Ready. Scan the barcode now.", true);
        }

        private void ClearAndFocus()
        {
            if (ViewModel != null) ViewModel.Query = string.Empty;
            FocusSearch(selectText: false);
        }

        // These chips only show an active filter; a click removes it, so they never turn "off" themselves.
        private void FilterChip_Click(object sender, RoutedEventArgs e) => ((ToggleButton)sender).IsChecked = true;

        private void PartList_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (PartList.SelectedItem != null) PartList.ScrollIntoView(PartList.SelectedItem);
        }

        private void PriceBox_IsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            if (sender is not TextBox box) return;
            if (box.IsVisible)
            {
                Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(() =>
                {
                    box.Focus();
                    box.SelectAll();
                }));
            }
            else if (IsVisible && Keyboard.FocusedElement is null or Window)
            {
                FocusSearch(selectText: true);
            }
        }

        private void PriceBox_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (ViewModel == null || sender is not TextBox { DataContext: PartFinderRow row }) return;

            if (e.Key == Key.Enter)
            {
                ViewModel.SavePriceCommand.Execute(row);
                e.Handled = true;
            }
            else if (e.Key == Key.Escape)
            {
                ViewModel.CancelPriceCommand.Execute(row);
                FocusSearch(selectText: true);
                e.Handled = true;
            }
        }

        private static void Report(Exception ex)
            => AppNotificationCenter.Instance.Publish($"Part search stopped: {ex.Message}", false);
    }
}
