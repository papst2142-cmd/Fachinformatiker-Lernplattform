using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;

namespace Lernplattform.GodotTeil;

/// <summary>
/// Phase 2, Teil P2-B (Weisung GP-73 Punkt 3): Platzieren beim Einrichten durch Tippen in den Raum. Das Tippen selbst geht wie in
/// der App ueber <see cref="KameraFuehrung.Tippen"/> (Bodenpunkt drinnen, <c>StadtSpiel.GeheZu(x, z)</c>, beim Einrichten
/// <c>EinrichtenTippen</c> des Kerns: Moebel waehlen, Vorschau setzen, zweites Tippen auf die Vorschau stellt auf). Hier nur die
/// Markierung wie <c>StadtFlaeche.MarkierungRechnen</c> der App: Vorschau als Quader (gruen passt, gelb versperrt einen Weg, rot
/// geht nicht), sonst ein flacher tuerkiser Rahmen um das gewaehlte aufgestellte Moebel. Ohne Godot (Tests in Lernplattform.Tests);
/// gezeichnet in Haupt.KameraEinrichten.cs.
/// </summary>
public static class KameraEinrichten
{
    /// <summary>Farben wie die App: Vorschau gruen/gelb/rot, Rahmen der Auswahl.</summary>
    public const string Gruen = "#34D399", Gelb = "#FBBF24", Rot = "#F87171", Auswahl = "#22D3EE";

    /// <summary>
    /// Teile der Markierung (Raum-Koordinaten des Kerns) und ein Schluessel zum Vergleich; null = nichts (nicht beim Einrichten,
    /// keine Vorschau und keine Auswahl).
    /// </summary>
    public static (List<Teil> Teile, string Schluessel)? Markierung(StadtSpiel spiel)
    {
        if (!spiel.Einrichten)
        {
            return null;
        }
        var teile = new List<Teil>();
        if (spiel.Vorschau is { } v)
        {
            var farbe = Netz.Farbe(spiel.VorschauFarbe switch { "gruen" => Gruen, "gelb" => Gelb, _ => Rot });
            float x = (float)Py.F(v["x"]), z = (float)Py.F(v["y"]), w = (float)Py.F(v["w"]), t = (float)Py.F(v["h"]);
            teile.Add(new Teil(TeilArt.Quader, x, 0.04f, z, x + w, 0.9f, z + t, farbe));
        }
        else if (spiel.Ausgewaehlt is { } stueck && Wohnung.AufgestellteMoebel(spiel.Ablauf.Stand).FirstOrDefault(m => m.Stueck == stueck) is { } m)
        {
            float x = (float)m.X, z = (float)m.Y, w = (float)Py.F(m.W), t = (float)Py.F(m.H);
            teile.Add(new Teil(TeilArt.Quader, x - 0.08f, 0.04f, z - 0.08f, x + w + 0.08f, 0.07f, z + t + 0.08f, Netz.Farbe(Auswahl)));
        }
        return teile.Count == 0 ? null : (teile, string.Join(";", teile));
    }
}
