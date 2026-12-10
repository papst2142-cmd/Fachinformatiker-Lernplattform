#!/usr/bin/env python3
"""U525 (Weisung P12-760): gemeinsames Werkzeug der Teil-Threads U1-U6 fuer die Uebungsaufgaben im Format 2026.

Aufruf immer aus der Wurzel des Repos mit python3 -I:
  python3 -I werkzeuge/u525/u525.py liste <teil>               Arbeitsliste: alle alten Stellen des Teils (Stelle, Thema, Titel)
  python3 -I werkzeuge/u525/u525.py alt <stelle> [<teil>]      eine alte Aufgabe ganz zeigen (Text und Loesung; si/ap1 mit Teil)
  python3 -I werkzeuge/u525/u525.py pruefen <teil>             Datei des Teils pruefen: Abdeckung, Herkunft, Doppelungen, Spannen
  python3 -I werkzeuge/u525/u525.py pruefdatei <teil> <aus.md> lesbare Pruefdatei fuer Chat (alle Aufgaben mit Musterloesung)
  python3 -I werkzeuge/u525/u525.py regeln <teil> [<von> <bis>] [--ok <datei.json>]
                                                              Skript-Tabelle je A-Regel fuer die Meldung (P12-771 A1, P12-782 A2);
                                                              --ok: eigene Datei {"<Fundtext>": "<Grund>"} fuer von Hand gepruefte Treffer
  python3 -I werkzeuge/u525/u525.py stellen <teil>             schreibt ergebnis/ersatz_ergebnis mit den verlangten Stellen
                                                              (13.5 -> 13.50, P12-779 A5); sonst bleibt die Datei Zeichen fuer Zeichen
  python3 -I werkzeuge/u525/u525.py themen <teil>              Themenliste: je Aufgabe und Teil Operator + Schlagworte, danach die
                                                              aehnlichen Paare der ganzen Datei (UP-08 4, P12-789 F9)
                                                              und die Paare mit gleicher Mechanik (UP-50 2/6)
  python3 -I werkzeuge/u525/u525.py selbsttest                 Gegenprobe je Regel (jede Regel findet ihren eingebauten Fehler)

"pruefen" prueft zusaetzlich die harten Regeln aus regeln.py (Toleranz R-A1/P12-769 A1/P12-782 A1, Punkte je Teilaufgabe
R-A8, Ersatzwert, Vorgabewert, Haekchen-Kern, Punkte im Haekchen, doppelte Einheit, Lader-Form) ueber die ganze Datei.

<teil> = ae_b1, ae_b2, dpa_b1, dpa_b2, dv_b1, dv_b2 (Herkunft = Stelle in inhalte_csharp/lernen/szenarien_ap2.json),
si_b1, si_b2 (Herkunft = Stelle in inhalte/szenarien_ap2.json; IT-Sicherheit steht in beiden Bereichen und wird je Aufgabe
genau einem zugeordnet, P12-764 Frage 1 = a) und ap1 (Herkunft = Stelle in inhalte/szenarien_ap1.json, 24-26 Punkte, 5-10
Eintraege, kennung ap1_u<n>, fachrichtung "alle", bereich "ap1"). Die volle Ladepruefung macht das Programm selbst:
  dotnet test --project tests/Lernplattform.Tests -c Release -- --filter-class "Lernplattform.Tests.Uebung2026Tests"
Rueckgabe 0 = ohne Fund, 1 = Funde (jede Zeile beginnt mit FEHLER:).
"""
import json
import os
import re
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import regeln  # noqa: E402
import selbsttest as gegenprobe  # noqa: E402

