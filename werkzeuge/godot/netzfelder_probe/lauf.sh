#!/usr/bin/env bash
# Belegprobe zu Weisung EE-W35 Punkt 4 (AddSurfaceFromArrays): baut je Lauf N Netze genau nach dem alten Muster der Stadt-Darstellung
# (ALT) und ueber NetzFelder (NEU), mit und ohne Speicherdruck (eigener Strang: GC.Collect(0) + Finalisierer ohne Pause).
# Aufruf: lauf.sh <godot> [laeufe=30] [netze=5000]
# Rot ist der alte Weg, wenn unter Druck Zeilen "p_arrays.size() != ARRAY_MAX" oder Abstuerze auftreten; der neue muss 0 haben.
set -uo pipefail
G=$1; L=${2:-30}; N=${3:-5000}
cd "$(dirname "$0")"
dotnet build -c Debug > bau.log 2>&1 || { grep -E " error " bau.log | sort -u; echo "BAU ROT"; exit 1; }
timeout 300 "$G" --headless --import --path . > /dev/null 2>&1 || true
: > ergebnis.txt
for r in $(seq 1 "$L"); do
  for v in "0 0" "1 0" "0 1" "1 1"; do
    set -- $v
    NEU=$1 DRUCK=$2 N=$N timeout 180 "$G" --headless --path . > lauf.log 2>&1; rc=$?
    echo "neu=$1 druck=$2 rc=$rc p_arrays=$(grep -c 'p_arrays.size' lauf.log) fehler=$(grep -c 'ERROR' lauf.log) $(grep -o 'fehl=[0-9]* ms=[0-9]*' lauf.log)" >> ergebnis.txt
  done
done
awk '{k=$1" "$2; n[k]++; if($3!="rc=0")a[k]++; split($5,e,"="); if(e[2]>0)f[k]++; split($NF,t,"="); s[k]+=t[2]; q[k]+=t[2]*t[2]}
  END{for(k in n){m=s[k]/n[k]; printf "%s laeufe=%d abbruch=%d mit_fehler=%d ms_mittel=%.1f streuung=%.1f\n", k, n[k], a[k], f[k], m, sqrt(q[k]/n[k]-m*m)}}' ergebnis.txt | sort
