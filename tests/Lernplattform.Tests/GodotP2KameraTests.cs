using System.Numerics;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Texte;
using Lernplattform.GodotTeil;

namespace Lernplattform.Tests;

/// <summary>
/// Phase 2, Teil P2-B1 (Weisung GP-59, Kurzplan GP-44 B1): die Kamera des Godot-Spiels bedient sich wie im bisherigen Spiel.
/// Nicos Ziel: zoomen, drehen, neigen, Ich-Sicht und Antippen wirken wie im alten Spiel, mit denselben Grenzen. Belegt wird es so:
/// gleiche Eingaben ergeben ueber <see cref="KameraFuehrung"/> dieselbe Kameralage wie ueber die Regeln, die die Spielflaeche der
/// App aufruft (<see cref="Kamerabedienung"/>, <see cref="Kameragriff"/>, <see cref="Sticks"/>, <see cref="IchSicht"/>); die Lage,
/// die Godot bekommt (Auge, Achsen, Sichtfeld, Frustum mit Versatz), ergibt genau die Sicht- und Projektionsmatrix der Engine.
/// </summary>
public sealed class GodotP2KameraTests
{
    private static byte[]? Lesen(string pfad)
    {
        var datei = Path.Combine(Pfade.Wurzel, pfad);
        return File.Exists(datei) ? File.ReadAllBytes(datei) : null;
    }

    internal static readonly Lazy<SpielGrundlage.Daten> Grundlage = new(() => SpielGrundlage.Laden(Lesen));

    /// <summary>Neuer Spielstand mit Figur (wie "Figur anlegen" der App) und das Spiel dazu.</summary>
    internal static SpielAnbindung SpielMitFigur(string ordner)
    {
        var a = SpielAnbindung.Oeffnen(ordner, "PC", Grundlage.Value, sperre: Vorgaenge.Sperren);
        a.Verwaltung.NeuerLauf(1);
        a.Verwaltung.Ablauf!.Profil("Nico", new PyObjekt { { "haut", "hell" }, { "frisur", "kurz" }, { "haarfarbe", "braun" }, { "oberteil", "cyan" }, { "kreis", "cyan" } },
            Core.Spiel.Ereignisse.Normal);
        a.Beenden();
        var b = SpielAnbindung.Oeffnen(ordner, "PC", Grundlage.Value, sperre: Vorgaenge.Sperren);
        Assert.NotNull(b.Spiel);
        return b;
    }

    private static void GleicheLage(Kamera soll, Kamera ist)
    {
        Assert.Equal(soll.Drehung, ist.Drehung, 4);
        Assert.Equal(soll.Neigung, ist.Neigung, 4);
        Assert.Equal(soll.Abstand, ist.Abstand, 4);
        Assert.Equal(soll.IchAnteil, ist.IchAnteil, 4);
        Assert.Equal(soll.IchZiel, ist.IchZiel, 4);
        Assert.Equal(soll.IchNeigung, ist.IchNeigung, 4);
        Assert.Equal(soll.ZielX, ist.ZielX, 3);
        Assert.Equal(soll.ZielZ, ist.ZielZ, 3);
    }

