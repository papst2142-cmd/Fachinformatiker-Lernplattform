using System.Text.Json.Nodes;
using Godot;
using Json = Lernplattform.Core.Pruefung.Json;
using Lernplattform.Core.Design;
using Lernplattform.Core.Inhalte;
using Lernplattform.Core.Pruefung;
using Lernplattform.Core.Pruefung.Echt;
using Lernplattform.Core.Texte;
using Lernplattform.Programm;

namespace Lernplattform.GodotLernen.Seiten;

/// <summary>
/// U3 (GU 72): Art "Prüfung" im Pruefungstrainer wie Views/KlausurTeil der App: Rahmen fuer die Pruefung im echten Format
/// (<see cref="EchtFormatTeil"/>) und die Uebersicht nach einer Pruefung (Ergebnis „Ganze AP2 am Stück“, „Letzte Prüfungen“ mit
/// alter Form, Gesamtergebnis nur aus dem Format 2026, „Zurück zu Prüfen“).
/// </summary>
internal sealed class KlausurTeil
{
    private readonly Palette _p;
    private readonly VBoxContainer _koerper = AppStil.Stapel(14);
    private readonly EchtFormatTeil _echt;

    public KlausurTeil(Palette p, Node wirt)
    {
        _p = p;
        _koerper.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        _echt = new EchtFormatTeil(p, wirt, _koerper, Leeren, () => AuswahlZeigen(), () => false);
    }

    public Control Teil => _koerper;

    /// <summary>Vor dem Verwerfen der Seite festhalten.</summary>
    public void Abmelden() => Verbergen();

    /// <summary>Laeuft eine Pruefung im echten Format (auch in der Bewertung)?</summary>
    public bool Laeuft => _echt.Laeuft;

    private static Fachrichtung Fachrichtung => Fachrichtung.Nach(Zustand.Sicht);

    private Color F(string n) => AppStil.F(_p, n);

