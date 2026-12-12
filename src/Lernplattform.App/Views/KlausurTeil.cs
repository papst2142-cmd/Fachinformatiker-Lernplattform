using System.Text.Json.Nodes;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Lernplattform.Core.Inhalte;
using Lernplattform.Core.Pruefung;
using Lernplattform.Core.Pruefung.Echt;
using Lernplattform.Core.Texte;
using Lernplattform.Design;
using Lernplattform.Programm;

namespace Lernplattform.Views;

/// <summary>
/// Art "Prüfung" im Pruefungstrainer: Rahmen fuer die Pruefung im echten Format (<see cref="EchtFormatTeil"/>, laufende Pruefung,
/// Bewertung, Ergebnis) und die Uebersicht nach einer Pruefung (K4: Ergebnis „Ganze AP2 am Stück“, „Letzte Prüfungen“ mit alter
/// Form, Gesamtergebnis nur aus dem Format 2026, „Zurück zu Prüfen“). Pruefung 2026 (Weisung L-06/L-08, Nico): die alte
/// Probeklausur (vier gezogene Fallaufgaben mit Selbstbewertung nach Kriterien, WiSo-Probeklausur) ist entfernt; ein offener Lauf
/// der alten Form wird beim ersten Start beendet (<see cref="AlteKlausur"/>, Aufruf in <see cref="Zustand"/>).
/// </summary>
public sealed class KlausurTeil
{
    private readonly StackPanel _koerper = new() { Spacing = 14 };
    private readonly EchtFormatTeil _echt;

    public KlausurTeil()
    {
        // eine Pruefung im echten Format zeichnet in denselben Koerper; eine alte Probeklausur kann nicht mehr laufen
        _echt = new EchtFormatTeil(_koerper, Leeren, () => AuswahlZeigen(), () => false);
        Zustand.BeimBeenden += Verbergen;      // Antworten des echten Formats beim Beenden festhalten
    }

    public Control Teil => _koerper;

    /// <summary>Phase 9 W2: vor dem Verwerfen der Seite (Wechsel der Fachrichtung) festhalten und abmelden.</summary>
    public void Abmelden()
    {
        Verbergen();
        Zustand.BeimBeenden -= Verbergen;
    }

    /// <summary>Laeuft eine Pruefung im echten Format (auch in der Bewertung)?</summary>
    public bool Laeuft => _echt.Laeuft;

    private Fachrichtung Fachrichtung => Fachrichtung.Nach(Zustand.Sicht);    // Phase 9 W2: gezeigte Sicht (gleich der gespeicherten Wahl)

    // -- Allgemein ----------------------------------------------------------------------------

    private void Leeren()
    {
        _echt.Geleert();
        _koerper.Children.Clear();
    }

    /// <summary>Laufende Pruefung im echten Format fortsetzen, sonst die Uebersicht zeigen.</summary>
    public void Zeigen()
    {
        if (!_echt.Zeigen())
        {
            AuswahlZeigen();
        }
    }

    /// <summary>Eingaben des echten Formats festhalten, Uhr anhalten.</summary>
    public void Verbergen() => _echt.Verbergen();

    // -- Auswahl ------------------------------------------------------------------------------

    /// <summary>
    /// Pruefung 2026, K4 (Weisung L-18, Entwurf L-07 woertlich): Uebersicht nach einer Pruefung: oben das Ergebnis „Ganze AP2 am
    /// Stück“ (falls eben abgeschlossen), dann „Letzte Prüfungen“ (alle, alte Form markiert), das Gesamtergebnis nur aus dem Format
    /// 2026 und „Zurück zu Prüfen“. Gestartet wird nur noch im Pruefungsteil (AP1/AP2, Reiter „Prüfen“).
    /// </summary>
    /// <param name="probe">Nur Start ohne Bedienung: Fachrichtung, Verlauf und Projektnote statt der gespeicherten.</param>
    private void AuswahlZeigen((Fachrichtung Fachrichtung, List<KlausurEintrag> Verlauf, double? Projekt)? probe = null)
    {
        Leeren();
        var fachrichtung = probe?.Fachrichtung ?? Fachrichtung;
        if (probe is null && _echt.AmStueckErgebnisKarte() is { } amStueck)
        {
            _koerper.Children.Add(amStueck);
        }
        foreach (var fehler in _echt.FehlerKarten(fachrichtung))
        {
            _koerper.Children.Add(fehler);
        }
        var verlauf = probe?.Verlauf ?? Gesamtstand.Verlauf(Zustand.Lernstand);
        _koerper.Children.Add(VerlaufKarte(verlauf));
        var projekt = probe is { } p ? p.Projekt
            : Gesamtstand.Projektschaetzung(Zustand.Schreiber.ProjektFelder(), Json.Text(Zustand.Werte[Gesamtstand.AktivSchluessel]));
        _koerper.Children.Add(GesamtKarte(fachrichtung, verlauf, projekt));
        if (ZurPruefen is { } zurueck)
        {
            var knopf = LernTeile.Knopf(EchtTexte.WisoZurueck, false);
            knopf.HorizontalAlignment = HorizontalAlignment.Left;
            knopf.Margin = new Thickness(0, 4);
            knopf.Click += (_, _) => zurueck();
            _koerper.Children.Add(knopf);
        }
    }

