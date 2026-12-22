#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
Urteil des Start-Tests (Start ohne Bedienung) mit Neustart-Regel, Weisung P4-13 (Nico 22.10.2026).

Endet der 1. Lauf mit Rueckgabe 3 (Messwert-Rot oder Layoutfund), folgt ein 2. Lauf in einem
neuen Prozess mit frischem Datenordner. Rot nur, wenn derselbe Messpunkt in BEIDEN Laeufen als
Fehler steht. Messpunkt = Text vor dem ersten ": " einer FEHLER-Zeile (nach "FEHLER: ");
ein Layoutfund zaehlt mit seinem ganzen Text, ein Kontrastfund ("Kontrast ...: ... UNTER ...")
als "Kontrast <Schluessel>"; bei beiden ohne Ziffern (Weisung P4-14: 1 px Abweichung zwischen
den Laeufen ist derselbe Punkt). Ein Absturz (Rueckgabe ungleich 0 und 3, Ausnahme
im Start-Test, keine Messdatei) startet nicht neu und ist sofort rot. Die Grenzen bleiben im
Programm (Messwiederholung, Farbreglerregel) und werden hier nicht beruehrt.

Aufruf:
  python -I werkzeuge/starttest/urteil.py lauf1 <rueckgabe> <messdatei_lauf1>
      Rueckgabe 0 = gruen oder Neustart noetig, sonst rot. Die Zeile "rc=<n>" nach $GITHUB_OUTPUT
      schreibt lauf.sh (eine Quelle, ohne \r); dieses Skript schreibt dorthin "zweiter_lauf=ja|nein"
      (Weisung P11-38: nein nur am Intel-Mac, wenn der 1. Lauf nur Messzeiten der Ausnahme P11-19 hat).
  python -I werkzeuge/starttest/urteil.py lauf2 <rueckgabe_lauf2> <messdatei_lauf1> <messdatei_lauf2>
      Rueckgabe 0 = gruen, 3 = derselbe Punkt in beiden Laeufen rot, 1 = Absturz im 2. Lauf.
  python -I werkzeuge/starttest/urteil.py selbsttest
      feste Faelle der Neustart-Regel und der Ausnahme Intel-Mac (Rueckgabe 0 = alle richtig).
  python -I werkzeuge/starttest/urteil.py github
      Welle CI schneller 2 (Weisung P12-131, Nico 1a): Urteil "GitHub oder echt" fuer den laufenden CI-Lauf
      (urteil_github.py; Job "urteil (GitHub oder echt)", immer Rueckgabe 0, nur Hinweis).

Feste, benannte Ausnahme Intel-Mac (Weisung P11-19, Nico 03.11.2026, Antwort 1a): nur wenn
LERNPLATTFORM_ZEITEN_NUR_INFO genau "macos-15-intel" ist (setzt ci.yml nur fuer tests (macos-15-intel)),
zaehlen Messzeiten ueber ihrer Grenze nicht als Rot. Sie stehen mit Wert, Grenze und allen
Einzelmessungen als INFO-Zeile in der Ausgabe. Layout-, Kontrast- und alle anderen Funde und jeder
Absturz bleiben rot. Messzeit = FEHLER-Zeile mit "<n> ms ueber [Grenze] <n> ms" (Messwiederholung,
Farbreglerregel) oder "(Grenze Median <n> ms" (Spiel Zeit je Bild).

Befristete Ausnahme Windows ohne Grafikkarte (Weisung P12-657, Chat mit Nachtvollmacht Nico 04.12.2026; entfaellt mit
Sammelliste 512): nur wenn RUNNER_OS "Windows" ist (GitHub setzt das), nur fuer den einmaligen Werkzeug-Messpunkt
OHNE_GRAFIK_PUNKTE (seit A 1.52.0 / Sammelliste 512 nur noch "3D-Ansicht oeffnen": jedes weitere 3D-Fenster laedt die schon
uebersetzten Shader-Programme, "Gebaeude entwerfen" und "Innenraum 3D" sind wieder streng) und nur wenn die Messdatei DESSELBEN Laufs die Zeile "Werkzeug 3D-Renderer: ..." mit "Microsoft Basic
Render Driver" hat, zaehlt eine Messzeit ueber der Grenze nicht als Rot, solange Wert und alle Einzelmessungen hoechstens
1 000 ms sind (darueber rot). Sie steht als "INFO Windows ohne Grafikkarte"-Zeile in der Ausgabe. Alles andere bleibt streng.

