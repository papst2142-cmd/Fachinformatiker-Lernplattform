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

    /// <summary>Modell der Karte beim letzten Fuellen (der Ring „Du“ liest daraus die Stelle der Figur).</summary>
    private KarteModell? _karteJetzt;

    /// <summary>Kartenbild des Reiters (fuer das Neuzeichnen des Rings „Du“).</summary>
    private Control? _karteBild;

    /// <remarks>
    /// A 1.67.10 (Weisung GU-45bv Punkt 9): die Teile des Reiters (Hinweis, Bild, Legende, Stadtteile, je Ort ein Eintrag) tragen
    /// ihren Stand; beim Oeffnen wird nur neu gebaut, was sich geaendert hat. Das Bild der Stadt aendert sich nur mit Stadt, Aufgaben
    /// und Schrift (Stand = alle Formen ausser dem Ring „Du“ bei einer festen Breite); der Ring wird bei jedem Oeffnen neu gezeichnet.
    /// </remarks>
    partial void KarteReiterFuellen(HandySeite seite, Action schliessen, ref bool gefuellt)
    {
        if (_kern?.Spiel is not { } spiel)
        {
            return;
        }
        // Welle Ruckeln 2 wie die App: die Zeiten zu Fuss und mit dem Bus schon beim Oeffnen rechnen
        spiel.BusZeitenVorbereiten();
        var m = new KarteModell(spiel, Questlog.Offen(spiel));
        _karteJetzt = m;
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
        var teile = new List<HandyTeil>();
        void Zeichne(M.Control c) => teile.Add(new HandyTeil(HandyStand.Von(c), () => TafelZeichnen(c)));
        Zeichne(new M.TextBlock { Text = KarteModell.Hinweis, Groesse = 12 });
        // Stand des Bilds: alle Formen ohne den Ring „Du“ bei fester Breite 100, dazu Massstab und Schrift
        var stadt = m.Zeichnung(100, schrift);
        stadt.RemoveRange(stadt.Count - KarteModell.DuAnzahl, KarteModell.DuAnzahl);
        teile.Add(new HandyTeil(string.Create(CultureInfo.InvariantCulture, $"karte {punkt} {schrift} {m.BildName}\n") + HandyStand.Von(stadt), () =>
        {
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
                var bild = KarteBildErzeugen(m, breite, schrift, punkt, HudFarbe("card_alt"), Hin, spiel.WegVorbereiten, () => _karteJetzt ?? m);
                _karteBild = bild;
                huelle.AddChild(bild);
                huelle.CustomMinimumSize = new Vector2(0, bild.CustomMinimumSize.Y);
            };
            return huelle;
        }));
        var legende = string.Join("|", m.Legende.Select(l => l.Zeichen + "=" + l.Text));
        teile.Add(new HandyTeil(string.Create(CultureInfo.InvariantCulture, $"legende {punkt} {schrift} {legende}"),
            () => KarteLegendeErzeugen(m, schrift, punkt, TafelFarbe("text"), SchriftArt(false))));
        if (m.Stadtteile is { } stadtteile)
        {
            Zeichne(new M.TextBlock { Text = stadtteile, Groesse = 12 });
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
            // der Knopf traegt die Kennung des Orts (Name ist der Vorlesetext): in den Stand, damit nie ein Knopf zum falschen Ort bleibt
            teile.Add(new HandyTeil("ort " + id + " " + HandyStand.Von(teil), () => TafelZeichnen(teil)));
        }
        seite.Abgleichen(teile);
        // die Figur kann seit dem letzten Oeffnen woanders stehen: nur den Ring neu zeichnen
        KarteDuNeu(_karteBild);
        gefuellt = true;
    }
}
