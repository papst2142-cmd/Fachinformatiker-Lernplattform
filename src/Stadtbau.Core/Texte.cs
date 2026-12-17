using System.Globalization;
namespace Stadtbau.Core;

/// <summary>
/// Phase 13 Welle 2: alle sichtbaren Texte des Stadtbau-Werkzeugs an einer Stelle (Deutsch, einfache Worte fuer Nico).
/// Die Oberflaeche nimmt Texte nur von hier, die Tests pruefen Wortlaut und Namen fuer den Screenreader.
/// </summary>
public static partial class Texte
{
    // ---- Kopfleiste ----
    // Patch S 0.5.1 (Weisung P12-35, Nico: "Die Beschreibungen sind zu ungenau"): jeder Knopf sagt, womit er arbeitet
    public const string Neu = "Neues Projekt";
    public const string Oeffnen = "Projekt öffnen";
    public const string Speichern = "Projekt speichern";
    public const string Rueckgaengig = "Rückgängig";
    public const string Wiederholen = "Wiederholen";
    public const string DateiSpeichern = "Stadt-Datei für das Spiel speichern";
    public const string AnCcSenden = "Stadt-Datei an CC senden";
    public const string Hell = "Helle Farben";
    public const string Dunkel = "Dunkle Farben";
    public const string Draufsicht = "Stadt von oben";
    public const string Innenraeume = "Innenräume";

    /// <summary>Patch S 0.5.1 (Weisung P12-35 Punkt 1): Kopfleiste ganz rechts, am PC wie das Fensterkreuz.</summary>
    public const string WerkzeugBeenden = "Werkzeug beenden";

    /// <summary>Patch S 0.5.1 (Weisung P12-37 Punkt 2): ganzer Bildschirm, am PC auch F11, nach einem Neustart gemerkt.</summary>
    public const string Vollbild = "Vollbild";
    public const string VollbildBeenden = "Vollbild beenden";
    public const string VollbildFehler = "Die Einstellung „Vollbild“ konnte nicht gespeichert werden; beim nächsten Start gilt wieder die alte.";

    // ---- Start ----
    public const string Willkommen = "Willkommen im Stadtbau-Werkzeug";
    public const string WillkommenText =
        "Hier baust du die Stadt des Lernspiels und ihre Innenräume um. Lege ein neues Projekt an oder öffne ein vorhandenes. Jede Änderung wird sofort gespeichert, die letzten 20 Stände liegen zusätzlich als Sicherung bereit.";

    /// <summary>Patch S 0.5.1 (Weisung P12-35): was ein Projekt ist und was man darin bauen kann.</summary>
    public const string WasIstEinProjekt = "Was ist ein Projekt?";

    public const string WasIstEinProjektText =
        "Ein Projekt ist deine Baustelle: eine eigene Kopie einer Stadt. Was du darin änderst, ändert das Spiel erst, wenn du die Stadt-Datei an CC schickst und sie eingebaut ist. In einem Projekt kannst du die Stadt von oben umbauen (Straßen, Häuser, Bäume, Laternen, Stücke aus dem Katalog), die Innenräume der Häuser einrichten, Gebäude als Blueprint (Vorlage) speichern und wieder setzen und alles in 3D ansehen.";
    public const string LetzteProjekte = "Zuletzt bearbeitet";
    public const string KeineProjekte = "Noch kein Projekt vorhanden.";
    public const string NurHandy = "Das Werkzeug ist für Tablet und PC gedacht";
    public const string NurHandyText = "Auf einem Handy ist der Bildschirm zu klein zum Bauen. Bitte öffne das Werkzeug auf dem Tablet oder am PC.";

    // ---- Neu ----
    public const string NeuTitel = "Neues Projekt";
    public const string NeuName = "Name des Projekts";
    public const string NeuNameHinweis = "Buchstaben, Ziffern, Leerzeichen, - und _ (höchstens 40 Zeichen).";
    public const string NeuArt = "Was möchtest du bauen?";
    public const string NeuStadt = "Stadt 1 überarbeiten";
    public const string NeuInnenraum = "Innenraum überarbeiten";
    public const string NeuLeer = "Leere Stadt neu bauen";
    public const string NeuOrt = "Welcher Innenraum?";
    public const string Anlegen = "Projekt anlegen";
    public const string Abbrechen = "Abbrechen";
    public const string VorschlagLeer = "Neue Stadt";

    // ---- Neue Stadt (Paket), S 0.57.0 (Weisung P12-297 W3-1) ----
    public const string NeuPaket = "Neue Stadt (Paket)";
    public const string VorschlagPaket = "Neue Paket-Stadt";
    public const string PaketKennung = "Kennung des Pakets";
    public const string PaketKennungHinweis = "Kleine Buchstaben a bis z, Ziffern und _ (2 bis 32 Zeichen). Die Kennung bleibt für immer.";
    public const string PaketName = "Name der Stadt im Spiel";
    public const string PaketNameHinweis = "So steht die Stadt im Fahrplan am Bahnhof (höchstens 40 Zeichen).";
    public const string PaketNurNeueStadt = "Nur eine neue Stadt kann ein Paket sein; Stadt 1 bleibt geschützt.";

    /// <summary>Zeile neben dem Titel einer Paket-Stadt: Kennung und geschaetzte Paketgroesse.</summary>
    public static string PaketZeile(string kennung, string? mb) => "· Paket „" + kennung + "“" + (mb is null ? "" : ", geschätzt " + mb + " MB");

    /// <summary>
    /// Vorgegebener Projektname im Fenster "Neues Projekt" (Sammelliste 219 Punkt 3, mit Umlauten; die Datei heisst in ASCII,
    /// <see cref="Projekt.DateiName"/>): Stadt 1 = "Stadt 1 überarbeiten", Innenraum = "&lt;Ort&gt; umbauen", leer = "Neue Stadt".
    /// </summary>
    public static string Vorschlag(string art, string? ortName) => art switch
    {
        NeuInnenraum => (ortName ?? "Innenraum") + " umbauen",
        NeuLeer => VorschlagLeer,
        NeuPaket => VorschlagPaket,
        _ => NeuStadt,
    };

    public const string NameUngueltig = "Der Name passt nicht. Erlaubt sind Buchstaben, Ziffern, Leerzeichen, - und _ (1 bis 40 Zeichen).";

    // ---- Oeffnen ----
    public const string OeffnenTitel = "Projekt öffnen";
    public const string OeffnenDatei = "Projekt-Datei von woanders holen";

    // Welle S 0.23.0 (Weisung P12-96, Sammelliste 242): Projekte loeschen
    public const string ProjektLoeschenTitel = "Projekt löschen?";
    public const string ProjektLoeschenTipp = "Löscht dieses Projekt. Eine Kopie bleibt in den Sicherungen des Werkzeugs.";

    public static string ProjektLoeschenFrage(string name) =>
        $"Soll das Projekt „{name}“ gelöscht werden? Eine Kopie bleibt in den Sicherungen des Werkzeugs. Deine Blueprints und gespeicherten Stadt-Dateien bleiben.";

    public const string ProjektLoeschenUngespeichert = "Die letzte Änderung an diesem Projekt ist noch nicht gespeichert. Soll sie vor dem Löschen gespeichert werden? Sie kommt dann mit in die Kopie.";
    public const string SpeichernUndLoeschen = "Speichern und löschen";
    public const string OhneSpeichernLoeschen = "Ohne Speichern löschen";
    public const string ProjektLoeschenFehler = "Das Projekt wurde nicht gelöscht: ";

    public static string ProjektGeloescht(string name) => $"Projekt „{name}“ gelöscht, eine Kopie liegt in den Sicherungen";
    public const string NurLesen = "Diese Datei kommt von einer neueren Version des Werkzeugs. Du kannst sie ansehen, aber nicht ändern. Bitte aktualisiere das Werkzeug.";

    // ---- Innenraeume ----
    public const string Ort = "Innenraum";
    public const string Katalog = "Katalog";
    public const string KatalogHinweis = "Tippe ein Stück an und dann auf die Stelle im Grundriss oder in 3D.";
    public const string SetzenAktiv = "Tippe auf die Stelle im Grundriss oder in 3D, an die das Stück soll.";
    public const string Auswahl = "Ausgewähltes Stück";
    public const string NichtsGewaehlt = "Tippe ein Stück im Grundriss oder in 3D an, um es zu bearbeiten.";

    /// <summary>Draufsicht draussen ohne Auswahl (Weisung P12-25: draussen heisst es "auf der Karte").</summary>
    /// <summary>Tipp einer Katalog-Kachel (Sammelliste 222): deutscher Name, englischer Name des Pakets (fuer die Suche), Art.</summary>
    public static string KatalogTipp(string deutsch, string englisch, string art) => deutsch + " (englisch: " + englisch + "), " + art;

    public const string NichtsGewaehltDraussen = "Tippe ein Stück auf der Karte an, um es zu bearbeiten.";
    public const string Drehen = "Drehen";

    /// <summary>Nachbesserung S 0.5.1 (Weisung P12-40 Punkt 4): Drehen leicht finden, auch beim Setzen.</summary>
    public const string DrehenTipp = "Dreht das Stück: Straßen, Kurven, Flüsse und Teiche um 15 Grad, alles andere um 90 Grad. Am PC auch mit der Taste R, mit Umschalt+R zurück.";

    public const string SetzenWaagerecht = "Die Straße wird waagerecht gesetzt. „Drehen“ (oder Taste R) setzt sie senkrecht.";
    public const string SetzenSenkrecht = "Die Straße wird senkrecht gesetzt. „Drehen“ (oder Taste R) setzt sie waagerecht.";

    public static string SetzenGedreht(int vierteldrehungen) =>
        vierteldrehungen == 0 ? "Das Stück wird nicht gedreht gesetzt. „Drehen“ (oder Taste R) dreht es um 90 Grad."
        : "Das Stück wird um " + (vierteldrehungen * 90).ToString(System.Globalization.CultureInfo.InvariantCulture) + " Grad gedreht gesetzt. „Drehen“ (oder Taste R) dreht weiter.";
    public const string Kopie = "Kopieren";
    public const string Loeschen = "Löschen";
    public const string Ware = "Ware";
    public const string KeineWare = "keine Ware";
    public const string Breite = "Breite";
    public const string Tiefe = "Tiefe";
    public const string X = "Links (x)";
    public const string Y = "Oben (y)";
    public const string Uebernehmen = "Übernehmen";
    /// <summary>Welle E (S 0.13.0): Schalter "Einrasten" (ersetzt "Raster aus (feiner schieben)"), Taste E.</summary>
    public const string Einrasten = "Einrasten";

    /// <summary>Welle E: Feld "Winkel" (Grad) an Strassen, Kurven und Fluessen.</summary>
    public const string Winkel = "Winkel (Grad)";

    /// <summary>Welle A 0.70.0 (Sammelliste 314): Tipp am Feld „Winkel“ eines Hauses.</summary>
    public const string WinkelHausTipp = "Drehung des Hauses im Uhrzeigersinn in Grad: 0 = Vorderseite nach unten. Schritte von 15 Grad, andere Werte werden gerundet. Dann „Übernehmen“.";

    /// <summary>Welle A 0.70.0: Tuer an einem schraeg gedrehten Haus.</summary>
    public const string TuerSchraegNicht = "An einem schräg gedrehten Haus kann die Tür noch nicht gesetzt werden. Haus auf 0, 90, 180 oder 270 Grad drehen, Tür setzen, dann wieder schräg drehen: die Tür dreht mit.";

    /// <summary>Welle A 0.70.0: Aussehen eines schraeg gedrehten Hauses.</summary>
    public const string AussehenSchraegNicht = "Ein schräg gedrehtes Haus kann sein Aussehen noch nicht tauschen. Erst auf 0, 90, 180 oder 270 Grad drehen.";

    public const string WinkelTipp = "Richtung vom Anfang zum Ende in Grad: 0 = nach rechts, 90 = nach unten. Ganze Grad, dann „Übernehmen“.";

    public const string DrehgriffHinweis = "Am Kreis über dem Stück ziehen dreht es (Straßen, Kurven, Flüsse und Teiche in 15-Grad-Schritten, alles andere in 90-Grad-Schritten).";

    public const string EinrastenTipp = "An: Stücke rasten im Raster 0,5 ein, Straßen an Straßenenden, Flüsse an Flüsse und den Kartenrand, Häuser und Bänke an den Gehweg. Aus: frei setzen und schieben im feinen Raster 0,1. Taste E.";

    public const string EinrastenInnenTipp = "An: Einrichtung rastet im Raster 0,5 ein. Aus: feiner schieben im Raster 0,1. Taste E.";
    public const string Raum = "Raum";
    public const string RaumAendern = "Raum ändern";
    public const string Tuer = "Tür von / bis";
    public const string Boden = "Boden";
    public const string Grenzen = "Grenzen";
    public const string Pruefungen = "Prüfungen";
    public const string AllesGruen = "Alles in Ordnung.";
    public const string Vergroessern = "Vergrößern";
    public const string Verkleinern = "Verkleinern";
    public const string Einpassen = "Ganz zeigen";

    // Nachbesserung S 0.5.1 (Weisung P12-40 Punkt 2): die Ansicht frei bewegen
    public const string GanzeStadtZeigen = "Ganze Stadt zeigen";
    public const string GanzenRaumZeigen = "Ganzen Raum zeigen";
    public const string GanzeStadtZeigenTipp = "Zeigt die ganze Stadt. Verschieben: auf freier Fläche ziehen, mit der rechten oder mittleren Maustaste oder mit gehaltener Leertaste überall; am Tablet mit einem Finger auf freier Fläche oder mit zwei Fingern.";
    public const string GanzenRaumZeigenTipp = "Zeigt den ganzen Raum. Verschieben: auf freier Fläche ziehen, mit der rechten oder mittleren Maustaste oder mit gehaltener Leertaste überall; am Tablet mit einem Finger auf freier Fläche oder mit zwei Fingern.";
    public const string ZoomTipp = "Vergrößert oder verkleinert die Ansicht; dasselbe geht mit dem Mausrad und am Tablet mit zwei Fingern.";
    public const string Grundriss = "Grundriss";
    public const string DraufsichtHinweis = "Tippe ein Stück der Stadt an, um es zu bearbeiten, oder wähle links ein neues Stück. Ein Doppeltipp auf ein Haus mit Innenraum öffnet den Innenraum.";

    // ---- Stadt aussen (Welle 3) ----
    public const string Strasse = "Straße";
    public const string Haus = "Haus";
    public const string HausOhneOrt = "Gebäude ohne Innenraum";

    /// <summary>Gebaeude aus einem Blueprint mit Innenraum (nur im Werkzeug, Meldung P12-23 Frage 1 a).</summary>
    public const string NeuesGebaeude = "Gebäude aus Blueprint";
    public const string Laterne = "Laterne";
    public const string LaterneDoppelt = "Doppellaterne";
    public const string Beet = "Beet";
    public const string Baum = "Baum";
    public const string Park = "Park";
    public const string Paketplatz = "Paketplatz";

    // S 0.8.0 (Weisung P12-47, Plan P12-26b Abschnitt 10): Wasser
    public const string Fluss = "Fluss";
    public const string Teich = "Teich";
    public const string TeichRund = "Runder Teich";
    public const string Steg = "Steg";
    public const string Eckpunkt = "Eckpunkt";
    public const string Eckpunkte = "Eckpunkte";
    public const string EckpunktDazu = "Eckpunkt dazu";
    public const string EckpunktWeg = "Eckpunkt weg";
    public const string EckpunktWaehlen = "Tippe zuerst einen Eckpunkt an (die runden Griffe am Rand).";
    public const string EckpunktWenigstens = "Ein Teich braucht mindestens drei Eckpunkte, ein Fluss und eine Bahn zwei.";
    public const string EisImWinter = "Eis im Winter (Fluss und Teiche frieren zu)";
    public const string WasserGruppe = "Wasser";
    // ---- Welle K1 (S 0.10.0, Weisung P12-55): Kurven und Radien -------------------------------------------
    public const string Kurve90 = "Kurve 90°";

    public const string Kurve45 = "Kurve 45°";

    public const string SKurve = "S-Kurve";

    public const string Kurve90Tipp = "Setzt eine Kurve um 90 Grad mit dem gewählten Radius. Liegt ein Ende bis 0,5 neben einem Straßenende, rastet die Kurve dort ein.";

    public const string Kurve45Tipp = "Setzt eine Kurve um 45 Grad (Radius 2). Liegt ein Ende bis 0,5 neben einem Straßenende, rastet die Kurve dort ein.";

    public const string SKurveTipp = "Setzt eine S-Kurve aus zwei Bögen von 45 Grad (Radius 2): die Straße versetzt sich seitlich und läuft gerade weiter.";

    public const string KurvenRadius = "Radius der Kurve 90°";

    public const string KurvenRadiusTipp = "Radius in der Mitte der Fahrbahn: 1 ist eng, 3 ist weit. Gilt für die nächste Kurve 90°.";

    public const string Spiegeln = "Spiegeln";

    public const string SpiegelnTipp = "Tauscht links und rechts: die Kurve biegt in die andere Richtung, am PC auch mit der Taste M.";

    public const string KurveGespiegelt = "Kurve gespiegelt";

    public const string SpiegelnNurKurve = "Nur Kurven lassen sich spiegeln.";

    public const string KurveLaengeFest = "Eine Kurve hat eine feste Länge: Radius und Winkel bestimmen sie.";

    public static string SetzenKurveLage(int vierteldrehungen, bool gespiegelt) =>
        SetzenGedreht(vierteldrehungen) + (gespiegelt ? " Gespiegelt." : "");

    // ---- Welle K3 (S 0.11.0, Weisung P12-59): Kreisverkehr ---------------------------------------------------
    public static string KreisverkehrName(double radius) => string.Create(CultureInfo.GetCultureInfo("de-DE"), $"Kreisverkehr, Radius {radius:0.##}");

    public const string KreisverkehrKlein = "Kreisverkehr klein";

    public const string KreisverkehrGross = "Kreisverkehr groß";

    public const string KreisverkehrKleinTipp = "Setzt einen Kreisverkehr mit Radius 2: Ring mit Gehweg, Insel mit Rasen und Baum, vier gerade Zufahrten und vier Laternen. Eine Zufahrt darf weg (drei bleiben).";

