# FISI-Saetze "Pruefung 2026" (Teil-Thread L-B, Weisungen L-06/L-08, Format-Blatt L-A-01).
# Je Satz eine Datei si_<bereich>_<nn>.json ({"format": 7, "saetze": [ein Satz]}). Ein weiterer Satz = nur eine neue Datei.
#   python3 -I si_saetze.py pruefen [<repo>]        prueft alle si_*.json nach Format-Blatt Abschnitt 1-4 (ohne Lader)
#   python3 -I si_saetze.py zusammen <ziel> [<repo>] schreibt alle Saetze nach Kennung geordnet in eine Datei (fuer L)
# Die volle Ladepruefung macht der Lader (Saetze2026Tests); dieses Skript prueft zusaetzlich Firmen gegen den alten Bestand.
import glob, json, os, re, sys

HIER = os.path.dirname(os.path.abspath(__file__))
SPANNEN = {  # Bereich: (P. je Aufgabe, TA je Aufgabe, hoechstens Eintraege, P. je TA, Englisch-Anlagen)
    "b1": ((21, 28), (4, 8), 12, (2, 12), (1, 1)),
    "b2": ((21, 29), (5, 11), 12, (2, 7), (1, 3)),
}
KENNUNG = re.compile(r"^si_(b1|b2)_([0-9]{2})$")


def operator_ok(op, p, n):
    return {
        "nennen": 2 <= n <= 6 and p == n,
        "beschreiben": 1 <= n <= 3 and 2 * n <= p <= 3 * n,
        "erlaeutern": 1 <= n <= 3 and 2 * n <= p <= 3 * n,
        "begruenden": n in (1, 2) and p == 3 * n,
        "ermitteln": 2 <= p <= 6,
        "berechnen": 2 <= p <= 6,
        "ergaenzen": 3 <= p <= 18,
        "erstellen": 3 <= p <= 20,
        "zeichnen": 3 <= p <= 20,
        "skizzieren": 3 <= p <= 20,
        "korrigieren": 2 <= p <= 8,
        "vergleichen": 4 <= p <= 8,
    }.get(op, False)


def form_ok(t):
    a = t["antwort"]
    hinweise = sum(h["punkte"] for h in t.get("hinweise", []))
    f = a["form"]
    if f == "zeilen":
        return hinweise == t["punkte"]
    if f == "angaben":
        return t["punkte"] % t.get("angaben", 1) == 0 and not t.get("hinweise")
    if f == "rechnen":
        return 1 <= a["punkte_ergebnis"] <= t["punkte"] and hinweise == t["punkte"] - a["punkte_ergebnis"]
    if f == "tabelle":
        return sum(z.get("punkte", 1) for r in a["zeilen"] for z in r if isinstance(z, dict)) == t["punkte"]
    if f == "luecke":
        return sum(x["punkte"] for x in a["felder"]) == t["punkte"]
    if f == "auswahl":
        return not t.get("hinweise") and len(a["richtig"]) >= 1
    if f == "schreibtischtest":
        return True  # Punkte prueft der Lader (offene Zellen)
    # Neue Formen Format 7 (Format-Blatt L-A-01 Abschnitt 6)
    if f == "zeichnen":
        return t["operator"] in ("zeichnen", "erstellen", "skizzieren") and hinweise == t["punkte"]
    if f in ("skizze", "relational"):
        return hinweise == t["punkte"]
    if f == "achsen":
        return 1 <= a["punkte_werte"] <= t["punkte"] and hinweise == t["punkte"] - a["punkte_werte"]
    if f == "netzplan":
        pfeile = a.get("punkte_pfeile", 0)
        if (a["modus"] == "werte") != (pfeile == 0):
            return False
        return not t.get("hinweise") and pfeile + a["punkte_werte"] + a.get("punkte_pfad", 0) == t["punkte"]
    if f == "sql":
        return 1 <= a["punkte_ergebnis"] <= t["punkte"] and hinweise == t["punkte"] - a["punkte_ergebnis"]
    return False


def saetze_laden():
    dateien = sorted(glob.glob(os.path.join(HIER, "si_*.json")))
    erg = []
    for d in dateien:
        inhalt = json.load(open(d, encoding="utf-8"))
        erg.append((os.path.basename(d), inhalt))
    return erg


def alte_firmen(repo):
    p = os.path.join(repo, "inhalte_csharp", "lernen", "pruefungssaetze.json")
    if not os.path.exists(p):
        return set()
    return {s["firma"] for s in json.load(open(p, encoding="utf-8"))["saetze"]}


