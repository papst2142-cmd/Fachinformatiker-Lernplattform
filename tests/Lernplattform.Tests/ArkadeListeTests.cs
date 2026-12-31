using Lernplattform.GodotTeil;

namespace Lernplattform.Tests;

/// <summary>
/// Weisung EE-W11 (Nico 25.12.2026 14:55): der Startbildschirm hat "Lernen | Spielen | Arkade"; "Arkade" zeigt nur FERTIGE Spiele.
/// Abnahmesaetze: (1) die Liste enthaelt genau die von Chat freigegebenen Spiele (heute Neustart und Lichtleiter, nicht Laternenwacht
/// oder Aeterna); (2) jede Kennung folgt der Paket-Regel und kommt einmal vor; (3) eine Karte zeigt "Spielen" nur, wenn das Paket mit
/// derselben Kennung und demselben Titel da ist, sonst nie einen toten Knopf.
/// </summary>
public sealed class ArkadeListeTests
{
    [Fact]
    public void Liste_NurFreigegebeneSpiele()
    {
        // A 1.68.4 (EE-W54a, Nico 30.12. 17:08): alle sechs Arkade-Spiele in ihrer neuesten Fassung, jede Karte nur Name + "Testfassung"
        Assert.Equal(["arkade_neustart", "arkade_lichtleiter", "arkade_laternenwacht", "arkade_mechs", "arkade_aeterna_a", "arkade_aeterna_b"],
            ArkadeListe.Spiele.Select(s => s.Kennung));
        // A 1.69.0 (EE-W60 F2 a, Nico 31.12. 22:39): Chat hat heute keins ohne bekannten Mangel abgenommen, also alle mit Schild
        Assert.All(ArkadeListe.Spiele, s => Assert.Equal((false, ArkadeListe.Testfassung, ""), (s.Abgenommen, s.Schild, s.Zeile)));
    }

    /// <summary>
    /// A 1.69.0 (EE-W60 F2 a): das Schild "Testfassung" steuert genau eine Stelle je Spiel (<see cref="ArkadeSpielEintrag.Abgenommen"/>);
    /// abgenommen = kein Schild (Kopf zeigt den Titel), sonst immer "Testfassung". Die Liste selbst bleibt (alle Spiele drin).
    /// </summary>
    [Fact]
    public void Schild_NurBeiNichtAbgenommenen()
    {
        var spiel = ArkadeListe.Spiele[0];
        Assert.Equal(ArkadeListe.Testfassung, (spiel with { Abgenommen = false }).Schild);
        Assert.Null((spiel with { Abgenommen = true }).Schild);
        Assert.Equal("Testfassung", ArkadeListe.Testfassung);
    }

    /// <summary>Jeder Eintrag hat ein Paket im Repo mit derselben Kennung und demselben Titel (sonst zeigte die Karte "nicht installiert").</summary>
    [Fact]
    public void Liste_JedesSpielHatSeinPaket()
    {
        var wurzel = Path.Combine(Pfade.Wurzel, "arkade");
        Assert.All(ArkadeListe.Spiele, s => Assert.True(ArkadeListe.PaketDa(wurzel, s), s.Kennung));
    }

    [Fact]
    public void Kennungen_GueltigUndEinmalig()
    {
        Assert.All(ArkadeListe.Spiele, s => Assert.True(ArkadeListe.KennungGueltig(s.Kennung), s.Kennung));
        Assert.Equal(ArkadeListe.Spiele.Count, ArkadeListe.Spiele.Select(s => s.Kennung).Distinct(StringComparer.Ordinal).Count());
        Assert.All(ArkadeListe.Spiele, s => Assert.False(string.IsNullOrWhiteSpace(s.Titel) || string.IsNullOrWhiteSpace(s.Symbol), s.Kennung));
        Assert.False(ArkadeListe.KennungGueltig("Arkade_X"));
        Assert.False(ArkadeListe.KennungGueltig("arkade_"));
        Assert.False(ArkadeListe.KennungGueltig("neustart"));
    }

