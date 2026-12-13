// A 1.62.0 (Weisung P12-861, Schritt E1): Bau-Werkzeug der Figurteile. Laeuft nur beim Bau am Rechner, nie im Spiel:
//   Godot --headless --path src/Lernplattform.Godot -- --figuren-bauen <quellen> <ziel>
// <quellen> (nie im Repo): ubc/ (Quaternius "Universal Base Characters[Standard]"), mco/ ("Modular Character Outfits -
// Fantasy[Standard]"), ual1/UAL1_RM.glb (Universal Animation Library Source, von Nico gekauft, CC0; Rohdatei nie ins Repo),
// alltag/<Male|Female>/<W>_Alltag2.gltf (eigene Alltagskleidung, Werkzeug mach_kleid2.py). Schreibt fertige glb nach <ziel>:
//   koerper_<k>.glb       Skelett, Augen, Augenbrauen, Haut je Kleidung (Haut_<kleidung>, Haut-Schnitt P12-852/855) + Fernfassung
//   kleidung_<k>_<n>.glb  Kleidung unveraendert (Peasant, Ranger) bzw. eigene Alltagskleidung + Fernfassung
//   frisur_<k>_<f>.glb    Frisur (Haar) und Kapuzen-Fassung (Haar_kapuze, P12-858) + Fernfassung
//   bewegungen.glb        die Bewegungen des Spiels aus UAL1 (unveraendert, nur ausgewaehlt; ohne Netz)
//   fusshoehe.json        Hoehe je Bewegung und Bild, damit der tiefste Ballen wie beim UAL-Original steht (P12-851 a)
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using Godot;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel.Figuren;

public sealed class FigurBau
{
    private readonly Node _wurzel;
    private readonly string _q, _ziel;
    private readonly StringBuilder _bericht = new();

    private FigurBau(Node wurzel, string quellen, string ziel)
    {
        _wurzel = wurzel;
        _q = quellen.TrimEnd('/') + "/";
        _ziel = ziel.TrimEnd('/') + "/";
    }

    private string UbcDir => _q + "ubc/Universal Base Characters[Standard]/";
    private string OutfitDir => _q + "mco/Modular Character Outfits - Fantasy[Standard]/Exports/glTF (Godot-Unreal)/Outfits/";
    private string HaarDir => UbcDir + "Hairstyles/Rigged to Head Bone/glTF (Godot -Unreal)/";

    private string OutfitDatei(string w, string kleidung) => kleidung switch
    {
        "alltag" => _q + $"alltag/{w}/{w}_Alltag2.gltf",
        "peasant" => OutfitDir + $"{w}_Peasant.gltf",
        "ranger" => OutfitDir + $"{w}_Ranger.gltf",
        _ => throw new ArgumentException(kleidung),
    };

    public static void Ausfuehren(Node wurzel, string quellen, string ziel)
    {
        var b = new FigurBau(wurzel, quellen, ziel);
        System.IO.Directory.CreateDirectory(ziel);
        foreach (var (k, w) in FigurTabelle.Koerper)
        {
            b.Koerper(k, w);
        }
        b._ual?.Free();
        b.Bewegungen();
        System.IO.File.WriteAllText(b._ziel + "bau_bericht.txt", b._bericht.ToString());
        GD.Print("FIGURBAU fertig");
    }

    private void Melde(string s)
    {
        GD.Print("FIGURBAU " + s);
        _bericht.AppendLine(s);
    }

    private static Node3D Lade(string datei)
    {
        var d = new GltfDocument();
        var st = new GltfState();
        var e = d.AppendFromFile(datei, st);
        if (e != Error.Ok) { throw new InvalidOperationException($"glTF {datei}: {e}"); }
        return (Node3D)d.GenerateScene(st);
    }

    private static Skeleton3D Skelett(Node n) => n.FindChildren("*", "Skeleton3D", true, false).OfType<Skeleton3D>().First();

    private static List<MeshInstance3D> Netze(Node n) => [.. n.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>()];

    /// <summary>Netze einer Datei mit demselben Skelett (Bindung nach Knochennamen) an das Skelett <paramref name="sk"/> haengen.</summary>
    private static List<MeshInstance3D> Anhaengen(Skeleton3D sk, string datei)
    {
        var h = Lade(datei);
        var hsk = Skelett(h);
        var r = new List<MeshInstance3D>();
        foreach (var m in Netze(h))
        {
            var alt = m.Skin;
            var neu = new Skin();
            for (var i = 0; i < alt.GetBindCount(); i++)
            {
                var n = alt.GetBindName(i).ToString();
                if (n == "") { n = hsk.GetBoneName(alt.GetBindBone(i)); }
                neu.AddNamedBind(n, alt.GetBindPose(i));
            }
            m.GetParent().RemoveChild(m);
            sk.AddChild(m);
            m.Skin = neu;
            m.Skeleton = new NodePath("..");
            m.Transform = Transform3D.Identity;
            r.Add(m);
        }
        h.Free();
        return r;
    }

    private void Koerper(string k, string w)
    {
        var ubcDatei = UbcDir + $"Base Characters/Godot - UE/Superhero_{w}_FullBody.gltf";
        var teile = new List<(string Name, Mesh Netz, Skin Skin)>();
        // Augen und Augenbrauen bleiben unveraendert; Haut je Kleidung geschnitten
        {
            var s = Lade(ubcDatei);
            var sk = Skelett(s);
            var hoehe = Netze(s).Max(m => m.GetAabb().Size.Y);
            _hoehe[k] = hoehe;
            Melde(string.Create(CultureInfo.InvariantCulture, $"koerper {k} ({w}) knochen {sk.GetBoneCount()} hoehe {hoehe:0.0000} m"));
            foreach (var m in Netze(s).Where(m => !FigurNetz.IstKoerper(m.Name)))
            {
                teile.Add((m.Name.ToString(), m.Mesh, m.Skin));
                Melde($"  teil {m.Name} dreiecke {FigurNetz.Dreiecke(m.Mesh)}");
            }
            s.Free();
        }
        foreach (var kleidung in FigurTabelle.Kleidungen)
        {
            var s = Lade(ubcDatei);
            var sk = Skelett(s);
            var outfit = Anhaengen(sk, OutfitDatei(w, kleidung));
            var bed = outfit.Where(m => FigurNetz.IstKopfbedeckung(m.Name)).ToList();
            var koerper = Netze(s).First(m => FigurNetz.IstKoerper(m.Name));
            var (haut, sichtbar, jeGruppe) = HautSchnitt(sk, koerper, outfit, bed);
            haut = ArmBewegt(s, sk, haut, koerper.Skin, outfit, kleidung);
            LoecherSchliessen(outfit, haut, kleidung);
            teile.Add(($"Haut_{kleidung}", haut, koerper.Skin));
            Melde($"  haut {kleidung} dreiecke {FigurNetz.Dreiecke(koerper.Mesh)} -> {FigurNetz.Dreiecke(haut)} weniger-als-halb-bedeckt={string.Join(",", sichtbar)} dreiecke-je-gruppe {jeGruppe} kopfbedeckung={(bed.Count == 0 ? "-" : string.Join(",", bed.Select(x => x.Name)))}");
            var kt = outfit.Select(m => (m.Name.ToString(), m.Mesh, m.Skin)).ToList();
            foreach (var (n, me, _) in kt) { Melde($"  kleidung {kleidung} teil {n} dreiecke {FigurNetz.Dreiecke(me)}"); }
            Schreiben(ubcDatei, k, kt, $"kleidung_{k}_{kleidung}.glb");
            s.Free();
        }
        Schreiben(ubcDatei, k, teile, $"koerper_{k}.glb");
        foreach (var (frisur, datei) in FigurTabelle.Frisuren(k))
        {
            var s = Lade(ubcDatei);
            var sk = Skelett(s);
            var haar = Anhaengen(sk, HaarDir + datei + ".gltf");
            var ht = haar.Select(m => (m.Name.ToString(), m.Mesh, m.Skin)).ToList();
            s.Free();
            // Kapuzen-Fassung: Frisur unter der Kopfbedeckung der Ranger-Kleidung (P12-858)
            var s2 = Lade(ubcDatei);
            var sk2 = Skelett(s2);
            var outfit = Anhaengen(sk2, OutfitDatei(w, "ranger"));
            var bed = outfit.Where(m => FigurNetz.IstKopfbedeckung(m.Name)).ToList();
            var haar2 = Anhaengen(sk2, HaarDir + datei + ".gltf");
            HaarKapuze(sk2, haar2, bed, k == "mann" ? 0.035f : 0f, frisur);
            KapuzeBewegt(s2, sk2, haar2, bed, frisur);
            if (HaarKappeAn && frisur != "bart") { HaarKappe(sk2, haar2, ht, bed, frisur); }
            var alle = new List<(string, Mesh, Skin)>();
            for (var i = 0; i < ht.Count; i++)
            {
                alle.Add(("Haar", ht[i].Item2, ht[i].Item3));
                for (var f = 0; f < haar2[i].Mesh.GetSurfaceCount(); f++) { haar2[i].Mesh.SurfaceSetMaterial(f, ht[i].Item2.SurfaceGetMaterial(Math.Min(f, ht[i].Item2.GetSurfaceCount() - 1))); }
                alle.Add(("Haar_kapuze", haar2[i].Mesh, haar2[i].Skin));
                Melde($"  frisur {frisur} ({datei}) dreiecke {FigurNetz.Dreiecke(ht[i].Item2)} kapuze {FigurNetz.Dreiecke(haar2[i].Mesh)}");
            }
            if (ht.Count != 1) { throw new InvalidOperationException($"Frisur {datei}: {ht.Count} Netze"); }
            Schreiben(ubcDatei, k, alle, $"frisur_{k}_{frisur}.glb");
            s2.Free();
        }
        Fusshoehe(k, ubcDatei);
    }

