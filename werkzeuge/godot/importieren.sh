#!/usr/bin/env bash
# Weisung GU-32 (Nico 19.12.2026, Absturz figuren Teil 3 in Lauf 1674): Godot-Import fuer die Schritte in godot_spiel.yml.
# Aufruf im Godot-Projektordner: importieren.sh <godot> [muster]   (muster = grep -E fuer die gezeigten Zeilen, Vorgabe ERROR|SHADER)
# Bis A 1.66.1 stand dort `timeout 1800 godot --import ... || true`: hing der Import (Lauf 1674 Teil 3, beide Versuche genau 1800 s),
# lief der Schritt gruen weiter, der Import blieb halb fertig, und die Figurpruefung stuerzte danach mit einer NullReferenceException
# ab (res://figuren/bewegungen.glb nicht geladen). Jetzt wie export.sh (Weisung L-80): Grenze 600 s ueber den Wachhund (ganzer
# Prozessbaum, Angaben und Faden-Stapel ins Protokoll), ein Haenger ist rot mit klarer Zeile; dazu die Pruefung, dass jede Zieldatei
# aller .import-Dateien da ist (ein unvollstaendiger Import ist rot, auch ohne Haenger). Nur strenger: keine Pruefung gelockert.
# Selbsttest: importieren.sh selbsttest (Gegenproben: fehlende Zieldatei rot, haengender Import rot).
set -uo pipefail
HIER=$(cd "$(dirname "$0")" && pwd)
WURZEL=$(cd "$HIER/../.." && pwd)
GRENZE=${GODOT_IMPORT_GRENZE_FUER_TESTS:-600}

# Alle Zieldateien (dest_files) der .import-Dateien im Projekt (ohne .godot); fehlende als Zeile "FEHLT <quelle> -> <ziel>"
fehlende() {
  local f z
  while IFS= read -r f; do
    for z in $(grep -E '^dest_files=' "$f" | grep -oE 'res://[^"]+'); do
      [ -f "./${z#res://}" ] || echo "FEHLT ${f#./} -> $z"
    done
  done < <(find . -path ./.godot -prune -o -name '*.import' -type f -print | sort)
}

importieren() {
  local godot=$1 muster=${2:-ERROR|SHADER} rcdatei s rc fehlt n
  rcdatei=$(mktemp)
  s=$(date +%s)
  { bash "$WURZEL/werkzeuge/ci/wachhund.sh" grenze "$GRENZE" "$godot" --headless --import 2>&1; echo "$?" > "$rcdatei"; } \
    | grep -aE "$muster|^FEHLER|^Wachhund" | grep -av "EditorSettings not" || true
  rc=$(cat "$rcdatei"); rm -f "$rcdatei"
  echo "Godot-Import: $(( $(date +%s) - s )) s, Rueckgabe $rc"
  if [ "$rc" = 124 ]; then echo "FEHLER: Godot-Import nach $GRENZE s nicht fertig (Haenger, SL 592)"; return 1; fi
  fehlt=$(fehlende)
  if [ -n "$fehlt" ]; then
    n=$(echo "$fehlt" | wc -l | tr -d ' ')
    echo "FEHLER: Godot-Import unvollstaendig, $n Zieldateien fehlen:"
    echo "$fehlt" | head -n 20
    return 1
  fi
  echo "Godot-Import vollstaendig: $(find . -path ./.godot -prune -o -name '*.import' -type f -print | wc -l | tr -d ' ') .import-Dateien, alle Zieldateien da"
}

if [ "${1:-}" = "selbsttest" ]; then
  t=$(mktemp -d)
  mkdir -p "$t/p/a" "$t/p/.godot/imported"
  printf '[remap]\n\n[deps]\n\nsource_file="res://a/x.glb"\ndest_files=["res://.godot/imported/x.scn"]\n' > "$t/p/a/x.glb.import"
  printf '[remap]\nimporter="keep"\n' > "$t/p/a/y.txt.import"
  # Godot-Ersatz: legt die Zieldatei an (gruen), legt nichts an (unvollstaendig) oder haengt (Grenze)
  printf '#!/usr/bin/env bash\ncase "$MODUS" in gut) touch .godot/imported/x.scn ;; leer) ;; haengt) sleep 300 ;; esac\n' > "$t/godot"
  chmod +x "$t/godot"
  cd "$t/p" || exit 1
  aus=$(MODUS=gut importieren "$t/godot"); rc=$?
  [ $rc -eq 0 ] && echo "$aus" | grep -q "^Godot-Import vollstaendig: 2 " || { echo "Selbsttest rot: guter Import nicht gruen"; echo "$aus"; exit 1; }
  rm -f .godot/imported/x.scn
  aus=$(MODUS=leer importieren "$t/godot"); rc=$?
  [ $rc -ne 0 ] && echo "$aus" | grep -q "^FEHLT a/x.glb.import -> res://.godot/imported/x.scn" || { echo "Selbsttest rot: fehlende Zieldatei nicht rot"; echo "$aus"; exit 1; }
  aus=$(GRENZE=2 MODUS=haengt importieren "$t/godot"); rc=$?
  [ $rc -ne 0 ] && echo "$aus" | grep -q "^FEHLER: Godot-Import nach 2 s nicht fertig" || { echo "Selbsttest rot: Haenger nicht rot"; echo "$aus"; exit 1; }
  cd / && rm -rf "$t"
  echo "Selbsttest gruen: importieren (2 Gegenproben rot)"
  exit 0
fi

importieren "${1:?Godot fehlt}" "${2:-}"
