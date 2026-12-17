// The public proof card a customer opens. Same address and fields as the website's passportHref.
const { isLocalAddress, publicWebBaseUrl } = require("./app-config");
const { conditionLabel } = require("./part-search-text");

function slugify(value) {
  return String(value || "part").trim().toLowerCase().replace(/[^a-z0-9]+/g, "-").replace(/(^-|-$)/g, "") || "part";
}

function donorSource(part, car) {
  if (!part.usedCarId) return "Warehouse stock";
  const name = (car && car.car) || part.carName || `Used car #${part.usedCarId}`;
  return car && car.modelYear ? `${name} / ${car.modelYear}` : name;
}

function shelfLocation(car) {
  return (car && car.location) || "Shelf stock";
}

function passportUrl(part, car) {
  const fields = [
    ["name", part.name],
    ["oem", part.oemNumber],
    ["code", part.internalCode],
    ["condition", `${conditionLabel(part)} / Bench checked`],
    ["donor", donorSource(part, car)],
    ["shelf", shelfLocation(car)]
  ];
  const query = fields.filter(([, value]) => value).map(([key, value]) => `${key}=${encodeURIComponent(value)}`).join("&");
  return `${publicWebBaseUrl}/passport/${slugify(part.name)}?${query}`;
}

// A link to this computer does not open on a customer's phone.
const isPassportPublic = !isLocalAddress(publicWebBaseUrl);

module.exports = { donorSource, isPassportPublic, passportUrl, shelfLocation };
