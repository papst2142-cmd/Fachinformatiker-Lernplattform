#!/bin/bash
# wine.sh <nummer>: Windows-Fassung aus /tmp/aus/Mechs_TP<nummer> unter Wine, aufgebaut wie bei Nico (ArkadeWirt.exe + paket/).
# 1. Pruefungen im fertigen Export: Geisterachse, Licht, Klang, Bestenliste, Bedienung. 2. echtes Spiel ohne Angaben: Mech bleibt ohne Eingabe stehen,
#    Werkstatt, Arena, Kampf, Pause, Beenden mit Zahl 0, danach zweiter Start mit gespeichertem Stand. Endet mit Fehler, wenn etwas nicht stimmt.
# Grenze (Lehre TP1d): Wine mit lavapipe zeigt keine NaN-Punkte echter Grafikkarten und hat keine Geisterachse; darum prueft das Teil 1 rechnerisch (shader, geister).
# Wine nur mit env -i und LD_PRELOAD libm (sonst "free(): invalid pointer"), und ohne dinput8: Godot ruft dort VirtualProtect ohne vierten Wert auf, Wine 9 stuerzt daran ab, Windows nicht.
D=/tmp/aus/Mechs_TP${1:?Nummer fehlt}; which xdotool >/dev/null || apt-get install -y -qq xdotool >/dev/null 2>&1; cd "$D" || exit 1; rot=0
export WE="env -i HOME=/tmp/wh PATH=/usr/bin:/bin WINEPREFIX=/tmp/wh/p WINEDEBUG=-all WINEDLLOVERRIDES=dinput8= LD_PRELOAD=/lib/x86_64-linux-gnu/libm.so.6 VK_ICD_FILENAMES=/opt/lavapipe/lvp_icd.json GALLIVM_PERF=nopt"; mkdir -p /tmp/wh
[ -d /tmp/wh/p/drive_c ] || xvfb-run -a $WE /usr/lib/wine/wine64 wineboot -i >/dev/null 2>&1; $WE /usr/lib/wine/wineserver64 -w      # warten, bis die Einrichtung fertig geschrieben ist: sonst findet der erste Start Vulkan nicht
rm -f /tmp/wh/p_*.txt /tmp/wh/w*.png
pruefe() { $WE timeout 170 /usr/lib/wine/wine64 ArkadeWirt.exe --headless --fixed-fps 60 -- --paket paket --mx pruefen $1 > /tmp/wh/p_$1.txt 2>&1; }
pruefe klang      # misst echte Zeit, darum allein
for q in geister,shader weg,text,abbruch; do
  pruefe $q &
