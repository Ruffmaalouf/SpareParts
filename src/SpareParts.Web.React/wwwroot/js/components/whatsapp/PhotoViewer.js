import { h, useCallback, useEffect, useRef, useState } from "../../core/react-runtime.js";
import { Avatar, ChatIcon, SlantButton } from "./chat-icons.js";
import { ChatPhoto } from "./ChatPhoto.js";
import { captionOf, clock, dayLabel, initialsOf, isOutbound, messageTime } from "./chat-text.js";
import { useChatMedia } from "./chat-media.js";
import { saveAs } from "./save-as.js";

const ALBUM_GAP_MS = 2 * 60 * 1000;

export function PhotoViewer({ photos, photoId, name, initials, user, store, onPick, onClose }) {
  const index = Math.max(0, photos.findIndex((photo) => photo.id === photoId));
  const photo = photos[index];
  const { url, failed } = useChatMedia(store, photo);
  const [size, setSize] = useState(null);
  const dialog = useRef(null);
  const film = useRef(null);
  const isMine = isOutbound(photo);
  const time = messageTime(photo);
  const caption = captionOf(photo) || albumCaption(photos, index);

  const move = useCallback((step) => {
    const next = photos[index + step];
    if (next) onPick(next);
  }, [photos, index, onPick]);

  useEffect(() => {
    const box = dialog.current;
    box.showModal();
    return () => box.close();
  }, []);

  useEffect(() => {
    setSize(null);
    film.current?.querySelector("[aria-current]")?.scrollIntoView({ block: "nearest", inline: "center" });
  }, [photo.id]);

  const onKeyDown = (event) => {
    if (event.key === "ArrowLeft") move(-1);
    if (event.key === "ArrowRight") move(1);
  };
  const closeOutside = (event) => { if (event.target === event.currentTarget) onClose(); };

  return h("dialog", {
    className: "wa-viewer",
    "aria-label": "Photo",
    ref: dialog,
    dir: "ltr",
    onKeyDown,
    onCancel: (event) => {
      event.preventDefault();
      onClose();
    }
  },
    h("header", { className: "wa-viewer-top" },
      h(Avatar, { initials: isMine ? initialsOf(user?.fullName || user?.username) : initials, active: true }),
      h("div", null,
        h("h2", { dir: "auto" }, isMine ? `You, to ${name}` : name),
        h("p", null, time ? `${dayLabel(time)} ${clock(time)}` : "")),
      h("div", { className: "wa-viewer-actions" },
        h(SlantButton, { onClick: () => saveAs(url, photoName(time, photo.id)), disabled: !url }, h(ChatIcon, { name: "save" }), "Save photo"),
        h("button", { type: "button", className: "wa-viewer-close", onClick: onClose, "aria-label": "Close photo" }, h(ChatIcon, { name: "close" })))),
    h("div", { className: "wa-viewer-stage", onClick: closeOutside },
      h("button", { type: "button", className: "wa-viewer-move", onClick: () => move(-1), disabled: index === 0, "aria-label": "Previous photo" }, h("span", null, h(ChatIcon, { name: "back" }))),
      h("div", { className: "wa-viewer-frame", style: size ? { "--wide": size.width, "--high": size.height } : undefined },
        url
          ? h("img", { src: url, alt: caption || "Photo", onLoad: (event) => setSize({ width: event.target.naturalWidth, height: event.target.naturalHeight }) })
          : h("span", { className: "wa-photo-wait" }, h(ChatIcon, { name: failed ? "warn" : "camera" }), h("small", null, failed ? "Photo not available" : "Loading photo")),
        h("i"), h("i"), h("i"), h("i")),
      h("button", { type: "button", className: "wa-viewer-move", onClick: () => move(1), disabled: index === photos.length - 1, "aria-label": "Next photo" }, h("span", null, h(ChatIcon, { name: "next" })))),
    h("p", { className: "wa-viewer-words", dir: "auto" }, caption),
    h("div", { className: "wa-film", ref: film }, photos.map((item) => h(ChatPhoto, {
      key: item.id,
      store,
      message: item,
      selected: item.id === photo.id,
      onOpen: onPick,
      label: "Show this photo"
    })))
  );
}

// Photos sent together carry their words on the first one only.
function albumCaption(photos, index) {
  const photo = photos[index];
  for (let place = index - 1; place >= 0; place--) {
    const earlier = photos[place];
    if (earlier.direction !== photo.direction || Math.abs(messageTime(photo) - messageTime(earlier)) > ALBUM_GAP_MS) return "";
    const words = captionOf(earlier);
    if (words) return words;
  }

  return "";
}

function photoName(time, id) {
  const two = (value) => String(value).padStart(2, "0");
  return time
    ? `whatsapp-${time.getFullYear()}-${two(time.getMonth() + 1)}-${two(time.getDate())}-${id}.jpg`
    : `whatsapp-${id}.jpg`;
}
