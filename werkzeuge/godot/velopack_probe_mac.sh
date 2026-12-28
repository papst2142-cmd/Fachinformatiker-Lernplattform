#!/bin/bash
# Eine Engine, Weisung EE-W35 Punkt 3: Mac-Probe wie M1 (werkzeuge/godot/velopack_probe.sh fuer Windows). Velopack direkt im
# Godot-Programm (kein Starter), Installieren, Update 0.0.1 -> 0.0.2, Deinstallieren, mehrere Laeufe fuer die Streuung.
# Gemessen wird, ob bei einem Velopack-Schritt kurz ein Fenster des Programms erscheint. Nur Messung: nichts wird ausgeliefert,
# eigene Probe-Kennung, Ad-hoc-Signatur wie heute, keine Notarisierung.
# Aufruf: velopack_probe_mac.sh <Spiel.app aus export.sh osx-*> <Arbeitsordner> <Laeufe>
# Ablauf je Lauf (Phasen):
#   install  .pkg (vpk) mit installer -target CurrentUserHomeDirectory (wie Nicos Weg "Nur fuer mich", pkg_nur_benutzer.sh);
#            alles, was Velopack/der Installer dabei vom Programm startet, wird beobachtet (postinstall), danach beendet
#   normal   Gegenprobe: normaler Start ohne Velopack-Argumente; der Beobachter MUSS ein Fenster sehen (sonst ist er blind, rot)
#   update   Start mit LERNPLATTFORM_HAKEN_UPDATE=<Feed 0.0.2>: der Haken (src/Start/VelopackHaken.cs) ruft VelopackApp.Run, prueft
#            den Feed, laedt 0.0.2, WaitExitThenApplyUpdates (silent, ohne Neustart) und endet sofort (LERNPLATTFORM_HAKEN_SCHNELL=1,
#            Variante B wie Windows B/C); danach spielt Velopack ein; alles, was Velopack dabei startet, wird beobachtet
#   uninstall Mac-Weg von Velopack: hat das Update-Programm im Buendel einen Befehl uninstall, dann der, sonst wie ein Mensch am Mac
#            (Buendel loeschen); App-Ordner, Velopack-Reste und Datenordner werden danach festgehalten
# Fenster misst der Beobachter werkzeuge/godot/fenster_mac.swift von aussen (alle 50 ms: Prozesse mit Pfad, Startzeit, Argumente,
# Fenster onscreen > 0x0, Dock-Art und Vordergrund), weil der Haken unter macOS keine Fenster zaehlen kann.
# Ergebnis im Job-Log: Zeilen LAUF, SCHRITT, REIHE, BEFUND, FEHLER (Artefakte kann die Fachaufsicht nicht laden).
set -Eeuo pipefail
trap 'echo "FEHLER: Abbruch in Zeile $LINENO (Rueckgabe $?): $BASH_COMMAND"' ERR
EXPORT=$1; ARB=$2; N=$3
WURZEL=$(cd "$(dirname "$0")/../.." && pwd)
[ "${CI:-}" = "true" ] || { echo "FEHLER: die Probe installiert ein Programm und laeuft nur in der CI (CI=true)"; exit 1; }
[ "$(uname -s)" = Darwin ] || { echo "FEHLER: nur macOS"; exit 1; }
test -d "$EXPORT/Contents/MacOS" || { echo "FEHLER: kein Buendel $EXPORT"; exit 1; }
mkdir -p "$ARB"; ARB=$(cd "$ARB" && pwd)
ID="Fachinformatiker-Lernplattform-MacProbe"
TITEL="Lernplattform MacProbe"
EXE=Lernplattform
EREIG="$ARB/ereignisse.txt"; : > "$EREIG"
HAKEN="$ARB/haken.txt"; : > "$HAKEN"
jetzt() { perl -MTime::HiRes=time -e 'printf("%d\n", time()*1000)'; }
marke() { echo "MARKE $1 t=$(jetzt)" >> "$EREIG"; }
grenze() { bash "$WURZEL/werkzeuge/ci/wachhund.sh" grenze "$@"; }
echo "Rechner $(uname -m), bash $BASH_VERSION, macOS $(sw_vers -productVersion), vpk 1.2.161"

