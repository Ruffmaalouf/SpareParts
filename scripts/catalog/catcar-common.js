'use strict';
// Shared helpers for pulling manufacturer part lists from catcar.info.
// The site's robots.txt allows all paths with "Crawl-delay: 10", so every request made through
// this module is spaced at least 10 seconds apart, across all running processes, and each page
// is fetched once and then read from the on-disk cache.

const fs = require('fs');
const path = require('path');
const crypto = require('crypto');

const MIN_GAP_MS = 10_000;
const REQUEST_TIMEOUT_MS = 60_000;
const USER_AGENT = 'Mozilla/5.0 (parts-lookup client)';
const sleep = (ms) => new Promise((resolve) => setTimeout(resolve, ms));

function createClient(rootDir) {
  const cacheDir = path.join(rootDir, '_cache');
  const lockDir = path.join(rootDir, '_rate.lock');
  const stampFile = path.join(rootDir, '_rate.stamp');
  fs.mkdirSync(cacheDir, { recursive: true });

  // The stamp file holds the time the last request ended. While a request is in flight it holds a
  // time in the future, so no other process starts one until this one has finished.
  const writeStamp = (time) => fs.writeFileSync(stampFile, String(time));

  // Cross-process turn-taking: only one request at a time, 10 seconds after the previous one ended.
  // The lock is held only while reading and claiming the stamp, and waiters retry with a random
  // delay, so several running fetchers share the turns instead of one starving the others.
  async function waitTurn() {
    for (;;) {
      try {
        fs.mkdirSync(lockDir);
      } catch {
        try {
          if (Date.now() - fs.statSync(lockDir).mtimeMs > 30_000) fs.rmdirSync(lockDir);
        } catch { /* another process released it */ }
        await sleep(100 + Math.random() * 200);
        continue;
      }
      let wait;
      try {
        let last = 0;
        try { last = Number(fs.readFileSync(stampFile, 'utf8')) || 0; } catch { /* first request */ }
        wait = last + MIN_GAP_MS - Date.now();
        if (wait <= 0) writeStamp(Date.now() + REQUEST_TIMEOUT_MS);
      } finally {
        try { fs.rmdirSync(lockDir); } catch { /* already released */ }
      }
      if (wait <= 0) return;
      await sleep(wait + Math.random() * 1500);
    }
  }

  const releaseTurn = () => writeStamp(Date.now());

  async function get(url) {
    const target = url.replace(/^http:/, 'https:');
    const file = path.join(cacheDir, crypto.createHash('sha1').update(target).digest('hex') + '.html');
    if (fs.existsSync(file)) return fs.readFileSync(file, 'utf8');

    let lastOutcome = 'no response';
    for (let attempt = 1; attempt <= 4; attempt++) {
      await waitTurn();
      let response = null;
      let body = null;
      try {
        response = await fetch(target, {
          headers: { 'User-Agent': USER_AGENT },
          signal: AbortSignal.timeout(REQUEST_TIMEOUT_MS),
        });
        if (response.status === 200) body = await response.text();
      } catch {
        response = null;
      } finally {
        releaseTurn();
      }

      if (body !== null) {
        fs.writeFileSync(file, body);
        return body;
      }
      if (response && (response.status === 403 || response.status === 429)) {
        // The site is refusing us: stop instead of retrying or working around it.
        throw new Error(`Site refused the request (HTTP ${response.status}). Stopping.`);
      }
      lastOutcome = response ? `HTTP ${response.status}` : 'no response';
      await sleep(30_000 * attempt);
    }
    const error = new Error(`Gave up after 4 attempts (last: ${lastOutcome}): ${target}`);
    error.pageUnavailable = true;
    throw error;
  }

  /**
   * Like get, but returns null when one page stays unavailable after the retries, so a single broken
   * catalog page does not end a whole car's run. A refusal by the site (403/429) still throws.
   */
  async function tryGet(url) {
    try {
      return await get(url);
    } catch (error) {
      if (!error.pageUnavailable) throw error;
      console.log(`  PAGE UNAVAILABLE, skipped: ${error.message}`);
      return null;
    }
  }

  return { get, tryGet };
}

