// Turns what the API sends into what the chat shows. No React here, so it can be checked on its own.
// Same rules as the website's chat-text.js and the desktop's WhatsAppText.

const ARABIC = /[֐-ࣿיִ-ﻼ]/;
const LOCALES = { ar: "ar-LB-u-nu-latn", fr: "fr-FR" };
const DAY_MS = 24 * 60 * 60 * 1000;
const LOW_TIME_MS = 3 * 60 * 60 * 1000;
const ALBUM_GAP_MS = 2 * 60 * 1000;
const ALBUM_MAX = 4;

// The server stores a short label in front of anything that is not plain text.
const LABELS = [
  { label: "[Photo]", icon: "camera", key: "photo", name: "Photo" },
  { label: "[Voice note]", icon: "mic", key: "voiceNote", name: "Voice note" },
  { label: "[Video]", icon: "video", key: "video", name: "Video" },
  { label: "[File]", icon: "file", key: "file", name: "File" },
  { label: "[Sticker]", icon: "camera", key: "sticker", name: "Sticker" },
  { label: "[Location]", icon: "pin", key: "location", name: "Location" },
  { label: "[Contact]", icon: "user", key: "contact", name: "Contact" }
];

const two = (value) => String(value).padStart(2, "0");

// The first letter decides, so "Hello محمد" still starts at the left.
function isArabic(text) {
  const letter = [...String(text || "")].find((char) => ARABIC.test(char) || char.toLowerCase() !== char.toUpperCase());
  return Boolean(letter) && ARABIC.test(letter);
}

function localeOf(languageKey) {
  return LOCALES[languageKey] || "en-GB";
}

// The API's times are UTC but carry no "Z"; without it the phone would read them as local time.
function parseTime(value) {
  if (!value) return null;
  const text = String(value);
  const date = new Date(/(?:Z|[+-]\d{2}:?\d{2})$/i.test(text) ? text : `${text}Z`);
  return Number.isNaN(date.getTime()) ? null : date;
}

function clock(date) {
  return date ? `${two(date.getHours())}:${two(date.getMinutes())}` : "";
}

function daysAgo(date, now) {
  const start = (value) => new Date(value.getFullYear(), value.getMonth(), value.getDate()).getTime();
  return Math.round((start(now) - start(date)) / DAY_MS);
}

function dayLabel(date, now, t, locale) {
  const days = daysAgo(date, now);
  if (days === 0) return t("whatsapp.today", "Today");
  if (days === 1) return t("whatsapp.yesterday", "Yesterday");
  if (days === -1) return t("whatsapp.tomorrow", "Tomorrow");
  return date.toLocaleDateString(locale, {
    weekday: "short",
    day: "numeric",
    month: "long",
    ...(date.getFullYear() === now.getFullYear() ? {} : { year: "numeric" })
  });
}

function listTime(date, now, t, locale) {
  if (!date) return "";
  const days = daysAgo(date, now);
  if (days <= 0) return clock(date);
  if (days === 1) return t("whatsapp.yesterday", "Yesterday");
  if (days < 7) return date.toLocaleDateString(locale, { weekday: "long" });
  return date.toLocaleDateString(locale, { day: "numeric", month: "short", ...(date.getFullYear() === now.getFullYear() ? {} : { year: "2-digit" }) });
}

function formatPhone(phone) {
  const text = String(phone || "").trim();
  const lebanese = /^\+961(\d{1,2})(\d{3})(\d{3})$/.exec(text);
  return lebanese ? `+961 ${lebanese[1]} ${lebanese[2]} ${lebanese[3]}` : text;
}

function duration(seconds) {
  const whole = Math.max(0, Math.round(Number(seconds) || 0));
  return `${Math.floor(whole / 60)}:${two(whole % 60)}`;
}

// Null for someone who has no name yet: the avatar then shows a person instead of letters.
function initialsOf(name) {
  const text = String(name || "").trim();
  if (!text || /^[+\d\s()-]+$/.test(text)) return null;
  const words = text.split(/\s+/);
  const letters = words.length > 1 ? [...words[0]][0] + [...words[1]][0] : [...words[0]].slice(0, 2).join("");
  return letters.toUpperCase();
}

function displayName(name, phone) {
  const text = String(name || "").trim();
  return !text || text === phone ? formatPhone(phone) : text;
}

function previewOf(body, t) {
  const text = String(body || "").trim();
  const known = LABELS.find((item) => text.startsWith(item.label));
  return known
    ? { icon: known.icon, text: text.slice(known.label.length).trim() || t(`whatsapp.${known.key}`, known.name) }
    : { icon: null, text };
}

