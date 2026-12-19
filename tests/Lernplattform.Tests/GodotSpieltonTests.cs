using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Ton;
using Lernplattform.GodotTeil;

namespace Lernplattform.Tests;

/// <summary>
/// Umstieg Godot (Weisung GU-02, Luecke L3): Ton und Musik im Godot-Teil. Geprueft mit einer Probe-Ausgabe (kein Geraet): Einzeltoene
/// je Anlass, Schleifen der Stadt nur draussen, innen still, Hintergrund haelt an und setzt fort, Gesamt 0 = nichts, LERNPLATTFORM_TON=aus
/// still (nur gezaehlt), Vogelrufe nicht im Winter, alle Ton-Dateien der App lesbar wie im Godot-Teil (eingebettet unter toene/), und der
/// Puffer wird nur bis zum Ziel gefuellt. Gegenproben je Fall (innen keine Schleife, still keine Stimme).
/// </summary>
public sealed class GodotSpieltonTests
{
    private sealed class Probe : ITonausgabe
    {
        public int Starts;
        public int Halte;

        public string Name => "Probe";

        public void Starten(Mischer mischer) => Starts++;

        public void Anhalten() => Halte++;

        public void Dispose()
        {
        }
    }

    private static Dictionary<string, List<TonDaten>> Toene()
    {
        var eins = new TonDaten(Tondekoder.Sinus(440, 0.5, Mischer.Rate), Mischer.Rate);
        var t = new Dictionary<string, List<TonDaten>>(StringComparer.Ordinal);
        foreach (var s in new[] { "schritt_concrete", Tonplan.StadtGrundSchluessel, Tonplan.StadtGrundWinter, Tonplan.FlussSchluessel, "tuer_auf", "vogelruf" })
        {
            t[s] = [eins];
        }
        return t;
    }

    private static (Spielton Ton, Probe Ausgabe) Neu(string? schalter = null, int gesamt = 80)
    {
        var p = new Probe();
        var ton = new Spielton(() => p, Toene, schalter: schalter, zufall: new Random(1));
        ton.Regler(new TonWerte(gesamt, 50, 80, TonEinstellungen.Innen));
        return (ton, p);
    }

    private static Stadtlage Lage(float fluss = 0.5f) => new(fluss, true, []);

    [Fact]
    public async Task Draussen_Schleifen_Innen_Still()
    {
        var (ton, p) = Neu();
        ton.Betreten(Jahreszeit.Sommer, 0);
        await ton.Bereit.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
        Assert.True(ton.Laeuft);
        Assert.Equal(2, p.Starts); // Tonwahl.Oeffnen startet einmal zur Probe, Betreten dann wirklich
        ton.Takt(false, Lage(), 0.1);
        Assert.Equal(2, ton.Mischer.Stimmen); // Grundklang + Fluss
        Assert.Equal(1, ton.Anlaesse[Tonplan.StadtGrundSchluessel]);
        ton.Takt(true, Lage(), 0.2);
        // ausgeblendet wird weich (etwa 20 ms): nach 0,1 s Ausgabe ist nichts mehr da
        ton.Mischer.Fuellen(new float[Mischer.Rate / 10 * 2], 2);
        Assert.Equal(0, ton.Mischer.Stimmen);
        ton.Anlass(new Tonanlass(Anlass.TuerAuf));
        Assert.Equal(1, ton.Mischer.Stimmen);
        Assert.Equal(1, ton.Gespielt["tuer_auf"]);
    }

    [Fact]
    public async Task Schritt_Hintergrund_Verlassen()
    {
        var (ton, p) = Neu();
        ton.Betreten(Jahreszeit.Sommer, 0);
        await ton.Bereit.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
        ton.Anlass(new Tonanlass(Anlass.Schritt, Untergrund.Stein));
        Assert.Equal(1, ton.Mischer.Stimmen);
        ton.Hintergrund(true);
        Assert.False(ton.Laeuft);
        Assert.True(p.Halte >= 2);
        // im Hintergrund bleibt alles im Mischer stehen (weiter an derselben Stelle)
        Assert.Equal(1, ton.Mischer.Stimmen);
        ton.Anlass(new Tonanlass(Anlass.Schritt, Untergrund.Stein));
        Assert.Equal(1, ton.Mischer.Stimmen);
        ton.Hintergrund(false);
        Assert.True(ton.Laeuft);
        Assert.Equal(1, ton.Wiederanlaeufe);
        ton.Verlassen();
        Assert.Equal(0, ton.Mischer.Stimmen);
        Assert.False(ton.Laeuft);
    }

