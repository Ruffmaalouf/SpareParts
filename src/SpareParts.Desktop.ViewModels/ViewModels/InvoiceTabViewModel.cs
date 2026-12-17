using SpareParts.Desktop.Wpf.Helpers;
using SpareParts.Desktop.Wpf;
using SpareParts.Domain.Communications;
using SpareParts.Domain.Inventory;
using SpareParts.Domain.MasterData;
using SpareParts.Domain.Sales;
using SpareParts.Domain.Transactions;
using System;
using System.Collections.ObjectModel;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;

namespace SpareParts.Desktop.Wpf.ViewModels
{
    public class InvoiceTabViewModel : INotifyPropertyChanged
    {
        private static int _counter;

        public int TabNumber { get; } = ++_counter;

        private string? _invoiceNumber;
        public string Header => string.IsNullOrWhiteSpace(_invoiceNumber) ? $"Invoice #{TabNumber}" : $"Invoice {_invoiceNumber}";

        public int? InvoiceId { get; private set; }

        public ObservableCollection<PosItemViewModel> Items { get; } = new();
        public ObservableCollection<TransactionTypeDto> TransactionTypes { get; } = new();
        public ObservableCollection<string> CurrencyCodes { get; } = new();
        public ObservableCollection<TransactionTimelineStepDto> PostingTimeline { get; } = new();

        // ── Invoice header ────────────────────────────────────────────────────

        private int? _customerId;
        public int? CustomerId
        {
            get => _customerId;
            set { _customerId = value; OnPropertyChanged(nameof(CustomerId)); }
        }

        private int? _warehouseId;
        public int? WarehouseId
        {
            get => _warehouseId;
            set
            {
                if (_warehouseId == value) return;
                _warehouseId = value;
                OnPropertyChanged(nameof(WarehouseId));
                StockLookupNeeded?.Invoke(this, EventArgs.Empty);
            }
        }

        private DateTime _invoiceDate = DateTime.Now;
        public DateTime InvoiceDate
        {
            get => _invoiceDate;
            set { _invoiceDate = value; OnPropertyChanged(nameof(InvoiceDate)); }
        }

        private decimal _paidAmount;
        public decimal PaidAmount
        {
            get => _paidAmount;
            set
            {
                _paidAmount = value;
                if (!PartFinderText.TryReadAmount(_paidInput, out var typed) || typed != value)
                {
                    _paidInput = PartFinderText.Input(value);
                    OnPropertyChanged(nameof(PaidInput));
                }

                OnPropertyChanged(nameof(PaidAmount));
                OnPropertyChanged(nameof(PaidAmountBase));
                OnPropertyChanged(nameof(RemainingAmountCounter));
                OnPropertyChanged(nameof(RemainingAmountUsd));
                OnPropertyChanged(nameof(RemainingAmountBase));
                OnPropertyChanged(nameof(CanIssueSalePayment));
            }
        }

        private string _paidInput = "0";

        /// <summary>The paid amount as it is being typed. Until the cashier types one, it follows the total.</summary>
        public string PaidInput
        {
            get => _paidInput;
            set
            {
                if (_paidInput == value) return;
                _paidInput = value;
                _paidFollowsTotal = false;
                OnPropertyChanged(nameof(PaidInput));
                PaidAmount = PartFinderText.TryReadAmount(value, out var paid) ? paid : 0m;
            }
        }

        // ── Payment of a new sale: cash, card or later ───────────────────────

        private bool _paidFollowsTotal = true;
        private string _salePayment = CashPayment;
        public string SalePayment
        {
            get => _salePayment;
            private set
            {
                _salePayment = value;
                _paidFollowsTotal = true;
                OnPropertyChanged(nameof(SalePayment));
                OnPropertyChanged(nameof(IsCashSale));
                OnPropertyChanged(nameof(IsCardSale));
                OnPropertyChanged(nameof(IsLaterSale));
                OnPropertyChanged(nameof(ShowPaidNow));
                FollowTotal();
            }
        }

        public bool IsCashSale { get => _salePayment == CashPayment; set { if (value) SalePayment = CashPayment; } }
        public bool IsCardSale { get => _salePayment == CardPayment; set { if (value) SalePayment = CardPayment; } }
        public bool IsLaterSale { get => _salePayment == LaterPayment; set { if (value) SalePayment = LaterPayment; } }
        public bool ShowPaidNow => IsModifyMode || !IsLaterSale;

        private string _saleNotes = string.Empty;
        public string SaleNotes
        {
            get => _saleNotes;
            set { _saleNotes = value; OnPropertyChanged(nameof(SaleNotes)); }
        }

        private bool _isSaleDetailsOpen;
        /// <summary>Warehouse, date, currency and notes are shown.</summary>
        public bool IsSaleDetailsOpen
        {
            get => _isSaleDetailsOpen;
            set { _isSaleDetailsOpen = value; OnPropertyChanged(nameof(IsSaleDetailsOpen)); }
        }

        public string LinesSummary => $"{Items.Count} {(Items.Count == 1 ? "part" : "parts")}";
        public bool HasLines => Items.Count > 0;
        public string CurrencyMark => PartFinderText.CurrencyMark(SelectedCurrencyCode);
        public string TotalText => PartFinderText.Amount(TotalAmount);

