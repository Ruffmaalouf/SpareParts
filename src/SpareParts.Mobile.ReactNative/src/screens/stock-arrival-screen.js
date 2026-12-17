const React = require("react");
const { Text, View } = require("react-native");
const { buildBoard, lanes, recentArrivalRows } = require("../core/arrival-board");
const { asRows, shortDate } = require("../core/formatters");
const { EmptyState, Field, ListRow, Panel, PrimaryButton, ScreenHeader, ScreenScroll, SecondaryButton, StatusText } = require("../components/ui");
const { BottomSheet, Card, FilterChips, StatusPill } = require("../components/ui/index");
const { findParts, partsById } = require("../components/parts/part-lookup");
const { useTheme } = require("../theme/theme-context");

const { useCallback, useEffect, useMemo, useState } = React;
const el = React.createElement;

const noParts = { photo: [], priced: [], pricedCount: 0, pricing: [] };
const noData = {
  parts: noParts,
  requests: [],
  usedCars: [],
  campaignAssets: [],
  purchases: [],
  usedCarPurchases: [],
  appConstants: [],
  currencyRates: []
};

// Each lane shows a few parts, so only those are asked for. The pricing lane also gets every part a
// customer is waiting for, because a waiting customer can make a normal price too low.
async function loadArrivalParts(api, requestsPromise) {
  const requests = asRows(await requestsPromise.catch(() => []));
  const [photo, priced, pricing, waiting] = await Promise.all([
    findParts(api, { status: "available", sort: "quantity" }, 8),
    findParts(api, { status: "available", withPrice: true }, 12),
    findParts(api, { status: "margin", inStock: true, sort: "pricing" }, 50),
    partsById(api, requests.map((request) => request.partId))
  ]);

  return {
    photo: photo.items,
    priced: priced.items,
    pricedCount: priced.totalCount,
    pricing: [...new Map([...waiting, ...pricing.items].map((part) => [part.id, part])).values()]
  };
}

function matches(item, query) {
  return [item.title, item.subtitle, item.type, item.metric].join(" ").toLowerCase().includes(query);
}

function Metric({ label, value }) {
  const { styles } = useTheme();
  return el(View, { style: styles.compatMetric },
    el(Text, { style: styles.compatMetricLabel }, label),
    el(Text, { style: styles.compatMetricValue }, Number(value || 0).toLocaleString())
  );
}

function OpportunityCard({ item, onPress }) {
  const { styles } = useTheme();
  return el(Card, { onPress, compact: true, style: { gap: 7 } },
    el(StatusPill, { label: item.type, tone: "neutral", style: { alignSelf: "flex-start" } }),
    el(ListRow, { title: item.title, subtitle: item.subtitle, value: item.metric }),
    el(Text, { style: styles.compatMetricLabel }, item.action)
  );
}

function CampaignPreview({ preview }) {
  const { palette, styles, t } = useTheme();
  const recipients = preview.recipients || [];
  return el(Panel, { title: t("stockArrival.campaignPreview", "Campaign preview") },
    el(Text, { style: styles.listRowSubtitle }, t("stockArrival.previewCounts", "{recipients} recipients / {images} images", {
      recipients: preview.recipientCount || 0,
      images: preview.attachmentCount || 0
    })),
    el(Text, { style: [styles.statusText, { color: palette.text }], selectable: true }, preview.messageBody || ""),
    recipients.slice(0, 5).map((recipient) => el(ListRow, {
      key: `${recipient.phone}-${recipient.name}`,
      title: recipient.name,
      subtitle: recipient.phone
    }))
  );
}

function OpportunitySheet({ item, preview, previewStatus, isPreviewing, onPreview, onOpen, onClose }) {
  const { styles, t } = useTheme();
  return el(BottomSheet, { visible: Boolean(item), onClose, title: item ? item.title : "" },
    item && el(View, { style: { gap: 12 } },
      el(Text, { style: styles.listRowSubtitle }, item.subtitle),
      el(ListRow, { title: t("stockArrival.nextMove", "Next move"), subtitle: item.action, value: item.metric }),
      el(View, { style: styles.inlineButtons },
        item.campaignRequest && el(PrimaryButton, {
          title: isPreviewing ? t("stockArrival.previewing", "Previewing") : t("stockArrival.preview", "Preview campaign"),
          onPress: () => onPreview(item),
          disabled: isPreviewing,
          compact: true
        }),
        el(SecondaryButton, {
          title: item.targetView === "whatsapp"
            ? t("stockArrival.openWhatsApp", "Open WhatsApp")
            : t("stockArrival.openWorkspace", "Open workspace"),
          onPress: () => onOpen(item.targetView)
        })
      ),
      el(StatusText, { value: previewStatus }),
      preview && el(CampaignPreview, { preview }),
      el(Panel, { title: t("stockArrival.evidence", "Evidence") },
        item.evidence.map(([label, value]) => el(ListRow, { key: label, title: label, value: String(value || "-") }))
      )
    )
  );
}