    /// <summary>Die Lage fuer Godot (Auge und Achsen als Weltmatrix) ist genau die Umkehrung der Sichtmatrix der Engine.</summary>
    [Theory]
    [InlineData(0f, 52f, 8f, 0f)]
    [InlineData(37f, 35f, 7f, 0f)]
    [InlineData(250f, 70f, 9f, 0f)]
    [InlineData(120f, 60f, 7f, 0.5f)]
    [InlineData(300f, 52f, 7f, 1f)]
    public void Lage_IstDieSichtDerEngine(float drehung, float neigung, float abstand, float ich)
    {
        var k = SpielKamera.Draussen(40, 60, 200, 200);
        k.Drehung = drehung;
        k.Neigung = neigung;
        k.Zoomen(k.Abstand / abstand);
        k.ZielY = 1.5f;
        k.IchAuge = new Vector3(40.2f, 2.1f, 59.7f);
        k.IchNeigung = 20f;
        k.IchAnteil = ich;
        var l = KameraFuehrung.LageVon(k, 16f / 9f);
        var welt = new Matrix4x4(l.Rechts.X, l.Rechts.Y, l.Rechts.Z, 0, l.Hoch.X, l.Hoch.Y, l.Hoch.Z, 0, l.Zurueck.X, l.Zurueck.Y, l.Zurueck.Z, 0,
            l.Auge.X, l.Auge.Y, l.Auge.Z, 1);
        Assert.True(Matrix4x4.Invert(welt, out var sicht));
        var soll = k.Sicht;
        for (var i = 0; i < 4; i++)
        {
            for (var j = 0; j < 4; j++)
            {
                // Abstand hoechstens eine halbe Einheit der 4. Nachkommastelle. Nicht Assert.Equal(.., 4): das rundet
                // beide Werte und wird rot, wenn sie nur um ein Bit auf verschiedenen Seiten einer Rundungsgrenze liegen
                // (macos-15 arm64, Lauf 1538: -55,1175461 gegen -55,1175537, Abstand 0,0000076).
                Assert.True(MathF.Abs(soll[i, j] - sicht[i, j]) <= 5e-5f, $"Sicht[{i},{j}]: soll {soll[i, j]}, ist {sicht[i, j]}");
            }
        }
        Assert.Equal(k.SichtfeldJetzt(16f / 9f), l.Sichtfeld, 5);
        Assert.Equal(k.Nah, l.Nah, 6);
        // Achsen sind senkrecht und Laenge 1 (eine reine Drehung, wie Godot sie fuer die Kamera braucht)
        Assert.Equal(1f, l.Rechts.Length(), 4);
        Assert.Equal(1f, l.Hoch.Length(), 4);
        Assert.Equal(0f, Vector3.Dot(l.Rechts, l.Zurueck), 4);
    }

    /// <summary>Mit Versatz (Tafel unten) bildet das Frustum fuer Godot jeden Punkt genau dorthin ab, wo ihn die Engine zeigt.</summary>
    [Theory]
    [InlineData(0.25f, 0f)]
    [InlineData(-0.4f, 0f)]
    [InlineData(0.3f, 0.5f)]
    public void Frustum_IstDieProjektionDerEngine(float versatz, float ich)
    {
        var k = SpielKamera.Draussen(40, 60, 200, 200);
        k.Versatz = versatz;
        k.IchAnteil = ich;
        const float breite = 1280, hoehe = 720;
        var l = KameraFuehrung.LageVon(k, breite / hoehe);
        var (groesse, versatzY) = KameraFuehrung.Frustum(l);
        // Godot Projection.create_frustum_aspect: links/rechts = -/+ Groesse/2 * Seiten + Versatz.X, unten/oben = -/+ Groesse/2 + Versatz.Y
        var halb = groesse / 2;
        var seiten = breite / hoehe;
        var godot = Matrix4x4.CreatePerspectiveOffCenter(-halb * seiten, halb * seiten, -halb + versatzY, halb + versatzY, l.Nah, 200f);
        var engine = k.Projektion(breite, hoehe);
        foreach (var p in new[] { new Vector3(1, 2, -10), new Vector3(-3, -1, -25), new Vector3(0, 0, -5), new Vector3(4, 3, -60) })
        {
            var a = Vector4.Transform(new Vector4(p, 1), engine);
            var b = Vector4.Transform(new Vector4(p, 1), godot);
            Assert.Equal(a.X / a.W, b.X / b.W, 4);
            Assert.Equal(a.Y / a.W, b.Y / b.W, 4);
        }
    }

