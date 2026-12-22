// Draws every sprite in the game. Vehicles point UP, 64 px = 1 game metre.
// Edit here and run `npm run sprites`, or just paint over the PNGs in unity/Assets/Resources/Sprites.
const S = 64, OUT = {};
const INK = '#1b1a22';
function sprite(name, w, h, fn, k = S) {
  const c = document.createElement('canvas'); c.width = Math.round(w * k); c.height = Math.round(h * k);
  const g = c.getContext('2d'); g.scale(k, k); g.translate(w / 2, h / 2); g.lineJoin = g.lineCap = 'round'; fn(g, w, h); OUT[name] = c;
}
const rr = (g, x, y, w, h, r) => { g.beginPath(); g.roundRect(x, y, w, h, r); };
const fill = (g, c) => { g.fillStyle = c; g.fill(); }, line = (g, c, w) => { g.strokeStyle = c; g.lineWidth = w; g.stroke(); };
const box = (g, x, y, w, h, r, c, o = INK, lw = 0.06) => { rr(g, x, y, w, h, r); fill(g, c); if (o) line(g, o, lw); };
const lin = (g, x0, y0, x1, y1, ...s) => { const q = g.createLinearGradient(x0, y0, x1, y1); s.forEach((c, i) => q.addColorStop(i / (s.length - 1), c)); return q; };
const rad = (g, x, y, r, ...s) => { const q = g.createRadialGradient(x - r * 0.35, y - r * 0.35, 0, x, y, r); s.forEach((c, i) => q.addColorStop(i / (s.length - 1), c)); return q; };
const ell = (g, x, y, a, b, c, o) => { g.beginPath(); g.ellipse(x, y, a, b, 0, 0, 7); fill(g, c); if (o) line(g, o, 0.05); };
const poly = (g, p, c, o, lw = 0.05) => { g.beginPath(); p.forEach(q => g.lineTo(...q)); g.closePath(); fill(g, c); if (o) line(g, o, lw); };
let sd = 7; const rnd = () => (sd = (sd * 16807) % 2147483647) / 2147483647;
const GLASS = g => lin(g, -1, -1, 1, 1, '#4b6c80', '#16242f');
const lamps = (g, w, y0, y1) => { for (const s of [-1, 1]) { ell(g, s * w, y0, 0.2, 0.12, '#fff6cf', INK); box(g, s * w - 0.18, y1 - 0.07, 0.36, 0.14, 0.05, '#e3322b'); } };
const mirrors = (g, w, y, c) => { for (const s of [-1, 1]) box(g, s * w - 0.13, y, 0.26, 0.17, 0.07, c); };

// ---------- player vehicles ----------
function daladala(name, base, band, band2, text) {
  sprite(name, 3, 7, g => {
    const w = 1.14, t = -3.1, b = 3.1;
    mirrors(g, w + 0.14, t + 0.62, INK);
    box(g, -w, t, 2 * w, b - t, [0.55, 0.55, 0.28, 0.28], lin(g, -w, 0, w, 0, '#fff', base, base, '#b9b4a8'));
    g.save(); rr(g, -w, t, 2 * w, b - t, [0.55, 0.55, 0.28, 0.28]); g.clip();
    for (const s of [-1, 1]) { g.fillStyle = band; g.fillRect(s > 0 ? w - 0.27 : -w, t, 0.27, 7); g.fillStyle = band2; g.fillRect(s > 0 ? w - 0.36 : -w + 0.27, t, 0.09, 7); }
    poly(g, [[-w, t], [w, t], [w, t + 0.42], [0, t + 0.2], [-w, t + 0.42]], band); g.restore();
    poly(g, [[-0.95, t + 0.5], [0, t + 0.34], [0.95, t + 0.5], [0.84, t + 1.08], [-0.84, t + 1.08]], GLASS(g), INK);
    poly(g, [[-0.7, t + 0.53], [-0.3, t + 0.46], [-0.5, t + 1.0], [-0.74, t + 1.0]], 'rgba(255,255,255,.35)');
    box(g, -0.8, t + 1.2, 1.6, 0.56, 0.1, band2); g.fillStyle = INK; g.font = '0.4px Bungee'; g.textAlign = 'center'; g.textBaseline = 'middle'; g.fillText(text, 0, t + 1.5, 1.45);
    for (let y = -1.05; y < 2.3; y += 0.42) { g.beginPath(); g.moveTo(-0.72, y); g.lineTo(0.72, y); line(g, 'rgba(60,55,50,.16)', 0.1); g.beginPath(); g.moveTo(-0.72, y - 0.05); g.lineTo(0.72, y - 0.05); line(g, 'rgba(255,255,255,.7)', 0.04); }
    box(g, -0.42, -0.35, 0.84, 0.8, 0.12, lin(g, 0, -0.35, 0, 0.45, '#fff', '#cfcabd'));
    // bags and a jerrycan tied on the roof
    box(g, -0.62, 1.15, 0.6, 0.72, 0.16, '#3f7fbf'); box(g, 0.05, 1.05, 0.56, 0.5, 0.1, '#c98b3c'); box(g, 0.12, 1.66, 0.4, 0.42, 0.08, '#ffd23f');
    g.beginPath(); g.moveTo(-0.75, 1.0); g.lineTo(0.72, 2.0); g.moveTo(0.72, 1.0); g.lineTo(-0.75, 2.0); line(g, 'rgba(27,26,34,.6)', 0.035);
    box(g, -0.8, b - 0.42, 1.6, 0.24, 0.08, GLASS(g)); lamps(g, 0.85, t + 0.2, b - 0.03);
  });
}
daladala('daladala', '#f7f2e6', '#e8452c', '#ffc52e', 'MBAGALA');
daladala('traffic_daladala', '#f3efe6', '#2577b8', '#8fd3ef', 'TEMEKE');