# 0 Beobachter bauen und starten (eine Instanz fuer die ganze Probe, gleiche Uhr wie jetzt())
s=$(jetzt)
swiftc -O "$WURZEL/werkzeuge/godot/fenster_mac.swift" -o "$ARB/fenster_mac" > "$ARB/swiftc.log" 2>&1 \
  || { cat "$ARB/swiftc.log"; echo "FEHLER: Beobachter (Swift) laesst sich nicht bauen"; exit 1; }
echo "BEOBACHTER gebaut ms=$(( $(jetzt) - s ))"
STOPP="$ARB/beobachter_stopp"; rm -f "$STOPP"
# Suchbegriffe: das installierte Buendel (Pfad unter ~/Applications enthaelt den Titel oder Lernplattform.app) und jedes
# Velopack-Programm (UpdateMac, auch aus einem Zwischenordner)
"$ARB/fenster_mac" 50 "$STOPP" "MacProbe" "/Lernplattform.app/" "/Spiel.app/" "UpdateMac" >> "$EREIG" 2> "$ARB/beobachter_fehler.txt" &
BEOB=$!
ende_beobachter() { touch "$STOPP"; sleep 0.5; kill "$BEOB" 2>/dev/null || true; }
trap ende_beobachter EXIT
for _ in $(seq 1 100); do grep -q "^BEOBACHTER bereit" "$EREIG" && break; sleep 0.1; done
grep -q "^BEOBACHTER bereit" "$EREIG" || { cat "$ARB/beobachter_fehler.txt"; echo "FEHLER: Beobachter startet nicht"; exit 1; }

