using SpareParts.Desktop.Wpf.Helpers;
using SpareParts.Desktop.Wpf.Interfaces;
using SpareParts.Domain.Cars;
using SpareParts.Domain.Inventory;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;

namespace SpareParts.Desktop.Wpf.ViewModels
{
    /// <summary>
    /// The part search of the sale screen: pick a car and a category, or type a name, part number or barcode,
    /// set a missing price and add the part to the sale. Reads one page at a time from GET /api/parts/search,
    /// so it stays fast however many parts are stored.
    /// </summary>
    public sealed class PartFinderViewModel : INotifyPropertyChanged
    {
        public const int PageSize = 50;
        private const int MaxQueryLength = 100;
        private const int DebounceMilliseconds = 200;

        private readonly IPartsApiClient _partsApi;
        private readonly ICrudApiClient _crudApi;
        private readonly List<PartFinderCarRow> _allCars = new();

        private string _query = string.Empty;
        private PartFinderCarRow? _selectedCar;
        private int? _carModelFilter;
        private int? _warehouseId;
        private string _brand = string.Empty;
        private int? _categoryId;
        private string _categoryName = string.Empty;
        private bool _inStockOnly;
        private bool _withPriceOnly;
        private PartFinderRow? _selectedRow;
        private bool _isSearching;
        private bool _hasSearched;
        private bool _isLoadingCars;
        private string _error = string.Empty;
        private string _carNotice = string.Empty;
        private int _page = 1;
        private int _totalCount;
        private int _allCount;
        private int _requestedVersion;
        private int _appliedVersion;

