using Lernplattform.GodotSpiel.Arkade.Jumprun;
using Lernplattform.GodotTeil;

namespace Lernplattform.Tests;

/// <summary>
/// Weisung ARK-39, Automatenspiel „Neustart“: der Bestwert B je Level ist belegt. Je Level gibt es einen gespeicherten Lauf
/// (<c>Testdaten/arkade_neustart/&lt;level&gt;_komplett.txt</c>), der ohne Treffer und Absturz alle Tablets und das Wissen holt und den Hauptschalter
/// erreicht; seine Zeit ist genau das B in <c>bestwerte.json</c>. Aendert sich ein Level, wird der Test rot, bis B neu gesucht ist.
/// </summary>
public sealed class ArkadeNeustartBestzeitTests
{
    private static readonly string Ordner = Path.Combine(Pfade.Wurzel, "arkade", "arkade_neustart");
    private static readonly string Daten = Path.Combine(Pfade.Wurzel, "tests", "Lernplattform.Tests", "Testdaten", "arkade_neustart");
    private static readonly Werte W = Werte.Lesen(File.ReadAllText(Path.Combine(Ordner, "werte.json")));
    private static readonly Reihe Folge = Reihe.Lesen(File.ReadAllText(Path.Combine(Ordner, "level", "reihe.json")));
    private static readonly Texte Woerter = Texte.Lesen(File.ReadAllText(Path.Combine(Ordner, "texte.json")));
    private static readonly Bestwerte B = Bestwerte.Lesen(File.ReadAllText(Path.Combine(Ordner, "bestwerte.json")));
    private static readonly Bestwerte Eins = Bestwerte.Lesen(File.ReadAllText(Path.Combine(Ordner, "platz1.json")));

    public static TheoryData<string> Kennungen => [.. Folge.MitBonus];

    private static Level Laden(string k) => Woerter.Einsetzen(k, Level.Lesen(File.ReadAllText(Path.Combine(Ordner, "level", k + ".json"))));

    private static IEnumerable<int> Sammelstuecke(Level l) => l.Dinge.Select((d, i) => (d, i)).Where(x => x.d.Art is "karte" or "wissen").Select(x => x.i);

    [Theory]
    [MemberData(nameof(Kennungen))]
    public void Bestwert_IstDieZeitDesKomplettenLaufs(string kennung)
    {
        var level = Laden(kennung);
        var l = new Lauf(level, W);
        ArkadeNeustartSuche.Abspielen(l, File.ReadAllText(Path.Combine(Daten, kennung + "_komplett.txt")));
        Assert.True(l.Geschafft, $"stehen geblieben bei x {l.X}");
        Assert.Equal((0, 0), (l.Treffer, l.Stuerze));
        Assert.All(Sammelstuecke(level), i => Assert.True(l.DingFertig[i], $"{level.Dinge[i].Art} bei x {level.Dinge[i].X} fehlt"));
        Assert.Equal(B.Von(kennung), l.Zeit, 3);
    }

    /// <summary>
    /// Gegenproben: der Lauf ohne Sammeln (Testdaten <c>_mit</c>) holt nicht alles und zaehlt darum nicht als Bestwert; liegt ein Sammelstueck acht
    /// Meter hoeher, holt der gespeicherte Lauf es nicht mehr (der Test oben wird rot).
    /// </summary>
    [Theory]
    [MemberData(nameof(Kennungen))]
    public void Gegenprobe_OhneSammelnNichtAlles_VersetztNichtGeholt(string kennung)
    {
        var level = Laden(kennung);
        var l = new Lauf(level, W);
        ArkadeNeustartSuche.Abspielen(l, File.ReadAllText(Path.Combine(Daten, kennung + "_mit.txt")));
        Assert.True(l.Geschafft);
        if (Sammelstuecke(level).Count() > 1)
        {
            Assert.False(Sammelstuecke(level).All(i => l.DingFertig[i]), "der Lauf ohne Sammeln holt schon alles");
        }
        var erstes = Sammelstuecke(level).First();
        var versetzt = level with { Dinge = [.. level.Dinge.Select((d, i) => i == erstes ? d with { Y = d.Y + 8 } : d)] };
        var v = new Lauf(versetzt, W);
        ArkadeNeustartSuche.Abspielen(v, File.ReadAllText(Path.Combine(Daten, kennung + "_komplett.txt")));
        Assert.False(v.DingFertig[erstes], "versetzt und trotzdem geholt");
    }

