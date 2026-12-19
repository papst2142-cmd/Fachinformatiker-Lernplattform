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
}