    [Fact]
    public void PaketDa_NurMitPassendemKopf()
    {
        var wurzel = Path.Combine(Path.GetTempPath(), "arkade_liste_" + Guid.NewGuid().ToString("N"));
        var spiel = ArkadeListe.Spiele[0];
        try
        {
            Assert.False(ArkadeListe.PaketDa(wurzel, spiel));
            var ordner = Directory.CreateDirectory(Path.Combine(wurzel, spiel.Kennung)).FullName;
            var kopf = Path.Combine(ordner, "arkade.json");
            File.WriteAllText(kopf, "{\"kennung\":\"" + spiel.Kennung + "\",\"titel\":\"" + spiel.Titel + "\",\"stand\":1}");
            Assert.True(ArkadeListe.PaketDa(wurzel, spiel));
            // Gegenproben: anderer Titel, andere Kennung, kaputte Datei
            File.WriteAllText(kopf, "{\"kennung\":\"" + spiel.Kennung + "\",\"titel\":\"Anders\"}");
            Assert.False(ArkadeListe.PaketDa(wurzel, spiel));
            File.WriteAllText(kopf, "{\"kennung\":\"arkade_anders\",\"titel\":\"" + spiel.Titel + "\"}");
            Assert.False(ArkadeListe.PaketDa(wurzel, spiel));
            File.WriteAllText(kopf, "{kaputt");
            Assert.False(ArkadeListe.PaketDa(wurzel, spiel));
        }
        finally
        {
            if (Directory.Exists(wurzel))
            {
                Directory.Delete(wurzel, recursive: true);
            }
        }
    }

    [Fact]
    public void Symbole_JeSpielEigenes()
    {
        // EE-W12 Fund 3: jede Karte der Arkade-Liste hat ein eigenes Symbol, keins gleich dem Automaten des Startbildschirms
        Assert.Equal(ArkadeListe.Spiele.Count, ArkadeListe.Spiele.Select(s => s.Symbol).Distinct(StringComparer.Ordinal).Count());
        Assert.DoesNotContain(ArkadeListe.Spiele, s => s.Symbol is "ARKADE" or "AUTOMAT" or "");
    }

    [Fact]
    public void Startbildschirm_BisStadt3()
    {
        // EE-W12 (Nico 15:57): der Eintrag "Arkade" bleibt im Startbildschirm, bis Stadt 3 kommt; dann hier und in ArkadeListe auf false
        Assert.True(ArkadeListe.ImStartbildschirm);
    }

    [Fact]
    public void KartenBild_NurWennImPaket()
    {
        var wurzel = Path.Combine(Path.GetTempPath(), "arkade_bild_" + Guid.NewGuid().ToString("N"));
        var spiel = ArkadeListe.Spiele[1];
        try
        {
            Assert.Null(ArkadeListe.KartenBild(wurzel, spiel));
            var ordner = Directory.CreateDirectory(Path.Combine(wurzel, spiel.Kennung)).FullName;
            File.WriteAllBytes(Path.Combine(ordner, ArkadeListe.KartenBildDatei), [1]);
            Assert.Equal(Path.Combine(ordner, "karte.png"), ArkadeListe.KartenBild(wurzel, spiel));
            Assert.Null(ArkadeListe.KartenBild(wurzel, ArkadeListe.Spiele[0]));
        }
        finally
        {
            Directory.Delete(wurzel, recursive: true);
        }
    }

    [Fact]
    public void KartenReihe_GleichHochUndKnoepfeAufEinerLinie()
    {
        // EE-W12 Fund 1: eine Reihe mit gleicher Hoehe und gleicher Knopf-Linie ist in Ordnung, auch mit Rundung bis 0,5 Bildpunkte
        Assert.Null(KartenReihe.Fehler([new(100, 180, 240), new(100, 180, 240), new(100.2f, 180.4f, 240.3f)]));
        // Handy hochkant: jede Karte eine eigene Reihe, Hoehen duerfen sich unterscheiden
        Assert.Null(KartenReihe.Fehler([new(100, 180, 240), new(294, 210, 470), new(518, 160, 620)]));
        // Gegenproben wie der Fund am Tablet: Arkade-Text bricht um, Karte hoeher bzw. Knopf tiefer
        Assert.Contains("ungleich hoch", KartenReihe.Fehler([new(100, 180, 240), new(100, 180, 240), new(100, 200, 260)]));
        Assert.Contains("nicht auf einer Linie", KartenReihe.Fehler([new(100, 200, 240), new(100, 200, 240), new(100, 200, 260)]));
    }
}
