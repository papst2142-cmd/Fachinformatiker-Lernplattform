using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Stadtbau;
using Stadtbau.Core;
using Xunit;

namespace Stadtbau.Tests;

/// <summary>
/// Welle G5b (A 1.50.0 / S 0.77.0, Weisung P12-597, Nico 1a, Sollwert-Aenderung Nr. 35): das Werkzeug rechnet das gebackene
/// Licht beim Export und schreibt es in die Datei (Format 6); seine 3D-Ansicht rechnet dasselbe Licht selbst. Die Rechnung
/// des Werkzeugs ergibt fuer Stadt 1 genau das Licht, das in der Datei des Spiels steht (Werkzeug = Datei = Spiel); seit A 1.51.0
/// (Weisung P12-640, Sollwert-Aenderung Nr. 37) gilt Fassung 4 (Licht mit den Tueren aus P12-640).
/// </summary>
public sealed class LichtExportTests
{
    private static readonly Lazy<StadtFassung> Fassung4 = new(() => AktiveFassung.LadenNummer(Daten.Lesen, 4));

    [Fact]
    public void LichtFuer_Fassung4_GleichDemLichtDerDatei()
    {
        var datei = Fassung4.Value.Licht!;
        var gerechnet = Projekt.LichtFuer(Fassung4.Value, Daten.Spiel)!;
        Assert.Equal((datei.Breite, datei.Hoehe, datei.X, datei.Z), (gerechnet.Breite, gerechnet.Hoehe, gerechnet.X, gerechnet.Z));
        Assert.True(datei.Rg.AsSpan().SequenceEqual(gerechnet.Rg), "Licht des Werkzeugs weicht vom Licht der Datei ab");
    }

    [Fact]
    public void Export_HatLicht_UndFormat6()
    {
        var p = Projekt.Neu("Licht " + Guid.NewGuid().ToString("N")[..6], Daten.Spiel, Daten.NeueAblage());
        p.AussenAendern("Laterne 20", Daten.Laterne20Frei);
        var bytes = p.Exportieren(DateTimeOffset.Now);
        var st = StadtFassung.Lesen(bytes);
        Assert.NotNull(st.Licht);
        Assert.Equal(6L, Py.Int(((PyObjekt)Py.Lesen(bytes)!)["formatversion"]));
        Assert.Empty(StadtbauPruefung.Format(Py.Lesen(bytes)));
        // das Licht der Datei ist die Rechnung des Werkzeugs zum exportierten Stand
        var gerechnet = Projekt.LichtFuer(st, Daten.Spiel)!;
        Assert.True(gerechnet.Rg.AsSpan().SequenceEqual(st.Licht!.Rg));
        // Gegenprobe: ohne Licht im Stand schreibt das Werkzeug kein Licht und eine kleinere Formatnummer
        var ohne = st.MitLicht(null).Schreiben();
        Assert.Null(StadtFassung.Lesen(ohne).Licht);
        Assert.NotEqual(6L, Py.Int(((PyObjekt)Py.Lesen(ohne)!)["formatversion"]));
    }

    [Fact]
    public async Task Ansicht3D_RechnetDasselbeLicht()
    {
        var spiel = Ansicht3D.Bauen(Fassung4.Value, Daten.Spiel, Ansicht3D.Einstellung.Standard);
        var licht = await spiel.Szene.LichtRechnen();
        Assert.NotNull(licht);
        Assert.True(licht!.Rg.AsSpan().SequenceEqual(Fassung4.Value.Licht!.Rg), "3D-Ansicht des Werkzeugs zeigt anderes Licht als die Datei");
        // die Ansicht rechnet selbst (nicht das Licht der Datei durchgereicht)
        Assert.NotSame(Fassung4.Value.Licht, licht);
    }
}
