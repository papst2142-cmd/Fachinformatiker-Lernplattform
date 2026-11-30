Die App lädt jetzt nur noch die Lerninhalte deiner Fachrichtung. Auch die Inhalte für FISI kommen ab dieser Version als eigenes Fachrichtungs-Paket (etwa 1 MB), so wie schon die Inhalte für FIAE, FIDP und FIDV. Dein Lernstand bleibt dabei vollständig erhalten.

- Beim ersten Start fragt die App wie bisher nach deiner Fachrichtung. Danach fragt sie, ob sie die Inhalte dieser Fachrichtung jetzt laden soll („Laden“ oder „Später“). Am Handy ohne WLAN kommt vorher die Rückfrage zu den mobilen Daten mit der Größe des Pakets. Solange du noch keine Fachrichtung gewählt hast, zeigt die Startseite keinen Hinweis auf fehlende Inhalte.
- Wer schon mit FISI gelernt hat, wird beim ersten Start nach dem Update einmal gefragt, ob die FISI-Inhalte jetzt geladen werden sollen. Bis du sie lädst, ruhen sie; die Startseite zeigt solange eine Karte mit „Laden“. Nichts geht verloren.
- Wer bei der Frage nach der Fachrichtung „Überspringen“ wählt, hat noch keine Fachrichtung gewählt: die App zeigt dann die gemeinsamen Inhalte (AP1 und WiSo) und lädt nichts. Eine Karte auf der Startseite bietet „Fachrichtung wählen“ an; der Knopf öffnet dieselbe Frage wie beim ersten Start.
- Ohne Verbindung kannst du die gemeinsamen Inhalte sofort nutzen; das Paket lädst du später über die Karte auf der Startseite oder unter Optionen › Inhaltspakete.
- Die Nummern der Karteikarten, Quizfragen, Szenarien und Testprojekte bleiben genau gleich. Im Spiel ändert sich nichts: die Projekte der eigenen Firma gibt es weiter in jeder Fachrichtung.

### Herunterladen

**Fachinformatiker Lernplattform A 1.30.0**: privates Lernprogramm für die Ausbildung Fachinformatiker/in (Alphaversion „A“). Copyright Nico H, alle Rechte vorbehalten (siehe `LICENSE.txt`).

## Welche Datei für welches Gerät?

- **Windows:** `Fachinformatiker-Lernplattform-win-Setup.exe` herunterladen und starten. Das Programm ist nicht digital signiert. Erscheint „Der Computer wurde durch Windows geschützt“, auf „Weitere Informationen“ und dann „Trotzdem ausführen“ klicken.
- **Linux:** `Fachinformatiker-Lernplattform-A-1.30.0-AppImage.tar.gz` herunterladen und entpacken, dann `Fachinformatiker-Lernplattform.AppImage` doppelklicken. Die einzelne Datei `Fachinformatiker-Lernplattform.AppImage` braucht das Update im Programm; lädst du sie direkt, fehlt ihr das Recht „Als Programm ausführen“.
- **Android** (64-Bit, arm64-v8a): `Fachinformatiker-Lernplattform-A-1.30.0-android-arm64.apk` am Handy herunterladen und öffnen. Android fragt, ob der Browser Apps installieren darf.
- **macOS mit Apple-Chip (M1 bis M4):** `Fachinformatiker-Lernplattform-A-1.30.0-osx-arm64.pkg`. Nicht signiert: nach dem ersten Öffnen unter „Systemeinstellungen“ → „Datenschutz & Sicherheit“ „Dennoch öffnen“ wählen. Neue Versionen kommen danach über das Update im Programm („Optionen“ → „Updates“).
- **macOS mit Intel-Prozessor (macOS 14 oder neuer):** `Fachinformatiker-Lernplattform-A-1.30.0-osx-x64.pkg`. Nicht signiert: nach dem ersten Öffnen unter „Systemeinstellungen“ → „Datenschutz & Sicherheit“ „Dennoch öffnen“ wählen. Neue Versionen kommen danach über das Update im Programm („Optionen“ → „Updates“).
- Die übrigen Dateien (`.nupkg`, `RELEASES…`, `releases.*.json`) braucht das Update im Programm. Lizenzen der Fremdbestandteile: `THIRD_PARTY_NOTICES.txt` (Übersicht) und `THIRD_PARTY_LICENSES.txt` (volle Texte).

## Prüfsummen (SHA-256)

Vergleiche die Prüfsumme der heruntergeladenen Datei mit dieser Liste (Windows: `certutil -hashfile <Datei> SHA256`, Linux und macOS: `sha256sum <Datei>` bzw. `shasum -a 256 <Datei>`).

| Datei | Größe (Bytes) | SHA-256 |
|---|---:|---|
| `Probe-1.txt` | 8 | `84a1cacf88394c5158e1be0a32905a9700d1aae224d14302773d7e4d0d0e61e0` |
| `Probe-2.txt` | 8 | `9b282b9417c402d06fba3dafcfb2203a2d5d78452315544a6c9dd756f2db27ec` |

Release-Seite: https://github.com/papst2142-cmd/Fachinformatiker-Lernplattform/releases
