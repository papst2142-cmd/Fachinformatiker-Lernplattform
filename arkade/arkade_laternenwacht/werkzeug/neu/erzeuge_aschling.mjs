// Laternenwacht: Koerper des Aschlings aus der Gliederpuppe der Quaternius Universal Animation Library (CC0).
//   node erzeuge_aschling.mjs <UAL1_Standard.glb> <ziel.glb> [Dreiecke]     braucht @gltf-transform/core, @gltf-transform/functions, meshoptimizer
// Vereinfacht die Puppe (13 744 Dreiecke), macht Kopf, Haende und Fuesse groesser, setzt Hoerner und Augen an und legt die Bildlage fuer die
// Risse (aschling.png, erzeuge_bilder.mjs) von der Seite auf. Eckenfarbe: rgb = Toenung, a = so stark glueht die Stelle selbst (Augen).
import { NodeIO } from '@gltf-transform/core'; import { prune } from '@gltf-transform/functions'; import { MeshoptSimplifier } from 'meshoptimizer';
const [quelle, ziel, wunsch = '2300'] = process.argv.slice(2);
await MeshoptSimplifier.ready;
const io = new NodeIO(), doc = await io.read(quelle), w = doc.getRoot(), netz = w.listMeshes()[0], haut = w.listSkins()[0], gelenke = haut.listJoints(), nr = n => gelenke.findIndex(j => j.getName() == n);
const P = [], N = [], J = [], G = [], I = [];
for (const p of netz.listPrimitives()) { const a = n => p.getAttribute(n), ab = P.length / 3; P.push(...a('POSITION').getArray()); N.push(...a('NORMAL').getArray()); J.push(...a('JOINTS_0').getArray());
  const g = []; for (let i = 0; i < a('WEIGHTS_0').getCount(); i++) g.push(...a('WEIGHTS_0').getElement(i, [])); G.push(...g); I.push(...Array.from(p.getIndices().getArray(), i => i + ab)); }
// gleiche Ecken zusammenlegen (die Bildnaehte der Puppe werden nicht gebraucht)
const karte = new Map(), alt = [], neu = []; for (let i = 0; i < P.length / 3; i++) { const k = [0, 1, 2].map(c => Math.round(P[i * 3 + c] * 2e4)).join(); if (!karte.has(k)) { karte.set(k, alt.length); alt.push(i); } neu[i] = karte.get(k); }
const holen = (q, n) => alt.flatMap(i => Array.from({ length: n }, (_, c) => q[i * n + c]));
let p = holen(P, 3), j = holen(J, 4), g = holen(G, 4), n = new Array(p.length).fill(0), folge = I.map(i => neu[i]);
const ueber = (a, b) => [a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0]], minus = (a, b) => a.map((x, c) => x - b[c]), norm = a => { const l = Math.hypot(...a) || 1; return a.map(x => x / l); }, E = (q, i) => q.slice(i * 3, i * 3 + 3);
const richten = () => { n.fill(0); for (let i = 0; i < folge.length; i += 3) { const [a, b, c] = folge.slice(i, i + 3), f = ueber(minus(E(p, b), E(p, a)), minus(E(p, c), E(p, a))); for (const e of [a, b, c]) for (let k = 0; k < 3; k++) n[e * 3 + k] += f[k]; } for (let i = 0; i < n.length; i += 3) { const v = norm(n.slice(i, i + 3)); for (let k = 0; k < 3; k++) n[i + k] = v[k]; } };
richten();
const [f2, fehler] = MeshoptSimplifier.simplifyWithAttributes(new Uint32Array(folge), new Float32Array(p), 3, new Float32Array(n), 3, [.35, .35, .35], null, +wunsch * 3, .05, []); folge = Array.from(f2);
// Glieder strecken: um den eigenen Knochen, Kinder machen mit
const bind = i => { const m = haut.getInverseBindMatrices().getElement(i, []); const r = [m.slice(0, 3), m.slice(4, 7), m.slice(8, 11)], t = m.slice(12, 15); return r.map(s => -(s[0] * t[0] + s[1] * t[1] + s[2] * t[2])); };  // Ort des Gelenks (Drehung, daher Transponierte)
const ort = gelenke.map((_, i) => bind(i)), eltern = gelenke.map(k => gelenke.indexOf(k.getParentNode()));
const mass = { Head: 1.5, hand_l: 1.75, hand_r: 1.75, lowerarm_l: 1.12, lowerarm_r: 1.12, foot_l: 1.28, foot_r: 1.28 };
const strecken = (e, v) => { for (let k = e; k >= 0; k = eltern[k]) { const s = mass[gelenke[k].getName()]; if (s) { v = v.map((x, c) => ort[k][c] + (x - ort[k][c]) * s); break; } } return v; };
p = Array.from({ length: p.length / 3 }, (_, i) => { const v = E(p, i), z = [0, 0, 0]; let su = 0; for (let k = 0; k < 4; k++) { const ge = g[i * 4 + k]; if (ge) { const s = strecken(j[i * 4 + k], v); su += ge; for (let c = 0; c < 3; c++) z[c] += s[c] * ge; } } return z.map(x => x / su); }).flat();
richten();
// Ausgabe je Dreieck, Bildlage von vorn oder von der Seite, gleiche Ecken danach wieder zusammen
const O = { P: [], N: [], U: [], F: [], J: [], G: [], I: [] }, da = new Map(), FELD = .62;
const ecke = (v, nn, uv, fa, jj, gg) => { const k = [...v, ...uv, ...fa].map(x => x.toFixed(4)).join(); if (!da.has(k)) { da.set(k, O.P.length / 3); O.P.push(...v); O.N.push(...nn); O.U.push(...uv); O.F.push(...fa); O.J.push(...jj); O.G.push(...gg); } O.I.push(da.get(k)); };
const kopf = nr('Head'), hoch = Math.max(...p.filter((_, i) => i % 3 == 1));
for (let i = 0; i < folge.length; i += 3) { const d = folge.slice(i, i + 3), f = ueber(minus(E(p, d[1]), E(p, d[0])), minus(E(p, d[2]), E(p, d[0]))).map(Math.abs), quer = f[0] > f[2] * 1.2, oben = f[1] > 1.5 * Math.max(f[0], f[2]);
  for (const e of d) { const v = E(p, e), haupt = j[e * 4 + [0, 1, 2, 3].reduce((a, b) => g[e * 4 + b] > g[e * 4 + a] ? b : a, 0)], name = gelenke[haupt].getName(), dunkel = /hand|index|middle|ring|pinky|thumb|foot|ball/.test(name) ? .55 : 1;
    ecke(v, E(n, e), (oben ? [v[0], v[2]] : quer ? [v[2] + .31, v[1]] : [v[0], v[1]]).map(x => x / FELD), [dunkel, dunkel, dunkel, 0], j.slice(e * 4, e * 4 + 4), g.slice(e * 4, e * 4 + 4)); } }
