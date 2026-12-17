const React = require("react");
const { Image, PanResponder, Text, View } = require("react-native");
const { EmptyState } = require("../ui");
const { useTheme } = require("../../theme/theme-context");
const { isSidewaysDrag } = require("./sideways-drag");

const { useMemo, useRef, useState } = React;
const el = React.createElement;
const pixelsPerPhoto = 18;

/** The vehicle's photos as a walk-around: dragging sideways goes through them one by one. */
function WalkAroundViewer({ photos }) {
  const { palette, styles, t } = useTheme();
  const [index, setIndex] = useState(0);
  const indexRef = useRef(0);
  const dragStart = useRef(0);
  indexRef.current = index;

  const count = photos.length;
  const drag = useMemo(() => PanResponder.create({
    onMoveShouldSetPanResponder: (event, gesture) => count > 1 && isSidewaysDrag(event, gesture),
    onPanResponderTerminationRequest: () => false,
    onPanResponderGrant: () => { dragStart.current = indexRef.current; },
    onPanResponderMove: (_event, gesture) => {
      const moved = dragStart.current + Math.trunc(gesture.dx / pixelsPerPhoto);
      setIndex(((moved % count) + count) % count);
    }
  }), [count]);

  if (count === 0) {
    return el(EmptyState, { text: t("carTwin.noPhotos", "Upload photos for this vehicle to build a 360 degree walk-around.") });
  }

  return el(View, { style: { gap: 8 } },
    el(View, { style: styles.compatGraphFrame, ...drag.panHandlers },
      el(Image, {
        source: { uri: photos[index] },
        style: { width: "100%", height: 260, backgroundColor: palette.input },
        resizeMode: "contain",
        fadeDuration: 0,
        accessibilityLabel: t("carTwin.walkAround", "Vehicle walk-around")
      })
    ),
    el(View, { style: { flexDirection: "row", justifyContent: "space-between", gap: 12 } },
      el(Text, { style: styles.listRowSubtitle }, count > 1
        ? t("carTwin.dragPhotos", "Drag to rotate")
        : t("carTwin.morePhotos", "Add more photos for a smoother spin")),
      el(Text, { style: styles.compatMetricLabel }, `${index + 1} / ${count}`)
    )
  );
}

module.exports = { WalkAroundViewer };
