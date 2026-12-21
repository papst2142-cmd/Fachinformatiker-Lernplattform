using System.Numerics;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Stadtbau;
using Stadtbau.Core;
using Xunit;

namespace Stadtbau.Tests;

/// <summary>
/// S 0.83.0 (Weisung P12-1010, Bilder Entwerfen3D): N1 der weisse Umriss gilt nur dem gewaehlten Teil, nicht dem ganzen Gebaeude
/// (im Bild bestand das Gebaeude nur aus der Tuer, darum war beides gleich); N2 die Luecke unter der Tuer ist die 10 cm tiefe
/// Tuer-Laibung des CC0-Modells „building-door“ ohne Boden (die Tuer selbst steht auf dem Boden, sie schwebt nicht). Das Spiel zeigt
/// ein Gebaeude aus dem Editor mit demselben zusammengesetzten Netz (<see cref="Bauteile.Zusammensetzen"/>, als Modell in der Stadt
/// gespeichert), also ebenso. Je Pruefung eine Gegenprobe.
/// </summary>
public class EntwurfUmrissSchwelleTests
{
    private const string Tuer = Bauteile.Praefix + "building-door";
    private const float Breite = 800, Hoehe = 600;

    private sealed class Bild : IEntwurfBild
    {
        public Kamera? Kamera { get; } = new(EntwurfAnsicht3D.Groesse / 2f, EntwurfAnsicht3D.Groesse / 2f, 14);
        public float Breite => EntwurfUmrissSchwelleTests.Breite;
        public float Hoehe => EntwurfUmrissSchwelleTests.Hoehe;
        public IReadOnlyList<StadtbauFund> Funde => [];
        public void AnfordernBild()
        {
        }
        public void NeuZeichnen()
        {
        }
        public void Melden(string text)
        {
        }
    }

    private static (float X0, float Y0, float X1, float Y1) Rechteck(IEnumerable<(float X, float Y)> p)
    {
        var l = p.ToList();
        return (l.Min(q => q.X), l.Min(q => q.Y), l.Max(q => q.X), l.Max(q => q.Y));
    }

    private static (float X, float Y) Mitte(Kamera k, Bauteile.Teil t)
    {
        var (min, max) = EntwurfAnsicht3D.Kasten(t);
        var b = k.Bildpunkt((min + max) / 2, Breite, Hoehe);
        Assert.NotNull(b);
        return b.Value;
    }

    private static bool Drin((float X0, float Y0, float X1, float Y1) r, (float X, float Y) p) => p.X >= r.X0 && p.X <= r.X1 && p.Y >= r.Y0 && p.Y <= r.Y1;

    [Fact]
    public void Umriss_NurDasGewaehlteTeil_NichtDasGanzeGebaeude()
    {
        var _ = Daten.Spiel;
        var bild = new Bild();
        var d = new EntwurfDreiAblauf(new EntwurfAblauf(new Entwurf()), bild);
        d.Ablauf.TeilSetzen(Tuer);
        Assert.True(d.Ablauf.SetzenAn(3, 3) >= 0);
        d.Ablauf.TeilSetzen(Bauteile.Praefix + "building-window-wide");
        Assert.True(d.Ablauf.SetzenAn(4, 3) >= 0);
        d.Ablauf.TeilSetzen(null);
        var teile = d.Ablauf.Entwurf.Teile;
        Assert.Equal(2, teile.Count);
        var k = bild.Kamera!;
        foreach (var (wahl, ander) in new[] { (0, 1), (1, 0) })
        {
            d.Ablauf.Waehlen(wahl);
            var kanten = d.AuswahlKanten();
            Assert.Equal(12, kanten.Count);
            var umriss = Rechteck(kanten.SelectMany(x => new[] { ((float)x.A.X, (float)x.A.Y), ((float)x.B.X, (float)x.B.Y) }));
            Assert.True(Drin(umriss, Mitte(k, teile[wahl])), $"Mitte des gewaehlten Teils {wahl} nicht im Umriss");
            Assert.False(Drin(umriss, Mitte(k, teile[ander])), $"Umriss von Teil {wahl} umrahmt auch Teil {ander} (ganzes Gebaeude)");
        }
        // Gegenprobe: ein Rechteck um das ganze Gebaeude (beide Kaesten) enthaelt beide Mitten, die Pruefung oben erkennt es also
        var ganz = Rechteck(teile.SelectMany(t =>
        {
            var (min, max) = EntwurfAnsicht3D.Kasten(t);
            return Enumerable.Range(0, 8).Select(i => k.Bildpunkt(new Vector3((i & 1) == 0 ? min.X : max.X, (i & 2) == 0 ? min.Y : max.Y,
                (i & 4) == 0 ? min.Z : max.Z), Breite, Hoehe)!.Value);
        }));
        Assert.True(Drin(ganz, Mitte(k, teile[0])) && Drin(ganz, Mitte(k, teile[1])));
    }

