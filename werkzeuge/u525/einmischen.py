#!/usr/bin/env python3
"""U525 Einmischen (Weisung P12-819 Punkt 3, Plan U525-11 Schritte 3 und 4): ein Befehl mischt die neun Teil-Dateien
der Uebungsaufgaben 2026 neu ein; wiederholbar, solange die Teil-Threads nachliefern.

Aufruf aus der Wurzel des Repos mit python3 -I:
  python3 -I werkzeuge/u525/einmischen.py holen <repo> <ordner>
        holt die neun Teil-Dateien vom Kopf ihrer Zweige (origin/claude/u525-u1 ... -u-ap1, vorher git fetch) nach <ordner>
        und schreibt dazu <ordner>/koepfe.json (Zweig, Kopf, Zahl der Aufgaben)
  python3 -I werkzeuge/u525/einmischen.py mischen <repo> <ordner> [--basis <rev>] [--datum JJJJ-MM-TT]
        1. kopiert jede Teil-Datei uebungsaufgaben_2026_<teil>.json bytegleich nach inhalte_csharp/lernen/
        2. FIAE/FIDP/FIDV: jede ersetzte alte Stelle ("herkunft") in inhalte_csharp/lernen/szenarien_ap2.json wird zum
           Platzhalter {"fachrichtung": fr, "entfernt": true}; geaendert wird nur der Text genau dieses Eintrags, alle anderen
           Bytes bleiben (Probe: json.loads danach = vorher mit Platzhaltern). Eintrag in geloescht.json (Grund "U525 ...",
           Weisung P12-819, hash16 = Tabelle Eingetragen in LerninhalteTests.cs, Abweichung von der Loeschlisten-Regel: die
           Stelle bleibt als Platzhalter stehen, P12-735)
        3. FISI und AP1: inhalte/ bleibt bytegleich; jede ersetzte Stelle kommt in inhalte_csharp/lernen/entfernt_bisher.json
           (datei, stelle, titel_hash16 = erste 16 Zeichen SHA-256 des Titels, kennung der neuen Aufgabe); der Lader markiert
           diese Stellen als entfernt (Lerninhalte.EntferntBisher)
        Grundlage ist immer der Stand <basis> (Vorgabe HEAD) von szenarien_ap2.json, geloescht.json und entfernt_bisher.json:
        was dort schon entfernt ist, bleibt (und muss weiter von einer Aufgabe ersetzt sein), Neues wird angehaengt.
        Ein zweiter Lauf mit denselben Teil-Dateien ergibt dieselben Bytes.
  python3 -I werkzeuge/u525/einmischen.py selbsttest
        Gegenproben in einem Probe-Repo (jede Fehlerart wird erkannt, zweimal gemischt = bytegleich, Bytes ausserhalb gleich)

Schritt 7 (G52, rahmenplan_vorab.json, Pakete lernen_<fr>_<n+1>, Zaehltests) macht werkzeuge/u525/einmischen.sh.
Rueckgabe 0 = gut, 1 = FEHLER (jede Zeile beginnt mit FEHLER:), nichts geschrieben.
"""
import hashlib
import json
import os
import shutil
import subprocess
import sys
import tempfile

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "inhalte"))
import loeschliste  # noqa: E402

LERNEN = os.path.join("inhalte_csharp", "lernen")
TEILE = ["ae_b1", "ae_b2", "dpa_b1", "dpa_b2", "dv_b1", "dv_b2", "si_b1", "si_b2", "ap1"]
ZWEIGE = {"ae_b1": "u1", "ae_b2": "u2", "dpa_b1": "u3", "dpa_b2": "u4", "dv_b1": "u5", "dv_b2": "u6",
          "si_b1": "u-si1", "si_b2": "u-si2", "ap1": "u-ap1"}
