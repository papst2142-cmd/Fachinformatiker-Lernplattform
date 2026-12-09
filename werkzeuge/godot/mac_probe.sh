#!/bin/bash
# Phase 1 Welle 2 (Weisung GP-58): Probe des Godot-Teils am Mac ohne echten Rechner (CI-Beleg bis zu Nicos MacBook-Test).
# Startet das Programm im Spiel.app wie die App (-- --austausch <ordner>):
#   1) zwei Runden kopflos (Stadt laden, nach 5 s "Zurueck", rueckgabe.json und ende.txt je Runde, Release-Export);
#   2) ohne "kopflos": eine Runde mit Fenster und Grafikweg-Messung (Godot startet sich fuer die Messung selbst neu, die
#      Runde endet erst mit ende.txt), danach eine zweite Runde mit Fenster ohne Messung (Plan "Spielen").
# Gruen nur, wenn alles da ist; sonst die letzten Zeilen jeder Ausgabe zeigen.
#   mac_probe.sh <Spiel.app> <ausgabeordner> [kopflos]
set -uo pipefail
APP=$1; AUS=$2; NUR_KOPFLOS=${3:-}
mkdir -p "$AUS"; AUS=$(cd "$AUS" && pwd)
PROG=$(find "$APP/Contents/MacOS" -maxdepth 1 -type f | head -n 1)
test -x "$PROG" || { echo "FEHLER: Programm im Buendel fehlt: $APP"; exit 1; }
echo "Programm: $PROG ($(lipo -info "$PROG" 2>/dev/null | sed 's/.*: //'), Rechner $(uname -m))"
A="$AUS/austausch/godot"; rm -rf "$AUS/austausch"; mkdir -p "$A"
printf '{"format":1,"stufe":"niedrig","datum":"2026-12-08","geraet":"PC","app_version":"ci"}' > "$A/uebergabe.json"
fehler=0

warte_ende() { # $1 Sekunden hoechstens
  local s=$SECONDS
  while [ ! -f "$A/ende.txt" ] && [ $((SECONDS - s)) -lt "$1" ]; do sleep 2; done
  [ -f "$A/ende.txt" ]
}

runde() { # $1 Name, $2 kopflos|fenster
  rm -f "$A/ende.txt" "$A/rueckgabe.json"
  local s=$SECONDS log="$AUS/$1.log" zusatz=(--headless)
  [ "$2" = fenster ] && zusatz=(--resolution 1280x720)
  ("$PROG" "${zusatz[@]}" -- --austausch "$A" --ende-nach 5 >> "$log" 2>&1 &)
  if warte_ende 360; then ok=da; else ok=FEHLT; fi
  sleep 3; pkill -f "$PROG" || true
  echo "$1 ($2): $((SECONDS - s)) s, ende.txt $ok"
  grep -hE "GRAFIKWEG|Stadt gerechnet|^BAU |STADT_FEHLER|ERROR|plan=" "$log" | cut -c1-300 | head -20
  if [ "$ok" != da ] || ! grep -q "^BAU release " "$log" || [ ! -f "$A/rueckgabe.json" ]; then
    echo "FEHLER: Runde $1 unvollstaendig"; tail -40 "$log"; fehler=1
  else
    cat "$A/rueckgabe.json"; echo
  fi
}

runde runde1 kopflos
runde runde2 kopflos
if [ "$NUR_KOPFLOS" != kopflos ]; then
  # erste Runde mit Fenster misst den Grafikweg (gespeicherte Wahl von Godot vorher loeschen, wie beim ersten Start)
  rm -f "$HOME/Library/Application Support/Godot/app_userdata/Fachinformatiker Lernplattform Spiel/renderer.cfg" "$A/grafikweg.json"
  runde fenster1 fenster
  runde fenster2 fenster
  echo "== grafikweg.json"; cat "$A/grafikweg.json" 2>/dev/null; echo
  python3 -I - "$A" "$AUS" <<'PY' || fehler=1
import json, os, sys
a, aus = sys.argv[1], sys.argv[2]
g = json.load(open(os.path.join(a, "grafikweg.json")))
r2 = open(os.path.join(aus, "fenster2.log"), errors="replace").read()
ok = g["weg"] in ("opengl", "vulkan") and g["laeuft"] == "" and g["opengl"] is not None and g["vulkan"] is not None \
    and "plan=Spielen" in r2 and "plan=Messen" not in r2
print(f"Weg {g['weg']}, OpenGL {g['opengl']}, Vulkan {g['vulkan']}; Runde 2 ohne Messung: {'plan=Spielen' in r2}")
print("MESSUNG: " + ("gruen" if ok else "rot"))
sys.exit(0 if ok else 1)
PY
fi
echo "ERGEBNIS: $([ "$fehler" = 0 ] && echo gruen || echo rot)"
exit "$fehler"
