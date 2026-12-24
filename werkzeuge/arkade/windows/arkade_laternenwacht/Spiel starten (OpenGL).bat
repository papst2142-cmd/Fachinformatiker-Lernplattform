@echo off
cd /d "%~dp0"
start "" ArkadeWirt.exe --rendering-method gl_compatibility --rendering-driver opengl3 -- --kennung arkade_laternenwacht --paket "%~dp0paket" --kleidung peasant --grafik hoch %*
