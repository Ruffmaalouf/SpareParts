using SpareParts.Desktop.Wpf;
using SpareParts.Desktop.Wpf.Helpers;
using SpareParts.Desktop.Wpf.Interfaces;
using SpareParts.Domain.Communications;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using System.Windows.Media;

namespace SpareParts.Desktop.Wpf.ViewModels
{
    public sealed class WhatsAppInboxViewModel : INotifyPropertyChanged
    {
        private readonly ICrudApiClient _crudApi;
        private string _status = "Ready.";
        private Brush _statusBrush = Brushes.LightGreen;
        private bool _isLoading;
        private bool _isShowingCampaigns;
        private bool _hasLoadedCampaigns;
        private string _campaignSegment = WhatsAppCampaignSegments.AllCustomers;
        private string _campaignLanguage = "ArabicEnglish";
        private bool _campaignIncludeImages = true;
        private string _campaignName = string.Empty;
        private string _campaignNote = string.Empty;
        private string _campaignMessage = string.Empty;
        private int _campaignRecipientCount;
        private int _campaignAttachmentCount;
        private int _campaignSentCount;
        private int _campaignFailedCount;

        public WhatsAppInboxViewModel(ICrudApiClient crudApi, Action<string, int> openPerson)
        {
            _crudApi = crudApi;
            Chats = new WhatsAppChatsViewModel(crudApi, openPerson);
            LoadCampaignBuilderCommand = new RelayCommand(_ => LoadCampaignBuilderAsync().SafeFireAndForget(HandleBackgroundException));
            PreviewCampaignCommand = new RelayCommand(_ => PreviewCampaignAsync().SafeFireAndForget(HandleBackgroundException));
            SendCampaignCommand = new RelayCommand(_ => SendCampaignAsync().SafeFireAndForget(HandleBackgroundException));
        }

        public WhatsAppChatsViewModel Chats { get; }
        public ObservableCollection<CampaignOptionViewModel> CampaignSegments { get; } = new(new[]
        {
            new CampaignOptionViewModel("All customers", WhatsAppCampaignSegments.AllCustomers),
            new CampaignOptionViewModel("Active customers", WhatsAppCampaignSegments.ActiveCustomers),
            new CampaignOptionViewModel("Unpaid customers", WhatsAppCampaignSegments.UnpaidCustomers),
            new CampaignOptionViewModel("Waiting for parts", WhatsAppCampaignSegments.WaitingForParts),
            new CampaignOptionViewModel("Recent buyers", WhatsAppCampaignSegments.RecentBuyers),
            new CampaignOptionViewModel("Inactive customers", WhatsAppCampaignSegments.InactiveCustomers)
        });
        public ObservableCollection<CampaignOptionViewModel> CampaignLanguages { get; } = new(new[]
        {
            new CampaignOptionViewModel("Arabic + English", "ArabicEnglish"),
            new CampaignOptionViewModel("Arabic", "Arabic"),
            new CampaignOptionViewModel("English", "English")
        });
        public ObservableCollection<WhatsAppCampaignAssetItemViewModel> CampaignAssets { get; } = new();
        public ObservableCollection<WhatsAppCampaignRecipientDto> CampaignRecipients { get; } = new();
        public ObservableCollection<WhatsAppCampaignSummaryDto> RecentCampaigns { get; } = new();

        public ICommand LoadCampaignBuilderCommand { get; }
        public ICommand PreviewCampaignCommand { get; }
        public ICommand SendCampaignCommand { get; }

        public string CampaignSegment
        {
            get => _campaignSegment;
            set
            {
                if (_campaignSegment == value)
                {
                    return;
                }

                _campaignSegment = value;
                OnPropertyChanged(nameof(CampaignSegment));
            }
        }

        public string CampaignLanguage
        {
            get => _campaignLanguage;
            set
            {
                if (_campaignLanguage == value)
                {
                    return;
                }

                _campaignLanguage = value;
                OnPropertyChanged(nameof(CampaignLanguage));
            }
        }

        public bool CampaignIncludeImages
        {
            get => _campaignIncludeImages;
            set
            {
                if (_campaignIncludeImages == value)
                {
                    return;
                }

                _campaignIncludeImages = value;
                OnPropertyChanged(nameof(CampaignIncludeImages));
            }
        }

