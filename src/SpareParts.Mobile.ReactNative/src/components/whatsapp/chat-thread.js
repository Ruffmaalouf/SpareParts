const React = require("react");
const { FlatList, KeyboardAvoidingView, Modal, Text, View } = require("react-native");
const { useSafeAreaInsets } = require("react-native-safe-area-context");
const { arrangeMessages, formatPhone, isOutbound, localeOf } = require("../../core/chat-text");
const { useTheme } = require("../../theme/theme-context");
const { CarbonBackground } = require("../parts/carbon-background");
const { ChatAvatar } = require("./chat-avatar");
const { ChatBubble } = require("./chat-bubble");
const { ChatButton } = require("./chat-button");
const { ChatComposer } = require("./chat-composer");
const { s } = require("./chat-style");
const { IconButton } = require("./icon-button");
const { Label } = require("./label");
const { Notice } = require("./notice");
const { ReplyBar } = require("./reply-bar");
const { useKeyboardOpen } = require("./use-keyboard-open");

const { useCallback, useEffect, useMemo, useRef, useState } = React;
const el = React.createElement;
const NEAR_END = 120;
const keyOf = (item) => item.key;

// The open chat covers the whole phone. The newest message is the first one of an upside-down list, so
// the list starts at the end and older messages can be added above without moving what is being read.
function ChatThread({ person, messages, replyTime, hasOlder, onOlder, store, player, draft, onDraft, onSend, onRetry, onOpenPhoto, onOpenPerson, onBack, isLinked, error, now, children }) {
  const { t, languageKey } = useTheme();
  const insets = useSafeAreaInsets();
  const isKeyboardOpen = useKeyboardOpen();
  const list = useRef(null);
  const isAtEnd = useRef(true);
  const [hasNew, setHasNew] = useState(false);
  const locale = localeOf(languageKey);
  const items = useMemo(() => arrangeMessages(messages || [], now, t, locale).reverse(), [messages, now, t, locale]);
  const last = messages && messages[messages.length - 1];
  const lastId = last ? last.id : 0;

  const goToEnd = useCallback(() => {
    isAtEnd.current = true;
    setHasNew(false);
    if (list.current) list.current.scrollToOffset({ offset: 0, animated: false });
  }, []);

  useEffect(() => {
    if (!lastId) return;
    if (isAtEnd.current || isOutbound(last)) goToEnd();
    else setHasNew(true);
  }, [lastId]);

  const onScroll = useCallback(({ nativeEvent }) => {
    isAtEnd.current = nativeEvent.contentOffset.y < NEAR_END;
    if (isAtEnd.current) setHasNew(false);
  }, []);

  const renderItem = useCallback(({ item }) => item.kind === "day"
    ? el(View, { style: s.day }, el(View, { style: s.dayLine }), el(Label, { style: s.dayText }, item.label), el(View, { style: s.dayLine }))
    : el(ChatBubble, { messages: item.messages, store, player, onOpenPhoto, onRetry }), [onOpenPhoto, onRetry, player, store]);

  const warning = messages === null ? ""
    : replyTime.state === "never" ? t("whatsapp.neverWrote", "They have not written to you yet. WhatsApp may refuse your message until they do.")
      : replyTime.state === "closed" ? t("whatsapp.windowClosed", "Their last message is more than 24 hours old. WhatsApp may refuse yours until they write again.")
        : "";

  return el(Modal, { visible: true, animationType: "slide", onRequestClose: onBack, statusBarTranslucent: true, navigationBarTranslucent: true },
    el(View, { style: s.screen },
      el(CarbonBackground),
      el(KeyboardAvoidingView, { style: [s.grow, { paddingTop: insets.top }], behavior: "padding" },
        el(View, { style: s.head },
          el(IconButton, { icon: "back", label: t("whatsapp.back", "Back to chats"), size: 28, onPress: onBack }),
          el(ChatAvatar, { initials: person.initials, active: true }),
          el(View, { style: [s.grow, { marginLeft: 4 }] },
            el(Text, { style: s.headName, numberOfLines: 1, accessibilityRole: "header" }, person.name),
            person.name !== formatPhone(person.phone) && el(Text, { style: s.headPhone, numberOfLines: 1 }, formatPhone(person.phone))
          ),
          onOpenPerson && el(IconButton, {
            icon: "user",
            label: person.kind === "Supplier" ? t("whatsapp.openSupplier", "Open supplier") : t("whatsapp.openClient", "Open client"),
            onPress: onOpenPerson
          })
        ),
        el(ReplyBar, { replyTime }),
        !isLinked && el(Notice, { text: t("whatsapp.notLinked", "WhatsApp is not linked yet. What you write here is saved in the app but not sent.") }),
        Boolean(error) && el(Notice, { bad: true, text: error }),
        el(View, { style: s.grow },
          items.length === 0
            ? el(Text, { style: s.quiet }, messages === null ? t("whatsapp.loadingMessages", "Loading messages…") : t("whatsapp.noMessages", "No messages yet. Write the first one below."))
            : el(FlatList, {
              ref: list,
              inverted: true,
              data: items,
              keyExtractor: keyOf,
              renderItem,
              contentContainerStyle: s.messages,
              onScroll,
              scrollEventThrottle: 100,
              keyboardShouldPersistTaps: "handled",
              maintainVisibleContentPosition: { minIndexForVisible: 0, autoscrollToTopThreshold: NEAR_END },
              ListFooterComponent: hasOlder ? el(ChatButton, { tone: "steel", title: t("whatsapp.showOlder", "Show older messages"), onPress: onOlder, style: { alignSelf: "center" } }) : null
            }),
          hasNew && el(ChatButton, { title: t("whatsapp.newMessage", "New message ↓"), onPress: goToEnd, style: s.below })
        ),
        el(ChatComposer, { draft, onDraft, onSend, warning, bottom: isKeyboardOpen ? 11 : Math.max(insets.bottom, 11) })
      )
    ),
    children
  );
}

module.exports = { ChatThread };
