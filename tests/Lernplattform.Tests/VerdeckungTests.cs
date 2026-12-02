using System.Numerics;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Stadtbau;
using Xunit;

namespace Lernplattform.Tests;

/// <summary>
/// Welle Grafik G3a (A 1.46.0 / S 0.75.0, Weisung P12-578, Kurzplan P12-350): Verdeckung. Geprueft wird Nicos Ziel, dass das Bild
/// gleich bleibt: der innere Kasten jedes Hauses von Stadt 1 ist von aussen (aus jeder erlaubten Augenstelle) ganz von Waenden und
/// Dach umschlossen (Gegenprobe: der Kasten um das ganze Haus ist es nicht), das Tiefenbild laesst nur sicher Verdecktes weg, mit
/// Verdeckung wird nie mehr gezeichnet oder aufgerufen, ohne Tiefenbild ist alles wie vorher, und der Notschalter wirkt.
/// Den echten Bildvergleich mit und ohne Verdeckung macht der Start-Test (<c>AutoMessung.VerdeckungPruefenAsync</c>).
/// </summary>
public sealed class VerdeckungTests
{
    private static readonly Lazy<(StadtSzene Szene, StadtSzene.Fertig Fertig)> Stadt1 = new(() =>
    {
        var f = AktiveFassung.Laden(p => File.Exists(Path.Combine(Pfade.Wurzel, p)) ? File.ReadAllBytes(Path.Combine(Pfade.Wurzel, p)) : null);
        var inhalt = f.MitKarte(SpielInhaltTests.Inhalt);
        var spiel = new StadtSpiel(f.StadtFuer(inhalt), SpielQuestTests.AllesErledigt(inhalt), SpielGrafikTests.Bibliothek.Value, SpielInnenraumTests.Innenraeume.Value);
        return (spiel.Szene, spiel.Szene.Vorbereiten());
    });

    private static Matrix4x4 SichtProj(float x, float z, float abstand, float drehung, out Vector3 auge, float neigung = 52f)
    {
        var k = new Kamera(x, z, abstand) { Drehung = drehung, Neigung = neigung };
        auge = k.Auge;
        return k.Sicht * k.Projektion(1600, 900);
    }

