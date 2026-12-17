const React = require("react");
const { Pressable, Text, View } = require("react-native");
const { captionOf, clock, failureReason, isArabic, isOutbound, messageTime } = require("../../core/chat-text");
const { useTheme } = require("../../theme/theme-context");
const { ChatFile } = require("./chat-file");
const { ChatIcon } = require("./chat-icon");
const { ChatPhoto } = require("./chat-photo");
const { C, s } = require("./chat-style");
const { Shape } = require("./shape");
const { Ticks } = require("./ticks");
const { VoiceNote } = require("./voice-note");

const el = React.createElement;

function photoStyle(messages, index) {
  if (messages[0].mediaType === "sticker") return s.sticker;
  return messages.length === 1 || (messages.length === 3 && index === 0) ? s.photoWide : s.photoHalf;
}

function ChatBubble({ messages, store, player, onOpenPhoto, onRetry }) {
  const { t } = useTheme();
  const first = messages[0];
  const last = messages[messages.length - 1];
  const isMine = isOutbound(first);
  const isFailed = first.status === "Failed";
  const isSticker = first.mediaType === "sticker";
  const isPhoto = first.mediaType === "image" || isSticker;
  const isVoice = first.mediaType === "audio";
  const isFile = first.mediaType === "video" || first.mediaType === "document";
  const text = isFile ? "" : captionOf(first);
  const meta = el(View, { style: s.meta },
    el(Text, { style: [s.metaText, isMine && s.metaMine] }, clock(messageTime(last))),
    isMine && el(Ticks, { status: last.status, color: "#dfb0a8" })
  );

  return el(View, { style: isMine ? s.sideMine : s.side },
    el(Shape, {
      outline: isMine ? "cutRight" : "cutLeft",
      tone: isMine ? "mine" : "inbound",
      cut: 12,
      style: [s.bubble, (isPhoto || isFile) && s.bubbleMedia, isFailed && s.bubbleFailed]
    },
      isPhoto && el(View, { style: isSticker ? null : s.photos },
        messages.map((message, index) => el(ChatPhoto, {
          key: String(message.id),
          store,
          message,
          style: photoStyle(messages, index),
          contain: isSticker,
          zoomMark: !isSticker,
          onOpen: isSticker ? null : onOpenPhoto
        }))
      ),
      isFile && el(ChatFile, { store, message: first }),
      isVoice
        ? el(VoiceNote, { message: first, player }, meta)
        : el(View, { style: [s.line, (isPhoto || isFile) && s.lineMedia] },
          Boolean(text) && el(Text, { style: [s.words, isArabic(text) && s.arabic], selectable: true }, text),
          !first.mediaType && first.attachmentCount > 0 && el(View, { style: s.attached },
            el(ChatIcon, { name: "image", size: 17, color: C.soft }),
            el(Text, { style: s.attachedText }, first.attachmentCount === 1
              ? t("whatsapp.onePhoto", "1 photo")
              : t("whatsapp.morePhotos", "{count} photos", { count: first.attachmentCount }))
          ),
          meta
        )
    ),
    isFailed && el(View, { style: s.problem },
      el(View, { style: s.problemLine },
        el(ChatIcon, { name: "warn", size: 16, color: C.bad }),
        el(Text, { style: s.problemText }, t("whatsapp.notSent", "Not sent: {reason}", { reason: failureReason(first.errorMessage, t) }))
      ),
      first.referenceType === "Conversation" && el(Pressable, { accessibilityRole: "button", hitSlop: 8, style: s.again, onPress: () => onRetry(first.id) },
        el(Text, { style: s.againText }, t("whatsapp.tryAgain", "Try again"))
      )
    )
  );
}

module.exports = { ChatBubble };