function bajaji(name, body, dark, roof, roofD) {
  sprite(name, 2.2, 3.6, g => {
    box(g, -0.12, -1.6, 0.24, 0.5, 0.1, '#26252c');
    for (const s of [-1, 1]) box(g, s * 0.72 - 0.12, 0.62, 0.24, 0.6, 0.09, '#26252c');
    mirrors(g, 0.62, -0.78, INK);
    g.beginPath(); g.moveTo(0, -1.5); g.bezierCurveTo(0.42, -1.5, 0.55, -1.1, 0.7, -0.5); g.lineTo(0.76, 1.2); g.quadraticCurveTo(0.74, 1.46, 0.5, 1.46); g.lineTo(-0.5, 1.46); g.quadraticCurveTo(-0.74, 1.46, -0.76, 1.2); g.lineTo(-0.7, -0.5); g.bezierCurveTo(-0.55, -1.1, -0.42, -1.5, 0, -1.5); g.closePath();
    fill(g, lin(g, -0.7, 0, 0.7, 0, body, body, dark)); line(g, INK, 0.06);
    ell(g, 0, -1.3, 0.14, 0.1, '#fff6cf', INK);
    poly(g, [[-0.42, -0.98], [0, -1.08], [0.42, -0.98], [0.54, -0.6], [-0.54, -0.6]], GLASS(g), INK);
    box(g, -0.64, -0.62, 1.28, 1.86, 0.2, lin(g, -0.6, -0.6, 0.6, 1.2, roof, roof, roofD));
    for (const y of [-0.2, 0.25, 0.7]) { g.beginPath(); g.moveTo(-0.6, y); g.lineTo(0.6, y); line(g, 'rgba(27,26,34,.28)', 0.05); g.beginPath(); g.moveTo(-0.55, y - 0.06); g.lineTo(0.55, y - 0.06); line(g, 'rgba(255,255,255,.4)', 0.04); }
    for (const s of [-1, 1]) box(g, s * 0.58 - 0.09, 1.38, 0.18, 0.1, 0.03, '#e3322b');
  });
}
bajaji('bajaji', '#1f9d6b', '#0f5d40', '#ffc52e', '#dd9410');
bajaji('traffic_bajaji', '#2a6fd1', '#1a3f80', '#31333d', '#1d1e26');

function boda(name, bike, shirt, vest, helmet, lean) {
  sprite(name, 1.8, 3, g => {
    box(g, -0.09, -1.36, 0.18, 0.72, 0.08, '#26252c'); box(g, -0.11, 0.5, 0.22, 0.78, 0.09, '#26252c');
    box(g, -0.13, -0.98, 0.26, 0.4, 0.1, bike); ell(g, 0, -1.02, 0.13, 0.1, '#fff6cf', INK);
    g.beginPath(); g.moveTo(-0.52, -0.62); g.quadraticCurveTo(0, -0.86, 0.52, -0.62); line(g, INK, 0.1);
    for (const s of [-1, 1]) { ell(g, s * 0.5, -0.8, 0.1, 0.07, '#9fb4bf', INK); }
    box(g, -0.21, -0.58, 0.42, 0.62, 0.16, lin(g, -0.2, 0, 0.2, 0, bike, bike, INK));
    box(g, -0.19, 0, 0.38, 1.0, 0.14, '#34323c'); box(g, -0.11, 1.0, 0.22, 0.1, 0.03, '#e3322b');
    const x = lean * 0.24;
    for (const s of [-1, 1]) { // legs, arms
      g.beginPath(); g.moveTo(x * 0.6 + s * 0.17, 0.35); g.lineTo(s * 0.36 + x * 0.3, -0.05); line(g, INK, 0.28); line(g, '#3a4d78', 0.2);
      g.beginPath(); g.moveTo(x + s * 0.34, 0.02); g.quadraticCurveTo(x * 0.6 + s * 0.6, -0.3, s * 0.45, -0.6); line(g, INK, 0.24); line(g, shirt, 0.16); ell(g, s * 0.45, -0.62, 0.09, 0.09, '#5d3a26', INK);
    }
    g.save(); g.translate(x, 0.12); g.rotate(lean * 0.12);
    box(g, -0.42, -0.2, 0.84, 0.5, 0.22, vest); g.fillStyle = '#f4f4e8'; g.fillRect(-0.26, -0.18, 0.09, 0.46); g.fillRect(0.17, -0.18, 0.09, 0.46);
    ell(g, 0, -0.05, 0.27, 0.3, rad(g, 0, -0.05, 0.32, '#fff', helmet, helmet), INK); g.beginPath(); g.ellipse(0, -0.1, 0.2, 0.2, 0, 3.6, 5.8); line(g, '#1a2530', 0.1);
    g.restore();
  });
}
for (const [s, l] of [['', 0], ['_l', -1], ['_r', 1]]) boda('boda' + s, '#e8452c', '#24506e', '#ff8a1f', '#ffc52e', l);
boda('traffic_boda', '#2a6fd1', '#7b2f4a', '#b6d334', '#e9ecef', 0);

