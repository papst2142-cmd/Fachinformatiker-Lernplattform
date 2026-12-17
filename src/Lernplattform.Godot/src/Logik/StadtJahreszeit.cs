using Lernplattform.Core.Spiel;

namespace Lernplattform.GodotTeil;

/// <summary>
/// Umstieg Godot (Weisung GU-02, Luecke L1, Sammelliste 595): Fest und Jahreszeit der Stadt im Godot-Spiel. Bis A 1.65.0 zeigte das
/// Godot-Spiel immer Weihnachten im Winter (Schnee auch im Juli); das alte Spiel der App nimmt beides vom Datum
/// (<see cref="Festzeit.Heute"/>, <see cref="Jahreszeiten.Heute"/>, Schalter <c>LERNPLATTFORM_DATUM</c>). Jetzt gilt im Spiel dasselbe;
/// die Rueckschritt-Bilderprobe waehlt beides selbst (<c>--fest</c>, <c>--jahreszeit</c>), der Messlauf (Tor 1) bleibt fest Weihnachten
/// im Winter, damit seine Werte vergleichbar bleiben. Reine Logik ohne Godot (Tests in Lernplattform.Tests, Gegenprobe <see cref="AlterWeg"/>).
/// </summary>
public static class StadtJahreszeit
{
    /// <summary>Wofuer der Godot-Teil laeuft.</summary>
    public enum Anlass
    {
        /// <summary>Das Spiel (aus der App oder allein gestartet).</summary>
        Spiel,

        /// <summary>Rueckschritt-Bilderprobe: Fest und Jahreszeit aus den Schaltern.</summary>
        Bilderprobe,

        /// <summary>Messlauf (Tor 1): fest Weihnachten im Winter wie bisher.</summary>
        Messlauf,
    }

    /// <summary>Fest und Jahreszeit der Stadt fuer den Anlass.</summary>
    public static (string? Fest, Jahreszeit Jahreszeit) Fuer(Anlass anlass, string? probeFest, Jahreszeit probeJahreszeit,
        Func<string?> heuteFest, Func<Jahreszeit> heuteJahreszeit) => anlass switch
        {
            Anlass.Bilderprobe => (probeFest, probeJahreszeit),
            Anlass.Messlauf => AlterWeg,
            _ => (heuteFest(), heuteJahreszeit()),
        };

    /// <summary>Gegenprobe: so stand es bis A 1.65.0 ausserhalb der Bilderprobe (immer Weihnachten im Winter).</summary>
    public static (string? Fest, Jahreszeit Jahreszeit) AlterWeg => (Festzeit.Weihnachten, Jahreszeit.Winter);

    /// <summary>Nummer der Jahreszeit im Shader (<c>#define JZ</c>: 0 Fruehling, 1 Sommer, 2 Herbst, 3 Winter) wie im alten Spiel
    /// (<c>StadtFlaeche.Jahreszeitnummer</c>): innen immer Sommer.</summary>
    public static int ShaderNummer(Jahreszeit jahreszeit, bool innen) => innen ? 1 : jahreszeit switch
    {
        Jahreszeit.Fruehling => 0,
        Jahreszeit.Herbst => 2,
        Jahreszeit.Winter => 3,
        _ => 1,
    };
}
