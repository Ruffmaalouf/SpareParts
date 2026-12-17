import { h } from "../../core/react-runtime.js";
import { count } from "./part-format.js";

/** Says how many of the matching parts are listed and loads the next ones. */
export function MoreParts({ shown, total, isBusy, onMore }) {
  if (shown >= total) return null;

  return h("div", { className: "row-actions parts-more" },
    h("span", null, `Showing ${count(shown)} of ${count(total)} parts.`),
    h("button", { className: "secondary-button", type: "button", onClick: onMore, disabled: isBusy }, isBusy ? "Loading..." : "Show more")
  );
}
