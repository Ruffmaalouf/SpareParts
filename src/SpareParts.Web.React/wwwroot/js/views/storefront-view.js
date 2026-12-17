import { h, useCallback, useEffect, useMemo, useState } from "../core/react-runtime.js";
import { initials, money, pickFirst } from "../core/formatters.js";
import { languageOptions } from "../core/config.js";
import { LoginPanel } from "../components/auth.js";
import { LanguagePicker } from "../components/layout.js";
import { M3Icon } from "../components/m3/icons.js";
import { Logo, Panel, PanelHead, Slashes } from "../components/m3/atoms.js";
import { passportHref } from "./part-passport-view.js";

const headlightAsset = "/assets/part-headlight.png";

// Brand cards. `value` is the search term the catalog already filtered on;
// `ghost` / `models` are static chassis marks (decoration, not stock data).
const marqueItems = [
  { label: "Audi", value: "Audi", ghost: "A4", models: "A3 · A4 · A6 · Q5 · Q7" },
  { label: "Mercedes", value: "Mercedes", ghost: "W205", models: "C · E · S · GLC · ML" },
  { label: "BMW", value: "BMW", ghost: "F30", models: "1 · 3 · 5 · X3 · X5" },
  { label: "Porsche", value: "Porsche", ghost: "911", models: "CAYENNE · MACAN · 911" },
  { label: "Volkswagen", value: "Volkswagen", ghost: "GTI", models: "GOLF · PASSAT · TIGUAN" }
];

const paymentGatewayOptions = [
  { value: "Areeba Gateway", title: "Areeba", subtitle: "Secure card payment gateway", icon: "card" },
  { value: "Whish Gateway", title: "Whish", subtitle: "Wallet payment gateway", icon: "cash" }
];

const navItems = [
  { key: "shop", label: "Parts", kind: "view" },
  { key: "marques", label: "Shop by marque", kind: "section" },
  { key: "vehicle", label: "Find by vehicle", kind: "section" },
  { key: "request", label: "Part request", kind: "view" },
  { key: "passport", label: "Part passport", kind: "section" }
];

const consoleTabs = [
  { key: "vehicle", label: "By vehicle", icon: "car" },
  { key: "oem", label: "By OEM number", icon: "hash" },
  { key: "photo", label: "Picture search", icon: "camera" }
];

const trustItems = [
  { key: "bench", icon: "shield", title: "Bench-checked", body: "Used parts are tested on the bench and graded for condition before they ever reach a listing." },
  { key: "oem", icon: "check", title: "OEM verified", body: "Search by the exact OEM number. Cross-references and fitment ranges are confirmed against the catalog." },
  { key: "ship", icon: "truck", title: "48h shipping", body: "Regional dispatch within 48 hours, with Areeba card and Whish wallet checkout at the counter or online." }
];

const footerTrust = [
  { icon: "shield", label: "Fitment guarantee" },
  { icon: "doc", label: "Part passport on every listing" },
  { icon: "card", label: "Areeba & Whish at checkout" },
  { icon: "truck", label: "Regional shipping" }
];

const phoneNumbers = ["76 627 343", "81 611 772"];

const languageLabels = { en: "EN", ar: "ع", fr: "FR" };

// ── data helpers ──────────────────────────────────────────────────────────
function partVisualLabel(part) {
  return String(part.internalCode || part.oemNumber || part.name || "DE").slice(0, 3).toUpperCase();
}

function partFitment(part, t) {
  return part.donorCar || part.oemNumber || part.barcode || part.internalCode || t("store.oemFitment", "OEM-grade fitment");
}

// The catalog sends the stored PartCondition code (1 New, 2 Used, 3 Rebuilt).
function partTag(part, t) {
  const code = String(part.condition ?? "").trim();
  if (code === "1") return t("sf.conditionNew", "New");
  if (code === "2") return t("sf.conditionUsed", "Used");
  if (code === "3") return t("sf.conditionRebuilt", "Rebuilt");
  return code || part.warehouseName || t("sf.genuine", "Genuine");
}

function isBenchChecked(part) {
  return Boolean(part.usedCarId || (part.donorCar && String(part.donorCar).trim()));
}

function partAvailability(part, t) {
  const quantity = Number(part.availableQuantity ?? part.stockQuantity ?? 0);
  if (quantity > 12) return t("sf.inStock", "In stock");
  if (quantity > 0) return t("sf.left", "{count} left", { count: quantity });
  return t("sf.checkAvailability", "Check availability");
}

function stockTone(part) {
  const quantity = Number(part.availableQuantity ?? part.stockQuantity ?? 0);
  if (quantity > 12) return "is-ok";
  if (quantity > 0) return "is-gold";
  return "";
}

function looksLikeHeadlight(part) {
  const text = `${part?.name || ""} ${part?.oemNumber || ""} ${part?.internalCode || ""}`.toLowerCase();
  return text.includes("headlight") || text.includes("xenon") || text.includes("6311733");
}

function firstPartImage(part) {
  if (part?.imageUrl) return part.imageUrl;
  const raw = part?.imageUrls;
  if (!raw) return "";
  if (Array.isArray(raw)) return raw.find(Boolean) || "";
  try {
    const parsed = JSON.parse(raw);
    if (Array.isArray(parsed)) return parsed.find(Boolean) || "";
  } catch {
    // Older imports may store comma/newline separated URLs.
  }
  return String(raw).split(/[\n,]+/).map((url) => url.trim()).filter(Boolean)[0] || "";
}

function pickFeatured(parts) {
  return parts.find(looksLikeHeadlight) || parts[0] || null;
}

function promoDiscountLabel(code, quote, t) {
  const percent = pickFirst(quote, ["discountPercent", "discountPercentage", "percentOff"]);
  return percent
    ? t("sf.promoPercent", "{code} — {percent}% off", { code, percent })
    : t("sf.promoApplied", "{code} — Promo applied", { code });
}

// Splits a price into currency + amount so the big price can be set in the
// condensed numeral face (same number the plain money() helper formats).
function priceParts(value, currency) {
  const number = Number(value || 0);
  return {
    currency: currency || "USD",
    amount: number.toLocaleString(undefined, { minimumFractionDigits: number % 1 === 0 ? 0 : 2, maximumFractionDigits: 2 })
  };
}

function Price({ value, currency, className }) {
  const parts = priceParts(value, currency);
  return h("span", { className: className ? `m3s-price ${className}` : "m3s-price", "aria-label": money(value, currency) },
    h("sup", { className: "m3-chrome", "aria-hidden": "true" }, parts.currency),
    h("b", { className: "m3-chrome m3-brushed", "aria-hidden": "true" }, parts.amount)
  );
}

// ── presentational pieces ─────────────────────────────────────────────────
function StatusNote({ status, tone = "muted" }) {
  return h("div", { className: "m3s-live", role: "status", "aria-live": "polite" },
    status ? h("p", { className: `m3s-note is-${tone}` }, h("i", { className: "m3-dot is-sm", "aria-hidden": "true" }), h("span", null, status)) : null
  );
}

function Brand({ onClick }) {
  return h("button", { className: "m3s-brand", type: "button", onClick, "aria-label": "M3LOUF German Auto Parts" },
    h(Logo, { className: "m3s-logo", alt: "" })
  );
}

function SectionHead({ title, children, id }) {
  return h("div", { className: "m3s-sechead" },
    h(Slashes),
    h("h2", { id, className: "m3-chrome m3-brushed" }, title),
    h("span", { className: "m3s-rule", "aria-hidden": "true" }),
    children
  );
}

