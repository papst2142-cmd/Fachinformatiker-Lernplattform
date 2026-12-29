using System.Globalization;
using System.Text.Json.Nodes;
using Godot;
using Json = Lernplattform.Core.Pruefung.Json;
using Lernplattform.Core.Pruefung;
using Lernplattform.Core.Pruefung.Echt;
using Lernplattform.Core.Texte;
using Lernplattform.Programm;
using Z = Lernplattform.GodotLernen.Seiten.Zeichnen;

namespace Lernplattform.GodotLernen.Seiten;

/// <summary>
/// U3 (GU 74): Ansichten des echten Formats ohne Bedienung wie der Abschnitt "Start ohne Bedienung" von Views/EchtFormatTeil der App
/// (gleiche Nummern, gleiche Probezustaende, nichts wird gespeichert): Bildpaare App | Godot ueber "klausur=&lt;n&gt;".
/// </summary>
internal sealed partial class EchtFormatTeil
{
    // -- Start ohne Bedienung -----------------------------------------------------------------------

    /// <summary>Namen der Ansichten von <see cref="Probe"/> (Nummer = Index).</summary>
    internal static readonly string[] ProbeNamen =
    [
        "pruefung/echt-lauf-ausgangssituation", "pruefung/echt-lauf-aufgabe1", "pruefung/echt-lauf-aufgabe2", "pruefung/echt-lauf-aufgabe4",
        "pruefung/echt-lauf-anlagen1", "pruefung/echt-lauf-anlagen4", "pruefung/echt-lauf-zeitfrage", "pruefung/echt-bewertung-aufgabe1",
        "pruefung/echt-bewertung-aufgabe2", "pruefung/echt-ergebnis",
        // A 0.77.0 (Welle 2): Probesatz AP2 Konzeption mit Netzplan, Monitor-Bild und Zeichenaufgabe
        "pruefung/echt-b1-lauf-aufgabe2", "pruefung/echt-b1-anlagen2", "pruefung/echt-b1-anlagen1", "pruefung/echt-b1-lauf-aufgabe3",
        "pruefung/echt-b1-bewertung-aufgabe3", "pruefung/echt-b1-anlagen2-text", "pruefung/echt-diagramm-uml",
        // A 0.78.0: Zeichen-Baukasten (ER im Probesatz, UML ohne Satz, Bewertung mit Zaehlung)
        "pruefung/echt-b1-baukasten-er", "pruefung/echt-baukasten-uml", "pruefung/echt-b1-bewertung-baukasten",
        // A 0.84.0 (Weisung P12-285): erster Satz der Fachrichtung FIAE je Bereich (Lauf, Anlagen, Bewertung)
        "pruefung/echt-ae-b1-lauf-aufgabe1", "pruefung/echt-ae-b1-anlagen1", "pruefung/echt-ae-b1-bewertung-aufgabe1",
        "pruefung/echt-ae-b2-lauf-aufgabe1", "pruefung/echt-ae-b2-anlagen1", "pruefung/echt-ae-b2-bewertung-aufgabe1",
        // A 0.85.0 (Weisung P12-291): erster Satz der Fachrichtung FIDP je Bereich (Lauf, Anlagen, Bewertung)
        "pruefung/echt-dpa-b1-lauf-aufgabe1", "pruefung/echt-dpa-b1-anlagen1", "pruefung/echt-dpa-b1-bewertung-aufgabe1",
        "pruefung/echt-dpa-b2-lauf-aufgabe1", "pruefung/echt-dpa-b2-anlagen1", "pruefung/echt-dpa-b2-bewertung-aufgabe1",
        // A 0.86.0 (Weisung P12-292): erster Satz der Fachrichtung FIDV je Bereich (Lauf, Anlagen, Bewertung)
        "pruefung/echt-dv-b1-lauf-aufgabe1", "pruefung/echt-dv-b1-anlagen1", "pruefung/echt-dv-b1-bewertung-aufgabe1",
        "pruefung/echt-dv-b2-lauf-aufgabe1", "pruefung/echt-dv-b2-anlagen1", "pruefung/echt-dv-b2-bewertung-aufgabe1",
        // A 1.8.0 (Weisung P12-371): Klassen- und Use-Case-Baukasten in FIAE-Saetzen (Lauf mit gewaehltem Baustein, Bewertung)
        "pruefung/echt-ae-baukasten-klasse", "pruefung/echt-ae-baukasten-usecase", "pruefung/echt-ae-bewertung-klasse",
        "pruefung/echt-ae-bewertung-usecase",
        // A 1.12.0 (Weisung P12-390): Struktogramm im Baukasten (Lauf mit gewaehlter Verzweigung, alle sieben Bausteine, Bewertung)
        "pruefung/echt-ae-struktogramm-lauf", "pruefung/echt-ae-struktogramm-alle", "pruefung/echt-ae-struktogramm-bewertung",
        // A 1.20.0 (Weisung P12-446): Schreibtischtest alle_ap1_03 4 b (Lauf, Code markiert, Bewertung), Probesatz mit Ausgabe,
        // CSV wie im Beleg und als Tabelle, JSON, dazu "Groß öffnen" des CSV
        "pruefung/echt-schreibtisch-lauf", "pruefung/echt-schreibtisch-anlagen", "pruefung/echt-schreibtisch-bewertung",
        "pruefung/echt-ausgabe", "pruefung/echt-csv-beleg", "pruefung/echt-csv-tabelle", "pruefung/echt-json", "pruefung/echt-gross",
        // Pruefung 2026 (L-A A4, Nico L-28): Probesatz 2026 mit den neuen Formen (Sequenz, Netzplan, Tabellen-Formular, Sinnbilder eEPK,
        // SQL/Achsen, Bewertung des Netzplans mit Musterbild)
        "pruefung/echt-2026-sequenz", "pruefung/echt-2026-netzplan", "pruefung/echt-2026-relational", "pruefung/echt-2026-sinnbilder",
        "pruefung/echt-2026-sql", "pruefung/echt-2026-bewertung",
    ];

