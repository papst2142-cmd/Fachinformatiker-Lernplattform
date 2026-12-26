#!/usr/bin/env python3
"""Baut Dr. Nachtweih fuer das Automatenspiel "Neustart" (Meldung JR-7): EIN festes Netz fuer das Hologramm.

Nimmt die Fernfassungen der Figur des Hauptspiels (nur gelesen: Koerper mit Anzug, Frisur kurz, Bart), stellt sie in die Haltung
"Idle_FoldArms_Loop" (Arme verschraenkt) der Universal Animation Library 2 und legt alle Farben als Helligkeit in ein Bild.
Den Rest (Blau, Zeilen, Aufbau) macht grafik/hologramm.gdshader.

  python3 -I werkzeuge/arkade/nachtweih.py <UAL2_Standard.glb>
"""
import json
import os
import struct
import sys

import numpy as np
from PIL import Image

WURZEL = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
FIGUREN = os.path.join(WURZEL, "src", "Lernplattform.Godot", "figuren")
ZIEL = os.path.join(WURZEL, "arkade", "arkade_neustart", "grafik")
BEWEGUNG, ZEITPUNKT = "Idle_FoldArms_Loop", 0.3
# Datei, Netz, Helligkeit je Teilnetz (None = aus der Hauttextur, "auge" = aus der Augentextur); Laborkittel hell, Hose und Schuhe dunkel
TEILE = [
    ("koerper_mann", "Haut_anzug_fern", None), ("koerper_mann", "Eyes_fern", "auge"), ("koerper_mann", "Eyebrows_fern", 0.05),
    ("frisur_mann_kurz", "Haar_fern", 0.16), ("frisur_mann_bart", "Haar_fern", 0.10),
    ("kleidung_mann_anzug", "Male_Anzug_Sakko_fern", 0.92), ("kleidung_mann_anzug", "Male_Anzug_Revers_fern", 0.74),
    ("kleidung_mann_anzug", "Male_Anzug_Hemd_fern", 0.24), ("kleidung_mann_anzug", "Male_Anzug_Krawatte_fern", 0.5),
    ("kleidung_mann_anzug", "Male_Anzug_Hose_fern", 0.16), ("kleidung_mann_anzug", "Male_Anzug_Schuhe_fern", 0.08),
]
# in Metern nach aussen (Fernfassungen liegen grob aufeinander: sonst scheint das Kinn durch den Bart und das Hemd durch den Kittel)
VERSATZ = {("frisur_mann_bart", "Haar_fern"): 0.007, ("koerper_mann", "Eyebrows_fern"): 0.002, ("kleidung_mann_anzug", "Male_Anzug_Hemd_fern"): -0.008,
           ("kleidung_mann_anzug", "Male_Anzug_Revers_fern"): 0.006, ("kleidung_mann_anzug", "Male_Anzug_Sakko_fern"): 0.004}
SEITE, HAUT_HOCH, FELD = 1024, 776, 64
ARTEN = {5121: ("<u1", 1), 5123: ("<u2", 2), 5125: ("<u4", 4), 5126: ("<f4", 4)}
BREITE = {"SCALAR": 1, "VEC2": 2, "VEC3": 3, "VEC4": 4, "MAT4": 16}


def lesen(pfad):
    b = open(pfad, "rb").read()
    n = struct.unpack("<I", b[12:16])[0]
    return json.loads(b[20:20 + n]), b[28 + n:]


def werte(j, b, nr):
    a = j["accessors"][nr]
    v = j["bufferViews"][a["bufferView"]]
    art, gross = ARTEN[a["componentType"]]
    n = BREITE[a["type"]]
    o, schritt = v.get("byteOffset", 0) + a.get("byteOffset", 0), v.get("byteStride", gross * n)
    roh = np.lib.stride_tricks.as_strided(np.frombuffer(b, np.uint8, offset=o), (a["count"], gross * n), (schritt, 1))
    return np.frombuffer(roh.tobytes(), art).reshape(a["count"], n)


def matrix(ort, q):
    x, y, z, w = np.asarray(q, float) / np.linalg.norm(q)
    m = np.eye(4)
    m[:3, :3] = [[1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)], [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)],
                 [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)]]
    m[:3, 3] = ort
    return m


def haltung(pfad):
    """Je Knochen Drehung (und fuer das Becken der Ort) zum Zeitpunkt, wie im Spiel nach Knochennamen uebertragen."""
    j, b = lesen(pfad)
    a = next(a for a in j["animations"] if a["name"] == BEWEGUNG)
    r = {}
    for k in a["channels"]:
        art, name = k["target"]["path"], j["nodes"][k["target"]["node"]]["name"]
        if art == "scale" or name == "root" or (art == "translation" and name != "pelvis"):
            continue
        s = a["samplers"][k["sampler"]]
        t, w = werte(j, b, s["input"])[:, 0], werte(j, b, s["output"])
        i = int(np.clip(np.searchsorted(t, ZEITPUNKT) - 1, 0, len(t) - 1))
        n = min(i + 1, len(t) - 1)
        f = 0 if n == i else (ZEITPUNKT - t[i]) / (t[n] - t[i])
        ende = w[n] if art == "translation" or w[i] @ w[n] >= 0 else -w[n]
        r[name, art] = w[i] * (1 - f) + ende * f
    return r


