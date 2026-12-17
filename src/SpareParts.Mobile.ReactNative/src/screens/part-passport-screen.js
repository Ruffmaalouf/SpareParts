const React = require("react");
const { Linking, Pressable, ScrollView, Share, Text, View } = require("react-native");
const AsyncStorage = require("@react-native-async-storage/async-storage").default;
const { asRows } = require("../core/formatters");
const { donorSource, isPassportPublic, passportUrl, shelfLocation } = require("../core/part-passport-link");
const { conditionLabel } = require("../core/part-search-text");
const { EmptyState, Field, ListRow, Panel, PrimaryButton, ScreenHeader, ScreenScroll, SecondaryButton, StatusText } = require("../components/ui");
const { MoreParts } = require("../components/parts/more-parts");
const { firstPart, partsById } = require("../components/parts/part-lookup");
const { usePartSearch } = require("../components/parts/use-part-search");
const { useTheme } = require("../theme/theme-context");

const { useCallback, useEffect, useMemo, useState } = React;
const el = React.createElement;
const selectedPartStorageKey = "spareparts.mobile.partPassport.selectedPartId";
const partsPerPage = 100;

function partTitle(part) {
  return part.name || part.internalCode || `Part #${part.id}`;
}

function partSubtitle(part, t) {
  return `${part.internalCode || `#${part.id}`} / ${part.oemNumber ? `OEM ${part.oemNumber}` : t("partPassport.noOem", "OEM not recorded")}`;
}

function Detail({ label, value }) {
  const { styles, t } = useTheme();
  return el(View, { style: styles.compatMetric },
    el(Text, { style: styles.compatMetricLabel }, label),
    el(Text, { style: styles.compatMetricValue, selectable: true }, value || t("partPassport.notRecorded", "Not recorded"))
  );
}

function PassportCard({ part, car }) {
  const { styles, t } = useTheme();
  const [problem, setProblem] = useState("");
  const url = passportUrl(part, car);
  const message = `Part Passport: ${partTitle(part)}\n${url}`;

  const share = useCallback(async () => {
    setProblem("");
    try {
      await Share.share({ message });
    } catch {
      setProblem(t("partPassport.shareError", "Could not open the share sheet. Hold the link to copy it."));
    }
  }, [message, t]);

  const openLink = useCallback(async (target, errorText) => {
    setProblem("");
    try {
      await Linking.openURL(target);
    } catch {
      setProblem(errorText);
    }
  }, []);

  return el(Panel, { title: t("partPassport.draft", "Public card draft") },
    el(Text, { style: styles.listRowTitle }, partTitle(part)),
    el(View, { style: styles.compatMetricGrid },
      el(Detail, { label: t("partPassport.oem", "OEM number"), value: part.oemNumber }),
      el(Detail, { label: t("partPassport.donor", "Donor source"), value: donorSource(part, car) }),
      el(Detail, { label: t("partPassport.condition", "Condition"), value: conditionLabel(part) }),
      el(Detail, { label: t("partPassport.shelf", "Shelf location"), value: shelfLocation(car) })
    ),
    el(ListRow, {
      title: t("partPassport.fitmentPending", "Fitment confidence pending"),
      subtitle: t("partPassport.fitmentHint", "Confirm chassis fitment and inspection photos before sending the link.")
    }),
    el(Text, { style: styles.fieldLabel }, t("partPassport.url", "Public passport URL")),
    el(Text, { style: styles.listRowSubtitle, selectable: true }, url),
    !isPassportPublic && el(StatusText, {
      value: t("partPassport.localLink", "The website is not online yet, so customers cannot open this link.")
    }),
    el(View, { style: styles.inlineButtons },
      el(PrimaryButton, { title: t("partPassport.share", "Share passport link"), onPress: share, compact: true }),
      el(SecondaryButton, {
        title: t("partPassport.open", "Open public card"),
        onPress: () => openLink(url, t("partPassport.openError", "Could not open the public card."))
      }),
      el(SecondaryButton, {
        title: t("partPassport.whatsapp", "Prepare WhatsApp"),
        onPress: () => openLink(`https://wa.me/?text=${encodeURIComponent(message)}`, t("parts.whatsappError", "Could not open WhatsApp."))
      })
    ),
    el(StatusText, { value: problem })
  );
}

