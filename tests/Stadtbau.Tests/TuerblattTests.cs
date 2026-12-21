using System.Numerics;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Stadtbau;
using Stadtbau.Core;

namespace Stadtbau.Tests;

/// <summary>
/// Sammelliste 267 (Weisung P12-129/P12-140, Nico: die Tuer an den Tuer-Teilen des Gebaeude-Editors sieht seit Fund 262 aus
/// wie ein Fenster). Jetzt wird die eigene Glastuer zum dunklen Tuerblatt mit Klinke; sie bleibt in ihrer Ebene (Regel 262
/// unveraendert gruen), die Klinke steht in der Laibung (nicht vor der Fassade). Gegenprobe: Verhalten von A 0.55.0
/// (<see cref="StadtTueren.TuerblattAltFuerTests"/>) = Glas, keine Klinke.
/// </summary>
public partial class TuerBuendigTests
{
    private static List<Teil> Klinken(StadtSzene sz, StadtTuer t) =>
        [.. sz.Teile.Where(k => k.Farbe == StadtTueren.Klinke && Vector2.Distance(new Vector2((k.X1 + k.X2) / 2, (k.Z1 + k.Z2) / 2), t.Mitte) <= 0.5f)];

    [Theory]
    [MemberData(nameof(TuerTeile))]
    public void EditorTuerteil_Tuerblatt_UndKlinke_InDerLaibung_GegenprobeGlas(string tuer)
    {
        var p = Gesetzt("Haus " + tuer, Haus(tuer));
        if (Bauteile.MitTuerblatt(Bauteile.Praefix + tuer))
        {
            // Weisung P12-1030 Punkt 2: diese Teile haben jetzt das CC0-Tuerblatt mit Klinke (eigener Test unten); die Regel
            // „Glas wird dunkel, Klinke in der Laibung“ gilt dort wie bis S 0.83.0 nur noch in der Gegenprobe ohne Tuerblatt
            Bauteile.TuerblattTeilAltFuerTests = true;
        }
        try
        {
            GlasZuTuerblatt(p, tuer);
        }
        finally
        {
            Bauteile.TuerblattTeilAltFuerTests = false;
        }
    }

    private static void GlasZuTuerblatt(Projekt p, string tuer)
    {
        var sz = Szene(p);
        var t = Assert.Single(sz.Tueren);
        Assert.True(t.Modell);
        var haus = Assert.Single(sz.Haeuser, h => h.Id.StartsWith(Bauteile.ModellPraefix, StringComparison.Ordinal));
        var eigene = Assert.Single(StadtTueren.ModellTueren(sz.Stuecke, haus.StueckeVon, haus.StueckeBis, sz.ModellAn, t.Mitte, t.Aussen, weite: 0.1f, glas: true),
            g => g.A1 <= 0.001f && g.A2 >= -0.001f);
        var gm = sz.ModellAn(eigene.Stueck)!;
        foreach (var d in eigene.Dreiecke)
        {
            var f = new Vector3(gm.Farben[d * 3], gm.Farben[(d * 3) + 1], gm.Farben[(d * 3) + 2]) / 255f;
            Assert.True(StadtTueren.IstTuerblatt(f), $"{tuer}: Dreieck {d} ist noch Glas");
        }
        var klinke = Assert.Single(Klinken(sz, t));
        // Klinke auf dem Tuerblatt (quer innerhalb, unter der Oberkante) und hinter der Fassade (Laibung 0,1 tief)
        var quer = new Vector2(-t.Aussen.Y, t.Aussen.X);
        var ecken = new[] { new Vector2(klinke.X1, klinke.Z1), new Vector2(klinke.X2, klinke.Z2) };
        foreach (var e in ecken)
        {
            var r = e - t.Mitte;
            var q = Vector2.Dot(r, quer);
            Assert.InRange(q, eigene.A1, eigene.A2);
            Assert.True(Vector2.Dot(r, t.Aussen) <= StadtTueren.KlinkeVor + 0.001f, $"{tuer}: Klinke steht vor der Laibung");
        }
        Assert.InRange(klinke.Y2, 0.05f, eigene.Oben);
        Assert.DoesNotContain(p.PruefenAussen(), f => f.Rot);
        StadtTueren.TuerblattAltFuerTests = true;
        try
        {
            var alt = Szene(p);
            var ta = Assert.Single(alt.Tueren);
            Assert.Empty(Klinken(alt, ta));
            var ga = alt.ModellAn(eigene.Stueck)!;
            Assert.All(eigene.Dreiecke, d => Assert.True(StadtTueren.IstGlas(new Vector3(ga.Farben[d * 3], ga.Farben[(d * 3) + 1], ga.Farben[(d * 3) + 2]) / 255f)));
        }
        finally
        {
            StadtTueren.TuerblattAltFuerTests = false;
        }
    }

