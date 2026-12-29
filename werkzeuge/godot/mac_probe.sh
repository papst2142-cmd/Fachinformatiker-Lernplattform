#!/bin/bash
# Phase 1 Welle 2 (Weisung GP-58): Probe des Godot-Teils am Mac ohne echten Rechner (CI-Beleg bis zu Nicos MacBook-Test).
# Startet das Programm im Spiel.app wie die App (-- --austausch <ordner>):
#   1) zwei Runden kopflos (Stadt laden, nach 5 s "Zurueck", rueckgabe.json und ende.txt je Runde, Release-Export);
#   2) ohne "kopflos": eine Runde mit Fenster und Grafikweg-Messung (Godot startet sich fuer die Messung selbst neu, die
#      Runde endet erst mit ende.txt), danach eine zweite Runde mit Fenster ohne Messung (Plan "Spielen"). Wie die App
#      (GodotStart.Runde, Waechter GP-36 Punkt 4): kommt eine Messung 20 s lang nicht weiter, beendet die Probe den Godot-Teil,
#      schreibt den Grund nach waechter.txt und startet ihn genau einmal neu (Lauf 48291073166: OpenGL im Intel-Mac der CI ist
#      ein Software-Renderer und blieb in der Messung stehen).
# Gruen nur, wenn alles da ist; sonst die letzten Zeilen jeder Ausgabe zeigen.
#   mac_probe.sh <Spiel.app oder Lernplattform.app> <ausgabeordner> [kopflos]
set -uo pipefail
APP=$1; AUS=$2; NUR_KOPFLOS=${3:-}
mkdir -p "$AUS"; AUS=$(cd "$AUS" && pwd)
# Mac-Fix A 1.68.1: das Programm nennt Info.plist (CFBundleExecutable); im installierten Buendel liegen in Contents/MacOS auch
# Dateien von Velopack (UpdateMac, sq.version), "die erste Datei" waere dort nicht sicher das Programm
PROG="$APP/Contents/MacOS/$(/usr/libexec/PlistBuddy -c "Print :CFBundleExecutable" "$APP/Contents/Info.plist" 2>/dev/null)"
test -x "$PROG" || { echo "FEHLER: Programm im Buendel fehlt: $APP"; exit 1; }
echo "Programm: $PROG ($(lipo -info "$PROG" 2>/dev/null | sed 's/.*: //'), Rechner $(uname -m))"
A="$AUS/austausch/godot"; rm -rf "$AUS/austausch"; mkdir -p "$A"
printf '{"format":1,"stufe":"niedrig","datum":"2026-12-08","geraet":"PC","app_version":"ci"}' > "$A/uebergabe.json"
fehler=0

