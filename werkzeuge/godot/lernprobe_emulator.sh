#!/bin/bash
# A 1.67.6 (Weisung EE-W8 A1-A5): Emulator-Probe der Lern-Probe, wie Nico sie aus den Optionen oeffnet (Uebergabe lern_probe).
# Die App startet mit "--ei godot_lernprobe 7" sieben Runden (GodotSpielStart.LernProbeRunden); dieses Skript beendet jede Runde
# auf einem anderen Weg und prueft, dass die Probe sauber endet (Ende-Datei, App wieder vorn, derselbe App-Prozess) und ihre
# Messzeile in godot_start.log steht:
#   1 taste_start   Zurueck-Taste auf dem Startbildschirm                -> Ende, Messzeile "stand":"ende"
#   2 taste_lernen  "Lernen", Zurueck-Taste (-> Startbildschirm), Zurueck -> Ende
#   3 knopf         "Lernen", Bildlauf (Wischen), Knopf "Zurueck zur App"   -> Ende, Messzeile mit rollen_bilder > 0
#   4 beenden       "Lernen", "Programm beenden" in der Seitenleiste        -> Ende
#   5 geste         einmal vom linken Rand wischen (Zurueck-Geste) auf dem Startbildschirm, Leisten wie in der App -> Ende
#   6 hart          Prozess ":spiel" hart beenden (kill -9)                  -> Messzeile "stand":"laufend" trotzdem da
#   7 geste_gegenprobe  wie 5 (muss "bereit" melden), aber die App startet den Godot-Teil ohne "--leisten-wie-app" (Leisten ausgeblendet wie A 1.67.4):
#                   der eine Wisch zeigt nur die Leisten, die Probe endet NICHT (Beleg der Ursache), danach hart beendet
# Alle Runden laufen mit Gestensteuerung (wie am Lenovo).
# Gegen einen Stand ohne die Zeilen "LERNPROBE bereit ..." (A 1.67.4) laeuft es auch (Gegenprobe): dann wird nach fester Wartezeit
# gedrueckt, Runden ohne Lage der Knoepfe heissen "nicht pruefbar", eine Runde, die nicht endet, wird nach 90 s hart beendet.
#   lernprobe_emulator.sh <apk> <paketname> <ausgabeordner>
set -uo pipefail
apk=$1; pkg=$2; aus=$3; n=7
mkdir -p "$aus"
wurzel=nein; adb root > /dev/null 2>&1 && sleep 3 && adb wait-for-device && [ "$(adb shell id -u | tr -d '\r')" = 0 ] && wurzel=ja
echo "== adb root: $wurzel"
adb install -r "$apk" > "$aus/install.txt" 2>&1; cat "$aus/install.txt"
# Gestensteuerung wie am Lenovo fuer ALLE Runden, vor dem Start der App: ein Wechsel mitten im Lauf erzeugt Spiel- und App-Activity
# neu (Lauf 51628855517: "spiel_start" zweimal in derselben pid, "lernprobe_nicht_gestartet", Runde haengt) und waere kein
# Beleg fuer die Geste. Zurueck-Taste (keyevent 4) und Tippen wirken in beiden Modi.
adb shell cmd overlay enable com.android.internal.systemui.navbar.gestural > /dev/null 2>&1 || true
adb shell settings put secure immersive_mode_confirmations confirmed > /dev/null 2>&1 || true
# Bildschirm wie Nicos Lenovo TB311FU (1280 x 800, quer): auf dem Standard-Emulator (640 x 320) war die Lernseite breiter als das
# Fenster und der Bildlauf nur 74 Bildpunkte hoch (Lauf 51635151491, Runde 3: rollen_bilder 0); vor dem Start der App gesetzt
adb shell wm size 800x1280 > /dev/null 2>&1 || true
sleep 6
echo "== navigation_mode=$(adb shell settings get secure navigation_mode | tr -d '\r') (2 = Gesten)"
groesse=$(adb shell wm size | tr -d '\r' | grep -oE '[0-9]+x[0-9]+' | tail -n 1)
echo "== wm size: $(adb shell wm size | tr -d '\r' | tr '\n' ' ') density: $(adb shell wm density | tr -d '\r' | tr '\n' ' ')"; breite=${groesse%x*}; hoehe=${groesse#*x}
echo "== Bildschirm: ${breite}x${hoehe}, Android $(adb shell getprop ro.build.version.release | tr -d '\r')"
adb logcat -c
akt=$(adb shell cmd package resolve-activity --brief -c android.intent.category.LAUNCHER $pkg | tail -n 1 | tr -d '\r')
adb shell am start -n "$akt" --ei godot_lernprobe $n
log() { adb logcat -d -s LPSPIEL:I godot:I 2>/dev/null | tr -d '\r'; }
# nur die Zeilen ab dem Start der laufenden Runde $r (Zaehlen ueber alle Runden war falsch: ein Neustart nach "hart" verschob es)
logr() { log | sed -n "/lernprobe_start runde=$r\$/,\$p"; }
# wartet bis Zeile Nummer $2 (1-basiert) mit Muster $1 da ist, hoechstens $3 s; gibt sie aus
warte_zeile() {
  local s=$SECONDS z
  while [ $((SECONDS - s)) -lt "$3" ]; do
    z=$(log | grep -E "$1" | sed -n "${2}p")
    [ -n "$z" ] && { echo "$z"; return 0; }
    sleep 1
  done
  return 1
}
warte_r() {
  local s=$SECONDS z
  while [ $((SECONDS - s)) -lt "$3" ]; do
    z=$(logr | grep -E "$1" | sed -n "${2}p")
    [ -n "$z" ] && { echo "$z"; return 0; }
    sleep 1
  done
  return 1
}
# Mitte eines Rechtecks "x y b h" hinter dem Wort $2 in Zeile $1
mitte() { echo "$1" | grep -oE "$2 [0-9]+ [0-9]+ [0-9]+ [0-9]+" | head -n 1 | awk '{print int($2 + $4 / 2), int($3 + $5 / 2)}'; }
tippen() { [ -n "$1" ] || return 1; adb shell input tap $1; }
spielpid() { adb shell pidof "$pkg:spiel" 2>/dev/null | tr -d '\r' | awk '{print $1}'; }
apppid_vorher=""
for r in $(seq 1 $n); do
  art=$(echo "taste_start taste_lernen knopf beenden geste hart geste_gegenprobe" | cut -d ' ' -f $r)
  warte_zeile "lernprobe_start runde=$r" 1 300 > /dev/null || { echo "RUNDE $r ($art): kein Start"; break; }
  [ -z "$apppid_vorher" ] && apppid_vorher=$(adb shell pidof $pkg | tr -d '\r' | awk '{print $1}')
  # Zeile "LERNPROBE bereit seite=start" dieser Runde (= r-te) oder, ohne sie (alter Stand), feste Wartezeit
  start=$(warte_r "LERNPROBE bereit seite=start" 1 90)
  [ -n "$start" ] || { echo "RUNDE $r ($art): keine Zeile 'bereit' (alter Stand?), warte 40 s"; sleep 40; }
  sleep 2
  adb exec-out screencap -p > "$aus/runde${r}_start.png" 2>/dev/null || true
  geprueft=ja
  lernen_seite() {
    tippen "$(mitte "$start" lernen)" || return 1
    lz=$(warte_r "LERNPROBE bereit seite=lernen" 1 60) || return 1
    sleep 2; adb exec-out screencap -p > "$aus/runde${r}_lernen.png" 2>/dev/null || true
  }
  case $art in
    taste_start) adb shell input keyevent KEYCODE_BACK ;;
    taste_lernen)
      if [ -n "$start" ] && lernen_seite; then
        adb shell input keyevent KEYCODE_BACK
        warte_r "LERNPROBE seite=start" 1 20 > /dev/null && echo "RUNDE $r: Zurueck -> Startbildschirm" || echo "RUNDE $r: FEHLER Zurueck blieb auf der Lernseite"
        sleep 2; adb exec-out screencap -p > "$aus/runde${r}_zurueck.png" 2>/dev/null || true
        adb shell input keyevent KEYCODE_BACK
      else geprueft=nicht_pruefbar; adb shell input keyevent KEYCODE_BACK; fi ;;
    knopf)
      if [ -n "$start" ] && lernen_seite; then
        # Bildlauf im Fragen-Lernen: sechsmal wischen (hoch und runter), wie ein Finger (300 ms je Zug)
        read -r rx ry rb rh <<< "$(echo "$lz" | grep -oE "rollen [0-9]+ [0-9]+ [0-9]+ [0-9]+" | awk '{print $2, $3, $4, $5}')"
        # Rechtecke sind fensterbezogen, adb input bildschirmbezogen: Lage des Fensters dazu (Zeile "lage x y")
        read -r fx fy <<< "$(echo "$lz" | grep -oE " lage -?[0-9]+ -?[0-9]+" | awk '{print $2, $3}')"
        echo "RUNDE $r: Lernseite $(echo "$lz" | grep -oE "rollen [0-9 ]+rollen_max [0-9]+ fenster [0-9]+ [0-9]+ lage -?[0-9]+ -?[0-9]+")"
        if [ -n "${rh:-}" ]; then
          # Zuege in der oberen Haelfte: unten steht das Antwortfeld (TextEdit behaelt den Finger wie jedes Eingabefeld; Lauf 51644528196:
          # der Zug nach oben begann dort, der nach unten stiess oben an, darum rollte nichts)
          x=$((rx + rb / 2 + ${fx:-0})); o=$((ry + rh / 10 + ${fy:-0})); u=$((ry + rh * 2 / 5 + ${fy:-0}))
          for i in 1 2 3; do adb shell input swipe $x $u $x $o 300; sleep 0.5; adb shell input swipe $x $o $x $u 300; sleep 0.5; done
        fi
        sleep 1; adb exec-out screencap -p > "$aus/runde${r}_gerollt.png" 2>/dev/null || true
        tippen "$(mitte "$lz" zurueck_zur_app)"
      else geprueft=nicht_pruefbar; adb shell input keyevent KEYCODE_BACK; fi ;;
    beenden)
      if [ -n "$start" ] && lernen_seite; then tippen "$(mitte "$lz" programm_beenden)"
      else geprueft=nicht_pruefbar; adb shell input keyevent KEYCODE_BACK; fi ;;
    geste|geste_gegenprobe)
      # EIN Wisch vom linken Rand (wie Nico am Lenovo); Mitte der kurzen Seite liegt in Hoch- und Querlage auf dem Bildschirm
      sleep 2
      echo "RUNDE $r: Leisten $(logr | grep -E 'LEISTEN nach=' | tail -n 1 | grep -oE 'sichtbar=[a-z]+( gegenprobe=ja)?( wie_app=ja)?')"
      kurz=$(( breite < hoehe ? breite : hoehe ))
      adb shell input swipe 2 $((kurz / 2)) 300 $((kurz / 2)) 250; sleep 1.5
      adb exec-out screencap -p > "$aus/runde${r}_wisch.png" 2>/dev/null || true
      leisten=$(logr | grep -E 'LEISTEN nach=' | tail -n 1 | grep -oE 'sichtbar=[a-z]+' | head -n 1)
      if warte_r "LERNPROBE zurueck_taste" 1 15 > /dev/null; then echo "RUNDE $r: Geste kam an (zurueck_taste)"; geste=an
      else echo "RUNDE $r: Geste kam NICHT an"; geste=nicht; fi ;;
    hart)
      sleep 12; p=$(spielpid); echo "RUNDE $r: kill -9 $p"; [ -n "$p" ] && adb shell kill -9 "$p" ;;
  esac
  # Ende der Runde abwarten; haengt sie (Probe endet nicht), nach 90 s hart beenden und das festhalten
  if ! warte_zeile "lernprobe_runde=$r " 1 90 > /dev/null; then
    if [ "$art" = geste_gegenprobe ]; then echo "RUNDE $r ($art): endet nicht (erwartet: Geste kommt ohne --leisten-wie-app nicht an), hart beendet"
    else echo "RUNDE $r ($art): FEHLER endet nicht von selbst, hart beendet"; echo "haengt $r" >> "$aus/haengt.txt"; fi
    adb exec-out screencap -p > "$aus/runde${r}_haengt.png" 2>/dev/null || true
    for k in 1 2 3; do p=$(spielpid); [ -n "$p" ] && adb shell kill -9 "$p"; sleep 8; done
    warte_zeile "lernprobe_runde=$r " 1 60 > /dev/null || true
  fi
  # Kein Nachkillen nach dem Ende der Runde: die Zeile "lernprobe_runde=$r" kommt erst, wenn die App die Runde abgeschlossen hat; ein
  # Godot-Teil danach gehoert schon zur naechsten Runde (Lauf 51635151491: das Nachkillen traf Runde 7, darum fehlte ihre "bereit"-Zeile)
  echo "$r $art $geprueft bereit=$([ -n "$start" ] && echo ja || echo nein) geste=${geste:--} ${leisten:-sichtbar=-}" >> "$aus/runden.txt"
  geste=""; leisten=""
  sleep 2
  adb exec-out screencap -p > "$aus/runde${r}_danach.png" 2>/dev/null || true
