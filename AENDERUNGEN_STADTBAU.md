# Änderungen – Fachinformatiker Stadtbau

Das Stadtbau-Werkzeug ist ein eigenes Programm neben der Lernplattform (Windows-PC und Android-Tablet). Damit werden
Häuser und Innenräume der Spielstadt gebaut; die fertige Datei wird geprüft und in die Lernplattform eingebaut.

## S 0.85.0

Neu: eine Stadt für ein Inhaltspaket braucht nicht mehr alle Orte der ersten Stadt.

- In einer Stadt, die als Paket angelegt ist („Neue Stadt (Paket)“), bietet „Als Spielort festlegen“ jetzt den Bahnhof, die neue Arkadehalle sowie die Geschäfte, die Bank und das Amt an. Pflicht ist nur der Bahnhof; vorher verlangte die Prüfung alle Orte der ersten Stadt.
- Die Arkadehalle bekommt als Vorlage eine Spielhalle mit zwei Reihen Spielautomaten und einer Theke am Eingang. Sie lässt sich wie jeder Innenraum bearbeiten.
- In der ersten Stadt (leere Stadt ohne Paket) bleibt alles wie bisher: dort sind weiter alle Orte Pflicht.
- Alle Projekte, Städte und Einstellungen bleiben beim Update erhalten.

## S 0.84.1

Fehlerbehebung: Ein Haus drehen geht in 3D schneller.

- Nach dem Drehen eines Hauses rechnet das Werkzeug nur noch die Stadtteile neu, in denen sich wirklich etwas ändert. Vorher wechselten dabei oft Bäume in weit entfernten Teilen der Stadt ihre Form, und das Werkzeug musste diese Teile mit neu rechnen.
- Die Stadt sieht nach jeder Änderung genau so aus, als hätte man das Projekt frisch geöffnet.
- In der Stadt des Spiels sehen alle Bäume aus wie bisher. In der allerersten Fassung der Stadt und in der Probe-Karte haben die Bäume einer Sorte jetzt eine andere der vier Tannen-Formen.
- Alle Projekte, Städte und Einstellungen bleiben beim Update erhalten.

## S 0.84.0

Das ganze Werkzeug läuft jetzt in einem neuen Fenster, am PC und auf dem Android-Tablet. Karte, Grundriss, Listen, Quests, Einstellungen und die 3D-Ansicht sind ein Fenster.

- Alles aus dem bisherigen Fenster ist da, mit denselben Knöpfen, Wörtern und Tasten. „3D-Ansicht“, „In 3D bauen“, „Räume des Spiels“ und „Gebäude entwerfen“ schalten im selben Fenster in 3D um, gleich an der richtigen Stelle. Das bisherige Fenster, die bisherige 3D-Ansicht und die Wahl dazu in den Einstellungen gibt es nicht mehr.
- Alle Projekte, Städte, Gebäude, Blueprints, Sicherungen und Einstellungen bleiben beim Update erhalten und lassen sich weiter öffnen; an den Dateien ändert sich nichts.
- In 3D sind jetzt auch die fertigen Räume des Spiels zu sehen. Jahreszeit, Fest und Stadt wechseln ohne Neustart.
- In 3D gehen draußen und im Innenraum die Tasten wie auf der Karte und im Grundriss, zum Beispiel R zum Drehen, Entf zum Löschen, Strg+Z für Rückgängig und die Pfeile zum Verschieben. Die Leisten zum Bauen sind sofort da.
- Änderungen in 3D (setzen, drehen, verschieben, löschen) stehen etwas schneller im Bild. Auch bis die Stadt nach dem Öffnen zu sehen ist, dauert es kürzer.
- Eine gewählte Fassadenfarbe ist jetzt wirklich zu sehen: Die Wand nimmt die Farbe an und behält ihre Struktur (Putz, Ziegel). Häuser ohne gewählte Farbe sehen aus wie vorher.
- Die hellen Leisten auf dem Dach des Kaufhauses fransen nicht mehr aus.
- In der Taskleiste und am Fenster steht das Symbol des Werkzeugs.
- Auf dem Tablet startet das Werkzeug gleich im Vollbild und quer. Ändert sich die Anzeigegröße des Tablets, passt sich das Fenster sofort an. Die Zurück-Taste führt aus der 3D-Ansicht zurück; sonst wirkt sie wie „Werkzeug beenden“. Updates sucht und installiert das Werkzeug wie bisher.
- Stürzt das Fenster auf dem Tablet ab, bleibt die App nicht hängen, sondern schließt sich.
- Das Werkzeug ist für Tablet und PC gedacht. Auf dem Tablet braucht es mindestens Android 7.

## S 0.83.0

Im neuen Godot-Fenster des Werkzeugs lässt sich jetzt in 3D bauen, entwerfen und einrichten, nicht nur ansehen.

- Bauen in 3D: Bäume, Wege, Straßen, Häuser und alles andere aus dem Katalog lassen sich im Godot-Fenster setzen, verschieben, drehen, kopieren und löschen, mit denselben Leisten und Wörtern wie in der bisherigen 3D-Ansicht. Nach jeder Änderung zeigt das Fenster die Stadt neu, genau so, als hätte man das Projekt frisch geöffnet.
- Auch Hügel malen, Laternen verteilen, Blueprints setzen und „Grenzen messen“ gehen im Godot-Fenster.
- „Gebäude entwerfen“ öffnet den Entwurf jetzt auch im Godot-Fenster: Teile setzen, Eingang festlegen und als Blueprint speichern; die Vorschau baut sich kurz nach jeder Änderung neu.
- Innenräume lassen sich im Godot-Fenster in 3D öffnen (Doppelklick auf ein Haus oder „In 3D ansehen“) und einrichten: Möbel aus dem Katalog setzen, wählen, verschieben, drehen, kopieren und löschen. Innenräume sind wie im Spiel immer hell, Wände zur Kamera werden halb durchsichtig.
- Im Godot-Fenster gibt es keine Spielfigur: die Kamera ist überall frei beweglich.
- Die Tür eines Gebäudes aus dem Editor lässt sich jetzt frei färben: neben Braun (Vorgabe), Schwarz, Weiß und Cremefarben auch Blau, Grau oder eine eigene Farbe mit den Reglern, wie bei Fassade, Dach und Rahmen. Die Farbe erscheint so auch in der Stadt; Projekte und Blueprints mit den neuen Farben brauchen diese Werkzeug-Version.
- Die bisherige 3D-Ansicht bleibt unverändert und ist weiter die Vorgabe. Das neue Fenster gibt es vorerst nur am PC.

## S 0.82.0

Erste Stufe des neuen Werkzeugs in Godot: die 3D-Ansicht kann die Stadt jetzt so zeigen wie das neue Spiel.

- Unter „Einstellungen“ gibt es den Punkt „Ansicht“ mit der Wahl „Ansicht: bisher“ (Vorgabe) und „Ansicht: Godot (Test)“. Mit „bisher“ bleibt alles wie heute.
- Mit „Godot (Test)“ öffnet der Reiter 3D-Ansicht ein eigenes Fenster, das die Stadt mit derselben Technik zeichnet wie das Spiel in der Lernplattform: gleiche Stadt, gleiche Kamera, Tag und Nacht. Oben im Fenster lassen sich jedes vorhandene Projekt und jede Fassung von Stadt 1 wählen und das Projekt speichern.
- Oben im Fenster lassen sich wie in der bisherigen Vorschau Tag oder Nacht, die Jahreszeit und ein Fest wählen. Beim Öffnen übernimmt das Fenster die Wahl aus der Vorschau des bisherigen Werkzeugs (Vorgabe: Tag, Sommer, kein Fest). Die Leiste wächst mit der Skalierung von Windows mit.
- Das Fenster zeigt alle Gebäude der Stadt wie die bisherige 3D-Ansicht, auch die, die im Spiel erst später dazukommen (zum Beispiel Lokschuppen, Gewerbehof und Filiale), und lädt alle Stadtteile.
- Das Fenster zeichnet die Stadt ohne Dunst, damit man beim Bauen auch in der Ferne alles klar sieht. Das Spiel behält seinen Dunst.
- Gespeichert wird genau wie im bisherigen Werkzeug: die Datei ist Byte für Byte dieselbe. Nach dem Schließen des Fensters öffnet das Werkzeug das Projekt neu.
- Bauen und Bearbeiten geht weiter nur im bisherigen Werkzeug. Das neue Fenster gibt es vorerst nur unter Windows.

## S 0.81.0

Neue Städte bekommen die neue Spieluhr der Lernplattform.

- Eine neue Stadt rechnet die Zeit wie Stadt 1 im Spiel: 13 Spielminuten je 105 Schritte, ein Spieltag von 7 bis 20 Uhr dauert so 15 Minuten reines Gehen. Die Anzeige der Laufzeiten rechnet ebenso.
- Städte mit dieser Uhr werden im neuen Dateiformat 8 gespeichert; ältere Werkzeuge melden dafür klar „neuere Formatversion“, statt die Uhr still falsch zu lesen. Bestehende Städte bleiben, wie sie sind.

## S 0.80.5

Die automatischen Laternen passen zu den Laternen im Spiel, das sie jetzt ganz hinten am Gehweg aufstellt.

- Beim Aufstellen prüft das Werkzeug den Platz, an dem die Laterne im Spiel wirklich steht. Zieht man eine Wohnstraße mit Bäumen auf beiden Seiten, bleiben dadurch alle Bäume stehen; die Laterne rückt ein Stück längs der Straße.
- Die 3D-Ansicht zeigt die Laternen an derselben Stelle wie das Spiel.

## S 0.80.4

Am Mac konnte das Werkzeug abstürzen, wenn es den Code einer Fachrichtungs-Quest zeigte.

- Der Code einer Quest (Lücke füllen, Zeile markieren) nutzt jetzt die mitgelieferte Festbreitenschrift statt einer Schrift des Systems, die nicht jeder Mac findet. Die Zeichen sehen dadurch etwas anders aus, die Bedienung bleibt gleich.

## S 0.80.3

Gleiche Bedienung wie S 0.80.2; die gemeinsame Zeichentechnik mit der Lernplattform ist auf dem neuen Stand.

- Die Zeichentechnik, die Werkzeug und Lernplattform teilen, kennt jetzt kleinere Grafikprogramme für Boden, Häuser und Bäume. Im Werkzeug ändert sich dadurch nichts Sichtbares.

## S 0.80.2

Gleiche Bedienung wie S 0.80.1; die gemeinsame Zeichentechnik mit der Lernplattform ist auf dem neuen Stand.

- Die Zeichentechnik, die Werkzeug und Lernplattform teilen, kennt jetzt mehrere Bilder gleichzeitig in Arbeit (für Vulkan). Im Werkzeug ändert sich dadurch nichts Sichtbares.

## S 0.80.1

Die 3D-Ansichten geben der Grafikkarte weniger Arbeit; das Bild bleibt gleich.

- Die Zeichenprogramme der Grafikkarte enthalten nur noch die Teile der aktuellen Jahreszeit, und draußen werden die Häuser vor dem Boden gezeichnet. Auf schwächeren Tablets laufen die 3D-Ansichten dadurch flüssiger.

## S 0.80.0

Das Werkzeug wählt Vulkan jetzt schon bei der ersten 3D-Ansicht nach dem Start.

- Die Prüfung, ob das Gerät sicher über Vulkan zeichnen kann, läuft sofort beim Start (bisher erst nach 20 Sekunden). Öffnet man vorher eine 3D-Ansicht, wartet sie kurz auf das Ergebnis (höchstens 15 Sekunden).
- Die Prüfung liest ihr Probebild erst zurück, wenn die Grafikkarte sicher fertig gezeichnet hat; auf manchen Tablets wurde Vulkan bisher fälschlich abgelehnt.

## S 0.79.0

Das Werkzeug kann über Vulkan zeichnen und öffnet seine 3D-Ansichten schneller.

- Auf Geräten, die Vulkan sicher beherrschen, zeichnet das Werkzeug seine 3D-Ansichten über Vulkan; bei einem Fehler zeichnet es mit OpenGL weiter.
- Die Zeichenprogramme für die Grafikkarte werden nur einmal je Start übersetzt. „Gebäude entwerfen“ und „Innenraum 3D“ öffnen sich nach der ersten 3D-Ansicht schneller.
- Die Filterung der Oberflächen richtet sich nach der Grafikstufe, die feine Tiefenstruktur zeichnet das Werkzeug nur in der Nähe.

## S 0.78.0

Das Werkzeug baut neue Städte auf der Stadt auf, die das Spiel gerade zeigt, und der Pinsel kann jetzt auch Senken mit Wasser malen.

- Ein neues Projekt aus Stadt 1 beginnt jetzt mit genau der Stadt, die im Spiel zu sehen ist (mit den gemalten Hügeln). Ältere Projekte öffnen sich weiter mit ihrer eigenen Stadt und werden dabei nicht umgeschrieben. Ein Hinweis nennt das und bietet einen Knopf, um ein neues Projekt aus der Stadt des Spiels anzulegen.
- Der Pinsel „Senken“ gräbt jetzt auch unter die Wiese. Eine Senke füllt sich bis zu einem festen Wasserstand mit Wasser, am Rand liegt Kies.
- Eine Straße über einer Senke wird von selbst zur Brücke mit Platte, offenem Geländer und Bogen. Unter einer Straße darf gesenkt werden, gehoben wird dort weiterhin nicht.
- Die Spielfigur geht über die Brücke und nie ins Wasser.
- Die 3D-Ansicht zeigt die Jahreszeiten, das bewegte Wasser, Bitumen auf Flachdächern und die Fenster von Bank und Amt wie das Spiel.
- Die 3D-Ansicht zeigt die Türen, Wege und Fensterkästen wie das Spiel: an jedem Haus nur die Tür zum Weg, die blauen Kästen der Betriebswerkstatt auf der Wand. Die Stadt-Datei bleibt dabei unverändert.
- Projekte und Export-Dateien mit einer Senke haben ein neues Format. Alle anderen behalten ihr bisheriges Format und öffnen sich wie bisher.

## S 0.77.0

Häuser und Räume bekommen echte Oberflächen wie im Spiel der Lernplattform, und das Werkzeug rechnet beim Export das Licht der Stadt.

- Für jedes Haus lässt sich der Wand eine Oberfläche zuweisen (zum Beispiel Putz oder Backstein) und einem schrägen Dach Ziegel, für jeden Raum der Boden (Teppich, Fliesen, Holz, Beton). Dächer ohne gewählte Ziegel behalten ihre Farbe. Die 3D-Ansicht zeigt alles genau so wie das Spiel.
- Beim Export rechnet das Werkzeug das Licht der Stadt (weiche Schatten der Häuser, dunklere Wandfüße) und legt es in die Export-Datei. Das Spiel zeichnet dann genau dieses Licht.
- Auf Rechnern ohne eigenen Grafikchip zeigt die 3D-Ansicht wie das Spiel die glatten Farben, damit sie flüssig bleibt. Die gewählten Oberflächen bleiben im Projekt gespeichert.
- Wege zu neu gesetzten Türen liegen am Boden und schweben nicht mehr über dem Sockel des Hauses.
- An Teichen und am Fluss liegt wie im Spiel ein heller Kiesrand, die Tannen flackern nicht mehr.
- Projekte und Export-Dateien haben ein neues Format mit der Wahl der Oberflächen. Ältere Projekte und Dateien öffnen sich weiter und bleiben unverändert, bis sie neu gespeichert werden.

## S 0.76.0

Die 3D-Ansicht nutzt dieselbe Zeichenfläche wie das Spiel der Lernplattform; diese wurde für gleichmäßigere Bilder angepasst.

- Muss ein Bild nachgeholt werden, beginnt es jetzt erst mit dem nächsten Takt des Bildschirms und nicht mitten zwischen zwei Takten. So entstehen auf Bildschirmen mit 120 Hz keine zusätzlichen Bilder mehr.
- Der Messbericht nennt bei einem langsamen Bild, welcher Schritt der Bedienung es aufgehalten hat.
- Am Bild, an Projekten und Export-Dateien ändert sich nichts.

## S 0.75.0

Die 3D-Ansicht lässt wie das Spiel der Lernplattform weg, was ganz hinter einem Haus liegt. Das Bild bleibt dabei genau gleich.

- Die Anzeige der Grenzen für Dreiecke und Aufrufe zählt weiter so, als würde alles gezeichnet. Eine Stadt, die heute in die Grenzen passt, passt also auch auf jedem Gerät ohne Verdeckung.
- Projekte und Export-Dateien bleiben genau gleich.

## S 0.74.0

Die 3D-Ansicht wird wie im Spiel der Lernplattform in einem eigenen Arbeitsstrang gezeichnet, wo der Rechner das kann (Linux und Android-Tablet). Die Bedienung muss dadurch nicht auf das Bild warten.

- Gibt es beim Zeichnen im eigenen Strang einen Fehler, schaltet das Werkzeug von selbst auf den bisherigen Weg zurück.
- Die Bilder der 3D-Ansicht sind genau gleich wie vorher. Projekte und Export-Dateien bleiben genau gleich.

## S 0.73.0

Die 3D-Ansicht ist intern neu geordnet, genau wie im Spiel der Lernplattform: jedes Bild wird erst ganz berechnet und danach in einem eigenen Schritt gezeichnet.

- Die Bilder der 3D-Ansicht sind genau gleich wie vorher. Projekte und Export-Dateien bleiben genau gleich.

## S 0.72.0

Die Textdatei „Gerät und Hardware“, die „An CC senden“ neben die Stadt-Datei legt, ist jetzt auch am Windows-PC vollständig.

- Sie nennt die echte Zahl der Prozessorkerne, den Bildschirm mit Bildpunkten, Skalierung, Bildrate in Hz, Lage und Zahl der Bildschirme sowie „Netzbetrieb, kein Akku“ oder den Akkustand mit Energiesparmodus.
- Das System heißt wie unter Windows üblich, zum Beispiel „Windows 11 (Build 26300)“. Steht beim Hersteller nur ein Platzhalter wie „System Product Name“, stehen Hersteller und Name des Mainboards da.
- Am Mac und unter Linux nennt sie das System mit Namen (macOS, Name der Linux-Verteilung), den freien Speicher und den Bildschirm; in einer virtuellen Maschine steht das dabei.
- In der 3D-Ansicht drehen sich Autos und Busse in Kurven gleichmäßig statt ruckweise; ihre Wege bleiben gleich.
- Festdekoration in Innenräumen erscheint wie in der Lernplattform: nicht mehr in der eigenen Wohnung, ohne Schneemänner und Festlaternen, mit Blick in den Raum und Abstand zu Regalen und Kassen.
- Seriennummern und Geräte-Kennungen stehen weiterhin nie darin. Projekte und Export-Dateien bleiben genau gleich.

## S 0.71.0

Die Textdatei „Gerät und Hardware“, die „An CC senden“ neben die Stadt-Datei legt, ist auf Android-Tablets jetzt vollständig.

