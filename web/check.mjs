import { createServer } from 'node:http';
import { readFileSync, statSync } from 'node:fs';
import { extname, resolve } from 'node:path';
import assert from 'node:assert/strict';
import { chromium } from 'playwright';
import axe from 'axe-core';

const root = resolve(process.argv[2]);
const origin = 'http://127.0.0.1:4173';
const mime = {'.html':'text/html','.js':'text/javascript','.wasm':'application/wasm','.css':'text/css','.svg':'image/svg+xml','.webmanifest':'application/manifest+json','.png':'image/png','.json':'application/json'};
let upgrade = false;
const download = Promise.withResolvers();
const started = Promise.withResolvers();
const server = createServer(async (req,res)=>{
  const url = new URL(req.url,origin);
  const file = resolve(root,'.'+url.pathname+(url.pathname.endsWith('/')?'index.html':''));
  if (!file.startsWith(root+'/') || !statSync(file,{throwIfNoEntry:false})?.isFile()) return res.writeHead(404).end();
  res.setHeader('Content-Type',mime[extname(file)] || 'application/octet-stream');
  if (upgrade && url.pathname === "/icon-512.png") { started.resolve(); await download.promise; }
  const bytes = readFileSync(file);
  res.end(upgrade && url.pathname==='/sw.js' ? bytes.toString().replace('VERSION="','VERSION="update-') : bytes);
});
await new Promise(done=>server.listen(4173,'127.0.0.1',done));
const browser = await chromium.launch({executablePath:process.env.CHROME_PATH});
try {
  for (const width of [390,412]) {
    const phone = await browser.newPage({viewport:{width,height:844},isMobile:true,hasTouch:true});
    await phone.goto(origin);
    await phone.getByRole('searchbox').fill('Singapore');
    await phone.locator('.list a').tap();
    await phone.getByText(/Scheduled panel/).tap();
    await phone.getByRole('heading',{name:/Scheduled panel/}).waitFor();
    assert(await phone.evaluate(()=>document.documentElement.scrollWidth<=innerWidth));
    await phone.addScriptTag({content:axe.source});
    assert.deepEqual(await phone.evaluate(async()=> (await window.axe.run()).violations.map(v=>v.id)),[]);
    // Keep browser storage, discard the document, then open a fresh tab offline.
    await phone.waitForFunction(()=>navigator.serviceWorker.controller !== null);
    const mobile = phone.context();
    const fresh = await mobile.newPage();
    await phone.goto('about:blank');
    await mobile.setOffline(true);
    assert((await fresh.goto(origin)).fromServiceWorker());
    await fresh.getByRole('searchbox').fill('Singapore');
    await fresh.locator('.list a').tap();
    await fresh.getByText(/Scheduled panel/).tap();
    await fresh.getByRole('heading',{name:/Scheduled panel/}).waitFor();
    await mobile.close();
  }
  console.log("Touch emulation passed");
  const context = await browser.newContext();
  const page = await context.newPage();
  page.setDefaultTimeout(20000);
  page.on('pageerror', error=>console.error(error));
  page.on('console', msg=>{ if(msg.type()==='error') console.error(msg.text().slice(0,400)); });
  const search = page.getByRole('searchbox');
  const count = async n=>page.waitForFunction(n=>document.querySelectorAll('.list li').length===n,n);
  const staticPage = await browser.newPage({javaScriptEnabled:false});
  await staticPage.goto(origin);
  assert.equal(await staticPage.locator('.list a').count(),13);
  await staticPage.close();
  await page.goto(origin);
  await search.waitFor();
  console.log('Cold load',await page.evaluate(()=>({
    readyMs:Math.round(performance.now()),firstPaint:performance.getEntriesByName('first-contentful-paint')[0]?.startTime,
    bytes:performance.getEntriesByType('resource').reduce((s,e)=>s+e.transferSize,0)
  })));
  for (const width of [320,390,412,1280]) {
    await page.setViewportSize({width,height:844});
    assert(await page.evaluate(()=>document.documentElement.scrollWidth<=innerWidth));
    await page.addScriptTag({content:axe.source});
    const failures=await page.evaluate(async()=> (await window.axe.run()).violations.map(v=>[v.id,v.nodes.map(n=>n.target)]));
    assert.deepEqual(failures,[]);
  }
  await search.fill('Bombay'); await count(4);
  await search.fill('missing'); await count(0);
  await page.getByRole('button',{name:'Reset'}).click(); await count(13);
  await page.getByLabel('Filter by material').selectOption('video-index'); await count(1);
  await page.locator('.list a').focus(); await page.keyboard.press('Enter');
  await page.waitForURL('**/congress/wzc-10/');
  const urls=[...readFileSync(root+'/sitemap.xml','utf8').matchAll(/<loc>(.*?)<\/loc>/g)].map(m=>m[1]);
  assert(urls.length>=20);
  for (const url of urls) {
    const path = new URL(url).pathname;
    await page.setViewportSize({width:320,height:740});
    const response=await page.goto(origin+path);
    assert.equal(response.status(),200);
    assert.equal(await page.locator('link[rel=canonical]').getAttribute('href'),url);
    assert.equal(await page.locator('h1').count(),1);
    assert(await page.evaluate(()=>document.documentElement.scrollWidth<=innerWidth));
  }
  await page.goto(origin);
  await search.waitFor();
  await page.waitForFunction(()=>navigator.serviceWorker.controller !== null);
  const manifest=JSON.parse(readFileSync(root+'/manifest.webmanifest'));
  assert.equal(manifest.display,'standalone');
  for(const icon of manifest.icons) assert.equal(readFileSync(root+icon.src).readUInt32BE(16),parseInt(icon.sizes));
  await context.setOffline(true);
  await page.reload();
  await search.waitFor();
  await page.getByText(/Offline ·/).waitFor();
  await search.fill('diaspora'); await count(1);
  await page.locator('.list a').click();
  await page.getByText(/Scheduled panel/).click();
  await page.getByRole('heading',{name:/Scheduled panel/}).waitFor();
  await context.setOffline(false);
  await page.locator('summary').click();
  const other = await context.newPage();
  const originalKeys = await page.evaluate(()=>caches.keys());
  assert.equal(originalKeys.length,1);
  upgrade=true;
  await page.locator('#update').click();
  await Promise.race([started.promise, new Promise((_,reject)=>setTimeout(()=>reject(Error("No update download")),15000).unref())]);
  await other.goto(origin+'/sources/');
  const citations = await other.locator('article a').allTextContents();
  assert.equal(new Set(citations).size,citations.length);
  await other.locator('summary').click();
  await other.waitForFunction(()=>document.querySelector('#update').onclick !== null);
  assert(await other.evaluate(async()=>Boolean((await navigator.serviceWorker.getRegistration()).installing)));
  download.resolve();
  await other.waitForFunction(()=>document.querySelector('#update').textContent==='Apply update');
  await context.setOffline(true);
  await other.getByText(/Offline ·/).waitFor();
  await context.setOffline(false);
  await other.getByText(/New version available/).waitFor();
  await Promise.all([other.waitForEvent('load'),page.waitForEvent('load'),page.getByText('Apply update').click()]);
  await page.waitForFunction(async()=> (await caches.keys()).some(k=>k.startsWith('wzc-public-update-')));
  await page.waitForLoadState();
  assert(await page.evaluate(async()=>{
    const keys = await caches.keys();
    const cache = await caches.open(keys[0]);
    return keys.length===1 && (await cache.keys()).every(r=>!r.url.includes('?')&&!/archive\/|api\/|auth\//.test(r.url));
  }));
  if (!await page.locator('#clear').isVisible()) await page.locator('summary').click();
  // Serve the original worker bytes again. Both clients must leave the newer cache.
  upgrade=false;
  await page.waitForFunction(()=>document.querySelector('#update').onclick !== null);
  await page.evaluate(async()=> (await navigator.serviceWorker.ready).update());
  await page.waitForFunction(()=>document.querySelector('#update').textContent==='Apply update');
  await Promise.all([other.waitForEvent('load'),page.waitForEvent('load'),page.getByText('Apply update').click()]);
  for (const client of [page,other]) {
    await client.waitForFunction(async key=>{
      const keys = await caches.keys();
      return keys.length===1 && keys[0]===key;
    },originalKeys[0]);
  }
  await context.setOffline(true);
  assert((await page.goto(origin)).fromServiceWorker());
  await search.fill('diaspora'); await count(1);
  await context.setOffline(false);
  if (!await page.locator('#clear').isVisible()) await page.locator('summary').click();
  await page.evaluate(()=>{
    const remove = caches.delete.bind(caches);
    caches.delete = async key => {
      caches.delete = remove;
      throw new Error('Simulated storage failure: '+key);
    };
  });
  await page.locator('#clear').click();
  await page.getByText(/Unable to clear/).waitFor();
  assert(await page.evaluate(()=>localStorage.getItem('wzc-disabled')===null));
  await page.locator('#clear').click();
  await page.waitForFunction(async()=> (await caches.keys()).length===0);
  await other.waitForFunction(()=>document.querySelector('#clear').disabled);
  await other.reload();
  await other.waitForFunction(()=>document.querySelector('#clear').disabled);
  assert(await other.evaluate(async()=>!(await navigator.serviceWorker.getRegistration()) && (await caches.keys()).length===0));
  console.log('Passed',urls.length,'routes, four widths, axe, keyboard, search, manifest, offline, update and clear');
} finally {
  download.resolve();
  await browser.close();
  server.close();
}
