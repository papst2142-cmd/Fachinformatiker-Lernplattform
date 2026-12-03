# Die eigene Engine (Spiel und Stadtbau-Werkzeug)

Stand A 1.16.0 / S 0.64.0 (zuerst A 0.62.1 / S 0.37.1, Weisungen P12-175/P12-176; zuletzt „Engine festigen 3“, Weisung
P12-395/P12-399). Dieses Blatt erklärt, woraus die 3D-Stadt besteht,
wie Daten vom Werkzeug ins Spiel kommen und welche Regeln für jede Änderung gelten. Einzelheiten stehen im Code
(Kommentare am Anfang jeder Datei) und in `CLAUDE.md`; hier stehen nur Überblick und Verweise.

## 1. Was zur Engine gehört

Die Engine ist der Teil, den **Spiel und Werkzeug gemeinsam** nutzen. Das Werkzeug ist ihr Editor. Seit A 0.63.0 /
S 0.38.0 ist sie ein eigenes Projekt (Abschnitt 8).

| Ort | Inhalt |
|---|---|
| `src/Lernplattform.Engine/Spiel/Probe/` | Szene, Netze, Modelle, Stadt, Innenräume, Verkehr, Licht (Namensraum `Lernplattform.Core.Spiel.Probe`) |
| `src/Lernplattform.Engine/Stadtbau/` | Stadt-Datei und Fassungen, Prüfregeln, Grenzen, Bauteile, Etagen (Namensraum `Lernplattform.Core.Stadtbau`) |
| `src/Lernplattform.App/Spiel/StadtFlaeche*.cs` | Zeichnen mit OpenGL (Hochladen, Sichtkegel, Aufrufe) |
| `src/Lernplattform.Grundlagen` | `Py`, `PyObjekt`, `PythonJson`, Python-Rechenregeln, Zeit-Typen, `ISpielSicht`; Engine und Spiel-Kern nutzen sie |

Die Namensräume blieben beim Umzug gleich (E1): so musste keine Datei außerhalb der Engine geändert werden, und die
Sollwerte, Fingerabdrücke und Formate bleiben unberührt.

Nicht zur Engine gehören der Spiel-Kern (`Core/Spiel/*.cs`: Regeln, Spielstand, Ereignisse), der Lernteil und das
Werkzeug selbst (`src/Stadtbau.*`). Die Engine kennt den Spiel-Kern nicht: was sie von ihm braucht, holt sie über
`SpielKern.Regeln` (Schnittstelle `ISpielRegeln`), die Sichten `ISpielSicht` (Spielstand) und `IStadtSicht` (Stadt) und
`ISortiment` (Geschäfte). Der Spiel-Kern meldet seine Regeln beim Laden von `Lernplattform.Core` an
(`SpielKernRegeln.Anmelden`, Modul-Start; `Stadtbau.Core` ruft sie beim eigenen Modul-Start ebenfalls). Die Trennlinie
prüft `tests/Lernplattform.Tests/EngineGrenzenTests.cs` auf Projektebene (Verweise der `.csproj`, Verweise der DLL, jeder
Typ im richtigen Projekt, Gegenprobe Engine→Core rot) und im IL (kein Namensraum des Lernteils, nichts aus `Stadtbau.*`).

## 2. Bestandteile

- **Szene und Netze** (`Szene.cs`, `StadtSzene.cs`): `StadtSzene.Bauen` legt aus Karte, Stadtdaten, Spielstand, Jahreszeit
  und Fest alle Stücke an; `Vorbereiten` baut daraus die Netze (`Netz`: Ecken, Farben je Ecke, Indizes): Stadtnetz, je Haus
  ein Netz, Kleingrün, Paket-Netz (Laternen, Bahnübergang, Masten, Haltestellen), Ampel-Lichter. Das Werkzeug baut nach einer
  Änderung nur Teile neu (`StadtSzene.Teilbau.cs`, gleiches Ergebnis wie der volle Bau).
- **Zeichnen und Aufrufe** (`StadtFlaeche.cs`, `StadtFlaeche.Instanzen.cs`): je Netz ein Aufruf, je Haus im Bild einer, je
  Satz des Instancing einer. Die Zählung ohne Grafikkarte (`StadtbauGrenzen.Draussen.cs`) rechnet nach denselben Regeln; der
  Start-Test vergleicht sie mit dem gezeichneten Bild.
- **Sparen** (Welle D1/D2): Sichtkegel je Haus und je Stück (`FestUebergang.ImSichtkegel`, `Netz.Kugel`), Fernform ab
  Kameraabstand `StadtSzene.FernAb` 25 (`Fernform.cs`, Gitter 1/32), Unterseiten am Boden weg (`StadtSzene.UnterseiteBis`),
  Instancing für Modelle mit mindestens 8 gleichen Lagen (`Instanzen.cs`), gesparte Fahrzeugmodelle (`Fahrzeugmodelle.cs`).
  Seit A 0.74.0 (Welle 327) ist das nahe Paket-Netz in Zellen von `StadtSzene.PaketZelle` (8 Felder) geordnet
  (`Netz.Zellen.cs`, nur die Indizes, Ecken unverändert); gezeichnet und gezählt werden nur Zellen im Sichtkegel,
  aufeinanderfolgende in einem Aufruf (`Netz.Laeufe`, gleiche Rechnung in `StadtFlaeche` und `StadtbauGrenzen.Draussen`).
  Die Fernform des Paket-Netzes bleibt ungeteilt.
