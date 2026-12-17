const React = require("react");
const { Pressable, Text } = require("react-native");
const { Slant } = require("./slant");
const { s } = require("./parts-style");

const el = React.createElement;

function SlantButton({ title, onPress, tone = "steel", disabled, small, grow }) {
  return el(Pressable, {
    accessibilityRole: "button",
    accessibilityState: { disabled: Boolean(disabled) },
    disabled,
    onPress,
    style: ({ pressed }) => [grow && s.grow, pressed && s.pressed, disabled && s.disabled]
  },
    el(Slant, { tone, lean: 11, style: [s.button, small && s.buttonSmall] },
      el(Text, { style: s.buttonText, numberOfLines: 1 }, title)
    )
  );
}

module.exports = { SlantButton };
