using SpareParts.Desktop.Wpf.Helpers;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using System.Windows.Threading;

namespace SpareParts.Desktop.Wpf.ViewModels
{
    /// <summary>The frame around every screen: side bar, "All screens" menu, page name, date and the link to the server.</summary>
    public sealed class ShellViewModel : INotifyPropertyChanged
    {
        private static readonly TimeSpan LinkCheckInterval = TimeSpan.FromSeconds(45);

        // Screens that are reached from inside another one and so have no entry of their own in the menu.
        private static readonly IReadOnlyDictionary<AppScreen, string> InnerScreenNames = new Dictionary<AppScreen, string>
        {
            [AppScreen.CarSelection] = "Choose a car",
            [AppScreen.PartSelection] = "Choose a part",
            [AppScreen.PurchaseHistory] = "Purchase history",
            [AppScreen.ArExperience] = "AR Search"
        };

        private readonly InvoiceTabsViewModel _owner;
        private readonly IAuthApiClient _authApi;
        private readonly IReadOnlyList<ShellScreenGroup> _allGroups;
        private readonly ShellScreen _whatsApp;
        private readonly DispatcherTimer _linkTimer;
        private IReadOnlyList<ShellScreenGroup> _groups;
        private string _searchText = string.Empty;
        private bool _isMenuOpen;
        private bool _isOnline = true;

        public ShellViewModel(InvoiceTabsViewModel owner, IAuthApiClient authApi)
        {
            _owner = owner;
            _authApi = authApi;
            _whatsApp = new ShellScreen("WhatsApp", "chat", owner.GoToWhatsAppCommand, AppScreen.WhatsAppInbox);
            Rail =
            [
                new("Command", "gauge", owner.GoToHomeCommand, AppScreen.CommandCenter),
                new("POS", "receipt", owner.GoToPosCommand, AppScreen.Pos),
                new("Parts", "disc", owner.GoToStockManagementCommand, AppScreen.StockManagement),
                new("Cars", "car", owner.GoToUsedCarPurchasesCommand, AppScreen.Purchases),
                new("Clients", "user", owner.GoToClientsCommand, AppScreen.Clients),
                new("Finance", "bars", owner.GoToAccountingCommand, AppScreen.Accounting),
                _whatsApp
            ];
            Settings = new ShellScreen("Settings", "sliders", owner.OpenManagementCommand);
            _allGroups = BuildGroups(owner);
            _groups = _allGroups;

            OpenScreenCommand = new RelayCommand(item => OpenScreen(item as ShellScreen));
            OpenFirstCommand = new RelayCommand(_ => OpenScreen(Groups.FirstOrDefault()?.Screens[0]));
            ToggleMenuCommand = new RelayCommand(_ => IsMenuOpen = !IsMenuOpen);
            CloseMenuCommand = new RelayCommand(_ => IsMenuOpen = false);

            owner.PropertyChanged += OnOwnerChanged;
            owner.WhatsAppVm.Chats.PropertyChanged += (_, args) =>
            {
                if (args.PropertyName == nameof(WhatsAppChatsViewModel.HasUnreadChats))
                {
                    ShowWhatsAppAlert(owner.WhatsAppVm.Chats.HasUnreadChats);
                }
            };
            MarkActive();

            _linkTimer = new DispatcherTimer { Interval = LinkCheckInterval };
            _linkTimer.Tick += (_, _) => CheckLinkAsync().SafeFireAndForget(_ => IsOnline = false);
            _linkTimer.Start();
        }

        public IReadOnlyList<ShellScreen> Rail { get; }

        public ShellScreen Settings { get; }

        public ICommand OpenScreenCommand { get; }
        public ICommand OpenFirstCommand { get; }
        public ICommand ToggleMenuCommand { get; }
        public ICommand CloseMenuCommand { get; }

        /// <summary>The menu, narrowed down by <see cref="SearchText"/>.</summary>
        public IReadOnlyList<ShellScreenGroup> Groups
        {
            get => _groups;
            private set
            {
                _groups = value;
                Raise(nameof(Groups));
                Raise(nameof(HasGroups));
                Raise(nameof(CountText));
            }
        }