- **Verdeckung** (Welle Grafik G3a, A 1.46.0 / S 0.75.0, Weisung P12-578): `Verdeckung.cs` (Notschalter
  `LERNPLATTFORM_3D_VERDECKUNG=aus`, `Huelle` mit dem inneren, von Waenden und Dach umschlossenen Kasten je Hausnetz,
  `Tiefenbild` 128 x 64 auf dem Rechner) und `StadtFlaeche.Verdeckung.cs` (App). Draussen laesst das Zeichnen ein Haus, eine
  Zelle am Ende eines Laufs (`Netz.LaeufeVerdeckt`) und Stuecke des Instancing (`InstanzSatz.ImBild` mit Tiefenbild) weg, wenn
  sie in jedem Bildpunkt sicher dahinter liegen; nie mehr Aufrufe. Die Zaehler und Grenzen zaehlen OHNE Verdeckung (Nico
  P12-573 Antwort 2a); `StadtbauGrenzen.Draussen.Tiefe`/`BildJe(..., tiefe)` und `Nachladen.Bild(..., tiefe)` zaehlen mit
  Verdeckung nur zur Info. Aus: Notschalter, Fernbild, drinnen, Zwischenbilder, `OhneSparenFuerTests`. Pruefung:
  `VerdeckungTests`, Start-Test `AutoMessung.VerdeckungPruefenAsync` (Bild mit = ohne, Zaehlung, Rechenzeit, Gegenprobe).
- **Laufraster** (`StadtSzene.LaufrasterBauen`): wo die Figur gehen darf (Häuser, Wasser, Fahrbahn mit Gehweg gesperrt;
  Zebrastreifen, Furten, Stege, Fußwege frei).
- **Verkehr** (`Verkehr.cs`, `FestVerkehr.cs`, `Autostrecken.cs`, `Buslinie.cs`, `Ampeln.cs`, `Zebrastreifen.cs`,
  `Haltestellen.cs`, `Parkplaetze.cs`): nur Darstellung, kein Spielstand. Feste Strecken (Fassung 0) oder automatische
  Strecken aus dem Straßennetz; Zufall je Spieltag aus Stadt, Tag und Auto, auf allen Geräten gleich.
- **Busfahrt** (`Busfahrt.cs`, seit A 0.67.0): beste Fahrt zwischen zwei Haltestellen (zu Fuß zur Haltestelle über das Laufraster,
  Warten auf den Takt der Linie höchstens 15 Minuten, Fahrt 0,5 Minuten je Feld); das Spiel schreibt sie als EINE Zeile
  `stadt_gegangen` mit `mit: bus` (`Stadt.Bus`, keine neue Ereignisart), Zeitraffer höchstens 8 s.
- **Steuerung** (`Steuerung.cs`, seit A 0.95.0, Sammelliste 385): freies Gehen ohne Spielwissen. Eingabe aus Tasten
  (`AusTasten`) oder Stick (`AusStick`, Totzone 0,15, volles Tempo ab 0,75), Gehrichtung am Boden aus der Kameradrehung
  (`Richtung`, schräg nie schneller) und ein Schritt in Teilschritten von 0,02 gegen eine beliebige Sperre mit Gleiten und
  begrenztem seitlichem Einrasten (`Schritt`, `Zustand`). Das Spiel gibt die Sperre, das Werkzeug nutzt den Baustein nicht.
- **Sticks** (`Sticks.cs`, seit A 0.96.0, Sammelliste 385 Welle 2): die zwei Sticks am Handy und Tablet ohne Spielwissen. Ein
  Daumen im unteren Drittel des freien Bereichs (zwischen Kopfzeile und Leiste, `Bereich`, `ZoneOben`: mindestens 2 Radien, höchstens die untere Hälfte; die Bildmitte bleibt für die Gesten von heute) ist erst ein Kandidat und wird ab
  `AnfangAb` (8 Punkte) Weg zum Stick, links gehen, rechts drehen; ein kurzer Tipp bleibt Antippen. Mitte nach `Lage` immer ganz
  im freien Bereich und in der eigenen Hälfte (Radius 60, bei wenig Platz kleiner, nie unter 30), Ausschlag ab der Stelle des
  Aufsetzens (`Steuerung.AusStick`), rechter Stick wie die rechte Maustaste (`Drehen`, 300 Punkte je Sekunde, nach oben = Blick
  hoch). Die Spielfläche führt die Finger (`StadtFlaeche.Sticks.cs`), das Werkzeug nutzt den Baustein nicht.
- **Haltungen** (`Figur.cs`: `Figur.Springen`, `Ducken`, `Kriechen`; `Innenraum.Haltungen.cs`, seit A 0.93.0): springen,
  ducken und kriechen als Bilder der Figur; drinnen gilt eine Haltung nur, wenn die Figur dabei nichts berührt (0,02 Spiel),
  ganz im Raum bleibt und nichts über die Mitte einer Wand reicht. Nur Darstellung (kein Ereignis, keine Spielzeit); Test
  `SpielHaltungenTests`. Sitzen und Liegen: `Innenraum.Sitzen.cs`.
- **Bauen nebeneinander** (`StadtSzene.Nebeneinander.cs`, seit A 1.4.0): Mittellinien, Laufraster und der Plan des Instancing
  entstehen auf mehreren Kernen; das Ergebnis gleicht Byte für Byte dem Bau der Reihe nach (`StadtNebeneinanderTests`,
  Gegenproben nur je Ablauf).
- **Werkzeug schneller V3b** (seit A 1.28.0 / S 0.68.0): Vorrat je Stadtteil für Grenzen live (`StadtSzene.KachelVorrat.cs`,
  Abdruck der Eingaben je Kachel), Sichtkegel einmal je Bild (`Sichtkegel.cs`), nächste Straße über ein Raster
  (`Strassensuche.cs`), Arbeit nebenher auf eigenem Faden (`Nebenher.cs`). Ergebnis jeweils genau wie vorher
  (Gegenproben je Ablauf, Regeln `docs/REGELN.md` Abschnitt „Engine“).
