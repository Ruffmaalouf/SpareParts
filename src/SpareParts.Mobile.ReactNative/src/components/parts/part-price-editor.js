const React = require("react");
const { Text, TextInput, View } = require("react-native");
const { currencyMark, toNumber } = require("../../core/part-search-text");
const { useTheme } = require("../../theme/theme-context");
const { SlantButton } = require("./slant-button");
const { C, s } = require("./parts-style");

const { useState } = React;
const el = React.createElement;

function PartPriceEditor({ part, isSaving, onSave, autoFocus }) {
  const { t } = useTheme();
  const [value, setValue] = useState(Number(part.salePrice || 0) > 0 ? String(part.salePrice) : "");
  const price = toNumber(value);
  const save = () => { if (price > 0 && !isSaving) onSave(price); };

  return el(View, { style: s.priceEdit },
    el(Text, { style: [s.price, s.gold] }, currencyMark(part.currency)),
    el(TextInput, {
      accessibilityLabel: t("parts.price", "Price"),
      autoFocus,
      style: [s.input, s.priceInput],
      value,
      maxLength: 12,
      keyboardType: "decimal-pad",
      returnKeyType: "done",
      selectTextOnFocus: true,
      placeholder: "0",
      placeholderTextColor: C.faint,
      onChangeText: (text) => setValue(text.replace(/[^\d.,]/g, "")),
      onSubmitEditing: save
    }),
    el(SlantButton, { title: isSaving ? "…" : t("parts.savePrice", "Save price"), tone: "red", disabled: isSaving || price <= 0, onPress: save })
  );
}

module.exports = { PartPriceEditor };
