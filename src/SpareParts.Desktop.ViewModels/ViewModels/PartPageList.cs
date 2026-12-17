using SpareParts.Desktop.Wpf.Helpers;
using SpareParts.Desktop.Wpf.Management;
using SpareParts.Domain.Inventory;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;

namespace SpareParts.Desktop.Wpf.ViewModels
{
    /// <summary>A list of parts that asks the server for one page at a time instead of loading every part.</summary>
    public sealed class PartPageList : INotifyPropertyChanged
    {
        private const int DebounceMilliseconds = 200;
        private const int MaxQueryLength = 100;

        private readonly Func<PartSearchRequest, Task<PartSearchResultDto>> _search;
        private readonly Func<PartSearchRequest> _buildRequest;
        private readonly Action<Exception> _onError;
        private readonly int _pageSize;
        private int _version;
        private int _page;
        private int _totalCount;
        private bool _isLoading;

        /// <param name="search">Sends one search to the server.</param>
        /// <param name="buildRequest">The filters of the screen; the page is filled in here.</param>
        /// <param name="pageSize">How many parts to ask for at a time.</param>
        /// <param name="onError">Told about a failure the caller is not waiting for: typing and "Show more".</param>
        public PartPageList(
            Func<PartSearchRequest, Task<PartSearchResultDto>> search,
            Func<PartSearchRequest> buildRequest,
            int pageSize,
            Action<Exception> onError)
        {
            _search = search;
            _buildRequest = buildRequest;
            _pageSize = Math.Clamp(pageSize, 1, PartSearchRequest.MaxPageSize);
            _onError = onError;
            ShowMoreCommand = new RelayCommand(_ => ShowMoreAsync().SafeFireAndForget(_onError));
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Raised after a page is in <see cref="Items"/>, with its parts and whether it replaced the list.</summary>
        public event Action<IReadOnlyList<PartSearchItemDto>, bool>? PageApplied;

        public ObservableCollection<PartSearchItemDto> Items { get; } = new BulkObservableCollection<PartSearchItemDto>();

        public ICommand ShowMoreCommand { get; }

        /// <summary>True while the items are being swapped, when a bound list drops its selection by itself.</summary>
        public bool IsApplying { get; private set; }

        public int TotalCount => _totalCount;

        public bool CanShowMore => _page * _pageSize < _totalCount;

        public bool HasItems => Items.Count > 0;

        public string CountText => _totalCount == 0
            ? string.Empty
            : $"Showing {Items.Count:N0} of {_totalCount:N0} part(s).";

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

        /// <summary>The typed text as the server accepts it.</summary>
        public static string ToQuery(string? text)
        {
            var query = (text ?? string.Empty).Trim();
            return query.Length <= MaxQueryLength ? query : query[..MaxQueryLength];
        }

        /// <summary>Loads the first page. False when a newer search took over.</summary>
        public Task<bool> LoadAsync() => LoadVersionAsync(++_version);

        /// <summary>Loads the first page once typing pauses.</summary>
        public void LoadSoon() => LoadSoonAsync(++_version).SafeFireAndForget(_onError);

        public PartSearchItemDto? Find(int? partId)
            => partId is int id ? Items.FirstOrDefault(part => part.Id == id) : null;

        /// <summary>Returns the part, putting it at the top of the list when its page is not loaded. Null when it does not exist.</summary>
        public async Task<PartSearchItemDto?> ShowPartAsync(int partId)
        {
            if (Find(partId) is { } listed)
            {
                return listed;
            }

            var result = await _search(new PartSearchRequest { PartId = partId, Page = 1, PageSize = 1 });
            return result.Items.FirstOrDefault(part => part.Id == partId) is { } found ? Keep(found) : null;
        }

        /// <summary>Puts a known part at the top of the list when it is not there.</summary>
        public PartSearchItemDto Keep(PartSearchItemDto part)
        {
            if (Find(part.Id) is { } listed)
            {
                return listed;
            }

            Items.Insert(0, part);
            OnListChanged();
            return part;
        }

        public void Clear()
        {
            _version++;
            _page = 0;
            _totalCount = 0;
            IsLoading = false;
            Apply([], isFirstPage: true);
        }

        private async Task LoadSoonAsync(int version)
        {
            await Task.Delay(DebounceMilliseconds);
            if (version == _version)
            {
                await LoadVersionAsync(version);
            }
        }

        private async Task<bool> LoadVersionAsync(int version)
        {
            IsLoading = true;
            try
            {
                var result = await _search(BuildRequest(1));
                if (version != _version)
                {
                    return false;
                }

                _page = 1;
                _totalCount = result.TotalCount;
                Apply(result.Items, isFirstPage: true);
                return true;
            }
            catch (Exception) when (version != _version)
            {
                return false;
            }
            finally
            {
                if (version == _version)
                {
                    IsLoading = false;
                }
            }
        }

        private async Task ShowMoreAsync()
        {
            if (IsLoading || !CanShowMore)
            {
                return;
            }

            var version = _version;
            IsLoading = true;
            try
            {
                var result = await _search(BuildRequest(_page + 1));
                if (version != _version)
                {
                    return;
                }

                _page++;
                _totalCount = result.TotalCount;
                Apply(result.Items.Where(part => Find(part.Id) is null).ToList(), isFirstPage: false);
            }
            catch (Exception) when (version != _version)
            {
                // A newer search replaced this page.
            }
            finally
            {
                if (version == _version)
                {
                    IsLoading = false;
                }
            }
        }

        private PartSearchRequest BuildRequest(int page)
        {
            var request = _buildRequest();
            request.Page = page;
            request.PageSize = _pageSize;
            return request;
        }

        private void Apply(IReadOnlyList<PartSearchItemDto> parts, bool isFirstPage)
        {
            IsApplying = true;
            try
            {
                if (isFirstPage)
                {
                    Items.ReplaceWith(parts);
                }
                else
                {
                    foreach (var part in parts)
                    {
                        Items.Add(part);
                    }
                }
            }
            finally
            {
                IsApplying = false;
            }

            OnListChanged();
            PageApplied?.Invoke(parts, isFirstPage);
        }

        private void OnListChanged()
        {
            OnPropertyChanged(nameof(TotalCount));
            OnPropertyChanged(nameof(CanShowMore));
            OnPropertyChanged(nameof(HasItems));
            OnPropertyChanged(nameof(CountText));
        }

        private void OnPropertyChanged(string propertyName)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