- **Szene weitergeben V3c** (seit A 1.29.0 / S 0.69.0): `StadtbauPruefung.Aussen(..., szeneFertig)` gibt die fertige Szene
  der Prüfung (Probestand, ohne Festzeit, Sommer) einmal weiter; das Werkzeug baut sie für die Laufzeiten nicht noch einmal.
- **Kleingrün rechnerfest** (`Szene.cs`, seit A 1.4.1, Sammelliste 437): ist die Lage eines Stücks nur eine Drehung um die
  Hochachse mit gleichmäßiger Größe, rechnet die Farbe je Dreieck aus dem ungedrehten Modell; gleiche Büsche, Steine und Bäume
  fassen sich im Winter darum auf jedem Rechner gleich zusammen (Gegenprobe je Ablauf: Rechnung wie bis A 1.4.0).
- **Wasser** (`Wasser.cs`): Fluss, Teiche, Stege, Eis im Winter, als Flächen im Stadtnetz.
- **Gelände** (`Gelaende.cs`, seit A 0.66.0): `stadtdaten.gelaende` mit Hügeln (`huegel`: Mitte, Radius 1–3, Höhe 0,2–1,5,
  rund oder länglich bis 6, Drehung in 15 Grad) und gemalten Höhen (`gemalt`: `[i, j, Hundertstel]` im Raster 0,5). Höhe =
  größter Wert aus Kuppen und Gemaltem, höchstens 1,5. Ein Gitter im Stadtnetz (Fernform Raster 1,0 ab `FernAb`), kein eigener
  Aufruf. Stücke außerhalb der Häuser stehen auf der Höhe ihrer Mitte und kippen nicht, Kleingrün nur, wo der Fuß bis 0,02 eben
  ist; Figur und Kamera folgen der Höhe (`StadtSzene.BodenHoehe`). Laufraster gleich, nur Hänge steiler als 45 Grad gesperrt.
  Ohne Abschnitt (Fassung 0) bitgleich. Regeln `StadtbauPruefung.Gelaende.cs` (Rand `Gelaende.Saum` 1,5, höchstens 16 Hügel
  und 6 000 Dreiecke).
- **Hausdrehung** (`Hausdrehung.cs`): Vierteldrehungen (`dreh` am Gebäude ohne Ort, `darstellung.hausdreh` je Ort) und seit
  A 0.70.0 die feine Drehung in 15-Grad-Schritten (`grad` 15–75 bzw. `darstellung.hausgrad`, Sammelliste 314), beide im
  Uhrzeigersinn um die Mitte der Blöcke. Das Haus wird im viertelgedrehten Rahmen gebaut (Tür, Fenster, Kasten wie bisher)
  und danach als Ganzes gedreht (`Hausdrehung.Feinlage`: Quader/Satteldach behalten ihre Ecken und tragen `Teil.Dreh`,
  Stücke mal `Feinlage.Matrix`, Türen in die Welt). Laufraster und Hindernisse sperren die gedrehte Grundfläche mit
  achsparallelen Streifen (`Hausdrehung.Streifen`, Breite 0,05); `StadtHaus.Min/Max` ist der Kasten um das gedrehte Haus, genau
  rechnen `StadtHaus.Drin`, `Abstand`, `Grundflaeche` und `Hausdrehung.Ueberlappung`. Ein fein gedrehter Ort kommt nie aus dem
  Teilbau-Vorrat. Ohne Feld (Fassung 0) bitgleich.
- **Bahn seit A 0.70.0** (`StadtSzene.cs`, `StadtbauPruefung.Bahn.cs`): Haltepunkt mit freiem Bahnsteig (Modell aus
  `Stadtbau.Core/Zusatzmodelle.cs`) mit blauer, rechteckiger Zugzielanzeige neben dem Häuschen; Windfang (Vorbau) vor einer
  Tür im Tor eines Gebäudes. Weiche: endet ein Gleis bis `WeicheFang` 0,02 auf einem anderen Gleis (nicht an dessen Ende),
  parallel und läuft es danach weg, gilt der Bereich bis dort plus `WeicheZugabe` 0,25 nicht als „zu nah“
  (`StadtbauPruefung.Weichen`, Gegenprobe `WeicheAltFuerTests`). Prellbock (`StadtSzene.Prellbock`, rote Pufferbohle, Farbe
  `PrellbockRot`) an jedem freien Ende eines Gleises aus dem Werkzeug (mit `radien`), nicht am Kartenrand, an einem anderen
  Gleis oder an einem Haus (Tor); Gegenprobe `PrellbockAltFuerTests`. Die Talbahn der Fassung 0 (ohne `radien`) bleibt
  bitgleich. Kein Zug fährt auf Abstellgleise.
- **Bahnsteig mit Bahnhof verknüpft seit A 0.70.0** (Weisung P12-220): Feld `bahnhof` (`Bahnsteig.BahnhofFeld`, Kennung eines
  Orts) an einem Gebäude ohne Ort in `karte.welt.landschaft`, das nur aus Bahnsteig-Flächen besteht; keine neue Formatnummer,
  eine Kopie verliert das Feld. Der stehende Zug hält mittig am nächsten Gleisstück zur Mitte des ersten verknüpften
  Bahnsteigs (`StadtSzene.VerknuepfterBahnsteig`, `NaechstesGleisStueck`; ohne Feld wie bisher, Gegenprobe
  `ZugHaltAltFuerTests`). Prüfung (`StadtbauPruefung.Aussehen.cs`, rot): unbekannter Bahnhof, Gebäude ist kein Bahnsteig,
  Ort ohne Bahnhof-Rolle (`Bahnsteig.OhneBahnsteig` = Talheim-Nord), Kante weiter als `Bahnsteig.AmGleis` 0,6 von der
  Gleismitte, vom Stehplatz des Bahnhofs zu Fuß nicht erreichbar; gelber Hinweis nennt den Knopf, wenn ein unverknüpfter
  Bahnsteig bis `Bahnsteig.Nahe` 3 am Haus liegt. Ladeprüfung `Verbaut`: Wert kein Text oder unbekannter Ort.
