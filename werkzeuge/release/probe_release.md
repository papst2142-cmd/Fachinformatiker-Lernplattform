Fehlerbehebung: die Startseite, die Wahl der Fachrichtung, die Suche und die Kopfzeile verhalten sich wieder wie früher in der App.

- Wer beim ersten Start „Überspringen“ gewählt hat, sieht oben auf der Startseite wieder die Karte „Noch keine Fachrichtung gewählt“ mit dem Knopf „Fachrichtung wählen“. Fehlen die Inhalte der gewählten Fachrichtung, zeigt die Startseite wieder die Karte mit „Laden“, und ein neuer Stand eines Fachrichtungs-Pakets wird wieder oben gemeldet.
- Nach der Wahl einer anderen Fachrichtung (beim ersten Start, über die Karte oder in den Optionen) zeigt das Programm gleich deren Inhalte und in der Seitenleiste deren Prüfungsteile, ohne Neustart.
- Nach einem Abgleich mit dem PC oder Handy rechnet die gerade offene Seite ihre Werte gleich neu, wie früher.
- Ein Treffer aus den Optionen in der Suche öffnet wieder die passende Karte in den Optionen.
- Am Handy steht die Kopfzeile bei langen Namen wie „ABSCHLUSSPRÜFUNG FISI“ wieder neben dem Logo und bricht dort um, statt in eine eigene Zeile darunter zu rutschen. Wegweiser, Lupe und das X bleiben immer rechts, auch bei großer Schrift.
- Die kleinen grauen Unterschriften rechts in den Kartenköpfen (zum Beispiel „bewertete Aufgaben, Tagesziel als Linie“ im Fortschritt) brechen wieder an derselben Stelle um wie früher.
- Die Karten auf den Seiten sind wieder so breit wie früher: die Bildlaufleiste liegt wieder über dem Rand. Am Tablet stehen die drei Kacheln im Fortschritt dadurch wieder nebeneinander.
- Am Tablet und am PC rollt die Seitenleiste wieder zum Eintrag der offenen Seite (zum Beispiel Karteikarten, Fortschritt oder Mehr), so dass man immer sieht, wo man ist.
- Am Handy ist der feine helle Strich unter der Kopfzeile weg.
- Am Tablet ist die Leiste von Android unten wieder schwarz wie früher; neben der Kamera-Aussparung (Handy quer) sieht es wieder aus wie früher.
- Öffnet sich die Bildschirmtastatur, bleibt die untere Leiste wie früher unter der Tastatur, und am Tablet bleibt die Seitenleiste stehen; nur die Seite selbst rückt über die Tastatur, damit ein Eingabefeld unten sichtbar bleibt.
- Am Handy und am Tablet lässt sich jede Seite wieder an jeder Stelle mit dem Finger hoch und runter wischen, auch über Karten, Knöpfen und Listen, wie früher. Ein kurzes Tippen löst weiter den Knopf aus, ein Wischen über einem Knopf nicht.
- Lernstand, Einstellungen und Spielstände bleiben erhalten.
- Updates laufen wie gewohnt über „Jetzt aktualisieren“.

### Herunterladen

**Fachinformatiker Lernplattform A 1.68.3**: privates Lernprogramm für die Ausbildung Fachinformatiker/in (Alphaversion „A“). Copyright Nico H, alle Rechte vorbehalten (siehe `LICENSE.txt`).

## Welche Datei für welches Gerät?

- **Windows:** `Fachinformatiker-Lernplattform-win-Setup.exe` herunterladen und starten. Das Programm ist nicht digital signiert. Erscheint „Der Computer wurde durch Windows geschützt“, auf „Weitere Informationen“ und dann „Trotzdem ausführen“ klicken.
- **Linux:** `Fachinformatiker-Lernplattform-A-1.68.3-AppImage.tar.gz` herunterladen und entpacken, dann `Fachinformatiker-Lernplattform.AppImage` doppelklicken. Die einzelne Datei `Fachinformatiker-Lernplattform.AppImage` braucht das Update im Programm; lädst du sie direkt, fehlt ihr das Recht „Als Programm ausführen“.
- **Android** (64-Bit, arm64-v8a): `Fachinformatiker-Lernplattform-A-1.68.3-android-arm64.apk` am Handy herunterladen und öffnen. Android fragt, ob der Browser Apps installieren darf.
- **macOS mit Apple-Chip (M1 bis M4):** `Fachinformatiker-Lernplattform-A-1.68.3-osx-arm64.pkg`. Nicht signiert: nach dem ersten Öffnen unter „Systemeinstellungen“ → „Datenschutz & Sicherheit“ „Dennoch öffnen“ wählen. Neue Versionen kommen danach über das Update im Programm („Optionen“ → „Updates“).
- **macOS mit Intel-Prozessor (macOS 14 oder neuer):** `Fachinformatiker-Lernplattform-A-1.68.3-osx-x64.pkg`. Nicht signiert: nach dem ersten Öffnen unter „Systemeinstellungen“ → „Datenschutz & Sicherheit“ „Dennoch öffnen“ wählen. Neue Versionen kommen danach über das Update im Programm („Optionen“ → „Updates“).
- Die übrigen Dateien (`.nupkg`, `RELEASES…`, `releases.*.json`) braucht das Update im Programm. Lizenzen der Fremdbestandteile: `THIRD_PARTY_NOTICES.txt` (Übersicht) und `THIRD_PARTY_LICENSES.txt` (volle Texte).

## Prüfsummen (SHA-256)

Vergleiche die Prüfsumme der heruntergeladenen Datei mit dieser Liste (Windows: `certutil -hashfile <Datei> SHA256`, Linux und macOS: `sha256sum <Datei>` bzw. `shasum -a 256 <Datei>`).

| Datei | Größe (Bytes) | SHA-256 |
|---|---:|---|
| `Probe-1.txt` | 8 | `84a1cacf88394c5158e1be0a32905a9700d1aae224d14302773d7e4d0d0e61e0` |
| `Probe-2.txt` | 8 | `9b282b9417c402d06fba3dafcfb2203a2d5d78452315544a6c9dd756f2db27ec` |

Release-Seite: https://github.com/papst2142-cmd/Fachinformatiker-Lernplattform/releases
