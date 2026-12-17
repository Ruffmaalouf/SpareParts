using SpareParts.Desktop.Wpf.Helpers;
using SpareParts.Desktop.Wpf.Interfaces;
using SpareParts.Domain.Communications;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using System.Windows.Threading;

namespace SpareParts.Desktop.Wpf.ViewModels
{
    /// <summary>The home screen: today's sales, trend, margin, key figures, action queue and recent WhatsApp chats. Same data and rules as the website's Command Center.</summary>
    public sealed class CommandCenterViewModel : INotifyPropertyChanged
    {
        private const int MessageLimit = 4;
        private static readonly TimeSpan RefreshInterval = TimeSpan.FromSeconds(45);
        private static readonly CultureInfo English = CultureInfo.GetCultureInfo("en-GB");

        private readonly IIgnitionDashboardApiClient _dashboardApi;
        private readonly ICrudApiClient _crudApi;
        private readonly Action<AppScreen> _open;
        private readonly CommandCenterAlertStore _alerts = new();
        private readonly DispatcherTimer _timer;
        private IReadOnlyList<CommandCenterQueueRow> _allRows = [];
        private CommandCenterQueueGroup _filter = CommandCenterQueueGroup.All;
        private DateTime? _updatedAt;
        private bool _isLoading;
        private string _errorText = string.Empty;

        public CommandCenterViewModel(IIgnitionDashboardApiClient dashboardApi, ICrudApiClient crudApi, Action<AppScreen> open)
        {
            _dashboardApi = dashboardApi;
            _crudApi = crudApi;
            _open = open;
            RefreshCommand = new RelayCommand(_ => LoadAsync().SafeFireAndForget(ShowFailure));
            SelectFilterCommand = new RelayCommand(item => SelectFilter((item as CommandCenterQueueFilter)?.Group ?? CommandCenterQueueGroup.All));
            NewSaleCommand = Go(AppScreen.Pos);
            NewQuoteCommand = Go(AppScreen.Quotes);
            FindPartsCommand = Go(AppScreen.PartSelection);
            ReceiveCommand = Go(AppScreen.Clients);
            OpenWhatsAppCommand = Go(AppScreen.WhatsAppInbox);
            ShowSummary(new IgnitionDashboardSummaryDto());

            _timer = new DispatcherTimer { Interval = RefreshInterval };
            _timer.Tick += (_, _) => LoadAsync(isQuiet: true).SafeFireAndForget(ShowFailure);
            _timer.Start();
        }

        public ICommand RefreshCommand { get; }
        public ICommand SelectFilterCommand { get; }
        public ICommand NewSaleCommand { get; }
        public ICommand NewQuoteCommand { get; }
        public ICommand FindPartsCommand { get; }
        public ICommand ReceiveCommand { get; }
        public ICommand OpenWhatsAppCommand { get; }

        public bool IsLoading
        {
            get => _isLoading;
            private set
            {
                _isLoading = value;
                Raise(nameof(IsLoading));
            }
        }

        public string ErrorText
        {
            get => _errorText;
            private set
            {
                _errorText = value;
                Raise(nameof(ErrorText));
                Raise(nameof(HasError));
            }
        }

        public bool HasError => ErrorText.Length > 0;

        public string UpdatedText => $"UPDATED {_updatedAt?.ToString("HH:mm", CultureInfo.InvariantCulture) ?? "--:--"}";

        // ── Sales today ──
        public string CurrencyCode { get; private set; } = "USD";
        public string SalesSymbol { get; private set; } = string.Empty;
        public string SalesDigits { get; private set; } = string.Empty;

        /// <summary>The big number gets smaller as it gets longer.</summary>
        public double SalesSize => SalesDigits.Length > 9 ? 52 : SalesDigits.Length > 6 ? 78 : 104;

        public double SalesSymbolSize => SalesSize > 100 ? 40 : SalesSize > 60 ? 32 : 22;

        /// <summary>Sales today against the best day of the period, 0 to 1.</summary>
        public double PeakRatio { get; private set; }
        public string PeakPercentText { get; private set; } = "--";
        public string ProfitText { get; private set; } = string.Empty;
        public string PeakText { get; private set; } = "--";
        public string PeakDateText { get; private set; } = string.Empty;