    public const string KreisverkehrGrossTipp = "Setzt einen Kreisverkehr mit Radius 3: Ring mit Gehweg, Insel mit Rasen und Baum, vier gerade Zufahrten und vier Laternen. Eine Zufahrt darf weg (drei bleiben).";

    public const string KreisverkehrLaengeFest = "Ein Kreisverkehr hat eine feste Größe: der Radius bestimmt sie. Schieben und Drehen nehmen Zufahrten und Laternen mit.";

    public const string RadiusHier = "Radius an diesem Eckpunkt";

    public const string RadiusHierTipp = "So eng biegt der Fluss an diesem Eckpunkt: 2 ist eng, 3 wie bisher, 5 ist weit.";

    public const string FlussTipp = "Setzt einen Fluss. Ziehe seine Punkte wie bei einer Straße, er bleibt gleich breit. Wo eine Straße ihn quert, baut das Spiel eine Brücke.";
    public const string TeichTipp = "Setzt einen Teich mit Ufer. Ziehe die runden Griffe an den Ecken; die Ecken werden rund gezeichnet.";
    public const string TeichRundTipp = "Setzt einen runden Teich (acht Eckpunkte). Die Griffe lassen sich danach frei ziehen.";
    public const string StegTipp = "Setzt einen Holzsteg. Ein Ende muss auf dem Ufer liegen; über den Fluss gelegt ist er eine Fußgängerbrücke.";
    public const string EckpunktDazuTipp = "Setzt einen neuen Eckpunkt neben den gewählten (sonst in die Mitte der längsten Kante).";
    public const string EckpunktWegTipp = "Nimmt den gewählten Eckpunkt weg.";
    public const string EisTipp = "Nur im Winter: Fluss und Teiche frieren zu, Brücken und Stege bleiben. Ohne Haken sieht das Wasser im Winter aus wie bisher.";
    public const string StegLaenge = "Länge";
    public const string TippWasser = "Fluss, Teich und Steg. Wasser sperrt den Weg; über einen Fluss führen nur Brücken (Straße quer darüber) und Stege.";
    public const string StegBreite = "Breite";

    // Phase 13 Welle 3b (Weisung P12-19): voller CC0-Katalog
    public const string VollerKatalog = "Voller Katalog (CC0)";
    public const string VollerKatalogOeffnen = "Voller Katalog";
    public const string VollerKatalogHinweis = "Alle Modelle aller CC0-Pakete. Wähle eine Gruppe oder suche nach einem Namen (deutsch oder englisch), dann tippe ein Stück an.";
    public const string KatalogSuche = "Suche im Katalog";
    public const string KatalogSucheHinweis = "z. B. Stuhl, Baum, Auto, Kürbis";
    public const string KatalogSchliessen = "Katalog schließen";
    public const string KatalogGruppen = "Gruppen";
    public const string KatalogKeinTreffer = "Kein Stück gefunden. Versuche ein anderes Wort.";
    public const string KatalogMehr = "Weitere anzeigen";
    public const string KatalogLaedt = "Katalog wird geladen …";
    public const string KatalogFehlt = "Der volle Katalog ist in diesem Paket nicht enthalten.";
    public const string Effekt = "Effekt";
    public const string EffektHinweis = "Nur Aussehen: versperrt keinen Weg. Im Plan und in der 3D-Ansicht ein leuchtender Stern.";

    public static string KatalogTreffer(int zahl) => zahl == 1 ? "1 Stück" : zahl.ToString("N0", System.Globalization.CultureInfo.GetCultureInfo("de-DE")) + " Stücke";

    public static string KatalogDreiecke(int dreiecke) => dreiecke.ToString("N0", System.Globalization.CultureInfo.GetCultureInfo("de-DE")) + " Dreiecke";
    public const string Gehweg = "Gehweg";
    public const string GehwegBreite = "Gehweg je Seite (0 bis 0,6)";
    public const string Laenge = "Länge";
    public const string Modell = "Modell";
    public const string PaketVor = "Abstand vor der Tür";
    public const string PaketSeitlich = "Abstand zur Seite";
    public const string Doppelt = "Doppellaterne (zwei Lampen)";
    public const string AussenKatalog = "Stücke für draußen";
    public const string AussenSetzenAktiv = "Tippe auf die Stelle in der Karte, an die das Stück soll.";

    // S 0.9.1 (Weisung P12-53 Teil A): Setzen abwaehlen
    public const string SetzenBeenden = "Setzen beenden";
    public const string SetzenBeendenTipp = "Beendet das Setzen, ohne etwas auf die Karte zu stellen. Danach kannst du wieder Stücke antippen und die Karte frei bewegen. Am PC geht das auch mit der Taste Escape.";
    public const string SetzenBeendet = "Setzen beendet, nichts gesetzt.";
    public const string SetzenKnopfTipp = "Antippen wählt das Stück zum Setzen, nochmal antippen wählt es wieder ab.";
    public const string SetzenGewaehlt = "gewählt";
    public const string LaterneDrehenNicht = "Laternen richten sich im Spiel selbst zur Straße aus.";
    public const string DrehenNichtNoetig = "Dieses Stück sieht von allen Seiten gleich aus.";
    public const string OrtLoeschenNicht = "Ein Haus mit Innenraum gehört zum Spiel und bleibt. Du kannst es verschieben.";
    public const string KopieNicht = "Ein Haus mit Innenraum und den Paketplatz gibt es nur einmal.";
    public const string PaketLoeschenNicht = "Den Paketplatz gibt es genau einmal. Du kannst ihn verschieben.";
    public const string Ansicht3D = "3D-Ansicht";
    public const string Tag = "Tag";
    public const string Nacht = "Nacht";
    public const string Jahreszeit = "Jahreszeit";
    public const string Fest = "Fest";
    public const string KeinFest = "kein Fest";
    public const string ProbeLaufen = "Probe laufen";
    public const string ProbeLaufenHinweis = "Schalte „Figur laufen lassen“ ein und tippe in der 3D-Ansicht auf eine Stelle: die Figur läuft dorthin wie im Spiel. Solange der Schalter an ist, baust du nichts.";
    public const string FigurLaufen = "Figur laufen lassen";
    public const string Ansicht3DBaut = "Die 3D-Ansicht wird neu gebaut …";
    public const string Ansicht3DFehler = "Die 3D-Ansicht lässt sich gerade nicht bauen. Schau bei den Prüfungen nach.";
    public const string Ansicht3DOhneGrafik = "Auf diesem Gerät gibt es keine 3D-Grafik.";
    public const string GrenzenGesamt = "Grenzen in der Gesamtansicht (Nacht, Winter, Weihnachten)";
    public const string GrenzenMessen = "Grenzen messen";
    public const string GrenzenNochNicht = "Noch nicht gemessen. Tippe auf „Grenzen messen“.";
    public const string Ansicht3DHinweis = "Die 3D-Ansicht zeigt die Stadt so, wie das Spiel sie baut. Du baust hier wie in „Stadt von oben“: Stück links wählen und tippen setzt es, ein Stück antippen wählt es, ziehen verschiebt es. Auf freier Fläche ziehen bewegt die Kamera. Mit der rechten Maustaste drehst du sie (links und rechts) und kippst sie (hoch und runter); am Tablet drehst du sie mit zwei Fingern.";

    // S 0.49.0 (Weisung P12-231 Antwort 1a): Innenraum in 3D ansehen
    public const string Innen3DKnopf = "In 3D bauen";
    public const string Innen3DTipp = "Zeigt diesen Innenraum so, wie das Spiel ihn zeichnet, mit Möbeln, Personen und Licht. Du kannst hier auch bauen: Möbel setzen, verschieben, drehen und löschen wie im Grundriss.";
    public const string Innen3DZurueck = "Zurück zum Grundriss";
    public const string Innen3DZurueckTipp = "Zeigt wieder den Grundriss zum Bearbeiten.";
    public const string Innen3DImmerHell = "Innenräume sind im Spiel immer hell.";
    public const string Innen3DEtage = "Etage";
    public const string Innen3DEtageTipp = "Wählt die Etage, die die 3D-Ansicht zeigt.";
    public const string Innen3DFigurTipp = "Tippen lässt die Figur dorthin laufen wie im Spiel. Ist der Schalter aus, wählt und setzt Tippen Möbel.";
    public const string Innen3DBaut = "Der Innenraum wird in 3D gebaut …";
    public const string Innen3DFehler = "Der Innenraum lässt sich gerade nicht in 3D zeigen. Schau bei den Prüfungen nach.";
    public const string Innen3DFehlt = "Diesen Innenraum gibt es im Spiel nicht.";
    public const string Innen3DBauNicht = "Innenräume selbst gebauter Gebäude zeigt die 3D-Ansicht erst, wenn das Gebäude ins Spiel eingebaut ist.";
    public const string Innen3DHinweis = "Du baust hier wie im Grundriss: Stück links wählen und tippen setzt es, ein Möbel antippen wählt es, ziehen verschiebt es; Drehen und Löschen rechts oder mit R und Entf. Auf freier Fläche ziehen bewegt die Kamera, mit der rechten Maustaste drehst du sie, das Mausrad zoomt; am Tablet drehst und zoomst du mit zwei Fingern.";

    // S 0.50.0 (Weisung P12-234 mit P12-231 Antwort 1b): Innenraum in 3D bauen
    public const string InnenBauen3DAusserhalb = "Hier ist kein Raum und kein Flur.";

    // S 0.7.0 (Weisung P12-45, Plan P12-26b Abschnitt 9): Bauen in der 3D-Ansicht
    public const string Bauen3DGehtNicht = "Hier geht das nicht.";
    public const string Bauen3DPasst = "Passt hier.";
    public const string Bauen3DPrueft = "Wird geprüft …";
    public const string Steiler = "Steiler";
    public const string Flacher = "Flacher";
    public const string KippenTipp = "Kippt die Kamera: steiler schaut mehr von oben, flacher mehr von der Seite. Dasselbe geht mit der rechten Maustaste hoch und runter und am Tablet mit zwei Fingern gemeinsam hoch und runter.";
    public const string GanzeStadt3DTipp = "Zeigt die ganze Stadt von oben. Bewegen: auf freier Fläche ziehen; Mausrad oder zwei Finger zoomen.";
    public static string Schatten(bool? passt, string? grund) => passt switch
    {
        true => Bauen3DPasst,
        false => "Geht hier nicht: " + grund,
        null => Bauen3DPrueft,
    };
    public const string PruefungenDraussen = "Prüfungen draußen";
    public const string PruefungLaeuft = "Prüfung läuft …";
    public const string HausSetzen = "Gebäude setzen";
    public const string KeineInnenraeume = "Diese Stadt hat noch keine Häuser mit Innenraum.";
    public const string LeerBreite = "Breite der Stadt (8 bis 256)";
    public const string LeerHoehe = "Tiefe der Stadt (8 bis 256)";
    public const string LeerGroesseUngueltig = "Die Größe passt nicht. Erlaubt sind 8 bis 256 in Schritten von 0,5.";

    // ---- Export und Senden ----
    public const string ExportGesperrt = "Datei kann noch nicht gespeichert werden";
    public const string ExportOk = "Datei gespeichert";
    public const string SendenFrage = "Die Datei geht an CC, der sie ins Spiel einbaut und prüft. Möchtest du eine Nachricht dazuschreiben? (freiwillig)";
    public const string SendenTitel = AnCcSenden;
    public const string Senden = "Senden";
    public const string Gesendet = "Gesendet";
    public const string SendenFehler = "Senden hat nicht geklappt";
    public const string SendenNichtVerfuegbar = "Senden ist in dieser Fassung nicht verfügbar. Nimm „" + DateiSpeichern + "“ und gib die Datei an CC.";
    public const string Ok = "OK";
    public const string Gespeichert = "Gespeichert";

    // ---- Blueprints (Phase 13 Welle 4c, Weisung P12-32) ----
    public const string MeineBlueprints = "Meine Blueprints";
    public const string BlueprintsHinweis = "Ein Blueprint ist ein Gebäude, das du gestaltet hast, als Vorlage. Antippen, dann auf die Karte tippen: dort steht es als neues Gebäude.";
    public const string KeineBlueprints = "Noch kein Blueprint. Wähle ein Haus und tippe auf „Als Blueprint speichern“.";
    public const string AlsBlueprintSpeichern = "Als Blueprint speichern";
    public const string BlueprintTitel = "Als Blueprint speichern";
    public const string BlueprintName = "Name des Blueprints";
    public const string BlueprintNameHinweis = "Buchstaben (auch ä, ö, ü, ß), Ziffern, Leerzeichen, - und _ (höchstens 40 Zeichen).";
    public const string BlueprintGespeichert = "Blueprint gespeichert";
    public const string BlueprintSetzen = "Blueprint setzen";
    public const string BlueprintGesetzt = "Blueprint gesetzt";
    public const string Umbenennen = "Umbenennen";
    public const string UmbenennenTitel = "Blueprint umbenennen";
    public const string BlueprintLoeschenTitel = "Blueprint löschen?";
    public const string BlueprintGeloescht = "Blueprint gelöscht";
    public const string BlueprintGibtEs = "Einen Blueprint mit diesem Namen gibt es schon.";
    public const string BlueprintKaputt = "Die Datei ist beschädigt und lässt sich nicht lesen.";
    public const string BlueprintKeiner = "Das ist keine Blueprint-Datei des Stadtbau-Werkzeugs.";
    public const string BlueprintNeuer = "Die Datei stammt aus einer neueren Version des Werkzeugs. Bitte das Werkzeug aktualisieren.";
    public const string BlueprintPruefsumme = "Die Datei wurde verändert oder ist beschädigt (Prüfsumme passt nicht).";
    public const string BlueprintNichtLesbar = "Die Datei lässt sich gerade nicht öffnen.";
    public const string BlueprintAusserhalb = "Die Stelle liegt außerhalb der Karte.";
    public const string BlueprintNurHaus = "Als Blueprint lassen sich Häuser und Gebäude speichern.";
    // Welle S 0.24.0 (Weisung P12-100, Sammelliste 245): Tuer an Gebaeuden ohne Innenraum auf Wunsch
    public const string TuerDazu = "Tür dazu";
    public const string TuerDazuTipp = "Legt eine Tür in der Mitte der Wand an, die zur nächsten Straße zeigt, und einen Fußweg bis zur Straße. Mit „Tür setzen“ lässt sie sich an jede Wand stellen. Mit „Einrasten“ rückt das Haus mit der Tür an den Gehweg.";
    // Welle S 0.28.0 (Weisung P12-121, Nico 2a 3a, Sammelliste 260): Tuer selbst setzen
    public const string TuerSetzenKnopf = "Tür setzen";
    public const string TuerSetzenTipp = "Danach eine Wand des Hauses antippen: Die Tür kommt an diese Stelle, der Fußweg führt zur nächsten Straße. Die Tür lässt sich an der Wand entlang ziehen, auch um die Ecke. Escape oder der Knopf beendet es.";
    public const string TuerSetzenBeenden = "Tür setzen beenden";
    public const string TuerSetzenSchritt = "Tür setzen";
    public static string TuerSetzenHinweis(string name) => "Eine Wand von „" + name + "“ antippen oder die Tür an der Wand entlang ziehen.";
    public static string TuerSetzenDaneben(string name) => "Bitte eine Wand von „" + name + "“ antippen.";

    /// <summary>Sammelliste 277: Tipp, bevor die Fassade fertig gerechnet ist (die Tuer kommt danach von selbst).</summary>
    public const string TuerFassadeRechnet = "Fassade wird berechnet … Die Tür kommt gleich an die getippte Stelle.";
    public static string TuerGesetzt(string name) => "Tür von „" + name + "“ gesetzt";

    /// <summary>Fund 262: roter Fund, wenn eine gezeichnete Tuer nicht sauber in der Wand sitzt (Gruende aus StadtTueren.NichtBuendig).</summary>
    public static string TuerNichtBuendig(string name, IEnumerable<string> gruende) =>
        "Die Tür von „" + name + "“ sitzt nicht sauber in der Wand: " + string.Join("; ", gruende.Select(g => g switch
        {
            "vorne" => "ein Teil der Wand steht vor der Tür, der Rahmen steckt in der Fassade",
            "hinten" => "hinter der Tür liegt eine Nische oder ein Fenster",
            "fehlt" => "die Tür ragt seitlich über die Wand hinaus",
            "tuer" => "sie liegt über einer Tür des Gebäudes",
            _ => g,
        })) + ".";

    /// <summary>Tipp zum Fund „Tür nicht sauber in der Wand“.</summary>
    public const string TuerNichtBuendigTipp = "Mit „Tür setzen“ auf eine glatte Wand legen oder mit „Einrasten“ auf die eigene Tür des Gebäudes ziehen.";
    public const string TuerEntfernen = "Tür entfernen";
    public const string TuerEntfernenTipp = "Nimmt die Tür und ihren Fußweg wieder weg. Das Gebäude bleibt stehen.";
    public const string TuerNurGebaeude = "Eine Tür lässt sich nur an ein Gebäude ohne Innenraum setzen.";
    public const string TuerSchonDa = "Dieses Gebäude hat schon eine Tür.";
    public const string TuerWegOhneStrasse = "Der Fußweg von der Tür erreicht keine Straße";

    /// <summary>Welle S 0.33.0 (Weisung P12-148 Frage 4 = a): die Tuer ist auf die naechste glatte Stelle der Wand gerueckt.</summary>
    /// <summary>Weisung P12-212 Punkt 1: „Tür dazu“ an einem Gebäude mit Toren fand keine glatte Wand ohne Tor.</summary>
    public const string TuerImTorKeineSeite = "Die Tür liegt im Tor: an den Wänden ohne Tor gibt es keine glatte Stelle für eine Tür. Mit „Tür setzen“ kannst du sie von Hand an eine andere Stelle legen.";

    public const string TuerEingerastetGlatt = "Die Tür ist auf die nächste glatte Stelle der Wand gerückt (dort war ein Fenster oder eine Nische).";

