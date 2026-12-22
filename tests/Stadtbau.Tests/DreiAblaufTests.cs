using System.Numerics;
using System.Text.RegularExpressions;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Stadtbau;
using Stadtbau.Core;
using Xunit;
using static Lernplattform.Core.Spiel.SpielDaten;

namespace Stadtbau.Tests;

/// <summary>
/// S 0.83.0 Schritt 1 (Weisung P12-999): die Auswertung von Maus und Finger in 3D steht ohne Oberflaeche in <see cref="DreiAblauf"/>
/// (alte 3D-Ansicht und Godot-Werkzeug rufen dieselbe). Je Geste: dieselbe Stadt wie der Schritt ueber <see cref="AussenAblauf"/> an der
/// Bodenstelle unter dem Bildpunkt (bytegleich), Gegenprobe mit anderem Bildpunkt. Kamera-Gesten aendern die Stadt nie. Dazu der
/// Waechter, dass die alte 3D-Ebene keine Gesten mehr selbst auswertet (mit Gegenprobe).
/// </summary>
public class DreiAblaufTests
{
    private static Spieldaten D => Daten.Spiel;

    private static Projekt Leer() => Projekt.Neu("Drei", D, Daten.NeueAblage(), null, (40, 30));

    private static string Text(Projekt p) => PythonJson.Text(p.AussenStand, sortiert: true);

    private sealed class Bild : IDreiBild
    {
        public Kamera? Kamera { get; } = new(20, 15, 30);

        public float Breite => 800;

        public float Hoehe => 600;

        public IReadOnlyList<(Vector3 Min, Vector3 Max)>? Haeuser => null;

        public StadtSzene? Szene => null;

        public int Bilder { get; private set; }

        public void AnfordernBild() => Bilder++;

        public void NeuZeichnen()
        {
        }

        public void FigurTippen(double x, double y) => throw new InvalidOperationException("keine Figur");
    }

    private static (DreiAblauf Drei, Bild Bild, Projekt Projekt) Neu()
    {
        var p = Leer();
        var karte = new AussenAblauf();
        karte.Zeigen(p);
        var b = new Bild();
        return (new DreiAblauf(karte, b), b, p);
    }

    private static void Klick(DreiAblauf d, double x, double y, int klicks = 1)
    {
        d.Druecken(new DreiAblauf.Druck(1, x, y, Maus: true, Klicks: klicks));
        d.Loslassen(1, x, y);
    }

    /// <summary>Derselbe Schritt direkt ueber den Ablauf der Karte an der Bodenstelle unter dem Bildpunkt.</summary>
    private static string Direkt(double x, double y, Action<AussenAblauf, Vector2> schritt, Action<AussenAblauf>? vorher = null)
    {
        var (d, _, p) = Neu();
        vorher?.Invoke(d.Karte);
        var b = d.BodenAn(new Punkt(x, y)) ?? throw new InvalidOperationException("kein Boden");
        schritt(d.Karte, b);
        return Text(p);
    }

    [Fact]
    public void Setzen_Klick_GleichDemSchrittAmBoden()
    {
        var (d, _, p) = Neu();
        d.Karte.SetzenArt = AussenArt.Baum;
        d.Bewegen(1, 410, 290, maus: true);
        Assert.True(d.SchattenDa);
        Klick(d, 410, 290);
        var soll = Direkt(410, 290, (k, b) => k.SetzenAn(b.X, b.Y), k => k.SetzenArt = AussenArt.Baum);
        Assert.Equal(soll, Text(p));
        // Gegenprobe: an anderer Stelle gesetzt ist es eine andere Stadt
        Assert.NotEqual(Direkt(300, 250, (k, b) => k.SetzenAn(b.X, b.Y), k => k.SetzenArt = AussenArt.Baum), Text(p));
    }