// Fitment-scan frame drawn over the product photo (brackets, rulers, sweep
// line, reticle). Every label comes from the featured part's own data.
function ScanHud({ part, aimAtProjector, t }) {
  const L = 92, R = 798, T = 158, B = 440;
  const px = aimAtProjector ? 316 : 445;
  const py = aimAtProjector ? 283 : 299;
  const ox = aimAtProjector ? 702 : 640;
  const oy = aimAtProjector ? 322 : 330;
  const sx = 480;
  const ticks = [];
  for (let x = L + 50, i = 0; x <= R - 50; x += 10, i++) {
    const len = i % 5 === 0 ? 7 : 3.5;
    ticks.push(h("line", { key: `tx${x}`, x1: x, y1: T, x2: x, y2: T + len }));
    ticks.push(h("line", { key: `bx${x}`, x1: x, y1: B, x2: x, y2: B - len }));
  }
  for (let y = T + 46, i = 0; y <= B - 46; y += 10, i++) {
    const len = i % 5 === 0 ? 7 : 3.5;
    ticks.push(h("line", { key: `ly${y}`, x1: L, y1: y, x2: L + len, y2: y }));
    ticks.push(h("line", { key: `ry${y}`, x1: R, y1: y, x2: R - len, y2: y }));
  }
  const ring = [];
  for (let a = 0; a < 360; a += 10) {
    const c = Math.cos(a * Math.PI / 180), s = Math.sin(a * Math.PI / 180);
    const r1 = 46, r2 = a % 30 === 0 ? 53 : 49.5;
    ring.push(h("line", { key: a, x1: px + r1 * c, y1: py + r1 * s, x2: px + r2 * c, y2: py + r2 * s }));
  }
  const name = String(part?.name || "").toUpperCase();
  const label = name.length > 26 ? `${name.slice(0, 25)}…` : name;
  const oem = part?.oemNumber ? String(part.oemNumber) : "";
  const pass = part ? String(part.internalCode || part.id || "") : "";
  const fit = part?.donorCar ? String(part.donorCar).toUpperCase().slice(0, 28) : "";
  return h("svg", { className: "m3s-hud", viewBox: "0 0 880 587", preserveAspectRatio: "xMidYMid meet", "aria-hidden": "true", focusable: "false" },
    h("defs", null,
      h("linearGradient", { id: "m3s-scan", x1: 0, y1: 0, x2: 1, y2: 0 },
        h("stop", { offset: 0, stopColor: "#ee3320", stopOpacity: 0 }),
        h("stop", { offset: 1, stopColor: "#ee3320", stopOpacity: 0.15 })),
      h("linearGradient", { id: "m3s-sv", x1: 0, y1: 0, x2: 0, y2: 1 },
        h("stop", { offset: 0, stopColor: "#fff", stopOpacity: 0 }),
        h("stop", { offset: 0.12, stopColor: "#fff" }),
        h("stop", { offset: 0.88, stopColor: "#fff" }),
        h("stop", { offset: 1, stopColor: "#fff", stopOpacity: 0 })),
      h("mask", { id: "m3s-svm" }, h("rect", { x: sx - 110, y: T, width: 130, height: B - T, fill: "url(#m3s-sv)" })),
      h("filter", { id: "m3s-hg", x: "-50%", y: "-50%", width: "200%", height: "200%" }, h("feGaussianBlur", { stdDeviation: 4 }))
    ),
    h("g", { fill: "none", stroke: "#eef0f2", strokeWidth: 1.5, opacity: 0.9 },
      h("path", { d: `M${L} ${T + 34} V${T} H${L + 34}` }),
      h("path", { d: `M${R - 34} ${T} H${R} V${T + 34}` }),
      h("path", { d: `M${R} ${B - 34} V${B} H${R - 34}` }),
      h("path", { d: `M${L + 34} ${B} H${L} V${B - 34}` })
    ),
    h("g", { stroke: "rgba(255,255,255,.34)", strokeWidth: 0.7 }, ticks),
    h("g", { mask: "url(#m3s-svm)" }, h("rect", { x: sx - 100, y: T, width: 100, height: B - T, fill: "url(#m3s-scan)" })),
    h("line", { x1: sx, y1: T + 4, x2: sx, y2: B - 4, stroke: "#ee3320", strokeWidth: 4, filter: "url(#m3s-hg)" }),
    h("line", { x1: sx, y1: T + 4, x2: sx, y2: B - 4, stroke: "#ff7a5c", strokeWidth: 1.1 }),
    h("path", { d: `M${sx - 5} ${T - 2}h10l-5 7Z M${sx - 5} ${B + 2}h10l-5-7Z`, fill: "#ff5a3c" }),
    h("g", { fill: "none", stroke: "#fff" },
      h("circle", { cx: px, cy: py, r: 30, strokeWidth: 0.8, opacity: 0.85 }),
      h("circle", { cx: px, cy: py, r: 41, strokeWidth: 0.7, strokeDasharray: "2 4", opacity: 0.55 }),
      h("g", { strokeWidth: 0.7, opacity: 0.6 }, ring),
      h("path", { d: `M${px - 30} ${py}h-9M${px + 30} ${py}h9M${px} ${py - 30}v-9M${px} ${py + 30}v9`, strokeWidth: 1 })
    ),
    h("circle", { cx: px, cy: py, r: 9, fill: "rgba(255,255,255,.16)" }),
    h("circle", { cx: px, cy: py, r: 3.4, fill: "#fff" }),
    part && h("g", { className: "m3s-hud-text" },
      h("path", { d: `M${px - 17} ${py - 52} L262 118 H128`, fill: "none", stroke: "rgba(255,255,255,.75)", strokeWidth: 1 }),
      h("rect", { x: 125, y: 115, width: 6, height: 6, fill: "#fff" }),
      h("text", { x: 128, y: 104, className: "m3s-hud-title", fill: "#fff" }, label),
      isBenchChecked(part) && h("text", { x: 140, y: 136, className: "m3s-hud-sub", fill: "#a9adb3" }, t("sf.hudBench", "BENCH-CHECKED")),
      oem && h("g", null,
        h("circle", { cx: ox, cy: oy, r: 15, fill: "none", stroke: "rgba(244,185,11,.55)", strokeWidth: 0.8 }),
        h("circle", { cx: ox, cy: oy, r: 9, fill: "rgba(244,185,11,.18)" }),
        h("circle", { cx: ox, cy: oy, r: 3.4, fill: "#f4b90b" }),
        h("path", { d: `M${ox + 2} ${oy - 15} L728 118 H846`, fill: "none", stroke: "rgba(244,185,11,.8)", strokeWidth: 1 }),
        h("rect", { x: 843, y: 115, width: 6, height: 6, fill: "#f4b90b" }),
        h("text", { x: 846, y: 104, textAnchor: "end", className: "m3s-hud-title", fill: "#f4b90b" }, t("sf.hudOem", "OEM VERIFIED")),
        h("text", { x: 834, y: 136, textAnchor: "end", className: "m3s-hud-sub", fill: "#a9adb3" }, oem)
      ),
      h("text", { x: L + 12, y: B - 12, className: "m3s-hud-read", fill: "#74777d" }, t("sf.hudScan", "FITMENT SCAN")),
      pass && h("text", { x: R - 12, y: B - 12, textAnchor: "end", className: "m3s-hud-read", fill: "#74777d" }, t("sf.hudPassport", "PASSPORT #{code}", { code: pass }).slice(0, 32)),
      fit && h("text", { x: L + 12, y: T + 20, className: "m3s-hud-read", fill: "#74777d" }, fit)
    )
  );
}

// A listing photo that fails to load shows the same placeholder as a part without one.
function PartImage({ src, alt, className, lazy, fallback }) {
  const [failedSrc, setFailedSrc] = useState("");
  if (!src || failedSrc === src) return fallback;
  return h("img", { className, src, alt, loading: lazy ? "lazy" : undefined, onError: () => setFailedSrc(src) });
}

function PartCard({ part, index, inCart, addToCart, t }) {
  const imageUrl = firstPartImage(part);
  const showImg = looksLikeHeadlight(part);
  const cardIndex = Number.isFinite(index) ? String(index + 1).padStart(2, "0") : null;
  return h(Panel, { as: "article", className: "m3s-card", cut: 14 },
    h("div", { className: "m3s-card-media" },
      cardIndex && h("span", { className: "m3s-card-idx", "aria-hidden": "true" }, cardIndex),
      h("div", { className: "m3s-card-tags" },
        h("span", { className: "m3-tag" }, partTag(part, t)),
        isBenchChecked(part) && h("span", { className: "m3-tag is-gold" }, t("sf.bench", "Bench"))
      ),
      h(PartImage, {
        src: imageUrl || (showImg ? headlightAsset : ""),
        alt: part.name,
        lazy: true,
        fallback: h("span", { className: "m3s-card-ph m3-chrome m3-brushed", "aria-hidden": "true" }, partVisualLabel(part))
      })
    ),
    h("div", { className: "m3s-card-body" },
      h("span", { className: "m3-mono m3s-card-code" }, part.internalCode || part.oemNumber || t("sf.germanPart", "German part")),
      h("h3", { className: "m3s-card-title" }, part.name),
      h("p", { className: "m3s-card-fit" }, partFitment(part, t)),
      h("div", { className: "m3s-card-meta" },
        h(Price, { value: part.salePrice, currency: part.currency }),
        h("span", { className: "m3s-stock" },
          h("i", { className: `m3-dot is-sm ${stockTone(part) || "is-off"}`, "aria-hidden": "true" }),
          partAvailability(part, t))
      )
    ),
    h("div", { className: "m3s-card-actions" },
      h("a", { className: "m3-btn is-sm", href: passportHref(part) }, t("sf.passport", "Passport")),
      h("button", { className: "m3-btn is-red is-sm", type: "button", onClick: () => addToCart(part) },
        inCart > 0 ? t("store.addAnother", "Add another") : t("store.addToCart", "Add to cart")
      )
    )
  );
}

function Stepper({ partId, quantity, updateQuantity, t }) {
  return h("div", { className: "m3s-stepper" },
    h("button", { type: "button", onClick: () => updateQuantity(partId, -1), "aria-label": t("sf.decrease", "Decrease quantity") }, h(M3Icon, { name: "minus", size: 16 })),
    h("span", { className: "m3-num", "aria-live": "polite" }, quantity),
    h("button", { type: "button", onClick: () => updateQuantity(partId, 1), "aria-label": t("sf.increase", "Increase quantity") }, h(M3Icon, { name: "plus", size: 16 }))
  );
}

