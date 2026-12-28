# Lizenzen: Pfade von Aeterna (Prototyp Flussschlucht)

Spiel, Code, Geschichte und Texte: Copyright Nico H, alle Rechte vorbehalten (siehe LICENSE.txt des Repos).
Nach Nicos eigenem Liedtext "Pfade von Aeterna".

## Grafik von anderen (nur CC0)
| Datei | Quelle | Lizenz |
|---|---|---|
| grafik/forest_floor_diff_1k.jpg | Poly Haven, "Forest Floor" (https://polyhaven.com/a/forest_floor) | CC0 1.0 |
| grafik/mossy_rock_diff_1k.jpg | Poly Haven, "Mossy Rock" (https://polyhaven.com/a/mossy_rock) | CC0 1.0 |
| grafik/rock_ground_diff_1k.jpg | Poly Haven, "Rock Ground" (https://polyhaven.com/a/rock_ground) | CC0 1.0 |
| grafik/boden_*.png, Lage 0 Wiese | ambientCG, "Grass004" (https://ambientcg.com/a/Grass004) | CC0 1.0 |
| grafik/boden_*.png, Lage 1 Waldboden | ambientCG, "Ground003" (https://ambientcg.com/a/Ground003) | CC0 1.0 |
| grafik/boden_*.png, Lage 2 und stoff_*.png, Lage 8 Fels | Poly Haven, "mossy_rock" (https://polyhaven.com/a/mossy_rock) | CC0 1.0 |
| grafik/boden_*.png, Lage 3 und stoff_*.png, Lage 9 Erde | Poly Haven, "brown_mud_dry" (https://polyhaven.com/a/brown_mud_dry) | CC0 1.0 |
| grafik/boden_*.png, Lage 4 Kies | Poly Haven, "ganges_river_pebbles" (https://polyhaven.com/a/ganges_river_pebbles) | CC0 1.0 |
| grafik/stoff_*.png, Lage 1 Rinde | Poly Haven, "bark_brown_02" (https://polyhaven.com/a/bark_brown_02) | CC0 1.0 |
| grafik/stoff_*.png, Lage 2 Holz | Poly Haven, "japanese_cedar_bark" (https://polyhaven.com/a/japanese_cedar_bark) | CC0 1.0 |
| grafik/stoff_*.png, Lage 3 Bretter | Poly Haven, "brown_planks_03" (https://polyhaven.com/a/brown_planks_03) | CC0 1.0 |
| grafik/stoff_*.png, Lage 4 Stein | Poly Haven, "rock_face_03" (https://polyhaven.com/a/rock_face_03) | CC0 1.0 |
| grafik/stoff_*.png, Lage 5 Tuch | Poly Haven, "hessian_230" (https://polyhaven.com/a/hessian_230) | CC0 1.0 |
| grafik/stoff_*.png, Lage 6 Schindeln | Poly Haven, "roof_slates_02" (https://polyhaven.com/a/roof_slates_02) | CC0 1.0 |
| grafik/stoff_*.png, Lage 7 Stroh | Poly Haven, "thatch_roof_angled" (https://polyhaven.com/a/thatch_roof_angled) | CC0 1.0 |
| grafik/stoff_*.png, Lage 11 Laub | ambientCG, "LeafSet024" (https://ambientcg.com/a/LeafSet024) | CC0 1.0 |
| grafik/stoff_*.png, Lage 12 Nadelzweige | ambientCG, "LeafSet019" (https://ambientcg.com/a/LeafSet019) | CC0 1.0 |

Zusammengesetzt mit werkzeuge/arkade/aeterna/bilder/kulisse.py. Die drei Dateien *_diff_1k.jpg nutzt das Spiel nicht mehr.

## Selbst gebaut
- grafik/stoff_*.png, Lagen 10 Hirnholz, 13 Gras, 14 Blumen sowie grafik/wasser_normal.png: selbst gezeichnet bzw. berechnet (kulisse.py).
- Baeume, Buesche, Felsen, Stumpf, Gras und Blumen: in Blender gebaut (werkzeuge/arkade/aeterna/kulisse_blender.py, Ergebnis kulisse.glb).
- modelle.res (Leute, Gebaeude, Bruecke, Obelisk, die sechs Wesen): aus Grundformen in GDScript gebaut
  (werkzeuge/arkade/aeterna/: bau.gd und figuren.gd aus Teil B "Die Drachen", modelle_a.gd von Teil A), gebacken mit backen.sh.
  Dreiecke je Modell: modelle.txt.
- Gelaende, Fluss, Nebel und Licht: eigene Shader im Code (src/Arkade/strategie/AeBild.cs, AeKulisse.cs).
- Geraeusche: im Spiel erzeugt (AeTon.cs ueber ArkadeTon), keine Aufnahmen.