    /// <summary>Welle S 0.33.0: an dieser Wand gibt es keine Stelle, an der die Tuer buendig sitzt.</summary>
    /// <summary>Welle S 0.33.0 (Sammelliste 273): Vorlese-Zusatz eines Funds mit Stelle.</summary>
    public const string FundAntippen = "Antippen zeigt die Stelle";

    /// <summary>Welle S 0.33.0 (Sammelliste 273): Vorlese-Zusatz eines Funds ohne Stelle.</summary>
    public const string FundOhneStelle = "Dieser Fund hat keine Stelle zum Zeigen";

    public const string TuerKeineGlatteStelle = "An dieser Wand gibt es keine glatte Stelle für die Tür. Eine andere Wand wählen.";
    public const string TuerWegOhneStrasseTipp = "Eine Straße vor die Tür legen oder das Gebäude näher an eine Straße schieben.";
    public const string TuerAnHausTipp = "Das Gebäude drehen oder schieben, damit vor der Tür Platz ist.";
    public const string TuerImWasserTipp = "Das Gebäude drehen oder vom Wasser wegschieben.";
    public const string BahnhofNichtAmGleisTipp = "Den Bahnhof näher an ein Gleis schieben (höchstens 1,5 entfernt).";
    public static string TuerAnHaus(string name) => "Die Tür von „" + name + "“ führt direkt in ein anderes Gebäude.";
    public static string TuerImWasser(string name) => "Die Tür von „" + name + "“ führt ins Wasser.";
    public static string BahnhofNichtAmGleis(string name) => "„" + name + "“ steht nicht an einem Gleis.";
    // Welle S 0.25.0 (Sammelliste 246, Weisung P12-104): Katalog-Stueck vor einer Tuer
    public const string Bahnsteig = "Bahnsteig";
    public const string TuerVerstelltTipp = "Das Stück zur Seite schieben, damit Tür und Weg davor frei sind.";
    public static string TuerVerstellt(string stueck, string haus) => "„" + stueck + "“ steht vor der Tür von „" + haus + "“: die Figur kommt nicht hinein.";
    public static string ModellTipp(string kennung) => "Kennung: " + kennung;
    public static string TuerDazuGemacht(string name) => "Tür an „" + name + "“ gesetzt";

    // Patch S 0.46.1 (Weisung P12-225): Eingang an einem Ort automatisch, neues Aussehen fuer einen alten Haltepunkt
    public const string EingangAutomatisch = "Eingang automatisch setzen";
    public const string EingangAutomatischTipp = "Legt die Tür dieses Orts neu an, wie „Tür dazu“: an die Wand zur nächsten Straße, an Gebäuden mit Toren an eine Wand ohne Tor. Hat keine Wand ohne Tor Platz, bekommt die Tür einen kleinen Vorbau. Innenraum und Aufgaben bleiben gleich.";
    public const string EingangKeinPlatz = "Für den Eingang wurde kein Platz an der Hauswand gefunden. Mit „Tür setzen“ kannst du ihn von Hand legen.";
    public static string EingangGemacht(string name) => "Eingang an „" + name + "“ neu gesetzt";
    public const string HaltepunktNeu = "Neues Aussehen: Haltepunkt mit freiem Bahnsteig";
    public const string HaltepunktNeuTipp = "Gibt diesem Haltepunkt das neue Aussehen: Bahnsteig frei, Wartehäuschen dahinter, blaue Zuganzeige daneben. Das Haus legt sich ans Gleis, die Tür kommt ans Häuschen. Innenraum und Aufgaben bleiben gleich.";
    public const string HaltepunktNichtAmGleis = "Der Haltepunkt hat das neue Aussehen, liegt aber an keinem geraden Gleisstück. Schiebe ihn ans Gleis, dann legt er sich an.";
    public static string HaltepunktGemacht(string name) => "„" + name + "“ hat das neue Aussehen";
    // S 0.31.0 (Weisung P12-130 Frage 2 = a): Katalog-Stueck als Gebaeude uebernehmen
    public const string AlsGebaeude = "Als Gebäude übernehmen";
    public const string AlsGebaeudeTipp = "Macht aus dem Stück ein Gebäude: es bekommt eine Tür, einen Weg zur Straße und einen Innenraum. Danach gehen „Tür setzen“, Innenraum und „Als Blueprint speichern“.";
    public const string AlsGebaeudeEffekt = "Ein Effekt kann kein Gebäude werden.";
    public const string AlsGebaeudeOhneModell = "Zu diesem Stück fehlt das Modell im Katalog.";
    public static string AlsGebaeudeGemacht(string name) => "„" + name + "“ ist jetzt ein Gebäude mit Tür und Innenraum";

    public const string BlueprintSchonDa = "Dieses Gebäude steht schon in der Stadt.";
    public const string BlueprintSchonDaTipp = "Das Spiel zeichnet die Tür nur am ersten Gebäude dieses Modells. Eines der beiden löschen.";

    public const string NeueGebaeude = "Gebäude aus Blueprints";
    public const string BauInnenNochNichtTipp = "Nichts geht verloren: der Innenraum bleibt im Projekt und im Blueprint.";

    public static string BauInnenNochNicht(string name) =>
        $"Der Innenraum von „{name}“ kommt erst mit den neuen Städten ins Spiel.";

    public static string BauName(string name) => name + " (neu)";

    public static string BlueprintModellAnders(string modell) =>
        $"In dieser Stadt gibt es schon ein anderes Modell mit dem Namen „{modell}“. Der Blueprint lässt sich hier nicht setzen.";

    public static string BlueprintLoeschenFrage(string name) =>
        $"Soll der Blueprint „{name}“ gelöscht werden? Die Datei kommt vorher in die Sicherungen.";

    // ---- Welle D2: Grenzen live, Waermekarte (Weisung P12-157, Kurzplan P12-97, Hinweise P12-156) ----
    private static readonly System.Globalization.CultureInfo De = System.Globalization.CultureInfo.GetCultureInfo("de-DE");

    public const string GrenzenLive = "Grenzen live";
    public const string GrenzenLiveRechnet = "Grenzen werden gerechnet …";
    public const string GrenzenLiveTipp = "Wie teuer die Stadt im Spiel ist: das teuerste Bild aus der Gesamtansicht und aus vielen Nahansichten über die ganze Stadt (Nacht, Winter, Weihnachten). Der Balken zeigt den größeren Anteil an der Grenze. Grün bis 75 %, gelb bis 100 %, rot darüber.";

    /// <summary>Hinweis P12-156 Punkt 2: welcher Wert den Balken fuellt steht vorn, der andere in Klammern.</summary>
    public static string GrenzenLiveKopf(long dreiecke, int aufrufe, long grenzeDreiecke, int grenzeAufrufe)
    {
        var d = (int)Math.Round(100.0 * dreiecke / grenzeDreiecke);
        var a = (int)Math.Round(100.0 * aufrufe / grenzeAufrufe);
        return (double)aufrufe / grenzeAufrufe > (double)dreiecke / grenzeDreiecke
            ? $"Aufrufe {a} % (Dreiecke {d} %)"
            : $"Dreiecke {d} % (Aufrufe {a} %)";
    }

    public static string GrenzenLiveGesamt(long dreiecke, int aufrufe) =>
        string.Create(De, $"Gesamtansicht: {dreiecke:N0} Dreiecke · {aufrufe} Aufrufe");

    public static string GrenzenLiveNah(long dreiecke, int aufrufe) =>
        string.Create(De, $"Teuerste Nahansicht: {dreiecke:N0} Dreiecke · {aufrufe} Aufrufe");

    public static string GrenzenLiveName(string kopf) =>
        string.Create(De, $"Grenzen live: {kopf}, Grenzen {StadtbauGrenzenWerte}");

    private static string StadtbauGrenzenWerte => string.Create(De,
        $"{Lernplattform.Core.Stadtbau.StadtbauGrenzen.Dreiecke:N0} Dreiecke und {Lernplattform.Core.Stadtbau.StadtbauGrenzen.Aufrufe} Aufrufe");

    public static string StadtZuTeuer(bool nah, long dreiecke, int aufrufe) => string.Create(De,
        $"Stadt zu teuer: {(nah ? "in der Nahansicht hier" : "in der Gesamtansicht")} {dreiecke:N0} Dreiecke und {aufrufe} Zeichenaufrufe, erlaubt sind {StadtbauGrenzenWerte}.");

    // ---- Welle S 0.55.0 (Weisung P12-282 Punkt 3): grosse Karten mit Nachladen, Kosten je Stadtteil ----

    /// <summary>Zeile statt der Gesamtansicht bei grossen Karten (das Spiel zeigt sie nie ganz).</summary>
    public static string GrenzenLiveGeladen(double mb) => string.Create(De,
        $"Gleichzeitig geladen: höchstens {mb:N1} MB Netzdaten (erlaubt {Lernplattform.Core.Stadtbau.StadtLast.NetzdatenGrenzeMb:N0} MB)");

    /// <summary>Zeile statt der Nahansicht bei grossen Karten: der teuerste Stadtteil.</summary>
    public static string GrenzenLiveStadtteil(string name, long dreiecke, int aufrufe) =>
        string.Create(De, $"Teuerster Stadtteil {name}: {dreiecke:N0} Dreiecke · {aufrufe} Aufrufe");

    /// <summary>Roter Fund: ein Stadtteil ist zu teuer (Name, Werte, weitere zu teure Stadtteile).</summary>
    public static string StadtteilZuTeuer(string name, long dreiecke, int aufrufe, IReadOnlyList<string> weitere) => string.Create(De,
        $"Stadt zu teuer: im Stadtteil {name} zeigt das Spiel bis zu {dreiecke:N0} Dreiecke und {aufrufe} Zeichenaufrufe, erlaubt sind {StadtbauGrenzenWerte}.")
        + (weitere.Count == 0 ? "" : " Auch zu teuer: " + string.Join(", ", weitere) + ".");

    /// <summary>Roter Fund: gleichzeitig geladen zu viel (Netzdaten).</summary>
    public static string StadtGeladenZuViel(double mb, string name) => string.Create(De,
        $"Stadt zu teuer: steht die Figur im Stadtteil {name}, sind bis zu {mb:N1} MB Netzdaten gleichzeitig geladen, erlaubt sind {Lernplattform.Core.Stadtbau.StadtLast.NetzdatenGrenzeMb:N0} MB.");

    public const string StadtZuTeuerTipp = "Hier stehen zu viele Stücke dicht beieinander. Weniger oder einfachere Stücke setzen (die Wärmekarte zeigt, wo die meisten Dreiecke liegen). Solange die Stadt zu teuer ist, ruckelt das Spiel auf dem Tablet; darum sind Speichern als Stadt-Datei und Senden an CC gesperrt.";

    public const string Waermekarte = "Wärmekarte";
    public const string WaermekarteTipp = "Färbt die Stadt von oben je Feld nach der Zahl der Dreiecke (W). Nur zum Ansehen, ändert nichts.";
    public const string WaermekarteLegende = "Dreiecke je Feld";

    public static string WaermekarteStufe(long von, long? bis) =>
        bis is { } b ? string.Create(De, $"{von:N0}–{b:N0}") : string.Create(De, $"ab {von:N0}");

    public static string WaermekarteFeld(int x, int y, long dreiecke) => string.Create(De, $"Feld {x}/{y}: {dreiecke:N0} Dreiecke");

    // ---- Welle Nachladen S 0.54.0 (Weisung P12-280, Nico 1c): Stadtteile zeigen ----
    public const string Stadtteile = "Stadtteile";
    public const string StadtteileTipp = "Zeigt das Raster der Stadtteile (je 16 × 16 Felder) mit Namen, Dreiecken und Netzdaten (T). Das Spiel lädt draußen nur die Stadtteile um die Figur. Nur zum Ansehen, ändert nichts.";
    public const string StadtteileRechnet = "Stadtteile: Werte werden gerechnet …";

    public static string StadtteileFertig(int anzahl) => string.Create(De, $"Stadtteile: Werte für {anzahl} Stadtteile gerechnet.");

    /// <summary>Werte einer Kachel in der Draufsicht (zweite Zeile unter dem Namen).</summary>
    public static string StadtteilWerte(long dreiecke, double mb) => string.Create(De, $"{dreiecke:N0} Dreiecke · {mb:N1} MB");

    /// <summary>Vorlesen und Melden: Name und Werte einer Kachel.</summary>
    public static string StadtteilName(string name, long? dreiecke, double? mb) =>
        dreiecke is { } d && mb is { } m ? string.Create(De, $"Stadtteil {name}: {d:N0} Dreiecke, {m:N1} MB") : "Stadtteil " + name;

    /// <summary>In 3D: welcher Stadtteil in der Mitte der Ansicht liegt.</summary>
    public static string StadtteileIn3D(string stadtteil) => "In der Mitte der Ansicht: " + stadtteil + ". Das Raster zeigt die Stadt von oben.";

    public static string Grenzzeile(long dreiecke, int aufrufe, long grenzeDreiecke, int grenzeAufrufe) =>
        string.Create(System.Globalization.CultureInfo.GetCultureInfo("de-DE"),
            $"{dreiecke:N0} von {grenzeDreiecke:N0} Dreiecken, {aufrufe} von {grenzeAufrufe} Zeichenaufrufen");

    // ---- Updates (Nachbesserung S 0.5.1, Weisung P12-42 Punkt 1) ----
    public const string UpdateSuchen = "Nach Updates suchen";
    public const string UpdateSuchenTipp = "Fragt bei GitHub nach, ob es eine neuere Version des Werkzeugs gibt. Deine Projekte bleiben beim Update erhalten.";
    public const string UpdateSucht = "Suche nach einer neuen Version …";
    public const string UpdateNeuTitel = "Neue Version";

    public static string UpdateNeuText(string? version) =>
        "Es gibt eine neue Version des Stadtbau-Werkzeugs" + (version is { Length: > 0 } v ? " (S " + v + ")" : "") + ". Deine Projekte bleiben erhalten.";

    public const string UpdateJetzt = "Jetzt aktualisieren";
    public const string UpdateSpaeter = "Später";
    public const string UpdateLaedt = "Neue Version wird geladen …";

    public static string UpdateAktuell(string anzeige) => "Du hast die neueste Version (" + anzeige + ").";

    public const string UpdateNichtInstalliert = "Dieses Werkzeug wurde nicht mit dem Installationsprogramm eingerichtet. Updates kommen nur in die installierte Fassung; lade die neue Version von der Download-Seite.";
    public const string UpdateFehler = "Die Suche hat nicht geklappt, vielleicht fehlt gerade das Internet. Versuche es später noch einmal.";

    // ---- Update am Tablet (S 0.6.0, Weisung P12-42 Punkt 2; Wortlaut nach dem Update der Lernplattform am Handy, A 0.39.0) ----
    public static string TabletJetztHinweis(string mb) =>
        "Das Werkzeug lädt die neue Version selbst (etwa " + mb + " MB), prüft sie und installiert sie.";

    public static string TabletMobileDaten(string mb) => "Du bist gerade nicht im WLAN. Das Update lädt etwa " + mb + " MB über mobile Daten.";

    public const string TabletLaeuft = "Die neue Version ist geprüft und wird installiert. Android schließt das Werkzeug dafür kurz; öffne es danach einfach wieder. Deine Projekte bleiben erhalten.";
    public const string TabletErlaubnisTitel = "Erlaubnis für Updates";
    public const string TabletErlaubnisText = "Damit sich das Werkzeug selbst aktualisieren kann, braucht es einmalig die Erlaubnis „Unbekannte Apps installieren“. "
        + "Tippe auf „Zur Einstellung“, schalte dort „Von dieser Quelle zulassen“ ein und tippe dann auf „Zurück“. Das Update geht danach von allein weiter.";
    public const string TabletZurEinstellung = "Zur Einstellung";
    public const string TabletAbbrechen = "Abbrechen";
    public const string TabletKeineErlaubnis = "Ohne die Erlaubnis „Unbekannte Apps installieren“ kann sich das Werkzeug nicht selbst aktualisieren. Die neue Version gibt es auch über „Zur Download-Seite“.";
    public const string TabletFehlerTitel = "Update hat nicht geklappt";
    public const string TabletZurSeite = "Zur Download-Seite";
    public const string TabletAbgebrochen = "Die Installation wurde abgebrochen. Deine Projekte sind unverändert. Du kannst es später erneut versuchen.";
    public const string TabletFremdeDatei = "Die geladene Datei stammt nicht vom Stadtbau-Werkzeug (Signatur stimmt nicht). Sie wurde gelöscht und nicht installiert. Deine Projekte sind unverändert.";
    public const string TabletNichtNeuer = "Die geladene Datei ist nicht neuer als die installierte Version. Sie wurde gelöscht und nicht installiert. Deine Projekte sind unverändert.";
    public const string TabletGesperrt = "Android hat die Installation gesperrt, zum Beispiel durch die „Automatische Sperre“ in den Samsung-Einstellungen. Deine Projekte sind unverändert.";

    /// <summary>
    /// Texte des gemeinsamen Update-Teils (Lernplattform.Core.Update, Wortlaut der Lernplattform) fuer das Werkzeug:
    /// wo die Lernplattform von sich oder vom Lernstand spricht, steht hier der Text des Werkzeugs; alle anderen bleiben.
    /// </summary>
    public static string TabletText(string text) => text switch
    {
        Lernplattform.Core.Texte.UpdateTexte.HandyAbgebrochen => TabletAbgebrochen,
        Lernplattform.Core.Texte.UpdateTexte.FremdeDatei => TabletFremdeDatei,
        Lernplattform.Core.Texte.UpdateTexte.NichtNeuer => TabletNichtNeuer,
        Lernplattform.Core.Texte.UpdateTexte.AndroidGesperrt => TabletGesperrt,
        Lernplattform.Core.Texte.UpdateTexte.KeineErlaubnis => TabletKeineErlaubnis,
        _ => text,
    };

