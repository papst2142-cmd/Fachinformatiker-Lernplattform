using System.Numerics;
using System.Text.RegularExpressions;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Stadtbau;
using Stadtbau.Core;
using Xunit;
using static Lernplattform.Core.Spiel.SpielDaten;

namespace Stadtbau.Tests;

/// <summary>
/// S 0.84.0 (Weisung GU-45o Punkt 4, Gegenliste): was der Start-Test des Werkzeugs bis S 0.83.0 an seiner eigenen 3D-Ansicht geprueft
/// hat (Schatten, Ziehen, Reihe, Rahmen, Drehgriff, Pinselzug, zwei Finger beim Setzen), prueft dieselben Bedingungen jetzt am
/// <see cref="DreiAblauf"/>, der im 3D-Fenster jede Geste auswertet. Je Fall mit Gegenprobe.
/// </summary>
public class DreiGestenTests
{
    private const double GrenzeMs = 400;

    private sealed class Bild : IDreiBild
    {
        public Kamera? Kamera { get; } = new(20, 15, 30);

        public float Breite => 800;

        public float Hoehe => 600;

        public IReadOnlyList<(Vector3 Min, Vector3 Max)>? Haeuser => null;

        public StadtSzene? Szene => null;

        public int FigurTipps { get; private set; }

        public void AnfordernBild()
        {
        }

        public void NeuZeichnen()
        {
        }

        public void FigurTippen(double x, double y) => FigurTipps++;
    }

    private static (DreiAblauf Drei, Bild Bild, Projekt Projekt) Neu(params (double X1, double Y1, double X2, double Y2)[] strassen)
    {
        var p = Projekt.Neu("Gesten", Daten.Spiel, Daten.NeueAblage(), null, (40, 30));
        foreach (var s in strassen)
        {
            p.AussenAendern("Straße", aa => Aussen.Landschaft(aa).Add(new PyObjekt
            {
                { "typ", "strasse" },
                { "punkte", new List<object?> { new List<object?> { s.X1, s.Y1 }, new List<object?> { s.X2, s.Y2 } } },
                { "gehweg", 0.35 },
            }));
        }
        var karte = new AussenAblauf();
        karte.Zeigen(p);
        var b = new Bild();
        return (new DreiAblauf(karte, b), b, p);
    }

    private static string Text(Projekt p) => PythonJson.Text(p.AussenStand, sortiert: true);

    private static int Anzahl(Projekt p, AussenArt art) => AussenBearbeitung.Alle(p.AussenStand).Count(z => z.Stelle.Art == art);

    private static Punkt Am(DreiAblauf d, double x, double y) => d.Bildpunkt(x, y) ?? throw new InvalidOperationException("nicht im Bild");

    private static void Tippen(DreiAblauf d, Punkt p, bool maus = true)
    {
        d.Druecken(new DreiAblauf.Druck(1, p.X, p.Y, Maus: maus));
        d.Loslassen(1, p.X, p.Y);
    }

    private static void Zug(DreiAblauf d, Punkt von, Punkt bis, bool maus)
    {
        d.Druecken(new DreiAblauf.Druck(1, von.X, von.Y, Maus: maus));
        for (var i = 1; i <= 8; i++)
        {
            d.Bewegen(1, von.X + ((bis.X - von.X) * i / 8), von.Y + ((bis.Y - von.Y) * i / 8), maus);
        }
        d.Loslassen(1, bis.X, bis.Y);
    }

    /// <summary>Die Pruefung des Schattens laeuft im Hintergrund (dieselbe Regel wie die Fundliste): warten, bis sie da ist.</summary>
    private static bool? Geprueft(DreiAblauf d)
    {
        SpinWait.SpinUntil(() => d.Passt is not null, TimeSpan.FromSeconds(30));
        return d.Passt;
    }

