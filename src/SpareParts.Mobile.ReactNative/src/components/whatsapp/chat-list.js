const React = require("react");
const { FlatList, Pressable, ScrollView, Text, TextInput, View } = require("react-native");
const SvgModule = require("react-native-svg");
const { matchesFilter } = require("../../core/chat-text");
const { useTheme } = require("../../theme/theme-context");
const { ChatButton } = require("./chat-button");
const { ChatIcon } = require("./chat-icon");
const { ChatRow } = require("./chat-row");
const { C, s } = require("./chat-style");
const { IconButton } = require("./icon-button");
const { Label } = require("./label");
const { Shape } = require("./shape");

const Svg = SvgModule.default;
const { Defs, LinearGradient, Rect, Stop } = SvgModule;
const { useCallback, useMemo, useState } = React;
const el = React.createElement;
const keyOf = (row) => row.recipientPhone;

function ChatList({ conversations, search, onSearch, onOpen, onNewChat, now }) {
  const { t } = useTheme();
  const [filter, setFilter] = useState("all");
  const rows = useMemo(() => (conversations || []).filter((row) => matchesFilter(row, filter)), [conversations, filter]);
  const unread = (conversations || []).filter((row) => row.unreadCount > 0).length;
  const filters = [
    { key: "all", label: t("whatsapp.all", "All") },
    { key: "unread", label: t("whatsapp.unread", "Unread"), count: unread },
    { key: "clients", label: t("whatsapp.clients", "Clients") },
    { key: "suppliers", label: t("whatsapp.suppliers", "Suppliers") }
  ];
  const renderRow = useCallback(({ item }) => el(ChatRow, { row: item, now, onOpen }), [now, onOpen]);

  const emptyText = conversations === null ? t("whatsapp.loadingChats", "Loading chats…")
    : search.trim() ? t("whatsapp.noMatch", "No chat matches your search.")
      : filter === "unread" ? t("whatsapp.noUnread", "No unread chats.")
        : filter === "clients" ? t("whatsapp.noClients", "No chats with clients yet.")
          : filter === "suppliers" ? t("whatsapp.noSuppliers", "No chats with suppliers yet.")
            : t("whatsapp.noChats", "No chats yet. Press New chat to write to someone.");

  return el(View, { style: s.grow },
    el(View, { style: s.find },
      el(ChatIcon, { name: "search", size: 21, color: C.soft }),
      el(TextInput, {
        style: s.findInput,
        value: search,
        onChangeText: onSearch,
        autoCapitalize: "none",
        autoCorrect: false,
        returnKeyType: "search",
        selectionColor: C.red2,
        accessibilityLabel: t("whatsapp.searchChats", "Search chats"),
        placeholder: t("whatsapp.searchPlaceholder", "Name, phone or message"),
        placeholderTextColor: C.mute
      }),
      Boolean(search) && el(IconButton, { icon: "close", label: t("whatsapp.clearSearch", "Clear search"), size: 21, onPress: () => onSearch("") })
    ),
    el(ScrollView, { horizontal: true, style: { flexGrow: 0 }, showsHorizontalScrollIndicator: false, keyboardShouldPersistTaps: "handled", contentContainerStyle: s.chips },
      filters.map((item) => el(Pressable, {
        key: item.key,
        accessibilityRole: "button",
        accessibilityState: { selected: filter === item.key },
        hitSlop: { top: 5, bottom: 5 },
        onPress: () => setFilter(item.key)
      },
        el(Shape, { tone: filter === item.key ? "chrome" : "faint", cut: 8, style: s.chip },
          el(Label, { style: [s.chipText, filter === item.key && s.onChrome] }, item.label),
          item.count > 0 && el(Text, { style: [s.chipCount, filter === item.key && s.onChrome] }, String(item.count))
        )
      ))
    ),
    el(View, { style: s.list },
      el(FlatList, {
        data: rows,
        keyExtractor: keyOf,
        renderItem: renderRow,
        contentContainerStyle: s.listEnd,
        keyboardDismissMode: "on-drag",
        keyboardShouldPersistTaps: "handled",
        ListEmptyComponent: el(Text, { style: s.quiet }, emptyText)
      }),
      el(View, { style: s.fade }, el(Svg, { width: "100%", height: 104 },
        el(Defs, null, el(LinearGradient, { id: "wa-fade", x1: "0", y1: "0", x2: "0", y2: "1" },
          el(Stop, { offset: "0", stopColor: "#08080a", stopOpacity: 0 }),
          el(Stop, { offset: "0.8", stopColor: "#08080a", stopOpacity: 0.92 })
        )),
        el(Rect, { x: 0, y: 0, width: "100%", height: "100%", fill: "url(#wa-fade)" })
      )),
      el(ChatButton, { title: t("whatsapp.newChat", "New chat"), icon: "plus", onPress: onNewChat, style: s.newChat })
    )
  );
}

module.exports = { ChatList };
