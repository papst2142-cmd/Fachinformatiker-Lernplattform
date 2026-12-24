#!/bin/bash
# Umstieg Godot (GU-01 Frage 3a, GU-08 Punkt 3, Luecke L11): Start-Test des Godot-Spiels mit Messpunkten und Layoutpruefung der Tafel.
# 1) Runde wie aus der App mit Grafikweg-Messung (Godot startet sich dafuer selbst neu), Ende nach 8 s.
# 2) Messrunde (--startmessung): Platzwahl, Figur anlegen, 7 Tafelseiten mit Layoutpruefung, Tafel zu, Gehen hin und zurueck,
#    Innenraum betreten und verlassen; Bericht startmessung.txt (MESSPUNKT/BILDREIHE/FEHLER, STARTMESSUNG gruen|rot).
#    GU-16: drei Messrunden je Lauf (startmessung.txt, startmessung2.txt, startmessung3.txt), je mit Zeilen ZERLEGUNG (wo die Zeit
#    eines Schritts bleibt: Abschnitte der Spiel-Logik je Bild, Rest = Godot zeichnen/Treiber).
# 3) Gegenprobe (--startmessung-gegenprobe, Rahmen 200 Punkte schmaler): muss rot sein und "ragt ueber den Rand" finden.
# Grenzen (Nico, Weisung GU-17): Start bis Stadt gerechnet 2 000 ms, bis erste Tafel 6 000 ms, Gehen Einzelbild 400 ms, Mitte
# 100 ms; Testkarte Stadt gerechnet 2 000 ms und Gehen ebenso. Gegenprobe mit --startmessung-grenzen-gegenprobe (ein Hundertstel).
# Tafel-Schritte noch ohne Grenze (GU-16, GU-22). GU-23: Runde "pruefzeilen" (Pruefzeilen laufen im Hintergrund, nur Gehen-Grenzen).
# GU-19: Runde "vorher" mit --ohne-vorwaermen-extra --bewegt-ein-teil-je-bild (nur Angabe, auch ohne Nachwaermen GU-25).
# GU-25: gezaehlte Runden nur mit Nachwaermen (Zeile "GPBERICHT nachwaermen fertig" im Log; ob vor dem ersten Gehen: Angabe).
# Rot ausserdem bei Haenger, fehlendem Wert oder Layout-Fund.
# 4) Luecke L12, nur mit Testkarte (4. Wert): Stadt aus der Testkarte 256 x 256 rechnen und aufbauen, Gang ueber die ganze Karte
#    (--testkarte, ohne Spielstand, Tempo ueber dem schnellsten Joggen); kalter und zweiter Start mit Gegenproben (unten).
#   startmessung.sh <godot> <projektordner> <ausgabeordner> [<testkarte.fistadt>]
set -uo pipefail
G=$1; p=$(realpath "$2"); aus=$(realpath -m "$3")
# Testkarte vor jedem cd aufloesen (Lauf 82: realpath nach "cd $p" fand den relativen Pfad nicht, Godot bekam "" und hing 45 min)
tk=""
if [ -n "${4:-}" ]; then
  tk=$(realpath -e "$4") || { echo "FEHLER: Testkarte $4 fehlt"; exit 1; }
