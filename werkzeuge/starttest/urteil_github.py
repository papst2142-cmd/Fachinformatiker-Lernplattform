#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""Urteil "GitHub oder echt" fuer einen roten CI-Lauf (Welle CI schneller 2, Meldung P12-84 Punkt 2, Nico Frage 1 = a,
Weisung P12-131). Aufgerufen ueber `urteil.py github` (Job "urteil (GitHub oder echt)" am Ende von ci.yml) und
`urteil.py selbsttest`.

Ein roter Job zaehlt nur dann als GitHub-Ursache, wenn ein fester Beleg im Protokoll seines roten Schritts steht:
  - kein Rechner: kein Schritt ist gelaufen (Job ohne Schritte oder alle Schritte ohne Ergebnis);
  - weniger Jobs als die Liste der Stufe (GitHub hat nicht alle angelegt);
  - Abfragebremse: "rate limit exceeded" / "API rate limit" in einer Fehlerzeile;
  - Serverfehler 5xx von GitHub (500-504 mit "status code", "HTTP", "Gateway", "Service Unavailable" ...) in einer
    Fehlerzeile; WIEDERHOLUNG-Zeilen (Wiederholung, die danach gelang) zaehlen dabei NIE als Beleg;
  - Netzfehler beim Hoch-/Herunterladen (ENOTFOUND, ECONNRESET, ETIMEDOUT, EAI_AGAIN, socket hang up);
  - Rechner verloren ("lost communication with the server", "runner has received a shutdown signal").
  - Maven/Gradle-Abfragebremse (GU-12 Punkt 3, eng): genau "Could not GET 'https://repo.maven.apache.org|repo1.maven.org|
    plugins.gradle.org/...'. Received status code 429 from server: Too Many Requests", ohne anderen Status und ohne anderen
    Gradle-Fehler im Schritt; nur dann zaehlen "FEHLER: Spiel.apk fehlt" und der Abbruch von export.sh android als Folge.
Jeder rote Schritt eines Jobs braucht so einen Beleg. Echt rot bleibt der Job, sobald im roten Schritt
  - eine FEHLER-Zeile ohne Beleg steht, die nicht in der festen Liste der Folgezeilen steht
    (FOLGE: "Feed ... nennt nicht", "... laut GitHub-API", "pakete ... nicht gruen" / "android nicht gruen" = Job, von
    dem der Job release-entwurf abhaengt, seit A 0.70.0; vorher hing android von pakete ab),
  - ein Testfehler ([FAIL], Test Run Failed, error CS/MSB/NU/NETSDK, Unhandled exception, URTEIL: rot, Absturz,
    Wachhund) oder eine ##[error]-Zeile ohne Beleg (ausser "Process completed with exit code n") steht,
  - kein Protokoll lesbar ist oder der Job ohne roten Schritt rot ist (z. B. Zeitgrenze).
