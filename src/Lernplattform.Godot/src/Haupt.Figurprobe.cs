using System.Globalization;
using System.Text;
using System.Text.Json;
using Godot;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.GodotSpiel.Figuren;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel;

/// <summary>
/// A 1.65.0 (Weisung P12-931 Baustein 5, Nico 14.12.2026 18:35: "Bilder im fertigen Spiel gemessen, also wirklich in der Godot
/// Engine"): Pruefszene im echten Spiel. Mit <c>--figurprobe &lt;plan&gt; &lt;ordner&gt;</c> (plan = <c>voll</c> oder eine Liste
/// <c>.json</c>, siehe <see cref="FigurprobePlan"/>) laeuft das Spiel wie die Rueckschritt-Bilderprobe (gleicher Export, gleiche
/// Shader, Stadt am Tag 12 Uhr, fester Takt 1/60 s, Qualitaetsstufe nach <c>--stufe</c>), ohne Bedienelemente. Die Spielfigur
/// (<see cref="Spielfigur"/>, Licht der Stadt wie im Spiel, <see cref="SpielfigurLicht"/>) bekommt je Aufnahme das Aussehen des
/// Plans und bewegt sich wie im Spiel (Tempo und Haltung an <see cref="Spielfigur.Takt"/>), dann steht das Bild still und die
/// Spielkamera fotografiert sie aus jedem Blick. Zu jedem Foto entsteht im selben Bild ein Maskenbild: dieselbe Figur, jede Flaeche
/// (Haut nach Koerpergruppe, jedes Stoffteil, Haar, Bart, Augen) in einer eigenen festen Farbe ohne Licht, nichts sonst, schwarzer
/// Grund. <c>werkzeuge/godot/figurprobe.py</c> misst auf dem Foto in den Flaechen der Maske (Hautton, Farbe, Loecher, Durchstiche),
/// vergleicht die Referenzbilder und legt bei Rot Pruefbilder ab (Foto und Messung nebeneinander).
/// </summary>
public partial class Haupt
{
    /// <summary>Bilder je Aufnahme, bis das Aussehen steht (Neubau der Figur) und die Ruhe eingeschwungen ist.</summary>
    private const int FpRuhe = 30;

    /// <summary>Bilder, bis nach dem Setzen der Kamera bzw. der Maske das neue Bild sicher gezeichnet ist (Vulkan zeichnet bis zu
    /// drei Bilder voraus; mit 3 lag das Maskenbild noch auf dem alten Blick, 6 und 8 gleich).</summary>
    private const int FpWarte = 6;

    /// <summary>Senkrechtes Sichtfeld der Probe (Grad; die Spielkamera nimmt draussen 35 bis 60 je nach Option).</summary>
    private const float FpSichtfeld = 40f;

    /// <summary>Ebene der Figur im Maskenbild (Kamera sieht nur sie).</summary>
    private const uint FpEbene = 1u << 19;

    private bool _fpAn;
    private List<FigurAufnahme> _fpPlan = [];
    private int _fpI, _fpBlick, _fpSchritt, _fpWarten;
    private PyObjekt? _fpAussehen;
    private Vector3 _fpOrt, _fpStart;
    private float _fpRichtung, _fpRichtungStart, _fpMs;
    private FigurTun _fpTun = FigurTun.Stehen;
    private bool _fpFrei;
    private readonly List<string> _fpZeilen = [];
    private Dictionary<MeshInstance3D, (Mesh Netz, Material?[] Mat)>? _fpGemerkt;
    private List<FpKlasse> _fpKlassen = [];
    private Godot.Environment? _fpSchwarz;
    private uint _fpCull;

    /// <summary>Eine Flaeche im Maskenbild: Farbe und was sie ist.</summary>
    private sealed record FpKlasse(int R, int G, int B, string Art, string Netz, int Flaeche, string Material, string Gruppe, float[]? Soll, string Teil);

    private static bool FigurprobeSchalter => Array.IndexOf(AlleArgs(), "--figurprobe") >= 0;

    /// <summary>Aussehen der Spielfigur in der Pruefszene (null = wie der Spielstand).</summary>
    private PyObjekt? FigurprobeAussehen() => _fpAn ? _fpAussehen : null;

    /// <summary>Aus <see cref="SpielfigurTakt"/>: Lage der Figur in der Pruefszene; true = Bild steht still (kein Takt).</summary>
    private bool FigurprobeLage(ref Vector3 ort, ref float richtung, ref FigurTun tun, ref float ms)
    {
        if (!_fpAn) { return false; }
        if (_fpFrei) { return true; }
        ort = _fpOrt;
        richtung = _fpRichtung;
        tun = _fpTun;
        ms = _fpMs;
        return false;
    }

    /// <summary>Aus <see cref="BilderprobeStarten"/>: Plan lesen (nach dem Anlegen des Spiels).</summary>
    private void FigurprobeLaden(string plan)
    {
        if (BpWert("--figurprobe-gegenprobe") == "haut") { Figuren.FigurModell.HautGegenprobe = "kleid"; }
        _fpPlan = plan == "voll" ? FigurprobePlan.Voll() : plan == "rock" ? FigurprobePlan.Rock() : plan == "schritt" ? FigurprobePlan.Schritt() : plan == "umgedreht" ? FigurprobePlan.Umgedreht() : FigurprobePlan.Lesen(File.ReadAllText(plan));
        // Baustein 6: die Aufnahmen der Referenzbilder (werkzeuge/godot/figurprobe_daten/referenz/referenz.json) gehoeren zum vollen Plan
        if (plan == "voll" && BpWert("--figurprobe-referenz") is { } refDatei && File.Exists(refDatei))
        {
            _fpPlan.AddRange(FigurprobePlan.Referenzen(File.ReadAllText(refDatei)));
        }
        _fpAn = true;
        _fpI = 0;
        _fpSchritt = 0;
        GD.Print($"FIGURPROBE start {_fpPlan.Count} Aufnahmen, {_fpPlan.Sum(a => a.Blicke.Length)} Bilder, Stufe {Grafik.StufenNamen[Math.Clamp(_g.Stufe, 0, 3)]}, Renderer {RenderingServer.GetCurrentRenderingMethod()} {RenderingServer.GetCurrentRenderingDriverName()}");
    }

