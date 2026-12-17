import { normalizeBaseUrl } from "../core/formatters.js";

const hubPath = "/hubs/notifications";

export function createPartNotificationClient({ apiBaseUrl, token, onPartAdded, onReservationReminder, onStateChange }) {
  if (!token || !window.signalR?.HubConnectionBuilder) {
    return null;
  }

  const connection = new window.signalR.HubConnectionBuilder()
    .withUrl(`${normalizeBaseUrl(apiBaseUrl)}${hubPath}`, {
      accessTokenFactory: () => token,
      withCredentials: false
    })
    .withAutomaticReconnect()
    .build();

  connection.on("partAdded", (notification) => {
    if (notification) onPartAdded(notification);
  });

  connection.on("reservationReminder", (notification) => {
    if (notification && onReservationReminder) onReservationReminder(notification);
  });

  // Optional link-state reporting ("live" / "reconnecting" / "offline"), shown in the top bar.
  const report = (state) => { if (typeof onStateChange === "function") onStateChange(state); };
  connection.onreconnecting(() => report("reconnecting"));
  connection.onreconnected(() => report("live"));
  connection.onclose(() => report("offline"));

  return {
    start: () => connection.start().then(() => report("live")),
    stop: () => connection.stop()
  };
}