- Sie nennt den Chip des Prozessors, die Zahl der Kerne und den höchsten Takt je Kerngruppe, den freien Speicher mit Gesamtgröße, den Bildschirm mit Bildpunkten, Dichte, aktueller und höchster Bildrate und Schriftgröße des Systems.
- Neu ist die Zeile „Energie“: Energiesparmodus, Wärmestufe, Akkustand und ob das Gerät lädt. Am PC steht dort „unbekannt“, der freie Speicher zeigt dort zusätzlich die Gesamtgröße.
- Gerätename, Seriennummer und Geräte-Kennung stehen weiterhin nie darin. Projekte und Export-Dateien bleiben genau gleich.

## S 0.70.0

Im Reiter „Quests“ stehen jetzt auch die Quests der Fachrichtungen Anwendungsentwicklung (FIAE), Daten- und Prozessanalyse (FIDP) und Digitale Vernetzung (FIDV), genau so, wie das Spiel sie spielt.

- Jede Quest in der Liste trägt rechts eine Marke: FISI, FIAE, FIDP, FIDV oder „alle“ für die gemeinsamen Quests, die jede Fachrichtung spielt.
- Unter „Ort“ gibt es den neuen Filter „Fachrichtung“. Die Zeile über der Liste zählt die Quests je Fachrichtung; mit Filter zeigt sie, wie viele aus dem Paket kommen und wie viele gemeinsam sind.
- Quests aus einem Fachrichtungs-Paket lassen sich ansehen, aber nicht ändern: bei „Lücke füllen“ mit dem Code samt Zeilennummern und je Lücke der Auswahl und der richtigen Antwort, entsprechend bei „Reihenfolge“, „Zeile markieren“ und „Tabelle ausfüllen“.
- Die Fachrichtungs-Pakete holt das Werkzeug beim ersten Öffnen des Reiters selbst von denselben Stellen wie die Lernplattform und prüft sie genauso. Was schon geladen ist, steht sofort da; ohne Netz bleibt der letzte Stand.
- „An CC senden“ legt neben die Stadt-Datei eine kleine Textdatei mit Gerät und Hardware (Modell, System, Prozessor, Speicher, Grafik, Bildschirm). Namen von Rechner und Benutzer, Seriennummern und Adressen stehen nie darin.
- Projekte und Export-Dateien bleiben genau gleich.

## S 0.69.1

Eine neue Stadt als Paket darf nicht mehr „si“, „ae“, „dpa“ oder „dv“ heißen. Diese Kürzel gehören künftig den Spielaufgaben der Fachrichtungen.

- Wählst du beim Anlegen einer Paket-Stadt einen dieser Namen, sagt das Werkzeug wie bei „stadt1“, dass die Kennung schon vergeben ist.
- Sonst ändert sich nichts; Projekte und Export-Dateien bleiben genau gleich.

## S 0.69.0

Das Werkzeug baut die Stadt nach jedem Schritt nur noch einmal für die Prüfung und die Laufzeiten zusammen. Anzeige und Ergebnisse bleiben genau gleich.

- Die Laufzeiten (zu Fuß und mit dem Bus) nehmen die Stadt, die die Prüfung draußen gerade gebaut hat, statt sie selbst noch einmal zu bauen. Genommen wird sie nur, wenn sie genau zu demselben Stand gehört; sonst bauen die Laufzeiten wie bisher selbst.
- Auf der großen Testkarte (256 × 256) ist der erste Schritt nach dem Öffnen rund 3 Sekunden statt rund 8 Sekunden fertig. Danach dauert ein Schritt bis zur fertigen Prüfung, zu den fertigen Grenzen und Laufzeiten auf dem Prüfrechner rund 1,1 bis 1,3 Sekunden statt rund 1,3 bis 1,5 Sekunden. Unter 1 Sekunde kommt es auf dem Prüfrechner noch nicht. Bei Stadt 1 bleibt es so schnell wie bisher (rund ein Drittel Sekunde).
- Die Funde der Prüfung, die Grenzen, die Laufzeiten und alles Angezeigte sind genau gleich wie bisher. Vor dem Export prüft das Werkzeug wie bisher alles ganz neu. Projekte und Export-Dateien bleiben genau gleich.

## S 0.68.0

Bei großen Städten ist das Werkzeug nach jedem Schritt noch einmal deutlich schneller fertig. Anzeige und Ergebnisse bleiben genau gleich.

- Die Grenzen (Dreiecke und Aufrufe je Stadtteil) merken sich jeden Stadtteil. Nach einem Schritt wird nur ein Stadtteil neu gerechnet, in dem sich etwas geändert hat; alle anderen kommen aus dem Gemerkten. Auf der großen Testkarte sind das nach dem Verschieben einiger Dinge meist nur ein Viertel der Stadtteile.
- Die Prüfung draußen rechnet auf großen Karten ihre Teile gleichzeitig (zum Beispiel Kurven, Gleise, Wasser, Haltestellen) und setzt die Funde danach in der gewohnten Reihenfolge zusammen.
- Die Fußwege für die Laufzeiten werden je Startpunkt zu allen Zielen auf einmal gesucht.
- Auf der großen Testkarte (256 × 256) dauert ein Schritt bis zur fertigen Prüfung, zu den fertigen Grenzen und Laufzeiten auf dem Prüfrechner jetzt rund 1,3 bis 1,7 Sekunden statt rund 2,5 bis 3,5 Sekunden. Auf einem schnelleren PC mit mehr Kernen geht es entsprechend schneller. Bei Stadt 1 bleibt es so schnell wie bisher (rund eine halbe Sekunde).
- Die Funde der Prüfung, die Grenzen, die Laufzeiten und alles Angezeigte sind genau gleich wie bisher. Vor dem Export prüft das Werkzeug wie bisher alles ganz neu. Projekte und Export-Dateien bleiben genau gleich.

## S 0.67.0

Der Zug am Bahnhof wird jetzt wie die Autos für sich gezeichnet. Im Werkzeug steht er wie bisher am Bahnsteig; nachts leuchten jetzt seine Fenster, das Fenster in der Tür und die Scheinwerfer, tags sieht er genau gleich aus.

- Der Zug gehört nicht mehr zum festen Teil der Stadt, sondern zu dem, was sich bewegt (ein Aufruf für alle Wagen). In der Anzeige der Grenzen zählt er darum bei dem mit, was sich bewegt, mit einem eigenen Aufruf.
- Projekte und Export-Dateien bleiben genau gleich.

## S 0.66.0

Bei großen Städten ist das Werkzeug nach jedem Schritt deutlich schneller fertig. Anzeige und Ergebnisse bleiben genau gleich.

- Nach jedem Schritt prüft das Werkzeug die ganze Stadt draußen und rechnet die Grenzen (Dreiecke und Aufrufe) neu. Viele Regeln der Prüfung suchen jetzt nur noch in der Nähe einer Stelle, statt die ganze Stadt durchzugehen, zum Beispiel ob ein Haus auf einem Gleis steht, ob ein Gleis im Wasser liegt oder ob sich zwei Straßen schneiden.
- Auf der großen Testkarte (256 × 256) dauert ein Schritt bis zur fertigen Prüfung und zu den fertigen Grenzen am PC jetzt rund 2 Sekunden statt rund 6 Sekunden. Bei Stadt 1 war es schon vorher schnell und bleibt es.
- Die Funde der Prüfung, die Grenzen und alles Angezeigte sind genau gleich wie bisher. Projekte und Export-Dateien bleiben genau gleich.

## S 0.65.0

Die 3D-Ansicht kommt schneller auf den Bildschirm, weil ihr Bild nicht mehr für jedes Bild kopiert wird. Sie sieht genau gleich aus.

- Die 3D-Ansicht (draußen und in den Innenräumen) zeichnet jetzt abwechselnd in drei feste Bilder, und die Oberfläche zeigt das fertige Bild direkt. Bisher legte die Oberfläche für jedes Bild eine neue Fläche an und kopierte das ganze Bild hinein. Das ist derselbe Weg wie im Spiel der Lernplattform.
- Der neue Weg gilt auf dem Android-Tablet. Unter Windows zeichnet das Werkzeug vorerst wie bisher, weil die Grafik dort die Bilder nicht auf diese Art teilen kann; dort ändert sich nichts.
- Kann ein Gerät den neuen Weg nicht, zeichnet das Werkzeug von allein wie bisher; bei einem Fehler wechselt es für den Rest der Sitzung auf den bisherigen Weg, statt ein schwarzes Bild zu zeigen.
- Projekte und Export-Dateien bleiben genau gleich.

## S 0.64.0

Die Räume des Spiels lassen sich jetzt ändern: Möbel, Wände, Türen und die Größe des ganzen Hauses.

- Unter „Räume des Spiels ansehen“ hat jeder Raum rechts die Karte „Raum ändern“. Ist der Schalter „Ändern“ aus, siehst du den Raum genau wie im Spiel. Schaltest du ihn ein, bearbeitest du ihn wie einen eigenen Innenraum: Möbel verschieben, mit „Wand ziehen“ die Wände eines Raums oder des Flurs verschieben, mit „Tür setzen“ eine Tür verschieben oder breiter machen und mit „Raumgröße“ das ganze Haus breiter oder tiefer machen.
- Ein geänderter Raum trägt die Marke „geändert“, auch in der Liste links. „Zurück auf den Stand des Spiels“ nimmt alle Änderungen an einem Raum in einem Schritt zurück; „Rückgängig“ holt sie wieder.
- Darunter steht die Fundliste des Raums. Rot wird es, wenn die Tür nach draußen fehlt oder zugestellt ist, wenn ein Schreibtisch, der PC zu Hause, der Kleiderschrank oder der Platz einer Person nicht mehr erreichbar ist, wenn ein Flur schmaler als 1,80 m, eine Diele schmaler als 1,32 m oder eine Tür schmaler als 0,90 m ist oder wenn ein Raum aus dem Haus ragt. Tippst du einen Fund an, zeigt der Grundriss die Stelle mit einem roten Ring. Solange ein Fund rot ist, ist der Export gesperrt.
- In die Datei für das Spiel kommen nur die Räume, die du geändert hast. Ohne Änderung bleiben Projekt und Export-Datei genau wie bisher. Räume des Spiels ändern geht nur in einem Projekt auf der heutigen Stadt, nicht in einer neuen Stadt oder einer Paket-Stadt.
- Im Grundriss stehen die Namen der Räume und die Beschriftungen der Möbel jetzt ganz auf kleinen Schildern und überdecken sich nicht mehr.
- Ältere Projekte und Export-Dateien öffnet das Werkzeug wie bisher. Eine Datei aus einer neueren Fassung lehnt es mit einer klaren Meldung ab.

## S 0.63.0

Die Innenräume in der 3D-Ansicht haben jetzt Türen, genau wie im Spiel.

- Jeder Raum bekommt eine Tür mit Rahmen in der Wand. Offene Bereiche und breite Durchgänge (breiter als 2,5) bleiben ohne Tür. Der Ausgang ist eine geschlossene Tür.
- In der 3D-Ansicht des Werkzeugs öffnet die Figur jede Tür auf ihrem Weg von selbst, du musst nichts drücken. Im Spiel öffnet man sie mit F bzw. dem Knopf über dem linken Stick.
- Die Anzeige der Grenzen zählt die Türen mit (Rahmen, Ausgangstür und die Türblätter als ein eigener Aufruf).
- Deine Projekte und die Dateien für das Spiel bleiben, wie sie sind: Die Türen entstehen beim Bauen aus dem Grundriss, an der Datei ändert sich nichts.

## S 0.62.2

Eine kleine Pflege-Version für die Winter-Ansicht in 3D.

- Im Winter fasst die 3D-Ansicht gleiche Grasbüschel, Büsche, Steine und Bäume jetzt genauso zusammen wie im Sommer. Vorher bekam ein Stück je nach Drehung eine winzig andere Schneefarbe und wurde einzeln gezeichnet, auf verschiedenen Rechnern verschieden. Jetzt ist das Ergebnis auf jedem Rechner gleich.
- Die Stadt sieht aus wie vorher, und die Datei für das Spiel ist dieselbe.
- Das Werkzeug startet am PC schneller, und die Stadt ist beim ersten Mal schneller gebaut: Das Programm wird jetzt schon beim Packen übersetzt statt erst beim Start. Der Download wird dadurch etwas größer.
- Deine Projekte und die Dateien für das Spiel bleiben, wie sie sind.

## S 0.62.1

Eine kleine Pflege-Version: die automatische Probe des Werkzeugs wartet genauer auf die Prüfung.

- Nach einer Änderung an der Stadt wartet die eingebaute Probe jetzt immer auf die Prüfung, die nach der Änderung begonnen hat. Vorher konnte sie bei offener 3D-Ansicht selten das Ergebnis vom Stand davor lesen und einen Fehler melden, den es nicht gab.
- Für dich ändert sich beim Bauen nichts: Prüfung, Anzeige und 3D-Ansicht arbeiten wie bisher.
- Deine Projekte und die Dateien für das Spiel bleiben, wie sie sind.

## S 0.62.0

Das Werkzeug baut die Stadt für die 3D-Ansicht und die Prüfung zum Teil nebeneinander auf mehreren Prozessorkernen.

- Die Mittellinien der Straßen, die Wege für die Figur und die Vorbereitung gleicher Bäume, Büsche und Steine entstehen jetzt gleichzeitig statt nacheinander.
- Die Stadt sieht genau gleich aus wie vorher, und die Datei für das Spiel ist dieselbe.
- Deine Projekte und die Dateien für das Spiel bleiben, wie sie sind.

## S 0.61.1

Eine kleine Pflege-Version für das Tablet.

- Am Tablet startet das Werkzeug nicht mehr neu, wenn du zum Beispiel eine Tastatur anschließt, in die geteilte Ansicht wechselst oder eine andere Anzeigegröße einstellst; es läuft einfach weiter, und ein offenes Projekt bleibt offen.
- Eine neue Anzeigegröße übernimmt das Werkzeug sofort: Schrift und Knöpfe haben gleich die neue Größe.
- Deine Projekte und die Dateien für das Spiel bleiben, wie sie sind.

## S 0.61.0

Ein neues Projekt öffnet sich schneller, und das Werkzeug speichert noch sicherer.

- Beim Anlegen eines Projekts baut das Werkzeug im Katalog der Innenräume nur die aufgeklappte Gruppe gleich mit. Jede andere Gruppe erscheint, sobald du sie aufklappst, mit allen Knöpfen wie bisher.
- Beim Speichern schreibt das Werkzeug die Datei jetzt ganz auf den Datenträger, bevor es die alte ersetzt. So geht auch bei einem plötzlichen Stromausfall nichts verloren.
- Namen von Orten und Dateien vergleicht das Werkzeug jetzt auf jedem Gerät gleich, unabhängig von der Spracheinstellung.
- Ein Bild, das nicht an einer Wand hängt, steht in der 3D-Ansicht wie im Spiel auf einer Staffelei.
- Deine Projekte und die Dateien für das Spiel bleiben, wie sie sind.

## S 0.60.0

Im Werkzeug kannst du jetzt auch die Räume ansehen, die das Spiel aus seinen eigenen Daten baut.

- In den Innenräumen gibt es links unter der Wahl des Orts den Knopf „Räume des Spiels ansehen“. Dort wählst du jede Wohnung (Einzimmer-Apartment, Zweizimmer-Wohnung, Dreizimmer-Altbau, Loft), das Büro der Bitweiche, das Büro der eigenen Firma auf jeder Stufe, die Serverfarm, die Zweigstelle und jeden Kunden.
- Du siehst den Raum als Grundriss von oben oder mit „In 3D ansehen“ genau so wie im Spiel: dieselben Räume, Gänge, Türen, Möbel und Personen. Rechts stehen die Maße (Größe, Breite von Flur oder Diele, schmalste Innentür).
- Diese Räume lassen sich nur ansehen, nicht ändern. Deine Projekte und die Dateien für das Spiel bleiben, wie sie sind.

## S 0.59.0

Das Werkzeug zeigt die Innenräume jetzt genau so, wie das Spiel sie baut, auch mit den breiteren Fluren.

- Jeder Innenraum, den das Werkzeug zeigt (im Plan der Arbeitsorte für Quests und in der 3D-Ansicht), hat die breiteren Flure und Türen des Spiels: die Diele einer Wohnung 1,32 Meter, die anderen Flure mindestens 1,80 Meter, Türen mindestens 90 Zentimeter. Das gilt für das Büro der Bitweiche, die Kunden, die Serverfarm, die Wohnungen und die eigene Firma.
- Was du im Werkzeug baust oder änderst, kommt beim Einbau genau so ins Spiel. Ein Flur wird dabei nie ein zweites Mal breiter.
- Läden und Schalter sehen aus wie bisher. Deine Projekte und die Dateien für das Spiel bleiben, wie sie sind.

## S 0.58.0

Über der Karte ist jetzt viel mehr Platz: die Knöpfe sind kleiner, und was du gerade nicht brauchst, lässt sich einklappen.

- Die Knöpfe über der Karte stehen in einer schmalen Zeile: „Wählen“ (Einzeln oder Mehrere), „Einfügen“, „Werkzeuge“ (Maßband, Notiz, Plätze, Stadtteil-Namen) und „Anzeigen“ (Ebenen, Wärmekarte, Stadtteile; ein Häkchen zeigt, was an ist). Was gerade aktiv ist, steht im Knopf, zum Beispiel „Werkzeuge: Maßband“. Mit „‹“ klappt die Zeile ein; alle Tastenkürzel wirken weiter.
- Die Karte „Grenzen live“ lässt sich wie die Kamera-Karte einklappen. Eingeklappt bleibt die Zeile mit dem größten Anteil stehen, über der Grenze in Rot. Sie steht jetzt neben der Kamera-Karte auf gleicher Höhe.
- Spielgeschichte, Quests und Questgeber liegen oben unter einem Reiter „Spiel“. Ein Tipp darauf öffnet links eine Leiste mit den drei Seiten; nach der Wahl einer Seite klappt sie wieder ein, damit die Seite die volle Breite behält. „Gebäude entwerfen“ rückt dafür neben die 3D-Ansicht.
- Deine Projekte, die Prüfungen und die Dateien für das Spiel bleiben, wie sie sind.

## S 0.57.0

Eine neue Stadt lässt sich jetzt gleich als Inhaltspaket anlegen.

- Im Fenster „Neues Projekt“ gibt es die Art „Neue Stadt (Paket)“. Dazu gibst du die Kennung des Pakets (kleine Buchstaben, Ziffern und _) und den Namen ein, unter dem die Stadt im Spiel erscheint. Beides wird aus dem Projektnamen vorgeschlagen.
- Die Stadt beginnt leer wie „Leere Stadt“. Neben dem Titel steht nach dem Speichern, wie groß das Paket ungefähr wird.
- Exportieren und „An CC senden“ gehen wie bei jeder Stadt; die Datei nennt dann Kennung und Name des Pakets. Die heutige Stadt kann nie ein Paket werden, sie bleibt geschützt.
- Unter „Plätze“ geht die Wahl „Stadtteil einsetzen: Projekt“ nach dem Einsetzen und beim Öffnen eines anderen Projekts wieder auf „Kein Projekt“. Ein Tippen auf die Karte wählt danach wieder den Platz der heutigen Stadt.
- Alle Prüfungen bleiben, wie sie sind; Projekte ohne Paket werden wie bisher gespeichert.

## S 0.56.2

Die heutige Stadt lässt sich jetzt sicher auf einen anderen Platz einer größeren Karte setzen.

