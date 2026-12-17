using System.Globalization;
using Godot;

namespace Lernplattform.GodotEngine;

/// <summary>
/// GP-16 (Nico Lenovo: Compatibility zuerst optimieren): Teilprogramme Boden/Haus/Baum wie das Spiel ab A 1.53.3 (B-08, B3).
/// Der Ausleser schreibt je Teil einen Shader (Spiel-Quelle mit OHNE_BAUM/OHNE_BODEN/OHNE_FENSTER) und die Merkmal-Tabelle
/// <c>ShaderTeile.MerkmalVon</c>; die Probe waehlt je Flaeche den Teil wie <c>ShaderTeile.Fuer</c> (bildgleich: ein Teil laesst nur
/// Code weg, den kein Bildpunkt der Flaeche braucht). Mit <see cref="Grafik.OhneTeile"/> (nur Kostenmessung) zeichnet alles voll.
/// </summary>
public partial class StadtBild
{
    private const int Baum = 1, Boden = 2, Fenster = 4, Alle = Baum | Boden | Fenster;

    /// <summary>Shader je Teil (0 voll, 1 Boden, 2 Haus, 3 Baum).</summary>
    private protected readonly Shader[] _stadtTeile = new Shader[4], _instanzTeile = new Shader[4];
    private protected readonly Dictionary<ShaderMaterial, int> _matTeil = [];
    private protected readonly Dictionary<int, int[]> _flaechenTeile = [];
    private protected readonly int[] _teilZahl = new int[4];
    private int[] _merkmale = [];
    private string _teileFehlt = "";

    private static readonly string[] TeilNamen = ["voll", "Boden", "Haus", "Baum"];

    private protected void TeileLaden(Shader stadt, Shader instanz)
    {
        _stadtTeile[0] = stadt;
        _instanzTeile[0] = instanz;
        var fehlt = new List<string>();
        for (var t = 1; t < 4; t++)
        {
            var endung = "_" + TeilNamen[t].ToLowerInvariant();
            _stadtTeile[t] = ResourceLoader.Exists("res://daten/stadt" + endung + ".gdshader") ? MitJahreszeit(GD.Load<Shader>("res://daten/stadt" + endung + ".gdshader")) : stadt;
            _instanzTeile[t] = ResourceLoader.Exists("res://daten/instanz" + endung + ".gdshader") ? MitJahreszeit(GD.Load<Shader>("res://daten/instanz" + endung + ".gdshader")) : instanz;
            if (_stadtTeile[t] == stadt || _instanzTeile[t] == instanz)
            {
                fehlt.Add(TeilNamen[t]);
            }
        }
        // Tabelle ShaderTeile.MerkmalVon fuer -1..127; fehlt sie, nimmt jede Flaeche das volle Programm (nie still ein falscher Teil)
        var text = Godot.FileAccess.FileExists("res://daten/shaderteile.tabelle") ? Godot.FileAccess.GetFileAsString("res://daten/shaderteile.tabelle") : "";
        var zeile = text.Split('\n').FirstOrDefault(z => z.Length > 0 && !z.StartsWith('#')) ?? "";
        var werte = zeile.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(w => int.Parse(w, CultureInfo.InvariantCulture)).ToArray();
        _merkmale = werte.Length == 129 ? werte : [];
        if (_merkmale.Length == 0)
        {
            fehlt.Add("Merkmal-Tabelle");
        }
        _teileFehlt = fehlt.Count == 0 ? "" : "FEHLT: " + string.Join(", ", fehlt) + " (dort volles Programm)";
    }

    /// <summary>Merkmale einer Marke wie <c>ShaderTeile.MerkmalVon</c>.</summary>
    private int MerkmalVon(int mat) => mat < -1 || mat > 127 || _merkmale.Length == 0 ? Alle : _merkmale[mat + 1];

    private static int MarkeVon(float gruen) => gruen > 15.5f ? (int)MathF.Floor(gruen / 16f) - 1 : -1;

    /// <summary>Wie <c>ShaderTeile.Dreieck</c>: alle Marken zwischen kleinster und groesster Ecke (Rand 0,01), Blau &gt; 15,4 = Boden.</summary>
    private int Dreieck(float[] e, int i0, int i1, int i2)
    {
        float g0 = e[(i0 * 9) + 7], g1 = e[(i1 * 9) + 7], g2 = e[(i2 * 9) + 7];
        if (float.IsNaN(g0) || float.IsNaN(g1) || float.IsNaN(g2))
        {
            return Alle;
        }
        var m = MathF.Max(e[(i0 * 9) + 8], MathF.Max(e[(i1 * 9) + 8], e[(i2 * 9) + 8])) > 15.4f ? Boden : 0;
        var von = MarkeVon(MathF.Min(g0, MathF.Min(g1, g2)) - 0.01f);
        var bis = MarkeVon(MathF.Max(g0, MathF.Max(g1, g2)) + 0.01f);
        for (var mat = von; mat <= bis && m != Alle; mat++)
        {
            m |= MerkmalVon(mat);
        }
        return m;
    }

    /// <summary>Wie <c>ShaderTeile.AusMerkmalen</c>: kleinster Teil (Haus vor Boden vor Baum), der nichts Gebrauchtes weglaesst.</summary>
    private static int AusMerkmalen(int m) =>
        (m & (Baum | Boden)) == 0 ? 2 : (m & (Baum | Fenster)) == 0 ? 1 : (m & (Boden | Fenster)) == 0 ? 3 : 0;

    /// <summary>Flaechen eines Netzes: Gruppe 0 = Dreiecke mit anderem Code, Gruppe 1 = nur Baum; je Flaeche der Teil.</summary>
    private protected (List<int[]> Gruppen, int[] Teile) TeileFuer(Stadtdaten.NetzDaten n)
    {
        if (_merkmale.Length == 0)
        {
            return ([n.Indizes], [0]);
        }
        var rest = new List<int>();
        var baum = new List<int>();
        int mRest = 0, mBaum = 0;
        for (var i = 0; i + 2 < n.Indizes.Length; i += 3)
        {
            var m = Dreieck(n.Ecken, n.Indizes[i], n.Indizes[i + 1], n.Indizes[i + 2]);
            var ziel = m == Baum ? baum : rest;
            ziel.Add(n.Indizes[i]);
            ziel.Add(n.Indizes[i + 1]);
            ziel.Add(n.Indizes[i + 2]);
            if (m == Baum)
            {
                mBaum |= m;
            }
            else
            {
                mRest |= m;
            }
        }
        var gruppen = new List<int[]>();
        var teile = new List<int>();
        if (rest.Count > 0)
        {
            gruppen.Add([.. rest]);
            teile.Add(AusMerkmalen(mRest));
        }
        if (baum.Count > 0)
        {
            gruppen.Add([.. baum]);
            teile.Add(AusMerkmalen(mBaum));
        }
        return (gruppen, [.. teile]);
    }

    /// <summary>Zeile fuer Bericht und Anzeige.</summary>
    private protected string TeileZeile() => string.Create(CultureInfo.InvariantCulture,
        $"Teilprogramme (GP-16, wie Spiel ab A 1.53.3): Flaechen voll {_teilZahl[0]}, Boden {_teilZahl[1]}, Haus {_teilZahl[2]}, Baum {_teilZahl[3]}{(_teileFehlt.Length > 0 ? "; " + _teileFehlt : "")}");
}