    /// <summary>K4: „Zurück zu Prüfen“ (eingebettet im Pruefungsteil, gesetzt von <see cref="TrainerSeite"/>); null = ohne Knopf.</summary>
    internal Action? ZurPruefen { get; set; }

    /// <summary>K4 (Entwurf L-07): alle Pruefungen, neueste oben, alte Form gedimmt und markiert, darunter die Erklaerung.</summary>
    private static Border VerlaufKarte(List<KlausurEintrag> alle)
    {
        var inhalt = new StackPanel { Spacing = 4 };
        if (alle.Count == 0)
        {
            inhalt.Children.Add(Schrift.Text(PruefungTexte.KeinePruefung, "Klein", FontWeight.Normal, "Pinsel.muted"));
        }
        foreach (var e in alle.OrderByDescending(e => e.Zeit, StringComparer.Ordinal).Take(10))
        {
            var punkte = e.Punkte ?? 0;
            var alt = EchtArten.AlteForm(e);
            var kurz = Core.Fortschritt.Auswertung.PruefungName(e.Art)?.Kurz ?? e.Art ?? "";
            var name = alt ? kurz + (EchtArten.Abgebrochen(e) ? EchtTexte.AlteFormAbgebrochen : EchtTexte.AlteForm) : kurz;
            // P12-802 (Abnahmesatz 3): „Probeklausur · <Bereich> · <Punkte> von <Hoechst> · ohne Note“
            var probe = Probe2026.IstProbe(e.Art) ? Probe2026.Angaben(e.Daten) : null;
            if (probe is { } p)
            {
                name = Beschriftungen.Einsetzen(EchtTexte.ProbeVerlauf, p.Bereich.Kurz);
            }
            // F-K4-1 (L-23): Spalten nie breiter als die Zeile, lange Namen brechen um (Handy, Schrift 200 %)
            inhalt.Children.Add(new SpaltenZeile(150, 260, 100, 0)
            {
                Children =
                {
                    Schrift.Text(Gesamtstand.Datum(e.Zeit), "Klein", FontWeight.Normal, "Pinsel.muted"),
                    Schrift.Text(name, "Klein", FontWeight.Bold, alt ? "Pinsel.text_dim" : "Pinsel.text"),
                    Schrift.Text(probe is { } q ? Beschriftungen.Einsetzen(EchtTexte.ProbePunkte, (int)punkte, q.Hoechst)
                        : Beschriftungen.Einsetzen(EchtTexte.AmStueckPunkte, Core.Mathe.PythonRunden.PunkteText(punkte)), "Klein",
                        FontWeight.Normal, "Pinsel.text_soft"),
                    probe is not null ? Schrift.Text(EchtTexte.UebungOhneNote, "Klein", FontWeight.Normal, "Pinsel.muted")
                        : Schrift.Text(e.Note ?? "", "Klein", FontWeight.Bold, LernTeile.Pinsel(Gesamtstand.Notenfarbe(punkte))),
                },
            });
        }
        if (alle.Any(EchtArten.AlteForm))
        {
            inhalt.Children.Add(new LernText(EchtTexte.AlteFormHinweis, "Klein", FontWeight.Normal, "Pinsel.muted"));
        }
        return Karte(PruefungTexte.LetztePruefungen.ToUpperInvariant(), Beschriftungen.Einsetzen(EchtTexte.VerlaufInsgesamt, alle.Count), inhalt);
    }