- Unter „Plätze“ heißt der erste Teil jetzt „Heutige Stadt auf einen Platz setzen“. Du wählst die Größe der Karte und den Platz, rechts in der Liste oder durch Tippen auf die Karte. Die Karte zeigt blau, wo die Stadt landen wird, und darüber steht „Vorschau … Noch nicht übernommen“.
- Erst „Übernehmen und speichern“ setzt die Stadt dorthin, vergrößert die Karte, wenn nötig, und speichert das Projekt. Danach steht da, auf welchem Platz die Stadt jetzt liegt. Das ist ein Schritt und lässt sich rückgängig machen.
- Bisher wählte ein Tippen auf die Karte nur den Platz für „Stadtteil einsetzen“; die Stadt blieb auf Platz 1, obwohl die Karte größer wurde. Das ist behoben.
- Geht es nicht, zum Beispiel weil die Stadt auf dem gewählten Platz über den Rand ragen würde, steht der Grund da und nichts wird geändert.
- „Stadtteil einsetzen“ und alle Prüfungen bleiben, wie sie sind.

## S 0.56.1

Kopierte Häuser mit eigener Modelltür haben jetzt eine gültige Tür, und nach dem Einsetzen ist kein Platz mehr gewählt.

- Manche Häuser nutzen die Tür ihres Modells als Eingang, zum Beispiel die Betriebswerkstatt mit ihrem Rolltor oder das Stellwerk Talheim-Nord. Wurde so ein Haus kopiert und eingefügt oder mit „Stadtteil einsetzen“ in eine andere Karte gebracht, meldete die Prüfung die Tür rot („sitzt nicht sauber in der Wand“). Jetzt nutzt die Kopie dieselbe Tür wie das Original und die Prüfung bleibt ohne Fund, als Spielort und als Gebäude ohne Ort.
- Nach einem erfolgreichen „Stadtteil einsetzen“ ist der Platz nicht mehr gewählt. Bisher blieb er gewählt und rechts stand rot „Auf Platz … liegt schon etwas“, obwohl alles geklappt hatte.
- „Alle beheben“ und alle anderen Prüfungen bleiben, wie sie sind.

## S 0.56.0

Stadtteile Stück für Stück zu einer großen Stadt zusammensetzen.

- Der neue Knopf „Plätze“ (oder die Taste P) in der Stadt von oben zeigt die Karte in Plätzen von 64 × 64 Feldern, nummeriert ab Platz 1 oben links. Einen Platz wählst du durch Tippen, mit der Maus oder mit den Pfeiltasten.
- „Karte vergrößern“: Wähle die neue Breite und Tiefe (64, 128, 192 oder 256 Felder) und den Platz, auf dem die heutige Stadt liegen soll. Alles rückt genau dorthin, nichts wird neu gelegt. Die neue Fläche ist Wiese. Das ist ein Schritt und lässt sich rückgängig machen.
- „Stadtteil einsetzen“: Wähle ein anderes Projekt (höchstens 64 × 64) und einen freien Platz. Ein grüner Rahmen zeigt, dass es passt; ein roter Rahmen nennt den Grund, zum Beispiel wenn auf dem Platz schon etwas liegt oder es zusammen mehr als 16 Hügel wären. Dann wird nichts eingesetzt. Das eingesetzte Projekt selbst bleibt unverändert.
- Ein Spielort, den die Karte schon hat, kommt als Gebäude ohne Ort mit seinem Innenraum; seine Aufgaben kommen nicht mit. Das und andere Besonderheiten stehen als gelbe Hinweise rechts.
- Endet eine Straße, Bahn, ein Fluss oder Fußweg genau an der Grenze zweier Plätze und geht drüben nichts weiter, zeigt die Prüfung einen gelben Hinweis mit der Stelle. Verbinden kannst du selbst.
- Eine vergrößerte Karte über 64 × 64 speichert das Werkzeug im Format für große Karten.

## S 0.55.0

Stadtteile benennen, große Karten laden in der 3D-Ansicht nach, und die Prüfung großer Karten ist schneller.

- Der Knopf „Stadtteil-Namen“ (oder die Taste B) in der Stadt von oben: Ziehe mit der Maus oder dem Finger ein Rechteck und gib einen Namen ein. Rechts in der Liste kannst du einen Stadtteil umbenennen, verschieben, größer oder kleiner machen und löschen. „Neuer Stadtteil“ legt einen in der Mitte der Ansicht an, das geht auch nur mit der Tastatur. Jede Änderung lässt sich rückgängig machen.
- Ein Name darf nicht leer, nicht doppelt und höchstens 24 Zeichen lang sein; zwei Stadtteile dürfen sich nicht überdecken. Ist etwas nicht erlaubt, nennt eine rote Zeile den Grund. Dieselben Regeln prüft auch die Prüfung der Stadt vor dem Export.
- Städte ohne Namen werden genau wie bisher gespeichert. Mit Namen speichert das Werkzeug in einem neuen Format, das ältere Fassungen nicht öffnen können.
- Die Prüfung einer sehr großen Karte ist deutlich schneller und findet dieselben Fehler wie vorher.
- Bei Karten über 64 × 64 Feldern lädt die 3D-Ansicht wie das Spiel nur die Stadtteile um die Mitte der Ansicht. Eine große Karte heißt darum nicht mehr „Stadt zu teuer“.
- Die Grenzen werden für jeden Stadtteil einzeln gerechnet, so wie das Spiel ihn zeigt. Ist ein Stadtteil zu teuer, nennt eine rote Zeile seinen Namen, zum Beispiel C3.

## S 0.54.0

Karten bis 256 × 256 Felder und ein neuer Knopf „Stadtteile“.

- Eine neue Stadt darf jetzt bis 256 × 256 Felder groß sein (bisher 64 × 64). Städte bis 64 × 64 werden genau wie bisher gespeichert. Größere Städte speichert das Werkzeug in einem neuen Format, das ältere Fassungen des Werkzeugs nicht öffnen können.
- Der Knopf „Stadtteile“ in der Leiste (oder die Taste T) zeigt in der Stadt von oben das feste Raster der Stadtteile mit ihren Namen (A1, B3 …). Ist ein Stadtteil groß genug zu sehen, stehen darunter seine Dreiecke und seine Netzdaten. Das Spiel lädt draußen immer nur die Stadtteile in der Nähe der Figur. Noch einmal drücken blendet das Raster aus.
- In der 3D-Ansicht nennt der Knopf den Stadtteil in der Mitte der Ansicht.
- Bei sehr großen Karten rechnet das Werkzeug die Grenzen und die Prüfung noch für die ganze Karte auf einmal. Das dauert länger und zeigt eine große Karte als „Stadt zu teuer“. Das Nachladen im Werkzeug selbst kommt mit der nächsten Fassung.

## S 0.53.1

Die 3D-Ansicht zeigt auf Tablets mit einem Grafikchip von Mali keine Bildfehler mehr.

- Auf solchen Tablets konnten in der 3D-Ansicht der Stadt lange, spitze Dreiecke aus Straßen, Wegen, Kreisverkehren und Wasser ragen. Die Grafik rechnete die Lage der Ecken mit zu wenigen Stellen. Jetzt rechnet sie überall genau.
- Am PC und auf anderen Tablets sieht alles genau so aus wie vorher. Projekte, Stadt-Dateien und alle Funktionen bleiben unverändert.
- Für Städte aus dem Werkzeug gilt im Spiel eine neue Regel: Die Spielfigur geht nie auf der Fahrbahn oder den Schienen. Sie quert Straßen nur auf Zebrastreifen und an Ampeln, Schienen nur auf Bahnübergängen. Setze darum Zebrastreifen oder Ampeln überall dort, wo man zu Fuß über eine Straße kommen soll.

## S 0.53.0

Aufgaben an Gebäuden: eine neue Quest kann einen Arbeitsort in einem anderen Haus haben.

- In der Karte einer neuen Quest steht der Abschnitt „Arbeitsort“. Dort wählst du das Haus (Büro, Kundschaft, Laden oder Schalter, nur Häuser mit Innenraum). Das Werkzeug wählt dazu den ersten Raum und darin die erste freie Stelle, an der niemand sonst steht und nichts im Weg ist. Bei Büros und Kundschaft kannst du den Raum wechseln, in Läden und an Schaltern die Etage und die Stelle selbst wählen („Stelle wählen“ öffnet den Grundriss, ein Tipp setzt sie).
- Der Schalter „Questgeber wartet am Arbeitsort“ ist am Anfang an: dann geht die Person für diese Quest zum Arbeitsort. Ist er aus, bleibt die Person an ihrem Platz, und die Aufgabe liegt im Raum am Arbeitsort bereit.
- In der Draufsicht zeigt eine lila gestrichelte Linie vom Questgeber zum Arbeitsort, dort steht die Marke „A“. Die Marke lässt sich mit dem Finger oder der Maus auf ein anderes Haus ziehen. Beim Ziehen zeigt eine Zeile, über welchem Haus die Marke gerade ist. Loslassen setzt den Arbeitsort dort (ein Schritt, „Rückgängig“ nimmt ihn zurück), Raum und Stelle stehen danach wieder auf der ersten freien Stelle. Neben einem Haus loslassen ändert nichts und sagt, warum. Escape bricht das Ziehen ab.
- Vorhandene Quests bekommen keinen Arbeitsort; ihre Karte sagt das.
- Die Prüfung meldet rot, wenn ein Arbeitsort nicht passt (kein Haus mit Innenraum, Raum oder Stelle fehlt, Stelle zu nah an Wand, Einrichtung oder einer anderen Person, oder die Person steht draußen und soll am Arbeitsort warten). Mit rotem Fund lässt sich die Stadt nicht speichern oder senden.
- Projekte und Stadt-Dateien mit einem Arbeitsort haben ein neues Format (Projekt 4, Stadt-Datei 2). Ohne Arbeitsort bleibt alles im alten Format, bitgleich. Ältere Programme öffnen ein Projekt mit Arbeitsort nur zum Lesen und lehnen eine Stadt-Datei mit Arbeitsort mit einem klaren Hinweis ab.

Gelände-Pinsel:

- Der Pinsel (Heben, Senken, Glätten, Größe) malt jetzt auch in der 3D-Ansicht der Stadt: linke Maustaste gedrückt halten oder ein Finger, dann über die Wiese ziehen. Er trifft die Stelle unter dem Zeiger, auch auf schon gehobenem Gelände, und zeigt während des Zugs einen lila Kreis am Boden. Jeder Zug ist ein Schritt im Verlauf. Rechte oder mittlere Maustaste und zwei Finger bewegen weiter nur die Kamera; ein Rechtsklick ohne Bewegung beendet den Pinsel.
- Neu sind drei Stärken unter „Stärke“: Schwach 0,1, Mittel 0,25 und Stark 0,5 (so viel hebt oder senkt ein Zug in der Mitte). Voreingestellt ist Mittel, damit schon ein Zug eine Höhenlinie zeigt. Glätten wirkt immer gleich.
- Der Pinsel malt nur noch auf der Wiese: Häuser, Straßen, Wege, Plätze und Wasser bleiben samt einem Rand von 1,5 frei, so wie es die Prüfung verlangt. Ein Zug quer über eine Straße hebt die Wiese auf beiden Seiten; die Prüfung bleibt dabei grün. Ein Zug nur über eine Straße oder ein Haus ändert nichts und ist kein Schritt. Schon gemalte Höhen in älteren Projekten bleiben, wie sie sind.
- Nach dem Wechsel zwischen hell und dunkel sahen gewählte Knöpfe, die man schon wieder abgewählt hatte, wieder gewählt aus (Pinsel, Stärke und die Knöpfe zum Setzen). Jetzt ist immer nur der wirklich gewählte Knopf markiert.

## S 0.52.0

Rote Funde mit einem Knopf beheben, gesperrte Knöpfe sichtbar grau, Kamera-Karte einklappen und klarere Hügel.

- Über der Liste „Stadt – n rot“ steht der Knopf „Alle beheben, die sicher gehen“, sobald mindestens ein roter Fund einen sicheren Vorschlag hat. Er behebt drei Arten von Funden: eine Laterne, die falsch steht, wird versetzt; eine Tür, die nicht sauber in der Wand sitzt, kommt auf die nächste glatte Stelle derselben Wand (kein Fenster wird dabei zur Tür); ein Fußweg, der keine Straße erreicht, wird neu bis zur Straße geführt. Jede einzelne Änderung zählt nur, wenn dadurch kein neuer roter Fund entsteht.
- Die Suche läuft im Hintergrund, die Zeile darunter zeigt „Suche sichere Behebungen …“. Danach ist alles zusammen ein einziger Schritt: einmal „Rückgängig“ nimmt alle Behebungen zurück. Die Zeile meldet „n behoben, m bleiben“; was bleibt, bitte von Hand beheben.
- Gesperrte Knöpfe und Schalter in den Katalog-Flächen links (zum Beispiel „Hügel“ bei 16 Hügeln) sehen jetzt deutlich blasser aus als freie, hell und dunkel, am PC und am Tablet. Vorher sahen sie genauso aus wie freie Knöpfe.
- Innenraum in 3D: Die Kamera-Karte hat oben den Knopf „Einklappen“. Eingeklappt bleibt nur der Knopf „Kamera“ stehen, ein Tipp darauf zeigt die Karte wieder ganz.
- Innenraum in 3D: Steht an der Tür ein Möbel, beginnt die Figur auf der nächsten freien Stelle davor und nicht mehr im Möbel.
- Hügel: Wer einen Hügel auf Gelände setzt, das dort schon höher gemalt ist (oder in einen größeren Hügel), sieht ihn nicht. Das Werkzeug sagt das jetzt sofort und nennt, was hilft (Gelände senken oder den Hügel höher machen). Vorher stand nur „Hügel gesetzt“.

## S 0.51.0

Straßen mit Ausstattung in einem Schritt ziehen, eigene Straßen-Vorlagen speichern, Hügel und gemalte Höhen gemeinsam wählen.

- Beim Werkzeug „Straße ziehen“ steht rechts die Wahl „Ausstattung der Straße“. „Nur die Straße“ zieht wie bisher nur die Straße. Die drei festen Vorlagen bringen mehr mit: „Wohnstraße“ (Gehweg, Bäume auf beiden Seiten alle 3,5), „Hauptstraße“ (wie die Wohnstraße, dazu ein Zebrastreifen an jeder Einmündung und eine Haltestelle in der Mitte, wenn ein gerades Stück mindestens 6 lang ist) und „Landstraße“ (ohne Gehweg, Bäume auf beiden Seiten). Laternen stellt das Werkzeug wie bisher an jede Straße selbst.
- Die Vorschau zeigt jedes Stück der Ausstattung: grün kommt dazu, rot wird ausgelassen (zum Beispiel ein Baum, der zu nah an einer Kreuzung stünde). Im Hintergrund prüft das Werkzeug jedes Stück zusätzlich mit der ganzen Prüfung; die Zeile rechts zeigt danach „geprüft“. Was die Vorschau grün zeigt, wird genau so gesetzt.
- Straße und Ausstattung sind ein einziger Schritt im Verlauf: einmal „Rückgängig“ nimmt beides zurück. Danach meldet die Zeile unten, wie viele Stücke dazukamen und wie viele rote Stellen ausgelassen wurden.
- Eigene Vorlage: „Eigene Vorlage zusammenstellen“ öffnet rechts die Felder Name, Gehweg, Bäume mit Abstand (− und +), Zebrastreifen und Haltestelle. Ohne Gehweg gibt es keinen Zebrastreifen und keine Haltestelle (die beiden Schalter sind dann grau). „Vorlage speichern“ legt eine Datei im Ordner „strassenzuege“ des Werkzeugs an; sie steht danach in der Wahl. Eine eigene Vorlage lässt sich nach einer Rückfrage löschen; eine Kopie bleibt in den Sicherungen. Eine Datei, die sich nicht lesen lässt, steht mit dem Grund rot in der Liste und verschwindet nie still.
- Gelände in der Mehrfachauswahl: Rahmen (Umschalt+Ziehen oder „Mehrere wählen“) nimmt jetzt auch gemalte Höhen mit, Hügel wie bisher. Umschalt+Klick auf gemalten Boden nimmt den ganzen zusammenhängenden gemalten Bereich dazu oder wieder heraus. Verschieben, Drehen, Kopieren und Löschen der Gruppe nehmen die gemalten Höhen mit, jede Aktion als ein Schritt. Gemalte Höhen liegen auf einem Raster von 0,5; eine Gruppe mit gemalten Höhen rückt darum immer in Schritten von 0,5. Was dabei über den Rand der Karte fiele, entfällt und wird als übersprungen gemeldet.
- Höchstens 16 Hügel: hat die Stadt 16 Hügel, ist der Knopf „Hügel“ grau, und darunter steht der Grund. Vorher kam erst nach dem Setzen ein roter Fund. Auch eine Kopie macht dann keinen 17. Hügel.

## S 0.50.0

Möbel im Innenraum jetzt auch in 3D setzen, schieben, drehen und löschen.

- Im Grundriss heißt der Knopf in der Karte unten rechts jetzt „In 3D bauen“. In der 3D-Ansicht des Innenraums baust du genau wie im Grundriss: Tippe ein Möbel an, um es zu wählen (es bekommt einen Rahmen); ziehe es mit einem Finger oder der linken Maustaste an eine andere Stelle. Rechts stehen dieselben Knöpfe wie im Grundriss („Drehen“, „Kopie“, „Löschen“), und die Tasten R (drehen), Entf (löschen) und die Pfeiltasten wirken ebenso.
- Setzen in 3D: wählst du links ein Stück aus dem Katalog, bleibt die 3D-Ansicht offen. Unter dem Zeiger (am Tablet unter dem Finger) liegt ein Schatten am Boden: grün, wenn das Stück dort keinen neuen roten Fund bringt, rot mit dem Grund, wenn doch (zum Beispiel, wenn es auf einem anderen Möbel stünde). Tippen setzt das Stück.
- Beim Bauen in 3D bleibt die Kamera stehen, wo du sie hingestellt hast; sie springt nach einem Schritt nicht mehr zur Figur an der Tür. Erst ein anderer Raum oder eine andere Etage beginnt wieder an der Figur.
- Jeder Schritt in 3D ist derselbe Schritt wie im Grundriss: er steht einmal im Verlauf, „Rückgängig“ nimmt ihn zurück, und die Prüfung rechts rechnet genauso. Der Schatten nutzt dieselbe Prüfung.
- Die Kamera bewegst du wie bisher: rechte Maustaste dreht, mittlere Maustaste oder Leertaste plus Ziehen schiebt, das Mausrad zoomt; am Tablet zoomen und drehen zwei Finger. Mit „Figur laufen lassen“ lässt Tippen wie bisher die Figur laufen statt zu bauen.
- Der Schalter „Nacht“ in der 3D-Ansicht des Innenraums ist weg: Das Spiel zeichnet Innenräume immer hell, auch abends, darum zeigte er nichts anderes. Dort steht jetzt der Hinweis „Innenräume sind im Spiel immer hell.“ Nachts anders sind nur die Fenster von außen, zu sehen in der 3D-Ansicht der Stadt.

## S 0.49.1

Bus, Fußwege an schrägen Häusern und die Überschrift der Innenraum-Funde verbessert.

