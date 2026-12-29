#!/usr/bin/env bash
# S 0.84.0 (Plan GU-55 Teil T6): Update von der echten S 0.83.0 (altes Fenster mit Avalonia) auf diesen Bau (Startprogramm ohne
# Avalonia, Fenster in Godot unter ansicht/), Datei fuer Datei. Nur Windows in der CI (Job "werkzeug (pakete win-x64)", aufgerufen aus
# baue_stadtbau.sh win-x64 im Workflow CI, nach update_probe_pc.sh).
# Aufruf: update_probe_alt_neu.sh <volles Paket dieses Baus (.nupkg)> <Version dieses Baus> <Arbeitsordner>
# Ablauf:
#   1 Setup.exe von vS0.83.0 (echtes Release auf GitHub, Pruefsumme laut GitHub) still installieren.
#   2 Datenordner %APPDATA%\Fachinformatiker-Stadtbau mit je einer Datei in projekte, blueprints, strassenzuege, sicherungen,
#     exporte und einstellungen.json, fehler.log, update.log fuellen; Pruefsummen merken.
#   3 dieses Paket so einspielen, wie es das Update des Werkzeugs nach dem Laden tut (Velopack Update.exe apply mit dem Paket).
#   4 Erwartung: current\Stadtbau.exe hat die neue Version, current\ansicht\Ansicht.exe ist da, kein Avalonia mehr im Programmordner,
#     jede Datei aus 2 ist Byte fuer Byte gleich; update.log nur vorn gleich: Velopack-Haken des alten und neuen Programms schreiben
#     dort gewollt ihre Zeilen dazu (Updatequelle.Protokoll), der alte Inhalt muss unveraendert vorn stehen (Lauf 1725).
#   5 das neue Startprogramm startet das Fenster (Prozess Ansicht.exe erscheint), dessen Update-Suche antwortet, danach sind projekte, blueprints, strassenzuege,
#     sicherungen, exporte, einstellungen.json und fehler.log weiter gleich (kein Startfehler in fehler.log).
#   6 Deinstallation: die Daten bleiben.
# Rot (Rueckgabe 1) mit Zeilen FEHLER:.
set -Eeuo pipefail
trap 'echo "FEHLER: Abbruch in Zeile $LINENO (Rueckgabe $?): $BASH_COMMAND"' ERR
PAKET="$1"
VERSION="$2"
ARB="$3"
ALT_VERSION="0.83.0"
ID="Fachinformatiker-Stadtbau"
PY="${PYTHON:-python}"
if [ "${CI:-}" != "true" ]; then echo "FEHLER: die Probe installiert das Werkzeug und laeuft nur in der CI (CI=true)"; exit 1; fi
mkdir -p "$ARB"
INST="$(cygpath -u "$LOCALAPPDATA")/$ID"
DATEN="$(cygpath -u "$APPDATA")/$ID"
fehler() { echo "FEHLER: $1"; echo "--- update.log"; cat "$DATEN/update.log" 2>/dev/null || true; echo "--- fehler.log"; cat "$DATEN/fehler.log" 2>/dev/null || true; exit 1; }
# update_probe_pc.sh laesst die Daten nach der Deinstallation bewusst stehen: fuer diese Probe frisch
rm -rf "$DATEN"
[ ! -e "$INST/current" ] || fehler "$INST\\current gibt es schon (keine frische Probe)"

# 1 echte S 0.83.0
"$PY" -I - "$ARB/alt" "$ALT_VERSION" <<'PY'
import hashlib, json, os, sys, time, urllib.error, urllib.request
ziel, version = sys.argv[1], sys.argv[2]
os.makedirs(ziel, exist_ok=True)
kopf = {"Accept": "application/vnd.github+json", "User-Agent": "stadtbau-update-probe"}
if os.environ.get("GITHUB_TOKEN"):
    kopf["Authorization"] = "Bearer " + os.environ["GITHUB_TOKEN"]
def holen(url, accept=None):
    for versuch, pause in enumerate([15, 30, 60, None], 1):
        try:
            r = urllib.request.Request(url, headers=dict(kopf, **({"Accept": accept} if accept else {})))
            return urllib.request.urlopen(r, timeout=300).read()
        except (urllib.error.URLError, TimeoutError) as x:
            if (isinstance(x, urllib.error.HTTPError) and x.code < 500) or pause is None:
                raise
            print("WIEDERHOLUNG GitHub Versuch %d nach %d s (%s)" % (versuch + 1, pause, x), flush=True)
            time.sleep(pause)
rel = json.loads(holen("https://api.github.com/repos/papst2142-cmd/Fachinformatiker-Lernplattform/releases/tags/vS" + version))
asset = next(a for a in rel["assets"] if a["name"] == "Fachinformatiker-Stadtbau-win-Setup.exe")
daten = holen(asset["url"], "application/octet-stream")
soll = (asset.get("digest") or "").removeprefix("sha256:")
ist = hashlib.sha256(daten).hexdigest()
if soll and soll != ist:
    print("FEHLER: Pruefsumme von Setup.exe %s statt %s" % (ist, soll)); sys.exit(1)
