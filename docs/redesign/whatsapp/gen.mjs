// Builds the WhatsApp chat mockup pages (web, web with a photo open, desktop, phones).
// Names, numbers, texts and prices are examples. The wheel photos are the shop's own.
import fs from 'node:fs';
const dir = new URL('.', import.meta.url);
const read = (f) => fs.readFileSync(new URL(f, dir), 'utf8');
const css = read('base.css') + read('chat.css');
const rail = read('rail.html')
  .replace('<a class="on">', '<a>')
  .replace(/<a>(<svg(?:(?!<\/a>).)*<span>WhatsApp<\/span>)<em><\/em><\/a>/s, '<a class="on">$1</a>');

const ic = {
  search: '<circle cx="11" cy="11" r="6.5"/><path d="m20 20-4.200-4.200"/>',
  plus: '<path d="M12 6v12M6 12h12"/>', x: '<path d="m7 7 10 10M17 7 7 17"/>',
  back: '<path d="m14 7-5 5 5 5"/>', right: '<path d="m10 7 5 5-5 5"/>',
  user: '<circle cx="12" cy="8.5" r="3.5"/><path d="M5 19.5c.7-3.400 3.500-5 7-5s6.300 1.600 7 5"/>',
  cam: '<path d="M4 8.500h3.200L8.800 6h6.400l1.600 2.500H20v10H4Z"/><circle cx="12" cy="13.200" r="3.200"/>',
  mic: '<rect x="9.200" y="3.500" width="5.600" height="10.500" rx="2.800"/><path d="M6 11.500a6 6 0 0 0 12 0M12 17.500v3"/>',
  img: '<rect x="3.500" y="5" width="17" height="14" rx="1"/><circle cx="8.700" cy="10" r="1.500"/><path d="m4 17.500 5.200-4.300 3.300 2.600 3.500-3.600 4.500 4.600"/>',
  zoom: '<path d="M14 4.500h5.500V10M10 19.500H4.500V14M19 5l-6 6M5 19l6-6"/>',
  save: '<path d="M12 4.500v10M7.800 10.700 12 14.800l4.200-4.100M5 19.500h14"/>',
  warn: '<path d="M12 4 3.500 19h17ZM12 10v4.200M12 16.600v.1"/>',
  send: '<path d="m4.500 5 15.500 7-15.500 7 2.500-7Z M7 12h7"/>',
  dots: '<path d="M12 6v.1M12 12v.1M12 18v.1" stroke-width="2.600"/>',
};
const svg = (n, c = '') => `<svg class="ic ${c}" viewBox="0 0 24 24">${ic[n]}</svg>`;
const tick = (s) => s === 'sent'
  ? '<svg class="ic tick" viewBox="0 0 17 12"><path d="m3.500 6.500 3.200 3.200 7-7.400"/></svg>'
  : `<svg class="ic tick ${s === 'seen' ? 'seen' : ''}" viewBox="0 0 17 12"><path d="m1 6.500 3.200 3.200 7-7.400M8.200 8.700l1 1 7-7.400"/></svg>`;
const play = '<svg viewBox="0 0 24 24"><path d="M7.500 5v14l12-7Z"/></svg>';
const pause = '<svg viewBox="0 0 24 24"><path d="M7 5h3.600v14H7ZM13.400 5H17v14h-3.600Z"/></svg>';
const sl = '<span class="slashes"><i></i><i></i><i></i></span>';
const shot = (f, w, h, o = '') => `<div class="shot ${o}" ${w ? `style="width:${w}px;height:${h}px"` : ''}><img src="photos/${f}.jpg" style="object-position:50% ${pos[f] ?? 55}%">${o.includes('z') ? `<span class="zm">${svg('zoom')}</span>` : ''}</div>`;
const pos = { c94451e9: 62, aaf44e23: 42, a1d866cb: 46, '1f96ace4': 52, d2545807: 72, f6605587: 92, '6763d2a7': 50, '8812d294': 78, ffa77e14: 40, a38599b3: 48, '7974507f': 36 };
const avt = (i, c = '') => `<span class="avt ${c}"><span>${i === '#' ? svg('user') : i}</span></span>`;
const chip = (t, n, on) => `<span class="chip ${on ? 'on' : ''}"><i>${t}${n != null ? ` <u>${n}</u>` : ''}</i></span>`;

