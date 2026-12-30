# Gehen und Joggen in acht Richtungen und das Drehen auf der Stelle, unveraendert aus den beiden Bibliotheken von Quaternius, die Nico gekauft hat
# (Universal Animation Library und Universal Animation Library 2, Ausgabe Source, CC0; die Rohdateien kommen nie ins Repo).
#   python3 -I gangarten.py <UAL1.glb> <UAL2.glb> <Ziel grafik/wacht/gangarten.glb>
# Godot mischt diese Schleifen im Takt. Das geht nur, wenn alle mit demselben Fuss an derselben Stelle beginnen: Walk setzt den linken Fuss bei Bild 0
# auf, Jog_Bwd erst bei Bild 8. Darum beginnt hier jede Schleife mit dem Bild, in dem der linke Fuss aufsetzt; kein Bild aendert sich dabei.
import json, struct, sys

JOG = {"Jog_Fwd": 2, "Jog_Fwd_L": 2, "Jog_Fwd_R": 2, "Jog_Left": 26, "Jog_Right": 27, "Jog_Bwd": 8, "Jog_Bwd_L": 8, "Jog_Bwd_R": 8}
WALK = {"Walk_Fwd": 0, "Walk_Fwd_L": 0, "Walk_Fwd_R": 0, "Walk_L": 0, "Walk_R": 0, "Walk_Bwd": 38, "Walk_Bwd_L": 38, "Walk_Bwd_R": 38}
NAMEN = [{**{k + "_Loop": v for k, v in JOG.items()}, "Turn90_L": 0, "Turn90_R": 0}, {**{k + "_Loop": v for k, v in WALK.items()}, "Turn180_L": 0, "Turn180_R": 0}]
WERTE = {"SCALAR": 1, "VEC3": 3, "VEC4": 4}

class Datei:
    def __init__(s, pfad):
        d = open(pfad, "rb").read(); n = struct.unpack("<I", d[12:16])[0]
        s.j, s.b = json.loads(d[20:20 + n]), d[28 + n:]

    def werte(s, i):
        a = s.j["accessors"][i]; v = s.j["bufferViews"][a["bufferView"]]; g = WERTE[a["type"]]
        assert a["componentType"] == 5126 and v.get("byteStride", 4 * g) == 4 * g and "sparse" not in a
        ab = v.get("byteOffset", 0) + a.get("byteOffset", 0)
        return [struct.unpack_from(f"<{g}f", s.b, ab + 4 * g * k) for k in range(a["count"])]

quellen = [Datei(p) for p in sys.argv[1:3]]
ziel = json.loads(json.dumps(quellen[0].j))
name_zu_knoten = {k["name"]: i for i, k in enumerate(ziel["nodes"])}
neu, acc, sichten, bewegungen, naht = bytearray(), [], [], [], (0, "", "")

def schreiben(werte, art, mit_grenzen):
    a = {"bufferView": len(sichten), "componentType": 5126, "count": len(werte), "type": art}
    if mit_grenzen: a["min"], a["max"] = [min(w[0] for w in werte)], [max(w[0] for w in werte)]
    roh = b"".join(struct.pack(f"<{len(w)}f", *w) for w in werte)
    sichten.append({"buffer": 0, "byteOffset": len(neu), "byteLength": len(roh)}); neu.extend(roh); acc.append(a)
    return len(acc) - 1

for q, namen in zip(quellen, NAMEN):
    da = {a["name"]: a for a in q.j["animations"]}
    for name, ab in namen.items():
        b = da[name]; kanaele, spuren, zeiten = [], [], {}
        for c in b["channels"]:
            knochen, s = q.j["nodes"][c["target"]["node"]]["name"], b["samplers"][c["sampler"]]
            t, w = q.werte(s["input"]), q.werte(s["output"])
            if ab:
                still = max(abs(x - y) for v in w for x, y in zip(v, w[0])) < 1e-5
                gleich = all(abs(k[0] - i / 30) < 1e-3 for i, k in enumerate(t))
                assert still or gleich, (name, knochen, len(t))
                if not still: naht = max(naht, (min(max(abs(x - f * y) for x, y in zip(w[0], w[-1])) for f in (1, -1)), name, knochen))
                if not still: w = w[ab:-1] + w[:ab + 1]
            zeit = tuple(t)
            if zeit not in zeiten: zeiten[zeit] = schreiben(t, "SCALAR", True)
            spuren.append({"input": zeiten[zeit], "output": schreiben(w, q.j["accessors"][s["output"]]["type"], False), "interpolation": s.get("interpolation", "LINEAR")})
            kanaele.append({"sampler": len(spuren) - 1, "target": {"node": name_zu_knoten[knochen], "path": c["target"]["path"]}})
        bewegungen.append({"name": name, "channels": kanaele, "samplers": spuren})

for k in ziel["nodes"]: k.pop("mesh", None); k.pop("skin", None)
aus = {"asset": ziel["asset"], "scene": ziel["scene"], "scenes": ziel["scenes"], "nodes": ziel["nodes"], "animations": bewegungen, "accessors": acc, "bufferViews": sichten, "buffers": [{"byteLength": len(neu)}]}
t = json.dumps(aus, separators=(",", ":")).encode(); t += b" " * (-len(t) % 4)
open(sys.argv[3], "wb").write(struct.pack("<4sII", b"glTF", 2, 28 + len(t) + len(neu)) + struct.pack("<I4s", len(t), b"JSON") + t + struct.pack("<I4s", len(neu), b"BIN\0") + neu)
print(sys.argv[3], len(bewegungen), "Bewegungen", len(neu) // 1024, "KB; groesste Naht der Originale zwischen letztem und erstem Bild:", naht)
