#!/usr/bin/env python3
"""Update "Pruefung 2026" (A 1.54.0, Weisungen L-05/L-06/L-29, Loeschliste Fi anlagen/L-05_Loeschliste_Pruefung_2026.md):
inhalte_csharp/lernen/pruefungssaetze.json auf Format 7 heben, die alten Saetze S1-S4 im Text loeschen (in geloescht.json
eintragen, Stelle = Stelle VOR dem Loeschen) und die 30 neuen Saetze aus werkzeuge/inhalte/saetze_2026 hinten anhaengen.
    python3 -I werkzeuge/inhalte/pruefung2026.py <repo>
Einmalig: laeuft nur auf der Datei im Format 6 (= tests/Lerninhalte/echt/pruefungssaetze_format6.json, bytegleich).
S1 = Fassung 1 von alle_ap1_03, alle_ap1_05, ae_b2_09 (Fassung 2 steht in der Datei); S2 = FISI si_b1_01-06, si_b2_01-05;
S3 = FIDP dpa_b1/b2_01-05; S4 = FIDV dv_b1/b2_01-05. Die neue Datei ist bis auf den Kopf und die geloeschten Eintraege
bytegleich mit der alten, die neuen Saetze stehen hinten in der Reihenfolge FISI, FIDP, FIDV je B1, B2.
"""
import hashlib
import json
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from loeschliste import im_text_loeschen, lesen, schreiben  # noqa: E402

DATUM = "2026-12-08"
WEISUNG = "L-05"
NEU = [fr + "_" + b + "_" + str(n) for fr in ("si", "dpa", "dv") for b in ("b1", "b2") for n in range(21, 26)]


def grund(s, saetze, stelle):
    kennung = s["kennung"]
    spaeter = [j for j in range(stelle + 1, len(saetze)) if saetze[j]["kennung"] == kennung]
    if spaeter:
        return "S1: Fassung %d, ersetzt durch Fassung %d (Stelle %d)" % (s.get("fassung", 1), saetze[spaeter[-1]].get("fassung", 1), spaeter[-1])
    fr = s.get("fachrichtung")
    if fr == "si" and kennung[3:5] in ("b1", "b2") and int(kennung[-2:]) <= 6:
        return "S2: FISI-Satz vor dem Format 2026 (altes Strukturblatt)"
    if fr == "dpa" and int(kennung[-2:]) <= 5:
        return "S3: FIDP-Satz vor dem Format 2026 (ohne eEPK, B1 mit Englisch/Programmieren)"
    if fr == "dv" and int(kennung[-2:]) <= 5:
        return "S4: FIDV-Satz vor dem Format 2026 (B1 Fehlersuche statt Sicherheit/Verfuegbarkeit)"
    return None


def main(repo):
    ordner = os.path.join(repo, "inhalte_csharp", "lernen")
    pfad = os.path.join(ordner, "pruefungssaetze.json")
    with open(pfad, encoding="utf-8", newline="") as f:
        text = f.read()
    kopf6 = '{\n "format": 6,'
    assert text.startswith(kopf6), "Datei ist nicht im Format 6 (schon gelaufen?)"
    saetze = json.loads(text)["saetze"]
    weg = {}
    for i, s in enumerate(saetze):
        g = grund(s, saetze, i)
        if g:
            weg[i] = g
    assert len(weg) == 34, len(weg)
    neu_eintraege = []
    for stelle in sorted(weg):
        s = saetze[stelle]
        roh = json.dumps(s, sort_keys=True, ensure_ascii=False, separators=(",", ":")).encode("utf-8")
        neu_eintraege.append({"datei": "pruefungssaetze", "stelle": stelle, "kennung": s["kennung"], "fassung": s.get("fassung", 1),
                              "hash16": hashlib.sha256(roh).hexdigest()[:16], "fachrichtung": s.get("fachrichtung"),
                              "grund": weg[stelle], "datum": DATUM, "weisung": WEISUNG})
    im_text_loeschen(pfad, set(weg), "saetze")
    # Format 7 im Kopf, dann die neuen Saetze hinten anhaengen (Text wie json.dumps indent=1)
    with open(pfad, encoding="utf-8", newline="") as f:
        text = f.read()
    text = '{\n "format": 7,' + text[len(kopf6):]
    vorher = json.loads(text)
    neue = []
    for kennung in NEU:
        d = lesen(os.path.join(repo, "werkzeuge", "inhalte", "saetze_2026", kennung + ".json"))
        assert d["format"] == 7 and len(d["saetze"]) == 1 and d["saetze"][0]["kennung"] == kennung, kennung
        neue.append(d["saetze"][0])
    ende = text.rindex("]")
    zusatz = "".join(",\n" + "\n".join("  " + z for z in json.dumps(s, ensure_ascii=False, indent=1).split("\n")) for s in neue)
    schluss = text[:ende].rstrip()
    text = schluss + zusatz + "\n " + text[ende:]
    nachher = json.loads(text)
    assert nachher["saetze"] == vorher["saetze"] + neue and nachher["format"] == 7
    assert text == json.dumps(nachher, ensure_ascii=False, indent=1), "Text weicht von json.dumps indent=1 ab"
    with open(pfad, "w", encoding="utf-8", newline="") as f:
        f.write(text)
    geloescht_pfad = os.path.join(ordner, "geloescht.json")
    liste = lesen(geloescht_pfad)
    liste["eintraege"].extend(neu_eintraege)
    schreiben(geloescht_pfad, liste)
    print("geloescht", len(neu_eintraege), "angehaengt", len(neue), "Saetze jetzt", len(nachher["saetze"]))


if __name__ == "__main__":
    main(sys.argv[1])