// ---------- traffic ----------
function car(name, col, dark, o = {}) {
  sprite(name, 2.6, 5, g => {
    const w = 0.9, t = -2.1, b = 2.1; mirrors(g, w + 0.06, -0.86, col);
    box(g, -w, t, 2 * w, b - t, [0.6, 0.6, 0.42, 0.42], lin(g, -w, 0, w, 0, '#fff', col, col, dark));
    g.beginPath(); g.moveTo(-0.55, t + 0.25); g.lineTo(-0.62, -0.95); g.moveTo(0.55, t + 0.25); g.lineTo(0.62, -0.95); line(g, 'rgba(0,0,0,.18)', 0.05);
    poly(g, [[-0.7, -0.98], [0, -1.14], [0.7, -0.98], [0.62, -0.42], [-0.62, -0.42]], GLASS(g), INK); poly(g, [[-0.5, -0.96], [-0.2, -1.02], [-0.36, -0.5], [-0.54, -0.5]], 'rgba(255,255,255,.35)');
    const e = o.hatch ? 1.42 : 0.98;
    for (const s of [-1, 1]) poly(g, [[s * 0.78, -0.8], [s * 0.66, -0.36], [s * 0.66, e - 0.1], [s * 0.78, e + 0.2]], '#22313b');
    box(g, -0.64, -0.42, 1.28, e + 0.42, 0.14, lin(g, -0.6, -0.4, 0.6, e, '#fff', col, dark), null);
    poly(g, [[-0.6, e], [0.6, e], [0.7, e + 0.36], [-0.7, e + 0.36]], GLASS(g), INK);
    if (o.taxi) { g.fillStyle = '#2a8f4c'; g.fillRect(-w + 0.03, -0.1, 0.13, 1); g.fillRect(w - 0.16, -0.1, 0.13, 1); box(g, -0.34, -0.1, 0.68, 0.3, 0.07, '#ffd23f'); g.fillStyle = INK; g.font = '0.22px Bungee'; g.textAlign = 'center'; g.fillText('TAXI', 0, 0.13); }
    lamps(g, 0.62, t + 0.17, b - 0.04);
  });
}
car('traffic_car_white', '#eceae4', '#a9a69c', { hatch: 1 }); car('traffic_car_silver', '#9fb0ba', '#5e6d77'); car('traffic_car_red', '#c23a34', '#6f1b1b', { hatch: 1 }); car('traffic_car_blue', '#33659b', '#1c3a5e'); car('traffic_taxi', '#f4f1ea', '#b4b0a5', { taxi: 1 });
sprite('traffic_truck', 3, 9, g => {
  box(g, -1.1, -4.2, 2.2, 1.9, [0.4, 0.4, 0.15, 0.15], lin(g, -1, 0, 1, 0, '#ffb24a', '#e07b18', '#9c4d0a')); mirrors(g, 1.24, -3.7, INK);
  poly(g, [[-0.92, -3.82], [0.92, -3.82], [0.8, -3.3], [-0.8, -3.3]], GLASS(g), INK); box(g, -0.8, -3.2, 1.6, 0.7, 0.1, '#ef9430', null);
  box(g, -1.2, -2.2, 2.4, 6.4, 0.12, '#5b4636'); box(g, -1.04, -2.04, 2.08, 6.08, 0.1, '#c9a26a', null);
  for (let i = 0; i < 46; i++) { const x = -0.85 + rnd() * 1.7, y = -1.85 + rnd() * 5.7; ell(g, x, y, 0.16 + rnd() * 0.2, 0.14 + rnd() * 0.16, ['#d9b57c', '#b98d52', '#e4c48f'][i % 3]); }
  for (const y of [-0.3, 1.6]) { g.beginPath(); g.moveTo(-1.2, y); g.lineTo(1.2, y); line(g, '#3c2e23', 0.12); } lamps(g, 0.82, -4.1, 4.17);
});
sprite('traffic_brt', 3.2, 12.6, g => { // articulated rapid-transit bus
  for (const [t, b, f] of [[-6, 0.6, 1], [1.2, 6, 0]]) {
    box(g, -1.22, t, 2.44, b - t, f ? [0.4, 0.4, 0.12, 0.12] : [0.12, 0.12, 0.35, 0.35], lin(g, -1.2, 0, 1.2, 0, '#7fd0f5', '#1b86c9', '#1b86c9', '#0e4f82'));
    box(g, -0.92, t + (f ? 1.1 : 0.35), 1.84, b - t - (f ? 1.5 : 0.8), 0.15, '#eef5f8', null);
    for (let y = t + (f ? 1.6 : 0.8); y < b - 1.4; y += 2) box(g, -0.55, y, 1.1, 1.1, 0.12, lin(g, 0, y, 0, y + 1.1, '#fff', '#b9c9d2'));
  }
  box(g, -1.05, 0.55, 2.1, 0.7, 0.05, '#2d2f38'); for (const y of [0.72, 0.9, 1.08]) { g.beginPath(); g.moveTo(-1, y); g.lineTo(1, y); line(g, '#565a68', 0.05); }
  poly(g, [[-1.02, -5.72], [1.02, -5.72], [0.92, -5.15], [-0.92, -5.15]], GLASS(g), INK); lamps(g, 0.9, -5.9, 5.97);
});

