using System.Globalization;
using Godot;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Texte;
using Lernplattform.GodotTeil;
using M = Lernplattform.GodotTeil.TafelModell;

namespace Lernplattform.GodotSpiel;

/// <summary>
/// Phase 2, Teil P2-B3 (GP-60/GP-64): Reiter „Karte“ des Spiel-Handys von P2-C2, gefuellt wie <c>SpielSeite.KarteFuellen</c>
/// der App: Hinweis, Kartenbild (Antippen = Handy zu, Figur geht los), Legende, Stadtteile, je Ort ein Knopf (betont mit Aufgabe),
/// „Aufgabe wartet“, „Du bist hier“ und „Mit dem Bus“, wo der Bus schneller ist. Haken aus P2-D (Haupt.Quest.cs).
/// </summary>
public partial class Haupt
{
    private (float X, float Z, long Uhr, string Ort, bool Frei)? _busStelle;

    private (float X, float Z, long Uhr, string Ort, bool Frei)? _busStelleVorbereitet;

    /// <summary>
    /// P12-902 (3): bleibt die Figur stehen (zwei Bilder gleiche Stelle, kein Weg), die Zeiten zu Fuss / mit dem Bus fuer den
    /// Reiter „Karte“ einmal im Hintergrund rechnen (<see cref="Core.Spiel.Probe.StadtSpiel.BusZeitenVorbereiten"/>, gleiche Rechnung, gleiches
    /// Ergebnis). Bis A 1.62.0 begann sie erst beim Antippen von „Karte“ und das erste Oeffnen wartete im Oberflaechen-Faden auf sie
    /// (im Container 493 ms). Ohne neuen Speicher je Bild (Wertetupel), je Stelle nur einmal.
    /// </summary>
    private void BusVorabTakt()
    {
        if (_kern?.Spiel is not { } spiel || spiel.Linie is null || spiel.Geht)
        {
            _busStelle = null;
            return;
        }
        var stelle = (spiel.FigurX, spiel.FigurZ, spiel.Jetzt.Uhr, spiel.Jetzt.Ort, spiel.ImFreien && !spiel.ImInnenraum);
        if (_busStelle != stelle)
        {
            _busStelle = stelle;
            return;
        }
        if (_busStelleVorbereitet != stelle)
        {
            _busStelleVorbereitet = stelle;
            spiel.BusZeitenVorbereiten();
        }
    }

    partial void KarteReiterFuellen(VBoxContainer inhalt, Action schliessen, ref bool gefuellt)
    {
        if (_kern?.Spiel is not { } spiel)
        {
            return;
        }
        // Welle Ruckeln 2 wie die App: die Zeiten zu Fuss und mit dem Bus schon beim Oeffnen rechnen
        spiel.BusZeitenVorbereiten();
        var m = new KarteModell(spiel, Questlog.Offen(spiel));
        var schrift = (float)M.Schrift.Faktor;
        var punkt = TafelMassstab;
        void Hin(string id)
        {
            schliessen();
            KarteModell.Ausfuehren(spiel, id, null);
        }
        void MitBus(string id)
        {
            schliessen();
            KarteModell.Ausfuehren(spiel, null, id);
        }
        Zeichne(new M.TextBlock { Text = KarteModell.Hinweis, Groesse = 12 });
        // das Bild nimmt die ganze Breite des Reiters (wie HorizontalAlignment Stretch), Hoehe nach der Stadt
        // A 1.59.1 (P12-866): die Huelle laesst den Finger zur Rolle durch (Vorgabe von Control waere Stop)
        var huelle = new Control { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, MouseFilter = Control.MouseFilterEnum.Pass };
        var breiteJetzt = -1f;
        huelle.Resized += () =>
        {
            var breite = huelle.Size.X / punkt;
            if (Math.Abs(breite - breiteJetzt) < 0.5f || breite < 10)
            {
                return;
            }
            breiteJetzt = breite;
            foreach (var alt in huelle.GetChildren())
            {
                alt.QueueFree();
            }
            var bild = KarteBildErzeugen(m, breite, schrift, punkt, Hin, spiel.WegVorbereiten);
            huelle.AddChild(bild);
            huelle.CustomMinimumSize = new Vector2(0, bild.CustomMinimumSize.Y);
        };
        inhalt.AddChild(huelle);
        inhalt.AddChild(KarteLegendeErzeugen(m, schrift, punkt, TafelFarbe("text"), SchriftArt(false)));
        if (m.Stadtteile is { } teile)
        {
            Zeichne(new M.TextBlock { Text = teile, Groesse = 12 });
        }
        foreach (var e in m.Eintraege)
        {
            var id = e.Id;
            var teil = new M.StackPanel { Spacing = 4 };
            var knopf = M.Bau.Knopf(e.Knopf, () => Hin(id), e.Aufgabe ? "primary" : "ghost");
            knopf.HorizontalAlignment = M.HorizontalAlignment.Left;
            knopf.Name = e.Vorlesen;
            teil.Children.Add(knopf);
            if (e.Aufgabe)
            {
                teil.Children.Add(new M.TextBlock { Text = KarteTexte.AufgabeWartet, Groesse = 12, Farbe = "muted" });
            }
            if (e.Hier)
            {
                teil.Children.Add(new M.TextBlock { Text = KarteTexte.HierBistDu, Groesse = 12, Farbe = "muted" });
            }
            if (e.BusZeiten is { } zeiten)
            {
                teil.Children.Add(new M.TextBlock { Text = zeiten, Groesse = 12 });
                var bus = M.Bau.Knopf(SpielProbeTexte.MitDemBus, () => MitBus(id), "ghost");
                bus.HorizontalAlignment = M.HorizontalAlignment.Left;
                bus.Name = e.BusVorlesen;
                teil.Children.Add(bus);
            }
            Zeichne(teil);
        }
        gefuellt = true;

        void Zeichne(M.Control c)
        {
            if (TafelZeichnen(c) is { } g)
            {
                inhalt.AddChild(g);
            }
        }
    }
}
