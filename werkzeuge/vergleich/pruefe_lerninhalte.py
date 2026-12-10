#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
Phase 9 W2 (Weisung P9-5 Punkt 1, Plan Phase 9 Abschnitt 5): unabhaengige
Gegenkontrolle der Ladepruefung von inhalte_csharp/lernen. Erzeugt die
Vergleichswerte G52 (tests/Vergleich/lerninhalte_pruefung.json).

Geschrieben nur aus der Weisung, dem Plan (Abschnitte 5 und 12) und den
Pruefregeln von fisi_core.validate_content; liest keinen C#-Code. Es nimmt
die Lerninhalte (inhalte/, byte-gleich mit v0.63.2) aus dem Repo und die
Fragetexte von QUIZ_QUESTIONS (mit den im Programm erzeugten Aufgaben, die
ebenfalls eindeutig bleiben muessen) aus tests/Vergleich/quiz_python.json.
Welle Sammelliste 217 (Weisung P12-14): seitdem ohne Python-Linie; die
eingefrorene Liste erzeugte einmalig erzeuge_quiz_python.py. Eine neue G52
ist eine Sollwert-Aenderung (tests/Vergleich/AENDERUNGEN_SOLLWERTE.md).

Inhalt:
  echt    - Meldungen fuer die echten Dateien in inhalte_csharp/lernen
  probe   - Meldungen fuer die Probe-Inhalte in tests/Lerninhalte/probe
  faelle  - je Fehlerfall aus tests/Lerninhalte/faelle.json die Meldungen
  sichten - je Fachrichtung die Zahl der sichtbaren Inhalte (echt und Probe)
  einteilung - Zahl der Eintraege je Art und Wert in einteilung_bisher.json
  pruefungssaetze - seit Sollwert-Aenderung Nr. 18 (Welle W3 A 0.79.0, Weisung P12-267): die Saetze der
            Pruefung im echten Format (inhalte_csharp/lernen/pruefungssaetze.json), unabhaengig vom C#-Lader
            gelesen: Kennungen, die die Grundregeln verletzen (fehler), je gueltigem Satz Kopfdaten und
            Zaehlwerte (saetze) und je Fachrichtung die sichtbaren Saetze je Bereich (sichten; AP1 gilt fuer
            alle Fachrichtungen, AP2 nur fuer die eigene)
            Seit Sollwert-Aenderung Nr. 22 (A 0.94.0, Weisung P12-304): FIAE-Satzpaare ("aufbau": "paar",
            Strukturblatt Abschnitt 7) mit eigenen Grundregeln und Paarpruefung; je Satz dazu aufbau und die
            Punkte je Gebiet; Saetze, die lernen/ausschluss.json ausschliesst (Stelle und Kennung), stehen in
            "ausgeschlossen" und fehlen in den sichten (sie bleiben fuer offene Laeufe geladen)
            Seit Sollwert-Aenderung Nr. 24 (A 1.8.0, Weisung P12-372): Format 4 mit neuer Fassung eines Satzes
            ("fassung": n, dieselbe Kennung hinten angehaengt, ersetzt die vorige an ihrer Stelle); je Satz mit
            Fassung ueber 1 dazu "fassung"
            Seit Sollwert-Aenderung Nr. 28 (A 1.18.0, L0, Weisung P12-424): inhalte/umbenennungen.json ist weg, die
            alten Fragetexte stehen nur noch in src/Lernplattform.Core/Daten/alte_fragetexte.json (gleicher Aufbau
            "karte"/"quiz", nur fuer das Umschreiben des Lernstands beim Start); lernen/ausschluss.json gibt es
            nicht mehr (geloeschte Eintraege stehen in lernen/geloescht.json), fehlt sie, schliesst sie nichts aus;
            die sichten stehen nach Kennung geordnet (so stand eine neue Fassung bisher an der Stelle der alten;
            seit die alte geloescht ist, steht die neue allein hinten in der Datei)

Aufruf (Python 3.12, nur Standardbibliothek):
  python3 -I werkzeuge/vergleich/pruefe_lerninhalte.py <repo> <ziel.json>
