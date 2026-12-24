// Laternenwacht: Steinbilder, Bodenzeichen und Haut des Aschlings, alles gerechnet (keine fremden Bilder).
//   node erzeuge_bilder.mjs <zielordner>     braucht playwright (Chromium)
// Boden, Mauer und Rahmen sind dieselben wie in den angenommenen Skizzen (Meldung AR-7): je ein Farbbild und eins mit der Richtung der Oberflaeche.
import { createRequire } from 'module'; import { writeFileSync } from 'fs';
const { chromium } = createRequire(import.meta.url)('playwright'), ziel = process.argv[2];
const b = await chromium.launch(), s = await b.newPage(); await s.setContent('<body></body>');
const bilder = await s.evaluate(async () => {
  let seed = 7; const rnd = () => { seed = (seed * 16807) % 2147483647; return seed / 2147483647 }, rr = (a, b) => a + (b - a) * rnd();
  const lein = n => { const c = document.createElement('canvas'); c.width = c.height = n; return c };
  function stein(px, rows, cols, base, fuge, versatz) {
    const c = lein(px), b = lein(px), g = c.getContext('2d'), h = b.getContext('2d'); g.fillStyle = fuge; g.fillRect(0, 0, px, px); h.fillStyle = '#000'; h.fillRect(0, 0, px, px);
    const rh = px / rows; for (let r = 0; r < rows; r++) { let xs = [0]; while (xs.at(-1) < 1) xs.push(xs.at(-1) + rr(.7, 1.4) / cols); const f = 1 / xs.at(-1); xs = xs.map(x => x * f * px); const off = versatz * rr(0, 1) * px / cols;
      for (let i = 0; i < xs.length - 1; i++) for (const o of [0, -px]) { const s0 = seed; const x = xs[i] + off + o + 3, y = r * rh + 3, w = xs[i + 1] - xs[i] - 6, hh = rh - 6; if (x > px || x + w < 0) continue;
        const k = ((i * 31 + r * 17) % 11) / 11, l = .80 + .34 * k; const col = base.map((v, j) => Math.min(255, v * l + (j == 0 ? k * 4 : 0)));
        g.fillStyle = `rgb(${col})`; g.beginPath(); g.roundRect(x, y, w, hh, 7); g.fill();
        const gr = g.createLinearGradient(0, y, 0, y + hh); gr.addColorStop(0, 'rgba(255,240,215,.16)'); gr.addColorStop(.12, 'rgba(255,255,255,0)'); gr.addColorStop(.85, 'rgba(0,0,0,0)'); gr.addColorStop(1, 'rgba(0,0,0,.35)'); g.fillStyle = gr; g.fill();
        h.fillStyle = `rgb(${[0, 0, 0].map(() => 150 + k * 80)})`; h.filter = 'blur(2px)'; h.beginPath(); h.roundRect(x + 2, y + 2, w - 4, hh - 4, 8); h.fill(); h.filter = 'none'; seed = s0 } rnd() }
    for (let i = 0; i < px * 3; i++) { const x = rnd() * px, y = rnd() * px, s = rr(1, 5); g.fillStyle = rnd() < .5 ? 'rgba(0,0,0,.13)' : 'rgba(255,235,210,.06)'; g.fillRect(x, y, s, s); h.fillStyle = rnd() < .6 ? 'rgba(0,0,0,.16)' : 'rgba(255,255,255,.1)'; h.fillRect(x, y, s, s) }
    for (let i = 0; i < 9; i++) { let x = rnd() * px, y = rnd() * px; const dx = rr(-22, 22), dy = rr(-22, 22); g.strokeStyle = 'rgba(0,0,0,.42)'; h.strokeStyle = 'rgba(0,0,0,.5)'; g.lineWidth = h.lineWidth = rr(1, 2.2); g.beginPath(); h.beginPath(); g.moveTo(x, y); h.moveTo(x, y); for (let k = 0; k < 6; k++) { x += dx + rr(-14, 14); y += dy + rr(-14, 14); g.lineTo(x, y); h.lineTo(x, y) } g.stroke(); h.stroke() }
    // Flecken laufen ueber den Rand weiter, damit das gekachelte Bild keine Naht zeigt
    const fleck = (n, r0, r1, farbe) => { for (let i = 0; i < n; i++) { const x = rnd() * px, y = rnd() * px, s = rr(r0, r1), d = farbe(); for (const ox of [-px, 0, px]) for (const oy of [-px, 0, px]) { if (x + ox + s < 0 || x + ox - s > px || y + oy + s < 0 || y + oy - s > px) continue; const m = g.createRadialGradient(x + ox, y + oy, 0, x + ox, y + oy, s); m.addColorStop(0, `rgba(${d[0]},${d[1]})`); m.addColorStop(1, `rgba(${d[0]},0)`); g.fillStyle = m; g.fillRect(x + ox - s, y + oy - s, 2 * s, 2 * s) } } };
    fleck(70, 60, 260, () => [rnd() < .6 ? '20,14,10' : '190,170,140', .16]); fleck(40, 20, 90, () => ['58,74,40', .3]);
    return [c, b] }
  const auf = (c, n) => { const d = lein(n), g = d.getContext('2d'); g.imageSmoothingQuality = 'high'; g.drawImage(c, 0, 0, n, n); return d };
  // Hoehenbild zu Richtungen (Godot: gruen nach oben)
  const richtung = (c, st) => { const n = c.width, g = c.getContext('2d'), q = g.getImageData(0, 0, n, n), a = q.data, z = new ImageData(n, n), H = (x, y) => a[(((y + n) % n) * n + (x + n) % n) * 4] / 255;
    for (let y = 0; y < n; y++) for (let x = 0; x < n; x++) { const dx = (H(x - 1, y) - H(x + 1, y)) * st, dy = (H(x, y + 1) - H(x, y - 1)) * st, l = Math.hypot(dx, dy, 1), i = (y * n + x) * 4; z.data[i] = (dx / l * .5 + .5) * 255; z.data[i + 1] = (dy / l * .5 + .5) * 255; z.data[i + 2] = (1 / l * .5 + .5) * 255; z.data[i + 3] = 255 } const d = lein(n); d.getContext('2d').putImageData(z, 0, 0); return d };
  const aus = {}, N = 1024; for (const [name, a] of [['mauer', [1024, 8, 5, [132, 122, 112], '#17130f', 1]], ['boden', [2048, 9, 8, [124, 116, 108], '#12100e', 1]], ['rahmen', [512, 4, 3, [186, 168, 142], '#2a231c', 1]]]) { const [c, h] = stein(...a); aus[name] = auf(c, N); aus[name + '_richtung'] = richtung(auf(h, N), 1.6) }
  { const c = lein(512), g = c.getContext('2d'); g.fillStyle = '#000'; g.fillRect(0, 0, 512, 512); g.scale(.5, .5); g.translate(512, 512); g.strokeStyle = '#fff'; g.lineWidth = 16; for (const r of [490, 440]) { g.beginPath(); g.arc(0, 0, r, 0, 7); g.stroke() } g.lineWidth = 9; for (let i = 0; i < 12; i++) { g.save(); g.rotate(i * Math.PI / 6); g.beginPath(); g.moveTo(0, -430); g.quadraticCurveTo(110, -300, 0, -150); g.quadraticCurveTo(-110, -300, 0, -430); g.stroke(); g.restore() } g.beginPath(); g.arc(0, 0, 140, 0, 7); g.stroke(); aus.zeichen = c }
  { // Haut des Aschlings: verkohlte Schollen, Deckung = Glut in den Rissen; kachelt
    const n = 512, F = 7, pk = Array.from({ length: F * F }, () => [rnd(), rnd(), rnd()]), c = lein(n), z = new ImageData(n, n), welle = (x, y) => Math.sin(6.2832 * (x + .3 * Math.sin(6.2832 * y))) * .5 + Math.sin(6.2832 * (2 * y - x)) * .5;
    for (let y = 0; y < n; y++) for (let x = 0; x < n; x++) { const u = x / n * F, v = y / n * F; let a = 9, b = 9, wer = 0; for (let j = -1; j < 2; j++) for (let i = -1; i < 2; i++) { const gx = Math.floor(u) + i, gy = Math.floor(v) + j, q = pk[((gy + F) % F) * F + (gx + F) % F], d = Math.hypot(gx + q[0] - u, gy + q[1] - v); if (d < a) { b = a; a = d; wer = q[2] } else if (d < b) b = d }
      const r = b - a, scholle = Math.min(1, Math.max(0, (r - .03) / .35)), hell = (.5 + .75 * scholle) * (.8 + .35 * wer), glut = Math.max(0, 1 - r / .085) * Math.min(1, Math.max(0, .62 + welle(x / n, y / n))), i = (y * n + x) * 4;
      z.data[i] = 138 * hell; z.data[i + 1] = 72 * hell; z.data[i + 2] = 60 * hell; z.data[i + 3] = 255; z.data[i] = Math.min(255, z.data[i]); a = glut; z.data[i + 3] = 255 - Math.round(200 * a) }
    c.getContext('2d').putImageData(z, 0, 0); aus.aschling = c }
  return Object.fromEntries(Object.entries(aus).map(([k, c]) => [k, c.toDataURL('image/png').split(',')[1]])) });
for (const [k, d] of Object.entries(bilder)) { writeFileSync(`${ziel}/${k}.png`, Buffer.from(d, 'base64')); console.log(k, Buffer.from(d, 'base64').length) }
await b.close();
