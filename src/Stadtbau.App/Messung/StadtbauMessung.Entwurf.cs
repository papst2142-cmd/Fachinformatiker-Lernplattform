using System.Diagnostics;
using System.Numerics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Stadtbau;
using Lernplattform.Messung;
using Stadtbau.Core;
using Stadtbau.Oberflaeche;

using Point = Avalonia.Point;

namespace Stadtbau.Messung;

/// <summary>
/// S 0.9.0 (Weisung P12-48): Gebaeude-Editor. Oeffnen bis zum ersten Bild (Messpunkt „Gebaeude entwerfen oeffnen“,
/// einmalig), Teil setzen ueber den Strahl bis zum Bild (Messpunkt „Teil setzen (bis zum Bild)“, wiederholbar, 400 ms),
/// Schatten gruen auf freiem Feld und rot auf belegtem, Probehaus mit 20 Teilen ohne Fund und unter 8 000 Dreiecken, ein
/// roter Fund, ein Finger setzt, zwei Finger zoomen (Gegenprobe mit der alten Auswertung), Speichern als Blueprint, Weiterbauen,
/// Setzen in Stadt 1 (Export gelb gesperrt, Innenraum aus dem Vorschlag ohne Fund) und Grenzen der Gesamtansicht mit dem
/// Probehaus (hoechstens 160 000 Dreiecke, 40 Aufrufe). Layout PC und Tablet, hell und dunkel.
/// </summary>
public static partial class StadtbauMessung
{
    private const string HausName = "Starttest Haus";

    private static async Task EntwurfAsync(Hauptansicht a, Window? f)
    {
        a.NeuAnlegen("Starttest Gebaeude", null);
        await a.AussenGeprueft;
        a.ReiterZeigen(innen: false);
        await GroesseAsync(a, f, Groessen[0].B, Groessen[0].H);
        await BildAsync(a);
        // Entwurf ohne Oberflaeche: derselbe Ablauf wie im Editor des 3D-Fensters (dort misst die Probe --entwurfprobe)
        var e = new EntwurfAblauf(new Entwurf());

        // Probehaus: 20 Teile, kein Fund, unter der Grenze
        var haus = Entwurf.Probehaus();
        foreach (var t in haus.Teile)
        {
            e.Entwurf.Setzen(t.Id, t.X, t.Y, t.Stockwerk, t.Dreh);
        }
        e.Entwurf.EingangFestlegen(e.Entwurf.Teile.FindIndex(t => t.Name == "building-door-window"));
        var funde = e.Entwurf.Pruefen(Katalog.Bauteil);
        var dreiecke = Bauteile.Dreiecke(e.Entwurf.Teile, Katalog.Bauteil);
        if (funde.Count > 0)
        {
            Fund("Probehaus: Funde " + string.Join(" | ", funde.Select(x => x.Text)));
        }
        Messwerte.Notiere(string.Create(Inv, $"Probehaus: {e.Entwurf.Teile.Count} Teile, {dreiecke} Dreiecke (Grenze {Bauteile.GrenzeDreiecke})"));
        if (e.Entwurf.Teile.Count < 20 || dreiecke > Bauteile.GrenzeDreiecke)
        {
            Fund(string.Create(Inv, $"Probehaus: {e.Entwurf.Teile.Count} Teile / {dreiecke} Dreiecke"));
        }
        // roter Fund: Dach im Erdgeschoss ohne Wand
        e.Entwurf.Setzen(Bauteile.Praefix + "roof-flat-center", 3, 1, 0, 0);
        if (!e.Entwurf.Pruefen(Katalog.Bauteil).Any(x => x.Rot && x.Text.EndsWith(Texte.EntwurfDachOhneWand, StringComparison.Ordinal)))
        {
            Fund("Gebaeude entwerfen: Dach ohne Wand ist nicht rot");
        }
        if (e.Speichern(HausName, a.Ablage, a.Projekt, DateTime.Now, out _) is null)
        {
            Fund("Gebaeude entwerfen: mit rotem Fund gespeichert (Gegenprobe)");
        }
        e.Entwurf.Zurueck();

        // speichern, schliessen, weiterbauen
        if (e.Speichern(HausName, a.Ablage, a.Projekt, DateTime.Now, out _) is { } grund)
        {
            Fund("Gebaeude entwerfen: Speichern ging nicht: " + grund);
            return;
        }
        a.BlueprintsZeigen();
        var bp = a.EigeneBlueprints().FirstOrDefault(b => b.Name == HausName);
        if (bp is null)
        {
            Fund("Gebaeude entwerfen: gespeicherter Blueprint fehlt in der Liste");
            return;
        }
        var weiter = Entwurf.Aus(bp);
        if (weiter is null || weiter.Teile.Count != haus.Teile.Count || weiter.Eingaenge.Count != 1)
        {
            Fund("Gebaeude entwerfen: Weiterbauen zeigt nicht dasselbe Gebaeude");
        }

        // in Stadt 1 setzen: gelber Hinweis, kein neuer roter Fund, Export gesperrt, Innenraum ohne roten Fund
        var p1 = a.Projekt!;
        AussenStelle? gesetzt = null;
        foreach (var (x, y) in new[] { (18.0, 6.0), (18.0, 4.0), (20.0, 6.0) })
        {
            p1.AussenAendern(Texte.BlueprintSetzen, aa => gesetzt = bp.Setzen(aa, x, y, out _));
            if (gesetzt is null)
            {
                continue;
            }
            await a.AussenGeprueft;
            if (!a.AussenFunde.Any(z => z.Rot && z.Text != Laterne20Fund))
            {
                break;
            }
            a.Rueckgaengig();
            await a.AussenGeprueft;
            gesetzt = null;
        }
        if (gesetzt is null)
        {
            Fund("Probehaus: kein freier Platz in Stadt 1 ohne roten Fund");
            return;
        }
        Messwerte.Notiere("Probehaus in Stadt 1 bei " + PythonJsonText(Lage(p1, gesetzt)));
        if (!a.AussenFunde.Any(z => !z.Rot && z.Text == Texte.EigenesGebaeudeNochNicht(HausName)))
        {
            Fund("Probehaus in Stadt 1: gelber Hinweis \"" + Texte.EigenesGebaeudeNochNicht(HausName) + "\" fehlt");
        }
        try
        {
            _ = p1.Exportieren(DateTimeOffset.Now);
            Fund("Probehaus in Stadt 1: Export nicht gesperrt");
        }
        catch (StadtbauFehler)
        {
        }
        var bau = Projekt.BauPraefix + bp.Modell;
        if (p1.Innenorte.Contains(bau))
        {
            a.OrtOeffnen(bau);
            await a.Geprueft;
            if (a.Funde.Any(z => z.Rot))
            {
                Fund("Probehaus innen (Vorschlag EG): rote Funde " + string.Join(" | ", a.Funde.Where(z => z.Rot).Select(z => z.Text)));
            }
            await BildAsync(a);
            await AlleGroessenAsync(a, f, "Probehaus innen");
        }
        else
        {
            Fund("Probehaus in Stadt 1: Innenraum fehlt");
        }
        a.ReiterZeigen(innen: false);
        a.ReiterZeigen(innen: false);
        await BildAsync(a);
    }

    private static (double X, double Y) Lage(Projekt p, AussenStelle s) => AussenBearbeitung.Lage(p.AussenStand, s);

    private static string PythonJsonText((double X, double Y) l) => string.Create(Inv, $"{l.X:F1}, {l.Y:F1}");
}
