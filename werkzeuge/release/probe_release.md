Das neue Spiel (Darstellung „Godot (Test)“) kann jetzt fast alles, was das bisherige Spiel konnte, und läuft ruhiger. Nur die Zugreise in andere Städte fehlt noch; sie kommt in einer späteren Version.

- Die Stadt zeigt Fest und Jahreszeit des heutigen Datums: Schnee im Winter, Weihnachtsschmuck nur im Dezember, in Innenräumen immer Sommerlicht.
- Orte, die du im Spiel freigespielt hast, stehen auch in der Stadt; ändert sich etwas, wechselt die Stadt ohne Ladebild.
- Der Name des Stadtteils erscheint als Schild, wie im bisherigen Spiel.
- Der Hinweis zum Umbau am Kartonstapel erscheint wie gewohnt einmal und liegt immer neben dem Stapel, nie darüber.
- Ein Bildschirmleser liest Hinweise, Haltungen und Fenster des Spiels vor.
- Die Option „Grafik an Wärme und Last anpassen“ gilt auch im neuen Spiel: bei Dauerlast senkt es Auflösung und Bildrate.
- Schriftgröße und Farbwelt der Optionen gelten im Spiel; das Schild unter den Haltungs-Knöpfen bleibt auch bei großer Schrift lesbar.
- Ton und Musik spielen auch im neuen Spiel, auch deine eigenen Lieder als MP3 oder FLAC.
- Deine eigene Anordnung der Knöpfe aus den Optionen gilt auch im Spiel; kleine Symbole sehen aus wie in der App.
- Durch Häuser hindurchsehen ruckelt auf Handys und Tablets mit Mali-, Adreno- oder PowerVR-Grafik nicht mehr so stark.
- Das erste Bild nach dem Start hängt nicht mehr fast eine Sekunde, und beim ersten Losgehen ruckelt es nicht mehr, weil die Grafik vorher vorbereitet wird.
- Die Stadt wird in Stadtteile geteilt und nur rund um deine Figur gebaut. Ab dem zweiten Start lädt sie aus einem Zwischenspeicher und steht deutlich schneller.
- Weniger kurze Hänger beim Gehen, weil Vorbereitungen im Hintergrund mit niedrigem Vorrang laufen.
- Direkt nach dem Start können einzelne Schritte an der Tafel etwas länger dauern, solange im Hintergrund noch vorbereitet wird.
- Lernstand und Spielstände bleiben erhalten.

### Herunterladen

**Fachinformatiker Lernplattform A 1.66.0**: privates Lernprogramm für die Ausbildung Fachinformatiker/in (Alphaversion „A“). Copyright Nico H, alle Rechte vorbehalten (siehe `LICENSE.txt`).

## Welche Datei für welches Gerät?

- **Windows:** `Fachinformatiker-Lernplattform-win-Setup.exe` herunterladen und starten. Das Programm ist nicht digital signiert. Erscheint „Der Computer wurde durch Windows geschützt“, auf „Weitere Informationen“ und dann „Trotzdem ausführen“ klicken.
- **Linux:** `Fachinformatiker-Lernplattform-A-1.66.0-AppImage.tar.gz` herunterladen und entpacken, dann `Fachinformatiker-Lernplattform.AppImage` doppelklicken. Die einzelne Datei `Fachinformatiker-Lernplattform.AppImage` braucht das Update im Programm; lädst du sie direkt, fehlt ihr das Recht „Als Programm ausführen“.
- **Android** (64-Bit, arm64-v8a): `Fachinformatiker-Lernplattform-A-1.66.0-android-arm64.apk` am Handy herunterladen und öffnen. Android fragt, ob der Browser Apps installieren darf.
- **macOS mit Apple-Chip (M1 bis M4):** `Fachinformatiker-Lernplattform-A-1.66.0-osx-arm64.pkg`. Nicht signiert: nach dem ersten Öffnen unter „Systemeinstellungen“ → „Datenschutz & Sicherheit“ „Dennoch öffnen“ wählen. Neue Versionen kommen danach über das Update im Programm („Optionen“ → „Updates“).
- **macOS mit Intel-Prozessor (macOS 14 oder neuer):** `Fachinformatiker-Lernplattform-A-1.66.0-osx-x64.pkg`. Nicht signiert: nach dem ersten Öffnen unter „Systemeinstellungen“ → „Datenschutz & Sicherheit“ „Dennoch öffnen“ wählen. Neue Versionen kommen danach über das Update im Programm („Optionen“ → „Updates“).
- Die übrigen Dateien (`.nupkg`, `RELEASES…`, `releases.*.json`) braucht das Update im Programm. Lizenzen der Fremdbestandteile: `THIRD_PARTY_NOTICES.txt` (Übersicht) und `THIRD_PARTY_LICENSES.txt` (volle Texte).

## Prüfsummen (SHA-256)

Vergleiche die Prüfsumme der heruntergeladenen Datei mit dieser Liste (Windows: `certutil -hashfile <Datei> SHA256`, Linux und macOS: `sha256sum <Datei>` bzw. `shasum -a 256 <Datei>`).

| Datei | Größe (Bytes) | SHA-256 |
|---|---:|---|
| `Probe-1.txt` | 8 | `84a1cacf88394c5158e1be0a32905a9700d1aae224d14302773d7e4d0d0e61e0` |
| `Probe-2.txt` | 8 | `9b282b9417c402d06fba3dafcfb2203a2d5d78452315544a6c9dd756f2db27ec` |

Release-Seite: https://github.com/papst2142-cmd/Fachinformatiker-Lernplattform/releases
