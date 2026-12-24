using Godot;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel.Arkade;

/// <summary>
/// Laedt ein geprueftes Arkade-Paket und startet es (Weisung ARK-2). Erst <see cref="ArkadePaket.Pruefen"/>, dann Godots
/// <c>LoadResourcePack</c> immer mit <c>replaceFiles: false</c>: ein Paket kann nie eine Datei der App ersetzen. Godot entlaedt ein Paket
/// nicht mehr, darum gilt je Kennung der erste geladene Stand bis zum Ende des Programms.
/// </summary>
public static class ArkadeLader
{
    private static readonly Dictionary<string, int> Geladen = new(StringComparer.Ordinal);

    /// <summary>Pruefen und laden. Bei jedem anderen Status als <see cref="ArkadeStatus.Bereit"/> ist nichts geladen worden.</summary>
    public static ArkadeBefund Laden(string ordner, string kennung, string appVersion)
    {
        var geladen = Geladen.TryGetValue(kennung, out var stand);
        var befund = ArkadePaket.Pruefen(ordner, kennung, appVersion, geladen ? stand : null);
        if (befund.Status != ArkadeStatus.Bereit || geladen)
        {
            return befund;
        }
        if (!ProjectSettings.LoadResourcePack(Path.Combine(ordner, ArkadePaket.InhaltDatei), replaceFiles: false))
        {
            return befund with { Status = ArkadeStatus.Beschaedigt, Text = ArkadePaket.TextBeschaedigt, Grund = "Godot laedt das Paket nicht" };
        }
        Geladen[kennung] = befund.Kopf!.Stand;
        return befund;
    }

    /// <summary>
    /// Startszene unter <paramref name="eltern"/> einhaengen, Eingabe einrichten und das Spiel starten. Verlaesst das Spiel den Baum, ist die
    /// Eingabe wieder wie vorher. Rueckgabe null: die Startszene fehlt oder ihre Wurzel ist kein <see cref="ArkadeSpiel"/>.
    /// </summary>
    public static ArkadeSpiel? Starten(Node eltern, string startszene, ArkadeKontext kontext, Action<ArkadeSpiel>? vorStart = null)
    {
        if (!ResourceLoader.Exists(startszene) || GD.Load<PackedScene>(startszene)?.Instantiate() is not { } wurzel)
        {
            return null;
        }
        if (wurzel is not ArkadeSpiel spiel)
        {
            wurzel.Free();
            return null;
        }
        DirAccess.MakeDirRecursiveAbsolute(ProjectSettings.GlobalizePath(kontext.Speicherort));
        ArkadeEingabe.Einrichten(kontext.Tasten);
        spiel.TreeExited += ArkadeEingabe.Aufraeumen;
        vorStart?.Invoke(spiel);
        eltern.AddChild(spiel);
        spiel.Starten(kontext);
        return spiel;
    }
}
