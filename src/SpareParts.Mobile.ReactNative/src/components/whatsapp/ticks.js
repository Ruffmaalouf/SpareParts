const React = require("react");
const { View } = require("react-native");
const SvgModule = require("react-native-svg");
const { ChatIcon } = require("./chat-icon");
const { C } = require("./chat-style");

const Svg = SvgModule.default;
const { Path } = SvgModule;
const el = React.createElement;

// One tick: sent. Two: delivered. Two in blue: read.
function Ticks({ status, color = "#a9acb2" }) {
  if (status === "Sending") return el(ChatIcon, { name: "wait", size: 14, color });
  if (status !== "Sent" && status !== "Delivered" && status !== "Read") return null;
  return el(View, { accessible: true, accessibilityLabel: status },
    el(Svg, { width: 18, height: 13, viewBox: "0 0 17 12", fill: "none" },
      el(Path, {
        d: status === "Sent" ? "m3.5 6.5 3.2 3.2 7-7.4" : "m1 6.5 3.2 3.2 7-7.4M8.2 8.7l1 1 7-7.4",
        stroke: status === "Read" ? C.read : color,
        strokeWidth: 1.5,
        strokeLinecap: "round",
        strokeLinejoin: "round"
      })
    )
  );
}

module.exports = { Ticks };
