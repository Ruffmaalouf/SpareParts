const React = require("react");
const { Pressable, View } = require("react-native");
const { displayName, initialsOf, replyWindow } = require("../core/chat-text");
const { leaveClientToOpen } = require("../core/client-to-open");
const { CarbonBackground } = require("../components/parts/carbon-background");
const { Campaigns } = require("../components/whatsapp/campaigns");
const { ChatList } = require("../components/whatsapp/chat-list");
const { ChatMediaStore } = require("../components/whatsapp/chat-media");
const { s } = require("../components/whatsapp/chat-style");
const { ChatThread } = require("../components/whatsapp/chat-thread");
const { Label } = require("../components/whatsapp/label");
const { NewChat } = require("../components/whatsapp/new-chat");
const { Notice } = require("../components/whatsapp/notice");
const { PhotoViewer } = require("../components/whatsapp/photo-viewer");
const { Shape } = require("../components/whatsapp/shape");
const { useChats } = require("../components/whatsapp/use-chats");
const { useVoicePlayer } = require("../components/whatsapp/use-voice-player");
const { useTheme } = require("../theme/theme-context");

const { useCallback, useEffect, useMemo, useState } = React;
const el = React.createElement;
const CLOCK_EVERY_MS = 20000;

function WhatsAppScreen({ api, user, onNavigate }) {
  const { t } = useTheme();
  const chats = useChats(api, t);
  const store = useMemo(() => new ChatMediaStore(api), [api]);
  const player = useVoicePlayer(store, t);
  const [tab, setTab] = useState("chats");
  const [isNewChat, setIsNewChat] = useState(false);
  const [newName, setNewName] = useState("");
  const [photoId, setPhotoId] = useState(null);
  const [now, setNow] = useState(() => new Date());

  useEffect(() => () => store.clear(), [store]);
  useEffect(() => {
    const timer = setInterval(() => setNow(new Date()), CLOCK_EVERY_MS);
    return () => clearInterval(timer);
  }, []);

  const { phone, messages } = chats;
  const known = (chats.conversations || []).find((row) => row.recipientPhone === phone)
    || (chats.lastOpened && chats.lastOpened.recipientPhone === phone ? chats.lastOpened : null);
  const name = displayName(known ? known.recipientName : newName, phone);
  const person = { phone, name, initials: initialsOf(known ? known.recipientName : newName), kind: known ? known.recipientKind : "" };
  const replyTime = useMemo(() => messages ? replyWindow(messages, now.getTime()) : { state: "loading" }, [messages, now]);
  const photos = useMemo(
    () => (messages || []).filter((message) => message.mediaType === "image" && message.mediaStatus === "Stored"),
    [messages]
  );

  const openChat = useCallback((row) => {
    setNewName("");
    chats.open(row.recipientPhone);
  }, [chats.open]);

  const closeChat = useCallback(() => {
    player.stop();
    setPhotoId(null);
    chats.open("");
  }, [chats.open, player.stop]);

  const startChat = ({ name: typedName, phone: typedPhone }) => {
    setIsNewChat(false);
    setNewName(typedName);
    chats.open(typedPhone);
  };

  const openPhoto = useCallback((message) => { if (message.id > 0) setPhotoId(message.id); }, []);

  // A supplier has no page of their own in the phone app; their row is in Contacts.
  const openPerson = known && known.recipientId && typeof onNavigate === "function"
    ? () => {
      const isClient = known.recipientKind === "Customer";
      if (isClient) leaveClientToOpen({ customerId: known.recipientId, name: known.recipientName, phone });
      closeChat();
      onNavigate(isClient ? "client-workspace" : "contacts");
    }
    : null;

  const tabButton = (key, label) => el(Pressable, {
    key,
    accessibilityRole: "tab",
    accessibilityState: { selected: tab === key },
    style: s.tab,
    onPress: () => setTab(key)
  },
    el(Shape, { tone: tab === key ? "tab" : "faint", cut: 12, style: s.tabBox },
      el(Label, { style: [s.tabText, tab === key && s.tabTextOn] }, label),
      tab === key && el(View, { style: s.tabLine })
    )
  );

  return el(View, { style: s.screen },
    el(CarbonBackground),
    el(View, { style: s.tabs, accessibilityRole: "tablist" },
      tabButton("chats", t("whatsapp.chats", "Chats")),
      tabButton("campaigns", t("whatsapp.campaigns", "Campaigns"))
    ),
    tab === "campaigns" && el(Campaigns, { api }),
    tab === "chats" && el(React.Fragment, null,
      !chats.isLinked && el(Notice, { text: t("whatsapp.notLinked", "WhatsApp is not linked yet. What you write here is saved in the app but not sent.") }),
      Boolean(chats.error) && el(Notice, { bad: true, text: chats.error }),
      el(ChatList, {
        conversations: chats.conversations,
        search: chats.search,
        onSearch: chats.setSearch,
        onOpen: openChat,
        onNewChat: () => setIsNewChat(true),
        now
      })
    ),
    isNewChat && el(NewChat, { onStart: startChat, onClose: () => setIsNewChat(false) }),
    Boolean(phone) && el(ChatThread, {
      person,
      messages,
      replyTime,
      hasOlder: chats.hasOlder,
      onOlder: chats.loadOlder,
      store,
      player,
      draft: chats.draft,
      onDraft: chats.setDraft,
      onSend: (draft) => chats.send({ name, draft }),
      onRetry: chats.retry,
      onOpenPhoto: openPhoto,
      onOpenPerson: openPerson,
      onBack: closeChat,
      isLinked: chats.isLinked,
      error: chats.error,
      now
    },
      photoId !== null && photos.length > 0 && el(PhotoViewer, {
        photos,
        startId: photoId,
        name,
        initials: person.initials,
        user,
        store,
        now,
        onClose: () => setPhotoId(null)
      })
    )
  );
}

module.exports = { WhatsAppScreen };
