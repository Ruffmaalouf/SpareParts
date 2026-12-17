// Builds the three "find a part" mockup pages (web, desktop, phone) from one set of rows.
import fs from 'node:fs';
const dir = new URL('.', import.meta.url);
const base = fs.readFileSync(new URL('base.css', dir), 'utf8');
const ic = {
  search: '<circle cx="11" cy="11" r="6.5"/><path d="m20 20-4.2-4.2"/>',
  scan: '<path d="M4 8V5h3M17 5h3v3M20 16v3h-3M7 19H4v-3M8 9v6M11 9v6M13.5 9v6M16 9v6"/>',
  car: '<path d="M5 15.5H3.5v-2.3c0-.8.5-1.500 1.300-1.700l2.200-.6 1.900-3.100c.4-.6 1-1 1.800-1h4.100c.7 0 1.300.3 1.700.8l2.700 3.300 1.300.3c1 .2 1.600 1 1.600 2v2.300H19M9 15.5h6"/><circle cx="7" cy="15.5" r="2"/><circle cx="17" cy="15.5" r="2"/>',
  plus: '<path d="M12 6v12M6 12h12"/>', x: '<path d="m7 7 10 10M17 7 7 17"/>', down: '<path d="m7 10 5 5 5-5"/>', right: '<path d="m10 7 5 5-5 5"/>', back: '<path d="m14 7-5 5 5 5"/>',
  user: '<circle cx="12" cy="8.5" r="3.5"/><path d="M5 19.5c.7-3.400 3.500-5 7-5s6.300 1.600 7 5"/>',
};
const svg = (n, c = '') => `<svg class="ic ${c}" viewBox="0 0 24 24">${ic[n]}</svg>`;
const sl = '<span class="slashes"><i></i><i></i><i></i></span>';
const cc = fs.readFileSync(new URL('rail.html', dir), 'utf8');
const hit = (t, q) => q ? t.replace(new RegExp(q, 'ig'), m => `<mark>${m}</mark>`) : t;

// Real rows from the test copy. Prices are examples.
const alt = [
  ['Alternator', '2008 BMW X5 4.8', '12317561003', '180A', 1, 180, 'on'],
  ['Alternator', '2008 BMW X5 4.8', '12317533469', '220A', 1, 0],
  ['Three-phase alternator', '2009 Mercedes-Benz C230', 'A0009061202', '14V / 150A Bosch', 1, 140],
  ['Alternator', '2009 Mercedes-Benz C300', 'A0131545602', '14V / 180A Bosch', 1, 160],
  ['Alternator', '2012 Mercedes-Benz E350 Coupe', 'A0141543302', '14V / 180A Valeo', 1, 0],
  ['Alternator assy. (Mitsubishi)', '2008 Honda Civic LX', '31100-RNA-A01', '1.8L', 1, 90],
  ['Alternator', '2009 GMC Terrain', '13588312', '3.0L', 1, 0],
  ['Alternator assy', '2004 Honda Civic DX', '31100-PLM-A02', 'INV-20260601-00000007', 0, 50, 'sold'],
];
const x5 = [
  ['AHL-xenon headlight, left', '2008 BMW X5 4.8', '63117289001', 'Headlight · pos 01', 1, 350],
  ['AHL-xenon headlight, right', '2008 BMW X5 4.8', '63117289002', 'Headlight · pos 01', 1, 350, 'on'],
  ['Fog lights, left', '2008 BMW X5 4.8', '63176924655', 'Fog lights · pos 01', 1, 40],
  ['Fog lights, right', '2008 BMW X5 4.8', '63176924656', 'Fog lights · pos 01', 1, 40],
  ['Control unit xenon light', '2008 BMW X5 4.8', '63117182520', 'Headlight parts · pos 04', 2, 0],
  ['Rear light in the side panel, left', '2008 BMW X5 4.8', '63217158941', 'Rear light · pos 01', 1, 0],
  ['Rear light in the side panel, right', '2008 BMW X5 4.8', '63217158942', 'Rear light · pos 01', 1, 0],
  ['Registration plate lamp', '2008 BMW X5 4.8', '63267184193', 'Plate lamp · pos 01', 1, 0],
];
const row = ([n, car, num, note, q, price, st], query, showCar) => `
 <div class="r ${st || ''}"><div class="nm"><h3>${hit(n, query)}</h3><p>${showCar ? `<span class="car">${svg('car')}${car}</span>` : ''}<span class="nt">${note}</span></p></div>
  <div class="num">${num}</div>
  <div class="q"><b>${q}</b><small>${q ? 'in stock' : 'sold'}</small></div>
  <div class="p">${st === 'sold' ? `<span class="tag chr"><span>Sold $${price}</span></span>` : price ? `<b class="pr"><sup>$</sup>${price}</b>` : `<span class="setp"><i>$</i><em>Set price</em></span>`}</div>
  <div class="a">${st === 'sold' ? '' : st === 'on' ? `<span class="btn sm red"><span>Add</span><kbd>↵</kbd></span>` : `<span class="btn sm"><span>Add</span></span>`}</div></div>`;