WEISUNG = "P12-819"
GRUND = "U525"
ENTFERNT_BISHER = "entfernt_bisher"
HINWEIS_BISHER = [
    "U525 (Weisung P12-764 Frage 2 = a, P12-819 Punkt 3): alte Aufgaben der bisherigen Inhalte (inhalte/, bytegleich Python), "
    "die eine Uebungsaufgabe 2026 ersetzt. inhalte/ bleibt unveraendert; der Lader (Lerninhalte.EntferntBisher) markiert diese "
    "Stellen als entfernt: die Stelle bleibt (Lernstand-Nummern gleich), nie sichtbar, nie angeboten.",
    "Je Eintrag: datei (szenarien_ap2 = FISI, szenarien_ap1 = AP1), stelle (ab 0), titel_hash16 (erste 16 Zeichen SHA-256 des "
    "Titels in UTF-8), kennung der neuen Aufgabe. Nur anhaengen; geschrieben nur von werkzeuge/u525/einmischen.py.",
]


def teil_datei(teil):
    return "uebungsaufgaben_2026_" + teil + ".json"


def fachrichtung(teil):
    return teil.split("_")[0] if teil != "ap1" else None


def titel_hash16(titel):
    return hashlib.sha256(titel.encode("utf-8")).hexdigest()[:16]


def git_show(repo, rev, pfad):
    r = subprocess.run(["git", "-C", repo, "show", rev + ":" + pfad.replace(os.sep, "/")], capture_output=True)
    return r.stdout if r.returncode == 0 else None


def holen(repo, ordner):
    os.makedirs(ordner, exist_ok=True)
    koepfe = {}
    for teil in TEILE:
        zweig = "origin/claude/u525-" + ZWEIGE[teil]
        kopf = subprocess.run(["git", "-C", repo, "rev-parse", "--short", zweig], capture_output=True, text=True).stdout.strip()
        inhalt = git_show(repo, zweig, os.path.join(LERNEN, teil_datei(teil)))
        if not kopf or inhalt is None:
            print("FEHLER: " + teil + ": Zweig " + zweig + " oder Datei fehlt (git fetch?)")
            return 1
        with open(os.path.join(ordner, teil_datei(teil)), "wb") as f:
            f.write(inhalt)
        koepfe[teil] = {"zweig": zweig, "kopf": kopf, "aufgaben": len(json.loads(inhalt)["aufgaben"])}
        print("%-7s %s %s %d Aufgaben" % (teil, zweig, kopf, koepfe[teil]["aufgaben"]))
    with open(os.path.join(ordner, "koepfe.json"), "w", encoding="utf-8") as f:
        json.dump(koepfe, f, ensure_ascii=False, indent=1)
    return 0


def platzhalter_text(fr):
    """Platzhalter genau im Stil der Datei (json.dumps indent=1, Eintrag eine Ebene tief)."""
    zeilen = json.dumps({"fachrichtung": fr, "entfernt": True}, ensure_ascii=False, indent=1).splitlines()
    return "\n".join([zeilen[0]] + [" " + z for z in zeilen[1:]])


def ist_entfernt(e):
    return isinstance(e, dict) and e.get("entfernt") is True