// The words under a photo or beside a file, without the stored label.
function captionOf(message) {
  const text = String(message.body || "").trim();
  if (!message.mediaType) return text;
  const known = LABELS.find((item) => text.startsWith(item.label));
  return known ? text.slice(known.label.length).trim() : text;
}

// A name that every phone and computer accepts. The ending is added when the name has none.
function safeFileName(title, ending) {
  const clean = title.replace(/[\\/:*?"<>|\u0000-\u001f]+/g, " ").replace(/^[. ]+|[. ]+$/g, "");
  const own = /\.(?=\w*[a-z])\w{1,5}$/i.exec(clean);
  const base = [...(own ? clean.slice(0, own.index) : clean)].slice(0, 80).join("").trim() || "file";
  return base + (own ? own[0] : ending && `.${ending}`);
}

function isOutbound(message) {
  return message.direction === "Outbound";
}

function messageTime(message) {
  return parseTime(isOutbound(message) ? message.sentAt || message.createdAt : message.createdAt);
}

function isPlainPhoto(message) {
  return message.mediaType === "image" && message.status !== "Failed" && message.status !== "Prepared";
}

function canJoinAlbum(item, message, time) {
  if (!item || item.kind !== "message" || item.messages.length >= ALBUM_MAX || !isPlainPhoto(message)) return false;
  const first = item.messages[0];
  const firstTime = messageTime(first);
  return isPlainPhoto(first)
    && first.direction === message.direction
    && first.status === message.status
    && Boolean(time && firstTime)
    && Math.abs(time - firstTime) <= ALBUM_GAP_MS
    && !captionOf(message);
}

// Day lines, single messages, and photos sent together shown as one album.
function arrangeMessages(messages, now, t, locale) {
  const items = [];
  let day = null;
  for (const message of messages) {
    const time = messageTime(message);
    const label = time ? dayLabel(time, now, t, locale) : day;
    if (label && label !== day) {
      day = label;
      items.push({ kind: "day", key: `day-${message.id}`, label });
    }

    const last = items[items.length - 1];
    if (canJoinAlbum(last, message, time)) {
      last.messages.push(message);
    } else {
      items.push({ kind: "message", key: `message-${message.id}`, messages: [message] });
    }
  }

  return items;
}

// Photos sent together carry their words on the first one only.
function photoCaption(photos, index) {
  const photo = photos[index];
  for (let place = index; place >= 0; place--) {
    const earlier = photos[place];
    if (earlier.direction !== photo.direction || Math.abs(messageTime(photo) - messageTime(earlier)) > ALBUM_GAP_MS) return "";
    const words = captionOf(earlier);
    if (words) return words;
  }

  return "";
}

// WhatsApp lets a shop write freely for 24 hours after the customer's last message.
function replyWindow(messages, now) {
  const last = messages.reduce((latest, message) => {
    if (isOutbound(message)) return latest;
    const time = parseTime(message.createdAt);
    return time && (!latest || time > latest) ? time : latest;
  }, null);
  if (!last) return { state: "never", hours: 0, label: "0:00" };

  const left = last.getTime() + DAY_MS - now;
  if (left <= 0) return { state: "closed", hours: 0, label: "0:00" };

  const minutes = Math.floor(left / 60000);
  return {
    state: left <= LOW_TIME_MS ? "low" : "open",
    hours: Math.min(24, left / 3600000),
    label: `${Math.floor(minutes / 60)}:${two(minutes % 60)}`
  };
}

function matchesFilter(conversation, filter) {
  if (filter === "unread") return conversation.unreadCount > 0;
  if (filter === "clients") return conversation.recipientKind === "Customer";
  if (filter === "suppliers") return conversation.recipientKind === "Supplier";
  return true;
}

// Why a message was not sent, ready to follow "Not sent: ".
function failureReason(message, t) {
  const text = String(message || "").trim().replace(/\.$/, "");
  if (!text) return t("whatsapp.notTaken", "WhatsApp did not take it");
  return /^[A-Z][a-z]/.test(text) && !text.startsWith("WhatsApp") ? text[0].toLowerCase() + text.slice(1) : text;
}

module.exports = {
  arrangeMessages,
  captionOf,
  clock,
  dayLabel,
  displayName,
  duration,
  failureReason,
  formatPhone,
  initialsOf,
  isArabic,
  isOutbound,
  listTime,
  localeOf,
  matchesFilter,
  messageTime,
  parseTime,
  photoCaption,
  previewOf,
  replyWindow,
  safeFileName
};
