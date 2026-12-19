#!/usr/bin/env bash
# Sammelliste 226 (W4b, Weisung P12-228): Wachhund fuer CI-Schritte ohne eigenen Wachhund (heute "Pakete bauen und
# Update pruefen" in pakete). Haengt der Schritt, greift sonst nur die Schrittzeit von GitHub, und es gibt keine
# Angabe, wo er stand. Aufruf: wachhund.sh <minuten> <befehl ...>. Nach <minuten> ohne Ende: Zeile "FEHLER: HAENGER",
# Prozessbaum mit CPU/Speicher/Laufzeit, unter macOS die Faden-Stapel des am laengsten laufenden Nachkommen ("sample"),
# dann den ganzen Prozessbaum beenden, Rueckgabe 4. Ohne Haenger: Rueckgabe des Befehls. Nur strenger: ohne Wachhund
# waere der Schritt genauso rot (Zeitlimit), nur ohne Angaben. Selbsttest: wachhund.sh selbsttest.
# Welle Fehlerpruefung Teil 2 (Weisung P12-345, Sammelliste 424): vor dem Beenden werden zusaetzlich die Faden-Stapel jedes
# Nachkommen gesichert, dessen Befehl "crossgen2" enthaelt (Lauf 1162: dotnet publish hing 29 min in crossgen2 bei 0 % CPU).
# Datei je Prozess in $WACHHUND_STAPEL (Vorgabe wachhund_stapel/), Anfang im Log; die CI laedt den Ordner bei Rot hoch.
# Nur Diagnose: keine Zeit und keine Grenze geaendert.
# Weisung L-77 (SL 592/597, Mac-Export haengt stumm bis zur Jobgrenze): Modus "still": wachhund.sh still <minuten> <befehl ...>.
# Der Befehl laeuft unveraendert weiter (keine Grenze, kein Beenden); kommt <minuten> lang keine neue Ausgabe, schreibt der
# Wachhund "WACHHUND STILL: ..." mit Prozessbaum und (macOS) Faden-Stapeln der Godot- bzw. juengsten Nachkommen ins Protokoll,
# danach wieder nach jeweils <minuten> ohne Ausgabe. Rueckgabe = Rueckgabe des Befehls. Selbsttest mit Gegenprobe.
# Weisung L-80 (G1, SL 592/597): Modus "grenze": wachhund.sh grenze <sekunden> <befehl ...> = Zeitgrenze wie `timeout`, auch
# dort, wo es kein `timeout` gibt (macOS). Nach <sekunden>: Zeile "FEHLER: ZEITGRENZE", Prozessbaum und (macOS) Faden-Stapel
# (Zeilen mit "Wachhund| " davor), dann den ganzen Prozessbaum beenden, Rueckgabe 124 (wie timeout). Sonst Rueckgabe des Befehls.
# Immer der eigene Weg, auch wo es `timeout` gibt: `timeout` beendet nur den direkten Kindprozess (Gegenprobe im Selbsttest:
# ein Enkel wie Godots Unterprozess lebte weiter); hier endet der ganze Prozessbaum.
set -u

nachkommen() {
  local kinder k
  kinder=$(ps -A -o pid= -o ppid= | awk -v p="$1" '$2 == p { print $1 }')
  for k in $kinder; do
    echo "$k"
    nachkommen "$k"
  done
}

angaben() {
  local wurzel=$1 liste letzter
  liste=$(nachkommen "$wurzel")
  echo "Wachhund: Prozessbaum (pid, ppid, cpu, rss, Laufzeit, Befehl):"
  if [ -n "$liste" ]; then
    ps -o pid=,ppid=,pcpu=,rss=,etime=,command= -p "$(echo "$liste" | tr '\n' ',' | sed 's/,$//')" 2>/dev/null | cut -c1-300 || true
  fi
  letzter=$(echo "$liste" | tail -n 1)
  if [ -n "$letzter" ] && [ "$(uname)" = "Darwin" ] && command -v sample >/dev/null 2>&1; then
    echo "Wachhund: Faden-Stapel von $letzter (sample, 5 s):"
    sample "$letzter" 5 -mayDie 2>/dev/null | head -n 300 || true
  fi
}

