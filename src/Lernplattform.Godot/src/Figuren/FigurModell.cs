// A 1.62.0 (Weisung P12-861): eine Figur aus den fertigen Figurteilen (res://figuren) zusammensetzen: Koerper mit der Haut der
// gewaehlten Kleidung, Kleidung, Frisur (unter der Kapuze die Kapuzen-Fassung, P12-858), Bart; nah oder Fernfassung.
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel.Figuren;

public sealed class FigurModell
{
    public required Node3D Wurzel { get; init; }
    public required Skeleton3D Skelett { get; init; }
    public List<MeshInstance3D> Haut { get; } = [];
    public List<MeshInstance3D> Kleidung { get; } = [];
    public List<MeshInstance3D> Haar { get; } = [];
    public required string Koerper { get; init; }
    public required string KleidungName { get; init; }

    private readonly Dictionary<MeshInstance3D, string> _stelle = [];
    private readonly Dictionary<MeshInstance3D, string> _modell = [];

    /// <summary>A 1.65.0: Stelle eines Kleidungsnetzes (oberteil, unterteil, schuhe); ohne Mischung nach dem Namen.</summary>
    public string StelleVon(MeshInstance3D netz) => _stelle.TryGetValue(netz, out var s) ? s : FigurMischung.Stelle(KleidungName, netz.Name.ToString());

    /// <summary>A 1.65.0: Modell, aus dem ein Kleidungsnetz kommt (ohne Mischung die Kleidung).</summary>
    public string ModellVon(MeshInstance3D netz) => _modell.TryGetValue(netz, out var m) ? m : KleidungName;

    /// <summary>Hoehe der UBC-Datei in Metern (Ruhehaltung, groesstes Netz), fuer die Spielgroesse.</summary>
    public float DateiHoehe { get; init; }

    private static readonly Dictionary<string, PackedScene> Szenen = [];

    private static Node3D Neu(string datei)
    {
        var pfad = $"res://{FigurTabelle.Ordner}/{datei}";
        if (!Szenen.TryGetValue(pfad, out var s))
        {
            s = GD.Load<PackedScene>(pfad) ?? throw new InvalidOperationException("Figurteil fehlt: " + pfad);
            Szenen[pfad] = s;
        }
        var n = s.Instantiate<Node3D>();
        foreach (var m in NetzeVon(n))
        {
            MaterialSetzen(m.Mesh);
            // Godot rechnet die Sichtbox gehaeuteter Netze aus der Ruhehaltung: Kapuze und Haar (nur um den Kopf) fielen beim
            // Hocken/Robben aus dem Bild, sobald die Kamera nah am Kopf ist. Feste Box um jede moegliche Haltung (Dateimeter).
            m.CustomAabb = Sichtbox;
        }
        // Wimpern dunkel lassen (P12-881 Fund 5): eigene Flaeche im Brauen-Netz des Koerpers
        FigurWimpern.Abtrennen(n, NetzeVon(n).ToList());
        return n;
    }

    /// <summary>Sichtbox jedes Figur-Netzes (Dateimeter): 1,6 m um die Mitte, Boden bis 2,3 m, deckt Robben bis Springen.</summary>
    public static readonly Aabb Sichtbox = new(new Vector3(-1.6f, -0.3f, -1.6f), new Vector3(3.2f, 2.6f, 3.2f));

    private static readonly HashSet<ulong> MitMaterial = [];
    private static readonly Dictionary<string, Material> Materialien = [];

    /// <summary>Material je Flaeche aus materialien/&lt;Name&gt;.tres (die glb enthalten keine Bilder, Texturen je einmal).</summary>
    private static void MaterialSetzen(Mesh mesh)
    {
        if (!MitMaterial.Add(mesh.GetInstanceId())) { return; }
        for (var k = 0; k < mesh.GetSurfaceCount(); k++)
        {
            var name = mesh.SurfaceGetMaterial(k)?.ResourceName ?? "";
            if (name == "") { throw new InvalidOperationException("Figurteil ohne Materialname"); }
            if (!Materialien.TryGetValue(name, out var mat))
            {
                mat = GD.Load<Material>($"res://{FigurTabelle.Ordner}/materialien/{name}.tres") ?? throw new InvalidOperationException("Material fehlt: " + name);
                Materialien[name] = mat;
            }
            mesh.SurfaceSetMaterial(k, mat);
        }
    }

    private static FigurDaten? _daten;

    /// <summary>Fusshoehen und Dateihoehen aus <c>fusshoehe.json</c> (Bau-Werkzeug).</summary>
    public static FigurDaten Tabelle()
    {
        if (_daten is null)
        {
            using var f = Godot.FileAccess.Open($"res://{FigurTabelle.Ordner}/fusshoehe.json", Godot.FileAccess.ModeFlags.Read) ?? throw new InvalidOperationException("fusshoehe.json fehlt");
            _daten = FigurFusshoehe.Lesen(f.GetAsText());
        }
        return _daten;
    }

