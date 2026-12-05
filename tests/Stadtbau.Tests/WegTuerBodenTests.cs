using System.Numerics;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Stadtbau;
using Stadtbau.Core;

namespace Stadtbau.Tests;

/// <summary>
/// Welle S 0.77.0 (Weisung P12-596, Nico 03.12.2026: „Der Wege fix sollte auch im Werkzeug fuer alle Tueren die in Zukunft
/// gesetzt werden zaehlen.“): in einem leeren Projekt neue Tueren an verschiedenen Haeusern und Wandseiten setzen; an jeder
/// liegt der Weg im letzten Stueck vor der Tuer auf Bodenhoehe (Grenze wie im Spiel, WegAnTuerTests), und das Spiel zeichnet
/// denselben Weg gleich hoch (gemeinsame Engine).
/// </summary>
public class WegTuerBodenTests
{
    /// <summary>
    /// Abnahmesatz P12-364 (Weg an der Tuer am Boden): bis A 1.50.0 hoechstens 0,01 bei einem Weg 0,003 ueber dem Boden. Weisung P12-627
    /// (kein Flackern): der Weg liegt jetzt eine Schicht (0,012) ueber dem Boden, also 0,009 hoeher; die Grenze steigt um genau diese
    /// 0,009, der Anstieg im letzten Stueck vor der Tuer darf nicht groesser werden als vorher.
    /// </summary>
    private const float UeberBodenHoechstens = 0.01f + (StadtSzene.Hoehe.WegTuer - 0.004f);
    private const float Boden = 0.001f;
    private const float Naehe = (StadtSzene.WegBreite / 2) + 0.01f;

    private static Spieldaten D => Daten.Spiel;

    private static Projekt Leer() => Projekt.Neu("Weg", D, Daten.NeueAblage(), null, (40, 40));

    private static AussenStelle Haus(Projekt p, string modell, double x, double y, int dreh) =>
        p.AussenAendern("Haus", a =>
        {
            var s = AussenBearbeitung.Setzen(a, AussenArt.Gebaeude, x, y, raster: true, modell: modell)!;
            for (var i = 0; i < dreh; i++)
            {
                AussenBearbeitung.Drehen(a, s);
            }
            return s;
        });

    private static void Strasse(Projekt p, double x0, double y0, double x1, double y1) =>
        p.AussenAendern("Strasse", a => Aussen.Landschaft(a).Add(new PyObjekt
        {
            { "typ", "strasse" }, { "punkte", new List<object?> { new List<object?> { x0, y0 }, new List<object?> { x1, y1 } } }, { "gehweg", 0.35 },
        }));

    /// <summary>Hoechste Hoehe der Weg-Ecken im letzten Stueck vor der Tuer (null = kein Weg gefunden).</summary>
    internal static float? HoeheAnTuer(StadtSzene szene, StadtTuer tuer)
    {
        var netz = szene.NetzBauen();
        var wegFarbe = StadtSzene.BodenTexturen[1].Farbe;
        float? hoechste = null;
        var bisAnfang = MathF.Max(0, Vector2.Dot(tuer.WegAnfang - tuer.Mitte, tuer.Aussen));
        for (var e = 0; e < netz.AnzahlEcken; e++)
        {
            var p = netz.Ort(e);
            var r = new Vector2(p.X, p.Z) - tuer.Mitte;
            var vor = Vector2.Dot(r, tuer.Aussen);
            var seitlich = MathF.Abs(Vector2.Dot(r, new Vector2(-tuer.Aussen.Y, tuer.Aussen.X)));
            if (vor > bisAnfang + Naehe || vor < -Naehe || seitlich > Naehe || p.Y > 0.2f
                || Vector3.Distance(Texturen.Lesen(netz.FarbeAn(e)).Farbe, wegFarbe) >= 0.004f)
            {
                continue;
            }
            hoechste = MathF.Max(hoechste ?? float.MinValue, p.Y);
        }
        return hoechste;
    }

    public static TheoryData<string, int, int> Faelle()
    {
        var d = new TheoryData<string, int, int>();
        foreach (var modell in new[] { "wohnung", "bank", "kaufhaus" })
        {
            for (var seite = 0; seite < 4; seite++)
            {
                d.Add(modell, seite, seite % 2);
            }
        }
        return d;
    }

