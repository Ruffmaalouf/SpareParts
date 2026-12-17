const React = require("react");
const {
  ActivityIndicator,
  BackHandler,
  FlatList,
  Image,
  Modal,
  Platform,
  Pressable,
  ScrollView,
  StyleSheet,
  Text,
  TextInput,
  View
} = require("react-native");
const SvgModule = require("react-native-svg");
const { BottomSheet } = require("../components/ui/BottomSheet");
const {
  brandMark,
  builtText,
  carName,
  count,
  groupSearchLines,
  tidyName
} = require("../core/parts-catalog-text");
const { copyText } = require("../core/copy-text");
const { ignitionTokens } = require("../theme/ignition-theme");

const Svg = SvgModule.default;
const { Path } = SvgModule;
const { useCallback, useEffect, useMemo, useRef, useState } = React;
const el = React.createElement;
const IG = ignitionTokens.colors;
const MIN_TAP_TARGET = ignitionTokens.layout.minTouchTarget;

// Ignition Parts Catalog, phone layout. The manufacturer parts catalog loaded per used car,
// read-only, from the same routes the web and desktop screens use:
//   GET /api/usedcars/catalog                                   cars that have a catalog + coverage
//   GET /api/usedcars/{id}/catalog/groups                       groups of one car
//   GET /api/usedcars/{id}/catalog/diagrams?groupCode=          diagrams of one group
//   GET /api/usedcars/{id}/catalog/parts?groupCode=&diagramCode= part numbers on one diagram
//   GET /api/usedcars/catalog/search?q=                         a number or name across every car
//
// The desktop three-pane layout collapses to a drill-down: your cars -> one car and its
// groups -> one diagram with its part numbers. Search sits on the first level and a result
// slides its details up in a bottom sheet; tapping a car there jumps to that diagram.

const SEARCH_DEBOUNCE_MS = 350;
const MIN_SEARCH_LENGTH = 2;
const MAX_SEARCH_LENGTH = 60;
const THUMB_WIDTH = 104;
const THUMB_GAP = 10;
const MONO = Platform.select({ ios: "Menlo", android: "monospace", default: "monospace" });
const ACCENT_SOFT = "rgba(249,115,22,0.14)";
const WARNING_SOFT = "rgba(251,191,36,0.13)";
const DANGER_SOFT = "rgba(239,68,68,0.14)";
const PICTURE_BG = "#0D0D0F";

// Catalog diagrams are black line art on white. Where the platform can recolor an image
// (web, and Android on the new renderer) they are shown as light lines on the dark surface
// like the web and desktop screens; elsewhere they keep their white paper so they stay readable.
const CAN_INVERT = Platform.OS === "web" || (Platform.OS === "android" && global.nativeFabricUIManager != null);

const ICONS = {
  search: "M4 11a7 7 0 1 0 14 0a7 7 0 1 0-14 0M16.2 16.2L20.5 20.5",
  copy: "M9 9h11v11H9zM5 15V5h10",
  right: "M9 5l7 7-7 7",
  left: "M15 5l-7 7 7 7",
  plus: "M12 5v14M5 12h14",
  close: "M6 6l12 12M18 6L6 18",
  swap: "M9 14L4 9l5-5M4 9h10a6 6 0 0 1 0 12h-3"
};

function Icon({ name, size, color }) {
  return el(Svg, { width: size || 18, height: size || 18, viewBox: "0 0 24 24", fill: "none" },
    el(Path, {
      d: ICONS[name],
      stroke: color || IG.textMuted,
      strokeWidth: 1.9,
      strokeLinecap: "round",
      strokeLinejoin: "round"
    })
  );
}

