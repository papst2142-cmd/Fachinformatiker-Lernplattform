using System.Globalization;
using Godot;

namespace Lernplattform.GodotSpiel;

/// <summary>
/// Umstieg Godot (Weisung GU-25 F2 = a, Lauf 94 Stadt 1 Messung 1: ein Bild beim ersten Gehen 477 ms, fast alles "Rest Godot").
/// Ursache, lokal mit leerem Shader-Speicher belegt (Mesa MESA_GLSL=dump/log, Godots Speicher-Dateien je Programm): Godot (Compatibility)
/// uebersetzte beim ersten Gehen noch Programme, die das Vorwaermen beim Laden nicht trifft:
/// <list type="number">
/// <item>Durchsicht: <see cref="DurchFuer"/> legt die Variante eines Hausmaterials erst an, wenn zum ersten Mal ein Haus zwischen Kamera
/// und Figur steht (7 Programme mit Bildpunkt-Lage = Raster der Durchsicht).</item>
/// <item>Lastanpassung (<see cref="AnpassungTakt"/>): bei 75 % Aufloesung zeichnet Godot in einen Zwischenpuffer und braucht von jedem
/// Programm eine zweite Fassung (ohne <c>APPLY_TONEMAPPING</c>, sonst Zeichen fuer Zeichen gleich). Das Vorwaermen laeuft bei 100 %;
/// was nach dem Senken erst beim Gehen ins Bild kam, wurde dann uebersetzt (nur lokal mit Vorwaermen bei 75 %: 149 statt 451 ms).</item>
/// <item>Bewegtes und Instanz-Saetze hatten zwei Shader-Objekte mit gleichem Text; Godot uebersetzt je Objekt (behoben in
/// <c>StadtBild.Sparen.cs</c>, <c>Gleich</c>).</item>
/// </list>
/// Darum waermt das Spiel nach der ersten Tafel (nicht in "Start bis erste Tafel") in einer unsichtbaren kleinen Ansicht (dieselbe Welt,
/// eigene Kamera) nach, je Bild genau ein Programm auf einem kleinen Hilfsnetz weit ueber der Stadt (dort sieht die Spielkamera nie hin,
/// das Spielbild bleibt unveraendert): zuerst bei 100 % die Durchsicht-Varianten der vier Haus-Teilmaterialien, dann, nur wenn die
/// Anpassung an ist (nur dann gibt es 75 %), bei 75 % jedes Programm der Stadt, der Saetze, des Bewegten, der Durchsicht und des
/// Innenraums. Gegenproben: <c>--ohne-nachwaermen</c> und <c>--ohne-vorwaermen-extra</c> (Runde "vorher", Stand GU-14).
/// </summary>
public partial class Haupt
{
    /// <summary>Aufloesung der Lastanpassung, wenn sie senkt (<see cref="AnpassungGodot"/>: nur 100 % oder 75 %).</summary>
    private const float NachwaermSkala = 0.75f;

    /// <summary>Hoehe der Hilfsnetze ueber dem Nullpunkt der Stadt.</summary>
    private const float NachwaermHoehe = 2000f;

    private enum NachwaermArt
    {
        Netz,
        Instanz,
        Innen,
    }

    private readonly List<(ShaderMaterial Material, NachwaermArt Art, float Skala)> _nachwaermListe = [];
    private SubViewport? _nachwaermAnsicht;
    private Camera3D? _nachwaermKamera;
    private Node3D? _nachwaermNetz;
    private ArrayMesh? _nachwaermFlaeche;
    private int _nachwaermNr = -1;
    private bool _nachwaermFertig;
    private readonly System.Diagnostics.Stopwatch _nachwaermUhr = new();

    private bool NachwaermenErlaubt => VorwaermExtraAn && !Arg("--ohne-nachwaermen") && !Arg("--ohne-vorwaermen");

    /// <summary>Je Bild nach dem Vorwaerm-Schritt: einmal je Lauf, sobald das Spiel laeuft (Anpassung entschieden) und vorgewaermt ist.</summary>
    private void NachwaermSchritt()
    {
        if (_nachwaermFertig || _vorwaermen >= 0 || _d is null || _netzKnoten is null || !_anpassungGeprueft)
        {
            return;
        }
        if (!NachwaermenErlaubt)
        {
            _nachwaermFertig = true;
            return;
        }
        if (_nachwaermNr < 0 && !NachwaermAnfangen())
        {
            _nachwaermFertig = true;
            return;
        }
        _nachwaermNetz?.QueueFree();
        _nachwaermNetz = null;
        if (_nachwaermNr >= _nachwaermListe.Count)
        {
            NachwaermEnde();
            return;
        }
        var (material, art, skala) = _nachwaermListe[_nachwaermNr++];
        _nachwaermAnsicht!.Scaling3DScale = skala;
        _nachwaermNetz = new Node3D { Name = "NachwaermNetz", Position = new Vector3(0f, NachwaermHoehe, 0f) };
        _nachwaermNetz.AddChild(art switch
        {
            NachwaermArt.Innen => VorwaermDreieck(material, 0),
            NachwaermArt.Instanz => NachwaermInstanz(material),
            _ => new MeshInstance3D { Mesh = _nachwaermFlaeche, MaterialOverride = material, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off },
        });
        AddChild(_nachwaermNetz);
    }

