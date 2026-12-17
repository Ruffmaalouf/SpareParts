import { h, useCallback, useEffect, useMemo, useState } from "../../core/react-runtime.js";
import { setDraftContext } from "../../services/ignition-context.js";
import { ChatIcon } from "./chat-icons.js";
import { ChatList } from "./ChatList.js";
import { ChatMediaStore } from "./chat-media.js";
import { ChatSide } from "./ChatSide.js";
import { displayName, initialsOf, replyWindow } from "./chat-text.js";
import { ChatThread } from "./ChatThread.js";
import { NewChatDialog } from "./NewChatDialog.js";
import { PhotoViewer } from "./PhotoViewer.js";
import { useChats } from "./use-chats.js";
import { useVoicePlayer } from "./use-voice-player.js";

const CLOCK_STEP_MS = 20000;

// startWith: a chat another tab asks to open, with words ready to send ({ name, phone, text }).
export function ChatsPanel({ api, user, onView, startWith, onStarted, savedDrafts }) {
  const chats = useChats(api, savedDrafts);
  const store = useMemo(() => new ChatMediaStore(api), [api]);
  const player = useVoicePlayer(store);
  const [filter, setFilter] = useState("all");
  const [isAdding, setIsAdding] = useState(false);
  const [newPerson, setNewPerson] = useState(null);
  const [photoId, setPhotoId] = useState(null);
  const [now, setNow] = useState(() => new Date());

  useEffect(() => () => store.clear(), [store]);

  useEffect(() => {
    const timer = window.setInterval(() => setNow(new Date()), CLOCK_STEP_MS);
    return () => window.clearInterval(timer);
  }, []);

  const openChat = useCallback((phone, name = "", text = "") => {
    player.stop();
    setPhotoId(null);
    setNewPerson({ name, phone });
    chats.open(phone, text);
  }, [chats.open, player.stop]);

  useEffect(() => {
    if (!startWith) return;
    openChat(startWith.phone, startWith.name, startWith.text);
    onStarted();
  }, [startWith, openChat, onStarted]);

  const known = chats.conversations?.find((row) => row.recipientPhone === chats.phone) || chats.lastOpened;
  const row = known?.recipientPhone === chats.phone ? known : null;
  const name = row?.recipientName || newPerson?.name || "";
  const person = {
    name: displayName(name, chats.phone),
    initials: initialsOf(name),
    phone: chats.phone,
    kind: row?.recipientKind || "Manual",
    id: row?.recipientId || null
  };
  const photos = useMemo(
    () => (chats.messages || []).filter((message) => message.mediaType === "image" && message.mediaStatus === "Stored"),
    [chats.messages]
  );
  const openedPhoto = photos.find((photo) => photo.id === photoId);
  const replyTime = replyWindow(chats.messages || [], now);
  const openPhoto = useCallback((message) => setPhotoId(message.id), []);
  const openPerson = person.id && onView && (person.kind === "Customer" || person.kind === "Supplier")
    ? () => {
      if (person.kind === "Supplier") {
        onView("contacts");
        return;
      }

      setDraftContext({ view: "client-workspace", type: "open-client", clientId: person.id, clientName: name });
      onView("client-workspace");
    }
    : null;

  return h("div", { className: chats.phone ? "wa-layout has-chat" : "wa-layout" },
    !chats.isLinked && h("p", { className: "wa-notice" }, h(ChatIcon, { name: "warn" }),
      "WhatsApp is not linked yet. What you write here is saved in the app but not sent."),
    chats.error && h("p", { className: "wa-notice is-bad", role: "alert" }, h(ChatIcon, { name: "warn" }), chats.error),
    h(ChatList, {
      conversations: chats.conversations,
      phone: chats.phone,
      search: chats.search,
      onSearch: chats.setSearch,
      filter,
      onFilter: setFilter,
      onOpen: (item) => openChat(item.recipientPhone, item.recipientName),
      onNewChat: () => setIsAdding(true),
      now
    }),
    chats.phone
      ? h(ChatThread, {
        key: chats.threadKey,
        person,
        messages: chats.messages,
        replyTime,
        hasOlder: chats.hasOlder,
        onOlder: chats.loadOlder,
        store,
        player,
        draft: chats.draft,
        onDraft: chats.setDraft,
        onSend: (draft) => chats.send({ name: name || "Customer", draft }),
        onRetry: chats.retry,
        onOpenPhoto: openPhoto,
        onOpenPerson: openPerson,
        onBack: () => openChat(""),
        now
      })
      : h("section", { className: "wa-panel wa-thread is-empty" }, h("div", { className: "wa-panel-in" },
        h("p", { className: "wa-quiet" }, "Choose a chat to read it."))),
    chats.phone && h(ChatSide, { replyTime, photos, store, openPhotoId: photoId, onOpenPhoto: openPhoto }),
    isAdding && h(NewChatDialog, {
      onClose: () => setIsAdding(false),
      onStart: ({ name: newName, phone }) => {
        setIsAdding(false);
        openChat(phone, newName);
      }
    }),
    openedPhoto && h(PhotoViewer, {
      photos,
      photoId,
      name: person.name,
      initials: person.initials,
      user,
      store,
      onPick: openPhoto,
      onClose: () => setPhotoId(null)
    })
  );
}