open(os.path.join(ziel, "Setup.exe"), "wb").write(daten)
print("S %s: Setup.exe %d B, SHA-256 %s (GitHub %s)" % (version, len(daten), ist, soll or "ohne Angabe"))
PY
"$ARB/alt/Setup.exe" --silent || fehler "Setup.exe von S $ALT_VERSION Rueckgabe $?"
sleep 5
# Setup startet das alte Fenster; fuer die Probe beenden
taskkill //IM Stadtbau.exe //F >/dev/null 2>&1 || true
sleep 2
test -f "$INST/current/Stadtbau.exe" || fehler "Setup von S $ALT_VERSION hat nicht nach $INST installiert"
alt_ist="$(powershell -NoProfile -Command "(Get-Item '$(cygpath -w "$INST/current/Stadtbau.exe")').VersionInfo.ProductVersion" | tr -d '\r' | sed 's/+.*//')"
[ "$alt_ist" = "$ALT_VERSION" ] || fehler "installiert ist $alt_ist statt $ALT_VERSION"
test -f "$INST/current/Avalonia.Base.dll" || fehler "S $ALT_VERSION ohne Avalonia? (falsches Paket)"
echo "Probe 1: S $ALT_VERSION installiert ($INST)"

# 2 Daten wie bei Nico: echte Dateien aus den Testdaten (S 0.83.0), wie die Android-Probe update_probe_alt_neu_android.sh
TD="$(cd "$(dirname "$0")/../.." && pwd)/tests/Stadtbau.Tests/Testdaten"
DATEIEN=(projekte/probe.fisbau blueprints/probe.fisblueprint strassenzuege/probe.fisstrassenzug sicherungen/probe/probe.fisbau
         exporte/probe.fistadt einstellungen.json fehler.log update.log)
QUELLEN=("$TD/projekt_S0.83.0_senke.fisbau" "$TD/blueprint_S0.83.0_textur.fisblueprint" "$TD/strassenzug_S0.51.0.fisstrassenzug"
         "$TD/projekt_S0.83.0_senke.fisbau" "$TD/stadt_S0.80.4_senke.fistadt")
for i in "${!DATEIEN[@]}"; do
  d=${DATEIEN[$i]}
  mkdir -p "$(dirname "$DATEN/$d")"
  if [ -n "${QUELLEN[$i]:-}" ]; then
    cp "${QUELLEN[$i]}" "$DATEN/$d" || fehler "Testdatei ${QUELLEN[$i]} fehlt"
  else
    printf 'probe %s\n' "$d" > "$DATEN/$d"
  fi
done
printf '{"dunkel": true}\n' > "$DATEN/einstellungen.json"
summen() { (cd "$DATEN" && sha256sum "$@"); }
summen "${DATEIEN[@]}" > "$ARB/vorher.txt"
cp "$DATEN/update.log" "$ARB/update_vorher.log"
# update.log ist ein Protokoll: das Programm haengt dort bei jedem Velopack-Haken Zeilen an (gewollt). Pruefung: der alte Inhalt steht
# Byte fuer Byte unveraendert vorn, es wurde nur angehaengt (nichts gekuerzt, nichts ueberschrieben)
log_nur_angehaengt() {
  local n; n=$(wc -c < "$ARB/update_vorher.log")
  test -f "$DATEN/update.log" || fehler "$1: update.log weg"
  cmp -s -n "$n" "$ARB/update_vorher.log" "$DATEN/update.log" || fehler "$1: alter Inhalt von update.log veraendert"
  [ "$(wc -c < "$DATEN/update.log")" -ge "$n" ] || fehler "$1: update.log gekuerzt"
}
echo "Probe 2: ${#DATEIEN[@]} Dateien im Datenordner"

# 3 das Paket dieses Baus einspielen (wie UpdateManager.ApplyUpdatesAndRestart nach dem Laden, ohne Neustart)
"$INST/Update.exe" apply --silent --norestart --package "$(cygpath -w "$PAKET")" || fehler "Update.exe apply Rueckgabe $?"
ist=""
for _ in $(seq 1 45); do
  ist="$(powershell -NoProfile -Command "(Get-Item '$(cygpath -w "$INST/current/Stadtbau.exe")').VersionInfo.ProductVersion" 2>/dev/null | tr -d '\r' | sed 's/+.*//')" || true
  [ "$ist" = "$VERSION" ] && break
  sleep 4
done
taskkill //IM Stadtbau.exe //F >/dev/null 2>&1 || true
taskkill //IM Ansicht.exe //F >/dev/null 2>&1 || true

