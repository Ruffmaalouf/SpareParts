import { h, useEffect, useRef, useState } from "../../core/react-runtime.js";
import { ChatIcon } from "./chat-icons.js";
import { useChatMedia } from "./chat-media.js";

// A photo of a chat. It is only fetched once it is about to be seen.
export function ChatPhoto({ store, message, onOpen, selected = false, zoomMark = false, label = "Open photo" }) {
  const frame = useRef(null);
  const [isNear, setIsNear] = useState(() => !("IntersectionObserver" in window));
  const { url, failed } = useChatMedia(store, isNear ? message : null);
  const isMissing = failed || message.mediaStatus === "Failed";

  useEffect(() => {
    if (isNear || !frame.current) return undefined;
    const observer = new IntersectionObserver((entries) => {
      if (entries.some((entry) => entry.isIntersecting)) setIsNear(true);
    }, { rootMargin: "300px" });
    observer.observe(frame.current);
    return () => observer.disconnect();
  }, [isNear]);

  return h("button", {
    type: "button",
    ref: frame,
    className: selected ? "wa-photo is-selected" : "wa-photo",
    onClick: () => onOpen?.(message),
    disabled: !url || !onOpen,
    "aria-label": label,
    "aria-current": selected || undefined
  },
    url && h("img", { src: url, alt: "", draggable: false }),
    !url && h("span", { className: "wa-photo-wait" },
      h(ChatIcon, { name: isMissing ? "warn" : "camera" }),
      h("small", null, isMissing ? "Photo not available" : "Loading photo")),
    url && zoomMark && h("span", { className: "wa-photo-zoom" }, h(ChatIcon, { name: "zoom" }))
  );
}