    [Fact]
    public void Still_NurGezaehlt_Gegenprobe()
    {
        var (aus, p) = Neu(schalter: "aus");
        aus.Betreten(Jahreszeit.Sommer, 0);
        aus.Takt(false, Lage(), 0.1);
        aus.Anlass(new Tonanlass(Anlass.TuerAuf));
        Assert.True(aus.Still);
        Assert.Equal(0, p.Starts);
        Assert.Equal(0, aus.Mischer.Stimmen);
        Assert.Equal(1, aus.Anlaesse["tuer_auf"]);
        var (null0, _) = Neu(gesamt: 0);
        null0.Betreten(Jahreszeit.Sommer, 0);
        null0.Anlass(new Tonanlass(Anlass.TuerAuf));
        Assert.False(null0.Laeuft);
        Assert.Equal(0, null0.Mischer.Stimmen);
        Assert.False(null0.Gespielt.ContainsKey("tuer_auf"));
    }

    [Fact]
    public async Task Vogelrufe_JeJahreszeit_ImWinterKeine()
    {
        var (sommer, _) = Neu();
        sommer.Betreten(Jahreszeit.Sommer, 0);
        await sommer.Bereit.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
        sommer.Takt(false, Lage(), 0);
        for (var s = 0; s <= 200; s++)
        {
            sommer.Takt(false, Lage(), s);
            sommer.Pflege(s);
        }
        Assert.True(sommer.Anlaesse.GetValueOrDefault("vogelruf") > 0);
        var (winter, _) = Neu();
        winter.Betreten(Jahreszeit.Winter, 0);
        await winter.Bereit.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
        for (var s = 0; s <= 200; s++)
        {
            winter.Takt(false, Lage(), s);
            winter.Pflege(s);
        }
        Assert.False(winter.Anlaesse.ContainsKey("vogelruf"));
        Assert.Equal(1, winter.Anlaesse[Tonplan.StadtGrundWinter]);
    }

    [Fact]
    public void ToeneDerApp_AlleLesbar_WieImGodotTeil()
    {
        var ordner = Path.Combine(Pfade.Wurzel, "src", "Lernplattform.App", "Assets", "Toene");
        var toene = TonGodot.Lesen(name => name.StartsWith(TonGodot.Vorsilbe, StringComparison.Ordinal)
            && File.Exists(Path.Combine(ordner, name[TonGodot.Vorsilbe.Length..])) ? File.ReadAllBytes(Path.Combine(ordner, name[TonGodot.Vorsilbe.Length..])) : null);
        var dateien = Directory.GetFiles(ordner, "*.ogg").Length;
        Assert.Equal(dateien, toene.Values.Sum(l => l.Count));
        Assert.Contains(Tonplan.StadtGrundSchluessel, toene.Keys);
        Assert.Contains(Tonplan.FlussSchluessel, toene.Keys);
        var csproj = File.ReadAllText(Path.Combine(Pfade.Wurzel, "src", "Lernplattform.Godot", "Lernplattform.Godot.csproj"));
        Assert.Contains("Assets\\Toene\\*.*\" LogicalName=\"toene/%(Filename)%(Extension)\"", csproj, StringComparison.Ordinal);
        Assert.Empty(TonGodot.Lesen(_ => null));
    }

    [Fact]
    public void Nachfuellen_BisZiel()
    {
        Assert.Equal(3528, TonGodot.Nachfuellen(22050, 22050, 3528));
        Assert.Equal(0, TonGodot.Nachfuellen(10000, 22050, 3528));
        Assert.Equal(528, TonGodot.Nachfuellen(19050, 22050, 3528));
        Assert.Equal(0, TonGodot.Nachfuellen(100, 22050, 3528));
        Assert.Equal(50, TonGodot.Nachfuellen(50, 50, 3528));
    }
}
