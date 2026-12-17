const React = require("react");
const { Pressable, Text, View } = require("react-native");
const { amount, count, currencyMark, highlightPieces, partDetail, stockStatus } = require("../../core/part-search-text");
const { useTheme } = require("../../theme/theme-context");
const { PartIcon } = require("./part-icon");
const { Slant } = require("./slant");
const { C, s } = require("./parts-style");

const el = React.createElement;

function Highlighted({ text, query, style, numberOfLines }) {
  return el(Text, { style, numberOfLines },
    highlightPieces(text, query).map((piece, index) => el(Text, { key: index, style: piece.hit ? s.hit : null }, piece.text))
  );
}

const PartRow = React.memo(function PartRow({ part, query, onOpen }) {
  const { t } = useTheme();
  const status = stockStatus(part);
  const isSold = status === "Sold";
  const stock = status === "Reserved"
    ? t("parts.reservedCount", "{count} reserved", { count: count(part.reservedQuantity) })
    : t("parts.stockCount", "{count} in stock", { count: count(Math.max(0, part.availableQuantity || 0)) });
  return el(Pressable, {
    accessibilityRole: "button",
    onPress: () => onOpen(part),
    style: ({ pressed }) => [s.row, (isSold || status === "Out of stock") && s.rowOut, pressed && s.rowPressed]
  },
    el(View, { style: s.grow },
      el(Highlighted, { text: part.shortName || part.name, query, style: s.rowName, numberOfLines: 2 }),
      Boolean(part.carName) && el(View, { style: s.car },
        el(PartIcon, { name: "car", size: 16, color: C.mute }),
        el(Highlighted, { text: part.carName, query, style: s.carText, numberOfLines: 1 })
      ),
      el(View, { style: s.numberLine },
        el(Highlighted, { text: part.oemNumber || part.internalCode, query, style: s.number, numberOfLines: 1 }),
        el(Text, { style: s.detail, numberOfLines: 1 }, partDetail(part))
      )
    ),
    el(View, { style: s.rowRight },
      isSold
        ? el(Slant, { tone: "steel", lean: 6, style: s.tag }, el(Text, { style: s.tagText }, t("parts.status.sold", "Sold")))
        : Number(part.salePrice || 0) > 0
          ? el(Text, { style: s.price }, el(Text, { style: s.priceMark }, currencyMark(part.currency)), amount(part.salePrice))
          : el(Slant, { tone: "gold", lean: 6, style: s.tag }, el(Text, { style: [s.tagText, s.gold] }, t("parts.noPrice", "No price"))),
      !isSold && el(Text, { style: s.stock }, stock)
    ),
    el(PartIcon, { name: "right", size: 18, color: C.faint })
  );
});

module.exports = { PartRow };