- Bus: in manchen Städten blieb der Bus nach dem Halt an einer Haltestelle für immer stehen. Das ist behoben. Die Prüfung „Hier bleibt der Bus stecken“ lässt jetzt jeden Bus eine ganze Runde fahren, an drei verschiedenen Spieltagen; vorher sah sie nur die ersten 90 Sekunden und konnte so einen hängenden Bus übersehen.
- Fußweg an schräg gedrehten Häusern: der Weg geht nur noch ein kurzes Stück gerade aus der Tür (so lang wie an einem geraden Haus) und dann auf kürzestem Weg zur Straße, mit runder Ecke. Liegt die Straße hinter dem Haus, führt er zuerst an der Wand entlang um die Ecke.
- Überschrift „Innenräume“: im Grundriss eines Raums, den du nicht geändert hast, stehen dessen rote Funde unter „Innenräume“. Die Überschrift nennt sie jetzt, zum Beispiel „Innenräume – 8 rot (unverändert, sperren nicht)“, statt „alles in Ordnung“.
- In der 3D-Ansicht des Werkzeugs fahren die Autos wie bisher nur kurz nach jeder Bedienung (im Spiel fahren sie jetzt immer).

## S 0.49.0

Innenräume in 3D ansehen, Türen an schrägen Häusern, alle roten Funde immer rechts.

- Innenraum in 3D: im Grundriss steht in der Karte unten rechts der Knopf „In 3D ansehen“. Die Mitte zeigt dann den Innenraum so, wie das Spiel ihn zeichnet, mit Möbeln, Waren, Personen und Licht. Unten rechts wählst du „Nacht“ (Abend mit Licht), die Etage und „Figur laufen lassen“ (Tippen lässt die Figur dorthin laufen). Ziehen bewegt die Kamera, mit der rechten Maustaste drehst du sie, das Mausrad zoomt; am Tablet mit zwei Fingern. Jede Änderung im Grundriss siehst du gleich danach in 3D. „Zurück zum Grundriss“ zeigt wieder den Grundriss; wählst du links ein Stück zum Setzen, kommt der Grundriss von selbst zurück. Innenräume selbst gebauter Gebäude zeigt die 3D-Ansicht erst nach ihrem Einbau ins Spiel.
- Türen an schräg gedrehten Häusern: „Tür setzen“ und „Tür dazu“ gehen jetzt auch an Häusern, die in 15-Grad-Schritten gedreht stehen. Die Tür liegt auf der gedrehten Wand, der Fußweg geht gerade aus der Tür hinaus und biegt dann auf kürzestem Weg zur Straße ab, mit runden Ecken. „Aussehen tauschen“ bleibt an schrägen Häusern gesperrt.
- Alle roten Funde immer rechts: in jeder Ansicht (Stadt von oben, 3D-Ansicht, Grundriss, Gebäude entwerfen) stehen rechts zwei Listen, „Stadt – n rot“ und „Innenräume – m rot“. Die Liste der Innenräume zählt genau die Funde, die Speichern und Senden sperren, auch von Innenräumen, die gerade nicht offen sind, nach Raum geordnet. Ein Fund mit Stelle lässt sich antippen und öffnet den Grundriss des Raums an dieser Stelle.

## S 0.48.0

Neue Städte gehen 1 Minute je Schritt, Stadt 1 ist im Spiel eingebaut.

- Jede neue Stadt (leere Stadt und „Stadt-Datei als neues Projekt öffnen“) rechnet jetzt mit 1 Spielminute je Schritt statt 2. Die Karte „Laufzeiten zu Fuß“ und der gelbe Hinweis zu langen Wegen rechnen mit diesem Wert, die Zeiten werden also halb so lang.
- Ein Projekt aus einer Stadt-Datei übernimmt beim Öffnen ebenfalls 1 Minute je Schritt; alles andere der Stadt bleibt genau wie in der Datei.
- Deine Stadt 1 ist jetzt die Stadt im Spiel der Lernplattform. Projekte und Stadt-Dateien aus früheren Fassungen des Werkzeugs bleiben lesbar.

## S 0.47.0

Stücke zwischen Projekten kopieren, Laterne versetzen, frühere Fassungen öffnen.

- Kopieren zwischen Projekten: unter „Ausgewähltes Stück“ (auch bei mehreren gewählten Stücken) steht „Kopieren (für andere Projekte)“, Taste Strg+C. Die Stücke liegen danach in der Zwischenablage des Werkzeugs und bleiben dort auch nach dem Wechsel in ein anderes Projekt oder einem Neustart. In der Werkzeugleiste über der Karte steht „Einfügen“ (Strg+V): die kopierten Stücke folgen als Schatten der Maus (grün = passt, rot = ragt über den Rand), ein Tipp setzt sie. Das ist ein Schritt, Rückgängig geht; Escape bricht ab.
- Kopieren lassen sich Häuser (mit Innenraum und Etagen), Straßen mit ihren Zebrastreifen, Ampeln und Haltestellen, Kreisverkehre mit Zufahrten, Parks, Bäume, Laternen, Wasser, Bahnen, Katalog-Stücke und alles Weitere außer dem Paketplatz. Fehlende Gebäude-Modelle und eigene Bauteile kommen mit. Gibt es im neuen Projekt schon ein anderes Gebäude mit demselben Namen, kommt ein Grund und nichts wird eingefügt.
- Ein Spielort steht nie doppelt: gibt es ihn im neuen Projekt schon, kommt das Haus als Gebäude ohne Ort dazu (mit Hinweis). Fehlt er in einer leeren Stadt, wird es dieser Spielort.
- Laterne versetzen: an einem roten Fund einer Laterne in der Prüfliste steht der Knopf „Laterne versetzen“. Das Werkzeug sucht die nächste freie Stelle (gleiche Regeln wie die automatischen Laternen), prüft sie mit der ganzen Prüfung und zeigt sie auf der Karte grün. „Übernehmen“ setzt die Laterne dorthin: ein Schritt, Rückgängig geht. Gibt es keine freie Stelle, steht der Grund dort.
- Frühere Fassungen: im Fenster „Projekt öffnen“ hat jedes Projekt den Knopf „Frühere Fassungen“. Er zeigt die Sicherungen (das Werkzeug legt alle 5 Minuten eine an) mit Zeit und Bild der Stadt von oben. „Diese Fassung als neues Projekt öffnen“ legt ein neues Projekt mit Datum im Namen an. Das Projekt selbst und die Sicherung bleiben unverändert, nichts wird gelöscht oder überschrieben.
- Nach Rückgängig bleibt in der Projektdatei kein leerer Eintrag für die automatischen Laternen mehr stehen.
- Funde zur Erreichbarkeit nennen die Orte mit ihrem Namen auf der Karte (zum Beispiel „Gewerbehof Am Stellwerk“ statt „Probe“).
- „Tür setzen“ legt eine Tür nicht mehr hinter den Laubengang zum Hof des Gewerbehofs. Dort zeichnet das Spiel die Tür tief hinter der Wand, und die Prüfung meldete sie rot; das Werkzeug wählt jetzt gleich die nächste passende Stelle.

## S 0.46.1

Zwei neue Knöpfe für Orte, mit denen deine Stadt 1 korrigiert wurde.

- Neuer Knopf „Neues Aussehen: Haltepunkt mit freiem Bahnsteig“ unter „Ausgewähltes Stück“ an einem Ort mit dem alten Haltepunkt (zum Beispiel Birkenhain). Der Ort bekommt den Haltepunkt mit freiem Bahnsteig und blauer Zuganzeige, legt sich ans Gleis wie ein Bahnhof (Bahnsteigkante parallel zum Gleis, auch am schrägen Gleis), die Tür kommt an das Häuschen und der Fußweg führt zur Straße. Name, Aufgaben und Innenraum des Orts bleiben. Ein Schritt, Rückgängig geht.
- Neuer Knopf „Eingang automatisch setzen“ unter „Ausgewähltes Stück“ an jedem Ort: die Tür kommt wie bei „Tür dazu“ auf eine glatte Wand ohne Tor. Hat keine Wand ohne Tor eine glatte Stelle (Betriebswerkstatt), bekommt die Tür einen kleinen Vorbau mit Vordach statt im Rolltor zu sitzen. Innenraum und Aufgaben bleiben. Ein Schritt, Rückgängig geht.
- Ein Ort, dessen Haus nur aus einem Block ohne fertige Grafik besteht (zum Beispiel ein Haltepunkt), hat jetzt eine Fassade: „Tür setzen“ findet dort eine glatte Stelle.

## S 0.46.0

Gebäude in Schritten von 15 Grad drehen, Bahnhof am schrägen Gleis.

- Häuser und Gebäude drehen jetzt in Schritten von 15 Grad: Taste R (Umschalt+R rückwärts), der Drehgriff und das Feld „Winkel (Grad)“ unter „Ausgewähltes Stück“. Andere Werte im Feld werden auf 15 Grad gerundet. Tür, Fußweg und Schild drehen mit.
- Ein schräg gedrehtes Haus siehst du in der Draufsicht schräg, in der 3D-Ansicht und im Spiel genauso. Die Prüfung rechnet mit der schrägen Grundfläche (zum Beispiel „stehen ineinander“ nur, wenn sich die Häuser wirklich berühren).
- Ein Bahnhof mit Bahnsteig rastet beim Einrasten auch an einem schrägen geraden Gleis ein, wenn das Gleis in einer Richtung von 15-Grad-Schritten liegt. Die Bahnsteigkante liegt dann parallel zum Gleis.
- Mit „Einrasten“ legt sich ein schräg gedrehtes Haus mit der Türseite an eine Straße, die in derselben Richtung liegt.
- An einem schräg gedrehten Haus gehen „Tür setzen“, „Tür dazu“ und „Aussehen tauschen“ noch nicht. Das Werkzeug sagt es am Knopf: Haus erst auf 0, 90, 180 oder 270 Grad drehen, dann wieder schräg.
- Neues Gebäude „Haltepunkt mit freiem Bahnsteig“ (Gruppe Gebäude): der Bahnsteig vorne bleibt ganz frei, das Wartehäuschen steht dahinter, rechts daneben eine blaue querliegende Zuganzeige. „Tür dazu“ legt die Tür an das Häuschen, der Bahnsteig bleibt am Haltepunkt. In Stadt 1 bleibt alles, wie es ist.
- Gebäude mit Toren, deren Seitenwände keine glatte Stelle für eine Tür haben (Betriebswerkstatt): „Tür dazu“ setzt die Tür an einer Seitenwand ohne Tor an einen kleinen Vorbau mit Rahmen bis an die Wand und Vordach, ohne Fund. Wird der Ort ein Spielort, kommt der Vorbau mit.
- Abstellgleise mit Weiche: „Bahn ziehen“ fängt jetzt mitten auf einem geraden Gleis eine Weiche und die Mitte jedes Tors (Lokschuppen, Betriebswerkstatt). Erst auf das Hauptgleis tippen, dann auf das Tor: das Gleis zweigt ab, biegt zum Tor und endet genau in seiner Mitte. Die Prüfung lässt Gleise an einer Weiche nah beieinander, bis sie auseinander sind. Ein Gleis, das auf einem anderen beginnt und daneben bleibt, ist weiter rot.
- Ein Gleis, das frei endet (nicht am Kartenrand, nicht an einem anderen Gleis, nicht an einem Gebäude), bekommt einen rot-weißen Prellbock. Züge fahren nicht auf Abstellgleise.
- Fenster an schräg gedrehten Häusern leuchten nachts wieder.
- Bahnsteig mit Bahnhof verknüpfen: unter „Ausgewähltes Stück“ steht am Bahnsteig und am Bahnhof der Knopf „Mit Bahnhof verknüpfen“. Danach den Bahnhof (bzw. den Bahnsteig) auf der Karte antippen. Das ist ein Schritt, Rückgängig geht; „Verknüpfung lösen“ ebenso. Ein Bahnsteig gehört zu höchstens einem Bahnhof, ein Bahnhof kann mehrere Bahnsteige haben. Mit Verknüpfung verschwindet der gelbe Hinweis „hat keinen Bahnsteig mehr“, und im Spiel hält der Zug an diesem Bahnsteig. Rot, wenn der verknüpfte Bahnsteig nicht am Gleis liegt oder vom Bahnhof zu Fuß nicht erreichbar ist. Liegt ein Bahnsteig ohne Verknüpfung direkt neben einem Bahnhof, nennt der gelbe Hinweis den Knopf.
- Das Stellwerk Talheim-Nord ist kein Bahnhof: dort kommen keine Hinweise „hat keinen Bahnsteig mehr“ und keine „wechselnden Teile“ mehr nur wegen des Gerüsts.
- Karte „Laufzeiten“: je Weg die Zeit zu Fuß und, wo es schneller ist, mit dem Bus, genau wie die Ortsliste im Spiel (Abfahrt um 7:00 Uhr; hin und zurück können verschieden sein, weil der Bus im Kreis fährt). Sortiert und orange nach der Zeit, die zählt. Der gelbe Hinweis zählt nur Wege, die auch mit dem Bus 60 Minuten oder länger dauern, und nennt beim längsten beide Zeiten.
- Selbst angelegte Fußwege verkürzen jetzt die Laufzeit im Spiel (vorher lief die Figur sie, die Uhr rechnete aber den Umweg über die Straßen).

## S 0.45.0

Spielorte in einer eigenen Stadt, Laufzeiten zu Fuß, Türen nicht mehr in Toren.

- Neuer Knopf „Als Spielort festlegen“ unter „Ausgewähltes Stück“ (in einer leeren Stadt): ein Gebäude mit Tür wird ein Ort aus Stadt 1, zum Beispiel das Möbelhaus oder die Betriebswerkstatt. Name, Aufgaben, Öffnungszeiten und Innenraum kommen aus Stadt 1, das Aussehen bleibt dein Gebäude. Ein Schritt, Rückgängig geht.
- Sobald die Stadt Spielorte hat, meldet die Prüfung rot, welche Orte aus Stadt 1 noch fehlen. Dazu gelten dann die Regeln des Spiels, zum Beispiel dass jeder Ort zu Fuß erreichbar ist.
- Neue Karte „Laufzeiten zu Fuß“ rechts: so lange braucht die Figur im Spiel von Tür zu Tür (2 Spielminuten je Schritt), längste Wege zuerst. Wege ab 60 Minuten sind gelb, dazu ein gelber Hinweis in der Prüfung (nie rot).
- „Tür dazu“ legt die Tür an Gebäuden mit Toren (Lokschuppen, Hallen) auf eine glatte Wand ohne Tor. Hat keine Wand ohne Tor eine glatte Stelle (die Betriebswerkstatt hat an allen Seiten ein Band in Türhöhe), bleibt die Tür im Tor und das Werkzeug sagt es. Mit „Tür setzen“ ist die Tür weiter frei.
- Brücken über den Fluss sind bei Straßen mit Gehweg so breit wie Straße und Gehweg zusammen: das Geländer steht außen am Gehweg, die Figur geht auf dem Gehweg über die Brücke. Laternen kommen nicht auf die Brücke.
- Talheim-Nord wird das Stellwerk: wählst du ein Stellwerk und „Als Spielort festlegen“, steht „Stellwerk Talheim-Nord (passt zu diesem Gebäude)“ oben in der Liste. Der Ort heißt dann „Stellwerk Talheim-Nord“ und braucht kein Gleis.
- Das alte Modell von Talheim-Nord meldet nicht mehr gelb „steht nicht an einem Gleis“, und ein Gebäude ohne Ort zeigt nie mehr ein Baugerüst.

## S 0.44.1

Türen an Werkstatt, Lokschuppen und Haltepunkt, Haltepunkt am Gleis.

- Betriebswerkstatt: „Tür dazu“ legt die Tür jetzt auf das helle Rolltor, wie in der Ausgangsstadt. Die Prüfung meldet dort nichts mehr rot. Mit „Tür setzen“ rastet die Tür ebenfalls auf das Tor, auch ohne „Einrasten“.
- Gebäude, die nur aus einfachen Blöcken bestehen (zum Beispiel der Lokschuppen): die Tür kommt nur noch auf eine glatte Wand ohne Tor und Fenster, beim Lokschuppen mitten auf den kleinen Anbau. Vorher hing sie halb neben dem Anbau in der Luft.
- Am Lokschuppen schweben keine grauen Platten mehr über dem Gebäude.
- Haltepunkt mit Bahnsteig: „Tür dazu“ trennt den Bahnsteig nicht mehr ab, wenn das Wartehaus auf ihm steht. So stehen keine zwei Gebäude mehr ineinander, und die Tür kommt auf die Wand des Wartehauses.
- Ein Bahnhof rastet beim Einrasten jetzt richtig ans Gleis, wenn ein flacher, tiefer Teil des Gebäudes zum Gleis zeigt: er dreht sich dann so, dass das Gebäude hinter dem Bahnsteig steht.

## S 0.44.0

Neuer begehbarer Kleiderschrank und neue Kleidung im gemeinsamen Teil.

- Der begehbare Kleiderschrank sieht in der 3D-Ansicht und im Grundriss eines Innenraums jetzt so aus wie im Spiel: eine Schrankwand mit Spiegel und Kommode. Er ist genauso groß wie vorher; Prüfung und Wege ändern sich nicht.
- Personen in Innenräumen zeigen ihre Frisur jetzt auch in 3D.
- Im Werkzeug ändert sich sonst nichts an der Bedienung.

## S 0.43.0

Ansichten robuster, sauberes Fehlerprotokoll und Busfahrten im gemeinsamen Teil.

- Alle Ansichten des Werkzeugs (3D-Ansicht, Grenzen, Quests, Laternen und Türen) zeigen eine halb fertige Stadt jetzt mit einer gemeinsamen Einstellung „nachsichtig“: ein fehlerhafter Auftrag oder eine Laterne ohne freien Platz lässt nur diese Stelle aus. Die Prüfung meldet beides weiter rot, und das Spiel lädt so eine Stadt nicht.
- Ein Fehler der 3D-Ansicht steht nur noch einmal je Ursache in der Datei fehler.log (vorher bei jeder Änderung der Stadt erneut). So bleibt die Datei klein und „An CC senden“ zeigt das Wichtige.
- Der gemeinsame Teil mit dem Spiel kann jetzt Busfahrten berechnen (Weg zur Haltestelle, Warten, Fahrt). Im Werkzeug ändert sich dadurch nichts an der Bedienung.

## S 0.42.1

Fehler aus der Gesamtprüfung behoben.

- Ein runder Hügel sieht von allen Seiten gleich aus: der Knopf „Drehen“ ist bei ihm jetzt grau (mit Grund als Tipp), und der Drehgriff erscheint nicht mehr. Ein länglicher Hügel dreht wie bisher.
- Werden mehrere Stücke zusammen gedreht, dreht ein länglicher Hügel jetzt auch seine Richtung mit (vorher wanderte nur seine Mitte).
- Findet eine Straßenlaterne an ihrer Straße keinen freien Platz, zeigt die 3D-Ansicht die Stadt trotzdem (ohne diese Laterne) statt beim alten Bild mit „Fehler“ stehen zu bleiben. Die Prüfung meldet die Laterne weiter rot.

## S 0.42.0

Gelände: Hügel setzen und Gelände malen, dazu Verbesserungen aus der Teststadt.

