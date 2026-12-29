#!/usr/bin/env bash
# Eine Engine U1, Messung M1 (Plan EE-13, Weisung EE-W24): Velopack direkt im Godot-Programm, unter Windows in der CI.
# Aufruf: velopack_probe.sh <Godot-Export Windows (Spiel.exe + data_...)> <Arbeitsordner> <A|B|C> [Starter (dotnet publish)]
#   A: Velopack beendet nach seinem Schritt mit Environment.Exit; B: der Haken beendet sofort (LERNPLATTFORM_HAKEN_SCHNELL=1)
#   C (Weisung EE-W25, Antwort 1 = b): Lernplattform.exe ist der Starter ohne Fenster (src/Lernplattform.Starter), das
#     Godot-Programm liegt als Spiel.exe daneben; Velopack-Schritte erreichen nur den Starter, das Godot-Programm darf dabei
#     nie starten (sonst rot); das Update spielt das Godot-Programm ein wie in B
# Ablauf (nur Probe, eigene Kennung, nichts wird ausgeliefert):
#   1 der Export heisst Lernplattform.exe (wie das echte Programm) und wird als 0.0.1 und 0.0.2 gepackt (vpk pack)
#   2 Setup 0.0.1 --silent: Velopack ruft das Programm mit --veloapp-install; der Haken (src/Start/VelopackHaken.cs) schreibt
#     Zeitpunkt, Argumente und sichtbare Fenster in haken.txt und ruft VelopackApp.Run mit den Argumenten des Systems
#   3 Update 0.0.1 -> 0.0.2 aus dem eigenen Feed (UpdateManager im Godot-Programm, ApplyUpdatesAndExit)
#   4 Deinstallation (Update.exe uninstall, Haken --veloapp-uninstall)
# Gemessen je Velopack-Schritt: ms vom Prozessstart bis zum Haken, sichtbare Fenster in dem Moment, Dauer bis Prozessende.
# Rot (Rueckgabe 1) mit Zeilen FEHLER: und allen Protokollen im Job-Log (Artefakte kann die Fachaufsicht nicht laden).
set -Eeuo pipefail
trap 'echo "FEHLER: Abbruch in Zeile $LINENO (Rueckgabe $?): $BASH_COMMAND"' ERR
EXPORT="$1"
ARB="$2"
VARIANTE="$3"
STARTER="${4:-}"
case "$VARIANTE" in
  A) ;;
  B) export LERNPLATTFORM_HAKEN_SCHNELL=1 ;;
  C) export LERNPLATTFORM_HAKEN_SCHNELL=1
     [ -f "$STARTER/Lernplattform.exe" ] || { echo "FEHLER: Variante C braucht den Starter (Lernplattform.exe) als 4. Angabe"; exit 1; } ;;
  *) echo "FEHLER: Variante A, B oder C"; exit 1 ;;
