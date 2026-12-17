const React = require("react");
const { ActivityIndicator, BackHandler, FlatList, Image, Keyboard, Pressable, ScrollView, Text, TextInput, View } = require("react-native");
const { CarbonBackground } = require("../components/parts/carbon-background");
const { PartChip } = require("../components/parts/part-chip");
const { PartDetail } = require("../components/parts/part-detail");
const { PartFilters } = require("../components/parts/part-filters");
const { PartIcon } = require("../components/parts/part-icon");
const { PartRow } = require("../components/parts/part-row");
const { SlantButton } = require("../components/parts/slant-button");
const { usePartSearch } = require("../components/parts/use-part-search");
const { C, s } = require("../components/parts/parts-style");
const { EMPTY_FILTERS, activeFilterCount, count, shortBrand } = require("../core/part-search-text");
const { useTheme } = require("../theme/theme-context");
const { MechanicModeScreen } = require("./mechanic-mode-screen");

const { useCallback, useEffect, useMemo, useRef, useState } = React;
const el = React.createElement;
const logo = require("../../assets/images/m3louf-logo.png");
const keyOf = (part) => String(part.id);

function IconButton({ icon, label, size, color, style, onPress, children }) {
  return el(Pressable, {
    accessibilityRole: "button",
    accessibilityLabel: label,
    style: ({ pressed }) => [style || s.iconButton, pressed && s.pressed],
    onPress
  }, el(PartIcon, { name: icon, size: size || 24, color }), children);
}

