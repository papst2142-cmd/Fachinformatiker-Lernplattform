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

        /// <summary>A 1.66.1 (GU-28): MultiMesh mit eigenen Daten und Farbe je Stueck (Leute); Godot uebersetzt dafuer eine eigene Fassung
        /// (ENABLE_INSTANCE_CUSTOM), am Lenovo-Weg das letzte Programm des ersten Durchsicht-Bilds.</summary>
        InstanzDaten,
    }

    private readonly List<(Material Material, NachwaermArt Art, float Skala)> _nachwaermListe = [];
    private SubViewport? _nachwaermAnsicht;
    private Camera3D? _nachwaermKamera;
    private Node3D? _nachwaermNetz;
    private ArrayMesh? _nachwaermFlaeche;
    private int _nachwaermNr = -1;
    private MeshInstance3D? _nachwaermBegleiter;
    private int _nachwaermVorpassZahl;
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
        // A 1.66.1 (GU-28): erst wenn Verkehr, Bus, Zug und Leute gebaut sind (ihre Programme nimmt NachwaermAnfangen aus der Szene)
        if (_nachwaermNr < 0 && _bewegtAufbau < BewegtTeile)
        {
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
            NachwaermArt.Innen => VorwaermDreieck((ShaderMaterial)material, 0),
            NachwaermArt.Instanz => NachwaermInstanz(material, false),
            NachwaermArt.InstanzDaten => NachwaermInstanz(material, true),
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
        // A 1.66.1 (Weisung GU-29 Punkt 1): auf Geraeten mit Vorpass wechselt die Mess-Fassung auch auf die Durchsicht-Variante OHNE
        // Vorpass-Zeile (DurchWege); deren Programme hier ebenfalls, damit der Wechsel kein Programm uebersetzt (Probe "Durchsicht Wegwechsel")
        var ohneVorpass = new List<ShaderMaterial>();
        // Gegenprobe --ohne-nachwaermen-wege (der Wechsel auf Weg 3 muss dann am Lenovo-Weg rot sein)
        if (!Arg("--ohne-durchsicht") && !Arg("--ohne-nachwaermen-wege") && VorpassFuerDurchsicht())
        {
            foreach (var (quelle, d) in _durchJeQuelle)
            {
                if (quelle.Shader is { } qs)
                {
                    var d2 = (ShaderMaterial)d.Duplicate();
                    d2.Shader = DurchVariante(qs, false);
                    ohneVorpass.Add(d2);
                    _nachwaermListe.Add((d2, NachwaermArt.Netz, 1f));
                }
            }
        }
        // A 1.67.0 (Weisung GU-45f): ebenso die Programme des Gucklochs (letzter Weg der Mess-Fassung, auf jedem Geraet)
        if (!Arg("--ohne-durchsicht") && !Arg("--ohne-nachwaermen-wege"))
        {
            foreach (var (quelle, d) in _durchJeQuelle)
            {
                if (quelle.Shader is { } qs)
                {
                    var d3 = (ShaderMaterial)d.Duplicate();
                    d3.Shader = DurchVariante(qs, false, true);
                    ohneVorpass.Add(d3);
                    _nachwaermListe.Add((d3, NachwaermArt.Netz, 1f));
                }
            }
        }
        // A 1.66.1 (GU-28 Punkt 1a): Geraete mit Vorpass der Durchsicht (Mali, Adreno, PowerVR, Apple; DurchRaster.VorpassNoetig) zeichnen in
        // Bildern mit Durchsicht zuerst die Tiefe aller undurchsichtigen Flaechen, mit einer eigenen Fassung jedes Programms (Godot
        // PASS_MODE_DEPTH, andere Festwerte). Ohne Durchsicht macht Godot dort nie einen Vorpass: diese Fassungen gab es bis zum ersten
        // durchsichtigen Haus nicht (Lenovo A 1.66.0: Steher; lokal wie am Lenovo 890 ms statt 126 ms). Darum hier jedes Programm einmal
        // bei 100 % neben einem Begleiter mit Durchsicht-Variante (er schaltet den Vorpass im kleinen Bild ein). Gegenprobe
        // --ohne-nachwaermen-vorpass.
        var vorpass = !Arg("--ohne-durchsicht") && !Arg("--ohne-nachwaermen-vorpass") && VorpassFuerDurchsicht() && _durchJeQuelle.Count > 0;
        var vor = _nachwaermListe.Count;
        if (vorpass)
        {
            JedesProgramm(1f);
        }
        _nachwaermVorpassZahl = _nachwaermListe.Count - vor;
        // 2) bei 75 %, nur mit Anpassung: jedes Programm einmal (je Shader-Objekt und Zeichenart; Godot uebersetzt je Objekt)
        if (_anpassung.An)
        {
            JedesProgramm(NachwaermSkala);
            foreach (var d2 in ohneVorpass)
            {
                _nachwaermListe.Add((d2, NachwaermArt.Netz, NachwaermSkala));
            }
        }
        if (_nachwaermListe.Count == 0)
        {
            return false;
        }
        NachwaermAnsichtAnlegen();
        if (vorpass)
        {
            _nachwaermBegleiter = new MeshInstance3D
            {
                Name = "NachwaermBegleiter",
                Mesh = _nachwaermFlaeche,
                MaterialOverride = _durchJeQuelle.Values.First(),
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                Position = new Vector3(0f, NachwaermHoehe + 0.05f, 0f),
            };
            AddChild(_nachwaermBegleiter);
        }
        return true;
    }

    /// <summary>Jedes Programm der Stadt, der Saetze, des Bewegten und des Innenraums einmal in die Liste (bei <paramref name="skala"/>).</summary>
    private void JedesProgramm(float skala)
    {
        {
            var schon = new HashSet<(Shader, NachwaermArt)>();
            void Dazu(ShaderMaterial m, NachwaermArt art)
            {
                if (m.Shader is { } s && schon.Add((s, art)))
                {
                    _nachwaermListe.Add((m, art, skala));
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
            // A 1.66.1 (GU-28 Punkt 1a): dazu jedes andere Material der Spielszene (Figur, Leute, Schilder, Boden ...), je Programm einmal;
            // ohne sie blieb am Lenovo-Weg nach den Stadtprogrammen noch ein Bild von 221 ms (Mitte 117 ms)
            var andere = new HashSet<object>();
            void Fremd(Material? m, NachwaermArt art)
            {
                if (m is null || (m is ShaderMaterial sm && (sm.Shader is null || schon.Contains((sm.Shader, art)))))
                {
                    return;
                }
                if (andere.Add(((object)(m is ShaderMaterial sm2 ? sm2.Shader! : m), art)))
                {
                    _nachwaermListe.Add((m, art, skala));
                }
            }
            SzeneMaterialien(this, Fremd);
        }
    }

    /// <summary>Alle Materialien der 3D-Knoten unter <paramref name="n"/> (ohne die Hilfsknoten des Nachwaermens).</summary>
    private void SzeneMaterialien(Node n, Action<Material?, NachwaermArt> dazu)
    {
        foreach (var k in n.GetChildren())
        {
            if (k == _nachwaermAnsicht || k == _nachwaermBegleiter || k == _nachwaermNetz || k is SubViewport or CanvasItem or CanvasLayer)
            {
                continue;
            }
            switch (k)
            {
                case MeshInstance3D mi when mi.Mesh is { } mesh:
                    dazu(mi.MaterialOverride, NachwaermArt.Netz);
                    for (var f = 0; f < mesh.GetSurfaceCount(); f++)
                    {
                        dazu(mi.GetSurfaceOverrideMaterial(f) ?? mesh.SurfaceGetMaterial(f), NachwaermArt.Netz);
                    }
                    break;
                case MultiMeshInstance3D mm when mm.Multimesh?.Mesh is { } mesh2:
                    var art = mm.Multimesh.UseCustomData || mm.Multimesh.UseColors ? NachwaermArt.InstanzDaten : NachwaermArt.Instanz;
                    dazu(mm.MaterialOverride, art);
                    for (var f = 0; f < mesh2.GetSurfaceCount(); f++)
                    {
                        dazu(mesh2.SurfaceGetMaterial(f), art);
                    }
                    break;
            }
            SzeneMaterialien(k, dazu);
        }
    }

    private void NachwaermAnsichtAnlegen()
    {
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
    }

    /// <summary>MultiMesh mit einem Stueck (wie <see cref="BewegtGruppeAnlegen"/> und die Instanz-Saetze).</summary>
    private MultiMeshInstance3D NachwaermInstanz(Material material, bool daten)
    {
        var mesh = (ArrayMesh)_nachwaermFlaeche!.Duplicate();
        mesh.SurfaceSetMaterial(0, material);
        var mm = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = daten, UseColors = daten, Mesh = mesh, InstanceCount = 1, VisibleInstanceCount = 1,
        };
        mm.SetInstanceTransform(0, Transform3D.Identity);
        return new MultiMeshInstance3D { Multimesh = mm, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
    }

    private void NachwaermEnde()
    {
        _nachwaermFertig = true;
        _nachwaermAnsicht?.QueueFree();
        _nachwaermAnsicht = null;
        _nachwaermBegleiter?.QueueFree();
        _nachwaermBegleiter = null;
        _nachwaermKamera = null;
        GD.Print(string.Create(CultureInfo.InvariantCulture,
            $"GPBERICHT nachwaermen fertig programme={_nachwaermListe.Count} (100 %: {_nachwaermListe.Count(e => e.Skala >= 1f)}, davon mit Vorpass {_nachwaermVorpassZahl}, {NachwaermSkala * 100:0} %: {_nachwaermListe.Count(e => e.Skala < 1f)}) ms={_nachwaermUhr.Elapsed.TotalMilliseconds:0}"));
    }
}
