# Packt ein glTF von Poly Haven (gltf + bin + Texturen) unveraendert in eine einzelne .glb (Wachfeuer, Weisung ARK-36).
# Stand ARK-63: wachfeuer.glb ist geloescht (Steinring und Feuer baut das Spiel selbst, WachtHalle.Wachfeuer);
# das Werkzeug bleibt nur fuer kuenftige Poly-Haven-Modelle, jedes neue Modell braucht eine Zeile in LIESMICH.md.
# Aufruf: python3 -I glb_packen.py <ordner>/stone_fire_pit_1k.gltf grafik/wacht/wachfeuer.glb
import json, struct, sys, os
src, out = sys.argv[1], sys.argv[2]
base = os.path.dirname(src)
g = json.load(open(src))
blobs = []
bin0 = open(os.path.join(base, g['buffers'][0]['uri']), 'rb').read()
data = bytearray(bin0)
def pad(b):
    while len(b) % 4: b.append(0)
pad(data)
for img in g['images']:
    raw = open(os.path.join(base, img['uri']), 'rb').read()
    off = len(data); data += raw; pad(data)
    g['bufferViews'].append({'buffer': 0, 'byteOffset': off, 'byteLength': len(raw)})
    img['bufferView'] = len(g['bufferViews']) - 1
    img['mimeType'] = 'image/jpeg'; del img['uri']
g['buffers'] = [{'byteLength': len(data)}]
j = json.dumps(g, separators=(',', ':')).encode()
while len(j) % 4: j += b' '
glb = struct.pack('<III', 0x46546C67, 2, 12 + 8 + len(j) + 8 + len(data)) + struct.pack('<II', len(j), 0x4E4F534A) + j + struct.pack('<II', len(data), 0x004E4942) + bytes(data)
open(out, 'wb').write(glb)
print(len(glb))