fenster_von() { grep -E "^FENSTER an .* pid=$1 " "$EREIG" | head -n 1 || true; }
# Lauf 52276867844 (macos-15-intel): das installierte Programm endete nach dem Godot-Kopf mit "Abort trap: 6" (rc 134), ohne
# Zeile im Protokoll. Absturzbericht des Systems (DiagnosticReports, .ips) lesen: Ausnahme, Grund, Hinweis (asi), oberste Rahmen
ABSTURZ_SEIT="$ARB/absturz_seit"; touch "$ABSTURZ_SEIT"
absturz_bericht() {
  local f
  echo "  Absturzberichte seit der letzten Pruefung: $(find "$HOME/Library/Logs/DiagnosticReports" /Library/Logs/DiagnosticReports -maxdepth 1 -type f -newer "$ABSTURZ_SEIT" 2>/dev/null | wc -l | tr -d ' ')"
  find "$HOME/Library/Logs/DiagnosticReports" /Library/Logs/DiagnosticReports -maxdepth 1 -type f -newer "$ABSTURZ_SEIT" \( -iname "*Lernplattform*" -o -iname "*Fachinformatiker*" -o -iname "*Godot*" \) 2>/dev/null | head -n 2 > "$ARB/absturz_liste.txt" || true
  while IFS= read -r f; do
    echo "--- Absturzbericht $(basename "$f") ---"
    python3 -I - "$f" <<'PY' || head -c 3000 "$f"
import json, sys
t = open(sys.argv[1], encoding="utf-8", errors="replace").read()
kopf, _, rumpf = t.partition("\n")
try:
    b = json.loads(rumpf)
except ValueError:
    print(t[:3000]); sys.exit(0)
for k in ("exception", "termination", "asi", "lastExceptionBacktrace", "ktriageinfo"):
    if k in b: print(k, "=", json.dumps(b[k])[:1500])
bilder = b.get("usedImages", [])
for th in b.get("threads", []):
    if th.get("triggered"):
        for r in th.get("frames", [])[:25]:
            i = r.get("imageIndex", -1)
            name = bilder[i].get("name", "?") if 0 <= i < len(bilder) else "?"
            print("  rahmen", name, r.get("symbol", "?"), r.get("imageOffset", ""))
PY
  done < "$ARB/absturz_liste.txt"
  touch "$ABSTURZ_SEIT"
}
# Lauf 52279662342 (macos-15-intel): auch der unveraenderte Export endet ohne Argumente nach dem Godot-Kopf mit Abort trap 6,
# vor dem Haken (haken=0): Vulkan (MoltenVK) startet auf dem Intel-Mac der CI nicht. Die App kennt das (Startweg, mac_probe.sh):
# sie startet den Godot-Teil dort mit "--rendering-method gl_compatibility". Darum bekommen auf x86_64 alle eigenen Starts dieser
# Probe von Anfang an dieses Engine-Argument (kein Neustart nach Absturz); die Vorprobe "export" ohne es haelt den Grund fest.
# Starts von Velopack/System (postinstall: open) bekommen es nicht: sie werden gemessen, wie sie sind.
ZUSATZ=()
[ "$(uname -m)" != x86_64 ] || ZUSATZ=(--rendering-method gl_compatibility)
if [ ${#ZUSATZ[@]} = 0 ]; then echo "ZUSATZ fuer eigene Starts: keiner"; else echo "ZUSATZ fuer eigene Starts: ${ZUSATZ[*]}"; fi
vorprobe() { # $1 Name, $2 Programm, Rest Argumente: startet das Programm kurz (bis Fenster oder 12 s), meldet Fenster, Rueckgabe, Haken
  local pid f="" lebt=ja rc=0 name=$1 prog=$2; shift 2
  LERNPLATTFORM_HAKEN_PROBE="$HAKEN" LERNPLATTFORM_HAKEN_VELOPACK=1 "$prog" "$@" > "$ARB/vorprobe_$name.log" 2>&1 &
  pid=$!
  echo "EIGEN lauf=0 phase=vorprobe_$name pid=$pid" >> "$EREIG"
  for _ in $(seq 1 120); do f=$(fenster_von "$pid"); [ -z "$f" ] || break; kill -0 "$pid" 2>/dev/null || break; sleep 0.1; done
  kill -0 "$pid" 2>/dev/null || lebt=nein
  kill "$pid" 2>/dev/null || true
  wait "$pid" 2>/dev/null || rc=$?
  echo "VORPROBE $name args=[$*] fenster=$([ -n "$f" ] && echo ja || echo nein) lief_noch=$lebt rc=$rc haken_gesamt=$(grep -c "^HAKEN" "$HAKEN" || true)"
  if [ -z "$f" ]; then tail -n 15 "$ARB/vorprobe_$name.log" | cut -c1-200 | sed 's/^/  | /'; sleep 3; absturz_bericht; fi
}
# Vorprobe 1: der Export unveraendert (wie godot_spiel / mac_probe.sh, dort laeuft er)
vorprobe export "$(find "$EXPORT/Contents/MacOS" -maxdepth 1 -type f | head -n 1)"
[ ${#ZUSATZ[@]} = 0 ] || vorprobe export_zusatz "$(find "$EXPORT/Contents/MacOS" -maxdepth 1 -type f | head -n 1)" "${ZUSATZ[@]}"

# 1 zwei Fassungen aus demselben Export: Buendel Lernplattform.app, Programm Lernplattform (wie das echte), eigene Kennung
for v in 0.0.1 0.0.2; do
  pub="$ARB/pub_$v"; rm -rf "$pub"; mkdir -p "$pub"
  app="$pub/Lernplattform.app"
  cp -R "$EXPORT" "$app"
  alt=$(find "$app/Contents/MacOS" -maxdepth 1 -type f | head -n 1); altname=$(basename "$alt")
  [ "$altname" = "$EXE" ] || mv "$alt" "$app/Contents/MacOS/$EXE"
  # Godot sucht das Paket neben dem Programmnamen (Resources/<Programm>.pck)
  [ ! -f "$app/Contents/Resources/$altname.pck" ] || [ "$altname" = "$EXE" ] || mv "$app/Contents/Resources/$altname.pck" "$app/Contents/Resources/$EXE.pck"
  /usr/libexec/PlistBuddy -c "Set :CFBundleExecutable $EXE" "$app/Contents/Info.plist"
  /usr/libexec/PlistBuddy -c "Set :CFBundleIdentifier io.github.papst2142cmd.lernplattform.macprobe" "$app/Contents/Info.plist"
  echo "$v" > "$app/Contents/Resources/probe_version.txt"
  codesign --force --deep --sign - "$app" > /dev/null 2>&1
  codesign --verify --deep --strict "$app" || { echo "FEHLER: Ad-hoc-Signatur $v ungueltig"; exit 1; }
  [ "$v" != 0.0.1 ] || vorprobe umbenannt "$app/Contents/MacOS/$EXE" ${ZUSATZ[@]+"${ZUSATZ[@]}"}
  [ "$v" != 0.0.1 ] || echo "BUENDEL Programm vorher '$altname' jetzt '$EXE', Resources: $(ls "$app/Contents/Resources" | tr '\n' ' ' | cut -c1-300)"
  s=$(jetzt)
  vpk pack -u "$ID" -v "$v" -p "$app" -e "$EXE" --packTitle "$TITEL" -o "$ARB/feed_$v" > "$ARB/pack_$v.log" 2>&1 \
    || { tail -n 40 "$ARB/pack_$v.log"; echo "FEHLER: vpk pack $v"; exit 1; }
  grep -E "INF|WRN|ERR" "$ARB/pack_$v.log" | sed 's/^/  vpk | /' | cut -c1-220 | head -n 20
  echo "PACK $v ms=$(( $(jetzt) - s ))"
  # das Quell-Buendel weg, damit der Installer nicht dorthin "umzieht" (gleiche Kennung schon auf der Platte)
  rm -rf "$pub"
done
ls -la "$ARB/feed_0.0.1" "$ARB/feed_0.0.2"
PKG=$(ls "$ARB"/feed_0.0.1/*.pkg | head -n 1)
test -f "$PKG" || { echo "FEHLER: kein .pkg im Feed 0.0.1"; exit 1; }
bash "$WURZEL/werkzeuge/pakete/pkg_nur_benutzer.sh" "$PKG"
# Was das Paket nach dem Installieren selbst tut (Skripte von Velopack), einmal ins Protokoll
pkgutil --expand "$PKG" "$ARB/pkg_innen"
for f in $(find "$ARB/pkg_innen" -type f \( -name postinstall -o -name preinstall \) ); do
  echo "--- Paket-Skript ${f#$ARB/pkg_innen/} ---"; head -n 40 "$f"
done
for f in $(find "$ARB/pkg_innen" -name PackageInfo); do echo "--- ${f#$ARB/pkg_innen/} ---"; head -c 1500 "$f"; echo; done
rm -rf "$ARB/pkg_innen"
# keine Reste einer frueheren Probe
# (Lauf 52276022570: diese Pruefung schlug an, ohne zu sagen, was sie fand: jetzt mit Fundliste)
alt=$(find "$HOME/Applications" /Applications -maxdepth 1 -iname "*MacProbe*" 2>/dev/null || true)
[ -z "$alt" ] || { echo "FEHLER: Probe-Buendel gibt es schon (keine frische Probe): $alt"; ls -la "$HOME/Applications" /Applications 2>&1 | head -n 40; exit 1; }

APP=""   # installiertes Buendel, nach dem ersten Installieren bekannt
programme_weg() { # alle Programme aus dem installierten Buendel beenden, bis keins mehr laeuft
  [ -n "$APP" ] || return 0
  pkill -f "$APP/Contents/MacOS/" 2>/dev/null || true
  for _ in $(seq 1 50); do pgrep -f "$APP/Contents/MacOS/" > /dev/null || return 0; sleep 0.2; done
  pkill -9 -f "$APP/Contents/MacOS/" 2>/dev/null || true; sleep 1
}
haken_bis=$(wc -l < "$HAKEN" | tr -d ' ')   # Haken-Zeilen der Vorproben zaehlen nicht in den Laeufen (Zeilen VORPROBE)
haken_zeilen() { # neue Zeilen des Hakens seit der letzten Phase in die Ereignisse
  local n; n=$(wc -l < "$HAKEN" | tr -d ' ')
  if [ "$n" -gt "$haken_bis" ]; then sed -n "$((haken_bis + 1)),${n}p" "$HAKEN" | sed "s/^/HAKENZEILE $1 /" >> "$EREIG"; fi
  haken_bis=$n
}
# alle Haken-Starts bekommen dieselbe Umgebung wie unter Windows (Datei mit vollem Pfad, Velopack an)
export LERNPLATTFORM_HAKEN_PROBE="$HAKEN" LERNPLATTFORM_HAKEN_VELOPACK=1

for i in $(seq 1 "$N"); do
  # ---- install ----
  marke "lauf=$i phase=install anfang"
  vor=$(ls -1 "$HOME/Applications" 2>/dev/null | sort || true)
  s=$(jetzt)
  rc=0; grenze 300 installer -pkg "$PKG" -target CurrentUserHomeDirectory > "$ARB/installer_$i.log" 2>&1 || rc=$?
  inst_ms=$(( $(jetzt) - s ))
  [ "$rc" = 0 ] || { cat "$ARB/installer_$i.log"; echo "FEHLER: installer Lauf $i Rueckgabe $rc"; exit 1; }
  if [ -z "$APP" ]; then
    cat "$ARB/installer_$i.log"
    neu=$(comm -13 <(echo "$vor") <(ls -1 "$HOME/Applications" | sort) | grep "\.app$" | head -n 1 || true)
    [ -n "$neu" ] || { echo "FEHLER: kein neues Buendel in ~/Applications ($(ls "$HOME/Applications" | tr '\n' ' '))"; mdfind "kMDItemCFBundleIdentifier == 'io.github.papst2142cmd.lernplattform.macprobe'" || true; exit 1; }
    APP="$HOME/Applications/$neu"
    echo "INSTALLIERT nach $APP"; ls -la "$APP/Contents/MacOS"
    /usr/libexec/PlistBuddy -c "Print :CFBundleExecutable" -c "Print :CFBundleIdentifier" "$APP/Contents/Info.plist" || true
    UPD=$(find "$APP/Contents/MacOS" -maxdepth 1 -type f -iname "Update*" | head -n 1)
    echo "Velopack-Programm im Buendel: ${UPD:-keins}"
    if [ -n "$UPD" ]; then echo "--- $(basename "$UPD") --help ---"; grenze 30 "$UPD" --help > "$ARB/update_hilfe.txt" 2>&1 || true; head -n 40 "$ARB/update_hilfe.txt"; fi
    # Lauf 52276867844: die Hilfe einmal hier lesen, nicht in jeder Deinstallation (dort zaehlte der Beobachter den Aufruf als
    # von Velopack gestartetes Programm)
    UNINSTALL_BEFEHL=nein
    if grep -qiE "^[[:space:]]*(UpdateMac[[:space:]]+)?uninstall" "$ARB/update_hilfe.txt" 2>/dev/null; then UNINSTALL_BEFEHL=ja; fi
    echo "DEINSTALLIER-BEFEHL im Velopack-Programm: $UNINSTALL_BEFEHL"
  fi
  test -x "$APP/Contents/MacOS/$EXE" || { echo "FEHLER: Lauf $i: $APP/Contents/MacOS/$EXE fehlt nach dem Installieren"; exit 1; }
  # Der Installer bzw. das Paket-Skript startet das Programm evtl. selbst: bis 20 s darauf warten, dann noch 8 s beobachten
  post=-; s2=$(jetzt)
  for _ in $(seq 1 200); do pgrep -f "$APP/Contents/MacOS/" > /dev/null && { post=$(( $(jetzt) - s2 )); break; }; sleep 0.1; done
  [ "$post" = - ] || sleep 8
  [ "$post" != - ] || { echo "  kein Programm nach dem Installer (postinstall: open)"; absturz_bericht; }
  programme_weg
  haken_zeilen "lauf=$i phase=install"
  marke "lauf=$i phase=install ende"
  echo "LAUF $i install installer_ms=$inst_ms programm_nach_installer_ms=$post"

  # ---- normal (Gegenprobe Fenster) ----
  marke "lauf=$i phase=normal anfang"
  s=$(jetzt)
  "$APP/Contents/MacOS/$EXE" ${ZUSATZ[@]+"${ZUSATZ[@]}"} > "$ARB/normal_$i.log" 2>&1 &
  pid=$!
  echo "EIGEN lauf=$i phase=normal pid=$pid" >> "$EREIG"
  f=""; for _ in $(seq 1 600); do f=$(fenster_von "$pid"); [ -z "$f" ] || break; kill -0 "$pid" 2>/dev/null || break; sleep 0.1; done
  fenster_ms=-; [ -z "$f" ] || fenster_ms=$(( $(echo "$f" | grep -oE "t=[0-9]+" | cut -d= -f2) - s ))
  lebt=ja; kill -0 "$pid" 2>/dev/null || lebt=nein
  sleep 2; programme_weg
  haken_zeilen "lauf=$i phase=normal"
  marke "lauf=$i phase=normal ende"
  echo "LAUF $i normal fenster_ab_aufruf_ms=$fenster_ms lief_noch=$lebt"
  [ -n "$f" ] || { echo "  (kein Fenster) letzte Zeilen:"; tail -n 15 "$ARB/normal_$i.log" | cut -c1-200 | sed 's/^/  | /'; absturz_bericht; }

  # ---- update 0.0.1 -> 0.0.2 ----
  marke "lauf=$i phase=update anfang"
  s=$(jetzt)
  LERNPLATTFORM_HAKEN_UPDATE="$ARB/feed_0.0.2" LERNPLATTFORM_HAKEN_SCHNELL=1 "$APP/Contents/MacOS/$EXE" ${ZUSATZ[@]+"${ZUSATZ[@]}"} > "$ARB/update_$i.log" 2>&1 &
  pid=$!
  echo "EIGEN lauf=$i phase=update pid=$pid" >> "$EREIG"
  ende=-; for _ in $(seq 1 1200); do kill -0 "$pid" 2>/dev/null || { ende=$(( $(jetzt) - s )); break; }; sleep 0.1; done
  haengt=nein
  if [ "$ende" = - ]; then haengt=ja; kill -9 "$pid" 2>/dev/null || true; fi
  wait "$pid" 2>/dev/null && urc=0 || urc=$?
  ist=""; fertig=-
  for _ in $(seq 1 600); do
    ist=$(tr -d '\r\n' < "$APP/Contents/Resources/probe_version.txt" 2>/dev/null || true)
    [ "$ist" = 0.0.2 ] && { fertig=$(( $(jetzt) - s )); break; }
    sleep 0.2
  done
  # Velopack koennte nach dem Einspielen noch etwas starten: 6 s weiter beobachten, dann alles beenden
  sleep 6
  nachher=$(pgrep -f "$APP/Contents/MacOS/" | tr '\n' ',' || true)
  programme_weg
  haken_zeilen "lauf=$i phase=update"
  marke "lauf=$i phase=update ende"
  echo "LAUF $i update programm_ende_ms=$ende rc=$urc haengt=$haengt eingespielt_ms=$fertig version=$ist danach_laufend=${nachher:-keins}"
  if [ "$ist" != 0.0.2 ]; then
    echo "FEHLER: Lauf $i: nach dem Update ist die Fassung '$ist' statt 0.0.2"; tail -n 20 "$ARB/update_$i.log" | cut -c1-200 | sed 's/^/  | /'
    absturz_bericht
    tail -n 20 "$HAKEN" | sed 's/^/  haken | /'
    find "$HOME/Library" -maxdepth 3 -iname "*velopack*" 2>/dev/null | head -n 10
    for l in $(find "$HOME/Library/Logs" "$HOME/Library/Caches" -maxdepth 3 -iname "*velopack*.log" 2>/dev/null); do echo "--- $l ---"; tail -n 40 "$l"; done
    exit 1
  fi

  # ---- uninstall ----
  marke "lauf=$i phase=uninstall anfang"
  s=$(jetzt); weg=geloescht
  UPD=$(find "$APP/Contents/MacOS" -maxdepth 1 -type f -iname "Update*" | head -n 1)
  if [ -n "$UPD" ] && [ "$UNINSTALL_BEFEHL" = ja ]; then
    weg=uninstall-befehl
    grenze 120 "$UPD" uninstall --silent > "$ARB/uninstall_$i.log" 2>&1 || echo "  Deinstallier-Befehl Rueckgabe $?"
  fi
  sleep 3   # was Velopack hier startet, soll der Beobachter sehen
  [ ! -d "$APP" ] || rm -rf "$APP"
  un_ms=$(( $(jetzt) - s ))
  programme_weg
  haken_zeilen "lauf=$i phase=uninstall"
  marke "lauf=$i phase=uninstall ende"
  reste=$(find "$HOME/Library" "$HOME/Applications" -maxdepth 3 -iname "*MacProbe*" 2>/dev/null | sed "s|$HOME|~|" | tr '\n' ' ' || true)
  quittung=$(pkgutil --volume "$HOME" --pkgs 2>/dev/null | grep -ci macprobe || true)
  daten=$(ls -d "$HOME/Library/Application Support/Fachinformatiker-Lernplattform" "$HOME/Library/Application Support/Godot/app_userdata/Fachinformatiker Lernplattform Spiel" 2>/dev/null | sed "s|$HOME|~|" | tr '\n' ',' || true)
  echo "LAUF $i uninstall weg=$weg ms=$un_ms reste=[${reste}] paket_quittung=$quittung datenordner=[${daten}]"
  # naechster Lauf wieder frisch: Quittung des Installers vergessen (sonst gilt er als Update einer vorhandenen Fassung)
  for p in $(pkgutil --volume "$HOME" --pkgs 2>/dev/null | grep -i macprobe || true); do pkgutil --volume "$HOME" --forget "$p" > /dev/null 2>&1 || true; done
  rm -rf "$HOME/Library/Caches/$ID" "$HOME/Library/Caches/velopack/$ID" 2>/dev/null || true
done

ende_beobachter; trap - EXIT
grep -E "^TAKT|^BEOBACHTER" "$EREIG" | tail -n 3
[ ! -s "$ARB/beobachter_fehler.txt" ] || { echo "--- Beobachter stderr ---"; head -n 20 "$ARB/beobachter_fehler.txt"; }
echo "--- Haken-Zeilen (alle) ---"; cut -c1-260 "$HAKEN"
echo "--- Auswertung ---"
python3 -I - "$EREIG" "$HOME" <<'PY'
import re, statistics, sys
datei, home = sys.argv[1], sys.argv[2]
zeilen = open(datei, encoding="utf-8", errors="replace").read().splitlines()
def kv(z):
    return dict(re.findall(r"(\w+)=(\S*)", z))
phasen = []            # (lauf, phase, anfang, ende)
offen = {}
eigen = {}             # pid -> (lauf, phase)
prozesse = {}          # pid -> dict (letzter Lebenslauf)
liste = []
haken = {}             # (lauf, phase) -> [zeilen]
for z in zeilen:
    d = kv(z)
    if z.startswith("MARKE "):
        key = (int(d["lauf"]), d["phase"])
        if z.rstrip().split()[3] == "anfang":
            offen[key] = int(d["t"])
        else:
            phasen.append((key[0], key[1], offen.pop(key), int(d["t"])))
    elif z.startswith("EIGEN "):
        eigen[int(d["pid"])] = (int(d["lauf"]), d["phase"])
    elif z.startswith("HAKENZEILE "):
        haken.setdefault((int(d["lauf"]), d["phase"]), []).append(z)
    elif z.startswith("PROZESS neu"):
        p = {"pid": int(d["pid"]), "start": int(d["start"]), "gesehen": int(d["t"]), "pfad": d["pfad"].replace("~", " "),
             "args": d.get("args", "-"), "fenster_an": None, "sichtbar": 0, "ende": None, "dock": False, "vorn": False, "dock_an": None}
        if p["start"] <= 0:
            p["start"] = None   # Startzeit nicht lesbar (Prozess endete gerade); Zeiten ab Start dann unbekannt
        prozesse[p["pid"]] = p; liste.append(p)
    elif z.startswith("FENSTER an") and int(d["pid"]) in prozesse:
        p = prozesse[int(d["pid"])]
        if p["fenster_an"] is None: p["fenster_an"] = int(d["t"])
        p["groesse"] = d.get("groesse")
    elif z.startswith("FENSTER aus") and int(d["pid"]) in prozesse:
        prozesse[int(d["pid"])]["sichtbar"] += int(d["sichtbar_ms"])
    elif z.startswith("APP ") and int(d["pid"]) in prozesse:
        p = prozesse[int(d["pid"])]
        p["dock"] |= d.get("art") == "regular"; p["vorn"] |= d.get("vorn") == "1"
        if d.get("art") == "regular" and p["dock_an"] is None: p["dock_an"] = int(d["t"])
    elif z.startswith("PROZESS ende") and int(d["pid"]) in prozesse:
        prozesse[int(d["pid"])]["ende"] = int(d["t"])
def phase_von(t):
    for l, ph, a, e in phasen:
        if a - 200 <= t <= e:
            return l, ph
    return None
reihen = {}
def reihe(name, wert):
    if wert is not None: reihen.setdefault(name, []).append(wert)
fenster_lauf = {}      # (phase, art) -> Laeufe mit Fenster
dock_lauf = {}         # (phase, art) -> Laeufe mit Dock-Symbol (activationPolicy regular)
for p in liste:
    ort = phase_von(p["gesehen"])
    if ort is None:
        print("PROZESS ausserhalb der Phasen pid=%d pfad=%s" % (p["pid"], p["pfad"])); continue
    if not (p["pfad"].startswith(home + "/Applications/") or "UpdateMac" in p["pfad"] or "MacProbe" in p["pfad"]):
        print("SCHRITT lauf=%d phase=%s fremdes_programm pfad=%s (zaehlt nicht)" % (ort[0], ort[1], p["pfad"])); continue
    wer = "eigen" if eigen.get(p["pid"]) == ort else "velopack/system"
    prog = p["pfad"].rsplit("/", 1)[-1]
    hook = "--veloapp" in p["args"]
    st = p["start"]
    f_ms = p["fenster_an"] - st if p["fenster_an"] is not None and st else None
    dauer = p["ende"] - st if p["ende"] is not None and st else None
    dock_ms = p["dock_an"] - st if p["dock_an"] is not None and st else None
    print("SCHRITT lauf=%d phase=%s gestartet_von=%s programm=%s args=%s fenster=%s fenster_ab_start_ms=%s sichtbar_ms=%s groesse=%s dauer_ms=%s dock=%s dock_ab_start_ms=%s vorn=%s erkannt_nach_ms=%s"
          % (ort[0], ort[1], wer, prog, p["args"][:260], "ja" if p["fenster_an"] is not None else "nein", f_ms, p["sichtbar"], p.get("groesse", "-"), dauer,
             "ja" if p["dock"] else "nein", dock_ms, "ja" if p["vorn"] else "nein", p["gesehen"] - st if st else "-"))
    art = "%s/%s%s" % (ort[1], wer, "/hook" if hook else "")
    if prog == "Lernplattform":
        fenster_lauf.setdefault(art, set())
        if p["fenster_an"] is not None: fenster_lauf[art].add(ort[0])
        dock_lauf.setdefault(art, set())
        if p["dock"]: dock_lauf[art].add(ort[0])
        reihe("%s programm_start_bis_dock_ms" % art, dock_ms)
        reihe("%s programm_start_bis_fenster_ms" % art, f_ms)
        reihe("%s programm_dauer_ms" % art, dauer)
        reihe("%s fenster_sichtbar_ms" % art, p["sichtbar"] if f_ms is not None else None)
    else:
        reihe("%s %s_dauer_ms" % (art, prog), dauer)
        fenster_lauf.setdefault(art + "/" + prog, set())
        if p["fenster_an"] is not None: fenster_lauf[art + "/" + prog].add(ort[0])
for (l, ph), zs in sorted(haken.items()):
    for z in zs:
        m = re.search(r"HAKEN uhr=\S+ ms=(\d+)", z)
        if m: reihe("%s haken_ab_prozessstart_ms" % ph, int(m.group(1)))
        if "FEHLER" in z or "SOFORTENDE" in z or "UPDATE" in z or "VELOPACK" in z:
            print("HAKEN lauf=%d phase=%s %s" % (l, ph, z.split(" ", 3)[-1][:200]))
laeufe = sorted({l for l, _, _, _ in phasen})
for name, w in sorted(reihen.items()):
    w = sorted(w)
    print("REIHE %s n=%d min=%d median=%d max=%d" % (name, len(w), w[0], int(statistics.median(w)), w[-1]))
for art, s in sorted(fenster_lauf.items()):
    print("FENSTERZAHL %s laeufe_mit_fenster=%d von %d" % (art, len(s), len(laeufe)))
for art, s in sorted(dock_lauf.items()):
    print("DOCKZAHL %s laeufe_mit_dock_symbol=%d von %d" % (art, len(s), len(laeufe)))
# Befund
fehler = []
gegen = fenster_lauf.get("normal/eigen", set())
if len(gegen) != len(laeufe):
    fehler.append("Gegenprobe: der normale Start zeigte nur in %d von %d Laeufen ein Fenster (Beobachter blind?)" % (len(gegen), len(laeufe)))
hooks = {a: s for a, s in fenster_lauf.items() if "/hook" in a}
velo = {a: s for a, s in fenster_lauf.items() if "velopack/system" in a}
print("BEFUND Gegenprobe: normaler Start mit Fenster in %d von %d Laeufen" % (len(gegen), len(laeufe)))
print("BEFUND Velopack-Haken-Starts (Argumente --veloapp-*): %s" % (", ".join("%s %d Laeufe mit Fenster" % (a, len(s)) for a, s in sorted(hooks.items())) or "keine (Velopack ruft das Programm am Mac mit keinem Haken-Schritt auf)"))
print("BEFUND von Velopack/System gestartete Programme: %s" % (", ".join("%s: %d Laeufe mit Fenster" % (a, len(s)) for a, s in sorted(velo.items())) or "keine"))
upd = fenster_lauf.get("update/eigen", set())
print("BEFUND Update-Aufruf (Haken im Modul-Start, danach sofortiges Ende): Fenster in %d von %d Laeufen, Dock-Symbol in %d von %d Laeufen" % (len(upd), len(laeufe), len(dock_lauf.get("update/eigen", set())), len(laeufe)))
for f in fehler: print("FEHLER: " + f)
sys.exit(1 if fehler else 0)
PY
echo "Velopack-Probe Mac: fertig"
