using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Lernplattform.GodotSpiel.Arkade.Rpg;

/// <summary>
/// Kleidung und Koerper der App-Figur bestehen aus vielen Netzen mit eigenen Stoffen, jeder kostet einen Zeichenaufruf und einen fuer den
/// Schatten. Hier kommen sie beim Aufbauen in moeglichst wenige Netze: gleicher Stoff in eins, und einfache Stoffe (Bild, Farbe, Rauheit)
/// mit gleich grossen Bildern ebenfalls in eins, ihre Bilder werden dafuer zu einem Stapel (kleidung.gdshader). Ecken und Aussehen
/// bleiben, die Dateien der App werden nicht angefasst.
/// </summary>
public static class RpgStoffe
{
    public static IEnumerable<(MeshInstance3D Netz, bool Klein)> Zusammenlegen(IReadOnlyList<MeshInstance3D> netze, Shader kleidung)
    {
        static string Bindung(Skin s) => string.Join('|', Enumerable.Range(0, s.GetBindCount()).Select(i => $"{s.GetBindName(i)},{s.GetBindBone(i)},{s.GetBindPose(i)}"));
        var gruppen = new Dictionary<(string, string), Sammlung>();
        foreach (var n in netze)
        {
            var bindung = Bindung(n.Skin);
            for (var i = 0; i < n.Mesh.GetSurfaceCount(); i++)
            {
                var stoff = n.GetActiveMaterial(i);
                var einfach = stoff is StandardMaterial3D s && Einfach(s) ? s : null;
                var art = einfach is not null ? $"Stapel {einfach.AlbedoTexture.GetWidth()} {einfach.AlbedoTexture.GetHeight()}"
                    : stoff is StandardMaterial3D x ? $"{x.AlbedoTexture?.GetRid()} {x.AlbedoColor} {x.Transparency} {x.CullMode} {x.NormalTexture?.GetRid()} {x.RoughnessTexture?.GetRid()} {x.Roughness} {x.VertexColorUseAsAlbedo}"
                    : stoff.GetRid().ToString();
                if (!gruppen.TryGetValue((art, bindung), out var g)) { gruppen[(art, bindung)] = g = new Sammlung(stoff, n.Skin, einfach is not null); }
                g.Dazu(n.Mesh.SurfaceGetArrays(i), einfach);
            }
        }
        return [.. gruppen.Values.Select(g => (g.Bauen(kleidung), g.Klein))];
    }

    /// <summary>Nur Bild, Farbe und Rauheit, sonst alles wie Godots Vorgabe: das kann kleidung.gdshader genauso.</summary>
    private static bool Einfach(StandardMaterial3D s) =>
        s is { AlbedoTexture: not null, NormalTexture: null, RoughnessTexture: null, MetallicTexture: null, EmissionEnabled: false, DetailEnabled: false, AOEnabled: false, RimEnabled: false, ClearcoatEnabled: false }
            and { SubsurfScatterEnabled: false, BacklightEnabled: false, AnisotropyEnabled: false, HeightmapEnabled: false, VertexColorIsSrgb: false, Grow: false }
        && s.Metallic == 0f && s.MetallicSpecular == 0.5f && s.Transparency == BaseMaterial3D.TransparencyEnum.Disabled && s.CullMode == BaseMaterial3D.CullModeEnum.Disabled
        && s.ShadingMode == BaseMaterial3D.ShadingModeEnum.PerPixel && s.TextureFilter == BaseMaterial3D.TextureFilterEnum.LinearWithMipmaps && s.TextureRepeat && s.NextPass is null
        && s.Uv1Scale == Vector3.One && s.Uv1Offset == Vector3.Zero;

    private sealed class Sammlung(Material stoff, Skin haut, bool stapel)
    {
        private readonly List<Vector3> _ecken = [], _richtungen = [];
        private readonly List<Vector2> _bild = [], _ebene = [];
        private readonly List<Color> _farben = [];
        private readonly List<float> _tangenten = [], _gewichte = [], _stofffarbe = [];
        private readonly List<int> _knochen = [], _folge = [];
        private readonly List<Texture2D> _bilder = [];

        /// <summary>Augen, Brauen, Wimpern, Haaransatz: liegen im Umriss des Kopfes, ihr eigener Schatten waere nie zu sehen.</summary>
        public bool Klein => _folge.Count < 6000;