    /// <summary>Die vorderste Tuer des Gebaeudes an der Tuer <paramref name="t"/> (Glas oder Tuerblatt, quer ueber der Mitte).</summary>
    private static List<StadtTueren.ModellTuer> TuerFlaechen(StadtSzene sz, StadtTuer t)
    {
        var haus = Assert.Single(sz.Haeuser, h => h.Id.StartsWith(Bauteile.ModellPraefix, StringComparison.Ordinal));
        return [.. StadtTueren.ModellTueren(sz.Stuecke, haus.StueckeVon, haus.StueckeBis, sz.ModellAn, t.Mitte, t.Aussen, weite: 0.1f, glas: true)
            .Where(g => g.A1 <= 0.001f && g.A2 >= -0.001f).OrderBy(g => g.Tiefe)];
    }

    /// <summary>Dreiecke der Klinke im Modell des Hauses (Messing) bis 0,5 um die Tuer: Mitte (quer, Hoehe, vor der Tuer).</summary>
    private static List<Vector3> ModellKlinken(StadtSzene sz, StadtTuer t)
    {
        var quer = new Vector2(-t.Aussen.Y, t.Aussen.X);
        var aus = new List<Vector3>();
        var haus = Assert.Single(sz.Haeuser, h => h.Id.StartsWith(Bauteile.ModellPraefix, StringComparison.Ordinal));
        for (var i = haus.StueckeVon; i < haus.StueckeBis; i++)
        {
            var gm = sz.ModellAn(i)!;
            for (var d = 0; d < gm.Dreiecke; d++)
            {
                if (gm.Farben[d * 3] != 0xD8 || gm.Farben[(d * 3) + 1] != 0xB8 || gm.Farben[(d * 3) + 2] != 0x5A)
                {
                    continue;
                }
                var m = Vector3.Zero;
                for (var k = 0; k < 3; k++)
                {
                    m += Vector3.Transform(new Vector3(gm.Ecken[(d * 9) + (k * 3)], gm.Ecken[(d * 9) + (k * 3) + 1], gm.Ecken[(d * 9) + (k * 3) + 2]), sz.Stuecke[i].Lage) / 3;
                }
                var r = new Vector2(m.X, m.Z) - t.Mitte;
                if (r.Length() <= 0.5f)
                {
                    aus.Add(new Vector3(Vector2.Dot(r, quer), m.Y, Vector2.Dot(r, t.Aussen)));
                }
            }
        }
        return aus;
    }

    public static TheoryData<string> TuerblattTeile() => ["building-door", "building-edges-door"];

