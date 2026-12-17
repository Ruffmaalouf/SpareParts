const React = require("react");
const { Pressable, Text, View } = require("react-native");
const { captionOf, safeFileName } = require("../../core/chat-text");
const { useTheme } = require("../../theme/theme-context");
const { saveFile } = require("./chat-device");
const { ChatIcon } = require("./chat-icon");
const { s } = require("./chat-style");

const { useState } = React;
const el = React.createElement;

function ChatFile({ store, message }) {
  const { t } = useTheme();
  const [state, setState] = useState({ isLoading: false, isSaved: false, error: "" });
  const isVideo = message.mediaType === "video";
  const isReady = message.mediaStatus === "Stored";
  const title = captionOf(message) || (isVideo ? t("whatsapp.video", "Video") : t("whatsapp.file", "File"));

  const open = async () => {
    setState({ isLoading: true, isSaved: false, error: "" });
    try {
      const isSaved = await saveFile(await store.load(message.id), safeFileName(title, isVideo ? "mp4" : ""));
      setState({ isLoading: false, isSaved, error: "" });
    } catch {
      setState({ isLoading: false, isSaved: false, error: t("whatsapp.fileError", "Could not open this file.") });
    }
  };

  const hint = state.error
    || (message.mediaStatus === "Failed" ? t("whatsapp.notFetched", "Could not be fetched from WhatsApp")
      : !isReady ? t("whatsapp.fetching", "Fetching from WhatsApp…")
        : state.isLoading ? t("whatsapp.opening", "Opening…")
          : state.isSaved ? t("whatsapp.fileSaved", "Saved") : t("whatsapp.tapToSave", "Tap to save"));
  return el(Pressable, { accessibilityRole: "button", onPress: open, disabled: !isReady || state.isLoading, style: ({ pressed }) => [s.file, pressed && s.pressed] },
    el(View, { style: s.fileIcon }, el(ChatIcon, { name: isVideo ? "video" : "file", size: 23 })),
    el(View, { style: { flexShrink: 1 } },
      el(Text, { style: s.fileName, numberOfLines: 2 }, title),
      el(Text, { style: s.fileHint }, hint)
    )
  );
}

module.exports = { ChatFile };
