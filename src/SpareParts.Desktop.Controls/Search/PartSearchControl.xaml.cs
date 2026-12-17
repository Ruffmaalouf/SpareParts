using SpareParts.Domain.Inventory;
using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace SpareParts.Desktop.Wpf
{
    public partial class PartSearchControl : UserControl
    {

        private readonly IPartsApiClient _partsApi;
        private const int ResultSize = 30;
        private const int DebounceMilliseconds = 200;

        private int _searchVersion;
        private int _shownVersion;
        private int? _shownPartId;
        private int _totalCount;
        private bool _suppressClose;

        // ── Dependency Properties ─────────────────────────────────────────────

        public static readonly DependencyProperty SelectedPartIdProperty =
            DependencyProperty.Register(
                nameof(SelectedPartId), typeof(int?), typeof(PartSearchControl),
                new FrameworkPropertyMetadata(null,
                    FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                    OnSelectedPartIdChanged));

        public int? SelectedPartId
        {
            get => (int?)GetValue(SelectedPartIdProperty);
            set => SetValue(SelectedPartIdProperty, value);
        }

        private static void OnSelectedPartIdChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is not PartSearchControl control) return;
            var value = e.NewValue as int?;
            if (e.NewValue is int id)
            {
                value = id;
            }

            if (!value.HasValue || value.Value <= 0)
            {
                control.ClearSelectionVisualState();
                return;
            }

            _ = control.ApplyExternalSelectionAsync(value);
        }

        public static readonly DependencyProperty SelectedPartPriceProperty =
            DependencyProperty.Register(
                nameof(SelectedPartPrice), typeof(decimal), typeof(PartSearchControl),
                new FrameworkPropertyMetadata(0m,
                    FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));

        public decimal SelectedPartPrice
        {
            get => (decimal)GetValue(SelectedPartPriceProperty);
            set => SetValue(SelectedPartPriceProperty, value);
        }

        public static readonly DependencyProperty SelectedPartCostPriceProperty =
            DependencyProperty.Register(
                nameof(SelectedPartCostPrice), typeof(decimal), typeof(PartSearchControl),
                new FrameworkPropertyMetadata(0m,
                    FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));

        public decimal SelectedPartCostPrice
        {
            get => (decimal)GetValue(SelectedPartCostPriceProperty);
            set => SetValue(SelectedPartCostPriceProperty, value);
        }

        /// <summary>Bound to InvoiceTabViewModel.NewPartDescription so the grid shows the name.</summary>
        public static readonly DependencyProperty SelectedPartDescriptionProperty =
            DependencyProperty.Register(
                nameof(SelectedPartDescription), typeof(string), typeof(PartSearchControl),
                new FrameworkPropertyMetadata(string.Empty,
                    FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));

        public string SelectedPartDescription
        {
            get => (string)GetValue(SelectedPartDescriptionProperty);
            set => SetValue(SelectedPartDescriptionProperty, value);
        }

        public static readonly DependencyProperty PartSearchTextProperty =
            DependencyProperty.Register(nameof(PartSearchText), typeof(string),
                typeof(PartSearchControl), new PropertyMetadata(string.Empty));

        public string PartSearchText
        {
            get => (string)GetValue(PartSearchTextProperty);
            set => SetValue(PartSearchTextProperty, value);
        }

        public static readonly DependencyProperty FilteredPartsProperty =
            DependencyProperty.Register(nameof(FilteredParts),
                typeof(ObservableCollection<PartSearchItemDto>), typeof(PartSearchControl),
                new PropertyMetadata(null));

        public ObservableCollection<PartSearchItemDto> FilteredParts
        {
            get => (ObservableCollection<PartSearchItemDto>)GetValue(FilteredPartsProperty);
            set => SetValue(FilteredPartsProperty, value);
        }

        // ── Constructor ───────────────────────────────────────────────────────

        public PartSearchControl() : this(ServiceLocator.Resolve<IPartsApiClient>())
        {
        }

        public PartSearchControl(IPartsApiClient partsApi)
        {
            InitializeComponent();
            _partsApi = partsApi;
            FilteredParts = new ObservableCollection<PartSearchItemDto>();
            Loaded += OnLoaded;
            Unloaded += OnUnloaded;
        }

        private async void OnLoaded(object sender, RoutedEventArgs e)
        {
            AttachMainWindowHandler();
            await ApplyExternalSelectionAsync(SelectedPartId);
        }

        private void OnUnloaded(object sender, RoutedEventArgs e)
        {
            DetachMainWindowHandler();
        }

        private void AttachMainWindowHandler()
        {
            if (Application.Current?.MainWindow == null)
            {
                return;
            }

            Application.Current.MainWindow.PreviewMouseDown -= MainWindow_PreviewMouseDown;
            Application.Current.MainWindow.PreviewMouseDown += MainWindow_PreviewMouseDown;
        }

        private void DetachMainWindowHandler()
        {
            if (Application.Current?.MainWindow == null)
            {
                return;
            }

            Application.Current.MainWindow.PreviewMouseDown -= MainWindow_PreviewMouseDown;
        }

        private void MainWindow_PreviewMouseDown(object sender, MouseButtonEventArgs e)
        {
            if (!ResultsPopup.IsOpen) return;
            if (_suppressClose) { _suppressClose = false; return; }
            var hit = e.OriginalSource as DependencyObject;
            if (IsInsideControl(hit)) return;
            ClosePopup();
        }

        private bool IsInsideControl(DependencyObject? d)
        {
            while (d != null)
            {
                if (d == InputPill || d == ResultsPopup) return true;
                if (d is System.Windows.Controls.Primitives.Popup) return true;
                d = SearchTreeHelper.GetParent(d);
            }
            return false;
        }

        // ── Event Handlers ────────────────────────────────────────────────────

        private void SearchButton_Click(object sender, RoutedEventArgs e)
        {
            _suppressClose = true;
            _ = SearchAndFocusListAsync();
        }

        private void SearchBox_GotFocus(object sender, RoutedEventArgs e)
        {
            HidePlaceholder();
            InputPill.BorderBrush = (Brush)FindResource("AccentBrush");
            InputPill.BorderThickness = new Thickness(1);
        }

        private void SearchBox_LostFocus(object sender, RoutedEventArgs e)
        {
            // Intentionally empty — popup is closed by MainWindow_PreviewMouseDown
        }

        private void SearchBox_KeyUp(object sender, KeyEventArgs e)
        {
            switch (e.Key)
            {
                case Key.Enter:
                    _ = SubmitAsync();
                    break;
                case Key.Escape:
                    ClosePopup();
                    RestorePillBorder();
                    break;
                case Key.Down when ResultsPopup.IsOpen:
                    _suppressClose = true;
                    ResultsList.Focus();
                    if (ResultsList.Items.Count > 0) ResultsList.SelectedIndex = 0;
                    break;
                case Key.Up or Key.Left or Key.Right or Key.Home or Key.End or Key.Tab or Key.LeftShift or Key.RightShift or Key.LeftCtrl or Key.RightCtrl:
                    break;
                default:
                    HidePlaceholder();
                    if (string.IsNullOrEmpty(SearchBox.Text)) ShowPlaceholder();
                    _ = SearchSoonAsync();
                    break;
            }
        }

        private void ResultItem_Click(object sender, MouseButtonEventArgs e)
        {
            _suppressClose = true;
            if (ResultsList.SelectedItem is PartSearchItemDto p) SelectPart(p);
        }

        private void ResultsList_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter && ResultsList.SelectedItem is PartSearchItemDto p) SelectPart(p);
            else if (e.Key == Key.Escape) { ClosePopup(); SearchBox.Focus(); }
        }

        private void ClearPart_Click(object sender, RoutedEventArgs e) => ClearSelection();

        // ── Core logic ────────────────────────────────────────────────────────

        private async Task SearchSoonAsync()
        {
            var version = ++_searchVersion;
            await Task.Delay(DebounceMilliseconds);
            if (version == _searchVersion) await SearchAsync(version);
        }

        private async Task<bool> SearchAsync(int version)
        {
            CountLabel.Text = "searching…";
            try
            {
                var result = await _partsApi.SearchPartsAsync(new PartSearchRequest
                {
                    Q = (PartSearchText ?? string.Empty).Trim(),
                    PageSize = ResultSize
                });
                if (version != _searchVersion) return false;

                _shownVersion = version;
                _totalCount = result.TotalCount;
                FilteredParts.Clear();
                foreach (var part in result.Items) FilteredParts.Add(part);
                EmptyStateText.Text = "No parts found";
                ShowResults();
                return true;
            }
            catch (Exception ex)
            {
                if (version != _searchVersion) return false;
                System.Diagnostics.Debug.WriteLine($"[PartSearch] {ex.Message}");
                FilteredParts.Clear();
                EmptyStateText.Text = "Couldn't load parts. Check your connection and try again.";
                ShowResults();
                CountLabel.Text = "load failed — tap search to retry";
                return false;
            }
        }

        private void ShowResults()
        {
            CountLabel.Text = FilteredParts.Count switch
            {
                0 => "no results",
                var shown when shown < _totalCount => $"{shown} of {_totalCount:N0} — type more to narrow",
                var shown => $"{shown} found"
            };
            EmptyState.Visibility = FilteredParts.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            ResultsList.Visibility = FilteredParts.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
            ResultsPopup.IsOpen = true;
        }

        private async Task SearchAndFocusListAsync()
        {
            if (await SearchAsync(++_searchVersion) && FilteredParts.Count > 0)
            {
                _suppressClose = true;
                ResultsList.Focus();
                ResultsList.SelectedIndex = 0;
            }
        }

        /// <summary>Enter: waits for the result of what was just typed or scanned, then takes the part when there is no doubt.</summary>
        private async Task SubmitAsync()
        {
            if (_shownVersion != _searchVersion && !await SearchAsync(++_searchVersion)) return;

            var match = FindExactScanMatch() ?? (FilteredParts.Count == 1 ? FilteredParts[0] : null);
            if (match != null)
            {
                SelectPart(match);
                return;
            }

            await SearchAndFocusListAsync();
        }

        private async Task ApplyExternalSelectionAsync(int? partId)
        {
            if (partId is not > 0 || partId == _shownPartId)
            {
                return;
            }

            try
            {
                var found = await _partsApi.SearchPartsAsync(new PartSearchRequest { PartId = partId });
                var part = found.Items.FirstOrDefault();
                if (part != null && SelectedPartId == partId) SelectPart(part);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[PartSearch] {ex.Message}");
            }
        }

        private PartSearchItemDto? FindExactScanMatch()
        {
            var q = Compact(PartSearchText);
            if (q.Length == 0) return null;

            var byCode = FilteredParts.FirstOrDefault(p => Compact(p.Barcode) == q || Compact(p.InternalCode) == q);
            if (byCode != null) return byCode;

            // Two cars can have the same manufacturer number; then the user chooses from the list.
            var byNumber = FilteredParts.Where(p => Compact(p.OEMNumber) == q).Take(2).ToList();
            return byNumber.Count == 1 ? byNumber[0] : null;
        }

        private static string Compact(string? value)
            => new((value ?? string.Empty).Where(char.IsLetterOrDigit).Select(char.ToUpperInvariant).ToArray());

        private void SelectPart(PartSearchItemDto part)
        {
            _searchVersion++;
            _shownPartId = part.Id;
            SelectedPartId = part.Id;
            SelectedPartPrice = part.SalePrice;
            SelectedPartCostPrice = part.CostPrice;
            SelectedPartDescription = part.Name;           // ← populates Description column

            SelectedNameInline.Text = $"{part.InternalCode} — {part.Name}";
            PriceLabel.Text = $"{part.SalePrice:N0} {part.Currency}";
            PriceLabel.Visibility = Visibility.Visible;

            SelectedIndicator.Visibility = Visibility.Visible;
            SearchIcon.Visibility = Visibility.Collapsed;
            SearchBtn.Visibility = Visibility.Collapsed;
            ClearBtn.Visibility = Visibility.Visible;

            InputPill.BorderBrush = (Brush)FindResource("AccentBrush");
            InputPill.BorderThickness = new Thickness(1);
            PartSearchText = string.Empty;
            SearchBox.Text = string.Empty;
            HidePlaceholder();
            ClosePopup();
        }

        private void ClearSelection()
        {
            SelectedPartId = null;
            SelectedPartPrice = 0;
            SelectedPartCostPrice = 0;
            SelectedPartDescription = string.Empty;

            ClearSelectionVisualState();
        }

        private void ClearSelectionVisualState()
        {
            _shownPartId = null;
            SelectedPartPrice = 0;
            SelectedPartCostPrice = 0;
            SelectedPartDescription = string.Empty;

            SelectedIndicator.Visibility = Visibility.Collapsed;
            SearchIcon.Visibility = Visibility.Visible;
            SelectedNameInline.Text = string.Empty;
            PriceLabel.Visibility = Visibility.Hidden;
            PriceLabel.Text = string.Empty;
            SearchBtn.Visibility = Visibility.Visible;
            ClearBtn.Visibility = Visibility.Collapsed;

            RestorePillBorder();
            ShowPlaceholder();
            SearchBox.Focus();
        }

        private void ClosePopup() { ResultsPopup.IsOpen = false; _suppressClose = false; }
        private void ShowPlaceholder() => Placeholder.Visibility = Visibility.Visible;
        private void HidePlaceholder() => Placeholder.Visibility = Visibility.Collapsed;
        private void RestorePillBorder()
        {
            InputPill.BorderBrush = (Brush)FindResource("BorderBrush");
            InputPill.BorderThickness = new Thickness(1);
        }
    }
}