    /// <summary>
    /// Maus, Mausrad und Tasten ueber die Fuehrung ergeben dieselbe Kamera wie dieselben Eingaben ueber die Regeln der App
    /// (Kameragriff + Kamerabedienung wie <c>StadtFlaeche.Bedienung</c>); die Grenzen (Abstand 7 bis 9, Neigung 35 bis 70) halten.
    /// </summary>
    [Fact]
    public void MausUndTasten_GleicheLageWieDieApp()
    {
        using var ordner = new TempOrdner();
        var a = SpielMitFigur(ordner.Pfad);
        var spiel = a.Spiel!;
        var f = new KameraFuehrung(spiel) { Breite = 1280, Hoehe = 720 };
        var soll = SpielKamera.Draussen(spiel.FigurX, spiel.FigurZ, spiel.Szene.Breite, spiel.Szene.Tiefe);
        var griff = new Kameragriff(KameraFuehrung.ZiehenAb);
        // rechte Maustaste: 40 Punkte nach rechts und 30 nach oben, dann zurueck nach links unten
        f.MausDruecken(true, 600, 400);
        griff.Druecken(true, 600, 400);
        foreach (var (x, y) in new[] { (620.0, 390.0), (640.0, 370.0), (610.0, 420.0), (500.0, 700.0) })
        {
            f.MausBewegen(x, y);
            Kamerabedienung.Maus(soll, true, griff.Bewegen(x, y), 720);
        }
        Assert.False(f.MausLos(true, 500, 700));
        griff.Loslassen(true);
        GleicheLage(soll, f.Aktuell);
        Assert.InRange(f.Aktuell.Neigung, SpielKamera.NeigungMin, SpielKamera.NeigungMax);
        // Mausrad: weit hinaus bleibt bei 9
        for (var i = 0; i < 6; i++)
        {
            f.Mausrad(-1);
            Kamerabedienung.Mausrad(soll, -1);
        }
        GleicheLage(soll, f.Aktuell);
        Assert.Equal(SpielKamera.AbstandMax, f.Aktuell.Abstand, 4);
        // Tasten der Standardbelegung (Q/E drehen, R/G neigen, +/- zoomen); Pfeiltasten tun draussen nichts
        foreach (var t in new[] { "Q", "Q", "E", "R", "R", "G", "OemPlus", "Add", "OemMinus", "Left", "Up" })
        {
            var genommen = f.Taste(t);
            var aufgabe = Tastenbelegung.Aktuell.AufgabeFuer(t);
            Assert.Equal(Kamerabedienung.Taste(soll, true, aufgabe, 720), genommen);
        }
        GleicheLage(soll, f.Aktuell);
        Assert.False(f.Taste("W"));
    }

    /// <summary>Zoomen bis in die Ich-Sicht und der weiche Uebergang laufen wie in der App (SpielKamera.Zoomen + IchSicht.Takt).</summary>
    [Fact]
    public void IchSicht_WieDieApp()
    {
        using var ordner = new TempOrdner();
        var a = SpielMitFigur(ordner.Pfad);
        var spiel = a.Spiel!;
        var f = new KameraFuehrung(spiel);
        var ansagen = new List<string>();
        f.IchAnsage += (_, text) => ansagen.Add(text);
        var soll = SpielKamera.Draussen(spiel.FigurX, spiel.FigurZ, spiel.Szene.Breite, spiel.Szene.Tiefe);
        var ich = new IchSicht();
        for (var i = 0; i < 12; i++)
        {
            f.Mausrad(1);
            Kamerabedienung.Mausrad(soll, 1);
            f.Takt(0.05);
            ich.Takt(soll, spiel, 0.05f);
            GleicheLage(soll, f.Aktuell);
        }
        for (var i = 0; i < 30; i++)
        {
            f.Takt(1 / 30.0);
            ich.Takt(soll, spiel, 1 / 30f);
        }
        GleicheLage(soll, f.Aktuell);
        Assert.True(f.Aktuell.Ich);
        Assert.True(f.IchAn);
        Assert.Contains(ansagen, t => t.StartsWith(SpielProbeTexte.IchSichtAn, StringComparison.Ordinal));
        // Taste I schaltet wieder aus (weich zurueck)
        Assert.True(f.Taste("I"));
        for (var i = 0; i < 40; i++)
        {
            f.Takt(1 / 30.0);
        }
        Assert.Equal(0f, f.Aktuell.IchAnteil);
    }