done; wait
# Jeden Knopf im fertigen Export druecken (MX-W26); Werkstatt-Plaetze in drei Gruppen wie pruefen.sh, sonst laeuft der Controller mit 4 Rechenkernen an die 170-s-Grenze (MX-12): Maus, Controller, Finger, Controller am Tablet; hoechstens so viele nebeneinander wie Rechenkerne
knopf() { t=""; g=$1; [ $g = finger ] && t=--touch; [ $g = tablet ] && { t=--touch; g=controller; }; timeout 170 $WE GERAET=$g ${3:+PLATZ=$3} /usr/lib/wine/wine64 ArkadeWirt.exe --headless --fixed-fps 60 -- --paket paket $t --mx pruefen $2 > "/tmp/wh/p_knopf_$1_${2%%,*}_${3%%,*}.txt" 2>&1; }; export -f knopf
for g in maus controller finger tablet; do echo "$g knopftafeln,knopfkampf"; echo "$g knopfarena,knopfkaempfe"; echo "$g knopfwerkstatt rahmen,unten,motor,steuerung,zielhilfe"; echo "$g knopfwerkstatt arm0,arm1"; echo "$g knopfwerkstatt schulter0,schulter1,modul,panzer"; done > /tmp/wh/knopf.txt; echo "maus knopfgegen" >> /tmp/wh/knopf.txt
xargs -P $(nproc) -L1 bash -c 'knopf $0 $1 $2' < /tmp/wh/knopf.txt
cat /tmp/wh/p_*.txt | grep -aE "^GUT|^    |^FEHLER|PRUEFUNG|SCRIPT ERROR"; [ "$(cat /tmp/wh/p_*.txt | grep -acE 'PRUEFUNG .*: 0 Fehler')" = 24 ] || { echo "FEHLER Pruefungen im Export"; rot=1; }
$WE /usr/lib/wine/wineserver64 -k; $WE /usr/lib/wine/wineserver64 -w      # der Wine-Dienst von oben laeuft ohne Bildschirm, damit faende das Fenster kein Vulkan
cat > /tmp/wh/s.sh <<'S'
openbox > /dev/null 2>&1 & sleep 2; python3 /home/user/fachinformatiker-lernplattform/werkzeuge/godot/fenster_x.py atome      # ARK-105: Schliessen nur mit fenster_x.py altf4 (Fenstermanager noetig), nie xdotool
start(){ $WE DISPLAY=$DISPLAY XAUTHORITY=$XAUTHORITY /usr/lib/wine/wine64 ArkadeWirt.exe --resolution 1280x720 --position 0,0 --log-file "Z:\\tmp\\wh\\spiel_$1.log" -- --paket paket > /tmp/wh/aus_$1.log 2>&1 & p=$!; for i in $(seq 60); do sleep 1; xdotool search --onlyvisible --name . >/dev/null 2>&1 && break; done; echo "Fenster nach $i s"; sleep ${VOR:-15}; }
b(){ import -window root /tmp/wh/w$1.png; }
k(){ xdotool mousemove $1 $2; sleep 1; xdotool mousedown 1; sleep 0.5; xdotool mouseup 1; }
ende(){ for i in $(seq 40); do kill -0 $p 2>/dev/null || break; sleep 1; done; if kill -0 $p 2>/dev/null; then echo "FEHLER laeuft noch"; kill $p; else wait $p; z=$?; [ $z = 0 ] && echo "GUT Ende mit Zahl 0" || echo "FEHLER Ende mit Zahl $z"; fi; }
start 1; b 1_start; xdotool key Return; sleep 8; b 2_werkstatt_a; sleep 10; b 2_werkstatt_b
r=$(compare -metric RMSE -crop 520x380+480+70 /tmp/wh/w2_werkstatt_a.png /tmp/wh/w2_werkstatt_b.png null: 2>&1 | sed 's/.*(\(.*\)).*/\1/'); awk "BEGIN{exit !($r<0.06)}" && echo "GUT Mech steht 10 s ohne Eingabe, Unterschied $r" || echo "FEHLER Mech bewegt sich ohne Eingabe, Unterschied $r"
k 1131 670; sleep 6; b 3_gegner; xdotool key Return; sleep 20; xdotool keydown w mousedown 1; sleep 8; b 4_kampf; xdotool keyup w mouseup 1; xdotool key Escape; sleep 8; b 5_pause
for i in 1 2 3 4 5 6 7 8; do xdotool key Down; sleep 0.5; done; sleep 2; b 6_beenden; xdotool key Return; ende      # JR-37: "Spiel beenden" beendet das Programm selbst (kein grauer Endbildschirm mehr), darum hier kein Schliessen
if [ -z "$KURZ" ]; then start 2; b 7_zweiter_start; xdotool key Return; sleep 6; xdotool key Escape; sleep 5; for i in 1 2 3 4 5 6 7; do xdotool key Down; sleep 0.5; done; b 8_pause; python3 /home/user/fachinformatiker-lernplattform/werkzeuge/godot/fenster_x.py altf4 $p || echo "FEHLER altf4 nicht gesendet"; ende; fi
S
timeout ${TO:-280} xvfb-run -a -s "-screen 0 1280x720x24 -noreset" bash /tmp/wh/s.sh | tee /tmp/wh/ablauf.txt; grep -q "^FEHLER" /tmp/wh/ablauf.txt && rot=1; [ "$(grep -c 'Ende mit Zahl 0' /tmp/wh/ablauf.txt)" = $([ -z "$KURZ" ] && echo 2 || echo 1) ] || rot=1
grep -ahiE "error|leak|exception" /tmp/wh/spiel_*.log /tmp/wh/aus_*.log | cut -c1-220 | sort -u | head -15
find /tmp/wh/p -path '*arkade_mechs*' -type f | sed 's/.*app_userdata/app_userdata/'; [ $rot = 0 ] && echo "WINE GRUEN" || { echo "WINE ROT"; exit 1; }