stapel_sichern() {
  local wurzel=$1 ordner=${WACHHUND_STAPEL:-wachhund_stapel} p befehl datei t
  for p in $(nachkommen "$wurzel"); do
    befehl=$(ps -o command= -p "$p" 2>/dev/null)
    case "$(echo "$befehl" | tr '[:upper:]' '[:lower:]')" in *crossgen2*) ;; *) continue ;; esac
    mkdir -p "$ordner"
    datei="$ordner/crossgen2_$p.txt"
    {
      echo "Wachhund: crossgen2 pid $p, Befehl: $befehl"
      ps -o pid=,ppid=,pcpu=,rss=,etime=,state= -p "$p" 2>/dev/null || true
      if [ "$(uname)" = "Darwin" ] && command -v sample >/dev/null 2>&1; then
        sample "$p" 5 -mayDie 2>&1 || true
      elif [ -d "/proc/$p/task" ]; then
        for t in /proc/"$p"/task/*; do
          echo "--- Faden ${t##*/} ($(cat "$t/comm" 2>/dev/null)), Zustand $(awk '{print $3}' "$t/stat" 2>/dev/null), wartet in $(cat "$t/wchan" 2>/dev/null)"
          cat "$t/stack" 2>/dev/null || true
        done
        if command -v gdb >/dev/null 2>&1; then
          timeout 60 gdb -p "$p" -batch -ex "thread apply all bt" 2>&1 | head -n 2000 || true
        fi
      fi
    } > "$datei" 2>&1
    echo "Wachhund: Stapel von crossgen2 (pid $p) gesichert in $datei ($(wc -l < "$datei" | tr -d ' ') Zeilen), Anfang:"
    head -n 80 "$datei"
  done
}

beenden() {
  local liste
  liste=$(nachkommen "$1")
  [ -n "$liste" ] && kill -TERM $liste 2>/dev/null
  kill -TERM "$1" 2>/dev/null
  sleep 5
  liste=$(nachkommen "$1")
  [ -n "$liste" ] && kill -KILL $liste 2>/dev/null
  kill -KILL "$1" 2>/dev/null
  return 0
}

laufen() {
  local minuten=$1 sekunden wurzel frist
  shift
  sekunden=$(( minuten * 60 ))
  [ -n "${WACHHUND_SEKUNDEN_FUER_TESTS:-}" ] && sekunden=$WACHHUND_SEKUNDEN_FUER_TESTS
  "$@" &
  wurzel=$!
  frist=$(( $(date +%s) + sekunden ))
  while kill -0 "$wurzel" 2>/dev/null && [ "$(date +%s)" -lt "$frist" ]; do
    sleep 1
  done
  if kill -0 "$wurzel" 2>/dev/null; then
    echo "FEHLER: HAENGER: Schritt nach $minuten Minuten nicht beendet (Wachhund vor dem Schrittzeitlimit, Sammelliste 226): $*"
    angaben "$wurzel"
    stapel_sichern "$wurzel"
    beenden "$wurzel"
    wait "$wurzel" 2>/dev/null
    return 4
  fi
  wait "$wurzel"
}

still_angaben() {
  local wurzel=$1 liste p befehl n=0
  angaben "$wurzel"
  # Weisung GU-32 (Linux-Import hing in Lauf 1674 Teil 3 stumm 1800 s): unter Linux je Godot-Prozess die Faeden mit Zustand und
  # Wartestelle (/proc), damit ein Haenger zeigt, wo er steht. Nur Diagnose.
  if [ "$(uname)" = "Linux" ]; then
    for p in "$wurzel" $(nachkommen "$wurzel"); do
      befehl=$(ps -o command= -p "$p" 2>/dev/null)
      case "$(echo "$befehl" | tr '[:upper:]' '[:lower:]')" in *godot*) ;; *) continue ;; esac
      echo "Wachhund: Faeden von $p ($(echo "$befehl" | cut -c1-120)):"
      for t in /proc/"$p"/task/*; do
        echo "  Faden ${t##*/} ($(cat "$t/comm" 2>/dev/null)), Zustand $(awk '{print $3}' "$t/stat" 2>/dev/null), wartet in $(cat "$t/wchan" 2>/dev/null)"
      done | head -n 80
    done
  fi
  [ "$(uname)" = "Darwin" ] && command -v sample >/dev/null 2>&1 || return 0
  liste=$(nachkommen "$wurzel")
  for p in $liste; do
    befehl=$(ps -o command= -p "$p" 2>/dev/null)
    case "$(echo "$befehl" | tr '[:upper:]' '[:lower:]')" in *godot*|*dotnet*|*msbuild*) ;; *) continue ;; esac
    n=$((n + 1)); [ "$n" -le 3 ] || break
    echo "Wachhund: Faden-Stapel von $p ($(echo "$befehl" | cut -c1-120)) (sample, 3 s):"
    sample "$p" 3 -mayDie 2>/dev/null | head -n 200 || true
  done
}