        public bool HasGroups => Groups.Count > 0;

        public string CountText => $"{Groups.Sum(group => group.Screens.Count)} SCREENS";

        public string SearchText
        {
            get => _searchText;
            set
            {
                if (_searchText == value) return;
                _searchText = value;
                Raise(nameof(SearchText));
                Groups = Filter(value);
            }
        }

        public bool IsMenuOpen
        {
            get => _isMenuOpen;
            set
            {
                if (_isMenuOpen == value) return;
                _isMenuOpen = value;
                if (value)
                {
                    SearchText = string.Empty;
                }

                Raise(nameof(IsMenuOpen));
                Raise(nameof(IsMenuItemOn));
                Raise(nameof(Title));
                MarkActive();
            }
        }

        /// <summary>The "All" entry is lit while the menu is open and on every screen the side bar has no entry for.</summary>
        public bool IsMenuItemOn => IsMenuOpen || (!_owner.IsManagementOpen && Rail.All(item => item.Screen != _owner.ActiveScreen));

        public string Title
        {
            get
            {
                if (IsMenuOpen) return "All screens";
                if (_owner.IsManagementOpen) return "Management";
                if (InnerScreenNames.TryGetValue(_owner.ActiveScreen, out var inner)) return inner;
                return _allGroups.SelectMany(group => group.Screens).FirstOrDefault(item => item.Screen == _owner.ActiveScreen)?.Name ?? "M3LOUF";
            }
        }

        public string DateText => DateTime.Today.ToString("ddd dd MMM yyyy", CultureInfo.InvariantCulture).ToUpperInvariant();

        public bool IsOnline
        {
            get => _isOnline;
            private set
            {
                if (_isOnline == value) return;
                _isOnline = value;
                Raise(nameof(IsOnline));
                Raise(nameof(LinkText));
            }
        }

        public string LinkText => IsOnline ? "Online" : "Offline";

        public event PropertyChangedEventHandler? PropertyChanged;

        public void ShowWhatsAppAlert(bool hasUnread) => _whatsApp.HasAlert = hasUnread;

        private void OpenScreen(ShellScreen? item)
        {
            if (item == null)
            {
                return;
            }

            IsMenuOpen = false;
            _owner.IsInvoiceSearchOpen = false;
            if (item.Screen != null)
            {
                _owner.IsManagementOpen = false;
            }

            item.Open.Execute(null);
            MarkActive();
        }

        private void OnOwnerChanged(object? sender, PropertyChangedEventArgs args)
        {
            if (args.PropertyName is nameof(InvoiceTabsViewModel.ActiveScreen) or nameof(InvoiceTabsViewModel.IsManagementOpen))
            {
                MarkActive();
                Raise(nameof(Title));
                Raise(nameof(IsMenuItemOn));
                Raise(nameof(DateText));
            }
        }

        private void MarkActive()
        {
            var onScreen = !_owner.IsManagementOpen;
            foreach (var item in Rail)
            {
                item.IsActive = !IsMenuOpen && onScreen && item.Screen == _owner.ActiveScreen;
            }

            Settings.IsActive = !IsMenuOpen && _owner.IsManagementOpen;
            foreach (var item in _allGroups.SelectMany(group => group.Screens))
            {
                item.IsActive = item.Screen == null ? _owner.IsManagementOpen : onScreen && item.Screen == _owner.ActiveScreen;
            }
        }

        private IReadOnlyList<ShellScreenGroup> Filter(string text)
        {
            var term = text.Trim();
            if (term.Length == 0)
            {
                return _allGroups;
            }

            return _allGroups
                .Select(group => new ShellScreenGroup(
                    group.Title,
                    group.Screens.Where(item => item.Name.Contains(term, StringComparison.CurrentCultureIgnoreCase)).ToList()))
                .Where(group => group.Screens.Count > 0)
                .ToList();
        }

        private async Task CheckLinkAsync() => IsOnline = await _authApi.PingAsync();

