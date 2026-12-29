#!/usr/bin/env bash
# Grenzen von „Lichtleiter“ in jedem Bild (ARK-68): jeder Abschnitt ganz, mit der Automatik der Regelpruefung gefahren, in vier Bildformaten,
# mit und ohne Finger. Hoechstens 80 000 Dreiecke (Grenzwert Nico 26.12.2026, ARK-77) und 32 Zeichenaufrufe in JEDEM Bild (Zeile ZAEHLEN von --zaehlen = Hoechstwert je Sekunde).
# Aufruf: grenzen.sh <Ordner mit programm/ und paket/> [Abschnitt ...]. Braucht xvfb-run. Rueckgabe 0 = alles gruen.
# Gegenprobe: derselbe Aufruf mit dem Bau vor ARK-68 hatte im Tangwald 41 648 Dreiecke bei 16:9 (damals Grenze 40 000).
set -euo pipefail
hier=$(cd "$(dirname "$0")" && pwd)
bau=$(realpath "$1"); shift
paket="$hier/../../arkade/arkade_lichtleiter"
dotnet build -c Release -v q -nologo "$hier/pruefung/Lichtleiter.Pruefung.csproj" > /dev/null
programm=$(ls "$hier"/pruefung/bin/Release/*/Lichtleiter.Pruefung.dll)
aus=$(mktemp -d)
trap 'rm -rf "$aus"' EXIT
abschnitte="${*:-$(cd "$paket/abschnitte" && ls ./*.json | sed 's#^\./##;s#\.json$##')}"
# Bildformate: 16:9 und 16:10 am PC, 19,5:9 wie ein breites Handy; der Finger laesst die Kamera mehr Welt zeigen
formate="768x432 691x432 936x432:finger 768x432:finger"
for m in $abschnitte; do
  dotnet "$programm" "$paket" normal "$aus/$m.txt" "$m" > /dev/null
  for f in $formate; do echo "$m $f"; done
done | xargs -P "${GLEICHZEITIG:-4}" -L1 sh -c '
  aus=$1 bau=$2 m=$3 format=$4; groesse=${format%%:*}; finger=""; [ "$format" != "$groesse" ] && finger=--touch
  # 12 s Zugabe: vor der Fahrt malt das Spiel seine Schilder und baut hinter dem Startbild seine Welt auf (ARK-112); unter voller Last reichten 8 s nicht. Auch diese Bilder werden gezaehlt
  name="$m.$groesse$finger"; bilder=$(( ($(wc -l < "$aus/$m.txt") / 60 + 12) * 10 ))
  XDG_DATA_HOME="$aus/heim_$name" LIBGL_ALWAYS_SOFTWARE=1 LP_NUM_THREADS=1 timeout 1800 xvfb-run -a -s "-screen 0 1300x820x24" "$bau/programm/ArkadeWirt" \
    --rendering-method gl_compatibility --resolution "$groesse" --fixed-fps 10 --quit-after "$bilder" -- --kennung arkade_lichtleiter --paket "$bau/paket" \
    --wiedergabe "$aus/$m.txt" --mission "$m" --ab 0 --zaehlen $finger > "$aus/$name.log" 2>&1 || true
  awk -v n="$name" '"'"'/^ZAEHLEN/ { if ($5 > d) { d = $5; dm = $3 } if ($7 > a) a = $7 } /^LICHTLEITER/ { ende = 1 }
    END { rot = (d > 80000 || a > 32 || !ende || d == 0); printf "%s: %s %s, hoechstens %d Dreiecke (bei Meter %s), %d Aufrufe%s\n", (rot ? "ROT" : "gruen"), n, (ende ? "bis zum Ende" : "OHNE ENDE"), d, dm, a, (rot ? "  FEHLER" : "") }'"'"' "$aus/$name.log"
' _ "$aus" "$bau" | sort | tee "$aus/ergebnis.txt"
if grep -q '^ROT' "$aus/ergebnis.txt"; then echo "GRENZEN ROT: $(grep -c '^ROT' "$aus/ergebnis.txt") Bilder"; exit 1; fi
echo "GRENZEN GRUEN"
