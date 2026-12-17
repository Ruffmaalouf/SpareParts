const React = require("react");
const { Pressable, Text } = require("react-native");
const { count } = require("../../core/part-search-text");
const { Slant } = require("./slant");
const { s } = require("./parts-style");

const el = React.createElement;

function PartChip({ label, total, active, onPress }) {
  return el(Pressable, {
    accessibilityRole: "button",
    accessibilityState: { selected: Boolean(active) },
    hitSlop: { top: 3, bottom: 3 },
    onPress,
    style: ({ pressed }) => pressed && s.pressed
  },
    el(Slant, { tone: active ? "chrome" : "none", style: s.chip },
      el(Text, { style: [s.chipText, active && s.onChrome] }, label),
      total !== undefined && el(Text, { style: [s.chipCount, active && s.onChromeSoft] }, count(total))
    )
  );
}

module.exports = { PartChip };