def plan(repo, ordner, basis):
    """Liest alles und prueft; gibt (funde, ergebnis) zurueck. ergebnis = Dateiname -> neue Bytes (nur bei 0 Funden)."""
    funde = []
    lesen_basis = (lambda p: git_show(repo, basis, p)) if basis else \
        (lambda p: open(os.path.join(repo, p), "rb").read() if os.path.exists(os.path.join(repo, p)) else None)
    p_szen = os.path.join(LERNEN, "szenarien_ap2.json")
    p_gel = os.path.join(LERNEN, "geloescht.json")
    p_bis = os.path.join(LERNEN, ENTFERNT_BISHER + ".json")
    roh_szen, roh_gel, roh_bis = lesen_basis(p_szen), lesen_basis(p_gel), lesen_basis(p_bis)
    if roh_szen is None or roh_gel is None:
        return ["FEHLER: Basis " + str(basis) + ": szenarien_ap2.json oder geloescht.json fehlt"], None
    text_szen = roh_szen.decode("utf-8")
    szen = json.loads(text_szen)
    gel = json.loads(roh_gel.decode("utf-8"))
    if json.dumps(gel, ensure_ascii=False, indent=1).encode("utf-8") != roh_gel:
        funde.append("FEHLER: geloescht.json ist nicht im Format json.dumps(indent=1) (Bytes wuerden sich aendern)")
    bis = json.loads(roh_bis.decode("utf-8")) if roh_bis is not None else {"_hinweis": HINWEIS_BISHER, "eintraege": []}
    with open(os.path.join(repo, "inhalte", "szenarien_ap2.json"), encoding="utf-8") as f:
        si_alt = json.load(f)
    with open(os.path.join(repo, "inhalte", "szenarien_ap1.json"), encoding="utf-8") as f:
        ap1_alt = json.load(f)
    tabelle = loeschliste.eingetragen(repo).get("szenarien_ap2", [])
    if len(tabelle) != len(szen):
        funde.append("FEHLER: Tabelle Eingetragen szenarien_ap2 hat %d Eintraege, Datei %d" % (len(tabelle), len(szen)))

    # Teil-Dateien lesen und pruefen
    teile = {}
    kennungen = {}
    for teil in TEILE:
        pfad = os.path.join(ordner, teil_datei(teil))
        if not os.path.isfile(pfad):
            funde.append("FEHLER: " + teil + ": " + teil_datei(teil) + " fehlt in " + ordner)
            continue
        roh = open(pfad, "rb").read()
        try:
            daten = json.loads(roh.decode("utf-8"))
        except (UnicodeDecodeError, json.JSONDecodeError) as ex:
            funde.append("FEHLER: " + teil + ": kein JSON (" + str(ex) + ")")
            continue
        if not isinstance(daten, dict) or not isinstance(daten.get("aufgaben"), list):
            funde.append("FEHLER: " + teil + ": Liste \"aufgaben\" fehlt")
            continue
        teile[teil] = (roh, daten)
        for a in daten["aufgaben"]:
            k = a.get("kennung") if isinstance(a, dict) else None
            if not isinstance(k, str):
                funde.append("FEHLER: " + teil + ": Aufgabe ohne Kennung")
                continue
            if k in kennungen:
                funde.append("FEHLER: Kennung " + k + " doppelt (" + kennungen[k] + ", " + teil + ")")
            kennungen[k] = teil

    # Ersetzungen sammeln: (datei, stelle) -> (kennung, teil)
    ersetzt = {}
    for teil, (_, daten) in teile.items():
        fr = fachrichtung(teil)
        for a in daten["aufgaben"]:
            k = a.get("kennung", "?")
            neu, h = a.get("neu"), a.get("herkunft")
            if neu is True:
                if "herkunft" in a:
                    funde.append("FEHLER: " + k + ": \"neu\": true und \"herkunft\" zusammen")
                continue
            if "neu" in a:
                funde.append("FEHLER: " + k + ": \"neu\" nur als true")
                continue
            if not isinstance(h, int) or isinstance(h, bool) or h < 0:
                funde.append("FEHLER: " + k + ": \"herkunft\" fehlt oder ist keine Stelle ab 0")
                continue
            if fr in ("ae", "dpa", "dv"):
                ziel = ("szenarien_ap2", h)
                if h >= len(szen):
                    funde.append("FEHLER: %s: herkunft %d hinter dem Ende von szenarien_ap2.json (%d)" % (k, h, len(szen)))
                    continue
                e = szen[h]
                if not isinstance(e, dict) or e.get("fachrichtung") != fr or e.get("im_paket") is True:
                    funde.append("FEHLER: %s: an Stelle %d steht keine alte Aufgabe der Fachrichtung %s" % (k, h, fr))
                    continue
            else:
                liste, datei = (si_alt, "szenarien_ap2") if fr == "si" else (ap1_alt, "szenarien_ap1")
                ziel = ("bisher_" + datei, h)
                if h >= len(liste) or not isinstance(liste[h], dict) or not isinstance(liste[h].get("title"), str):
                    funde.append("FEHLER: %s: herkunft %d ist keine alte Aufgabe in inhalte/%s.json" % (k, h, datei))
                    continue
            if ziel in ersetzt:
                funde.append("FEHLER: %s: Stelle %s %d ist schon von %s ersetzt" % (k, ziel[0], h, ersetzt[ziel][0]))
                continue
            ersetzt[ziel] = (k, teil)

    # was in der Basis schon entfernt ist, muss weiter ersetzt sein (zurueckholen kann das Werkzeug nicht)
    for i, e in enumerate(szen):
        if ist_entfernt(e) and ("szenarien_ap2", i) not in ersetzt:
            funde.append("FEHLER: szenarien_ap2 Stelle %d ist in der Basis entfernt, aber keine Aufgabe ersetzt sie mehr" % i)
    schon_bisher = {}
    for b in bis["eintraege"]:
        schluessel = ("bisher_" + b["datei"], b["stelle"])
        schon_bisher[schluessel] = b
        if schluessel not in ersetzt:
            funde.append("FEHLER: entfernt_bisher %s %d ist in der Basis eingetragen, aber keine Aufgabe ersetzt sie mehr"
                         % (b["datei"], b["stelle"]))
        elif ersetzt[schluessel][0] != b["kennung"]:
            funde.append("FEHLER: entfernt_bisher %s %d: Kennung %s in der Basis, jetzt %s"
                         % (b["datei"], b["stelle"], b["kennung"], ersetzt[schluessel][0]))
    if funde:
        return funde, None

    # 2. szenarien_ap2.json im Text
    start = text_szen.index("[")
    spann = loeschliste.spannen(text_szen, start)
    neu_text = text_szen
    neue_geloescht = []
    soll = list(szen)
    for (art, stelle), (k, teil) in sorted(ersetzt.items(), key=lambda x: (x[0][0], x[0][1]), reverse=True):
        if art != "szenarien_ap2" or ist_entfernt(szen[stelle]):
            continue
        fr = fachrichtung(teil)
        anfang, ende = spann[stelle]
        neu_text = neu_text[:anfang] + platzhalter_text(fr) + neu_text[ende:]
        soll[stelle] = {"fachrichtung": fr, "entfernt": True}
        neue_geloescht.append({"datei": "szenarien_ap2", "stelle": stelle, "titel": szen[stelle].get("title"),
                               "kennung": k, "hash16": tabelle[stelle], "fachrichtung": fr,
                               "grund": GRUND + ": alte Uebungsaufgabe ersetzt durch " + k
                               + " (Platzhalter \"entfernt\", die Stelle bleibt; Abweichung von der Loeschlisten-Regel, P12-735)",
                               "datum": None, "weisung": WEISUNG})
    if json.loads(neu_text) != soll:
        return ["FEHLER: szenarien_ap2.json: Textersetzung ergibt nicht die erwartete Liste"], None
    neue_geloescht.sort(key=lambda g: g["stelle"])

    # 3. entfernt_bisher.json
    neue_bisher = []
    for (art, stelle), (k, teil) in sorted(ersetzt.items()):
        if not art.startswith("bisher_") or (art, stelle) in schon_bisher:
            continue
        datei = art[len("bisher_"):]
        liste = si_alt if datei == "szenarien_ap2" else ap1_alt
        neue_bisher.append({"datei": datei, "stelle": stelle, "titel_hash16": titel_hash16(liste[stelle]["title"]), "kennung": k})
    for b in bis["eintraege"]:
        liste = si_alt if b["datei"] == "szenarien_ap2" else ap1_alt
        if titel_hash16(liste[b["stelle"]]["title"]) != b["titel_hash16"]:
            return ["FEHLER: entfernt_bisher %s %d: titel_hash16 passt nicht zu inhalte/" % (b["datei"], b["stelle"])], None
    return [], {"szen": neu_text.encode("utf-8"), "gel": gel, "neue_geloescht": neue_geloescht, "bis": bis,
                "neue_bisher": neue_bisher, "teile": teile, "roh_bis": roh_bis}


