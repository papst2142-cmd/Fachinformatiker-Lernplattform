#!/bin/bash
# Eine Engine, Weisung EE-W41 Punkt 2 / EE-W44 Punkt 3 (A 1.68.1): Ursache des Absturzes "Abort trap: 6" des EINEN Programms
# beim ersten Start auf dem Intel-Mac der CI belegen (GU-121, Lauf 52276867844). Nur Messung, aendert nichts am Programm.
# Je Startart N Starts des exportierten Programms ohne Starter (wie Velopack beim ersten Start), je Start hoechstens 45 s:
#   ausgeliefert  ohne Argumente, wie Nicos erster Start (seit A 1.68.1 waehlt das Intel-Buendel ueber das Merkmal mac_intel
#                 selbst OpenGL, Projekt-Einstellung renderer/rendering_method.mac_intel); muss in jedem Start leben
#   vulkan        --rendering-method mobile --rendering-driver vulkan (MoltenVK wie bis A 1.68.0) = Gegenprobe: muss im
#                 Intel-Mac der CI abstuerzen wie in Lauf 52428117931 (0 von 3), sonst sieht die Probe den Absturz nicht
#   vulkan_ohne_ab  wie vulkan, MoltenVK ohne Metal-Argumentpuffer (MVK_CONFIG_USE_METAL_ARGUMENT_BUFFERS=0)
#   opengl        --rendering-method gl_compatibility (OpenGL 4.1 von Apple)
# Dazu einmal vulkan unter lldb: Stapel des abstuerzenden Fadens (der Absturzbericht des Systems fehlte in Lauf 52428117931).
# Ergebnis je Start eine Zeile START <art> <n> ende=<rc|lebt> sekunden=<s> api=<Vulkan/OpenGL-Zeile>; bei Absturz der Stapel
# des abstuerzenden Fadens aus dem Absturzbericht des Systems (*.ips). Gegenprobe: lebt ein Start nicht, MUSS diese Probe ihn
# als Absturz zeigen (sie wertet die Rueckgabe des Prozesses aus, nicht ein Fenster).
#   mac_grafik_diagnose.sh <Spiel.app> <ausgabeordner> [starts je art]
set -uo pipefail
APP=$1; AUS=$2; N=${3:-3}
mkdir -p "$AUS"; AUS=$(cd "$AUS" && pwd)
PROG=$(find "$APP/Contents/MacOS" -maxdepth 1 -type f | head -n 1)
test -x "$PROG" || { echo "FEHLER: Programm im Buendel fehlt: $APP"; exit 1; }
echo "Programm: $PROG ($(lipo -info "$PROG" 2>/dev/null | sed 's/.*: //'), Rechner $(uname -m), $(sw_vers -productVersion))"
system_profiler SPDisplaysDataType 2>/dev/null | grep -E "Chipset|Metal|Vendor|VRAM" | sed 's/^ */GRAFIK /'
BERICHTE="$HOME/Library/Logs/DiagnosticReports"

stapel() { # $1 .ips-Datei: Ausnahme und die ersten 40 Rahmen des abstuerzenden Fadens
  python3 -I - "$1" <<'PY' || true
import json, sys
t = open(sys.argv[1], errors="replace").read()
_, _, rest = t.partition("\n")
try:
    b = json.loads(rest)
except ValueError:
    print(t[:2000]); sys.exit(0)
print("  Ausnahme:", json.dumps(b.get("exception")), "| Grund:", json.dumps(b.get("asi") or b.get("termination", {}).get("indicator")))
bilder = b.get("usedImages", [])
fa = b.get("faultingThread", 0)
for n, th in enumerate(b.get("threads", [])):
    if n != fa and not th.get("triggered"):
        continue
    print("  Faden", n, th.get("name", ""), th.get("queue", ""))
    for fr in th.get("frames", [])[:40]:
        i = fr.get("imageIndex", -1)
        bild = bilder[i].get("name", "?") if 0 <= i < len(bilder) else "?"
        print("    ", bild, fr.get("symbol", "?"), "+", fr.get("symbolLocation", fr.get("imageOffset", "")))
PY
}