        public decimal TotalAmount => Items.Sum(i => i.LineTotal);
        public decimal BaseAmountTotal => Items.Sum(i => i.BaseAmount);
        public decimal PaidAmountBase => PaidAmount * SelectedCounterRate;
        public decimal RemainingAmountCounter => TotalAmount - PaidAmount;
        public decimal RemainingAmountUsd => RemainingAmountCounter;
        public decimal RemainingAmountBase => BaseAmountTotal - PaidAmountBase;
        public string TotalCounterLabel => $"Total ({SelectedCurrencyCode}):";
        public string PaidCounterLabel => $"Paid ({SelectedCurrencyCode}):";
        public string RemainingCounterLabel => $"Remaining ({SelectedCurrencyCode}):";

        private bool _isLoadedFromSearch;
        public bool IsLoadedFromSearch
        {
            get => _isLoadedFromSearch;
            private set
            {
                if (_isLoadedFromSearch == value)
                {
                    return;
                }

                _isLoadedFromSearch = value;
                OnPropertyChanged(nameof(IsLoadedFromSearch));
                OnPropertyChanged(nameof(IsModifyMode));
                OnPropertyChanged(nameof(IsReviewingSavedInvoice));
                OnPropertyChanged(nameof(ShowPaidNow));
                OnPropertyChanged(nameof(SaleModeTitle));
                OnPropertyChanged(nameof(SaleModeSubtitle));
                OnPropertyChanged(nameof(IsCommunicationEnabled));
                OnPropertyChanged(nameof(IsInvoiceContentEnabled));
                OnPropertyChanged(nameof(CanIssueSalePayment));
            }
        }

        private bool _isInEditMode;
        public bool IsInEditMode
        {
            get => _isInEditMode;
            private set
            {
                if (_isInEditMode == value)
                {
                    return;
                }

                _isInEditMode = value;
                OnPropertyChanged(nameof(IsInEditMode));
                OnPropertyChanged(nameof(IsReviewingSavedInvoice));
                OnPropertyChanged(nameof(IsEditEnabled));
                OnPropertyChanged(nameof(IsSaveEnabled));
                OnPropertyChanged(nameof(IsResetEnabled));
                OnPropertyChanged(nameof(IsCommunicationEnabled));
                OnPropertyChanged(nameof(IsInvoiceContentEnabled));
                OnPropertyChanged(nameof(CanIssueSalePayment));
            }
        }

        public bool IsEditEnabled => IsLoadedFromSearch && !IsInEditMode;
        public bool IsSaveEnabled => IsLoadedFromSearch && IsInEditMode;
        public bool IsResetEnabled => IsLoadedFromSearch && IsInEditMode;
        public bool IsCommunicationEnabled => IsLoadedFromSearch && !IsInEditMode && InvoiceId is > 0;
        public bool IsInvoiceContentEnabled => !IsLoadedFromSearch || IsInEditMode;
        public bool CanIssueSalePayment => IsLoadedFromSearch && !IsInEditMode && InvoiceId is > 0 && PaymentAmount > 0m && RemainingAmountCounter > 0m;
        public bool IsModifyMode => IsLoadedFromSearch;

        /// <summary>A saved invoice is open and not being edited: its timeline and payment take the place of the part search.</summary>
        public bool IsReviewingSavedInvoice => IsLoadedFromSearch && !IsInEditMode;
        public bool HasPostingTimeline => PostingTimeline.Count > 0;
        public string SaleModeTitle => IsModifyMode ? "Modify Sale" : "New Sale";
        public string SaleModeSubtitle => IsModifyMode
            ? "Review and modify invoice details below"
            : "Enter invoice details below";

        private decimal _paymentAmount;
        public decimal PaymentAmount
        {
            get => _paymentAmount;
            set
            {
                if (_paymentAmount == value) return;
                _paymentAmount = value;
                OnPropertyChanged(nameof(PaymentAmount));
                OnPropertyChanged(nameof(CanIssueSalePayment));
            }
        }

        private DateTime? _paymentDate = DateTime.Today;
        public DateTime? PaymentDate
        {
            get => _paymentDate;
            set
            {
                if (_paymentDate == value) return;
                _paymentDate = value;
                OnPropertyChanged(nameof(PaymentDate));
            }
        }

        private string _paymentMethod = "Cash";
        public string PaymentMethod
        {
            get => _paymentMethod;
            set
            {
                if (_paymentMethod == value) return;
                _paymentMethod = value;
                OnPropertyChanged(nameof(PaymentMethod));
            }
        }

        private string _paymentNotes = string.Empty;
        public string PaymentNotes
        {
            get => _paymentNotes;
            set
            {
                if (_paymentNotes == value) return;
                _paymentNotes = value;
                OnPropertyChanged(nameof(PaymentNotes));
            }
        }

        private int? _selectedTransactionTypeId;
        public int? SelectedTransactionTypeId
        {
            get => _selectedTransactionTypeId;
            set
            {
                if (_selectedTransactionTypeId == value) return;
                _selectedTransactionTypeId = value;
                OnPropertyChanged(nameof(SelectedTransactionTypeId));
                ApplySelectedTransactionType();
            }
        }

