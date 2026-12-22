using Lernplattform.Core.Spiel.Probe;
using Lernplattform.GodotTeil;

namespace Lernplattform.Tests;

/// <summary>
/// A 1.67.0 (Weisung GU-45b Punkt 4 = a): die Anzeige „Belastung des Geräts“ (RAM, CPU, GPU des letzten Spiels) kommt aus dem
/// Godot-Spiel: es misst im eigenen Prozess mit <see cref="Belastung"/>, die Rueckgabe nennt die Werte, die App merkt sie
/// (<see cref="Belastung.Merken"/>) und zeigt sie. Was das System nicht liefert, bleibt „nicht verfügbar“.
/// </summary>
[Collection("Haenger")]
public sealed class GodotBelastungTests
{
    private static Rueckgabe Mit(Belastung.Werte? w) => new("opengl", 700, 30, 33.3, 40, "zurueck") { Belastung = w };

    [Fact]
    public void Rueckgabe_NenntBelastung_HinUndZurueck()
    {
        var w = new Belastung.Werte(17.1, 48.68, 1_246_171_136, 75.3, 51.51, null);
        var zurueck = Rueckgabe.Lesen(Mit(w).Json())!;
        Assert.Equal(w, zurueck.Belastung);
        Assert.DoesNotContain("gpu_prozent", Mit(w).Json(), StringComparison.Ordinal);
    }

    [Fact]
    public void OhneStadt_KeineBelastung_AlteRueckgabeBleibtLesbar()
    {
        var ohne = Mit(null).Json();
        Assert.DoesNotContain("belastung", ohne, StringComparison.Ordinal);
        Assert.Null(Rueckgabe.Lesen(ohne)!.Belastung);
        // unvollstaendig (ohne RAM) = keine Werte, nie geschaetzt
        var kaputt = ohne.Replace("\"hinweis\"", "\"belastung\":{\"bilder_je_s\":20,\"zeit_je_bild_ms\":5},\"hinweis\"", StringComparison.Ordinal);
        Assert.Null(Rueckgabe.Lesen(kaputt)!.Belastung);
    }

    [Fact]
    public void Godot_MisstMitDerEngineKlasse_AppZeigtDieWerte()
    {
        var b = new Belastung();
        for (var i = 0; i <= 6 * 60; i++)
        {
            b.Bild(100 + (i / 60.0), 8);
            b.GpuZeit(4);
        }
        var w = b.Aktuell!;
        Assert.Equal(60, w.BilderJeSekunde, 0);
        Assert.Equal(8, w.ZeitJeBildMs, 3);
        Assert.Equal(4, w.GpuMs!.Value, 3);
        Assert.True(w.RamBytes > 0);
        var gelesen = Rueckgabe.Lesen(Mit(w).Json())!.Belastung!;
        Belastung.Merken(gelesen);
        Assert.Same(gelesen, Belastung.Letzte);
        var zeilen = GrafikTexte.Zeilen(Belastung.Letzte!);
        Assert.Contains(zeilen, z => z.Name == GrafikTexte.GpuZeit && z.Wert == "4,0 ms");
        Assert.Contains(zeilen, z => z.Name == GrafikTexte.GpuProzent && z.Wert == GrafikTexte.NichtVerfuegbar);
    }
}