// The Parts tab: find any part by name, number or barcode, see its car, stock and price, set a missing
// price, tell a customer, or go on to Mechanic Mode (reserve, photo, request) with the part chosen.
function PartsScreen({ api, onMenuPress }) {
  const { t } = useTheme();
  const [query, setQuery] = useState("");
  const [brand, setBrand] = useState("");
  const [filters, setFilters] = useState(EMPTY_FILTERS);
  const [openPart, setOpenPart] = useState(null);
  const [isFiltering, setIsFiltering] = useState(false);
  const [mechanic, setMechanic] = useState(null);
  const [recipient, setRecipient] = useState({ name: "", phone: "" });
  const [note, setNote] = useState("");
  const box = useRef(null);
  const search = useMemo(() => ({ q: query.trim(), brand, ...filters }), [brand, filters, query]);
  const { result, isSearching, error, settle, showMore, refresh, updateItem } = usePartSearch(api, search);
  const { items, totalCount, allCount, brands } = result;
  const filterCount = activeFilterCount(filters);
  const hasMore = items.length < totalCount;

  const changeQuery = useCallback((text) => {
    setQuery(text);
    setNote("");
  }, []);

  // Reserving changes the stock, so the list is asked for again on the way back.
  const closeMechanic = useCallback(() => {
    setMechanic(null);
    setOpenPart(null);
    refresh();
  }, [refresh]);

  // Android's back button steps back one level before it leaves the app.
  useEffect(() => {
    const subscription = BackHandler.addEventListener("hardwareBackPress", () => {
      if (mechanic) closeMechanic();
      else if (openPart) setOpenPart(null);
      else if (isFiltering) setIsFiltering(false);
      else return false;
      return true;
    });
    return () => subscription.remove();
  }, [closeMechanic, isFiltering, mechanic, openPart]);

  const open = useCallback((part) => {
    Keyboard.dismiss();
    setOpenPart(part);
  }, []);

  const submit = useCallback(async () => {
    const list = (await settle()) || result;
    if (query.trim() && list.totalCount === 1) open(list.items[0]);
  }, [open, query, result, settle]);

  const scan = useCallback(() => {
    setQuery("");
    setNote(t("parts.scanReady", "Ready. Scan with a barcode scanner, or type the code."));
    if (box.current) box.current.focus();
  }, [t]);

  const openFilters = useCallback(() => {
    Keyboard.dismiss();
    setIsFiltering(true);
  }, []);

  const applyFilters = useCallback((next) => {
    setFilters(next);
    setIsFiltering(false);
  }, []);

  const clearFilters = useCallback(() => {
    setFilters(EMPTY_FILTERS);
    setBrand("");
  }, []);

  const priceSaved = useCallback((id, salePrice) => {
    updateItem(id, { salePrice });
    setOpenPart((current) => (current && current.id === id ? { ...current, salePrice } : current));
  }, [updateItem]);

  const renderRow = useCallback(({ item }) => el(PartRow, { part: item, query, onOpen: open }), [open, query]);

  if (mechanic) {
    return el(MechanicModeScreen, { api, initialPart: mechanic.part, initialText: mechanic.text, onBack: closeMechanic });
  }

  let empty;
  if (error) {
    empty = el(View, { style: s.empty },
      el(Text, { style: s.emptyTitle }, error),
      el(SlantButton, { small: true, title: t("parts.tryAgain", "Try again"), onPress: refresh })
    );
  } else if (isSearching) {
    empty = el(View, { style: s.empty }, el(ActivityIndicator, { color: C.red2 }));
  } else {
    empty = el(View, { style: s.empty },
      el(Text, { style: s.emptyTitle }, t("parts.noParts", "No parts found")),
      el(Text, { style: s.emptyText }, t("parts.checkSpelling", "Check the spelling, or try the part number.")),
      (filterCount > 0 || Boolean(brand)) && el(SlantButton, { small: true, title: t("parts.clearFilters", "Clear filters"), onPress: clearFilters }),
      Boolean(query.trim()) && el(SlantButton, { small: true, tone: "red", title: t("parts.requestIt", "Request it for a customer"), onPress: () => setMechanic({ part: null, text: query.trim() }) })
    );
  }

  return el(View, { style: s.screen },
    el(CarbonBackground),
    el(View, { style: s.head },
      onMenuPress && el(IconButton, { icon: "menu", label: t("nav.openMenu", "Open menu"), onPress: onMenuPress }),
      el(Image, { source: logo, style: s.logo, resizeMode: "contain", accessibilityLabel: "M3LOUF German Auto Parts" }),
      el(View, { style: s.grow }),
      el(Text, { style: s.headTitle, accessibilityRole: "header" }, t("parts.title", "Parts").toUpperCase()),
      el(IconButton, { icon: "wrench", size: 22, color: C.soft, label: t("mechanic.title", "Mechanic Mode"), onPress: () => setMechanic({ part: null, text: "" }) })
    ),
    el(View, { style: s.box },
      el(PartIcon, { name: "search", size: 22, color: C.red2 }),
      el(TextInput, {
        ref: box,
        style: s.boxInput,
        value: query,
        onChangeText: changeQuery,
        onSubmitEditing: submit,
        blurOnSubmit: false,
        maxLength: 100,
        autoCapitalize: "none",
        autoCorrect: false,
        returnKeyType: "search",
        selectionColor: C.red2,
        accessibilityLabel: t("parts.searchParts", "Search parts"),
        placeholder: t("parts.searchPlaceholder", "Part name or number…"),
        placeholderTextColor: "#7d8087"
      }),
      isSearching && items.length > 0 && el(ActivityIndicator, { color: C.red2, size: "small" }),
      Boolean(query) && el(Pressable, { accessibilityRole: "button", accessibilityLabel: t("parts.clearSearch", "Clear search"), hitSlop: 10, onPress: () => changeQuery("") },
        el(PartIcon, { name: "close", size: 22, color: C.mute })
      ),
      el(IconButton, { icon: "scan", color: "#dfe2e5", style: s.scan, label: t("parts.scanBarcode", "Scan a barcode"), onPress: scan })
    ),
    el(View, { style: s.rail },
      el(ScrollView, { horizontal: true, style: s.grow, showsHorizontalScrollIndicator: false, keyboardShouldPersistTaps: "handled", contentContainerStyle: s.railContent },
        el(PartChip, { label: t("parts.allCars", "All cars"), total: allCount, active: !brand, onPress: () => setBrand("") }),
        brands.filter((item) => item.name).map((item) => el(PartChip, {
          key: item.name,
          label: shortBrand(item.name),
          total: item.count,
          active: brand === item.name,
          onPress: () => setBrand(brand === item.name ? "" : item.name)
        }))
      ),
      el(IconButton, { icon: "filter", size: 22, color: filterCount ? C.red2 : "#dfe2e5", style: s.filterButton, label: t("parts.filter", "Filter"), onPress: openFilters },
        filterCount > 0 && el(View, { style: s.filterCount }, el(Text, { style: s.filterCountText }, String(filterCount)))
      )
    ),
    Boolean(note) && el(Text, { style: s.note, accessibilityLiveRegion: "polite" }, note),
    el(View, { style: s.list },
      el(FlatList, {
        data: error ? [] : items,
        keyExtractor: keyOf,
        renderItem: renderRow,
        keyboardDismissMode: "on-drag",
        keyboardShouldPersistTaps: "handled",
        initialNumToRender: 12,
        onEndReached: hasMore && !error ? showMore : undefined,
        onEndReachedThreshold: 0.6,
        ListEmptyComponent: empty,
        ListFooterComponent: items.length > 0 && !error
          ? el(View, { style: s.foot },
            el(Text, { style: s.footText }, t("parts.shown", "{shown} of {total} shown", { shown: count(items.length), total: count(totalCount) })),
            hasMore && el(SlantButton, { small: true, title: t("parts.showMore", "Show more"), disabled: isSearching, onPress: showMore })
          )
          : null
      })
    ),
    isFiltering && el(PartFilters, { api, filters, onApply: applyFilters, onBack: () => setIsFiltering(false), onOpenPart: open }),
    openPart && el(PartDetail, {
      key: String(openPart.id),
      api,
      part: openPart,
      recipient,
      onRecipient: setRecipient,
      onBack: () => setOpenPart(null),
      onPriceSaved: priceSaved,
      onMechanic: (part) => setMechanic({ part, text: "" })
    })
  );
}

module.exports = { PartsScreen };
