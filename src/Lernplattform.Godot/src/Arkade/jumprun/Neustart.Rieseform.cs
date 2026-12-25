using Godot;

namespace Lernplattform.GodotSpiel.Arkade.Jumprun;

/// <summary>
/// Weisung ARK-30 (Nico: „wenn man in der Naehe von seinem Bein schon ist, kriegt man schon ein Leben abgezogen“): <c>--rieseform</c> misst in jedem
/// zweiten Bild, in dem der Riesenkrabbler zu sehen ist, seinen sichtbaren Koerper. Jeder Punkt des Modells wird mit seinen Knochen bewegt (wie es die
/// Grafikkarte zeichnet) und in die Spielebene gelegt; je Hoehenstreifen von 25 cm bleibt der weiteste Punkt vorn und hinten. Dazu zaehlt die Probe die
/// Bilder, in denen die Regeln eine Beruehrung sehen, der Koerper die Figur aber nicht erreicht (zu frueh), und umgekehrt (zu spaet).
/// </summary>
public sealed partial class Neustart
{
    private bool _rieseform;
    private int _formBilder, _formRegel, _formKoerper, _formZuFrueh, _formZuSpaet;
    private readonly float[] _formVorn = new float[14], _formHinten = new float[14];
    private List<(MeshInstance3D Netz, Skeleton3D Gerippe, Vector3[] Punkte, int[] Knochen, float[] Gewichte, int JePunkt, int[] Dreiecke)>? _formNetze;
    private float _formLuecke = float.MaxValue, _formLueckeSumme;

    /// <summary>Fuesse der Figur ueber dem Boden des Riesen fuer die Kontakt-Messung (Laufen, kleiner, mittlerer, hoher Sprung).</summary>
    public static readonly float[] FormHoehen = [0, 0.5f, 1, 1.5f, 2];

    private readonly (float Min, float Max, float Summe, int Anzahl)[,] _formKontakt = new (float, float, float, int)[5, 2];
    private readonly List<float>[,] _formWerte = { { [], [] }, { [], [] }, { [], [] }, { [], [] }, { [], [] } };

    private bool _formenZeigen;
    private MeshInstance3D? _formAlt, _formNeu;

    /// <summary>
    /// <c>--formen</c> zeichnet vor den Riesenkrabbler, wo seine Regeln die Figur treffen: rot der alte Kasten (1,65 m zu jeder Seite, bis Oben), gruen
    /// der neue Umriss nach <see cref="Lauf.RieseKoerper"/>, beide in der Ebene der Figur. Die Figur wird getroffen, sobald ihr Rand (30 cm neben ihrer Mitte) die Flaeche erreicht.
    /// </summary>
    private void FormenZeigen()
    {
        var r = _lauf.Gegner.FindIndex(g => g.IstRiese);
        if (!_formenZeigen || r < 0)
        {
            return;
        }
        var g = _lauf.Gegner[r];
        if (_formAlt is null)
        {
            (_formAlt, _formNeu) = (Flaeche(new Color(1, 0.15f, 0.1f, 0.35f)), Flaeche(new Color(0.1f, 1, 0.3f, 0.45f)));
        }
        var hoch = g.Oben - g.Y;
        var alt = new ImmediateMesh();
        alt.SurfaceBegin(Mesh.PrimitiveType.Triangles);
        Rechteck(alt, -g.Halb, g.Halb, 0, hoch, 0);
        alt.SurfaceEnd();
        var neu = new ImmediateMesh();
        neu.SurfaceBegin(Mesh.PrimitiveType.Triangles);
        for (var i = 0; i < Lauf.RieseKoerper.Length; i++)
        {
            var (ab, bis) = (Lauf.RieseKoerper[i].Ab, i + 1 < Lauf.RieseKoerper.Length ? Lauf.RieseKoerper[i + 1].Ab : hoch);
            var (vorn, hinten) = (Lauf.RieseKoerper[i].Vorn * g.Richtung, -Lauf.RieseKoerper[i].Hinten * g.Richtung);
            Rechteck(neu, Math.Min(vorn, hinten), Math.Max(vorn, hinten), ab, bis, 0.01f);
        }
        neu.SurfaceEnd();
        (_formAlt.Mesh, _formNeu!.Mesh) = (alt, neu);
        _formAlt.Position = _formNeu.Position = new(g.X, g.Y, 0);
        _formAlt.Visible = _formNeu.Visible = !g.Aus;

        MeshInstance3D Flaeche(Color farbe)
        {
            var m = new MeshInstance3D { MaterialOverride = new StandardMaterial3D { AlbedoColor = farbe, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, NoDepthTest = true, CullMode = BaseMaterial3D.CullModeEnum.Disabled } };
            _welt.AddChild(m);
            return m;
        }

        static void Rechteck(ImmediateMesh m, float l, float r, float u, float o, float z)
        {
            foreach (var (x, y) in new[] { (l, u), (r, u), (r, o), (l, u), (r, o), (l, o) })
            {
                m.SurfaceAddVertex(new(x, y, z));
            }
        }
    }

