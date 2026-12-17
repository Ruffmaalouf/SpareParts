using SpareParts.Desktop.Wpf.Helpers;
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
using System.Windows.Media;

namespace SpareParts.Desktop.Wpf.ViewModels
{
    public sealed class PartCompatibilityViewModel : INotifyPropertyChanged
    {
        private const double CanvasWidth = 940;
        private const double CanvasHeight = 560;
        private const int VisiblePartCount = 160;
        private readonly IPartsApiClient _partsApi;
        private readonly ICrudApiClient _crudApi;
        private readonly PartPageList _parts;
        private readonly List<PartCompatibilityPartRow> _relatedParts = new();
        private readonly Dictionary<int, UsedCarDto> _carsById = new();
        private PartCompatibilityPartRow? _selectedPart;
        private string _searchText = string.Empty;
        private string _status = "Load inventory to inspect part compatibility.";
        private string _partCountSummary = "No parts loaded.";
        private Brush _statusBrush = Brushes.LightGray;
        private bool _isLoading;
        private bool _isReplacingParts;
        private int _relatedVersion;

        public PartCompatibilityViewModel(IPartsApiClient partsApi, ICrudApiClient crudApi)
        {
            _partsApi = partsApi;
            _crudApi = crudApi;
            _parts = new PartPageList(
                partsApi.SearchPartsAsync,
                () => new PartSearchRequest { Q = PartPageList.ToQuery(SearchText), Wide = true },
                VisiblePartCount,
                HandleBackgroundException);
            _parts.PageApplied += (parts, _) => ShowParts(parts);
            LoadCommand = new RelayCommand(_ => LoadAsync().SafeFireAndForget(HandleBackgroundException));
            RefreshCommand = LoadCommand;
            SelectGraphNodeCommand = new RelayCommand(SelectGraphNode);
            SelectProofPartCommand = new RelayCommand(parameter =>
            {
                if (parameter is PartCompatibilityProofPart proof)
                {
                    SelectedPart = proof.Part;
                }
                else if (parameter is PartCompatibilityPartRow part)
                {
                    SelectedPart = part;
                }
            });
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        public ObservableCollection<PartCompatibilityPartRow> FilteredParts { get; } = new();
        public ObservableCollection<MetricTile> MetricTiles { get; } = new();
        public ObservableCollection<PartCompatibilityGraphNode> GraphNodes { get; } = new();
        public ObservableCollection<PartCompatibilityGraphEdge> GraphEdges { get; } = new();
        public ObservableCollection<PartCompatibilityFitmentGroup> FitmentGroups { get; } = new();
        public ObservableCollection<PartCompatibilityProofPart> ProofParts { get; } = new();

        public ICommand LoadCommand { get; }
        public ICommand RefreshCommand { get; }
        public ICommand SelectGraphNodeCommand { get; }
        public ICommand SelectProofPartCommand { get; }

        public string SearchText
        {
            get => _searchText;
            set
            {
                if (_searchText == value)
                {
                    return;
                }

                _searchText = value ?? string.Empty;
                OnPropertyChanged(nameof(SearchText));
                _parts.LoadSoon();
            }
        }

        public PartCompatibilityPartRow? SelectedPart
        {
            get => _selectedPart;
            set
            {
                // The list drops its selection while its rows are swapped; the chosen part stays.
                if (ReferenceEquals(_selectedPart, value) || (value == null && _isReplacingParts))
                {
                    return;
                }

                var isSamePart = value != null && value.Id == _selectedPart?.Id;

                _selectedPart = value;
                OnPropertyChanged(nameof(SelectedPart));
                OnPropertyChanged(nameof(SelectedPartTitle));
                OnPropertyChanged(nameof(SelectedPartSubtitle));
                OnPropertyChanged(nameof(SelectedPartVehicle));
                OnPropertyChanged(nameof(SelectedPartPrice));
                if (!isSamePart)
                {
                    LoadRelatedPartsAsync().SafeFireAndForget(HandleBackgroundException);
                }
            }
        }

        public string SelectedPartTitle => SelectedPart?.Name ?? "Select a part";

        public string SelectedPartSubtitle => SelectedPart == null
            ? "Search by part name, code, OEM, or vehicle."
            : $"{SelectedPart.DisplayCode} - OEM {SelectedPart.OemDisplay}";

        public string SelectedPartVehicle => SelectedPart?.VehicleLabel ?? "No donor vehicle linked";

        public string SelectedPartPrice => SelectedPart?.PriceLabel ?? string.Empty;

        public string Status
        {
            get => _status;
            private set
            {
                if (_status == value)
                {
                    return;
                }

                _status = value;
                OnPropertyChanged(nameof(Status));
            }
        }

        public Brush StatusBrush
        {
            get => _statusBrush;
            private set
            {
                if (_statusBrush == value)
                {
                    return;
                }

                _statusBrush = value;
                OnPropertyChanged(nameof(StatusBrush));
            }
        }

        public string PartCountSummary
        {
            get => _partCountSummary;
            private set
            {
                if (_partCountSummary == value)
                {
                    return;
                }

                _partCountSummary = value;
                OnPropertyChanged(nameof(PartCountSummary));
            }
        }

        public bool IsLoading
        {
            get => _isLoading;
            private set
            {
                if (_isLoading == value)
                {
                    return;
                }

                _isLoading = value;
                OnPropertyChanged(nameof(IsLoading));
            }
        }

        public async Task LoadAsync()
        {
            if (IsLoading)
            {
                return;
            }

            IsLoading = true;
            Status = "Loading inventory and donor vehicles...";
            StatusBrush = Brushes.LightGoldenrodYellow;

            try
            {
                var cars = await _crudApi.GetAllAsync<UsedCarDto>("api/usedcars");
                _carsById.Clear();
                foreach (var car in cars)
                {
                    _carsById.TryAdd(car.Id, car);
                }

                await _parts.LoadAsync();
                await LoadRelatedPartsAsync();

                Status = string.IsNullOrWhiteSpace(SearchText)
                    ? $"Loaded {_parts.TotalCount:N0} parts across {_carsById.Count:N0} donor vehicles."
                    : $"Found {_parts.TotalCount:N0} matching parts across {_carsById.Count:N0} donor vehicles.";
                StatusBrush = Brushes.LightGreen;
            }
            catch (Exception ex)
            {
                Status = "Could not load compatibility data.";
                StatusBrush = Brushes.IndianRed;
                AppNotificationCenter.Instance.Publish($"Compatibility graph failed to load: {ex.Message}", false);
                ClearGraph();
            }
            finally
            {
                IsLoading = false;
            }
        }

        private PartCompatibilityPartRow ToRow(PartDto part)
            => PartCompatibilityPartRow.From(part, part.UsedCarId is int id ? _carsById.GetValueOrDefault(id) : null);

        private void ShowParts(IReadOnlyList<PartSearchItemDto> parts)
        {
            var rows = parts.Select(ToRow).ToList();
            _isReplacingParts = true;
            try
            {
                Replace(FilteredParts, rows);
            }
            finally
            {
                _isReplacingParts = false;
            }

            PartCountSummary = rows.Count == 0
                ? "No parts match."
                : $"{rows.Count:N0} shown of {_parts.TotalCount:N0} parts";

            var listed = rows.FirstOrDefault(row => row.Id == SelectedPart?.Id);
            if (listed != null)
            {
                SelectedPart = listed;
            }
            else if (rows.Count > 0 && (SelectedPart == null || !string.IsNullOrWhiteSpace(SearchText)))
            {
                SelectedPart = rows[0];
            }
        }

        private async Task LoadRelatedPartsAsync()
        {
            var version = ++_relatedVersion;
            _relatedParts.Clear();
            if (SelectedPart is not { } selected)
            {
                ClearGraph();
                return;
            }

            try
            {
                var related = await _partsApi.GetRelatedPartsAsync(selected.Id);
                if (version != _relatedVersion)
                {
                    return;
                }

                _relatedParts.AddRange(related.Select(ToRow));
                RebuildCompatibility();
            }
            catch (Exception) when (version != _relatedVersion)
            {
                // Another part was chosen meanwhile.
            }
            catch
            {
                // Nothing about the previous part may stay on screen next to this one.
                ClearGraph();
                throw;
            }
        }

        private void RebuildCompatibility()
        {
            if (SelectedPart == null)
            {
                ClearGraph();
                return;
            }

            var matches = _relatedParts
                .Select(part => ScoreCompatibility(SelectedPart, part))
                .Where(match => match.Score >= 52)
                .OrderByDescending(match => match.Score)
                .ThenBy(match => match.Part.VehicleName)
                .ThenBy(match => match.Part.ModelYear)
                .ThenBy(match => match.Part.Name)
                .Take(42)
                .ToList();

            if (!matches.Any(match => match.Part.Id == SelectedPart.Id))
            {
                matches.Insert(0, new CompatibilityMatch(SelectedPart, "Selected part", 120));
            }

            var proofParts = matches
                .Where(match => match.Part.Id != SelectedPart.Id)
                .Take(10)
                .Select(match => new PartCompatibilityProofPart(match.Part, match.Reason, match.Score))
                .ToList();

            var fitmentGroups = BuildFitmentGroups(matches).ToList();

            Replace(ProofParts, proofParts);
            Replace(FitmentGroups, fitmentGroups);
            Replace(MetricTiles, BuildMetrics(matches, fitmentGroups));
            BuildGraph(matches, fitmentGroups, proofParts);
        }

        private static CompatibilityMatch ScoreCompatibility(PartCompatibilityPartRow selected, PartCompatibilityPartRow candidate)
        {
            if (selected.Id == candidate.Id)
            {
                return new CompatibilityMatch(candidate, "Selected part", 120);
            }

            if (selected.HasOem &&
                string.Equals(selected.NormalizedOem, candidate.NormalizedOem, StringComparison.OrdinalIgnoreCase))
            {
                return new CompatibilityMatch(candidate, "OEM match", 98);
            }

            if (selected.CategoryId > 0 &&
                selected.CategoryId == candidate.CategoryId &&
                selected.NormalizedName == candidate.NormalizedName &&
                selected.NormalizedName.Length >= 5)
            {
                return new CompatibilityMatch(candidate, "Same name and category", 84);
            }

            var tokenOverlap = CalculateTokenOverlap(selected.NameTokens, candidate.NameTokens);
            if (selected.CategoryId > 0 && selected.CategoryId == candidate.CategoryId && tokenOverlap >= 0.66)
            {
                return new CompatibilityMatch(candidate, "Name tokens and category", 72);
            }

            if (selected.NormalizedName == candidate.NormalizedName && selected.NormalizedName.Length >= 6)
            {
                return new CompatibilityMatch(candidate, "Name match", 64);
            }

            if (selected.UsedCarId.HasValue &&
                selected.UsedCarId == candidate.UsedCarId &&
                selected.CategoryId == candidate.CategoryId)
            {
                return new CompatibilityMatch(candidate, "Same donor category", 56);
            }

            return new CompatibilityMatch(candidate, "Not matched", 0);
        }

        private IEnumerable<PartCompatibilityFitmentGroup> BuildFitmentGroups(IEnumerable<CompatibilityMatch> matches)
        {
            return matches
                .Where(match => match.Part.UsedCarId.HasValue && match.Part.UsedCarId.Value > 0)
                .GroupBy(match => string.IsNullOrWhiteSpace(match.Part.VehicleName) ? "Unlinked vehicle" : match.Part.VehicleName)
                .Select(group =>
                {
                    var years = group
                        .Select(match => match.Part.ModelYear)
                        .Where(year => year > 0)
                        .Distinct()
                        .OrderBy(year => year)
                        .ToList();

                    var reasons = group
                        .Select(match => match.Reason)
                        .Distinct(StringComparer.OrdinalIgnoreCase)
                        .ToList();

                    var partCodes = group
                        .Select(match => match.Part.DisplayCode)
                        .Distinct(StringComparer.OrdinalIgnoreCase)
                        .Take(4)
                        .ToList();

                    return new PartCompatibilityFitmentGroup
                    {
                        ModelName = group.Key,
                        YearRange = FormatYearRange(years),
                        PartCount = group.Select(match => match.Part.Id).Distinct().Count(),
                        DonorCount = group.Select(match => match.Part.UsedCarId).Distinct().Count(),
                        ReasonText = reasons.Count == 0 ? "Compatibility evidence" : string.Join(", ", reasons),
                        ProofCodes = partCodes.Count == 0 ? "No part codes" : string.Join(", ", partCodes)
                    };
                })
                .OrderByDescending(group => group.PartCount)
                .ThenBy(group => group.ModelName)
                .Take(12);
        }

        private IReadOnlyList<MetricTile> BuildMetrics(
            IReadOnlyCollection<CompatibilityMatch> matches,
            IReadOnlyCollection<PartCompatibilityFitmentGroup> fitmentGroups)
        {
            var matchingParts = Math.Max(0, matches.Select(match => match.Part.Id).Distinct().Count() - 1);
            var donorCars = matches
                .Select(match => match.Part.UsedCarId)
                .Where(id => id.HasValue)
                .Distinct()
                .Count();
            var availableStock = matches
                .Where(match => match.Part.Id != SelectedPart?.Id)
                .Sum(match => Math.Max(0, match.Part.AvailableQuantity));

            return new List<MetricTile>
            {
                new("Models", fitmentGroups.Count.ToString("N0", CultureInfo.InvariantCulture), "Distinct fitment groups", Accent("#FF29B6F6")),
                new("Donor cars", donorCars.ToString("N0", CultureInfo.InvariantCulture), "Linked vehicle records", Accent("#FFFFB74D")),
                new("Also fits", matchingParts.ToString("N0", CultureInfo.InvariantCulture), "Compatible part records", Accent("#FF81C784")),
                new("Available", availableStock.ToString("N0", CultureInfo.InvariantCulture), "Units in candidate stock", Accent("#FFE57373"))
            };
        }

        private void BuildGraph(
            IReadOnlyCollection<CompatibilityMatch> matches,
            IReadOnlyList<PartCompatibilityFitmentGroup> fitmentGroups,
            IReadOnlyList<PartCompatibilityProofPart> proofParts)
        {
            GraphNodes.Clear();
            GraphEdges.Clear();

            if (SelectedPart == null)
            {
                return;
            }

            var center = new PartCompatibilityGraphNode
            {
                Title = Shorten(SelectedPart.Name, 24),
                Subtitle = SelectedPart.DisplayCode,
                X = CanvasWidth / 2,
                Y = CanvasHeight / 2,
                Radius = 74,
                Fill = Accent("#FFFF7043"),
                Stroke = Accent("#FFFFAB91"),
                Foreground = Brushes.White,
                StrokeThickness = 3,
                Part = SelectedPart
            };
            GraphNodes.Add(center);

            var groupNodes = fitmentGroups.Take(10).ToList();
            var groupRadiusX = 310.0;
            var groupRadiusY = 190.0;
            for (var i = 0; i < groupNodes.Count; i++)
            {
                var angle = -Math.PI / 2 + (2 * Math.PI * i / Math.Max(1, groupNodes.Count));
                var group = groupNodes[i];
                var node = new PartCompatibilityGraphNode
                {
                    Title = Shorten(group.ModelName, 22),
                    Subtitle = group.YearRange,
                    X = CanvasWidth / 2 + Math.Cos(angle) * groupRadiusX,
                    Y = CanvasHeight / 2 + Math.Sin(angle) * groupRadiusY,
                    Radius = 48,
                    Fill = Accent(i % 2 == 0 ? "#FF203A43" : "#FF244B5A"),
                    Stroke = Accent("#FF4DD0E1"),
                    Foreground = Brushes.White,
                    StrokeThickness = 2
                };
                GraphNodes.Add(node);
                GraphEdges.Add(new PartCompatibilityGraphEdge(center.X, center.Y, node.X, node.Y, Accent("#884DD0E1"), 2.2));
            }

            var proofNodes = proofParts.Take(8).ToList();
            for (var i = 0; i < proofNodes.Count; i++)
            {
                var angle = Math.PI / 7 + (5 * Math.PI / 7 * i / Math.Max(1, proofNodes.Count - 1));
                var proof = proofNodes[i];
                var node = new PartCompatibilityGraphNode
                {
                    Title = Shorten(proof.Part.DisplayCode, 18),
                    Subtitle = Shorten(proof.Reason, 18),
                    X = CanvasWidth / 2 + Math.Cos(angle) * 355,
                    Y = CanvasHeight / 2 + Math.Sin(angle) * 225,
                    Radius = 38,
                    Fill = Accent("#FF2E7D32"),
                    Stroke = Accent("#FFA5D6A7"),
                    Foreground = Brushes.White,
                    StrokeThickness = 2,
                    Part = proof.Part
                };
                GraphNodes.Add(node);
                GraphEdges.Add(new PartCompatibilityGraphEdge(center.X, center.Y, node.X, node.Y, Accent("#66A5D6A7"), 1.8));
            }
        }

        private void SelectGraphNode(object? parameter)
        {
            if (parameter is PartCompatibilityGraphNode node && node.Part != null)
            {
                SelectedPart = node.Part;
            }
        }

        private void ClearGraph()
        {
            GraphNodes.Clear();
            GraphEdges.Clear();
            FitmentGroups.Clear();
            ProofParts.Clear();
            MetricTiles.Clear();
        }

        private static double CalculateTokenOverlap(IReadOnlyCollection<string> left, IReadOnlyCollection<string> right)
        {
            if (left.Count == 0 || right.Count == 0)
            {
                return 0;
            }

            var rightSet = new HashSet<string>(right, StringComparer.OrdinalIgnoreCase);
            var matches = left.Count(token => rightSet.Contains(token));
            return (double)matches / Math.Max(left.Count, right.Count);
        }

        private static string FormatYearRange(IReadOnlyList<int> years)
        {
            if (years.Count == 0)
            {
                return "Year unknown";
            }

            if (years.Count == 1)
            {
                return years[0].ToString(CultureInfo.InvariantCulture);
            }

            return $"{years.First()}-{years.Last()}";
        }

        private static string Shorten(string value, int maxLength)
        {
            if (string.IsNullOrWhiteSpace(value) || value.Length <= maxLength)
            {
                return string.IsNullOrWhiteSpace(value) ? "Unknown" : value;
            }

            return value[..Math.Max(0, maxLength - 1)] + "...";
        }

        private static string NormalizeSearch(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return string.Empty;
            }

            var chars = value
                .Trim()
                .Select(ch => char.IsLetterOrDigit(ch) ? char.ToLowerInvariant(ch) : ' ')
                .ToArray();

            return string.Join(" ", new string(chars)
                .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
        }

        private static SolidColorBrush Accent(string hex)
        {
            var brush = (SolidColorBrush)new BrushConverter().ConvertFromString(hex)!;
            brush.Freeze();
            return brush;
        }

        private static void Replace<T>(ObservableCollection<T> target, IEnumerable<T> source)
        {
            target.Clear();
            foreach (var item in source)
            {
                target.Add(item);
            }
        }

        private static void HandleBackgroundException(Exception ex)
        {
            AppNotificationCenter.Instance.Publish($"Compatibility graph error: {ex.Message}", false);
        }

        private void OnPropertyChanged(string propertyName)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
