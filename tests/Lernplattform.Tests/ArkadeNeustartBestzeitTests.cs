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
    /// Meter hoeher, holt der gespeicherte Lauf es nicht mehr (der Test oben wird rot). Platz 1 der ausgedachten Liste liegt ein gutes Stueck
    /// ueber B: wer fehlerfrei alles holt, kann ihn schlagen.
    /// </summary>
    [Theory]
    [MemberData(nameof(Kennungen))]
    public void Gegenprobe_OhneSammelnNichtAlles_VersetztNichtGeholt_PlatzEinsErreichbar(string kennung)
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
        var liste = ArkadeBestenliste.Neu(B.Von(kennung), ArkadeWertung.Zeit);
        Assert.Equal(1, liste.PlatzFuer(B.Von(kennung)));
        Assert.Equal(B.Von(kennung) * 1.25, liste.Eintraege[0].Wert, 6);
    }

    /// <summary>
    /// Weisung ARK-47: die Tafel sagt nie „33 von 32“. Zellen aus der Truhe stehen extra dabei; die Zahl der Zellen im Level ist nie groesser als ihre
    /// Gesamtzahl. Gegenprobe: die Summe aller Zellen ist in Leveln mit Truhe groesser als die Gesamtzahl der im Level liegenden.
    /// </summary>
    [Theory]
    [MemberData(nameof(Kennungen))]
    public void Zellen_NieMehrAlsImLevel_TruheExtra(string kennung)
    {
        var level = Laden(kennung);
        var l = new Lauf(level, W);
        ArkadeNeustartSuche.Abspielen(l, File.ReadAllText(Path.Combine(Daten, kennung + "_komplett.txt")));
        Assert.InRange(l.ZellenImLevel, 0, l.ZellenOrte.Count);
        Assert.StartsWith($"Stromzellen {l.ZellenImLevel} von {l.ZellenOrte.Count}", l.ZellenZeile);
        var truhe = l.AnzahlZellen - l.ZellenImLevel;
        if (truhe > 0)
        {
            Assert.EndsWith($" + {truhe} aus der Truhe", l.ZellenZeile);
        }
        else
        {
            Assert.DoesNotContain("Truhe", l.ZellenZeile, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void Zellen_Gegenprobe_MitTruheMehrAlsImLevel()
    {
        var l = new Lauf(Laden("1-1"), W);
        ArkadeNeustartSuche.Abspielen(l, File.ReadAllText(Path.Combine(Daten, "1-1_komplett.txt")));
        Assert.True(l.AnzahlZellen > l.ZellenImLevel, "Truhe nicht geoeffnet");
        Assert.Equal(10, l.AnzahlZellen - l.ZellenImLevel);
        Assert.DoesNotContain($"{l.AnzahlZellen} von", l.ZellenZeile, StringComparison.Ordinal);
    }

    [Fact]
    public void Durchlauf_IstDieSummeOhneBonus_UndJedesLevelHatEinB()
    {
        Assert.Equal(Folge.MitBonus.Order(), B.Level.Keys.Order());
        Assert.Equal(Folge.Alle.Sum(B.Von), B.Durchlauf(Folge), 9);
        Assert.DoesNotContain(Folge.Alle, k => k.Contains("Bonus", StringComparison.Ordinal));
        Assert.Throws<KeyNotFoundException>(() => B.Von("9-9"));
    }
}