    private static Skeleton3D SkelettVon(Node n) => n.FindChildren("*", "Skeleton3D", true, false).OfType<Skeleton3D>().First();

    private static IEnumerable<MeshInstance3D> NetzeVon(Node n) => n.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>().ToList();

    public static bool IstFern(string name) => name.EndsWith("_fern", StringComparison.Ordinal);

    private static string Grund(string name) => IstFern(name) ? name[..^5] : name;

    /// <summary>Netze einer anderen Teil-Datei (gleiches UBC-Skelett) an <paramref name="sk"/> haengen (Bindung nach Knochennamen).</summary>
    private static List<MeshInstance3D> Uebernehmen(Skeleton3D sk, Node3D teil, Func<string, bool> nimm)
    {
        var tsk = SkelettVon(teil);
        var r = new List<MeshInstance3D>();
        foreach (var m in NetzeVon(teil))
        {
            if (!nimm(m.Name)) { continue; }
            var neu = new Skin();
            for (var i = 0; i < m.Skin.GetBindCount(); i++) { neu.AddNamedBind(FigurNetz.KnochenName(tsk, m.Skin, i), m.Skin.GetBindPose(i)); }
            m.GetParent().RemoveChild(m);
            m.Owner = null;
            sk.AddChild(m);
            m.Skin = neu;
            m.Skeleton = new NodePath("..");
            m.Transform = Transform3D.Identity;
            r.Add(m);
        }
        teil.Free();
        return r;
    }

    /// <summary>
    /// Nur fuer die Gegenprobe der Pruefszene (<c>--figurprobe-gegenprobe haut</c>, Weisung P12-940 Punkt 4): statt der Haut des Outfits
    /// die Haut dieses Outfits (z. B. "kleid", mit Oberarm und Oberschenkel), damit unter dem Outfit verdeckte Haut da ist. Sonst null.
    /// </summary>
    public static string? HautGegenprobe { get; set; }

    /// <param name="fern">true = Fernfassung, false = Nahfassung, null = beide (E3 Leute: Wechsel nach Abstand, <see cref="FigurZusammen"/>).</param>
    public static FigurModell Bauen(string koerper, string kleidung, string? frisur, bool bart, bool? fern, bool rohesHaar = false)
    {
        var w = Neu($"koerper_{koerper}.glb");
        var sk = SkelettVon(w);
        // Dateihoehe wie in den Proben (groesstes Netz der Ruhehaltung vor dem Haut-Schnitt), vom Bau-Werkzeug gemessen
        var hoehe = Tabelle().Hoehe[koerper];
        var mod = new FigurModell { Wurzel = w, Skelett = sk, Koerper = koerper, KleidungName = kleidung, DateiHoehe = hoehe };
        // A 1.65.0 (Weisung P12-958): gemischte Kleidung nimmt die Haut aller beteiligten Modelle und setzt sie je Koerpergruppe zusammen
        var mischung = FigurMischung.IstMischung(kleidung);
        var (mo, mu, ms) = FigurMischung.Teile(kleidung);
        var hautVon = mischung ? new HashSet<string> { mo, mu, ms } : [kleidung];
        var quellen = new List<MeshInstance3D>();
        foreach (var m in NetzeVon(w))
        {
            var n = m.Name.ToString();
            var haut = Grund(n).StartsWith("Haut_", StringComparison.Ordinal);
            var behalten = (fern is null || IstFern(n) == fern) && (!haut || (HautGegenprobe is { } hg ? Grund(n) == "Haut_" + hg : hautVon.Contains(Grund(n)[5..])));
            if (!behalten) { m.GetParent().RemoveChild(m); m.Free(); continue; }
            if (mischung && haut) { quellen.Add(m); continue; }
            mod.Haut.Add(m);
        }
        if (mischung)
        {
            foreach (var f in new bool[] { false, true }.Where(x => fern is null || fern == x))
            {
                mod.Haut.Add(HautMischen(sk, kleidung, quellen.Where(q => IstFern(q.Name.ToString()) == f).ToList(), f));
            }
            foreach (var q in quellen) { q.GetParent().RemoveChild(q); q.Free(); }
            foreach (var modell in new[] { mo, mu, ms }.Distinct())
            {
                var mm = modell;
                foreach (var netz in Uebernehmen(sk, Neu($"kleidung_{koerper}_{modell}.glb"), n => (fern is null || IstFern(n) == fern) && FigurMischung.Nimmt(kleidung, mm, n)))
                {
                    mod.Kleidung.Add(netz);
                    mod._stelle[netz] = FigurMischung.Stelle(mm, netz.Name.ToString());
                    mod._modell[netz] = mm;
                }
            }
        }
        else
        {
            mod.Kleidung.AddRange(Uebernehmen(sk, Neu($"kleidung_{koerper}_{kleidung}.glb"), n => fern is null || IstFern(n) == fern));
        }
        // rohesHaar nur fuer die Gegenprobe der Pruefung: Frisur unveraendert auch unter der Kapuze (sticht durch)
        var haarName = FigurTabelle.MitKapuze(kleidung) && !rohesHaar ? "Haar_kapuze" : "Haar";
        if (frisur is not null) { mod.Haar.AddRange(Uebernehmen(sk, Neu($"frisur_{koerper}_{frisur}.glb"), n => (fern is null || IstFern(n) == fern) && Grund(n) == haarName)); }
        if (bart) { mod.Haar.AddRange(Uebernehmen(sk, Neu($"frisur_{koerper}_bart.glb"), n => (fern is null || IstFern(n) == fern) && Grund(n) == haarName)); }
        return mod;
    }

