using Lernplattform.GodotTeil;

namespace Lernplattform.Tests;

/// <summary>
/// Schmaler Aufbau der Godot-Lernseite (Weisung EE-W31/GU-45cl): lange Woerter bleiben ganz wie Views/LernText.cs der App. Abnahmesatz:
/// passt das laengste Wort nicht, sinkt nur die Groesse dieses Texts, bis es passt, nie unter die Stufe Normal; passt es, bleibt die Stufe.
/// </summary>
public sealed class GodotLernTextTests
{
    // Breite eines Worts: je Zeichen 0,6 x Groesse (einfaches Modell)
    private static float Breite(string w, int g) => w.Length * 0.6f * g;

    [Fact]
    public void Passt_BleibtDieStufe() =>
        Assert.Equal(35, LernTextGroesse.Groesse("AP1 · Fragen", 300, 35, 14, Breite));

    [Fact]
    public void LangesWort_VerkleinertBisEsPasst()
    {
        var g = LernTextGroesse.Groesse("AP1 · Prüfungsfragen", 250, 35, 14, Breite);
        Assert.True(g < 35 && Breite("Prüfungsfragen", g) <= 250);
        Assert.True(Breite("Prüfungsfragen", g + 1) > 250);
    }

    [Fact]
    public void NieUnterNormal_UndLeerBleibtStufe()
    {
        Assert.Equal(14, LernTextGroesse.Groesse("Unfallversicherungsträgerverband", 100, 35, 14, Breite));
        Assert.Equal(35, LernTextGroesse.Groesse("", 10, 35, 14, Breite));
        Assert.Equal(35, LernTextGroesse.Groesse(" \n ", 10, 35, 14, Breite));
    }

    // Mac-Fix A 1.68.1: der Weg vom Schaetzwert aus liefert in jedem Fall dieselbe Groesse wie das schrittweise Verkleinern (Gegenstueck
    // unten, Breiten mit Rundung wie Godot: nicht genau verhaeltnisgleich)
    [Fact]
    public void Schaetzweg_GleichDemSchrittweisenVerkleinern()
    {
        static float Gerundet(string w, int g) => MathF.Ceiling(w.Length * 0.57f * g + (g % 3));
        static int Schrittweise(string text, float breite, int soll, int unten, Func<string, int, float> b)
        {
            var wort = text.Split(' ', StringSplitOptions.RemoveEmptyEntries).MaxBy(w => b(w, soll))!;
            var g = soll;
            while (g > unten && b(wort, g) > breite)
            {
                g--;
            }
            return g;
        }
        var zaehler = 0;
        foreach (var text in new[] { "Unterauftragsverarbeiter", "Eigenständiger Verantwortlicher", "AP1 · Prüfungsfragen", "SMTP" })
        {
            foreach (var (soll, unten) in new[] { (28, 14), (35, 14), (17, 14), (14, 14) })
            {
                for (var breite = 20f; breite <= 800; breite += 3.5f)
                {
                    Assert.Equal(Schrittweise(text, breite, soll, unten, Gerundet), LernTextGroesse.Groesse(text, breite, soll, unten, Gerundet));
                    Assert.Equal(Schrittweise(text, breite, soll, unten, Breite), LernTextGroesse.Groesse(text, breite, soll, unten, Breite));
                    zaehler++;
                }
            }
        }
        Assert.True(zaehler > 3000);
    }
}
