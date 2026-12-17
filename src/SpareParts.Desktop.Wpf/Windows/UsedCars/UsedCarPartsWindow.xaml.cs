using SpareParts.Desktop.Wpf.Helpers;
using SpareParts.Desktop.Wpf.Management;
using SpareParts.Desktop.Wpf.ViewModels;
using SpareParts.Domain.Inventory;
using Microsoft.Win32;
using SpareParts.Desktop.Abstractions.Dialogs;
using SpareParts.Desktop.Abstractions.UsedCars;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;

namespace SpareParts.Desktop.Wpf
{
    public partial class UsedCarPartsWindow : Window, INotifyPropertyChanged
    {
        private const int PartsPageSize = 100;

        private readonly ManagementCoordinator _coordinator;
        private readonly UsedCarWorkspaceRequest _request;
        private readonly IFilePickerService _filePickerService;
        private readonly IUserNotificationService _notificationService;
        private int _recommendationVersion;
        private PartDto? _selectedAvailablePart;
        private PartDto? _selectedAssignedPart;
        private string _searchText = string.Empty;
        private string _footerStatus = "Loading parts...";
        private bool _isBusy;

        public UsedCarPartsWindow(
            ManagementCoordinator coordinator,
            UsedCarWorkspaceRequest request,
            IFilePickerService filePickerService,
            IUserNotificationService notificationService)
        {
            InitializeComponent();
            _coordinator = coordinator;
            _request = request;
            AvailableList = new PartPageList(coordinator.SearchPartsAsync, BuildAvailableSearch, PartsPageSize, ShowSearchError);
            AssignedList = new PartPageList(coordinator.SearchPartsAsync, BuildAssignedSearch, PartsPageSize, ShowSearchError);
            AvailableList.PageApplied += (_, _) => OnAvailablePartsChanged();
            AssignedList.PageApplied += (_, _) => OnAssignedPartsChanged();
            _filePickerService = filePickerService;
            _notificationService = notificationService;
            DataContext = this;

            Loaded += async (_, _) => await LoadPartsAsync();
        }

        public PartPageList AvailableList { get; }

        public PartPageList AssignedList { get; }

        public ObservableCollection<PartSearchItemDto> AvailableParts => AvailableList.Items;

        public ObservableCollection<PartSearchItemDto> AssignedParts => AssignedList.Items;

        public ObservableCollection<UsedCarPartRecommendation> RecommendedParts { get; } = new();

        public string WindowTitle => $"Used Car Parts - {_request.UsedCarName}";

        public string WindowSubtitle => $"Used car #{_request.UsedCarId} - manage linked parts from the main parts table";

        public string SearchText
        {
            get => _searchText;
            set
            {
                if (_searchText == value)
                {
                    return;
                }

                _searchText = value;
                OnPropertyChanged(nameof(SearchText));
                OnPropertyChanged(nameof(SearchSummary));
                AvailableList.LoadSoon();
                AssignedList.LoadSoon();
                RefreshRecommendationsSoonAsync().SafeFireAndForget(ShowSearchError);
            }
        }

        public PartDto? SelectedAvailablePart
        {
            get => _selectedAvailablePart;
            set
            {
                if (_selectedAvailablePart == value || (value == null && AvailableList.IsApplying))
                {
                    return;
                }

                _selectedAvailablePart = value;
                OnPropertyChanged(nameof(SelectedAvailablePart));
                OnPropertyChanged(nameof(CanAssignPart));
                OnPropertyChanged(nameof(SelectedPartSummary));
            }
        }

        public PartDto? SelectedAssignedPart
        {
            get => _selectedAssignedPart;
            set
            {
                if (_selectedAssignedPart == value || (value == null && AssignedList.IsApplying))
                {
                    return;
                }

                _selectedAssignedPart = value;
                OnPropertyChanged(nameof(SelectedAssignedPart));
                OnPropertyChanged(nameof(CanRemovePart));
                OnPropertyChanged(nameof(SelectedPartSummary));
            }
        }

        public bool HasAvailableParts => AvailableParts.Count > 0;

        public bool HasAssignedParts => AssignedParts.Count > 0;

        public bool HasRecommendedParts => RecommendedParts.Count > 0;

        public bool CanAssignPart => !_isBusy && SelectedAvailablePart is { Id: > 0 };

        public bool CanRemovePart => !_isBusy && SelectedAssignedPart is { Id: > 0 };

        public bool CanImportParts => !_isBusy;

        public string AvailableSummary => $"{AvailableList.TotalCount:N0} unassigned part(s) available to link.";

        public string AssignedSummary => $"{AssignedList.TotalCount:N0} part(s) currently linked to this used car.";

