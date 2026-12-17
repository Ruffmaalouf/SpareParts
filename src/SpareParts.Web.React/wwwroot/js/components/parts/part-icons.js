import { h } from "../../core/react-runtime.js";

const paths = {
  search: ["M17.5 11a6.5 6.5 0 1 1-13 0 6.5 6.5 0 0 1 13 0Z", "m20 20-4.2-4.2"],
  scan: ["M4 8V5h3M17 5h3v3M20 16v3h-3M7 19H4v-3", "M8 9v6M11 9v6M13.5 9v6M16 9v6"],
  car: ["M5 15.5H3.5v-2.3c0-.8.5-1.5 1.3-1.7l2.2-.6 1.9-3.1c.4-.6 1-1 1.8-1h4.1c.7 0 1.3.3 1.7.8l2.7 3.3 1.3.3c1 .2 1.6 1 1.6 2v2.3H19M9 15.5h6", "M9 15.5a2 2 0 1 1-4 0 2 2 0 0 1 4 0ZM19 15.5a2 2 0 1 1-4 0 2 2 0 0 1 4 0Z"],
  close: ["m7 7 10 10M17 7 7 17"],
  down: ["m7 10 5 5 5-5"],
  user: ["M15.5 8.5a3.5 3.5 0 1 1-7 0 3.5 3.5 0 0 1 7 0Z", "M5 19.5c.7-3.4 3.5-5 7-5s6.3 1.6 7 5"]
};

export function PartIcon({ name }) {
  return h("svg", { className: "m3p-ic", viewBox: "0 0 24 24", "aria-hidden": "true" },
    paths[name].map((d) => h("path", { key: d, d }))
  );
}

export function Slashes() {
  return h("span", { className: "m3p-slashes", "aria-hidden": "true" }, h("i"), h("i"), h("i"));
}