LERNEN = "inhalte_csharp/lernen/"
TEILE = ["ae_b1", "ae_b2", "dpa_b1", "dpa_b2", "dv_b1", "dv_b2", "si_b1", "si_b2", "ap1"]
# FISI-Bereiche wie die Probeklausuren (Core/Pruefung/Klausur.cs, Arten Konzeption und Netzwerke)
SI_THEMEN = {
    "b1": ["Storage & RAID", "Virtualisierung", "IT-Sicherheit", "Projektmanagement", "Wirtschaft & Beratung",
           "Systemadministration", "Automatisierung & Skripte"],
    "b2": ["Subnetting & Routing", "Netzwerkdesign", "IT-Sicherheit"],
}
GETEILT = "IT-Sicherheit"
PUNKTE = (20, 30)   # Nico 2a (U525-02): eine Pruefungsaufgabe 20-30 Punkte
TEILAUFGABEN = (3, 6)  # Hauptteile a, b, c ... (aa/ab zaehlen zu a)


def laden(name):
    with open(LERNEN + name, encoding="utf-8") as f:
        return json.load(f)


class Roh(str):
    """Kommazahl genau wie in der Datei geschrieben (fuer die gespeicherten Stellen, P12-779 A5)."""


def roh_stellen(x):
    if isinstance(x, Roh):
        return len(x.split(".")[1]) if "." in x and "e" not in x.lower() else 0
    return 0


def aufgaben_mit_stellen(teil):
    """Aufgaben des Teils; je Rechenfeld zusaetzlich "_stellen" = Nachkommastellen, wie sie in der Datei stehen."""
    daten = laden("uebungsaufgaben_2026_" + teil + ".json")
    with open(LERNEN + "uebungsaufgaben_2026_" + teil + ".json", encoding="utf-8") as f:
        roh = json.load(f, parse_float=Roh)
    for u, ur in zip(daten.get("aufgaben", []), roh.get("aufgaben", [])):
        for t, tr in zip(u.get("aufgabe", {}).get("teile", []), ur.get("aufgabe", {}).get("teile", [])):
            if t.get("antwort", {}).get("form") == "rechnen":
                t["antwort"]["_stellen"] = {k: roh_stellen(tr["antwort"][k]) for k in ("ergebnis", "ersatz_ergebnis") if k in tr["antwort"]}
    return daten.get("aufgaben", [])


def stellen_schreiben(teil):
    """P12-779 A5/UP-02 A1: ergebnis/ersatz_ergebnis mit verlangten Stellen in die Datei schreiben (13.5 -> 13.50, 70 -> 70.00).
    Sonst bleibt jede Zahl Zeichen fuer Zeichen, wie sie war; Format der Datei wie bisher (indent 1, ensure_ascii False)."""
    pfad = LERNEN + "uebungsaufgaben_2026_" + teil + ".json"
    with open(pfad, encoding="utf-8") as f:
        alt = f.read()
    daten = json.loads(alt, parse_float=Roh)
    geaendert = 0
    for u in daten.get("aufgaben", []):
        for t in u.get("aufgabe", {}).get("teile", []):
            an = t.get("antwort", {})
            if an.get("form") != "rechnen":
                continue
            soll, n = regeln.toleranz_soll({k: float(v) for k, v in an.items() if k in ("ergebnis",)} | {"einheit": an.get("einheit", "")},
                                           text(t.get("text", "")))
            if n is None:
                continue
            for k in ("ergebnis", "ersatz_ergebnis"):
                if k in an:
                    neu = Roh(f"{float(an[k]):.{n}f}")
                    if float(neu) != float(an[k]):
                        print(f"FEHLER: {u['kennung']} {t['nr']}: {k} {an[k]} hat mehr als {n} Stellen (erst richtig runden)")
                        return 1
                    if str(an[k]) != neu:
                        an[k] = neu
                        geaendert += 1
    marke = "\u0000ROH\u0000"

    def zahl(x):
        if isinstance(x, Roh):
            return marke + str(x) + marke
        if isinstance(x, dict):
            return {k: zahl(v) for k, v in x.items()}
        if isinstance(x, list):
            return [zahl(v) for v in x]
        return x
    neu = json.dumps(zahl(daten), ensure_ascii=False, indent=1)
    neu = re.sub('"' + re.escape(json.dumps(marke)[1:-1]) + r'([-0-9.eE+]+)' + re.escape(json.dumps(marke)[1:-1]) + '"', r"\1", neu)
    neu += "\n" if alt.endswith("\n") else ""
    if json.loads(neu) != json.loads(alt):
        print("FEHLER: Werte haetten sich geaendert, nichts geschrieben")
        return 1
    with open(pfad, "w", encoding="utf-8") as f:
        f.write(neu)
    print(f"{pfad}: {geaendert} Werte mit verlangten Stellen geschrieben")
    return 0


