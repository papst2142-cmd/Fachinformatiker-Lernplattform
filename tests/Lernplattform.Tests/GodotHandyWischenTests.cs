using System.Text.RegularExpressions;
using Lernplattform.GodotTeil;

namespace Lernplattform.Tests;

/// <summary>
/// A 1.59.1 (Weisung P12-866, Nico am Lenovo): im Spiel-Handy scrollt Wischen auf der Anzeige (Karte und Ortsliste), nicht nur
/// der Balken. Godots Rolle (ScrollContainer) bekommt Druck und Ziehen nur, wenn keine Flaeche darueber den Finger haelt
/// (MouseFilter Stop). Bis A 1.58.3 hielten ihn das Kartenbild, seine Huelle, jede Zeichenflaeche und die leeren Platzhalter.
/// Godot laeuft hier nicht: geprueft wird der Quelltext (wie GodotP2KarteTests), dazu die Tipp-Grenze als reine Funktion.
/// </summary>
public sealed partial class GodotHandyWischenTests
{
    private static string Quelle(string datei) =>
        File.ReadAllText(Path.Combine(Pfade.Wurzel, "src", "Lernplattform.Godot", "src", datei)).Replace("\r", "", StringComparison.Ordinal);

    /// <summary>Was in diesen Quelltexten den Finger vor der Rolle des Handys festhaelt (leer = alles laesst durch).</summary>
    internal static List<string> Fehler(string karte, string reiter, string teile, string zeichnen)
    {
        var fehler = new List<string>();
        var bild = Regex.Match(karte, @"var bild = new Control\s*\{(?<k>[^}]*)\}");
        if (!bild.Success || !bild.Groups["k"].Value.Contains("MouseFilter = Control.MouseFilterEnum.Pass", StringComparison.Ordinal))
        {
            fehler.Add("Kartenbild nicht Pass");
        }
        // Android meldet jeden Finger auch als Maus: der Handler wertet je System genau eine Art aus
        if (!karte.Contains("InputEventMouseButton { ButtonIndex: MouseButton.Left } b when !handy", StringComparison.Ordinal)
            || !karte.Contains("InputEventScreenTouch t when handy", StringComparison.Ordinal))
        {
            fehler.Add("Kartenbild wertet Finger und Maus zugleich aus");
        }
        // Tipp oder Wischen nach der Bewegung auf dem Bildschirm (die Rolle schiebt das Bild mit), Grenze aus KarteModell
        if (!karte.Contains("KarteModell.IstTipp(schirm.X - d.X, schirm.Y - d.Y)", StringComparison.Ordinal))
        {
            fehler.Add("Tipp nicht nach Bildschirm-Bewegung");
        }
        var huelle = Regex.Match(reiter, @"var huelle = new Control\s*\{(?<k>[^}]*)\}");
        if (!huelle.Success || !huelle.Groups["k"].Value.Contains("MouseFilterEnum.Pass", StringComparison.Ordinal))
        {
            fehler.Add("Huelle der Karte nicht Pass");
        }
        if (!teile.Contains("public Zeichenflaeche() => MouseFilter = MouseFilterEnum.Ignore;", StringComparison.Ordinal))
        {
            fehler.Add("Zeichenflaeche haelt den Finger");
        }
        if (zeichnen.Contains("new Godot.Control()", StringComparison.Ordinal))
        {
            fehler.Add("leerer Platzhalter haelt den Finger");
        }
        return fehler;
    }

    [Fact]
    public void HandyRolle_KeineFlaecheHaeltDenFinger()
    {
        Assert.Empty(Fehler(Quelle("Haupt.Karte.cs"), Quelle("Haupt.KarteReiter.cs"), Quelle("Haupt.SpielTafelTeile.cs"), Quelle("Haupt.SpielTafelZeichnen.cs")));
    }

    /// <summary>Gegenprobe: die Stellen wie bis A 1.58.3 (Stand d972378) machen jede Pruefung rot.</summary>
    [Fact]
    public void Gegenprobe_StandBisA1583_Rot()
    {
        const string Karte = "var bild = new Control\n{\n    ClipContents = true,\n    MouseFilter = Control.MouseFilterEnum.Stop,\n};\n"
            + "InputEventMouseButton { ButtonIndex: MouseButton.Left } b => (b.Pressed, !b.Pressed, b.Position),\nInputEventScreenTouch t => (t.Pressed, !t.Pressed, t.Position),\n"
            + "if (druck is { } d && Math.Abs(p.X - d.X) + Math.Abs(p.Y - d.Y) < 12 && m.Treffer";
        const string Reiter = "var huelle = new Control { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };";
        const string Teile = "public partial class Zeichenflaeche : Godot.Control\n{\n    public Action<Zeichenflaeche>? Malen;";
        const string Zeichnen = "k.AddChild(b.Child is not null && TafelZeichnen(b.Child) is { } kind ? kind : new Godot.Control());";
        Assert.Equal(
            ["Kartenbild nicht Pass", "Kartenbild wertet Finger und Maus zugleich aus", "Tipp nicht nach Bildschirm-Bewegung", "Huelle der Karte nicht Pass",
                "Zeichenflaeche haelt den Finger", "leerer Platzhalter haelt den Finger"],
            Fehler(Karte, Reiter, Teile, Zeichnen));
    }

    /// <summary>Tipp bis 11 Punkte Bewegung (auch schraeg), ab 12 Wischen; wie die App und der Kasten der Tafel.</summary>
    [Theory]
    [InlineData(0f, 0f, true)]
    [InlineData(11f, 0f, true)]
    [InlineData(-5f, 6f, true)]
    [InlineData(12f, 0f, false)]
    [InlineData(0f, -40f, false)]
    [InlineData(6f, 6f, false)]
    public void TippOderWischen(float dx, float dy, bool tipp)
    {
        Assert.Equal(12f, KarteModell.TippGrenze);
        Assert.Equal(tipp, KarteModell.IstTipp(dx, dy));
    }
}
