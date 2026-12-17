const { buildSearchPath } = require("../../core/part-search-text");

// One page of matching parts from the server. No screen reads the whole parts list: with a full
// catalog it is tens of thousands of rows.
const MAX_PAGE_SIZE = 250;

function findParts(api, filters = {}, pageSize = 50) {
  return api.get(buildSearchPath(filters, 1, pageSize));
}

async function partsById(api, ids) {
  const wanted = [...new Set(ids.map(Number).filter((id) => id > 0))].slice(0, MAX_PAGE_SIZE);
  if (wanted.length === 0) return [];
  return (await findParts(api, { ids: wanted }, MAX_PAGE_SIZE)).items;
}

// The part a screen opens with: one with a donor car and a part number when there is one.
async function firstPart(api) {
  const donorParts = (await findParts(api, { status: "donor" })).items;
  const best = donorParts.find((part) => part.oemNumber) || donorParts[0];
  return best || (await findParts(api, {}, 1)).items[0] || null;
}

module.exports = { findParts, firstPart, partsById };
