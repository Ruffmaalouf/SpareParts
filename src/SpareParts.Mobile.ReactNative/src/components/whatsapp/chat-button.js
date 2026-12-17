const React = require("react");
const { Pressable } = require("react-native");
const { ChatIcon } = require("./chat-icon");
const { s } = require("./chat-style");
const { Label } = require("./label");
const { Shape } = require("./shape");

const el = React.createElement;

function ChatButton({ title, icon, tone = "red", onPress, style }) {
  return el(Pressable, { accessibilityRole: "button", onPress, style: ({ pressed }) => [style, pressed && s.pressed] },
    el(Shape, { tone, cut: 12, style: s.button },
      icon && el(ChatIcon, { name: icon, size: 18, color: "#ffffff", weight: 2.2 }),
      el(Label, { style: s.buttonText, numberOfLines: 1 }, title)
    )
  );
}

module.exports = { ChatButton };
