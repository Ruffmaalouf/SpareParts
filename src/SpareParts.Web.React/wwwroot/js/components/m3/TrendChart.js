import { h, useEffect, useRef, useState } from "../../core/react-runtime.js";

const H = 244;       // drawing height, including the date axis
const LEFT = 38;     // room for the value labels
const TOP = 26;
const BASE = 204;    // y of the zero line

function niceStep(rough) {
  if (!(rough > 0)) return 1;
  const power = Math.pow(10, Math.floor(Math.log10(rough)));
  const unit = rough / power;
  return (unit <= 1 ? 1 : unit <= 2 ? 2 : unit <= 2.5 ? 2.5 : unit <= 5 ? 5 : 10) * power;
}

function compact(value) {
  if (value >= 1e6) return `${+(value / 1e6).toFixed(1)}M`;
  if (value >= 1e3) return `${+(value / 1e3).toFixed(1)}K`;
  return String(+value.toFixed(0));
}

// Sales trend: glowing line over a hatched area, a dot per day, value grid,
// and slanted "peak" / "today" markers. `points` = [{ date, value }].
export function TrendChart({ points, symbol = "", formatValue, labels = {} }) {
  const hostRef = useRef(null);
  const [width, setWidth] = useState(0);

  useEffect(() => {
    const host = hostRef.current;
    if (!host) return undefined;
    const measure = () => setWidth(Math.max(0, Math.floor(host.clientWidth)));
    measure();
    if (typeof ResizeObserver !== "function") {
      window.addEventListener("resize", measure);
      return () => window.removeEventListener("resize", measure);
    }
    const observer = new ResizeObserver(measure);
    observer.observe(host);
    return () => observer.disconnect();
  }, []);

  const series = Array.isArray(points) ? points : [];
  const W = width;
  const content = [];

  if (W > 120 && series.length > 0) {
    const values = series.map((point) => Math.max(0, Number(point.value) || 0));
    const top = Math.max(...values);
    const step = niceStep((top || 1) / 3);
    const max = Math.max(step * 3, top) * 1.08;
    const right = W - 10;
    const n = values.length;
    const X = (index) => (n === 1 ? (LEFT + right) / 2 : LEFT + index * (right - LEFT) / (n - 1));
    const Y = (value) => BASE - (value / max) * (BASE - TOP);
    const pts = values.map((value, index) => [X(index), Y(value)]);

    let d = `M${pts[0][0]},${pts[0][1]}`;
    for (let i = 0; i < pts.length - 1; i++) {
      const p0 = pts[i - 1] || pts[i], p1 = pts[i], p2 = pts[i + 1], p3 = pts[i + 2] || p2, tension = .17;
      d += ` C${p1[0] + (p2[0] - p0[0]) * tension},${p1[1] + (p2[1] - p0[1]) * tension} ${p2[0] - (p3[0] - p1[0]) * tension},${p2[1] - (p3[1] - p1[1]) * tension} ${p2[0]},${p2[1]}`;
    }
    const x0 = pts[0][0], x1 = pts[n - 1][0];
    const area = `${d} L${x1},${BASE} L${x0},${BASE} Z`;
    const lastIndex = n - 1;
    const peakIndex = top > 0 ? values.indexOf(top) : -1;
    const showPeak = peakIndex >= 0 && peakIndex !== lastIndex;
    const format = typeof formatValue === "function" ? formatValue : (value) => `${symbol}${Math.round(value).toLocaleString()}`;

    content.push(h("defs", { key: "defs" },
      h("linearGradient", { id: "m3t-fill", x1: 0, y1: 0, x2: 0, y2: 1 },
        h("stop", { offset: 0, stopColor: "#ee3320", stopOpacity: .46 }), h("stop", { offset: .55, stopColor: "#ee3320", stopOpacity: .11 }), h("stop", { offset: 1, stopColor: "#ee3320", stopOpacity: 0 })),
      h("linearGradient", { id: "m3t-hfade", x1: 0, y1: 0, x2: 0, y2: 1 },
        h("stop", { offset: 0, stopColor: "#fff", stopOpacity: .9 }), h("stop", { offset: 1, stopColor: "#fff", stopOpacity: 0 })),
      h("pattern", { id: "m3t-hatch", width: 4, height: 4, patternUnits: "userSpaceOnUse" }, h("rect", { width: 1, height: 4, fill: "#ff8a70", opacity: .34 })),
      h("mask", { id: "m3t-hm" }, h("rect", { x: 0, y: 0, width: W, height: BASE, fill: "url(#m3t-hfade)" })),
      h("linearGradient", { id: "m3t-ln", x1: 0, y1: 0, x2: 1, y2: 0 },
        h("stop", { offset: 0, stopColor: "#8f1a0f" }), h("stop", { offset: .3, stopColor: "#ee3320" }), h("stop", { offset: 1, stopColor: "#ff8a70" })),
      h("filter", { id: "m3t-glow", x: "-10%", y: "-40%", width: "120%", height: "180%" }, h("feGaussianBlur", { stdDeviation: 5 })),
      h("filter", { id: "m3t-glow2", x: "-10%", y: "-40%", width: "120%", height: "180%" }, h("feGaussianBlur", { stdDeviation: 1.6 }))
    ));

    // grid: a hairline per day, a tick on the axis, three value lines
    const labelEvery = Math.max(1, Math.ceil(n / 8));
    const grid = [];
    pts.forEach((point, index) => {
      grid.push(h("line", { key: `v${index}`, x1: point[0], y1: TOP - 8, x2: point[0], y2: BASE, stroke: `rgba(255,255,255,${index % 2 ? .035 : .065})`, strokeWidth: .8 }));
      grid.push(h("line", { key: `t${index}`, x1: point[0], y1: BASE, x2: point[0], y2: BASE + 5, stroke: "rgba(255,255,255,.3)", strokeWidth: .8 }));
      const isLast = index === lastIndex;
      if (isLast || (index % labelEvery === 0 && lastIndex - index >= labelEvery * .6)) {
        const date = series[index].date ? new Date(series[index].date) : null;
        const text = isLast
          ? (labels.today || "TODAY")
          : date && !Number.isNaN(date.getTime())
            ? (index === 0 ? date.toLocaleDateString("en-GB", { day: "2-digit", month: "short" }).toUpperCase() : String(date.getDate()).padStart(2, "0"))
            : "";
        grid.push(h("text", { key: `d${index}`, x: point[0], y: BASE + 22, textAnchor: index === 0 ? "start" : isLast ? "end" : "middle", fontFamily: "JetBrains Mono, Consolas, monospace", fontSize: 9.5, letterSpacing: .6, fill: isLast ? "#a9adb3" : "#5c5f66" }, text));
      }
    });
    [1, 2, 3].forEach((k) => {
      const value = step * k;
      grid.push(h("line", { key: `h${k}`, x1: x0, y1: Y(value), x2: x1, y2: Y(value), stroke: "rgba(255,255,255,.07)", strokeWidth: .8, strokeDasharray: "2 5" }));
      grid.push(h("text", { key: `y${k}`, x: LEFT - 10, y: Y(value) + 3.5, textAnchor: "end", fontFamily: "JetBrains Mono, Consolas, monospace", fontSize: 9.5, fill: "#5c5f66" }, `${symbol}${compact(value)}`));
    });
    grid.push(h("line", { key: "base", x1: x0, y1: BASE, x2: x1, y2: BASE, stroke: "rgba(255,255,255,.22)", strokeWidth: .8 }));
    content.push(h("g", { key: "grid" }, grid));

    if (top > 0) {
      content.push(
        h("path", { key: "area", d: area, fill: "url(#m3t-fill)" }),
        h("g", { key: "hatch", mask: "url(#m3t-hm)" }, h("path", { d: area, fill: "url(#m3t-hatch)" })),
        h("path", { key: "g1", d, fill: "none", stroke: "#ee3320", strokeWidth: 6, filter: "url(#m3t-glow)", opacity: .8 }),
        h("path", { key: "g2", d, fill: "none", stroke: "#ff5a3c", strokeWidth: 3, filter: "url(#m3t-glow2)", opacity: .9 }),
        h("path", { key: "ln", d, fill: "none", stroke: "url(#m3t-ln)", strokeWidth: 2, strokeLinejoin: "round" }),
        h("path", { key: "hi", d, fill: "none", stroke: "#fff", strokeWidth: .6, opacity: .55 }),
        h("g", { key: "dots" }, pts.map((point, index) => (index === lastIndex || (showPeak && index === peakIndex)) ? null
          : h("circle", { key: index, cx: point[0], cy: point[1], r: 2.6, fill: "#0b0b0c", stroke: "#ff7a5c", strokeWidth: 1.3 })))
      );
    } else {
      content.push(h("text", { key: "none", x: (x0 + x1) / 2, y: (TOP + BASE) / 2, textAnchor: "middle", fontFamily: "Saira, Bahnschrift, sans-serif", fontSize: 11, letterSpacing: 2.6, fill: "#5c5f66" }, (labels.empty || "NO SALES IN THIS PERIOD").toUpperCase()));
    }

    const chip = (key, point, text, tone) => {
      const w = Math.max(84, text.length * 7.6 + 26);
      const flip = point[0] - w - 14 < LEFT;                // not enough room on the left: sit on the right
      const tx = flip ? point[0] + 12 : point[0] - w - 12;
      const ty = Math.max(2, tone === "gold" ? point[1] - 12 : point[1] - 40);
      return h("g", { key, transform: `translate(${tx},${ty})` },
        h("path", { d: `M8 0 H${w} L${w - 8} 24 H0 Z`, fill: tone === "gold" ? "rgba(244,185,11,.13)" : "rgba(12,12,14,.92)", stroke: tone === "gold" ? "rgba(244,185,11,.6)" : "rgba(255,255,255,.4)", strokeWidth: .9 }),
        h("text", { x: w / 2, y: 16.5, textAnchor: "middle", fontFamily: "Barlow Condensed, Bahnschrift, sans-serif", fontWeight: 600, fontSize: 13.5, letterSpacing: 1.2, fill: tone === "gold" ? "#f4b90b" : "#fff" }, text));
    };

    if (showPeak) {
      const peak = pts[peakIndex];
      content.push(
        h("line", { key: "pk-l", x1: peak[0], y1: peak[1], x2: peak[0], y2: BASE, stroke: "#f4b90b", strokeWidth: .9, strokeDasharray: "3 4", opacity: .75 }),
        h("circle", { key: "pk-h", cx: peak[0], cy: peak[1], r: 9, fill: "rgba(244,185,11,.16)" }),
        h("circle", { key: "pk-d", cx: peak[0], cy: peak[1], r: 4.2, fill: "#0b0b0c", stroke: "#f4b90b", strokeWidth: 1.8 }),
        chip("pk-c", peak, `${labels.peak || "PEAK"} ${format(values[peakIndex])}`, "gold")
      );
    }
    if (top > 0) {
      const last = pts[lastIndex];
      const text = !showPeak && peakIndex === lastIndex
        ? `${labels.today || "TODAY"} · ${labels.peak || "PEAK"} ${format(values[lastIndex])}`
        : `${labels.today || "TODAY"} ${format(values[lastIndex])}`;
      content.push(
        h("line", { key: "td-l", x1: last[0], y1: TOP - 8, x2: last[0], y2: BASE, stroke: "rgba(255,255,255,.35)", strokeWidth: .8 }),
        h("circle", { key: "td-h", cx: last[0], cy: last[1], r: 13, fill: "rgba(238,51,32,.22)" }),
        h("circle", { key: "td-r", cx: last[0], cy: last[1], r: 7.5, fill: "none", stroke: "rgba(255,255,255,.4)", strokeWidth: .8 }),
        h("circle", { key: "td-d", cx: last[0], cy: last[1], r: 4.6, fill: "#fff", stroke: "#ee3320", strokeWidth: 2.2 }),
        chip("td-c", last, text, "dark")
      );
    }
  }

  return h("div", { className: "m3-trend", ref: hostRef },
    h("svg", { width: W || "100%", height: H, viewBox: `0 0 ${W || 600} ${H}`, role: "img", "aria-label": labels.aria || "Sales trend" }, content)
  );
}
