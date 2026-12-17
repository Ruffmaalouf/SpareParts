using SpareParts.Desktop.Abstractions.Dialogs;
using SpareParts.Desktop.Abstractions.Parts;
using SpareParts.Desktop.Wpf.Helpers;
using SpareParts.Desktop.Wpf.Pricing;
using SpareParts.Desktop.Wpf.ViewModels;
using SpareParts.Domain.Inventory;
using SpareParts.Domain.MasterData;
using System.Collections.ObjectModel;
using System.Windows.Input;

namespace SpareParts.Desktop.Wpf.Management
{
    public sealed class PartManagementViewModel : ManagementFeatureViewModelBase
    {
        private const int PartsPageSize = 100;
        private const string AllParts = "All";

        private static readonly IReadOnlyDictionary<string, string> StatusByFilter = new Dictionary<string, string>
        {
            ["Available"] = PartSearchStatus.Available,
            ["Reserved"] = PartSearchStatus.Reserved,
            ["Sold"] = PartSearchStatus.Sold,
            ["Low stock"] = PartSearchStatus.LowStock,
            ["Donor parts"] = PartSearchStatus.Donor,
            ["Demand matches"] = PartSearchStatus.Demand,
            ["Action needed"] = PartSearchStatus.Action,
            ["Margin watch"] = PartSearchStatus.MarginWatch
        };

        private readonly IManagementFeatureContext _ctx;
        private readonly IFilePickerService _filePickerService;
        private readonly IUserNotificationService _notificationService;
        private readonly IPartWorkspaceService _partWorkspaceService;
        private string _newPartCode = string.Empty;
        private string _newPartBarcode = string.Empty;
        private string _newPartName = string.Empty;
        private string _newPartOEM = string.Empty;
        private decimal _newPartCostPrice;
        private decimal _newPartSalePrice;
        private string _newPartAveragePrice = string.Empty;
        private string _newPartEstimatedMarketPrice = string.Empty;
        private string _newPartCurrency = "USD";
        private int _newPartMinStock;
        private int _newPartCategoryId = 1;
        private int? _newPartBrandId;
        private string _newPartNotes = string.Empty;
        private PartDto? _selectedPart;
        private SmartPricingCoachResult _pricingCoach = SmartPricingCoach.Evaluate(null);
        private bool _isGeneratingPartNotes;
        private bool _isImportingParts;
        private PartsSummaryDto _summary = new();
        private string _partFilterText = string.Empty;
        private string _partAvailabilityFilter = AllParts;

        public PartManagementViewModel(
            IManagementFeatureContext context,
            IFilePickerService filePickerService,
            IUserNotificationService notificationService,
            IPartWorkspaceService partWorkspaceService)
        {
            _ctx = context;
            _filePickerService = filePickerService;
            _notificationService = notificationService;
            _partWorkspaceService = partWorkspaceService;
            SaveCommand = new RelayCommand(_ => _ = SaveAsync());
            DeleteCommand = new RelayCommand(_ => _ = DeleteAsync());
            StartNewCommand = new RelayCommand(_ => StartNew());
            RefreshCommand = new RelayCommand(_ => _ = _ctx.RefreshAsync());
            ImportFromExcelCommand = new RelayCommand(_ => _ = ImportFromExcelAsync());
            GeneratePartNotesCommand = new RelayCommand(_ => _ = GeneratePartNotesAsync());
            GenerateListingCommand = new RelayCommand(_ => OpenPartListingPackage());
            DuplicatePartDraftCommand = new RelayCommand(_ => DuplicateSelectedPartDraft());
            PartList = new PartPageList(
                request => _ctx.Coordinator.SearchPartsAsync(request),
                BuildPartSearch,
                PartsPageSize,
                ex => _ctx.SetStatus($"✗ Could not load parts: {ex.Message}", false));
            PartList.PageApplied += (_, isFirstPage) => OnPartPageApplied(isFirstPage);
        }

        /// <summary>The parts of the current search, one page at a time.</summary>
        public PartPageList PartList { get; }