    /// <summary>Erste Nummer der Ansichten der Welle 2 in <see cref="ProbeNamen"/>.</summary>
    internal const int Welle2Ab = 10;

    /// <summary>Erste Nummer der Ansichten des Baukastens (A 0.78.0) in <see cref="ProbeNamen"/>.</summary>
    internal const int BaukastenAb = 17;

    /// <summary>Erste Nummer der Ansichten der Fachrichtung FIAE (A 0.84.0) in <see cref="ProbeNamen"/>: je Bereich drei.</summary>
    internal const int AeAb = 20;

    /// <summary>Erste Nummer der Ansichten der Fachrichtung FIDP (A 0.85.0) in <see cref="ProbeNamen"/>: je Bereich drei.</summary>
    internal const int DpaAb = 26;

    /// <summary>Erste Nummer der Ansichten der Fachrichtung FIDV (A 0.86.0) in <see cref="ProbeNamen"/>: je Bereich drei.</summary>
    internal const int DvAb = 32;

    /// <summary>
    /// Erste Nummer der Ansichten der Welle W1 (A 1.8.0) in <see cref="ProbeNamen"/>: Klasse im Lauf (ae_b1_07 Aufgabe 2),
    /// Use-Case im Lauf (ae_b1_06 Aufgabe 4), dann beide bewertet.
    /// </summary>
    internal const int W1Ab = 38;

    /// <summary>
    /// Erste Nummer der Ansichten der Welle W2 (A 1.12.0) in <see cref="ProbeNamen"/>: Struktogramm ae_b2_08 Aufgabe 2 im Lauf
    /// (Verzweigung gewaehlt), Probezeichnung mit allen sieben Bausteinen (ae_b2_08 Aufgabe 2), ae_b2_08 bewertet.
    /// </summary>
    internal const int W2Ab = 42;

    /// <summary>Erste Nummer der Ansichten von A 1.20.0 (Schreibtischtest, Ausgabe, Datenauszug, Groß öffnen) in <see cref="ProbeNamen"/>.</summary>
    internal const int SchreibtischAb = 45;

    /// <summary>
    /// Erste Nummer der Ansichten der Pruefung 2026 (L-A A4) in <see cref="ProbeNamen"/>: Probesatz <see cref="EchtProbesatz2026"/>
    /// im Lauf (Sequenz, Netzplan, Tabellen-Formular, Anlage Sinnbilder, SQL), dann bewertet (Achsen und Netzplan (Netzplan mit Musterbild).
    /// </summary>
    internal const int Neu2026Ab = 53;

    /// <summary>
    /// Probezustand: Probesatz des Bereichs (AP1 oder ab A 0.77.0 AP2 Konzeption der Fachrichtung FISI), 754 s gelaufen,
    /// Antworten teils richtig, teils falsch, teils leer.
    /// </summary>
    internal JsonObject ProbeZustand(bool bewertet, string bereich = EchtSaetze.Ap1, string? fachrichtung = null, string? kennung = null,
        EchtBestand? bestand = null)
    {
        _probeBestand = bestand;
        var quelle = bestand ?? Zustand.EchtBestand;
        // A 0.94.0: ersetzte Saetze (ausschluss.json) zeigt die Probe nicht mehr; A 1.8.0: fester Satz ueber die Kennung;
        // A 1.20.0: Probesatz aus <paramref name="bestand"/>
        var satz = quelle.Saetze.First(s => s.Bereich == bereich && (fachrichtung is null || s.Fachrichtung == fachrichtung)
            && !quelle.IstAusgeschlossen(s.Kennung) && (kennung is null || s.Kennung == kennung));
        var art = bereich == EchtSaetze.Ap1 ? EchtArten.Praefix + EchtSaetze.Ap1 : EchtArten.Art(Fachrichtung.Nach(satz.Fachrichtung), bereich);
        var zustand = EchtAblauf.Neu(satz, art, DateTimeOffset.Now.AddSeconds(-754), TimeZoneInfo.Local);
        var antworten = (JsonObject)zustand["antworten"]!;
        var haken = (JsonObject)zustand["haken"]!;
        var de = CultureInfo.GetCultureInfo("de-DE");
        for (var n = 1; n <= satz.Aufgaben.Count; n++)
        {
            var teile = satz.Aufgaben[n - 1].Teile;
            for (var t = 0; t < teile.Count; t++)
            {
                var teil = teile[t];
                var a = teil.Antwort;
                var richtig = (n + t) % 3 != 0;
                string F(string feld) => EchtBewertung.Feld(n, teil.Nr, feld);
                switch (a.Form)
                {
                    case EchtSaetze.FormZeilen:
                        antworten[F(EchtBewertung.Text)] = string.Join("\n", teil.Loesung);
                        break;
                    case EchtSaetze.FormAngaben:
                        for (var i = 1; i <= teil.Angaben; i++)
                        {
                            antworten[F(EchtBewertung.Angabe(i))] = teil.Loesung[Math.Min(i - 1, teil.Loesung.Count - 1)];
                        }
                        break;
                    case EchtSaetze.FormRechnen:
                        antworten[F(EchtBewertung.Weg)] = string.Join("\n", teil.Loesung);
                        antworten[F(EchtBewertung.Ergebnis)] = (richtig ? a.Ergebnis : a.Ergebnis + 1).ToString(de);
                        break;
                    case EchtSaetze.FormTabelle:
                        for (var z = 0; z < a.Tabelle.Count; z++)
                        {
                            for (var s = 0; s < a.Tabelle[z].Count; s++)
                            {
                                if (a.Tabelle[z][s].Offen)
                                {
                                    antworten[F(EchtBewertung.Zelle(z, s))] = richtig || z % 2 == 0 ? a.Tabelle[z][s].Loesung[0] : "";
                                }
                            }
                        }
                        break;
                    case EchtSaetze.FormLuecke:
                        for (var f = 0; f < a.Felder.Count; f++)
                        {
                            antworten[F(EchtBewertung.Luecke(f))] = richtig || f > 0 ? a.Felder[f].Loesung[0] : "10.24.8.1";
                        }
                        break;
                    case EchtSaetze.FormAuswahl:
                        antworten[F(EchtBewertung.Wahl)] = richtig ? string.Join(",", a.Richtig) : "0,1";
                        break;
                    case EchtSaetze.FormZeichnen:
                        antworten[F(Papier)] = richtig ? TrainerTexte.Ja : "";
                        break;
                    case EchtSaetze.FormSchreibtischtest:
                        // A 1.20.0: Zellen der ersten Haelfte richtig, dann eine falsch, eine leer, der Rest richtig
                        var k = 0;
                        for (var z = 0; z < a.Schritte.Count; z++)
                        {
                            for (var sp = 0; sp < a.Schritte[z].Werte.Count; sp++)
                            {
                                if (a.Schritte[z].Werte[sp] is { Offen: true } zelle)
                                {
                                    antworten[F(EchtBewertung.Zelle(z, sp))] = k == ProbeLeer - 1 ? zelle.Loesung[0] + "0" : k == ProbeLeer ? "" : zelle.Loesung[0];
                                    k++;
                                }
                            }
                        }
                        break;
                }
                if (bewertet && EchtBewertung.HakenAnzahl(teil) > 0)
                {
                    haken[EchtBewertung.Schluessel(n, teil.Nr)] = new JsonArray([.. Enumerable.Range(0, EchtBewertung.HakenAnzahl(teil))
                        .Select(i => (JsonNode?)JsonValue.Create(richtig || i == 0))]);
                }
            }
        }
        zustand["zeitfrage"] = 1;
        if (bewertet)
        {
            Klausur.Abgeben(zustand, Klausur.Sekunden(DateTimeOffset.Now), TimeZoneInfo.Local);
        }
        return zustand;
    }