- **Weg-Raster der Uhr** (`Stadt.Weg`, Spiel-Kern): Breitensuche mit 4 Nachbarn auf Zellen 0,5, begehbar bis 0,4 von
  Straßen, Zugangswegen und seit A 0.70.0 den Fußwegen (`stadtdaten.fusswege`, Weisung P12-221; Fassung 0 hat keine,
  Gegenprobe `Stadt.FusswegeAltFuerTests`), 2 Minuten je Schritt (`uhr.minuten_je_schritt`). Von einem Ort aus geht die
  Figur genau diese Zellen. Bus: `StadtSpiel.BusLohntVon(von, ziel, uhr)` ist die eine Rechnung für Ortsliste und Werkzeug
  (`Laufzeiten`), zu Fuß zur Haltestelle über das Laufraster (quert eine Straße mit Gehweg nur am Zebrastreifen).
- **Innenräume und Etagen** (`Innenraum.cs`, `StadtSpiel.Etagen.cs`, `Engine/Stadtbau/Etagen.cs`, `InnenGrundriss.cs`).
- **Licht und Zeit** (`Tageslicht.cs`, `Nachtlicht.cs`, `Jahreszeitfarben.cs`, `FestDeko.cs`): Tag/Nacht, 22 Laternen,
  Festzeiten.
- **Modelle** (`Grafik.cs`: `GrafikBibliothek`, `GrafikModell`): alle Grafik im Format FLGM (Abschnitt 4), nur CC0.
- **Katalog** (`Katalogstueck.cs`; Katalog selbst nur im Werkzeug `src/Stadtbau.Core/Katalog.cs`): Stücke `cc0:paket/name`;
  ins Spiel kommen nur verbaute Stücke (`katalog_verbaut.bin`).
- **Eigene Gebäude** (`Engine/Stadtbau/Bauteile.cs`): Teile aus dem Gebäude-Editor werden zu einem Modell zusammengesetzt.
- **Prüfregeln** (`Engine/Stadtbau/StadtbauPruefung*.cs`): jede Regel ein klarer roter (oder gelber) Fund in einfachen Worten.
  Das Werkzeug zeigt sie während des Bauens, das Spiel prüft beim Laden (`StadtbauPruefung.Verbaut`, `SpielPruefung`).

## 3. Datenfluss Werkzeug → Spiel

1. Nico baut im Werkzeug ein **Projekt** (`.fisbau`, Datenordner des Werkzeugs). Es hält nur die Änderungen gegenüber der
   Ausgangsfassung, den Verlauf und Teile nur für das Werkzeug (Notizen, automatische Laternen, Innenräume eigener Gebäude).
2. **Export** (nur ohne roten Fund): das Werkzeug schreibt eine **Stadt-Datei** (`.fistadt`) und sendet sie über „An CC
   senden“.
3. CC legt sie als neue **Fassung** `inhalte_csharp/spiel/stadtbau/<stadt>_fassung<n>.fistadt` ab, trägt die Nummer in
   `aktiv.json` ein und erzeugt `inhalte_csharp/grafik/katalog_verbaut.bin/.json` mit `werkzeuge/stadtbau/verbaut.py` neu.
   Fassung 0 und die Dateien davor bleiben unverändert.
4. Das **Spiel** (`SpielStart`) liest die geltende Fassung (`AktiveFassung.Laden`), prüft sie (`StadtFassung.Lesen`,
   Ladeprüfung) und baut daraus Stadt und Innenräume.
5. **Quests und Questgeber** (seit A 0.65.0, Welle Q2): `stadtdaten.quests` und `stadtdaten.questgeber` legt
   `Stadtbau/Questebene.cs` beim Bau der Stadt (`StadtbauSpiel.StadtFuer`) über den Spielinhalt: bewegte Personen an
   derselben Stelle der Liste, neue Personen und neue Quests hinten angehängt (Reihenfolge der alten bleibt, Spielstände
   rechnen gleich), umgehängte Quests nur mit neuem Auftraggeber/Ort. Ohne die Abschnitte bleibt der Inhalt dasselbe Objekt.
   Ein roter Fund wirft `StadtbauFehler` (nie still weg); nur Werkzeug-Ansichten bauen `nachsichtig`. Questgeber draußen
   zeichnet `StadtSzene` im Netz des Hauses ihres Orts (`QuestgeberJeHaus`: Ort mit dem nächsten Standplatz; Sichtkegel
   und Fernform wie das Haus, kein neuer Aufruf; ohne Haus im Paket-Netz), drinnen stehen sie in `Innenraum` neben den
   Verkäufern.

## 4. Formate

