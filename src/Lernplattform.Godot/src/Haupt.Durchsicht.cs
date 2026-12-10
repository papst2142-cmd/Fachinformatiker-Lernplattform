using Godot;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel;

/// <summary>
/// Phase 2, Teil P2-B2 (Weisung GP-59, Kurzplan GP-44 B2; Nico 08.12. 11:07): Haeuser zwischen Kamera und Figur werden halb
/// durchsichtig wie im bisherigen Spiel (jedes zweite Pixel faellt weg, Schachbrett). Welche, sagt <see cref="KameraDurchsicht"/>
/// (Regel der Engine). Nur diese Haeuser bekommen eine eigene Variante mit discard (das volle Programm mit uDurch = 1, wie das
/// Spiel durchsichtige Netze immer mit dem vollen Programm zeichnet); alle anderen behalten ihr Teilprogramm ohne discard (Mali:
/// discard kostet die fruehe Tiefenpruefung). Gegenprobe/Messung ohne: <c>--ohne-durchsicht</c>.
/// </summary>
public partial class Haupt
{
    private Dictionary<string, List<int>>? _netzeJeHaus;
    private ShaderMaterial? _durchMaterial;
    private readonly HashSet<StadtHaus> _durchJetzt = [];
    private readonly HashSet<string> _durchGesetzt = new(StringComparer.Ordinal);
    private readonly HashSet<string> _durchNeu = new(StringComparer.Ordinal);
    private readonly Dictionary<(int Netz, int Flaeche), Material?> _durchVorher = [];

    /// <summary>Zahl der gerade durchsichtigen Haeuser (Bericht, Probe).</summary>
    private int DurchsichtZahl => _durchGesetzt.Count;

    /// <summary>Je Bild nach der Kamera: durchsichtige Haeuser bestimmen und nur deren Flaechen umschalten.</summary>
    partial void DurchsichtNachKamera(KameraFuehrung f)
    {
        if (_d is null || Arg("--ohne-durchsicht") || DurchMaterial() is not { } durch)
        {
            return;
        }
        _netzeJeHaus ??= KameraDurchsicht.NetzeJeHaus([.. _d.Netze.Select(n => n.Name)]);
        KameraDurchsicht.Haeuser(f.Spiel, f.Aktuell, _durchJetzt);
        _durchNeu.Clear();
        foreach (var h in _durchJetzt)
        {
            _durchNeu.Add(h.Id);
        }
        if (_durchNeu.SetEquals(_durchGesetzt))
        {
            return;
        }
        foreach (var id in _durchGesetzt.Where(id => !_durchNeu.Contains(id)).ToList())
        {
            HausDurch(id, null);
            _durchGesetzt.Remove(id);
        }
        foreach (var id in _durchNeu.Where(id => !_durchGesetzt.Contains(id)).ToList())
        {
            HausDurch(id, durch);
            _durchGesetzt.Add(id);
        }
    }

    /// <summary>Alle Flaechen aller Netze eines Hauses auf die Durchsicht-Variante (oder zurueck auf ihr Teilprogramm).</summary>
    private void HausDurch(string id, ShaderMaterial? durch)
    {
        if (_netzeJeHaus is null || !_netzeJeHaus.TryGetValue(id, out var netze))
        {
            return;
        }
        foreach (var i in netze)
        {
            if (_netzKnoten![i] is not { } mi || mi.Mesh is null)
            {
                continue;
            }
            for (var fl = 0; fl < mi.Mesh.GetSurfaceCount(); fl++)
            {
                if (durch is not null)
                {
                    _durchVorher.TryAdd((i, fl), mi.GetSurfaceOverrideMaterial(fl));
                    mi.SetSurfaceOverrideMaterial(fl, durch);
                }
                else if (_durchVorher.Remove((i, fl), out var vorher))
                {
                    mi.SetSurfaceOverrideMaterial(fl, vorher);
                }
            }
        }
    }

    private ShaderMaterial? _durchQuelle;
    private readonly Dictionary<Shader, Shader> _durchShader = [];

    /// <summary>
    /// Das volle Stadt-Material mit Schachbrett (einmal angelegt; bekommt Auge und Zeit wie alle Materialien). Sein Programm ist
    /// je Bild das des vollen Stadt-Materials (nach Stufe, Festwerten, Gegenproben), nur mit uDurch = 1 und dem Block mit discard.
    /// </summary>
    private ShaderMaterial? DurchMaterial()
    {
        if (_durchMaterial is null)
        {
            _durchQuelle = _matTeil.FirstOrDefault(m => m.Value == 0 && !_instanzMaterialien.Contains(m.Key) && !_bodenMaterialien.Contains(m.Key)).Key;
            if (_durchQuelle is null)
            {
                return null;
            }
            _durchMaterial = (ShaderMaterial)_durchQuelle.Duplicate();
            _durchMaterial.SetShaderParameter("uDurch", 1f);
            _materialien.Add(_durchMaterial);
            _augeGesetzt = false;
        }
        // GrafikAnwenden setzt allen Materialien das Programm ohne Schachbrett: hier wieder die Variante mit Schachbrett
        if (_durchQuelle?.Shader is { } quelle && DurchVariante(quelle) is var soll && _durchMaterial.Shader != soll)
        {
            _durchMaterial.Shader = soll;
        }
        return _durchMaterial;
    }

    /// <summary>Schachbrett-Block des Spiels (wie im erzeugten Shader; GP-23 nimmt ihn aus allen normalen Programmen heraus).</summary>
    private const string DurchBlock = "    if (uDurch > 0.5 && mod(floor(FRAGCOORD.x) + floor(FRAGCOORD.y), 2.0) < 0.5) {\n        discard;\n    }\n";

    /// <summary>Programm <paramref name="s"/> mit Schachbrett: uDurch fest 1 (oder als Uniform = 1), Block am Anfang von fragment().</summary>
    private Shader DurchVariante(Shader s)
    {
        if (_durchShader.TryGetValue(s, out var d))
        {
            return d;
        }
        var code = s.Code.Replace("\r", "", StringComparison.Ordinal).Replace("const float uDurch = 0.0;", "const float uDurch = 1.0;", StringComparison.Ordinal);
        if (!code.Contains("uDurch > 0.5", StringComparison.Ordinal))
        {
            var a = code.IndexOf("void fragment() {\n", StringComparison.Ordinal);
            code = a < 0 ? code : code.Insert(a + "void fragment() {\n".Length, DurchBlock);
        }
        d = new Shader { Code = code };
        _durchShader[s] = d;
        return d;
    }
}