/** Decodes the catalog's base64 "l=" navigation state from a link. */
function decodeState(url) {
  const match = url.match(/[?&]l=([^&"]+)/);
  if (!match) return '';
  try {
    return Buffer.from(decodeURIComponent(match[1]), 'base64').toString('utf8');
  } catch {
    return '';
  }
}

function stateValue(state, key) {
  const match = state.match(new RegExp(`(?:^|\\|\\|)${key}==([^|]*)`));
  return match ? match[1] : null;
}

function cleanText(html) {
  return html
    .replace(/<[^>]+>/g, ' ')
    .replace(/&nbsp;/g, ' ')
    .replace(/&amp;/g, '&')
    .replace(/&quot;/g, '"')
    .replace(/&#39;/g, "'")
    .replace(/&lt;/g, '<')
    .replace(/&gt;/g, '>')
    .replace(/\s+/g, ' ')
    .trim();
}

/** All catalog links on a page, de-duplicated by navigation state, keeping the longest label. */
function catalogLinks(html) {
  const byState = new Map();
  for (const match of html.matchAll(/<a[^>]*href="([^"]*[?&]l=[^"]+)"[^>]*>([\s\S]*?)<\/a>/g)) {
    const url = match[1].replace(/&amp;/g, '&');
    const state = decodeState(url);
    if (!state) continue;
    const text = cleanText(match[2]);
    const existing = byState.get(state);
    if (!existing || text.length > existing.text.length) byState.set(state, { url, state, text });
  }
  return [...byState.values()];
}

function csvLine(values) {
  return values
    .map((value) => {
      const text = value === null || value === undefined ? '' : String(value);
      return /[",\r\n]/.test(text) ? `"${text.replace(/"/g, '""')}"` : text;
    })
    .join(',');
}

function parseCarsArg(text) {
  // "1=WBAWC7C51AE271264,2=WBAEA53569CV92133"
  return text.split(',').map((pair) => {
    const [id, vin] = pair.split('=').map((part) => part.trim());
    if (!/^\d+$/.test(id) || !/^[A-HJ-NPR-Z0-9]{17}$/.test(vin || '')) {
      throw new Error(`Bad --cars entry: "${pair}" (expected <carId>=<17-character VIN>)`);
    }
    return { id: Number(id), vin };
  });
}

/**
 * For catalogs that are browsed by model and year instead of VIN.
 * "9=WA1EY94L78D062114:AQ7:2008" with fields ['catalog', 'year'] gives
 * { id: 9, vin: 'WA1EY94L78D062114', catalog: 'AQ7', year: '2008' }.
 * Fields listed in optionalFields may be left off the end.
 */
function parseCarSpecsArg(text, fields, optionalFields = []) {
  return text.split(',').map((entry) => {
    const [pair, ...values] = entry.split(':').map((part) => part.trim());
    const [car] = parseCarsArg(pair);
    const names = [...fields, ...optionalFields];
    if (values.length < fields.length || values.length > names.length) {
      throw new Error(`Bad --cars entry: "${entry}" (expected <carId>=<VIN>:${names.join(':')})`);
    }
    names.forEach((name, index) => { car[name] = values[index] || ''; });
    return car;
  });
}

/** Table rows that carry a catalog link: the link plus the row's cells as plain text. */
function linkRows(html) {
  const rows = [];
  for (const row of html.matchAll(/<tr[^>]*>([\s\S]*?)<\/tr>/g)) {
    const link = row[1].match(/<a[^>]*href="([^"]*[?&]l=[^"]+)"/);
    if (!link) continue;
    const url = link[1].replace(/&amp;/g, '&');
    const state = decodeState(url);
    if (!state) continue;
    const cells = [...row[1].matchAll(/<td[^>]*>([\s\S]*?)<\/td>/g)].map((cell) => cleanText(cell[1]));
    rows.push({ url, state, cells });
  }
  return rows;
}

/** Columns of every per-car parts file, whatever the make. */
const PART_COLUMNS = ['UsedCarId', 'Vin', 'Brand', 'Model', 'GroupCode', 'GroupName', 'DiagramCode', 'DiagramName',
  'Position', 'PartName', 'Comment', 'ProductionDate', 'Quantity', 'PartNumber', 'DiagramImageUrl'];

function readArg(name) {
  const index = process.argv.indexOf(`--${name}`);
  return index >= 0 ? process.argv[index + 1] : null;
}

/** Splits "11_3730 Short Engine" into its code and name. */
function splitCodeAndName(text) {
  const match = text.match(/^(\S+)\s+(.*)$/);
  return match ? { code: match[1], name: match[2] } : { code: text, name: '' };
}

/** Table rows of a page as arrays of raw cell HTML (header rows, which use th, come back empty). */
function tableRows(html) {
  return [...html.matchAll(/<tr[^>]*>([\s\S]*?)<\/tr>/g)]
    .map((row) => [...row[1].matchAll(/<td[^>]*>([\s\S]*?)<\/td>/g)].map((cell) => cell[1]))
    .filter((cells) => cells.length > 0);
}

/** The diagram picture shown on a parts page, if any. */
function diagramImage(html) {
  const match = html.match(/<img[^>]*src="([^"]*ci\.catcar\.info[^"]*)"/);
  return match ? match[1] : '';
}

function writePartsFile(outDir, car, rows) {
  const file = path.join(outDir, `UC-${car.id}-${car.vin}.csv`);
  const lines = [csvLine(PART_COLUMNS), ...rows.map(csvLine)];
  fs.writeFileSync(file, lines.join('\r\n') + '\r\n', 'utf8');
  return file;
}

module.exports = {
  createClient, decodeState, stateValue, cleanText, catalogLinks, csvLine, parseCarsArg, parseCarSpecsArg, linkRows,
  PART_COLUMNS, readArg, splitCodeAndName, tableRows, diagramImage, writePartsFile,
};
