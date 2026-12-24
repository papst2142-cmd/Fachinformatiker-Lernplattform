# Herkunft der Modelle

Alles in diesem Ordner ist selbst gebaut (`werkzeuge/arkade_lichtleiter/bau/`), außer:

| Dateien | Herkunft | Lizenz |
|---|---|---|
| `fisch1.res`, `fisch2.res`, `fisch3.res` und je `_bewegung.res` | „Animated Fish Pack“ von Quaternius, Modelle Fish1, Fish2, Fish3 mit der Bewegung „Swim“, https://quaternius.com/packs/animatedfish.html | CC0 1.0 (https://creativecommons.org/publicdomain/zero/1.0/), so angegeben auf dieser Seite, abgerufen am 24.12.2026. Dem Paket selbst liegt keine Lizenzdatei bei. |

**Abgenommen von Nico am 24.12.2026:** das U-Boot (`boot.res`, `schraube.res`, `arm.res`: Form, Kuppel, Lampe, Farben) und die Fische. Änderungen nur
mit Nicos Wort; die Prüfsummen stehen in `werkzeuge/arkade_lichtleiter/pruefung/abgenommen.sha256`, die Regelprüfung vergleicht sie.

Umgerechnet mit `werkzeuge/arkade_lichtleiter/modelle.sh <Ordner mit Fish1.fbx bis Fish3.fbx>`: Farben unverändert, auf 1,2 m Länge gebracht,
Bewegung als Tabelle mit 16 Augenblicken. Das Originalpaket liegt nicht im Repo.

Wird das Spiel einmal als Paket ausgeliefert, gehört dieser Eintrag auch in die Lizenzliste (`werkzeuge/lizenzen/`, `THIRD_PARTY_NOTICES.txt`).