    /// <summary>Nur fuer den Start ohne Bedienung: Ansicht <paramref name="art"/> (siehe <see cref="ProbeNamen"/>) ohne Speichern.</summary>
    internal void Probe(int art)
    {
        _a = _pruefung;
        _speichern.Stop();
        _takt.Stop();
        switch (art)
        {
            case <= 6:
                _a.ProbeSetzen(ProbeZustand(bewertet: false));
                (_reiter, _anlagen) = art switch
                {
                    0 => (Ausgang, false),
                    1 => ("1", false),
                    2 => ("2", false),
                    3 => ("4", false),
                    4 => ("1", true),
                    5 => ("4", true),
                    _ => (Zeit, false),
                };
                LaufZeigen();
                break;
            case 7:
            case 8:
                _a.ProbeSetzen(ProbeZustand(bewertet: true));
                _reiter = art == 7 ? "1" : "2";
                BewertungZeigen();
                break;
            case 9:
                var zustand = ProbeZustand(bewertet: true);
                var ergebnis = EchtBewertung.Auswerten(_a.Bestand.Satz(Json.Text(zustand["satz"]))!, zustand);
                _a.ProbeSetzen(zustand, ergebnis);
                ErgebnisZeigen(Json.Text(zustand["art"])!, ergebnis);
                break;
            case Welle2Ab + 4:
                _a.ProbeSetzen(ProbeZustand(bewertet: true, EchtSaetze.Ap1, "alle", ProbeW2Kennung));
                _reiter = "4";
                BewertungZeigen();
                break;
            case Welle2Ab + 6:
                UmlZeigen();
                break;
            case BaukastenAb:
            case BaukastenAb + 2:
                var probe = ProbeZustand(bewertet: art == BaukastenAb + 2, EchtSaetze.B1, "ae", ProbeErKennung);
                var satzB1 = _a.Bestand.Satz(Json.Text(probe["satz"]))!;
                var erTeil = satzB1.Aufgaben[2].Teile.First(t => t.Antwort.Form == EchtSaetze.FormZeichnen);
                ((JsonObject)probe["antworten"]!)[EchtBewertung.Feld(3, erTeil.Nr, EchtBaukasten.Feld)] = ProbeEr(erTeil).Json();
                _a.ProbeSetzen(probe);
                (_reiter, _anlagen) = ("3", false);
                if (art == BaukastenAb)
                {
                    LaufZeigen();
                    var er = _baukaesten.Values.FirstOrDefault();
                    er?.ProbeWaehlen(er.ProbeBau.Diagramm.Elemente.FirstOrDefault(e => e.Text == "erhält")?.Id);
                }
                else
                {
                    BewertungZeigen();
                }
                break;
            case BaukastenAb + 1:
                UmlBaukastenZeigen();
                break;
            case >= Neu2026Ab:
                Neu2026Zeigen(art - Neu2026Ab);
                break;
            case >= SchreibtischAb:
                SchreibtischZeigen(art - SchreibtischAb);
                break;
            case >= W2Ab:
                W2Zeigen(art - W2Ab);
                break;
            case >= W1Ab:
                W1Zeigen(art - W1Ab);
                break;
            case >= AeAb:
                // A 0.84.0: erster FIAE-Satz des Bereichs (0-2 Bereich 1, 3-5 Bereich 2), Aufgabe 1 im Lauf, mit Anlagen, bewertet;
                // A 0.85.0: ab DpaAb dasselbe fuer FIDP, A 0.86.0: ab DvAb fuer FIDV
                var (fr, erste) = art >= DvAb ? ("dv", DvAb) : art >= DpaAb ? ("dpa", DpaAb) : ("ae", AeAb);
                var aeArt = (art - erste) % 3;
                _a.ProbeSetzen(ProbeZustand(bewertet: aeArt == 2, art - erste < 3 ? EchtSaetze.B1 : EchtSaetze.B2, fr));
                (_reiter, _anlagen) = ("1", aeArt == 1);
                if (aeArt == 2)
                {
                    BewertungZeigen();
                }
                else
                {
                    LaufZeigen();
                }
                break;
            default:
                _a.ProbeSetzen(ProbeZustand(bewertet: false, EchtSaetze.Ap1, "alle", ProbeW2Kennung));
                _alsText = art == Welle2Ab + 5;
                (_reiter, _anlagen) = (art - Welle2Ab) switch
                {
                    0 => ("2", false),
                    1 or 5 => ("2", true),
                    2 => ("4", true),
                    _ => ("4", false),
                };
                LaufZeigen();
                _alsText = false;
                break;
        }
        _takt.Stop();
    }

