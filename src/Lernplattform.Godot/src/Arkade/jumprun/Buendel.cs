using Godot;
using Lernplattform.GodotEngine;

namespace Lernplattform.GodotSpiel.Arkade.Jumprun;

/// <summary>
/// Legt die Netze eines bewegten Koerpers zusammen (Weisung ARK-110: hoechstens 32 Zeichenaufrufe fuer das ganze Bild; allein die Spielfigur hatte 13,
/// weil Pullover, Hose, Schuhe und Haare je Farbton eine eigene Flaeche sind). Zusammen kommt nur, was danach genau gleich aussieht: Flaechen mit demselben
/// Stoff oder mit einfachen Stoffen, deren Bilder gleich gross sind. Die Bilder liegen unveraendert uebereinander; Farbe, Rauheit, Metall und die
/// Nummern der Bilder stehen an den Ecken (Shader <c>buendel</c>). Fernstufen und Knochen bleiben erhalten.
/// </summary>
internal static class Buendel
{
    private static readonly Dictionary<string, (ArrayMesh Netz, Skin? Haut)> Fertig = new(StringComparer.Ordinal);

    private static readonly StandardMaterial3D Ueberzug = new();

    private sealed record Teil(MeshInstance3D Knoten, int Nr, StandardMaterial3D Stoff);

    /// <summary>Die drei Bilder eines Stoffs in der Reihenfolge der Schichtnummern: Farbe, Normalen, Rauheit und Metall.</summary>
    private static Texture2D?[] Bilder(StandardMaterial3D s) => [s.AlbedoTexture, s.NormalEnabled ? s.NormalTexture : null, s.RoughnessTexture];

    /// <param name="shader">Der Shader <c>buendel</c> des Spiels.</param>
    /// <param name="ueberzug">Der Koerper bekommt danach ueberall denselben Stoff (rote Kopie): dann kommen alle Flaechen in ein Netz.</param>
    public static void Machen(Node wurzel, Shader shader, bool ueberzug = false)
    {
        foreach (var skelett in wurzel.FindChildren("*", "Skeleton3D", true, false).OfType<Skeleton3D>())
        {
            var knoten = skelett.GetChildren().OfType<MeshInstance3D>().Where(m => m is { Visible: true, Skin: not null } && Teile(m, ueberzug).Count > 0).ToList();
            foreach (var teile in Gruppen(knoten.Select(m => Teile(m, ueberzug))).Where(g => g.Count > 1))
            {
                var (netz, haut) = Netz(skelett, teile, shader);
                var erster = teile[0].Knoten;
                var ganz = new MeshInstance3D { Name = "Buendel_" + erster.Name, Mesh = netz, Skin = haut, CustomAabb = erster.CustomAabb, CastShadow = erster.CastShadow };
                foreach (var k in teile.Select(t => t.Knoten).Distinct().ToList())
                {
                    skelett.RemoveChild(k);
                    k.QueueFree();
                }
                skelett.AddChild(ganz);
                ganz.Skeleton = new NodePath("..");
            }
        }
        // starre Teile bewegen sich jedes fuer sich: dort kommen nur die Flaechen eines Knotens zusammen
        foreach (var m in wurzel.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>().Where(m => m.Skin is null))
        {
            var gruppen = Gruppen([Teile(m, false)]).ToList();
            if (gruppen is [{ Count: > 1 } alle])
            {
                (m.Mesh, _) = Netz(null, alle, shader);
            }
        }
    }

    /// <summary>Alle Flaechen eines Knotens, leer, wenn eine davon nicht in ein Buendel darf.</summary>
    private static List<Teil> Teile(MeshInstance3D m, bool ueberzug)
    {
        if (m.Mesh is not ArrayMesh netz || netz.GetBlendShapeCount() > 0 || m.MaterialOverride is not null)
        {
            return [];
        }
        if (ueberzug)
        {
            return [.. Enumerable.Range(0, netz.GetSurfaceCount()).Select(i => new Teil(m, i, Ueberzug))];
        }
        var teile = Enumerable.Range(0, netz.GetSurfaceCount()).Select(i => (Nr: i, Stoff: m.GetActiveMaterial(i) as StandardMaterial3D)).ToList();
        return teile.All(t => t.Stoff is not null && Einfach(t.Stoff)) ? [.. teile.Select(t => new Teil(m, t.Nr, t.Stoff!))] : [];
    }

