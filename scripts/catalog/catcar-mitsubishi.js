'use strict';
// Pulls the manufacturer parts list for Mitsubishi used cars from catcar.info, by VIN.
//
// Usage:
//   node scripts/catalog/catcar-mitsubishi.js --out <folder> --cars "13=JA32U2FU8FU601465"
//   Optional: --groups "35,37" limits the run to those main groups (for a quick check).
//
// Catalog layout: vehicle -> main groups -> sections (one diagram each) -> part names. The part
// numbers for each part name are a separate request (the page's own "getArticles" lookup), so this
// catalog needs one request per part name and is the slowest of the makes.
//
// The catalog lists every variant of a part with the vehicle classification codes it applies to.
// Those codes are written to the Comment column; the car's own classification is in the Model column.

const fs = require('fs');
const {
  createClient, stateValue, cleanText, catalogLinks, parseCarsArg, readArg, tableRows, diagramImage, writePartsFile,
} = require('./catcar-common');

const SITE = 'https://www.catcar.info';
const BASE = `${SITE}/mitsubishi/?lang=en`;

/** Part-name rows of a section page, each with the state its part-number lookup needs. */
function partNameRows(html) {
  const pattern = /<tr name="([^"]*)"[^>]*onclick="getArticles\(this, '([^']+)', (\d+), '([^']+)'\);">([\s\S]*?)<\/tr>/g;
  return [...html.matchAll(pattern)].map((match) => {
    const cells = [...match[5].matchAll(/<td[^>]*>([\s\S]*?)<\/td>/g)].map((cell) => cleanText(cell[1]));
    return {
      code: match[1],
      name: cells[1] || '',
      // Same address the page itself requests when a part name is clicked.
      articlesUrl: `${SITE}${match[4]}/?l=${match[2]}&st=81`,
    };
  });
}

function parseArticles(html) {
  const rows = [];
  for (const cells of tableRows(html)) {
    // part number | note | production dates | classifications | three further note cells | basket
    if (cells.length < 4) continue;
    const partNumber = cleanText(cells[0]).replace(/\s+/g, '');
    if (!partNumber) continue;
    const comment = [];
    const classification = cleanText(cells[3]);
    if (classification) comment.push(`Classification: ${classification}`);
    for (const index of [1, 4, 5, 6]) {
      const note = cells[index] !== undefined && !/btn--basket/.test(cells[index]) ? cleanText(cells[index]) : '';
      if (note) comment.push(note);
    }
    rows.push({ partNumber, productionDate: cleanText(cells[2]), comment: comment.join('; ') });
  }
  return rows;
}

async function pullCar(client, car, outDir, onlyGroups) {
  const vinHtml = await client.get(`${BASE}&vin=${car.vin}`);
  const models = catalogLinks(vinHtml).filter((link) => stateValue(link.state, 'st') === '50');
  if (models.length === 0) {
    console.log(`UC-${car.id} ${car.vin}: VIN not found in the Mitsubishi catalog.`);
    return;
  }
  if (models.length > 1) console.log(`UC-${car.id}: ${models.length} catalog matches; using the first.`);
  const vehicleRow = tableRows(vinHtml)[0];
  const modelName = [vehicleRow ? cleanText(vehicleRow[1]) : '', stateValue(models[0].state, 'Model'),
    stateValue(models[0].state, 'cc')].filter(Boolean).join(' ');

  const groupsHtml = await client.get(models[0].url);
  let groups = catalogLinks(groupsHtml).filter((link) =>
    stateValue(link.state, 'st') === '60' && stateValue(link.state, 'MainGroup') !== null);
  if (onlyGroups) groups = groups.filter((link) => onlyGroups.includes(stateValue(link.state, 'MainGroup')));

  const out = [];
  for (const group of groups) {
    const groupCode = stateValue(group.state, 'MainGroup');
    const groupHtml = await client.get(group.url);
    const sections = catalogLinks(groupHtml).filter((link) =>
      stateValue(link.state, 'st') === '70' && stateValue(link.state, 'MainGroup') === groupCode);
    let diagrams = 0;

    for (const section of sections) {
      const sectionCode = stateValue(section.state, 'SubGroup');
      const firstHtml = await client.get(section.url);
      // Further diagram pages of the same section, if the page lists any.
      const morePages = catalogLinks(firstHtml).filter((link) =>
        stateValue(link.state, 'st') === '70' && stateValue(link.state, 'MainGroup') === groupCode
        && stateValue(link.state, 'SubGroup') === sectionCode
        && stateValue(link.state, 'page70') !== stateValue(section.state, 'page70'));
      const pages = [firstHtml];
      for (const page of morePages) pages.push(await client.get(page.url));

      for (let pageIndex = 0; pageIndex < pages.length; pageIndex++) {
        const image = diagramImage(pages[pageIndex]);
        const diagramCode = `${groupCode}-${sectionCode}${pageIndex > 0 ? `-${pageIndex + 1}` : ''}`;
        for (const partName of partNameRows(pages[pageIndex])) {
          const articles = parseArticles(await client.get(partName.articlesUrl));
          for (const article of articles) {
            out.push([car.id, car.vin, 'Mitsubishi', modelName, groupCode, group.text, diagramCode, section.text,
              partName.code, partName.name, article.comment, article.productionDate, '', article.partNumber, image]);
          }
        }
        diagrams++;
      }
    }
    console.log(`UC-${car.id} ${modelName}: group ${groupCode} ${group.text} done (${diagrams} diagrams, ${out.length} parts so far)`);
  }

  const file = writePartsFile(outDir, car, out);
  console.log(`UC-${car.id} ${car.vin}: FINISHED, ${out.length} part rows -> ${file}`);
}

async function main() {
  const outDir = readArg('out');
  const carsText = readArg('cars');
  if (!outDir || !carsText) {
    console.error('Usage: node catcar-mitsubishi.js --out <folder> --cars "<carId>=<VIN>,..." [--groups "35,37"]');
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