    /// <summary>Hoehe eines Streifens der Messung.</summary>
    public const float FormStreifen = 0.25f;

    private void RieseformPruefen()
    {
        var r = _lauf.Gegner.FindIndex(g => g.IstRiese);
        if (!_rieseform || r < 0 || _lauf.Gegner[r].Aus || !_gegner[r].Knoten.Visible || Engine.GetProcessFrames() % 2 == 1)
        {
            return;
        }
        var (g, modell) = (_lauf.Gegner[r], _gegner[r].Knoten);
        _formNetze ??= [.. modell.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>().Where(m => m.Skin is not null).SelectMany(Teile)];
        _formBilder++;
        var (fl, fr, fu, fo) = (_lauf.X - Lauf.Halb, _lauf.X + Lauf.Halb, _lauf.Y, _lauf.Y + _lauf.Hoehe);
        var koerper = false;
        var luecke = float.MaxValue;
        var alle = new List<(Vector2, Vector2, Vector2)>();
        foreach (var (netz, gerippe, punkte, knochen, gewichte, je, dreiecke) in _formNetze)
        {
            var lagen = Enumerable.Range(0, netz.Skin.GetBindCount()).Select(b =>
            {
                var k = netz.Skin.GetBindBone(b) is var nr and >= 0 ? nr : gerippe.FindBone(netz.Skin.GetBindName(b));
                return gerippe.GlobalTransform * gerippe.GetBoneGlobalPose(k) * netz.Skin.GetBindPose(b);
            }).ToArray();
            var eben = new Vector2[punkte.Length];
            for (var p = 0; p < punkte.Length; p++)
            {
                var w = Vector3.Zero;
                for (var j = 0; j < je; j++)
                {
                    var gew = gewichte[(p * je) + j];
                    w += gew > 0 ? gew * (lagen[knochen[(p * je) + j]] * punkte[p]) : Vector3.Zero;
                }
                var (dx, dy) = ((w.X - g.X) * g.Richtung, w.Y - g.Y);
                var s = Math.Clamp((int)(dy / FormStreifen), 0, _formVorn.Length - 1);
                (_formVorn[s], _formHinten[s]) = (Math.Max(_formVorn[s], dx), Math.Max(_formHinten[s], -dx));
                eben[p] = new(w.X, w.Y);
                luecke = Math.Min(luecke, new Vector2(w.X - Math.Clamp(w.X, fl, fr), w.Y - Math.Clamp(w.Y, fu, fo)).Length());
            }
            for (var d = 0; d + 2 < dreiecke.Length; d += 3)
            {
                alle.Add((eben[dreiecke[d]], eben[dreiecke[d + 1]], eben[dreiecke[d + 2]]));
            }
        }
        koerper = alle.Any(t => Ueberlappt(t.Item1, t.Item2, t.Item3, fl, fr, fu, fo));
        // Wo beruehrt der Koerper eine Figur, die in dieser Hoehe (Fuesse ueber seinem Boden) von vorn oder hinten heranlaeuft? Abstand der Mitten.
        for (var h = 0; h < FormHoehen.Length; h++)
        {
            for (var seite = 0; seite < 2; seite++)
            {
                var richtung = (seite == 0 ? 1 : -1) * g.Richtung;
                var (u, o) = (g.Y + FormHoehen[h], g.Y + FormHoehen[h] + Lauf.Groesse);
                var nah = alle.Where(t => Math.Max(t.Item1.Y, Math.Max(t.Item2.Y, t.Item3.Y)) >= u && Math.Min(t.Item1.Y, Math.Min(t.Item2.Y, t.Item3.Y)) <= o).ToList();
                var d = 3.5f;
                while (d > 0 && !nah.Any(t => Ueberlappt(t.Item1, t.Item2, t.Item3, g.X + (richtung * d) - Lauf.Halb, g.X + (richtung * d) + Lauf.Halb, u, o)))
                {
                    d -= 0.02f;
                }
                var feld = _formKontakt[h, seite];
                (feld.Min, feld.Max, feld.Summe, feld.Anzahl) = (Math.Min(feld.Min, d), Math.Max(feld.Max, d), feld.Summe + d, feld.Anzahl + 1);
                _formKontakt[h, seite] = feld;
                _formWerte[h, seite].Add(d);
            }
        }
        var regel = _lauf.BeruehrtFuerProbe(g);
        (_formRegel, _formKoerper) = (_formRegel + (regel ? 1 : 0), _formKoerper + (koerper ? 1 : 0));
        _formZuFrueh += regel && !koerper ? 1 : 0;
        if (regel && !koerper)
        {
            (_formLuecke, _formLueckeSumme) = (Math.Min(_formLuecke, luecke), _formLueckeSumme + luecke);
            GD.Print($"RIESEFORM zu frueh: Figur x {_lauf.X:0.00} y {_lauf.Y:0.00}, Riese x {g.X:0.00} tut {g.Tut}, naechster Punkt des Koerpers {luecke * 100:0} cm entfernt");
        }
        _formZuSpaet += koerper && !regel ? 1 : 0;
    }

