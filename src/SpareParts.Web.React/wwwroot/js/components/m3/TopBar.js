import { h, useEffect, useRef, useState } from "../../core/react-runtime.js";
import { M3Icon } from "./icons.js";
import { Logo, Slashes, initialsOf } from "./atoms.js";

const languageChoices = [
  { key: "en", label: "EN", name: "English" },
  { key: "ar", label: "ع", name: "العربية" },
  { key: "fr", label: "FR", name: "Français" }
];

const liveLabels = { live: "Live", connecting: "Linking", reconnecting: "Linking", offline: "Offline" };

function todayStamp(languageKey) {
  const locale = languageKey === "ar" ? "ar" : languageKey === "fr" ? "fr-FR" : "en-GB";
  return new Date().toLocaleDateString(locale, { weekday: "short", day: "2-digit", month: "short", year: "numeric" }).replace(/,/g, "").toUpperCase();
}

// Top bar: logo, where-you-are, global search (Ctrl K), live link state,
// language, notifications and the signed-in user with its menu.
export function TopBar({ title, user, search, liveState, languageKey, onLanguage, notificationsCount, onHome, onScan, onSettings, onLogout, onMenu, t }) {
  const [menuOpen, setMenuOpen] = useState(false);
  const cmdRef = useRef(null);
  const meRef = useRef(null);

  // Ctrl/⌘ + K jumps to the global search box.
  useEffect(() => {
    const onKey = (event) => {
      if ((event.ctrlKey || event.metaKey) && String(event.key).toLowerCase() === "k") {
        const input = cmdRef.current && cmdRef.current.querySelector("input");
        if (input) { event.preventDefault(); input.focus(); input.select(); }
      }
    };
    window.addEventListener("keydown", onKey);
    return () => window.removeEventListener("keydown", onKey);
  }, []);

  useEffect(() => {
    if (!menuOpen) return undefined;
    const onDown = (event) => { if (meRef.current && !meRef.current.contains(event.target)) setMenuOpen(false); };
    const onKey = (event) => { if (event.key === "Escape") setMenuOpen(false); };
    window.addEventListener("mousedown", onDown);
    window.addEventListener("keydown", onKey);
    return () => { window.removeEventListener("mousedown", onDown); window.removeEventListener("keydown", onKey); };
  }, [menuOpen]);

  const displayName = user?.fullName || user?.name || user?.username || "Admin";
  const roleLabel = user?.roleName || user?.role || t("common.administrator", "Administrator");
  const badge = Number(notificationsCount || 0);
  const state = liveState || "offline";
  const currentLanguage = String(languageKey || "en").toLowerCase();

  return h("header", { className: "m3-top" },
    h("button", { type: "button", className: "m3-ibtn m3-top-menu", onClick: onMenu, "aria-label": t("nav.open", "Open navigation") }, h(M3Icon, { name: "menu" })),
    h("button", { type: "button", className: "m3-logo-btn", onClick: onHome, "aria-label": t("nav.home", "Command Center") }, h(Logo)),
    h("div", { className: "m3-where" },
      h(Slashes),
      h("b", { className: "m3-chrome m3-brushed" }, title),
      h("small", null, todayStamp(currentLanguage))
    ),
    h("div", { className: "m3-cmd", ref: cmdRef },
      h(M3Icon, { name: "search" }),
      h("div", { className: "m3-cmd-slot" }, search),
      h("span", { className: "m3-cmd-keys", "aria-hidden": "true" }, h("kbd", { className: "m3-kbd" }, "Ctrl"), h("kbd", { className: "m3-kbd" }, "K")),
      onScan && h("button", { type: "button", className: "m3-cmd-scan", onClick: onScan, title: t("screens.ar", "AR Search"), "aria-label": t("screens.ar", "AR Search") }, h(M3Icon, { name: "scan" }))
    ),
    h("div", { className: "m3-top-r" },
      h("div", { className: `m3-live is-${state}`, title: t(`live.${state}`, liveLabels[state] || "Offline") },
        h("i", { className: state === "live" ? "m3-dot is-live" : state === "offline" ? "m3-dot is-off" : "m3-dot is-gold is-live" }),
        h("span", null, t(`live.${state}`, liveLabels[state] || "Offline"))
      ),
      h("div", { className: "m3-seg is-chrome m3-lang", role: "group", "aria-label": t("settings.language", "Language") },
        languageChoices.map((choice) => h("button", {
          key: choice.key,
          type: "button",
          className: choice.key === currentLanguage ? "is-on" : "",
          "aria-pressed": choice.key === currentLanguage ? "true" : "false",
          title: choice.name,
          onClick: () => { if (typeof onLanguage === "function") onLanguage(choice.key); }
        }, h("i", null, choice.label)))
      ),
      h("div", { className: "m3-bell", role: "status", "aria-label": `${badge} ${t("common.notifications", "notifications")}` },
        h(M3Icon, { name: "bell" }),
        badge > 0 && h("em", null, badge > 99 ? "99+" : badge)
      ),
      h("div", { className: "m3-me", ref: meRef },
        h("button", { type: "button", className: "m3-me-btn", "aria-haspopup": "menu", "aria-expanded": menuOpen ? "true" : "false", onClick: () => setMenuOpen((value) => !value) },
          h("span", { className: "m3-av" }, initialsOf(displayName)),
          h("span", { className: "m3-me-text" }, h("b", null, displayName), h("small", null, roleLabel)),
          h(M3Icon, { name: "chevron-down", size: 14 })
        ),
        menuOpen && h("div", { className: "m3-me-menu", role: "menu" },
          onSettings && h("button", { type: "button", role: "menuitem", onClick: () => { setMenuOpen(false); onSettings(); } }, h(M3Icon, { name: "sliders", size: 17 }), t("screens.settings", "Settings")),
          onLogout && h("button", { type: "button", role: "menuitem", className: "is-out", "data-action": "sign-out", onClick: () => { setMenuOpen(false); onLogout(); } }, h(M3Icon, { name: "power", size: 17 }), t("common.signOut", "Sign out"))
        )
      )
    ),
    h("div", { className: "m3-ruler", "aria-hidden": "true" })
  );
}
