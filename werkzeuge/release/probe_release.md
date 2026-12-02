Die Stadt läuft auf warmen oder ausgelasteten Geräten gleichmäßiger, und jedes Gerät bekommt eine passende Grafikstufe.

- Wird das Gerät heiß oder schafft es die Bilder nicht mehr, zeichnet das Spiel die Stadt für eine Weile mit 75 % Auflösung, bei großer Hitze auch mit höchstens 30 Bildern je Sekunde. Danach gilt wieder die gewählte Stufe. Knöpfe und Schrift bleiben immer scharf.
- In den Optionen unter Grafik gibt es dafür den Schalter „Bei Wärme oder Last automatisch anpassen“. Er ist am Anfang eingeschaltet.
- Einige bekannte Geräte bekommen beim ersten Start eine feste Grafikstufe: Galaxy S24 Ultra Hoch, Tab 12 Pro Mittel, Galaxy Tab A8, Galaxy Tab A9+ und Lenovo Tab Niedrig. Hat das Programm die Stufe bisher selbst gewählt, stellt es sie nach dem Update einmal nach dieser Liste neu ein. Eine selbst gewählte Stufe bleibt immer.
- Der Verkehr und das Nachladen der Stadt legen je Bild weniger neuen Speicher an. Das Programm muss dadurch seltener aufräumen.
- Der Problembericht nennt, ob die Grafikstufe automatisch gewählt wurde, wie viele Bilder im Takt kamen und wann die Anpassung an Wärme oder Last umgeschaltet hat.
- Lernstand und Spielstände bleiben erhalten.

### Herunterladen

**Fachinformatiker Lernplattform A 1.43.0**: privates Lernprogramm für die Ausbildung Fachinformatiker/in (Alphaversion „A“). Copyright Nico H, alle Rechte vorbehalten (siehe `LICENSE.txt`).

## Welche Datei für welches Gerät?

- **Windows:** `Fachinformatiker-Lernplattform-win-Setup.exe` herunterladen und starten. Das Programm ist nicht digital signiert. Erscheint „Der Computer wurde durch Windows geschützt“, auf „Weitere Informationen“ und dann „Trotzdem ausführen“ klicken.
- **Linux:** `Fachinformatiker-Lernplattform-A-1.43.0-AppImage.tar.gz` herunterladen und entpacken, dann `Fachinformatiker-Lernplattform.AppImage` doppelklicken. Die einzelne Datei `Fachinformatiker-Lernplattform.AppImage` braucht das Update im Programm; lädst du sie direkt, fehlt ihr das Recht „Als Programm ausführen“.
- **Android** (64-Bit, arm64-v8a): `Fachinformatiker-Lernplattform-A-1.43.0-android-arm64.apk` am Handy herunterladen und öffnen. Android fragt, ob der Browser Apps installieren darf.
- **macOS mit Apple-Chip (M1 bis M4):** `Fachinformatiker-Lernplattform-A-1.43.0-osx-arm64.pkg`. Nicht signiert: nach dem ersten Öffnen unter „Systemeinstellungen“ → „Datenschutz & Sicherheit“ „Dennoch öffnen“ wählen. Neue Versionen kommen danach über das Update im Programm („Optionen“ → „Updates“).
- **macOS mit Intel-Prozessor (macOS 14 oder neuer):** `Fachinformatiker-Lernplattform-A-1.43.0-osx-x64.pkg`. Nicht signiert: nach dem ersten Öffnen unter „Systemeinstellungen“ → „Datenschutz & Sicherheit“ „Dennoch öffnen“ wählen. Neue Versionen kommen danach über das Update im Programm („Optionen“ → „Updates“).
- Die übrigen Dateien (`.nupkg`, `RELEASES…`, `releases.*.json`) braucht das Update im Programm. Lizenzen der Fremdbestandteile: `THIRD_PARTY_NOTICES.txt` (Übersicht) und `THIRD_PARTY_LICENSES.txt` (volle Texte).

## Prüfsummen (SHA-256)

Vergleiche die Prüfsumme der heruntergeladenen Datei mit dieser Liste (Windows: `certutil -hashfile <Datei> SHA256`, Linux und macOS: `sha256sum <Datei>` bzw. `shasum -a 256 <Datei>`).

| Datei | Größe (Bytes) | SHA-256 |
|---|---:|---|
| `Probe-1.txt` | 8 | `84a1cacf88394c5158e1be0a32905a9700d1aae224d14302773d7e4d0d0e61e0` |
| `Probe-2.txt` | 8 | `9b282b9417c402d06fba3dafcfb2203a2d5d78452315544a6c9dd756f2db27ec` |

Release-Seite: https://github.com/papst2142-cmd/Fachinformatiker-Lernplattform/releases
