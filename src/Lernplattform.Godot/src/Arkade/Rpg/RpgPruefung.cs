using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using Lernplattform.GodotTeil.Arkade.Rpg;

namespace Lernplattform.GodotSpiel.Arkade.Rpg;

/// <summary>
/// Nur zum Pruefen (Angabe <c>--rpg-messen</c>): sitzt der Buegel in der Faust, stehen Figuren ineinander, sieht man irgendwo aus dem Raum
/// hinaus? Gemessen wird an den Knochen, so wie sie im Bild stehen, in jedem Bild einer ganzen Runde.
/// </summary>
public sealed class RpgPruefung
{
    private readonly Dictionary<string, (float Tief, string Wo, int Bilder)> _paare = [];
    private readonly Dictionary<RpgFigur, Vector2> _vorher = [];
    private readonly List<float> _versatz = [], _ruck = [];
    private int _bilder, _bilderInnen;

    private readonly SortedDictionary<string, (float Tief, int Innen, int Bilder)> _laterne = new(StringComparer.Ordinal);

    /// <summary>Wie tief steckt der Koerper in der Laterne (Meter)?</summary>
    public void Laterne(string tun, float tief)
    {
        var d = _laterne.GetValueOrDefault(tun);
        _laterne[tun] = (MathF.Max(d.Tief, tief), d.Innen + (tief > 0.002f ? 1 : 0), d.Bilder + 1);
    }

    /// <summary>Tiefste Durchdringung zweier Figuren in diesem Bild (Meter, 0 = keine).</summary>
    public void Figuren(IReadOnlyList<RpgFigur> alle, float zeit)
    {
        _bilder++;
        var innen = false;
        var teile = alle.Select(f => f.Koerperlage()).ToList();
        for (var i = 0; i < alle.Count; i++)
        {
            Ausladen(alle[i], teile[i]);
            var v = alle[i].Versatz;
            _versatz.Add(v.Length());
            if (_vorher.TryGetValue(alle[i], out var alt)) { _ruck.Add(v.DistanceTo(alt)); }
            _vorher[alle[i]] = v;
        }
        for (var i = 0; i < alle.Count; i++)
        {
            for (var j = i + 1; j < alle.Count; j++)
            {
                if (alle[i].Position.DistanceSquaredTo(alle[j].Position) > 9f) { continue; }
                var (tief, wo) = (0f, "");
                foreach (var a in teile[i])
                {
                    foreach (var b in teile[j])
                    {
                        var p = Geometry3D.GetClosestPointsBetweenSegments(a.Von, a.Bis, b.Von, b.Bis);
                        var t = a.Dicke + b.Dicke - p[0].DistanceTo(p[1]);
                        if (t > tief) { (tief, wo) = (t, $"{a.Name} in {b.Name}"); }
                    }
                }
                if (tief < 0.01f) { continue; }
                innen = true;
                string[] n = [alle[i].Kurz, alle[j].Kurz];
                Array.Sort(n, StringComparer.Ordinal);
                var schluessel = string.Join(" / ", n);
                var da = _paare.GetValueOrDefault(schluessel);
                _paare[schluessel] = tief > da.Tief ? (tief, string.Create(CultureInfo.InvariantCulture, $"{wo} bei {zeit:0.0} s"), da.Bilder + 1) : (da.Tief, da.Wo, da.Bilder + 1);
            }
        }
        if (innen) { _bilderInnen++; }
    }

    private readonly SortedDictionary<string, (float[] Weit, int Bilder)> _weit = new(StringComparer.Ordinal);

    /// <summary>Wie weit reicht eine Figur um ihren Standpunkt, in acht Richtungen ab vorn (0, 45, … Grad): so viel Platz braucht sie fuer sich.</summary>
    private void Ausladen(RpgFigur f, List<(string Name, Vector3 Von, Vector3 Bis, float Dicke)> teile)
    {
        var name = f.Kurz + " " + f.Taetigkeit;
        var (weit, bilder) = _weit.TryGetValue(name, out var d) ? d : (new float[8], 0);
        var her = f.GlobalTransform.AffineInverse();
        foreach (var t in teile)
        {
            foreach (var p in new[] { her * t.Von, her * t.Bis })
            {
                for (var i = 0; i < 8; i++) { weit[i] = MathF.Max(weit[i], (p.X * MathF.Sin(i * MathF.PI / 4)) + (p.Z * MathF.Cos(i * MathF.PI / 4)) + t.Dicke); }
            }
        }
        _weit[name] = (weit, bilder + 1);
    }