        private string _selectedCurrencyCode = "USD";
        private string _defaultCurrencyCode = "USD";
        private string _defaultCounterCurrencyCode = "USD";
        private decimal _defaultCounterRate = 1m;
        private string _defaultSalesTransactionTypeName = "Sales";
        public string SelectedCurrencyCode
        {
            get => _selectedCurrencyCode;
            set
            {
                if (string.Equals(_selectedCurrencyCode, value, StringComparison.OrdinalIgnoreCase))
                {
                    return;
                }

                _selectedCurrencyCode = value;
                OnPropertyChanged(nameof(SelectedCurrencyCode));
                OnPropertyChanged(nameof(CurrencyMark));
                OnPropertyChanged(nameof(TotalCounterLabel));
                OnPropertyChanged(nameof(PaidCounterLabel));
                OnPropertyChanged(nameof(RemainingCounterLabel));

                if (!_isSynchronizingSelection)
                {
                    ApplySelectedCurrencyCode();
                }
            }
        }

        private decimal _selectedCounterRate = 1m;
        public decimal SelectedCounterRate
        {
            get => _selectedCounterRate;
            private set { _selectedCounterRate = value; OnPropertyChanged(nameof(SelectedCounterRate)); }
        }

        // ── Dependencies / Commands ──────────────────────────────────────────
        private const string CashPayment = "Cash";
        private const string CardPayment = "Card";
        private const string LaterPayment = "Later";

        private readonly ISalesApiClient _salesApi;
        private readonly ICrudApiClient _crudApi;
        private bool _isSubmitting;
        private InvoiceSnapshot? _snapshot;
        private bool _isSynchronizingSelection;
        private readonly Dictionary<string, decimal> _currencyRatesByCode = new(StringComparer.OrdinalIgnoreCase);
        private readonly List<PosItemViewModel> _watchedItems = new();

        /// <summary>A part was added, removed or its quantity changed.</summary>
        public event EventHandler? LinesChanged;

        /// <summary>The warehouse changed, or the lines of a saved invoice were loaded, so their stock and numbers have to be looked up.</summary>
        public event EventHandler? StockLookupNeeded;

        /// <summary>An invoice was created or saved, so the stock shown elsewhere is out of date.</summary>
        public event EventHandler? StockChanged;

        public ICommand IncreaseItemCommand { get; }
        public ICommand DecreaseItemCommand { get; }
        public ICommand RemoveItemCommand { get; }
        public ICommand ToggleSaleDetailsCommand { get; }
        public ICommand SubmitSaleCommand { get; }
        public ICommand EditInvoiceCommand { get; }
        public ICommand SaveInvoiceCommand { get; }
        public ICommand ResetInvoiceCommand { get; }
        public ICommand IssueSalePaymentCommand { get; }
        public ICommand SendWhatsAppInvoiceCommand { get; }
        public ICommand SendSmsReminderCommand { get; }

        public InvoiceTabViewModel(ISalesApiClient salesApi, ICrudApiClient crudApi)
        {
            _salesApi = salesApi;
            _crudApi = crudApi;
            IncreaseItemCommand = new RelayCommand(item => ChangeQuantity(item as PosItemViewModel, 1));
            DecreaseItemCommand = new RelayCommand(item => ChangeQuantity(item as PosItemViewModel, -1));
            RemoveItemCommand = new RelayCommand(item => RemoveItem(item as PosItemViewModel));
            ToggleSaleDetailsCommand = new RelayCommand(_ => IsSaleDetailsOpen = !IsSaleDetailsOpen);
            SubmitSaleCommand = new RelayCommand(_ => SubmitSaleAsync().SafeFireAndForget(HandleBackgroundException));
            EditInvoiceCommand = new RelayCommand(_ => BeginEditMode());
            SaveInvoiceCommand = new RelayCommand(_ => SaveEditsAsync().SafeFireAndForget(HandleBackgroundException));
            ResetInvoiceCommand = new RelayCommand(_ => ResetEdits());
            IssueSalePaymentCommand = new RelayCommand(_ => IssueSalePaymentAsync().SafeFireAndForget(HandleBackgroundException));
            SendWhatsAppInvoiceCommand = new RelayCommand(_ =>
                SendBusinessMessageAsync(CommunicationChannel.WhatsApp, CommunicationTemplateKey.SalesInvoice)
                    .SafeFireAndForget(HandleBackgroundException));
            SendSmsReminderCommand = new RelayCommand(_ =>
                SendBusinessMessageAsync(CommunicationChannel.Sms, CommunicationTemplateKey.PaymentReminder)
                    .SafeFireAndForget(HandleBackgroundException));

            Items.CollectionChanged += (_, _) =>
            {
                WatchItems();
                OnLinesChanged();
            };

            LoadTransactionTypesAsync().SafeFireAndForget(HandleBackgroundException);
        }

        public void SelectTransactionTypeByName(string transactionTypeName)
        {
            var selected = TransactionTypes.FirstOrDefault(t =>
                string.Equals(t.Name, transactionTypeName, StringComparison.OrdinalIgnoreCase));

            if (selected != null)
            {
                SelectedTransactionTypeId = selected.Id;
            }
        }

        public void MarkOpenedFromSearch()
        {
            IsLoadedFromSearch = true;
            IsInEditMode = false;
            OnPropertyChanged(nameof(IsEditEnabled));
            OnPropertyChanged(nameof(IsSaveEnabled));
            OnPropertyChanged(nameof(IsResetEnabled));
            OnPropertyChanged(nameof(IsCommunicationEnabled));
            OnPropertyChanged(nameof(CanIssueSalePayment));

            if (_snapshot == null)
            {
                _snapshot = CreateSnapshot();
            }
        }

