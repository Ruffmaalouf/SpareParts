const React = require("react");
const { FlatList, Image, Modal, ScrollView, Text, useWindowDimensions, View } = require("react-native");
const { useSafeAreaInsets } = require("react-native-safe-area-context");
const { clock, dayLabel, initialsOf, isOutbound, localeOf, messageTime, photoCaption, safeFileName } = require("../../core/chat-text");
const { useTheme } = require("../../theme/theme-context");
const { ChatAvatar } = require("./chat-avatar");
const { saveFile } = require("./chat-device");
const { ChatIcon } = require("./chat-icon");
const { ChatPhoto } = require("./chat-photo");
const { C, s } = require("./chat-style");
const { IconButton } = require("./icon-button");
const { useChatMedia } = require("./use-chat-media");

const { useCallback, useEffect, useRef, useState } = React;
const el = React.createElement;
const FILM_STEP = 60;
const keyOf = (photo) => String(photo.id);

function PhotoPage({ store, photo, width, height }) {
  const { t } = useTheme();
  const { source, failed, onError } = useChatMedia(store, photo);
  return el(View, { style: { width, height } },
    source
      ? el(Image, { source, style: s.photoImage, resizeMode: "contain", onError, accessibilityLabel: t("whatsapp.photo", "Photo") })
      : el(View, { style: s.photoWait },
        el(ChatIcon, { name: failed ? "warn" : "camera", size: 30, color: C.mute }),
        el(Text, { style: s.photoWaitText }, failed ? t("whatsapp.photoMissing", "Photo not available") : t("whatsapp.photoLoading", "Loading photo"))
      )
  );
}

// All photos of the chat, one per page: swipe, or pick one from the row at the bottom.
function PhotoViewer({ photos, startId, name, initials, user, store, now, onClose }) {
  const { t, languageKey } = useTheme();
  const { width } = useWindowDimensions();
  const insets = useSafeAreaInsets();
  const pages = useRef(null);
  const film = useRef(null);
  const [photoId, setPhotoId] = useState(startId);
  const [saving, setSaving] = useState({ isBusy: false, done: "", problem: "" });
  const [height, setHeight] = useState(0);
  const index = Math.max(0, photos.findIndex((photo) => photo.id === photoId));
  const photo = photos[index];
  const isMine = isOutbound(photo);
  const time = messageTime(photo);

  const show = useCallback((next) => {
    const place = photos.findIndex((item) => item.id === next.id);
    setPhotoId(next.id);
    setSaving((value) => ({ ...value, done: "", problem: "" }));
    if (pages.current && place >= 0) pages.current.scrollToOffset({ offset: place * width, animated: false });
  }, [photos, width]);

  useEffect(() => {
    if (film.current) film.current.scrollTo({ x: Math.max(0, (index * FILM_STEP) - (width / 2) + FILM_STEP), animated: true });
  }, [index, width]);

  const onScroll = useCallback(({ nativeEvent }) => {
    const next = photos[Math.round(nativeEvent.contentOffset.x / width)];
    if (!next || next.id === photoId) return;
    setPhotoId(next.id);
    setSaving((value) => ({ ...value, done: "", problem: "" }));
  }, [photos, photoId, width]);

  const save = async () => {
    setSaving({ isBusy: true, done: "", problem: "" });
    try {
      const name = safeFileName(`whatsapp-${time ? time.toISOString().slice(0, 10) : "photo"}-${photo.id}`, "jpg");
      const isSaved = await saveFile(await store.load(photo.id), name);
      setSaving({ isBusy: false, done: isSaved ? t("whatsapp.photoSaved", "Photo saved") : "", problem: "" });
    } catch {
      setSaving({ isBusy: false, done: "", problem: t("whatsapp.photoSaveError", "The photo could not be saved.") });
    }
  };

  return el(Modal, { visible: true, animationType: "fade", onRequestClose: onClose, statusBarTranslucent: true, navigationBarTranslucent: true },
    el(View, { style: [s.viewer, { paddingTop: insets.top, paddingBottom: Math.max(insets.bottom, 14) }] },
      el(View, { style: s.viewerHead },
        el(ChatAvatar, { initials: isMine ? initialsOf(user && (user.fullName || user.username)) : initials, active: true }),
        el(View, { style: s.grow },
          el(Text, { style: s.headName, numberOfLines: 1 }, isMine ? t("whatsapp.youTo", "You, to {name}", { name }) : name),
          time && el(Text, { style: s.viewerTime }, `${dayLabel(time, now, t, localeOf(languageKey))} ${clock(time)}`)
        ),
        el(IconButton, { icon: "save", label: t("whatsapp.savePhoto", "Save photo"), color: C.text, disabled: saving.isBusy, onPress: save }),
        el(IconButton, { icon: "close", label: t("whatsapp.closePhoto", "Close photo"), color: C.text, size: 28, onPress: onClose })
      ),
      el(View, { style: s.grow, onLayout: ({ nativeEvent }) => setHeight(nativeEvent.layout.height) }, height > 0 && el(FlatList, {
        ref: pages,
        extraData: height,
        data: photos,
        keyExtractor: keyOf,
        horizontal: true,
        pagingEnabled: true,
        showsHorizontalScrollIndicator: false,
        initialScrollIndex: index,
        initialNumToRender: 1,
        windowSize: 3,
        getItemLayout: (_, place) => ({ length: width, offset: width * place, index: place }),
        onScroll,
        scrollEventThrottle: 50,
        renderItem: ({ item }) => el(PhotoPage, { store, photo: item, width, height })
      })),
      el(Text, { style: [s.viewerWords, Boolean(saving.problem) && s.bad], accessibilityLiveRegion: "polite" }, saving.problem || saving.done || photoCaption(photos, index)),
      el(ScrollView, { ref: film, horizontal: true, style: s.film, showsHorizontalScrollIndicator: false, contentContainerStyle: s.filmContent },
        photos.map((item) => el(ChatPhoto, {
          key: keyOf(item),
          store,
          message: item,
          small: true,
          style: [s.filmPhoto, item.id === photo.id && s.filmPhotoOn],
          label: t("whatsapp.showPhoto", "Show this photo"),
          onOpen: show
        }))
      )
    )
  );
}

module.exports = { PhotoViewer };