    private bool NachwaermAnfangen()
    {
        // kleinste Flaeche eines gebauten Stadtnetzes (wenig Arbeit; Eckformat wie jedes Netz aus Netz(), auch die Bewegt-Netze)
        (ArrayMesh M, int F, int N)? beste = null;
        foreach (var k in _netzKnoten!)
        {
            if (k?.Mesh is not ArrayMesh m)
            {
                continue;
            }
            for (var f = 0; f < m.GetSurfaceCount(); f++)
            {
                var n = m.SurfaceGetArrayLen(f);
                if (n > 0 && (beste is null || n < beste.Value.N))
                {
                    beste = (m, f, n);
                }
            }
        }
        if (beste is not { } b)
        {
            return false;
        }
        // um den Nullpunkt (die Kamera der kleinen Ansicht sieht genau dorthin)
        var arrays = b.M.SurfaceGetArrays(b.F);
        var lage = arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        var anfang = lage.Length > 0 ? lage[0] : Vector3.Zero;
        for (var i = 0; i < lage.Length; i++)
        {
            lage[i] -= anfang;
        }
        arrays[(int)Mesh.ArrayType.Vertex] = lage;
        _nachwaermFlaeche = new ArrayMesh();
        _nachwaermFlaeche.AddSurfaceFromArrays(b.M.SurfaceGetPrimitiveType(b.F), arrays, null, null, b.M.SurfaceGetFormat(b.F));

        _nachwaermListe.Clear();
        // 1) bei 100 %: Durchsicht der vier Haus-Teilmaterialien (sie tragen alle Hausflaechen, auch nachgeladener Stadtteile)
        if (!Arg("--ohne-durchsicht"))
        {
            foreach (var quelle in _stadtTeileMat.Distinct())
            {
                if (DurchFuer(quelle) is { } d)
                {
                    _nachwaermListe.Add((d, NachwaermArt.Netz, 1f));
                }
            }
        }
        // 2) bei 75 %, nur mit Anpassung: jedes Programm einmal (je Shader-Objekt und Zeichenart; Godot uebersetzt je Objekt)
        if (_anpassung.An)
        {
            var schon = new HashSet<(Shader, NachwaermArt)>();
            void Dazu(ShaderMaterial m, NachwaermArt art)
            {
                if (m.Shader is { } s && schon.Add((s, art)))
                {
                    _nachwaermListe.Add((m, art, NachwaermSkala));
                }
            }
            foreach (var m in _materialien.ToList())
            {
                Dazu(m, _instanzMaterialien.Contains(m) ? NachwaermArt.Instanz : NachwaermArt.Netz);
            }
            // Bewegtes: Fest-Fassung (GrafikAnwenden), Instanz-Saetze und das Teilprogramm eines neuen Bewegt-Materials
            for (var t = 0; t < _instanzTeile.Length; t++)
            {
                foreach (var s in (Shader[])[ShaderFuer(true, t, true), ShaderFuer(true, t), _instanzTeile[t]])
                {
                    if (!schon.Contains((s, NachwaermArt.Instanz)))
                    {
                        Dazu(new ShaderMaterial { Shader = s }, NachwaermArt.Instanz);
                    }
                }
            }
            if (_stadtShader is not null && _materialien.Count > 0)
            {
                _innenMat ??= InnenMaterial(0f);
                _innenMatDurch ??= InnenMaterial(1f);
                Dazu(_innenMat, NachwaermArt.Innen);
                Dazu(_innenMatDurch, NachwaermArt.Innen);
            }
        }
        if (_nachwaermListe.Count == 0)
        {
            return false;
        }
        var vp = GetViewport();
        _nachwaermAnsicht = new SubViewport
        {
            Name = "Nachwaermen",
            Size = new Vector2I(160, 90),
            World3D = vp.World3D,
            Scaling3DMode = vp.Scaling3DMode,
            Msaa3D = vp.Msaa3D,
            ScreenSpaceAA = vp.ScreenSpaceAA,
            RenderTargetUpdateMode = SubViewport.UpdateMode.Always,
        };
        // Kamera fast senkrecht (1 % schraeg wie das Vorwaermen) ueber dem Hilfsnetz; Sichtweite so kurz, dass nur das Hilfsnetz im Bild ist
        _nachwaermKamera = new Camera3D { Current = true, Near = 0.3f, Far = 60f };
        _nachwaermAnsicht.AddChild(_nachwaermKamera);
        AddChild(_nachwaermAnsicht);
        _nachwaermKamera.Position = new Vector3(0.5f, NachwaermHoehe + 30f, 0.8f);
        _nachwaermKamera.LookAt(new Vector3(0.5f, NachwaermHoehe, 0.5f), Vector3.Up);
        _nachwaermNr = 0;
        _nachwaermUhr.Restart();
        return true;
    }

    /// <summary>MultiMesh mit einem Stueck (wie <see cref="BewegtGruppeAnlegen"/> und die Instanz-Saetze).</summary>
    private MultiMeshInstance3D NachwaermInstanz(ShaderMaterial material)
    {
        var mesh = (ArrayMesh)_nachwaermFlaeche!.Duplicate();
        mesh.SurfaceSetMaterial(0, material);
        var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = mesh, InstanceCount = 1, VisibleInstanceCount = 1 };
        mm.SetInstanceTransform(0, Transform3D.Identity);
        return new MultiMeshInstance3D { Multimesh = mm, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
    }

    private void NachwaermEnde()
    {
        _nachwaermFertig = true;
        _nachwaermAnsicht?.QueueFree();
        _nachwaermAnsicht = null;
        _nachwaermKamera = null;
        GD.Print(string.Create(CultureInfo.InvariantCulture,
            $"GPBERICHT nachwaermen fertig programme={_nachwaermListe.Count} (100 %: {_nachwaermListe.Count(e => e.Skala >= 1f)}, {NachwaermSkala * 100:0} %: {_nachwaermListe.Count(e => e.Skala < 1f)}) ms={_nachwaermUhr.Elapsed.TotalMilliseconds:0}"));
    }
}