    /// <summary>Liegt ein waagrechtes Dreieck auf Hoehe <paramref name="y"/> unter dem Punkt (x, z)?</summary>
    private static bool BodenUnter(GrafikModell m, float x, float z, float y)
    {
        var e = m.Ecken;
        for (var t = 0; t < e.Length / 9; t++)
        {
            var a = new Vector3(e[t * 9], e[(t * 9) + 1], e[(t * 9) + 2]);
            var b = new Vector3(e[(t * 9) + 3], e[(t * 9) + 4], e[(t * 9) + 5]);
            var c = new Vector3(e[(t * 9) + 6], e[(t * 9) + 7], e[(t * 9) + 8]);
            if (MathF.Abs(a.Y - y) > 0.01f || MathF.Abs(b.Y - y) > 0.01f || MathF.Abs(c.Y - y) > 0.01f)
            {
                continue;
            }
            static float S(Vector3 p, Vector3 q, float x, float z) => ((q.X - p.X) * (z - p.Z)) - ((q.Z - p.Z) * (x - p.X));
            float s1 = S(a, b, x, z), s2 = S(b, c, x, z), s3 = S(c, a, x, z);
            if ((s1 >= 0 && s2 >= 0 && s3 >= 0) || (s1 <= 0 && s2 <= 0 && s3 <= 0))
            {
                return true;
            }
        }
        return false;
    }

    [Fact]
    public void TuerLuecke_IstDieLaibungOhneBoden_TuerSchwebtNicht_ImZusammengesetztenNetz()
    {
        var _ = Daten.Spiel;
        var m = Katalog.Bauteil(Tuer) ?? throw new InvalidOperationException("Modell fehlt: " + Tuer);
        // Tuerblatt (Glas, blau) des Modells: reicht bis zum Boden (y = 0), 10 cm hinter der Fassade (z 0,4 statt 0,5)
        var glas = Enumerable.Range(0, m.Farben.Length / 3).Where(t => m.Farben[(t * 3) + 2] > 200 && m.Farben[t * 3] < 170).ToList();
        Assert.NotEmpty(glas);
        Assert.Equal(0f, glas.SelectMany(t => new[] { m.Ecken[(t * 9) + 1], m.Ecken[(t * 9) + 4], m.Ecken[(t * 9) + 7] }).Min(), 3);
        Assert.Equal(0.4f, glas.SelectMany(t => new[] { m.Ecken[(t * 9) + 2], m.Ecken[(t * 9) + 5], m.Ecken[(t * 9) + 8] }).Max(), 3);

        // im zusammengesetzten Gebaeude (dasselbe Netz zeigt das Spiel): in der Laibung vor der Tuer kein Boden, im Raum dahinter Boden
        var teil = new Bauteile.Teil(Tuer, 0, 0, 0, 0);
        var lage = Bauteile.Lage(teil, m);
        var haus = Bauteile.Zusammensetzen("bau:test", [teil], Katalog.Bauteil);
        var laibung = Vector3.Transform(new Vector3(0, 0, 0.45f), lage);
        var raum = Vector3.Transform(new Vector3(0, 0, 0.2f), lage);
        Assert.False(BodenUnter(haus, laibung.X, laibung.Z, laibung.Y), "Laibung vor der Tuer hat jetzt einen Boden (Luecke behoben?)");
        // Gegenprobe: die Suche findet den Boden des Raums hinter der Tuer
        Assert.True(BodenUnter(haus, raum.X, raum.Z, raum.Y), "Boden im Raum nicht gefunden (Suche kaputt)");
    }
}