    /// <summary>
    /// Nur Start ohne Bedienung: ein UML-Aktivitaetsdiagramm aus <see cref="ProbeUml"/> (der Probesatz der Welle 2 hat eine
    /// ER-Aufgabe; UML kommt mit den Inhalten), damit Bilder und Layoutpruefung beide Diagrammarten sehen.
    /// </summary>
    private void UmlZeigen()
    {
        _leeren();
        Aktiv = true;
        var diagramm = EchtZeichnung.Diagramm(JsonNode.Parse(ProbeUml), EchtZeichnung.Uml, vollstaendig: true, "Probe");
        _inhalt = AppStil.Stapel(14);
        _koerper.AddChild(_inhalt);
        _inhalt.AddChild(Kopf(EchtTexte.Musterbild, EchtTexte.UmlName, Z.EchtBilder.Diagramm(_p, diagramm, EchtTexte.UmlName)));
    }

    /// <summary>
    /// Nur Start ohne Bedienung (A 0.78.0): Baukasten fuer ein UML-Aktivitaetsdiagramm ohne Satz; Vorgabe = Start und erste
    /// Aktion aus <see cref="ProbeUml"/>, dazu eine Verzweigung mit zwei Aktionen, eine davon noch ohne Bedingung. Gewaehlt ist
    /// die Verzweigung (Karte mit Bedingungen). Aenderungen werden nirgends gespeichert.
    /// </summary>
    private void UmlBaukastenZeigen()
    {
        _leeren();
        Aktiv = true;
        var muster = EchtZeichnung.Diagramm(JsonNode.Parse(ProbeUml), EchtZeichnung.Uml, vollstaendig: true, "Probe");
        var vorgabe = muster with
        {
            Elemente = muster.Elemente.Where(e => e.Id is "s" or "a1").ToList(),
            Verbindungen = muster.Verbindungen.Where(v => v.Von == "s").ToList(),
        };
        var bau = EchtBaukasten.Neu(EchtZeichnung.Uml, vorgabe);
        var v = bau.Setzen("verzweigung", "a1")!;
        bau.Verbinden("a1", v);
        var a2 = bau.Setzen("aktion", v)!;
        bau.Beschriften(a2, "Bereitschaft anrufen");
        var a3 = bau.Setzen("aktion", v)!;
        bau.Beschriften(a3, "Ticket anlegen");
        bau.Verbinden(v, a2);
        bau.Verbinden(v, a3);
        bau.Bedingung(v, a2, "[dringend]");
        var teil = new EchtBaukastenTeil(_p, bau, _ => { });
        _inhalt = AppStil.Stapel(14);
        _koerper.AddChild(_inhalt);
        _inhalt.AddChild(Kopf(EchtTexte.Zeichenflaeche, EchtTexte.UmlName, teil));
        teil.ProbeWaehlen(v);
        ProbeUmlBaukasten = teil;
    }

    /// <summary>Probe: der Baukasten der Ansicht "echt-baukasten-uml" (Bedienprobe).</summary>
    internal EchtBaukastenTeil? ProbeUmlBaukasten { get; private set; }

    /// <summary>Probe: der Baukasten im Lauf (erste Zeichenaufgabe des Reiters).</summary>
    internal EchtBaukastenTeil? ProbeBaukasten => _baukaesten.Values.FirstOrDefault();

