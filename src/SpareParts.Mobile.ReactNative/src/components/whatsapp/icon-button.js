const React = require("react");
const { Pressable } = require("react-native");
const { ChatIcon } = require("./chat-icon");
const { C, s } = require("./chat-style");

const el = React.createElement;

function IconButton({ icon, label, size = 25, color = C.soft, style, disabled, onPress }) {
  return el(Pressable, {
    accessibilityRole: "button",
    accessibilityLabel: label,
    disabled,
    onPress,
    style: ({ pressed }) => [style || s.iconTap, pressed && s.pressed, disabled && s.disabled]
  }, el(ChatIcon, { name: icon, size, color }));
}

module.exports = { IconButton };
