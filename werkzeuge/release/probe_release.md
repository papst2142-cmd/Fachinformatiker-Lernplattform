Neu in der Arkade: alle sechs Arkade-Spiele zum Ausprobieren, und ein Spiel, das nicht starten kann, sagt jetzt klar warum.

- In der Arkade stehen jetzt alle sechs Spiele in ihrer neuesten Fassung: Neustart, Lichtleiter, Laternenwacht, Schweiß, Stahl und Mechs, Pfade von Aeterna und Die Drachen. Jede Karte trägt den Hinweis „Testfassung“: die Spiele sind noch nicht fertig und dürfen ausprobiert werden.
- Am Handy und Tablet starten die Arkade-Spiele wieder. Bisher wurde das Spielpaket beim ersten Öffnen der Arkade leer abgelegt, und das Spiel blieb danach stumm. Jetzt wird das Paket beim Ablegen nachgeprüft, und eine schon kaputte Ablage aus der Vorversion wird beim Update von selbst ersetzt.
- Kann ein Spiel nicht starten, erscheint oben auf dem Bildschirm eine Hinweistafel mit dem Grund und dem Knopf „OK“, und der Grund wird im Fehlerprotokoll vermerkt. Vorher flackerte der Bildschirm nur kurz, und man landete ohne Erklärung wieder in der Liste.
- Nach dem Tippen auf „Spielen“ zeigt die App sofort „… wird geladen“ mit einem Ladebalken, bis das erste Bild des Spiels steht.
- Auf der Startübersicht gibt es oben rechts ein kleines X, das die App beendet.
- Am Handy und Tablet schließt die Zurück-Geste während eines Arkade-Spiels nicht mehr die ganze App. Die Geste gehört jetzt dem Spiel (dort öffnet sie die Pause, wo das Spiel eine hat).
- Unter „Problem melden“ gibt es einen eigenen Knopf „Bericht senden (Arkade-Spiele)“. Er schickt nur Angaben zu den Arkade-Spielen (Starts, Abstürze, Protokoll der Spiele, Gerät), ohne den Lernstand. Ist ein Arkade-Spiel beim letzten Mal abgestürzt, fragt die App beim nächsten Start, ob dieser Bericht gesendet werden soll.
- Lernstand, Einstellungen und Spielstände bleiben erhalten.
- Updates laufen wie gewohnt über „Jetzt aktualisieren“.

### Herunterladen

**Fachinformatiker Lernplattform A 1.68.4**: privates Lernprogramm für die Ausbildung Fachinformatiker/in (Alphaversion „A“). Copyright Nico H, alle Rechte vorbehalten (siehe `LICENSE.txt`).

## Welche Datei für welches Gerät?

- **Windows:** `Fachinformatiker-Lernplattform-win-Setup.exe` herunterladen und starten. Das Programm ist nicht digital signiert. Erscheint „Der Computer wurde durch Windows geschützt“, auf „Weitere Informationen“ und dann „Trotzdem ausführen“ klicken.
- **Linux:** `Fachinformatiker-Lernplattform-A-1.68.4-AppImage.tar.gz` herunterladen und entpacken, dann `Fachinformatiker-Lernplattform.AppImage` doppelklicken. Die einzelne Datei `Fachinformatiker-Lernplattform.AppImage` braucht das Update im Programm; lädst du sie direkt, fehlt ihr das Recht „Als Programm ausführen“.
- **Android** (64-Bit, arm64-v8a): `Fachinformatiker-Lernplattform-A-1.68.4-android-arm64.apk` am Handy herunterladen und öffnen. Android fragt, ob der Browser Apps installieren darf.
- **macOS mit Apple-Chip (M1 bis M4):** `Fachinformatiker-Lernplattform-A-1.68.4-osx-arm64.pkg`. Nicht signiert: nach dem ersten Öffnen unter „Systemeinstellungen“ → „Datenschutz & Sicherheit“ „Dennoch öffnen“ wählen. Neue Versionen kommen danach über das Update im Programm („Optionen“ → „Updates“).
- **macOS mit Intel-Prozessor (macOS 14 oder neuer):** `Fachinformatiker-Lernplattform-A-1.68.4-osx-x64.pkg`. Nicht signiert: nach dem ersten Öffnen unter „Systemeinstellungen“ → „Datenschutz & Sicherheit“ „Dennoch öffnen“ wählen. Neue Versionen kommen danach über das Update im Programm („Optionen“ → „Updates“).
- Die übrigen Dateien (`.nupkg`, `RELEASES…`, `releases.*.json`) braucht das Update im Programm. Lizenzen der Fremdbestandteile: `THIRD_PARTY_NOTICES.txt` (Übersicht) und `THIRD_PARTY_LICENSES.txt` (volle Texte).

## Prüfsummen (SHA-256)

Vergleiche die Prüfsumme der heruntergeladenen Datei mit dieser Liste (Windows: `certutil -hashfile <Datei> SHA256`, Linux und macOS: `sha256sum <Datei>` bzw. `shasum -a 256 <Datei>`).

| Datei | Größe (Bytes) | SHA-256 |
|---|---:|---|
| `Probe-1.txt` | 8 | `84a1cacf88394c5158e1be0a32905a9700d1aae224d14302773d7e4d0d0e61e0` |
| `Probe-2.txt` | 8 | `9b282b9417c402d06fba3dafcfb2203a2d5d78452315544a6c9dd756f2db27ec` |

Release-Seite: https://github.com/papst2142-cmd/Fachinformatiker-Lernplattform/releases