    [Theory]
    [InlineData("aus", true)]
    [InlineData("AUS", true)]
    [InlineData(" aus ", true)]
    [InlineData("0", true)]
    [InlineData(null, false)]
    [InlineData("", false)]
    [InlineData("an", false)]
    [InlineData("1", false)]
    public void Notschalter(string? wert, bool ohne)
    {
        var grund = Verdeckung.Aus(wert);
        Assert.Equal(ohne, grund is not null);
        if (ohne)
        {
            Assert.StartsWith("Notschalter LERNPLATTFORM_3D_VERDECKUNG=", grund, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void Notschalter_AuslieferzustandAn_GegenprobeJeAblauf()
    {
        // Auslieferzustand: an (CI setzt den Notschalter nicht)
        Assert.Null(Verdeckung.AusGrund);
        Assert.True(Verdeckung.An);
        Verdeckung.AusFuerTests = true;
        try
        {
            Assert.False(Verdeckung.An);
        }
        finally
        {
            Verdeckung.AusFuerTests = false;
        }
        Assert.True(Verdeckung.An);
    }

    /// <summary>Trifft die Strecke a→b ein Dreieck des Netzes (echt zwischen den Enden)?</summary>
    private static bool Trifft(Netz n, Vector3 a, Vector3 b)
    {
        var d = b - a;
        var idx = n.Indizes;
        for (var i = 0; i + 2 < idx.Count; i += 3)
        {
            var p0 = n.Ort((int)idx[i]);
            var e1 = n.Ort((int)idx[i + 1]) - p0;
            var e2 = n.Ort((int)idx[i + 2]) - p0;
            var h = Vector3.Cross(d, e2);
            var det = Vector3.Dot(e1, h);
            if (MathF.Abs(det) < 1e-12f)
            {
                continue;
            }
            var f = 1f / det;
            var s = a - p0;
            var u = f * Vector3.Dot(s, h);
            if (u < 0f || u > 1f)
            {
                continue;
            }
            var q = Vector3.Cross(s, e1);
            var v = f * Vector3.Dot(d, q);
            if (v < 0f || u + v > 1f)
            {
                continue;
            }
            var t = f * Vector3.Dot(e2, q);
            if (t > 1e-5f && t < 1f - 1e-5f)
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>Punkte auf einem Kasten: 8 Ecken, 6 Flaechenmitten, Mitte.</summary>
    private static IEnumerable<Vector3> Punkte(Vector3 min, Vector3 max)
    {
        var m = (min + max) / 2f;
        for (var i = 0; i < 8; i++)
        {
            yield return new Vector3((i & 1) == 0 ? min.X : max.X, (i & 2) == 0 ? min.Y : max.Y, (i & 4) == 0 ? min.Z : max.Z);
        }
        yield return m with { X = min.X };
        yield return m with { X = max.X };
        yield return m with { Y = min.Y };
        yield return m with { Y = max.Y };
        yield return m with { Z = min.Z };
        yield return m with { Z = max.Z };
        yield return m;
    }

    /// <summary>
    /// Augenstellen wie im Spiel erlaubt: ausserhalb des Grundrisses (0,5 neben dem Kasten um das Haus, 8 Richtungen) und nicht
    /// unter dem Boden des inneren Kastens (knapp darueber, halbe Hoehe, ueber dem Dach).
    /// </summary>
    private static IEnumerable<Vector3> Augen(Huelle h, (Vector3 Min, Vector3 Max) innen)
    {
        var m = (h.Min + h.Max) / 2f;
        var r = ((h.Max - h.Min) / 2f) + new Vector3(0.5f);
        foreach (var y in new[] { innen.Min.Y + 0.01f, (innen.Min.Y + innen.Max.Y) / 2f, h.Max.Y + 1f })
        {
            for (var i = 0; i < 8; i++)
            {
                var w = i * MathF.PI / 4f;
                var (sx, sz) = (MathF.Cos(w), MathF.Sin(w));
                var f = 1f / MathF.Max(MathF.Abs(sx), MathF.Abs(sz));
                yield return new Vector3(m.X + (sx * f * r.X), y, m.Z + (sz * f * r.Z));
            }
        }
    }

    [Fact]
    public void Huelle_InnenRundumGeschlossen_GegenprobeGanzerKasten()
    {
        var (szene, f) = Stadt1.Value;
        int mitInnen = 0, strecken = 0, offen = 0, gegenOffen = 0;
        var erste = "";
        foreach (var haus in szene.Haeuser)
        {
            var netz = f.Haeuser[haus];
            var h = Huelle.Fuer(netz);
            if (h.InnenWarten() is not { } innen)
            {
                continue;
            }
            mitInnen++;
            // der innere Kasten liegt im Kasten um das Haus
            Assert.True(innen.Min.X >= h.Min.X && innen.Min.Y >= h.Min.Y && innen.Min.Z >= h.Min.Z, "innen ausserhalb: " + haus.Id);
            Assert.True(innen.Max.X <= h.Max.X && innen.Max.Y <= h.Max.Y && innen.Max.Z <= h.Max.Z, "innen ausserhalb: " + haus.Id);
            foreach (var auge in Augen(h, innen))
            {
                foreach (var p in Punkte(innen.Min, innen.Max))
                {
                    strecken++;
                    if (!Trifft(netz, auge, p))
                    {
                        offen++;
                        erste = erste.Length > 0 ? erste : haus.Id + " Auge " + auge + " Punkt " + p;
                    }
                }
            }
            // Gegenprobe: die Ecken des Kastens um das ganze Haus (etwas groesser) sieht man von aussen
            var g = new Vector3(0.05f);
            foreach (var auge in Augen(h, innen))
            {
                foreach (var p in Punkte(h.Min - g, h.Max + g).Take(8))
                {
                    if (p.Y >= innen.Min.Y && !Trifft(netz, auge, p))
                    {
                        gegenOffen++;
                    }
                }
            }
        }
        Assert.True(mitInnen >= szene.Haeuser.Count / 2, "nur " + mitInnen + " von " + szene.Haeuser.Count + " Haeusern mit innerem Kasten");
        Assert.True(strecken > 0);
        Assert.True(offen == 0, offen + " von " + strecken + " Strecken erreichen den inneren Kasten ohne Wand, erste: " + erste);
        Assert.True(gegenOffen > 0, "Gegenprobe: der ganze Kasten waere ueberall verdeckt");
    }

    [Fact]
    public void Tiefenbild_NurSicherDahinter()
    {
        // Kamera bei z = +20 schaut auf den Ursprung; ein Verdecker (Wand) bei z = 0
        var sicht = Matrix4x4.CreateLookAt(new Vector3(0, 0, 20), Vector3.Zero, Vector3.UnitY);
        var proj = Matrix4x4.CreatePerspectiveFieldOfView(MathF.PI / 3f, 16f / 9f, 0.1f, 200f);
        var sp = sicht * proj;
        var auge = new Vector3(0, 0, 20);
        var t = new Tiefenbild();
        t.Beginnen(sp, auge);
        var wandMin = new Vector3(-4, -4, -0.5f);
        var wandMax = new Vector3(4, 4, 0.5f);
        t.VerdeckerDazu(wandMin, wandMax, (Vector3.Zero, 6f));
        t.Fertig();
        Assert.False(t.Leer);
        Assert.Equal(1, t.Verdecker);
        // klein und dahinter: verdeckt
        Assert.True(t.Verdeckt(new Vector3(-1, -1, -6), new Vector3(1, 1, -4)));
        // Gegenproben: davor, daneben, groesser als die Wand, gleich tief (innerhalb der Zugabe)
        Assert.False(t.Verdeckt(new Vector3(-1, -1, 4), new Vector3(1, 1, 6)));
        Assert.False(t.Verdeckt(new Vector3(20, -1, -6), new Vector3(22, 1, -4)));
        Assert.False(t.Verdeckt(new Vector3(-12, -12, -6), new Vector3(12, 12, -4)));
        Assert.False(t.Verdeckt(new Vector3(-1, -1, 0.45f), new Vector3(1, 1, 0.48f)));
        // leeres Bild verdeckt nichts
        t.Beginnen(sp, auge);
        t.Fertig();
        Assert.True(t.Leer);
        Assert.False(t.Verdeckt(new Vector3(-1, -1, -6), new Vector3(1, 1, -4)));
    }

    [Fact]
    public void Zaehlung_MitVerdeckungNieMehr_OhneTiefenbildWieVorher()
    {
        var (szene, f) = Stadt1.Value;
        var zaehlung = new StadtbauGrenzen.Draussen(szene, f);
        var stufen = new[] { Grafikstufen.Niedrig, Grafikstufen.Mittel, Grafikstufen.Hoch };
        var laeufe = new List<(int Start, int Anzahl)>();
        var laeufeMit = new List<(int Start, int Anzahl)>();
        var paket = szene.PaketNetzBauen(false);
        int blicke = 0, mitTiefe = 0;
        long gespart = 0;
        var ziel = new Tiefenbild();
        for (var x = 4f; x < 60f; x += 7f)
        {
            for (var z = 4f; z < 60f; z += 7f)
            {
                foreach (var ab in new[] { 6f, 10f })
                {
                    foreach (var dreh in new[] { 0f, 90f, 200f })
                    {
                        var sp = SichtProj(x, z, ab, dreh, out var auge, neigung: 35f);
                        blicke++;
                        var ohne = zaehlung.BildJe(sp, ab, stufen);
                        Assert.Equal(ohne, zaehlung.BildJe(sp, ab, stufen, tiefe: null));
                        var tiefe = zaehlung.Tiefe(sp, auge, ziel: ziel);
                        if (tiefe is null)
                        {
                            continue;
                        }
                        mitTiefe++;
                        var mit = zaehlung.BildJe(sp, ab, stufen, tiefe: tiefe);
                        // die Zaehlung ohne Sparen (Gegenprobe der Tests) kennt keine Verdeckung
                        Assert.Equal(zaehlung.BildJe(sp, ab, stufen, ohneSparen: true), zaehlung.BildJe(sp, ab, stufen, ohneSparen: true, tiefe: tiefe));
                        for (var i = 0; i < stufen.Length; i++)
                        {
                            Assert.True(mit[i].Dreiecke <= ohne[i].Dreiecke && mit[i].Aufrufe <= ohne[i].Aufrufe,
                                "mehr mit Verdeckung bei " + x + "/" + z + "/" + ab + "/" + dreh);
                            gespart += ohne[i].Dreiecke - mit[i].Dreiecke;
                        }
                        // Laeufe des Paket-Netzes: mit Verdeckung nur am Rand gekuerzt, nie mehr Aufrufe, jeder Lauf liegt in einem ohne
                        var kegel = new Sichtkegel(sp);
                        Netz.Laeufe(paket.Zellen, paket.Indizes.Count, kegel, false, laeufe);
                        var (_, weniger) = Netz.LaeufeVerdeckt(paket.Zellen, paket.Indizes.Count, kegel, false, tiefe, laeufeMit);
                        Assert.True(laeufeMit.Count <= laeufe.Count);
                        Assert.Equal(laeufe.Count - laeufeMit.Count, weniger);
                        foreach (var (s, a) in laeufeMit)
                        {
                            Assert.Contains(laeufe, l => l.Start <= s && s + a <= l.Start + l.Anzahl);
                        }
                    }
                }
            }
        }
        Assert.True(blicke > 100);
        Assert.True(mitTiefe > 0, "kein Blick mit Tiefenbild");
        Assert.True(gespart >= 0);
    }

    [Fact]
    public void Laeufe_OhneTiefenbildGleich()
    {
        var (szene, _) = Stadt1.Value;
        var paket = szene.PaketNetzBauen(false);
        var a = new List<(int Start, int Anzahl)>();
        var b = new List<(int Start, int Anzahl)>();
        foreach (var dreh in new[] { 0f, 120f, 240f })
        {
            var kegel = new Sichtkegel(SichtProj(20, 20, 8, dreh, out _));
            Netz.Laeufe(paket.Zellen, paket.Indizes.Count, kegel, false, a);
            var (d, n) = Netz.LaeufeVerdeckt(paket.Zellen, paket.Indizes.Count, kegel, false, null, b);
            Assert.Equal(a, b);
            Assert.Equal(0, d);
            Assert.Equal(0, n);
        }
    }

    [Fact]
    public void Instanzen_OhneTiefenbildGleich()
    {
        var (_, f) = Stadt1.Value;
        var saetze = f.Instanzen?.Saetze ?? [];
        Assert.NotEmpty(saetze);
        var kegel = new Sichtkegel(SichtProj(20, 20, 8, 45, out _));
        foreach (var s in saetze)
        {
            var z1 = new Matrix4x4[s.Lagen.Length];
            var z2 = new Matrix4x4[s.Lagen.Length];
            var n1 = s.ImBild(kegel, z1);
            var n2 = s.ImBild(kegel, z2, null, out var weg);
            Assert.Equal(n1, n2);
            Assert.Equal(0, weg);
            Assert.Equal(z1.Take(n1), z2.Take(n2));
        }
    }
}
