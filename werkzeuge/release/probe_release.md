Der Block „Gerät und Hardware“ im Problembericht ist jetzt auch am PC vollständig, und ein Android-Tablet heißt im Bericht „Tablet“ statt „Handy“.

- Die Zeile „Prozessor“ nennt unter Windows die echte Zahl der Kerne (zum Beispiel „16 Kerne, 32 Threads“) statt „Kerne unbekannt“.
- Die Zeile „Bildschirm“ zeigt am PC wieder Bildpunkte, Skalierung, Bildrate (unter Windows in Hz) und ob der Bildschirm quer oder hoch steht, bei mehreren Bildschirmen auch deren Anzahl. Bisher stand dort unter Windows „unbekannt“, wenn die Diagnose zum ersten Mal geöffnet wurde.
- Die Zeile „Energie“ nennt am PC jetzt „Netzbetrieb, kein Akku“ oder bei einem Notebook den Akkustand und ob es lädt, dazu den Energiesparmodus (Windows, Linux und Mac).
- Die Zeile „System“ heißt unter Windows jetzt wie die Kopfzeile, zum Beispiel „Windows 11 (Build 26300)“.
- Steht beim Hersteller nur ein Platzhalter wie „System Product Name“, nennt der Bericht Hersteller und Namen des Mainboards. Seriennummern und Geräte-Kennungen stehen weiterhin nie darin.
- Auf einem Android-Tablet steht in der Kopfzeile und im Dateinamen des gesendeten Berichts jetzt „Tablet“.
- Am Mac heißt das System „macOS“ mit Fassung und Prozessorart, der freie Arbeitsspeicher wird genannt, und der Bildschirm zeigt Skalierung (Retina) und Bildrate.
- Unter Linux steht in der Zeile „System“ und in der Kopfzeile wieder der Name der Verteilung (zum Beispiel Bazzite oder Ubuntu). Bisher wurde die Zeile ganz ausgeblendet, wenn der Benutzername gleich dem Namen der Verteilung war. Der freie Speicher wird auch dann gefunden, wenn der Benutzerordner über eine Verknüpfung liegt (zum Beispiel /var/home), und die Bildrate kommt aus den Bildschirmangaben des Systems.
- Läuft das Programm in einer virtuellen Maschine, steht hinter dem Gerät „· virtuelle Maschine“.
- Autos und Busse drehen sich in Kurven jetzt gleichmäßig statt ruckweise; ihre Wege und Haltestellen bleiben genau gleich.
- In der eigenen Wohnung steht zu keinem Fest mehr Dekoration; draußen, in Läden und anderen Gebäuden bleibt sie.
- Schneemänner und Festlaternen stehen in keinem Innenraum mehr.
- Die Festdekoration in Gebäuden schaut jetzt in den Raum statt zur Wand und hält Abstand zu Regalen, Kleiderstangen, Tischen, Kabinen und Kassen. Im Kaufhaus steht der Weihnachtsbaum darum in der Mitte des Eingangs statt vor dem Schuhregal.
- Für die Suche nach langen Wartezeiten beim Betreten des Spiels schreibt das Programm die Teilzeiten des ersten Betretens in die Datei der Bildzeiten.
- Lernstand und Spielstände bleiben erhalten.

### Herunterladen

**Fachinformatiker Lernplattform A 1.37.0**: privates Lernprogramm für die Ausbildung Fachinformatiker/in (Alphaversion „A“). Copyright Nico H, alle Rechte vorbehalten (siehe `LICENSE.txt`).

## Welche Datei für welches Gerät?

- **Windows:** `Fachinformatiker-Lernplattform-win-Setup.exe` herunterladen und starten. Das Programm ist nicht digital signiert. Erscheint „Der Computer wurde durch Windows geschützt“, auf „Weitere Informationen“ und dann „Trotzdem ausführen“ klicken.
- **Linux:** `Fachinformatiker-Lernplattform-A-1.37.0-AppImage.tar.gz` herunterladen und entpacken, dann `Fachinformatiker-Lernplattform.AppImage` doppelklicken. Die einzelne Datei `Fachinformatiker-Lernplattform.AppImage` braucht das Update im Programm; lädst du sie direkt, fehlt ihr das Recht „Als Programm ausführen“.
- **Android** (64-Bit, arm64-v8a): `Fachinformatiker-Lernplattform-A-1.37.0-android-arm64.apk` am Handy herunterladen und öffnen. Android fragt, ob der Browser Apps installieren darf.
- **macOS mit Apple-Chip (M1 bis M4):** `Fachinformatiker-Lernplattform-A-1.37.0-osx-arm64.pkg`. Nicht signiert: nach dem ersten Öffnen unter „Systemeinstellungen“ → „Datenschutz & Sicherheit“ „Dennoch öffnen“ wählen. Neue Versionen kommen danach über das Update im Programm („Optionen“ → „Updates“).
- **macOS mit Intel-Prozessor (macOS 14 oder neuer):** `Fachinformatiker-Lernplattform-A-1.37.0-osx-x64.pkg`. Nicht signiert: nach dem ersten Öffnen unter „Systemeinstellungen“ → „Datenschutz & Sicherheit“ „Dennoch öffnen“ wählen. Neue Versionen kommen danach über das Update im Programm („Optionen“ → „Updates“).
- Die übrigen Dateien (`.nupkg`, `RELEASES…`, `releases.*.json`) braucht das Update im Programm. Lizenzen der Fremdbestandteile: `THIRD_PARTY_NOTICES.txt` (Übersicht) und `THIRD_PARTY_LICENSES.txt` (volle Texte).

## Prüfsummen (SHA-256)

Vergleiche die Prüfsumme der heruntergeladenen Datei mit dieser Liste (Windows: `certutil -hashfile <Datei> SHA256`, Linux und macOS: `sha256sum <Datei>` bzw. `shasum -a 256 <Datei>`).

| Datei | Größe (Bytes) | SHA-256 |
|---|---:|---|
| `Probe-1.txt` | 8 | `84a1cacf88394c5158e1be0a32905a9700d1aae224d14302773d7e4d0d0e61e0` |
| `Probe-2.txt` | 8 | `9b282b9417c402d06fba3dafcfb2203a2d5d78452315544a6c9dd756f2db27ec` |

Release-Seite: https://github.com/papst2142-cmd/Fachinformatiker-Lernplattform/releases