        public void Dazu(Godot.Collections.Array a, StandardMaterial3D? einfach)
        {
            bool Hat(Mesh.ArrayType art) => a[(int)art].VariantType != Variant.Type.Nil;
            var (ab, ecken) = (_ecken.Count, (Vector3[])a[(int)Mesh.ArrayType.Vertex]);
            _ecken.AddRange(ecken);
            _richtungen.AddRange((Vector3[])a[(int)Mesh.ArrayType.Normal]);
            _bild.AddRange(Hat(Mesh.ArrayType.TexUV) ? (Vector2[])a[(int)Mesh.ArrayType.TexUV] : new Vector2[ecken.Length]);
            // ohne eigene Eckenfarbe zaehlt der Stoff unveraendert, das ist Weiss
            _farben.AddRange(Hat(Mesh.ArrayType.Color) && einfach is not { VertexColorUseAsAlbedo: false } ? (Color[])a[(int)Mesh.ArrayType.Color] : Enumerable.Repeat(Colors.White, ecken.Length));
            _tangenten.AddRange(Hat(Mesh.ArrayType.Tangent) ? (float[])a[(int)Mesh.ArrayType.Tangent] : Enumerable.Range(0, ecken.Length).SelectMany(_ => new[] { 1f, 0f, 0f, 1f }));
            var (knochen, gewichte) = ((int[])a[(int)Mesh.ArrayType.Bones], (float[])a[(int)Mesh.ArrayType.Weights]);
            if (knochen.Length != ecken.Length * 4) { throw new InvalidOperationException("Figur mit " + (knochen.Length / ecken.Length) + " Knochen je Ecke"); }
            _knochen.AddRange(knochen);
            _gewichte.AddRange(gewichte);
            _folge.AddRange((Hat(Mesh.ArrayType.Index) ? (int[])a[(int)Mesh.ArrayType.Index] : Enumerable.Range(0, ecken.Length)).Select(i => i + ab));
            if (einfach is null) { return; }
            var ebene = _bilder.FindIndex(b => b.GetRid() == einfach.AlbedoTexture.GetRid());
            if (ebene < 0) { ebene = _bilder.Count; _bilder.Add(einfach.AlbedoTexture); }
            var f = einfach.AlbedoColor.SrgbToLinear();
            _ebene.AddRange(Enumerable.Repeat(new Vector2(ebene, einfach.Roughness), ecken.Length));
            for (var i = 0; i < ecken.Length; i++) { _stofffarbe.AddRange([f.R, f.G, f.B, 1f]); }
        }

        public MeshInstance3D Bauen(Shader kleidung)
        {
            var a = new Godot.Collections.Array();
            a.Resize((int)Mesh.ArrayType.Max);
            a[(int)Mesh.ArrayType.Vertex] = _ecken.ToArray();
            a[(int)Mesh.ArrayType.Normal] = _richtungen.ToArray();
            a[(int)Mesh.ArrayType.Tangent] = _tangenten.ToArray();
            a[(int)Mesh.ArrayType.Color] = _farben.ToArray();
            a[(int)Mesh.ArrayType.TexUV] = _bild.ToArray();
            a[(int)Mesh.ArrayType.Bones] = _knochen.ToArray();
            a[(int)Mesh.ArrayType.Weights] = _gewichte.ToArray();
            a[(int)Mesh.ArrayType.Index] = _folge.ToArray();
            var format = default(Mesh.ArrayFormat);
            if (stapel)
            {
                a[(int)Mesh.ArrayType.TexUV2] = _ebene.ToArray();
                a[(int)Mesh.ArrayType.Custom0] = _stofffarbe.ToArray();
                format = (Mesh.ArrayFormat)((long)Mesh.ArrayCustomFormat.RgbaFloat << (int)Mesh.ArrayFormat.FormatCustom0Shift);
            }
            var m = new ArrayMesh();
            m.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, a, null, null, format);
            return new MeshInstance3D { Mesh = m, MaterialOverride = stapel ? Stapel(kleidung) : stoff, Skin = haut, Skeleton = new NodePath(".."), CastShadow = Klein ? GeometryInstance3D.ShadowCastingSetting.Off : GeometryInstance3D.ShadowCastingSetting.On };
        }

        private ShaderMaterial Stapel(Shader kleidung)
        {
            var bilder = _bilder.Select(b => b.GetImage()).ToList();
            // ein Stapel braucht ueberall dasselbe Format; verschieden gepackte Bilder werden entpackt
            if (bilder.Any(b => b.GetFormat() != bilder[0].GetFormat() || b.HasMipmaps() != bilder[0].HasMipmaps()))
            {
                foreach (var b in bilder)
                {
                    if (b.IsCompressed()) { b.Decompress(); }
                    b.Convert(Image.Format.Rgba8);
                    if (!b.HasMipmaps()) { b.GenerateMipmaps(); }
                }
            }
            var stapelbild = new Texture2DArray();
            if (stapelbild.CreateFromImages([.. bilder]) != Error.Ok) { throw new InvalidOperationException("Kleidungsbilder lassen sich nicht stapeln"); }
            var s = new ShaderMaterial { Shader = kleidung };
            s.SetShaderParameter("bilder", stapelbild);
            return s;
        }
    }
}