esac
ID="Fachinformatiker-Lernplattform-U1Probe$VARIANTE"
if [ "${CI:-}" != "true" ]; then echo "FEHLER: die Probe installiert ein Programm und laeuft nur in der CI (CI=true)"; exit 1; fi
INST="$(cygpath -u "$LOCALAPPDATA")/$ID"
[ ! -e "$INST" ] || { echo "FEHLER: $INST gibt es schon (keine frische Probe)"; exit 1; }
mkdir -p "$ARB"
HAKEN="$ARB/haken.txt"; : > "$HAKEN"
export LERNPLATTFORM_HAKEN_PROBE="$(cygpath -w "$HAKEN")" LERNPLATTFORM_HAKEN_VELOPACK=1
[ "$VARIANTE" != C ] || export LERNPLATTFORM_STARTER_PROBE="$(cygpath -w "$HAKEN")"
# Lauf eine_engine_u1 51904430308: ein einziges Beenden brauchte bis 10 min (Probe lief in die Zeitgrenze). Jede Dauer wird gezeigt.
# Probe C (EE-W28 Punkt 4, Lauf 51970160967): in 2d stand das ganze Skript 140 s still (sleep 0.5 bis zur naechsten Zeile),
# danach hing beenden bis zur Zeitgrenze. Eine Uhr-Wache schreibt alle 5 s Uhrzeit und freien Speicher (Windows-Speicher ueber
# /proc/meminfo von Git Bash); am Ende (auch bei Zeitgrenze im naechsten Schritt) stehen alle Luecken ueber 8 s und die letzten Zeilen.
WACHE="$ARB/uhr_wache.txt"; mkdir -p "$ARB"; : > "$WACHE"
( while :; do echo "UHR $(date +%s%3N) $(date +%T) frei_mb=$(awk '/^MemFree/ {print int($2/1024)}' /proc/meminfo 2>/dev/null) auslager_frei_mb=$(awk '/^SwapFree/ {print int($2/1024)}' /proc/meminfo 2>/dev/null)" >> "$WACHE"; sleep 5; done ) &
WACHE_PID=$!
wache_zeigen() {
  kill "$WACHE_PID" 2> /dev/null || true
  awk 'NR>1 && $2-v>8000 {printf "WACHE LUECKE %d ms vor %s (frei vorher %s, danach %s)\n", $2-v, $3, f, $4} {v=$2; f=$4}' "$WACHE" 2>/dev/null || true
  tail -n 3 "$WACHE" 2>/dev/null | sed 's/^/WACHE /' || true
}
trap wache_zeigen EXIT
beenden() {
  local s; s=$(date +%s%3N)
  taskkill //IM Lernplattform.exe //F > /dev/null 2>&1 || true
  local m; m=$(date +%s%3N)
  [ "$VARIANTE" != C ] || taskkill //IM Spiel.exe //F > /dev/null 2>&1 || true
  echo "BEENDEN lernplattform_ms=$(( m - s )) spiel_ms=$(( $(date +%s%3N) - m ))"
}

zeigen() {
  echo "--- haken.txt ---"; tr -d '\r' < "$HAKEN" || true
  for f in "$INST/velopack.log" "$INST/Velopack.log" "$(cygpath -u "$LOCALAPPDATA")/velopack.log"; do
    [ -f "$f" ] && { echo "--- $f (letzte 80 Zeilen) ---"; tail -n 80 "$f" | tr -d '\r'; }
  done
  true
}
fehler() { echo "FEHLER: $1"; zeigen; exit 1; }
jetzt() { date +%s%3N; }

# 1 zwei Fassungen aus demselben Export (0.0.2 traegt eine Merkdatei, damit das Update sichtbar ist)
for v in 0.0.1 0.0.2; do
  pub="$ARB/pub_$v"; rm -rf "$pub"; mkdir -p "$pub"
  cp -r "$EXPORT"/. "$pub/"
  if [ "$VARIANTE" = C ]; then cp -r "$STARTER"/. "$pub/"; else mv "$pub/Spiel.exe" "$pub/Lernplattform.exe"; [ ! -f "$pub/Spiel.pck" ] || mv "$pub/Spiel.pck" "$pub/Lernplattform.pck"; fi
  echo "$v" > "$pub/probe_version.txt"
  s=$(jetzt)
  vpk pack -u "$ID" -v "$v" -p "$pub" -e Lernplattform.exe --packTitle "Lernplattform U1-Probe" -o "$ARB/feed_$v" > "$ARB/pack_$v.log" 2>&1 \
    || { tail -n 40 "$ARB/pack_$v.log"; fehler "vpk pack $v Rueckgabe (Pruefung VelopackApp im Programm?)"; }
  grep -iE "warn|velopackapp" "$ARB/pack_$v.log" | head -n 10 || true
  echo "PACK $v ms=$(( $(jetzt) - s ))"
done

