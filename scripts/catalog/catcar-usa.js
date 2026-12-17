'use strict';
// Pulls part lists from catcar.info's US-market catalog ("usa_oem"), by year, make, model and trim.
// Used for makes with no VIN catalog on the site (GMC) and for cars the make's own catalog does not
// carry (the Canadian 2004 Honda Civic).
//
// Usage:
//   node scripts/catalog/catcar-usa.js --out <folder> --cars "12=2CTFLJEY5A6340330:2010:GMC:Terrain:SLT"
//   Each car is <carId>=<VIN>:<year>:<make>:<model>:<trim>[:<service code>[:<engine>]], spelled as
//   the site lists them. The service code is only needed when a trim is listed twice (for example
//   the 2004 Civic VP as coupe 121 and sedan 8120); leave it empty to give only the engine. The
//   engine is the car's displacement as the catalog writes it (for example 3.0L); when given, rows
//   the catalog marks for a different engine size are left out.
//   Optional: --groups "4204,4209" limits the run to those group ids (for a quick check).
//             --all-years keeps the rows the catalog marks for other model years.
//
// Catalog layout: year -> make -> model -> trim -> groups; each group page holds its diagrams and
// one parts table per diagram. A group covers a range of model years, so rows the catalog marks for
// other years are left out unless --all-years is given, and so are rows for another engine size when
// the car's engine is given. Rows that differ by equipment are all kept, with the catalog's
// condition in the Comment column. Labour notes are not parts, so they are not written.

const fs = require('fs');
const {
  createClient, stateValue, cleanText, catalogLinks, parseCarSpecsArg, readArg, writePartsFile,
} = require('./catcar-common');

const ROOT = 'https://www.catcar.info/usa_oem/?lang=en';

const fullYear = (twoDigits) => (Number(twoDigits) >= 80 ? 1900 : 2000) + Number(twoDigits);

/** "10", "11-15", "2013", "2014-15" -> [from, to]; anything else -> null. */
function yearRange(token) {
  let match = token.match(/^(\d{2})(?:-(\d{2}))?$/);
  if (match) return [fullYear(match[1]), fullYear(match[2] || match[1])];
  match = token.match(/^((?:19|20)\d{2})(?:-(\d{4}|\d{2}))?$/);
  if (!match) return null;
  const from = Number(match[1]);
  if (!match[2]) return [from, from];
  return [from, match[2].length === 4 ? Number(match[2]) : Math.floor(from / 100) * 100 + Number(match[2])];
}

/**
 * Parts of one group page. Every row is named "<table>_<diagram id>_<position>":
 *  - no diagram id: a heading for that whole table ("3.0L ENG", "2010-12", "ALTERNATOR");
 *  - no position: a labour note, which is not a part, or the name of a part whose numbered lines
 *    follow indented beneath it;
 *  - otherwise a part line. A part with several versions is a heading row (numbered, or unnumbered
 *    when it shares the callout above) followed by indented condition rows carrying the part numbers.
 */
function parsePartRows(html, groupYears) {
  const images = new Map();
  for (const match of html.matchAll(/<img[^>]*src="([^"]*ci\.catcar\.info[^"]*\/(\w+)\.png)"/g)) {
    images.set(match[2], match[1]);
  }
  const inGroupYears = (range) => range !== null && range[0] >= groupYears[0] && range[1] <= groupYears[1];
  const enginesIn = (text) => [...text.matchAll(/(\d\.\d)L\b/g)].map((found) => `${found[1]}L`);

  const rows = [];
  let table = '';
  let sections = [];
  let headName = '';
  let looseLine = ''; // the last unindented line without a position
  let conditions = [];
  for (const match of html.matchAll(/<tr name="([^"]*)"[^>]*>([\s\S]*?)<\/tr>/g)) {
    const [tableIndex, diagramId = '', position = ''] = match[1].split('_');
    const cells = [...match[2].matchAll(/<td[^>]*>([\s\S]*?)<\/td>/g)].map((cell) => cell[1]);
    if (cells.length < 4) continue;
    const number = cleanText(cells[0]);
    const partNumber = cleanText(cells[1]).replace(/\s+/g, '');
    const level = Math.round((cells[2].match(/&nbsp;/g) || []).length / 3);
    const text = cleanText(cells[2]);

    if (tableIndex !== table) {
      table = tableIndex;
      sections = [];
    }
    if (!diagramId) {
      if (text && !/^USE PROCEDURE EXPLANATION/.test(text)) sections.push(text);
      continue;
    }
    if (!position) {
      if (text && level === 0) looseLine = text;
      continue;
    }

    if (text && level === 0) {
      headName = text;
      looseLine = '';
      conditions = [];
    } else if (text) {
      // A numbered line that is itself indented belongs to the unnumbered name line above it.
      if (number && looseLine && looseLine !== headName) {
        headName = looseLine;
        conditions = [];
      }
      conditions = [...conditions.slice(0, level - 1), text];
    } // a row with no text repeats the part and conditions of the row above
    // "N.A." and cross-references ("-SEE COOLING SECTION") carry no real part number.
    if (!/\d/.test(partNumber)) continue;

    // Table headings, conditions and the last column (model years such as "10" or "11-15", and the
    // side R / L) can each limit the row to some model years or engine sizes.
    const ranges = [];
    const engineSets = [];
    const notes = [];
    const read = (value, keepAsNote) => {
      const range = yearRange(value);
      if (inGroupYears(range)) { ranges.push(range); return; }
      const engines = enginesIn(value);
      if (engines.length > 0) engineSets.push(engines);
      if (keepAsNote) notes.push(value === 'R' ? 'Right' : value === 'L' ? 'Left' : value.replace(/,$/, ''));
    };
    sections.forEach((section) => read(section, false));
    conditions.forEach((condition) => read(condition, true));
    cleanText(cells[3]).split(' ').filter(Boolean).forEach((token) => read(token, true));

    rows.push({
      position,
      name: headName,
      comment: notes.join('; '),
      ranges,
      engineSets,
      productionDate: ranges.map((range) => (range[0] === range[1] ? `${range[0]}` : `${range[0]}-${range[1]}`)).join(', '),
      partNumber,
      diagramId,
      section: sections.join(', '),
      image: images.get(diagramId) || '',
    });
  }
  return rows;
}