fi
rm -rf "$aus"; mkdir -p "$aus"
runde() { # $1 Name, $2 Datenordner, weitere: Schalter
  local name=$1 d=$2; shift 2
  local a="$d/austausch/godot"; mkdir -p "$a"
  [ -f "$a/uebergabe.json" ] || printf '{"format":1,"stufe":"niedrig","datum":"2026-12-08","geraet":"PC","app_version":"starttest"}' > "$a/uebergabe.json"
  rm -f "$a/ende.txt" "$a/rueckgabe.json"
  local s=$SECONDS
  (cd "$p" && "$G" --path . --resolution 1280x720 -- --austausch "$a" "$@" >> "$aus/$name.log" 2>&1 &)
  while [ ! -f "$a/ende.txt" ] && [ $((SECONDS - s)) -lt 900 ]; do sleep 2; done
  echo "$name: $((SECONDS - s)) s, ende.txt $(test -f "$a/ende.txt" && echo da || echo FEHLT)"
  sleep 3; pkill -f "$G .*--resolution" || true   # nur das Spiel, nie dieses Skript
}
rm -f "$HOME/.local/share/godot/app_userdata/Fachinformatiker Lernplattform Spiel/renderer.cfg"
runde runde1 "$aus/daten" --ende-nach 8
runde messung "$aus/daten" --startmessung "$aus/startmessung.txt"
# Weitere Datenordner (leer, damit die Platzwahl wieder "Starten" zeigt), Grafikweg und Stadt wie gemessen
leer() { mkdir -p "$aus/$1/austausch/godot"; cp "$aus/daten/austausch/godot/grafikweg.json" "$aus/daten/austausch/godot/"stadt_*.bin "$aus/$1/austausch/godot/" 2>/dev/null; }
# GU-16 Punkt 1: drei Messungen je Lauf (Messung 2 und 3 in eigenem leeren Datenordner); gruen/rot zaehlt jede
for n in 2 3; do leer "daten$n"; runde "messung$n" "$aus/daten$n" --startmessung "$aus/startmessung$n.txt"; done
# GU-19: Vergleichsrunde "vorher" (Stand GU-14: ohne Innenraum-Vorwaermen, ein Bewegt-Teil je Bild); nur Angabe, zaehlt nicht
# mit frischem Shader-Speicher wie Messung 1 auf einem neuen CI-Rechner (sonst waeren die Programme der Runden davor schon da):
# Godots Speicher weggeschoben, der des Treibers (Mesa) fuer diese Runde abgeschaltet
sc="$HOME/.local/share/godot/app_userdata/Fachinformatiker Lernplattform Spiel/shader_cache"
rm -rf "$sc.vorher"; [ -d "$sc" ] && mv "$sc" "$sc.vorher"
leer vorher; MESA_SHADER_CACHE_DISABLE=true runde vorher "$aus/vorher" --startmessung "$aus/vorher.txt" --ohne-vorwaermen-extra --bewegt-ein-teil-je-bild
rm -rf "$sc"; [ -d "$sc.vorher" ] && mv "$sc.vorher" "$sc"
# GU-23 (F2 = a): Runde mit laufenden Pruefzeilen: Stadt frisch gerechnet (--ohne-speicher), danach rechnen die Pruefzeilen im
# Hintergrund immer wieder (--pruefzeilen-dauernd); es zaehlen nur die Gehen-Grenzen (400/100 ms), und die Pruefzeilen muessen
# waehrend des Gehens gelaufen sein
leer pruefzeilen
runde pruefzeilen "$aus/pruefzeilen" --startmessung "$aus/pruefzeilen.txt" --ohne-speicher --pruefzeilen-dauernd
# A 1.66.1 (GU-28 Punkt 3): Durchsicht auf dem Weg wie am Lenovo (Mali): Godot ohne Tiefen-Vorpass (override.cfg im Projekt nur fuer
# diese Runden), frischer Shader-Speicher (Godot und Mesa). Schritt "Durchsicht" (Haupt.DurchsichtProbe.cs): erstes Durchsicht-Bild
# hoechstens Mitte mit + 100 ms, Mitte mit hoechstens 1,25 x Mitte ohne (Nico, Weisung GU-29 Nachtrag, nie lockern). Gegenprobe ohne
# das Nachwaermen der Tiefen-Fassungen (--ohne-nachwaermen-vorpass): muss rot sein mit "Grenze: Durchsicht erstes Bild".
# A 1.66.1 (GU-29 Punkt 1): danach jeder weitere Weg der Mess-Fassung (DurchWege), erstes Bild nach dem Wechsel hoechstens Mitte mit
# + 100 ms; Gegenprobe ohne Nachwaermen der Wege (--ohne-nachwaermen-wege): muss rot sein mit "Grenze: Durchsicht Wegwechsel Weg 3".
mali() { # $1 Name, weitere: Schalter
  local name=$1; shift
  local rc="$HOME/.local/share/godot/app_userdata/Fachinformatiker Lernplattform Spiel/renderer.cfg"
  printf '[rendering]\n\ndriver/depth_prepass/enable=false\n' > "$p/override.cfg"
  rm -rf "$sc.vorher"; [ -d "$sc" ] && mv "$sc" "$sc.vorher"
  rm -f "$rc.vorher"; [ -f "$rc" ] && cp "$rc" "$rc.vorher"
  leer "$name"
  # Lauf 1666: der CI-Rechner hat Vulkan (llvmpipe), die Grafikweg-Messung waehlt dort Vulkan, und der Vorpass-Weg gilt nur fuer
  # OpenGL (Compatibility) wie am Lenovo. Darum den Weg dieser Runden fest auf OpenGL setzen (Godot startet einmal neu);
  # renderer.cfg danach wie vorher, damit die folgenden Runden ihren gemessenen Weg behalten
  python3 -I - "$aus/$name/austausch/godot/grafikweg.json" <<'PY'
import json, sys
p = sys.argv[1]
d = json.load(open(p, encoding="utf-8"))
d["weg"] = "opengl"; d["laeuft"] = ""; d["mess_beginn"] = False; d["neustarts"] = 0
json.dump(d, open(p, "w", encoding="utf-8"), ensure_ascii=False)
PY
  MESA_SHADER_CACHE_DISABLE=true runde "$name" "$aus/$name" --startmessung "$aus/$name.txt" --nur-durchsicht "$@"
  rm -rf "$sc"; [ -d "$sc.vorher" ] && mv "$sc.vorher" "$sc"
  rm -f "$rc"; [ -f "$rc.vorher" ] && mv "$rc.vorher" "$rc"
  rm -f "$p/override.cfg"
}
# A 1.67.0 (Weisung GU-45a): dazu die Durchsicht aus festen Abstaenden (nur Angabe, Zeilen DURCHSICHTABSTAND)
mali durchsicht_mali --durchsicht-abstand
mali durchsicht_mali_gegenprobe --ohne-nachwaermen-vorpass
mali durchsicht_wege_gegenprobe --ohne-nachwaermen-wege
leer gegenprobe
runde gegenprobe "$aus/gegenprobe" --startmessung "$aus/gegenprobe.txt" --startmessung-gegenprobe --startmessung-grenzen-gegenprobe
if [ -n "$tk" ]; then
  # GU-15/GU-23/GU-24: vier Runden mit der Testkarte. Speicherbereinigung wie im exportierten Spiel (Server, csproj; Godot aus dem
  # Editor liest die runtimeconfig.json nicht, darum die Umgebung). Eigener Zwischenspeicher-Ordner (--stadt-speicher).
  #  testkarte        kalter Start (Speicher leer): Startzeiten nur Angabe; scharf Gehen 400/100 ms und kein Loch im Nahkreis
  #  testkarte_zweit  zweiter Start (Speicher aus der Runde davor): alle Grenzen scharf, dazu Kachel bauen hoechstens 200 ms
  #  testkarte_loch   Gegenprobe kalt: Hintergrund kuenstlich langsam (ein Strang, 1 s je Stadtteil), Grenzen ein Hundertstel:
  #                   muss rot sein mit Loch im Nahkreis und Gehen-Grenze
  #  testkarte_zweit_gegenprobe  zweiter Start mit Grenzen ein Hundertstel: muss rot sein mit Startzeit und Kachel bauen
  tkrunde() { # $1 Name, weitere: Schalter
    local name=$1; shift; local s=$SECONDS
    (cd "$p" && DOTNET_gcServer=1 timeout 1800 "$G" --path . --resolution 1280x720 -- --testkarte "$tk" --startmessung "$aus/$name.txt" "$@" > "$aus/$name.log" 2>&1)
    echo "$name: $((SECONDS - s)) s"
    grep -aE "Stadt gerechnet|STADT_FEHLER|vorwaermen fertig|^TESTKARTE|NACHLADEN" "$aus/$name.log" | cut -c1-300 | head -12
    [ -f "$aus/$name.txt" ] || { echo "-- letzte Zeilen $name.log:"; tail -15 "$aus/$name.log" | cut -c1-300; }
  }
  rm -rf "$aus/tk_speicher"
  tkrunde testkarte --stadt-speicher "$aus/tk_speicher"
  tkrunde testkarte_zweit --stadt-speicher "$aus/tk_speicher" --testkarte-zweit
  tkrunde testkarte_loch --nachladen-gegenprobe-langsam --startmessung-grenzen-gegenprobe
  tkrunde testkarte_zweit_gegenprobe --stadt-speicher "$aus/tk_speicher" --testkarte-zweit --startmessung-grenzen-gegenprobe
  du -sh "$aus/tk_speicher" 2>/dev/null; rm -rf "$aus/tk_speicher"   # nicht ins Artefakt (rund 400 MB)
