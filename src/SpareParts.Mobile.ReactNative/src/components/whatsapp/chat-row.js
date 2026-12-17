const React = require("react");
const { Pressable, Text, View } = require("react-native");
const { displayName, initialsOf, isArabic, listTime, localeOf, parseTime, previewOf } = require("../../core/chat-text");
const { useTheme } = require("../../theme/theme-context");
const { ChatAvatar } = require("./chat-avatar");
const { ChatIcon } = require("./chat-icon");
const { C, s } = require("./chat-style");
const { Label } = require("./label");
const { Shape } = require("./shape");
const { Ticks } = require("./ticks");

const el = React.createElement;

const ChatRow = React.memo(function ChatRow({ row, now, onOpen }) {
  const { t, languageKey } = useTheme();
  const name = displayName(row.recipientName, row.recipientPhone);
  const preview = previewOf(row.lastMessagePreview, t);
  const isFailed = row.lastStatus === "Failed";
  const isNew = row.unreadCount > 0;
  const previewColor = isFailed ? C.bad : isNew ? "#dfe2e5" : C.dim;

  return el(Pressable, { accessibilityRole: "button", onPress: () => onOpen(row), style: ({ pressed }) => [s.chat, pressed && s.chatPressed] },
    el(ChatAvatar, { initials: initialsOf(row.recipientName) }),
    el(View, { style: s.chatMain },
      el(View, { style: [s.row, { gap: 8 }] },
        el(Text, { style: [s.name, isNew && s.nameNew, isArabic(name) && { writingDirection: "rtl" }], numberOfLines: 1 }, name),
        row.recipientKind === "Supplier" && el(Shape, { tone: "faint", cut: 4, style: s.tag }, el(Label, { style: s.tagText }, t("whatsapp.supplier", "Supplier")))
      ),
      el(View, { style: [s.row, { gap: 6 }] },
        isFailed ? el(ChatIcon, { name: "warn", size: 15, color: C.bad }) : row.lastDirection === "Outbound" && el(Ticks, { status: row.lastStatus }),
        preview.icon && el(ChatIcon, { name: preview.icon, size: 16, color: previewColor }),
        el(Text, { style: [s.preview, isNew && s.previewNew, { color: previewColor }], numberOfLines: 1 }, preview.text)
      )
    ),
    el(View, { style: s.chatSide },
      el(Text, { style: [s.time, isNew && s.timeNew] }, listTime(parseTime(row.lastMessageAt), now, t, localeOf(languageKey))),
      isNew && el(View, { accessible: true, accessibilityLabel: t("whatsapp.unreadCount", "{count} unread", { count: row.unreadCount }) },
        el(Shape, { tone: "red", cut: 5, style: s.unread }, el(Text, { style: s.unreadText }, row.unreadCount > 99 ? "99+" : String(row.unreadCount)))
      )
    )
  );
});

module.exports = { ChatRow };
