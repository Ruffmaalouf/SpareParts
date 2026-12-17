const React = require("react");
const { Text, View } = require("react-native");
const { count } = require("../../core/part-search-text");
const { SecondaryButton } = require("../ui");
const { useTheme } = require("../../theme/theme-context");

const el = React.createElement;

// Says how many of the matching parts are listed and loads the next ones.
function MoreParts({ shown, total, onMore }) {
  const { styles, t } = useTheme();
  if (shown >= total) return null;

  return el(View, { style: { gap: 8, paddingVertical: 10 } },
    el(Text, { style: styles.listRowSubtitle }, t("parts.shown", "{shown} of {total} shown", { shown: count(shown), total: count(total) })),
    el(SecondaryButton, { title: t("parts.showMore", "Show more"), onPress: onMore })
  );
}

module.exports = { MoreParts };