2. Lauf am Intel-Mac (Weisung P11-38, Nico 04.11.2026): hat der 1. Lauf dort NUR solche Messzeiten (jede andere
Zeile, z. B. Layout, Kontrast, Grenzen Dreiecke/Aufrufe, Rueckgabe 3 ohne erkannte Fehlerzeile, ist ein Fund),
folgt kein 2. Lauf: diese Messzeiten koennen den Lauf nicht rot machen, der 2. Lauf aenderte am Urteil nichts.
Jeder andere Fund und jedes andere System: 2. Lauf wie bisher.
"""
import contextlib
import importlib.util
import io
import os
import tempfile
import re
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import urteil_github  # noqa: E402  (Welle CI schneller 2)

AUSNAHME = "URTEIL: rot (Ausnahme"
LAYOUT_KOPF = "Layoutpruefung ("
# Beschreibende Zeilen unter der Layout-Kopfzeile (AutoMessung.cs), keine Funde; "W4-Ansichten"
# ist die Zeile zur 7,5-Minuten-Grenze der W4-Ansichten (Weisung P4-16, sonst waere jeder 2. Lauf rot)
LAYOUT_TEXT = ("  darin ", "  dazu ", "  und ", "  Groessen: ", "  W4-Ansichten ")
FEHLER = re.compile(r"FEHLER(?: \(([^)]*)\))?: ?(.*)")
OHNE_ZEILE = "Rueckgabe 3 ohne erkannte Fehlerzeile"
KONTRAST = re.compile(r"\s*(Kontrast [^:]*): .* UNTER ")
ZIFFERN = re.compile(r"[0-9]")
# Sammelliste 401: Vorsatz der Spiel-Messpunkte ("FEHLER: Spiel: <Messpunkt>: ...")
SPIEL = "Spiel"
AUSNAHME_INTEL_MAC = "macos-15-intel"
# Sammelliste 199: Rueckgabe des Wachhunds in lauf.sh (Programm nach STARTTEST_WACHHUND_MINUTEN noch nicht fertig)
HAENGER = 4
WACHHUND = re.compile(r"STARTTEST_WACHHUND_MINUTEN: (?:\$\{\{ matrix\.os == 'macos-15-intel' && (\d+) \|\| (\d+) \}\}|(\d+))")
ZEITLIMIT = re.compile(r"timeout-minutes: (?:\$\{\{ matrix\.os == 'macos-15-intel' && (\d+) \|\| (\d+) \}\}|(\d+))")
MESSZEIT = re.compile(r"[0-9][0-9.,]* ms ueber (?:Grenze )?[0-9][0-9.,]* ms|\(Grenze Median [0-9][0-9.,]* ms")


# Weisung P12-657: befristete Ausnahme Windows ohne Grafikkarte; seit Sammelliste 512 (A 1.52.0) nur noch das erste Oeffnen,
# das die Shader-Programme einmal uebersetzt
OHNE_GRAFIK_PUNKTE = ("3D-Ansicht oeffnen (bis zum Bild)",)
OHNE_GRAFIK_RENDERER = "Microsoft Basic Render Driver"
RENDERER_ZEILE = "Werkzeug 3D-Renderer: "
OHNE_GRAFIK_HOECHST = 1000.0
OHNE_GRAFIK_WERTE = re.compile(r"FEHLER: [^:]*: ([0-9][0-9.]*) ms ueber Grenze [0-9][0-9.]* ms; Einzelmessungen ([0-9][0-9., ]*) ms")


def ohne_grafik(punkt, zeile, zeilen):
    """Weisung P12-657 / Sammelliste 512: Messzeit des ersten Werkzeug-3D-Oeffnens auf Windows ohne Grafikkarte, hoechstens 1 000 ms?"""
    if os.environ.get("RUNNER_OS", "") != "Windows" or punkt not in OHNE_GRAFIK_PUNKTE:
        return False
    if not any(z.strip().startswith(RENDERER_ZEILE) and OHNE_GRAFIK_RENDERER in z for z in zeilen):
        return False
    treffer = OHNE_GRAFIK_WERTE.search(zeile)
    if not treffer:
        return False
    try:
        werte = [float(treffer.group(1))] + [float(w) for w in treffer.group(2).replace(" ", "").split(",") if w]
    except ValueError:
        return False
    return all(w <= OHNE_GRAFIK_HOECHST for w in werte)


def zeiten_nur_info():
    """Ausnahme Intel-Mac aktiv? Nur bei genau diesem Wert (Weisung P11-19)."""
    return os.environ.get("LERNPLATTFORM_ZEITEN_NUR_INFO", "") == AUSNAHME_INTEL_MAC


def messzeit(zeile):
    return "FEHLER" in zeile and MESSZEIT.search(zeile) is not None


def lesen(datei):
    try:
        with open(datei, encoding="utf-8") as f:
            return f.read().splitlines()
    except OSError:
        return None


def punkte(zeilen):
    """Messpunkt -> erste Zeile dazu (mit Wert, Grenze und Einzelmessungen)."""
    gefunden = {}
    im_layout = False
    for zeile in zeilen:
        if zeile.startswith(LAYOUT_KOPF):
            im_layout = True
            continue
        if im_layout:
            if zeile.startswith("  ") and not zeile.startswith("   "):
                if not zeile.startswith(LAYOUT_TEXT):
                    gefunden.setdefault(ZIFFERN.sub("", "Layout: " + zeile.strip()), zeile.strip())
                continue
            im_layout = False
        kontrast = KONTRAST.match(zeile)
        if kontrast:
            gefunden.setdefault(ZIFFERN.sub("", kontrast.group(1)), zeile.strip())
            continue
        if "FEHLER" not in zeile:
            continue
        text = zeile.strip()
        treffer = FEHLER.match(text)
        if treffer:
            vorne = treffer.group(1) + ": " if treffer.group(1) else ""
            teile = treffer.group(2).split(": ", 2)
            # Sammelliste 401 (Weisung P12-324 T5): "FEHLER: Spiel: <Messpunkt>: ..." hat den Messpunkt erst nach "Spiel: ";
            # vorher galten zwei verschiedene Spiel-Messpunkte als derselbe ("Spiel")
            punkt = vorne + (teile[0] + ": " + teile[1] if teile[0] == SPIEL and len(teile) == 3 else teile[0])
        else:
            punkt = text.split(": ", 1)[0]
        gefunden.setdefault(punkt, text)
    return gefunden


def absturz(rc, zeilen, lauf):
    if rc == HAENGER:
        return "Haenger im %s. Lauf: der Wachhund von lauf.sh hat den Lauf vor dem Schrittzeitlimit beendet (Rueckgabe 4, Angaben in der Ausgabe darueber), kein Neustart" % lauf
    if rc not in (0, 3):
        return "Rueckgabe %d im %s. Lauf (Absturz oder Abbruch), kein Neustart" % (rc, lauf)
    if zeilen is None:
        return "Messdatei des %s. Laufs fehlt (Absturz), kein Neustart" % lauf
    for zeile in zeilen:
        if zeile.startswith(AUSNAHME):
            return "Ausnahme im %s. Lauf (%s), kein Neustart" % (lauf, zeile)
    return None


def zweiter_lauf_noetig(zeilen):
    """Weisung P11-38: nach Rueckgabe 3 ein 2. Lauf, ausser am Intel-Mac bei nur Messzeiten der Ausnahme P11-19."""
    gefunden = punkte(zeilen)
    if not gefunden or not zeiten_nur_info():
        return True
    return not all(messzeit(zeile) for zeile in gefunden.values())


def ausgabe_setzen(name, wert):
    """Zeile fuer GitHub Actions (steps.<id>.outputs.<name>); ohne GITHUB_OUTPUT nichts."""
    ziel = os.environ.get("GITHUB_OUTPUT", "")
    if ziel:
        with open(ziel, "a", encoding="utf-8", newline="\n") as f:
            f.write("%s=%s\n" % (name, wert))


def lauf1(rc, datei):
    zeilen = lesen(datei)
    grund = absturz(rc, zeilen, 1)
    if grund:
        print("Start-Test ROT: " + grund)
        ausgabe_setzen("zweiter_lauf", "nein")
        return 1
    if rc == 0:
        print("Start-Test gruen im 1. Lauf")
        ausgabe_setzen("zweiter_lauf", "nein")
        return 0
    if not zweiter_lauf_noetig(zeilen):
        print("Start-Test gruen im 1. Lauf: nur Messzeiten der Ausnahme Intel-Mac, kein 2. Lauf (Weisung P11-38):")
        for zeile in punkte(zeilen).values():
            print("  INFO Intel-Mac (Ausnahme P11-19, zaehlt nicht): " + zeile)
        ausgabe_setzen("zweiter_lauf", "nein")
        return 0
    print("1. Lauf rot (Rueckgabe 3), es folgt ein 2. Lauf in neuem Prozess mit frischem Datenordner:")
    for punkt, zeile in punkte(zeilen).items():
        if zeiten_nur_info() and messzeit(zeile):
            print("  INFO Intel-Mac (Ausnahme P11-19, zaehlt nicht): " + zeile)
        elif ohne_grafik(punkt, zeile, zeilen):
            print("  INFO Windows ohne Grafikkarte (Ausnahme P12-657, zaehlt nicht, Grenze bis 1000 ms): " + zeile)
        else:
            print("  1. Lauf rot: " + zeile)
    ausgabe_setzen("zweiter_lauf", "ja")
    return 0


def lauf2(rc, datei1, datei2):
    zeilen2 = lesen(datei2)
    grund = absturz(rc, zeilen2, 2)
    if grund:
        print("Start-Test ROT: " + grund)
        return 1
    zeilen1 = lesen(datei1) or []
    erste = punkte(zeilen1) or {OHNE_ZEILE: OHNE_ZEILE}
    zweite = punkte(zeilen2)
    if rc == 3 and not zweite:
        zweite = {OHNE_ZEILE: OHNE_ZEILE}
    beide = [p for p in erste if p in zweite]
    if zeiten_nur_info():
        # Ausnahme Intel-Mac: Messzeiten ueber der Grenze nur als Information, alles andere bleibt rot
        for punkt in [p for p in beide if messzeit(erste[p]) and messzeit(zweite[p])]:
            print("INFO Intel-Mac (Ausnahme P11-19, zaehlt nicht): in beiden Laeufen ueber der Grenze: %s" % punkt)
            print("    1. Lauf: " + erste[punkt])
            print("    2. Lauf: " + zweite[punkt])
            beide.remove(punkt)
    # Weisung P12-657: Windows ohne Grafikkarte, drei Werkzeug-Punkte bis 1 000 ms nur als Information (befristet, Sammelliste 512)
    for punkt in [p for p in beide if ohne_grafik(p, erste[p], zeilen1) and ohne_grafik(p, zweite[p], zeilen2)]:
        print("INFO Windows ohne Grafikkarte (Ausnahme P12-657, zaehlt nicht, Grenze bis 1000 ms): in beiden Laeufen ueber der Grenze: %s" % punkt)
        print("    1. Lauf: " + erste[punkt])
        print("    2. Lauf: " + zweite[punkt])
        beide.remove(punkt)
    for punkt in erste:
        if punkt not in zweite:
            print("im 1. Lauf rot, im 2. Lauf gruen: %s, Einzelwerte: %s" % (punkt, erste[punkt]))
    for punkt in zweite:
        if punkt not in erste:
            print("im 2. Lauf rot, im 1. Lauf gruen: %s, Einzelwerte: %s" % (punkt, zweite[punkt]))
    if beide:
        print("Start-Test ROT: derselbe Messpunkt in beiden Laeufen rot:")
        for punkt in beide:
            print("  %s" % punkt)
            print("    1. Lauf: " + erste[punkt])
            print("    2. Lauf: " + zweite[punkt])
        return 3
    print("Start-Test gruen: kein Messpunkt in beiden Laeufen rot")
    return 0


def wachhund_unter_zeitlimit(pfad=".github/workflows/ci.yml"):
    """Sammelliste 199: jeder Schritt mit STARTTEST_WACHHUND_MINUTEN hat ein Zeitlimit, und der Wachhund liegt fuer
    jedes System darunter (sonst bricht GitHub wieder ohne Angaben ab). Ohne ci.yml (Aufruf ausserhalb des Repos)
    keine Pruefung."""
    if not os.path.exists(pfad):
        return 0
    with open(pfad, encoding="utf-8") as f:
        zeilen = f.read().splitlines()
    rot = 0
    limit = None
    gesehen = 0
    for zeile in zeilen:
        if zeile.lstrip().startswith("- name:") or zeile.lstrip().startswith("- uses:"):
            limit = None
        z = ZEITLIMIT.search(zeile)
        if z:
            limit = z.groups()
        w = WACHHUND.search(zeile)
        if w:
            gesehen += 1
            wert = w.groups()
            werte = (int(wert[2]), int(wert[2])) if wert[2] else (int(wert[0]), int(wert[1]))
            if limit is None:
                print("FEHLER: Selbsttest Wachhund: Schritt ohne timeout-minutes: " + zeile.strip())
                rot = 1
                continue
            grenzen = (int(limit[2]), int(limit[2])) if limit[2] else (int(limit[0]), int(limit[1]))
            if not all(0 < w_ < g for w_, g in zip(werte, grenzen)):
                print("FEHLER: Selbsttest Wachhund %s nicht unter Zeitlimit %s" % (werte, grenzen))
                rot = 1
    if gesehen == 0:
        print("FEHLER: Selbsttest Wachhund: kein STARTTEST_WACHHUND_MINUTEN in " + pfad)
        rot = 1
    else:
        print("Selbsttest Wachhund: %d Schritte, jeder Wachhund unter seinem Zeitlimit" % gesehen)
    return rot


def matrix_listen(ci):
    """Weisung P12-20: die Listen der tests-Matrix in ci.yml in der Reihenfolge voll, ohne-mac, schnell (Welle CI
    schneller 2: Stufe ohne-mac dazu; seit Weisung P12-835 A ohne eigene Liste werkzeug: die Jobs tests laufen in der
    Stufe werkzeug nicht mehr, alles vom Werkzeug steht in den Jobs werkzeug (...))."""
    import json
    with open(ci, encoding="utf-8") as f:
        text = f.read()
    # Sammelliste 323: die tests-Matrix (Eintraege mit "teil"); seit A 0.70.0 steht die pakete-Matrix davor
    zeile = re.search(r"include: \$\{\{ fromJSON\((.*\"teil\".*)\) \}\}", text)
    listen = re.findall(r"'(\[\{.*?\}\])'", zeile.group(1)) if zeile else []
    if len(listen) != 3:
        return None
    namen = [sorted(tests_name(e) for e in json.loads(l)) for l in listen]
    # Weisung P12-369 (Nico 2a): die kurzen Mac-Testjobs stehen im Job tests-mac-kurz (nur Stufe voll)
    namen[0] = sorted(namen[0] + [tests_name(e) for e in mac_kurz_liste(text)])
    return namen


def tests_name(e):
    return "tests (%s%s)" % (e["os"], ", " + e["teil"] if e["teil"] else "")


MAC_KURZ = "tests-mac-kurz"
PAKETE_MAC = "pakete-mac"
# Weisung P12-835 A (Nico 11.12.2026, "Tor trennen"): Jobs des Stadtbau-Werkzeugs; zaehlen nicht fuer das Release der
# Lernplattform (release.yml, paket_release.yml), voll fuer stadtbau_release.yml
WERKZEUG = "werkzeug"
WERKZEUG_MAC = "werkzeug-mac"
WERKZEUG_FEST = ["werkzeug (android, APK und Update-Probe)", "werkzeug (pakete win-x64)", "werkzeug (release, Entwurf zusammenstellen)"]
# A 1.63.0 (Weisung P12-901, Nico 13.12.2026): keine Werkzeug-Tests mehr am Mac; der Job werkzeug-mac darf nicht mehr stehen
WERKZEUG_MAC_SOLL = []
SCHALTER_OHNE_WERKZEUG = "export OHNE_WERKZEUG_JOBS=ja"


def ist_werkzeug_job(name):
    return name.startswith("werkzeug (")


def werkzeug_name(e):
    return "werkzeug (%s, %s)" % (e["os"], e["teil"])


def werkzeug_matrix(text):
    """Weisung P12-835 A: ([Eintraege voll/ohne-mac/werkzeug], [Eintraege schnell], [Eintraege werkzeug-mac]) der Jobs
    werkzeug und werkzeug-mac; None, wenn die Matrix des Jobs werkzeug nicht diese Form hat."""
    import json
    zeile = re.search(r"include: \$\{\{ fromJSON\((.*)\) \}\}", job_block(text, WERKZEUG) or "")
    if not zeile:
        return None
    listen = re.findall(r"'(\[\{.*?\}\])'", zeile.group(1))
    bedingung = zeile.group(1).split(" && '[", 1)[0]
    if len(listen) != 2 or not all("inputs.stufe == '%s'" % s in bedingung for s in ("voll", "ohne-mac", "werkzeug")):
        return None
    mac = re.search(r"include: \$\{\{ fromJSON\('(\[\{.*?\}\])'\) \}\}", job_block(text, WERKZEUG_MAC) or "")
    return json.loads(listen[0]), json.loads(listen[1]), json.loads(mac.group(1)) if mac else []


def werkzeug_jobs_voll(text):
    """Weisung P12-835 A: Namen aller Werkzeug-Jobs des vollen Laufs (Matrix werkzeug und werkzeug-mac, feste Namen)."""
    m = werkzeug_matrix(text)
    if m is None:
        return None
    fest = [n.strip() for n in re.findall(r"^    name: (.+)$", text, re.M) if "${{" not in n and ist_werkzeug_job(n.strip())]
    return sorted([werkzeug_name(e) for e in m[0] + m[2]] + fest)


def job_block(text, kennung):
    """Text des Jobs mit dieser Kennung in ci.yml (None, wenn es ihn nicht gibt)."""
    for k, block in zip(*[iter(re.split(r"^  ([a-z][a-z0-9_-]*):\n", text.split("\njobs:\n", 1)[1], flags=re.M)[1:])] * 2):
        if k == kennung:
            return block
    return None


def mac_kurz_listen(text):
    """Weisung L-64: (Eintraege vor Release, Eintraege sonst) der Matrix des Jobs tests-mac-kurz; None, wenn die Matrix nicht
    genau diese zwei Listen hat, gewaehlt ueber die Eingabe vor_release (erste Liste = vor Release)."""
    import json
    block = job_block(text, MAC_KURZ)
    zeile = re.search(r"include: \$\{\{ fromJSON\((.*)\) \}\}", block or "")
    if not zeile:
        return None
    listen = re.findall(r"'(\[\{.*?\}\])'", zeile.group(1))
    bedingung = zeile.group(1).split(" && '[", 1)[0]
    if len(listen) != 2 or bedingung != "github.event_name == 'workflow_dispatch' && inputs.vor_release":
        return None
    return json.loads(listen[0]), json.loads(listen[1])


def mac_kurz_liste(text):
    """Weisung P12-369: Eintraege der Matrix des Jobs tests-mac-kurz ([] ohne den Job); seit Weisung L-64 die Liste des
    Laufs vor einem Release (alle Jobs, die release.yml verlangt)."""
    listen = mac_kurz_listen(text)
    return listen[0] if listen else []


def nur_vor_release(ci=".github/workflows/ci.yml", texte=None, still=False):
    """Weisung L-64 (Nico 16.12.2026 14:15 MEZ, "Nur vor Releases"): tests (macos-15-intel, Metal) steht in tests-mac-kurz nur
    in der Liste vor Release, die Liste sonst ist dieselbe ohne ihn; ci.yml hat die Eingabe vor_release (boolean, Vorgabe
    false) und CI_VOR_RELEASE; release.yml, paket_release.yml und stadtbau_release.yml verlangen den Job (Liste soll), und
    lauf_waehlen.py lehnt einen sonst gruenen Lauf ohne ihn ab, nimmt ihn mit ihm. texte = {Pfad: Text} nur fuer Gegenproben."""
    import json
    pfade = [ci, ".github/workflows/release.yml", PAKET_RELEASE, ".github/workflows/stadtbau_release.yml"]
    if texte is None:
        if not all(os.path.exists(p) for p in pfade):
            return 0
        texte = {}
        for p in pfade:
            with open(p, encoding="utf-8") as f:
                texte[p] = f.read()
    funde = []
    listen = mac_kurz_listen(texte[ci])
    if listen is None:
        funde.append("tests-mac-kurz ohne die zwei Listen (vor Release / sonst) ueber inputs.vor_release")
    else:
        vor, sonst = ([tests_name(e) for e in l] for l in listen)
        if not set(urteil_github.NUR_VOR_RELEASE) <= set(vor):
            funde.append("Liste vor Release ohne %s" % urteil_github.NUR_VOR_RELEASE)
        if sonst != [n for n in vor if n not in urteil_github.NUR_VOR_RELEASE]:
            funde.append("Liste sonst ist nicht die Liste vor Release ohne %s: %s" % (urteil_github.NUR_VOR_RELEASE, sonst))
    if not re.search(r"\n      vor_release:\n        description: .+\n        type: boolean\n        default: false\n", texte[ci]):
        funde.append("ci.yml ohne Eingabe vor_release (boolean, Vorgabe false)")
    if "  CI_VOR_RELEASE: ${{ github.event_name == 'workflow_dispatch' && inputs.stufe == 'voll' && inputs.vor_release && 'ja' || 'nein' }}" not in texte[ci]:
        funde.append("ci.yml ohne CI_VOR_RELEASE fuer den Hinweis-Job")
    # Hinweis-Job: ohne vor_release fehlt die Messung mit Absicht (kein "nicht angelegt"), mit vor_release wird sie erwartet
    lesen = lambda pfad, name="soll": [z.strip() for z in (re.search(r"(?<![A-Za-z_])" + name + r"='(.*?)'", texte[pfad], re.S)
                                                         or re.match("()", "")).group(1).splitlines() if z.strip()]
    mit = urteil_github.erwartete_jobs("voll", lesen, vor_release=True)
    ohne_vr = urteil_github.erwartete_jobs("voll", lesen)
    if not set(urteil_github.NUR_VOR_RELEASE) <= set(mit) or set(urteil_github.NUR_VOR_RELEASE) & set(ohne_vr) \
            or sorted(set(mit) - set(ohne_vr)) != sorted(urteil_github.NUR_VOR_RELEASE):
        funde.append("Hinweis-Job erwartet die Messung falsch (mit vor_release %d, ohne %d Jobs)" % (len(mit), len(ohne_vr)))
    spec = importlib.util.spec_from_file_location("lauf_waehlen", os.path.join("werkzeuge", "release", "lauf_waehlen.py"))
    lw = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(lw)
    for p in pfade[1:]:
        block = re.search(r"(?<![A-Za-z_])soll='(.*?)'", texte[p], re.S)
        soll = sorted(z.strip() for z in block.group(1).splitlines() if z.strip()) if block else []
        if not set(urteil_github.NUR_VOR_RELEASE) <= set(soll):
            funde.append("%s verlangt %s nicht" % (os.path.basename(p), urteil_github.NUR_VOR_RELEASE))
            continue
        # Gegenprobe am echten Werkzeug: gleicher Stand, ein Lauf ohne die Messung wird abgelehnt, einer mit ihr genommen
        m, t = "a" * 40, "b" * 40
        def lauf(nr, jobs):
            return {"id": nr, "nummer": nr, "sha": m, "tree": t, "fazit": "success", "jobs": sorted(jobs) + [urteil_github.HILFSJOB]}
        ohne = [n for n in soll if n not in urteil_github.NUR_VOR_RELEASE]
        with contextlib.redirect_stdout(io.StringIO()):
            abgelehnt = lw.waehlen(m, t, [lauf(1, ohne)], {"voll": soll})[0] is None
            genommen = lw.waehlen(m, t, [lauf(2, soll)], {"voll": soll})[0] is not None
        if not abgelehnt or not genommen:
            funde.append("%s: lauf_waehlen.py nimmt einen Lauf ohne Intel-Metal (%s) oder lehnt den vollen ab (%s)"
                         % (os.path.basename(p), not abgelehnt, not genommen))
    if not still:
        for z in funde:
            print("FEHLER: Selbsttest nur vor Release (L-64): " + z)
        if not funde:
            print("Selbsttest nur vor Release (L-64): %s nur mit vor_release, drei Release-Workflows verlangen ihn, "
                  "lauf_waehlen.py lehnt einen Lauf ohne ihn ab" % ", ".join(urteil_github.NUR_VOR_RELEASE))
    return 1 if funde else 0


def nur_vor_release_gegenprobe(ci=".github/workflows/ci.yml"):
    """Gegenproben L-64: Intel-Metal wieder in jedem vollen Lauf, release.yml ohne Intel-Metal, ohne Eingabe vor_release = rot."""
    pfade = [ci, ".github/workflows/release.yml", PAKET_RELEASE, ".github/workflows/stadtbau_release.yml"]
    if not all(os.path.exists(p) for p in pfade):
        return 0
    texte = {}
    for p in pfade:
        with open(p, encoding="utf-8") as f:
            texte[p] = f.read()
    intel = '{"os":"macos-15-intel","teil":"Metal","kurz":"metal","metal":true}'
    sonst = "|| '[{\"os\":\"macos-15\",\"teil\":\"Metal\",\"kurz\":\"metal\",\"metal\":true}]'"
    gegen = [
        ("Intel-Metal in jedem vollen Lauf", ci, texte[ci].replace(sonst, sonst[:-2] + "," + intel + "]'", 1)),
        ("release.yml ohne Intel-Metal", ".github/workflows/release.yml",
         texte[".github/workflows/release.yml"].replace("          tests (macos-15-intel, Metal)\n", "", 1)),
        ("ohne Eingabe vor_release", ci, texte[ci].replace("      vor_release:\n", "      vor_releasx:\n", 1)),
    ]
    rot = 0
    for name, pfad, geaendert in gegen:
        if geaendert == texte[pfad] or nur_vor_release(ci, dict(texte, **{pfad: geaendert}), still=True) != 1:
            print("FEHLER: Selbsttest nur vor Release (L-64): Gegenprobe '%s' nicht rot" % name)
            rot = 1
    if not rot:
        print("Selbsttest nur vor Release (L-64): %d Gegenproben rot" % len(gegen))
    return rot


def mac_ordnung(ci=".github/workflows/ci.yml", text=None, still=False):
    """Weisung P12-369 (Nico 2a): tests-mac-kurz hat nur Mac-Eintraege, laeuft nur in der Stufe voll und nutzt die
    Schritte und die Umgebung des Jobs tests (Anker); pakete wartet mit needs auf ihn und startet auch bei Rot
    (!cancelled()); der Hinweis-Job wartet auch auf ihn. Seit Weisung P12-835 A enthalten die Jobs tests nichts mehr vom
    Werkzeug; seine Unit-Tests laufen im Job werkzeug (ubuntu, windows) und im Job werkzeug-mac (macos-15, macos-15-intel,
    nur voll, nach den Mac-Paketen), mit denselben Schritten (Anker)."""
    if text is None:
        if not os.path.exists(ci):
            return 0
        with open(ci, encoding="utf-8") as f:
            text = f.read()
    funde = []
    kurz = mac_kurz_liste(text)
    block = job_block(text, MAC_KURZ) or ""
    if not kurz or any(not e["os"].startswith("macos") for e in kurz):
        funde.append("tests-mac-kurz ohne Eintraege oder mit Nicht-Mac-Eintrag: %s" % [e["os"] for e in kurz])
    bedingung = re.search(r"^    if: (.+)$", block, re.M)
    if not bedingung or "inputs.stufe == 'voll'" not in bedingung.group(1) or "'ohne-mac'" in bedingung.group(1) \
            or "'werkzeug'" in bedingung.group(1):
        funde.append("tests-mac-kurz laeuft nicht nur in der Stufe voll")
    if "    env: *test_env\n" not in block or "    steps: *test_schritte\n" not in block \
            or "    env: &test_env\n" not in (job_block(text, "tests") or "") \
            or "    steps: &test_schritte\n" not in (job_block(text, "tests") or ""):
        funde.append("tests-mac-kurz nutzt nicht die Schritte und die Umgebung des Jobs tests")
    # Weisung P12-490 (Nico 30.11.2026): nur die Mac-Pakete (Job pakete-mac) warten auf tests-mac-kurz, auch bei Rot, nur in
    # voll und mit denselben Schritten (Anker); pakete (win-x64, linux-x64) wartet auf nichts und hat keinen Mac-Eintrag
    pakete = job_block(text, "pakete") or ""
    pakete_mac = job_block(text, PAKETE_MAC) or ""
    if "    needs: " + MAC_KURZ + "\n" not in pakete_mac or not re.search(r'^    if: "!cancelled\(\) && ', pakete_mac, re.M):
        funde.append("pakete-mac wartet nicht (auch bei Rot) auf tests-mac-kurz")
    bedingung_mac = re.search(r"^    if: (.+)$", pakete_mac, re.M)
    if not bedingung_mac or "inputs.stufe == 'voll'" not in bedingung_mac.group(1) or "'ohne-mac'" in bedingung_mac.group(1) \
            or "'werkzeug'" in bedingung_mac.group(1):
        funde.append("pakete-mac laeuft nicht nur in der Stufe voll")
    if "    env: *pakete_env\n" not in pakete_mac or "    steps: *pakete_schritte\n" not in pakete_mac \
            or "    env: &pakete_env\n" not in pakete or "    steps: &pakete_schritte\n" not in pakete:
        funde.append("pakete-mac nutzt nicht die Schritte und die Umgebung des Jobs pakete")
    if re.search(r"^    needs:", pakete, re.M):
        funde.append("pakete (win-x64, linux-x64) wartet auf einen anderen Job")
    win_linux = sorted(e["rid"] for e in paket_liste(text, "pakete"))
    mac = sorted(e["rid"] for e in paket_liste(text, PAKETE_MAC))
    if win_linux != ["linux-x64", "win-x64"] or mac != ["osx-arm64", "osx-x64"] \
            or any(not e["os"].startswith("macos") for e in paket_liste(text, PAKETE_MAC)):
        funde.append("Paket-Jobs falsch geteilt: pakete %s, pakete-mac %s" % (win_linux, mac))
    hinweis = re.search(r"^    needs: \[(.*)\]$", job_block(text, "urteil") or "", re.M)
    if not hinweis or MAC_KURZ not in [n.strip() for n in hinweis.group(1).split(",")] \
            or PAKETE_MAC not in [n.strip() for n in hinweis.group(1).split(",")]:
        funde.append("Hinweis-Job urteil wartet nicht auf tests-mac-kurz und pakete-mac")
    entwurf = re.search(r"^    needs: \[(.*)\]$", job_block(text, "release-entwurf") or "", re.M)
    if not entwurf or not {"pakete", PAKETE_MAC} <= {n.strip() for n in entwurf.group(1).split(",")} \
            or "needs.pakete-mac.result" not in (job_block(text, "release-entwurf") or ""):
        funde.append("release-entwurf wartet nicht auf pakete und pakete-mac")
    # Weisung P12-835 A: kein Job tests enthaelt noch etwas vom Werkzeug (Unit-Tests, Bau, Start-Test); die Unit-Tests des
    # Werkzeugs laufen im Job werkzeug (ubuntu, windows) und am Mac im Job werkzeug-mac (macos-15 und macos-15-intel, sie
    # duerfen nicht wegfallen), der nur in voll laeuft und mit needs (auch bei Rot) nach den Mac-Paketen startet
    import json
    zeile = re.search(r"include: \$\{\{ fromJSON\((.*\"teil\".*)\) \}\}", text)
    listen = re.findall(r"'(\[\{.*?\}\])'", zeile.group(1)) if zeile else []
    voll = (json.loads(listen[0]) if listen else []) + kurz
    if any(e.get("werkzeugtests") for e in voll):
        funde.append("Matrix tests nennt noch werkzeugtests: %s" % [tests_name(e) for e in voll if e.get("werkzeugtests")])
    for stelle in ("Stadtbau.Tests", "Stadtbau.Desktop", "MESSUNG_TEIL: stadtbau"):
        if stelle in (job_block(text, "tests") or ""):
            funde.append("Job tests enthaelt noch %s (gehoert in den Job werkzeug)" % stelle)
    werkzeug_schritte = job_block(text, WERKZEUG) or ""
    if "    steps: &werkzeug_schritte\n" not in werkzeug_schritte or "    env: &werkzeug_env\n" not in werkzeug_schritte:
        funde.append("Job werkzeug ohne Anker werkzeug_schritte/werkzeug_env")
    test_schritt = re.search(r"      - name: Tests Stadtbau-Werkzeug\n((?:        .*\n)+)", werkzeug_schritte)
    if not test_schritt or "dotnet test --project tests/Stadtbau.Tests" not in test_schritt.group(1) \
            or re.search(r"^        if:", test_schritt.group(1), re.M):
        funde.append("Job werkzeug: Schritt Tests Stadtbau-Werkzeug fehlt oder laeuft nicht in jedem Eintrag")
    # A 1.63.0 (Weisung P12-901, Nico 13.12.2026): am Mac kein Werkzeug (kein Job werkzeug-mac, kein Mac-Eintrag im Job
    # werkzeug) und kein altes Spiel (kein Mac-Eintrag der Jobs tests mit spiel; Unit-Tests am Mac mit dem Filter aus
    # werkzeuge/ci/mac_tests.py)
    m = werkzeug_matrix(text)
    mac_namen = sorted(werkzeug_name(e) for e in (m[2] if m else []))
    if job_block(text, WERKZEUG_MAC) is not None or mac_namen:
        funde.append("Werkzeug-Tests am Mac (Job werkzeug-mac) stehen wieder in ci.yml (P12-901)")
    if m and any(e["os"].startswith("macos") for e in m[0] + m[1]):
        funde.append("Mac-Eintrag in der Matrix des Jobs werkzeug (P12-901)")
    mac_tests = [e for e in voll if e["os"].startswith("macos")]
    if any(e.get("spiel") for e in mac_tests):
        funde.append("Mac-Job prueft das alte Spiel: %s (P12-901)" % [tests_name(e) for e in mac_tests if e.get("spiel")])
    if not mac_tests or any(not (e.get("einzel") or e.get("lernen") or e.get("metal")) for e in mac_tests):
        funde.append("Mac-Jobs tests ohne Lernteil (Einzeltests, Lernteil oder Metal)")
    test_block = job_block(text, "tests") or ""
    if "python3 -I werkzeuge/ci/mac_tests.py filter" not in test_block or "${{ env.MAC_OHNE_ALTES_SPIEL }}" not in test_block:
        funde.append("Unit-Tests am Mac ohne den Filter aus mac_tests.py (altes Spiel liefe am Mac)")
    hinweis_needs = [n.strip() for n in hinweis.group(1).split(",")] if hinweis else []
    fehlen = [k for k in (WERKZEUG, "pakete-stadtbau", "android-werkzeug", "release-werkzeug") if k not in hinweis_needs]
    if fehlen:
        funde.append("Hinweis-Job urteil wartet nicht auf %s" % fehlen)
    if not still:
        for z in funde:
            print("FEHLER: Selbsttest Mac-Ordnung: " + z)
        if not funde:
            print("Selbsttest Mac-Ordnung: tests-mac-kurz %d Mac-Jobs, pakete-mac wartet darauf, pakete nicht, am Mac kein Werkzeug "
                  "und kein altes Spiel (P12-901), Job tests ohne Werkzeug" % len(kurz))
    return 1 if funde else 0


def mac_ordnung_gegenprobe(ci=".github/workflows/ci.yml"):
    """Gegenproben: ubuntu in tests-mac-kurz, pakete ohne needs, pakete ohne !cancelled(), Werkzeug-Tests im langen
    Mac-Job, tests-mac-kurz ohne Anker = rot."""
    if not os.path.exists(ci):
        return 0
    with open(ci, encoding="utf-8") as f:
        text = f.read()
    gegen = [
        ("ubuntu in tests-mac-kurz", text.replace("vor_release && '[{\"os\":\"macos-15\",\"teil\":\"Metal\"",
                                                 "vor_release && '[{\"os\":\"ubuntu-latest\",\"teil\":\"X\",\"kurz\":\"x\"},{\"os\":\"macos-15\",\"teil\":\"Metal\"", 1)),
        ("pakete-mac ohne needs", text.replace("    needs: " + MAC_KURZ + "\n", "", 1)),
        ("pakete-mac ohne !cancelled()", text.replace('    if: "!cancelled() && (github.event.action != \'labeled\' || github.event.label.name == \'voll\') && ((github.event_name',
                                                       '    if: "(github.event.action != \'labeled\' || github.event.label.name == \'voll\') && ((github.event_name', 1)),
        ("pakete wartet auf Mac-Tests", text.replace("    env: &pakete_env\n", "    needs: " + MAC_KURZ + "\n    env: &pakete_env\n", 1)),
        ("osx-arm64 im Job pakete", text.replace("fromJSON('[{\"os\":\"windows-latest\",\"rid\":\"win-x64\"}", "fromJSON('[{\"os\":\"macos-15\",\"rid\":\"osx-arm64\"},{\"os\":\"windows-latest\",\"rid\":\"win-x64\"}", 1)),
        ("pakete-mac ohne Anker", text.replace("    steps: *pakete_schritte\n", "    steps:\n      - run: true\n", 1)),
        ("release-entwurf ohne pakete-mac", text.replace("needs: [pakete, pakete-mac, ", "needs: [pakete, ", 1)),
        ("Werkzeug-Tests im langen Mac-Job", text.replace("\"teil\":\"Einzeltests und Lernteil\",\"kurz\":\"einzel-lernen\",\"einzel\":true,\"lernen\":true}",
                                                           "\"teil\":\"Einzeltests und Lernteil\",\"kurz\":\"einzel-lernen\",\"einzel\":true,\"lernen\":true,\"werkzeugtests\":true}", 1)),
        # A 1.63.0 (P12-901): Werkzeug-Tests wieder am Mac / altes Spiel wieder am Mac / Mac-Tests ohne Filter = rot
        ("Werkzeug-Tests wieder am Mac", text.replace("  pakete-stadtbau:\n", "  werkzeug-mac:\n    needs: pakete-mac\n    strategy:\n      matrix:\n        include: ${{ fromJSON('[{\"os\":\"macos-15\",\"teil\":\"Tests\",\"kurz\":\"werkzeug\"}]') }}\n    env: *werkzeug_env\n    steps: *werkzeug_schritte\n\n  pakete-stadtbau:\n", 1)),
        ("Intel-Mac wieder mit Spiel", text.replace("{\"os\":\"macos-15-intel\",\"teil\":\"Einzeltests\",\"kurz\":\"einzel\",\"einzel\":true}",
                                                   "{\"os\":\"macos-15-intel\",\"teil\":\"Einzeltests und Spiel\",\"kurz\":\"einzel-spiel\",\"einzel\":true,\"spiel\":true}", 1)),
        ("Mac-Tests ohne Filter", text.replace(" ${{ env.MAC_OHNE_ALTES_SPIEL }}\n", "\n", 1)),
        ("Schritt Tests Stadtbau-Werkzeug nur unter Linux", text.replace("      - name: Tests Stadtbau-Werkzeug\n", "      - name: Tests Stadtbau-Werkzeug\n        if: runner.os == 'Linux'\n", 1)),
        ("Werkzeug-Start-Test wieder im Job tests", text.replace("      - name: Desktop bauen\n", "      - name: Werkzeug bauen\n        run: dotnet build src/Stadtbau.Desktop -c Release\n      - name: Desktop bauen\n", 1)),
        ("Hinweis-Job ohne werkzeug", text.replace("release-entwurf, werkzeug, android-werkzeug", "release-entwurf, android-werkzeug", 1)),
        ("tests-mac-kurz ohne Anker", text.replace("    steps: *test_schritte\n", "    steps:\n      - run: true\n", 1)),
        ("Hinweis-Job ohne tests-mac-kurz", text.replace("needs: [tests, tests-mac-kurz, ", "needs: [tests, ", 1)),
        ("Hinweis-Job ohne pakete-mac", text.replace("tests-mac-kurz, pakete, pakete-mac, ", "tests-mac-kurz, pakete, ", 1)),
    ]
    rot = 0
    for name, geaendert in gegen:
        if geaendert == text or mac_ordnung(text=geaendert, still=True) != 1:
            print("FEHLER: Selbsttest Mac-Ordnung: Gegenprobe '%s' nicht rot" % name)
            rot = 1
    if not rot:
        print("Selbsttest Mac-Ordnung: %d Gegenproben rot" % len(gegen))
    return rot


def soll_liste(release, name="soll"):
    """Liste <name>='...' (eine Zeile je Job) aus einem Release-Workflow, None ohne Liste."""
    with open(release, encoding="utf-8") as f:
        block = re.search(r"(?<![A-Za-z_])" + name + r"='(.*?)'", f.read(), re.S)
    return None if not block else [z.strip() for z in block.group(1).splitlines() if z.strip()]


def tests_jobs_gleich_release(ci=".github/workflows/ci.yml", release=".github/workflows/release.yml"):
    """Weisung P11-38: die Namen der tests-Jobs des vollen Laufs (Matrix in ci.yml) stehen genau so in der Liste,
    die release.yml vor dem Release als gruen verlangt (sonst wuerde ein Teil still fehlen oder das Release nie
    starten). Ohne beide Dateien keine Pruefung."""
    if not (os.path.exists(ci) and os.path.exists(release)):
        return 0
    listen = matrix_listen(ci)
    if not listen:
        print("FEHLER: Selbsttest Jobs: Matrix der tests-Jobs (voll, ohne-mac, werkzeug, schnell) in " + ci + " nicht gefunden")
        return 1
    voll = listen[0]
    soll = sorted(z for z in (soll_liste(release) or []) if z.startswith("tests ("))
    if voll != soll:
        print("FEHLER: Selbsttest Jobs: ci.yml %s, release.yml %s" % (voll, soll))
        return 1
    print("Selbsttest Jobs: %d tests-Jobs im vollen Lauf, gleich der Liste in %s" % (len(voll), os.path.basename(release)))
    return 0


def jobs_werkzeug(ci):
    """Weisung P12-20: alle Jobs der Stufe werkzeug laut ci.yml: die Jobs der Matrix werkzeug (seit Weisung P12-835 A, vorher
    die tests-Jobs der Werkzeug-Matrix) und jeder Job mit festem Namen, dessen if die Stufe werkzeug nennt oder keine
    Stufe einschraenkt (sollwerte); ein if, das die Stufe werkzeug ausschliesst (!(...)), zaehlt nicht."""
    with open(ci, encoding="utf-8") as f:
        text = f.read()
    m = werkzeug_matrix(text)
    if m is None:
        return None
    # Weisung P12-835 A: die Jobs tests laufen in der Stufe werkzeug nicht mehr, dafuer die Matrix des Jobs werkzeug
    jobs = [werkzeug_name(e) for e in m[0]]
    teile = re.split(r"^  [a-z][a-z0-9_-]*:\n", text.split("\njobs:\n", 1)[1], flags=re.M)[1:]
    for teil in teile:
        name = re.search(r"^    name: (.+)$", teil, re.M)
        bedingung = re.search(r"^    if: (.+)$", teil, re.M)
        if not name or "${{" in name.group(1) or name.group(1).strip() == urteil_github.HILFSJOB:
            continue
        b = bedingung.group(1) if bedingung else ""
        if ("inputs.stufe == 'werkzeug'" in b and "!((github.event_name == 'workflow_dispatch' && inputs.stufe == 'werkzeug')" not in b) \
                or "inputs.stufe" not in b:
            jobs.append(name.group(1).strip())
    return sorted(jobs)


def werkzeug_jobs_gleich_release(ci=".github/workflows/ci.yml", release=".github/workflows/stadtbau_release.yml"):
    """Weisung P12-20: der Werkzeug-Release nimmt auch den gruenen Lauf werkzeug; seine Liste soll_werkzeug in
    stadtbau_release.yml ist genau die Jobs der Stufe werkzeug in ci.yml (keine Mac-Jobs, keine Lernplattform-Pakete)."""
    if not (os.path.exists(ci) and os.path.exists(release)):
        return 0
    ist = jobs_werkzeug(ci)
    soll = soll_liste(release, "soll_werkzeug")
    if ist is None or soll is None:
        print("FEHLER: Selbsttest Werkzeug-Jobs: Matrix in %s oder Liste soll_werkzeug in %s nicht gefunden" % (ci, release))
        return 1
    soll = sorted(soll)
    if ist != soll:
        print("FEHLER: Selbsttest Werkzeug-Jobs: ci.yml %s, %s %s" % (ist, os.path.basename(release), soll))
        return 1
    mac = [j for j in ist if "macos" in j or re.fullmatch(r"pakete \((win-x64|linux-x64|osx-arm64|osx-x64)\)", j)]
    if mac:
        print("FEHLER: Selbsttest Werkzeug-Jobs: Mac-Jobs oder Lernplattform-Pakete in der Stufe werkzeug: %s" % mac)
        return 1
    print("Selbsttest Werkzeug-Jobs: %d Jobs der Stufe werkzeug, gleich der Liste in %s" % (len(ist), os.path.basename(release)))
    return 0


def werkzeug_listen_getrennt(texte=None, still=False):
    """Weisung P12-835 A (Nico 11.12.2026, "Tor trennen"): release.yml und paket_release.yml nennen keinen Job "werkzeug (...)"
    und setzen OHNE_WERKZEUG_JOBS=ja (lauf_waehlen.py laesst die Werkzeug-Jobs weg); stadtbau_release.yml nennt in soll
    genau die Liste der Lernplattform plus alle Werkzeug-Jobs des vollen Laufs laut ci.yml (seit A 1.63.0, P12-901: 5, keiner am Mac) und
    setzt den Schalter nicht. texte = {Pfad: Text} nur fuer Gegenproben."""
    pfade = {"ci": ".github/workflows/ci.yml", "lp": ".github/workflows/release.yml", "paket": PAKET_RELEASE,
             "werkzeug": ".github/workflows/stadtbau_release.yml"}
    if texte is None:
        if not all(os.path.exists(p) for p in pfade.values()):
            return 0
        texte = {}
        for p in pfade.values():
            with open(p, encoding="utf-8") as f:
                texte[p] = f.read()

    def liste(pfad, name="soll"):
        block = re.search(r"(?<![A-Za-z_])" + name + r"='(.*?)'", texte[pfad], re.S)
        return None if not block else sorted(z.strip() for z in block.group(1).splitlines() if z.strip())
    funde = []
    voll_w = werkzeug_jobs_voll(texte[pfade["ci"]])
    if voll_w is None or len(voll_w) != 5 or not set(WERKZEUG_FEST) <= set(voll_w) or any("macos" in j for j in voll_w):
        funde.append("Werkzeug-Jobs des vollen Laufs in ci.yml nicht die 5 erwarteten ohne Mac (P12-901): %s" % voll_w)
    lp = liste(pfade["lp"]) or []
    for k in ("lp", "paket"):
        l = liste(pfade[k]) or []
        if [j for j in l if ist_werkzeug_job(j)]:
            funde.append("%s zaehlt Werkzeug-Jobs: %s" % (os.path.basename(pfade[k]), [j for j in l if ist_werkzeug_job(j)]))
        if SCHALTER_OHNE_WERKZEUG not in texte[pfade[k]]:
            funde.append("%s ohne %s" % (os.path.basename(pfade[k]), SCHALTER_OHNE_WERKZEUG))
        if l != lp:
            funde.append("%s hat eine andere Liste als release.yml" % os.path.basename(pfade[k]))
    # Weisung L-63 (M5): Windows Lernteil | Spiel als zwei Jobs, darum 19 (vorher 18); Intel-Metal (L-64) steht weiter darin;
    # Weisung GU-04: dazu die Jobs godot_spiel (prueft godot_im_tor einzeln)
    ohne_godot = [j for j in lp if not j.startswith(urteil_github.GODOT_PRAEFIX)]
    # Weisung GU-45g (A 1.67.0, altes Spiel geloescht): Job tests (windows-latest, Spiel) gestrichen, darum 18
    if len(ohne_godot) != 18:
        funde.append("release.yml verlangt %d statt 18 Jobs (ohne godot_spiel)" % len(ohne_godot))
    w = liste(pfade["werkzeug"]) or []
    if voll_w is not None and w != sorted(lp + voll_w):
        funde.append("stadtbau_release.yml soll ist nicht Lernplattform + Werkzeug-Jobs (fehlen %s, zu viel %s)"
                     % (sorted(set(lp + voll_w) - set(w)), sorted(set(w) - set(lp + voll_w))))
    if SCHALTER_OHNE_WERKZEUG in texte[pfade["werkzeug"]]:
        funde.append("stadtbau_release.yml setzt %s (dort zaehlen die Werkzeug-Jobs voll)" % SCHALTER_OHNE_WERKZEUG)
    if not still:
        for z in funde:
            print("FEHLER: Selbsttest Werkzeug-Tor: " + z)
        if not funde:
            print("Selbsttest Werkzeug-Tor (P12-835 A): Lernplattform %d Jobs ohne Werkzeug, Werkzeug-Release %d Jobs (mit %d Werkzeug-Jobs)"
                  % (len(lp), len(w), len(voll_w)))
    return 1 if funde else 0


# Weisung GU-04: Name des Jobs godot-spiel in ci.yml (Aufruf von godot_spiel.yml, Vorsatz der Jobnamen "godot_spiel / ")
GODOT_AUFRUF = "godot_spiel"


def godot_im_tor(texte=None, still=False):
    """Weisung GU-04 (Nico 17.12.2026, GU-02 Frage 1 = a): ab A 1.66.0 ein Lauf, ein Tor. ci.yml ruft im vollen Lauf
    godot_spiel.yml auf (Job godot-spiel, name godot_spiel, uses, Eingabe aus_ci, nur Stufe voll, der Hinweis-Job wartet auf
    ihn); godot_spiel.yml kennt workflow_call und laesst seinen eigenen Hinweis-Job aus ci.yml weg; die Liste soll von
    release.yml, paket_release.yml und stadtbau_release.yml nennt genau alle Jobs von godot_spiel.yml mit "godot_spiel / ".
    texte = {Pfad: Text} nur fuer Gegenproben."""
    pfade = {"ci": ".github/workflows/ci.yml", "godot": urteil_github.GODOT_WORKFLOW, "lp": ".github/workflows/release.yml",
             "paket": PAKET_RELEASE, "werkzeug": ".github/workflows/stadtbau_release.yml"}
    if texte is None:
        if not all(os.path.exists(p) for p in pfade.values()):
            return 0
        texte = {}
        for p in pfade.values():
            with open(p, encoding="utf-8") as f:
                texte[p] = f.read()
    funde = []
    try:
        soll = sorted(urteil_github.GODOT_PRAEFIX + n for n in urteil_github.godot_jobs(text=texte[pfade["godot"]]))
    except (ValueError, KeyError) as e:
        soll = []
        funde.append("Jobs von godot_spiel.yml nicht lesbar (%s)" % e)
    if not soll:
        funde.append("godot_spiel.yml ohne Jobs")
    ruf = job_block(texte[pfade["ci"]], "godot-spiel") or ""
    if not ruf:
        funde.append("ci.yml ruft godot_spiel.yml nicht auf (Job godot-spiel fehlt)")
    else:
        if "    uses: ./.github/workflows/godot_spiel.yml\n" not in ruf:
            funde.append("Job godot-spiel in ci.yml nutzt nicht ./.github/workflows/godot_spiel.yml")
        if not re.search(r"^    name: godot_spiel$", ruf, re.M):
            funde.append("Job godot-spiel in ci.yml heisst nicht godot_spiel (Jobnamen der Listen)")
        if not re.search(r"^      aus_ci: true$", ruf, re.M):
            funde.append("Job godot-spiel in ci.yml ohne aus_ci: true")
        b = re.search(r"^    if: (.+)$", ruf, re.M)
        if not b or "inputs.stufe == 'voll'" not in b.group(1) or "'ohne-mac'" in b.group(1) or "'werkzeug'" in b.group(1):
            funde.append("Job godot-spiel in ci.yml laeuft nicht genau in der Stufe voll")
    hinweis = re.search(r"^    needs: \[(.*)\]$", job_block(texte[pfade["ci"]], "urteil") or "", re.M)
    if not hinweis or "godot-spiel" not in {n.strip() for n in hinweis.group(1).split(",")}:
        funde.append("Hinweis-Job urteil in ci.yml wartet nicht auf godot-spiel")
    g = texte[pfade["godot"]]
    if not re.search(r"^  workflow_call:\n    inputs:\n      aus_ci:\n", g, re.M):
        funde.append("godot_spiel.yml ohne workflow_call mit Eingabe aus_ci")
    if not re.search(r'^    if: "!cancelled\(\) && !inputs\.aus_ci"$', job_block(g, "urteil") or "", re.M):
        funde.append("Hinweis-Job von godot_spiel.yml laeuft auch aus ci.yml (doppeltes Urteil)")
    # A 1.67.1 (Weisung GU-45j 2c): der eigene Hinweis-Job wartet auf jeden anderen Job der Datei, sonst fehlt einer im Urteil
    alle = set(re.findall(r"^  ([a-z][a-z0-9-]*):$", g[g.index("\njobs:\n"):], re.M)) - {"urteil"} if "\njobs:\n" in g else set()
    wartet = re.search(r"^    needs: \[(.*)\]$", job_block(g, "urteil") or "", re.M)
    offen = sorted(alle - {n.strip() for n in wartet.group(1).split(",")}) if wartet else sorted(alle)
    if offen:
        funde.append("Hinweis-Job von godot_spiel.yml wartet nicht auf %s" % ", ".join(offen))
    for k in ("lp", "paket", "werkzeug"):
        block = re.search(r"(?<![A-Za-z_])soll='(.*?)'", texte[pfade[k]], re.S)
        ist = sorted(z.strip() for z in block.group(1).splitlines() if z.strip().startswith(urteil_github.GODOT_PRAEFIX)) if block else []
        if ist != soll:
            funde.append("%s: Jobs godot_spiel nicht gleich godot_spiel.yml (fehlen %s, zu viel %s)"
                         % (os.path.basename(pfade[k]), sorted(set(soll) - set(ist))[:2], sorted(set(ist) - set(soll))[:2]))
    if not still:
        for z in funde:
            print("FEHLER: Selbsttest Godot-Tor: " + z)
        if not funde:
            print("Selbsttest Godot-Tor (GU-04): ci.yml ruft godot_spiel.yml (nur voll), %d Jobs godot_spiel in allen drei Listen" % len(soll))
    return 1 if funde else 0


def godot_im_tor_gegenprobe():
    """Gegenproben GU-04: ein Godot-Job fehlt in release.yml, ein neuer Job in godot_spiel.yml fehlt in den Listen, ci.yml
    ohne den Aufruf, Aufruf auch in ohne-mac, Hinweis-Job ohne godot-spiel, eigener Hinweis-Job auch aus ci.yml = rot."""
    pfade = [".github/workflows/ci.yml", urteil_github.GODOT_WORKFLOW, ".github/workflows/release.yml", PAKET_RELEASE,
             ".github/workflows/stadtbau_release.yml"]
    if not all(os.path.exists(p) for p in pfade):
        return 0
    texte = {}
    for p in pfade:
        with open(p, encoding="utf-8") as f:
            texte[p] = f.read()
    ci, godot, lp = pfade[0], pfade[1], pfade[2]

    def mit(pfad, alt, neu):
        d = dict(texte)
        d[pfad] = texte[pfad].replace(alt, neu, 1)
        return d if d[pfad] != texte[pfad] else None
    faelle = [
        ("release.yml ohne Godot-Emulator", mit(lp, "          godot_spiel / android (Emulator, App -> Godot -> App)\n", "")),
        ("neuer Job in godot_spiel.yml", mit(godot, "\n  urteil:\n", "\n  neu:\n    name: neu (Probe)\n    runs-on: ubuntu-latest\n\n  urteil:\n")),
        ("ci.yml ohne Aufruf", mit(ci, "    uses: ./.github/workflows/godot_spiel.yml\n", "")),
        ("Aufruf auch ohne-mac", mit(ci, "    name: godot_spiel\n    if: \"(github.event.action != 'labeled' || github.event.label.name == 'voll')",
                                     "    name: godot_spiel\n    if: \"(github.event.action != 'labeled' || github.event.label.name == 'voll' || github.event.label.name == 'ohne-mac')")),
        ("Hinweis-Job ohne godot-spiel", mit(ci, ", release-werkzeug, godot-spiel]", ", release-werkzeug]")),
        ("Hinweis-Job godot_spiel ohne Start-Test Spiel", mit(godot, "    needs: [godot, startmessung, ", "    needs: [godot, ")),
        ("Hinweis-Job godot_spiel auch aus ci.yml", mit(godot, '"!cancelled() && !inputs.aus_ci"', '"!cancelled()"')),
    ]
    rot = 0
    for name, geaendert in faelle:
        if geaendert is None or godot_im_tor(geaendert, still=True) != 1:
            print("FEHLER: Selbsttest Godot-Tor: Gegenprobe '%s' nicht rot" % name)
            rot = 1
    if not rot:
        print("Selbsttest Godot-Tor: %d Gegenproben rot" % len(faelle))
    return rot


def werkzeug_listen_gegenprobe():
    """Gegenproben P12-835 A: release.yml mit Werkzeug-Job, release.yml ohne Schalter, stadtbau_release.yml ohne einen
    Werkzeug-Job, stadtbau_release.yml mit Schalter, ci.yml mit Werkzeug-Tests am Mac (P12-901) = rot."""
    pfade = [".github/workflows/ci.yml", ".github/workflows/release.yml", PAKET_RELEASE, ".github/workflows/stadtbau_release.yml"]
    if not all(os.path.exists(p) for p in pfade):
        return 0
    texte = {}
    for p in pfade:
        with open(p, encoding="utf-8") as f:
            texte[p] = f.read()
    ci, lp, pk, sb = pfade

    def mit(pfad, alt, neu):
        d = dict(texte)
        d[pfad] = texte[pfad].replace(alt, neu, 1)
        return d if d[pfad] != texte[pfad] else None
    faelle = [
        ("release.yml zaehlt werkzeug (pakete win-x64)", mit(lp, "          pakete (win-x64)\n", "          pakete (win-x64)\n          werkzeug (pakete win-x64)\n")),
        ("release.yml ohne Schalter", mit(lp, SCHALTER_OHNE_WERKZEUG, "true")),
        ("paket_release.yml ohne Schalter", mit(pk, SCHALTER_OHNE_WERKZEUG, "true")),
        ("stadtbau_release.yml ohne Werkzeug-Start-Test Windows", mit(sb, "          werkzeug (windows-latest, Tests und Start-Test)\n", "", )),
        ("stadtbau_release.yml mit Schalter", mit(sb, "          export SOLL_WERKZEUG=", "          " + SCHALTER_OHNE_WERKZEUG + "\n          export SOLL_WERKZEUG=")),
        # P12-901: ein Werkzeug-Job am Mac (wieder werkzeug-mac) ist rot
        ("ci.yml mit Werkzeug-Tests am Mac", mit(ci, "  pakete-stadtbau:\n", "  werkzeug-mac:\n    name: werkzeug (${{ matrix.os }}, ${{ matrix.teil }})\n    needs: pakete-mac\n    strategy:\n      matrix:\n        include: ${{ fromJSON('[{\"os\":\"macos-15\",\"teil\":\"Tests\",\"kurz\":\"werkzeug\"}]') }}\n    env: *werkzeug_env\n    steps: *werkzeug_schritte\n\n  pakete-stadtbau:\n")),
    ]
    rot = 0
    for name, geaendert in faelle:
        if geaendert is None or werkzeug_listen_getrennt(geaendert, still=True) != 1:
            print("FEHLER: Selbsttest Werkzeug-Tor: Gegenprobe '%s' nicht rot" % name)
            rot = 1
    if not rot:
        print("Selbsttest Werkzeug-Tor: %d Gegenproben rot" % len(faelle))
    return rot


def selbsttest_werkzeug_gegenprobe():
    """Gegenprobe: eine stadtbau_release.yml, deren Liste soll_werkzeug einen Mac-Job nennt, ist rot."""
    import tempfile
    ci, release = ".github/workflows/ci.yml", ".github/workflows/stadtbau_release.yml"
    if not (os.path.exists(ci) and os.path.exists(release)):
        return 0
    with open(release, encoding="utf-8") as f:
        text = f.read()
    falsch = text.replace("soll_werkzeug='", "soll_werkzeug='tests (macos-15, Spiel und Metal)\n", 1)
    if falsch == text:
        print("FEHLER: Selbsttest Werkzeug-Jobs: Gegenprobe ohne Liste soll_werkzeug in " + release)
        return 1
    with tempfile.TemporaryDirectory() as ordner:
        pfad = os.path.join(ordner, "stadtbau_release.yml")
        with open(pfad, "w", encoding="utf-8") as f:
            f.write(falsch)
        with contextlib.redirect_stdout(io.StringIO()):
            rc = werkzeug_jobs_gleich_release(ci, pfad)
    if rc != 1:
        print("FEHLER: Selbsttest Werkzeug-Jobs: Gegenprobe mit Mac-Job nicht rot")
        return 1
    print("Selbsttest Werkzeug-Jobs: Gegenprobe mit Mac-Job rot")
    return 0


def still(aufruf, *argumente, ausgabe=None):
    """Fall des Selbsttests ohne seine Ausgabe (Sammelliste 212: die festen Zeilen wie "Netzwerkdesig|n" standen im
    Protokoll und sahen wie echte Funde aus); Rueckgabe und Text, der Text nur bei einem falschen Ergebnis gezeigt.
    GITHUB_OUTPUT des Schritts bleibt unberuehrt; ausgabe = eigene Datei fuer die Zeile zweiter_lauf."""
    puffer = io.StringIO()
    alt = os.environ.pop("GITHUB_OUTPUT", None)
    if ausgabe:
        os.environ["GITHUB_OUTPUT"] = ausgabe
    try:
        with contextlib.redirect_stdout(puffer):
            ist = aufruf(*argumente)
    finally:
        os.environ.pop("GITHUB_OUTPUT", None)
        if alt is not None:
            os.environ["GITHUB_OUTPUT"] = alt
    return ist, puffer.getvalue()


def feste_jobs_gleich_release(ci=".github/workflows/ci.yml", release=".github/workflows/release.yml"):
    """Welle Sammelliste 217 (Weisung P12-14): die Jobs mit festem Namen (ohne Matrix, z. B. "sollwerte (Pruefsummen)"
    und android) stehen genau so in der Liste von release.yml; ein umbenannter oder entfernter Job (vorher
    "vergleichswerte") wuerde sonst das Release nie starten lassen. Ohne beide Dateien keine Pruefung."""
    if not (os.path.exists(ci) and os.path.exists(release)):
        return 0
    with open(ci, encoding="utf-8") as f:
        # Weisung P12-835 A: die Werkzeug-Jobs (feste Namen werkzeug (...)) prueft werkzeug_listen_getrennt
        fest = sorted(set(m.strip() for m in re.findall(r"^    name: (.+)$", f.read(), re.M)
                          if "${{" not in m and m.strip() != urteil_github.HILFSJOB and not ist_werkzeug_job(m.strip())
                          and m.strip() != GODOT_AUFRUF))
    liste = soll_liste(release)
    if liste is None:
        print("FEHLER: Selbsttest feste Jobs: Liste soll='...' in " + release + " nicht gefunden")
        return 1
    # Matrix-Jobs (tests (...), pakete (<rid>)) prueft tests_jobs_gleich_release bzw. die Matrix; feste Namen wie
    # "sollwerte (Pruefsummen)" zaehlen hier mit; die Werkzeug-Jobs (seit Weisung P12-835 A, vorher "pakete (stadtbau win-x64)")
    # prueft werkzeug_listen_getrennt; die Jobs godot_spiel (Weisung GU-04, Aufruf von godot_spiel.yml) prueft godot_im_tor
    soll = sorted(z for z in liste
                  if not z.startswith("tests (") and not re.fullmatch(r"pakete \([a-z0-9-]+\)", z) and not ist_werkzeug_job(z)
                  and not z.startswith(urteil_github.GODOT_PRAEFIX))
    if fest != soll:
        print("FEHLER: Selbsttest feste Jobs: ci.yml %s, release.yml %s" % (fest, soll))
        return 1
    print("Selbsttest feste Jobs: %s gleich der Liste in %s" % (", ".join(fest), os.path.basename(release)))
    return 0


def selbsttest_feste_jobs_gegenprobe():
    """Gegenprobe: eine release.yml mit dem alten Job "vergleichswerte (Python 3.12)" ist rot."""
    import tempfile
    ci, release = ".github/workflows/ci.yml", ".github/workflows/release.yml"
    if not (os.path.exists(ci) and os.path.exists(release)):
        return 0
    with open(release, encoding="utf-8") as f:
        text = f.read()
    falsch = text.replace("sollwerte (Pruefsummen)'", "vergleichswerte (Python 3.12)'")
    if falsch == text:
        print("FEHLER: Selbsttest feste Jobs: Gegenprobe ohne Job sollwerte in " + release)
        return 1
    with tempfile.TemporaryDirectory() as ordner:
        pfad = os.path.join(ordner, "release.yml")
        with open(pfad, "w", encoding="utf-8") as f:
            f.write(falsch)
        import contextlib
        import io
        with contextlib.redirect_stdout(io.StringIO()):
            rc = feste_jobs_gleich_release(ci, pfad)
    if rc != 1:
        print("FEHLER: Selbsttest feste Jobs: Gegenprobe mit altem Job nicht rot")
        return 1
    print("Selbsttest feste Jobs: Gegenprobe mit altem Job rot")
    return 0


def job_bloecke(text):
    """(Name, Text) je Job in ci.yml (Name aus "    name:", sonst die Kennung)."""
    rumpf = text.split("\njobs:\n", 1)[1]
    teile = re.split(r"^  ([a-z][a-z0-9_-]*):\n", rumpf, flags=re.M)[1:]
    bloecke = []
    # Weisung P12-369: ein Job mit "steps: *test_schritte" hat die Schritte des Jobs mit dem Anker (YAML-Alias)
    anker = dict((m.group(1), b) for b in teile[1::2] for m in re.finditer(r"^    steps: &([a-z_]+)\n", b, re.M))
    for kennung, block in zip(teile[0::2], teile[1::2]):
        alias = re.search(r"^    steps: \*([a-z_]+)\n", block, re.M)
        if alias and alias.group(1) in anker:
            block = block + anker[alias.group(1)]
        name = re.search(r"^    name: (.+)$", block, re.M)
        bloecke.append((name.group(1).strip() if name else kennung, block))
    return bloecke


def paket_liste(text, kennung):
    """Weisung P12-490: Eintraege der festen Matrix des Jobs pakete bzw. pakete-mac ([] ohne den Job)."""
    import json
    zeile = re.search(r"include: \$\{\{ fromJSON\('(\[\{.*?\}\])'\) \}\}", job_block(text, kennung) or "")
    return json.loads(zeile.group(1)) if zeile else []


def pakete_listen(text):
    """Welle CI schneller 2: Listen der Paket-Jobs (voll, ohne-mac) als Jobnamen; seit Weisung P12-490 voll = Job pakete
    (win-x64, linux-x64) plus Job pakete-mac (nur Stufe voll), ohne-mac = Job pakete."""
    win_linux = [e["rid"] for e in paket_liste(text, "pakete")]
    mac = [e["rid"] for e in paket_liste(text, PAKETE_MAC)]
    if not win_linux:
        return []
    return [sorted("pakete (%s)" % r for r in win_linux + mac), sorted("pakete (%s)" % r for r in win_linux)]


def ohne_mac_stufe(ci=".github/workflows/ci.yml", release=".github/workflows/release.yml", text=None, still=False):
    """Welle CI schneller 2 (Weisung P12-131, Nico 2a): die Stufe ohne-mac ist genau der volle Lauf ohne die Mac-Jobs
    (tests-Matrix ohne macos, pakete ohne osx, seit Weisung P12-835 A auch ohne werkzeug-mac), also 16 Jobs (seit A 0.70.0
    mit dem Job release-entwurf, Sammelliste 323; seit P12-835 A mit den 5 Werkzeug-Jobs ohne Mac); jeder Job ausser dem
    Hinweis-Job hat den Waechter ohne_mac.py. text = ci.yml als Text (nur fuer Gegenproben)."""
    if text is None:
        if not (os.path.exists(ci) and os.path.exists(release)):
            return 0
        with open(ci, encoding="utf-8") as f:
            text = f.read()
    funde = []
    # Sammelliste 323: die tests-Matrix (Eintraege mit "teil"); seit A 0.70.0 steht die pakete-Matrix davor
    zeile = re.search(r"include: \$\{\{ fromJSON\((.*\"teil\".*)\) \}\}", text)
    import json
    listen = re.findall(r"'(\[\{.*?\}\])'", zeile.group(1)) if zeile else []
    if len(listen) != 3:
        funde.append("tests-Matrix ohne drei Listen (voll, ohne-mac, schnell)")
    else:
        voll, ohne = json.loads(listen[0]), json.loads(listen[1])
        if ohne != [e for e in voll if not e["os"].startswith("macos")]:
            funde.append("tests-Matrix ohne-mac ist nicht die volle Liste ohne macos: %s" % [e["os"] + " " + e["teil"] for e in ohne])
    pak = pakete_listen(text)
    if len(pak) != 2 or pak[1] != [n for n in pak[0] if "osx" not in n] or len(pak[0]) != 4:
        funde.append("pakete-Matrix voll/ohne-mac falsch: %s" % pak)
    # Weisung P12-835 A: die Stufe ohne-mac hat auch die Werkzeug-Jobs ohne Mac (Matrix werkzeug, pakete, android, release)
    m = werkzeug_matrix(text)
    if m is None or any(e["os"].startswith("macos") for e in m[0]):
        funde.append("Matrix werkzeug fehlt oder hat in voll/ohne-mac/werkzeug einen Mac-Eintrag")
    erwartet = urteil_github.erwartete_jobs("ohne-mac", soll_liste, release)
    # Weisung P12-369 (Nico 1a): ubuntu in zwei Jobs, darum 12 (vorher 11); Weisung P12-835 A: 11 Lernplattform + 5 Werkzeug
    # Weisung L-63 (M5): Windows Lernteil | Spiel als zwei Jobs, darum 12 + 5 = 17
    # Weisung GU-45g: Job tests (windows-latest, Spiel) gestrichen, 11 + 5 = 16
    if len(erwartet) != 16:
        funde.append("Stufe ohne-mac hat %d statt 16 Jobs: %s" % (len(erwartet), erwartet))
    for name, block in job_bloecke(text):
        # Weisung GU-04: der Aufruf von godot_spiel.yml hat keine eigenen Schritte und laeuft nur in voll (prueft godot_im_tor)
        if name not in (urteil_github.HILFSJOB, GODOT_AUFRUF) and "ohne_mac.py pruefen" not in block:
            funde.append("Job %s ohne Waechter ohne_mac.py" % name)
    if not still:
        for z in funde:
            print("FEHLER: Selbsttest Stufe ohne-mac: " + z)
        if not funde:
            print("Selbsttest Stufe ohne-mac: %d Jobs (voller Lauf ohne die 9 Mac-Jobs), jeder Job mit Waechter" % len(erwartet))
    return 1 if funde else 0


def ohne_mac_gegenprobe(ci=".github/workflows/ci.yml"):
    """Gegenproben: ohne-mac-Liste mit einem Mac-Job, pakete ohne-mac mit osx-arm64, ein Job ohne Waechter = rot."""
    if not os.path.exists(ci):
        return 0
    with open(ci, encoding="utf-8") as f:
        text = f.read()
    rot = 0
    gegen = [
        ("Mac-Job in ohne-mac", text.replace("&& '[{\"os\":\"ubuntu-latest\",\"teil\":\"Einzeltests\",",
                                              "&& '[{\"os\":\"macos-15\",\"teil\":\"X\",\"kurz\":\"x\"},{\"os\":\"ubuntu-latest\",\"teil\":\"Einzeltests\",", 2)),
        ("osx in pakete ohne-mac", text.replace("fromJSON('[{\"os\":\"windows-latest\",\"rid\":\"win-x64\"}", "fromJSON('[{\"os\":\"macos-15\",\"rid\":\"osx-arm64\"},{\"os\":\"windows-latest\",\"rid\":\"win-x64\"}", 1)),
        ("Job ohne Waechter", text.replace("python -I werkzeuge/ci/ohne_mac.py pruefen", "true", 1)),
    ]
    for name, geaendert in gegen:
        if geaendert == text or ohne_mac_stufe(text=geaendert, still=True) != 1:
            print("FEHLER: Selbsttest Stufe ohne-mac: Gegenprobe '%s' nicht rot" % name)
            rot = 1
    if not rot:
        print("Selbsttest Stufe ohne-mac: %d Gegenproben rot" % len(gegen))
    return rot


FILTER_HILFSJOB = 'and .name != "%s")' % urteil_github.HILFSJOB


def hilfsjob_zaehlt_nicht(release, text=None):
    """Welle CI schneller 2: release.yml und stadtbau_release.yml zaehlen den Hinweis-Job nicht (sonst faende kein Lauf
    mehr seine Liste)."""
    if text is None:
        if not os.path.exists(release):
            return 0
        with open(release, encoding="utf-8") as f:
            text = f.read()
    if FILTER_HILFSJOB not in text:
        print("FEHLER: Selbsttest Hinweis-Job: %s zaehlt \"%s\" mit" % (os.path.basename(release), urteil_github.HILFSJOB))
        return 1
    return 0


def hilfsjob_gegenprobe(release=".github/workflows/release.yml"):
    if not os.path.exists(release):
        return 0
    with open(release, encoding="utf-8") as f:
        text = f.read()
    with contextlib.redirect_stdout(io.StringIO()):
        rc = hilfsjob_zaehlt_nicht(release, text.replace(FILTER_HILFSJOB, ")"))
    if rc != 1:
        print("FEHLER: Selbsttest Hinweis-Job: Gegenprobe ohne Filter nicht rot")
        return 1
    print("Selbsttest Hinweis-Job: release.yml und stadtbau_release.yml ohne Hinweis-Job, Gegenprobe rot")
    return 0


def lauf_waehlen(releases=(".github/workflows/release.yml", ".github/workflows/stadtbau_release.yml", ".github/workflows/paket_release.yml"), texte=None):
    """Sammelliste 365 (Weisung P12-289): beide Release-Workflows waehlen den Lauf nur ueber lauf_waehlen.py (gruener
    Lauf auf main oder gleicher Tree) und schreiben ihn in den Release-Text; dazu dessen Selbsttest mit Gegenproben."""
    rot = 0
    for pfad in releases:
        if texte is not None:
            text = texte[pfad]
        elif not os.path.exists(pfad):
            continue
        else:
            with open(pfad, encoding="utf-8") as f:
                text = f.read()
        for noetig in ("lauf_waehlen.py selbsttest", "lauf_waehlen.py waehlen", "lauf_waehlen.py text", "id: lauf"):
            if noetig not in text:
                print("FEHLER: Selbsttest Lauf waehlen: %s ohne \"%s\"" % (os.path.basename(pfad), noetig))
                rot = 1
    if texte is None:
        spec = importlib.util.spec_from_file_location("lauf_waehlen", os.path.join("werkzeuge", "release", "lauf_waehlen.py"))
        modul = importlib.util.module_from_spec(spec)
        spec.loader.exec_module(modul)
        rot |= modul.selbsttest()
        # Gegenprobe: ein Workflow mit der alten Schleife (nur derselbe Commit) ist rot
        with open(releases[0], encoding="utf-8") as f:
            alt = f.read().replace("lauf_waehlen.py waehlen", "for id in $(gh api ...)")
        with contextlib.redirect_stdout(io.StringIO()):
            if lauf_waehlen(releases[:1], {releases[0]: alt}) != 1:
                print("FEHLER: Selbsttest Lauf waehlen: Gegenprobe ohne lauf_waehlen.py nicht rot")
                rot = 1
    return rot


PAKET_RELEASE = ".github/workflows/paket_release.yml"
# Welle A 0.89.0 (Weisung P12-297 W3-3): Regeln von paket_release.yml, je (Text, Grund); jeder Text muss vorkommen
PAKET_REGELN = [
    ("on:\n  workflow_dispatch:\n", "startet nur von Hand (workflow_dispatch)"),
    ("permissions: {}", "ohne Rechte ausser in den Jobs"),
    ('if [ "$GITHUB_REF" != "refs/heads/main" ]', "nur von main"),
    ("KENNUNG: ${{ inputs.kennung }}", "Kennung nur als Umgebung"),
    (SCHALTER_OHNE_WERKZEUG, "Werkzeug-Jobs zaehlen nicht (Weisung P12-835 A, wie release.yml)"),
    ("re.fullmatch(r'[a-z][a-z0-9_]{1,31}'", "Kennung nach dem Muster der App"),
    ("paket_bauen.py selbsttest pakete", "Selbsttest des Paketbaus"),
    ("paket_release.py selbsttest pakete", "Selbsttest der Release-Hilfen"),
    ("paket_bauen.py ordner", "Bau nur mit paket_bauen.py"),
    ("paket_release.py lernen-bauen", "Fachrichtungs-Pakete nur geschnitten und gleich der echten Testdatei (A 1.5.0)"),
    ('case "$tag" in "vP$KENNUNG".*)', "Tag vP<kennung>.<stand>"),
    ("pruefe_tag.sh fehlt", "Tag gibt es noch nicht"),
    ("gh release create \"$TAG\" paket/entwurf/* --draft --latest=false", "Entwurf, nie latest"),
    ("pruefe_entwuerfe.sh entwurf", "hoechstens ein Paket-Entwurf"),
    ("pruefe_entwuerfe.sh nach-hochladen", "nach dem Hochladen auf den Entwurf in der Liste warten (Sammelliste 483)"),
    ('-f tag_name="$TAG" -f target_commitish', "Ersetzen behaelt den Tag, nie untagged (Sammelliste 483)"),
    ("release.py digest paket/entwurf assets.json", "Pruefsummen gegen den digest von GitHub"),
    ("release.py digest-text assets.json release.md", "vor dem Veroeffentlichen Pruefsummen-Tabelle"),
    ("-F draft=false -F prerelease=false -f make_latest=false", "veroeffentlicht nie als latest oder Vorab"),
    ('case "$latest_nachher" in vP*)', "latest danach kein Paket"),
    ("pruefe_tag.sh zeigt-auf", "Tag zeigt auf den Commit"),
]


# nur die Werkzeug-Linie S: die Artefakte der Lernplattform tragen ihre Version mit Absicht (Versionssprung zieht ci.yml mit)
ARTEFAKT_MIT_VERSION = re.compile(r"^\s*name:\s*\S*-S-\d+\.\d+\.\d+\s*$", re.M)


def artefaktnamen_ohne_version(text=None, pfad=".github/workflows/ci.yml"):
    """Sammelliste 224 (Weisung B-02): kein Werkzeug-Artefaktname mit fester Version in ci.yml (vorher stadtbau-android-S-0.4.0, jede
    Werkzeug-Version haette sonst ci.yml und einen vollen Lauf gebraucht). Gegenprobe: der alte Name faellt durch."""
    if text is None:
        with open(pfad, encoding="utf-8") as f:
            text = f.read()
    rot = 0
    for treffer in ARTEFAKT_MIT_VERSION.findall(text):
        print("FEHLER: Selbsttest Artefaktnamen (224): feste Version im Namen: " + treffer.strip())
        rot = 1
    if not ARTEFAKT_MIT_VERSION.search("      - uses: actions/upload-artifact@v7\n        with:\n          name: stadtbau-android-S-0.4.0\n"):
        print("FEHLER: Selbsttest Artefaktnamen (224): Gegenprobe alter Name nicht erkannt")
        rot = 1
    if not rot:
        print("Selbsttest Artefaktnamen (224): ohne feste Version in %s, Gegenprobe rot" % os.path.basename(pfad))
    return rot


def entwurf_liste_selbsttest():
    """Sammelliste 483 (Weisung B-02): pruefe_entwuerfe.sh nach-hochladen wartet, bis der frische Entwurf in der Liste
    steht, und schreibt seine id. Echtes Skript mit einem nachgestellten gh (Liste erst ab der 3. Abfrage). Gegenproben:
    "entwurf" (ein Blick, wie bis A 1.52.0) liefert dort eine leere id; steht der Entwurf nie in der Liste, ist es rot.
    Dazu: release.yml und stadtbau_release.yml nutzen dieselben zwei Regeln wie paket_release.yml."""
    import shutil
    import subprocess
    import tempfile
    bash = shutil.which("bash")
    if not bash:
        print("FEHLER: Selbsttest Entwurf-Liste (483): bash fehlt")
        return 1
    skript = os.path.abspath(os.path.join("werkzeuge", "release", "pruefe_entwuerfe.sh"))
    rot = 0
    entwurf = '[[{"id": 77, "tag_name": "vPlernen_ae.7", "draft": true, "target_commitish": "abc"}]]'
    for name, art, ab, soll_rc, soll_id in [("spaet in der Liste", "nach-hochladen", 3, 0, "77"),
                                            ("Gegenprobe ein Blick (alt)", "entwurf", 3, 0, ""),
                                            ("Gegenprobe nie in der Liste", "nach-hochladen", 99, 1, None)]:
        with tempfile.TemporaryDirectory() as ordner:
            with open(os.path.join(ordner, "gh"), "w", encoding="utf-8", newline="\n") as f:
                f.write('#!/usr/bin/env bash\nn=$(cat "%s/n" 2>/dev/null || echo 0); n=$((n+1)); echo $n > "%s/n"\n'
                        'if [ "$n" -ge %d ]; then echo \'%s\'; else echo \'[[]]\'; fi\n'
                        % (ordner.replace("\\", "/"), ordner.replace("\\", "/"), ab, entwurf))
            os.chmod(os.path.join(ordner, "gh"), 0o755)
            umgebung = dict(os.environ, PATH=ordner + os.pathsep + os.environ.get("PATH", ""), GITHUB_REPOSITORY="o/r",
                            PRUEFE_ENTWUERFE_WARTEN="0", PRUEFE_ENTWUERFE_VERSUCHE="4")
            erg = subprocess.run([bash, skript, art, "vPlernen_ae.7", "abc"], cwd=ordner, env=umgebung,
                                 capture_output=True, text=True)
            pfad = os.path.join(ordner, "entwurf_id.txt")
            ist_id = open(pfad, encoding="utf-8").read() if os.path.exists(pfad) else None
            if erg.returncode != soll_rc or (soll_id is not None and ist_id != soll_id):
                print(erg.stdout + erg.stderr)
                print("FEHLER: Selbsttest Entwurf-Liste (483) Fall '%s': Rueckgabe %d, id %r (soll %d, %r)"
                      % (name, erg.returncode, ist_id, soll_rc, soll_id))
                rot = 1
    for pfad in (".github/workflows/release.yml", ".github/workflows/stadtbau_release.yml", PAKET_RELEASE):
        with open(pfad, encoding="utf-8") as f:
            text = f.read()
        for noetig in ("pruefe_entwuerfe.sh nach-hochladen", '-f tag_name="$TAG" -f target_commitish'):
            if noetig not in text:
                print("FEHLER: Selbsttest Entwurf-Liste (483): %s fehlt in %s" % (noetig, pfad))
                rot = 1
    if not rot:
        print("Selbsttest Entwurf-Liste (483): 3 Faelle (2 Gegenproben), drei Release-Workflows, gruen")
    return rot


def paket_release_regeln(text=None, pfad=PAKET_RELEASE):
    """Welle A 0.89.0 (Weisung P12-297 W3-3): paket_release.yml haelt die Regeln (nur Dispatch, nur main, Tag vP, nie
    latest, nie Vorab, Pruefsummen, Lauf 18/18 wie release.yml); dazu dieselbe Jobliste und derselbe Filter."""
    if text is None:
        if not os.path.exists(pfad):
            print("FEHLER: Selbsttest Paket-Release: " + pfad + " fehlt")
            return 1
        with open(pfad, encoding="utf-8") as f:
            text = f.read()
    rot = 0
    for noetig, grund in PAKET_REGELN:
        if noetig not in text:
            print("FEHLER: Selbsttest Paket-Release: %s (fehlt: %s)" % (grund, noetig))
            rot = 1
    for verboten in ("make_latest=true", "--latest=true", "--prerelease", "pull_request", "push:", "schedule:", "secrets."):
        if verboten in text:
            print("FEHLER: Selbsttest Paket-Release: verboten: " + verboten)
            rot = 1
    if "soll_werkzeug=" in text:
        print("FEHLER: Selbsttest Paket-Release: nur der volle Lauf 18/18 zaehlt, kein Lauf werkzeug")
        rot = 1
    if not rot:
        print("Selbsttest Paket-Release: %d Regeln in %s" % (len(PAKET_REGELN), os.path.basename(pfad)))
    return rot


def paket_release_gegenprobe(pfad=PAKET_RELEASE):
    """Gegenproben: paket_release.yml mit latest, ohne Entwurf, mit Lauf werkzeug, mit fremdem Tag ist rot."""
    if not os.path.exists(pfad):
        return 0
    with open(pfad, encoding="utf-8") as f:
        text = f.read()
    faelle = [("latest", text.replace("make_latest=false", "make_latest=true")),
              ("ohne Entwurf", text.replace(" --draft --latest=false", " --latest=false")),
              ("Lauf werkzeug", text.replace("          export SOLL=", "          soll_werkzeug='tests (ubuntu-latest)'\n          export SOLL=")),
              ("Tag vS", text.replace('"vP$KENNUNG".*)', '"vS$KENNUNG".*)')),
              ("Vorab", text.replace("-F prerelease=false", "-F prerelease=true")),
              ("Push", text.replace("on:\n  workflow_dispatch:\n", "on:\n  push:\n  workflow_dispatch:\n")),
              ("Fachrichtungs-Paket ohne Vergleich", text.replace("paket_release.py lernen-bauen", "paket_bauen.py lernen"))]
    rot = 0
    for name, falsch in faelle:
        if falsch == text:
            print("FEHLER: Selbsttest Paket-Release: Gegenprobe %s aendert nichts" % name)
            rot = 1
            continue
        with contextlib.redirect_stdout(io.StringIO()):
            if paket_release_regeln(falsch) != 1:
                print("FEHLER: Selbsttest Paket-Release: Gegenprobe %s nicht rot" % name)
                rot = 1
    if not rot:
        print("Selbsttest Paket-Release: %d Gegenproben rot" % len(faelle))
    return rot


def selbsttest():
    """Feste Faelle (Weisung P11-19): Intel-Mac Messzeit-Rot = gruen mit INFO, Layout-Rot = rot; dasselbe
    ohne Ausnahme (macos-15 und alle anderen) bleibt rot."""
    zeit = "  FEHLER: Inhalte laden (kalt, einmalig): 1073 ms ueber Grenze 400 ms; Einzelmessungen 1073 ms (einmaliger Messpunkt, nicht wiederholt)"
    hoechst = "  FEHLER: Seitenwechsel (gebaute Seite) (Hoechstwert): 1341 ms ueber Grenze 1000 ms; Einzelmessungen 1341 ms (einmaliger Messpunkt, nicht wiederholt)"
    farbe = "  FEHLER: Farbregler Schritt 7: 120.5 ms ueber 100 ms; Einzelmessungen 120.5, 118.0, 130.2 ms"
    bild = "  FEHLER: Spiel Zeit je Bild: Median 61 ms, 95 % 90 ms (Grenze Median 50 ms, 95 % 80 ms; Einzelmessungen 61/90)"
    layout = ["Layoutpruefung (Woerter, Knoepfe, Rand), 5 Schriftstufen x 25 Seiten x 3 Groessen: 1 Funde",
              '  pc 1360x880 gross dashboard: Wort getrennt: "Netzwerkdesig|n" in "Netzwerkdesign"']
    andere = "  FEHLER: Spiel Gesamtansicht: 45 Zeichenaufrufe, 170000 Dreiecke (Grenzen 40, 160000)"
    faelle = [  # (Ausnahme, Zeilen beider Laeufe, erwartete Rueckgabe von lauf2)
        ("macos-15-intel", [zeit, hoechst, farbe, bild], 0),
        ("macos-15-intel", [zeit] + layout, 3),
        ("macos-15-intel", [andere], 3),
        ("", [zeit, hoechst, farbe, bild], 3),
        ("macos-15", [zeit], 3),
        ("MACOS-15-INTEL", [zeit], 3),
        ("", layout, 3),
    ]
    rot = 0
    alt = os.environ.get("LERNPLATTFORM_ZEITEN_NUR_INFO")
    with tempfile.TemporaryDirectory() as ordner:
        for nr, (wert, zeilen, soll) in enumerate(faelle, 1):
            os.environ["LERNPLATTFORM_ZEITEN_NUR_INFO"] = wert
            dateien = []
            for lauf in (1, 2):
                pfad = os.path.join(ordner, "fall%d_lauf%d.txt" % (nr, lauf))
                with open(pfad, "w", encoding="utf-8") as d:
                    d.write("\n".join(zeilen + ["URTEIL: rot (%d Funde)" % len(zeilen)]) + "\n")
                dateien.append(pfad)
            ist, text = still(lauf2, 3, dateien[0], dateien[1])
            if ist != soll:
                print(text, end="")
                print("FEHLER: Selbsttest Fall %d (Ausnahme '%s'): Rueckgabe %d statt %d" % (nr, wert, ist, soll))
                rot = 1
            else:
                print("Selbsttest Fall %d (Ausnahme '%s', feste Zeilen, kein Programmfund): Rueckgabe %d wie erwartet" % (nr, wert, ist))
        # Weisung P11-38: 2. Lauf nach Rueckgabe 3; nur am Intel-Mac bei nur Messzeiten keiner (Gegenprobe ohne Ausnahme)
        neustart = [  # (Ausnahme, Zeilen des 1. Laufs, 2. Lauf erwartet)
            ("macos-15-intel", [zeit, hoechst, farbe, bild], False),
            ("macos-15-intel", [zeit] + layout, True),
            ("macos-15-intel", [zeit, andere], True),
            ("macos-15-intel", ["  Kontrast Text auf Karte: 3.9 UNTER 4.5"], True),
            ("macos-15-intel", [], True),
            ("", [zeit, hoechst, farbe, bild], True),
            ("macos-15", [zeit], True),
            ("MACOS-15-INTEL", [zeit], True),
        ]
        for nr, (wert, zeilen, soll) in enumerate(neustart, 1):
            os.environ["LERNPLATTFORM_ZEITEN_NUR_INFO"] = wert
            pfad = os.path.join(ordner, "neustart%d.txt" % nr)
            with open(pfad, "w", encoding="utf-8") as d:
                d.write("\n".join(zeilen + ["URTEIL: rot (%d Funde)" % len(zeilen)]) + "\n")
            ausgabe = os.path.join(ordner, "ausgabe%d.txt" % nr)
            ist, text = still(lauf1, 3, pfad, ausgabe=ausgabe)
            with open(ausgabe, encoding="utf-8") as f:
                gesetzt = f.read()
            erwartet = "zweiter_lauf=%s\n" % ("ja" if soll else "nein")
            if ist != 0 or gesetzt != erwartet:
                print(text, end="")
                print("FEHLER: Selbsttest Neustart Fall %d (Ausnahme '%s'): Rueckgabe %d, Ausgabe %r statt %r" % (nr, wert, ist, gesetzt, erwartet))
                rot = 1
            else:
                print("Selbsttest Neustart Fall %d (Ausnahme '%s'): %s" % (nr, wert, "2. Lauf" if soll else "kein 2. Lauf"))
        # Sammelliste 401 (Weisung P12-324 T5): verschiedene Spiel-Messpunkte sind verschiedene Punkte (gruen), derselbe
        # Spiel-Messpunkt in beiden Laeufen bleibt rot (Gegenprobe); Zeilen wie in Lauf 1124
        kaufhaus = "  FEHLER: Spiel: Kaufhaus Sortiment (erstes Oeffnen): 860 ms ueber Grenze 400 ms; Einzelmessungen 860 ms (einmaliger Messpunkt, nicht wiederholt)"
        huegel = "  FEHLER: Spiel: Figur auf Huegel (erstes Bild): 450 ms ueber Grenze 400 ms; Einzelmessungen 450 ms (einmaliger Messpunkt, nicht wiederholt)"
        info = "  INFO main: Spiel: Kaufhaus Sortiment (erstes Oeffnen) 860 ms, main 395 ms"
        spiel_faelle = [  # (Zeilen 1. Lauf, Zeilen 2. Lauf, erwartet)
            ([kaufhaus], [huegel], 0),
            ([kaufhaus], [kaufhaus], 3),
            ([huegel], [huegel], 3),
            # Weisung P12-324 T4c: eine Info-Zeile main aendert das Urteil nie (gleicher Fall mit und ohne)
            ([kaufhaus, info], [kaufhaus, info], 3),
            ([kaufhaus, info], [huegel], 0),
        ]
        for nr, (eins, zwei, soll) in enumerate(spiel_faelle, 1):
            os.environ["LERNPLATTFORM_ZEITEN_NUR_INFO"] = ""
            dateien = []
            for lauf, zeilen in ((1, eins), (2, zwei)):
                pfad = os.path.join(ordner, "spiel%d_lauf%d.txt" % (nr, lauf))
                with open(pfad, "w", encoding="utf-8") as d:
                    d.write("\n".join(zeilen + ["URTEIL: rot (1 Funde)"]) + "\n")
                dateien.append(pfad)
            ist, text = still(lauf2, 3, dateien[0], dateien[1])
            if ist != soll:
                print(text, end="")
                print("FEHLER: Selbsttest Spiel-Messpunkt Fall %d (Sammelliste 401): Rueckgabe %d statt %d" % (nr, ist, soll))
                rot = 1
            else:
                print("Selbsttest Spiel-Messpunkt Fall %d (Sammelliste 401/T4c): Rueckgabe %d wie erwartet" % (nr, ist))
        # Weisung P12-657: Windows ohne Grafikkarte (Zeilen wie Lauf 1449), mit Gegenproben
        renderer = "Werkzeug 3D-Renderer: ANGLE (Microsoft, Microsoft Basic Render Driver (0x0000008C) Direct3D11 vs_5_0 ps_5_0), ohne Grafikkarte ja"
        mit_karte = "Werkzeug 3D-Renderer: ANGLE (NVIDIA, NVIDIA GeForce RTX 3060 Direct3D11 vs_5_0 ps_5_0), ohne Grafikkarte nein"
        oeffnen = "  FEHLER: 3D-Ansicht oeffnen (bis zum Bild): 573 ms ueber Grenze 400 ms; Einzelmessungen 573 ms (einmaliger Messpunkt, nicht wiederholt)"
        entwurf = "  FEHLER: Gebaeude entwerfen oeffnen: 753 ms ueber Grenze 400 ms; Einzelmessungen 753 ms (einmaliger Messpunkt, nicht wiederholt)"
        innen = "  FEHLER: Innenraum 3D oeffnen (bis zum Bild): 762 ms ueber Grenze 400 ms; Einzelmessungen 762 ms (einmaliger Messpunkt, nicht wiederholt)"
        zu_lang = "  FEHLER: 3D-Ansicht oeffnen (bis zum Bild): 1001 ms ueber Grenze 400 ms; Einzelmessungen 1001 ms (einmaliger Messpunkt, nicht wiederholt)"
        anderer = "  FEHLER: Projekt anlegen (Elektromarkt): 765 ms ueber Grenze 400 ms; Einzelmessungen 765 ms (einmaliger Messpunkt, nicht wiederholt)"
        grafik_faelle = [  # (RUNNER_OS, Zeilen beider Laeufe, erwartet)
            ("Windows", [renderer, oeffnen], 0),
            # Sammelliste 512: Gebaeude entwerfen und Innenraum 3D laden die Programme und sind wieder streng
            ("Windows", [renderer, oeffnen, entwurf, innen], 3),
            ("Windows", [renderer, entwurf], 3),
            ("Windows", [renderer, innen], 3),
            ("Windows", [oeffnen, entwurf, innen], 3),
            ("Windows", [mit_karte, oeffnen], 3),
            ("Windows", [renderer, anderer], 3),
            ("Windows", [renderer, zu_lang], 3),
            ("Windows", [renderer, oeffnen] + layout, 3),
            ("Linux", [renderer, oeffnen], 3),
            ("", [renderer, oeffnen], 3),
        ]
        runner_alt = os.environ.get("RUNNER_OS")
        os.environ["LERNPLATTFORM_ZEITEN_NUR_INFO"] = ""
        for nr, (runner, zeilen, soll) in enumerate(grafik_faelle, 1):
            os.environ["RUNNER_OS"] = runner
            dateien = []
            for lauf in (1, 2):
                pfad = os.path.join(ordner, "grafik%d_lauf%d.txt" % (nr, lauf))
                with open(pfad, "w", encoding="utf-8") as d:
                    d.write("\n".join(zeilen + ["URTEIL: rot (%d Funde)" % len(zeilen)]) + "\n")
                dateien.append(pfad)
            ist, text = still(lauf2, 3, dateien[0], dateien[1])
            if ist != soll:
                print(text, end="")
                print("FEHLER: Selbsttest Windows ohne Grafikkarte Fall %d (RUNNER_OS '%s'): Rueckgabe %d statt %d" % (nr, runner, ist, soll))
                rot = 1
            else:
                print("Selbsttest Windows ohne Grafikkarte Fall %d (RUNNER_OS '%s', P12-657): Rueckgabe %d wie erwartet" % (nr, runner, ist))
        if runner_alt is None:
            os.environ.pop("RUNNER_OS", None)
        else:
            os.environ["RUNNER_OS"] = runner_alt
        # Sammelliste 199: Rueckgabe 4 (Wachhund) ist in beiden Laeufen sofort rot, auch mit gueltiger Messdatei
        pfad = os.path.join(ordner, "haenger.txt")
        with open(pfad, "w", encoding="utf-8") as d:
            d.write("URTEIL: gruen\n")
        if still(lauf1, HAENGER, pfad)[0] != 1 or still(lauf2, HAENGER, pfad, pfad)[0] != 1:
            print("FEHLER: Selbsttest Wachhund: Rueckgabe 4 nicht rot")
            rot = 1
    rot |= wachhund_unter_zeitlimit()
    rot |= tests_jobs_gleich_release()
    rot |= feste_jobs_gleich_release()
    # Phase 13 Welle 2 (Weisung P12-17): der Werkzeug-Release verlangt denselben vollen Lauf (seit A 0.70.0 18/18)
    rot |= tests_jobs_gleich_release(release=".github/workflows/stadtbau_release.yml")
    rot |= feste_jobs_gleich_release(release=".github/workflows/stadtbau_release.yml")
    rot |= selbsttest_feste_jobs_gegenprobe()
    # Weisung P12-20: Stufe werkzeug, Liste soll_werkzeug in stadtbau_release.yml gleich den Jobs der Stufe, mit Gegenprobe
    rot |= werkzeug_jobs_gleich_release()
    rot |= selbsttest_werkzeug_gegenprobe()
    # Weisung P12-835 A: Werkzeug-Jobs zaehlen nicht fuer die Lernplattform, voll fuer den Werkzeug-Release (mit Gegenproben)
    rot |= werkzeug_listen_getrennt()
    rot |= werkzeug_listen_gegenprobe()
    rot |= godot_im_tor()
    rot |= godot_im_tor_gegenprobe()
    # Welle CI schneller 2 (Weisung P12-131): Stufe ohne-mac, Hinweis-Job urteil, Urteil GitHub oder echt (je mit Gegenproben)
    rot |= ohne_mac_stufe()
    rot |= ohne_mac_gegenprobe()
    # Weisung P12-369 (Nico 2a): Mac-Ordnung (tests-mac-kurz, pakete wartet, Werkzeug-Tests im kuerzeren Job)
    rot |= mac_ordnung()
    rot |= mac_ordnung_gegenprobe()
    rot |= nur_vor_release()  # Weisung L-64
    rot |= nur_vor_release_gegenprobe()
    rot |= hilfsjob_zaehlt_nicht(".github/workflows/release.yml")
    rot |= hilfsjob_zaehlt_nicht(".github/workflows/stadtbau_release.yml")
    rot |= hilfsjob_gegenprobe()
    rot |= urteil_github.selbsttest()
    rot |= entwurf_liste_selbsttest()  # Sammelliste 483 (Weisung B-02)
    rot |= artefaktnamen_ohne_version()  # Sammelliste 224 (Weisung B-02)
    # Weisung P12-574: Mac-Job ohne Rechner nach 11 Minuten abbrechen (Warte-Befehl von CC, werkzeuge/ci/mac_wartezeit.py)
    sys.path.insert(0, os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "ci"))
    import mac_wartezeit  # noqa: E402
    rot |= mac_wartezeit.selbsttest()
    # Weisung P12-324 (Nico 1a 2a 3a 4c): Zeitlimits aus werkzeuge/ci/zeitlimits.json gleich ci.yml, Vorschlagsregel und
    # Reserve-Tabelle (je mit Gegenproben); beide aendern kein Urteil
    # Welle „Ablauf stabil“ C (P12-338/P12-340): tor_gleich.py beweist vor dem Merge „ein Lauf reicht“ (Baum gleich, 18/18)
    # Weisung P12-369 (Nico 5a): Testdauer-Waechter (langsamste Tests, lokale Regel) mit Gegenproben
    for name in ("zeitlimits", "reserve", "tor_gleich", "testdauer"):
        spec = importlib.util.spec_from_file_location(name, os.path.join("werkzeuge", "ci", name + ".py"))
        modul = importlib.util.module_from_spec(spec)
        spec.loader.exec_module(modul)
        rot |= modul.selbsttest()
    # Sammelliste 365 (Weisung P12-289): Release nimmt einen gruenen Lauf auf main oder mit gleichem Tree
    rot |= lauf_waehlen()
    # Welle A 0.89.0 (Weisung P12-297 W3-3): Paket-Release mit derselben Jobliste 18/18, Hinweis-Filter und eigenen Regeln
    rot |= tests_jobs_gleich_release(release=PAKET_RELEASE)
    rot |= feste_jobs_gleich_release(release=PAKET_RELEASE)
    rot |= hilfsjob_zaehlt_nicht(PAKET_RELEASE)
    rot |= paket_release_regeln()
    rot |= paket_release_gegenprobe()
    if alt is None:
        os.environ.pop("LERNPLATTFORM_ZEITEN_NUR_INFO", None)
    else:
        os.environ["LERNPLATTFORM_ZEITEN_NUR_INFO"] = alt
    print("Selbsttest Urteil: %d Faelle, %d Neustart-Faelle, %s" % (len(faelle), len(neustart), "rot" if rot else "gruen"))
    return rot


def main():
    # Windows: Ausgabe ohne \r (Weisung P4-14 b)
    sys.stdout.reconfigure(newline="\n")
    if len(sys.argv) == 4 and sys.argv[1] == "lauf1":
        return lauf1(int(sys.argv[2]), sys.argv[3])
    if len(sys.argv) == 2 and sys.argv[1] == "selbsttest":
        return selbsttest()
    if len(sys.argv) == 2 and sys.argv[1] == "github":
        return urteil_github.aus_github(soll_liste)
    if len(sys.argv) == 3 and sys.argv[1] == "github" and sys.argv[2] == "godot":
        return urteil_github.aus_github(soll_liste, "godot")
    if len(sys.argv) == 5 and sys.argv[1] == "lauf2":
        return lauf2(int(sys.argv[2]), sys.argv[3], sys.argv[4])
    print(__doc__)
    return 2


if __name__ == "__main__":
    sys.exit(main())