still_laufen() {
  local minuten=$1 sekunden aus folger wurzel groesse g ruhe=0 meldungen=0 rc
  shift
  sekunden=$(( minuten * 60 ))
  [ -n "${WACHHUND_SEKUNDEN_FUER_TESTS:-}" ] && sekunden=$WACHHUND_SEKUNDEN_FUER_TESTS
  aus=$(mktemp)
  # Ausgabe in eine Datei, ein Mitleser gibt sie sofort weiter (das Protokoll bleibt wie ohne Wachhund)
  "$@" > "$aus" 2>&1 &
  wurzel=$!
  tail -n +1 -f "$aus" &
  folger=$!
  groesse=0
  while kill -0 "$wurzel" 2>/dev/null; do
    sleep 1
    g=$(wc -c < "$aus" | tr -d ' ')
    if [ "$g" != "$groesse" ]; then groesse=$g; ruhe=0; continue; fi
    ruhe=$((ruhe + 1))
    if [ "$ruhe" -ge "$sekunden" ] && kill -0 "$wurzel" 2>/dev/null; then
      meldungen=$((meldungen + 1))
      echo "WACHHUND STILL: $((ruhe / 60)) Minuten ($ruhe s) ohne neue Ausgabe, Befehl laeuft weiter (Meldung $meldungen, keine Grenze geaendert): $*"
      still_angaben "$wurzel"
      ruhe=0
    fi
  done
  wait "$wurzel"
  rc=$?
  sleep 2
  kill "$folger" 2>/dev/null
  wait "$folger" 2>/dev/null
  rm -f "$aus"
  return "$rc"
}

grenze_laufen() {
  local sekunden=$1 wurzel t=0
  shift
  "$@" &
  wurzel=$!
  while kill -0 "$wurzel" 2>/dev/null; do
    if [ "$t" -ge "$sekunden" ]; then
      echo "FEHLER: ZEITGRENZE: nach $sekunden s nicht fertig, wird beendet (Wachhund, ganzer Prozessbaum): $*"
      still_angaben "$wurzel" 2>&1 | sed 's/^/Wachhund| /'
      beenden "$wurzel"
      wait "$wurzel" 2>/dev/null
      return 124
    fi
    sleep 1
    t=$((t + 1))
  done
  wait "$wurzel"
}

if [ "${1:-}" = "grenze" ]; then
  shift
  sekunden=${1:?Sekunden fehlen}
  shift
  grenze_laufen "$sekunden" "$@"
  exit $?
fi

if [ "${1:-}" = "still" ]; then
  shift
  minuten=${1:?Minuten fehlen}
  shift
  still_laufen "$minuten" "$@"
  exit $?
fi