done
warte_zeile "probe_fertig lernprobe=" 1 60 > /dev/null || true
apppid_nachher=$(adb shell pidof $pkg | tr -d '\r' | awk '{print $1}')
adb logcat -d > "$aus/logcat.txt" 2>/dev/null
adb shell run-as $pkg sh -c 'cat files/.local/share/Fachinformatiker-Lernplattform/godot/godot_start.log' > "$aus/godot_start.log" 2>/dev/null || true
echo "== LPSPIEL und LERNPROBE"; grep -E "LPSPIEL|LERNPROBE|lernprobe" "$aus/logcat.txt" | grep -v "LEISTEN nach=" | cut -c1-600
echo "== Fehler der Probe (Auszug)"; grep -E "LERNPROBE .*fehler|ERROR|Exception|USER ERROR" "$aus/logcat.txt" | grep -iE "godot|lernprobe" | cut -c1-400 | head -40
python3 -I - "$aus/logcat.txt" "$aus/runden.txt" "$apppid_vorher" "$apppid_nachher" <<'PY'
import json, re, sys
t = open(sys.argv[1], encoding="utf-8", errors="replace").read()
runden = [z.split(" ") for z in open(sys.argv[2], encoding="utf-8").read().splitlines()] if len(sys.argv) > 2 else []
ok = sys.argv[3] != "" and sys.argv[3] == sys.argv[4] and len(runden) == 7
print(f"App-Prozess vorher {sys.argv[3]} nachher {sys.argv[4]}: {'gleich' if ok else 'ANDERS'}")
for nr, art, geprueft, *mehr in runden:
    extra = dict(x.split("=", 1) for x in mehr if "=" in x)
    geprueft = geprueft.replace("nicht_pruefbar", "nicht pruefbar")
    m = re.search(rf"lernprobe_runde={nr} ms=(\d+) gestartet=(\S+) ende=(\S+)", t)
    z = re.search(rf"lernprobe_messzeile runde={nr} (.*)", t)
    zeile = z.group(1).strip() if z else "-"
    messung = {}
    if zeile.startswith("Lern-Probe "):
        try:
            messung = json.loads(zeile[len("Lern-Probe "):])
        except ValueError:
            pass
    stand = messung.get("stand", "-")
    soll = "laufend" if art in ("hart", "geste_gegenprobe") else "ende"
    gut = bool(m) and stand == soll and (m.group(3) == ("False" if soll == "laufend" else "True"))
    if art == "knopf":
        gut = gut and messung.get("rollen_bilder", 0) > 0
    # Geste: der Godot-Teil muss bereit gewesen sein; mit Leisten wie die App kommt der eine Wisch an, ohne (Gegenprobe) nicht
    if art == "geste":
        gut = gut and extra.get("bereit") == "ja" and extra.get("geste") == "an" and extra.get("sichtbar") == "ja"
    if art == "geste_gegenprobe":
        gut = gut and extra.get("bereit") == "ja" and extra.get("geste") == "nicht" and extra.get("sichtbar") == "nein"
    urteil = "ok" if gut else ("nicht pruefbar" if geprueft != "ja" else "ROT")
    if geprueft == "ja":
        ok = ok and gut
    werte = {k: messung[k] for k in messung if k.startswith("rollen_") or k in ("beruehrungen", "zug_px", "bilder_je_s_mittel", "bilder_je_s_min", "sekunden", "schreiben_n", "schreiben_ms_max")}
    print(f"LERNPROBE_EMULATOR runde={nr} art={art} ende_datei={m.group(3) if m else '-'} ms={m.group(1) if m else '-'} stand={stand} (soll {soll}) {json.dumps(extra, ensure_ascii=False)} -> {urteil} {json.dumps(werte, ensure_ascii=False)}")
print("ERGEBNIS: " + ("gruen" if ok else "rot"))
sys.exit(0 if ok else 1)
PY
