#!/usr/bin/env python3
"""Weisung ARK-2: macht aus Godots Export (.pck) das Arkade-Paket, das die App laedt.

  paket.py <export.pck> <arkade.json der Quelle> <zielordner>

Godot legt beim Export auch Dateien des Projekts dazu (project.binary, uid_cache, Bausteine der App). Hier bleiben nur der eigene
Ordner arkade/<kennung>/ und die umgewandelten Dateien, auf die er zeigt (.godot/imported, .godot/exported). Die Kennnummern (UID)
der eigenen Dateien kommen als arkade/<kennung>/uid.txt mit: die Liste der App darf ein Paket nicht ersetzen. Danach schreibt es
arkade.json mit der Pruefsumme. Die Pruefung beim Laden (src/Lernplattform.Godot/src/Logik/ArkadePaket.cs) ist davon unabhaengig.
"""
import hashlib
import json
import os
import re
import struct
import sys

ABLAGE = (b".godot/imported/", b".godot/exported/")


def lesen(d):
    if d[:4] != b"GDPC":
        sys.exit("FEHLER: kein Godot-Paket")
    fassung, haupt, neben, fix, merkmale, daten = struct.unpack_from("<5IQ", d, 4)
    if fassung not in (2, 3, 4) or merkmale & 1:
        sys.exit(f"FEHLER: Paketformat {fassung}, Merkmale {merkmale}")
    p = struct.unpack_from("<Q", d, 32)[0] if fassung >= 3 else 96
    n = struct.unpack_from("<I", d, p)[0]
    p += 4
    dateien = {}
    for _ in range(n):
        laenge = struct.unpack_from("<I", d, p)[0]
        pfad = d[p + 4:p + 4 + laenge].rstrip(b"\0").removeprefix(b"res://")
        p += 4 + laenge
        ort, groesse, md5, m = struct.unpack_from("<QQ16sI", d, p)
        p += 36
        if m:
            sys.exit(f"FEHLER: {pfad!r} hat Merkmale {m}")
        inhalt = d[daten + ort:daten + ort + groesse]
        if hashlib.md5(inhalt).digest() != md5:
            sys.exit(f"FEHLER: {pfad!r} beschaedigt")
        dateien[pfad] = inhalt
    return (fassung, haupt, neben, fix), dateien


def schreiben(kopf, dateien):
    rund = lambda n: (n + 31) // 32 * 32
    daten = rund(104 if kopf[0] >= 3 else 96)
    if kopf[0] < 3:
        sys.exit("FEHLER: Paketformat 2 wird nicht geschrieben (Godot 4.8 schreibt 3 oder neuer)")
    inhalt, liste = bytearray(), bytearray(struct.pack("<I", len(dateien)))
    for pfad, b in sorted(dateien.items()):
        ort = len(inhalt)
        inhalt += b + bytes(rund(len(b)) - len(b))
        name = pfad + bytes(-len(pfad) % 4)
        liste += struct.pack("<I", len(name)) + name + struct.pack("<QQ16sI", ort, len(b), hashlib.md5(b).digest(), 0)
    # Merkmal 2: Orte gelten ab dem Anfang dieses Pakets
    k = b"GDPC" + struct.pack("<5IQQ", *kopf, 2, daten, daten + len(inhalt))
    return bytes(k + bytes(daten - len(k)) + inhalt + liste)


def kennnummern(d, eigen):
    """Godots uid_cache.bin (Anzahl, dann je Eintrag Nummer, Laenge, Pfad) als Zeilen „Nummer Pfad“, nur eigene Dateien."""
    zeilen, p = [], 4
    for _ in range(struct.unpack_from("<I", d)[0]):
        nummer, laenge = struct.unpack_from("<QI", d, p)
        pfad = d[p + 12:p + 12 + laenge].rstrip(b"\0")
        p += 12 + laenge
        if pfad.startswith(b"res://" + eigen):
            zeilen.append(b"%d %s\n" % (nummer, pfad))
    if not zeilen:
        sys.exit("FEHLER: keine Kennnummern (UID) fuer das Spiel im Export")
    return b"".join(sorted(zeilen))


def main():
    quelle, kopfdatei, ziel = sys.argv[1:]
    with open(kopfdatei, encoding="utf-8") as f:
        info = json.load(f)
    eigen = f"arkade/{info['kennung']}/".encode()
    with open(quelle, "rb") as f:
        kopf, alle = lesen(f.read())
    behalten = {p: b for p, b in alle.items() if p.startswith(eigen) and p != eigen + b"arkade.json"}
    if not any(p.startswith(eigen + b"start.tscn") for p in behalten):
        sys.exit("FEHLER: start.tscn fehlt im Export")
    # nur umgewandelte Dateien, auf die ein .import oder .remap des eigenen Ordners zeigt
    for p, b in list(behalten.items()):
        if p.endswith((b".import", b".remap")):
            for ziel_pfad in re.findall(rb'res://(\.godot/[^"]+)', b):
                if ziel_pfad in alle and ziel_pfad.startswith(ABLAGE):
                    behalten[ziel_pfad] = alle[ziel_pfad]
    behalten[eigen + b"uid.txt"] = kennnummern(alle[b".godot/uid_cache.bin"], eigen)
    d = schreiben(kopf, behalten)
    os.makedirs(ziel, exist_ok=True)
    with open(os.path.join(ziel, "spiel.pck"), "wb") as f:
        f.write(d)
    info["sha256"] = hashlib.sha256(d).hexdigest()
    with open(os.path.join(ziel, "arkade.json"), "w", encoding="utf-8", newline="\n") as f:
        json.dump(info, f, ensure_ascii=False, indent=1)
        f.write("\n")
    print(f"Paket {info['kennung']} Stand {info['stand']}: {len(behalten)} von {len(alle)} Dateien, {len(d) / 1e6:.2f} MB")


main()
