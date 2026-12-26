@echo off
rem Dasselbe Spiel ueber einen anderen Weg der Grafikkarte, mit demselben Protokoll
set GODOT_ANGABEN=--rendering-method gl_compatibility --rendering-driver opengl3
call "%~dp0Spiel starten.bat" %*
