import { h } from "../../core/react-runtime.js";
import { ChatPhoto } from "./ChatPhoto.js";
import { ReplyGauge } from "./ReplyGauge.js";

export function ChatSide({ replyTime, photos, store, openPhotoId, onOpenPhoto }) {
  return h("aside", { className: "wa-panel wa-side" }, h("div", { className: "wa-panel-in" },
    h(ReplyGauge, { replyTime }),
    h("div", { className: "wa-side-title" },
      h("span", { className: "wa-eyebrow" }, "Photos"),
      h("b", null, photos.length)),
    photos.length > 0
      ? h("div", { className: "wa-gallery" }, [...photos].reverse().map((message) => h(ChatPhoto, {
        key: message.id,
        store,
        message,
        selected: message.id === openPhotoId,
        onOpen: onOpenPhoto
      })))
      : h("p", { className: "wa-quiet" }, "Photos of this chat show here.")
  ));
}
