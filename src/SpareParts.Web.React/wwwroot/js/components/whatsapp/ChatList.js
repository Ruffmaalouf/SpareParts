import { h } from "../../core/react-runtime.js";
import { Avatar, ChatIcon, SlantButton, Slashes, Ticks } from "./chat-icons.js";
import { displayName, initialsOf, isArabic, listTime, matchesFilter, parseTime, previewOf } from "./chat-text.js";

const FILTERS = [
  { key: "all", label: "All" },
  { key: "unread", label: "Unread" },
  { key: "clients", label: "Clients" },
  { key: "suppliers", label: "Suppliers" }
];

export function ChatList({ conversations, phone, search, onSearch, filter, onFilter, onOpen, onNewChat, now }) {
  const rows = (conversations || []).filter((row) => matchesFilter(row, filter));
  const unread = (conversations || []).filter((row) => row.unreadCount > 0).length;

  return h("section", { className: "wa-panel wa-chats" }, h("div", { className: "wa-panel-in" },
    h("header", { className: "wa-panel-head" },
      h(Slashes),
      h("h2", { className: "wa-chrome" }, "Chats"),
      h(SlantButton, { tone: "is-red is-small", onClick: onNewChat }, "New chat")),
    h("label", { className: "wa-find" },
      h(ChatIcon, { name: "search" }),
      h("input", {
        type: "search",
        value: search,
        onChange: (event) => onSearch(event.target.value),
        placeholder: "Name, phone or message",
        "aria-label": "Search chats"
      })),
    h("div", { className: "wa-chips", role: "group", "aria-label": "Show" },
      FILTERS.map((item) => h("button", {
        key: item.key,
        type: "button",
        className: item.key === filter ? "wa-chip is-on" : "wa-chip",
        "aria-pressed": item.key === filter,
        onClick: () => onFilter(item.key)
      }, h("span", null, item.label, item.key === "unread" && unread > 0 && h("b", null, unread))))),
    h("div", { className: "wa-list" },
      rows.map((row) => h(ChatRow, { key: row.recipientPhone, row, isOpen: row.recipientPhone === phone, onOpen, now })),
      conversations === null && h("p", { className: "wa-quiet" }, "Loading chats…"),
      conversations !== null && rows.length === 0 && h("p", { className: "wa-quiet" }, emptyText(search, filter)))
  ));
}

function ChatRow({ row, isOpen, onOpen, now }) {
  const name = displayName(row.recipientName, row.recipientPhone);
  const preview = previewOf(row.lastMessagePreview);
  const isFailed = row.lastStatus === "Failed";
  const isNew = row.unreadCount > 0;
  return h("button", {
    type: "button",
    className: ["wa-chat", isOpen ? "is-open" : "", isNew ? "is-new" : ""].filter(Boolean).join(" "),
    "aria-current": isOpen || undefined,
    onClick: () => onOpen(row)
  },
    h(Avatar, { initials: initialsOf(row.recipientName), active: isOpen }),
    h("span", { className: "wa-chat-main" },
      h("strong", { className: isArabic(name) ? "is-arabic" : undefined },
        h("bdi", null, name),
        row.recipientKind === "Supplier" && h("em", { className: "wa-supplier" }, "Supplier")),
      h("span", { className: isFailed ? "wa-preview is-bad" : "wa-preview" },
        isFailed ? h(ChatIcon, { name: "warn" }) : row.lastDirection === "Outbound" && h(Ticks, { status: row.lastStatus }),
        preview.icon && h(ChatIcon, { name: preview.icon }),
        h("bdi", { className: isArabic(preview.text) ? "is-arabic" : undefined }, preview.text))),
    h("span", { className: "wa-chat-side" },
      h("time", null, listTime(parseTime(row.lastMessageAt), now)),
      isNew && h("b", { className: "wa-unread", "aria-label": `${row.unreadCount} unread` }, h("span", null, row.unreadCount > 99 ? "99+" : row.unreadCount))));
}

function emptyText(search, filter) {
  if (search.trim()) return "No chat matches your search.";
  if (filter === "unread") return "No unread chats.";
  if (filter === "clients") return "No chats with clients yet.";
  if (filter === "suppliers") return "No chats with suppliers yet.";
  return "No chats yet. Press New chat to write to someone.";
}
