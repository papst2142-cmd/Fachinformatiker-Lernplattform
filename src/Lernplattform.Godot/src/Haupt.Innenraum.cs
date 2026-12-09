using Godot;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel;

/// <summary>
/// Phase 2 Teil P2-D (Weisung GP-59 Antwort 2b, Uebergabe GP-P2-D): Innenraeume im Godot-Teil, einfach aus den Innenraum-Daten des
/// Kerns (<see cref="InnenAnsicht"/>): Boden, Moebel und Modelle, jedes Wandstueck einzeln (zur Kamera hin und zwischen Auge und
/// Figur halb durchsichtig wie die App, Raster wie <c>uDurch</c>), Tuerblaetter nach dem Stand der Raumtueren, Personen als Kapsel
/// (Platzhalter wie die Figur, GP-37) mit gruenem „!“ fuer einen Auftrag. Immer Tageslicht (eigene Materialien, die das Licht der
/// Stadt nicht aendert). Der Raum liegt <see cref="InnenAnsicht.Tiefe"/> unter der Stadt: x und z bleiben die Werte des Kerns,
/// darum rechnen Tippen und Kamera unveraendert. ENTWURF: Optik erst nach Bild-OK von Chat/Nico endgueltig.
/// </summary>
public partial class Haupt
{
    private Node3D? _innenKnoten;
    private InnenAnsicht? _innen;
    private ShaderMaterial? _innenMat;
    private ShaderMaterial? _innenMatDurch;
    private MeshInstance3D? _innenTueren;
    private string? _innenTuerSchluessel;
    private readonly Dictionary<InnenWand, MeshInstance3D> _innenWaende = [];
    private readonly HashSet<InnenWand> _innenDurch = [];
    private readonly Dictionary<InnenPerson, (MeshInstance3D Koerper, Label3D? Ausruf)> _innenPersonen = [];
    private static readonly Color InnenHintergrund = new(0.16f, 0.13f, 0.22f);
    // GP-60 D2: kraeftige Farbe (klar sichtbar auf hellen Boeden), bis die Figur-Quelle von P2-C (FigurAnlageFarben.Kapsel) kommt
    private static readonly Color PersonFarbe = new(0.92f, 0.42f, 0.10f);
    private static readonly Color AuftragFarbe = new(0.20f, 0.78f, 0.35f);

    partial void SzeneGewechselt(bool drinnen)
    {
        InnenAbbauen();
        if (drinnen)
        {
            InnenAufbauen();
            // Ursprung des Innenraums fuer die Spielkamera von P2-B (der Raum liegt nur senkrecht verschoben)
            KameraInnenUrsprung = new Vector3(0, InnenAnsicht.Tiefe, 0);
        }
        else
        {
            _figur.Scale = Vector3.One;
            _ort = _kern?.Spiel is { } s ? new Vector3(s.FigurX, _d!.BodenAn(s.FigurX, s.FigurZ), s.FigurZ) : _ort;
            // Licht, Sonne und Hintergrund der Stadt sofort wieder
            _sonne.Visible = _g.Variante == 3;
            LichtSetzen();
        }
    }