function StockArrivalScreen({ api, onNavigate }) {
  const { styles, t } = useTheme();
  const [data, setData] = useState(noData);
  const [laneKey, setLaneKey] = useState(lanes[0].key);
  const [selected, setSelected] = useState(null);
  const [search, setSearch] = useState("");
  const [status, setStatus] = useState("");
  const [isLoading, setIsLoading] = useState(false);
  const [previews, setPreviews] = useState({});
  const [previewStatus, setPreviewStatus] = useState("");
  const [isPreviewing, setIsPreviewing] = useState(false);

  const load = useCallback(async () => {
    setIsLoading(true);
    setStatus(t("stockArrival.loading", "Loading stock arrival opportunities..."));
    const requests = api.get("/api/partrequests?status=Active");
    const sources = {
      parts: loadArrivalParts(api, requests),
      requests,
      usedCars: api.get("/api/usedcars"),
      campaignAssets: api.get("/api/communications/campaign-assets"),
      purchases: api.get("/api/purchases"),
      usedCarPurchases: api.get("/api/purchases/used-cars"),
      appConstants: api.get("/api/appconstants"),
      currencyRates: api.get("/api/currencies")
    };

    // One missing source must not hide the rest of the board.
    const keys = Object.keys(sources);
    const results = await Promise.allSettled(Object.values(sources));
    const next = { ...noData };
    results.forEach((result, index) => {
      if (result.status === "fulfilled") next[keys[index]] = keys[index] === "parts" ? result.value : asRows(result.value);
    });
    const failed = results.filter((result) => result.status === "rejected");
    setData(next);
    setIsLoading(false);
    setStatus(failed.length === results.length
      ? failed[0].reason.message || t("stockArrival.loadError", "Could not load stock arrival opportunities.")
      : failed.length > 0
        ? t("stockArrival.partlyLoaded", "Board loaded, but {count} source(s) could not be read.", { count: failed.length })
        : t("stockArrival.loaded", "Stock arrival board loaded."));
  }, [api, t]);

  useEffect(() => { load(); }, [load]);

  const board = useMemo(() => buildBoard(data), [data]);
  const visibleBoard = useMemo(() => {
    const query = search.trim().toLowerCase();
    return Object.fromEntries(lanes.map((lane) => [lane.key, board[lane.key].filter((item) => !query || matches(item, query))]));
  }, [board, search]);
  const arrivals = useMemo(() => recentArrivalRows(data.purchases, data.usedCarPurchases), [data.purchases, data.usedCarPurchases]);
  const lane = lanes.find((item) => item.key === laneKey);
  const items = visibleBoard[laneKey];

  const openItem = useCallback((item) => {
    setPreviewStatus("");
    setSelected(item);
  }, []);

  const closeItem = useCallback(() => setSelected(null), []);

  const previewCampaign = useCallback(async (item) => {
    setIsPreviewing(true);
    setPreviewStatus(t("stockArrival.buildingPreview", "Building campaign preview..."));
    try {
      const preview = await api.post("/api/communications/campaign-preview", item.campaignRequest);
      setPreviews((current) => ({ ...current, [item.key]: preview }));
      setPreviewStatus(t("stockArrival.previewReady", "Campaign preview ready for {count} recipient(s).", { count: preview.recipientCount || 0 }));
    } catch (error) {
      setPreviewStatus(error.message || t("stockArrival.previewError", "Could not build campaign preview."));
    } finally {
      setIsPreviewing(false);
    }
  }, [api, t]);

  const openWorkspace = useCallback((key) => {
    setSelected(null);
    onNavigate(key);
  }, [onNavigate]);

  return el(React.Fragment, null,
    el(ScreenScroll, null,
      el(ScreenHeader, {
        title: t("screens.stock-arrival", "Stock Arrival Theater"),
        actionTitle: t("common.refresh", "Refresh"),
        onAction: load,
        loading: isLoading
      }),
      el(View, { style: styles.compatMetricGrid },
        el(Metric, { label: t("stockArrival.recent", "Recent arrivals"), value: arrivals.length }),
        el(Metric, { label: t("stockArrival.ready", "Ready requests"), value: board.waiting.length }),
        el(Metric, { label: t("stockArrival.campaigns", "Campaigns"), value: board.campaign.length }),
        el(Metric, { label: t("stockArrival.priced", "Priced stock"), value: data.parts.pricedCount })
      ),
      el(StatusText, { value: status }),
      el(Field, {
        label: t("stockArrival.search", "Search board"),
        value: search,
        onChangeText: setSearch,
        placeholder: t("stockArrival.searchPlaceholder", "Part, customer, campaign, vehicle")
      }),
      el(FilterChips, {
        options: lanes.map((item) => ({
          value: item.key,
          label: t(`stockArrival.lanes.${item.key}`, item.title),
          count: visibleBoard[item.key].length
        })),
        value: laneKey,
        onChange: setLaneKey
      }),
      el(Panel, { title: t(`stockArrival.lanes.${lane.key}`, lane.title) },
        el(Text, { style: styles.listRowSubtitle }, t(`stockArrival.laneHints.${lane.key}`, lane.subtitle)),
        items.map((item) => el(OpportunityCard, { key: item.key, item, onPress: () => openItem(item) })),
        items.length === 0 && !isLoading && el(EmptyState, { text: t("stockArrival.emptyLane", "Nothing in this lane right now.") })
      ),
      el(Panel, { title: t("stockArrival.feed", "Arrival feed") },
        arrivals.map((arrival) => el(ListRow, {
          key: arrival.key,
          title: arrival.title,
          subtitle: [arrival.detail || arrival.type, shortDate(arrival.date)].filter(Boolean).join(" / "),
          value: arrival.amount
        })),
        arrivals.length === 0 && !isLoading && el(EmptyState, { text: t("stockArrival.noArrivals", "No purchase arrivals found yet.") })
      )
    ),
    el(OpportunitySheet, {
      item: selected,
      preview: selected && previews[selected.key],
      previewStatus,
      isPreviewing,
      onPreview: previewCampaign,
      onOpen: openWorkspace,
      onClose: closeItem
    })
  );
}

module.exports = { StockArrivalScreen };