        public ObservableCollection<PartSearchItemDto> FilteredParts => PartList.Items;
        public IReadOnlyList<string> PartAvailabilityFilters { get; } = [AllParts, .. StatusByFilter.Keys];
        public ObservableCollection<CategoryDto> Categories { get; } = new BulkObservableCollection<CategoryDto>();
        public ObservableCollection<BrandDto> BrandOptions { get; } = new BulkObservableCollection<BrandDto>();
        public ObservableCollection<CurrencyRateDto> CurrencyRates { get; } = new BulkObservableCollection<CurrencyRateDto>();
        public ICommand SaveCommand { get; }
        public ICommand DeleteCommand { get; }
        public ICommand StartNewCommand { get; }
        public ICommand RefreshCommand { get; }
        public ICommand ImportFromExcelCommand { get; }
        public ICommand GeneratePartNotesCommand { get; }
        public ICommand GenerateListingCommand { get; }
        public ICommand DuplicatePartDraftCommand { get; }

        public bool IsGeneratingPartNotes
        {
            get => _isGeneratingPartNotes;
            private set
            {
                if (!SetProperty(ref _isGeneratingPartNotes, value))
                {
                    return;
                }

                OnPropertyChanged(nameof(PartAiButtonText));
            }
        }

        public bool IsImportingParts
        {
            get => _isImportingParts;
            private set
            {
                if (!SetProperty(ref _isImportingParts, value))
                {
                    return;
                }

                OnPropertyChanged(nameof(PartImportButtonText));
            }
        }

        public string PartAiButtonText => IsGeneratingPartNotes ? "AI is drafting notes..." : "✨ Draft Notes with AI";
        public string PartImportButtonText => IsImportingParts ? "Importing workbook..." : "⬆ Import Parts from Excel";
        public string SmartPricingCoachMessage => _pricingCoach.Message;
        public string SmartPricingCoachBadge => _pricingCoach.Badge;
        public string SmartPricingCoachTone => _pricingCoach.Tone;


        public void LoadReferenceData(
            IEnumerable<CategoryDto> categories,
            IEnumerable<BrandDto> brands,
            IEnumerable<CurrencyRateDto> currencyRates)
        {
            Replace(Categories, categories);
            Replace(BrandOptions, brands);
            Replace(CurrencyRates, currencyRates);
        }

        /// <summary>Loads the counts over every part and the first page of the current search.</summary>
        public async Task LoadPartsAsync()
        {
            var summaryTask = _ctx.Coordinator.GetPartsSummaryAsync();
            await Task.WhenAll(summaryTask, PartList.LoadAsync());

            _summary = summaryTask.Result;
            OnPropertyChanged(nameof(TotalPartCount));
            OnPropertyChanged(nameof(AvailablePartCount));
            OnPropertyChanged(nameof(ReservedPartCount));
            OnPropertyChanged(nameof(SoldPartCount));
            OnPropertyChanged(nameof(LowStockPartCount));
            OnPropertyChanged(nameof(DonorPartCount));
            OnPropertyChanged(nameof(DemandMatchPartCount));
            OnPropertyChanged(nameof(ActionNeededPartCount));
            OnPropertyChanged(nameof(InventoryBoardSummary));
            OnPropertyChanged(nameof(TodayFocusSummary));
        }

        public string PartFilterText
        {
            get => _partFilterText;
            set
            {
                if (SetProperty(ref _partFilterText, value ?? string.Empty))
                {
                    PartList.LoadSoon();
                }
            }
        }

        public string PartAvailabilityFilter
        {
            get => _partAvailabilityFilter;
            set
            {
                if (SetProperty(ref _partAvailabilityFilter, string.IsNullOrWhiteSpace(value) ? AllParts : value))
                {
                    PartList.LoadSoon();
                }
            }
        }

        public int TotalPartCount => _summary.Total;
        public int AvailablePartCount => _summary.Available;
        public int ReservedPartCount => _summary.Reserved;
        public int SoldPartCount => _summary.Sold;
        public int LowStockPartCount => _summary.LowStock;
        public int DonorPartCount => _summary.DonorParts;
        public int DemandMatchPartCount => _summary.Demand;
        public int ActionNeededPartCount => _summary.Action;

        public string InventoryBoardSummary =>
            $"{PartList.TotalCount:N0} match from {TotalPartCount:N0}. {AvailablePartCount:N0} available, {ReservedPartCount:N0} reserved, {LowStockPartCount:N0} low-stock, {DemandMatchPartCount:N0} with demand.";