def mischen(repo, ordner, basis="HEAD", datum=None):
    import datetime
    datum = datum or datetime.date.today().isoformat()
    funde, e = plan(repo, ordner, basis)
    if funde:
        print("\n".join(funde))
        return 1
    for teil, (roh, _) in e["teile"].items():
        with open(os.path.join(repo, LERNEN, teil_datei(teil)), "wb") as f:
            f.write(roh)
    with open(os.path.join(repo, LERNEN, "szenarien_ap2.json"), "wb") as f:
        f.write(e["szen"])
    gel = e["gel"]
    for g in e["neue_geloescht"]:
        g["datum"] = datum
    gel["eintraege"].extend(e["neue_geloescht"])
    loeschliste.schreiben(os.path.join(repo, LERNEN, "geloescht.json"), gel)
    bis = e["bis"]
    bis["eintraege"].extend(e["neue_bisher"])
    pfad_bis = os.path.join(repo, LERNEN, ENTFERNT_BISHER + ".json")
    if bis["eintraege"] or e["roh_bis"] is not None:
        loeschliste.schreiben(pfad_bis, bis)
    from collections import Counter
    print("eingemischt: %d Teil-Dateien, %d Aufgaben (%d neu ohne alte Stelle)" % (
        len(e["teile"]), sum(len(d["aufgaben"]) for _, d in e["teile"].values()),
        sum(1 for _, d in e["teile"].values() for a in d["aufgaben"] if a.get("neu") is True)))
    print("Platzhalter neu in szenarien_ap2.json:", dict(Counter(g["fachrichtung"] for g in e["neue_geloescht"])),
          "- geloescht.json +%d" % len(e["neue_geloescht"]))
    print("entfernt_bisher.json neu:", dict(Counter(b["datei"] for b in e["neue_bisher"])), "- gesamt %d" % len(bis["eintraege"]))
    return 0


