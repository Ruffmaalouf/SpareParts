const React = require("react");
const { Pressable, Text, View } = require("react-native");
const SvgModule = require("react-native-svg");
const { duration } = require("../../core/chat-text");
const { useTheme } = require("../../theme/theme-context");
const { PlayIcon } = require("./chat-icon");
const { C, s } = require("./chat-style");
const { Shape } = require("./shape");

const Svg = SvgModule.default;
const { Rect } = SvgModule;
const { useRef } = React;
const el = React.createElement;
const WIDTH = 270;
const HEIGHT = 34;
const FLAT_WAVE = "2".repeat(56);

function VoiceNote({ message, player, children }) {
  const { t } = useTheme();
  const waveWidth = useRef(1);
  const isCurrent = player.state.id === message.id;
  const { isPlaying, position, length, error } = isCurrent ? player.state : { isPlaying: false, position: 0, length: 0, error: "" };
  const total = length || message.mediaDurationSeconds || 0;
  const played = total > 0 ? Math.min(1, position / total) : 0;
  const isReady = message.mediaStatus === "Stored";
  const levels = message.mediaWaveform || FLAT_WAVE;
  const step = WIDTH / levels.length;
  const waitText = message.mediaStatus === "Failed"
    ? t("whatsapp.voiceNotFetched", "This voice note could not be fetched from WhatsApp.")
    : t("whatsapp.voiceFetching", "Fetching the voice note from WhatsApp…");

  return el(View, null,
    el(View, { style: s.voice },
      el(Pressable, {
        accessibilityRole: "button",
        accessibilityLabel: isPlaying ? t("whatsapp.pauseVoice", "Pause voice note") : t("whatsapp.playVoice", "Play voice note"),
        disabled: !isReady,
        hitSlop: 4,
        onPress: () => player.toggle(message),
        style: ({ pressed }) => [pressed && s.pressed, !isReady && s.disabled]
      }, el(Shape, { tone: "red", cut: 10, style: s.play }, el(PlayIcon, { playing: isPlaying }))),
      el(Pressable, {
        style: s.wave,
        disabled: !isReady,
        accessibilityLabel: t("whatsapp.voicePlace", "Place in the voice note"),
        onLayout: ({ nativeEvent }) => { waveWidth.current = nativeEvent.layout.width || 1; },
        onPress: ({ nativeEvent }) => player.seek(message, (nativeEvent.locationX ?? nativeEvent.offsetX ?? 0) / waveWidth.current)
      },
        el(View, { style: { pointerEvents: "none", opacity: isReady ? 1 : 0.4 } },
          el(Svg, { width: "100%", height: HEIGHT, viewBox: `0 0 ${WIDTH} ${HEIGHT}`, preserveAspectRatio: "none" },
            [...levels].map((level, index) => {
              const size = Math.max(2.6, (Number(level) + 1) / 10 * HEIGHT);
              return el(Rect, {
                key: index,
                x: index * step,
                y: (HEIGHT - size) / 2,
                width: step * 0.56,
                height: size,
                fill: (index + 0.5) / levels.length <= played ? C.red2 : "#8b8f95"
              });
            })
          )
        )
      ),
      isCurrent && !error && el(Pressable, {
        accessibilityRole: "button",
        accessibilityLabel: t("whatsapp.speed", "Speed {speed} times. Change speed", { speed: player.speed }),
        hitSlop: 9,
        onPress: player.nextSpeed
      }, el(Shape, { tone: "faint", cut: 5, style: s.speed }, el(Text, { style: s.speedText }, `${player.speed}×`))),
      el(View, { style: s.voiceSide },
        el(Text, { style: s.voiceLength }, total > 0 ? duration(isCurrent && position > 0 ? position : total) : "–:––"),
        children
      )
    ),
    !isReady && el(Text, { style: s.voiceNote }, waitText),
    Boolean(error) && el(Text, { style: [s.voiceNote, s.bad], accessibilityLiveRegion: "polite" }, error)
  );
}

module.exports = { VoiceNote };
