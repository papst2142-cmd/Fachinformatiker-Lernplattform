#!/bin/bash
# Weisung ARK-2: baut ein Arkade-Spiel zum Testen (Test-Wirt als Programm, das Spiel als nachgeladenes Paket).
#   arkade.sh bauen <kennung> [arbeitsordner]     Arbeitskopie, Import, Paket und Linux-Programm
#   arkade.sh vorbereiten <kennung> [arbeitsordner]  nur Arbeitskopie und Import (danach: godot --path <arbeitsordner>/projekt)
#   arkade.sh starten <kennung> [arbeitsordner] [-- Angaben]  das gebaute Programm mit dem Paket starten
#   arkade.sh windows <kennung> [arbeitsordner]   Arbeitskopie, Import, Paket und Windows-Testprogramm als zip (ohne Installer)
# Arbeitsordner: Vorgabe /tmp/arkade/<kennung>. GODOT = Editor Godot 4.8 .NET (Vorgabe: der aus werkzeuge/godot/holen.sh).
# Die Arbeitskopie enthaelt die Bausteine der App unter demselben res://-Pfad wie src/Lernplattform.Godot (src/Arkade, src/Logik, Figur der Stadt).
set -euo pipefail
SYSTEM=Linux
WAS=${1:?bauen, vorbereiten oder starten}; KENNUNG=${2:?Kennung fehlt}; shift 2
WURZEL=$(cd "$(dirname "$0")/../.." && pwd)
A=/tmp/arkade/$KENNUNG
if [ $# -gt 0 ] && [ "$1" != "--" ]; then A=$1; shift; fi
[ "${1:-}" = "--" ] && shift
GODOT=${GODOT:-$HOME/godot/Godot_v4.8-stable_mono_linux_x86_64/Godot_v4.8-stable_mono_linux.x86_64}
[[ "$KENNUNG" =~ ^arkade_[a-z0-9_]+$ ]] || { echo "FEHLER: Kennung wie arkade_name"; exit 1; }

vorbereiten() {
  [ -f "$WURZEL/arkade/$KENNUNG/arkade.json" ] || { echo "FEHLER: arkade/$KENNUNG/arkade.json fehlt"; exit 1; }
  local p=$A/projekt; mkdir -p "$p"
  # Import-Vorrat (.godot) bleibt stehen, die Quellen kommen jedes Mal frisch
  find "$p" -mindepth 1 -maxdepth 1 ! -name .godot -exec rm -rf {} +
  # umgewandelte Szenen nicht: sie nennen die Kennnummern (UID) der alten Kopie, Godot vergibt fuer die neuen Skripte neue
  rm -rf "$p/.godot/exported"
  cp -r "$WURZEL/arkade/wirt/." "$p/"
  mkdir -p "$p/src/Logik" "$p/arkade"
  cp -r "$WURZEL/src/Lernplattform.Godot/src/Arkade" "$p/src/"
  cp "$WURZEL/src/Lernplattform.Godot/src/Logik/"Arkade*.cs "$p/src/Logik/"
  # Weisung EE-W16: Programmende nur ueber GodotEnde (wie in der App), dazu seine drei Hilfsklassen; NetzFelder (EE-W35 Punkt 4) fuer Figuren und Arkade-Netze
  mkdir -p "$p/src/GodotEngine/Logik"
  cp "$WURZEL/src/Lernplattform.GodotEngine/"{GodotEnde,NetzFelder}.cs "$p/src/GodotEngine/"
  cp "$WURZEL/src/Lernplattform.GodotEngine/Logik/"{SchlangenStand,TonWarten,EndeBlocker,SchlangeHalten}.cs "$p/src/GodotEngine/Logik/"
  cp -r "$WURZEL/arkade/$KENNUNG" "$p/arkade/"
  # Figuren der Stadt (Mann fuer den Wirt, Mann und Frau waehlt die Laternenwacht) unveraendert; paket.py laesst alles ausserhalb von arkade/<kennung> weg
  local q=$WURZEL/src/Lernplattform.Godot
  mkdir -p "$p/src/Figuren" "$p/figuren"
  cp "$q/src/Figuren/"{FigurModell,FigurNetz,FigurWimpern}.cs "$p/src/Figuren/"
  cp "$q/src/Logik/FigurTabelle.cs" "$p/src/Logik/"
  cp -r "$q/figuren/"{*_mann*.glb*,*_frau*.glb*,fusshoehe.json,materialien,texturen} "$p/figuren/"
  # Weisung ARK-142: neuere Fassungen nur fuer das Testprogramm (arkade/wirt/figuren/, Herkunft im LIESMICH dort) ersetzen die gleichnamige Datei
  rm -f "$p/figuren/LIESMICH.md"
  local neu
  for neu in "$WURZEL/arkade/wirt/figuren/"*.glb; do
    [ -e "$neu" ] || continue
    [ -f "$q/figuren/$(basename "$neu")" ] || { echo "FEHLER: arkade/wirt/figuren/$(basename "$neu") ersetzt keine Datei in src/Lernplattform.Godot/figuren"; exit 1; }
    cp "$neu" "$p/figuren/"
    cmp -s "$neu" "$p/figuren/$(basename "$neu")" || { echo "FEHLER: $(basename "$neu") nicht uebernommen"; exit 1; }
    echo "FIGUR aus arkade/wirt/figuren: $(basename "$neu") $(sha256sum < "$neu" | cut -c1-12)"
  done
  # eigene global.json: die Arbeitskopie nimmt das vorhandene .NET-10-SDK (die des Repos bleibt unberuehrt)
  echo '{"sdk":{"version":"10.0.100","rollForward":"latestFeature"}}' > "$p/global.json"
  (cd "$p" && { [ -f ArkadeWirt.sln ] || { dotnet new sln -n ArkadeWirt --format sln && dotnet sln ArkadeWirt.sln add ArkadeWirt.csproj; }; } > /dev/null
   dotnet build ArkadeWirt.sln -c Debug -v q -nologo -clp:NoSummary
   "$GODOT" --headless --path . --import > "$A/import.log" 2>&1 || { tail -30 "$A/import.log"; exit 1; })
  if grep -E "^(SCRIPT )?ERROR" "$A/import.log"; then echo "FEHLER: Import, siehe $A/import.log"; exit 1; fi
}
# ARK-112a: der Export baut Godots Grafik-Programme gleich mit (export_presets.cfg, shader_baker), sonst tut es jeder PC beim ersten Start.
# Das kann der Editor nur mit einem echten Darsteller, nicht mit --headless: hier ein unsichtbarer Bildschirm und Vulkan ohne Grafikchip.
ZEICHNER=(--headless)
ICD=${VK_ICD_FILENAMES:-$(ls /opt/lavapipe/lvp_icd.json /usr/share/vulkan/icd.d/lvp_icd*.json 2> /dev/null | head -1 || true)}
if [ -n "$ICD" ] && command -v xvfb-run > /dev/null; then ZEICHNER=(--audio-driver Dummy --rendering-method mobile); fi
godot_zeichnend() {
  if [ "${ZEICHNER[0]}" = --headless ]; then "$GODOT" "${ZEICHNER[@]}" "$@"
  else VK_ICD_FILENAMES=$ICD xvfb-run -a -s "-screen 0 640x480x24" "$GODOT" "${ZEICHNER[@]}" "$@"; fi
}
export_godot() { # $1 Art, $2 Ziel, $3 Protokoll
  (cd "$A/projekt" && godot_zeichnend --path . "$1" "$SYSTEM" "$2" > "$3" 2>&1) || { tail -30 "$3"; exit 1; }
  [ -s "$2" ] || { echo "FEHLER: $2 fehlt"; tail -30 "$3"; exit 1; }
}

case "$WAS" in
  vorbereiten) vorbereiten ;;
  bauen | windows)
    vorbereiten
    ZIEL=$A/programm; PROGRAMM=$ZIEL/ArkadeWirt
    if [ "$WAS" = windows ]; then SYSTEM=Windows; ZIEL=$A/windows/$KENNUNG; PROGRAMM=$ZIEL/ArkadeWirt.exe; rm -rf "$A/windows"; fi
    mkdir -p "$ZIEL" "$A/paket"
    export_godot --export-pack "$A/roh.pck" "$A/paket.log"
    python3 -I "$WURZEL/werkzeuge/arkade/paket.py" "$A/roh.pck" "$WURZEL/arkade/$KENNUNG/arkade.json" "$A/paket"
    # das Programm enthaelt das Spiel nicht: es kommt nur ueber das Paket
    mv "$A/projekt/arkade" "$A/arkade_beiseite"; trap 'mv "$A/arkade_beiseite" "$A/projekt/arkade"' EXIT
    export_godot --export-release "$PROGRAMM" "$A/programm.log"
    # belegt am fertigen Programm, nicht am Protokoll
    if grep -qa "shader_cache/SceneForwardMobileShaderRD" "$PROGRAMM"; then echo "Grafik-Programme sind mitgebaut"
    else echo "HINWEIS: Grafik-Programme NICHT mitgebaut (xvfb oder Vulkan fehlt), der erste Start dauert laenger; so nicht an Nico geben"; fi
    if [ "$WAS" = windows ]; then
      cp -r "$A/paket" "$ZIEL/paket"
      # Startdatei fuer alle Spiele, dazu je Spiel eigene Beigaben (LIESMICH.txt, weitere .bat), mit Windows-Zeilenenden
      for d in "$WURZEL/werkzeuge/arkade/windows/"{alle,"$KENNUNG"}/*; do
        [ -f "$d" ] && sed 's/\r*$/\r/' "$d" > "$ZIEL/$(basename "$d")"
      done
      (cd "$A/windows" && python3 -I -m zipfile -c "$KENNUNG.zip" "$KENNUNG")
      echo "Testprogramm: $A/windows/$KENNUNG.zip"
    else
      echo "Programm: $PROGRAMM"
    fi ;;
  starten) exec "$A/programm/ArkadeWirt" ${GODOT_ANGABEN:-} -- --kennung "$KENNUNG" --paket "$A/paket" "$@" ;;
  *) echo "FEHLER: unbekannt $WAS"; exit 1 ;;
esac
