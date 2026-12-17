import { h } from "../../core/react-runtime.js";

// M3LOUF icon set: 24px grid, 1.5 stroke, round caps (drawn for the approved
// "Carbon Cockpit" mockup). Each icon is a list of shapes:
//   "M…"            path
//   ["c", cx, cy, r, filled?]   circle
//   ["r", x, y, w, h, rx]       rect
const shapes = {
  gauge: ["M5 18a8.5 8.5 0 1 1 14 0", "m12 13.2 4-4.7", ["c", 12, 13.2, 1.4], "M6.2 13.2h1.3M12 6v1.3M16.5 13.2h1.3"],
  receipt: ["M6.5 3.5h11v17l-2.2-1.5-2.2 1.5-2.2-1.5-2.2 1.5-2.2-1.5Z", "M9.5 8h5M9.5 11.5h5M9.5 15h2.5"],
  "receipt-plus": ["M6.5 3.5h11v17l-2.2-1.5-2.2 1.5-2.2-1.5-2.2 1.5-2.2-1.5Z", "M12 8v6M9 11h6"],
  disc: [["c", 12, 12, 8.5], ["c", 12, 12, 2.6], ["c", 12, 6.6, .8, 1], ["c", 17.14, 10.33, .8, 1], ["c", 15.17, 16.37, .8, 1], ["c", 8.83, 16.37, .8, 1], ["c", 6.86, 10.33, .8, 1]],
  car: ["M5 15.5H3.5v-2.3c0-.8.5-1.5 1.3-1.7l2.2-.6 1.9-3.1c.4-.6 1-1 1.8-1h4.1c.7 0 1.3.3 1.7.8l2.7 3.3 1.3.3c1 .2 1.6 1 1.6 2v2.3H19M9 15.5h6", ["c", 7, 15.5, 2], ["c", 17, 15.5, 2]],
  user: [["c", 12, 8.5, 3.5], "M5 19.5c.7-3.4 3.5-5 7-5s6.300 1.6 7 5"],
  users: [["c", 9, 8.500, 3.2], "M3 19.500c.6-3 3-4.500 6-4.500s5.400 1.500 6 4.500", ["c", 17, 9.500, 2.4], "M17.500 14.800c2 .3 3.300 1.600 3.700 3.700"],
  bars: ["M4 19.500h16M7.500 16v-4M12 16V7.500M16.500 16v-6"],
  chat: ["M12 4a8 8 0 0 0-6.800 12.200L4 20l3.900-1.100A8 8 0 1 0 12 4Z", "M9.300 9.200c.2 2.900 2.600 5.300 5.500 5.500"],
  grid: [["r", 4, 4, 6.5, 6.5, 1], ["r", 13.5, 4, 6.5, 6.5, 1], ["r", 4, 13.5, 6.5, 6.5, 1], ["r", 13.5, 13.5, 6.5, 6.5, 1]],
  sliders: ["M4 7h9.500M17.500 7H20M4 12h3.500M11.500 12H20M4 17h10.500M18.500 17H20", ["c", 15.5, 7, 2], ["c", 9.5, 12, 2], ["c", 16.5, 17, 2]],
  search: [["c", 11, 11, 6.5], "m20 20-4.200-4.200"],
  scan: ["M4 8V5h3M17 5h3v3M20 16v3h-3M7 19H4v-3M8 9v6M11 9v6M13.500 9v6M16 9v6"],
  bell: ["M6.500 9.500a5.500 5.500 0 0 1 11 0c0 5.500 2.300 6.500 2.300 6.500H4.200s2.300-1 2.300-6.500Z", "M10 19.500a2.100 2.100 0 0 0 4 0"],
  doc: ["M6.500 3.500h8l3 3v14h-11Z", "M14.500 3.500v3h3M9 11.500h6M9 15h4"],
  box: ["M4.500 8 12 4l7.500 4v8L12 20l-7.500-4V8Z", "M4.500 8 12 12l7.500-4M12 12v8"],
  cash: [["r", 3.5, 7, 17, 10, 1.5], ["c", 12, 12, 2.3], "M6.500 10.500v3M17.500 10.500v3"],
  layers: ["m4 8.500 8-4 8 4-8 4-8-4Z", "m4 12.500 8 4 8-4M4 16.500l8 4 8-4"],
  hourglass: ["M7 4h10M7 20h10M8 4v3.500l4 4.500 4-4.500V4M8 20v-3.500l4-4.500 4 4.500V20"],
  check: ["m5 12.500 4.500 4.500L19 7.500"],
  "arrow-right": ["M5 12h14M13 6l6 6-6 6"],
  "arrow-up": ["M12 19V5M6 11l6-6 6 6"],
  "arrow-down": ["M12 5v14M6 13l6 6 6-6"],
  "chevron-down": ["m6 9 6 6 6-6"],
  "chevron-right": ["m9 6 6 6-6 6"],
  close: ["M6 6l12 12M18 6 6 18"],
  menu: ["M4 7h16M4 12h16M4 17h16"],
  power: ["M12 3.500v8", "M7 6.800a7.500 7.500 0 1 0 10 0"],
  refresh: ["M19.500 12a7.500 7.500 0 1 1-2.200-5.300", "M19.500 4.500v4h-4"],
  phone: ["M6.500 4h3l1.500 4-2 1.500a11 11 0 0 0 5.500 5.500l1.500-2 4 1.500v3c0 1-.8 2-2 2C11 19.500 4.500 13 4.500 6c0-1.200 1-2 2-2Z"],
  cart: ["M3 4.500h2.200l2.300 10.800c.2.800.8 1.200 1.600 1.200h8.300c.8 0 1.400-.5 1.600-1.200L20.500 8H6.300", ["c", 9.5, 19.5, 1.2], ["c", 17, 19.5, 1.2]],
  camera: ["M4 8.500c0-.8.700-1.500 1.500-1.500h2.300l1.400-2h5.600l1.400 2h2.300c.8 0 1.500.7 1.500 1.500v8.500c0 .8-.7 1.500-1.500 1.500h-13c-.8 0-1.500-.7-1.500-1.500Z", ["c", 12, 12.5, 3.2]],
  hash: ["M9 4 7 20M17 4l-2 16M4.500 9h15.500M4 15h15.500"],
  shield: ["M12 3.500 5 6v5.500c0 4.300 2.900 7.300 7 9 4.100-1.700 7-4.700 7-9V6l-7-2.500Z", "m9 12 2.200 2.200L15.200 10"],
  truck: ["M3 6.500h10.500v9.500H3zM13.500 10h3.700l3.300 3.300V16h-7", ["c", 7.5, 17.5, 1.8], ["c", 17, 17.5, 1.8]],
  card: [["r", 3.5, 6, 17, 12, 1.5], "M3.500 10h17M7 14.500h3.500"],
  instagram: [["r", 4.5, 4.5, 15, 15, 4], ["c", 12, 12, 3.4], ["c", 16.4, 7.6, .7, 1]],
  facebook: [["c", 12, 12, 8.5], "M13 20.500v-7h2.300l.4-2.700H13V9.200c0-.8.4-1.400 1.500-1.400h1.300V5.400c-.6-.1-1.300-.2-2-.2-2.100 0-3.400 1.300-3.400 3.600v2H8.300v2.700h2.100v7"],
  tiktok: ["M14 4.500v10.300a3.300 3.300 0 1 1-3.300-3.300", "M14 4.500c.3 2.200 1.800 3.700 4 4"],
  globe: [["c", 12, 12, 8.5], "M3.500 12h17M12 3.500c2.500 2.500 3.500 5.300 3.500 8.500s-1 6-3.500 8.500c-2.500-2.500-3.500-5.300-3.500-8.500s1-6 3.500-8.500Z"],
  clock: [["c", 12, 12, 8.5], "M12 7.500V12l3 2"],
  tag: ["M20 12.700 12.700 20a1.500 1.500 0 0 1-2.100 0l-6.100-6.100a1.500 1.500 0 0 1-.5-1V5.500A1.500 1.500 0 0 1 5.500 4h7.400c.4 0 .8.200 1 .500l6.100 6.100a1.500 1.500 0 0 1 0 2.100Z", ["c", 8.5, 8.5, 1.2]],
  warn: ["M10.700 4.800 3.300 17.500a1.500 1.500 0 0 0 1.300 2.200h14.800a1.500 1.500 0 0 0 1.300-2.200L13.300 4.800a1.500 1.500 0 0 0-2.600 0Z", "M12 9.500v4M12 16.700v.1"],
  wrench: ["M14.500 6.500a4 4 0 0 0-5.300 4.900L4 16.600V20h3.400l5.200-5.200a4 4 0 0 0 4.900-5.300l-2.600 2.600-2.300-.600-.600-2.300 2.500-2.700Z"],
  link: ["M10 14a4 4 0 0 0 5.700 0l3-3a4 4 0 0 0-5.700-5.700l-1 1", "M14 10a4 4 0 0 0-5.700 0l-3 3a4 4 0 0 0 5.700 5.700l1-1"],
  clipboard: [["r", 5.5, 5, 13, 15.5, 1.5], "M9 5V3.500h6V5M9 10.500h6M9 14h6M9 17.500h3.500"],
  "return": ["M4 9.500h10.500a5 5 0 0 1 0 10H9", "M7.500 6 4 9.500 7.500 13"],
  warehouse: ["M3.500 20V9.500L12 5l8.500 4.500V20", "M3.500 20h17M8.500 20v-6.500h7V20M8.500 16.500h7"],
  pkg: ["M4.500 8 12 4l7.500 4v8L12 20l-7.500-4V8Z", "M8.200 6 15.800 10M4.500 8 12 12l7.500-4M12 12v8"],
  bank: ["M4 9.500 12 5l8 4.500M5 19.500h14M6.500 10v7M10 10v7M14 10v7M17.500 10v7"],
  trend: ["m4 16.500 5.500-5.500 3.500 3.500L20 7.500", "M15 7.500h5v5"],
  star: ["m12 4 2.500 5.200 5.700.8-4.100 4 1 5.600-5.100-2.700-5.100 2.700 1-5.600-4.100-4 5.700-.8Z"],
  bolt: ["M13 3.500 5 13.500h6l-1 7 8-10h-6l1-7Z"],
  calendar: [["r", 4, 5.5, 16, 14.5, 1.5], "M4 10h16M8.500 3.500v4M15.500 3.500v4"],
  bookmark: ["M7 4h10v16l-5-3.500L7 20Z"],
  heart: ["M12 19.500s-7-4.300-7-9.400A4 4 0 0 1 12 7.600a4 4 0 0 1 7 2.500c0 5.100-7 9.400-7 9.400Z"],
  eye: ["M3 12s3.300-6 9-6 9 6 9 6-3.300 6-9 6-9-6-9-6Z", ["c", 12, 12, 2.6]],
  pin: ["M12 20.500s6-5.400 6-10.300a6 6 0 0 0-12 0c0 4.900 6 10.300 6 10.300Z", ["c", 12, 10, 2.2]],
  mic: [["r", 9.5, 3.5, 5, 10.5, 2.5], "M6.500 11.500a5.500 5.500 0 0 0 11 0M12 17v3.500"],
  qr: [["r", 4, 4, 6, 6, 1], ["r", 14, 4, 6, 6, 1], ["r", 4, 14, 6, 6, 1], "M14 14h2.500v2.500H14zM17.500 17.500H20V20h-2.500zM20 14v.1M14 20v.1"],
  spark: ["M12 3.500 13.600 8.400 18.500 10l-4.900 1.600L12 16.500l-1.600-4.900L5.500 10l4.900-1.600L12 3.500Z", "M18.500 15.500l.7 2 2 .7-2 .7-.7 2-.7-2-2-.7 2-.7Z"],
  megaphone: ["M4.500 10v4l9 4.500v-13l-9 4.500Z", "M13.500 9.500c2 .2 3.500 1.200 3.500 2.500s-1.500 2.300-3.500 2.500M7 14.500l1 4.500h2.500l-.8-3.700"],
  key: [["c", 8, 15, 3.5], "m10.500 12.500 8-8M15.500 7.500l2.500 2.500M13.500 9.500l2 2"],
  store: ["M4.500 9.500 6 4.500h12l1.500 5", "M4.500 9.500a2.500 2.500 0 0 0 5 0 2.500 2.500 0 0 0 5 0 2.500 2.500 0 0 0 5 0M5.500 12v7.500h13V12M10 19.500v-4h4v4"],
  passport: [["r", 5.5, 3.5, 13, 17, 1.5], ["c", 12, 10, 3], "M9 16.500h6"],
  swap: ["M4 8.500h14M14.500 5 18 8.500 14.500 12M20 15.500H6M9.500 12 6 15.500 9.500 19"],
  sun: [["c", 12, 12, 3.5], "M12 3.500v2M12 18.500v2M3.500 12h2M18.500 12h2M6 6l1.400 1.400M16.600 16.600 18 18M18 6l-1.400 1.400M7.400 16.600 6 18"],
  trash: ["M5 7h14M9.500 7V4.500h5V7M7 7l.8 12.500h8.400L17 7M10 10.500v5.500M14 10.500v5.500"],
  plus: ["M12 5v14M5 12h14"],
  minus: ["M5 12h14"],
  info: [["c", 12, 12, 8.5], "M12 11v5M12 7.800v.1"],
  flag: ["M6 20.500v-16M6 5h11l-2 3.500 2 3.500H6"],
  chip: [["r", 7, 7, 10, 10, 1.5], "M10 3.500v3.500M14 3.500v3.500M10 17v3.500M14 17v3.500M3.500 10H7M3.500 14H7M17 10h3.500M17 14h3.500"]
};