fehler=0
LEBT_LISTE=""   # macOS hat bash 3.2 (keine Felder mit Namen): eine Zeile je lebendem Start
ARTEN="ausgeliefert vulkan vulkan_ohne_ab opengl"
for art in $ARTEN; do
  for i in $(seq 1 "$N"); do
    D="$AUS/daten_${art}_$i"; rm -rf "$D"; mkdir -p "$D"; log="$AUS/${art}_$i.log"
    vorher=$(ls "$BERICHTE" 2>/dev/null | sort)
    args=(); ab=1
    case "$art" in
      opengl) args=(--rendering-method gl_compatibility) ;;
      vulkan) args=(--rendering-method mobile --rendering-driver vulkan) ;;
      vulkan_ohne_ab) args=(--rendering-method mobile --rendering-driver vulkan); ab=0 ;;
    esac
    s=$SECONDS
    if [ "$art" = ausgeliefert ]; then umg=(env -u MVK_CONFIG_USE_METAL_ARGUMENT_BUFFERS); else umg=(env MVK_CONFIG_USE_METAL_ARGUMENT_BUFFERS=$ab); fi
    LERNPLATTFORM_DATEN="$D" LERNPLATTFORM_TON=aus "${umg[@]}" \
      "$PROG" ${args[@]+"${args[@]}"} --verbose > "$log" 2>&1 &
    pid=$!; ende=lebt
    for _ in $(seq 1 45); do sleep 1; kill -0 "$pid" 2>/dev/null || { wait "$pid"; ende=$?; break; }; done
    [ "$ende" = lebt ] && { kill "$pid" 2>/dev/null; sleep 2; kill -9 "$pid" 2>/dev/null; wait "$pid" 2>/dev/null; }
    api=$(grep -aE "Vulkan [0-9.]+ - |OpenGL API|Metal [0-9.]+ - |MoltenVK" "$log" | head -n 2 | tr '\n' ' ' | cut -c1-200)
    [ "$ende" = lebt ] && LEBT_LISTE="$LEBT_LISTE $art"
    echo "START $art $i ende=$ende sekunden=$((SECONDS - s)) api=${api:-keine}"
    if [ "$ende" != lebt ]; then
      echo "  letzte Zeilen:"; tail -n 15 "$log" | cut -c1-220 | sed 's/^/  | /'
      sleep 5
      neu=$(comm -13 <(echo "$vorher") <(ls "$BERICHTE" 2>/dev/null | sort) | grep -E '\.ips$' | head -n 1)
      if [ -n "$neu" ]; then echo "  Absturzbericht $neu"; cp "$BERICHTE/$neu" "$AUS/" 2>/dev/null; stapel "$BERICHTE/$neu"
      else echo "  kein Absturzbericht gefunden"; fi
    fi
  done
done
echo "--- vulkan unter lldb (Stapel beim Absturz) ---"
D="$AUS/daten_lldb"; rm -rf "$D"; mkdir -p "$D"
if command -v lldb > /dev/null; then
  LERNPLATTFORM_DATEN="$D" LERNPLATTFORM_TON=aus bash "$(dirname "$0")/../ci/wachhund.sh" grenze 120 \
    lldb --batch -o run -k "thread backtrace" -k "thread list" -k "kill" -- "$PROG" --rendering-method mobile --rendering-driver vulkan \
    > "$AUS/lldb.log" 2>&1 || true
  grep -aE "stop reason|frame #|^\* thread|thread #" "$AUS/lldb.log" | head -n 45 | cut -c1-220 | sed 's/^/  lldb | /'
else
  echo "  lldb fehlt"
fi
echo "BEFUND je Art (lebt nach 45 s / Starts):"
for art in $ARTEN; do
  echo "  $art: $(echo "$LEBT_LISTE" | tr ' ' '\n' | grep -cx "$art") von $N"
done
n_aus=$(echo "$LEBT_LISTE" | tr ' ' '\n' | grep -cx ausgeliefert); n_vk=$(echo "$LEBT_LISTE" | tr ' ' '\n' | grep -cx vulkan)
[ "$n_aus" = "$N" ] || { echo "FEHLER: das ausgelieferte Programm lebte nur in $n_aus von $N Starts"; fehler=1; }
[ "$n_vk" = 0 ] || echo "HINWEIS: Gegenprobe Vulkan lebte in $n_vk von $N Starts (in Lauf 52428117931: 0 von 3)"
# Gegenprobe der Probe selbst: ein absichtlich abstuerzender Start (abort ueber die Shell) muss als Absturz erkannt werden.
# bash 3.2 des Mac kennt BASHPID nicht (Lauf 52428117931: Rueckgabe 1), darum eine eigene Shell
bash -c 'kill -ABRT $$' 2>/dev/null; rc=$?
[ "$rc" = 134 ] || { echo "FEHLER: Gegenprobe, ein Absturz ergab Rueckgabe $rc statt 134"; fehler=1; }
echo "Gegenprobe: absichtlicher Absturz erkannt (Rueckgabe $rc = Abort trap: 6)"
exit $fehler
