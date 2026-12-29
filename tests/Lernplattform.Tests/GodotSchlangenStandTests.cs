using Xunit;

namespace Lernplattform.Tests;

/// <summary>
/// A 1.67.7 (Weisung GU-45bj Frage 2a): Logzeilen der Ende-Probe zum Stand der Schlange niedrigen Vorrangs (<see cref="SchlangenStand"/>).
/// Die Probe sendet das Fenster-X erst nach <c>SCHLANGE voll</c> und zaehlt einen Lauf nur mit <c>GODOTENDE schlange=voll</c>.
/// </summary>
public class GodotSchlangenStandTests
{
    [Fact]
    public void Leer_KurzesWarten_KeineZeile_UndEndeLeer()
    {
        var s = new SchlangenStand();
        s.Angestellt(0);
        Assert.True(s.Offen);
        Assert.Null(s.Bild(16, erledigtMs: 3));
        Assert.False(s.Offen);
        Assert.False(s.Voll);
        s.Angestellt(16);
        Assert.Null(s.Bild(32, null));
        Assert.Equal("schlange=leer wartet_ms=16", s.Ende(32));
    }

    [Fact]
    public void Voll_WennEigenerAuftragAbGrenzeWartet_EineZeileBeimWechsel()
    {
        var s = new SchlangenStand();
        s.Angestellt(1000);
        Assert.Null(s.Bild(1049, null));
        Assert.Equal("SCHLANGE voll wartet_ms=50", s.Bild(1050, null));
        Assert.True(s.Voll);
        // weiter voll: keine neue Zeile, auch nicht beim Erledigen nach langem Warten
        Assert.Null(s.Bild(1120, null));
        Assert.Equal("schlange=voll wartet_ms=130", s.Ende(1130));
        Assert.Null(s.Bild(1140, erledigtMs: 1135));
        Assert.True(s.Voll);
    }

    [Fact]
    public void Leer_NachVoll_ZeileBeimWechsel()
    {
        var s = new SchlangenStand();
        s.Angestellt(0);
        Assert.Equal("SCHLANGE voll wartet_ms=60", s.Bild(60, null));
        Assert.Null(s.Bild(80, erledigtMs: 75));
        s.Angestellt(80);
        Assert.Equal("SCHLANGE leer wartet_ms=2", s.Bild(96, erledigtMs: 82));
        Assert.False(s.Voll);
    }

    [Fact]
    public void Ende_GleichNachLangemWarten_ZaehltNochAlsVoll_DanachNichtMehr()
    {
        var s = new SchlangenStand();
        s.Angestellt(0);
        Assert.Equal("SCHLANGE voll wartet_ms=120", s.Bild(10, erledigtMs: 120)); // 120 ms gewartet
        Assert.True(s.Voll);
        s.Angestellt(130);
        Assert.Equal("schlange=voll wartet_ms=120", s.Ende(140)); // neuer Auftrag erst 10 ms alt, das lange Warten liegt 20 ms zurueck
        Assert.Equal("schlange=leer wartet_ms=0", new SchlangenStand().Ende(500));
        var t = new SchlangenStand();
        t.Angestellt(0);
        Assert.NotNull(t.Bild(200, erledigtMs: 120));
        Assert.Equal("schlange=leer wartet_ms=0", t.Ende(120 + SchlangenStand.NachwirkungMs + 1));
    }

    [Fact]
    public void Ende_ZwischenZweiBildern_GelaufenerAuftragZaehltMitEchterWartezeit()
    {
        // Meldung GU-122 (Lauf 52278882682): nach "SCHLANGE leer" kam das X 62 ms nach dem Anstellen des letzten eigenen Auftrags; der
        // war nach 3 ms gelaufen, sein Ergebnis las erst das naechste Bild. Frueher: schlange=voll wartet_ms=62 (Bilddauer), falsch.
        var s = new SchlangenStand();
        s.Angestellt(0);
        Assert.Equal("SCHLANGE voll wartet_ms=300", s.Bild(300, erledigtMs: 300));
        s.Angestellt(300);
        Assert.Equal("SCHLANGE leer wartet_ms=4", s.Bild(600, erledigtMs: 304));
        s.Angestellt(600);
        Assert.Equal("schlange=leer wartet_ms=3", s.Ende(662, erledigtMs: 603));
        Assert.Equal("schlange=voll wartet_ms=62", s.Ende(662)); // noch nicht gelaufen: wartet wirklich bis jetzt
        // laeuft der anstehende Auftrag erst nach langem Warten, bleibt es voll
        Assert.Equal("schlange=voll wartet_ms=70", s.Ende(680, erledigtMs: 670));
        // Nachwirkung gilt auch fuer einen gelaufenen kurzen Auftrag direkt nach langem Warten
        var t = new SchlangenStand();
        t.Angestellt(0);
        Assert.NotNull(t.Bild(130, erledigtMs: 120));
        t.Angestellt(130);
        Assert.Equal("schlange=voll wartet_ms=120", t.Ende(190, erledigtMs: 133));
    }

    [Fact]
    public void Grenzen_WieGemessen()
    {
        // GU-90: leere Schlange 2-7 ms, volle 112-182 ms; die Grenze liegt dazwischen und wird nie gelockert
        Assert.Equal(50, SchlangenStand.VollAbMs);
        Assert.Equal(200, SchlangenStand.NachwirkungMs);
    }
}
