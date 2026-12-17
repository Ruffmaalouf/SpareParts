import { h } from "../../core/react-runtime.js";
import { PlayIcon } from "./chat-icons.js";
import { duration } from "./chat-text.js";

const WIDTH = 270;
const HEIGHT = 34;
const FLAT_WAVE = "2".repeat(56);

export function VoiceNote({ message, player, children }) {
  const isCurrent = player.state.id === message.id;
  const { isPlaying, position, length, error } = isCurrent ? player.state : { isPlaying: false, position: 0, length: 0, error: "" };
  const total = length || message.mediaDurationSeconds || 0;
  const played = total > 0 ? Math.min(1, position / total) : 0;
  const isReady = message.mediaStatus === "Stored";
  const levels = message.mediaWaveform || FLAT_WAVE;
  const step = WIDTH / levels.length;

  const seek = (event) => {
    if (!isReady) return;
    const box = event.currentTarget.getBoundingClientRect();
    player.seek(message, (event.clientX - box.left) / box.width);
  };
  const seekByKey = (event) => {
    if (!isReady || !["ArrowLeft", "ArrowRight"].includes(event.key) || total <= 0) return;
    event.preventDefault();
    player.seek(message, (position + (event.key === "ArrowRight" ? 5 : -5)) / total);
  };

  return h("div", { className: "wa-voice-wrap" },
    h("div", { className: "wa-voice" },
      h("button", {
        type: "button",
        className: "wa-play",
        onClick: () => player.toggle(message),
        disabled: !isReady,
        "aria-label": isPlaying ? "Pause voice note" : "Play voice note"
      }, h("span", null, h(PlayIcon, { playing: isPlaying }))),
      h("svg", {
        className: isReady ? "wa-wave" : "wa-wave is-waiting",
        viewBox: `0 0 ${WIDTH} ${HEIGHT}`,
        preserveAspectRatio: "none",
        onClick: seek,
        onKeyDown: seekByKey,
        role: "slider",
        tabIndex: isReady ? 0 : -1,
        "aria-label": "Place in the voice note",
        "aria-valuemin": 0,
        "aria-valuemax": Math.round(total),
        "aria-valuenow": Math.round(position),
        "aria-valuetext": `${duration(position)} of ${duration(total)}`
      },
        [...levels].map((level, index) => {
          const size = Math.max(2.6, (Number(level) + 1) / 10 * HEIGHT);
          return h("rect", {
            key: index,
            className: (index + 0.5) / levels.length <= played ? "is-played" : undefined,
            x: index * step,
            y: (HEIGHT - size) / 2,
            width: step * 0.56,
            height: size,
            rx: 0.8
          });
        }),
        isCurrent && played > 0 && h("rect", { className: "wa-wave-head", x: Math.min(WIDTH - 2, WIDTH * played), y: 0, width: 2, height: HEIGHT })
      ),
      isCurrent && !error && h("button", {
        type: "button",
        className: "wa-speed",
        onClick: player.nextSpeed,
        "aria-label": `Speed ${player.speed} times. Change speed`
      }, h("span", null, `${player.speed}×`)),
      h("span", { className: "wa-voice-times" },
        h("span", { className: "wa-voice-length" }, total > 0 ? duration(isCurrent && position > 0 ? position : total) : "–:––"),
        children
      )
    ),
    !isReady && h("small", { className: "wa-voice-note" }, message.mediaStatus === "Failed" ? "This voice note could not be fetched from WhatsApp." : "Fetching the voice note from WhatsApp…"),
    error && h("small", { className: "wa-voice-note is-bad", role: "alert" }, error)
  );
}