    // ---- Beenden (Patch S 0.5.1, Weisung P12-35 Punkt 1) ----
    public const string BeendenTitel = "Werkzeug beenden?";
    public const string BeendenFrage = "Die letzte Änderung ist noch nicht gespeichert. Soll sie vor dem Beenden gespeichert werden?";
    public const string SpeichernUndBeenden = "Speichern und beenden";
    public const string OhneSpeichernBeenden = "Ohne Speichern beenden";
    public const string BeendenWartet = "Einen Moment, die Arbeit im Hintergrund wird fertig …";
    /// <summary>Nachbesserung S 0.5.1 (Weisung P12-40 Punkt 5): automatisches Speichern gescheitert, der Schritt bleibt.</summary>
    public const string AutoSpeichernFehler = "Speichern hat gerade nicht geklappt, deine Änderung ist aber da und kann zurückgenommen werden. Der nächste Schritt versucht es wieder. Grund: ";
    public const string BeendenSpeichernFehler = "Speichern hat nicht geklappt, das Werkzeug bleibt offen: ";

    // ---- Tipps (Patch S 0.5.1, Weisung P12-35 Punkt 2): ein Satz je Knopf der Kopfleiste und je Gruppe links ----
    // Am PC beim Zeigen mit der Maus, am Tablet bei langem Druck; der Screenreader liest sie als Hilfetext.