    /// <summary>S 0.84.0: die Tasten draussen (Godot-Namen) wirken wie bisher in der 3D-Ansicht; ohne Wirkung = false.</summary>
    [Fact]
    public void Tasten_WirkenDraussenWieBisher()
    {
        var (d, bild, p) = Neu();
        bool Taste(string godot, bool strg = false, bool umschalt = false) => d.Taste(AussenAblauf.TasteAusGodot(godot), strg, umschalt);
        int Baeume() => AussenBearbeitung.Alle(p.AussenStand).Count(z => z.Stelle.Art == AussenArt.Baum);
        // Kamera ohne Auswahl
        var k = bild.Kamera!;
        var (x, abstand, neigung, drehung) = (k.ZielX, k.Abstand, k.Neigung, k.Drehung);
        Assert.True(Taste("Left"));
        Assert.NotEqual(x, k.ZielX);
        Assert.True(Taste("KpAdd"));
        Assert.True(k.Abstand < abstand);
        Assert.True(Taste("Pagedown") && k.Neigung != neigung);
        Assert.True(Taste("Q") && k.Drehung != drehung);
        Assert.False(Taste("I"));
        Assert.False(Taste("Delete"));
        // Setzen, Escape beendet das Setzen, Auswahl schieben, kopieren, loeschen
        d.Karte.SetzenArt = AussenArt.Baum;
        Klick(d, 400, 300);
        Assert.True(Taste("Escape"));
        Assert.Null(d.Karte.SetzenArt);
        var s = AussenBearbeitung.Alle(p.AussenStand).First(z => z.Stelle.Art == AussenArt.Baum);
        d.Karte.Waehlen(s.Stelle);
        (x, var vorher) = (k.ZielX, Text(p));
        Assert.True(Taste("Right"));
        Assert.Equal(x, k.ZielX);
        Assert.NotEqual(vorher, Text(p));
        var zahl = Baeume();
        Assert.True(Taste("D", strg: true));
        Assert.Equal(zahl + 1, Baeume());
        // die Zurueck-Taste von Android (Godot „Back“) loescht nichts, die Ruecktaste schon (Lauf 1714)
        Assert.False(Taste("Back"));
        Assert.Equal(zahl + 1, Baeume());
        Assert.True(Taste("Backspace"));
        Assert.Equal(zahl, Baeume());
        d.Karte.MassbandAn = true;
        Assert.True(Taste("Escape"));
        Assert.False(d.Karte.MassbandAn);
        // das Godot-Fenster gibt draussen jede Taste hierher
        var fenster = File.ReadAllText(Path.Combine(Daten.Wurzel, "src", "Stadtbau.Godot", "src", "Ansicht.Bauen.cs"));
        Assert.Contains("DreiTaste(AussenAblauf.TasteAusGodot(t.Keycode.ToString())", fenster, StringComparison.Ordinal);
        Assert.Contains("_drei.Taste(taste, strg, umschalt)", fenster, StringComparison.Ordinal);
    }

    [Fact]
    public void Ziehen_GewaehltesStueck_GleichVerschieben()
    {
        var (d, _, p) = Neu();
        d.Karte.SetzenArt = AussenArt.Baum;
        Klick(d, 400, 300);
        var mitte = AussenBearbeitung.Alle(p.AussenStand).First(z => z.Stelle.Art == AussenArt.Baum);
        var bp = d.Bildpunkt(mitte.X, mitte.Y)!.Value;
        d.Druecken(new DreiAblauf.Druck(1, bp.X, bp.Y, Maus: true));
        Assert.NotNull(d.Karte.Auswahl);
        d.Bewegen(1, bp.X + 60, bp.Y + 10, maus: true);
        Assert.True(d.SchattenDa);
        d.Loslassen(1, bp.X + 60, bp.Y + 10);
        var a = d.BodenAn(bp)!.Value;
        var z = d.BodenAn(new Punkt(bp.X + 60, bp.Y + 10))!.Value;
        var soll = Direkt(400, 300, (k, b) =>
        {
            var s = k.SetzenAn(b.X, b.Y);
            k.Waehlen(s);
            k.Verschieben(z.X - a.X, z.Y - a.Y);
        }, k => k.SetzenArt = AussenArt.Baum);
        Assert.Equal(soll, Text(p));
        // Gegenprobe: ohne Ziehen bleibt der Baum stehen
        Assert.NotEqual(Direkt(400, 300, (k, b) => k.SetzenAn(b.X, b.Y), k => k.SetzenArt = AussenArt.Baum), Text(p));
    }