    // ---------- Loecher der Kleidung schliessen (P12-873 Fund 1) ----------
    // Die Quelle hat kleine Loecher (Quaternius Male_Peasant_Legs hinten Mitte, 4 Ecken; offene Fingerkuppen und Riemenenden):
    // jede Randschleife bis FigurNetz.LochEcken Ecken und FigurNetz.LochGroesse ohne Haut darin (nach dem Haut-Schnitt, wie im
    // Spiel) wird als Faecher aus ihren eigenen Ecken gefuellt (neue Dreiecke in
    // Gegenrichtung der Randkanten, also gleiche Aussenseite); Ecken, Gewichte und UV bleiben, nur Dreiecke kommen dazu.
    private void LoecherSchliessen(List<MeshInstance3D> outfit, Mesh haut, string kleidung)
    {
        var hp = Enumerable.Range(0, haut.GetSurfaceCount()).SelectMany(k => (Vector3[])haut.SurfaceGetArrays(k)[(int)Mesh.ArrayType.Vertex]).ToArray();
        foreach (var m in outfit)
        {
            var neu = new ArrayMesh();
            var zu = 0;
            for (var k = 0; k < m.Mesh.GetSurfaceCount(); k++)
            {
                var ar = m.Mesh.SurfaceGetArrays(k);
                var p = (Vector3[])ar[(int)Mesh.ArrayType.Vertex];
                var idx = ((int[])ar[(int)Mesh.ArrayType.Index]).ToList();
                foreach (var l in FigurNetz.Loecher(p, [.. idx], hp))
                {
                    for (var i = 1; i + 1 < l.Length; i++) { idx.Add(l[0]); idx.Add(l[i]); idx.Add(l[i + 1]); }
                    var mitte = l.Aggregate(Vector3.Zero, (a, q) => a + p[q]) / l.Length;
                    Melde(string.Create(CultureInfo.InvariantCulture, $"  loch geschlossen {kleidung} {m.Name}: ecken {l.Length} mitte ({mitte.X:0.000},{mitte.Y:0.000},{mitte.Z:0.000})"));
                    zu++;
                }
                ar[(int)Mesh.ArrayType.Index] = idx.ToArray();
                var st = ar[(int)Mesh.ArrayType.Bones].VariantType == Variant.Type.Nil ? 4 : ((int[])ar[(int)Mesh.ArrayType.Bones]).Length / p.Length;
                neu.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, ar, null, null, FigurNetz.Format(m.Mesh, k, st));
                neu.SurfaceSetMaterial(k, m.GetActiveMaterial(k));
            }
            if (zu > 0) { neu.ResourceName = m.Mesh.ResourceName; m.Mesh = neu; }
        }
    }

    /// <summary>So weit reicht die Haut des Unterarms in den Aermel (P12-885: 6 cm, vorher 2 cm).</summary>
    public const float Aermeltiefe = 0.06f;

    // ---------- Haut-Schnitt (P12-852 Hand/Unterarm automatisch, Kopf/Hals immer; P12-855 Kopfhaut unter Kopfbedeckung) ----------
    private static (ArrayMesh Netz, string[] Sichtbar, string JeGruppe) HautSchnitt(Skeleton3D sk, MeshInstance3D m, List<MeshInstance3D> outfit, List<MeshInstance3D> haube)
    {
        FigurFaecher? kf = null;
        var kopfKn = sk.FindBone("Head");
        if (haube.Count > 0)
        {
            var hl = haube.SelectMany(x => FigurNetz.HautVon(sk, x, null)).ToList();
            kf = new FigurFaecher(sk, kopfKn, hl, FigurFaecher.MitteVon(sk, kopfKn, hl));
        }
        var behalte = new HashSet<string> { "Head", "neck_01" };
        var oPunkte = outfit.SelectMany(o => Enumerable.Range(0, o.Mesh.GetSurfaceCount()).SelectMany(k => (Vector3[])o.Mesh.SurfaceGetArrays(k)[(int)Mesh.ArrayType.Vertex])).ToArray();
        var gitter = new Dictionary<(int, int, int), List<Vector3>>();
        foreach (var q in oPunkte)
        {
            var key = ((int)Mathf.Floor(q.X / 0.04f), (int)Mathf.Floor(q.Y / 0.04f), (int)Mathf.Floor(q.Z / 0.04f));
            if (!gitter.TryGetValue(key, out var l)) { gitter[key] = l = []; }
            l.Add(q);
        }
        bool Bedeckt(Vector3 v)
        {
            var (x, y, z) = ((int)Mathf.Floor(v.X / 0.04f), (int)Mathf.Floor(v.Y / 0.04f), (int)Mathf.Floor(v.Z / 0.04f));
            for (var a = -1; a <= 1; a++)
            {
                for (var b = -1; b <= 1; b++)
                {
                    for (var c = -1; c <= 1; c++)
                    {
                        if (gitter.TryGetValue((x + a, y + b, z + c), out var l) && l.Any(q => (q - v).LengthSquared() < 0.0016f)) { return true; }
                    }
                }
            }
            return false;
        }
        // nur Hand und Unterarm koennen bei diesen Kleidungen frei liegen (Fuss, Wade, Oberarm unter Kleidung nie: Durchstich)
        var frei = new HashSet<string> { "hand", "unterarm" };
        var zahl = new SortedDictionary<string, (int Alle, int Bedeckt)>();
        var hk = FigurNetz.HautVon(sk, m, null);
        foreach (var h in hk)
        {
            foreach (var v in h.Punkte)
            {
                var g = FigurNetz.Gruppe(sk.GetBoneName(h.Knochen[h.Bo[(v * h.St) + FigurNetz.Staerkster(h, v)]]));
                if (g == "") { continue; }
                var (al, be) = zahl.GetValueOrDefault(g);
                zahl[g] = (al + 1, be + (Bedeckt(h.V[v]) ? 1 : 0));
            }
        }
        // Kleidung mit eigener Hand (Handschuh, B2P-32 Fund: Fingerspitzen der Haut stachen beim Faustschluss als Splitter heraus):
        // hat die Kleidung mindestens ein Drittel so viele Hand-Ecken wie die Haut, ersetzt sie die Hand ganz (Aermel zaehlen zum
        // Unterarm und ersetzen ihn nie: hochgekrempelte Aermel zeigen den Unterarm).
        var oZahl = new Dictionary<string, int>();
        foreach (var o in outfit)
        {
            foreach (var oh in FigurNetz.HautVon(sk, o, null))
            {
                foreach (var v in oh.Punkte)
                {
                    var g = FigurNetz.Gruppe(sk.GetBoneName(oh.Knochen[oh.Bo[(v * oh.St) + FigurNetz.Staerkster(oh, v)]]));
                    if (g != "") { oZahl[g] = oZahl.GetValueOrDefault(g) + 1; }
                }
            }
        }
        var ersetzt = zahl.Where(x => x.Key == "hand" && oZahl.GetValueOrDefault(x.Key) * 3 >= x.Value.Alle).Select(x => x.Key).ToHashSet();
        var sichtbar = zahl.Where(x => x.Value.Alle > 0 && (float)x.Value.Bedeckt / x.Value.Alle < 0.5f && frei.Contains(x.Key) && !ersetzt.Contains(x.Key)).Select(x => x.Key).ToArray();
        GD.Print($"FIGURBAU   haut-gruppen {string.Join(" ", zahl.Select(x => $"{x.Key}={x.Value.Alle}/{x.Value.Bedeckt}/kleidung{oZahl.GetValueOrDefault(x.Key)}"))} ersetzt={string.Join(",", ersetzt)}");
        // Unterarm (B2P-32 Fund: Haut-Zacken am Aermelrand des Bauern, Ecke fuer Ecke geschnitten stachen sie aus dem Aermel):
        // liegt der Unterarm frei (weniger als halb bedeckt), je Unterarm entlang der Knochenachse (Ellbogen 0 bis Handgelenk 1)
        // gerade schneiden, Aermeltiefe unter dem Aermel (Grenze = 90 % der bedeckten Ecken liegen davor): glatter Ring, keine Zacken.
        // P12-885 (Nico B2P-34a F2 = a): 6 cm statt 2 cm in den Aermel (von unten keine Hautkante im Aermel des Bauern).
        var achse = new Dictionary<string, (Vector3 Ellbogen, Vector3 Richtung, float Laenge, float Schnitt)>();
        foreach (var seite in new[] { "l", "r" })
        {
            var ua = sk.FindBone($"lowerarm_{seite}");
            var ha = sk.FindBone($"hand_{seite}");
            if (ua < 0 || ha < 0) { throw new InvalidOperationException($"Skelett ohne lowerarm/hand {seite}"); }
            var e = sk.GetBoneGlobalRest(ua).Origin;
            var d = sk.GetBoneGlobalRest(ha).Origin - e;
            var bedT = new List<float>();
            foreach (var h in hk)
            {
                foreach (var v in h.Punkte)
                {
                    var bn = sk.GetBoneName(h.Knochen[h.Bo[(v * h.St) + FigurNetz.Staerkster(h, v)]]);
                    if (FigurNetz.Gruppe(bn) == "unterarm" && bn.EndsWith("_" + seite, StringComparison.Ordinal) && Bedeckt(h.V[v])) { bedT.Add((h.V[v] - e).Dot(d.Normalized()) / d.Length()); }
                }
            }
            bedT.Sort();
            var schnitt = bedT.Count == 0 ? float.NegativeInfinity : bedT[(int)Math.Floor((bedT.Count - 1) * 0.9)] - (Aermeltiefe / d.Length());
            achse[seite] = (e, d.Normalized(), d.Length(), schnitt);
            GD.Print(string.Create(CultureInfo.InvariantCulture, $"FIGURBAU   unterarm {seite}: laenge {d.Length() * 100f:0.0} cm, bedeckt {bedT.Count}, schnitt bei {schnitt:0.00}"));
        }
        // P12-885 Durchstich Arm (Fund beim Bau: am Bauern-Mann lag die Ellbogen-Haut schon in Ruhe bis 2,5 cm ausserhalb des kurzen
        // Aermels): Haut des Unterarms unter dem Aermel radial bis HautUnterAermel innerhalb der naechsten Aermel-Ecke ziehen
        // (FigurAermel: Aermel = Kleidung an Ober- oder Unterarm derselben Seite, Abstand um die Achse ihres Knochens).
        // A 1.62.0 (Fund beim Bau B2P-37): die Ecken der Kleidung in Ruhe gehaeutet, nicht roh (die Outfits haben eigene
        // Bindungen: beim Bauern liegen die rohen Ecken bis 6,3 cm, im Mittel 2,4 cm neben der Ruhelage; Haut roh = Ruhelage)
        var stoffRuhe = outfit.SelectMany(o => FigurNetz.HautVon(sk, o, null)).Select(x => (x, FigurNetz.Gehaeutet(sk, x, sk.GetBoneGlobalRest))).ToList();
        var aermel = new[] { "l", "r" }.ToDictionary(x => x, x => FigurAermel.Bauen(sk, stoffRuhe, x, i => sk.GetBoneGlobalRest(i).Origin));
        var gezogen = 0;
        var gewichte = 0;
        var neu = new ArrayMesh();
        var jeGr = new SortedDictionary<string, int>();
        for (var k = 0; k < m.Mesh.GetSurfaceCount(); k++)
        {
            var ar = m.Mesh.SurfaceGetArrays(k);
            var h = hk[k];
            var gh = kf is null ? null : FigurNetz.Gehaeutet(sk, h);
            bool Bleibt(int v)
            {
                var bn = sk.GetBoneName(h.Knochen[h.Bo[(v * h.St) + FigurNetz.Staerkster(h, v)]]);
                var gg = FigurNetz.Gruppe(bn);
                if (gg == "unterarm" && sichtbar.Contains(gg) && achse.TryGetValue(bn.EndsWith("_l", StringComparison.Ordinal) ? "l" : "r", out var ax)) { return (h.V[v] - ax.Ellbogen).Dot(ax.Richtung) / ax.Laenge >= ax.Schnitt; }
                if (frei.Contains(gg) && !ersetzt.Contains(gg) && !Bedeckt(h.V[v])) { return true; }
                if (kf is not null && bn == "Head" && kf.Ueber(gh![v]) > -0.004f) { return false; }
                return behalte.Contains(bn);
            }
            var li = new List<int>();
            for (var t = 0; t < h.Idx.Length; t += 3)
            {
                if (Bleibt(h.Idx[t]) && Bleibt(h.Idx[t + 1]) && Bleibt(h.Idx[t + 2]))
                {
                    li.Add(h.Idx[t]); li.Add(h.Idx[t + 1]); li.Add(h.Idx[t + 2]);
                    var gk = FigurNetz.Gruppe(sk.GetBoneName(h.Knochen[h.Bo[h.Idx[t] * h.St]]));
                    if (gk == "") { gk = "kopf"; }
                    jeGr[gk] = jeGr.GetValueOrDefault(gk) + 1;
                }
            }
            if (sichtbar.Contains("unterarm"))
            {
                var vv = (Vector3[])ar[(int)Mesh.ArrayType.Vertex];
                var bo = (int[])ar[(int)Mesh.ArrayType.Bones];
                var we = (float[])ar[(int)Mesh.ArrayType.Weights];
                var bindVon = new Dictionary<int, int>();
                for (var b = h.Knochen.Length - 1; b >= 0; b--) { bindVon[h.Knochen[b]] = b; }
                foreach (var v in li.Distinct())
                {
                    var bn = sk.GetBoneName(h.Knochen[h.Bo[(v * h.St) + FigurNetz.Staerkster(h, v)]]);
                    if (FigurNetz.Gruppe(bn) != "unterarm") { continue; }
                    // P12-885 (A 1.62.0, Fund Bauer Mann: die Ellbogen-Haut stach hinten aus dem kurzen Aermel, auch knapp hinter dem
                    // Saum): Haut unter dem Aermel und im Uebergang AermelUebergang hinter seinem Saum folgt (anteilig) den Knochen des
                    // Aermels und liegt radial HautUnterAermel innerhalb der naechsten Aermel-Ecke; im Uebergang gleitend zur eigenen Lage
                    var ae = aermel[bn.EndsWith("_l", StringComparison.Ordinal) ? "l" : "r"];
                    var ei = ae.NaechsteIndex(vv[v], out var e);
                    if (ei < 0) { continue; }
                    var hinter = (vv[v] - e.A).Dot(e.D) - (e.P - e.A).Dot(e.D);
                    var f = hinter <= FigurAermel.Saum ? 1f : Mathf.Clamp(1f - ((hinter - FigurAermel.Saum) / AermelUebergang), 0f, 1f);
                    if (f <= 0f) { continue; }
                    if (WeichtGewichte && ae.Gewichte(ei) is { Length: > 0 } gw && gw.All(x => bindVon.ContainsKey(x.Knochen)))
                    {
                        // die Haut-Ecke bleibt in der Gruppe Unterarm (staerkster Knochen ein Unterarm, Pruefung "Haut"): Anteil des
                        // Aermels notfalls in Schritten von 10 % kleiner
                        KeyValuePair<int, float>[] Mischen(float ff)
                        {
                            var su = new Dictionary<int, float>();
                            for (var q = 0; q < h.St; q++)
                            {
                                var w0 = we[(v * h.St) + q];
                                if (w0 > 0f) { su[bo[(v * h.St) + q]] = su.GetValueOrDefault(bo[(v * h.St) + q]) + (w0 * (1f - ff)); }
                            }
                            foreach (var (kn, w1) in gw) { su[bindVon[kn]] = su.GetValueOrDefault(bindVon[kn]) + (w1 * ff); }
                            return su.Where(x => x.Value > 0f).OrderByDescending(x => x.Value).ThenBy(x => x.Key).Take(h.St).ToArray();
                        }
                        var fg = f;
                        var beste = Mischen(fg);
                        while (fg > 0f && FigurNetz.Gruppe(sk.GetBoneName(h.Knochen[beste[0].Key])) != "unterarm")
                        {
                            fg = Math.Max(0f, fg - 0.1f);
                            beste = Mischen(fg);
                        }
                        var ws = beste.Sum(x => x.Value);
                        for (var q = 0; q < h.St; q++)
                        {
                            bo[(v * h.St) + q] = q < beste.Length ? beste[q].Key : 0;
                            we[(v * h.St) + q] = q < beste.Length ? beste[q].Value / ws : 0f;
                        }
                        gewichte++;
                    }
                    var r = FigurAermel.Radial(vv[v], e.A, e.D);
                    var ri = FigurAermel.Radial(e.P, e.A, e.D);
                    if (r <= ri - HautUnterAermel || r < 1e-4f) { continue; }
                    var t = (vv[v] - e.A).Dot(e.D);
                    var rad = vv[v] - e.A - (e.D * t);
                    var rz = Math.Max(0.5f * r, ri - HautUnterAermel);
                    vv[v] = e.A + (e.D * t) + (rad * ((f * rz) + ((1f - f) * r)) / r);
                    gezogen++;
                }
                ar[(int)Mesh.ArrayType.Vertex] = vv;
                ar[(int)Mesh.ArrayType.Bones] = bo;
                ar[(int)Mesh.ArrayType.Weights] = we;
            }
            FigurNetz.Kompakt(ar, li.ToArray());
            neu.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, ar, null, null, FigurNetz.Format(m.Mesh, k, h.St));
            neu.SurfaceSetMaterial(k, m.GetActiveMaterial(k));
        }
        GD.Print($"FIGURBAU   haut unter aermel nach innen gezogen: {gezogen}, gewichte vom aermel: {gewichte}");
        return (neu, sichtbar, string.Join(" ", jeGr.Select(x => $"{x.Key}={x.Value}")));
    }

    /// <summary>P12-885: so weit liegt die Haut des Unterarms unter dem Aermel mindestens innerhalb der innersten Aermel-Ecke.</summary>
    public const float HautUnterAermel = 0.004f;

    /// <summary>P12-885 (A 1.62.0): so weit hinter dem Saum geht die Haut gleitend vom Aermel zur eigenen Lage und zu den eigenen Knochen ueber.</summary>
    public const float AermelUebergang = 0.02f;

    /// <summary>P12-885 (A 1.62.0): Haut unter dem Aermel bekommt die Gewichte des Aermels (B2VAERMELGEWICHT=0 = aus, Gegenprobe).</summary>
    private static readonly bool WeichtGewichte = System.Environment.GetEnvironmentVariable("B2VAERMELGEWICHT") != "0";

    /// <summary>P12-885: vorn unter der Kapuze (Haaransatz) liegt das Haar mindestens so weit ueber der Kopfhaut.</summary>
    public const float HaarVorn = 0.006f;

    // ---------- Kapuzen-Fassung der Frisur (P12-858) ----------
    // Richtung von der Kapuze bedeckt: Haar hoechstens bis zur Innenflaeche minus Rand (4 mm), sonst radial nach innen gezogen,
    // Gewichte von der naechsten Kapuzen-Ecke; offen und vorn (Gesichtsoeffnung) bleibt; offen und hinten: abgeschnitten.
    private void HaarKapuze(Skeleton3D sk, List<MeshInstance3D> haar, List<MeshInstance3D> haube, float sb, string frisur)
    {
        const float Rand = 0.004f;
        var kopf = sk.FindBone("Head");
        var hl = haube.SelectMany(m => FigurNetz.HautVon(sk, m, null)).ToList();
        var fa = new FigurFaecher(sk, kopf, hl, FigurFaecher.MitteVon(sk, kopf, hl));
        var hp = fa.Inv.AffineInverse();
        var vorn = (fa.Inv.Basis * new Vector3(0, 0, 1)).Normalized();
        int dp = FigurFaecher.DP, dt = FigurFaecher.DT;
        var hoch = (fa.Inv.Basis * Vector3.Up).Normalized();
        var schub = sb == 0f ? Vector3.Zero : (-hoch * sb) + (vorn * sb * 0.3f);
        var rKopf = new float[dt * dp];
        foreach (var hk in Netze(sk).Where(x => FigurNetz.IstKoerper(x.Name)).SelectMany(x => FigurNetz.HautVon(sk, x, "Head")))
        {
            var gk = FigurNetz.Gehaeutet(sk, hk);
            foreach (var v in hk.Punkte)
            {
                var f = FigurFaecher.FachLokal((fa.Inv * gk[v]) - fa.Mitte, out var r);
                rKopf[f] = Mathf.Max(rKopf[f], r);
            }
        }
        float Innen(int f, out bool bed)
        {
            var a = f / dp;
            var b = f % dp;
            var r = 1e9f;
            bed = false;
            for (var da = -1; da <= 1; da++)
            {
                for (var db = -1; db <= 1; db++)
                {
                    var aa = a + da;
                    if (aa < 0 || aa >= dt) { continue; }
                    var ff = (aa * dp) + ((((b + db) % dp) + dp) % dp);
                    if (fa.Bed[ff]) { bed = true; r = Mathf.Min(r, fa.RMin[ff]); }
                }
            }
            return r;
        }
        var hpos = new List<(Vector3 P, FigurHaut H, int V)>();
        foreach (var hh in hl)
        {
            var gg = FigurNetz.Gehaeutet(sk, hh);
            foreach (var v in hh.Punkte) { hpos.Add((gg[v], hh, v)); }
        }
        foreach (var m in haar)
        {
            var neu = new ArrayMesh();
            int gez = 0, ab = 0, bleibt = 0, uebern = 0;
            var hs = FigurNetz.HautVon(sk, m, null);
            for (var k = 0; k < m.Mesh.GetSurfaceCount(); k++)
            {
                var ar = m.Mesh.SurfaceGetArrays(k);
                var h = hs[k];
                var g = FigurNetz.Gehaeutet(sk, h);
                var t = new Transform3D[h.Knochen.Length];
                for (var i = 0; i < t.Length; i++) { t[i] = sk.GetBoneGlobalPose(h.Knochen[i]) * h.Bind[i]; }
                var vv = (Vector3[])ar[(int)Mesh.ArrayType.Vertex];
                var weg = new bool[vv.Length];
                foreach (var v in h.Punkte)
                {
                    // P12-885 (Nico): vorn unter der Kapuze bleibt der Haaransatz wie ohne Kapuze (keine kahle Stelle): der Schub
                    // nach unten wirkt nur hinten (vorn 0, ab der Kopfmitte nach hinten voll), vorn liegt das Haar mindestens
                    // HaarVorn ueber der Kopfhaut (sonst laege es auf der Haut und die Haut schiene zwischen den Straehnen durch)
                    var q0 = (fa.Inv * g[v]) - fa.Mitte;
                    var vornAnteil = q0.LengthSquared() > 1e-8f ? q0.Normalized().Dot(vorn) : 0f;
                    var q = q0 + (schub * Mathf.Clamp(-vornAnteil / 0.3f, 0f, 1f));
                    var f = FigurFaecher.FachLokal(q, out var r);
                    var ri = Innen(f, out var bed);
                    var qn = q;
                    if (bed)
                    {
                        var boden = rKopf[f] + (vornAnteil > 0.2f ? HaarVorn : 0.002f);
                        var ziel = Mathf.Max(ri - Rand, Mathf.Min(boden, fa.RMax[f] - 0.003f));
                        if (fa.RMax[f] <= 0f) { ziel = ri - Rand; }
                        if (r > ziel) { qn = q * (Mathf.Max(ziel, 0.01f) / r); gez++; } else { bleibt++; }
                    }
                    else if (q.Normalized().Dot(vorn) > 0f)
                    {
                        bleibt++;
                        if (schub != Vector3.Zero && r < rKopf[f] + 0.002f && rKopf[f] > 0f) { qn = q * ((rKopf[f] + 0.002f) / r); }
                    }
                    else { weg[v] = true; ab++; }
                    var neuGew = false;
                    if (bed)
                    {
                        var p0 = g[v];
                        var best = 0;
                        var bd = float.MaxValue;
                        for (var i = 0; i < hpos.Count; i++)
                        {
                            var dd = (hpos[i].P - p0).LengthSquared();
                            if (dd < bd) { bd = dd; best = i; }
                        }
                        var (_, hh, hv) = hpos[best];
                        for (var j = 0; j < h.St; j++) { h.Bo[(v * h.St) + j] = 0; h.We[(v * h.St) + j] = 0f; }
                        for (var j = 0; j < Math.Min(h.St, hh.St); j++)
                        {
                            var w = hh.We[(hv * hh.St) + j];
                            if (w <= 0f) { continue; }
                            var kn = hh.Knochen[hh.Bo[(hv * hh.St) + j]];
                            var bi = Array.IndexOf(h.Knochen, kn);
                            if (bi < 0) { throw new InvalidOperationException($"Kapuzen-Frisur {frisur}: Knochen {sk.GetBoneName(kn)} fehlt im Haar"); }
                            h.Bo[(v * h.St) + j] = bi;
                            h.We[(v * h.St) + j] = w;
                        }
                        neuGew = true;
                        uebern++;
                    }
                    if (neuGew || qn != q0 || schub != Vector3.Zero) { vv[v] = FigurNetz.Blend(t, h, v).AffineInverse() * (hp * (qn + fa.Mitte)); }
                }
                var li = new List<int>();
                for (var i = 0; i < h.Idx.Length; i += 3)
                {
                    if (!weg[h.Idx[i]] && !weg[h.Idx[i + 1]] && !weg[h.Idx[i + 2]]) { li.Add(h.Idx[i]); li.Add(h.Idx[i + 1]); li.Add(h.Idx[i + 2]); }
                }
                ar[(int)Mesh.ArrayType.Vertex] = vv;
                ar[(int)Mesh.ArrayType.Bones] = h.Bo;
                ar[(int)Mesh.ArrayType.Weights] = h.We;
                FigurNetz.Kompakt(ar, li.ToArray());
                neu.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, ar, null, null, FigurNetz.Format(m.Mesh, k, h.St));
                neu.SurfaceSetMaterial(k, m.GetActiveMaterial(k));
            }
            m.Mesh = neu;
            Melde(string.Create(CultureInfo.InvariantCulture, $"  kapuze {frisur} {m.Name}: nach innen {gez}, abgeschnitten {ab}, unveraendert {bleibt}, schub {sb * 1000f:0} mm, gewichte-von-kapuze {uebern}"));
        }
    }

    private AnimationPlayer? _ualAp;
    private Node3D? _ual;

    /// <summary>
    /// Kapuzen-Frisur in Bewegung (P12-855: kein Durchstich in jeder Bewegung des Spiels): wie die feste Pruefung je Bild
    /// (30 je s) den Ueberstand jeder Haar-Ecke ueber die Kopfbedeckung messen; ueberstehende Ecken im Kopfraum nach innen
    /// ziehen (Ueberstand + 3 mm, nie tiefer als 2 mm ueber der Kopfhaut); steht eine Ecke schon auf der Kopfhaut und
    /// sticht trotzdem durch, faellt sie weg (sie liegt dann ganz unter der Kopfbedeckung). Hoechstens 6 Runden.
    /// </summary>
    private void KapuzeBewegt(Node3D s2, Skeleton3D sk, List<MeshInstance3D> haar, List<MeshInstance3D> haube, string frisur)
    {
        if (_ualAp == null)
        {
            _ual = Lade(_q + "ual1/UAL1_RM.glb");
            _ualAp = _ual.FindChildren("*", "AnimationPlayer", true, false).OfType<AnimationPlayer>().First();
        }
        _wurzel.AddChild(s2);
        var kopf = sk.FindBone("Head");
        var hl = haube.SelectMany(m => FigurNetz.HautVon(sk, m, null)).ToList();
        sk.ResetBonePoses();
        var mitte = FigurFaecher.MitteVon(sk, kopf, hl);
        var fa0 = new FigurFaecher(sk, kopf, hl, mitte);
        var hp = fa0.Inv.AffineInverse();
        var rKopf = new float[FigurFaecher.DT * FigurFaecher.DP];
        foreach (var hk in Netze(sk).Where(x => FigurNetz.IstKoerper(x.Name)).SelectMany(x => FigurNetz.HautVon(sk, x, "Head")))
        {
            var gk = FigurNetz.Gehaeutet(sk, hk);
            foreach (var v in hk.Punkte)
            {
                var f = FigurFaecher.FachLokal((fa0.Inv * gk[v]) - mitte, out var r);
                rKopf[f] = Mathf.Max(rKopf[f], r);
            }
        }
        int gezogen = 0, weg = 0, runde = 0, rest = 0;
        for (runde = 1; runde <= 6; runde++)
        {
            var hs = haar.Select(m => FigurNetz.HautVon(sk, m, null)).ToList();
            var ueber = hs.Select(l => l.Select(h => new float[h.V.Length]).ToArray()).ToArray();
            foreach (var n in FigurTabelle.Bewegungen)
            {
                var a = _ualAp.GetAnimation(n);
                var zahl = Math.Max(1, (int)Math.Round(a.Length * FigurTabelle.FussBilderJeS));
                for (var i = 0; i <= zahl; i++)
                {
                    FigurHaltung.Setzen(sk, a, Math.Min(a.Length, i / (double)FigurTabelle.FussBilderJeS));
                    var fa = new FigurFaecher(sk, kopf, hl, mitte);
                    for (var mi = 0; mi < hs.Count; mi++)
                    {
                        for (var k = 0; k < hs[mi].Count; k++)
                        {
                            var h = hs[mi][k];
                            var g = FigurNetz.Gehaeutet(sk, h);
                            foreach (var v in h.Punkte)
                            {
                                var u = fa.Ueber(g[v]);
                                if (u > ueber[mi][k][v]) { ueber[mi][k][v] = u; }
                            }
                        }
                    }
                }
            }
            sk.ResetBonePoses();
            rest = 0;
            for (var mi = 0; mi < hs.Count; mi++)
            {
                var m = haar[mi];
                var neu = new ArrayMesh();
                for (var k = 0; k < m.Mesh.GetSurfaceCount(); k++)
                {
                    var ar = m.Mesh.SurfaceGetArrays(k);
                    var h = hs[mi][k];
                    var g = FigurNetz.Gehaeutet(sk, h);
                    var t = new Transform3D[h.Knochen.Length];
                    for (var i = 0; i < t.Length; i++) { t[i] = sk.GetBoneGlobalPose(h.Knochen[i]) * h.Bind[i]; }
                    var vv = (Vector3[])ar[(int)Mesh.ArrayType.Vertex];
                    var raus = new bool[vv.Length];
                    foreach (var v in h.Punkte)
                    {
                        var u = ueber[mi][k][v];
                        if (!(u > 0.0015f)) { continue; }
                        rest++;
                        var q = (fa0.Inv * g[v]) - mitte;
                        var f = FigurFaecher.FachLokal(q, out var r);
                        var boden = rKopf[f] > 0f ? rKopf[f] + 0.002f : 0.01f;
                        var ziel = Mathf.Max(r - (u + 0.003f), boden);
                        if (r - ziel < 0.0005f) { raus[v] = true; weg++; continue; }
                        vv[v] = FigurNetz.Blend(t, h, v).AffineInverse() * (hp * ((q * (ziel / r)) + mitte));
                        gezogen++;
                    }
                    var li = new List<int>();
                    for (var i = 0; i < h.Idx.Length; i += 3)
                    {
                        if (!raus[h.Idx[i]] && !raus[h.Idx[i + 1]] && !raus[h.Idx[i + 2]]) { li.Add(h.Idx[i]); li.Add(h.Idx[i + 1]); li.Add(h.Idx[i + 2]); }
                    }
                    ar[(int)Mesh.ArrayType.Vertex] = vv;
                    FigurNetz.Kompakt(ar, li.ToArray());
                    neu.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, ar, null, null, FigurNetz.Format(m.Mesh, k, h.St));
                    neu.SurfaceSetMaterial(k, m.Mesh.SurfaceGetMaterial(k));
                }
                if (rest > 0) { m.Mesh = neu; }
            }
            if (rest == 0) { break; }
        }
        _wurzel.RemoveChild(s2);
        if (rest > 0) { throw new InvalidOperationException($"Kapuzen-Frisur {frisur}: nach 6 Runden noch {rest} Ecken mit Durchstich"); }
        Melde($"  kapuze-bewegt {frisur}: runden {runde}, nach innen gezogen {gezogen}, weggefallen {weg}");
    }

    /// <summary>P12-885 (A 1.62.0) Haarkappe an (B2VHAARKAPPE=0 = aus, Vergleichsbild).</summary>
    private static readonly bool HaarKappeAn = System.Environment.GetEnvironmentVariable("B2VHAARKAPPE") != "0";

    // ---------- Haarkappe unter der Kapuze (P12-885, Nico: Waldlaeufer ohne kahle Stelle vorn) ----------
    // Zwischen Kapuzenrand und Haaransatz sah man die Kopfhaut, weil das Haar am Rand unter die Haube gezogen wird. Die Kapuzen-
    // Fassung bekommt darum eine Kappe in Haarfarbe: die Dreiecke der Kopfhaut, ueber denen die unveraenderte Frisur Haar hat und
    // die die Kapuze nicht bedeckt (Faecher um die Kopfmitte wie bei der Kapuzen-Frisur), 1,5 mm ueber der Haut, am Kopfknochen,
    // mit dem Material der Frisur und je Ecke der Bildstelle der naechsten Haar-Ecke (Straehnen statt glatter Flaeche).
    private void HaarKappe(Skeleton3D sk, List<MeshInstance3D> haar, List<(string, Mesh Mesh, Skin Skin)> roh, List<MeshInstance3D> haube, string frisur)
    {
        const float Abstand = 0.0015f;
        var kopf = sk.FindBone("Head");
        sk.ResetBonePoses();
        var hl = haube.SelectMany(m => FigurNetz.HautVon(sk, m, null)).ToList();
        var fa = new FigurFaecher(sk, kopf, hl, FigurFaecher.MitteVon(sk, kopf, hl));
        var hp = fa.Inv.AffineInverse();
        var vorn = (fa.Inv.Basis * new Vector3(0, 0, 1)).Normalized();
        int dp = FigurFaecher.DP, dt = FigurFaecher.DT;
        // Haar der unveraenderten Frisur je Fach (groesster Abstand zur Kopfmitte) und je Ecke Ort + Bildstelle
        var rHaar = new float[dt * dp];
        var haarPunkte = new List<(Vector3 P, Vector2 Uv)>();
        foreach (var (_, me, sn) in roh)
        {
            var rh = FigurNetz.HautVon(sk, me, sn, null);
            for (var k = 0; k < rh.Count; k++)
            {
                var h = rh[k];
                var g = FigurNetz.Gehaeutet(sk, h);
                var uv = (Vector2[])me.SurfaceGetArrays(k)[(int)Mesh.ArrayType.TexUV];
                foreach (var v in h.Punkte)
                {
                    var f = FigurFaecher.FachLokal((fa.Inv * g[v]) - fa.Mitte, out var r);
                    rHaar[f] = Mathf.Max(rHaar[f], r);
                    haarPunkte.Add((g[v], uv[v]));
                }
            }
        }
        bool HatHaar(int f, float r)
        {
            var a = f / dp;
            var b = f % dp;
            for (var da = -1; da <= 1; da++)
            {
                for (var db = -1; db <= 1; db++)
                {
                    var aa = a + da;
                    if (aa < 0 || aa >= dt) { continue; }
                    if (rHaar[(aa * dp) + ((((b + db) % dp) + dp) % dp)] > r + 0.001f) { return true; }
                }
            }
            return false;
        }
        var koerper = Netze(sk).First(x => FigurNetz.IstKoerper(x.Name));
        var kh = FigurNetz.HautVon(sk, koerper, "Head");
        foreach (var m in haar)
        {
            var hs = FigurNetz.HautVon(sk, m, null);
            var vorlage = m.Mesh.SurfaceGetArrays(0);
            var st = ((int[])vorlage[(int)Mesh.ArrayType.Bones]).Length / ((Vector3[])vorlage[(int)Mesh.ArrayType.Vertex]).Length;
            var bi = Array.IndexOf(hs[0].Knochen, kopf);
            if (bi < 0) { throw new InvalidOperationException($"Haarkappe {frisur}: Kopfknochen fehlt im Haar"); }
            var zuNetz = (sk.GetBoneGlobalPose(kopf) * hs[0].Bind[bi]).AffineInverse();
            var pos = new List<Vector3>();
            var nor = new List<Vector3>();
            var uvs = new List<Vector2>();
            var idx = new List<int>();
            foreach (var h in kh)
            {
                var g = FigurNetz.Gehaeutet(sk, h);
                var drin = new Dictionary<int, bool>();
                bool Drin(int v)
                {
                    if (drin.TryGetValue(v, out var d)) { return d; }
                    var q = (fa.Inv * g[v]) - fa.Mitte;
                    var f = FigurFaecher.FachLokal(q, out var r);
                    // frei oder unter der Kapuze mit Platz (Innenflaeche mindestens 4,5 mm ueber der Kappe), vordere Kopfhaelfte
                    d = HatHaar(f, r) && q.Normalized().Dot(vorn) > -0.2f && (!fa.Bed[f] || fa.RMin[f] > r + Abstand + 0.0045f);
                    drin[v] = d;
                    return d;
                }
                var neuNr = new Dictionary<int, int>();
                for (var t = 0; t < h.Idx.Length; t += 3)
                {
                    if (!Drin(h.Idx[t]) || !Drin(h.Idx[t + 1]) || !Drin(h.Idx[t + 2])) { continue; }
                    for (var j = 0; j < 3; j++)
                    {
                        var v = h.Idx[t + j];
                        if (!neuNr.TryGetValue(v, out var n))
                        {
                            var q = (fa.Inv * g[v]) - fa.Mitte;
                            var richtung = q.Normalized();
                            var welt = hp * (q + (richtung * Abstand) + fa.Mitte);
                            var naechste = haarPunkte.MinBy(x => (x.P - g[v]).LengthSquared());
                            n = pos.Count;
                            pos.Add(zuNetz * welt);
                            nor.Add((zuNetz.Basis * (hp.Basis * richtung)).Normalized());
                            uvs.Add(naechste.Uv);
                            neuNr[v] = n;
                        }
                        idx.Add(n);
                    }
                }
            }
            if (idx.Count == 0) { Melde($"  haarkappe {frisur} {m.Name}: keine Kopfhaut frei"); continue; }
            var ar = new Godot.Collections.Array();
            ar.Resize((int)Mesh.ArrayType.Max);
            ar[(int)Mesh.ArrayType.Vertex] = pos.ToArray();
            ar[(int)Mesh.ArrayType.Normal] = nor.ToArray();
            ar[(int)Mesh.ArrayType.TexUV] = uvs.ToArray();
            var bo = new int[pos.Count * st];
            var we = new float[pos.Count * st];
            for (var i = 0; i < pos.Count; i++) { bo[i * st] = bi; we[i * st] = 1f; }
            ar[(int)Mesh.ArrayType.Bones] = bo;
            ar[(int)Mesh.ArrayType.Weights] = we;
            ar[(int)Mesh.ArrayType.Index] = idx.ToArray();
            var neu = new ArrayMesh();
            for (var k = 0; k < m.Mesh.GetSurfaceCount(); k++)
            {
                neu.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, m.Mesh.SurfaceGetArrays(k), null, null, FigurNetz.Format(m.Mesh, k, st));
                neu.SurfaceSetMaterial(k, m.Mesh.SurfaceGetMaterial(k));
            }
            var fmt = st == 8 ? Mesh.ArrayFormat.FlagUse8BoneWeights : 0;
            neu.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, ar, null, null, fmt);
            neu.SurfaceSetMaterial(m.Mesh.GetSurfaceCount(), m.Mesh.SurfaceGetMaterial(0));
            m.Mesh = neu;
            Melde($"  haarkappe {frisur} {m.Name}: dreiecke {idx.Count / 3}, ecken {pos.Count}");
        }
    }

    // ---------- Durchstich Arm in Bewegung (P12-885, A 1.62.0) ----------
    // Wie die Kapuzen-Frisur (KapuzeBewegt): alle Bewegungen Bild fuer Bild; jede Haut-Ecke des Unterarms, die in einem Bild unter
    // dem Aermel mehr als 1,5 mm ueber ihn hinausragt, wird in Ruhe um den groessten Ueberstand plus 3 mm radial nach innen gezogen
    // (hoechstens bis zur halben Entfernung zur Achse), bis keine mehr hinausragt (hoechstens 10 Runden). Unter dem Aermel heisst
    // hier auch laengs der Unterarm-Achse nicht hinter der Aermel-Ecke (sonst zaehlte bei gebeugtem Ellbogen der Unterarm vor dem
    // Saum als "unter dem Oberarm-Aermel" und wuerde eingedrueckt).
    private ArrayMesh ArmBewegt(Node3D s, Skeleton3D sk, ArrayMesh haut, Skin skin, List<MeshInstance3D> outfit, string kleidung)
    {
        if (_ualAp == null)
        {
            _ual = Lade(_q + "ual1/UAL1_RM.glb");
            _ualAp = _ual.FindChildren("*", "AnimationPlayer", true, false).OfType<AnimationPlayer>().First();
        }
        _wurzel.AddChild(s);
        var stoff = outfit.SelectMany(o => FigurNetz.HautVon(sk, o, null)).ToList();
        int gezogen = 0, runde, rest = 0;
        var maxCm = 0f;
        for (runde = 1; runde <= 10; runde++)
        {
            var hs = FigurNetz.HautVon(sk, haut, skin, null);
            var ueber = hs.Select(h => new float[h.V.Length]).ToArray();
            var achseRuhe = new Dictionary<(int, int), (Vector3 A, Vector3 D)>();
            foreach (var n in FigurTabelle.Bewegungen)
            {
                var a = _ualAp.GetAnimation(n);
                var zahl = Math.Max(1, (int)Math.Round(a.Length * FigurTabelle.FussBilderJeS));
                for (var i = 0; i <= zahl; i++)
                {
                    FigurHaltung.Setzen(sk, a, Math.Min(a.Length, i / (double)FigurTabelle.FussBilderJeS));
                    var stoffG = stoff.Select(h => (h, FigurNetz.Gehaeutet(sk, h))).ToList();
                    foreach (var seite in new[] { "l", "r" })
                    {
                        var aermel = FigurAermel.Bauen(sk, stoffG, seite, k => sk.GetBoneGlobalPose(k).Origin, true);
                        for (var k = 0; k < hs.Count; k++)
                        {
                            var h = hs[k];
                            var g = FigurNetz.Gehaeutet(sk, h);
                            foreach (var v in h.Punkte)
                            {
                                var bn = sk.GetBoneName(h.Knochen[h.Bo[(v * h.St) + FigurNetz.Staerkster(h, v)]]);
                                if (FigurNetz.Gruppe(bn) != "unterarm" || !bn.EndsWith("_" + seite, StringComparison.Ordinal)) { continue; }
                                if (aermel.Ueber(g[v]) is { } u && u > ueber[k][v]) { ueber[k][v] = u; }
                            }
                        }
                    }
                }
            }
            sk.ResetBonePoses();
            var stoffRuhe = stoff.Select(h => (h, FigurNetz.Gehaeutet(sk, h, sk.GetBoneGlobalRest))).ToList();
            var aermelRuhe = new[] { "l", "r" }.ToDictionary(x => x, x => FigurAermel.Bauen(sk, stoffRuhe, x, i => sk.GetBoneGlobalRest(i).Origin, true));
            rest = 0;
            var unten = 0;
            var neu = new ArrayMesh();
            for (var k = 0; k < haut.GetSurfaceCount(); k++)
            {
                var ar = haut.SurfaceGetArrays(k);
                var h = hs[k];
                var vv = (Vector3[])ar[(int)Mesh.ArrayType.Vertex];
                foreach (var v in h.Punkte)
                {
                    var u = ueber[k][v];
                    if (!(u > 0.0015f)) { continue; }
                    rest++;
                    maxCm = Math.Max(maxCm, u * 100f);
                    var bn = sk.GetBoneName(h.Knochen[h.Bo[(v * h.St) + FigurNetz.Staerkster(h, v)]]);
                    var seite = bn.EndsWith("_l", StringComparison.Ordinal) ? "l" : "r";
                    // Achse: die der naechsten Aermel-Ecke in Ruhe, sonst der Unterarm dieser Seite
                    Vector3 aa, dd;
                    if (aermelRuhe[seite].Naechste(vv[v], out var e)) { (aa, dd) = (e.A, e.D); }
                    else
                    {
                        aa = sk.GetBoneGlobalRest(sk.FindBone($"lowerarm_{seite}")).Origin;
                        dd = (sk.GetBoneGlobalRest(sk.FindBone($"hand_{seite}")).Origin - aa).Normalized();
                    }
                    var r = FigurAermel.Radial(vv[v], aa, dd);
                    if (r < 1e-4f) { continue; }
                    var t = (vv[v] - aa).Dot(dd);
                    var rad = vv[v] - aa - (dd * t);
                    var ziel = Math.Max(0.5f * r, r - (u + 0.003f));
                    vv[v] = aa + (dd * t) + (rad * (ziel / r));
                    if (ziel == 0.5f * r)
                    {
                        // an der Grenze der Aermel-Achse (Ecke am Ellbogen, Aermel des Oberarms): dazu zur eigenen Unterarm-Achse ziehen
                        unten++;
                        var ua = sk.GetBoneGlobalRest(sk.FindBone($"lowerarm_{seite}")).Origin;
                        var ud = (sk.GetBoneGlobalRest(sk.FindBone($"hand_{seite}")).Origin - ua).Normalized();
                        var r2 = FigurAermel.Radial(vv[v], ua, ud);
                        if (r2 > 1e-4f)
                        {
                            var t2 = (vv[v] - ua).Dot(ud);
                            var rad2 = vv[v] - ua - (ud * t2);
                            vv[v] = ua + (ud * t2) + (rad2 * (Math.Max(0.5f * r2, r2 - (u + 0.003f)) / r2));
                        }
                    }
                    gezogen++;
                }
                ar[(int)Mesh.ArrayType.Vertex] = vv;
                neu.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, ar, null, null, FigurNetz.Format(haut, k, h.St));
                neu.SurfaceSetMaterial(k, haut.SurfaceGetMaterial(k));
            }
            haut = neu;
            GD.Print(string.Create(CultureInfo.InvariantCulture, $"FIGURBAU   arm-bewegt {kleidung} runde {runde}: rest {rest}, unten {unten}"));
            if (rest == 0) { break; }
        }
        _wurzel.RemoveChild(s);
        Melde(string.Create(CultureInfo.InvariantCulture, $"  arm-bewegt {kleidung}: runden {runde}, nach innen gezogen {gezogen}, rest {rest}, groesster ueberstand {maxCm:0.00} cm"));
        return haut;
    }

    // ---------- Fernfassung (Godot/meshoptimizer), Ziel um 3 000 Dreiecke je ganze Figur (P12-853 nur Hinweis) ----------
    private static ArrayMesh Fern(Mesh m, int zielDreiecke)
    {
        var anteil = Math.Min(1f, zielDreiecke / (float)Math.Max(1, FigurNetz.Dreiecke(m)));
        var im = new ImporterMesh();
        for (var k = 0; k < m.GetSurfaceCount(); k++)
        {
            im.AddSurface(Mesh.PrimitiveType.Triangles, m.SurfaceGetArrays(k), null, null, m.SurfaceGetMaterial(k), "", (ulong)FigurNetz.Format(m, k, ((int[])m.SurfaceGetArrays(k)[(int)Mesh.ArrayType.Bones]).Length / Math.Max(1, ((Vector3[])m.SurfaceGetArrays(k)[(int)Mesh.ArrayType.Vertex]).Length)));
        }
        im.GenerateLods(25f, 60f, []);
        var neu = new ArrayMesh();
        for (var k = 0; k < m.GetSurfaceCount(); k++)
        {
            var ar = m.SurfaceGetArrays(k);
            var voll = ((int[])ar[(int)Mesh.ArrayType.Index]).Length;
            var ziel = voll * anteil;
            var best = (int[])ar[(int)Mesh.ArrayType.Index];
            for (var l = 0; l < im.GetSurfaceLodCount(k); l++)
            {
                var idx = im.GetSurfaceLodIndices(k, l);
                if (Math.Abs(idx.Length - ziel) < Math.Abs(best.Length - ziel)) { best = idx; }
            }
            FigurNetz.Kompakt(ar, best);
            var st = ((int[])ar[(int)Mesh.ArrayType.Bones]).Length / ((Vector3[])ar[(int)Mesh.ArrayType.Vertex]).Length;
            neu.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, ar, null, null, FigurNetz.Format(m, k, st));
            neu.SurfaceSetMaterial(k, m.SurfaceGetMaterial(k));
        }
        return neu;
    }

    /// <summary>
    /// Ziel der Fernfassung je Teil, zusammen um 3 000 Dreiecke je Figur (P12-853 nur Hinweis): Kleidung 1 700 (nach Anteil der
    /// Teile), Haut 600, Augen und Augenbrauen je 120, Frisur 450 (Bart 150).
    /// </summary>
    private static int FernZiel(string name, int dreiecke, int dateiDreiecke) => name switch
    {
        _ when name.StartsWith("Haut_", StringComparison.Ordinal) => 600,
        "Eyes" or "Eyebrows" => 120,
        "Haar" or "Haar_kapuze" => dreiecke < 1200 ? 150 : 450,
        _ => (int)(1700f * dreiecke / dateiDreiecke),
    };

    // ---------- Materialien und Texturen: je einmal als eigene Datei (materialien/*.tres, texturen/*.png), glb ohne Bilder ----------
    // (gleiche Texturen nur einmal im Repo und unveraendert bei einem neuen Bau der Netze; Groesse hoechstens
    // FigurTabelle.TexturGroesse, Frage 1 in B2P-32)
    private readonly Dictionary<ulong, ImageTexture> _texturen = [];
    private readonly Dictionary<ulong, string> _materialName = [];
    private readonly Dictionary<string, ImageTexture> _nachDatei = [];

    private ImageTexture Textur(Texture2D t, string vorschlag)
    {
        if (_texturen.TryGetValue(t.GetInstanceId(), out var fertig)) { return fertig; }
        var img = t.GetImage();
        if (img.IsCompressed()) { img.Decompress(); }
        var g = FigurTabelle.TexturGroesse;
        var vorher = $"{img.GetWidth()}x{img.GetHeight()}";
        if (img.GetWidth() > g || img.GetHeight() > g)
        {
            var f = (float)g / Math.Max(img.GetWidth(), img.GetHeight());
            img.Resize(Math.Max(1, (int)Math.Round(img.GetWidth() * f)), Math.Max(1, (int)Math.Round(img.GetHeight() * f)), Image.Interpolation.Lanczos);
        }
        var png = img.SavePngToBuffer();
        // Bildnamen der Quelle; ohne Namen (eigene Alltagskleidung: nur Nummern) nach Material und Art
        var name = Datei(t.ResourceName != "" && !t.ResourceName.All(char.IsAsciiDigit) ? t.ResourceName : vorschlag);
        var ordner = _ziel + "texturen/";
        System.IO.Directory.CreateDirectory(ordner);
        for (var n = 1; ; n++)
        {
            var kandidat = n == 1 ? name : $"{name}_{n}";
            var pfad = ordner + kandidat + ".png";
            if (System.IO.File.Exists(pfad) && !System.IO.File.ReadAllBytes(pfad).AsSpan().SequenceEqual(png)) { continue; }
            if (!System.IO.File.Exists(pfad))
            {
                System.IO.File.WriteAllBytes(pfad, png);
                Melde($"  textur {kandidat}.png {vorher} -> {img.GetWidth()}x{img.GetHeight()}");
            }
            name = kandidat;
            break;
        }
        var res = $"res://{FigurTabelle.Ordner}/texturen/{name}.png";
        if (!_nachDatei.TryGetValue(res, out var neu))
        {
            neu = ImageTexture.CreateFromImage(img);
            neu.ResourcePath = res;
            _nachDatei[res] = neu;
        }
        _texturen[t.GetInstanceId()] = neu;
        _texturen[neu.GetInstanceId()] = neu;
        return neu;
    }

    private static string Datei(string s) => new([.. s.Select(c => char.IsAsciiLetterOrDigit(c) || c is '_' or '-' ? c : '_')]);

    private void Material(Material m, string koerper)
    {
        if (_materialName.ContainsKey(m.GetInstanceId())) { return; }
        if (m is not BaseMaterial3D mat) { throw new InvalidOperationException($"Material {m.ResourceName}: {m.GetClass()}"); }
        foreach (var p in Enum.GetValues<BaseMaterial3D.TextureParam>())
        {
            if (p == BaseMaterial3D.TextureParam.Max || mat.GetTexture(p) is not Texture2D t) { continue; }
            mat.SetTexture(p, Textur(t, $"{koerper}_{mat.ResourceName}_{p}"));
        }
        var grund = Datei($"{koerper}_{(mat.ResourceName != "" ? mat.ResourceName : "material")}");
        var ordner = _ziel + "materialien/";
        System.IO.Directory.CreateDirectory(ordner);
        for (var n = 1; ; n++)
        {
            var name = n == 1 ? grund : $"{grund}_{n}";
            mat.ResourceName = name;
            var tmp = _ziel + "materialien/_neu.tres";
            var e = ResourceSaver.Save(mat, tmp);
            if (e != Error.Ok) { throw new InvalidOperationException($"Material {name}: {e}"); }
            // feste Kennungen statt der zufaelligen von Godot (gleicher Bau = gleiche Datei)
            var text = System.IO.File.ReadAllText(tmp);
            var ids = System.Text.RegularExpressions.Regex.Matches(text, "id=\"([^\"]+)\"").Select(x => x.Groups[1].Value).Distinct().ToList();
            for (var i = 0; i < ids.Count; i++) { text = text.Replace($"\"{ids[i]}\"", $"\"{i + 1}\""); }
            System.IO.File.Delete(tmp);
            var pfad = ordner + name + ".tres";
            if (System.IO.File.Exists(pfad) && System.IO.File.ReadAllText(pfad) != text) { continue; }
            System.IO.File.WriteAllText(pfad, text);
            _materialName[m.GetInstanceId()] = name;
            break;
        }
    }

    // ---------- Schreiben: frische UBC-Szene (gleiches Skelett), eigene Netze daran, als glb ----------
    private void Schreiben(string ubcDatei, string koerper, List<(string Name, Mesh Netz, Skin Skin)> teile, string datei)
    {
        var s = Lade(ubcDatei);
        var sk = Skelett(s);
        foreach (var m in Netze(s)) { m.GetParent().RemoveChild(m); m.Free(); }
        var nah = 0;
        var fern = 0;
        var alle = teile.Sum(t => FigurNetz.Dreiecke(t.Netz));
        // gleiche Materialien (gleicher Name aus derselben Quelle) nur einmal in die Datei (sonst jede Textur mehrfach)
        var nachName = new Dictionary<string, Material>();
        foreach (var (_, netz, _) in teile)
        {
            for (var k = 0; k < netz.GetSurfaceCount(); k++)
            {
                if (netz.SurfaceGetMaterial(k) is not { } mat || mat.ResourceName == "") { continue; }
                if (nachName.TryGetValue(mat.ResourceName, out var erstes)) { netz.SurfaceSetMaterial(k, erstes); }
                else { nachName[mat.ResourceName] = mat; }
            }
        }
        foreach (var (name, netz, skin) in teile)
        {
            for (var k = 0; k < netz.GetSurfaceCount(); k++)
            {
                if (netz.SurfaceGetMaterial(k) is { } mat) { Material(mat, koerper); }
            }
            var mi = new MeshInstance3D { Name = name, Mesh = netz, Skin = skin, Skeleton = new NodePath("..") };
            sk.AddChild(mi);
            var f = Fern(netz, FernZiel(name, FigurNetz.Dreiecke(netz), alle));
            sk.AddChild(new MeshInstance3D { Name = name + "_fern", Mesh = f, Skin = skin, Skeleton = new NodePath("..") });
            nah += FigurNetz.Dreiecke(netz);
            fern += FigurNetz.Dreiecke(f);
        }
        foreach (var c in s.FindChildren("*", "", true, false)) { c.Owner = s; }
        // Bilder nicht in die glb (Materialien und Texturen liegen einmal unter materialien/ und texturen/)
        var d = new GltfDocument { ImageFormat = "None" };
        var st = new GltfState();
        var e1 = d.AppendFromScene(s, st);
        var e2 = d.WriteToFilesystem(st, _ziel + datei);
        if (e1 != Error.Ok || e2 != Error.Ok) { throw new InvalidOperationException($"glb {datei}: {e1} {e2}"); }
        Melde($"datei {datei} netze {teile.Count} dreiecke nah {nah} fern {fern}");
        s.Free();
    }

    // ---------- Bewegungen: aus UAL1 nur die Bewegungen des Spiels, unveraendert, ohne Netze ----------
    private void Bewegungen()
    {
        var ual = Lade(_q + "ual1/UAL1_RM.glb");
        var ap = ual.FindChildren("*", "AnimationPlayer", true, false).OfType<AnimationPlayer>().First();
        var lib = ap.GetAnimationLibrary("");
        var neu = new AnimationLibrary();
        foreach (var n in FigurTabelle.Bewegungen)
        {
            if (!lib.HasAnimation(n)) { throw new InvalidOperationException($"UAL1 ohne Bewegung {n}"); }
            neu.AddAnimation(n, lib.GetAnimation(n));
        }
        foreach (var m in Netze(ual)) { m.GetParent().RemoveChild(m); m.Free(); }
        ap.GetParent().RemoveChild(ap);
        ap.Free();
        var ap2 = new AnimationPlayer { Name = "AnimationPlayer" };
        ual.AddChild(ap2);
        ap2.AddAnimationLibrary("", neu);
        foreach (var c in ual.FindChildren("*", "", true, false)) { c.Owner = ual; }
        var d = new GltfDocument();
        var st = new GltfState();
        var e1 = d.AppendFromScene(ual, st);
        var e2 = d.WriteToFilesystem(st, _ziel + "bewegungen.glb");
        if (e1 != Error.Ok || e2 != Error.Ok) { throw new InvalidOperationException($"bewegungen.glb: {e1} {e2}"); }
        Melde($"datei bewegungen.glb bewegungen {FigurTabelle.Bewegungen.Length} von {lib.GetAnimationList().Count}");
        ual.Free();
    }

    // ---------- Fusshoehe (P12-851 a): je Bewegung und Bild (30 je s) so heben, dass der tiefste Ballen wie beim UAL-Original steht ----------
    private readonly SortedDictionary<string, SortedDictionary<string, int[]>> _fuss = new(StringComparer.Ordinal);
    private readonly SortedDictionary<string, float> _hoehe = new(StringComparer.Ordinal);

    private void Fusshoehe(string k, string ubcDatei)
    {
        var ubc = Lade(ubcDatei);
        var ual = Lade(_q + "ual1/UAL1_RM.glb");
        _wurzel.AddChild(ubc);
        _wurzel.AddChild(ual);
        var sk = Skelett(ubc);
        var su = Skelett(ual);
        var ap = ual.FindChildren("*", "AnimationPlayer", true, false).OfType<AnimationPlayer>().First();
        var je = new SortedDictionary<string, int[]>(StringComparer.Ordinal);
        var max = 0f;
        foreach (var n in FigurTabelle.Bewegungen)
        {
            var a = ap.GetAnimation(n);
            var bilder = Math.Max(1, (int)Math.Round(a.Length * FigurTabelle.FussBilderJeS));
            var roh = new float?[bilder + 1];
            for (var i = 0; i <= bilder; i++)
            {
                var t = Math.Min(a.Length, i / (double)FigurTabelle.FussBilderJeS);
                FigurHaltung.Setzen(sk, a, t);
                FigurHaltung.Setzen(su, a, t);
                var tu = Tief(su);
                // nur heben, nie senken; nur solange das Original mit dem Ballen am Boden steht (<= 3 cm)
                if (tu <= 0.03f) { roh[i] = Math.Max(0f, (tu - Tief(sk)) * sk.GlobalTransform.Basis.Y.Length()); }
            }
            var ersatz = FigurTabelle.Vorgaenger(n) is { } vg ? je[vg][^1] / 10000f : 0f;
            je[n] = FigurFusshoehe.Fuellen(roh, n.EndsWith("_Loop", StringComparison.Ordinal), ersatz);
            max = Math.Max(max, je[n].Max() / 10000f);
        }
        _fuss[k] = je;
        Melde(string.Create(CultureInfo.InvariantCulture, $"fusshoehe {k}: bewegungen {je.Count}, hoechste hebung {max * 100f:0.0} cm"));
        ubc.QueueFree();
        ual.QueueFree();
        if (_fuss.Count == FigurTabelle.Koerper.Length)
        {
            System.IO.File.WriteAllText(_ziel + "fusshoehe.json", FigurFusshoehe.AlsJson(_hoehe, _fuss));
            Melde("datei fusshoehe.json");
        }
    }

    private static float Tief(Skeleton3D s) => Math.Min(s.GetBoneGlobalPose(s.FindBone("ball_l")).Origin.Y, s.GetBoneGlobalPose(s.FindBone("ball_r")).Origin.Y);
}