| Format | Nummer heute | ältere, noch lesbar (echte Testdatei) | schreibt | liest |
|---|---|---|---|---|
| Stadt-Datei `.fistadt` | 2 nur mit Arbeitsort einer Quest, sonst 1 (seit S 0.53.0, `StadtFassung.FormatFuer`) | 1 (`stadt_S0.52.0_quests.fistadt`) | Werkzeug (Export), `StadtFassung` | `StadtFassung.Lesen`, `StadtbauPruefung.Format` (Nummer muss zum Inhalt passen) |
| `aktiv.json` | 1 (Feld `format`, seit A 0.62.1) | ohne Feld = 1 (`aktiv_A0.62.0.json`) | CC von Hand | `AktiveFassung.FormatVon`, `Laden` |
| Projekt `.fisbau` | 4 nur mit Arbeitsort einer Quest, sonst 3 (seit S 0.53.0, `Projekt.FormatFuer`) | 1 (`projekt_S0.1.0.fisbau`), 2 (`projekt_S0.4.0.fisbau`), 3 (`projekt_S0.52.0.fisbau`) | Werkzeug | `Projekt.Oeffnen` (neuer = nur ansehen) |
| Blueprint `.fisblueprint` | 3 | 1 (`blueprint_S0.8.0`), 2 (`blueprint_S0.18.0`) | Werkzeug | `Blueprint.Lesen`, `Blueprint.Alle` |
| Grafik FLGM (`modelle.bin`, `katalog_verbaut.bin`, Katalog-Pakete) | 2 | 1 (`katalog_verbaut_S0.4.0.bin`) | `wandle_modelle.py`, `wandle_katalog.py`, `verbaut.py` | `GrafikBibliothek.Lesen` |
| `katalog_verbaut.json` | 1 (Feld `format`, seit A 0.62.1) | ohne Feld = 1 (`katalog_verbaut_S0.4.0.json`) | `verbaut.py` | `GrafikBibliothek.KatalogFormat`, `KatalogLaden` |
| `katalog.json`, `namen_de.json` (nur Werkzeug) | 1 | – | `wandle_katalog.py`, von Hand | `Katalog.Laden` |

Echte Testdateien liegen in `tests/Stadtbau.Tests/Testdaten/`. Für jedes Format prüft `tests/Stadtbau.Tests/EngineFormateTests.cs`:
eine neuere Nummer ist ein klarer Fehler (beim Projekt: nur ansehen, mit Hinweis), jede ältere Fassung liest sich.
Seit S 0.53.0 schreiben Projekt und Stadt-Datei die neue Nummer nur, wenn eine Quest einen Arbeitsort hat; ohne ihn bleibt die
Datei bitgleich zum alten Format (`ArbeitsortFormatTests`, echte Dateien alt und neu).

## 5. Wohin gehört ein neues Merkmal (Regeln)

- **Daten nur angehängt**: neue Felder kommen als neuer Abschnitt in `stadtdaten` (oder ein neues Feld an einer Straße); ohne
  den Abschnitt verhält sich alles wie vorher. Keine neue Formatnummer, solange ältere Programme die Datei nicht falsch lesen.
- **Fassung 0 bitgleich**: jede Änderung muss für Fassung 0 dieselben Netze, Türen, Orte, Laternen und dasselbe Laufraster
  ergeben (Sollwerte unten). Ist das nicht möglich, braucht es eine freigegebene Sollwert-Änderung.
- **Grafik nur angehängt** an `modelle.bin`; eine gesparte Fassung ist ein neues Modell mit Zusatz im Namen, gewählt über eine
  Tabelle (`Fahrzeugmodelle`).
- **Prüfregel je Merkmal**: im gemeinsamen Teil `Engine/Stadtbau/StadtbauPruefung.<Thema>.cs`, je Regel ein roter und ein
  grüner Test; Regeln nur für das Werkzeug liegen in `src/Stadtbau.Core`.
- **Gegenprobe**: jeder Fix und jede neue Regel hat einen Test, der mit dem alten Verhalten rot wird (Schalter
  `…AltFuerTests`, `AsyncLocal`).
- **Kein neuer Zeichenaufruf** ohne Grund; neue Stücke kommen in vorhandene Netze. Jeder neue Aufruf muss in
  `StadtbauGrenzen.Draussen` mitgezählt werden.
- **Werkzeug-Ansichten brechen nicht ab** (A 0.66.1 Fund 305, seit A 0.67.0 E2): EIN Schalter `Nachsicht` (`Stadtbau/Nachsicht.cs`, AsyncLocal, `using (Nachsicht.Werkzeugansicht())`) gilt für alle Ansichten des Werkzeugs (3D-Ansicht und Grenzen live über `Ansicht3D.Bauen`, Quest-Szene, Szene für Laternen und Türen): fehlerhafte Quests/Questgeber fallen nur für die Ansicht weg (`Questebene.Anwenden`), eine Laterne ohne freien Platz wird ausgelassen (`StadtSzene.LaternenOhnePlatzAuslassen`). Spiel und Prüfungen setzen ihn nie (die Prüfung gibt `nachsichtig: true` nur an `Questebene.Anwenden`, die Quests prüft sie selbst). Fehler der 3D-Ansicht stehen nur einmal je Ursache in fehler.log (`Werkzeugordner.FehlerEinmal`, E3).
- **Darstellung ≠ Spielstand**: Autos, Gestalten, Laternen, Ampeln, Tag/Nacht ändern nie einen Spielstand oder Fingerabdruck.

## 6. Grenzen und feste Sollwerte

- Grenzen je Bild (Gesamtansicht und Nahansicht): **160 000 Dreiecke / 40 Aufrufe**, nie lockern. Gemessen im Start-Test
  und live im Werkzeug (`GrenzenLive`, „Stadt zu teuer“ ist rot).