        public void LoadFromDatabase(SalesInvoiceDetailsDto invoice)
        {
            _paidFollowsTotal = false;
            InvoiceId = invoice.InvoiceId;
            _invoiceNumber = invoice.InvoiceNumber;
            OnPropertyChanged(nameof(Header));
            OnPropertyChanged(nameof(IsCommunicationEnabled));
            OnPropertyChanged(nameof(CanIssueSalePayment));

            CustomerId = invoice.CustomerId;
            WarehouseId = invoice.WarehouseId;
            InvoiceDate = invoice.InvoiceDate;
            PaidAmount = invoice.PaidAmount;
            ApplyInvoiceCurrency(invoice.CounterCurrencyCode, invoice.CounterRateToBase);

            Items.Clear();
            foreach (var line in invoice.Items)
            {
                Items.Add(new PosItemViewModel
                {
                    PartId = line.PartId,
                    PartNumber = $"Part #{line.PartId}",
                    Description = line.Description,
                    Quantity = line.Quantity,
                    UnitPrice = line.UnitPrice,
                    BaseAmount = line.Quantity * line.UnitPrice * SelectedCounterRate
                });
            }

            ReplaceTimeline(invoice.Timeline);
            MarkOpenedFromSearch();
            _snapshot = CreateSnapshot();
            ResetPaymentDraft();
            StockLookupNeeded?.Invoke(this, EventArgs.Empty);
        }

        private void ApplyInvoiceCurrency(string? counterCurrencyCode, decimal counterRateToBase)
        {
            var normalizedCurrency = string.IsNullOrWhiteSpace(counterCurrencyCode)
                ? _defaultCounterCurrencyCode
                : counterCurrencyCode.Trim().ToUpperInvariant();

            _isSynchronizingSelection = true;
            _selectedCurrencyCode = normalizedCurrency;
            OnPropertyChanged(nameof(SelectedCurrencyCode));
            OnPropertyChanged(nameof(TotalCounterLabel));
            OnPropertyChanged(nameof(PaidCounterLabel));
            OnPropertyChanged(nameof(RemainingCounterLabel));
            SelectedCounterRate = counterRateToBase > 0m ? counterRateToBase : _defaultCounterRate;
            _isSynchronizingSelection = false;

            RecalculateBaseAmounts();
            RaiseTotalsChanged();
        }

        private void ResetPaymentDraft()
        {
            PaymentDate = DateTime.Today;
            PaymentMethod = "Cash";
            PaymentNotes = string.Empty;
            PaymentAmount = Math.Max(0m, decimal.Round(RemainingAmountCounter, 4, MidpointRounding.AwayFromZero));
            OnPropertyChanged(nameof(CanIssueSalePayment));
        }

        private async Task SendBusinessMessageAsync(CommunicationChannel channel, CommunicationTemplateKey templateKey)
        {
            if (!IsCommunicationEnabled || InvoiceId is not > 0)
            {
                AppNotificationCenter.Instance.Publish("Cannot send before loading a saved invoice.", false);
                return;
            }

            try
            {
                var request = new SendBusinessMessageRequest
                {
                    Channel = channel,
                    TemplateKey = templateKey,
                    RecipientKind = CommunicationRecipientKind.Customer,
                    SalesInvoiceId = InvoiceId.Value
                };

                var response = await _crudApi.PostAsync<SendBusinessMessageResponse>("api/communications/send", request);
                var status = string.Equals(response.Status, "Sent", StringComparison.OrdinalIgnoreCase)
                    ? "sent"
                    : "prepared";

                AppNotificationCenter.Instance.Publish(
                    $"Invoice message {status} for {response.RecipientName} via {response.Channel}.",
                    true);
            }
            catch (ApiClientException ex)
            {
                CustomMessageBox.Show($"Error: {ex.Message}", "Communication Error", "Error");
                AppNotificationCenter.Instance.Publish($"Communication API error ({ex.Code}): {ex.Message}", false);
            }
            catch (Exception)
            {
                CustomMessageBox.Show("Unexpected error while sending message.", "Communication Error", "Error");
                AppNotificationCenter.Instance.Publish("Unexpected error while sending message.", false);
            }
        }

        private async Task IssueSalePaymentAsync()
        {
            if (InvoiceId is not > 0)
            {
                AppNotificationCenter.Instance.Publish("Load a saved invoice before issuing payment.", false);
                return;
            }

            if (IsInEditMode)
            {
                AppNotificationCenter.Instance.Publish("Save or reset invoice edits before issuing payment.", false);
                return;
            }

            var remainingAmount = decimal.Round(RemainingAmountCounter, 4, MidpointRounding.AwayFromZero);
            var paymentAmount = decimal.Round(PaymentAmount, 4, MidpointRounding.AwayFromZero);
            if (paymentAmount <= 0m)
            {
                AppNotificationCenter.Instance.Publish("Payment amount must be greater than zero.", false);
                return;
            }

            if (paymentAmount > remainingAmount)
            {
                AppNotificationCenter.Instance.Publish($"Payment cannot exceed remaining balance ({remainingAmount:N2}).", false);
                return;
            }

            try
            {
                var response = await _salesApi.IssuePaymentAsync(InvoiceId.Value, new IssueSalePaymentRequest
                {
                    PaymentDate = PaymentDate ?? DateTime.Today,
                    Amount = paymentAmount,
                    PaymentMethod = PaymentMethod,
                    Notes = PaymentNotes
                });

                var refreshedInvoice = await _salesApi.GetInvoiceByIdAsync(InvoiceId.Value);
                if (refreshedInvoice != null)
                {
                    LoadFromDatabase(refreshedInvoice);
                }
                else
                {
                    PaidAmount = response.PaidAmount;
                    ResetPaymentDraft();
                }

                AppNotificationCenter.Instance.Publish(
                    $"Sale payment posted for {response.InvoiceNumber}: {response.PaymentAmount:N2}. Remaining {response.RemainingAmount:N2}.",
                    true);
            }
            catch (ApiClientException ex)
            {
                CustomMessageBox.Show($"Error: {ex.Message}", "Sale Payment Error", "Error");
                AppNotificationCenter.Instance.Publish($"Sale payment API error ({ex.Code}): {ex.Message}", false);
            }
            catch (Exception)
            {
                CustomMessageBox.Show("Unexpected error while issuing sale payment.", "Sale Payment Error", "Error");
                AppNotificationCenter.Instance.Publish("Unexpected error while issuing sale payment.", false);
            }
        }

