#!/usr/bin/env python3
"""Verteilung der Figurpruefung auf die Teile von godot_spiel (Weisung L-77, Nico 17.12.2026: alle Teile gleich viel Luft).

Die Figurpruefung (src/Lernplattform.Godot/src/Figuren/FigurPruefung.cs) laeuft in godot_spiel in 3 Teilen auf 3 Rechnern
(Weisung L-67 M4); jeder Teil hat dieselbe Grenze (timeout 1800 s). Bisher standen die Listen je Teil von Hand im Workflow
(Teil 1 lag bei 1511 s, Teil 2/3 bei ~720 s). Jetzt rechnet dieses Werkzeug die Listen aus den gemessenen Zeiten je
Abschnitt (figur_teilzeiten.json): groesster Abschnitt zuerst, jeder naechste in den Teil mit der bisher kleinsten Summe
(bei Gleichstand der Teil mit der kleineren Nummer; Abschnitte gleicher Zeit nach Namen). Ergebnis ist fest (gleiche Datei =
gleiche Listen).

Abschnitte im Code (eine Quelle mit FigurPruefung.cs): jeder Name aus Abschnitt("..."), dazu "kern" (Bloecke ohne eigenen
Abschnitt, Teil("kern")) und "arm_<koerper>" je Koerper aus FigurTabelle.Koerper. Ein neuer Abschnitt im Code ohne Zeit in
figur_teilzeiten.json (oder ein Eintrag ohne Abschnitt im Code) macht "pruefen" rot; der Job figuren (Teile zusammen) prueft
zusaetzlich, dass jeder Abschnitt in genau einem Teil lief.

Aufruf:
  figurteile.py teil <n> [anzahl]   Komma-Liste der Abschnitte fuer Teil n (1..anzahl, Vorgabe 3)
  figurteile.py zeigen [anzahl]     alle Teile mit Summe in Sekunden
  figurteile.py pruefen             Code = Zeitendatei, jeder Abschnitt in genau einem Teil, Workflow nutzt dieses Werkzeug
  figurteile.py selbsttest          feste Faelle mit Gegenproben
Rueckgabe 0 = gut, 1 = rot, 2 = Aufruf falsch.
"""
import json
import os
import re
import sys

WURZEL = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", ".."))
ZEITEN = os.path.join(WURZEL, "werkzeuge", "ci", "figur_teilzeiten.json")
PRUEFUNG = os.path.join(WURZEL, "src", "Lernplattform.Godot", "src", "Figuren", "FigurPruefung.cs")
TABELLE_ORDNER = os.path.join(WURZEL, "src", "Lernplattform.Godot", "src")
WORKFLOW = os.path.join(WURZEL, ".github", "workflows", "godot_spiel.yml")
ANZAHL = 3


def lesen(pfad):
    with open(pfad, encoding="utf-8") as f:
        return f.read()


def zeiten_laden(pfad=ZEITEN):
    roh = json.loads(lesen(pfad))
    return {k: float(v) for k, v in roh.items() if not k.startswith("_")}


def koerper(text):
    """Schluessel aus 'Koerper = [("mann", "Male"), ("frau", "Female")]' (FigurTabelle)."""
    m = re.search(r"\bKoerper\s*=\s*\[(.*?)\];", text, re.S)
    if not m:
        return []
    return re.findall(r'\(\s*"([a-z_]+)"\s*,', m.group(1))


def abschnitte_im_code(pruefung_text, tabelle_text):
    namen = set(re.findall(r'\bAbschnitt\("([a-z_0-9]+)"', pruefung_text))
    if re.search(r'\bTeil\("kern"\)', pruefung_text):
        namen.add("kern")
    if re.search(r'\bTeil\("arm_"\s*\+\s*k\)', pruefung_text):
        namen.update("arm_" + k for k in koerper(tabelle_text))
    # jede Grenze ausser kern_2 (gehoert zu kern) muss ein waehlbarer Abschnitt sein
    grenzen = set(re.findall(r'\bGrenze\("([a-z_0-9]+)"\)', pruefung_text)) - {"kern_2"}
    return namen, sorted(grenzen - namen)


def tabelle_text():
    for wurzel, _, dateien in os.walk(TABELLE_ORDNER):
        for d in dateien:
            if d.endswith(".cs"):
                t = lesen(os.path.join(wurzel, d))
                if re.search(r"\bclass FigurTabelle\b", t):
                    return t
    return ""


