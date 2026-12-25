"""Weisung GU-45bl 2a (Meldung GU-93, Lauf 1766): Leck-Pruefung des Start-Tests im Godot-Teil.

Godot schreibt beim Beenden auf stderr, wenn Dinge liegen bleiben:
  "WARNING: <n> ObjectDB instance(s) was/were leaked at exit (run with `--verbose` for details)."
  "ERROR: <n> resources still in use at exit[ (run with --verbose for details)]."
starttest.sh trennt stderr je Runde in runde<n>.err. Rot, wenn eine dieser Zeilen mit Zahl > 0 in einer .err-Datei steht.

  leckpruefung.py <ausgabeordner> pruefen      -> 0 = kein Leck, 1 = Leck (oder keine .err-Datei)
  leckpruefung.py <ausgabeordner> gegenprobe   -> 0 = die Pruefung wird rot (Leck gefunden, wie mit --ende-leck-probe verlangt),
                                                  1 = sie bliebe gruen (falsches Gruen)
  leckpruefung.py selbsttest                   -> prueft die Muster gegen feste Zeilen (auch ohne Godot)
"""
import glob
import os
import re
import sys

OBJECTDB = re.compile(r"(\d+) ObjectDB instances? (?:was|were) leaked at exit")
RESSOURCEN = re.compile(r"(\d+) resources? still in use at exit")


def zaehlen(text):
    """Summe der Zahlen beider Warnungen (ObjectDB, Ressourcen)."""
    return (sum(int(z) for z in OBJECTDB.findall(text)), sum(int(z) for z in RESSOURCEN.findall(text)))


def selbsttest():
    faelle = [
        ("WARNING: 2 ObjectDB instances were leaked at exit (run with `--verbose` for details).", (2, 0)),
        ("WARNING: 1 ObjectDB instance was leaked at exit (run with `--verbose` for details).", (1, 0)),
        ("ERROR: 3 resources still in use at exit.", (0, 3)),
        ("ERROR: 1 resources still in use at exit (run with --verbose for details).", (0, 1)),
        ("KAMERA_HANG Zellen 5 ... ohne Warnung", (0, 0)),
        ("WARNING: 0 ObjectDB instances were leaked at exit", (0, 0)),
    ]
    falsch = [(t, zaehlen(t), soll) for t, soll in faelle if zaehlen(t) != soll]
    for t, ist, soll in falsch:
        print(f"FEHLER: {t!r}: ist {ist}, soll {soll}")
    print("LECK selbsttest: " + ("gruen" if not falsch else "rot") + f" ({len(faelle)} Faelle)")
    return 0 if not falsch else 1


def main():
    if sys.argv[1:] == ["selbsttest"]:
        return selbsttest()
    aus, art = sys.argv[1], sys.argv[2]
    dateien = sorted(glob.glob(os.path.join(aus, "runde*.err")))
    if not dateien:
        print("LECK: FEHLER: keine runde*.err in " + aus + " (stderr nicht getrennt)")
        return 1
    gesamt = [0, 0]
    for d in dateien:
        o, r = zaehlen(open(d, encoding="utf-8", errors="replace").read())
        gesamt[0] += o
        gesamt[1] += r
        print(f"LECK {os.path.basename(d)}: ObjectDB {o}, resources still in use {r}")
    leck = gesamt[0] > 0 or gesamt[1] > 0
    if art == "gegenprobe":
        print("LECK Gegenprobe (--ende-leck-probe): " + ("Pruefung wird rot, gut" if leck else "FEHLER: Pruefung bliebe gruen (falsches Gruen)"))
        return 0 if leck else 1
    print("LECK: " + ("gruen" if not leck else f"rot (ObjectDB {gesamt[0]}, resources still in use {gesamt[1]})"))
    return 1 if leck else 0


if __name__ == "__main__":
    sys.exit(main())