// ---------- scenery ----------
sprite('tree_mango', 5, 5, g => {
  for (const [n, r, cs] of [[13, 1.55, ['#1f5a34', '#235f36']], [12, 1.2, ['#2f7a3f', '#2a7040']], [10, 0.75, ['#4b9a48', '#58a64e']], [7, 0.45, ['#7dbf5a']]])
    for (let i = 0; i < n; i++) { const a = i / n * 6.28 + rnd(), q = r * (0.75 + rnd() * 0.35), s = 0.45 + rnd() * 0.3; ell(g, Math.cos(a) * q - (1.55 - r) * 0.25, Math.sin(a) * q - (1.55 - r) * 0.25, s, s * 0.9, cs[i % cs.length]); }
  for (let i = 0; i < 16; i++) { const a = rnd() * 6.28, q = rnd() * 1.6; ell(g, Math.cos(a) * q, Math.sin(a) * q, 0.09, 0.11, '#f3a62b'); }
});
sprite('tree_palm', 5, 5, g => {
  for (let i = 0; i < 11; i++) { g.save(); g.rotate(i / 11 * 6.283 + rnd() * 0.25); const L = 1.9 + rnd() * 0.4, c = i % 2 ? '#3f8f45' : '#2f7a42';
    for (let k = 1; k < 13; k++) { const x = L * k / 13, s = 0.42 * Math.sin(Math.PI * (0.15 + 0.8 * k / 13)), y = x * x * 0.07; for (const d of [-1, 1]) { g.beginPath(); g.moveTo(x, y); g.lineTo(x + 0.25, y + d * s); line(g, d < 0 ? c : '#256338', 0.11); } }
    g.beginPath(); g.moveTo(0, 0); g.quadraticCurveTo(L * 0.5, 0.02, L, L * L * 0.07); line(g, '#8fc25e', 0.07); g.restore(); }
  for (let i = 0; i < 5; i++) ell(g, Math.cos(i * 1.26) * 0.2, Math.sin(i * 1.26) * 0.2, 0.15, 0.15, rad(g, 0, 0, 0.3, '#c58a43', '#6b4420'), '#3e2812');
});
for (const [n, a, b] of [['umbrella_red', '#e8452c', '#fff4dd'], ['umbrella_blue', '#1b86c9', '#ffd23f']]) sprite(n, 3, 3, g => { for (let i = 0; i < 8; i++) { const p = i * Math.PI / 4, q = p + Math.PI / 4; g.beginPath(); g.moveTo(0, 0); g.lineTo(Math.cos(p) * 1.35, Math.sin(p) * 1.35); g.quadraticCurveTo(Math.cos(p + 0.39) * 1.22, Math.sin(p + 0.39) * 1.22, Math.cos(q) * 1.35, Math.sin(q) * 1.35); g.closePath(); fill(g, i % 2 ? a : b); line(g, INK, 0.05); } ell(g, 0, 0, 0.1, 0.1, INK); });
sprite('boat', 3, 8, g => { g.beginPath(); g.moveTo(0, -3.8); g.quadraticCurveTo(1.35, -1.5, 1.1, 2.6); g.quadraticCurveTo(0.8, 3.6, 0, 3.6); g.quadraticCurveTo(-0.8, 3.6, -1.1, 2.6); g.quadraticCurveTo(-1.35, -1.5, 0, -3.8); fill(g, '#f4efe2'); line(g, '#1f6f8b', 0.18); g.save(); g.scale(0.76, 0.84); g.fill(); g.restore(); g.save(); g.scale(0.74, 0.84); fill(g, '#a8703f'); g.restore(); for (const y of [-1.6, -0.2, 1.2, 2.3]) box(g, -0.8, y, 1.6, 0.26, 0.05, '#d59d62'); });