        public string RecommendationSummary => HasRecommendedParts
            ? $"{RecommendedParts.Count} high-value next part(s) from the current list."
            : "No stocked parts match the current list.";

        public string SearchSummary => string.IsNullOrWhiteSpace(SearchText)
            ? "Search by code, name, or OEM number."
            : $"Filtered by \"{SearchText.Trim()}\".";

        public string SelectedPartSummary
        {
            get
            {
                if (SelectedAvailablePart != null)
                {
                    return $"Ready to assign: {SelectedAvailablePart.InternalCode} - {SelectedAvailablePart.Name}";
                }

                if (SelectedAssignedPart != null)
                {
                    return $"Ready to remove: {SelectedAssignedPart.InternalCode} - {SelectedAssignedPart.Name}";
                }

                return "Select a part from either list to assign or remove it.";
            }
        }

        public string FooterStatus
        {
            get => _footerStatus;
            private set
            {
                if (_footerStatus == value)
                {
                    return;
                }

                _footerStatus = value;
                OnPropertyChanged(nameof(FooterStatus));
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        private async void Refresh_Click(object sender, RoutedEventArgs e)
        {
            await LoadPartsAsync();
        }

        private async void ImportExcel_Click(object sender, RoutedEventArgs e)
        {
            if (_isBusy)
            {
                return;
            }

            var filePath = _filePickerService
                .PickFiles(new FilePickerRequest
                {
                    Filter = "Excel workbook|*.xlsx",
                    AllowMultiple = false,
                    Title = "Import Used Parts From Excel"
                })
                .FirstOrDefault();

            if (string.IsNullOrWhiteSpace(filePath))
            {
                return;
            }

            try
            {
                SetBusy(true, "Importing parts from Excel...");

                var result = await _coordinator.ImportPartsFromExcelAsync(filePath);

                if (result.HasImportedRows)
                {
                    await LoadPartsAsync();
                }

                FooterStatus = result.SummaryMessage;
                _notificationService.Show(
                    result.ToDialogMessage(),
                    "Used Car Parts",
                    result.HasErrors ? NotificationKind.Warning : NotificationKind.Success);
            }
            catch (Exception ex)
            {
                FooterStatus = "Import failed.";
                _notificationService.Show(ex.Message, "Used Car Parts", NotificationKind.Error);
            }
            finally
            {
                SetBusy(false);
            }
        }

        private async void AssignSelected_Click(object sender, RoutedEventArgs e)
        {
            if (SelectedAvailablePart is not { Id: > 0 } part)
            {
                _notificationService.Show("Select an available part first.", "Used Car Parts", NotificationKind.Warning);
                return;
            }

            try
            {
                SetBusy(true, "Assigning part...");
                await _coordinator.SetPartUsedCarAsync(part.Id, _request.UsedCarId);
                await LoadPartsAsync();
                FooterStatus = $"Assigned part {part.InternalCode} to used car #{_request.UsedCarId}.";
            }
            catch (Exception ex)
            {
                FooterStatus = "Assign failed.";
                _notificationService.Show(ex.Message, "Used Car Parts", NotificationKind.Error);
            }
            finally
            {
                SetBusy(false);
            }
        }

        private async void RemoveSelected_Click(object sender, RoutedEventArgs e)
        {
            if (SelectedAssignedPart is not { Id: > 0 } part)
            {
                _notificationService.Show("Select an assigned part first.", "Used Car Parts", NotificationKind.Warning);
                return;
            }

            try
            {
                SetBusy(true, "Removing part...");
                await _coordinator.SetPartUsedCarAsync(part.Id, null);
                await LoadPartsAsync();
                FooterStatus = $"Removed part {part.InternalCode} from used car #{_request.UsedCarId}.";
            }
            catch (Exception ex)
            {
                FooterStatus = "Remove failed.";
                _notificationService.Show(ex.Message, "Used Car Parts", NotificationKind.Error);
            }
            finally
            {
                SetBusy(false);
            }
        }

        private void Close_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private async void SelectRecommendation_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as FrameworkElement)?.DataContext is not UsedCarPartRecommendation recommendation)
            {
                return;
            }

            try
            {
                if (recommendation.IsAssigned)
                {
                    SelectedAssignedPart = await AssignedList.ShowPartAsync(recommendation.PartId);
                    SelectedAvailablePart = null;
                    return;
                }

                SelectedAvailablePart = await AvailableList.ShowPartAsync(recommendation.PartId);
                SelectedAssignedPart = null;
            }
            catch (Exception ex)
            {
                ShowSearchError(ex);
            }
        }