    /// <summary>Je Bild nach dem Vorlauf der Bilderprobe (aus <see cref="BilderprobeSchritt"/>).</summary>
    private void FigurprobeSchritt(StadtSpiel sp, KameraFuehrung f)
    {
        if (_fpI >= _fpPlan.Count)
        {
            AufnahmenSchreiben();
            BilderprobeEnde("OK figurprobe " + _fpZeilen.Count + " Bilder");
            return;
        }
        var a = _fpPlan[_fpI];
        var k = f.Aktuell;
        Tageslicht.FesteUhr = 720;
        var einheiten = StadtSzene.Meter;
        switch (_fpSchritt)
        {
            case 0:
                // neues Aussehen, Figur an den Start, Ruhe
                _fpFrei = false;
                _fpAussehen = Aussehen.Normalisieren(a.Aussehen);
                if (_fpI == 0)
                {
                    // fester Ort der Pruefszene: Mitte des ersten Parks (frei, Tageslicht), Blick der Figur nach --figurprobe-richtung
                    var (x, z) = BpOrt(sp.Szene, BpWert("--figurprobe-ort") ?? "park:0", 0f, 0f);
                    _fpStart = new Vector3(x, sp.Szene.BodenHoehe(x, z), z);
                    _fpRichtungStart = float.Parse(BpWert("--figurprobe-richtung") ?? "0", CultureInfo.InvariantCulture);
                }
                _fpOrt = _fpStart;
                _fpRichtung = _fpRichtungStart;
                (_fpTun, _fpMs) = (FigurTun.Stehen, 0f);
                _fpWarten = 0;
                _fpSchritt = 1;
                break;
            case 1:
                KameraAufFigur(k, a, 0, sp);
                if (++_fpWarten < FpRuhe) { return; }
                _fpWarten = 0;
                (_fpTun, _fpMs) = a.Tun switch
                {
                    "gehen" => (FigurTun.Gehen, _spielfigur?.GehMs ?? 1.4f),
                    "joggen" => (FigurTun.Gehen, _spielfigur?.JoggMs ?? 3f),
                    "rennen" => (FigurTun.Gehen, _spielfigur?.RennMs ?? 6f),
                    "ducken" => (FigurTun.Ducken, 0.8f),
                    "kriechen" => (FigurTun.Kriechen, 0.5f),
                    _ => (FigurTun.Stehen, 0f),
                };
                _fpSchritt = 2;
                break;
            case 2:
                // bewegen wie im Spiel: der Boden unter der Figur laeuft mit dem echten Tempo mit, die Kamera folgt
                var bilder = a.Tun.StartsWith("anim:", StringComparison.Ordinal) || a.Tun == "stehen" ? 1 : (int)Math.Round(a.Zeit * 60f);
                if (_fpWarten < bilder)
                {
                    var r = Mathf.DegToRad(_fpRichtung);
                    _fpOrt += new Vector3(MathF.Sin(r), 0f, MathF.Cos(r)) * (_fpMs * einheiten / 60f);
                    _fpOrt.Y = sp.Szene.BodenHoehe(_fpOrt.X, _fpOrt.Z);
                    KameraAufFigur(k, a, 0, sp);
                    _fpWarten++;
                    return;
                }
                // Bild steht: kein Takt der Figur mehr; feste Haltung einer Bewegung direkt setzen
                _fpFrei = true;
                if (a.Tun.StartsWith("anim:", StringComparison.Ordinal) && _spielfigur is { } sf)
                {
                    var teil = a.Tun[5..].Split('@');
                    // Zeit in Sekunden oder als Anteil der Bewegung ("50%": Mitte, "100%": Ende)
                    var an = FigurBewegungen.Hole(teil[0]);
                    var zt = teil.Length > 1 ? teil[1] : "0";
                    var sek = zt.EndsWith('%') ? an.Length * double.Parse(zt[..^1], CultureInfo.InvariantCulture) / 100.0 : double.Parse(zt, CultureInfo.InvariantCulture);
                    FigurHaltung.Setzen(sf.Modell.Skelett, an, sek);
                }
                else if (a.Tun == "stehen" && _spielfigur is { } sf2)
                {
                    // Stehen immer in derselben Haltung (Idle_Loop am Anfang): sonst haengt der Kopf von der Vorgeschichte des Laufs ab
                    // und Referenzbilder wichen ohne Aenderung ab
                    FigurHaltung.Setzen(sf2.Modell.Skelett, FigurBewegungen.Hole("Idle_Loop"), 0);
                }
                if (BpWert("--figurprobe-gegenprobe") == "haar") { HaarGegenprobe(); }
                if (BpWert("--figurprobe-gegenprobe") == "haut") { HautGegenprobe(); }
                if (BpWert("--figurprobe-gegenprobe") == "umgedreht") { UmgedrehtGegenprobe(); }
                if (BpWert("--figurprobe-gegenprobe") == "rock" && _spielfigur is { } sf3)
                {
                    // Gegenprobe Schnittkante (Rock-Zusatz Teil 7): ohne Rock liegt die Schnittkante der Bein-Haut frei -> rot
                    foreach (var mi in sf3.Modell.Kleidung.Where(m => FigurRock.IstRock(m.Name.ToString()))) { mi.Visible = false; }
                }
                _fpBlick = 0;
                _fpWarten = 0;
                _fpSchritt = 3;
                break;
            case 3:
                KameraAufFigur(k, a, a.Blicke[_fpBlick], sp);
                if (++_fpWarten < FpWarte) { return; }
                {
                    var name = string.Create(CultureInfo.InvariantCulture, $"{a.Name}_b{a.Blicke[_fpBlick]:000}");
                    GetViewport().GetTexture().GetImage().SavePng(Path.Combine(_bpOrdner, name + ".png"));
                    if (a.Rahmen.StartsWith("ecke:", StringComparison.Ordinal) && _fpBlick == 0)
                    {
                        // Tiefe der Selbstueberlappung an der Ecke in der Haltung dieses Fotos (die Haltung setzt sich erst nach einigen Bildern)
                        GD.Print(string.Create(CultureInfo.InvariantCulture, $"FIGURPROBE ecke {a.Name} {a.Rahmen[5..]}: tiefe im spiel {_fpEckeTiefe:0.0} mm"));
                    }
                    MaskeAn(true);
                    _fpWarten = 0;
                    _fpSchritt = 4;
                }
                break;
            case 4:
                if (++_fpWarten < FpWarte) { return; }
                {
                    var name = string.Create(CultureInfo.InvariantCulture, $"{a.Name}_b{a.Blicke[_fpBlick]:000}");
                    GetViewport().GetTexture().GetImage().SavePng(Path.Combine(_bpOrdner, name + "_maske.png"));
                    if (a.Zweck == "schritt")
                    {
                        // P12-956: Dehnung des Stoffs je Ecke (Lappen/Zacken zwischen den Beinen sind stark gedehnte Flaechen)
                        DehnungAn();
                        _fpWarten = 0;
                        _fpSchritt = 8;
                        return;
                    }
                    if (a.Zweck is "loch" or "referenz" or "rock")
                    {
                        TiefeAn(false);
                        _fpWarten = 0;
                        _fpSchritt = 5;
                        return;
                    }
                    MaskeAn(false);
                    FigurprobeBildFertig(a, name);
                }
                break;
            case 5:
                // Tiefe aller Flaechen (vorderste), dann nur der Kleidung: Haut knapp vor dem Stoff = Haut sticht durch (A 1.65.0)
                if (++_fpWarten < FpWarte) { return; }
                {
                    var name = string.Create(CultureInfo.InvariantCulture, $"{a.Name}_b{a.Blicke[_fpBlick]:000}");
                    GetViewport().GetTexture().GetImage().SavePng(Path.Combine(_bpOrdner, name + "_tiefe.png"));
                    // Rock-Probe: zweite Tiefe ohne Kleidung (Haut dahinter: Hand oder Bein im Stoff), sonst nur die Kleidung
                    if (a.Zweck == "rock") { TiefeAn(false, ohneStoff: true); }
                    else { TiefeAn(true); }
                    _fpWarten = 0;
                    _fpSchritt = 6;
                }
                break;
            case 6:
                if (++_fpWarten < FpWarte) { return; }
                {
                    var name = string.Create(CultureInfo.InvariantCulture, $"{a.Name}_b{a.Blicke[_fpBlick]:000}");
                    GetViewport().GetTexture().GetImage().SavePng(Path.Combine(_bpOrdner, name + (a.Zweck == "rock" ? "_tiefe_haut.png" : "_tiefe_stoff.png")));
                    MaskeAn(false);
                    if (a.Zweck == "rock" && _spielfigur is { } sf4)
                    {
                        // Rock-Probe: Maske ohne Kleidung (welche Haut liegt hinter dem Stoff: Hand oder Bein), gleiche Klassen
                        MaskeAn(true);
                        foreach (var mi in sf4.Modell.Kleidung) { mi.Layers &= ~FpEbene; }
                        _fpWarten = 0;
                        _fpSchritt = 7;
                        return;
                    }
                    FigurprobeBildFertig(a, name);
                }
                break;
            case 7:
                if (++_fpWarten < FpWarte) { return; }
                {
                    var name = string.Create(CultureInfo.InvariantCulture, $"{a.Name}_b{a.Blicke[_fpBlick]:000}");
                    GetViewport().GetTexture().GetImage().SavePng(Path.Combine(_bpOrdner, name + "_maske_haut.png"));
                    MaskeAn(false);
                    FigurprobeBildFertig(a, name);
                }
                break;
            case 8:
                if (++_fpWarten < FpWarte) { return; }
                {
                    var name = string.Create(CultureInfo.InvariantCulture, $"{a.Name}_b{a.Blicke[_fpBlick]:000}");
                    GetViewport().GetTexture().GetImage().SavePng(Path.Combine(_bpOrdner, name + "_dehnung.png"));
                    MaskeAn(false);
                    FigurprobeBildFertig(a, name);
                }
                break;
        }
    }

