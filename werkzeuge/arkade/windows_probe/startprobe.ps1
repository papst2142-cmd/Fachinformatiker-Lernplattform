# Weisung ARK-106: prueft die gemeinsame Startdatei "Spiel starten.bat" auf einem echten Windows, mit einem Platzhalter statt des Spiels.
# Aufruf (Windows PowerShell): startprobe.ps1 -Neu "<Spiel starten.bat>" -Alt "<fruehere Fassung>" [-Laeufe 20] [-Geraet] [-Messung]
# -Messung: Laternenwacht-Fassung mit Ton-Messgeraet (ton_messung.ps1 liegt neben -Neu und wird mitkopiert): Godot bekommt --verbose,
# nach einem Tonausfall stehen Geraete, Format und Perioden (nur lesend, kein Tonstrom) im Protokoll, bei gutem Ton misst nichts.
# Prueft: Ablauf bei gutem Ton, bei Tonausfall und mit einem alten ArkadeWirt; dass nichts beendet wird; und wie viel spaeter das Spiel startet.
param([string]$Neu, [string]$Alt, [int]$Laeufe = 20, [switch]$Geraet, [switch]$Messung)
$ErrorActionPreference = 'Stop'
$fehler = 0
function Soll($gut, $was) { if ($gut) { "  gut: $was" } else { "FEHLER: $was"; $script:fehler++ } }

$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$ort = Join-Path $env:TEMP "Start probe (1)"          # Leerzeichen und Klammern wie nach "Alle extrahieren"
Remove-Item $ort -Recurse -Force -ErrorAction SilentlyContinue
foreach ($f in 'neu', 'alt', 'fremd') { New-Item -ItemType Directory "$ort\$f" | Out-Null }
& $csc /nologo "/out:$ort\fremd\ArkadeWirt.exe" "$PSScriptRoot\ArkadeWirt.cs"
if ($LASTEXITCODE) { throw 'csc' }
foreach ($f in 'neu', 'alt') { Copy-Item "$ort\fremd\ArkadeWirt.exe" "$ort\$f" }
Copy-Item -LiteralPath $Neu "$ort\neu\Spiel starten.bat"
Copy-Item -LiteralPath $Alt "$ort\alt\Spiel starten.bat"
if ($Messung) { Copy-Item -LiteralPath (Join-Path (Split-Path $Neu) 'ton_messung.ps1') "$ort\neu" }

function Starten($fassung, $warten = 0, $ausfall = 'nein', $ende = 0) {
    $env:PROBE_ZEITEN = "$ort\zeiten.txt"; $env:PROBE_WARTEN = $warten; $env:PROBE_TONAUSFALL = $ausfall; $env:PROBE_ENDE = $ende
    Remove-Item $env:PROBE_ZEITEN -ErrorAction SilentlyContinue
    $los = [DateTime]::UtcNow.Ticks
    $p = Start-Process -FilePath "$ort\$fassung\Spiel starten.bat" -ArgumentList '--probe "a b"' -PassThru -WindowStyle Minimized
    if (-not $p.WaitForExit(120000)) { Stop-Process -Id $p.Id; throw "Startdatei ($fassung) endet nicht" }
    $zu = [DateTime]::UtcNow.Ticks
    [pscustomobject]@{ Start = ([long](Get-Content $env:PROBE_ZEITEN | Select-Object -Last 1) - $los) / 1e4; Ganz = ($zu - $los) / 1e4 }
}
function TonFertig { while (Get-CimInstance Win32_Process -Filter "Name='powershell.exe'" | Where-Object { $_.CommandLine -like '*_ton.txt*' }) { Start-Sleep -Milliseconds 200 } }
function Ton { TonFertig; (Get-ChildItem "$ort\neu\protokoll\spiel_*_ton.txt" | Get-Content -Encoding UTF8) -join "`n" }
function TonLeeren { TonFertig; Remove-Item "$ort\neu\protokoll\spiel_*", "$ort\neu\protokoll\ton_fehler.txt" -ErrorAction SilentlyContinue }

'=== 1. guter Ton, kein altes Programm'
$null = Starten 'alt'; $null = Starten 'neu'; TonLeeren      # der jeweils erste Start liest noch die Windows-Eintraege zu Abstuerzen
$null = Starten 'neu' 6000
$t = Ton; $t
Soll ($t -match 'ArkadeWirt: keines laeuft' -or $t -match 'dieser Start') 'Programmliste geschrieben'
Soll ($t -match 'Spiel laeuft:\n  ArkadeWirt: PID \d+.*dieser Start') 'eigenes Spiel erkannt'
Soll ($t -notmatch 'ANDERES') 'kein fremdes Programm gemeldet'
Soll ($t -match 'Dienst Audiosrv: \w+' -and $t -match 'Dienst AudioEndpointBuilder: \w+') 'beide Audiodienste gelesen'
Soll ($t -match 'Standardgeraet: \S') 'Standardgeraet gelesen'
if ($Geraet) { Soll ($t -match 'Standardgeraet: (?!keines)\S.* \(\S.*\), Anschluss \S') 'Name und Anschluss des Geraets gelesen' }
Soll ($t -match 'letzten 15 Minuten: \d+') 'Windows-Eintraege gelesen'
Soll (([regex]::Matches($t, '=== ')).Count -eq 1) 'nur ein Eintrag'
$log = Get-ChildItem "$ort\neu\protokoll\spiel_*.log" | Sort-Object LastWriteTime | Select-Object -Last 1 | Get-Content
Soll (($log -join ' ') -like '*--paket|*paket|--probe|a b*') 'Angaben kommen unveraendert beim Spiel an'
if ($Messung) {
    Soll (($log -join ' ') -like '*--verbose|--log-file|*') 'Godot bekommt --verbose'
    Soll ($t -notmatch 'Ton-Messung') 'bei gutem Ton misst nichts'
}