const styles = StyleSheet.create({
  screen: { flex: 1, backgroundColor: IG.bgCanvas },
  listContent: { paddingHorizontal: ignitionTokens.spacing.space4, paddingBottom: 28 },
  header: { paddingTop: 12, gap: 12, paddingBottom: 10 },
  topBlock: { paddingHorizontal: ignitionTokens.spacing.space4, paddingTop: 12, paddingBottom: 4, gap: 12 },
  listBody: { flex: 1 },
  titleRow: { flexDirection: "row", alignItems: "flex-end", justifyContent: "space-between" },
  title: { color: IG.textPrimary, fontSize: 24, fontWeight: "800", letterSpacing: -0.4 },
  titleCount: { color: IG.textSecondary, fontFamily: MONO, fontSize: 12, marginBottom: 4 },
  eyebrow: { color: IG.textMuted, fontFamily: MONO, fontSize: 10, letterSpacing: 0.6 },
  mono: { color: IG.textPrimary, fontFamily: MONO },
  muted: { color: IG.textMuted, fontSize: 12 },

  searchBox: {
    minHeight: MIN_TAP_TARGET + 4,
    flexDirection: "row",
    alignItems: "center",
    gap: 10,
    borderRadius: 14,
    borderWidth: 1,
    borderColor: IG.border,
    backgroundColor: IG.bgSurface,
    paddingLeft: 14,
    paddingRight: 4
  },
  searchBoxLive: { borderColor: IG.accent },
  searchInput: { flex: 1, color: IG.textPrimary, fontSize: 15, paddingVertical: 10, ...(Platform.OS === "web" ? { outlineStyle: "none" } : null) },
  iconButton: { width: MIN_TAP_TARGET, height: MIN_TAP_TARGET, alignItems: "center", justifyContent: "center", borderRadius: 12 },
  iconButtonSolid: { backgroundColor: IG.bgElevated },
  pressed: { opacity: 0.6 },

  coverageLine: { flexDirection: "row", alignItems: "center", gap: 8 },
  dot: { width: 6, height: 6, borderRadius: 3, backgroundColor: IG.success },
  coverageText: { color: IG.textSecondary, fontFamily: MONO, fontSize: 11 },
  strong: { color: IG.textPrimary, fontWeight: "700" },

  row: {
    minHeight: 64,
    flexDirection: "row",
    alignItems: "center",
    gap: 12,
    paddingHorizontal: 12,
    borderRadius: 14,
    marginBottom: 4
  },
  rowSurface: { backgroundColor: IG.bgSurface },
  mark: { width: 40, height: 40, borderRadius: 20, alignItems: "center", justifyContent: "center", backgroundColor: IG.bgElevated },
  markAccent: { backgroundColor: ACCENT_SOFT },
  markText: { color: IG.textSecondary, fontSize: 12, fontWeight: "800" },
  markTextAccent: { color: IG.accent },
  rowBody: { flex: 1, minWidth: 0 },
  rowTitle: { color: IG.textPrimary, fontSize: 15, fontWeight: "700" },
  rowSub: { color: IG.textMuted, fontFamily: MONO, fontSize: 11, marginTop: 3 },
  rowCount: { color: IG.textSecondary, fontFamily: MONO, fontSize: 13 },

  card: { backgroundColor: IG.bgSurface, borderRadius: ignitionTokens.radii.lg, borderWidth: 1, borderColor: "#1F1F24" },
  coverageCard: { padding: 16, marginTop: 12 },
  cardRow: { flexDirection: "row", alignItems: "center", justifyContent: "space-between" },
  cardLabel: { color: IG.textSecondary, fontSize: 13 },
  barTrack: { height: 5, borderRadius: 3, backgroundColor: IG.bgElevated2, marginTop: 10, overflow: "hidden" },
  barFill: { height: 5, borderRadius: 3, backgroundColor: IG.accent },

  backButton: { minHeight: MIN_TAP_TARGET, flexDirection: "row", alignItems: "center", gap: 4, alignSelf: "flex-start", paddingRight: 12 },
  backText: { color: IG.textSecondary, fontSize: 14, fontWeight: "600" },

  hero: { overflow: "hidden", flexDirection: "row" },
  heroEdge: { width: 4, backgroundColor: IG.accent },
  heroBody: { flex: 1, padding: 16, gap: 14 },
  heroTop: { flexDirection: "row", alignItems: "center", gap: 14 },
  heroMark: { width: 52, height: 52, borderRadius: 26, alignItems: "center", justifyContent: "center", backgroundColor: ACCENT_SOFT },
  heroMarkText: { color: IG.accent, fontSize: 16, fontWeight: "800" },
  heroNameRow: { flexDirection: "row", alignItems: "center", flexWrap: "wrap", gap: 8 },
  heroName: { color: IG.textPrimary, fontSize: 20, fontWeight: "800", letterSpacing: -0.3 },
  heroMeta: { color: IG.textSecondary, fontSize: 12, marginTop: 4 },
  vinRow: { flexDirection: "row", alignItems: "center", justifyContent: "space-between", borderTopWidth: 1, borderColor: IG.border, paddingTop: 6 },
  vinText: { color: IG.textPrimary, fontFamily: MONO, fontSize: 13 },
  statsRow: { flexDirection: "row", gap: 10 },
  stat: { flex: 1 },
  statValue: { color: IG.textPrimary, fontFamily: MONO, fontSize: 17, fontWeight: "700", marginTop: 5 },
  statValueHero: { fontSize: 24 },

  pill: { borderRadius: ignitionTokens.radii.pill, backgroundColor: IG.bgElevated2, paddingHorizontal: 9, paddingVertical: 3 },
  pillAccent: { backgroundColor: ACCENT_SOFT },
  pillWarning: { backgroundColor: WARNING_SOFT },
  pillText: { color: IG.textSecondary, fontFamily: MONO, fontSize: 10 },
  pillTextAccent: { color: IG.accent },
  pillTextWarning: { color: IG.warning },

  sectionRow: { flexDirection: "row", alignItems: "center", justifyContent: "space-between", marginTop: 6 },
  sectionTitle: { color: IG.textPrimary, fontSize: 16, fontWeight: "800" },
  groupRow: { minHeight: 50, flexDirection: "row", alignItems: "center", gap: 10, paddingHorizontal: 12, borderBottomWidth: 1, borderColor: "rgba(38,38,43,0.6)" },
  groupCode: { width: 26, color: IG.textMuted, fontFamily: MONO, fontSize: 11 },
  groupName: { flex: 1, color: IG.textPrimary, fontSize: 14, fontWeight: "500" },

  crumb: { color: IG.textSecondary, fontSize: 12 },
  diagramTitleRow: { flexDirection: "row", alignItems: "center", gap: 10 },
  diagramTitle: { flex: 1, color: IG.textPrimary, fontSize: 18, fontWeight: "800", letterSpacing: -0.2 },
  pager: { flexDirection: "row", alignItems: "center", justifyContent: "space-between" },
  pagerText: { color: IG.textSecondary, fontFamily: MONO, fontSize: 12 },
  pagerButtons: { flexDirection: "row", gap: 8 },
  disabled: { opacity: 0.3 },
  thumb: { width: THUMB_WIDTH, marginRight: THUMB_GAP },
  thumbFrame: { height: 64, borderRadius: 10, borderWidth: 1, borderColor: IG.border, backgroundColor: PICTURE_BG, padding: 5, overflow: "hidden" },
  thumbFrameActive: { borderColor: IG.accent, borderWidth: 2, padding: 4 },
  thumbCaption: { color: IG.textMuted, fontSize: 10.5, marginTop: 5 },
  thumbCaptionActive: { color: IG.textPrimary, fontWeight: "700" },

  picture: { borderRadius: 14, borderWidth: 1, borderColor: IG.border, backgroundColor: PICTURE_BG, overflow: "hidden" },
  picturePaper: { backgroundColor: "#FFFFFF" },
  pictureImage: { flex: 1, marginTop: 10, marginHorizontal: 10, marginBottom: 26 },
  pictureFill: { flex: 1 },
  // Goes on a wrapping View, never on the Image itself: on web an Image applies a filter from its
  // own style twice (outer box and inner picture), which turns the inversion back into the original.
  pictureInverted: { filter: "invert(1) grayscale(1) contrast(1.15)", mixBlendMode: "screen", opacity: 0.92 },
  pictureBadge: { position: "absolute", top: 8, right: 8, width: 32, height: 32, borderRadius: 10, alignItems: "center", justifyContent: "center", backgroundColor: IG.bgElevated },
  pictureTag: { position: "absolute", left: 12, bottom: 8, color: IG.textMuted, fontFamily: MONO, fontSize: 9.5 },

  partRow: { flexDirection: "row", alignItems: "center", gap: 10, minHeight: 58, paddingVertical: 9, paddingHorizontal: 10, borderBottomWidth: 1, borderColor: "rgba(38,38,43,0.6)" },
  partRowSelected: { backgroundColor: ACCENT_SOFT, borderColor: "transparent", borderRadius: 10 },
  partPos: { width: 26, color: IG.textMuted, fontFamily: MONO, fontSize: 11 },
  partPosSelected: { color: IG.accent, fontWeight: "700" },
  partName: { color: IG.textPrimary, fontSize: 14, fontWeight: "600" },
  partNumber: { color: IG.textPrimary, fontFamily: MONO, fontSize: 13, fontWeight: "700", marginTop: 3 },
  partBuilt: { color: IG.warning, fontFamily: MONO, fontSize: 11, marginTop: 3 },
  partNote: { color: IG.textMuted, fontSize: 11, marginTop: 2 },
  partQty: { color: IG.textSecondary, fontFamily: MONO, fontSize: 13, minWidth: 26, textAlign: "right" },

  statTiles: { flexDirection: "row", gap: 8 },
  statTile: { flex: 1, backgroundColor: IG.bgSurface, borderRadius: 14, paddingVertical: 12, paddingHorizontal: 12 },
  resultCard: { padding: 14, marginBottom: 8, gap: 6 },
  resultTop: { flexDirection: "row", alignItems: "center", justifyContent: "space-between", gap: 8 },
  resultNumber: { color: IG.textPrimary, fontFamily: MONO, fontSize: 15, fontWeight: "800" },
  resultName: { color: IG.textPrimary, fontSize: 14, fontWeight: "600" },
  resultNote: { color: IG.textSecondary, fontFamily: MONO, fontSize: 11 },
  chips: { flexDirection: "row", flexWrap: "wrap", gap: 6, marginTop: 2 },
  chip: { flexDirection: "row", alignItems: "center", gap: 6, borderRadius: 8, backgroundColor: IG.bgElevated2, paddingHorizontal: 8, paddingVertical: 4 },
  chipLabel: { color: IG.textMuted, fontFamily: MONO, fontSize: 9.5 },
  chipName: { color: IG.textPrimary, fontSize: 11, fontWeight: "700" },

  empty: { alignItems: "center", paddingVertical: 44, paddingHorizontal: 16, gap: 8 },
  emptyTitle: { color: IG.textPrimary, fontSize: 16, fontWeight: "800", textAlign: "center" },
  emptyText: { color: IG.textMuted, fontSize: 13, textAlign: "center", lineHeight: 19 },
  banner: { borderRadius: 12, backgroundColor: DANGER_SOFT, padding: 12, gap: 8 },
  bannerText: { color: IG.danger, fontSize: 13 },
  bannerAction: { color: IG.textPrimary, fontSize: 13, fontWeight: "700" },
  notice: { borderRadius: 12, backgroundColor: WARNING_SOFT, padding: 12 },
  noticeText: { color: IG.warning, fontSize: 12, lineHeight: 17 },

  sheetBody: { backgroundColor: IG.bgSurface, borderRadius: 14, padding: 14, gap: 12 },
  sheetNumberRow: { flexDirection: "row", alignItems: "center", justifyContent: "space-between" },
  sheetNumber: { color: IG.textPrimary, fontFamily: MONO, fontSize: 22, fontWeight: "800" },
  sheetNameRow: { flexDirection: "row", alignItems: "center", flexWrap: "wrap", gap: 8 },
  sheetName: { color: IG.textPrimary, fontSize: 15, fontWeight: "700" },
  sheetNote: { flexDirection: "row", alignItems: "center", gap: 10, borderRadius: 12, backgroundColor: IG.bgElevated, padding: 12 },
  sheetNoteText: { flex: 1, color: IG.textSecondary, fontSize: 13 },
  sheetCar: { minHeight: 60, flexDirection: "row", alignItems: "center", gap: 12, borderBottomWidth: 1, borderColor: IG.border, paddingVertical: 8 },
  sheetQty: { alignItems: "flex-end" },

  copied: { position: "absolute", left: 0, right: 0, bottom: 16, alignItems: "center" },
  copiedPill: { borderRadius: 12, borderWidth: 1, borderColor: IG.border, backgroundColor: IG.bgElevated2, paddingHorizontal: 16, paddingVertical: 10 },
  copiedText: { color: IG.textPrimary, fontFamily: MONO, fontSize: 12 },

  zoomBackdrop: { flex: 1, backgroundColor: "rgba(0,0,0,0.92)", justifyContent: "center", padding: 12 },
  zoomPaper: { backgroundColor: "#FFFFFF", borderRadius: 14, overflow: "hidden", height: "72%" },
  zoomImage: { width: "100%", height: "100%" },
  zoomClose: { alignSelf: "center", marginTop: 14, minHeight: MIN_TAP_TARGET, flexDirection: "row", alignItems: "center", gap: 8, borderRadius: 12, backgroundColor: IG.bgElevated2, paddingHorizontal: 18 },
  zoomCloseText: { color: IG.textPrimary, fontSize: 14, fontWeight: "700" }
});