    /// <summary>
    /// Probe-Zeichnung zur ER-Aufgabe des Probesatzes: Patient und „besucht“ an der Stelle des Musterbilds, Kardinalitaeten
    /// 1:n und n:m, Schluessel Patientennummer; es fehlen Qualifikation, Datum, Startzeit, geplante Uhrzeit, Name, Adresse
    /// (die Zaehlung zeigt dann Gruenes und Rotes).
    /// </summary>
    /// <summary>
    /// Nur Start ohne Bedienung (A 1.8.0, Weisung P12-371): <paramref name="nr"/> 0 = Klassendiagramm im Lauf (ae_b1_07 Aufgabe 2,
    /// eigene Klasse "Erinnerung" gewaehlt), 1 = Use-Case im Lauf (ae_b1_06 Aufgabe 4, "Abokunde" gewaehlt), 2 und 3 = dieselben
    /// Zeichnungen bewertet (Zaehlung gruen und rot). Die Zeichnung ist teils richtig, teils falsch (siehe <see cref="ProbeKlasse"/>).
    /// </summary>
    private void W1Zeigen(int nr)
    {
        var klasse = nr % 2 == 0;
        var (kennung, aufgabe) = klasse ? ("ae_b1_07", 2) : ("ae_b1_06", 4);
        var probe = ProbeZustand(bewertet: nr >= 2, EchtSaetze.B1, "ae", kennung);
        var satz = _a.Bestand.Satz(Json.Text(probe["satz"]))!;
        var teil = satz.Aufgaben[aufgabe - 1].Teile.First(t => t.Antwort.Diagramm == (klasse ? EchtZeichnung.Klasse : EchtZeichnung.UseCase));
        var bau = klasse ? ProbeKlasse(teil) : ProbeUseCase(teil);
        ((JsonObject)probe["antworten"]!)[EchtBewertung.Feld(aufgabe, teil.Nr, EchtBaukasten.Feld)] = bau.Json();
        _a.ProbeSetzen(probe);
        (_reiter, _anlagen) = (aufgabe.ToString(CultureInfo.InvariantCulture), false);
        if (nr >= 2)
        {
            BewertungZeigen();
            return;
        }
        LaufZeigen();
        var b = _baukaesten.Values.FirstOrDefault();
        b?.ProbeWaehlen(b.ProbeBau.Diagramm.Elemente.FirstOrDefault(e => e.Text == (klasse ? "Erinnerung" : "Abokunde"))?.Id);
    }

    private void W2Zeigen(int nr)
    {
        // ae_b2_08 2b: ae_b2_02 ist seit A 0.94.0 ausgeschlossen (ausschluss.json), die Probe zeigt nur angebotene Saetze
        var alle = nr == 1;
        var probe = ProbeZustand(bewertet: nr == 2, EchtSaetze.B2, "ae", "ae_b2_08");
        var satz = _a.Bestand.Satz(Json.Text(probe["satz"]))!;
        var teil = satz.Aufgaben[1].Teile.First(t => t.Antwort.Struktogramm is not null);
        var (bau, wahl) = alle ? ProbeStruktogrammAlle() : ProbeStruktogramm();
        ((JsonObject)probe["antworten"]!)[EchtBewertung.Feld(2, teil.Nr, EchtBaukasten.Feld)] = bau.Json();
        _a.ProbeSetzen(probe);
        (_reiter, _anlagen) = ("2", false);
        if (nr == 2)
        {
            BewertungZeigen();
            return;
        }
        LaufZeigen();
        var b = _struktogramme.Values.FirstOrDefault();
        b?.ProbeWaehlen(wahl);
        b?.ProbeZiel(alle ? 0 : 3);
    }

    /// <summary>
    /// Nur Start ohne Bedienung (A 1.20.0): 0 = Schreibtischtest alle_ap1_03 Aufgabe 4 im Lauf (zweiter offener Schritt gewaehlt),
    /// 1 = dieselbe Aufgabe unter "Anlagen" mit markierter Code-Zeile, 2 = bewertet; ab 3 der Probesatz (<see cref="EchtProbesatz"/>):
    /// 3 Ausgabe (Aufgabe 1), 4 CSV wie im Beleg, 5 CSV als Tabelle (Aufgabe 3), 6 JSON (Aufgabe 2), 7 CSV gross geoeffnet.
    /// </summary>
    private void SchreibtischZeigen(int nr)
    {
        Z.AnlageGross.Schliessen();
        _alsTabelle.Clear();
        if (nr <= 2)
        {
            _codeMarke.Clear();
            _a.ProbeSetzen(ProbeZustand(bewertet: nr == 2, EchtSaetze.Ap1, "alle", EchtProbesatz.Kennung));
            (_reiter, _anlagen) = ("4", nr == 1);
            if (nr == 2)
            {
                BewertungZeigen();
                return;
            }
            if (nr == 1)
            {
                // Code unter "Anlagen": erst im Raster den Schritt waehlen, dann zu "Anlagen" wechseln (die Markierung bleibt)
                _anlagen = false;
                LaufZeigen();
                ProbeSchreibtisch?.Waehlen(ProbeSchritt.Index);
                _anlagen = true;
                LaufZeigen();
                return;
            }
            LaufZeigen();
            if (ProbeSchreibtisch is { } raster)
            {
                // wie im Entwurf: der Schritt mit der leeren Zelle hat den Fokus
                raster.Waehlen(ProbeSchritt.Index);
                // Focus() der App greift vor dem ersten Layout nicht immer: Godot setzt den Fokus nach dem Aufbau (wie der Nachschuss der App)
                var feld = raster.Felder[ProbeLeer];
                Callable.From(() =>
                {
                    if (ReferenceEquals(ProbeSchreibtisch, raster) && feld.IsInsideTree() && !feld.HasFocus())
                    {
                        feld.GrabFocus();
                    }
                    // Focus() der App rollt das Feld in Sicht (BringIntoView); Godot rollt nur mit follow_focus, darum hier wie die App
                    _ = InSichtAsync(feld);
                }).CallDeferred();
            }
            return;
        }
        var bestand = EchtSaetze.Laden(EchtProbesatz.Datei(Zustand.Aktuell.Saetze()!));
        _a.ProbeSetzen(ProbeZustand(bewertet: false, EchtSaetze.Ap1, "alle", EchtProbesatz.Kennung, bestand));
        var (aufgabe, _, anlage) = EchtProbesatz.Verweise[nr == 3 ? 0 : nr == 6 ? 2 : 1];
        if (nr == 5)
        {
            _alsTabelle[anlage] = true;
        }
        (_reiter, _anlagen) = (aufgabe.ToString(CultureInfo.InvariantCulture), !ZweiSpalten);
        LaufZeigen();
        if (nr == 7)
        {
            GrossOeffnen(_a.Satz!.Anlagen.First(x => x.Nr == anlage), aufgabe);
        }
    }