function PartPassportScreen({ api }) {
  const { styles, t } = useTheme();
  const [cars, setCars] = useState([]);
  const [search, setSearch] = useState("");
  const [selectedPart, setSelectedPart] = useState(null);
  const [status, setStatus] = useState("");
  const [isLoading, setIsLoading] = useState(false);

  const partFilters = useMemo(() => ({ q: search.trim().slice(0, 100) }), [search]);
  const { result, isSearching, error: searchError, showMore, refresh } = usePartSearch(api, partFilters, { pageSize: partsPerPage });
  const selectedCar = useMemo(
    () => (selectedPart && cars.find((car) => car.id === selectedPart.usedCarId)) || null,
    [cars, selectedPart]
  );

  const load = useCallback(async () => {
    setIsLoading(true);
    setStatus(t("partPassport.loading", "Loading passport workspace..."));
    try {
      const savedId = await AsyncStorage.getItem(selectedPartStorageKey).catch(() => null);
      const [savedParts, nextCars] = await Promise.all([
        partsById(api, [savedId]),
        api.get("/api/usedcars").catch(() => [])
      ]);
      const nextPart = savedParts[0] || await firstPart(api);
      setCars(asRows(nextCars));
      setSelectedPart(nextPart);
      setStatus(t("partPassport.loaded", "Choose a part, review its passport draft, then share or open the public link."));
    } catch (error) {
      setSelectedPart(null);
      setStatus(error.message || t("partPassport.loadError", "Could not load passport workspace."));
    } finally {
      setIsLoading(false);
    }
  }, [api, t]);

  useEffect(() => { load(); }, [load]);

  const reload = useCallback(() => {
    load();
    refresh();
  }, [load, refresh]);

  const choosePart = useCallback((part) => {
    setSelectedPart(part);
    AsyncStorage.setItem(selectedPartStorageKey, String(part.id)).catch(() => {});
    setStatus(t("partPassport.selected", "{part} selected. Review the draft before sending it.", { part: partTitle(part) }));
  }, [t]);

  return el(ScreenScroll, null,
    el(ScreenHeader, {
      title: t("screens.part-passport", "Part Passport"),
      actionTitle: t("common.refresh", "Refresh"),
      onAction: reload,
      loading: isLoading
    }),
    el(StatusText, { value: searchError || status }),
    el(Field, {
      label: t("partPassport.choose", "Choose a part"),
      value: search,
      onChangeText: setSearch,
      placeholder: t("partPassport.searchPlaceholder", "Search code, part name, OEM, barcode")
    }),
    el(View, { style: styles.screenListFrame },
      el(ScrollView, {
        nestedScrollEnabled: true,
        showsVerticalScrollIndicator: true,
        contentContainerStyle: styles.screenListContent
      },
        result.items.map((part) => el(Pressable, {
          key: String(part.id),
          style: [styles.compatPartRow, { paddingHorizontal: 10 }, selectedPart && part.id === selectedPart.id && styles.compatPartRowActive],
          onPress: () => choosePart(part)
        },
          el(ListRow, { title: partTitle(part), subtitle: partSubtitle(part, t) })
        )),
        result.items.length === 0 && el(EmptyState, {
          text: isSearching ? t("partPassport.searching", "Searching parts...") : t("partPassport.noParts", "No parts match this search.")
        }),
        el(MoreParts, { shown: result.items.length, total: result.totalCount, onMore: showMore })
      )
    ),
    selectedPart
      ? el(PassportCard, { key: String(selectedPart.id), part: selectedPart, car: selectedCar })
      : !isLoading && el(EmptyState, { text: t("partPassport.none", "Choose an inventory part to prepare its passport.") })
  );
}

module.exports = { PartPassportScreen };
