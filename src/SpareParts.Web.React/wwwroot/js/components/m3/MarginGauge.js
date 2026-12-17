import { h } from "../../core/react-runtime.js";

const CX = 130, CY = 122, R = 98, A0 = 150, SWEEP = 240;
const point = (angle, radius) => [CX + radius * Math.cos(angle * Math.PI / 180), CY + radius * Math.sin(angle * Math.PI / 180)];
const arc = (from, to, radius) => {
  const [x1, y1] = point(from, radius), [x2, y2] = point(to, radius);
  return `M${x1},${y1} A${radius},${radius} 0 ${to - from > 180 ? 1 : 0} 1 ${x2},${y2}`;
};

// Rev-counter style gauge for a 0–100% value. `ratio` is 0..1, or null when
// there is nothing to show yet (no sales today): the needle rests at zero.
export function MarginGauge({ ratio, label = "Margin" }) {
  const has = ratio !== null && ratio !== undefined && Number.isFinite(Number(ratio));
  const value = has ? Math.min(1, Math.max(0, Number(ratio))) : 0;
  const ticks = [];
  for (let i = 0; i <= 80; i++) {
    const angle = A0 + SWEEP * i / 80, major = i % 10 === 0, mid = i % 5 === 0, on = has && i / 80 <= value + .001;
    const [x1, y1] = point(angle, R - 12), [x2, y2] = point(angle, R - (major ? 27 : mid ? 21 : 17));
    ticks.push(h("line", { key: i, x1, y1, x2, y2, stroke: on ? (major ? "#fff" : "rgba(255,255,255,.8)") : "rgba(255,255,255,.17)", strokeWidth: major ? 1.7 : mid ? 1.1 : .7 }));
  }
  const at = A0 + SWEEP * value;
  const [ex, ey] = point(at, R);
  const [t1x, t1y] = point(at, R + 9), [t2x, t2y] = point(at - 3.4, R + 19), [t3x, t3y] = point(at + 3.4, R + 19);
  const scale = [[0, "0"], [.25, "25"], [.5, "50"], [.75, "75"], [1, "100"]].map(([p, text]) => {
    const [x, y] = point(A0 + SWEEP * p, R + 19);
    return h("text", { key: text, x, y: y + 3.5, textAnchor: "middle", fontFamily: "JetBrains Mono, Consolas, monospace", fontSize: 9, fill: "#6a6d74" }, text);
  });
  const shown = has ? Math.round(value * 100) : null;

  return h("div", { className: "m3-gauge" },
    h("svg", { viewBox: "0 0 260 216", role: "img", "aria-label": shown === null ? `${label}: no data` : `${label}: ${shown}%` },
      h("defs", null,
        h("linearGradient", { id: "m3g-arc", x1: 0, y1: 1, x2: 1, y2: 0 },
          h("stop", { offset: 0, stopColor: "#f4b90b" }), h("stop", { offset: .55, stopColor: "#ee3320" }), h("stop", { offset: 1, stopColor: "#ff7a5c" })),
        h("filter", { id: "m3g-glow", x: "-30%", y: "-30%", width: "160%", height: "160%" }, h("feGaussianBlur", { stdDeviation: 6 })),
        h("radialGradient", { id: "m3g-bg", cx: "50%", cy: "50%", r: "50%" },
          h("stop", { offset: .55, stopColor: "#000", stopOpacity: 0 }), h("stop", { offset: 1, stopColor: "#000", stopOpacity: .34 }))
      ),
      h("circle", { cx: CX, cy: CY, r: R + 4, fill: "url(#m3g-bg)" }),
      h("path", { d: arc(A0, A0 + SWEEP, R + 7), fill: "none", stroke: "rgba(255,255,255,.14)", strokeWidth: .8 }),
      h("path", { d: arc(A0, A0 + SWEEP, R), fill: "none", stroke: "rgba(255,255,255,.09)", strokeWidth: 7 }),
      value > .004 && h("path", { d: arc(A0, at, R), fill: "none", stroke: "#ee3320", strokeWidth: 11, filter: "url(#m3g-glow)", opacity: .85 }),
      value > .004 && h("path", { d: arc(A0, at, R), fill: "none", stroke: "url(#m3g-arc)", strokeWidth: 7 }),
      value > .004 && h("path", { d: arc(A0, at, R + 2.6), fill: "none", stroke: "rgba(255,255,255,.55)", strokeWidth: .7 }),
      h("g", null, ticks),
      h("path", { d: arc(A0, A0 + SWEEP, R - 46), fill: "none", stroke: "rgba(255,255,255,.10)", strokeWidth: .8, strokeDasharray: "1.5 4" }),
      h("path", { d: `M${t1x},${t1y} L${t2x},${t2y} L${t3x},${t3y} Z`, fill: has ? "#fff" : "#5c5f66" }),
      h("circle", { cx: ex, cy: ey, r: 6.2, fill: has ? "#fff" : "#2a2a2d", stroke: has ? "#ee3320" : "#5c5f66", strokeWidth: 2.4 }),
      h("g", null, scale)
    ),
    h("div", { className: "m3-gauge-val" },
      h("div", { className: "m3-gauge-num" },
        h("b", { className: "m3-chrome m3-brushed" }, shown === null ? "--" : String(shown)),
        h("sup", { className: "m3-chrome" }, "%")),
      h("small", null, label)
    )
  );
}
