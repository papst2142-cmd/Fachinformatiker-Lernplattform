using System.Security.Cryptography;
using System.Text;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.GodotTeil;

namespace Lernplattform.Tests;

/// <summary>
/// Umstieg Godot (Weisung GU-16, Nico 18.12.2026: "ohne zu schummeln ... mit dem richtigen Ergebnis"): nach "Los geht's" baute der
/// Kern die ganze Stadt-Szene neu (lokal 2,6 s), obwohl sie fuer einen neuen Spielstand immer gleich ist. Jetzt baut der Godot-Teil
/// sie beim Start ohne Figur (<see cref="SpielAnbindung.SzeneFuerNeueFigur"/>) und gibt sie an <see cref="SpielAnbindung.Oeffnen"/>.
/// Beleg gleiches Ergebnis: die genommene Szene ist inhaltlich gleich der, die der Kern selbst gebaut haette (alle Teile, Baeume,
/// Ampeln, Haltestellen, Boden-Netz, Signatur), Figur am selben Ort. Gegenprobe: eine Szene mit anderem Fest nimmt der Kern nicht.
/// </summary>
public sealed class GodotFigurSzeneTests
{
    private static byte[]? Lesen(string pfad)
    {
        var datei = Path.Combine(Pfade.Wurzel, pfad);
        return File.Exists(datei) ? File.ReadAllBytes(datei) : null;
    }

    private static readonly Lazy<SpielGrundlage.Daten> Grundlage = new(() => SpielGrundlage.Laden(Lesen));

    private static PyObjekt Aussehen() => new() { { "haut", "hell" }, { "frisur", "kurz" }, { "haarfarbe", "braun" }, { "oberteil", "cyan" }, { "kreis", "cyan" } };

    /// <summary>Wie die Tafel: ohne Figur oeffnen, Platz waehlen, Figur anlegen, schliessen; dann neu oeffnen (mit oder ohne Szene).</summary>
    private static SpielAnbindung NeueFigur(string ordner, StadtSzene? vorbereitet, string? fest)
    {
        var a = SpielAnbindung.Oeffnen(ordner, "PC", Grundlage.Value, () => fest, sperre: Vorgaenge.Sperren);
        Assert.Equal(SpielAnbindung.GrundOhneFigur, a.NurAnsehen);
        a.Verwaltung.NeuerLauf(1);
        a.Verwaltung.Ablauf!.Profil("Nico", Aussehen(), Ereignisse.Normal);
        a.Beenden();
        return SpielAnbindung.Oeffnen(ordner, "PC", Grundlage.Value, () => fest, sperre: Vorgaenge.Sperren, vorbereitet: vorbereitet);
    }