    /// <summary>
    /// A 1.65.0 (Weisung P12-958): Haut einer gemischten Kleidung aus den gebauten Hauten der Modelle (gleiches Koerpernetz, gleiche
    /// Knochen-Bindung): jedes Dreieck nach der Koerpergruppe seiner ersten Ecke (wie die Pruefung der sichtbaren Haut) aus der Haut
    /// des Stuecks, das diese Gruppe bedeckt (<see cref="FigurMischung.HautQuelle"/>). Nichts wird neu geschnitten oder verschoben.
    /// </summary>
    private static MeshInstance3D HautMischen(Skeleton3D sk, string kleidung, List<MeshInstance3D> quellen, bool fern)
    {
        var netz = new ArrayMesh();
        Skin? skin = null;
        foreach (var q in quellen)
        {
            var modell = Grund(q.Name.ToString())[5..];
            if (skin is null) { skin = q.Skin; }
            else if (skin.GetBindCount() != q.Skin.GetBindCount()
                || Enumerable.Range(0, skin.GetBindCount()).Any(i => FigurNetz.KnochenName(sk, skin, i) != FigurNetz.KnochenName(sk, q.Skin, i)))
            {
                throw new InvalidOperationException("Haut mit anderer Knochen-Bindung: " + q.Name);
            }
            for (var k = 0; k < q.Mesh.GetSurfaceCount(); k++)
            {
                var ar = q.Mesh.SurfaceGetArrays(k);
                var idx = (int[])ar[(int)Mesh.ArrayType.Index];
                var bo = (int[])ar[(int)Mesh.ArrayType.Bones];
                var we = (float[])ar[(int)Mesh.ArrayType.Weights];
                var st = bo.Length / ((Vector3[])ar[(int)Mesh.ArrayType.Vertex]).Length;
                var neu = new List<int>();
                for (var t = 0; t + 2 < idx.Length; t += 3)
                {
                    var v = idx[t];
                    var best = 0;
                    for (var j = 1; j < st; j++) { if (we[(v * st) + j] > we[(v * st) + best]) { best = j; } }
                    var g = FigurNetz.Gruppe(FigurNetz.KnochenName(sk, q.Skin, bo[(v * st) + best]));
                    if (FigurMischung.HautQuelle(kleidung, g) == modell) { neu.Add(idx[t]); neu.Add(idx[t + 1]); neu.Add(idx[t + 2]); }
                }
                if (neu.Count == 0) { continue; }
                FigurNetz.Kompakt(ar, [.. neu]);
                netz.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, ar, null, null, FigurNetz.Format(q.Mesh, k, st));
                netz.SurfaceSetMaterial(netz.GetSurfaceCount() - 1, q.Mesh.SurfaceGetMaterial(k));
            }
        }
        var mi = new MeshInstance3D { Name = "Haut_" + kleidung + (fern ? "_fern" : ""), Mesh = netz, Skin = skin, CustomAabb = Sichtbox };
        sk.AddChild(mi);
        mi.Skeleton = new NodePath("..");
        return mi;
    }

    /// <summary>Skala fuer die Spielgroesse (ganze Figur gleichmaessig, B2P-30 Abschnitt 1).</summary>
    public float Skala => FigurTabelle.Groesse(Koerper) / DateiHoehe;

    /// <summary>Netze der Kopfbedeckung (Kapuze) der Kleidung.</summary>
    public IEnumerable<MeshInstance3D> Kopfbedeckung => Kleidung.Where(m => FigurNetz.IstKopfbedeckung(Grund(m.Name)));

    /// <summary>Hautnetz der gewaehlten Kleidung (ohne Augen und Augenbrauen).</summary>
    public MeshInstance3D? HautNetz => Haut.FirstOrDefault(m => Grund(m.Name).StartsWith("Haut_", StringComparison.Ordinal));

    public int Dreiecke => Haut.Concat(Kleidung).Concat(Haar).Sum(m => FigurNetz.Dreiecke(m.Mesh));
}