def alte_liste(teil):
    """Die Datei mit den alten Aufgaben des Teils."""
    if teil == "ap1":
        return json.load(open("inhalte/szenarien_ap1.json", encoding="utf-8"))
    if teil.startswith("si_"):
        return json.load(open("inhalte/szenarien_ap2.json", encoding="utf-8"))
    return laden("szenarien_ap2.json")


def alte_stellen(teil):
    """Alle Stellen (Index in der alten Datei) der alten Uebungsaufgaben dieses Teils, in Datei-Reihenfolge."""
    alt = alte_liste(teil)
    if teil == "ap1":
        themen = sorted({e["theme"] for e in alt})
        return list(enumerate(alt)), themen
    fr, b = teil.split("_")
    if fr == "si":
        themen = SI_THEMEN[b]
        return [(i, e) for i, e in enumerate(alt[:330]) if e.get("theme") in themen], themen
    themen = laden("rahmenplan_zusatz.json")["pruefungsbereiche"][fr][b]["themen"]
    return [(i, e) for i, e in enumerate(alt) if e.get("fachrichtung") == fr and e.get("theme") in themen and not e.get("entfernt")], themen


def text(x):
    if isinstance(x, list):
        return " ".join(text(y) for y in x)
    return str(x)


def hauptteile(aufgabe):
    return sorted({re.match(r"[a-z]", t["nr"]).group(0) for t in aufgabe.get("teile", [])})