        public string TodayFocusSummary =>
            $"{ActionNeededPartCount:N0} action parts: {DemandMatchPartCount:N0} demand matches, {LowStockPartCount:N0} low-stock, {_summary.MarginWatch:N0} margin watch.";

        public string SelectedPartStockSummary => SelectedPart == null
            ? "Select a part to review stock, reservation, and donor status."
            : $"{SelectedPart.AvailableQuantity:N0} available, {SelectedPart.ReservedQuantity:N0} reserved, {SelectedPart.StockQuantity:N0} on hand.";

        public string SelectedPartPriceSummary => SelectedPart == null
            ? "No selected price."
            : $"{SelectedPart.Currency} sale {SelectedPart.SalePrice:N2}, cost {SelectedPart.CostPrice:N2}, min stock {SelectedPart.MinStock:N0}.";

        public string SelectedPartDonorSummary => SelectedPart?.UsedCarId is int usedCarId
            ? $"Linked to donor car #{usedCarId}."
            : "Standalone inventory item.";

        public string SelectedPartDemandSummary => SelectedPart == null
            ? "No selected demand signal."
            : SelectedDemandCount == 0
                ? "No active customer demand match."
                : $"{SelectedDemandCount:N0} active customer demand match{(SelectedDemandCount == 1 ? string.Empty : "es")}.";

        public string SelectedPartActionSummary => SelectedPart == null
            ? "No selected action."
            : GetPartActionLabel(SelectedPart, SelectedDemandCount);

        private int SelectedDemandCount => (SelectedPart as PartSearchItemDto)?.DemandCount ?? 0;

        public string NewPartCode
        {
            get => _newPartCode;
            set => SetProperty(ref _newPartCode, value);
        }

        public string NewPartBarcode
        {
            get => _newPartBarcode;
            set => SetProperty(ref _newPartBarcode, value);
        }

        public string NewPartName
        {
            get => _newPartName;
            set => SetProperty(ref _newPartName, value);
        }

        public string NewPartOEM
        {
            get => _newPartOEM;
            set => SetProperty(ref _newPartOEM, value);
        }

        public decimal NewPartCostPrice
        {
            get => _newPartCostPrice;
            set
            {
                if (SetProperty(ref _newPartCostPrice, value))
                {
                    UpdatePricingCoach();
                }
            }
        }

        public decimal NewPartSalePrice
        {
            get => _newPartSalePrice;
            set
            {
                if (SetProperty(ref _newPartSalePrice, value))
                {
                    UpdatePricingCoach();
                }
            }
        }

        public string NewPartAveragePrice
        {
            get => _newPartAveragePrice;
            set
            {
                if (SetProperty(ref _newPartAveragePrice, value))
                {
                    UpdatePricingCoach();
                }
            }
        }

        public string NewPartEstimatedMarketPrice
        {
            get => _newPartEstimatedMarketPrice;
            set
            {
                if (SetProperty(ref _newPartEstimatedMarketPrice, value))
                {
                    UpdatePricingCoach();
                }
            }
        }

        public string NewPartCurrency
        {
            get => _newPartCurrency;
            set
            {
                if (SetProperty(ref _newPartCurrency, value))
                {
                    UpdatePricingCoach();
                }
            }
        }

        public int NewPartMinStock
        {
            get => _newPartMinStock;
            set
            {
                if (SetProperty(ref _newPartMinStock, value))
                {
                    UpdatePricingCoach();
                }
            }
        }

        public int NewPartCategoryId
        {
            get => _newPartCategoryId;
            set => SetProperty(ref _newPartCategoryId, value);
        }

        public int? NewPartBrandId
        {
            get => _newPartBrandId;
            set => SetProperty(ref _newPartBrandId, value);
        }

        public string NewPartNotes
        {
            get => _newPartNotes;
            set => SetProperty(ref _newPartNotes, value);
        }

