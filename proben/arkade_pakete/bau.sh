#!/bin/bash
# Messprobe GU-45bb: baut Wirt (App-Seite) und die drei Probe-Pakete in eine Arbeitskopie und fuehrt alle Faelle aus.
#   bau.sh <godot-mono-editor> [arbeitsordner]   (Godot 4.8 .NET per werkzeuge/godot/holen.sh)
# Im Container: SDK 10.0.404 fehlt; die Arbeitskopie bekommt deshalb eine eigene global.json (10.0.100, latestFeature).
set -euo pipefail
G=$1; A=${2:-/tmp/arkade_probe}; HIER=$(cd "$(dirname "$0")" && pwd)
rm -rf "$A"; mkdir -p "$A"; cp -r "$HIER"/. "$A"/; cd "$A"
echo '{"sdk":{"version":"10.0.100","rollForward":"latestFeature"}}' > global.json
mkdir -p werk/wirt
for d in wirt:ArkadeWirt paket_daten:ArkadeWirt paket_cs:PaketCs; do p=${d%%:*}; n=${d##*:}
  (cd $p && dotnet new sln -n $n --format sln >/dev/null && dotnet sln $n.sln add $n.csproj >/dev/null && "$G" --headless --path . --build-solutions --quit-after 2 >/dev/null 2>&1); done
(cd paket_gd && "$G" --headless --path . --import >/dev/null 2>&1)
for p in daten gd cs; do (cd paket_$p && "$G" --headless --path . --export-pack Linux ../werk/$p.pck >/dev/null 2>&1); done
# Stand 2 des Daten-Pakets (anderer Sprung, stand 2) fuer den Update-Fall
cp -r paket_daten paket_daten2; rm -rf paket_daten2/.godot
sed -i 's/"sprung":12.0/"sprung":15.0/; s/Probe-Level 1/Probe-Level 1 (Stand 2)/' paket_daten2/level1/level.json; sed -i 's/"stand":1/"stand":2/' paket_daten2/paket.json
(cd paket_daten2 && "$G" --headless --path . --build-solutions --quit-after 2 >/dev/null 2>&1; "$G" --headless --path . --export-pack Linux ../werk/daten2.pck >/dev/null 2>&1)
(cd wirt && "$G" --headless --path . --export-release Linux ../werk/wirt/ArkadeWirt.x86_64 >/dev/null 2>&1)
(cd regeln_dll && dotnet build -c Release -o ../werk/dll >/dev/null); (cd regeln_rein && dotnet build -c Release -o ../werk/dll_rein >/dev/null)
cd werk; W=$PWD/wirt/ArkadeWirt.x86_64; D=$PWD; L="$A/lauf.sh"; head -c 6000 daten.pck > kaputt.pck
S1=$(sha256sum daten.pck | cut -d' ' -f1)
$L $W --fall c_daten_und_app_code --paket $D/daten.pck --sha $S1 --szene res://level1/level.tscn
$L $W --fall c_stand2 --paket $D/daten2.pck --sha $(sha256sum daten2.pck | cut -d' ' -f1) --szene res://level1/level.tscn
$L $W --fall b_gdscript --paket $D/gd.pck --szene res://gd/spiel.tscn
$L $W --fall a_cs_szene --paket $D/cs.pck --szene res://neu/spiel.tscn
$L $W --fall a_dll_ohne_godot --dll $D/dll_rein/Regeln.dll
$L $W --fall a_dll_mit_godot_spielkontext --alc wirt --dll $D/dll/Regeln.dll
$L $W --fall a_dll_mit_godot_default --alc default --dll $D/dll/Regeln.dll || true; echo "(Fall a_dll_mit_godot_default: Rueckgabe 139 = Speicherzugriffsfehler, siehe LIESMICH)"
$L $W --fall ohne_paket --paket $D/fehlt.pck
$L $W --fall kaputt_mit_pruefsumme --paket $D/kaputt.pck --sha $S1 --szene res://level1/level.tscn
$L $W --fall kaputt_ohne_pruefsumme --paket $D/kaputt.pck --szene res://level1/level.tscn
$L $W --fall ersetzen_ja --ersetzen ja --paket $D/gd.pck --szene res://gd/spiel.tscn
$L $W --fall zwei_staende_ersetzen_nein --paket $D/daten.pck --paket2 $D/daten2.pck --szene res://level1/level.tscn
$L $W --fall zwei_staende_ersetzen_ja --ersetzen ja --paket $D/daten.pck --paket2 $D/daten2.pck --szene res://level1/level.tscn
ls -l *.pck
