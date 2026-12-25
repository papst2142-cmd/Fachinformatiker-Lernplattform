# Lizenzen: Pfade von Aeterna (Prototyp Flussschlucht)

Spiel, Code, Geschichte und Texte: Copyright Nico H, alle Rechte vorbehalten (siehe LICENSE.txt des Repos).
Nach Nicos eigenem Liedtext "Pfade von Aeterna".

## Grafik von anderen (nur CC0)
| Datei | Quelle | Lizenz |
|---|---|---|
| grafik/forest_floor_diff_1k.jpg | Poly Haven, "Forest Floor" (https://polyhaven.com/a/forest_floor) | CC0 1.0 |
| grafik/mossy_rock_diff_1k.jpg | Poly Haven, "Mossy Rock" (https://polyhaven.com/a/mossy_rock) | CC0 1.0 |
| grafik/rock_ground_diff_1k.jpg | Poly Haven, "Rock Ground" (https://polyhaven.com/a/rock_ground) | CC0 1.0 |

## Selbst gebaut
- modelle.res (47 Modelle: Leute, Gebaeude, Bruecke, Baeume, Felsen, Obelisk, die sechs Wesen): aus Grundformen in GDScript gebaut
  (werkzeuge/arkade/aeterna/: bau.gd und figuren.gd aus Teil B "Die Drachen", modelle_a.gd von Teil A), gebacken mit backen.sh.
  Dreiecke je Modell: modelle.txt.
- Gelaende, Fluss, Nebel und Licht: eigene Shader im Code (src/Arkade/strategie/AeBild.cs).
- Geraeusche: im Spiel erzeugt (AeTon.cs ueber ArkadeTon), keine Aufnahmen.