def main():
    pose = haltung(sys.argv[1])
    orte, normalen, uvs, ecken = [], [], [], []
    bild = np.zeros((SEITE, SEITE), np.float32)
    haut = np.asarray(Image.open(os.path.join(FIGUREN, "texturen", "T_Superhero_Male_Dark.png")).convert("L").resize((SEITE, SEITE), Image.LANCZOS), np.float32) / 255
    bild[:HAUT_HOCH] = haut[:HAUT_HOCH]
    auge = np.asarray(Image.open(os.path.join(FIGUREN, "texturen", "T_Eye_Brown.png")).convert("L").resize((128, 128), Image.LANCZOS), np.float32) / 255
    # die Augen gehen ueber den Bildrand hinaus: zweimal nebeneinander
    bild[SEITE - 128:, :256] = np.hstack([auge, auge])
    feld = 0
    for datei, netz, hell in TEILE:
        j, b = lesen(os.path.join(FIGUREN, datei + ".glb"))
        kn = next(n for n in j["nodes"] if n.get("name") == netz)
        eltern = {k: i for i, n in enumerate(j["nodes"]) for k in n.get("children", [])}

        def welt(i):
            n = j["nodes"][i]
            name = n.get("name")
            m = matrix(pose.get((name, "translation"), n.get("translation", [0, 0, 0])), pose.get((name, "rotation"), n.get("rotation", [0, 0, 0, 1])))
            return welt(eltern[i]) @ m if i in eltern else m
        haut_j = j["skins"][kn["skin"]]
        binde = werte(j, b, haut_j["inverseBindMatrices"]).reshape(-1, 4, 4).transpose(0, 2, 1)
        gelenke = np.array([welt(g) @ m for g, m in zip(haut_j["joints"], binde)])
        if isinstance(hell, float):
            x, y = 288 + (feld % 11) * FELD, HAUT_HOCH + 24 + (feld // 11) * FELD
            bild[y:y + FELD, x:x + FELD] = hell
            feld += 1
        for p in j["meshes"][kn["mesh"]]["primitives"]:
            e = p["attributes"]
            v, n, uv = werte(j, b, e["POSITION"]), werte(j, b, e["NORMAL"]), werte(j, b, e["TEXCOORD_0"])
            g, w = werte(j, b, e["JOINTS_0"]), werte(j, b, e["WEIGHTS_0"])
            m = np.einsum("ij,ijkl->ikl", w / w.sum(1, keepdims=True), gelenke[g])
            start = sum(len(o) for o in orte)
            orte.append(np.einsum("ikl,il->ik", m, np.c_[v, np.ones(len(v))])[:, :3])
            nn = np.einsum("ikl,il->ik", m[:, :3, :3], n)
            normalen.append(nn / np.linalg.norm(nn, axis=1, keepdims=True))
            orte[-1] = orte[-1] + normalen[-1] * VERSATZ.get((datei, netz), 0)
            if hell is None:
                assert uv.min() >= 0 and uv[:, 1].max() * SEITE < HAUT_HOCH - 2
                uvs.append(uv)
            elif hell == "auge":
                uvs.append(np.c_[uv[:, 0] * 128 / SEITE, 1 - (1 - uv[:, 1]) * 128 / SEITE])
            else:
                uvs.append(np.tile([(x + FELD / 2) / SEITE, (y + FELD / 2) / SEITE], (len(v), 1)))
            ecken.append(werte(j, b, p["indices"])[:, 0].astype(np.uint32) + start)
    o, n, u, i = np.vstack(orte).astype("<f4"), np.vstack(normalen).astype("<f4"), np.vstack(uvs).astype("<f4"), np.concatenate(ecken).astype("<u2")
    assert len(o) < 65536
    o[:, 1] -= o[:, 1].min()
    daten, sichten = b"", []
    for f in (o, n, u, i):
        sichten.append({"buffer": 0, "byteOffset": len(daten), "byteLength": f.nbytes})
        daten += f.tobytes() + b"\0" * (-f.nbytes % 4)
    kopf = {
        "asset": {"version": "2.0"}, "scene": 0, "scenes": [{"nodes": [0]}], "nodes": [{"name": "Nachtweih", "mesh": 0}],
        "meshes": [{"name": "Nachtweih", "primitives": [{"attributes": {"POSITION": 0, "NORMAL": 1, "TEXCOORD_0": 2}, "indices": 3}]}],
        "accessors": [
            {"bufferView": 0, "componentType": 5126, "count": len(o), "type": "VEC3", "min": o.min(0).tolist(), "max": o.max(0).tolist()},
            {"bufferView": 1, "componentType": 5126, "count": len(n), "type": "VEC3"}, {"bufferView": 2, "componentType": 5126, "count": len(u), "type": "VEC2"},
            {"bufferView": 3, "componentType": 5123, "count": len(i), "type": "SCALAR"}],
        "bufferViews": sichten, "buffers": [{"byteLength": len(daten)}]}
    t = json.dumps(kopf, separators=(",", ":")).encode()
    t += b" " * (-len(t) % 4)
    with open(os.path.join(ZIEL, "nachtweih.glb"), "wb") as f:
        f.write(struct.pack("<III", 0x46546C67, 2, 28 + len(t) + len(daten)) + struct.pack("<II", len(t), 0x4E4F534A) + t + struct.pack("<II", len(daten), 0x4E4942) + daten)
    Image.fromarray((np.clip(bild, 0, 1) * 255).round().astype(np.uint8)).save(os.path.join(ZIEL, "nachtweih.png"), optimize=True)
    print(f"{len(i) // 3} Dreiecke, {len(o)} Ecken, Hoehe {o[:, 1].max():.2f} m, Breite {np.ptp(o[:, 0]):.2f} m")


if __name__ == "__main__":
    main()
