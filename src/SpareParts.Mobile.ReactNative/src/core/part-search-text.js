// Text and number helpers for the phone Parts screen. No React here so they can be tested alone.

const CONDITIONS = [
  { value: 1, label: "New" },
  { value: 2, label: "Used" },
  { value: 3, label: "Rebuilt" }
];

const EMPTY_FILTERS = { status: "", condition: "", minPrice: "", maxPrice: "" };

function toNumber(value) {
  // Some keyboards only offer a comma: "12,50" is 12.50, while "1,250" is still 1250.
  const text = String(value === undefined || value === null ? "" : value).trim();
  const parsed = Number.parseFloat(/^\d+,\d{1,2}$/.test(text) ? text.replace(",", ".") : text.replace(/,/g, ""));
  return Number.isFinite(parsed) ? parsed : 0;
}

function count(value) {
  return String(Math.round(Number(value || 0))).replace(/\B(?=(\d{3})+(?!\d))/g, ",");
}

function amount(value) {
  const number = Number(value || 0);
  const [whole, cents] = Math.abs(number).toFixed(Number.isInteger(number) ? 0 : 2).split(".");
  return `${number < 0 ? "-" : ""}${count(whole)}${cents ? `.${cents}` : ""}`;
}

function currencyMark(currency) {
  const code = String(currency || "USD").toUpperCase();
  return code === "USD" ? "$" : code;
}

function priceText(value, currency) {
  const mark = currencyMark(currency);
  return mark === "$" ? `$${amount(value)}` : `${amount(value)} ${mark}`;
}

function conditionLabel(part) {
  const match = CONDITIONS.find((item) => item.value === Number(part && part.condition));
  return match ? match.label : String((part && part.condition) || "Unknown");
}

function stockStatus(part) {
  if (Number((part && part.availableQuantity) || 0) > 0) return "Available";
  if (Number((part && part.reservedQuantity) || 0) > 0) return "Reserved";
  return part && part.soldInvoiceNumber ? "Sold" : "Out of stock";
}

function stockText(part) {
  const available = Number((part && part.availableQuantity) || 0);
  const reserved = Number((part && part.reservedQuantity) || 0);
  if (available > 0 && reserved > 0) return `${available} in stock, ${reserved} reserved`;
  if (available > 0) return `${available} in stock`;
  if (reserved > 0) return `${reserved} reserved`;
  return "0 in stock";
}

function shortBrand(brand) {
  return String(brand || "").split("-")[0] || "Other";
}

function partDetail(part) {
  return (part && (part.detail || part.place || part.categoryName)) || "";
}

// Splits text around the typed words so they can be shown in red.
function highlightPieces(text, query) {
  const source = String(text || "");
  const words = String(query || "").trim().split(/\s+/).filter((word) => word.length > 1);
  if (words.length === 0) return source ? [{ text: source, hit: false }] : [];
  const pattern = new RegExp(`(${words.map((word) => word.replace(/[.*+?^${}()|[\]\\]/g, "\\$&")).join("|")})`, "ig");
  return source.split(pattern).filter(Boolean).map((piece) => ({
    text: piece,
    hit: words.some((word) => word.toLowerCase() === piece.toLowerCase())
  }));
}

function buildSearchPath(filters, page, pageSize) {
  const query = Object.keys(filters)
    .filter((key) => filters[key] !== undefined && filters[key] !== null && filters[key] !== "" && filters[key] !== false)
    .flatMap((key) => [].concat(filters[key]).map((value) => `${key}=${encodeURIComponent(String(value))}`));
  return `/api/parts/search?${[...query, `page=${page}`, `pageSize=${pageSize}`].join("&")}`;
}

function activeFilterCount(filters) {
  return [filters.status, filters.condition, filters.minPrice || filters.maxPrice].filter(Boolean).length;
}

// What the summary's "focus" parts need: the same wording the Parts screen always used.
function focusAction(part) {
  const available = Number(part.availableQuantity || 0);
  const reserved = Number(part.reservedQuantity || 0);
  if (part.demandCount > 0 && available <= 0 && reserved <= 0) return "Source now";
  if (part.demandCount > 0 && available > 0) return "Quote now";
  if (available <= Number(part.minStock || 0)) return "Reorder";
  return "Margin";
}

function buildPartMessage(part) {
  return [
    `Part: ${part.name}`,
    part.oemNumber ? `OEM: ${part.oemNumber}` : "",
    part.internalCode ? `Code: ${part.internalCode}` : "",
    `Condition: ${conditionLabel(part)}`,
    `Status: ${stockStatus(part)} (${stockText(part)})`,
    Number(part.salePrice || 0) > 0 ? `Price: ${priceText(part.salePrice, part.currency)}` : "",
    "Maalouf German Parts"
  ].filter(Boolean).join("\n");
}

module.exports = {
  CONDITIONS,
  EMPTY_FILTERS,
  activeFilterCount,
  amount,
  buildPartMessage,
  buildSearchPath,
  conditionLabel,
  count,
  currencyMark,
  focusAction,
  highlightPieces,
  partDetail,
  priceText,
  shortBrand,
  stockStatus,
  stockText,
  toNumber
};
