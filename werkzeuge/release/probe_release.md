Die Stadt im Spiel bekommt echte Oberflächen: Wände, Gehwege, Straßen, Wiesen und Böden zeigen jetzt Stein, Putz, Backstein, Asphalt, Gras, Teppich und Beton statt glatter Farben. Dazu kommen weiches Licht mit Schatten und ein Kiesrand an Teichen und am Fluss.

- Die Oberflächen stammen aus freien Bildsammlungen ohne Nutzungsbedingungen (Poly Haven und ambientCG, CC0). Am PC werden sie in hoher Auflösung gezeichnet, am Handy in einer kleineren, schnell ladbaren Form. Die Farben der Häuser bleiben erkennbar, die Oberfläche liegt darüber.
- Rechner ohne eigenen Grafikchip, die das Bild nur mit dem Prozessor zeichnen, zeigen weiter die glatten Farben wie bisher. Die Oberflächen würden dort das Spiel spürbar langsamer machen. Im Problembericht steht dann „Texturen: aus: kein Grafikchip“.
- Die Dächer bleiben wie bisher; sie bekommen in einer späteren Version passende Ziegel und Flachdach-Oberflächen.
- In den Räumen liegt je Gebäude ein eigener Teppich (zum Beispiel im Amt, in der Bitweiche und zu Hause), Werkstätten und Lager bekommen Beton.
- Die Stadt hat jetzt ein fest gerechnetes Licht: Häuser werfen weiche Schatten auf Straßen und Wiesen, an Hauswänden wird es zum Boden hin etwas dunkler. Das Licht kostet beim Zeichnen keine Zeit, es wird beim Bau der Stadt im Stadtbau-Werkzeug einmal gerechnet und mit der Stadt gespeichert.
- An Teichen und an beiden Ufern des Flusses liegt ein heller Kiesstreifen, der weich in die Wiese übergeht.
- Die Wege von der Straße zur Haustür lagen an manchen Häusern etwas zu hoch und schienen über dem Sockel zu schweben. Jetzt liegen sie an jeder Tür am Boden, auch an Orten, die erst später im Spiel freigeschaltet werden.
- Bäume, Figuren, Fahrzeuge und Deko bekommen nie eine Oberfläche aus Stein oder Putz. Vorher konnte ein Nadelbaum dicht an einem Haus im Winter die Wand-Oberfläche des Hauses zeigen.
- Die Tannen flackerten an der Unterseite ihrer Nadelschichten mit einem Gittermuster. Grüne Oberseite und braune Unterseite lagen genau in derselben Ebene. Jetzt liegt die Unterseite knapp darunter. Außerdem war jede Tanne zweimal im Modell enthalten. Jetzt ist sie nur noch einmal enthalten, das spart Zeichenarbeit.
- Am Mac misst das Programm nach einem Update jetzt auch einmal still, wie schnell das Gerät mit Vulkan zeichnen würde. Dafür liegt die freie Bibliothek MoltenVK (Apache 2.0) im Mac-Paket. Gezeichnet wird am Mac weiter wie bisher.
- Lernstand und Spielstände bleiben erhalten.

### Herunterladen

**Fachinformatiker Lernplattform A 1.50.0**: privates Lernprogramm für die Ausbildung Fachinformatiker/in (Alphaversion „A“). Copyright Nico H, alle Rechte vorbehalten (siehe `LICENSE.txt`).

## Welche Datei für welches Gerät?

- **Windows:** `Fachinformatiker-Lernplattform-win-Setup.exe` herunterladen und starten. Das Programm ist nicht digital signiert. Erscheint „Der Computer wurde durch Windows geschützt“, auf „Weitere Informationen“ und dann „Trotzdem ausführen“ klicken.
- **Linux:** `Fachinformatiker-Lernplattform-A-1.50.0-AppImage.tar.gz` herunterladen und entpacken, dann `Fachinformatiker-Lernplattform.AppImage` doppelklicken. Die einzelne Datei `Fachinformatiker-Lernplattform.AppImage` braucht das Update im Programm; lädst du sie direkt, fehlt ihr das Recht „Als Programm ausführen“.
- **Android** (64-Bit, arm64-v8a): `Fachinformatiker-Lernplattform-A-1.50.0-android-arm64.apk` am Handy herunterladen und öffnen. Android fragt, ob der Browser Apps installieren darf.
- **macOS mit Apple-Chip (M1 bis M4):** `Fachinformatiker-Lernplattform-A-1.50.0-osx-arm64.pkg`. Nicht signiert: nach dem ersten Öffnen unter „Systemeinstellungen“ → „Datenschutz & Sicherheit“ „Dennoch öffnen“ wählen. Neue Versionen kommen danach über das Update im Programm („Optionen“ → „Updates“).
- **macOS mit Intel-Prozessor (macOS 14 oder neuer):** `Fachinformatiker-Lernplattform-A-1.50.0-osx-x64.pkg`. Nicht signiert: nach dem ersten Öffnen unter „Systemeinstellungen“ → „Datenschutz & Sicherheit“ „Dennoch öffnen“ wählen. Neue Versionen kommen danach über das Update im Programm („Optionen“ → „Updates“).
- Die übrigen Dateien (`.nupkg`, `RELEASES…`, `releases.*.json`) braucht das Update im Programm. Lizenzen der Fremdbestandteile: `THIRD_PARTY_NOTICES.txt` (Übersicht) und `THIRD_PARTY_LICENSES.txt` (volle Texte).

## Prüfsummen (SHA-256)

Vergleiche die Prüfsumme der heruntergeladenen Datei mit dieser Liste (Windows: `certutil -hashfile <Datei> SHA256`, Linux und macOS: `sha256sum <Datei>` bzw. `shasum -a 256 <Datei>`).

| Datei | Größe (Bytes) | SHA-256 |
|---|---:|---|
| `Probe-1.txt` | 8 | `84a1cacf88394c5158e1be0a32905a9700d1aae224d14302773d7e4d0d0e61e0` |
| `Probe-2.txt` | 8 | `9b282b9417c402d06fba3dafcfb2203a2d5d78452315544a6c9dd756f2db27ec` |

Release-Seite: https://github.com/papst2142-cmd/Fachinformatiker-Lernplattform/releases
