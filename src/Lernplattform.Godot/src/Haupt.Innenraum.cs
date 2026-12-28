using Godot;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel;

/// <summary>
/// Phase 2 Teil P2-D (Weisung GP-59 Antwort 2b, Uebergabe GP-P2-D): Innenraeume im Godot-Teil, einfach aus den Innenraum-Daten des
/// Kerns (<see cref="InnenAnsicht"/>): Boden, Moebel und Modelle, jedes Wandstueck einzeln (zur Kamera hin und zwischen Auge und
/// Figur halb durchsichtig wie die App, Raster wie <c>uDurch</c>), Tuerblaetter nach dem Stand der Raumtueren, Personen als echte Figur
/// mit gruenem „!“ fuer einen Auftrag (P3-L, <c>Haupt.Leute.cs</c>; vorher Kapsel). Immer Tageslicht (eigene Materialien, die das Licht der
/// Stadt nicht aendert). Der Raum liegt <see cref="InnenAnsicht.Tiefe"/> unter der Stadt: x und z bleiben die Werte des Kerns,
/// darum rechnen Tippen und Kamera unveraendert. ENTWURF: Optik erst nach Bild-OK von Chat/Nico endgueltig.
/// </summary>
public partial class Haupt
{
    private Node3D? _innenKnoten;
    private InnenAnsicht? _innen;
    private Shader? _innenShader;
    private ShaderMaterial? _innenMat;
    private ShaderMaterial? _innenMatDurch;
    private MeshInstance3D? _innenTueren;
    private string? _innenTuerSchluessel;
    private readonly Dictionary<InnenWand, MeshInstance3D> _innenWaende = [];
    private readonly HashSet<InnenWand> _innenDurch = [];
    private static readonly Color InnenHintergrund = new(0.16f, 0.13f, 0.22f);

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
        // Personen: sitzend zum Tisch, stehend zur Figur (P3-L)
        LeuteInnenTakt(ansicht, spiel, (float)dt);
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
        LeuteInnenAufbauen(ansicht);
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
        LeuteInnenAbbauen();
    }

    /// <summary>Material des Innenraums: Shader der Stadt mit ihren Texturen, Licht fest auf Tag (wie die App: Innen immer Tageslicht,
    /// Sommer ohne Wasser, ohne Lampen und Schattenkarte der Stadt). Nicht in <c>_materialien</c> (die Uhr der Stadt aendert es nicht).</summary>
    private ShaderMaterial InnenMaterial(float durch)
    {
        var m = (ShaderMaterial)_materialien[0].Duplicate();
        // Umstieg Godot (GU-02, L1): innen immer der Sommer-Shader wie im alten Spiel (StadtFlaeche.Jahreszeitnummer); vorher der
        // Shader der Stadt (Winter, auch innen Schnee-Regeln)
        m.Shader = _innenShader ??= MitJahreszeit(GD.Load<Shader>("res://daten/stadt.gdshader"), StadtJahreszeit.ShaderNummer(Jahreszeit.Sommer, innen: true));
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
        arrays.Eintragen(Mesh.ArrayType.Vertex, lage);
        arrays.Eintragen(Mesh.ArrayType.Normal, normale);
        arrays.Eintragen(Mesh.ArrayType.Custom0, farbe);
        arrays.Eintragen(Mesh.ArrayType.Index, n.Indizes);
        var mesh = new ArrayMesh();
        var format = (Mesh.ArrayFormat)((long)Mesh.ArrayCustomFormat.RgbFloat << (int)Mesh.ArrayFormat.FormatCustom0Shift);
        NetzFelder.Flaeche(mesh, Mesh.PrimitiveType.Triangles, arrays, format);
        var mi = new MeshInstance3D { Mesh = mesh, MaterialOverride = material, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        _innenKnoten.AddChild(mi);
        return mi;
    }
}