    /// <summary>Nur Probe: <paramref name="feld"/> in allen umgebenden Rollflaechen in Sicht rollen, sobald es angeordnet ist (acht Bilder: die Karten darueber messen sich erst ein).</summary>
    private static async Task InSichtAsync(Control feld)
    {
        for (var i = 0; i < 8 && feld.IsInsideTree(); i++)
        {
            await feld.ToSignal(feld.GetTree(), SceneTree.SignalName.ProcessFrame);
        }
        if (GodotObject.IsInstanceValid(feld) && feld.HasFocus())
        {
            // Nachschuss der App (Fokus noch einmal, sobald das Raster steht): das Raster rollt beim Fokus seitlich zum Kaestchen
            feld.ReleaseFocus();
            feld.GrabFocus();
        }
        for (var n = feld.GetParent(); n is not null && GodotObject.IsInstanceValid(feld); n = n.GetParent())
        {
            // nur senkrecht und von Hand: EnsureControlVisible rollte hier nicht (gemessen: Wert blieb 0); waagrecht rollt das Raster selbst
            if (n is ScrollContainer { VerticalScrollMode: not ScrollContainer.ScrollMode.Disabled } rollen)
            {
                var oben = feld.GlobalPosition.Y - rollen.GlobalPosition.Y;
                var unten = oben + feld.Size.Y - rollen.Size.Y;
                if (unten > 0)
                {
                    rollen.ScrollVertical += (int)Math.Ceiling(unten);
                }
                else if (oben < 0)
                {
                    rollen.ScrollVertical += (int)Math.Floor(oben);
                }
            }
        }
    }

    /// <summary>
    /// Pruefung 2026 (L-A A4): Probesatz 2026 zeigen; 0 Sequenz (Aufgabe 3), 1 Netzplan (Aufgabe 2), 2 Tabellen-Formular (Aufgabe 4),
    /// 3 Anlage Sinnbilder (Aufgabe 3 unter "Anlagen"), 4 SQL mit Datenbank-Anlage (Aufgabe 1), 5 bewertet (Aufgabe 2: Achsen und Netzplan).
    /// Der Netzplan hat eine Probe-Antwort (Pfeile, Werte von B, kritischer Pfad A-B), damit Bild und Bewertung etwas zeigen.
    /// </summary>
    private void Neu2026Zeigen(int nr)
    {
        Z.AnlageGross.Schliessen();
        var bestand = EchtSaetze.Laden(EchtProbesatz2026.Datei());
        var zustand = ProbeZustand(bewertet: nr == 5, EchtSaetze.B1, "si", EchtProbesatz2026.Kennung, bestand);
        var (na, nt) = EchtProbesatz2026.Netzplan;
        ((JsonObject)zustand["antworten"]!)[EchtBewertung.Feld(na, nt, EchtBewertung.Neu)] = ProbeNetzplan;
        _a.ProbeSetzen(zustand);
        (_reiter, _anlagen) = nr switch
        {
            0 => ("3", false),
            1 => ("2", false),
            2 => ("4", false),
            3 => ("3", true),
            4 => ("1", false),
            _ => ("2", false),
        };
        if (nr == 5)
        {
            BewertungZeigen();
            return;
        }
        LaufZeigen();
    }

    /// <summary>Probe-Antwort des Netzplans im Probesatz 2026: Pfeile A-B, A-C, B-D, Werte von B, kritischer Pfad A und B.</summary>
    internal const string ProbeNetzplan = """{"werte":{"B.faz":"3","B.fez":"8","B.saz":"3","B.sez":"8","B.gp":"0","B.fp":"0"},"vor":{"B":"A","C":"A","D":"B"},"pfad":"A, B","lage":{}}""";

    /// <summary>Probe: Eingaben der neuen Formen im Lauf (Schluessel wie im Lernstand).</summary>
    internal IReadOnlyDictionary<string, IEchtEingabe2026> ProbeNeu2026 => _neu2026;

    /// <summary>Probe: Nummer der offenen Zelle, die <see cref="ProbeZustand"/> leer laesst.</summary>
    internal const int ProbeLeer = 3;

    /// <summary>Probe: Schritt des Schreibtischtests alle_ap1_03 4 b mit der leeren Zelle (Index ab 0 und Schritt).</summary>
    private (int Index, EchtSchreibSchritt Schritt) ProbeSchritt
    {
        get
        {
            var a = _a.Satz!.Aufgaben[3].Teile.First(t => t.Antwort.Form == EchtSaetze.FormSchreibtischtest).Antwort;
            var k = 0;
            for (var z = 0; z < a.Schritte.Count; z++)
            {
                k += a.Schritte[z].Werte.Count(c => c.Offen);
                if (k > ProbeLeer)
                {
                    return (z, a.Schritte[z]);
                }
            }
            return (0, a.Schritte[0]);
        }
    }

    /// <summary>Probe: das Raster des Schreibtischtests im Lauf (erster des Reiters).</summary>
    internal EchtSchreibtischTeil? ProbeSchreibtisch => _schreibtische.Values.FirstOrDefault();

    /// <summary>Probe: Code-Anlage eines Schreibtischtests im Lauf.</summary>
    internal Z.CodeBlatt? ProbeCodeBlatt => _codeBlaetter.Values.FirstOrDefault();

    /// <summary>Probe: der Struktogramm-Baukasten im Lauf (erste Struktogramm-Aufgabe des Reiters).</summary>
    internal EchtStruktogrammTeil? ProbeStruktogrammTeil => _struktogramme.Values.FirstOrDefault();