    partial void InnenraumTakt(double dt)
    {
        if (_kern?.Spiel is not { } spiel)
        {
            return;
        }
        // Etage oder Raum gewechselt (Treppe, Fahrstuhl), ohne hinaus zu gehen
        if (spiel.Innen is { } raum && (_innen is null || !ReferenceEquals(_innen.Raum, raum)))
        {
            InnenAbbauen();
            InnenAufbauen();
        }
        if (_innen is not { } ansicht || _innenKnoten is null)
        {
            return;
        }
        // Figur im Raum (der Kern fuehrt sie, Haupt.Spiel.cs setzt den Boden der Stadt): auf den Boden des Innenraums, in Raumgroesse
        _ort = new Vector3(spiel.FigurX, InnenAnsicht.FigurY, spiel.FigurZ);
        _figur.Scale = new Vector3(InnenAnsicht.KapselBreiteFaktor, InnenAnsicht.KapselFaktor, InnenAnsicht.KapselBreiteFaktor);
        _umgebung.Environment.BackgroundColor = InnenHintergrund;
        _umgebung.Environment.FogLightColor = InnenHintergrund;
        _umgebung.Environment.GlowEnabled = false;
        _sonne.Visible = false;
        var auge = _kamera.GlobalPosition;
        foreach (var m in (ShaderMaterial?[])[_innenMat, _innenMatDurch])
        {
            m?.SetShaderParameter("uAugeX", auge.X);
            m?.SetShaderParameter("uAugeY", auge.Y);
            m?.SetShaderParameter("uAugeZ", auge.Z);
        }
        // Waende vor der Kamera und zwischen Auge und Figur halb durchsichtig: mit der Spielkamera von P2-B deren Ergebnis
        // (KameraDurchsicht.Waende, eine Stelle); ohne sie (Messlauf) dieselbe Regel mit dem Auge in Koordinaten des Kerns
        if (!_messlauf && KameraJetzt() is { } fuehrung)
        {
            KameraDurchsicht.Waende(spiel, fuehrung.Aktuell, _innenDurch);
        }
        else
        {
            ansicht.Durchsichtig(new System.Numerics.Vector3(auge.X, auge.Y - InnenAnsicht.Tiefe, auge.Z), spiel.FigurX, spiel.FigurZ, _abstand < 1.2f, _innenDurch);
        }
        foreach (var (wand, mi) in _innenWaende)
        {
            mi.MaterialOverride = _innenDurch.Contains(wand) ? _innenMatDurch : _innenMat;
        }
        // Tuerblaetter nur bei einer Aenderung neu
        var offen = spiel.OffeneTueren;
        var schluessel = InnenAnsicht.TuerSchluessel(offen);
        if (schluessel != _innenTuerSchluessel)
        {
            _innenTuerSchluessel = schluessel;
            _innenTueren?.QueueFree();
            _innenTueren = InnenNetz(ansicht.TuerBlaetter(offen), _innenMat!);
        }
        // Personen: sitzend zum Tisch, stehend zur Figur
        foreach (var (p, (x, z, blick, sitzt)) in ansicht.Personen(spiel.FigurX, spiel.FigurZ))
        {
            if (!_innenPersonen.TryGetValue(p, out var k))
            {
                continue;
            }
            var hoehe = Innenraum.FigurHoehe * (sitzt ? 0.72f : 1f);
            k.Koerper.Position = new Vector3(x, InnenAnsicht.Tiefe + (hoehe / 2f), z);
            k.Koerper.Rotation = new Vector3(0, blick, 0);
            k.Koerper.Scale = new Vector3(1f, sitzt ? 0.72f : 1f, 1f);
            if (k.Ausruf is { } ausruf)
            {
                ausruf.Position = new Vector3(x, InnenAnsicht.Tiefe + Innenraum.FigurHoehe + 0.25f, z);
            }
        }
    }

    private void InnenAufbauen()
    {
        if (InnenAnsicht.Fuer(_kern?.Spiel) is not { } ansicht || _stadtShader is null || _materialien.Count == 0)
        {
            return;
        }
        _innen = ansicht;
        _innenKnoten = new Node3D { Name = "Innenraum", Position = new Vector3(0, InnenAnsicht.Tiefe, 0) };
        AddChild(_innenKnoten);
        _innenMat ??= InnenMaterial(0f);
        _innenMatDurch ??= InnenMaterial(1f);
        InnenNetz(ansicht.Grund(), _innenMat);
        foreach (var (wand, ecken, indizes) in ansicht.Waende())
        {
            if (InnenNetz((ecken, indizes), _innenMat) is { } mi)
            {
                _innenWaende[wand] = mi;
            }
        }
        _innenTuerSchluessel = null;
        foreach (var p in ansicht.Raum.Personen)
        {
            var koerper = new MeshInstance3D
            {
                Mesh = new CapsuleMesh { Radius = InnenAnsicht.RadiusInnen, Height = Innenraum.FigurHoehe },
                MaterialOverride = new StandardMaterial3D { AlbedoColor = PersonFarbe, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded },
            };
            AddChild(koerper);
            Label3D? ausruf = null;
            if (p.Auftrag)
            {
                ausruf = new Label3D { Text = "!", FontSize = 96, PixelSize = 0.006f, Modulate = AuftragFarbe, OutlineSize = 12, Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, NoDepthTest = true };
                AddChild(ausruf);
            }
            _innenPersonen[p] = (koerper, ausruf);
        }
        GD.Print($"INNENRAUM {ansicht.Ansicht} Waende {_innenWaende.Count} Personen {_innenPersonen.Count}");
    }

