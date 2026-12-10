#!/usr/bin/env python3
"""U525 (Weisung P12-760): gemeinsames Werkzeug der Teil-Threads U1-U6 fuer die Uebungsaufgaben im Format 2026.

Aufruf immer aus der Wurzel des Repos mit python3 -I:
  python3 -I werkzeuge/u525/u525.py liste <teil>               Arbeitsliste: alle alten Stellen des Teils (Stelle, Thema, Titel)
  python3 -I werkzeuge/u525/u525.py alt <stelle>               eine alte Aufgabe ganz zeigen (Text und Loesung)
  python3 -I werkzeuge/u525/u525.py pruefen <teil>             Datei des Teils pruefen: Abdeckung, Herkunft, Doppelungen, Spannen
  python3 -I werkzeuge/u525/u525.py pruefdatei <teil> <aus.md> lesbare Pruefdatei fuer Chat (alle Aufgaben mit Musterloesung)

<teil> = ae_b1, ae_b2, dpa_b1, dpa_b2, dv_b1, dv_b2. Die volle Ladepruefung macht das Programm selbst:
  dotnet test --project tests/Lernplattform.Tests -c Release -- --filter-class "Lernplattform.Tests.Uebung2026Tests"
Rueckgabe 0 = ohne Fund, 1 = Funde (jede Zeile beginnt mit FEHLER:).
"""
import json
import re
import sys

LERNEN = "inhalte_csharp/lernen/"
TEILE = ["ae_b1", "ae_b2", "dpa_b1", "dpa_b2", "dv_b1", "dv_b2"]
PUNKTE = (20, 30)   # Nico 2a (U525-02): eine Pruefungsaufgabe 20-30 Punkte
TEILAUFGABEN = (3, 6)  # Hauptteile a, b, c ... (aa/ab zaehlen zu a)


def laden(name):
    with open(LERNEN + name, encoding="utf-8") as f:
        return json.load(f)


def alte_stellen(teil):
    """Alle Stellen (Index in szenarien_ap2.json) der alten Uebungsaufgaben dieses Teils, in Datei-Reihenfolge."""
    fr, b = teil.split("_")
    themen = laden("rahmenplan_zusatz.json")["pruefungsbereiche"][fr][b]["themen"]
    alt = laden("szenarien_ap2.json")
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
        if not re.fullmatch(teil + r"_u[0-9]{1,4}", k):
            funde.append(f"{k}: Kennung muss mit {teil}_u beginnen")
        h = u.get("herkunft")
        if h not in erlaubt:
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
        if not isinstance(p, int) or not PUNKTE[0] <= p <= PUNKTE[1]:
            funde.append(f"{k}: {p} Punkte (Spanne {PUNKTE[0]}-{PUNKTE[1]})")
        elif sum(t.get("punkte", 0) for t in a.get("teile", [])) != p:
            funde.append(f"{k}: Summe der Teilaufgaben ist nicht {p}")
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
        e = alt.get(u["herkunft"], {})
        z += [f"## {u['kennung']} · {a['titel']} · {a['punkte']} Punkte", "",
              f"- Herkunft: Stelle {u['herkunft']} \"{e.get('title', '?')}\" · Thema {u['thema']} · Firma {u.get('firma', '')}",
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
    if len(argv) >= 2 and argv[0] in ("liste", "pruefen", "pruefdatei") and argv[1] not in TEILE:
        print("FEHLER: Teil muss einer von " + ", ".join(TEILE) + " sein")
        return 2
    if len(argv) == 2 and argv[0] == "liste":
        stellen, _ = alte_stellen(argv[1])
        for i, e in stellen:
            print(f"{i}\t{e['theme']}\t{e['title']}")
        print(f"# {len(stellen)} alte Stellen")
        return 0
    if len(argv) == 2 and argv[0] == "alt":
        e = laden("szenarien_ap2.json")[int(argv[1])]
        print(json.dumps(e, ensure_ascii=False, indent=1))
        return 0
    if len(argv) == 2 and argv[0] == "pruefen":
        return pruefen(argv[1])
    if len(argv) == 3 and argv[0] == "pruefdatei":
        return pruefdatei(argv[1], argv[2])
    print(__doc__)
    return 2


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
