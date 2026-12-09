#!/bin/bash
# Phase 1 (GP-31 B, Plan GP-14 Abschnitt 4): Start-Test des Godot-Teils unter Linux mit Software-Grafik (Xvfb, llvmpipe).
# 1) Wie aus der App: --austausch, erste Runde misst den Grafikweg (OpenGL, Vulkan, Sieger, Neustarts), dann spielen und
#    nach 8 s "Zurueck". 2) Zweite Runde: keine Messung, direkt spielen. Gruen, wenn grafikweg.json einen Weg und beide
#    Werte hat, rueckgabe.json und ende.txt je Runde da sind und die Pruefsummen der Netze geschrieben wurden.
#   starttest.sh <godot> <projektordner> <ausgabeordner>
#   starttest.sh <exportiertes Spiel> - <ausgabeordner>   (Welle 2, GP-58: derselbe Test mit dem Export, z. B. spiel/Spiel aus dem
#     Linux-Paket; ohne --path, Godot laeuft wie aus der App)
set -uo pipefail
G=$1; aus=$(realpath -m "$3")
if [ "$2" = "-" ]; then G=$(realpath "$G"); p=$(dirname "$G"); pfad=(); else p=$(realpath "$2"); pfad=(--path .); fi
a="$aus/austausch/godot"; rm -rf "$aus"; mkdir -p "$a"
printf '{"format":1,"stufe":"niedrig","datum":"2026-12-08","geraet":"PC","app_version":"starttest"}' > "$a/uebergabe.json"
rm -f "$HOME/.local/share/godot/app_userdata/Fachinformatiker Lernplattform Spiel/renderer.cfg"
runde() { # $1 Name
  rm -f "$a/ende.txt" "$a/rueckgabe.json"
  local s=$SECONDS
  (cd "$p" && "$G" ${pfad[@]+"${pfad[@]}"} --resolution 1280x720 -- --austausch "$a" --ende-nach 8 --pruefsummen "$aus/pruefsummen.txt" >> "$aus/$1.log" 2>&1 &)
  # Godot startet sich fuer die Messung selbst neu: auf ende.txt warten (hoechstens 6 Minuten)
  while [ ! -f "$a/ende.txt" ] && [ $((SECONDS - s)) -lt 360 ]; do sleep 2; done
  echo "$1: $((SECONDS - s)) s, ende.txt $(test -f "$a/ende.txt" && echo da || echo FEHLT)"
  sleep 3; pkill -f "$G .*--resolution" || true   # nur das Spiel, nie dieses Skript (seine Zeile nennt $G auch)
}
runde runde1
runde runde2
grep -hE "GRAFIKWEG|AUSTAUSCH|Stadt gerechnet|^Schere|Abgesenkt|Tuerwege|Laden \(ms\)|STADT_FEHLER|ERROR" "$aus"/runde*.log | cut -c1-400
echo "== grafikweg.json"; cat "$a/grafikweg.json"; echo; echo "== rueckgabe.json"; cat "$a/rueckgabe.json"; echo
echo "== Netze: $(wc -l < "$aus/pruefsummen.txt" 2>/dev/null)"
python3 -I - "$a" "$aus" <<'PY'
import json, os, sys
a, aus = sys.argv[1], sys.argv[2]
g = json.load(open(os.path.join(a, "grafikweg.json")))
r = json.load(open(os.path.join(a, "rueckgabe.json"))) if os.path.exists(os.path.join(a, "rueckgabe.json")) else None
r2 = open(os.path.join(aus, "runde2.log")).read()
# GP-33: Schere gelaufen und nichts schwebt (je Art soll = ist, keine Zeile "nicht abgesenkt")
import re
ab = re.findall(r"Abgesenkt \(soll/ist\): (.*)", r2)
schere_ok = bool(ab) and "nicht abgesenkt" not in ab[-1] and all(x == y for x, y in re.findall(r"(\d+)/(\d+)", ab[-1]))
print("Schere: " + (ab[-1] if ab else "keine Zeile"))
# GP-56 Fund 2: kein Pflasterstueck eines Wegs auf Bodenhoehe (Rinne im Tuerweg), Gegenprobe Schere.WegAltFuerProbe
tw = re.findall(r"Tuerwege: Tueren (\d+), mit Fehler (\d+), Pflasterstuecke am Boden (\d+)", r2)
tuerwege_ok = bool(tw) and int(tw[-1][0]) > 0 and tw[-1][1] == "0" and tw[-1][2] == "0"
print("Tuerwege: " + ("Tueren %s, mit Fehler %s, Pflasterstuecke am Boden %s" % tw[-1] if tw else "keine Zeile"))
ok = schere_ok and tuerwege_ok and (g["weg"] in ("opengl", "vulkan") and g["laeuft"] == "" and g["opengl"] is not None and g["vulkan"] is not None
      and r is not None and r["weg"] == g["weg"] and "plan=Spielen" in r2 and "plan=Messen" not in r2
      and os.path.exists(os.path.join(aus, "pruefsummen.txt")))
print(f"Weg {g['weg']}, OpenGL {g['opengl']}, Vulkan {g['vulkan']}; Runde 2 ohne Messung: {'plan=Spielen' in r2}")
print("ERGEBNIS: " + ("gruen" if ok else "rot"))
sys.exit(0 if ok else 1)
PY
