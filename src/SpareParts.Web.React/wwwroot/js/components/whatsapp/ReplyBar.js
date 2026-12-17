import { h } from "../../core/react-runtime.js";

const HOURS = 24;

// The reply gauge as a thin bar, for windows too small for the side panel.
export function ReplyBar({ replyTime }) {
  if (replyTime.state !== "open" && replyTime.state !== "low") return null;
  return h("p", { className: `wa-left is-${replyTime.state}` },
    h("b", null, replyTime.label),
    " left to reply",
    h("span", { className: "wa-left-hours", "aria-hidden": "true" },
      // The last hour stays lit until the time is over.
      Array.from({ length: HOURS }, (_, hour) => h("i", { key: hour, className: hour < Math.max(1, Math.floor(replyTime.hours)) ? "is-lit" : undefined }))));
}
