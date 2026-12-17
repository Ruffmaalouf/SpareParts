import { h } from "../../core/react-runtime.js";
import { ChatFile } from "./ChatFile.js";
import { ChatIcon, Ticks } from "./chat-icons.js";
import { ChatPhoto } from "./ChatPhoto.js";
import { captionOf, clock, isArabic, isOutbound, messageTime } from "./chat-text.js";
import { VoiceNote } from "./VoiceNote.js";

const PHOTO_TYPES = ["image", "sticker"];

export function ChatBubble({ messages, store, player, onOpenPhoto, onRetry }) {
  const first = messages[0];
  const last = messages[messages.length - 1];
  const isMine = isOutbound(first);
  const isFailed = first.status === "Failed";
  const isPhoto = PHOTO_TYPES.includes(first.mediaType);
  const isVoice = first.mediaType === "audio";
  const isFile = first.mediaType === "video" || first.mediaType === "document";
  const text = isFile ? "" : captionOf(first);
  const meta = h("span", { className: "wa-meta" },
    h("time", null, clock(messageTime(last))),
    isMine && h(Ticks, { status: last.status }));
  const words = text && h("span", { className: isArabic(text) ? "wa-words is-arabic" : "wa-words", dir: "auto" }, text);
  const kind = [
    "wa-bubble",
    isMine ? "is-mine" : "",
    isFailed ? "is-failed" : "",
    isPhoto || isFile ? "has-media" : "",
    isVoice ? "has-voice" : ""
  ].filter(Boolean).join(" ");

  return h("div", { className: isMine ? "wa-row is-mine" : "wa-row" },
    h("article", { className: kind }, h("div", null,
      isPhoto && h("div", { className: `wa-photos has-${messages.length}${first.mediaType === "sticker" ? " is-sticker" : ""}` },
        messages.map((message) => h(ChatPhoto, {
          key: message.id,
          store,
          message,
          zoomMark: true,
          onOpen: onOpenPhoto
        }))),
      isFile && h(ChatFile, { store, message: first }),
      isVoice
        ? h(VoiceNote, { message: first, player }, meta)
        : h("div", { className: "wa-line" },
          h("span", { className: "wa-content" },
            words,
            !first.mediaType && first.attachmentCount > 0 && h("span", { className: "wa-attached" },
              h(ChatIcon, { name: "image" }),
              first.attachmentCount === 1 ? "1 photo" : `${first.attachmentCount} photos`)),
          meta)
    )),
    isFailed && h("p", { className: "wa-problem" },
      h(ChatIcon, { name: "warn" }),
      h("span", null, `Not sent: ${reason(first.errorMessage)}`),
      first.referenceType === "Conversation" && h("button", { type: "button", onClick: () => onRetry(first.id) }, "Try again"))
  );
}

function reason(message) {
  const text = String(message || "").trim().replace(/\.$/, "");
  if (!text) return "WhatsApp did not take it";
  return /^[A-Z][a-z]/.test(text) && !text.startsWith("WhatsApp") ? text[0].toLowerCase() + text.slice(1) : text;
}