function Pill({ text, tone }) {
  return el(View, { style: [styles.pill, tone === "accent" && styles.pillAccent, tone === "warning" && styles.pillWarning] },
    el(Text, { style: [styles.pillText, tone === "accent" && styles.pillTextAccent, tone === "warning" && styles.pillTextWarning], numberOfLines: 1 }, text)
  );
}

function Mark({ text, accent }) {
  return el(View, { style: [styles.mark, accent && styles.markAccent] },
    el(Text, { style: [styles.markText, accent && styles.markTextAccent] }, text)
  );
}

function IconButton({ name, label, onPress, solid, disabled, color }) {
  return el(Pressable, {
    accessibilityRole: "button",
    accessibilityLabel: label,
    disabled,
    hitSlop: 4,
    onPress,
    style: ({ pressed }) => [styles.iconButton, solid && styles.iconButtonSolid, disabled && styles.disabled, pressed && styles.pressed]
  }, el(Icon, { name, color: color || IG.textSecondary }));
}

function Stat({ label, value, hero }) {
  return el(View, { style: styles.stat },
    el(Text, { style: styles.eyebrow, numberOfLines: 1 }, label),
    el(Text, { style: [styles.statValue, hero && styles.statValueHero], numberOfLines: 1 }, value)
  );
}

