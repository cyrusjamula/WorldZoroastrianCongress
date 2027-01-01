import { readFileSync, writeFileSync, mkdirSync, cpSync, existsSync } from 'node:fs';
import { resolve } from 'node:path';

const root = resolve(process.argv[2]);
const origin = new URL(process.argv[3]);
if (origin.href !== origin.origin + '/' || !['http:', 'https:'].includes(origin.protocol)) throw Error('Specify a site origin');
const data = JSON.parse(readFileSync(new URL('../archive/public.v1.json', import.meta.url)));
const write = (path, text) => writeFileSync(resolve(root, path), text);
const esc = value => String(value).replaceAll('&','&amp;').replaceAll('<','&lt;').replaceAll('"','&quot;');
const slug = id => {
  if (!/^[a-z0-9-]+$/.test(id)) throw Error('Unsafe record ID');
  return id;
};
const route = (kind,id) => slug(kind)+'/'+slug(id)+'/';
const citation = s => {
  if (new URL(s.Url).protocol !== 'https:') throw Error('Expected HTTPS');
  const name = new Map([["singapore-host","Congress homepage"],["singapore-program","Programme schedule"],["fezana-history","Historical retrospective"],["gczt-list","Congress chronology"],["mumbai-videos","Session video index"]]).get(s.Id) ?? s.Id;
  return `<a href="${esc(s.Url)}" rel="noreferrer">${esc(s.Publisher)} · ${esc(name)} ↗</a> · Checked ${esc(s.CheckedOn)}`;
};
const correction = c => '<p>Correction · '+esc(c.Date)+' · '+esc(c.Note)+' '+citation(c.Citation)+'</p>';
const urls = new Set();
cpSync(new URL('./assets/',import.meta.url), root, {recursive:true});
if (!existsSync(root+'/_framework/blazor.webassembly.js')) throw Error('Publish Blazor first');
function page(path,title,content) {
  const url = new URL(path,origin).href;
  if (urls.has(url)) throw Error('Duplicate route');
  urls.add(url);
  mkdirSync(resolve(root,path),{recursive:true});
  write(path+'index.html',`<!doctype html>
<html lang="en"><head><meta charset="utf-8"><base href="/">
<meta name="viewport" content="width=device-width,initial-scale=1">
<title>${esc(title)} · WZC Archive</title>
<meta name="description" content="${esc(title)} — Explore World Zoroastrian Congress records, programmes and sources.">
<meta name="theme-color" content="#173e3b"><link rel="canonical" href="${esc(url)}">
<link rel="stylesheet" href="site.css"><link rel="manifest" href="manifest.webmanifest">
<link rel="icon" href="icon.svg"><link rel="apple-touch-icon" href="icon-192.png"></head>
<body><a class="skip" href="${path}#main">Skip to content</a>
<header><a href="/" class="brand"><img alt="" width="44" height="44" src="icon.svg">WZC Archive</a>
<nav><a href="/#main">Congresses</a><a href="sources/">Sources</a></nav></header>
<div id="notice" role="status"></div>
<main id="main">${content}</main>
<footer><p>Independent community archive · <a href="https://github.com/cyrusjamula/WorldZoroastrianCongress/issues/new">Send feedback on GitHub ↗</a></p>
<details><summary>Offline access</summary><p>Install from your browser menu or use Share → Add to Home Screen on iPhone. Saved pages reflect the last downloaded edition.</p>
<p id="cache" role="status"></p><button id="update">Check for updates</button> <button id="clear">Clear offline data</button></details></footer>
<script src="client.js"></script>${path?'':'<script src="_framework/blazor.webassembly.js"></script>'}</body></html>`);
}
const list = data.toReversed().map(e=>`<li><a href="${route('congress',e.Id)}"><strong>${e.Year}</strong> ${esc(e.City)} <small>Edition ${e.Edition}</small><span aria-hidden="true">↗</span></a></li>`).join('');
page('', 'World Zoroastrian Congress', `<section class="hero"><div><p class="label">Digital archive &nbsp; / &nbsp; 1960 – 2026</p><h1>World Zoroastrian<br>Congress</h1><p>Explore ${data.length} congresses through programmes, session links and historical sources.</p></div></section>
<h2>Browse congresses</h2><div id="catalogue"><p role="status">Loading search… All editions are available below.</p><ol class="list">${list}</ol></div>`);
const sources = new Map();
for (const e of data) {
  const path = route('congress',e.Id);
  const name = e.City+' · '+e.Year;
  const records = [...e.Resources,...e.Details];
  const heading = r => r.Text ?? ({program:'Programme','video-index':'Session video index'}[r.Kind] ?? r.Kind);
  const link = r => `<li><small>${esc(r.Kind)}</small> <a href="${route(r.Kind,r.Id)}">${esc(heading(r))}</a></li>`;
  page(path,name,`<a href="/">← All congresses</a><article><p class="label">Congress ${e.Edition}</p><h1>${esc(name)}</h1>
  <h2>Archive records</h2>${records.length?'<ul>'+records.map(link).join('')+'</ul>':'<p>No programme or session links have been verified for this edition yet.</p>'}
  <h2>Historical sources</h2>${e.Citations.map(s=>'<p>'+citation(s)+'</p>').join('')}
  ${e.Corrections.map(correction).join('')}</article>`);
  for (const s of [...e.Citations,...records.map(r=>r.Citation),...e.Corrections.map(c=>c.Citation)]) sources.set(s.Id,s);
  for (const r of records) {
    const related=records.filter(x=>x.ParentId===r.Id || x.Id===r.ParentId);
    page(route(r.Kind,r.Id),heading(r)+' · '+name,`<a href="${path}">← ${esc(name)}</a><article><p class="label">${esc(r.Kind)} · ${esc(r.Evidence??'External resource')}</p>
    <h1>${esc(heading(r))}</h1><h2>Source</h2><p>${citation(r.Citation)}</p>
    ${e.Corrections.filter(c=>c.TargetId===r.Id).map(correction).join('')}
    ${related.length?'<h2>Related records</h2><ul>'+related.map(link).join('')+'</ul>':''}</article>`);
  }
}
page('sources/','Sources',`<a href="/">← All congresses</a><article><h1>Sources</h1><p>Years mark the start of each congress. Programme listings describe scheduled events. They do not confirm attendance or recording availability. Linked material belongs to its rights holders.</p>${[...sources.values()].map(s=>'<p>'+citation(s)+'</p>').join('')}</article>`);
write('sitemap.xml','<urlset xmlns="http://www.sitemaps.org/schemas/sitemap/0.9">'+[...urls].map(url=>'<url><loc>'+esc(url)+'</loc></url>').join('')+'</urlset>');
write('robots.txt','User-agent: *\nAllow: /\nSitemap: '+origin+'sitemap.xml\n');
const rays = Array.from({length:72},(_,i)=>`<path transform="rotate(${i*5})" d="M0 106V${i%2?139:158}"/>`).join('');
write('sun.svg',`<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 370 360">
<g transform="translate(185 180)" stroke="#eab574" fill="none">
${rays}<circle r="164"/><circle r="170"/><circle r="102"/><circle r="96"/>
<g stroke-width="2"><path d="M0 20Q-55 6 -28 -36Q-28 -18 -18 -19Q0 -44 -7 -71Q21 -51 15 -25Q27 -26 29 -40Q53 6 0 20Z" fill="#e89154"/>
<path fill="#ffdf92" d="M0 19Q-22 9 0 -29Q22 9 0 19Z"/>
<path d="M-49 25H49L37 36H-37ZM-30 41H30L20 50H-20ZM-18 55H18L31 67H-31Z"/></g></g></svg>`);