const fest = [[kopf, 0, 0, 0], [1, 0, 0, 0]], flach = (a, b, c, fa) => { const nn = norm(ueber(minus(b, a), minus(c, a))); for (const v of [a, b, c]) ecke(v, nn, [.02, .02], fa, ...fest); };
const ks = mass.Head, K = (x, y, z) => [x, y, z].map((v, c) => ort[kopf][c] + v * ks);
for (const s of [-1, 1]) { // Horn: gebogenes Rohr
  let q = [s * .07, .17, .02], d = norm([s * .7, .75, -.1]), ra = .034; const ringe = [], SE = 6, ST = 6;
  for (let i = 0; i <= ST; i++) { const x = norm(ueber(d, [0, 0, 1])), y = ueber(x, d); ringe.push(Array.from({ length: SE }, (_, k) => { const w = k / SE * 6.2832, r = i == ST ? .002 : ra; return K(...q.map((v, c) => v + (x[c] * Math.cos(w) + y[c] * Math.sin(w)) * r)); })); q = q.map((v, c) => v + d[c] * .058); d[0] += s * (i < 2 ? .14 : -.4); d[1] += .14; d[2] += .15; d = norm(d); ra *= .79; }
  for (let i = 0; i < ST; i++) for (let k = 0; k < SE; k++) { const [a, b, c, e] = [ringe[i][k], ringe[i][(k + 1) % SE], ringe[i + 1][(k + 1) % SE], ringe[i + 1][k]], m = ringe[i].reduce((u, v) => u.map((x, z) => x + v[z] / SE), [0, 0, 0]), t = .16 + .1 * i / ST, fa = [t, t * .8, t * .72, 0]; const aus = ueber(minus(b, a), minus(c, a)).reduce((u, x, z) => u + x * (a[z] - m[z]), 0) > 0; if (aus) { flach(a, b, c, fa); flach(a, c, e, fa); } else { flach(a, c, b, fa); flach(a, e, c, fa); } }
  const m = [s * .036, .095, .1], r = .021, ek = [[r, 0, 0], [0, r, 0], [-r, 0, 0], [0, -r, 0]].map(v => K(...v.map((x, c) => x + m[c]))), sp = K(m[0], m[1], m[2] + r); for (let k = 0; k < 4; k++) flach(ek[k], ek[(k + 1) % 4], sp, [1, .78, .3, 1]); }
for (const a of w.listAnimations()) { for (const x of [...a.listChannels(), ...a.listSamplers()]) x.dispose(); a.dispose(); } for (const x of w.listMaterials()) x.dispose(); for (const x of netz.listPrimitives()) x.dispose();
const puffer = w.listBuffers()[0], acc = (t, a) => doc.createAccessor().setType(t).setArray(a).setBuffer(puffer);
netz.setName('Aschling').addPrimitive(doc.createPrimitive().setAttribute('POSITION', acc('VEC3', new Float32Array(O.P))).setAttribute('NORMAL', acc('VEC3', new Float32Array(O.N))).setAttribute('TEXCOORD_0', acc('VEC2', new Float32Array(O.U))).setAttribute('COLOR_0', acc('VEC4', new Float32Array(O.F))).setAttribute('JOINTS_0', acc('VEC4', new Uint16Array(O.J))).setAttribute('WEIGHTS_0', acc('VEC4', new Float32Array(O.G))).setIndices(acc('SCALAR', new Uint16Array(O.I))));
await doc.transform(prune()); await io.write(ziel, doc);
console.log(ziel, 'Koerper', folge.length / 3, 'gesamt', O.I.length / 3, 'Dreiecke, Ecken', O.P.length / 3, 'Fehler', fehler, 'Kopf bei', ort[kopf], 'hoch', hoch);
