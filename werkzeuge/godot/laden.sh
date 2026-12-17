#!/usr/bin/env bash
# Weisung L-80 (G2): Godot und Vorlagen laden mit Wiederholung bei Netzfehlern (godot_spiel 60: "curl: (56) Recv failure:
# Connection reset by peer" brach den Bau nach 4 s ab). Bis zu 4 Versuche, Pause 15, 30, 60 s; je Wiederholung eine Zeile
# "WIEDERHOLUNG n/4 nach s: curl Rueckgabe r" (zaehlt im Urteil nie als GitHub-Beleg). Die Pruefsumme prueft der Aufrufer
# danach wie bisher (Pflicht, nichts gelockert). Nach 4 Fehlversuchen: Zeile FEHLER und Rueckgabe des letzten curl.
#   laden.sh <zieldatei> <url>      laden.sh selbsttest
set -u
laden() {
  local ziel=$1 url=$2 versuch rc=0 pause
  for versuch in 1 2 3 4; do
    curl -sSfL -o "$ziel" "$url" && return 0
    rc=$?
    [ "$versuch" = 4 ] && break
    pause=$(( 15 * (1 << (versuch - 1)) ))
    [ -n "${LADEN_PAUSE_FUER_TESTS:-}" ] && pause=$LADEN_PAUSE_FUER_TESTS
    echo "WIEDERHOLUNG $versuch/4 nach $pause s: curl Rueckgabe $rc fuer $url"
    sleep "$pause"
  done
  echo "FEHLER: Laden nach 4 Versuchen nicht gelungen (curl Rueckgabe $rc): $url"
  return "$rc"
}
if [ "${1:-}" = "selbsttest" ]; then
  d=$(mktemp -d); echo inhalt > "$d/quelle"
  laden "$d/ziel" "file://$d/quelle" > "$d/aus" || { echo "Selbsttest rot: Laden einer vorhandenen Datei"; exit 1; }
  cmp -s "$d/quelle" "$d/ziel" || { echo "Selbsttest rot: Inhalt falsch"; exit 1; }
  ! grep -q WIEDERHOLUNG "$d/aus" || { echo "Selbsttest rot: Wiederholung ohne Fehler"; exit 1; }
  # Gegenprobe: fehlende Quelle = 3 Wiederholungen, dann FEHLER und Rueckgabe ungleich 0
  LADEN_PAUSE_FUER_TESTS=0 laden "$d/ziel2" "file://$d/fehlt" > "$d/aus2"; rc=$?
  [ "$rc" != 0 ] && [ "$(grep -c '^WIEDERHOLUNG' "$d/aus2")" = 3 ] && grep -q '^FEHLER: Laden nach 4' "$d/aus2" || { echo "Selbsttest rot: Gegenprobe (rc $rc)"; cat "$d/aus2"; exit 1; }
  # Netzfehler im 1. Versuch, danach da: gelingt mit genau einer Wiederholung
  ( sleep 1; echo spaet > "$d/spaet" ) &
  LADEN_PAUSE_FUER_TESTS=2 laden "$d/ziel3" "file://$d/spaet" > "$d/aus3" || { echo "Selbsttest rot: spaete Quelle"; cat "$d/aus3"; exit 1; }
  wait
  [ "$(grep -c '^WIEDERHOLUNG' "$d/aus3")" = 1 ] || { echo "Selbsttest rot: spaete Quelle ohne genau eine Wiederholung"; exit 1; }
  rm -rf "$d"; echo "Selbsttest gruen: laden"; exit 0
fi
laden "${1:?Zieldatei fehlt}" "${2:?URL fehlt}"
