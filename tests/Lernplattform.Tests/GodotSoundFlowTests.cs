using System.Text.RegularExpressions;
using Lernplattform.Core.Spiel.Ton;
using Lernplattform.Spiel;

namespace Lernplattform.Tests;

/// <summary>Tests, die <see cref="Tondekoder.Weitere"/> (prozessweit) setzen, laufen allein.</summary>
[CollectionDefinition("Ton allein", DisableParallelization = true)]
public sealed class TonAlleinSammlung;

/// <summary>
/// Umstieg Godot (Weisung GU-11 Punkt 2, Antwort a): eigene Lieder als MP3 und FLAC im Godot-Teil mit demselben SoundFlow-Leser wie die
/// App (<see cref="SoundFlowLeser"/>, im Godot-Teil ohne Ausgabegeraet). Hoerprobe mit je einer echten MP3- und FLAC-Datei
/// (<c>Testdaten/ton</c>, Sinus 440 Hz und 660 Hz, mit ffmpeg erzeugt): beide werden ueber <see cref="EigeneLieder"/> gelesen wie im Spiel,
/// Laenge und Tonhoehe stimmen. Gegenprobe: ohne den Leser ueberspringt das Spiel beide (Stand vor GU-11). Dazu: der Godot-Teil bindet
/// dieselbe Datei und dieselbe Paketversion ein und meldet den Leser beim Start des Tons an.
/// </summary>
[Collection("Ton allein")]
public sealed class GodotSoundFlowTests
{
    private static readonly string Quelle = Path.Combine(Pfade.Wurzel, "tests", "Lernplattform.Tests", "Testdaten", "ton");

    /// <summary>Alle Proben lesen: (Rate, Kanaele, Proben je Kanal, Tonhoehe aus Nulldurchgaengen des ersten Kanals).</summary>
    private static (int Rate, int Kanaele, long Bilder, double Hertz) Auslesen(ITonStrom strom)
    {
        var puffer = new float[4096 * strom.Kanaele];
        long bilder = 0;
        var durchgaenge = 0;
        var vorher = 0f;
        int n;
        while ((n = strom.Lesen(puffer, puffer.Length)) > 0)
        {
            for (var i = 0; i + strom.Kanaele <= n; i += strom.Kanaele)
            {
                var wert = puffer[i];
                if (vorher <= 0 && wert > 0)
                {
                    durchgaenge++;
                }
                vorher = wert;
                bilder++;
            }
        }
        return (strom.Rate, strom.Kanaele, bilder, bilder == 0 ? 0 : durchgaenge * (double)strom.Rate / bilder);
    }

    private static string Datenordner()
    {
        var ordner = Path.Combine(Path.GetTempPath(), "gu11_ton_" + Guid.NewGuid().ToString("N"));
        var musik = Path.Combine(ordner, EigeneLieder.Ordnername);
        Directory.CreateDirectory(musik);
        foreach (var datei in Directory.GetFiles(Quelle))
        {
            File.Copy(datei, Path.Combine(musik, Path.GetFileName(datei)));
        }
        return ordner;
    }

    [Fact]
    public void Hoerprobe_Mp3UndFlac_WieImGodotTeil_GegenprobeOhneLeser()
    {
        var vorher = Tondekoder.Weitere;
        var ordner = Datenordner();
        try
        {
            SoundFlowLeser.OhneGeraetAnmelden();
            var lieder = new EigeneLieder(ordner);
            Assert.Equal(["hoerprobe_440hz.mp3", "hoerprobe_660hz.flac"], lieder.Liste());
            var gelesen = new Dictionary<string, (int Rate, int Kanaele, long Bilder, double Hertz)>();
            for (var i = 0; i < 2; i++)
            {
                var lied = lieder.Naechstes();
                Assert.NotNull(lied);
                using var strom = lied.Value.Strom;
                gelesen[lied.Value.Name] = Auslesen(strom);
            }
            foreach (var (name, hertz) in new[] { ("hoerprobe_440hz.mp3", 440.0), ("hoerprobe_660hz.flac", 660.0) })
            {
                var (rate, kanaele, bilder, gemessen) = gelesen[name];
                Assert.True(rate >= 8000, name + ": Rate " + rate);
                Assert.True(kanaele >= 1, name + ": Kanaele " + kanaele);
                var sekunden = bilder / (double)rate;
                Assert.True(sekunden is > 0.9 and < 1.15, name + ": Laenge " + sekunden + " s (Datei 1 s)");
                Assert.True(Math.Abs(gemessen - hertz) < hertz * 0.03, name + ": Tonhoehe " + gemessen + " Hz statt " + hertz);
            }

            // Gegenprobe: ohne Leser (Stand vor GU-11) ueberspringt der Godot-Teil beide Lieder
            Tondekoder.Weitere = null;
            Assert.Null(new EigeneLieder(ordner).Naechstes());
        }
        finally
        {
            Tondekoder.Weitere = vorher;
            Directory.Delete(ordner, recursive: true);
        }
    }

    [Fact]
    public void Kaputtes_Mp3_Uebersprungen_DateiFrei()
    {
        var vorher = Tondekoder.Weitere;
        var ordner = Datenordner();
        try
        {
            SoundFlowLeser.OhneGeraetAnmelden();
            var musik = Path.Combine(ordner, EigeneLieder.Ordnername);
            File.Delete(Path.Combine(musik, "hoerprobe_660hz.flac"));
            File.WriteAllBytes(Path.Combine(musik, "a_kaputt.mp3"), new byte[4096]);
            var lied = new EigeneLieder(ordner).Naechstes();
            Assert.NotNull(lied);
            Assert.Equal("hoerprobe_440hz.mp3", lied.Value.Name);
            lied.Value.Strom.Dispose();
            File.Delete(Path.Combine(musik, "a_kaputt.mp3"));
        }
        finally
        {
            Tondekoder.Weitere = vorher;
            Directory.Delete(ordner, recursive: true);
        }
    }

    [Fact]
    public void GodotTeil_GleicherLeser_GleicheVersion_Angemeldet()
    {
        var projekt = File.ReadAllText(Path.Combine(Pfade.Wurzel, "src", "Lernplattform.Godot", "Lernplattform.Godot.csproj"));
        var zentral = File.ReadAllText(Path.Combine(Pfade.Wurzel, "Directory.Packages.props"));
        var version = Regex.Match(zentral, "PackageVersion Include=\"SoundFlow\" Version=\"([^\"]+)\"").Groups[1].Value;
        Assert.NotEmpty(version);
        Assert.Contains("<PackageReference Include=\"SoundFlow\" Version=\"" + version + "\" />", projekt, StringComparison.Ordinal);
        Assert.Contains(@"<Compile Include=""..\Lernplattform.App\Spiel\SoundFlowLeser.cs""", projekt, StringComparison.Ordinal);
        var ton = File.ReadAllText(Path.Combine(Pfade.Wurzel, "src", "Lernplattform.Godot", "src", "Haupt.Ton.cs"));
        Assert.Contains("SoundFlowLeser.OhneGeraetAnmelden();", ton, StringComparison.Ordinal);
        var app = File.ReadAllText(Path.Combine(Pfade.Wurzel, "src", "Lernplattform.App", "Spiel", "SoundFlowAusgabe.cs"));
        Assert.Contains("SoundFlowLeser.Oeffnen(engine, stream)", app, StringComparison.Ordinal);
    }
}
