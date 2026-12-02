using System.Diagnostics;
using System.Globalization;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Spiel;
using Lernplattform.Views;

namespace Lernplattform.Messung;

/// <summary>
/// Welle Grafik G2b (A 1.45.0, Weisung P12-567, Abnahmesaetze Z1 bis Z4 aus P12-346): der eigene Zeichen-Strang.
/// Z1/Z3: jedes Bild wird im Zeichen-Strang gezeichnet (nie auf der Oberflaeche), die Oberflaeche rechnet nur die Lage; dazu die
/// Teilzeiten vorn/hinten und die laengsten Stuecke der Oberflaeche (Faden-Waechter) mit und ohne Strang.
/// Z2: ein kuenstlicher Block von 200 ms auf der Oberflaeche: das Bild laeuft weiter (Zwischenbilder), keine Luecke ueber
/// 2 Takte; Gegenprobe ohne Strang: Luecke ueber 200 ms.
/// Z4: ein vorgetaeuschter Fehler im Strang schaltet die Flaeche von allein auf den Weg ohne Strang, das Bild laeuft weiter, kein
/// Absturz; danach wieder mit Strang.
/// </summary>
public static partial class AutoMessung
{
    /// <summary>Lokaler Teil nur fuer den Zeichen-Strang (3D-Ausgabe und dieser Messpunkt).</summary>
    public const string TeilStrang = "strang";

    /// <summary>Kuenstlicher Block der Oberflaeche (Z2).</summary>
    public const int StrangBlockMs = 200;

