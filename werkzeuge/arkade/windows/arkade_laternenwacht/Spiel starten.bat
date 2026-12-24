@echo off
rem Startet das Spiel und haelt fest, wie es zu Ende ging (Ordner protokoll). Aendert nichts an Windows.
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
echo Das Spiel laeuft. Dieses Fenster bitte offen lassen, es schliesst sich von selbst.
echo.>> protokoll\ende.txt
>> protokoll\ende.txt echo %date% %time% Start %*
start "" /wait /b ArkadeWirt.exe %GODOT_ANGABEN% --log-file "%~dp0protokoll\spiel_%random%%random%.log" -- --paket "%~dp0paket" %* --kleidung peasant --grafik hoch 2>> protokoll\fehler.txt
set ENDE=%errorlevel%
>> protokoll\ende.txt echo %date% %time% Ende mit Zahl %ENDE%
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
