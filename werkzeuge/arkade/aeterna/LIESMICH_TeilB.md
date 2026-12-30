# Wesen der Schatten-Welt – Modelle von Teil B (Entwurf, Stand AEB-9 in Arbeit)
- `figuren.gd` enthaelt `Figuren.gegner(b: Bau, t: Transform3D, art: String, schritt := 0.0)` und die Liste `Figuren.GEGNER_ARTEN`.
- Arten (13): schatten, panzer, glut, laeufer, schwinge, schwarm, schleicher, golem, irrgeist, netzweber, brecher, rostwaechter, baumwandler (= Wandelnder Baum).
- Blickrichtung lokal -Z, Boden y = 0. Schwinge: Koerper bei y = 0, die Flughoehe (+2,4 m) setzt die Szene. Schwarm schwebt bei etwa 1,3 m, Irrgeist bei 0,5 m.
- Schleicher wird in der Szene halbdurchsichtig gezeichnet (Alpha 0,22, durchsichtiges Material).
- Alle Echsen-Materialien und Wesen mit cull_disabled zeichnen (Rumpf ist teils andersherum gewickelt).
- `bau.gd` ist der gemeinsame Baukasten (dreieck, viereck, zyl, quader, kugel, kristall, faecher, glied).
- Alles selbst gebaut, keine fremden Modelle. Nr. 14 Frostwandler und Nr. 15 Sandgraeber baut Teil A in derselben Art.

## Stand AEB-10a (25.12.)
Neu in figuren.gd: Vorschlaege panzerkaefer, schildkroete, krabbe (Platz gepanzert) und glutkroete, aschehirsch, lavaschnecke (Platz Feuer). Nico waehlt je Platz eins; danach fallen panzer und glut weg. Noch nicht fest einbauen.