    /// <summary>
    /// Weisung P12-1030 Punkt 2 und P12-1029 F3 (Nico: echtes Tuerblatt statt blauer Glasflaeche, Klinke in Handhoehe) und
    /// P12-1031 (die Tuer muss als Tuer erkannt werden, keine Extra-Tuer): die Teile „Tür“ und „Tür mit Rahmen“ tragen das
    /// CC0-Tuerblatt buendig mit der Fassade; das Spiel erkennt genau dieses Tuerblatt als eigene Tuer (Tuerpunkt auf seiner
    /// Vorderseite, keine gezeichnete Kastentuer, kein roter Fund) und faerbt es in der Tuer-Farbe; genau eine Klinke (die des
    /// Teils, keine zweite vom Spiel) steht auf halber Hoehe vor dem Blatt. Gegenproben: ohne Tuerblatt (bis S 0.83.0) ist die
    /// vorderste Tuer Glas; mit dem Tuerblatt in seinen eigenen Farben erkennt das Spiel nur das Glas dahinter (rot).
    /// </summary>
    [Theory]
    [MemberData(nameof(TuerblattTeile))]
    public void Tuerteil_TuerblattMitKlinke_AlsTuerErkannt_GegenprobenGlasUndNichtErkannt(string tuer)
    {
        var p = Gesetzt("Haus " + tuer, Haus(tuer));
        var sz = Szene(p);
        var t = Assert.Single(sz.Tueren);
        Assert.True(t.Modell, tuer + ": Tuerblatt nicht als Tuer erkannt");
        Assert.Equal(0, Kastenteile(sz, t));
        var flaechen = TuerFlaechen(sz, t);
        var vorn = flaechen[0];
        // der Tuerpunkt liegt auf der Vorderseite des Tuerblatts, und die ist die vorderste Flaeche der Tuer
        Assert.True(MathF.Abs(vorn.Tiefe) <= 0.01f, $"{tuer}: Tuerpunkt nicht auf dem Tuerblatt (Tiefe {vorn.Tiefe})");
        var gm = sz.ModellAn(vorn.Stueck)!;
        Assert.All(vorn.Dreiecke, d => Assert.True(StadtTueren.IstTuerblatt(gm.Farbe(d)), $"{tuer}: Dreieck {d} der Vorderseite ist kein Tuerblatt"));
        // Tuerblatt fuellt die Oeffnung (Glas 0,25 x 0,5) und ist nicht hoeher als breit liegend (richtig herum: Hoehe 0,5)
        Assert.Equal(0.25f, vorn.A2 - vorn.A1, 0.01f);
        Assert.Equal(0.5f, vorn.Oben, 0.01f);
        // genau eine Klinke: die des Teils (12 Dreiecke), auf dem Blatt, auf halber Hoehe, vor dem Blatt; keine Klinke vom Spiel
        Assert.Empty(Klinken(sz, t));
        var klinke = ModellKlinken(sz, t);
        Assert.Equal(12, klinke.Count);
        // Rueckseite der Klinke auf dem Blatt (Tiefe der Ebene ist auf 0,01 gerundet), Vorderseite hoechstens KlinkeVor davor
        var hinten = klinke.Min(k => k.Z);
        Assert.InRange(hinten + vorn.Tiefe, -0.01f, 0.01f);
        Assert.All(klinke, k =>
        {
            Assert.InRange(k.X, vorn.A1, vorn.A2);
            Assert.InRange(k.Y, vorn.Oben * 0.4f, vorn.Oben * 0.6f);
            Assert.InRange(k.Z - hinten, 0f, StadtTueren.KlinkeVor + 0.001f);
        });
        Assert.DoesNotContain(p.PruefenAussen(), f => f.Rot);
        // gewaehlte Tuer-Farbe (Sammelliste 292) faerbt das ganze Blatt
        // Gegenprobe 1: Teil wie bis S 0.83.0 = vorne Glas, keine Klinke des Teils
        Bauteile.TuerblattTeilAltFuerTests = true;
        try
        {
            var alt = Szene(p);
            var ta = Assert.Single(alt.Tueren);
            var va = TuerFlaechen(alt, ta)[0];
            Assert.Empty(ModellKlinken(alt, ta));
            Assert.True(MathF.Abs(va.Tiefe) <= 0.01f);
            Assert.Contains(alt.Tueren, x => x.Modell);
            // vorne buendig mit der Fassade liegt jetzt nichts mehr: der Tuerpunkt sitzt 0,1 hinter dem neuen Tuerblatt (Laibung)
            Assert.True(Vector2.Dot(ta.Mitte - t.Mitte, t.Aussen) < -0.05f, $"{tuer}: Gegenprobe Laibung fehlt");
        }
        finally
        {
            Bauteile.TuerblattTeilAltFuerTests = false;
        }
        // Gegenprobe 2 (P12-1031): Tuerblatt nicht als Tuerblatt erkennbar = die erkannte Tuer ist das Glas hinter dem Blatt (rot)
        Bauteile.TuerblattEigeneFarbenFuerTests = true;
        try
        {
            var falsch = Szene(p);
            var tf = Assert.Single(falsch.Tueren);
            Assert.True(Vector2.Dot(tf.Mitte - t.Mitte, t.Aussen) < -0.05f, $"{tuer}: Gegenprobe 2 erkennt das Blatt trotzdem");
        }
        finally
        {
            Bauteile.TuerblattEigeneFarbenFuerTests = false;
        }
    }
}