/// <summary>Haltung einer Bewegung zu einer Zeit direkt am Skelett setzen (ohne Bewegungsspieler; Wurzelspur bleibt in Ruhe).</summary>
public static class FigurHaltung
{
    /// <summary>
    /// Knochenname einer Spur: "Armature/Skeleton3D:pelvis" (Datei mit Netz) oder "Armature/root/pelvis" (importierte
    /// bewegungen.glb ohne Netz: Knochen als Knoten), jeweils der letzte Teil.
    /// </summary>
    public static string Knochen(string pfad) => pfad[(Math.Max(pfad.LastIndexOf(':'), pfad.LastIndexOf('/')) + 1)..];

    /// <summary>Setzt die Haltung; Rueckgabe: Zahl der angewandten Spuren (0 = Bewegung passt nicht zum Skelett, Fehler).</summary>
    public static int Setzen(Skeleton3D sk, Animation a, double t)
    {
        sk.ResetBonePoses();
        var n = 0;
        for (var i = 0; i < a.GetTrackCount(); i++)
        {
            var bn = Knochen(a.TrackGetPath(i).ToString());
            var b = sk.FindBone(bn);
            if (b < 0) { continue; }
            n++;
            switch (a.TrackGetType(i))
            {
                case Animation.TrackType.Position3D:
                    if (bn == FigurTabelle.Wurzel) { continue; }
                    sk.SetBonePosePosition(b, a.PositionTrackInterpolate(i, t));
                    break;
                case Animation.TrackType.Rotation3D:
                    sk.SetBonePoseRotation(b, a.RotationTrackInterpolate(i, t));
                    break;
                case Animation.TrackType.Scale3D:
                    sk.SetBonePoseScale(b, a.ScaleTrackInterpolate(i, t));
                    break;
            }
        }
        if (n == 0) { throw new InvalidOperationException($"Bewegung passt nicht zum Skelett (keine Spur angewandt): {a.ResourceName}"); }
        return n;
    }
}
