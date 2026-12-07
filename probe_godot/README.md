# Godot-Probe Stufe 0 (Weisungen GP-01 bis GP-03)

Nur Probe fuer Tor 1 (Plan `Fi-Austausch/anlagen/Plan_Engine_Wechsel_2026-12-07.pdf`). Liegt nur auf dem GP-Zweig, kein PR nach
`main`. Aendert keine Datei der Lernplattform, keine CI-Datei ausser dem eigenen Lauf `.github/workflows/godot_probe.yml`.

| Ordner | Inhalt |
|---|---|
| `ausleser/` | .NET 10, verweist auf `Lernplattform.Core`/`Engine` (und `App` nur fuer die Shader-Quelle). Baut Stadt 1 (geltende Fassung) wie das Spiel (`StadtSzene.Bauen` Winter + `Vorbereiten`) und schreibt `spiel/daten/stadt1.gpn` (alle fertigen Netze mit SHA-256 je Netz, Instancing, Laternen, Lichtkarte, Laufraster mit Bodenhoehe, Tageslicht-Tabelle), die Texturen als Bildgitter fuer Godots Texture2DArray und den Shader des Spiels als Godot-Shader (`GodotShader.cs`, fast woertlich). |
| `spiel/` | Godot 4.6.3 (.NET, C#). Liest `daten/stadt1.gpn`, rechnet die Pruefsummen nach (Anzeige "bytegleich 18/18"), Figur geht frei auf dem Laufraster, Kamera wie im Spiel (Abstand 8, Neigung 52 Grad, Sichtfeld 40 Grad), Tag/Nacht, Stufe niedrig/mittel/hoch, Renderer wechseln (Mobile = Vulkan, Compatibility = OpenGL ES 3, ueber `user://renderer.cfg`), Messlauf (4 Blickwinkel x Tag/Nacht), "Bericht senden" nach `fi-fehlerberichte` (Dateiname mit `GodotProbe`). |

Lokal (Container): `dotnet run --project probe_godot/ausleser -c Release -- . probe_godot/spiel/daten`, dann im Ordner `spiel/`
`godot --headless --import` und `godot --headless --export-release "Windows" ../ausgabe/windows/GodotProbe.exe`.
Aufrufe der Probe: `-- --messlauf` (misst und beendet), `-- --foto <ordner>` (8 Bilder fuer den Vergleich).
