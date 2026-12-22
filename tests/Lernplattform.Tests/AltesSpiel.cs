namespace Lernplattform.Tests;

/// <summary>
/// A 1.67.0 (Weisung GU-45 Teil 1, Liste GU-46 Abschnitt B): das alte Spiel der App ist geloescht. Godot-Tests, die seine Quellen
/// als Vorlage lasen (Symbole, Beschriftungen, Aufrufe, Farben der Karte), lesen jetzt eine unveraenderte Kopie vom Stand A 1.66.3
/// (main 2a21c19) unter <c>Testdaten/altes_spiel_A1663/</c> (Endung .txt, damit nichts davon gebaut wird). Gleich streng wie vorher;
/// die Kopie aendert sich nie (Test <see cref="AltesSpielKopieTests"/>).
/// </summary>
internal static class AltesSpiel
{
    public static string Ordner => Path.Combine(Pfade.Wurzel, "tests", "Lernplattform.Tests", "Testdaten", "altes_spiel_A1663");

    /// <summary>Pfad der Kopie zu <paramref name="datei"/> (wie unter src/Lernplattform.App/Spiel/, z. B. "Tafel/Bau.cs").</summary>
    public static string Pfad(string datei) => Path.Combine(Ordner, datei.Replace('/', Path.DirectorySeparatorChar) + ".txt");

    public static string Lesen(string datei) => File.ReadAllText(Pfad(datei));

    /// <summary>A 1.67.1 (Weisung GU-45n): dasselbe fuer die geloeschte Zeichenflaeche (Stand A 1.67.0, main a47a67b).</summary>
    public static string FlaecheOrdner => Path.Combine(Pfade.Wurzel, "tests", "Lernplattform.Tests", "Testdaten", "altes_spiel_A1670");

    public static string FlaecheLesen(string datei) => File.ReadAllText(Path.Combine(FlaecheOrdner, datei + ".txt"));
}

/// <summary>Die Kopie des alten Spiels ist vollstaendig und unveraendert (Pruefsumme ueber alle Dateien in fester Reihenfolge).</summary>
public sealed class AltesSpielKopieTests
{
    [Fact]
    public void Kopie_Vollstaendig_Unveraendert() => Pruefen(AltesSpiel.Ordner, 25, "ea379bf776f3544b507059d9316b46035abdd939f6a5282b97b09791e99dc018");

    [Fact]
    public void KopieDerFlaeche_Vollstaendig_Unveraendert() => Pruefen(AltesSpiel.FlaecheOrdner, 4, "cbd319269c3da7a1cb754f202181dd03d0d325d80949b406a66d52f6dfa43cc1");

    private static void Pruefen(string ordner, int zahl, string soll)
    {
        var dateien = Directory.GetFiles(ordner, "*.txt", SearchOption.AllDirectories)
            .Select(d => Path.GetRelativePath(ordner, d).Replace('\\', '/')).Order(StringComparer.Ordinal).ToList();
        Assert.Equal(zahl, dateien.Count);
        var alles = dateien.SelectMany(d => System.Text.Encoding.UTF8.GetBytes(d + "\n")
            .Concat(System.Text.Encoding.UTF8.GetBytes(File.ReadAllText(Path.Combine(ordner, d)).Replace("\r", "", StringComparison.Ordinal)))).ToArray();
        Assert.Equal(soll, Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(alles)));
    }
}