        public PartFinderViewModel(IPartsApiClient partsApi, ICrudApiClient crudApi)
        {
            _partsApi = partsApi;
            _crudApi = crudApi;

            ClearQueryCommand = new RelayCommand(_ => Query = string.Empty);
            SelectCarCommand = new RelayCommand(car => SelectCar(car as PartFinderCarRow));
            ClearCarCommand = new RelayCommand(_ => ClearCar());
            ShowAllCarsCommand = new RelayCommand(_ => LimitToCarModel(null, string.Empty));
            SelectCategoryCommand = new RelayCommand(row => SelectCategory(row as PartFinderFilterRow));
            ClearCategoryCommand = new RelayCommand(_ => SelectCategory(null));
            SelectBrandCommand = new RelayCommand(row => SelectBrand(row as PartFinderFilterRow));
            ShowMoreCommand = new RelayCommand(_ => Run(ShowMoreAsync()));
            RetryCommand = new RelayCommand(_ => Run(SearchNowAsync()));
            ChooseCommand = new RelayCommand(row => Choose(row as PartFinderRow));
            EditPriceCommand = new RelayCommand(row => BeginPriceEdit(row as PartFinderRow, addAfter: false));
            SavePriceCommand = new RelayCommand(row => Run(SavePriceAsync(row as PartFinderRow)));
            CancelPriceCommand = new RelayCommand(row => CancelPriceEdit(row as PartFinderRow));
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>A part was chosen for the sale. It always has stock left and a price.</summary>
        public event Action<PartSearchItemDto>? PartChosen;

        /// <summary>How many of a part the open sale already takes out of stock.</summary>
        public Func<int, int> QuantityInSale { get; set; } = _ => 0;

        public ObservableCollection<PartFinderRow> Rows { get; } = new();
        public ObservableCollection<PartFinderCarRow> Cars { get; } = new();
        public ObservableCollection<PartFinderFilterRow> Categories { get; } = new();
        public ObservableCollection<PartFinderFilterRow> Brands { get; } = new();

        public ICommand ClearQueryCommand { get; }
        public ICommand SelectCarCommand { get; }
        public ICommand ClearCarCommand { get; }
        public ICommand ShowAllCarsCommand { get; }
        public ICommand SelectCategoryCommand { get; }
        public ICommand ClearCategoryCommand { get; }
        public ICommand SelectBrandCommand { get; }
        public ICommand ShowMoreCommand { get; }
        public ICommand RetryCommand { get; }
        public ICommand ChooseCommand { get; }
        public ICommand EditPriceCommand { get; }
        public ICommand SavePriceCommand { get; }
        public ICommand CancelPriceCommand { get; }

        public string Query
        {
            get => _query;
            set
            {
                var text = value ?? string.Empty;
                if (text.Length > MaxQueryLength) text = text[..MaxQueryLength];
                if (_query == text) return;
                _query = text;
                OnPropertyChanged(nameof(Query));
                OnPropertyChanged(nameof(HasQuery));
                Run(SearchSoonAsync());
            }
        }

        public bool HasQuery => _query.Length > 0;

        public PartFinderCarRow? SelectedCar
        {
            get => _selectedCar;
            private set
            {
                _selectedCar = value;
                OnPropertyChanged(nameof(SelectedCar));
                OnPropertyChanged(nameof(HasCar));
                OnPropertyChanged(nameof(CarSummary));
            }
        }

        public bool HasCar => _selectedCar != null;
        public bool IsLimitedToCarModel => _carModelFilter.HasValue && _selectedCar == null;
        public string CategoryName => _categoryName;
        public bool HasCategory => _categoryId.HasValue;

        public string CarSummary => _selectedCar == null
            ? _isLoadingCars ? "Loading your cars…" : $"{Cars.Count} {(Cars.Count == 1 ? "car" : "cars")}"
            : string.Join(" · ", new[] { _selectedCar.YearText, _hasSearched ? $"{PartFinderText.Count(_allCount)} {(_allCount == 1 ? "part" : "parts")}" : string.Empty }
                .Where(text => text.Length > 0));

        /// <summary>Why the car list is not limited to the car model the user came from.</summary>
        public string CarNotice
        {
            get => _carNotice;
            private set
            {
                if (_carNotice == value) return;
                _carNotice = value;
                OnPropertyChanged(nameof(CarNotice));
                OnPropertyChanged(nameof(HasCarNotice));
            }
        }

        public bool HasCarNotice => _carNotice.Length > 0;

        public bool InStockOnly
        {
            get => _inStockOnly;
            set
            {
                if (_inStockOnly == value) return;
                _inStockOnly = value;
                OnPropertyChanged(nameof(InStockOnly));
                Run(SearchNowAsync());
            }
        }

        public bool WithPriceOnly
        {
            get => _withPriceOnly;
            set
            {
                if (_withPriceOnly == value) return;
                _withPriceOnly = value;
                OnPropertyChanged(nameof(WithPriceOnly));
                Run(SearchNowAsync());
            }
        }

        /// <summary>Counts stock in this warehouse only; every warehouse when empty.</summary>
        public int? WarehouseId
        {
            get => _warehouseId;
            set
            {
                if (_warehouseId == value) return;
                _warehouseId = value;
                OnPropertyChanged(nameof(WarehouseId));
                if (_hasSearched) Run(SearchNowAsync());
            }
        }

        public PartFinderRow? SelectedRow
        {
            get => _selectedRow;
            set
            {
                if (ReferenceEquals(_selectedRow, value)) return;
                _selectedRow = value;
                OnPropertyChanged(nameof(SelectedRow));
            }
        }

        public bool IsSearching
        {
            get => _isSearching;
            private set
            {
                if (_isSearching == value) return;
                _isSearching = value;
                OnPropertyChanged(nameof(IsSearching));
                OnPropertyChanged(nameof(IsEmpty));
            }
        }

        public string Error
        {
            get => _error;
            private set
            {
                if (_error == value) return;
                _error = value;
                OnPropertyChanged(nameof(Error));
                OnPropertyChanged(nameof(HasError));
                OnPropertyChanged(nameof(IsEmpty));
            }
        }

        public bool HasError => _error.Length > 0;
        public bool IsEmpty => _hasSearched && !_isSearching && !HasError && Rows.Count == 0;
        public bool CanShowMore => Rows.Count < _totalCount;
        public string ShownText => PartFinderText.Count(Rows.Count);
        public string TotalText => PartFinderText.Count(_totalCount);

        /// <summary>Called when the screen appears: loads the cars once and brings the part list up to date.</summary>
        public async Task OpenAsync()
        {
            await Task.WhenAll(LoadCarsAsync(), SearchNowAsync());
        }

        /// <summary>Searches again with the same filters, for example after an invoice changed the stock.</summary>
        public Task RefreshAsync() => _hasSearched ? SearchNowAsync() : Task.CompletedTask;

        /// <summary>Shows only the owned cars of one model; with a single match that car is opened at once.</summary>
        public void LimitToCarModel(int? carModelId, string modelName)
        {
            _carModelFilter = carModelId;
            CarNotice = string.Empty;
            SelectedCar = null;
            ResetNarrowing();
            ShowCars(modelName);
            OnPropertyChanged(nameof(IsLimitedToCarModel));
            Run(SearchNowAsync());
        }

        public void MoveSelection(int step)
        {
            if (Rows.Count == 0) return;
            var index = _selectedRow == null ? -1 : Rows.IndexOf(_selectedRow);
            SelectedRow = Rows[Math.Clamp(index + step, 0, Rows.Count - 1)];
        }

        /// <summary>
        /// Enter in the search box. Waits for the result of what was just typed (a scanner types and presses Enter
        /// at once) and adds the part only when there is no doubt. Returns true when the text was an exact number.
        /// </summary>
        public async Task<bool> SubmitAsync()
        {
            var row = _selectedRow;
            if (_requestedVersion != _appliedVersion)
            {
                if (!await SearchNowAsync()) return false;
                row = Rows.FirstOrDefault();
                if (Rows.Count > 1 && (!Rows[0].IsExactMatch(_query) || Rows[1].IsExactMatch(_query))) return false;
            }

            if (row == null) return false;
            Choose(row);
            return row.IsExactMatch(_query);
        }

        /// <summary>The open sale changed: show what is left of each part.</summary>
        public void RefreshQuantities()
        {
            foreach (var row in Rows)
            {
                row.QuantityInSale = QuantityInSale(row.Part.Id);
            }
        }

        private void Choose(PartFinderRow? row)
        {
            if (row == null) return;
            SelectedRow = row;
            if (!row.CanAdd)
            {
                Notify(row.IsOut
                    ? $"{row.Name} is not in stock."
                    : $"{row.Name}: everything in stock ({row.Part.AvailableQuantity}) is already in this sale.", false);
                return;
            }

            if (!row.HasPrice)
            {
                BeginPriceEdit(row, addAfter: true);
                return;
            }

            PartChosen?.Invoke(row.Part);
        }

        private void BeginPriceEdit(PartFinderRow? row, bool addAfter)
        {
            if (row == null) return;
            foreach (var other in Rows.Where(other => other.IsEditingPrice && !ReferenceEquals(other, row)))
            {
                other.IsEditingPrice = false;
            }

            SelectedRow = row;
            row.AddAfterPrice = addAfter;
            row.PriceInput = row.HasPrice ? PartFinderText.Input(row.Part.SalePrice) : string.Empty;
            row.IsEditingPrice = true;
        }

        private static void CancelPriceEdit(PartFinderRow? row)
        {
            if (row is { IsSavingPrice: false }) row.IsEditingPrice = false;
        }

        private async Task SavePriceAsync(PartFinderRow? row)
        {
            if (row == null || row.IsSavingPrice) return;
            if (!PartFinderText.TryReadAmount(row.PriceInput, out var price) || price <= 0m)
            {
                Notify("Type a price greater than zero.", false);
                return;
            }

            row.IsSavingPrice = true;
            try
            {
                await _partsApi.SetPartPriceAsync(row.Part.Id, price);
                row.SetPrice(price);
                row.IsEditingPrice = false;
                if (row.AddAfterPrice) PartChosen?.Invoke(row.Part);
                else Notify($"Price of {row.Name} saved.", true);
            }
            catch (ApiClientException ex)
            {
                Notify($"Could not save the price: {ex.Message}", false);
            }
            finally
            {
                row.IsSavingPrice = false;
            }
        }

        private void SelectCar(PartFinderCarRow? car)
        {
            if (car == null) return;
            SelectedCar = car;
            CarNotice = string.Empty;
            ResetNarrowing();
            OnPropertyChanged(nameof(IsLimitedToCarModel));
            Run(SearchNowAsync());
        }

        private void ClearCar()
        {
            SelectedCar = null;
            ResetNarrowing();
            OnPropertyChanged(nameof(IsLimitedToCarModel));
            Run(SearchNowAsync());
        }

        private void SelectCategory(PartFinderFilterRow? row)
        {
            var clears = row == null || row.Id == _categoryId;
            _categoryId = clears ? null : row!.Id;
            _categoryName = clears ? string.Empty : row!.Name;
            OnPropertyChanged(nameof(CategoryName));
            OnPropertyChanged(nameof(HasCategory));
            Run(SearchNowAsync());
        }

        private void SelectBrand(PartFinderFilterRow? row)
        {
            var name = row?.Name ?? string.Empty;
            _brand = name == _brand ? string.Empty : name;
            Run(SearchNowAsync());
        }

        private void ResetNarrowing()
        {
            _brand = string.Empty;
            _categoryId = null;
            _categoryName = string.Empty;
            OnPropertyChanged(nameof(CategoryName));
            OnPropertyChanged(nameof(HasCategory));
        }

        private async Task LoadCarsAsync()
        {
            if (_allCars.Count > 0 || _isLoadingCars) return;
            _isLoadingCars = true;
            OnPropertyChanged(nameof(CarSummary));
            try
            {
                var cars = await _crudApi.GetAllAsync<UsedCarDto>("api/usedcars");
                _allCars.AddRange(cars
                    .Where(car => !car.IsWholesaleSold)
                    .OrderBy(car => car.Car, StringComparer.OrdinalIgnoreCase)
                    .ThenBy(car => car.ModelYear)
                    .Select(car => new PartFinderCarRow
                    {
                        UsedCarId = car.Id,
                        CarModelId = car.CarModelId,
                        Name = car.Car,
                        YearText = car.ModelYear > 0 ? car.ModelYear.ToString(CultureInfo.InvariantCulture) : string.Empty
                    }));
                ShowCars(string.Empty);
            }
            catch (ApiClientException ex)
            {
                CarNotice = $"Could not load your cars: {ex.Message}";
            }
            finally
            {
                _isLoadingCars = false;
                OnPropertyChanged(nameof(CarSummary));
            }
        }

        private void ShowCars(string modelName)
        {
            var matching = _carModelFilter.HasValue
                ? _allCars.Where(car => car.CarModelId == _carModelFilter.Value).ToList()
                : _allCars;

            if (_carModelFilter.HasValue && matching.Count == 0 && _allCars.Count > 0)
            {
                _carModelFilter = null;
                CarNotice = string.IsNullOrWhiteSpace(modelName)
                    ? "You have no car of this model. Showing every car."
                    : $"You have no {modelName}. Showing every car.";
                matching = _allCars;
                OnPropertyChanged(nameof(IsLimitedToCarModel));
            }

            Cars.Clear();
            foreach (var car in matching) Cars.Add(car);
            if (_carModelFilter.HasValue && matching.Count == 1 && _selectedCar == null) SelectCar(matching[0]);
            OnPropertyChanged(nameof(CarSummary));
        }

        private async Task SearchSoonAsync()
        {
            var version = ++_requestedVersion;
            await Task.Delay(DebounceMilliseconds);
            if (version == _requestedVersion && version != _appliedVersion) await SearchVersionAsync(version);
        }

        private Task<bool> SearchNowAsync() => SearchVersionAsync(++_requestedVersion);

        private async Task<bool> SearchVersionAsync(int version)
        {
            IsSearching = true;
            try
            {
                var query = _query.Trim();
                var result = await _partsApi.SearchPartsAsync(BuildRequest(1));
                if (version != _requestedVersion) return false;

                _page = 1;
                _hasSearched = true;
                _appliedVersion = version;
                _totalCount = result.TotalCount;
                _allCount = result.AllCount;
                Error = string.Empty;

                Rows.Clear();
                AddRows(result.Items, query);
                SelectedRow = Rows.FirstOrDefault();
                Replace(Categories, result.Categories, facet => ToFilter(facet, facet.Name, facet.Id == _categoryId));
                Replace(Brands, result.Brands.Where(facet => !string.IsNullOrWhiteSpace(facet.Name)),
                    facet => ToFilter(facet, facet.Name.Split('-')[0].ToUpperInvariant(), facet.Name == _brand));
                OnListChanged();
                return true;
            }
            catch (ApiClientException ex)
            {
                if (version != _requestedVersion) return false;
                Rows.Clear();
                _totalCount = 0;
                OnListChanged();
                Error = ex.Message;
                return false;
            }
            finally
            {
                if (version == _requestedVersion) IsSearching = false;
            }
        }

        private async Task ShowMoreAsync()
        {
            if (_isSearching || !CanShowMore) return;
            var version = _requestedVersion;
            IsSearching = true;
            try
            {
                var result = await _partsApi.SearchPartsAsync(BuildRequest(_page + 1));
                if (version != _requestedVersion) return;
                _page++;
                AddRows(result.Items, _query.Trim());
                OnListChanged();
            }
            catch (ApiClientException ex)
            {
                Notify($"Could not load more parts: {ex.Message}", false);
            }
            finally
            {
                if (version == _requestedVersion) IsSearching = false;
            }
        }

        private PartSearchRequest BuildRequest(int page) => new()
        {
            Q = _query.Trim(),
            UsedCarId = _selectedCar?.UsedCarId,
            WarehouseId = _warehouseId,
            Brand = _brand,
            CategoryId = _categoryId,
            InStock = _inStockOnly,
            WithPrice = _withPriceOnly,
            Page = page,
            PageSize = PageSize
        };

        private void AddRows(IEnumerable<PartSearchItemDto> parts, string query)
        {
            foreach (var part in parts)
            {
                Rows.Add(new PartFinderRow(part, query, showCar: _selectedCar == null, QuantityInSale(part.Id)));
            }
        }

        private void OnListChanged()
        {
            OnPropertyChanged(nameof(CarSummary));
            OnPropertyChanged(nameof(IsEmpty));
            OnPropertyChanged(nameof(CanShowMore));
            OnPropertyChanged(nameof(ShownText));
            OnPropertyChanged(nameof(TotalText));
        }

        private static PartFinderFilterRow ToFilter(PartSearchFacetDto facet, string label, bool isSelected) => new()
        {
            Id = facet.Id,
            Name = facet.Name,
            Label = label,
            CountText = PartFinderText.Count(facet.Count),
            IsSelected = isSelected
        };

        private static void Replace(
            ObservableCollection<PartFinderFilterRow> target,
            IEnumerable<PartSearchFacetDto> facets,
            Func<PartSearchFacetDto, PartFinderFilterRow> map)
        {
            target.Clear();
            foreach (var facet in facets) target.Add(map(facet));
        }

        private static void Run(Task task)
            => task.SafeFireAndForget(ex => Notify($"Part search stopped: {ex.Message}", false));

        private static void Notify(string message, bool isSuccess)
            => AppNotificationCenter.Instance.Publish(message, isSuccess);

        private void OnPropertyChanged(string name)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
