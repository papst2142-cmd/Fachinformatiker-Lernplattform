using Godot;

namespace Lernplattform.GodotSpiel.Arkade.SideScroller;

/// <summary>Meer und Kabel der Seekarte: oben von links nach rechts, in einem Bogen hinunter und zurueck. Die Stationen legt <see cref="Anzeige.KarteZeigen"/> darauf.</summary>
/// <param name="kreis">Runde Form aus dem Bild der Tafelkaesten, damit das Kabel keinen eigenen Zeichenaufruf braucht.</param>
/// <param name="geschafft">Je Station: hinter einer geschafften leuchtet das Kabel bis zur naechsten.</param>
public sealed partial class Seekarte(StyleBoxTexture meer, StyleBoxTexture kreis, bool[] geschafft, float mass) : Control
{
    public const float Station = 50;
    private const float Abstand = 100, Rand = 60, Oben = 46, Tief = 80;
    private const int JeReihe = 5;

    public override void _Ready() => CustomMinimumSize = new Vector2((2 * Rand) + ((JeReihe - 1) * Abstand), (2 * Oben) + Tief) * mass;

    /// <summary>Mitte einer Station in Einheiten der Tafel.</summary>
    public Vector2 Ort(int station) => Punkt(station);

    /// <summary>Ein Punkt des Kabels, 0 = erste Station, 1 = zweite.</summary>
    private static Vector2 Punkt(float t)
    {
        const float Ende = JeReihe - 1;
        var welle = 7 * Mathf.Sin(t * 2.6f);
        if (t <= Ende)
        {
            return new Vector2(Rand + (t * Abstand), Oben + welle);
        }
        if (t >= JeReihe)
        {
            return new Vector2(Rand + (((2 * JeReihe) - 1 - t) * Abstand), Oben + Tief + welle);
        }
        // Bogen am rechten Rand
        var w = (t - Ende) * Mathf.Pi;
        return new Vector2(Rand + (Ende * Abstand) + (Mathf.Sin(w) * 34), Oben + (Tief / 2 * (1 - Mathf.Cos(w))) + welle);
    }

    public override void _Draw()
    {
        DrawStyleBox(meer, new Rect2(Vector2.Zero, Size));
        const int JeStueck = 40;
        for (var i = 0; i < (geschafft.Length - 1) * JeStueck; i++)
        {
            var farbe = geschafft[i / JeStueck] ? Color.FromHtml("#2fe0fa") : Color.FromHtml("#3a4c57");
            DrawTextureRectRegion(kreis.Texture, new Rect2((Punkt(i / (float)JeStueck) - (Vector2.One * 4)) * mass, Vector2.One * 8 * mass), kreis.RegionRect, farbe);
        }
    }
}