fi
for f in startmessung startmessung2 startmessung3; do echo "== Messung $f"; cat "$aus/$f.txt" 2>/dev/null || echo "kein Bericht"; done
echo "== Vorher (GU-19, nur Angabe)"; grep -E "^MESSPUNKT|^BILDREIHE" "$aus/vorher.txt" 2>/dev/null || echo "kein Bericht"
echo "== Pruefzeilen im Hintergrund (GU-23, nur Gehen-Grenzen)"; grep -aE "PRUEFZEILEN DAUERND|Pruefzeilen im Hintergrund fertig" "$aus/pruefzeilen.log" | head -3
grep -E "^BILDREIHE|^FEHLER|^STARTMESSUNG" "$aus/pruefzeilen.txt" 2>/dev/null || echo "kein Bericht"
echo "== Durchsicht wie am Lenovo (GU-28)"; grep -ahE "DURCHSICHT Vorpass|DURCHSICHTPROBE" "$aus/durchsicht_mali.log" | head -4
grep -E "^MESSPUNKT Durchsicht|^FEHLER|^STARTMESSUNG" "$aus/durchsicht_mali.txt" 2>/dev/null || echo "kein Bericht"
echo "== Durchsicht aus festen Abstaenden (GU-45a, nur Angabe)"; grep -ah "^DURCHSICHTABSTAND" "$aus/durchsicht_mali.log" | cut -c1-400 || true
echo "== Durchsicht Gegenprobe ohne Nachwaermen der Tiefen-Fassungen (muss rot sein)"
grep -E "^MESSPUNKT Durchsicht erstes|^FEHLER|^STARTMESSUNG" "$aus/durchsicht_mali_gegenprobe.txt" 2>/dev/null || echo "kein Bericht"
echo "== Durchsicht-Wege Gegenprobe ohne Nachwaermen der Wege (muss rot sein)"
grep -E "^MESSPUNKT Durchsicht Weg|^FEHLER|^STARTMESSUNG" "$aus/durchsicht_wege_gegenprobe.txt" 2>/dev/null || echo "kein Bericht"
echo "== Bericht: Durchsicht-Wege (durchsicht_mali) und Zeitbuch Start (messung)"
grep -E "^Durchsicht-Wege|^  Weg |^  ohne Durchsicht" "$aus/durchsicht_mali/austausch/godot/godot_bilder.log" 2>/dev/null || echo "keine Wege-Zeilen"
grep -E "^Zeitbuch Start" "$aus/daten/austausch/godot/godot_bilder.log" 2>/dev/null || echo "keine Zeitbuch-Zeile"
echo "== Godot-Monitore im Bericht (Patch 2 Teil 1, nur Angabe)"; grep -E "^Godot-Monitore|^  [0-9][0-9]:[0-9][0-9]:[0-9][0-9] .*neu uebersetzt" "$aus/daten/austausch/godot/godot_bilder.log" 2>/dev/null | head -22 || echo "keine Monitor-Zeilen"
echo "== Gegenprobe (muss rot sein)"; grep -E "ragt ueber den Rand|Grenze:|^STARTMESSUNG" "$aus/gegenprobe.txt" 2>/dev/null | head -8
ok=1
for f in startmessung startmessung2 startmessung3 pruefzeilen durchsicht_mali; do grep -q "^STARTMESSUNG gruen" "$aus/$f.txt" 2>/dev/null || ok=0; done
grep -aq "^DURCHSICHT Vorpass an" "$aus/durchsicht_mali.log" 2>/dev/null || { echo "FEHLER: Runde durchsicht_mali ohne Vorpass der Durchsicht (Weg wie Lenovo nicht nachgestellt)"; ok=0; }
grep -aq "^DURCHSICHT Vorpass an" "$aus/durchsicht_mali_gegenprobe.log" 2>/dev/null || { echo "FEHLER: Runde durchsicht_mali_gegenprobe ohne Vorpass der Durchsicht (Weg wie Lenovo nicht nachgestellt)"; ok=0; }
grep -q "Grenze: Durchsicht erstes Bild" "$aus/durchsicht_mali_gegenprobe.txt" 2>/dev/null || { echo "FEHLER: Gegenprobe durchsicht_mali_gegenprobe ohne 'Grenze: Durchsicht erstes Bild'"; ok=0; }
# A 1.66.1 (GU-29 Punkt 1): vier Wege am Lenovo-Weg je mit Zahlen im Bericht, Gegenprobe rot, Zeitbuch-Zeilen im Bericht (Punkt 2);
# A 1.67.0 (GU-45f): dazu Weg 5 Guckloch. Seit GU-45h zaehlt der Bericht je Weg Abschnitte, Beginn (erste 2 s), Dauer und Ende;
# die Probe misst je Weg nur rund 1,6 s, ihre Bilder stehen darum unter "Beginn". Verlangt: mindestens 1 Abschnitt und mindestens
# 1 Bild (Dauer oder Beginn) je Weg (vorher genuegte "0 Bilder")
for w in 1 2 3 4 5; do
  b=$(awk -v w="$w" '$0 ~ "^  Weg "w" \\(" {an=1; print; next} /^  (Weg |ohne )/ {an=0} an' "$aus/durchsicht_mali/austausch/godot/godot_bilder.log" 2>/dev/null)
  { grep -qE "^  Weg $w \(.*\): [1-9][0-9]* Abschnitte" <<<"$b" && grep -qE "(Dauer|Beginn \(Einbruch\):) [1-9][0-9]* Bilder" <<<"$b"; } \
    || { echo "FEHLER: Bericht durchsicht_mali ohne Zahlen fuer Weg $w"; ok=0; }