/* Speech-like sound wave; the same seed always draws the same note. */
const wave = (seed, bars, played, w, h) => {
  let s = seed, out = '';
  const rnd = () => (s = (s * 16807) % 2147483647) / 2147483647;
  const step = w / bars;
  for (let i = 0; i < bars; i++) {
    const env = .28 + .72 * Math.abs(Math.sin(i * .31 + seed) * Math.cos(i * .115 + seed * .4));
    const v = Math.max(2.6, h * env * (.35 + .65 * rnd()));
    const on = i / bars < played;
    out += `<rect x="${(i * step).toFixed(1)}" y="${((h - v) / 2).toFixed(1)}" width="${(step * .56).toFixed(1)}" height="${v.toFixed(1)}" rx=".8" fill="${on ? '#ff6a4e' : 'rgba(255,255,255,.42)'}"/>`;
  }
  const x = (w * played).toFixed(1);
  if (played) out += `<rect x="${x}" y="-4" width="2" height="${h + 8}" fill="#fff"/>`;
  return `<svg class="wv" width="${w}" height="${h}" viewBox="0 0 ${w} ${h}">${out}</svg>`;
};

const meta = (t, s) => `<span class="mt">${t}${s ? tick(s) : ''}</span>`;
const text = (b, t, s, o = '') => `<div class="bb ${s ? 'me' : ''} ${o}"><div><span class="ln"><span ${/[؀-ۿ]/.test(b) ? 'class="ar" dir="rtl"' : ''}>${b}</span>${meta(t, s)}</span></div></div>`;
const photo = (shots, cap, t, s) => `<div class="bb md ${s ? 'me' : ''}"><div><div class="shots">${shots}</div><div class="cp"><span class="ln"><span>${cap}</span>${meta(t, s)}</span></div></div></div>`;
const voice = (seed, len, t, o = {}) => `<div class="bb vb"><div><div class="vn"><span class="ply">${o.on ? pause : play}</span>${wave(seed, o.bars || 58, o.on || 0, o.w || 270, 34)}${o.on ? '<span class="sp1">1×</span>' : ''}<span class="tr"><span class="tt">${len}</span>${meta(t)}</span></div></div></div>`;
const day = (t) => `<div class="day">${t}</div>`;

/* One light per hour left of WhatsApp's 24-hour reply window. */
const gauge = (left, label, until, low) => {
  const n = 24, a0 = -210, span = 240; let out = '';
  const pt = (r, a) => [(112 + r * Math.cos(a * Math.PI / 180)).toFixed(2), (112 + r * Math.sin(a * Math.PI / 180)).toFixed(2)];
  for (let i = 0; i < n; i++) {
    const a = a0 + (i + .5) * span / n, on = i < Math.floor(left), [x1, y1] = pt(84, a), [x2, y2] = pt(103, a);
    out += `<line x1="${x1}" y1="${y1}" x2="${x2}" y2="${y2}" stroke="${on ? (low ? '#ff5a3c' : '#eef0f2') : 'rgba(255,255,255,.12)'}" stroke-width="5.500" ${on ? `style="filter:drop-shadow(0 0 ${low ? 7 : 4}px ${low ? 'rgba(238,51,32,.9)' : 'rgba(255,255,255,.35)'})"` : ''}/>`;
  }
  const an = a0 + left * span / n, [nx, ny] = pt(76, an), [mx, my] = pt(110, an), [p, q] = pt(70, a0), [u, v] = pt(70, a0 + span);
  out += `<path d="M${p} ${q}A70 70 0 1 1 ${u} ${v}" fill="none" stroke="rgba(255,255,255,.12)"/><line x1="${nx}" y1="${ny}" x2="${mx}" y2="${my}" stroke="#ff5a3c" stroke-width="2.500" style="filter:drop-shadow(0 0 6px #ee3320)"/>`;
  return `<div class="gz"><div class="g"><svg viewBox="0 0 224 224">${out}</svg><div class="n"><span class="chrome brushed">${label}</span></div><div class="u eyebrow">Left to reply</div></div><p>You can write freely until<br><b>${until}</b></p></div>`;
};