warte_ende() { # $1 Sekunden hoechstens; Rueckgabe 0 ende.txt da, 2 Haenger (waechter.txt da, kein Godot-Teil mehr), 1 sonst
  # wie GodotProzess.Starten und GodotStart.Runde: Godot startet sich fuer die Messung selbst neu (am Mac ueber das System,
  # nicht als Kind dieser Probe); die Runde gilt erst als beendet, wenn 20 s lang kein Godot-Teil mehr laeuft. Den Haenger
  # meldet der Waechter-Faden im Godot-Teil selbst (waechter.txt, beendet sich) oder dieser Blick (wie der Waechter der App).
  # Programmpfad ueber die Umgebung, nicht als Argument (sonst faende pgrep -f diesen Python-Prozess selbst)
  PROBE_PROG="$PROG" python3 -I - "$A" "$1" <<'PY'
import json, os, subprocess, sys, time
a, grenze, prog = sys.argv[1], float(sys.argv[2]), os.environ["PROBE_PROG"]
namen = {"opengl": "OpenGL", "vulkan": "Vulkan"}
waechter = os.path.join(a, "waechter.txt")
def lesen(p):
    try:
        return open(p).read().strip()
    except OSError:
        return None
def grund_fuer(m):
    return "Haenger: %s kam waehrend der Messung 20 s lang nicht weiter (Waechter der App)" % namen.get(m, m)
start = time.monotonic(); messung, zaehler, seit, lebt_zuletzt = "", None, start, start
while time.monotonic() - start < grenze:
    if os.path.exists(os.path.join(a, "ende.txt")):
        sys.exit(0)
    jetzt = time.monotonic()
    if subprocess.run(["pgrep", "-f", prog], capture_output=True).returncode == 0:
        lebt_zuletzt = jetzt
    elif jetzt - lebt_zuletzt >= 20:
        print("Kein Godot-Teil mehr seit 20 s, waechter.txt " + ("da: " + open(waechter).read() if os.path.exists(waechter) else "fehlt"))
        sys.exit(2 if os.path.exists(waechter) else 1)
    try:
        g = json.load(open(os.path.join(a, "grafikweg.json")))
    except (OSError, ValueError):
        g = {}
    try:
        z = open(os.path.join(a, "lebt.txt")).read().strip()
    except OSError:
        z = None
    if not (g.get("mess_beginn") and g.get("laeuft")):
        messung, zaehler, seit = "", z, jetzt
    elif g["laeuft"] != messung or z != zaehler:
        messung, zaehler, seit = g["laeuft"], z, jetzt
    elif jetzt - seit >= 20 and lesen(waechter) != grund_fuer(messung):
        # L-80 G8: eine waechter.txt eines frueheren Haengers (anderer Weg) zaehlt nicht fuer diese Messung
        grund = grund_fuer(messung)
        open(waechter, "w").write(grund)
        print("WAECHTER (Probe): " + grund)
        subprocess.run(["pkill", "-9", "-f", prog])
        sys.exit(2)
    time.sleep(0.25)
sys.exit(1)
PY
}

