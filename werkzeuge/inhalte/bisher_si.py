#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
Welle A 1.30.0 (Sammelliste 484, Weisungen P12-483/P12-485/P12-487, Nico alle a): Stellen der FISI-Eintraege in den
bisherigen Lerninhalten (inhalte/). Seit A 1.30.0 bringt die App den FISI-Bestand nicht mehr selbst mit, er kommt als
Fachrichtungs-Paket lernen_si. Beim Bauen der App stehen an diesen Stellen Platzhalter (die Stelle bleibt, also auch jede
Nummer im Lernstand); die Quelle inhalte/ bleibt bytegleich.

Ein Eintrag ist FISI, wenn er in inhalte_csharp/lernen/einteilung_bisher.json den Wert "si" hat oder dort fehlt
(ohne Eintrag gilt si, wie im Programm: Einteilung.Wert). Schluessel wie dort: Fragetext (karteikarten, quizfragen),
Titel (szenarien_ap2, projektarbeiten), Kennung (fachgespraech, Liste "fragen").

Aufruf:
  python3 -I werkzeuge/inhalte/bisher_si.py schreiben <repo>   schreibt werkzeuge/bau/bisher_si_stellen.json
  python3 -I werkzeuge/inhalte/bisher_si.py pruefen <repo>     Rueckgabe 1, wenn die Datei nicht gleich der Rechnung ist
"""
import json
import os
import sys

DATEI = os.path.join("werkzeuge", "bau", "bisher_si_stellen.json")

# Liste in inhalte/ -> (Art in der Einteilung, Feld des Schluessels, Liste im Objekt oder None)
LISTEN = (
    ("karteikarten", "karteikarten", "q", None),
    ("quizfragen", "quizfragen", "q", None),
    ("szenarien_ap2", "szenarien_ap2", "title", None),
    ("projektarbeiten", "projektarbeiten", "title", None),
    ("fachgespraech", "fachgespraech", "id", "fragen"),
)


def rechnen(repo):
    with open(os.path.join(repo, "inhalte_csharp", "lernen", "einteilung_bisher.json"), encoding="utf-8") as f:
        einteilung = json.load(f)
    ergebnis = {"_hinweis": ["Stellen der FISI-Eintraege in inhalte/ (Sammelliste 484, A 1.30.0). Erzeugt von "
                             "werkzeuge/inhalte/bisher_si.py aus einteilung_bisher.json, nie von Hand aendern."]}
    for name, art, feld, unter in LISTEN:
        with open(os.path.join(repo, "inhalte", name + ".json"), encoding="utf-8") as f:
            daten = json.load(f)
        liste = daten[unter] if unter else daten
        werte = einteilung.get(art, {})
        stellen = []
        for i, eintrag in enumerate(liste):
            wert = werte.get(eintrag.get(feld), "si")
            if wert not in ("si", "gemeinsam"):
                raise ValueError("%s: unbekannter Wert %r" % (name, wert))
            if wert == "si":
                stellen.append(i)
        ergebnis[name] = stellen
    return (json.dumps(ergebnis, ensure_ascii=False, indent=1) + "\n").encode("utf-8")


def main():
    if len(sys.argv) != 3 or sys.argv[1] not in ("schreiben", "pruefen"):
        print(__doc__)
        return 2
    repo = sys.argv[2]
    inhalt = rechnen(repo)
    pfad = os.path.join(repo, DATEI)
    if sys.argv[1] == "schreiben":
        with open(pfad, "wb") as f:
            f.write(inhalt)
        print(pfad)
        return 0
    with open(pfad, "rb") as f:
        if f.read() != inhalt:
            print("FEHLER: " + DATEI + " ist nicht gleich der Rechnung (neu schreiben mit 'schreiben')")
            return 1
    print("bisher_si_stellen.json gleich der Rechnung")
    return 0


if __name__ == "__main__":
    sys.exit(main())