# 2 Installieren
s=$(jetzt)
"$ARB/feed_0.0.1/$ID-win-Setup.exe" --silent || fehler "Setup.exe Rueckgabe $?"
echo "SETUP ms=$(( $(jetzt) - s ))"
sleep 8
# Setup startet das Programm nach der Installation (erster Start, volles Fenster); fuer die Probe beenden
tasklist //FI "IMAGENAME eq Lernplattform.exe" | tr -d '\r' | grep -i Lernplattform && echo "ERSTER START laeuft nach Setup (erwartet)" || echo "ERSTER START: kein Prozess"
[ "$VARIANTE" != C ] || { tasklist //FI "IMAGENAME eq Spiel.exe" | tr -d '\r' | grep -i Spiel && echo "ERSTER START: Godot-Programm laeuft (vom Starter)" || echo "ERSTER START: kein Godot-Programm"; }
beenden
sleep 2
test -f "$INST/current/Lernplattform.exe" || fehler "Setup hat nicht nach $INST installiert"
grep -q "veloapp-install" "$HAKEN" || fehler "Haken sah --veloapp-install nicht"
echo "Probe 2: 0.0.1 installiert, Haken sah den Installationsschritt"

# 2b nur C: normaler Start ueber den Starter (NativeAOT) gegen Start des Godot-Programms direkt, 5 Runden, Reihenfolge je Runde
#    gewechselt (ungerade Runde Starter zuerst, gerade direkt zuerst), damit kein Weg nur vom warmen Speicher des anderen
#    lebt. Gemessen von hier (Aufruf) bis zur HAKEN-Zeile des Godot-Programms (Modul-Start); dazu je Lauf die eigene Zeit des
#    Godot-Programms (ms= der HAKEN-Zeile, seit dessen Prozess-Start) und beim Starter seine Zeit bis "spiel gestartet".
#    Der Starter darf den Start nicht spuerbar verlaengern (Meldung nennt alle Werte mit Streuung, keine Grenze ohne Nico).
if [ "$VARIANTE" = C ]; then
  rm -f "$ARB/normalstart_starter.txt" "$ARB/normalstart_direkt.txt"
  bis_haken() { # $1 = Programm; Ausgabe "ms godot_ms starter_ms" bis eine neue HAKEN-Zeile da ist (oder FEHLT nach 60 s)
    local vor; vor=$(grep -c "^HAKEN" "$HAKEN" || true); local vors; vors=$(grep -c "^STARTER spiel gestartet" "$HAKEN" || true)
    local s; s=$(jetzt)
    "$1" > /dev/null 2>&1 &
    for _ in $(seq 1 600); do
      if [ "$(grep -c "^HAKEN" "$HAKEN" || true)" -gt "$vor" ]; then
        local ms=$(( $(jetzt) - s ))
        local g; g=$(tr -d '\r' < "$HAKEN" | grep "^HAKEN" | tail -n 1 | grep -oE "ms=[0-9]+" | head -n 1 | cut -d= -f2 || true)
        local st=-
        if [ "$(grep -c "^STARTER spiel gestartet" "$HAKEN" || true)" -gt "$vors" ]; then
          st=$(tr -d '\r' < "$HAKEN" | grep "^STARTER spiel gestartet" | tail -n 1 | grep -oE " ms=[0-9]+" | cut -d= -f2 || true)
        fi
        echo "$ms ${g:--} ${st:--}"; return
      fi
      sleep 0.1
    done
    echo FEHLT
  }
  for i in 1 2 3 4 5; do
    if [ $((i % 2)) -eq 1 ]; then wege="starter direkt"; else wege="direkt starter"; fi
    for weg in $wege; do
      [ $weg = starter ] && prog="$INST/current/Lernplattform.exe" || prog="$INST/current/Spiel.exe"
      erg=$(bis_haken "$prog")
      [ "$erg" != FEHLT ] || fehler "Normalstart $weg $i: keine HAKEN-Zeile in 60 s"
      read -r ms g st <<< "$erg"
      echo "NORMALSTART $weg $i ms_bis_haken=$ms godot_eigen_ms=$g starter_ms=$st"
      echo "$ms" >> "$ARB/normalstart_$weg.txt"
      sleep 3; beenden; sleep 2
    done
  done
  # Zusammenfassung ueber ALLE Laeufe je Weg: kleinster, Median, groesster Wert
  for weg in starter direkt; do
    sort -n "$ARB/normalstart_$weg.txt" | awk -v w="$weg" '{a[NR]=$1} END {printf "NORMALSTART-REIHE %s n=%d min=%d median=%d max=%d\n", w, NR, a[1], a[int((NR+1)/2)], a[NR]}'
  done
fi

# 2c nur C (U1 Schritt 2): Einzelstart. Erster Start ueber den Starter; sobald der Godot-Dienst uebernommen hat, ein zweiter
#    Start: er muss still enden (Zeile "Einzelstart: laeuft schon"), es darf kein zweites Godot-Programm laufen und keine neue
#    HAKEN-Zeile kommen. Gegenprobe: ein dritter Start ohne Sperre (LERNPLATTFORM_MESSUNG_AUTO=1, wie der Start-Test) startet ein
#    zweites Godot-Programm; die Zaehlung sieht es (sonst waere die Pruefung blind).
if [ "$VARIANTE" = C ]; then
  spiele() { tasklist //FI "IMAGENAME eq Spiel.exe" | tr -d '\r' | grep -ci "^Spiel.exe" || true; }
  # Name des Prozesses, dem das Fenster im Vordergrund gehoert (GetForegroundWindow)
  cat > "$ARB/vorn.ps1" <<'PS'
Add-Type -Namespace U1 -Name W -MemberDefinition @'
[DllImport("user32.dll")] public static extern System.IntPtr GetForegroundWindow();
[DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(System.IntPtr h, out uint p);
'@
$p = [uint32]0
[void][U1.W]::GetWindowThreadProcessId([U1.W]::GetForegroundWindow(), [ref]$p)
if ($p -gt 0) { (Get-Process -Id $p).ProcessName } else { "keins" }
PS
  vorn() { powershell -NoProfile -ExecutionPolicy Bypass -File "$(cygpath -w "$ARB/vorn.ps1")" 2>/dev/null | tr -d '\r' || echo "unbekannt"; }
  # Lauf 51913903702 war ab 2b sehr langsam (ein Beenden 234 s, tail 11 s): vor 2c und 2d zeigen, was noch laeuft
  lage() { echo "LAGE $1: Spiel=$(spiele) Starter=$(tasklist //FI "IMAGENAME eq Lernplattform.exe" | tr -d '\r' | grep -ci "^Lernplattform.exe" || true)"; }
  lage "vor 2c"
  t=$(date +%s%3N); spiele > /dev/null; echo "TASKLIST ms=$(( $(date +%s%3N) - t ))"
  zaehle() { tr -d '\r' < "$HAKEN" | grep -c "$1" || true; }
  ueb_vor=$(zaehle "^STARTER Uebergabe"); "$INST/current/Lernplattform.exe" > /dev/null 2>&1 &
  for _ in $(seq 1 300); do [ "$(zaehle "^STARTER Uebergabe")" -gt "$ueb_vor" ] && break; sleep 0.1; done
  [ "$(zaehle "^STARTER Uebergabe")" -gt "$ueb_vor" ] || fehler "Einzelstart: der Godot-Dienst hat in 30 s nicht uebernommen"
  echo "EINZELSTART erster Start: Godot-Dienst hat uebernommen, Godot-Programme=$(spiele)"
  haken_vor=$(zaehle "^HAKEN"); still_vor=$(zaehle "Einzelstart: laeuft schon")
  # Hinweis 2 aus EE-W26: kommt das Fenster beim zweiten Klick sicher nach vorn? Vorher holt Notepad den Vordergrund
  # (Gegenprobe: vorn ist dann nicht Spiel), danach muss Spiel vorn sein.
  notepad.exe & np=$!; sleep 3
  vorn_vor=$(vorn); echo "EINZELSTART vorn vor dem zweiten Start: $vorn_vor"
  s=$(jetzt); timeout 30 "$INST/current/Lernplattform.exe" > /dev/null 2>&1; rc=$?
  echo "EINZELSTART zweiter Start endete nach $(( $(jetzt) - s )) ms rc=$rc (so lange wartet der zweite Klick ohne Rueckmeldung)"
  sleep 3
  vorn_nach=$(vorn); echo "EINZELSTART vorn nach dem zweiten Start: $vorn_nach"
  taskkill //IM notepad.exe //F > /dev/null 2>&1 || true
  # rot erst am Ende von 2d, damit 2d auch dann laeuft und gemeldet wird
  VORN_FEHLER=""
  [ "$vorn_vor" != Spiel ] || VORN_FEHLER="Vordergrund-Gegenprobe: Spiel war schon vor dem zweiten Start vorn (Pruefung blind)"
  [ "$vorn_nach" = Spiel ] || VORN_FEHLER="Einzelstart: nach dem zweiten Start ist '$vorn_nach' vorn statt Spiel"
  [ -z "$VORN_FEHLER" ] || echo "FEHLER: $VORN_FEHLER (rot nach Probe 2d)"
  n=$(spiele)
  echo "EINZELSTART nach zweitem Start: Godot-Programme=$n neue_HAKEN=$(( $(zaehle "^HAKEN") - haken_vor ))"
  [ "$(zaehle "Einzelstart: laeuft schon")" -gt "$still_vor" ] || fehler "Einzelstart: der zweite Start endete nicht still"
  # Gegenstueck zu 2d: waehrend das Godot-Programm laeuft, antwortet es "da" (2d verlangt "endet" beim Schliessen)
  a=$(tr -d '\r' < "$HAKEN" | grep "^STARTER Einzelstart antwort=" | tail -n 1 | grep -oE "antwort=[a-z]+" || true)
  echo "EINZELSTART zweiter Start $a"
  [ "$a" = antwort=da ] || fehler "Einzelstart: der zweite Start bekam '$a' statt antwort=da"
  [ "$n" = 1 ] || fehler "Einzelstart: $n Godot-Programme statt 1"
  [ "$(zaehle "^HAKEN")" = "$haken_vor" ] || fehler "Einzelstart: der zweite Start hat das Godot-Programm gestartet"
  # gewartet wird auf die HAKEN-Zeile des zweiten Godot-Programms (billig), gezaehlt danach einmal mit tasklist
  haken_vor=$(zaehle "^HAKEN"); s=$(jetzt)
  LERNPLATTFORM_MESSUNG_AUTO=1 "$INST/current/Lernplattform.exe" > /dev/null 2>&1 &
  for _ in $(seq 1 600); do [ "$(zaehle "^HAKEN")" -gt "$haken_vor" ] && break; sleep 0.1; done
  echo "EINZELSTART Gegenprobe: HAKEN des zweiten Godot-Programms nach $(( $(jetzt) - s )) ms"
  n=$(spiele); echo "EINZELSTART Gegenprobe ohne Sperre: Godot-Programme=$n"
  [ "$n" -ge 2 ] || fehler "Einzelstart-Gegenprobe: ohne Sperre kein zweites Godot-Programm gezaehlt (Pruefung blind)"
  sleep 3; beenden; sleep 2
  echo "Probe 2c: Einzelstart haelt, zweiter Start still, Gegenprobe zaehlt zwei"
fi

# 2d nur C (Weiter-Punkt 1 aus EE-16): Fenster normal schliessen (taskkill ohne /F = WM_CLOSE an das Godot-Programm), dann sofort
#    ein zweiter Start. Der Godot-Dienst beantwortet ihn beim Schliessen mit "endet" (eigener Faden), der zweite Start wartet auf
#    die Sperre, die der erste Starter mit dem Ende des Godot-Programms frei gibt, und startet dann selbst ein Godot-Programm.
#    Dazu muss in haenger.log (Datenordner) die Start-Zeile des ersten Godot-Programms mit "Godot-Programm vom Starter" stehen,
#    und fehler.log darf keine neue Zeile "Mehrfachstart" (Start ohne Sperre) haben.
#    Gegenstueck: in 2c bekam der zweite Start "da" (die Antwort-Zeile unterscheidet also beide Wege).
if [ "$VARIANTE" = C ]; then
  LOG="$(cygpath -u "$APPDATA")/Fachinformatiker-Lernplattform/haenger.log"
  FLOG="$(cygpath -u "$APPDATA")/Fachinformatiker-Lernplattform/fehler.log"
  lage "vor 2d"
  mehrfach_vor=$(tr -d '\r' < "$FLOG" 2>/dev/null | grep -c "Mehrfachstart" || true)
  zaehle() { tr -d '\r' < "$HAKEN" | grep -c "$1" || true; }
  ueb_vor=$(zaehle "^STARTER Uebergabe"); "$INST/current/Lernplattform.exe" > /dev/null 2>&1 &
  for _ in $(seq 1 300); do [ "$(zaehle "^STARTER Uebergabe")" -gt "$ueb_vor" ] && break; sleep 0.1; done
  [ "$(zaehle "^STARTER Uebergabe")" -gt "$ueb_vor" ] || fehler "Schliessen: der Godot-Dienst hat in 30 s nicht uebernommen"
  pid=$(tr -d '\r' < "$HAKEN" | grep "^STARTER spiel gestartet pid=" | tail -n 1 | grep -oE "pid=[0-9]+" | cut -d= -f2)
  echo "SCHLIESSEN erstes Godot-Programm pid=$pid, Godot-Programme=$(spiele)"
  echo "--- haenger.log (letzte 5 Zeilen) ---"; tail -n 5 "$LOG" 2>/dev/null | tr -d '\r' || echo "(keine Datei $LOG)"
  tr -d '\r' < "$LOG" 2>/dev/null | grep -q "pid $pid | Godot-Programm vom Starter" \
    || fehler "haenger.log ohne Start-Zeile 'pid $pid | Godot-Programm vom Starter' ($LOG)"
  echo "SCHLIESSEN haenger.log: Start-Zeile des Godot-Programms vom Starter da"
  ende_vor=$(zaehle "^STARTER spiel beendet"); antw_vor=$(zaehle "^STARTER Einzelstart antwort="); haken_vor=$(zaehle "^HAKEN")
  # Lauf 51913903702: taskkill ohne /F kehrte erst nach 6,2 s zurueck, als das Godot-Programm schon zu war; der zweite Start kam
  # so zu spaet und bekam "keine". Lauf 51998512453: mit taskkill im Hintergrund und 0,5 s Pause kam WM_CLOSE erst nach ~440 ms an,
  # das Godot-Programm war ~140 ms spaeter ganz zu, der zweite Start (715 ms) fand nur noch die freie Sperre: der Weg "waehrend des
  # Schliessens" war nicht geprueft. Darum sendet ein vorbereiteter Helfer (PowerShell, Add-Type vorher geladen) WM_CLOSE direkt
  # an das Fenster (PostMessage, ohne Wartezeit von taskkill) und startet 30 ms danach selbst den zweiten Start.
  cat > "$ARB/schliessen.ps1" <<'PS'
param([int]$Ziel, [string]$Exe, [string]$Los)
Add-Type @"
using System; using System.Runtime.InteropServices;
public static class Fensterpost { [DllImport("user32.dll")] public static extern bool PostMessage(IntPtr h, uint m, IntPtr w, IntPtr l); }
"@
$h = (Get-Process -Id $Ziel).MainWindowHandle
"BEREIT fenster=$h"
while (-not (Test-Path $Los)) { Start-Sleep -Milliseconds 10 }
$ok = [Fensterpost]::PostMessage($h, 0x0010, [IntPtr]::Zero, [IntPtr]::Zero)
Start-Sleep -Milliseconds 30
Start-Process -FilePath $Exe
"GESENDET post=$ok"
PS
  los="$ARB/schliessen_los"; rm -f "$los"
  powershell -NoProfile -ExecutionPolicy Bypass -File "$(cygpath -w "$ARB/schliessen.ps1")" -Ziel "$pid" \
    -Exe "$(cygpath -w "$INST/current/Lernplattform.exe")" -Los "$(cygpath -w "$los")" > "$ARB/schliessen.txt" 2>&1 &
  for _ in $(seq 1 300); do grep -q "^BEREIT" "$ARB/schliessen.txt" 2>/dev/null && break; sleep 0.1; done
  grep -q "^BEREIT fenster=[1-9]" "$ARB/schliessen.txt" || fehler "Schliessen: Helfer nicht bereit oder kein Fenster ($(tr -d '\r' < "$ARB/schliessen.txt" | tr '\n' ' '))"
  s=$(jetzt); touch "$los"
  for _ in $(seq 1 100); do grep -q "^GESENDET" "$ARB/schliessen.txt" && break; sleep 0.05; done
  k=$(jetzt)
  echo "SCHLIESSEN Helfer: $(tr -d '\r' < "$ARB/schliessen.txt" | tr '\n' ' ')"
  t_antw=-; t_ende=-; t_neu=-
  for _ in $(seq 1 600); do
    [ "$t_antw" != - ] || { [ "$(zaehle "^STARTER Einzelstart antwort=")" -gt "$antw_vor" ] && t_antw=$(( $(jetzt) - s )); }
    [ "$t_ende" != - ] || { [ "$(zaehle "^STARTER spiel beendet")" -gt "$ende_vor" ] && t_ende=$(( $(jetzt) - s )); }
    [ "$t_neu" != - ] || { [ "$(zaehle "^HAKEN")" -gt "$haken_vor" ] && t_neu=$(( $(jetzt) - s )); }
    [ "$t_antw" != - ] && [ "$t_ende" != - ] && [ "$t_neu" != - ] && break
    sleep 0.1
  done
  a=$(tr -d '\r' < "$HAKEN" | grep "^STARTER Einzelstart antwort=" | tail -n 1 || true)
  echo "SCHLIESSEN zweiter_start_ab_ms=$(( k - s )) erstes_ende_ms=$t_ende antwort_ms=$t_antw neues_godot_ms=$t_neu (ab WM_CLOSE)"
  echo "SCHLIESSEN zweiter Start: $a"
  # EE-W28 Punkt 4 (Lauf 51957588821): endet das Godot-Programm zwischen zwei Abfragen (alle 400 ms), kommt kein "endet";
  # dann nimmt der zweite Start die frei gewordene Sperre gleich (frei_geworden). Beides ist der richtige Weg, beide mit Sperre.
  echo "$a" | grep -qE "antwort=(endet|frei_geworden) sperre=ja" || fehler "Schliessen: der zweite Start bekam weder 'endet' noch 'frei_geworden' mit Sperre ($a)"
  [ "$t_ende" != - ] || fehler "Schliessen: das erste Godot-Programm endete nach WM_CLOSE nicht in 60 s"
  [ "$t_neu" != - ] || fehler "Schliessen: der zweite Start hat in 60 s kein Godot-Programm gestartet"
  sleep 3
  n=$(spiele); echo "SCHLIESSEN danach Godot-Programme=$n"
  [ "$n" = 1 ] || fehler "Schliessen: $n Godot-Programme statt 1"
  # fehler.log: der Weg ueber "endet" ist kein Fehler; eine Zeile "Mehrfachstart" hiesse Start ohne Sperre
  echo "--- fehler.log (letzte 10 Zeilen) ---"; tail -n 10 "$FLOG" 2>/dev/null | tr -d '\r' || echo "(keine Datei $FLOG)"
  mehrfach=$(( $(tr -d '\r' < "$FLOG" 2>/dev/null | grep -c "Mehrfachstart" || true) - mehrfach_vor ))
  echo "SCHLIESSEN fehler.log neue Mehrfachstart-Zeilen=$mehrfach"
  [ "$mehrfach" = 0 ] || fehler "Schliessen: fehler.log meldet Start ohne Sperre"
  beenden; sleep 2
  echo "Probe 2d: Schliessen beantwortet mit endet, zweiter Start startet danach selbst, haenger.log nennt den Starter"
  [ -z "${VORN_FEHLER:-}" ] || fehler "$VORN_FEHLER"
fi

# 3 Update ueber den UpdateManager im Godot-Programm (A: ApplyUpdatesAndExit, B: WaitExitThenApplyUpdates und sofortiges Ende)
s=$(jetzt)
# Laeufe 51926300230/51931018159: Probe C hing bis zur Zeitgrenze des Jobs, ohne Protokoll; jeder Aufruf im Vordergrund
# bekommt darum eine Zeitgrenze (120 s), damit ein Haengen als FEHLER-Zeile mit Ort im Protokoll steht
echo "LAGE vor Update-Aufruf $(date +%T)"
LERNPLATTFORM_HAKEN_UPDATE="$(cygpath -w "$ARB/feed_0.0.2")" timeout 120 "$INST/current/Lernplattform.exe" || echo "Programm Rueckgabe $? (ApplyUpdatesAndExit; 124 = haengt 120 s)"
echo "UPDATE-AUFRUF ms=$(( $(jetzt) - s ))"
ist=""
for _ in $(seq 1 60); do
  ist="$(tr -d '\r\n' < "$INST/current/probe_version.txt" 2>/dev/null || true)"
  [ "$ist" = 0.0.2 ] && break
  sleep 2
done
echo "UPDATE fertig nach $(( $(jetzt) - s )) ms, current = $ist"
[ "$ist" = 0.0.2 ] || fehler "nach dem Update ist current nicht 0.0.2 ('$ist')"
sleep 6
beenden
grep -q "UPDATE angebot=0.0.2" "$HAKEN" || fehler "kein Angebot 0.0.2 im Haken"
echo "Probe 3: Update 0.0.1 -> 0.0.2 eingespielt"

# 4 Deinstallieren
s=$(jetzt)
echo "LAGE vor Deinstallation $(date +%T)"
timeout 120 "$INST/Update.exe" --silent uninstall || echo "Update.exe Rueckgabe $? (124 = haengt 120 s)"
for _ in $(seq 1 30); do [ -e "$INST/current/Lernplattform.exe" ] || break; sleep 2; done
echo "UNINSTALL ms=$(( $(jetzt) - s ))"
[ ! -e "$INST/current/Lernplattform.exe" ] || fehler "Deinstallation hat current nicht entfernt"
echo "Probe 4: deinstalliert"

# Auswertung je Haken-Zeile: Schritt, ms bis Haken, sichtbare Fenster (Protokolle zuerst, die Auswertung darf nie abbrechen)
zeigen
echo "--- Auswertung ---"
while read -r z; do
  case "$z" in HAKEN*) ;; *) continue ;; esac
  schritt=$(echo "$z" | grep -oE -- "--veloapp-[a-z]+" | head -n 1 || true)
  echo "SCHRITT ${schritt:-ohne} $(echo "$z" | grep -oE "ms=[0-9]+" || true) $(echo "$z" | grep -oE "fenster=[0-9-]+" || true)"
done < <(tr -d '\r' < "$HAKEN")
if [ "$VARIANTE" = C ]; then
  # Velopack-Schritte nur im Starter (ohne Fenster); eine HAKEN-Zeile des Godot-Programms mit --veloapp- waere ein Blitz
  tr -d '\r' < "$HAKEN" | grep "^STARTER" | grep -E "veloapp-" | sed 's/^/STARTER-SCHRITT /' || true
  # normaler Start: Zeit des Starters bis das Godot-Programm gestartet ist (ms seit Start des Starters)
  tr -d '\r' < "$HAKEN" | grep -E "^STARTER spiel gestartet" | sed 's/^/STARTER-START /' || true
  schritte=$(tr -d '\r' < "$HAKEN" | grep "^STARTER args=--veloapp-" | grep -c . || true)
  [ "$schritte" -ge 3 ] || fehler "Starter sah nur $schritte Velopack-Schritte (erwartet Installieren, Update, Deinstallieren)"
  if tr -d '\r' < "$HAKEN" | grep "^HAKEN" | grep -q "veloapp-"; then
    fehler "das Godot-Programm wurde bei einem Velopack-Schritt gestartet (Fenster)"
  fi
  echo "BEFUND: $schritte Velopack-Schritte nur im Starter ohne Fenster, das Godot-Programm startete bei keinem"
elif tr -d '\r' < "$HAKEN" | grep "veloapp-" | grep -qE "fenster=[1-9]"; then
  echo "BEFUND: bei einem Velopack-Schritt war schon ein Fenster sichtbar"
else
  echo "BEFUND: bei keinem Velopack-Schritt war ein Fenster sichtbar"
fi
echo "Velopack-Probe Godot Variante $VARIANTE: alles gut"
