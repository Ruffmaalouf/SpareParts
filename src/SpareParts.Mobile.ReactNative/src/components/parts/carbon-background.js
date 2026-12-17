const React = require("react");
const { StyleSheet, View } = require("react-native");
const SvgModule = require("react-native-svg");

const Svg = SvgModule.default;
const { Defs, LinearGradient, Pattern, RadialGradient, Rect, Stop } = SvgModule;
const el = React.createElement;

// One 24-unit tile of the carbon weave: four threads across, four threads down.
const ACROSS = [[0, 0], [6, 6], [12, 12], [18, 18], [-6, 18]];
const DOWN = [[0, 6], [6, 12], [12, 18], [12, -6], [18, 0]];

function thread(key, x, y, width, height, bands) {
  const isAcross = width > height;
  return bands.map(([from, size, fill]) => el(Rect, {
    key: `${key}-${x}-${y}-${from}`,
    x: x + (isAcross ? 0.35 : from),
    y: y + (isAcross ? from : 0.35),
    width: isAcross ? width - 0.7 : size,
    height: isAcross ? size : height - 0.7,
    fill
  }));
}

const weave = [
  ...ACROSS.flatMap(([x, y]) => thread("a", x, y, 12, 6, [[0.35, 5.3, "#111113"], [1.3, 3.2, "#1d1d20"], [2.1, 1.5, "#2b2b2f"]])),
  ...DOWN.flatMap(([x, y]) => thread("d", x, y, 6, 12, [[0.35, 5.3, "#09090a"], [1.5, 2.9, "#131315"], [2.3, 1.2, "#1a1a1d"]]))
];

const CarbonBackground = React.memo(function CarbonBackground() {
  return el(View, { style: [StyleSheet.absoluteFill, { pointerEvents: "none" }] },
    el(Svg, { width: "100%", height: "100%" },
      el(Defs, null,
        el(Pattern, { id: "m3weave", patternUnits: "userSpaceOnUse", width: 18, height: 18, viewBox: "0 0 24 24" },
          el(Rect, { x: 0, y: 0, width: 24, height: 24, fill: "#030304" }),
          weave
        ),
        el(RadialGradient, { id: "m3red", cx: "96%", cy: "0%", r: "62%" },
          el(Stop, { offset: "0", stopColor: "#ee3320", stopOpacity: 0.34 }),
          el(Stop, { offset: "1", stopColor: "#ee3320", stopOpacity: 0 })
        ),
        el(RadialGradient, { id: "m3light", cx: "30%", cy: "-8%", r: "58%" },
          el(Stop, { offset: "0", stopColor: "#ffffff", stopOpacity: 0.13 }),
          el(Stop, { offset: "1", stopColor: "#ffffff", stopOpacity: 0 })
        ),
        el(LinearGradient, { id: "m3shade", x1: "0", y1: "0", x2: "0", y2: "1" },
          el(Stop, { offset: "0", stopColor: "#050506", stopOpacity: 0.1 }),
          el(Stop, { offset: "1", stopColor: "#050506", stopOpacity: 0.6 })
        )
      ),
      ["m3weave", "m3light", "m3red", "m3shade"].map((id) => el(Rect, { key: id, x: 0, y: 0, width: "100%", height: "100%", fill: `url(#${id})` }))
    )
  );
});

module.exports = { CarbonBackground };
