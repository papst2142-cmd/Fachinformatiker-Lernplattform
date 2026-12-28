#!/bin/bash
# Meldung GU-122: hat die APK ein Symbol in der App-Liste? Godot 4.8 schreibt MAIN/LAUNCHER nicht an die Activity, sondern an ein
# activity-alias (gradle_export_util.cpp: "LAUNCHER and HOME categories should only go to the activity-alias"); aapt2 dump badging
# zeigt dafuer keine Zeile launchable-activity (Lauf 52290063187). Darum liest diese Pruefung das Manifest selbst: es muss ein
# activity oder activity-alias mit Aktion MAIN und Kategorie LAUNCHER geben, das nicht abgeschaltet ist (android:enabled=false).
#   apk_symbol.sh <apk>   (braucht ANDROID_HOME mit build-tools)
set -euo pipefail
bt="$(ls -d "$ANDROID_HOME"/build-tools/* | sort -V | tail -n 1)"
"$bt/aapt2" dump xmltree "$1" --file AndroidManifest.xml | python3 -I -c '
import re, sys
zeilen = sys.stdin.read().splitlines()
# Elemente mit Einrueckung sammeln: (tiefe, name, attribute-zeilen)
stapel, treffer = [], []
for z in zeilen:
    m = re.match(r"^(\s*)E: (\S+)", z)
    if m:
        tiefe = len(m.group(1))
        while stapel and stapel[-1][0] >= tiefe:
            stapel.pop()
        stapel.append([tiefe, m.group(2), []])
        continue
    a = re.match(r"^\s*A: (\S+)", z)
    if a and stapel:
        stapel[-1][2].append(z)
        if "android:name" in z and ("android.intent.category.LAUNCHER" in z or "android.intent.action.MAIN" in z):
            eltern = [e for e in stapel if e[1] in ("activity", "activity-alias")]
            if eltern:
                e = eltern[-1]
                treffer.append((id(e), e[1], "LAUNCHER" in z, any(re.search(r":enabled\([^)]*\)=false", x) for x in e[2]), e))
ok = {}
for k, art, launcher, aus, e in treffer:
    s = ok.setdefault(k, {"art": art, "main": False, "launcher": False, "aus": aus, "e": e})
    s["launcher"] |= launcher
    s["main"] |= not launcher
gut = [s for s in ok.values() if s["main"] and s["launcher"] and not s["aus"]]
for s in gut:
    name = next((re.sub(r".*=\"?([^\" ]+)\"?.*", r"\1", x) for x in s["e"][2] if "android:name" in x), "?")
    print("SYMBOL " + s["art"] + " " + name)
sys.exit(0 if gut else 1)
' || { echo "FEHLER: kein Symbol in der App-Liste (kein activity/activity-alias mit MAIN und LAUNCHER)"; exit 1; }
