'use strict';
// Pulls the manufacturer parts list for Honda used cars from catcar.info, by model, year and grade.
// The site's VIN search does not recognise these cars, so each car names its catalog variant.
//
// Usage:
//   node scripts/catalog/catcar-honda.js --out <folder> --cars "6=2HGFA16568H119938:2008:CIVIC:4:KC:5AT:LX"
//   Each car is <carId>=<VIN>:<year>:<model>:<doors>:<area>:<transmission>:<grade>, spelled as the
//   site lists them (area KC = Canada, KA = USA).
//   Optional: --groups "1,4" limits the run to those main groups (for a quick check).
//
// Catalog layout: year -> model and doors -> area / transmission / grade -> main groups (1..6)
// -> blocks (one diagram each) -> parts.
// A grade can cover several factory variants; where a part depends on an option, the catalog's
// option codes are kept in the Comment column.

const fs = require('fs');
const {
  createClient, stateValue, cleanText, catalogLinks, linkRows, parseCarSpecsArg, readArg, tableRows, diagramImage,
  writePartsFile,
} = require('./catcar-common');

const ROOT = 'https://www.catcar.info/honda/?lang=en';

/** The option checkboxes on each page are links too; they carry an OPT_ key and are not navigation. */
const isNavigation = (state) => !/(?:^|\|\|)OPT_/.test(state);

function parsePartRows(html) {
  const rows = [];
  // A grade covers several factory variants, so the catalog can repeat a line word for word.
  const seen = new Set();
  for (const cells of tableRows(html)) {
    // Code | Part number | Description | Additional Info | Option Codes | basket
    if (cells.length < 6) continue;
    const partNumber = cleanText(cells[1]).replace(/\s+/g, '');
    if (!partNumber) continue;
    const info = cleanText(cells[3]);
    const options = cleanText(cells[4]);
    const row = {
      position: cleanText(cells[0]),
      name: cleanText(cells[2]),
      comment: [info, options ? `Options: ${options}` : ''].filter(Boolean).join('; '),
      partNumber,
    };
    const key = `${row.position}|${row.partNumber}|${row.name}|${row.comment}`;
    if (seen.has(key)) continue;
    seen.add(key);
    rows.push(row);
  }
  return rows;
}

async function pullCar(client, car, outDir, onlyGroups) {
  const label = `UC-${car.id} ${car.vin}`;
  const rootHtml = await client.get(ROOT);
  const year = catalogLinks(rootHtml).find((link) =>
    stateValue(link.state, 'st') === '20' && stateValue(link.state, 'year') === car.year
    && stateValue(link.state, 'modname') === null);
  if (!year) { console.log(`${label}: year ${car.year} not found in the Honda catalog.`); return; }

  const yearHtml = await client.get(year.url);
  const model = catalogLinks(yearHtml).find((link) =>
    stateValue(link.state, 'st') === '30' && stateValue(link.state, 'year') === car.year
    && stateValue(link.state, 'modname') === car.model && stateValue(link.state, 'doors') === car.doors);
  if (!model) { console.log(`${label}: ${car.year} ${car.model} ${car.doors}-door not found in the Honda catalog.`); return; }

  const modelHtml = await client.get(model.url);
  const variants = catalogLinks(modelHtml).filter((link) =>
    stateValue(link.state, 'st') === '40' && isNavigation(link.state));
  const variant = variants.find((link) => stateValue(link.state, 'carea') === car.area
    && stateValue(link.state, 'trans') === car.transmission && stateValue(link.state, 'grade') === car.grade);
  if (!variant) {
    const inArea = variants.filter((link) => stateValue(link.state, 'carea') === car.area)
      .map((link) => `${stateValue(link.state, 'trans')} ${stateValue(link.state, 'grade')}`);
    console.log(`${label}: ${car.area} ${car.transmission} ${car.grade} not listed. Area ${car.area} has: ${inArea.join(', ') || 'nothing'}.`);
    return;
  }
  const modelName = `${car.model} ${car.doors}D ${car.year} ${car.area} ${car.transmission} ${car.grade}`;

  const groupsHtml = await client.get(variant.url);
  let groups = catalogLinks(groupsHtml).filter((link) =>
    stateValue(link.state, 'st') === '50' && stateValue(link.state, 'grp') !== null && isNavigation(link.state));
  if (onlyGroups) groups = groups.filter((link) => onlyGroups.includes(stateValue(link.state, 'grp')));

  const out = [];
  let skippedPages = 0;
  for (const group of groups) {
    const groupCode = stateValue(group.state, 'grp');
    const groupHtml = await client.tryGet(group.url);
    if (groupHtml === null) { skippedPages++; continue; }
    // Block list rows: Code (link) | Name
    const blocks = linkRows(groupHtml).filter((row) =>
      stateValue(row.state, 'st') === '60' && stateValue(row.state, 'bcode') !== null && isNavigation(row.state));

    for (const block of blocks) {
      const partsHtml = await client.tryGet(block.url);
      if (partsHtml === null) { skippedPages++; continue; }
      const image = diagramImage(partsHtml);
      for (const row of parsePartRows(partsHtml)) {
        out.push([car.id, car.vin, 'Honda', modelName, groupCode, group.text, block.cells[0], block.cells[1],
          row.position, row.name, row.comment, '', '', row.partNumber, image]);
      }
    }
    console.log(`UC-${car.id} ${modelName}: group ${groupCode} ${group.text} done (${blocks.length} diagrams, ${out.length} parts so far)`);
  }

  const file = writePartsFile(outDir, car, out);
  console.log(`${label}: FINISHED, ${out.length} part rows, ${skippedPages} pages skipped -> ${file}`);
}

async function main() {
  const outDir = readArg('out');
  const carsText = readArg('cars');
  if (!outDir || !carsText) {
    console.error('Usage: node catcar-honda.js --out <folder> --cars "<carId>=<VIN>:<year>:<model>:<doors>:<area>:<transmission>:<grade>,..." [--groups "1,4"]');
    process.exit(2);
  }
  const onlyGroups = readArg('groups') ? readArg('groups').split(',').map((code) => code.trim()) : null;
  fs.mkdirSync(outDir, { recursive: true });
  const client = createClient(outDir);
  for (const car of parseCarSpecsArg(carsText, ['year', 'model', 'doors', 'area', 'transmission', 'grade'])) {
    await pullCar(client, car, outDir, onlyGroups);
  }
}

main().catch((error) => {
  console.error(error.message);
  process.exit(1);
});