- Fingerabdrücke des Spiels: G43 `f2b59ce8`, Stadt `03d0a012`, Einkauf `185dee1b`, Kaufhaus `a3ec3cdf`.
- `StadtSzeneHash` und die Rechnerfest-Werte in `tests/Lernplattform.Tests/StadtbauFassungTests.cs` (je Stand eine Spalte).
- Fassung 0 (`stadt1_fassung0.fistadt`) und `aktiv.json` sind Sollwerte in `tests/Vergleich/SOLLWERTE.sha256` (eine neue Fassung braucht eine freigegebene Sollwert-Änderung).
- `modelle.bin`: alte Modelle bytegleich (`ModelleNurAngehaengt`).

## 7. Messpunkte der Stadt (seit A 0.62.1)

`Engine/Stadtbau/StadtLast.cs` misst, was eine Stadt beim Bauen kostet: „Stadt bauen“ = `StadtSzene.Bauen` plus `Vorbereiten`
(alle Stücke, alle Netze) und „Netzdaten“ = Byte aller Netze, die in die Grafikkarte kommen (9 float je Ecke, ein uint je
Index; Stadt, Häuser, Kleingrün, Paket-Netz, Fernformen, Sätze des Instancing, Ampel-Lichter, jedes Netz einmal). Der
Start-Test des Spiels (`AutoMessung.Engine.cs`, alle Orte, Winter, Weihnachten) und des Werkzeugs
(`StadtbauMessung.StadtLast.cs`, Stadt 1, Nacht, Winter, Weihnachten) bauen die Szene dafür frisch. „Stadt bauen“ ist
einmalig und streng (`StadtLast.BauenGrenzeMs`), „Netzdaten“ hat die Grenze `StadtLast.NetzdatenGrenzeMb`. Beide Grenzen sind
Vorschläge bis zu Nicos Antwort (Meldung P12-107); Grenzen nie lockern.

## 8. Eigenes Projekt `Lernplattform.Engine` (gebaut mit A 0.63.0 / S 0.38.0)

Aufbau der Verweise (keiner rückwärts):

```
Lernplattform.Grundlagen  ←  Lernplattform.Engine  ←  Lernplattform.Core  ←  Lernplattform.App / Stadtbau.Core
```

1. **Grundlagen**: die Dateien bleiben an ihrem Ort in `src/Lernplattform.Core/` (Stoppgrenzen und Sollwert-Pfade bleiben
   gleich); `src/Lernplattform.Core/Grundlagen.props` nennt sie, `Lernplattform.Grundlagen.csproj` übersetzt sie,
   `Lernplattform.Core.csproj` nimmt sie heraus. Eine neue Grundlage nur dort eintragen und in `EngineGrenzenTests.Grundlagen`.
2. **Schnittstelle**: `ISpielRegeln` (in `SpielKern.cs`) mit den Regeln, die die Engine vom Spiel-Kern braucht; Feste Namen
   und Zahlen (Läden, Schalter, Möbel-Art, Reichweiten) stehen in `SpielKern`, der Spiel-Kern leitet seine gleichnamigen
   Werte dorthin weiter (gleiche Werte). Eine neue Regel = neues Mitglied in `ISpielRegeln`, Umsetzung in
   `Core/Spiel/SpielKernRegeln.cs` (nur weiterreichen).
3. **Projekt** `src/Lernplattform.Engine` (`Spiel/Probe`, `Stadtbau`). Was die Engine an das Spiel bindet, blieb im
   Spiel-Kern: `StadtSpiel`, `HinweisWahl`, `Tastenbelegung`, `Stadtbau/StadtbauSpiel.cs` (Probestand, Stadt aus Fassung,
   bewegte Teile der Grenzen).
4. **Zeichnen** (`StadtFlaeche*.cs`) bleibt in der App.

Nachweis: Fingerabdrücke, `StadtSzeneHash` und Rechnerfest-Werte, `SOLLWERTE.sha256`, Fassung 0 und Testdateien bitgleich,
Spiel- und Werkzeug-Fotos pixelgleich vorher/nachher.

## 9. Stadtteile mit Nachladen (A 0.82.0 / S 0.54.0, Weisung P12-280, Nico 1c 2b 3b 4a 5b)

Ersetzt „kein Streaming“ (Nico 11.11.2026; Nachladen fest vor der Beta seit Nico 14.11.2026, Weisung P12-250).

- **Raster:** jede Karte ist in feste Kacheln 16 × 16 geteilt (`Stadtbau/Stadtteile.cs`, Namen A1, B3 …, ab Spalte 26 AA …).
  Größte Karte 256 × 256 (`Stadtteile.GroessteSeite`). Bis 64 bleibt die Datei im alten Format, darüber Stadt-Datei Format 3
  und Projekt Format 5 (`StadtFassung.FormatFuer`, `Projekt.FormatFuer`); der Abschnitt `stadtteile` (gezogene Namen) wird
  heute nur gelesen und geprüft, gebaut in S 0.55.0.
- **Bau:** Straßen, Kreuzungen, Bahn, Fluss werden aus der ganzen Stadt geplant; erst die fertigen Dreiecke kommen nach
  ihrer Mitte in eine Kachel (`StadtSzene.KachelVorbereiten`, `Netz.NurKachel`). Boden, Fernkästen (ein Kasten je Haus),
  Instancing und Ampel-Lichter bleiben immer geladen (`StadtSzene.GrundlageVorbereiten`). Summe aller Kacheln = ganzer Bau
  (Test `SpielKachelnTests`).
