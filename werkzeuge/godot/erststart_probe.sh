#!/usr/bin/env bash
# Eine Engine U1 Schritt 5 (Weisung EE-W26, Hinweis 1): erster Start nach der Installation, neuer Weg gegen die heutige App.
# Aufruf: erststart_probe.sh <Godot-Export Windows> <Starter (dotnet publish)> <heutige App (dotnet publish Lernplattform.Desktop)> <Arbeitsordner>
# Massstab "nie langsamer als A 1.67.9": gemessen wird je Weg vom Prozessstart von Lernplattform.exe (Velopack startet es am Ende
# von Setup, nur ohne --silent) bis das erste Fenster sichtbar ist (MainWindowHandle des Fenster-Programms ungleich 0):
#   app:  heutige Avalonia-App (Lernplattform.exe = Fenster-Programm)
#   neu:  Starter ohne Fenster (Lernplattform.exe) startet das Godot-Programm (Spiel.exe = Fenster-Programm)
# Je Runde frisch installiert (eigene Probe-Kennung je Weg), erster Start durch Setup, danach ein zweiter (warmer) Start, dann
# deinstalliert. 6 Runden (EE-W27: mehr Runden), Reihenfolge je Runde gewechselt. Alle Einzelwerte und je Weg kleinster/Median/groesster Wert.
# Gegenprobe zur Vermutung Virenschutz: je Runde eine NEUE Programmdatei (Kopie von whoami.exe mit angehaengten Zufallsbytes,
# also unbekannter Inhalt) zweimal starten; ist der erste Aufruf deutlich langsamer als der zweite, kostet jede neue Datei beim
# ersten Start Zeit, unabhaengig vom Programm. Nur Probe in der CI, nichts wird ausgeliefert. Keine Grenze (Werte an Chat/Nico).
set -Eeuo pipefail
trap 'echo "FEHLER: Abbruch in Zeile $LINENO (Rueckgabe $?): $BASH_COMMAND"' ERR
EXPORT="$1"; STARTER="$2"; APP="$3"; ARB="$4"
[ "${CI:-}" = "true" ] || { echo "FEHLER: die Probe installiert Programme und laeuft nur in der CI (CI=true)"; exit 1; }
[ -f "$STARTER/Lernplattform.exe" ] && [ -f "$APP/Lernplattform.exe" ] && [ -f "$EXPORT/Spiel.exe" ] \
  || { echo "FEHLER: Export, Starter oder heutige App fehlt"; exit 1; }
mkdir -p "$ARB"
jetzt() { date +%s%3N; }
fehler() { echo "FEHLER: $1"; exit 1; }

