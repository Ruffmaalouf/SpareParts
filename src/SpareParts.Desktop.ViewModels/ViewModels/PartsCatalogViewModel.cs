using SpareParts.Desktop.Wpf.Helpers;
using SpareParts.Desktop.Wpf.Interfaces;
using SpareParts.Domain.Cars;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace SpareParts.Desktop.Wpf.ViewModels
{
    /// <summary>
    /// Parts Catalog — the manufacturer parts catalog loaded per used car, read through
    /// GET /api/usedcars/catalog and its child routes. Two views of one screen:
    /// Cars (car → group → diagram → part numbers) and Search (a part number or name across every car).
    /// Read-only: nothing here changes stock, parts or cars.
    /// </summary>
    public sealed class PartsCatalogViewModel : INotifyPropertyChanged
    {
        private const int MinSearchLength = 2;
        private const int MaxSearchLength = 60;
        private const int SearchDebounceMilliseconds = 350;
        private const int ShareSegments = 6;
        private const int LegendSegments = 3;
        private const int GroupFacetRows = 8;
        private const double CoverageBarWidth = 180d;

        private static readonly Brush[] GroupShareBrushes =
        {
            Frozen("#F97316"), Frozen("#FB923C"), Frozen("#FDBA74"), Frozen("#71717A"), Frozen("#5B5B63"), Frozen("#4A4A52")
        };

        private static readonly Brush[] BrandShareBrushes =
        {
            Frozen("#F97316"), Frozen("#71717A"), Frozen("#5B5B63"), Frozen("#4A4A52")
        };

        private static readonly Brush RestShareBrush = Frozen("#232328");

        private readonly ICrudApiClient _crudApi;
        private readonly List<UsedCarCatalogSearchLineDto> _searchLines = new();

        private bool _isSearchMode;
        private bool _isLoading;
        private bool _isSearching;
        private bool _hasLoaded;
        private string _status = string.Empty;
        private int _totalCars;
        private PartsCatalogCarRow? _selectedCar;
        private PartsCatalogGroupRow? _selectedGroup;
        private PartsCatalogDiagramRow? _selectedDiagram;
        private PartsCatalogPartRow? _selectedPart;
        private PartsCatalogSearchRow? _selectedResult;
        private string _searchText = string.Empty;
        private string _searchedQuery = string.Empty;
        private int _searchTotalLines;
        private int? _carFilter;
        private string _zoomImageUrl = string.Empty;
        private string _copiedText = string.Empty;
        private int _browseVersion;
        private int _searchVersion;
        private string? _jumpGroupCode;
        private string? _jumpDiagramCode;
        private string? _jumpPartNumber;

        public PartsCatalogViewModel(ICrudApiClient crudApi)
        {
            _crudApi = crudApi;
            ShowCarsCommand = new RelayCommand(_ => IsSearchMode = false);
            ShowSearchCommand = new RelayCommand(_ => IsSearchMode = true);
            ClearSearchCommand = new RelayCommand(_ =>
            {
                SearchText = string.Empty;
                IsSearchMode = false;
            });
            PreviousDiagramCommand = new RelayCommand(_ => MoveDiagram(-1), _ => DiagramIndex > 0);
            NextDiagramCommand = new RelayCommand(_ => MoveDiagram(1), _ => DiagramIndex >= 0 && DiagramIndex < Diagrams.Count - 1);
            CopyCommand = new RelayCommand(Copy);
            ZoomCommand = new RelayCommand(url => ZoomImageUrl = url as string ?? string.Empty);
            CloseZoomCommand = new RelayCommand(_ => ZoomImageUrl = string.Empty);
            ToggleCarFilterCommand = new RelayCommand(ToggleCarFilter);
            OpenPlaceCommand = new RelayCommand(OpenPlace);
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        public ObservableCollection<PartsCatalogCarRow> Cars { get; } = new();
        public ObservableCollection<PartsCatalogGroupRow> Groups { get; } = new();
        public ObservableCollection<PartsCatalogDiagramRow> Diagrams { get; } = new();
        public ObservableCollection<PartsCatalogPartRow> Parts { get; } = new();
        public ObservableCollection<PartsCatalogShareSegment> GroupShare { get; } = new();
        public ObservableCollection<PartsCatalogSearchRow> Results { get; } = new();
        public ObservableCollection<PartsCatalogFacetRow> CarFacets { get; } = new();
        public ObservableCollection<PartsCatalogFacetRow> GroupFacets { get; } = new();
        public ObservableCollection<PartsCatalogShareSegment> BrandShare { get; } = new();

        public ICommand ShowCarsCommand { get; }
        public ICommand ShowSearchCommand { get; }
        public ICommand ClearSearchCommand { get; }
        public ICommand PreviousDiagramCommand { get; }
        public ICommand NextDiagramCommand { get; }
        public ICommand CopyCommand { get; }
        public ICommand ZoomCommand { get; }
        public ICommand CloseZoomCommand { get; }
        public ICommand ToggleCarFilterCommand { get; }
        public ICommand OpenPlaceCommand { get; }

        public bool IsSearchMode
        {
            get => _isSearchMode;
            set
            {
                if (_isSearchMode == value) return;
                _isSearchMode = value;
                OnPropertyChanged(nameof(IsSearchMode));
                OnPropertyChanged(nameof(IsCarsMode));
                OnPropertyChanged(nameof(IsSearchLive));
            }
        }

        public bool IsCarsMode => !_isSearchMode;

        public bool IsLoading
        {
            get => _isLoading;
            private set
            {
                if (_isLoading == value) return;
                _isLoading = value;
                OnPropertyChanged(nameof(IsLoading));
                OnPropertyChanged(nameof(PanelTitle));
                OnPropertyChanged(nameof(PartsEmptyText));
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
            }
        }

        /// <summary>Last error message, empty when everything loaded.</summary>
        public string Status
        {
            get => _status;
            private set
            {
                _status = value;
                OnPropertyChanged(nameof(Status));
                OnPropertyChanged(nameof(HasStatus));
            }
        }

        public bool HasStatus => _status.Length > 0;

        // ---- coverage -------------------------------------------------------
        public bool HasCars => Cars.Count > 0;
        public bool ShowNoCatalog => _hasLoaded && Cars.Count == 0 && !HasStatus;
        public string CarsLoadedText => PartsCatalogText.Count(Cars.Count);
        public string TotalCarsText => PartsCatalogText.Count(_totalCars);
        public string TotalLinesText => PartsCatalogText.Count(Cars.Sum(car => car.PartLines));
        public string CarsEyebrow => $"CARS WITH A CATALOG · {Cars.Count.ToString(CultureInfo.InvariantCulture)}";
        public string CoverageRatioText => $"{Cars.Count.ToString(CultureInfo.InvariantCulture)} / {_totalCars.ToString(CultureInfo.InvariantCulture)}";
        public double CoverageBarFill => _totalCars > 0 ? CoverageBarWidth * Math.Min(Cars.Count, _totalCars) / _totalCars : 0d;

        public string CoverageHint
        {
            get
            {
                var missing = Math.Max(0, _totalCars - Cars.Count);
                return missing == 0 ? "Every car has a catalog" : $"{missing} car{(missing == 1 ? string.Empty : "s")} without a catalog yet";
            }
        }

        // ---- Cars view ------------------------------------------------------
        public PartsCatalogCarRow? SelectedCar
        {
            get => _selectedCar;
            set => SelectCar(value, keepJump: false);
        }

        public PartsCatalogGroupRow? SelectedGroup
        {
            get => _selectedGroup;
            set => SelectGroup(value, keepJump: false);
        }

        public PartsCatalogDiagramRow? SelectedDiagram
        {
            get => _selectedDiagram;
            set => SelectDiagram(value, keepJump: false);
        }

        public PartsCatalogPartRow? SelectedPart
        {
            get => _selectedPart;
            set
            {
                _selectedPart = value;
                OnPropertyChanged(nameof(SelectedPart));
            }
        }

        public bool HasSelectedCar => _selectedCar != null;
        public bool HasSelectedDiagram => _selectedDiagram != null;
        public bool HasGroupShare => GroupShare.Count > 0;
        public bool HasManyDiagrams => Diagrams.Count > 1;
        public string GroupsCountText => Groups.Count.ToString(CultureInfo.InvariantCulture);
        public string PanelTitle => _selectedDiagram?.Name ?? (_isLoading ? "Loading…" : "No diagram");
        public string PartsCountText => $"{PartsCatalogText.Count(Parts.Count > 0 ? Parts.Count : _selectedDiagram?.PartLines ?? 0)} PARTS";
        public string PartsEmptyText => _isLoading ? "Loading parts…" : "No parts on this diagram.";
        public bool HasParts => Parts.Count > 0;
        public bool HasNoParts => Parts.Count == 0;
        public int DiagramIndex => _selectedDiagram == null ? -1 : Diagrams.IndexOf(_selectedDiagram);
        public string DiagramPositionText => $"{(DiagramIndex + 1).ToString(CultureInfo.InvariantCulture)} / {Diagrams.Count.ToString(CultureInfo.InvariantCulture)}";

        // ---- Search view ----------------------------------------------------
        public string SearchText
        {
            get => _searchText;
            set
            {
                var next = value ?? string.Empty;
                if (next.Length > MaxSearchLength) next = next.Substring(0, MaxSearchLength);
                if (string.Equals(_searchText, next, StringComparison.Ordinal)) return;
                _searchText = next;
                OnPropertyChanged(nameof(SearchText));
                OnPropertyChanged(nameof(HasSearchText));
                OnPropertyChanged(nameof(IsSearchLive));
                OnPropertyChanged(nameof(ShowSearchPrompt));
                OnPropertyChanged(nameof(ShowSearchResults));
                OnPropertyChanged(nameof(ShowNoResults));
                if (next.Trim().Length > 0) IsSearchMode = true;
                SearchAsync().SafeFireAndForget(HandleBackgroundException);
            }
        }

        public bool HasSearchText => _searchText.Trim().Length > 0;
        public bool IsSearchLive => _isSearchMode && HasSearchText;
        public bool ShowSearchPrompt => _searchText.Trim().Length < MinSearchLength;
        public bool HasSearchResult => _searchedQuery.Length > 0 && !ShowSearchPrompt;
        public bool ShowSearchResults => HasSearchResult && _searchLines.Count > 0;
        public bool ShowNoResults => HasSearchResult && _searchLines.Count == 0;
        public string SearchedQuery => _searchedQuery;
        public string NoResultsTitle => $"Nothing in the catalog matches “{_searchedQuery}”";
        public string NoResultsHint => $"{CarsLoadedText} of {TotalCarsText} cars have a catalog loaded, so a part on another car will not show yet.";
        public string ResultNumbersText => PartsCatalogText.Count(Results.Count);
        public string ResultCarsText => PartsCatalogText.Count(CarFacets.Count);
        public string ResultLinesText => PartsCatalogText.Count(_searchTotalLines);
        public bool IsSearchCapped => _searchTotalLines > _searchLines.Count && _searchLines.Count > 0;
        public string SearchCappedText => $"Showing the first {PartsCatalogText.Count(_searchLines.Count)} of {PartsCatalogText.Count(_searchTotalLines)} matching lines. Type more of the name or number to narrow it down.";

        public PartsCatalogSearchRow? SelectedResult
        {
            get => _selectedResult;
            set
            {
                _selectedResult = value;
                OnPropertyChanged(nameof(SelectedResult));
                OnPropertyChanged(nameof(HasSelectedResult));
                RebuildCarFacets();
            }
        }

        public bool HasSelectedResult => _selectedResult != null;

        // ---- zoom / copy ----------------------------------------------------
        public string ZoomImageUrl
        {
            get => _zoomImageUrl;
            private set
            {
                _zoomImageUrl = value;
                OnPropertyChanged(nameof(ZoomImageUrl));
                OnPropertyChanged(nameof(IsZoomOpen));
            }
        }

        public bool IsZoomOpen => _zoomImageUrl.Length > 0;

        /// <summary>The text most recently copied, so the row can show a short "Copied" confirmation.</summary>
        public string CopiedText
        {
            get => _copiedText;
            private set
            {
                _copiedText = value;
                OnPropertyChanged(nameof(CopiedText));
                OnPropertyChanged(nameof(HasCopiedText));
                OnPropertyChanged(nameof(CopiedMessage));
            }
        }

        public bool HasCopiedText => _copiedText.Length > 0;
        public string CopiedMessage => _copiedText.Length > 0 ? $"Copied {_copiedText}" : string.Empty;

        // ---- loading --------------------------------------------------------
        public async Task LoadAsync()
        {
            IsLoading = true;
            Status = string.Empty;
            try
            {
                var overview = await _crudApi.GetAsync<UsedCarCatalogOverviewDto>("/api/usedcars/catalog");
                var selectedId = _selectedCar?.UsedCarId;
                _totalCars = overview.TotalCars;
                _selectedCar = null;
                _browseVersion++;
                ResetGroups();
                Cars.Clear();
                foreach (var car in overview.Cars)
                {
                    Cars.Add(new PartsCatalogCarRow(car));
                }

                _hasLoaded = true;
                RaiseCoverageChanged();
                var next = Cars.FirstOrDefault(car => car.UsedCarId == selectedId) ?? Cars.FirstOrDefault();
                OnPropertyChanged(nameof(SelectedCar));
                OnPropertyChanged(nameof(HasSelectedCar));
                SelectCar(next, keepJump: false);
                if (next == null) IsLoading = false;
            }
            catch (Exception ex)
            {
                _hasLoaded = true;
                Status = ex.Message;
                IsLoading = false;
                RaiseCoverageChanged();
            }
        }

        private void SelectCar(PartsCatalogCarRow? car, bool keepJump)
        {
            if (ReferenceEquals(_selectedCar, car)) return;
            if (!keepJump) ClearJump();
            _selectedCar = car;
            _browseVersion++;
            ResetGroups();
            OnPropertyChanged(nameof(SelectedCar));
            OnPropertyChanged(nameof(HasSelectedCar));
            if (car != null) LoadGroupsAsync(car, _browseVersion).SafeFireAndForget(HandleBackgroundException);
        }

        private void SelectGroup(PartsCatalogGroupRow? group, bool keepJump)
        {
            if (ReferenceEquals(_selectedGroup, group)) return;
            if (!keepJump) ClearJump();
            _selectedGroup = group;
            _browseVersion++;
            ResetDiagrams();
            OnPropertyChanged(nameof(SelectedGroup));
            if (group != null && _selectedCar != null) LoadDiagramsAsync(_selectedCar, group, _browseVersion).SafeFireAndForget(HandleBackgroundException);
        }

        private void SelectDiagram(PartsCatalogDiagramRow? diagram, bool keepJump)
        {
            if (ReferenceEquals(_selectedDiagram, diagram)) return;
            if (!keepJump) ClearJump();
            _selectedDiagram = diagram;
            _browseVersion++;
            ResetParts();
            RaiseDiagramChanged();
            if (diagram != null && _selectedCar != null && _selectedGroup != null)
            {
                LoadPartsAsync(_selectedCar, _selectedGroup, diagram, _browseVersion).SafeFireAndForget(HandleBackgroundException);
            }
        }

        private async Task LoadGroupsAsync(PartsCatalogCarRow car, int version)
        {
            IsLoading = true;
            Status = string.Empty;
            try
            {
                var rows = await _crudApi.GetAllAsync<UsedCarCatalogGroupDto>($"/api/usedcars/{car.UsedCarId.ToString(CultureInfo.InvariantCulture)}/catalog/groups");
                if (version != _browseVersion) return;
                foreach (var row in rows)
                {
                    Groups.Add(new PartsCatalogGroupRow(row));
                }

                RebuildGroupShare();
                OnPropertyChanged(nameof(GroupsCountText));
                var next = Groups.FirstOrDefault(group => group.GroupCode == _jumpGroupCode) ?? Groups.FirstOrDefault();
                SelectGroup(next, keepJump: true);
                if (next == null) IsLoading = false;
            }
            catch (Exception ex)
            {
                if (version != _browseVersion) return;
                Status = ex.Message;
                IsLoading = false;
            }
        }

        private async Task LoadDiagramsAsync(PartsCatalogCarRow car, PartsCatalogGroupRow group, int version)
        {
            IsLoading = true;
            Status = string.Empty;
            try
            {
                var url = $"/api/usedcars/{car.UsedCarId.ToString(CultureInfo.InvariantCulture)}/catalog/diagrams?groupCode={Uri.EscapeDataString(group.GroupCode)}";
                var rows = await _crudApi.GetAllAsync<UsedCarCatalogDiagramDto>(url);
                if (version != _browseVersion) return;
                foreach (var row in rows)
                {
                    Diagrams.Add(new PartsCatalogDiagramRow(row));
                }

                OnPropertyChanged(nameof(HasManyDiagrams));
                var next = Diagrams.FirstOrDefault(diagram => diagram.DiagramCode == _jumpDiagramCode) ?? Diagrams.FirstOrDefault();
                SelectDiagram(next, keepJump: true);
                if (next == null) IsLoading = false;
            }
            catch (Exception ex)
            {
                if (version != _browseVersion) return;
                Status = ex.Message;
                IsLoading = false;
            }
        }

        private async Task LoadPartsAsync(PartsCatalogCarRow car, PartsCatalogGroupRow group, PartsCatalogDiagramRow diagram, int version)
        {
            IsLoading = true;
            Status = string.Empty;
            try
            {
                var url = $"/api/usedcars/{car.UsedCarId.ToString(CultureInfo.InvariantCulture)}/catalog/parts"
                    + $"?groupCode={Uri.EscapeDataString(group.GroupCode)}&diagramCode={Uri.EscapeDataString(diagram.DiagramCode)}";
                var rows = await _crudApi.GetAllAsync<UsedCarCatalogPartDto>(url);
                if (version != _browseVersion) return;
                foreach (var row in rows)
                {
                    Parts.Add(new PartsCatalogPartRow(row));
                }

                var wanted = _jumpPartNumber;
                ClearJump();
                SelectedPart = wanted == null ? null : Parts.FirstOrDefault(part => part.PartNumber == wanted);
                IsLoading = false;
                RaisePartsChanged();
            }
            catch (Exception ex)
            {
                if (version != _browseVersion) return;
                Status = ex.Message;
                IsLoading = false;
            }
        }

        // Selection fields are cleared before their lists: emptying a list makes its ListBox write
        // "nothing selected" back through the two-way binding, and that must not look like a user choice.
        private void ResetGroups()
        {
            _selectedGroup = null;
            Groups.Clear();
            GroupShare.Clear();
            OnPropertyChanged(nameof(SelectedGroup));
            OnPropertyChanged(nameof(GroupsCountText));
            OnPropertyChanged(nameof(HasGroupShare));
            ResetDiagrams();
        }

        private void ResetDiagrams()
        {
            _selectedDiagram = null;
            Diagrams.Clear();
            OnPropertyChanged(nameof(HasManyDiagrams));
            RaiseDiagramChanged();
            ResetParts();
        }

        private void ResetParts()
        {
            _selectedPart = null;
            Parts.Clear();
            OnPropertyChanged(nameof(SelectedPart));
            RaisePartsChanged();
        }

        private void RaiseDiagramChanged()
        {
            OnPropertyChanged(nameof(SelectedDiagram));
            OnPropertyChanged(nameof(HasSelectedDiagram));
            OnPropertyChanged(nameof(PanelTitle));
            OnPropertyChanged(nameof(DiagramIndex));
            OnPropertyChanged(nameof(DiagramPositionText));
            OnPropertyChanged(nameof(PartsCountText));
            CommandManager.InvalidateRequerySuggested();
        }

        private void RaisePartsChanged()
        {
            OnPropertyChanged(nameof(HasParts));
            OnPropertyChanged(nameof(HasNoParts));
            OnPropertyChanged(nameof(PartsCountText));
        }

        private void RaiseCoverageChanged()
        {
            OnPropertyChanged(nameof(HasCars));
            OnPropertyChanged(nameof(ShowNoCatalog));
            OnPropertyChanged(nameof(CarsLoadedText));
            OnPropertyChanged(nameof(TotalCarsText));
            OnPropertyChanged(nameof(TotalLinesText));
            OnPropertyChanged(nameof(CarsEyebrow));
            OnPropertyChanged(nameof(CoverageRatioText));
            OnPropertyChanged(nameof(CoverageBarFill));
            OnPropertyChanged(nameof(CoverageHint));
            OnPropertyChanged(nameof(NoResultsHint));
        }

        private void RebuildGroupShare()
        {
            GroupShare.Clear();
            var sorted = Groups.OrderByDescending(group => group.PartLines).ToList();
            var total = sorted.Sum(group => group.PartLines);
            if (total <= 0)
            {
                OnPropertyChanged(nameof(HasGroupShare));
                return;
            }

            var top = sorted.Take(ShareSegments).ToList();
            for (var index = 0; index < top.Count; index++)
            {
                GroupShare.Add(new PartsCatalogShareSegment(top[index].Name, top[index].PartLines, total, GroupShareBrushes[index], index < LegendSegments));
            }

            var rest = total - top.Sum(group => group.PartLines);
            if (rest > 0)
            {
                GroupShare.Add(new PartsCatalogShareSegment("Other groups", rest, total, RestShareBrush, showInLegend: false));
            }

            OnPropertyChanged(nameof(HasGroupShare));
        }

        private void MoveDiagram(int step)
        {
            var index = DiagramIndex + step;
            if (index >= 0 && index < Diagrams.Count)
            {
                SelectDiagram(Diagrams[index], keepJump: false);
            }
        }

        // ---- search ---------------------------------------------------------
        private async Task SearchAsync()
        {
            var version = ++_searchVersion;
            var query = _searchText.Trim();
            if (query.Length < MinSearchLength)
            {
                _searchLines.Clear();
                _searchedQuery = string.Empty;
                _searchTotalLines = 0;
                _carFilter = null;
                IsSearching = false;
                RebuildResults();
                return;
            }

            IsSearching = true;
            await Task.Delay(SearchDebounceMilliseconds);
            if (version != _searchVersion) return;

            try
            {
                var result = await _crudApi.GetAsync<UsedCarCatalogSearchResultDto>($"/api/usedcars/catalog/search?q={Uri.EscapeDataString(query)}");
                if (version != _searchVersion) return;
                _searchLines.Clear();
                _searchLines.AddRange(result.Lines);
                _searchedQuery = string.IsNullOrWhiteSpace(result.Query) ? query : result.Query;
                _searchTotalLines = result.TotalLines;
                _carFilter = null;
                Status = string.Empty;
                RebuildResults();
            }
            catch (Exception ex)
            {
                if (version != _searchVersion) return;
                Status = ex.Message;
            }
            finally
            {
                if (version == _searchVersion) IsSearching = false;
            }
        }

        private void RebuildResults()
        {
            var previous = _selectedResult?.PartNumber;
            Results.Clear();
            var rows = _searchLines
                .Where(line => _carFilter == null || line.UsedCarId == _carFilter)
                .GroupBy(line => line.PartNumber, StringComparer.Ordinal)
                .Select(group => new PartsCatalogSearchRow(group.Key, group.ToList()))
                .ToList();

            foreach (var row in rows)
            {
                row.NewerNumberFor = string.Join(", ", rows.Where(other => other.ReplacedBy == row.PartNumber).Select(other => other.PartNumber));
                Results.Add(row);
            }

            GroupFacets.Clear();
            var groupFacets = _searchLines
                .GroupBy(line => PartsCatalogText.TidyName(line.GroupName) is { Length: > 0 } name ? name : "Other", StringComparer.OrdinalIgnoreCase)
                .Select(group => new { Label = group.Key, Lines = group.Count() })
                .OrderByDescending(item => item.Lines)
                .Take(GroupFacetRows)
                .ToList();
            var groupMax = groupFacets.Count > 0 ? groupFacets[0].Lines : 0;
            foreach (var facet in groupFacets)
            {
                GroupFacets.Add(new PartsCatalogFacetRow(facet.Label, string.Empty, facet.Lines, groupMax, null, isActive: false));
            }

            BrandShare.Clear();
            var brands = _searchLines
                .GroupBy(line => string.IsNullOrWhiteSpace(line.Brand) ? "Other" : line.Brand, StringComparer.OrdinalIgnoreCase)
                .Select(group => new { Brand = group.Key, Numbers = group.Select(line => line.PartNumber).Distinct(StringComparer.Ordinal).Count() })
                .OrderByDescending(item => item.Numbers)
                .ToList();
            var brandTotal = brands.Sum(item => item.Numbers);
            for (var index = 0; index < brands.Count; index++)
            {
                var brush = BrandShareBrushes[Math.Min(index, BrandShareBrushes.Length - 1)];
                BrandShare.Add(new PartsCatalogShareSegment(brands[index].Brand, brands[index].Numbers, brandTotal, brush, index < LegendSegments));
            }

            _selectedResult = Results.FirstOrDefault(row => row.PartNumber == previous) ?? Results.FirstOrDefault();
            OnPropertyChanged(nameof(SelectedResult));
            OnPropertyChanged(nameof(HasSelectedResult));
            RebuildCarFacets();

            OnPropertyChanged(nameof(SearchedQuery));
            OnPropertyChanged(nameof(HasSearchResult));
            OnPropertyChanged(nameof(ShowSearchPrompt));
            OnPropertyChanged(nameof(ShowSearchResults));
            OnPropertyChanged(nameof(ShowNoResults));
            OnPropertyChanged(nameof(NoResultsTitle));
            OnPropertyChanged(nameof(ResultNumbersText));
            OnPropertyChanged(nameof(ResultCarsText));
            OnPropertyChanged(nameof(ResultLinesText));
            OnPropertyChanged(nameof(IsSearchCapped));
            OnPropertyChanged(nameof(SearchCappedText));
        }

        private void RebuildCarFacets()
        {
            CarFacets.Clear();
            var selectedCars = _selectedResult == null
                ? new HashSet<int>()
                : new HashSet<int>(_selectedResult.Cars.Select(car => car.UsedCarId));
            var facets = _searchLines
                .GroupBy(line => line.UsedCarId)
                .Select(group => new { Line = group.First(), Lines = group.Count() })
                .OrderByDescending(item => item.Lines)
                .ToList();
            var max = facets.Count > 0 ? facets[0].Lines : 0;
            foreach (var facet in facets)
            {
                var label = PartsCatalogText.CarName(facet.Line.Brand, facet.Line.Model, facet.Line.UsedCarId, shortBrand: true);
                var active = _carFilter == facet.Line.UsedCarId || (_carFilter == null && selectedCars.Contains(facet.Line.UsedCarId));
                CarFacets.Add(new PartsCatalogFacetRow(label, $"UC-{facet.Line.UsedCarId.ToString(CultureInfo.InvariantCulture)}", facet.Lines, max, facet.Line.UsedCarId, active));
            }

            OnPropertyChanged(nameof(ResultCarsText));
        }

        private void ToggleCarFilter(object? parameter)
        {
            if (parameter is not PartsCatalogFacetRow facet || facet.UsedCarId == null) return;
            _carFilter = _carFilter == facet.UsedCarId ? null : facet.UsedCarId;
            RebuildResults();
        }

        // ---- jump from a search result into the car's diagram -----------------
        private void OpenPlace(object? parameter)
        {
            if (parameter is not PartsCatalogSearchCarRow place) return;
            var car = Cars.FirstOrDefault(item => item.UsedCarId == place.UsedCarId);
            if (car == null) return;

            IsSearchMode = false;
            if (!ReferenceEquals(car, _selectedCar))
            {
                SetJump(place.GroupCode, place.DiagramCode, place.PartNumber);
                SelectCar(car, keepJump: true);
                return;
            }

            var group = Groups.FirstOrDefault(item => item.GroupCode == place.GroupCode);
            if (group != null && !ReferenceEquals(group, _selectedGroup))
            {
                SetJump(null, place.DiagramCode, place.PartNumber);
                SelectGroup(group, keepJump: true);
                return;
            }

            var diagram = Diagrams.FirstOrDefault(item => item.DiagramCode == place.DiagramCode);
            if (diagram != null && !ReferenceEquals(diagram, _selectedDiagram))
            {
                SetJump(null, null, place.PartNumber);
                SelectDiagram(diagram, keepJump: true);
                return;
            }

            SelectedPart = Parts.FirstOrDefault(part => part.PartNumber == place.PartNumber);
        }

        private void SetJump(string? groupCode, string? diagramCode, string? partNumber)
        {
            _jumpGroupCode = groupCode;
            _jumpDiagramCode = diagramCode;
            _jumpPartNumber = partNumber;
        }

        private void ClearJump() => SetJump(null, null, null);

        private void Copy(object? parameter)
        {
            var text = parameter as string;
            if (string.IsNullOrWhiteSpace(text)) return;
            try
            {
                Clipboard.SetText(text);
                CopiedText = text;
                ClearCopiedLaterAsync(text).SafeFireAndForget(HandleBackgroundException);
            }
            catch (Exception ex)
            {
                // The clipboard can be held by another application for a moment; report it, do not crash.
                Status = $"Could not copy: {ex.Message}";
            }
        }

        private async Task ClearCopiedLaterAsync(string text)
        {
            await Task.Delay(1600);
            if (string.Equals(_copiedText, text, StringComparison.Ordinal)) CopiedText = string.Empty;
        }

        private void HandleBackgroundException(Exception ex)
        {
            Status = ex.Message;
            IsLoading = false;
            IsSearching = false;
        }

        private static Brush Frozen(string hex)
        {
            var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
            brush.Freeze();
            return brush;
        }

        private void OnPropertyChanged(string name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
