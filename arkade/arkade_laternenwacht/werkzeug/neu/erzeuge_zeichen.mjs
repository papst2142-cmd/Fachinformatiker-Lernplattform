// Zeichen, Leiste und Mauszeiger der Laternenwacht als SVG in einer Datei (eigene Zeichnungen aus Skizze 01).   node erzeuge_zeichen.mjs <ziel.json>
import { writeFileSync } from 'node:fs';
const I = {
  schwert: '<path d="M50 6 58 14 29 43 21 35Z" fill="#dfe3ea"/><path d="M50 6 25 39 21 35Z" fill="#fff"/><path d="M14 32 32 50 28 54 10 36Z" fill="#c08a3a"/><path d="M19 43 23 47 11 59 5 53Z" fill="#7a4a24"/>',
  wirbel: '<g fill="none" stroke="#62e6cf" stroke-width="6" stroke-linecap="round"><path d="M10 38A23 23 0 0 1 50 18"/><path d="M54 26A23 23 0 0 1 16 48" stroke="#b8fff2"/></g><path d="M56 4 57 24 40 16Z" fill="#62e6cf"/><path d="M10 60 8 40 26 48Z" fill="#b8fff2"/><circle cx="32" cy="32" r="6" fill="#f0b04c"/>',
  eisen: '<path d="M32 4 56 13V32C56 46 46 56 32 61 18 56 8 46 8 32V13Z" fill="#8d97a6"/><path d="M32 4V61C18 56 8 46 8 32V13Z" fill="#bcc5d2"/><path d="M32 14 46 20V32C46 41 40 48 32 51 24 48 18 41 18 32V20Z" fill="none" stroke="#2c3644" stroke-width="4"/>',
  laterne: '<path d="M24 10A8 8 0 0 1 40 10" fill="none" stroke="#c08a3a" stroke-width="4"/><path d="M14 22 32 10 50 22Z" fill="#c08a3a"/><rect x="18" y="22" width="28" height="30" fill="#3a2a14"/><path d="M32 26C40 36 40 48 32 49 24 48 24 36 32 26Z" fill="#ffd27a"/><path d="M18 22V52M46 22V52M32 22V28" stroke="#c08a3a" stroke-width="4"/><rect x="12" y="52" width="40" height="7" fill="#c08a3a"/>',
};
const svg = (w, h, t) => `<svg xmlns="http://www.w3.org/2000/svg" width="${w}" height="${h}" viewBox="0 0 ${w} ${h}">${t}</svg>`;
const verlauf = (id, ...s) => `<linearGradient id="${id}" x1="0" y1="0" x2="0" y2="1">${s.map(([o, c]) => `<stop offset="${o}" stop-color="${c}"/>`).join('')}</linearGradient>`;
const maus = (l) => svg(50, 70, `<rect x="3" y="3" width="44" height="64" rx="22" fill="#f3ead8" stroke="#1c1712" stroke-width="3"/><path d="${l ? 'M4 28V25A21 21 0 0 1 24 4V28Z' : 'M46 28V25A21 21 0 0 0 26 4V28Z'}" fill="#d8452c"/><path d="M4 28H46M25 4V28" stroke="#1c1712" stroke-width="3"/>`);
const tropfen = (f, r) => svg(20, 30, `<path transform="translate(10 16)" d="M0-13C7-3 7 7 0 9-7 7-7-3 0-13Z" fill="${f}" stroke="${r}" stroke-width="2"/>`);
const aus = {
  // x 420 bis 1500 der 1920 breiten Leiste, unten buendig
  leiste: svg(1080, 260, `<defs>${verlauf('h', [0, '#2a3340'], [1, '#0e131a'])}</defs><g transform="translate(-420 0)"><path d="M430 264V206L470 172H850V264ZM1490 264V206L1450 172H1070V264Z" fill="url(#h)" stroke="#8a6630" stroke-width="3"/><rect x="490" y="196" width="340" height="34" fill="#0a0d12" stroke="#8a6630" stroke-width="2"/></g>`),
  lampe: svg(260, 260, `<defs><radialGradient id="g" cx="0.5" cy="0.5" r="0.5"><stop offset="0" stop-color="#fff4c8"/><stop offset="0.35" stop-color="#ffc45a"/><stop offset="1" stop-color="#ff9a20" stop-opacity="0"/></radialGradient></defs><path d="M58 128 130 78 202 128Z" fill="#a9772f" stroke="#3a2510" stroke-width="3"/><path d="M62 128H198L210 248H50Z" fill="#181209" stroke="#a9772f" stroke-width="6"/><ellipse cx="130" cy="192" rx="70" ry="60" fill="url(#g)"/><path d="M130 138C158 174 156 220 130 226 104 220 102 174 130 138Z" fill="#fff0c0"/><path d="M96 128 90 248M164 128 170 248" stroke="#a9772f" stroke-width="5"/><rect x="38" y="242" width="184" height="18" fill="#a9772f"/>`),
  leben: svg(334, 28, `<defs>${verlauf('l', [0, '#ff7a5a'], [0.5, '#d8452c'], [1, '#8a1f12'])}</defs><rect width="334" height="28" fill="url(#l)"/>`),
  feld: svg(80, 72, `<defs>${verlauf('f', [0, '#2c3644'], [1, '#121820'])}</defs><rect x="1" y="1" width="78" height="70" fill="url(#f)" stroke="#6d5630" stroke-width="2"/>`),
  tropfen_voll: tropfen('#62e6cf', '#d6fff7'), tropfen_leer: tropfen('#1a222c', '#5a6a74'),
  pfeil: svg(64, 64, '<path d="M4 3 50 28 30 34 22 54Z" fill="#f3d9a0" stroke="#1c1208" stroke-width="4" stroke-linejoin="round"/>'),
  klinge: svg(64, 64, `<g transform="matrix(-1 0 0 1 64 0)" stroke="#2a0a04" stroke-width="2.5" stroke-linejoin="round">${I.schwert.replace('#dfe3ea', '#ff8a60').replace('#fff', '#ffd0b8')}</g>`),
  maus_links: maus(true), maus_rechts: maus(false),
};
for (const k in I) aus[k] = svg(64, 64, I[k]);
writeFileSync(process.argv[2], JSON.stringify(aus, null, 1) + '\n');
