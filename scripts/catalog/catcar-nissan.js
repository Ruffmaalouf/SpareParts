'use strict';
// Pulls the manufacturer parts list for Nissan used cars from catcar.info, by VIN.
//
// Usage:
//   node scripts/catalog/catcar-nissan.js --out <folder> --cars "10=5N1AA08C78N610245"
//   Optional: --groups "H,I" limits the run to those main groups (for a quick check).
//
// Catalog layout: vehicle -> main groups (A..N) -> sections (one diagram page each) -> parts.

const fs = require('fs');
const {
  createClient, stateValue, cleanText, catalogLinks, parseCarsArg, readArg, tableRows, diagramImage, writePartsFile,
} = require('./catcar-common');

const BASE = 'https://www.catcar.info/nissan/?lang=en';

function parsePartRows(html) {
  const rows = [];
  for (const cells of tableRows(html)) {
    // № | Part number | Name | Production date | altPart | perVeh | ic | basket
    if (cells.length < 7) continue;
    const partNumber = cleanText(cells[1]).replace(/\s+/g, '');
    if (!partNumber) continue;
    const comment = [];
    const alternative = cleanText(cells[4]);
    const interchange = cleanText(cells[6]);
    if (alternative) comment.push(`Alternative: ${alternative}`);
    if (interchange) comment.push(`IC: ${interchange}`);
    rows.push({
      position: cleanText(cells[0]),
      name: cleanText(cells[2]),
      comment: comment.join('; '),
      productionDate: cleanText(cells[3]),
      quantity: cleanText(cells[5]).replace(/^0+(?=\d)/, ''),
      partNumber,
    });
  }
  return rows;
}

async function pullCar(client, car, outDir, onlyGroups) {
  const vinHtml = await client.get(`${BASE}&vin=${car.vin}`);
  const models = catalogLinks(vinHtml).filter((link) => stateValue(link.state, 'st') === '30');
  if (models.length === 0) {
    console.log(`UC-${car.id} ${car.vin}: VIN not found in the Nissan catalog.`);
    return;
  }
  if (models.length > 1) console.log(`UC-${car.id}: ${models.length} catalog matches; using the first.`);
  // The first table row of the VIN page carries the model name (for example ARMADA).
  const vehicleRow = tableRows(vinHtml)[0];
  const modelName = `${vehicleRow ? cleanText(vehicleRow[0]) : ''} ${models[0].text}`.trim();

  const groupsHtml = await client.get(models[0].url);
  let groups = catalogLinks(groupsHtml).filter((link) =>
    stateValue(link.state, 'st') === '40' && stateValue(link.state, 'sg_id') !== null);
  if (onlyGroups) groups = groups.filter((link) => onlyGroups.includes(stateValue(link.state, 'sg_id')));

  const out = [];
  let skippedPages = 0;
  for (const group of groups) {
    const groupCode = stateValue(group.state, 'sg_id');
    const groupHtml = await client.tryGet(group.url);
    if (groupHtml === null) { skippedPages++; continue; }
    const sections = catalogLinks(groupHtml).filter((link) =>
      stateValue(link.state, 'st') === '70' && stateValue(link.state, 'sg_id') === groupCode);

    for (const section of sections) {
      const partsHtml = await client.tryGet(section.url);
      if (partsHtml === null) {
        skippedPages++;
        console.log(`  UC-${car.id}: diagram "${section.text}" in group ${groupCode} could not be read.`);
        continue;
      }
      const image = diagramImage(partsHtml);
      const diagramCode = [stateValue(section.state, 'sec_id'), stateValue(section.state, 'suff'),
        stateValue(section.state, 'page')].filter(Boolean).join('-');
      for (const row of parsePartRows(partsHtml)) {
        out.push([car.id, car.vin, 'Nissan', modelName, groupCode, group.text, diagramCode, section.text,
          row.position, row.name, row.comment, row.productionDate, row.quantity, row.partNumber, image]);
      }
    }
    console.log(`UC-${car.id} ${modelName}: group ${groupCode} ${group.text} done (${sections.length} diagrams, ${out.length} parts so far)`);
  }

  const file = writePartsFile(outDir, car, out);
  console.log(`UC-${car.id} ${car.vin}: FINISHED, ${out.length} part rows, ${skippedPages} pages skipped -> ${file}`);
}

async function main() {
  const outDir = readArg('out');
  const carsText = readArg('cars');
  if (!outDir || !carsText) {
    console.error('Usage: node catcar-nissan.js --out <folder> --cars "<carId>=<VIN>,..." [--groups "H,I"]');
    process.exit(2);
  }
  const onlyGroups = readArg('groups') ? readArg('groups').split(',').map((code) => code.trim()) : null;
  fs.mkdirSync(outDir, { recursive: true });
  const client = createClient(outDir);
  for (const car of parseCarsArg(carsText)) {
    await pullCar(client, car, outDir, onlyGroups);
  }
}

main().catch((error) => {
  console.error(error.message);
  process.exit(1);
});