"""
import copy
import json
import os
import sys

FACHRICHTUNGEN = ["si", "ae", "dpa", "dv"]
ABSCHNITT = {"si": "C", "ae": "B", "dpa": "D", "dv": "E"}
# Fachrichtung.cs (Spezifikation P4-5, Tabelle 1): Art und Kurzname der Bereiche b1/b2
BEREICHE = {
    "ae": {"b1": ("softwareprodukt", "Softwareprodukt"), "b2": ("algorithmen", "Algorithmen")},
    "dpa": {"b1": ("prozessanalyse", "Prozessanalyse"), "b2": ("datenqualitaet", "Datenqualität")},
    "dv": {"b1": ("diagnose", "Diagnose"), "b2": ("betrieb", "Betrieb")},
}
KATEGORIEN = {"netzwerk", "sicherheit", "systeme", "wirtschaft", "datenbanken"}
FB_REIHE = ["netzwerk", "sicherheit", "systeme", "wirtschaft", "datenbanken"]
AP2_THEMEN = ["Subnetting & Routing", "IT-Sicherheit", "Storage & RAID", "Netzwerkdesign", "Wirtschaft & Beratung"]
THEMEN_BLOCK = {"Virtualisierung": "Storage & RAID", "Projektmanagement": "Wirtschaft & Beratung",
                "Systemadministration": "Storage & RAID", "Automatisierung & Skripte": "Storage & RAID",
                "Arbeitsplatz einrichten: Bedarf, Beschaffung, Übergabe": "Projektplanung"}
LISTEN = [  # Datei, Pflichtfelder, Auswahl, Tabelle in alte_fragetexte.json, Felder, die Listen sein muessen
    ("karteikarten", ("cat", "q", "a", "a_full", "options"), True, "karte", ("rahmenplan", "options")),
    ("quizfragen", ("cat", "q", "a", "exp", "options"), True, "quiz", ("rahmenplan", "options")),
    ("szenarien_ap2", ("cat", "title", "theme", "text", "solution"), False, None, ("rahmenplan",)),
    ("projektarbeiten", ("cat", "title", "branche", "schwierigkeit", "ausgangssituation", "auftrag",
                         "rahmenbedingungen", "aufgaben", "hinweise"), False, None,
     ("rahmenplan", "rahmenbedingungen", "aufgaben", "hinweise")),
]
# Phase 10 W2 (Weisung P10-1): neue Fragen fuers Fachgespraech in lernen/fachgespraech.json
FACHFRAGE_FELDER = ("id", "q", "hinweis")


def lesen(pfad):
    with open(pfad, encoding="utf-8") as datei:
        return json.load(datei)


def py(wert):
    """'%s' % wert fuer die Meldungen; Listen und Objekte als kompaktes JSON (Phase 10 W2, Sammelliste 173)."""
    if isinstance(wert, (list, dict)):
        return json.dumps(wert, ensure_ascii=False, separators=(",", ":"))
    if wert is None:
        return "None"
    if isinstance(wert, bool):
        return "True" if wert else "False"
    return str(wert)


def text_oder_leer(wert):
    return wert if isinstance(wert, str) and wert else ""


def schluessel(eintrag):
    return (text_oder_leer(eintrag.get("q")) or text_oder_leer(eintrag.get("title"))).strip().lower()


def als_liste(wert):
    return wert if isinstance(wert, list) else []


def pools(zusatz, fr):
    if fr == "si":
        return list(AP2_THEMEN)
    teil = ((zusatz.get("pruefungsbereiche") or {}).get(fr) or {})
    erg = []
    for rolle in ("b1", "b2"):
        themen = (teil.get(rolle) or {}).get("themen")
        if isinstance(themen, list):
            erg.extend(py(t) for t in themen)
    return erg


def ausgeschlossen(lernen, datei, stelle, e):
    """Phase 11 FW5b (Sammelliste 181): Eintrag laut lernen/ausschluss.json nicht mehr gezogen (Datei, Stelle ab 0,
    genau der Text von q; wie Lerninhalte.Ausgeschlossen)."""
    return any(a["datei"] == datei and a["stelle"] == stelle and isinstance(e.get("q"), str) and e["q"] == a["q"]
               for a in (lernen.get("ausschluss") or {}).get("eintraege") or [])


def entfernt(e):
    """U525 (P12-819): Platzhalter {"fachrichtung": fr, "entfernt": true} einer ersetzten alten Uebungsaufgabe; er haelt nur die
    Stelle, wird nicht geprueft und nicht gezaehlt (wie Lerninhalt.Entfernt)."""
    return isinstance(e, dict) and e.get("entfernt") is True


def entfernt_bisher(lernen):
    """U525: Stellen (datei, stelle) der bisherigen Inhalte aus lernen/entfernt_bisher.json (FISI- und AP1-Szenarien), die eine
    Uebungsaufgabe 2026 ersetzt; sie zaehlen in keiner Sicht (wie Lerninhalte.EntferntBisher)."""
    return {(b["datei"], b["stelle"]) for b in (lernen.get("entfernt_bisher") or {}).get("eintraege") or []}


def pruefen(bisher, quiz_alle, lernen, umbenennungen):
    """lernen: {name: inhalt} der Dateien in inhalte_csharp/lernen (fehlt = nicht da)."""
    zusatz = lernen.get("rahmenplan_zusatz") or {}
    themen_bisher = bisher["themen"]["themen"]
    themen_neu = (lernen.get("themen") or {}).get("themen") or {}
    alle_themen = {fb: [t["id"] for t in themen_bisher.get(fb, [])] + [t["id"] for t in themen_neu.get(fb, [])]
                   for fb in FB_REIHE}
    neue_themen = {}
    for fb in FB_REIHE:
        for t in themen_neu.get(fb, []):
            fr = t.get("fachrichtung")
            neue_themen[t["id"]] = fr if isinstance(fr, str) else None
    punkte_plan = bisher["rahmenplan"]["punkte"]
    punkt_ids = {p["id"] for p in punkte_plan}
    meldungen = []
    for datei, felder, auswahl, tabelle, listenfelder in LISTEN:
        alte = quiz_alle if datei == "quizfragen" else bisher[datei]
        gesehen = {schluessel(e) for e in alte}
        alte_texte = {t.strip().lower() for t in (umbenennungen.get(tabelle) or {})} if tabelle else set()
        for k, e in enumerate(lernen.get(datei) or [], start=1):
            if ausgeschlossen(lernen, datei, k - 1, e) or entfernt(e):
                continue
            wo = "lernen/%s.json Nr. %d" % (datei, k)
            for feld in listenfelder:
                if feld in e and not isinstance(e[feld], list):
                    meldungen.append("%s: Feld '%s' ist keine Liste" % (wo, feld))
            for feld in felder + ("fachrichtung",):
                if not e.get(feld):
                    meldungen.append("%s: Feld '%s' fehlt oder ist leer" % (wo, feld))
            fr = e.get("fachrichtung")
            gueltig = fr if isinstance(fr, str) and fr in FACHRICHTUNGEN else ""
            if fr and not gueltig:
                meldungen.append("%s: unbekannte Fachrichtung '%s'" % (wo, py(fr)))
            s = schluessel(e)
            if s in gesehen:
                meldungen.append("%s: doppelt vorhanden (%s)" % (wo, s[:60]))
            gesehen.add(s)
            if tabelle and s in alte_texte:
                meldungen.append("%s: Fragetext steht als alter Text in alte_fragetexte.json" % wo)
            if auswahl:
                optionen = als_liste(e.get("options"))
                if len(optionen) != 4 or len({json.dumps(o, ensure_ascii=False) for o in optionen}) != 4:
                    meldungen.append("%s: braucht genau 4 verschiedene Antworten" % wo)
                if e.get("a") not in optionen:
                    meldungen.append("%s: richtige Antwort steht nicht in den Optionen" % wo)
            thema = e.get("thema")
            if not (isinstance(thema, str) and thema in alle_themen.get(e.get("cat"), [])):
                meldungen.append("%s: Thema '%s' fehlt oder gehoert nicht zum Fachbereich" % (wo, py(thema)))
            elif thema in neue_themen and neue_themen[thema] != gueltig:
                meldungen.append("%s: Thema '%s' gehoert zu einer anderen Fachrichtung" % (wo, thema))
            if datei == "szenarien_ap2":
                theme = e.get("theme")
                if gueltig == "si":
                    passt = isinstance(theme, str) and THEMEN_BLOCK.get(theme, theme) in AP2_THEMEN
                else:
                    passt = isinstance(theme, str) and theme in pools(zusatz, gueltig)
                if not passt:
                    meldungen.append("%s: unbekanntes Thema '%s' (Themen der Prüfungsbereiche)" % (wo, py(theme)))
            if datei == "projektarbeiten" and len(als_liste(e.get("aufgaben"))) != len(als_liste(e.get("hinweise"))):
                meldungen.append("%s: je Aufgabe wird genau ein Hinweis gebraucht" % wo)
            for punkt in als_liste(e.get("rahmenplan")):
                if punkt not in punkt_ids:
                    meldungen.append("%s: unbekannter Rahmenplan-Punkt %s" % (wo, py(punkt)))

    fragen_alt = bisher["fachgespraech"]["fragen"]
    kennungen = {f["id"] for f in fragen_alt}
    gesehen = {f["q"].strip().lower() for f in fragen_alt}
    for k, e in enumerate((lernen.get("fachgespraech") or {}).get("fragen") or [], start=1):
        wo = "lernen/fachgespraech.json Nr. %d" % k
        for feld in FACHFRAGE_FELDER + ("fachrichtung",):
            if not e.get(feld):
                meldungen.append("%s: Feld '%s' fehlt oder ist leer" % (wo, feld))
        fr = e.get("fachrichtung")
        if fr and not (isinstance(fr, str) and fr in FACHRICHTUNGEN):
            meldungen.append("%s: unbekannte Fachrichtung '%s'" % (wo, py(fr)))
        cat = e.get("cat")
        if cat and not (isinstance(cat, str) and cat in KATEGORIEN):
            meldungen.append("%s: unbekannter Fachbereich '%s'" % (wo, py(cat)))
        if e.get("id"):
            kennung = py(e["id"])
            if kennung in kennungen:
                meldungen.append("%s: Kennung %s doppelt" % (wo, kennung))
            kennungen.add(kennung)
        s = text_oder_leer(e.get("q")).strip().lower()
        if s in gesehen:
            meldungen.append("%s: doppelt vorhanden (%s)" % (wo, s[:60]))
        gesehen.add(s)

    gesehen = set()
    for fb in FB_REIHE:
        for tid in alle_themen[fb]:
            neu = tid in neue_themen
            if tid in gesehen and neu:
                meldungen.append("lernen/themen.json %s: Thema doppelt" % tid)
            gesehen.add(tid)
            if neu and neue_themen[tid] not in FACHRICHTUNGEN:
                meldungen.append("lernen/themen.json %s: unbekannte Fachrichtung '%s'" % (tid, py(neue_themen[tid])))

    datei = "rahmenplan_zusatz.json"
    lernfelder = {f["id"] for f in bisher["rahmenplan"]["lernfelder"]}
    for f in zusatz.get("lernfelder") or []:
        fid, fr = py(f.get("id")), py(f.get("fachrichtung"))
        if fid in lernfelder:
            meldungen.append("%s: Lernfeld %s doppelt" % (datei, fid))
        lernfelder.add(fid)
        if fr == "si" or fr not in ABSCHNITT:
            meldungen.append("%s: Lernfeld %s: unbekannte Fachrichtung %s" % (datei, fid, fr))
        elif py(f.get("abschnitt")) != ABSCHNITT[fr]:
            meldungen.append("%s: Lernfeld %s: Abschnitt passt nicht zur Fachrichtung" % (datei, fid))
        if not f.get("titel") or not f.get("beleg"):
            meldungen.append("%s: Lernfeld %s: Titel oder Beleg fehlt" % (datei, fid))
    zuordnung = zusatz.get("ap2") or {}
    pruefung = zusatz.get("pruefungsbereiche") or {}
    for fr in ("ae", "dpa", "dv"):
        abschnitt = ABSCHNITT[fr]
        erlaubt = [BEREICHE[fr]["b1"][1], BEREICHE[fr]["b2"][1], "Projekt", "WiSo"]
        eigene = zuordnung.get(fr) or {}
        for pid, eintrag in eigene.items():
            punkt = next((p for p in punkte_plan if p["id"] == pid), None)
            if punkt is None or punkt["abschnitt"] != abschnitt:
                meldungen.append("%s: AP2 %s %s: Punkt fehlt oder gehoert nicht zu Abschnitt %s" % (datei, fr, pid, abschnitt))
            bereiche = [py(b) for b in (eintrag or {}).get("bereiche") or []]
            if not bereiche:
                meldungen.append("%s: AP2 %s %s: ohne Prüfungsbereich" % (datei, fr, pid))
            for b in bereiche:
                if b not in erlaubt:
                    meldungen.append("%s: AP2 %s %s: unbekannter Prüfungsbereich %s" % (datei, fr, pid, b))
            if not (eintrag or {}).get("beleg"):
                meldungen.append("%s: AP2 %s %s: Beleg fehlt" % (datei, fr, pid))
        for punkt in punkte_plan:
            if punkt["abschnitt"] == abschnitt and punkt["id"] not in eigene:
                meldungen.append("%s: AP2 %s: Punkt %s ohne Zuordnung" % (datei, fr, punkt["id"]))
        themen = set()
        for rolle in ("b1", "b2"):
            bereich = (pruefung.get(fr) or {}).get(rolle)
            if not isinstance(bereich, dict):
                meldungen.append("%s: Prüfungsbereich %s %s fehlt" % (datei, fr, rolle))
                continue
            art, kurz = BEREICHE[fr][rolle]
            if py(bereich.get("art")) != art or py(bereich.get("kurz")) != kurz:
                meldungen.append("%s: Prüfungsbereich %s %s: Art oder Kurzname passt nicht" % (datei, fr, rolle))
            liste = [py(t) for t in bereich.get("themen")] if isinstance(bereich.get("themen"), list) else []
            if len(liste) != 4 or len(set(liste)) != 4 or any(t == "" for t in liste):
                meldungen.append("%s: Prüfungsbereich %s %s: braucht genau 4 verschiedene Themen" % (datei, fr, rolle))
            for t in liste:
                doppelt = t in themen
                themen.add(t)
                if doppelt or t in AP2_THEMEN or t in THEMEN_BLOCK:
                    meldungen.append("%s: Prüfungsbereich %s %s: Thema %s doppelt" % (datei, fr, rolle, t))
            if not bereich.get("beleg"):
                meldungen.append("%s: Prüfungsbereich %s %s: Beleg fehlt" % (datei, fr, rolle))
    return meldungen


def sichten(bisher, quiz_alle, lernen):
    """Je Fachrichtung: sichtbare Inhalte (gemeinsam plus eigene; ohne Eintrag gilt si)."""
    einteilung = lernen.get("einteilung_bisher") or {}

    def wert(art, s):
        return (einteilung.get(art) or {}).get(s, "si")

    erg = {}
    for fr in FACHRICHTUNGEN:
        def zahl(art, eintraege, feld):
            weg = entfernt_bisher(lernen)
            return sum(1 for k, e in enumerate(eintraege) if wert(art, e.get(feld)) in ("gemeinsam", fr) and (art, k) not in weg)

        def neue(datei):
            return sum(1 for k, e in enumerate(lernen.get(datei) or [])
                       if e.get("fachrichtung") == fr and not ausgeschlossen(lernen, datei, k, e) and not entfernt(e))

        erzeugt = quiz_alle[len(bisher["quizfragen"]):]   # die im Programm erzeugten Subnetz-Aufgaben (Weisung P9-6)
        erg[fr] = {
            "karteikarten": zahl("karteikarten", bisher["karteikarten"], "q") + neue("karteikarten"),
            "quizfragen": zahl("quizfragen", bisher["quizfragen"], "q") + zahl("quizfragen_erzeugt", erzeugt, "q") + neue("quizfragen"),
            "szenarien_ap1": zahl("szenarien_ap1", bisher["szenarien_ap1"], "title"),
            "szenarien_ap2": zahl("szenarien_ap2", bisher["szenarien_ap2"], "title") + neue("szenarien_ap2"),
            "projektarbeiten": zahl("projektarbeiten", bisher["projektarbeiten"], "title") + neue("projektarbeiten"),
            "fachgespraech": sum(1 for f in bisher["fachgespraech"]["fragen"] if wert("fachgespraech", f["id"]) in ("gemeinsam", fr))
            + sum(1 for f in (lernen.get("fachgespraech") or {}).get("fragen") or [] if f.get("fachrichtung") == fr),
        }
    return erg


def setzen(daten, pfad, art, wert):
    ziel = daten
    for teil in pfad[:-1]:
        ziel = ziel[teil]
    if art == "setze":
        ziel[pfad[-1]] = copy.deepcopy(wert)
    elif art == "entferne":
        del ziel[pfad[-1]]
    else:
        raise SystemExit("unbekannte Art " + art)


# Operatoren mit erlaubten Punkten (Strukturblatt P12-260 Abschnitt 3, Plan P12-152 Abschnitt 2)
ECHT_OPERATOREN = {
    "nennen": lambda p, n: n in (2, 3) and p == n,
    "beschreiben": lambda p, n: n in (1, 2) and 2 * n <= p <= 3 * n,
    "erlaeutern": lambda p, n: n in (1, 2) and 2 * n <= p <= 3 * n,
    "begruenden": lambda p, n: p == 3,
    "ermitteln": lambda p, n: 2 <= p <= 4,
    "berechnen": lambda p, n: 2 <= p <= 4,
    "ergaenzen": lambda p, n: 4 <= p <= 6,
    "erstellen": lambda p, n: p in (8, 9),
    "zeichnen": lambda p, n: p in (8, 9),
    "korrigieren": lambda p, n: 2 <= p <= 6,
    "vergleichen": lambda p, n: 4 <= p <= 6,
}


# A 0.94.0 (Strukturblatt Abschnitt 7): Operatoren im Satzpaar (wie EchtSaetze.OperatorPaarPruefen)
ECHT_OPERATOREN_PAAR = {
    "nennen": lambda p, n: 2 <= n <= 6 and p == n,
    "beschreiben": lambda p, n: 1 <= n <= 3 and 2 * n <= p <= 3 * n,
    "erlaeutern": lambda p, n: 1 <= n <= 3 and 2 * n <= p <= 3 * n,
    "begruenden": lambda p, n: n in (1, 2) and p == 3 * n,
    "ermitteln": lambda p, n: 2 <= p <= 6,
    "berechnen": lambda p, n: 2 <= p <= 6,
    "ergaenzen": lambda p, n: 4 <= p <= 12,
    "erstellen": lambda p, n: 4 <= p <= 14,
    "zeichnen": lambda p, n: 4 <= p <= 14,
    "korrigieren": lambda p, n: 2 <= p <= 8,
    "vergleichen": lambda p, n: 4 <= p <= 8,
}


# Pruefung 2026, Format 7 (Teil-Thread L-A, Format-Blatt L-A-01 Abschnitt 3, wie EchtSaetze.Spanne2026): Spannen je
# Fachrichtung und Bereich (Punkte je Aufgabe, Teilaufgaben, hoechstens Eintraege, Punkte je Teilaufgabe, Englisch min/max,
# hoechstens Teile zum Englischen)
ECHT_SPANNEN_2026 = {
    ("si", "b1"): (21, 28, 4, 8, 12, 12, 1, 1, 12),
    ("si", "b2"): (21, 29, 5, 11, 12, 7, 1, 3, 12),
    ("dpa", "b1"): (22, 28, 3, 6, 10, 18, 0, 0, 0),
    ("dpa", "b2"): (21, 28, 3, 7, 10, 9, 1, 1, 12),
    ("dv", "b1"): (23, 28, 4, 8, 12, 9, 1, 1, 12),
    ("dv", "b2"): (20, 28, 5, 8, 12, 8, 1, 1, 2),
}


# Satzpaar FIAE: Bereich 1 wie bisher; ab Format 7 Bereich 2 mit 2 bis 6 Teilaufgaben und bis 20 Punkten (Weisung L-07)
def echt_spanne_paar(bereich, format_):
    return (20, 30, 2, 6, 10, 20) if format_ >= 7 and bereich == "b2" else (20, 30, 3, 6, 10, 14)


# Format 7: Operatoren im Aufbau "2026" (wie EchtSaetze.Operator2026Pruefen); SQL je Abfrage 3 bis 8
ECHT_OPERATOREN_2026 = {
    "nennen": lambda p, n, f: 2 <= n <= 6 and p == n,
    "beschreiben": lambda p, n, f: 1 <= n <= 3 and 2 * n <= p <= 3 * n,
    "erlaeutern": lambda p, n, f: 1 <= n <= 3 and 2 * n <= p <= 3 * n,
    "begruenden": lambda p, n, f: n in (1, 2) and p == 3 * n,
    "ermitteln": lambda p, n, f: 2 <= p <= 6,
    "berechnen": lambda p, n, f: 2 <= p <= 6,
    "ergaenzen": lambda p, n, f: 3 <= p <= 18,
    "erstellen": lambda p, n, f: 3 <= p <= (8 if f == "sql" else 20),
    "zeichnen": lambda p, n, f: 3 <= p <= (8 if f == "sql" else 20),
    "skizzieren": lambda p, n, f: 3 <= p <= (8 if f == "sql" else 20),
    "korrigieren": lambda p, n, f: 2 <= p <= 8,
    "vergleichen": lambda p, n, f: 4 <= p <= 8,
}


def echt_teilaufgaben(teile):
    """Satzpaar: Punkte je Teilaufgabe (Eintraege mit gleichem ersten Buchstaben); None, wenn b und ba zugleich da sind."""
    g = {}
    for t in teile:
        g[t.get("nr", "?")[0]] = g.get(t.get("nr", "?")[0], 0) + t.get("punkte", 0)
    einzeln = {t.get("nr") for t in teile if len(t.get("nr", "")) == 1}
    if any(len(t.get("nr", "")) == 2 and t["nr"][0] in einzeln for t in teile):
        return None
    return g


def echt_grundregeln(s, format_=6):
    """True, wenn ein Satz die Grundregeln aus Plan P12-152 Abschnitt 2 erfuellt (ohne Zeichnungen im Einzelnen);
    ein Satz mit "aufbau": "paar" die Regeln des Satzpaars (Strukturblatt Abschnitt 7, ohne Partner); ab Format 7 ein Satz mit
    "aufbau": "2026" die Spannen seines Bereichs (Format-Blatt L-A-01, ohne Firmen-Regel)."""
    neu = s.get("aufbau") == "2026"
    paar = "aufbau" in s and not neu
    if paar and (s["aufbau"] != "paar" or s.get("fachrichtung") != "ae" or s.get("bereich") not in ("b1", "b2")):
        return False
    spanne = None
    if neu:
        spanne = ECHT_SPANNEN_2026.get((s.get("fachrichtung"), s.get("bereich")))
        if format_ < 7 or spanne is None:
            return False
        th = s.get("themen")
        if type(th) is not list or len(th) != 4 or len(set(th)) != 4 \
                or any(type(x) is not str or not 1 <= len(x) <= 24 or x.strip() != x for x in th):
            return False
    elif "themen" in s:
        return False
    elif paar:
        spanne = echt_spanne_paar(s.get("bereich"), format_)
    kennung = s.get("kennung", "")
    teile = kennung.split("_")
    if len(teile) != 3 or teile[0] not in ["alle"] + FACHRICHTUNGEN or teile[1] not in ("ap1", "b1", "b2"):
        return False
    if s.get("fachrichtung") != teile[0] or s.get("bereich") != teile[1] or (teile[1] == "ap1") != (teile[0] == "alle"):
        return False
    if s.get("minuten") != 90 or not s.get("firma"):
        return False
    aufgaben = s.get("aufgaben") or []
    if len(aufgaben) != 4 or sum(a.get("punkte", 0) for a in aufgaben) != 100:
        return False
    anlagen = {a.get("nr"): a.get("art") for a in s.get("anlagen") or []}
    benutzt = set()
    englisch_teil = False
    gross = 0
    for a in aufgaben:
        tl = a.get("teile") or []
        if sum(t.get("punkte", 0) for t in tl) != a.get("punkte"):
            return False
        if spanne is not None:
            g = echt_teilaufgaben(tl)
            if not spanne[0] <= a.get("punkte", 0) <= spanne[1] or g is None or not spanne[2] <= len(g) <= spanne[3] \
                    or len(tl) > spanne[4] or any(not 2 <= x <= spanne[5] for x in g.values()):
                return False
            gross += sum(x >= 8 for x in g.values())
        elif not 24 <= a.get("punkte", 0) <= 26 or not 5 <= len(tl) <= 10:
            return False
        for t in tl:
            p, n = t.get("punkte", 0), t.get("angaben", 1)
            if neu:
                r26 = ECHT_OPERATOREN_2026.get(t.get("operator"))
                form = (t.get("antwort") or {}).get("form")
                if not 2 <= p <= spanne[5] or r26 is None or not r26(p, n, form) or not t.get("loesung"):
                    return False
            else:
                regel = (ECHT_OPERATOREN_PAAR if paar else ECHT_OPERATOREN).get(t.get("operator"))
                if paar and t.get("operator") in ("erstellen", "zeichnen"):
                    regel = (lambda p, n, m=spanne[5]: 4 <= p <= m)
                if not 2 <= p <= (spanne[5] if paar else 9) or regel is None or not regel(p, n) or not t.get("loesung"):
                    return False
            if "gebiet" in t and (not paar or t["gebiet"] not in ("diagramm", "pseudocode", "sql")):
                return False
            if any(v not in anlagen for v in t.get("anlagen", [])):
                return False
            benutzt.update(t.get("anlagen", []))
            englisch_teil = englisch_teil or bool(t.get("englisch"))
    englisch = list(anlagen.values()).count("englisch")
    if set(anlagen) - benutzt:
        return False
    if neu:
        alle = [t for a in aufgaben for t in a["teile"]]
        et = [t for t in alle if t.get("englisch")]
        if not spanne[6] <= englisch <= spanne[7] or len(et) > spanne[8] or sum(t["punkte"] for t in et) > 12:
            return False
        if any(a.get("art") == "englisch" and not any(a.get("nr") in t.get("anlagen", []) for t in et)
               for a in s.get("anlagen") or []):
            return False
    elif paar:
        alle = [t for a in aufgaben for t in a["teile"]]
        if englisch > 1 or (englisch == 1) != englisch_teil or sum(t["punkte"] for t in alle if t.get("englisch")) > 12:
            return False
        if sum(t["antwort"]["form"] == "rechnen" or t["operator"] == "berechnen" for t in alle) > 1 or not 2 <= gross <= 3:
            return False
    elif englisch != 1 or not englisch_teil:
        return False
    return bool(s.get("zeitfrage"))


def echt_partner(k):
    fr, b, nn = k.split("_")
    return "_".join([fr, "b2" if b == "b1" else "b1", nn])


def echt_selbst(t):
    """Punkte, die man selbst mit Haekchen vergibt (Rest bewertet das Programm), wie Plan P12-152 Abschnitt 4."""
    form = t["antwort"]["form"]
    if form in ("zeilen", "angaben", "zeichnen", "relational", "skizze"):
        return t["punkte"]
    if form == "rechnen":
        return t["punkte"] - t["antwort"]["punkte_ergebnis"]
    # Format 7 (Format-Blatt L-A-01 Abschnitt 6, Weisung L-09 4a): SQL-Ergebnis und Achsen-Werte bewertet das Programm
    if form == "sql":
        return t["punkte"] - t["antwort"]["punkte_ergebnis"]
    if form == "achsen":
        return t["punkte"] - t["antwort"]["punkte_werte"]
    return 0


def pruefungssaetze(repo):
    pfad = os.path.join(repo, "inhalte_csharp", "lernen", "pruefungssaetze.json")
    daten = lesen(pfad)
    fehler, saetze, fassungen, gueltig = [], {}, {}, {}
    for s in daten["saetze"]:
        kennung = s.get("kennung", "")
        # A 1.8.0 (Weisung P12-372): "fassung" ab Format 4, ganze Zahl ab 1; eine Kennung doppelt nur mit hoeherer Fassung.
        # Die hoehere Fassung tritt an die Stelle der vorigen; faellt sie, bleibt die vorige (und sie steht bei den Fehlern).
        fassung = s.get("fassung", 1)
        if "fassung" in s and (daten["format"] < 4 or type(fassung) is not int or fassung < 1):
            fehler.append(kennung)
            continue
        if kennung in fassungen and fassung <= fassungen[kennung]:
            fehler.append(kennung)
            continue
        fassungen[kennung] = fassung
        if not echt_grundregeln(s, daten["format"]):
            fehler.append(kennung)
            continue
        gueltig[kennung] = s
    # Satzpaare: Partner gueltig und Paar, gleiche Firma, genau ein englischer Text je Paar (bis nichts mehr faellt)
    weiter = True
    while weiter:
        weiter = False
        for kennung, s in list(gueltig.items()):
            if s.get("aufbau") != "paar":
                continue
            p = gueltig.get(echt_partner(kennung))
            if p is None or p.get("aufbau") != "paar" or p.get("firma") != s.get("firma") \
                    or sum(a.get("art") == "englisch" for x in (s, p) for a in x["anlagen"]) != 1:
                del gueltig[kennung]
                fehler.append(kennung)
                weiter = True
    # Format 7 (Format-Blatt L-A-01 Abschnitt 1): Firmen der Saetze mit Aufbau "2026": FIDP-Paar gleiche Firma (Partner
    # gueltig), sonst die Firma in keinem anderen Satz; abgewiesen wird der spaetere (bei FIDP beide), bis nichts mehr faellt
    weiter = True
    while weiter:
        weiter = False
        liste = list(gueltig.items())
        for i, (kennung, s) in enumerate(liste):
            if s.get("aufbau") != "2026":
                continue
            p = gueltig.get(echt_partner(kennung)) if s["fachrichtung"] == "dpa" else None
            schlecht = s["fachrichtung"] == "dpa" and (p is None or p.get("aufbau") != "2026" or p.get("firma") != s.get("firma"))
            if not schlecht:
                schlecht = any(x.get("firma") == s.get("firma") and x is not p for _, x in liste[:i]) \
                    or any(x.get("firma") == s.get("firma") and x is not p and x.get("aufbau") != "2026" for _, x in liste[i + 1:])
            if schlecht:
                del gueltig[kennung]
                fehler.append(kennung)
                weiter = True
                break
    for kennung, s in gueltig.items():
        alle_teile = [t for a in s["aufgaben"] for t in a["teile"]]
        formen, operatoren = {}, {}
        for t in alle_teile:
            formen[t["antwort"]["form"]] = formen.get(t["antwort"]["form"], 0) + 1
            operatoren[t["operator"]] = operatoren.get(t["operator"], 0) + 1
        selbst = sum(echt_selbst(t) for t in alle_teile)
        saetze[kennung] = {
            "fachrichtung": s["fachrichtung"],
            "bereich": s["bereich"],
            "firma": s["firma"],
            "punkte": [a["punkte"] for a in s["aufgaben"]],
            "teile": [len(a["teile"]) for a in s["aufgaben"]],
            "anlagen": [a["art"] for a in s["anlagen"]],
            "formen": dict(sorted(formen.items())),
            "operatoren": dict(sorted(operatoren.items())),
            "punkte_selbst": selbst,
            "punkte_programm": 100 - selbst,
        }
        if s.get("fassung", 1) > 1:
            saetze[kennung]["fassung"] = s["fassung"]
        if "aufbau" in s:
            saetze[kennung]["aufbau"] = s["aufbau"]
            saetze[kennung]["gebiete"] = {g: sum(t["punkte"] for t in alle_teile if t.get("gebiet") == g)
                                          for g in ("diagramm", "pseudocode", "sql")}
    aus_pfad = os.path.join(repo, "inhalte_csharp", "lernen", "ausschluss.json")
    aus = lesen(aus_pfad) if os.path.exists(aus_pfad) else {}
    ausgeschlossen = sorted(a["kennung"] for a in aus.get("eintraege") or [] if a.get("datei") == "pruefungssaetze"
                            and 0 <= a.get("stelle", -1) < len(daten["saetze"])
                            and daten["saetze"][a["stelle"]].get("kennung") == a.get("kennung"))
    sichten = {fr: {b: [k for k, x in sorted(saetze.items()) if x["bereich"] == b and k not in ausgeschlossen
                        and (x["fachrichtung"] == "alle" if b == "ap1" else x["fachrichtung"] == fr)]
                    for b in ("ap1", "b1", "b2")} for fr in FACHRICHTUNGEN}
    return {"format": daten["format"], "fehler": fehler, "saetze": saetze, "ausgeschlossen": ausgeschlossen, "sichten": sichten}


def main():
    if len(sys.argv) != 3:
        print(__doc__)
        return 2
    repo, ziel = sys.argv[1:]
    quiz_alle = [{"q": q} for q in lesen(os.path.join(repo, "tests", "Vergleich", "quiz_python.json"))["fragen"]]

    inhalte = os.path.join(repo, "inhalte")
    bisher = {name: lesen(os.path.join(inhalte, name + ".json"))
              for name in ("karteikarten", "quizfragen", "szenarien_ap1", "szenarien_ap2", "projektarbeiten",
                           "themen", "rahmenplan", "fachgespraech")}
    umbenennungen = lesen(os.path.join(repo, "src", "Lernplattform.Core", "Daten", "alte_fragetexte.json"))

    def ordner(pfad, namen):
        return {n: lesen(os.path.join(pfad, n + ".json")) for n in namen
                if os.path.exists(os.path.join(pfad, n + ".json"))}

    namen = ["karteikarten", "quizfragen", "szenarien_ap2", "projektarbeiten", "fachgespraech", "themen",
             "rahmenplan_zusatz", "einteilung_bisher", "ausschluss", "entfernt_bisher"]
    echt = ordner(os.path.join(repo, "inhalte_csharp", "lernen"), namen)
    probe = ordner(os.path.join(repo, "tests", "Lerninhalte", "probe"), namen)
    for n in ("rahmenplan_zusatz", "einteilung_bisher"):
        probe[n] = echt[n]

    faelle = {}
    for fall in lesen(os.path.join(repo, "tests", "Lerninhalte", "faelle.json"))["faelle"]:
        kopie = copy.deepcopy(probe)
        for datei, pfad, art, wert in fall["aenderungen"]:
            setzen(kopie[datei], pfad, art, wert)
        faelle[fall["name"]] = pruefen(bisher, quiz_alle, kopie, umbenennungen)

    einteilung = {art: {w: sum(1 for x in teil.values() if x == w) for w in ("si", "gemeinsam")}
                  for art, teil in echt["einteilung_bisher"].items() if not art.startswith("_")}
    ergebnis = {
        "python": sys.version.split()[0],
        "echt": pruefen(bisher, quiz_alle, echt, umbenennungen),
        "probe": pruefen(bisher, quiz_alle, probe, umbenennungen),
        "faelle": faelle,
        "sichten": {"echt": sichten(bisher, quiz_alle, echt), "probe": sichten(bisher, quiz_alle, probe)},
        "einteilung": einteilung,
        "pruefungssaetze": pruefungssaetze(repo),
    }
    with open(ziel, "w", encoding="utf-8", newline="\n") as datei:
        json.dump(ergebnis, datei, ensure_ascii=False, indent=1)
        datei.write("\n")
    for name, meldungen in faelle.items():
        print(name, len(meldungen))
    return 0


if __name__ == "__main__":
    sys.exit(main())
