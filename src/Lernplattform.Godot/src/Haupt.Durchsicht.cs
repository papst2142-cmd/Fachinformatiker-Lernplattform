using Godot;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel;

/// <summary>
/// Phase 2, Teil P2-B2 (Weisung GP-59, Kurzplan GP-44 B2; Nico 08.12. 11:07): Haeuser zwischen Kamera und Figur werden halb
/// durchsichtig wie im bisherigen Spiel (jedes zweite Pixel faellt weg, Schachbrett). Welche, sagt <see cref="KameraDurchsicht"/>
/// (Regel der Engine). Nur diese Haeuser bekommen eine eigene Variante mit discard (ab A 1.58.3 ihr eigenes Teilprogramm mit
/// uDurch = 1, Sammelliste 579; bis A 1.58.2 das volle Programm); alle anderen behalten ihr Teilprogramm ohne discard (Mali:
/// discard kostet die fruehe Tiefenpruefung). Gegenprobe/Messung ohne: <c>--ohne-durchsicht</c>.
/// </summary>
public partial class Haupt
{
    private Dictionary<string, List<int>>? _netzeJeHaus;
    private readonly HashSet<StadtHaus> _durchJetzt = [];
    private readonly HashSet<string> _durchGesetzt = new(StringComparer.Ordinal);
    private readonly HashSet<string> _durchNeu = new(StringComparer.Ordinal);
    private readonly Dictionary<(int Netz, int Flaeche), Material?> _durchVorher = [];

    /// <summary>Zahl der gerade durchsichtigen Haeuser (Bericht, Probe).</summary>
    private int DurchsichtZahl => _durchGesetzt.Count;

    /// <summary>A 1.63.0 (P12-900 Punkt 1b): durchsichtige Hausteile (Flaechen mit Durchsicht-Material) und ihre Dreiecke, fuer den Bericht.</summary>
    private int _durchTeile, _durchDreiecke;

    private void DurchZaehlen()
    {
        (_durchTeile, _durchDreiecke) = (0, 0);
        foreach (var (i, fl) in _durchVorher.Keys)
        {
            if (_netzKnoten![i] is not { Mesh: ArrayMesh mesh })
            {
                continue;
            }
            _durchTeile++;
            var idx = mesh.SurfaceGetArrayIndexLen(fl);
            _durchDreiecke += (idx > 0 ? idx : mesh.SurfaceGetArrayLen(fl)) / 3;
        }
    }

    /// <summary>Je Bild nach der Kamera: durchsichtige Haeuser bestimmen und nur deren Flaechen umschalten.</summary>
    partial void DurchsichtNachKamera(KameraFuehrung f)
    {
        if (_d is null || Arg("--ohne-durchsicht"))
        {
            return;
        }
        DurchShaderNachziehen();
        _netzeJeHaus ??= KameraDurchsicht.NetzeJeHaus([.. _d.Netze.Select(n => n.Name)]);
        KameraDurchsicht.Haeuser(f.Spiel, f.Aktuell, _durchJetzt);
        _durchNeu.Clear();
        foreach (var h in _durchJetzt)
        {
            _durchNeu.Add(h.Id);
        }
        // A 1.66.1 (GU-28 Punkt 3): Start-Test-Schritt "Durchsicht" erzwingt kein oder genau ein Haus (Haupt.DurchsichtProbe.cs)
        if (_durchErzwungen is { } erzwungen)
        {
            _durchNeu.Clear();
            if (erzwungen.Length > 0)
            {
                _durchNeu.Add(erzwungen);
            }
        }
        if (_durchNeu.SetEquals(_durchGesetzt))
        {
            return;
        }
        foreach (var id in _durchGesetzt.Where(id => !_durchNeu.Contains(id)).ToList())
        {
            HausDurch(id, false);
            _durchGesetzt.Remove(id);
        }
        foreach (var id in _durchNeu.Where(id => !_durchGesetzt.Contains(id)).ToList())
        {
            HausDurch(id, true);
            _durchGesetzt.Add(id);
        }
        DurchZaehlen();
    }