def verteilen(zeiten, anzahl=ANZAHL):
    """Liste von anzahl Teilen, je (Summe, [Abschnitte in Reihenfolge der Zuteilung])."""
    teile = [[0.0, []] for _ in range(anzahl)]
    for name, sek in sorted(zeiten.items(), key=lambda x: (-x[1], x[0])):
        ziel = min(range(anzahl), key=lambda i: (round(teile[i][0], 6), i))
        teile[ziel][0] += sek
        teile[ziel][1].append(name)
    return [(round(s, 1), namen) for s, namen in teile]


def fehler_pruefen(zeiten, code, grenzen_ohne, teile, workflow_text=None, anzahl=ANZAHL):
    fehler = []
    for n in sorted(code - set(zeiten)):
        fehler.append("Abschnitt %s steht in FigurPruefung.cs, aber ohne Zeit in figur_teilzeiten.json" % n)
    for n in sorted(set(zeiten) - code):
        fehler.append("figur_teilzeiten.json nennt %s, FigurPruefung.cs hat diesen Abschnitt nicht" % n)
    for n in grenzen_ohne:
        fehler.append("Grenze(\"%s\") in FigurPruefung.cs ist kein waehlbarer Abschnitt" % n)
    for n, s in sorted(zeiten.items()):
        if not (s >= 0):
            fehler.append("Zeit von %s ist keine Zahl >= 0 (%r)" % (n, s))
    gesehen = {}
    for i, (_, namen) in enumerate(teile, 1):
        for n in namen:
            gesehen.setdefault(n, []).append(i)
    for n in sorted(set(zeiten) | code):
        if len(gesehen.get(n, [])) != 1:
            fehler.append("Abschnitt %s in %d Teilen (soll genau 1)" % (n, len(gesehen.get(n, []))))
    for i, (_, namen) in enumerate(teile, 1):
        if not namen:
            fehler.append("Teil %d ist leer" % i)
    if workflow_text is not None:
        block = re.search(r"\n  figuren-teil:\n(.*?)\n  [a-z-]+:\n", workflow_text, re.S)
        if not block:
            fehler.append("godot_spiel.yml: Job figuren-teil fehlt")
        else:
            b = block.group(1)
            nummern = [int(x) for x in re.findall(r"^\s*-?\s*teil:\s*(\d+)\s*$", b, re.M)]
            inline = re.search(r"teil:\s*\[([0-9,\s]+)\]", b)
            if inline:
                nummern += [int(x) for x in inline.group(1).split(",") if x.strip()]
            if sorted(nummern) != list(range(1, anzahl + 1)):
                fehler.append("godot_spiel.yml: Matrix teil ist %s, soll 1..%d" % (sorted(nummern), anzahl))
            if "figurteile.py teil" not in b:
                fehler.append("godot_spiel.yml: Job figuren-teil holt seine Liste nicht von figurteile.py teil")
            if re.search(r"^\s*abschnitte:", b, re.M):
                fehler.append("godot_spiel.yml: Liste abschnitte steht noch von Hand im Job figuren-teil")
    return fehler


def pruefen():
    zeiten = zeiten_laden()
    code, grenzen_ohne = abschnitte_im_code(lesen(PRUEFUNG), tabelle_text())
    teile = verteilen(zeiten)
    fehler = fehler_pruefen(zeiten, code, grenzen_ohne, teile, lesen(WORKFLOW))
    zeigen(teile)
    for f in fehler:
        print("FEHLER: " + f)
    if fehler:
        return 1
    print("FIGURTEILE OK: %d Abschnitte in %d Teilen, je genau einmal" % (len(code), len(teile)))
    return 0


def zeigen(teile):
    gesamt = sum(s for s, _ in teile)
    for i, (s, namen) in enumerate(teile, 1):
        print("Teil %d: %.1f s (%.0f %%): %s" % (i, s, 100.0 * s / gesamt if gesamt else 0, ",".join(namen)))
    if teile and min(s for s, _ in teile) > 0:
        print("Abstand groesster/kleinster Teil: %.1f %%" % (100.0 * (max(s for s, _ in teile) / min(s for s, _ in teile) - 1)))


