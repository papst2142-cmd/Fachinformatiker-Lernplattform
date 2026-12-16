#!/usr/bin/env python3
# Weisung L-67 M2 (Nico 16.12.2026): misst, ob der Bau fuer die Pakete (pakete_und_update.sh, A <Version>) und der Bau fuer
# das Release (baue_release.sh) auf jedem System bytegleich sind. Nur wenn ja, darf spaeter EIN Bau beides liefern.
#   liste <ordner> <datei>              SHA-256 je Datei (relativer Pfad, sortiert) nach <datei>
#   vergleich <a> <b> <gegenprobe>      a und b gleich? Gegenprobe (B 0.1.0) muss sich von a unterscheiden (sonst blind)
#   selbsttest                          Proben mit Gegenprobe
# Reine Messung: die Ausgabe steht im Job-Log (Zeilen "MESSUNG M2"), sie macht keinen Lauf rot; nur ein Fehler des
# Werkzeugs selbst (fehlende Liste, blinde Gegenprobe im Selbsttest) endet mit Rueckgabe 1.
import hashlib
import os
import sys
import tempfile


def liste(ordner):
    zeilen = []
    for wurzel, _, dateien in os.walk(ordner):
        for d in dateien:
            p = os.path.join(wurzel, d)
            rel = os.path.relpath(p, ordner).replace(os.sep, "/")
            h = hashlib.sha256()
            with open(p, "rb") as f:
                for stueck in iter(lambda: f.read(1 << 20), b""):
                    h.update(stueck)
            zeilen.append(f"{h.hexdigest()}  {rel}")
    return sorted(zeilen, key=lambda z: z.split("  ", 1)[1])


def lesen(datei):
    with open(datei, encoding="utf-8") as f:
        return {z.split("  ", 1)[1]: z.split("  ", 1)[0] for z in f.read().splitlines() if z}


def unterschiede(a, b):
    return sorted(set(a) ^ set(b)) + sorted(k for k in set(a) & set(b) if a[k] != b[k])


def vergleich(da, db, dg, name="M2"):
    a, b, g = lesen(da), lesen(db), lesen(dg)
    u, ug = unterschiede(a, b), unterschiede(a, g)
    print(f"MESSUNG {name}: {os.path.basename(da)} gegen {os.path.basename(db)}: {len(a)} / {len(b)} Dateien, "
          + ("bytegleich" if not u else f"NICHT bytegleich ({len(u)} Dateien)"))
    for k in u[:30]:
        print(f"MESSUNG {name}   anders: {k}")
    print(f"MESSUNG {name} Gegenprobe {os.path.basename(dg)}: {len(ug)} Dateien anders (soll > 0)"
          + ("" if ug else " FEHLER: Gegenprobe gleich, Vergleich blind"))
    return not u, bool(ug)


def selbsttest():
    with tempfile.TemporaryDirectory() as t:
        def ordner(n, inhalt):
            o = os.path.join(t, n)
            for rel, b in inhalt.items():
                os.makedirs(os.path.dirname(os.path.join(o, rel)), exist_ok=True)
                with open(os.path.join(o, rel), "wb") as f:
                    f.write(b)
            p = os.path.join(t, n + ".txt")
            with open(p, "w", encoding="utf-8") as f:
                f.write("\n".join(liste(o)) + "\n")
            return p
        a = ordner("a", {"x.dll": b"1", "unter/y.dll": b"2"})
        b = ordner("b", {"unter/y.dll": b"2", "x.dll": b"1"})
        c = ordner("c", {"x.dll": b"1", "unter/y.dll": b"3"})
        d = ordner("d", {"x.dll": b"1"})
        ok = vergleich(a, b, c, "selbsttest") == (True, True)
        ok &= vergleich(a, c, c, "selbsttest")[0] is False  # Gegenprobe: ein Byte anders
        ok &= vergleich(a, d, c, "selbsttest")[0] is False  # Gegenprobe: Datei fehlt
        ok &= vergleich(a, b, b, "selbsttest")[1] is False  # Gegenprobe gleich = blind erkannt
    print("pruefsummen selbsttest: " + ("ok" if ok else "FEHLER"))
    return 0 if ok else 1


def main(a):
    if a[:1] == ["liste"] and len(a) == 3:
        z = liste(a[1])
        with open(a[2], "w", encoding="utf-8") as f:
            f.write("\n".join(z) + "\n")
        print(f"MESSUNG M2: {len(z)} Dateien aus {a[1]} -> {a[2]}")
        return 0
    if a[:1] == ["vergleich"] and len(a) == 4:
        for d in a[1:]:
            if not os.path.isfile(d):
                print(f"MESSUNG M2 FEHLER: Liste {d} fehlt")
                return 1
        vergleich(a[1], a[2], a[3])
        return 0
    if a == ["selbsttest"]:
        return selbsttest()
    print(__doc__ or "pruefsummen.py liste|vergleich|selbsttest")
    return 2


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