if [ "${1:-}" = "selbsttest" ]; then
  # Weisung L-77, Modus still: stiller Befehl wird gemeldet und laeuft zu Ende (Rueckgabe des Befehls, Ausgabe vollstaendig);
  # Gegenprobe: ein Befehl mit laufender Ausgabe bekommt keine Meldung
  ausgabe=$(WACHHUND_SEKUNDEN_FUER_TESTS=2 still_laufen 1 bash -c 'echo anfang; sleep 5; echo ende; exit 5')
  rc=$?
  [ $rc -eq 5 ] || { echo "Selbsttest rot: still gibt $rc statt 5"; exit 1; }
  echo "$ausgabe" | grep -q "^WACHHUND STILL: " || { echo "Selbsttest rot: still ohne Meldung"; echo "$ausgabe"; exit 1; }
  echo "$ausgabe" | grep -q "^anfang$" && echo "$ausgabe" | grep -q "^ende$" || { echo "Selbsttest rot: still verliert Ausgabe"; echo "$ausgabe"; exit 1; }
  echo "$ausgabe" | grep -q "^Wachhund: Prozessbaum" || { echo "Selbsttest rot: still ohne Prozessbaum"; exit 1; }
  ausgabe=$(WACHHUND_SEKUNDEN_FUER_TESTS=3 still_laufen 1 bash -c 'for i in 1 2 3 4 5 6; do echo z$i; sleep 1; done')
  rc=$?
  [ $rc -eq 0 ] || { echo "Selbsttest rot: still (Gegenprobe) gibt $rc statt 0"; exit 1; }
  if echo "$ausgabe" | grep -q "WACHHUND STILL"; then echo "Selbsttest rot: Meldung trotz laufender Ausgabe"; echo "$ausgabe"; exit 1; fi
  [ "$(echo "$ausgabe" | grep -c '^z[1-6]$')" = 6 ] || { echo "Selbsttest rot: Gegenprobe verliert Ausgabe"; echo "$ausgabe"; exit 1; }
  # Gegenproben: Befehl endet rechtzeitig (Rueckgabe des Befehls), Befehl haengt (Rueckgabe 4, Zeile FEHLER, Kind beendet)
  WACHHUND_SEKUNDEN_FUER_TESTS=3 laufen 1 bash -c 'exit 7'
  [ $? -eq 7 ] || { echo "Selbsttest rot: Rueckgabe des Befehls fehlt"; exit 1; }
  kindpid=$(mktemp)
  ausgabe=$(WACHHUND_SEKUNDEN_FUER_TESTS=2 laufen 1 bash -c "sleep 300 & echo \$! > $kindpid; wait")
  rc=$?
  [ $rc -eq 4 ] || { echo "Selbsttest rot: Haenger gibt $rc statt 4"; exit 1; }
  echo "$ausgabe" | grep -q "^FEHLER: HAENGER" || { echo "Selbsttest rot: keine Zeile FEHLER: HAENGER"; exit 1; }
  if kill -0 "$(cat "$kindpid")" 2>/dev/null; then
    echo "Selbsttest rot: Kind $(cat "$kindpid") lebt noch"; exit 1
  fi
  rm -f "$kindpid"
  # Sammelliste 424: haengt ein Prozess namens crossgen2, liegt danach je Prozess eine Stapel-Datei vor und er ist beendet;
  # Gegenprobe: ein haengender Prozess mit anderem Namen bekommt keine Datei
  ordner=$(mktemp -d)
  kindpid=$(mktemp)
  ausgabe=$(WACHHUND_STAPEL="$ordner/s" WACHHUND_SEKUNDEN_FUER_TESTS=2 laufen 1 bash -c "(exec -a crossgen2 sleep 300) & echo \$! > $kindpid; sleep 300 & wait")
  rc=$?
  [ $rc -eq 4 ] || { echo "Selbsttest rot: Haenger crossgen2 gibt $rc statt 4"; exit 1; }
  cg=$(cat "$kindpid")
  [ -s "$ordner/s/crossgen2_$cg.txt" ] || { echo "Selbsttest rot: keine Stapel-Datei fuer crossgen2 (pid $cg)"; echo "$ausgabe"; exit 1; }
  grep -q "^Wachhund: crossgen2 pid $cg" "$ordner/s/crossgen2_$cg.txt" || { echo "Selbsttest rot: Stapel-Datei ohne Kopf"; exit 1; }
  echo "$ausgabe" | grep -q "Stapel von crossgen2 (pid $cg) gesichert" || { echo "Selbsttest rot: keine Zeile im Log"; exit 1; }
  [ "$(ls "$ordner/s" | wc -l | tr -d ' ')" = 1 ] || { echo "Selbsttest rot: Stapel-Datei auch fuer andere Prozesse: $(ls "$ordner/s")"; exit 1; }
  if kill -0 "$cg" 2>/dev/null; then echo "Selbsttest rot: crossgen2 $cg lebt noch"; exit 1; fi
  rm -rf "$ordner" "$kindpid"
  # Weisung L-80 (G1), Modus grenze, je mit und ohne timeout: Befehl rechtzeitig fertig = seine Rueckgabe; Gegenprobe
  # haengender Befehl = Rueckgabe 124, Zeile FEHLER: ZEITGRENZE, Kind beendet
  for ohne in 1; do
    grenze_laufen 5 bash -c 'exit 6'
    [ $? -eq 6 ] || { echo "Selbsttest rot: grenze gibt Rueckgabe des Befehls nicht"; exit 1; }
    kindpid=$(mktemp)
    ausgabe=$(grenze_laufen 2 bash -c "sleep 300 & echo \$! > $kindpid; wait")
    rc=$?
    [ $rc -eq 124 ] || { echo "Selbsttest rot: grenze Haenger gibt $rc statt 124"; exit 1; }
    echo "$ausgabe" | grep -q "^FEHLER: ZEITGRENZE" || { echo "Selbsttest rot: grenze ohne Zeile FEHLER: ZEITGRENZE"; echo "$ausgabe"; exit 1; }
    [ -n "$ohne" ] && { echo "$ausgabe" | grep -q "^Wachhund| Wachhund: Prozessbaum" || { echo "Selbsttest rot: grenze ohne Prozessbaum"; echo "$ausgabe"; exit 1; }; }
    sleep 1
    if kill -0 "$(cat "$kindpid")" 2>/dev/null; then echo "Selbsttest rot: grenze Kind lebt noch"; exit 1; fi
    rm -f "$kindpid"
  done
  # Gegenprobe zum Grund des eigenen Wegs: GNU timeout laesst den Enkel leben (nur wo timeout da ist)
  if command -v timeout >/dev/null 2>&1; then
    kindpid=$(mktemp)
    timeout 2 bash -c "sleep 300 & echo \$! > $kindpid; wait" >/dev/null 2>&1
    sleep 1
    if kill -0 "$(cat "$kindpid")" 2>/dev/null; then kill "$(cat "$kindpid")"; echo "Gegenprobe: timeout liess den Enkel leben (darum eigener Weg)"; fi
    rm -f "$kindpid"
  fi
  echo "Selbsttest gruen: Wachhund"
  exit 0
fi

minuten=${1:?Minuten fehlen}
shift
laufen "$minuten" "$@"
