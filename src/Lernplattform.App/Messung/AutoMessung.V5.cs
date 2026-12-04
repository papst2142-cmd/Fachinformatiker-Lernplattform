using System.Globalization;
using System.IO.Compression;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Diagnose;
using Lernplattform.Core.Pakete;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Programm;
using Lernplattform.Spiel;
using Lernplattform.Views;

namespace Lernplattform.Messung;

/// <summary>
/// Welle Grafik G3b (V5 „Speicher mehrerer Staedte“, Weisung P12-581, Kurzplan P12-350 Abnahmesaetze S1 bis S4, Nico P12-573
/// 4a und 5a): mit drei Paketen (Probe-Paket in der Groesse von Stadt 1 = Kopie von Stadt 1 mit eigener Kennung, Testkarte 256,
/// kleine Probe-Stadt) vier Fahrten hin und zurueck. Je Fahrt: Speicher (verwaltet nach voller Bereinigung, Arbeitsspeicher,
/// Netze auf der Grafikkarte) in Stadt 1 vorher, in der zweiten Stadt, zurueck in Stadt 1 und der Hoechststand beim Umsteigen;
/// die alte Stadt muss danach ganz frei sein (schwache Verweise auf Spiel, Szene und Stadt), Gegenprobe „festgehalten = rot“.
/// Der Fahrplan baut keine Paket-Stadt und haelt keine (S3).
/// </summary>
public static partial class AutoMessung
{
    /// <summary>Kennung des Probe-Pakets in der Groesse von Stadt 1 (nur Testdaten, entsteht im Start-Test aus der Stadt-1-Datei).</summary>
    private const string V5Gross = "probe_gross";

    private const string V5Karte = "probe_testkarte";

    /// <summary>Teil nur fuer V5 (lokal: LERNPLATTFORM_MESSUNG_TEIL=v5).</summary>
    public const string TeilV5 = "v5";

    /// <summary>S1: Speicher zurueck in Stadt 1 hoechstens um diesen Anteil ueber vorher.</summary>
    private const double V5Spanne = 0.10;

