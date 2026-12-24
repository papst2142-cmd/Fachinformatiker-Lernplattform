@echo off
cd /d "%~dp0"
start "" ArkadeWirt.exe -- --kennung arkade_laternenwacht --paket "%~dp0paket" --kleidung peasant --grafik niedrig %*
