import { h, useState } from "../../core/react-runtime.js";
import { ChatIcon } from "./chat-icons.js";
import { captionOf } from "./chat-text.js";
import { saveAs } from "./save-as.js";

const names = { video: "Video", document: "File" };

// Videos open inside the chat; any other file is saved to the computer.
export function ChatFile({ store, message }) {
  const [state, setState] = useState({ isLoading: false, videoUrl: null, error: "" });
  const isVideo = message.mediaType === "video";
  const isReady = message.mediaStatus === "Stored";
  const title = captionOf(message) || names[message.mediaType] || "File";

  const open = async () => {
    setState({ isLoading: true, videoUrl: null, error: "" });
    try {
      const { url } = await store.load(message.id);
      if (!isVideo) saveAs(url, title);
      setState({ isLoading: false, videoUrl: isVideo ? url : null, error: "" });
    } catch (failure) {
      setState({ isLoading: false, videoUrl: null, error: failure.message || "Could not open this file." });
    }
  };

  if (state.videoUrl) {
    return h("video", { className: "wa-video", src: state.videoUrl, controls: true, autoPlay: true, playsInline: true });
  }

  const hint = state.error
    || (message.mediaStatus === "Failed" ? "Could not be fetched from WhatsApp"
      : !isReady ? "Fetching from WhatsApp…"
        : state.isLoading ? "Opening…"
          : isVideo ? "Click to play" : "Click to save");
  return h("button", { type: "button", className: "wa-file", onClick: open, disabled: !isReady || state.isLoading },
    h("span", { className: "wa-file-icon" }, h(ChatIcon, { name: isVideo ? "video" : "file" })),
    h("span", null, h("b", { dir: "auto" }, title), h("small", null, hint)));
}
