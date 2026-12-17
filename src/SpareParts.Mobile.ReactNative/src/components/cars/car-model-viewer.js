const React = require("react");
const { PanResponder, Text, View } = require("react-native");
const { Circle, Polygon, Svg } = require("react-native-svg");
const { carModelShapes, markerCount } = require("../../core/car-model");
const { useTheme } = require("../../theme/theme-context");
const { isSidewaysDrag } = require("./sideways-drag");

const { useEffect, useMemo, useRef, useState } = React;
const el = React.createElement;
const viewHeight = 230;
const turnEveryMs = 50;
const turnStep = 0.018;

function LegendDot({ color, label }) {
  const { styles } = useTheme();
  return el(View, { style: { flexDirection: "row", alignItems: "center", gap: 6 } },
    el(View, { style: { width: 10, height: 10, borderRadius: 5, backgroundColor: color } }),
    el(Text, { style: styles.listRowSubtitle }, label)
  );
}

/** A generic car that turns by itself until it is dragged. The dots are parts of this vehicle. */
function CarModelViewer({ parts }) {
  const { palette, styles, t } = useTheme();
  const [width, setWidth] = useState(0);
  const [angle, setAngle] = useState(0);
  const [isTurning, setIsTurning] = useState(true);
  const angleRef = useRef(0);
  const dragStart = useRef(0);
  angleRef.current = angle;

  useEffect(() => {
    if (!isTurning) return undefined;
    const timer = setInterval(() => setAngle((current) => current + turnStep), turnEveryMs);
    return () => clearInterval(timer);
  }, [isTurning]);

  const drag = useMemo(() => PanResponder.create({
    onMoveShouldSetPanResponder: isSidewaysDrag,
    onPanResponderTerminationRequest: () => false,
    onPanResponderGrant: () => {
      setIsTurning(false);
      dragStart.current = angleRef.current;
    },
    onPanResponderMove: (_event, gesture) => setAngle(dragStart.current + gesture.dx * 0.01)
  }), []);

  const model = width > 0 ? carModelShapes(angle, width, viewHeight) : null;
  const soldColor = palette.success;
  const remainingColor = palette.amber;

  return el(View, { style: { gap: 8 } },
    el(View, {
      accessibilityLabel: t("carTwin.model", "Vehicle model"),
      style: [styles.compatGraphFrame, { minHeight: viewHeight }],
      onLayout: (event) => setWidth(event.nativeEvent.layout.width),
      ...drag.panHandlers
    },
      model && el(Svg, { width, height: viewHeight },
        model.shapes.map((shape, index) => el(Polygon, {
          key: `shape-${index}`,
          points: shape.points,
          fill: shape.fill,
          fillOpacity: shape.opacity
        })),
        parts.slice(0, markerCount).map((part, index) => el(Circle, {
          key: String(part.partId),
          cx: model.markers[index].x,
          cy: model.markers[index].y,
          r: model.markers[index].radius,
          fill: part.isSold ? soldColor : remainingColor
        }))
      )
    ),
    el(Text, { style: styles.listRowSubtitle }, t("carTwin.modelHint", "Drag to rotate - generic body, markers show removed parts")),
    el(View, { style: { flexDirection: "row", gap: 16 } },
      el(LegendDot, { color: soldColor, label: t("carTwin.sold", "Sold") }),
      el(LegendDot, { color: remainingColor, label: t("carTwin.remaining", "Remaining") })
    )
  );
}

module.exports = { CarModelViewer };
