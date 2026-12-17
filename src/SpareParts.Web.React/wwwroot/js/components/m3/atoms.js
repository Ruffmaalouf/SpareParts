import { h } from "../../core/react-runtime.js";

// Small brand atoms shared by every M3LOUF surface.

// The black / red / gold German slashes from the logo.
export function Slashes({ size }) {
  const className = size ? `m3-slashes is-${size}` : "m3-slashes";
  return h("span", { className, "aria-hidden": "true" }, h("i"), h("i"), h("i"));
}

// The shop wordmark (cut out of the shop card). Always rendered as an image so
// the brushed-chrome lettering stays exactly as printed.
export function Logo({ className, alt = "M3LOUF German Auto Parts" }) {
  return h("img", { className: className || "m3-logo", src: "/assets/m3louf-logo.png", alt, draggable: false });
}

// Chamfered smoked-glass panel. `ticks` adds the machined corner marks.
export function Panel({ as = "section", className, cut, ticks, children, ...rest }) {
  const style = cut ? { "--m3-c": `${cut}px`, ...(rest.style || {}) } : rest.style;
  return h(as, { ...rest, style, className: className ? `m3-pn ${className}` : "m3-pn" },
    ticks === "both" || ticks === "a" ? h("i", { className: "m3-tick-a", "aria-hidden": "true" }) : null,
    ticks === "both" || ticks === "b" ? h("i", { className: "m3-tick-b", "aria-hidden": "true" }) : null,
    children
  );
}

// Panel head: slashes + chrome title + optional mono note + right-aligned slot.
export function PanelHead({ title, note, children, className }) {
  return h("div", { className: className ? `m3-head ${className}` : "m3-head" },
    h(Slashes),
    h("h2", { className: "m3-chrome m3-brushed" }, title),
    note ? h("span", { className: "m3-mono" }, note) : null,
    children ? h("div", { className: "m3-head-end" }, children) : null
  );
}

export function initialsOf(name) {
  const words = String(name || "").trim().split(/\s+/).filter(Boolean);
  if (!words.length) return "--";
  if (words.length === 1) return words[0].slice(0, 2).toUpperCase();
  return (words[0][0] + words[words.length - 1][0]).toUpperCase();
}
