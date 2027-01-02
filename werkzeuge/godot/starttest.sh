#!/bin/bash
# Phase 1 (GP-31 B, Plan GP-14 Abschnitt 4): Start-Test des Godot-Teils unter Linux mit Software-Grafik (Xvfb, llvmpipe).
# 1) Wie aus der App: --austausch, erste Runde misst den Grafikweg (OpenGL, Vulkan, Sieger, Neustarts), dann spielen und
#    nach 8 s "Zurueck". 2) Zweite Runde: keine Messung, direkt spielen. Gruen, wenn grafikweg.json einen Weg und beide
#    Werte hat, rueckgabe.json und ende.txt je Runde da sind und die Pruefsummen der Netze geschrieben wurden.
#   starttest.sh <godot> <projektordner> <ausgabeordner>
#   starttest.sh <exportiertes Spiel> - <ausgabeordner>   (Welle 2, GP-58: derselbe Test mit dem Export, z. B. spiel/Spiel aus dem
#     Linux-Paket; ohne --path, Godot laeuft wie aus der App)
#   starttest.sh <exportiertes Spiel> - <ausgabeordner> --leck-gegenprobe   (Weisung GU-45bl 2a): eine Runde mit --ende-leck-probe
#     (GodotEnde laesst absichtlich einen Knoten liegen); gruen nur, wenn die Leck-Pruefung dabei rot wird (kein falsches Gruen)
# GU-45bl 2a (Meldung GU-93, Lauf 1766): stdout je Runde in runde<n>.log, stderr getrennt in runde<n>.err; die Messzeilen werden nur
#   auf stdout gesucht (eine Godot-Warnung auf stderr kann sie nicht mehr zerschneiden). Rot, wer im stderr "ObjectDB instances
#   were leaked at exit" oder "resources still in use at exit" mit Zahl > 0 hat (leckpruefung.py).
set -uo pipefail
L=$(dirname "$(realpath "$0")")/leckpruefung.py
G=$1; aus=$(realpath -m "$3")
if [ "$2" = "-" ]; then G=$(realpath "$G"); p=$(dirname "$G"); pfad=(); else p=$(realpath "$2"); pfad=(--path .); fi
a="$aus/austausch/godot"; rm -rf "$aus"; mkdir -p "$a"
# A 1.69.1 (Lauf 53217717090, 02.01.2027): festes Spieldatum wie lauf.sh (LERNPLATTFORM_DATUM, Festzeit.Datum) statt Uhr des Runners;
#   sonst fehlt ausserhalb einer Festzeit die Fest-Deko, es liegt kein Modell im Band der Schere und die Pruefung "Modelle" (im Band > 0)
#   wird rot, ohne dass sich am Programm etwas geaendert hat. 2026-12-08 = Datum der Uebergabe unten (Weihnachten, Deko mit Geschenken).
export LERNPLATTFORM_DATUM=2026-12-08
printf '{"format":1,"stufe":"niedrig","datum":"2026-12-08","geraet":"PC","app_version":"starttest"}' > "$a/uebergabe.json"
rm -f "$HOME/.local/share/godot/app_userdata/Fachinformatiker Lernplattform Spiel/renderer.cfg"
runde() { # $1 Name, $2 weitere Schalter (GU-15 Schritt 2: Runde 1 rechnet die Stadt, dort auch die Teilbau-Probe)
  rm -f "$a/ende.txt" "$a/rueckgabe.json"
  local s=$SECONDS
  (cd "$p" && "$G" ${pfad[@]+"${pfad[@]}"} --resolution 1280x720 -- --austausch "$a" --ende-nach 8 --pruefsummen "$aus/pruefsummen.txt" ${2:-} >> "$aus/$1.log" 2>> "$aus/$1.err" &)
  # Godot startet sich fuer die Messung selbst neu: auf ende.txt warten (hoechstens 6 Minuten)
  while [ ! -f "$a/ende.txt" ] && [ $((SECONDS - s)) -lt 360 ]; do sleep 2; done
  echo "$1: $((SECONDS - s)) s, ende.txt $(test -f "$a/ende.txt" && echo da || echo FEHLT)"
  sleep 3; pkill -f "$G .*--resolution" || true   # nur das Spiel, nie dieses Skript (seine Zeile nennt $G auch)
}
if [ "${4:-}" = "--leck-gegenprobe" ]; then
  runde runde1 --ende-leck-probe
  python3 -I "$L" "$aus" gegenprobe; exit $?