sprite('officer', 2, 2, g => { // traffic police: white uniform, arm out
  g.beginPath(); g.moveTo(-0.3, 0.05); g.lineTo(-0.8, -0.3); line(g, INK, 0.32); line(g, '#fff', 0.22); ell(g, -0.84, -0.34, 0.13, 0.13, '#5d3a26', INK); g.beginPath(); g.moveTo(0.32, 0.05); g.lineTo(0.5, 0.35); line(g, INK, 0.32); line(g, '#fff', 0.22);
  box(g, -0.46, -0.24, 0.92, 0.5, 0.22, '#fff'); g.fillStyle = '#1b4fa0'; g.fillRect(-0.44, -0.05, 0.12, 0.14); g.fillRect(0.32, -0.05, 0.12, 0.14); ell(g, 0, 0, 0.3, 0.3, '#fff', INK); ell(g, 0, 0, 0.17, 0.17, '#e4e8ee'); g.beginPath(); g.arc(0, 0, 0.27, 3.9, 5.5); line(g, INK, 0.12);
});
sprite('police_car', 2.6, 5, g => { g.drawImage(OUT.traffic_car_white, -1.3, -2.5, 2.6, 5); g.fillStyle = '#1b4fa0'; g.fillRect(-0.86, -0.2, 0.2, 1.5); g.fillRect(0.66, -0.2, 0.2, 1.5); box(g, -0.62, -0.2, 1.24, 0.3, 0.08, '#e4e8ee'); box(g, -0.6, -0.18, 0.5, 0.26, 0.06, '#e3322b', null); box(g, 0.1, -0.18, 0.5, 0.26, 0.06, '#2472e8', null); g.fillStyle = '#1b4fa0'; g.font = '0.3px Bungee'; g.textAlign = 'center'; g.fillText('POLISI', 0, 0.75, 1.1); });
sprite('cone', 1, 1, g => { box(g, -0.36, -0.36, 0.72, 0.72, 0.1, '#e8602c'); ell(g, 0, 0, 0.26, 0.26, '#fff', INK); ell(g, 0, 0, 0.14, 0.14, '#e8602c'); });
sprite('sign_50', 3, 3, g => { ell(g, 0, 0, 1.4, 1.4, '#e3322b', INK); ell(g, 0, 0, 1.02, 1.02, '#fff'); g.fillStyle = INK; g.font = '1.1px Bungee'; g.textAlign = 'center'; g.textBaseline = 'middle'; g.fillText('50', 0, 0.08); });
sprite('sign_street', 4, 1.5, g => { box(g, -1.94, -0.62, 3.88, 1.24, 0.18, '#fff', INK, 0.05); box(g, -1.86, -0.5, 3.72, 1, 0.12, '#1c7a4d', null); });
sprite('landmark_askari', 6, 6, g => { // the bronze soldier on his white plinth
  ell(g, 0, 0, 2.9, 2.9, '#d9cba8', INK); ell(g, 0, 0, 2.5, 2.5, '#5a9a4c'); for (let i = 0; i < 12; i++) ell(g, Math.cos(i * 0.5236) * 2.1, Math.sin(i * 0.5236) * 2.1, 0.22, 0.22, i % 2 ? '#e8452c' : '#ffd23f'); box(g, -1.05, -1.25, 2.1, 2.5, 0.08, '#f4efe2'); box(g, -0.75, -0.95, 1.5, 1.9, 0.05, '#dcd4c0');
  g.beginPath(); g.moveTo(-0.2, 0.55); g.lineTo(0.28, -1.5); line(g, INK, 0.2); line(g, '#4a3a2a', 0.11); box(g, -0.42, -0.22, 0.84, 0.5, 0.2, '#8a6a3c'); g.beginPath(); g.moveTo(-0.32, 0); g.lineTo(-0.02, -0.55); g.moveTo(0.34, 0); g.lineTo(0.2, -0.8); line(g, INK, 0.26); line(g, '#9c7a48', 0.17); ell(g, 0, 0, 0.24, 0.26, '#a98550', INK);
});
sprite('landmark_clocktower', 5, 5, g => { ell(g, 0, 0, 2.4, 2.4, '#d9cba8', INK); box(g, -1.15, -1.15, 2.3, 2.3, 0.1, '#f4efe2'); for (const a of [0, 1, 2, 3]) { g.save(); g.rotate(a * Math.PI / 2); ell(g, 0, -1.12, 0.42, 0.2, '#fff', INK); g.restore(); } poly(g, [[-0.85, -0.85], [0.85, -0.85], [0, 0]], '#e06a48', INK); poly(g, [[0.85, -0.85], [0.85, 0.85], [0, 0]], '#c2502f', INK); poly(g, [[0.85, 0.85], [-0.85, 0.85], [0, 0]], '#9c3b20', INK); poly(g, [[-0.85, 0.85], [-0.85, -0.85], [0, 0]], '#cf5c3a', INK); ell(g, 0, 0, 0.13, 0.13, '#ffd23f', INK); });
sprite('pothole', 3, 3, g => { const blob = (r, c, o) => { g.beginPath(); for (let i = 0; i < 12; i++) { const a = i * 0.5236, q = r * (0.84 + 0.16 * Math.sin(i * 2.4 + 1)); g.lineTo(Math.cos(a) * q, Math.sin(a) * q); } g.closePath(); fill(g, c); if (o) line(g, o, 0.08); }; blob(1.42, '#8d7355'); blob(1.2, '#3a3029', '#241d18'); g.save(); g.translate(0.08, 0.1); blob(0.82, '#6e5a45'); g.translate(0.02, 0.06); blob(0.55, '#7d9aa3'); g.restore(); });