- In „Natur und Licht“ gibt es den Knopf „Hügel“: ein runder Hügel wird auf die Wiese gesetzt. Unter „Ausgewähltes Stück“ lassen sich Radius (1 bis 3), Höhe (0,2 bis 1,5) und Form (rund oder länglich bis 6 lang) einstellen; ein länglicher Hügel dreht in 15-Grad-Schritten. Jede Änderung ist ein Schritt und lässt sich rückgängig machen.
- „Gelände malen“ mit drei Pinseln: Heben, Senken und Glätten, in vier Größen. Jeder Zug mit dem Finger oder der Maus ist ein Schritt.
- Die Ansicht von oben zeigt Hügel mit Höhenlinien und Höhenzahlen; die Ebene „Gelände“ blendet sie aus. Die 3D-Ansicht zeigt das Gelände wie das Spiel.
- Neue Prüfungen (rot): um jeden Hügel bleibt ein Rand von 1,5 frei zu Häusern, Straßen, Wegen, Gleis, Wasser und Plätzen; keine Laterne und kein Questgeber auf einem Hügel; Bäume und Stücke nicht zu schief am Hang; kein Ort, kein Questgeber und keine Haltestelle darf wegen eines zu steilen Hangs unerreichbar sein; höchstens 16 Hügel und 6 000 Dreiecke für das Gelände.
- Die Rückseite eines Gebäudes mit Weg malt die benutzte Tür des Modells nicht mehr zu. „Tür dazu“ setzt die Tür auf eine passende Stelle der Fassade.
- Kopien von Bahnhof und Wohnung behalten ihre Grafik. Ein Bahnhof mit Bahnsteig rastet am Gleis ein; ein Bahnsteig im Modell, der zu nah am Gleis liegt, ist rot.
- „Laternen neu verteilen“ verteilt auch nach dem Öffnen einer Stadt-Datei alle automatischen Laternen neu und zählt nur, was sich wirklich ändert.
- Ein gelber Hinweis erscheint, wenn der Name eines Questgebers mit einer Anrede beginnt (zum Beispiel „Frau“).

## S 0.41.0

Quests und Questgeber kommen ins Spiel.

- Die Lernplattform liest jetzt die Quests und Questgeber aus der Stadt-Datei. Der gelbe Hinweis „erscheint erst mit dem Einbau“ fällt darum weg.
- Die Prüfung nutzt zusätzlich die Ladeprüfung des Spiels: was das Spiel so nicht laden würde, steht rot in der Liste und sperrt Speichern und Senden.
- Personen draußen zeichnet die 3D-Ansicht jetzt selbst wie das Spiel; „Grenzen live“ zählt sie dort genau einmal mit.

## S 0.40.0

Quests und Questgeber im Werkzeug.

- Neuer Reiter „Quests“: alle Quests des Spiels in einer Liste mit Suche und Filtern (Typ, Questgeber, Ort). Vorhandene Quests lassen sich ansehen, einer anderen Person geben („umhängen“) und als neue Quest kopieren; ihre Texte bleiben unverändert. Neue Quests sind vom Typ „Auswahl“ (eine von mehreren Antworten ist richtig) oder „Zuordnung“ (Begriffe einander zuordnen) und haben Titel, Ticket, Frage, Antworten bzw. Paare, Hilfe, Erklärung, Thema, Geld, Ruf, „Frei ab Tag“ und „Erst nach“.
- Neuer Reiter „Questgeber“: die Personen, die Quests vergeben. Eigene Personen mit Name, Rolle und Aussehen anlegen; jede Person drinnen in einen Innenraum oder draußen auf die Karte stellen (höchstens 12 draußen). Die Personen aus dem Spiel lassen sich nur verschieben und wieder an ihren alten Platz stellen.
- In der Spielgeschichte zeigen die Zusammenhänge die Aufgaben wahlweise „je Ort“ oder „je Questgeber“. Einen Pfeil von einer Quest auf eine neue Quest ziehen setzt „Erst nach“.
- Eine Prüfung zeigt rot, was so nicht ins Spiel kann (zum Beispiel Quest ohne Questgeber, leere Antwort, Kreis bei „Erst nach“, Person auf einem Haus oder nicht erreichbar). Personen draußen zählen in „Grenzen live“ mit.
- Quests und Questgeber stehen schon in der Stadt-Datei. Im Spiel erscheinen sie erst mit dem Einbau; ein gelber Hinweis sagt das.

## S 0.39.0

Versionsanzeige und Hinweis auf die neuen Grafikstufen der Lernplattform.

- Die Version des Werkzeugs (zum Beispiel „S 0.39.0“) steht jetzt immer klein rechts oben in der Titelzeile, auf der Startseite und beim Bauen. Vorher stand sie nur im Menü „Einstellungen“.
- Die Leiste „Grenzen live“ prüft die Stadt weiter gegen die Grenzen der Stufe Mittel (Vorgabe im Spiel). Neu steht darunter eine Zeile, wie viel die Stadt von den Grenzen der Stufen Niedrig und Hoch ausschöpft, zum Beispiel „Niedrig 81 % · Hoch 70 %“. Ein roter Fund „Stadt zu teuer“ entsteht wie bisher nur über der Grenze von Mittel.

## S 0.38.0

Umbau im Inneren, an der Bedienung ändert sich nichts.

- Der gemeinsame Teil mit dem Spiel (Stadt bauen, prüfen, zeichnen) ist jetzt ein eigener Baustein, die „Engine“. Das Werkzeug ist ihr Editor. Städte, Prüfungen und die 3D-Ansicht bleiben genau wie bisher.

## S 0.37.1

Kleine Absicherung im gemeinsamen Teil mit dem Spiel.

- Die Liste der mitgelieferten Baukasten-Stücke und die Datei, welche Fassung einer Stadt gilt, tragen jetzt eine Nummer für ihren Aufbau. Ein zu neuer Aufbau wird klar gemeldet statt still gelesen. An der Bedienung ändert sich nichts.

## S 0.37.0

Sparsamere Autos.

- Die Autos in der 3D-Ansicht und auf den Parkplätzen bestehen aus rund einem Viertel bis einem Drittel weniger Dreiecken (Räder mit 12 statt 24 Ecken, unsichtbare Flächen unter dem Wagenboden weg). Sie sehen aus wie bisher.
- „Grenzen live“ zählt dadurch weniger: ein voller Parkplatz mit 12 Plätzen kostet rund 7 700 Dreiecke weniger.

## S 0.36.0

Bushaltestellen, Linienbus und Parkplätze.

- Neu in der Gruppe „Straßen und Wege“: die Knöpfe „Haltestelle“ und „Parkplatz“. Tippe neben eine gerade Straße mit Gehweg, auf die Seite, auf der sie stehen sollen. Häuschen, Schild und gelbe Linie bzw. Parkfläche mit Einfahrt legen sich von allein an die Straße.
- Beide lassen sich nur längs der Straße schieben und wandern mit der Straße mit. Wird die Straße gelöscht, fallen sie weg. Kopieren legt eine Kopie längs daneben.
- Beim gewählten Parkplatz stellst du rechts die Zahl der Plätze (2 bis 12) und eine oder zwei Reihen ein. Im Werkzeug sind immer alle Plätze belegt, damit die Grenzen den vollen Parkplatz zählen.
- Der Bus fährt in der 3D-Ansicht von allein alle Haltestellen an, mit der Haltestelle rechts, und hält dort etwa vier Sekunden. Ab sieben Haltestellen fahren zwei Busse.
- Neue Prüfregeln (alle rot): nicht an einer geraden Straße mit Gehweg, zu nah an Kreuzung, Kreisverkehr, Zebrastreifen, Ampel oder Bahnübergang, zwei Haltestellen zu nah auf derselben Seite, mehr als acht Haltestellen, Platz des Häuschens oder des Parkplatzes nicht frei, Einfahrt zu nah an Kreuzung oder Haltestelle, der Bus erreicht eine Haltestelle nicht oder bleibt stecken. Die automatischen Laternen halten Abstand zu Schild und Einfahrt.

## S 0.35.0

Ampeln an Kreuzungen.

- Neu in der Gruppe „Straßen und Wege“: der Knopf „Ampel“. Tippe in die Nähe einer Kreuzung oder Einmündung, die Ampel springt genau auf ihre Mitte. Masten, Haltelinien und Furten kommen von allein an jede Straße der Kreuzung. An einem Kreisverkehr gibt es keine Ampel, und an jeder Kreuzung höchstens eine.
- Schiebst du eine Straße der Kreuzung, rückt die Ampel mit. Löschst du sie und es bleibt keine Kreuzung, fällt die Ampel weg. Eine Ampel selbst lässt sich nur an eine andere freie Kreuzung schieben; kopieren und drehen gibt es nicht, sie richtet sich selbst aus.
- Neue Prüfregeln (alle rot): Ampel nicht an einer Kreuzung, am Kreisverkehr, zwei an derselben Kreuzung, eine Straße der Kreuzung zu kurz zum Halten, zu nah an einem Bahnübergang oder Zebrastreifen, Laterne, Baum, Stück oder Haus auf dem Platz eines Masts. Die automatischen Laternen halten Abstand zu den Masten.
- In der 3D-Ansicht schalten die Ampeln wie im Spiel, und die Autos halten bei Rot.
- Der gelbe Hinweis „Selbst gebautes Gebäude …“ an einem Gebäude aus „Als Gebäude übernehmen“ nennt jetzt seinen Namen statt der Kennung „bau:…“.

## S 0.34.1

Türen und Wege genauer, Tippen ohne Warten.

- Tippst du mit „Tür setzen“ an ein Haus, kommt die Tür sofort. Rechnet das Werkzeug die Fassade noch, steht kurz „Fassade wird berechnet …“ und die Tür kommt danach an die getippte Stelle. Vorher konnte das Werkzeug dabei einen Moment hängen.
- Liegt dein Finger auf einer Tür des Hausmodells, landen Tür und Marke immer auf ihrer Mitte, auch wenn du etwas links oder rechts daneben tippst. Vorher rutschte die Tür bei manchen Häusern auf den Rahmen neben der Glastür.
- Der Weg von der Tür zur Straße läuft jetzt gerade aus der Tür, wenn nötig um die Ecke des Hauses, und trifft die Straße zum Schluss quer. Er hat runde Ecken wie ein Fußweg.
- Ein Fund an einer Tür nennt den Namen des Hauses („Kaufhaus“) statt der Kennung („kaufhaus“).
- Ist die Stadt zu teuer, steht dieser Fund in der Prüfliste ganz oben.

## S 0.34.0

Die Grenzen der Stadt live sehen.

- Unten links steht die Leiste „Grenzen live“. Sie zeigt nach jeder Änderung, wie nah die Stadt an den Grenzen des Spiels liegt (Dreiecke und Zeichenaufrufe), für die Gesamtansicht und für die teuerste Stelle aus der Nähe. Die Zahl vorne sagt, welcher Wert den Balken füllt, in Klammern steht der andere. Der Balken ist grün, ab drei Vierteln gelb und über der Grenze rot.
- Liegt die Stadt über der Grenze, zeigt die Prüfliste den roten Fund „Stadt zu teuer“ mit der Stelle. Solange er da ist, sind „Stadt-Datei speichern“ und „An CC senden“ gesperrt.
- Neu: die Wärmekarte (Knopf oben über der Karte oder Taste W). Sie färbt die Stadt von oben je Feld nach der Zahl der Dreiecke, von Blau bis Rot. Nur zum Ansehen, sie ändert nichts.
- Die 3D-Ansicht zeichnet oft vorkommende Dinge (Büsche, Steine, Geschenke) wie das Spiel in einem Zug.

## S 0.33.0

Türen frei setzen und Funde in der Prüfliste antippen.

- „Tür setzen“ legt die Tür jetzt auf die Wand, die du siehst, auch wenn das Haus vorne Schaufenster, Nischen oder Vorsprünge hat. Tippst du vor ein Schaufenster und „Einrasten“ ist an, rückt die Tür auf die nächste glatte Stelle derselben Wand oder auf eine Tür des Hausmodells; ein gelber Hinweis sagt, dass sie gerückt ist. Gibt es an der Wand keine glatte Stelle, sagt das der Hinweis, und du wählst eine andere Wand.
- Die Tür steht immer ganz auf einer Wand, mindestens 0,3 Felder von der Ecke. Ziehst du sie über das Ende der Wand hinaus, bleibt sie an dieser Wand, bis dein Finger wirklich vor der Nachbarwand steht.
- An selbst gebauten Häusern wird beim Tippen auf ein Fenster im Erdgeschoss das Fenster zur Tür (die alte Tür wird zum Fenster). Das ist ein Schritt, „Rückgängig“ stellt beides wieder her.
- Jeder Fund in der Prüfliste mit einer Stelle zeigt rechts einen Pfeil. Antippen springt hin: in der Draufsicht steht die Stelle mittig und das Stück dort ist gewählt, in der 3D-Ansicht fährt die Kamera hin (die Neigung bleibt), im Innenraum steht die Stelle mittig, im Gebäude-Editor wird die Ebene des Teils gezeigt und das Teil gewählt. Funde ohne Stelle haben keinen Pfeil und lassen sich nicht antippen.
- Fehler behoben: Ein Fund an einer Tür nannte statt des Orts manchmal den Namen der Firma aus dem Probestand („Probe“). Jetzt steht dort der Name des Orts aus der Karte.

## S 0.32.0

Die 3D-Ansicht zeichnet die Stadt so sparsam wie das Spiel.

- Häuser außerhalb des Bilds werden nicht gezeichnet. Weit herausgezoomt zeigen Häuser und Festschmuck eine vereinfachte Form, von nah bleibt alles wie bisher.
- „Grenzen messen“ zeigt dadurch kleinere Zahlen: die heutige Stadt braucht in der Gesamtansicht (Nacht, Winter, Weihnachten) rund 40 Prozent weniger Dreiecke.

## S 0.31.0

Häuser färben, richtige Türen, Fabrikhallen bauen und große Katalog-Stücke als Gebäude übernehmen.

- Neuer Knopf „Farbe“ unter „Ausgewähltes Stück“ an jedem Haus: Fassade, Dach und Fensterrahmen bekommen eine von 12 festen Farben oder eine eigene Farbe (drei Regler mit Vorschau). Die Tür gibt es in Braun, Schwarz, Weiß und Cremefarben. „Wie vorher“ nimmt die Farbe wieder weg. Jede Wahl ist ein Schritt, die Ansicht in 2D und 3D folgt sofort. Auch im Gebäude-Editor gibt es die Farbwahl; ein Blueprint nimmt seine Farben mit.
- Die Tür eines selbst gebauten Hauses sieht wie eine Tür aus: farbiges Türblatt mit Klinke, bündig in der Wand.
- Im Gebäude-Editor gibt es die Gruppe „Industrie (Halle)“: Hallenwände, Fenster, Tor, Ecken, Boden und Dach der Fabrik auf einem feineren Raster (ein Drittel Feld). Ein Gebäude ist entweder ein Wohnhaus oder eine Halle; beides gemischt ist rot. Neue Gruppe „Dachaufsätze“: Schornsteine, Tanks und Solarplatten für beide Arten. Die Grenze von 8 000 Dreiecken bleibt.
- Neuer Knopf „Als Gebäude übernehmen“ an einem Stück aus dem Katalog: das Stück wird ein Gebäude mit Tür, Weg zur Straße und Innenraum. Danach gehen „Tür setzen“, der Innenraum und „Als Blueprint speichern“ wie bei jedem eigenen Gebäude. Ein Effekt kann kein Gebäude werden.
- „Tür setzen“ geht jetzt auch an eigenen Gebäuden mit Innenraum.
- Beim Setzen einer Reihe zeigt die Zahl neben − und + immer den gewählten Abstand.
- Fehler behoben: Stand eine Laterne ohne Straße in der Nähe, blieb die 3D-Ansicht leer.

## S 0.30.0

Mehrere Stücke auf einmal bearbeiten und Stücke als Reihe setzen.

- Neuer Knopf „Mehrere wählen“ oben links (Taste U), in der Karte von oben und in der 3D-Ansicht. Danach nimmt jedes Antippen ein Stück zur Auswahl dazu oder wieder heraus. Ein Finger über freie Fläche zieht einen Rahmen und wählt alles darin.
- Mit der Maus geht das auch ohne den Knopf: Umschalt+Klick nimmt ein Stück dazu, Umschalt+Ziehen über freie Fläche zieht einen Rahmen. Strg+A wählt alle Stücke der Stadt.
- Die gewählten Stücke sind farbig umrandet, ein Schild zeigt, wie viele es sind. Wer eins davon zieht, schiebt alle zusammen (ohne Einrasten). Rechts gibt es „Alle drehen“, „Alle kopieren“, „Alle löschen“ und „Auswahl aufheben“; die Tasten R, Strg+D, Entf und die Pfeiltasten wirken auf alle.
- Jede dieser Aktionen ist ein einziger Schritt: einmal „Rückgängig“ stellt alles wieder her.
- Beim Drehen drehen sich alle Stücke um ihre gemeinsame Mitte um ein Viertel. Ein Kreisverkehr nimmt seine Zufahrten und Laternen mit, Zebrastreifen bleiben auf ihrer Straße. Häuser mit Ort und der Paketplatz lassen sich wie bisher nicht löschen; sie bleiben dann gewählt.
- Bäume und Stücke aus dem Katalog lassen sich als Reihe setzen: beim Setzen den Schalter „Als Reihe setzen“ einschalten, dann Anfang antippen und Ende antippen (oder mit dem Finger in einem Zug ziehen). Abstand mit − und + wählbar, dazu „Beide Seiten“ und „Zufällig drehen“.
- Die Vorschau zeigt jedes Stück der Reihe grün oder rot und rechts die Zahl der Stücke und „+n Dreiecke“. Rote Stellen (auf der Fahrbahn, im Haus, im Wasser, auf dem Gleis, auf einem Fußweg, an einem Baum oder einer Laterne) werden ausgelassen und gezählt. Die ganze Reihe ist ein Schritt; danach sind ihre Stücke gewählt.

## S 0.29.0

Drei neue Pakete im Katalog: eine Fabrik, viel Natur und ein Lagerplatz. Der Katalog hat jetzt 2 073 Stücke aus 26 Paketen.

- Fabrik (143 Stücke, Kenney Factory Kit): Hallenwände, Hallentore, Laufstege mit Treppen, Fließbänder, Rohre aus Stahl und Glas, Maschinen, Kran, Greifarme, Trichter, Kolben, Zahnräder, Schaltpulte, Bodenmarkierungen und Warnleuchten.
- Natur (329 Stücke, Kenney Nature Kit): viele Bäume (auch im Herbst und dunkel), Fichten, Palmen, Sträucher, Blumen, Pilze, Felsen und Steine, Klippen, Wasserfälle, Brücken aus Holz und Stein, Wegplatten, Weidezäune, Äcker mit Mais und Weizen, Zelte, Lagerfeuer und ein Kanu.
- Lagerplatz (80 Stücke, Kenney Survival Kit): Fässer, Kisten, Truhe, Holzzäune mit Tor, Blechplatten, Gerüste aus Holz und Metall, Werkbänke, Werkzeug, Baumstämme, Holz- und Steinhaufen und Wegweiser.
- Alle neuen Stücke haben deutsche Namen und sind über die Suche zu finden, auf Deutsch und auf Englisch.
- Die neuen Stücke stehen in den bekannten Gruppen, zum Beispiel Bäume in „Bäume und Natur“, Hallenwände in „Häuser und Bauteile“ und Maschinen in „Technik und Freizeit“.