    /// <summary>Alle Flaechen aller Netze eines Hauses auf ihre Durchsicht-Variante (oder zurueck auf ihr Teilprogramm).</summary>
    private void HausDurch(string id, bool durch)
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
                if (durch)
                {
                    var vorher = mi.GetSurfaceOverrideMaterial(fl);
                    if (DurchFuer(vorher) is { } d)
                    {
                        _durchVorher.TryAdd((i, fl), vorher);
                        mi.SetSurfaceOverrideMaterial(fl, d);
                    }
                }
                else if (_durchVorher.Remove((i, fl), out var vorher))
                {
                    mi.SetSurfaceOverrideMaterial(fl, vorher);
                }
            }
        }
    }

    /// <summary>Durchsicht-Material je Quelle (Material der Flaeche, also ihr Teilprogramm) und die Quelle dazu.</summary>
    private readonly Dictionary<ShaderMaterial, ShaderMaterial> _durchJeQuelle = [];

    /// <summary>
    /// A 1.58.3 (Sammelliste 579, Lenovo 19-20 Bilder/s mit Durchsicht): die Durchsicht-Variante des Materials der Flaeche selbst,
    /// also ihr Teilprogramm (meist "Haus") mit Schachbrett. Bis A 1.58.2 bekam jede Flaeche eines durchsichtigen Hauses das VOLLE
    /// Stadt-Programm (Baum-, Boden- und Fenster-Code fuer jeden Bildpunkt des Hauses). Ein Teilprogramm laesst nur Code weg, den
    /// kein Bildpunkt der Flaeche braucht (ShaderTeile), das Bild bleibt gleich. Je Quelle einmal angelegt (hoechstens 4).
    /// </summary>
    private ShaderMaterial? DurchFuer(Material? vorher)
    {
        if (vorher is not ShaderMaterial quelle)
        {
            return null;
        }
        if (_durchJeQuelle.TryGetValue(quelle, out var d))
        {
            return d;
        }
        d = (ShaderMaterial)quelle.Duplicate();
        d.SetShaderParameter("uDurch", 1f);
        // A 1.59.1 (P12-863 Punkt 1): vor allen undurchsichtigen Flaechen zeichnen (DurchRaster.Rang)
        d.RenderPriority = DurchRaster.Rang;
        if (quelle.Shader is { } s)
        {
            d.Shader = DurchVariante(s);
        }
        _matTeil[d] = _matTeil.TryGetValue(quelle, out var teil) ? teil : 0;
        _materialien.Add(d);
        _augeGesetzt = false;
        _durchJeQuelle[quelle] = d;
        return d;
    }

    /// <summary>GrafikAnwenden setzt allen Materialien ihr Programm ohne Schachbrett: hier je Bild wieder die Variante mit
    /// Schachbrett zum aktuellen Programm der Quelle (nach Stufe, Festwerten, Gegenproben).</summary>
    private void DurchShaderNachziehen()
    {
        foreach (var (quelle, d) in _durchJeQuelle)
        {
            if (quelle.Shader is { } s && DurchVariante(s) is var soll && d.Shader != soll)
            {
                d.Shader = soll;
            }
            // A 1.66.0 (GU-09, selbst gefunden): GrafikAnwenden setzt allen Materialien den Rang 0 (auch dieser Variante); hier wieder vorn
            if (d.RenderPriority != DurchRaster.Rang)
            {
                d.RenderPriority = DurchRaster.Rang;
            }
        }
    }

    private readonly Dictionary<Shader, Shader> _durchShader = [];
    private bool? _durchVorpass;

    /// <summary>GU-12 Punkt 2: Vorpass-Zeile fuer dieses Geraet (<see cref="DurchRaster.VorpassNoetig"/>, Godots eigene Liste), einmal je Lauf.</summary>
    private bool VorpassFuerDurchsicht()
    {
        if (_durchVorpass is { } schon)
        {
            return schon;
        }
        var treiber = RenderingServer.GetCurrentRenderingDriverName();
        var adapter = RenderingServer.GetVideoAdapterName();
        var an = (bool)ProjectSettings.GetSetting("rendering/driver/depth_prepass/enable", true);
        var liste = (string)ProjectSettings.GetSetting("rendering/driver/depth_prepass/disable_for_vendors", "");
        var noetig = Arg("--durch-mit-vorpass") || (!Arg("--durch-ohne-vorpass") && DurchRaster.VorpassNoetig(treiber, adapter, an, liste));
        GD.Print("DURCHSICHT Vorpass " + (noetig ? "an" : "aus") + " (Treiber " + treiber + ", Chip " + adapter + ", Liste " + liste + ")");
        _durchVorpass = noetig;
        return noetig;
    }

    /// <summary>Programm <paramref name="s"/> mit Raster (<see cref="DurchRaster"/>): uDurch fest 1 (oder als Uniform = 1), Block am Anfang von fragment().</summary>
    private Shader DurchVariante(Shader s)
    {
        if (_durchShader.TryGetValue(s, out var d))
        {
            return d;
        }
        // A 1.58.3 (Sammelliste 579, P12-844): Raster 4x4 statt Schachbrett 1x1 (DurchRaster)
        var code = DurchRaster.Einsetzen(s.Code.Replace("const float uDurch = 0.0;", "const float uDurch = 1.0;", StringComparison.Ordinal));
        // A 1.66.0 (Weisung GU-09): Tiefen-Vorpass in Bildern mit Durchsicht (DurchRaster.Vorpass); seit GU-12 Punkt 2 nur dort, wo Godot
        // den Vorpass abschaltet (Mali, Adreno, PowerVR, Apple). Gegenproben --durch-ohne-vorpass (nie) und --durch-mit-vorpass (immer)
        if (VorpassFuerDurchsicht())
        {
            code = DurchRaster.MitVorpass(code);
        }
        d = new Shader { Code = code };
        _durchShader[s] = d;
        return d;
    }
}