        public PartDto? SelectedPart
        {
            get => _selectedPart;
            set
            {
                // The table drops its selection while its rows are swapped; the part being edited stays.
                if ((value == null && PartList.IsApplying) || !SetProperty(ref _selectedPart, value))
                {
                    return;
                }

                OnPropertyChanged(nameof(SelectedPartStockSummary));
                OnPropertyChanged(nameof(SelectedPartPriceSummary));
                OnPropertyChanged(nameof(SelectedPartDonorSummary));
                OnPropertyChanged(nameof(SelectedPartDemandSummary));
                OnPropertyChanged(nameof(SelectedPartActionSummary));

                if (value != null)
                {
                    PopulateForm(value);
                }
                else
                {
                    UpdatePricingCoach();
                }
            }
        }

        public void PopulateForm(PartDto p)
        {
            NewPartCode = p.InternalCode;
            NewPartBarcode = p.Barcode ?? string.Empty;
            NewPartName = p.Name;
            NewPartOEM = p.OEMNumber ?? string.Empty;
            NewPartCategoryId = p.CategoryId;
            NewPartBrandId = p.BrandId;
            NewPartCostPrice = p.CostPrice;
            NewPartSalePrice = p.SalePrice;
            NewPartAveragePrice = p.AveragePrice?.ToString("0.##") ?? string.Empty;
            NewPartEstimatedMarketPrice = p.EstimatedMarketPrice?.ToString("0.##") ?? string.Empty;
            NewPartCurrency = p.Currency;
            NewPartMinStock = p.MinStock;
            NewPartNotes = p.Notes ?? string.Empty;
            UpdatePricingCoach();
        }

        public void ClearForm(string defaultCurrencyCode = "USD")
        {
            NewPartCode = NewPartBarcode = NewPartName = NewPartOEM = NewPartAveragePrice = NewPartEstimatedMarketPrice = NewPartNotes = string.Empty;
            NewPartCostPrice = NewPartSalePrice = 0;
            NewPartCurrency = defaultCurrencyCode;
            NewPartMinStock = 0;
            NewPartCategoryId = 1;
            NewPartBrandId = null;
            SelectedPart = null;
            UpdatePricingCoach();
        }

        public void StartNew() => ClearForm(_ctx.GetDefaultCurrencyCode());

        private async Task SaveAsync()
        {
            var result = await _ctx.Coordinator.SavePartAsync(this);
            _ctx.SetStatus(result.Message, result.Success);
            if (!result.Success) return;
            await _ctx.RefreshAsync();
            StartNew();
        }

        private async Task DeleteAsync()
        {
            var result = await _ctx.Coordinator.DeletePartAsync(SelectedPart);
            _ctx.SetStatus(result.Message, result.Success);
            if (!result.Success) return;
            await _ctx.RefreshAsync();
            StartNew();
        }

        private PartSearchRequest BuildPartSearch() => new()
        {
            Q = PartPageList.ToQuery(PartFilterText),
            Wide = true,
            Status = StatusByFilter.GetValueOrDefault(PartAvailabilityFilter),
            Sort = PartSearchSort.Urgent,
            WithDemand = true
        };

        private void OnPartPageApplied(bool isFirstPage)
        {
            OnPropertyChanged(nameof(InventoryBoardSummary));
            if (isFirstPage && PartList.Find(_selectedPart?.Id) is { } reloaded && !ReferenceEquals(reloaded, _selectedPart))
            {
                // Marks the row again without touching what is typed in the form.
                _selectedPart = reloaded;
                OnPropertyChanged(nameof(SelectedPart));
            }
        }

        private void DuplicateSelectedPartDraft()
        {
            if (SelectedPart is not { } source)
            {
                _ctx.SetStatus("Select a part before creating a duplicate draft.", false);
                return;
            }

            PopulateForm(source);
            NewPartCode = string.IsNullOrWhiteSpace(source.InternalCode) ? string.Empty : $"{source.InternalCode}-COPY";
            NewPartBarcode = string.Empty;
            SelectedPart = null;
            _ctx.SetStatus("Duplicate draft prepared. Review the code, barcode, donor link, and pricing before saving.", true);
        }