## S 0.28.0

Türen selbst setzen, und die leeren Schilder an den Häusern sind weg.

- Unter „Ausgewähltes Stück“ gibt es bei Häusern und Gebäuden den Knopf „Tür setzen“. Danach tippst du eine Wand an, in der Karte von oben oder in der 3D-Ansicht. Die Tür kommt an diese Stelle, mindestens 0,3 Längen von einer Ecke entfernt. Der Weg führt von der Tür gerade hinaus und dann zur nächsten Straße.
- Die Tür lässt sich an der Wand entlang ziehen, auch um die Ecke auf eine andere Wand. Ist das Haus ausgewählt, kannst du die Tür in der Karte von oben auch direkt greifen und ziehen.
- Liegt eine Tür des Hausmodells in der Nähe, rastet die Tür auf ihre Mitte ein (nur mit „Einrasten“ an).
- Setzen und Ziehen sind je ein Schritt und lassen sich rückgängig machen. „Tür setzen beenden“, Escape oder ein Rechtsklick beenden das Setzen.
- Das geht auch bei Orten mit Innenraum, nach „Aussehen tauschen“ und beim Zuhause. Im Spiel kommt die Figur dann durch die neue Tür ins Haus.
- „Tür dazu“ setzt eine neue Tür jetzt auf die Wand, die zur nächsten Straße zeigt (bisher immer auf die Vorderseite).
- Türen sitzen jetzt sauber in der Wand: Rastet eine Tür auf die Tür eines Bauteils oder Hausmodells ein, wird keine zweite Tür mehr davor gezeichnet. Die Prüfung meldet rot, wenn eine Tür nicht sauber in der Wand sitzt, zum Beispiel auf einem Fenster oder an einem Vorbau. Dann die Tür auf eine glatte Wand oder auf die Tür des Modells setzen.
- Die farbigen Platten ohne Schrift an acht Häusern werden nicht mehr gezeichnet, wie im Spiel.

## S 0.27.0

Drei kleine Werkzeuge für die Karte von oben: ein Maßband, Ebenen zum Ein- und Ausblenden und Notizen.

- Oben links über der Karte stehen jetzt die Knöpfe „Wählen“, „Maßband“, „Ebenen ▾“ und „Notiz“.
- Maßband (Taste L): erstes Antippen setzt den Anfang, zweites das Ende, ein drittes beginnt eine neue Messung. Die Länge steht in Feldern mit einer Nachkommastelle (z. B. „3,5 Felder“) über der Linie und rechts in der Spalte. Die Punkte rasten an Ecken und Mitten von Häusern, Straßen und anderen Stücken ein. Das Maßband geht auch in der 3D-Ansicht am Boden. Es ist nur zum Ansehen: Es ändert nichts an der Stadt und ist kein Schritt zum Rückgängigmachen. Escape oder „Maßband wegnehmen“ löscht die Messung.
- Ebenen: In der Liste „Ebenen ▾“ blendest du Bäume und Grün, Laternen, Katalog-Stücke, Beschriftungen, Wasser, Wege, Notizen, Funde und die Zahl der Aufgaben in der Karte von oben aus und wieder ein. Ausgeblendete Stücke lassen sich nicht anwählen. Neben dem Knopf steht, wie viele Ebenen aus sind. Die Wahl bleibt auch nach einem Neustart. Setzt du ein Stück einer ausgeblendeten Ebene, wird sie wieder eingeblendet. Die 3D-Ansicht zeigt immer alles.
- Notizen (Taste N): kleine gelbe Zettel in der Karte von oben, zum Beispiel „hier kommt der Bahnhof hin“. Setzen, Text ändern, verschieben, kopieren und löschen ist je ein Schritt und lässt sich rückgängig machen. Notizen stehen nur in deinem Projekt, nie in der Stadt-Datei und nie im Spiel.

## S 0.26.0

Laternen stellen sich jetzt von selbst an die Straßen, und es gibt Zebrastreifen.

- Legst du eine Straße an oder änderst sie, stellt das Werkzeug an ihr Laternen auf: alle 3,5 Längen eine, abwechselnd links und rechts, in Kurven außen. An Kreuzungen, vor Türen und Wegen, am Bahnübergang, auf Zebrastreifen und am Kreisverkehr bleibt Platz. Steht etwas im Weg, rückt die Laterne ein Stück zur Seite oder fällt weg.
- Selbst gesetzte Laternen bleiben immer stehen; die automatischen halten Abstand zu ihnen. Löschst du eine automatische Laterne, merkt sich das Projekt das, und sie kommt an dieser Stelle nicht wieder. Verschiebst du eine, gilt sie danach als selbst gesetzt. In der Auswahl steht bei einer automatischen Laterne „(automatisch)“.
- Der Knopf „Laternen neu verteilen“ (Gruppe „Natur und Licht“) stellt alle automatischen Laternen an allen Straßen neu auf. Die heutige Stadt 1 behält ihre Laternen, solange du keine Straße änderst.
- Neuer Knopf „Zebrastreifen“ (Gruppe „Straßen und Wege“), in der Karte von oben und in der 3D-Ansicht. Der Zebrastreifen legt sich quer genau auf die Mitte einer geraden Straße und lässt sich nur längs der Straße schieben. Schiebst du die Straße, wandert er mit; löschst du sie, fällt er weg.
- Im Spiel geht die Figur über eine Straße mit Gehweg nur an einem Zebrastreifen. Die Prüfung meldet rot, wenn ein Zebrastreifen in einer Kurve, im Kreisverkehr, auf einer Straße ohne Gehweg, zu nah an Kreuzung, Kreisverkehr, Bahnübergang oder einem anderen Zebrastreifen liegt oder wenn eine Laterne oder ein Stück darauf steht. Kommt die Figur nicht mehr zu einem Ort, schlägt die Prüfung vor, einen Zebrastreifen zu setzen.
- Öffnest du eine leere Stadt über „Projekt öffnen“, schrieb danach jede Änderung draußen eine Fehlerzeile in `fehler.log`, und die Prüfung im Innenraum lief nicht neu. Das ist behoben; es ging dabei nichts verloren.

## S 0.25.1

Deine Projekte liegen am PC jetzt an einem sicheren Ort, und das Werkzeug aktualisiert sich am PC wieder selbst.

- Am Windows-PC lagen Projekte, Blueprints, Sicherungen und Exporte bisher im selben Ordner wie das Programm. Eine neue Installation (Setup) oder das Deinstallieren hat diesen Ordner geleert, die Projekte waren dann weg. Jetzt liegen alle Daten im Ordner `AppData\Roaming\Fachinformatiker-Stadtbau` (wie bei der Lernplattform). Beim ersten Start werden Projekte, Blueprints, Sicherungen, Exporte und Einstellungen aus dem alten Ordner dorthin kopiert. Dabei wird nichts gelöscht und nichts überschrieben.
- „Nach Updates suchen“ fand am PC nie eine neue Version: die Adresse von GitHub war unvollständig. Das ist behoben. Jeder Schritt des Updates steht jetzt in der Datei `update.log` im Datenordner, damit ein Fehler später nachzulesen ist. Ein Fehler bei der Suche zeigt jetzt immer ein Fenster.
- Die Update-Suche hält Störungen bei GitHub aus: Sie lädt nur noch die Angaben zur neuesten Version (vorher die aller früheren Versionen), und antwortet GitHub mit einer Störung, versucht sie es bis zu viermal mit kurzer Pause.
- Im Fenster „Projekt öffnen“ gibt es den Knopf „Stadt-Datei als neues Projekt öffnen“. Er macht aus einer Stadt-Datei (die mit „Stadt-Datei speichern“ oder „An CC senden“ entstand) ein neues Projekt. Ein vorhandenes Projekt wird nie überschrieben; gibt es den Namen schon, bekommt das neue Projekt eine Nummer dazu.
- Mit zwei oder mehr Bildschirmen am PC steht im Menü „Einstellungen“ der Eintrag „Bildschirm für Vollbild“. Dort wählst du, auf welchem Bildschirm das Vollbild erscheint; die Wahl gilt auch beim nächsten Start.

## S 0.25.0

Die Prüfung erkennt jetzt, wenn ein Stück den Eingang eines Hauses versperrt, und die Karte von oben zeigt deutsche Namen.

- Steht ein Stück aus dem Katalog direkt vor einer Tür (auf der Tür oder auf dem ersten Stück des Fußwegs), meldet die Prüfung das rot: im Spiel käme die Figur nicht ins Haus. Das gilt für die Türen aller Orte und Gebäude. Effekte wie der Stern versperren nichts und bleiben erlaubt.
- Gebäude ohne Ort tragen in der Karte von oben ihren deutschen Namen wie in der Liste „Modell“ (zum Beispiel „Stellwerk“ statt „stellwerk“), ein Bahnsteig heißt „Bahnsteig“.

## S 0.24.0

Vorgegebene Gebäude bekommen auf Wunsch eine Tür, und die Bahnhöfe stehen wieder in der Liste.

- Unter „Ausgewähltes Stück“ steht bei jedem Gebäude ohne Innenraum der Knopf „Tür dazu“. Er setzt eine Tür mitten auf die Vorderseite und legt einen Fußweg zur nächsten Straße, wenn nötig um das Haus herum. Steht das Haus nah vor einer Straße, rückt es an den Gehweg wie die Läden. Ein Knopfdruck ist ein Schritt, „Rückgängig“ nimmt ihn zurück.
- „Tür entfernen“ nimmt Tür und Fußweg wieder weg. Das geht auch in Projekten, die schon vorher angelegt wurden.
- Findet der Weg keine Straße, kommt die Tür trotzdem, mit einem gelben Hinweis.
- Steht dasselbe Gebäude zweimal in der Stadt, bekommt das zweite eine eigene Kopie („Wohnung 2“), damit jedes seine Tür hat. Wird das Haus gelöscht, verschwindet die Kopie mit.
- „Bahnhof Talheim“ und „Talheim-Nord“ stehen wieder in der Liste „Modell“. Mit Tür bleibt der Bahnsteig als eigenes Stück stehen. Steht ein Bahnhof weiter als 1,5 vom Gleis, kommt ein gelber Hinweis.
- Die Liste „Modell“ zeigt deutsche Namen wie im Spiel; die Kennung steht im Tipp.
- Rot ist eine Tür, die direkt auf ein anderes Haus oder ins Wasser zeigt.

## S 0.23.1

Ein Fußweg lässt sich jetzt bis an die Eingangstür eines Hauses ziehen.

- Mit „Fußweg ziehen“ rastet der Anfang oder das Ende an der Tür jedes Hauses ein, auch bei gedrehten Häusern, beim Stellwerk und bei eigenen Gebäuden. Der Weg geht dann gerade von der Tür weg. Das gilt in beide Richtungen (von der Tür zum Gehweg und vom Gehweg zur Tür), in der Draufsicht und in der 3D-Ansicht, mit Maus und Finger.
- Bisher landete ein Tipp an der Tür im Raster mitten im Haus, und die Vorschau war rot („führt durch das Haus“).
- Liegen Tür und Gehwegkante nahe beieinander, rastet der Punkt an der näheren von beiden ein. Mit „Einrasten“ aus bleibt der Punkt frei wie bisher.
- Ein Weg durch die Wand neben der Tür oder quer durch das Haus bleibt rot.

## S 0.23.0

Angefangene Projekte lassen sich jetzt löschen.

- Im Fenster „Projekt öffnen“ steht jedes Projekt in einem eigenen Kasten. Den Namen antippen öffnet das Projekt wie bisher, darunter steht „Löschen“.
- Vor dem Löschen fragt das Werkzeug nach; „Abbrechen“ ist vorgewählt. Das Projekt verschwindet erst nach „Löschen“.
- Zur Sicherheit legt das Werkzeug vorher eine Kopie der Projektdatei in den Ordner „sicherungen“ des Projekts (Name beginnt mit „geloescht_“). Klappt die Kopie nicht, bleibt das Projekt und das Werkzeug sagt, warum. Alle anderen Projekte, Sicherungen, Blueprints und gespeicherten Stadt-Dateien bleiben unberührt.
- Ist das Projekt gerade offen, wartet das Werkzeug laufende Arbeit ab. Gibt es eine nicht gespeicherte Änderung, fragt es, ob vorher gespeichert werden soll. Danach zeigt es die Startseite.
- Auch eine beschädigte Projektdatei lässt sich so löschen. Mit der Tastatur löscht die Taste Entf das Projekt, dessen Kasten gerade gewählt ist.

## S 0.22.1

Selbst entworfene Gebäude hindern das Speichern und Senden der Stadt nicht mehr.

- Steht ein Gebäude aus „Gebäude entwerfen“ in der Stadt, frei oder als neues Aussehen eines Orts, lässt sich die Stadt-Datei jetzt speichern und an CC senden. Vorher war das gesperrt.
- Ein gelber Hinweis erinnert in beiden Fällen daran, dass das Spiel diese Gebäude erst zeigt, wenn CC die Stadt einbaut. Rote Funde sperren weiter wie bisher.

## S 0.22.0

Du siehst jetzt, welche Aufgaben der Spielgeschichte an welchem Ort der Stadt spielen. Das Werkzeug zeigt das nur an; an der Spielgeschichte ändert sich nichts.

- In der Draufsicht steht an jedem Haus mit Aufgaben eine Zahl: so viele Aufgaben der Spielgeschichte spielen dort. Wiederkehrende Aufträge und Zwischenfälle zählen nicht mit.
- Wählst du einen solchen Ort, zeigt eine gelbe Zeile, wie viele Aufgaben dort spielen. Verschieben und „Aussehen tauschen“ ändern daran nichts. Rechts steht die Karte „Spielgeschichte an diesem Ort“ mit allen Aufgaben, wiederkehrenden Aufträgen und Zwischenfällen und dem Tag, ab dem sie kommen.
- Neuer Reiter „Spielgeschichte“: Er zeigt die „Zusammenhänge“, je Ort einen Kasten, von links nach rechts nach dem Tag, an dem der Ort ins Spiel kommt. Die Linien zeigen, welche Aufgabe erst nach welcher kommt; sie kreuzen sich nie. „Alle zeigen“ klappt die Aufgaben eines Orts auf, „Alle aufklappen“ alle Orte. Einen Kasten antippen zeigt rechts seine Spielgeschichte. Zoomen und Schieben gehen wie in der Draufsicht, „Alles zeigen“ passt alles ins Fenster.
- „Aufgabe → Ort“ zeigt alle Aufgaben als Liste mit Tag, Ort, Auftraggeber und Vorgänger, mit Suche und Filtern nach Ort, Tag und Person. „Alle in der Spielgeschichte“ auf der Karte eines Orts öffnet die Liste ab dem Tag, an dem der Ort ins Spiel kommt, und hebt seine Aufgaben hervor.

## S 0.21.0

Ein Ort kann jetzt ein anderes Aussehen bekommen.

- Wähle in der Draufsicht einen Ort und tippe rechts auf „Aussehen tauschen“. Die Liste zeigt deine Blueprints mit Tür und die Gebäude der Stadt mit Tür, zum Beispiel das Stellwerk. Tippst du eine Vorlage an, erscheint das neue Haus als Schatten: grün, wenn es passt, rot mit dem Grund, wenn nicht. „Übernehmen“ tauscht das Haus in einem Schritt; Rückgängig geht.
- Name, Aufgaben, Kunde, Innenraum und Spielstände des Orts bleiben. Die Mitte des Hauses bleibt, die Tür zeigt zur selben Seite wie vorher, der Fußweg folgt dem alten Weg.
- Steht das gewählte Gebäude noch als eigenes Haus in der Stadt (z. B. das Stellwerk), sagt das Werkzeug, dass du es zuerst löschen musst. Danach ist es weiter in der Liste.
- Hatte das alte Haus einen Bahnsteig, bleibt er als eigenes Stück am Gleis stehen. Du kannst ihn verschieben oder löschen; ein Ort ohne Bahnsteig ist erlaubt und erscheint nur gelb. Ein Bahnsteig auf dem Gleis ist rot.
- „Altes Aussehen zurück“ bringt das Haus aus der Ausgangsstadt wieder, mit seinem Bahnsteig.
- Das Zuhause lässt sich noch nicht tauschen.
- Neu unter „Ausgewähltes Stück“: das Feld „Name des Orts“. Neuen Namen eingeben und „Namen übernehmen“ antippen; das ist ein Schritt, Rückgängig geht. Ein leerer, doppelter oder zu langer Name (mehr als 28 Zeichen) geht nicht. Das Spiel zeigt den neuen Namen auf dem Schild und in der Ortsliste; Aufgaben, Kunde und Innenraum bleiben.
- Die Prüfung erkennt gedrehte Häuser jetzt richtig und lässt keine Stadt-Datei mehr durch, die das Spiel nicht laden könnte.

## S 0.20.0

Die Autos in der 3D-Ansicht fahren abwechslungsreicher.

- In einer Stadt mit Kurven oder einem Kreisverkehr biegen die Autos an jeder Kreuzung zufällig ab, statt alle dieselbe feste Runde zu drehen. Nach mindestens acht Abzweigungen fahren sie auf dem kürzesten Weg zurück zu ihrem Start und beginnen von vorn.
- Im Spiel wechseln die Wege jeden Spieltag. Das Werkzeug zeigt immer die Wege des ersten Spieltags, damit du nach jeder Änderung dasselbe Bild siehst.
- Die Prüfung „Hier bleibt ein Auto stecken“ prüft die Wege des ersten Spieltags wie bisher.

## S 0.19.0

Selbst entworfene Gebäude haben jetzt begehbare Obergeschosse.

- Speicherst du im Editor „Gebäude entwerfen“ ein Gebäude mit mehreren Stockwerken als Blueprint, bekommt sein Innenraum für jedes Obergeschoss mit Wänden eine Etage. Jede Etage ist so groß wie die Grundfläche ihres Stockwerks, ein Raum über die ganze Fläche. Das Dach wird keine Etage.
- Ein Treppenhaus kommt gleich mit: Treppen an derselben Stelle auf jeder Etage, im Erdgeschoss hinten im Flur. Damit ist jede Etage sofort begehbar. Du kannst die Treppen danach wie gewohnt verschieben, löschen oder durch einen Fahrstuhl ersetzen.
- Änderst du später den Entwurf, bleiben eingerichtete Etagen, wie sie sind. Passt eine Etage nicht mehr zu ihrem Stockwerk, erscheint ein gelber Hinweis mit dem Knopf „Vorschlag neu“; er legt die Obergeschosse und das Treppenhaus neu an, das Erdgeschoss bleibt. Rückgängig holt die alten Etagen zurück.
- Eine Etage darf nie über die Grundfläche ihres Stockwerks hinausragen; das zeigt die Prüfung rot.
- Die 3D-Ansicht zeigt jetzt jeden Ort, den die Draufsicht zeigt. Bisher fehlte das „Rechenzentrum Lokschuppen“, weil die Serverfarm in der Vorschau nicht freigeschaltet war; die Prüfung prüft es jetzt auch.
- Blueprints und Projekte aus älteren Versionen bleiben lesbar. Ein Gebäude ohne Etagen bekommt sie beim nächsten Speichern oder mit „Vorschlag neu“.