def selbsttest():
    """Probe-Repo mit kleinen Dateien; je Fehlerart eine Gegenprobe."""
    fehler = []
    zahl = 0
    with tempfile.TemporaryDirectory() as tmp:
        repo = os.path.join(tmp, "repo")
        os.makedirs(os.path.join(repo, LERNEN))
        os.makedirs(os.path.join(repo, "inhalte"))
        os.makedirs(os.path.join(repo, "tests", "Lernplattform.Tests"))
        alt = [{"title": "Alt %d" % i, "cat": "systeme", "fachrichtung": fr, "text": ["ä"]}
               for i, fr in enumerate(["ae", "ae", "dpa", "dv", "ae"])]
        loeschliste.schreiben(os.path.join(repo, LERNEN, "szenarien_ap2.json"), alt)
        with open(os.path.join(repo, LERNEN, "szenarien_ap2.json"), "a", encoding="utf-8") as f:
            f.write("\n")
        loeschliste.schreiben(os.path.join(repo, LERNEN, "geloescht.json"), {"_hinweis": ["x"], "eintraege": [{"datei": "karteikarten"}]})
        for name, n in (("szenarien_ap2", 4), ("szenarien_ap1", 3)):
            loeschliste.schreiben(os.path.join(repo, "inhalte", name + ".json"), [{"title": "%s %d" % (name, i)} for i in range(n)])
        with open(os.path.join(repo, "tests", "Lernplattform.Tests", "LerninhalteTests.cs"), "w", encoding="utf-8") as f:
            f.write('Eingetragen = new Dictionary<string, string[]>\n{\n["szenarien_ap2"] = ["h0", "h1", "h2", "h3", "h4"],\n};\n')
        vorher = {n: open(os.path.join(repo, LERNEN, n), "rb").read() for n in ("szenarien_ap2.json", "geloescht.json")}
        ordner = os.path.join(tmp, "teile")
        os.makedirs(ordner)

        def teile(**zusatz):
            basis = {t: [] for t in TEILE}
            basis["ae_b1"] = [{"kennung": "ae_b1_u0", "herkunft": 0}, {"kennung": "ae_b1_u4", "herkunft": 4}]
            basis["dpa_b1"] = [{"kennung": "dpa_b1_u2", "herkunft": 2}]
            basis["si_b2"] = [{"kennung": "si_b2_u1", "herkunft": 1}, {"kennung": "si_b2_u9000", "neu": True}]
            basis["ap1"] = [{"kennung": "ap1_u2", "herkunft": 2}]
            basis.update(zusatz)
            for t, liste in basis.items():
                with open(os.path.join(ordner, teil_datei(t)), "w", encoding="utf-8") as f:
                    json.dump({"format": 7, "aufgaben": liste}, f, ensure_ascii=False)

        def lauf():
            import contextlib
            import io
            puffer = io.StringIO()
            with contextlib.redirect_stdout(puffer):
                rc = mischen(repo, ordner, None, "2026-12-10")
            return rc, puffer.getvalue()

        teile()
        rc, aus = lauf()
        if rc != 0:
            fehler.append("Grundfall rot: " + aus)
        szen = json.load(open(os.path.join(repo, LERNEN, "szenarien_ap2.json"), encoding="utf-8"))
        if [ist_entfernt(e) for e in szen] != [True, False, True, False, True]:
            fehler.append("Platzhalter an falschen Stellen")
        roh = open(os.path.join(repo, LERNEN, "szenarien_ap2.json"), "rb").read()
        # Bytes ausserhalb der ersetzten Eintraege gleich: unveraenderte Eintraege stehen woertlich, Datei-Ende gleich
        if not roh.endswith(b"\n]\n") or platzhalter_text("ae").encode() not in roh or b'"Alt 1"' not in roh or b'"Alt 0"' in roh:
            fehler.append("Textersetzung falsch")
        gel = json.load(open(os.path.join(repo, LERNEN, "geloescht.json"), encoding="utf-8"))["eintraege"]
        if [(g.get("stelle"), g.get("hash16"), g.get("kennung")) for g in gel[1:]] != [(0, "h0", "ae_b1_u0"), (2, "h2", "dpa_b1_u2"), (4, "h4", "ae_b1_u4")]:
            fehler.append("geloescht.json falsch: %s" % gel[1:])
        bis = json.load(open(os.path.join(repo, LERNEN, "entfernt_bisher.json"), encoding="utf-8"))["eintraege"]
        if [(b["datei"], b["stelle"], b["kennung"]) for b in bis] != [("szenarien_ap1", 2, "ap1_u2"), ("szenarien_ap2", 1, "si_b2_u1")] \
                or bis[1]["titel_hash16"] != titel_hash16("szenarien_ap2 1"):
            fehler.append("entfernt_bisher.json falsch: %s" % bis)
        # wiederholbar: zweiter Lauf auf dem Ergebnis = dieselben Bytes
        nach1 = {n: open(os.path.join(repo, LERNEN, n), "rb").read() for n in ("szenarien_ap2.json", "geloescht.json", "entfernt_bisher.json")}
        rc, aus = lauf()
        nach2 = {n: open(os.path.join(repo, LERNEN, n), "rb").read() for n in nach1}
        if rc != 0 or nach1 != nach2:
            fehler.append("zweiter Lauf nicht bytegleich: " + aus)
        # nachliefern: eine weitere Aufgabe kommt dazu, nur angehaengt
        teile(dv_b1=[{"kennung": "dv_b1_u3", "herkunft": 3}])
        rc, aus = lauf()
        gel2 = json.load(open(os.path.join(repo, LERNEN, "geloescht.json"), encoding="utf-8"))["eintraege"]
        if rc != 0 or gel2[:len(gel)] != gel or [g["stelle"] for g in gel2[len(gel):]] != [3]:
            fehler.append("Nachliefern haengt nicht nur an: " + aus)
        # Gegenproben: je Fehlerart rot und nichts geschrieben
        stand = {n: open(os.path.join(repo, LERNEN, n), "rb").read() for n in nach1}
        faelle = [
            ("Stelle doppelt", dict(ae_b2=[{"kennung": "ae_b2_u0", "herkunft": 0}]), "schon von"),
            ("fremde Fachrichtung", dict(ae_b2=[{"kennung": "ae_b2_u2", "herkunft": 2}]), "keine alte Aufgabe der Fachrichtung"),
            ("hinter dem Ende", dict(ae_b2=[{"kennung": "ae_b2_u9", "herkunft": 9}]), "hinter dem Ende"),
            ("neu und herkunft", dict(ae_b2=[{"kennung": "ae_b2_u5", "neu": True, "herkunft": 1}]), "zusammen"),
            ("neu false", dict(ae_b2=[{"kennung": "ae_b2_u5", "neu": False, "herkunft": 1}]), "nur als true"),
            ("ohne herkunft", dict(ae_b2=[{"kennung": "ae_b2_u5"}]), "keine Stelle ab 0"),
            ("Kennung doppelt", dict(ae_b2=[{"kennung": "ae_b1_u0", "herkunft": 1}]), "doppelt"),
            ("si ausserhalb", dict(si_b1=[{"kennung": "si_b1_u7", "herkunft": 7}]), "inhalte/szenarien_ap2.json"),
            ("entfernt nicht mehr ersetzt", dict(ae_b1=[{"kennung": "ae_b1_u0", "herkunft": 0}]), "keine Aufgabe ersetzt sie mehr"),
            ("bisher nicht mehr ersetzt", dict(ap1=[]), "keine Aufgabe ersetzt sie mehr"),
            ("bisher andere Kennung", dict(ap1=[{"kennung": "ap1_u99", "herkunft": 2}]), "Kennung ap1_u2 in der Basis"),
        ]
        zahl = len(faelle) + 1
        for name, zusatz, erwartet in faelle:
            z = dict(dv_b1=[{"kennung": "dv_b1_u3", "herkunft": 3}])
            z.update(zusatz)
            teile(**z)
            rc, aus = lauf()
            jetzt = {n: open(os.path.join(repo, LERNEN, n), "rb").read() for n in nach1}
            if rc != 1 or erwartet not in aus or jetzt != stand:
                fehler.append("Gegenprobe " + name + " nicht erkannt: " + aus.strip())
        # Teil-Datei fehlt
        os.remove(os.path.join(ordner, teil_datei("ap1")))
        rc, aus = lauf()
        if rc != 1 or "fehlt" not in aus:
            fehler.append("Gegenprobe fehlende Teil-Datei nicht erkannt")
        if vorher["szenarien_ap2.json"] == stand["szenarien_ap2.json"]:
            fehler.append("Probe hat nichts geaendert")
    for f in fehler:
        print("FEHLER: " + f)
    print("selbsttest: 4 Grundproben (Stellen, Bytes, zweimal gleich, Nachliefern), %d Gegenproben, %d Fehler" % (zahl, len(fehler)))
    return 1 if fehler else 0


def main(argv):
    if argv[:1] == ["selbsttest"]:
        return selbsttest()
    if len(argv) >= 3 and argv[0] == "holen":
        return holen(argv[1], argv[2])
    if len(argv) >= 3 and argv[0] == "mischen":
        rest = argv[3:]
        basis, datum = "HEAD", None
        while rest:
            if rest[0] == "--basis" and len(rest) > 1:
                basis, rest = rest[1], rest[2:]
            elif rest[0] == "--datum" and len(rest) > 1:
                datum, rest = rest[1], rest[2:]
            else:
                print("FEHLER: unbekannt " + rest[0])
                return 1
        return mischen(argv[1], argv[2], basis, datum)
    print(__doc__)
    return 1


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
