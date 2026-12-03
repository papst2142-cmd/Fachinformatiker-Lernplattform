Das Spiel läuft gleichmäßiger, wenn ein Gerät an seine Grenze kommt, und einige Tipps antworten schneller.

- Die Anpassung an Wärme und Last prüft jetzt je 2 Sekunden: Kommt mehr als jedes zehnte Bild zu spät oder braucht die Grafikkarte fast den ganzen Takt, zeichnet die Stadt mit 75 % Auflösung. Reicht das 5 Sekunden lang nicht, kommt zusätzlich nur jedes zweite Bild. Ist die Last vorbei, geht es in Stufen zurück.
- Am Mac zeichnet die Stadt bei den Grafikstufen „Niedrig“ und „Mittel“ jetzt mit der halben Auflösung des Retina-Bildschirms (zum Beispiel 1440 x 900 statt 2880 x 1800) und streckt das Bild auf den Bildschirm. Das entlastet die Grafikkarte deutlich; schräge Kanten wirken dafür etwas stufiger. Wer die volle Schärfe möchte, wählt „Hoch“. Andere Geräte zeichnen wie bisher.
- Die Ladezeit beim Betreten der Stadt zählt dabei nicht mit. So schaltet ein Gerät nicht mehr nur wegen des Ladens auf die kleinere Auflösung.
- Der Knopf „Karte“ im Spiel-Handy öffnet schneller: die Zeiten zu Fuß und mit dem Bus werden schon beim Öffnen des Handys nebenbei gerechnet.
- Das erste Antippen eines Ziels in der Stadt antwortet schneller: die erste Wegsuche läuft schon beim Betreten nebenbei.
- Auf Handys mit 120 Hz entstehen keine zusätzlichen Bilder mehr zwischen zwei Takten des Bildschirms.
- Der Messbericht nennt beim Betreten auch die Teilzeiten für das Laden des Spielstands und benennt, welcher Schritt ein Bild aufgehalten hat. Die Messung wartet, bis auch die Spiel-Tafel fertig ist.
- Am Bild ändert sich nichts. Lernstand und Spielstände bleiben erhalten.

### Herunterladen

**Fachinformatiker Lernplattform A 1.48.0**: privates Lernprogramm für die Ausbildung Fachinformatiker/in (Alphaversion „A“). Copyright Nico H, alle Rechte vorbehalten (siehe `LICENSE.txt`).

## Welche Datei für welches Gerät?

- **Windows:** `Fachinformatiker-Lernplattform-win-Setup.exe` herunterladen und starten. Das Programm ist nicht digital signiert. Erscheint „Der Computer wurde durch Windows geschützt“, auf „Weitere Informationen“ und dann „Trotzdem ausführen“ klicken.
- **Linux:** `Fachinformatiker-Lernplattform-A-1.48.0-AppImage.tar.gz` herunterladen und entpacken, dann `Fachinformatiker-Lernplattform.AppImage` doppelklicken. Die einzelne Datei `Fachinformatiker-Lernplattform.AppImage` braucht das Update im Programm; lädst du sie direkt, fehlt ihr das Recht „Als Programm ausführen“.
- **Android** (64-Bit, arm64-v8a): `Fachinformatiker-Lernplattform-A-1.48.0-android-arm64.apk` am Handy herunterladen und öffnen. Android fragt, ob der Browser Apps installieren darf.
- **macOS mit Apple-Chip (M1 bis M4):** `Fachinformatiker-Lernplattform-A-1.48.0-osx-arm64.pkg`. Nicht signiert: nach dem ersten Öffnen unter „Systemeinstellungen“ → „Datenschutz & Sicherheit“ „Dennoch öffnen“ wählen. Neue Versionen kommen danach über das Update im Programm („Optionen“ → „Updates“).
- **macOS mit Intel-Prozessor (macOS 14 oder neuer):** `Fachinformatiker-Lernplattform-A-1.48.0-osx-x64.pkg`. Nicht signiert: nach dem ersten Öffnen unter „Systemeinstellungen“ → „Datenschutz & Sicherheit“ „Dennoch öffnen“ wählen. Neue Versionen kommen danach über das Update im Programm („Optionen“ → „Updates“).
- Die übrigen Dateien (`.nupkg`, `RELEASES…`, `releases.*.json`) braucht das Update im Programm. Lizenzen der Fremdbestandteile: `THIRD_PARTY_NOTICES.txt` (Übersicht) und `THIRD_PARTY_LICENSES.txt` (volle Texte).

## Prüfsummen (SHA-256)

Vergleiche die Prüfsumme der heruntergeladenen Datei mit dieser Liste (Windows: `certutil -hashfile <Datei> SHA256`, Linux und macOS: `sha256sum <Datei>` bzw. `shasum -a 256 <Datei>`).

| Datei | Größe (Bytes) | SHA-256 |
|---|---:|---|
| `Probe-1.txt` | 8 | `84a1cacf88394c5158e1be0a32905a9700d1aae224d14302773d7e4d0d0e61e0` |
| `Probe-2.txt` | 8 | `9b282b9417c402d06fba3dafcfb2203a2d5d78452315544a6c9dd756f2db27ec` |

Release-Seite: https://github.com/papst2142-cmd/Fachinformatiker-Lernplattform/releases