function CartRows({ cartRows, updateQuantity, t }) {
  if (cartRows.length === 0) {
    return h("div", { className: "m3-empty" },
      h(M3Icon, { name: "cart" }),
      h("span", null, t("store.emptyCart", "Your selected German parts will appear here."))
    );
  }
  return h("div", { className: "m3s-cart-rows" },
    cartRows.map((item) => {
      const image = item.part ? (firstPartImage(item.part) || (looksLikeHeadlight(item.part) ? headlightAsset : "")) : "";
      return h("div", { className: "m3s-cart-row", key: item.partId },
        h("div", { className: "m3s-cart-thumb", "aria-hidden": "true" },
          h(PartImage, { src: image, alt: "", fallback: h("span", { className: "m3-chrome m3-brushed" }, item.part ? partVisualLabel(item.part) : "DE") })
        ),
        h("div", { className: "m3s-cart-row-copy" },
          h("strong", null, h("bdi", null, item.part?.name || t("sf.part", "Part"))),
          item.part && h("span", { className: "m3-mono" }, item.part.internalCode || item.part.oemNumber || ""),
          h("span", { className: "m3s-cart-line m3-num" }, money(item.lineTotal, item.part?.currency || "USD"))
        ),
        h(Stepper, { partId: item.partId, quantity: item.quantity, updateQuantity, t })
      );
    })
  );
}

// Promo code entry — sits in the order summary, above the totals, before the
// final confirm action. "Apply" asks the server to price the code (never
// computed client-side); "Remove" drops it and returns to full price.
function PromoCodeBox({ code, setCode, applied, applying, error, apply, remove, t }) {
  return h("div", { className: "m3s-promo" },
    h("span", { className: "m3s-promo-label" }, h(M3Icon, { name: "tag", size: 14 }), t("store.promoCode", "Promo code")),
    applied
      ? h("div", { className: "m3s-promo-applied" },
        h("div", { className: "m3s-promo-applied-row" },
          h("strong", { className: "m3-mono" }, applied.code),
          h("button", { className: "m3s-link", type: "button", onClick: remove },
            t("store.promoRemove", "Remove"))
        ),
        h("span", { className: "m3s-promo-note" }, t("store.promoAppliedNote", "Code applied — discount shown below."))
      )
      : h("div", { className: "m3s-promo-row" },
        h("input", {
          className: "m3-input",
          value: code,
          onChange: (event) => setCode(event.target.value),
          onKeyDown: (event) => event.key === "Enter" && apply(),
          placeholder: t("store.promoPlaceholder", "Enter code, e.g. WEB10"),
          "aria-label": t("store.promoCode", "Promo code")
        }),
        h("button", {
          className: "m3-btn is-sm",
          type: "button",
          onClick: apply,
          disabled: applying
        }, applying ? t("store.promoApplying", "Applying...") : t("store.promoApply", "Apply"))
      ),
    error && h(StatusNote, { status: error, tone: "warning" })
  );
}

function OrderSummary({ cartRows, cartTotal, actions, promo, t }) {
  const currency = cartRows[0]?.part?.currency || "USD";
  const applied = promo?.applied;
  return h(Panel, { as: "aside", className: "m3s-summary is-raised", cut: 18, ticks: "b" },
    h(PanelHead, { title: t("store.currentOrder", "Current order") }),
    h("div", { className: "m3s-summary-body" },
      cartRows.length === 0
        ? h("p", { className: "m3s-muted" }, t("store.emptyCart", "Your selected German parts will appear here."))
        : h("div", { className: "m3s-summary-lines" },
          cartRows.map((item) =>
            h("div", { className: "m3s-summary-line", key: item.partId },
              h("span", { dir: "auto" }, `${item.quantity}× ${item.part?.name || t("sf.part", "Part")}`),
              h("strong", { className: "m3-num" }, money(item.lineTotal, item.part?.currency || currency))
            )
          )
        ),
      promo && cartRows.length > 0 && h(PromoCodeBox, {
        code: promo.code,
        setCode: promo.setCode,
        applied,
        applying: promo.applying,
        error: promo.error,
        apply: promo.apply,
        remove: promo.remove,
        t
      }),
      applied && h("div", { className: "m3s-summary-discounted" },
        h("div", { className: "m3s-summary-line" },
          h("span", null, t("store.subtotal", "Subtotal")),
          h("strong", { className: "m3-num" }, money(applied.subtotal, currency))
        ),
        h("div", { className: "m3s-summary-line is-discount" },
          h("span", null, applied.label),
          h("strong", { className: "m3-num" }, `−${money(applied.discountAmount, currency)}`)
        )
      ),
      h("div", { className: "m3s-summary-total" },
        h("span", { className: "m3-eyebrow" }, t("store.total", "Total")),
        h("strong", { className: "m3-num m3-chrome m3-brushed" }, money(applied ? applied.total : cartTotal, currency))
      ),
      actions && actions.length > 0 && h("div", { className: "m3s-summary-actions" },
        actions.map((action, index) =>
          h("button", {
            key: index,
            className: action.variant === "primary" ? "m3-btn is-red is-lg" : "m3-btn",
            type: "button",
            onClick: action.onClick,
            disabled: action.disabled
          }, action.label)
        )
      )
    )
  );
}

function PageHead({ kicker, title }) {
  return h("div", { className: "m3s-pagehead" },
    h("span", { className: "m3s-kick" }, h(Slashes, { size: "lg" }), h("span", { className: "m3-eyebrow" }, kicker)),
    h("h1", { className: "m3-chrome m3-brushed" }, title)
  );
}

