using Lernplattform.GodotTeil;
using Xunit;

namespace Lernplattform.Tests;

/// <summary>Weisung GP-85 (Antwort GP-78 Frage 1 = a): die App gibt das Warten auf den Spielprozess nur nach 20 s echter
/// Pruefzeit ohne Prozess auf; eingefrorene Zeit zaehlt nicht, und nach dem Ende wartet sie, bis der Prozess weg ist.</summary>
public sealed class GodotSpielWartenTests
{
    private static TimeSpan S(double s) => TimeSpan.FromSeconds(s);

    /// <summary>Ablauf der Laeufe 48410686568/48427372527: Spiel laeuft 10 s (App prueft alle 0,25 s), dann friert Android die App
    /// 120 s ein; beim Auftauen lebt der Spielprozess noch (er stirbt gerade). Die App darf nicht aufgeben.</summary>
    private static bool AufgegebenNachAuftauen(SpielWarten w)
    {
        for (var t = 0.0; t <= 10; t += 0.25)
        {
            if (w.Aufgeben(S(t), laeuft: true))
            {
                return true;
            }
        }
        return w.Aufgeben(S(130), laeuft: true);
    }

    [Fact]
    public void Eingefroren_ProzessLebtNoch_GibtNichtAuf()
    {
        Assert.False(AufgegebenNachAuftauen(new SpielWarten()));
    }

    /// <summary>Gegenprobe: der alte Weg (Stoppuhr lief waehrend des Einfrierens weiter, Grenze vor der Prozess-Frage) gab sofort
    /// auf und startete das Spiel im sterbenden Prozess neu.</summary>
    [Fact]
    public void Gegenprobe_AlterWeg_GibtNachAuftauenSofortAuf()
    {
        Assert.True(AufgegebenNachAuftauen(new SpielWarten(alterWeg: true)));
    }

    [Fact]
    public void OhneProzess_GibtNachGenau20sPruefzeitAuf()
    {
        var w = new SpielWarten();
        Assert.False(w.Aufgeben(S(0), laeuft: true));
        var t = 0.0;
        while (true)
        {
            t += 0.25;
            if (w.Aufgeben(S(t), laeuft: false))
            {
                break;
            }
            Assert.True(t < 30, "gibt nie auf");
        }
        Assert.Equal(20.0, t, 3);
        Assert.Equal(SpielWarten.Grenze, w.OhneProzess);
    }

    /// <summary>Ohne Prozess zaehlt eingefrorene Zeit nicht: nach einem Sprung von 60 s sind erst wieder 20 s Pruefzeit noetig.</summary>
    [Fact]
    public void OhneProzess_SprungZaehltNicht()
    {
        var w = new SpielWarten();
        Assert.False(w.Aufgeben(S(0), laeuft: false));
        Assert.False(w.Aufgeben(S(5), laeuft: false));
        Assert.Equal(TimeSpan.Zero, w.OhneProzess);
        for (var t = 5.25; t < 24.9; t += 0.25)
        {
            Assert.False(w.Aufgeben(S(t), laeuft: false));
        }
        Assert.True(w.Aufgeben(S(25), laeuft: false));
    }

    /// <summary>Ein kurzer Neustart (Messung ueber ":phoenix", 14 s ohne Prozess, Lauf 48089091411) gibt nicht auf; der Prozess
    /// danach setzt die Zeit zurueck.</summary>
    [Fact]
    public void NeustartDerMessung_14sOhneProzess_GibtNichtAuf()
    {
        var w = new SpielWarten();
        var t = 0.0;
        for (; t <= 5; t += 0.25)
        {
            Assert.False(w.Aufgeben(S(t), laeuft: true));
        }
        for (var ende = t + 14; t < ende; t += 0.25)
        {
            Assert.False(w.Aufgeben(S(t), laeuft: false));
        }
        Assert.False(w.Aufgeben(S(t), laeuft: true));
        Assert.Equal(TimeSpan.Zero, w.OhneProzess);
    }

    [Fact]
    public void Nachlauf_WartetBisProzessWegHoechstens5s()
    {
        Assert.True(SpielWarten.NachlaufWarten(S(0.4), laeuft: true));
        Assert.False(SpielWarten.NachlaufWarten(S(0.4), laeuft: false));
        Assert.True(SpielWarten.NachlaufWarten(S(4.9), laeuft: true));
        Assert.False(SpielWarten.NachlaufWarten(S(5), laeuft: true));
        Assert.Equal(S(20), SpielWarten.Grenze);
        Assert.Equal(S(1), SpielWarten.Sprung);
    }
}