const cart = (lines) => { const t = lines.reduce((s, l) => s + l[3], 0); return `
 <section class="pn cut cart tk" style="--c:22px"><div class="in cut" style="--c:22px"><i class="tick-b"></i>
  <div class="q-head">${sl}<h2 class="chrome brushed">THIS SALE</h2><span class="mono" style="margin-left:auto">${lines.length} ${lines.length === 1 ? 'PART' : 'PARTS'}</span></div>
  <div class="cust"><span class="av">${svg('user')}</span><div><small>Customer</small><b>Walk-in customer</b></div>${svg('down')}</div>
  <div class="lines">${lines.map(l => `<div class="l"><div><h3>${l[0]}</h3><p>${l[1]}</p><p class="mono">${l[2]}</p></div><div class="lr"><b><sup>$</sup>${l[3]}</b><span class="step"><i>−</i><u>1</u><i>+</i></span></div></div>`).join('')}</div>
  <div class="tot"><div class="t2"><span>Payment</span><div class="seg"><span class="on"><i>CASH</i></span><span><i>CARD</i></span><span><i>LATER</i></span></div></div>
   <div class="t1"><span class="eyebrow">Total</span><div class="sumn"><sup class="chrome">$</sup><span class="chrome brushed">${t}</span></div></div>
   <span class="btn red wide"><span>Create invoice</span><kbd>F2</kbd></span></div>
 </div></section>`; };
const find = (o) => `
 <section class="pn cut find tk" style="--c:22px"><div class="in cut" style="--c:22px"><i class="tick-b"></i>
  <div class="sb"><div class="box">${svg('search')}${o.q ? `<span class="tx">${o.q}<i class="caret"></i></span>` : `<span class="ph">Part name or number…</span>`}${o.q ? `<span class="clr">${svg('x')}</span>` : ''}<span class="sc">${svg('scan')}</span></div></div>
  <div class="flt">${o.chips}</div>
  <div class="cols"><span>Part</span><span>Part number</span><span>Stock</span><span>Price</span><span></span></div>
  <div class="rows">${o.rows.map(r => row(r, o.q, o.showCar)).join('')}</div>
  <div class="ft"><span><b>${o.rows.length}</b> of <b>${o.total}</b> shown</span><span class="more">Show more ${svg('down')}</span><span class="keys"><kbd>↑</kbd><kbd>↓</kbd> choose <kbd>↵</kbd> add</span></div>
 </div></section>`;