    private void Leeren()
    {
        _echt.Geleert();
        foreach (var c in _koerper.GetChildren())
        {
            _koerper.RemoveChild(c);
            c.QueueFree();
        }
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

    /// <summary>K4 der App: Uebersicht nach einer Pruefung (Ergebnis am Stück, Letzte Prüfungen, Gesamtergebnis, Zurück zu Prüfen).</summary>
    private void AuswahlZeigen((Fachrichtung Fachrichtung, List<KlausurEintrag> Verlauf, double? Projekt)? probe = null)
    {
        Leeren();
        var fachrichtung = probe?.Fachrichtung ?? Fachrichtung;
        if (probe is null && _echt.AmStueckErgebnisKarte() is { } amStueck)
        {
            _koerper.AddChild(amStueck);
        }
        foreach (var fehler in _echt.FehlerKarten(fachrichtung))
        {
            _koerper.AddChild(fehler);
        }
        var verlauf = probe?.Verlauf ?? Gesamtstand.Verlauf(Zustand.Lernstand);
        _koerper.AddChild(VerlaufKarte(verlauf));
        var projekt = probe is { } p ? p.Projekt
            : Gesamtstand.Projektschaetzung(Zustand.Schreiber.ProjektFelder(), Json.Text(Zustand.Werte[Gesamtstand.AktivSchluessel]));
        _koerper.AddChild(GesamtKarte(fachrichtung, verlauf, projekt));
        if (ZurPruefen is { } zurueck)
        {
            var knopf = LernTeile.Knopf(EchtTexte.WisoZurueck, false, _p);
            knopf.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin;
            knopf.Pressed += () => zurueck();
            _koerper.AddChild(Abstand(knopf, 4, 4));
        }
    }

    /// <summary>K4: „Zurück zu Prüfen“ (eingebettet im Pruefungsteil); null = ohne Knopf.</summary>
    internal Action? ZurPruefen { get; set; }

    private PanelContainer VerlaufKarte(List<KlausurEintrag> alle)
    {
        var inhalt = AppStil.Stapel(4);
        if (alle.Count == 0)
        {
            inhalt.AddChild(AppStil.Text(PruefungTexte.KeinePruefung, AppStil.Klein, false, F("muted")));
        }
        foreach (var e in alle.OrderByDescending(e => e.Zeit, StringComparer.Ordinal).Take(10))
        {
            var punkte = e.Punkte ?? 0;
            var alt = EchtArten.AlteForm(e);
            var kurz = Core.Fortschritt.Auswertung.PruefungName(e.Art)?.Kurz ?? e.Art ?? "";
            var name = alt ? kurz + (EchtArten.Abgebrochen(e) ? EchtTexte.AlteFormAbgebrochen : EchtTexte.AlteForm) : kurz;
            var probe = Probe2026.IstProbe(e.Art) ? Probe2026.Angaben(e.Daten) : null;
            if (probe is { } pr)
            {
                name = Beschriftungen.Einsetzen(EchtTexte.ProbeVerlauf, pr.Bereich.Kurz);
            }
            var zeile = new SpaltenZeile(150, 260, 100, 0);
            zeile.AddChild(AppStil.Text(Gesamtstand.Datum(e.Zeit), AppStil.Klein, false, F("muted")));
            zeile.AddChild(AppStil.Text(name, AppStil.Klein, true, F(alt ? "text_dim" : "text")));
            zeile.AddChild(AppStil.Text(probe is { } q ? Beschriftungen.Einsetzen(EchtTexte.ProbePunkte, (int)punkte, q.Hoechst)
                : Beschriftungen.Einsetzen(EchtTexte.AmStueckPunkte, Core.Mathe.PythonRunden.PunkteText(punkte)), AppStil.Klein, false, F("text_soft")));
            zeile.AddChild(probe is not null ? AppStil.Text(EchtTexte.UebungOhneNote, AppStil.Klein, false, F("muted"))
                : AppStil.Text(e.Note ?? "", AppStil.Klein, true, LernTeile.Farbe(_p, Gesamtstand.Notenfarbe(punkte))));
            inhalt.AddChild(zeile);
        }
        if (alle.Any(EchtArten.AlteForm))
        {
            inhalt.AddChild(new LernText(EchtTexte.AlteFormHinweis, AppStil.Klein, false, F("muted")));
        }
        return LernTeile.KopfKarte(_p, PruefungTexte.LetztePruefungen.ToUpperInvariant(), Beschriftungen.Einsetzen(EchtTexte.VerlaufInsgesamt, alle.Count), inhalt);
    }

    /// <summary>overall_card: letzte Pruefung je Bereich plus Projektnote des aktiven Projekts.</summary>
    private PanelContainer GesamtKarte(Fachrichtung fachrichtung, List<KlausurEintrag> verlauf, double? projekt)
    {
        var kachel = Gesamtstand.Kachel(fachrichtung, EchtArten.Gesamt(verlauf), projekt);
        var inhalt = AppStil.Stapel(2);
        inhalt.AddChild(AppStil.Text(string.Join("\n", kachel.Zeilen), AppStil.Klein, false, F("text_soft")));
        if (kachel.Hinweis is { } hinweis)
        {
            inhalt.AddChild(Abstand(AppStil.Text(hinweis, AppStil.Klein, false, F("muted")), 10));
        }
        else
        {
            var ergebnis = kachel.Ergebnis;
            inhalt.AddChild(Abstand(AppStil.Text(kachel.GesamtZeile!, AppStil.Normal, true, F(ergebnis.Bestanden ? "green" : "red")), 10));
            foreach (var regel in ergebnis.Regeln)
            {
                inhalt.AddChild(AppStil.Text(Gesamtstand.Regel(regel), AppStil.Klein, false, F(regel.Ok ? "green" : "red")));
            }
            if (ergebnis.Ergaenzung.Length > 0)
            {
                inhalt.AddChild(Abstand(AppStil.Text(ergebnis.Ergaenzung, AppStil.Klein, false, F("yellow")), 8));
            }
        }
        return LernTeile.KopfKarte(_p, PruefungTexte.Gesamtergebnis, PruefungTexte.Gewichtung, inhalt);
    }

    /// <summary>Margin.Top (und unten) der App als MarginContainer.</summary>
    internal static MarginContainer Abstand(Control c, int oben, int unten = 0)
    {
        var m = new MarginContainer { SizeFlagsHorizontal = c.SizeFlagsHorizontal };
        m.AddThemeConstantOverride("margin_top", oben);
        m.AddThemeConstantOverride("margin_bottom", unten);
        m.AddChild(c);
        return m;
    }

    /// <summary>Ansichten fuer Proben wie KlausurTeil.ProbeNamen der App (Uebersicht SI, AE, DV mit Meldungen; echtes Format folgt).</summary>
    internal static readonly string[] ProbeNamen = ["pruefung/auswahl-si-gesamtergebnis", "pruefung/auswahl-ae-gesperrt", "pruefung/echt-auswahl-dv-fehler"];

    internal const int EchtAb = 2;

    /// <summary>Nur fuer Proben: Ansicht <paramref name="art"/> mit den laengsten Texten zeigen, ohne zu speichern; -1 = wie gespeichert.</summary>
    internal void Probe(int art)
    {
        if (art < 0)
        {
            _echt.ProbeBestand(null);
            Zeigen();
            return;
        }
        if (art == EchtAb)
        {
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

    /// <summary>Echtes Format (Start aus den Pruefungsteilen, Proben).</summary>
    internal EchtFormatTeil Echt => _echt;
}