# 4 Programmordner und Daten
[ "$ist" = "$VERSION" ] || fehler "nach dem Update ist current\\Stadtbau.exe Version '$ist' statt $VERSION"
test -f "$INST/current/ansicht/Ansicht.exe" || fehler "current\\ansicht\\Ansicht.exe fehlt nach dem Update"
if ls "$INST/current" | grep -qi "^Avalonia"; then fehler "nach dem Update liegt noch Avalonia im Programmordner"; fi
grep -v "[ *]update.log$" "$ARB/vorher.txt" > "$ARB/ohne_log.txt"
summen -c "$ARB/ohne_log.txt" || fehler "Daten nach dem Update veraendert oder weg"
log_nur_angehaengt "nach dem Update"
echo "Probe 3/4: S $ALT_VERSION -> S $VERSION, Fenster in ansicht\\, kein Avalonia, alle ${#DATEIEN[@]} Dateien gleich"

# 5 das neue Startprogramm startet das Fenster
"$INST/current/Stadtbau.exe" > "$ARB/start.txt" 2>&1 &
start=$!
fenster=nein
for _ in $(seq 1 30); do
  if tasklist //FI "IMAGENAME eq Ansicht.exe" 2>/dev/null | grep -qi "Ansicht.exe"; then fenster=ja; break; fi
  sleep 1
done
sleep 3
laeuft=nein
if tasklist //FI "IMAGENAME eq Ansicht.exe" 2>/dev/null | grep -qi "Ansicht.exe"; then laeuft=ja; fi
[ "$fenster" = ja ] || fehler "das neue Startprogramm hat das Fenster (Ansicht.exe) nicht gestartet"
[ "$laeuft" = ja ] || fehler "das Fenster (Ansicht.exe) ging in den ersten 3 s von selbst wieder zu"
# EE-W40 (Lauf 52331662899): das Fenster fragt beim Start ein ZWEITES Stadtbau.exe (UpdateBote, --update-suchen) nach Updates. Das
# Ende per Bildname (taskkill //IM Stadtbau.exe) traf auch diesen Helfer mitten in der Suche; das Fenster schrieb dann zu Recht
# "Update: Das Startprogramm hat nicht geantwortet." nach fehler.log. Darum: erst warten, bis die Suche nach dem Update fertig
# beantwortet ist (Zeile in update.log, der Helfer ist zu), dann nur das von der Probe gestartete Startprogramm per Prozessnummer
# beenden. So prueft die Probe zusaetzlich, dass die Update-Suche des neuen Werkzeugs gleich nach dem Update antwortet.
haupt="$(cat "/proc/$start/winpid" 2>/dev/null || true)"
[ -n "$haupt" ] || fehler "Windows-Prozessnummer des Startprogramms nicht lesbar (/proc/$start/winpid)"
suche=nein
for _ in $(seq 1 90); do
  if grep -q "Keine neuere Version gefunden\.\|Neue Version gefunden: \|Suche gescheitert: " "$DATEN/update.log" 2>/dev/null; then suche=ja; break; fi
  sleep 1
done
[ "$suche" = ja ] || fehler "die Update-Suche des Fensters ist nach 90 s nicht fertig (keine Ergebniszeile in update.log)"
helfer=ja
for _ in $(seq 1 30); do
  n="$(powershell -NoProfile -Command "@(Get-Process Stadtbau -ErrorAction SilentlyContinue | Where-Object { \$_.Id -ne $haupt }).Count" | tr -d '\r')"
  if [ "$n" = 0 ]; then helfer=nein; break; fi
  sleep 1
done
[ "$helfer" = nein ] || fehler "der Update-Helfer (zweites Stadtbau.exe) ist 30 s nach seiner Antwort noch da"
# das Fenster liest die Antwort alle 100 ms; kurz Zeit lassen, bis ein Fehler dort sicher in fehler.log stuende
sleep 2
# Reihenfolge (Lauf 1727): erst das Startprogramm beenden, dann das Fenster. Das Startprogramm schreibt jedes Fenster-Ende mit
# Code ungleich 0 in den ersten 20 s als Startfehler nach fehler.log (gewollt, FensterStarten); ein erzwungenes Ende durch die
# Probe ist kein Startfehler und darf dort nicht landen. Ein echter Absturz vorher steht weiter in fehler.log (Pruefung unten).
taskkill //PID "$haupt" //F >/dev/null 2>&1 || true
wait "$start" 2>/dev/null || true
taskkill //IM Ansicht.exe //F >/dev/null 2>&1 || true
summen -c "$ARB/ohne_log.txt" || fehler "Daten nach dem ersten Start veraendert (fehler.log: Startfehler?)"
log_nur_angehaengt "nach dem ersten Start"
echo "Probe 5: das Fenster startet, Daten weiter gleich"

# 6 Deinstallation
"$INST/Update.exe" --silent uninstall || echo "Update.exe Rueckgabe $?"
for _ in $(seq 1 30); do [ -e "$INST/current/Stadtbau.exe" ] || break; sleep 2; done
[ ! -e "$INST/current/Stadtbau.exe" ] || fehler "Deinstallation hat $INST\\current nicht entfernt"
grep -v "[ *]update.log$\|[ *]fehler.log$" "$ARB/vorher.txt" > "$ARB/nach_deinst.txt"
summen -c "$ARB/nach_deinst.txt" || fehler "Daten nach der Deinstallation weg"
echo "Update-Probe S $ALT_VERSION -> S $VERSION: alles gut"
