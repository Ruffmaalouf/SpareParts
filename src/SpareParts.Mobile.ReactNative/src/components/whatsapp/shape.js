const React = require("react");
const { StyleSheet, View } = require("react-native");
const SvgModule = require("react-native-svg");
const { EDGE, FILL } = require("./chat-style");

const Svg = SvgModule.default;
const { Defs, LinearGradient, Polygon, Stop } = SvgModule;
const { useCallback, useState } = React;
const el = React.createElement;

const OUTLINES = {
  slant: (w, h, k) => [[k, 0.5], [w - 0.5, 0.5], [w - k, h - 0.5], [0.5, h - 0.5]],
  cutLeft: (w, h, k) => [[0.5, 0.5], [w - 0.5, 0.5], [w - 0.5, h - 0.5], [k, h - 0.5], [0.5, h - k]],
  cutRight: (w, h, k) => [[0.5, 0.5], [w - 0.5, 0.5], [w - 0.5, h - k], [w - k, h - 0.5], [0.5, h - 0.5]]
};

// A box with slanted ends or a cut corner. It is drawn, because Android does not show skewed boxes reliably.
function Shape({ outline = "slant", tone, cut = 10, style, children }) {
  const [size, setSize] = useState(null);
  const onLayout = useCallback(({ nativeEvent }) => {
    const { width, height } = nativeEvent.layout;
    setSize((current) => (current && current.width === width && current.height === height ? current : { width, height }));
  }, []);

  return el(View, { style, onLayout },
    size && el(View, { style: [StyleSheet.absoluteFill, { pointerEvents: "none" }] }, el(Svg, { width: size.width, height: size.height },
      el(Defs, null, el(LinearGradient, { id: `wa-${tone}`, x1: "0", y1: "0", x2: "0", y2: "1" },
        el(Stop, { offset: "0", stopColor: FILL[tone][0] }),
        el(Stop, { offset: "1", stopColor: FILL[tone][1] })
      )),
      el(Polygon, {
        points: OUTLINES[outline](size.width, size.height, cut).map((point) => point.join(",")).join(" "),
        fill: `url(#wa-${tone})`,
        stroke: EDGE[tone] || EDGE.red,
        strokeWidth: 1
      })
    )),
    children
  );
}

module.exports = { Shape };