    /// <summary>
    /// Handy: rechter Stick dreht und neigt wie die rechte Maustaste (Sticks.Drehen je Sekunde), zwei Finger zoomen/drehen/neigen
    /// wie <c>Kamerabedienung.ZweiFinger</c>, der linke Stick gibt die Gehrichtung; ein Tipp ohne Ziehen ist ein Antippen.
    /// </summary>
    [Fact]
    public void Finger_UndSticks_WieDieApp()
    {
        using var ordner = new TempOrdner();
        var a = SpielMitFigur(ordner.Pfad);
        var spiel = a.Spiel!;
        var f = new KameraFuehrung(spiel) { Breite = 800, Hoehe = 400 };
        var soll = SpielKamera.Draussen(spiel.FigurX, spiel.FigurZ, spiel.Szene.Breite, spiel.Szene.Tiefe);
        var sticks = new Sticks();
        var bereich = new Sticks.Bereich(800, 400, 0, 0);
        // rechter Stick: Daumen unten rechts, 40 Punkte nach rechts gezogen, eine Sekunde gehalten
        f.FingerAuf(1, 600, 350);
        f.FingerBewegt(1, 640, 345);
        Assert.True(sticks.Druecken(1, 600, 350, bereich));
        Assert.NotNull(sticks.Bewegen(1, 640, 345));
        Assert.NotNull(f.StickZustand.Rechts);
        for (var i = 0; i < 30; i++)
        {
            f.Takt(1 / 30.0);
            var (dx, dy) = Empfindlichkeit.Umsehen(sticks.Drehen(1 / 30.0));
            Kamerabedienung.RechteMaus(soll, true, new Kameragriff.Schritt(Kameragriff.Art.Drehen, Dy: dy, Grad: (float)dx * Kameragriff.GradJePunkt));
        }
        GleicheLage(soll, f.Aktuell);
        Assert.NotEqual(0f, f.Aktuell.Drehung);
        Assert.False(f.FingerAb(1, 640, 345));
        // linker Stick: nach oben = vorwaerts
        f.FingerAuf(2, 100, 350);
        f.FingerBewegt(2, 100, 300);
        var (vor, seit) = f.StickGehen(1 / 30.0);
        Assert.True(vor > 0.5);
        Assert.Equal(0, seit, 3);
        Assert.False(f.FingerAb(2, 100, 300));
        Assert.Equal((0.0, 0.0), f.StickGehen(1 / 30.0));
        // zwei Finger oben: auseinander (naeher), Linie gedreht, gemeinsam nach oben (steiler)
        f.FingerAuf(3, 300, 100);
        f.FingerAuf(4, 500, 100);
        f.FingerBewegt(4, 540, 80);
        var faktor = Math.Sqrt((240.0 * 240) + (20 * 20)) / 200;
        var dreh = Math.Atan2(-20, 240) * 180 / Math.PI;
        Kamerabedienung.ZweiFinger(soll, true, faktor, dreh, -10);
        GleicheLage(soll, f.Aktuell);
        Assert.False(f.FingerAb(4, 540, 80));
        Assert.False(f.FingerAb(3, 300, 100));
    }

