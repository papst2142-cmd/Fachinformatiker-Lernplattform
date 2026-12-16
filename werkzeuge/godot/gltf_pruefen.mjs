// A 1.65.0 (Weisung P12-950 Punkt 1): alle glb eines Ordners mit dem Khronos glTF-Validator pruefen. Rot (Rueckgabe 1) bei einem
// Fehler oder wenn der Selbsttest (absichtlich kaputte glb) nicht rot ist. Warnungen werden je Datei und Code gezaehlt ausgegeben.
import { readFileSync, readdirSync } from 'node:fs';
import { join } from 'node:path';
import { pathToFileURL } from 'node:url';

const [modul, ordner] = process.argv.slice(2);
const { validateBytes, version } = await import(pathToFileURL(modul).href);

// Kleinste glb: JSON-Teil mit einem Accessor auf eine fehlende bufferView (Fehler)
function kaputteGlb() {
  let json = Buffer.from(JSON.stringify({ asset: { version: '2.0' }, accessors: [{ bufferView: 5, componentType: 5126, count: 1, type: 'VEC3' }] }));
  const pad = (4 - (json.length % 4)) % 4;
  json = Buffer.concat([json, Buffer.alloc(pad, 0x20)]);
  const kopf = Buffer.alloc(20);
  kopf.writeUInt32LE(0x46546c67, 0); kopf.writeUInt32LE(2, 4); kopf.writeUInt32LE(20 + json.length, 8);
  kopf.writeUInt32LE(json.length, 12); kopf.writeUInt32LE(0x4e4f534a, 16);
  return new Uint8Array(Buffer.concat([kopf, json]));
}

async function pruefe(name, bytes) {
  const r = await validateBytes(bytes, { maxIssues: 0, writeTimestamp: false, externalResourceFunction: () => Promise.reject(new Error('extern nicht erlaubt')) });
  const zaehl = {};
  for (const m of r.issues.messages) { if (m.severity <= 1) { const k = `${m.severity === 0 ? 'FEHLER' : 'WARNUNG'} ${m.code}`; zaehl[k] = (zaehl[k] || 0) + 1; } }
  return { fehler: r.issues.numErrors, warnungen: r.issues.numWarnings, zaehl };
}

let rot = 0;
const probe = await pruefe('kaputt.glb', kaputteGlb());
console.log(`GLTF selbsttest kaputte glb: fehler ${probe.fehler}`);
if (probe.fehler === 0) { console.log('GLTF ROT Selbsttest: kaputte glb nicht erkannt (Pruefung blind)'); rot++; }
const dateien = readdirSync(ordner).filter((d) => d.endsWith('.glb')).sort();
if (dateien.length === 0) { console.log(`GLTF ROT keine glb in ${ordner}`); rot++; }
for (const d of dateien) {
  const e = await pruefe(d, new Uint8Array(readFileSync(join(ordner, d))));
  const liste = Object.entries(e.zaehl).map(([k, n]) => `${k} x${n}`).join(', ');
  console.log(`GLTF ${d}: fehler ${e.fehler}, warnungen ${e.warnungen}${liste ? ' (' + liste + ')' : ''}`);
  if (e.fehler > 0) { console.log(`GLTF ROT ${d}: ${e.fehler} Fehler`); rot++; }
}
console.log(rot === 0 ? `GLTF OK ${dateien.length} Dateien (Validator ${version()})` : `GLTF ROT ${rot}`);
process.exit(rot === 0 ? 0 : 1);
