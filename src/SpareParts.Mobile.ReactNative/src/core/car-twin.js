const { readField: read } = require("./formatters");

const eventTypes = [
  { value: "Note", label: "Note" },
  { value: "Inspection", label: "Inspection" },
  { value: "MileageUpdate", label: "Mileage update" },
  { value: "ConditionChange", label: "Condition change" },
  { value: "LocationMove", label: "Location move" }
];

const toneByEventType = {
  Purchased: "accent",
  Received: "accent",
  PartSold: "good",
  WholesaleSale: "good",
  Inspection: "warn",
  ConditionChange: "warn"
};

function carTitle(car) {
  const title = read(car, "car") || `Used car #${read(car, "id")}`;
  const year = read(car, "modelYear");
  return year ? `${title} / ${year}` : title;
}

function carMatches(car, query) {
  return [read(car, "car"), read(car, "modelYear"), read(car, "barcode"), read(car, "location")]
    .join(" ").toLowerCase().includes(query);
}

function partMatches(part, query) {
  return [part.name, part.internalCode, part.oemNumber].join(" ").toLowerCase().includes(query);
}

// The walk-around turns in the order the photos were taken.
function walkAroundPhotos(images) {
  return [...images]
    .sort((left, right) => new Date(read(left, "createdAt")) - new Date(read(right, "createdAt")))
    .filter((image) => read(image, "imageData"))
    .map((image) => `data:${read(image, "mimeType") || "image/jpeg"};base64,${read(image, "imageData")}`);
}

/**
 * Newest first. A car can have thousands of parts listed on one day, so those become one row;
 * every part stays visible in the parts list.
 */
function timelineRows(events) {
  const rows = [];
  [...events].reverse().forEach((event, index) => {
    const day = String(event.occurredAt).slice(0, 10);
    const last = rows[rows.length - 1];
    if (event.eventType === "PartListed" && last && last.eventType === "PartListed" && last.day === day) {
      last.count += 1;
      return;
    }

    rows.push({
      key: `${event.eventType}-${event.occurredAt}-${index}`,
      eventType: event.eventType,
      day,
      count: 1,
      title: event.title,
      description: event.description,
      occurredAt: event.occurredAt,
      amountBase: event.amountBase,
      isManual: event.isManual,
      tone: toneByEventType[event.eventType] || "neutral"
    });
  });
  return rows;
}

/** Turns the form into the server's request, or returns null when the mileage is not a whole number. */
function buildStateEvent(form) {
  const mileage = form.mileage.replace(/[\s,]/g, "");
  if (mileage && !/^\d{1,9}$/.test(mileage)) return null;
  return {
    eventType: form.eventType,
    mileage: mileage ? Number(mileage) : null,
    condition: form.condition.trim() || null,
    location: form.location.trim() || null,
    note: form.note.trim() || null
  };
}

module.exports = { buildStateEvent, carMatches, carTitle, eventTypes, partMatches, timelineRows, walkAroundPhotos };