async function pullCar(client, car, outDir, onlyGroups, allYears) {
  const label = `UC-${car.id} ${car.vin}`;
  const carYear = Number(car.year);
  const rootHtml = await client.get(ROOT);
  const year = catalogLinks(rootHtml).find((link) =>
    stateValue(link.state, 'year') === car.year && stateValue(link.state, 'make_name') === null);
  if (!year) { console.log(`${label}: year ${car.year} not found in the US catalog.`); return; }

  const yearHtml = await client.get(year.url);
  const make = catalogLinks(yearHtml).find((link) =>
    stateValue(link.state, 'st') === '20' && stateValue(link.state, 'year') === car.year
    && (stateValue(link.state, 'make_name') || '').toLowerCase() === car.make.toLowerCase());
  if (!make) { console.log(`${label}: make ${car.make} not listed for ${car.year}.`); return; }

  const makeHtml = await client.get(make.url);
  const model = catalogLinks(makeHtml).find((link) =>
    stateValue(link.state, 'st') === '30' && stateValue(link.state, 'mdl_name') === car.model);
  if (!model) { console.log(`${label}: model ${car.model} not listed for ${car.year} ${car.make}.`); return; }

  const modelHtml = await client.get(model.url);
  const allTrims = catalogLinks(modelHtml).filter((link) => stateValue(link.state, 'st') === '40');
  const trims = allTrims.filter((link) => stateValue(link.state, 'modif_name') === car.trim
    && (!car.serviceCode || stateValue(link.state, 'service_code') === car.serviceCode));
  if (trims.length !== 1) {
    const listed = allTrims.map((link) => `${stateValue(link.state, 'modif_name')} (${stateValue(link.state, 'service_code')})`);
    console.log(`${label}: expected one "${car.trim}" trim, found ${trims.length}. Listed: ${listed.join(', ')}. Skipped.`);
    return;
  }
  const brand = stateValue(make.state, 'make_name');
  const modelName = `${car.year} ${brand} ${car.model} ${car.trim}`;

  const groupsHtml = await client.get(trims[0].url);
  let groups = catalogLinks(groupsHtml).filter((link) =>
    stateValue(link.state, 'st') === '50' && stateValue(link.state, 'groupId') !== null);
  if (onlyGroups) groups = groups.filter((link) => onlyGroups.includes(stateValue(link.state, 'groupId')));

  const out = [];
  let skippedPages = 0;
  let otherYearRows = 0;
  let otherEngineRows = 0;
  for (const group of groups) {
    const groupCode = stateValue(group.state, 'groupId');
    const groupYears = [Number(stateValue(group.state, 'fromYear')) || carYear, Number(stateValue(group.state, 'toYear')) || carYear];
    const partsHtml = await client.tryGet(group.url);
    if (partsHtml === null) { skippedPages++; continue; }
    for (const row of parsePartRows(partsHtml, groupYears)) {
      if (!allYears && row.ranges.some((range) => carYear < range[0] || carYear > range[1])) {
        otherYearRows++;
        continue;
      }
      if (car.engine && row.engineSets.some((engines) => !engines.includes(car.engine))) {
        otherEngineRows++;
        continue;
      }
      const diagramName = row.section ? `${group.text} - ${row.section}` : group.text;
      out.push([car.id, car.vin, brand, modelName, groupCode, group.text, row.diagramId, diagramName,
        row.position, row.name, row.comment, row.productionDate, '', row.partNumber, row.image]);
    }
    console.log(`UC-${car.id} ${modelName}: group ${groupCode} ${group.text} done (${out.length} parts so far)`);
  }

  const file = writePartsFile(outDir, car, out);
  console.log(`${label}: FINISHED, ${out.length} part rows, ${otherYearRows} other-year and ${otherEngineRows} other-engine rows left out, ${skippedPages} pages skipped -> ${file}`);
}

async function main() {
  const outDir = readArg('out');
  const carsText = readArg('cars');
  if (!outDir || !carsText) {
    console.error('Usage: node catcar-usa.js --out <folder> --cars "<carId>=<VIN>:<year>:<make>:<model>:<trim>[:<service code>[:<engine>]],..." [--groups "4204"] [--all-years]');
    process.exit(2);
  }
  const onlyGroups = readArg('groups') ? readArg('groups').split(',').map((code) => code.trim()) : null;
  const allYears = process.argv.includes('--all-years');
  fs.mkdirSync(outDir, { recursive: true });
  const client = createClient(outDir);
  for (const car of parseCarSpecsArg(carsText, ['year', 'make', 'model', 'trim'], ['serviceCode', 'engine'])) {
    await pullCar(client, car, outDir, onlyGroups, allYears);
  }
}

main().catch((error) => {
  console.error(error.message);
  process.exit(1);
});