        // ── Trend ──
        public IReadOnlyList<TrendPoint> TrendPoints { get; private set; } = [];
        public string TrendSymbol { get; private set; } = string.Empty;
        public string TrendTotalText { get; private set; } = string.Empty;
        public int TrendDays { get; private set; } = 7;
        public string TrendTotalLabel => $"{TrendDays}-DAY TOTAL";
        public string TrendTag => $"{TrendDays}D";

        // ── Margin ──
        /// <summary>Profit over sales today, or nothing while there are no sales.</summary>
        public double? MarginRatio { get; private set; }
        public string MarginText => MarginRatio.HasValue ? Math.Round(Math.Clamp(MarginRatio.Value, 0, 1) * 100).ToString(CultureInfo.InvariantCulture) : "--";
        public bool HasSalesToday { get; private set; }
        public string SalesText { get; private set; } = string.Empty;

        public IReadOnlyList<CommandCenterFigure> Figures { get; private set; } = [];

        // ── Action queue ──
        public IReadOnlyList<CommandCenterQueueRow> Rows { get; private set; } = [];
        public IReadOnlyList<CommandCenterQueueFilter> Filters { get; private set; } = [];
        public bool HasRows => Rows.Count > 0;
        public string QueueNote => $"{_allRows.Count} OPEN · BY PRIORITY";

        // ── Messages ──
        public IReadOnlyList<WhatsAppConversationItemViewModel> Messages { get; private set; } = [];
        public bool HasMessages => Messages.Count > 0;
        public int UnreadMessages { get; private set; }
        public string MessagesNote => UnreadMessages > 0 ? $"WHATSAPP · {UnreadMessages} NEW" : $"WHATSAPP · {Messages.Count} RECENT";

        public event PropertyChangedEventHandler? PropertyChanged;

        public async Task LoadAsync(bool isQuiet = false)
        {
            if (IsLoading)
            {
                return;
            }

            IsLoading = true;
            try
            {
                var messages = LoadMessagesAsync();
                var summary = await _dashboardApi.GetSummaryAsync();
                _updatedAt = DateTime.Now;
                ErrorText = string.Empty;
                ShowSummary(summary);
                await messages;
            }
            catch (Exception ex) when (isQuiet && _updatedAt != null)
            {
                // The numbers on screen stay as they are; the "updated" time shows how old they are.
                Trace.WriteLine($"[CommandCenter] Refresh failed: {ex.Message}");
            }
            catch (Exception ex)
            {
                ShowFailure(ex);
            }
            finally
            {
                IsLoading = false;
            }
        }

        private async Task LoadMessagesAsync()
        {
            IReadOnlyList<CommunicationConversationDto> rows;
            try
            {
                rows = (await _crudApi.GetAllAsync<CommunicationConversationDto>($"api/communications/conversations?take={MessageLimit}")).Take(MessageLimit).ToList();
            }
            catch (Exception ex)
            {
                // A role or plan without messaging only leaves this panel empty.
                Trace.WriteLine($"[CommandCenter] Messages not loaded: {ex.Message}");
                rows = [];
            }

            Messages = rows.Select(row => new WhatsAppConversationItemViewModel(row, DateTime.Now)).ToList();
            UnreadMessages = rows.Sum(row => row.UnreadCount);
            Raise(nameof(Messages));
            Raise(nameof(HasMessages));
            Raise(nameof(UnreadMessages));
            Raise(nameof(MessagesNote));
        }

        private void ShowFailure(Exception ex)
            => ErrorText = ex is ApiClientException api ? api.Message : $"The figures could not be loaded: {ex.Message}";

        private void ShowSummary(IgnitionDashboardSummaryDto summary)
        {
            CurrencyCode = string.IsNullOrWhiteSpace(summary.CurrencyCode) ? "USD" : summary.CurrencyCode.Trim().ToUpperInvariant();
            ShowSales(summary);
            ShowTrend(summary.SalesTrend);
            ShowFigures(summary);
            BuildRows(summary);

            // Every figure above comes from one answer, so they all change together.
            Raise(string.Empty);
        }

