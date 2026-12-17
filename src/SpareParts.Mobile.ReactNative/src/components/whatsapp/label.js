const React = require("react");
const { Text } = require("react-native");
const { isArabic } = require("../../core/chat-text");
const { s } = require("./chat-style");

const el = React.createElement;

// Small spaced capitals for tabs, filters and buttons. Arabic letters must touch, so they get no spacing,
// and they need a larger size to be read.
function Label({ style, children, ...rest }) {
  return el(Text, { ...rest, style: [style, isArabic(children) && s.arabicLabel] }, children);
}

module.exports = { Label };
