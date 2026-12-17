import { useCallback, useEffect, useRef, useState } from "../../core/react-runtime.js";
import { CommunicationPayloadFactory } from "../../services/communication-payload-factory.js";

const CHECK_EVERY_MS = 4000;
const SEARCH_PAUSE_MS = 300;
const CHAT_LIMIT = 200;
const FIRST_MESSAGES = 150;
const ALL_MESSAGES = 500;
const EMPTY_DRAFT = { text: "", photos: [] };

let nextLocalId = -1;

// Keeps the chat list and the open chat up to date. The server is asked for a small version value
// every few seconds, and the chats are loaded again only when it changed.
export function useChats(api, savedDrafts) {
  const [conversations, setConversations] = useState(null);
  const [lastOpened, setLastOpened] = useState(null);
  const [phone, setPhone] = useState("");
  const [threadKey, setThreadKey] = useState(0);
  const [messages, setMessages] = useState(null);
  const [limit, setLimit] = useState(FIRST_MESSAGES);
  const [sending, setSending] = useState([]);
  const [drafts, setDrafts] = useState(savedDrafts.current);
  const [search, setSearch] = useState("");
  const [isLinked, setIsLinked] = useState(true);
  const [error, setError] = useState("");
  const phoneRef = useRef("");
  const limitRef = useRef(FIRST_MESSAGES);
  const searchRef = useRef("");
  const conversationsRef = useRef(null);
  const versionRef = useRef(null);
  const listRequest = useRef(0);
  const threadRequest = useRef(0);
  const sendsUnderWay = useRef(0);
  const finished = useRef(new Set());

  // What was typed is kept while another WhatsApp tab is open.
  savedDrafts.current = drafts;

  const loadConversations = useCallback(async () => {
    const request = ++listRequest.current;
    const term = searchRef.current.trim();
    const rows = await api.get(`/api/communications/conversations?take=${CHAT_LIMIT}${term ? `&search=${encodeURIComponent(term)}` : ""}`);
    if (request !== listRequest.current) return;
    conversationsRef.current = rows;
    setConversations(rows);
    // A search can hide the open chat from the list; its name must stay on the screen.
    const open = rows.find((row) => row.recipientPhone === phoneRef.current);
    if (open) setLastOpened(open);
  }, [api]);

  // A number typed as 03 884 219 belongs to +9613884219: move to the real chat, with what was written.
  const follow = useCallback((from, to) => {
    if (!to || to === from || phoneRef.current !== from) return;
    if (conversationsRef.current?.some((row) => row.recipientPhone === from)) return;
    phoneRef.current = to;
    setPhone(to);
    setLastOpened(conversationsRef.current?.find((row) => row.recipientPhone === to) || null);
    setDrafts((current) => {
      const { [from]: moved, ...others } = current;
      return moved ? { ...others, [to]: moved } : current;
    });
  }, []);

  const markRead = useCallback(async (chatPhone, rows) => {
    const lastMessageId = rows.reduce((highest, row) => Math.max(highest, row.id), 0);
    const chat = conversationsRef.current?.find((row) => row.recipientPhone === chatPhone);
    // A chat left open behind other windows has not been read yet.
    if (!document.hasFocus() || lastMessageId <= 0 || chat?.unreadCount === 0) return;
    await api.post("/api/communications/conversations/read", { phone: chatPhone, lastMessageId });
    setConversations((current) => current?.map((row) => row.recipientPhone === chatPhone ? { ...row, unreadCount: 0 } : row) ?? current);
  }, [api]);

  const loadMessages = useCallback(async () => {
    const chatPhone = phoneRef.current;
    if (!chatPhone) return;
    const request = ++threadRequest.current;
    const rows = await api.get(`/api/communications/messages?phone=${encodeURIComponent(chatPhone)}&take=${limitRef.current}`);
    if (request !== threadRequest.current || chatPhone !== phoneRef.current) return;
    setMessages(rows);
    setSending((current) => current.filter((item) => !finished.current.has(item.id)));
    follow(chatPhone, rows[rows.length - 1]?.recipientPhone);
    await markRead(phoneRef.current, rows);
  }, [api, follow, markRead]);

  const refresh = useCallback(async () => {
    try {
      await loadConversations();
      await loadMessages();
      setError("");
    } catch (failure) {
      setError(failure.message || "Could not load the chats.");
      versionRef.current = null;
    }
  }, [loadConversations, loadMessages]);

  useEffect(() => {
    let stopped = false;
    let timer = 0;
    const check = async () => {
      window.clearTimeout(timer);
      // A message on its way would otherwise show twice: once from here and once from the server.
      if (!document.hidden && sendsUnderWay.current === 0) {
        try {
          const state = await api.get("/api/communications/whatsapp/state");
          if (stopped) return;
          setIsLinked(state.isLinked);
          if (state.version !== versionRef.current) {
            versionRef.current = state.version;
            await refresh();
          }
        } catch (failure) {
          if (!stopped) setError(failure.message || "Could not load the chats.");
          versionRef.current = null;
        }
      }

      window.clearTimeout(timer);
      if (!stopped) timer = window.setTimeout(check, CHECK_EVERY_MS);
    };
    const onVisible = () => {
      if (document.hidden) return;
      versionRef.current = null;
      check();
    };
    check();
    document.addEventListener("visibilitychange", onVisible);
    window.addEventListener("focus", onVisible);
    return () => {
      stopped = true;
      window.clearTimeout(timer);
      document.removeEventListener("visibilitychange", onVisible);
      window.removeEventListener("focus", onVisible);
    };
  }, [api, refresh]);

  useEffect(() => {
    if (searchRef.current === search) return undefined;
    const timer = window.setTimeout(() => {
      searchRef.current = search;
      loadConversations().catch((failure) => setError(failure.message || "Could not search the chats."));
    }, SEARCH_PAUSE_MS);
    return () => window.clearTimeout(timer);
  }, [search, loadConversations]);

  const setDraft = useCallback((draft) => {
    const chatPhone = phoneRef.current;
    setDrafts((current) => ({ ...current, [chatPhone]: draft }));
  }, []);

  const open = useCallback((chatPhone, text = "") => {
    phoneRef.current = chatPhone;
    limitRef.current = FIRST_MESSAGES;
    threadRequest.current++;
    setLimit(FIRST_MESSAGES);
    setPhone(chatPhone);
    setThreadKey((key) => key + 1);
    setMessages(null);
    setLastOpened(conversationsRef.current?.find((row) => row.recipientPhone === chatPhone) || null);
    if (text) {
      setDrafts((current) => {
        const typed = current[chatPhone] || EMPTY_DRAFT;
        return { ...current, [chatPhone]: { ...typed, text: [typed.text, text].filter(Boolean).join("\n") } };
      });
    }

    loadMessages().catch((failure) => setError(failure.message || "Could not open this chat."));
  }, [loadMessages]);

  const loadOlder = useCallback(() => {
    limitRef.current = ALL_MESSAGES;
    setLimit(ALL_MESSAGES);
    loadMessages().catch((failure) => setError(failure.message || "Could not load older messages."));
  }, [loadMessages]);

  // Several photos go out as several WhatsApp messages; the words travel with the first one.
  const send = useCallback(async ({ name, draft }) => {
    const chatPhone = phoneRef.current;
    const text = draft.text.trim();
    const parts = draft.photos.length
      ? draft.photos.map((photo, index) => ({ photo, text: index === 0 ? text : "" }))
      : [{ photo: null, text }];
    const waiting = parts.map((part) => ({
      id: nextLocalId--,
      phone: chatPhone,
      direction: "Outbound",
      status: "Sending",
      body: part.text,
      createdAt: new Date().toISOString(),
      attachmentCount: part.photo ? 1 : 0,
      mediaType: part.photo ? "image" : null,
      mediaStatus: part.photo ? "Sending" : null,
      localUrl: part.photo?.previewUrl || null
    }));
    sendsUnderWay.current++;
    setSending((current) => [...current, ...waiting]);
    setDraft(EMPTY_DRAFT);
    let sent = 0;
    let realPhone = chatPhone;
    try {
      for (const part of parts) {
        const response = await api.post("/api/communications/send", CommunicationPayloadFactory.freeText({
          recipientName: name,
          recipientPhone: chatPhone,
          body: part.text,
          photo: part.photo
        }));
        realPhone = response.recipientPhone || realPhone;
        sent++;
      }
    } catch (failure) {
      // Nothing is lost: what did not go out comes back into the writing box.
      const left = parts.slice(sent);
      setDrafts((current) => {
        const typed = current[chatPhone] || EMPTY_DRAFT;
        return {
          ...current,
          [chatPhone]: {
            text: [left[0].text, typed.text].filter(Boolean).join("\n"),
            photos: [...left.map((part) => part.photo).filter(Boolean), ...typed.photos]
          }
        };
      });
      throw failure;
    } finally {
      sendsUnderWay.current--;
      follow(chatPhone, realPhone);
      waiting.forEach((item) => finished.current.add(item.id));
      await refresh();
      setSending((current) => current.filter((item) => !finished.current.has(item.id)));
      parts.slice(0, sent).forEach((part) => part.photo && URL.revokeObjectURL(part.photo.previewUrl));
    }
  }, [api, follow, refresh, setDraft]);

  const retry = useCallback(async (messageId) => {
    setMessages((current) => current?.map((row) => row.id === messageId ? { ...row, status: "Sending" } : row) ?? current);
    let problem = "";
    try {
      await api.post(`/api/communications/messages/${messageId}/retry`, {});
    } catch (failure) {
      problem = failure.message || "Could not send the message again.";
    }

    await refresh();
    if (problem) setError(problem);
  }, [api, refresh]);

  return {
    conversations,
    lastOpened,
    phone,
    threadKey,
    messages: messages === null ? null : [...messages, ...sending.filter((item) => item.phone === phone)],
    hasOlder: messages !== null && messages.length >= limit && limit < ALL_MESSAGES,
    loadOlder,
    draft: drafts[phone] || EMPTY_DRAFT,
    setDraft,
    search,
    setSearch,
    isLinked,
    error,
    open,
    send,
    retry
  };
}
