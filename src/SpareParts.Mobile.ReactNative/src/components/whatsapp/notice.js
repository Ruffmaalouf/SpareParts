const React = require("react");
const { Text, View } = require("react-native");
const { ChatIcon } = require("./chat-icon");
const { s } = require("./chat-style");

const el = React.createElement;

function Notice({ text, bad }) {
  return el(View, { style: [s.notice, bad && s.noticeBad], accessibilityLiveRegion: "polite" },
    el(ChatIcon, { name: "warn", size: 18, color: bad ? "#ffc0b4" : "#ffe19a" }),
    el(Text, { style: [s.noticeText, bad && s.noticeBadText] }, text)
  );
}

module.exports = { Notice };
