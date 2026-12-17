import { h } from "../../core/react-runtime.js";
import { M3Icon } from "./icons.js";

// Left rail: the eight everyday destinations from the approved mockup. Every
// other screen stays reachable through "All" (the launcher).
export const railItems = [
  { key: "ignition-dashboard", icon: "gauge", label: "Command", i18n: "rail.command" },
  { key: "invoices", icon: "receipt", label: "POS", i18n: "rail.pos" },
  { key: "inventory", icon: "disc", label: "Parts", i18n: "rail.parts" },
  { key: "used-cars", icon: "car", label: "Cars", i18n: "rail.cars" },
  { key: "client-workspace", icon: "user", label: "Clients", i18n: "rail.clients" },
  { key: "accounting", icon: "bars", label: "Finance", i18n: "rail.finance" },
  { key: "whatsapp", icon: "chat", label: "WhatsApp", i18n: "rail.whatsapp" }
];

export function Rail({ screenKeys, view, onView, onToggleLauncher, launcherOpen, t }) {
  const items = railItems.filter((item) => screenKeys.has(item.key));
  const onRail = items.some((item) => item.key === view) || view === "settings";

  return h("nav", { className: "m3-rail", "aria-label": t("nav.primary", "Main navigation") },
    items.map((item) => h("button", {
      key: item.key,
      type: "button",
      className: item.key === view && !launcherOpen ? "m3-rail-item is-on" : "m3-rail-item",
      "data-screen": item.key,
      "aria-current": item.key === view ? "page" : undefined,
      onClick: () => onView(item.key)
    }, h(M3Icon, { name: item.icon }), h("span", null, t(item.i18n, item.label)))),
    h("button", {
      type: "button",
      className: launcherOpen || !onRail ? "m3-rail-item is-on" : "m3-rail-item",
      "data-rail": "all",
      "aria-expanded": launcherOpen ? "true" : "false",
      onClick: onToggleLauncher
    }, h(M3Icon, { name: "grid" }), h("span", null, t("rail.all", "All"))),
    h("div", { className: "m3-rail-sp" }),
    h("div", { className: "m3-rail-flag", "aria-hidden": "true" }),
    screenKeys.has("settings") && h("button", {
      type: "button",
      className: view === "settings" && !launcherOpen ? "m3-rail-item is-on" : "m3-rail-item",
      "data-screen": "settings",
      onClick: () => onView("settings")
    }, h(M3Icon, { name: "sliders" }), h("span", null, t("screens.settings", "Settings")))
  );
}
