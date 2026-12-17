const React = require("react");
const { Text } = require("react-native");
const { ChatIcon } = require("./chat-icon");
const { s } = require("./chat-style");
const { Shape } = require("./shape");

const el = React.createElement;

function ChatAvatar({ initials, active }) {
  return el(Shape, { tone: active ? "chrome" : "steel", cut: 9, style: s.avatar },
    initials
      ? el(Text, { style: [s.avatarText, active && s.onChrome] }, initials)
      : el(ChatIcon, { name: "user", size: 19, color: active ? "#0a0a0b" : "#e6e8ea" })
  );
}

module.exports = { ChatAvatar };