done
grep -aq "^DURCHSICHT Vorpass an" "$aus/durchsicht_wege_gegenprobe.log" 2>/dev/null || { echo "FEHLER: Runde durchsicht_wege_gegenprobe ohne Vorpass der Durchsicht"; ok=0; }
grep -q "Grenze: Durchsicht Wegwechsel Weg 3" "$aus/durchsicht_wege_gegenprobe.txt" 2>/dev/null || { echo "FEHLER: Gegenprobe durchsicht_wege_gegenprobe ohne 'Grenze: Durchsicht Wegwechsel Weg 3'"; ok=0; }
grep -qE "^Zeitbuch Start \(erste 30 s ab erstem Stadtbild, [0-9]+ Bilder" "$aus/daten/austausch/godot/godot_bilder.log" 2>/dev/null || { echo "FEHLER: Bericht der Runde messung ohne Zeitbuch Start"; ok=0; }
# GU-25 F2: in jeder gezaehlten Runde muss das Nachwaermen gelaufen sein (Durchsicht bei 100 %, mit Anpassung alle Programme bei 75 %,
# Haupt.Nachwaermen.cs); fehlt die Zeile ganz, ist das rot. Ob es vor dem ersten Gehen fertig war, ist nur Angabe (die Gehen-Grenzen
# urteilen selbst; die Messung klickt die Tafel schneller durch als ein Mensch); die Runde "vorher" (Stand GU-14) darf es nicht haben
for f in messung messung2 messung3 pruefzeilen; do
  if ! grep -aq "^GPBERICHT nachwaermen fertig" "$aus/$f.log" 2>/dev/null; then
    echo "FEHLER: Nachwaermen in Runde $f nicht gelaufen"; ok=0; continue
  fi
  z=$(grep -anE "^GPBERICHT nachwaermen fertig|^STARTMESSUNG gehen " "$aus/$f.log" | head -1)
  case "$z" in
    *"nachwaermen fertig"*) echo "Nachwaermen $f vor dem ersten Gehen fertig: ${z#*GPBERICHT nachwaermen fertig }" ;;
    *) echo "HINWEIS: Nachwaermen $f erst nach Beginn des ersten Gehens fertig: $(grep -a "^GPBERICHT nachwaermen fertig" "$aus/$f.log" | head -1)" ;;
  esac
