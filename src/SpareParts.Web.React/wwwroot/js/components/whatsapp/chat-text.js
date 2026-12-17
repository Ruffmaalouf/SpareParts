// Turns what the API sends into what the chat shows. No React here, so it can be checked on its own.

const ARABIC = /[؀-ۿ]/;
const REPLY_WINDOW_MS = 24 * 60 * 60 * 1000;
const LOW_TIME_MS = 3 * 60 * 60 * 1000;
const ALBUM_GAP_MS = 2 * 60 * 1000;
const ALBUM_MAX = 4;

// The server stores a short label in front of anything that is not plain text.
const LABELS = [
  { label: "[Photo]", icon: "camera", name: "Photo" },
  { label: "[Voice note]", icon: "mic", name: "Voice note" },
  { label: "[Video]", icon: "video", name: "Video" },
  { label: "[File]", icon: "file", name: "File" },
  { label: "[Sticker]", icon: "camera", name: "Sticker" },
  { label: "[Location]", icon: "pin", name: "Location" },
  { label: "[Contact]", icon: "user", name: "Contact" }
];

export function isArabic(text) {
  return ARABIC.test(String(text || ""));
}

// The API's times are UTC but carry no "Z"; without it the browser would read them as local time.
export function parseTime(value) {
  if (!value) return null;
  const text = String(value);
  const date = new Date(/(?:Z|[+-]\d{2}:?\d{2})$/i.test(text) ? text : `${text}Z`);
  return Number.isNaN(date.getTime()) ? null : date;
}

export function clock(date) {
  return date ? `${String(date.getHours()).padStart(2, "0")}:${String(date.getMinutes()).padStart(2, "0")}` : "";
}

function daysAgo(date, now) {
  const start = (value) => new Date(value.getFullYear(), value.getMonth(), value.getDate()).getTime();
  return Math.round((start(now) - start(date)) / 86400000);
}

export function dayLabel(date, now = new Date()) {
  const days = daysAgo(date, now);
  if (days === 0) return "Today";
  if (days === 1) return "Yesterday";
  if (days === -1) return "Tomorrow";
  return date.toLocaleDateString("en-GB", {
    weekday: "short",
    day: "numeric",
    month: "long",
    ...(date.getFullYear() === now.getFullYear() ? {} : { year: "numeric" })
  });
}

export function listTime(date, now = new Date()) {
  if (!date) return "";
  const days = daysAgo(date, now);
  if (days <= 0) return clock(date);
  if (days === 1) return "Yesterday";
  if (days < 7) return date.toLocaleDateString("en-GB", { weekday: "long" });
  return date.toLocaleDateString("en-GB", { day: "numeric", month: "short", ...(date.getFullYear() === now.getFullYear() ? {} : { year: "2-digit" }) });
}

export function formatPhone(phone) {
  const text = String(phone || "").trim();
  const lebanese = /^\+961(\d{1,2})(\d{3})(\d{3})$/.exec(text);
  return lebanese ? `+961 ${lebanese[1]} ${lebanese[2]} ${lebanese[3]}` : text;
}

export function duration(seconds) {
  const whole = Math.max(0, Math.round(Number(seconds) || 0));
  return `${Math.floor(whole / 60)}:${String(whole % 60).padStart(2, "0")}`;
}

// Null for someone who has no name yet: the avatar then shows a person instead of letters.
export function initialsOf(name) {
  const text = String(name || "").trim();
  if (!text || /^[+\d\s()-]+$/.test(text)) return null;
  const words = text.split(/\s+/);
  const letters = words.length > 1 ? [...words[0]][0] + [...words[1]][0] : [...words[0]].slice(0, 2).join("");
  return letters.toUpperCase();
}

export function displayName(name, phone) {
  const text = String(name || "").trim();
  return !text || text === phone ? formatPhone(phone) : text;
}

export function previewOf(body) {
  const text = String(body || "").trim();
  const known = LABELS.find((item) => text.startsWith(item.label));
  return known
    ? { icon: known.icon, text: text.slice(known.label.length).trim() || known.name }
    : { icon: null, text };
}

// The words under a photo or beside a file, without the stored label.
export function captionOf(message) {
  const text = String(message.body || "").trim();
  if (!message.mediaType) return text;
  const known = LABELS.find((item) => text.startsWith(item.label));
  return known ? text.slice(known.label.length).trim() : text;
}

export function isOutbound(message) {
  return message.direction === "Outbound";
}

export function messageTime(message) {
  return parseTime(isOutbound(message) ? message.sentAt || message.createdAt : message.createdAt);
}

// Day lines, single messages, and photos sent together shown as one album.
export function arrangeMessages(messages, now = new Date()) {
  const items = [];
  let day = null;
  for (const message of messages) {
    const time = messageTime(message);
    const label = time ? dayLabel(time, now) : day;
    if (label && label !== day) {
      day = label;
      items.push({ kind: "day", key: `day-${message.id}`, label });
    }

    const last = items[items.length - 1];
    if (canJoinAlbum(last, message, time)) {
      last.messages.push(message);
      continue;
    }

    items.push({ kind: "message", key: `message-${message.id}`, messages: [message] });
  }

  return items;
}

function canJoinAlbum(item, message, time) {
  if (item?.kind !== "message" || item.messages.length >= ALBUM_MAX || !isPlainPhoto(message)) return false;
  const first = item.messages[0];
  const firstTime = messageTime(first);
  return isPlainPhoto(first)
    && first.direction === message.direction
    && first.status === message.status
    && Boolean(time && firstTime)
    && Math.abs(time - firstTime) <= ALBUM_GAP_MS
    && !captionOf(message);
}

function isPlainPhoto(message) {
  return message.mediaType === "image" && message.status !== "Failed" && message.status !== "Prepared";
}

// WhatsApp lets a shop write freely for 24 hours after the customer's last message.
export function replyWindow(messages, now = new Date()) {
  const last = messages.reduce((latest, message) => {
    if (isOutbound(message)) return latest;
    const time = parseTime(message.createdAt);
    return time && (!latest || time > latest) ? time : latest;
  }, null);
  if (!last) return { state: "never", hours: 0, label: "0:00", until: "" };

  const end = new Date(last.getTime() + REPLY_WINDOW_MS);
  const left = end - now;
  if (left <= 0) return { state: "closed", hours: 0, label: "0:00", until: "" };

  const minutes = Math.floor(left / 60000);
  return {
    state: left <= LOW_TIME_MS ? "low" : "open",
    hours: Math.min(24, left / 3600000),
    label: `${Math.floor(minutes / 60)}:${String(minutes % 60).padStart(2, "0")}`,
    until: `${dayLabel(end, now).toLowerCase()} ${clock(end)}`
  };
}

export function matchesFilter(conversation, filter) {
  if (filter === "unread") return conversation.unreadCount > 0;
  if (filter === "clients") return conversation.recipientKind === "Customer";
  if (filter === "suppliers") return conversation.recipientKind === "Supplier";
  return true;
}

export function replyClosedText(state) {
  return state === "never"
    ? "They have not written to you yet. WhatsApp may refuse your message until they do."
    : "Their last message is more than 24 hours old. WhatsApp may refuse yours until they write again.";
}