        private static IReadOnlyList<ShellScreenGroup> BuildGroups(InvoiceTabsViewModel owner) =>
        [
            new("Control center",
            [
                new("Dashboard", "trend", owner.GoToDashboardCommand, AppScreen.HomePage),
                new("Command Center", "gauge", owner.GoToHomeCommand, AppScreen.CommandCenter),
                new("Clients", "user", owner.GoToClientsCommand, AppScreen.Clients)
            ]),
            new("Sales",
            [
                new("POS / Sales", "receipt", owner.GoToPosCommand, AppScreen.Pos),
                new("Sales Returns", "return", owner.GoToSalesReturnsCommand, AppScreen.SalesReturns)
            ]),
            new("Users & settings",
            [
                new("Users & Roles", "key", owner.OpenUsersCommand)
            ]),
            new("Parts & inventory",
            [
                new("Stock", "warehouse", owner.GoToStockManagementCommand, AppScreen.StockManagement),
                new("Part Purchases", "pkg", owner.GoToPurchasesCommand, AppScreen.PartPurchases),
                new("Reorder", "refresh", owner.GoToReorderCommand, AppScreen.Reorder),
                new("Dead Stock", "hourglass", owner.GoToDeadStockCommand, AppScreen.DeadStockResurrection),
                new("Expiry Alerts", "clock", owner.GoToExpiryAlertsCommand, AppScreen.ExpiryAlerts)
            ]),
            new("Compatibility",
            [
                new("Compatibility", "link", owner.GoToCompatibilityCommand, AppScreen.PartCompatibility),
                new("Vehicle Fitment", "check", owner.GoToDoesItFitCommand, AppScreen.DoesItFit)
            ]),
            new("Donor & vehicles",
            [
                new("Car Purchases", "car", owner.GoToUsedCarPurchasesCommand, AppScreen.Purchases),
                new("Car Wholesale", "swap", owner.GoToUsedCarWholesaleCommand, AppScreen.UsedCarWholesale),
                new("Stock Arrival", "truck", owner.GoToStockArrivalCommand, AppScreen.StockArrivalTheater),
                new("Repair / Prep", "wrench", owner.GoToRepairPrepCommand, AppScreen.RepairPrepBoard),
                new("Parts Catalog", "bookmark", owner.GoToPartsCatalogCommand, AppScreen.PartsCatalog)
            ]),
            new("Finance",
            [
                new("Accounting", "bank", owner.GoToAccountingCommand, AppScreen.Accounting),
                new("Manual Journal", "doc", owner.GoToManualJournalCommand, AppScreen.ManualJournal),
                new("Report Builder", "bars", owner.GoToReportBuilderCommand, AppScreen.ReportBuilder),
                new("Quotes / Estimates", "doc", owner.GoToQuotesCommand, AppScreen.Quotes),
                new("Customer Aging", "calendar", owner.GoToCustomerAgingCommand, AppScreen.CustomerAging),
                new("Supplier Aging", "calendar", owner.GoToSupplierAgingCommand, AppScreen.SupplierAging),
                new("Billing & Subscription", "card", owner.GoToBillingSubscriptionCommand, AppScreen.BillingSubscription)
            ]),
            new("More modules",
            [
                new("Part Passport", "passport", owner.GoToPartPassportCommand, AppScreen.PartPassport),
                new("Money Finder", "spark", owner.GoToGrowthLabCommand, AppScreen.GrowthLab),
                new("Loyalty", "star", owner.GoToLoyaltyCommand, AppScreen.Loyalty),
                new("Warranty", "shield", owner.GoToWarrantyCommand, AppScreen.Warranty),
                new("Shipments", "truck", owner.GoToShipmentsCommand, AppScreen.Shipments),
                new("WhatsApp", "chat", owner.GoToWhatsAppCommand, AppScreen.WhatsAppInbox),
                new("AI Assistant", "spark", owner.GoToBusinessAssistantCommand, AppScreen.BusinessAssistant),
                new("AR Search", "scan", owner.GoToArCommand, AppScreen.BarcodeMode),
                new("Activity Log", "clipboard", owner.GoToActivityLogCommand, AppScreen.ActivityLog),
                new("Admin Billing", "card", owner.GoToAdminBillingCommand, AppScreen.AdminBilling),
                new("Needboard", "megaphone", owner.GoToNeedboardCommand, AppScreen.Needboard),
                new("Watchlist", "eye", owner.GoToWatchlistCommand, AppScreen.Watchlist),
                new("Seller Reputation", "star", owner.GoToSellerReputationCommand, AppScreen.SellerReputation),
                new("Seller Verification", "shield", owner.GoToSellerVerificationCommand, AppScreen.SellerVerification),
                new("Symptom Search", "search", owner.GoToSymptomSearchCommand, AppScreen.SymptomSearch),
                new("Mechanic Desk", "wrench", owner.GoToMechanicDeskCommand, AppScreen.MechanicDesk),
                new("Garage Stock", "warehouse", owner.GoToGarageStockCommand, AppScreen.GarageStock),
                new("Part Reserve", "bookmark", owner.GoToPartReserveCommand, AppScreen.PartReserve),
                new("Part Reel", "camera", owner.GoToPartReelCommand, AppScreen.PartReel),
                new("WhatsApp Selling", "chat", owner.GoToWhatsAppSellingCommand, AppScreen.WhatsAppSelling),
                new("Halfcut", "car", owner.GoToHalfcutCommand, AppScreen.Halfcut),
                new("Car Crush", "heart", owner.GoToCarCrushCommand, AppScreen.CarCrush),
                new("Escrow", "shield", owner.GoToEscrowCommand, AppScreen.Escrow),
                new("Market Price", "trend", owner.GoToMarketPriceCommand, AppScreen.MarketPrice),
                new("Listing Boost", "bolt", owner.GoToListingBoostCommand, AppScreen.ListingBoost),
                new("Referral", "users", owner.GoToReferralCommand, AppScreen.Referral),
                new("Voice Search", "mic", owner.GoToVoiceSearchCommand, AppScreen.VoiceSearch),
                new("My Garage", "car", owner.GoToMyGarageCommand, AppScreen.MyGarage),
                new("Price Genius", "tag", owner.GoToPriceGeniusCommand, AppScreen.PriceGenius),
                new("Condition Scanner", "scan", owner.GoToConditionScannerCommand, AppScreen.ConditionScanner),
                new("Community Guard", "shield", owner.GoToCommunityGuardCommand, AppScreen.CommunityGuard),
                new("Live Inspection", "camera", owner.GoToLiveInspectionCommand, AppScreen.LiveInspection),
                new("QR Tag", "qr", owner.GoToQrTagCommand, AppScreen.QrTag),
                new("Part Genealogy", "link", owner.GoToPartGenealogyCommand, AppScreen.PartGenealogy),
                new("Dismantler Forecast", "trend", owner.GoToDismantlerForecastCommand, AppScreen.DismantlerForecast),
                new("Regional Demand", "pin", owner.GoToRegionalDemandCommand, AppScreen.RegionalDemand),
                new("Mechanic Trust", "users", owner.GoToMechanicTrustCommand, AppScreen.MechanicTrust),
                new("New vs Used", "swap", owner.GoToNewVsUsedCommand, AppScreen.NewVsUsed),
                new("Negotiation", "chat", owner.GoToNegotiationCommand, AppScreen.Negotiation),
                new("Yard Tour", "camera", owner.GoToYardTourCommand, AppScreen.YardTour),
                new("Instant Offer", "cash", owner.GoToInstantOfferCommand, AppScreen.InstantOffer),
                new("Part Insurance", "shield", owner.GoToPartInsuranceCommand, AppScreen.PartInsurance),
                new("Kareem AI", "chat", owner.GoToKareemCommand, AppScreen.Kareem),
                new("Vehicle Digital Twin", "chip", owner.GoToCarTwinCommand, AppScreen.CarTwin),
                new("AR Finder", "scan", owner.GoToArFinderCommand, AppScreen.ArFinder),
                new("Price Report", "bars", owner.GoToPriceReportCommand, AppScreen.PriceReport),
                new("API Platform", "chip", owner.GoToApiPlatformCommand, AppScreen.ApiPlatform)
            ])
        ];

        private void Raise(string name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
