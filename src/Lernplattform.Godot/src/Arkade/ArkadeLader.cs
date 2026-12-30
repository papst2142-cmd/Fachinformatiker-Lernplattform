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
        Kennnummern(kennung);
        Geladen[kennung] = befund.Kopf!.Stand;
        return befund;
    }

    /// <summary>
    /// Kennnummern (UID) der Paket-Dateien bei Godot anmelden: die eigene Liste eines Pakets liest Godot wegen <c>replaceFiles: false</c>
    /// nicht, es faende die Dateien nur ueber den Pfad und meldete jede einzeln. Vorhandene Nummern der App bleiben unberuehrt.
    /// </summary>
    private static void Kennnummern(string kennung)
    {
        var eigen = $"res://arkade/{kennung}/";
        foreach (var zeile in Godot.FileAccess.GetFileAsString(eigen + "uid.txt").Split('\n', StringSplitOptions.RemoveEmptyEntries))
        {
            var teile = zeile.Split(' ', 2);
            if (teile.Length == 2 && long.TryParse(teile[0], out var nummer) && teile[1].StartsWith(eigen, StringComparison.Ordinal) && !ResourceUid.HasId(nummer))
            {
                ResourceUid.AddId(nummer, teile[1]);
            }
        }
    }

    /// <summary>
    /// Startszene unter <paramref name="eltern"/> einhaengen, Eingabe einrichten und das Spiel starten. Verlaesst das Spiel den Baum, ist die
    /// Eingabe wieder wie vorher. Rueckgabe null: die Startszene fehlt oder ihre Wurzel ist kein <see cref="ArkadeSpiel"/>.
    /// </summary>
    public static ArkadeSpiel? Starten(Node eltern, string startszene, ArkadeKontext kontext, Action<ArkadeSpiel>? vorStart = null)
    {
        if (!ResourceLoader.Exists(startszene) || ArkadeFesthalten.Laden<PackedScene>(startszene)?.Instantiate() is not { } wurzel)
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
        // erst wenn das Spiel ganz weg ist: bis dahin darf es seine Dateien noch benutzen
        spiel.TreeExited += () => Callable.From(ArkadeFesthalten.Loslassen).CallDeferred();
        vorStart?.Invoke(spiel);
        eltern.AddChild(spiel);
        spiel.Starten(kontext);
        return spiel;
    }
}