## S 0.18.0

Der volle Katalog spricht jetzt Deutsch.

- Alle 1 521 Stücke im Katalog haben einen deutschen Namen, zum Beispiel „Einbaukühlschrank“ statt „Kitchen fridge built in“. Die Namen stehen auf den Kacheln, bei „Ausgewähltes Stück“ und in den Prüf-Funden.
- Die Suche findet ein Stück weiter mit dem deutschen und mit dem englischen Namen. Der englische Name steht im Tipp der Kachel.
- Ist ein Wort zu lang für die Kachel (zum Beispiel „Badezimmerschrank“), steht dieser Name etwas kleiner da, damit kein Wort mitten drin getrennt wird.
- Deine Projekte, Blueprints und Stadt-Dateien bleiben, wie sie sind; nur die Anzeige ist neu.

## S 0.17.0

Die Knöpfe sind neu geordnet: weniger auf einmal, das Wichtige immer zur Hand.

- Oben links steht dein Projekt mit „gespeichert ✓“. Rechts gibt es zwei Menüs: „Projekt“ (neues Projekt, öffnen, speichern, Stadt-Datei für das Spiel speichern oder an CC senden) und „Einstellungen“ (helle oder dunkle Farben, Vollbild, nach Updates suchen, Tastenkürzel, Version). „Werkzeug beenden“ bleibt ganz rechts.
- Die Ansichten „Stadt von oben“, „Innenräume“, „3D-Ansicht“ und „Gebäude entwerfen“ stehen als eine Leiste darunter, die gewählte ist farbig. Daneben nehmen zwei Pfeile die letzte Änderung zurück oder machen sie wieder.
- Links in „Stadt von oben“ gibt es ein Suchfeld und vier Gruppen zum Aufklappen: „Straßen und Wege“ (mit Kurven, Kreisverkehr, Ziehen und Bahn), „Natur und Licht“, „Wasser“ und „Gebäude“ (mit deinen Blueprints). Es ist immer nur eine Gruppe offen, das Werkzeug merkt sich welche. „Voller Katalog“ steht immer unten.
- Rechts steht „Ausgewähltes Stück“ immer oben. „Prüfen“ zeigt im Kopf, wie viele rote Funde es gibt. „Innenräume öffnen“ ist zugeklappt. In der 3D-Ansicht kommen „Vorschau“ (Tag/Nacht, Jahreszeit, Fest, Figur laufen lassen) und die Grenzen dazu; die Erklärung der 3D-Ansicht steht hinter dem Knopf „?“.
- Die Knöpfe für die Kamera (näher, weiter, alles zeigen, kippen) und der Schalter „Einrasten“ liegen in einer kleinen Karte unten rechts in der Ansicht. „Ganze Stadt zeigen“ lässt darunter Platz, damit die Karte keinen Hausnamen verdeckt.
- Im Reiter „Innenräume“ stehen die Etagen jetzt rechts unter „Ausgewähltes Stück“.
- Das Fenster „Tastenkürzel“ (Taste F1 oder ?, oder im Menü „Einstellungen“) zeigt alle Tasten.
- Funde an einem eigenen Gebäude nennen jetzt seinen Namen statt „bau:…“.
- Deine Projekte und Blueprints bleiben, wie sie sind.

## S 0.16.0

Häuser bekommen Etagen: Obergeschosse mit Treppe oder Fahrstuhl.

- Im Reiter „Innenräume“ steht links die Etagenliste: Erdgeschoss, dann die Obergeschosse. Ein Knopf zeigt die Etage, „Etage hinzufügen“ legt eine neue oben an (bis zum 4. Obergeschoss). Eine neue Etage bekommt die Außenwände des Erdgeschosses als Vorschlag.
- Etagen lassen sich umbenennen und löschen, aber nicht das Erdgeschoss und keine Etage, zu der eine Treppe oder ein Fahrstuhl führt.
- Im Katalog gibt es die Gruppe „Treppe und Fahrstuhl“. Wählst du eine gesetzte Treppe, stellst du rechts bei „Ziel“ die Etage darüber oder darunter ein; das Werkzeug setzt das Gegenstück an dieselbe Stelle der anderen Etage. Beim Fahrstuhl hakst du alle Etagen an, auf denen er hält.
- Ein blauer Pfeil zeigt, wo die Figur nach dem Wechsel ankommt und wohin sie schaut. Den Pfeil kannst du ziehen; „Blick drehen“ dreht ihn. Verschiebst du die Treppe, wandert der Pfeil mit.
- Die Prüfung meldet rot: Etage größer als das Erdgeschoss, mehr als vier Obergeschosse, Etage nicht erreichbar, Treppe ohne Ziel, Ankunft nicht frei, oben ist eine Ware zu Fuß nicht erreichbar, eine Etage hat eine Eingangstür.
- Der Export nimmt die Etagen mit; ein Blueprint eines Hauses mit Etagen auch.
- Deine Projekte und Blueprints bleiben, wie sie sind.

## S 0.15.0

Die Bahn lässt sich jetzt selbst bauen: setzen, ziehen und mit Bögen versehen.

- Links gibt es die neue Gruppe „Bahn“ mit dem Knopf „Bahn“: er setzt ein gerades Gleis mit drei Eckpunkten. Ziehe den mittleren Punkt zur Seite, dann biegt das Gleis in einem Bogen. Mit „Eckpunkt dazu“ und „Eckpunkt weg“ formst du es weiter.
- Neben „Fluss ziehen“ steht „Bahn ziehen“: Anfang antippen, Ende antippen, und das Werkzeug legt das Gleis mit Geraden und Bögen (Radius 4,5, wenn es passt, sonst 3). Die Vorschau ist grün oder rot mit dem Grund.
- Tippst du einen Eckpunkt der Bahn an, wählst du rechts den Radius: 3 oder 4,5. Enger geht es nicht, sonst ragten die Wagen über die Schienen.
- Ein Gleisende rastet am Ende eines anderen Gleises ein (gleiche Richtung) oder rechtwinklig am Kartenrand. Ziehst du einen Eckpunkt so, dass das Gleis eine gerade Straße fast quer kreuzt, legt es sich genau quer: der Bahnübergang wird gerade.
- Gleise drehen wie Flüsse in Schritten von 15 Grad, lassen sich kopieren und löschen; das Gleis von Talheim kannst du jetzt auch wählen und bearbeiten.
- Die Prüfung meldet rot: Gleise kreuzen sich oder liegen zu nah (Weichen gibt es nicht), ein Bogen ist zu eng gezeichnet, ein Gleis führt durch Wasser, eine Straße quert es flacher als 45 Grad oder in einem Bogen.
- In der Draufsicht sieht das Gleis jetzt aus wie im Spiel: ein glattes Schotterbett mit Schwellen statt einer gestrichelten Linie.
- Beim Ziehen steht der Grund einer roten Vorschau jetzt sofort im Hinweis links, nicht erst nach dem zweiten Tipp.
- Deine Projekte und Blueprints bleiben, wie sie sind.

## S 0.14.0

Straßen, Fußwege und Flüsse lassen sich jetzt von Punkt zu Punkt ziehen: Anfang antippen, Ende antippen, fertig.

- Links gibt es drei neue Knöpfe: „Straße ziehen“, „Fußweg ziehen“ und „Fluss ziehen“. Tippe den Anfang an und dann das Ende. Am Tablet kannst du auch mit einem Finger vom Anfang bis zum Ende ziehen. Bis zum zweiten Tipp zeigt eine Vorschau genau, was entsteht: grün, wenn es passt, rot mit dem Grund, wenn nicht.
- Das Werkzeug verbindet Anfang und Ende selbst mit Geraden und Bögen und nimmt den größten Radius, der passt. Straßenbögen drehen in Schritten von 7,5 Grad und mindestens 15 Grad, damit sie im Spiel ohne Lücke anschließen.
- Der Anfang und das Ende rasten ein: eine Straße an ein freies Straßenende oder quer an eine gerade Straße, ein Fußweg an die Gehwegkante oder an das Ende eines anderen Fußwegs, ein Fluss an ein Flussende oder rechtwinklig an den Kartenrand. Mit dem Schalter „Einrasten“ aus liegt alles frei.
- Jedes Ziehen ist ein Schritt: „Rückgängig“ nimmt alles auf einmal zurück. Passt keine Verbindung, ändert sich nichts.
- Abbrechen: Escape, Rechtsklick oder „Setzen beenden“; am Tablet zwei Finger, dann bewegt sich nur die Ansicht. Das geht in der Draufsicht und in der 3D-Ansicht.
- Neu ist die Art „Fußweg“: ein Weg nur zum Gehen, ohne Autos und ohne Mittellinie. Du kannst ihn wählen, schieben, kopieren und löschen. Die Prüfung meldet rot, wenn er durch ein Haus, durch Wasser oder über das Gleis führt, wenn ein Baum, eine Laterne oder ein Katalog-Stück darauf steht oder wenn eine Ecke zu eng ist.
- Die festen Knöpfe für Kurven und Kreisverkehre bleiben wie bisher.
- Deine Projekte und Blueprints bleiben, wie sie sind.

## S 0.13.0

Häuser lassen sich jetzt drehen, Straßen und Flüsse fein drehen, und vieles rastet von selbst an der richtigen Stelle ein.

- Häuser, Gebäude ohne Ort und Blueprints drehen in Vierteldrehungen (Taste R oder Knopf „Drehen“, auch schon beim Setzen). Tür, Fußweg und Schild drehen mit, der Fußweg läuft danach wieder zur nächsten Straße. Im Spiel steht das Haus genauso gedreht.
- Straßen, Kurven, Kreisverkehre, Flüsse und Teiche drehen in Schritten von 15 Grad (R vorwärts, Umschalt+R rückwärts). Straßen, Kurven und Flüsse haben in der Auswahl rechts ein Feld „Winkel (Grad)“: dort stellst du den Winkel auf 1 Grad genau ein.
- Am Tablet (und mit der Maus) erscheint über dem gewählten Stück ein runder Drehgriff, in der Draufsicht und in der 3D-Ansicht. Ziehst du ihn mit einem Finger um das Stück, dreht es sich in Rasten (Linien 15 Grad, alles andere 90 Grad). Zwei Finger bewegen wie bisher die Ansicht.
- Katalog-Stücke, Stege und Parks drehen weiter in Vierteldrehungen.
- Ein Haus legt sich beim Setzen und Schieben mit der Türseite genau an die Gehwegkante einer Straße davor (ohne Gehweg im Abstand wie die Läden in Stadt 1). Ein Katalog-Stück stellt sich mit der Rückseite an die äußere Gehwegkante.
- Ein Fluss rastet Ende an Ende an einen anderen Fluss ein oder rechtwinklig an den Kartenrand. Ziehst du einen Eckpunkt so, dass der Fluss eine Straße fast quer kreuzt, legt er sich genau quer: die Brücke wird so kurz wie möglich.
- Der Schalter „Einrasten“ (Taste E) schaltet all das aus: dann setzt und schiebst du frei in feinen Schritten von 0,1. Er ersetzt den bisherigen Schalter „Raster aus (feiner schieben)“.
- Deine Projekte und Blueprints bleiben, wie sie sind.

## S 0.12.1

Kurven und Straßen rasten jetzt sauber aneinander ein, auch wenn du sie mit dem Finger nur ungefähr an das Ende ziehst.

- Ziehst oder setzt du eine Kurve oder eine gerade Straße bis knapp an das Ende einer anderen Straße (bis knapp ein Feld daneben), springt sie genau an dieses Ende und dreht sich in dieselbe Richtung. Eine Kurve dreht sich dabei um höchstens 45 Grad, eine gerade Straße um höchstens 15 Grad.
- Eine gerade Straße rastet nicht mehr mitten in einen Bogen ein, sondern nur an das Ende der Kurve oder auf eine andere gerade Straße.
- Kurve an Kurve schließt jetzt ohne Lücke an: die Mittellinie läuft weiter.
- Stößt eine Kurve trotzdem quer an das Ende einer Straße, meldet die Prüfung das rot und sagt dir, was zu tun ist.
- Der Schatten einer Kurve in der 3D-Ansicht ist jetzt ein glatter Streifen ohne Zacken.
- Deine Projekte und Blueprints bleiben, wie sie sind.

## S 0.12.0

In der 3D-Ansicht fahren jetzt Autos auf deinen Straßen. Ihre Wege legt das Werkzeug von selbst aus deinem Straßennetz an.

- Die Autos fahren auf geraden Straßen, durch Kurven, an Einmündungen und Kreuzungen und durch den Kreisverkehr. Sie fahren rechts, im Kreisverkehr gegen den Uhrzeigersinn, und wer im Kreisverkehr fährt, hat Vorfahrt.
- Am Ende einer Sackgasse, auch am Rand der Karte, wendet ein Auto und fährt zurück.
- Wie viele Autos fahren, richtet sich nach der Länge deiner Straßen (ein Auto je 10 Felder Straße), höchstens sechs wie in der heutigen Stadt.
- Die Prüfung meldet rot, wenn eine Sackgasse zu kurz zum Wenden ist oder wenn ein Auto stecken bleiben würde.
- Stadt 1 behält ihre festen Autowege, solange sie keine Kurve und keinen Kreisverkehr hat.
- Deine Projekte und Blueprints bleiben, wie sie sind.

## S 0.11.0

Du kannst jetzt Kreisverkehre bauen, und die Mittellinie läuft über jeden Kurvenanschluss ohne Lücke.

- Links unter den Kurven gibt es die Knöpfe „Kreisverkehr klein“ (Radius 2) und „Kreisverkehr groß“ (Radius 3). Ein Kreisverkehr kommt mit Ring, Gehweg, Insel mit Rasen und Baum, vier geraden Zufahrten und vier Laternen am Rand.
- Schieben und Drehen nehmen die Zufahrten und die Laternen mit. Eine Zufahrt darf weg, mit drei Zufahrten bleibt der Kreisverkehr in Ordnung. Löschen nimmt nur den Ring, die Zufahrten bleiben als Straßen stehen.
- Die Prüfung meldet rot, wenn ein Kreisverkehr weniger als drei oder mehr als vier Zufahrten hat, eine Zufahrt nicht gerade auf die Mitte zielt, zwei Zufahrten näher als 60 Grad liegen, eine Straße den Ring kreuzt, ein Haus, Baum, Fluss, Teich oder die Bahn auf dem Kreisverkehr liegt, eine Laterne auf der Insel, auf dem Ring oder in einer Zufahrt steht oder der Kreisverkehr über den Rand der Karte ragt.
- Wo eine Kurve an eine gerade Straße oder an eine andere Kurve anschließt, läuft die Mittellinie jetzt im gleichen Takt weiter, ohne fehlenden oder doppelten Strich.
- Alles geht in der Draufsicht und in der 3D-Ansicht, mit der Maus und mit dem Finger.
- Deine Projekte und Blueprints bleiben, wie sie sind.

## S 0.10.0

Straßen können jetzt Kurven haben, und am Fluss wählst du den Bogen an jeder Biegung selbst.

- Links unter „Straße“ gibt es die Knöpfe „Kurve 90°“, „Kurve 45°“ und „S-Kurve“. Bei der Kurve 90° wählst du daneben den Radius 1, 2 oder 3; die Kurve 45° und die S-Kurve haben den Radius 2.
- Eine Kurve ist ein ganzes Stück: Schieben, Drehen und Kopieren nehmen sie immer ganz mit. Ihre Länge ist fest.
- Mit „Spiegeln“ (Taste M) biegt die Kurve zur anderen Seite ab, beim Setzen und bei einer gewählten Kurve. Drehen geht wie bisher mit „Drehen“ (Taste R).
- Liegt ein Ende der Kurve höchstens einen halben Schritt neben dem Ende einer anderen Straße, rastet die Kurve dort ein. So schließt sie ohne Lücke an.
- Kreuzungen und Einmündungen gehen nur auf geraden Stücken. Die Prüfung meldet rot, wenn eine Straße in den Bogen einer Kurve mündet, eine Kurve über den Fluss oder die Bahn führt oder ein Baum oder eine Laterne auf der Kurve steht. Gelb meldet sie ein Kurvenende, das knapp neben einer Straße endet, ohne anzuschließen.
- Am Fluss wählst du einen Eckpunkt und rechts den Bogen dort: 2 (eng), 3 (wie bisher) oder 5 (weit). Ist der Bogen zu eng für das Ufer, meldet die Prüfung das.
- Alles geht in der Draufsicht und in der 3D-Ansicht, mit der Maus und mit dem Finger.
- Deine Projekte und Blueprints bleiben, wie sie sind.

## S 0.9.1

Die Häuser und Bauteile sehen jetzt sauberer aus: Viele Wände zeigten bisher schräge Flecken in Form eines X, weil jede Fläche nur eine einzige Farbe bekam. Jetzt zeigen sie den sanften Farbverlauf, den die Grafik eigentlich hat.

- Das gilt in der 3D-Ansicht der Stadt, im Gebäude-Editor und für alle Stücke aus dem Katalog.
- Die Bilder im Katalog bleiben, wie sie waren.
- Deine Projekte und Blueprints bleiben, wie sie sind.
- Im Gebäude-Editor sitzen die Wände „Fenster mit Markisen“, „Fenster mit Balkon“, „Breites Fenster mit Sims“ und „Zwei Rundfenster mit Sims“ jetzt bündig mit den Wänden darüber und darunter. Vorher standen sie ein Stück zu weit hinten, dadurch wirkten Dach und Tür versetzt.
- Ein schon gespeichertes Gebäude mit diesen Wänden bleibt lesbar und lässt sich weiterbauen. Speichere es einmal neu, dann passt auch sein Umriss in der Stadt genau.
- Im Gebäude-Editor gibt es den Schalter „Raster zeigen“ (Taste G). Ohne Raster siehst du das Gebäude ungestört; Setzen und Wählen gehen trotzdem. Das Werkzeug merkt sich deine Wahl.
- Ein gewähltes Stück zum Setzen (zum Beispiel Straße, Fluss oder Teich) lässt sich wieder abwählen: Tippe den Knopf links ein zweites Mal an oder tippe auf „Setzen beenden“. Dann wird nichts gesetzt. Der gewählte Knopf ist farbig markiert.
- Während du ein Stück setzen willst, bewegen zwei Finger, die rechte oder mittlere Maustaste und die Leertaste die Ansicht, ohne etwas zu setzen.
- Das Werkzeug hat jetzt ein eigenes Symbol.

## S 0.9.0

Du kannst jetzt eigene Gebäude entwerfen: aus Wänden, Ecken, Türen, Dächern und Fenstern, Stockwerk für Stockwerk.