// ---------- effects ----------
sprite('shadow', 2, 2, g => { g.filter = 'blur(7px)'; rr(g, -0.7, -0.7, 1.4, 1.4, 0.3); fill(g, 'rgba(20,14,30,.55)'); });
sprite('dust', 2, 2, g => { g.filter = 'blur(6px)'; for (let i = 0; i < 9; i++) ell(g, Math.cos(i) * 0.35, Math.sin(i * 1.7) * 0.35, 0.36, 0.33, 'rgba(255,255,255,.4)'); });
sprite('spark', 1, 1, g => { g.beginPath(); for (let i = 0; i < 16; i++) { const r = i % 2 ? 0.13 : 0.46; g.lineTo(Math.cos(i * 0.3927) * r, Math.sin(i * 0.3927) * r); } fill(g, '#fff3b0'); line(g, '#ff9d1f', 0.05); });
sprite('skid', 0.5, 0.5, g => { g.fillStyle = 'rgba(20,18,24,.5)'; g.fillRect(-0.17, -0.25, 0.34, 0.5); });
sprite('finish', 12, 3, g => { for (let i = 0; i < 16; i++) for (let j = 0; j < 4; j++) { g.fillStyle = (i + j) % 2 ? '#fff' : INK; g.fillRect(-6 + i * 0.75, -1.5 + j * 0.75, 0.76, 0.76); } });

