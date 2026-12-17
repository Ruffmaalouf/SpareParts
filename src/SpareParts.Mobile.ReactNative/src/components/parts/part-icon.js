const React = require("react");
const SvgModule = require("react-native-svg");

const Svg = SvgModule.default;
const { Path } = SvgModule;
const el = React.createElement;

// Same drawings as the website and the desktop app.
const paths = {
  search: ["M17.5 11a6.5 6.5 0 1 1-13 0 6.5 6.5 0 0 1 13 0Z", "m20 20-4.2-4.2"],
  scan: ["M4 8V5h3M17 5h3v3M20 16v3h-3M7 19H4v-3", "M8 9v6M11 9v6M13.5 9v6M16 9v6"],
  car: ["M5 15.5H3.5v-2.3c0-.8.5-1.5 1.3-1.7l2.2-.6 1.9-3.1c.4-.6 1-1 1.8-1h4.1c.7 0 1.3.3 1.7.8l2.7 3.3 1.3.3c1 .2 1.6 1 1.6 2v2.3H19M9 15.5h6", "M9 15.5a2 2 0 1 1-4 0 2 2 0 0 1 4 0ZM19 15.5a2 2 0 1 1-4 0 2 2 0 0 1 4 0Z"],
  close: ["m7 7 10 10M17 7 7 17"],
  right: ["m10 7 5 5-5 5"],
  left: ["m14 7-5 5 5 5"],
  menu: ["M4 7h16M4 12h16M4 17h11"],
  filter: ["M4 7h9M17 7h3M4 17h3M11 17h9", "M17 7a2 2 0 1 1-4 0 2 2 0 0 1 4 0ZM11 17a2 2 0 1 1-4 0 2 2 0 0 1 4 0Z"],
  wrench: ["M19.5 7.6a4.8 4.8 0 0 1-6.4 5.7l-5.9 5.9a1.7 1.7 0 0 1-2.4-2.4l5.9-5.9a4.8 4.8 0 0 1 5.7-6.4l-2.7 2.7.4 2.3 2.3.4Z"]
};

function PartIcon({ name, size = 20, color = "#eef0f2" }) {
  return el(Svg, { width: size, height: size, viewBox: "0 0 24 24", fill: "none" },
    paths[name].map((d) => el(Path, { key: d, d, stroke: color, strokeWidth: 1.6, strokeLinecap: "round", strokeLinejoin: "round" }))
  );
}

module.exports = { PartIcon };
