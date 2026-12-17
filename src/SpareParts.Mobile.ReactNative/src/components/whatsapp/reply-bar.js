const React = require("react");
const { Text, View } = require("react-native");
const SvgModule = require("react-native-svg");
const { useTheme } = require("../../theme/theme-context");
const { C, s } = require("./chat-style");

const Svg = SvgModule.default;
const { Polygon } = SvgModule;
const el = React.createElement;
const HOURS = 24;
const STEP = 10;

// One light for every hour left of WhatsApp's 24-hour reply time.
function ReplyBar({ replyTime }) {
  const { t } = useTheme();
  if (replyTime.state !== "open" && replyTime.state !== "low") return null;
  // The last hour stays lit until the time is over.
  const lit = Math.max(1, Math.floor(replyTime.hours));
  const color = replyTime.state === "low" ? C.red2 : "#e4e7ea";
  return el(View, { style: s.left, accessible: true },
    el(Text, { style: s.leftTime }, replyTime.label),
    el(Text, { style: s.leftText }, t("whatsapp.leftToReply", "left to reply")),
    el(View, { style: s.leftBar },
      el(Svg, { width: "100%", height: 8, viewBox: `0 0 ${HOURS * STEP} 8`, preserveAspectRatio: "none" },
        Array.from({ length: HOURS }, (_, hour) => {
          const x = hour * STEP;
          return el(Polygon, { key: hour, points: `${x + 2.3},0 ${x + 9.6},0 ${x + 7.3},8 ${x},8`, fill: hour < lit ? color : "rgba(255,255,255,0.13)" });
        })
      )
    )
  );
}

module.exports = { ReplyBar };
