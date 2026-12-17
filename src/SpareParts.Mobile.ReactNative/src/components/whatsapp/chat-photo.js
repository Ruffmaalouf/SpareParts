const React = require("react");
const { Image, Pressable, Text, View } = require("react-native");
const { useTheme } = require("../../theme/theme-context");
const { ChatIcon } = require("./chat-icon");
const { C, s } = require("./chat-style");
const { useChatMedia } = require("./use-chat-media");

const el = React.createElement;

function ChatPhoto({ store, message, style, onOpen, zoomMark, contain, small, label }) {
  const { t } = useTheme();
  const { source, failed, onError } = useChatMedia(store, message);
  return el(Pressable, {
    accessibilityRole: "imagebutton",
    accessibilityLabel: label || t("whatsapp.openPhoto", "Open photo"),
    disabled: !source || !onOpen,
    onPress: () => onOpen(message),
    style: ({ pressed }) => [s.photo, style, pressed && s.pressed]
  },
    source && el(Image, { source, style: s.photoImage, resizeMode: contain ? "contain" : "cover", onError }),
    !source && el(View, { style: s.photoWait },
      el(ChatIcon, { name: failed ? "warn" : "camera", size: 22, color: C.mute }),
      !small && el(Text, { style: s.photoWaitText }, failed ? t("whatsapp.photoMissing", "Photo not available") : t("whatsapp.photoLoading", "Loading photo"))
    ),
    source && zoomMark && el(View, { style: s.zoom }, el(ChatIcon, { name: "zoom", size: 14, color: "#ffffff" }))
  );
}

module.exports = { ChatPhoto };
