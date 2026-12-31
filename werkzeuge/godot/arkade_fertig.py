#!/usr/bin/env python3
# A 1.68.4 (Weisung EE-W57 F1 a): die Arkade-Pakete werden in einem Lauf EINMAL gebaut (Job "arkade (Pakete einmal bauen)",
# Linux) und als Artefakt mit SHA-256 an die Jobs gegeben, die das Programm exportieren (pakete, android, godot_spiel, release.yml).
# export.sh nimmt mit ARKADE_FERTIG=<ordner> nur Pakete, die diese Pruefung bestehen; ohne den Schalter baut es sie wie bisher selbst.
#   arkade_fertig.py summen <ordner> <kopf>          schreibt <ordner>/KOPF und <ordner>/SHA256SUMMEN (alle Dateien unter pakete/)
#   arkade_fertig.py pruefen <ordner> <kopf> <liste>  prueft: gleicher Kopf (Commit), jede Datei mit gleicher SHA-256, keine fehlt,
#                                                    keine zu viel, jedes Spiel der Arkade-Liste mit arkade.json und spiel.pck
#   arkade_fertig.py selbsttest                      Gegenproben (Byte geaendert, Datei zu viel/fehlt, Spiel fehlt, anderer Kopf)
# Ausgang 0 = in Ordnung, 1 = Fehler (Zeilen "FEHLER: ...").
import hashlib, os, re, shutil, sys, tempfile

SUMMEN, KOPF, PAKETE = "SHA256SUMMEN", "KOPF", "pakete"


def _dateien(ordner):
    basis = os.path.join(ordner, PAKETE)
    out = []
    for wurzel, _, namen in os.walk(basis):
        for n in namen:
            out.append(os.path.relpath(os.path.join(wurzel, n), ordner).replace(os.sep, "/"))
    return sorted(out)


def _sha(pfad):
    h = hashlib.sha256()
    with open(pfad, "rb") as f:
        for stueck in iter(lambda: f.read(1 << 20), b""):
            h.update(stueck)
    return h.hexdigest()


def kennungen(liste):
    with open(liste, encoding="utf-8") as f:
        return re.findall(r'new\("(arkade_[a-z0-9_]+)"', f.read())


def summen(ordner, kopf):
    dateien = _dateien(ordner)
    if not dateien:
        print("FEHLER: keine Dateien unter " + os.path.join(ordner, PAKETE))
        return 1
    with open(os.path.join(ordner, SUMMEN), "w", encoding="utf-8", newline="\n") as f:
        for d in dateien:
            f.write("%s  %s\n" % (_sha(os.path.join(ordner, d)), d))
    with open(os.path.join(ordner, KOPF), "w", encoding="utf-8", newline="\n") as f:
        f.write(kopf.strip() + "\n")
    print("Arkade-Pakete: %d Dateien, SHA-256 in %s, Kopf %s" % (len(dateien), SUMMEN, kopf.strip()[:12]))
    return 0


def fehler(ordner, kopf, spiele):
    """Liste der Funde (leer = in Ordnung)."""
    funde = []
    for n in (SUMMEN, KOPF):
        if not os.path.isfile(os.path.join(ordner, n)):
            return ["%s fehlt in %s" % (n, ordner)]
    with open(os.path.join(ordner, KOPF), encoding="utf-8") as f:
        ist_kopf = f.read().strip()
    if ist_kopf != kopf.strip():
        funde.append("Pakete gebaut auf Kopf %s, dieser Bau ist %s" % (ist_kopf[:12], kopf.strip()[:12]))
    soll = {}
    with open(os.path.join(ordner, SUMMEN), encoding="utf-8") as f:
        for z in f.read().splitlines():
            m = re.fullmatch(r"([0-9a-f]{64})  (\S.*)", z)
            if not m:
                funde.append("Zeile in %s unlesbar: %r" % (SUMMEN, z[:80]))
                continue
            soll[m.group(2)] = m.group(1)
    ist = _dateien(ordner)
    for d in sorted(set(soll) - set(ist)):
        funde.append("Datei fehlt: " + d)
    for d in sorted(set(ist) - set(soll)):
        funde.append("Datei zu viel (ohne Pruefsumme): " + d)
    for d in sorted(set(soll) & set(ist)):
        if _sha(os.path.join(ordner, d)) != soll[d]:
            funde.append("SHA-256 anders: " + d)
    for k in spiele:
        for n in ("arkade.json", "spiel.pck"):
            if "%s/%s/%s" % (PAKETE, k, n) not in soll:
                funde.append("Spiel %s ohne %s" % (k, n))
    if not spiele:
        funde.append("keine Spiele in der Arkade-Liste")
    return funde


