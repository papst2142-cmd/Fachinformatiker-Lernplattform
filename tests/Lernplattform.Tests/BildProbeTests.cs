using Lernplattform.Core.Diagnose;

namespace Lernplattform.Tests;

/// <summary>Eine Engine U1 (Weisung EE-W28 Punkt 2): die Probezeile beim ersten Bild (heutige App und Godot) schreibt nur mit der
/// Umgebung LERNPLATTFORM_BILD_PROBE (Gegenprobe ohne Umgebung: keine Datei), und eine nicht schreibbare Datei aendert nichts.</summary>
[Collection("Einzelstart")]
public sealed class BildProbeTests
{
    private const string Umgebung = "LERNPLATTFORM_BILD_PROBE";

    [Fact]
    public void BildProbe_NurMitUmgebung_GegenprobeOhne()
    {
        var ordner = Directory.CreateTempSubdirectory("bildprobe_").FullName;
        var datei = Path.Combine(ordner, "bild.txt");
        var vorher = Environment.GetEnvironmentVariable(Umgebung);
        try
        {
            Environment.SetEnvironmentVariable(Umgebung, null);
            BildProbe.Zeile("BILD app");
            Assert.False(File.Exists(datei));

            Environment.SetEnvironmentVariable(Umgebung, datei);
            var vor = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            BildProbe.Zeile("BILD app");
            var nach = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            var zeile = Assert.Single(File.ReadAllLines(datei));
            Assert.StartsWith("BILD app epoch=", zeile, StringComparison.Ordinal);
            var epoch = long.Parse(zeile["BILD app epoch=".Length..], System.Globalization.CultureInfo.InvariantCulture);
            Assert.InRange(epoch, vor, nach);

            // nicht schreibbar (Ordner statt Datei): keine Ausnahme
            Environment.SetEnvironmentVariable(Umgebung, ordner);
            BildProbe.Zeile("BILD app");
        }
        finally
        {
            Environment.SetEnvironmentVariable(Umgebung, vorher);
            Directory.Delete(ordner, true);
        }
    }
}