    /// <summary>overall_card: letzte Pruefung je Bereich plus Projektnote des aktiven Projekts.</summary>
    private static Border GesamtKarte(Fachrichtung fachrichtung, List<KlausurEintrag> verlauf, double? projekt)
    {
        var kachel = Gesamtstand.Kachel(fachrichtung, EchtArten.Gesamt(verlauf), projekt);     // Pruefung 2026 (L-18 Frage 2 = a): nur Format 2026
        var inhalt = new StackPanel { Spacing = 2 };
        inhalt.Children.Add(Schrift.Text(string.Join("\n", kachel.Zeilen), "Klein", FontWeight.Normal, "Pinsel.text_soft"));
        if (kachel.Hinweis is { } hinweis)
        {
            inhalt.Children.Add(Abstand(Schrift.Text(hinweis, "Klein", FontWeight.Normal, "Pinsel.muted"), 10));
        }
        else
        {
            var ergebnis = kachel.Ergebnis;
            var farbe = ergebnis.Bestanden ? "Pinsel.green" : "Pinsel.red";
            inhalt.Children.Add(Abstand(Schrift.Text(kachel.GesamtZeile!, "Normal", FontWeight.Bold, farbe), 10));
            foreach (var regel in ergebnis.Regeln)
            {
                inhalt.Children.Add(Schrift.Text(Gesamtstand.Regel(regel), "Klein", FontWeight.Normal, regel.Ok ? "Pinsel.green" : "Pinsel.red"));
            }
            if (ergebnis.Ergaenzung.Length > 0)
            {
                inhalt.Children.Add(Abstand(Schrift.Text(ergebnis.Ergaenzung, "Klein", FontWeight.Normal, "Pinsel.yellow"), 8));
            }
        }
        return Karte(PruefungTexte.Gesamtergebnis, PruefungTexte.Gewichtung, inhalt);
    }

    /// <summary>
    /// Ansichten fuer die Layoutpruefung (ohne Speichern): Uebersicht SI mit Gesamtergebnis, Uebersicht AE, Uebersicht DV mit
    /// Meldungen der Ladepruefung, danach die Ansichten des echten Formats. Pruefung 2026: die Ansichten der alten Probeklausur
    /// (Lauf, WiSo, Bewertung, Ergebnis, nicht gespeichert) sind mit ihr entfernt.
    /// </summary>
    internal static readonly string[] ProbeNamen =
    [
        "pruefung/auswahl-si-gesamtergebnis", "pruefung/auswahl-ae-gesperrt",
        "pruefung/echt-auswahl-dv-fehler", .. EchtFormatTeil.ProbeNamen,
    ];

    /// <summary>Nummer der Uebersicht DV mit Meldungen in <see cref="ProbeNamen"/>; danach folgen die Ansichten des echten Formats.</summary>
    internal const int EchtAb = 2;

    /// <summary>
    /// Nur fuer den Start ohne Bedienung: Ansicht <paramref name="art"/> (siehe <see cref="ProbeNamen"/>)
    /// mit den laengsten Texten zeigen, ohne zu speichern und ohne laufende Uhr; -1 = wieder wie gespeichert.
    /// </summary>
    internal void Probe(int art)
    {
        if (art < 0)
        {
            _echt.ProbeBestand(null);
            Zeigen();       // wieder wie gespeichert (Probe aus)
            return;
        }
        if (art == EchtAb)
        {
            // A 0.76.0: FIDV mit einer Meldung der Ladepruefung je Bereich (nie still leer, P12-261); seit A 0.86.0 hat FIDV eigene
            // Saetze, die Probe nimmt sie heraus: ein Bereich ohne Saetze zeigt weiter den Platzhalter mit der Meldung
            _echt.ProbeBestand(new EchtBestand([.. Zustand.EchtBestand.Saetze.Where(s => s.Fachrichtung != "dv")], [new(EchtSaetze.Datei, ProbeFehler),
                new("dv_b2_01", "Aufgabe 3 c): 7 Punkte bei 2 Angabe(n) passen nicht zur Regel (Beschreiben/Erläutern: 1 bis 2 Angaben, 2 bis 3 Punkte je Angabe)")]));
            AuswahlZeigen((Fachrichtung.Nach("dv"), ProbeVerlauf(), null));
            _echt.ProbeBestand(null);
            return;
        }
        if (art > EchtAb)
        {
            _echt.Probe(art - EchtAb - 1);
            return;
        }
        AuswahlZeigen(art == 0 ? (Fachrichtung.Nach("si"), ProbeVerlauf(), 66.5) : (Fachrichtung.Nach("ae"), ProbeVerlauf(), null));
    }