# L-80 G8: Godot startet sich am Mac fuer die Messung ueber das System neu; die Ausgabe dieser Prozesse steht nicht in
# <runde>.log, nur in Godots eigenen Protokollen (user://logs, je Prozess eine Datei). Je Runde vorher leeren, danach ins
# Artefakt kopieren und die wichtigen Zeilen jedes Prozesses ins Job-Protokoll schreiben (bei Rot die letzten Zeilen).
GLOGS="$HOME/Library/Application Support/Godot/app_userdata/Fachinformatiker Lernplattform Spiel/logs"
godot_protokolle() { # $1 Name, $2 rot|gruen
  local f n=0
  mkdir -p "$AUS/$1_godotlogs"
  for f in "$GLOGS"/*.log; do
    [ -f "$f" ] || continue
    n=$((n + 1)); cp "$f" "$AUS/$1_godotlogs/"
    echo "== Godot-Protokoll $1 $(basename "$f")"
    if [ "$2" = rot ]; then
      grep -aE "GRAFIKWEG|UEBERNAHME|LADEFOLGE|ERROR|Vulkan|OpenGL" "$f" | cut -c1-300 | head -30
      echo "-- letzte Zeilen:"; tail -25 "$f" | cut -c1-300
    else
      grep -aE "GRAFIKWEG plan|GRAFIKWEG waechter |UEBERNAHME" "$f" | cut -c1-300 | head -8
    fi
    # Weisung GU-14 Punkt 3: Dauer je Vorwaerm-Bild auch bei Gruen im Protokoll (Abstand zweier Zeilen = ein Bild; die
    # Artefakte sind aus dem Container nicht lesbar)
    grep -aE "GPBERICHT vorwaermen|waechter_blick" "$f" | cut -c1-200 | head -30
  done
  echo "Godot-Protokolle $1: $n (Ordner $1_godotlogs im Artefakt)"
}

# A 1.66.2 (Weisung GU-39 Frage 2 = a): wie GodotStart.Runde und GodotProzess.Starten. Stirbt der Godot-Teil beim Start,
# bevor er etwas in den Austausch-Ordner schreibt (Intel-Mac der CI: Vulkan/MoltenVK bricht beim Anlegen der Grafik ab),
# schreibt die Probe startweg.txt (OpenGL, App-Version "ci") und startet ihn genau einmal mit OpenGL neu; danach jeder
# Start mit den OpenGL-Argumenten (Startweg.OpenGlArgumente). Steht der Startweg schon, kein zweiter Neustart.
schnappschuss() { # Dateien des Austausch-Ordners mit Zeit und Groesse, ohne die der App (uebergabe.json, startweg.txt)
  python3 -I - "$A" <<'PY'
import os, sys
a = sys.argv[1]
for w, _, ds in sorted(os.walk(a)):
    for d in sorted(ds):
        p = os.path.join(w, d); n = os.path.relpath(p, a)
        if n in ("uebergabe.json", "startweg.txt"):
            continue
        st = os.stat(p); print(n, st.st_mtime_ns, st.st_size)
PY
}
startweg_args() { # Argumente aus startweg.txt (leer ohne gueltigen Startweg)
  python3 -I - "$A" <<'PY'
import json, os, sys
try:
    s = json.load(open(os.path.join(sys.argv[1], "startweg.txt")))
except (OSError, ValueError):
    sys.exit(0)
if s.get("format") == 1 and s.get("weg") == "opengl" and s.get("app_version") == "ci":
    print("--rendering-method gl_compatibility")
PY
}
absturz_weg() { # wie Startweg.AbsturzWeg: offene Messung, sonst gewaehlter Weg, sonst vulkan
  python3 -I - "$A" <<'PY'
import json, os, sys
try:
    g = json.load(open(os.path.join(sys.argv[1], "grafikweg.json")))
except (OSError, ValueError):
    g = {}
print(g.get("laeuft") or g.get("weg") or "vulkan")
PY
}

runde() { # $1 Name, $2 kopflos|fenster
  rm -f "$A/ende.txt" "$A/rueckgabe.json" "$A/waechter.txt" "$A/lebt.txt"
  rm -f "$GLOGS"/*.log
  local s=$SECONDS log="$AUS/$1.log" zusatz=(--headless) rc vorher sw
  [ "$2" = fenster ] && zusatz=(--resolution 1280x720)
  # shellcheck disable=SC2207
  sw=($(startweg_args))
  vorher=$(schnappschuss)
  ("$PROG" "${zusatz[@]}" ${sw[@]+"${sw[@]}"} -- --austausch "$A" --ende-nach 5 >> "$log" 2>&1 &)
  warte_ende 360; rc=$?
  if [ "$rc" = 1 ] && [ ! -f "$A/ende.txt" ] && [ ${#sw[@]} = 0 ] && [ "$(schnappschuss)" = "$vorher" ] && [ "$(absturz_weg)" != opengl ]; then
    weg=$(absturz_weg)
    printf '{"format":1,"weg":"opengl","app_version":"ci","grund":"Absturz: der Godot-Teil endete mit %s beim Start ohne Rueckmeldung (die App startete ihn einmal mit OpenGL neu)"}' \
      "$([ "$weg" = vulkan ] && echo Vulkan || echo OpenGL)" > "$A/startweg.txt"
    echo "STARTWEG $1: Godot-Teil starb beim Start mit $weg, ohne etwas zu schreiben -> genau ein Neustart mit OpenGL" | tee -a "$log"
    pkill -9 -f "$PROG" || true; sleep 3
    # shellcheck disable=SC2207
    sw=($(startweg_args))
    ("$PROG" "${zusatz[@]}" "${sw[@]}" -- --austausch "$A" --ende-nach 5 >> "$log" 2>&1 &)
    warte_ende 360; rc=$?
  fi
  if [ "$rc" = 2 ]; then
    # wie GodotStart.Runde: nach einem Haenger genau einmal neu starten
    pkill -9 -f "$PROG" || true; sleep 3
    echo "$1: Neustart nach Waechter" >> "$log"
    ("$PROG" "${zusatz[@]}" ${sw[@]+"${sw[@]}"} -- --austausch "$A" --ende-nach 5 >> "$log" 2>&1 &)
    warte_ende 360; rc=$?
  fi
  if [ "$rc" = 0 ]; then ok=da; else ok=FEHLT; fi
  sleep 3; pkill -f "$PROG" || true
  [ -f "$A/waechter.txt" ] && echo "$1: waechter.txt: $(cat "$A/waechter.txt")"
  echo "$1 ($2): $((SECONDS - s)) s, ende.txt $ok"
  grep -hE "GRAFIKWEG|Stadt gerechnet|^BAU |STADT_FEHLER|ERROR|plan=" "$log" | cut -c1-300 | head -20
  if [ "$ok" != da ] || ! grep -q "^BAU release " "$log" || [ ! -f "$A/rueckgabe.json" ]; then
    echo "FEHLER: Runde $1 unvollstaendig"; tail -40 "$log"; fehler=1
    echo "== grafikweg.json nach $1"; cat "$A/grafikweg.json" 2>/dev/null; echo
    godot_protokolle "$1" rot
  else
    cat "$A/rueckgabe.json"; echo
    godot_protokolle "$1" gruen
  fi
}

# A 1.66.2 (Weisung GU-37, Godot 4.8): Lauf 105 Intel-Mac, die Runden mit Fenster endeten direkt nach dem Banner ohne
# jede Zeile. Nur bei Rot: Absturzbericht des Systems und je Grafiktreiber ein kurzer Start mit --verbose zeigen (aendert
# nichts am Urteil, nur mehr Belege im Job-Protokoll). Lauf 106: "metal" gibt es im x86_64-Bau von 4.8 nicht (Godot nimmt
# dort selbst Vulkan); mit Vulkan blieb der Start nach "SDL: Init OK!" stehen, ohne --verbose endete er mit Absturzbericht.
mac_diagnose() {
  local d f t rc pid
  echo "== Diagnose (nur bei Rot): Absturzberichte des Systems (*Spiel*.ips)"; ls -la "$HOME/Library/Logs/DiagnosticReports" 2>/dev/null | tail -n 8
  for d in "$HOME/Library/Logs/DiagnosticReports" /Library/Logs/DiagnosticReports; do
    while IFS= read -r f; do
      [ -n "$f" ] || continue
      echo "-- $f"; cp "$f" "$AUS/" 2>/dev/null || true
      python3 -I - "$f" <<'PY' || true
import json, sys
t = open(sys.argv[1], errors="replace").read()
kopf, _, rest = t.partition("\n")
try:
    b = json.loads(rest)
except ValueError:
    print(t[:3000]); sys.exit(0)
print("Ausnahme:", json.dumps(b.get("exception")), "| Ende:", json.dumps(b.get("termination", {}).get("indicator")))
bilder = b.get("usedImages", [])
fa = b.get("faultingThread", 0)
for n, th in enumerate(b.get("threads", [])):
    if n != fa and not th.get("triggered"):
        continue
    print("Faden", n, th.get("name", ""), th.get("queue", ""))
    for fr in th.get("frames", [])[:30]:
        i = fr.get("imageIndex", -1)
        bild = bilder[i].get("name", "?") if 0 <= i < len(bilder) else "?"
        print("  ", bild, fr.get("symbol", "?"), "+", fr.get("symbolLocation", fr.get("imageOffset", "")))
PY
    done < <(ls -t "$d" 2>/dev/null | grep -E 'Spiel.*\.ips$' | head -n 2 | sed "s|^|$d/|")
  done
  # Lauf 108: Absturz in MoltenVK 1.4.2 bei Metal newArgumentEncoderWithArguments (Apple Paravirtual device im Intel-Mac
  # der CI); vulkan_ohne_ab prueft dieselbe Runde mit MVK_CONFIG_USE_METAL_ARGUMENT_BUFFERS=0 (nur dieser Probestart)
  for t in vulkan vulkan_ohne_ab opengl3; do
    local D="$AUS/diagnose_$t" treiber=${t%%_*} ab=1; rm -rf "$D"; mkdir -p "$D"
    [ "$t" = vulkan_ohne_ab ] && ab=0
    cp "$A/uebergabe.json" "$D/"
    MVK_CONFIG_USE_METAL_ARGUMENT_BUFFERS=$ab "$PROG" --resolution 1280x720 --rendering-driver "$treiber" --verbose -- --austausch "$D" --ende-nach 3 > "$AUS/diagnose_$t.log" 2>&1 &
    pid=$!; rc=laeuft
    for _ in $(seq 1 40); do sleep 1; kill -0 "$pid" 2>/dev/null || { wait "$pid"; rc=$?; break; }; done
    if [ "$rc" = laeuft ]; then
      # haengt: Stapel aller Faeden ansehen (sample gehoert zu macOS), dann beenden
      sample "$pid" 3 -file "$AUS/diagnose_${t}_sample.txt" > /dev/null 2>&1 || true
      kill -9 "$pid" 2>/dev/null; rc="nach 40 s noch da (beendet)"
      echo "-- Stapel des haengenden Prozesses (sample, Hauptfaden):"
      grep -aE "Thread_|^ *[+!:| ]*[0-9]+ " "$AUS/diagnose_${t}_sample.txt" 2>/dev/null | head -n 60 | cut -c1-200
    fi
    pkill -9 -f "$PROG" 2>/dev/null || true
    echo "== Diagnose Treiber $t: Ende $rc, $(wc -l < "$AUS/diagnose_$t.log") Zeilen"
    grep -aiE "MoltenVK version|Vulkan API|OpenGL API|Using Device|driver|ERROR|crash|signal|GRAFIKWEG plan|switching" "$AUS/diagnose_$t.log" | head -n 25 | cut -c1-240
    echo "-- letzte Zeilen:"; tail -n 12 "$AUS/diagnose_$t.log" | cut -c1-240
  done
}

runde runde1 kopflos
runde runde2 kopflos
if [ "$NUR_KOPFLOS" != kopflos ]; then
  # erste Runde mit Fenster misst den Grafikweg (gespeicherte Wahl von Godot vorher loeschen, wie beim ersten Start)
  rm -f "$HOME/Library/Application Support/Godot/app_userdata/Fachinformatiker Lernplattform Spiel/renderer.cfg" "$A/grafikweg.json" "$A/startweg.txt"
  runde fenster1 fenster
  runde fenster2 fenster
  [ "$fehler" = 0 ] || mac_diagnose
  echo "== grafikweg.json"; cat "$A/grafikweg.json" 2>/dev/null; echo
  python3 -I - "$A" "$AUS" <<'PY' || fehler=1
import json, os, sys
a, aus = sys.argv[1], sys.argv[2]
g = json.load(open(os.path.join(a, "grafikweg.json")))
r2 = open(os.path.join(aus, "fenster2.log"), errors="replace").read()
ok = g["weg"] in ("opengl", "vulkan") and g["laeuft"] == "" and g["opengl"] is not None and g["vulkan"] is not None \
    and "plan=Spielen" in r2 and "plan=Messen" not in r2
print(f"Weg {g['weg']}, OpenGL {g['opengl']}, Vulkan {g['vulkan']}; Runde 2 ohne Messung: {'plan=Spielen' in r2}")
# GU-39 Frage 2a: welcher Grafikweg am Ende lief und ob die Probe den Start mit OpenGL erzwang
try:
    sw = json.load(open(os.path.join(a, "startweg.txt")))
except (OSError, ValueError):
    sw = None
print("Grafikweg am Ende: " + {"opengl": "OpenGL", "vulkan": "Vulkan"}.get(g["weg"], g["weg"])
      + ("; Start mit OpenGL erzwungen: " + sw.get("grund", "") if sw else "; ohne erzwungenen Startweg"))
print("MESSUNG: " + ("gruen" if ok else "rot"))
sys.exit(0 if ok else 1)
PY
fi
echo "ERGEBNIS: $([ "$fehler" = 0 ] && echo gruen || echo rot)"
exit "$fehler"
