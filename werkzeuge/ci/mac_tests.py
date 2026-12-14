#!/usr/bin/env python3
"""Unit-Tests am Mac ohne das alte Spiel und die Engine (A 1.63.0, Weisung P12-901, Nico 13.12.2026).

Nico: die Macs testen das alte Spiel (Avalonia-3D) und das alte Stadtbau-Werkzeug nicht mehr. Am Mac laufen weiter die
Einzeltests des Lernteils; das neue Spiel prueft am Mac die Godot-Mac-Probe (godot_spiel.yml, mac_probe.sh). Auf Linux und
Windows laufen alle Tests unveraendert weiter. Nichts wird geloescht, die Tests laufen am Mac nur nicht.

Regel (gilt fuer neue Testdateien von selbst): eine Testdatei in tests/Lernplattform.Tests gehoert zum alten Spiel oder zur
Engine, wenn sie einen dieser Namensraeume bzw. Typen nutzt: Lernplattform.Core.Spiel.Probe (Spiel und Engine der App),
Lernplattform.Core.Stadtbau (Stadtbau der Engine), Lernplattform.GodotTeil und Lernplattform.Spiel.Godot (Logik des neuen
Spiels, am Mac durch die Godot-Mac-Probe belegt), StadtFlaeche, GrafikBibliothek, Lernplattform.Engine. Jede Klasse, die in
so einer Datei steht (auch Teil einer partial class), laeuft am Mac nicht (xUnit v3: --filter-not-class).

Aufruf:
  mac_tests.py filter      eine Zeile mit den Schaltern fuer dotnet test (am Mac im Job tests, Schritt "Mac: altes Spiel
                           ausklammern (P12-901)")
  mac_tests.py liste       die Klassen, je Zeile eine
  mac_tests.py selbsttest  feste Faelle mit Gegenprobe und das echte Repo
Rueckgabe 0 = gut, 1 = Fehler.
"""
import os
import re
import sys
import tempfile

ORDNER = "tests/Lernplattform.Tests"
NAMENSRAUM = "Lernplattform.Tests"

ALTES_SPIEL = re.compile(
    r"Lernplattform\.Core\.Spiel\.Probe|Lernplattform\.Core\.Stadtbau|Lernplattform\.GodotTeil|Lernplattform\.Spiel\.Godot"
    r"|\bStadtFlaeche|\bGrafikBibliothek\b|Lernplattform\.Engine\b"
)

KLASSE = re.compile(r"^(?:(?:public|internal|sealed|static|abstract|partial|file)\s+)*(?:class|record)\s+(\w+)", re.M)


def klassen_in(text):
    """Namen der Klassen auf oberster Ebene einer Datei (ohne Einrueckung, Datei-Namensraum)."""
    return set(KLASSE.findall(text))


def liste(repo):
    """Sortierte Klassen (voller Name), die am Mac nicht laufen."""
    r = set()
    basis = os.path.join(repo, ORDNER)
    for wurzel, ordner, dateien in os.walk(basis):
        ordner[:] = [o for o in ordner if o not in ("bin", "obj")]
        for d in dateien:
            if not d.endswith(".cs"):
                continue
            with open(os.path.join(wurzel, d), encoding="utf-8-sig") as f:
                text = f.read()
            if ALTES_SPIEL.search(text):
                r |= {f"{NAMENSRAUM}.{k}" for k in klassen_in(text)}
    return sorted(r)


def filter_zeile(repo):
    return " ".join(f"--filter-not-class {k}" for k in liste(repo))


def selbsttest(repo):
    funde = []
    with tempfile.TemporaryDirectory() as t:
        o = os.path.join(t, ORDNER)
        os.makedirs(os.path.join(o, "obj"))
        dateien = {
            "SpielTests.cs": "using Lernplattform.Core.Spiel.Probe;\nnamespace Lernplattform.Tests;\npublic sealed class SpielTests\n{\n    private sealed class Innen { }\n}\n",
            "LernTests.cs": "using Lernplattform.Core.Lernen;\nnamespace Lernplattform.Tests;\npublic class LernTests { }\n",
            "TeilA.cs": "namespace Lernplattform.Tests;\npublic partial class Geteilt { }\n",
            "TeilB.cs": "using Lernplattform.GodotTeil;\nnamespace Lernplattform.Tests;\npartial class Geteilt { }\n",
            "Flaeche.cs": "namespace Lernplattform.Tests;\ninternal static class FlaecheTests { static object X => new StadtFlaeche(); }\n",
            "Kern.cs": "using Lernplattform.Core.Spiel;\nnamespace Lernplattform.Tests;\npublic class KernTests { }\n",
            os.path.join("obj", "Erzeugt.cs"): "using Lernplattform.Core.Spiel.Probe;\nnamespace Lernplattform.Tests;\npublic class Erzeugt { }\n",
        }
        for n, text in dateien.items():
            with open(os.path.join(o, n), "w", encoding="utf-8") as f:
                f.write(text)
        soll = ["Lernplattform.Tests.FlaecheTests", "Lernplattform.Tests.Geteilt", "Lernplattform.Tests.SpielTests"]
        ist = liste(t)
        if ist != soll:
            funde.append(f"Faelle: {ist} statt {soll}")
        # Gegenprobe: ohne Regel liefe das alte Spiel am Mac (die Liste waere leer)
        global ALTES_SPIEL
        alt = ALTES_SPIEL
        ALTES_SPIEL = re.compile(r"(?!)")
        if liste(t):
            funde.append("Gegenprobe: leere Regel liefert trotzdem Klassen")
        ALTES_SPIEL = alt
        if filter_zeile(t) != " ".join(f"--filter-not-class {k}" for k in soll):
            funde.append("Filterzeile falsch")
    echt = liste(repo)
    if len(echt) < 50:
        funde.append(f"echtes Repo: nur {len(echt)} Klassen (Regel greift nicht)")
    for k in ("FigurTeileTests", "StadtNebeneinanderTests"):
        if f"{NAMENSRAUM}.{k}" not in echt:
            funde.append(f"echtes Repo: {k} liefe am Mac")
    for k in ("DashboardWerteTests", "SollwerteTests", "EinstellungenTests"):
        if f"{NAMENSRAUM}.{k}" in echt:
            funde.append(f"echtes Repo: Lernteil-Klasse {k} faellt am Mac weg")
    for f in funde:
        print("FEHLER:", f)
    print(f"mac_tests.py selbsttest: {'gruen' if not funde else 'rot'} ({len(echt)} Klassen am Mac ausgeklammert)")
    return 1 if funde else 0


def main(argv):
    repo = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
    if len(argv) == 2 and argv[1] == "filter":
        print(filter_zeile(repo))
        return 0
    if len(argv) == 2 and argv[1] == "liste":
        print("\n".join(liste(repo)))
        return 0
    if len(argv) == 2 and argv[1] == "selbsttest":
        return selbsttest(repo)
    print(__doc__)
    return 1


if __name__ == "__main__":
    sys.exit(main(sys.argv))