    /// <summary>
    /// Nur Start-Test (A 0.85.0, Weisung P12-291): Auswahl wie <see cref="Probe"/> 1 (ohne Speichern, ohne Uhr), aber fuer die
    /// Fachrichtung <paramref name="fachrichtung"/>; keine eigene Layout-Ansicht (dieselbe Auswahl wie FIAE in Ansicht 1).
    /// </summary>
    internal void ProbeAuswahl(string fachrichtung) => AuswahlZeigen((Fachrichtung.Nach(fachrichtung), ProbeVerlauf(), null));

    private static List<KlausurEintrag> ProbeVerlauf()
    {
        var werte = new (string Art, double Punkte)[]
        {
            ("wiso", 81.7), ("netzwerke", 55), ("konzeption", 41), ("ap1", 72.5), ("wiso", 100), ("netzwerke", 29), ("konzeption", 92),
            ("ap1", 0), ("wiso", 49.9), ("echt_ap1", 67), ("echt_datenqualitaet", 12), ("echt_ap1", 100),
        };
        return [.. werte.Select((w, i) => new KlausurEintrag(string.Create(System.Globalization.CultureInfo.InvariantCulture,
            $"2026-10-{28 - i:00} 23:{59 - i:00}:05"), w.Art, w.Punkte, Core.Lernen.Trainer.Note(w.Punkte), new JsonObject(), null))];
    }

    private const string ProbeFehler = "Format 2 ist neuer als dieses Programm (kennt Format 1); bitte das Programm aktualisieren";

    /// <summary>Probe des echten Formats (Messpunkte, Bedienprobe).</summary>
    internal EchtFormatTeil Echt => _echt;

    // -- Bausteine ----------------------------------------------------------------------------

    /// <summary>Card(title, subtitle): Titel, Untertitel, Inhalt.</summary>
    private static Border Karte(string titel, string untertitel, Control inhalt) =>
        Schrift.KopfKarte(titel, untertitel, inhalt);   // A 0.12.2: Kartenkopf wie ui.Card

    private static Border Zeile(Control inhalt, string flaeche, Thickness innen) => new Border
    {
        Child = inhalt,
        Padding = innen,
        Margin = new Thickness(0, 10, 0, 0),
        CornerRadius = new CornerRadius(12),
        BorderThickness = new Thickness(1),
    }.Farbe(Border.BackgroundProperty, flaeche).Farbe(Border.BorderBrushProperty, "Pinsel.border");

    private static T Abstand<T>(T element, double oben) where T : Control
    {
        element.Margin = new Thickness(0, oben, 0, 0);
        return element;
    }

    private static TextBlock Mitte(TextBlock text, Thickness rand)
    {
        text.VerticalAlignment = VerticalAlignment.Center;
        text.Margin = rand;
        return text;
    }
}

/// <summary>
/// Wie <see cref="TitelUndWert"/> (rechts daneben, solange links mindestens <c>mindestens</c> x
/// Schriftfaktor bleiben), aber untereinander bekommt das rechte Element die ganze Breite: ein
/// Knopf bricht dann um, statt aus der Karte zu ragen.
/// </summary>
internal sealed class NebenOderUnter(double mindestens, double abstand = 10) : Panel
{
    private bool Nebeneinander(double breite, double rechts) =>
        double.IsInfinity(breite) || breite - rechts - abstand >= mindestens * Schrift.Faktor;

