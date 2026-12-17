using System.Text.Json.Nodes;
using Lernplattform.Core.Spiel.Ton;
using Lernplattform.Core.Spiel.Probe;

namespace Lernplattform.GodotTeil;

/// <summary>
/// Umstieg Godot (Weisung GU-02, Luecke L3): reine Teile des Spieltons im Godot-Teil (ohne Godot, darum in den Tests mit
/// uebersetzt). Die Toene sind dieselben Dateien wie in der App (<c>src/Lernplattform.App/Assets/Toene</c>, im Godot-Teil als
/// eingebettete Quellen <c>toene/&lt;datei&gt;</c>); die Regeln stehen in <see cref="Spielton"/> und <see cref="Tonplan"/>.
/// </summary>
public static class TonGodot
{
    /// <summary>Vorsilbe der eingebetteten Ton-Dateien im Godot-Teil.</summary>
    public const string Vorsilbe = "toene/";

    /// <summary>Alle Toene je Schluessel aus toene.json (wie <c>TonDienst.Lesen</c> der App); unlesbare Dateien gehen in fehler.log.</summary>
    public static Dictionary<string, List<TonDaten>> Lesen(Func<string, byte[]?> quelle)
    {
        var toene = new Dictionary<string, List<TonDaten>>(StringComparer.Ordinal);
        if (quelle(Vorsilbe + "toene.json") is not { } json)
        {
            Core.Diagnose.Fehlerprotokoll.Schreiben("Ton: toene.json fehlt im Godot-Teil");
            return toene;
        }
        var liste = (JsonObject)JsonNode.Parse(json)!;
        foreach (var eintrag in liste["dateien"]!.AsArray().OfType<JsonObject>())
        {
            var datei = (string)eintrag["datei"]!;
            var anlass = (string)eintrag["anlass"]!;
            try
            {
                var bytes = quelle(Vorsilbe + datei) ?? throw new FileNotFoundException(datei);
                var daten = Tondekoder.Lesen(new MemoryStream(bytes), Path.GetExtension(datei));
                if (!toene.TryGetValue(anlass, out var gruppe))
                {
                    toene[anlass] = gruppe = [];
                }
                gruppe.Add(daten);
            }
            catch (Exception fehler)
            {
                Core.Diagnose.Fehlerprotokoll.Schreiben("Ton: " + datei + " nicht lesbar: " + fehler.GetType().Name);
            }
        }
        return toene;
    }

    /// <summary>
    /// Lage der Stadt fuer die Schleifen (wie <c>StadtFlaeche.Rechnen</c> der App): Bildmitte (<paramref name="mx"/>, <paramref name="mz"/>),
    /// Autos nur, solange sie fahren und kein Fest-Satz (Gestalten statt Autos) gezeigt wird.
    /// </summary>
    public static Stadtlage Stadt(StadtSzene szene, float mx, float mz, Verkehr? verkehr, bool autosGezeigt) =>
        Tonplan.Stadt(szene, mx, mz, autosGezeigt ? verkehr : null, autosGezeigt);

    /// <summary>
    /// Ausgabe-Puffer: wie viele Bilder (Stereo-Paare) jetzt nachzufuellen sind, damit <paramref name="zielBilder"/> im Puffer liegen
    /// (<paramref name="frei"/> = freie Plaetze, <paramref name="groesse"/> = ganze Laenge des Puffers in Bildern).
    /// </summary>
    public static int Nachfuellen(int frei, int groesse, int zielBilder)
    {
        var belegt = Math.Max(0, groesse - frei);
        return Math.Clamp(zielBilder - belegt, 0, frei);
    }
}
