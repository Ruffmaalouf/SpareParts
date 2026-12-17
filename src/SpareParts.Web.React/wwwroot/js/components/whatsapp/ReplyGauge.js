import { h } from "../../core/react-runtime.js";
import { replyClosedText } from "./chat-text.js";

const HOURS = 24;
const START = -210;
const SPAN = 240;

function point(radius, angle) {
  const radians = angle * Math.PI / 180;
  return [112 + radius * Math.cos(radians), 112 + radius * Math.sin(radians)];
}

// One light for every hour left of WhatsApp's 24-hour reply time.
export function ReplyGauge({ replyTime }) {
  const isOpen = replyTime.state === "open" || replyTime.state === "low";
  const needle = START + replyTime.hours * SPAN / HOURS;
  const [needleX1, needleY1] = point(76, needle);
  const [needleX2, needleY2] = point(110, needle);
  const [arcX1, arcY1] = point(70, START);
  const [arcX2, arcY2] = point(70, START + SPAN);

  return h("section", { className: `wa-gauge is-${replyTime.state}`, "aria-label": isOpen ? `${replyTime.label} left to reply` : "No reply time left" },
    h("div", { className: "wa-dial" },
      h("svg", { viewBox: "0 0 224 224", "aria-hidden": "true" },
        Array.from({ length: HOURS }, (_, index) => {
          const angle = START + (index + 0.5) * SPAN / HOURS;
          const [x1, y1] = point(84, angle);
          const [x2, y2] = point(103, angle);
          return h("line", { key: index, x1, y1, x2, y2, className: index < Math.floor(replyTime.hours) ? "is-lit" : undefined });
        }),
        h("path", { d: `M${arcX1} ${arcY1}A70 70 0 1 1 ${arcX2} ${arcY2}` }),
        h("line", { className: "wa-needle", x1: needleX1, y1: needleY1, x2: needleX2, y2: needleY2 })),
      h("strong", { className: "wa-dial-number wa-chrome" }, replyTime.label),
      h("span", { className: "wa-dial-label wa-eyebrow" }, "Left to reply")),
    isOpen
      ? h("p", null, "You can write freely until", h("br"), h("b", null, replyTime.until))
      : h("p", null, replyClosedText(replyTime.state)));
}