        public string CampaignName
        {
            get => _campaignName;
            set
            {
                if (_campaignName == value)
                {
                    return;
                }

                _campaignName = value;
                OnPropertyChanged(nameof(CampaignName));
            }
        }

        public string CampaignNote
        {
            get => _campaignNote;
            set
            {
                if (_campaignNote == value)
                {
                    return;
                }

                _campaignNote = value;
                OnPropertyChanged(nameof(CampaignNote));
            }
        }

        public string CampaignMessage
        {
            get => _campaignMessage;
            set
            {
                if (_campaignMessage == value)
                {
                    return;
                }

                _campaignMessage = value;
                OnPropertyChanged(nameof(CampaignMessage));
            }
        }

        public int CampaignRecipientCount
        {
            get => _campaignRecipientCount;
            private set
            {
                if (_campaignRecipientCount == value)
                {
                    return;
                }

                _campaignRecipientCount = value;
                OnPropertyChanged(nameof(CampaignRecipientCount));
            }
        }

        public int CampaignAttachmentCount
        {
            get => _campaignAttachmentCount;
            private set
            {
                if (_campaignAttachmentCount == value)
                {
                    return;
                }

                _campaignAttachmentCount = value;
                OnPropertyChanged(nameof(CampaignAttachmentCount));
            }
        }

        public int CampaignSentCount
        {
            get => _campaignSentCount;
            private set
            {
                if (_campaignSentCount == value)
                {
                    return;
                }

                _campaignSentCount = value;
                OnPropertyChanged(nameof(CampaignSentCount));
            }
        }

        public int CampaignFailedCount
        {
            get => _campaignFailedCount;
            private set
            {
                if (_campaignFailedCount == value)
                {
                    return;
                }

                _campaignFailedCount = value;
                OnPropertyChanged(nameof(CampaignFailedCount));
            }
        }