    private static async Task<int> SpeicherV5Async(MainView ansicht)
    {
        var inv = CultureInfo.InvariantCulture;
        var funde = 0;
        void Pruefe(string punkt, bool ok, string wert)
        {
            Messwerte.Notiere("Speicher V5: " + punkt + ": " + wert);
            if (!ok)
            {
                Messwerte.Notiere("  FEHLER: Speicher V5 " + punkt + ": " + wert);
                funde++;
            }
        }
        var seite = await SpielSeiteAsync(ansicht);
        if (seite?.Spiel is null || seite.Tafel is null || SpielStart.Aktiv is not { } sitzung)
        {
            Pruefe("Spielseite", false, "nicht gebaut");
            return funde;
        }
        var quelle = PaketQuelleAnlegen(mitVarianten: false);
        if (quelle is null || !V5GrossAnlegen(quelle))
        {
            Pruefe("Testquelle", false, "Probe-Pakete nicht gefunden");
            PaketQuelleWeg(quelle);
            return funde;
        }
        File.WriteAllBytes(Path.Combine(quelle, "probe_klein_1.fipaket"), File.ReadAllBytes(Path.Combine(EchtOrdner, "probe_klein_1.fipaket")));
        PaketDienst.NeuFuerTests();
        var verwaltung = sitzung.Verwaltung;
        var alterLauf = verwaltung.Lauf;
        var alteWahl = sitzung.PlatzGewaehlt;
        string? lauf = null;
        try
        {
            var platz = Enumerable.Range(1, 9).Select(p => (long)p).First(p => verwaltung.Belegung().LaufAuf(p) is null);
            lauf = verwaltung.NeuerLauf(platz);
            verwaltung.ZumSchreiben().Profil("Nico", new PyObjekt { { "haut", "hell" }, { "frisur", "kurz" }, { "haarfarbe", "braun" }, { "oberteil", "cyan" }, { "kreis", "cyan" } }, Ereignisse.Normal);
            sitzung.PlatzGewaehlt = true;
            sitzung.Abgleichen();
            seite.TafelZeigen();
            seite.Tafel.IsVisible = false;
            await ansicht.BildFertigAsync();
            var spiel = sitzung.Spiel;
            spiel.GeheZu(Stadt.Bahnhof);
            spiel.SofortAnkommen();
            await ansicht.BildFertigAsync();

            // S3: drei Pakete laden; der Fahrplan nennt sie, baut aber keine Paket-Stadt (gehalten wird nichts)
            await PaketDienst.Verwaltung.SuchenAsync();
            foreach (var k in new[] { V5Gross, V5Karte, ZugPaket })
            {
                var grund = await SpielZug.LadenAsync(sitzung, k);
                Pruefe("Paket " + k + " geladen", grund is null, grund ?? "ok");
            }
            spiel.FahrplanNeu();
            await ansicht.BildFertigAsync();
            var plan = sitzung.Fahrplan?.Invoke() ?? [];
            var imPlan = plan.Where(p => p.Kennung is not null && p.Fahrbar).Select(p => p.Kennung!).Order(StringComparer.Ordinal).ToList();
            Pruefe("S3 Fahrplan ohne gehaltene Paket-Stadt", imPlan.SequenceEqual(new[] { V5Gross, ZugPaket, V5Karte }.Order(StringComparer.Ordinal))
                && sitzung.GehalteneStaedte.Count == 0,
                "fahrbar: " + string.Join(", ", imPlan) + " | gehalten: " + (sitzung.GehalteneStaedte.Count == 0 ? "keine" : string.Join(", ", sitzung.GehalteneStaedte)));

            // Gegenprobe S3: der Fahrplan wie bis A 1.46.0 haelt jede Paket-Stadt (die Pruefung erkennt das)
            SpielSitzung.FahrplanHaeltAltFuerTests = true;
            try
            {
                _ = sitzung.Fahrplan?.Invoke();
                Pruefe("Gegenprobe S3 Fahrplan haelt", sitzung.GehalteneStaedte.Count == 3, "gehalten: " + string.Join(", ", sitzung.GehalteneStaedte));
            }
            finally
            {
                SpielSitzung.FahrplanHaeltAltFuerTests = false;
            }
            // die Gegenprobe gibt mit dem naechsten Umsteigen frei; vorher ausdruecklich leeren (gleicher Weg wie nach dem Umsteigen)
            sitzung.StaedteFreigebenFuerTests();
            Pruefe("Nach der Gegenprobe frei", sitzung.GehalteneStaedte.Count == 0, sitzung.GehalteneStaedte.Count == 0 ? "keine" : string.Join(", ", sitzung.GehalteneStaedte));

            // S1/S2: vier Fahrten hin und zurueck (Stadt-1-Groesse, Testkarte, Stadt-1-Groesse, Testkarte)
            await V5RuhigAsync(ansicht, seite);
            var vorher = SpeicherJetzt();
            Messwerte.Notiere("Speicher V5: Stadt 1 vor der ersten Fahrt: " + vorher.Text);
            var ziele = new[] { V5Gross, V5Karte, V5Gross, V5Karte };
            var zurueck = new List<V5Speicher>();
            for (var fahrt = 0; fahrt < ziele.Length; fahrt++)
            {
                var ziel = ziele[fahrt];
                SpielSitzung.LetztesAufraeumen = null;
                var hin = await V5FahrtAsync(ansicht, seite, sitzung, ziel);
                var dort = SpeicherJetzt();
                Pruefe($"Fahrt {fahrt + 1} nach {ziel}", hin.Angekommen, hin.Angekommen ? "angekommen" : "NICHT angekommen");
                var aufHin = SpielSitzung.LetztesAufraeumen;
                var schwach = V5Schwach(sitzung.Spiel);
                SpielSitzung.LetztesAufraeumen = null;
                // zurueck ohne Szene am Bahnhof (wie ohne 3D): prueft auch diesen Weg und spart im Teil spiel Zeit
                var mitBild = sitzung.MitBild;
                sitzung.MitBild = () => false;
                (bool Angekommen, V5Speicher Hoechst) heim;
                try
                {
                    heim = await V5FahrtAsync(ansicht, seite, sitzung, StadtSpiel.ZugStadt1);
                }
                finally
                {
                    sitzung.MitBild = mitBild;
                }
                var danach = SpeicherJetzt();
                zurueck.Add(danach);
                var aufHeim = SpielSitzung.LetztesAufraeumen;
                var frei = V5Frei(schwach);
                Pruefe($"Fahrt {fahrt + 1} Aufraeumen nach dem Umsteigen", aufHin is not null && aufHeim is not null, $"hin {V5Auf(aufHin)}, zurueck {V5Auf(aufHeim)}");
                Pruefe($"Fahrt {fahrt + 1} zurueck", heim.Angekommen && sitzung.Spiel.Stadt.Kennung is null, heim.Angekommen ? "in Stadt 1" : "NICHT in Stadt 1");
                Messwerte.Notiere(string.Create(inv, $"Speicher V5: Fahrt {fahrt + 1} ({ziel}): dort {dort.Text}; Hoechststand hin {hin.Hoechst.Text}, zurueck {heim.Hoechst.Text}; zurueck in Stadt 1 {danach.Text}"));
                Pruefe($"S2 Fahrt {fahrt + 1} alte Stadt frei", frei.Length == 0, frei.Length == 0 ? "Spiel, Szene und Stadt frei" : "noch da: " + frei);
                Pruefe($"S2 Fahrt {fahrt + 1} keine Paket-Stadt gehalten", sitzung.GehalteneStaedte.Count == 0,
                    sitzung.GehalteneStaedte.Count == 0 ? "keine" : string.Join(", ", sitzung.GehalteneStaedte));
            }
            foreach (var (s, i) in zurueck.Select((s, i) => (s, i)))
            {
                // S1 „kein Wachsen“: je Speicherart hoechstens 10 % mehr als vorher; weniger ist kein Fund (an der Bahnhofs-Stelle
                // liegen nach der Rueckfahrt weniger Kacheln auf der Grafikkarte als nach dem Gang dorthin), die Abweichung steht mit Vorzeichen da
                var abw = vorher.Verwaltet == 0 ? 0 : (s.Verwaltet - vorher.Verwaltet) / (double)vorher.Verwaltet;
                var abwGl = vorher.GlBytes == 0 ? 0 : (s.GlBytes - vorher.GlBytes) / (double)vorher.GlBytes;
                var abwP = vorher.Prozess == 0 ? 0 : (s.Prozess - vorher.Prozess) / (double)vorher.Prozess;
                Pruefe($"S1 Fahrt {i + 1} Speicher wie vorher", abw <= V5Spanne && abwGl <= V5Spanne && abwP <= V5Spanne,
                    string.Create(inv, $"verwaltet {s.Verwaltet / 1048576.0:0.0} MB (vorher {vorher.Verwaltet / 1048576.0:0.0}, {abw * 100:+0.0;-0.0} %), Grafikkarte {s.GlBytes / 1048576.0:0.0} MB (vorher {vorher.GlBytes / 1048576.0:0.0}, {abwGl * 100:+0.0;-0.0} %), Arbeitsspeicher {s.Prozess / 1048576} MB (vorher {vorher.Prozess / 1048576}, {abwP * 100:+0.0;-0.0} %), Grenze {V5Spanne * 100:0} %"));
            }

            // Gegenprobe S2: eine gehaltene Stadt wird gefunden (die jetzige haelt die Sitzung fest; ohne eigene Fahrt, spart Zeit im Teil spiel)
            var gefunden = V5Frei(V5Schwach(sitzung.Spiel));
            Pruefe("Gegenprobe festgehalten", gefunden == "Spiel, Szene, Stadt", gefunden.Length > 0 ? "festgehalten erkannt: " + gefunden : "NICHT erkannt");
        }
        catch (Exception x) when (x is SpielFehler or InvalidOperationException or IOException)
        {
            Pruefe("Ablauf", false, x.GetType().Name + ": " + x.Message);
        }
        finally
        {
            if (lauf is not null)
            {
                verwaltung.LaufLoeschen(lauf);
                if (alterLauf is not null)
                {
                    verwaltung.LaufWaehlen(alterLauf);
                }
            }
            sitzung.PlatzGewaehlt = alteWahl;
            sitzung.Abgleichen();
            PaketQuelleWeg(quelle);
            await ansicht.BildFertigAsync();
        }
        return funde;
    }