    private void InnenAbbauen()
    {
        _innenKnoten?.QueueFree();
        _innenKnoten = null;
        _innenTueren = null;
        _innen = null;
        _innenWaende.Clear();
        _innenDurch.Clear();
        foreach (var (k, a) in _innenPersonen.Values)
        {
            k.QueueFree();
            a?.QueueFree();
        }
        _innenPersonen.Clear();
    }

    /// <summary>Material des Innenraums: Shader der Stadt mit ihren Texturen, Licht fest auf Tag (wie die App: Innen immer Tageslicht,
    /// Sommer ohne Wasser, ohne Lampen und Schattenkarte der Stadt). Nicht in <c>_materialien</c> (die Uhr der Stadt aendert es nicht).</summary>
    private ShaderMaterial InnenMaterial(float durch)
    {
        var m = (ShaderMaterial)_materialien[0].Duplicate();
        m.Shader = _stadtShader;
        var tag = Tageslicht.Tag;
        m.SetShaderParameter("uHell", (_g.Variante != 2 ? DunkelFaktor : 1f) * tag.Hell);
        m.SetShaderParameter("uTag", tag.Hell);
        m.SetShaderParameter("uTonR", tag.Ton.X);
        m.SetShaderParameter("uTonG", tag.Ton.Y);
        m.SetShaderParameter("uTonB", tag.Ton.Z);
        m.SetShaderParameter("uNacht", tag.Nacht);
        m.SetShaderParameter("uDunst", 0f);
        m.SetShaderParameter("uDurch", durch);
        m.SetShaderParameter("uWasserAn", 0f);
        m.SetShaderParameter("uKarteAn", 0f);
        m.SetShaderParameter("uSchattenAn", 0f);
        m.SetShaderParameter("uZeit", 0f);
        var keine = new Vector4[22];
        Array.Fill(keine, new Vector4(0f, -100f, 0f, 0f));
        m.SetShaderParameter("uLampen", keine);
        return m;
    }

    /// <summary>Ein Netz des Kerns (9 Zahlen je Ecke: Lage, Normale, Farbe mit Marken) als eine Flaeche unter dem Raumknoten.</summary>
    private MeshInstance3D? InnenNetz((float[] Ecken, int[] Indizes) n, ShaderMaterial material)
    {
        var anzahl = n.Ecken.Length / Lernplattform.Core.Spiel.Probe.Netz.Zahlen;
        if (anzahl == 0 || n.Indizes.Length == 0 || _innenKnoten is null)
        {
            return null;
        }
        var lage = new Vector3[anzahl];
        var normale = new Vector3[anzahl];
        var farbe = new float[anzahl * 3];
        for (var e = 0; e < anzahl; e++)
        {
            var o = e * Lernplattform.Core.Spiel.Probe.Netz.Zahlen;
            lage[e] = new Vector3(n.Ecken[o], n.Ecken[o + 1], n.Ecken[o + 2]);
            var nv = new Vector3(n.Ecken[o + 3], n.Ecken[o + 4], n.Ecken[o + 5]);
            normale[e] = nv.LengthSquared() > 1e-12f ? nv.Normalized() : Vector3.Up;
            farbe[e * 3] = n.Ecken[o + 6];
            farbe[(e * 3) + 1] = n.Ecken[o + 7];
            farbe[(e * 3) + 2] = n.Ecken[o + 8];
        }
        var arrays = new Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = lage;
        arrays[(int)Mesh.ArrayType.Normal] = normale;
        arrays[(int)Mesh.ArrayType.Custom0] = farbe;
        arrays[(int)Mesh.ArrayType.Index] = n.Indizes;
        var mesh = new ArrayMesh();
        var format = (Mesh.ArrayFormat)((long)Mesh.ArrayCustomFormat.RgbFloat << (int)Mesh.ArrayFormat.FormatCustom0Shift);
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays, null, null, format);
        var mi = new MeshInstance3D { Mesh = mesh, MaterialOverride = material, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        _innenKnoten.AddChild(mi);
        return mi;
    }
}
