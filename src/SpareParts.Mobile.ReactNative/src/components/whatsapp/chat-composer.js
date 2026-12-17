const React = require("react");
const { Image, Pressable, ScrollView, Text, TextInput, View } = require("react-native");
const { isArabic } = require("../../core/chat-text");
const { useTheme } = require("../../theme/theme-context");
const { ChatButton } = require("./chat-button");
const { ChatIcon } = require("./chat-icon");
const { C, s } = require("./chat-style");
const { IconButton } = require("./icon-button");
const { MAX_PHOTOS, pickPhotos } = require("./pick-photos");
const { Shape } = require("./shape");

const { useState } = React;
const el = React.createElement;

function ChatComposer({ draft, onDraft, onSend, warning, bottom }) {
  const { t } = useTheme();
  const [problem, setProblem] = useState("");
  const [isPicking, setIsPicking] = useState(false);
  const canSend = Boolean(draft.text.trim() || draft.photos.length);

  const pick = async (fromCamera) => {
    setIsPicking(false);
    setProblem("");
    try {
      const picked = await pickPhotos({ fromCamera, room: MAX_PHOTOS - draft.photos.length, t });
      if (picked.photos.length > 0) onDraft({ photos: [...draft.photos, ...picked.photos] });
      setProblem(picked.problem);
    } catch (failure) {
      setProblem(failure.message || t("whatsapp.photoError", "The photo could not be added."));
    }
  };

  const send = async () => {
    if (!canSend) return;
    setProblem("");
    setIsPicking(false);
    try {
      await onSend(draft);
    } catch (failure) {
      setProblem(failure.message || t("whatsapp.sendError", "Could not send the message."));
    }
  };

  return el(View, { style: [s.write, { paddingBottom: bottom }] },
    Boolean(warning) && el(View, { style: s.note },
      el(ChatIcon, { name: "wait", size: 18, color: C.soft }),
      el(Text, { style: s.noteText }, warning)
    ),
    Boolean(problem) && el(View, { style: s.note, accessibilityLiveRegion: "polite" },
      el(ChatIcon, { name: "warn", size: 18, color: C.bad }),
      el(Text, { style: [s.noteText, s.bad] }, problem)
    ),
    isPicking && el(View, { style: s.pick },
      el(ChatButton, { title: t("whatsapp.takePhoto", "Take a photo"), tone: "steel", style: s.grow, onPress: () => pick(true) }),
      el(ChatButton, { title: t("whatsapp.choosePhotos", "Choose photos"), tone: "steel", style: s.grow, onPress: () => pick(false) })
    ),
    el(View, { style: s.writeRow },
      el(IconButton, { icon: isPicking ? "close" : "camera", label: t("whatsapp.addPhoto", "Add photo"), color: C.text, style: s.add, onPress: () => setIsPicking(!isPicking) }),
      el(View, { style: s.field },
        draft.photos.length > 0 && el(AddedPhotos, { photos: draft.photos, onRemove: (photo) => onDraft({ photos: draft.photos.filter((item) => item !== photo) }) }),
        el(TextInput, {
          style: [s.fieldInput, isArabic(draft.text) && s.arabic],
          value: draft.text,
          onChangeText: (text) => onDraft({ text }),
          multiline: true,
          selectionColor: C.red2,
          accessibilityLabel: t("whatsapp.writeMessage", "Write a message"),
          placeholder: t("whatsapp.writeMessage", "Write a message"),
          placeholderTextColor: C.mute
        })
      ),
      el(Pressable, {
        accessibilityRole: "button",
        accessibilityLabel: t("whatsapp.send", "Send"),
        accessibilityState: { disabled: !canSend },
        disabled: !canSend,
        onPress: send,
        style: ({ pressed }) => [pressed && s.pressed, !canSend && s.disabled]
      }, el(Shape, { tone: "red", cut: 12, style: s.send }, el(ChatIcon, { name: "send", size: 24, color: "#ffffff" })))
    )
  );
}

function AddedPhotos({ photos, onRemove }) {
  const { t } = useTheme();
  const isOne = photos.length === 1;
  return el(View, { style: s.added },
    el(ScrollView, { horizontal: true, style: s.addedPhotos, showsHorizontalScrollIndicator: false, keyboardShouldPersistTaps: "handled" },
      photos.map((photo) => el(View, { key: photo.key, style: s.addedPhoto },
        el(Image, { source: { uri: photo.uri }, style: s.photoImage, resizeMode: "cover" }),
        el(IconButton, { icon: "close", label: t("whatsapp.removePhoto", "Remove photo"), size: 17, color: "#ffffff", style: s.addedRemove, onPress: () => onRemove(photo) })
      ))
    ),
    el(View, { style: s.grow },
      el(Text, { style: s.addedTitle, numberOfLines: 1 }, isOne ? t("whatsapp.photoAdded", "1 photo added") : t("whatsapp.photosAdded", "{count} photos added", { count: photos.length })),
      el(Text, { style: s.addedHint, numberOfLines: 2 }, isOne ? t("whatsapp.photoGoes", "It goes with your message") : t("whatsapp.photosGo", "They go with your message"))
    )
  );
}

module.exports = { ChatComposer };
