using Godot;

namespace Lernplattform.GodotSpiel.Arkade.Jumprun;

/// <summary>
/// Einziger Weg des Spiels zu seinen Dateien: laedt jede einmal und haelt sie fest, solange das Programm laeuft (ARK-103). Laesst man eine Datei los und
/// holt sie beim naechsten Level wieder, haelt sie dazwischen nur ihr Verweis in C#. Raeumt .NET ihn genau dann weg, hat Godot einen toten Verweis in
/// der Hand und meldet „Handle is not initialized“. Ein festgehaltenes Modell haelt auch seine Stoffe und Bilder. Waechter: <c>ArkadeNeustartVorratTests</c>,
/// Nachstellung: <c>--handleprobe</c>.
/// </summary>
internal static class Vorrat
{
    private static readonly Dictionary<string, Resource> Dateien = new(StringComparer.Ordinal);

    public static T Laden<T>(string pfad) where T : Resource
    {
        if (!Dateien.TryGetValue(pfad, out var datei))
        {
            Dateien[pfad] = datei = GD.Load<T>(pfad) ?? throw new InvalidOperationException("Datei fehlt: " + pfad);
        }
        return (T)datei;
    }

    /// <summary>Gibt alle Toene her, nur beim Schliessen des Programms (<see cref="Klang"/>): <c>ArkadeEnde</c> wartet, bis Godot sie freigegeben hat.</summary>
    public static void ToeneHergeben()
    {
        foreach (var pfad in Dateien.Where(d => d.Value is AudioStream).Select(d => d.Key).ToList())
        {
            Dateien.Remove(pfad);
        }
    }
}
