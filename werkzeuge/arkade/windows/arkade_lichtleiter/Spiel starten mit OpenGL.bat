@echo off
cd /d "%~dp0"
start "" ArkadeWirt.exe --rendering-method gl_compatibility --rendering-driver opengl3 -- --kennung arkade_lichtleiter --paket "%~dp0paket" %*