- **Ladeplan** (`Ladeplan`, reine Rechnung): nah = jede Kachel im Kreis 24 um die Figur, vorbereitet bis 32, frei erst ab
  28 (Grafikkarte) bzw. 36 (Vorrat). `Nachlader` baut im Hintergrund (`Packen`), am Start alle nötigen Kacheln nebeneinander
  (`StartBauen`), und bereitet das Ziel einer Fahrt vor (`Ziel`, Ende des Wegs). Das Spiel lädt hoch in Häppchen
  (`StadtFlaeche.Nachladen.cs`, je Bild höchstens `HochladenJeBildMs`, Rest im nächsten Bild) und baut eine fehlende Kachel
  im Bild nur bis `SofortBisMs` sofort (sonst zeigt das Bild sie fern, nie ein Loch).
- **Fern:** nicht geladene Kacheln zeigen die Fernkästen, darüber leichter Dunst (`Dunst.Staerke` 0,6, Nico P12-281 a).
- **Nur mit fester Kamera draußen** (`StadtFlaeche.NachladenAktiv`); Messungen mit `MessungFrei()` laden alles wie bisher.
  Gegenprobe `StadtFlaeche.NachladenAusFuerTests`.
- **Grenzen** (Nico 4a): 48 MB Netzdaten und 2 000 ms „Stadt bauen“ gelten für das gleichzeitig Geladene; die Grenzen je Bild
  bleiben (160 000/40 Mittel, 125 000/32 Niedrig, 200 000/48 Hoch). Messpunkte „längstes Bild beim Gehen“ (400 ms) und
  „Kachel nachladen“ (seit A 0.83.0 streng, Nico P12-282 a: Bauen 200 ms `StadtLast.KachelBauenGrenzeMs`, Hochladen 16 ms
  `StadtLast.KachelHochladenGrenzeMs`, je langsamste Kachel, wiederholbar; Gegenprobe ganze Karte als ein Stück rot). Start-Test-Teil `nachladen` mit der Testkarte 256 × 256
  (`tests/Lernplattform.Tests/Testdaten/testkarte_256.fistadt`, erzeugt mit `werkzeuge/stadtbau/testkarte.py`).
- **Werkzeug:** Knopf „Stadtteile“ (Taste T) zeigt Raster, Namen und Werte je Kachel (`StadtteilWert`).
- **Werkzeug lädt nach (S 0.55.0, Weisung P12-282):** nur Karten über 64 (`GrenzenLive.MitNachladenFuer`); die 3D-Ansicht
  (`StadtFlaeche.NachladenGrosseKarte`) lädt um die Mitte der Kamera (`NachladenMitte`), ohne Dunst und ohne Fahrtziel. Die
  Grenzen live rechnen je Kachel mit der Spielkamera (Abstand max, Neigung min, vier Drehungen) über
  `StadtbauGrenzen.Nachladen.Bild` = dieselbe Rechnung wie das Zeichnen (`Netz.Laeufe`, Fernkästen); Bytes = Grundlage plus
  Vorrat-Ring (`Ladeplan.Vorbereiten`). Zu teure Kachel = roter Fund mit ihrem Namen (`Texte.StadtteilZuTeuer`), nie „Stadt zu
  teuer“ für die ganze Karte. Start-Test `StadtbauMessung.Testkarte.cs` (Prüfzeit, Stadt bauen geladen < 2 000 ms, Zählung =
  Bild, Gegenprobe zu teure Kachel C3).
- **Namen der Stadtteile (A 0.83.0 / S 0.55.0):** Rechtecke `stadtdaten.stadtteile`; Schild beim Betreten, Rahmen auf der
  Handy-Karte; nur Anzeige (keine Spielzeit, kein Ereignis). Werkzeug Knopf „Stadtteil-Namen“ (Taste B).

## 10. Paket-Städte (A 0.89.0 / S 0.57.0, Weisung P12-297 W3)

- **Abschnitt `paket`** in den Stadtdaten (`Stadtbau/StadtPaket.cs`): `{"kennung": …, "name": …}`, genau diese zwei Felder.
  Nur eine neue Stadt (Kennung `neu_…`) darf ihn tragen, Stadt 1 nie (Fund der Prüfung `StadtbauPruefung.Format`). Regeln der
  Kennung gleich dem Paket (`^[a-z][a-z0-9_]{1,31}$`, reserviert `stadt1`, `falschlieferung`), Name 1–40 Zeichen.
- **Format:** eine Stadt-Datei mit dem Abschnitt bekommt Format 4 (`StadtFassung.FormatFuer`), ein Projekt Format 6
  (`Projekt.FormatFuer`); jede Datei ohne Abschnitt bleibt bitgleich wie vorher. Neue Formatnummer = echte Testdatei der alten.
- **Werkzeug:** „Neue Stadt (Paket)“ setzt den Abschnitt nur beim Anlegen (kein Schritt); „Karte vergrößern“ und „Stadtteil
  einsetzen“ lassen ihn stehen (`KarteVerschieben.OhneLage`). Geschätzte Paketgröße `Projekt.PaketGroesseVon` (Packen wie
  `paket_bauen.py`, höchstens 5 % daneben, Test gegen das gebaute Probe-Paket).
- **Spiel:** das Spiel rechnet nichts mit dem Abschnitt; die App lehnt ein Paket ab, dessen Stadt den Abschnitt eines anderen
  Pakets trägt (`PaketTexte.StadtAnderesPaket`). Pakete im Repo unter `pakete/<kennung>/`, geprüft wie Stadt 1 (beide
  Fundlisten 0 rot, Grenzen je Kachel, jeder Ort erreichbar; `Stadtbau.Tests/PaketeImRepoTests`).