    private static string V5Auf((double Ms, long Vorher, long Nachher)? a) => a is { } x
        ? string.Create(CultureInfo.InvariantCulture, $"{x.Ms:0} ms, Arbeitsspeicher {x.Vorher / 1048576} -> {x.Nachher / 1048576} MB")
        : "nicht gelaufen";

    private readonly record struct V5Speicher(long Verwaltet, long Prozess, long GlBytes, long GlZahl)
    {
        public string Text => string.Create(CultureInfo.InvariantCulture,
            $"verwaltet {Verwaltet / 1048576.0:0.0} MB, Arbeitsspeicher {Prozess / 1048576} MB, Grafikkarte {GlBytes / 1048576.0:0.0} MB in {GlZahl} Netzen");
    }

    /// <summary>
    /// Bis die Stadt nichts mehr nachlaedt (hoechstens 5 s) und ihre Bodenkarte fertig ist (A 1.51.0, im Hintergrund, hoechstens
    /// weitere 30 s), dann noch zehn Bilder. Ohne das zweite Warten misst V5 die Zwischenfelder der laufenden Rechnung mit (bis zu
    /// 80 MB, mal in „vorher“, mal in „zurueck“): kein Leck, aber Zufall in beide Richtungen (falsches Rot und falsches Gruen).
    /// </summary>
    private static async Task V5RuhigAsync(MainView ansicht, SpielSeite seite)
    {
        for (var i = 0; i < 100 && seite.Flaeche.LaedtVor; i++)
        {
            await Task.Delay(50);
            await ansicht.BildFertigAsync();
        }
        for (var i = 0; i < 600 && seite.Flaeche.BodenkarteAussteht; i++)
        {
            await Task.Delay(50);
            await ansicht.BildFertigAsync();
        }
        for (var i = 0; i < 10; i++)
        {
            await ansicht.BildFertigAsync();
        }
    }

