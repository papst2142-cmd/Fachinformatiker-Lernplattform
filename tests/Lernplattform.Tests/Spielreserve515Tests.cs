using Lernplattform.Core.Spiel.Probe;
using Xunit;

namespace Lernplattform.Tests;

/// <summary>
/// A 1.52.0 Sammelliste 515 A (Weisung P12-660 Frage 1 a, P12-684): die Bodenkarte (Laub, Wassertiefe) liest nur der Shader mit
/// Texturteilen. Abnahmesatz: ohne Grafikkarte (Shader OHNE_TEX) wird sie nicht mehr gerechnet, mit Grafikkarte wie bisher;
/// drinnen nie. Gegenprobe P515A: Rechnung wie bis A 1.51.0 auch ohne Texturteile.
/// </summary>
public sealed class Spielreserve515Tests
{
    [Fact]
    public void Bodenkarte_NurMitTexturShader()
    {
        Assert.False(Bodenkarte.Noetig(true, ohneTex: true));
        Assert.True(Bodenkarte.Noetig(true, ohneTex: false));
        Assert.False(Bodenkarte.Noetig(false, ohneTex: false));
        Assert.False(Bodenkarte.Noetig(false, ohneTex: true));
    }

    [Fact]
    public void Gegenprobe_P515A_RechnetWieBisher()
    {
        Gegenprobe.OhneFuerTests = "P515A";
        try
        {
            Assert.True(Bodenkarte.Noetig(true, ohneTex: true));
            Assert.False(Bodenkarte.Noetig(false, ohneTex: true));
        }
        finally
        {
            Gegenprobe.OhneFuerTests = null;
        }
    }
}