/* name, initials, last message, time, unread, icon, flag */
const chats = [
  ['Nadine Khoury', 'NK', 'Voice note', '15:49', 2, 'mic'],
  ['Garage Antoun', 'GA', 'Photo', '15:31', 1, 'cam'],
  ['Rami Haddad', 'RH', '$480 for the four, with tyres', '13:02', 0, 'seen'],
  ['Elie Saade', 'ES', 'Ok, I will pass after 4', '12:10', 0],
  ['محمد شحادة', 'مش', 'تمام، شكراً كتير', '11:47', 0],
  ['Garage Nassar', 'GN', 'Are you coming today?', '11:20', 0, 'warn'],
  ['+961 70 000 112', '#', 'How much is the gearbox?', 'Yesterday', 0],
  ['Autohaus Keller', 'AK', 'Container leaves Thursday', 'Yesterday', 0, '', 'sup'],
  ['Joe Tannous', 'JT', 'Photo', 'Monday', 0, 'cam'],
];
const ar = (t) => /[؀-ۿ]/.test(t) ? 'class="ar"' : '';
const conv = ([n, i, m, t, u, k, f], on) => `<div class="cv ${on ? 'on' : ''} ${u ? 'new' : ''}">${avt(i, on ? 'ch' : '')}
  <div style="min-width:0"><h3 ${ar(n)}>${n}${f === 'sup' ? '<span class="sup">SUPPLIER</span>' : ''}</h3><p ${k === 'warn' ? 'class="bad"' : ''}>${k === 'seen' ? tick('seen') : k ? svg(k) : ''}<span ${ar(m)}>${m}</span></p></div>
  <div class="tm">${t}<span class="un ${u ? '' : 'no'}"><i>${u || 0}</i></span></div></div>`;
const modes = (a) => `<div class="seg modes">${a.map((t, i) => `<span class="${i ? '' : 'on'}"><i>${t}</i></span>`).join('')}</div>`;
const kinds = `<div class="kinds">${chip('All', null, true)}${chip('Unread', 2)}${chip('Clients')}${chip('Suppliers')}</div>`;
const list = (on) => `<section class="pn cut tk" style="--c:20px"><div class="in cut" style="--c:20px"><i class="tick-b"></i>
  <div class="q-head">${sl}<h2 class="chrome brushed">CHATS</h2><span class="btn sm red"><span>New chat</span></span></div>
  <div class="find2">${svg('search')}Name, phone or message</div>${kinds}
  <div class="list">${chats.map((c, i) => conv(c, i === on)).join('')}</div></div></section>`;
const thread = (o) => `<section class="pn cut thr tk" style="--c:20px"><div class="in cut" style="--c:20px"><i class="tick-b"></i>
  <div class="th">${avt(o.i, 'ch')}<div><h2>${o.n}<span class="tag chr"><span>Client</span></span></h2><span class="mono">${o.p}</span></div><span class="btn sm"><span>Open client</span></span></div>
  <div class="ms">${o.ms}</div>
  <div class="wr"><span class="add">${svg('img')}</span><div class="fld">${o.att || ''}<div class="tx">${o.tx}<i class="caret"></i></div></div><span class="btn red"><span>Send</span><kbd>↵</kbd></span></div></div></section>`;