        private async Task LoadPartsAsync()
        {
            try
            {
                SetBusy(true, "Refreshing linked parts...");

                await Task.WhenAll(
                    AvailableList.LoadAsync(),
                    AssignedList.LoadAsync(),
                    RefreshRecommendationsAsync(++_recommendationVersion));
                FooterStatus = "Parts ready.";
            }
            catch (Exception ex)
            {
                FooterStatus = "Unable to load parts.";
                _notificationService.Show(ex.Message, "Used Car Parts", NotificationKind.Error);
            }
            finally
            {
                SetBusy(false);
            }
        }

        private PartSearchRequest BuildAvailableSearch() => new()
        {
            Q = PartPageList.ToQuery(SearchText),
            Unassigned = true,
            Sort = PartSearchSort.Code
        };

        private PartSearchRequest BuildAssignedSearch() => new()
        {
            Q = PartPageList.ToQuery(SearchText),
            UsedCarId = _request.UsedCarId,
            Sort = PartSearchSort.Code
        };

        private void OnAvailablePartsChanged()
        {
            SelectedAvailablePart = AvailableList.Find(SelectedAvailablePart?.Id);
            OnPropertyChanged(nameof(HasAvailableParts));
            OnPropertyChanged(nameof(AvailableSummary));
        }

        private void OnAssignedPartsChanged()
        {
            SelectedAssignedPart = AssignedList.Find(SelectedAssignedPart?.Id);
            OnPropertyChanged(nameof(HasAssignedParts));
            OnPropertyChanged(nameof(AssignedSummary));
        }

        private void ShowSearchError(Exception ex)
            => FooterStatus = $"Could not load parts: {ex.Message}";

        private async Task RefreshRecommendationsSoonAsync()
        {
            var version = ++_recommendationVersion;
            await Task.Delay(200);
            if (version == _recommendationVersion)
            {
                await RefreshRecommendationsAsync(version);
            }
        }

        private async Task RefreshRecommendationsAsync(int version)
        {
            var (assigned, available) = await LoadRecommendationCandidatesAsync();
            if (version != _recommendationVersion)
            {
                return;
            }

            var recommendations = assigned
                .Select(part => UsedCarPartRecommendation.FromPart(part, isAssigned: true))
                .Concat(available.Select(part => UsedCarPartRecommendation.FromPart(part, isAssigned: false)))
                .Where(recommendation => recommendation.QuantityAvailable > 0 && recommendation.SalePrice > 0m)
                .OrderByDescending(recommendation => recommendation.Score)
                .ThenByDescending(recommendation => recommendation.MarginValue)
                .ThenBy(recommendation => recommendation.Name, StringComparer.OrdinalIgnoreCase)
                .Take(3);

            ReplaceCollection(RecommendedParts, recommendations);

            OnPropertyChanged(nameof(HasRecommendedParts));
            OnPropertyChanged(nameof(RecommendationSummary));
        }

        /// <summary>The best parts over everything, or the priced parts in stock that match what is typed.</summary>
        private async Task<(IReadOnlyList<PartDto> Assigned, IReadOnlyList<PartDto> Available)> LoadRecommendationCandidatesAsync()
        {
            if (string.IsNullOrWhiteSpace(SearchText))
            {
                var byCar = await _coordinator.GetPartsByCarAsync();
                var car = byCar.Cars.FirstOrDefault(item => item.UsedCarId == _request.UsedCarId);
                return (car?.TopParts ?? [], byCar.UnassignedTopParts);
            }

            var assignedTask = _coordinator.SearchPartsAsync(OnlySellable(BuildAssignedSearch()));
            var availableTask = _coordinator.SearchPartsAsync(OnlySellable(BuildAvailableSearch()));
            await Task.WhenAll(assignedTask, availableTask);
            return (assignedTask.Result.Items, availableTask.Result.Items);
        }

        private static PartSearchRequest OnlySellable(PartSearchRequest request)
        {
            request.InStock = true;
            request.WithPrice = true;
            request.PageSize = PartSearchRequest.MaxPageSize;
            return request;
        }

        private static void ReplaceCollection<T>(ObservableCollection<T> target, IEnumerable<T> items)
        {
            target.Clear();
            foreach (var item in items)
            {
                target.Add(item);
            }
        }

        private void SetBusy(bool isBusy, string? busyMessage = null)
        {
            _isBusy = isBusy;
            OnPropertyChanged(nameof(CanImportParts));
            OnPropertyChanged(nameof(CanAssignPart));
            OnPropertyChanged(nameof(CanRemovePart));

            if (isBusy && !string.IsNullOrWhiteSpace(busyMessage))
            {
                FooterStatus = busyMessage;
            }
        }

        private void OnPropertyChanged(string propertyName)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