        private static string GetPartActionLabel(PartDto part, int demandCount)
        {
            var plural = demandCount == 1 ? string.Empty : "es";
            if (demandCount > 0 && part.AvailableQuantity <= 0 && part.ReservedQuantity <= 0)
            {
                return $"Source now: {demandCount:N0} active demand match{plural} without ready stock.";
            }

            if (demandCount > 0 && part.AvailableQuantity > 0)
            {
                return $"Quote now: {demandCount:N0} demand match{plural} can be served from stock.";
            }

            if (part.AvailableQuantity <= part.MinStock)
            {
                return $"Reorder soon: available stock is at or below minimum ({part.MinStock:N0}).";
            }

            return IsMarginWatch(part)
                ? "Margin watch: price is missing, below market, or too close to cost."
                : "Ready: no urgent demand, source, stock, or margin signal.";
        }

        private static bool IsMarginWatch(PartDto part)
        {
            if (part.SalePrice <= 0m)
            {
                return true;
            }

            if (part.CostPrice > 0m && (part.SalePrice - part.CostPrice) / part.SalePrice < 0.22m)
            {
                return true;
            }

            var market = part.EstimatedMarketPrice is > 0m ? part.EstimatedMarketPrice.Value : part.AveragePrice ?? 0m;
            return market > 0m && part.SalePrice < market * 0.9m;
        }

        private void OpenPartListingPackage()
        {
            if (SelectedPart is not { Id: > 0 } part)
            {
                _notificationService.Show("Select a part row first, then generate its listing package.", "Listing Package", NotificationKind.Warning);
                return;
            }

            _partWorkspaceService.OpenListingPackage(new PartWorkspaceRequest
            {
                PartId = part.Id,
                PartName = part.Name
            });
        }

        private async Task GeneratePartNotesAsync()
        {
            if (IsGeneratingPartNotes) return;
            IsGeneratingPartNotes = true;
            _ctx.SetStatus("Drafting part notes with AI…", true);
            try
            {
                var categoryLookup = Categories.ToDictionary(item => item.Id, item => item.Name);
                var brandLookup = BrandOptions.ToDictionary(item => item.Id, item => item.Name);
                var result = await _ctx.Coordinator.GeneratePartNotesAsync(this, categoryLookup, brandLookup);
                _ctx.SetStatus(result.Message, result.Success);
            }
            finally
            {
                IsGeneratingPartNotes = false;
            }
        }

        private async Task ImportFromExcelAsync()
        {
            if (IsImportingParts) return;

            var filePath = _filePickerService
                .PickFiles(new FilePickerRequest
                {
                    Filter = "Excel workbook|*.xlsx",
                    AllowMultiple = false,
                    Title = "Import parts from Excel"
                })
                .FirstOrDefault();

            if (string.IsNullOrWhiteSpace(filePath)) return;

            IsImportingParts = true;
            _ctx.SetStatus("Importing parts from Excel…", true);
            try
            {
                var result = await _ctx.Coordinator.ImportPartsFromExcelAsync(filePath, Categories.ToList(), BrandOptions.ToList());
                _ctx.SetStatus(result.SummaryMessage, result.HasImportedRows);

                if (result.HasImportedRows)
                {
                    await _ctx.RefreshAsync();
                    StartNew();
                }

                _notificationService.Show(
                    result.ToDialogMessage(),
                    "Parts Import",
                    result.HasErrors
                        ? (result.HasImportedRows ? NotificationKind.Warning : NotificationKind.Error)
                        : NotificationKind.Success);
            }
            finally
            {
                IsImportingParts = false;
            }
        }

        private static void Replace<T>(ObservableCollection<T> target, IEnumerable<T> source)
            => target.ReplaceWith(source);

        private void UpdatePricingCoach()
        {
            var averagePrice = SmartPricingCoach.ParseAveragePrice(NewPartEstimatedMarketPrice)
                ?? SmartPricingCoach.ParseAveragePrice(NewPartAveragePrice);
            var availableQuantity = SelectedPart?.AvailableQuantity ?? SelectedPart?.StockQuantity ?? 0;
            _pricingCoach = SmartPricingCoach.Evaluate(
                NewPartCostPrice,
                NewPartSalePrice,
                averagePrice,
                NewPartCurrency,
                availableQuantity,
                NewPartMinStock);
            OnPropertyChanged(nameof(SmartPricingCoachMessage));
            OnPropertyChanged(nameof(SmartPricingCoachBadge));
            OnPropertyChanged(nameof(SmartPricingCoachTone));
        }
    }
}