// ---------- textures: walls (top row) and roofs (bottom row), 8 columns; order = building style ----------
sprite('buildings', 32, 8, g => {
  const C = 4, at = (i, j, f) => { g.save(); g.beginPath(); g.rect(-16 + i * C, -4 + j * C, C, C); g.clip(); g.translate(-16 + i * C, -4 + j * C); f(); g.restore(); };
  const wall = (i, base, trim, win, rows, cols, bal) => at(i, 0, () => { g.fillStyle = base; g.fillRect(0, 0, C, C); for (let y = 0; y < rows; y++) { const h = C / rows; g.fillStyle = trim; g.fillRect(0, y * h + h * 0.86, C, h * 0.14); for (let x = 0; x < cols; x++) { const w = C / cols; g.fillStyle = win; g.fillRect(x * w + w * 0.2, y * h + h * 0.18, w * 0.6, h * 0.5); g.fillStyle = 'rgba(255,255,255,.22)'; g.fillRect(x * w + w * 0.2, y * h + h * 0.18, w * 0.6, h * 0.12); if (bal) { g.fillStyle = trim; g.fillRect(x * w + w * 0.12, y * h + h * 0.6, w * 0.76, h * 0.16); } } } });
  wall(0, '#efe2c6', '#d6bf94', '#3c5666', 5, 5, 1); wall(1, '#8fc4c6', '#e9f3ef', '#1f4a5c', 6, 6, 0); wall(2, '#e2a27c', '#f7dcc4', '#4b3c48', 5, 5, 1); wall(3, '#dfe4e4', '#aebcc2', '#2d6b8c', 7, 4, 0);
  at(4, 0, () => { const c = ['#e8c98d', '#5fb3b0', '#e58a6b', '#e9e2d0']; c.forEach((q, k) => { g.fillStyle = q; g.fillRect(k, 0, 1, C); g.fillStyle = 'rgba(0,0,0,.18)'; g.fillRect(k, 3.2, 1, 0.8); g.fillStyle = '#3f3a40'; g.fillRect(k + 0.25, 1.4, 0.5, 2.6); g.fillStyle = k % 2 ? '#e8452c' : '#1b86c9'; g.fillRect(k + 0.05, 0.5, 0.9, 0.55); }); });
  at(5, 0, () => { g.fillStyle = '#a9b4b5'; g.fillRect(0, 0, C, C); for (let x = 0; x < C; x += 0.25) { g.fillStyle = 'rgba(0,0,0,.12)'; g.fillRect(x, 0, 0.1, C); } g.fillStyle = '#5b6a70'; g.fillRect(1.2, 1.3, 1.6, 2.7); });
  at(6, 0, () => { ['#c4492f', '#2a72a8', '#d98f1e'].forEach((q, k) => { g.fillStyle = q; g.fillRect(0, k * C / 3, C, C / 3); g.fillStyle = 'rgba(0,0,0,.35)'; g.fillRect(0, (k + 1) * C / 3 - 0.06, C, 0.06); }); for (let x = 0; x < C; x += 0.2) { g.fillStyle = 'rgba(0,0,0,.16)'; g.fillRect(x, 0, 0.08, C); } });
  at(7, 0, () => { g.fillStyle = '#f6efe0'; g.fillRect(0, 0, C, C); for (let x = 0; x < 4; x++) { g.beginPath(); g.moveTo(x + 0.25, 4); g.lineTo(x + 0.25, 1.6); g.arc(x + 0.5, 1.6, 0.25, Math.PI, 0); g.lineTo(x + 0.75, 4); fill(g, '#5b3f3a'); } });
  const flat = (i, base, edge, extra) => at(i, 1, () => { g.fillStyle = edge; g.fillRect(0, 0, C, C); g.fillStyle = base; g.fillRect(0.22, 0.22, C - 0.44, C - 0.44); for (let k = 0; k < 40; k++) { g.fillStyle = `rgba(0,0,0,${rnd() * 0.05})`; g.fillRect(rnd() * 3.4 + 0.2, rnd() * 3.4 + 0.2, rnd() * 0.8, rnd() * 0.5); } g.fillStyle = 'rgba(0,0,0,.16)'; g.fillRect(0.22, 0.22, C - 0.44, 0.16); g.fillRect(0.22, 0.22, 0.16, C - 0.44); extra(); });
  const tank = (x, y, c, d) => { ell(g, x + 0.09, y + 0.1, 0.36, 0.36, 'rgba(0,0,0,.3)'); ell(g, x, y, 0.36, 0.36, rad(g, x, y, 0.42, c, d), INK); ell(g, x, y, 0.12, 0.12, d); };
  const ac = (x, y) => { box(g, x, y, 0.6, 0.44, 0.05, '#e4e6e4'); ell(g, x + 0.3, y + 0.22, 0.16, 0.16, '#5d666b'); };
  flat(0, '#cdbd9c', '#efe2c6', () => { tank(1.05, 1.1, '#4a4a55', '#1d1d24'); tank(1.9, 1.1, '#4a4a55', '#1d1d24'); ac(2.7, 2.7); ac(2.7, 2.1); });
  flat(1, '#a9bdbb', '#e9f3ef', () => { box(g, 1.2, 1.3, 1.6, 1.3, 0.06, '#dbe7e4'); ac(0.6, 2.9); ac(1.4, 2.9); tank(3.1, 0.9, '#4f9be0', '#1f4f8a'); });
  flat(2, '#c98f70', '#f7dcc4', () => { tank(2.9, 2.8, '#4f9be0', '#1f4f8a'); ac(0.7, 0.8); g.beginPath(); g.moveTo(0.7, 3.3); g.lineTo(2.2, 2.2); line(g, '#fff', 0.03); ['#e8452c', '#fff', '#1b86c9', '#ffd23f'].forEach((c, k) => { g.fillStyle = c; g.fillRect(0.85 + k * 0.33, 3.1 - k * 0.24, 0.22, 0.32); }); });
  flat(3, '#b7c3c8', '#dfe4e4', () => { for (const x of [0.6, 1.5, 2.4]) for (const y of [0.6, 1.3]) { box(g, x, y, 0.8, 0.6, 0.03, '#1d3f63', '#e9f1f4', 0.05); g.fillStyle = 'rgba(255,255,255,.25)'; g.fillRect(x + 0.05, y + 0.28, 0.7, 0.03); g.fillRect(x + 0.38, y + 0.05, 0.03, 0.5); } tank(3.0, 2.9, '#4a4a55', '#1d1d24'); ac(0.7, 2.7); ac(1.5, 2.7); });
  const mabati = (i, a, b, rust) => at(i, 1, () => { g.fillStyle = lin(g, 0, 0, 0, C, a, a, b, b); g.fillRect(0, 0, C, C); g.fillStyle = 'rgba(0,0,0,.14)'; g.fillRect(0, 2, C, 2); for (let x = 0; x < C; x += 0.2) { g.fillStyle = 'rgba(255,255,255,.2)'; g.fillRect(x, 0, 0.06, C); g.fillStyle = 'rgba(0,0,0,.16)'; g.fillRect(x + 0.1, 0, 0.06, C); } if (rust) for (let k = 0; k < 26; k++) { g.fillStyle = `rgba(${150 + rnd() * 40},${70 + rnd() * 30},35,${0.15 + rnd() * 0.3})`; g.fillRect(rnd() * 3.6, rnd() * 3.6, 0.2 + rnd() * 0.3, 0.3 + rnd() * 1.1); } g.fillStyle = 'rgba(255,255,255,.5)'; g.fillRect(0, 1.93, C, 0.12); });
  mabati(4, '#c9cfcd', '#b4bbb9', 1); mabati(5, '#8fa3a8', '#7d9197', 0); at(6, 1, () => { g.fillStyle = '#b8472f'; g.fillRect(0, 0, C, C); for (let x = 0; x < C; x += 0.25) { g.fillStyle = 'rgba(0,0,0,.18)'; g.fillRect(x, 0, 0.1, C); } line(g, INK, 0); }); mabati(7, '#c8553a', '#a53e29', 0);
});
const tile = (name, base, n, cols, lo, hi, k = 32) => sprite(name, 8, 8, g => { g.fillStyle = base; g.fillRect(-4, -4, 8, 8); for (let i = 0; i < n; i++) { const x = rnd() * 8 - 4, y = rnd() * 8 - 4, a = lo + rnd() * (hi - lo), b = a * (0.5 + rnd() * 0.5), c = cols[i % cols.length]; for (const dx of [-8, 0, 8]) for (const dy of [-8, 0, 8]) if (Math.abs(x + dx) < 4 + hi && Math.abs(y + dy) < 4 + hi) ell(g, x + dx, y + dy, a, b, c); } }, k);
tile('ground', '#d9b98a', 420, ['rgba(186,146,98,.22)', 'rgba(240,214,168,.3)', 'rgba(160,158,92,.16)', 'rgba(120,88,58,.28)'], 0.02, 0.22);
tile('asphalt', '#5a5962', 900, ['rgba(40,40,48,.35)', 'rgba(130,128,138,.3)', 'rgba(90,86,96,.4)'], 0.02, 0.07);
sprite('water', 16, 16, g => { g.fillStyle = '#1c9fa6'; g.fillRect(-8, -8, 16, 16); for (let i = 0; i < 70; i++) { const x = rnd() * 16 - 8, y = rnd() * 16 - 8, w = 0.6 + rnd() * 1.3; for (const dx of [-16, 0, 16]) for (const dy of [-16, 0, 16]) { g.beginPath(); g.moveTo(x + dx - w, y + dy); g.quadraticCurveTo(x + dx - w / 2, y + dy - 0.35, x + dx, y + dy); g.quadraticCurveTo(x + dx + w / 2, y + dy + 0.35, x + dx + w, y + dy); line(g, i % 3 ? 'rgba(120,226,220,.35)' : 'rgba(8,96,120,.35)', 0.14); } } }, 16);

