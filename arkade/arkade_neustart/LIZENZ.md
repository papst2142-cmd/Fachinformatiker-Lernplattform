# Herkunft der Dateien in diesem Ordner

| Dateien | Herkunft | Lizenz |
|---|---|---|
| `grafik/station/*.gltf`, `*.bin`, `T_*.png` | Quaternius „Modular SciFi MegaKit“ (Standard); Texturen auf 1024 bzw. 512 Punkte verkleinert | CC0 1.0 |
| `grafik/roboter/*.gltf`, `*.bin`, `T_*.png` außer `Gun_Shotgun` | Quaternius „Sci-Fi Essentials Kit“ (Standard); Texturen verkleinert | CC0 1.0 |
| `grafik/roboter/Gun_Shotgun.gltf`, `.bin` | Quaternius „Ultimate Gun Pack“, Modell `Shotgun_1`; auf ein Material im Texturbogen der anderen Waffen (`T_Guns_Batch1`) umgerechnet | CC0 1.0 |
| `grafik/bewegungen.glb` | 16 Bewegungen aus Quaternius „Universal Animation Library“ 1 und 2 (Standard), ohne Modelle | CC0 1.0 |
| `grafik/nachtweih.glb`, `nachtweih.png` | Körper, Frisur und Bart aus Quaternius „Universal Base Characters“ (Standard), Haltung aus „Universal Animation Library 2“ (Standard), Anzug eigene Arbeit des Hauptspiels; daraus ein festes Netz, gebaut von `werkzeuge/arkade/nachtweih.py` | CC0 1.0, Anzug wie das Projekt |
| `grafik/bilder/*.jpg` | eigene Arbeit, gerechnet von `werkzeuge/arkade/neustart_bilder.gd`; Dr. Nachtweih darin aus `nachtweih.glb` (siehe oben) | wie das Projekt |
| `grafik/weltall.webp` | eigene Arbeit, gerechnet von `werkzeuge/arkade/neustart_weltall.gd` | wie das Projekt |
| `grafik/kulisse/pflanzen_*.png` | gebacken aus Modellen von Poly Haven (polyhaven.com: anthurium_botany_01, calathea_orbifolia_01, dandelion_01, fern_02, grass_medium_01, moss_01, nettle_plant, pachira_aquatica_01, periwinkle_plant, potted_plant_02, rock_moss_set_01, rock_moss_set_02), gerechnet von `werkzeuge/arkade/kulisse/`; Gras und große Blütenköpfe darin eigene Arbeit (`gemalt.py`) | CC0 1.0, eigene Teile wie das Projekt |
| `grafik/kulisse/schnitt_*.png`, `wand_*.png` | eigene Formen, darin Modelle von Poly Haven (modular_airduct_rectangular_01, modular_industrial_pipes_01, power_box_01), gerechnet von `werkzeuge/arkade/kulisse/` (`wand_4` ganz eigene Arbeit, `platten.py`) | eigene Teile wie das Projekt, Modelle CC0 1.0 |
| `karte.png` | Spielbild aus Neustart (Level 2-1, 480x270) fuer die Arkade-Liste, aufgenommen mit `--bilder` | wie das Projekt |
| `grafik/*.gdshader`, `level/`, `werte.json`, `arkade.json`, `start.tscn` | eigene Arbeit | wie das Projekt |
| `grafik/raumanzug_mann.glb`, `raumanzug_frau.glb` | Raumanzug, eigene Arbeit des Projekts (Form aus der Körperoberfläche der Figuren aus Quaternius „Universal Base Characters“ (Standard) abgeleitet, Skelett daraus übernommen; harte Teile und alle Texturen selbst gebaut und gemalt, keine fremden Bilder oder Modelle) | Grundlage CC0 1.0, Anzug wie das Projekt |
| `ton/*.ogg` | eigene Arbeit, berechnete Klänge und Musik ohne fremde Aufnahmen (Musik 2 bis 7 und die Klänge der Welten 3 bis 5: `werkzeuge/arkade/neustart_toene.py`) | wie das Projekt |

Poly Haven gibt alle Modelle unter CC0 1.0 frei (https://polyhaven.com/license). Jedes genannte Paket von Quaternius enthält eine Lizenzdatei mit „CC0 1.0 Universal, Public Domain Dedication“
(https://creativecommons.org/publicdomain/zero/1.0/). Dateien unter der Lizenz QAL (Bestiary, Fantasy Races) gehören nie hierher.