- Oben gibt es den neuen Knopf „Gebäude entwerfen“. Du baust ein neues Gebäude oder baust einen deiner eigenen Blueprints weiter.
- Links stehen die Teile in Gruppen (Wände, Ecken, Türen, Dächer, Fenster und Details), jedes mit Bild und deutschem Namen. Teil antippen, dann das Feld im Raster antippen setzt es. Ein Schatten zeigt vorher, ob es dort passt: grün heißt „passt“, rot heißt „geht hier nicht“, mit dem Grund darunter.
- Oben wählst du die Ebene: Erdgeschoss, 1. bis 4. Obergeschoss und eine Ebene nur für das Dach. Die Ebenen darüber werden ausgeblendet, damit du gut hineinsiehst.
- Ein Teil antippen wählt es. Rechts drehst, kopierst und löschst du es, stellst es eine Ebene höher oder tiefer und schiebst es mit den Pfeilen um ein Feld. Eine Tür im Erdgeschoss legst du dort als Eingang fest.
- Die Kamera bewegst du wie in der 3D-Ansicht der Stadt: am Tablet mit zwei Fingern, am PC mit der rechten Maustaste und dem Mausrad, dazu die Knöpfe unter dem Bild. Mit dem Schalter „Nacht“ siehst du die Fenster leuchten.
- Rechts zeigt ein Balken, wie viele Dreiecke das Gebäude hat (höchstens 8 000). Die Prüfung meldet rot, was nicht geht (zum Beispiel ein Teil in der Luft, ein Dach ohne Wand, kein Eingang, vor dem Eingang steht etwas), und gelb, was du noch ansehen solltest (ein Feld oben offen, ein Fenster zeigt in ein Nachbarteil).
- „Als Blueprint speichern“ legt das Gebäude in „Meine Blueprints“ ab. Für das Erdgeschoss bekommt es gleich einen Innenraum mit Flur und Raum als Vorschlag, den du wie jeden Innenraum umbauen kannst.
- Ein eigenes Gebäude kannst du in die Stadt setzen und in der 3D-Ansicht ansehen. Ins Spiel kommt es erst mit dem Einbau; bis dahin lässt sich eine Stadt mit eigenem Gebäude noch nicht als Datei für das Spiel speichern.
- Jede Änderung ist ein Schritt, den du mit „Rückgängig“ zurücknehmen kannst.

## S 0.8.0

Du kannst jetzt Wasser bauen: Teiche, Stege und den Fluss.

- Links gibt es die neue Gruppe „Wasser“ mit „Fluss“, „Teich“, „Runder Teich“ und „Steg“. Setzen, Verschieben, Drehen, Kopieren und Löschen gehen wie bei jedem anderen Stück, von oben und in der 3D-Ansicht.
- Ein Teich hat eine freie Form mit runden Ecken. Wählst du ihn, siehst du an jeder Ecke einen kleinen Kreis. Den ziehst du mit der Maus oder mit einem Finger an eine neue Stelle. Mit „Eckpunkt dazu“ und „Eckpunkt weg“ machst du die Form feiner oder einfacher; ein Teich behält mindestens drei Ecken. Beim Fluss gehen die Eckpunkte genauso.
- Ein Steg ist ein Holzsteg am Ufer. Länge und Breite stellst du rechts ein.
- Der Schalter „Eis im Winter“ lässt alles Wasser der Stadt im Winter zufrieren. Ist er aus, bleibt das Wasser auch im Winter blau.
- Die Prüfung achtet jetzt auch auf das Wasser: kein Haus, kein Baum, keine Laterne und kein Stück im Wasser oder auf dem Ufer, keine Straße durch einen Teich und nicht längs durch den Fluss (quer als Brücke ist erlaubt), jeder Steg berührt das Ufer, und jeder Ort bleibt zu Fuß erreichbar. Wo etwas nicht geht, zeigt der Schatten in der 3D-Ansicht rot.
- Alles ist ein Schritt, den du mit „Rückgängig“ zurücknehmen kannst.

## S 0.7.0

Du kannst jetzt direkt in der 3D-Ansicht bauen, so wie in „Stadt von oben“.

- Links steht dieselbe Liste „Stücke für draußen“, rechts dasselbe „Ausgewähltes Stück“. Darunter findest du wie bisher Tag und Nacht, Jahreszeit, Fest, „Probe laufen“ und die Grenzen.
- Stück links wählen und in die Stadt tippen setzt es. Schon vorher zeigt ein Schatten am Boden, wo es hinkommt: grün heißt „passt hier“, rot heißt „geht hier nicht“, mit dem Grund darunter. Geprüft wird genauso wie in der Liste „Prüfungen draußen“.
- Ein Stück antippen wählt es, auch ein Haus an seiner Wand. Ziehen verschiebt es, der Schatten zeigt dabei den neuen Platz. Drehen, Kopieren und Löschen gehen rechts mit den Knöpfen oder mit den Tasten R, Strg+D und Entf. Ein Doppelklick auf ein Haus öffnet seinen Innenraum.
- Jede Änderung ist ein Schritt, den du mit „Rückgängig“ zurücknehmen kannst, egal ob du sie von oben oder in 3D gemacht hast.
- Die Kamera bewegst du, indem du auf einer freien Stelle ziehst. Mit der rechten Maustaste nach links und rechts drehst du sie, nach oben und unten kippst du sie. Am Tablet zoomst du mit zwei Fingern, zwei Finger gemeinsam hoch oder runter kippen, zwei Finger drehen die Kamera. Unter dem Bild gibt es „+“, „−“, „Ganze Stadt zeigen“, „Steiler“ und „Flacher“; die Tasten Bild hoch und Bild runter kippen auch.
- „Probe laufen“ hat jetzt einen Schalter „Figur laufen lassen“. Ist er an, läuft die Figur dorthin, wo du tippst, und es wird nichts gebaut.

## S 0.6.0

Das Werkzeug aktualisiert sich jetzt auch am Android-Tablet selbst, so wie die Lernplattform am Handy.

- Nach dem Start fragt das Werkzeug bei GitHub nach, ob es eine neuere Version gibt. Gibt es eine, erscheint das Fenster „Neue Version“ mit „Jetzt aktualisieren“ und „Später“. Mit „Nach Updates suchen“ auf der Startseite kannst du jederzeit selbst nachsehen, jetzt auch am Tablet.
- „Jetzt aktualisieren“ lädt die neue Version, prüft sie und übergibt sie an Android. Android schließt das Werkzeug dafür kurz; danach öffnest du es einfach wieder. Deine Projekte bleiben erhalten.
- Geprüft wird alles, bevor etwas installiert wird: die Prüfsumme der Datei (sie muss bei GitHub und in der Liste im Release-Text gleich sein), der Name der App, die Signatur und dass die Version wirklich neuer ist. Stimmt etwas nicht, wird die Datei gelöscht und nichts installiert.
- Beim ersten Update braucht das Werkzeug einmalig die Erlaubnis „Unbekannte Apps installieren“. Ein eigenes Fenster erklärt, wo du sie einschaltest.
- Geht etwas schief (kein Internet, zu wenig Speicher, Android bricht ab), sagt ein Fenster, was los ist, und bietet „Zur Download-Seite“ an. Dort kannst du die neue Version auch von Hand laden.
- Das Werkzeug nimmt nur eigene Versionen, nie eine Fassung der Lernplattform.
- Diese Version (S 0.6.0) installierst du am Tablet noch einmal von Hand. Ab dann kommen neue Versionen von selbst.

## S 0.5.1

Das Werkzeug lässt sich jetzt richtig beenden, und alle Knöpfe sagen genauer, was sie tun.

- Oben rechts gibt es den Knopf „Werkzeug beenden“, am PC und am Tablet. Deine Arbeit ist dabei gespeichert, denn jede Änderung wird sofort gespeichert. Läuft gerade noch eine Prüfung oder die 3D-Ansicht wird neu gebaut, wartet das Werkzeug kurz darauf. Konnte eine Änderung nicht gespeichert werden, fragt es nach: „Speichern und beenden“, „Ohne Speichern beenden“ oder „Abbrechen“. Am PC macht das Fensterkreuz dasselbe. Am Tablet wird die App wirklich geschlossen.
- Klarere Namen für die Knöpfe oben: „Neues Projekt“, „Projekt öffnen“ und „Projekt speichern“ statt „Neu“, „Öffnen“ und „Speichern“. Aus „Datei speichern“ wird „Stadt-Datei für das Spiel speichern“, aus „An CC senden“ wird „Stadt-Datei an CC senden“, aus „Draufsicht“ wird „Stadt von oben“, und der Farbknopf heißt „Dunkle Farben“ bzw. „Helle Farben“.
- Gebäude, die aus einem Blueprint gesetzt wurden, heißen jetzt „Gebäude aus Blueprint“ (vorher „Neues Gebäude“). Außerdem: „Gebäude setzen“ statt „Haus setzen“, „Kopieren“ statt „Kopie“, „Projekt anlegen“ statt „Anlegen“ und „Leere Stadt neu bauen“ statt „Leere Stadt“.
- Jeder Knopf oben und jede Gruppe in der Liste links hat einen kurzen Tipp, was sie tut. Am PC erscheint er, wenn die Maus darauf zeigt. Am Tablet erscheint er, wenn du den Finger etwas länger darauf hältst. Der Knopf wird dabei nicht ausgelöst.
- Auf der Startseite erklärt ein kurzer Text, was ein Projekt ist und was du darin bauen kannst.
- Eine neue leere Stadt ist jetzt ganz frei: nur der Boden, ohne Gras, Büsche und Steine, auch in der 3D-Ansicht. Parks, die du selbst setzt, haben weiter Bäume und Büsche. Leere Städte, die du schon vorher angelegt hast, bleiben, wie sie waren (mit Grün); sie werden nicht still umgestellt.
- Neuer Knopf „Vollbild“ oben: das Werkzeug füllt den ganzen Bildschirm, am PC geht das auch mit der Taste F11, am Tablet verschwinden die Leisten von Android. Beim nächsten Start ist das Vollbild wieder so, wie du es zuletzt hattest.
- Zoomen mit zwei Fingern klappt jetzt immer, in der Ansicht „Stadt von oben“ und im Grundriss, auch wenn der zweite Finger etwas später kommt oder der erste auf einem Stück liegt. Ein Finger auf einer freien Stelle schiebt die Ansicht. Mit zwei Fingern wird nie ein Stück verschoben.
- Die Ansicht „Stadt von oben“ und der Grundriss lassen sich frei bewegen: auf einer freien Stelle ziehen, mit der rechten oder mittleren Maustaste oder mit gehaltener Leertaste auch über Häusern und Bäumen, am Tablet mit zwei Fingern. Zoomen geht mit dem Mausrad, mit zwei Fingern und mit „+“ und „−“. Die Knöpfe „Ganze Stadt zeigen“ und „Ganzen Raum zeigen“ holen alles wieder ins Bild.
- Drehen ist leicht zu finden: Beim gewählten Stück steht „Drehen“ vorn, am PC geht auch die Taste R. Schon beim Setzen einer Straße, eines Parks oder eines Stücks aus dem Katalog gibt es „Drehen“, so lassen sich Straßen auch senkrecht bauen. Häuser und Gebäude aus Blueprints kann das Spiel noch nicht drehen; dort ist der Knopf grau, und ein Satz sagt, warum. Laternen richten sich selbst zur Straße aus, Bäume und Beete sehen von allen Seiten gleich aus.
- Liegen zwei Straßen aufeinander oder so dicht nebeneinander, dass sich die Fahrbahnen überdecken, ist das jetzt ein roter Fund in der Prüfung. Dort hätte im Spiel die Mittellinie gefehlt. Erlaubt sind Kreuzungen und Einmündungen.
- „Rückgängig“ und „Wiederholen“ stehen nach jedem Schritt sofort richtig. Konnte eine Änderung gerade nicht gespeichert werden (zum Beispiel weil ein anderes Programm die Datei kurz festhielt), bleibt sie trotzdem da und kann zurückgenommen werden; unten steht ein Hinweis, und der nächste Schritt speichert wieder.
- Am PC gibt es auf der Startseite den Knopf „Nach Updates suchen“. Er sagt immer, was los ist: neue Version gefunden, du hast die neueste Version, oder warum die Suche nicht geklappt hat.

## S 0.5.0

Ein fertig gestaltetes Gebäude lässt sich jetzt als Blueprint (Vorlage) speichern und in jedes Projekt setzen, auch in eine leere Stadt.

- Gebäude in der Draufsicht antippen, dann „Als Blueprint speichern“ und einen Namen eingeben (Umlaute erlaubt). Gespeichert werden Modell, Tür, Fußweg, Schild und der Innenraum mit der ganzen Einrichtung und den Stücken aus dem Katalog.
- Links in der Draufsicht steht die Gruppe „Meine Blueprints“: antippen und dann die Stelle auf der Karte wählen. Das Gebäude wird dort gesetzt, der Fußweg reicht bis zur Straße. Es ist ein ganz normales Gebäude: verschieben, löschen und Rückgängig gehen wie bei jedem anderen, und dieselben Prüfungen gelten. Eine belegte Stelle ist rot.
- Blueprints lassen sich umbenennen und löschen (mit Rückfrage). Jede Änderung legt vorher eine Sicherung an. Eine kaputte Datei oder eine Datei aus einer neueren Werkzeug-Version bleibt mit einem Hinweis in der Liste stehen; nichts verschwindet still.
- Der Innenraum eines gesetzten Gebäudes steht im Reiter „Innenräume“ unter „Neue Gebäude“ und lässt sich dort wie jeder Innenraum einrichten und prüfen. Ins Spiel kommt er erst mit den neuen Städten; ein gelber Hinweis sagt das. Projekt und Blueprint behalten ihn.
- Dasselbe Gebäude mit Tür kann vorerst nur einmal je Stadt stehen (ein zweites Mal ist rot), weil das Spiel Aussehen und Tür über den Namen des Modells findet.
- Projekte aus S 0.4.0 lassen sich weiter öffnen. Ein Projekt, das mit S 0.5.0 gespeichert wurde, öffnet S 0.4.0 nur noch zum Lesen.

## S 0.4.0

Was du baust, siehst du jetzt in der 3D-Ansicht genau so, wie es später im Spiel aussieht.

- Gehwege an Straßen, Stücke aus dem vollen Katalog und Effekte erscheinen in der 3D-Ansicht, bei Tag und Nacht; ein Effekt leuchtet nachts. Die Grenzen zählen dabei genau das, was gezeichnet wird.
- Neue Prüfungen draußen: ein Stück aus dem Katalog darf nicht in einem Haus, auf einem Baum, an einer Laterne, auf der Fahrbahn oder auf dem Gleis stehen. Ein Effekt darf nicht in einem Haus stehen.
- Die Laternen werden jetzt auch für einen späten Spielstand geprüft, in dem alle Orte zu sehen sind. In der heutigen Stadt 1 ist dabei die Laterne Nr. 20 rot: sie muss an eine freie Stelle geschoben werden, bevor die Stadt exportiert werden kann.

## S 0.3.0

Jetzt steht der ganze Vorrat an freien Grafiken (CC0) zum Bauen bereit: rund 1 500 Stücke aus 23 Paketen.

- „Voller Katalog“ links in der Draufsicht und bei den Innenräumen: Gruppen wie Möbel, Küche und Restaurant, Bäume und Natur, Häuser und Bauteile, Straßen und Schienen, Fahrzeuge, Technik und Freizeit, Feste, Tiere, Figuren und Effekte, jeweils mit kleinem Vorschaubild in gleich großen Kacheln. Die Suche findet Stücke mit deutschen und englischen Wörtern (zum Beispiel „Stuhl“ oder „chair“).
- Ein Stück antippen und dann die Stelle im Grundriss oder auf der Karte: es wird gesetzt und lässt sich wie alle anderen Stücke verschieben, drehen, kopieren und löschen. Draußen lassen sich Breite und Tiefe ändern.
- Effekte (Funken, Rauch, Feuer und Ähnliches) sind nur Aussehen: sie versperren keinen Weg und erscheinen im Plan als leuchtender Stern, klar anders als eine Laterne.
- Die Prüfungen kennen die neuen Stücke: Überschneidungen und Wege werden wie bei den anderen Möbeln geprüft, und die Grenzen der Grafik zählen jedes Stück mit seiner echten Größe.
- In der 3D-Ansicht erscheinen die neuen Stücke erst, wenn sie ins Spiel eingebaut werden; ihre Größe zählt aber schon jetzt in den Grenzen.
- Ortsnamen in der Draufsicht bleiben immer ganz auf der Karte (vorher ragte „TALHEIM“ am Tablet über den Rand). Gekürzte Hausnamen zeigen ihren vollen Namen, wenn du mit der Maus darüber fährst oder das Haus antippst.

## S 0.2.0

Jetzt lässt sich auch die Stadt draußen bauen, und du siehst sie in 3D.

- Draufsicht: Straßen mit Gehweg, Häuser, Bäume, Parks, Beete, Laternen und den Platz für die Pakete setzen, verschieben (Raster 0,5, fein 0,1), drehen, kopieren und löschen. Ein Doppeltipp auf ein Haus mit Innenraum öffnet ihn.
- Neues Projekt „Leere Stadt“: eine eigene Stadt von Grund auf, Größe 8 bis 64 je Seite.
- Prüfungen draußen in einfachen Worten, wie im Spiel: hat jedes Haus einen Weg zur Straße, steht die Tür auf der Wand, stehen Laternen am Straßenrand, ist am Bahnübergang Platz für den Zug, liegt nichts übereinander. Antippen eines Funds springt an seine Stelle.
- 3D-Ansicht: die Stadt so, wie sie im Spiel aussieht, bei Tag und Nacht, in jeder Jahreszeit und zu jedem Fest. Nach jeder Änderung wird nur der geänderte Teil neu gebaut, alles andere bleibt stehen; so ist das neue Bild schnell da. Mit „Grenzen messen“ siehst du, ob die Stadt für die Grafik nicht zu groß wird.
- Probe laufen: in der 3D-Ansicht mit der Figur durch die Stadt gehen.
- Raumnamen stehen jetzt über der Wand, Waren heißen wie im Spiel, und neue Projekte bekommen einen Namensvorschlag.

## S 0.1.0

Erste Fassung des Werkzeugs: Innenräume umbauen.

- Neues Projekt anlegen („Stadt 1 überarbeiten“ oder „Innenraum überarbeiten“), Projekte öffnen und speichern. Jede Änderung wird sofort gespeichert; zusätzlich liegen die letzten 20 Stände als Sicherung bereit.
- Rückgängig und Wiederholen ohne Grenze, solange das Projekt offen ist; die letzten 200 Schritte bleiben auch nach dem Schließen erhalten.
- Draufsicht der Stadt: ein Haus mit Innenraum antippen öffnet ihn (die Stadt außen zu bauen kommt mit der nächsten Version).
- Innenräume von Möbelhaus, Elektromarkt, Bank, Amt und Kaufhaus: Wände und Türen, Böden, Möbel aus dem Katalog setzen, verschieben (Raster 0,5, fein 0,1), drehen, kopieren und löschen, Waren zuordnen.
- Prüfungen in einfachen Worten: Überschneidungen, ob jede Ware und jede Person zu Fuß erreichbar ist, ob man hinter den Tresen kommt, ob das Sortiment vollständig ist, und die Grenzen der Grafik (grün, gelb ab 80 %, rot darüber). Antippen eines Funds springt an seine Stelle.
- „Datei speichern“ legt die geprüfte Stadt-Datei (.fistadt) ab, „An CC senden“ schickt sie zum Einbau. Solange etwas rot ist, geht beides nicht.
- Auf einem Handy zeigt das Werkzeug nur einen Hinweis: es ist für Tablet und PC gedacht.