// ---------- interface ----------
sprite('ui_panel', 1, 1, g => { rr(g, -0.48, -0.48, 0.96, 0.96, 0.3); fill(g, '#fff'); });
sprite('ui_button', 1, 1, g => { rr(g, -0.48, -0.44, 0.96, 0.92, 0.3); fill(g, 'rgba(0,0,0,.45)'); rr(g, -0.48, -0.48, 0.96, 0.86, 0.3); fill(g, '#fff'); });
sprite('ui_round', 4, 4, g => { g.beginPath(); g.arc(0, 0, 1.9, 0, 7); fill(g, 'rgba(18,20,34,.5)'); line(g, 'rgba(255,255,255,.85)', 0.1); });
sprite('ui_steer', 4, 4, g => { g.beginPath(); g.moveTo(0.5, -0.95); g.lineTo(-0.55, 0); g.lineTo(0.5, 0.95); line(g, '#fff', 0.5); });
sprite('ui_brake', 4, 4, g => { rr(g, -0.75, -1.1, 1.5, 2.2, 0.28); fill(g, '#ff5a42'); for (const y of [-0.6, -0.1, 0.4]) { rr(g, -0.48, y, 0.96, 0.2, 0.1); fill(g, '#fff'); } });
sprite('ui_dot', 1, 1, g => { g.beginPath(); g.arc(0, 0, 0.42, 0, 7); fill(g, '#fff'); });
sprite('ui_arrow', 2, 2, g => poly(g, [[0, -0.85], [0.65, 0.75], [0, 0.4], [-0.65, 0.75]], '#fff', INK, 0.12));
sprite('logo', 13, 7, g => {
  g.textAlign = 'center'; g.textBaseline = 'middle'; g.transform(1, -0.05, -0.1, 1, 0, 0);
  const word = (t, y, px, top, mid, low) => { g.font = px + 'px Bungee'; for (let i = 9; i > 0; i--) { g.fillStyle = i > 7 ? INK : '#b3271a'; g.fillText(t, i * 0.04, y + i * 0.045); } g.lineWidth = px * 0.11; g.strokeStyle = INK; g.strokeText(t, 0, y); g.fillStyle = lin(g, 0, y - px * 0.36, 0, y + px * 0.4, top, mid, low); g.fillText(t, 0, y); };
  word('DO YOU KNOW', -2.1, 1.55, '#fff', '#fff6dc', '#ffe2a0'); word('DAR?', 0.75, 3.9, '#fff3b8', '#ffc52e', '#ff9a1f');
});