        // ── Lines ─────────────────────────────────────────────────────────────

        /// <summary>Adds one of a part found with the part search, or one more when it is already in the sale.</summary>
        public bool AddPart(PartSearchItemDto part)
        {
            if (!IsInvoiceContentEnabled)
            {
                AppNotificationCenter.Instance.Publish("Press Edit before adding parts to a saved invoice.", false);
                return false;
            }

            var available = part.AvailableQuantity + SavedQuantity(part.Id);
            var existing = Items.FirstOrDefault(item => item.PartId == part.Id);
            if (existing != null)
            {
                existing.Available = available;
                if (!existing.CanIncrease)
                {
                    AppNotificationCenter.Instance.Publish($"{part.ShortName}: everything in stock is already in this sale.", false);
                    return false;
                }

                existing.Quantity++;
                return true;
            }

            Items.Add(new PosItemViewModel
            {
                PartId = part.Id,
                PartNumber = NumberOf(part),
                CarName = part.CarName,
                Description = part.ShortName,
                Quantity = 1,
                UnitPrice = part.SalePrice,
                Available = available
            });
            return true;
        }

        /// <summary>How many of a part this sale takes out of stock on top of what its saved version already took.</summary>
        public int QuantityTaken(int partId)
            => Math.Max(0, Items.Where(item => item.PartId == partId).Sum(item => item.Quantity) - SavedQuantity(partId));

        /// <summary>Shows the manufacturer number on lines read from a saved invoice.</summary>
        public void SetPartNumber(PartSearchItemDto part)
        {
            foreach (var item in Items.Where(item => item.PartId == part.Id))
            {
                item.PartNumber = NumberOf(part);
            }
        }

        private static string NumberOf(PartSearchItemDto part)
            => string.IsNullOrWhiteSpace(part.OEMNumber) ? part.InternalCode : part.OEMNumber;

        /// <summary>Updates how many may be sold after the stock of another warehouse was read.</summary>
        public void SetAvailable(int partId, int? availableQuantity)
        {
            foreach (var item in Items.Where(item => item.PartId == partId))
            {
                item.Available = availableQuantity + SavedQuantity(partId);
            }
        }

        private int SavedQuantity(int partId)
            => _snapshot?.Items.Where(line => line.PartId == partId).Sum(line => line.Quantity) ?? 0;

        private void ChangeQuantity(PosItemViewModel? item, int step)
        {
            if (item == null || !IsInvoiceContentEnabled) return;
            if (item.Quantity + step < 1)
            {
                RemoveItem(item);
                return;
            }

            if (step > 0 && !item.CanIncrease) return;
            item.Quantity += step;
        }

        private void RemoveItem(PosItemViewModel? item)
        {
            if (item == null || !IsInvoiceContentEnabled) return;
            Items.Remove(item);
        }

        private void WatchItems()
        {
            foreach (var item in _watchedItems) item.PropertyChanged -= OnItemChanged;
            _watchedItems.Clear();
            _watchedItems.AddRange(Items);
            foreach (var item in _watchedItems) item.PropertyChanged += OnItemChanged;
        }

