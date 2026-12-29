using Godot;

namespace Lichtleiter.Bau;

/// <summary>
/// Rechnet die drei Fische aus dem „Animated Fish Pack“ von Quaternius (CC0) um: ein Netz mit Farbe je Ecke wie alle anderen Modelle, dazu
/// die eigene Schwimmbewegung als Tabelle (Spalte = Ecke, Zeile = Augenblick). So bleibt jede Art ein einziger Zeichenaufruf.
/// </summary>
internal static class Fische
{
    public const int Bilder = 16;
    private const float Laenge = 1.2f;

    public static async Task Umrechnen(Node wirt, string quelle, Action<Resource, string> ablegen)
    {
        for (var nr = 1; nr <= 3; nr++)
        {
            var (leser, stand) = (new FbxDocument(), new FbxState());
            if (leser.AppendFromFile(Path.Combine(quelle, $"Fish{nr}.fbx"), stand) != Error.Ok)
            {
                throw new IOException($"Fish{nr}.fbx nicht lesbar");
            }
            var szene = leser.GenerateScene(stand);
            wirt.AddChild(szene);
            await wirt.ToSignal(wirt.GetTree(), SceneTree.SignalName.ProcessFrame);
            var (netz, bewegung) = Fisch(szene);
            ablegen(netz, $"fisch{nr}");
            ablegen(bewegung, $"fisch{nr}_bewegung");
            GD.Print($"Modell fisch{nr}: {netz.SurfaceGetArrayLen(0) / 3} Dreiecke, Bewegung {bewegung.GetWidth()} x {bewegung.GetHeight()}");
            szene.QueueFree();
        }
    }

    private static T Suche<T>(Node wo) where T : Node => (T)wo.FindChildren("*", typeof(T).Name, true, false)[0];

    private static (ArrayMesh Netz, ImageTexture Bewegung) Fisch(Node szene)
    {
        var (teil, skelett, spieler) = (Suche<MeshInstance3D>(szene), Suche<Skeleton3D>(szene), Suche<AnimationPlayer>(szene));
        var name = spieler.GetAnimationList().Single(n => n.EndsWith("Swim", StringComparison.Ordinal));
        var dauer = spieler.GetAnimation(name).Length;
        var bilder = new List<Vector3[]>();
        spieler.Play(name);
        for (var b = 0; b < Bilder; b++)
        {
            spieler.Seek(dauer * b / Bilder, true);
            bilder.Add(Ecken(teil, skelett));
        }
        // Kopf nach +x, Laenge wie das bisherige eigene Modell, Mitte im Ursprung
        var dreh = new Basis(Vector3.Up, Mathf.Pi / 2);
        var kasten = new Aabb(dreh * bilder[0][0], Vector3.Zero);
        foreach (var p in bilder[0])
        {
            kasten = kasten.Expand(dreh * p);
        }
        var gross = Laenge / kasten.Size.X;
        foreach (var ecken in bilder)
        {
            for (var i = 0; i < ecken.Length; i++)
            {
                ecken[i] = ((dreh * ecken[i]) - kasten.GetCenter()) * gross;
            }
        }

        // gleiche Ecke = eine Spalte
        var spalten = new Dictionary<string, int>();
        var spalteVon = new int[bilder[0].Length];
        var ersteEcke = new List<int>();
        for (var i = 0; i < spalteVon.Length; i++)
        {
            var schluessel = string.Join("|", bilder.Select(b => b[i].Snapped(1e-5f)));
            if (!spalten.TryGetValue(schluessel, out spalteVon[i]))
            {
                spalten[schluessel] = spalteVon[i] = ersteEcke.Count;
                ersteEcke.Add(i);
            }
        }
        var bild = Image.CreateEmpty(ersteEcke.Count, Bilder, false, Image.Format.Rgbah);
        for (var b = 0; b < Bilder; b++)
        {
            for (var s = 0; s < ersteEcke.Count; s++)
            {
                var p = bilder[b][ersteEcke[s]];
                bild.SetPixel(s, b, new Color(p.X, p.Y, p.Z));
            }
        }

        var (ort, richtung, farben, werte) = (new List<Vector3>(), new List<Vector3>(), new List<Color>(), new List<Vector2>());
        var anfang = 0;
        for (var f = 0; f < teil.Mesh.GetSurfaceCount(); f++)
        {
            var farbe = ((StandardMaterial3D)teil.GetActiveMaterial(f)).AlbedoColor;
            var reihe = teil.Mesh.SurfaceGetArrays(f)[(int)Mesh.ArrayType.Index].AsInt32Array();
            for (var i = 0; i < reihe.Length; i += 3)
            {
                int[] ecken = [anfang + reihe[i], anfang + reihe[i + 1], anfang + reihe[i + 2]];
                var (p, q, r) = (bilder[0][ecken[0]], bilder[0][ecken[1]], bilder[0][ecken[2]]);
                var n = (r - p).Cross(q - p).Normalized();
                foreach (var e in ecken)
                {
                    ort.Add(bilder[0][e]);
                    richtung.Add(n);
                    farben.Add(new Color(farbe, 1f));
                    werte.Add(new Vector2(spalteVon[e], 0));
                }
            }
            anfang += teil.Mesh.SurfaceGetArrays(f)[(int)Mesh.ArrayType.Vertex].AsVector3Array().Length;
        }
        var a = new Godot.Collections.Array();
        a.Resize((int)Mesh.ArrayType.Max);
        a[(int)Mesh.ArrayType.Vertex] = ort.ToArray();
        a[(int)Mesh.ArrayType.Normal] = richtung.ToArray();
        a[(int)Mesh.ArrayType.Color] = farben.ToArray();
        a[(int)Mesh.ArrayType.TexUV] = werte.ToArray();
        var netz = new ArrayMesh();
        netz.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, a);
        return (netz, ImageTexture.CreateFromImage(bild));
    }

    /// <summary>Alle Ecken in der Haltung, die das Skelett gerade hat.</summary>
    private static Vector3[] Ecken(MeshInstance3D teil, Skeleton3D skelett)
    {
        var haut = teil.Skin;
        var knochen = Enumerable.Range(0, haut.GetBindCount())
            .Select(i => skelett.GetBoneGlobalPose(haut.GetBindName(i).IsEmpty ? haut.GetBindBone(i) : skelett.FindBone(haut.GetBindName(i))) * haut.GetBindPose(i)).ToArray();
        var alle = new List<Vector3>();
        for (var f = 0; f < teil.Mesh.GetSurfaceCount(); f++)
        {
            var a = teil.Mesh.SurfaceGetArrays(f);
            var (ecken, wer, wieviel) = (a[(int)Mesh.ArrayType.Vertex].AsVector3Array(), a[(int)Mesh.ArrayType.Bones].AsInt32Array(), a[(int)Mesh.ArrayType.Weights].AsFloat32Array());
            var je = wer.Length / ecken.Length;
            for (var i = 0; i < ecken.Length; i++)
            {
                var p = Vector3.Zero;
                for (var k = i * je; k < (i + 1) * je; k++)
                {
                    p += knochen[wer[k]] * ecken[i] * wieviel[k];
                }
                alle.Add(skelett.GlobalTransform * p);
            }
        }
        return [.. alle];
    }
}