    /// <summary>
    /// A 1.12.0: Probezeichnung zu ae_b2_08 2b wie im Entwurf P12-250 Bild 01 (dort am Beispiel ae_b2_02): alles bis auf die
    /// innere Verzweigung im Ja-Zweig (die Bewertung zeigt sie rot). Gewaehlt ist die aeussere Verzweigung; ihr Nein-Zweig ist
    /// leer (∅) und kuerzer als der Ja-Zweig.
    /// </summary>
    /// <summary>Text der gewaehlten Verzweigung in <see cref="ProbeStruktogramm"/> (Start-Test: Text unveraendert, Auflage C).</summary>
    internal const string ProbeBedingung = "b.getAbholtag() = tag und b.getStatus() ≠ \"storniert\" ?";

    internal static (EchtStruktogramm Bau, string Gewaehlt) ProbeStruktogramm()
    {
        var bau = EchtStruktogramm.Neu();
        string Neu(string typ, string? wo, int ziel, string text)
        {
            var p = bau.Einfuegen(typ, wo, ziel)!;
            bau.Beschriften(p, text);
            return p;
        }
        var start = Neu(EchtStruktogramm.Anweisung, null, 0, "anzahl ← 0; rueckfragen ← 0");
        var schleife = Neu(EchtStruktogramm.Zaehlschleife, start, 0, "für i von 0 bis länge(bestellungen) − 1");
        var b = Neu(EchtStruktogramm.Anweisung, schleife, 2, "b ← bestellungen[i]");
        var wenn = Neu(EchtStruktogramm.Verzweigung, b, 0, ProbeBedingung);
        var ja = Neu(EchtStruktogramm.Anweisung, wenn, 2, "Ausgabe b.getGericht().getBezeichnung(), b.getGast().getPersonalNr()");
        Neu(EchtStruktogramm.Anweisung, ja, 0, "anzahl ← anzahl + 1");
        Neu(EchtStruktogramm.Anweisung, schleife, 0, "Ausgabe anzahl, rueckfragen");
        return (bau, wenn);
    }

    /// <summary>
    /// A 1.12.0 (Auflage G): eigene Probezeichnung mit allen sieben Bausteinen (Fallauswahl mit drei Faellen und sonst, ein
    /// leerer Zweig, ein kuerzerer Zweig mit Fuellraum). Gewaehlt ist der zweite Fall.
    /// </summary>
    internal static (EchtStruktogramm Bau, string Gewaehlt) ProbeStruktogrammAlle()
    {
        var bau = EchtStruktogramm.Neu();
        string Neu(string typ, string? wo, int ziel, string text)
        {
            var p = bau.Einfuegen(typ, wo, ziel)!;
            bau.Beschriften(p, text);
            return p;
        }
        var start = Neu(EchtStruktogramm.Anweisung, null, 0, "summe ← 0; i ← 0");
        var aufruf = Neu(EchtStruktogramm.Aufruf, start, 0, "ladeBestellungen(tag)");
        var solange = Neu(EchtStruktogramm.Solange, aufruf, 0, "solange i < länge(bestellungen)");
        var fall = Neu(EchtStruktogramm.Fallauswahl, solange, 2, "bestellungen[i].getStatus()");
        bau.Beschriften(fall + ".0", "\"offen\"");
        bau.Beschriften(fall + ".1", "\"abgeholt\"");
        var dritter = bau.FallNeu(fall)!;
        bau.Beschriften(dritter, "\"storniert\"");
        Neu(EchtStruktogramm.Anweisung, fall, 2, "Ausgabe „offen“");
        var abgeholt = Neu(EchtStruktogramm.Anweisung, fall, 3, "summe ← summe + 1");
        Neu(EchtStruktogramm.Anweisung, abgeholt, 0, "Ausgabe „abgeholt“");
        Neu(EchtStruktogramm.Anweisung, fall, 5, "Ausgabe „unbekannt“");
        Neu(EchtStruktogramm.Anweisung, fall, 0, "i ← i + 1");
        var zaehl = Neu(EchtStruktogramm.Zaehlschleife, solange, 0, "für k von 1 bis 3");
        var wiederhole = Neu(EchtStruktogramm.Wiederhole, zaehl, 2, "solange antwort = \"nein\"");
        Neu(EchtStruktogramm.Anweisung, wiederhole, 2, "antwort ← frage(k)");
        var wenn = Neu(EchtStruktogramm.Verzweigung, zaehl, 0, "summe > 0");
        Neu(EchtStruktogramm.Aufruf, wenn, 2, "druckeListe()");
        return (bau, fall + ".1");
    }

    /// <summary>
    /// A 1.8.0: Probezeichnung zu ae_b1_07 2c auf der Vorgabe (Termin, Tier): Termin–Tier richtig (0..* zu 1), Klasse
    /// "Erinnerung" mit zwei von drei Attributen und der Methode, ihre Beziehung zum Termin mit falscher Multiplizitaet (1 statt 0..*).
    /// </summary>
    internal static EchtBaukasten ProbeKlasse(EchtTeil teil)
    {
        var bau = EchtBaukasten.Neu(EchtZeichnung.Klasse, teil.Antwort.Vorgabe);
        bau.Verbinden("termin", "tier", "assoziation");
        bau.MultSetzen("termin", "tier", amVon: true, "0..*");
        bau.MultSetzen("termin", "tier", amVon: false, "1");
        var er = bau.Setzen("klasse", "termin")!;
        bau.Verschieben(er, 0, 2);
        bau.Beschriften(er, "Erinnerung");
        foreach (var (zeile, methode) in new[] { ("- kanal: String", false), ("- zeitpunkt: int", false), ("+ senden(): boolean", true) })
        {
            var n = bau.ZeileHinzufuegen(er, methode)!.Value;
            bau.ZeileSetzen(er, methode, n, zeile);
        }
        bau.Verbinden(er, "termin", "assoziation");
        bau.MultSetzen(er, "termin", amVon: true, "1");
        bau.MultSetzen(er, "termin", amVon: false, "1");
        return bau;
    }

