// A 1.62.0 (Weisung P12-861 E3, Kurzplan B2P-30 Abschnitt 5): Leute mit hoechstens 2 Zeichenaufrufen je Figur. Alle Netze einer
// Figur (Haut, Augen, Kleidung, Frisur) werden zu einem gehaeuteten Netz mit einer Flaeche zusammengelegt; ihre Texturen liegen in
// einem gemeinsamen Bild (Atlas, Kacheln 512), die Farbe jeder Flaeche (Hautton, Haarfarbe, Oberteil) steht in der Eckfarbe.
// Gleiche Texturen = gleicher Atlas (einmal je Programmlauf). Die Spielfigur selbst bleibt unveraendert (volle Texturen).
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Lernplattform.GodotSpiel.Figuren;

public static class FigurZusammen
{
    /// <summary>Kachelgroesse im Atlas (Bildpunkte) und Rand je Kachel gegen Ueberlaufen der Nachbarkachel.</summary>
    public const int Kachel = 512, Rand = 8;

    /// <summary>Atlas 4 x 2 Kacheln (2048 x 1024): reicht fuer alle Figuren (hoechstens 7 Texturen plus Weiss).</summary>
    public const int Spalten = 4, Zeilen = 2;

    private sealed record Atlas(ImageTexture Bild, Dictionary<string, Rect2> Kacheln);

    private static readonly Dictionary<string, Atlas> Atlanten = new(StringComparer.Ordinal);
    private static readonly Dictionary<Texture2D, string> Schluessel = [];
    private const string Weiss = "#weiss";

    /// <summary>Kennung einer Textur fuer den Atlas (Pfad, sonst die eigene Nummer der erzeugten Textur, z. B. Grauwerte).</summary>
    private static string Kennung(Texture2D t)
    {
        if (!Schluessel.TryGetValue(t, out var k))
        {
            k = t.ResourcePath is { Length: > 0 } p ? p : "#" + t.GetInstanceId();
            Schluessel[t] = k;
        }
        return k;
    }

    /// <summary>
    /// Legt alle Netze von <paramref name="m"/> zu einem zusammen (ersetzt sie unter dem Skelett) und gibt das eine Material zurueck.
    /// Enthaelt das Modell Nah- und Fernfassung (<see cref="FigurModell.Bauen"/> mit fern = null), entsteht je Fassung ein Netz:
    /// die Nahfassung bis <paramref name="nahBis"/> (Welt-Einheiten von der Kamera), die Fernfassung ab dort (Godot-Sichtweite,
    /// je Bild nichts zu rechnen).
    /// </summary>
    public static ShaderMaterial Machen(FigurModell m, float nahBis = 0f)
    {
        var teile = m.Haut.Concat(m.Kleidung).Concat(m.Haar).ToList();
        // Flaechen mit ihrem Material (nach dem Einfaerben: FigurLicht mit uFarbe/uBild)
        var flaechen = new List<(MeshInstance3D Mi, int K, Color Farbe, Texture2D? Bild)>();
        foreach (var mi in teile)
        {
            for (var k = 0; k < mi.Mesh.GetSurfaceCount(); k++)
            {
                var lm = mi.GetActiveMaterial(k) as ShaderMaterial ?? throw new InvalidOperationException("Figur ohne Licht-Material");
                var f = (Vector4)lm.GetShaderParameter("uFarbe");
                var mitBild = (float)lm.GetShaderParameter("uMitBild") > 0.5f;
                flaechen.Add((mi, k, new Color(f.X, f.Y, f.Z), mitBild ? lm.GetShaderParameter("uBild").As<Texture2D>() : null));
            }
        }
        var bilder = flaechen.Where(f => f.Bild is not null).Select(f => f.Bild!).DistinctBy(Kennung).ToList();
        var atlas = AtlasFuer(bilder);

        var mat = FigurLicht.AtlasMaterial(atlas.Bild);
        var gruppen = flaechen.GroupBy(f => FigurModell.IstFern(f.Mi.Name)).ToList();
        var neueNetze = gruppen.Select(g => (Fern: g.Key, Mi: Netz(m, g.ToList(), atlas, mat))).ToList();
        foreach (var mi in teile)
        {
            mi.GetParent().RemoveChild(mi);
            mi.Free();
        }
        m.Haut.Clear();
        m.Kleidung.Clear();
        m.Haar.Clear();
        foreach (var (fern, ganz) in neueNetze)
        {
            if (neueNetze.Count > 1)
            {
                if (fern) { ganz.VisibilityRangeBegin = nahBis; } else { ganz.VisibilityRangeEnd = nahBis; }
            }
            ganz.Name = fern ? "Figur_zusammen_fern" : "Figur_zusammen";
            m.Skelett.AddChild(ganz);
            m.Haut.Add(ganz);
        }
        return mat;
    }

