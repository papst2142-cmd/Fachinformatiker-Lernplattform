using System.Diagnostics;
using System.Globalization;
using Lernplattform.Spiel;
using Lernplattform.Views;

namespace Lernplattform.Messung;

/// <summary>
/// Welle A 1.21.0 „3D ohne Kopie“ (Weisung P12-459, Abnahmesaetze 1 und 4 aus P12-289): die Spielflaeche zeichnet ueber den
/// Ring aus 3 festen Bildern (Avalonia kopiert kein Bild mehr), in 120 Bildern entsteht keine neue Textur, kein Bild geht ueber
/// den alten Weg. Gegenproben: der Wechsel auf den alten Weg (wie der Notschalter) zeichnet weiter, jetzt mit Kopie je Bild;
/// ein vorgetaeuschter Fehler beim Bildschirm schaltet die Flaeche von allein auf den alten Weg (statt schwarz), das Bild laeuft
/// weiter. Danach wieder Ring fuer die folgenden Schritte.
/// </summary>
public static partial class AutoMessung
{
    private static async Task<int> Ausgabe3DAsync(MainView ansicht)
    {
        var inv = CultureInfo.InvariantCulture;
        var funde = 0;
        void Pruefe(string punkt, bool ok, string wert)
        {
            Messwerte.Notiere("Spiel: 3D-Ausgabe " + punkt + ": " + wert);
            if (!ok)
            {
                Messwerte.Notiere("  FEHLER: Spiel 3D-Ausgabe " + punkt + ": " + wert);
                funde++;
            }
        }
        var seite = await SpielSeiteAsync(ansicht);
        if (seite?.Spiel is null)
        {
            Messwerte.Notiere("  FEHLER: Spiel 3D-Ausgabe: Spielseite nicht gebaut");
            return 1;
        }
        if (!await GlAbwartenAsync(seite))
        {
            // wie P7W1MesspunkteAsync (Weisung P7-9 Nachtrag 2): macOS ohne GL (Metal) = ohne 3D, kein Fehler; das prueft
            // P7W1 (Hinweis und Ortsliste). Ueberall sonst ist fehlendes OpenGL rot.
            if (OperatingSystem.IsMacOS())
            {
                Messwerte.Notiere("Spiel: 3D-Ausgabe: macOS ohne OpenGL, ohne 3D nicht geprueft (Ersatz prueft P7W1)");
                return funde;
            }
            Pruefe("3D da", false, "kein OpenGL");
            return funde;
        }
        var f = seite.Flaeche;
        async Task<bool> Bilder(int n)
        {
            var uhr = Stopwatch.StartNew();
            for (var i = 0; i < n && uhr.Elapsed < TimeSpan.FromSeconds(30); i++)
            {
                f.RequestNextFrameRendering();
                var bild = f.NaechstesBildAsync();
                if (await Task.WhenAny(bild, Task.Delay(5000)) != bild)
                {
                    return false;
                }
            }
            return true;
        }
        async Task<bool> Bereit()
        {
            var uhr = Stopwatch.StartNew();
            while (!f.GlBereit && uhr.Elapsed < TimeSpan.FromSeconds(20))
            {
                f.RequestNextFrameRendering();
                await Task.Delay(50);
            }
            return f.GlBereit && await Bilder(5);
        }
        await Bilder(10);
        // Lauf 1306: unter Windows (ANGLE teilt keinen Kontext) und macOS ist der alte Weg die erwartete Ausgabe; dort wird
        // geprueft, dass er weiter zeichnet (jedes Bild ueber die Kopie, kein Ring); Linux und Android muessen den Ring zeigen
        if (f.Weg == GlFlaeche.Ausgabe.Kopie && Lernplattform.Core.Spiel.Probe.Ausgabewahl.AlterWegErwartet(f.WegGrund, OperatingSystem.IsWindows(), OperatingSystem.IsMacOS()))
        {
            var (k0, r0) = (f.KopieBilder, f.RingBilder);
            var laeuft = await Bilder(120);
            Pruefe("alter Weg erwartet (Ring hier nicht moeglich)", laeuft && f.KopieBilder - k0 >= 120 && f.RingBilder == r0 && f.Zeiten.Kopf.Contains("3D-Ausgabe: alter Weg", StringComparison.Ordinal),
                string.Create(inv, $"{f.WegText}, Kopie-Bilder +{f.KopieBilder - k0}, Ring-Bilder +{f.RingBilder - r0}, Bilder liefen {laeuft}"));
            return funde;
        }
        Pruefe("Weg", f.Weg == GlFlaeche.Ausgabe.Ring, f.WegText);
        var (tex, ring, kopie) = (f.TexturenAngelegt, f.RingBilder, f.KopieBilder);
        var lief = await Bilder(120);
        Pruefe("120 Bilder ohne neue Textur und ohne Kopie", lief && f.TexturenAngelegt == tex && f.RingBilder - ring >= 120 && f.KopieBilder == kopie,
            string.Create(inv, $"Texturen angelegt {tex} -> {f.TexturenAngelegt}, Ring-Bilder +{f.RingBilder - ring}, Kopie-Bilder +{f.KopieBilder - kopie}, Bilder liefen {lief}"));
        Pruefe("Bericht nennt den Weg", f.Zeiten.Kopf.Contains("3D-Ausgabe: Ring", StringComparison.Ordinal), f.Zeiten.Kopf.Split('\n')[0]);
        // Gegenprobe 1: alter Weg (wie Notschalter) zeichnet weiter, jetzt kopiert Avalonia jedes Bild
        var gewechselt = 0;
        void Gezaehlt() => gewechselt++;
        f.WegGewechselt += Gezaehlt;
        try
        {
            f.AufKopieWechseln("Gegenprobe Start-Test");
            var weiter = await Bereit();
            kopie = f.KopieBilder;
            ring = f.RingBilder;
            weiter = weiter && await Bilder(30);
            Pruefe("Gegenprobe alter Weg zeichnet mit Kopie", weiter && f.Weg == GlFlaeche.Ausgabe.Kopie && f.KopieBilder - kopie >= 30 && f.RingBilder == ring && gewechselt == 1,
                string.Create(inv, $"{f.WegText}, Kopie-Bilder +{f.KopieBilder - kopie}, Ring-Bilder +{f.RingBilder - ring}, gemeldet {gewechselt}, Bilder liefen {weiter}"));
            Pruefe("Gegenprobe Bericht nennt alten Weg", f.Zeiten.Kopf.Contains("3D-Ausgabe: alter Weg", StringComparison.Ordinal), f.Zeiten.Kopf.Split('\n')[0]);
            // zurueck auf den Ring
            f.RingWiederFuerTests();
            var zurueck = await Bereit();
            Pruefe("wieder Ring", zurueck && f.Weg == GlFlaeche.Ausgabe.Ring, f.WegText + ", bereit " + zurueck);
            // Fehler beim Bildschirm: die Flaeche wechselt von allein, das Bild laeuft weiter (nicht schwarz)
            f.FehlerFuerTests("vorgetaeuscht");
            await Bilder(3);
            var nachFehler = await Bereit();
            kopie = f.KopieBilder;
            nachFehler = nachFehler && await Bilder(30);
            Pruefe("Fehler beim Bildschirm schaltet auf alten Weg", nachFehler && f.Weg == GlFlaeche.Ausgabe.Kopie && f.WegGrund.Contains("vorgetaeuscht", StringComparison.Ordinal)
                && f.KopieBilder - kopie >= 30 && gewechselt == 2,
                string.Create(inv, $"{f.WegText}, Kopie-Bilder +{f.KopieBilder - kopie}, gemeldet {gewechselt}, Bilder liefen {nachFehler}"));
        }
        finally
        {
            f.WegGewechselt -= Gezaehlt;
            f.RingWiederFuerTests();
        }
        var ende = await Bereit();
        Pruefe("am Ende wieder Ring", ende && f.Weg == GlFlaeche.Ausgabe.Ring, f.WegText + ", bereit " + ende);
        return funde;
    }
}
