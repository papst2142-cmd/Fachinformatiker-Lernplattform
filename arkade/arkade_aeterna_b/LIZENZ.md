# Lizenzen: Die Drachen (Aeterna Teil B)

Spiel, Code, Geschichte und Texte: Copyright Nico H, alle Rechte vorbehalten (siehe LICENSE.txt des Repos).
Nach Nicos eigenem Liedtext "Die Drachen".

## Grafik von anderen (nur CC0)
| Datei | Quelle | Lizenz |
|---|---|---|
| grafik/gras.webp (Farbe, Hoehe in der Deckung) | ambientCG, "Grass 004" (https://ambientcg.com/a/Grass004) | CC0 1.0 |
| grafik/weg.webp (Farbe, Hoehe in der Deckung) | ambientCG, "Ground 037" (https://ambientcg.com/a/Ground037) | CC0 1.0 |
| grafik/stoffe.png (Fels und Rinde; Laub und Mauerwerk selbst gerechnet) | ambientCG, Hoehen aus "Rock 035" (https://ambientcg.com/a/Rock035) und "Bark 012" (https://ambientcg.com/a/Bark012) | CC0 1.0 |
| grafik/fels.webp (Farbe, Hoehe in der Deckung) | ambientCG, "Rock 030" (https://ambientcg.com/a/Rock030) | CC0 1.0 |

## Selbst gebaut
- modelle.res, karte_*.json, maske_*.png, modelle.json: aus Grundformen in GDScript gebaut (werkzeuge/arkade/aeterna_b/), gebacken mit backen.sh.
- drache_*.glb, bewegung_*.res und die Wesen in modelle.res: in Blender selbst gebaut und bewegt (werkzeuge/arkade/aeterna_b/drache.py und wesen.py), keine fremden Vorlagen.
- grafik/ferne_*.png (Berge und Wolken), wiese.png (Blumen und Klee), flecken.png, wellen.png: selbst gerechnet mit kulisse.py, keine fremden Vorlagen.
- grafik/karte.webp, meer.png, rahmen.png (Missionskarte): eigenes Bild Nico H, mit Gemini erstellt; aufbereitet mit missionskarte.py, vergroessert mit Real-ESRGAN (BSD-3, nur Werkzeug, nicht im Spiel).
- weltkarte.json: Orte und Wege auf der Missionskarte, von Hand gesetzt.
- shader/: eigene Shader.
- symbole.png, symbole.json: selbst gezeichnet mit symbole.py, keine fremden Vorlagen.
- Schrift: die mitgelieferte Schrift von Godot (Open Sans, SIL Open Font License 1.1, steht in den Lizenzen von Godot).
- Klaenge: beim Start aus Schwingungen gerechnet (DrTon.cs), keine Aufnahmen. Musik gibt es noch nicht.
