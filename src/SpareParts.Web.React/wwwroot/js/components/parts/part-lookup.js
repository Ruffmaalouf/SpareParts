// One page of matching parts from the server. No screen reads the whole parts list: with a full
// catalog it is tens of thousands of rows.
const MAX_PAGE_SIZE = 250;

export function partSearchPath(filters, page = 1, pageSize = 50) {
  const params = new URLSearchParams();
  Object.entries(filters).forEach(([key, value]) => {
    if (Array.isArray(value)) value.forEach((entry) => params.append(key, String(entry)));
    else if (value !== undefined && value !== null && value !== "" && value !== false) params.set(key, String(value));
  });
  params.set("page", String(page));
  params.set("pageSize", String(pageSize));
  return `/api/parts/search?${params}`;
}

export function findParts(api, filters = {}, pageSize = 50) {
  return api.get(partSearchPath(filters, 1, pageSize));
}

export async function partsById(api, ids) {
  const wanted = [...new Set(ids.map(Number).filter((id) => id > 0))].slice(0, MAX_PAGE_SIZE);
  if (wanted.length === 0) return [];
  return (await findParts(api, { ids: wanted }, MAX_PAGE_SIZE)).items;
}

// The part a screen opens with: one with a donor car and a part number when there is one.
export async function firstPart(api) {
  const donorParts = (await findParts(api, { status: "donor" })).items;
  const best = donorParts.find((part) => part.oemNumber) || donorParts[0];
  return best || (await findParts(api, {}, 1)).items[0] || null;
}
