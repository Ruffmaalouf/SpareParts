const React = require("react");
const { StyleSheet, View } = require("react-native");
const SvgModule = require("react-native-svg");

const Svg = SvgModule.default;
const { Defs, LinearGradient, Polygon, Stop } = SvgModule;
const { useState } = React;
const el = React.createElement;

const FILLS = {
  chrome: ["#ffffff", "#c9cdd1"],
  red: ["#ff5a40", "#c81e0d"],
  steel: ["#26262a", "#17171a"],
  gold: ["#2a220a", "#1c1708"],
  none: null
};
const EDGES = { chrome: "#ffffff", red: "#ff8d7c", steel: "rgba(255,255,255,0.28)", gold: "rgba(244,185,11,0.6)", none: "rgba(255,255,255,0.17)" };

// A box with slanted ends. Drawn instead of using a skew transform, which Android does not render reliably.
function Slant({ tone = "none", lean = 9, style, children }) {
  const [size, setSize] = useState(null);
  const fill = FILLS[tone];
  return el(View, {
    style,
    onLayout: ({ nativeEvent }) => {
      const { width, height } = nativeEvent.layout;
      setSize((current) => (current && current.width === width && current.height === height ? current : { width, height }));
    }
  },
    size && el(Svg, { style: [StyleSheet.absoluteFill, { pointerEvents: "none" }], width: size.width, height: size.height },
      fill && el(Defs, null,
        el(LinearGradient, { id: `m3slant-${tone}`, x1: "0", y1: "0", x2: "0", y2: "1" },
          el(Stop, { offset: "0", stopColor: fill[0] }),
          el(Stop, { offset: "1", stopColor: fill[1] })
        )
      ),
      el(Polygon, {
        points: `${lean},0.75 ${size.width - 0.75},0.75 ${size.width - lean},${size.height - 0.75} 0.75,${size.height - 0.75}`,
        fill: fill ? `url(#m3slant-${tone})` : "rgba(255,255,255,0.02)",
        stroke: EDGES[tone],
        strokeWidth: 1
      })
    ),
    children
  );
}

module.exports = { Slant };
