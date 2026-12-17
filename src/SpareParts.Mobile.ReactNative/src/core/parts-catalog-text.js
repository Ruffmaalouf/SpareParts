// Display helpers for the manufacturer parts catalog (GET /api/usedcars/catalog and its
// child routes). Same rules as the web Parts Catalog view and the desktop PartsCatalogText:
// tidy ALL-CAPS catalog names, readable production dates, "replaced by" numbers, brand marks.

const SHORT_NOTE_LENGTH = 28;

// Abbreviations that stay upper-case when an ALL-CAPS catalog name is tidied.
const KEEP_UPPER = new Set([
  "ABS", "A/C", "AC", "ECU", "LED", "USB", "GPS", "DSC", "DXC", "CD", "DVD", "TV", "LH", "RH", "OBD", "SRS",
  "EGR", "ESP", "ASR", "CVT", "AWD", "4WD", "2WD", "RDC", "PDC", "TPMS", "HVAC", "EPS", "MAF", "PCV", "VIN", "DX", "EX", "LX"
]);

function count(value) {
  return Number(value || 0).toLocaleString("en-US");
}

// Sentence-cases an ALL-CAPS catalog name; mixed-case text and short codes are returned unchanged.
function tidyName(value) {
  const text = String(value || "").trim();
  if (!text || text !== text.toUpperCase() || !/[A-Z]{4,}/.test(text)) {
    return text;
  }

  let first = true;
  return text.replace(/[A-Z0-9/]+/g, (token) => {
    if (KEEP_UPPER.has(token) || /\d/.test(token)) {
      first = false;
      return token;
    }

    const lower = token.toLowerCase();
    const result = first ? lower.charAt(0).toUpperCase() + lower.slice(1) : lower;
    first = false;
    return result;
  });
}

// Catalog production dates arrive as "from-to" with either side optional ("09/2009-", "-03/2010").
function builtText(value) {
  const text = String(value || "").trim();
  if (!text || text === "-") {
    return "";
  }

  const match = /^([^-]*)-([^-]*)$/.exec(text);
  if (!match) {
    return text;
  }

  const from = match[1].trim();
  const to = match[2].trim();
  if (from && to) return `${from} – ${to}`;
  if (from) return `from ${from}`;
  if (to) return `until ${to}`;
  return "";
}

function replacedBy(comment) {
  const match = /Replaced by\s+([A-Z]?\s?\d[\d ]{4,}\d)/i.exec(String(comment || ""));
  return match ? match[1].replace(/ /g, "") : "";
}

function shortNote(comment) {
  const text = String(comment || "").trim();
  return text && text.length <= SHORT_NOTE_LENGTH && !/replaced by/i.test(text) ? text : "";
}

// Two-letter brand monogram: "Mercedes-Benz" -> MB, "BMW" -> BM.
function brandMark(brand) {
  const parts = String(brand || "").split(/[\s-]+/).filter(Boolean);
  if (!parts.length) return "··";
  const mark = parts.length > 1 ? parts[0].charAt(0) + parts[1].charAt(0) : parts[0].slice(0, 2);
  return mark.toUpperCase();
}

function shortBrand(brand) {
  const text = String(brand || "");
  const dash = text.indexOf("-");
  return dash > 0 ? text.slice(0, dash) : text;
}

function carName(car, useShortBrand) {
  const brand = useShortBrand ? shortBrand(car?.brand) : String(car?.brand || "");
  const name = `${brand} ${car?.model || ""}`.trim();
  return name || `Car ${car?.usedCarId ?? ""}`.trim();
}

// Groups catalog search lines (one per car/diagram occurrence) into one row per part number.
function groupSearchLines(lines) {
  const byNumber = new Map();
  for (const line of lines || []) {
    const key = String(line.partNumber || "");
    if (!byNumber.has(key)) {
      byNumber.set(key, []);
    }
    byNumber.get(key).push(line);
  }

  const rows = Array.from(byNumber, ([partNumber, group]) => {
    const first = group[0];
    const cars = [];
    const seenCars = new Set();
    const places = new Set();
    for (const line of group) {
      places.add(`${line.groupCode}|${line.diagramCode}`);
      if (!seenCars.has(line.usedCarId)) {
        seenCars.add(line.usedCarId);
        cars.push(line);
      }
    }

    const where = `${tidyName(first.groupName)} › ${tidyName(first.diagramName)}`;
    return {
      partNumber,
      name: tidyName(first.partName) || "—",
      note: shortNote(first.comment),
      replacedBy: group.map((line) => replacedBy(line.comment)).find(Boolean) || "",
      where: places.size > 1 ? `${where} · +${places.size - 1} more` : where,
      cars,
      diagramImageUrl: first.diagramImageUrl || "",
      diagramTag: `DIAGRAM ${first.groupCode || ""} · ${first.diagramCode || ""}`,
      newerNumberFor: ""
    };
  });

  for (const row of rows) {
    row.newerNumberFor = rows.filter((other) => other.replacedBy === row.partNumber).map((other) => other.partNumber).join(", ");
  }

  return rows;
}

module.exports = { brandMark, builtText, carName, count, groupSearchLines, replacedBy, shortBrand, shortNote, tidyName };