    /// <summary>Antippen: dasselbe Ziel wie die App (Haus getroffen = Weg zum Ort, sonst genauer Bodenpunkt), danach geht die Figur.</summary>
    [Fact]
    public void Tippen_GleichesZielWieDieApp()
    {
        using var ordnerA = new TempOrdner();
        using var ordnerB = new TempOrdner();
        var a = SpielMitFigur(ordnerA.Pfad).Spiel!;
        var b = SpielMitFigur(ordnerB.Pfad).Spiel!;
        var f = new KameraFuehrung(a) { Breite = 1280, Hoehe = 720 };
        var k = SpielKamera.Draussen(b.FigurX, b.FigurZ, b.Szene.Breite, b.Szene.Tiefe);
        k.ZielY = b.Szene.Gelaende is null ? 0f : b.Szene.BodenHoehe(b.FigurX, b.FigurZ);
        // Klick ohne Ziehen etwas unterhalb der Mitte (vor der Figur)
        f.MausDruecken(false, 700, 500);
        Assert.True(f.MausLos(false, 702, 501));
        if (k.Strahl(702, 501, 1280, 720) is { } s && b.Szene.OrtBei(s.Start, s.Richtung) is { } ort)
        {
            b.GeheZu(ort.Id);
        }
        else if (k.Boden(702, 501, 1280, 720, b.Szene.Gelaende is null ? null : b.Szene.BodenHoehe) is { } p)
        {
            b.GeheZu(p.X, p.Y);
        }
        Assert.Equal(b.Geht, a.Geht);
        Assert.True(a.Geht);
        for (var i = 0; i < 300 && (a.Geht || b.Geht); i++)
        {
            a.Fortschreiten(1 / 30.0);
            b.Fortschreiten(1 / 30.0);
        }
        Assert.Equal(b.FigurX, a.FigurX, 4);
        Assert.Equal(b.FigurZ, a.FigurZ, 4);
    }

    /// <summary>Die Kamera folgt der gehenden Figur weich und bleibt nach der Ankunft auf ihr stehen (wie die App).</summary>
    [Fact]
    public void Folgen_KameraBleibtBeiDerFigur()
    {
        using var ordner = new TempOrdner();
        var spiel = SpielMitFigur(ordner.Pfad).Spiel!;
        var f = new KameraFuehrung(spiel);
        f.MausDruecken(false, 640, 600);
        f.MausLos(false, 640, 600);
        Assert.True(spiel.Geht);
        for (var i = 0; i < 600 && spiel.Geht; i++)
        {
            spiel.Fortschreiten(1 / 30.0);
            f.Takt(1 / 30.0);
        }
        for (var i = 0; i < 60; i++)
        {
            f.Takt(1 / 30.0);
        }
        Assert.Equal(spiel.FigurX, f.Aktuell.ZielX, 1);
        Assert.Equal(spiel.FigurZ, f.Aktuell.ZielZ, 1);
    }

    /// <summary>Godot-Tasten heissen wie die Avalonia-Tasten der Tastenbelegung (alle Kamera-Tasten der Standardbelegung).</summary>
    [Theory]
    [InlineData("Q", "Q")]
    [InlineData("I", "I")]
    [InlineData("5", "D5")]
    [InlineData("Kp 7", "NumPad7")]
    [InlineData("Equal", "OemPlus")]
    [InlineData("Plus", "OemPlus")]
    [InlineData("Minus", "OemMinus")]
    [InlineData("Kp Add", "Add")]
    [InlineData("Kp Subtract", "Subtract")]
    [InlineData("Enter", "Enter")]
    [InlineData("F11", "F11")]
    [InlineData("Left", "Left")]
    public void Tasten_WieAvalonia(string godot, string avalonia) => Assert.Equal(avalonia, KameraTasten.Name(godot));

    [Fact]
    public void Tasten_AlleKameraAufgabenErreichbar()
    {
        string[] godot = ["Q", "E", "R", "G", "I", "Equal", "Minus", "Kp Add", "Kp Subtract", "Enter", "Left", "Right", "Up", "Down"];
        var aufgaben = godot.Select(t => Tastenbelegung.Aktuell.AufgabeFuer(KameraTasten.Name(t)!)).ToHashSet();
        foreach (var a in new[] { Tastenbelegung.DrehLinks, Tastenbelegung.DrehRechts, Tastenbelegung.Steiler, Tastenbelegung.Flacher,
            Tastenbelegung.IchSicht, Tastenbelegung.Naeher, Tastenbelegung.Weiter, Tastenbelegung.Hinein, Tastenbelegung.Links,
            Tastenbelegung.Rechts, Tastenbelegung.Hoch, Tastenbelegung.Runter })
        {
            Assert.Contains(a, aufgaben);
        }
        Assert.Null(KameraTasten.Name("Shift"));
    }

