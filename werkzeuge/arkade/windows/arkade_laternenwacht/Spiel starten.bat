@echo off
rem Startet das Spiel und haelt fest, wie es zu Ende ging (Ordner protokoll). Aendert nichts an Windows.
rem Laternenwacht-Fassung der gemeinsamen Startdatei (alle/Spiel starten.bat) mit Ton-Messgeraet: Godot mit --verbose, nach Tonausfall ton_messung.ps1.
cd /d "%~dp0"
title Spiel laeuft - dieses Fenster schliesst sich von selbst
if not exist protokoll mkdir protokoll
rem Bei einem Fehler in .NET legt das Programm ein kleines Speicherabbild ab
set DOTNET_DbgEnableMiniDump=1
set DOTNET_DbgMiniDumpType=1
set DOTNET_DbgMiniDumpName=%~dp0protokoll\abbild_%%p.dmp
set DOTNET_CreateDumpDiagnostics=1
rem beim ersten Mal auch fruehere Abstuerze festhalten
if not exist protokoll\windows.txt call :windows
rem ARK-124 (nur Laternenwacht): zusaetzlich Geraete-Ereignisse (USB-Ton Logitech VID_046D, Realtek VID_0BDA) und Treiberabstuerze aus dem Systemprotokoll, damit nach einem Ausfall sichtbar ist, ob Dienst, Geraet oder Treiber weg war.
rem Ton-Diagnose (Weisung ARK-106), liest nur: laeuft noch ein altes ArkadeWirt, Audiodienst, Standardgeraet. Schreibt protokoll\spiel_<Zahl>_ton.txt neben das Protokoll desselben Laufs.
rem Laeuft neben dem Start her, damit das Spiel nicht wartet. Ohne doppelte Anfuehrungszeichen und Prozentzeichen schreiben.
set "TON=function Z($t) { Add-Content -Encoding UTF8 -LiteralPath ($env:SPIELLOG -replace '\.log$', '_ton.txt') -Value $t };"
set "TON=%TON% function W { Get-Date -Format 'dd.MM.yyyy HH:mm:ss.fff' };"
set "TON=%TON% $start = (Get-CimInstance Win32_Process -Filter ('ProcessId=' + $PID)).ParentProcessId;"
set "TON=%TON% function Wirte { Get-CimInstance Win32_Process -Filter 'Name=''ArkadeWirt.exe''' };"
set "TON=%TON% function Liste($alle) { if (-not $alle) { Z '  ArkadeWirt: keines laeuft' }; foreach ($p in $alle) { $wer = if ($p.ParentProcessId -eq $start) { 'dieser Start' } else { 'ANDERES, nicht von diesem Start' }; Z ('  ArkadeWirt: PID ' + $p.ProcessId + ', gestartet ' + $p.CreationDate.ToString('dd.MM.yyyy HH:mm:ss.fff') + ', Faeden ' + $p.ThreadCount + ', ' + $wer + ', ' + $p.ExecutablePath) } };"
set "TON=%TON% function Dienst { foreach ($d in Get-CimInstance Win32_Service -Filter 'Name=''Audiosrv'' OR Name=''AudioEndpointBuilder''') { $seit = if ($d.ProcessId) { (Get-CimInstance Win32_Process -Filter ('ProcessId=' + $d.ProcessId)).CreationDate }; Z ('  Dienst ' + $d.Name + ': ' + $d.State + ', PID ' + $d.ProcessId + ', seit ' + $seit) }; foreach ($p in Get-CimInstance Win32_Process -Filter 'Name=''audiodg.exe''') { Z ('  audiodg: PID ' + $p.ProcessId + ', seit ' + $p.CreationDate) } };"
set "TON=%TON% function Geraet { try { $id = [Windows.Media.Devices.MediaDevice, Windows.Media.Devices, ContentType = WindowsRuntime]::GetDefaultAudioRenderId('Default') } catch { Z ('  Standardgeraet nicht lesbar: ' + $_.Exception.Message); return }; if ($id -notmatch '\}\.(\{[0-9a-fA-F-]+\})') { Z '  Standardgeraet: keines'; return }; $e = Get-ItemProperty -LiteralPath ('HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\MMDevices\Audio\Render\' + $Matches[1] + '\Properties'); Z ('  Standardgeraet: ' + $e.'{a45c254e-df1c-4efd-8020-67d146a850e0},2' + ' (' + $e.'{b3f8fa53-0004-438e-9003-51a46e139bfc},6' + '), Anschluss ' + $e.'{a45c254e-df1c-4efd-8020-67d146a850e0},24') };"
set "TON=%TON% function Eintraege { $ab = (Get-Date).AddMinutes(-15); $n = 0;"
set "TON=%TON% foreach ($f in @{LogName='System';ProviderName='Service Control Manager';StartTime=$ab}, @{LogName='Application';Id=1000,1001,1002;StartTime=$ab}, @{LogName='Microsoft-Windows-Audio/Operational';StartTime=$ab}, @{LogName='System';ProviderName='Microsoft-Windows-Kernel-PnP','Microsoft-Windows-UserPnp','Microsoft-Windows-WER-SystemErrorReporting';StartTime=$ab}) { foreach ($m in Get-WinEvent -FilterHashtable $f -MaxEvents 200 -ErrorAction SilentlyContinue) { if ($f.LogName -like '*Audio*' -or $m.Message -match 'audio|ArkadeWirt|VID_046D|VID_0BDA|LiveKernel|BugCheck') { $n++; if ($n -le 40) { Z ('  ' + $m.TimeCreated.ToString('HH:mm:ss.fff') + ' ' + $m.ProviderName + ' ' + $m.Id + ': ' + ($m.Message -replace '\s+', ' ')) } } } }; Z ('  Windows-Eintraege zum Ton in den letzten 15 Minuten: ' + $n) };"
rem Beim Start zweimal nachsehen: sofort und sobald das Spiel wirklich laeuft (Windows kann vorher noch nachfragen)
set "TON=%TON% Z ''; Z ('=== ' + (W) + ' ' + $env:TONWANN + ', Startdatei PID ' + $start); $jetzt = @(Wirte); Liste $jetzt; Dienst; Geraet;"
set "TON=%TON% if ($env:TONWANN -eq 'Start') { while (-not ($jetzt | Where-Object { $_.ParentProcessId -eq $start }) -and (Get-Process -Id $start -ErrorAction SilentlyContinue)) { Start-Sleep -Milliseconds 500; $jetzt = @(Wirte) }; Z (' ' + (W) + ' Spiel laeuft:'); Liste $jetzt };"
set "TON=%TON% Eintraege"
echo Das Spiel laeuft. Dieses Fenster bitte offen lassen, es schliesst sich von selbst.
echo.>> protokoll\ende.txt
>> protokoll\ende.txt echo %date% %time% Start %*
set "SPIELLOG=%~dp0protokoll\spiel_%random%%random%.log"
set TONWANN=Start
start "" /b /low powershell -NoProfile -NonInteractive -Command "%TON%" < nul 2>> protokoll\ton_fehler.txt
start "" /wait /b ArkadeWirt.exe %GODOT_ANGABEN% --verbose --log-file "%SPIELLOG%" -- --paket "%~dp0paket" %* 2>> protokoll\fehler.txt
set ENDE=%errorlevel%
>> protokoll\ende.txt echo %date% %time% Ende mit Zahl %ENDE%
rem Ton ausgefallen (Godot nahm den Dummy-Treiber): noch einmal nachsehen, was Windows dazu sagt
set TONWANN=Tonausfall
findstr /c:"falling back to the dummy driver" "%SPIELLOG%" > nul 2>&1 && powershell -NoProfile -NonInteractive -Command "%TON%" < nul 2>> protokoll\ton_fehler.txt
rem Laternenwacht-Messgeraet (Auftrag zu AR-29): beide Tonwege von Godot nur lesend nachfahren, jede Zahl in dieselbe _ton.txt
findstr /c:"falling back to the dummy driver" "%SPIELLOG%" > nul 2>&1 && powershell -NoProfile -NonInteractive -ExecutionPolicy Bypass -File "%~dp0ton_messung.ps1" -Log "%SPIELLOG%" < nul 2>> protokoll\ton_fehler.txt
if "%ENDE%"=="0" exit /b
rem Absturz: was Windows selbst dazu notiert hat
ping -n 4 127.0.0.1 > nul
call :windows
echo.
echo Das Spiel ist abgestuerzt (Zahl %ENDE%). Der Grund steht jetzt im Ordner "protokoll".
pause
exit /b

:windows
rem nur lesen: Eintraege zu diesem Programm und Neustarts des Grafiktreibers
powershell -NoProfile -Command "Get-WinEvent -FilterHashtable @{LogName='Application';Id=1000,1001,1026} -MaxEvents 500 -ErrorAction SilentlyContinue | Where-Object { $_.Message -like '*ArkadeWirt*' } | Select-Object -First 30 | ForEach-Object { '=== ' + $_.TimeCreated + ' ' + $_.ProviderName + ' ' + $_.Id; $_.Message }; Get-WinEvent -FilterHashtable @{LogName='System';Id=4101,153,13,14} -MaxEvents 200 -ErrorAction SilentlyContinue | Where-Object { $_.ProviderName -in 'Display','nvlddmkm','amdkmdag','igfx' } | Select-Object -First 20 | ForEach-Object { '=== ' + $_.TimeCreated + ' ' + $_.ProviderName + ' ' + $_.Id; $_.Message }" > protokoll\windows.txt 2>&1
exit /b
