'use strict';
// Pulls the manufacturer parts list for Mercedes-Benz used cars from catcar.info, by VIN.
//
// Usage:
//   node scripts/catalog/catcar-mercedes.js --out <folder> --cars "14=WDDGF81XX9F270120"
//   Optional: --groups "29,42" limits the run to those chassis groups (for a quick check);
//             the engine and transmission sections are skipped when --groups is given.
//
// Catalog layout: vehicle -> chassis groups -> subgroups (one diagram each), plus "major assembly"
// sections (engine, automatic transmission) that each open their own groups -> subgroups tree.

const fs = require('fs');
const {
  createClient, stateValue, cleanText, catalogLinks, parseCarsArg, readArg, tableRows, diagramImage, writePartsFile,
} = require('./catcar-common');

const BASE = 'https://www.catcar.info/mercedes/?lang=en';

function parsePartRows(html) {
  const rows = [];
  for (const cells of tableRows(html)) {
    if (cells.length < 6) continue;
    const partNumber = cleanText(cells[1]).replace(/\s+/g, '');
    if (!partNumber) continue;
    // Name cell: "<b>PAD</b><br />BRAKE PEDAL<br />-423-427+950/..." -> name + description lines.
    const nameLines = cells[2].split(/<br\s*\/?>/i).map(cleanText).filter(Boolean);
    const comment = nameLines.slice(1);
    const footnotes = cleanText(cells[3]);
    const version = cleanText(cells[5]);
    if (footnotes) comment.push(`Footnotes: ${footnotes}`);
    if (version && !/^-+$/.test(version)) comment.push(`Version: ${version}`);
    rows.push({
      position: cleanText(cells[0]),
      name: nameLines[0] || '',
      comment: comment.join('; '),
      quantity: cleanText(cells[4]).replace(/^0+(?=\d)/, ''),
      partNumber,
    });
  }
  return rows;
}

const groupLinks = (html) => catalogLinks(html).filter((link) =>
  stateValue(link.state, 'st') === '60' && stateValue(link.state, 'detailgrpnum') !== null);

const subgroupLinks = (html, groupCode) => catalogLinks(html).filter((link) =>
  stateValue(link.state, 'st') === '70' && stateValue(link.state, 'detailgrpnum') === groupCode
  && !/^Page \d+$/.test(link.text));

/** Pulls every subgroup diagram under one page of groups (the vehicle itself, or one major assembly). */
async function pullGroups(client, car, modelName, groupsHtml, section, onlyGroups, out) {
  let groups = groupLinks(groupsHtml);
  if (onlyGroups) groups = groups.filter((link) => onlyGroups.includes(stateValue(link.state, 'detailgrpnum')));

  for (const group of groups) {
    const groupNumber = stateValue(group.state, 'detailgrpnum');
    const groupCode = section ? `${section.code}:${groupNumber}` : groupNumber;
    const groupName = section ? `${section.name} - ${group.text}` : group.text;
    const groupHtml = await client.get(group.url);
    const subgroups = subgroupLinks(groupHtml, groupNumber);
    if (subgroups.length === 0) continue;
    const subgroupNames = new Map(subgroups.map((link) => [stateValue(link.state, 'subgrp'), link.text]));
    const pagesPerSubgroup = new Map();

    const addRows = (partsHtml, subgroupCode) => {
      const pageNumber = (pagesPerSubgroup.get(subgroupCode) || 0) + 1;
      pagesPerSubgroup.set(subgroupCode, pageNumber);
      const diagramCode = pageNumber === 1 ? subgroupCode : `${subgroupCode}-${pageNumber}`;
      const image = diagramImage(partsHtml);
      for (const row of parsePartRows(partsHtml)) {
        out.push([car.id, car.vin, 'Mercedes-Benz', modelName, groupCode, groupName, diagramCode,
          subgroupNames.get(subgroupCode) || '', row.position, row.name, row.comment, '', row.quantity,
          row.partNumber, image]);
      }
    };

    // A group's diagrams are its "Page 1..N" links: one or more pages per subgroup, in subgroup
    // order. The first subgroup's own link shows page 1 and lists all the others.
    const firstCode = stateValue(subgroups[0].state, 'subgrp');
    const firstHtml = await client.get(subgroups[0].url);
    const pages = catalogLinks(firstHtml).filter((link) => /^Page \d+$/.test(link.text));
    let diagrams = 0;

    if (pages.length === 0) {
      // No page list shown: read each subgroup through its own link.
      addRows(firstHtml, firstCode);
      for (const subgroup of subgroups.slice(1)) {
        addRows(await client.get(subgroup.url), stateValue(subgroup.state, 'subgrp'));
      }
      diagrams = subgroups.length;
    } else {
      const firstPageIsShown = stateValue(pages[0].state, 'subgrp') === firstCode;
      if (firstPageIsShown) addRows(firstHtml, firstCode);
      for (const page of firstPageIsShown ? pages.slice(1) : pages) {
        addRows(await client.get(page.url), stateValue(page.state, 'subgrp'));
      }
      diagrams = pages.length;
    }
    console.log(`UC-${car.id} ${modelName}: group ${groupCode} ${group.text} done (${diagrams} diagrams, ${out.length} parts so far)`);
  }
}

async function pullCar(client, car, outDir, onlyGroups) {
  const vinHtml = await client.get(`${BASE}&vin=${car.vin}`);
  const models = catalogLinks(vinHtml).filter((link) => stateValue(link.state, 'st') === '50');
  if (models.length === 0) {
    console.log(`UC-${car.id} ${car.vin}: VIN not found in the Mercedes catalog.`);
    return;
  }
  if (models.length > 1) console.log(`UC-${car.id}: ${models.length} catalog matches; using the first.`);
  const modelName = models[0].text;
  const modelHtml = await client.get(models[0].url);
  const out = [];

  await pullGroups(client, car, modelName, modelHtml, null, onlyGroups, out);

  if (!onlyGroups) {
    // Major assemblies: "Maj. Assy M - Engine" -> the fitted engine/gearbox model -> its own groups.
    const assemblies = catalogLinks(modelHtml).filter((link) => stateValue(link.state, 'st') === '52');
    for (const assembly of assemblies) {
      const label = assembly.text.match(/^Maj\. Assy (\S+) - (.*)$/);
      const assemblyHtml = await client.get(assembly.url);
      const variants = catalogLinks(assemblyHtml).filter((link) => stateValue(link.state, 'st') === '55');
      for (const variant of variants) {
        const section = {
          code: label ? label[1] : assembly.text,
          name: `${label ? label[2] : assembly.text} ${variant.text}`.trim(),
        };
        const variantHtml = await client.get(variant.url);
        await pullGroups(client, car, modelName, variantHtml, section, null, out);
      }
    }
  }

  const file = writePartsFile(outDir, car, out);
  console.log(`UC-${car.id} ${car.vin}: FINISHED, ${out.length} part rows -> ${file}`);
}

async function main() {
  const outDir = readArg('out');
  const carsText = readArg('cars');
  if (!outDir || !carsText) {
    console.error('Usage: node catcar-mercedes.js --out <folder> --cars "<carId>=<VIN>,..." [--groups "29,42"]');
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
