@echo off
rem Hohe Grafikstufe fuer staerkere PCs: Forward+ mit echtem Volumennebel
set GODOT_ANGABEN=--rendering-method forward_plus
"%~dp0Spiel starten.bat" --grafik hoch %*
