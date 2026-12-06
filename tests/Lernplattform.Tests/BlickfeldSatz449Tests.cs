using System.Globalization;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Texte;

namespace Lernplattform.Tests;

/// <summary>
/// Sammelliste 449 (Weisung B-01): der Satz unter dem Regler „Blickfeld Ich-Sicht“ nannte „(Vorgabe 90)“, der Regler steht ohne
/// Eintrag aber auf <see cref="Kamera.IchBlickfeldVorgabe"/> (seit A 1.2.0 75 Grad, Nico 2c zu Weisung P12-332). Fehlerart:
/// „Zahl im Nutzertext weicht von der Zahl im Programm ab“. Gegenprobe: der alte Satz faellt durch dieselbe Pruefung.
/// </summary>
public class BlickfeldSatz449Tests
{
    private const string AlterSatz = "Wie weit du in der Ich-Sicht zur Seite siehst, von 60 bis 110 Grad (Vorgabe 90). Größer wirkt weiter und Räume geräumiger, kleiner wirkt näher. Die normale Kamera bleibt gleich.";

    private static List<string> Abweichungen(string satz)
    {
        static string Zahl(float f) => ((int)f).ToString(CultureInfo.InvariantCulture);
        var fehler = new List<string>();
        foreach (var (teil, name) in new[]
                 {
                     ($"von {Zahl(Kamera.IchBlickfeldMin)} bis {Zahl(Kamera.IchBlickfeldMax)} Grad", "Bereich"),
                     ($"(Vorgabe {Zahl(Kamera.IchBlickfeldVorgabe)})", "Vorgabe"),
                 })
        {
            if (!satz.Contains(teil, StringComparison.Ordinal))
            {
                fehler.Add($"{name}: „{teil}“ fehlt");
            }
        }
        return fehler;
    }

    [Fact]
    public void Satz_NenntDieEchteVorgabeUndDenBereich()
    {
        Assert.Empty(Abweichungen(SpielProbeTexte.BlickfeldSatz));
        Assert.Equal(75, Blickfeldbedienung.Vorgabe);
    }

    [Fact]
    public void Gegenprobe_AlterSatzFaelltDurch()
    {
        Assert.Equal(["Vorgabe: „(Vorgabe 75)“ fehlt"], Abweichungen(AlterSatz));
    }
}