const chip = (t, n, on, x) => `<span class="chip ${on ? 'on' : ''}"><i>${t}${n != null ? ` <u>${n}</u>` : ''}${x ? svg('x') : ''}</i></span>`;
const shell = (title, sub, body) => `<div class="app">${cc.replace('@@TITLE', title).replace('@@SUB', sub)}<main>${body}</main></div>`;
const page = (cls, w, h, inner) => `<!doctype html><html><head><meta charset="utf-8"><link rel="stylesheet" href="m3.css"><style>${base}</style></head><body class="${cls}"><div class="stage" style="width:${w}px;height:${h}px">${inner}</div></body></html>`;

const web = shell('NEW SALE', '55,122 PARTS', find({ q: 'alternator', showCar: true, rows: alt, total: 34,
  chips: chip('All cars', 34, true) + chip('BMW', 11) + chip('Mercedes', 7) + chip('Honda', 7) + chip('Nissan', 8) + chip('GMC', 1) + '<span class="sp"></span>' + chip('In stock') + chip('With price') })
  + cart([['Alternator', '2009 Mercedes-Benz C300', 'A0131545602', 160], ['Fog lights, left', '2008 BMW X5 4.8', '63176924655', 40]]));
fs.writeFileSync(new URL('01-web.html', dir), page('web', 1600, 1000, web));

const cats = [['Interior', 2736], ['Body & Exterior', 1140], ['Electrical', 920], ['Engine', 404], ['Suspension', 314], ['Cooling & Heating', 272], ['Wheels & Tires', 271], ['Glass & Mirrors', 169], ['Brakes', 166], ['Lighting', 142, 1], ['Steering', 121], ['Doors', 98], ['Transmission', 89], ['Fuel System', 77]];
const desk = `<div class="tb"><img src="logo.png"><span>Maalouf Auto Parts</span><i>—</i><i>▢</i><i>✕</i></div>` + shell('NEW SALE', '2008 BMW X5 4.8', `
 <section class="pn cut cats" style="--c:18px"><div class="in cut" style="--c:18px"><div class="carh">${svg('car')}<div><small>Car</small><b>BMW X5 4.8</b><em>2008 · 7,053 parts</em></div></div>
  <div class="chg">${svg('back')} Change car</div>${cats.map(c => `<div class="c ${c[2] ? 'on' : ''}"><span>${c[0]}</span><b>${c[1].toLocaleString('en-US')}</b></div>`).join('')}</div></section>`
 + find({ q: '', showCar: false, rows: x5, total: 142, chips: chip('BMW X5 4.8', null, true, true) + chip('Lighting', null, true, true) + '<span class="sp"></span>' + chip('In stock') + chip('With price') })
 + cart([['AHL-xenon headlight, left', '2008 BMW X5 4.8', '63117289001', 350]]));
fs.writeFileSync(new URL('02-desktop.html', dir), page('desk', 1600, 1034, desk));

const card = ([n, car, num, note, q, price, st]) => `<div class="pc ${st === 'sold' ? 'sold' : ''}"><div><h3>${hit(n, 'alternator')}</h3><p class="car">${svg('car')}${car}</p><p class="nn"><span class="num">${num}</span><span class="nt">${st === 'sold' ? '' : note}</span></p></div><div class="pr2">${st === 'sold' ? '<span class="tag chr"><span>Sold</span></span>' : price ? `<b><sup>$</sup>${price}</b><small>${q} in stock</small>` : `<span class="tag gold"><span>No price</span></span><small>${q} in stock</small>`}</div>${svg('right', 'go')}</div>`;
const phone = `<div class="ps"><span>3:40</span><span>5G ▮▮▮</span></div><div class="ph1"><img src="logo.png"><b class="chrome brushed">PARTS</b></div>
 <div class="sb"><div class="box">${svg('search')}<span class="tx">alternator<i class="caret"></i></span><span class="sc">${svg('scan')}</span></div></div>
 <div class="flt">${chip('All cars', 34, true)}${chip('BMW', 11)}${chip('Mercedes', 7)}${chip('Honda', 7)}</div>
 <div class="pl">${alt.map(card).join('')}</div>`;
fs.writeFileSync(new URL('03-phone.html', dir), page('phone', 390, 844, phone));