def pruefen(ordner, kopf, liste):
    spiele = kennungen(liste)
    funde = fehler(ordner, kopf, spiele)
    for z in funde:
        print("FEHLER: Arkade-Pakete aus dem Artefakt: " + z)
    if not funde:
        print("Arkade-Pakete geprueft: %d Spiele, %d Dateien, SHA-256 gleich, Kopf %s" % (len(spiele), len(_dateien(ordner)), kopf.strip()[:12]))
    return 1 if funde else 0


def selbsttest():
    spiele = ["arkade_a", "arkade_b"]
    falsch = 0
    with tempfile.TemporaryDirectory() as t:
        def neu():
            o = os.path.join(t, "o")
            shutil.rmtree(o, ignore_errors=True)
            for k in spiele:
                os.makedirs(os.path.join(o, PAKETE, k))
                for n, inhalt in (("arkade.json", b"{}"), ("spiel.pck", b"P" * 5000 + k.encode())):
                    with open(os.path.join(o, PAKETE, k, n), "wb") as f:
                        f.write(inhalt)
            summen(o, "abc123")
            return o

        def fall(name, aendern, soll_rot):
            nonlocal falsch
            o = neu()
            kopf = aendern(o) or "abc123"
            rot = bool(fehler(o, kopf, spiele))
            ok = rot == soll_rot
            falsch += not ok
            print("Selbsttest arkade_fertig: %-34s %s %s" % (name, "rot" if rot else "gruen", "ok" if ok else "FEHLER"))

        def byte(o):
            with open(os.path.join(o, PAKETE, "arkade_a", "spiel.pck"), "r+b") as f:
                f.seek(4096)
                f.write(b"Z")

        def zu_viel(o):
            with open(os.path.join(o, PAKETE, "arkade_a", "fremd.txt"), "w") as f:
                f.write("x")

        fall("in Ordnung", lambda o: None, False)
        fall("ein Byte geaendert", byte, True)
        fall("Datei zu viel", zu_viel, True)
        fall("Datei fehlt", lambda o: os.remove(os.path.join(o, PAKETE, "arkade_b", "arkade.json")), True)
        fall("Spiel fehlt (Liste groesser)", lambda o: spiele.append("arkade_c") and None, True)
        spiele.remove("arkade_c")
        fall("anderer Kopf", lambda o: "def456", True)
        fall("Pruefsummen fehlen", lambda o: os.remove(os.path.join(o, SUMMEN)), True)
    print("Selbsttest arkade_fertig: " + ("FEHLER" if falsch else "alle 7 Faelle richtig"))
    return 1 if falsch else 0


if __name__ == "__main__":
    a = sys.argv[1:]
    if a[:1] == ["summen"] and len(a) == 3:
        sys.exit(summen(a[1], a[2]))
    if a[:1] == ["pruefen"] and len(a) == 4:
        sys.exit(pruefen(a[1], a[2], a[3]))
    if a == ["selbsttest"]:
        sys.exit(selbsttest())
    print(__doc__ or "Aufruf: summen|pruefen|selbsttest")
    sys.exit(2)
