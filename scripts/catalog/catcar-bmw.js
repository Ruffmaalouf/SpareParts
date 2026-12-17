'use strict';
// Pulls the manufacturer parts list for BMW used cars from catcar.info, by VIN.
//
// Usage:
//   node scripts/catalog/catcar-bmw.js --out <folder> --cars "1=WBAWC7C51AE271264,2=WBAEA53569CV92133"
//   Optional: --groups "21,35" limits the run to those main groups (for a quick check).
//
// Output: <folder>/UC-<id>-<VIN>.csv per car, plus <folder>/_cache with every fetched page so an
// interrupted run resumes without asking the site for the same page twice.

const fs = require('fs');
const path = require('path');
const { createClient, stateValue, cleanText, catalogLinks, csvLine, parseCarsArg } = require('./catcar-common');

const BASE = 'https://www.catcar.info/bmw/?lang=en';
const HEADER = ['UsedCarId', 'Vin', 'Brand', 'Model', 'GroupCode', 'GroupName', 'DiagramCode', 'DiagramName',
  'Position', 'PartName', 'Comment', 'ProductionDate', 'Quantity', 'PartNumber', 'DiagramImageUrl'];

function arg(name) {
  const index = process.argv.indexOf(`--${name}`);
  return index >= 0 ? process.argv[index + 1] : null;
}

function splitCodeAndName(text) {
  const match = text.match(/^(\S+)\s+(.*)$/);
  return match ? { code: match[1], name: match[2] } : { code: text, name: '' };
}

function parsePartRows(html) {
  const rows = [];
  for (const match of html.matchAll(/<tr name="[^"]*">([\s\S]*?)<\/tr>/g)) {
    const cells = [...match[1].matchAll(/<td[^>]*>([\s\S]*?)<\/td>/g)].map((cell) => cleanText(cell[1]));
    if (cells.length < 6) continue;
    const partNumber = cells[5].replace(/\s+/g, '');
    if (!partNumber) continue; // note rows carry no part number
    rows.push({ position: cells[0], name: cells[1], comment: cells[2], productionDate: cells[3], quantity: cells[4], partNumber });
  }
  return rows;
}

function diagramImage(html) {
  const match = html.match(/<div class="img_wrapper">\s*<img src="([^"]+)"/);
  return match ? match[1] : '';
}

async function pullCar(client, car, outDir, onlyGroups) {
  const vinHtml = await client.get(`${BASE}&vin=${car.vin}`);
  const models = catalogLinks(vinHtml).filter((link) => stateValue(link.state, 'st') === '50');
  if (models.length === 0) {
    console.log(`UC-${car.id} ${car.vin}: VIN not found in the BMW catalog.`);
    return null;
  }
  if (models.length > 1) console.log(`UC-${car.id}: ${models.length} catalog matches; using the first.`);
  const model = models[0];
  const modelName = stateValue(model.state, 'model') || '';

  const groupsHtml = await client.get(model.url);
  let groups = catalogLinks(groupsHtml).filter((link) =>
    stateValue(link.state, 'grp') !== null && stateValue(link.state, 'subgrp') === null);
  if (onlyGroups) groups = groups.filter((link) => onlyGroups.includes(stateValue(link.state, 'grp')));

  const lines = [csvLine(HEADER)];
  let diagrams = 0;
  for (const group of groups) {
    const groupCode = stateValue(group.state, 'grp');
    const groupName = splitCodeAndName(group.text).name;
    const groupHtml = await client.get(group.url);
    const subgroups = catalogLinks(groupHtml).filter((link) =>
      stateValue(link.state, 'grp') === groupCode && stateValue(link.state, 'subgrp') !== null);

    for (const subgroup of subgroups) {
      const diagram = splitCodeAndName(subgroup.text);
      const partsHtml = await client.get(subgroup.url);
      const image = diagramImage(partsHtml);
      for (const row of parsePartRows(partsHtml)) {
        lines.push(csvLine([car.id, car.vin, 'BMW', modelName, groupCode, groupName,
          stateValue(subgroup.state, 'subgrp') || diagram.code, diagram.name,
          row.position, row.name, row.comment, row.productionDate, row.quantity, row.partNumber, image]));
      }
      diagrams++;
    }
    console.log(`UC-${car.id} ${modelName}: group ${groupCode} ${groupName} done (${subgroups.length} diagrams, ${lines.length - 1} parts so far)`);
  }

  const file = path.join(outDir, `UC-${car.id}-${car.vin}.csv`);
  fs.writeFileSync(file, lines.join('\r\n') + '\r\n', 'utf8');
  console.log(`UC-${car.id} ${car.vin}: FINISHED, ${lines.length - 1} part rows from ${diagrams} diagrams -> ${file}`);
  return { file, parts: lines.length - 1, diagrams };
}

async function main() {
  const outDir = arg('out');
  const carsText = arg('cars');
  if (!outDir || !carsText) {
    console.error('Usage: node catcar-bmw.js --out <folder> --cars "<carId>=<VIN>,..." [--groups "11,34"]');
    process.exit(2);
  }
  const onlyGroups = arg('groups') ? arg('groups').split(',').map((code) => code.trim()) : null;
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
