#!/bin/bash
# Weisung EE-W1 (gemeinsame Oberflaechen-Probe, Android-Emulator Tablet): je n Laeufe Werkzeug (eigen/godot abwechselnd) und Lernen,
# alle gezaehlt (keiner verworfen oder wiederholt), dazu Bilder von Hand-Modus, Bildschirmtastatur und eine TalkBack-Probe.
#   emulator.sh <ansicht.apk> <spiel.apk> <n> <ausgabeordner> [<app.apk>]
# EE-W5: Punkt 2 Bildschirmtastatur durch echtes Tippen (die Probe nennt das Feld, adb shell input tap), Punkt 1 Bildpaare
# heutige App | Godot im Tablet (App = <app.apk>, heutige Lernplattform x86_64, bedient ueber Texterkennung ocr.py).
# Start je Lauf: am start -S -W ... --es ee_args "<argumente mit Komma>" (Godot 4.8 entfernt command_line_params aus dem Start
# von aussen, Lauf 5; die Probe liest ee_args selbst, ProbeArgumente.cs);
# Ergebnis = Zeile OBERFLAECHENPROBE {json} bzw. LERNPROBE {json} aus logcat (Tag godot). Fehlt sie nach 180 s: Lauf rot.
# Haengt alle Ergebnisse an <ausgabeordner>/emulator.jsonl an; Rueckgabe 1, wenn ein Lauf ohne Ergebnis blieb.
set -uo pipefail
ansicht=$1; spiel=$2; n=$3; aus=$4; app=${5:-}
hier=$(cd "$(dirname "$0")" && pwd)
mkdir -p "$aus"; jsonl="$aus/emulator.jsonl"; : > "$jsonl"
fehler=0
for apk in "$ansicht" "$spiel"; do adb install -r "$apk" 2>&1 | tail -n 1; done
adb shell settings put secure immersive_mode_confirmations confirmed > /dev/null 2>&1 || true
adb logcat -G 16M > /dev/null 2>&1 || true
# Lauf 7: Bildschirmtastatur blieb zu (Hoehe 0, mInputShown=false): das Emulator-Geraet hat eine Hardware-Tastatur, dann zeigt
# Android die Bildschirmtastatur nur mit dieser Einstellung (wie ein Tablet ohne angesteckte Tastatur)
adb shell settings put secure show_ime_with_hard_keyboard 1 > /dev/null 2>&1 || true
# Godot zeigt die Bildschirmtastatur nie, solange Android eine Hardware-Tastatur meldet (GodotEditText.showKeyboard kehrt bei
# hasHardwareKeyboard sofort zurueck). Der Emulator meldet immer eine (Laeufe 51494307134 und 51498595813: auch mit hw.keyboard=no
# und ohne Deckel "keysexposed-qwerty"); das echte Tablet hat keine. Die Zeile belegt den Zustand je Lauf.
echo "Tastatur laut Android: $(adb shell am get-config 2>/dev/null | tr -d '\r' | grep -oE 'keys[a-z]+-(nokeys|qwerty|12key)' | head -n 1)"
echo "Bildschirmtastatur trotz Hardware-Tastatur: $(adb shell settings get secure show_ime_with_hard_keyboard | tr -d '\r')"
adb shell wm size | tr -d '\r'; adb shell wm density | tr -d '\r'
# Die Godot-Exporte haben kein Startsymbol (show_in_app_library=false, sie laufen sonst in der App): Activity aus dumpsys
# (Lauf 1 der Probe: "No activity found" ueber die Kategorie LAUNCHER)
akt() { adb shell dumpsys package "$1" | tr -d '\r' | grep -oE "$1/[A-Za-z0-9_.]+" | sort -u | grep -m 1 -E "/com.godot.game.GodotApp$" || adb shell dumpsys package "$1" | tr -d '\r' | grep -oE "$1/[A-Za-z0-9_.]+" | head -n 1; }
for p in io.github.papst2142cmd.stadtbau.ansicht io.github.papst2142cmd.lernplattform.spiel; do
  echo "Activities von $p:"; adb shell dumpsys package "$p" | tr -d '\r' | grep -oE "$p/[A-Za-z0-9_.]+" | sort -u
