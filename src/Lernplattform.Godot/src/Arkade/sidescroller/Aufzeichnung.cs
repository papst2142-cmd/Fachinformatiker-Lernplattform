using System.Globalization;

namespace Lernplattform.GodotSpiel.Arkade.SideScroller;

/// <summary>Eine Eingabe je Rechenschritt als Textzeile: damit laesst sich ein Spiel genau wiederholen (Pruefung, Videos, Fehlersuche).</summary>
public static class Aufzeichnung
{
    public static string Schreiben(Eingabe e) =>
        string.Create(CultureInfo.InvariantCulture, $"{e.X:R} {e.Y:R} {(e.Echolot ? 1 : 0)} {(e.Greifarm ? 1 : 0)}");

    public static Eingabe Lesen(string zeile)
    {
        var t = zeile.Split(' ');
        return new Eingabe(float.Parse(t[0], CultureInfo.InvariantCulture), float.Parse(t[1], CultureInfo.InvariantCulture), t[2] == "1", t[3] == "1");
    }
}
