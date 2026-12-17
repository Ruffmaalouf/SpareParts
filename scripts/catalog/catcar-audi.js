'use strict';
// Pulls the manufacturer parts list for Audi used cars from catcar.info, by catalog model and year.
// The site's VIN search does not recognise these cars, so each car names its catalog and model year.
//
// Usage:
//   node scripts/catalog/catcar-audi.js --out <folder> --cars "20=WAUGF78K29A215489:A4Q:2009"
//   Each car is <carId>=<VIN>:<catalog code>:<model year>[:<Epis>]. Catalog codes are the ones the
//   site lists per market (A4Q = A4 quattro, A4 = A4 front-wheel drive, AQ7 = Q7, ...). Epis is
//   only needed when the catalog has two entries for the same year (a chassis-number split).
//   Optional: --market USA (default)   --groups "1,6" limits the run to those main groups.
//
// Catalog layout: brand -> market -> model -> year -> main groups (0..9) -> illustrations -> parts.
// The list covers every engine and body version of that model year; the catalog's "Model data"
// restriction is kept in the Comment column so the right version can be picked.

const fs = require('fs');
const {
  createClient, stateValue, cleanText, catalogLinks, linkRows, parseCarSpecsArg, readArg, tableRows, diagramImage,
  writePartsFile,
} = require('./catcar-common');

const ROOT = 'https://www.catcar.info/audivw/?lang=en';

/** "data plate<br>THIS VEHICLE ..." -> the part name (first line) and the remaining lines. */
function splitLines(cellHtml) {
  const lines = cellHtml.split(/<br\s*\/?>/i).map(cleanText).filter(Boolean);
  return { first: lines[0] || '', rest: lines.slice(1).join(' ') };
}

function parsePartRows(html) {
  const rows = [];
  for (const cells of tableRows(html)) {
    // position | position suffix | part number | Description | Remark | ST (quantity) | Model data | basket
    if (cells.length < 7) continue;
    // A part number in brackets is one the catalog marks as no longer available.
    const partNumber = cleanText(cells[2]).replace(/[()\s]/g, '');
    // Rows that only point to another illustration carry a link text here, not a part number.
    if (!/^[A-Za-z0-9.-]+$/.test(partNumber)) continue;
    const description = splitLines(cells[3]);
    const remark = cleanText(cells[4]);
    const modelData = cleanText(cells[6]);
    const comment = [description.rest, remark, modelData ? `Model data: ${modelData}` : ''].filter(Boolean);
    rows.push({
      position: `${cleanText(cells[0])}${cleanText(cells[1])}`.replace(/^-$/, ''),
      name: description.first,
      comment: comment.join('; '),
      quantity: cleanText(cells[5]),
      partNumber,
    });
  }
  return rows;
}

/** Walks brand -> market -> model and returns that model's page with its year entries. */
async function openModel(client, market, catalog) {
  const rootHtml = await client.get(ROOT);
  const brand = catalogLinks(rootHtml).find((link) =>
    stateValue(link.state, 'brand') === 'au' && stateValue(link.state, 'market') === null);
  if (!brand) throw new Error('Audi brand link not found on the catalog start page.');
  const brandHtml = await client.get(brand.url);
  const marketLink = catalogLinks(brandHtml).find((link) =>
    stateValue(link.state, 'st') === '20' && stateValue(link.state, 'market') === market);
  if (!marketLink) throw new Error(`Market "${market}" not found in the Audi catalog.`);
  const marketHtml = await client.get(marketLink.url);
  const model = catalogLinks(marketHtml).find((link) =>
    stateValue(link.state, 'st') === '40' && (stateValue(link.state, 'mdl') || '').trim() === catalog);
  if (!model) return null;
  return { name: model.text, html: await client.get(model.url) };
}

async function pullCar(client, car, market, outDir, onlyGroups) {
  const model = await openModel(client, market, car.catalog);
  if (!model) {
    console.log(`UC-${car.id} ${car.vin}: catalog "${car.catalog}" not found for market ${market}.`);
    return;
  }
  let years = catalogLinks(model.html).filter((link) =>
    stateValue(link.state, 'st') === '50' && stateValue(link.state, 'Einsatz') === car.year);
  if (car.epis) years = years.filter((link) => stateValue(link.state, 'Epis') === car.epis);
  if (years.length !== 1) {
    const found = years.map((link) => `Epis ${stateValue(link.state, 'Epis')}`).join(', ') || 'none';
    console.log(`UC-${car.id} ${car.vin}: expected one ${car.catalog} entry for ${car.year}, found: ${found}. Skipped.`);
    return;
  }
  const modelName = `${model.name} ${market} ${car.year}`;

  const groupsHtml = await client.get(years[0].url);
  let groups = catalogLinks(groupsHtml).filter((link) =>
    stateValue(link.state, 'st') === '60' && stateValue(link.state, 'MainGroup') !== null);
  if (onlyGroups) groups = groups.filter((link) => onlyGroups.includes(stateValue(link.state, 'MainGroup')));

  const out = [];
  let skippedPages = 0;
  for (const group of groups) {
    const groupCode = stateValue(group.state, 'MainGroup');
    const groupHtml = await client.tryGet(group.url);
    if (groupHtml === null) { skippedPages++; continue; }
    // Illustration list rows: MG | Ill-No (link) | Description | Remark | Model data
    const illustrations = linkRows(groupHtml).filter((row) =>
      stateValue(row.state, 'st') === '70' && stateValue(row.state, 'MainGroup') === groupCode);

    for (const illustration of illustrations) {
      const partsHtml = await client.tryGet(illustration.url);
      if (partsHtml === null) { skippedPages++; continue; }
      const image = diagramImage(partsHtml);
      const restriction = [illustration.cells[3], illustration.cells[4]].filter(Boolean).join('; ');
      const diagramName = restriction ? `${illustration.cells[2]} [${restriction}]` : illustration.cells[2];
      for (const row of parsePartRows(partsHtml)) {
        out.push([car.id, car.vin, 'Audi', modelName, groupCode, group.text, stateValue(illustration.state, 'Bildtafel'),
          diagramName, row.position, row.name, row.comment, '', row.quantity, row.partNumber, image]);
      }
    }
    console.log(`UC-${car.id} ${modelName}: group ${groupCode} ${group.text} done (${illustrations.length} diagrams, ${out.length} parts so far)`);
  }

  const file = writePartsFile(outDir, car, out);
  console.log(`UC-${car.id} ${car.vin}: FINISHED, ${out.length} part rows, ${skippedPages} pages skipped -> ${file}`);
}

async function main() {
  const outDir = readArg('out');
  const carsText = readArg('cars');
  if (!outDir || !carsText) {
    console.error('Usage: node catcar-audi.js --out <folder> --cars "<carId>=<VIN>:<catalog>:<year>[:<Epis>],..." [--market USA] [--groups "1,6"]');
    process.exit(2);
  }
  const market = readArg('market') || 'USA';
  const onlyGroups = readArg('groups') ? readArg('groups').split(',').map((code) => code.trim()) : null;
  fs.mkdirSync(outDir, { recursive: true });
  const client = createClient(outDir);
  for (const car of parseCarSpecsArg(carsText, ['catalog', 'year'], ['epis'])) {
    await pullCar(client, car, market, outDir, onlyGroups);
  }
}

main().catch((error) => {
  console.error(error.message);
  process.exit(1);
});