    [Theory]
    [MemberData(nameof(Faelle))]
    public void NeueTuer_WegLiegtAmBoden_SpielGleich(string modell, int seite, int dreh)
    {
        // wie TuerSetzenTests: Regel „Tuer buendig“ aus (Tueren an CC0-Modellen ueber Fenstern/Nischen)
        using var ohne262 = TuerBuendig.AusFuerTests();
        var p = Leer();
        Strasse(p, 2, 24, 38, 24);
        Strasse(p, 2, 10, 38, 10);
        var s = Haus(p, modell, 18, 17, dreh);
        var r = AussenBearbeitung.HausFlaeche(p.AussenStand, s);
        var mitte = new Vector2((float)(r.X + (r.W / 2)), (float)(r.Y + (r.H / 2)));
        var n = new[] { new Vector2(0, 1), new Vector2(1, 0), new Vector2(0, -1), new Vector2(-1, 0) }[seite];
        var tippen = mitte + (n * (float)(((n.X != 0 ? r.W : r.H) / 2) + 0.3)) + (new Vector2(-n.Y, n.X) * 0.4f);
        Assert.Null(p.AussenAendern("Tuer setzen", a => TuerSetzen.Setzen(a, s, tippen)));
        var tuerPunkt = TuerSetzen.Tuer(p.AussenStand, s)!.Value;
        // Werkzeug (3D-Ansicht)
        var werkzeug = Ansicht3D.Bauen(p.Stand(), D, Ansicht3D.Einstellung.Standard).Szene;
        var tw = werkzeug.Tueren.Single(t => Vector2.Distance(t.WegAnfang, tuerPunkt) <= 0.05f);
        var hw = HoeheAnTuer(werkzeug, tw);
        Assert.True(hw is not null, $"kein Weg an der Tuer {tuerPunkt}");
        Assert.True(hw!.Value - Boden <= UeberBodenHoechstens, $"Weg {hw:F4} ueber dem Boden");
        // Spiel: dieselbe Stadt wie nach dem Einbau (StadtSzene aus dem Stand, ohne Werkzeug-Einstellungen)
        var stand = p.Stand();
        var spiel = StadtSzene.Bauen(stand.StadtFuer(stand.MitKarte(D.Inhalt)), null, D.Grafik);
        var ts = spiel.Tueren.Single(t => Vector2.Distance(t.WegAnfang, tuerPunkt) <= 0.05f);
        Assert.Equal(hw, HoeheAnTuer(spiel, ts));
    }

    /// <summary>Gegenprobe: mit den Wegen wie bis S 0.76.0 liegt derselbe Weg zu hoch (die Messung ist nicht blind).</summary>
    [Fact]
    public void Gegenprobe_WegWieBisher_ZuHoch()
    {
        using var ohne262 = TuerBuendig.AusFuerTests();
        var p = Leer();
        Strasse(p, 2, 24, 38, 24);
        var s = Haus(p, "wohnung", 18, 17, 0);
        var r = AussenBearbeitung.HausFlaeche(p.AussenStand, s);
        var mitte = new Vector2((float)(r.X + (r.W / 2)), (float)(r.Y + (r.H / 2)));
        Assert.Null(p.AussenAendern("Tuer setzen", a => TuerSetzen.Setzen(a, s, mitte + new Vector2(0, (float)(r.H / 2) + 0.3f))));
        var tuerPunkt = TuerSetzen.Tuer(p.AussenStand, s)!.Value;
        StadtSzene.WegHochAltFuerTests = true;
        try
        {
            var szene = Ansicht3D.Bauen(p.Stand(), D, Ansicht3D.Einstellung.Standard).Szene;
            var h = HoeheAnTuer(szene, szene.Tueren.Single(t => Vector2.Distance(t.WegAnfang, tuerPunkt) <= 0.05f));
            Assert.True(h is not null && h.Value - Boden > UeberBodenHoechstens, $"{h}");
        }
        finally
        {
            StadtSzene.WegHochAltFuerTests = false;
        }
    }
}