    [Fact]
    public void Schatten_FreiGruen_StrasseAufStrasseRot_UnterDerGrenze()
    {
        var (d, _, p) = Neu((4, 15, 36, 15));
        d.Karte.SetzenArt = AussenArt.Baum;
        var frei = Am(d, 20, 22);
        d.Bewegen(1, frei.X, frei.Y, maus: true);
        Assert.True(d.SchattenDa);
        Assert.True(Geprueft(d), d.SchattenText);
        Assert.True(d.SchattenMs < GrenzeMs, "Schatten " + d.SchattenMs + " ms");
        d.Karte.SetzenArt = AussenArt.Strasse;
        var belegt = Am(d, 20, 15);
        d.Bewegen(1, belegt.X, belegt.Y, maus: true);
        Assert.True(d.SchattenDa);
        Assert.False(Geprueft(d), d.SchattenText);
        Assert.Equal(1, p.SchritteZurueck);
    }

    [Fact]
    public void Ziehen_ZweiTipps_EinSchritt_RechtsklickBrichtAb()
    {
        var (d, _, p) = Neu();
        void Waehlen()
        {
            d.Karte.SetzenArt = AussenArt.Ziehen;
            d.Karte.SetzenModell = AussenBearbeitung.ZiehKennung(ZiehArt.Strasse);
        }
        Waehlen();
        var (a, b) = (Am(d, 12, 15), Am(d, 26, 15));
        Tippen(d, a);
        d.Bewegen(1, b.X, b.Y, maus: true);
        Assert.True(d.SchattenDa && Geprueft(d) == true, d.SchattenText);
        Tippen(d, b);
        Assert.Equal(1, p.SchritteZurueck);
        Assert.Equal(1, Anzahl(p, AussenArt.Strasse));
        // Gegenprobe: Rechtsklick ohne Bewegung bricht den Anfang ab, der naechste Tipp ist wieder ein Anfang
        Waehlen();
        var (c, e) = (Am(d, 12, 22), Am(d, 26, 22));
        Tippen(d, c);
        d.Druecken(new DreiAblauf.Druck(1, e.X, e.Y, Maus: true, Links: false, Rechts: true));
        d.Loslassen(1, e.X, e.Y);
        Tippen(d, e);
        Assert.Equal(1, p.SchritteZurueck);
    }

    [Fact]
    public void Reihe_ZweiTipps_EinSchritt_MitVorschau()
    {
        var (d, _, p) = Neu();
        d.Karte.SetzenArt = AussenArt.Baum;
        d.Karte.ReiheAn = true;
        var (a, b) = (Am(d, 12, 20), Am(d, 24, 20));
        Tippen(d, a);
        d.Bewegen(1, b.X, b.Y, maus: true);
        Assert.True(d.ReiheStuecke().Count() > 1);
        Tippen(d, b);
        Assert.Equal(1, p.SchritteZurueck);
        Assert.True(Anzahl(p, AussenArt.Baum) > 1);
        // Gegenprobe: ohne „Reihe“ setzt jeder Tipp fuer sich
        (d, _, p) = Neu();
        d.Karte.SetzenArt = AussenArt.Baum;
        Tippen(d, a);
        Assert.Equal(1, Anzahl(p, AussenArt.Baum));
        d.Karte.SetzenArt = AussenArt.Baum;
        Tippen(d, b);
        Assert.Equal(2, p.SchritteZurueck);
    }

    [Fact]
    public void Rahmen_MitDemFinger_WaehltUndZiehtDieGruppeInEinemSchritt()
    {
        var (d, _, p) = Neu();
        foreach (var x in new[] { 16, 19, 22 })
        {
            d.Karte.SetzenArt = AussenArt.Baum;
            Assert.NotNull(d.Karte.SetzenAn(x, 16));
        }
        d.Karte.SetzenBeenden();
        d.Karte.Waehlen(null);
        d.Karte.MehrereWaehlen = true;
        Zug(d, Am(d, 14, 13), Am(d, 24, 19), maus: false);
        Assert.Equal(3, d.Karte.Gewaehlt.Count);
        var (schritte, vorher) = (p.SchritteZurueck, Text(p));
        var mitte = AussenBearbeitung.Alle(p.AussenStand).First(z => z.Stelle == d.Karte.Gewaehlt.First());
        Zug(d, Am(d, mitte.X, mitte.Y), Am(d, mitte.X, mitte.Y + 4), maus: false);
        Assert.Equal(schritte + 1, p.SchritteZurueck);
        Assert.NotEqual(vorher, Text(p));
        p.Rueckgaengig();
        Assert.Equal(vorher, Text(p));
    }