# Fenster-Uhr: wartet (eigener PowerShell-Prozess, 50-ms-Takt) bis Lernplattform.exe laeuft und das Fenster-Programm ein
# sichtbares Hauptfenster hat; Ausgabe "FENSTER ms=<seit Prozessstart Lernplattform.exe>" oder "FENSTER fehlt".
cat > "$ARB/fenster.ps1" <<'PS'
param([string]$Fenster, [int]$Sekunden, [string]$NachPid = "0")
Add-Type -AssemblyName System.Drawing
Add-Type @"
using System; using System.Runtime.InteropServices;
public static class Fensterbild {
  [StructLayout(LayoutKind.Sequential)] public struct RECT { public int L; public int O; public int R; public int U; }
  [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
  [DllImport("user32.dll")] public static extern bool PrintWindow(IntPtr h, IntPtr dc, uint flags);
}
"@
$ende = (Get-Date).AddSeconds($Sekunden)
while ((Get-Date) -lt $ende) {
  $s = Get-Process -Name Lernplattform -ErrorAction SilentlyContinue | Where-Object { $_.Id -ne [int]$NachPid } | Sort-Object StartTime | Select-Object -First 1
  # nur ein Fenster-Programm, das nach diesem Lernplattform.exe gestartet wurde (kein Rest aus dem Start davor)
  $f = $null
  if ($s) { $f = Get-Process -Name $Fenster -ErrorAction SilentlyContinue | Where-Object { $_.MainWindowHandle -ne 0 -and $_.StartTime -ge $s.StartTime } | Select-Object -First 1 }
  if ($s -and $f) {
    $ms = [int]((Get-Date) - $s.StartTime).TotalMilliseconds
    # Weisung EE-W27: "erstes fertiges Bild" in beiden Wegen gleich gemessen, von aussen und ohne Code im Programm: der Inhalt
    # des Fensters (PrintWindow, 32x18 Punkte) wird im 50-ms-Takt gelesen; fertig ist das Bild bei der letzten Aenderung, nach
    # der es 3 s gleich bleibt. Aendert es sich nach 20 s noch, heisst das "unruhig" (kein Wert).
    $bild = "BILD unruhig"
    try {
      $h = $f.MainWindowHandle; $r = New-Object Fensterbild+RECT
      $letzt = ""; $zuletzt = Get-Date; $wechsel = 0; $bende = (Get-Date).AddSeconds(20)
      while ((Get-Date) -lt $bende) {
        $jetzt = Get-Date
        [void][Fensterbild]::GetWindowRect($h, [ref]$r); $w = $r.R - $r.L; $hh = $r.U - $r.O
        if ($w -gt 0 -and $hh -gt 0) {
          $bmp = New-Object System.Drawing.Bitmap $w, $hh; $g = [System.Drawing.Graphics]::FromImage($bmp); $dc = $g.GetHdc()
          [void][Fensterbild]::PrintWindow($h, $dc, 2); $g.ReleaseHdc($dc); $g.Dispose()
          $sb = New-Object System.Text.StringBuilder
          for ($y = 0; $y -lt 18; $y++) { for ($x = 0; $x -lt 32; $x++) { [void]$sb.Append($bmp.GetPixel([int](($x + 0.5) * $w / 32), [int](($y + 0.5) * $hh / 18)).ToArgb()) } }
          $bmp.Dispose(); $neu = $sb.ToString()
          if ($neu -ne $letzt) { $letzt = $neu; $zuletzt = $jetzt; $wechsel++ }
          elseif (($jetzt - $zuletzt).TotalSeconds -ge 3) { $bild = "BILD bild_ms=$([int]($zuletzt - $s.StartTime).TotalMilliseconds) wechsel=$wechsel"; break }
        }
        Start-Sleep -Milliseconds 50
      }
    } catch { $bild = "BILD fehler=$($_.Exception.GetType().Name)" }
    "FENSTER ms=$ms pid=$($s.Id) start_epoch=$(([DateTimeOffset]$s.StartTime).ToUnixTimeMilliseconds()) $bild"
    exit 0
  }
  Start-Sleep -Milliseconds 50
}
"FENSTER fehlt"
PS
fenster_uhr() { powershell -NoProfile -ExecutionPolicy Bypass -File "$(cygpath -w "$ARB/fenster.ps1")" -Fenster "$1" -Sekunden 120 | tr -d '\r'; }
# EE-W27 (Plan EE-18 Abschnitt 2): Godot schreibt beim ersten fertigen Bild des Startbildschirms selbst eine Zeile
# (LERNPLATTFORM_BILD_PROBE, GodotLernen.BildProbe); hier die Zeit seit dem Start des Starters (start_epoch aus FENSTER)
godot_bild() {
  local datei="$1" zeile="$2" se ge
  se=$(echo "$zeile" | grep -oE "start_epoch=[0-9]+" | cut -d= -f2 || true)
  ge=$(grep -oE " epoch=[0-9]+" "$datei" 2>/dev/null | tail -n 1 | cut -d= -f2 || true)
  if [ -n "$se" ] && [ -n "$ge" ]; then echo "godot_bild_ms=$(( ge - se )) $(grep -oE "godot_ms=[0-9]+" "$datei" | tail -n 1)"; else echo "godot_bild fehlt"; fi
}
alles_beenden() { taskkill //IM Spiel.exe //F > /dev/null 2>&1 || true; taskkill //IM Lernplattform.exe //F > /dev/null 2>&1 || true; sleep 2; }

ROT=""
echo "VIRENSCHUTZ $(powershell -NoProfile -Command '(Get-MpComputerStatus).RealTimeProtectionEnabled' 2>/dev/null | tr -d '\r' || echo unbekannt) (Echtzeitschutz an?)"

# zwei Pakete je Weg (eigene Kennung, damit nichts vom anderen Weg liegen bleibt)
for weg in app neu; do
  pub="$ARB/pub_$weg"; rm -rf "$pub"; mkdir -p "$pub"
  if [ $weg = app ]; then cp -r "$APP"/. "$pub/"; else cp -r "$EXPORT"/. "$pub/"; cp -r "$STARTER"/. "$pub/"; fi
  vpk pack -u "Fachinformatiker-Lernplattform-U1Erst-$weg" -v 0.0.1 -p "$pub" -e Lernplattform.exe --packTitle "Lernplattform U1-Erststart" \
    -o "$ARB/feed_$weg" > "$ARB/pack_$weg.log" 2>&1 || { tail -n 30 "$ARB/pack_$weg.log"; fehler "vpk pack $weg"; }
done

for runde in 1 2 3 4 5 6; do
  if [ $((runde % 2)) -eq 1 ]; then wege="app neu"; else wege="neu app"; fi
  for weg in $wege; do
    id="Fachinformatiker-Lernplattform-U1Erst-$weg"; inst="$(cygpath -u "$LOCALAPPDATA")/$id"
    [ $weg = app ] && fenster=Lernplattform || fenster=Spiel
    [ ! -e "$inst" ] || fehler "$inst gibt es schon (keine frische Installation)"
    bprobe="$ARB/bild_${weg}_${runde}_erst.txt"; rm -f "$bprobe"
    if [ $weg = neu ]; then export LERNPLATTFORM_BILD_PROBE="$(cygpath -w "$bprobe")"; else unset LERNPLATTFORM_BILD_PROBE; fi
    fenster_uhr $fenster > "$ARB/uhr.txt" & uhr=$!
    # Ohne --silent wie beim Benutzer: Velopack 1.2.161 startet das Programm nach der Installation nur ohne --silent
    # (src/bins/src/commands/install.rs Zeile 252 "if !dialogs::get_silent() { Starting app... }"; Laeufe 51917433712 und
    # 51921331448: mit --silent startete nichts, darum "kein Fenster"). timeout, falls ein Velopack-Dialog stehen bliebe.
    vlog="$(cygpath -u "$LOCALAPPDATA")/velopack/velopack.log"; vzeilen=0; [ ! -f "$vlog" ] || vzeilen=$(wc -l < "$vlog")
    s=$(jetzt); timeout 180 "$ARB/feed_$weg/$id-win-Setup.exe" || fehler "Setup $weg Rueckgabe $?"; setup_ms=$(( $(jetzt) - s ))
    { tail -n +$((vzeilen + 1)) "$vlog" 2>/dev/null || true; } | grep -q "Starting app" \
      && echo "SETUP $weg runde=$runde startet das Programm (velopack.log: Starting app)" \
      || echo "FEHLER: SETUP $weg runde=$runde: velopack.log nennt kein Starting app"
    wait $uhr || true; erst=$(cat "$ARB/uhr.txt")
    gb=""; [ $weg = app ] || gb=" $(godot_bild "$bprobe" "$erst")"
    echo "ERSTSTART $weg runde=$runde $erst setup_ms=$setup_ms$gb"
    echo "$gb" | grep -oE "godot_bild_ms=-?[0-9]+" | cut -d= -f2 >> "$ARB/erstgodot_$weg.txt" || true
    if ! echo "$erst" | grep -q "ms="; then
      # Lauf 51917433712: heutige App ohne Fenster in 120 s; zeigen, was laeuft und was fehler.log sagt, dann weiter (rot am Ende)
      ROT="${ROT:-}Erster Start $weg runde $runde: kein Fenster in 120 s; "
      echo "FEHLER: Erster Start $weg runde $runde: kein Fenster in 120 s"
      powershell -NoProfile -Command 'Get-Process -Name Lernplattform,Spiel -ErrorAction SilentlyContinue | ForEach-Object { "PROZESS " + $_.ProcessName + " pid=" + $_.Id + " fenster=" + $_.MainWindowHandle + " titel=" + $_.MainWindowTitle }' | tr -d '\r' || true
      tail -n 20 "$(cygpath -u "$APPDATA")/Fachinformatiker-Lernplattform/fehler.log" 2>/dev/null | tr -d '\r' | sed 's/^/FEHLERLOG /' || echo "FEHLERLOG (keine Datei)"
    fi
    echo "$erst" | grep -oE " ms=[0-9]+" | cut -d= -f2 >> "$ARB/erst_$weg.txt" || true
    echo "$erst" | grep -oE "bild_ms=[0-9]+" | cut -d= -f2 >> "$ARB/erstbild_$weg.txt" || true
    sleep 3; alles_beenden
    bprobe="$ARB/bild_${weg}_${runde}_warm.txt"; rm -f "$bprobe"
    if [ $weg = neu ]; then export LERNPLATTFORM_BILD_PROBE="$(cygpath -w "$bprobe")"; else unset LERNPLATTFORM_BILD_PROBE; fi
    fenster_uhr $fenster > "$ARB/uhr.txt" & uhr=$!
    # die Uhr laedt Add-Type (C#-Uebersetzung, ~1-2 s): erst danach starten, sonst misst sie zu spaet
    sleep 4; "$inst/current/Lernplattform.exe" > /dev/null 2>&1 &
    wait $uhr || true; warm=$(cat "$ARB/uhr.txt")
    gb=""; [ $weg = app ] || gb=" $(godot_bild "$bprobe" "$warm")"
    echo "WARMSTART $weg runde=$runde $warm$gb"
    echo "$gb" | grep -oE "godot_bild_ms=-?[0-9]+" | cut -d= -f2 >> "$ARB/warmgodot_$weg.txt" || true
    echo "$warm" | grep -oE " ms=[0-9]+" | cut -d= -f2 >> "$ARB/warm_$weg.txt" || true
    echo "$warm" | grep -oE "bild_ms=[0-9]+" | cut -d= -f2 >> "$ARB/warmbild_$weg.txt" || true
    sleep 3; alles_beenden
    "$inst/Update.exe" --silent uninstall > /dev/null 2>&1 || echo "Update.exe uninstall $weg Rueckgabe $?"
    for _ in $(seq 1 30); do [ -e "$inst/current/Lernplattform.exe" ] || break; sleep 2; done
    [ ! -e "$inst/current/Lernplattform.exe" ] || fehler "Deinstallation $weg runde $runde hat current nicht entfernt"
    # Lauf 51926300230: nach der Deinstallation blieb der Ordner stehen; zeigen, was bleibt, dann wegraeumen (frische Runde)
    for _ in $(seq 1 15); do [ -e "$inst" ] || break; sleep 2; done
    if [ -e "$inst" ]; then
      echo "REST $weg runde=$runde nach Deinstallation: $( (cd "$inst" && find . -maxdepth 2 | head -n 20 | tr '\n' ' ') || true)"
      rm -rf "$inst" || fehler "Rest $inst laesst sich nicht entfernen"
    fi
  done
  # Gegenprobe Virenschutz: neue, unbekannte Programmdatei zweimal starten
  neu="$ARB/neu_$runde.exe"; cp /c/Windows/System32/whoami.exe "$neu"; head -c 4096 /dev/urandom >> "$neu"
  s=$(jetzt); "$neu" > /dev/null; a=$(( $(jetzt) - s )); s=$(jetzt); "$neu" > /dev/null; b=$(( $(jetzt) - s ))
  echo "NEUE-DATEI runde=$runde erster_ms=$a zweiter_ms=$b"
done

unset LERNPLATTFORM_BILD_PROBE
for art in erst warm erstbild warmbild erstgodot warmgodot; do
  for weg in app neu; do
    [ -s "$ARB/${art}_$weg.txt" ] || continue
    sort -n "$ARB/${art}_$weg.txt" | awk -v a="$art" -v w="$weg" '{v[NR]=$1; l=l" "$1} END {printf "REIHE %s %s n=%d min=%d median=%d max=%d alle:%s\n", a, w, NR, v[1], v[int((NR+1)/2)], v[NR], l}'
  done
done
[ -z "${ROT:-}" ] || fehler "$ROT"
echo "Erststart-Probe: fertig (Werte ohne Grenze, Vergleich in der Meldung)"