    private static string Abdruck(StadtSzene s)
    {
        var sb = new StringBuilder();
        sb.Append(s.Signatur).Append('|').Append(s.Fest).Append('|').Append(s.Jahreszeit).Append('|').Append(s.Spieltag).Append('|');
        foreach (var t in s.Teile)
        {
            sb.Append(t.ToString()).Append(';');
        }
        foreach (var b in s.Baeume)
        {
            sb.Append(b.ToString()).Append(';');
        }
        foreach (var a in s.Ampeln)
        {
            sb.Append(a.ToString()).Append(';');
        }
        foreach (var h in s.Haltestellen)
        {
            sb.Append(h.ToString()).Append(';');
        }
        foreach (var p in s.Parkplaetze)
        {
            sb.Append(p.ToString()).Append(';');
        }
        var boden = s.GrundlageVorbereiten().Boden;
        sb.Append(Convert.ToHexString(SHA256.HashData(System.Runtime.InteropServices.MemoryMarshal.AsBytes(boden.EckenFeld.ToArray().AsSpan()))));
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(sb.ToString())));
    }

    [Fact]
    public void NeueFigur_VorbereiteteSzene_GenommenUndGleichWieSelbstGebaut()
    {
        using var mit = new TempOrdner();
        using var ohne = new TempOrdner();
        var szene = SpielAnbindung.SzeneFuerNeueFigur(Grundlage.Value, () => null);
        var a = NeueFigur(mit.Pfad, szene, null);
        var b = NeueFigur(ohne.Pfad, null, null);
        try
        {
            Assert.NotNull(a.Spiel);
            Assert.NotNull(b.Spiel);
            Assert.True(a.Spiel!.ZielVorbereitetGenommen, "die vorbereitete Szene wurde nicht genommen");
            Assert.Same(szene, a.Spiel.Szene);
            Assert.False(b.Spiel!.ZielVorbereitetGenommen);
            Assert.Equal(Abdruck(b.Spiel.Szene), Abdruck(a.Spiel.Szene));
            Assert.Equal((b.Spiel.FigurX, b.Spiel.FigurZ, b.Spiel.Jetzt.Ort), (a.Spiel.FigurX, a.Spiel.FigurZ, a.Spiel.Jetzt.Ort));
        }
        finally
        {
            a.Beenden();
            b.Beenden();
        }
    }

    /// <summary>Gegenprobe: eine Szene fuer ein anderes Fest passt nicht; der Kern baut selbst (gleiches Ergebnis wie ohne).</summary>
    [Fact]
    public void Gegenprobe_AnderesFest_NichtGenommen()
    {
        using var ordner = new TempOrdner();
        var falsch = SpielAnbindung.SzeneFuerNeueFigur(Grundlage.Value, () => Festzeit.Weihnachten);
        var a = NeueFigur(ordner.Pfad, falsch, null);
        try
        {
            Assert.False(a.Spiel!.ZielVorbereitetGenommen);
            Assert.NotSame(falsch, a.Spiel.Szene);
        }
        finally
        {
            a.Beenden();
        }
    }

    /// <summary>
    /// Eine Engine U5 A3 (Plan GU-109: nach dem Lernteil zurueck an denselben Platz): der Spielstand kennt nur den Ort, beim Oeffnen
    /// steht die Figur am Eingang. Der gemerkte Platz stellt sie draussen und im Innenraum genau zurueck, ohne Ereignis.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void PlatzWiederherstellen_NachWiederoeffnen_GleicherPlatz(bool drinnen)
    {
        using var o = new TempOrdner();
        var a = NeueFigur(o.Pfad, null, null);
        StadtSpiel.FigurPlatz platz;
        try
        {
            if (drinnen)
            {
                Assert.True(a.Spiel!.Betreten(), "die Wohnung laesst sich nicht betreten");
            }
            for (var i = 0; i < 90; i++)
            {
                a.Takt(1f / 60f, 1f, 0.3f, 0f, null);
            }
            platz = a.Spiel!.PlatzJetzt();
            Assert.Equal(drinnen, a.Spiel.ImInnenraum);
        }
        finally
        {
            a.Beenden();
        }
        var ereignisse = EreignisZahl(o.Pfad);
        var b = SpielAnbindung.Oeffnen(o.Pfad, "PC", Grundlage.Value, () => null, sperre: Vorgaenge.Sperren);
        try
        {
            var s = b.Spiel!;
            // ohne Zuruecksetzen steht sie woanders (sonst prueft der Test nichts)
            Assert.NotEqual((platz.X, platz.Z), (s.FigurX, s.FigurZ));
            Assert.True(s.PlatzWiederherstellen(platz));
            Assert.Equal(platz, s.PlatzJetzt());
            Assert.Equal(drinnen, s.ImInnenraum);
            // Gegenprobe: ein anderer Ort im Spielstand stellt nichts um
            Assert.False(s.PlatzWiederherstellen(platz with { Ort = "firma_irgendwo", X = 1f }));
            Assert.Equal(platz, s.PlatzJetzt());
        }
        finally
        {
            b.Beenden();
        }
        // nichts geschrieben: weder Ereignis noch Spielzeit
        Assert.Equal(ereignisse, EreignisZahl(o.Pfad));
    }

    private static long EreignisZahl(string ordner)
    {
        using var v = new Lernstand(Path.Combine(ordner, Lernstand.DateiName)).Verbindung();
        using var b = v.CreateCommand();
        b.CommandText = "SELECT COUNT(*) FROM spiel_ereignisse";
        return (long)b.ExecuteScalar()!;
    }
}