        private void ShowSales(IgnitionDashboardSummaryDto summary)
        {
            var salesToday = summary.Kpis.SalesToday.Value;
            var profitToday = summary.Kpis.ProfitToday.Value;
            var trend = summary.SalesTrend;
            var sales = Money(salesToday);

            SalesSymbol = sales.Symbol;
            SalesDigits = sales.Digits;
            SalesText = sales.Short;
            ProfitText = Money(profitToday).Short;
            HasSalesToday = salesToday > 0;
            MarginRatio = HasSalesToday ? (double)(profitToday / salesToday) : null;

            var peak = trend.PeakAmount;
            PeakRatio = peak > 0 ? Math.Clamp((double)(salesToday / peak.Value), 0, 1) : 0;
            PeakPercentText = peak.HasValue ? $"{Math.Round(PeakRatio * 100)}%" : "--";
            PeakText = peak.HasValue ? Money(peak.Value).Short : "--";
            PeakDateText = peak > 0 && trend.PeakDate.HasValue ? trend.PeakDate.Value.ToString("dd MMM", English).ToUpperInvariant() : string.Empty;
        }

        private void ShowTrend(IgnitionSalesTrendDto trend)
        {
            var mark = Money(0).Symbol;
            TrendSymbol = mark.Length == 1 ? mark : string.Empty;
            TrendPoints = trend.Series.Select(point => new TrendPoint(point.Date, (double)point.Amount)).ToList();
            TrendDays = trend.RangeDays > 0 ? trend.RangeDays : trend.Series.Count > 0 ? trend.Series.Count : 7;
            TrendTotalText = Money(trend.Series.Sum(point => point.Amount), 0).Short;
        }

        private void ShowFigures(IgnitionDashboardSummaryDto summary)
        {
            var kpis = summary.Kpis;
            var deadStock = new IgnitionKpiValueDto { Value = summary.DeadStockPanel.TotalUnits };
            Figures =
            [
                Figure("Cash balance", "cash", kpis.CashBalance, isMoney: true, AppScreen.Accounting),
                Figure("Receivables", "doc", kpis.Receivables, isMoney: true, AppScreen.Accounting, CommandCenterTone.Red, $"{summary.UnpaidTransactionsPanel.Count:N0} unpaid"),
                Figure("Stock value", "layers", kpis.StockValue, isMoney: true, AppScreen.StockManagement),
                Figure("Low stock", "box", kpis.LowStockCount, isMoney: false, AppScreen.Reorder, CommandCenterTone.Gold, "below minimum"),
                Figure("Dead stock", "hourglass", deadStock, isMoney: false, AppScreen.DeadStockResurrection, CommandCenterTone.Plain, $"units · {Money(summary.DeadStockPanel.TotalValue).Short}")
            ];
        }

        private CommandCenterFigure Figure(
            string label, string icon, IgnitionKpiValueDto kpi, bool isMoney, AppScreen screen, CommandCenterTone tone = CommandCenterTone.Plain, string note = "")
        {
            var money = Money(kpi.Value);
            return new CommandCenterFigure
            {
                Label = label,
                Icon = icon,
                Symbol = isMoney ? money.Symbol : string.Empty,
                Value = isMoney ? money.Digits : kpi.Value.ToString("N0", CultureInfo.InvariantCulture),
                Note = note,
                Tone = tone,
                Delta = kpi.DeltaPercent.HasValue ? $"{Math.Abs(kpi.DeltaPercent.Value).ToString("F1", CultureInfo.InvariantCulture)}%" : string.Empty,
                IsDown = kpi.Direction == "down",
                Open = Go(screen)
            };
        }

        private void BuildRows(IgnitionDashboardSummaryDto summary)
        {
            var alerts = summary.ActionQueue.Where(item => !_alerts.IsPutAside(item.Id)).Select(item => AlertRow(item, summary));
            var unpaid = summary.UnpaidTransactionsPanel.TopItems.Select(UnpaidRow);
            var lowStock = summary.LowStockPanel.TopItems.Select(LowStockRow);
            _allRows = [.. alerts, .. unpaid, .. lowStock];
            ShowRows();
        }

        private CommandCenterQueueRow AlertRow(IgnitionActionQueueItemDto item, IgnitionDashboardSummaryDto summary)
        {
            var (icon, tag) = item.Type switch
            {
                "receivables" => ("doc", "Receivables"),
                "inventory" => ("box", "Inventory"),
                "messages" => ("chat", "Messages"),
                "sales" => ("receipt", "Sales"),
                "profit" => ("trend", "Profit"),
                "pricing" => ("tag", "Pricing"),
                _ => ("warn", string.IsNullOrWhiteSpace(item.Type) ? "Alert" : item.Type)
            };
            return new CommandCenterQueueRow
            {
                Group = CommandCenterQueueGroup.Alerts,
                Tone = item.Severity switch { "danger" => CommandCenterTone.Red, "warning" => CommandCenterTone.Gold, _ => CommandCenterTone.Plain },
                Icon = icon,
                Tag = tag,
                Title = item.Title,
                Detail = item.Detail,
                First = item.Amount.HasValue ? new CommandCenterMetric("At stake", Money(item.Amount.Value).Short) : null,
                ActionText = "Open",
                Action = Go(ScreenOf(item.DeepLink)),
                Dismiss = new RelayCommand(_ =>
                {
                    _alerts.PutAside(item.Id);
                    BuildRows(summary);
                })
            };
        }

