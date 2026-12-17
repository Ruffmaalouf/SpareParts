import { h } from "../../core/react-runtime.js";

const paths = {
  search: ["M17.5 11a6.5 6.5 0 1 1-13 0 6.5 6.5 0 0 1 13 0Z", "m20 20-4.2-4.2"],
  plus: ["M12 6v12M6 12h12"],
  close: ["m7 7 10 10M17 7 7 17"],
  back: ["m14 7-5 5 5 5"],
  next: ["m10 7 5 5-5 5"],
  user: ["M15.5 8.5a3.5 3.5 0 1 1-7 0 3.5 3.5 0 0 1 7 0Z", "M5 19.5c.7-3.4 3.5-5 7-5s6.3 1.6 7 5"],
  camera: ["M4 8.5h3.2L8.8 6h6.4l1.6 2.5H20v10H4Z", "M15.2 13.2a3.2 3.2 0 1 1-6.4 0 3.2 3.2 0 0 1 6.4 0Z"],
  mic: ["M12 3.5a2.8 2.8 0 0 1 2.8 2.8v4.9a2.8 2.8 0 0 1-5.6 0V6.3A2.8 2.8 0 0 1 12 3.5Z", "M6 11.5a6 6 0 0 0 12 0M12 17.5v3"],
  image: ["M3.5 5h17v14h-17Z", "M10.2 10a1.5 1.5 0 1 1-3 0 1.5 1.5 0 0 1 3 0Z", "m4 17.5 5.2-4.3 3.3 2.6 3.5-3.6 4.5 4.6"],
  zoom: ["M14 4.5h5.5V10M10 19.5H4.5V14M19 5l-6 6M5 19l6-6"],
  save: ["M12 4.5v10M7.8 10.7 12 14.8l4.2-4.1M5 19.5h14"],
  warn: ["M12 4 3.5 19h17ZM12 10v4.2M12 16.6v.1"],
  video: ["M4 6.5h11v11H4Z", "m15 11 5-3v8l-5-3"],
  file: ["M6.5 3.5h7l4 4v13h-11Z", "M13.5 3.5v4h4"],
  pin: ["M12 20.5s6-5.6 6-10.5a6 6 0 1 0-12 0c0 4.9 6 10.5 6 10.5Z", "M14 10a2 2 0 1 1-4 0 2 2 0 0 1 4 0Z"],
  wait: ["M19.5 12a7.5 7.5 0 1 1-15 0 7.5 7.5 0 0 1 15 0Z", "M12 8v4.3l2.8 1.7"]
};

export function ChatIcon({ name, className = "" }) {
  return h("svg", { className: `wa-ic ${className}`, viewBox: "0 0 24 24", "aria-hidden": "true" },
    (paths[name] || []).map((d) => h("path", { key: d, d })));
}

export function PlayIcon({ playing }) {
  return h("svg", { className: "wa-play-ic", viewBox: "0 0 24 24", "aria-hidden": "true" },
    h("path", { d: playing ? "M7 5h3.6v14H7ZM13.4 5H17v14h-3.6Z" : "M7.5 5v14l12-7Z" }));
}

// One tick: sent. Two: delivered. Two in blue: read.
export function Ticks({ status }) {
  if (status === "Sending") return h("span", { className: "wa-ticks", title: "Sending" }, h(ChatIcon, { name: "wait", className: "wa-tick-wait" }));
  if (!["Sent", "Delivered", "Read"].includes(status)) return null;
  return h("svg", {
    className: status === "Read" ? "wa-ic wa-tick is-read" : "wa-ic wa-tick",
    viewBox: "0 0 17 12",
    role: "img",
    "aria-label": status
  }, h("path", { d: status === "Sent" ? "m3.5 6.5 3.2 3.2 7-7.4" : "m1 6.5 3.2 3.2 7-7.4M8.2 8.7l1 1 7-7.4" }));
}

export function Slashes() {
  return h("span", { className: "wa-slashes", "aria-hidden": "true" }, h("i"), h("i"), h("i"));
}

export function SlantButton({ children, tone = "", className = "", ...props }) {
  return h("button", { type: "button", ...props, className: `wa-btn ${tone} ${className}` }, h("span", null, children));
}

export function Avatar({ initials, active = false }) {
  return h("span", { className: active ? "wa-avatar is-active" : "wa-avatar", "aria-hidden": "true" },
    h("span", { dir: "auto" }, initials || h(ChatIcon, { name: "user" })));
}