    [Fact]
    public void Drehgriff_DrehtInRasten_DanebenNicht()
    {
        var (d, _, p) = Neu((14, 15, 26, 15));
        d.Karte.Waehlen(AussenBearbeitung.Alle(p.AussenStand).First(z => z.Stelle.Art == AussenArt.Strasse).Stelle);
        var g = d.Griff3D ?? throw new InvalidOperationException("kein Griff");
        var vorher = Text(p);
        // Gegenprobe zuerst: ein Zug weit neben dem Griff auf freier Flaeche dreht nichts
        Zug(d, new Punkt(g.X + 120, g.Y - 60), new Punkt(g.X + 170, g.Y), maus: false);
        Assert.Equal(vorher, Text(p));
        d.Karte.Waehlen(AussenBearbeitung.Alle(p.AussenStand).First(z => z.Stelle.Art == AussenArt.Strasse).Stelle);
        var (schritte, griff) = (p.SchritteZurueck, d.Griff3D!.Value);
        Zug(d, griff, new Punkt(griff.X + 60, griff.Y + 30), maus: false);
        Assert.Equal(schritte + 1, p.SchritteZurueck);
        var s = (PyObjekt)Aussen.Landschaft(p.AussenStand)[0]!;
        var punkte = ((List<object?>)s["punkte"]!).Cast<List<object?>>().Select(q => new Vector2((float)Py.F(q[0]), (float)Py.F(q[1]))).ToList();
        var winkel = Math.Atan2(punkte[^1].Y - punkte[0].Y, punkte[^1].X - punkte[0].X) * 180 / Math.PI;
        Assert.True(Math.Abs(winkel) > 1, "nicht gedreht");
        Assert.True(Math.Abs((winkel / 15) - Math.Round(winkel / 15)) < 0.02, "Winkel " + winkel);
    }

    [Fact]
    public void Pinselzug_IstEinSchritt_MitKreis_UndGanzZurueck()
    {
        foreach (var maus in new[] { true, false })
        {
            var (d, _, p) = Neu();
            var vorher = Text(p);
            d.Karte.GelaendePinsel = PinselArt.Heben;
            Assert.True(d.Malt);
            var (von, bis) = (Am(d, 14, 18), Am(d, 24, 18));
            d.Druecken(new DreiAblauf.Druck(1, von.X, von.Y, Maus: maus));
            d.Bewegen(1, (von.X + bis.X) / 2, von.Y, maus);
            d.Bewegen(1, bis.X, bis.Y, maus);
            Assert.NotEmpty(d.PinselKreise());
            d.Loslassen(1, bis.X, bis.Y);
            Assert.Equal(1, p.SchritteZurueck);
            Assert.NotEqual(vorher, Text(p));
            p.Rueckgaengig();
            Assert.Equal(vorher, Text(p));
        }
        // Gegenprobe: die rechte Maustaste malt nicht
        var (n, _, q) = Neu();
        n.Karte.GelaendePinsel = PinselArt.Heben;
        n.Druecken(new DreiAblauf.Druck(1, 300, 300, Maus: true, Links: false, Rechts: true));
        n.Bewegen(1, 380, 300, maus: true);
        n.Loslassen(1, 380, 300);
        Assert.Equal(0, q.SchritteZurueck);
    }