    /// <summary>
    /// Fund K3 (Meldung GP-57, Weisung GP-67): nach dem Betreten steht die Kamera wie in der App (<c>StadtFlaeche.InnenNeu</c>,
    /// <see cref="SpielKamera.Drinnen"/>) auf der Mitte des Raums, Werte der App aus GP-57 (x/z auf 0,05); der Sprung der Figur an
    /// den Eingang ist kein Gehen. Abstand, Neigung und Drehung wie die neue Innenkamera. Danach folgt sie der gehenden Figur.
    /// </summary>
    [Theory]
    [InlineData("bitweiche", 15f, 8.5f)]
    [InlineData("Talheim", 15f, 8.3f)]
    [InlineData("moebelhaus", 14f, 7.5f)]
    [InlineData("amt", 9f, 6f)]
    [InlineData("zuhause", 6.5f, 5.35f)]
    public void Betreten_KameraAufDerRaummitteWieDieApp(string ort, float appX, float appZ)
    {
        using var ordner = new TempOrdner();
        var a = SpielMitFigur(ordner.Pfad);
        var spiel = a.Spiel!;
        var f = new KameraFuehrung(spiel) { Breite = 1280, Hoehe = 800 };
        var id = spiel.Szene.Orte.Single(o => o.Id == ort || o.Name.Contains(ort, StringComparison.Ordinal)).Id;
        if (spiel.Jetzt.Ort != id)
        {
            Assert.Equal(StadtGrund.Ok, spiel.GeheZu(id));
        }
        for (var i = 0; i < 30 * 200 && spiel.Geht; i++)
        {
            spiel.Fortschreiten(1 / 30.0);
            f.Takt(1 / 30.0);
        }
        // Nachlauf nach dem Gehen abwarten (die App folgt danach nicht mehr)
        for (var i = 0; i < 30 * 3; i++)
        {
            f.Takt(1 / 30.0);
        }
        // geschlossen (Spielbeginn 8 Uhr): wie in der App vor der Tuer bis zur Oeffnung warten
        Assert.True(spiel.Betreten() || (spiel.Warten() == StadtGrund.Ok && spiel.Betreten()), "nicht betreten: " + id);
        var innen = spiel.Innen!;
        Assert.True(Math.Abs(spiel.FigurX - appX) + Math.Abs(spiel.FigurZ - appZ) > 0.5f, "Figur steht schon in der Mitte, Test ohne Aussage");
        for (var i = 0; i < 30 * 3; i++)
        {
            f.Takt(1 / 30.0);
        }
        var soll = SpielKamera.Drinnen(innen.Breite, innen.Tiefe, true);
        Assert.InRange(f.Aktuell.ZielX, appX - 0.05f, appX + 0.05f);
        Assert.InRange(f.Aktuell.ZielZ, appZ - 0.05f, appZ + 0.05f);
        Assert.Equal(soll.Abstand, f.Aktuell.Abstand, 3);
        Assert.Equal(soll.Neigung, f.Aktuell.Neigung, 3);
        Assert.Equal(soll.Drehung, f.Aktuell.Drehung, 3);
        // danach folgt sie der gehenden Figur wie in der App (Kamera.Folgen)
        var vorher = (f.Aktuell.ZielX, f.Aktuell.ZielZ);
        var ziel = (X: innen.Breite / 2, Z: innen.Tiefe - 1.5f);
        if (spiel.GeheZu((double)ziel.X, ziel.Z))
        {
            for (var i = 0; i < 30 && spiel.Geht; i++)
            {
                spiel.Fortschreiten(1 / 30.0);
                f.Takt(1 / 30.0);
            }
            Assert.NotEqual(vorher, (f.Aktuell.ZielX, f.Aktuell.ZielZ));
        }
    }