done
A_ANSICHT=$(akt io.github.papst2142cmd.stadtbau.ansicht); A_SPIEL=$(akt io.github.papst2142cmd.lernplattform.spiel)
echo "Activities: $A_ANSICHT / $A_SPIEL"
{ [ -n "$A_ANSICHT" ] && [ -n "$A_SPIEL" ]; } || { echo "FEHLER: Activity nicht gefunden"; exit 1; }
starten() { # $1 Activity, $2 Parameter (Komma-Liste)
  adb shell am force-stop "${1%%/*}"; adb logcat -c
  adb shell am start -S -W -n "$1" --es ee_args "$2" | tr -d '\r' | grep -E "TotalTime|WaitTime|Status" | tr '\n' ' '; echo
}
warten() { # $1 Muster, $2 Sekunden -> Zeile auf stdout
  local bis=$((SECONDS + $2)) z=""
  while [ $SECONDS -lt $bis ]; do
    z=$(adb logcat -d -v raw -s godot:I 2>/dev/null | grep -aoE "$1.*" | tail -n 1 | tr -d '\r')
    [ -n "$z" ] && { echo "$z"; return 0; }
    sleep 1
  done
  return 1
}
lauf() { # $1 Name, $2 Activity, $3 Parameter, $4 Kennwort der Zeile
  local z
  starten "$2" "$3"
  if z=$(warten "^$4 \{" 180); then
    echo "${z#"$4 "}" | python3 -I -c 'import json,sys; d=json.loads(sys.stdin.read()); d["system"]="Android-Emulator"; print(json.dumps(d))' >> "$jsonl"
    echo "Lauf $1: $(tail -n 1 "$jsonl" | cut -c1-240)"
  else
    echo "FEHLER: Lauf $1 ohne Ergebnis"; adb logcat -d > "$aus/lauf_$1.logcat.txt"
    # Lauf 3: das Ende des Protokolls zeigte nur Systemzeilen; jetzt die Zeilen von Godot, Start und Abstuerzen
    grep -aiE "godot|AndroidRuntime|FATAL|START u0|Displayed|ActivityTaskManager" "$aus/lauf_$1.logcat.txt" | grep -v SwiftShader | tail -n 40; fehler=1
    [ "$1" = "1-eigen" ] && { echo "FEHLER: schon der erste Lauf ohne Ergebnis, Abbruch (keine 30 gleichen Fehlversuche)"; exit 1; }
  fi
}
for i in $(seq 1 "$n"); do
  lauf "$i-eigen" "$A_ANSICHT" "--oberflaechenprobe,--weg,eigen" OBERFLAECHENPROBE
  lauf "$i-godot" "$A_ANSICHT" "--oberflaechenprobe,--weg,godot" OBERFLAECHENPROBE
  lauf "$i-lernen" "$A_SPIEL" "--lernstart,--messen" LERNPROBE
done
# Hand-Modus (keine Messung): Bilder, Bildschirmtastatur (Hoehe aus Godot und Zustand des Eingabedienstes), TalkBack-Probe
hand() { # $1 Name, $2 Activity, $3 Parameter, $4 Muster "bereit"
  starten "$2" "$3"
  if { [ -z "$4" ] && sleep 15 && : > "$aus/hand_$1.txt"; } || warten "$4" 120 > "$aus/hand_$1.txt"; then
    sleep 3
    adb exec-out screencap -p > "$aus/hand_$1.png"
    adb logcat -d -v raw -s godot:I | grep -aE "OBERFLAECHENPROBE|LERNPROBE" | tr -d '\r' >> "$aus/hand_$1.txt"
    adb shell dumpsys input_method | grep -E "mInputShown|mIsInputViewShown|mImeWindowVis" | tr -d '\r' >> "$aus/hand_$1.txt"
    adb shell uiautomator dump /sdcard/ui.xml > /dev/null 2>&1 && adb exec-out cat /sdcard/ui.xml > "$aus/hand_$1.ui.xml"
    echo "Hand $1: $(tr '\n' ' ' < "$aus/hand_$1.txt" | cut -c1-300)"
  else echo "FEHLER: Hand $1 ohne Bereit-Zeile"; adb logcat -d > "$aus/hand_$1.logcat.txt"; fehler=1; fi
}
for weg in eigen godot; do
  hand "werkzeug_${weg}_hell" "$A_ANSICHT" "--oberflaechenprobe,--weg,$weg,--hand" "OBERFLAECHENPROBE hand"
  hand "werkzeug_${weg}_dunkel" "$A_ANSICHT" "--oberflaechenprobe,--weg,$weg,--hand,--dunkel" "OBERFLAECHENPROBE hand"
  hand "werkzeug_${weg}_dialog" "$A_ANSICHT" "--oberflaechenprobe,--weg,$weg,--hand,--dialog" "OBERFLAECHENPROBE hand"