    [Fact]
    public void Tuer_TippAufDieWand_LegtSieDorthin_DanebenNicht()
    {
        var (d, _, p) = Neu((4, 20, 36, 20));
        var haus = p.AussenAendern("Haus", a => AussenBearbeitung.Setzen(a, AussenArt.Gebaeude, 20, 12, raster: true, modell: "wohnung")!);
        var r = AussenBearbeitung.HausFlaeche(p.AussenStand, haus);
        var (wandX, wandY) = (r.X + (r.W / 2), r.Y + r.H);
        d.Karte.TuerSetzenStarten(haus, still: true);
        Assert.Equal(haus, d.Karte.TuerFuer);
        Assert.True(SpinWait.SpinUntil(() => d.Karte.Fassade is not null, TimeSpan.FromSeconds(30)), "Fassade nicht gerechnet");
        foreach (var x in new[] { wandX - 0.5, wandX + 0.5 })
        {
            var schritte = p.SchritteZurueck;
            Tippen(d, Am(d, x, wandY));
            Assert.Equal(schritte + 1, p.SchritteZurueck);
            var t = TuerSetzen.Tuer(p.AussenStand, haus)!.Value;
            Assert.True(Math.Abs(t.X - x) < 0.3 && Math.Abs(t.Y - wandY) < 0.5, $"Tür {t} statt {x}/{wandY}");
        }
        // Gegenprobe: ein Tipp weit neben dem Haus legt keine Tuer
        var vorher = Text(p);
        Tippen(d, Am(d, 32, 24));
        Assert.Equal(vorher, Text(p));
    }

    [Fact]
    public void ZweiFingerBeimSetzen_BewegenNurDieAnsicht()
    {
        var (d, bild, p) = Neu();
        d.Karte.SetzenArt = AussenArt.Baum;
        var abstand = bild.Kamera!.Abstand;
        d.Druecken(new DreiAblauf.Druck(11, 350, 300, Maus: false));
        d.Druecken(new DreiAblauf.Druck(12, 450, 300, Maus: false));
        d.Bewegen(12, 550, 300, maus: false);
        d.Loslassen(12, 550, 300);
        d.Loslassen(11, 350, 300);
        Assert.True(bild.Kamera!.Abstand < abstand * 0.75, "Zoom " + (abstand / bild.Kamera!.Abstand));
        Assert.Equal(AussenArt.Baum, d.Karte.SetzenArt);
        Assert.Equal(0, p.SchritteZurueck);
        // Gegenprobe: ein Finger allein zoomt nicht
        abstand = bild.Kamera!.Abstand;
        d.Karte.SetzenBeenden();
        Zug(d, new Punkt(300, 300), new Punkt(420, 300), maus: false);
        Assert.Equal(abstand, bild.Kamera!.Abstand);
        Assert.Equal(0, p.SchritteZurueck);
    }

    [Fact]
    public void FingerAufFreierFlaeche_SchiebtDieAnsicht_FigurLaufenBautNichts()
    {
        var (d, bild, p) = Neu();
        var (x, z) = (bild.Kamera!.ZielX, bild.Kamera!.ZielZ);
        Zug(d, new Punkt(300, 300), new Punkt(420, 340), maus: false);
        Assert.True(x != bild.Kamera!.ZielX || z != bild.Kamera!.ZielZ);
        Assert.Equal(0, p.SchritteZurueck);
        d.FigurLaufen = true;
        d.Karte.SetzenArt = AussenArt.Baum;
        Tippen(d, new Punkt(400, 300));
        Assert.Equal(0, p.SchritteZurueck);
        Assert.Equal(1, bild.FigurTipps);
        // Gegenprobe: ohne „Figur laufen lassen“ setzt derselbe Tipp
        d.FigurLaufen = false;
        d.Karte.SetzenArt = AussenArt.Baum;
        Tippen(d, new Punkt(400, 300));
        Assert.Equal(1, p.SchritteZurueck);
    }
}