    /// <summary>Ein Bild fertig: Zeile in aufnahmen.json, dann naechster Blick oder naechste Aufnahme.</summary>
    private void FigurprobeBildFertig(FigurAufnahme a, string name)
    {
        if (a.OhneBoden && _fpCullFoto is { } cull && _spielfigur is { } sfb)
        {
            foreach (var mi in sfb.Modell.Haut.Concat(sfb.Modell.Kleidung).Concat(sfb.Modell.Haar)) { mi.Layers &= ~FpEbene; }
            _kamera.CullMask = cull;
        }
        _fpZeilen.Add(Zeile(a, name));
        AufnahmenSchreiben();
        GD.Print(string.Create(CultureInfo.InvariantCulture, $"FIGURPROBE {name} {a.Zweck} figur {_spielfigur?.Knoten.GlobalPosition} auge {_kamera.GlobalPosition} ziel {_fpZiel} nah {_kamera.Near:0.0000} fern {_kamera.Far:0.0}"));
        _fpWarten = 0;
        if (++_fpBlick < a.Blicke.Length) { _fpSchritt = 3; return; }
        _fpI++;
        _fpSchritt = 0;
    }

    /// <summary>Gegenprobe Baustein 6 (<c>--figurprobe-gegenprobe haar</c>): Haar absichtlich 4 mm nach aussen (Netz je Ecke entlang
    /// der Normalen), die Referenzbilder muessen dann rot sein.</summary>
    private void HaarGegenprobe()
    {
        if (_spielfigur is not { } sf) { return; }
        foreach (var mi in sf.Modell.Haar.Where(m => !_fpGeaendert.Contains(m)))
        {
            var alt = mi.Mesh;
            var neu = new ArrayMesh();
            for (var s = 0; s < alt.GetSurfaceCount(); s++)
            {
                var ar = alt.SurfaceGetArrays(s);
                var v = (Vector3[])ar[(int)Mesh.ArrayType.Vertex];
                var n = (Vector3[])ar[(int)Mesh.ArrayType.Normal];
                for (var i = 0; i < v.Length; i++) { v[i] += n[i] * 0.004f; }
                ar[(int)Mesh.ArrayType.Vertex] = v;
                var fmt = alt is ArrayMesh am ? (Mesh.ArrayFormat)((long)am.SurfaceGetFormat(s) & ~0x1FFFL) : 0;
                neu.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, ar, null, null, fmt);
                neu.SurfaceSetMaterial(s, alt.SurfaceGetMaterial(s));
            }
            mi.Mesh = neu;
            HaeutungNeu(mi);
            _fpGeaendert.Add(mi);
        }
    }

    /// <summary>Gegenprobe Durchstich (<c>--figurprobe-gegenprobe haut</c>, Weisung P12-940 Punkt 4): die Haut des Kleids (mit Oberarm,
    /// Oberschenkel; <see cref="FigurModell.HautGegenprobe"/>) unter dem Outfit, 1 cm dicker (je Ecke entlang der Normalen): Haut, die
    /// unter dem Outfit verdeckt sein muss, sticht durch; die Messung Durchstich muss rot sein (sonst ist sie blind).</summary>
    private void HautGegenprobe()
    {
        if (_spielfigur is not { } sf) { return; }
        foreach (var mi in sf.Modell.Haut.Where(m => !_fpGeaendert.Contains(m)))
        {
            var alt = mi.Mesh;
            var neu = new ArrayMesh();
            for (var s = 0; s < alt.GetSurfaceCount(); s++)
            {
                var ar = alt.SurfaceGetArrays(s);
                var v = (Vector3[])ar[(int)Mesh.ArrayType.Vertex];
                var n = (Vector3[])ar[(int)Mesh.ArrayType.Normal];
                for (var i = 0; i < v.Length; i++) { v[i] += n[i] * 0.01f; }
                ar[(int)Mesh.ArrayType.Vertex] = v;
                var fmt = alt is ArrayMesh am ? (Mesh.ArrayFormat)((long)am.SurfaceGetFormat(s) & ~0x1FFFL) : 0;
                neu.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, ar, null, null, fmt);
                neu.SurfaceSetMaterial(s, alt.SurfaceGetMaterial(s));
            }
            mi.Mesh = neu;
            HaeutungNeu(mi);
            _fpGeaendert.Add(mi);
        }
    }

    /// <summary>Gegenprobe Innenseite (<c>--figurprobe-gegenprobe umgedreht</c>, Weisung P12-954 Punkt 1): in jedem Kleidungsnetz
    /// die Dreiecke bis <see cref="FpUmgedrehtRadius"/> um die vorderste Stelle nahe der Mitte (Ruheform, +Z vorn) absichtlich
    /// umgedreht (Reihenfolge der Ecken getauscht): dort zeigt die Kamera die Rueckseite des Stoffs mitten in seiner Vorderseite,
    /// die Messung "Innenseite im Stoff" muss rot sein (sonst ist sie blind).</summary>
    private void UmgedrehtGegenprobe()
    {
        if (_spielfigur is not { } sf) { return; }
        foreach (var mi in sf.Modell.Kleidung.Where(m => !_fpGeaendert.Contains(m)))
        {
            var alt = mi.Mesh;
            var neu = new ArrayMesh();
            for (var s = 0; s < alt.GetSurfaceCount(); s++)
            {
                var ar = alt.SurfaceGetArrays(s);
                var v = (Vector3[])ar[(int)Mesh.ArrayType.Vertex];
                var idx = ar[(int)Mesh.ArrayType.Index].VariantType == Variant.Type.Nil ? null : (int[])ar[(int)Mesh.ArrayType.Index];
                var n = idx?.Length ?? v.Length;
                if (n >= 3 && v.Length > 0)
                {
                    int E(int i) => idx is null ? i : idx[i];
                    var lo = v[0];
                    var hi = v[0];
                    foreach (var p in v) { lo = lo.Min(p); hi = hi.Max(p); }
                    var mitte = (lo + hi) * 0.5f;
                    var best = -1;
                    var bestWert = float.NegativeInfinity;
                    for (var t = 0; t + 2 < n; t += 3)
                    {
                        var c = (v[E(t)] + v[E(t + 1)] + v[E(t + 2)]) / 3f;
                        var wert = c.Z - Math.Abs(c.X - mitte.X) - Math.Abs(c.Y - mitte.Y);
                        if (wert > bestWert) { bestWert = wert; best = t; }
                    }
                    var ziel = (v[E(best)] + v[E(best + 1)] + v[E(best + 2)]) / 3f;
                    if (idx is not null)
                    {
                        for (var t = 0; t + 2 < n; t += 3)
                        {
                            if (((v[idx[t]] + v[idx[t + 1]] + v[idx[t + 2]]) / 3f).DistanceTo(ziel) <= FpUmgedrehtRadius) { (idx[t + 1], idx[t + 2]) = (idx[t + 2], idx[t + 1]); }
                        }
                        ar[(int)Mesh.ArrayType.Index] = idx;
                    }
                }
                var fmt = alt is ArrayMesh am ? (Mesh.ArrayFormat)((long)am.SurfaceGetFormat(s) & ~0x1FFFL) : 0;
                neu.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, ar, null, null, fmt);
                neu.SurfaceSetMaterial(s, alt.SurfaceGetMaterial(s));
            }
            mi.Mesh = neu;
            HaeutungNeu(mi);
            _fpGeaendert.Add(mi);
        }
    }

    private const float FpUmgedrehtRadius = 0.03f;

    private readonly HashSet<MeshInstance3D> _fpGeaendert = [];

    /// <summary>Tiefenbild: jede Flaeche der Maske zeigt ihren Abstand zur Kamera in 0,5 mm (3 Kanaele je 32 Stufen); nurStoff blendet Haut und Haar aus.</summary>
    private void TiefeAn(bool nurStoff, bool ohneStoff = false)
    {
        if (_spielfigur is not { } sf || _fpGemerkt is null) { return; }
        _fpTiefe ??= new ShaderMaterial { Shader = new Shader { Code = FpTiefeCode } };
        foreach (var mi in _fpGemerkt.Keys)
        {
            for (var s = 0; s < mi.Mesh.GetSurfaceCount(); s++) { mi.SetSurfaceOverrideMaterial(s, _fpTiefe); }
            if (nurStoff && !sf.Modell.Kleidung.Contains(mi)) { mi.Layers &= ~FpEbene; }
            if (ohneStoff && sf.Modell.Kleidung.Contains(mi)) { mi.Layers &= ~FpEbene; }
        }
    }

    private ShaderMaterial? _fpTiefe;
    private Shader? _fpMaskeShader;

    private const string FpMaskeCode = """
        shader_type spatial;
        render_mode unshaded, cull_disabled, fog_disabled;
        uniform bool stoff = false;
        uniform vec3 innen[7];
        varying flat vec4 farbe;
        void vertex() { farbe = COLOR; }
        void fragment() {
            // Innenseite je Koerperteil: Nummer des Teils steht im Alpha der Eckfarbe (FpTeile)
            vec3 f = (stoff && !FRONT_FACING) ? innen[clamp(int(farbe.a * 255.0 + 0.5), 0, 6)] : farbe.rgb;
            ALBEDO = mix(f / 12.92, pow((f + 0.055) / 1.055, vec3(2.4)), step(vec3(0.04045), f));
        }
        """;

    /// <summary>Dehnung je Ecke: Wert (x 10, 0..1023) steht schon in Rot und Gruen der Eckfarbe (je Stufe 8 Werte wie die Tiefe; die
    /// Eckfarben haben nur 8 Bit), der Shader gibt sie unveraendert aus.</summary>
    private const string FpDehnungCode = """
        shader_type spatial;
        render_mode unshaded, cull_disabled, fog_disabled;
        varying flat vec4 farbe;
        void vertex() { farbe = COLOR; }
        void fragment() {
            vec3 b = farbe.rgb;
            ALBEDO = mix(b / 12.92, pow((b + 0.055) / 1.055, vec3(2.4)), step(vec3(0.04045), b));
        }
        """;

    private Shader? _fpDehnungShader;

    /// <summary>
    /// A 1.65.0 (Weisung P12-956, Fehlerart Schritt-Lappen/Zacken): auf den Masken-Netzen (nach <see cref="MaskeAn"/>) je Ecke der
    /// Kleidung die Dehnung in der gezeigten Haltung: laengste Kante an der Ecke im Verhaeltnis zur Ruhelage (1 = wie modelliert).
    /// Haut und Haar 0 (sie verdecken nur). Ein Lappen zwischen den Beinen ist eine stark gedehnte Flaeche, ein Zacken eine stark
    /// gedehnte Kante.
    /// </summary>
    private void DehnungAn()
    {
        if (_spielfigur is not { } sf || _fpGemerkt is null) { return; }
        var mat = new ShaderMaterial { Shader = _fpDehnungShader ??= new Shader { Code = FpDehnungCode } };
        var sk = sf.Modell.Skelett;
        foreach (var mi in _fpGemerkt.Keys)
        {
            var m = mi.Mesh;
            var stoff = sf.Modell.Kleidung.Contains(mi) && mi.Skin is not null;
            var haeute = stoff ? FigurNetz.HautVon(sk, mi, null) : null;
            var neu = new ArrayMesh();
            for (var s = 0; s < m.GetSurfaceCount(); s++)
            {
                var ar = m.SurfaceGetArrays(s);
                var n = ((Vector3[])ar[(int)Mesh.ArrayType.Vertex]).Length;
                var farben = new Color[n];
                if (haeute is not null)
                {
                    var h = haeute[s];
                    // modellierte Form = Ecken der Datei (h.V); Massstab Datei -> Skelett als Median aller Kanten (fast alle Kanten
                    // sind ungedehnt; die Ruhehaltung des Skeletts ist NICHT die modellierte Form: dort waere schon Stehen "gedehnt")
                    var p = FigurNetz.Gehaeutet(sk, h);
                    var q = new List<(int U, int W, float Q)>();
                    for (var i = 0; i + 2 < h.Idx.Length; i += 3)
                    {
                        for (var e = 0; e < 3; e++)
                        {
                            var (u, w) = (h.Idx[i + e], h.Idx[i + ((e + 1) % 3)]);
                            var lr = h.V[u].DistanceTo(h.V[w]);
                            if (lr > 1e-6f) { q.Add((u, w, p[u].DistanceTo(p[w]) / lr)); }
                        }
                    }
                    var mass = q.Count > 0 ? q.Select(x => x.Q).Order().ElementAt(q.Count / 2) : 1f;
                    var d = new float[n];
                    foreach (var (u, w, qq) in q)
                    {
                        d[u] = Math.Max(d[u], qq / mass);
                        d[w] = Math.Max(d[w], qq / mass);
                    }
                    // Blau = Ecke im Schritt (1) oder nicht (0), nach ihrer Lage in der Ruhehaltung des Skeletts: zwischen den beiden
                    // Hueftgelenken (seitlich hoechstens ein Drittel ihres Abstands von der Mitte), von 3 cm ueber bis 25 cm unter ihnen,
                    // vorn wie hinten. Die Gewichte allein trennen nicht (beim Fantasy-Outfit haengen auch Knie-Ecken an beiden Beinen).
                    var ruhe = FigurNetz.Gehaeutet(sk, h, sk.GetBoneGlobalRest);
                    var (hl, hr) = (sk.GetBoneGlobalRest(sk.FindBone("thigh_l")).Origin, sk.GetBoneGlobalRest(sk.FindBone("thigh_r")).Origin);
                    var (mitte, quer) = ((hl + hr) * 0.5f, (hl - hr).Normalized());
                    var breite = hl.DistanceTo(hr) / 3f;
                    for (var v = 0; v < n; v++)
                    {
                        var rel = ruhe[v] - mitte;
                        var lage = Math.Abs(rel.Dot(quer)) <= breite && rel.Y <= 0.03f && rel.Y >= -0.25f ? 1 : 0;
                        var c = (int)Math.Clamp(MathF.Round(d[v] * 10f), 0f, 1023f);
                        farben[v] = new Color(((c / 32 * 8) + 4) / 255f, ((c % 32 * 8) + 4) / 255f, ((lage * 64) + 4) / 255f);
                    }
                }
                ar[(int)Mesh.ArrayType.Color] = farben;
                var fmt = m is ArrayMesh am ? (Mesh.ArrayFormat)((long)am.SurfaceGetFormat(s) & ~0x1FFFL) : 0;
                neu.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, ar, null, null, fmt);
            }
            mi.Mesh = neu;
            HaeutungNeu(mi);
            for (var s = 0; s < neu.GetSurfaceCount(); s++) { mi.SetSurfaceOverrideMaterial(s, mat); }
        }
    }

    private const string FpTiefeCode = """
        shader_type spatial;
        render_mode unshaded, cull_disabled, fog_disabled;
        void fragment() {
            float mm = -VERTEX.z / 0.2 * 1000.0;
            float v = clamp(floor(mm * 2.0 + 0.5), 0.0, 32767.0);
            vec3 b = (vec3(floor(v / 1024.0), mod(floor(v / 32.0), 32.0), mod(v, 32.0)) * 8.0 + 4.0) / 255.0;
            ALBEDO = mix(b / 12.92, pow((b + 0.055) / 1.055, vec3(2.4)), step(vec3(0.04045), b));
        }
        """;

    /// <summary>aufnahmen.json (nach jedem Bild neu: ein abgebrochener Lauf bleibt bis dahin auswertbar).</summary>
    private void AufnahmenSchreiben() =>
        File.WriteAllText(Path.Combine(_bpOrdner, "aufnahmen.json"), "{\"format\":1,\n\"renderer\":" + JsonSerializer.Serialize(RenderingServer.GetCurrentRenderingMethod() + " " + RenderingServer.GetCurrentRenderingDriverName())
            + ",\n\"stufe\":" + JsonSerializer.Serialize(Grafik.StufenNamen[Math.Clamp(_g.Stufe, 0, 3)])
            + ",\n\"fertig\":" + (_fpI >= _fpPlan.Count ? "true" : "false")
            + ",\n\"aufnahmen\":[\n" + string.Join(",\n", _fpZeilen) + "\n]}\n");

    /// <summary>
    /// Spielkamera auf die Figur: ganze Figur (Mitte in halber Hoehe) oder nah an einem Knochen, aus dem Blick (Grad, 0 = von vorn),
    /// waagerecht. Die Godot-Kamera des Spiels wird nach der Kamerafuehrung gesetzt (<see cref="FigurprobeKamera"/>): die Regeln der
    /// Spielkamera erlauben keinen so nahen Abstand; Bild, Shader, Licht und Sichtfeld bleiben die des Spiels.
    /// </summary>
    private void KameraAufFigur(Kamera k, FigurAufnahme a, int blick, StadtSpiel sp)
    {
        var einheiten = StadtSzene.Meter;
        var hoehe = _spielfigur?.GroesseM ?? 1.8f;
        var ziel = _fpOrt + new Vector3(0f, hoehe * 0.5f * einheiten, 0f);
        var groesse = a.Groesse > 0f ? a.Groesse : hoehe * 1.12f;
        if (a.Rahmen.StartsWith("nah:", StringComparison.Ordinal) && _spielfigur is { } sf && sf.Modell.Skelett.FindBone(a.Rahmen[4..]) is var b and >= 0)
        {
            ziel = sf.Modell.Skelett.GlobalTransform * sf.Modell.Skelett.GetBoneGlobalPose(b).Origin;
        }
        // P12-954 (Beleg Netz-Stellen): "punkt:x,y,z" = Ort im Skelettraum (m) der gestellten Figur in der Bildmitte
        if (a.Rahmen.StartsWith("punkt:", StringComparison.Ordinal) && _spielfigur is { } sfp)
        {
            var w = a.Rahmen[6..].Split(',').Select(x => float.Parse(x, CultureInfo.InvariantCulture)).ToArray();
            ziel = sfp.Modell.Skelett.GlobalTransform * new Vector3(w[0], w[1], w[2]);
        }
        // P12-956 T5: "ecke:<Netz>:<Flaeche>:<Nummer>" = eine Ecke der Kleidung (aus der Selbstpruefung), ihr Ort in der Haltung,
        // die das Spiel gerade zeigt (lineare Haeutung wie der Shader); ein fester Punkt aus der Pruefung lag beim Kriechen neben der Figur
        if (a.Rahmen.StartsWith("ecke:", StringComparison.Ordinal) && _spielfigur is { } sfe)
        {
            ziel = sfe.Modell.Skelett.GlobalTransform * EckeImSpiel(sfe, a.Rahmen[5..], out var mm);
            _fpEckeTiefe = mm;
        }
        var fov = Mathf.DegToRad(FpSichtfeld);
        var abstand = groesse * einheiten / (2f * MathF.Tan(fov / 2f));
        var d = Mathf.DegToRad(_fpRichtung + blick);
        _fpZiel = ziel;
        var hb = Mathf.DegToRad(a.Neigung);
        _fpAuge = ziel + (new Vector3(MathF.Sin(d) * MathF.Cos(hb), MathF.Sin(hb), MathF.Cos(d) * MathF.Cos(hb)) * abstand);
        // die Fuehrung der Spielkamera steht ueber der Figur (Stadtteile und Schilder wie dort)
        k.Setzen(ziel.X, ziel.Z);
        k.ZielY = ziel.Y;
        k.Drehung = _fpRichtung + blick;
    }

    /// <summary>Ort (Skelettraum) der Ecke "Netz:Flaeche:Nummer" in der aktuellen Haltung und die tiefste Selbstueberlappung an
    /// Kanten dieser Ecke (mm, wie FigurSelbstUeberlappung; 0 = keine). Netz fehlt = Fehler (der Plan passt nicht zur Figur).</summary>
    private static Vector3 EckeImSpiel(Spielfigur sf, string ecke, out float tiefeMm)
    {
        var t = ecke.Split(':');
        var sk = sf.Modell.Skelett;
        var mi = sf.Modell.Kleidung.FirstOrDefault(m => m.Name.ToString() == t[0])
            ?? throw new InvalidOperationException($"Figurprobe: Netz {t[0]} nicht an der Figur");
        var h = FigurNetz.HautVon(sk, mi, null)[int.Parse(t[1], CultureInfo.InvariantCulture)];
        var v = int.Parse(t[2], CultureInfo.InvariantCulture);
        var p = FigurNetz.Gehaeutet(sk, h);
        var netz = FigurSelbstUeberlappung.Netz.Von(FigurNetz.Gehaeutet(sk, h, sk.GetBoneGlobalRest), h.Idx);
        tiefeMm = FigurSelbstUeberlappung.KreuzungenMitOrt(netz, p).Where(x => x.Kante.Item1 == v || x.Kante.Item2 == v)
            .Select(x => x.Tiefe * 1000f).DefaultIfEmpty(0f).Max();
        return p[v];
    }

    private float _fpEckeTiefe;

    private uint? _fpCullFoto;

    private Vector3? _fpAuge;
    private Vector3 _fpZiel;

    /// <summary>Aus <see cref="KameraSetzen"/> nach der Kamerafuehrung: Godot-Kamera der Probe, Schilder der Haeuser aus.</summary>
    private void FigurprobeKamera()
    {
        if (!_fpAn || _fpAuge is not { } auge) { return; }
        _kamera.LookAtFromPosition(auge, _fpZiel, Vector3.Up);
        // P12-956 T5: Aufnahme "ohne Boden" (Blick von unten auf Stellen am Boden, z. B. beim Kriechen): im Foto nur die Figur, Licht
        // und Himmel wie im Spiel; die Masken setzen ihre Ebene selbst
        _fpCullFoto ??= _kamera.CullMask;
        if (_fpI < _fpPlan.Count && _fpPlan[_fpI].OhneBoden && _fpGemerkt is null && _spielfigur is { } sfb)
        {
            foreach (var mi in sfb.Modell.Haut.Concat(sfb.Modell.Kleidung).Concat(sfb.Modell.Haar)) { mi.Layers |= FpEbene; }
            _kamera.CullMask = FpEbene;
        }
        // ohne Versatz der Bedienelemente (die Spielkamera verschiebt das Bild um Kopfzeile und Tafel), festes Sichtfeld
        _kamera.Projection = Camera3D.ProjectionType.Perspective;
        _kamera.KeepAspect = Camera3D.KeepAspectEnum.Height;
        _kamera.Fov = FpSichtfeld;
        // naechste Ebene: ein Viertel des Abstands (die Figur liegt ganz dahinter, die Tiefe bleibt genau)
        _kamera.Near = Math.Max(0.002f, auge.DistanceTo(_fpZiel) * 0.25f);
        if (_schildEbene is not null) { _schildEbene.Visible = false; }
    }

    /// <summary>Maske an (jede Flaeche eigene Farbe ohne Licht, Kamera sieht nur die Figur, schwarzer Grund) oder zurueck.</summary>
    private void MaskeAn(bool an)
    {
        if (_spielfigur is not { } sf) { return; }
        if (an)
        {
            _fpGemerkt = [];
            _fpKlassen = [];
            // flat: jedes Dreieck ganz in der Farbe einer Ecke (sonst mischt Godot an Grenzen zweier Klassen Zwischenfarben)
            // Innenseite der Kleidung (Rueckseite eines Dreiecks) als eigene Klasse: so sieht die Messung, wo man in den Stoff hineinsieht
            var mat = new ShaderMaterial { Shader = _fpMaskeShader ??= new Shader { Code = FpMaskeCode } };
            var matStoff = new ShaderMaterial { Shader = _fpMaskeShader };
            matStoff.SetShaderParameter("stoff", true);
            // A 1.65.0 (P12-948, Vorschlag angenommen: Koerperteil am Rand je Bildpunkt aus dem Knochen, genauer, nicht weicher): die
            // Innenseite bekommt je Koerperteil eine eigene Klasse (vorher eine fuer alles: die Innenseite des Pullover-Saums an der
            // Huefte zaehlte als "Aermel hohl", der Spalt zwischen Revers und Arm hatte am Rand nur einen Teil)
            var ic = FpTeile.Select(t => NeueKlasse("innen", "Innenseite", 0, "", "", null, t)).Select(c => new Vector3(c.R, c.G, c.B)).ToArray();
            matStoff.SetShaderParameter("innen", ic);
            foreach (var mi in sf.Modell.Haut.Concat(sf.Modell.Kleidung).Concat(sf.Modell.Haar))
            {
                var alt = mi.Mesh;
                var mats = Enumerable.Range(0, alt.GetSurfaceCount()).Select(i => mi.GetSurfaceOverrideMaterial(i)).ToArray();
                _fpGemerkt[mi] = (alt, mats);
                var neu = new ArrayMesh();
                var art = sf.Modell.Haut.Contains(mi) ? "haut" : sf.Modell.Haar.Contains(mi) ? "haar" : "kleidung";
                var istKoerper = mi == sf.Modell.HautNetz;
                var haut = istKoerper ? FigurNetz.HautVon(sf.Modell.Skelett, mi, null) : null;
                var stoffHaut = art == "kleidung" && mi.Skin is not null ? FigurNetz.HautVon(sf.Modell.Skelett, mi, null) : null;
                for (var s = 0; s < alt.GetSurfaceCount(); s++)
                {
                    var ar = alt.SurfaceGetArrays(s);
                    var n = ((Vector3[])ar[(int)Mesh.ArrayType.Vertex]).Length;
                    var farben = new Color[n];
                    var matName = mats[s]?.ResourceName ?? alt.SurfaceGetMaterial(s)?.ResourceName ?? "";
                    // A 1.65.0 (P12-945): Strumpf im Haut-Netz (FigurStrumpf) ist Stoff (je Koerperteil wie die Kleidung), nie Haut
                    var strumpf = haut is not null && FigurStrumpf.IstStrumpf(matName);
                    if (strumpf)
                    {
                        var h = haut![s];
                        var je = new Dictionary<string, Color>(StringComparer.Ordinal);
                        for (var v = 0; v < n; v++)
                        {
                            var t = Teil(sf.Modell.Skelett.GetBoneName(h.Knochen[h.Bo[(v * h.St) + FigurNetz.Staerkster(h, v)]]));
                            if (!je.TryGetValue(t, out var c)) { c = je[t] = NeueKlasse("kleidung", mi.Name, s, matName, "", null, t); }
                            farben[v] = MitTeil(c, t);
                        }
                    }
                    else if (haut is not null)
                    {
                        var h = haut[s];
                        var je = new Dictionary<string, Color>(StringComparer.Ordinal);
                        // nur in den Bildern der Rock-Probe (Zweck "rock"): sonst bliebe die Pruefszene unveraendert
                        var kanteNah = _fpPlan[_fpI].Zweck == "rock" ? RockKanteNah(sf, haut, s) : [];
                        for (var v = 0; v < n; v++)
                        {
                            var kn = sf.Modell.Skelett.GetBoneName(h.Knochen[h.Bo[(v * h.St) + FigurNetz.Staerkster(h, v)]]);
                            var (g, t) = (kanteNah.Contains(v) ? "schnittkante" : HautGruppe(kn), Teil(kn));
                            if (!je.TryGetValue(g + "|" + t, out var c)) { c = je[g + "|" + t] = NeueKlasse("haut", mi.Name, s, matName, g, null, t); }
                            farben[v] = c;
                        }
                    }
                    else
                    {
                        if (stoffHaut is not null)
                        {
                            // Stoff je Koerperteil (Arm/Bein je Seite, Rumpf): Luecke zwischen zwei Teilen ist kein Loch im Stoff
                            var h = stoffHaut[s];
                            var soll = SollStoff(sf, mats[s]);
                            var je = new Dictionary<string, Color>(StringComparer.Ordinal);
                            for (var v = 0; v < n; v++)
                            {
                                var t = Teil(sf.Modell.Skelett.GetBoneName(h.Knochen[h.Bo[(v * h.St) + FigurNetz.Staerkster(h, v)]]));
                                if (!je.TryGetValue(t, out var c)) { c = je[t] = NeueKlasse(art, mi.Name, s, matName, "", soll, t); }
                                farben[v] = MitTeil(c, t);
                            }
                        }
                        else
                        {
                            var c = NeueKlasse(art, mi.Name, s, matName, "", art == "kleidung" ? SollStoff(sf, mats[s]) : null, "");
                            Array.Fill(farben, MitTeil(c, ""));
                        }
                    }
                    ar[(int)Mesh.ArrayType.Color] = farben;
                    // Formate der Zusatzkanaele (CUSTOM0..3) und Schalter (8 Knochen je Ecke) wie das Original, sonst nimmt Godot die Flaeche nicht
                    var fmt = alt is ArrayMesh am ? (Mesh.ArrayFormat)((long)am.SurfaceGetFormat(s) & ~0x1FFFL) : 0;
                    neu.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, ar, null, null, fmt);
                }
                mi.Mesh = neu;
                HaeutungNeu(mi);
                if (neu.GetSurfaceCount() != alt.GetSurfaceCount()) { throw new InvalidOperationException($"Maske {mi.Name}: {neu.GetSurfaceCount()} statt {alt.GetSurfaceCount()} Flaechen"); }
                for (var s = 0; s < neu.GetSurfaceCount(); s++)
                {
                    var stoffFl = art == "kleidung" || FigurStrumpf.IstStrumpf(mats[s]?.ResourceName ?? alt.SurfaceGetMaterial(s)?.ResourceName ?? "");
                    mi.SetSurfaceOverrideMaterial(s, stoffFl ? matStoff : mat);
                }
                mi.Layers |= FpEbene;
            }
            _fpSchwarz ??= new Godot.Environment { BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = Colors.Black, TonemapMode = Godot.Environment.ToneMapper.Linear };
            _kamera.Environment = _fpSchwarz;
            _fpCull = _kamera.CullMask;
            _kamera.CullMask = FpEbene;
        }
        else if (_fpGemerkt is not null)
        {
            foreach (var (mi, (netz, mats)) in _fpGemerkt)
            {
                mi.Mesh = netz;
                HaeutungNeu(mi);
                for (var s = 0; s < mats.Length; s++) { mi.SetSurfaceOverrideMaterial(s, mats[s]); }
                mi.Layers &= ~FpEbene;
            }
            _fpGemerkt = null;
            _kamera.Environment = null;
            _kamera.CullMask = _fpCull;
        }
    }

    /// <summary>Nach dem Tausch des Netzes die Haeutung neu binden (sonst zeichnet Godot das neue Netz in der Ruhelage der Datei).</summary>
    private static void HaeutungNeu(MeshInstance3D mi)
    {
        var (skin, pfad) = (mi.Skin, mi.Skeleton);
        mi.Skin = null;
        mi.Skeleton = new NodePath("");
        mi.Skeleton = pfad;
        mi.Skin = skin;
    }

    /// <summary>Abstand (m) zur Schnittkante, bis zu dem Bein-Haut in der Maske die Klasse "schnittkante" bekommt (Rock-Zusatz Teil 7).</summary>
    public const float RockKanteAbstand = 0.01f;

    /// <summary>
    /// Ecken der Flaeche s des Koerpers, die naeher als <see cref="RockKanteAbstand"/> an der Schnittkante der Bein-Haut liegen (nur mit Rock):
    /// Rand-Ecken der Bein-Haut (Kante an nur einem Dreieck) in Ruhe nicht tiefer als der Rock, wie FigurRockPruefung die Kante bestimmt.
    /// Sieht die Kamera diese Haut, kommt das Bein am Rock vorbei oder durch ihn hindurch (das Bein sieht abgeschnitten aus).
    /// </summary>
    private static HashSet<int> RockKanteNah(Spielfigur sf, IReadOnlyList<FigurHaut> haut, int s)
    {
        var r = new HashSet<int>();
        var sk = sf.Modell.Skelett;
        var rock = sf.Modell.Kleidung.Where(m => FigurRock.IstRock(m.Name.ToString())).SelectMany(m => FigurNetz.HautVon(sk, m, null)).ToList();
        if (rock.Count == 0) { return r; }
        var rockMinY = rock.SelectMany(h => h.Punkte.Select(v => h.V[v].Y)).Min();
        static (long, long, long) Lage(Vector3 q) => ((long)Math.Round(q.X * 1e5), (long)Math.Round(q.Y * 1e5), (long)Math.Round(q.Z * 1e5));
        var zahl = new Dictionary<((long, long, long), (long, long, long)), int>();
        foreach (var h in haut)
        {
            for (var i = 0; i + 2 < h.Idx.Length; i += 3)
            {
                for (var j = 0; j < 3; j++)
                {
                    var a = Lage(h.V[h.Idx[i + j]]);
                    var b = Lage(h.V[h.Idx[i + ((j + 1) % 3)]]);
                    if (a == b) { continue; }
                    var key = a.CompareTo(b) < 0 ? (a, b) : (b, a);
                    zahl[key] = zahl.GetValueOrDefault(key) + 1;
                }
            }
        }
        var rand = zahl.Where(x => x.Value == 1).SelectMany(x => new[] { x.Key.Item1, x.Key.Item2 }).ToHashSet();
        var kante = haut.SelectMany(h => h.Punkte.Where(v => FigurRockPruefung.IstBein(sk, h, v) && h.V[v].Y >= rockMinY && rand.Contains(Lage(h.V[v]))).Select(v => h.V[v])).ToList();
        if (kante.Count == 0) { return r; }
        var hs = haut[s];
        foreach (var v in hs.Punkte)
        {
            if (!FigurRockPruefung.IstBein(sk, hs, v)) { continue; }
            var q = hs.V[v];
            if (kante.Any(k => k.DistanceTo(q) <= RockKanteAbstand)) { r.Add(v); }
        }
        return r;
    }

    /// <summary>Koerperteile der Innenseiten-Klassen; die Nummer steht im Alpha der Eckfarbe (0 = ohne Teil, Stoff ohne Haeutung).</summary>
    private static readonly string[] FpTeile = ["", "arm_l", "arm_r", "bein_l", "bein_r", "rumpf", "kopf"];

    /// <summary>Klassenfarbe mit der Nummer des Koerperteils im Alpha (fuer die Innenseite je Teil).</summary>
    private static Color MitTeil(Color c, string teil) => new(c.R, c.G, c.B, Math.Max(0, Array.IndexOf(FpTeile, teil)) / 255f);

    /// <summary>Koerperteil eines Knochens: arm_l/arm_r, bein_l/bein_r, kopf, sonst rumpf (Seite aus der Endung _l/_r).</summary>
    private static string Teil(string knochen)
    {
        var kl = knochen.ToLowerInvariant();
        var seite = kl.EndsWith("_l", StringComparison.Ordinal) ? "_l" : kl.EndsWith("_r", StringComparison.Ordinal) ? "_r" : "";
        return FigurNetz.Gruppe(knochen) switch
        {
            "hand" or "unterarm" or "oberarm" when seite != "" => "arm" + seite,
            "fuss" or "wade" or "oberschenkel" when seite != "" => "bein" + seite,
            _ => kl.StartsWith("head", StringComparison.Ordinal) || kl.StartsWith("neck", StringComparison.Ordinal) ? "kopf" : "rumpf",
        };
    }

    /// <summary>Koerpergruppe einer Haut-Ecke: wie die Pruefungen (<see cref="FigurNetz.Gruppe"/>), dazu Kopf und Hals.</summary>
    private static string HautGruppe(string knochen)
    {
        var kl = knochen.ToLowerInvariant();
        if (kl.StartsWith("head", StringComparison.Ordinal)) { return "kopf"; }
        if (kl.StartsWith("neck", StringComparison.Ordinal)) { return "hals"; }
        var g = FigurNetz.Gruppe(knochen);
        return g == "" ? "rumpf" : g;
    }

    /// <summary>Sollfarbe eines Stoffs (gewaehlte Farbe mal Faktor, <see cref="FigurFarbPruefung.Soll"/>), null = feste Farbe.</summary>
    private float[]? SollStoff(Spielfigur sf, Material? m)
    {
        if (m is null || _fpAussehen is null) { return null; }
        var (modell, farben) = Outfits.Traegt(_fpAussehen);
        var hex = farben.Count > 0 ? farben[0].Value as string : null;
        // A 1.65.0 (Fund Pruefbild-Grenzen, P12-939): wie Spielfigur.Einfaerben ersetzt beim Alltag die Kleidungsfarbe "oberteil"
        // die Oberteil-Farbe der Anlage (vorher Soll aus aussehen.oberteil: 8 von 47 Farb-Rot waren Messfehler)
        if (modell == "alltag") { hex = farben["oberteil"] as string ?? FigurAnlageFarben.Kapsel(_fpAussehen).Item1; }
        if (hex is null) { return null; }
        return FigurFarbPruefung.Soll(sf.Modell.Koerper, modell, m.ResourceName, Color.FromHtml(hex)) is { } v ? [v.X, v.Y, v.Z] : null;
    }

    /// <summary>Naechste feste Maskenfarbe (Stufen 0, 64, 128, 191, 255 je Kanal, ohne Schwarz).</summary>
    private Color NeueKlasse(string art, string netz, int flaeche, string material, string gruppe, float[]? soll, string teil)
    {
        int[] st = [0, 64, 128, 191, 255];
        var i = _fpKlassen.Count + 1;
        // Reihenfolge so, dass benachbarte Nummern weit auseinander liegen (Kanten mischen nie zu einer anderen Klasse)
        var (r, g, b) = (st[(i * 2) % 5], st[(i / 5 * 3) % 5], st[(i / 25) % 5]);
        if (i >= 125) { throw new InvalidOperationException("zu viele Flaechen fuer die Maske"); }
        _fpKlassen.Add(new FpKlasse(r, g, b, art, netz, flaeche, material, gruppe, soll, teil));
        return Color.Color8((byte)r, (byte)g, (byte)b);
    }

    /// <summary>Eine Zeile von aufnahmen.json (was das Bild zeigt, Klassen der Maske, Soll, markierte Stellen im Bild).</summary>
    private string Zeile(FigurAufnahme a, string name)
    {
        var aus = _fpAussehen ?? new PyObjekt();
        var (oberteil, haut, haar) = FigurAnlageFarben.Kapsel(aus);
        var sf = _spielfigur!;
        var sb = new StringBuilder();
        sb.Append(CultureInfo.InvariantCulture, $" {{\"name\":\"{name}\",\"aufnahme\":\"{a.Name}\",\"zweck\":\"{a.Zweck}\",\"blick\":{a.Blicke[_fpBlick]},\"tun\":\"{a.Tun}\",\"zeit\":{a.Zeit:0.000},\"rahmen\":\"{a.Rahmen}\",\"groesse\":{a.Groesse:0.000},\"neigung\":{a.Neigung:0.0}");
        sb.Append(",\"koerper\":").Append(JsonSerializer.Serialize(sf.Modell.Koerper)).Append(",\"kleidung\":").Append(JsonSerializer.Serialize(sf.Modell.KleidungName));
        sb.Append(",\"aussehen\":").Append(JsonSerializer.Serialize(aus.ToDictionary(x => x.Key, x => x.Value is PyObjekt p ? (object?)p.ToDictionary(y => y.Key, y => y.Value) : x.Value)));
        sb.Append(",\"haut\":").Append(JsonSerializer.Serialize(haut)).Append(",\"haar\":").Append(JsonSerializer.Serialize(Haarfarben.Von(aus))).Append(",\"oberteil\":").Append(JsonSerializer.Serialize(oberteil));
        sb.Append(",\"sichtbar_soll\":").Append(JsonSerializer.Serialize(FigurSoll.Sichtbar(sf.Modell.Koerper, sf.Modell.KleidungName).Order().ToArray()));
        if (a.Stelle is not null) { sb.Append(",\"stelle\":").Append(JsonSerializer.Serialize(a.Stelle)); }
        if (a.Punkte is { Length: > 0 })
        {
            var sk = sf.Modell.Skelett;
            var px = a.Punkte.Select(p => sk.GlobalTransform * new Vector3(p[0], p[1], p[2])).Where(w => !_kamera.IsPositionBehind(w))
                .Select(w => _kamera.UnprojectPosition(w)).Select(q => new[] { MathF.Round(q.X, 1), MathF.Round(q.Y, 1) }).ToArray();
            sb.Append(",\"punkte_px\":").Append(JsonSerializer.Serialize(px));
        }
        sb.Append(",\"klassen\":[");
        sb.Append(string.Join(",", _fpKlassen.Select(c => JsonSerializer.Serialize(new { farbe = new[] { c.R, c.G, c.B }, art = c.Art, netz = c.Netz, flaeche = c.Flaeche, material = c.Material, gruppe = c.Gruppe, teil = c.Teil, soll = c.Soll }))));
        sb.Append("]}");
        return sb.ToString();
    }
}
