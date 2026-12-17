const React = require("react");
const { Pressable, ScrollView, Text, View } = require("react-native");
const AsyncStorage = require("@react-native-async-storage/async-storage").default;
const { buildStateEvent, carMatches, carTitle, eventTypes, partMatches, timelineRows, walkAroundPhotos } = require("../core/car-twin");
const { asRows, displayCurrencyContext, displayMoneyFromBase, shortDate } = require("../core/formatters");
const { EmptyState, Field, ListRow, Panel, PrimaryButton, ScreenHeader, ScreenScroll, StatusText } = require("../components/ui");
const { FilterChips, StatusPill } = require("../components/ui/index");
const { CarModelViewer } = require("../components/cars/car-model-viewer");
const { WalkAroundViewer } = require("../components/cars/walk-around-viewer");
const { MoreParts } = require("../components/parts/more-parts");
const { useTheme } = require("../theme/theme-context");

const { useCallback, useEffect, useMemo, useRef, useState } = React;
const el = React.createElement;
const selectedCarStorageKey = "spareparts.mobile.carTwin.selectedCarId";
const rowsPerPage = 30;
const emptyEvent = { eventType: eventTypes[0].value, mileage: "", condition: "", location: "", note: "" };

function Detail({ label, value }) {
  const { styles, t } = useTheme();
  return el(View, { style: styles.compatMetric },
    el(Text, { style: styles.compatMetricLabel }, label),
    el(Text, { style: styles.compatMetricValue }, value || t("carTwin.notRecorded", "Not recorded"))
  );
}

function VehicleCard({ twin, photos, displayMoney }) {
  const { styles, t } = useTheme();
  const { car, parts, wholesaleSale } = twin;
  const [label, tone] = wholesaleSale
    ? [t("carTwin.soldVehicle", "Sold"), "good"]
    : car.isReceived
      ? [t("carTwin.inStock", "In stock"), "accent"]
      : [t("carTwin.inTransit", "In transit"), "warn"];

  return el(Panel, { title: carTitle(car) },
    el(StatusPill, { label, tone, style: { alignSelf: "flex-start" } }),
    photos
      ? el(WalkAroundViewer, { photos })
      : el(EmptyState, { text: t("carTwin.loadingPhotos", "Loading photos...") }),
    el(CarModelViewer, { parts }),
    el(View, { style: styles.compatMetricGrid },
      el(Detail, { label: t("carTwin.purchasePrice", "Purchase price"), value: displayMoney(car.priceBase) }),
      el(Detail, { label: t("carTwin.location", "Location"), value: car.location }),
      el(Detail, { label: t("carTwin.images", "Images on file"), value: String(twin.imageCount || 0) }),
      el(Detail, { label: t("carTwin.partsRemoved", "Parts removed"), value: parts.length.toLocaleString() }),
      wholesaleSale && el(Detail, { label: t("carTwin.buyer", "Wholesale buyer"), value: wholesaleSale.buyerName }),
      wholesaleSale && el(Detail, { label: t("carTwin.saleDate", "Sale date"), value: shortDate(wholesaleSale.saleDate) }),
      wholesaleSale && el(Detail, { label: t("carTwin.salePrice", "Sale price"), value: displayMoney(wholesaleSale.salePriceBase) })
    )
  );
}

function VehicleParts({ parts, displayMoney }) {
  const { t } = useTheme();
  const [search, setSearch] = useState("");
  const [shown, setShown] = useState(rowsPerPage);
  const visible = useMemo(() => {
    const query = search.trim().toLowerCase();
    return query ? parts.filter((part) => partMatches(part, query)) : parts;
  }, [parts, search]);

  return el(Panel, { title: t("carTwin.parts", "Parts on this vehicle") },
    parts.length > rowsPerPage && el(Field, {
      label: t("carTwin.searchParts", "Search these parts"),
      value: search,
      onChangeText: (value) => {
        setSearch(value);
        setShown(rowsPerPage);
      },
      placeholder: t("carTwin.partPlaceholder", "Part name, code, OEM")
    }),
    visible.slice(0, shown).map((part) => el(ListRow, {
      key: String(part.partId),
      title: part.name,
      subtitle: part.internalCode,
      value: part.isSold
        ? t("carTwin.soldFor", "Sold for {amount}", { amount: displayMoney(part.soldAmountBase) })
        : t("carTwin.left", "{count} left - {condition}", { count: part.remainingQuantity, condition: part.condition })
    })),
    visible.length === 0 && el(EmptyState, {
      text: parts.length === 0
        ? t("carTwin.noParts", "No parts have been listed from this vehicle yet.")
        : t("carTwin.noPartMatch", "No parts match this search.")
    }),
    el(MoreParts, { shown, total: visible.length, onMore: () => setShown((current) => current + rowsPerPage) })
  );
}

