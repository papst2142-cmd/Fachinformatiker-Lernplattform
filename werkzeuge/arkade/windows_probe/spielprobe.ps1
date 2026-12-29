# Das fertige Testprogramm auf einem echten Windows: mehrmals starten, Fenster nach wenigen Sekunden schliessen, endet es von selbst und hatte es Ton?
# Aufruf (Windows PowerShell): spielprobe.ps1 -Ordner "<entpackter Ordner mit ArkadeWirt.exe>" [-Laeufe 10] [-Sekunden 3] [-Angaben "--rendering-driver d3d12"]
# Mit --verbose in -Angaben (wie die Laternenwacht-Startdatei) schreibt Godot seine WASAPI-Zeilen immer: dann gilt der Ton nur, wenn Godot die
# Kanalzahl nennt und keine WASAPI-Zeile von Fehler oder Ersatz spricht (strenger als ohne: Beleg statt nur fehlender Fehlermeldung).
# Der Rechner von GitHub hat keine Grafikkarte: Godot nimmt dann den Rechenweg von Windows (WARP), das Bild ist langsam, Start, Ton und Ende sind echt.
param([string]$Ordner, [int]$Laeufe = 10, [int]$Sekunden = 3, [string]$Angaben = '')
# "Fenster vorn" taugt hier nicht als Zeichen: Windows meldet das nur bei einem Wechsel. Das erste Bilder/s heisst, dass das Spiel zeichnet.
$ErrorActionPreference = 'Stop'
$fehler = 0
$exe = (Resolve-Path -LiteralPath "$Ordner\ArkadeWirt.exe").Path
$paket = Join-Path (Split-Path $exe) 'paket'
function Zeilen($log) { try { $f = [IO.File]::Open($log, 'Open', 'Read', 'ReadWrite'); $r = New-Object IO.StreamReader $f; $t = $r.ReadToEnd(); $r.Close(); $t } catch { '' } }
foreach ($i in 1..$Laeufe) {
    $log = Join-Path (Split-Path $exe) "spielprobe_$i.log"
    $p = Start-Process -FilePath $exe -ArgumentList "$Angaben --resolution 640x360 --log-file `"$log`" -- --paket `"$paket`"" -PassThru
    $null = $p.Handle      # sonst gibt es nach dem Ende keine Rueckgabezahl
    $uhr = [Diagnostics.Stopwatch]::StartNew()
    while ($uhr.Elapsed.TotalSeconds -lt 90 -and -not $p.HasExited -and (Zeilen $log) -notmatch 'Bilder/s') { Start-Sleep -Milliseconds 200 }
    $da = (Zeilen $log) -match 'WIRT Paket Bereit: geprueft' -and (Zeilen $log) -match 'Bilder/s'
    Start-Sleep $Sekunden
    $p.Refresh(); $gesendet = -not $p.HasExited -and $p.CloseMainWindow()
    $uhr.Restart(); $weg = $p.WaitForExit(20000); $ms = $uhr.ElapsedMilliseconds
    if (-not $weg) { Stop-Process -Id $p.Id -Force }
    $t = Zeilen $log
    $gehoert = $t -match 'Fenster wird geschlossen'
    $ton = if ($Angaben -match '--verbose') { $t -match 'WASAPI: nChannels = [0-9]+' -and $t -notmatch 'WASAPI:.*(fail|error|falling back)|dummy driver' } else { $t -notmatch 'WASAPI:|dummy driver' }
    $meldungen = @($t -split "`n" | Where-Object { $_ -match '^(SCRIPT )?ERROR|^FEHLER|Exception' })
    $gut = $da -and $gesendet -and $gehoert -and $weg -and $p.ExitCode -eq 0 -and $ton -and -not $meldungen
    if (-not $gut) { $fehler++ }
    "$(if ($gut) { 'gut' } else { 'FEHLER' }) ${i}: Spiel laeuft $da, gesendet $gesendet, gehoert $gehoert, beendet $weg nach $ms ms, Zahl $($p.ExitCode), Ton $ton; $([regex]::Match($t, 'Ton [A-Za-z]+ [0-9]+').Value)"
    if ($i -eq 1 -or -not $gut) { ($t -split "`n" | Select-Object -First 40) + ($t -split "`n" | Select-Object -Last 12) }
}
"fertig: $fehler Fehler in $Laeufe Starts"
exit [int]($fehler -gt 0)