def pruefen(teil):
    stellen, themen = alte_stellen(teil)
    erlaubt = {i: e for i, e in stellen}
    daten = laden("uebungsaufgaben_2026_" + teil + ".json")
    funde = []
    gesehen, titel, firmen = {}, {}, {}
    for n, u in enumerate(daten.get("aufgaben", []), 1):
        k = u.get("kennung", f"Nr. {n}")
        if teil == "ap1" and (u.get("fachrichtung"), u.get("bereich")) != ("alle", "ap1"):
            funde.append(f"{k}: AP1 braucht fachrichtung \"alle\" und bereich \"ap1\"")
        if not re.fullmatch(teil + r"_u[0-9]{1,4}", k):
            funde.append(f"{k}: Kennung muss mit {teil}_u beginnen")
        h = u.get("herkunft")
        if "neu" in u:
            # P12-819 (Frage herkunft = b): ganz neue Aufgabe nach Strukturblatt = "neu": true OHNE herkunft; Thema eines des Bereichs
            # (unten), Punkte nach Strukturblatt (unten); "neu" mit herkunft oder "neu" ungleich true ist ein Fund
            if u["neu"] is not True:
                funde.append(f"{k}: \"neu\" darf nur true sein")
            if "herkunft" in u:
                funde.append(f"{k}: neue Aufgabe (\"neu\": true) hat keine herkunft")
        elif h not in erlaubt:
            funde.append(f"{k}: herkunft {h} ist keine alte Stelle dieses Teils")
        elif h in gesehen:
            funde.append(f"{k}: herkunft {h} schon von {gesehen[h]} ersetzt")
        else:
            gesehen[h] = k
            if u.get("thema") != erlaubt[h]["theme"]:
                funde.append(f"{k}: thema muss \"{erlaubt[h]['theme']}\" sein (wie die alte Aufgabe)")
        if u.get("thema") not in themen:
            funde.append(f"{k}: thema gehoert nicht zu {teil}")
        a = u.get("aufgabe", {})
        p = a.get("punkte")
        spanne = (24, 26) if teil == "ap1" else PUNKTE
        if not isinstance(p, int) or not spanne[0] <= p <= spanne[1]:
            funde.append(f"{k}: {p} Punkte (Spanne {spanne[0]}-{spanne[1]})")
        elif sum(t.get("punkte", 0) for t in a.get("teile", [])) != p:
            funde.append(f"{k}: Summe der Teilaufgaben ist nicht {p}")
        if teil == "ap1":
            anz = len(a.get("teile", []))
            if not 5 <= anz <= 10:
                funde.append(f"{k}: {anz} Eintraege (AP1: 5-10)")
        else:
            anz = len(hauptteile(a))
            if not TEILAUFGABEN[0] <= anz <= TEILAUFGABEN[1]:
                funde.append(f"{k}: {anz} Teilaufgaben (Spanne {TEILAUFGABEN[0]}-{TEILAUFGABEN[1]})")
        t = a.get("titel", "").strip().lower()
        if t in titel:
            funde.append(f"{k}: Titel gleich wie {titel[t]}")
        titel.setdefault(t, k)
        f = (u.get("firma") or "").strip().lower()
        if f and f in firmen:
            funde.append(f"{k}: Firma \"{u.get('firma')}\" schon in {firmen[f]} (jede Aufgabe eigene Firma)")
        firmen.setdefault(f, k)
    fehlen = [i for i, _ in stellen if i not in gesehen]
    if teil.startswith("si_"):
        # IT-Sicherheit: jede Stelle genau in einem der beiden FISI-Bereiche
        ander = "si_b2" if teil == "si_b1" else "si_b1"
        try:
            dort = {u.get("herkunft") for u in laden("uebungsaufgaben_2026_" + ander + ".json").get("aufgaben", [])}
        except FileNotFoundError:
            dort = set()
        for h in sorted(set(gesehen) & dort):
            funde.append(f"{gesehen[h]}: herkunft {h} ist auch in {ander} ersetzt (IT-Sicherheit nur in einem Bereich)")
        geteilt = [i for i, e in stellen if e.get("theme") == GETEILT]
        fehlen = [i for i in fehlen if i not in geteilt]
        print(f"{teil}: IT-Sicherheit {sum(1 for i in geteilt if i in gesehen)} hier, {sum(1 for i in geteilt if i in dort)} in {ander}, "
              f"offen {sum(1 for i in geteilt if i not in gesehen and i not in dort)} von {len(geteilt)}")
        stellen = [(i, e) for i, e in stellen if e.get("theme") != GETEILT or i in gesehen]
    harte, _ = regeln.pruefe(aufgaben_mit_stellen(teil), teil)
    for r in regeln.HART:
        funde += [f"{r}: {f}" for f in harte[r]]
    for f in funde:
        print("FEHLER: " + f)
    print(f"{teil}: {len(gesehen)} von {len(stellen)} alten Stellen ersetzt, offen {len(fehlen)}"
          + (f" (erste: {', '.join(map(str, fehlen[:10]))})" if fehlen else ""))
    return 1 if funde else 0