    protected override Size MeasureOverride(Size verfuegbar)
    {
        Children[1].Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        var rechts = Children[1].DesiredSize;
        if (Nebeneinander(verfuegbar.Width, rechts.Width))
        {
            var rest = double.IsInfinity(verfuegbar.Width) ? double.PositiveInfinity : verfuegbar.Width - rechts.Width - abstand;
            Children[0].Measure(new Size(rest, double.PositiveInfinity));
            var links = Children[0].DesiredSize;
            return new Size(double.IsInfinity(verfuegbar.Width) ? links.Width + abstand + rechts.Width : verfuegbar.Width,
                Math.Max(links.Height, rechts.Height));
        }
        Children[0].Measure(new Size(verfuegbar.Width, double.PositiveInfinity));
        Children[1].Measure(new Size(verfuegbar.Width, double.PositiveInfinity));
        return new Size(verfuegbar.Width, Children[0].DesiredSize.Height + 8 + Children[1].DesiredSize.Height);
    }

    protected override Size ArrangeOverride(Size endgroesse)
    {
        Children[1].Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        var rechts = Children[1].DesiredSize;
        if (Nebeneinander(endgroesse.Width, rechts.Width))
        {
            Children[0].Arrange(new Rect(0, 0, Math.Max(0, endgroesse.Width - rechts.Width - abstand), endgroesse.Height));
            Children[1].Arrange(new Rect(endgroesse.Width - rechts.Width, Math.Max(0, (endgroesse.Height - rechts.Height) / 2),
                rechts.Width, rechts.Height));
            return endgroesse;
        }
        Children[0].Measure(new Size(endgroesse.Width, double.PositiveInfinity));
        Children[1].Measure(new Size(endgroesse.Width, double.PositiveInfinity));
        var oben = Children[0].DesiredSize.Height;
        Children[0].Arrange(new Rect(0, 0, endgroesse.Width, oben));
        Children[1].Arrange(new Rect(0, oben + 8, Math.Min(endgroesse.Width, Children[1].DesiredSize.Width), Children[1].DesiredSize.Height));
        return endgroesse;
    }
}

/// <summary>
/// Pruefung 2026 (Weisung L-23, Fund F-K4-1): Zeile mit Spalten fester Grundbreite (x Schriftfaktor) wie ein WrapPanel mit
/// <c>Breite</c>, aber keine Spalte wird breiter als die Zeile: ein langer Text bricht in seiner Spalte um, statt ueber den
/// Kasten hinauszuragen. Passt die naechste Spalte nicht mehr daneben, beginnt sie eine neue Zeile.
/// </summary>
internal sealed class SpaltenZeile(params double[] breiten) : Panel
{
    private readonly List<Rect> _plaetze = [];

    private bool Fest(int i) => i < breiten.Length && breiten[i] > 0;

    /// <summary>Breite der Spalte: feste Grundbreite x Schriftfaktor, hoechstens die verfuegbare Breite (ohne feste Breite: die verfuegbare).</summary>
    private double Spalte(int i, double verfuegbar) => Fest(i) ? Math.Min(breiten[i] * Schrift.Faktor, verfuegbar) : verfuegbar;

    private Size Legen(double breite)
    {
        _plaetze.Clear();
        double x = 0, y = 0, zeile = 0, groesste = 0;
        for (var i = 0; i < Children.Count; i++)
        {
            var kind = Children[i];
            var w = Spalte(i, breite);
            kind.Measure(new Size(w, double.PositiveInfinity));
            var platz = Fest(i) && !double.IsInfinity(w) ? w : kind.DesiredSize.Width;
            if (x > 0 && x + platz > breite + 0.5)
            {
                y += zeile;
                x = 0;
                zeile = 0;
                w = Spalte(i, breite);
                kind.Measure(new Size(w, double.PositiveInfinity));
                platz = Fest(i) && !double.IsInfinity(w) ? w : kind.DesiredSize.Width;
            }
            _plaetze.Add(new Rect(x, y, Math.Min(platz, breite), kind.DesiredSize.Height));
            x += platz;
            zeile = Math.Max(zeile, kind.DesiredSize.Height);
            groesste = Math.Max(groesste, x);
        }
        return new Size(double.IsInfinity(breite) ? groesste : Math.Min(groesste, breite), y + zeile);
    }

    protected override Size MeasureOverride(Size verfuegbar) => Legen(verfuegbar.Width);

    protected override Size ArrangeOverride(Size endgroesse)
    {
        Legen(endgroesse.Width);
        for (var i = 0; i < Children.Count; i++)
        {
            Children[i].Arrange(_plaetze[i]);
        }
        return endgroesse;
    }
}