        private void OnItemChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName is nameof(PosItemViewModel.Quantity) or nameof(PosItemViewModel.UnitPrice))
            {
                OnLinesChanged();
            }
        }

        private void OnLinesChanged()
        {
            RecalculateBaseAmounts();
            FollowTotal();
            RaiseTotalsChanged();
            LinesChanged?.Invoke(this, EventArgs.Empty);
        }

        private void FollowTotal()
        {
            if (!_paidFollowsTotal || IsLoadedFromSearch) return;
            PaidAmount = IsLaterSale ? 0m : TotalAmount;
        }

        private bool ValidateLines()
        {
            var problem = Items.Select(item => item switch
            {
                { Quantity: < 1 } => $"Quantity of {item.Description} must be at least 1.",
                { UnitPrice: <= 0m } => $"Set a price for {item.Description}.",
                { IsTooMany: true } => $"{item.Description}: only {item.Available} in stock.",
                _ => null
            }).FirstOrDefault(text => text != null);

            if (problem == null) return true;
            CustomMessageBox.Show(problem, "Validation", "Warning");
            AppNotificationCenter.Instance.Publish($"✗ {problem}", false);
            return false;
        }

        private void BeginEditMode()
        {
            if (!IsLoadedFromSearch)
            {
                return;
            }

            _snapshot ??= CreateSnapshot();
            IsInEditMode = true;
            AppNotificationCenter.Instance.Publish($"✎ {Header} is now editable.", true);
            StockLookupNeeded?.Invoke(this, EventArgs.Empty);
        }

        private async Task SaveEditsAsync()
        {
            if (!IsLoadedFromSearch)
            {
                return;
            }

            if (!IsInEditMode)
            {
                return;
            }

            if (InvoiceId == null || InvoiceId <= 0)
            {
                AppNotificationCenter.Instance.Publish("✗ Cannot save invoice: missing invoice id.", false);
                return;
            }

            if (WarehouseId == null || WarehouseId <= 0)
            {
                CustomMessageBox.Show("Please select a warehouse.", "Validation", "Warning");
                AppNotificationCenter.Instance.Publish("✗ Please select a warehouse.", false);
                return;
            }

            if (Items.Count == 0)
            {
                CustomMessageBox.Show("Add at least one line before saving.", "Validation", "Warning");
                AppNotificationCenter.Instance.Publish("✗ Add at least one line before saving.", false);
                return;
            }

            if (!ValidateLines())
            {
                return;
            }

            try
            {
                var request = new UpdateSaleRequest
                {
                    InvoiceDate = InvoiceDate,
                    CustomerId = CustomerId,
                    WarehouseId = WarehouseId.Value,
                    PaidAmount = PaidAmount,
                    Items = Items.Select(i => new SaleItemDto
                    {
                        PartId = i.PartId,
                        Quantity = i.Quantity,
                        UnitPrice = i.UnitPrice,
                        DiscountAmount = 0,
                        TaxRate = 0
                    }).ToList()
                };

                await _salesApi.UpdateSaleAsync(InvoiceId.Value, request);
                var refreshedInvoice = await _salesApi.GetInvoiceByIdAsync(InvoiceId.Value);
                if (refreshedInvoice != null)
                {
                    LoadFromDatabase(refreshedInvoice);
                }
                else
                {
                    _snapshot = CreateSnapshot();
                    IsInEditMode = false;
                }
            }
            catch (ApiClientException ex)
            {
                CustomMessageBox.Show($"Error: {ex.Message}", "Error", "Error");
                AppNotificationCenter.Instance.Publish($"✗ API error ({ex.Code}): {ex.Message}", false);
                return;
            }
            catch (Exception)
            {
                CustomMessageBox.Show("Unexpected error while saving invoice.", "Error", "Error");
                AppNotificationCenter.Instance.Publish("✗ Unexpected error while saving invoice.", false);
                return;
            }

            AppNotificationCenter.Instance.Publish($"✓ Changes saved to database for {Header}.", true);
            StockChanged?.Invoke(this, EventArgs.Empty);
        }

        private async Task LoadTransactionTypesAsync()
        {
            try
            {
                await LoadConstantsAsync();

                var transactionTypeRows = await _crudApi.GetAllAsync<TransactionTypeDto>("api/transactiontypes");
                TransactionTypes.Clear();
                foreach (var row in transactionTypeRows.Where(t => t.IsActive))
                {
                    TransactionTypes.Add(row);
                }

                _currencyRatesByCode.Clear();
                try
                {
                    var currencyRates = await _crudApi.GetAllAsync<CurrencyRateDto>("api/currencies");
                    foreach (var rate in currencyRates)
                    {
                        var code = (rate.Code ?? string.Empty).Trim().ToUpperInvariant();
                        if (string.IsNullOrWhiteSpace(code))
                        {
                            continue;
                        }

                        var baseRate = ResolveBaseRate(rate);
                        if (baseRate <= 0)
                        {
                            continue;
                        }

                        _currencyRatesByCode[code] = baseRate;
                    }
                }
                catch
                {
                    // Keep transaction type fallback if currency endpoint is unavailable.
                }

                CurrencyCodes.Clear();
                var allCurrencyCodes = _currencyRatesByCode.Keys
                    .Concat(TransactionTypes.Select(t => (t.CurrencyCode ?? string.Empty).Trim().ToUpperInvariant()))
                    .Where(code => !string.IsNullOrWhiteSpace(code))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .OrderBy(code => code, StringComparer.OrdinalIgnoreCase)
                    .ToList();

                foreach (var code in allCurrencyCodes)
                {
                    CurrencyCodes.Add(code);
                }

                if (SelectedTransactionTypeId == null && TransactionTypes.Count > 0)
                {
                    var salesType = TransactionTypes.FirstOrDefault(t =>
                        string.Equals(t.Name, _defaultSalesTransactionTypeName, StringComparison.OrdinalIgnoreCase));
                    SelectedTransactionTypeId = salesType?.Id ?? TransactionTypes[0].Id;
                }
                else if (!CurrencyCodes.Contains(SelectedCurrencyCode, StringComparer.OrdinalIgnoreCase) && CurrencyCodes.Count > 0)
                {
                    SelectedCurrencyCode = CurrencyCodes[0];
                }
            }
            catch
            {
                // Non-blocking for invoice operations.
            }
        }

        private async Task LoadConstantsAsync()
        {
            try
            {
                var constants = await _crudApi.GetAllAsync<AppConstantDto>("api/appconstants");
                var byKey = constants.ToDictionary(k => k.Key, v => v.Value, StringComparer.OrdinalIgnoreCase);

                var baseCurrencyCode = ResolveCurrencyCode(byKey, "BaseCurrencyCode")
                    ?? ResolveCurrencyCode(byKey, "DefaultCurrencyCode");
                if (!string.IsNullOrWhiteSpace(baseCurrencyCode))
                {
                    _defaultCurrencyCode = baseCurrencyCode;
                }

                var counterCurrencyCode = ResolveCurrencyCode(byKey, "CounterCurrencyCode")
                    ?? _defaultCurrencyCode;
                if (!string.IsNullOrWhiteSpace(counterCurrencyCode))
                {
                    _defaultCounterCurrencyCode = counterCurrencyCode;
                }

                if (byKey.TryGetValue("DefaultCounterRate", out var defaultCounterRate)
                    && decimal.TryParse(defaultCounterRate, out var parsedRate)
                    && parsedRate > 0)
                {
                    _defaultCounterRate = parsedRate;
                }

                if (byKey.TryGetValue("DefaultSalesTransactionTypeName", out var transactionTypeName)
                    && !string.IsNullOrWhiteSpace(transactionTypeName))
                {
                    _defaultSalesTransactionTypeName = transactionTypeName.Trim();
                }
            }
            catch
            {
                // Non-blocking fallback to local defaults.
            }
        }

        private static string? ResolveCurrencyCode(IReadOnlyDictionary<string, string> constants, string key)
        {
            if (!constants.TryGetValue(key, out var value)
                || string.IsNullOrWhiteSpace(value)
                || value.Trim().Length != 3)
            {
                return null;
            }

            return value.Trim().ToUpperInvariant();
        }

        private static decimal ResolveBaseRate(CurrencyRateDto rate)
        {
            var code = (rate.Code ?? string.Empty).Trim().ToUpperInvariant();
            var baseCode = (rate.BaseCode ?? string.Empty).Trim().ToUpperInvariant();
            if (string.IsNullOrWhiteSpace(code) || rate.RateToUsd <= 0)
            {
                return 0m;
            }

            // API snapshot stores units of <Code> for one unit of <BaseCode>.
            // Invoice calculations need the base-rate multiplier that converts
            // amounts in <Code> back to base currency.
            if (string.Equals(code, baseCode, StringComparison.OrdinalIgnoreCase))
            {
                return 1m;
            }

            return 1m / rate.RateToUsd;
        }

        private void ApplySelectedTransactionType()
        {
            var selected = TransactionTypes.FirstOrDefault(t => t.Id == SelectedTransactionTypeId);
            _isSynchronizingSelection = true;
            if (selected == null)
            {
                _selectedCurrencyCode = _defaultCounterCurrencyCode;
                OnPropertyChanged(nameof(SelectedCurrencyCode));
                OnPropertyChanged(nameof(TotalCounterLabel));
                OnPropertyChanged(nameof(PaidCounterLabel));
                OnPropertyChanged(nameof(RemainingCounterLabel));
                SelectedCounterRate = _defaultCounterRate;
                RecalculateBaseAmounts();
                RaiseTotalsChanged();
                _isSynchronizingSelection = false;
                return;
            }

            _selectedCurrencyCode = selected.CurrencyCode;
            OnPropertyChanged(nameof(SelectedCurrencyCode));
            OnPropertyChanged(nameof(TotalCounterLabel));
            OnPropertyChanged(nameof(PaidCounterLabel));
            OnPropertyChanged(nameof(RemainingCounterLabel));
            SelectedCounterRate = selected.CounterRate;
            RecalculateBaseAmounts();
            RaiseTotalsChanged();
            _isSynchronizingSelection = false;
        }

        private void ApplySelectedCurrencyCode()
        {
            var selected = TransactionTypes.FirstOrDefault(t =>
                string.Equals(t.CurrencyCode, SelectedCurrencyCode, StringComparison.OrdinalIgnoreCase));

            if (selected != null)
            {
                if (SelectedTransactionTypeId != selected.Id)
                {
                    SelectedTransactionTypeId = selected.Id;
                    return;
                }

                SelectedCounterRate = selected.CounterRate;
                RecalculateBaseAmounts();
                RaiseTotalsChanged();
                return;
            }

            if (!string.IsNullOrWhiteSpace(SelectedCurrencyCode)
                && _currencyRatesByCode.TryGetValue(SelectedCurrencyCode, out var rateToUsd)
                && rateToUsd > 0)
            {
                SelectedCounterRate = rateToUsd;
                RecalculateBaseAmounts();
                RaiseTotalsChanged();
                return;
            }

            SelectedCounterRate = _defaultCounterRate;
            RecalculateBaseAmounts();
            RaiseTotalsChanged();
        }

        private void ResetEdits()
        {
            if (!IsLoadedFromSearch || _snapshot == null || !IsInEditMode)
            {
                return;
            }

            CustomerId = _snapshot.CustomerId;
            WarehouseId = _snapshot.WarehouseId;
            PaidAmount = _snapshot.PaidAmount;
            InvoiceDate = _snapshot.InvoiceDate;

            Items.Clear();
            foreach (var line in _snapshot.Items)
            {
                Items.Add(new PosItemViewModel
                {
                    PartId = line.PartId,
                    PartNumber = $"Part #{line.PartId}",
                    Description = line.Description,
                    Quantity = line.Quantity,
                    UnitPrice = line.UnitPrice,
                    BaseAmount = line.Quantity * line.UnitPrice * SelectedCounterRate
                });
            }

            IsInEditMode = false;
            ResetPaymentDraft();
            AppNotificationCenter.Instance.Publish($"↺ {Header} restored to last saved values.", true);
            StockLookupNeeded?.Invoke(this, EventArgs.Empty);
        }

        private InvoiceSnapshot CreateSnapshot() => new()
        {
            CustomerId = CustomerId,
            WarehouseId = WarehouseId,
            PaidAmount = PaidAmount,
            InvoiceDate = InvoiceDate,
            Items = Items.Select(i => new InvoiceSnapshotLine
            {
                PartId = i.PartId,
                Description = i.Description,
                Quantity = i.Quantity,
                UnitPrice = i.UnitPrice
            }).ToList()
        };

        // ── Submit ────────────────────────────────────────────────────────────

        private async Task SubmitSaleAsync()
        {
            if (_isSubmitting)
            {
                return;
            }

            if (Items.Count == 0)
            {
                CustomMessageBox.Show("Add at least one line before submitting.", "Validation", "Warning");
                AppNotificationCenter.Instance.Publish("✗ Add at least one line before submitting.", false);
                return;
            }
            if (WarehouseId == null)
            {
                CustomMessageBox.Show("Please select a warehouse.", "Validation", "Warning");
                AppNotificationCenter.Instance.Publish("✗ Please select a warehouse.", false);
                IsSaleDetailsOpen = true;
                return;
            }
            if (!ValidateLines())
            {
                return;
            }
            if (PaidAmount < 0m || PaidAmount > TotalAmount)
            {
                CustomMessageBox.Show("The paid amount must be between zero and the total.", "Validation", "Warning");
                AppNotificationCenter.Instance.Publish("✗ The paid amount must be between zero and the total.", false);
                return;
            }
            if (PaidAmount < TotalAmount && CustomerId is not > 0)
            {
                // Without a customer the open amount belongs to nobody: it is booked as cash and can never be collected.
                const string message = "Choose the customer first. This sale is not fully paid, so it has to go on a customer's account.";
                CustomMessageBox.Show(message, "Validation", "Warning");
                AppNotificationCenter.Instance.Publish($"✗ {message}", false);
                return;
            }

            try
            {
                _isSubmitting = true;
                var req = new CreateSaleRequest
                {
                    InvoiceDate = InvoiceDate,
                    CustomerId = CustomerId,
                    WarehouseId = WarehouseId.Value,
                    PaymentMethod = SalePayment,
                    PaidAmount = PaidAmount,
                    Notes = string.IsNullOrWhiteSpace(SaleNotes) ? null : SaleNotes.Trim(),
                    Items = Items.Select(i => new SaleItemDto
                    {
                        PartId = i.PartId,
                        Quantity = i.Quantity,
                        UnitPrice = i.UnitPrice,
                        DiscountAmount = 0,
                        TaxRate = 0
                    }).ToList()
                };

                var result = await _salesApi.CreateSaleAsync(req);

                CustomMessageBox.Show(
                    $"Invoice {result.InvoiceNumber} created.\nTotal: {PartFinderText.Amount(result.TotalAmount)}",
                    "Sale Submitted", "Success");
                AppNotificationCenter.Instance.Publish($"✓ Invoice {result.InvoiceNumber} created.", true);

                Items.Clear();
                SaleNotes = string.Empty;
                SalePayment = CashPayment;
                RaiseTotalsChanged();
                StockChanged?.Invoke(this, EventArgs.Empty);
            }
            catch (ApiClientException ex)
            {
                CustomMessageBox.Show($"Error: {ex.Message}", "Error", "Error");
                AppNotificationCenter.Instance.Publish($"✗ API error ({ex.Code}): {ex.Message}", false);
            }
            catch (Exception)
            {
                CustomMessageBox.Show("Unexpected error while submitting sale.", "Error", "Error");
                AppNotificationCenter.Instance.Publish("✗ Unexpected error while submitting sale.", false);
            }
            finally
            {
                _isSubmitting = false;
            }
        }

        private void RaiseTotalsChanged()
        {
            OnPropertyChanged(nameof(TotalAmount));
            OnPropertyChanged(nameof(TotalText));
            OnPropertyChanged(nameof(LinesSummary));
            OnPropertyChanged(nameof(HasLines));
            OnPropertyChanged(nameof(CurrencyMark));
            OnPropertyChanged(nameof(BaseAmountTotal));
            OnPropertyChanged(nameof(PaidAmountBase));
            OnPropertyChanged(nameof(RemainingAmountCounter));
            OnPropertyChanged(nameof(RemainingAmountUsd));
            OnPropertyChanged(nameof(RemainingAmountBase));
            OnPropertyChanged(nameof(CanIssueSalePayment));
        }

        private void ReplaceTimeline(IEnumerable<TransactionTimelineStepDto>? steps)
        {
            PostingTimeline.Clear();
            foreach (var step in steps ?? Enumerable.Empty<TransactionTimelineStepDto>())
            {
                PostingTimeline.Add(step);
            }

            OnPropertyChanged(nameof(HasPostingTimeline));
        }

        private void RecalculateBaseAmounts()
        {
            foreach (var item in Items)
            {
                item.BaseAmount = item.LineTotal * SelectedCounterRate;
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        private void OnPropertyChanged(string n) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(n));

        private void HandleBackgroundException(Exception ex)
        {
            CustomMessageBox.Show($"Unexpected error: {ex.Message}", "Error", "Error");
            AppNotificationCenter.Instance.Publish($"✗ Unexpected error: {ex.Message}", false);
        }

    }
}