def pruefdatei(teil, aus):
    stellen, _ = alte_stellen(teil)
    alt = dict(stellen)
    daten = laden("uebungsaufgaben_2026_" + teil + ".json")
    z = [f"# Pruefdatei U525 {teil}: {len(daten['aufgaben'])} Uebungsaufgaben im Format 2026", ""]
    for u in daten["aufgaben"]:
        a = u["aufgabe"]
        e = alt.get(u.get("herkunft"), {})
        herkunft = "neu nach Strukturblatt" if u.get("neu") is True else f"Stelle {u.get('herkunft')} \"{e.get('title', '?')}\""
        z += [f"## {u['kennung']} · {a['titel']} · {a['punkte']} Punkte", "",
              f"- Herkunft: {herkunft} · Thema {u['thema']} · Firma {u.get('firma', '')}",
              f"- Ausgangssituation: {text(u.get('ausgangssituation', ''))}", ""]
        for an in u.get("anlagen", []):
            z.append(f"- Anlage {an.get('nr')}: {an.get('titel', '')} ({an.get('art', '')})")
            for zeile in an.get("zeilen", [])[:12]:
                z.append("  - " + " | ".join(map(str, zeile)))
        z += ["", "Einleitung: " + text(a.get("einleitung", "")), ""]
        for t in a.get("teile", []):
            z.append(f"- **{t['nr']}) {t['punkte']} P.** {text(t.get('text', ''))}")
            z.append(f"  - Musterloesung: {text(t.get('loesung', ''))}")
            for h in t.get("hinweise", []):
                z.append(f"  - Bewertung: {h.get('text')} ({h.get('punkte')} P.)")
        z.append("")
    with open(aus, "w", encoding="utf-8") as f:
        f.write("\n".join(z) + "\n")
    print(f"{aus}: {len(daten['aufgaben'])} Aufgaben")
    return 0


def main(argv):
    if len(argv) >= 2 and argv[0] in ("liste", "pruefen", "pruefdatei", "regeln", "stellen", "themen") and argv[1] not in TEILE:
        print("FEHLER: Teil muss einer von " + ", ".join(TEILE) + " sein")
        return 2
    if len(argv) == 2 and argv[0] == "liste":
        stellen, _ = alte_stellen(argv[1])
        for i, e in stellen:
            print(f"{i}\t{e['theme']}\t{e['title']}")
        print(f"# {len(stellen)} alte Stellen")
        return 0
    if len(argv) in (2, 3) and argv[0] == "alt":
        e = alte_liste(argv[2] if len(argv) > 2 else "ae_b1")[int(argv[1])]
        print(json.dumps(e, ensure_ascii=False, indent=1))
        return 0
    if len(argv) == 2 and argv[0] == "pruefen":
        return pruefen(argv[1])
    if argv[:1] == ["regeln"] and len(argv) >= 2:
        rest = argv[2:]
        ok = {}
        if "--ok" in rest:
            i = rest.index("--ok")
            with open(rest[i + 1], encoding="utf-8") as f:
                ok = json.load(f)
            rest = rest[:i] + rest[i + 2:]
        von, bis = (int(rest[0]), int(rest[1])) if len(rest) == 2 else (None, None)
        F, anzahl = regeln.pruefe(aufgaben_mit_stellen(argv[1]), argv[1], von, bis)
        return 1 if regeln.tabelle(F, anzahl, argv[1], ok, von, bis) else 0
    if len(argv) == 2 and argv[0] == "stellen":
        return stellen_schreiben(argv[1])
    if len(argv) == 2 and argv[0] == "themen":
        alle = aufgaben_mit_stellen(argv[1])
        for k, teile in regeln.themen(alle).items():
            print(k + ": " + " | ".join(f"{nr} {op}: {', '.join(sorted(w))}" for nr, op, w in teile))
        paare = regeln.themen_paare(alle)
        print(f"\n# {len(paare)} aehnliche Paare (Themendoppel, von Hand pruefen)")
        for (a, b), w in paare.items():
            print(f"{a} ~ {b}: {', '.join(w)}")
        mp = regeln.mechanik_paare(alle)
        print(f"\n# {len(mp)} Paare mit gleicher Mechanik (UP-50 2/6, jede gegen jede der {len(alle)} Aufgaben, von Hand pruefen)")
        for (a, b), g in mp.items():
            print(f"{a} ~ {b}: {', '.join(g)}")
        return 0
    if argv == ["selbsttest"]:
        return gegenprobe.lauf()
    if len(argv) == 3 and argv[0] == "pruefdatei":
        return pruefdatei(argv[1], argv[2])
    print(__doc__)
    return 2


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
