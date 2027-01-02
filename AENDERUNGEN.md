# Änderungen

## A 1.69.1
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

## A 1.69.0
Die Arkade in der Startübersicht ist jetzt ein fester Bereich der App: alle sechs Arkade-Spiele lassen sich am PC, Tablet und Handy starten und wieder verlassen.

- In der Arkade stehen weiter alle sechs Spiele: Neustart, Lichtleiter, Laternenwacht, Schweiß, Stahl und Mechs, Pfade von Aeterna und Die Drachen. Der Hinweis „Testfassung“ auf einer Karte verschwindet, sobald ein Spiel ohne bekannten Mangel fertig geprüft ist. Heute tragen ihn noch alle sechs.
- Die Liste der Arkade passt auf jede Fenstergröße: am PC sind auch bei kleinem Fenster und großer Anzeige alle Knöpfe „Spielen“ sichtbar oder per Rollen erreichbar, am Handy liegen die Kopfzeile „Arkade“ und „Zurück“ nie unter der Kamera-Aussparung.
- Richtigstellung zu A 1.68.4: Die Zurück-Geste am Handy und Tablet führt während eines Arkade-Spiels zurück zur Arkade-Liste (nicht in die Pause des Spiels, wie dort beschrieben).
- Lernstand, Einstellungen und Spielstände bleiben erhalten.
- Updates laufen wie gewohnt über „Jetzt aktualisieren“.

## A 1.68.4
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

## A 1.68.3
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
- Öffnet sich die Bildschirmtastatur, legt sie sich wie früher über den unteren Teil des Bildschirms: die untere Leiste, am Tablet die Seitenleiste und die Seite bleiben stehen, wie sie sind.
- Am Handy und am Tablet lässt sich jede Seite wieder an jeder Stelle mit dem Finger hoch und runter wischen, auch über Karten, Knöpfen und Listen, wie früher. Ein kurzes Tippen löst weiter den Knopf aus, ein Wischen über einem Knopf nicht.
- Lernstand, Einstellungen und Spielstände bleiben erhalten.
- Updates laufen wie gewohnt über „Jetzt aktualisieren“.

## A 1.68.2
Fehlerbehebung: unser eigenes Symbol ist zurück, und am Handy läuft die Lernplattform wieder im Hochformat und groß genug wie früher.

- Das Programm zeigt wieder das Symbol der Lernplattform (den bunten Ring) statt des Symbols der Spiel-Engine: auf dem Startbildschirm und in der App-Liste am Handy, beim Programmstart am Handy, in der Taskleiste und im Startmenü unter Windows, im Fenster unter Linux und im Dock am Mac.
- Am Handy und am Tablet war seit der Umstellung auf ein Programm alles viel zu klein, weil die Bildschirmdichte des Geräts nicht beachtet wurde. Jetzt sind Schrift, Knöpfe und Karten wieder so groß wie früher in der App.
- Auf dem Startbildschirm am Handy im Hochformat stehen die Auswahl-Karten (Lernen, Spielen, Arkade) jetzt untereinander über die ganze Breite und sind gut mit dem Daumen zu treffen. Im Querformat, am Tablet und am PC stehen sie wie bisher nebeneinander, wenn Platz ist.
- Am Handy startet die Lernplattform wieder im Hochformat und dreht sich mit dem Gerät, wie früher in der App. Die Systemleisten oben und unten sind wieder sichtbar, und kein Text und kein Knopf liegt mehr unter der Kamera vorn im Bildschirm. Der Schalter „Vollbild“ in den Optionen blendet die Leisten wie früher aus; auch dann bleibt die Kamera frei.
- Die Stadt und die Arkade-Spiele laufen wie bisher quer im Vollbild. Beim Zurückgehen in die Lernplattform dreht das Handy wieder ins Hochformat.
- Am Tablet bleibt die Lernplattform quer und sieht aus wie am PC.
- Lernstand, Einstellungen und Spielstände bleiben erhalten.
- Updates laufen wie gewohnt über „Jetzt aktualisieren“.

## A 1.68.1
Fehlerbehebung: auch am Mac sind Lernplattform und Spiel jetzt ein einziges Programm.

- Am Mac, mit Apple-Chip und mit Intel-Prozessor, gibt es jetzt wie unter Windows, Linux und Android nur noch ein Programm: Lernen, Prüfungen und das Spiel laufen im selben Fenster. Die Seiten sehen aus wie auf den anderen Systemen.
- Auf Macs mit Intel-Prozessor stürzte das Spiel beim ersten Start ab und startete erst beim zweiten Versuch mit der älteren Grafikschnittstelle OpenGL. Jetzt startet es dort gleich mit OpenGL, ohne Absturz.
- Das Programm bleibt an seinem Platz im Ordner „Programme“ des Benutzers und behält seinen Namen „Fachinformatiker Lernplattform“.
- Lernstand, Einstellungen und Spielstände bleiben erhalten.
- Updates laufen wie gewohnt über „Jetzt aktualisieren“.
- Auf allen Systemen: Bei sehr großer Schrift wird ein langes Wort in einer Antwort der Übungsfragen nicht mehr mitten im Wort getrennt. Passt es nicht in die Zeile, wird nur diese Antwort etwas kleiner geschrieben, wie schon die Frage.

## A 1.68.0
Große Umstellung: Lernplattform und Spiel sind jetzt ein einziges Programm.

- Unter Windows, Linux und Android gibt es nur noch ein Programm: Lernen, Prüfungen und das Spiel laufen im selben Fenster. Die Seiten sehen aus wie bisher (gleiche Reihenfolge, Texte, Farben, Hell und Dunkel, schmaler Aufbau am Handy). Wo ein Baustein jetzt etwas anders aussieht, etwa ein Regler oder eine Bildlaufleiste, ist das gewollt.
- Der Wechsel zwischen Lernen und Stadt geht schneller, weil kein zweites Programm mehr startet. Beim Wechsel in die Stadt erscheint das Startbild sofort, ohne kurz die Lernseite zu zeigen.
- Am Mac bleibt es bei dieser Version noch beim bisherigen Aufbau.
- Spiel: das Spiel-Handy öffnet und schließt schneller, die runden Knöpfe und die Sticks kosten weniger Grafikleistung, Ortsschilder stimmen nach einer Zugfahrt.
- Ein seltener Fehler beim Aufbau der Stadt (fehlende Häuser oder ein Absturz) ist an der Ursache behoben.
- Beim Schließen des Spiels kurz nach dem Start blieb das Fenster manchmal hängen. Das ist an der Ursache behoben: das Spiel räumt jetzt erst alles ab und beendet sich danach sauber.
- Lernstand, Einstellungen und Spielstände bleiben erhalten.
- Updates laufen wie gewohnt über „Jetzt aktualisieren“; am Handy kommt das neue Paket mit demselben Schlüssel.

## A 1.67.9
Verbesserung: das Durchsehen durch Häuser ist neu gebaut, die Messungen dafür sind wieder entfernt.

- Steht ein Haus zwischen Kamera und Spielfigur, wird es wie bisher gitterartig durchsichtig. Das Gitter sieht genauso aus wie vorher, wird aber auf eine andere Art gezeichnet: die Grafik rechnet das Haus jetzt so, wie es die Spiel-Engine Godot für Durchsichtiges vorsieht, statt einzelne Bildpunkte wegzuwerfen. Das soll Tablets und Handys mit schwächerer Grafik beim Durchsehen weniger ausbremsen.
- Die zusätzlichen Messungen der Version A 1.67.8 (Grafik-Zeit je Bild, wechselnde Zeichenarten beim Durchsehen, die Anzeige „Messung Durchsicht“ oben im Bild) sind entfernt. Sie haben das Spiel selbst gebremst.
- Ohne Durchsicht läuft das Spiel damit wieder wie in A 1.67.7.
- Lernstand und Spielstände bleiben erhalten.

## A 1.67.8
Messversion: das Spiel misst jetzt genauer, was das Durchsehen durch Häuser auf dem Tablet kostet.

- Auf Handy und Tablet misst das Spiel zusätzlich, wie lange die Grafik selbst für jedes Bild braucht. Bisher war dort nur die Arbeit des Prozessors messbar.
- Für jedes Durchsehen vergleicht die Messung jetzt mit den Sekunden kurz davor am selben Ort, ohne Durchsicht. So zeigt sich ehrlich, wie viel das Durchsehen allein kostet.
- Im Spiel ändert sich nichts Sichtbares; die Messung bremst das Spiel nicht.
- So hilfst du bei der Messung am Tablet: Spiel starten und ein bis zwei Minuten draußen spielen. Dabei mehrmals zu einem Haus gehen und hinsehen, bis oben „Messung Durchsicht AN“ steht, etwa 10 Sekunden stehen bleiben, dann wegsehen, bis „AUS“ steht. Danach zurück zur Lernplattform und „Bericht senden“.
- Lernstand und Spielstände bleiben erhalten.

## A 1.67.7
Fehlerbehebung: Spiel und Stadtbau beenden sich wieder zuverlässig.

- Unter Windows und Linux blieb das Spiel manchmal hängen, wenn man es kurz nach dem Start schloss (über das X des Fensters oder „Zurück zur App“): das Fenster blieb stehen und das Programm lief im Hintergrund weiter. Grund war ein Fehler in der Spiel-Engine Godot, wenn die Grafikkarte noch Vorarbeit erledigte. Spiel und Stadtbau warten jetzt kurz, bis diese Vorarbeit fertig ist, und beenden sich dann sauber.
- Zusätzlich räumt das Programm vor dem Beenden seinen Speicher auf, damit es beim Schließen nicht abstürzen kann.
- Das Beenden dauert dadurch höchstens einen kaum merklichen Augenblick länger.
- Lernstand und Spielstände bleiben erhalten.

## A 1.67.6
Messversion: die Probe des künftigen Lernteils lässt sich jetzt sicher wieder verlassen, und ihre Messwerte gehen nicht mehr verloren.

- Oben rechts auf jeder Seite der Probe steht der Knopf „Zurück zur App“. Ein Druck beendet die Probe, und die gewohnte App ist sofort wieder da.
- „Programm beenden“ in der Seitenleiste der Probe beendet sie ebenso.
- „← Zurück“ oben und die Zurück-Geste gehen wie in der App eine Seite zurück; auf dem Startbildschirm „Lernen | Spielen“ beenden sie die Probe.
- Die Probe sichert ihre Messwerte schon während der Benutzung alle paar Sekunden. Auch wenn sie einmal hart beendet werden muss, stehen Startzeiten, Bilder je Sekunde und die Bildzeiten beim Scrollen danach in „Bericht senden“.
- Die App selbst, das Spiel und der Lernstand bleiben unverändert.

## A 1.67.5
Neu im Spiel: Steuern mit einem Controller (Gamepad), frei belegbar.

- Ein angesteckter Controller (zum Beispiel für Xbox oder PlayStation) steuert jetzt das Spiel: der linke Stick lässt die Figur gehen, der rechte bewegt die Kamera. Die Sticks lassen sich tauschen.
- Ab Werk belegt: A = Handlung hier (Tür, Bus, Gegenstand), B = Zurück, X = Springen, Y = Hinweis, Schulter links und rechts = drehen, Start = Aufträge öffnen, Abzug links = näher heran, Abzug rechts = weiter weg, linken Stick drücken = ducken und wieder aufstehen, rechten Stick drücken = Ich-Sicht ein und aus.
- Jeden Knopf kannst du selbst belegen: in der Übersicht des Spiels unter „Steuerung“ auf „Controller belegen“, bei einer Aufgabe „Belegen“ wählen und den gewünschten Knopf drücken. „Zurücksetzen“ stellt die Belegung ab Werk wieder her. Die Seite lässt sich auch mit dem Controller bedienen (Steuerkreuz wählt, A drückt, B geht zurück).
- In den Optionen der Lernplattform steht unter der Tastenbelegung, wie der Controller gerade belegt ist, mit einem Knopf zum Zurücksetzen.
- Lässt das Spiel den Fokus los, öffnet sich das Handy oder wird der Controller abgezogen, bleibt kein Knopf „hängen“.
- „Bericht senden“ misst jetzt zusätzlich, wie viel Arbeit das Bild kostet. Die Messung beim Durchsehen durch Häuser bleibt: die kleine Anzeige oben im Bild zeigt weiter, welche Zeichenart gerade läuft.
- So hilfst du bei der Messung am Tablet: Spiel starten, draußen zu einem Haus gehen und hinsehen, bis oben „Messung Durchsicht AN“ steht, etwa 10 Sekunden stehen bleiben, dann wegsehen, bis „AUS“ steht. Das wiederholen, bis die Anzeige jeden Weg (zum Beispiel „von 5“) mindestens zwei Mal gezeigt hat. Ist ein Controller da: anstecken, gehen, umsehen und in „Controller belegen“ einen Knopf umbelegen und ausprobieren. Danach zurück zur Lernplattform und „Bericht senden“.
- Lernstand und Spielstände bleiben erhalten.

## A 1.67.4
Messversion: eine Probe des Lernteils, wie er künftig aussehen soll, zum Ausprobieren auf dem eigenen Gerät.

- Unter „Optionen“ → „Grafik“ gibt es den neuen Knopf „Probe: Lernen in Godot (Messung)“. Er öffnet einen Startbildschirm „Lernen | Spielen“ und von dort die Prüfungsfragen, wie sie künftig gezeigt werden, mit einem Feld für eine eigene Antwort.
- Die Probe liest deinen Lernstand nur und speichert nichts. Mit der Zurück-Taste endest du sie; Startzeiten und Bilder je Sekunde stehen danach in „Bericht senden“.
- Ausgewählte Antworten zeigen in der Probe die Systemfarbe deines Geräts, wie die App.
- Die App selbst, das Spiel und der Lernstand bleiben unverändert.

## A 1.67.3
Kleine Fehlerbehebung im gemeinsamen Teil mit dem Stadtbau-Werkzeug.

- Welche Tannen-Form ein Baum bekommt, hängt jetzt nur noch von seiner Sorte ab und nicht mehr davon, wie viele Bäume anderer Sorten es in der Stadt gibt. Das Werkzeug kann eine Änderung an einem Haus dadurch schneller zeigen.
- Im Spiel sieht die Stadt aus wie bisher.
- Lernstand und Spielstände bleiben erhalten.

## A 1.67.2
Fehlerbehebung im Spiel auf Handy und Tablet: die Steuerung mit den Fingern bleibt nicht mehr hängen.

- Der Daumen auf dem Stick lässt die Figur wieder gehen, auch wenn vorher ein anderer Finger auf dem Bild lag, während sich das Handy öffnete, das Spiel geladen hat oder eine Systemgeste (zum Beispiel vom Rand wischen) dazwischenkam. Vorher konnte sich die Figur danach gar nicht mehr bewegen, und zwei Daumen haben nur noch gezoomt.
- Die runden Knöpfe (Auge, Handy, Hineingehen, Haltungen) reagieren jetzt auch, wenn schon ein Daumen auf dem Stick liegt.
- Hältst du den Daumen kurz still auf dem Stick, bleibt der Stick, wie er ist.
- Nach einer Zugreise und nach dem Wechsel des Platzes folgt die Kamera der Figur in der neuen Stadt, und Antippen und Hineingehen wirken dort.
- „Bericht senden“ zeigt die Werte des Spiels jetzt vollständig und misst zusätzlich die Bedienung mit den Fingern. Wird ein Bericht doch einmal zu lang, endet er an einer ganzen Zeile mit einem Hinweis, statt mitten im Wort abzubrechen.
- Lernstand und Spielstände bleiben erhalten.

## A 1.67.1
Fehlerbehebungen im Spiel: Wartende an Festtagen, Gehwege an Ostern und gleichmäßigere Bilder in großen Städten.

- An Festtagen (zum Beispiel Weihnachten) stimmt das Bild jetzt auch, wenn das Spiel am Abend startet und danach der Tag beginnt: die Leute an den Haltestellen und die Namen der Häuser sind wieder da.
- An Ostern sind die Gehwege wieder grau. Vorher hat ein buntes Osterei die Gehwege in seiner Nähe rosa oder orange gefärbt.
- Die hellen Leisten auf dem Dach des Kaufhauses haben jetzt gerade, geschlossene Kanten und fransen nicht mehr aus. Dieselbe Stelle ist auch an vier weiteren Häusern behoben.
- Hat ein Haus im Stadtbau-Werkzeug eine eigene Fassadenfarbe bekommen, ist sie im Spiel jetzt zu sehen, und die Struktur der Wand (Putz, Ziegel) bleibt.
- Beim Laden sehr großer Städte gibt es kürzere Hänger. Außerdem ist eine kleine Lücke im Boden der Stadt geschlossen.
- Die Messfassung aus A 1.67.0 bleibt noch: Beim Durchsehen durch Häuser wechselt das Spiel die Zeichenart, und die kleine Anzeige oben im Bild nennt sie. Beides kommt erst heraus, wenn das langsame Durchsehen behoben ist.
- Lernstand und Spielstände bleiben erhalten.

## A 1.67.0
Das Spiel läuft jetzt nur noch in der neuen Darstellung (Godot), mit Zugreise in andere Städte.

- Mit dem Zug fährst du wieder in andere Städte und zurück: am Bahnhof steht der Fahrplan, Städte aus Inhaltspaketen kannst du dort laden und suchen.
- Das alte Spiel ist entfernt. Die Wahl der Darstellung in den Optionen entfällt; der Knopf „Spiel“ startet immer das neue Spiel. Das Paket für den PC wird dadurch deutlich kleiner.
- Fehlt dem Gerät die nötige 3D-Grafik, sagt ein Hinweis, warum das Spiel nicht startet und wo du es in den Optionen nachsehen kannst.
- Bei der Grafikstufe „Eigene“ übernimmt das Spiel deine einzelnen Grafikwerte; die festen Stufen bleiben, wie sie sind. Die Anzeige der Belastung kommt jetzt aus dem Spiel selbst.
- „Bericht senden“ behält die Gründe, aus denen Android das Spiel beendet hat, auch über mehrere Starts hinweg.
- Messfassung (nur in dieser Version): Beim Durchsehen durch Häuser misst das Spiel nacheinander mehrere Zeichenarten, bei jedem neuen Hinsehen die nächste. Eine davon ist neu: ein „Guckloch“, das nur einen Kreis um deine Figur durchsichtig macht. Oben im Bild steht dabei, welche Art gerade misst, und wie viele Bilder pro Sekunde das Spiel zeigt. Bei „Bericht senden“ steht für jede Art, wie flüssig das Bild war und wie schnell es sich nach dem Wegsehen erholt. Die Anzeige kommt in der nächsten Version wieder heraus.
- Lernstand und Spielstände bleiben erhalten.

## A 1.66.3
Fehlersuche: „Bericht senden“ nennt auf Android Grund und Stelle eines Absturzes des Spiels.

- Schließt sich das neue Spiel (Darstellung „Godot (Test)“) ohne Meldung, zeigt der Bericht den Grund, den Android aufgezeichnet hat, zum Beispiel Speichermangel oder einen Absturz, dazu den Speicherverbrauch. Bei einem Absturz steht dort auch die Stelle im Programm, an der er passierte. Behoben ist der Absturz damit noch nicht: Der Bericht hilft, die Ursache zu finden.
- Lernstand und Spielstände bleiben erhalten.

## A 1.66.2
Das neue Spiel (Darstellung „Godot (Test)“) läuft jetzt mit der neueren Spiel-Grundlage Godot 4.8 statt 4.6.3.

- Das Spiel sieht genauso aus und verhält sich genauso wie bisher. Die Tastenkombination Alt+Enter schaltet wie bisher nicht ins Vollbild.
- Auf dem Mac enthält das Spiel jetzt nur noch den Teil für den eigenen Prozessor (Apple-Chip oder Intel). Der Spielteil braucht dafür mindestens macOS 13 auf Macs mit Apple-Chip und macOS 11 auf Intel-Macs; die Lernplattform selbst setzt auf Intel-Macs weiter macOS 14 voraus.
- Intel-Macs, bei denen Vulkan abstürzt, starten das Spiel automatisch mit OpenGL. Die Lernplattform merkt sich das; der Grund steht im Fehlerbericht („Bericht senden“).
- Lernstand und Spielstände bleiben erhalten.

## A 1.66.1
Im neuen Spiel (Darstellung „Godot (Test)“) hängt das Bild nicht mehr, wenn zum ersten Mal ein Haus durchsichtig wird.

- Auf Handys und Tablets mit Mali-, Adreno- oder PowerVR-Grafik bereitet das Spiel jetzt kurz nach dem Start auch die Grafik vor, die es nur beim Durchsehen durch Häuser braucht. Vorher wurde sie erst beim ersten durchsichtigen Haus vorbereitet, und das Bild stand dabei kurz still.
- Durch Häuser hindurchsehen sieht genauso aus wie bisher.
- Für eine Messung auf schwächeren Tablets wechselt das Spiel beim Durchsehen alle 10 Sekunden still zwischen vier gleich aussehenden Zeichenarten. Bei „Bericht senden“ steht für jede Art, wie flüssig das Bild war; daran sehen wir, welche am schnellsten ist. Das Bild sieht dabei immer gleich aus.
- Der Bericht zeigt für die ersten 30 Sekunden im Spiel, wo die Zeit bei einem stockenden Bild bleibt.
- Lernstand und Spielstände bleiben erhalten.

## A 1.66.0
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

## A 1.65.0
Im neuen Spiel (Darstellung „Godot (Test)“) mischst du deine Kleidung jetzt frei, und im Kaufhaus gibt es einzelne Stücke.

- Am Kleiderschrank wählst du für Oberteil, Hose oder Rock und Schuhe je ein Stück aus deinem Schrank, zum Beispiel den Pullover zur Anzughose oder die Jacke zum Rock. Eine drehende Figur zeigt dir vorher, wie es aussieht. Ein Kleid ist Oberteil und Rock in einem; Bauer und Waldläufer trägst du weiter als ganzes Outfit. Mit „Ganzes Outfit anziehen“ ziehst du ein gekauftes Outfit mit einem Knopf wieder komplett an.
- Die Stücke deiner gekauften Outfits liegen einzeln im Schrank, in ihren Farben. Jedes Stück zeigt seine Farbe. Stücke, die noch nicht sauber zusammenpassen, sind gesperrt; der Grund nennt das Stück, zum Beispiel „der Rock sticht am Bund durch“.
- Im Kaufhaus gibt es neben den ganzen Outfits einzelne Stücke zum anteiligen Preis (Oberteil, Hose oder Rock, Schuhe), mit freier Farbwahl. Die ganzen Outfits kosten so viel wie bisher.
- Farben heißen richtig: ein helles Rot heißt nicht mehr Rosa, ein dunkles Blau heißt Marineblau.
- Die drehende Figur im Kaufhaus und am Kleiderschrank zeigt dir die Vorderseite und dreht sich nur ein Stück hin und her, statt dir lange den Rücken zu zeigen.
- Der Lernteil ist am Mac schneller.
- Lernstand und Spielstände bleiben erhalten; gekaufte Kleidung, Outfits und Farben bleiben, wie sie waren.

## A 1.64.0
Im neuen Spiel (Darstellung „Godot (Test)“) gibt es im Kaufhaus ganze Outfits mit freier Farbwahl, und Haar und Kleidung sehen besser aus.

- Im Kaufhaus kaufst du ganze Outfits (zum Beispiel Anzug, Hemd mit Hose, Kleid) und wählst für jedes Teil die Farbe selbst. Jede gekaufte Farbe hängt als eigenes Stück im Kleiderschrank; anziehen kannst du sie dort.
- Deine schon gekauften Kleidungsstücke bleiben: T-Shirts, Hemden, Hosen, Jacken, Mäntel, Schuhe, Kleider und Röcke trägst du jetzt als passendes Outfit in ihrer Farbe. Das Kaufhaus bietet sie weiter zum alten Preis an.
- Jede gewählte Farbe sieht im Spiel so aus wie gewählt: Haut, Haar, Bart und Kleidung (Weiß ist weiß, Gelb ist gelb), bei deiner Figur und bei den Leuten in der Stadt.
- Säume von Pullover, Hemd und Hose laufen gerade statt gezackt, die Hose reicht bis in den Schuh, und unter Jacke und Hemd sticht nichts mehr durch.
- Unter Rock und Kleid ist die Radlerhose im Stehen und Gehen nicht mehr zu sehen.
- Bei kurzen und langen Frisuren bedeckt das Haar unter der Kapuze die Stirn jetzt etwas weiter nach unten, mit einer ruhigen, geraden Kante. Unter der Kapuze gibt es keine einzelnen Haar- oder Hautflecken mehr.
- Bei den Frisuren mit Zopf hängen nur noch die echten Strähnen in die Stirn, ohne einfarbige Flecken dazwischen.
- Neuer Schalter in den Optionen: „Kamera wackelt in der Ich-Sicht beim Laufen“. Ausgeschaltet bleibt die Kamera beim Laufen ruhig. Im Spiel-Handy lässt sich jede Seite an jeder Stelle wischen.
- Lernstand und Spielstände bleiben erhalten.

## A 1.63.0
Im neuen Spiel (Darstellung „Godot (Test)“) läuft die Figur schneller, die Ich-Sicht ist ruhiger und die Handy-Karte öffnet ohne Hänger.

- Joggen ist doppelt so schnell wie bisher (6 m/s). Die Beine laufen dabei passend zum Tempo, beim schnellen Laufen mit weiten Schritten wie beim Rennen.
- Ein Spieltag dauert 24 Minuten, wenn die Figur die ganze Zeit joggt. Die Uhr im Spiel läuft mit dem Weg der Figur: wer nur geht, braucht für einen Tag länger.
- Ich-Sicht: Die Kamera dreht jetzt die ganze Figur mit. Haare, Kopf oder Kapuze kommen nicht mehr ins Bild, beim Blick nach unten siehst du den eigenen Körper.
- Unter der Kapuze endet das Haar an der Stirn in einem natürlichen Bogen statt mit einer geraden Kante.
- Die Karte im Spiel-Handy öffnet auch beim ersten Mal ohne spürbares Warten, weil die Busabfahrten schon vorher berechnet werden.
- Der Fehlerbericht zeigt für das neue Spiel mehr Einzelheiten (zum Beispiel, wie oft Häuser vor der Figur durchsichtig waren), damit Ruckler genauer gefunden werden.
- Lernstand und Spielstände bleiben erhalten.

## A 1.62.0
Im neuen Spiel (Darstellung „Godot (Test)“) sind die Spielfigur und die Leute in der Stadt jetzt echte 3D-Figuren statt einfacher Säulen.

- Die Spielfigur ist ein Mann oder eine Frau mit Frisur, Haarfarbe und Kleidung. Haarfarbe und Frisur wählst du beim Anlegen der Figur; die Haarfarbe ist frei wählbar.
- Die Figur geht, joggt, sitzt und liegt mit natürlichen Bewegungen. Im Stehen steht sie entspannt und atmet.
- Die Leute in der Stadt sind ebenfalls 3D-Figuren mit natürlichen Haarfarben.
- Betten sind länger (Matratze 2,00 m), damit eine Figur mit gestreckten Beinen darin liegt. Einzelbetten sind 0,90 m, Doppelbetten 1,40 m breit.
- Ein Spieltag dauert jetzt 24 Minuten reines Gehen, passend zum neuen Gehtempo.
- Lernstand und Spielstände bleiben erhalten.

## A 1.61.0
Innerer Umbau der neuen Spiel-Darstellung als Vorbereitung für das Stadtbau-Werkzeug. Sichtbar ändert sich nichts.

- Der Teil des neuen Spiels, der die Stadt zeichnet (Häuser, Straßen, Bäume, Licht, Nachladen der Stadtteile, Grafikstufen und die Grundlage der Kamera), ist jetzt ein eigener Baustein. Das Stadtbau-Werkzeug kann später genau denselben Baustein benutzen, damit Werkzeug und Spiel die Stadt gleich zeigen.
- Das Spiel sieht genau so aus wie bisher. Verglichen wurde Punkt für Punkt in allen vier Jahreszeiten, an Ostern, Halloween und Weihnachten und in den Grafikstufen Niedrig und Mittel.
- Lernstand und Spielstände bleiben erhalten.

## A 1.60.0
Das Dashboard im Lernteil öffnet schneller, vor allem auf schwächeren Tablets. Es sieht genau so aus wie bisher.

- Das Dashboard wird beim Öffnen nur noch einmal aufgebaut, sobald seine echte Breite feststeht. Bisher wurde es auf dem Tablet zuerst schmal und gleich danach noch einmal breit aufgebaut.
- Lernkalender, Themenreihen, Fortschrittsbalken, Aktivitäten, Tagesziel-Ring und Fachbereiche bestehen jetzt aus wenigen selbst gezeichneten Teilen statt aus vielen kleinen Bausteinen (etwa 145 statt 439). Das spart Rechenzeit beim Öffnen und beim Ändern der Fenstergröße. Jedes Bild ist Punkt für Punkt gleich geblieben, in allen Farbwelten und Schriftgrößen.
- Vorlesen: Jeder Tag im Lernkalender wird weiter einzeln mit Datum vorgelesen, ebenso die Themen, Balken und Aktivitäten.
- Lernstand und Spielstände bleiben erhalten.

## A 1.59.1
Korrekturen für das Tablet: flüssigeres Rollen im Lernteil und mehrere Fehler in der neuen Darstellung des Spiels behoben.

- Lernteil: Das Rollen im Dashboard hakte auf schwächeren Tablets spürbar. Das Dashboard wird jetzt nur noch neu aufgebaut, wenn sich an ihm etwas ändert, und während dein Finger auf dem Bildschirm liegt, bereitet das Programm keine anderen Seiten im Hintergrund vor. Der Problembericht zeigt jetzt auch, wie lange es vom Berühren bis zur Bewegung dauert.
- Spielstart: Die neue Darstellung lädt jetzt vollständig hinter dem Startbild, bis das Menü zur Wahl des Spielstands erscheint. Vorher war kurz eine Spielansicht ohne Bedienknöpfe zu sehen, die bei Bewegung hängen blieb.
- Durchsichtige Häuser: Steht ein Haus zwischen Kamera und Figur, wird es wie bisher durchsichtig, kostet auf dem Tablet aber deutlich weniger Rechenzeit, weil es jetzt vor allem anderen gezeichnet wird. Das Bild bleibt gleich. Der Problembericht zeigt die Zeit je Bild mit und ohne durchsichtiges Haus.
- Spiel-Handy: Auf der Karte und den anderen Seiten des Handys rollt die Anzeige wieder mit dem Finger, wo immer du wischst, nicht nur an der Leiste. Ein kurzes Antippen eines Orts bleibt ein Antippen.
- Wohnung einrichten: Aufgestellte Möbel lassen sich wieder durch Antippen auswählen, auch wenn du auf ihre Oberseite oder Vorderseite tippst. Danach kannst du sie in den Karton legen und neu aufstellen. Das gilt im bisherigen Spiel und in der neuen Darstellung.
- Lernstand und Spielstände bleiben erhalten.

## A 1.59.0
Neue Übungsaufgaben im Format der Prüfung 2026 für alle Fachrichtungen und die Probeklausur je Prüfungsbereich.

- Die Übungsaufgaben für die Abschlussprüfung Teil 1 und Teil 2 (Systemintegration, Anwendungsentwicklung, Daten- und Prozessanalyse, Digitale Vernetzung) sind neu geschrieben: 1.656 Aufgaben mit Punkten je Teilaufgabe, Anlagen und Musterlösung, so aufgebaut wie die Aufgaben der Prüfung 2026.
- Eine Übungsaufgabe bearbeitest du ohne Uhr und ohne Note. Mit „Auswerten“ siehst du deine Punkte, den Zwischenstand und die Musterlösung; die Liste zeigt, wann und mit wie vielen Punkten du eine Aufgabe zuletzt bearbeitet hast.
- Neu ist die Probeklausur je Prüfungsbereich: 90 Minuten, 4 Aufgaben mit zusammen genau 100 Punkten, Bewertung wie in der Prüfung, aber ohne Note. Die Aufgaben werden zufällig gewählt; keine Aufgabe kommt in mehr als einem Drittel der Probeklausuren vor.
- Die bisherigen Übungsaufgaben ohne Punkte sind durch die neuen ersetzt. Was du dort schon bearbeitet hast, bleibt unter „Bisher bearbeitet (alte Form)“ sichtbar.
- Die Lerninhalte der Fachrichtungen kommen als neue Inhaltspakete; sie brauchen diese Version.
- Lernstand und Spielstände bleiben erhalten.

## A 1.58.3
Mehrere Korrekturen der neuen Darstellung des Spiels. Diese Version enthält auch die Korrektur aus A 1.58.2, die nicht eigens veröffentlicht wurde.

- Aus A 1.58.2: Schaute man mit der Kamera weit von der Spielfigur weg (zum Beispiel neben die Weihnachtsbahn), lag unter Wiesen, Wegen und Straßen der noch nicht geladenen Stadtteile eine graue Fläche. Jetzt zeigt die neue Darstellung dort den Boden der Jahreszeit, bis der Stadtteil geladen ist.
- Fest-Gestalten: Auf der Grafikstufe Niedrig waren bisher nur halb so viele Fest-Gestalten unterwegs, zum Beispiel fehlte beim Weihnachtsmann ein Teil der Geschenke. Jetzt sind auf jeder Stufe alle Fest-Gestalten vollständig zu sehen; nur die Autos bleiben auf Niedrig halbiert. Das gilt im bisherigen Spiel und in der neuen Darstellung.
- Parks liegen in der neuen Darstellung genau auf dem Boden und haben keine sichtbare Kante mehr. Im bisherigen Spiel liegt die Parkfläche flach knapp über dem Boden, ohne Seitenwände.
- Steht man hinter einer Hauswand, wird sie in der neuen Darstellung in einem gröberen, ruhigeren Muster durchsichtig, und das Spiel läuft dabei flüssiger.
- Der Zug zeigt in der neuen Darstellung keine flackernden Streifen mehr an den Wagen.
- Im Problembericht (Optionen, Diagnose) lässt sich ein sehr langer Bericht jetzt ohne Wartezeit öffnen und flüssig rollen.
- Lernstand und Spielstände bleiben erhalten.

## A 1.58.2
Kleine Korrektur der neuen Darstellung des Spiels: kein grauer Boden mehr in weiter entfernten Teilen der Stadt.

- Schaute man mit der Kamera weit von der Spielfigur weg (zum Beispiel neben die Weihnachtsbahn), lag unter Wiesen, Wegen und Straßen der dort noch nicht geladenen Stadtteile eine graue Fläche statt Schnee oder Gras. Jetzt zeigt die neue Darstellung dort wie das bisherige Spiel den Boden der Jahreszeit, bis der Stadtteil beim Näherkommen geladen ist.
- Lernstand und Spielstände bleiben erhalten.

## A 1.58.1
Die neue Darstellung des Spiels läuft ruhiger, und die Kamera der Ich-Sicht landet nicht mehr in Fahrzeugen.

- Die Bedienelemente (Kopfzeile, runde Knöpfe, Sticks) werden nur noch neu aufgebaut, wenn sich an ihnen etwas ändert, und nicht mehr in jedem Bild. Beim Stehen und Gehen braucht das Spiel dadurch deutlich weniger Arbeit und Speicher je Bild. Aussehen und Bedienung bleiben gleich.
- Das Licht der Tageszeit wird beim Gehen nur noch dann neu gesetzt, wenn man den Unterschied sehen kann.
- Ich-Sicht: Stehst du auf dem Gleis oder auf der Straße, während ein Zug, ein Bus oder ein Auto durch dich hindurchfährt, springt die Kamera für diese Zeit hinter die Figur und danach wieder in die Ich-Sicht. Vorher sah man das Innere des Fahrzeugs. Das gilt im bisherigen Spiel und in der neuen Darstellung.
- Im Problembericht zeigt die neue Darstellung die Rechenzeit des Spiels und die Zeit fürs Zeichnen getrennt. Für Messungen lassen sich die Bedienelemente ausblenden: drei Sekunden lang auf die Kopfzeile drücken (noch einmal drei Sekunden blendet sie wieder ein).
- Lernstand und Spielstände bleiben erhalten.

## A 1.58.0
In der neuen Darstellung des Spiels lebt die Stadt jetzt: Autos, Bus und Zug fahren, und am Bahnübergang senkt sich die Schranke.

- Autos und Taxis fahren durch die Stadt wie im bisherigen Spiel, mit denselben Modellen und Farben; an Festtagen abends sind wie gewohnt die Fest-Gestalten unterwegs.
- Der Bus fährt seine Linie und hält an den Haltestellen, an denen Leute warten. Du kannst einsteigen, mitfahren und aussteigen; „Mit dem Bus“ über die Karte zeigt die Fahrt.
- Jede volle Spielstunde fährt ein Zug ohne Halt durch die Stadt. Vorher blinken am Bahnübergang die Lichter, die Schranke senkt sich bis zur Straßenmitte, Autos warten davor, und nach dem Zug geht sie wieder auf.
- Personen in den Häusern stehen und sitzen jetzt als richtige Figuren mit ihrem Aussehen.
- Licht nach der Spieluhr: es wird abends dunkel und morgens hell wie im bisherigen Spiel.
- Neue Spielzeit in Stadt 1: ein Spieltag (7 bis 20 Uhr) dauert 15 Minuten reines Gehen. Die Uhr läuft nur, wenn du draußen gehst; Bus und Wartezeiten passen sich daran an.
- Das bisherige Spiel bleibt unverändert; Lernstand und Spielstände bleiben erhalten.

## A 1.57.1
Laternen und Fest-Deko in der neuen Darstellung des Spiels.

- Die Straßenlaternen stehen jetzt ganz hinten am Gehweg, mit dem Fuß bündig an der Kante zum Schnee oder Gras. Vorher standen sie mitten auf dem Gehweg, und die Spielfigur kam kaum an ihnen vorbei; jetzt bleibt der Gehweg zur Straße hin frei.
- An Straßen ohne Gehweg, am Bahnübergang und an Haustüren bleiben die Laternen, wo sie waren.
- Fest-Deko wie Geschenke, Schneeballhaufen und die Weihnachtsbahn steht wieder vollständig auf dem Boden.
- Die Willkommen-Karte beim Anlegen der Spielfigur bricht am Handy im Hochformat wie in der App um, und das Namensfeld sitzt an derselben Stelle wie in der App.
- Lernstand und Spielstände bleiben erhalten.

## A 1.57.0
Die neue Darstellung des Spiels (Optionen, „Spiel: neue Darstellung (Test)“) ist jetzt ein richtiges Spiel und nicht mehr nur eine Stadt zum Anschauen.

- Du legst deine Spielfigur an oder spielst mit deiner bisherigen Figur und deinem Spielstand weiter; es ist derselbe Spielstand wie im bisherigen Spiel.
- Die Tafel des Spiels ist da: Aufgaben, Firma, Geschäfte, PC, Reisen und Übersicht wie gewohnt, auf dem PC und auf dem Handy.
- Oben zeigt eine Kopfzeile Tag und Uhrzeit, dazu Hinweise; Handlungen am Ort (Taste F am PC, runder Knopf am Handy) und das Spiel-Handy mit Karte, Aufgabenliste und Übersicht gehen wie bisher.
- Kamera wie im bisherigen Spiel: folgt der Figur, Wände vor der Figur werden durchsichtig, Ortsschilder, Karte der Stadt und ein Knopf für die Ich-Sicht.
- Türen, Innenräume und Aufgaben: du kannst Häuser betreten, mit Personen sprechen, Aufgaben annehmen und erledigen und deine Wohnung einrichten.
- Die Stadt wird beim ersten Start einmal berechnet und gespeichert; ab dem zweiten Start lädt sie deutlich schneller.
- Hängt der Grafikweg beim ersten Start (zum Beispiel Vulkan auf manchen Tablets), startet das Spiel jetzt sicher mit OpenGL neu, statt zur App zurückzukehren.
- Die Android-App ist kleiner (etwa 240 statt 306 MB).
- Das bisherige Spiel bleibt unverändert; Lernstand und Spielstände bleiben erhalten.

## A 1.56.2
Der Lernteil läuft auf Tablets und Handys ruhiger: weniger kurze Hänger nach dem Start und beim ersten Öffnen einzelner Seiten.

- Rechner und Optionen werden nach dem Start nur noch vorbereitet, wenn du gerade nichts tust (zwei Sekunden ohne Tippen, Rollen oder Seitenwechsel), und in kleinen Stücken statt in einem großen. Tippst oder rollst du, wartet die Vorbereitung.
- Die Karten des Rechners (Subnetting, RAID, USV und die anderen) werden dabei schon einmal vermessen. Der Wechsel zum Rechner und das erste Zeigen einer anderen Rechner-Karte gehen dadurch schneller.
- Der Problembericht wird erst nach dem Öffnen in das Textfeld gesetzt, damit sich die Seite ohne Hänger öffnet.
- Der Notizblock rechnet seine Listen und die Übersicht beim ersten Öffnen ganz im Hintergrund. Kurz nach dem Öffnen gibt es beim Rollen dadurch keinen langen Hänger mehr; die Seite erscheint weiter in einem Stück.
- Der Problembericht zeigt bei langsamen Bildern im Lernteil jetzt auch, was die App in diesem Moment getan hat (zum Beispiel Layout, eine bestimmte Seite vorbereiten, eine neue Fenstergröße), dazu jede längere Arbeit der Oberfläche. Unter Windows stehen dort zusätzlich die Bildraten aller Bildschirme und der Takt der Windows-Uhr.
- Lernstand und Spielstände bleiben erhalten.

## A 1.56.1
Fehlerbehebung an den Türen der Stadt (im Spiel, in der neuen Darstellung und im Stadtbau-Werkzeug).

- Die glatte Wandfläche um eine Tür ist jetzt nur so groß, wie Tür und Rahmen sie brauchen. Vorher reichte sie an manchen Gebäuden (zum Beispiel am Kaufhaus und am Stellwerk in Talheim-Nord) bis über die Schaufenster und bis ins Obergeschoss und deckte dort Fenster ab.
- Die Fläche endet unter dem Obergeschoss. Ein Band zwischen den Geschossen und ein farbiger Sockel laufen neben der Tür durch, statt von der Fläche abgeschnitten zu werden.
- Endet die Fläche unter einem solchen Band, steht sie oben nicht mehr vor: im Winter liegt dort kein weißer Schneestreifen mehr zwischen Fläche und Band.
- Wo zwei Wege aneinanderstoßen (zum Beispiel am Bahnhof Talheim und am Weg vom Steg), ist in der neuen Darstellung kein weißer Strich und kein Spalt mehr zu sehen; die Bordsteinkante steht nur noch am echten Rand des Wegs.

## A 1.56.0
Die neue Darstellung (Godot, Test) gibt es jetzt auch unter Linux und auf dem Mac.

- Unter Linux (AppImage und tar.gz) und auf dem Mac (Apple-Chip und Intel) ist in den Optionen die Wahl „Godot (Test)“ nicht mehr ausgegraut. Das Spiel startet aus der App wie unter Windows, zeigt das Startbild mit Ring und Zahl bis 100 % und kehrt danach in die App zurück.
- Beim ersten Start misst die neue Darstellung auch hier OpenGL und Vulkan und nimmt den schnelleren Weg. Hängt ein Weg beim Messen, beendet sich das Spiel nach kurzer Zeit selbst und startet einmal mit dem anderen Weg neu.
- In den Optionen zeigt die Zeile „Neue Darstellung nutzt“ das Ergebnis der Messung jetzt sofort, auch wenn die Seite während des Spiels offen geblieben ist (vorher erst nach erneutem Öffnen).
- Die Pakete für Linux und Mac werden dadurch größer (das Spiel liegt jetzt mit drin).
- Lernstand und Spielstände bleiben erhalten.

## A 1.55.4
Zwei Fehlerbehebungen an der neuen Darstellung (Godot, Test).

- Am Handy und Tablet läuft die neue Darstellung jetzt im echten Vollbild wie die App: Die Leisten von Android (unten Zurück, Start, Übersicht) sind ausgeblendet, schon im Startbild, in der Stadt, nach der Messung und nach der Rückkehr aus dem Hintergrund. Wischt du vom Rand, erscheinen sie kurz und verschwinden wieder.
- Die Wege von der Straße zu den Türen liegen wieder glatt und eben bis an die Tür. Vorher lief bei einigen Gebäuden (zum Beispiel am Kaufhaus) eine schräge Rinne quer durch den Weg.
- Lernstand und Spielstände bleiben erhalten.

## A 1.55.3
Der Wechsel zwischen den Seiten der Lernplattform geht schneller, vor allem auf Tablets und Handys.

- Einmal geöffnete Seiten bleiben im Hintergrund bereit und werden beim Wechsel nur wieder gezeigt, statt jedes Mal neu eingesetzt zu werden. Besonders das Verlassen der Optionen geht dadurch deutlich schneller.
- Rechner und Optionen werden kurz nach dem Start in einer ruhigen Sekunde vorbereitet, sodass sie beim ersten Öffnen sofort da sind. Ist der Speicher des Geräts knapp, entfällt das.
- Notizblock und Fortschritt rechnen beim erneuten Öffnen nur dann neu, wenn sich etwas geändert hat (eine neue Antwort, ein neuer Tag oder geänderte Einstellungen).
- Der Problembericht zeigt jetzt für jede Seite, wie lange der Wechsel dorthin dauert, getrennt vom Rollen.
- Bildschirmleser, Tab-Taste und Rundgang sehen weiterhin nur die gerade gezeigte Seite.
- Lernstand und Spielstände bleiben erhalten.

## A 1.55.2
Fehlerbehebungen an der neuen Darstellung (Godot, Test) unter Windows und Android.

- Die neue Darstellung öffnet sich wie die App: im Vollbild, wenn die App im Vollbild läuft, sonst als Fenster an derselben Stelle und in derselben Größe, auch bei mehreren Bildschirmen.
- Der Knopf „Grafikweg neu messen“ ist weg. Die neue Darstellung misst OpenGL und Vulkan jetzt von selbst, aber nur beim ersten Start, nach einem Update der App, nach einem neuen Grafiktreiber oder nach einem Update von Windows oder Android. Sie misst nie zweimal hintereinander.
- Die App friert beim Start der neuen Darstellung nicht mehr ein, auch wenn der Virenschutz das Spiel beim ersten Start länger prüft.
- Ruhigere Ladeanzeige: Das Startbild mit Ring und Prozentzahl bleibt vorn, bis alles geladen und gemessen ist, auch über den Neustart nach der Messung hinweg. Die Zahl läuft gleichmäßig von 0 bis 100 % und springt nicht. Die Stadt erscheint erst bei 100 %. Die Tafel während der Messung entfällt. In den ersten ein bis zwei Sekunden zeigt das Startbild den Ring noch ohne Zahl.
- Während die neue Darstellung läuft, gibt die App vorher nicht gebrauchten Speicher frei und rechnet im Hintergrund fast nichts.
- Der Problembericht enthält jetzt die Werte der neuen Darstellung: Grafikweg mit Messwerten, Ladezeiten jedes Starts und Bildzeiten.
- Lernstand und Spielstände bleiben erhalten.

## A 1.55.1
Gleiche Bedienung wie A 1.55.0; die Selbstprüfung beim Start misst jetzt genauer, was das erste Öffnen der Karteikarten bremst.

- Die eingebaute Selbstprüfung notiert beim ersten Öffnen der Karteikarten, wie lange das Wechseln der Seite und das Zeichnen der ersten Bilder dauert. Im Programm ändert sich dadurch nichts.
- Lernstand und Spielstände bleiben erhalten.

## A 1.55.0
Unter Windows und Android lässt sich die Stadt jetzt zum Ausprobieren in einer neuen Darstellung ansehen.

- Neu in den Optionen unter „Grafik“: „Spiel: neue Darstellung (Test)“ mit der Wahl „Gewohnte Darstellung“ (Vorgabe, das Spiel wie bisher) oder „Godot (Test)“. Mit „Godot (Test)“ öffnet der Spiel-Knopf die Stadt in der neuen Darstellung: herumlaufen und ansehen, noch ohne Läden, Aufgaben und Bus. Beim Verlassen kommst du zurück in die Lernplattform.
- Beim ersten Start misst die neue Darstellung, ob OpenGL oder Vulkan auf dem Gerät schneller zeichnet, und nimmt den schnelleren Weg. Während der Messung zeigt eine Tafel mit einem Fortschrittsring, was gerade passiert. Kommt ein Weg 20 Sekunden lang nicht weiter, bricht die App die Messung ab und lässt diesen Weg weg. Das Ergebnis steht in den Optionen unter „Neue Darstellung nutzt“; der Knopf „Grafikweg neu messen“ misst beim nächsten Start noch einmal.
- In der neuen Darstellung führt am Bahnübergang eine flache Rampe vom Gehweg über die Gleise.
- Unter Linux und Mac ist „Godot (Test)“ ausgegraut; die neue Darstellung kommt dort mit einem späteren Update.
- Die App läuft jetzt ab Android 7 (bisher Android 6).
- Lernstand und Spielstände bleiben erhalten. Die neue Darstellung schreibt nichts in den Lernstand.

## A 1.54.1
Fehlerbehebungen im Lernteil.

- Am Mac konnte das Programm abstürzen, wenn es in den Optionen den Datenbank-Pfad oder den Problembericht zeigte: dafür wurde eine Schrift des Systems verlangt, die nicht jeder Mac findet. Diese Felder und das SQL-Feld der Prüfung 2026 nutzen jetzt die mitgelieferte Festbreitenschrift, dieselbe wie die Rechner.
- Ein Wechsel der Farbwelt in den Optionen setzt alle Farben in einem Schritt und ist dadurch schneller.
- Lernstand und Spielstände bleiben erhalten.

## A 1.54.0
Der Bereich „Prüfung“ übt jetzt die Abschlussprüfung im Format 2026.

- Neue Prüfungssätze im Format 2026: je fünf für Bereich 1 und Bereich 2 in Systemintegration, Daten- und Prozessanalyse und Digitale Vernetzung. Jeder Satz nennt seine vier Themen im Namen.
- Neue Antwortformen wie in der echten Prüfung: Sequenzdiagramm, Netzplan mit kritischem Pfad, Tabellen mit Primär- und Fremdschlüsseln, ereignisgesteuerte Prozesskette (eEPK) mit Sinnbildern, SQL-Abfragen mit Beispieldatenbank, Diagramme mit Achsen und Skizzen. Zeichnen geht mit Maus und Finger, ein Schritt lässt sich rückgängig machen.
- Wirtschafts- und Sozialkunde im Format 2026 mit Lösungsbogen und eigener Uhr.
- „Ganze AP2 am Stück“: Bereich 1, Bereich 2 und WiSo hintereinander, jeder Teil mit eigener Uhr; danach eine Ergebnis-Karte mit Punkten und Note je Teil.
- Unter „Prüfen“ steht nur noch die Prüfung im Format 2026. Die alten Prüfungssätze und die alte Probeklausur sind entfernt. Deine Ergebnisse damit bleiben im Verlauf und heißen dort „alte Form“; sie zählen nicht mehr ins Gesamtergebnis. Eine angefangene alte Probeklausur endet beim ersten Start dieser Version und steht mit ihrem bisherigen Stand als „alte Form, abgebrochen“ im Verlauf. Eine angefangene Prüfung mit einem entfernten Satz endet beim nächsten Öffnen mit einem Hinweis.
- Die Fachrichtungs-Pakete aller vier Fachrichtungen kommen in einem neuen Stand, der diese Version braucht; sie heißen jetzt wie in der IHK-Prüfung FISI, FIAE, FIDP und FIDV.
- Lernstand und Spielstände bleiben erhalten.

## A 1.53.3
Das Spiel gibt schwächeren Grafikchips weniger Arbeit. Das Bild bleibt gleich.

- Boden, Häuser und Bäume zeichnet das Spiel jetzt mit eigenen, kleineren Grafikprogrammen, die nur rechnen, was der jeweilige Teil braucht. Das gilt auch für nachgeladene Stadtteile, dort bekommen die Bäume eine eigene Gruppe. Straßenlaternen rechnet das Spiel nur noch nachts. Durchsichtige Häuser zeichnet es wie bisher.
- Der Problembericht zeigt, wie viele Teile mit welchem Grafikprogramm gezeichnet werden, und einmal je Version, wie viel Zeit der Grafikchip für Boden, Häuser und Bäume braucht.
- Ist in den Optionen „OpenGL“ fest gewählt, sagt der Problembericht jetzt deutlich, dass Vulkan darum nicht gemessen wird.
- Lernstand und Spielstände bleiben erhalten.

## A 1.53.2
Mit Vulkan läuft das Spiel jetzt so flüssig wie mit OpenGL, und die Optionen sagen, warum gerade OpenGL zeichnet.

- Mit Vulkan wartete das Spiel nach jedem Bild, bis die Grafikkarte ganz fertig war, bevor es das nächste begann. Auf manchen Handys kamen dadurch nur halb so viele Bilder je Sekunde wie mit OpenGL. Jetzt arbeitet die Grafikkarte schon am nächsten Bild, während das vorige noch angezeigt wird.
- Die Automatik misst jetzt die ganze Bildzeit, auch die langen Bilder, also genau das, was man als Bilder je Sekunde sieht. Bisher zählten die langsamsten Bilder nicht mit, und Vulkan sah schneller aus, als es war. Ist Vulkan gemessen langsamer als OpenGL, wechselt das Spiel sofort auf OpenGL, ohne dass man die Stadt verlassen muss. War die Auflösung wegen der langsamen Bilder auf 75 % gesunken, steigt sie danach wieder auf die volle Größe.
- Der Problembericht nennt zu beiden Wegen die gemessene Bildzeit mit den Bildern je Sekunde und die Wahl.
- Zeichnet das Spiel mit OpenGL, weil Vulkan auf dem Gerät gemessen langsamer war, steht in den Optionen unter „Zeichenweg“ jetzt „Zurzeit: OpenGL, weil Vulkan auf diesem Gerät langsamer ist.“ Der bisherige Satz bleibt für Geräte, auf denen Vulkan nicht sicher funktioniert.
- Lernstand und Spielstände bleiben erhalten.

## A 1.53.1
Das Spiel wählt Vulkan nur noch, wo es wirklich schneller ist, und gibt der Grafikkarte weniger Arbeit. Das Bild bleibt genau gleich.

- Auf manchen Geräten war das Spiel mit Vulkan langsamer als mit OpenGL (zum Beispiel halb so viele Bilder je Sekunde). Jetzt misst das Spiel auf jedem Gerät, wie gleichmäßig die Bilder mit OpenGL und mit Vulkan kommen, und nimmt Vulkan nur, wenn es nicht langsamer ist. Dafür zeichnet es zuerst mit OpenGL und probiert Vulkan bei einem späteren Betreten einmal aus. Jede neue Version misst neu. Der Problembericht nennt beide Zeiten und die Wahl.
- Die Zeichenprogramme der Grafikkarte enthalten jetzt nur noch die Teile der aktuellen Jahreszeit. Bisher rechnete die Grafikkarte für jeden Bildpunkt den Code aller vier Jahreszeiten mit; auf manchen Tablets kostete das viel Zeit.
- Draußen zeichnet das Spiel die Häuser vor dem Boden. Was hinter einem Haus liegt, muss die Grafikkarte dadurch nicht mehr ausmalen.
- Der Problembericht nennt die Variante der Zeichenprogramme und zeigt, wie gleichmäßig die Bilder beim Scrollen außerhalb des Spiels kommen (Lernteil, Fragen, Listen). So lässt sich ein Ruckeln beim Scrollen genau einordnen.
- Lernstand und Spielstände bleiben erhalten.

## A 1.53.0
Das Spiel wählt Vulkan jetzt schon beim ersten Betreten, und die Prüfung, ob ein Gerät Vulkan kann, misst genauer.

- Bisher prüfte das Programm erst 20 Sekunden nach dem Start, ob das Gerät sicher über Vulkan zeichnen kann, und nie, solange das Spiel offen war. Wer gleich ins Spiel ging, zeichnete darum immer mit OpenGL. Jetzt prüft das Programm sofort beim Start. Geht man ins Spiel, bevor die Prüfung fertig ist, wartet das Spiel kurz auf ihr Ergebnis (höchstens 15 Sekunden) und zeichnet dann gleich auf dem richtigen Weg.
- Die Prüfung liest ihr Probebild jetzt erst zurück, wenn die Grafikkarte sicher fertig gezeichnet hat. Auf manchen Tablets (zum Beispiel mit Mali-Grafik) kam bisher ein schwarzes Bild zurück, und Vulkan wurde dort fälschlich abgelehnt. Der Problembericht nennt dazu, ob überhaupt ein Bild zurückkam und welche Art Speicher die Prüfung nutzte.
- In den Optionen nennt der Satz zum Blickfeld der Ich-Sicht die richtige Vorgabe (75 Grad).
- Lernstand und Spielstände bleiben erhalten.

## A 1.52.0
Das Spiel kann jetzt über Vulkan zeichnen und läuft auf Tablets wieder flüssig: die Grafikkarte hat deutlich weniger Arbeit mit den Oberflächen.

- Neuer Zeichenweg Vulkan: das Spiel zeichnet die Stadt auf Geräten, die Vulkan sicher beherrschen, über Vulkan; das spart Prozessorzeit und Wärme. In den Optionen unter „Zeichenweg“ wählst du „Automatisch (empfohlen)“ oder „OpenGL“. Gibt es mit Vulkan einen Fehler, zeichnet das Spiel ohne Unterbrechung mit OpenGL weiter.
- Die feine Tiefenstruktur der Oberflächen (Steine, Putz, Rinde) zeichnet das Spiel nur noch in der Nähe; aus der Ferne war sie ohnehin nicht zu sehen. Die Filterung der Oberflächen richtet sich nach der Grafikstufe (bei „Mittel“ geringer, bei „Niedrig“ aus, bei „Hoch“ wie bisher). Im Sommer ist die Grafikkarte damit wieder so wenig ausgelastet wie vor den Jahreszeiten.
- Das Programm übersetzt seine Zeichenprogramme für die Grafikkarte nur noch einmal je Start. Jede weitere 3D-Ansicht öffnet sich dadurch schneller.
- Rechner ohne eigenen Grafikchip rechnen die Karte für Laub und Wassertiefe nicht mehr, weil sie sie nicht zeigen. Das spart beim Wechsel in die Stadt Rechenzeit; das Bild bleibt gleich.
- Das Sortiment im Kaufhaus öffnet sich wieder schnell: die Stadt wird dabei nicht mehr neu geladen.
- Der Problembericht nennt auf allen Geräten, auf welchem Weg das Spiel zeichnet (Vulkan oder OpenGL) und warum.
- Lernstand und Spielstände bleiben erhalten.

## A 1.51.0
Die Stadt zeigt jetzt die Jahreszeiten auf ihren Oberflächen: Frühlingswiese mit Blumen, buntes Herbstlaub mit nassen Straßen, Schnee auf allen Dächern und ein zugefrorener See im Winter. Das Wasser bewegt sich, Flachdächer bekommen eine Bitumen-Oberfläche, und Bank, Amt und Lokschuppen haben echte Fenster.

- Frühling: die Wiese ist frischer grün, dazwischen stehen kleine Blumen.
- Herbst: auf Wiesen und Wegen liegt buntes Laub, unter Bäumen dichter als auf freien Flächen. Die Straßen sind nass und glänzen; nachts spiegelt sich der Schein der Laternen darin.
- Winter: Boden und Wege liegen unter Schnee, auf jedem Dach liegt Schnee auf der ganzen Fläche. Der See und der Fluss frieren zu. Die Spielfigur geht nicht auf das Eis, sie bleibt am Ufer.
- Das Wasser hat eine eigene Wellen-Oberfläche, die sich langsam bewegt; am Ufer ist es heller und flach, zur Mitte hin tiefer. Bei der Grafikstufe „Niedrig“ steht das Wasser still.
- Alle Flachdächer zeigen eine Bitumen-Oberfläche, der Wasserturm ist grau. Dächer ändern ihre Farbe im Jahr nur noch durch Schnee.
- Bank, Amt und Lokschuppen haben Fenster mit Rahmen, Sprossen und Fensterbank statt gelber Flächen. Nachts leuchten je Haus genau zwei Fenster.
- Wege zu den Türen: der Weg zum Möbelhaus hat keine runde Ausbuchtung mehr vor der Tür, sondern biegt mit einem schrägen Stück ab. Der Weg zum Steg am See schließt jetzt sauber an den Steg an. An den Türen flackert der Weg nicht mehr (er liegt ein kleines Stück höher über dem Boden).
- Am Mac erscheint keine Meldung „Lernplattform wurde unerwartet beendet“ mehr. Die stille Messung, ob das Gerät die neuere Grafikschnittstelle Vulkan kann, läuft am Mac weiter; stürzt dabei der Grafiktreiber ab, beendet sich nur dieser kleine Messvorgang ohne Systemmeldung, und der Problembericht nennt, bei welchem Schritt es geschah. Die Messung läuft auf keinem Gerät, während das Spiel offen ist, und kostet im Spiel darum keine Bilder.
- In der Ferne zeichnet das Spiel Bäume in einer einfacheren Form. Aus der Nähe sehen sie aus wie bisher. Das spart Zeichenarbeit.
- Neu im Stadtbau-Werkzeug gebaute Städte können Senken mit Wasser haben. Führt eine Straße darüber, wird sie von selbst zur Brücke mit Geländer und Bogen, und die Figur geht über die Brücke. Die heutige Stadt hat keine Senke und bleibt, wie sie ist.
- Die Laubbäume der Stadt sind neu: Linde, Ahorn, Hainbuche, Eiche, Birke und Kastanie mit Stamm, Ästen und einer vollen Krone aus Blättern. Im Frühling blühen acht von ihnen rosa oder weiß, im Sommer sind sie sattgrün, im Herbst hat jeder Baum seine eigene Farbe von Gelb bis Rot, im Winter sind sie kahl mit Schnee auf den Zweigen. Sie haben nicht mehr Dreiecke als die bisherigen Bäume.
- Türen: an jedem Haus ist nur noch die eine Tür zu sehen, zu der der Weg führt. Weitere Türen der Hausmodelle haben die Farbe der Wand und liegen glatt in ihr, ohne Rahmen oder Kanten. Der Weg führt erst ein gerades Stück von der Tür weg und biegt dann ab; seine Ecken sind gerundet.
- Die blauen Fenster der Betriebswerkstatt sitzen auf der Wand des Hauses, auch unter dem vorstehenden Obergeschoss.
- Wo an einem Haus früher eine weitere Tür war, läuft der Sockel der Wand jetzt gerade und in gleicher Höhe durch. Zwischen den blauen Fenstern der Betriebswerkstatt ist kein heller Strich mehr zu sehen.
- Die Stadt wird schneller gebaut, und auf Rechnern ohne eigenen Grafikchip öffnet sich die Spielseite wieder so schnell wie bisher.
- Alles kommt aus dem Zeichnen der Grafikkarte und kostet keine zusätzlichen Dreiecke. Rechner ohne eigenen Grafikchip zeigen weiter die glatten Farben wie bisher.
- Lernstand und Spielstände bleiben erhalten.

## A 1.50.0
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

## A 1.49.0
Die Spielfigur geht an Zebrastreifen und Ampeln ohne Haken, und das Programm prüft einmal still, ob das Gerät die Grafik-Schnittstelle Vulkan kann.

- Am Zebrastreifen und an der Ampel lief die Figur oft erst ein Stück am Bordstein vorbei und dann zurück zum Übergang. Jetzt nimmt sie den direkten Weg zum Bordstein, wo der Gehweg dafür frei ist. Über die Straße geht sie wie bisher genau in der Mitte des Übergangs und quer zur Fahrbahn; die Fahrbahn betritt sie nie.
- Nach einem Update misst das Programm einmal kurz im Hintergrund, ob das Gerät Vulkan beherrscht und wie schnell es damit zeichnet. Dabei erscheint nichts auf dem Bildschirm; am PC läuft die Messung in einem eigenen kleinen Vorgang, damit das Programm auch bei einem Fehler im Grafiktreiber weiterläuft. Das Ergebnis steht im Problembericht und hilft bei der Entscheidung, ob das Spiel später mit Vulkan schneller zeichnen soll.
- Weil der Weg dadurch etwas kürzer wird, braucht die Figur, wenn sie draußen frei unterwegs ist (nach einem Tipp in die Stadt oder von dort zu einem Ort), manchmal einen Schritt weniger und damit etwas weniger Spielzeit. Steht sie an einem Ort und geht über die Ortsliste zu einem anderen, dauert der Weg genau so lange wie bisher.
- Das Bild der Stadt und die Bedienung bleiben gleich. Lernstand und Spielstände bleiben erhalten.

## A 1.48.0
Das Spiel läuft gleichmäßiger, wenn ein Gerät an seine Grenze kommt, und einige Tipps antworten schneller.

- Die Anpassung an Wärme und Last prüft jetzt je 2 Sekunden: Kommt mehr als jedes zehnte Bild zu spät oder braucht die Grafikkarte fast den ganzen Takt, zeichnet die Stadt mit 75 % Auflösung. Reicht das 5 Sekunden lang nicht, kommt zusätzlich nur jedes zweite Bild. Ist die Last vorbei, geht es in Stufen zurück.
- Am Mac zeichnet die Stadt bei den Grafikstufen „Niedrig“ und „Mittel“ jetzt mit der halben Auflösung des Retina-Bildschirms (zum Beispiel 1440 x 900 statt 2880 x 1800) und streckt das Bild auf den Bildschirm. Das entlastet die Grafikkarte deutlich; schräge Kanten wirken dafür etwas stufiger. Wer die volle Schärfe möchte, wählt „Hoch“. Andere Geräte zeichnen wie bisher.
- Die Ladezeit beim Betreten der Stadt zählt dabei nicht mit. So schaltet ein Gerät nicht mehr nur wegen des Ladens auf die kleinere Auflösung.
- Der Knopf „Karte“ im Spiel-Handy öffnet schneller: die Zeiten zu Fuß und mit dem Bus werden schon beim Öffnen des Handys nebenbei gerechnet.
- Das erste Antippen eines Ziels in der Stadt antwortet schneller: die erste Wegsuche läuft schon beim Betreten nebenbei.
- Auf Handys mit 120 Hz entstehen keine zusätzlichen Bilder mehr zwischen zwei Takten des Bildschirms.
- Der Messbericht nennt beim Betreten auch die Teilzeiten für das Laden des Spielstands und benennt, welcher Schritt ein Bild aufgehalten hat. Die Messung wartet, bis auch die Spiel-Tafel fertig ist.
- Am Bild ändert sich nichts. Lernstand und Spielstände bleiben erhalten.

## A 1.47.0
Fährt die Spielfigur mit dem Zug in eine andere Stadt, gibt das Spiel die alte Stadt jetzt ganz frei. So bleibt der Speicher auch nach vielen Fahrten gleich, und später passen mehrere Städte sicher aufs Handy.

- Im Speicher ist immer nur die Stadt, in der die Figur gerade ist. Die Zielstadt entsteht wie bisher schon während der Einfahrt des Zugs, damit es nach dem Umsteigen schnell weitergeht; danach wird die alte Stadt ganz entfernt.
- Gleich nach dem ersten Bild der neuen Stadt räumt das Spiel einmal auf und gibt den frei gewordenen Speicher an das Gerät zurück. Am PC waren das bei einer Stadt in der Größe der heutigen Stadt rund 250 bis 350 MB.
- Der Fahrplan am Bahnhof hält keine Stadt aus einem Paket mehr im Speicher; er prüft je Paket nur einmal, ob die Stadt geladen werden kann.
- Am Bild und an der Bedienung ändert sich nichts. Lernstand und Spielstände bleiben erhalten.

## A 1.46.0
Die 3D-Stadt lässt beim Zeichnen weg, was ganz hinter einem Haus liegt und darum ohnehin nicht zu sehen ist. Das Bild bleibt dabei genau gleich.

- Vor jedem Bild draußen rechnet das Spiel ein kleines Tiefenbild aus dem geschlossenen Inneren der Häuser. Ein Haus, ein Stück Stadtausstattung oder eine Gruppe gleicher Dinge, die in jedem Bildpunkt sicher dahinter liegt, wird nicht gezeichnet.
- Das spart vor allem in dichten Straßen, in denen viele Häuser hintereinander stehen. In der heutigen Stadt mit ihren offenen Plätzen spart es nur wenig; es ist ein Baustein für spätere, dichtere Städte.
- Halb durchsichtige Häuser vor der Spielfigur verdecken nichts. Innenräume, das Fernbild und die Zwischenbilder bleiben wie bisher.
- Die Grenzen für Dreiecke und Aufrufe gelten weiter so, als würde alles gezeichnet. Es kann also nichts mehr in eine Stadt passen als vorher.
- Die Bilder sind genau gleich wie vorher, bei Tag und Nacht. Lernstand und Spielstände bleiben erhalten.

## A 1.45.0
Die 3D-Stadt wird jetzt in einem eigenen Arbeitsstrang gezeichnet. Rechnet ein Tipp oder ein Fenster kurz länger, läuft das Bild trotzdem weiter.

- Das Zeichnen der Stadt läuft neben der Bedienung statt in ihr. Dadurch bleiben Knöpfe und Fenster flüssig, und die Bedienung muss nicht auf das Bild warten.
- Hängt die Bedienung kurz, zum Beispiel bei einem langen Tipp, fahren Autos und Busse weiter, Licht und Tageszeit laufen weiter, und die Kamera folgt weiter. Die Spielfigur wartet, bis der Tipp fertig ist.
- Gibt es beim Zeichnen im eigenen Strang einen Fehler, schaltet das Programm von selbst auf den bisherigen Weg zurück und zeichnet weiter.
- Mit der Bildbremse (Grafik „Niedrig“, höchstens 30 Bilder je Sekunde) zählt das Spiel am PC jetzt die Takte des Bildschirms, wenn sie gleichmäßig kommen. Die Bilder kommen dann in gleichen Abständen.
- Beim Gehen durch die Stadt legt das Spiel je Bild weniger neuen Speicher an.
- Die Bilder sehen genau gleich aus wie vorher. Lernstand und Spielstände bleiben erhalten.

## A 1.44.0
Die 3D-Stadt ist intern neu geordnet: jedes Bild wird erst ganz berechnet und danach in einem eigenen Schritt gezeichnet. Das ist die Grundlage dafür, dass das Bild später weiterläuft, während ein Tipp rechnet.

- Figur, Kamera, Autos, Busse, Zug, Licht und Personen werden für jedes Bild zuerst fertig berechnet. Erst danach zeichnet ein eigener Teil das Bild, und nur er spricht mit der Grafikkarte.
- Die Bilder sind genau gleich wie vorher, Bildpunkt für Bildpunkt, bei Tag und Nacht, draußen und drinnen.
- Am Aussehen und an der Bedienung ändert sich nichts. Lernstand und Spielstände bleiben erhalten.

## A 1.43.0
Die Stadt läuft auf warmen oder ausgelasteten Geräten gleichmäßiger, und jedes Gerät bekommt eine passende Grafikstufe.

- Wird das Gerät heiß oder schafft es die Bilder nicht mehr, zeichnet das Spiel die Stadt für eine Weile mit 75 % Auflösung, bei großer Hitze auch mit höchstens 30 Bildern je Sekunde. Danach gilt wieder die gewählte Stufe. Knöpfe und Schrift bleiben immer scharf.
- In den Optionen unter Grafik gibt es dafür den Schalter „Bei Wärme oder Last automatisch anpassen“. Er ist am Anfang eingeschaltet.
- Einige bekannte Geräte bekommen beim ersten Start eine feste Grafikstufe: Galaxy S24 Ultra Hoch, Tab 12 Pro Mittel, Galaxy Tab A8, Galaxy Tab A9+ und Lenovo Tab Niedrig. Hat das Programm die Stufe bisher selbst gewählt, stellt es sie nach dem Update einmal nach dieser Liste neu ein. Eine selbst gewählte Stufe bleibt immer.
- Der Verkehr und das Nachladen der Stadt legen je Bild weniger neuen Speicher an. Das Programm muss dadurch seltener aufräumen.
- Der Problembericht nennt, ob die Grafikstufe automatisch gewählt wurde, wie viele Bilder im Takt kamen und wann die Anpassung an Wärme oder Last umgeschaltet hat.
- Lernstand und Spielstände bleiben erhalten.

## A 1.42.0
Das Spiel kommt schneller ins Bild: beim Betreten arbeitet das Laden auf mehreren Kernen gleichzeitig, und der Bildschirm wird dabei seltener angehalten.

- Spielinhalt und Grafik werden beim Betreten gleichzeitig geladen statt nacheinander.
- Die Stadt rund um die Spielfigur, die Autos, die Spielfigur selbst und die Innenräume werden gleich nach dem Spielstand vorbereitet, nicht erst nach dem Aufbau der Spielansichten. Dabei bleibt immer ein Kern für die Bedienung frei.
- Die Namensschilder der Häuser und das erste Zeigen der Spielansichten laufen in kleinen Schritten; dazwischen kann das Bild weiterlaufen.
- Am Handy räumt das Programm seinen Arbeitsspeicher beim Laden seltener auf. Jedes Aufräumen hält den Bildschirm kurz an; beim Betreten des Spiels waren das bisher sehr viele.
- Die Zeitmessung der Grafikkarte liest ihre Uhr nur noch in jedem 30. Bild. Das Lesen kostete am Handy bei jedem Bild über eine Millisekunde.
- Am Aussehen ändert sich nichts. Lernstand und Spielstände bleiben erhalten.

## A 1.41.0
Das Spiel startet ohne langes Einfrieren: der Bildschirm bleibt beim Betreten des Spiels beweglich, und der Problembericht zeigt genauer, wo die Zeit bleibt.

- Nach dem Laden des Spielstands baut das Spiel die Spielansichten, die Ortsliste und die Namensschilder jetzt in kleinen Schritten auf. Dazwischen kann das Bild weiterlaufen; vorher stand der Bildschirm dabei am Stück, auf manchen Tablets mehrere Sekunden.
- Die Innenräume werden beim Betreten jetzt vollständig im Hintergrund vorbereitet; der Bildschirm muss darauf nicht mehr warten.
- Die Messung „Spiel betreten“ endet jetzt erst am ersten Bild der Stadt nach dem Laden des Spielstands, nicht schon am leeren Himmel während des Ladens. Die Zeit ist dadurch auf manchen Geräten höher als vorher angezeigt, aber ehrlich.
- Der Problembericht nennt jeden Schritt beim Betreten des Spiels mit seiner Zeit und das längste Stück, in dem der Bildschirm nicht weiterlaufen konnte. Diese Zeile bleibt auch erhalten, wenn die Grafik neu eingerichtet wird (zum Beispiel nach einem Wechsel der Einstellungen).
- Bei langsamen Bildern nach einem Tippen steht im Bericht zusätzlich, wie lange das Lesen aus der Datenbank gedauert hat.
- Am Aussehen ändert sich nichts. Lernstand und Spielstände bleiben erhalten.

## A 1.40.0
Wer Digitale Vernetzung (FIDV) lernt, bekommt im Spiel jetzt eigene Aufträge, Aufgaben und Zwischenfälle.

- Mit der Fachrichtung Digitale Vernetzung (FIDV) und dem neuen FIDV-Paket kommen 150 Aufträge, 130 Aufgaben mit mehreren Fassungen und 50 Zwischenfälle ins Spiel, verteilt über die Spieltage.
- Die Themen: Sicherheit vernetzter Systeme, cyber-physische Systeme und Industrie 4.0, Sensoren und Aktoren, Signale und Messdaten, Steuern und Regeln, Feldbusse, IoT-Protokolle und Funk, Netzplanung, Betrieb und Wartung, Inbetriebnahme und Fehlersuche sowie Angriffe und Anomalien. Dazu kommt eine durchgehende Geschichte in sechs Abschnitten.
- Viele Aufgaben nutzen die neuen Formen: Lücken in einer Konfiguration oder einem Programm füllen, Schritte in die richtige Reihenfolge bringen und Tabellen ausfüllen.
- Wer eine andere Fachrichtung spielt, merkt davon nichts. Lernstand und Spielstände bleiben erhalten.

## A 1.39.0
Wer Daten- und Prozessanalyse (FIDP) lernt, bekommt im Spiel jetzt eigene Aufträge, Aufgaben und Zwischenfälle.

- Mit der Fachrichtung Daten- und Prozessanalyse (FIDP) und dem neuen FIDP-Paket kommen 150 Aufträge, 130 Aufgaben mit mehreren Fassungen und 50 Zwischenfälle ins Spiel, verteilt über die Spieltage.
- Die Themen: Geschäftsprozesse, Prozessmodelle (BPMN und EPK), Prozessoptimierung, Kennzahlen, Datenquellen, Datenqualität, SQL, Statistik, maschinelles Lernen, Auswertung und Berichte sowie Datenschutz. Dazu kommt eine durchgehende Geschichte in sechs Abschnitten.
- Viele Aufgaben nutzen die neuen Formen: Schritte in die richtige Reihenfolge bringen, falsche Zeilen markieren und Tabellen ausfüllen.
- Wer eine andere Fachrichtung spielt, merkt davon nichts. Lernstand und Spielstände bleiben erhalten.

## A 1.38.0
Die Spielfigur geht nicht mehr durch Laternen und Bäume, die Parks sind zu jedem Fest neu geschmückt, im Möbelhaus gibt es zu jedem Fest eigene Dekoration für die Wohnung, und wer Anwendungsentwicklung (FIAE) lernt, bekommt im Spiel die eigenen Aufträge.

- Die Figur bleibt an jeder Straßenlaterne, an jedem Baum vor den Häusern und an jedem Parkbaum stehen, beim Gehen mit Tasten oder Stick genauso wie auf einem angetippten Weg. Angetippte Wege führen um Mast und Stamm herum; jedes Ziel, das vorher erreichbar war, bleibt erreichbar.
- Zu Weihnachten, Silvester, Ostern und Halloween steht in jedem der drei Parks eine eigene Szene: zum Beispiel ein Weihnachtsbaum mit Geschenken, eine Schneeballschlacht und ein Geschenkezug, Raketen und Feuerwerk mit Neujahrsglocke, eine Osterwiese mit Riesen-Ei und Osternest, ein Gruselfriedhof, ein Hexenplatz und ein Kürbisfeld mit Vogelscheuche.
- Jedes Fest hat seine eigene Laterne, im Park und klein an den Haustüren: zu Weihnachten mit Tannengrün und Schleife, zu Silvester mit zwei Leuchtkugeln, zu Ostern eine alte Gaslaterne, zu Halloween eine schmiedeeiserne mit hängendem Licht. Sie leuchten nachts und stehen so weit neben der Tür, dass nichts in die Tür oder den Weg ragt.
- Im Möbelhaus steht während eines Festes oben eine eigene Karte „Fest-Deko“: zu Weihnachten Weihnachtsbaum, Schneemann mit Hut, Lebkuchenhaus, Geschenke-Stapel, Spielzeug-Zug und Weihnachtslaterne, zu Silvester Raketenreihe, Raketen-Batterie, Wunderkerzen und Silvesterlaterne, zu Ostern Osterhase, Küken, Osternest, Riesen-Osterei, Osterzaun und Osterlaterne, zu Halloween Gruselbaum, Kürbis-Laternen, Grabsteine mit Kerzen, Halloween-Bank, Geist, Hexenkessel, Vogelscheuche und Grusellaterne. Die Fest-Deko gibt es auch im Online-Shop am PC, aber nur während ihres Festes.
- Gekaufte Fest-Deko stellst du in der Wohnung auf wie jedes Möbel. Sie bleibt auch nach dem Fest stehen, bis du sie einpackst, und lässt sich wie alle Möbel zum halben Preis zurückverkaufen.
- Mit der Fachrichtung Anwendungsentwicklung (FIAE) und dem FIAE-Paket kommen dessen Aufträge, Aufgaben und Zwischenfälle jetzt ins Spiel.
- In der Bank steht der Weihnachtsbaum wieder an seinem früheren Platz.
- Lernstand und Spielstände bleiben erhalten.

## A 1.37.0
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

## A 1.36.0
Für die Fachrichtung Anwendungsentwicklung (FIAE) gibt es jetzt die ersten eigenen Spielaufgaben. Sie kommen mit einem neuen Stand des FIAE-Pakets, nicht mit der App selbst.

- Das FIAE-Paket bringt 150 Aufträge, 130 Aufgabenvorlagen mit zusammen 349 Varianten und 50 Zwischenfälle mit. Dazu gehört die Kampagne „Talbahn unterwegs“: In sechs Abschnitten entsteht eine Fahrgast-App für die Talbahn, von den Anforderungen bis zur Veröffentlichung.
- Die Aufgaben nutzen alle Formen, die das Spiel kann, auch Code-Lücke, Zeile markieren und Tabelle ausfüllen. Jede Aufgabe wurde fachlich unabhängig geprüft.
- Im Spiel erscheinen die neuen Aufgaben erst mit einer der nächsten Versionen; bis dahin bleibt alles, was du spielst, gleich.
- Im Problembericht steht ein Prozessortakt unter 0,1 GHz jetzt als „unbekannt“. Manche Android-Geräte melden für schlafende Kerne einen solchen Unsinnswert.
- Lernstand und Spielstände bleiben erhalten.

## A 1.35.0
Der Block „Gerät und Hardware“ im Problembericht ist auf Android-Handys und -Tablets jetzt vollständig. Bisher standen dort an mehreren Stellen nur „unbekannt“ oder eine falsche Systemangabe.

- Die Zeile „Gerät“ nennt auf Android jetzt die Android-Version, die Stufe der Schnittstelle und den Prozessortyp, zum Beispiel „Handy · Android 17 (API 37) · arm64“, statt einer abgeschnittenen Linux-Angabe.
- Der Prozessor steht mit seinem Chip-Namen da (zum Beispiel „QTI SM8650“), dazu die Zahl der Kerne und der höchste Takt je Kerngruppe.
- Der freie Speicher im Datenordner wird auch auf Android gelesen und steht jetzt überall zusammen mit der Gesamtgröße da.
- Der Bildschirm nennt Bildpunkte, Dichte in dpi, die aktuelle und die höchste Bildrate (zum Beispiel 120 Hz), die Schriftgröße des Systems und ob das Gerät hoch oder quer gehalten wird.
- Wurde das Spiel in dieser Sitzung noch nicht geöffnet, nennt die Zeile „Grafik“ die zuletzt bekannte Grafik mit dem Zusatz „aus früherer Sitzung“.
- Neu ist die Zeile „Energie“: Energiesparmodus an oder aus, Wärmestufe des Geräts, Akkustand und ob das Gerät gerade lädt. Das hilft, Ruckeln zu erklären. Am PC steht dort „unbekannt“.
- Persönliches kommt weiterhin nie in den Bericht: kein Gerätename, keine Seriennummer, keine Geräte-Kennung. Lernstand und Spielstände bleiben erhalten.

## A 1.34.0
Im Spiel gibt es jetzt vier neue Aufgabenformen für die Fachrichtungen FIAE, FIDP und FIDV. Sie erscheinen, sobald ein Fachrichtungs-Paket solche Aufgaben mitbringt; heute bringt noch keines welche mit, was du spielst, bleibt also gleich.

- Code-Lücke: Ein Stück Code mit nummerierten Lücken. Für jede Lücke tippst du die passende Antwort an.
- Reihenfolge: Schritte mit „Hoch“ und „Runter“ in die richtige Folge bringen.
- Zeile markieren: In Code oder einem Protokoll die fehlerhaften Zeilen antippen; nochmal tippen hebt die Markierung auf.
- Tabelle ausfüllen: Antippen wechselt ein Feld von „?“ zu 0, dann 1, dann wieder „?“.
- Gelöst ist eine Aufgabe, wenn alles stimmt. Danach steht da, wie viele Teile richtig waren und was nicht stimmte.
- Lange Codezeilen brechen am Handy nur an sinnvollen Stellen um (nach Klammer, Komma, Punkt oder Leerzeichen), nie mitten im Wort; die Fortsetzung bleibt eingerückt.
- Ein Fachrichtungs-Paket mit fehlerhaften Spielaufgaben wird nicht geladen, statt still Teile wegzulassen. Lernstand und Spielstände bleiben erhalten.

## A 1.33.0
Im Spiel ändert sich nichts Sichtbares. Die App ist jetzt darauf vorbereitet, dass die Fachrichtungs-Pakete für FIAE, FIDP und FIDV später eigene Spielaufgaben mitbringen.

- Spiel und Stadtbau-Werkzeug lesen diese Aufgaben dann an genau einer gemeinsamen Stelle und prüfen sie nach denselben Regeln wie die Aufgaben der App. So zeigen beide immer dieselben Aufgaben.
- Aufgaben einer Fachrichtung zählen wie jede andere Aufgabe zu den Aufträgen des Tages.
- Heute bringt noch kein Paket solche Aufgaben mit; was du spielst, bleibt genau gleich. Lernstand und Spielstände bleiben erhalten.

## A 1.32.0
Der Problembericht nennt jetzt auch das Gerät, auf dem die App läuft. So lässt sich bei einer Meldung ohne Rückfrage ablesen, welches Gerät es ist und wie gut die App dort läuft.

- Unter den bisherigen Angaben steht ein neuer Block „Gerät und Hardware“: Hersteller und Modell, System, Prozessor mit Kernen und Threads, Arbeitsspeicher (gesamt und frei), freier Speicher im Datenordner, Grafik, Bildschirm (Auflösung, Skalierung, Bildrate, am Handy hoch oder quer) und die Einstellungen Grafikstufe, Bilder je Sekunde und Vollbild.
- Hast du in dieser Sitzung gespielt, steht dort auch, wie viele Bilder je Sekunde das Spiel im Mittel geschafft hat und wie lange das langsamste Bild gedauert hat.
- Was das Gerät nicht verrät, heißt „unbekannt“; der Bericht geht trotzdem.
- Persönliches kommt nie in den Bericht: kein Rechner- oder Benutzername, keine Seriennummer, keine Geräte- oder Werbe-Kennung, keine MAC- oder IP-Adresse, keine Konten.
- Sonst ändert sich nichts; Lernstand und Spielstände bleiben erhalten.

## A 1.31.0
Im Spiel hat jetzt jede Fachrichtung ihre eigenen Spielstände. Wer FIAE, FIDP oder FIDV gewählt hat, spielt eigene Plätze; dein bisheriger Spielstand bleibt vollständig erhalten und gehört zu FISI.

- Unter „Spielstände“ steht oben die gewählte Fachrichtung mit ihrem Kürzel. Jede Fachrichtung hat drei eigene Plätze. Darunter zeigt die Karte „Andere Fachrichtungen“, wie viele Spielstände die anderen haben und an welchem Arbeitstag sie stehen.
- Wechselst du unter Optionen › Ausbildung die Fachrichtung, sagt dir ein Fenster, dass dein bisheriger Spielstand gespeichert bleibt. Beim nächsten Öffnen des Spiels siehst du die Plätze der neuen Fachrichtung. Wechselst du zurück, spielst du genau dort weiter, wo du aufgehört hast.
- Die Bestenliste führt jede Fachrichtung für sich. Alle bisherigen Einträge gehören zu FISI. Der Lernfortschritt gilt weiter für alle gemeinsam.
- In FIAE, FIDP und FIDV gibt es im Spiel bis auf Weiteres die gemeinsamen Wirtschafts-Aufgaben. Fehlt das Fachrichtungs-Paket, steht oben in der Übersicht der Hinweis „Lade das Paket für deine Aufgaben“ mit dem Knopf „Paket laden“.
- Sicherung, Rücksicherung und der Abgleich zwischen PC und Handy nehmen die Spielstände aller Fachrichtungen mit. Eine ältere Version der App zeigt weiter nur die FISI-Spielstände.

## A 1.30.0
Die App lädt jetzt nur noch die Lerninhalte deiner Fachrichtung. Auch die Inhalte für FISI kommen ab dieser Version als eigenes Fachrichtungs-Paket (etwa 1 MB), so wie schon die Inhalte für FIAE, FIDP und FIDV. Dein Lernstand bleibt dabei vollständig erhalten.

- Beim ersten Start fragt die App wie bisher nach deiner Fachrichtung. Danach fragt sie, ob sie die Inhalte dieser Fachrichtung jetzt laden soll („Laden“ oder „Später“). Am Handy ohne WLAN kommt vorher die Rückfrage zu den mobilen Daten mit der Größe des Pakets. Solange du noch keine Fachrichtung gewählt hast, zeigt die Startseite keinen Hinweis auf fehlende Inhalte.
- Wer schon mit FISI gelernt hat, wird beim ersten Start nach dem Update einmal gefragt, ob die FISI-Inhalte jetzt geladen werden sollen. Bis du sie lädst, ruhen sie; die Startseite zeigt solange eine Karte mit „Laden“. Nichts geht verloren.
- Wer bei der Frage nach der Fachrichtung „Überspringen“ wählt, hat noch keine Fachrichtung gewählt: die App zeigt dann die gemeinsamen Inhalte (AP1 und WiSo) und lädt nichts. Eine Karte auf der Startseite bietet „Fachrichtung wählen“ an; der Knopf öffnet dieselbe Frage wie beim ersten Start.
- Ohne Verbindung kannst du die gemeinsamen Inhalte sofort nutzen; das Paket lädst du später über die Karte auf der Startseite oder unter Optionen › Inhaltspakete.
- Die Nummern der Karteikarten, Quizfragen, Szenarien und Testprojekte bleiben genau gleich. Im Spiel ändert sich nichts: die Projekte der eigenen Firma gibt es weiter in jeder Fachrichtung.

## A 1.29.0
Im Spiel ändert sich nichts. In der gemeinsamen Grundlage von Spiel und Stadtbau-Werkzeug kann die Prüfung einer Stadt die fertig gebaute Stadt jetzt an einen anderen Teil weitergeben, damit das Werkzeug sie nicht zweimal baut.

- Das Spiel selbst nutzt das nicht; was du siehst und was gezählt wird, bleibt genau gleich.
- Spielstand und Lernstand bleiben erhalten.

## A 1.28.0
Im Spiel ändert sich nichts Sichtbares. Einige Rechnungen der gemeinsamen Grundlage von Spiel und Stadtbau-Werkzeug laufen schneller und kommen genau zum selben Ergebnis wie bisher.

- Beim Zeichnen der Stadt wird für jedes Bild einmal festgelegt, was die Kamera sieht, statt für jedes Haus und jeden Baum neu. Gezeichnet wird genau dasselbe.
- Beim Aufstellen der Laternen sucht das Spiel die nächste Straße nur noch in der Nähe statt in der ganzen Stadt. Jede Laterne steht genau am selben Platz wie bisher.
- Die Suche nach einem Weg zu Fuß findet die nächste begehbare Stelle schneller. Die Wege sind genau gleich.
- Spielstand und Lernstand bleiben erhalten.

## A 1.27.0
Am Handy und Tablet stehen die beiden Sticks zum Gehen und Drehen jetzt fest unten in den Ecken. Unter „Knöpfe anordnen“ kannst du sie wie die runden Knöpfe verschieben und größer oder kleiner stellen, und jeden Knopf und jeden Stick einzeln ausblenden. Am PC und am Tablet zeigt „Mehr“ nichts mehr doppelt, und oben steht, welche Abschlussprüfung du gerade siehst.

- Die Sticks sind von Anfang an zu sehen: links unten der Stick zum Gehen, rechts unten der Stick zum Drehen der Ansicht (in der Ich-Sicht zum Umsehen). Setz den Daumen auf einen Stick und zieh ihn ein Stück; der Ring bleibt an seinem Platz, der Knopf in der Mitte folgt dem Daumen. Beide gehen zugleich.
- Ein kurzer Tipp neben die Sticks bleibt wie bisher Antippen zum Gehen.
- Unter Optionen > Steuerung > „Knöpfe anordnen“ sind die Sticks wie die Knöpfe gestrichelt umrandet und tragen ihren Namen („Gehen“, „Drehen“). Du kannst sie überall hinschieben, wo Platz ist (auch beide auf eine Seite), und von 50 bis 150 % groß stellen. Hoch- und Querformat haben weiter je eine eigene Anordnung.
- Neu ist dort der Knopf „Ausblenden“: tippe einen Knopf oder Stick an und blende ihn aus. Er wird blass, in ihm steht „ausgeblendet“, und ein Satz sagt, was dann fehlt (zum Beispiel „Springen geht am Handy dann nicht.“). Mit „Einblenden“ holst du ihn zurück, mit „Alle einblenden“ alle auf einmal; auch „Standard“ holt alle ausgeblendeten zurück. Ausblenden gilt für Hoch- und Querformat zusammen.
- Ein ausgeblendeter Stick erscheint wie früher erst unter dem Daumen, wenn du ihn unten in seiner Hälfte aufsetzt. Ein ausgeblendeter Knopf gibt seinen Platz frei.
- In Optionen > Steuerung gibt es dazu zwei Schalter: „Stick zum Gehen immer sichtbar“ und „Stick zum Drehen immer sichtbar“. Sie bedeuten dasselbe wie „Ausblenden“ unter „Knöpfe anordnen“.
- Der Hinweis unter „Knöpfe anordnen“ liegt nie mehr über einem Knopf, einem Stick oder der Leiste oben; bei großer Schrift wird er dafür schmaler.
- Eine früher gespeicherte Anordnung der Knöpfe bleibt gültig; die Sticks stehen dann an ihrem Platz in den Ecken.
- Wo links die Seitenleiste steht (PC und Tablet), zeigt „Mehr“ nur noch „Testprojekte“ und „Mein Projekt“. Fortschritt, Optionen und Hilfe stehen dort schon links in der Leiste.
- Wird das Fenster oder Tablet so schmal (oder die Schrift so groß), dass die Leiste unten steht, zeigt „Mehr“ wie am Handy alle fünf Karten.
- In der Seitenleiste fällt die graue Zeile „ABSCHLUSSPRÜFUNG FISI“ (bzw. FIAE, FIDP, FIDV) unter „Start“ weg. Dafür steht oben über AP1 und AP2 der ganze Pfad, zum Beispiel „PRÜFUNG / ABSCHLUSSPRÜFUNG FISI / AP1“.
- Am Handy bleibt alles wie bisher, auch „Mehr“ mit allen fünf Karten und der Pfad „ABSCHLUSSPRÜFUNG FISI / AP1“.
- Was im Spiel gezählt wird (Spielzeit, Wege, Aufgaben), bleibt genau gleich. Dein Spielstand und dein Lernstand bleiben erhalten.

## A 1.26.0
Für die Fachrichtung Anwendungsentwicklung (FIAE) gibt es neue Prüfungsaufgaben zum Üben: 60 Karteikarten, 80 Quizfragen und 20 AP2-Übungsaufgaben.

- Die 20 neuen Übungsaufgaben verteilen sich gleich auf die beiden Prüfungsbereiche: 10 zur Planung und Umsetzung eines Softwareprodukts und 10 zur Entwicklung und Umsetzung von Algorithmen. Jede hat drei Teile mit Musterlösung, gerechnete Werte sind nachvollziehbar vorgerechnet.
- Die Karteikarten und Quizfragen gehören zu den bekannten FIAE-Themen: Datenbanken und SQL, Algorithmen, Qualität von Software, Bedienoberflächen, objektorientierte Programmierung, Sicherheit, Schnittstellen, Spezifikation und Vorgehensmodelle.
- Die neuen Inhalte kommen mit dem Inhaltspaket FIAE (Stand 6). Wer FIAE gewählt hat, bekommt sie über „Inhaltspakete“; das Paket braucht diese Version der App.
- Systemintegration, Daten- und Prozessanalyse und Digitale Vernetzung bleiben genau wie bisher. Bisherige Karten, Fragen und Aufgaben bleiben unverändert. Dein Lernstand bleibt erhalten.

## A 1.25.0
Für die Fachrichtung Digitale Vernetzung (FIDV) gibt es neue Prüfungsaufgaben zum Üben: 60 Karteikarten, 80 Quizfragen und 20 AP2-Übungsaufgaben.

- Die 20 neuen Übungsaufgaben verteilen sich gleich auf die beiden Prüfungsbereiche: 10 zur Diagnose und Störungsbeseitigung und 10 zu Betrieb und Erweiterung vernetzter Systeme. Jede hat drei Teile mit Musterlösung, gerechnete Werte sind nachvollziehbar vorgerechnet.
- Die Karteikarten und Quizfragen gehören zu den bekannten FIDV-Themen: Sicherheit vernetzter Systeme, Angriffe und Anomalieerkennung, Inbetriebnahme, Test und Diagnose, Betrieb, Überwachung und Wartung, Cyber-physische Systeme, Steuern und Regeln, Signale und Messdaten, Sensorik und Aktorik sowie Netzplanung.
- Die neuen Inhalte kommen mit dem Inhaltspaket FIDV (Stand 3). Wer FIDV gewählt hat, bekommt sie über „Inhaltspakete“; das Paket braucht diese Version der App.
- Systemintegration, Anwendungsentwicklung und Daten- und Prozessanalyse bleiben genau wie bisher. Bisherige Karten, Fragen und Aufgaben bleiben unverändert. Dein Lernstand bleibt erhalten.

## A 1.24.0
Für die Fachrichtung Daten- und Prozessanalyse (FIDP) gibt es neue Prüfungsaufgaben zum Üben: 60 Karteikarten, 80 Quizfragen und 20 AP2-Übungsaufgaben.

- Die 20 neuen Übungsaufgaben verteilen sich gleich auf die beiden Prüfungsbereiche: 10 zur Prozessanalyse und 10 zur Datenqualität. Jede hat drei Teile mit Musterlösung, gerechnete Werte sind nachvollziehbar vorgerechnet.
- Die Karteikarten und Quizfragen gehören zu den bekannten FIDP-Themen: Geschäftsprozesse und Prozessanalyse, Prozessoptimierung, Kennzahlen, Auswertung und Visualisierung, Maschinelles Lernen, Datenquellen, Datenqualität, Datenschutz in der Analyse und SQL-Auswertungen.
- Die neuen Inhalte kommen mit dem Inhaltspaket FIDP (Stand 3). Wer FIDP gewählt hat, bekommt sie über „Inhaltspakete“; das Paket braucht diese Version der App.
- Systemintegration, Anwendungsentwicklung und Digitale Vernetzung bleiben genau wie bisher. Bisherige Karten, Fragen und Aufgaben bleiben unverändert. Dein Lernstand bleibt erhalten.

## A 1.22.1
Beim Start des Spiels erscheint kein veraltetes Menü mehr.

- Bisher war beim Öffnen des Spiels auf jedem Gerät kurz eine Leiste mit „Einrichten“, „Orte“, „Ich-Sicht“, dem Handy-Knopf und „Spiel verlassen“ zu sehen, dazu oben links die Karte „3D startet …“, bevor die Auswahl der Spielstände kam. Dieses Menü gibt es so im Spiel nicht mehr.
- Dasselbe gilt nach dem Antippen von „Starten“: bis das erste Bild der Stadt zu sehen ist (ohne 3D: bis die Liste der Orte steht), erscheinen keine Knöpfe und keine Kopfzeile mehr. Danach sieht das Spiel genau aus wie bisher.
- Dauert das Laden länger als einen kurzen Augenblick (0,3 Sekunden), steht in der Mitte ein kleines Ladezeichen mit „Wird geladen …“, statt dass nur eine leere Fläche zu sehen ist. Es ist dasselbe Ladezeichen wie an anderen Stellen der App, passt sich der gewählten Farbe an, wächst mit großer Schrift mit und wird vom Screenreader vorgelesen. Es verschwindet von selbst, sobald die Auswahl der Spielstände oder das Spiel da ist.
- Kann das Spiel ausnahmsweise nicht geladen werden, ist wie bisher der Knopf „Spiel verlassen“ zu sehen.
- Was im Spiel gezählt wird (Spielzeit, Wege, Aufgaben), bleibt genau gleich. Dein Spielstand und dein Lernstand bleiben erhalten.

## A 1.22.0
Fährst du mit dem Zug in eine andere Stadt, siehst du jetzt den Zug: er fährt am Bahnhof ein, deine Figur steigt ein, und in der anderen Stadt kommst du am Bahnsteig an. Ab und zu fährt auch ein Zug ohne dich durch den Bahnhof.

- Wählst du am Bahnhof „Zug nach …“, geht deine Figur auf den Bahnsteig, und der Zug fährt ein und hält. Deine Figur geht zur Tür und steigt ein. Das Bild wird dunkel, in der Mitte stehen „Fahrt nach …“ und die Dauer der Fahrt. In der anderen Stadt wird das Bild wieder hell („Ankunft in …“): deine Figur steht am Bahnsteig, und der Zug fährt weiter. Das Ganze dauert etwa zehn Sekunden, die Kamera bleibt dabei bei deiner Figur.
- Während dieser kurzen Szene kannst du nicht gehen und nichts antippen; Esc und die Zurück-Taste tun dann nichts. Danach geht alles wie gewohnt.
- Zeigt dein Gerät die Stadt nicht in 3D (nur die Liste der Orte), fährt der Zug wie bisher sofort, ohne Szene.
- Etwa alle sechs Minuten fährt ein Zug ohne Fahrgast durch den Bahnhof: er hält kurz am Bahnsteig und fährt dann weiter. Wählst du gerade dann „Zug nach …“, fährt dieser Zug zügig weg, und danach kommt dein Zug.
- Ohne Fahrt steht kein Zug mehr am Bahnsteig.
- Nachts leuchten am Zug die Fenster der Wagen, das Fenster in der Tür und die beiden Scheinwerfer vorn. Rahmen, Dach und die vordere Scheibe des Führerstands bleiben dunkel.
- Der Problembericht („Bericht senden“) zeigt bei manchen Tablets keine unsinnig große Wartezeit der Grafikkarte mehr an.
- Was im Spiel gezählt wird (Spielzeit, Wege, Aufgaben), bleibt genau gleich: eine Zugfahrt zählt wie bisher genau einmal. Dein Spielstand und dein Lernstand bleiben erhalten.

## A 1.21.1
Im Spiel ändert sich nichts Sichtbares. Die Prüfung der Stadt im Stadtbau-Werkzeug ist bei großen Städten deutlich schneller geworden; das Spiel und das Werkzeug nutzen dieselben Grundlagen.

- Für einige Rechnungen der Stadt (zum Beispiel „steht etwas zu nah an einem Gleis“, „wo treffen sich Straßen“, „liegt ein Punkt auf der Fahrbahn“) sucht das Programm jetzt nur noch in der Nähe des Punkts, statt jedes Mal die ganze Stadt durchzugehen. Das Ergebnis ist genau dasselbe wie bisher.
- Autos und Busse fahren im Spiel genau wie bisher. Was im Spiel gezählt wird (Spielzeit, Wege, Aufgaben), bleibt genau gleich. Dein Spielstand und dein Lernstand bleiben erhalten.

## A 1.21.0
Das 3D-Bild im Spiel kommt schneller auf den Bildschirm, weil es nicht mehr für jedes Bild kopiert wird. Das Bild sieht genau gleich aus.

- Bisher zeichnete das Spiel jedes 3D-Bild in einen eigenen Speicher; danach legte die Oberfläche für jedes Bild eine neue Fläche an und kopierte das ganze Bild hinein, erst dann kam es auf den Bildschirm. Auf Tablets wie dem Galaxy Tab A8 reichte die Zeit eines Bildschirmtakts dafür oft nicht. Jetzt zeichnet das Spiel abwechselnd in drei feste Bilder, und die Oberfläche zeigt das fertige Bild direkt, ohne Kopie. Die Grafikkarte hat dadurch je Bild weniger Arbeit, und das Bild ist früher zu sehen.
- Das Bild sieht in jeder Grafikstufe, bei Tag und Nacht, draußen und drinnen genau gleich aus wie bisher.
- Der neue Weg gilt für Android-Geräte und Linux. Unter Windows und am Mac zeichnet das Spiel vorerst wie bisher, weil die Grafik dort die Bilder nicht auf diese Art teilen kann; dort ändert sich nichts.
- Kann ein Gerät den neuen Weg nicht (zum Beispiel ohne passende Grafik), zeichnet das Spiel von allein wie bisher. Tritt dabei ein Fehler auf, wechselt es für den Rest der Sitzung auf den bisherigen Weg, statt ein schwarzes Bild zu zeigen. Der Problembericht („Bericht senden“) nennt, welcher Weg genutzt wird.
- Hatte das Spiel dein Gerät beim ersten Spielen auf 30 Bilder je Sekunde gestellt, misst es nach diesem Update einmal neu. Schafft dein Gerät jetzt 60 Bilder je Sekunde gleichmäßig, bekommt es wieder seine ursprüngliche Grafikstufe. Das geschieht nur, wenn du die Grafikstufe nie selbst gewählt hast; eine eigene Wahl bleibt immer.
- Das Stadtbau-Werkzeug zeichnet seine 3D-Ansicht auf dieselbe Weise.
- Was im Spiel gezählt wird (Spielzeit, Wege, Aufgaben), bleibt genau gleich. Dein Spielstand und dein Lernstand bleiben erhalten.

## A 1.20.4
Schwächere Tablets starten das Spiel mit 30 Bildern je Sekunde, die Figur geht beim Loslassen des Sticks nicht mehr ein Stück zurück, und einige Knöpfe im Spiel reagieren schneller.

- Beim ersten Spielen nach einer neuen Installation misst das Spiel einmal, ob dein Gerät 60 Bilder je Sekunde gleichmäßig schafft. Schafft es das nicht, stellt es die Grafik auf 30 Bilder je Sekunde, die dann gleichmäßig kommen; das Bild sieht sonst genau gleich aus. Das geschieht nur, wenn du die Grafikstufe nie selbst gewählt hast. Eine eigene Wahl bleibt immer, und in den Optionen kannst du jederzeit jede Stufe wählen.
- Lässt du den Stick los, federt der Daumen oft kurz über die Mitte hinaus in die Gegenrichtung. Die Figur ging dann ein kleines Stück zurück. Das filtert das Spiel jetzt heraus. Willst du wirklich umkehren, wirkt ein deutlicher Ausschlag in die Gegenrichtung sofort und ein kleiner nach etwas mehr als einer Zehntelsekunde.
- Das Spiel-Handy mit „Aufträge“ öffnet schneller: die Liste der erledigten Aufträge wird erst gebaut, wenn du den Reiter „Erledigt“ wählst. Tippst du auf einen Ort der Karte, sucht das Spiel den Weg schon, während dein Finger noch auf dem Bildschirm liegt.
- Der Problembericht („Bericht senden“) zeigt jetzt genauer, wohin die Zeit eines Bilds geht (bis der Bildschirm das Bild übernimmt, Kopieren des 3D-Bilds, Zeichnen der Oberfläche, Warten der Grafik) und den Takt der Grafik, dazu das Ergebnis der Messung nach dem Start. Bei jeder Zeile „zurück gegen die Gehrichtung“ steht jetzt auch, wenn eine Wand die Figur seitlich abgleiten ließ, wenn sie im Bild davor um eine Ecke ging oder wenn die Kamera die Figur nach einer Wende einholt.
- Die Grafik verwirft am Ende jedes Bilds Zwischenspeicher, die niemand mehr liest. Das spart auf Tablets Arbeit; das Bild bleibt genau gleich.
- Was im Spiel gezählt wird (Spielzeit, Wege, Aufgaben), bleibt genau gleich. Dein Spielstand und dein Lernstand bleiben erhalten.

## A 1.20.3
Das Gehen im Spiel ruckelt auf Tablets seltener, und der Problembericht zeigt jetzt auch, wie lange die Grafik eines Geräts für ein Bild braucht.

- Bleibst du beim freien Gehen stehen, schreibt das Spiel die gegangene Zeit in den Spielstand. Das geschah bisher mitten im Zeichnen eines Bilds; am Tablet stand das Bild dabei bis zu einer Zwanzigstelsekunde still. Jetzt wird es gleich nach dem Bild geschrieben. Was geschrieben wird, bleibt genau gleich.
- Der Problembericht („Bericht senden“) zeigt jetzt alle 10 Sekunden und bei jedem langsamen Bild, wie lange die Grafik des Geräts für das 3D-Bild brauchte und wie lange es dauerte, bis der Bildschirm das Bild übernommen hat, dazu die Größe des 3D-Bilds und die eingestellte Zahl der Bilder je Sekunde. Bei einem langsamen Bild steht außerdem, was in diesem Moment neu in die Grafik geladen wurde und welcher Knopf einen Finger bekam (auch wenn du auf seine Schrift getippt hast).
- Die Zeilen „zurück gegen die Gehrichtung“ im Bericht zählen jetzt nur noch, was wirklich zurückgeht: die Figur gegen ihre Richtung, die Kamera nur, wenn sie sich von der Figur entfernt. Holt die Kamera nach einer kurzen Umkehr der Figur auf, zählt das nicht mehr. Jede Zeile nennt den Anlass, zum Beispiel einen Stick, der beim Loslassen kurz in die Gegenrichtung zeigte.
- Am PC ändert sich nichts Sichtbares. Was im Spiel gezählt wird (Spielzeit, Wege, Aufgaben), bleibt genau gleich. Dein Spielstand und dein Lernstand bleiben erhalten.

## A 1.20.2
Gehen im Spiel ist auf Tablets und Handys gleichmäßiger, bei 30 und bei 60 Bildern je Sekunde.

- Der Bildschirm zeigt nur in festen Takten ein neues Bild (bei 60 Hz alle 16,7 Millisekunden). Bisher wartete das Programm nach jedem Bild eine bestimmte Zeit und bat dann um das nächste. Weil der Beginn eines Bilds selbst etwas wandert, kam das nächste Bild mal nach einem, mal nach zwei Takten. Bei 30 Bildern je Sekunde wechselten so kurze und lange Abstände, bei 60 fehlte ab und zu ein Bild. Jetzt zählt das Programm die Takte des Bildschirms selbst: bei 60 Bildern je Sekunde ist jeder Takt ein Bild, bei 30 genau jeder zweite.
- Wie weit die Figur, die Kamera und die Autos je Bild weitergehen, richtet sich jetzt nach der Zahl der Takte zwischen zwei gezeigten Bildern. Bisher zählte die gemessene Zeit zwischen zwei Zeichenvorgängen, die bis zu einen Takt danebenlag. Dann ging die Figur je Bild mal doppelt, mal gar nicht weit, und die Bewegung wirkte wie ein Vor und Zurück.
- Bleibst du vor einer Tür stehen, sucht das Spiel den Weg zur Tür schon im Hintergrund, während es kurz wartet, ob du weitergehst. Das Bild, in dem der Halt geschrieben wird, wird dadurch kürzer.
- Der Problembericht („Bericht senden“) zeigt bei langsamen Bildern jetzt auch die Takte des Bildschirms, welches Element einen Finger bekam und wie lange das dauerte, und jedes Bild, in dem die Figur oder die Kamera gegen die Gehrichtung ging.
- Am PC ändert sich nichts. Was im Spiel gezählt wird (Spielzeit, Wege, Aufgaben), bleibt genau gleich. Dein Spielstand und dein Lernstand bleiben erhalten.

## A 1.20.1
Gehen im Spiel ist auf schwächeren Tablets gleichmäßiger, und die Kamera springt beim Gehen nicht mehr zurück.

- Bei 30 oder 60 Bildern je Sekunde kamen die Bilder bisher ungleichmäßig: Das Programm wartete genau eine dreißigstel (bzw. sechzigstel) Sekunde und bat erst dann um das nächste Bild. Weil der Bildschirm nur in festen Takten ein neues Bild zeigt, kam die Bitte oft knapp zu spät, und das Bild erschien einen Takt später. Jetzt bittet das Programm etwas früher um das Bild, so dass es genau im richtigen Takt erscheint. Es werden dabei nie mehr Bilder als eingestellt.
- Die Figur und die Kamera bewegen sich jetzt je gezeigtem Bild um genau gleich viel weiter. Vorher wirkte die Bewegung dadurch auch bei 60 Bildern je Sekunde unruhig.
- Jedes Mal, wenn du beim freien Gehen stehen bleibst, schreibt das Spiel die gegangene Zeit in den Spielstand. Dabei wurde bisher der ganze Spielverlauf kopiert; mit einem langen Spielstand dauerte das am Tablet bis zu einer Zehntelsekunde, und das Bild stand kurz still. Jetzt wird nur noch kopiert, was sich ändern kann. Am PC braucht ein Halt dadurch nur noch rund ein Drittel des Speichers, und das wächst nicht mehr mit der Länge des Spielstands. Auch die Zahl der offenen Aufträge am Handy-Knopf wird nach einem bloßen Weg nicht mehr ganz neu gerechnet, weil ein Weg sie nie ändert. Ein Halt dauert am PC damit nur noch rund ein Drittel der Zeit.
- Bliebst du kurz vor einer Tür stehen, lief die Figur bisher von selbst das letzte Stück bis genau vor die Tür, oft ein kleines Stück zurück, und die Kamera ging mit. Jetzt bleibt die Figur dort stehen, wo du sie angehalten hast. „Hineingehen“ geht von dort wie bisher.
- Was im Spiel gezählt wird (Spielzeit, Wege, Aufgaben), bleibt genau gleich. Dein Spielstand und dein Lernstand bleiben erhalten.

## A 1.20.0
In der Prüfung im echten Format gibt es jetzt den Schreibtischtest als Tabelle zum Ausfüllen.

- Bei einem Schreibtischtest gehst du ein kleines Programm Schritt für Schritt durch und trägst ein, welchen Wert jede Variable nach jedem Schritt hat. Bisher war das ein freies Textfeld. Jetzt siehst du eine Tabelle mit einer Zeile je Schritt und einer Spalte je Variable. Was schon vorgegeben ist, steht grau in der Tabelle; du füllst nur die leeren Kästchen aus.
- Tippst du in ein Kästchen, wird die passende Zeile im Programmcode daneben (am PC) oder darüber (am Handy) farbig markiert. Mit der Eingabetaste springst du zum nächsten leeren Kästchen.
- Am Handy lässt sich die Tabelle seitlich wischen. Die Spalte mit der Zeilennummer bleibt dabei immer stehen.
- Springst du in ein Kästchen, das gerade nicht zu sehen ist, rollt die Tabelle von selbst so weit, dass das Kästchen ganz sichtbar ist. Das Kästchen, in dem du gerade schreibst, ist türkis umrandet. Beim Wischen hält die Tabelle immer am Anfang einer Spalte an, so ist kein Wert und kein „richtig: …“ halb abgeschnitten.
- Bei der Auswertung siehst du je Kästchen, ob es richtig war, und daneben die Musterlösung. Bewertet werden nur die Kästchen, die du ausfüllen solltest.
- Umgestellt sind drei Aufgaben: in AP1 die Sätze „Bootswerft Elbkrümmung GmbH“ (Aufgabe 4b) und „Backstube Mehlschwalbe GmbH“ (Aufgabe 4a), in AP2 Bereich 2 für FIAE der Satz „Bergbahnen Hohenfirst GmbH“ (Aufgabe 2a). Hattest du eine dieser Prüfungen gerade offen, wird deine bisherige Antwort zu genau dieser Teilaufgabe beiseitegelegt, weil sie nicht mehr in die Tabelle passt. Alle anderen Antworten bleiben.
- Das Programm kann jetzt auch die Ausgabe eines Programms und einen Datenauszug (Tabelle aus einer CSV-Datei oder ein JSON-Text) als Anlage zeigen. Beide lassen sich mit „Groß öffnen“ auf die ganze Fläche vergrößern, den CSV-Auszug kannst du zwischen Tabelle und Originaltext umschalten. Noch nutzt keine Aufgabe diese Anlagen; sie sind für kommende Prüfungssätze vorbereitet.
- Für Anwendungsentwicklung (FIAE) gibt es passend zu dieser Version ein neues Fachrichtungs-Paket. Ältere FIAE-Pakete passen nicht mehr zu ihr.
- Dein Lernstand, deine fertigen Prüfungen und deine Spielstände bleiben erhalten.

## A 1.19.1
Das Spiel läuft auf schwächeren Tablets und Handys wieder flüssig, auch mit einem langen Spielstand.

- Auf manchen Geräten, zum Beispiel einem Galaxy Tab A8, ruckelte die Stadt stark, und auch in Gebäuden. Der Grund: Das Programm hat zweimal in jeder Sekunde und nach jedem Schritt deinen ganzen bisherigen Spielverlauf neu durchgerechnet, um Uhrzeit, Ort und die Zahl der offenen Aufgaben oben anzuzeigen. Je länger du spielst, desto länger wird dieser Verlauf, und desto mehr Arbeit fiel dabei an.
- Jetzt merkt sich das Programm das Ergebnis und rechnet nur neu, wenn im Spiel wirklich etwas passiert ist. Am PC braucht die Anzeige oben dadurch weniger als ein Zehntel der Zeit und des Speichers.
- Was du im Spiel siehst und wie es sich verhält, bleibt genau gleich. Dein Spielstand und dein Lernstand bleiben erhalten.

## A 1.19.0
Der Bereich „Prüfung“ ist jetzt einheitlich aufgebaut: Alles, was du dort öffnest, bleibt innerhalb derselben Seite.

- Oben steht immer der Schalter AP1 | AP2, darunter Üben | Prüfen. Öffnest du Prüfungsfragen, Szenarien, einen Prüfungssatz oder eine einzelne Aufgabe, bleiben beide Schalter sichtbar. Eine Zeile „← Zurück“ mit dem Namen des Teils bringt dich einen Schritt zurück.
- Bei AP2 › Üben hat jeder Bereich (Bereich 1, Bereich 2, Wirtschafts- und Sozialkunde) eine eigene Karte mit Prüfungsfragen, Übungsaufgaben und einzelnen Aufgaben. Dein Stand in diesem Bereich steht klein darunter.
- Bei AP2 › Prüfen findest du je Bereich die Probeklausur und die Prüfung im echten Format.
- Die eigenen Seiten „AP1-Szenarien“ und „AP2-Szenarien“ gibt es nicht mehr. Die Fallaufgaben heißen jetzt „Übungsaufgaben“ und stehen unter Üben beim passenden Teil. Die Fallaufgaben zur Wirtschafts- und Sozialkunde aus AP1 findest du bei AP2 unter „Wirtschafts- und Sozialkunde“. Was du schon bearbeitet hast, zählt weiter.
- Die Karte zum Abschlussprojekt unter AP2 ist nur noch ein Hinweis. Testprojekte und „Mein Projekt“ findest du unter „Mehr“, am PC jetzt auch als eigener Punkt „Mehr“ in der Seitenleiste.
- Am PC steht die Zeile mit der Version jetzt oben neben dem Logo unter „Lernplattform“, damit sie immer zu sehen ist.
- Auch Suche, Notizblock, „Jetzt üben“ im Fortschritt, „Wiederholen“ auf der Startseite und die Tafel im Spiel öffnen Fragen und Szenarien jetzt innerhalb der Prüfungsseite.
- Dein Lernstand, die Lerninhalte, die Prüfungen und deine Spielstände bleiben genau gleich.

## A 1.18.0
Eine Aufräum-Version: alte, längst ersetzte Lerninhalte sind jetzt ganz aus dem Programm entfernt.

- Gelöscht sind 47 Karteikarten und 81 Quizfragen in einer älteren Fassung, die schon seit früheren Versionen durch eine verbesserte Fassung ersetzt und nicht mehr zu sehen waren, dazu die 10 alten Prüfungssätze für Anwendungsentwicklung (FIAE) und die 6 älteren Fassungen einzelner FIAE-Sätze. Was du beim Lernen siehst, bleibt gleich: dieselben Karten, Fragen und Prüfungssätze in derselben Reihenfolge.
- Dein Lernstand bleibt erhalten. Steht darin noch ein Eintrag mit dem alten Text einer Frage, schreibt das Programm ihn beim ersten Start einmal auf den heutigen Text um. Vorher legt es eine Kopie deines Lernstands an. Diese Prüfung läuft bei jedem Start mit; sie fällt erst in einer späteren Version weg, wenn alle Geräte mindestens diese Version haben.
- Gleichst du deinen Lernstand zwischen mehreren Geräten ab, aktualisiere bitte alle Geräte auf diese Version, bevor du wieder abgleichst.
- Hattest du eine Prüfung im echten Format mit einem der gelöschten Sätze offen, wird sie beim Öffnen beendet und nicht gewertet. Ein Hinweis sagt dir das. Deine fertigen Prüfungen bleiben im Verlauf.
- „Lernstand übernehmen“ nimmt jetzt eine Sicherung der Lernplattform oder eine Abgleich-Datei. Die Datenbank der früheren App lässt sich dort nicht mehr wählen.
- Für FIAE, FIDP und FIDV gibt es passend zu dieser Version neue Fachrichtungs-Pakete. Ältere Pakete passen nicht mehr zu ihr.

## A 1.17.0
Die Leisten zum Wechseln der Seiten sind neu geordnet und haben neue, zweifarbige Symbole.

- Am Handy hat die untere Leiste jetzt fünf Knöpfe: Start, Prüfung, Lernen, Spiel und Mehr. „Prüfung“ öffnet deine Abschlussprüfung. Oben auf dieser Seite wählst du mit einem Schalter „AP1 20 %“ oder „AP2 80 %“. Das Programm merkt sich, welchen Teil du zuletzt offen hattest.
- Am PC steht in der Seitenleiste unter „ABSCHLUSSPRÜFUNG“ der Punkt „Prüfung“ mit AP1, AP2, den Bereichen von AP2 und dem Abschlussprojekt darunter. Unter „Lernen“ findest du Karteikarten, Notizblock und Rechner, danach Spiel und Fortschritt. Logo, Fachrichtung, Versionszeile und „Programm beenden“ bleiben, wo sie waren.
- Teil 1 und Teil 2 heißen jetzt überall so wie in der echten Prüfung: AP1 und AP2, auch im Feld „Deine Abschlussprüfung“ auf der Startseite.
- Unter „Mehr“ findest du am Handy jetzt auch die Testprojekte und dein eigenes Projekt.
- Neue Symbole: ein Sonnenaufgang für Start, eine Stoppuhr für Prüfung, ein Chip für Lernen, eine Stadt für das Spiel, ein Berg mit Flagge für den Fortschritt, ein Wegweiser für die Hilfe, ein Drehregler für die Optionen, ein Plus in einer Kachel für Mehr und ein Stecker für „Programm beenden“. Jedes Symbol hat einen kleinen Teil in der Akzentfarbe deiner Farbwelt. Die Lupe der Suche bleibt.
- Der gewählte Knopf ist deutlicher zu sehen: am Handy mit einer hellen Fläche hinter Symbol und Wort, am PC mit einer hinterlegten Zeile und einem farbigen Rand links.
- Dein Lernstand, die Lerninhalte, die Prüfungen und deine Spielstände bleiben genau gleich.

## A 1.16.0
Eine Pflege-Version für den Unterbau der 3D-Stadt.

- Der Programmteil, der die Stadt baut und zeichnet, ist jetzt in kleinere, nach Themen geordnete Dateien aufgeteilt. Am Programm selbst hat sich dadurch nichts geändert: Die Stadt, die Innenräume und jedes Bild sehen genau gleich aus wie vorher.
- Zwei sehr lange Prüfungen des Spiels laufen beim Testen jetzt allein statt neben anderen. Sie prüfen dasselbe wie vorher, sind unter Windows aber deutlich schneller fertig.
- Neu ist eine eigene Messreihe, die misst, wie schnell die Stadt beim allerersten Öffnen gebaut wird. Sie ändert keine Einstellung des Programms.
- Aussehen, Bedienung, dein Lernstand, die Lerninhalte, die Prüfungen und deine Spielstände bleiben genau gleich.

## A 1.15.0
Die Lernplattform ist jetzt so aufgebaut wie deine Abschlussprüfung: Teil 1, Teil 2 mit seinen Prüfungsbereichen und das Abschlussprojekt.

- Die Seitenleiste am PC zeigt oben „ABSCHLUSSPRÜFUNG“ mit dem Kürzel deiner Fachrichtung. Darunter stehen Teil 1 und Teil 2 und die Bereiche von Teil 2 mit denselben Namen wie auf dem Deckblatt der echten Prüfung, dazu das Abschlussprojekt. Unter „LERNEN“ findest du Karteikarten, Notizblock und Rechner, unter „SONSTIGES“ das Spiel und deinen Fortschritt. Hilfe, Optionen und „Programm beenden“ stehen unten.
- Am Handy hat die untere Leiste jetzt die Knöpfe Start, Teil 1, Teil 2, Lernen, Spiel und Mehr. Unter „Mehr“ findest du Fortschritt, Optionen, Hilfe und die ganze Liste der AP2-Szenarien.
- Jeder Teil und jeder Bereich hat zwei Reiter. Unter „Üben“ übst du die Prüfungsfragen und Szenarien, die zu diesem Teil gehören, und siehst deinen Stand. Einzelne Aufgaben aus den Prüfungssätzen kannst du mit Musterlösung ansehen. Unter „Prüfen“ startest du die Probeklausur dieses Teils oder einen Satz im echten Format.
- Teil 2 zeigt seine Bereiche als Karten mit Gewicht, jeweils mit „Üben“ und „Prüfen“. Die Karte des Projekts führt zu den Testprojekten und zu deinem eigenen Projekt.
- Die Startseite zeigt statt der vier Ringe das Feld „Deine Abschlussprüfung“ mit Teil 1 und Teil 2. Ein Tipp auf „Öffnen“ bringt dich direkt hin.
- Jede Seite, die es bisher gab, erreichst du mit höchstens zwei Klicks.
- Dein Lernstand, die Lerninhalte, die Prüfungen und deine Spielstände bleiben genau gleich.

## A 1.14.0
Die Fachrichtungen heißen jetzt mit denselben Kürzeln wie bei der IHK: FISI, FIAE, FIDP und FIDV.

- FISI steht für Systemintegration, FIAE für Anwendungsentwicklung, FIDP für Daten- und Prozessanalyse und FIDV für Digitale Vernetzung. So stehen die Kürzel auch unten auf den Seiten der echten Prüfung.
- Du siehst die neuen Kürzel bei der Wahl der Fachrichtung (in den Optionen unter „Ausbildung“ und bei der Frage beim ersten Start), bei den Fachrichtungs-Paketen (zum Beispiel „Fachrichtungs-Paket FIDP“) und in den Hinweisen, wenn ein Paket fehlt oder neue Inhalte da sind.
- Die Suche in den Optionen findet die Fachrichtungs-Wahl auch über die Kürzel, etwa mit „FIDP“.
- Die langen Namen der Fachrichtungen bleiben, wie sie sind.
- Deine gewählte Fachrichtung, dein Lernstand, deine geladenen Pakete und deine Spielstände bleiben genau gleich. Du musst nichts neu wählen oder laden.

## A 1.13.0
Im Spiel stehen die Hinweise nicht mehr unten auf dem Weg deiner Figur, sondern als schmale Zeile oben neben der Uhr.

- Kommt deine Figur an ein Möbelstück, eine Tür oder eine Haltestelle, steht der Hinweis oben: fett der Name, dahinter der Text, so weit er in die Zeile passt. Die Zeile ist nur so breit wie ihr Text: ein kurzer Hinweis bekommt eine kurze Zeile. Am schmalen Handy im Hochformat steht die Zeile unter der Uhr.
- Nach 6 Sekunden bleibt nur noch der Name stehen, blass. Gehst du weiter, verschwindet die Zeile ganz. Unten bleibt der Weg vor deiner Figur frei, dort stehen nur noch die Knöpfe zum Steuern.
- Tippst du auf die Zeile (am PC auch mit der Maus oder der Taste H), siehst du den ganzen Text oben. Noch einmal Tippen zeigt wieder nur den Namen, Weitergehen schließt ihn. Die Taste kannst du in den Optionen unter der Tastenbelegung ändern.
- Das Dreieck zum Ein- und Ausklappen des Hinweisfelds gibt es nicht mehr. Der Knopf für das Handy steht unten in der Mitte.
- Das Spiel verlässt du jetzt immer über das X oben rechts. Es ist überall zu sehen, auch beim Einrichten und ohne 3D. Den zweiten Knopf „Spiel verlassen“ unten gibt es nicht mehr.
- Beim Einrichten der Wohnung bleibt die Tafel unten wie bisher, nur ohne Dreieck.
- Der Screenreader liest jeden neuen Hinweis vor wie bisher.
- Dein Lernstand, die Lerninhalte und deine Spielstände bleiben genau gleich.

## A 1.12.0
In der Prüfung im echten Format zeichnest du Struktogramme jetzt selbst im Baukasten.

- In der Anwendungsentwicklung (Prüfungsbereich 2) gibt es eine Aufgabe, in der du ein Struktogramm zeichnest. Bisher war das eine Aufgabe auf Papier, jetzt zeichnest du es direkt im Programm.
- Du hast sieben Bausteine: Anweisung, Verzweigung, Fallauswahl, Zählschleife, Schleife mit Prüfung am Anfang (solange), Schleife mit Prüfung am Ende (wiederhole) und Aufruf. Tippe einen Baustein an, und er kommt an die Stelle, die unter „Neuer Block kommt“ steht: nach oder vor dem gewählten Block oder in einen Zweig.
- Du tippst einen Block im Bild oder in der Liste darunter an und schreibst seinen Text. Mit „Nach oben“, „Nach unten“ und „Heraus“ verschiebst du ihn, mit „Entfernen“ nimmst du ihn weg; hat er Inhalt, fragt das Programm vorher nach. Bei der Fallauswahl fügst du Fälle hinzu oder nimmst sie weg, „sonst“ steht immer am Ende.
- Das Bild folgt der üblichen Norm: Ein leerer Zweig zeigt „∅“, ein Aufruf hat doppelte Seitenlinien. Dein Text steht genau so da, wie du ihn eingibst.
- Nach dem Abgeben siehst du deine Zeichnung neben dem Musterbild, dazu eine Zählung der Bausteine, damit du selbst vergleichen kannst.
- Mit der Tastatur wählst du Blöcke mit den Pfeiltasten und öffnest das Textfeld mit der Eingabetaste; der Screenreader liest jeden Block vor.
- Die Aufgabe hat dafür eine neue Fassung bekommen. Dein Lernstand, die anderen Lerninhalte und Prüfungssätze und deine Spielstände bleiben genau gleich.

## A 1.11.0
In der Prüfung im echten Format hat der Baukasten am breiten Bildschirm jetzt die ganze Breite zum Zeichnen.

- Am PC und an breiten Bildschirmen steht eine Aufgabe, in der du im Baukasten zeichnest, jetzt über die ganze Breite. Ihre Anlagen stehen darunter. So passt das Use-Case-Diagramm ganz auf den Bildschirm, und du musst nicht mehr seitlich wischen; das Klassendiagramm passt ebenfalls ganz.
- Oben bleibt der Umschalter „Aufgabe / Anlagen“: „Aufgabe“ zeigt die volle Breite mit den Anlagen darunter, „Anlagen“ zeigt die Aufgabe wie bisher mit den Anlagen daneben. So hast du beim Schreiben die Anlagen mit einem Tipp neben dir.
- Aufgaben ohne Baukasten, die Bewertung sowie Tablet im Hochformat und Handy sehen genau aus wie bisher.
- Dein Lernstand, die Lerninhalte, die Prüfungssätze und deine Spielstände bleiben genau gleich.

## A 1.10.0
Das Spiel kann jetzt Räume übernehmen, die im Stadtbau-Werkzeug umgebaut wurden, und es verliert dabei keines deiner Möbel.

- Die Räume des Spiels (deine Wohnung, das Büro, die Serverfarm, die Zweigstelle und die Räume der Kunden) lassen sich ab jetzt im Stadtbau-Werkzeug umbauen. Kommt so ein Umbau mit einer neuen Stadt ins Spiel, baut das Spiel den Raum genau so, wie er im Werkzeug zu sehen war. Heute ist noch kein Raum umgebaut: Alles sieht aus wie bisher.
- Passt nach einem Umbau ein Möbelstück deiner Wohnung nicht mehr an seinen Platz, verschwindet es nicht: Es steht dann im Karton. Beim ersten Betreten nach dem Umbau sagt dir das Spiel einmal, welche Möbel betroffen sind. Tippe „Aufstellen“ und stell sie neu auf. Verkaufst du ein Möbelstück aus dem Karton, bekommst du denselben Betrag wie bisher.
- Die automatische Prüfung beim Start tippt Knöpfe erst an, wenn sie wirklich an der Stelle sitzen, und meldet einen hängenden Bildaufbau sofort mit Angaben. Das betrifft nur die Prüfung, nicht dich.
- Dein Lernstand, die Lerninhalte, die Prüfungen und deine Spielstände bleiben genau gleich.

## A 1.9.0
Am Handy und Tablet ordnest du die runden Knöpfe im Spiel jetzt selbst an und stellst für jeden die Größe ein.

- Unter Optionen › Steuerung gibt es den Knopf „Knöpfe anordnen“. Er öffnet das Spiel angehalten im Bearbeiten-Modus: Die Figur bleibt stehen, die Sticks und das Antippen ruhen, oben steht eine Leiste mit „Standard“, „Abbrechen“ und „Fertig“.
- Du verschiebst die sechs runden Knöpfe mit dem Finger: Springen, Hinknien, Hinlegen, die Handlung, die Ich-Sicht und das Spiel-Handy. Das X oben rechts und die Sticks bleiben, wo sie sind.
- Tippst du einen Knopf an, ist er gewählt (farbiger Ring). Oben stellst du mit dem Regler seine Größe von 50 bis 150 Prozent ein; die Mitte ist 100 Prozent, so groß wie bisher. Auch ein kleiner Knopf bleibt sicher zu treffen: Die Fläche zum Tippen ist immer mindestens so groß wie der kleinste Knopf bisher.
- Der Schalter „Raster“ oben ist an: Dann rastet ein Knopf in kleinen Schritten ein, und eine Linie zeigt, wenn er auf gleicher Höhe oder Linie mit einem anderen steht. Schaltest du ihn aus, ziehst du ganz frei. Das Programm merkt sich den Schalter.
- Ein Knopf kann nie auf einem anderen liegen, nie unter der Kopfzeile, der Leiste oder einer Kamera-Aussparung und nie so, dass für einen Stick kein Platz mehr bleibt. An so einer Stelle wird er rot, ein Satz sagt warum, und beim Loslassen springt er an die letzte passende Stelle zurück. Mit dem Screenreader wählst du einen Knopf und verschiebst ihn mit den Pfeilen oben.
- „Fertig“ speichert, „Abbrechen“ lässt alles, wie es war, „Standard“ bringt nach einer Rückfrage alle Knöpfe zurück an ihren Platz und auf 100 Prozent. Hochformat und Querformat haben je eine eigene Anordnung.
- Passt deine Anordnung auf einem Bildschirm einmal nicht, zum Beispiel weil die Leiste unten aufgeklappt ist, rückt ein Knopf nur dort ein Stück zur Seite. Geht es gar nicht, gilt der Standard, und das Spiel sagt dir das einmal.
- Ohne eigene Anordnung sieht das Spiel genau aus wie bisher. Am PC ändert sich nichts. Dein Lernstand, die Lerninhalte, die Prüfungen und deine Spielstände bleiben genau gleich.

## A 1.8.0
In der Prüfung im echten Format zeichnest du jetzt auch UML-Klassendiagramme und Use-Case-Diagramme selbst im Baukasten.

- Im Klassendiagramm setzt du Klassen, gibst jeder einen Namen und fügst mit „Attribut hinzufügen“ und „Methode hinzufügen“ Zeilen an. Klassen verbindest du mit „Verbinden …“: Assoziation, Vererbung, Aggregation oder Komposition. An Assoziation, Aggregation und Komposition wählst du an beiden Enden die Multiplizität (1, 0..1, *, 0..* oder 1..*). Bei Vererbung, Aggregation und Komposition zeigt die Spitze bzw. Raute in die richtige Richtung; mit „Richtung umkehren“ drehst du sie.
- Im Use-Case-Diagramm ist die Systemgrenze vorgegeben. Akteure stehen außerhalb, Anwendungsfälle innerhalb. Du verbindest sie mit Assoziation, «include», «extend» oder Generalisierung; die Pfeile zeigen in die richtige Richtung.
- Nach dem Abgeben vergleicht das Programm deine Zeichnung mit dem Musterbild und zeigt grün, was passt, und rot, was fehlt oder anders ist. Die Punkte vergibst du wie bisher selbst mit den Häkchen. Der Kopf der Bewertung nennt bei einem AE-Satz den AE-Bereich.
- Fünf Prüfungssätze der Fachrichtung Anwendungsentwicklung (AE) haben eine neue Fassung: Drei Teilaufgaben mit Klassendiagramm und zwei mit Use-Case-Diagramm werden jetzt im Baukasten gezeichnet statt auf Papier. Alle anderen Teilaufgaben und alle Themen der Sätze bleiben.
- Hast du AE gewählt, braucht die App dafür den neuen Stand des AE-Pakets. Sie zeigt nach dem Update wie beim ersten Mal die Karte „Für AE fehlt das Fachrichtungs-Paket“ mit dem Knopf „Laden“.
- Hast du einen dieser fünf Sätze gerade angefangen, läuft er mit der neuen Fassung weiter. Deine Antworten zu den geänderten Teilaufgaben bleiben gespeichert, werden aber nicht mehr gezeigt; das Programm sagt dir das einmal. Alle anderen Antworten bleiben, wie sie waren.
- Dein Lernstand, die übrigen Lerninhalte, die Prüfungen und deine Spielstände bleiben genau gleich.

## A 1.7.0
Kriechen sieht jetzt echt aus, und die Knöpfe für die Haltungen sind übersichtlicher.

- Beim Kriechen liegt deine Figur jetzt flach auf dem Bauch und robbt vorwärts: Ein Arm greift nach vorn, das Knie der anderen Seite zieht seitlich nach, dann wechseln die Seiten. Steht sie still, liegt sie ruhig auf dem Bauch, den Kopf leicht angehoben. Vorher kroch sie auf Händen und Knien. Weil die liegende Figur länger ist, braucht Kriechen drinnen jetzt etwas mehr freien Platz; wo er fehlt, sagt dir das Spiel wie bisher, dass hier kein Platz ist.
- Am Handy und Tablet sitzt rechts unten in der Ecke jetzt der große Knopf „Springen“. Darüber stehen im Bogen zwei kleinere Knöpfe: „Hinknien“ und „Hinlegen“. Jeder zeigt als kleine Figur, was er tut. Tippst du „Hinknien“, geht deine Figur in die Hocke; tippst du „Hinlegen“, legt sie sich hin. Hältst du „Hinknien“ gedrückt oder wischst du darauf nach unten, legt sie sich ebenfalls hin. Bist du in einer Haltung, zeigt der Knopf eine stehende Figur und leuchtet in deiner Programmfarbe: Ein Tipp darauf lässt dich wieder aufstehen. Der rechte Stick zum Umsehen beginnt jetzt neben den Knöpfen.
- Am PC stehen unten rechts drei kleine runde Symbole für Springen, Hinknien und Hinlegen, darunter jeweils die Taste (Leertaste, C und X oder deine eigene Belegung). Du kannst sie auch mit der Maus anklicken. Die Haltung, in der du gerade bist, leuchtet in deiner Programmfarbe.
- Dein Lernstand, die Lerninhalte, die Prüfungen und deine Spielstände bleiben genau gleich.

## A 1.6.0
Die Steuerung im Spiel ist jetzt stimmiger.

- Am PC dreht die Maus den Blick jetzt in die Richtung, in die du sie bewegst: Maus nach rechts schaut nach rechts, Maus nach links nach links. Das gilt mit der rechten Maustaste draußen und drinnen und in der Ich-Sicht auch mit der linken Taste. Vorher war es genau umgekehrt. Am Handy und Tablet dreht der rechte Stick schon so. Oben und unten bleiben, wie sie waren.
- Wenn du in der Ich-Sicht ein Gebäude betrittst, schaust du jetzt in den Flur, weg von der Eingangstür. Vorher behielt der Blick die Richtung von draußen und zeigte drinnen oft auf eine Wand.
- Drinnen haben die Räume jetzt echte Türen. Jede Raumtür ist zu, deine Figur geht nicht hindurch. Du öffnest sie mit der Taste F am PC oder am Handy und Tablet mit dem runden Knopf über dem linken Stick. Gehst du weiter weg, geht die Tür von allein wieder zu. Offene Bereiche und breite Durchgänge bleiben ohne Tür. Auch der Ausgang ist eine geschlossene Tür: Dort führt F bzw. der Knopf hinaus zur Stadt.
- Statt des Menüs mit dem Dreieck unten gibt es jetzt eine Handlung an der Stelle, an der du stehst: Tür öffnen, in den Bus steigen, dich hinsetzen, den PC benutzen, mit einer Person sprechen und alles andere, was dort geht. Am PC zeigt unten eine Anzeige, was F gerade tut, zum Beispiel „F: Tür öffnen“. Am Handy und Tablet zeigt der runde Knopf über dem linken Stick ein Symbol (Tür, Bus oder Hand) und darüber den Namen; ist darüber kein Platz, wie am Handy quer, steht der Name rechts neben dem Auge der Ich-Sicht. Hältst du F oder den Knopf gedrückt, erscheint eine kleine Auswahl mit allem, was an der Stelle geht.
- „Spiel verlassen“ ist jetzt ein X oben rechts in der Ecke, hinterlegt mit der Farbe, die du für das Programm gewählt hast. Das Spiel-Handy ist wieder ein Handy-Symbol mit der Zahl deiner offenen Aufträge: am Handy und Tablet rechts neben dem linken Stick, am PC unten links neben dem Auge der Ich-Sicht. Die Ich-Sicht schaltest du über ein kleines rundes Symbol mit einem Auge: am Handy und Tablet rechts neben dem Knopf über dem linken Stick, am PC unten links. Die Taste I geht weiter.
- Unter Optionen › Steuerung gibt es drei neue Regler „Empfindlichkeit“: für die Maus, für den linken Stick (Gehen) und für den rechten Stick (Umsehen), jeweils von 25 bis 200 Prozent. 100 Prozent ist genau wie bisher. Beim linken Stick reicht mit mehr Empfindlichkeit weniger Ausschlag für dasselbe Tempo, schneller als volles Tempo geht die Figur nie.
- Die Taste zum flacher Neigen ist jetzt G statt F, weil F die Handlung ist. Hattest du die Tasten selbst belegt, bleibt deine Belegung.
- Auf einem Gerät ohne 3D-Grafik und beim Einrichten der Wohnung bleibt das Menü unten wie bisher.
- Dein Lernstand, die Lerninhalte, die Prüfungen und deine Spielstände bleiben genau gleich.

## A 1.5.0
Die Lerninhalte der Fachrichtungen Anwendungsentwicklung (AE), Daten- und Prozessanalyse (DPA) und Digitale Vernetzung (DV) kommen jetzt als eigenes Fachrichtungs-Paket. Du lädst nur das Paket deiner Fachrichtung; neue Inhalte für eine Fachrichtung kommen künftig als neuer Stand ihres Pakets, ohne App-Update.

- Die App selbst bringt nur noch die Inhalte für Systemintegration (SI) und die gemeinsamen Inhalte aller Fachrichtungen mit. Dadurch ist sie kleiner. Wer SI lernt, lädt nichts und merkt keinen Unterschied.
- Hast du AE, DPA oder DV gewählt, fragt die App beim ersten Start nach diesem Update einmal: „Für AE fehlt das Fachrichtungs-Paket (1,2 MB). Jetzt laden?“ Ein Tipp auf „Laden“ holt das Paket, und du lernst genau dieselben Inhalte wie vorher. Am Handy ohne WLAN fragt die App vorher, ob sie mobile Daten nutzen darf. Nichts lädt von allein.
- Tippst du „Später“, siehst du die gemeinsamen Inhalte, und auf der Startseite steht die Karte „Für AE fehlt das Fachrichtungs-Paket“ mit dem Knopf „Laden“, bis das Paket da ist. Laden geht auch unter Optionen › Inhaltspakete.
- Dein Lernstand bleibt vollständig erhalten. Was du zu Inhalten deiner Fachrichtung schon bearbeitet hast, ruht nur, solange das Paket fehlt, und ist nach dem Laden genau wieder da. Auch ein angefangener Prüfungssatz bleibt gespeichert.
- Ohne Internet zeigt die App einen klaren Hinweis; SI und die gemeinsamen Inhalte gehen weiter vollständig.
- Aussehen, Bedienung, die Prüfungen und deine Spielstände bleiben, wie sie sind.

## A 1.4.1
Eine kleine Pflege-Version für die Stadt im Winter.

- Im Winter fasst das Spiel gleiche Grasbüschel, Büsche, Steine und Bäume jetzt genauso zusammen wie im Sommer und zeichnet sie gemeinsam. Vorher bekam ein Stück je nach Drehung eine winzig andere Schneefarbe und wurde deshalb einzeln gezeichnet, und das auf verschiedenen Rechnern verschieden. Jetzt ist das Ergebnis auf jedem Rechner gleich, und die Stadt hat im Winter weniger einzeln gezeichnete Stücke.
- Die Stadt sieht aus wie vorher: Die Farben unterscheiden sich höchstens um einen Bruchteil einer sichtbaren Farbstufe, jedes Stück steht an derselben Stelle.
- Aussehen, Bedienung, dein Lernstand, die Lerninhalte, die Prüfungen und deine Spielstände bleiben genau gleich.

## A 1.4.0
Eine Pflege-Version: Das Spiel baut die Stadt jetzt zum Teil nebeneinander auf mehreren Prozessorkernen.

- Beim Bauen der Stadt laufen einige Schritte jetzt gleichzeitig statt nacheinander: die Mittellinien der Straßen, die Wege, auf denen deine Figur gehen kann, und die Vorbereitung gleicher Bäume, Büsche und Steine. Auf Rechnern mit mehreren Kernen steht die Stadt dadurch etwas früher bereit.
- Die Stadt sieht genau gleich aus wie vorher: Jedes Haus, jeder Baum und jede Straße liegt an derselben Stelle, das prüft ein Test Stück für Stück.
- Aussehen, Bedienung, dein Lernstand, die Lerninhalte, die Prüfungen und deine Spielstände bleiben genau gleich.

## A 1.3.2
Eine kleine Pflege-Version für Handy und Tablet.

- Stellst du am Handy oder Tablet in den Einstellungen eine andere Anzeigegröße ein, übernimmt das Programm sie jetzt sofort: Schrift, Knöpfe und Bilder haben gleich die neue Größe. Vorher passte sich die Größe erst an, wenn du das Gerät gedreht oder die Fenstergröße gewechselt hast.
- Aussehen, Bedienung, dein Lernstand, die Lerninhalte, die Prüfungen und das Spiel bleiben genau gleich.

## A 1.3.1
Deine Figur sitzt auf Sofa, Sessel und Liegestuhl jetzt richtig, ein Bild ohne Wand steht auf einer Staffelei, und das Programm lädt die Lerninhalte schneller. Dazu kommen weitere kleine Fehlerbehebungen aus einer gründlichen Prüfung.

- Setzt du dich auf ein Sofa, einen Sessel oder einen Liegestuhl, rutscht deine Figur jetzt ganz nach hinten an die Lehne und legt die Beine lang auf das Polster, gerade und zurückgelehnt. Vorher saß sie zu weit vorn, auf dem Liegestuhl sogar auf der Fußstütze. An einer Wand der Wohnung rückt sie nur so weit nach vorn, dass ein spitzer Hut nicht in die Wand ragt. Bank, Hocker und die Stühle bleiben wie bisher.
- Ein Bild, das nicht an einer Wand hängt, schwebt nicht mehr in der Luft: Es steht jetzt auf einer Holzstaffelei, zum Beispiel im Möbelhaus. Bilder an einer Wand hängen weiter dort.
- Beim Start und beim Wechsel der Fachrichtung lädt das Programm die Lerninhalte schneller, weil es mehrere Dateien gleichzeitig liest.
- Am Handy und Tablet startet das Programm nicht mehr neu, wenn du zum Beispiel eine Tastatur anschließt oder die Bildschirmgröße wechselt; es läuft einfach weiter.
- Hängt das Programm einmal, zeigt die Hilfe dazu jetzt auch auf dem Mac, wie du einen Bericht für die Fehlersuche bekommst.
- Inhaltspakete mit Dateinamen, die unter Windows nicht erlaubt sind, gelten jetzt als fehlerhaft und werden nicht geladen. Die heutigen Pakete sind davon nicht betroffen.
- Kann ein Stück der Stadt beim Nachladen nicht gebaut werden, steht das im Fehlerprotokoll, und das Spiel läuft weiter.
- Dein Lernstand, die Lerninhalte, die Prüfungen und deine Spielstände bleiben, wie sie sind.

## A 1.3.0
Eine Pflege-Version mit mehreren kleinen Fehlerbehebungen aus einer gründlichen Prüfung des ganzen Programms.

- Lässt sich eine deiner eigenen Musikdateien nicht abspielen, gibt das Programm die Datei jetzt sofort wieder frei. Vorher blieb sie im Hintergrund geöffnet, bei jedem neuen Versuch ein weiteres Mal.
- Ein Inhaltspaket, in dem zwei Dateien fast gleich heißen und sich nur in Groß- und Kleinschreibung unterscheiden, gilt jetzt als fehlerhaft und wird nicht geladen. Unter Windows und macOS wären beide Dateien sonst in einer gelandet. Die heutigen Pakete sind davon nicht betroffen.
- Die automatischen Prüfungen vor jeder Veröffentlichung erkennen am Mac jetzt richtig, wann das Programm wirklich hängt. Ein Signal, das .NET am Mac selbst für seine Speicherverwaltung nutzt, galt dort fälschlich als Hänger.
- Aussehen, Bedienung, dein Lernstand, die Lerninhalte, die Prüfungen und das Spiel bleiben genau gleich.

## A 1.2.1
Eine Pflege-Version ohne neue Funktionen: Sie macht das Programm beim Start und bei den automatischen Prüfungen verlässlicher.

- Beim Start legt das Programm die Schriften der Oberfläche (normal und fett) einmal sicher an, bevor etwas gezeichnet wird. Auf einem Intel-Mac konnte das Laden der fetten Schrift sonst sehr selten mitten in der Bedienung scheitern. Lässt sich eine Schrift nicht laden, steht das im Fehlerprotokoll, das Programm läuft weiter.
- Die automatischen Prüfungen vor jeder Veröffentlichung sind genauer geworden: Sie warten an einigen Stellen sicher, bis das Bild wirklich gezeichnet ist, und vergleichen keine Uhrzeiten und Protokolle mehr, die sich nur mit der Zeit ändern. So zeigen sie nur noch echte Fehler an.
- Aussehen, Bedienung, dein Lernstand, die Lerninhalte, die Prüfungen und das Spiel bleiben genau gleich.

## A 1.2.0
Die Flure und Gänge in den Gebäuden sind jetzt wirklich breiter: Links und rechts hast du mehr Platz bis zur Wand, und die Flure sind dabei nicht länger geworden. Dazu kommen breitere Türen, ein einstellbares Blickfeld in der Ich-Sicht und neu sortierte Knöpfe am Handy.

- Die Diele deiner Wohnung ist jetzt 1,32 Meter breit, alle anderen Flure und Gänge mindestens 1,80 Meter: bei der Bitweiche, in deiner eigenen Firma und ihren Filialen, bei den Kunden und in der Serverfarm. Die Räume neben den Fluren bleiben genauso groß wie vorher, das Haus ist innen dafür etwas tiefer. Die Flure sind so lang wie bisher.
- Alle Zimmertüren drinnen sind jetzt mindestens 90 Zentimeter breit, so breit wie echte Zimmertüren. Sie sitzen an derselben Stelle wie bisher.
- Deine Figur, die Menschen und die Möbel haben drinnen wieder dieselbe Größe wie in A 1.0.0.
- In der Ich-Sicht siehst du jetzt waagrecht 75 Grad statt bisher etwa 60 Grad am PC und wirkst dadurch nicht mehr wie durch ein Fernglas. In den Optionen gibt es in der Karte „Steuerung“ den neuen Regler „Blickfeld Ich-Sicht“: Du stellst ihn von 60 bis 110 Grad in Schritten von 5 Grad ein. Die normale Kamera von schräg oben bleibt immer gleich.
- Die Umzugskartons unter dem Tisch in der Werkstatt der Bitweiche stecken nicht mehr in der Tischplatte: Unter einem Tisch steht jetzt nur eine Lage Kartons, und der Tisch darüber hat nur Beine an den Ecken. Auch sonst steckt in keinem Raum ein Möbelstück in einem anderen.
- Am Handy und Tablet sitzt der rechte Stick jetzt unten rechts in der Ecke. Die runden Knöpfe „Springen“ und „Haltung“ stehen darüber und liegen nie im Kreis des Sticks, auch mit „Antippen zur Steuerung“. Ist das Bild sehr flach, stehen sie links neben dem Stick.
- Wege, Plätze, Aufgaben und alles, was du drinnen tun kannst, bleiben genau gleich. Draußen in der Stadt ändert sich nichts.
- Das Spiel bleibt dabei auf allen Grafikstufen so flüssig wie vorher.
- Hast du deine Wohnung schon eingerichtet, stehen deine Möbel nach dem Update im selben Zimmer an derselben Stelle wie vorher, auch die in der Diele. Das Programm rechnet sie beim ersten Öffnen des Spielstands einmal um und legt vorher im Ordner „sicherungen“ eine Kopie deines Lernstands an (Name beginnt mit „vor_update_“). Ohne diese Kopie rechnet es nichts um.
- Dein Lernstand, die Lerninhalte und die Prüfungen bleiben, wie sie sind.

## A 1.1.0
Diese Version wurde nicht veröffentlicht. Ihr Blickfeld-Regler steckt in A 1.2.0, die übrigen Änderungen hat A 1.2.0 ersetzt.

## A 1.0.0
In der Werkstatt baust du einen PC jetzt auf einer Werkbank von oben gesehen zusammen und siehst im Regal, was im Lager liegt. Dazu ist vieles im Spiel aufgeräumt: am Steg, in der Leiste, bei den Knöpfen, an Sessel, Tisch und Drucker.

- Bei der Aufgabe „PC zusammenbauen“ öffnet sich zuerst die Werkbank: Du siehst die Unterlage von oben, darauf die Hauptplatine mit Prozessor-Sockel, Arbeitsspeicher-Bänken, Platz für die SSD und die Grafikkarte, daneben Netzteil und Gehäuse. Darunter liegen die bereitgelegten Teile. Tipp ein Teil an, dann den Platz, in den es soll, oder „Einsetzen“. Der passende Platz ist gelb umrandet. „Ablegen“ nimmt ein eingesetztes Teil wieder heraus, „Nächstes Teil“ wählt das nächste, und „Prüfen“ zeigt, wie viele Plätze belegt sind und welche noch fehlen. Ob deine Wahl richtig ist, sagt wie bisher erst die Abgabe.
- Unter den Arbeitsspeicher-Bänken steht, wie viele noch frei sind, zum Beispiel „RAM frei: 2 von 4“. Ohne Hauptplatine steht dort, dass zuerst eine eingesetzt werden muss, und sind mehr Riegel als Bänke gewählt, sagt das Spiel das deutlich.
- Über „Regal“ siehst du, was im Lager der Werkstatt liegt, nach Art geordnet und mit Anzahl. Tippst du ein Teil an, liegt es auf der Werkbank bereit. Die bisherige Liste gibt es weiter unter „Liste“, zum Beispiel für den Screenreader oder kleine Geräte.
- Am Ende eines Stegs bleibt deine Figur jetzt stehen und geht nicht mehr über den Rand aufs Wasser. Auch am Ufer kommt sie nie ins Wasser.
- In der aufgeklappten Leiste steht „Ich-Sicht“ jetzt links, genauso breit wie „Spiel verlassen“ rechts. Die Einträge „Springen“, „Ducken“ und „Kriechen“ gibt es dort nicht mehr, auch am PC nicht. Am PC nutzt du dafür die Tasten (Leertaste, C und X, in der Tastenbelegung frei änderbar), am Handy und Tablet die runden Knöpfe rechts.
- Die runden Knöpfe am Handy und Tablet sind etwas kleiner und sitzen weiter unten in der rechten Ecke. Auch die beiden Sticks erscheinen weiter unten in ihren Ecken. Knöpfe, Sticks und Leiste überdecken sich nie.
- Der Sessel im Büro der Chefin bei der Bitweiche steht jetzt richtig herum und schaut in den Raum. Alle Sessel ohne feste Richtung stellen ihre Lehne an die nächste Wand und schauen dorthin, wo Platz ist.
- Unter dem Tisch in der Werkstatt stecken die PCs nicht mehr in Tischbeinen und Querstreben: Steht ein PC unter einem Tisch, hat der Tisch nur Beine an den Ecken.
- Die Drucker in den Büros sind jetzt richtige Etagendrucker: mit Rollen, zwei Papierfächern, Frontklappe, Ausgabefach mit Papier, Scanner mit Einzug obenauf und einem Bedienfeld mit Anzeige.
- Nachtrag zu A 0.99.0: Im Hochformat endet die Karte unten im Spiel jetzt unter der Bildmitte. Der Text darin bleibt rollbar.
- Das Spiel bleibt dabei auf allen Grafikstufen so flüssig wie vorher.
- Dein Lernstand, die Lerninhalte, die Prüfungen und deine Spielstände bleiben, wie sie sind.

## A 0.99.0
Am Handy und Tablet sitzen das Spiel-Handy und das Dreieck jetzt unten in der Mitte, rechts gibt es zwei runde Knöpfe zum Springen und für die Haltung, und in der Serverfarm sind Serverschränke, USV und Werkbank viel genauer gebaut.

- Das Symbol für das Spiel-Handy und das Dreieck zum Aufklappen stehen im Spiel jetzt unten in der Mitte, nicht mehr links unten. Klappst du das Menü auf, wächst es gleichmäßig nach links und rechts, die beiden Symbole bleiben dabei an ihrer Stelle. Setzt du den linken Daumen links unten auf das Bild, erscheint dort immer der Stick zum Gehen und nicht mehr das Spiel-Handy. Am PC sieht es genauso aus.
- Die Sticks erscheinen jetzt auch ganz unten neben dem Menü, also genau dort, wo deine Daumen liegen.
- In der Serverfarm sind die Serverschränke genauer gebaut: mit Füßen, Lüftern im Dach, gelochter Rücktür, Einbauschienen und echten Geräten wie Server, Switch mit Anschlüssen, Patchfeld mit Kabeln, Speichergerät und USV. Die Front der Schränke zeigt jetzt zum Gang.
- Auch die USV-Geräte und der PC auf der Werkbank sind genauer. Auf der Werkbank liegen jetzt eine Hauptplatine, zwei Arbeitsspeicher-Riegel und ein Prozessor, dazu eine Unterlage gegen statische Aufladung, ein Schraubendreher und ein Erdungsband.
- Jeder Serverschrank hat eine Glastür. Sie ist zu, bis du vor dem Schrank auf „Glastür öffnen“ tippst. Dann steht sie halb offen, und deine Figur schaut zum Schrank. Gehst du weiter oder drehst dich, geht die Tür wieder zu. „Glastür schließen“ macht sie sofort zu.
- Am Handy und Tablet gibt es rechts unten zwei runde Knöpfe für den rechten Daumen: einen großen zum Springen und schräg links darüber einen kleineren für die Haltung. Kurz tippen duckt dich, lang drücken lässt dich auf allen vieren kriechen, und in einer Haltung tippst du darauf, um wieder aufzustehen. Das Symbol zeigt immer deine jetzige Haltung und leuchtet in der Grundfarbe, die du in den Optionen gewählt hast, solange du dich duckst oder kriechst. Die Einträge „Springen“, „Ducken“ und „Kriechen“ im aufgeklappten Menü gibt es am Handy und Tablet darum nicht mehr. Am PC bleibt alles wie bisher, mit Menü und den Tasten Leertaste, C und X.
- Geduckt und kriechend kannst du jetzt auch gehen: geduckt etwas langsamer, kriechend deutlich langsamer. Die Haltung bleibt, bis du aufstehst. Wird es irgendwo zu eng für deine Haltung, stehst du von selbst auf. Wände, Wege und Türen gelten dabei wie im Stehen.
- Das Spiel bleibt dabei auf allen Grafikstufen so flüssig wie vorher.
- Für Handy und Tablet ist die Prüfung der Sticks auf einem nachgebildeten Android-Gerät jetzt bei jedem großen Testlauf Pflicht.
- Dein Lernstand, die Lerninhalte, die Prüfungen und deine Spielstände bleiben, wie sie sind.

## A 0.98.0
Deine Figur sitzt auf Sofa, Sessel und Liegestuhl jetzt entspannt, und beim Kriechen vor einer Tür dreht sie sich nicht mehr von selbst weg.

- Lehnt sich deine Figur auf einem Sofa, einem Sessel oder einem Liegestuhl zurück, ruhen ihre Hände jetzt auf den Oberschenkeln. Vorher hielt sie die Unterarme waagerecht in die Luft.
- Duckst du dich oder kriechst du dicht vor einer Tür oder Wand, behält deine Figur ihre Blickrichtung. Ist vorn zu wenig Platz, rückt sie ein kleines Stück zurück, nie seitlich. Geht es auch so nicht, sagt das Spiel wie bisher, dass hier kein Platz ist. Vorher drehte sich die Figur in so einem Fall von selbst um 90 Grad.
- In den Optionen, Karte „Steuerung“, steht zwischen der Erklärung der Sticks und dem Schalter „Umsehen links/rechts umkehren“ jetzt ein Abstand wie zwischen den anderen Teilen der Karte.
- Für Handy und Tablet prüfen wir die Sticks jetzt zusätzlich bei jedem großen Testlauf auf einem nachgebildeten Android-Gerät mit echten Fingerbewegungen.
- Dein Lernstand, die Lerninhalte, die Prüfungen und deine Spielstände bleiben, wie sie sind.

## A 0.97.0
Drinnen bleibt deine Figur beim Heranzoomen jetzt immer ganz im Bild, der rechte Stick dreht richtig herum, und die Lerninhalte laden beim Start schneller.

- In Häusern und Läden kannst du nur noch so nah heranzoomen, dass deine Figur vom Kopf bis zu den Füßen zwischen der Zeile oben und der Tafel unten zu sehen ist. Wie nah das ist, rechnet das Spiel für deinen Bildschirm aus (Handy hoch oder quer, Tablet, PC). Drehst du das Gerät, rückt die Ansicht von selbst so weit zurück, dass die Figur wieder ganz zu sehen ist.
- Zoomst du weiter heran, wechselst du wie bisher in die Ich-Sicht und siehst mit den Augen deiner Figur. Draußen, in der Ich-Sicht und beim Betreten eines Hauses bleibt die Ansicht, wie sie war.
- Am Handy und Tablet dreht der rechte Stick die Ansicht jetzt in die richtige Richtung: Schiebst du ihn nach rechts, schaust du nach rechts, nach links schaust du nach links. Oben und unten bleibt, wie es war.
- Neu in den Optionen, Karte „Steuerung“: zwei Schalter „Umsehen links/rechts umkehren“ und „Umsehen oben/unten umkehren“. Sie gelten für das Umsehen mit dem rechten Stick, der Maus und den Tasten zum Drehen. Beide sind zuerst aus. Gehen bleibt immer gleich.
- Beim Start lädt das Programm nur noch die Lerninhalte deiner Fachrichtung, die es braucht, und das Programm am PC ist schon vorab übersetzt. Dadurch sind die Lerninhalte schneller da, vor allem bei Anwendungsentwicklung (AE).
- Die Lerninhalte selbst bleiben genau gleich. Dein Lernstand, die Prüfungen und deine Spielstände bleiben, wie sie sind.
- Das Programm am PC ist dadurch etwas größer.

## A 0.96.0
Im Spiel steuerst du deine Figur jetzt auch am Handy und Tablet frei, mit zwei Sticks unter deinen Daumen.

- Setz einen Daumen links unten auf das Bild und zieh ihn ein Stück: Dort erscheint ein runder Stick, und deine Figur geht in die Richtung, in die du ziehst. Wenig ziehen geht langsam, ab etwa drei Vierteln geht sie mit vollem Tempo. Lässt du los, verschwindet der Stick, und deine Figur bleibt stehen.
- Rechts unten erscheint genauso ein zweiter Stick. Mit ihm drehst du die Ansicht, in der Ich-Sicht schaust du dich damit um (nach oben ziehen: Blick nach oben). Beide Sticks gehen zugleich, mit beiden Daumen.
- Ein kurzer Tipp ohne Ziehen bleibt Antippen: Deine Figur geht wie bisher dorthin, wenn „Antippen zum Gehen“ an ist. Zwei Finger zoomen, drehen und neigen wie bisher.
- Die Sticks liegen nie über der Leiste unten oder der Zeile oben. Ist das Spiel-Handy offen, gibt es keine Sticks.
- Für das Gehen mit dem Stick gelten dieselben Regeln wie mit den Gehtasten am PC: Gehwege, Zebrastreifen, Gleiten an Wänden, Spielzeit beim Stehenbleiben, Ansagen für den Screenreader.
- In den Optionen heißt die Karte „Tastenbelegung“ jetzt „Steuerung“. Oben darin steht jetzt der Schalter „Antippen zum Gehen“ (vorher unter „Spiel“), darunter eine kurze Erklärung der Sticks und die Tastenliste. Deine Wahl beim Schalter bleibt, wie sie war.
- Dein Lernstand, die Lerninhalte, die Prüfungen und deine Spielstände bleiben, wie sie sind.

## A 0.95.0
Im Spiel kannst du deine Figur am PC jetzt frei mit der Tastatur steuern: W, A, S und D.

- Halte W, um vom Bildschirm weg zu gehen, S für zurück, A und D für links und rechts. Zwei Tasten zugleich gehen schräg, aber nie schneller. Die Kamera bleibt dabei, wie sie ist; drehen kannst du sie wie bisher mit der Maus oder mit Q und E.
- Deine Figur geht draußen wie beim Antippen nur auf Gehwegen und Plätzen und über die Straße nur an Zebrastreifen, Ampeln und Übergängen. Läuft sie gegen eine Wand, gleitet sie an ihr entlang; geht es gar nicht weiter, sagt ein Screenreader „Hier geht es nicht weiter.“
- Die Spielzeit läuft wie beim Antippen: Bleibt deine Figur stehen, rückt die Uhr um die gegangenen Schritte weiter. Bleibt sie vor einer Tür stehen, kannst du gleich hineingehen; ein Screenreader sagt „Vor dir:“ und den Namen des Orts. In Häusern kostet Gehen keine Zeit.
- Ein angetippter Weg endet, sobald du eine Gehtaste drückst. Sitzt oder liegt deine Figur, steht sie auf. Im Bus geht frei Gehen nicht, steig zuerst aus.
- In der Ich-Sicht geht W in Blickrichtung, und du siehst deinen Körper auch beim Rückwärts- und Seitwärtsgehen.
- Die vier Gehtasten kannst du in den Optionen unter „Tastenbelegung“ ändern. Hattest du W, A, S oder D schon selbst für etwas anderes belegt, bleibt deine Belegung, und die Gehaufgabe bekommt keine Taste, bis du ihr eine gibst.
- Neu in den Optionen unter „Spiel“: der Schalter „Antippen zum Gehen“ (Standard an). Ist er aus, geht deine Figur nicht mehr los, wenn du in die 3D-Ansicht tippst oder klickst; die Liste der Orte, die Karte und die Knöpfe gehen weiter. Mit Screenreader lass ihn am besten an. Solange er aus ist, sagt dir die Zeile unten im Spiel statt „Tippe …“, dass du mit den Gehtasten gehst.
- Wechselst du zu einem anderen Fenster, gelten alle Gehtasten als losgelassen.
- Am Handy kommt die Steuerung mit dem Daumen in einer späteren Version. Dein Lernstand, die Lerninhalte, die Prüfungen und deine Spielstände bleiben, wie sie sind.

## A 0.94.0
Für die Fachrichtung Anwendungsentwicklung (AE) gibt es in „Prüfung im echten Format“ zehn neue Prüfungssätze, die dem Aufbau der echten Abschlussprüfung Teil 2 näher kommen.

- Die neuen Sätze kommen als fünf Paare: Bereich 1 (Planen eines Softwareproduktes) und Bereich 2 (Entwicklung und Umsetzung von Algorithmen) spielen jeweils in derselben erfundenen Firma, Bereich 2 setzt das Projekt aus Bereich 1 um.
- Jeder Satz hat vier Aufgaben mit 20 bis 30 Punkten und je drei bis sechs Teilaufgaben, darunter zwei bis drei große Teile. Dazu kommen Diagramme, Pseudocode und SQL in etwa dem Anteil der echten Prüfung und je Paar ein kurzer englischer Text.
- Einige Diagramme (zum Beispiel Sequenzdiagramme, Aktivitätsdiagramme mit Schwimmbahnen und Skizzen von Bildschirmen) zeichnest du „auf Papier“ und vergleichst sie danach mit der Musterlösung.
- Die zehn bisherigen AE-Sätze werden nicht mehr angeboten. Hast du einen davon angefangen, kannst du ihn noch zu Ende bearbeiten und abschließen; ein Hinweis sagt dir das. Dein Lernstand bleibt erhalten.
- Das Fachrichtungs-Paket AE bringt die neuen Sätze mit.
- Die Zeitmessung beim Laden der Inhalte zeigt jetzt auch, wie lange das Lesen der Dateien, das Lesen der Daten und der Aufbau der Ansicht dauern.
- Die Inhalte der anderen Fachrichtungen, deine Spielstände und alles andere bleiben, wie sie sind.

## A 0.93.0
Im Spiel kann deine Figur jetzt springen, sich ducken, kriechen und sich auf Sofa, Sessel und Liegestuhl zurücklehnen.

- „Springen“ steht im aufgeklappten Menü und liegt auf der Leertaste. Deine Figur springt kurz in die Höhe, im Stehen und beim Gehen. Ihr Weg bleibt dabei genau derselbe; über Hindernisse, Wände oder die Fahrbahn springt sie nicht. In Häusern springt sie nur, wo über dem Kopf Platz ist.
- „Ducken“ und „Kriechen“ stehen ebenfalls im Menü und liegen auf den Tasten C und X; in den Optionen kannst du ihnen andere Tasten geben. Beides geht nur im Stehen an der Stelle. Ein zweiter Druck oder das Losgehen lässt deine Figur wieder aufstehen. Ist dort kein Platz, dreht sie sich in eine freie Richtung oder du bekommst den Hinweis „Hier ist zum Ducken kein Platz.“
- In der Ich-Sicht siehst du geduckt und kriechend aus der Höhe des Kopfes, beim Springen hebt sich der Blick mit.
- Sitzt du auf einem Sofa, einem Sessel oder einem Liegestuhl, gibt es den Knopf „Zurücklehnen“. Mit „Aufrichten“ sitzt du wieder gerade, mit „Aufstehen“ stehst du auf.
- Ein Screenreader sagt an, was deine Figur gerade tut oder warum es dort nicht geht.
- Dein Lernstand, die Lerninhalte, die Prüfungen und deine Spielstände bleiben, wie sie sind.

## A 0.92.0
Im Spiel kannst du die Stadt jetzt mit den Augen deiner Figur sehen: die Ich-Sicht.

- Zoomst du draußen ganz heran, geht die Kamera weich über die Schulter deiner Figur bis in ihren Kopf. Zoomst du wieder heraus, geht es denselben Weg zurück. Weiter weg als bisher geht es nicht.
- Die Ich-Sicht lässt sich auch mit der Taste I und im aufgeklappten Menü mit „Ich-Sicht“ ein- und ausschalten. Ein Screenreader sagt beim Einschalten, wohin du schaust und was vor dir liegt, und beim Umsehen die neue Himmelsrichtung.
- Umsehen geht mit der rechten Maustaste, mit einem Finger, mit Q und E (drehen) und mit R und F (Blick heben und senken). Gehen geht wie bisher mit Antippen eines Orts; beim Gehen dreht sich der Blick in die Gehrichtung.
- Schaust du nach unten, siehst du Körper und Beine deiner Figur. Beim Sitzen, Liegen und im Bus pausiert die Ich-Sicht und kommt danach von allein zurück.
- In Häusern bleibt die Ich-Sicht an. Dort haben die Räume eine Decke und Wände in voller Höhe, solange du in der Ich-Sicht bist. Die gewohnte Ansicht von oben bleibt, sobald du sie verlässt.
- Dein Lernstand, die Lerninhalte, die Prüfungen und deine Spielstände bleiben, wie sie sind.

## A 0.91.0
Die Inhalte der Fachrichtungen Anwendungsentwicklung (AE), Daten- und Prozessanalyse (DPA) und Digitale Vernetzung (DV) lassen sich jetzt auch als Inhaltspaket nachladen. Heute bringt die App diese Inhalte weiter selbst mit; das Paket ist die Grundlage dafür, dass neue Fragen später ohne App-Update kommen können.

- Die Karte „Inhaltspakete“ in den Optionen zeigt drei neue Zeilen: „Fachrichtungs-Paket AE“, „Fachrichtungs-Paket DPA“ und „Fachrichtungs-Paket DV“. Heute steht dort „In der App enthalten“. Gibt es einen neueren Stand, steht er dabei, und „Laden“ holt ihn.
- Findet die Suche nach Paketen einen neueren Stand für deine Fachrichtung, zeigt die Lernansicht oben einmal einen Hinweis mit der Größe. Geladen wird nur, wenn du auf „Laden“ tippst; am Handy ohne WLAN fragt die App vorher nach.
- Ein Fachrichtungs-Paket darf nur Neues hinten anhängen. Jede Frage behält ihren Platz, nichts wird umgeschrieben oder verschoben. Ein Paket, das das versucht, wird abgelehnt und nicht eingesetzt.
- Solange du einen Prüfungssatz einer Fachrichtung schreibst, lässt sich ihr Paket nicht entfernen. Nach dem Entfernen gelten wieder die Inhalte, die die App mitbringt.
- Fehlen auf einem Gerät Inhalte, die du auf einem anderen schon bearbeitet hast, weist die App nach dem Abgleich einmal auf das Paket hin. Dein Fortschritt dazu bleibt und geht nach dem Laden genau dort weiter.
- Dein Lernstand, die Lerninhalte, die Prüfungen und deine Spielstände bleiben, wie sie sind.

## A 0.90.0
Im Spiel wird das Wohnen und Einkaufen bequemer: Betten, Möbel und das Geld in den Läden verhalten sich jetzt so, wie man es erwartet.

- Deine Figur liegt jetzt immer längs im Bett, mit dem Kopf am Kopfteil, egal wie das Bett gedreht ist oder an welcher Wand es steht. Das gilt auch für die Betten im Möbelhaus.
- In jedem Laden (Kaufhaus, Möbelhaus, Elektromarkt) und im Online-Shop am PC steht dein Kontostand fest oben neben „Zurück“. Er bleibt dort, auch wenn du in einer langen Liste nach unten rollst.
- Beim Einrichten der Wohnung gibt es nach dem Aufstellen eines Möbelstücks den Knopf „Übernehmen“: das Stück bleibt an seinem Platz, die Auswahl wird aufgehoben, und du kannst gleich das nächste Stück anfassen. „Fertig“ beendet das Einrichten wie bisher.
- Ein Möbelstück lässt sich nur noch aus seinem eigenen Raum benutzen. Stehst du auf der anderen Seite der Wand und tippst es an, geht deine Figur durch die Tür vor das Möbel; durch die Wand hindurch bietet es nichts mehr an.
- Dein Lernstand, die Lerninhalte, die Prüfungen und deine Spielstände bleiben, wie sie sind.

## A 0.89.0
Inhaltspakete lassen sich jetzt wirklich aus dem Internet laden, und Städte aus Paketen können eigene Aufträge haben.

- „Nach Paketen suchen“ fragt jetzt bei GitHub nach, wo die Pakete der Lernplattform liegen. Gezeigt werden nur fertige Pakete; Entwürfe, Vorabversionen und Programm-Updates erscheinen dort nie.
- Jede geladene Datei wird mit der Prüfsumme verglichen, die GitHub zu ihr nennt. Passt sie nicht oder fehlt sie, steht der Grund in Rot dabei und nichts wird geladen. Ein Update der App lädt nie ein Paket, und ein Paket ersetzt nie die App.
- Eine Stadt aus einem Paket kann jetzt Aufträge haben. Personen vor den Geschäften bieten sie mit „Auftrag annehmen“ an, gelöst werden sie wie die Tickets zu Hause. Sie zählen nicht zu den Tickets des Tages und warten, bis du sie löst.
- Fehlt das Paket auf einem Gerät, ruhen seine Aufträge; nichts geht verloren, und nach dem Laden geht es genau dort weiter. Gelöste Aufträge zählen auf jedem Gerät gleich.
- Der Fahrplan am Bahnhof nennt nur noch Städte. Pakete anderer Art stehen nur in den Optionen.
- Dein Lernstand, die Lerninhalte, die Prüfungen und deine Heimatstadt bleiben, wie sie sind.

## A 0.88.0
Im Spiel fährt jetzt ein Zug in andere Städte. Eine Stadt aus einem Inhaltspaket ist damit zum ersten Mal spielbar.

- Am Bahnhof steht draußen ein Fahrplan mit allen Städten. Ist eine Stadt geladen, bringt dich „Zug nach …“ hin; die Fahrt kostet nichts und dauert 20 Spielminuten. Zurück geht es genauso vom Bahnhof der anderen Stadt.
- Fehlt das Paket einer Stadt, steht im Fahrplan „Paket fehlt (Größe) – Laden“. Geladen wird nur, wenn du darauf tippst, über denselben Weg wie in den Optionen; nichts lädt von allein.
- In der neuen Stadt kannst du gehen, laufen, warten, Bus fahren und die Geschäfte und Schalter betreten. Deine Wohnung, die Arbeit, die Kunden und deine Firma bleiben in deiner Heimatstadt. Ein neuer Tag beginnt wie immer zu Hause.
- Solange deine Figur in einer anderen Stadt ist, lässt sich deren Paket nicht entfernen; die Karte in den Optionen sagt dir, dass du erst mit dem Zug zurückfahren sollst.
- Spielst du auf einem zweiten Gerät, auf dem das Paket fehlt, sagt das Spiel, in welcher Stadt dein Spielstand gerade ist, und bietet an, das Paket zu laden. Bis dahin passiert kein Spielschritt und nichts geht verloren.
- Die Karte „Inhaltspakete“ zeigt kleine Pakete jetzt mit zwei Nachkommastellen (zum Beispiel 0,05 MB statt 0,0 MB). „Neu laden“ erscheint nur noch, wenn ein neues Laden den Fehler auch beheben kann; sonst nennt der Grund das nötige App-Update.
- Dein Lernstand, die Lerninhalte, die Prüfungen und deine Heimatstadt bleiben, wie sie sind.

## A 0.87.0
In den Optionen gibt es eine neue Karte „Inhaltspakete“. Damit lassen sich später zusätzliche Inhalte, zum Beispiel neue Städte, laden, ohne die App neu zu installieren. Heute ist sie die Grundlage; spielbare Pakete kommen mit einer der nächsten Versionen.

- Die Karte steht in der Gruppe „Programm“ unter „Updates“. „Nach Paketen suchen“ fragt im Internet nach, welche Pakete es gibt. Jedes Paket zeigt seinen Namen, eine kurze Beschreibung, seine Größe und ob es geladen ist, ob es einen neueren Stand gibt oder ob es fehlerhaft ist.
- Geladen wird nur, wenn du auf „Laden“ tippst; nichts lädt von allein. Ein Balken zeigt den Fortschritt, „Abbrechen“ hört jederzeit auf. Bricht das Laden ab, bleibt alles, wie es vorher war.
- Am Handy ohne WLAN fragt die App vor dem Laden nach und nennt die Größe des Pakets.
- Jedes Paket wird vor dem Einsetzen ganz geprüft. Ist es beschädigt, unvollständig oder für eine neuere App gedacht, steht der Grund in Rot dabei, und nichts wird halb geladen. „Entfernen“ löscht ein Paket nach einer Rückfrage wieder ganz.
- Ohne Internet geht alles, was schon geladen ist, weiter; die Karte sagt dann „Keine Verbindung“.
- Im Spiel verschwindet jetzt auch der Knopf „Spiel verlassen“, wenn du die untere Leiste mit dem Dreieck zuklappst. Aufgeklappt ist er wie bisher da.
- Dein Lernstand, die Lerninhalte, die Prüfungen und die Stadt bleiben, wie sie sind.

## A 0.86.0
Die Prüfung im echten Format gibt es jetzt auch für die Fachrichtung Digitale Vernetzung, mit zehn neuen Prüfungssätzen. Damit hat jede Fachrichtung eigene Sätze.

- Hast du Digitale Vernetzung gewählt, findest du in beiden Bereichen der AP2, „Diagnose und Störungsbeseitigung in vernetzten Systemen“ und „Betrieb und Erweiterung von vernetzten Systemen“, je fünf Sätze. Bisher stand dort nur ein Hinweis, dass es noch keine Prüfung gibt.
- Jeder Satz spielt in einer eigenen erfundenen Firma, von der Molkerei über das Logistikzentrum bis zum Mineralbrunnen. Die vier Aufgaben eines Satzes gehören zu dieser Firma und ihren vernetzten Anlagen.
- Es geht unter anderem um Fehlersuche im Produktionsnetz, VLANs, Adressen und Subnetze, Protokolle der Steuerungen, Funk und Sensoren, Zeitabgleich, Verfügbarkeit, PoE, Ringredundanz, Überwachung und Wartung, Änderungen im laufenden Betrieb, Sicherheit sowie Daten am Edge oder in der Cloud. Jeder Satz hat einen Netzplan; dazu kommen Monitorbilder, Protokollausschnitte, Konfigurationen, Tabellen und ein englischer Text.
- Abläufe zeichnest du als Aktivitätsdiagramm auf Papier oder mit dem Zeichen-Baukasten; nach dem Abgeben siehst du die Musterlösung und hakst die Punkte selbst ab.
- Die AP1, die Sätze der Systemintegration, der Anwendungsentwicklung und der Daten- und Prozessanalyse, dein Lernstand und das Spiel bleiben, wie sie sind.

## A 0.85.0
Die Prüfung im echten Format gibt es jetzt auch für die Fachrichtung Daten- und Prozessanalyse, mit zehn neuen Prüfungssätzen.

- Hast du Daten- und Prozessanalyse gewählt, findest du in beiden Bereichen der AP2, „Durchführen einer Prozessanalyse“ und „Sicherstellen der Datenqualität“, je fünf Sätze. Bisher stand dort nur ein Hinweis, dass es noch keine Prüfung gibt.
- Jeder Satz spielt in einer eigenen erfundenen Firma, von der Großbäckerei über den Windpark bis zum Saatgut-Großhandel. Die vier Aufgaben eines Satzes gehören zu dieser Firma.
- Es geht unter anderem um Prozessaufnahme und Schwachstellen, Kennzahlen, Pareto-Analyse, Wirtschaftlichkeit, Datenschutz, Datenqualität und ihre Mängel, Bereinigung und Dubletten, ETL, SQL-Abfragen und einfache Statistik. Anlagen sind Gesprächsnotizen, Tabellen, Datenauszüge und ein englischer Text.
- Aktivitätsdiagramme und ER-Modelle zeichnest du auf Papier oder mit dem Zeichen-Baukasten. Diagramme mit Achsen stehen als Tabelle, SQL schreibst du als Text; nach dem Abgeben siehst du die Musterlösung und hakst die Punkte selbst ab.
- Für Digitale Vernetzung bleibt der Hinweis, bis ihre Sätze kommen. Die AP1, die Sätze der Systemintegration und der Anwendungsentwicklung, dein Lernstand und das Spiel bleiben, wie sie sind.

## A 0.84.1
Bei der Prüfung im echten Format nennt der Knopf „Anlagen“ jetzt genau so viele Anlagen, wie zur gewählten Aufgabe gehören.

- Bisher stand auf dem Knopf immer die Zahl aller Anlagen des Prüfungssatzes, zum Beispiel „Anlagen (5)“, auch wenn zur Aufgabe nur eine Anlage gehörte und auch nur diese gezeigt wurde. Jetzt passt die Zahl zur Aufgabe und ändert sich, wenn du zu einer anderen Aufgabe wechselst. Ein Screenreader liest die neue Zahl vor.
- Die Anlagen selbst, die Aufgaben, die Bewertung und dein Lernstand bleiben, wie sie sind.

## A 0.84.0
Die Prüfung im echten Format gibt es jetzt auch für die Fachrichtung Anwendungsentwicklung, mit zehn neuen Prüfungssätzen.

- Hast du Anwendungsentwicklung gewählt, findest du in beiden Bereichen der AP2, „Planen eines Softwareproduktes“ und „Entwicklung und Umsetzung von Algorithmen“, je fünf Sätze. Bisher stand dort nur ein Hinweis, dass es noch keine Prüfung gibt.
- Jeder Satz spielt in einer eigenen erfundenen Firma, vom Softwarehaus über die Weinkellerei bis zur Bergbahn. Die vier Aufgaben eines Satzes gehören zu dieser Firma.
- Es geht unter anderem um Anforderungen, Scrum, Aufwand und Kosten, Lizenzen, Testfälle, Pseudocode mit Schreibtischtest, Fehler im Code, Suchen und Sortieren, SQL-Abfragen und Normalisierung. Anlagen sind Gesprächsnotizen, Tabellen, Code-Ausschnitte und ein englischer Text.
- Aktivitätsdiagramme und ER-Modelle zeichnest du auf Papier oder mit dem Zeichen-Baukasten. Klassendiagramme, Use-Case-Diagramme und Struktogramme zeichnest du auf Papier und vergleichst sie danach mit der Musterlösung. SQL und Code schreibst du als Text; nach dem Abgeben siehst du die Musterlösung und hakst die Punkte selbst ab.
- Für Daten- und Prozessanalyse und für Digitale Vernetzung bleibt der Hinweis, bis ihre Sätze kommen. Die AP1, die Sätze der Systemintegration, dein Lernstand und das Spiel bleiben, wie sie sind.

## A 0.83.0
Stadtteile können jetzt Namen tragen, und die Nummern auf der Karte im Spiel-Handy liegen nie mehr übereinander oder halb außerhalb der Karte.

- Hat eine Stadt benannte Stadtteile, erscheint beim Betreten eines anderen Stadtteils oben in der Mitte für einige Sekunden ein Schild mit seinem Namen. Ein Screenreader liest „Du bist jetzt in …“ vor.
- Die Karte im Spiel-Handy zeigt jeden benannten Stadtteil mit einem gestrichelten Rahmen und seinem Namen, darunter steht die Liste der Stadtteile. Die heutige Stadt hat noch keine Namen und sieht aus wie bisher.
- Liegen auf der Karte mehrere Orte dicht beieinander, rücken ihre Nummern so weit auseinander, dass jede ganz zu sehen ist. Am Rand der Karte rückt eine Nummer nach innen, auch mit dem Zeichen „!“ für einen offenen Auftrag. Antippen trifft weiter genau den Ort der Nummer.
- Namen sind nur Anzeige: Spielstand, Spielzeit, Wege und Aufgaben bleiben unverändert.

## A 0.82.0
Draußen lädt das Spiel jetzt nur die Stadtteile um deine Figur. So können später auch viel größere Städte flüssig laufen.

- Die Stadt ist in feste Stadtteile von 16 × 16 Feldern geteilt (Namen wie A1 oder B3). Geladen sind nur die Stadtteile in deiner Nähe, weitere werden im Hintergrund vorbereitet, während du gehst. Du merkst davon nichts: es entsteht nie ein Loch im Bild.
- Weiter weg zeigt das Spiel jedes Haus als einfachen Kasten. Darüber liegt leichter Dunst, damit der Übergang weich wirkt. Den Dunst siehst du nur oben am Bildrand, wenn die Kamera flach steht.
- Fährst du mit Bus oder Zug, wird das Ziel schon während der Fahrt vorbereitet. Beim Aussteigen ist alles sofort da.
- Die Stadt sieht in deiner Nähe genau so aus wie vorher. Spielstand, Spielzeit, Wege und alle Aufgaben bleiben unverändert.

## A 0.81.2
In der Prüfung im echten Format zählt eine große Zahl mit Tausenderpunkt jetzt richtig, zum Beispiel „1.340“ für 1340.

- Bisher wurde „1.340“ in einem Zahlenfeld als 1,34 gelesen und damit falsch gewertet, obwohl 1340 gemeint war.
- Jetzt gilt der Punkt als Tausenderpunkt, wenn die richtige Lösung 1000 oder mehr ist und nach jedem Punkt genau drei Ziffern folgen („1.340“, „20.508“, „1.340.000“). Das gilt für Rechenergebnisse und für Zahlen in Lückentexten.
- Alles andere wird gewertet wie bisher: „1.340,00“ und „1340“ sind weiter richtig, „1.34“ oder „1,340“ bleiben 1,34, und bei kleinen Lösungen unter 1000 ist der Punkt weiter ein Komma.

## A 0.81.1
Nach dem Wechsel zwischen hell und dunkel ist in der Seitenleiste und in der Leiste unten wieder nur die Seite hervorgehoben, auf der du gerade bist.

- Bisher konnten nach einem Wechsel der Darstellung (hell oder dunkel) mehrere Einträge der Seitenleiste und der Leiste unten gleichzeitig hervorgehoben aussehen, nämlich alle, die du vorher schon einmal geöffnet hattest. Jetzt ist immer genau der aktuelle Eintrag markiert.
- Im Rundgang beim ersten Start behielt ein Datumsfeld nach dem Wechsel der Darstellung seinen roten Rahmen, obwohl der Fehler schon im anderen Feld lag. Jetzt ist nur das Feld rot umrandet, das gerade einen Fehler hat.

## A 0.81.0
Das Spiel-Handy hat oben rechts ein X zum Schließen und zeigt jetzt auch die Übersicht, die Leiste unten ist schlanker, und deine Figur kann sich hinsetzen und hinlegen.

- Das X steht im Kopf des Handys neben dem Titel und bleibt immer zu sehen, auch wenn du in den Aufträgen oder in der Karte weit nach unten gescrollt hast und auch bei großer Schrift.
- Ein Tipp oder Klick auf das X schließt das Handy, die Escape-Taste geht weiter wie bisher. Den Knopf „Schließen“ ganz unten gibt es nicht mehr.
- Ein Screenreader liest das X als „Handy schließen“ vor.
- Tippe am Schreibtisch auf den Stuhl: Deine Figur geht hin und setzt sich. Erst im Sitzen erscheinen „Lernen“, „PC benutzen“ und „Firma öffnen“.
- Tippe auf dein Bett: Deine Figur legt sich hin. Liegend erscheint „Schlafen“.
- Vor einem freien Sofa, Sessel oder einer Bank steht der Knopf „Hinsetzen“, vor dem Bett „Hinlegen“. An der Bushaltestelle setzt du dich nur mit „Hinsetzen“ auf die Bank, zum Einsteigen steht deine Figur von selbst auf.
- Zum Aufstehen tippst du auf „Aufstehen“ oder einfach woanders hin. Sitzen und Liegen kosten keine Spielzeit.
- Auf Sofa, Sessel und Bänken sitzt deine Figur richtig auf der Sitzfläche und rutscht bis an die Lehne. Die Hände liegen dabei auf den Knien. Am Schreibtisch bleibt die Haltung mit den Händen an der Tastatur.
- An der Bushaltestelle sitzt deine Figur auf der Bank statt darüber und lehnt hinten an der Glaswand.
- Ohne 3D-Ansicht bleibt alles wie bisher.
- In den Läden, am PC zu Hause, in der Firma, an den Schaltern von Bank und Amt und am Kleiderschrank bleibt der Knopf „Zurück“ oben stehen, auch wenn du weit nach unten scrollst.
- Die Übersicht (Spielfigur, Tickets, Ansehen, Wissensstand) ist jetzt ein Reiter im Spiel-Handy, neben Aufträgen, Erledigt und Karte.
- Die Leiste unten zeigt nur noch das Handy, was du am Ort tun kannst (zum Beispiel „Hineingehen“) und „Spiel verlassen“. Die Knöpfe „Übersicht“ und „Karte“ gibt es dort nicht mehr, beides findest du im Handy. Ohne 3D-Ansicht bleibt der Knopf „Orte“.
- „Spiel verlassen“ steht jetzt unten in der Leiste statt oben rechts und bleibt auch beim zugeklappten Hinweis zu sehen.

## A 0.80.0
Im Spiel ist die Kamera draußen jetzt näher an deiner Figur, und das Spiel-Handy hat eine Karte der Stadt.

- Draußen folgt die Kamera deiner Figur aus festem, nahem Abstand. Mit dem Mausrad, mit + und − oder mit zwei Fingern kannst du noch ein wenig näher heran oder weiter weg, aber nicht mehr über die ganze Stadt.
- Mit der rechten Maustaste drehst du die Kamera (zur Seite ziehen) und neigst sie (nach oben oder unten ziehen). Am Handy drehst und neigst du mit zwei Fingern. Am PC drehen auch Q und E, R und F neigen. Die Neigung bleibt zwischen flach und steil, so dass du immer gut siehst.
- Die Ansicht lässt sich draußen nicht mehr verschieben: Sie bleibt bei deiner Figur.
- In Gebäuden bleibt alles wie bisher: Du siehst den ganzen Raum.
- Den Überblick über die Stadt gibt jetzt die Karte im Spiel-Handy. Der Knopf „Karte“ öffnet sie. Jeder Ort hat eine Nummer, darunter steht die Liste aller Orte mit derselben Nummer. Tippst du auf einen Ort, auf der Karte oder in der Liste, geht deine Figur sofort los. Ist der Bus schneller, steht dort auch „Mit dem Bus“.
- Die Karte zeigt Straßen, Gleise, Wasser, Parks, Häuser, Haltestellen, wo du gerade bist und wo eine Aufgabe auf dich wartet.
- In Innenräumen ragt nichts mehr durch die Wände: Steht ein Esstisch an der Wand, fehlen dort die Stühle. Ein Schreibtisch, dessen Vorderseite zur Wand zeigt, wird umgekehrt aufgestellt. Ein Bauzaun steht richtig herum, und das Silvester-Feuerwerk bleibt im Raum.

## A 0.79.0
Die Prüfung im echten Format hat jetzt 15 neue Prüfungssätze.

- Für die AP1 gibt es fünf neue Sätze. Sie gelten wie bisher für alle Fachrichtungen.
- Für die AP2 Systemintegration gibt es je fünf neue Sätze in den Bereichen „Konzeption und Administration von IT-Systemen“ und „Analyse und Entwicklung von Netzwerken“.
- Jeder Satz spielt in einer eigenen erfundenen Firma, von der Zahnarztpraxis über die Bootswerft bis zum Abwasserbetrieb. Die vier Aufgaben eines Satzes gehören zu dieser Firma.
- Viele Sätze haben Netzpläne, Monitor-Bilder, Tabellen und Konfigurationen als Anlagen. In mehreren Sätzen zeichnest du ein UML-Aktivitätsdiagramm oder ein ER-Modell, auf Papier oder mit dem Zeichen-Baukasten.
- Beim Start nimmt das Programm den nächsten Satz, den du noch nicht bearbeitet hast. Hast du alle bearbeitet, kommt der, den du am längsten nicht mehr hattest.
- Die bisherige Prüfung, dein Lernstand und das Spiel bleiben, wie sie sind.

## A 0.78.0
Zeichenaufgaben kannst du jetzt auch im Programm lösen: mit dem Zeichen-Baukasten.

- Unter jeder Zeichenaufgabe öffnet der Knopf „Im Programm zeichnen“ den Baukasten. Er kann UML-Aktivitätsdiagramme (Start, Aktion, Verzweigung, Zusammenführung, Ende) und ER-Modelle in Chen-Notation (Entität, Beziehung, Attribut).
- Du wählst einen Baustein, und er erscheint an der nächsten freien Stelle. Mit Maus oder Finger tippst du auf einen Baustein, um ihn zu wählen, und auf ein freies Feld, um ihn dorthin zu setzen. Verbindungen ziehst du mit „Verbinden durch Antippen“. Bedingungen an Pfeilen, Kardinalitäten (1, n, m) und Schlüsselattribute stellst du beim gewählten Baustein ein.
- Ein vorgegebener Anfang steht fest in der Zeichenfläche und lässt sich nicht verschieben oder löschen.
- Alles geht auch ohne Maus: Die Liste „Deine Zeichnung“ nennt jeden Baustein mit Stelle und „verbunden mit …“. Beim gewählten Baustein gibt es Knöpfe wie „Nach rechts“ oder „Verbinden mit“. So kann man auch mit Tastatur und Screenreader zeichnen.
- Nach dem Abgeben siehst du deine Zeichnung neben dem Musterbild. Das Programm zählt, was sich zählen lässt: Bausteine je Art, Verbindungen, Kardinalitäten, Schlüsselattribute und die Regeln des Diagramms. Es zeigt das grün oder rot. Die Punkte vergibst du weiter selbst mit Häkchen.
- Deine Zeichnung wird wie jede Antwort gespeichert und bleibt auch erhalten, wenn das Programm unerwartet endet. Zeichnen auf Papier geht weiter wie bisher.

## A 0.77.0
Die Prüfung im echten Format zeigt jetzt Netzpläne, Monitor-Bilder und Zeichenaufgaben.

- Neu ist der erste Prüfungssatz für die AP2 Systemintegration im Bereich „Konzeption und Administration von IT-Systemen“: ein erfundener Pflegedienst mit vier Aufgaben zu Server, Netz, Datenbank und Datensicherung.
- Netzpläne und Monitor-Bilder werden als Bild gezeichnet: Geräte mit Symbol und Angaben, Leitungen mit Nummern und einer Legende darunter, Verläufe von Prozessor, Arbeitsspeicher, Datenträger und Netzwerk über die Zeit. Sie sind bei jeder Schriftgröße scharf und lassen sich auf kleinen Bildschirmen seitlich wischen.
- Unter jedem Bild zeigt der Knopf „Als Text zeigen“ den ganzen Inhalt als Text, zum Beispiel „Router, verbunden mit Switch über …“. So kann auch ein Screenreader alles vorlesen.
- Zeichenaufgaben wie ein ER-Modell löst du auf Papier. Ein vorgegebener Anfang steht als Bild in der Aufgabe. Nach dem Abgeben siehst du das Musterbild und hakst ab, was in deiner Zeichnung stimmt.
- Auf einem breiten PC-Bildschirm stehen die Aufgabe und ihre Anlagen nebeneinander. Am Handy und bei großer Schrift wechselst du wie bisher zwischen „Aufgabe“ und „Anlagen“.
- Die bisherige Prüfung, der Prüfungssatz für die AP1, dein Lernstand und das Spiel bleiben, wie sie sind.

## A 0.76.0
Neu im Prüfungstrainer: die Prüfung im echten Format.

- Unter „Prüfung“ gibt es jetzt eine zweite Art zu üben. Sie ist aufgebaut wie die IHK-Abschlussprüfung: eine erfundene Firma für alle vier Aufgaben, Teilaufgaben mit Arbeitsanweisung und Punkten, Anlagen wie Tabellen, Konfigurationen und ein englischer Text. Du hast 90 Minuten ohne Pause und kannst 100 Punkte erreichen.
- Du antwortest in Textfeldern, in einzelnen Angaben, mit Rechenweg und Ergebnis, in Tabellen, in Feldern für IP-Adressen und Masken und durch Ankreuzen.
- Zahlen, Felder, Tabellen und Kreuze bewertet das Programm selbst und zeigt grün oder rot. Den Rest vergleichst du mit der Musterlösung und hakst ab, was du richtig hattest. Danach bekommst du Punkte, Note und eine Übersicht nach Aufgaben.
- Die Ergebnisse stehen in einer eigenen Liste auf der Karte „Prüfung im echten Format“. Sie zählen nicht ins Gesamtergebnis, das bleibt genau wie vorher.
- Zum Start gibt es einen Prüfungssatz für die AP1. Er gilt für alle Fachrichtungen. Für die AP2 folgen Sätze in späteren Versionen.
- Eine angefangene Prüfung bleibt gespeichert: Schließt du das Programm, geht es beim nächsten Öffnen weiter, die Zeit läuft dabei weiter.
- Die bisherige Prüfung, dein Lernstand und das Spiel bleiben, wie sie sind.

## A 0.75.2
Die Spielstadt ist neu gestaltet: mehr Zebrastreifen, mehr Grün und sanfte Hügel.

- Die Stadt hat vier neue Zebrastreifen, jetzt sind es neun. Die Spielfigur geht weiter nur auf dem Gehweg und quert die Straße auf einem Zebrastreifen, an einer Ampel oder auf einem Bahnübergang. Steht sie auf einem Zebrastreifen, halten die Autos davor.
- Sechs neue Parks, fünf neue Blumenbeete und 18 neue Bäume machen die Stadt grüner.
- Am westlichen und am östlichen Stadtrand gibt es jetzt sanfte Hügel. Häuser, Straßen, Wege, Laternen und Haltestellen stehen weiter auf ebenem Boden.
- Talheim hat einen neuen Zugang mit eigenem Weg zur Straße, und die Bushaltestelle dort steht an einer neuen Stelle. Dadurch lohnt sich der Bus auf mehr Wegen, und manche Fahrten werden ein paar Minuten kürzer.
- Dein Spielstand, dein Geld, deine Aufgaben, das Lernen und dein Lernstand bleiben, wie sie sind. Zu Fuß dauert ein Weg von Ort zu Ort im Spiel so lange wie vorher.

## A 0.75.1
Die Spielstadt zeigt auf manchen Handys und Tablets keine Bildfehler mehr, die Spielfigur geht nicht mehr über die Straße, und die Ortsliste lässt sich immer schließen.

- Auf Geräten mit einem Grafikchip von Mali (zum Beispiel dem Galaxy Tab A8) ragten in der Stadt lange, spitze Dreiecke aus Straßen, Gehwegen, Kreisverkehren und dem Teich über die Wiese. Straßen sahen stellenweise zerrissen oder dunkel aus.
- Die Ursache: Das Spiel ließ die Grafik die Lage der Ecken mit zu wenigen Stellen rechnen. Viele Geräte rechnen trotzdem genau, Mali-Chips nicht. Jetzt rechnet das Spiel die Lage überall genau.
- Auf allen anderen Geräten und am PC sieht die Stadt genau so aus wie vorher.
- Ein Problembericht nennt jetzt zusätzlich, wie genau die Grafik des Geräts rechnet. So lassen sich solche Fehler künftig schneller finden.
- Die Spielfigur geht nicht mehr über die Fahrbahn oder über die Schienen. Sie bleibt auf dem Gehweg und quert eine Straße nur auf einem Zebrastreifen oder an einer Ampel, und zwar gerade über die Mitte. Über die Schienen geht sie nur auf einem Bahnübergang. Liegt dein Ziel auf der anderen Straßenseite, führt der Weg über den nächsten Übergang. Das gilt beim Gehen von Ort zu Ort und nach einem Tipp in die Stadt.
- Die Ortsliste schließt sich jetzt, sobald die Figur einen Laden oder ein anderes Haus betritt. Vorher blieb sie drinnen offen, und es gab keinen Knopf, um sie zu schließen. Draußen öffnet der Knopf „Orte“ sie wie gewohnt.
- Dein Spielstand, dein Geld, deine Aufgaben, das Lernen und dein Lernstand bleiben, wie sie sind. Ein Weg von Ort zu Ort dauert im Spiel so lange wie vorher.

## A 0.75.0
Neue Aufgaben können jetzt in einem anderen Gebäude warten.

- Eine Aufgabe, die im Stadtbau-Werkzeug neu angelegt wird, kann einen Arbeitsort haben: ein Büro, eine Firma bei einer Kundschaft, einen Laden oder einen Schalter. Wer dir die Aufgabe gibt, wartet dann dort im richtigen Raum auf dich. Gehst du hinein und sprichst die Person an, bekommst du die Aufgabe wie gewohnt.
- Soll die Person nicht mitkommen, liegt die Aufgabe trotzdem dort bereit: Im Gebäude steht dann „Hier wartet ein Auftrag“, und du kannst ihn an Ort und Stelle annehmen.
- Das Aufgabenbuch nennt bei solchen Aufgaben das Gebäude, den Raum und die Etage und sagt, wer dort auf dich wartet. „Hingehen“ führt dich direkt dorthin.
- Ist die Aufgabe erledigt, steht die Person wieder an ihrem gewohnten Platz.
- Tippst du in einem Gebäude dicht neben eine Person auf den Boden, bleibt deine Figur jetzt mit etwas Abstand vor ihr stehen. Vorher konnten die beiden ineinander stehen.
- Alle bisherigen Aufgaben bleiben genau wie vorher. Dein Spielstand, dein Geld, deine Aufgaben, das Lernen und dein Lernstand bleiben, wie sie sind.

## A 0.74.0
Die Spielstadt läuft auf schwachen Geräten ruhiger.

- In der Grafikstufe „Niedrig“ war die neue Stadt aus der Nähe zu aufwendig für schwache Geräte. Jetzt zeichnet das Spiel Laternen, Bahnübergänge, Ampel- und Haltestellenmasten nur noch dort, wo du gerade hinschaust. So hat das Gerät deutlich weniger zu tun, in allen Grafikstufen.
- Die Stadt sieht genau so aus wie vorher, bei Tag und bei Nacht. Die Laternen leuchten nachts wie gewohnt.
- Dein Spielstand, dein Geld, deine Aufgaben, das Lernen und dein Lernstand bleiben, wie sie sind.

## A 0.73.0
Du kannst jetzt selbst mit dem Bus fahren.

- Geh zu einer Bushaltestelle (tippe auf das Wartehäuschen) und warte dort. Hält der Bus, steht unten der Knopf „Einsteigen“. Solange du einsteigst, fährt der Bus nicht ab; steht deine Figur an der Haltestelle, wartet er etwas länger als sonst.
- Im Bus zeigt die Kamera den Bus von außen und fährt mit. Unten steht der Knopf „Aussteigen“. Drückst du ihn, hält der Bus an der nächsten Haltestelle, und du stehst neben ihr. Drückst du nicht, fährst du weiter, Haltestelle für Haltestelle.
- Die Fahrt ist kostenlos und kostet Spielzeit nach der gefahrenen Strecke, so wie die Busfahrt aus der Ortsliste.
- Der Knopf „Mit dem Bus“ in der Ortsliste bleibt und funktioniert wie bisher.
- Dein Spielstand, dein Geld, deine Aufgaben, das Lernen und dein Lernstand bleiben, wie sie sind.

## A 0.72.1
Fehler im Straßenverkehr der Spielstadt behoben.

- Der Bus blieb an einer Haltestelle der neuen Stadt für immer stehen, und die Autos dahinter stauten sich. Jetzt hält er einige Sekunden und fährt dann weiter zur nächsten Haltestelle.
- Die Autos fuhren nur noch ein paar Sekunden, nachdem du zuletzt etwas getan hattest, und blieben dann mitten auf der Straße stehen. Jetzt fährt der Verkehr draußen immer weiter. Die Autos halten nur, wenn deine Figur auf der Fahrbahn oder auf einem Zebrastreifen steht.
- Dein Spielstand, dein Geld, deine Aufgaben, das Lernen und dein Lernstand bleiben, wie sie sind.

## A 0.72.0
Vorbereitung für das Stadtbau-Werkzeug, im Spiel ändert sich nichts.

- Das Stadtbau-Werkzeug kann jetzt einen Innenraum so zeigen, wie das Spiel ihn zeichnet. Dafür hat das Spiel eine kleine Ergänzung bekommen, die nur das Werkzeug benutzt.
- Spielstand, Geld, Aufgaben, die Stadt, das Lernen und dein Lernstand bleiben, wie sie sind.

## A 0.71.0
Die Spielstadt ist neu gebaut.

- Die Stadt, in der du spielst, hat einen neuen Aufbau: alle Orte, die du kennst, stehen an neuen Plätzen, dazu Straßen mit Gehwegen, Zebrastreifen, ein Bus mit Haltestellen, Teiche, Parks und mehrere Bahngleise.
- Wege in der Stadt kosten jetzt 1 Spielminute je Schritt statt 2. Du kommst also in derselben Spielzeit weiter als vorher.
- Mit Gehwegen gehst du auf dem Gehweg. Über die Fahrbahn gehst du an einem Zebrastreifen; dort halten die Autos.
- Wo der Bus schneller ist als zu Fuß, zeigt die Ortsliste beide Zeiten und den Knopf „Mit dem Bus“.
- Im Elektromarkt erreichst du jetzt jede Ware zu Fuß.
- Dein Spielstand, dein Geld, deine Aufgaben, das Lernen und dein Lernstand bleiben, wie sie sind. Wege, die du früher gegangen bist, behalten ihre Spielzeit.

## A 0.70.0
Vorbereitung für die neue Spielstadt: Gebäude können schräg stehen.

- Häuser in der Spielstadt können jetzt in Schritten von 15 Grad gedreht stehen, zum Beispiel ein Bahnhof neben einem schrägen Gleis. Tür, Fußweg, Laternen und alle Wege der Figur richten sich danach.
- Ein Haltepunkt (kleiner Bahnhof) kann jetzt einen freien Bahnsteig haben: das Wartehäuschen steht hinter dem Bahnsteig, daneben eine blaue Zuganzeige mit leuchtender Schrift, wie an einem echten Bahnsteig.
- Ein Gebäude mit Toren, dessen Seitenwände keinen Platz für eine Tür haben, bekommt seinen Eingang an einem kleinen Vorbau mit Tür und Vordach.
- Abstellgleise können mit einer Weiche vom Hauptgleis abzweigen und bis in das Tor eines Lokschuppens führen. Ein Gleis, das frei endet, hat am Ende einen rot-weißen Prellbock.
- Fenster an schräg gedrehten Häusern leuchten nachts wie an allen anderen Häusern.
- Ein Bahnsteig kann einem Bahnhof zugeordnet sein. Der stehende Zug hält dann genau an diesem Bahnsteig.
- Selbst angelegte Fußwege in einer neuen Stadt zählen jetzt auch für die Spielzeit eines Wegs: wer über einen Fußweg abkürzt, braucht weniger Spielminuten.
- In der heutigen Stadt steht kein Haus schräg und es gibt dort keine dieser neuen Teile, darum sieht dort alles aus wie vorher.
- Dein Spielstand, das Lernen und dein Lernstand bleiben, wie sie sind.

## A 0.69.0
Vorbereitung für die neue Spielstadt.

- Brücken über den Fluss werden breiter, wenn die Straße einen Gehweg hat: das Geländer steht dann außen am Gehweg, und du gehst auf der Brücke über den Fluss. In der heutigen Stadt haben die Straßen keinen Gehweg, dort sieht alles aus wie vorher.
- Ein Gebäude ohne eigenen Ort zeigt kein Baugerüst mehr.
- Dein Spielstand, das Lernen und dein Lernstand bleiben, wie sie sind.

## A 0.68.1
Kleine Korrektur in der Spielstadt.

- Am Lokschuppen schwebten drei graue Platten neben dem Dach in der Luft. Sie sind weg; sonst sieht die Stadt aus wie vorher.
- Dein Spielstand, das Lernen und dein Lernstand bleiben, wie sie sind.

## A 0.68.0
Neue Kleidung, Brillen, Taschen und Bärte im Spiel, Frisuren an der 3D-Figur und ein neuer begehbarer Kleiderschrank.

- Im Kaufhaus gibt es 46 neue Stücke: T-Shirts mit kurzen Ärmeln, lange Hemden und Blusen, kurze Hosen, Kleider und Röcke, Jacken und Mäntel, Brillen und Handtaschen. Dafür hat das Kaufhaus vier neue Abteilungen („Kleider und Röcke“, „Jacken und Mäntel“, „Brillen“, „Handtaschen“). Die neuen Stücke liegen bei den Oberteilen bzw. bei den Kappen und Mützen aus.
- Du kannst jetzt zusätzlich ein Kleid oder einen Rock, eine Jacke oder einen Mantel, eine Brille und eine Tasche tragen. Ein Kleid deckt Oberteil und Hose, eine Jacke liegt über dem Oberteil. Alle Stücke siehst du an deiner Figur in der Stadt und in den Räumen.
- Die Frisur (lang, Zopf, Locken, Glatze) ist jetzt auch an der 3D-Figur zu sehen, bei dir und bei den Personen im Spiel.
- Beim Anlegen eines neuen Spielstands kannst du einen Bart wählen (keiner, Vollbart, Schnurrbart). Wie Hautton, Frisur und Haarfarbe lässt er sich danach am Kleiderschrank nicht mehr ändern. Vorhandene Spielstände bleiben ohne Bart.
- Der begehbare Kleiderschrank sieht neu aus: eine Schrankwand mit zwei Schränken, einem Spiegel, einer Kommode in der Mitte, einer Kleiderstange und gefalteten Stapeln. Er ist genauso groß wie vorher und steht an derselben Stelle.
- Dein Spielstand, das Lernen und dein Lernstand bleiben, wie sie sind.

## A 0.67.1
Schnellerer Wechsel der Fachrichtung und ein vollständigerer Satz in der Auftragsliste.

- Wechselst du nacheinander zu mehreren Fachrichtungen, lädt das Programm jetzt nur die Inhalte der neuen Fachrichtung nach. Die schon geladenen Fachrichtungen werden nicht noch einmal aufbereitet, darum geht der Wechsel zur dritten oder vierten Fachrichtung schneller.
- Die Inhalte selbst, ihre Reihenfolge und dein Lernstand bleiben genau gleich.
- In der Auftragsliste im Handy endete der Kurztext eines Auftrags manchmal mit einem Doppelpunkt, und das Wichtigste fehlte (zum Beispiel „… der Talbahn an:“). Jetzt steht der folgende Satz mit dabei.

## A 0.67.0
Neu im Spiel: ein Handy mit deinen Aufträgen und Busfahrten in Städten mit Haltestellen.

- Unten links in der Spielstadt ist jetzt ein Handy-Knopf mit der Zahl deiner offenen Aufträge. Er öffnet deine Auftragsliste im Aussehen eines Handys, am PC auch mit der Taste L (in den Optionen unter „Tastenbelegung“ änderbar). Der Pfeil zum Ein- und Ausklappen des Hinweisfelds steht jetzt am rechten Rand derselben Karte.
- Die Auftragsliste hat zwei Reiter: „Offen“ und „Erledigt“. Zu jedem Auftrag stehen Titel, Auftraggeber, Ort (mit Etage und Öffnungszeit) und der erste Satz des Tickets da, bei neuen Aufträgen „neu heute“. Gehört ein Auftrag zu einer Reihe, steht dabei, der wievielte er ist, mit ✓ für erledigt, ● für jetzt und 🔒 für erst danach.
- Mit „Hingehen“ geht deine Figur zum Ort des Auftrags, wie über die Ortsliste. Die Liste zeigt nur an und ändert nichts an deinem Spielstand.
- In einer Stadt mit Bushaltestellen kannst du mit dem Bus fahren. Ist der Bus schneller als zu Fuß, steht in der Ortsliste bei dem Ort „Zu Fuß … Min., mit dem Bus … Min.“ und der Knopf „Mit dem Bus“. Die Fahrt ist kostenlos und kostet nur Spielzeit (Weg zur Haltestelle, Warten auf den Bus, Fahrt).
- Deine Figur geht zur Haltestelle, fährt im Bus im Zeitraffer (höchstens 8 Sekunden) und geht von der Ausstiegs-Haltestelle zum Ziel. Antippen während der Fahrt überspringt sie.
- Die mitgelieferte Stadt hat keine Haltestellen; dort gibt es keinen Bus und alles bleibt wie bisher. Dein Spielstand, das Lernen und dein Lernstand bleiben, wie sie sind.

## A 0.66.1
Kleine Verbesserung im Teil, den Spiel und Stadtbau-Werkzeug gemeinsam nutzen.

- Das Stadtbau-Werkzeug zeigt seine 3D-Ansicht jetzt auch dann, wenn eine Straßenlaterne an ihrer Straße keinen freien Platz findet. Im Spiel selbst ändert sich nichts; eine solche Stadt wird vom Werkzeug weiterhin nicht freigegeben.

## A 0.66.0
Die Spielstadt kann jetzt Hügel haben, und Auftraggeber draußen sprechen dich auch beim Start an.

- Eine Stadt aus dem Stadtbau-Werkzeug kann Hügel mitbringen: runde oder längliche Hügel bis 1,5 hoch und frei gemalte Höhen. Sie liegen auf der Wiese, im Winter mit Schnee, und brauchen keinen zusätzlichen Zeichenschritt.
- Deine Figur geht über Hügel und steht dabei auf dem Boden; die Kamera geht weich mit nach oben und unten. Hänge steiler als 45 Grad kann die Figur nicht hinaufgehen.
- Bäume, Gras und Büsche stehen auf dem Hang und schweben oder versinken nicht; Gras und Büsche wachsen nur dort, wo der Boden eben genug ist.
- Häuser, Straßen, Wege, Laternen, Autos und Auftraggeber stehen nie auf einem Hügel; Wege, Türen und alle Orte bleiben gleich erreichbar.
- Steht deine Figur beim Start des Spiels schon an einem Ort mit einem Auftraggeber draußen, spricht er dich gleich an (vorher erst nach dem ersten Schritt).
- Im Laden bleibt deine Figur beim Ansprechen so weit vor einer Person stehen, dass sich beide nicht berühren.
- Eine fehlerhafte Stadt-Datei lädt das Spiel nicht und sagt, was nicht stimmt.
- Die mitgelieferte Stadt hat keine Hügel und ist unverändert. Dein Spielstand, das Lernen und dein Lernstand bleiben, wie sie sind.

## A 0.65.0
Neue Aufträge und Auftraggeber aus dem Stadtbau-Werkzeug kommen ins Spiel.

- Eine Stadt aus dem Stadtbau-Werkzeug kann eigene Auftraggeber mitbringen: Personen mit Namen und Aussehen, die in einem Geschäft, an einem Schalter oder draußen in der Stadt stehen (draußen höchstens 12). Auch Personen aus dem Spiel können dort an einem neuen Platz stehen.
- Diese Personen sprechen dich an: drinnen wie die Verkäufer, mit einem Ausrufezeichen, wenn sie heute einen Auftrag haben; draußen, wenn du nah herangehst oder vor dem Ort in ihrer Nähe ankommst (auch ohne 3D über die Ortsliste). Der Knopf „Auftrag annehmen“ öffnet das Ticket wie im Büro.
- Neue Aufträge sind Fragen mit Auswahl oder Zuordnung. Sie kommen wie alle Aufträge an ihrem Tag in den heutigen Ablauf, nach den bisherigen, und bringen Geld und Ruf.
- Bisherige Aufträge können in einer solchen Stadt eine andere Person als Auftraggeber haben; ihre Texte und ihre Belohnung bleiben gleich.
- Eine fehlerhafte Stadt-Datei lädt das Spiel nicht und sagt, was nicht stimmt. Nichts wird still weggelassen.
- Die mitgelieferte Stadt ist unverändert. Dein Spielstand, das Lernen und dein Lernstand bleiben, wie sie sind.

## A 0.64.0
Neue Einstellung „Grafik“: du kannst wählen, wie aufwendig die Spielstadt gezeichnet wird, und siehst, wie stark dein Gerät dabei arbeitet.

- In den Optionen gibt es in der Gruppe „Aussehen“ die Karte „Grafik“ mit vier Stufen: Niedrig, Mittel, Hoch und Eigene. Jede Stufe hat einen kurzen Satz, was sie tut.
- Niedrig spart am meisten: Häuser in der Ferne werden schon früher einfach gezeichnet, kein Gras und keine Büsche, halb so viele Autos und Gestalten, die Stadt in 75 % Auflösung und höchstens 30 Bilder je Sekunde. Gut für ältere Handys und Tablets und für einen kühleren Akku.
- Mittel ist die Vorgabe und sieht genau so aus wie bisher.
- Hoch ist für starke Geräte: volle Formen bis in die Ferne und Gras weiter sichtbar.
- Bei „Eigene“ wählst du jeden dieser Werte selbst.
- Beim ersten Start nach dem Update wählt das Programm einmal selbst eine Stufe passend zum Gerät (zum Beispiel Hoch an einem PC mit starker Grafikkarte, Niedrig ohne Grafikkarte). Danach ändert es die Stufe nie mehr von allein; du kannst sie jederzeit umstellen.
- Unter der Stufe steht die Belastung des Geräts vom letzten Besuch in der Stadt: Bilder je Sekunde, Rechenzeit je Bild, Arbeitsspeicher und Prozessor des Programms und, wo das Gerät es meldet, die Grafikkarte. Was ein Gerät nicht meldet, steht als „nicht verfügbar“ da.
- Der Schalter für die Leistungsanzeige im Spiel steht jetzt auch in dieser Karte. Ist er an, zeigt die Zeile oben links im Spiel zusätzlich Arbeitsspeicher, Prozessor und Grafikkarte. Es wird nichts aufgezeichnet.
- Die Stufe ändert nur, wie die Stadt gezeichnet wird. Spielstand, Häuser, Türen, Wege und deine Figur bleiben in jeder Stufe gleich. Am Lernen und an deinem Lernstand ändert sich nichts.

## A 0.63.0
Umbau im Inneren für die Spielstadt. Das Spiel sieht genauso aus und verhält sich wie bisher.

- Der Teil, der die Stadt und die Innenräume baut und zeichnet (die eigene „Engine“ von Spiel und Stadtbau-Werkzeug), ist jetzt ein eigener Baustein des Programms. Er kennt die Spielregeln nicht mehr selbst, sondern fragt sie über eine schmale, feste Schnittstelle ab.
- Dazu kommt ein zweiter kleiner Baustein mit den gemeinsamen Grundlagen (Rechnen und Lesen wie im Original, Jahres- und Festzeiten, Wege in Räumen).
- Das macht spätere Städte und Erweiterungen sicherer, weil ein Fehler an einer Stelle nicht mehr unbemerkt in einen anderen Teil wirken kann.
- Am Lernen, am Spielverlauf und an deinem Lernstand ändert sich nichts.

## A 0.62.1
Kleine Absicherung für spätere Städte. Das Spiel sieht genauso aus und verhält sich wie bisher.

- Zwei kleine Dateien der Spielstadt (welche Fassung einer Stadt gilt, und welche Stücke aus dem Baukasten mitgeliefert werden) tragen jetzt eine Nummer für ihren Aufbau. Bekommt die Lernplattform später einmal eine Datei mit neuerem Aufbau, sagt sie klar „Bitte das Programm aktualisieren“, statt sie falsch zu lesen. Ältere Dateien ohne Nummer lesen sich weiter.
- Am Lernen, am Spielverlauf und an deinem Lernstand ändert sich nichts.

## A 0.62.0
Die Autos im Spiel werden sparsamer gezeichnet. Sie sehen aus wie bisher.

- Taxi, Lieferwagen, Limousine, Polizei, Krankenwagen und Müllwagen bestehen jetzt aus rund einem Viertel bis einem Drittel weniger Dreiecken. Die Räder haben 12 statt 24 Ecken im Umfang, und Flächen unter dem Wagenboden, die man nie sieht, fallen weg.
- Das hilft vor allem dort, wo viele Autos stehen, zum Beispiel auf einem vollen Parkplatz. Form, Farben und Größe der Autos bleiben gleich.
- Am Lernen, am Spielverlauf und an deinem Lernstand ändert sich nichts.

## A 0.61.0
Das Spiel kennt jetzt Bushaltestellen, einen Linienbus und Parkplätze für neue Städte. Die heutige Stadt hat nichts davon und sieht genauso aus wie bisher.

- Eine Bushaltestelle steht an einer geraden Straße mit Gehweg: Wartehäuschen mit Bank, Schild mit „H“ und eine gelbe Zickzack-Linie auf der Fahrbahn. Im Häuschen wartet eine Figur.
- Gibt es Haltestellen, fährt ein gelber Linienbus von allein alle Haltestellen so an, dass sie rechts liegen. Er hält an jeder Haltestelle etwa vier Sekunden; Autos dahinter warten. Die wartende Figur steigt ein und ist nach einer Weile wieder da. Ab sieben Haltestellen fahren zwei Busse.
- Ein Parkplatz liegt hinter dem Gehweg, mit Einfahrt über den Gehweg und weißen Linien. Dort parken Autos, jeden Spieltag anders, auf allen Geräten gleich.
- Bricht beim Laden eines Updates die Verbindung mitten in der Datei ab, versucht das Programm es wie bei einer Störung von GitHub noch einmal. Vorher meldete es in diesem Fall fälschlich einen Fehler beim Speichern.
- Die Neuerungen im Update-Fenster und der Lizenztext stehen jetzt als normaler Text da und nicht mehr in einem Eingabefeld.
- Am Lernen, am Spielverlauf und an deinem Lernstand ändert sich nichts.

## A 0.60.0
Das Spiel kennt jetzt Ampeln für neue Städte. Die heutige Stadt hat keine Ampel und sieht genauso aus wie bisher.

- Eine Ampel steht an einer Kreuzung oder Einmündung. An jeder Straße stehen ein Mast mit roter, gelber und grüner Lampe, eine weiße Haltelinie und eine Fußgängerfurt mit weißen Streifen. Die Lampen leuchten, nachts besonders hell.
- Die Ampeln schalten im festen Takt: erst hat die eine Straße Grün, dann die andere. Autos halten bei Rot und Gelb vor der Haltelinie und fahren bei Grün weiter.
- Deine Figur geht über die Furten wie über einen Zebrastreifen. Sie muss nicht warten; steht sie auf der Fahrbahn, halten die Autos wie bisher.
- Am Lernen, am Spielverlauf und an deinem Lernstand ändert sich nichts.

## A 0.59.1
Vorbereitung für Wege an neuen Städten. Die heutige Stadt sieht genauso aus wie bisher.

- Ein Weg von einer Haustür zur Straße aus einer neuen Stadt des Stadtbau-Werkzeugs kann jetzt runde Ecken haben, wie die Fußwege. Vorher lagen an jedem Knick zwei Wegstücke übereinander.
- Hat ein Haus aus dem Werkzeug eine Glastür in einem dunklen Rahmen, zeigt das Spiel genau diese Tür, wenn die Tür des Hauses dort liegt.
- Am Lernen, am Spielverlauf und an deinem Lernstand ändert sich nichts.

## A 0.59.0
Das Spiel zeichnet die Stadt noch sparsamer, und du kannst dir anzeigen lassen, wie viel es zeichnet. Von nah sieht die Stadt aus wie bisher.

- Dinge, die in der Stadt oft vorkommen (zum Beispiel Büsche, Steine, Blumen und die Geschenke zu Weihnachten), zeichnet die Grafikkarte jetzt in einem Zug statt jedes einzeln mitzuschleppen. Was gerade nicht im Bild ist, wird dabei gar nicht gezeichnet. Das spart viele Dreiecke, vor allem aus der Nähe.
- Neu in den Optionen unter „Diagnose und Werkzeuge“, Abschnitt Leistungsmessung: der Schalter „Leistungsanzeige im Spiel“. Ist er an, steht im Spiel oben links eine kleine Zeile mit Bildern je Sekunde, Dreiecken und Zeichenaufrufen. Vorgabe ist aus.
- Am Lernen, am Spielverlauf und an deinem Lernstand ändert sich nichts.

## A 0.58.0
Vorbereitung für Türen an neuen Städten. Im Spiel sieht alles aus wie bisher.

- Das Stadtbau-Werkzeug kann jetzt genau ausrechnen, wo an einer Hauswand eine Tür sauber in die Fassade passt. Dafür liest es die Wände eines Hauses so, wie das Spiel sie zeichnet. Das Spiel selbst rechnet und zeichnet dabei unverändert.
- Am Lernen, am Spielverlauf und an deinem Lernstand ändert sich nichts.

## A 0.57.0
Das Spiel zeichnet die Stadt sparsamer. So bleibt es auch auf schwächeren Geräten flüssig, und es ist Platz für neue Dinge wie Ampeln und Haltestellen. Von nah sieht die Stadt genauso aus wie bisher.

- Häuser, die gerade nicht im Bild sind, werden nicht mehr gezeichnet.
- Zoomst du weit heraus, zeigen die Häuser und der Festschmuck (zum Beispiel Weihnachtsbaum und Geschenke) eine vereinfachte Form mit weniger Ecken. Aus dieser Entfernung sieht man kaum einen Unterschied.
- Die Unterseiten von Häusern und Dingen, die auf dem Boden stehen, werden nicht mehr gezeichnet. Man sieht sie ohnehin nie.
- Am Lernen, am Spielverlauf und an deinem Lernstand ändert sich nichts.

## A 0.56.0
Das Spiel kann Häuser aus dem Stadtbau-Werkzeug jetzt in eigenen Farben, mit richtigen Türen und als Fabrikhallen zeigen. Die heutige Stadt sieht genauso aus wie bisher.

- Häuser aus neuen Städten können eine eigene Farbe für Fassade, Dach und Fensterrahmen haben. Die Tür gibt es in Braun, Schwarz, Weiß und Cremefarben.
- Türen an selbst gebauten Häusern sehen jetzt wie Türen aus: ein farbiges Türblatt mit Klinke, bündig in der Wand. Vorher sahen sie aus wie ein Fenster.
- Neue Städte können Fabrikhallen enthalten, mit Schornsteinen, Tanks und Solarplatten auf dem Dach. Auch ein großes Gebäude aus dem Katalog kann ein Haus mit Tür und Innenraum werden.
- Fehler behoben: Stand in einer neuen Stadt eine Laterne ohne Straße in der Nähe, blieb die 3D-Ansicht leer. Jetzt wird die Stadt gezeichnet.
- Am Lernen, am Spielverlauf und an deinem Lernstand ändert sich nichts.

## A 0.55.0
Im Spiel sind die leeren Schilder an den Häusern weg.

- Acht Häuser der Stadt (unter anderem Amt, Bank, Kaufhaus, Möbelhaus und Elektromarkt) hatten auf der Vorderseite eine farbige Platte ohne Schrift. Diese Platten werden nicht mehr gezeichnet. Die Häuser selbst, ihre Türen und die Wege bleiben genau gleich.
- Neue Städte aus dem Stadtbau-Werkzeug können Türen an einer anderen Wand haben. Die Figur geht dann durch diese Tür ins Haus. Die heutige Stadt ändert sich dadurch nicht.
- Steht eine Tür eines Hauses aus dem Stadtbau-Werkzeug genau auf der Tür des Hausmodells, zeigt das Spiel diese Tür. Vorher stand davor eine zweite Tür, die in die Hauswand ragte und flackerte.
- Fehler behoben: Ging beim Schlafengehen ein Speichern genau im falschen Moment schief, konnte der Tag trotzdem enden. Jetzt hört das Spiel in diesem Fall auf und nichts geht verloren.
- Am Lernen, am Spielverlauf und an deinem Lernstand ändert sich nichts.

## A 0.54.0
Im Spiel gibt es Zebrastreifen, und Straßen mit Gehweg werden wie im echten Leben überquert.

- Eine Stadt kann jetzt Zebrastreifen haben: weiße Streifen quer über die Fahrbahn. Die heutige Stadt hat keine, sie kommen mit den neuen Städten aus dem Stadtbau-Werkzeug.
- Hat eine Straße einen Gehweg, läuft die Figur auf dem Gehweg. Über die Fahrbahn einer solchen Straße geht sie nur an einem Zebrastreifen. Straßen ohne Gehweg (wie alle Straßen der heutigen Stadt) kann man weiter überall überqueren.
- Autos halten nur noch, wenn die Figur wirklich auf der Fahrbahn vor ihnen steht. Steht sie am Rand auf dem Gehweg, fahren sie weiter. Steht die Figur auf einem Zebrastreifen, hält jedes Auto davor, bis sie drüben ist.
- Die heutige Stadt sieht genauso aus wie bisher. Am Lernen und an deinem Lernstand ändert sich nichts.

## A 0.53.2
Die Suche nach Updates hält Störungen bei GitHub jetzt aus. Bisher meldete sie in solchen Zeiten oft „Keine Verbindung zu GitHub“ oder „GitHub hat die Anfrage abgelehnt“, obwohl es eine neue Version gab.

- GitHub, wo die neuen Versionen liegen, antwortet manchmal für kurze Zeit mit einer Fehlermeldung. Die Suche fragt dann bis zu vier Mal nach, mit kurzen Pausen dazwischen (15, 30 und 60 Sekunden). Kommt eine Antwort, geht es normal weiter.
- Am PC fragt die Suche nur noch nach der neuesten Version und nicht mehr nach jeder älteren. Das geht schneller und ist weniger anfällig.
- Das gilt für die Suche, für das Herunterladen der neuen Version und am Handy auch für das Laden der neuen App.
- Bleibt GitHub gestört oder hast du kein Internet, kommt nach den Versuchen dieselbe Meldung wie bisher. Die Suche dauert in diesem Fall länger als bisher (ohne Internet etwa zwei Minuten, wenn GitHub gar nicht antwortet einige Minuten).
- Jeder neue Versuch steht im Update-Protokoll (Datei update.log im Datenordner), damit man später sieht, was passiert ist.
- Am Lernen, am Spiel und an deinem Lernstand ändert sich nichts.

## A 0.53.1
Bei 127 Karteikarten und Prüfungsfragen der Fachrichtung Systemintegration verriet die Schreibweise einer Antwort die Lösung. Das ist behoben.

- In diesen Antworten stand ein Wort wie „NICHT“, „KEIN“ oder „NUR“ in Großbuchstaben. Die Großschrift fiel auf und half beim Raten, ohne dass man die Antwort wissen musste.
- Die Wörter stehen jetzt klein geschrieben. Zwei Antworten sind zusätzlich etwas umformuliert, damit sie nicht mehr auffallen. Die richtige Antwort und der Inhalt bleiben gleich.
- In der Frage selbst darf ein Wort weiter groß stehen, wenn es betont werden soll.
- Fachbegriffe der Logik wie „NICHT-Gatter“ oder „NICHT (A UND B)“ bleiben in Großschrift.
- Die Zahl der Karteikarten und Prüfungsfragen bleibt gleich.
- Die 127 Karten und Fragen kommen als neue Fassung. Hast du sie schon geübt, zählen sie wieder als offen. Alles andere in deinem Lernstand bleibt unverändert.

## A 0.53.0
Mehr Lernstoff für die Fachrichtung Systemintegration: Sie hat jetzt genauso viele Karteikarten und Prüfungsfragen wie Anwendungsentwicklung, Daten- und Prozessanalyse und Digitale Vernetzung.

- 1 019 neue Karteikarten und 1 561 neue Prüfungsfragen für Systemintegration, verteilt auf zwölf Themen: IPv6, Routing, Switching & VLAN, WAN & VPN, WLAN, Dienste & Protokolle, Fehlersuche, Netzwerksicherheit, Datensicherung & Notfall, Speicher, Virtualisierung und IT-Betrieb.
- Viele der neuen Fragen sind kleine Fälle aus dem Arbeitsalltag; Rechenaufgaben (zum Beispiel Subnetze, RAID, Datensicherung, Verfügbarkeit) wurden alle nachgerechnet.
- Mit Systemintegration siehst du jetzt 2 584 Karteikarten und 3 735 Prüfungsfragen, genauso viele wie die anderen Fachrichtungen.
- Bisherige Karten, Fragen und dein Lernstand bleiben unverändert. Die anderen Fachrichtungen sehen die neuen Inhalte nicht.

## A 0.52.1
Die Stadt im Spiel sieht genauso aus wie bisher. Diese Version bereitet das Spiel auf eigene Fußwege bis an die Haustür in neuen Städten aus dem Stadtbau-Werkzeug vor.

- Die Prüfung für neue Städte lässt einen Fußweg zu, der genau an einer Haustür endet. Bisher meldete sie ihn fälschlich rot („führt durch das Haus“), weil die Tür etwas in der Hauswand sitzt.
- Ein Fußweg durch die Wand neben der Tür oder quer durch ein Haus bleibt rot.
- Am Spiel, an deinem Spielstand und an deinem Lernstand ändert sich nichts.

## A 0.52.0
Die Stadt im Spiel sieht genauso aus wie bisher. Diese Version bereitet das Spiel darauf vor, dass ein Ort in einer neuen Stadt aus dem Stadtbau-Werkzeug ein anderes Haus bekommt.

- Ein Ort kann ein anderes Aussehen haben, zum Beispiel ein kleines Stellwerk statt eines Bahnhofs. Name, Aufgaben, Kunde, Innenraum und Spielstand bleiben gleich.
- Ein Ort kann in einer neuen Stadt einen anderen Namen bekommen, zum Beispiel „Stellwerk Talheim-Nord“. Aufgaben, Kunde, Innenraum und Spielstand bleiben gleich. Die Prüfung meldet rot, wenn ein Name leer ist, doppelt vorkommt oder länger als 28 Zeichen ist.
- Die Prüfung für neue Städte meldet rot, wenn ein Haus nur aus Flächen besteht, wenn das Namensschild außerhalb der Karte liegt oder wenn ein Bahnsteig auf dem Gleis liegt.
- Die Prüfung erkennt jetzt auch gedrehte Häuser richtig: ihre Tür galt bisher manchmal fälschlich als neben der Wand.
- Die Prüfung lässt keine Stadt mehr durch, die das Spiel beim Start nicht laden könnte.
- Am Spiel, an deinem Spielstand und an deinem Lernstand ändert sich nichts.

## A 0.51.0
Die Stadt im Spiel sieht genauso aus wie bisher. Diese Version bereitet das Spiel auf abwechslungsreicheren Verkehr in neuen Städten aus dem Stadtbau-Werkzeug vor.

- In einer neuen Stadt mit Kurven oder einem Kreisverkehr biegen die Autos an jeder Kreuzung zufällig ab, statt immer dieselbe Runde zu drehen. Nach einigen Abzweigungen fahren sie auf dem kürzesten Weg zurück und beginnen von vorn.
- Jeden Spieltag fahren die Autos andere Wege. Am selben Tag sind die Wege immer gleich, auch auf PC und Handy.
- Gewendet wird weiter nur am Ende einer Sackgasse; am Kreisverkehr haben Autos im Kreis weiter Vorfahrt.
- Die heutige Stadt behält ihre festen Autorouten. Am Spiel, an deinem Spielstand und an deinem Lernstand ändert sich nichts.

## A 0.50.1
Die Stadt im Spiel sieht genauso aus wie bisher. Diese Version verbessert die Prüfung für neue Städte aus dem Stadtbau-Werkzeug.

- Die Prüfung sieht jetzt auch Gebäude, die im Spiel erst später erscheinen, zum Beispiel das Rechenzentrum im Lokschuppen. Sie prüft dort Tür, Weg und Überschneidungen genauso wie bei allen anderen Häusern.
- Am Spiel, an deinem Spielstand und an deinem Lernstand ändert sich nichts.

## A 0.50.0
Die Stadt im Spiel sieht genauso aus wie bisher. Diese Version bereitet das Spiel auf Häuser mit mehreren Stockwerken aus dem Stadtbau-Werkzeug vor.

- Ein Haus in einer neuen Stadt kann bis zu vier Etagen über dem Erdgeschoss haben, verbunden durch eine Treppe oder einen Fahrstuhl.
- Im obersten Stock sieht man die Treppe als Öffnung im Boden mit Stufen nach unten und einem Geländer; darüber läuft man nicht.
- Stehst du vor einer Treppe, erscheint ein Knopf wie „Treppe hoch zum 1. Obergeschoss“. Am Fahrstuhl öffnet der Knopf ein Fenster, in dem du die Etage wählst. Ohne 3D-Ansicht stehen dieselben Knöpfe unter der Ortsliste.
- Das Haus verlässt du nur im Erdgeschoss durch die Eingangstür; oben sagt dir das Spiel, dass du zuerst nach unten musst.
- Das Spiel merkt sich, auf welcher Etage du bist. Beendest du das Programm oben, stehst du beim nächsten Start wieder dort. Gibt es die Etage in einer neuen Stadt nicht mehr, stehst du vor dem Haus.
- Die Prüfung für neue Städte meldet rot, wenn eine Etage größer ist als das Erdgeschoss, wenn eine Etage nicht erreichbar ist, wenn eine Treppe nirgends hinführt oder wenn man oben nicht von der Treppe zu jeder Ware gehen kann.
- An deinem Spielstand und an deinem Lernstand ändert sich nichts; der Abgleich zwischen PC und Handy nimmt die Etage mit.

## A 0.49.0
Die Stadt im Spiel sieht genauso aus wie bisher. Diese Version bereitet das Spiel auf eigene Gleise aus dem Stadtbau-Werkzeug vor.

- Eine neue Stadt kann eigene Gleise mit Bögen haben (Radius 3 oder 4,5). Das Spiel zeichnet sie wie das Gleis in Talheim, mit Bahnübergängen an den Straßen und dem Zug am Bahnsteig.
- Die Prüfung für neue Städte meldet rot, wenn sich zwei Gleise kreuzen oder zu nah beieinander liegen (Weichen gibt es nicht), wenn ein Bogen zu eng gezeichnet ist, wenn ein Gleis durch Wasser führt, wenn eine Straße es zu flach quert oder wenn es über den Rand der Karte reicht.
- Am Spiel, an deinem Spielstand und an deinem Lernstand ändert sich nichts.

## A 0.48.0
Die Stadt im Spiel sieht genauso aus wie bisher. Diese Version bereitet das Spiel auf Fußwege und neue Straßenbögen aus dem Stadtbau-Werkzeug vor.

- Eine neue Stadt kann eigene Fußwege haben: helle Wege nur zum Gehen, mit runden Ecken. Deine Figur geht auf ihnen, Autos fahren dort nicht, und eine Mittellinie gibt es nicht.
- Bäume und kleine Pflanzen halten Abstand zu diesen Wegen.
- Straßenbögen dürfen jetzt auch flacher sein als bisher (von 15 bis 90 Grad in kleinen Schritten); sie schließen genauso ohne Lücke an.
- Die Prüfung für neue Städte meldet rot, wenn ein Fußweg durch ein Haus, durch Wasser oder über das Gleis führt, wenn ein Baum, eine Laterne oder ein anderes Stück darauf steht oder wenn eine Ecke zu eng ist.
- Am Spiel, an deinem Spielstand und an deinem Lernstand ändert sich nichts.

## A 0.47.0
Die Stadt im Spiel sieht genauso aus wie bisher. Diese Version bereitet das Spiel auf gedrehte Häuser aus dem Stadtbau-Werkzeug vor.

- In einer neuen Stadt kann ein Haus mit seiner Vorderseite nach Süden, Westen, Norden oder Osten stehen. Das Spiel zeichnet es gedreht, mit der Tür auf der richtigen Wand, dem Fußweg zur Straße, der Festdeko an der Tür und dem Licht in den Fenstern; die Figur geht um das gedrehte Haus herum.
- Die Prüfung für neue Städte meldet rot, wenn eine Drehung in der Datei keinen erlaubten Wert hat.
- Am Spiel, an deinem Spielstand und an deinem Lernstand ändert sich nichts.

## A 0.46.1
Die Stadt im Spiel sieht genauso aus wie bisher. Diese Version verbessert die Prüfung für neue Städte aus dem Stadtbau-Werkzeug.

- Stößt eine Kurve schräg an das Ende einer anderen Straße, meldet die Prüfung das jetzt rot. Dort würden sonst die Mittellinie fehlen und die Gehwege übereinander liegen.
- Am Spiel, an deinem Spielstand und an deinem Lernstand ändert sich nichts.

## A 0.46.0
Die Stadt im Spiel sieht genauso aus wie bisher. Diese Version bereitet das Spiel auf neue Städte aus dem Stadtbau-Werkzeug vor: dort fahren die Autos jetzt von selbst auf allen Straßen.

- In einer neuen Stadt mit Kurven oder Kreisverkehr bekommen die Autos ihre Wege von selbst aus den Straßen: geradeaus, durch Kurven, an Einmündungen und Kreuzungen und durch den Kreisverkehr.
- Die Autos fahren rechts. Im Kreisverkehr fahren sie gegen den Uhrzeigersinn um die Insel, und wer schon im Kreisverkehr fährt, hat Vorfahrt.
- Am Ende einer Sackgasse wenden die Autos und fahren zurück.
- In der heutigen Stadt fahren die Autos genau wie bisher auf ihren festen Wegen.
- Am Spiel, an deinem Spielstand und an deinem Lernstand ändert sich nichts.

## A 0.45.0
Die Stadt im Spiel sieht genauso aus wie bisher. Diese Version bereitet das Spiel auf Kreisverkehre vor, die mit dem Stadtbau-Werkzeug gebaut werden, und verbessert die Mittellinie in Kurven.

- Eine neue Stadt kann jetzt Kreisverkehre haben: einen runden Ring mit Gehweg und in der Mitte eine Insel mit Rasen und einem Baum. Deine Figur geht auf dem Ring und dem Gehweg und läuft um die Insel herum.
- Dort, wo eine Kurve an eine gerade Straße oder an eine andere Kurve anschließt, läuft die Mittellinie jetzt ohne Lücke im gleichen Takt weiter. Auch im Kreisverkehr läuft sie rundum.
- Die heutige Stadt hat keine Kurven und keinen Kreisverkehr und sieht deshalb aus wie bisher.
- Am Spiel, an deinem Spielstand und an deinem Lernstand ändert sich nichts.

## A 0.44.0
Die Stadt im Spiel sieht genauso aus wie bisher. Diese Version bereitet das Spiel auf Straßen mit Kurven und auf Flüsse mit engeren oder weiteren Bögen vor, die mit dem Stadtbau-Werkzeug gebaut werden.

- Eine neue Stadt kann jetzt Straßen haben, die in einem runden Bogen abbiegen: um 90 Grad oder um 45 Grad, dazu eine S-Kurve. Straße und Gehweg laufen ohne Lücke durch den Bogen, auch dort, wo die Kurve an eine gerade Straße anschließt.
- Die Mittellinie folgt der Kurve, und deine Figur kann durch die Kurve gehen.
- Ein Fluss kann an jeder Biegung einen eigenen Bogen haben, enger oder weiter als bisher.
- Die heutige Stadt hat keine Kurven und sieht deshalb aus wie bisher.
- Am Spiel, an deinem Spielstand und an deinem Lernstand ändert sich nichts.

## A 0.43.6
Die Häuser im Spiel sehen jetzt sauberer aus: Viele Wände zeigten bisher schräge Flecken in Form eines X, weil jede Fläche nur eine einzige Farbe bekam. Jetzt zeigen die Wände den sanften Farbverlauf, den die Grafik eigentlich hat.

- Betroffen waren vor allem das Kaufhaus, die Bitweiche, die Bahnhöfe, der Gewerbehof, die Filiale, das Möbelhaus, der Elektromarkt, die Betriebswerkstatt und die Wohnung von außen. Dort sind die Flecken weg.
- Auch Autos, Züge, Bäume, Laternen und die Fest-Deko zeigen jetzt ihren Farbverlauf.
- Häuser ohne Farbverlauf (zum Beispiel die Wohnhäuser am Stadtrand) sehen genauso aus wie bisher.
- Nachts leuchten dieselben Fenster und Laternen wie vorher, Schnee und die Farben der Jahreszeiten bleiben, wie sie waren.
- Am Spiel, an deinem Spielstand und an deinem Lernstand ändert sich nichts.

## A 0.43.5
Die Stadt im Spiel sieht genauso aus wie bisher. Diese Version bereitet das Spiel auf eigene Gebäude vor, die im Stadtbau-Werkzeug aus einzelnen Wänden, Dächern und Fenstern gebaut werden.

- Ein solches Gebäude wird aus seinen Teilen zu einem Haus zusammengesetzt, mit derselben Grafik, demselben Licht und denselben leuchtenden Fenstern wie die Häuser der Stadt.
- Die heutige Stadt hat keine eigenen Gebäude und sieht deshalb aus wie bisher.
- Am Spiel, an deinem Spielstand und an deinem Lernstand ändert sich nichts.

## A 0.43.4
Die Stadt im Spiel sieht genauso aus wie bisher. Diese Version bereitet das Spiel auf Teiche und Stege vor, die mit dem Stadtbau-Werkzeug gebaut werden.

- Eine neue Stadt kann jetzt Teiche mit einem schmalen Ufer und Holzstege haben. Deine Figur geht nicht ins Wasser und nicht aufs Ufer, auf einem Steg kann sie gehen.
- Eine neue Stadt kann festlegen, dass ihr Wasser im Winter zufriert. Dann ist es im Winter hellblau wie Eis.
- Die heutige Stadt hat keine Teiche und kein Eis und sieht deshalb aus wie bisher. Der Fluss bleibt, wie er ist.
- Am Spiel, an deinem Spielstand und an deinem Lernstand ändert sich nichts.

## A 0.43.3
Diese Version bringt nichts Neues zum Sehen. Die Lernplattform teilt sich die Kamera der Stadt mit dem Stadtbau-Werkzeug, und dort lässt sich die Kamera jetzt steiler oder flacher kippen.

- Im Spiel schaut die Kamera genauso schräg auf die Stadt wie bisher; kippen kannst du sie dort nicht.
- Am Spiel, an deinem Spielstand und an deinem Lernstand ändert sich nichts.

## A 0.43.2
Diese Version bringt nichts Neues zum Sehen. Die Lernplattform teilt sich das Update am Handy jetzt mit dem Stadtbau-Werkzeug, damit sich auch das Werkzeug am Tablet selbst aktualisieren kann.

- Das Update am Handy läuft genauso wie bisher: die App lädt die neue Version selbst, prüft sie und installiert sie.
- Die Lernplattform bekommt dabei nie eine Fassung des Stadtbau-Werkzeugs angeboten, und das Werkzeug nie eine Fassung der Lernplattform.
- Am Spiel, an deinem Spielstand und an deinem Lernstand ändert sich nichts.

## A 0.43.1
Die Stadt im Spiel sieht genauso aus wie bisher. Diese Version bereitet das Spiel auf neue Städte vor, die mit dem Stadtbau-Werkzeug gebaut werden.

- Eine neue Stadt kann jetzt festlegen, dass sie ganz frei ist: ohne Gras, Büsche und Steine am Straßenrand und auf freien Flächen. Parks behalten ihre Bäume und Büsche.
- Die heutige Stadt hat diese Angabe nicht und behält ihr Grün wie bisher.
- Am Spiel, an deinem Spielstand und an deinem Lernstand ändert sich nichts.

## A 0.43.0
Das Spiel kann jetzt alles zeigen, was mit dem Stadtbau-Werkzeug gebaut wird. Die Stadt selbst sieht in dieser Version noch genauso aus wie bisher; die neuen Teile erscheinen erst, wenn eine neue, gebaute Fassung der Stadt eingebaut wird.

- Neu können Straßen einen Gehweg haben. Er wird neben der Fahrbahn gezeichnet, und deine Figur kann darauf gehen.
- Neu können Stücke aus dem großen Vorrat an freien Grafiken in der Stadt und in den Häusern stehen, zum Beispiel Autos, Stühle oder Pflanzen. Sie versperren den Weg wie jedes andere Möbel.
- Effekte wie ein leuchtender Stern sind nur Aussehen: sie leuchten nachts und versperren nichts.
- Bevor das Spiel eine neue Fassung der Stadt zeigt, prüft es, ob jedes Stück darin mitgeliefert ist. Fehlt eines, zeigt es die Stadt nicht halb, sondern meldet den Fehler.
- Am Spiel, an deinem Spielstand und an deinem Lernstand ändert sich nichts.

## A 0.42.2
Diese Version bringt nichts Neues zum Sehen. Die Lernplattform teilt sich einige Prüfregeln mit dem Stadtbau-Werkzeug, und diese Regeln sind für die neue Fassung des Werkzeugs erweitert worden.

- Neu sind Prüfregeln für die Stadt draußen, zum Beispiel für Straßen, Laternen und Gehwege. Das Spiel nutzt sie nicht; es zeigt die Stadt genauso wie bisher.
- Am Spiel, an deinem Spielstand und an deinem Lernstand ändert sich nichts.

## A 0.42.1
Neben der Lernplattform gibt es jetzt ein eigenes Programm, das Stadtbau-Werkzeug. Damit die beiden sich nicht in die Quere kommen, sucht die Lernplattform bei „Nach Updates suchen“ nur noch nach neuen Fassungen der Lernplattform.

- Erscheint eine neue Fassung des Stadtbau-Werkzeugs, bietet die Lernplattform sie dir nie als Update an, weder am PC noch am Handy.
- Am Spiel, an deinem Spielstand und an deinem Lernstand ändert sich nichts.

## A 0.42.0
Im Spiel sieht die Stadt genauso aus wie bisher. Im Hintergrund liest das Spiel sie jetzt aus einer eigenen Stadt-Datei. Das ist die Vorbereitung für das Stadtbau-Werkzeug, mit dem Städte, Häuser und Innenräume künftig ohne Programmieren gebaut werden.

- Die heutige Stadt ist als erste Fassung dieser Datei festgehalten und geschützt. Spätere Änderungen kommen als neue Fassung dazu.
- Am Spiel, an deinem Spielstand und an deinem Lernstand ändert sich nichts.

## A 0.41.1
Am Handy und am Tablet bleibt das Vollbild jetzt auch nach einem Neustart an.

- Hast du in den Optionen „Vollbild“ eingeschaltet, blendet die App die Leisten von Android oben und unten beim nächsten Start wieder aus. Bisher kamen sie nach dem Start zurück, und erst Aus- und wieder Einschalten in den Optionen half.
- Das gilt auch, wenn du die App kurz verlässt und wieder öffnest.

## A 0.41.0
Im Spiel findest du die Menüs jetzt dort, wo sie hingehören: am PC zu Hause, am Bücherregal, am Schreibtisch im Büro, in der Bank und auf dem Amt. Neu ist der Online-Shop am PC zu Hause; bestellte Möbel stehen nach der Lieferzeit als Paket vor deiner Haustür.

- Stellst du den „Schreibtisch mit PC“ in deiner Wohnung auf, erscheint daneben „PC benutzen“. Der PC hat drei Reiter: Online-Shop, Kredite und Gezahltes.
- Im Online-Shop gibt es alle Möbel aus dem Möbelhaus und dem Elektromarkt zum gleichen Preis wie im Laden. Du bezahlst sofort. Kleine Möbel kommen am nächsten Arbeitstag, mittelgroße nach zwei und große nach drei Arbeitstagen.
- Ist eine Bestellung angekommen, steht ein Karton vor deiner Haustür, bei mehreren Paketen ein Stapel. An der Wohnungstür erscheint „Paket mitnehmen“; danach liegen die Möbel in deinem Karton und du stellst sie wie gewohnt beim Einrichten auf.
- Unter „Kredite“ am PC siehst du deine laufenden Kredite. Neue Kredite aufnehmen und ablösen geht nur am Schalter der Bank. Unter „Gezahltes“ siehst du deinen Kontostand, Einnahmen und Ausgaben, mit Firma auch die Umsatzsteuer.
- „Meine Reise“ öffnest du am Bücherregal in deiner Wohnung. Deine Firma führst du am Schreibtisch in deinem Büro („Firma öffnen“), gegründet wird sie auf dem Amt. Feierabend machst du an der Eingangstür im Büro oder zu Hause im Bett.
- Die Knöpfe dafür sind aus der Übersicht verschwunden. Unter deinem Namen steht dort jetzt, wo du was findest. Fehlt dir noch der PC oder das Regal, sagt dir ein Hinweis, wo du es kaufen kannst.
- Ohne 3D-Ansicht stehen dieselben Knöpfe unter der Ortsliste, sobald du in deiner Wohnung oder in deinem Büro bist.
- Der begehbare Kleiderschrank sieht jetzt auch so aus: mit offenen Regalen, Kleiderstangen und Kleidung darin.

## A 0.40.0
Im Spiel bestimmst du das Aussehen deiner Figur jetzt einmal beim Anlegen. Danach änderst du Name und Aussehen am Kleiderschrank in deiner Wohnung, und neue Kleidung braucht Platz im Schrank.

- Beim Anlegen eines neuen Spielstands wählst du Name und Aussehen wie bisher. Ein Hinweis erklärt, dass du die Figur später nur noch über einen gekauften Kleiderschrank ändern kannst und Frisur, Haarfarbe und Hautton in einer anderen Stadt beim Friseur.
- Den Knopf „Figur bearbeiten“ in der Übersicht gibt es nicht mehr. Unter dem Namen steht, wo du Name und Aussehen jetzt änderst.
- Im Möbelhaus gibt es vier Kleiderschränke: klein für 100 € mit 8 Plätzen, mittel für 400 € mit 16 Plätzen, groß für 600 € mit 28 Plätzen und den begehbaren Kleiderschrank für 1.000 € mit unbegrenzt Platz. Jedes gekaufte Kleidungsstück belegt einen Platz. Hast du mehrere Schränke, zählt der größte, auch wenn er noch im Karton liegt.
- Steht der Schrank in deiner Wohnung, erscheint daneben „Kleiderschrank öffnen“. Dort änderst du deinen Namen, Oberteil, Accessoire, die Farbe deines Kreises und ziehst gekaufte Kleidung an oder ab. Hautton, Frisur und Haarfarbe sind dort gesperrt.
- Im Kaufhaus kaufst du neue Kleidung nur mit Kleiderschrank und freiem Platz; sonst sagt ein Hinweis, was fehlt. Was du schon hast, bleibt dir immer und steht dort als „Im Schrank“.
- Beim Einrichten der Wohnung kannst du jedes gekaufte Möbelstück zum halben Preis zurückverkaufen („Zurückverkaufen“, mit Rückfrage). Die Matratze vom Anfang gehört nicht dazu.
- Der bisherige Kleiderschrank für 340 € wird nicht mehr verkauft. Wer ihn hat, behält ihn; er zählt wie der mittlere mit 16 Plätzen und bringt beim Zurückverkaufen 170 €.
- Vorhandene Spielstände behalten Name, Aussehen und alle Kleidung. Beim ersten Öffnen nach dem Update erklärt ein Fenster einmal die neue Regel.

## A 0.39.0
Am Handy und am Tablet aktualisiert sich die App jetzt selbst, wie am PC: ein Tipp auf „Jetzt aktualisieren“ genügt, der Umweg über den Browser fällt weg.

- Gibt es eine neue Version, zeigt das Update-Fenster am Handy den Knopf „Jetzt aktualisieren“ und die ungefähre Größe des Downloads. Die App lädt die neue Version selbst, prüft sie und gibt sie zur Installation an Android weiter. Dein Lernstand bleibt erhalten, vorher legt die App wie am PC eine Sicherheitskopie an.
- Beim ersten Update fragt die App einmal nach der Erlaubnis „Unbekannte Apps installieren“. Ein Tipp auf „Zur Einstellung“ öffnet die passende Einstellung; danach geht das Update von allein weiter. Ohne Erlaubnis bleibt alles, wie es ist, und die neue Version gibt es weiter über „Zur Download-Seite“.
- Bist du nicht im WLAN, weist das Fenster darauf hin, dass das Update über mobile Daten lädt, und nennt die Größe. Du entscheidest selbst, ob du jetzt oder später aktualisierst.
- Vor der Installation prüft die App die geladene Datei: Prüfsumme aus zwei Quellen, Name der App, Signatur des Herausgebers und dass die Version neuer ist. Passt etwas nicht, wird die Datei gelöscht und nichts installiert.
- Android schließt die App während der Installation kurz. Das Fenster sagt das vorher; öffne die App danach einfach wieder. Beim nächsten Start steht im Update-Protokoll, ob das Update angekommen ist.
- Klappt die Installation nicht (zu wenig Speicher, abgebrochen, von Android gesperrt), nennt ein Fenster den Grund und bietet „Zur Download-Seite“ an. Dein Lernstand bleibt dabei unverändert.
- Die Hilfe unter „Update“ beschreibt den neuen Ablauf am Handy, auch was eine Warnung von Play Protect bedeutet.

## A 0.38.0
Die Seitenleiste am PC und die Optionen sind aufgeräumt: Alles steht zugeklappt unter seiner Überschrift und klappt erst auf, wenn du darauf klickst.

- Die Seitenleiste ist jetzt gegliedert wie die Leiste unten am Handy: Start, Lernen, Rechner, Spiel, Fortschritt, Optionen. Darunter stehen wie bisher Hilfe und Programm beenden. Das gilt am PC und am Tablet im Querformat.
- Unter „Lernen“ stehen Karteikarten (mit den Fachbereichen), Prüfungstrainer, AP1-Szenarien, AP2-Szenarien, Testprojekt, Abschlussprojekt und Notizblock. Ein Klick auf „Lernen“ klappt die Liste auf und zeigt die Übersicht mit allen Lernbereichen. „Start“ öffnet das Dashboard.
- Beim Programmstart ist alles zugeklappt. Es ist immer nur eine Gruppe offen: Öffnest du eine andere, klappt die offene zu. Wechselst du auf eine Seite ohne Gruppe (zum Beispiel den Rechner), klappt alles zu. Kommst du über die Suche oder eine Kachel des Dashboards auf eine Seite, öffnet sich ihre Gruppe von selbst.
- Optionen (PC, Tablet und Handy): Die Gruppen Lernen, Aussehen, Spiel, Daten und Programm sind beim Öffnen zugeklappt. Unter jedem Gruppennamen steht, welche Bereiche darin sind. Auch hier ist immer nur eine Gruppe offen. Die Bereiche darin und ihre Einstellungen sind unverändert.

## A 0.37.0
Nach dem Test auf allen Geräten: Das Update am Mac klappt jetzt auch im Ordner „Programme“ für alle Benutzer, am PC lässt sich der Bildschirm für das Vollbild wählen, und am Handy gibt es „Programm beenden“.

- Mac: Lag das Programm im Ordner „Programme“ für alle Benutzer, scheiterte das Update im Programm still, und die alte Version startete wieder. Jetzt fragt macOS in diesem Fall nach dem Passwort eines Administrators; vorher erklärt ein Hinweis im Update-Fenster, warum. Ohne Passwort bleibt die bisherige Version.
- Mac: Das Installationspaket installiert nur noch für den eigenen Benutzer (in „Benutzer“ → „Programme“). Dort klappt das Update ohne Passwort. Eine schon vorhandene Version im Ordner „Programme“ für alle Benutzer kann sich ab dieser Version selbst aktualisieren; ältere Versionen dort bitte einmal neu installieren.
- Mac: Die Diagnose meldete Hänger, während das Programm verdeckt im Hintergrund lag. macOS bremst dann die Zeitgeber eines Programms, das war kein echter Hänger. Solche Fälle stehen jetzt nur noch mit dem Zusatz „Programm verdeckt“ in „haenger.log“ und nicht mehr im Fehlerprotokoll. Hängt das Programm, während es zu sehen ist, wird das wie bisher gemeldet.
- PC: In „Optionen“ → „Vollbild“ gibt es bei mehr als einem Bildschirm die Auswahl „Bildschirm für Vollbild“. Vorgabe ist wie bisher der Bildschirm, auf dem das Fenster liegt. Wählst du einen festen Bildschirm, geht das Vollbild immer dorthin; ist er nicht angeschlossen, bleibt es beim Bildschirm des Fensters.
- Handy und Tablet: „Programm beenden“ gibt es jetzt auch hier, auch im Vollbild. Am Handy (und am Tablet im Hochformat) beendet das X oben rechts neben der Lupe das Programm; dieselbe Möglichkeit steht in „Optionen“ → „Programm beenden“. Am Tablet im Querformat steht der Knopf unten in der Seitenleiste wie am PC. Vorher werden alle Eingaben gespeichert und, wenn eingerichtet, ein letzter Abgleich gemacht.

## A 0.36.0
Einen Problembericht kannst du jetzt mit einem Knopfdruck direkt an den Herausgeber der Lernplattform schicken.

- Unter „Optionen“ → „Diagnose und Werkzeuge“ → „Problem melden“ gibt es den neuen Knopf „Bericht senden“, am PC und am Handy. Gesendet wird nur, wenn du ihn drückst, und erst nach einer Rückfrage. Nie sendet das Programm von allein.
- Gesendet wird genau der Bericht, den du dort siehst. Er enthält keine Passwörter, keine Zugangsschlüssel, nicht deinen Benutzernamen in Pfaden und nicht deinen Lernstand. Er wird in einem nicht öffentlichen Speicher abgelegt.
- In der Rückfrage kannst du in das Feld „Was ist passiert? (freiwillig)“ kurz beschreiben, was du gemacht hast (höchstens 2000 Zeichen). Dein Text steht dann über dem Bericht. Schreibe keine Passwörter oder Namen hinein.
- Nach dem Senden siehst du den Namen der abgelegten Datei. Klappt das Senden nicht (zum Beispiel ohne Internet), sagt dir ein Fenster warum; der Bericht lässt sich dann wie bisher als Datei speichern oder kopieren.

## A 0.35.0
Auf dem Mac gibt es jetzt das Update im Programm, und das Spiel zeigt die Stadt dort von allein in 3D.

- Mac: Unter „Optionen“ → „Updates“ sucht das Programm jetzt auch auf dem Mac nach einer neuen Version und spielt sie mit „Jetzt aktualisieren“ ein, wie unter Windows und Linux. Vorher legt es eine Kopie deines Lernstands im Datenordner an (Ordner „sicherungen“, Name beginnt mit „vor_update_“). Macs mit Apple-Chip und Macs mit Intel-Prozessor bekommen jeweils ihr eigenes Paket.
- Mac: Bisher meldete die Suche „Du hast die neueste Version“, obwohl es eine neuere gab. Findet das Programm auf dem Mac kein Paket zum Einspielen, schaut es jetzt zusätzlich auf der Release-Seite nach und bietet dort die neue Version zum Herunterladen an.
- Mac: Das Spiel zeigt die Stadt jetzt ohne zusätzliche Einstellung in 3D. Kann der Mac keine 3D-Grafik zeigen, erscheinen wie bisher ein Hinweis und die Liste der Orte.
- Interne Prüfungen des Programms installieren das fertige Mac-Paket jetzt auf Macs mit Apple-Chip und mit Intel-Prozessor, starten es und spielen ein Update ein; an der Bedienung ändert sich dadurch nichts.

## A 0.34.0
Das Programm schreibt jetzt ein paar Ladezeiten selbst auf, damit du sie bei einem Problem mitschicken kannst.

- Bei jedem Programmstart merkt sich das Programm einmal, wie lange diese Schritte gedauert haben: Inhalte laden, erste Karte bei den Karteikarten, Fachrichtung wechseln und Spiel betreten (bis die Stadt zu sehen ist). Die Werte stehen in der Datei „messpunkte.log“ im Datenordner und im Bericht unter „Optionen“ → „Diagnose und Werkzeuge“ → „Problem melden“.
- In der Datei stehen nur Datum und Uhrzeit, die Programmversion, der Name des Schritts und die Dauer in Millisekunden, bei der Fachrichtung nur ihr Kürzel. Lerninhalte, Antworten oder dein Lernstand kommen nie hinein. Die Datei bleibt klein: Ältere Zeilen fallen weg. Es wird nichts gesendet.
- Interne Prüfungen des Programms prüfen das Aussehen jetzt auch in der vollen Fenstergröße am PC und unter Windows mit einer Bildschirm-Skalierung von 150 %; an der Bedienung ändert sich dadurch nichts.
- Unter Windows mit 150 % Skalierung, großer Schrift und schmalem Fenster wurde auf der Startseite der Untertitel „bearbeitete Grundlagenaufgaben“ neben „AP1 Prüfungsthemen“ mitten im Wort getrennt. Jetzt steht er in diesem Fall unter der Überschrift.

## A 0.33.0
Das Programm lässt sich jetzt besser mit einem Vorleseprogramm (Screenreader wie NVDA am PC oder TalkBack am Handy) und mit der Tastatur bedienen.

- Jede Schaltfläche, jedes Eingabefeld und jede Auswahlliste hat jetzt einen Namen, den ein Vorleseprogramm ansagt. Bisher las es bei manchen Auswahllisten und Feldern nichts und bei den aufklappbaren Abschnitten (zum Beispiel in der Hilfe und im Fortschritt) einen technischen Namen vor.
- Meldungen werden vorgelesen: kurze Hinweise unten am Rand, Fenster mit Titel und Text, das Ergebnis eines Rechners sowie die Rückmeldung nach einer Antwort bei Karteikarten, im Prüfungstrainer und im Rechen-Trainer.
- Im Spiel lesen Vorleseprogramme Menüs, Karten und Fenster vor und können die antippbaren Karten auslösen; die Stadt in 3D selbst wird nicht vorgelesen.
- Wer mit der Tastatur arbeitet, sieht jetzt einen deutlichen, runden Rahmen in der Textfarbe um das gewählte Element; er erscheint nur bei Bedienung mit der Tastatur, nicht beim Klicken oder Tippen. Ist ein Fenster offen, bleibt die Tab-Taste in diesem Fenster.
- Interne Prüfungen des Programms prüfen jetzt auf allen Seiten, dass jedes bedienbare Element einen Namen hat und mit der Tab-Taste erreichbar ist; an der Bedienung ändert sich dadurch nichts.

## A 0.32.11
Für Macs mit Intel-Prozessor gibt es jetzt ein eigenes Installationspaket.

- Neben dem Paket für Macs mit Apple-Chip (M1 bis M4) liegt auf der Release-Seite jetzt auch ein Paket für Macs mit Intel-Prozessor (macOS 14 oder neuer). Der Dateiname endet auf „osx-x64.pkg“, das Paket für Apple-Chips weiter auf „osx-arm64.pkg“.
- Beide Mac-Pakete sind nicht signiert: Beim ersten Öffnen unter „Systemeinstellungen“ → „Datenschutz & Sicherheit“ auf „Dennoch öffnen“ klicken. Das Update im Programm gibt es auf macOS noch nicht.
- Im Dashboard wird der Name eines Prüfungsthemas (zum Beispiel „Netzwerkdesign“) bei großer Schrift am PC nicht mehr mitten im Wort getrennt. Passt das Wort nicht in seine Spalte, wird nur dieser Name etwas kleiner geschrieben.
- Die Liste der Fremdbestandteile („Lizenzen“ in den Optionen) nennt jetzt auch die Teile des Intel-Pakets.

## A 0.32.10
Eingabefelder bleiben bei großer Schrift am Handy jetzt immer in ihrer Karte und sind dadurch auch im dunklen Modus klar umrandet zu sehen.

- Im Rechen-Trainer ragten die Felder für die Antwort (zum Beispiel Stunden, Minuten und Sekunden) bei der Schrift „Extra groß“ und „Maximal“ am Handy links und rechts über die Karte hinaus; ihr Rahmen war dadurch nur oben und unten zu sehen, und im dunklen Modus wirkten sie blass. Jetzt passen sie sich der Breite der Karte an und haben rundum einen Rahmen.
- Dasselbe gilt für das Feld „Dein Name“ unter „Optionen“ → „Rundgang und Hilfe“ und für das Feld einer weiteren Phase im Zeitplan des Abschlussprojekts.
- Im Spiel liegt die Bildlaufleiste der Ortsliste und des Hinweistexts unten (auch beim Einrichten der Wohnung) jetzt neben dem Text und verdeckt die letzten Buchstaben nicht mehr.
- Interne Prüfungen des Programms prüfen jetzt auf allen Seiten, dass nichts unter der Bildlaufleiste liegt und kein Eingabefeld aus seiner Karte ragt; an der Bedienung ändert sich dadurch nichts.

## A 0.32.9
Spielst du die Stadt auf zwei Geräten, zeigt die Uhr nach dem Abgleich jetzt in Sonderfällen die richtige Zeit, und ein seltener Speicherfehler im Spiel wird noch sicherer abgefangen.

- Hast du am selben Spieltag auf PC und Handy ohne Abgleich gespielt und standen beide Figuren am selben Ort, lief die Uhr der Stadt nach dem Abgleich manchmal zu weit vor. Jetzt rechnet jeder Schritt ab dem Stand des Geräts, auf dem er gemacht wurde. Gehst du nach dem Abgleich von dem gezeigten Stand des anderen Geräts aus weiter, merkt sich das Spiel diesen Stand, damit beide Geräte dieselbe Uhrzeit zeigen.
- Haben zwei Geräte genau in derselben Sekunde einen Schritt in der Stadt gemacht, ordnet das Spiel jeden Schritt jetzt dem richtigen Gerät zu. Bisher konnten die Minuten beider Schritte zusammengezählt werden.
- Zwei Geräte gleicher Art (zum Beispiel zwei PCs) gelten für die Uhr der Stadt weiterhin als ein Gerät, weil das Programm nur „PC“ oder „Handy“ speichert. Spielst du auf zwei PCs am selben Tag ohne Abgleich, kann die Uhr dort weiter vorlaufen.
- Konnte ein Spielschritt einmal nicht gespeichert werden, nimmt das Spiel bis zum Neuladen des Spielstands sicher keine weiteren Schritte dieses Spielstands mehr an, die auf dem fehlenden aufbauen.
- Interne Prüfungen des Programms laufen zuverlässiger; an der Bedienung ändert sich dadurch nichts.

## A 0.32.8
Die Rechner brechen Zahlen und Rechenwege am Handy jetzt sauberer um: eine Einheit bleibt bei ihrer Zahl, sehr lange Zahlen bleiben ganz, und Rechenzeichen stehen nicht mehr allein am Zeilenende.

- Im Aufgabentext des Rechen-Trainers bleibt eine Einheit immer bei ihrer Zahl, zum Beispiel „50 %“, „994 MB“ oder „16 Mbit/s“. Bisher konnte am Handy die Zahl am Ende einer Zeile stehen und das Prozentzeichen oder die Einheit erst in der nächsten.
- Sehr lange Zahlen in den Ergebnissen und Rechenwegen (zum Beispiel die Dauer einer riesigen Datei bei sehr langsamer Leitung) werden nicht mehr mitten in der Zahl getrennt. Passt die Zahl nicht in die Breite, kannst du den Kasten seitlich wischen, und darunter steht „→ wischen“.
- In den Rechenwegen (zum Beispiel der Verkaufskalkulation) steht ein Betrag immer mit seinem „€“ zusammen, Rechenzeichen wie „x“, „/“ oder „+“ rücken mit in die nächste Zeile, eine kurze Klammer wie „(im Hundert)“ bleibt zusammen, und ein Erklärsatz über zwei Zeilen wird bei großer Schrift als ein Satz umbrochen. Die Texte und Ergebnisse selbst sind unverändert.
- Lässt sich ein Ergebnis- oder Rechenweg-Kasten seitlich wischen, liegt die Bildlaufleiste jetzt unter der letzten Zeile und verdeckt sie nicht mehr.

## A 0.32.7
Breite Tabellen lassen sich am Handy seitlich wischen, lange Hinweisfenster beginnen oben, und im Rundgang liegt die Bildlaufleiste nicht mehr über den Seitenpunkten.

- Tabellen in Aufgaben und Musterlösungen (zum Beispiel Nutzwertanalysen oder Regelwerke) brechen jetzt nie mehr um, auch nicht am Handy oder bei großer Schrift. Ist eine Tabelle breiter als der Bildschirm, kannst du sie seitlich wischen, und darunter steht „→ wischen“ wie bei den Ergebnissen der Rechner.
- Ein Hinweisfenster mit langem Text (zum Beispiel nach der Wahl der Fachrichtung bei großer Schrift am Handy) beginnt jetzt oben bei der Überschrift. Bisher stand es gleich am Ende des Textes, und die Überschrift war nicht zu sehen.
- Im Rundgang liegt die Bildlaufleiste bei großer Schrift nicht mehr über dem letzten der fünf Seitenpunkte.

## A 0.32.6
Das Dashboard zeigt bei Anwendungsentwicklung, Daten- und Prozessanalyse und Digitaler Vernetzung nur noch deine Fachrichtung, alte Klausur-Einträge werden berichtigt, und eine Frage zu Entwurfsmustern ist neu gefasst.

- Hast du Anwendungsentwicklung, Daten- und Prozessanalyse oder Digitale Vernetzung gewählt, zählen auf dem Dashboard die Erfolgsquote, der Lernverlauf und die Antworten je Fachbereich jetzt nur die Karten, Fragen, Szenarien und Testprojekte deiner Fachrichtung. Bisher flossen dort auch Antworten aus anderen Fachrichtungen ein. Bei Systemintegration bleibt alles wie bisher.
- Vor Version A 0.32.0 hat der Abschluss einer Klausur in Anwendungsentwicklung, Daten- und Prozessanalyse oder Digitaler Vernetzung die Aufgaben beim falschen Szenario eingetragen (bei einem Szenario der Systemintegration). Beim ersten Start nach diesem Update berichtigt das Programm solche Einträge einmal von selbst. Vorher legt es eine Kopie deines Lernstands im Ordner „sicherungen“ an (Name beginnt mit „vor_bereinigung_“). Ohne Kopie ändert es nichts. Andere Einträge bleiben unverändert.
- Im Prüfungstrainer (Anwendungsentwicklung) ist die Frage zum Importprogramm mit verschiedenen Lesern neu gefasst: Sie beschreibt jetzt wirklich eine Fabrikmethode. Die alte Fassung wird nicht mehr gestellt.
- Die Hilfe zu Sicherung und Abgleich sagt jetzt richtig, dass als Gerät nur „PC“ oder „Handy“ gespeichert wird.

## A 0.32.5
Tabellen in Aufgaben stehen jetzt sauber untereinander, der Kalender zählt den Rechen-Trainer mit, und der Abgleich nennt deinen Rechner nicht mehr beim Namen.

- Tabellen in Aufgaben und Musterlösungen (zum Beispiel Nutzwertanalysen oder Regelwerke) werden jetzt in einer Schrift mit fester Zeichenbreite gezeigt. Dadurch stehen die Spalten genau untereinander. Der Text selbst ist unverändert.
- Der Kalender „Lerntage“ auf dem Dashboard markiert jetzt auch Tage, an denen du nur im Rechen-Trainer geübt hast. Die Lernserie hat diese Tage schon bisher gezählt.
- Beim Abgleich zwischen PC und Handy und in einer Sicherungsdatei steht als Gerät jetzt nur noch „PC“ oder „Handy“. Der Name deines Rechners, der oft ein Personenname ist, wird nicht mehr verwendet.
- Linux: Die Verknüpfung im Anwendungsmenü startet jetzt auch dann, wenn das Programm in einem Ordner liegt, dessen Name ein „%“ oder einen umgekehrten Schrägstrich enthält.
- Eine Erklärung im Prüfungstrainer (Fachrichtung Digitale Vernetzung, geschirmte Kabel) ist genauer formuliert: Der Schirm wird im Schrank an der Potenzialausgleichsschiene aufgelegt.

## A 0.32.4
Sicherungen enthalten nie mehr ein falsches Tagesziel, und beim Einspielen einer Sicherung ohne Tagesziel bleibt dein eigenes erhalten.

- „Sicherung erstellen“ in den Optionen liest das Tagesziel jetzt jedes Mal frisch aus deinen Einstellungen. War die Einstellungsdatei nicht lesbar (zum Beispiel weil ein anderes Programm sie gesperrt hielt), kam bisher das voreingestellte Tagesziel in die Sicherung. Jetzt steht in diesem Fall gar kein Tagesziel darin, nur der Lernstand.
- Spielst du mit „Alles ersetzen“ eine Sicherung ein, die kein Tagesziel enthält (das kann nur bei einer gesperrten Einstellungsdatei entstehen), bleibt dein jetziges Tagesziel unverändert. Bisher wurde es auf die Vorgaben zurückgesetzt. Sicherungen mit Tagesziel spielen es wie bisher mit ein.
- Sonst ändert sich nichts.

## A 0.32.3
Die Sicherheitskopie, die vor „Alles ersetzen“ angelegt wird, enthält kein falsches Tagesziel mehr.

- Vor „Alles ersetzen“ legt das Programm den bisherigen Lernstand als Sicherheitskopie im Ordner „sicherungen“ ab. War die Datei mit den Einstellungen in diesem Moment nicht lesbar (zum Beispiel weil ein anderes Programm sie gesperrt hielt), stand in der Kopie bisher das voreingestellte Tagesziel statt deines eigenen. Jetzt enthält die Kopie in diesem Fall gar kein Tagesziel, nur den Lernstand. Ist die Datei lesbar, steht wie bisher dein echtes Tagesziel in der Kopie.
- Der Lernstand in der Kopie war schon vorher immer richtig. Sonst ändert sich nichts.

## A 0.32.2
Im Lernspiel verhalten sich einige seltene Eingaben und sehr große Zahlen jetzt genau wie in der bisherigen Python-Fassung.

- Netzwerk-Formulare im Spiel: Wird beim Präfix eine hochgestellte oder eingekreiste Ziffer eingegeben (zum Beispiel „²“), wird die Eingabe wie in der Python-Fassung nicht ausgewertet; der Auftrag bleibt offen. Ziffern aus anderen Schriften werden weiter gelesen.
- Namen, die im Spiel mit großem Anfangsbuchstaben gezeigt werden, schreiben ein „ß“ am Anfang jetzt als „Ss“ und behandeln auch andere Sonderzeichen wie die Python-Fassung.
- Rechnungen mit Spielgeld und Spielzählern laufen bei unvorstellbar großen Zahlen (über neun Trillionen) nicht mehr still in falsche Werte über, sondern brechen mit einem Eintrag im Fehlerprotokoll ab. Im normalen Spiel werden solche Zahlen nie erreicht.
- Am Lernteil ändert sich nichts.

## A 0.32.1
Kleine Fehler sind behoben: Riesige Eingaben im Rechen-Trainer werden nicht mehr als falsch gezählt, und das Programm bereitet beim Start schneller vor.

- Rechen-Trainer: Eine Zahl mit mehr als 4 300 Ziffern wird nicht mehr als falsche Antwort gespeichert. Die Aufgabe bleibt offen, und nichts wird gezählt, genau wie in der bisherigen Python-Fassung.
- Beim Start wird die Zuordnung der Lerninhalte zum Ausbildungsrahmenplan jetzt auf mehrere Prozessorkerne verteilt. Diese Vorbereitung im Hintergrund ist dadurch spürbar schneller fertig, das Ergebnis bleibt genau gleich.
- Griechische Wörter in Lerninhalten werden bei der Prüfung von Freitext-Antworten jetzt genau wie in der Python-Fassung kleingeschrieben (Schluss-Sigma). In den deutschen Lerninhalten ändert sich dadurch nichts.

## A 0.32.0
Die Erinnerung ans Tagesziel ist da, Spielstand und Bestenliste lassen sich in den Optionen löschen, und einige Anzeigen für Anwendungsentwicklung, Daten- und Prozessanalyse und Digitale Vernetzung sind richtiggestellt.

- In den „Optionen“ unter „Tagesziel“ gibt es jetzt den Schalter „An das Tagesziel erinnern“ und das Feld „Erinnerung um“ (Vorgabe 18:00 Uhr). Ist das Tagesziel ab dieser Uhrzeit noch nicht erreicht, erscheint einmal am Tag ein Hinweis, wie viele Aufgaben noch fehlen. Am PC wird alle 5 Minuten nachgesehen, solange das Programm geöffnet ist, am Handy beim Öffnen und beim Zurückholen der App.
- In den „Optionen“ unter „Löschen und zurücksetzen“ lassen sich jetzt der Spielstand des aktiven Platzes zurücksetzen und die Bestenliste des Spiels löschen. Beides fragt vorher nach. Beim Zurücksetzen bleiben die anderen Plätze, die Bestenliste und der Lernfortschritt erhalten.
- Im „Fortschritt“ steht eine abgeschlossene Klausur aus Anwendungsentwicklung, Daten- und Prozessanalyse oder Digitaler Vernetzung jetzt mit ihrem Namen da (zum Beispiel „AP2 · Planen eines Softwareproduktes“) statt mit einem internen Kürzel.
- Im „Notizblock“ tragen Szenarien und Testprojekte jetzt dieselbe Nummer wie in ihrer Liste.
- Wer eine Klausur dieser drei Fachrichtungen abgeschlossen hat, sieht das Ergebnis der einzelnen Aufgaben jetzt beim richtigen Szenario. Bisher landete es bei einem Szenario der Systemintegration. Was bisher so gespeichert wurde, bleibt unverändert stehen.
- Für Systemintegration ändert sich an den Lerninhalten und Anzeigen nichts.

## A 0.31.1
Die Testprojekte der Fachrichtung Daten- und Prozessanalyse nennen jetzt den richtigen Projektumfang.

- In allen 50 Testprojekten für Daten- und Prozessanalyse stand bisher ein Projektumfang von 80 Stunden. Laut Ausbildungsverordnung hat die betriebliche Projektarbeit in dieser Fachrichtung aber höchstens 40 Stunden, so wie in Systemintegration und Digitaler Vernetzung. Nur in Anwendungsentwicklung sind es 80 Stunden. Alle 50 Projekte nennen jetzt 40 Stunden.
- In einem Projekt, in dem der eigene Projektaufwand in die Wirtschaftlichkeitsrechnung eingeht, sind Kosten und Amortisationszeit in den Lösungshinweisen passend neu berechnet.
- Eine zusätzliche Prüfung stellt sicher, dass kein Testprojekt mehr Stunden nennt, als für seine Fachrichtung erlaubt sind.
- Sonst ändert sich an den Lerninhalten nichts. Am Lernstand und am Spiel ändert sich nichts.

## A 0.31.0
Viele neue Lerninhalte für die Fachrichtung Digitale Vernetzung, dazu die ersten eigenen Testprojekte und Fragen fürs Fachgespräch.

- Wer in den „Optionen“ unter „Ausbildung“ Digitale Vernetzung gewählt hat, bekommt 1 200 neue Karteikarten und 1 750 neue Prüfungsfragen. Zusammen mit den gemeinsamen Inhalten aller Fachrichtungen sind es jetzt 2 584 Karteikarten und 3 735 Prüfungsfragen.
- Die neuen Inhalte gehen in die Breite und in die Tiefe: von cyber-physischen Systemen, Sensoren, Aktoren und Messsignalen über Steuern, Regeln und Programmieren bis zu Feldbussen, IoT-Protokollen, Funk und Netzplanung, dazu Inbetriebnahme, Fehlersuche, Überwachung, Wartung und die Sicherheit vernetzter Anlagen. Viele Aufgaben enthalten eine Rechnung oder ein kurzes Programm mit vollständigem Lösungsweg.
- Unter „Testprojekte“ stehen für Digitale Vernetzung jetzt 50 eigene Übungsprojekte zum Abschlussprojekt, jeweils mit Ausgangslage, Auftrag, Rahmenbedingungen, Aufgaben und Lösungshinweisen.
- Im Abschlussprojekt unter „Fachgespräch“ kommen 18 neue Fragen zu Vernetzung, Anlagen, Sicherheit und Wirtschaftlichkeit dazu, wie sie der Prüfungsausschuss zu einem Projekt der digitalen Vernetzung stellt.
- Für Systemintegration, Anwendungsentwicklung und Daten- und Prozessanalyse ändert sich bei den Lerninhalten nichts. Die neuen Inhalte sind dort nicht zu sehen und werden dort auch nicht geladen.
- Am Lernstand und am Spiel ändert sich nichts.

## A 0.30.0
Viele neue Lerninhalte für die Fachrichtung Daten- und Prozessanalyse, dazu eigene Testprojekte und Fragen fürs Fachgespräch.

- Wer in den „Optionen“ unter „Ausbildung“ Daten- und Prozessanalyse gewählt hat, bekommt 1 200 neue Karteikarten und 1 750 neue Prüfungsfragen. Zusammen mit den gemeinsamen Inhalten aller Fachrichtungen sind es jetzt 2 584 Karteikarten und 3 735 Prüfungsfragen.
- Die neuen Inhalte gehen in die Breite und in die Tiefe: von Geschäftsprozessen, Prozessmodellen (BPMN, EPK), Prozessoptimierung und Kennzahlen über Statistik, maschinelles Lernen und Auswertung mit Python bis zu Datenquellen, Datenqualität, SQL-Auswertungen und Datenschutz in der Analyse. Viele Aufgaben enthalten eine Rechnung, ein kurzes Programm oder eine SQL-Abfrage mit vollständigem Lösungsweg.
- Unter „Testprojekte“ stehen für Daten- und Prozessanalyse jetzt 50 eigene Übungsprojekte zum Abschlussprojekt, jeweils mit Ausgangslage, Auftrag, Rahmenbedingungen, Aufgaben und Lösungshinweisen.
- Im Abschlussprojekt unter „Fachgespräch“ kommen 18 neue Fragen zu Prozessanalyse, Auswertung, Daten und Datenschutz dazu, wie sie der Prüfungsausschuss zu einem Analyseprojekt stellt.
- Für Systemintegration, Anwendungsentwicklung und Digitale Vernetzung ändert sich bei den Lerninhalten nichts. Die neuen Inhalte sind dort nicht zu sehen und werden dort auch nicht geladen.
- Am Lernstand und am Spiel ändert sich nichts.

## A 0.29.2
Im Spiel bleibt der Verkehr am Kartenrand nicht mehr stehen.

- Bisher konnte es passieren, dass nach einigen Minuten alle Autos am Rand der Karte stehen blieben und sich nicht mehr bewegten. Zwei Autos warteten dort gegenseitig aufeinander: Wo die Strecke des einen endet, beginnt die Strecke des anderen. Jetzt fahren sie weiter, und der Verkehr läuft dauerhaft.
- Dasselbe gilt für die Gestalten an Halloween, Weihnachten und Ostern.
- Fahren zwei Autos gleichzeitig auf eine Kreuzung zu, fährt jetzt immer nur eines hinein, das andere wartet kurz davor.
- Wechselt der Verkehr an Festtagen mit der Uhrzeit, ist der Wechsel jetzt auch dann bald fertig, wenn du schon länger draußen in der Stadt bist.
- Am Lernstand, am Spielstand und an den Lerninhalten ändert sich nichts.

## A 0.29.1
Im Spiel wechseln an Festtagen die Autos und die Festgestalten jetzt von selbst mit der Uhrzeit.

- An Halloween und Weihnachten laufen ab der Dämmerung Gestalten statt der Autos über die Straßen, an Ostern tagsüber Hasen und Hühner. Bisher kam der Wechsel erst, wenn du ein Haus betreten und wieder verlassen hattest. Jetzt wechselt der Verkehr auch, wenn du die ganze Zeit draußen in der Stadt bist.
- Der Wechsel geschieht nach und nach und nie vor deinen Augen: Ein Auto oder eine Gestalt wird nur getauscht, wenn es gerade nicht im Bild ist, oder am Kartenrand, wo der Verkehr ohnehin hinaus- und hereinfährt. Für kurze Zeit fahren deshalb Autos und Gestalten gemeinsam.
- Spätestens nach zwei Minuten, in denen der Verkehr fährt, ist der Wechsel ganz fertig. Gehst du in ein Haus, ist er sofort fertig.
- Am Lernstand, am Spielstand und an den Lerninhalten ändert sich nichts.

## A 0.29.0
Viele neue Lerninhalte für die Fachrichtung Anwendungsentwicklung, dazu die ersten eigenen Testprojekte und Fragen fürs Fachgespräch.

- Wer in den „Optionen“ unter „Ausbildung“ Anwendungsentwicklung gewählt hat, bekommt 1 200 neue Karteikarten und 1 750 neue Prüfungsfragen. Zusammen mit den gemeinsamen Inhalten aller Fachrichtungen sind es jetzt 2 584 Karteikarten und 3 735 Prüfungsfragen.
- Die neuen Inhalte gehen in die Breite und in die Tiefe: von Entwicklungsumgebung, UML und Bedienoberflächen über Testen, Programmiersprachen, Objektorientierung und Algorithmen bis zu Schnittstellen, SQL-Abfragen und sicherer Softwareentwicklung. Viele Aufgaben enthalten ein kurzes Programm, eine SQL-Abfrage oder eine Rechnung mit vollständigem Lösungsweg.
- Unter „Testprojekte“ stehen für Anwendungsentwicklung jetzt 50 eigene Übungsprojekte zum Abschlussprojekt, jeweils mit Ausgangslage, Auftrag, Rahmenbedingungen, Aufgaben und Lösungshinweisen.
- Im Abschlussprojekt unter „Fachgespräch“ kommen 18 neue Fragen zu Entwurf, Datenbank und Sicherheit dazu, wie sie der Prüfungsausschuss zu einem Softwareprojekt stellt.
- Für Systemintegration, Daten- und Prozessanalyse und Digitale Vernetzung ändert sich bei den Lerninhalten nichts. Die neuen Inhalte sind dort nicht zu sehen und werden dort auch nicht geladen.
- Am Lernstand und am Spiel ändert sich nichts.

## A 0.28.0
Das Programm startet schneller, weil es nur die Lerninhalte deiner Fachrichtung lädt.

- Beim Start lädt das Programm jetzt nur die gemeinsamen Lerninhalte und die deiner Fachrichtung. Die Inhalte der anderen Fachrichtungen bleiben zunächst liegen. So bleibt der Start auch dann schnell, wenn später noch viele neue Inhalte dazukommen.
- Wechselst du in den „Optionen“ unter „Ausbildung“ die Fachrichtung, lädt das Programm deren Inhalte nach. Dauert das etwas länger, siehst du solange die kleine Anzeige „Lerninhalte werden geladen …“. Danach zeigen Karteikarten, Prüfungsfragen, Szenarien und Klausursimulation die neue Fachrichtung.
- Eine Prüfung, die du vor einem Wechsel geschrieben hast, bleibt lesbar: ihre Aufgaben werden bei Bedarf nachgeladen.
- Am Lernstand, am Spiel und an den Lerninhalten selbst ändert sich nichts.

## A 0.27.0
Erste eigene Lerninhalte für die Fachrichtung Digitale Vernetzung und der Umzug in eine größere Wohnung im Spiel.

- Wer in den „Optionen“ unter „Ausbildung“ Digitale Vernetzung gewählt hat, bekommt 300 neue Karteikarten, 370 neue Prüfungsfragen und 330 neue Aufgaben für die AP2, dazu die gemeinsamen Inhalte aller Fachrichtungen wie bisher.
- Die neuen Inhalte sind in elf Themen eingeteilt, zum Beispiel „Cyber-physische Systeme & Industrie 4.0“, „Sensorik & Aktorik“, „Feldbusse & industrielle Kommunikation“, „IoT-Protokolle & Funk“, „Sicherheit vernetzter Systeme“ und „Betrieb, Überwachung & Wartung“. Viele Aufgaben enthalten eine Rechnung, eine Konfiguration oder ein kurzes Programm mit vollständigem Lösungsweg.
- Die Klausursimulation für Digitale Vernetzung ist jetzt voll nutzbar: „Diagnose und Störungsbeseitigung in vernetzten Systemen“ und „Betrieb und Erweiterung von vernetzten Systemen“ ziehen je vier Aufgaben aus den neuen Prüfungsaufgaben. Damit gibt es für jede Fachrichtung eigene Prüfungsaufgaben, der Hinweis, dass es noch keine Aufgaben gibt, fällt ganz weg.
- Für Systemintegration, Anwendungsentwicklung und Daten- und Prozessanalyse ändert sich bei den Lerninhalten nichts. Die neuen Inhalte sind dort nicht zu sehen.
- Im Spiel kannst du jetzt umziehen: In deiner Wohnung auf „Einrichten“ tippen, darunter steht die Karte „Wohnung“ mit allen größeren Wohnungen, ihrem Preis und dem Knopf „Umziehen“. Nach einer Rückfrage ziehst du um, alle Möbel kommen dabei in Umzugskartons. Ob du kaufst oder mietest, wählst du vorher in den „Optionen“ unter „Spiel“.
- Am Lernstand und am Spielstand ändert sich nichts.

## A 0.26.0
Erste eigene Lerninhalte für die Fachrichtung Daten- und Prozessanalyse und die Einstellungen zum Spiel in den „Optionen“.

- Wer in den „Optionen“ unter „Ausbildung“ Daten- und Prozessanalyse gewählt hat, bekommt 300 neue Karteikarten, 370 neue Prüfungsfragen und 330 neue Aufgaben für die AP2, dazu die gemeinsamen Inhalte aller Fachrichtungen wie bisher.
- Die neuen Inhalte sind in elf Themen eingeteilt, zum Beispiel „Prozessmodelle (BPMN, EPK)“, „Statistik & Analyseverfahren“, „Datenqualität & Bereinigung“, „SQL-Auswertungen“, „Maschinelles Lernen & Vorhersage“ und „Kennzahlen & Monitoring“. Viele Aufgaben enthalten SQL, ein Prozessmodell oder eine Rechnung mit vollständigem Lösungsweg.
- Die Klausursimulation für Daten- und Prozessanalyse ist jetzt voll nutzbar: „Durchführen einer Prozessanalyse“ und „Sicherstellen der Datenqualität“ ziehen je vier Aufgaben aus den neuen Prüfungsaufgaben. Der Hinweis, dass es noch keine Aufgaben gibt, fällt weg.
- Für Systemintegration, Anwendungsentwicklung und Digitale Vernetzung ändert sich bei den Lerninhalten nichts. Die neuen Inhalte sind dort nicht zu sehen.
- In den „Optionen“ unter „Spiel“ steht jetzt, auf welchem Platz du spielst und welchen Schwierigkeitsgrad dein Spielstand hat. Darunter wählst du unter „Wohnungen“, ob du eine größere Wohnung im Spiel kaufst („Einmalzahlung“) oder mietest („Miete“). Die Einstellung gilt nur für das Gerät, auf dem du sie wählst. Der Umzug selbst kommt in einer späteren Version ins Spiel.
- Am Lernstand und am Spielstand ändert sich nichts.

## A 0.25.0
Erste eigene Lerninhalte für die Fachrichtung Anwendungsentwicklung: 1 000 neue Karteikarten, Prüfungsfragen und Prüfungsaufgaben.

- Wer in den „Optionen“ unter „Ausbildung“ Anwendungsentwicklung gewählt hat, bekommt 300 neue Karteikarten, 370 neue Prüfungsfragen und 330 neue Aufgaben für die AP2, dazu die gemeinsamen Inhalte aller Fachrichtungen wie bisher.
- Die neuen Inhalte sind in elf Themen eingeteilt, zum Beispiel „Anforderungen & UML“, „Algorithmen & Datenstrukturen“, „Softwarequalität & Test“, „Bedienoberflächen & Ergonomie“ und „Datenabfragen & Datenzugriff“. Viele Aufgaben enthalten Pseudocode, Programmcode, SQL oder eine Rechnung mit vollständigem Lösungsweg.
- Die Klausursimulation für Anwendungsentwicklung ist jetzt voll nutzbar: „Planen eines Softwareproduktes“ und „Entwicklung und Umsetzung von Algorithmen“ ziehen je vier Aufgaben aus den neuen Prüfungsaufgaben. Der Hinweis, dass es noch keine Aufgaben gibt, fällt weg.
- Für Systemintegration, Daten- und Prozessanalyse und Digitale Vernetzung ändert sich nichts. Die neuen Inhalte sind dort nicht zu sehen.
- Am Lernstand, am Spiel und an der Bedienung ändert sich nichts.

## A 0.24.0
Vorbereitung für alle vier Fachrichtungen: Wer Anwendungsentwicklung, Daten- und Prozessanalyse oder Digitale Vernetzung lernt, sieht jetzt nur die Inhalte, die zur eigenen Fachrichtung passen.

- Deine Fachrichtung wählst du wie bisher in den „Optionen“ unter „Ausbildung“. Für Systemintegration bleibt alles genau wie bisher: dieselben Karteikarten, Prüfungsfragen, Szenarien, Testprojekte, Zahlen und Prüfungen.
- Bei Anwendungsentwicklung, Daten- und Prozessanalyse und Digitaler Vernetzung zeigen Karteikarten, Prüfungsfragen, Prüfungstrainer, Suche, AP1, AP2, Testprojekte und Fachgespräch die gemeinsamen Inhalte aller Fachrichtungen, also zum Beispiel Wirtschaft und Sozialkunde, Datenschutz oder Grundlagen der IT. Reine Systemintegrations-Inhalte wie Netzwerktechnik im Detail sind dort ausgeblendet.
- Auch die Zahlen „x von y“ auf dem Dashboard, in der Seitenleiste und im Fortschritt zählen nur die Inhalte deiner Fachrichtung. In den „Optionen“ unter „Lerninhalte“ steht jetzt, wie viele Inhalte es für deine Fachrichtung gibt.
- Die Klausursimulation kennt jetzt die beiden Prüfungsbereiche der AP2 jeder Fachrichtung, zum Beispiel „Planen eines Softwareproduktes“ und „Entwicklung und Umsetzung von Algorithmen“ bei Anwendungsentwicklung. Solange es dafür noch keine Aufgaben gibt, steht dort ein Hinweis. Die eigenen Inhalte der drei Fachrichtungen kommen mit den nächsten Versionen.
- Wechselst du die Fachrichtung, geht nichts verloren: Dein Lernstand bleibt vollständig erhalten, und beim Zurückwechseln ist alles wieder zu sehen. Das gilt auch, wenn PC und Handy verschiedene Fachrichtungen eingestellt hatten; nach dem Abgleich gilt die zuletzt gewählte.
- Das Spiel ändert sich nicht.

## A 0.23.1
Kleine Verbesserungen: ein genauerer Hinweis zum Vollbild, eine strengere Prüfung der Spielinhalte und aufgeräumte Räume im Spiel.

- In den Optionen steht beim Vollbild jetzt auch, dass am PC die Taste F11 das Vollbild ein- und ausschaltet und die Taste Esc es verlässt.
- Beim Start prüft das Programm die Inhalte des Spiels (Aufträge, Texte, Zahlen) jetzt genauso gründlich wie die frühere Python-Fassung, auch die Platzhalter in Texten wie „{kunde}“. Ein fehlerhaft gebauter Inhalt fällt damit schon beim Laden auf und nicht erst mitten im Spiel.
- Im Spiel sitzen Personen an ihrem Schreibtisch jetzt richtig auf dem Bürostuhl und schauen zum Tisch, statt im Stuhl zu stehen.
- In der Wartehalle des Bahnhofs Talheim stehen keine Bänke mehr mitten im Raum. In der Bank und im Amt steht die Wartebank jetzt an der Wand, Wege und Türen bleiben frei.
- In der Verwaltung der Bitweiche stehen die beiden Schreibtische an den Wänden, dazwischen ist ein Gang frei.
- Am Lernstand, am Spielstand und an der Bedienung ändert sich nichts.

## A 0.23.0
Neu im Spiel: Die Stadt wird beim Öffnen einmal ganz vorbereitet, danach geht das Betreten der Häuser ohne Wartezeit.

- Öffnest du das Spiel, bereitet das Programm die ganze Stadt, alle Räume, die Gestalten der Festzeiten und die Bilder der Figur einmal vor. Dauert das länger als drei Zehntelsekunden, steht in der Mitte ein Ring mit „Stadt wird geladen …“, der zeigt, wie weit es ist. Danach öffnet sich jedes Haus sofort, auch beim ersten Betreten.
- Ein Raum wird nur dann neu aufgebaut, wenn sich in ihm wirklich etwas geändert hat (zum Beispiel neue Möbel oder eine neue Festzeit). Bisher wurde er oft unnötig neu gebaut.
- Beginnt eine Festzeit oder eine neue Jahreszeit, während du in einem Haus bist, baut das Programm die Stadt schon im Hintergrund um. Beim Hinausgehen steht sie sofort bereit.
- Am Handy: Kehrst du aus einer anderen App zurück, wird nur das Bild der Stadt neu an die Grafik übergeben, mit derselben Ladeanzeige. Die Stadt wird dafür nicht noch einmal berechnet.
- Behoben: In einem sehr schmalen Fenster konnte das Namensschild eines Hauses (zum Beispiel „Zuhause“) kurz über den Rand ragen, nachdem das Fenster verkleinert worden war.
- Neu am PC: Unten in der Seitenleiste steht der Knopf „Programm beenden“. Er schließt das Programm genauso wie das Kreuz oben am Fenster, also auch mit Speichern und Abgleich. Das hilft vor allem im Vollbild, wo das Kreuz fehlt. Außerdem verlässt die Taste Esc jetzt das Vollbild (F11 schaltet es wie bisher ein und aus). Im Spiel bringt dich Esc weiter einen Schritt zurück. Am Handy gibt es den Knopf nicht, dort beendet das System die Apps.
- Stadt: Die drei Laternen nördlich des Bahnübergangs stehen jetzt auf der anderen Straßenseite, die hinterste hat dabei mit dem Blumenbeet getauscht. Die Laterne an der Brücke im Westen steht jetzt direkt am Brückenende, und vor Amt und Bank steht gegenüber den Häusern eine neue Laterne. Damit leuchten nachts 22 Laternen.
- Stadt: Das Stellwerk bekommt in den Festzeiten dieselbe Deko an der Tür wie die anderen Häuser. Die Lampen dieser Deko an den Türen (zum Beispiel die Laternen zu Halloween) leuchten nachts.
- Räume: Im Amt hängt keine Fahne mehr, in der Bank stehen keine Sessel mehr (der Bürostuhl am Schreibtisch bleibt), die Schaufensterpuppen im Kaufhaus schauen in den Raum, und im Elektromarkt und im Möbelhaus steht eine Kasse auf dem Verkaufstresen.
- Dein Spielstand und das Spiel selbst ändern sich dadurch nicht.

## A 0.22.1
Fehler behoben: Das Update-Fenster am PC zeigt wieder, was in der neuen Version neu ist.

- Bietet dir das Programm am PC (Windows und Linux) ein Update an, steht im Fenster jetzt die Liste „Neu in dieser Version“, so wie auf der Seite zum Herunterladen. Bisher stand dort nur „Keine Beschreibung vorhanden.“, weil die Beschreibung nicht in das Update-Paket gepackt wurde.
- Die Beschreibung steht schon im Fenster, wenn dir das Programm das Update auf diese Version anbietet. Am Programm selbst, an deinem Lernstand und am Spiel ändert sich nichts.

## A 0.22.0
Neu im Spiel: Zu Halloween, Weihnachten und Ostern sind statt der Autos verkleidete Gestalten in der Stadt unterwegs, die Straßenlaternen sind neu, und der Bahnhof hat eine Bahnhofsuhr.

- Zu Halloween gehen ab der Abenddämmerung statt der Autos sechs Gestalten über die Straßen: jemand im Zombie-Kostüm mit Kürbis-Eimer, zwei Geister mit Laterne, eine Hexe auf ihrem Besen, ein Skelett und ein Vampir mit Fledermaus über der Schulter. Laterne, Kürbis und die Augen des Vampirs leuchten im Dunkeln.
- Zu Weihnachten ist ab der Abenddämmerung der Weihnachtsmann unterwegs, hinter ihm hüpfen drei Geschenke, vom größten zum kleinsten. Zu Ostern hoppeln tagsüber Hasen und laufen Hühner über die Straßen. Außerhalb dieser Zeiten fahren wie bisher die Autos.
- Die Gestalten halten Abstand zueinander und zum Vordermann und bleiben auf der Fahrbahn. Es ist nur die Darstellung: dein Spielstand ändert sich dadurch nicht.
- Die Stadt hat jetzt 21 Straßenlaternen statt 30, an den Stellen aus der neuen Planung: 16 einfache Laternen mit dem Arm zur Straße und 5 Doppel-Laternen mit zwei Armen längs der Straße. Keine Laterne steht mehr vor einer Tür, auf dem Weg zu einer Tür, auf einer Brücke, in einem Busch, Stein oder Beet. Nachts leuchtet nur das Glas der Leuchten.
- Etwa jeder dritte Baum ist jetzt eine Tanne, im Herbst mit gefärbten Nadeln. Die Kürbisse zu Halloween haben eine neue Form. Tannen, Kürbisse und Laternen stammen aus einem frei nutzbaren Grafikpaket.
- Der Bahnhof Talheim hat keinen Turm mehr, der im Gebäude steckte. Statt des gelben Schilds hängt eine runde Bahnhofsuhr an einem Ausleger an der Wand. Ihr Zifferblatt leuchtet nachts.
- Am Stellwerk ist die Tür an der Seite ohne Gehweg verschwunden, die vordere Tür mit Gehweg bleibt. Straßen, die nicht an einer anderen Straße oder am Kartenrand enden, hören jetzt bündig mit dem Gehweg auf. Der kleine Anbau des Altbaus steht an der Hauswand statt im Haus.

## A 0.21.0
Neu: In der Stadt wird es abends dunkel, du kannst länger unterwegs sein, das Hinweisfeld lässt sich zuklappen, und am breiten Bildschirm stehen die Karten des Dashboards nebeneinander.

- Die Stadt folgt jetzt der Uhrzeit im Spiel. Morgens ist das Licht etwas wärmer und dunkler, tagsüber sieht alles aus wie bisher. Gegen Abend kommt die Dämmerung mit Abendrot, danach wird es blau und ab 20 Uhr Nacht. Im Winter beginnt die Dämmerung schon um 16 Uhr, im Frühling und Herbst um 17:30 Uhr und im Sommer um 18:30 Uhr. Springt die Uhr, wechselt das Licht sanft innerhalb von zwei Sekunden.
- Nachts brennt in etwa jedem zweiten Fenster Licht, und 30 Straßenlaternen am Straßenrand leuchten. Die Räume innen bleiben immer hell. Es ist nur die Darstellung: dein Spielstand ändert sich dadurch nicht.
- Abends musst du nicht mehr sofort nach Hause: Nach 20 Uhr kannst du weiter überall hingehen, die Häuser haben ihre normalen Öffnungszeiten (die meisten sind dann zu). Die Uhr läuft bis 23 Uhr weiter und bleibt dann stehen, bis du zu Hause schlafen gehst. Der neue Tag beginnt wie bisher um 7 Uhr.
- Das Hinweisfeld unten in der Stadt hat links einen kleinen Pfeil. Ein Tipp darauf klappt das ganze Feld zu einem Pfeil zusammen, ein weiterer Tipp klappt es wieder auf. Das Programm merkt sich deine Wahl. Ist das Feld zugeklappt, erscheint eine neue kurze Meldung (zum Beispiel „Geschlossen“ oder „Es ist 23 Uhr“) für einige Sekunden neben dem Pfeil.
- Am breiten Bildschirm (ab etwa 900 Punkten Inhaltsbreite bei normaler Schrift) zeigt das Dashboard seine Karten nebeneinander wie die alte Fassung am PC: die vier Ringe und die Erfolgsquote in einer Reihe, der Lernverlauf neben der Abdeckung, die fünf Fachbereiche in einer Reihe, die Aktivitäten neben den Lerntagen und die AP1- neben den AP2-Prüfungsthemen, dort mit fünf Ringen in einer Reihe und dem Namen darunter. Am Handy, in schmalen Fenstern und bei sehr großer Schrift bleibt alles wie bisher.

## A 0.20.0
Neu im Spiel: Die Stadt zeigt jetzt die Jahreszeit, und an den Ton-Reglern hörst du sofort ein Beispiel.

- Die Farben der Stadt folgen der Jahreszeit nach dem Datum deines Geräts. Im Frühling sind Wiesen und Bäume hellgrün, und jeder dritte Laubbaum blüht rosa. Im Sommer sieht die Stadt aus wie bisher. Im Herbst färbt sich das Laub gelb, orange und rot, einige Bäume sind noch halb grün, und die Wiesen werden goldbraun. Nadelbäume bleiben das ganze Jahr grün.
- Im Winter liegt Schnee: auf den Wiesen, im Park, auf den Dächern (auch auf dem steilen Dach des Stellwerks), auf Bäumen, Büschen und Blumenbeeten. Straßen und Gehwege sind geräumt, der Fluss ist hellblau. Im dunklen Design bleibt der Schnee hell, alles andere wird wie bisher abgedunkelt.
- Auch die Wiese, die du durch die Fenster der Räume siehst, hat die Farbe der Jahreszeit.
- Die Schmuckstücke der Festzeiten (zum Beispiel Weihnachtsbaum, Ostereier, Kürbisse) behalten ihre eigenen Farben. Es ist nur die Darstellung: dein Spielstand und das Spiel selbst ändern sich dadurch nicht.
- In den Optionen unter „Musik und Geräusche“ hörst du beim Verstellen eines Reglers sofort ein kurzes Beispiel in der neuen Lautstärke, auch außerhalb des Spiels. „Gesamt“ spielt den Klang der Stadt und eine Melodie, „Musik“ dein erstes eigenes Lied (ohne eigenes Lied zwei Melodien des Spiels im Wechsel) und „Umgebung“ den Klang der Stadt zur aktuellen Jahreszeit. Es klingt immer nur ein Beispiel; kurz nach dem letzten Verstellen blendet es aus. Bei 0 % bleibt es still.
- Falls die Hausmodelle einmal nicht geladen werden können, hat in der einfachen Ersatzdarstellung jetzt auch der Gewerbehof Fenster.

## A 0.19.0
Neu im Spiel: Die Häuser der Stadt haben jetzt richtige Türen, und der Bahnhof sieht innen wie ein Bahnhof aus.

- Jeder Gehweg führt jetzt genau auf eine Tür zu. Häuser ohne eigene Tür bekommen eine Glastür mit Rahmen, Stufe und kleinem Vordach (kein Vordach, wo das Haus schon ein Dach über der Tür hat). Jede Tür sitzt direkt an der Hauswand, auch wenn die Wand hinter einem Vorbau oder Vordach liegt, und wo eine Tür ist, ist kein Fenster mehr. Jedes Haus zeigt nur noch eine Tür: weitere Türen an der Vorderseite und an den Seiten haben die Farbe der Wand. Beim Möbelhaus, beim Elektromarkt und bei Talheim-Nord ist das Haus ein Stück verschoben, damit seine eigene Tür genau mittig am Ende des Gehwegs liegt.
- Der Bahnhof Talheim hat seinen Eingang jetzt an der Vorderseite des Empfangsgebäudes. Der Gehweg führt von dort über das Gleis zur Straße. Der Zug hält dafür am anderen Ende des Bahnsteigs. Der Weg von zu Hause zum Bahnhof ist dadurch ein Stück kürzer.
- Der Gewerbehof hat seinen Eingang an der Seite zur Straße.
- Innen ist der Bahnhof Talheim jetzt eine Wartehalle mit Bänken, Pflanzen und einer großen Bahnhofsuhr. Gleis und Zug siehst du draußen.
- Das rote Haus neben dem Bahnhof ist das Stellwerk. Es hat jetzt einen Gehweg, eine Tür und ein Namensschild. Hineingehen kannst du nicht; tippst du auf das Schild, geht deine Figur bis vor das Haus.
- Die Häuser haben jetzt rundherum Fenster, also auch an der Rückseite und an den Seiten.
- Im Problembericht steht eine neue Zeile, wie lange das Öffnen des Lautsprechers im Spiel gedauert hat.

## A 0.18.0
Neu im Spiel: Geräusche, Vollbild, Drehen mit der rechten Maustaste und eine eigene Tastenbelegung.

- Die Stadt klingt jetzt: leise Vögel in der Ferne, das Rauschen des Flusses, wenn du nah am Wasser bist, und die Motoren der Autos. Ein Auto klingt lauter, je näher es der Bildmitte ist, und ist still, sobald es weit weg ist oder alle Autos stehen. In Parks und bei Bäumen ruft ab und zu ein einzelner Vogel.
- Der Klang folgt der Jahreszeit nach dem Datum deines Geräts: im Frühling ruhige Vögel und nur selten ein einzelner Ruf, im Sommer etwas mehr Rufe, im Herbst ein leiser Wind mit wenigen Vögeln und im Winter nur gedämpfter Wind ohne Vögel.
- Deine Figur macht Schritte, die zum Boden passen: Stein auf der Straße, Gras im Park, Teppich in der Wohnung und im Büro, Holz in den Geschäften, in der Bank und auf dem Amt. Türen öffnen und schließen sich hörbar, beim Kaufen und beim Kredit klimpern Münzen, und kurze Melodien begleiten den Feierabend, einen neuen Erfolg und ein richtig gelöstes Ticket.
- In den Optionen gibt es unter SPIEL die neue Karte „Musik und Geräusche“ mit drei Reglern: Gesamt, Musik und Umgebung, jeweils von 0 bis 100 %. Bei 0 % ist es ganz still. Beim ersten Start stehen sie auf 80, 50 und 80 %.
- Musik gibt es nur mit deinen eigenen Liedern. In derselben Karte fügst du Lieder hinzu (MP3, WAV, FLAC oder OGG) und entfernst sie wieder; das Programm legt dafür eine Kopie an, deine eigene Datei bleibt unberührt. Du wählst, wo sie laufen: nur in den Räumen (so ist es beim ersten Start), nur in der Stadt oder überall. In der Stadt liegt die Musik leise unter den Geräuschen.
- Töne gibt es nur im Spiel. Verlässt du das Spiel, legst du das Handy weg oder verkleinerst du das Fenster am PC, ist es sofort still. Kommst du zurück, klingt es von selbst wieder, und die Geräusche und dein Lied laufen an derselben Stelle weiter.
- Unter AUSSEHEN gibt es die Karte „Vollbild“. Am PC füllt das Programm dann den ganzen Bildschirm, auch beim nächsten Start; die Taste F11 schaltet ebenfalls um. Am Handy blendet derselbe Schalter die Leisten oben und unten aus, wie bisher schon im Spiel.
- Am PC drehst du die Kamera in der Stadt und in den Räumen, solange du die rechte Maustaste hältst und die Maus zur Seite bewegst. Ein Klick mit der rechten Maustaste lässt die Figur nicht mehr loslaufen.
- Unter SPIEL gibt es die Karte „Tastenbelegung“: alle Tasten des Spiels zum Verschieben, Drehen, Zoomen, Hineingehen und für das Vollbild. Klicke auf einen Knopf und drücke die neue Taste. Ist sie schon vergeben, sagt das Programm das und ändert nichts. „Standard wiederherstellen“ setzt alles zurück. Der Hinweis in der Stadt nennt deine Tasten. Die Karte gibt es auch am Handy, falls du dort eine Tastatur ansteckst.
- Alle Geräusche sind frei nutzbar (CC0) und stehen mit ihrer Herkunft in den Lizenzen.

## A 0.17.0
Neu im Spiel: Die Stadt wird lebendiger, mit Schritten, Autos und viel mehr Grün.

- Deine Figur bewegt beim Gehen jetzt Beine und Arme. In der Stadt rennt sie, in den Räumen geht sie ruhig. Wenn sie stehen bleibt, steht sie still wie bisher. Kleidung, Kappe und Gesicht bewegen sich mit.
- Auf den Straßen fahren sechs Autos: ein Taxi, ein Lieferwagen, eine Limousine, ein Polizeiauto, ein Krankenwagen und ein Müllwagen. Sie fahren auf der rechten Spur, biegen ab und kommen am Rand der Karte wieder herein. An Kreuzungen warten sie, bis die Kreuzung frei ist, und sie fahren nicht auf das Auto vor ihnen auf. Steht oder geht deine Figur auf der Fahrbahn, hält das Auto davor an. Die Autos sind nur zum Anschauen und ändern nichts am Spiel.
- Damit das Handy Strom spart, fahren die Autos nur, solange du die Stadt bedienst oder deine Figur unterwegs ist, und danach noch 10 Sekunden. Dann bleiben sie stehen, bis du wieder etwas tust.
- Statt immer gleicher Bäume gibt es jetzt verschiedene Baumarten in unterschiedlichen Größen: Bäume mit runder Krone, mit breiter Schirmkrone und Tannen. Dazu kommen Büsche, Grasbüschel, Steine und bunte Blumenbeete in den Parks, an den Straßenrändern und auf freien Flächen.
- Nichts davon steht auf Straßen, Fußwegen, Gleisen, im Wasser, vor einer Tür oder dort, wo zu den Festzeiten geschmückt wird. Um Büsche, Steine, Beete und Bäume im Park geht deine Figur herum, über Gras geht sie einfach drüber. Jede Tür bleibt erreichbar.
- Aus der Ferne, also wenn du die ganze Stadt ansiehst, werden die kleinen Pflanzen nicht gezeichnet und die Autos einfacher dargestellt. So bleibt das Spiel auch auf dem Handy flüssig.

## A 0.16.0
Neu im Spiel: Festzeiten. Zu Ostern, Halloween, Weihnachten und Silvester ist die Stadt geschmückt.

- Das Spiel schaut auf das Datum deines Geräts. Von Palmsonntag bis Ostermontag ist Ostern, vom 24. Oktober bis 1. November Halloween, vom 1. bis 26. Dezember Weihnachten und vom 27. Dezember bis 1. Januar Silvester. In dieser Zeit ist die Stadt passend geschmückt, an den übrigen Tagen sieht sie aus wie bisher.
- An den Haustüren stehen dann zum Beispiel Kürbisse und Laternen, Geschenke mit einem Kranz über der Tür, Raketen mit Konfetti oder Ostereier und Blumenbeete. Im Park im Südwesten gibt es zu jeder Festzeit einen eigenen Platz: einen Halloween-Friedhof, einen großen Weihnachtsbaum mit Schneemann, Raketen mit Feuerwerk am Himmel oder einen Osterhasen mit Küken und vielen bunten Eiern.
- Auch drinnen ist geschmückt: in den Geschäften, im Büro, bei der Bank, auf dem Amt und bei den Kunden, je nach Platz in einer Ecke und am Eingang, in deiner Wohnung an einem festen Platz im Wohnraum neben der Tür. Steht dort eines deiner Möbel, bleibt der Schmuck weg. Die Deko steht nie im Weg: Personen, Waren und der Ausgang bleiben immer erreichbar.
- Im Kaufhaus gibt es in jeder Festzeit zwei passende Stücke für deine Figur: Hexenhut und Kürbis-Pullover zu Halloween, Weihnachtsmütze und grünen Weihnachtspullover zu Weihnachten, Partyhut und goldenes Glitzerhemd zu Silvester, Hasenohren und hellgrünes T-Shirt zu Ostern. Die Schaufensterpuppen tragen sie dann. Was du gekauft hast, behältst du und kannst es jederzeit tragen, auch nach der Festzeit und auf deinen anderen Geräten.
- Die Hilfe erklärt die Festzeiten im Abschnitt zum Spiel.

## A 0.15.0
Neu im Spiel: das Kaufhaus mit Kleidung für deine Figur, und Feierabend über das Bett.

- In der Stadt gibt es jetzt ein Kaufhaus. Dort kaufst du Kleidung für deine Figur: Oberteile, Hosen, Schuhe sowie Kappen und Mützen, 20 Stücke zwischen 12 und 90 €. Was du kaufst, zieht deine Figur sofort an. Unter „Figur“ wechselst du jederzeit zwischen deinen gekauften Stücken oder legst etwas wieder ab. Jedes Stück kaufst du nur einmal.
- Du kannst den Arbeitstag jetzt auch zu Hause über das Bett beenden. Sind noch Aufgaben offen, fragt das Bett vorher nach. Ohne eigene Firma kannst du trotzdem schlafen gehen: Die offenen Aufgaben werden dann verschoben, genau wie mit dem Knopf „Verschieben“. Mit eigener Firma sagt dir das Bett, was vor dem Feierabend noch zu erledigen ist.
- Der Rückblick „Meine Reise“ nennt Beförderungen wieder richtig. Bisher stand nach einem Streit im Team bei jedem späteren Rangwechsel „Zurückgestuft“.
- In den Optionen zeigt die Karte „Spiel“ jetzt einen passenden Hinweis statt „Kommt in einer späteren Ausbaustufe“.
- Die Hilfe erklärt das Kaufhaus, das Bett, den Spielstand beim Abgleich und den Knopf „Lizenzen“.
- Die Scrollleisten sind jetzt schmal und rund wie in der bisherigen Version, ohne Pfeile und ohne graue Verbreiterung, wenn die Maus darüber ist. Der Griff hat die Farbe deiner Farbwelt und ist in Hell und Dunkel gut zu erkennen. Ziehen, Klicken in die Leiste und das Mausrad funktionieren wie bisher.

## A 0.14.2
Lange Wörter bleiben auf dem Handy ganz.

- Bei sehr großer Schrift auf einem schmalen Bildschirm wurden einzelne sehr lange Wörter in Karteikarten mitten im Wort getrennt, zum Beispiel „Dokumentationsaufgaben“. Jetzt wird in diesem Fall nur der betroffene Text so weit kleiner, dass das Wort ganz in die Zeile passt, höchstens bis zur Schriftgröße „Normal“. Das gilt für die Frage, die Antworten zum Auswählen und die Musterlösung, auch im Prüfungstrainer.
- Die automatische Prüfung beim Bauen des Programms sieht sich jetzt in jedem Fachbereich gezielt die Karte mit dem längsten Wort an. So fällt ein solcher Fehler sofort auf und nicht erst an dem Tag, an dem zufällig genau diese Karte vorne steht.

## A 0.14.1
Das Spiel reagiert schneller.

- Jeder Schritt im Spiel speichert etwas weniger Zusatzarbeit: Die Zeitkorrektur aus dem letzten Abgleich liest das Programm nur noch einmal, solange du spielst, statt bei jedem Schritt. Nach einem Abgleich, einer eingespielten Sicherung oder einer Übernahme liest es sie neu.
- Das Tippen auf ein Ziel in Räumen wie Büro, Wohnung, Geschäften oder bei Kunden findet den Weg schneller, vor allem beim Ansprechen einer Person und beim ersten Tippen nach dem Betreten oder nach dem Umstellen von Möbeln. Die Figur geht dabei genau dieselben Wege wie vorher.

## A 0.14.0
Das Spiel bleibt zwischen PC und Handy sauber abgeglichen.

- Nach einem Abgleich zeigt die Spielseite sofort den neuen Stand, auch wenn du auf dem anderen Gerät weitergespielt hast. Hast du gerade ein Ticket offen, bleibt es offen; der neue Stand erscheint, sobald du das Ticket schließt.
- Hast du auf dem anderen Gerät einen Spielplatz gelöscht, wählt das Programm nach dem Abgleich von selbst einen vorhandenen Platz.
- Hast du am selben Spieltag auf PC und Handy gespielt, ohne dazwischen abzugleichen, zählt die Uhrzeit in der Stadt nicht mehr die Wege beider Geräte zusammen. Sie richtet sich nach dem Gerät, das an diesem Tag am weitesten gekommen ist.
- In den Optionen hat jede Gruppe jetzt eine eigene Farbe: Lernen blau, Aussehen türkis, Spiel pink, Daten lila, Programm orange. Überschrift und Karten einer Gruppe tragen dieselbe Farbe, so siehst du auf einen Blick, was zusammengehört. Nur „Löschen und zurücksetzen“ bleibt rot als Warnung.
- Ein Schritt im Spiel, der nichts speichert, hält einen gleichzeitigen Abgleich oder eine Sicherung nicht mehr auf; das Spiel belegt den Lernstand erst, wenn es wirklich etwas schreibt.

## A 0.13.2
Aufgeräumte Seitenleiste am PC und übersichtlichere Optionen.

- Die Seitenleiste am PC zeigt wieder das Logo und vor jedem Eintrag ein Symbol, wie am Handy. Die Einträge stehen in Gruppen mit kleinen Überschriften: oben das Dashboard, dann „Lernen“ (Karteikarten, Prüfungstrainer, AP1- und AP2-Szenarien, Testprojekt, Abschlussprojekt, Fortschritt), „Spiel“ und „Werkzeuge“ (Notizblock, Rechner). Hilfe und Optionen stehen immer sichtbar unten.
- Karteikarten und Spiel haben einen kleinen Pfeil: Ein Klick klappt die Unterpunkte auf oder zu. Der gewählte Eintrag ist hervorgehoben.
- Unten in der Seitenleiste zeigt der Kasten „Lernstatus“, wie viele Karten und Fragen du schon bearbeitet hast, mit Balken, darunter die Versionsnummer.
- Die Optionen sind in Gruppen geordnet: Lernen, Aussehen, Spiel, Daten und Programm. Jede Karte ist zuerst zugeklappt und zeigt nur ihren Titel und eine kurze Zeile; ein Tippen öffnet sie. Gibt es ein Update, steht das schon in der kurzen Zeile der Karte „Updates“.
- Die Suche findet weiterhin jeden Bereich der Optionen und klappt ihn auf.
- Am Handy bleibt die untere Leiste, wie sie war.

## A 0.13.1
Kleine Verbesserungen, damit nichts verloren geht und alles flüssig bleibt.

- Was du in einer laufenden Prüfung oder im Abschlussprojekt gerade tippst, wird jetzt auch vor einem Update sofort gespeichert und am Handy zuverlässig, sobald du die App verlässt. Vor einer Sicherung und beim Übernehmen eines Lernstands war das schon so.
- Neuer Knopf „Lizenzen“ unter „Optionen“ → „Über das Programm“: Er zeigt die vollständigen Lizenztexte aller mitgelieferten Bausteine, jetzt auch am Handy. Jeder Baustein steht in einer eigenen Karte zum Aufklappen.
- Die Fortschrittsringe auf der Startseite zeigen wieder einen sauberen Farbverlauf von einer Farbe zur anderen. Vorher sah man bei einem Teil-Fortschritt eine Farbe und ein Dreieck in einer anderen Farbe.
- Unter Linux bleibt das Fenster bedienbar, während „Verknüpfung anlegen“ arbeitet.
- Die Hilfe zur Hänger-Diagnose nennt das „Vorladen“ nicht mehr, weil es das in dieser Version nicht gibt.

## A 0.13.0
Neu: Das Spiel ist jetzt in echtem 3D, am PC und am Handy gleich.

- Du gehst mit deiner Figur durch eine Stadt: Tippe oder klicke auf ein Ziel, und die Figur läuft dorthin. Die Kamera folgt ihr. Ziehen verschiebt die Ansicht, mit zwei Fingern zoomst und drehst du, am PC zoomt auch das Mausrad.
- Orte zum Betreten: deine Wohnung, die Firma, das Möbelhaus, der Elektromarkt, die Bank und das Amt. Innen siehst du den Raum mit Möbeln und Personen; die Wand zur Kamera hin ist durchsichtig.
- Im Möbelhaus und im Elektromarkt kaufst du Möbel für deine Wohnung und Teile für die Arbeit. In der Bank nimmst du Kredite auf und zahlst sie zurück, auf dem Amt gründest du deine eigene Firma. Die Geschäfte haben Öffnungszeiten, und der Tag läuft mit jedem Weg weiter.
- Die Firma, die Tickets aus dem Berufsalltag, Erfolge und die Bestenliste funktionieren wie in der bisherigen Python-Version. Deine Spielstände aus der Python-Version werden übernommen.
- Das Spiel läuft flüssig auch auf dem Handy: Jeder Spielschritt wird im Hintergrund gespeichert, deshalb reagiert das Bild sofort. Vor einer Sicherung, einem Update, dem Abgleich und beim Beenden schreibt das Programm alles fertig. Kann ein Spielschritt einmal nicht gespeichert werden, sagt es dir das und lädt den letzten gespeicherten Stand.
- Die Grafik besteht aus frei verwendbaren Modellen (CC0); sie stehen mit den übrigen Bausteinen unter „Optionen“ → „Über das Programm“.

## A 0.12.2
Neues Aussehen: Alle Seiten sehen jetzt so aus wie die bisherige Handy-App, am PC und am Handy gleich.

- Schrift ist Roboto, Symbole stammen aus Material Icons (beide im Programm enthalten, Lizenzen unter „Optionen“ → „Über das Programm“).
- Kopfzeile mit Logo, „Bereich / Seite“ und auf der Startseite der Versionsnummer; rechts Hilfe und Suche. Die untere Leiste am Handy zeigt Symbole, der gewählte Bereich ist hervorgehoben.
- Karten mit farbigem Strich und Titel in Großbuchstaben, runde Knöpfe mit Farbverlauf.
- Startseite: großes Banner mit Gesamtfortschritt, Tagesziel als Ring, vier Fortschrittsringe in zwei Spalten, Lernverlauf als Liniendiagramm, Abdeckung als Balken, Ringe je Fachbereich in deren Farben, Aktivitäten als Kacheln und die Prüfungsthemen mit kleinen Ringen.
- Kalender „Lerntage“ mit runden Tagen; mit den Pfeilen blätterst du zum Vor- oder Folgemonat.
- Lernen: Kacheln mit farbigem Symbol. Optionen: Bereiche zum Auf- und Zuklappen mit Pfeil und „aufklappen“/„zuklappen“.

## A 0.12.1
Keine neue Funktion: Diese Version gibt es, damit das Update von A 0.12.0 auf eine neuere Version einmal echt ausprobiert werden kann.

## A 0.12.0
Die erste Version zum Herunterladen. Das Programm ist noch in der Alphaphase (A): Es wird gerade aufgebaut und ist zum eigenen Ausprobieren gedacht. Dein Lernstand bleibt bei jedem späteren Update erhalten.

**Installieren**
- Für jedes Gerät gibt es eine eigene Datei: Windows-Installation, Linux-Programm (AppImage, auch gepackt als `.tar.gz`), Android-App für 64-Bit-Handys und ein Paket für Macs mit Apple-Chip (nur gebaut, noch nicht auf einem Mac ausprobiert).
- Zu jeder Datei gibt es eine Prüfsumme (SHA-256). Damit kannst du nachprüfen, dass die Datei vollständig und unverändert angekommen ist.
- Die Android-App ist immer mit demselben Schlüssel unterschrieben. Darum lässt sich jede spätere Version einfach über die alte installieren, ohne dass der Lernstand verloren geht.
- Linux: Unter „Optionen“ → „Updates“ legt „Verknüpfung anlegen“ das Programm ins Anwendungsmenü und, wenn es einen Desktop-Ordner gibt, auf den Desktop. Beim Start des installierten AppImage fragt das Programm danach, bis du „Ja“ oder „Nicht mehr fragen“ wählst („Nein“ fragt beim nächsten Start wieder).
- Unter „Optionen“ → „Über das Programm“ zeigt „Hinweise zu Fremdbestandteilen“ alle mitgelieferten Bausteine anderer Hersteller mit ihren Lizenzen. Die vollen Lizenztexte liegen als `THIRD_PARTY_LICENSES.txt` am PC neben dem Programm und auf der Release-Seite zum Herunterladen.

**Updates**
- Unter „Optionen“ → „Updates“ sucht „Nach Updates suchen“ nach einer neueren Version; auf Wunsch geschieht das bei jedem Start von selbst („Beim Start automatisch nach Updates suchen“).
- Gibt es eine neuere Version, zeigt das Fenster „Update verfügbar“, was neu ist. Unter Windows und Linux lädt „Jetzt aktualisieren“ das Update, prüft Größe und Prüfsumme, legt vorher eine Kopie deines Lernstands im Ordner `sicherungen` an und startet das Programm neu. Am Handy öffnet „Herunterladen“ die neue App-Datei im Browser.
- Kam ein Update nicht an, sagt der nächste Start einmal „Update nicht abgeschlossen“, mit Grund und einem Tipp. Jeder Schritt steht in der Datei `update.log`.
- Gesucht wird nur nach veröffentlichten Versionen. Die Reihenfolge ist Alpha (A) vor Beta (B) vor 1.0.

**Lernstand sichern**
- Unter „Optionen“ → „Sicherung“ erstellst du mit „Sicherung erstellen“ eine Datei mit deinem ganzen Lernstand, zum Beispiel für einen USB-Stick. „Sicherung einspielen“ zeigt zuerst, was in der Datei steckt; dann wählst du, ob sie mit dem jetzigen Stand zusammengeführt wird oder ihn ersetzt („Alles ersetzen“ fragt zweimal nach).
- Vor jedem Einspielen, Update und Abgleich legt das Programm selbst eine Kopie deines Lernstands im Ordner `sicherungen` an. Diese Kopien löscht es nie von allein.
- „Löschen und zurücksetzen“ löscht auf Wunsch Lerndaten, Historie, Spielstand oder Bestenliste; am PC zeigt „Datenbank“, wo die Datei mit deinem Lernstand liegt.
- Update, Sicherung einspielen und der Abgleich zwischen PC und Handy laufen nie gleichzeitig, damit sie sich nicht gegenseitig stören.

**Wenn etwas nicht klappt**
- Unter „Optionen“ → „Diagnose und Werkzeuge“ erstellt „Problem melden“ einen Bericht zum Kopieren oder Speichern. Zugangsschlüssel, Passwörter und dein Benutzername in Pfaden werden daraus entfernt; andere Angaben, zum Beispiel der Name deines Rechners, können darin stehen. Sieh dir den Bericht vor dem Weitergeben an.
- Dort gibt es auch eine Leistungsmessung (schreibt Messwerte in eine Datei) und am PC die Hänger-Diagnose für den Fall, dass das Programm nicht mehr reagiert.
- Am PC startet das Programm nur einmal: Ein zweiter Start holt das schon offene Fenster nach vorn, statt ein zweites Programm zu öffnen.

## Phase 6, Welle 2: Plattformen (ohne neue Version, Weisung P6-6/P6-7)
Die Version bleibt A 0.11.0 (die neue Version kommt mit dem ersten Release in Welle 3).
- Linux (installiertes AppImage): Optionen „Updates“ mit „Verknüpfung anlegen“. Die Verknüpfung kommt ins Anwendungsmenü und, wenn es einen Desktop-Ordner gibt, auf den Desktop; ein erneuter Klick erneuert sie (zum Beispiel nachdem das AppImage verschoben wurde). Beim ersten Start fragt das Programm einmal danach („Ja“, „Nein“ fragt beim nächsten Start wieder, „Nicht mehr fragen“). Der Hilfe-Artikel „Update“ erklärt den Knopf.
- Windows: die Update-Probe deinstalliert zum Schluss und prüft, dass Datenordner und Lernstand dabei unverändert bleiben (T4); sie zählt, wie oft die Velopack-Sperre auftritt (T5, Sammelliste 46).
- Start ohne Bedienung zeigt die neuen Ansichten in allen Schriftstufen, Größen und 72 Farbwelten.

## Phase 6, Welle 1: Release-Ablauf (ohne neue Version, Weisung P6-2)
Keine neue Programmfunktion, die Version bleibt A 0.11.0 (Plan Phase 6, D5).
- Release-Bau als Skript (`werkzeuge/release/baue_release.sh`), im vollen CI-Lauf ohne Hochladen geprüft; `release.yml` startet nur von Hand, nur von `main` und nur mit vollem Lauf 8/8 und legt höchstens einen Entwurf an.
- Tag-Regel `vA…`/`vB…`/`v1…` mit Test (Sammelliste 73), Release-Text mit SHA-256-Tabelle (Sammelliste 56), Android-Release-Schlüssel nur über Geheimnisse mit Fingerabdruck-Prüfung.
- „Über“ → Fremdbestandteile zeigt jetzt die beim Bau erzeugte Liste: jede ausgelieferte Datei gehört zu einem genannten Bestandteil; die vollen Lizenztexte liegen als `THIRD_PARTY_LICENSES.txt` am PC neben dem Programm und im Release, in der Android-App noch nicht (Sammelliste 12).

## A 0.11.0 (in Arbeit, Phase 5: Betrieb)
Version A 0.11.0, Paket 1.0.0-a.0.11.0, Android 1001100 (Weisung P5-8). Ein Update von A 0.10.0 behält den Lernstand.
- Welle 1, Sicherung: Optionen „Sicherung“ mit „Sicherung erstellen“ und „Sicherung einspielen“ (Vorschau, Zusammenführen oder „Alles ersetzen“ mit zwei Rückfragen), „Löschen und zurücksetzen“ und am PC „Datenbank“. Vor jedem Ersetzen entsteht eine Kopie unter `sicherungen/`.
- Welle 2, Diagnose: Optionen „Diagnose und Werkzeuge“ mit „Problem melden“ (Bericht ohne Benutzerpfade und ohne Zugangsdaten, kopieren oder speichern), Leistungsmessung mit Messdatei, am PC die Hänger-Diagnose und eine Sperre gegen einen zweiten gleichzeitigen Programmstart.
- Welle 3, Update im Programm: Optionen „Updates“ mit „Nach Updates suchen“ und dem Schalter „Beim Start automatisch nach Updates suchen“. Gibt es eine neuere Version, zeigt das Fenster „Update verfügbar“ die Neuerungen. Am PC lädt „Jetzt aktualisieren“ das Update (Größe und SHA-256-Prüfsumme werden geprüft), legt vorher eine Kopie des Lernstands unter `sicherungen/vor_update_*.db` an und startet das Programm danach neu; läuft das Programm nicht als installierte Anwendung, führt „Zur Download-Seite“ zum Release. Am Handy öffnet „Herunterladen“ die neue App-Datei im Browser.
- Kam ein Update nicht an, meldet der nächste Start einmal „Update nicht abgeschlossen“ mit Grund, Tipp und dem Pfad von `update.log`; jeder Schritt des Updates steht in `update.log` (auch im Problembericht).
- Update, Sicherung einspielen, Übernahme und Abgleich laufen nie gleichzeitig. Gesucht wird nur nach veröffentlichten Versionen (keine Vorab-Versionen); die Reihenfolge ist A vor B vor 1.0.
- Der Hilfetext der Hänger-Diagnose nennt „Vorladen“ nicht mehr (gibt es in dieser Linie nicht, Sammelliste 71).
- Start ohne Bedienung zeigt die neuen Ansichten in allen Schriftstufen, Größen und 72 Farbwelten.

## A 0.10.0 (in Arbeit, Phase 4: Prüfungsbereiche)
Version A 0.10.0, Paket 1.0.0-a.0.10.0, Android 1001000 (Weisung P4-16). Ein Update von A 0.9.0 behält den Lernstand.
- Neue Lernseiten „AP1-Szenarien“, „AP2-Szenarien“ und „Testprojekt“ (bisher „Kommt in einer späteren Ausbaustufe“): Liste mit Status-Punkt, Suche, Themen- und Statusfilter, Blättern, Aufgabe mit eigenem Lösungsfeld, Musterlösung aufdecken und „Gewusst“/„Nicht gewusst“. Jede Bewertung wird genau einmal gespeichert, wie in Python 0.63.2.
- Neue Seite „Notizblock“: Lernstand je Bereich, Filter, Suche und Einträge mit Musterantwort zum Aufklappen.
- Klausursimulation im Prüfungstrainer: Prüfung wählen, laufende Prüfung mit Countdown, WiSo-Teil, Abbrechen und Abgeben mit Rückfrage, Bewertung mit Kriterien und Punktvorschlag, Ergebnis mit schwachen Themen und „Gesamtergebnis“. Eine laufende Prüfung bleibt nach dem Beenden erhalten; der Abschluss wird in einem Schritt gespeichert (alles oder nichts).
- Neue Seite „Abschlussprojekt“ mit sechs Reitern: Projekt anlegen, wählen und löschen, Vorlage aus dem Testprojekt, automatisches Speichern nach dem Tippen, Export als Text und als PDF.
- Neue Seite „Hilfe“ (16 Themen und 5 Seiten, auch in der Suche) und ein Rundgang beim ersten Start mit „Jetzt einrichten“ (Name, Rahmenplan, Prüfungstermine). Die Ausbildungsfrage erscheint beim Start, solange keine Ausbildung gewählt ist; ein Wechsel der Ausbildung zeigt einen Hinweis, auch auf anderen Geräten nach dem Abgleich.
- Optionen: neue Bereiche „Rundgang und Hilfe“ und „Lerninhalte > Rahmenplan“.
- Start ohne Bedienung zeigt alle neuen Ansichten in allen Schriftstufen, Größen und 72 Farbwelten. Ein Messwert über der Grenze wird bis zu 3 Mal gemessen; ist der Start-Test rot, folgt ein 2. Lauf (rot nur, wenn derselbe Punkt in beiden Läufen rot ist).

## A 0.9.0 (in Arbeit, Phase 3: Rechner, Welle 4)
Version A 0.9.0, Paket 1.0.0-a.0.9.0, Android 1000900 (Weisung P3-24):
- Neue Rechner auf der Seite „Rechner“, je mit „Rechenweg anzeigen“ und eigener Aufgabenart im Trainer, gerechnet wie in Python 0.63.2 (Vergleichswerte G28 bis G31):
  - „Datenmengen“: Datenmengen umrechnen (Trainer „Datenmengen“).
  - „Übertragung“: Übertragungsdauer aus Datenmenge und Geschwindigkeit (Trainer „Übertragungsdauer“).
  - „Bild und Video“: Speicherbedarf von Bildern und Videos, Ergebnis lässt sich in „Übertragung“ übernehmen (Trainer „Bild und Video“).
  - „WiSo“: sechs Rechner (Bezug, Verkauf, Deckungsbeitrag, Abschreibung, Zinsen, Amortisation), Geldbeträge genau auf den Cent (Trainer-Bereich „WiSo“).
- In allen Prozentfeldern des WiSo-Rechners sind höchstens 2 Nachkommastellen erlaubt; sonst erscheint der rote Hinweis „Bitte höchstens 2 Nachkommastellen eingeben: …“ (Weisung P3-24). Der Trainer bleibt unverändert.
- Start ohne Bedienung zeigt die neuen Rechner und Trainer-Arten in allen Schriftstufen, Größen und 72 Farbwelten und misst Berechnen, Rechenweg und Übernehmen.

## A 0.8.0 (in Arbeit, Phase 3: Rechner, Welle 3)
Version A 0.8.0, Paket 1.0.0-a.0.8.0, Android 1000800 (Weisung P3-12):
- Der Reiter „Trainer“ der Rechner-Seite (bisher „Kommt in einer späteren Ausbaustufe“) ist gebaut: der Rechen-Trainer wie in Python 0.63.2 mit sechs Aufgabenarten (IPv4-Subnetz, VLSM, Binär/Hex/Dezimal, IPv6-Schreibweise, Netz aufteilen, Nach Hostbedarf), drei Schwierigkeiten und Runden zu 10 Aufgaben. Aufgaben, Lösungen, Rechenwege und die Prüfung der Antworten sind dieselben wie in Python (Vergleichswerte G27).
- Jede geprüfte Aufgabe wird genau einmal gespeichert, auch mit leeren Feldern (dann als falsch). „Nächste Aufgabe“, „Auswertung“ und „Runde starten“ speichern nichts. Unter „Runde starten“ steht „bisher … Aufgaben, … richtig“ über alle Arten; die Zeile wird beim ersten Öffnen des Reiters und am Ende einer Runde neu gelesen. Gelöste Aufgaben zählen wie in Python im Dashboard und im Fortschritt mit.
- Nach jedem Prüfen wird auf PC und Handy der Abgleich angestoßen (Python stößt ihn nur am Handy an).
- Bewusste Abweichung von Python: Eine Eingabe mit mehr als 4 300 Ziffern gilt als falsch und wird als falsch gespeichert (Python bricht dort mit einem Fehler ab und speichert nichts).
- Ohne laufende Runde ist der Knopf „Prüfen“ auf PC und Handy gesperrt (Python blendet ihn am Handy aus). Am schmalen Aufbau (Handy) erscheint der Rechenweg in der schmalen Fassung; wird das Fenster mitten in einer Runde schmaler oder breiter, bleibt die Runde und die nächste Prüfung zeigt den passenden Rechenweg.
- Passt in einem Ergebniskasten eine Zeile auch nach dem Umbruch nicht, steht darunter „→ wischen“ (wie am Handy in Python, jetzt auf PC und Handy).
- Start ohne Bedienung zeigt den Trainer in neun weiteren Ansichten (ohne zu speichern) in allen Schriftstufen, Größen und 72 Farbwelten und misst Reiter, „Runde starten“, „Prüfen“ und „Nächste Aufgabe“.

## A 0.7.0 (in Arbeit, Phase 3: Rechner, Welle 2)
Version A 0.7.0, Paket 1.0.0-a.0.7.0, Android 1000700 (Weisung P3-4):
- Welle 1 (ohne Oberfläche, ohne Versionssprung): Rechenkern wie in Python 0.63.2 für Subnetting IPv4 und IPv6 (Netzdaten, Netz aufteilen mit Seiten, Hostbedarf), RAID, Bildschirm-Datenmenge und USV-Kapazität mit Übungsaufgaben und Rechenwegen (Vergleichswerte G24 bis G26).
- Die Seite „Rechner“ (bisher Platzhalter) ist gebaut: Subnetting mit IPv4/IPv6 und den Ansichten Netzdaten, Netz aufteilen (Blättern, „Zur Seite“) und Hostbedarf, RAID-Kapazität, Bildschirm-Datenmenge und USV-Kapazität mit Bild (Last, USV mit Auslastung, Akku, Laufzeitbalken, Empfehlung). Jede Karte hat „Rechenweg anzeigen“. Der Reiter „Trainer“ zeigt „Kommt in einer späteren Ausbaustufe“ bis Welle 3.
- Ergebnisse stehen in der Schrift JetBrains Mono 2.304 (im Programm enthalten, auf allen Systemen gleich, Lizenz SIL OFL 1.1 unter „Hinweise zu Fremdbestandteilen“). Zeilen werden wie in Python an die Breite des Kastens angepasst; am Handy gelten die schmalen Fassungen der Berichte und Rechenwege.
- Eine falsche Eingabe zeigt auf PC und Handy einen roten Hinweis mit dem Text der Meldung unter dem Knopf; der Ergebniskasten wird geleert. Es öffnet sich kein Fenster (Python zeigt am PC ein Fenster „Ungültige Eingabe“).
- Die Texte der Rechner-Seite stehen als eine gemeinsame Liste für PC und Handy im Programm; ein Test vergleicht sie mit Python.
- Start ohne Bedienung misst den Wechsel IPv4/IPv6, das Aufteilen in 2^32 und 2^64 Subnetze (erste und letzte Seite), den Hostbedarf mit 12 Zeilen und den Rechenweg, prüft die Schrift (i, W und 0 gleich breit) und die Rechner-Ansichten in allen Schriftstufen, Größen und 72 Farbwelten.

## A 0.6.0 (in Arbeit, Phase 2: Lernkern, Welle 5)
Version A 0.6.0, Paket 1.0.0-a.0.6.0, Android 1000600 (Weisung P2-14):
- PC und Handy zeigen dieselben Wörter (Sammelliste 13, Wortwahl Nico 21.10.): Die Aktivitäten im Dashboard nennen das Datum auf beiden Geräten deutsch („21.10.2026 05:57“) und zeigen den Text ungekürzt; der Untertitel des Abgleichs lautet überall „über ein privates GitHub-Repository“. Unterschiede gibt es nur noch, wo eine Funktion nur auf einem Gerät existiert oder der Aufbau nach Breite wechselt (feste Liste, ein Test wacht darüber).
- Optionen > Eigene Farben: Die Regler zeigen wieder eine farbige Spur wie in Python 0.63.2. Die Spur zeigt, welche Farbe beim Schieben entsteht; der Knopf ist hell oder dunkel, je nachdem, was sich an seiner Stelle besser abhebt (Vergleichswerte G23).
- Neu gegenüber A 0.5.0 (wie Python): Mit der Tastatur läuft der Farbton im Kreis (von 359° weiter auf 0°, von 0° zurück auf 359°). Gespeichert werden weiter nur Werte von 0 bis 359.
- Start ohne Bedienung misst das Neuzeichnen beim Ziehen eines Farbreglers (Grenze 150 ms für den ersten Schritt, 100 ms ab dem zweiten).

## A 0.5.0 (in Arbeit, Phase 2: Lernkern, Welle 4)
Version A 0.5.0, Paket 1.0.0-a.0.5.0, Android 1000500 (Weisung P2-11):
- Optionen > Sicherung: „Sicherung für die alte App erstellen“. Die Datei (`.fisisicherung`) liest die alte Python-Version 0.63.2 über „Sicherung zusammenführen“ ein; der Lernstand hier wird nur gelesen, in einem Zug, sodass alle Teile zum selben Stand gehören. Gespeichert wird über eine Hilfsdatei und eine Probe; am Handy erst im App-Ordner, dann an den gewählten Ort. Wortlaut nach Weisung P2-11 (Vergleichswerte G21, Beleg mit Python in der CI).
- Kern des Abgleichs PC ↔ Handy über ein privates GitHub-Repository wie in Python (Zusammenführen, Löschmarken, Uhrabweichung, bis zu drei Versuche bei gleichzeitigem Schreiben). Vor jeder Änderung an vorhandenen Einträgen und vor dem ersten Abgleich entsteht eine Kopie `sicherungen/vor_abgleich_<Datum_Uhrzeit>.db`; gelingt sie nicht, wird nichts verändert. Der Zugangsschlüssel erscheint nie in Fehlerdatei, Sicherung oder Meldung.
- Optionen > „Abgleich PC und Handy“ (Weisung P2-12): Repository und Zugangsschlüssel eintragen, „Speichern und abgleichen“ mit Ergebnis oder Fehler in einer Zeile darunter, Schalter „Automatisch abgleichen (beim Start, nach dem Lernen und beim Verlassen der App)“. Automatisch wird am PC 1,5 s nach dem Start, 60 s nach dem Lernen und beim Beenden abgeglichen, am Handy beim Start, 30 s nach dem Lernen und beim Verlassen der App. Texte wie in Python 0.63.2; ein unerwarteter Fehler zeigt nur „Unerwarteter Fehler beim Abgleich.“
- Während des Hochladens ist der Lernstand nicht gesperrt: Antworten, die man während eines Abgleichs gibt, werden sofort gespeichert.
- Läuft gerade ein Abgleich oder eine Übernahme, lehnen „Lernstand übernehmen“ und „Sicherung für die alte App erstellen“ mit einem Hinweis ab, statt zu warten.
- Übernahme, Abgleich und Sicherung für die alte App laufen nie gleichzeitig.

## A 0.4.0 (in Arbeit, Phase 2: Lernkern, Welle 3)
Version A 0.4.0, Paket 1.0.0-a.0.4.0, Android 1000400 (Weisung P2-7):
- Fortschritt (nur lesend) wie in Python: Kacheln „Test-Sessions“, „Durchschnitt“, „Bestes Ergebnis“; „Aufgaben pro Tag“ mit Tagesziel als Linie und „Richtig und falsch pro Tag“ für 7 oder 30 Tage; „Ergebnisse im Prüfungstrainer“; „Historie der Prüfungssessions“ und „Prüfungen (Klausursimulation)“ (aus Python übernommene Klausuren nur zur Anzeige); schwache Themen der letzten Prüfung mit „Jetzt üben“. Gerundet wird überall wie Python (Vergleichswerte G18).
- Rahmenplan-Abdeckung mit Ansicht „Rahmenplan“ (Filter Alle, AP1, Konzeption, Netzwerke, Projekt, WiSo) und „Lernfeld“, Zeilen zum Aufklappen und „Jetzt üben“ je Punkt bzw. Lernthema. „Jetzt üben“ übt erst die Prüfungsfragen in fester Reihenfolge und fragt danach „Weiter üben“ für die Karteikarten zum selben Thema.
- Suche wie in Python: Optionen, Karteikarten, Prüfungsfragen, AP2- und AP1-Szenarien in dieser Reihenfolge, höchstens 60 Zeilen, Groß-/Kleinschreibung wie Python (Vergleichswerte G19). Der Suchtext wird einmal je Programmstart im Hintergrund vorbereitet; eine neue Suche bricht die alte ab. Ein Treffer in den Optionen klappt den passenden Bereich auf, ein Treffer bei Karteikarten oder Prüfungsfragen springt dorthin. Strg+F öffnet die Suche.
- Bewusste Abweichung von Python (Weisung P2-8, Sammelliste 22): Erfolgsquote und jede Anzeige „% richtig“ werden bei 100 % gekappt, und „X von Y richtig“ zeigt nie mehr richtige als gestellte Antworten. Python zeigt bei kaputten oder fremden Daten Werte über 100 %; echte Daten sind davon nicht betroffen.
- Am Handy wird in der Rahmenplan-Abdeckung ein sehr langes Wort bei großer Schrift etwas kleiner gesetzt, damit es nicht mitten im Wort umbricht.
- Start ohne Bedienung prüft die neuen Seiten in allen Schriftstufen, Fenstergrößen und 72 Farbwelten und misst die Suche „Subnetz“ und die Fälligkeit bei 100 000 Antworten; das Lesen der Antworten für die Fälligkeit ist dafür schneller geworden (gleiches Ergebnis).

## A 0.3.0 (in Arbeit, Phase 2: Lernkern)
Welle 1 (Kern ohne Oberfläche, ohne Versionssprung, Weisung P2-2):
- Lernlogik wie in Python: Lernstatus je Karte und Frage, Wiederholungsplan, bevorzugte Reihenfolge nach Rahmenplan und Prüfungstrainer (Vergleichswerte G15, G16, G17).
- Antworten werden wie in Python gespeichert, mit Uhrzeit und Zeitzone; ein Schreibfehler ändert den Lernstand nicht.
- Übernahme eines alten Lernstands (Sicherung `.fisisicherung`, Abgleich-Datei `lernstand.json.gz`, alte Datenbank der Python-Version, nur lesend): zusammenführen wie Python, vorher automatische Kopie im Ordner `sicherungen`, beliebig oft wiederholbar (Vergleichswerte G20).

Welle 2 (Oberfläche, Version A 0.3.0, Paket 1.0.0-a.0.3.0, Android 1000300):
- Karteikarten: Fachbereich, Thema, Status und drei Modi (Freitext, Multiple Choice, Aufdecken) wie in Python; Texte zeichengleich (Vergleichswerte G22), lange Themennamen brechen auch am Handy um.
- Prüfungstrainer, Art „Übung“: Fragenanzahl, Themen, Zeit, Auswertung mit Hinweis unter dem Ergebnis; Reihenfolge der Antworten wie in Python. Die Art „Prüfung“ kommt in einer späteren Welle.
- Optionen > Sicherung: „Lernstand übernehmen“ mit Vorschau (rechnet nur auf einer Kopie im Arbeitsspeicher und ändert nichts), Hinweis auf die automatische Kopie im Ordner `sicherungen` und Ergebnis; Wortlaut nach Weisung P2-4.
- Dashboard: „Jetzt wiederholen“ auf PC und Handy wie in Python. Am PC steht der Knopf immer da und ist ohne fällige Aufgaben gesperrt, am Handy erscheint er nur mit fälligen Aufgaben. Ein Klick übt zuerst die fälligen Karteikarten, dann die fälligen Prüfungstrainer-Fragen; ist nichts fällig, erscheint „Heute ist nichts mehr fällig.“
- Der Dateiname der Kopie im Ergebnis bricht nur am Handy nach „_“ um; am PC bleibt er unverändert und kopierbar.
- Die Rahmenplan-Zuordnung wird nach dem Start im Hintergrund vorbereitet, damit die erste Karte schnell erscheint.
- Start ohne Bedienung prüft zusätzlich die neuen Ansichten (Karteikarten in drei Modi, Prüfungstrainer mit Frage und Ergebnis, Übernahme mit Vorschau, Ergebnis und Fehler, Rückfrage beim Abbrechen) in allen Schriftstufen und Fenstergrößen sowie Layout und Kontrast in allen 72 Farbwelten.

## A 0.2.0 (in Arbeit, Phase 1: Kern und Oberfläche)
Welle 1 (Kern ohne Oberfläche; die Versionsnummer wird erst mit Welle 2 erhöht, Weisung P1-1):
- Lerninhalte als Datenmodell: Karteikarten, Quizfragen (mit den 54 automatisch erzeugten Aufgaben), AP2-/AP1-Szenarien, Testprojekte, Themen und Rahmenplan werden wie in Python geladen und geprüft; jeder Inhalt kennt seine Fachrichtung (ohne Angabe: Systemintegration). Geprüft gegen Vergleichswerte G12, ohne den Spielteil.
- Lernstand-Datenbank `lernplattform.db` mit denselben Tabellen und Spalten wie Python; Aufbau-Version als `PRAGMA user_version = 1`. Beschädigte, schreibgeschützte oder nicht erreichbare Datenbank: nichts wird geändert, eine klare Meldung erscheint. Geprüft gegen Vergleichswerte G11.
- Einstellungen `einstellungen.json` wie in Python: unbekannte Einträge bleiben erhalten, Speichern atomar, unter Linux/macOS nur für das eigene Konto lesbar (0600), beschädigte Datei wird als `einstellungen.defekt.json` aufgehoben und einmal gemeldet.
- Fehlerprotokoll `fehler.log` im Datenordner (höchstens 256 KB) ohne Zugangsschlüssel, Passwörter und Benutzernamen in Pfaden; PC und Handy schreiben unbehandelte Fehler hinein. Geprüft gegen Vergleichswerte G10.

Welle 2 (Oberfläche, Version A 0.2.0, Paket 1.0.0-a.0.2.0, Android 1000200):
- Einstellungen: Fehlt die Datei, gelten die Grundwerte und Speichern legt sie an. Lässt sich eine vorhandene Datei nicht lesen (gesperrt, keine Leserechte), gelten die Grundwerte nur zur Anzeige; es wird nichts geschrieben und „Speichern fehlgeschlagen“ erscheint (Auflage 3.1, bewusste Abweichung von Python).
- Design: 72 Farbwelten, Hell/Dunkel und eigene Farben (Regler, Vorschau, Kontrastwarnung, geprüft gegen Vergleichswerte G6b); fünf Schriftstufen wirken sofort ohne Neuaufbau, Überschriften wachsen nur bis zu einer Obergrenze.
- Navigation: ein Aufbau für PC und Handy. Breites Fenster mit Seitenleiste, schmales Fenster mit unterer Leiste (6 Einträge) und Sammelseite „Lernen“; die Grenze wächst mit der Schriftstufe (720 Punkte × Schriftfaktor), damit auch bei großer Schrift kein Wort mitten im Wort umbricht; Suche und Hilfe oben. Noch nicht gebaute Bereiche zeigen „Kommt in einer späteren Ausbaustufe“ (mit Umlaut). Alle Beschriftungen wie in Python (Vergleichswerte G9).
- Dashboard mit allen Karten; die Werte werden nur lesend aus `lernplattform.db` berechnet, im Hintergrund (Vergleichswerte G13), und bei jedem Öffnen neu, damit Änderungen am Tagesziel und ein neuer Tag sofort sichtbar sind. Fehlt die Datenbank, wird sie nicht angelegt. Der Untertitel „Auswahl zeigt die Themen“ fehlt, bis die Themen-Auswahl gebaut ist. Ist die Datenbank vorhanden, aber nicht lesbar, steht oben „Der Lernstand konnte nicht vollständig gelesen werden. Er wurde nicht verändert.“; ein Programmfehler dabei kommt mit seiner Art (ohne Lerndaten) ins Fehlerprotokoll
- Eigene Farben: der Satz zu den Vorlagen-Kacheln („setzt nur die Regler …“) steht wie in Python nur da, wenn eigene Farben gespeichert sind.
- Optionen: Optik, Tagesziel, Diagnose (Fehlerprotokoll ansehen und kopieren), Über das Programm (mit Lizenz und Fremdbibliotheken); übrige Bereiche mit Platzhalter.
- Optionen: unter der Schriftgröße steht „Gilt sofort und nur für dieses Gerät.“, unter dem Tagesziel „Gezählt werden bewertete Karteikarten, Prüfungstrainer-Fragen, Szenarien, Testprojekte und Trainer-Aufgaben.“ (Weisung P1-3: nur was C# heute schon hält).
- „Alte Sicherung prüfen“ und „Ergebnis kopieren“ stehen jetzt unter Optionen > Sicherung; die Prüfung selbst ist unverändert.
- Rechnen wie Python auf allen Systemen: Potenzen (`x ** y`, z. B. für Farbabstand und Kontrast der eigenen Farben und die Wissensanzeige im Dashboard) werden mit einem eigenen Nachbau der Linux-Funktion gerechnet, damit Windows, macOS, Linux und Android jedes Bit gleich wie die Python-Version treffen (Vergleichswerte G14).
- Lerninhalte sind ins Programm eingebettet und werden im Hintergrund geladen; die erste Ansicht wartet nicht darauf.
- Start ohne Bedienung (CI): öffnet jede Seite, wechselt Hell/Dunkel und Schriftstufen und prüft bei allen fünf Schriftstufen in drei festen Fenstergrößen (Handy 384 × 832, Grenze zum breiten Aufbau, PC 1360 × 880), dass kein Wort mitten im Wort umbricht und kein Knopf aus seiner Karte ragt; rot ab 1000 ms.

## A 0.1.0 (in Arbeit, Phase 0: Fundament)
- Neues Projekt in C# (.NET 10, Avalonia 12.1) mit fünf Teilen: Core, App, Desktop, Android, Tests.
- Zufall exakt wie in der Python-Version (Mersenne Twister mit Text-Startwerten und Spiel-Würfel), geprüft gegen Vergleichswerte.
- Lerninhalte, alte Lernstand-Datenbank und alte Sicherungsdatei werden gelesen, geprüft gegen Vergleichswerte aus der Python-Version.
- Die 72 Farbwelten (6 Grundfarben x 6 Hintergründe x Hell/Dunkel) werden wie in Python berechnet, geprüft gegen Vergleichswerte.
- Messseite für Spike A (nur Phase 0): misst Start, erstes Öffnen einer Seite, Wechsel Hell/Dunkel, alle 72 Farbwelten, Seitenwechsel und Arbeitsspeicher; Ergebnis per Knopf kopierbar.
- Messseite: Knopf „Alte Sicherung prüfen“ liest eine Kopie der Sicherung der alten App nur im Speicher und zeigt nur Zählwerte je Tabelle, Zusammenfassung, „Prüfsumme stimmt ja/nein“ und SHA-256; keine Namen, Pfade, Inhalte oder Fehlertexte (Auflagen Weisung CC P0-3).
- Updates am PC mit Velopack (Windows-Setup, Linux-AppImage, macOS). Die Paketversion ordnet A < B < 1.0 (A 0.1.0 = 1.0.0-a.0.1.0). Ein Rückschritt wird abgelehnt, der Datenordner bleibt bei jedem Update erhalten.
- Android-Versionscode und Anzeige werden aus Stufe und Version berechnet (A 0.1.0 = 1000100); die CI baut zusätzlich A 0.1.1 mit demselben Testschlüssel für die Update-Probe auf dem Handy.
- Screenreader-Probe (nur Phase 0): Seite mit Knopf, Textfeld, Liste, Kontrollkästchen und Reitern, alle mit Namen für NVDA, Orca und TalkBack.
- Linux: Startschalter `--software` (Zeichnen ohne Grafikkarte) und `--ohne-eingabemethode` als Ausweich, beschrieben im README und auf der Messseite; Standard bleibt das normale Zeichnen. AppImage zusätzlich als .tar.gz, damit das Ausführungsrecht erhalten bleibt.
- Messseite: Speicher-Dauertest (20 Durchgänge der ganzen Messung, Speicher nach jedem Durchgang).
- Nach der Abnahme von Phase 0: Messseite, Screenreader-Probe, Dauertest und Knopf „Update aus Ordner“ entfernt. „Alte Sicherung prüfen“ und „Ergebnis kopieren“ stehen jetzt auf der Startseite, die Prüfung selbst ist unverändert. Die CI startet das Programm weiter einmal ohne Bedienung und prüft das Update ohne Oberfläche.
