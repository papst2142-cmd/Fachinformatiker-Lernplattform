#!/bin/bash
# wine.sh <nummer>: Windows-Fassung unter Wine. 1. Rechenpruefungen im Export, 2. echtes Spiel ohne Angaben mit Bildern und Tasten bis zum Beenden ueber die Pause.
# Wine nur mit env -i und LD_PRELOAD libm (sonst "free(): invalid pointer"), und ohne dinput8: Godot ruft dort VirtualProtect ohne vierten Wert auf, Wine 9 stuerzt daran ab, Windows nicht.
D=/tmp/aus/Mechs_TP$1; E=Mechs_TP$1.exe; which xdotool >/dev/null || apt-get install -y -qq xdotool >/dev/null 2>&1; cd $D || exit 1
export WE="env -i HOME=/tmp/wh PATH=/usr/bin:/bin WINEPREFIX=/tmp/wh/p WINEDEBUG=-all WINEDLLOVERRIDES=dinput8= LD_PRELOAD=/lib/x86_64-linux-gnu/libm.so.6 VK_ICD_FILENAMES=/opt/lavapipe/lvp_icd.json GALLIVM_PERF=nopt"; mkdir -p /tmp/wh; export E
[ -d /tmp/wh/p/drive_c ] || xvfb-run -a $WE /usr/lib/wine/wine64 wineboot -i >/dev/null 2>&1; $WE /usr/lib/wine/wineserver64 -w      # warten, bis die Einrichtung fertig geschrieben ist: sonst findet der erste Start Vulkan nicht
$WE timeout 100 /usr/lib/wine/wine64 $E --headless --fixed-fps 60 -- pruefen energie,text,emp,schwert 2>&1 | grep -aE "^GUT|^FEHLER|PRUEFUNG|ERROR"
cat > /tmp/wh/s.sh <<'S'
$WE DISPLAY=$DISPLAY XAUTHORITY=$XAUTHORITY /usr/lib/wine/wine64 $E --log-file 'Z:\tmp\aus\godot.log' > /tmp/aus/wine.log 2>&1 & p=$!
b(){ import -window root /tmp/aus/w$1.png; }
for i in $(seq 40); do sleep 1; xdotool search --name Mechs >/dev/null 2>&1 && break; done; echo "Fenster nach $i s"; sleep ${VOR:-15}; b 1; xdotool key Return; sleep 8; b 2
k(){ xdotool mousemove $1 $2; sleep 1; xdotool mousedown 1; sleep 0.5; xdotool mouseup 1; }
k 1131 675; sleep 5; b 5; k 290 627; sleep 25; xdotool keydown w mousedown 1; sleep 8; b 6; xdotool keyup w mouseup 1      # Arena, erster Gegner, laufen und schiessen
xdotool key Escape; sleep 8; b 3; for i in 1 2 3 4 5 6 7 8; do xdotool key Down; sleep 0.5; done; sleep 3; b 4; xdotool key Return
for i in $(seq 30); do kill -0 $p 2>/dev/null || break; sleep 1; done; if kill -0 $p 2>/dev/null; then echo "laeuft noch"; kill $p; else wait $p; echo "Ende mit Zahl $?"; fi
S
timeout ${TO:-170} xvfb-run -a -s "-screen 0 1280x720x24" bash /tmp/wh/s.sh; grep -aiE "error|warn|vulkan|leak" /tmp/aus/godot.log /tmp/aus/wine.log | cut -c1-220 | sort -u | head -15
