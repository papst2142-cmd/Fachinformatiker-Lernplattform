namespace Lernplattform.GodotSpiel;

/// <summary>
/// Quelldateien der Stadt aus dem Programm selbst (eingebettet wie in der App, gleiche Namen: <c>inhalte/...</c>,
/// <c>inhalte_csharp/...</c>), PC und Handy gleich, ohne Ordner auf dem Geraet. Liste: Lernplattform.Godot.csproj.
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
