# Wechselprobe Windows (Weisung GP-03): steht fuer das Menue der Lernplattform und startet das Spiel als eigenes
# Programm im selben Paket (Process.Start), wartet auf sein Ende und misst die Zeiten. Uebergabe/Rueckgabe ueber
# Dateien im Austauschordner (ein Schreiber je Datei). Aufruf: pc_menue.ps1 <GodotProbe.exe> <ausgabe> [runden] [zusatz]
param([string]$Exe, [string]$Aus, [int]$Runden = 3, [string]$Zusatz = "")
$ErrorActionPreference = "Stop"
New-Item -ItemType Directory -Force -Path $Aus | Out-Null
$austausch = Join-Path $Aus "austausch"
New-Item -ItemType Directory -Force -Path $austausch | Out-Null
# volle Pfade: das Spiel laeuft mit eigenem Arbeitsordner (Lauf 5: relativer Pfad nicht gefunden)
$austausch = (Resolve-Path $austausch).Path
$Aus = (Resolve-Path $Aus).Path
$gut = 0
for ($r = 1; $r -le $Runden; $r++) {
  Remove-Item -ErrorAction SilentlyContinue (Join-Path $austausch "rueckgabe.json"), (Join-Path $austausch "ende.txt")
  Set-Content -Encoding utf8NoBOM -Path (Join-Path $austausch "uebergabe.json") -Value ("{""lernstand"":{""punkte"":" + (1200 + $r) + ",""runde"":$r},""menue_pid"":$PID}")
  $klick = [DateTimeOffset]::UtcNow.ToUnixTimeMilliseconds()
  $argumente = @()
  if ($Zusatz) { $argumente += $Zusatz.Split(" ") }
  $argumente += @("--", "--wechselprobe", "--austausch", $austausch)
  $p = Start-Process -FilePath $Exe -ArgumentList $argumente -PassThru -RedirectStandardOutput (Join-Path $Aus "spiel_$r.out.txt") -RedirectStandardError (Join-Path $Aus "spiel_$r.err.txt")
  if (-not $p.WaitForExit(90000)) { $p.Kill(); Write-Host "Runde $r : Zeitueberschreitung (90 s), Spiel beendet"; Get-Content -Tail 30 (Join-Path $Aus "spiel_$r.out.txt"), (Join-Path $Aus "spiel_$r.err.txt"); break }
  $zurueck = [DateTimeOffset]::UtcNow.ToUnixTimeMilliseconds()
  $rf = Join-Path $austausch "rueckgabe.json"
  if (-not (Test-Path $rf)) { Write-Host "Runde $r : keine Rueckgabe, Exit $($p.ExitCode)"; Get-Content -Tail 30 (Join-Path $Aus "spiel_$r.out.txt"), (Join-Path $Aus "spiel_$r.err.txt"); break }
  $rk = Get-Content -Raw $rf | ConvertFrom-Json
  $ende = [long](Get-Content -Raw (Join-Path $austausch "ende.txt"))
  $zeile = "Runde $r : Menue-pid $PID, Spiel-pid $($rk.pid) ($($rk.prozess)), Renderer $($rk.renderer): Klick->Prozess $($rk.start_ms - $klick) ms, Klick->erstes Stadtbild $($rk.erstes_bild_ms - $klick) ms, Spielende->Menue $($zurueck - $ende) ms, Uebergabe gelesen $($rk.uebergabe_gelesen | ConvertTo-Json -Compress)"
  Write-Host $zeile
  Add-Content -Path (Join-Path $Aus "auswertung.txt") -Value $zeile
  $gut++
}
Add-Content -Path (Join-Path $Aus "auswertung.txt") -Value "Runden mit Rueckgabe: $gut von $Runden"
if ($gut -lt $Runden) { exit 1 }
exit 0
