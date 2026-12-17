const React = require("react");
const SvgModule = require("react-native-svg");
const { C } = require("./chat-style");

const Svg = SvgModule.default;
const { Path } = SvgModule;
const el = React.createElement;

// Browsers draw an icon behind the slanted box around it unless it has a place of its own.
const inFront = { position: "relative" };

// Same drawings as the website and the desktop app.
const paths = {
  search: ["M17.5 11a6.5 6.5 0 1 1-13 0 6.5 6.5 0 0 1 13 0Z", "m20 20-4.2-4.2"],
  plus: ["M12 6v12M6 12h12"],
  close: ["m7 7 10 10M17 7 7 17"],
  back: ["m14 7-5 5 5 5"],
  user: ["M15.5 8.5a3.5 3.5 0 1 1-7 0 3.5 3.5 0 0 1 7 0Z", "M5 19.5c.7-3.4 3.5-5 7-5s6.3 1.6 7 5"],
  camera: ["M4 8.5h3.2L8.8 6h6.4l1.6 2.5H20v10H4Z", "M15.2 13.2a3.2 3.2 0 1 1-6.4 0 3.2 3.2 0 0 1 6.4 0Z"],
  mic: ["M12 3.5a2.8 2.8 0 0 1 2.8 2.8v4.9a2.8 2.8 0 0 1-5.6 0V6.3A2.8 2.8 0 0 1 12 3.5Z", "M6 11.5a6 6 0 0 0 12 0M12 17.5v3"],
  image: ["M3.5 5h17v14h-17Z", "M10.2 10a1.5 1.5 0 1 1-3 0 1.5 1.5 0 0 1 3 0Z", "m4 17.5 5.2-4.3 3.3 2.6 3.5-3.6 4.5 4.6"],
  zoom: ["M14 4.5h5.5V10M10 19.5H4.5V14M19 5l-6 6M5 19l6-6"],
  save: ["M12 4.5v10M7.8 10.7 12 14.8l4.2-4.1M5 19.5h14"],
  send: ["M4.5 5.2 20 12 4.5 18.8 7.3 12Z", "M7.3 12H13"],
  warn: ["M12 4 3.5 19h17ZM12 10v4.2M12 16.6v.1"],
  video: ["M4 6.5h11v11H4Z", "m15 11 5-3v8l-5-3"],
  file: ["M6.5 3.5h7l4 4v13h-11Z", "M13.5 3.5v4h4"],
  pin: ["M12 20.5s6-5.6 6-10.5a6 6 0 1 0-12 0c0 4.9 6 10.5 6 10.5Z", "M14 10a2 2 0 1 1-4 0 2 2 0 0 1 4 0Z"],
  wait: ["M19.5 12a7.5 7.5 0 1 1-15 0 7.5 7.5 0 0 1 15 0Z", "M12 8v4.3l2.8 1.7"]
};

function ChatIcon({ name, size = 20, color = C.text, weight = 1.6 }) {
  return el(Svg, { style: inFront, width: size, height: size, viewBox: "0 0 24 24", fill: "none" },
    paths[name].map((d) => el(Path, { key: d, d, stroke: color, strokeWidth: weight, strokeLinecap: "round", strokeLinejoin: "round" }))
  );
}

function PlayIcon({ playing }) {
  return el(Svg, { style: inFront, width: 19, height: 19, viewBox: "0 0 24 24" },
    el(Path, { d: playing ? "M7 5h3.6v14H7ZM13.4 5H17v14h-3.6Z" : "M7.5 5v14l12-7Z", fill: "#ffffff" })
  );
}

module.exports = { ChatIcon, PlayIcon };