- **Speicher mehrerer Städte** (Welle Grafik G3b, A 1.47.0, Weisung P12-581, Kurzplan P12-350 S1–S4, Nico P12-573 4a 5a):
  im Speicher ist immer nur die Stadt der Figur (Stadt 1 bleibt als Grundlage jeder Paket-Stadt da); die Zielstadt einer
  Zugfahrt entsteht wie bisher im Hintergrund (kurz zwei Städte), danach gibt `SpielSitzung.StaedteFreigeben` jede andere
  Paket-Stadt frei, und nach dem ersten Bild der Zielstadt räumt `SpielSitzung.NachBild`/`Aufraeumen` einmal ganz auf
  (Bereinigung mit Verdichten, freier Speicher geht ans System). Der Fahrplan hält keine Paket-Stadt (`PaketStadtGut`: je
  Kennung und Stand einmal zur Probe gebaut, nur das Ergebnis gemerkt). Netze auf der Grafikkarte zählt
  `StadtFlaeche.NetzeAufGrafikkarte`. Prüfung: Start-Test `AutoMessung.V5.cs` (vier Fahrten, Gegenproben).

## 11. Teil-Dateien und Größe je Datei (A 1.16.0, Weisung P12-395 Punkt 1, Nico 3a in P12-399)

Große Dateien der Engine sind reine Umzüge in Teil-Dateien derselben `partial class` (kein Zeichen Code geändert, Summe der
Zeilen gleich, Fingerabdrücke, `StadtSzeneHash`, Rechnerfest-Werte und Fotos gleich):

| Datei | Teil-Dateien (Thema) |
|---|---|
| `StadtSzene.cs` | `.Netze` (Bau der Netze), `.Bauen` (Bau der ganzen Stadt), `.Strassen` (Straßen, Mittellinien), `.Laufraster`, `.Gruen` (Bäume, Farben der Modelle), `.Modelle` (Modelle der Stadt) |
| `Innenraum.cs` | `.Eingaben` (Bau aus dem Spielstand), `.Aufbau` (Böden, Wände, Treppen), `.Deko` (Einrichtung), `.Eigen` (eigene Möbelformen) |
| `App/Spiel/StadtFlaeche.cs` | `.Shader` (Shader-Quellen), `.Zeichnen` (ein Bild), `.Vorladen` (Vorladen, Hochladen), `.Netze` (Figur, Markierung, Sätze; `RingRadius`), `.Bedienung` (Maus, Finger, Tasten), `.GlNetz` (Netz auf der Grafikkarte) |

Regel: **höchstens 1 500 Zeilen je Datei** in `src/Lernplattform.Engine/` und in `App/Spiel/StadtFlaeche*.cs`
(`EngineDateigroesseTests`, mit Gegenprobe 1 501 Zeilen = Fund). Wird eine Datei zu groß, kommt ein Thema als neue Teil-Datei
dazu (nur Umzug, Nachweis wie oben); die Grenze wird nie angehoben. Tests, die Quelltext lesen, nennen die Teil-Datei.

## 12. Messreihe kalter Bau (A 1.16.0, Sammelliste 438, Nico 1a in P12-399)

Eigener Ablauf `.github/workflows/messreihe.yml`, nur von Hand (Dispatch von `main` oder Label `messreihe` am Pull Request,
danach entfernen); er misst nur, zählt nie als Merge-Tor und ändert keine Einstellung. `werkzeuge/messreihe/messen.sh` baut das
Spiel (und am PC das Werkzeug) zweimal, die Ordner unterscheiden sich nur in `Lernplattform.Engine.dll` (vorab übersetzt mit
ReadyToRun ja/nein, geprüft mit `r2r.py`), und startet je Fassung frische Prozesse mit TieredPGO Vorgabe oder aus
(`DOTNET_TieredPGO=0`), abwechselnd der Reihe nach. Start-Test-Teil `kaltbau` (`AutoMessung.Kaltbau.cs`): erstes Öffnen der
Spielseite und „Stadt bauen Testkarte (geladen)“; das Werkzeug misst mit dem Teil `stadtbau`. Tabelle (Median und alle
Einzelwerte, „fehlt“ statt Weglassen): `auswerten.py`, Artefakt `messreihe-<rid>`. Ergebnis und Empfehlung stehen in
Meldung P12-265; eine Umstellung des Programms (z. B. Engine vorab übersetzen) nur nach eigener Weisung.

## 13. 3D-Bild ohne Kopie (A 1.21.0 / S 0.65.0, Weisung P12-459, Nico 1a-4a)

- Ausgabe der 3D-Flaeche ueber `App/Spiel/GlFlaeche.cs` (Avalonia-Teil, bleibt in der App): Zeichnen wie bisher auf dem
  Oberflaechen-Faden im mit Avalonia geteilten Kontext, aber in einen Ring aus 3 festen Bildern; der Faden des Bildschirms zeigt
  das neueste Bild ohne Kopie (`CompositionCustomVisual`, Skia-Leihe). Neue Texturen nur beim ersten Bild und bei neuer Groesse.
- Buchfuehrung des Rings ohne OpenGL in der Engine (`Spiel/Probe/Bildring.cs`, Tests `GlFlaecheRingTests`), ebenso die Regeln fuer
  den alten Weg (`Ausgabewahl`).
- Alter Weg (Avalonia kopiert jedes Bild) bleibt als Rueckfall und Notschalter (`LERNPLATTFORM_3D_KOPIE=1`). Ring nur mit geteiltem
  Kontext (Linux, Android); Windows (ANGLE/Direct3D 11, Avalonia teilt dort nur Bildspeicher) und macOS zeichnen weiter den alten Weg.
- A6 baut darauf auf: V3 (Werkzeug bei grossen Staedten) und V2 (Zug sichtbar) nutzen die gesparte Zeit je Bild; V5 (Speicher
  mehrerer Staedte) rechnet die 3 festen Bilder (3 × Breite × Hoehe × 4 Byte, Tab A8 rund 27 MB) mit.