    /// <summary>
    /// A 1.8.0: Probezeichnung zu ae_b1_06 4a auf der Vorgabe (Grenze, Kunde, "Rad ausleihen"): «include» zu "Anmelden" richtig,
    /// «extend» in falscher Richtung (Rueckgabe zu Schaden), Abokunde mit Generalisierung richtig; Kundendienst fehlt.
    /// </summary>
    internal static EchtBaukasten ProbeUseCase(EchtTeil teil)
    {
        var bau = EchtBaukasten.Neu(EchtZeichnung.UseCase, teil.Antwort.Vorgabe);
        string Fall(string typ, string text, int x, int y)
        {
            var id = bau.Setzen(typ)!;
            bau.Verschieben(id, x, y);
            bau.Beschriften(id, text);
            return id;
        }
        var anmelden = Fall("anwendungsfall", "Anmelden", 4, 0);
        var rueckgabe = Fall("anwendungsfall", "Rad zurückgeben", 2, 2);
        var schaden = Fall("anwendungsfall", "Schaden melden", 4, 2);
        var abo = Fall("akteur", "Abokunde", 0, 4);
        var verwalten = Fall("anwendungsfall", "Abo verwalten", 2, 4);
        bau.Verbinden("ausleihen", anmelden, "include");
        bau.Verbinden("kunde", rueckgabe, "assoziation");
        bau.Verbinden(rueckgabe, schaden, "extend");
        bau.Verbinden(abo, "kunde", "generalisierung");
        bau.Verbinden(abo, verwalten, "assoziation");
        return bau;
    }

    internal static EchtBaukasten ProbeEr(EchtTeil teil)
    {
        // Pruefung 2026 (L-A, Bitte von Thread L): auf ae_b1_07 Aufgabe 3 a (Vorgabe Halter "besitzt" Tier); teils richtig
        // (erhält 1 : n, Behandlung mit Schluessel), teils falsch (besitzt m statt n am Tier)
        var bau = EchtBaukasten.Neu(EchtZeichnung.Er, teil.Antwort.Vorgabe);
        var erhaelt = bau.Setzen("beziehung", "tier")!;
        bau.Verschieben(erhaelt, 3, 5);
        bau.Beschriften(erhaelt, "erhält");
        var beh = bau.Setzen("entitaet", erhaelt)!;
        bau.Verschieben(beh, 5, 5);
        bau.Beschriften(beh, "Behandlung");
        var nr = bau.Setzen("attribut", beh)!;
        bau.Verschieben(nr, 6, 4);
        bau.Beschriften(nr, "Behandlungsnummer");
        bau.Schluessel(nr, true);
        bau.Verbinden(nr, beh);
        bau.Verbinden(erhaelt, "tier");
        bau.Verbinden(erhaelt, beh);
        bau.Kardinalitaet(erhaelt, "tier", "1");
        bau.Kardinalitaet(erhaelt, beh, "n");
        bau.Kardinalitaet("besitzt", "halter", "1");
        bau.Kardinalitaet("besitzt", "tier", "m");
        return bau;
    }

    /// <summary>
    /// Probesatz der Welle-2-Ansichten (Netzplan- und Monitor-Anlage, Zeichenaufgabe mit Vorgabe, Musterbild): bis zum Zusammenbau
    /// Pruefung 2026 war es si_b1_01 (geloescht, Loeschliste S1), jetzt der bleibende Satz alle_ap1_06 (Netzplan Anlage 2 zu Aufgabe 2,
    /// Monitor Anlage 4 zu Aufgabe 4, UML mit Vorgabe in Aufgabe 4).
    /// </summary>
    internal const string ProbeW2Kennung = "alle_ap1_06";

    /// <summary>Probesatz des ER-Baukastens (vorher si_b1_01): ae_b1_07, Aufgabe 3 a ER mit Vorgabe (Entitaet "halter" fest).</summary>
    internal const string ProbeErKennung = "ae_b1_07";

    /// <summary>Feste Entitaet der Vorgabe im ER-Probesatz (Start-Test: muss fest sein, das Eigene nicht).</summary>
    internal const string ProbeErFest = "halter";

    /// <summary>Kleines erfundenes UML-Aktivitaetsdiagramm (Stoerungsannahme) nur fuer den Start ohne Bedienung.</summary>
    internal const string ProbeUml = """
        {"art": "uml", "elemente": [
          {"id": "s", "typ": "start", "x": 1, "y": 0},
          {"id": "a1", "typ": "aktion", "text": "Störungsmeldung aufnehmen", "x": 1, "y": 1},
          {"id": "v", "typ": "verzweigung", "x": 1, "y": 2},
          {"id": "a2", "typ": "aktion", "text": "Bereitschaft anrufen", "x": 0, "y": 3},
          {"id": "a3", "typ": "aktion", "text": "Ticket mit Priorität „normal“ anlegen", "x": 2, "y": 3},
          {"id": "z", "typ": "zusammenfuehrung", "x": 1, "y": 4},
          {"id": "a4", "typ": "aktion", "text": "Rückmeldung an die Station", "x": 1, "y": 5},
          {"id": "e", "typ": "ende", "x": 1, "y": 6}],
         "verbindungen": [
          {"von": "s", "nach": "a1"}, {"von": "a1", "nach": "v"},
          {"von": "v", "nach": "a2", "text": "[dringend]"}, {"von": "v", "nach": "a3", "text": "[sonst]"},
          {"von": "a2", "nach": "z"}, {"von": "a3", "nach": "z"}, {"von": "z", "nach": "a4"}, {"von": "a4", "nach": "e"}]}
        """;
}
