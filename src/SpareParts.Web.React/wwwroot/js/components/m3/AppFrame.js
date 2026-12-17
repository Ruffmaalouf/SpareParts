import { h, useCallback, useEffect, useMemo, useState } from "../../core/react-runtime.js";
import { SUPER_ADMIN_ROLE_ID, superAdminOnlyKeys } from "../layout.js";
import { TopBar } from "./TopBar.js";
import { Rail } from "./Rail.js";
import { Launcher } from "./Launcher.js";

export const HOME_SCREEN = "ignition-dashboard";
const nativeScreens = new Set([HOME_SCREEN, "invoices", "parts-catalog", "whatsapp"]);

// The M3LOUF frame around every signed-in screen: top bar + left rail + the
// scrolling screen area, plus the "All" launcher that lists every screen.
export function AppFrame({ screens, view, onView, user, onLogout, search, liveState, languageKey, onLanguage, notificationsCount, t, children }) {
  const [launcherOpen, setLauncherOpen] = useState(false);

  const roleId = Number(user?.roleId ?? user?.RoleId);
  const visible = useMemo(
    () => (screens || []).filter((screen) => !superAdminOnlyKeys.has(screen.key) || roleId === SUPER_ADMIN_ROLE_ID),
    [roleId, screens]
  );
  const screenKeys = useMemo(() => new Set(visible.map((screen) => screen.key)), [visible]);
  const active = visible.find((screen) => screen.key === view);
  const title = launcherOpen
    ? t("launcher.title", "All screens")
    : t(`screens.${view}`, active ? active.label : "");

  const go = useCallback((key) => {
    setLauncherOpen(false);
    onView(key);
  }, [onView]);
  const closeLauncher = useCallback(() => setLauncherOpen(false), []);

  // A newly opened screen always starts at its top.
  useEffect(() => {
    const main = document.getElementById("m3-main");
    if (main) main.scrollTop = 0;
  }, [view]);
  const toggleLauncher = useCallback(() => setLauncherOpen((value) => !value), []);

  return h("div", { className: launcherOpen ? "m3-app is-launcher-open" : "m3-app", "data-view": view },
    h(TopBar, {
      title,
      user,
      search,
      liveState,
      languageKey,
      onLanguage,
      notificationsCount,
      onHome: () => go(HOME_SCREEN),
      onScan: screenKeys.has("ar") ? () => go("ar") : null,
      onSettings: screenKeys.has("settings") ? () => go("settings") : null,
      onLogout,
      onMenu: toggleLauncher,
      t
    }),
    h(Rail, { screenKeys, view, onView: go, onToggleLauncher: toggleLauncher, launcherOpen, t }),
    h("main", { className: "m3-main", id: "m3-main" },
      // Screens rebuilt natively in the M3LOUF system opt out of the legacy skin (css/m3louf/skin.css).
      h("div", { className: nativeScreens.has(view) ? "m3-screen" : "m3-screen m3-legacy" }, children),
      h(Launcher, { open: launcherOpen, screens: visible, view, onSelect: go, onClose: closeLauncher, t })
    )
  );
}