def selbsttest():
    fehler = []

    def soll(wahr, text):
        if not wahr:
            fehler.append(text)

    # 1. feste Verteilung (Werte godot_spiel 71): gleichmaessig, jeder Abschnitt genau einmal, fest
    z = {"arm_mann": 815, "nacken": 694, "arm_frau": 637, "kern": 233, "ich_sicht": 193, "hand_luecke": 136,
         "haaransatz": 91, "oberteil": 67, "knoechel": 53, "radler": 10, "saum": 3}
    t = verteilen(z)
    soll([n for _, n in t] == [["arm_mann", "hand_luecke", "knoechel"], ["nacken", "ich_sicht", "oberteil", "radler"],
                               ["arm_frau", "kern", "haaransatz", "saum"]], "feste Verteilung anders: %s" % t)
    soll(verteilen(dict(reversed(list(z.items())))) == t, "Verteilung haengt von der Reihenfolge der Datei ab")
    soll(max(s for s, _ in t) / min(s for s, _ in t) < 1.1, "Teile ungleich: %s" % t)
    pr = 'Abschnitt("nacken", x) Abschnitt("saum", x) Teil("kern") Teil("arm_" + k) Grenze("kern") Grenze("kern_2")'
    tab = 'Koerper = [("mann", "Male"), ("frau", "Female")];'
    code, ohne = abschnitte_im_code(pr, tab)
    soll(code == {"nacken", "saum", "kern", "arm_mann", "arm_frau"} and ohne == [], "Abschnitte im Code falsch: %s %s" % (code, ohne))
    zz = {"nacken": 5, "saum": 1, "kern": 3, "arm_mann": 4, "arm_frau": 4}
    wf = "jobs:\n  figuren-teil:\n    matrix:\n      teil: [1, 2, 3]\n    run: x $(python3 -I werkzeuge/ci/figurteile.py teil 1)\n  figuren:\n"
    soll(fehler_pruefen(zz, code, ohne, verteilen(zz), wf) == [], "gueltiger Fall rot: %s" % fehler_pruefen(zz, code, ohne, verteilen(zz), wf))
    # Gegenproben: jede muss rot sein
    gegen = [
        ("Abschnitt ohne Zeit", dict((k, v) for k, v in zz.items() if k != "saum"), code, ohne, None, wf),
        ("Zeit ohne Abschnitt", dict(zz, alt=1), code, ohne, None, wf),
        ("neuer Koerper ohne Zeit", zz, abschnitte_im_code(pr, tab.replace("];", ', ("kind", "Kid")];'))[0], ohne, None, wf),
        ("Grenze ohne Abschnitt", zz, code, ["fremd"], None, wf),
        ("Abschnitt doppelt", zz, code, ohne, [(1, ["nacken", "saum"]), (1, ["saum", "kern"]), (1, ["arm_mann", "arm_frau"])], wf),
        ("Abschnitt fehlt in den Teilen", zz, code, ohne, [(1, ["nacken"]), (1, ["kern"]), (1, ["arm_mann", "arm_frau"])], wf),
        ("Workflow mit Hand-Liste", zz, code, ohne, None, wf.replace("    run:", "    abschnitte: \"a\"\n    run:")),
        ("Workflow nur 2 Teile", zz, code, ohne, None, wf.replace("[1, 2, 3]", "[1, 2]")),
        ("Workflow ohne Werkzeug", zz, code, ohne, None, wf.replace("figurteile.py teil", "liste")),
    ]
    for name, zg, cg, og, tg, wg in gegen:
        f = fehler_pruefen(zg, cg, og, tg if tg is not None else verteilen(zg), wg)
        soll(f != [], "Gegenprobe '%s' nicht rot" % name)
    # 2. echte Dateien: pruefen gruen
    if os.path.exists(PRUEFUNG):
        echt = fehler_pruefen(zeiten_laden(), *abschnitte_im_code(lesen(PRUEFUNG), tabelle_text()), verteilen(zeiten_laden()), lesen(WORKFLOW))
        soll(echt == [], "echte Dateien rot: %s" % echt)
    for f in fehler:
        print("FEHLER: Selbsttest figurteile: " + f)
    if fehler:
        return 1
    print("Selbsttest gruen: figurteile (%d Gegenproben rot)" % len(gegen))
    return 0


def main(argv):
    if len(argv) >= 2 and argv[1] == "teil" and len(argv) in (3, 4):
        anzahl = int(argv[3]) if len(argv) == 4 else ANZAHL
        n = int(argv[2])
        if not 1 <= n <= anzahl:
            print("FEHLER: Teil %d gibt es nicht (1..%d)" % (n, anzahl), file=sys.stderr)
            return 2
        print(",".join(verteilen(zeiten_laden(), anzahl)[n - 1][1]))
        return 0
    if len(argv) in (2, 3) and argv[1] == "zeigen":
        zeigen(verteilen(zeiten_laden(), int(argv[2]) if len(argv) == 3 else ANZAHL))
        return 0
    if argv[1:] == ["pruefen"]:
        return pruefen()
    if argv[1:] == ["selbsttest"]:
        return selbsttest()
    print(__doc__)
    return 2


if __name__ == "__main__":
    sys.exit(main(sys.argv))