done
hand lernen_start "$A_SPIEL" "--lernstart" ""
hand lernen_frage_hell "$A_SPIEL" "--lernstart,--lernen,--markieren" "LERNPROBE hand"
hand lernen_frage_dunkel "$A_SPIEL" "--lernstart,--lernen,--dunkel" "LERNPROBE hand"
# EE-W5 Punkt 2: Bildschirmtastatur durch echtes Tippen ins Feld (Lauf 7/8: GrabFocus aus dem Programm oeffnet sie in Godot 4.8 nicht)
echo "Eingabedienste: $(adb shell ime list -s | tr -d '\r' | tr '\n' ' ') Vorgabe: $(adb shell settings get secure default_input_method | tr -d '\r')"
ime_spur() { # $1 Name: Zeilen von ImeTracker und InputMethodManager seit dem Tippen
  adb logcat -d 2>/dev/null | tr -d '\r' | grep -E "ImeTracker|InputMethodManager|IMMS|GodotEditText|showSoftInput" \
    | grep -vE "SwiftShader|ANGLE" | tail -n 12 | sed "s/^/Tippen $1 Spur: /"
}
# Gegenprobe: ein Textfeld von Android selbst (Suche der Einstellungen); oeffnet sich hier keine Tastatur, liegt es am Emulator
adb logcat -c > /dev/null 2>&1 || true
adb shell am start -a com.android.settings.action.SETTINGS_SEARCH > /dev/null 2>&1 \
  || adb shell am start -a android.search.action.GLOBAL_SEARCH > /dev/null 2>&1 || true
sleep 6
adb exec-out screencap -p > "$aus/tippen_gegenprobe_android.png"
echo "Tippen gegenprobe_android: $(adb shell dumpsys window | tr -d '\r' | grep -m1 mCurrentFocus | tr -s ' ') | $(adb shell dumpsys input_method | grep -E "mInputShown|mImeWindowVis" | tr -d '\r' | tr -s ' ' | tr '\n' ' ')"
ime_spur gegenprobe_android
adb shell input keyevent KEYCODE_HOME; sleep 2
tippen() { # $1 Name, $2 Activity, $3 Parameter, $4 Kennwort
  local z x y w h rest
  starten "$2" "$3"
  if z=$(warten "^$4 feld " 120); then
    read -r x y w h rest <<< "${z#"$4 feld "}"
    echo "Tippen $1: Feld $x $y $w $h ($rest) -> tap $((x + w / 2)) $((y + h / 2))"
    adb logcat -c > /dev/null 2>&1 || true
    adb shell input tap $((x + w / 2)) $((y + h / 2))
    # Lauf 51524579925 (und 5, 10): die Probe wartet selbst bis 30 s auf die Tastatur und dann 60 Bilder; mit 600 Karten und
    # offenem Fenster zeichnet der Emulator (SwiftShader) langsam, 60 s Wartezeit hier waren kuerzer als die Probe selbst.
    # Jetzt 150 s und die gemessene Zeit vom Tippen bis zur Zeile ins Protokoll
    local t0=$SECONDS
    if z=$(warten "^$4 Tastatur:" 150); then
      echo "Tippen $1: Zeile nach $((SECONDS - t0)) s"
      sleep 2
      adb exec-out screencap -p > "$aus/tippen_$1.png"
      echo "Tippen $1: $z | $(adb shell dumpsys input_method | grep -E "mInputShown|mImeWindowVis" | tr -d '\r' | tr -s ' ' | tr '\n' ' ')"
      # Lauf 51481000419: Hoehe 0 trotz Fokus; Androids eigene Spur der Tastatur-Anfrage (ImeTracker nennt Grund und Stufe)
      ime_spur "$1"
    else echo "FEHLER: Tippen $1 ohne Tastatur-Zeile nach $((SECONDS - t0)) s; letzte Zeilen: $(adb logcat -d -v time -s godot:I 2>/dev/null | tail -n 4 | tr -d '\r' | tr '\n' '|' | cut -c1-500)"; fehler=1; fi
  else echo "FEHLER: Tippen $1 ohne Feld-Zeile"; adb logcat -d > "$aus/tippen_$1.logcat.txt"; fehler=1; fi
}
for weg in eigen godot; do
  tippen "werkzeug_$weg" "$A_ANSICHT" "--oberflaechenprobe,--weg,$weg,--hand,--dialog,--tippen,--skala,2" OBERFLAECHENPROBE
