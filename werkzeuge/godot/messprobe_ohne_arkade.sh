#!/bin/bash
# Weisung EE-W22 Antwort 3 (Nico 25.12.2026 23:57 "Ich moechte das nicht in den Optionen suchen"): die Mess-Probe der App
# (Optionen > "Probe: Lernen in Godot (Messung)") startet den Godot-Startbildschirm OHNE Arkade-Karte, auch wenn die Uebergabe
# noch "arkade":true traegt (alter Weg EE-W14). Weg wie aus der App: Uebergabe mit lern_probe im Austausch <Datenordner>/godot/,
# Godot startet die Hauptszene mit --austausch. Gewartet wird auf die Zeile "LERNPROBE bereit seite=start" (Startbildschirm steht,
# wartet auf Nicos Tippen), dann endet der Lauf. Gruen nur mit: "LERNPROBE arkade karte=nein mess_probe=ja", genau 2 Karten im
# Startbildschirm, keine Arkade-Seite, kein "LERNPROBE FEHLER".
# Gegenprobe (--gegenprobe): derselbe Lauf mit dem CI-Schalter --arkade-in-mess-probe (Karte wieder da); dann MUSS die Pruefung rot
# sein (Zeile GEGENPROBE OK), sonst ist sie blind.
#   messprobe_ohne_arkade.sh <godot> <projekt|export> [--gegenprobe]
set -euo pipefail
GODOT=$1; ZIEL=$2; GEGEN=${3:-}
D=$(mktemp -d)
trap 'rm -rf "$D"' EXIT
mkdir -p "$D/daten/godot"
printf '{"darstellung":"hell"}\n' > "$D/daten/einstellungen.json"
printf '{"format":1,"stufe":"mittel","datum":"2026-12-26","geraet":"PC","app_version":"1.67.9","lern_probe":"hell|blau|weiss","arkade":true}\n' \
  > "$D/daten/godot/uebergabe.json"
if [ -f "$ZIEL/project.godot" ]; then
  AUFRUF=("$GODOT" --path "$ZIEL")
else
  AUFRUF=("$ZIEL")
fi
ZUSATZ=()
[ "$GEGEN" = "--gegenprobe" ] && ZUSATZ=(--arkade-in-mess-probe)
LERNPLATTFORM_DATEN="$D/daten" LERNPLATTFORM_TON=aus "${AUFRUF[@]}" --rendering-driver opengl3 -- \
  --austausch "$D/daten/godot" "${ZUSATZ[@]}" > "$D/godot.log" 2>&1 &
PID=$!
BEREIT=0
for _ in $(seq 1 300); do
  if grep -q "LERNPROBE bereit seite=start" "$D/godot.log"; then BEREIT=1; break; fi
  kill -0 "$PID" 2>/dev/null || break
  sleep 1
done
kill "$PID" 2>/dev/null || true
for _ in $(seq 1 20); do kill -0 "$PID" 2>/dev/null || break; sleep 0.5; done
kill -9 "$PID" 2>/dev/null || true
wait "$PID" 2>/dev/null || true
grep -E "LERNPROBE (arkade|karten|bereit|seite=|FEHLER)" "$D/godot.log" | cut -c1-200 | head -20 || true

FEHLER=0
[ "$BEREIT" = 1 ] || { echo "FEHLER: Startbildschirm nicht bereit (300 s)"; tail -20 "$D/godot.log"; FEHLER=1; }
grep -qF "LERNPROBE arkade karte=nein mess_probe=ja" "$D/godot.log" || { echo "FEHLER: Zeile fehlt: LERNPROBE arkade karte=nein mess_probe=ja"; FEHLER=1; }
grep -qF "LERNPROBE karten start gleich (2 Karten)" "$D/godot.log" || { echo "FEHLER: Startbildschirm hat nicht genau 2 Karten (Lernen, Spielen)"; FEHLER=1; }
grep -qF "LERNPROBE seite=arkade" "$D/godot.log" && { echo "FEHLER: Arkade-Seite geoeffnet"; FEHLER=1; }
grep -q "LERNPROBE FEHLER" "$D/godot.log" && { echo "FEHLER: Probe meldet FEHLER"; FEHLER=1; }

if [ "$GEGEN" = "--gegenprobe" ]; then
  if [ "$FEHLER" = 1 ]; then echo "GEGENPROBE OK: mit Arkade-Karte ist die Pruefung rot"; exit 0; fi
  echo "FEHLER: Gegenprobe gruen, die Pruefung ist blind"; exit 1
fi
[ "$FEHLER" = 0 ] && echo "MESSPROBE OHNE ARKADE OK"
exit "$FEHLER"