export function CustomerStorefrontView({
  api,
  user,
  initialApiBaseUrl,
  themeKey,
  languageKey,
  onTheme,
  onLanguage,
  onLogin,
  onLogout,
  t
}) {
  const [activeView, setActiveView] = useState("shop");
  const [consoleTab, setConsoleTab] = useState("vehicle");
  const [parts, setParts] = useState([]);
  const [cart, setCart] = useState([]);
  const [search, setSearch] = useState("");
  const [pendingScroll, setPendingScroll] = useState("");
  const [loginOpen, setLoginOpen] = useState(false);
  const [customerName, setCustomerName] = useState(user?.fullName || "");
  const [customerPhone, setCustomerPhone] = useState("");
  const [customerEmail, setCustomerEmail] = useState("");
  const [shippingAddressLine1, setShippingAddressLine1] = useState("");
  const [shippingAddressLine2, setShippingAddressLine2] = useState("");
  const [shippingCity, setShippingCity] = useState("");
  const [shippingRegion, setShippingRegion] = useState("");
  const [shippingPostalCode, setShippingPostalCode] = useState("");
  const [shippingCountry, setShippingCountry] = useState("Lebanon");
  const [deliveryInstructions, setDeliveryInstructions] = useState("");
  const [paymentMethod, setPaymentMethod] = useState(paymentGatewayOptions[0].value);
  const [paymentReference, setPaymentReference] = useState("");
  const [promoCode, setPromoCode] = useState("");
  const [promoApplied, setPromoApplied] = useState(null);
  const [promoError, setPromoError] = useState("");
  const [promoLoading, setPromoLoading] = useState(false);
  const [requestPartId, setRequestPartId] = useState("");
  const [requestPartName, setRequestPartName] = useState("");
  const [requestOemNumber, setRequestOemNumber] = useState("");
  const [requestVehicleDetails, setRequestVehicleDetails] = useState("");
  const [requestQuantity, setRequestQuantity] = useState("1");
  const [requestNotes, setRequestNotes] = useState("");
  const [requestMatches, setRequestMatches] = useState([]);
  const [requestImageName, setRequestImageName] = useState("");
  const [status, setStatus] = useState("");
  const [isLoading, setIsLoading] = useState(false);
  const isSignedIn = Boolean(user);

  useEffect(() => {
    if (user?.fullName && !customerName.trim()) {
      setCustomerName(user.fullName);
    }
  }, [customerName, user]);

  useEffect(() => {
    if (user) setLoginOpen(false);
  }, [user]);

  // Escape closes the sign-in dialog.
  useEffect(() => {
    if (!loginOpen) return undefined;
    const onKey = (event) => { if (event.key === "Escape") setLoginOpen(false); };
    window.addEventListener("keydown", onKey);
    return () => window.removeEventListener("keydown", onKey);
  }, [loginOpen]);

  const load = useCallback(async () => {
    setIsLoading(true);
    setStatus(t("store.loadingParts", "Loading available parts..."));
    try {
      const query = search.trim() ? `&search=${encodeURIComponent(search.trim())}` : "";
      setParts(await api.get(`/api/web-catalog/parts?page=1&pageSize=160${query}`));
      setStatus(t("store.partsLoaded", "Available parts loaded."));
    } catch (error) {
      setStatus(error.message || t("store.partsLoadError", "Could not load parts."));
    } finally {
      setIsLoading(false);
    }
  }, [api, search, t]);

  useEffect(() => { load(); }, [load]);

  const cartRows = useMemo(() => cart.map((item) => {
    const part = parts.find((row) => row.id === item.partId) || item.part;
    return {
      ...item,
      part,
      lineTotal: (part?.salePrice || 0) * item.quantity
    };
  }), [cart, parts]);
  const cartTotal = useMemo(() => cartRows.reduce((sum, item) => sum + item.lineTotal, 0), [cartRows]);
  const cartItemCount = cartRows.reduce((sum, item) => sum + item.quantity, 0);
  const cartCurrency = cartRows[0]?.part?.currency || "USD";
  const featuredPart = useMemo(() => pickFeatured(parts), [parts]);

  // scroll to top on view change (unless we are aiming at a section)
  useEffect(() => {
    if (pendingScroll) return;
    window.scrollTo({ top: 0, behavior: "smooth" });
  }, [activeView]); // eslint-disable-line react-hooks/exhaustive-deps

  // scroll to a section once the shop view has rendered
  useEffect(() => {
    if (!pendingScroll) return;
    const element = document.getElementById(pendingScroll);
    if (element) element.scrollIntoView({ behavior: "smooth", block: "start" });
    setPendingScroll("");
  }, [pendingScroll, parts]);

  const goShop = useCallback(() => setActiveView("shop"), []);
  const openLogin = useCallback(() => setLoginOpen(true), []);
  const closeLogin = useCallback(() => setLoginOpen(false), []);

  const goSection = useCallback((id) => {
    setActiveView("shop");
    setPendingScroll(id);
  }, []);

  const goCheckout = useCallback(() => {
    if (cartRows.length === 0) {
      setActiveView("shop");
      return;
    }
    if (!isSignedIn) {
      setStatus(t("store.signInToCheckout", "Sign in to checkout."));
      setLoginOpen(true);
      return;
    }
    setActiveView("checkout");
  }, [cartRows.length, isSignedIn, t]);

  const handleNav = useCallback((item) => {
    if (item.kind === "section") {
      goSection(`m3s-${item.key}`);
      return;
    }
    setActiveView(item.key);
  }, [goSection]);

  const addToCart = useCallback((part) => {
    setCart((current) => {
      const existing = current.find((item) => item.partId === part.id);
      if (existing) {
        return current.map((item) =>
          item.partId === part.id
            ? { ...item, quantity: Math.min(item.quantity + 1, part.availableQuantity || item.quantity + 1), part }
            : item
        );
      }
      return [...current, { partId: part.id, quantity: 1, part }];
    });
    setStatus(t("store.addedToCart", "{name} added to cart.", { name: part.name }));
  }, [t]);

  const updateQuantity = useCallback((partId, delta) => {
    setCart((current) => current.flatMap((item) => {
      if (item.partId !== partId) return [item];
      const available = item.part?.availableQuantity || item.quantity + 1;
      const quantity = Math.min(Math.max(item.quantity + delta, 0), available);
      return quantity === 0 ? [] : [{ ...item, quantity }];
    }));
  }, []);

  // Asks the server to price a promo code against the current cart. Never
  // computes the discount locally — only displays what the server returns.
  // Uses a quote sub-route next to /checkout so applying a code cannot place
  // a real order; the code itself is only sent to /checkout at final confirm.
  const applyPromoCode = useCallback(async () => {
    const code = promoCode.trim();
    if (!code) {
      setPromoError(t("store.promoEnterCode", "Enter a promo code first."));
      return;
    }
    if (cart.length === 0) {
      setPromoError(t("store.addPartsFirst", "Add parts to the cart first."));
      return;
    }

    setPromoLoading(true);
    setPromoError("");
    try {
      const quote = await api.post("/api/web-catalog/checkout/quote", {
        promoCode: code,
        items: cart.map((item) => ({ partId: item.partId, quantity: item.quantity }))
      });
      const subtotal = pickFirst(quote, ["subtotal", "subTotal", "subtotalAmount"]);
      const discountAmount = pickFirst(quote, ["discountAmount", "discount"]);
      const total = pickFirst(quote, ["totalAmount", "total"]);
      if (discountAmount === "" || total === "") {
        throw new Error(t("store.promoNotReady", "Promo pricing isn't available yet. Your code will still be checked when you complete checkout."));
      }
      setPromoApplied({
        code,
        subtotal: subtotal === "" ? cartTotal : Number(subtotal),
        discountAmount: Number(discountAmount),
        total: Number(total),
        label: promoDiscountLabel(code, quote, t)
      });
    } catch (error) {
      setPromoApplied(null);
      setPromoError(error.message || t("store.promoInvalid", "That code is invalid or expired."));
    } finally {
      setPromoLoading(false);
    }
  }, [api, promoCode, cart, cartTotal, t]);

  const removePromoCode = useCallback(() => {
    setPromoApplied(null);
    setPromoError("");
    setPromoCode("");
  }, []);

  const checkout = useCallback(async () => {
    if (!isSignedIn) {
      setStatus(t("store.signInToCheckout", "Sign in to checkout."));
      setLoginOpen(true);
      return;
    }
    if (cart.length === 0) {
      setStatus(t("store.addPartsFirst", "Add parts to the cart first."));
      setActiveView("shop");
      return;
    }
    if (!customerName.trim() || !customerPhone.trim()) {
      setStatus(t("store.enterNamePhone", "Enter your name and phone number."));
      return;
    }
    if (!shippingAddressLine1.trim() || !shippingCity.trim() || !shippingCountry.trim()) {
      setStatus(t("store.enterShipping", "Enter the shipping street, city, and country."));
      return;
    }

    setIsLoading(true);
    setStatus(t("store.preparingPayment", "Preparing secure payment order..."));
    try {
      const response = await api.post("/api/web-catalog/checkout", {
        customerName,
        customerPhone,
        customerEmail,
        shippingAddressLine1,
        shippingAddressLine2,
        shippingCity,
        shippingRegion,
        shippingPostalCode,
        shippingCountry,
        deliveryInstructions,
        paymentMethod,
        paymentReference,
        promoCode: promoApplied?.code || promoCode.trim() || undefined,
        items: cart.map((item) => ({ partId: item.partId, quantity: item.quantity }))
      });
      const orderDiscount = pickFirst(response, ["discountAmount", "discount"]);
      setCart([]);
      setPromoCode("");
      setPromoApplied(null);
      setPromoError("");
      await load();
      setStatus(t("store.orderCreated", "Order {invoice} created for {method}. Total {total}.", {
        invoice: response.invoiceNumber,
        method: paymentMethod,
        total: money(response.totalAmount)
      }) + (orderDiscount ? ` ${t("store.orderDiscountApplied", "Promo discount applied: {amount}.", { amount: money(orderDiscount) })}` : ""));
      setActiveView("shop");
    } catch (error) {
      setStatus(error.message || t("store.checkoutFailed", "Checkout failed."));
    } finally {
      setIsLoading(false);
    }
  }, [
    api, cart, customerEmail, customerName, customerPhone, deliveryInstructions,
    isSignedIn, load, paymentMethod, paymentReference, promoApplied, promoCode, shippingAddressLine1,
    shippingAddressLine2, shippingCity, shippingCountry, shippingPostalCode, shippingRegion, t
  ]);

  const runSearch = useCallback((value) => {
    if (value !== undefined) setSearch(value);
    setActiveView("shop");
  }, []);

  const selectMarque = useCallback((value) => {
    setSearch(value);
    setActiveView("shop");
  }, []);

  const findRequestMatches = useCallback(async (event) => {
    const image = event.target.files?.[0];
    if (!image) return;

    setRequestImageName(image.name);
    setIsLoading(true);
    setStatus(t("store.identifyingPart", "Reading the part photo..."));
    try {
      const formData = new FormData();
      formData.append("image", image);
      formData.append("hint", [requestPartName, requestOemNumber, requestVehicleDetails].filter(Boolean).join(" "));
      formData.append("limit", "8");
      const response = await api.postForm("/api/web-catalog/visual-search", formData);
      setRequestMatches(response.matches || []);
      setStatus(response.message || t("store.photoMatchesReady", "Photo matches are ready."));
    } catch (error) {
      setRequestMatches([]);
      setStatus(error.message || t("store.photoMatchFailed", "Could not read this photo."));
    } finally {
      setIsLoading(false);
    }
  }, [api, requestOemNumber, requestPartName, requestVehicleDetails, t]);

  const chooseRequestMatch = useCallback((match) => {
    setRequestPartId(String(match.partId || ""));
    setRequestPartName(match.partName || "");
    setRequestOemNumber(match.oemNumber || "");
    setStatus(t("store.partMatchSelected", "Catalog match selected. Add your contact details and send the request."));
  }, [t]);

  const submitPartRequest = useCallback(async () => {
    if (!isSignedIn) {
      setStatus(t("store.signInToRequest", "Sign in so we can track your part request."));
      setLoginOpen(true);
      return;
    }
    if (!customerName.trim() || !requestPartName.trim()) {
      setStatus(t("store.requestNamePartRequired", "Enter your name and the part you need."));
      return;
    }

    setIsLoading(true);
    setStatus(t("store.sendingPartRequest", "Sending your part request..."));
    try {
      const requestId = await api.post("/api/web-catalog/part-requests", {
        partId: requestPartId ? Number(requestPartId) : null,
        customerId: null,
        customerName: customerName.trim(),
        customerPhone: customerPhone.trim() || null,
        requestedPartName: requestPartName.trim(),
        requestedOemNumber: requestOemNumber.trim() || null,
        vehicleDetails: requestVehicleDetails.trim() || null,
        quantity: Math.max(1, Number(requestQuantity || 1)),
        notes: [
          "Reverse storefront request",
          requestImageName ? `Customer photo: ${requestImageName}` : "",
          requestNotes.trim()
        ].filter(Boolean).join("\n")
      });
      setRequestPartId("");
      setRequestPartName("");
      setRequestOemNumber("");
      setRequestVehicleDetails("");
      setRequestQuantity("1");
      setRequestNotes("");
      setRequestMatches([]);
      setRequestImageName("");
      setStatus(t("store.partRequestSent", "Request #{id} is in the workshop queue. We will follow up on WhatsApp.", { id: requestId }));
    } catch (error) {
      setStatus(error.message || t("store.partRequestFailed", "Could not send your part request."));
    } finally {
      setIsLoading(false);
    }
  }, [
    api, customerName, customerPhone, isSignedIn, requestImageName, requestNotes,
    requestOemNumber, requestPartId, requestPartName, requestQuantity, requestVehicleDetails, t
  ]);

  // ── header ────────────────────────────────────────────────────────────
  const renderHeader = () => h("header", { className: "m3s-nav" },
    h(Brand, { onClick: goShop }),
    h("nav", { className: "m3s-links", "aria-label": t("sf.storeNav", "Store navigation") },
      navItems.map((item) =>
        h("button", {
          key: item.key,
          className: activeView === item.key ? "m3s-link-nav is-on" : "m3s-link-nav",
          type: "button",
          "aria-current": activeView === item.key ? "page" : undefined,
          onClick: () => handleNav(item)
        }, t(`sf.nav.${item.key}`, item.label))
      )
    ),
    h("div", { className: "m3s-nav-r" },
      h("div", { className: "m3-seg m3s-lang", role: "group", "aria-label": t("settings.language", "Language") },
        languageOptions.map((language) =>
          h("button", {
            key: language.key,
            className: language.key === languageKey ? "is-on" : "",
            type: "button",
            "aria-pressed": language.key === languageKey,
            "aria-label": language.name,
            lang: language.key,
            onClick: () => onLanguage && onLanguage(language.key)
          }, h("i", null, languageLabels[language.key] || language.key.toUpperCase()))
        )
      ),
      isSignedIn
        ? h("button", { className: "m3-btn m3s-btn-user", type: "button", onClick: () => setActiveView("account"), "aria-label": t("store.account", "Account") },
          h(M3Icon, { name: "user" }), h("span", null, t("store.account", "Account")))
        : h("button", { className: "m3-btn m3s-btn-user", type: "button", onClick: openLogin, "aria-label": t("store.signIn", "Log in") },
          h(M3Icon, { name: "user" }), h("span", null, t("store.signIn", "Log in"))),
      h("button", { className: "m3-btn is-red m3s-btn-cart", type: "button", onClick: () => setActiveView("cart"), "aria-label": `${t("store.cart", "Cart")} ${cartItemCount}` },
        h(M3Icon, { name: "cart" }),
        h("span", null, t("store.cart", "Cart")),
        h("b", { className: "m3s-cartn" }, String(cartItemCount)),
        cartItemCount > 0 && h("span", { className: "m3s-cart-total m3-num" }, money(cartTotal, cartCurrency))
      )
    ),
    h("div", { className: "m3s-ruler", "aria-hidden": "true" })
  );

  // ── shop view ───────────────────────────────────────────────────────────
  const selectedMarque = marqueItems.find((marque) => marque.value.toLowerCase() === search.trim().toLowerCase());
  const findParts = () => {
    runSearch();
    setPendingScroll("m3s-catalog");
  };
  const onFindKey = (event) => { if (event.key === "Enter") findParts(); };

  const renderConsole = () => h(Panel, { id: "m3s-vehicle", className: "m3s-console is-raised", cut: 20, ticks: "b" },
    h("div", { className: "m3s-tabs", role: "tablist", "aria-label": t("sf.findPart", "Find a part") },
      consoleTabs.map((tab) =>
        h("button", {
          key: tab.key,
          className: consoleTab === tab.key ? "m3s-tab is-on" : "m3s-tab",
          type: "button",
          role: "tab",
          "aria-selected": consoleTab === tab.key,
          onClick: () => setConsoleTab(tab.key)
        }, h(M3Icon, { name: tab.icon }), h("span", null, t(`sf.tab.${tab.key}`, tab.label)))
      ),
      h("span", { className: "m3-mono m3s-hint" },
        h("i", { className: "m3-dot is-sm is-live", "aria-hidden": "true" }),
        t("sf.inView", "{count} parts in view", { count: parts.length }))
    ),
    consoleTab === "photo"
      ? h("div", { className: "m3s-fields is-photo", role: "tabpanel" },
        h("p", { className: "m3s-console-note" }, t("sf.uploadIntro", "Upload a counter photo, OEM marking, or vehicle clue. The workshop receives a structured request and can reply on WhatsApp.")),
        h("button", { className: "m3-btn is-red is-lg", type: "button", onClick: () => setActiveView("request") },
          h(M3Icon, { name: "camera" }), h("span", null, t("sf.uploadPhoto", "Upload a photo")))
      )
      : h("div", { className: consoleTab === "vehicle" ? "m3s-fields" : "m3s-fields is-single", role: "tabpanel" },
        consoleTab === "vehicle" && h("label", { className: "m3s-f is-act" },
          h("small", null, t("sf.marque", "Marque")),
          h("span", { className: "m3s-select" },
            h("select", {
              value: selectedMarque ? selectedMarque.value : "",
              onChange: (event) => selectMarque(event.target.value)
            },
              h("option", { value: "" }, t("sf.allMarques", "All marques")),
              marqueItems.map((marque) => h("option", { key: marque.value, value: marque.value }, marque.label))
            ),
            h(M3Icon, { name: "chevron-down", size: 14 })
          )
        ),
        h("label", { className: "m3s-f is-q" },
          h("small", null, consoleTab === "oem" ? t("sf.oemNumber", "OEM number") : t("sf.partOrVehicle", "Part or vehicle")),
          h("input", {
            value: search,
            onChange: (event) => setSearch(event.target.value),
            onKeyDown: onFindKey,
            placeholder: consoleTab === "oem" ? t("sf.oemExample", "e.g. 63117338699") : t("sf.partExample", "Left headlight, turbo hose…"),
            "aria-label": consoleTab === "oem" ? t("sf.oemNumber", "OEM number") : t("common.search", "Search")
          })
        ),
        h("button", { className: "m3-btn is-red is-lg", type: "button", onClick: findParts, disabled: isLoading },
          h(M3Icon, { name: "search" }), h("span", null, t("sf.findPart", "Find a part")))
      )
  );

  const renderScan = () => {
    const part = featuredPart;
    const imageUrl = part ? firstPartImage(part) : "";
    const headlight = part ? looksLikeHeadlight(part) : true;
    const photo = imageUrl || (headlight ? headlightAsset : "");
    return h("div", { className: "m3s-shot" },
      h("svg", { width: 0, height: 0, className: "m3s-defs", "aria-hidden": "true", focusable: "false" },
        h("filter", { id: "m3s-sharp", x: 0, y: 0, width: "100%", height: "100%", colorInterpolationFilters: "sRGB" },
          h("feGaussianBlur", { in: "SourceGraphic", stdDeviation: 1.1, result: "b" }),
          h("feComposite", { in: "SourceGraphic", in2: "b", operator: "arithmetic", k1: 0, k2: 1.8, k3: -0.8, k4: 0 })
        )
      ),
      h("div", { className: "m3s-floor", "aria-hidden": "true" }),
      h("div", { className: "m3s-stage" },
        h(PartImage, {
          className: "m3s-photo",
          src: photo,
          alt: part ? part.name : "",
          fallback: h("span", { className: "m3s-photo-ph m3-chrome m3-brushed", "aria-hidden": "true" }, part ? partVisualLabel(part) : "")
        }),
        h(ScanHud, { part, aimAtProjector: Boolean(photo) && headlight, t })
      ),
      part && h(Panel, { className: "m3s-plate is-raised", cut: 18, ticks: "b" },
        h("div", { className: "m3s-plate-in" },
          h("div", { className: "m3s-plate-info" },
            h("h3", { className: "m3-chrome m3-brushed" }, part.name),
            h("p", null,
              h("span", null, partFitment(part, t)),
              part.oemNumber && h("span", { className: "m3-mono m3s-oem" }, `OEM ${part.oemNumber}`)),
            h("div", { className: "m3s-plate-tags" },
              isBenchChecked(part) && h("span", { className: "m3-tag" }, h(M3Icon, { name: "check" }), t("sf.benchChecked", "Bench-checked")),
              h("a", { className: "m3-tag is-gold m3s-tag-link", href: passportHref(part) }, t("sf.nav.passport", "Part passport")),
              h("span", { className: `m3-tag ${stockTone(part)}` }, partAvailability(part, t)))
          ),
          h("div", { className: "m3s-plate-buy" },
            h(Price, { value: part.salePrice, currency: part.currency, className: "is-big" }),
            h("button", { className: "m3-btn is-red is-sm", type: "button", onClick: () => addToCart(part) }, t("store.addToCart", "Add to cart"))
          )
        )
      )
    );
  };

  const renderHero = () => h("section", { id: "m3s-top", className: "m3s-hero" },
    h("div", { className: "m3s-copy" },
      h("div", { className: "m3s-kick" }, h(Slashes, { size: "lg" }), h("span", { className: "m3-eyebrow" }, t("sf.heroKicker", "Used German auto parts · Lebanon"))),
      h("h1", { className: "m3s-h1" }, h("span", null, t("sf.hero1", "Genuine German")), h("span", null, t("sf.hero2", "auto parts."))),
      h("div", { className: "m3s-swoosh", "aria-hidden": "true" }),
      h("p", { className: "m3s-ar", lang: "ar", dir: "rtl" }, "بيع جميع قطع السيارات ", h("b", null, "الألمانية المستعملة")),
      h("p", { className: "m3s-lede" }, h("b", null, t("sf.ledeLead", "Bench-checked. OEM verified.")), " ", t("sf.lede", "Every part carries a passport, so you know the car it came from before it goes on yours.")),
      renderConsole()
    ),
    renderScan()
  );

  const renderMarques = () => h("section", { id: "m3s-marques", className: "m3s-marques", "aria-labelledby": "m3s-marques-title" },
    h(SectionHead, { title: t("sf.nav.marques", "Shop by marque"), id: "m3s-marques-title" },
      h("button", { className: "m3s-all", type: "button", onClick: () => { selectMarque(""); setPendingScroll("m3s-catalog"); } },
        h("span", null, t("sf.allParts", "All German parts")), h(M3Icon, { name: "arrow-right", size: 15 }))
    ),
    h("div", { className: "m3s-mgrid" },
      marqueItems.map((marque) => {
        const on = marque.value.toLowerCase() === search.trim().toLowerCase();
        return h("button", {
          key: marque.value,
          className: on ? "m3-pn m3s-mq is-on" : "m3-pn m3s-mq",
          style: { "--m3-c": "16px" },
          type: "button",
          "aria-pressed": on,
          onClick: () => { selectMarque(marque.value); setPendingScroll("m3s-catalog"); }
        },
          h("span", { className: "m3s-mq-ghost", "aria-hidden": "true" }, marque.ghost),
          h("span", { className: "m3s-mq-go", "aria-hidden": "true" }, h(M3Icon, { name: "arrow-right", size: 13 })),
          h("b", { className: "m3-chrome m3-brushed" }, marque.label),
          h("small", null, on && h("i", { className: "m3-dot is-sm", "aria-hidden": "true" }), on ? t("sf.filterOn", "Filter on") : t("store.browseParts", "Browse parts")),
          h("em", null, marque.models)
        );
      })
    )
  );

  const renderCatalog = () => h("section", { id: "m3s-catalog", className: "m3s-catalog", "aria-labelledby": "m3s-catalog-title" },
    h(SectionHead, { title: search.trim() ? t("sf.searchTitle", "{term} parts", { term: search.trim() }) : t("sf.allParts", "All German parts"), id: "m3s-catalog-title" },
      h("span", { className: "m3-mono" }, t("sf.inView", "{count} parts in view", { count: parts.length }))
    ),
    h("div", { className: "m3s-search" },
      h("label", { className: "m3s-searchbox" },
        h(M3Icon, { name: "search" }),
        h("input", {
          className: "m3-input",
          value: search,
          onChange: (event) => setSearch(event.target.value),
          onKeyDown: (event) => event.key === "Enter" && runSearch(),
          placeholder: t("sf.searchPlaceholder", "Search OEM code, marque, chassis, part name..."),
          "aria-label": t("common.search", "Search")
        })
      ),
      h("button", { className: "m3-btn is-red", type: "button", onClick: () => runSearch(), disabled: isLoading },
        isLoading ? t("store.searching", "Searching") : t("common.search", "Search")
      )
    ),
    h("p", { className: "m3s-catalog-note" }, t("sf.catalogNote", "Every listing carries a part passport — fitment, condition & provenance.")),
    h(StatusNote, { status }),
    h("div", { className: "m3s-grid" },
      isLoading && parts.length === 0 && [0, 1, 2, 3, 4, 5].map((n) =>
        h("div", { className: "m3-pn m3s-card is-skel", key: `sk${n}`, style: { "--m3-c": "14px" }, "aria-hidden": "true" },
          h("span", { className: "m3-skel m3s-skel-media" }),
          h("div", { className: "m3s-card-body" },
            h("span", { className: "m3-skel", style: { width: "40%" } }),
            h("span", { className: "m3-skel", style: { width: "80%", height: "20px" } }),
            h("span", { className: "m3-skel", style: { width: "55%" } }))
        )
      ),
      parts.map((part, index) => {
        const inCart = cartRows.find((item) => item.partId === part.id)?.quantity || 0;
        return h(PartCard, { key: part.id, part, index, inCart, addToCart, t });
      }),
      parts.length === 0 && !isLoading && h("div", { className: "m3-empty m3s-empty" },
        h(M3Icon, { name: "search" }),
        h("b", null, t("store.noPartsMatch", "No parts matched that search.")),
        h("span", null, t("store.trySearch", "Try a German marque, OEM number, internal code, or part name."))
      )
    )
  );

  const passportRows = [
    [t("sf.oemNumber", "OEM number"), "63117338701", true],
    [t("sf.fitment", "Fitment"), t("sf.sampleFitment", "BMW F30 Pre-LCI · Right · 2012–2015")],
    [t("sf.condition", "Condition"), t("sf.sampleCondition", "Used · bench-tested · no lens fade")],
    [t("sf.provenance", "Provenance"), t("sf.sampleProvenance", "Donor: F30 320i · half-cut #HC-2231")],
    [t("sf.warranty", "Warranty"), t("sf.sampleWarranty", "14-day fitment guarantee")]
  ];
  const renderPassportShowcase = () => h("section", { id: "m3s-passport", className: "m3s-passport", "aria-labelledby": "m3s-passport-title" },
    h(Panel, { className: "m3s-passport-visual", cut: 18, ticks: "both" },
      h("span", { className: "m3-tag is-gold m3s-passport-badge" }, t("sf.nav.passport", "Part passport")),
      h("img", { src: headlightAsset, alt: t("sf.sampleAlt", "Bi-Xenon headlight, bench-checked") })
    ),
    h("div", { className: "m3s-passport-body" },
      h("span", { className: "m3s-kick" }, h(Slashes), h("span", { className: "m3-eyebrow" }, t("sf.verify", "Verify before you buy"))),
      h("h2", { id: "m3s-passport-title", className: "m3s-title m3-chrome m3-brushed" }, t("sf.passportTitle", "Every part carries a passport")),
      h("p", { className: "m3s-lede" }, t("sf.passportBody", "No guesswork. Fitment, condition and provenance are documented and bench-checked before a listing goes live.")),
      h("span", { className: "m3-mono m3s-sample" }, t("sf.sample", "SAMPLE PASSPORT")),
      h("dl", { className: "m3s-passport-table" },
        passportRows.map(([term, value, mono]) =>
          h("div", { className: "m3s-passport-row", key: term }, h("dt", null, term), h("dd", { className: mono ? "m3-mono" : undefined }, value))
        )
      )
    )
  );

  const renderTrust = () => h("section", { id: "m3s-trust", className: "m3s-trust", "aria-label": t("sf.why", "Why M3LOUF") },
    h(Panel, { className: "m3s-trust-strip", cut: 18 },
      trustItems.map((item) =>
        h("div", { className: "m3s-trust-item", key: item.title },
          h("span", { className: "m3-tile is-gold" }, h(M3Icon, { name: item.icon })),
          h("div", null, h("h3", null, t(`sf.trust.${item.key}`, item.title)), h("p", null, t(`sf.trust.${item.key}Body`, item.body)))
        )
      )
    )
  );

  const renderShop = () => h("div", null,
    renderHero(),
    renderMarques(),
    renderCatalog(),
    renderPassportShowcase(),
    renderTrust()
  );

  // ── cart view ─────────────────────────────────────────────────────────
  const promoProps = {
    code: promoCode,
    setCode: setPromoCode,
    applied: promoApplied,
    applying: promoLoading,
    error: promoError,
    apply: applyPromoCode,
    remove: removePromoCode
  };

  const renderCart = () => h("section", { className: "m3s-page" },
    h(PageHead, { kicker: t("store.currentOrder", "Current order"), title: t("store.cart", "Cart") }),
    h("div", { className: "m3s-layout" },
      h(Panel, { className: "m3s-cartpanel", cut: 18 },
        h(PanelHead, { title: t("store.itemCount", "{count} items", { count: cartItemCount }) }),
        h("div", { className: "m3s-panel-body" }, h(CartRows, { cartRows, updateQuantity, t }))
      ),
      h(OrderSummary, {
        cartRows, cartTotal,
        actions: [
          {
            label: isSignedIn ? t("store.checkout", "Checkout") : t("store.signInToOrder", "Sign in to checkout"),
            onClick: goCheckout,
            variant: "primary",
            disabled: cartRows.length === 0
          },
          { label: t("store.continueShopping", "Continue shopping"), onClick: goShop }
        ],
        promo: promoProps,
        t
      })
    )
  );

  // ── checkout view ───────────────────────────────────────────────────────
  const field = (label, input) => h("label", { className: "m3-field" }, h("span", null, label), input);
  const renderCheckout = () => h("section", { className: "m3s-page" },
    h(PageHead, { kicker: t("store.checkout", "Checkout"), title: t("store.finishOrder", "Finish order") }),
    h("div", { className: "m3s-layout" },
      h("div", { className: "m3s-stack" },
        h(Panel, { className: "m3s-formpanel", cut: 18 },
          h(PanelHead, { title: t("store.contact", "Contact") }),
          h("div", { className: "m3s-panel-body" },
            h("div", { className: "m3s-form-grid two" },
              field(t("sf.name", "Name"), h("input", { value: customerName, onChange: (event) => setCustomerName(event.target.value), autoComplete: "name" })),
              field(t("sf.phone", "Phone"), h("input", { value: customerPhone, onChange: (event) => setCustomerPhone(event.target.value), autoComplete: "tel" }))
            ),
            h("div", { className: "m3s-form-grid" },
              field(t("sf.email", "Email"), h("input", { value: customerEmail, onChange: (event) => setCustomerEmail(event.target.value), autoComplete: "email" }))
            )
          )
        ),
        h(Panel, { className: "m3s-formpanel", cut: 18 },
          h(PanelHead, { title: t("store.shippingAddress", "Shipping address") }),
          h("div", { className: "m3s-panel-body" },
            h("div", { className: "m3s-form-grid" },
              field(t("sf.address1", "Address line 1"), h("input", { value: shippingAddressLine1, onChange: (event) => setShippingAddressLine1(event.target.value), autoComplete: "shipping address-line1" })),
              field(t("sf.address2", "Address line 2"), h("input", { value: shippingAddressLine2, onChange: (event) => setShippingAddressLine2(event.target.value), autoComplete: "shipping address-line2" }))
            ),
            h("div", { className: "m3s-form-grid two" },
              field(t("sf.city", "City"), h("input", { value: shippingCity, onChange: (event) => setShippingCity(event.target.value), autoComplete: "shipping address-level2" })),
              field(t("sf.region", "Region"), h("input", { value: shippingRegion, onChange: (event) => setShippingRegion(event.target.value), autoComplete: "shipping address-level1" }))
            ),
            h("div", { className: "m3s-form-grid two" },
              field(t("sf.postal", "Postal code"), h("input", { value: shippingPostalCode, onChange: (event) => setShippingPostalCode(event.target.value), autoComplete: "shipping postal-code" })),
              field(t("sf.country", "Country"), h("input", { value: shippingCountry, onChange: (event) => setShippingCountry(event.target.value), autoComplete: "shipping country-name" }))
            ),
            h("div", { className: "m3s-form-grid" },
              field(t("sf.delivery", "Delivery instructions"), h("textarea", { value: deliveryInstructions, onChange: (event) => setDeliveryInstructions(event.target.value) }))
            )
          )
        ),
        h(Panel, { className: "m3s-formpanel", cut: 18 },
          h(PanelHead, { title: t("store.paymentGateway", "Payment gateway") }),
          h("div", { className: "m3s-panel-body" },
            h("div", { className: "m3s-pay-options", role: "group", "aria-label": t("store.paymentGateway", "Payment gateway") },
              paymentGatewayOptions.map((option) =>
                h("button", {
                  key: option.value,
                  className: option.value === paymentMethod ? "m3s-pay is-on" : "m3s-pay",
                  type: "button",
                  "aria-pressed": option.value === paymentMethod,
                  onClick: () => setPaymentMethod(option.value)
                },
                  h("span", { className: "m3-tile is-sm" }, h(M3Icon, { name: option.icon })),
                  h("span", { className: "m3s-pay-copy" }, h("strong", null, option.title), h("span", null, t(`sf.pay.${option.icon}`, option.subtitle)))
                )
              )
            ),
            field(t("sf.payReference", "{method} reference", { method: paymentMethod.replace(" Gateway", "") }),
              h("input", { value: paymentReference, onChange: (event) => setPaymentReference(event.target.value) })
            ),
            h("p", { className: "m3s-muted" }, h(M3Icon, { name: "shield", size: 15 }), t("store.paymentNote", "Payment is confirmed through the selected gateway before fulfillment.")),
            h(StatusNote, { status }),
            h("button", {
              className: "m3-btn is-red is-lg is-block",
              type: "button",
              onClick: checkout,
              disabled: isLoading || cart.length === 0 || !isSignedIn
            }, t("store.payWith", "Pay with {method}", { method: paymentMethod.replace(" Gateway", "") }))
          )
        )
      ),
      h(OrderSummary, {
        cartRows, cartTotal,
        actions: [{ label: t("store.continueShopping", "Continue shopping"), onClick: goShop }],
        promo: promoProps,
        t
      })
    )
  );

  // ── find a part (reverse storefront) ────────────────────────────────────
  const renderRequest = () => h("section", { className: "m3s-page" },
    h(PageHead, { kicker: t("sf.requestKicker", "Reverse storefront"), title: t("sf.requestTitle", "Show us the part. We'll find it.") }),
    h("div", { className: "m3s-layout is-request" },
      h(Panel, { as: "article", className: "m3s-formpanel", cut: 18 },
        h(PanelHead, { title: t("sf.nav.request", "Part request") }),
        h("div", { className: "m3s-panel-body" },
          h("p", { className: "m3s-muted" },
            t("sf.uploadIntro", "Upload a counter photo, OEM marking, or vehicle clue. The workshop receives a structured request and can reply on WhatsApp.")),
          h("label", { className: "m3s-drop" },
            h("span", { className: "m3-tile is-red" }, h(M3Icon, { name: "camera" })),
            h("strong", null, requestImageName || t("sf.uploadPart", "Upload a part photo")),
            h("span", null, t("sf.uploadHint", "JPG, PNG, WebP, or HEIC. Add a clue first for better matching.")),
            h("input", { type: "file", accept: "image/*", onChange: findRequestMatches })
          ),
          h("div", { className: "m3s-form-grid two" },
            field(t("sf.requestedPart", "Requested part"), h("input", { value: requestPartName, onChange: (event) => setRequestPartName(event.target.value), placeholder: t("sf.partExample", "Left headlight, turbo hose…") })),
            field(t("sf.oemNumber", "OEM number"), h("input", { value: requestOemNumber, onChange: (event) => setRequestOemNumber(event.target.value), placeholder: t("sf.oemOptional", "Optional marking or OEM code") }))
          ),
          h("div", { className: "m3s-form-grid" },
            field(t("sf.vehicleDetails", "Vehicle details"), h("input", { value: requestVehicleDetails, onChange: (event) => setRequestVehicleDetails(event.target.value), placeholder: "2015 Mercedes W205 C200" }))
          ),
          h("div", { className: "m3s-form-grid two" },
            field(t("sf.yourName", "Your name"), h("input", { value: customerName, onChange: (event) => setCustomerName(event.target.value) })),
            field(t("sf.whatsappPhone", "WhatsApp phone"), h("input", { value: customerPhone, onChange: (event) => setCustomerPhone(event.target.value) }))
          ),
          h("div", { className: "m3s-form-grid two" },
            field(t("sf.quantity", "Quantity"), h("input", { type: "number", min: "1", value: requestQuantity, onChange: (event) => setRequestQuantity(event.target.value) })),
            field(t("sf.notes", "Notes"), h("textarea", { value: requestNotes, onChange: (event) => setRequestNotes(event.target.value), placeholder: t("sf.notesExample", "Side, color, engine code...") }))
          ),
          h(StatusNote, { status }),
          h("button", { className: "m3-btn is-red is-lg is-block", type: "button", disabled: isLoading, onClick: submitPartRequest },
            isSignedIn ? t("sf.sendRequest", "Send workshop request") : t("sf.signInToSend", "Sign in to send request")
          )
        )
      ),
      h(Panel, { as: "aside", className: "m3s-formpanel m3s-matches", cut: 18 },
        h(PanelHead, { title: requestMatches.length ? t("sf.possibleMatches", "Possible matches") : t("sf.shortlist", "Your shortlist appears here"), note: t("sf.tab.photo", "Picture search") }),
        h("div", { className: "m3s-panel-body" },
          h("p", { className: "m3s-muted" },
            t("sf.matchHelp", "Choosing a match helps the workshop reserve the exact catalog item. Leave it unselected when you are unsure.")),
          requestMatches.length === 0 && h("div", { className: "m3-empty" }, h(M3Icon, { name: "scan" })),
          requestMatches.map((match) =>
            h("button", {
              className: String(match.partId) === requestPartId ? "m3s-match is-on" : "m3s-match",
              key: match.partId,
              type: "button",
              "aria-pressed": String(match.partId) === requestPartId,
              onClick: () => chooseRequestMatch(match)
            },
              h("strong", null, `${match.internalCode} / ${match.partName}`),
              h("span", null, `${t("sf.available", "{count} available", { count: match.availableQuantity })} · ${money(match.salePrice, match.currency)}`),
              h("small", null, match.matchReason || t("sf.photoMatch", "Picture search match"))
            )
          )
        )
      )
    )
  );

  // ── account view ────────────────────────────────────────────────────────
  const renderLanguagePanel = () => h(Panel, { as: "article", className: "m3s-formpanel m3s-langpanel", cut: 16 },
    h("div", { className: "m3s-panel-body" }, h(LanguagePicker, { value: languageKey, onChange: onLanguage, t }))
  );
  const renderAccount = () => h("section", { className: "m3s-page" },
    h(PageHead, {
      kicker: isSignedIn ? t("store.account", "Account") : t("store.guestDriver", "Guest driver"),
      title: isSignedIn ? (user.fullName || t("store.driver", "Driver")) : t("store.signIn", "Sign in")
    }),
    isSignedIn
      ? h("div", { className: "m3s-account-grid" },
        h(Panel, { as: "article", className: "m3s-formpanel", cut: 16, ticks: "b" },
          h("div", { className: "m3s-panel-body" },
            h("div", { className: "m3s-account-card" },
              h("span", { className: "m3-av" }, initials(user.fullName)),
              h("div", null,
                h("small", { className: "m3-mono" }, `Role ID ${user.roleId ?? user.RoleId ?? 4}`),
                h("strong", null, user.fullName),
                h("span", null, user.email || user.username || "")
              )
            ),
            h("button", { className: "m3-btn is-block m3s-signout", type: "button", onClick: onLogout }, h(M3Icon, { name: "power" }), t("common.signOut", "Sign out"))
          )
        ),
        renderLanguagePanel()
      )
      : h("div", { className: "m3s-account-grid" },
        h(Panel, { as: "article", className: "m3s-formpanel", cut: 16, ticks: "b" },
          h("div", { className: "m3s-panel-body" },
            h("p", { className: "m3s-muted" }, t("store.signInToCheckout", "Sign in to checkout.")),
            h("button", { className: "m3-btn is-red is-lg is-block", type: "button", onClick: openLogin }, t("store.signIn", "Log in"))
          )
        ),
        renderLanguagePanel()
      )
  );

  // ── login dialog ────────────────────────────────────────────────────────
  const renderLoginModal = () => h("div", { className: "m3s-overlay", onClick: closeLogin },
    h(Panel, {
      as: "div",
      className: "m3s-modal is-raised",
      cut: 22,
      ticks: "b",
      role: "dialog",
      "aria-modal": "true",
      "aria-label": t("store.signIn", "Sign in"),
      onClick: (event) => event.stopPropagation()
    },
      h("div", { className: "m3s-modal-visual" },
        h(Logo, { className: "m3s-logo", alt: "M3LOUF German Auto Parts" }),
        h("div", null,
          h("span", { className: "m3s-kick" }, h(Slashes), h("span", { className: "m3-eyebrow" }, t("sf.accounts", "Trade & retail accounts"))),
          h("h2", { className: "m3-chrome m3-brushed" }, t("sf.welcomeBack", "Welcome back")),
          h("p", null, t("sf.accountsBody", "Track orders, save your garage and check out faster with Areeba & Whish."))
        )
      ),
      h("div", { className: "m3s-modal-form" },
        h("button", { className: "m3-ibtn m3s-modal-close", type: "button", onClick: closeLogin, "aria-label": t("common.close", "Close") }, h(M3Icon, { name: "close", size: 18 })),
        h("h3", null, t("store.signIn", "Sign in")),
        h(LoginPanel, { initialApiBaseUrl, onLogin, t })
      )
    )
  );

  const panels = {
    shop: renderShop,
    cart: renderCart,
    checkout: renderCheckout,
    request: renderRequest,
    account: renderAccount
  };
  const renderActive = panels[activeView] || renderShop;
  const showCartBar = cartItemCount > 0 && activeView !== "cart" && activeView !== "checkout";

  return h("main", { className: "m3s" },
    renderHeader(),
    h("div", { className: "m3s-content" }, renderActive()),
    h("footer", { className: "m3s-foot" },
      h("div", { className: "m3s-foot-grid" },
        h("div", { className: "m3s-foot-brand" },
          h(Logo, { className: "m3s-logo is-foot", alt: "M3LOUF German Auto Parts" }),
          h("p", null, t("sf.footIntro", "The right part, bench-checked & ready to ship. Genuine and OEM spares for German marques."))
        ),
        h("div", { className: "m3s-foot-col" },
          h("strong", null, t("sf.shop", "Shop")),
          h("button", { className: "m3s-foot-link", type: "button", onClick: () => goSection("m3s-marques") }, t("sf.byMarque", "By marque")),
          h("button", { className: "m3s-foot-link", type: "button", onClick: () => goSection("m3s-catalog") }, t("sf.tab.oem", "By OEM number")),
          h("button", { className: "m3s-foot-link", type: "button", onClick: () => setActiveView("request") }, t("sf.tab.vehicle", "By vehicle"))
        ),
        h("div", { className: "m3s-foot-col" },
          h("strong", null, t("sf.support", "Support")),
          h("button", { className: "m3s-foot-link", type: "button", onClick: () => goSection("m3s-passport") }, t("sf.nav.passport", "Part passport")),
          h("button", { className: "m3s-foot-link", type: "button", onClick: () => goSection("m3s-trust") }, t("sf.foot.shield", "Fitment guarantee")),
          h("button", { className: "m3s-foot-link", type: "button", onClick: () => goSection("m3s-trust") }, t("sf.shipping", "Shipping"))
        ),
        h("div", { className: "m3s-foot-col" },
          h("strong", null, t("sf.checkout", "Checkout")),
          h("div", { className: "m3s-foot-pay" },
            h("div", null, h("b", null, "Areeba"), h("span", null, t("sf.secureCard", "Secure card"))),
            h("div", null, h("b", null, "Whish"), h("span", null, t("sf.walletPay", "Wallet pay")))
          )
        )
      ),
      h("div", { className: "m3s-strip" },
        h("div", { className: "m3s-tel" },
          h(M3Icon, { name: "phone" }),
          h(M3Icon, { name: "chat" }),
          phoneNumbers.map((number, index) =>
            [
              index > 0 && h("i", { key: `sep${index}`, className: "m3s-tel-sep", "aria-hidden": "true" }),
              h("a", { key: number, href: `tel:+961${number.replace(/\s/g, "")}`, className: "m3-num", dir: "ltr" }, number)
            ]
          )
        ),
        h("ul", { className: "m3s-ftrust" },
          footerTrust.map((item) =>
            h("li", { key: item.label }, h(M3Icon, { name: item.icon }), t(`sf.foot.${item.icon}`, item.label))
          )
        ),
        h("div", { className: "m3s-soc" },
          h(M3Icon, { name: "instagram" }), h(M3Icon, { name: "facebook" }), h(M3Icon, { name: "tiktok" }),
          h("span", { className: "m3-num" }, "Maalouf Cars & Parts")
        )
      ),
      h("div", { className: "m3s-foot-bottom" },
        h("span", null, "© 2026 Maalouf Auto Parts"),
        h("span", { className: "m3-mono" }, "M3LOUF · German Auto Parts")
      )
    ),
    showCartBar && h("div", { className: "m3s-cartbar", role: "region", "aria-label": t("store.cart", "Cart") },
      h("div", { className: "m3s-cartbar-info" },
        h("span", { className: "m3s-count" }, h(M3Icon, { name: "cart", size: 18 }), t("store.itemCount", "{count} items", { count: cartItemCount })),
        h("small", null, t("sf.foot.card", "Areeba & Whish at checkout"))
      ),
      h("button", { className: "m3-btn is-red is-lg", type: "button", onClick: goCheckout }, `${t("sf.checkout", "Checkout")} · ${money(cartTotal, cartCurrency)}`)
    ),
    loginOpen && renderLoginModal()
  );
}
