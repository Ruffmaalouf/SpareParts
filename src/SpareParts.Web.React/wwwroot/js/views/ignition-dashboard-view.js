import { h, useCallback, useEffect, useMemo, useRef, useState } from "../core/react-runtime.js";
import { ApiClient } from "../core/api-client.js";
import { convertCounterToDisplay, displayCurrencyContext, money } from "../core/formatters.js";
import { screenRegistry } from "./screen-registry.js";
import { CommandPalette } from "../components/ignition/CommandPalette.js";
import { M3Icon } from "../components/m3/icons.js";
import { Panel, PanelHead, initialsOf } from "../components/m3/atoms.js";
import { TrendChart } from "../components/m3/TrendChart.js";
import { MarginGauge } from "../components/m3/MarginGauge.js";
import {
  getQueueItemState,
  markQueueItemActed,
  markQueueItemDismissed,
  setDraftContext
} from "../services/ignition-context.js";
import {
  configureTelemetry,
  trackQueueItem,
  trackScreenView
} from "../services/telemetry-service.js";

const POLL_INTERVAL_MS = 45000; // "Live updates" poll window (Report 04 §04: 30–60s)
const REV_SEGMENTS = 44;

// Maps the server deepLink route strings (Report 04 §03 payload) onto the
// SPA's registered screen keys.
function deepLinkToView(deepLink) {
  const path = String(deepLink || "").split("?")[0].replace(/^\//, "");
  const map = {
    accounting: "accounting",
    stock: "stock",
    whatsapp: "whatsapp",
    reorder: "reorder",
    invoices: "invoices",
    "customer-aging": "customer-aging",
    "client-workspace": "client-workspace"
  };
  return map[path] || "accounting";
}

// Splits a counter-currency amount into the pieces the big numerals need:
// currency mark, grouped digits, and the exact value for the hover title.
function moneyParts(value, context, forceDigits) {
  const amount = convertCounterToDisplay(value, context);
  const code = context?.code || "USD";
  const digits = forceDigits ?? (Math.abs(amount) >= 1000 || Math.abs(amount - Math.round(amount)) < .005 ? 0 : 2);
  const negative = amount < 0 && Math.abs(amount) >= .005;
  const size = Math.abs(amount);
  let symbol = code;
  let text = size.toLocaleString("en-US", { minimumFractionDigits: digits, maximumFractionDigits: digits });
  try {
    const parts = new Intl.NumberFormat("en-US", { style: "currency", currency: code, currencyDisplay: "narrowSymbol", minimumFractionDigits: digits, maximumFractionDigits: digits }).formatToParts(size);
    symbol = parts.filter((part) => part.type === "currency").map((part) => part.value).join("") || code;
    text = parts.filter((part) => part.type !== "currency" && part.type !== "literal").map((part) => part.value).join("");
  } catch { /* unknown currency code: keep the plain number and the code */ }
  const wide = symbol.length > 1;
  // the minus sign leads the currency mark: -$74,855, never $-74,855
  const mark = negative ? `\u2212${symbol}` : symbol;
  return { symbol: mark, text, code, amount, negative, wide, short: wide ? `${mark} ${text}` : `${mark}${text}`, exact: money(amount, code) };
}

function Money({ parts, className }) {
  return h("b", { className: [className, parts.negative ? "is-neg" : ""].filter(Boolean).join(" ") || undefined, title: parts.exact }, h("sup", null, parts.symbol), parts.text);
}

function clock(value) {
  return value ? value.toLocaleTimeString("en-GB", { hour: "2-digit", minute: "2-digit" }) : "--:--";
}

function messageStamp(value) {
  const date = value ? new Date(value) : null;
  if (!date || Number.isNaN(date.getTime())) return "";
  const now = new Date();
  return date.toDateString() === now.toDateString()
    ? date.toLocaleTimeString("en-GB", { hour: "2-digit", minute: "2-digit" })
    : date.toLocaleDateString("en-GB", { day: "2-digit", month: "short" }).toUpperCase();
}

const alertLook = {
  receivables: { icon: "doc", label: "Receivables" },
  inventory: { icon: "box", label: "Inventory" },
  messages: { icon: "chat", label: "Messages" },
  sales: { icon: "receipt", label: "Sales" },
  profit: { icon: "trend", label: "Profit" },
  pricing: { icon: "tag", label: "Pricing" }
};

// M3LOUF Command Center. Same data contract as before (one composed
// GET /api/dashboard/summary, polled, with ETag revalidation), drawn as the
// approved "Carbon Cockpit" cluster: sales today, trend, margin gauge,
// telemetry strip, action queue, quick actions and recent WhatsApp threads.
export function IgnitionDashboardView({ api, onView, user, t: translate }) {
  const t = typeof translate === "function"
    ? translate
    : (key, fallback, params) => String(fallback ?? key).replace(/\{(\w+)\}/g, (match, name) => (params && params[name] != null ? String(params[name]) : ""));
  const [summary, setSummary] = useState(null);
  const [appConstants, setAppConstants] = useState([]);
  const [currencyRates, setCurrencyRates] = useState([]);
  const [conversations, setConversations] = useState(null);
  const [error, setError] = useState("");
  const [isLoading, setIsLoading] = useState(true);
  const [lastSync, setLastSync] = useState(null);
  const [paletteOpen, setPaletteOpen] = useState(false);
  const [queueVersion, setQueueVersion] = useState(0);
  const [queueFilter, setQueueFilter] = useState("all");
  const etagRef = useRef(null);
  const shownQueueKeys = useRef(new Set());

  useEffect(() => {
    configureTelemetry({ role: user?.roleId ?? user?.RoleId ?? null });
    trackScreenView("ignition-dashboard", "sidebar");
  }, [user]);

  const navigate = useCallback((nextView, source = "dashboard") => {
    trackScreenView(nextView, source);
    if (typeof onView === "function") onView(nextView);
  }, [onView]);

  // Summary fetch with If-None-Match revalidation: unchanged data returns
  // 304 with no body (ApiClient surfaces non-2xx as ApiError, so 304 is
  // caught and treated as "still fresh") — Report 04 §04/§08.
  const loadSummary = useCallback(async ({ silent = false } = {}) => {
    if (!silent) setIsLoading(true);
    try {
      const headers = etagRef.current ? { "If-None-Match": etagRef.current } : undefined;
      const response = await api.requestResponse("/api/dashboard/summary", headers ? { headers } : {});
      etagRef.current = response.headers.get("ETag") || etagRef.current;
      const data = await api.readResponse(response);
      if (data) setSummary(data);
      setError("");
      setLastSync(new Date());
    } catch (requestError) {
      if (requestError && requestError.status === 304) {
        setLastSync(new Date());
      } else if (!silent || !summary) {
        setError(requestError.message || "Dashboard failed to load.");
      }
    } finally {
      if (!silent) setIsLoading(false);
    }
  }, [api, summary]);

  const loadReferenceData = useCallback(async () => {
    try {
      const [constants, currencies] = await Promise.all([
        api.get("/api/appconstants").catch(() => []),
        api.get("/api/currencies").catch(() => [])
      ]);
      setAppConstants(Array.isArray(constants) ? constants : []);
      setCurrencyRates(Array.isArray(currencies) ? currencies : []);
    } catch { /* reference data is non-blocking */ }
  }, [api]);

  // Recent WhatsApp threads for the Messages panel. Read through a quiet
  // client: a passive panel must never sign the user out or raise the
  // plan-lock dialog if messaging is not part of the tenant's plan.
  const loadConversations = useCallback(async () => {
    try {
      const quiet = new ApiClient(api.apiBaseUrl, api.token);
      const rows = await quiet.get("/api/communications/conversations?take=4");
      setConversations(Array.isArray(rows) ? rows : []);
    } catch {
      setConversations([]);
    }
  }, [api]);

  useEffect(() => {
    loadSummary();
    loadReferenceData();
    loadConversations();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [api]);

  useEffect(() => {
    const timer = setInterval(() => { loadSummary({ silent: true }); loadConversations(); }, POLL_INTERVAL_MS);
    return () => clearInterval(timer);
  }, [loadSummary, loadConversations]);

  const displayContext = useMemo(() => displayCurrencyContext({
    constants: appConstants,
    rates: currencyRates,
    counterCurrencyCode: summary?.currencyCode
  }), [appConstants, currencyRates, summary]);
  const parts = useCallback((value, digits) => moneyParts(value, displayContext, digits), [displayContext]);

  // --- Action Queue with lifecycle persistence (Report 05 §4) ---
  const alerts = useMemo(() => {
    void queueVersion; // re-derive after act/dismiss
    return (summary?.actionQueue || []).map((item) => {
      const state = getQueueItemState(item.type || item.id, item.id);
      return { ...item, lifecycle: state };
    }).filter((item) => !(item.lifecycle && item.lifecycle.status === "dismissed"));
  }, [summary, queueVersion]);

  useEffect(() => {
    alerts.forEach((item) => {
      if (!shownQueueKeys.current.has(item.id)) {
        shownQueueKeys.current.add(item.id);
        trackQueueItem("shown", item.id, { severity: item.severity, amount: item.amount });
      }
    });
  }, [alerts]);

  const openQueueItem = useCallback((item) => {
    markQueueItemActed(item.type || item.id, item.id);
    trackQueueItem("acted", item.id, { severity: item.severity });
    setQueueVersion((version) => version + 1);
    navigate(deepLinkToView(item.deepLink), "deep-link");
  }, [navigate]);

  const dismissQueueItem = useCallback((item) => {
    markQueueItemDismissed(item.type || item.id, item.id, 1);
    trackQueueItem("dismissed", item.id, { severity: item.severity });
    setQueueVersion((version) => version + 1);
  }, []);

  // --- Palette actions ---
  const handlePaletteAction = useCallback((action) => {
    switch (action.type) {
      case "navigate":
        navigate(action.view, "palette");
        break;
      case "open-workspace":
      case "open-messages":
      case "payment-sheet":
        setDraftContext({ view: "client-workspace", ...action });
        navigate("client-workspace", "palette");
        break;
      case "draft-invoice":
        setDraftContext({ view: "invoices", ...action });
        navigate("invoices", "palette");
        break;
      case "draft-quote":
        setDraftContext({ view: "quotes", ...action });
        navigate("quotes", "palette");
        break;
      case "create-client":
        setDraftContext({ view: "contacts", ...action });
        navigate("contacts", "palette");
        break;
      case "open-document":
        setDraftContext({ view: "invoices", ...action });
        navigate("invoices", "palette");
        break;
      default:
        break;
    }
  }, [navigate]);

  const quickActions = useMemo(() => [
    { key: "new-sale", hot: "F2", go: true, icon: "receipt-plus", title: t("cc.newSale", "New sale"), sub: t("cc.pos", "POS"), run: () => handlePaletteAction({ type: "draft-invoice", clientId: null }) },
    { key: "new-quote", hot: "F3", icon: "doc", title: t("cc.newQuote", "New quote"), sub: t("cc.estimate", "Estimate"), run: () => handlePaletteAction({ type: "draft-quote", clientId: null }) },
    { key: "find-parts", hot: "F4", icon: "search", title: t("cc.findParts", "Find parts"), sub: t("cc.oemVin", "OEM · VIN"), run: () => setPaletteOpen(true) },
    { key: "receive-payment", hot: "F6", icon: "cash", title: t("cc.receive", "Receive"), sub: t("cc.payment", "Payment"), run: () => navigate("client-workspace") }
  ], [handlePaletteAction, navigate, t]);

  // F2 / F3 / F4 / F6 run the four quick actions while this screen is open.
  useEffect(() => {
    const onKey = (event) => {
      if (event.ctrlKey || event.altKey || event.metaKey || paletteOpen) return;
      const action = quickActions.find((item) => item.hot === event.key);
      if (action) { event.preventDefault(); action.run(); }
    };
    window.addEventListener("keydown", onKey);
    return () => window.removeEventListener("keydown", onKey);
  }, [paletteOpen, quickActions]);

  // --- derived figures ---
  const booting = isLoading && !summary;
  const kpis = summary?.kpis || {};
  const trend = summary?.salesTrend;
  const lowStock = summary?.lowStockPanel;
  const deadStock = summary?.deadStockPanel;
  const unpaid = summary?.unpaidTransactionsPanel;

  const salesToday = Number(kpis.salesToday?.value || 0);
  const profitToday = Number(kpis.profitToday?.value || 0);
  const peakAmount = trend?.peakAmount != null ? Number(trend.peakAmount) : null;
  const peakRatio = peakAmount && peakAmount > 0 ? Math.min(1, Math.max(0, salesToday / peakAmount)) : 0;
  const marginRatio = salesToday > 0 ? profitToday / salesToday : null;
  const sales = parts(salesToday);
  const profit = parts(profitToday);
  const peak = peakAmount != null ? parts(peakAmount) : null;
  const peakDate = peakAmount > 0 && trend?.peakDate ? new Date(trend.peakDate) : null;
  const trendPoints = useMemo(() => (trend?.series || []).map((point) => ({
    date: point.date,
    value: convertCounterToDisplay(Number(point.amount || 0), displayContext)
  })), [trend, displayContext]);
  const trendTotal = parts((trend?.series || []).reduce((sum, point) => sum + Number(point.amount || 0), 0), 0);
  const rangeDays = trend?.rangeDays || (trend?.series || []).length || 7;
  const litSegments = Math.round(REV_SEGMENTS * peakRatio);

  const delta = (entry) => {
    if (!entry || entry.deltaPercent == null) return null;
    const dir = entry.direction === "down" ? "down" : entry.direction === "flat" ? "flat" : "up";
    return h("i", { className: `m3-cc-delta is-${dir}` }, dir === "flat" ? "" : h(M3Icon, { name: dir === "down" ? "arrow-down" : "arrow-up", size: 10 }), `${Math.abs(Number(entry.deltaPercent)).toFixed(1)}%`);
  };

  // --- queue rows: server alerts, then unpaid transactions, then low stock ---
  const rows = useMemo(() => {
    const list = [];
    alerts.forEach((item) => {
      const look = alertLook[item.type] || { icon: "warn", label: item.type || "Alert" };
      const critical = item.severity === "danger";
      list.push({
        key: `alert-${item.id}`, group: "alerts", critical, tone: critical ? "red" : item.severity === "warning" ? "gold" : "chr",
        icon: look.icon, tag: t(`cc.alert.${item.type}`, look.label), title: item.title, sub: item.detail,
        m1: item.amount != null ? { label: t("cc.atStake", "At stake"), money: parts(item.amount) } : null,
        m2: null, action: item.lifecycle?.status === "acted" ? t("cc.reopen", "Open again") : t("cc.open", "Open"),
        onAction: () => openQueueItem(item), onDismiss: () => dismissQueueItem(item)
      });
    });
    (unpaid?.topItems || []).forEach((item) => {
      list.push({
        key: `unpaid-${item.transactionNumber}`, group: "unpaid", critical: true, tone: "red", icon: "doc", tag: t("cc.unpaid", "Unpaid"),
        title: `${item.transactionNumber} · ${item.counterparty || t("cc.unknownParty", "Unknown party")}`, sub: t("cc.unpaidSub", "Unpaid transaction"),
        m1: { label: t("cc.daysOverdue", "Days overdue"), text: String(item.daysOverdue ?? "--"), unit: t("cc.days", "DAYS"), tone: Number(item.daysOverdue) > 0 ? "red" : "" },
        m2: { label: t("cc.remaining", "Remaining"), money: parts(item.remainingAmount) },
        action: t("cc.receivePayment", "Receive payment"), onAction: () => navigate("client-workspace")
      });
    });
    (lowStock?.topItems || []).forEach((item) => {
      const out = Number(item.onHand) <= 0;
      list.push({
        key: `low-${item.partId}`, group: "low", critical: false, tone: "gold", icon: "box", tag: t("cc.lowStock", "Low stock"),
        title: item.name, sub: t("cc.lowSub", "Below minimum stock"), chip: `PART #${item.partId}`,
        m1: { label: t("cc.onHand", "On hand"), text: Number(item.onHand).toLocaleString(), tone: out ? "red" : "gold" },
        m2: { label: t("cc.minimum", "Minimum"), text: Number(item.minStock).toLocaleString() },
        action: out ? t("cc.reorder", "Reorder") : t("cc.review", "Review"), onAction: () => navigate("reorder")
      });
    });
    return list;
  }, [alerts, dismissQueueItem, lowStock, navigate, openQueueItem, parts, t, unpaid]);

  const counts = { all: rows.length, alerts: 0, unpaid: 0, low: 0 };
  rows.forEach((row) => { counts[row.group] += 1; });
  const filters = [
    { key: "all", label: t("cc.all", "All") },
    { key: "alerts", label: t("cc.alerts", "Alerts") },
    { key: "unpaid", label: t("cc.unpaid", "Unpaid") },
    { key: "low", label: t("cc.lowStock", "Low stock") }
  ].filter((filter) => filter.key === "all" || counts[filter.key] > 0);
  const activeFilter = filters.some((filter) => filter.key === queueFilter) ? queueFilter : "all";
  const shownRows = activeFilter === "all" ? rows : rows.filter((row) => row.group === activeFilter);

  const threads = Array.isArray(conversations) ? conversations.slice(0, 4) : [];
  const unreadTotal = threads.reduce((sum, thread) => sum + Number(thread.unreadCount || 0), 0);
  const skel = (width, height) => h("span", { className: "m3-skel", style: { width, height } });

  const strip = [
    { key: "cash", label: t("cc.cash", "Cash balance"), entry: kpis.cashBalance, money: true, icon: "cash", view: "accounting" },
    { key: "receivables", label: t("cc.receivables", "Receivables"), entry: kpis.receivables, money: true, icon: "doc", tone: "red", dot: "red", view: "accounting",
      note: unpaid ? `${Number(unpaid.count || 0).toLocaleString()} ${t("cc.unpaidCount", "unpaid")}` : "" },
    { key: "stock", label: t("cc.stockValue", "Stock value"), entry: kpis.stockValue, money: true, icon: "layers", view: "stock" },
    { key: "low", label: t("cc.lowStock", "Low stock"), entry: kpis.lowStockCount, icon: "box", tone: "gold", dot: "gold", view: "reorder", note: t("cc.belowMin", "below minimum") },
    { key: "dead", label: t("cc.deadStock", "Dead stock"), entry: deadStock ? { value: deadStock.totalUnits } : null, icon: "hourglass", view: "dead-stock",
      note: deadStock ? `${t("cc.units", "units")} · ${parts(deadStock.totalValue).short}` : "" }
  ];

  return h("div", { className: "m3-cc", id: "m3-command-center" },
    error && h("div", { className: "m3-banner", role: "alert" },
      h(M3Icon, { name: "warn", size: 18 }),
      h("span", null, error),
      h("button", { type: "button", className: "m3-btn is-sm", onClick: () => loadSummary() }, t("common.retry", "Retry"))),

    // ---------- hero cluster ----------
    h(Panel, { className: "m3-cc-hero", cut: 22, ticks: "both", "aria-label": t("cc.today", "Today") },
      h("div", { className: "m3-cc-flag", "aria-hidden": "true" }),

      h("div", { className: "m3-cc-col m3-cc-sales" },
        h("div", { className: "m3-cc-hrow" },
          h("span", { className: "m3-eyebrow" }, t("cc.salesToday", "Sales today")),
          h("i", { className: isLoading ? "m3-dot is-gold is-live" : "m3-dot is-live" }),
          h("span", { className: "m3-mono m3-cc-stamp" }, `${t("cc.updated", "UPDATED")} ${clock(lastSync)}`),
          h("button", { type: "button", className: "m3-ibtn m3-cc-refresh", onClick: () => loadSummary(), disabled: isLoading, title: t("common.refresh", "Refresh"), "aria-label": t("common.refresh", "Refresh") },
            h(M3Icon, { name: "refresh", size: 15 }))
        ),
        booting
          ? h("div", { className: "m3-cc-big" }, skel("78%", 86))
          : h("div", { className: sales.text.length > 9 ? "m3-cc-big is-xlong" : sales.text.length > 6 ? "m3-cc-big is-long" : "m3-cc-big", title: sales.exact },
            h("sup", { className: "m3-chrome" }, sales.symbol),
            h("span", { className: "m3-chrome m3-brushed" }, sales.text),
            h("small", null, sales.code)),
        h("div", { className: "m3-cc-rev", "aria-hidden": "true" },
          Array.from({ length: REV_SEGMENTS }, (unused, index) => h("i", {
            key: index,
            className: index < litSegments ? (index >= REV_SEGMENTS * .68 ? "r" : index >= REV_SEGMENTS * .52 ? "g" : "w") : ""
          }))),
        h("div", { className: "m3-cc-rev-scale", "aria-hidden": "true" }),
        h("div", { className: "m3-cc-rev-cap" },
          h("span", null, "0"),
          h("span", null, peak ? h("b", null, `${Math.round(peakRatio * 100)}%`) : h("b", null, "--"), ` ${t("cc.ofPeak", "OF PEAK DAY")}`),
          h("span", null, t("cc.peak", "PEAK"))),
        h("div", { className: "m3-cc-duo" },
          h("div", null,
            h("small", null, h("i", { className: "m3-cc-tick is-gold" }), t("cc.profitToday", "Profit today")),
            booting ? skel(96, 28) : h("b", { title: profit.exact }, profit.short)),
          h("div", null,
            h("small", null, h("i", { className: "m3-cc-tick" }), t("cc.peakDay", "Peak day")),
            booting ? skel(96, 28) : h("b", { title: peak ? peak.exact : undefined }, peak ? peak.short : "--",
              peakDate && !Number.isNaN(peakDate.getTime()) ? h("em", null, peakDate.toLocaleDateString("en-GB", { day: "2-digit", month: "short" }).toUpperCase()) : null)))
      ),

      h("div", { className: "m3-cc-col m3-cc-trend" },
        h("div", { className: "m3-cc-hrow" },
          h("span", { className: "m3-slashes", "aria-hidden": "true" }, h("i"), h("i"), h("i")),
          h("span", { className: "m3-eyebrow is-bright" }, t("cc.salesTrend", "Sales trend")),
          h("span", { className: "m3-mono m3-cc-sum" }, `${t("cc.rangeTotal", "{days}-DAY TOTAL", { days: rangeDays })} `, h("b", { title: trendTotal.exact }, trendTotal.short)),
          h("span", { className: "m3-tag" }, `${rangeDays}D`)
        ),
        booting
          ? h("div", { className: "m3-trend" }, skel("100%", 200))
          : h(TrendChart, {
            points: trendPoints,
            symbol: sales.wide ? "" : sales.symbol,
            formatValue: (value) => { const p = moneyParts(value, { code: displayContext.code, rateToBase: 1, counterRateToBase: 1 }, 0); return p.short; },
            labels: { today: t("cc.todayChip", "TODAY"), peak: t("cc.peak", "PEAK"), empty: t("cc.noSales", "No sales in this period"), aria: t("cc.salesTrend", "Sales trend") }
          })
      ),

      h("div", { className: "m3-cc-col m3-cc-margin" },
        h("div", { className: "m3-cc-hrow" }, h("span", { className: "m3-eyebrow" }, t("cc.marginToday", "Profit margin · today"))),
        h(MarginGauge, { ratio: booting ? null : marginRatio, label: t("cc.margin", "Margin") }),
        h("div", { className: "m3-cc-gfoot" },
          booting ? skel("70%", 14)
            : salesToday > 0
              ? [h("b", { key: "p" }, profit.short), ` ${t("cc.profitOn", "profit on")} `, h("b", { key: "s" }, sales.short), ` ${t("cc.salesWord", "sales")}`]
              : t("cc.noSalesToday", "No sales recorded yet today"))
      )
    ),

    // ---------- telemetry strip ----------
    h(Panel, { className: "m3-cc-strip", cut: 16, "aria-label": t("cc.figures", "Key figures") },
      strip.map((cell) => {
        const value = cell.entry ? Number(cell.entry.value || 0) : null;
        const figure = cell.money && value !== null ? parts(value) : null;
        return h("button", { key: cell.key, type: "button", className: "m3-cc-cell", onClick: () => navigate(cell.view), "data-kpi": cell.key },
          h("small", null,
            cell.dot ? h("i", { className: cell.dot === "gold" ? "m3-dot is-gold is-sm" : "m3-dot is-sm" }) : null,
            cell.label, delta(cell.entry)),
          h("span", { className: "m3-cc-cell-val" },
            booting ? skel(110, 34)
              : value === null ? h("b", null, "--")
                : figure ? h(Money, { parts: figure }) : h("b", null, value.toLocaleString()),
            !booting && cell.note ? h("em", null, cell.note) : null),
          h("span", { className: cell.tone === "red" ? "m3-tile is-red" : cell.tone === "gold" ? "m3-tile is-gold" : "m3-tile" }, h(M3Icon, { name: cell.icon })));
      })
    ),

    // ---------- action queue + side column ----------
    h("div", { className: "m3-cc-bottom" },
      h(Panel, { className: "m3-cc-queue", cut: 20, ticks: "b" },
        h(PanelHead, { title: t("cc.actionQueue", "Action queue"), note: t("cc.openCount", "{count} OPEN · BY PRIORITY", { count: rows.length }) },
          filters.map((filter) => h("button", {
            key: filter.key, type: "button", className: filter.key === activeFilter ? "m3-chip is-on" : "m3-chip",
            "aria-pressed": filter.key === activeFilter ? "true" : "false", onClick: () => setQueueFilter(filter.key)
          }, `${filter.label} ${counts[filter.key]}`))
        ),
        h("div", { className: "m3-cc-rows", role: "list", "aria-label": t("cc.actionQueue", "Action queue") },
          booting
            ? [0, 1, 2, 3].map((index) => h("div", { key: index, className: "m3-cc-row is-skel" }, skel("100%", 30)))
            : shownRows.length === 0
              ? h("div", { className: "m3-empty" },
                h(M3Icon, { name: "check" }),
                h("b", null, t("cc.allClear", "All clear")),
                h("span", null, t("cc.allClearHint", "No unpaid transactions, low-stock parts or alerts need you right now.")))
              : shownRows.map((row, index) => h("div", {
                key: row.key, role: "listitem",
                className: ["m3-cc-row", row.critical ? "is-crit" : "", index === 0 && row.critical ? "is-first" : ""].filter(Boolean).join(" ")
              },
                h("span", { className: "m3-cc-n" }, String(index + 1).padStart(2, "0")),
                h("span", { className: row.critical ? "m3-tile is-sm is-red" : row.tone === "gold" ? "m3-tile is-sm is-gold" : "m3-tile is-sm" }, h(M3Icon, { name: row.icon })),
                h("span", { className: "m3-cc-tagcell" }, h("span", { className: row.tone === "red" ? "m3-tag is-red" : row.tone === "gold" ? "m3-tag is-gold" : "m3-tag" }, row.tag)),
                h("div", { className: "m3-cc-what" },
                  h("h3", { title: row.title, dir: "auto" }, row.title),
                  h("p", null, h("span", { dir: "auto" }, row.sub), row.chip ? h("code", null, row.chip) : null)),
                [row.m1, row.m2].map((metric, slot) => h("div", { key: slot, className: "m3-cc-m" },
                  metric ? h("small", null, metric.label) : null,
                  metric ? h("b", { className: metric.tone ? `is-${metric.tone}` : "", title: metric.money ? metric.money.exact : undefined },
                    metric.money ? metric.money.short : metric.text, metric.unit ? h("i", null, metric.unit) : null) : null)),
                h("div", { className: "m3-cc-act" },
                  row.onDismiss ? h("button", { type: "button", className: "m3-ibtn m3-cc-dismiss", onClick: row.onDismiss, title: t("cc.dismiss", "Dismiss for today"), "aria-label": t("cc.dismiss", "Dismiss for today") }, h(M3Icon, { name: "close", size: 14 })) : null,
                  h("button", { type: "button", className: index === 0 && row.critical ? "m3-btn is-sm is-red" : "m3-btn is-sm", onClick: row.onAction }, row.action))
              ))
        )
      ),

      h("div", { className: "m3-cc-side" },
        h("div", { className: "m3-cc-qa" },
          quickActions.map((action) => h("button", { key: action.key, type: "button", className: action.go ? "m3-cc-qa-item is-go" : "m3-cc-qa-item", onClick: action.run, "data-action": action.key },
            h("span", { className: "m3-cc-qi" }, h(M3Icon, { name: action.icon })),
            h("span", { className: "m3-cc-qt" }, h("b", null, action.title), h("small", null, action.sub)),
            h("kbd", { className: "m3-kbd" }, action.hot)))
        ),
        h(Panel, { className: "m3-cc-msg", cut: 18 },
          h(PanelHead, { title: t("cc.messages", "Messages") },
            h("span", { className: "m3-mono" }, unreadTotal > 0 ? `WHATSAPP · ${unreadTotal} ${t("cc.new", "NEW")}` : `WHATSAPP · ${threads.length} ${t("cc.recent", "RECENT")}`)),
          conversations === null
            ? h("div", { className: "m3-cc-mrow" }, skel("100%", 30))
            : threads.length === 0
              ? h("div", { className: "m3-empty" },
                h(M3Icon, { name: "chat" }),
                h("b", null, t("cc.noMessages", "No conversations yet")),
                h("span", null, t("cc.noMessagesHint", "WhatsApp threads with customers will show up here.")),
                h("button", { type: "button", className: "m3-btn is-sm", onClick: () => navigate("whatsapp") }, t("cc.openWhatsapp", "Open WhatsApp")))
              : threads.map((thread, index) => h("button", { key: `${thread.recipientPhone || ""}-${index}`, type: "button", className: "m3-cc-mrow", onClick: () => navigate("whatsapp") },
                h("span", { className: "m3-av is-dark" }, initialsOf(thread.recipientName || thread.recipientPhone)),
                h("span", { className: "m3-cc-mtext" }, h("b", { dir: "auto" }, thread.recipientName || thread.recipientPhone || t("cc.unknownParty", "Unknown party")), h("span", { dir: "auto" }, thread.lastMessagePreview || "")),
                h("span", { className: "m3-cc-mmeta" }, h("time", null, messageStamp(thread.lastMessageAt)), Number(thread.unreadCount || 0) > 0 ? h("i", { className: "m3-dot is-sm" }) : null)))
        )
      )
    ),

    h(CommandPalette, {
      open: paletteOpen,
      onClose: () => setPaletteOpen(false),
      api,
      screens: screenRegistry.items,
      onAction: handlePaletteAction
    })
  );
}
