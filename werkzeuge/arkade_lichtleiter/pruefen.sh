#!/usr/bin/env bash
# Regelpruefung von „Lichtleiter“ ohne Godot, alle Teile nebeneinander. Aufruf: pruefen.sh [<Paketordner>]. Rueckgabe 0 = alles gruen.
set -euo pipefail
hier=$(cd "$(dirname "$0")" && pwd)
paket=${1:-$hier/../../arkade/arkade_lichtleiter}
dotnet build -c Release -v q -nologo "$hier/pruefung/Lichtleiter.Pruefung.csproj"
programm=$(ls "$hier"/pruefung/bin/Release/*/Lichtleiter.Pruefung.dll)
aus=$(mktemp -d)
trap 'rm -rf "$aus"' EXIT
teile="allgemein teile voll reise einzeln endlos besten $(cd "$paket/abschnitte" && ls ./*.json | sed 's#^\./##;s#\.json$##')"
echo "$teile" | tr ' ' '\n' | xargs -P "$(nproc)" -I{} sh -c 'dotnet "$1" "$2" "$3" > "$4/$3.txt" 2>&1 || touch "$4/$3.rot"' _ "$programm" "$paket" {} "$aus"
cat "$aus"/*.txt
rote=$(find "$aus" -name '*.rot' | wc -l)
if [ "$rote" -gt 0 ]; then echo "PRUEFUNG ROT: $rote Teile"; exit 1; fi
echo "PRUEFUNG GRUEN"
