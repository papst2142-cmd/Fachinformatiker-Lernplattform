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
}