    /// <summary>
    /// Bereich der Sticks vom HUD (wie <c>StadtFlaeche.StickBereich</c>): in der Sperre der Haltungs-Knoepfe setzt kein Daumen einen
    /// Stick (wie <see cref="Sticks.Druecken"/> der App mit demselben Bereich); daneben schon.
    /// </summary>
    [Fact]
    public void StickBereich_VorgabeDesHud_GiltWieInDerApp()
    {
        using var ordner = new TempOrdner();
        var a = SpielMitFigur(ordner.Pfad);
        var f = new KameraFuehrung(a.Spiel!) { Breite = 800, Hoehe = 400 };
        var bereich = new Sticks.Bereich(800, 400, 0, 0) { Sperre = (560, 300, 680, 400) };
        f.StickBereichVorgabe = bereich;
        Assert.Equal(bereich, f.StickBereich);
        Assert.False(new Sticks().Druecken(1, 600, 350, bereich));
        f.FingerAuf(1, 600, 350);
        f.FingerBewegt(1, 640, 345);
        Assert.Null(f.StickZustand.Rechts);
        f.FingerAlleLos();
        Assert.True(new Sticks().Druecken(2, 740, 350, bereich));
        f.FingerAuf(2, 740, 350);
        f.FingerBewegt(2, 770, 345);
        Assert.NotNull(f.StickZustand.Rechts);
        f.FingerAlleLos();
        f.StickBereichVorgabe = null;
        Assert.Equal(new Sticks.Bereich(800, 400, 0, 0), f.StickBereich);
    }

    /// <summary>
    /// Weisung GP-83 (Meldung GP-71 Frage 1 = a): "F: Hineingehen" direkt nach der Ankunft wie die App: die Kamera folgt nach dem Gehen
    /// noch <see cref="KameraFuehrung.NachlaufSekunden"/> der Figur (<c>StadtFlaeche.KameraRechnen</c>), auch mit der neuen Innenkamera;
    /// App gemessen zuhause 1,22/6,57 bei Figur 1,10/6,60. Nach 3 s Warten steht sie auf der Raummitte (K3, App 6,5/5,35).
    /// </summary>
    [Theory]
    [InlineData(0.0, false)]
    [InlineData(3.0, true)]
    public void HandlungHineingehen_NachlaufWieDieApp(double warten, bool mitte)
    {
        using var ordner = new TempOrdner();
        var a = SpielMitFigur(ordner.Pfad);
        var spiel = a.Spiel!;
        var f = new KameraFuehrung(spiel) { Breite = 1280, Hoehe = 720 };
        if (spiel.Jetzt.Ort == SpielDaten.OrtZuhause)
        {
            Assert.Equal(StadtGrund.Ok, spiel.GeheZu("bitweiche"));
            spiel.SofortAnkommen();
            for (var i = 0; i < 30 * 3; i++)
            {
                f.Takt(1 / 30.0);
            }
        }
        Assert.Equal(StadtGrund.Ok, spiel.GeheZu(SpielDaten.OrtZuhause));
        for (var i = 0; i < 30 * 200 && spiel.Geht; i++)
        {
            spiel.Fortschreiten(1 / 30.0);
            f.Takt(1 / 30.0);
        }
        for (var i = 0; i < (int)(warten * 30); i++)
        {
            f.Takt(1 / 30.0);
        }
        Assert.True(spiel.Handeln(StadtSpiel.HandlungBetreten));
        for (var i = 0; i < 30 * 3; i++)
        {
            f.Takt(1 / 30.0);
        }
        var innen = spiel.Innen!;
        var k = f.Aktuell;
        if (mitte)
        {
            Assert.Equal(innen.Breite / 2, k.ZielX, 3);
            Assert.Equal(innen.Tiefe / 2, k.ZielZ, 3);
        }
        else
        {
            // auf der Figur wie die App (dort 0,12 neben ihr nach echter Bildzeit), weit weg von der Mitte
            Assert.InRange(Math.Abs(k.ZielX - spiel.FigurX) + Math.Abs(k.ZielZ - spiel.FigurZ), 0f, 0.3f);
            Assert.True(Math.Abs(k.ZielX - (innen.Breite / 2)) > 2f);
        }
    }
}