    /// <summary>Schneidet ein Dreieck der Ebene das Rechteck der Figur? Trennende Achse: die beiden Achsen des Rechtecks und die drei Kanten.</summary>
    private static bool Ueberlappt(Vector2 a, Vector2 b, Vector2 c, float l, float r, float u, float o)
    {
        if (Math.Max(a.X, Math.Max(b.X, c.X)) < l || Math.Min(a.X, Math.Min(b.X, c.X)) > r || Math.Max(a.Y, Math.Max(b.Y, c.Y)) < u || Math.Min(a.Y, Math.Min(b.Y, c.Y)) > o)
        {
            return false;
        }
        Vector2[] ecken = [new(l, u), new(r, u), new(r, o), new(l, o)];
        foreach (var (p, q, gegen) in new[] { (a, b, c), (b, c, a), (c, a, b) })
        {
            var n = new Vector2(q.Y - p.Y, p.X - q.X);
            var seite = Math.Sign(n.Dot(gegen - p));
            if (seite != 0 && ecken.All(e => Math.Sign(n.Dot(e - p)) == -seite))
            {
                return false;
            }
        }
        return true;
    }

    private static IEnumerable<(MeshInstance3D, Skeleton3D, Vector3[], int[], float[], int, int[])> Teile(MeshInstance3D m)
    {
        var gerippe = m.GetNode<Skeleton3D>(m.Skeleton);
        for (var s = 0; s < m.Mesh.GetSurfaceCount(); s++)
        {
            var a = m.Mesh.SurfaceGetArrays(s);
            var punkte = a[(int)Mesh.ArrayType.Vertex].AsVector3Array();
            var knochen = a[(int)Mesh.ArrayType.Bones].AsInt32Array();
            yield return (m, gerippe, punkte, knochen, a[(int)Mesh.ArrayType.Weights].AsFloat32Array(), knochen.Length / punkte.Length, a[(int)Mesh.ArrayType.Index].AsInt32Array());
        }
    }

    private void RieseformEnde()
    {
        if (!_rieseform)
        {
            return;
        }
        GD.Print($"RIESEFORM {_formBilder} Bilder gemessen; Regel beruehrt in {_formRegel}, Koerper in {_formKoerper}; zu frueh (Regel ohne Koerper) {_formZuFrueh}, zu spaet (Koerper ohne Regel) {_formZuSpaet}; Luecke bei zu frueh: kleinste {(_formZuFrueh > 0 ? _formLuecke * 100 : 0):0} cm, im Mittel {(_formZuFrueh > 0 ? _formLueckeSumme / _formZuFrueh * 100 : 0):0} cm");
        for (var h = 0; h < FormHoehen.Length; h++)
        {
            for (var seite = 0; seite < 2; seite++)
            {
                var (k, w) = (_formKontakt[h, seite], _formWerte[h, seite].Order().ToList());
                var regel = Enumerable.Range(0, 400).Select(i => 3.5f - (i * 0.01f)).FirstOrDefault(d => _lauf.BeruehrtFuerProbe(_lauf.Gegner.First(g => g.IstRiese), d * ((seite == 0 ? 1 : -1) * _lauf.Gegner.First(g => g.IstRiese).Richtung), FormHoehen[h]));
                GD.Print($"RIESEFORM Kontakt {(seite == 0 ? "vorn " : "hinten")} Fuesse {FormHoehen[h]:0.0} m hoch: Koerper beruehrt ab Mittenabstand kleinster {k.Min:0.00} / Median {w[w.Count / 2]:0.00} / 90 % {w[w.Count * 9 / 10]:0.00} / groesster {k.Max:0.00} m; Regel ab {regel:0.00} m");
            }
        }
        for (var s = 0; s < _formVorn.Length; s++)
        {
            GD.Print($"RIESEFORM Streifen {s * FormStreifen:0.00}-{(s + 1) * FormStreifen:0.00} m: vorn {_formVorn[s]:0.00} m, hinten {_formHinten[s]:0.00} m");
        }
    }
}