    private static async Task<int> ZeichenStrangAsync(MainView ansicht)
    {
        var inv = CultureInfo.InvariantCulture;
        var funde = 0;
        void Pruefe(string punkt, bool ok, string wert)
        {
            Messwerte.Notiere("Spiel: Zeichen-Strang " + punkt + ": " + wert);
            if (!ok)
            {
                Messwerte.Notiere("  FEHLER: Spiel Zeichen-Strang " + punkt + ": " + wert);
                funde++;
            }
        }
        var seite = await SpielSeiteAsync(ansicht);
        if (seite?.Spiel is null)
        {
            Messwerte.Notiere("  FEHLER: Spiel Zeichen-Strang: Spielseite nicht gebaut");
            return 1;
        }
        if (!await GlAbwartenAsync(seite))
        {
            Messwerte.Notiere("Spiel: Zeichen-Strang: ohne OpenGL nicht geprueft (prueft die 3D-Ausgabe)");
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
        await Bilder(10);
        if (f.Weg != GlFlaeche.Ausgabe.Ring)
        {
            // Windows (ANGLE) und macOS zeichnen ueber den alten Weg (prueft die 3D-Ausgabe): dort gibt es keinen eigenen Strang
            Pruefe("ohne Ring kein Strang", !f.StrangAktiv, f.WegText + "; " + f.StrangText);
            return funde;
        }
        Pruefe("Strang aktiv (Z1)", f.StrangAktiv && f.Zeiten.Kopf.Contains("3D-Strang: eigener Zeichen-Strang", StringComparison.Ordinal), f.StrangText);

        // Z3: 120 Bilder, jedes im Strang gezeichnet; Teilzeiten und laengste Stuecke der Oberflaeche
        var ui = Environment.CurrentManagedThreadId;
        var (sb, rb) = (f.StrangBilder, f.RingBilder);
        var vorne = new List<double>();
        var hinten = new List<double>();
        void Teilzeiten()
        {
            vorne.Add(f.LetzteVorneMs);
            hinten.Add(f.LetzteHintenMs);
        }
        f.BildGezeichnet += Teilzeiten;
        var waechter = new FadenWaechter();
        waechter.Starten();
        bool lief;
        try
        {
            lief = await Bilder(120);
        }
        finally
        {
            waechter.Beenden();
            f.BildGezeichnet -= Teilzeiten;
        }
        var strangUi = waechter.GroesstesMs;
        Pruefe("120 Bilder im Strang gezeichnet (Z3)", lief && f.StrangBilder - sb >= 120 && f.RingBilder - rb == f.StrangBilder - sb && f.ZeichenFaden != ui,
            string.Create(inv, $"Strang-Bilder +{f.StrangBilder - sb}, Ring-Bilder +{f.RingBilder - rb}, Zeichen-Faden {f.ZeichenFaden}, Oberflaeche {ui}, Bilder liefen {lief}"));
        Messwerte.Notiere(string.Create(inv,
            $"Spiel: Zeichen-Strang Teilzeiten (Z3): Oberflaeche vorn Mittel {Mittel(vorne):0.00} ms, hoechstens {Hoechst(vorne):0.00} ms; Strang zeichnet Mittel {Mittel(hinten):0.00} ms, hoechstens {Hoechst(hinten):0.00} ms; laengstes Stueck der Oberflaeche {strangUi:0.0} ms"));

        // Z2: 200 ms Block auf der Oberflaeche, Bild laeuft weiter
        var (luecke, takt, zwischen) = await BlockMessenAsync(f);
        Pruefe("200 ms Block, Bild laeuft weiter (Z2)", luecke <= Zeichenstrangwahl.LueckeHoechstensTakte * takt && zwischen > 0,
            string.Create(inv, $"groesste Luecke {luecke:0.0} ms, Grenze {Zeichenstrangwahl.LueckeHoechstensTakte * takt:0.0} ms (2 Takte zu {takt:0.0} ms), Zwischenbilder {zwischen}"));

        // Gegenprobe Z2 und Z3: ohne Strang (wie bis A 1.44.0) steht das Bild im Block, die Oberflaeche zeichnet selbst
        f.StrangAusFuerTests("Gegenprobe Start-Test");
        try
        {
            await Bilder(5);
            var w2 = new FadenWaechter();
            w2.Starten();
            try
            {
                await Bilder(120);
            }
            finally
            {
                w2.Beenden();
            }
            Messwerte.Notiere(string.Create(inv, $"Spiel: Zeichen-Strang Gegenprobe ohne Strang: laengstes Stueck der Oberflaeche {w2.GroesstesMs:0.0} ms (mit Strang {strangUi:0.0} ms)"));
            var (l2, t2, z2) = await BlockMessenAsync(f);
            Pruefe("Gegenprobe ohne Strang: Bild steht im Block", !f.StrangAktiv && l2 >= StrangBlockMs && z2 == 0,
                string.Create(inv, $"{f.StrangText}, groesste Luecke {l2:0.0} ms (Takt {t2:0.0} ms), Zwischenbilder {z2}"));
        }
        finally
        {
            f.StrangWiederFuerTests();
        }
        await Bilder(10);
        Pruefe("wieder mit Strang", f.StrangAktiv, f.StrangText);

        // Z4: Fehler im Strang schaltet von allein auf den Weg ohne Strang, das Bild laeuft weiter
        var gewechselt = 0;
        void Gezaehlt() => gewechselt++;
        f.StrangGewechselt += Gezaehlt;
        try
        {
            f.StrangFehlerFuerTests("vorgetaeuscht");
            await Bilder(5);
            rb = f.RingBilder;
            var weiter = await Bilder(30);
            Pruefe("Fehler im Strang: Rueckfall von allein (Z4)", weiter && !f.StrangAktiv && f.Weg == GlFlaeche.Ausgabe.Ring && (f.StrangAusGrund ?? "").Contains("vorgetaeuscht", StringComparison.Ordinal)
                && f.RingBilder - rb >= 30 && gewechselt == 1 && f.Zeiten.Kopf.Contains("3D-Strang: ohne eigenen Strang", StringComparison.Ordinal),
                string.Create(inv, $"{f.StrangText}, Ring-Bilder +{f.RingBilder - rb}, gemeldet {gewechselt}, Bilder liefen {weiter}"));
        }
        finally
        {
            f.StrangGewechselt -= Gezaehlt;
            f.StrangWiederFuerTests();
        }
        await Bilder(10);
        Pruefe("am Ende wieder mit Strang", f.StrangAktiv, f.StrangText);
        return funde;
    }

    /// <summary>
    /// Z2: Dauerlauf (Autos fahren, Bilder laufen), 1 s Bilder, dann <see cref="StrangBlockMs"/> ms Block auf der Oberflaeche, danach
    /// 0,5 s. Rueckgabe: groesste Luecke zwischen gezeigten Bildern im Block, Takt der Pruefung, Zwischenbilder im Block.
    /// </summary>
    private static async Task<(double Luecke, double Takt, long Zwischen)> BlockMessenAsync(StadtFlaeche f)
    {
        var dauer = f.Dauerlauf;
        f.Dauerlauf = true;
        try
        {
            var ab = Stopwatch.GetTimestamp();
            f.AnfordernBild();
            await Task.Delay(1000);
            var blockAb = Stopwatch.GetTimestamp();
            var z0 = f.ZwischenBilder;
            Thread.Sleep(StrangBlockMs);
            var blockBis = Stopwatch.GetTimestamp();
            var z1 = f.ZwischenBilder;
            await Task.Delay(500);
            double Ms(long t) => Stopwatch.GetElapsedTime(ab, t).TotalMilliseconds;
            var zeiten = f.GezeigtSeit(ab).Select(Ms).ToArray();
            var vorher = zeiten.Where(t => t <= Ms(blockAb)).ToArray();
            var hz = Systemwerte.Bildwiederholrate > 0 ? Systemwerte.Bildwiederholrate : 60;
            var takt = Zeichenstrangwahl.TaktFuerPruefung(1000.0 / hz, Zeichenstrangwahl.Abstaende(vorher));
            var (von, bis) = (Ms(blockAb), Ms(blockBis));
            var imBlock = zeiten.Where(t => t >= von - 60 && t <= bis + 60).Select(t => (t - von).ToString("0", CultureInfo.InvariantCulture));
            Messwerte.Notiere("Spiel: Zeichen-Strang Block " + (f.StrangAktiv ? "mit" : "ohne") + " Strang, gezeigte Bilder ab Blockbeginn in ms (Block "
                + StrangBlockMs + " ms): " + string.Join(" ", imBlock));
            return (Zeichenstrangwahl.GroessteLuecke(zeiten, von, bis), takt, z1 - z0);
        }
        finally
        {
            f.Dauerlauf = dauer;
        }
    }

    private static double Mittel(List<double> w) => w.Count == 0 ? 0 : w.Average();

    private static double Hoechst(List<double> w) => w.Count == 0 ? 0 : w.Max();
}