'=== 2. Tonausfall und ein altes ArkadeWirt laeuft noch'
TonLeeren
$fremd = Start-Process "$ort\fremd\ArkadeWirt.exe" -PassThru -WindowStyle Minimized
Restart-Service Audiosrv -Force -ErrorAction SilentlyContinue
$null = Starten 'neu' 6000 'ja'
$t = Ton; $t
Soll ($t -match "PID $($fremd.Id),.*ANDERES") 'altes Programm erkannt'
Soll ($t -match '=== .* Tonausfall') 'zweiter Eintrag nach dem Tonausfall'
Soll (-not $fremd.HasExited) 'altes Programm laeuft weiter, nichts beendet'
if ($Messung) {
    Soll ($t -match 'Ton-Messung nach Tonausfall') 'Ton-Messung nach dem Tonausfall'
    Soll ($t -match 'Wiedergabegeraete \(alle Zustaende\): 0x\w{8}, Anzahl \d+') 'Geraeteliste mit Zahl'
    Soll ($t -match 'Abfrage \(IAudioClient3, nur lesend') 'Abfrage gemacht'
    $eigen = (($t -split 'Ton-Messung nach Tonausfall')[1] -split 'Godot dazu \(')[0]   # nur der Teil des Messgeraets, nicht Windows-Eintraege
    Soll ($eigen -notmatch 'Initialize|SetClientProperties|Start\(') 'ARK-124: Messgeraet oeffnet keinen Tonstrom (nur lesend)'
    if ($Geraet) {
        Soll ($t -match 'GetMixFormat 0x00000000: Art \w{4}, Kanaele \d+, Rate \d+') 'Format des Geraets mit Zahlen'
        Soll ($t -match 'GetSharedModeEnginePeriod 0x\w{8}: Vorgabe \d+') 'Perioden mit Zahlen'
        Soll ($t -match 'Activate 0x00000000') 'Abfrage erreicht das Geraet'
        Soll ($t -match 'GetDevicePeriod 0x00000000: Vorgabe \d+, kleinste \d+') 'Geraeteperiode mit Zahlen'
    }
    Soll ($t -match 'Godot dazu \(\d+ Zeilen\)') 'Godots Zeilen zum Ton beigelegt'
    Soll ($t -notmatch 'gescheitert|Exception') 'Messung ohne eigenen Fehler'
    Soll ((Get-Item "$ort\neu\protokoll\ton_fehler.txt" -ErrorAction SilentlyContinue).Length -in 0, $null) 'keine Fehlermeldung der Messung'
}
Stop-Process -Id $fremd.Id

'=== 3. Spiel endet sofort: die Startdatei haengt nicht'
TonLeeren
$z = Starten 'neu'
$uhr = [Diagnostics.Stopwatch]::StartNew(); TonFertig
'  Startdatei nach {0:0} ms zu Ende, Diagnose {1:0} ms danach' -f $z.Ganz, $uhr.ElapsedMilliseconds
Soll ($z.Ganz -lt 15000) 'Startdatei endet'
Soll (-not (Test-Path "$ort\neu\protokoll\ton_fehler.txt") -or (Get-Item "$ort\neu\protokoll\ton_fehler.txt").Length -eq 0) 'keine Fehlermeldung der Diagnose'
Get-Content "$ort\neu\protokoll\ton_fehler.txt" -ErrorAction SilentlyContinue

'=== 4. Zeit vom Doppelklick bis zum Spiel (abwechselnd alt und neu)'
$m = @{ alt = @(); neu = @() }
for ($i = 0; $i -lt $Laeufe; $i++) {
    $folge = if ($i % 2) { 'neu', 'alt' } else { 'alt', 'neu' }
    foreach ($g in $folge) { $m[$g] += (Starten $g 1500).Start; Start-Sleep -Milliseconds 1500 }
}
foreach ($f in 'alt', 'neu') { $s = $m[$f] | Sort-Object; '  {0}: Mitte {1:0} ms, von {2:0} bis {3:0} ms; alle: {4}' -f $f, $s[[int]($s.Count / 2)], $s[0], $s[-1], (($m[$f] | ForEach-Object { '{0:0}' -f $_ }) -join ' ') }
"Fehler: $fehler"
exit $fehler