done
grep -aq "^GPBERICHT nachwaermen fertig" "$aus/vorher.log" 2>/dev/null && { echo "FEHLER: Runde vorher mit Nachwaermen (Gegenprobe wirkt nicht)"; ok=0; }
grep -q "^STARTMESSUNG rot" "$aus/gegenprobe.txt" 2>/dev/null && grep -q "ragt ueber den Rand" "$aus/gegenprobe.txt" || ok=0
# GU-17: jede Grenze muss in der Gegenprobe (Grenzen ein Hundertstel) rot werden
for g in "Grenze: Start bis Stadt gerechnet" "Grenze: Start bis erste Tafel" "Grenze: Gehen hoechstes Einzelbild" "Grenze: Gehen Mitte je Bild" "Grenze: Durchsicht erstes Bild" "Grenze: Durchsicht Mitte mit" "Grenze: Durchsicht Wegwechsel"; do
  grep -q "$g" "$aus/gegenprobe.txt" 2>/dev/null || { echo "FEHLER: Gegenprobe ohne '$g'"; ok=0; }
done
if [ -n "$tk" ]; then
  for f in testkarte testkarte_zweit; do
    echo "== Testkarte $f"; grep -h "^TESTKARTE" "$aus/$f.log"; cat "$aus/$f.txt" 2>/dev/null || echo "kein Bericht"
    grep -q "^STARTMESSUNG gruen" "$aus/$f.txt" 2>/dev/null || ok=0
  done
  echo "== Testkarte Gegenproben (muessen rot sein)"
  grep -hE "^FEHLER|^STARTMESSUNG" "$aus/testkarte_loch.txt" "$aus/testkarte_zweit_gegenprobe.txt" 2>/dev/null | cut -c1-200 | head -12
  grep -q "^STARTMESSUNG rot" "$aus/testkarte_loch.txt" 2>/dev/null || { echo "FEHLER: Gegenprobe testkarte_loch nicht rot"; ok=0; }
  for g in "im Nahkreis nicht geladen" "Grenze: Testkarte Gang hoechstes Einzelbild"; do
    grep -q "$g" "$aus/testkarte_loch.txt" 2>/dev/null || { echo "FEHLER: Gegenprobe testkarte_loch ohne '$g'"; ok=0; }
  done
  grep -q "^STARTMESSUNG rot" "$aus/testkarte_zweit_gegenprobe.txt" 2>/dev/null || { echo "FEHLER: Gegenprobe testkarte_zweit nicht rot"; ok=0; }
  for g in "Grenze: Testkarte: Start bis Stadt gerechnet" "Grenze: Testkarte: Kachel bauen" "Grenze: Testkarte Gang hoechstes Einzelbild" "Grenze: Testkarte Gang Mitte je Bild"; do
    grep -q "$g" "$aus/testkarte_zweit_gegenprobe.txt" 2>/dev/null || { echo "FEHLER: Gegenprobe testkarte_zweit ohne '$g'"; ok=0; }
  done
fi
# A 1.67.1 (Weisung GU-45j Teil 2a): bei Rot jede Zerlegung im sichtbaren Job-Protokoll, nicht nur im Artefakt (die Dateien der
# gewollt roten Gegenproben nicht)
if [ $ok != 1 ]; then
  echo "== Zerlegungen (Lauf rot)"
  for f in "$aus"/*.txt "$aus"/*.log; do
    case "$(basename "$f")" in *gegenprobe*|testkarte_loch*) continue ;; esac
    grep -aE "^ZERLEGUNG" "$f" | sort -u | cut -c1-900 | sed "s|^|$(basename "$f"): |"
  done
fi
echo "ERGEBNIS: $([ $ok = 1 ] && echo gruen || echo rot)"
[ $ok = 1 ]