def pruefen(repo):
    fehler = []
    firmen = {}
    alt = alte_firmen(repo)
    for name, inhalt in saetze_laden():
        def f(m):
            fehler.append(name + ": " + m)
        if inhalt.get("format") != 7 or len(inhalt.get("saetze", [])) != 1:
            f("braucht format 7 und genau einen Satz")
            continue
        s = inhalt["saetze"][0]
        k = KENNUNG.match(s.get("kennung", ""))
        if not k or int(k.group(2)) < 21 or name != s["kennung"] + ".json":
            f("Kennung si_b1_nn/si_b2_nn mit nn ab 21, gleich dem Dateinamen")
            continue
        b = k.group(1)
        (pa, ta, emax, pta, eng) = SPANNEN[b]
        if s.get("fachrichtung") != "si" or s.get("bereich") != b or s.get("aufbau") != "2026" or s.get("minuten") != 90:
            f("fachrichtung si, bereich passend, aufbau 2026, minuten 90")
        th = s.get("themen", [])
        if len(th) != 4 or any(not x or len(x) > 24 for x in th):
            f("themen: genau 4, je hoechstens 24 Zeichen")
        if s["firma"] in firmen or s["firma"] in alt:
            f("Firma doppelt oder im alten Bestand: " + s["firma"])
        firmen[s["firma"]] = name
        aufg = s["aufgaben"]
        if len(aufg) != 4 or sum(a["punkte"] for a in aufg) != 100:
            f("4 Aufgaben mit zusammen 100 Punkten")
        benutzt = set()
        eng_punkte = 0
        for i, a in enumerate(aufg, 1):
            if not pa[0] <= a["punkte"] <= pa[1]:
                f("Aufgabe %d: %d Punkte ausserhalb %s" % (i, a["punkte"], pa))
            teile = a["teile"]
            if sum(t["punkte"] for t in teile) != a["punkte"]:
                f("Aufgabe %d: Teile ergeben nicht die Punkte" % i)
            gruppen = {}
            for t in teile:
                gruppen.setdefault(t["nr"][0], 0)
                gruppen[t["nr"][0]] += t["punkte"]
                if t["punkte"] < 2:
                    f("Aufgabe %d %s): Eintrag unter 2 Punkten" % (i, t["nr"]))
                if not operator_ok(t["operator"], t["punkte"], t.get("angaben", 1)):
                    f("Aufgabe %d %s): Operator %s mit %d Punkten" % (i, t["nr"], t["operator"], t["punkte"]))
                if not form_ok(t):
                    f("Aufgabe %d %s): Punkte der Antwortform passen nicht" % (i, t["nr"]))
                if not t.get("loesung"):
                    f("Aufgabe %d %s): Musterloesung fehlt" % (i, t["nr"]))
                benutzt.update(t.get("anlagen", []))
                if t.get("englisch"):
                    eng_punkte += t["punkte"]
            if not ta[0] <= len(gruppen) <= ta[1] or len(teile) > emax:
                f("Aufgabe %d: %d TA / %d Eintraege ausserhalb %s / %d" % (i, len(gruppen), len(teile), ta, emax))
            for g, p in gruppen.items():
                if not pta[0] <= p <= pta[1]:
                    f("Aufgabe %d TA %s: %d Punkte ausserhalb %s" % (i, g, p, pta))
        nrn = [x["nr"] for x in s["anlagen"]]
        if len(set(nrn)) != len(nrn) or set(nrn) - benutzt:
            f("Anlagen doppelt oder unbenutzt: %s" % sorted(set(nrn) - benutzt))
        e = sum(1 for x in s["anlagen"] if x["art"] == "englisch")
        if not eng[0] <= e <= eng[1] or eng_punkte == 0 or eng_punkte > 12:
            f("Englisch: %d Anlagen, %d Punkte (erlaubt %s Anlagen, Teile 1-12 Punkte)" % (e, eng_punkte, eng))
    return fehler


def main():
    if len(sys.argv) >= 2 and sys.argv[1] == "pruefen":
        repo = sys.argv[2] if len(sys.argv) > 2 else os.path.join(HIER, "..", "..", "..")
        fehler = pruefen(repo)
        for x in fehler:
            print("FEHLER " + x)
        print("%d Saetze, %d Fehler" % (len(saetze_laden()), len(fehler)))
        return 1 if fehler else 0
    if len(sys.argv) >= 3 and sys.argv[1] == "zusammen":
        saetze = sorted((i["saetze"][0] for _, i in saetze_laden()), key=lambda s: s["kennung"])
        with open(sys.argv[2], "w", encoding="utf-8") as d:
            json.dump({"format": 7, "saetze": saetze}, d, ensure_ascii=False, indent=1)
            d.write("\n")
        print("%d Saetze nach %s" % (len(saetze), sys.argv[2]))
        return 0
    print(__doc__ or "Aufruf: pruefen [<repo>] | zusammen <ziel> [<repo>]")
    return 2


if __name__ == "__main__":
    sys.exit(main())