    /// <summary>Nur was der Shader genauso zeichnet.</summary>
    private static bool Einfach(StandardMaterial3D s) => s is
    {
        EmissionEnabled: false, AOEnabled: false, RimEnabled: false, ClearcoatEnabled: false, SubsurfScatterEnabled: false, BacklightEnabled: false, Transparency: BaseMaterial3D.TransparencyEnum.Disabled,
        CullMode: BaseMaterial3D.CullModeEnum.Disabled, ShadingMode: BaseMaterial3D.ShadingModeEnum.PerPixel, MetallicSpecular: 0.5f, NormalScale: 1, VertexColorIsSrgb: false, NextPass: null,
    } && s.RoughnessTexture?.GetInstanceId() == s.MetallicTexture?.GetInstanceId()
        && (s.RoughnessTexture is null || (s.RoughnessTextureChannel == BaseMaterial3D.TextureChannel.Green && s.MetallicTextureChannel == BaseMaterial3D.TextureChannel.Blue));

    /// <summary>Knoten, deren Bilder je Sorte gleich gross und gleich gespeichert sind; ein Knoten bleibt immer ganz.</summary>
    private static List<List<Teil>> Gruppen(IEnumerable<List<Teil>> knoten)
    {
        var gruppen = new List<(string?[] Art, List<Teil> Teile)>();
        foreach (var teile in knoten)
        {
            var arten = teile.Select(t => Bilder(t.Stoff).Select(b => b is null ? null : $"{b.GetSize()} {b.GetImage()?.GetFormat()} {b.GetImage()?.HasMipmaps()}").ToArray()).ToList();
            var eigen = Enumerable.Range(0, 3).Select(i => arten.Select(a => a[i]).Where(a => a is not null).Distinct().ToList()).ToList();
            if (teile.Count == 0 || eigen.Any(e => e.Count > 1))
            {
                continue;
            }
            var hier = gruppen.FindIndex(g => Enumerable.Range(0, 3).All(i => eigen[i].Count == 0 || g.Art[i] is null || g.Art[i] == eigen[i][0]));
            if (hier < 0)
            {
                hier = gruppen.Count;
                gruppen.Add((new string?[3], []));
            }
            for (var i = 0; i < 3; i++)
            {
                gruppen[hier].Art[i] ??= eigen[i].FirstOrDefault();
            }
            gruppen[hier].Teile.AddRange(teile);
        }
        return [.. gruppen.Select(g => g.Teile)];
    }

    private static (ArrayMesh Netz, Skin? Haut) Netz(Skeleton3D? skelett, List<Teil> teile, Shader shader)
    {
        var kennung = string.Join("|", teile.Select(t => $"{t.Knoten.Mesh.GetInstanceId()}/{t.Nr}/{t.Stoff.AlbedoColor}/{t.Stoff.Roughness}/{t.Stoff.Metallic}/{string.Join("/", Bilder(t.Stoff).Select(b => b?.GetInstanceId()))}"));
        if (Fertig.TryGetValue(kennung, out var da))
        {
            return da;
        }
        if (teile.All(t => t.Stoff == teile[0].Stoff))
        {
            var gleich = Bauen(skelett, teile, null);
            gleich.Netz.SurfaceSetMaterial(0, teile[0].Stoff);
            return Fertig[kennung] = gleich;
        }
        var stoff = ArkadeFesthalten.Halten(new ShaderMaterial { Shader = shader });
        var schichten = teile.Select(_ => new[] { -1, -1, -1 }).ToList();
        foreach (var (i, name) in new[] { (0, "farbe"), (1, "normale"), (2, "orm") })
        {
            var bilder = teile.Select(t => Bilder(t.Stoff)[i]).OfType<Texture2D>().DistinctBy(b => b.GetInstanceId()).ToList();
            if (bilder.Count == 0)
            {
                continue;
            }
            var reihe = ArkadeFesthalten.Halten(new Texture2DArray());
            // Bilderliste bis nach dem Aufruf festhalten: Godots Anbindung tut es nicht (siehe NetzFelder)
            Godot.Collections.Array<Image> lagen = [.. bilder.Select(b => b.GetImage())];
            var fehler = reihe.CreateFromImages(lagen);
            GC.KeepAlive(lagen);
            if (fehler != Error.Ok)
            {
                throw new InvalidOperationException("Bilder passen nicht zusammen: " + fehler);
            }
            stoff.SetShaderParameter(name, reihe);
            for (var t = 0; t < teile.Count; t++)
            {
                schichten[t][i] = bilder.FindIndex(b => b.GetInstanceId() == Bilder(teile[t].Stoff)[i]?.GetInstanceId());
            }
        }
        var neu = Bauen(skelett, teile, schichten);
        neu.Netz.SurfaceSetMaterial(0, stoff);
        return Fertig[kennung] = neu;
    }