    [Fact]
    public void Kamera_Gesten_AendernDieStadtNicht()
    {
        var (d, bild, p) = Neu();
        var vorher = Text(p);
        var k = bild.Kamera!;
        var (drehung, neigung, abstand) = (k.Drehung, k.Neigung, k.Abstand);
        // rechte Maustaste: drehen und kippen
        d.Druecken(new DreiAblauf.Druck(1, 400, 300, Maus: true, Links: false, Rechts: true));
        d.Bewegen(1, 460, 330, maus: true);
        d.Loslassen(1, 460, 330);
        Assert.NotEqual(drehung, k.Drehung);
        Assert.NotEqual(neigung, k.Neigung);
        // zwei Finger auseinander: zoomen
        d.Druecken(new DreiAblauf.Druck(11, 350, 300, Maus: false));
        d.Druecken(new DreiAblauf.Druck(12, 450, 300, Maus: false));
        d.Bewegen(12, 550, 300, maus: false);
        d.Loslassen(12, 550, 300);
        d.Loslassen(11, 350, 300);
        Assert.NotEqual(abstand, k.Abstand);
        // Mausrad
        var a2 = k.Abstand;
        d.Rad(2);
        Assert.NotEqual(a2, k.Abstand);
        Assert.True(bild.Bilder > 0);
        Assert.Equal(vorher, Text(p));
        // Gegenprobe: ein Klick mit Setzen aendert sie
        d.Karte.SetzenArt = AussenArt.Baum;
        Klick(d, 400, 300);
        Assert.NotEqual(vorher, Text(p));
    }

    [Fact]
    public void Massband_ZweiTipps_GleichDemSchrittAmBoden()
    {
        var (d, bild, _) = Neu();
        d.Karte.MassbandAn = true;
        Klick(d, 300, 300);
        Klick(d, 500, 300);
        var a = d.BodenAn(new Punkt(300, 300))!.Value;
        var b = d.BodenAn(new Punkt(500, 300))!.Value;
        var soll = new AussenAblauf();
        soll.Zeigen(Leer());
        soll.MassbandAn = true;
        soll.MassbandTippen(a.X, a.Y, Bauen3D.Greifen(bild.Kamera!.Abstand), dreiD: true);
        soll.MassbandTippen(b.X, b.Y, Bauen3D.Greifen(bild.Kamera!.Abstand), dreiD: true);
        Assert.Equal(soll.MassbandText, d.Karte.MassbandText);
        Assert.NotNull(d.Karte.MassbandText);
        // Gegenprobe: ein anderes Ende misst anders
        var anders = new AussenAblauf();
        anders.Zeigen(Leer());
        anders.MassbandAn = true;
        anders.MassbandTippen(a.X, a.Y, 0.1, dreiD: true);
        anders.MassbandTippen(a.X + 3, a.Y, 0.1, dreiD: true);
        Assert.NotEqual(anders.MassbandText, d.Karte.MassbandText);
    }

    // ---- Waechter: das 3D-Fenster wertet keine Gesten selbst aus ----------------------------------------------------------

    /// <summary>Zeilen, die eine Geste selbst auswerten oder einen Schritt selbst machen; sie stehen nur noch in DreiAblauf.</summary>
    internal static readonly Regex Selbst = new(@"\bFingergeste\.|_geste\.|\b_karte\.(SetzenAn|Verschieben|ZiehenBis|GruppeVerschieben|DrehenUm|PinselZugAnwenden|TuerSetzenAn|ReiheBis)\(", RegexOptions.Compiled);

    [Fact]
    public void DreiEbene_WertetKeineGestenSelbstAus()
    {
        foreach (var f in AblaufTests.GodotQuellen())
        {
            var zeilen = File.ReadAllLines(f).Where(z => !z.TrimStart().StartsWith("//", StringComparison.Ordinal));
            Assert.Empty(zeilen.Where(z => Selbst.IsMatch(z)).Select(z => Path.GetFileName(f) + ": " + z.Trim()));
        }
        // Gegenprobe: genau die Zeilen, die vorher in der Ebene standen, erkennt der Waechter
        Assert.Matches(Selbst, "        Anwenden(_geste.Loslassen(e.Pointer.Id), p);");
        Assert.Matches(Selbst, "            case Fingergeste.Art.StueckFertig when _ziehen:");
        Assert.Matches(Selbst, "                _karte.Verschieben(dx, dy);");
        Assert.DoesNotMatch(Selbst, "        Ablauf.Loslassen(e.Pointer.Id, p.X, p.Y);");
    }
}