    /// <summary>Speicher nach voller Bereinigung mit Verdichten (wie das Aufraeumen nach dem Umsteigen, damit vorher und nachher gleich gemessen sind).</summary>
    private static V5Speicher SpeicherJetzt()
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
        System.Runtime.GCSettings.LargeObjectHeapCompactionMode = System.Runtime.GCLargeObjectHeapCompactionMode.CompactOnce;
        GC.Collect(2, GCCollectionMode.Aggressive, blocking: true, compacting: true);
        var verwaltet = GC.GetTotalMemory(true);
        var gl = StadtFlaeche.NetzeAufGrafikkarte;
        return new(verwaltet, Environment.WorkingSet, gl.Bytes, gl.Zahl);
    }

    /// <summary>
    /// Eine Fahrt mit dem Zug (Szene am Bahnhof bis zum Ende), dabei je Bild der Hoechststand (verwaltet ohne Bereinigung,
    /// Arbeitsspeicher, Grafikkarte).
    /// </summary>
    private static async Task<(bool Angekommen, V5Speicher Hoechst)> V5FahrtAsync(MainView ansicht, SpielSeite seite, SpielSitzung sitzung, string ziel)
    {
        var vor = sitzung.Spiel;
        if (vor.Jetzt.Ort != Stadt.Bahnhof)
        {
            vor.GeheZu(Stadt.Bahnhof);
            vor.SofortAnkommen();
            await ansicht.BildFertigAsync();
        }
        var (hv, hp, hg, hz) = (0L, 0L, 0L, 0L);
        void Bild()
        {
            var gl = StadtFlaeche.NetzeAufGrafikkarte;
            hv = Math.Max(hv, GC.GetTotalMemory(false));
            hp = Math.Max(hp, Environment.WorkingSet);
            hg = Math.Max(hg, gl.Bytes);
            hz = Math.Max(hz, gl.Zahl);
        }
        seite.Flaeche.BildGezeichnet += Bild;
        try
        {
            vor = sitzung.Spiel;
            sitzung.ZugFahren(ziel);
            await ZugszeneAbwartenAsync(ansicht, seite, sitzung, vor);
            await ansicht.BildFertigAsync();
            // die Zielstadt laedt ihre Kacheln nach: warten, bis nichts mehr hochgeladen wird
            await V5RuhigAsync(ansicht, seite);
        }
        finally
        {
            seite.Flaeche.BildGezeichnet -= Bild;
        }
        var an = ziel == StadtSpiel.ZugStadt1 ? sitzung.Spiel.Stadt.Kennung is null : sitzung.Spiel.Stadt.Kennung == ziel;
        return (an && !ReferenceEquals(sitzung.Spiel, vor), new(hv, hp, hg, hz));
    }

    /// <summary>Schwache Verweise auf Spiel, Szene und Stadt (eigene Methode, damit kein lokaler Verweis sie haelt).</summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static (WeakReference Spiel, WeakReference Szene, WeakReference Stadt) V5Schwach(StadtSpiel spiel) =>
        (new WeakReference(spiel), new WeakReference(spiel.Szene), new WeakReference(spiel.Stadt));

    /// <summary>Was nach voller Bereinigung noch lebt ("" = alles frei).</summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static string V5Frei((WeakReference Spiel, WeakReference Szene, WeakReference Stadt) s)
    {
        for (var i = 0; i < 2; i++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
        }
        var noch = new List<string>();
        if (s.Spiel.IsAlive)
        {
            noch.Add("Spiel");
        }
        if (s.Szene.IsAlive)
        {
            noch.Add("Szene");
        }
        if (s.Stadt.IsAlive)
        {
            noch.Add("Stadt");
        }
        return string.Join(", ", noch);
    }

    /// <summary>
    /// Nico P12-573 4a: Probe-Paket in der Groesse von Stadt 1 = die geltende Stadt-1-Datei mit eigener Kennung (nur Testdaten,
    /// nur in der Testquelle des Start-Tests, nie im Repo als Paket).
    /// </summary>
    private static bool V5GrossAnlegen(string quelle)
    {
        const string ordner = "inhalte_csharp/spiel/stadtbau";
        var aktiv = Path.Combine(ordner, "aktiv.json");
        if (!File.Exists(aktiv) || JsonNode.Parse(File.ReadAllText(aktiv))?["stadt1"]?.GetValue<int>() is not { } nr
            || Path.Combine(ordner, "stadt1_fassung" + nr.ToString(CultureInfo.InvariantCulture) + ".fistadt") is not { } datei || !File.Exists(datei))
        {
            return false;
        }
        var stadt = File.ReadAllBytes(datei);
        // „braucht_app“ wie das echte Probe-Paket (keine feste Version im Start-Test, Sammelliste 78)
        string? braucht;
        using (var klein = ZipFile.OpenRead(Path.Combine(EchtOrdner, "probe_klein_1.fipaket")))
        using (var k = klein.GetEntry(Paket.KopfDatei)!.Open())
        {
            braucht = JsonNode.Parse(k)?["braucht_app"]?.GetValue<string>();
        }
        if (braucht is null)
        {
            return false;
        }
        var kopf = new JsonObject
        {
            ["art"] = Paket.ArtStadt,
            ["braucht_app"] = braucht,
            ["dateien"] = new JsonObject
            {
                [Paket.StadtDatei] = new JsonObject
                {
                    ["groesse"] = stadt.Length,
                    ["sha256"] = Convert.ToHexStringLower(SHA256.HashData(stadt)),
                },
            },
            ["format"] = 1,
            ["kennung"] = V5Gross,
            ["name"] = "Probe: Stadt 1 (Kopie)",
            ["stand"] = 1,
            ["text"] = "Stadt 1 als Paket mit eigener Kennung (nur Tests, Speicher V5)",
        };
        using var aus = new MemoryStream();
        using (var zip = new ZipArchive(aus, ZipArchiveMode.Create, true))
        {
            using (var s = zip.CreateEntry(Paket.KopfDatei).Open())
            {
                s.Write(Encoding.UTF8.GetBytes(kopf.ToJsonString()));
            }
            using (var s = zip.CreateEntry(Paket.StadtDatei).Open())
            {
                s.Write(stadt);
            }
        }
        File.WriteAllBytes(Path.Combine(quelle, V5Gross + "_1.fipaket"), aus.ToArray());
        return true;
    }
}