function DiagramPicture({ url, height, tag, onPress, small }) {
  const frameStyle = small
    ? null
    : [styles.picture, !CAN_INVERT && styles.picturePaper, { height }];
  const image = url
    ? el(View, { style: [small ? styles.pictureFill : styles.pictureImage, CAN_INVERT && styles.pictureInverted] },
      el(Image, { source: { uri: url }, resizeMode: "contain", style: styles.pictureFill }))
    : null;

  if (small) {
    return image;
  }

  return el(Pressable, {
    accessibilityRole: "imagebutton",
    accessibilityLabel: "Enlarge diagram",
    disabled: !url,
    onPress,
    style: frameStyle
  },
    image,
    url ? el(View, { style: styles.pictureBadge }, el(Icon, { name: "plus", size: 15, color: IG.textSecondary })) : null,
    tag ? el(Text, { style: styles.pictureTag }, tag) : null
  );
}

function SearchField({ value, onChange, onClear }) {
  const live = value.trim().length > 0;
  return el(View, { style: [styles.searchBox, live && styles.searchBoxLive] },
    el(Icon, { name: "search", color: live ? IG.accent : IG.textMuted }),
    el(TextInput, {
      accessibilityLabel: "Search a part number or name across all your cars",
      autoCapitalize: "none",
      autoCorrect: false,
      maxLength: MAX_SEARCH_LENGTH,
      onChangeText: onChange,
      placeholder: "Part number or name, all your cars",
      placeholderTextColor: IG.textMuted,
      returnKeyType: "search",
      style: styles.searchInput,
      value
    }),
    live ? el(IconButton, { name: "close", label: "Clear search", onPress: onClear }) : null
  );
}

function ErrorBanner({ message, onRetry }) {
  if (!message) return null;
  return el(View, { style: styles.banner },
    el(Text, { style: styles.bannerText }, message),
    onRetry ? el(Pressable, { accessibilityRole: "button", onPress: onRetry, hitSlop: 8 }, el(Text, { style: styles.bannerAction }, "Try again")) : null
  );
}