function draw(shape, index) {
  if (typeof shape === "string") return h("path", { key: index, d: shape });
  if (shape[0] === "c") return h("circle", { key: index, cx: shape[1], cy: shape[2], r: shape[3], className: shape[4] ? "f" : undefined });
  return h("rect", { key: index, x: shape[1], y: shape[2], width: shape[3], height: shape[4], rx: shape[5] || 0 });
}

export function M3Icon({ name, size, className, title }) {
  const list = shapes[name] || shapes.box;
  const props = { className: className ? `m3-ic ${className}` : "m3-ic", viewBox: "0 0 24 24", "aria-hidden": title ? undefined : "true", role: title ? "img" : undefined };
  if (size) { props.width = size; props.height = size; props.style = { width: size, height: size }; }
  return h("svg", props, title ? h("title", null, title) : null, list.map(draw));
}

export function hasM3Icon(name) {
  return Boolean(shapes[name]);
}

// Icon for each registered screen key, so every screen has a mark in the rail
// and in the "All" launcher. Unknown keys fall back to the box.
const screenIcons = {
  dashboard: "trend", "ignition-dashboard": "gauge", "client-workspace": "user", invoices: "receipt", "sales-returns": "return",
  inventory: "disc", "part-passport": "passport", compatibility: "link", "part-requests": "clipboard", contacts: "users",
  management: "key", billing: "card", settings: "sliders", "purchase-parts": "pkg", "used-car-purchases": "car",
  "used-car-wholesale": "swap", "stock-arrival": "truck", "used-cars": "car", "car-twin": "chip", "parts-catalog": "bookmark", "repair-prep": "wrench",
  stock: "warehouse", "dead-stock": "hourglass", "growth-lab": "spark", accounting: "bank", "manual-journal": "doc",
  "report-builder": "bars", whatsapp: "chat", "business-assistant": "spark", ar: "scan", reorder: "refresh",
  "expiry-alerts": "clock", loyalty: "star", warranty: "shield", shipments: "truck", "activity-log": "clipboard",
  quotes: "doc", "customer-aging": "calendar", "supplier-aging": "calendar", "admin-billing": "card", "my-garage": "car",
  needboard: "megaphone", watchlist: "eye", "seller-reputation": "star", "seller-verification": "shield", "symptom-search": "search",
  "mechanic-desk": "wrench", "garage-stock": "warehouse", "part-reserve": "bookmark", "part-reel": "camera", "whatsapp-selling": "chat",
  halfcut: "car", "car-crush": "heart", escrow: "shield", "market-price": "trend", "listing-boost": "bolt",
  referral: "users", "voice-search": "mic", "does-it-fit": "check", "price-genius": "tag", "condition-scanner": "scan",
  "community-guard": "shield", "live-inspection": "camera", "qr-tag": "qr", "part-genealogy": "link", "dismantler-forecast": "trend",
  "regional-demand": "pin", "mechanic-trust": "users", "new-vs-used": "swap", "yard-tour": "camera", negotiation: "chat",
  "instant-offer": "cash", "part-insurance": "shield", kareem: "chat", "ar-finder": "scan", "price-report": "bars", "api-platform": "chip"
};

export function screenIcon(key) {
  return screenIcons[key] || "box";
}
