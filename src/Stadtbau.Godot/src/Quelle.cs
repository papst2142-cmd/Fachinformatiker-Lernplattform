namespace Stadtbau.GodotWerkzeug;

/// <summary>
/// Quelldateien der Stadt aus dem Programm selbst (eingebettet wie im Godot-Spiel, gleiche Namen und Liste:
/// Stadtbau.Godot.csproj). Gleiche Lesefunktion fuer die Rechnung der Stadt und die Spieldaten des Werkzeugs.
/// </summary>
internal static class Quelle
{
    public static byte[]? Lesen(string pfad)
    {
        using var strom = typeof(Quelle).Assembly.GetManifestResourceStream(pfad);
        if (strom is null)
        {
            return null;
        }
        using var kopie = new MemoryStream();
        strom.CopyTo(kopie);
        return kopie.ToArray();
    }
}
