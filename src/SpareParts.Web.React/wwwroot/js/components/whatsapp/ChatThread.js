import { h, useCallback, useLayoutEffect, useRef, useState } from "../../core/react-runtime.js";
import { ChatBubble } from "./ChatBubble.js";
import { ChatComposer } from "./ChatComposer.js";
import { ReplyBar } from "./ReplyBar.js";
import { Avatar, ChatIcon, SlantButton } from "./chat-icons.js";
import { arrangeMessages, formatPhone, isArabic, isOutbound, replyClosedText } from "./chat-text.js";

const NEAR_END = 120;
const KINDS = { Customer: "Client", Supplier: "Supplier" };

export function ChatThread({ person, messages, replyTime, hasOlder, onOlder, store, player, draft, onDraft, onSend, onRetry, onOpenPhoto, onOpenPerson, onBack, now }) {
  const scroller = useRef(null);
  const content = useRef(null);
  const isAtEnd = useRef(true);
  const oldHeight = useRef(null);
  const [hasNew, setHasNew] = useState(false);
  const last = messages?.[messages.length - 1];
  const lastKey = last ? `${last.id}` : "";

  const goToEnd = useCallback(() => {
    const box = scroller.current;
    box.scrollTop = box.scrollHeight;
    isAtEnd.current = true;
    setHasNew(false);
  }, []);

  useLayoutEffect(() => {
    if (!lastKey) return;
    if (isAtEnd.current || (last && isOutbound(last))) goToEnd();
    else setHasNew(true);
  }, [lastKey]);

  // Older messages come in above: keep what the reader was looking at in place.
  useLayoutEffect(() => {
    if (oldHeight.current === null) return;
    scroller.current.scrollTop += scroller.current.scrollHeight - oldHeight.current;
    oldHeight.current = null;
  }, [messages?.[0]?.id]);

  // Photos and the writing box change the height while the reader is at the end.
  useLayoutEffect(() => {
    const observer = new ResizeObserver(() => { if (isAtEnd.current) scroller.current.scrollTop = scroller.current.scrollHeight; });
    observer.observe(content.current);
    observer.observe(scroller.current);
    return () => observer.disconnect();
  }, []);

  const onScroll = () => {
    const box = scroller.current;
    isAtEnd.current = box.scrollHeight - box.scrollTop - box.clientHeight < NEAR_END;
    if (isAtEnd.current && hasNew) setHasNew(false);
  };

  return h("section", { className: "wa-panel wa-thread" }, h("div", { className: "wa-panel-in" },
    h("header", { className: "wa-thread-head" },
      h("button", { type: "button", className: "wa-back", onClick: onBack, "aria-label": "Back to chats" }, h(ChatIcon, { name: "back" })),
      h(Avatar, { initials: person.initials, active: true }),
      h("div", { className: "wa-thread-who" },
        h("h2", { className: isArabic(person.name) ? "is-arabic" : undefined },
          h("bdi", null, person.name),
          KINDS[person.kind] && h("span", { className: "wa-tag" }, h("span", null, KINDS[person.kind]))),
        person.name !== formatPhone(person.phone) && h("span", { className: "wa-phone", dir: "ltr" }, formatPhone(person.phone))),
      onOpenPerson && h(SlantButton, { tone: "is-small", onClick: onOpenPerson }, person.kind === "Supplier" ? "Open supplier" : "Open client")),
    h(ReplyBar, { replyTime }),
    h("div", { className: "wa-messages", ref: scroller, onScroll, tabIndex: 0, role: "log", "aria-label": `Messages with ${person.name}` },
      h("div", { className: "wa-messages-in", ref: content },
        hasOlder && h("button", {
          type: "button",
          className: "wa-older",
          onClick: () => {
            oldHeight.current = scroller.current.scrollHeight;
            onOlder();
          }
        }, "Show older messages"),
        messages === null && h("p", { className: "wa-quiet" }, "Loading messages…"),
        messages?.length === 0 && h("p", { className: "wa-quiet" }, "No messages yet. Write the first one below."),
        messages && arrangeMessages(messages, now).map((item) => item.kind === "day"
          ? h("div", { key: item.key, className: "wa-day" }, h("span", null, item.label))
          : h(ChatBubble, { key: item.key, messages: item.messages, store, player, onOpenPhoto, onRetry })))),
    hasNew && h("button", { type: "button", className: "wa-new-below", onClick: goToEnd }, h("span", null, "New message ↓")),
    h(ChatComposer, {
      draft,
      onDraft,
      onSend,
      warning: messages && (replyTime.state === "closed" || replyTime.state === "never") ? replyClosedText(replyTime.state) : ""
    })
  ));
}
