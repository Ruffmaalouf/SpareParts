const { Platform, StyleSheet } = require("react-native");

// M3LOUF carbon style for the Parts screen. Design: docs/redesign/part-search/03-phone.png
const C = {
  ink: "#050506",
  line: "rgba(255,255,255,0.075)",
  line2: "rgba(255,255,255,0.16)",
  text: "#eef0f2",
  soft: "#c3c7cc",
  mute: "#8f9299",
  faint: "#62656b",
  red: "#ee3320",
  red2: "#ff5a3c",
  hit: "#ff7a5f",
  gold: "#f4b90b"
};
const NUM = "Oswald_500Medium";
const DISPLAY = "Oswald_600SemiBold";
const MONO = Platform.select({ ios: "Menlo", android: "monospace", default: "Consolas, monospace" });
const TAP = 44;
const noOutline = Platform.OS === "web" ? { outlineStyle: "none" } : null;

const s = StyleSheet.create({
  screen: { flex: 1, backgroundColor: C.ink, overflow: "hidden" },
  layer: { position: "absolute", top: 0, right: 0, bottom: 0, left: 0, backgroundColor: C.ink },
  pressed: { opacity: 0.6 },
  disabled: { opacity: 0.45 },

  head: { flexDirection: "row", alignItems: "center", gap: 6, paddingHorizontal: 8, paddingTop: 6, paddingBottom: 10 },
  logo: { width: 157, height: 38 },
  grow: { flex: 1, minWidth: 0 },
  headTitle: { color: "#dfe2e5", fontFamily: DISPLAY, fontStyle: "italic", fontSize: 18, letterSpacing: 2.4, marginRight: 4 },
  iconButton: { width: TAP, height: TAP, alignItems: "center", justifyContent: "center" },

  box: {
    height: 56,
    marginHorizontal: 16,
    flexDirection: "row",
    alignItems: "center",
    borderWidth: 1,
    borderColor: "rgba(255,110,85,0.75)",
    backgroundColor: "rgba(8,4,4,0.82)",
    paddingLeft: 15,
    gap: 10,
    boxShadow: "0 0 0 4px rgba(238,51,32,0.13), 0 0 36px -6px rgba(238,51,32,0.6)"
  },
  boxInput: { flex: 1, minWidth: 0, height: 54, color: C.text, fontSize: 19, fontWeight: "500", paddingVertical: 0, ...noOutline },
  scan: { width: 54, height: TAP, alignItems: "center", justifyContent: "center", borderLeftWidth: 1, borderLeftColor: C.line2 },

  rail: { flexDirection: "row", alignItems: "center", paddingTop: 10, paddingBottom: 8 },
  railContent: { gap: 3, paddingLeft: 15, paddingRight: 10, alignItems: "center" },
  chip: { height: 38, flexDirection: "row", alignItems: "center", gap: 8, paddingHorizontal: 18 },
  chipText: { color: "#b9bdc2", fontFamily: DISPLAY, fontSize: 12.5, letterSpacing: 1.1, textTransform: "uppercase" },
  chipCount: { color: C.mute, fontFamily: NUM, fontSize: 14 },
  onChrome: { color: "#0a0a0b" },
  onChromeSoft: { color: "#4d5157" },
  filterButton: { width: 50, height: TAP, marginRight: 8, alignItems: "center", justifyContent: "center", borderLeftWidth: 1, borderLeftColor: C.line },
  filterCount: { position: "absolute", top: 2, right: 5, minWidth: 17, height: 17, borderRadius: 9, backgroundColor: C.red, alignItems: "center", justifyContent: "center" },
  filterCountText: { color: "#fff", fontSize: 10.5, fontWeight: "700" },

  note: { marginHorizontal: 18, marginBottom: 8, color: C.soft, fontSize: 13.5, lineHeight: 19 },
  list: { flex: 1, minHeight: 0, marginHorizontal: 16, borderWidth: 1, borderBottomWidth: 0, borderColor: C.line2, backgroundColor: "rgba(17,17,20,0.96)" },

  row: { flexDirection: "row", alignItems: "center", gap: 8, paddingVertical: 13, paddingLeft: 16, paddingRight: 8, borderBottomWidth: 1, borderBottomColor: "rgba(255,255,255,0.07)" },
  rowPressed: { backgroundColor: "rgba(238,51,32,0.16)" },
  rowOut: { opacity: 0.55 },
  rowName: { color: C.text, fontSize: 16, fontWeight: "600", lineHeight: 21 },
  hit: { color: C.hit },
  car: { flexDirection: "row", alignItems: "center", gap: 6, marginTop: 4 },
  carText: { flexShrink: 1, color: C.soft, fontSize: 13 },
  numberLine: { flexDirection: "row", alignItems: "baseline", gap: 10, marginTop: 5 },
  number: { color: "#e8eaec", fontFamily: MONO, fontSize: 13 },
  detail: { flex: 1, minWidth: 0, color: C.mute, fontSize: 12 },
  rowRight: { alignItems: "flex-end", gap: 5 },
  price: { color: C.text, fontFamily: NUM, fontSize: 24, lineHeight: 30 },
  priceMark: { color: "#b9bdc2", fontSize: 14 },
  stock: { color: C.mute, fontSize: 11.5 },
  tag: { height: 23, paddingHorizontal: 13, alignItems: "center", justifyContent: "center" },
  tagText: { fontFamily: DISPLAY, fontSize: 10.5, letterSpacing: 1.3, textTransform: "uppercase", color: C.soft },
  gold: { color: C.gold },

  foot: { paddingVertical: 16, paddingHorizontal: 16, alignItems: "center", gap: 10 },
  footText: { color: C.mute, fontSize: 12.5 },
  empty: { padding: 26, alignItems: "center", gap: 12 },
  emptyTitle: { color: C.text, fontSize: 16, fontWeight: "600", textAlign: "center" },
  emptyText: { color: C.mute, fontSize: 13.5, textAlign: "center", lineHeight: 19 },

  backRow: { flexDirection: "row", alignItems: "center", paddingLeft: 4, paddingRight: 8, paddingTop: 6, paddingBottom: 4 },
  back: { minHeight: TAP, flexDirection: "row", alignItems: "center", gap: 4, paddingLeft: 6, paddingRight: 14 },
  backText: { color: "#dfe2e5", fontFamily: DISPLAY, fontStyle: "italic", fontSize: 17, letterSpacing: 2, textTransform: "uppercase" },
  body: { paddingHorizontal: 16, paddingBottom: 28, gap: 14 },
  panel: { borderWidth: 1, borderColor: C.line2, backgroundColor: "rgba(17,17,20,0.96)" },
  pad: { padding: 16, gap: 12 },
  topLine: { borderTopWidth: 1, borderTopColor: C.line },
  bigName: { color: C.text, fontSize: 23, lineHeight: 29, fontWeight: "700" },
  bigCar: { marginTop: 0 },
  bigCarText: { fontSize: 15 },
  bigNumber: { color: "#fff", fontFamily: MONO, fontSize: 20, letterSpacing: 0.4 },
  caption: { color: C.mute, fontSize: 12.5, lineHeight: 18 },
  split: { flexDirection: "row", borderTopWidth: 1, borderTopColor: C.line },
  cell: { flex: 1, minWidth: 0, padding: 16, gap: 4 },
  cellLine: { borderLeftWidth: 1, borderLeftColor: C.line },
  bigPrice: { color: C.text, fontFamily: NUM, fontSize: 38, lineHeight: 48 },
  bigPriceMark: { color: "#b9bdc2", fontSize: 20 },
  link: { color: C.hit, fontSize: 14, fontWeight: "600" },
  linkTap: { minHeight: TAP, justifyContent: "center" },
  fact: { flexDirection: "row", gap: 12, justifyContent: "space-between", paddingHorizontal: 16, paddingVertical: 11, borderTopWidth: 1, borderTopColor: C.line },
  factText: { flexShrink: 1, color: C.text, fontSize: 13.5, textAlign: "right" },

  heading: { color: "#dfe2e5", fontFamily: DISPLAY, fontSize: 13.5, letterSpacing: 1.6, textTransform: "uppercase" },
  label: { color: C.mute, fontSize: 12.5, marginBottom: 6 },
  input: { height: 48, color: C.text, fontSize: 16, paddingHorizontal: 13, borderWidth: 1, borderColor: C.line2, backgroundColor: "rgba(0,0,0,0.4)", ...noOutline },
  priceEdit: { flexDirection: "row", gap: 10, alignItems: "center" },
  priceInput: { flex: 1, minWidth: 0, fontFamily: NUM, fontSize: 22, borderColor: "rgba(244,185,11,0.6)" },
  columns: { flexDirection: "row", gap: 10 },
  wrap: { flexDirection: "row", flexWrap: "wrap", gap: 8 },

  button: { minHeight: 50, flexDirection: "row", alignItems: "center", justifyContent: "center", paddingHorizontal: 20 },
  buttonSmall: { minHeight: TAP },
  buttonText: { color: C.text, fontFamily: DISPLAY, fontSize: 14, letterSpacing: 1.3, textTransform: "uppercase" },
  focusRow: { minHeight: 54, flexDirection: "row", alignItems: "center", gap: 12, paddingLeft: 16, paddingRight: 8, paddingVertical: 10, borderTopWidth: 1, borderTopColor: C.line },
  focusNote: { paddingHorizontal: 16, paddingBottom: 16 }
});

module.exports = { C, s };
