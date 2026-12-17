import { h, useEffect, useLayoutEffect, useRef, useState } from "../../core/react-runtime.js";
import { readChatPhoto } from "./chat-photo-file.js";
import { ChatIcon, SlantButton } from "./chat-icons.js";

const MAX_PHOTOS = 10;
const MAX_HEIGHT = 168;

export function ChatComposer({ draft, onDraft, onSend, warning }) {
  const [problem, setProblem] = useState("");
  const field = useRef(null);
  const picker = useRef(null);
  const latest = useRef(draft);
  latest.current = draft;
  const canSend = Boolean(draft.text.trim() || draft.photos.length);

  useEffect(() => { field.current?.focus({ preventScroll: true }); }, []);

  useLayoutEffect(() => {
    const box = field.current;
    box.style.height = "auto";
    box.style.height = `${Math.min(MAX_HEIGHT, box.scrollHeight)}px`;
    box.style.overflowY = box.scrollHeight > MAX_HEIGHT ? "auto" : "hidden";
  }, [draft.text]);

  const change = (next) => {
    latest.current = next;
    onDraft(next);
  };

  const addPhotos = async (files) => {
    setProblem("");
    for (const file of files) {
      if (latest.current.photos.length >= MAX_PHOTOS) {
        setProblem(`You can send ${MAX_PHOTOS} photos at a time.`);
        return;
      }

      try {
        const photo = await readChatPhoto(file);
        change({ ...latest.current, photos: [...latest.current.photos, photo] });
      } catch (failure) {
        setProblem(failure.message);
      }
    }
  };

  const removePhoto = (photo) => {
    URL.revokeObjectURL(photo.previewUrl);
    change({ ...latest.current, photos: latest.current.photos.filter((item) => item !== photo) });
  };

  const send = async () => {
    if (!canSend) return;
    setProblem("");
    try {
      await onSend(draft);
    } catch (failure) {
      setProblem(failure.message || "The message could not be sent.");
    }
  };

  return h("footer", { className: "wa-composer" },
    warning && h("p", { className: "wa-composer-note" }, h(ChatIcon, { name: "wait" }), warning),
    problem && h("p", { className: "wa-composer-note is-bad", role: "alert" }, h(ChatIcon, { name: "warn" }), problem),
    h("div", { className: "wa-write" },
      h("button", { type: "button", className: "wa-add", onClick: () => picker.current.click(), "aria-label": "Add photo", title: "Add photo" }, h(ChatIcon, { name: "image" })),
      h("input", {
        ref: picker,
        type: "file",
        accept: "image/*",
        multiple: true,
        hidden: true,
        onChange: (event) => {
          const files = [...event.target.files];
          event.target.value = "";
          addPhotos(files);
        }
      }),
      h("div", { className: "wa-field" },
        draft.photos.length > 0 && h(AddedPhotos, { photos: draft.photos, onRemove: removePhoto }),
        h("textarea", {
          ref: field,
          rows: 1,
          dir: "auto",
          value: draft.text,
          placeholder: "Write a message",
          "aria-label": "Write a message",
          onChange: (event) => change({ ...latest.current, text: event.target.value }),
          onPaste: (event) => {
            const photos = [...event.clipboardData.files].filter((file) => file.type.startsWith("image/"));
            if (photos.length === 0) return;
            event.preventDefault();
            addPhotos(photos);
          },
          onKeyDown: (event) => {
            if (event.key !== "Enter" || event.shiftKey || event.nativeEvent.isComposing) return;
            event.preventDefault();
            send();
          }
        })),
      h(SlantButton, { tone: "is-red", className: "wa-send", onClick: send, disabled: !canSend },
        "Send",
        h("kbd", { "aria-hidden": "true" }, "↵")))
  );
}

function AddedPhotos({ photos, onRemove }) {
  const isOne = photos.length === 1;
  return h("div", { className: "wa-added" },
    photos.map((photo) => h("span", { key: photo.previewUrl, className: "wa-added-photo" },
      h("img", { src: photo.previewUrl, alt: "" }),
      !isOne && h("button", { type: "button", onClick: () => onRemove(photo), "aria-label": "Remove this photo" }, h(ChatIcon, { name: "close" })))),
    h("span", { className: "wa-added-words" },
      h("b", null, isOne ? "1 photo added" : `${photos.length} photos added`),
      isOne ? "It goes with your message" : "They go with your message"),
    isOne && h("button", { type: "button", className: "wa-added-remove", onClick: () => onRemove(photos[0]), "aria-label": "Remove photo" }, h(ChatIcon, { name: "close" })));
}