fi
runde runde1 --stadtteile-pruefen
runde runde2
grep -hE "ERROR|WARNING" "$aus"/runde*.err | cut -c1-400
grep -hE "GRAFIKWEG|AUSTAUSCH|Stadt gerechnet|^Schere|Abgesenkt|Tuerplatten|Tuerwege|Wege-Stoss|Modelle:|Bodenflicken:|Teilbau:|Parks:|Laden \(ms\)|STADT_FEHLER|ERROR" "$aus"/runde*.log | cut -c1-400
echo "== grafikweg.json"; cat "$a/grafikweg.json"; echo; echo "== rueckgabe.json"; cat "$a/rueckgabe.json"; echo
echo "== Netze: $(wc -l < "$aus/pruefsummen.txt" 2>/dev/null)"
python3 -I - "$a" "$aus" "$2" <<'PY'
import json, os, sys
a, aus, export = sys.argv[1], sys.argv[2], sys.argv[3] == "-"
g = json.load(open(os.path.join(a, "grafikweg.json")))
r = json.load(open(os.path.join(a, "rueckgabe.json"))) if os.path.exists(os.path.join(a, "rueckgabe.json")) else None
r2 = open(os.path.join(aus, "runde2.log")).read()
r1 = open(os.path.join(aus, "runde1.log")).read()
# GP-33: Schere gelaufen und nichts schwebt (je Art soll = ist, keine Zeile "nicht abgesenkt")
import re
ab = re.findall(r"Abgesenkt \(soll/ist\): (.*)", r2)
schere_ok = bool(ab) and "nicht abgesenkt" not in ab[-1] and all(x == y for x, y in re.findall(r"(\d+)/(\d+)", ab[-1]))
print("Schere: " + (ab[-1] if ab else "keine Zeile"))
# A 1.56.1 (GP-71): keine Tuerplatte deckt ein Fenster
tp = re.findall(r"Tuerplatten: Tueren (\d+), mit Platte (\d+), deckt Fenster (\d+)", r2)
tuerplatten_ok = bool(tp) and int(tp[-1][0]) > 0 and tp[-1][2] == "0"
print("Tuerplatten: " + ("Tueren %s, mit Platte %s, deckt Fenster %s" % tp[-1] if tp else "keine Zeile"))
# GP-56 Fund 2: kein Pflasterstueck eines Wegs auf Bodenhoehe (Rinne im Tuerweg), Gegenprobe Schere.WegAltFuerProbe
tw = re.findall(r"Tuerwege: Tueren (\d+), mit Fehler (\d+), Pflasterstuecke am Boden (\d+)", r2)
tuerwege_ok = bool(tw) and int(tw[-1][0]) > 0 and tw[-1][1] == "0" and tw[-1][2] == "0"
print("Tuerwege: " + ("Tueren %s, mit Fehler %s, Pflasterstuecke am Boden %s" % tw[-1] if tw else "keine Zeile"))
# GP-72/GP-76: an keinem Stoss zweier Wege (Weg, Gehweg, Strasse, Steg) ein Strich, Spalt, eine Stufe (auch kein Laternenfuss
# tiefer als der Gehweg), keine Luecke in der Bordsteinkante und kein Loch in der Kante; Gegenproben
# Schere.StossAltFuerProbe (Striche), Fusswege.AnGehwegAltFuerTests (Spalt am Weg vom Steg), Schere.FugeAltFuerProbe (Loch),
# Schere.SockelAltFuerProbe (Laternenfuss Stufe 12 cm), Schere.EckeAltFuerProbe (Luecke)
ws = re.findall(r"Wege-Stoss: Stossstellen (\d+) \(.*?\), mit Strich (\d+), Spalt (\d+), Stufe (\d+), Luecke (\d+), Loch (\d+)", r2)
wegestoss_ok = bool(ws) and int(ws[-1][0]) > 0 and ws[-1][1:] == ("0", "0", "0", "0", "0")
print("Wege-Stoss: " + ("Stossstellen %s, mit Strich %s, Spalt %s, Stufe %s, Luecke %s, Loch %s" % ws[-1] if ws else "keine Zeile"))
# A 1.57.1 (Sammelliste 561, Geschenk schwebt): kein Dreieck eines Modells wird als Schicht geschnitten (Herkunft statt
# Hoehe); Gegenprobe Schere.HerkunftAltFuerProbe (geschnitten > 0)
mo = re.findall(r"Modelle: im Band (\d+), geschnitten (\d+)", r2)
modelle_ok = bool(mo) and int(mo[-1][0]) > 0 and mo[-1][1] == "0"
print("Modelle: " + ("im Band %s, geschnitten %s" % mo[-1] if mo else "keine Zeile"))
# A 1.58.2 (Sammelliste 567, graue Flaeche neben der Weihnachtsbahn): je Stadtteil ein Flicken fuer das Loch im Boden unter
# seinen Schichten, gezeigt solange der Stadtteil nicht geladen ist; Flaeche der Flicken = Flaeche des Lochs (auf 0,01 m2,
# beide Zahlen sind auf zwei Stellen gerundet); Gegenprobe Schere.FlickenAltFuerProbe (Flicken 0)
bf = re.findall(r"Bodenflicken: Stadtteile (\d+), Loch ([\d.]+) m2, Flicken ([\d.]+) m2", r2)
flicken_ok = bool(bf) and int(bf[-1][0]) > 0 and float(bf[-1][1]) > 0 and abs(float(bf[-1][1]) - float(bf[-1][2])) <= 0.01
print("Bodenflicken: " + ("Stadtteile %s, Loch %s m2, Flicken %s m2" % bf[-1] if bf else "keine Zeile"))
# P12-1015 (Boden je Stadtteil, Raster des Nachladens): mehrere Stuecke, Ecken auf den Naehten, keine offene Naht-Ecke (T-Stoss),
# Flaeche der obersten Platte als Summe der Stuecke = als ein Stueck geschnitten (auf 0,01 m2); Gegenprobe Schere.BodenGanzFuerProbe
# (Stuecke 0)
bj = re.findall(r"Boden je Stadtteil: Stuecke (\d+), Naht-Ecken (\d+), offen (\d+), Flaeche Stuecke ([\d.]+) m2, ganz ([\d.]+) m2", r2)
boden_ok = bool(bj) and int(bj[-1][0]) > 1 and int(bj[-1][1]) > 0 and bj[-1][2] == "0" and abs(float(bj[-1][3]) - float(bj[-1][4])) <= 0.01
print("Boden je Stadtteil: " + ("Stuecke %s, Naht-Ecken %s, offen %s, Flaeche Stuecke %s m2, ganz %s m2" % bj[-1] if bj else "keine Zeile"))
# GU-15 Schritt 2 (Nachladen): jeder Stadtteil einzeln mit seinen 8 Nachbarn geschnitten = Bau der ganzen Stadt (Netze, Bodenstuecke,
# Flicken bitgleich, Zahl wie im ganzen Bau); Runde 1 rechnet die Stadt (Runde 2 liest den Zwischenspeicher). Gegenprobe
# Schere.TeilbauOhneNachbarnFuerProbe (ohne Nachbarn: FEHLER)
tb = re.findall(r"Teilbau: (gleich|FEHLER): (\d+) Stadtteile einzeln mit Nachbarn, Netze (\d+)/(\d+) \(ganz (\d+)\), Bodenstuecke (\d+)/(\d+) \(ganz (\d+)\), Flicken (\d+)/(\d+) \(ganz (\d+)\)", r1)
teilbau_ok = bool(tb) and tb[-1][0] == "gleich" and int(tb[-1][1]) > 1 and tb[-1][2] == tb[-1][3] == tb[-1][4] and tb[-1][5] == tb[-1][6] == tb[-1][7] and tb[-1][8] == tb[-1][9] == tb[-1][10]
print("Teilbau: " + (" ".join(tb[-1]) if tb else "keine Zeile"))
# A 1.58.3 (Sammelliste 580, Parks nicht eingelassen): jede Parkflaeche genau auf dem Boden, keine Seite; Gegenprobe
# Schere.ParkAltFuerProbe (ueber dem Boden > 0)
pk = re.findall(r"Parks: Parks (\d+), Flaechenstuecke (\d+), ueber dem Boden (\d+), Seiten (\d+)", r2)
parks_ok = bool(pk) and int(pk[-1][0]) > 0 and int(pk[-1][1]) > 0 and pk[-1][2:] == ("0", "0")
print("Parks: " + ("Parks %s, Flaechenstuecke %s, ueber dem Boden %s, Seiten %s" % pk[-1] if pk else "keine Zeile"))
# P12-1042 (Nico: Boden unter dem Hang wegschneiden): unter den inneren Zellen des Gelaendes kein Boden mehr; Gegenprobe
# Schere.HangAltFuerProbe bzw. GP_HANG_ALT=1 (Boden unter innen > 0)
hg = re.findall(r"Hang: Zellen (\d+), innen (\d+), Boden unter innen (\d+), unter Gelaende (\d+)", r2)
hang_ok = bool(hg) and int(hg[-1][1]) > 0 and hg[-1][2] == "0"
print("Hang: " + ("Zellen %s, innen %s, Boden unter innen %s, unter Gelaende %s" % hg[-1] if hg else "keine Zeile"))
# P12-1042 Punkt 2: Baeume/Dinge am Gelaende, keine Kante rein und wieder raus (tief im Hang stecken ist erlaubt)
hd = re.findall(r"Hang-Dinge: Kanten am Gelaende (\d+), im Hang (\d+), rein und wieder raus (\d+)", r2)
hangdinge_ok = bool(hd) and int(hd[-1][0]) > 0 and hd[-1][2] == "0"
print("Hang-Dinge: " + ("Kanten am Gelaende %s, im Hang %s, rein und wieder raus %s" % hd[-1] if hd else "keine Zeile"))
# P12-1043 H3: Kamera nie im Gelaende (Bereich des Spiels und freie Kamera der Bilderprobe), Gegenprobe GP_KAMERA_HANG_ALT=1
kh = re.findall(r"KAMERA_HANG Zellen (\d+), Spiel: Blicke (\d+), im Gelaende (\d+), gerueckt (\d+); frei: Blicke (\d+), im Gelaende (\d+)", r2)
kamera_ok = bool(kh) and int(kh[-1][0]) > 0 and kh[-1][2] == "0" and kh[-1][5] == "0"
print("Kamera: " + ("Zellen %s, Spiel Blicke %s im Gelaende %s gerueckt %s, frei Blicke %s im Gelaende %s" % kh[-1] if kh else "keine Zeile"))
# GU-23 F3 (kein Bild ueber 400 ms auch beim kalten Start): das exportierte Spiel nutzt die Server-Speicherbereinigung
# (Lernplattform.Godot.csproj, runtimeconfig.json im Export); Godot aus dem Editor (--path) liest sie nicht, dort nur Angabe
sb = re.findall(r"NACHLADEN Speicherbereinigung: (\w+)", r1 + r2)
sb_ok = (not export) or (bool(sb) and all(x == "Server" for x in sb))
print("Speicherbereinigung: " + (", ".join(sb) if sb else "keine Zeile") + (" (Export: Server verlangt)" if export else ""))
ok = sb_ok and teilbau_ok and kamera_ok and hangdinge_ok and hang_ok and boden_ok and parks_ok and flicken_ok and modelle_ok and schere_ok and tuerplatten_ok and tuerwege_ok and wegestoss_ok and (g["weg"] in ("opengl", "vulkan") and g["laeuft"] == "" and g["opengl"] is not None and g["vulkan"] is not None
      and r is not None and r["weg"] == g["weg"] and "plan=Spielen" in r2 and "plan=Messen" not in r2
      and os.path.exists(os.path.join(aus, "pruefsummen.txt")))
print(f"Weg {g['weg']}, OpenGL {g['opengl']}, Vulkan {g['vulkan']}; Runde 2 ohne Messung: {'plan=Spielen' in r2}")
print("ERGEBNIS: " + ("gruen" if ok else "rot"))
sys.exit(0 if ok else 1)
PY
st=$?
python3 -I "$L" "$aus" pruefen; lk=$?
if [ $st = 0 ] && [ $lk = 0 ]; then echo "ERGEBNIS gesamt: gruen"; else echo "ERGEBNIS gesamt: rot"; exit 1; fi