        /// <summary>The campaign lists are only loaded once somebody looks at them.</summary>
        public bool IsShowingCampaigns
        {
            get => _isShowingCampaigns;
            set
            {
                if (_isShowingCampaigns == value)
                {
                    return;
                }

                _isShowingCampaigns = value;
                OnPropertyChanged(nameof(IsShowingCampaigns));
                if (value && !_hasLoadedCampaigns)
                {
                    _hasLoadedCampaigns = true;
                    LoadCampaignBuilderAsync().SafeFireAndForget(HandleBackgroundException);
                }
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

        public async Task LoadCampaignBuilderAsync()
        {
            IsLoading = true;
            Status = "Loading campaign builder...";
            StatusBrush = Brushes.LightGoldenrodYellow;

            try
            {
                var assetsTask = _crudApi.GetAllAsync<WhatsAppCampaignAssetDto>("api/communications/campaign-assets");
                var recentTask = _crudApi.GetAllAsync<WhatsAppCampaignSummaryDto>("api/communications/campaigns/recent?take=30");
                await Task.WhenAll(assetsTask, recentTask);

                System.Windows.Application.Current.Dispatcher.Invoke(() =>
                {
                    var selectedKeys = CampaignAssets
                        .Where(item => item.IsSelected)
                        .Select(item => item.AssetKey)
                        .ToHashSet(StringComparer.Ordinal);

                    CampaignAssets.Clear();
                    foreach (var asset in assetsTask.Result.Select(dto => new WhatsAppCampaignAssetItemViewModel(dto)))
                    {
                        asset.IsSelected = selectedKeys.Contains(asset.AssetKey);
                        CampaignAssets.Add(asset);
                    }

                    RecentCampaigns.Clear();
                    foreach (var campaign in recentTask.Result)
                    {
                        RecentCampaigns.Add(campaign);
                    }
                });

                Status = "Campaign builder loaded.";
                StatusBrush = Brushes.LightGreen;
            }
            catch (ApiClientException ex)
            {
                Status = $"API error ({ex.Code}): {ex.Message}";
                StatusBrush = Brushes.OrangeRed;
            }
            catch (Exception ex)
            {
                Status = $"Could not load campaigns: {ex.Message}";
                StatusBrush = Brushes.OrangeRed;
            }
            finally
            {
                IsLoading = false;
            }
        }

        private async Task PreviewCampaignAsync()
        {
            IsLoading = true;
            Status = "Generating campaign message...";
            StatusBrush = Brushes.LightGoldenrodYellow;

            try
            {
                var response = await _crudApi.PostAsync<WhatsAppCampaignPreviewResponse>(
                    "api/communications/campaign-preview",
                    BuildCampaignRequest());

                System.Windows.Application.Current.Dispatcher.Invoke(() =>
                {
                    CampaignMessage = response.MessageBody;
                    CampaignRecipientCount = response.RecipientCount;
                    CampaignAttachmentCount = response.AttachmentCount;
                    CampaignRecipients.Clear();
                    foreach (var recipient in response.Recipients.Take(24))
                    {
                        CampaignRecipients.Add(recipient);
                    }
                });

                Status = $"Preview ready for {response.RecipientCount:N0} customer(s).";
                StatusBrush = Brushes.LightGreen;
            }
            catch (ApiClientException ex)
            {
                Status = $"API error ({ex.Code}): {ex.Message}";
                StatusBrush = Brushes.OrangeRed;
            }
            catch (Exception ex)
            {
                Status = $"Could not preview campaign: {ex.Message}";
                StatusBrush = Brushes.OrangeRed;
            }
            finally
            {
                IsLoading = false;
            }
        }

        private async Task SendCampaignAsync()
        {
            IsLoading = true;
            Status = "Sending WhatsApp campaign...";
            StatusBrush = Brushes.LightGoldenrodYellow;

            try
            {
                var request = BuildSendCampaignRequest();
                var response = await _crudApi.PostAsync<WhatsAppCampaignSendResponse>(
                    "api/communications/campaigns/send",
                    request);

                CampaignSentCount = response.SentCount + response.PreparedCount;
                CampaignFailedCount = response.FailedCount;
                CampaignRecipientCount = response.RecipientCount;
                CampaignAttachmentCount = response.AttachmentCount;
                CampaignMessage = response.MessageBody;

                await LoadCampaignBuilderAsync();

                Status = $"Campaign {response.Status.ToLowerInvariant()}: {CampaignSentCount:N0} prepared/sent, {response.FailedCount:N0} failed.";
                StatusBrush = response.FailedCount > 0 ? Brushes.LightGoldenrodYellow : Brushes.LightGreen;
            }
            catch (ApiClientException ex)
            {
                Status = $"API error ({ex.Code}): {ex.Message}";
                StatusBrush = Brushes.OrangeRed;
            }
            catch (Exception ex)
            {
                Status = $"Could not send campaign: {ex.Message}";
                StatusBrush = Brushes.OrangeRed;
            }
            finally
            {
                IsLoading = false;
            }
        }

        private SendWhatsAppCampaignRequest BuildSendCampaignRequest()
        {
            var request = BuildCampaignRequest();
            return new SendWhatsAppCampaignRequest
            {
                Segment = request.Segment,
                CustomerIds = request.CustomerIds,
                PartIds = request.PartIds,
                UsedCarIds = request.UsedCarIds,
                Language = request.Language,
                IncludeImages = request.IncludeImages,
                Note = request.Note,
                MaxRecipients = request.MaxRecipients,
                Name = CampaignName,
                MessageBodyOverride = CampaignMessage
            };
        }

        private WhatsAppCampaignPreviewRequest BuildCampaignRequest()
        {
            var selectedParts = CampaignAssets
                .Where(asset => asset.IsSelected && string.Equals(asset.AssetType, "Part", StringComparison.OrdinalIgnoreCase))
                .Select(asset => asset.Id)
                .ToList();
            var selectedCars = CampaignAssets
                .Where(asset => asset.IsSelected && string.Equals(asset.AssetType, "Car", StringComparison.OrdinalIgnoreCase))
                .Select(asset => asset.Id)
                .ToList();

            return new WhatsAppCampaignPreviewRequest
            {
                Segment = CampaignSegment,
                Language = CampaignLanguage,
                IncludeImages = CampaignIncludeImages,
                Note = CampaignNote,
                MaxRecipients = 100,
                PartIds = selectedParts,
                UsedCarIds = selectedCars
            };
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        private void OnPropertyChanged(string name)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

        private void HandleBackgroundException(Exception ex)
        {
            Status = $"Background task failed: {ex.Message}";
            StatusBrush = Brushes.OrangeRed;
        }
    }
}
