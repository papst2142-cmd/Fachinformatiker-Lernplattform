using Godot;

namespace Lernplattform.GodotSpiel.Arkade.SideScroller;

/// <summary>
/// Kulisse mit Bilddateien (Weisung ARK-104): Fernsicht, Boden und die Oberflaechen von Fels, Haustein, Metall und Eis. Nur fuer die Kulisse; Boot,
/// Stoerer, Tiere und Gegner behalten den Stoff ohne Bild. Die Bilder rechnet <c>werkzeuge/arkade_lichtleiter/kulisse/</c>.
/// </summary>
public sealed partial class Meereswelt
{
    private readonly Dictionary<string, ShaderMaterial> _oberflaechen = [];

    private static Texture2D Bild(string name) => ArkadeFesthalten.Laden<Texture2D>($"{Ordner}bilder/{name}.png");

    /// <summary>Das Bild der Fernsicht (4096 x 1024) gibt es nur einmal: das der naechsten Landschaft loest es ab.</summary>
    private static Texture2D Fernbild(string name) => ArkadeFesthalten.LadenAnstatt<Texture2D>("ferne", $"{Ordner}bilder/ferne_{name}.png");

    /// <summary>Boden und Fernsicht. Das Lichtnetz der Wellen gibt es nur, wo Tageslicht hinkommt; in der Stadt zeichnen eigene Lichtkegel die Strahlen.</summary>
    private static ShaderMaterial GrundStoff(Abschnitt a)
    {
        var (tag, land) = (!a.Nacht, a.Kulisse.Landschaft);
        var s = Stoff("grund");
        // zuletzt: was Boot, Felsen und Eisdecke schon verdecken, rechnet der Grafikchip dann nicht noch einmal
        s.RenderPriority = 1;
        s.SetShaderParameter("grund", Bild("grund"));
        s.SetShaderParameter("ferne", Fernbild(a.Kulisse.Ferne));
        s.SetShaderParameter("asche", land == "feuergrund" ? 1f : 0f);
        s.SetShaderParameter("lichtnetz", !tag || land is "feuergrund" or "abgrund" ? 0f : land switch { "nordmeer" => 0.16f, "hafen" => 0.22f, _ => 0.34f });
        s.SetShaderParameter("strahlen", !tag || land is "feuergrund" or "stadt" ? 0f : land is "kueste" ? 0.5f : 0.25f);
        s.SetShaderParameter("oben", tag ? 0.24f : 0.05f);
        s.SetShaderParameter("versatz", a.Kulisse.Zufall * 37f % 160f);
        return s;
    }

    /// <summary>Welche Oberflaeche ein Stueck der Kulisse hat; Pflanzen, Korallen und Kleinteile bleiben ohne Bild.</summary>
    private ShaderMaterial KulissenStoff(string name)
    {
        var art = name switch
        {
            "fels" or "lavastein" => "fels",
            "st_koralle" or "st_amphore" => "",
            _ when name.StartsWith("st_", StringComparison.Ordinal) => "stein",
            "container" or "wrack" or "rohr" or "geruest" or "fass" or "rumpf" or "poller" => "metall",
            "eisfels" => "eis",
            "eisdecke" => "eisdecke",
            _ => "",
        };
        if (art.Length == 0)
        {
            return _stoff;
        }
        if (!_oberflaechen.TryGetValue(art, out var s))
        {
            var (kanal, breit, kraft, fuss) = art switch
            {
                "stein" => (new Vector4(0, 1, 0, 0), 3.6f, 0.8f, 0.3f),
                "metall" => (new Vector4(0, 0, 1, 0), 5f, 0.7f, 0.25f),
                "eis" => (new Vector4(0, 0, 0, 1), 5f, 0.9f, 0.25f),
                "eisdecke" => (new Vector4(0, 0, 0, 1), 8f, 0.7f, 0f),
                _ => (new Vector4(1, 0, 0, 0), 6.5f, 1.2f, 0.4f),
            };
            _oberflaechen[art] = s = Stoff("kulisse");
            s.SetShaderParameter("bild", Bild("stoffe"));
            s.SetShaderParameter("kanal", kanal);
            s.SetShaderParameter("breit", breit);
            s.SetShaderParameter("kraft", kraft);
            s.SetShaderParameter("fuss", fuss);
            // die Stuecke der Eisdecke liegen aneinander: ihr Bild laeuft durch, alle anderen Stuecke beginnen je an einer anderen Stelle
            s.SetShaderParameter("streuen", art == "eisdecke" ? 0f : 0.37f);
        }
        return s;
    }
}
