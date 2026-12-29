Fehlerbehebung: unser eigenes Symbol ist zurück, und am Handy läuft die Lernplattform wieder im Hochformat und groß genug wie früher.

- Das Programm zeigt wieder das Symbol der Lernplattform (den bunten Ring) statt des Symbols der Spiel-Engine: auf dem Startbildschirm und in der App-Liste am Handy, beim Programmstart am Handy, in der Taskleiste und im Startmenü unter Windows, im Fenster unter Linux und im Dock am Mac.
- Am Handy und am Tablet war seit der Umstellung auf ein Programm alles viel zu klein, weil die Bildschirmdichte des Geräts nicht beachtet wurde. Jetzt sind Schrift, Knöpfe und Karten wieder so groß wie früher in der App.
- Auf dem Startbildschirm am Handy im Hochformat stehen die Auswahl-Karten (Lernen, Spielen, Arkade) jetzt untereinander über die ganze Breite und sind gut mit dem Daumen zu treffen. Im Querformat, am Tablet und am PC stehen sie wie bisher nebeneinander, wenn Platz ist.
- Am Handy startet die Lernplattform wieder im Hochformat und dreht sich mit dem Gerät, wie früher in der App. Die Systemleisten oben und unten sind wieder sichtbar, und kein Text und kein Knopf liegt mehr unter der Kamera vorn im Bildschirm. Der Schalter „Vollbild“ in den Optionen blendet die Leisten wie früher aus; auch dann bleibt die Kamera frei.
- Die Stadt und die Arkade-Spiele laufen wie bisher quer im Vollbild. Beim Zurückgehen in die Lernplattform dreht das Handy wieder ins Hochformat.
- Am Tablet bleibt die Lernplattform quer und sieht aus wie am PC.
- Lernstand, Einstellungen und Spielstände bleiben erhalten.
- Updates laufen wie gewohnt über „Jetzt aktualisieren“.

### Herunterladen

**Fachinformatiker Lernplattform A 1.68.2**: privates Lernprogramm für die Ausbildung Fachinformatiker/in (Alphaversion „A“). Copyright Nico H, alle Rechte vorbehalten (siehe `LICENSE.txt`).

## Welche Datei für welches Gerät?

- **Windows:** `Fachinformatiker-Lernplattform-win-Setup.exe` herunterladen und starten. Das Programm ist nicht digital signiert. Erscheint „Der Computer wurde durch Windows geschützt“, auf „Weitere Informationen“ und dann „Trotzdem ausführen“ klicken.
- **Linux:** `Fachinformatiker-Lernplattform-A-1.68.2-AppImage.tar.gz` herunterladen und entpacken, dann `Fachinformatiker-Lernplattform.AppImage` doppelklicken. Die einzelne Datei `Fachinformatiker-Lernplattform.AppImage` braucht das Update im Programm; lädst du sie direkt, fehlt ihr das Recht „Als Programm ausführen“.
- **Android** (64-Bit, arm64-v8a): `Fachinformatiker-Lernplattform-A-1.68.2-android-arm64.apk` am Handy herunterladen und öffnen. Android fragt, ob der Browser Apps installieren darf.
- **macOS mit Apple-Chip (M1 bis M4):** `Fachinformatiker-Lernplattform-A-1.68.2-osx-arm64.pkg`. Nicht signiert: nach dem ersten Öffnen unter „Systemeinstellungen“ → „Datenschutz & Sicherheit“ „Dennoch öffnen“ wählen. Neue Versionen kommen danach über das Update im Programm („Optionen“ → „Updates“).
- **macOS mit Intel-Prozessor (macOS 14 oder neuer):** `Fachinformatiker-Lernplattform-A-1.68.2-osx-x64.pkg`. Nicht signiert: nach dem ersten Öffnen unter „Systemeinstellungen“ → „Datenschutz & Sicherheit“ „Dennoch öffnen“ wählen. Neue Versionen kommen danach über das Update im Programm („Optionen“ → „Updates“).
- Die übrigen Dateien (`.nupkg`, `RELEASES…`, `releases.*.json`) braucht das Update im Programm. Lizenzen der Fremdbestandteile: `THIRD_PARTY_NOTICES.txt` (Übersicht) und `THIRD_PARTY_LICENSES.txt` (volle Texte).

## Prüfsummen (SHA-256)

Vergleiche die Prüfsumme der heruntergeladenen Datei mit dieser Liste (Windows: `certutil -hashfile <Datei> SHA256`, Linux und macOS: `sha256sum <Datei>` bzw. `shasum -a 256 <Datei>`).

| Datei | Größe (Bytes) | SHA-256 |
|---|---:|---|
| `Probe-1.txt` | 8 | `84a1cacf88394c5158e1be0a32905a9700d1aae224d14302773d7e4d0d0e61e0` |
| `Probe-2.txt` | 8 | `9b282b9417c402d06fba3dafcfb2203a2d5d78452315544a6c9dd756f2db27ec` |

Release-Seite: https://github.com/papst2142-cmd/Fachinformatiker-Lernplattform/releases
