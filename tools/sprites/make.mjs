// Renders tools/sprites/draw.js in headless Chrome and saves PNGs into the Unity project.
import { readFileSync, writeFileSync, mkdirSync } from 'node:fs';
import { createRequire } from 'node:module';
const { chromium } = createRequire(import.meta.url)(process.env.PLAYWRIGHT || 'playwright');
const root = new URL('../../', import.meta.url), dir = new URL('unity/Assets/Resources/Sprites/', root), top = new URL('art/topdown/', root); for (const d of [dir, top]) mkdirSync(d, { recursive: true });
// the game shows these as 3D models now; the drawings are kept for posters and posts
const flat = /^(traffic_|tree_|umbrella_|landmark_|boda_|boat$|officer$|cone$|police_car$|finish$|buildings$|ground$|asphalt$|water$|dust$|spark$|skid$)/;
const font = readFileSync(new URL('tools/sprites/bungee.woff2', root)).toString('base64');
const b = await chromium.launch(), p = await b.newPage({ viewport: { width: 1500, height: 1500 } });
p.on('pageerror', e => { console.error(e); process.exit(1); });
await p.setContent(`<style>@font-face{font-family:Bungee;src:url(data:font/woff2;base64,${font})}</style><p style="font-family:Bungee">x`);
await p.evaluate(() => document.fonts.load('20px Bungee'));
await p.addScriptTag({ content: readFileSync(new URL('draw.js', import.meta.url), 'utf8') + ';window.OUT=OUT' });
const all = await p.evaluate(() => Object.fromEntries(Object.entries(OUT).map(([k, c]) => [k, c.toDataURL()])));
for (const [k, u] of Object.entries(all)) writeFileSync(new URL(k + '.png', flat.test(k) ? top : dir), Buffer.from(u.split(',')[1], 'base64'));
console.log(Object.keys(all).length, 'sprites');
if (process.argv[2]) { // contact sheet
  await p.evaluate(() => { document.body.innerHTML = ''; document.body.style.cssText = 'margin:0;padding:16px;background:#77757f;display:flex;flex-wrap:wrap;gap:14px;align-items:center;font:14px sans-serif;color:#fff'; for (const [k, c] of Object.entries(OUT)) { const d = document.createElement('div'), s = Math.min(1, 330 / c.height, 700 / c.width); c.style.width = c.width * s + 'px'; d.append(c, document.createElement('br'), k); document.body.append(d); } });
  await p.screenshot({ path: process.argv[2], fullPage: true });
}
await b.close();