    /// <summary>
    /// Weisung ARK-87: ein gleich guter Lauf wie der gespielte (angezeigte Sekunde, auch ganz an ihrem Ende) erreicht Platz 1, die naechste Sekunde
    /// nicht mehr; Platz 10 ist das Doppelte, jeder Platz um denselben Faktor laenger. Gegenprobe: mit den gemeinsamen Faktoren und B waere er es nicht.
    /// </summary>
    [Theory]
    [MemberData(nameof(Kennungen))]
    public void PlatzEins_IstDieGespielteZeit_PlatzZehnDasDoppelte(string kennung)
    {
        var p = Eins.Von(kennung);
        var liste = ArkadeBestenliste.Neu(p, ArkadeWertung.Zeit, Bestwerte.Platzfaktoren);
        Assert.Equal(1, liste.PlatzFuer(Math.Floor(p) + 0.99));
        Assert.Equal(2, liste.PlatzFuer(Math.Floor(p) + 1));
        Assert.Equal(p * 2, liste.Eintraege[^1].Wert, 6);
        Assert.All(liste.Eintraege.Zip(liste.Eintraege.Skip(1)), e => Assert.Equal(Math.Pow(2, 1 / 9.0), e.Second.Wert / e.First.Wert, 6));
        Assert.True(B.Von(kennung) < p, "ein fehlerfreier Lauf mit allem muss Platz 1 schlagen koennen");
        Assert.NotEqual(1, ArkadeBestenliste.Neu(B.Von(kennung), ArkadeWertung.Zeit).PlatzFuer(Math.Floor(p)));
    }

    /// <summary>Gesamtliste aus denselben Werten; jedes Level hat eine Zeit fuer Platz 1.</summary>
    [Fact]
    public void PlatzEins_JedesLevel_GesamtlisteIstDieSumme()
    {
        Assert.Equal(Folge.MitBonus.Order(), Eins.Level.Keys.Order());
        var liste = ArkadeBestenliste.Neu(Eins.Gesamt(Folge), ArkadeWertung.Zeit, Bestwerte.Platzfaktoren);
        Assert.Equal(Folge.MitBonus.Sum(Eins.Von), liste.Eintraege[0].Wert, 6);
        Assert.Equal(1, liste.PlatzFuer(Folge.MitBonus.Sum(k => Math.Floor(Eins.Von(k)))));
    }

    [Fact]
    public void Durchlauf_IstDieSummeOhneBonus_UndJedesLevelHatEinB()
    {
        Assert.Equal(Folge.MitBonus.Order(), B.Level.Keys.Order());
        Assert.Equal(Folge.Alle.Sum(B.Von), B.Durchlauf(Folge), 9);
        Assert.DoesNotContain(Folge.Alle, k => k.Contains("Bonus", StringComparison.Ordinal));
        Assert.Throws<KeyNotFoundException>(() => B.Von("9-9"));
    }

    /// <summary>
    /// Weisung ARK-47 (Frage 2 a): auf der Ende-Tafel zaehlt die Zahl vor „von“ nur die Zellen, die im Level liegen, nie mehr als dort liegen; die
    /// Zellen aus der Truhe stehen dahinter. In jedem kompletten Lauf. Gegenprobe: mit einer Truhe zaehlt der Lauf mehr Zellen, als im Level liegen
    /// (so stand frueher „Stromzellen 33 von 32“), die Zeile aber nicht.
    /// </summary>
    [Theory]
    [MemberData(nameof(Kennungen))]
    public void Zellenzeile_NieMehrAlsImLevel(string kennung)
    {
        var l = new Lauf(Laden(kennung), W);
        ArkadeNeustartSuche.Abspielen(l, File.ReadAllText(Path.Combine(Daten, kennung + "_komplett.txt")));
        Assert.InRange(l.AnzahlZellen - l.AusTruhen, 0, l.ZellenOrte.Count);
        Assert.StartsWith($"Stromzellen {l.AnzahlZellen - l.AusTruhen} von {l.ZellenOrte.Count}", l.ZellenZeile, StringComparison.Ordinal);
    }

    [Fact]
    public void Zellenzeile_Gegenprobe_TruheZaehltExtra()
    {
        var level = Laden("1-1") with
        {
            StartX = 1, StartY = 0, Boeden = [new(-10, 30, 0)], Platten = [], Kisten = [], Sperren = [], Bahnen = [], Baender = [], Pressen = [], Gegner = [],
            Luefter = [], Winde = [], Daempfe = [], Sprueche = [], Schilder = [], Zellen = [new(3, 0.8f, 3)], Dinge = [new("truhe", 7, 0), new("schalter", 25, 0)],
        };
        var l = new Lauf(level, W);
        for (var i = 0; i < 600 && l.X < 7; i++)
        {
            l.Schritt(new(1, false, false, false, false, false));
        }
        for (var i = 0; i < 4; i++)
        {
            l.Schritt(new(0, false, false, false, i == 2, false));
        }
        Assert.Equal((13, 10, 3), (l.AnzahlZellen, l.AusTruhen, l.ZellenOrte.Count));
        Assert.True(l.AnzahlZellen > l.ZellenOrte.Count, "Gegenprobe: ohne die Truhe waere der Fund nicht zu sehen");
        Assert.Equal("Stromzellen 3 von 3, dazu 10 aus der Truhe", l.ZellenZeile);
    }
}
