import { featureModules } from "../core/config.js";
import { ScreenRegistry } from "../core/screen-registry.js";

// Code-splitting: every view module below is imported lazily (dynamic
// import()) instead of eagerly at app start, so signing in only downloads
// the screens the user actually opens instead of all ~70 views up front.
// Each `load` function is only invoked by ScreenRegistry.resolveAsync() the
// first time its screen is opened, and the resolved component is cached for
// the rest of the session.
function moduleByKey(key) {
  return featureModules.find((module) => module.key === key);
}

export const screenRegistry = new ScreenRegistry([
  { key: "dashboard", label: "Dashboard", load: () => import("./dashboard-view.js").then((m) => m.DashboardView) },
  // Ignition rebuilds (docs/redesign) — additive, side-by-side with the
  // legacy dashboard/contacts/customer-aging keys, which stay registered.
  { key: "ignition-dashboard", label: "Command Center", load: () => import("./ignition-dashboard-view.js").then((m) => m.IgnitionDashboardView) },
  { key: "client-workspace", label: "Clients", load: () => import("./client-workspace-view.js").then((m) => m.ClientWorkspaceView) },
  { key: "invoices", label: "POS / Sales", load: () => import("./invoices-view.js").then((m) => m.InvoicesView) },
  { key: "sales-returns", label: "Sales Returns", load: () => import("./sales-returns-view.js").then((m) => m.SalesReturnsView) },
  { key: "inventory", label: "Parts", load: () => import("./inventory-view.js").then((m) => m.InventoryView) },
  { key: "part-passport", label: "Part Passport", load: () => import("./part-passport-workspace-view.js").then((m) => m.PartPassportWorkspaceView) },
  { key: "compatibility", label: "Compatibility", load: () => import("./part-compatibility-view.js").then((m) => m.PartCompatibilityView) },
  { key: "part-requests", label: "Part Requests", load: () => import("./part-requests-view.js").then((m) => m.PartRequestsView) },
  { key: "contacts", label: "Contacts", load: () => import("./contacts-view.js").then((m) => m.ContactsView) },
  { key: "management", label: "Management", load: () => import("./management-view.js").then((m) => m.ManagementWorkspaceView) },
  { key: "billing", label: "Billing & Subscription", load: () => import("./billing-view.js").then((m) => m.BillingView) },
  { key: "settings", label: "Settings", load: () => import("./settings-view.js").then((m) => m.SettingsView) },
  { key: "purchase-parts", label: "Part Purchases", load: () => import("./module-workspace-view.js").then((m) => m.createModuleView(moduleByKey("purchase-parts"))) },
  { key: "used-car-purchases", label: "Used Car Purchases", load: () => import("./module-workspace-view.js").then((m) => m.createModuleView(moduleByKey("used-car-purchases"))) },
  { key: "used-car-wholesale", label: "Used Car Wholesale", load: () => import("./module-workspace-view.js").then((m) => m.createModuleView(moduleByKey("used-car-wholesale"))) },
  { key: "stock-arrival", label: "Stock Arrival", load: () => import("./stock-arrival-theater-view.js").then((m) => m.StockArrivalTheaterView) },
  { key: "used-cars", label: "Used Cars", load: () => import("./used-cars-view.js").then((m) => m.UsedCarsView) },
  { key: "car-twin", label: "Vehicle Digital Twin", load: () => import("./car-twin-workspace-view.js").then((m) => m.CarTwinWorkspaceView) },
  { key: "parts-catalog", label: "Parts Catalog", load: () => import("./parts-catalog-view.js").then((m) => m.PartsCatalogView) },
  { key: "repair-prep", label: "Repair / Prep", load: () => import("./repair-prep-board-view.js").then((m) => m.RepairPrepBoardView) },
  { key: "stock", label: "Stock", load: () => import("./module-workspace-view.js").then((m) => m.createModuleView(moduleByKey("stock"))) },
  { key: "dead-stock", label: "Dead Stock", load: () => import("./dead-stock-view.js").then((m) => m.DeadStockView) },
  { key: "growth-lab", label: "Money Finder", load: () => import("./growth-lab-view.js").then((m) => m.GrowthLabView) },
  { key: "accounting", label: "Accounting", load: () => import("./accounting-view.js").then((m) => m.AccountingView) },
  { key: "manual-journal", label: "Manual Journal", load: () => import("./module-workspace-view.js").then((m) => m.createModuleView(moduleByKey("manual-journal"))) },
  { key: "report-builder", label: "Report Builder", load: () => import("./module-workspace-view.js").then((m) => m.createModuleView(moduleByKey("report-builder"))) },
  { key: "whatsapp", label: "WhatsApp", load: () => import("./whatsapp-view.js").then((m) => m.WhatsAppView) },
  { key: "business-assistant", label: "AI Assistant", load: () => import("./module-workspace-view.js").then((m) => m.createModuleView(moduleByKey("business-assistant"))) },
  { key: "ar", label: "AR Search", load: () => import("./barcode-mode-view.js").then((m) => m.BarcodeModeView) },
  { key: "reorder", label: "Reorder Center", load: () => import("./reorder-view.js").then((m) => m.ReorderView) },
  { key: "expiry-alerts", label: "Expiry Alerts", load: () => import("./expiry-alerts-view.js").then((m) => m.ExpiryAlertsView) },
  { key: "loyalty", label: "Loyalty", load: () => import("./loyalty-view.js").then((m) => m.LoyaltyView) },
  { key: "warranty", label: "Warranty & Returns", load: () => import("./warranty-view.js").then((m) => m.WarrantyView) },
  { key: "shipments", label: "Shipments", load: () => import("./shipments-view.js").then((m) => m.ShipmentsView) },
  { key: "activity-log", label: "Activity Log", load: () => import("./activity-log-view.js").then((m) => m.ActivityLogView) },
  { key: "quotes", label: "Quotes / Estimates", load: () => import("./quotes-view.js").then((m) => m.QuotesView) },
  { key: "customer-aging", label: "Customer Aging", load: () => import("./customer-aging-view.js").then((m) => m.CustomerAgingView) },
  { key: "supplier-aging", label: "Supplier Aging", load: () => import("./supplier-aging-view.js").then((m) => m.SupplierAgingView) },
  { key: "admin-billing", label: "Pricing & Subscriptions", load: () => import("./admin-billing-view.js").then((m) => m.AdminBillingView) },
  { key: "my-garage", label: "My Garage", load: () => import("./my-garage-view.js").then((m) => m.MyGarageView) },
  { key: "needboard", label: "NeedBoard", load: () => import("./needboard-view.js").then((m) => m.NeedBoardView) },
  { key: "watchlist", label: "WatchPart", load: () => import("./watchlist-view.js").then((m) => m.WatchlistView) },
  { key: "seller-reputation", label: "Shop Reputation", load: () => import("./seller-reputation-view.js").then((m) => m.SellerReputationView) },
  { key: "seller-verification", label: "Seller Verification", load: () => import("./seller-verification-view.js").then((m) => m.SellerVerificationView) },
  { key: "symptom-search", label: "Symptom Finder", load: () => import("./symptom-search-view.js").then((m) => m.SymptomSearchView) },
  { key: "mechanic-desk", label: "Mechanic Desk", load: () => import("./mechanic-desk-view.js").then((m) => m.MechanicDeskView) },
  { key: "garage-stock", label: "Garage Stock", load: () => import("./garage-stock-view.js").then((m) => m.GarageStockView) },
  { key: "part-reserve", label: "Part Reservations", load: () => import("./part-reserve-view.js").then((m) => m.PartReserveView) },
  { key: "part-reel", label: "Part Reels", load: () => import("./part-reel-view.js").then((m) => m.PartReelView) },
  { key: "whatsapp-selling", label: "WhatsApp Selling", load: () => import("./whatsapp-selling-view.js").then((m) => m.WhatsAppSellingView) },
  { key: "halfcut", label: "Half-Cut Showcase", load: () => import("./halfcut-view.js").then((m) => m.HalfCutView) },
  { key: "car-crush", label: "CarCrush", load: () => import("./car-crush-view.js").then((m) => m.CarCrushView) },
  { key: "escrow", label: "Escrow / Protection", load: () => import("./escrow-view.js").then((m) => m.EscrowView) },
  { key: "market-price", label: "Market Price Index", load: () => import("./market-price-view.js").then((m) => m.MarketPriceView) },
  { key: "listing-boost", label: "Boost Listings", load: () => import("./listing-boost-view.js").then((m) => m.ListingBoostView) },
  { key: "referral", label: "Referral Program", load: () => import("./referral-view.js").then((m) => m.ReferralView) },
  { key: "voice-search", label: "Voice Search", load: () => import("./voice-search-view.js").then((m) => m.VoiceSearchView) },
  { key: "does-it-fit", label: "Does It Fit?", load: () => import("./does-it-fit-view.js").then((m) => m.DoesItFitView) },
  { key: "price-genius", label: "PriceGenius AI", load: () => import("./price-genius-view.js").then((m) => m.PriceGeniusView) },
  { key: "condition-scanner", label: "Condition Scanner", load: () => import("./condition-scanner-view.js").then((m) => m.ConditionScannerView) },
  { key: "community-guard", label: "CommunityGuard", load: () => import("./community-guard-view.js").then((m) => m.CommunityGuardView) },
  { key: "live-inspection", label: "Live Inspection", load: () => import("./live-inspection-view.js").then((m) => m.LiveInspectionView) },
  { key: "qr-tag", label: "QR Tag System", load: () => import("./qr-tag-view.js").then((m) => m.QrTagView) },
  { key: "part-genealogy", label: "Part Genealogy", load: () => import("./part-genealogy-view.js").then((m) => m.PartGenealogyView) },
  { key: "dismantler-forecast", label: "Dismantler Forecast", load: () => import("./dismantler-forecast-view.js").then((m) => m.DismantlerForecastView) },
  { key: "regional-demand", label: "Regional Demand Map", load: () => import("./regional-demand-view.js").then((m) => m.RegionalDemandView) },
  { key: "mechanic-trust", label: "MechanicTrust Network", load: () => import("./mechanic-trust-view.js").then((m) => m.MechanicTrustView) },
  { key: "new-vs-used", label: "New vs Used", load: () => import("./new-vs-used-view.js").then((m) => m.NewVsUsedView) },
  { key: "yard-tour", label: "Live Yard Tour", load: () => import("./yard-tour-view.js").then((m) => m.YardTourView) },
  { key: "negotiation", label: "AI Negotiation Bot", load: () => import("./negotiation-view.js").then((m) => m.NegotiationView) },
  { key: "instant-offer", label: "InstantOffer", load: () => import("./instant-offer-view.js").then((m) => m.InstantOfferView) },
  { key: "part-insurance", label: "Part Insurance Add-On", load: () => import("./part-insurance-view.js").then((m) => m.PartInsuranceView) },
  { key: "kareem", label: "AutoChat Kareem", load: () => import("./kareem-view.js").then((m) => m.KareemView) },
  { key: "ar-finder", label: "AR Parts Finder", load: () => import("./ar-finder-view.js").then((m) => m.ArFinderView) },
  { key: "price-report", label: "B2B Price Report", load: () => import("./price-report-view.js").then((m) => m.PriceReportView) },
  { key: "api-platform", label: "API Platform", load: () => import("./api-platform-view.js").then((m) => m.ApiPlatformView) }
]);