    private static string Knochen(Skeleton3D skelett, Skin haut, int nr) => haut.GetBindName(nr).ToString() is { Length: > 0 } n ? n : skelett.GetBoneName(haut.GetBindBone(nr));

    /// <param name="skelett">Null = starres Netz.</param>
    /// <param name="schichten">Je Teil die Nummern seiner Bilder; null = alle haben denselben Stoff, dann bleiben ihre Ecken, wie sie sind.</param>
    private static (ArrayMesh Netz, Skin? Haut) Bauen(Skeleton3D? skelett, List<Teil> teile, List<int[]>? schichten)
    {
        var haut = skelett is null ? null : new Skin();
        var binden = new Dictionary<(string, Transform3D), int>();
        var (orte, normalen, tangenten, uv, werte, farben) = (new List<Vector3>(), new List<Vector3>(), new List<float>(), new List<Vector2>(), new List<Vector2>(), new List<float>());
        var nummernJe = new List<float>();
        var (eckfarben, knochen, gewichte) = (new List<Color>(), new List<int>(), new List<float>());
        var stufen = new List<(int[] Voll, List<(float Ab, int[] Ecken)> Fern)>();
        var breit = skelett is null ? 0 : teile.Max(t => t.Knoten.Mesh.SurfaceGetArrays(t.Nr) is var a ? a.Hole<int[]>(Mesh.ArrayType.Bones).Length / a.Hole<Vector3[]>(Mesh.ArrayType.Vertex).Length : 0);
        for (var nr = 0; nr < teile.Count; nr++)
        {
            var t = teile[nr];
            var schicht = schichten?[nr] ?? [0, 0, 0];
            var a = t.Knoten.Mesh.SurfaceGetArrays(t.Nr);
            var v = a.Hole<Vector3[]>(Mesh.ArrayType.Vertex);
            var (ab, zahl) = (orte.Count, v.Length);
            orte.AddRange(v);
            normalen.AddRange(a.Hole<Vector3[]>(Mesh.ArrayType.Normal));
            tangenten.AddRange(a.Art(Mesh.ArrayType.Tangent) == Variant.Type.PackedFloat32Array ? a.Hole<float[]>(Mesh.ArrayType.Tangent) : Enumerable.Range(0, zahl * 4).Select(i => i % 4 is 0 or 3 ? 1f : 0));
            uv.AddRange(a.Hole<Vector2[]>(Mesh.ArrayType.TexUV));
            var gemalt = t.Stoff.VertexColorUseAsAlbedo && a.Art(Mesh.ArrayType.Color) == Variant.Type.PackedColorArray ? a.Hole<Color[]>(Mesh.ArrayType.Color) : null;
            eckfarben.AddRange(gemalt ?? Enumerable.Repeat(Colors.White, zahl));
            var ton = t.Stoff.AlbedoColor.SrgbToLinear();
            for (var i = 0; i < zahl; i++)
            {
                farben.AddRange([ton.R, ton.G, ton.B, schicht[0]]);
                nummernJe.AddRange([schicht[1], schicht[2]]);
                werte.Add(new(t.Stoff.Roughness, t.Stoff.Metallic));
            }
            if (skelett is not null)
            {
                var nummern = Enumerable.Range(0, t.Knoten.Skin.GetBindCount()).Select(i =>
                {
                    var b = (Knochen(skelett, t.Knoten.Skin, i), t.Knoten.Skin.GetBindPose(i));
                    if (!binden.TryGetValue(b, out var stelle))
                    {
                        binden[b] = stelle = binden.Count;
                        haut!.AddNamedBind(b.Item1, b.Item2);
                    }
                    return stelle;
                }).ToArray();
                var (kn, ge) = (a.Hole<int[]>(Mesh.ArrayType.Bones), a.Hole<float[]>(Mesh.ArrayType.Weights));
                var je = kn.Length / zahl;
                for (var i = 0; i < zahl * breit; i++)
                {
                    var (ecke, k) = (i / breit, i % breit);
                    knochen.Add(k < je ? nummern[kn[(ecke * je) + k]] : 0);
                    gewichte.Add(k < je ? ge[(ecke * je) + k] : 0);
                }
            }
            stufen.Add(([.. a.Hole<int[]>(Mesh.ArrayType.Index).Select(i => i + ab)], [.. Fernstufen(t.Knoten.Mesh, t.Nr, zahl).Select(f => (f.Ab, f.Ecken.Select(i => i + ab).ToArray()))]));
        }
        var neu = new Godot.Collections.Array();
        neu.Resize((int)Mesh.ArrayType.Max);
        neu.Eintragen(Mesh.ArrayType.Vertex, orte.ToArray());
        neu.Eintragen(Mesh.ArrayType.Normal, normalen.ToArray());
        neu.Eintragen(Mesh.ArrayType.Tangent, tangenten.ToArray());
        neu.Eintragen(Mesh.ArrayType.TexUV, uv.ToArray());
        neu.Eintragen(Mesh.ArrayType.Color, eckfarben.ToArray());
        if (breit > 0)
        {
            neu.Eintragen(Mesh.ArrayType.Bones, knochen.ToArray());
            neu.Eintragen(Mesh.ArrayType.Weights, gewichte.ToArray());
        }
        neu.Eintragen(Mesh.ArrayType.Index, stufen.SelectMany(s => s.Voll).ToArray());
        var format = breit == 8 ? Mesh.ArrayFormat.FlagUse8BoneWeights : 0;
        if (schichten is not null)
        {
            neu.Eintragen(Mesh.ArrayType.TexUV2, werte.ToArray());
            neu.Eintragen(Mesh.ArrayType.Custom0, farben.ToArray());
            neu.Eintragen(Mesh.ArrayType.Custom1, nummernJe.ToArray());
            format |= (Mesh.ArrayFormat)(((long)Mesh.ArrayCustomFormat.RgbaFloat << (int)Mesh.ArrayFormat.FormatCustom0Shift) | ((long)Mesh.ArrayCustomFormat.RgFloat << (int)Mesh.ArrayFormat.FormatCustom1Shift));
        }
        // jede Schwelle eines Teils ist eine Schwelle des Ganzen; jeder Teil steht darin mit genau der Stufe, die er auch allein haette
        var fern = new Godot.Collections.Dictionary();
        foreach (var ab in stufen.SelectMany(s => s.Fern.Select(f => f.Ab)).Distinct().Order())
        {
            fern[ab] = stufen.SelectMany(s => s.Fern.Where(f => f.Ab <= ab).OrderBy(f => f.Ab).Select(f => f.Ecken).LastOrDefault() ?? s.Voll).ToArray();
        }
        var netz = new ArrayMesh();
        NetzFelder.Flaeche(netz, Mesh.PrimitiveType.Triangles, neu, fern, format);
        return (netz, haut);
    }

    /// <summary>Vereinfachte Fassungen, die der Import angelegt hat, mit der Schwelle, ab der Godot sie nimmt.</summary>
    private static List<(float Ab, int[] Ecken)> Fernstufen(Mesh netz, int nr, int zahl)
    {
        var flaeche = RenderingServer.MeshGetSurface(netz.GetRid(), nr);
        var stufen = new List<(float, int[])>();
        if (flaeche.TryGetValue("lods", out var wert))
        {
            foreach (var l in wert.AsGodotArray<Godot.Collections.Dictionary>())
            {
                var roh = l["index_data"].AsByteArray();
                // Godot speichert Eckennummern bis 65536 Ecken in zwei Bytes, sonst in vier
                var ecken = new int[roh.Length / (zahl <= 65536 ? 2 : 4)];
                for (var i = 0; i < ecken.Length; i++)
                {
                    ecken[i] = zahl <= 65536 ? BitConverter.ToUInt16(roh, i * 2) : BitConverter.ToInt32(roh, i * 4);
                }
                stufen.Add((l["edge_length"].AsSingle(), ecken));
            }
        }
        GC.KeepAlive(flaeche);
        return stufen;
    }
}