done
tippen lernen_freitext "$A_SPIEL" "--lernstart,--lernen,--tippen,--skala,2" LERNPROBE
# EE-W5 Punkt 1: Bildpaare im Tablet, Godot mit Skala 2 wie die App (Avalonia rechnet mit der Dichte 320 dpi = 2)
for weg in eigen godot; do
  hand "paar_werkzeug_${weg}" "$A_ANSICHT" "--oberflaechenprobe,--weg,$weg,--hand,--skala,2" "OBERFLAECHENPROBE hand"
  hand "paar_werkzeug_${weg}_dialog" "$A_ANSICHT" "--oberflaechenprobe,--weg,$weg,--hand,--dialog,--skala,2" "OBERFLAECHENPROBE hand"
done
# Lauf 51531629676: die App zeigt im Emulator die dunkle Farbwelt (ihre Vorgabe), die Godot-Probe als eigene APK liest ihre
# Einstellung nicht und war hell; fuer gleiche Paare dunkel wie die App
hand paar_lernen_godot_1_start "$A_SPIEL" "--lernstart,--skala,2,--dunkel" ""
if [ -n "$app" ]; then
  APP_PKG=io.github.papst2142cmd.lernplattform
  adb install -r "$app" 2>&1 | tail -n 1
  adb shell pm grant $APP_PKG android.permission.POST_NOTIFICATIONS > /dev/null 2>&1 || true
  app_bild() { # $1 Name: Bild und gelesene Zeilen ins Protokoll
    adb exec-out screencap -p > "$aus/paar_lernen_app_$1.png"
    python3 -I "$hier/ocr.py" zeilen "$aus/paar_lernen_app_$1.png" > "$aus/paar_lernen_app_$1.ocr.txt" || true
    echo "App $1: $(cut -d' ' -f5- "$aus/paar_lernen_app_$1.ocr.txt" | head -n 40 | tr '\n' '|' | cut -c1-900)"
  }
  app_tippe() { # $1 Bildname, $2 Text -> tippt auf das Wort/die Zeile
    local p; if p=$(python3 -I "$hier/ocr.py" finde "$aus/paar_lernen_app_$1.png" "$2"); then
      echo "App: tippe \"$2\" bei $p"; adb shell input tap $p; return 0; fi
    echo "FEHLER: App \"$2\" im Bild $1 nicht gefunden"; fehler=1; return 1
  }
  adb shell monkey -p $APP_PKG -c android.intent.category.LAUNCHER 1 > /dev/null 2>&1; sleep 40
  app_bild 1_start
  # Lauf 51481000419: die App fragt beim Start nach dem Update (GitHub hat eine neuere Version); "Später" schliesst das Fenster
  # Erststart der App: Fenster nacheinander (Lauf 51485008769 Update-Fenster, Lauf 51489359255 danach "Deine Ausbildung").
  # "Später" liest die Texterkennung nicht (helle Schrift im Rahmen); Escape schliesst beide Fenster ohne Aenderung
  # (UpdateFenster: Escape wie "Später"; AusbildungFrage: Esc = -1 aendert nichts). Hoechstens 5 Fenster, jedes im Protokoll.
  n=0
  # Lauf 51498595813: nach "Deine Ausbildung" kommt der Rundgang (Schritt 1 von 5, Knopf "Überspringen"); sein Text enthaelt
  # "Lernen", darum entscheidet der Fenstertitel, nicht das Wort
  while grep -qE "Update verf|Deine Ausbildung|RUNDGANG" "$aus/paar_lernen_app_1_start.ocr.txt" && [ $n -lt 6 ]; do
    n=$((n + 1)); cp "$aus/paar_lernen_app_1_start.png" "$aus/paar_lernen_app_0_fenster$n.png"
    if grep -qE "Deine Ausbildung|RUNDGANG" "$aus/paar_lernen_app_1_start.ocr.txt"; then
      # Lauf 51494307134: Escape laesst "Deine Ausbildung" offen; "Überspringen" waehlt nichts (alle Inhalte wie die Godot-Probe).
      # Die Schrift im Rahmen-Knopf liest die Texterkennung nicht sicher: sonst rechts neben "Speichern" (Abstand der Knopfmitten
      # im Tablet 124 px, Bild Lauf 51494307134)
      if p=$(python3 -I "$hier/ocr.py" finde "$aus/paar_lernen_app_1_start.png" "Überspringen"); then
        echo "App: tippe Überspringen bei $p"; adb shell input tap $p
      elif p=$(python3 -I "$hier/ocr.py" finde "$aus/paar_lernen_app_1_start.png" Speichern); then
        read -r sx sy <<< "$p"; echo "App: tippe Überspringen bei $((sx + 124)) $sy (neben Speichern)"; adb shell input tap $((sx + 124)) $sy
      else echo "App: weder Überspringen noch Speichern gelesen"; fi
    else adb shell input keyevent KEYCODE_ESCAPE; fi
    sleep 4; app_bild 1_start
  done
  # Lauf 51502519686: "Lernen" in der Seitenleiste oeffnet die Lern-Uebersicht (Karteikarten), nicht den Pruefungstrainer, den die
  # Godot-Probe nachbaut (FragenLernen = TrainerSeite). Weg im Tablet: Seitenleiste "Prüfung", dort "Prüfungstrainer"
  if app_tippe 1_start "Prüfung"; then
    sleep 8; app_bild 0_vorbereitung
    if ! grep -q "Session starten" "$aus/paar_lernen_app_0_vorbereitung.ocr.txt"; then
      cp "$aus/paar_lernen_app_0_vorbereitung.png" "$aus/paar_lernen_app_0_pruefung.png"
      # Lauf 51506411676: im Tablet ist "Prüfung" die Seite AP1 mit "Prüfungsfragen ... [Üben]" (der Pruefungstrainer);
      # den Knopf "Üben" rechts in dieser Zeile tippen (die Pille "Üben" oben links ist die Art, nicht der Start)
      p=$(python3 -I "$hier/ocr.py" finde "$aus/paar_lernen_app_0_vorbereitung.png" "Üben" rechts || true)
      # Lauf 51510488740: die weisse Schrift auf dem Verlaufsknopf liest tesseract nicht, gefunden wurde nur die Pille (x 580).
      # Dann Hoehe der obersten Zeile "Prüfungsfragen", Knopfmitte x 2388 in Bildschirmpunkten (Tablet 2560 breit; Lauf 51515433046:
      # 1194 war im halb so grossen Protokollbild gemessen, und ohne "oben" traf die Suche "Prüfungsfragen 680:" unter "DEIN STAND")
      if [ -z "$p" ] || [ "${p%% *}" -lt 2000 ]; then
        q=$(python3 -I "$hier/ocr.py" finde "$aus/paar_lernen_app_0_vorbereitung.png" "Prüfungsfragen" oben || true)
        [ -n "$q" ] && p="2388 ${q##* }"
      fi
      if [ -n "$p" ]; then echo "App: tippe Üben (Prüfungsfragen) bei $p"; adb shell input tap $p; sleep 8; app_bild 0_vorbereitung
      else echo "FEHLER: App Knopf Üben neben Prüfungsfragen nicht gefunden"; fehler=1; fi
    fi
    if grep -q "Session starten" "$aus/paar_lernen_app_0_vorbereitung.ocr.txt"; then
      app_tippe 0_vorbereitung "Session starten"; sleep 8
    fi
    app_bild 2_frage
    if grep -qi "einreichen" "$aus/paar_lernen_app_2_frage.ocr.txt"; then
      # dieselbe Frage in Godot: gelesene Zeilen (Frage und Antworten in der Reihenfolge der App) als Base64
      b64=$(cut -d' ' -f5- "$aus/paar_lernen_app_2_frage.ocr.txt" | base64 -w 0)
      # EE-W6 F6: Godot auf demselben Weg wie die App am Tablet (Pruefung > AP1 > Pruefungsfragen Ueben: Trainer eingebettet)
      hand paar_lernen_godot_2_frage "$A_SPIEL" "--lernstart,--lernen,--ap1,--skala,2,--dunkel,--frage-b64,$b64,--optionen-b64,$b64" "LERNPROBE hand"
      hand paar_lernen_godot_3_antwort "$A_SPIEL" "--lernstart,--lernen,--ap1,--skala,2,--dunkel,--frage-b64,$b64,--optionen-b64,$b64,--einreichen" "LERNPROBE hand"
      k=$(grep -aoE "LERNPROBE knoepfe option1 [0-9]+ [0-9]+ [0-9]+ [0-9]+ einreichen [0-9]+ [0-9]+ [0-9]+ [0-9]+" "$aus/hand_paar_lernen_godot_2_frage.txt" | head -n 1)
      echo "Godot: $(grep -aoE "LERNPROBE frage gewaehlt: .*" "$aus/hand_paar_lernen_godot_2_frage.txt" | head -n 1) | $k"
      adb shell monkey -p $APP_PKG -c android.intent.category.LAUNCHER 1 > /dev/null 2>&1; sleep 8
      app_bild 2_frage_zurueck
      # Lauf 51558731157: "LERNPROBE option1 text: <Text>" hat den Text ab Feld 4; mit -f5- fehlte das erste Wort, eine Antwort aus
      # einem Wort (0x40D00000) wurde leer und die Probe meldete "erste Antwort nicht gefunden"
      o1=$(grep -aoE "LERNPROBE option1 text: .*" "$aus/hand_paar_lernen_godot_2_frage.txt" | head -n 1 | cut -d' ' -f4-)
      # Statusleiste: die App steht darunter, Godot ueber den ganzen Bildschirm; darum die Lage aus dem Bild der App (Texterkennung)
      if [ -n "$o1" ] && p=$(python3 -I "$hier/ocr.py" aehnlich "$aus/paar_lernen_app_2_frage_zurueck.png" "$o1"); then
        echo "App: erste Antwort \"$o1\" bei $p"; adb shell input tap $p; sleep 2
        app_tippe 2_frage_zurueck "einreichen" && { sleep 5; app_bild 3_antwort; }
      else echo "FEHLER: erste Antwort nicht gefunden (Godot: \"$o1\")"; fehler=1; fi
    else
      # Lauf 51524579925: ohne diesen Zweig fehlten Frage- und Antwort-Paar ohne FEHLER-Zeile
      echo "FEHLER: App 2_frage ohne \"einreichen\"; gelesen: $(grep -iE "antwort|session|frage" "$aus/paar_lernen_app_2_frage.ocr.txt" | tr '\n' '|' | cut -c1-400)"
      fehler=1
    fi
  fi