const side = (g, ph) => `<section class="pn cut side" style="--c:20px"><div class="in cut" style="--c:20px">${g}
  <div class="sh"><span class="eyebrow">Photos</span><u>${ph.length}</u></div><div class="gal">${ph.map((f) => shot(f)).join('')}</div></div></section>`;

const rami = { i: 'RH', n: 'Rami Haddad', p: '+961 3 884 219', tx: 'Yes, we fit them here. It takes 20 minutes.',
  ms: day('Sat 10 October') + text('Hi, do you have wheels for an X5 2008?', '17:22')
    + day('Today') + photo(shot('c94451e9', 236, 148, 'z'), 'One of mine is cracked', '12:31') + voice(7, '0:38', '12:32')
    + photo(shot('aaf44e23', 190, 154, 'z') + shot('a1d866cb', 190, 154, 'z'), 'I have these two. Four of each.', '12:52', 'seen')
    + text('بدي الأولى، قديش سعرها؟', '12:58') + text('$480 for the four, with tyres', '13:02', 'seen') };
const nassar = { i: 'GN', n: 'Garage Nassar', p: '+961 71 000 245', tx: 'I also have this one',
  att: `<div class="att">${shot('8812d294')}<div><b>1 photo added</b>It goes with your message</div>${svg('x')}</div>`,
  ms: day('Yesterday') + text('Any AMG wheels for a C300?', '16:40') + photo(shot('6763d2a7', 290, 226, 'z'), 'This set, all four', '16:52', 'seen')
    + voice(23, '0:12', '17:04', { on: .39, w: 300, bars: 64 }) + text('Yes, with the tyres', '17:10', 'got')
    + day('Today') + text('Are you coming today?', '11:20', 'sent', 'fail').replace(/<svg class="ic tick.*?<\/svg>/s, '') + `<div class="err">${svg('warn')}Not sent: could not reach WhatsApp <b>Try again</b></div>` };
const ramiPhotos = ['c94451e9', 'aaf44e23', 'a1d866cb', '1f96ace4', 'd2545807', 'f6605587'];

const shell = (title, sub, m, body) => `<div class="app">${rail.replace('@@TITLE', title).replace('<small>@@SUB</small>', sub ? `<small>${sub}</small>` : '').replace('<div class="top-r"', `${m}<div class="top-r"`)}<main>${body}</main></div>`;
const page = (cls, w, h, inner) => `<!doctype html><html><head><meta charset="utf-8"><link rel="stylesheet" href="m3.css"><style>${css}</style></head><body class="${cls}"><div class="stage" style="width:${w}px;height:${h}px">${inner}</div></body></html>`;
const out = (f, html) => fs.writeFileSync(new URL(f, dir), html);

const webBody = shell('WHATSAPP', '', modes(['CHATS', 'CAMPAIGNS', 'VOICE QUOTES']), list(2) + thread(rami) + side(gauge(21.1, '21:06', 'tomorrow 12:58'), ramiPhotos));
out('01-web.html', page('web', 1600, 1000, webBody));

const film = (sel) => `<div class="film">${ramiPhotos.map((f, i) => shot(f, null, null, i === sel ? 'sel' : '')).join('')}</div>`;
out('02-web-photo.html', page('web', 1600, 1000, webBody + `<div class="over"><div class="ov-h">${avt('RM', 'ch')}<div><h2>You, to Rami Haddad</h2><p>Today 12:52</p></div><div class="r2"><span class="btn"><span>${svg('save')}</span><span>Save photo</span></span><span class="cls">${svg('x')}</span></div></div>
  <div class="fr" style="width:640px;height:716px"><img src="photos/aaf44e23.jpg" style="object-position:50% 40%"><i></i><i></i><i></i><i></i></div>
  <span class="nav" style="left:366px">${svg('back')}</span><span class="nav" style="right:366px">${svg('right')}</span>
  <div class="cap">I have these two. Four of each.</div>${film(1)}</div>`));

out('03-desktop.html', page('desk', 1600, 1034, '<div class="tb"><img src="logo.png"><span>Maalouf Auto Parts</span><i>—</i><i>▢</i><i>✕</i></div>'
  + shell('WHATSAPP', '', modes(['CHATS', 'CAMPAIGNS']), list(5) + thread(nassar) + side(gauge(1.2, '1:12', 'today 17:04', true), ['6763d2a7', '8812d294', 'ffa77e14', 'f6605587', 'a38599b3', '7974507f']))));

const bar = `<div class="st"><span>15:52</span><span><svg viewBox="0 0 18 12" fill="#fff"><rect x="0" y="8" width="3" height="4" rx=".7"/><rect x="5" y="5.500" width="3" height="6.500" rx=".7"/><rect x="10" y="3" width="3" height="9" rx=".7"/><rect x="15" y="0" width="3" height="12" rx=".7"/></svg><svg viewBox="0 0 26 12"><rect x=".5" y=".5" width="22" height="11" rx="3" fill="none" stroke="#fff" opacity=".5"/><rect x="2" y="2" width="16" height="8" rx="1.700" fill="#fff"/><rect x="24" y="4" width="1.800" height="4" rx=".9" fill="#fff" opacity=".6"/></svg></span></div>`;
const p1 = `<div class="ph">${bar}<div class="ph1"><img src="logo.png"><b class="chrome brushed">WHATSAPP</b></div>${modes(['CHATS', 'CAMPAIGNS'])}<div class="find2">${svg('search')}Name, phone or message</div>${kinds}<div class="list">${chats.map((c) => conv(c)).join('')}</div><i class="fade"></i><span class="btn red fab"><span>${svg('plus')}</span><span>New chat</span></span><i class="hb"></i></div>`;
const p2 = `<div class="ph">${bar}<div class="th">${svg('back', 'bk')}${avt('RH', 'ch')}<div><h2>Rami Haddad</h2><span class="mono">+961 3 884 219</span></div>${svg('user', 'inf')}</div>
  <div class="lft"><b>21:06</b> left to reply<span class="hr">${Array.from({ length: 24 }, (_, i) => `<i class="${i < 21 ? 'y' : ''}"></i>`).join('')}</span></div>
  <div class="ms">${photo(shot('c94451e9', 250, 152, 'z'), 'One of mine is cracked', '12:31')}${voice(7, '0:38', '12:32', { w: 166, bars: 38 })}${photo(shot('aaf44e23', 149, 150) + shot('a1d866cb', 149, 150), 'I have these two. Four of each.', '12:52', 'seen')}${text('بدي الأولى، قديش سعرها؟', '12:58')}${text('$480 for the four, with tyres', '13:02', 'seen')}</div>
  <div class="wr"><span class="add">${svg('cam')}</span><div class="fld"><div class="tx">Yes, we fit them here<i class="caret"></i></div></div><span class="btn red"><span>${svg('send')}</span></span></div><i class="hb"></i></div>`;
const p3 = `<div class="ph pv">${bar}<div class="ov-h">${avt('RM', 'ch')}<div><h2>You, to Rami Haddad</h2><p>Today 12:52</p></div><div class="r2"><span class="cls">${svg('save')}</span><span class="cls">${svg('x')}</span></div></div><div class="big"><img src="photos/aaf44e23.jpg" style="object-position:50% 40%"></div><div class="bt"><div class="cap">I have these two. Four of each.</div>${film(1)}</div><i class="hb"></i></div>`;
out('04-phone.html', page('trio', 1340, 920, p1 + p2 + p3));

// Close-ups: the same pages, enlarged.
const close = (f, src, w, h, x, y) => out(f, `<!doctype html><html><body style="margin:0;overflow:hidden;background:#050506"><iframe src="${src}" style="border:0;position:absolute;left:-${x}px;top:-${y}px;width:${w}px;height:${h}px"></iframe></body></html>`);
close('05-closeup-chat.html', '01-web.html', 1600, 1000, 500, 352);