function VehicleTimeline({ events, displayMoney }) {
  const { styles, t } = useTheme();
  const [shown, setShown] = useState(rowsPerPage);
  const rows = useMemo(() => timelineRows(events), [events]);

  return el(Panel, { title: t("carTwin.timeline", "Timeline") },
    rows.slice(0, shown).map((row) => el(View, { key: row.key, style: { gap: 4 } },
      el(View, { style: { flexDirection: "row", alignItems: "center", flexWrap: "wrap", gap: 8 } },
        el(StatusPill, { label: shortDate(row.occurredAt), tone: row.tone }),
        row.isManual && el(Text, { style: styles.compatMetricLabel }, t("carTwin.manual", "Manual"))
      ),
      el(ListRow, {
        title: row.title,
        subtitle: row.count > 1
          ? t("carTwin.partsListed", "{count} parts listed", { count: row.count.toLocaleString() })
          : row.description,
        value: row.amountBase === null || row.amountBase === undefined ? "" : displayMoney(row.amountBase)
      })
    )),
    rows.length === 0 && el(EmptyState, { text: t("carTwin.noEvents", "No timeline events recorded yet.") }),
    el(MoreParts, { shown, total: rows.length, onMore: () => setShown((current) => current + rowsPerPage) })
  );
}

function StateEventForm({ api, carId, onSaved }) {
  const { styles, t } = useTheme();
  const [form, setForm] = useState(emptyEvent);
  const [status, setStatus] = useState("");
  const [isSaving, setIsSaving] = useState(false);
  const field = (key) => ({
    value: form[key],
    onChangeText: (value) => {
      setStatus("");
      setForm((current) => ({ ...current, [key]: value }));
    }
  });

  const save = async () => {
    const request = buildStateEvent(form);
    if (!request) {
      setStatus(t("carTwin.badMileage", "Enter the mileage as a whole number."));
      return;
    }

    setIsSaving(true);
    setStatus(t("carTwin.saving", "Recording state event..."));
    try {
      await api.post(`/api/usedcars/${carId}/state-events`, request);
      setForm(emptyEvent);
      setStatus(t("carTwin.saved", "State event recorded."));
      onSaved();
    } catch (error) {
      setStatus(error.message || t("carTwin.saveError", "Could not record the state event."));
    } finally {
      setIsSaving(false);
    }
  };

  return el(Panel, { title: t("carTwin.record", "Record a state event") },
    el(Text, { style: styles.fieldLabel }, t("carTwin.eventType", "Event type")),
    el(FilterChips, {
      options: eventTypes.map((type) => ({ value: type.value, label: t(`carTwin.eventTypes.${type.value}`, type.label) })),
      value: form.eventType,
      onChange: (eventType) => setForm((current) => ({ ...current, eventType }))
    }),
    el(Field, { label: t("carTwin.mileage", "Mileage (km)"), keyboardType: "number-pad", ...field("mileage") }),
    el(Field, { label: t("carTwin.condition", "Condition"), ...field("condition") }),
    el(Field, { label: t("carTwin.location", "Location"), ...field("location") }),
    el(Field, { label: t("carTwin.note", "Note"), ...field("note") }),
    el(PrimaryButton, {
      title: isSaving ? t("carTwin.savingShort", "Saving...") : t("carTwin.add", "Add event"),
      onPress: save,
      disabled: isSaving
    }),
    el(StatusText, { value: status })
  );
}