import { chromium } from 'playwright';
import { createHash } from 'node:crypto';
import { readdirSync } from 'node:fs';
const browser = await chromium.launch({executablePath:process.env.CHROME_PATH});
try {
  const image = await browser.newPage();
  for (const size of [192,512]) {
    await image.setViewportSize({width:size,height:size});
    await image.setContent('<style>body{margin:0;background:#173e3b}</style>'+readFileSync(root+'/icon.svg','utf8'));
    write('icon-'+size+'.png', await image.screenshot());
  }
} finally { await browser.close(); }

const files = [...urls].map(url=>new URL(url).pathname)
  .concat(['/site.css','/client.js','/icon.svg','/sun.svg','/icon-192.png','/icon-512.png','/manifest.webmanifest'])
  .concat(readdirSync(root+'/_framework').filter(f=>/\.(js|wasm|dat|json|mjs)$/.test(f)).sort().map(f=>'/_framework/'+f));
const worker = readFileSync(new URL('./worker.js',import.meta.url),'utf8');
const hash = createHash('sha256').update(worker);
for (const path of files) hash.update(path).update(readFileSync(root+path+(path.endsWith('/')?'index.html':'')));
write('sw.js', 'const FILES='+JSON.stringify(files)+', VERSION="'+hash.digest('hex')+'";\n'+worker);
