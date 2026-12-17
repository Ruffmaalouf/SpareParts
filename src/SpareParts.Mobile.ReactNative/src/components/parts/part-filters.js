const React = require("react");
const { Pressable, ScrollView, Text, TextInput, View } = require("react-native");
const { CONDITIONS, EMPTY_FILTERS, focusAction } = require("../../core/part-search-text");
const { useTheme } = require("../../theme/theme-context");
const { CarbonBackground } = require("./carbon-background");
const { PartChip } = require("./part-chip");
const { PartIcon } = require("./part-icon");
const { SlantButton } = require("./slant-button");
const { C, s } = require("./parts-style");

const { useEffect, useState } = React;
const el = React.createElement;

const STATUSES = [
  { value: "", key: "all", label: "All", total: "total" },
  { value: "available", key: "available", label: "Available", total: "available" },
  { value: "reserved", key: "reserved", label: "Reserved", total: "reserved" },
  { value: "sold", key: "sold", label: "Sold" },
  { value: "lowstock", key: "lowStock", label: "Low stock", total: "lowStock" },
  { value: "demand", key: "demand", label: "Demand", total: "demand" },
  { value: "action", key: "action", label: "Action", total: "action" }
];

// Stock counts, filters and today's focus. The counts come from the server, so the phone never loads every part.
function PartFilters({ api, filters, onApply, onBack, onOpenPart }) {
  const { t } = useTheme();
  const [draft, setDraft] = useState(filters);
  const [summary, setSummary] = useState(null);
  const [error, setError] = useState("");
  const change = (changes) => setDraft((current) => ({ ...current, ...changes }));

  useEffect(() => {
    let isOpen = true;
    api.get("/api/parts/summary")
      .then((next) => { if (isOpen) setSummary(next); })
      .catch((failure) => { if (isOpen) setError(failure.message || t("parts.summaryError", "Could not load the stock counts.")); });
    return () => { isOpen = false; };
  }, [api, t]);

  const priceField = (key, label) => el(View, { style: s.grow },
    el(Text, { style: s.label }, label),
    el(TextInput, {
      style: s.input,
      accessibilityLabel: label,
      value: draft[key],
      keyboardType: "decimal-pad",
      maxLength: 10,
      onChangeText: (text) => change({ [key]: text.replace(/[^\d.]/g, "") })
    })
  );

  return el(View, { style: s.layer },
    el(CarbonBackground),
    el(View, { style: s.backRow },
      el(Pressable, { accessibilityRole: "button", accessibilityLabel: t("parts.backToParts", "Back to parts"), style: ({ pressed }) => [s.back, pressed && s.pressed], onPress: onBack },
        el(PartIcon, { name: "left", size: 24 }),
        el(Text, { style: s.backText }, t("parts.filter", "Filter"))
      )
    ),
    el(ScrollView, { contentContainerStyle: s.body, keyboardShouldPersistTaps: "handled" },
      el(View, { style: [s.panel, s.pad] },
        el(Text, { style: s.heading }, t("parts.inventory", "Inventory")),
        el(View, { style: s.wrap },
          STATUSES.map((item) => el(PartChip, {
            key: item.key,
            label: t(`parts.status.${item.key}`, item.label),
            total: summary && item.total ? summary[item.total] : undefined,
            active: draft.status === item.value,
            onPress: () => change({ status: item.value })
          }))
        ),
        Boolean(error) && el(Text, { style: s.caption }, error)
      ),
      el(View, { style: [s.panel, s.pad] },
        el(Text, { style: s.heading }, t("parts.condition", "Condition")),
        el(View, { style: s.wrap },
          [{ value: "", label: "All" }, ...CONDITIONS].map((item) => el(PartChip, {
            key: item.label,
            label: t(`parts.conditions.${item.label.toLowerCase()}`, item.label),
            active: String(draft.condition) === String(item.value),
            onPress: () => change({ condition: item.value })
          }))
        ),
        el(View, { style: s.columns },
          priceField("minPrice", t("parts.minPrice", "Min price")),
          priceField("maxPrice", t("parts.maxPrice", "Max price"))
        )
      ),
      el(View, { style: s.columns },
        el(SlantButton, { grow: true, title: t("parts.clearFilters", "Clear filters"), onPress: () => onApply(EMPTY_FILTERS) }),
        el(SlantButton, { grow: true, tone: "red", title: t("parts.showParts", "Show parts"), onPress: () => onApply(draft) })
      ),
      el(View, { style: s.panel },
        el(View, { style: s.pad }, el(Text, { style: s.heading }, t("parts.todayFocus", "Today Focus"))),
        summary && summary.focus.map((part) => el(Pressable, {
          key: String(part.id),
          accessibilityRole: "button",
          style: ({ pressed }) => [s.focusRow, pressed && s.rowPressed],
          onPress: () => onOpenPart(part)
        },
          el(View, { style: s.grow },
            el(Text, { style: s.rowName, numberOfLines: 1 }, part.shortName || part.name),
            el(Text, { style: s.caption, numberOfLines: 1 }, [part.carName, part.oemNumber].filter(Boolean).join(" · "))
          ),
          el(Text, { style: s.link }, focusAction(part)),
          el(PartIcon, { name: "right", size: 18, color: C.faint })
        )),
        summary && summary.focus.length === 0 && el(Text, { style: [s.caption, s.focusNote] }, t("parts.noFocus", "No demand, reorder, or margin actions right now.")),
        !summary && !error && el(Text, { style: [s.caption, s.focusNote] }, t("common.loading", "Loading"))
      )
    )
  );
}

module.exports = { PartFilters };