    private readonly Dictionary<string, (float NahAuf, float WeitAuf, float Um, float Finger, float Schief, int Bilder)> _griff = [];

    public void Griff(string tun, (float Handflaeche, float Umschlossen, float Finger, float Schief) m)
    {
        var d = _griff.TryGetValue(tun, out var x) ? x : (9f, -9f, 999f, 0f, 0f, 0);
        _griff[tun] = (MathF.Min(d.Item1, m.Handflaeche), MathF.Max(d.Item2, m.Handflaeche), MathF.Min(d.Item3, m.Umschlossen), MathF.Max(d.Item4, m.Finger), MathF.Max(d.Item5, m.Schief), d.Item6 + 1);
    }

    private int _leerHoechstens, _leerBilder;
    private string _leerWo = "";

    /// <summary>Bildpunkte, an denen nichts gezeichnet ist (der Hintergrund ist beim Messen reines Magenta).</summary>
    public void Leere(Image bild, float zeit)
    {
        bild.Convert(Image.Format.Rgb8);
        var d = bild.GetData();
        var n = 0;
        for (var i = 0; i + 2 < d.Length; i += 3) { if (d[i] > 150 && d[i + 2] > 150 && d[i + 1] < 40) { n++; } }
        if (n > 0) { _leerBilder++; }
        if (n > _leerHoechstens) { (_leerHoechstens, _leerWo) = (n, string.Create(CultureInfo.InvariantCulture, $"bei {zeit:0.0} s")); }
    }

    public IEnumerable<string> Bericht()
    {
        FormattableString F(FormattableString s) => s;
        string Z(FormattableString s) => s.ToString(CultureInfo.InvariantCulture);
        foreach (var (tun, g) in _griff.OrderBy(x => x.Key, StringComparer.Ordinal))
        {
            yield return Z(F($"Griff {tun}: Stange vor der Handflaeche {g.NahAuf * 1000:0} bis {g.WeitAuf * 1000:0} mm, Finger reichen mindestens {g.Um:0} Grad herum, weitester Finger {g.Finger * 1000:0} mm, schief hoechstens {g.Schief:0} Grad, {g.Bilder} Bilder"));
        }
        foreach (var (tun, l) in _laterne) { yield return Z(F($"Laterne {tun}: steckt in {l.Innen} von {l.Bilder} Bildern im Koerper, hoechstens {l.Tief * 1000:0} mm")); }
        foreach (var (wer, w) in _weit) { yield return $"Platz {wer}: {string.Join(' ', w.Weit.Select(x => (x * 100).ToString("0", CultureInfo.InvariantCulture)))} cm, {w.Bilder} Bilder"; }
        static float Anteil(List<float> l, float a) { l.Sort(); return l.Count == 0 ? 0 : l[(int)((l.Count - 1) * a)] * 100; }
        yield return Z(F($"Auseinanderruecken im Bild: Mitte {Anteil(_versatz, 0.5f):0.0}, 99 von 100 unter {Anteil(_versatz, 0.99f):0.0}, hoechstens {Anteil(_versatz, 1f):0.0} cm; Aenderung je Bild 99 von 100 unter {Anteil(_ruck, 0.99f):0.0}, hoechstens {Anteil(_ruck, 1f):0.0} cm"));
        yield return Z(F($"Figuren ineinander: {_bilderInnen} von {_bilder} Bildern"));
        foreach (var (paar, p) in _paare.OrderByDescending(x => x.Value.Tief)) { yield return Z(F($"  {paar}: hoechstens {p.Tief * 100:0.0} cm ({p.Wo}), {p.Bilder} Bilder")); }
        yield return Z(F($"Blick ins Leere: hoechstens {_leerHoechstens} Bildpunkte {_leerWo}, in {_leerBilder} von {_bilder} Bildern"));
    }
}