function CarTwinScreen({ api }) {
  const { styles, t } = useTheme();
  const [cars, setCars] = useState([]);
  const [appConstants, setAppConstants] = useState([]);
  const [currencyRates, setCurrencyRates] = useState([]);
  const [search, setSearch] = useState("");
  const [selectedId, setSelectedId] = useState("");
  const [twin, setTwin] = useState(null);
  const [photos, setPhotos] = useState(null);
  const [status, setStatus] = useState("");
  const [isLoading, setIsLoading] = useState(false);
  const latestCarId = useRef("");

  const loadTwin = useCallback(async (carId) => {
    try {
      const next = await api.get(`/api/usedcars/${carId}/twin`);
      if (latestCarId.current === carId) setTwin(next);
    } catch (error) {
      if (latestCarId.current === carId) setStatus(error.message || t("carTwin.twinError", "Could not load this vehicle's digital twin."));
    }
  }, [api, t]);

  const openCar = useCallback((carId) => {
    latestCarId.current = carId;
    setSelectedId(carId);
    setTwin(null);
    setPhotos(null);
    if (!carId) return;

    loadTwin(carId);
    api.get(`/api/usedcars/${carId}/images`)
      .then((images) => { if (latestCarId.current === carId) setPhotos(walkAroundPhotos(asRows(images))); })
      .catch(() => { if (latestCarId.current === carId) setPhotos([]); });
  }, [api, loadTwin]);

  const load = useCallback(async () => {
    setIsLoading(true);
    setStatus(t("carTwin.loading", "Loading vehicles..."));
    try {
      const [nextCars, rates, constants, savedId] = await Promise.all([
        api.get("/api/usedcars"),
        api.get("/api/currencies").catch(() => []),
        api.get("/api/appconstants").catch(() => []),
        AsyncStorage.getItem(selectedCarStorageKey).catch(() => null)
      ]);
      const rows = asRows(nextCars);
      const wantedId = latestCarId.current || savedId;
      const car = rows.find((row) => String(row.id) === wantedId) || rows[0];
      setCars(rows);
      setCurrencyRates(asRows(rates));
      setAppConstants(asRows(constants));
      setStatus(t("carTwin.loaded", "Choose a vehicle to inspect its digital twin."));
      openCar(car ? String(car.id) : "");
    } catch (error) {
      setStatus(error.message || t("carTwin.loadError", "Could not load the vehicle list."));
    } finally {
      setIsLoading(false);
    }
  }, [api, openCar, t]);

  useEffect(() => {
    load();
    return () => { latestCarId.current = ""; };
  }, [load]);

  const visibleCars = useMemo(() => {
    const query = search.trim().toLowerCase();
    return query ? cars.filter((car) => carMatches(car, query)) : cars;
  }, [cars, search]);

  const displayMoney = useMemo(() => {
    const car = twin && twin.car;
    const context = displayCurrencyContext({
      constants: appConstants,
      rates: currencyRates,
      baseCurrencyCode: car && car.baseCurrencyCode,
      counterCurrencyCode: car && car.counterCurrencyCode
    });
    return (value) => displayMoneyFromBase(value, context);
  }, [appConstants, currencyRates, twin]);

  const chooseCar = useCallback((car) => {
    const carId = String(car.id);
    AsyncStorage.setItem(selectedCarStorageKey, carId).catch(() => {});
    setStatus(t("carTwin.selected", "{car} selected.", { car: carTitle(car) }));
    openCar(carId);
  }, [openCar, t]);

  return el(ScreenScroll, null,
    el(ScreenHeader, {
      title: t("screens.car-twin", "Vehicle Digital Twin"),
      actionTitle: t("common.refresh", "Refresh"),
      onAction: load,
      loading: isLoading
    }),
    el(StatusText, { value: status }),
    el(Field, {
      label: t("carTwin.choose", "Choose a vehicle"),
      value: search,
      onChangeText: setSearch,
      placeholder: t("carTwin.searchPlaceholder", "Search vehicle, barcode, location")
    }),
    el(View, { style: styles.screenListFrame },
      el(ScrollView, {
        nestedScrollEnabled: true,
        showsVerticalScrollIndicator: true,
        contentContainerStyle: styles.screenListContent
      },
        visibleCars.map((car) => el(Pressable, {
          key: String(car.id),
          style: [styles.compatPartRow, { paddingHorizontal: 10 }, String(car.id) === selectedId && styles.compatPartRowActive],
          onPress: () => chooseCar(car)
        },
          el(ListRow, {
            title: carTitle(car),
            subtitle: `${car.barcode || `#${car.id}`} / ${car.isWholesaleSold
              ? t("carTwin.soldWholesale", "Sold wholesale")
              : car.location || t("carTwin.noLocation", "Location not recorded")}`
          })
        )),
        visibleCars.length === 0 && !isLoading && el(EmptyState, { text: t("carTwin.noCars", "No vehicles match this search.") })
      )
    ),
    twin
      ? el(React.Fragment, { key: selectedId },
        el(VehicleCard, { twin, photos, displayMoney }),
        el(VehicleParts, { parts: twin.parts, displayMoney }),
        el(VehicleTimeline, { events: twin.timeline, displayMoney }),
        el(StateEventForm, { api, carId: selectedId, onSaved: () => loadTwin(selectedId) })
      )
      : selectedId && el(EmptyState, { text: t("carTwin.loadingTwin", "Loading digital twin...") })
  );
}

module.exports = { CarTwinScreen };
