#!/bin/bash
# Weisung EE-W15 Antwort 4: Beleg, dass Arkade-Start und -Rueckkehr die Lernstand-Datei nicht schreiben.
# Weg wie aus der App (Optionen > "Arkade"): Datenordner mit einem echten Lernstand (lernplattform.db), Uebergabe mit lern_probe und
# arkade im Austausch <Datenordner>/godot/, Godot startet die Hauptszene mit --austausch (wie GodotStart der App), die Arkade-Liste
# oeffnet, das Spiel startet wie der Knopf "Spielen", laeuft einige Sekunden, kommt zur Liste zurueck, "Zurueck" fuehrt in die App
# (Ende-Datei, Programmende). Vorher und nachher: Pruefsumme (SHA-256), Groesse und Aenderungszeit (ns) jeder Datei im Datenordner
# ausser dem Austausch godot/ (den schreibt der Godot-Teil immer: Lebt, Ende, Startprotokoll) und den zwei Messdateien des Lernteils
# (seit A 1.69.1, EE-W62j F1 a). Jede Abweichung, jede neue und jede
# fehlende Datei ist rot. Seit EE-W22 Antwort 3 zeigt die Mess-Probe der App keine Arkade; diese Probe schaltet sie mit
# --arkade-in-mess-probe (nur CI, ArkadeListe.ProbeSchalter) wieder ein, damit der Beleg denselben Weg behaelt. Gegenprobe (--gegenprobe): nach dem Lauf schreibt das Skript selbst eine Zeile in den Lernstand; dann
# MUSS die Pruefung rot sein, sonst ist sie blind.
#   arkade_lernstand.sh <godot> <projekt|export> <pakete> <kennung> [--gegenprobe]
#   <projekt|export> = Ordner mit project.godot (Editor-Lauf) oder ausfuehrbarer Export; <pakete> = Ausgabe von arkade_pakete.sh
set -euo pipefail
GODOT=$1; ZIEL=$2; PAKETE=$3; KENNUNG=$4; GEGEN=${5:-}
HIER=$(cd "$(dirname "$0")" && pwd)
WURZEL=$(cd "$HIER/../.." && pwd)
D=$(mktemp -d)
trap 'rm -rf "$D"' EXIT
mkdir -p "$D/daten/godot"
# echter Lernstand mit Antworten (Testdaten des Repos, nur als Kopie), samt einer Sicherung daneben wie im Datenordner der App
cp "$WURZEL/tests/Vergleich/testdaten.db" "$D/daten/lernplattform.db"
printf '{"darstellung":"hell"}\n' > "$D/daten/einstellungen.json"
printf '{"format":1,"stufe":"mittel","datum":"2026-12-25","geraet":"PC","app_version":"1.67.7","lern_probe":"hell|blau|weiss","arkade":true}\n' \
  > "$D/daten/godot/uebergabe.json"

# A 1.69.1 (Weisung EE-W62j F1 a): ausgenommen sind genau die zwei Messdateien des Lernteils (wie in der alten App im Datenordner,
# kein Lernstand); ihre Namen kommen aus den Konstanten DateiName von ScrollBildZeiten und SeitenwechselZeiten, alles andere bleibt streng
MESS=($(sed -nE 's/.*const string DateiName = "([^"]+)".*/\1/p' "$WURZEL/src/Lernplattform.Core/Diagnose/ScrollBildZeiten.cs" \
  "$WURZEL/src/Lernplattform.Core/Diagnose/SeitenwechselZeiten.cs"))
[ "${#MESS[@]}" = 2 ] || { echo "FEHLER: Namen der Messdateien nicht gefunden (${MESS[*]:-keine})"; exit 1; }
echo "Ausgenommen (Messdateien des Lernteils): ${MESS[*]}"
stand() {
  (cd "$D/daten" && find . -path ./godot -prune -o -type f -printf '%P\n' | LC_ALL=C sort | while read -r f; do
    if [ "$f" = "${MESS[0]}" ] || [ "$f" = "${MESS[1]}" ]; then continue; fi
    printf '%s %s %s %s\n' "$(sha256sum "$f" | cut -d' ' -f1)" "$(stat -c %s "$f")" "$(stat -c %.9Y "$f")" "$f"
  done)
}
stand > "$D/vorher.txt"

if [ -f "$ZIEL/project.godot" ]; then
  AUFRUF=("$GODOT" --path "$ZIEL")
else
  AUFRUF=("$ZIEL")
fi
set +e
LERNPLATTFORM_DATEN="$D/daten" LERNPLATTFORM_TON=aus timeout 300 "${AUFRUF[@]}" --rendering-driver opengl3 -- \
  --austausch "$D/daten/godot" --arkade-pakete "$PAKETE" --arkade-start "$KENNUNG" --arkade-sekunden 5 --arkade-zurueck --arkade-in-mess-probe \
  > "$D/godot.log" 2>&1
RC=$?
set -e
grep -E "LERNPROBE (arkade|seite=|FEHLER)|ARKADE $KENNUNG (start|ende)" "$D/godot.log" | head -40 || true

FEHLER=0
[ "$RC" = 0 ] || { echo "FEHLER: Godot endete mit $RC (124 = Zeitgrenze 300 s)"; tail -20 "$D/godot.log"; FEHLER=1; }
for muss in "LERNPROBE arkade karte=ja mess_probe=ja" "LERNPROBE seite=arkade" "LERNPROBE arkade paket=Bereit kennung=$KENNUNG" "LERNPROBE arkade laeuft=$KENNUNG" \
            "LERNPROBE arkade ende=$KENNUNG seite=arkade" "LERNPROBE arkade zurueck_zur_app"; do
  grep -qF "$muss" "$D/godot.log" || { echo "FEHLER: Zeile fehlt: $muss"; FEHLER=1; }
done
grep -q "LERNPROBE FEHLER" "$D/godot.log" && { echo "FEHLER: Probe meldet FEHLER"; FEHLER=1; }
[ -f "$D/daten/godot/ende.txt" ] || { echo "FEHLER: keine Ende-Datei fuer die App"; FEHLER=1; }

if [ "$GEGEN" = "--gegenprobe" ]; then
  python3 -I -c "import sqlite3,sys; c=sqlite3.connect(sys.argv[1]); c.execute('create table if not exists gegenprobe(x)'); c.execute('insert into gegenprobe values(1)'); c.commit(); c.close()" "$D/daten/lernplattform.db"
fi
stand > "$D/nachher.txt"
echo "Datenordner ohne godot/ und Messdateien: $(wc -l < "$D/vorher.txt") Dateien vorher, $(wc -l < "$D/nachher.txt") nachher"
cat "$D/nachher.txt"
if ! diff "$D/vorher.txt" "$D/nachher.txt"; then
  echo "LERNSTAND GESCHRIEBEN: Datenordner hat sich geaendert (siehe diff)"
  ROT=1
else
  echo "LERNSTAND UNBERUEHRT: alle Dateien bytegleich, gleiche Groesse und Aenderungszeit"
  ROT=0
fi
if [ "$GEGEN" = "--gegenprobe" ]; then
  [ "$ROT" = 1 ] && { echo "GEGENPROBE OK: Schreiben wird erkannt"; exit $FEHLER; }
  echo "FEHLER: Gegenprobe nicht erkannt (Pruefung blind)"; exit 1
fi
[ "$ROT" = 0 ] && [ "$FEHLER" = 0 ] || exit 1
echo "ARKADE LERNSTAND OK"
