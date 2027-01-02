Fehlerbehebung: Die App lässt sich auf allen Geräten wieder sicher bedienen, zeigt nur die Bedienung, die wirklich angeschlossen ist, und führt aus Lernbereich und Spiel zurück zum Startbildschirm.

- Am Handy liegt kein Text und kein Knopf mehr unter der Kamera-Aussparung, im Hoch- und im Querformat. Der Rand daneben ist dunkel wie der Hintergrund der App.
- In allen Arkade-Spielen wirken Maus und Finger wieder auf die Knöpfe im Spiel. Bisher fing die App die Klicks ab, bevor sie das Spiel erreichten.
- Arkade-Spiele, die am Handy aus dem Hochformat gestartet werden, warten, bis das Bild quer steht, und sind dann ganz zu sehen. Der Knopf „Spielen“ ist wieder erreichbar.
- Hinweise und Tastenschilder zeigen nur noch die Bedienung, die wirklich benutzt wird: am Tablet ohne Tastatur die Finger-Bedienung statt Tasten wie WASD, am PC die Tasten und beim Spielen mit dem Controller dessen Knöpfe. Wechselt man mitten im Spiel, wechseln die Schilder sofort.
- Zurück zum Startbildschirm: Der Knopf „Spiel“ im Lernbereich führt jetzt zum Startbildschirm, von dort geht es ins Spiel oder in die Arkade. „Zurück“ im Spiel (das X oben rechts, die Zurück-Geste, die Escape-Taste oder am Controller „Zurück“) speichert und führt sofort zum Startbildschirm.
- Auf schwächeren Tablets passt die Stadt ihre Bildschärfe jetzt sanft in kleinen Schritten an, statt zwischen zwei Stufen hin und her zu springen. Die Bildrate bleibt voll, und die Eingabe reagiert schneller.
- Die Leistungsanzeige zeigt überall echte Werte, auch die Zahl der Dreiecke in der Kopfzeile. Der Lernteil schreibt seine Messdateien wieder.
- „Bericht senden“ nennt das Gerät wieder richtig: ein Tablet wird als Tablet gemeldet.
- Am PC schaltet die Taste F11 (oder die eigene Taste aus den Optionen) wieder überall zwischen Fenster und Vollbild um, auch in der Stadt und in den Arkade-Spielen. Strg+F öffnet auf jeder Lernseite wieder die Suche.
- Im Vollbild verlässt die Escape-Taste zuerst das Vollbild, im Lernbereich, in der Arkade-Liste und in der Stadt, wie in der alten App. In einem Arkade-Spiel öffnet Escape weiter die Pause.
- Am Handy im Querformat ragt der Startbildschirm nicht mehr unter die Navigationsleiste: Reicht der Platz nicht, lässt er sich wie die anderen Seiten rollen.
- Der Schalter „Vollbild“ in den Optionen zeigt wieder zuverlässig den richtigen Stand, auch nachdem die Optionen schon einmal geöffnet waren; die Suche nach Updates stört nicht mehr, wenn man die Seite währenddessen verlässt.
- Das ganze Programm lässt sich mit dem Controller bedienen: Startbildschirm, Arkade-Liste, Seitenleiste und alle Lernseiten. Das Steuerkreuz führt zu jedem Knopf, auch zu Kacheln, Listen, Antworten und zu Einträgen unten in langen Listen, und rollt die Seite mit; der Knopf „Handeln“ löst aus, „Zurück“ blättert zurück. Solange ein Fenster oder der Rundgang offen ist, bleibt die Auswahl darin. Der Rahmen um das gewählte Feld ist überall zu sehen, auch in der Seitenleiste, und erscheint nur bei Controller und Tastatur. In den Optionen lassen sich auch die Regler (Farben, Lautstärke, Empfindlichkeit) mit links und rechts verstellen und die Pfeile am Tagesziel erreichen.
- Das Dashboard stört nicht mehr, wenn man es verlässt, bevor es fertig geladen ist.
- Unter Linux startet das Spiel auch auf Rechnern ohne Tongerät. Die Diagnose nennt dann „Ton: kein Gerät“.
- Lernstand, Einstellungen und Spielstände bleiben erhalten.
- Updates laufen wie gewohnt über „Jetzt aktualisieren“.

### Herunterladen

**Fachinformatiker Lernplattform A 1.69.1**: privates Lernprogramm für die Ausbildung Fachinformatiker/in (Alphaversion „A“). Copyright Nico H, alle Rechte vorbehalten (siehe `LICENSE.txt`).

## Welche Datei für welches Gerät?

- **Windows:** `Fachinformatiker-Lernplattform-win-Setup.exe` herunterladen und starten. Das Programm ist nicht digital signiert. Erscheint „Der Computer wurde durch Windows geschützt“, auf „Weitere Informationen“ und dann „Trotzdem ausführen“ klicken.
- **Linux:** `Fachinformatiker-Lernplattform-A-1.69.1-AppImage.tar.gz` herunterladen und entpacken, dann `Fachinformatiker-Lernplattform.AppImage` doppelklicken. Die einzelne Datei `Fachinformatiker-Lernplattform.AppImage` braucht das Update im Programm; lädst du sie direkt, fehlt ihr das Recht „Als Programm ausführen“.
- **Android** (64-Bit, arm64-v8a): `Fachinformatiker-Lernplattform-A-1.69.1-android-arm64.apk` am Handy herunterladen und öffnen. Android fragt, ob der Browser Apps installieren darf.
- **macOS mit Apple-Chip (M1 bis M4):** `Fachinformatiker-Lernplattform-A-1.69.1-osx-arm64.pkg`. Nicht signiert: nach dem ersten Öffnen unter „Systemeinstellungen“ → „Datenschutz & Sicherheit“ „Dennoch öffnen“ wählen. Neue Versionen kommen danach über das Update im Programm („Optionen“ → „Updates“).
- **macOS mit Intel-Prozessor (macOS 14 oder neuer):** `Fachinformatiker-Lernplattform-A-1.69.1-osx-x64.pkg`. Nicht signiert: nach dem ersten Öffnen unter „Systemeinstellungen“ → „Datenschutz & Sicherheit“ „Dennoch öffnen“ wählen. Neue Versionen kommen danach über das Update im Programm („Optionen“ → „Updates“).
- Die übrigen Dateien (`.nupkg`, `RELEASES…`, `releases.*.json`) braucht das Update im Programm. Lizenzen der Fremdbestandteile: `THIRD_PARTY_NOTICES.txt` (Übersicht) und `THIRD_PARTY_LICENSES.txt` (volle Texte).

## Prüfsummen (SHA-256)

Vergleiche die Prüfsumme der heruntergeladenen Datei mit dieser Liste (Windows: `certutil -hashfile <Datei> SHA256`, Linux und macOS: `sha256sum <Datei>` bzw. `shasum -a 256 <Datei>`).

| Datei | Größe (Bytes) | SHA-256 |
|---|---:|---|
| `Probe-1.txt` | 8 | `84a1cacf88394c5158e1be0a32905a9700d1aae224d14302773d7e4d0d0e61e0` |
| `Probe-2.txt` | 8 | `9b282b9417c402d06fba3dafcfb2203a2d5d78452315544a6c9dd756f2db27ec` |

Release-Seite: https://github.com/papst2142-cmd/Fachinformatiker-Lernplattform/releases
