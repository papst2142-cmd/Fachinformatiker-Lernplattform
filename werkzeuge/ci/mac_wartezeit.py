#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""Mac-Job ohne Rechner nach 11 Minuten abbrechen (Weisung P12-574, Nico 02.12.2026 22:18 MEZ, Auswertung Meldung P12-353).

Auswertung P12-353: wer nach etwa 11 Minuten noch auf einen Mac-Rechner wartet, bekam in 479 Faellen nur noch einmal einen;
GitHub selbst bricht den Job erst nach etwa 15 Minuten ab ("The job was not acquired by Runner of type hosted even after
multiple attempts"). Danach hilft nur der Neustart der roten Jobs (zaehlt nicht als Versuch, P11-12/P11-18).

GitHub kennt keinen Abbruch eines einzelnen Jobs, nur den des ganzen Laufs. Darum ist dies der Warte-Befehl von CC auf einen
CI-Lauf (kein eigener Job in ci.yml: die Jobzahl 19 und die Listen der Releases bleiben gleich):
  python3 -I werkzeuge/ci/mac_wartezeit.py warten <run_id>
Er fragt alle 30 Sekunden die Jobs des Laufs ab. Wartet ein Mac-Job (`tests (macos-15...)`, `pakete (osx-...)`, seit Weisung
P12-835 A auch `werkzeug (macos-15...)`) 11 Minuten
ohne Rechner und laeuft sonst kein Job mehr (keiner in Arbeit oder in der Warteschlange), bricht er den Lauf ab; laufen noch
andere Jobs, wartet er weiter (sonst gingen sie verloren). Danach startet CC wie bisher nur die roten Jobs neu. Laufzeit-
Grenzen und Wachhunde der Jobs bleiben unveraendert; gezaehlt wird nur die Wartezeit bis zum Rechner.
Ohne Abbruch endet der Befehl, wenn der Lauf fertig ist (Rueckgabe 0; Zeilen ABGEBROCHEN / FERTIG mit den Jobs).
Selbsttest mit Gegenproben: mac_wartezeit.py selbsttest (auch in urteil.py selbsttest).
"""
import datetime
import json
import re
import subprocess
import sys
import time

REPO = "papst2142-cmd/fachinformatiker-lernplattform"
WARTEZEIT_MINUTEN = 11
TAKT_SEKUNDEN = 30
HOECHSTENS_MINUTEN = 240
# Weisung P12-835 A: dazu die Unit-Tests des Werkzeugs am Mac (werkzeug (macos-15, Tests), werkzeug (macos-15-intel, Tests))
MAC = re.compile(r"^(tests \(macos-15|pakete \(osx-|werkzeug \(macos-15)")


def zeit(text):
    if not text:
        return None
    return datetime.datetime.strptime(text[:19], "%Y-%m-%dT%H:%M:%S").replace(tzinfo=datetime.timezone.utc)


def ohne_rechner(job):
    """Wartet der Job noch auf einen Rechner (angelegt, nicht begonnen)?"""
    return job.get("status") in ("queued", "waiting", "pending") and not job.get("runner_name")


def entscheiden(jobs, jetzt):
    """('abbrechen'|'warten'|'fertig', Grund) fuer die Jobs eines Laufs zur Zeit jetzt (UTC)."""
    offen = [j for j in jobs if j.get("status") != "completed"]
    if not offen:
        return "fertig", "alle Jobs fertig"
    haengt = []
    for j in offen:
        beginn = zeit(j.get("created_at"))
        if MAC.match(j.get("name") or "") and ohne_rechner(j) and beginn is not None:
            minuten = (jetzt - beginn).total_seconds() / 60
            if minuten >= WARTEZEIT_MINUTEN:
                haengt.append((j.get("name"), minuten))
    if not haengt:
        return "warten", "kein Mac-Job wartet %d Minuten auf einen Rechner" % WARTEZEIT_MINUTEN
    namen = set(n for n, _ in haengt)
    andere = [j.get("name") for j in offen if j.get("name") not in namen]
    text = ", ".join("%s %.1f min ohne Rechner" % (n, m) for n, m in sorted(haengt))
    if andere:
        return "warten", text + "; es laufen noch: " + ", ".join(sorted(andere))
    return "abbrechen", text


def gh(*argumente):
    r = subprocess.run(["gh", "api", *argumente], capture_output=True, text=True, timeout=120)
    if r.returncode != 0:
        raise RuntimeError("gh api %s: %s" % (" ".join(argumente), (r.stderr or r.stdout).strip()[:300]))
    return json.loads(r.stdout) if r.stdout.strip() else None


def jobs_lesen(run_id):
    jobs, seite = [], 1
    while True:
        daten = gh("repos/%s/actions/runs/%s/jobs?filter=latest&per_page=100&page=%d" % (REPO, run_id, seite))
        teil = daten.get("jobs") or []
        jobs += teil
        if len(teil) < 100:
            return jobs
        seite += 1


def warten(run_id):
    beginn = time.time()
    abgebrochen = None
    fehler = 0
    while time.time() - beginn < HOECHSTENS_MINUTEN * 60:
        try:
            lauf = gh("repos/%s/actions/runs/%s" % (REPO, run_id))
            jobs = jobs_lesen(run_id)
            fehler = 0
        except (RuntimeError, subprocess.TimeoutExpired, ValueError) as e:
            fehler += 1
            print("WIEDERHOLUNG %d: %s" % (fehler, e), flush=True)
            time.sleep(TAKT_SEKUNDEN)
            continue
        if lauf.get("status") == "completed":
            print("FERTIG: Lauf %s Versuch %s %s" % (lauf.get("run_number"), lauf.get("run_attempt"), lauf.get("conclusion")))
            for j in sorted(jobs, key=lambda j: j.get("name") or ""):
                print("  %s: %s" % (j.get("name"), j.get("conclusion")))
            if abgebrochen:
                print("ABGEBROCHEN (Weisung P12-574): " + abgebrochen + "; jetzt nur die roten Jobs neu starten (zaehlt nicht als Versuch)")
            return 0
        art, grund = entscheiden(jobs, datetime.datetime.now(datetime.timezone.utc))
        if art == "abbrechen" and abgebrochen is None:
            print("Abbruch des Laufs: " + grund, flush=True)
            try:
                gh("-X", "POST", "repos/%s/actions/runs/%s/cancel" % (REPO, run_id))
                abgebrochen = grund
            except RuntimeError as e:
                print("WIEDERHOLUNG: Abbruch nicht moeglich: %s" % e, flush=True)
        time.sleep(TAKT_SEKUNDEN)
    print("FEHLER: Lauf %s nach %d Minuten nicht fertig" % (run_id, HOECHSTENS_MINUTEN))
    return 1


def _job(name, status, angelegt, runner=None):
    return {"name": name, "status": status, "created_at": angelegt, "runner_name": runner}


def selbsttest():
    t0 = "2026-12-02T20:43:36Z"
    jetzt = zeit(t0) + datetime.timedelta(minutes=11)
    knapp = zeit(t0) + datetime.timedelta(minutes=10, seconds=59)
    fertig = _job("tests (ubuntu-latest, Einzeltests)", "completed", "2026-12-02T20:19:38Z", "GitHub Actions 1")
    faelle = [  # (Name, Jobs, Zeit, erwartet)
        ("Mac-Paket 11 Minuten ohne Rechner, sonst alles fertig", [fertig, _job("pakete (osx-arm64)", "queued", t0)], jetzt, "abbrechen"),
        ("Mac-Test 11 Minuten ohne Rechner (Intel)", [fertig, _job("tests (macos-15-intel, Metal)", "queued", t0)], jetzt, "abbrechen"),
        ("zwei Mac-Jobs ohne Rechner", [_job("pakete (osx-arm64)", "queued", t0), _job("pakete (osx-x64)", "queued", t0)], jetzt, "abbrechen"),
        ("Gegenprobe 10:59 Minuten", [fertig, _job("pakete (osx-arm64)", "queued", t0)], knapp, "warten"),
        ("Gegenprobe andere Jobs laufen noch", [_job("tests (windows-latest, Layout 100)", "in_progress", "2026-12-02T20:19:38Z", "GitHub Actions 2"),
                                                _job("pakete (osx-arm64)", "queued", t0)], jetzt, "warten"),
        ("Gegenprobe Mac-Job hat einen Rechner", [fertig, _job("pakete (osx-arm64)", "in_progress", t0, "GitHub Actions 3")], jetzt, "warten"),
        ("Gegenprobe Linux-Job 11 Minuten ohne Rechner", [_job("pakete (linux-x64)", "queued", t0)], jetzt, "warten"),
        ("Gegenprobe Windows-Test ohne Rechner", [_job("tests (windows-latest, Einzeltests)", "queued", t0)], jetzt, "warten"),
        ("Werkzeug-Tests Intel-Mac 11 Minuten ohne Rechner (P12-835 A)", [fertig, _job("werkzeug (macos-15-intel, Tests)", "queued", t0)], jetzt, "abbrechen"),
        ("Gegenprobe Werkzeug-Job Windows ohne Rechner", [_job("werkzeug (windows-latest, Tests und Start-Test)", "queued", t0)], jetzt, "warten"),
        ("alles fertig", [fertig], jetzt, "fertig"),
    ]
    rot = 0
    for name, jobs, wann, soll in faelle:
        ist, grund = entscheiden(jobs, wann)
        if ist != soll:
            print("FEHLER: Selbsttest Mac-Wartezeit Fall '%s': %s statt %s (%s)" % (name, ist, soll, grund))
            rot = 1
    print("Selbsttest Mac-Wartezeit (%d Minuten, Weisung P12-574): %d Faelle (davon %d Gegenproben), %s"
          % (WARTEZEIT_MINUTEN, len(faelle), sum(1 for f in faelle if f[0].startswith("Gegenprobe")), "rot" if rot else "gruen"))
    return rot


def main():
    if len(sys.argv) >= 2 and sys.argv[1] == "selbsttest":
        return selbsttest()
    if len(sys.argv) == 3 and sys.argv[1] == "warten":
        return warten(sys.argv[2])
    print(__doc__)
    return 2


if __name__ == "__main__":
    sys.exit(main())