    /// <summary>Tipp je Knopf der Kopfleiste (Schluessel = Beschriftung; Test: jeder Knopf hat einen).</summary>
    public static readonly IReadOnlyDictionary<string, string> KopfTipps = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        [Draufsicht] = "Zeigt die ganze Stadt von oben: Straßen, Häuser, Bäume und Laternen setzen, verschieben und löschen.",
        [Innenraeume] = "Zeigt den Grundriss eines Hauses von innen: Regale, Möbel und Waren einrichten.",
        [Ansicht3D] = "Zeigt die Stadt so, wie das Spiel sie zeichnet, bei Tag oder Nacht und zu jeder Jahreszeit.",
        [Neu] = "Legt ein neues Projekt an: Stadt 1 überarbeiten, einen Innenraum umbauen oder eine leere Stadt neu bauen.",
        [Oeffnen] = "Öffnet ein Projekt, an dem du schon gearbeitet hast.",
        [Speichern] = "Speichert das Projekt und legt zusätzlich eine Sicherung an (jede Änderung wird ohnehin sofort gespeichert).",
        [Rueckgaengig] = "Nimmt die letzte Änderung zurück (Strg+Z).",
        [Wiederholen] = "Macht die zuletzt zurückgenommene Änderung wieder (Strg+Y).",
        [DateiSpeichern] = "Prüft die Stadt und speichert sie als Datei, die CC ins Spiel einbauen kann.",
        [AnCcSenden] = "Prüft die Stadt und schickt die Datei für das Spiel direkt an CC.",
        [Dunkel] = "Schaltet zwischen hellen und dunklen Farben um.",
        [Vollbild] = "Zeigt das Werkzeug über den ganzen Bildschirm, am PC auch mit der Taste F11.",
        [VollbildBildschirm] = "Wählt, auf welchem Bildschirm das Vollbild erscheint (nur mit zwei oder mehr Bildschirmen, gilt auch beim nächsten Start).",
        [WerkzeugBeenden] = "Schließt das Werkzeug, deine Arbeit ist dabei gespeichert.",
        [Spielgeschichte] = TippSpielgeschichte,
        [Quests] = TippQuests,
        [Questgeber] = TippQuestgeber,
        [SpielMenue] = TippSpielMenue,
        [GebaeudeEntwerfen] = "Baut ein eigenes Gebäude aus Wänden, Dächern und Fenstern und speichert es als Blueprint.",
        [MenueProjekt] = TippMenueProjekt,
        [MenueEinstellungen] = TippMenueEinstellungen,
        [Tastenkuerzel] = TippTastenkuerzel,
        [UpdateSuchen] = "Fragt bei GitHub nach, ob es eine neuere Version des Werkzeugs gibt, deine Projekte bleiben dabei erhalten.",
        [AnsichtWahl] = TippAnsichtWahl,
    };

    // ---- S 0.82.0 (Weisung P12-959, Plan P456-03 Stufe W1, Nico 2a): Wahl "Ansicht: bisher / Godot (Test)" ----
    /// <summary>Eintrag im Menue Einstellungen (Schluessel; die Beschriftung zeigt die Wahl, <see cref="AnsichtText"/>).</summary>
    public const string AnsichtWahl = "Ansicht";
    public const string AnsichtBisher = "Ansicht: bisher";
    public const string AnsichtGodot = "Ansicht: Godot (Test)";
    public const string TippAnsichtWahl = "Wählt, womit die 3D-Ansicht die Stadt zeigt: wie bisher oder mit Godot wie das neue Spiel (Test, eigenes Fenster, nur ansehen und speichern).";
    public static string AnsichtText(bool godot) => godot ? AnsichtGodot : AnsichtBisher;
    /// <summary>WG-01 Frage 5a (Weisung P12-962): ohne Godot-Werkzeug im Paket (Android, W1 nur Windows) ausgegraut.</summary>
    public const string AnsichtNichtVerfuegbar = "Ansicht: Godot (Test) · nicht verfügbar";
    /// <summary>Weisung P12-976 W2: Auswahlfeld der Godot-Ansicht, solange keine Stadt aus der Liste offen ist (nie ein leerer Kasten).</summary>
    public const string AnsichtStadtWaehlen = "Projekt oder Fassung wählen …";
    public const string AnsichtGodotLaeuft = "Die 3D-Ansicht läuft im eigenen Fenster (Godot, Test). Das Werkzeug wartet, bis du das Fenster schließt.";
    public const string AnsichtGodotFertig = "Godot-Fenster geschlossen, Projekt neu geladen.";
    public const string AnsichtGodotFehler = "Die Godot-Ansicht ließ sich nicht starten. Die bisherige 3D-Ansicht bleibt nutzbar (Einstellungen: Ansicht: bisher).";

    /// <summary>Tipp je Gruppe der Liste links (Stadt von oben und Innenräume).</summary>
    public const string TippAussenKatalog = "Einfache Stücke für die Stadt: antippen, dann die Stelle auf der Karte antippen.";
    public const string TippVollerKatalog = "Öffnet alle rund 1 500 freien Grafiken (CC0) zum Suchen und Setzen.";
    public const string TippHausOhneOrt = "Setzt ein Gebäude ohne Innenraum, zum Beispiel ein Wohnhaus als Kulisse.";
    public const string TippMeineBlueprints = "Deine gespeicherten Gebäude-Vorlagen: antippen und auf die Karte setzen.";
    public const string TippOrt = "Wähle das Haus, dessen Innenraum du einrichten willst.";
    public const string TippKatalog = "Möbel und Regale für den Innenraum: antippen, dann die Stelle im Grundriss oder in 3D antippen.";

    public static string TippGruppe(string gruppe) => $"Stücke der Gruppe „{gruppe}“ für den Innenraum.";

    // ---- Gebaeude entwerfen (S 0.9.0, Weisung P12-48, Plan P12-26b Abschnitte 1 bis 5) ----
    public const string GebaeudeEntwerfen = "Gebäude entwerfen";
    public const string EntwurfFrage = "Ein neues Gebäude bauen oder einen eigenen Blueprint weiterbauen?";
    public const string EntwurfNeu = "Neues Gebäude";
    public const string EntwurfWeiter = "Weiterbauen";
    public const string EntwurfKeineEigenen = "Noch kein eigenes Gebäude als Blueprint gespeichert.";
    public const string EntwurfZurueck = "Zurück zur Stadt";
    public const string EntwurfZurueckFrage = "Das Gebäude ist noch nicht als Blueprint gespeichert. Trotzdem zurück zur Stadt? Was du gebaut hast, geht dann verloren.";
    public const string EntwurfVerwerfen = "Ja, verwerfen";
    public const string EntwurfTitelNeu = "Neues Gebäude";
    public const string EntwurfHinweis = "Teil links antippen, dann das Feld im Raster antippen. Ein Finger setzt oder wählt, zwei Finger bewegen die Kamera.";
    public const string EntwurfEbene = "Ebene";
    public const string EbeneDach = "5. Ebene (nur Dach)";
    public const string EntwurfTeile = "Bauteile";
    public const string EntwurfGruppeWaende = "Wände";
    public const string EntwurfGruppeEcken = "Ecken";
    public const string EntwurfGruppeTueren = "Türen";
    public const string EntwurfGruppeDaecher = "Dächer";
    public const string EntwurfGruppeDetails = "Fenster, Türen und Kleines";

    public const string EntwurfGruppeIndustrie = "Industrie (Halle)";

    public const string EntwurfGruppeAufsaetze = "Dachaufsätze";
    public const string EntwurfAuswahl = "Ausgewähltes Teil";
    public const string EntwurfNichtsGewaehlt = "Kein Teil gewählt. Tippe auf ein Teil im Gebäude.";
    public static string EntwurfGewaehlt(string name) => "Gewählt: " + name;
    public const string EntwurfNichtImRaster = "außerhalb des Bauplatzes";
    public const string EntwurfDrehen = "Drehen 90°";
    public const string EntwurfKopieren = "Kopieren";
    public const string EntwurfLoeschen = "Löschen";
    public const string EntwurfHoeher = "Ebene ▲";
    public const string EntwurfTiefer = "Ebene ▼";
    public const string EntwurfNord = "↑";
    public const string EntwurfSued = "↓";
    public const string EntwurfWest = "←";
    public const string EntwurfOst = "→";
    public const string EntwurfNachNord = "Ein Feld nach oben schieben";
    public const string EntwurfNachSued = "Ein Feld nach unten schieben";
    public const string EntwurfNachWest = "Ein Feld nach links schieben";
    public const string EntwurfNachOst = "Ein Feld nach rechts schieben";
    public const string EntwurfAlsEingang = "Als Eingang festlegen";
    public const string EntwurfIstEingang = "Das ist der Eingang.";
    public const string EntwurfGrenzen = "Grenzen dieses Gebäudes";
    public const string EntwurfPruefungen = "Prüfungen";
    public const string EntwurfAllesGut = "Alles in Ordnung.";
    public const string EntwurfNacht = "Nacht zeigen";
    public const string EntwurfSpeichern = "Als Blueprint speichern";
    public const string EntwurfGespeichert = "Gebäude als Blueprint gespeichert";
    public const string EntwurfGrundrissNeu = "Der Innenraum im Erdgeschoss wurde aus der Grundfläche neu vorgeschlagen.";
    public const string EntwurfRotSpeichern = "Mit roten Prüfungen lässt sich das Gebäude noch nicht speichern:";
    public const string EntwurfGanzZeigen = "Ganz zeigen";
    public const string EntwurfKameraDrehen = "Kamera drehen";

    public const string TippEntwurfWaende = "Wände mit Fenstern, Balkonen und Markisen: die Fassade zeigt nach außen.";
    public const string TippEntwurfEcken = "Ecken haben zwei Fassaden: mit „Drehen 90°“ an jede Ecke des Hauses anpassen.";
    public const string TippEntwurfTueren = "Wände mit Tür. Eine Tür im Erdgeschoss wird mit „Als Eingang festlegen“ der Eingang.";
    public const string TippEntwurfDaecher = "Dächer kommen auf die Ebene über den Wänden.";
    public const string TippEntwurfDetails = "Fensterrahmen, Haustüren und Klimageräte an eine Wand oder auf ein Flachdach setzen.";

    public const string TippEntwurfIndustrie = "Teile für eine Halle: feineres Raster (ein Drittel Feld), eine Ebene ist 1 hoch. Die Wand steht an der Kante zur Fassade, der Boden ist dabei. Ein Gebäude ist entweder Wohnhaus oder Halle.";

    public const string TippEntwurfAufsaetze = "Schornstein, Tank und Solarplatten auf ein Dach setzen, bei Wohnhaus und Halle.";
    public const string TippEntwurfEbene = "Wählt die Ebene, auf der du baust; die Ebenen darüber sind ausgeblendet.";
    public const string TippEntwurfDrehen = "Dreht das Teil um 90 Grad im Uhrzeigersinn (Taste R).";
    public const string TippEntwurfKopieren = "Legt eine Kopie ins nächste freie Feld daneben.";
    public const string TippEntwurfLoeschen = "Nimmt das Teil weg (Taste Entf).";
    public const string TippEntwurfEbeneWechseln = "Schiebt das Teil eine Ebene höher oder tiefer.";
    public const string TippEntwurfPfeile = "Schiebt das Teil ein Feld weiter.";
    public const string TippEntwurfEingang = "Diese Tür wird der Eingang: hier kommen Tür und Fußweg in der Stadt hin.";
    public const string TippEntwurfSpeichern = "Prüft das Gebäude und speichert es unter einem Namen als Blueprint.";
    public const string TippEntwurfZurueck = "Schließt den Editor und zeigt wieder die Stadt.";
    public const string TippEntwurfNacht = "Zeigt das Gebäude bei Nacht: die Fenster leuchten wie im Spiel.";

    /// <summary>Weisung P12-52 (Wunsch Nico): Schalter im Gebaeude-Editor, Vorgabe an, gemerkt.</summary>
    public const string EntwurfRaster = "Raster zeigen";

    public const string TippEntwurfRaster = "Blendet die Linien des Bauraster ein oder aus (Taste G), damit du das Gebäude ungestört ansehen kannst. Setzen und Wählen gehen auch ohne Raster.";

    public const string RasterFehler = "Die Einstellung „Raster zeigen“ konnte nicht gespeichert werden. Sie gilt bis zum Beenden.";
    public const string TippEntwurfKamera = "Dreht die Kamera um das Gebäude.";

    /// <summary>Zahl mit Tausenderpunkt wie im Deutschen (1.528), unabhaengig von der Sprache des Geraets.</summary>
    public static string Tsd(int n) => n.ToString("N0", System.Globalization.CultureInfo.GetCultureInfo("de-DE"));

    public static string EntwurfTitel(string name) => $"Gebäude entwerfen: {name}";

    public static string EntwurfStelle(int ebene, int x, int y) => $"{Entwurf.EbeneName(ebene)}, Feld {x + 1} · {y + 1}: ";

    public static string EntwurfTeilStelle(int ebene, int x, int y, string seite) => $"{Entwurf.EbeneName(ebene)}, Feld {x + 1} · {y + 1}, Fassade {seite}";

    public static string EntwurfGrenzText(int dreiecke) => $"{Tsd(dreiecke)} von {Tsd(Lernplattform.Core.Stadtbau.Bauteile.GrenzeDreiecke)} Dreiecken. Im Spiel ein Haus wie jedes andere, kein Zeichenaufruf je Teil.";

    public static string SeiteName(Lernplattform.Core.Stadtbau.Bauteile.Seiten s) => s switch
    {
        Lernplattform.Core.Stadtbau.Bauteile.Seiten.Nord => "oben (Norden)",
        Lernplattform.Core.Stadtbau.Bauteile.Seiten.Ost => "rechts (Osten)",
        Lernplattform.Core.Stadtbau.Bauteile.Seiten.Sued => "unten (Süden)",
        Lernplattform.Core.Stadtbau.Bauteile.Seiten.West => "links (Westen)",
        Lernplattform.Core.Stadtbau.Bauteile.Seiten.Keine => "keine",
        _ => string.Join(" und ", Lernplattform.Core.Stadtbau.Bauteile.Alle.Where(a => (s & a) != 0).Select(SeiteName)),
    };

    // Pruefungen im Editor (Plan Abschnitt 4)
    public const string EntwurfLeer = "Im Erdgeschoss steht noch kein Teil.";

    public const string EntwurfGemischt = "Wohnhaus-Teile und Hallen-Teile sind gemischt.";

    public const string EntwurfGemischtTipp = "Ein Gebäude ist entweder ein Wohnhaus oder eine Halle. Nimm die Teile der anderen Art wieder weg (Dachaufsätze passen zu beiden).";
    public const string EntwurfLeerTipp = "Eine Wand im Erdgeschoss setzen.";
    public const string EntwurfDoppelt = "Hier stehen zwei Teile im selben Feld.";
    public const string EntwurfDoppeltTipp = "Eines der beiden Teile löschen oder verschieben.";
    public const string EntwurfInDerLuft = "Das Teil hängt in der Luft.";
    public const string EntwurfInDerLuftTipp = "Unter einer Wand muss auf der Ebene darunter eine Wand stehen.";
    public const string EntwurfDetailTipp = "Fensterrahmen und Haustüren brauchen eine Wand im selben Feld, Klimageräte auf dem Dach ein Dach.";
    public const string EntwurfDachOhneWand = "Unter dem Dach steht keine Wand.";
    public const string EntwurfDachOhneWandTipp = "Ein Dach kommt auf die Ebene über einer Wand.";
    public const string EntwurfZuHoch = "Wände gehen höchstens bis zum 4. OG.";
    public const string EntwurfZuHochTipp = "Auf der 5. Ebene stehen nur Dächer.";
    public const string EntwurfKeinEingang = "Das Gebäude hat noch keinen Eingang.";
    public const string EntwurfKeinEingangTipp = "Eine Tür im Erdgeschoss wählen und „Als Eingang festlegen“ antippen.";
    public const string EntwurfMehrEingaenge = "Das Gebäude hat mehr als einen Eingang.";
    public const string EntwurfMehrEingaengeTipp = "Ein Gebäude hat genau einen Eingang; eine Tür neu als Eingang festlegen.";
    public const string EntwurfEingangOhneTuer = "Am Eingang ist keine Tür.";
    public const string EntwurfEingangOhneTuerTipp = "Eine Tür an diese Stelle setzen oder eine andere Tür als Eingang festlegen.";
    public const string EntwurfVorEingangBelegt = "Vor dem Eingang steht ein Teil.";
    public const string EntwurfVorEingangBelegtTipp = "Das Feld vor der Tür muss frei bleiben, dort beginnt der Fußweg.";
    public const string EntwurfZuVieleDreieckeTipp = "Weniger oder einfachere Teile verwenden (eine glatte Wand hat weniger Dreiecke als eine mit Fenstern).";
    public const string EntwurfZerfaellt = "Die Grundfläche zerfällt in zwei Teile.";
    public const string EntwurfZerfaelltTipp = "Alle Felder im Erdgeschoss müssen über eine Seite zusammenhängen.";
    public const string EntwurfUnbekanntTipp = "Das Teil gibt es in dieser Werkzeug-Version nicht; bitte löschen.";
    public const string EntwurfObenOffenTipp = "Auf die Ebene darüber ein Dach oder eine weitere Wand setzen.";
    public const string EntwurfFensterZuNachbar = "Ein Fenster zeigt in ein Nachbarteil.";
    public const string EntwurfFensterZuNachbarTipp = "Das Teil drehen, bis das Fenster nach außen zeigt, oder eine Wand ohne Fenster nehmen.";

    public static string EntwurfZuVieleDreiecke(int n) => $"Das Gebäude hat {Tsd(n)} Dreiecke, erlaubt sind höchstens {Tsd(Lernplattform.Core.Stadtbau.Bauteile.GrenzeDreiecke)}.";

    public static string EntwurfUnbekannt(string name) => $"Unbekanntes Teil „{name}“.";

    public static string EntwurfObenOffen(int n) => n == 1 ? "Ein Feld ist oben offen (kein Dach)." : $"{n} Felder sind oben offen (kein Dach).";

    // in der Stadt (bis zum Einbau W4b)
    public const string EigenesGebaeudeTipp = "Das Spiel zeigt selbst gebaute Gebäude erst, wenn CC deine Stadt einbaut. Speichern und Senden gehen schon, nichts geht verloren.";

    public static string EigenesGebaeudeNochNicht(string name) => $"Selbst gebautes Gebäude „{name}“: kommt mit dem Einbau ins Spiel.";

    // Welle Z (Weisung P12-71): Ziehen von Punkt zu Punkt und Fusswege
    public const string StrasseZiehen = "Straße ziehen";
    public const string StrasseZiehenTipp = "Anfang antippen, dann das Ende: das Werkzeug verbindet beide mit Geraden und Bögen und rastet an Straßenenden ein.";
    public const string FusswegZiehen = "Fußweg ziehen";
    public const string FusswegZiehenTipp = "Ein Weg nur zum Gehen (ohne Autos): Anfang antippen, dann das Ende; er rastet an Gehwegkanten und anderen Fußwegen ein.";
    public const string FlussZiehen = "Fluss ziehen";
    public const string FlussZiehenTipp = "Anfang antippen, dann das Ende: der Fluss biegt mit runden Ecken und rastet an Flussenden und am Kartenrand ein.";
    public const string Fussweg = "Fußweg";
    public const string Gezogen = "gezogen";
    public const string ZiehenAnfang = "Anfang antippen (oder mit dem Finger vom Anfang zum Ende ziehen). Abbrechen: Escape, Rechtsklick oder „Setzen beenden“.";
    public const string ZiehenEnde = "Ende antippen. Abbrechen: Escape, Rechtsklick oder „Setzen beenden“.";
    public const string ZiehenAbgebrochen = "Anfang verworfen, neuen Anfang antippen.";
    public const string ZiehenZuKurz = "Anfang und Ende liegen zu nah beieinander.";
    public const string ZiehenHinten = "Das Ende liegt hinter dem Anfang: so eng kann der Bogen nicht drehen.";
    public const string ZiehenZuEng = "Keine Verbindung mit den erlaubten Radien: zu eng. Das Ende weiter weg oder anders ansetzen.";
    public const string ZiehenAusserhalb = "Die Verbindung läge nicht ganz auf der Karte.";

    /// <summary>Welle A 0.70.0 (Weisung P12-218 Punkt 3): eine Weiche geht nur am geraden Gleis.</summary>
    public const string WeicheNurGerade = "Eine Weiche geht nur an einem geraden Stück des Gleises.";
    public const string FusswegDrehenNicht = "Einen Fußweg zieht man neu, statt ihn zu drehen.";

    // Welle S 0.26.0 (Weisung P12-115): Zebrastreifen und Laternen automatisch
    public const string Zebrastreifen = "Zebrastreifen";
    public const string ZebrastreifenTipp = "Auf eine gerade Straße mit Gehweg antippen: der Zebrastreifen legt sich quer über die Fahrbahn. Nur hier geht die Figur über eine Straße mit Gehweg; Autos halten davor.";
    public const string ZebraDrehenNicht = "Ein Zebrastreifen liegt immer quer zur Straße; schieben geht nur längs der Straße.";
    public const string ZebraKeineStrasse = "Hier ist keine gerade Straße: den Zebrastreifen auf ein gerades Stück Straße setzen.";

    // Welle S 0.35.0 (Weisung P12-166): Ampeln
    public const string Ampel = "Ampel";
    public const string AmpelTipp = "Auf eine Kreuzung oder Einmündung antippen: die Ampel stellt an jeder Straße einen Mast auf, mit Haltelinie und Furt. Autos halten bei Rot, die Figur geht über die Furt. Am Kreisverkehr gibt es keine Ampel.";
    public const string AmpelDrehenNicht = "Eine Ampel richtet sich selbst nach den Straßen der Kreuzung aus; schieben setzt sie an eine andere Kreuzung.";
    public const string AmpelKeineKreuzung = "Hier ist keine freie Kreuzung: die Ampel auf eine Kreuzung oder Einmündung setzen (nicht am Kreisverkehr, höchstens eine Ampel je Kreuzung).";

    // Welle S 0.36.0 (Weisung P12-171): Bushaltestellen und Parkplaetze
    public const string Haltestelle = "Haltestelle";
    public const string HaltestelleTipp = "Neben eine gerade Straße mit Gehweg antippen, auf der Seite der Haltestelle: Wartehäuschen, Schild und gelbe Linie stellen sich selbst auf. Der Bus fährt von allein alle Haltestellen an, mit der Haltestelle rechts.";
    public const string Parkplatz = "Parkplatz";
    public const string ParkplatzTipp = "Neben eine gerade Straße mit Gehweg antippen, auf der Seite des Parkplatzes: die Fläche liegt hinter dem Gehweg, die Einfahrt führt über den Gehweg. Plätze und Reihen rechts unter „Ausgewähltes Stück“.";
    public const string HaltDrehenNicht = "Haltestelle und Parkplatz richten sich selbst nach der Straße aus; schieben geht nur längs der Straße.";
    public const string HaltKeineStrasse = "Hier ist keine gerade Straße mit Gehweg: Haltestelle und Parkplatz neben ein gerades Stück Straße mit Gehweg setzen.";
    public const string ParkplatzPlaetze = "Plätze";
    public const string ParkplatzReihen = "Reihen";
    public const string ParkplatzEineReihe = "Eine Reihe (längs der Straße)";
    public const string ParkplatzZweiReihen = "Zwei Reihen (quer, mit Gasse in der Mitte)";
    public static string ParkplatzPlaetzeText(int plaetze, int reihen) => plaetze + " Plätze, " + (reihen == 1 ? "eine Reihe" : reihen + " Reihen");
    public const string LaternenVerteilen = "Laternen neu verteilen";
    public const string LaternenVerteilenTipp = "Stellt an allen Straßen Laternen neu auf, im Abstand 3,5, abwechselnd links und rechts. Alle Laternen an Straßen werden dabei ersetzt, auch selbst gesetzte; Laternen fern jeder Straße (etwa im Park) bleiben stehen.";
    public const string LaternenVerteilenTitel = "Laternen neu verteilen?";

    /// <summary>Sammelliste 296: Rueckfrage vor „Laternen neu verteilen“ (Vorgabe Abbrechen).</summary>
    public static string LaternenVerteilenFrage(int verschwinden, int neu) =>
        $"Alle Laternen an Straßen werden neu verteilt, auch selbst gesetzte. Dabei verschwinden {verschwinden} Laternen von ihrer Stelle und {neu} kommen neu dazu. Laternen fern jeder Straße bleiben stehen. Du kannst es mit „Rückgängig“ zurücknehmen.";
    public const string LaternenVerteilenJa = "Neu verteilen";
    public static string LaternenVerteilt(int dazu, int weg) => $"Laternen neu verteilt: {dazu} aufgestellt, {weg} an Straßen entfernt.";

    // Welle S 0.27.0 (Weisung P12-118): Massband, Ebenen ein/aus, Notizen (nur Werkzeug)
    public const string Massband = "Maßband";
    public const string MassbandTipp = "Länge messen: auf den Anfang tippen, dann auf das Ende. Rastet an Ecken und Mitten der Stücke ein (sonst am Raster). Nur zum Ansehen, ändert nichts. Taste L.";
    public const string MassbandAnfang = "Maßband: auf den Anfang tippen.";
    public const string MassbandEnde = "Maßband: auf das Ende tippen.";
    public const string MassbandAus = "Maßband aus.";
    public static string MassbandLaenge(string zahl) => zahl + " Felder";
    public static string MassbandErgebnis(string laenge) => "Gemessen: " + laenge + ". Nächster Tipp misst neu.";
    public const string MassbandName = "Maßband, gemessene Länge";
    public const string MassbandErklaerung = "Tipp Anfang, Tipp Ende. Rastet an Ecken und Mitten ein. Bleibt stehen bis Esc oder „Maßband wegnehmen“. Gleich in der 3D-Ansicht. Nur Anzeige, kein Schritt.";
    public const string MassbandWeg = "Maßband wegnehmen";
    public const string MassbandWegTipp = "Beendet das Messen; Tippen wählt wieder Stücke.";
    public const string Waehlen = "Wählen";
    public const string WaehlenTipp = "Stücke antippen und bearbeiten (beendet Maßband und Setzen).";

    public const string EbenenKnopf = "Ebenen ▾";
    public const string EbenenTipp = "Teile der Draufsicht aus- und einblenden (nur hier, die 3D-Ansicht und das Spiel bleiben gleich). Ausgeblendetes lässt sich nicht anwählen.";
    public const string EbenenTitel = "Ebenen der Draufsicht";
    public static string EbenenAusHinweis(int n) => n == 1 ? "1 Ebene aus" : n + " Ebenen aus";
    public const string EbenenAlleAn = "Alle einblenden";
    public const string EbenenAlleAnTipp = "Blendet alle Ebenen wieder ein.";
    public const string EbeneGruen = "Bäume und Grün";
    public const string EbeneLaternen = "Laternen";
    public const string EbeneKatalog = "Katalog-Stücke";
    public const string EbeneBeschriftungen = "Beschriftungen";
    public const string EbeneWasser = "Wasser";
    public const string EbeneWege = "Wege";
    public const string EbeneNotizen = "Notizen";
    public const string EbeneGelaende = "Gelände (Höhenlinien)";
    public const string EbeneFunde = "Funde";
    public const string EbeneAufgaben = "Zahl der Aufgaben";
    public static string EbeneTipp(string name) => "„" + name + "“ in der Draufsicht zeigen oder ausblenden.";
    public static string EbeneWiederAn(string name) => "Ebene „" + name + "“ wieder eingeblendet.";
    public const string EbenenSpeichernFehler = "Die Ebenen konnten nicht gemerkt werden (einstellungen.json ist nicht lesbar). Sie gelten bis zum Beenden.";

    // ---- Gelaende (S 0.42.0, Weisung P12-192) ----
    public const string Huegel = "Hügel";
    public const string HuegelSetzen = "Hügel setzen";
    public const string HuegelTipp = "Einen Hügel auf die Wiese setzen (rund oder länglich, bis 1,5 hoch). Um jeden Hügel bleibt ein Rand von 1,5 frei: nicht an Häuser, Straßen, Wege, Gleis, Wasser oder Plätze.";
    public const string HuegelRund = "rund";
    public const string HuegelLaenglich = "länglich";
    public const string HuegelRadius = "Radius";
    public const string HuegelHoehe = "Höhe";
    public const string HuegelLaenge = "Länge";
    public const string HuegelForm = "Form";
    /// <summary>S 0.52.0 (Sammelliste 336): Huegel gesetzt, aber ganz unter dem uebrigen Gelaende (nie stumm).</summary>
    public const string HuegelVerdeckt = "Hügel gesetzt, aber man sieht ihn nicht: das Gelände ist hier schon so hoch (gemalt oder ein größerer Hügel). Senke das Gelände mit dem Pinsel „Senken“ oder mach den Hügel unter „Ausgewähltes Stück“ höher.";
    public const string HuegelRundDrehenNicht = "Ein runder Hügel sieht von allen Seiten gleich aus. Drehen geht nur bei einem länglichen Hügel.";
    public const string HuegelGeaendert = "Hügel geändert";
    public const string HuegelWerteTipp = "Jede Änderung ist ein Schritt (Rückgängig geht). Radius 1 bis 3, Höhe 0,2 bis 1,5, länglich bis 6 lang.";
    public const string HuegelDrehenRund = "Ein runder Hügel sieht von allen Seiten gleich aus.";
    public const string Pinsel = "Gelände malen";
    public const string PinselTipp = "Mit dem Pinsel Gelände heben, senken oder glätten (Raster 0,5, bis 1,5 hoch). Gemalt wird nur auf der Wiese, um Häuser, Straßen, Wege und Wasser bleibt ein Rand von 1,5 frei. Jeder Zug ist ein Schritt. Geht in „Stadt von oben“ und in 3D (linke Maustaste oder ein Finger malt, rechte Maustaste oder zwei Finger bewegen die Ansicht).";
    public const string PinselHeben = "Heben";
    public const string PinselSenken = "Senken";
    public const string PinselGlaetten = "Glätten";
    public const string PinselGroesse = "Größe";

    /// <summary>Welle E4 Nachtrag (Nico 14.11.2026): drei voreingestellte Stärken des Pinsels.</summary>
    public const string PinselStaerkeTitel = "Stärke";

    /// <summary>Name einer Stärke (0 schwach, 1 mittel, 2 stark) mit der Höhe je Zug in der Mitte.</summary>
    public static string PinselStaerkeName(int stufe, float wert) =>
        (stufe switch { 0 => "Schwach", 1 => "Mittel", _ => "Stark" }) + " " + wert.ToString("0.0#", System.Globalization.CultureInfo.GetCultureInfo("de-DE"));

    public const string PinselStaerkeTipp = "So viel hebt oder senkt ein Zug in der Mitte des Pinsels (am Rand weniger). Glätten wirkt immer gleich.";
    public const string PinselZug = "Gelände gemalt";
    public const string PinselHinweis = "Über die Wiese ziehen: jeder Zug ist ein Schritt. Escape oder Rechtsklick beendet den Pinsel.";
    public const string PinselAus = "Pinsel beendet.";
    public const string PinselNichts = "Der Zug hat nichts geändert (schon ganz oben, ganz unten oder flach; Häuser, Straßen, Wege, Plätze und Wasser bleiben samt Rand 1,5 frei).";
    public const string PinselNurDraufsicht = "Der Pinsel malt nur in „Stadt von oben“.";
    public static string HoehenlinieText(double hoehe) => hoehe.ToString("0.##", De);

    public const string Notiz = "Notiz";
    public const string NotizSetzen = "Notiz setzen";
    public const string NotizTipp = "Eine Notiz auf die Karte kleben, nur zum Planen. Sie steht nur im Projekt, nie in der Stadt-Datei und nie im Spiel. Taste N.";
    public const string NotizNeu = "Neue Notiz";
    public const string NotizFeld = "Text der Notiz";
    public const string NotizUebernehmen = "Text übernehmen";
    public const string NotizUebernehmenTipp = "Übernimmt den Text der Notiz (ein Schritt, Rückgängig geht).";
    public const string NotizGeaendert = "Notiz geändert";
    public const string NotizLeer = "Die Notiz braucht einen Text.";
    public static readonly string NotizZuLang = "Die Notiz ist zu lang (höchstens " + AussenBearbeitung.NotizHoechstens + " Zeichen).";
    public const string NotizNurDraufsicht = "Notizen gibt es nur in „Stadt von oben“.";
    public const string NotizNurImProjekt = "Nur im Projekt: nie in der Stadt-Datei, nie im Spiel.";
    public const string LaterneAutomatischZusatz = "(automatisch)";

    public static string ZiehenRichtung(double grad) => string.Create(CultureInfo.GetCultureInfo("de-DE"),
        $"Die beiden Enden passen nicht zu Bögen in Schritten von 7,5 Grad (es fehlen {grad:0.#} Grad). Ein Ende auf ein Vielfaches von 7,5 Grad drehen.");

    // Welle K2 (Weisung P12-72): Bahn setzen und ziehen
    public const string Bahn = "Bahn";
    public const string BahnGruppe = "Bahn";
    public const string BahnTipp = "Setzt ein gerades Gleis (drei Eckpunkte). Ziehe den mittleren Punkt zur Seite für einen Bogen; wo eine Straße es quert, baut das Spiel einen Bahnübergang.";
    public const string TippBahn = "Gleise für den Zug. Bögen mit Radius 3 oder 4,5; Weichen gibt es nicht, zwei Gleise dürfen sich nicht kreuzen. Ein Bahnübergang geht nur, wo eine gerade Straße ein gerades Stück quert.";
    public const string BahnZiehen = "Bahn ziehen";
    public const string BahnZiehenTipp = "Anfang antippen, dann das Ende: das Gleis biegt mit Radius 4,5 oder 3 und rastet an Gleisenden und am Kartenrand ein.";
    public const string BahnRadiusTipp = "So eng biegt das Gleis an diesem Eckpunkt: 3 ist das engste, 4,5 ist weit.";

    public static string ZiehenGesetzt(string art, int stuecke) => stuecke <= 1 ? art + " gezogen" : $"{art} gezogen ({stuecke} Stücke)";

    // Welle W5 (Weisung P12-73, Plan P12-23b): Etagen, Treppe und Fahrstuhl
    public const string Etagen = "Etagen";
    public const string TippEtagen = "Die Etagen dieses Hauses. Antippen zeigt ihren Grundriss. Treppe und Fahrstuhl findest du im Katalog unter „Treppe und Fahrstuhl“.";
    public const string EtageHinzufuegen = "Etage hinzufügen";
    public const string EtageHinzufuegenTipp = "Legt oben eine neue Etage an. Vorschlag: die Außenwände und der Flur des Erdgeschosses, ohne Einrichtung.";
    public const string EtageHoechstens = "Mehr als vier Etagen über dem Erdgeschoss gehen nicht. Das Haus hat schon das Erdgeschoss und vier Obergeschosse.";
    public const string EtageUmbenennen = "Umbenennen";
    public const string EtageUmbenennenTipp = "Gibt der gezeigten Etage einen eigenen Namen (leer = „1. Obergeschoss“ usw.).";
    public const string EtageName = "Name der Etage";
    public const string EtageLoeschen = "Etage löschen";
    public const string EtageLoeschenTipp = "Löscht die gezeigte Etage. Das geht nur, wenn keine Treppe und kein Fahrstuhl dort steht.";
    public const string EtageLoeschenNicht = "Auf dieser Etage steht noch eine Treppe oder ein Fahrstuhl. Erst diese Stücke löschen, dann die Etage.";
    public const string EtageLoeschenTitel = "Etage löschen";
    public static string EtageLoeschenFrage(string name) => $"„{name}“ mit ihrer ganzen Einrichtung löschen?";
    public const string EgNichtLoeschen = "Das Erdgeschoss lässt sich nicht löschen.";
    public static string EtageAngelegt(string name) => name + " angelegt";
    public static string EtageGezeigt(string name) => name + " gezeigt";
    public const string Ziel = "Ziel";
    public const string ZielTipp = "Wohin führt dieses Stück? Das Werkzeug setzt das Gegenstück an dieselbe Stelle auf der gewählten Etage.";
    public const string ZielKeins = "noch nirgends hin";
    public const string ZielTreppeNurNachbar = "Eine Treppe führt nur eine Etage hoch oder runter. Lege zuerst mit „Etage hinzufügen“ eine Etage an.";
    public const string FahrstuhlZiele = "Hält auf";
    public const string FahrstuhlZieleTipp = "Haken setzen: auf dieser Etage hält der Fahrstuhl (das Werkzeug setzt dort einen Fahrstuhl an dieselbe Stelle).";
    public const string BlickDrehen = "Blick drehen";
    public const string BlickDrehenTipp = "Dreht die Blickrichtung der Figur bei der Ankunft um eine Vierteldrehung.";

    // S 0.19.0 (Weisung P12-80, Plan P12-51): Etagen aus dem Entwurf
    public static string EtageFehltImInnenraum(string ebene) => $"Die Ebene {ebene} hat im Entwurf Wände, aber keine Etage: noch nicht begehbar.";
    public static string EtageRagtHinaus(string etage, string ebene) => $"Das {etage} ragt über die Grundfläche der Ebene {ebene} im Entwurf hinaus.";
    public const string EtageRagtHinausTipp = "Eine Etage liegt ganz in den Wänden ihrer Ebene. „Vorschlag neu“ passt die Etagen an den Entwurf an, oder Breite und Tiefe verkleinern.";
    public static string EtagePasstNichtMehr(string etage, string ebene) => $"Das {etage} passt nicht mehr zur Ebene {ebene} im Entwurf (kleiner als ihre Grundfläche).";
    public const string EtagenVorschlagNeuTipp = "„Vorschlag neu“ legt die Etagen mit Treppenhaus neu aus dem Entwurf an. Die Einrichtung der Obergeschosse geht dabei verloren, das Erdgeschoss bleibt.";
    public const string EtagenVorschlagNeu = "Vorschlag neu";
    public const string EntwurfVorschlagNeuTipp = "Beim Speichern werden die Obergeschosse und das Treppenhaus neu aus dem Entwurf angelegt. Ihre Einrichtung geht dabei verloren, das Erdgeschoss bleibt.";
    public const string EtagenVorschlagNeuKnopfTipp = "Legt die Obergeschosse und das Treppenhaus neu aus dem Entwurf an. Rückgängig holt die alten Etagen zurück.";
    public const string EtagenVorschlagNeuTitel = "Etagen neu vorschlagen";
    public const string EtagenVorschlagNeuFrage = "Die Obergeschosse mit ihrer Einrichtung und das Treppenhaus werden neu aus dem Entwurf angelegt. Das Erdgeschoss bleibt. Weiter?";
    public static string EtagenVorschlagGemacht(int anzahl) => anzahl == 0 ? "Keine Etagen: der Entwurf hat keine Wände über dem Erdgeschoss." : anzahl == 1 ? "1 Etage mit Treppe neu vorgeschlagen" : $"{anzahl} Etagen mit Treppenhaus neu vorgeschlagen";
    public static string EntwurfEtagenAngelegt(int anzahl) => anzahl == 1 ? "Das 1. Obergeschoss wurde mit einer Treppe angelegt." : $"{anzahl} Obergeschosse wurden mit Treppenhaus angelegt.";
    public const string AnkunftHinweis = "Der Pfeil vor dem Stück ist die Ankunft: dort steht die Figur nach dem Wechsel und schaut in Pfeilrichtung. Ziehe ihn, um ihn zu verschieben.";
    public const string AnkunftVerschoben = "Ankunft verschoben";
    public const string ZielGesetzt = "Ziel gesetzt";

    // Welle Q (Weisung P12-76, Kurzplan Meldung P12-42): neue Ordnung der Knoepfe
    public const string MenueProjekt = "Projekt";
    public const string MenueEinstellungen = "Einstellungen";
    public const string Tastenkuerzel = "Tastenkürzel anzeigen";
    public const string TastenTitel = "Tastenkürzel";
    public const string Schliessen = "Schließen";
    public const string SpeicherStand = "gespeichert ✓";
    public const string NichtGespeichert = "nicht gespeichert";
    public static string ProjektTitel(string name) => "Projekt „" + name + "“";
    public const string GruppeStrassen = "Straßen und Wege";
    public const string GruppeNatur = "Natur und Licht";
    public const string GruppeGebaeude = "Gebäude";
    public const string TippGruppeStrassen = "Straßen, Kurven, Kreisverkehr, Fußwege und die Bahn; Straßen, Fußwege und Gleise lassen sich auch von Punkt zu Punkt ziehen.";
    public const string TippGruppeNatur = "Bäume, Parks, Beete und Laternen.";
    public const string TippGruppeGebaeude = "Gebäude ohne Innenraum und deine gespeicherten Blueprints.";
    public const string StueckSuchen = "Stück suchen";
    public const string StueckSuchenPlatzhalter = "Stück suchen …";
    public const string StueckSuchenTipp = "Zeigt nur die Knöpfe, deren Name den Text enthält, zum Beispiel „Kurve“; ein leeres Feld zeigt wieder alle Gruppen.";
    public const string SucheKeinTreffer = "Nichts gefunden. Im vollen Katalog gibt es noch viel mehr Stücke.";
    public const string Pruefen = "Prüfen";
    public const string PruefenGruen = "Prüfen – alles in Ordnung";
    public static string PruefenRot(int n) => "Prüfen – " + n.ToString(System.Globalization.CultureInfo.InvariantCulture) + " rot";

    // ---- S 0.49.0 (Weisung P12-231 Antwort 2c, Sammelliste 328): zwei Fundlisten in jeder Ansicht ----
    public const string FundeStadt = "Stadt";
    public const string FundeInnen = "Innenräume";
    public static string FundeStadtTitel(int rot) => rot > 0 ? "Stadt – " + rot.ToString(System.Globalization.CultureInfo.InvariantCulture) + " rot" : "Stadt – alles in Ordnung";
    public static string FundeInnenTitel(int rot) => rot > 0 ? "Innenräume – " + rot.ToString(System.Globalization.CultureInfo.InvariantCulture) + " rot" : "Innenräume – alles in Ordnung";

    /// <summary>
    /// Patch S 0.49.1 (Sammelliste 332): Kopf „Innenräume“, wenn darunter auch rote Funde des offenen, unveraenderten Raums
    /// stehen (<paramref name="unveraendert"/>; sie sperren nicht). Ohne solche Funde wie <see cref="FundeInnenTitel(int)"/>.
    /// </summary>
    public static string FundeInnenTitel(int rot, int unveraendert)
    {
        var inv = System.Globalization.CultureInfo.InvariantCulture;
        return unveraendert <= 0 ? FundeInnenTitel(rot)
            : rot > 0 ? "Innenräume – " + rot.ToString(inv) + " rot, dazu " + unveraendert.ToString(inv) + " rot unverändert"
            : "Innenräume – " + unveraendert.ToString(inv) + " rot (unverändert, sperren nicht)";
    }
    public const string FundeStadtTipp = "Alle roten Funde der Stadt draußen, der Quests und der Grenzen. Sie sperren Speichern und Senden.";
    public const string FundeInnenTipp = "Alle roten Funde aller Innenräume und Etagen, auch der Innenräume eigener Gebäude. Sie sperren Speichern und Senden.";
    public const string FundeStadtKeine = "Draußen ist nichts rot.";
    public const string FundeInnenKeine = "In keinem Innenraum ist etwas rot.";
    public const string FundeOffenerRaum = "offen";
    public const string FundeUnveraendert = "Dieser Raum ist unverändert und sperrt das Senden nicht.";
    public static string FundeOrtKopf(string name, int rot) => name + " (" + rot.ToString(System.Globalization.CultureInfo.InvariantCulture) + " rot)";
    public const string Vorschau = "Vorschau";
    public const string InnenraeumeOeffnen = "Innenräume öffnen";
    public const string Hilfe3D = "So bedienst du die 3D-Ansicht";
    public const string KameraKarte = "Ansicht";
    public const string GrenzenKurz = "Grenzen (Nacht, Winter, Weihnachten)";

    public const string Hilfe3DKnopf = "Hilfe zur 3D-Ansicht";
    public const string Hilfe3DTipp = "Erklärt, wie du in der 3D-Ansicht baust und die Kamera bewegst.";
    public const string ReiterName = "Ansicht wählen";
    public const string TastenTablet = "Am Tablet gibt es keine Tasten: Dort zeigt ein langer Druck auf einen Knopf, was er tut, und zwei Finger bewegen die Ansicht.";
    public const string Version = "Version";

    /// <summary>Welle G1 (Weisung P12-183, Sammelliste 288): Version immer sichtbar in der Titelzeile, z. B. „S 0.39.0“.</summary>
    public static string VersionKopf => Werkzeug.Anzeige;

    /// <summary>Vorlesename der Versionsanzeige, z. B. „Version S 0.39.0“.</summary>
    public static string VersionKopfName => Version + " " + Werkzeug.Anzeige;

    /// <summary>Tipps der Kopfleiste fuer die Knoepfe, die Welle Q dazubringt (die anderen stehen in <see cref="KopfTipps"/>).</summary>
    public const string TippMenueProjekt = "Neues Projekt, Projekt öffnen und speichern, die Stadt-Datei für das Spiel speichern oder an CC senden.";
    public const string TippMenueEinstellungen = "Helle oder dunkle Farben, Vollbild, nach Updates suchen, Tastenkürzel und die Version.";
    public const string TippTastenkuerzel = "Zeigt alle Tasten, mit denen du schneller arbeitest, am PC auch mit der Taste F1 oder dem Fragezeichen.";

    /// <summary>
    /// Welle Q: alle Tastenkuerzel des Werkzeugs (Fenster „Tastenkürzel“). Spalte 3 nennt die Tasten des Programms
    /// (Avalonia-Namen), damit ein Test pruefen kann, dass jede abgefragte Taste hier steht.
    /// </summary>
    // ---- Aussehen eines Orts tauschen (Welle S 0.21.0, Weisungen P12-87/P12-88, Kurzplan Meldung P12-56) ----
    /// <summary>Weisung P12-89: Feld „Name des Orts“ bei einem gewaehlten Ort.</summary>
    public const string OrtNameFeld = "Name des Orts";

    public const string OrtNameUebernehmen = "Namen übernehmen";

    public const string OrtNameTipp = "Neuen Namen eingeben und „Namen übernehmen“ antippen. Die Kennung, der Kunde, die Aufgaben und der Innenraum bleiben gleich; Rückgängig geht.";

    public const string OrtUmbenannt = "Ort umbenannt";

    public const string OrtNichtGefunden = "Diesen Ort gibt es in der Stadt nicht.";

    public const string AussehenTauschen = "Aussehen tauschen";
    public const string AussehenTauschenTipp = "Dem Ort ein anderes Haus geben. Name, Aufgaben, Innenraum und Spielstände bleiben.";
    public const string AussehenHinweis = "Vorlage antippen: das neue Haus erscheint als Schatten an der Stelle des Orts. „Übernehmen“ tauscht es (ein Schritt, Rückgängig geht).";
    public const string AussehenUebernehmen = "Übernehmen";
    public const string AussehenSchliessen = "Liste schließen";
    public const string AussehenGetauscht = "Aussehen getauscht";
    public const string AussehenAltZurueck = "Altes Aussehen zurück";
    public const string AussehenAltZurueckTipp = "Das Haus aus der Ausgangsstadt kommt wieder, mit seinem Bahnsteig.";
    public const string AussehenKeineVorlage = "Keine Vorlage mit Tür. Speichere ein Haus mit „Als Blueprint speichern“ oder baue eines unter „Gebäude entwerfen“.";
    public const string AussehenAusDerStadt = "aus der Stadt";
    public const string AussehenZuhauseNicht = "Das Zuhause lässt sich noch nicht tauschen: jede Wohnungsart braucht ein eigenes Haus.";
    public const string AussehenOhneTuer = "Diese Vorlage hat keine Tür. Ein Ort braucht eine Tür.";
    public const string AussehenKeinOrt = "Das ist kein Ort mit Rolle.";
    public const string AussehenPasst = "Passt.";
    public const string AussehenInnenBleibt = "Der Innenraum des Orts bleibt. Innenraum und Etagen der Vorlage werden hier nicht benutzt.";
    public const string AussehenBahnsteigBleibt = "Der Bahnsteig bleibt als eigenes Stück am Gleis stehen. Du kannst ihn löschen.";
    public const string AussehenZustandWeg = "Das alte Haus hatte Teile, die im Spiel wechseln (z. B. Gerüst oder Licht). Das neue sieht immer gleich aus.";

    public static string AussehenSchonDa(string name) =>
        "„" + name + "“ steht noch als eigenes Gebäude in der Stadt. Lösche es zuerst, dann geht das Tauschen.";

    public const string AussehenPruefungLaeuft = "Prüfung läuft …";
    public const string AussehenVorlagen = "Vorlagen";

    public static string AussehenNeuRot(string fund) => "Danach rot: " + fund;

    public static string AussehenVorlageName(string name, bool ausDerStadt) => ausDerStadt ? name + " (" + AussehenAusDerStadt + ")" : name;

    public static readonly IReadOnlyList<(string Taste, string Wirkung, string[] Tasten)> TastenListe =
    [
        ("Strg+Z / Strg+Y", "Rückgängig / Wiederholen", ["Z", "Y"]),
        ("Strg+S", "Projekt speichern", ["S"]),
        ("Strg+D", "Ausgewähltes Stück oder alle gewählten kopieren", ["D"]),
        ("Strg+C / Strg+V", "In die Zwischenablage für andere Projekte legen / Einfügen (danach auf die Karte tippen)", ["C", "V"]),
        ("Entf / Rücktaste", "Ausgewähltes Stück oder alle gewählten löschen (im Fenster „Projekt öffnen“ mit Entf: das Projekt mit dem Fokus)", ["Delete", "Back"]),
        ("R / Umschalt+R", "Drehen (auch beim Setzen), Umschalt dreht andersherum", ["R"]),
        ("M", "Kurve spiegeln", ["M"]),
        ("L", "Maßband an oder aus (Länge messen)", ["L"]),
        ("N", "Notiz setzen (Stadt von oben)", ["N"]),
        ("E", "Einrasten an oder aus", ["E"]),
        ("U", "Mehrere wählen an oder aus (Stadt von oben und 3D)", ["U"]),
        ("Strg+A", "Alle Stücke der Stadt wählen", ["A"]),
        ("Umschalt+Klick", "Stück zur Auswahl dazunehmen oder herausnehmen", []),
        ("Esc", "Setzen beenden, Auswahl aufheben, Maßband wegnehmen, Reihe abbrechen, „Platz wählen“ eines Questgebers abbrechen, Einfügen abbrechen", ["Escape"]),
        ("Enter", "Textfeld im Quest- oder Questgeber-Editor übernehmen (wie das Feld verlassen)", ["Enter"]),
        ("Pfeiltasten", "Ausgewähltes Stück verschieben (3D ohne Auswahl: Ansicht schieben)", ["Left", "Right", "Up", "Down"]),
        ("Leertaste + ziehen", "Ansicht schieben", ["Space"]),
        ("Bild hoch / runter", "3D-Ansicht steiler / flacher", ["PageUp", "PageDown"]),
        ("Q", "3D-Ansicht drehen", ["Q"]),
        ("+ / −", "3D-Ansicht näher / weiter weg", ["OemPlus", "Add", "OemMinus", "Subtract"]),
        ("G", "Raster zeigen (Gebäude entwerfen)", ["G"]),
        ("W", "Wärmekarte an oder aus (Stadt von oben: wo die meisten Dreiecke liegen)", ["W"]),
        ("T", "Stadtteile an oder aus (Raster mit Namen und Werten; in 3D: Stadtteil in der Mitte)", ["T"]),
        ("B", "Stadtteil-Namen an oder aus (Stadt von oben: Rechteck ziehen, Pfeiltasten verschieben den gewählten, Entf löscht ihn)", ["B"]),
        ("P", "Plätze an oder aus (Stadt von oben: Karte vergrößern, Stadtteil einsetzen; Pfeiltasten wählen den Platz, Esc beendet)", ["P"]),
        ("F11", "Vollbild", ["F11"]),
        ("F1 / ?", "Diese Übersicht", ["F1"]),
    ];

    // ---- Spielgeschichte ansehen (Welle S 0.22.0, Weisung P12-91, Kurzplan Meldung P12-59) ----
    /// <summary>Reiter und Ueberschrift.</summary>
    public const string Spielgeschichte = "Spielgeschichte";

    // Sammelliste 378 (Weisung P12-298): ein Reiter „Spiel ▾“ fuer Spielgeschichte, Quests und Questgeber
    public const string SpielMenue = "Spiel";
    public const string SpielMenueName = "Spiel: Spielgeschichte, Quests und Questgeber";
    public const string SpielMenueAuf = "Seitenleiste Spiel ausgeklappt";
    public const string SpielMenueZu = "Seitenleiste Spiel eingeklappt";
    public const string TippSpielMenue = "Öffnet links eine Leiste mit Spielgeschichte, Quests und Questgeber, die nach der Wahl einer Seite wieder einklappt.";
    public const string TippSpielgeschichte = "Zeigt nur zum Ansehen, welche Aufgaben der Spielgeschichte an welchem Ort der Stadt spielen und ab welchem Tag.";
    public const string GeschichteAnOrt = "Spielgeschichte an diesem Ort";

    /// <summary>Unterzeile der Karte rechts: Name des Orts und ab wann er im Spiel da ist.</summary>
    public static string GeschichteUnterzeile(string name, long? freiAb) => "„" + name + "“ · " + freiAb switch
    {
        null => "kommt erst im Lauf des Spiels dazu",
        1 => "im Spiel von Anfang an",
        _ => "im Spiel ab Tag " + freiAb,
    };

    public static string GeschichteAufgaben(int n) => "Aufgaben (" + n + ")";
    public static string GeschichteAuftraege(int n) => "Wiederkehrende Aufträge (" + n + ")";
    public static string GeschichteZwischenfaelle(int n) => "Zwischenfälle (" + n + ")";
    public static string GeschichteTag(long tag) => "Tag " + tag;
    public static string GeschichteAbTag(long tag) => "ab Tag " + tag;
    public const string GeschichteAlle = "Alle in der Spielgeschichte";
    public const string GeschichteAlleTipp = "Öffnet den Reiter „Spielgeschichte“ mit der Liste ab dem Tag, an dem dieser Ort ins Spiel kommt; seine Aufgaben sind hervorgehoben.";

    /// <summary>Antwort 4a: gelbe Zeile beim gewaehlten Ort mit Aufgaben (kein Fenster).</summary>
    public static string GeschichteGelb(int n) => "An diesem Ort spielen " + n + (n == 1 ? " Aufgabe" : " Aufgaben")
        + " der Spielgeschichte. Verschieben und „Aussehen tauschen“ ändern daran nichts, die Aufgaben bleiben bei diesem Ort.";

    /// <summary>Liste „Aufgabe → Ort“ (Bild 2).</summary>
    public const string GeschichteListe = "Aufgabe → Ort";
    public static string GeschichteListeZeile(int aufgaben, int auftraege, int faelle) =>
        aufgaben + " Aufgaben, " + auftraege + " wiederkehrende Aufträge, " + faelle + " Zwischenfälle · nur ansehen · Suche und Filter nach Ort, Tag, Person";
    public const string GeschichteSpalteAb = "Ab";
    public const string GeschichteSpalteAufgabe = "Aufgabe";
    public const string GeschichteSpalteOrt = "Ort";
    public const string GeschichteSpalteAuftraggeber = "Auftraggeber";
    public const string GeschichteSpalteNach = "Erst nach";
    public const string GeschichteAlleOrte = "Alle Orte";
    public const string GeschichteAlleTage = "Alle Tage";
    public const string GeschichteAllePersonen = "Alle Personen";
    public const string GeschichteFilterOrt = "Filter Ort";
    public const string GeschichteFilterTag = "Filter Tag";
    public const string GeschichteFilterPerson = "Filter Person";
    public const string GeschichteFilterTipp = "Zeigt nur die Aufgaben, die dazu passen; die Zahl am Haus zählt immer alle Aufgaben des Orts.";
    public const string GeschichteSuchen = "Aufgabe suchen";
    public const string GeschichteSuchenPlatzhalter = "Suchen …";
    public const string GeschichteSuchenTipp = "Sucht im Titel der Aufgabe, im Namen des Orts und der Person, zum Beispiel „USV“.";
    public const string GeschichteKeineTreffer = "Keine Aufgabe passt zu den Filtern.";
    public const string GeschichteOhneOrt = "–";
    public const string GeschichteKeineStadt = "Diese Stadt hat noch keinen Ort der Spielgeschichte. Die Aufgaben spielen in Stadt 1.";
    public const string GeschichteAlleZeigen = "Alle zeigen";
    public const string GeschichteWenigerZeigen = "Weniger zeigen";
    public static string GeschichteAlleZeigenName(string ort) => "Alle Aufgaben von „" + ort + "“ zeigen";
    public static string GeschichteWenigerZeigenName(string ort) => "Aufgaben von „" + ort + "“ zuklappen";
    public const string GeschichteAlleZeigenTipp = "Klappt die Aufgaben dieses Orts als einzelne Kästen mit Tag und Titel auf; die Linien führen dann bis zur einzelnen Aufgabe.";
    public const string GeschichteAlleAuf = "Alle aufklappen";
    public const string GeschichteAlleZu = "Alle zuklappen";
    public const string GeschichteAlleAufTipp = "Klappt die Aufgaben aller Orte auf oder wieder zu.";
    public const string GeschichteZusammenhaenge = "Zusammenhänge der Spielgeschichte";
    public const string GeschichteZusammenhaengeKurz = "Zusammenhänge";
    public const string GeschichteZusammenhaengeZeile = "Je Ort ein Kasten, von links nach rechts nach dem Tag, an dem der Ort ins Spiel kommt. Linie = „erst nach“ (zugeklappt eine Linie je Paar von Orten). Kasten antippen = Spielgeschichte des Orts rechts.";
    public const string GeschichteZurListe = "Aufgabe → Ort";
    public const string GeschichteZurListeTipp = "Zeigt alle Aufgaben als Liste mit Tag, Ort, Auftraggeber und Vorgänger, mit Suche und Filtern.";
    public const string GeschichteZuZusammenhaengen = "Zusammenhänge";
    public const string GeschichteZuZusammenhaengenTipp = "Zeigt je Ort einen Kasten und als Linien, welche Aufgabe erst nach welcher kommt.";
    public const string GeschichteAllesZeigen = "Alles zeigen";
    public const string GeschichteAllesZeigenTipp = "Passt die ganze Ansicht ins Fenster.";
    public const string GeschichteKastenTipp = "Zeigt rechts die Spielgeschichte dieses Orts.";
    public const string GeschichteRechtsZu = "Schließen";
    public static string GeschichteKastenName(string ort, int zahl, long? freiAb) => ort + ", " + (zahl == 1 ? "1 Aufgabe" : zahl + " Aufgaben")
        + (freiAb is { } t ? ", frei ab Tag " + t : "");

    /// <summary>S 0.78.0 (Weisung P12-612, Nico 03.12.2026 Antwort a): Hinweis beim Oeffnen eines Projekts auf aelterer Basis.</summary>
    public const string AeltereBasisTitel = "Ältere Fassung von Stadt 1";

    public static string AeltereBasis(long basis, long spiel) => string.Create(CultureInfo.InvariantCulture,
        $"Dieses Projekt baut auf Fassung {basis} auf, das Spiel zeigt Fassung {spiel}. Das Projekt bleibt unverändert. Für Änderungen an der Stadt, wie das Spiel sie heute zeigt, ein neues Projekt aus Fassung {spiel} anlegen.");

    public static string NeuAusFassung(long spiel) => string.Create(CultureInfo.InvariantCulture, $"Neues Projekt aus Fassung {spiel}");

    public const string MitProjektWeiter = "Mit diesem Projekt weiter";

    /// <summary>Art der Aufgabe (Feld typ) fuer Tipp und Screenreader.</summary>
    public static string AufgabenArt(string typ) => typ switch
    {
        "auswahl" => "Auswahl",
        "terminal" => "Terminal",
        "zuordnung" => "Zuordnung",
        "formular" => "Formular",
        "diagnose" => "Diagnose",
        "wartung" => "Wartung",
        "bestellung" => "Bestellung",
        "bauteile" => "Bauteile",
        "rack" => "Rack",
        _ => typ,
    };

    public static string GeschichteTreffer(int n) => n == 1 ? "1 Aufgabe" : n + " Aufgaben";

    // S 0.25.1 (Sammelliste 250): Umzug des Datenordners unter Windows
    public static string UmzugProtokoll(int kopiert, int schonDa, int fehler) =>
        "Datenordner neu (außerhalb der Installation): " + kopiert + " Dateien aus dem alten Ordner kopiert"
        + (schonDa > 0 ? ", " + schonDa + " lagen schon da und blieben unverändert" : "")
        + (fehler > 0 ? ", " + fehler + " ließen sich nicht kopieren (neuer Versuch beim nächsten Start)" : "")
        + ". Der alte Ordner bleibt unverändert.";

    // S 0.25.1 (Sammelliste 251): Stadt-Datei als neues Projekt oeffnen
    public const string StadtDateiOeffnen = "Stadt-Datei als neues Projekt öffnen";
    public const string StadtDateiOeffnenTipp = "Öffnet eine Stadt-Datei (.fistadt, die mit „Stadt-Datei speichern“ oder „An CC senden“ entstand) als neues Projekt. Kein vorhandenes Projekt wird überschrieben; Innenräume neuer Gebäude stehen nicht in der Datei.";
    public const string StadtDateiName = "Stadt aus Datei";
    public const string StadtDateiGroesse = "Die Größe der leeren Stadt in der Datei passt nicht.";
    public static string StadtDateiFremd(string stadt, long? basis, string kennt, long nummer) =>
        "Die Datei baut auf " + stadt + (basis is { } b ? " Fassung " + b.ToString(System.Globalization.CultureInfo.InvariantCulture) : "")
        + " auf; dieses Werkzeug kennt " + kennt + " Fassung " + nummer.ToString(System.Globalization.CultureInfo.InvariantCulture) + ".";
    public static string StadtDateiGeoeffnet(string name) => "Stadt-Datei als neues Projekt „" + name + "“ geöffnet";

    // S 0.25.1 (Sammelliste 252): Bildschirm fuer das Vollbild (Eintraege der Liste wie in der Lernplattform)
    public const string VollbildBildschirm = "Bildschirm für Vollbild";
    public const string VollbildBildschirmText = "Auf diesem Bildschirm erscheint das Vollbild. Die Wahl gilt auch beim nächsten Start.";
    public const string VollbildBildschirmFehler = "Die Wahl des Bildschirms konnte nicht gespeichert werden; es gilt weiter die alte.";
    public static string Gewaehlt(string eintrag) => eintrag + ", gewählt";

    // ---- Welle S 0.30.0 (Weisung P12-136, Kurzplan P12-79 Wuensche 1 und 2): Mehrfachauswahl und Reihe ----
    public const string MehrereWaehlen = "Mehrere wählen";
    public const string MehrereWaehlenTipp = "Antippen nimmt ein Stück zur Auswahl dazu oder wieder heraus; ein Rahmen über freie Fläche wählt alles darin. Mit der Maus geht das auch ohne diesen Knopf: Umschalt+Klick nimmt dazu, Umschalt+Ziehen über freie Fläche zieht einen Rahmen. Taste U.";
    public const string GruppeHeraus = "Herausgenommen.";
    public static string GruppeGewaehlt(int n) => n == 0 ? "Nichts gewählt" : n == 1 ? "1 Stück gewählt" : n + " Stücke gewählt";
    public const string GruppeVerschoben = "Mehrere Stücke verschieben";
    public const string GruppeGedreht = "Mehrere Stücke drehen";
    public const string GruppeKopiert = "Mehrere Stücke kopieren";
    public const string GruppeGeloescht = "Mehrere Stücke löschen";
    public static string GruppeVerschobenMeldung(int n) => n == 1 ? "1 Stück verschoben" : n + " Stücke verschoben";
    public static string GruppeGedrehtMeldung(int n) => n == 1 ? "1 Stück gedreht" : n + " Stücke gedreht";
    public static string GruppeKopiertMeldung(int n, int ueb) => (n == 1 ? "1 Stück kopiert" : n + " Stücke kopiert")
        + (ueb > 0 ? ", " + ueb + " ließen sich nicht kopieren (Haus mit Ort, Paketplatz)" : "");
    public static string GruppeGeloeschtMeldung(int n, int ueb) => (n == 1 ? "1 Stück gelöscht" : n + " Stücke gelöscht")
        + (ueb > 0 ? ", " + ueb + " bleiben stehen (Haus mit Ort, Paketplatz)" : "");
    public const string GruppeTitel = "Mehrere Stücke";
    public const string GruppeText = "Alles Gewählte bewegt sich zusammen: ziehen an einem der Stücke schiebt alle (ohne Einrasten). Drehen dreht um die gemeinsame Mitte; mit einem Haus nur in Vierteln.";
    public const string GruppeDrehen = "Alle drehen";
    public const string GruppeKopieren = "Alle kopieren";
    public const string GruppeLoeschen = "Alle löschen";
    public const string AuswahlAufheben = "Auswahl aufheben";
    public const string GruppeDrehenTipp = "Dreht alle gewählten Stücke um ihre gemeinsame Mitte um ein Viertel (R, Umschalt+R andersherum).";
    public const string GruppeKopierenTipp = "Legt eine Kopie aller gewählten Stücke rechts daneben; danach sind die Kopien gewählt (Strg+D).";
    public const string GruppeLoeschenTipp = "Löscht alle gewählten Stücke in einem Schritt (Entf). Häuser mit Ort und der Paketplatz bleiben stehen.";

    public const string ReiheSetzen = "Als Reihe setzen";
    public const string ReiheSetzenTipp = "Statt einzeln: Anfang antippen, Ende antippen (oder in einem Zug ziehen). Die Stücke stehen im gewählten Abstand auf der Linie; rote Stellen werden ausgelassen.";
    public const string ReiheAbstand = "Abstand";
    public static string ReiheAbstandText(double abstand) => abstand.ToString("0.0", System.Globalization.CultureInfo.GetCultureInfo("de-DE")) + " Felder";
    public const string ReiheWeiter = "Abstand größer";
    public const string ReiheEnger = "Abstand kleiner";
    public const string ReiheBeideSeiten = "Beide Seiten";
    public const string ReiheBeideSeitenTipp = "Setzt zwei Reihen, links und rechts der Linie (zum Beispiel Bäume an beiden Seiten eines Wegs).";
    public const string ReiheZufaellig = "Zufällig drehen";
    public const string ReiheZufaelligTipp = "Jedes Stück der Reihe bekommt eine zufällige Vierteldrehung.";
    public const string ReiheAnfang = "Reihe: Anfang antippen.";
    public const string ReiheEnde = "Reihe: Ende antippen.";
    public const string ReiheSchritt = "Reihe setzen";
    public static string ReiheInfo(int frei, int rot, long dreiecke) =>
        (frei == 1 ? "1 Stück" : frei + " Stücke") + " · +" + Tsd((int)Math.Min(int.MaxValue, dreiecke)) + " Dreiecke"
        + (rot > 0 ? " · " + rot + " rot, werden ausgelassen" : "");
    public static string ReiheGesetzt(int n, int ausgelassen) => (n == 1 ? "1 Stück gesetzt" : n + " Stücke gesetzt")
        + (ausgelassen > 0 ? ", " + ausgelassen + " rote Stellen ausgelassen" : "");
    public const string ReiheNichtsFrei = "An keiner Stelle der Reihe ist Platz; nichts gesetzt.";
    public const string ReiheDoppelt = "Liegt auf einem anderen Stück derselben Reihe.";
    public const string ReiheAusserhalb = "Liegt außerhalb der Karte.";
    public const string ReiheImHaus = "Liegt in einem Haus.";
    public const string ReiheAufFahrbahn = "Liegt auf der Fahrbahn.";
    public const string ReiheAufInsel = "Liegt auf der Insel eines Kreisverkehrs.";
    public const string ReiheAufGleis = "Liegt auf dem Gleis.";
    public const string ReiheImWasser = "Liegt im Wasser oder auf dem Ufer.";
    public const string ReiheAufFussweg = "Liegt auf einem Fußweg.";
    public const string ReiheAufBaum = "Liegt auf einem Baum.";
    public const string ReiheAnLaterne = "Liegt an einer Laterne.";

    // ---- S 0.31.0: Gebaeude faerben (Sammelliste 264, Weisung P12-130 Frage 3 = c; Tuer-Farben Nico 10.11.2026) ----

    public const string FarbeKnopf = "Farbe";
    public const string FarbeKnopfTipp = "Fassade, Dach, Rahmen und Tür des Gebäudes einfärben. Jede Wahl ist ein Schritt, Rückgängig geht.";
    public const string FarbeZu = "Farbe schließen";
    public const string FarbeWieVorher = "Wie vorher";
    public const string FarbeWieVorherTipp = "Dieser Teil bekommt wieder die Farbe des Modells.";
    public const string FarbeEigene = "Eigene Farbe";
    public const string FarbeEigeneTipp = "Farbton, Sättigung und Helligkeit mit den Reglern wählen, das Feld daneben zeigt die Farbe. Erst „Übernehmen“ färbt das Gebäude.";
    public const string FarbeUebernehmen = "Übernehmen";
    public const string FarbeTon = "Farbton";
    public const string FarbeSaettigung = "Sättigung";
    public const string FarbeHell = "Helligkeit";
    public const string FarbeTuerHinweis = "Die Tür bekommt eine von vier Farben. Türen, die zum Stadt-Modell gehören, bleiben, wie sie sind.";
    public const string FarbeFamilieHinweis = "Alle Töne eines Teils werden umgefärbt, jeder behält seine Helligkeit. Glas, Licht, Pflanzen und Schnee bleiben.";
    public const string FarbeKeinGebaeude = "Nur Gebäude lassen sich einfärben.";

    /// <summary>Name des Schritts im Verlauf.</summary>
    public static string FarbeSchritt(string teil) => "Farbe " + teil;

    // ---- S 0.77.0: Texturen (Welle G5a, Weisung P12-576 c und P12-594) ----

    public const string TexturKnopf = "Textur";
    public const string TexturKnopfTipp = "Textur der Wände und der schrägen Dachflächen wählen. Im Spiel sieht das Haus genauso aus. Jede Wahl ist ein Schritt, Rückgängig geht.";
    public const string TexturZu = "Textur schließen";
    public const string TexturWand = "Wand";
    public const string TexturDach = "Dach (schräge Flächen)";
    public const string TexturFarbe = "Keine Textur (Farbe des Hauses)";
    public const string TexturDachKeine = "Vorgabe: keine Textur";
    public const string TexturHinweis = "Dächer ohne gewählte Ziegel behalten ihre Farbe. Fenster, Türen, Rahmen und Pflanzen behalten ihre Farbe.";
    public const string BodenMuster = "Muster";
    public const string BodenMusterTipp = "Textur des Bodens in diesem Bereich. Im Spiel liegt genau dieses Muster.";

    /// <summary>Erster Eintrag einer Texturliste: die Vorgabe des Spiels mit ihrem Namen.</summary>
    public static string TexturVorgabe(string name) => "Vorgabe: " + name;

    /// <summary>Name des Schritts im Verlauf.</summary>
    public static string TexturSchritt(string teil) => "Textur " + teil;

    /// <summary>Aktuelle Wahl eines Teils.</summary>
    public static string FarbeJetzt(string teil, string? name) => teil + ": " + (name ?? "wie vorher");

    // ---- S 0.45.0: Als Spielort festlegen (Weisung P12-212 Punkt 4, Sammelliste 318 = a) ----

    // ---- Welle S 0.46.0 (Weisung P12-220): Bahnsteig mit Bahnhof verknuepfen ----

    /// <summary>Knopf am Bahnsteig und am Bahnhof.</summary>
    public const string BahnsteigVerknuepfenKnopf = "Mit Bahnhof verknüpfen";

    /// <summary>Tipp am Knopf.</summary>
    public const string BahnsteigVerknuepfenTipp = "Danach den Bahnhof (am Bahnsteig) bzw. den Bahnsteig (am Bahnhof) auf der Karte antippen. Der Zug hält dann an diesem Bahnsteig.";

    /// <summary>Knopf „Verknuepfung loesen“.</summary>
    public const string BahnsteigLoesenKnopf = "Verknüpfung lösen";

    /// <summary>Tipp am Knopf „Verknuepfung loesen“.</summary>
    public const string BahnsteigLoesenTipp = "Der Bahnsteig gehört danach zu keinem Bahnhof mehr.";

    /// <summary>Hinweis beim Antippen des Gegenstuecks (am Bahnsteig gestartet).</summary>
    public const string BahnsteigTippBahnhof = "Jetzt den Bahnhof auf der Karte antippen (Escape bricht ab).";

    /// <summary>Hinweis beim Antippen des Gegenstuecks (am Bahnhof gestartet).</summary>
    public const string BahnsteigTippBahnsteig = "Jetzt den Bahnsteig auf der Karte antippen (Escape bricht ab).";

    /// <summary>Getippt, aber kein passendes Stueck getroffen.</summary>
    public const string BahnsteigTippDaneben = "Dort ist kein passendes Stück. Bitte genau auf das Stück tippen (Escape bricht ab).";

    /// <summary>Grund: das Stueck ist kein Bahnsteig.</summary>
    public const string BahnsteigNurBahnsteig = "Nur ein Bahnsteig (ein Stück nur aus Bahnsteig-Flächen) kann mit einem Bahnhof verknüpft werden.";

    /// <summary>Grund: der Ort ist kein Bahnhof.</summary>
    public static string BahnsteigKeinBahnhof(string name) => $"„{name}“ ist kein Bahnhof und bekommt keinen Bahnsteig.";

    /// <summary>Zeile unter „Ausgewähltes Stück“: verknuepft mit.</summary>
    public static string BahnsteigGehoertZu(string name) => $"Gehört zum Bahnhof „{name}“.";

    /// <summary>Zeile am Bahnhof: Zahl der verknuepften Bahnsteige.</summary>
    public static string BahnsteigeAmBahnhof(int n) => n == 1 ? "1 Bahnsteig ist mit diesem Bahnhof verknüpft." : $"{n} Bahnsteige sind mit diesem Bahnhof verknüpft.";

    /// <summary>Name des Schritts im Verlauf.</summary>
    public static string BahnsteigSchritt(string name) => $"Bahnsteig mit „{name}“ verknüpfen";

    /// <summary>Name des Schritts „Verknuepfung loesen“.</summary>
    public const string BahnsteigLoesenSchritt = "Bahnsteig-Verknüpfung lösen";

    /// <summary>Meldung nach dem Verknuepfen.</summary>
    public static string BahnsteigVerknuepft(string name) => $"Bahnsteig mit „{name}“ verknüpft.";

    public const string SpielortKnopf = "Als Spielort festlegen";
    public const string SpielortKnopfTipp = "Dieses Gebäude wird ein Ort des Spiels. Name, Aufgaben, Öffnungszeiten und Innenraum kommen aus Stadt 1, das Aussehen bleibt dein Gebäude. Ein Schritt, Rückgängig geht.";
    public const string SpielortHinweis = "Welcher Ort aus Stadt 1 soll dieses Gebäude sein? Es fehlen noch:";
    public const string SpielortSchliessen = "Schließen";
    public const string SpielortNurGebaeude = "Nur ein Gebäude ohne Ort kann ein Spielort werden.";
    public const string SpielortEigenerInnenraum = "Dieses Gebäude hat einen eigenen Innenraum. Ein Spielort bekommt den Innenraum aus Stadt 1.";
    public const string SpielortAlleDa = "Alle Orte aus Stadt 1 stehen schon in dieser Stadt.";
    public const string SpielortOhneTuer = "Das Gebäude braucht zuerst eine Tür („Tür dazu“ oder „Tür setzen“).";
    public const string SpielortUnbekannt = "Diesen Ort gibt es in Stadt 1 nicht.";
    public const string SpielortSchonDa = "Diesen Ort gibt es in dieser Stadt schon.";
    public const string SpielortFehltTipp = "Wähle für jeden fehlenden Ort ein Gebäude und tippe „Als Spielort festlegen“. Aufgaben, Kunden und Questgeber des Spiels brauchen jeden Ort; erst dann kann die Stadt ins Spiel.";

    /// <summary>Name des Schritts im Verlauf.</summary>
    public static string SpielortSchritt(string name) => "Spielort " + name;

    /// <summary>Meldung nach dem Festlegen.</summary>
    public static string SpielortFestgelegt(string name) => "Spielort festgelegt: „" + name + "“";

    /// <summary>Knopf in der Liste fuer den Ort, der genau dieses Aussehen bekommen soll (Weisung P12-214).</summary>
    public static string SpielortVorschlag(string name) => name + " (passt zu diesem Gebäude)";

    /// <summary>Roter Fund: welche Orte noch fehlen.</summary>
    public static string SpielortFehlt(IReadOnlyList<string> namen) =>
        (namen.Count == 1 ? "Ein Spielort fehlt noch: " : namen.Count + " Spielorte fehlen noch: ") + string.Join(", ", namen) + ".";

    // ---- S 0.45.0: Laufzeiten (Weisung P12-212 Punkt 5) ----

    public const string LaufzeitenTitel = "Laufzeiten";
    public const string LaufzeitenHinweis = "So lange braucht die Figur im Spiel von Tür zu Tür: zu Fuß (2 Spielminuten je Schritt) und mit dem Bus, wenn er schneller ist (wie die Ortsliste im Spiel, Abfahrt um 7:00 Uhr). Gelb ab 60 Minuten nach der kürzeren Zeit.";
    public const string LaufzeitenKeine = "Erst ab zwei Orten gibt es Wege.";
    public const string LaufzeitenRechnet = "Laufzeiten werden gerechnet …";
    public const string LaufzeitenAlle = "Alle Wege zeigen";
    public const string LaufzeitenWeniger = "Weniger zeigen";
    public const string LaufzeitLangTipp = "Ein langer Weg kostet im Spiel viel vom Arbeitstag. Orte näher zusammenrücken, einen kürzeren Fußweg legen oder eine Bushaltestelle setzen.";

    /// <summary>Zeile der Liste (P12-221: mit dem Bus nur, wenn er schneller ist; hin und zurueck, wenn sie sich unterscheiden).</summary>
    public static string Laufzeit(string von, string nach, long? minuten, long? busHin = null, long? busZurueck = null) =>
        von + " – " + nach + ": " + (minuten is not { } m ? "kein Weg" : "zu Fuß " + m + " Min." + BusTeil(busHin, busZurueck, " Min."));

    /// <summary>Gelber Hinweis: Wege, die auch mit dem Bus (wo er schneller ist) 60 Minuten oder laenger dauern; der laengste mit beiden Zeiten.</summary>
    public static string LaufzeitLang(int zahl, string von, string nach, long minuten, long? busHin = null, long? busZurueck = null) =>
        (zahl == 1 ? "Ein Weg dauert" : zahl + " Wege dauern") + " " + Laufzeiten.GelbAb + " Spielminuten oder länger (auch mit dem Bus, wo er schneller ist), der längste von „" + von + "“ nach „"
        + nach + "“: zu Fuß " + minuten + " Minuten" + BusTeil(busHin, busZurueck, " Minuten") + ".";

    private static string BusTeil(long? hin, long? zurueck, string einheit) =>
        hin is null && zurueck is null ? ""
            : hin == zurueck ? ", mit dem Bus " + hin + einheit
            : ", mit dem Bus hin " + (hin is { } h ? h + einheit : "nicht schneller") + ", zurück " + (zurueck is { } z ? z + einheit : "nicht schneller");

    // ---- Welle S 0.47.0 (Weisung P12-226) ----------------------------------------------------------

    // W1 Kopieren zwischen Projekten
    public const string InZwischenablage = "Kopieren (für andere Projekte)";
    public const string InZwischenablageTipp = "Legt das gewählte Stück (oder alle gewählten) in die Zwischenablage des Werkzeugs (Strg+C). In einem anderen Projekt mit „Einfügen“ (Strg+V) einsetzen. Häuser kommen mit Innenraum und Etagen.";
    public const string Einfuegen = "Einfügen";
    public static string EinfuegenTipp(int anzahl, string projekt) =>
        $"Fügt {anzahl} Stück(e) aus „{projekt}“ ein (Strg+V): danach auf die Karte tippen, dort liegt die Mitte. Ein Schritt, Rückgängig geht.";
    public const string EinfuegenLeer = "Die Zwischenablage ist leer. Erst ein Stück wählen und „Kopieren (für andere Projekte)“ drücken.";
    public const string EinfuegenHinweis = "Auf die Karte tippen: dort kommt die Mitte der kopierten Stücke hin. Escape bricht ab.";
    public const string EinfuegenSchritt = "Einfügen";
    public static string InZwischenablageGelegt(int anzahl, int uebersprungen) =>
        $"{anzahl} Stück(e) in der Zwischenablage." + (uebersprungen > 0 ? $" {uebersprungen} lassen sich nicht kopieren (Paketplatz)." : "");
    public static string Eingefuegt(int anzahl, int uebersprungen) =>
        $"{anzahl} Stück(e) eingefügt." + (uebersprungen > 0 ? $" {uebersprungen} übersprungen." : "");
    public const string EinfuegenAusserhalb = "So passen die Stücke nicht auf die Karte: ein Teil ragt über den Rand. Weiter zur Mitte tippen.";
    public static string EinfuegenOrtSchonDa(string name) =>
        $"„{name}“ gibt es in dieser Stadt schon als Spielort. Das Haus kam deshalb als Gebäude ohne Ort dazu (ein Spielort steht nie doppelt).";
    public static string EinfuegenOhneOrt(string name) =>
        $"„{name}“ kam als Gebäude ohne Ort dazu.";
    public static string EinfuegenSpielort(string name) =>
        $"„{name}“ ist jetzt Spielort dieser Stadt. Sein Innenraum ist der aus Stadt 1.";
    public const string NichtsKopierbar = "Davon lässt sich nichts kopieren (der Paketplatz steht genau einmal in jeder Stadt).";

    // W2 Laterne versetzen
    public const string LaterneVersetzen = "Laterne versetzen";
    public const string LaterneVersetzenTipp = "Sucht die nächste freie Stelle für diese Laterne (Regeln wie die automatischen Laternen) und zeigt sie auf der Karte. Ein Tipp auf „Übernehmen“ setzt sie dorthin.";
    public const string LaterneVersetzenSucht = "Suche freie Stelle …";
    public static string LaterneVersetzenVorschlag(double weite) =>
        $"Freie Stelle {weite.ToString("0.##", System.Globalization.CultureInfo.GetCultureInfo("de-DE"))} Felder entfernt (auf der Karte grün markiert).";
    public const string LaterneVersetzenUebernehmen = "Übernehmen";
    public const string LaterneVersetzenSchritt = "Laterne versetzen";
    public const string LaterneVersetzenWeg = "Diese Laterne gibt es nicht mehr.";
    public const string LaterneKeinPlatz = "In der Nähe ist keine freie Stelle für diese Laterne. Laterne löschen oder Platz schaffen (Baum, Stück oder Weg verschieben).";
    public const string LaterneVersetzenVeraltet = "Die Stadt hat sich inzwischen geändert. Bitte noch einmal „Laterne versetzen“ drücken.";

    // S 0.52.0 Kamera-Karte einklappen (Sammelliste 334)
    public const string KameraEinklappen = "Einklappen";
    public const string KameraEinklappenTipp = "Klappt die Kamera-Karte ein, damit sie nichts von der Ansicht verdeckt. Ein Tipp auf „Kamera“ zeigt sie wieder.";
    public const string KameraAufklappen = "Kamera";

    // Sammelliste 377 (Weisung P12-298): Karte „Grenzen live“ einklappbar wie die Kamera-Karte
    // Sammelliste 379 (Weisung P12-298, Nico a): eine schmale Knopfleiste mit vier Knoepfen und Menues
    public const string LeisteWaehlen = "Wählen";
    public const string LeisteWerkzeuge = "Werkzeuge";
    public const string LeisteAnzeigen = "Anzeigen";
    public const string LeisteEinzeln = "Einzeln";
    public const string LeisteMehrere = "Mehrere";
    public const string LeisteEbenen = "Ebenen";
    public const string LeisteEinklappen = "Knopfleiste einklappen";
    public const string LeisteAufklappen = "Knopfleiste aufklappen";
    public const string LeisteAufklappenText = "Knöpfe ›";
    public const string LeisteEingeklapptAnsage = "Knopfleiste eingeklappt";
    public const string LeisteAufgeklapptAnsage = "Knopfleiste aufgeklappt";
    public const string LeisteEinklappenTipp = "Klappt die Knopfleiste ein, damit sie nichts von der Karte verdeckt. Die Tastenkürzel wirken weiter.";
    public const string LeisteAufklappenTipp = "Zeigt die Knopfleiste wieder: Wählen, Einfügen, Werkzeuge und Anzeigen.";

    /// <summary>Tipp je Knopf der schmalen Zeile (Sammelliste 379).</summary>
    public static readonly IReadOnlyDictionary<string, string> LeisteTipps = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        [LeisteWaehlen] = "Wählt, ob ein Tipp ein Stück wählt (Einzeln) oder mehrere zusammen (Mehrere, Taste U).",
        [LeisteWerkzeuge] = "Maßband (L), Notiz (N), Plätze (P) und Stadtteil-Namen (B). Das aktive Werkzeug steht im Knopf.",
        [Einfuegen] = "Fügt das Kopierte aus der Zwischenablage ein (auch aus einem anderen Projekt).",
        [LeisteAnzeigen] = "Ebenen ein- und ausblenden, Wärmekarte (W) und Stadtteile (T); ein Häkchen zeigt, was an ist.",
    };

    public const string GrenzenAufklappen = "Grenzen";
    public const string GrenzenEinklappenName = "Grenzen live einklappen";
    public const string GrenzenAufklappenName = "Grenzen live aufklappen";
    public const string GrenzenEinklappenTipp = "Klappt die Karte „Grenzen live“ ein. Die Zeile mit dem größten Anteil bleibt stehen, über der Grenze rot.";
    public const string GrenzenAufklappenTipp = "Zeigt die Karte „Grenzen live“ wieder mit Balken, Gesamtansicht und teuerster Nahansicht.";
    public const string KameraAufklappenTipp = "Zeigt die Kamera-Karte wieder mit allen Knöpfen und Schaltern.";

    // S 0.52.0 Alle beheben, die sicher gehen (Weisung P12-231 Punkt 5)
    public const string AlleBeheben = "Alle beheben, die sicher gehen";
    public const string AlleBehebenTipp = "Behebt alle roten Funde, für die es einen sicheren Vorschlag gibt: Laterne versetzen, Tür auf die nächste glatte Stelle, Fußweg neu an die Straße. Jede Änderung zählt nur, wenn dadurch kein neuer roter Fund entsteht. Alles zusammen ist ein Schritt und lässt sich mit einem Mal Rückgängig zurücknehmen.";
    public const string AlleBehebenSchritt = "Alle beheben, die sicher gehen";
    public const string AlleBehebenSucht = "Suche sichere Behebungen …";
    public static string AlleBehebenErgebnis(int behoben, int bleiben) =>
        $"{behoben} behoben, {bleiben} bleiben" + (bleiben > 0 ? " (diese bitte von Hand beheben)." : ".");
    public const string AlleBehebenVeraltet = "Die Stadt hat sich während der Suche geändert. Bitte noch einmal „Alle beheben, die sicher gehen“ drücken.";

    // W6 Wiederherstellen
    public const string FruehereFassungen = "Frühere Fassungen";
    public const string FruehereFassungenTipp = "Zeigt die Sicherungen dieses Projekts (alle 5 Minuten eine, die letzten 20) mit Bild. Eine davon lässt sich als neues Projekt öffnen; das Projekt selbst bleibt unverändert.";
    public static string FruehereFassungenTitel(string projekt) => $"Frühere Fassungen von „{projekt}“";
    public const string FruehereFassungenLeer = "Von diesem Projekt gibt es noch keine Sicherung. Das Werkzeug legt alle 5 Minuten eine an, solange du baust.";
    public const string FassungAlsProjekt = "Diese Fassung als neues Projekt öffnen";
    public static string FassungAlsProjektTipp(string name) =>
        $"Legt ein neues Projekt „{name}“ mit dieser Fassung an und öffnet es. Das Projekt, aus dem die Sicherung stammt, und die Sicherung selbst bleiben, wie sie sind.";
    public const string FassungVorLoeschen = "Kopie vor dem Löschen";
    public const string FassungNeuer = "Diese Sicherung stammt aus einer neueren Fassung des Werkzeugs. Bitte zuerst das Werkzeug aktualisieren.";
    public static string FassungZeit(DateTime zeit) =>
        zeit.ToString("dd.MM.yyyy, HH:mm", System.Globalization.CultureInfo.GetCultureInfo("de-DE")) + " Uhr";
    public const string FassungKaputt = "Diese Sicherung lässt sich nicht lesen.";
    public static string FassungGeoeffnet(string name) => $"Fassung als neues Projekt „{name}“ geöffnet.";
}