    private static MeshInstance3D Netz(FigurModell m, List<(MeshInstance3D Mi, int K, Color Farbe, Texture2D? Bild)> flaechen, Atlas atlas, ShaderMaterial mat)
    {
        // gemeinsame Bindung: gleiche (Knochen, Bindlage) nur einmal
        var skin = new Skin();
        var binds = new Dictionary<(string, Transform3D), int>();
        var ecken = new List<Vector3>();
        var normalen = new List<Vector3>();
        var uvs = new List<Vector2>();
        var farben = new List<Color>();
        var kacheln = new List<float>();
        var knochen = new List<int>();
        var gewichte = new List<float>();
        var indizes = new List<int>();
        const int Stellen = 8;
        // A 1.64.0 (Weisung P12-929): Herkunft jeder Flaeche (Material, erste Ecke, Zahl der Ecken) fuer die Farbpruefung der Leute
        var herkunftNamen = new List<string>();
        var herkunftAb = new List<int>();
        foreach (var (mi, k, farbe, bild) in flaechen)
        {
            herkunftNamen.Add(mi.GetActiveMaterial(k)?.ResourceName ?? "");
            herkunftAb.Add(ecken.Count);
            var ar = mi.Mesh.SurfaceGetArrays(k);
            var v = (Vector3[])ar[(int)Mesh.ArrayType.Vertex];
            var n = ar[(int)Mesh.ArrayType.Normal].VariantType == Variant.Type.Nil ? new Vector3[v.Length] : (Vector3[])ar[(int)Mesh.ArrayType.Normal];
            var uv = ar[(int)Mesh.ArrayType.TexUV].VariantType == Variant.Type.Nil ? new Vector2[v.Length] : (Vector2[])ar[(int)Mesh.ArrayType.TexUV];
            var bo = (int[])ar[(int)Mesh.ArrayType.Bones];
            var we = (float[])ar[(int)Mesh.ArrayType.Weights];
            var idx = (int[])ar[(int)Mesh.ArrayType.Index];
            var st = bo.Length / v.Length;
            var umbau = new int[mi.Skin.GetBindCount()];
            for (var b = 0; b < umbau.Length; b++)
            {
                var schl = (FigurNetz.KnochenName(m.Skelett, mi.Skin, b), mi.Skin.GetBindPose(b));
                if (!binds.TryGetValue(schl, out var nr))
                {
                    nr = skin.GetBindCount();
                    skin.AddNamedBind(schl.Item1, schl.Item2);
                    binds[schl] = nr;
                }
                umbau[b] = nr;
            }
            var r = atlas.Kacheln[bild is null ? Weiss : Kennung(bild)];
            // Eckfarbe = Farbe der Flaeche durch EckTeiler (Eckfarbe nur 0..1), der Shader nimmt wieder mal EckTeiler
            var ef = new Color(Math.Clamp(farbe.R / EckTeiler, 0f, 1f), Math.Clamp(farbe.G / EckTeiler, 0f, 1f), Math.Clamp(farbe.B / EckTeiler, 0f, 1f),
                Bereich(mi.GetActiveMaterial(k)?.ResourceName ?? ""));
            var basis = ecken.Count;
            for (var i = 0; i < v.Length; i++)
            {
                ecken.Add(v[i]);
                normalen.Add(n[i]);
                uvs.Add(uv[i]);
                farben.Add(ef);
                kacheln.Add(r.Position.X); kacheln.Add(r.Position.Y); kacheln.Add(r.Size.X); kacheln.Add(r.Size.Y);
                for (var s = 0; s < Stellen; s++)
                {
                    knochen.Add(s < st ? umbau[bo[(i * st) + s]] : 0);
                    gewichte.Add(s < st ? we[(i * st) + s] : 0f);
                }
            }
            foreach (var i in idx) { indizes.Add(basis + i); }
        }
        var neu = new Godot.Collections.Array();
        neu.Resize((int)Mesh.ArrayType.Max);
        neu[(int)Mesh.ArrayType.Vertex] = ecken.ToArray();
        neu[(int)Mesh.ArrayType.Normal] = normalen.ToArray();
        neu[(int)Mesh.ArrayType.TexUV] = uvs.ToArray();
        neu[(int)Mesh.ArrayType.Color] = farben.ToArray();
        neu[(int)Mesh.ArrayType.Custom0] = kacheln.ToArray();
        neu[(int)Mesh.ArrayType.Bones] = knochen.ToArray();
        neu[(int)Mesh.ArrayType.Weights] = gewichte.ToArray();
        neu[(int)Mesh.ArrayType.Index] = indizes.ToArray();
        var netz = new ArrayMesh();
        var format = Mesh.ArrayFormat.FlagUse8BoneWeights | (Mesh.ArrayFormat)((long)Mesh.ArrayCustomFormat.RgbaFloat << (int)Mesh.ArrayFormat.FormatCustom0Shift);
        netz.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, neu, null, null, format);
        netz.SurfaceSetMaterial(0, mat);
        herkunftAb.Add(ecken.Count);
        netz.SetMeta(HerkunftNamen, herkunftNamen.ToArray());
        netz.SetMeta(HerkunftAb, herkunftAb.ToArray());
        return new MeshInstance3D { Mesh = netz, Skin = skin, Skeleton = new NodePath(".."), CustomAabb = FigurModell.Sichtbox };
    }

    /// <summary>
    /// Teiler der Eckfarbe (die Eckfarbe kann nur 0..1 halten). A 1.64.0 (Weisung P12-929, FigurLeuteFarbPruefung): bis A 1.64.0 war
    /// es 2; helle Haut braucht im Blau aber 2,29 (#F5D0B5 zum Mittel der Haut-Textur), die Leute zeigten sie so gelblich (#DAB88A statt
    /// #F5D0B5). 3 reicht fuer die Hautfarben bis zum Faktor 3 der Spielfigur (Spielfigur.HautHoechst).
    /// </summary>
    public const float EckTeiler = 3f;

    /// <summary>Meta-Werte des zusammengelegten Netzes: Material je Flaeche und ihre erste Ecke (letzter Wert = Zahl aller Ecken).</summary>
    public static readonly StringName HerkunftNamen = "herkunft_namen", HerkunftAb = "herkunft_ab";

    /// <summary>Bereich einer Flaeche im Alpha der Eckfarbe (fuer Wartende mit eigener Farbe je Stueck): 1 = fest, 0,75 = Haut,
    /// 0,5 = Haar (auch Augenbrauen), 0,25 = Oberteil (Alltag). Namen wie <see cref="Spielfigur"/> beim Einfaerben.</summary>
    public static float Bereich(string material) =>
        material.Contains("Superhero", StringComparison.Ordinal) ? BereichHaut
        : material.Contains("Hair", StringComparison.Ordinal) ? BereichHaar
        : material.Contains("_M_Pullover_", StringComparison.Ordinal) || material.Contains("_M_Oberteil_", StringComparison.Ordinal) ? BereichOberteil
        : 1f;

    public const float BereichHaut = 0.75f, BereichHaar = 0.5f, BereichOberteil = 0.25f;

    private static Atlas AtlasFuer(List<Texture2D> bilder)
    {
        var namen = bilder.Select(Kennung).ToList();
        var schl = string.Join("|", namen);
        if (Atlanten.TryGetValue(schl, out var fertig)) { return fertig; }
        if (bilder.Count + 1 > Spalten * Zeilen) { throw new InvalidOperationException($"Atlas: {bilder.Count} Texturen, Platz fuer {(Spalten * Zeilen) - 1}"); }
        var ziel = Image.CreateEmpty(Kachel * Spalten, Kachel * Zeilen, false, Image.Format.Rgba8);
        var kacheln = new Dictionary<string, Rect2>(StringComparer.Ordinal);
        var nr = 0;
        void Setzen(string name, Image bild)
        {
            var x0 = nr % Spalten * Kachel;
            var y0 = nr / Spalten * Kachel;
            nr++;
            var innen = Kachel - (2 * Rand);
            bild.Resize(innen, innen, Image.Interpolation.Bilinear);
            ziel.BlitRect(bild, new Rect2I(0, 0, innen, innen), new Vector2I(x0 + Rand, y0 + Rand));
            // Rand: aeusserste Zeilen/Spalten der Kachel nach aussen wiederholen
            for (var i = 0; i < Rand; i++)
            {
                ziel.BlitRect(ziel, new Rect2I(x0 + Rand, y0 + Rand, innen, 1), new Vector2I(x0 + Rand, y0 + i));
                ziel.BlitRect(ziel, new Rect2I(x0 + Rand, y0 + Rand + innen - 1, innen, 1), new Vector2I(x0 + Rand, y0 + Rand + innen + i));
            }
            for (var i = 0; i < Rand; i++)
            {
                ziel.BlitRect(ziel, new Rect2I(x0 + Rand, y0, 1, Kachel), new Vector2I(x0 + i, y0));
                ziel.BlitRect(ziel, new Rect2I(x0 + Rand + innen - 1, y0, 1, Kachel), new Vector2I(x0 + Rand + innen + i, y0));
            }
            kacheln[name] = new Rect2((x0 + Rand) / (float)ziel.GetWidth(), (y0 + Rand) / (float)ziel.GetHeight(),
                innen / (float)ziel.GetWidth(), innen / (float)ziel.GetHeight());
        }
        var weiss = Image.CreateEmpty(16, 16, false, Image.Format.Rgba8);
        weiss.Fill(Colors.White);
        Setzen(Weiss, weiss);
        for (var i = 0; i < bilder.Count; i++)
        {
            // Kopie: ohne Grafikchip (--headless) gibt GetImage das gespeicherte Bild selbst zurueck, Aendern veraenderte die Textur (A 1.65.0)
            var b = (Image)bilder[i].GetImage().Duplicate();
            if (b.IsCompressed()) { b.Decompress(); }
            if (b.HasMipmaps()) { b.ClearMipmaps(); }
            b.Convert(Image.Format.Rgba8);
            Setzen(namen[i], b);
        }
        ziel.GenerateMipmaps();
        var a = new Atlas(ImageTexture.CreateFromImage(ziel), kacheln);
        Atlanten[schl] = a;
        return a;
    }
}