function PartsCatalogScreen({ api }) {
  const [overview, setOverview] = useState(null);
  const [loadingOverview, setLoadingOverview] = useState(true);
  const [error, setError] = useState("");

  const [view, setView] = useState("cars"); // cars -> car -> diagram
  const [car, setCar] = useState(null);
  const [groups, setGroups] = useState([]);
  const [group, setGroup] = useState(null);
  const [diagrams, setDiagrams] = useState([]);
  const [diagram, setDiagram] = useState(null);
  const [parts, setParts] = useState([]);
  const [selectedPartId, setSelectedPartId] = useState(null);
  const [loading, setLoading] = useState(false);

  const [queryText, setQueryText] = useState("");
  const [search, setSearch] = useState(null);
  const [searching, setSearching] = useState(false);
  const [sheetRow, setSheetRow] = useState(null);

  const [zoomUrl, setZoomUrl] = useState("");
  const [copied, setCopied] = useState("");

  const browseVersion = useRef(0);
  const searchVersion = useRef(0);
  const partsListRef = useRef(null);
  const stripRef = useRef(null);

  const cars = overview?.cars || [];
  const totalCars = overview?.totalCars || 0;
  const totalLines = useMemo(() => cars.reduce((sum, item) => sum + (item.partLines || 0), 0), [cars]);
  const query = queryText.trim();
  const isSearching = view === "cars" && query.length > 0;
  const results = useMemo(() => groupSearchLines(search?.lines), [search]);
  const resultCars = useMemo(() => new Set((search?.lines || []).map((line) => line.usedCarId)).size, [search]);

  const loadOverview = useCallback(async () => {
    setLoadingOverview(true);
    setError("");
    try {
      setOverview(await api.get("/api/usedcars/catalog"));
    } catch (failure) {
      setError(failure?.message || "Could not load the parts catalog.");
    } finally {
      setLoadingOverview(false);
    }
  }, [api]);

  useEffect(() => {
    loadOverview();
  }, [loadOverview]);

  // Parts of one diagram; `partNumber` (from a search jump) is selected and scrolled into view.
  const loadParts = useCallback(async (targetCar, targetGroup, targetDiagram, partNumber, version) => {
    const rows = await api.get(
      `/api/usedcars/${targetCar.usedCarId}/catalog/parts?groupCode=${encodeURIComponent(targetGroup.groupCode)}&diagramCode=${encodeURIComponent(targetDiagram.diagramCode)}`
    );
    if (version !== browseVersion.current) return;
    const list = Array.isArray(rows) ? rows : [];
    setParts(list);
    const wanted = partNumber ? list.find((part) => part.partNumber === partNumber) : null;
    setSelectedPartId(wanted ? wanted.id : null);
    if (wanted) {
      const index = list.indexOf(wanted);
      setTimeout(() => partsListRef.current?.scrollToIndex({ index, viewPosition: 0.35, animated: true }), 450);
    }
  }, [api]);

  const showDiagram = useCallback(async (targetCar, targetGroup, targetDiagram, partNumber) => {
    const version = ++browseVersion.current;
    setDiagram(targetDiagram);
    setParts([]);
    setSelectedPartId(null);
    setLoading(true);
    setError("");
    try {
      await loadParts(targetCar, targetGroup, targetDiagram, partNumber, version);
    } catch (failure) {
      if (version === browseVersion.current) setError(failure?.message || "Could not load the parts.");
    } finally {
      if (version === browseVersion.current) setLoading(false);
    }
  }, [loadParts]);

  // Opens a group: loads its diagrams and shows the first one (or the jump target).
  const openGroup = useCallback(async (targetCar, targetGroup, jump) => {
    const version = ++browseVersion.current;
    setGroup(targetGroup);
    setDiagrams([]);
    setDiagram(null);
    setParts([]);
    setSelectedPartId(null);
    setView("diagram");
    setLoading(true);
    setError("");
    try {
      const rows = await api.get(`/api/usedcars/${targetCar.usedCarId}/catalog/diagrams?groupCode=${encodeURIComponent(targetGroup.groupCode)}`);
      if (version !== browseVersion.current) return;
      const list = Array.isArray(rows) ? rows : [];
      setDiagrams(list);
      const next = list.find((item) => item.diagramCode === jump?.diagramCode) || list[0] || null;
      setDiagram(next);
      if (next) {
        await loadParts(targetCar, targetGroup, next, jump?.partNumber, version);
      }
    } catch (failure) {
      if (version === browseVersion.current) setError(failure?.message || "Could not load the diagrams.");
    } finally {
      if (version === browseVersion.current) setLoading(false);
    }
  }, [api, loadParts]);

  // Opens a car: loads its groups; with a jump target it goes straight to that diagram.
  const openCar = useCallback(async (targetCar, jump) => {
    const version = ++browseVersion.current;
    setCar(targetCar);
    setGroups([]);
    setGroup(null);
    setDiagrams([]);
    setDiagram(null);
    setParts([]);
    setSelectedPartId(null);
    setView(jump ? "diagram" : "car");
    setLoading(true);
    setError("");
    try {
      const rows = await api.get(`/api/usedcars/${targetCar.usedCarId}/catalog/groups`);
      if (version !== browseVersion.current) return;
      const list = Array.isArray(rows) ? rows : [];
      setGroups(list);
      const target = jump ? list.find((item) => item.groupCode === jump.groupCode) : null;
      if (target) {
        await openGroup(targetCar, target, jump);
        return;
      }

      if (jump) setView("car");
    } catch (failure) {
      if (version === browseVersion.current) setError(failure?.message || "Could not load the groups.");
    } finally {
      if (version === browseVersion.current) setLoading(false);
    }
  }, [api, openGroup]);

  // Debounced search across every car.
  useEffect(() => {
    const version = ++searchVersion.current;
    if (query.length < MIN_SEARCH_LENGTH) {
      setSearch(null);
      setSearching(false);
      return undefined;
    }

    setSearching(true);
    const timer = setTimeout(async () => {
      try {
        const payload = await api.get(`/api/usedcars/catalog/search?q=${encodeURIComponent(query)}`);
        if (version !== searchVersion.current) return;
        setSearch(payload);
        setError("");
      } catch (failure) {
        if (version === searchVersion.current) setError(failure?.message || "Search failed.");
      } finally {
        if (version === searchVersion.current) setSearching(false);
      }
    }, SEARCH_DEBOUNCE_MS);

    return () => clearTimeout(timer);
  }, [api, query]);

  const goBack = useCallback(() => {
    if (zoomUrl) {
      setZoomUrl("");
      return true;
    }
    if (view === "diagram") {
      browseVersion.current++;
      setLoading(false);
      setView("car");
      return true;
    }
    if (view === "car") {
      browseVersion.current++;
      setLoading(false);
      setView("cars");
      return true;
    }
    if (queryText) {
      setQueryText("");
      return true;
    }
    return false;
  }, [queryText, view, zoomUrl]);

  useEffect(() => {
    const subscription = BackHandler.addEventListener("hardwareBackPress", goBack);
    return () => subscription.remove();
  }, [goBack]);

  // Part numbers are also long-press selectable.
  const copy = useCallback(async (text) => {
    if (!text) return;
    try {
      if (!await copyText(text)) return;
      setCopied(text);
      setTimeout(() => setCopied((current) => (current === text ? "" : current)), 1600);
    } catch (failure) {
      setError(failure?.message || "Could not copy.");
    }
  }, []);

  const openPlace = useCallback((line) => {
    const targetCar = cars.find((item) => item.usedCarId === line.usedCarId);
    if (!targetCar) return;
    setSheetRow(null);
    openCar(targetCar, { groupCode: line.groupCode, diagramCode: line.diagramCode, partNumber: line.partNumber });
  }, [cars, openCar]);

  const diagramIndex = diagram ? diagrams.findIndex((item) => item.diagramCode === diagram.diagramCode) : -1;

  useEffect(() => {
    if (view === "diagram" && diagramIndex >= 0 && diagrams.length > 1) {
      const timer = setTimeout(() => stripRef.current?.scrollToIndex({ index: diagramIndex, viewPosition: 0.5, animated: true }), 120);
      return () => clearTimeout(timer);
    }
    return undefined;
  }, [diagramIndex, diagrams.length, view]);

  // ---------------------------------------------------------------- level 1: cars / search
  // Title and search field stay mounted above the list, so typing never loses focus when the
  // list underneath switches between cars and search results.
  function renderCarsTop() {
    return el(View, { style: styles.topBlock },
      el(View, { style: styles.titleRow },
        el(Text, { style: styles.title }, "Your cars"),
        totalCars ? el(Text, { style: styles.titleCount }, `${cars.length} / ${totalCars}`) : null
      ),
      el(SearchField, { value: queryText, onChange: setQueryText, onClear: () => setQueryText("") }),
      el(ErrorBanner, { message: error, onRetry: overview ? null : loadOverview })
    );
  }

  function renderCarsHeader() {
    return el(View, { style: styles.header },
      isSearching
        ? renderSearchSummary()
        : cars.length
          ? el(View, { style: styles.coverageLine },
            el(View, { style: styles.dot }),
            el(Text, { style: styles.coverageText },
              el(Text, { style: styles.strong }, count(cars.length)), ` of ${count(totalCars)} cars loaded · `,
              el(Text, { style: styles.strong }, count(totalLines)), " part lines")
          )
          : null
    );
  }

  function renderSearchSummary() {
    if (query.length < MIN_SEARCH_LENGTH) {
      return el(Text, { style: styles.muted }, "Type at least 2 characters.");
    }
    if (!search) {
      return searching ? el(ActivityIndicator, { color: IG.accent, style: { marginTop: 18 } }) : null;
    }
    if (!results.length) {
      return null;
    }

    const capped = (search.totalLines || 0) > (search.lines || []).length;
    return el(View, { style: { gap: 10 } },
      el(View, { style: styles.statTiles },
        el(View, { style: styles.statTile }, el(Stat, { label: "PART NUMBERS", value: count(results.length), hero: true })),
        el(View, { style: styles.statTile }, el(Stat, { label: "ON YOUR CARS", value: count(resultCars), hero: true })),
        el(View, { style: styles.statTile }, el(Stat, { label: "CATALOG LINES", value: count(search.totalLines), hero: true }))
      ),
      capped ? el(View, { style: styles.notice },
        el(Text, { style: styles.noticeText },
          `Showing the first ${count(search.lines.length)} of ${count(search.totalLines)} matching lines. Type more of the name or number to narrow it down.`)
      ) : null
    );
  }

  function renderCar({ item }) {
    return el(Pressable, {
      accessibilityRole: "button",
      accessibilityLabel: `${carName(item, false)}, ${count(item.partLines)} part lines`,
      onPress: () => openCar(item),
      style: ({ pressed }) => [styles.row, styles.rowSurface, pressed && styles.pressed]
    },
      el(Mark, { text: brandMark(item.brand) }),
      el(View, { style: styles.rowBody },
        el(Text, { style: styles.rowTitle, numberOfLines: 1 }, carName(item, true)),
        el(Text, { style: styles.rowSub, numberOfLines: 1 }, `${item.modelYear || "—"} · UC-${item.usedCarId}`)
      ),
      el(Text, { style: styles.rowCount }, count(item.partLines)),
      el(Icon, { name: "right", size: 16 })
    );
  }

  function renderCarsFooter() {
    if (loadingOverview) {
      return el(ActivityIndicator, { color: IG.accent, style: { marginTop: 32 } });
    }
    if (!cars.length) {
      return error ? null : el(View, { style: styles.empty },
        el(Text, { style: styles.emptyTitle }, "No parts catalog loaded yet"),
        el(Text, { style: styles.emptyText }, "Once a car's catalog is loaded it appears here with every group, diagram and part number.")
      );
    }

    const missing = Math.max(0, totalCars - cars.length);
    return el(View, { style: [styles.card, styles.coverageCard] },
      el(View, { style: styles.cardRow },
        el(Text, { style: styles.cardLabel }, "Catalog coverage"),
        el(Text, { style: [styles.mono, { fontSize: 13 }] }, `${cars.length} / ${totalCars}`)
      ),
      el(View, { style: styles.barTrack },
        el(View, { style: [styles.barFill, { width: `${totalCars ? Math.min(100, (cars.length / totalCars) * 100) : 0}%` }] })
      ),
      el(Text, { style: [styles.muted, { marginTop: 9, fontSize: 11 }] },
        missing ? `${missing} car${missing === 1 ? "" : "s"} without a catalog yet` : "Every car has a catalog")
    );
  }

  function renderResult({ item }) {
    const chips = item.cars.slice(0, 3);
    return el(Pressable, {
      accessibilityRole: "button",
      accessibilityLabel: `${item.partNumber}, ${item.name}`,
      onPress: () => setSheetRow(item),
      style: ({ pressed }) => [styles.card, styles.resultCard, pressed && styles.pressed]
    },
      el(View, { style: styles.resultTop },
        el(Text, { style: styles.resultNumber, selectable: true }, item.partNumber),
        item.replacedBy ? el(Pill, { text: `REPLACED BY ${item.replacedBy}`, tone: "warning" }) : null
      ),
      el(Text, { style: styles.resultName },
        item.name,
        item.note ? el(Text, { style: styles.resultNote }, `  ${item.note}`) : null
      ),
      el(Text, { style: styles.muted, numberOfLines: 1 }, item.where),
      el(View, { style: styles.chips },
        chips.map((line) => el(View, { key: line.usedCarId, style: styles.chip },
          el(Text, { style: styles.chipLabel }, `UC-${line.usedCarId}`),
          el(Text, { style: styles.chipName }, line.model || line.brand)
        )),
        item.cars.length > chips.length ? el(View, { style: styles.chip }, el(Text, { style: styles.chipName }, `+${item.cars.length - chips.length}`)) : null
      )
    );
  }

  function renderResultsEmpty() {
    if (!search || searching || query.length < MIN_SEARCH_LENGTH) return null;
    return el(View, { style: styles.empty },
      el(Text, { style: styles.emptyTitle }, `Nothing in the catalog matches “${search.query || query}”`),
      el(Text, { style: styles.emptyText },
        `${count(cars.length)} of ${count(totalCars)} cars have a catalog loaded, so a part on another car will not show yet.`)
    );
  }

  // ---------------------------------------------------------------- level 2: one car
  function renderCarHeader() {
    return el(View, { style: styles.header },
      el(Pressable, { accessibilityRole: "button", onPress: goBack, style: styles.backButton },
        el(Icon, { name: "left", size: 18, color: IG.textSecondary }),
        el(Text, { style: styles.backText }, "Your cars")
      ),
      el(View, { style: [styles.card, styles.hero] },
        el(View, { style: styles.heroEdge }),
        el(View, { style: styles.heroBody },
          el(View, { style: styles.heroTop },
            el(View, { style: styles.heroMark }, el(Text, { style: styles.heroMarkText }, brandMark(car.brand))),
            el(View, { style: styles.rowBody },
              el(View, { style: styles.heroNameRow },
                el(Text, { style: styles.heroName }, carName(car, false)),
                el(Pill, { text: `UC-${car.usedCarId}`, tone: "accent" })
              ),
              el(Text, { style: styles.heroMeta },
                `${car.modelYear || "—"}${car.catalogModel ? ` · catalog model ${car.catalogModel}` : ""}`)
            )
          ),
          car.vinNumber ? el(View, { style: styles.vinRow },
            el(Text, { style: styles.vinText, selectable: true }, car.vinNumber),
            el(IconButton, { name: "copy", label: "Copy VIN", onPress: () => copy(car.vinNumber) })
          ) : null,
          el(View, { style: styles.statsRow },
            el(Stat, { label: "PART LINES", value: count(car.partLines), hero: true }),
            el(Stat, { label: "PART NUMBERS", value: count(car.partNumbers) }),
            el(Stat, { label: "DIAGRAMS", value: count(car.diagrams) })
          )
        )
      ),
      el(ErrorBanner, { message: error, onRetry: () => openCar(car) }),
      el(View, { style: styles.sectionRow },
        el(Text, { style: styles.sectionTitle }, "Groups"),
        groups.length ? el(Pill, { text: String(groups.length) }) : null
      )
    );
  }

  function renderGroup({ item }) {
    return el(Pressable, {
      accessibilityRole: "button",
      accessibilityLabel: `${tidyName(item.groupName)}, ${count(item.partLines)} part lines`,
      onPress: () => openGroup(car, item),
      style: ({ pressed }) => [styles.groupRow, pressed && styles.pressed]
    },
      el(Text, { style: styles.groupCode }, item.groupCode),
      el(Text, { style: styles.groupName, numberOfLines: 1 }, tidyName(item.groupName)),
      el(Text, { style: styles.rowCount }, count(item.partLines)),
      el(Icon, { name: "right", size: 15 })
    );
  }

  // ---------------------------------------------------------------- level 3: one diagram
  function renderThumb({ item, index }) {
    const active = index === diagramIndex;
    return el(Pressable, {
      accessibilityRole: "button",
      accessibilityLabel: tidyName(item.diagramName),
      onPress: () => showDiagram(car, group, item),
      style: styles.thumb
    },
      el(View, { style: [styles.thumbFrame, active && styles.thumbFrameActive, !CAN_INVERT && styles.picturePaper] },
        el(DiagramPicture, { url: item.diagramImageUrl, small: true })
      ),
      el(Text, { style: [styles.thumbCaption, active && styles.thumbCaptionActive], numberOfLines: 1 }, tidyName(item.diagramName))
    );
  }

  function renderDiagramHeader() {
    const many = diagrams.length > 1;
    return el(View, { style: styles.header },
      el(Pressable, { accessibilityRole: "button", onPress: goBack, style: styles.backButton },
        el(Icon, { name: "left", size: 18, color: IG.textSecondary }),
        el(Text, { style: styles.backText, numberOfLines: 1 }, car ? carName(car, true) : "Back")
      ),
      group ? el(Text, { style: styles.crumb, numberOfLines: 1 }, `${group.groupCode} ${tidyName(group.groupName)}`) : null,
      el(View, { style: styles.diagramTitleRow },
        el(Text, { style: styles.diagramTitle, numberOfLines: 2 },
          diagram ? tidyName(diagram.diagramName) : loading ? "Loading…" : "No diagram"),
        diagram ? el(Pill, { text: `${count(parts.length || diagram.partLines)} PARTS` }) : null
      ),
      el(ErrorBanner, { message: error, onRetry: group ? () => openGroup(car, group) : null }),
      many ? el(View, { style: styles.pager },
        el(Text, { style: styles.pagerText }, `${diagramIndex + 1} / ${diagrams.length}`),
        el(View, { style: styles.pagerButtons },
          el(IconButton, {
            name: "left", label: "Previous diagram", solid: true, disabled: diagramIndex <= 0,
            onPress: () => showDiagram(car, group, diagrams[diagramIndex - 1])
          }),
          el(IconButton, {
            name: "right", label: "Next diagram", solid: true, disabled: diagramIndex >= diagrams.length - 1,
            onPress: () => showDiagram(car, group, diagrams[diagramIndex + 1])
          })
        )
      ) : null,
      many ? el(FlatList, {
        ref: stripRef,
        data: diagrams,
        horizontal: true,
        keyExtractor: (item) => item.diagramCode,
        getItemLayout: (_data, index) => ({ length: THUMB_WIDTH + THUMB_GAP, offset: (THUMB_WIDTH + THUMB_GAP) * index, index }),
        renderItem: renderThumb,
        showsHorizontalScrollIndicator: false
      }) : null,
      diagram ? el(DiagramPicture, {
        url: diagram.diagramImageUrl,
        height: 230,
        tag: `DIAGRAM ${diagram.diagramCode}`,
        onPress: () => setZoomUrl(diagram.diagramImageUrl)
      }) : null
    );
  }

  function renderPart({ item }) {
    const selected = item.id === selectedPartId;
    const built = builtText(item.productionDate);
    const note = String(item.comment || "").trim();
    return el(Pressable, {
      accessibilityRole: "button",
      accessibilityLabel: `${tidyName(item.partName)}, part number ${item.partNumber}`,
      onPress: () => setSelectedPartId(selected ? null : item.id),
      style: [styles.partRow, selected && styles.partRowSelected]
    },
      el(Text, { style: [styles.partPos, selected && styles.partPosSelected] }, item.position || ""),
      el(View, { style: styles.rowBody },
        el(Text, { style: styles.partName }, tidyName(item.partName) || "—"),
        el(Text, { style: styles.partNumber, selectable: true }, item.partNumber),
        built ? el(Text, { style: styles.partBuilt }, built) : null,
        note ? el(Text, { style: styles.partNote, numberOfLines: selected ? 4 : 1 }, note) : null
      ),
      item.quantity ? el(Text, { style: styles.partQty }, `×${item.quantity}`) : null,
      selected ? el(IconButton, { name: "copy", label: "Copy part number", solid: true, color: IG.accent, onPress: () => copy(item.partNumber) }) : null
    );
  }

  function renderPartsEmpty() {
    if (!diagram && !loading) return null;
    return loading
      ? el(ActivityIndicator, { color: IG.accent, style: { marginTop: 24 } })
      : el(Text, { style: [styles.muted, { textAlign: "center", marginTop: 24 }] }, "No parts on this diagram.");
  }

  // ---------------------------------------------------------------- overlays
  function renderSheet() {
    const row = sheetRow;
    return el(BottomSheet, { visible: !!row, onClose: () => setSheetRow(null), title: row ? "Part number" : "" },
      row ? el(View, { style: styles.sheetBody },
        el(View, { style: styles.sheetNumberRow },
          el(Text, { style: styles.sheetNumber, selectable: true }, row.partNumber),
          el(IconButton, { name: "copy", label: "Copy part number", solid: true, onPress: () => copy(row.partNumber) })
        ),
        el(View, { style: styles.sheetNameRow },
          el(Text, { style: styles.sheetName }, row.name),
          row.note ? el(Pill, { text: row.note }) : null
        ),
        row.replacedBy ? el(View, { style: styles.sheetNote },
          el(Icon, { name: "swap", color: IG.warning }),
          el(Text, { style: styles.sheetNoteText }, "Replaced by ", el(Text, { style: styles.mono, selectable: true }, row.replacedBy))
        ) : null,
        row.newerNumberFor ? el(View, { style: styles.sheetNote },
          el(Icon, { name: "swap", color: IG.warning }),
          el(Text, { style: styles.sheetNoteText }, "Newer number for ", el(Text, { style: styles.mono, selectable: true }, row.newerNumberFor))
        ) : null,
        el(Text, { style: styles.eyebrow }, `ON ${row.cars.length} OF YOUR CAR${row.cars.length === 1 ? "" : "S"}`),
        el(View, null, row.cars.map((line) => el(Pressable, {
          key: line.usedCarId,
          accessibilityRole: "button",
          accessibilityLabel: `Open ${carName(line, false)} at this diagram`,
          onPress: () => openPlace(line),
          style: ({ pressed }) => [styles.sheetCar, pressed && styles.pressed]
        },
          el(Mark, { text: brandMark(line.brand), accent: true }),
          el(View, { style: styles.rowBody },
            el(Text, { style: styles.rowTitle, numberOfLines: 1 }, carName(line, false)),
            el(Text, { style: [styles.muted, { marginTop: 2 }], numberOfLines: 1 },
              `${line.modelYear ? `${line.modelYear} · ` : ""}UC-${line.usedCarId} · ${tidyName(line.diagramName)}${line.position ? `, item ${line.position}` : ""}`)
          ),
          line.quantity ? el(View, { style: styles.sheetQty },
            el(Text, { style: [styles.mono, { fontSize: 13 }] }, `×${line.quantity}`),
            el(Text, { style: [styles.eyebrow, { fontSize: 8.5, marginTop: 2 }] }, "PER CAR")
          ) : null,
          el(Icon, { name: "right", size: 15 })
        ))),
        row.diagramImageUrl ? el(DiagramPicture, {
          url: row.diagramImageUrl,
          height: 190,
          tag: row.diagramTag,
          onPress: () => setZoomUrl(row.diagramImageUrl)
        }) : null
      ) : null
    );
  }

  function renderZoom() {
    return el(Modal, { visible: !!zoomUrl, transparent: true, animationType: "fade", onRequestClose: () => setZoomUrl("") },
      el(Pressable, { style: styles.zoomBackdrop, onPress: () => setZoomUrl(""), accessibilityLabel: "Close enlarged diagram" },
        el(View, { style: styles.zoomPaper },
          el(ScrollView, {
            maximumZoomScale: 4,
            minimumZoomScale: 1,
            centerContent: true,
            contentContainerStyle: { flexGrow: 1 }
          }, zoomUrl ? el(Image, { source: { uri: zoomUrl }, resizeMode: "contain", style: styles.zoomImage }) : null)
        ),
        el(View, { style: styles.zoomClose },
          el(Icon, { name: "close", size: 16, color: IG.textPrimary }),
          el(Text, { style: styles.zoomCloseText }, "Close")
        )
      )
    );
  }

  let body;
  if (view === "car" && car) {
    body = el(FlatList, {
      key: "groups",
      data: groups,
      keyExtractor: (item) => item.groupCode,
      renderItem: renderGroup,
      ListHeaderComponent: renderCarHeader(),
      ListEmptyComponent: loading ? el(ActivityIndicator, { color: IG.accent, style: { marginTop: 24 } }) : null,
      contentContainerStyle: styles.listContent
    });
  } else if (view === "diagram" && car) {
    body = el(FlatList, {
      key: "parts",
      ref: partsListRef,
      data: parts,
      extraData: selectedPartId,
      keyExtractor: (item) => String(item.id),
      renderItem: renderPart,
      ListHeaderComponent: renderDiagramHeader(),
      ListEmptyComponent: renderPartsEmpty(),
      onScrollToIndexFailed: ({ index, averageItemLength }) => {
        partsListRef.current?.scrollToOffset({ offset: 520 + index * (averageItemLength || 64), animated: true });
      },
      contentContainerStyle: styles.listContent
    });
  } else if (isSearching) {
    body = el(View, { style: styles.listBody }, renderCarsTop(), el(FlatList, {
      key: "results",
      data: results,
      keyExtractor: (item) => item.partNumber,
      renderItem: renderResult,
      keyboardShouldPersistTaps: "handled",
      ListHeaderComponent: renderCarsHeader(),
      ListEmptyComponent: renderResultsEmpty(),
      contentContainerStyle: styles.listContent
    }));
  } else {
    body = el(View, { style: styles.listBody }, renderCarsTop(), el(FlatList, {
      key: "cars",
      data: cars,
      keyExtractor: (item) => String(item.usedCarId),
      renderItem: renderCar,
      keyboardShouldPersistTaps: "handled",
      ListHeaderComponent: renderCarsHeader(),
      ListFooterComponent: renderCarsFooter(),
      contentContainerStyle: styles.listContent
    }));
  }

  return el(View, { style: styles.screen },
    body,
    copied ? el(View, { style: styles.copied, pointerEvents: "none" },
      el(View, { style: styles.copiedPill }, el(Text, { style: styles.copiedText }, `Copied ${copied}`))
    ) : null,
    renderSheet(),
    renderZoom()
  );
}

module.exports = { PartsCatalogScreen };