else echo "Keine App-APK: Bildpaare Lernen nur Godot"; fi
# TalkBack-Probe: Dienst einschalten (in google_apis ist TalkBack meist nicht installiert: dann ehrlich "fehlt"), Lernen oeffnen,
# Baum der Bedienhilfen lesen: stehen Godot-Knoepfe mit Text darin?
tb=$(adb shell pm list packages 2>/dev/null | tr -d '\r' | grep -E "talkback|marvin" | head -n 1)
echo "TalkBack-Paket: ${tb:-fehlt}" | tee "$aus/talkback.txt"
if [ -n "$tb" ]; then
  # Lauf 7: der Baum zeigte nur die Frage "Allow Android Accessibility Suite to send you notifications?" ueber dem Spiel
  adb shell pm grant com.google.android.marvin.talkback android.permission.POST_NOTIFICATIONS > /dev/null 2>&1 || true
  adb shell settings put secure enabled_accessibility_services com.google.android.marvin.talkback/com.google.android.marvin.talkback.TalkBackService
  adb shell settings put secure accessibility_enabled 1
fi
hand talkback "$A_SPIEL" "--lernstart,--lernen" "LERNPROBE hand"
knoten=$(grep -o '<node ' "$aus/hand_talkback.ui.xml" 2>/dev/null | wc -l)
mit_text=$(grep -oE 'text="[^"]+"' "$aus/hand_talkback.ui.xml" 2>/dev/null | head -n 20 | tr '\n' ' ')
echo "Bedienhilfen-Baum: $knoten Knoten; Texte: ${mit_text:-keine}" | tee -a "$aus/talkback.txt"
adb shell settings put secure accessibility_enabled 0 > /dev/null 2>&1 || true
adb logcat -d > "$aus/logcat_ende.txt" 2>/dev/null
exit $fehler
