// Small display helpers shared by the part search panel, the compact picker and the sale cart.

export function toNumber(value) {
  // Some keyboards only offer a comma: "12,50" is 12.50, while "1,250" is still 1250.
  const text = String(value ?? "").trim();
  const parsed = Number.parseFloat(/^\d+,\d{1,2}$/.test(text) ? text.replace(",", ".") : text.replace(/,/g, ""));
  return Number.isFinite(parsed) ? parsed : 0;
}

export function count(value) {
  return Number(value || 0).toLocaleString("en-US");
}

export function amount(value) {
  const number = Number(value || 0);
  return number.toLocaleString("en-US", {
    minimumFractionDigits: Number.isInteger(number) ? 0 : 2,
    maximumFractionDigits: 2
  });
}

export function currencyMark(currency) {
  const code = String(currency || "USD").toUpperCase();
  return code === "USD" ? "$" : code;
}

export function shortBrand(brand) {
  return String(brand || "").split("-")[0] || "Other";
}

// With several cars in the list the spec says more than the diagram; inside one car both help.
export function partDetail(part, showCar) {
  if (showCar) return part.detail || part.place || part.categoryName || "";
  return [part.place || part.categoryName, part.detail].filter(Boolean).join(" · ");
}

export function partLabel(part) {
  return [part.internalCode, part.name].filter(Boolean).join(" - ") || `Part #${part.id}`;
}

// Splits text around the typed words so they can be highlighted.
export function highlightPieces(text, query) {
  const words = String(query || "").trim().split(/\s+/).filter((word) => word.length > 1);
  if (!words.length) return [{ text, hit: false }];
  const pattern = new RegExp(`(${words.map((word) => word.replace(/[.*+?^${}()|[\]\\]/g, "\\$&")).join("|")})`, "ig");
  return String(text || "").split(pattern).filter(Boolean).map((piece) => ({
    text: piece,
    hit: words.some((word) => word.toLowerCase() === piece.toLowerCase())
  }));
}
