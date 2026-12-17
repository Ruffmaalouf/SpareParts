import { h, useEffect, useMemo, useRef, useState } from "../../core/react-runtime.js";
import { navGroups } from "../layout.js";
import { M3Icon, screenIcon } from "./icons.js";
import { Slashes } from "./atoms.js";

// "All": every registered screen, grouped the same way as the navigation
// groups in layout.js. Screens that belong to no group are listed first, so
// nothing registered can become unreachable.
export function Launcher({ open, screens, view, onSelect, onClose, t }) {
  const [filter, setFilter] = useState("");
  const inputRef = useRef(null);

  useEffect(() => {
    if (!open) return undefined;
    setFilter("");
    const focusTimer = window.setTimeout(() => inputRef.current && inputRef.current.focus(), 30);
    const onKey = (event) => { if (event.key === "Escape") onClose(); };
    window.addEventListener("keydown", onKey);
    return () => { window.clearTimeout(focusTimer); window.removeEventListener("keydown", onKey); };
  }, [open, onClose]);

  const groups = useMemo(() => {
    const byKey = new Map(screens.map((screen) => [screen.key, screen]));
    const grouped = new Set(navGroups.flatMap((group) => group.items));
    const loose = screens.filter((screen) => !grouped.has(screen.key));
    const list = navGroups.map((group, index) => ({
      key: group.key,
      label: t(`nav.${group.key}`, group.label),
      screens: [...(index === 0 ? loose : []), ...group.items.map((key) => byKey.get(key)).filter(Boolean)]
    }));
    const term = filter.trim().toLowerCase();
    return list
      .map((group) => ({
        ...group,
        screens: group.screens
          .map((screen) => ({ key: screen.key, label: t(`screens.${screen.key}`, screen.label) }))
          .filter((screen) => !term || screen.label.toLowerCase().includes(term) || screen.key.includes(term))
      }))
      .filter((group) => group.screens.length > 0);
  }, [filter, screens, t]);

  if (!open) return null;
  const total = groups.reduce((sum, group) => sum + group.screens.length, 0);
  const first = groups[0] && groups[0].screens[0];

  return h("div", { className: "m3-launcher", role: "dialog", "aria-modal": "true", "aria-label": t("launcher.title", "All screens") },
    h("div", { className: "m3-launcher-top" },
      h(Slashes, { size: "lg" }),
      h("h2", { className: "m3-chrome m3-brushed" }, t("launcher.title", "All screens")),
      h("span", { className: "m3-mono" }, `${total} ${t("launcher.count", "SCREENS")}`),
      h("label", { className: "m3-launcher-find" },
        h(M3Icon, { name: "search" }),
        h("input", {
          ref: inputRef,
          value: filter,
          onChange: (event) => setFilter(event.target.value),
          onKeyDown: (event) => { if (event.key === "Enter" && first) onSelect(first.key); },
          placeholder: t("launcher.filter", "Type to find a screen…"),
          "aria-label": t("launcher.filter", "Type to find a screen…")
        })
      ),
      h("button", { type: "button", className: "m3-ibtn", onClick: onClose, "aria-label": t("common.close", "Close") }, h(M3Icon, { name: "close" }))
    ),
    h("div", { className: "m3-launcher-body" },
      groups.length === 0 && h("div", { className: "m3-empty" },
        h(M3Icon, { name: "search" }),
        h("b", null, t("launcher.noneTitle", "No screen matches")),
        h("span", null, t("launcher.noneHint", "Try a shorter word, or clear the box to see everything."))
      ),
      groups.map((group) => h("section", { key: group.key, className: "m3-launcher-group" },
        h("h3", null, h("i", { "aria-hidden": "true" }), group.label, h("em", null, String(group.screens.length).padStart(2, "0"))),
        h("div", { className: "m3-launcher-grid" },
          group.screens.map((screen) => h("button", {
            key: screen.key,
            type: "button",
            className: screen.key === view ? "m3-launcher-item is-on" : "m3-launcher-item",
            "data-screen": screen.key,
            onClick: () => onSelect(screen.key)
          },
            h("span", { className: "m3-tile is-sm" }, h(M3Icon, { name: screenIcon(screen.key) })),
            h("span", { className: "m3-launcher-label" }, screen.label)
          ))
        )
      ))
    )
  );
}