Folgefehler "pakete ... nicht gruen" zaehlen nur, wenn jeder rote pakete-Job selbst GitHub ist.
Schriftzeilen des Schritts (zwischen ##[group]Run und ##[endgroup]: Skripttext, Umgebung) zaehlen nicht.

Ergebnis: "nur GitHub" (dann nur die roten Jobs neu starten, gleicher Lauf, gleicher Kopf; fehlen Jobs: ganzer
Neustart, zaehlt nicht als Versuch), "echt rot" (ganzer Neustart nach Regel, hoechstens 3 Versuche) oder "gruen".
Das Merge-Tor bleibt der volle Lauf 18/18 (bis A 0.69.0 17/17) (bzw. die Stufe) auf demselben Kopf. Dieses Urteil aendert kein Ergebnis
eines Jobs; der Job "urteil (GitHub oder echt)" ist immer gruen und nur ein Hinweis.
"""
import datetime
import json
import os
import re
import subprocess

HILFSJOB = "urteil (GitHub oder echt)"
# Weisung L-64 (Nico 16.12.2026 14:15 MEZ, "Nur vor Releases"): diese Jobs laufen nur im vollen Lauf direkt vor einem Release
# (ci.yml Eingabe vor_release, Umgebung CI_VOR_RELEASE=ja); release.yml verlangt sie, das Merge-Tor nicht
NUR_VOR_RELEASE = ["tests (macos-15-intel, Metal)"]
ZEIT = re.compile(r"^\ufeff?(\d{4}-\d\d-\d\dT\d\d:\d\d:\d\d)(?:\.\d+)?Z ?")
FARBE = re.compile(r"\x1b\[[0-9;]*m")
BELEG = re.compile(
    r"rate limit exceeded|API rate limit|"
    r"\b50[0-4]\b.*(status|HTTP|Gateway|Service Unavailable|Internal Server Error)|"
    r"(status code|HTTP)[^0-9]{0,40}\b50[0-4]\b|Bad Gateway|Gateway Time-?out|Service Unavailable|"
    r"ENOTFOUND|ECONNRESET|ETIMEDOUT|EAI_AGAIN|socket hang up|"
    r"lost communication with the server|runner has received a shutdown signal", re.I)
FOLGE = re.compile(r"FEHLER: (Feed \(Kanal [^)]*\) nennt nicht |.*laut GitHub-API)")
# Weisung P12-835 A: Folgefehler auch im Job werkzeug (release, ...) von werkzeug (pakete win-x64) bzw. werkzeug (android, ...)
FOLGE_PAKETE = re.compile(r"FEHLER: (pakete( \(stadtbau win-x64\))?|android|werkzeug \((?:pakete win-x64|android, APK und Update-Probe)\)) nicht gruen")
TESTFEHLER = re.compile(r"\[FAIL\]|Test Run Failed|\berror (CS|MSB|NU|NETSDK)\d+|Unhandled exception|URTEIL: rot|"
                        r"Absturz|Wachhund|failed!", re.I)
FEHLERZEILE = re.compile(r"FEHLER|##\[error\]")
INFO_INTEL = re.compile(r"INFO Intel-Mac \(Ausnahme P11-19, zaehlt nicht\): ")
EXIT = re.compile(r"^##\[error\]Process completed with exit code \d+\.?$")
# Weisung GU-12 Punkt 3 (Frage 2 = a, eng): Maven/Gradle-Abfragebremse beim Android-Bau des Godot-Teils (Lauf 1656). Beleg ist
# NUR die genaue Gradle-Zeile mit Status 429 von repo.maven.apache.org, repo1.maven.org oder plugins.gradle.org. Echt rot bleibt der
# Schritt, sobald ein anderer Status ("Received status code" ungleich 429, z. B. 401/403/404) oder ein anderer Gradle-Fehler steht
# (jeder Block "* What went wrong:" muss mit "> Could not resolve all ... for configuration" weitergehen). Folgezeilen des Exports
# ("FEHLER: Spiel.apk fehlt", Abbruch von export.sh android) zaehlen nur mit diesem Beleg im selben Schritt.
MAVEN_429 = re.compile(r"Could not (?:GET|HEAD) 'https://(?:repo\.maven\.apache\.org|repo1\.maven\.org|plugins\.gradle\.org)/[^']*'\. "
                       r"Received status code 429 from server: Too Many Requests")
STATUS_ANDERS = re.compile(r"Received status code (?!429\b)\d{3}\b")
GRADLE_GRUND = re.compile(r"^\s*(?:\|\s*)?(?:\d+:)?(\* What went wrong:|> .*)")
GRADLE_AUFLOESEN = re.compile(r"^> Could not resolve all (?:artifacts|files|dependencies) for configuration ")
FOLGE_MAVEN = re.compile(r'^FEHLER: (Spiel\.apk fehlt|Abbruch in Zeile \d+ \(Rueckgabe \d+\): bash "\$WURZEL/werkzeuge/godot/export\.sh" android )')


EINE_SEKUNDE = datetime.timedelta(seconds=1)


def zeit(text):
    return datetime.datetime.strptime(text[:19], "%Y-%m-%dT%H:%M:%S") if text else None


def schrittzeilen(log, schritt):
    """Zeilen des Protokolls im Zeitfenster des Schritts (Sekunden, +1 s), ohne Skripttext und Umgebung, ohne Zeitstempel
    und Farbcodes. Ohne Zeiten des Schritts: keine Zeilen.
    Sammelliste 389 (Lauf 1078): die Zeiten der API haben nur ganze Sekunden. Zeilen des Schritts davor aus derselben
    Sekunde stehen im Protokoll VOR dem Kopf des Schritts ("##[group]Run ..."); sie fallen weg, sobald der erste Kopf im
    Fenster kommt. Ab der letzten Sekunde des Schritts beendet der Kopf des naechsten Schritts (oder "Post job cleanup.")
    das Fenster, damit ein Beleg des naechsten Schritts nie einen roten Schritt zu "GitHub" macht (nie falsches Gruen).
    Steht ein Kopf in der Sekunde vor dem Beginn, ist offen, welcher Kopf der eigene ist: dann gilt das Fenster wie bisher
    (nichts faellt weg, nichts endet frueher)."""
    anfang, ende = zeit(schritt.get("started_at")), zeit(schritt.get("completed_at"))
    if not anfang or not ende:
        return []
    letzte = ende
    ende += EINE_SEKUNDE
    zeilen, gruppe, kopf, unklar = [], False, False, False
    for roh in log.splitlines():
        m = ZEIT.match(roh)
        if not m:
            continue
        t = datetime.datetime.strptime(m.group(1), "%Y-%m-%dT%H:%M:%S")
        text = FARBE.sub("", roh[m.end():]).strip()
        if text.startswith("##[group]Run ") or text == "Post job cleanup.":
            if anfang - EINE_SEKUNDE <= t < anfang:
                unklar = True  # Kopf kurz vor dem Beginn: welcher Kopf der eigene ist, bleibt offen -> wie bisher
            elif anfang <= t <= ende and not unklar:
                if kopf and t >= letzte:
                    break
                if not kopf and t == anfang:
                    zeilen = []
                kopf = True
        if text.startswith("##[group]Run "):
            gruppe = True
            continue
        if gruppe:
            if text.startswith("##[endgroup]"):
                gruppe = False
            continue
        if anfang <= t <= ende:
            zeilen.append(text)
    return zeilen


def maven_429(zeilen):
    """GU-12 Punkt 3: (Beleg|None, Grund echt|None). Beleg = erste genaue Maven/Gradle-429-Zeile; echt, wenn daneben ein anderer
    Status oder ein anderer Gradle-Fehler steht."""
    beleg = next((z[:160] for z in zeilen if MAVEN_429.search(z)), None)
    if beleg is None:
        return None, None
    for z in zeilen:
        if STATUS_ANDERS.search(z):
            return None, "Maven-429 neben anderem Status: " + z[:160]
    offen = False
    for z in zeilen:
        m = GRADLE_GRUND.match(z)
        if not m:
            continue
        if m.group(1) == "* What went wrong:":
            offen = True
        elif offen:
            offen = False
            if not GRADLE_AUFLOESEN.match(m.group(1)):
                return None, "anderer Gradle-Fehler neben Maven-429: " + m.group(1)[:160]
    if offen:
        return None, "Gradle-Fehler ohne Grund neben Maven-429"
    return beleg, None


def schritt_urteil(zeilen):
    """('github', Beleg) | ('echt', Grund) | ('folge', Name des pakete-Jobs) fuer die Zeilen eines roten Schritts."""
    beleg, folge = None, None
    maven, maven_echt = maven_429(zeilen)
    if maven_echt:
        return "echt", maven_echt
    beleg = maven
    for z in zeilen:
        if z.startswith("WIEDERHOLUNG"):
            continue
        if INFO_INTEL.match(z):
            continue  # Ausnahme P11-19: zaehlt nach urteil.py nicht (Sammelliste 389); rot macht den Job eine andere Zeile
        if TESTFEHLER.search(z):
            return "echt", "Testfehler: " + z[:160]
        if BELEG.search(z) and (FEHLERZEILE.search(z) or "Exception" in z or "Failed" in z or "error" in z.lower()):
            beleg = beleg or z[:160]
            continue
        if EXIT.match(z):
            continue
        f = FOLGE_PAKETE.search(z)
        if f:
            folge = f.group(1)
            continue
        if FEHLERZEILE.search(z):
            if FOLGE.search(z) or (maven and FOLGE_MAVEN.match(z)):
                continue
            return "echt", "Fehler ohne GitHub-Beleg: " + z[:160]
    if beleg:
        return "github", beleg
    if folge:
        return "folge", folge
    return "echt", "kein GitHub-Beleg im roten Schritt"


def job_urteil(job, log):
    """('github'|'echt'|'folge:<pakete>', Grund) fuer einen roten Job (API-Daten, Protokolltext oder None)."""
    schritte = job.get("steps") or []
    gelaufen = [s for s in schritte if s.get("conclusion") not in (None, "skipped")]
    if not gelaufen:
        return "github", "kein Rechner (kein Schritt gelaufen)"
    rot = [s for s in schritte if s.get("conclusion") in ("failure", "cancelled", "timed_out")]
    if not rot:
        return "echt", "rot ohne roten Schritt (Zeitgrenze oder Abbruch des Jobs)"
    if log is None:
        return "echt", "Protokoll nicht lesbar"
    folgen = []
    for s in rot:
        art, grund = schritt_urteil(schrittzeilen(log, s))
        if art == "echt":
            return "echt", "%s: %s" % (s.get("name"), grund)
        if art == "folge":
            folgen.append(grund)
            continue
        letzter = "%s: %s" % (s.get("name"), grund)
    if folgen:
        # Weisung P12-835 A: Trennzeichen "|" (der Name werkzeug (android, APK und Update-Probe) enthaelt ein Komma)
        return "folge:" + "|".join(sorted(set(folgen))), "Folgefehler von " + ", ".join(sorted(set(folgen)))
    return "github", letzter


def urteilen(jobs, logs, erwartet):
    """jobs = Liste der API-Jobs (neuester Versuch je Job), logs = {job_id: text|None}, erwartet = Namen der Stufe.
    Gibt (Ergebnis, Zeilen) zurueck; Ergebnis 'gruen', 'nur GitHub' oder 'echt rot'."""
    jobs = [j for j in jobs if j.get("name") != HILFSJOB]
    zeilen = []
    namen = set(j.get("name") for j in jobs)
    fehlt = sorted(set(erwartet) - namen)
    urteile = {}
    for j in jobs:
        if j.get("conclusion") in ("success", "skipped"):
            continue
        urteile[j.get("name")] = job_urteil(j, logs.get(j.get("id")))
    # Folgefehler gelten nur, wenn jeder rote pakete-Job selbst GitHub ist
    for name, (art, grund) in list(urteile.items()):
        if art.startswith("folge:"):
            quellen = art[6:].split("|")
            rote = [n for n in urteile if any(n == q or (q == "pakete" and re.fullmatch(r"pakete \([a-z0-9-]+\)", n))
                                              or (q == "android" and n.startswith("android (")) for q in quellen)]
            if rote and all(urteile[n][0] == "github" for n in rote):
                urteile[name] = ("github", grund + " (alle GitHub)")
            else:
                urteile[name] = ("echt", grund + " (Quelle echt rot oder nicht gefunden)")
    for name in sorted(urteile):
        art, grund = urteile[name]
        zeilen.append("JOB %s: %s (%s)" % (name, "GitHub" if art == "github" else "echt", grund))
    for name in fehlt:
        zeilen.append("JOB %s: GitHub (nicht angelegt, %d von %d Jobs da)" % (name, len(namen & set(erwartet)), len(erwartet)))
    if not urteile and not fehlt:
        ergebnis = "gruen"
        zeilen.append("EMPFEHLUNG: nichts")
    elif all(a == "github" for a, _ in urteile.values()):
        ergebnis = "nur GitHub"
        zeilen.append("EMPFEHLUNG: " + ("ganzer Neustart (Jobs fehlen), zaehlt nicht als Versuch" if fehlt
                                        else "nur die roten Jobs neu starten (gleicher Lauf, gleicher Kopf), zaehlt nicht als Versuch"))
    else:
        ergebnis = "echt rot"
        zeilen.append("EMPFEHLUNG: ganzer Neustart nach Regel (hoechstens 3 Versuche), Ursache je rotem Job melden")
    return ergebnis, ["URTEIL GITHUB: " + ergebnis] + zeilen


def erwartete_jobs(stufe, soll_liste, release=".github/workflows/release.yml",
                   werkzeug_release=".github/workflows/stadtbau_release.yml", vor_release=False):
    """Namen der Jobs je Stufe aus den Listen der Release-Workflows (eine Quelle mit dem Merge-Tor). Seit Weisung P12-835 A
    ist der volle Lauf die Liste soll aus stadtbau_release.yml (Lernplattform plus Werkzeug-Jobs); release.yml nennt die
    Werkzeug-Jobs nicht mehr, sie laufen aber in jedem vollen Lauf und fehlen sonst unbemerkt."""
    voll = soll_liste(werkzeug_release) or []
    if stufe == "voll":
        # Weisung L-64: ohne vor_release fehlt die Intel-Metal-Messung mit Absicht (kein "nicht angelegt")
        return voll if vor_release else [n for n in voll if n not in NUR_VOR_RELEASE]
    if stufe == "ohne-mac":
        # Weisung GU-04: die Jobs godot_spiel laufen nur im vollen Lauf (Godot-Dateien machen ihn noetig, ohne_mac.py)
        return [n for n in voll if "macos" not in n and "osx" not in n and not n.startswith(GODOT_PRAEFIX)]
    if stufe == "werkzeug":
        return soll_liste(werkzeug_release, "soll_werkzeug") or []
    # Weisung P12-369 (Nico 1a): ubuntu auch in der Stufe schnell in zwei Jobs; Weisung P12-835 A: dazu der Werkzeug-Job ubuntu
    return ["sollwerte (Pruefsummen)", "tests (ubuntu-latest, Einzeltests)", "tests (ubuntu-latest, Lernteil und Spiel)",
            "werkzeug (ubuntu-latest, Tests und Start-Test)"]


GODOT_WORKFLOW = ".github/workflows/godot_spiel.yml"
# Weisung GU-04: so heissen die Jobs von godot_spiel.yml im vollen Lauf von ci.yml (Job godot-spiel, name godot_spiel)
GODOT_PRAEFIX = "godot_spiel / "


def godot_jobs(pfad=GODOT_WORKFLOW, text=None):
    """Weisung L-77 (2c): Namen aller Jobs von godot_spiel.yml (ohne den Hinweis-Job), Matrix ausgeschrieben (include-Liste
    oder einfache Liste). Ein Job, den GitHub nicht anlegt, zaehlt wie in ci.yml als "nicht angelegt"."""
    if text is None:
        with open(pfad, encoding="utf-8") as f:
            text = f.read()
    rumpf = ("\n" + text)[("\n" + text).index("\njobs:\n") + 7:]
    bloecke = re.split(r"\n(?=  [A-Za-z0-9_-]+:\n)", "\n" + rumpf)
    namen = []
    for b in bloecke:
        m = re.search(r"^    name: (.+)$", b, re.M)
        if not m:
            continue
        name = m.group(1).strip().strip('"')
        if name == HILFSJOB:
            continue
        felder = re.findall(r"\$\{\{ matrix\.([a-z_]+) \}\}", name)
        if not felder:
            namen.append(name)
            continue
        werte = []
        inc = re.search(r"^        include: (\[.*\])\s*$", b, re.M)
        if inc:
            werte = [dict(re.findall(r'"([a-z_]+)": "([^"]*)"', e)) for e in re.findall(r"\{[^}]*\}", inc.group(1))]
        else:
            liste = re.search(r"^        %s: \[([^\]]*)\]\s*$" % felder[0], b, re.M)
            if liste:
                werte = [{felder[0]: w.strip().strip('"')} for w in liste.group(1).split(",") if w.strip()]
        if not werte:
            raise ValueError("Matrix von %s nicht lesbar" % name)
        for w in werte:
            n = name
            for f in felder:
                n = n.replace("${{ matrix.%s }}" % f, w[f])
            namen.append(n)
    return namen


def gh(pfad, *zusatz):
    return subprocess.run(["gh", "api", *zusatz, pfad], check=True, capture_output=True, text=True, encoding="utf-8",
                          errors="replace").stdout


# Sammelliste 523 (Lauf 1462, Weisung P12-707): neuere gh-Fassungen im Runner geben ein Protokoll mit Steuerzeichen (Farben)
# nur mit --allow-escape-sequences heraus. Aeltere gh kennen den Schalter nicht; darum erst ohne, und nur bei genau dieser
# Meldung noch einmal mit ihm.
GH_STEUERZEICHEN = "--allow-escape-sequences"


def _lesen_gh(repo, job_id, hinweise, gh_aufruf=None):
    """Erster Weg: gh api. None = nicht gelesen (Grund in hinweise). gh_aufruf nur fuer den Selbsttest."""
    gh_aufruf = gh_aufruf or gh
    pfad = "repos/%s/actions/jobs/%s/logs" % (repo, job_id)
    try:
        return gh_aufruf(pfad)
    except subprocess.CalledProcessError as e:
        if GH_STEUERZEICHEN in (e.stderr or ""):
            try:
                return gh_aufruf(pfad, GH_STEUERZEICHEN)
            except subprocess.CalledProcessError as e2:
                e = e2
        hinweise.append("HINWEIS Protokoll %s: gh api Rueckgabe %d %s" % (job_id, e.returncode, (e.stderr or "").strip()[:200]))
        return None


def _selbsttest_steuerzeichen():
    """Sammelliste 523: gh verweigert ohne Schalter (wie Lauf 1462) -> zweiter Aufruf mit Schalter liest das Protokoll.
    Gegenproben: ein anderer Fehler fuehrt nicht zum zweiten Aufruf, und scheitert auch der zweite Aufruf, bleibt es None."""
    meldung = "the response contains terminal escape sequences; pass --allow-escape-sequences to output it anyway"
    rot = 0

    def neu(pfad, *zusatz):
        if GH_STEUERZEICHEN not in zusatz:
            raise subprocess.CalledProcessError(1, ["gh"], stderr=meldung)
        return "\x1b[36;1mFEHLER: x\x1b[0m"

    aufrufe = []

    def anders(pfad, *zusatz):
        aufrufe.append(zusatz)
        raise subprocess.CalledProcessError(1, ["gh"], stderr="HTTP 404: Not Found")

    def immer(pfad, *zusatz):
        raise subprocess.CalledProcessError(1, ["gh"], stderr=meldung)

    h = []
    if _lesen_gh("o/r", 1, h, neu) != "\x1b[36;1mFEHLER: x\x1b[0m" or h:
        print("FEHLER: Selbsttest Steuerzeichen (523): mit Schalter nicht gelesen %s" % h)
        rot = 1
    h = []
    if _lesen_gh("o/r", 2, h, anders) is not None or aufrufe != [()] or len(h) != 1:
        print("FEHLER: Selbsttest Steuerzeichen (523) Gegenprobe anderer Fehler: %s %s" % (aufrufe, h))
        rot = 1
    h = []
    if _lesen_gh("o/r", 3, h, immer) is not None or len(h) != 1:
        print("FEHLER: Selbsttest Steuerzeichen (523) Gegenprobe zweimal verweigert: %s" % h)
        rot = 1
    print("Selbsttest Steuerzeichen (523): 3 Faelle (davon 2 Gegenproben), %s" % ("rot" if rot else "gruen"))
    return rot


def _lesen_direkt(repo, job_id, hinweise):
    """Zweiter Weg: direkt ueber die API mit dem Token und der Weiterleitung zum Speicher OHNE Anmeldung (dorthin gehoert
    kein Token). None = nicht gelesen (Grund in hinweise)."""
    import http.client
    import urllib.error
    import urllib.request

    class OhneAnmeldung(urllib.request.HTTPRedirectHandler):
        def redirect_request(self, req, fp, code, msg, headers, newurl):
            neu = super().redirect_request(req, fp, code, msg, headers, newurl)
            if neu is not None:
                neu.remove_header("Authorization")
            return neu

    anfrage = urllib.request.Request("https://api.github.com/repos/%s/actions/jobs/%s/logs" % (repo, job_id), headers={
        "Accept": "application/vnd.github+json", "User-Agent": "urteil-github",
        "Authorization": "Bearer " + os.environ.get("GH_TOKEN", "")})
    try:
        with urllib.request.build_opener(OhneAnmeldung).open(anfrage, timeout=60) as antwort:
            return antwort.read().decode("utf-8", errors="replace")
    except (urllib.error.URLError, OSError, http.client.HTTPException, ValueError) as e:
        hinweise.append("HINWEIS Protokoll %s: direkt %s: %s" % (job_id, type(e).__name__, e))
        return None


# Sammelliste 486 (Weisungen B-01/B-02): der Job "urteil (GitHub oder echt)" startet gleich nach dem letzten Job (needs, oft
# release-entwurf). Dessen Protokoll ist bei GitHub dann manchmal noch nicht abrufbar; beide Wege scheiterten (Laeufe 1353,
# 1354), "nicht lesbar" zaehlt als echt rot. Darum beide Wege bis zu VERSUCHE Mal mit WARTEN Sekunden dazwischen. Bleibt es
# unlesbar, bleibt es echt rot (nie ein falsches Gruen).
PROTOKOLL_VERSUCHE = 4
PROTOKOLL_WARTEN = 20
# hoechstens so viele Sekunden Warten im ganzen Urteil (der Job hat 10 Minuten Zeitgrenze, viele rote Jobs duerfen sie nie
# reissen); danach je Job nur noch ein Versuch
PROTOKOLL_WARTEN_GESAMT = 180
_gewartet = [0]


def protokoll(repo, job_id, hinweise, wege=None, warten=None):
    """Protokoll eines Jobs (Lauf 759: erst gh api, dann direkt; Sammelliste 486: mehrere Versuche). None = nicht lesbar,
    die Gruende stehen in hinweise. wege/warten nur fuer den Selbsttest."""
    import time
    wege = wege or (_lesen_gh, _lesen_direkt)
    warten = warten or time.sleep
    for versuch in range(1, PROTOKOLL_VERSUCHE + 1):
        for weg in wege:
            text = weg(repo, job_id, hinweise)
            if text is not None:
                if versuch > 1:
                    hinweise.append("HINWEIS Protokoll %s: gelesen im %d. Versuch" % (job_id, versuch))
                return text
        if versuch < PROTOKOLL_VERSUCHE and _gewartet[0] + PROTOKOLL_WARTEN <= PROTOKOLL_WARTEN_GESAMT:
            warten(PROTOKOLL_WARTEN)
            _gewartet[0] += PROTOKOLL_WARTEN
        else:
            break
    return None


def aus_github(soll_liste, art="ci"):
    """Liest Jobs und Protokolle des laufenden Laufs ueber gh (GH_TOKEN), schreibt das Urteil in urteil_github.txt und
    in die Zusammenfassung. Nie rot: jeder Fehler ergibt "unklar" (= wie echt rot behandeln). art "godot" (Weisung L-77 2c):
    gleiche Regeln fuer den Lauf godot_spiel, erwartet sind alle Jobs aus godot_spiel.yml."""
    repo, lauf, stufe = os.environ.get("GITHUB_REPOSITORY"), os.environ.get("GITHUB_RUN_ID"), os.environ.get("CI_STUFE", "schnell")
    if art == "godot":
        stufe = "godot_spiel"
    try:
        jobs = json.loads(gh("repos/%s/actions/runs/%s/jobs?filter=latest&per_page=100" % (repo, lauf)))["jobs"]
        logs, hinweise = {}, []
        for j in jobs:
            if j.get("name") != HILFSJOB and j.get("conclusion") not in ("success", "skipped"):
                logs[j["id"]] = protokoll(repo, j["id"], hinweise)
        erwartet = godot_jobs() if art == "godot" else erwartete_jobs(stufe, soll_liste, vor_release=os.environ.get("CI_VOR_RELEASE") == "ja")
        ergebnis, zeilen = urteilen(jobs, logs, erwartet)
        zeilen += hinweise
    except Exception as e:  # nie rot, aber sichtbar
        zeilen = ["URTEIL GITHUB: unklar (%s: %s), wie echt rot behandeln" % (type(e).__name__, e)]
    zeilen.insert(1 if len(zeilen) > 1 else len(zeilen), "STUFE: %s, Lauf %s, Versuch %s" % (stufe, lauf, os.environ.get("GITHUB_RUN_ATTEMPT")))
    text = "\n".join(zeilen) + "\n"
    print(text, end="")
    with open("urteil_github.txt", "w", encoding="utf-8") as f:
        f.write(text)
    zusammenfassung = os.environ.get("GITHUB_STEP_SUMMARY")
    if zusammenfassung:
        with open(zusammenfassung, "a", encoding="utf-8") as f:
            f.write("```\n" + text + "```\n")
    return 0


# ---- Selbsttest: feste Faelle mit Zeilen aus echten Laeufen (751, 748, 753) und Gegenproben ----

def _job(jid, name, schritte, schluss="failure"):
    return {"id": jid, "name": name, "conclusion": schluss,
            "steps": [{"name": n, "conclusion": c, "started_at": a, "completed_at": e} for n, c, a, e in schritte]}


def _log(*zeilen):
    return "\n".join("%s.1234567Z %s" % (t, z) for t, z in zeilen) + "\n"


T0, T1, T2, T3 = "2026-11-09T20:07:00", "2026-11-09T20:07:30", "2026-11-09T20:10:00", "2026-11-09T20:10:06"
OK = ("Werkzeuge", "success", T0, T1)
SKRIPT = [(T1, "##[group]Run bash werkzeuge/pakete/pakete_und_update.sh osx-arm64 pakete"),
          (T1, 'echo "FEHLER: das ist nur Skripttext"'), (T1, "  FEHLERBERICHT_TOKEN: ***"), (T1, "##[endgroup]")]
RATE = SKRIPT + [(T3, "FEHLER: Feed (Kanal osx) nennt nicht 1.0.0-a.0.54.0 (vA0.54.0 laut GitHub-API)"),
                 (T3, "feed: FEHLER HttpRequestException: Response status code does not indicate success: 403 (rate limit exceeded)."),
                 (T3, "##[error]Process completed with exit code 1.")]
S504 = SKRIPT + [(T2, "WIEDERHOLUNG 1/4 nach 15 s: 504 Gateway Timeout"),
                 (T3, "FEHLER: Feed (Kanal osx) nennt nicht 1.0.0-a.0.54.0 (vA0.54.0 laut GitHub-API)"),
                 (T3, "feed: FEHLER HttpRequestException: Response status code does not indicate success: 504 (Gateway Timeout)."),
                 (T3, "##[error]Process completed with exit code 1.")]
PAKET = ("Pakete bauen und Update pruefen", "failure", T1, T3)
UPLOAD = [(T3, "##[group]Run actions/upload-artifact@v7"), (T3, "##[endgroup]"),
          (T3, "##[error]Failed to CreateArtifact: Unable to make request: ENOTFOUND")]
EMU = [(T3, "FEHLER: Werkzeug n+1 meldet sich nicht (120 s)"), (T3, "##[error]Process completed with exit code 1.")]
FOLGE_LOG = [(T3, "FEHLER: pakete nicht gruen (failure), kein Release-Entwurf"), (T3, "##[error]Process completed with exit code 1.")]
ANDROID = "android (APK, nur arm64-v8a, Testsignatur)"
RELEASE = "release (Entwuerfe zusammenstellen)"
FOLGE_ANDROID = [(T3, "FEHLER: android nicht gruen (failure), kein Release-Entwurf"), (T3, "##[error]Process completed with exit code 1.")]
ZWEI = ["pakete (osx-arm64)", "tests (ubuntu-latest)"]
# Weisung P12-835 A: Werkzeug-Jobs mit eigenem Release-Job (Folgefehler von werkzeug (android, ...) bzw. werkzeug (pakete ...))
W_ANDROID = "werkzeug (android, APK und Update-Probe)"
W_RELEASE = "werkzeug (release, Entwurf zusammenstellen)"
W_FOLGE = [(T3, "FEHLER: werkzeug (android, APK und Update-Probe) nicht gruen (failure), kein Werkzeug-Release"),
           (T3, "##[error]Process completed with exit code 1.")]

# Lauf 1078 (Sammelliste 389): Start-Test-Schritt gruen bis 19:54:01, seine letzten Zeilen (INFO Intel-Mac) stehen in
# derselben Sekunde VOR dem Kopf des roten Schritts upload-artifact (Beginn 19:54:01, Ende 19:54:32)
U0, U1, U2, U3 = "2026-11-18T19:41:40", "2026-11-18T19:54:01", "2026-11-18T19:54:32", "2026-11-18T19:54:33"
START_1078 = ("Start ohne Bedienung (1. Lauf)", "success", U0, U1)
UPLOAD_1078 = ("Run actions/upload-artifact@v7", "failure", U1, U2)
INFO_1078 = [(U1, "Start-Test gruen im 1. Lauf: nur Messzeiten der Ausnahme Intel-Mac, kein 2. Lauf (Weisung P11-38):"),
             (U1, "  INFO Intel-Mac (Ausnahme P11-19, zaehlt nicht): FEHLER: Wechsel Hell/Dunkel: 1010 ms ueber Grenze 1000 ms; "
                  "Einzelmessungen 1040 ms / 1010 ms / 1163 ms (3 Messungen)")]
KOPF_1078 = [(U1, "##[group]Run actions/upload-artifact@v7"), (U1, "with:"), (U1, "  name: messung-macOS-intel-lernen-1"),
             (U1, "##[endgroup]"), (U1, "With the provided path, there will be 1 file uploaded")]
ENOTFOUND_1078 = [(U2, "##[error]Failed to CreateArtifact: Unable to make request: ENOTFOUND")]
NACH_1078 = [(U2, "Post job cleanup."), (U3, "[command]/usr/local/bin/git version")]
INTEL_LERNEN = "tests (macos-15-intel, Lernteil)"
TESTS_ROT = ("Tests", "failure", T1, T2)
NACH_TESTS = [(T2, "##[error]Process completed with exit code 1."), (T2, "##[group]Run actions/upload-artifact@v7"),
              (T2, "##[endgroup]"), ("2026-11-09T20:10:01", "##[error]Failed to CreateArtifact: Unable to make request: ENOTFOUND")]

FAELLE_389 = [
    ("Lauf 1078: Zeilen des Vorschritts derselben Sekunde fallen weg, Hochladen ENOTFOUND",
     [_job(30, INTEL_LERNEN, [OK, START_1078, UPLOAD_1078])], {30: _log(*(INFO_1078 + KOPF_1078 + ENOTFOUND_1078 + NACH_1078))},
     [INTEL_LERNEN], "nur GitHub"),
    ("INFO-Intel-Mac-Zeile im roten Schritt zaehlt nicht, Beleg ENOTFOUND",
     [_job(31, INTEL_LERNEN, [OK, ("Start ohne Bedienung (1. Lauf)", "failure", U0, U2)])],
     {31: _log(*([(U0, "##[group]Run bash werkzeuge/starttest/lauf.sh 1 x"), (U0, "##[endgroup]")] + INFO_1078 + ENOTFOUND_1078))},
     [INTEL_LERNEN], "nur GitHub"),
    ("Gegenprobe Lauf 1078 mit echter FEHLER-Zeile nach dem Kopf",
     [_job(32, INTEL_LERNEN, [OK, START_1078, UPLOAD_1078])],
     {32: _log(*(INFO_1078 + KOPF_1078 + [(U2, "FEHLER: Artefakt unvollstaendig")] + ENOTFOUND_1078))}, [INTEL_LERNEN], "echt rot"),
    ("Gegenprobe INFO-Zeile und echter Layoutfund im roten Schritt",
     [_job(33, INTEL_LERNEN, [OK, ("Start ohne Bedienung (1. Lauf)", "failure", U0, U2)])],
     {33: _log(*([(U0, "##[group]Run bash werkzeuge/starttest/lauf.sh 1 x"), (U0, "##[endgroup]")] + INFO_1078
                 + [(U2, "  FEHLER: Layout: Knopf abgeschnitten")] + ENOTFOUND_1078))}, [INTEL_LERNEN], "echt rot"),
    ("Gegenprobe INFO Intel-Mac nur mitten in der Zeile",
     [_job(34, INTEL_LERNEN, [OK, ("Start ohne Bedienung (1. Lauf)", "failure", U0, U2)])],
     {34: _log((U0, "##[group]Run x"), (U0, "##[endgroup]"), (U2, "FEHLER: Spiel: x (nicht INFO Intel-Mac (Ausnahme P11-19, zaehlt nicht): )"),
               *ENOTFOUND_1078)}, [INTEL_LERNEN], "echt rot"),
    ("Gegenprobe Beleg erst im naechsten Schritt (Sekunde nach dem Ende)",
     [_job(35, "tests (ubuntu-latest)", [OK, TESTS_ROT])],
     {35: _log((T1, "##[group]Run dotnet test"), (T1, "##[endgroup]"), *NACH_TESTS)}, ["tests (ubuntu-latest)"], "echt rot"),
    ("Gegenprobe Kopf des Vorschritts in der Sekunde davor: Zeilen bleiben wie bisher",
     [_job(36, INTEL_LERNEN, [OK, ("Kurz", "success", "2026-11-18T19:54:00", U1), UPLOAD_1078])],
     {36: _log(("2026-11-18T19:54:00", "##[group]Run kurz.sh"), ("2026-11-18T19:54:00", "##[endgroup]"),
               (U1, "FEHLER: Kurzschritt"), *(KOPF_1078 + ENOTFOUND_1078))}, [INTEL_LERNEN], "echt rot"),
    ("Gegenprobe echter Testfehler bleibt echt, Beleg nur im Vorschritt derselben Sekunde",
     [_job(37, "tests (ubuntu-latest)", [OK, ("Hochladen", "success", T0, T1), TESTS_ROT])],
     {37: _log((T1, "##[error]Failed to CreateArtifact: Unable to make request: ENOTFOUND"), (T1, "##[group]Run dotnet test"),
               (T1, "##[endgroup]"), (T2, "[FAIL] Lernplattform.Tests.X"), (T2, "##[error]Process completed with exit code 1."))},
     ["tests (ubuntu-latest)"], "echt rot"),
]

FAELLE = [
    # (Name, Jobs, Logs, erwartet, Ergebnis)
    ("kein Rechner (Lauf 738)", [_job(1, "tests (macos-15-intel, Metal)", [("Set up job", None, None, None)])], {},
     ["tests (macos-15-intel, Metal)"], "nur GitHub"),
    # Weisung P12-574 (Nico 02.12.2026): ein Mac-Job ohne Rechner wird nach 11 Minuten abgebrochen (mac_wartezeit.py);
    # abgebrochen ohne einen gelaufenen Schritt = kein Rechner = nur GitHub. Gegenprobe: abgebrochen, nachdem ein Schritt lief.
    ("Mac nach 11 Minuten ohne Rechner abgebrochen (P12-574)", [_job(40, "pakete (osx-arm64)", [], "cancelled")], {},
     ["pakete (osx-arm64)"], "nur GitHub"),
    ("Mac-Test nach 11 Minuten ohne Rechner abgebrochen, Schritte ohne Ergebnis (P12-574)",
     [_job(42, "tests (macos-15-intel, Lernteil)", [("Set up job", None, None, None), ("Werkzeuge", None, None, None)], "cancelled")], {},
     ["tests (macos-15-intel, Lernteil)"], "nur GitHub"),
    ("Gegenprobe abgebrochen mit Rechner (ein Schritt lief)", [_job(41, "pakete (osx-arm64)", [OK, ("Pakete bauen", "cancelled", T1, T3)], "cancelled")],
     {41: _log((T3, "##[error]The operation was canceled."))}, ["pakete (osx-arm64)"], "echt rot"),
    ("Abfragebremse 403 (Lauf 751)", [_job(2, "pakete (osx-arm64)", [OK, PAKET])], {2: _log(*RATE)}, ["pakete (osx-arm64)"], "nur GitHub"),
    ("504 nach Wiederholungen (Lauf 709)", [_job(3, "pakete (osx-arm64)", [OK, PAKET])], {3: _log(*S504)}, ["pakete (osx-arm64)"], "nur GitHub"),
    ("Hochladen ENOTFOUND (Lauf 748)", [_job(4, "tests (macos-15-intel, Einzeltests und Spiel)",
                                            [OK, ("Run actions/upload-artifact@v7", "failure", T3, T3)])],
     {4: _log(*UPLOAD)}, ["tests (macos-15-intel, Einzeltests und Spiel)"], "nur GitHub"),
    ("weniger Jobs als die Liste (Lauf 744)", [_job(5, "tests (ubuntu-latest)", [OK], "success")], {}, ZWEI, "nur GitHub"),
    ("Folgefehler release von pakete GitHub (Lauf 751)", [_job(6, "pakete (osx-arm64)", [OK, PAKET]),
                                                          _job(7, RELEASE, [OK, ("Release zusammenstellen und pruefen (T2, Lizenzliste)", "failure", T3, T3)])],
     {6: _log(*RATE), 7: _log(*FOLGE_LOG)}, ["pakete (osx-arm64)", RELEASE], "nur GitHub"),
    ("Folgefehler release von android GitHub (A 0.70.0)", [_job(24, ANDROID, [OK, ("Run actions/upload-artifact@v7", "failure", T3, T3)]),
                                                           _job(25, RELEASE, [OK, ("Release zusammenstellen und pruefen (T2, Lizenzliste)", "failure", T3, T3)])],
     {24: _log(*UPLOAD), 25: _log(*FOLGE_ANDROID)}, [ANDROID, RELEASE], "nur GitHub"),
    ("Gegenprobe Folgefehler von echt rotem android", [_job(26, ANDROID, [OK, ("Emulator-Probe Update", "failure", T1, T3)]),
                                                       _job(27, RELEASE, [OK, ("Release zusammenstellen und pruefen (T2, Lizenzliste)", "failure", T3, T3)])],
     {26: _log(*EMU), 27: _log(*FOLGE_ANDROID)}, [ANDROID, RELEASE], "echt rot"),
    ("Folgefehler Werkzeug-Release von werkzeug android GitHub (P12-835 A)",
     [_job(60, W_ANDROID, [OK, ("Run actions/upload-artifact@v7", "failure", T3, T3)]),
      _job(61, W_RELEASE, [OK, ("Werkzeug-Release zusammenstellen und pruefen", "failure", T3, T3)])],
     {60: _log(*UPLOAD), 61: _log(*W_FOLGE)}, [W_ANDROID, W_RELEASE], "nur GitHub"),
    ("Gegenprobe Folgefehler von echt rotem werkzeug android (P12-835 A)",
     [_job(62, W_ANDROID, [OK, ("Emulator-Probe Update Werkzeug (n -> n+1, Android 14)", "failure", T1, T3)]),
      _job(63, W_RELEASE, [OK, ("Werkzeug-Release zusammenstellen und pruefen", "failure", T3, T3)])],
     {62: _log(*EMU), 63: _log(*W_FOLGE)}, [W_ANDROID, W_RELEASE], "echt rot"),
    ("alles gruen", [_job(8, "tests (ubuntu-latest)", [OK], "success"), _job(9, HILFSJOB, [], None)], {}, ["tests (ubuntu-latest)"], "gruen"),
    ("Gegenprobe Emulator meldet sich nicht (Lauf 753)", [_job(10, ANDROID, [OK, ("Emulator-Probe Update", "failure", T1, T3)])],
     {10: _log(*EMU)}, [ANDROID], "echt rot"),
    ("Gegenprobe Testfehler", [_job(11, "tests (ubuntu-latest)", [OK, ("Tests", "failure", T1, T3)])],
     {11: _log((T3, "[FAIL] Lernplattform.Tests.SpielBettTests.Bett"), (T3, "Test Run Failed."))}, ["tests (ubuntu-latest)"], "echt rot"),
    ("Gegenprobe 504 nur in Wiederholung, echter Fehler danach (Lauf 714)", [_job(12, "pakete (win-x64)", [OK, PAKET])],
     {12: _log((T2, "WIEDERHOLUNG 1/4 nach 15 s: 504 Gateway Timeout"), (T3, "FEHLER: Setup-Datei heisst nicht Fachinformatiker-Lernplattform-win-Setup.exe"),
               (T3, "##[error]Process completed with exit code 1."))}, ["pakete (win-x64)"], "echt rot"),
    ("Gegenprobe 504 in anderem Schritt, Testfehler im roten Schritt",
     [_job(13, "tests (windows-latest, Einzeltests)", [("Werkzeuge", "success", T0, T1), ("Tests", "failure", T2, T3)])],
     {13: _log((T1, "FEHLER HttpRequestException: 504 (Gateway Timeout)"), (T3, "[FAIL] Lernplattform.Tests.X"),
               (T3, "##[error]Process completed with exit code 1."))}, ["tests (windows-latest, Einzeltests)"], "echt rot"),
    ("Gegenprobe Beleg und Testfehler im selben Schritt", [_job(14, "tests (ubuntu-latest)", [OK, ("Tests", "failure", T1, T3)])],
     {14: _log((T3, "FEHLER: rate limit exceeded"), (T3, "[FAIL] Lernplattform.Tests.Y"))}, ["tests (ubuntu-latest)"], "echt rot"),
    ("Gegenprobe Beleg und fremde FEHLER-Zeile", [_job(15, "pakete (osx-arm64)", [OK, PAKET])],
     {15: _log(*(RATE + [(T3, "FEHLER: Paket ohne Signatur")]))}, ["pakete (osx-arm64)"], "echt rot"),
    ("Gegenprobe Folgefehler von echt rotem pakete", [_job(16, "pakete (win-x64)", [OK, PAKET]),
                                                      _job(17, RELEASE, [OK, ("Release zusammenstellen und pruefen (T2, Lizenzliste)", "failure", T3, T3)])],
     {16: _log((T3, "FEHLER: Setup-Datei falsch"), (T3, "##[error]Process completed with exit code 1.")), 17: _log(*FOLGE_LOG)},
     ["pakete (win-x64)", RELEASE], "echt rot"),
    ("Gegenprobe Folgefehler ohne roten pakete-Job", [_job(18, RELEASE, [OK, ("Release zusammenstellen und pruefen (T2, Lizenzliste)", "failure", T3, T3)])],
     {18: _log(*FOLGE_LOG)}, [RELEASE], "echt rot"),
    ("Gegenprobe Protokoll nicht lesbar", [_job(19, "pakete (osx-arm64)", [OK, PAKET])], {19: None}, ["pakete (osx-arm64)"], "echt rot"),
    ("Gegenprobe Wachhund", [_job(20, "tests (macos-15, Einzeltests und Lernteil)", [OK, ("Start ohne Bedienung (1. Lauf)", "failure", T1, T3)])],
     {20: _log((T3, "Wachhund: Start-Test nach 14 Minuten nicht fertig, Rueckgabe 4"), (T3, "##[error]Process completed with exit code 4."))},
     ["tests (macos-15, Einzeltests und Lernteil)"], "echt rot"),
    ("Gegenprobe rot ohne roten Schritt", [_job(21, "tests (ubuntu-latest)", [OK])], {21: ""}, ["tests (ubuntu-latest)"], "echt rot"),
    ("Gegenprobe ein Job GitHub, ein Job echt", [_job(22, "pakete (osx-arm64)", [OK, PAKET]),
                                                 _job(23, "tests (ubuntu-latest)", [OK, ("Tests", "failure", T1, T3)])],
     {22: _log(*RATE), 23: _log((T3, "[FAIL] Z"))}, ZWEI, "echt rot"),
    ("Gegenprobe nur Skripttext mit Beleg", [_job(24, "pakete (osx-arm64)", [OK, PAKET])],
     {24: _log((T1, "##[group]Run x"), (T1, "echo FEHLER rate limit exceeded"), (T1, "##[endgroup]"),
               (T3, "FEHLER: Paket kaputt"), (T3, "##[error]Process completed with exit code 1."))}, ["pakete (osx-arm64)"], "echt rot"),
]


# GU-12 Punkt 3: Zeilen aus Lauf 1656 (Run 50177768632, Job "godot_spiel / release (android mit Godot-Teil, wie ci.yml)", Versuch 1,
# gekuerzt auf die Fehlerzeilen) und Gegenproben: anderer Status, anderer Gradle-Fehler, anderer Server, ohne 429, fremde FEHLER-Zeile
G_ANDROID = "godot_spiel / release (android mit Godot-Teil, wie ci.yml)"
G_SCHRITT = ("Release-Bauteil android mit Godot-Teil", "failure", T1, T3)
M429 = ("Could not GET 'https://repo.maven.apache.org/maven2/org/jetbrains/kotlin/kotlin-gradle-plugin/2.1.21/"
        "kotlin-gradle-plugin-2.1.21.pom'. Received status code 429 from server: Too Many Requests")
G_1656 = [
    "Fehlerzeilen aus /home/runner/godot_lager/export_android.log (718 Zeilen):",
    "25:ERROR: Export: Building of Android project failed, check output for the error:",
    "41:FAILURE: Build failed with an exception.", "43:* What went wrong:", "706:BUILD FAILED in 4m 3s",
    'Fehlerzeilen: je "What went wrong" die folgenden 15 Zeilen:', "  ---", "  | * What went wrong:",
    "  | A problem occurred configuring root project 'build'.",
    "  | > Could not resolve all artifacts for configuration 'classpath'.",
    "  |    > Could not resolve org.jetbrains.kotlin:kotlin-gradle-plugin:2.1.21.",
    "  |             > " + M429,
    "FEHLER: Spiel.apk fehlt",
    "            > Could not GET 'https://repo.maven.apache.org/maven2/com/squareup/javawriter/2.5.0/javawriter-2.5.0.pom'. "
    "Received status code 429 from server: Too Many Requests",
    "> There are 15 more failures with identical causes.", "* Try:", "> Run with --stacktrace option to get the stack trace.",
    "BUILD FAILED in 4m 3s", 'ERROR: Project export for preset "Android" failed.',
    'FEHLER: Abbruch in Zeile 135 (Rueckgabe 1): bash "$WURZEL/werkzeuge/godot/export.sh" android "$ARBEIT/godot"',
    "Bauteil android: 400 s, Rueckgabe 1", "##[error]Process completed with exit code 1."]


def _g_fall(name, zeilen, soll):
    return (name, [_job(80, G_ANDROID, [OK, G_SCHRITT])], {80: _log(*[(T3, z) for z in zeilen])}, [G_ANDROID], soll)


FAELLE_429 = [
    _g_fall("Maven 429 beim Android-Bau (Lauf 1656)", G_1656, "nur GitHub"),
    _g_fall("Gegenprobe Maven 404 statt 429", [z.replace("status code 429", "status code 404") if z.endswith(M429) else z for z in G_1656],
            "echt rot"),
    _g_fall("Gegenprobe 429 neben Status 403", G_1656 + ["      > Could not GET 'https://dl.google.com/x.pom'. Received status code 403 from server: Forbidden"],
            "echt rot"),
    _g_fall("Gegenprobe anderer Gradle-Fehler neben 429",
            [z.replace("> Could not resolve all artifacts for configuration 'classpath'.", "> Execution failed for task ':compileReleaseJavaWithJavac'.")
             for z in G_1656], "echt rot"),
    _g_fall("Gegenprobe 429 von anderem Server", [z.replace("https://repo.maven.apache.org/", "https://dl.google.com/") for z in G_1656], "echt rot"),
    _g_fall("Gegenprobe ohne 429 (nur Spiel.apk fehlt)", [z for z in G_1656 if "status code 429" not in z], "echt rot"),
    _g_fall("Gegenprobe 429 und fremde FEHLER-Zeile", G_1656 + ["FEHLER: Godot-Export ohne savepack DONE"], "echt rot"),
    _g_fall("Gegenprobe 429 und Testfehler", G_1656 + ["[FAIL] Lernplattform.Tests.X"], "echt rot"),
]

def _selbsttest_protokoll():
    """Sammelliste 486: ein Protokoll, das erst im 3. Versuch abrufbar ist, wird gelesen und der Folgefehler zaehlt als
    GitHub. Gegenprobe: nur ein Versuch (wie bis A 1.52.0) = nicht lesbar = echt rot; nie lesbar = echt rot."""
    rot = 0
    jobs = [_job(50, "pakete (osx-arm64)", [], "cancelled"),
            _job(51, RELEASE, [OK, ("Release zusammenstellen und pruefen (T2, Lizenzliste)", "failure", T3, T3)])]
    erwartet = ["pakete (osx-arm64)", RELEASE]

    def faelle(ab_versuch, versuche):
        zaehler = {"n": 0}

        def weg(repo, job_id, hinweise):
            zaehler["n"] += 1
            return _log(*FOLGE_LOG) if zaehler["n"] >= ab_versuch else None
        global PROTOKOLL_VERSUCHE
        alt, PROTOKOLL_VERSUCHE = PROTOKOLL_VERSUCHE, versuche
        try:
            hinweise, _gewartet[0] = [], 0
            log = protokoll("o/r", 51, hinweise, wege=(weg, lambda r, j, h: None), warten=lambda s: None)
        finally:
            PROTOKOLL_VERSUCHE, _gewartet[0] = alt, 0
        return urteilen(jobs, {51: log}, erwartet)[0]
    for name, ab, versuche, soll in [("spaet lesbar, 4 Versuche", 3, 4, "nur GitHub"),
                                     ("Gegenprobe spaet lesbar, 1 Versuch", 3, 1, "echt rot"),
                                     ("Gegenprobe nie lesbar", 99, 4, "echt rot")]:
        ist = faelle(ab, versuche)
        if ist != soll:
            print("FEHLER: Selbsttest Protokoll (486) Fall '%s': %s statt %s" % (name, ist, soll))
            rot = 1
    print("Selbsttest Protokoll (486): 3 Faelle (davon 2 Gegenproben echt rot), %s" % ("rot" if rot else "gruen"))
    return rot


def _selbsttest_godot():
    """Weisung L-77 (2c): Jobliste aus godot_spiel.yml (Matrix ausgeschrieben, Hinweis-Job nicht dabei); Gegenproben: ein
    fehlender Figurteil zaehlt als nicht angelegt, ein echt roter Figurteil bleibt echt rot."""
    rot = 0
    namen = godot_jobs() if os.path.exists(GODOT_WORKFLOW) else []
    for soll in ["figuren (Teil 1 von 3)", "figuren (Teil 3 von 3)", "release (osx-x64 mit Godot-Teil, wie ci.yml)",
                 "godot (Mac osx-arm64, Export und Runden)", "figuren (Teile zusammen, Figurteile pruefen)"]:
        if namen and soll not in namen:
            print("FEHLER: Selbsttest godot_spiel: Job %s fehlt in der Liste %s" % (soll, namen))
            rot = 1
    if HILFSJOB in namen or len(namen) != len(set(namen)):
        print("FEHLER: Selbsttest godot_spiel: Liste mit Hinweis-Job oder doppelt: %s" % namen)
        rot = 1
    probe = ("jobs:\n  a:\n    name: figuren (Teil ${{ matrix.teil }} von 3)\n    strategy:\n      matrix:\n        teil: [1, 2, 3]\n"
             "  b:\n    name: release (${{ matrix.rid }} x)\n    strategy:\n      matrix:\n        include: [{\"os\": \"m\", \"rid\": \"osx-arm64\"}, {\"os\": \"n\", \"rid\": \"osx-x64\"}]\n"
             "  u:\n    name: %s\n" % HILFSJOB)
    soll = ["figuren (Teil 1 von 3)", "figuren (Teil 2 von 3)", "figuren (Teil 3 von 3)", "release (osx-arm64 x)", "release (osx-x64 x)"]
    if godot_jobs(text=probe) != soll:
        print("FEHLER: Selbsttest godot_spiel: Probe ergibt %s" % godot_jobs(text=probe))
        rot = 1
    fall_fehlt = urteilen([_job(70, "figuren (Teil 1 von 3)", [OK], "success")], {}, soll[:3])[0]
    fall_echt = urteilen([_job(71, "figuren (Teil 2 von 3)", [OK, ("Figurteile pruefen (Teil 2)", "failure", T1, T3)])],
                         {71: _log((T3, "##[error]Process completed with exit code 1."), (T3, "FEHLER: Figur rot"))}, soll[1:2])[0]
    if fall_fehlt != "nur GitHub" or fall_echt != "echt rot":
        print("FEHLER: Selbsttest godot_spiel: fehlender Teil %s (soll nur GitHub), roter Teil %s (soll echt rot)" % (fall_fehlt, fall_echt))
        rot = 1
    print("Selbsttest godot_spiel: %d Jobs, Probe und 2 Faelle, %s" % (len(namen), "rot" if rot else "gruen"))
    return rot


def selbsttest():
    rot = _selbsttest_protokoll()
    rot = _selbsttest_godot() or rot
    rot = _selbsttest_steuerzeichen() or rot
    for name, jobs, logs, erwartet, soll in FAELLE + FAELLE_389 + FAELLE_429:
        ist, zeilen = urteilen(jobs, logs, erwartet)
        if ist != soll:
            print("\n".join(zeilen))
            print("FEHLER: Selbsttest GitHub-Urteil Fall '%s': %s statt %s" % (name, ist, soll))
            rot = 1
    print("Selbsttest GitHub-Urteil: %d Faelle (davon %d Gegenproben echt rot), %s"
          % (len(FAELLE + FAELLE_389 + FAELLE_429), sum(1 for f in FAELLE + FAELLE_389 + FAELLE_429 if f[4] == "echt rot"),
             "rot" if rot else "gruen"))
    return rot