        private CommandCenterQueueRow UnpaidRow(IgnitionUnpaidTransactionItemDto item)
        {
            var isLate = item.DaysOverdue > 0;
            return new CommandCenterQueueRow
            {
                Group = CommandCenterQueueGroup.Unpaid,
                Tone = CommandCenterTone.Red,
                Icon = "doc",
                Tag = "Unpaid",
                Title = $"{item.TransactionNumber} · {(string.IsNullOrWhiteSpace(item.Counterparty) ? "Unknown party" : item.Counterparty)}",
                Detail = "Unpaid transaction",
                First = new CommandCenterMetric("Days overdue", item.DaysOverdue.ToString(CultureInfo.InvariantCulture), "DAYS", isLate ? CommandCenterTone.Red : CommandCenterTone.Plain),
                Second = new CommandCenterMetric("Remaining", Money(item.RemainingAmount).Short),
                ActionText = "Receive payment",
                Action = ReceiveCommand
            };
        }

        private CommandCenterQueueRow LowStockRow(IgnitionLowStockItemDto item)
        {
            var isOut = item.OnHand <= 0;
            return new CommandCenterQueueRow
            {
                Group = CommandCenterQueueGroup.LowStock,
                Tone = CommandCenterTone.Gold,
                Icon = "box",
                Tag = "Low stock",
                Title = item.Name,
                Detail = "Below minimum stock",
                Code = $"PART #{item.PartId}",
                First = new CommandCenterMetric("On hand", item.OnHand.ToString("N0", CultureInfo.InvariantCulture), string.Empty, isOut ? CommandCenterTone.Red : CommandCenterTone.Gold),
                Second = new CommandCenterMetric("Minimum", item.MinStock.ToString("N0", CultureInfo.InvariantCulture)),
                ActionText = isOut ? "Reorder" : "Review",
                Action = Go(AppScreen.Reorder)
            };
        }

        private void SelectFilter(CommandCenterQueueGroup group)
        {
            _filter = group;
            ShowRows();
        }

        private void ShowRows()
        {
            if (_allRows.All(row => row.Group != _filter))
            {
                _filter = CommandCenterQueueGroup.All;
            }

            Rows = _allRows.Where(row => _filter == CommandCenterQueueGroup.All || row.Group == _filter).ToList();
            for (var index = 0; index < Rows.Count; index++)
            {
                Rows[index].Number = index + 1;
            }

            var filters = new List<CommandCenterQueueFilter> { Filter(CommandCenterQueueGroup.All, "All", _allRows.Count) };
            foreach (var (group, name) in new[] { (CommandCenterQueueGroup.Alerts, "Alerts"), (CommandCenterQueueGroup.Unpaid, "Unpaid"), (CommandCenterQueueGroup.LowStock, "Low stock") })
            {
                var count = _allRows.Count(row => row.Group == group);
                if (count > 0)
                {
                    filters.Add(Filter(group, name, count));
                }
            }

            Filters = filters;
            Raise(nameof(Rows));
            Raise(nameof(HasRows));
            Raise(nameof(Filters));
            Raise(nameof(QueueNote));
        }

        private CommandCenterQueueFilter Filter(CommandCenterQueueGroup group, string name, int count) => new(group, $"{name} {count}", group == _filter);

        private static AppScreen ScreenOf(string deepLink) => deepLink.Split('?')[0].TrimStart('/') switch
        {
            "stock" => AppScreen.StockManagement,
            "whatsapp" => AppScreen.WhatsAppInbox,
            "reorder" => AppScreen.Reorder,
            "invoices" => AppScreen.Pos,
            "customer-aging" => AppScreen.CustomerAging,
            "client-workspace" => AppScreen.Clients,
            _ => AppScreen.Accounting
        };

        private CommandCenterMoney Money(decimal amount, int? digits = null) => new(amount, CurrencyCode, digits);

        private ICommand Go(AppScreen screen) => new RelayCommand(_ => _open(screen));

        private void Raise(string name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
