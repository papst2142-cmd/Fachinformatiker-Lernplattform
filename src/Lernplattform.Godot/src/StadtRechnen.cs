using System.Globalization;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Stadtbau;

namespace Lernplattform.GodotSpiel;

/// <summary>
/// Phase 1 (Weisung GP-31 B, Frage 2a): die Stadt beim Start mit unserer Engine rechnen, genau wie der Ausleser der
/// Godot-Probe (der wiederum wie <c>SpielStart</c> der App baut): geltende Stadt-Fassung (aktiv.json), breite Grundrisse,
/// geaenderte Raeume, Inhalt mit Moebeln, Szene im Winter mit Fest weihnachten (wie die Probe, Tor 1). Die Netze kommen
/// direkt aus der Engine in <see cref="Stadtdaten"/> (keine Datei dazwischen). Alle Quelldateien liest <paramref name="lesen"/>
/// aus dem Programm selbst (eingebettet wie in der App). Ohne Schere/Auflagen (Entwurf bleibt in der Probe).
/// </summary>
public static class StadtRechnen
{
    /// <summary>Netze, gleiche Bytes nur einmal (wie der Ausleser); Arten: 10 Boden, 11 Fernkaesten, 12/13 Stadtteil mit/ohne
    /// Kleingruen, 1 Haus, 4 Ampellicht, 5 Instanz-Satz.</summary>
    public static Stadtdaten Rechnen(Func<string, byte[]?> lesen, Action<string>? protokoll = null)
    {
        var uhr = System.Diagnostics.Stopwatch.StartNew();
        byte[] Muss(string pfad) => lesen(pfad) ?? throw new FileNotFoundException(pfad);
        var lernen = Core.Inhalte.Lerninhalte.Laden(n => Muss("inhalte/" + n + ".json"));
        SpielThemen.Standard ??= new SpielThemen(lernen);
        var breit = GrundrisseBreit.Lesen(lesen(GrundrisseBreit.Datei));
        var fassung = SpielRaumErsatz.Fassung(GrundrisseBreit.Fassung(AktiveFassung.Laden(lesen), breit));
        var karte = PythonJson.Utf8(PythonJson.Standard(fassung.Karte));
        var inhalt0 = SpielInhalt.Laden(name => name == "orte" ? karte : lesen("inhalte/spiel/" + name + ".json"), null);
        var mitMoebeln = Geschaefte.NeueMoebelEinfuegen(inhalt0, Py.Lesen(Muss("inhalte_csharp/spiel/geschaefte.json")) as PyObjekt);
        var inhalt = SpielRaumErsatz.Inhalt(GrundrisseBreit.Einsetzen(mitMoebeln, GrundrisseBreit.Inhalt, breit), fassung);
        var stadt = fassung.StadtFuer(inhalt);
        var feste = Py.Lesen(Muss("inhalte_csharp/spiel/festzeiten.json")) as PyObjekt;
        var grafik = GrafikBibliothek.Laden(Muss("inhalte_csharp/grafik/modelle.bin"),
                Encoding.UTF8.GetString(Muss("inhalte_csharp/grafik/modelle.json")),
                Encoding.UTF8.GetString(Muss("inhalte_csharp/grafik/zuordnung.json")))
            .Mit(GrafikBibliothek.KatalogLaden(Muss("inhalte_csharp/grafik/katalog_verbaut.bin"),
                Encoding.UTF8.GetString(Muss("inhalte_csharp/grafik/katalog_verbaut.json"))));
        var ablauf = new Spielablauf(stadt.Inhalt);
        ablauf.Profil("Probe", new PyObjekt { { "haut", "hell" }, { "frisur", "kurz" }, { "haarfarbe", "braun" }, { "oberteil", "cyan" }, { "kreis", "cyan" } }, Ereignisse.Normal);
        var ladenMs = uhr.ElapsedMilliseconds;
        const Jahreszeit jahreszeit = Jahreszeit.Winter;
        var szene = StadtSzene.Bauen(stadt, ablauf.Stand, grafik, Festzeit.Weihnachten, feste, jahreszeit);
        var fertig = szene.Vorbereiten();
        var grundlage = szene.GrundlageVorbereiten();
        var kacheln = Stadtteile.Alle(szene.Breite, szene.Tiefe).ToList();
        var (mitPakete, ohnePakete) = szene.KachelnPacken(kacheln);
        var bauMs = uhr.ElapsedMilliseconds - ladenMs;

        var d = new Stadtdaten
        {
            Format = 2,
            Titel = $"Stadt 1, Fassung {fassung.Nummer}, Winter, Fest weihnachten, Engine-Stand {typeof(StadtSzene).Assembly.GetName().Version}",
            Breite = szene.Breite,
            Tiefe = szene.Tiefe,
            Meter = StadtSzene.Meter,
        };
        var nachSha = new Dictionary<string, int>(StringComparer.Ordinal);
        int Netz(string name, int art, Netz n)
        {
            var e = n.EckenFeld;
            var ix = n.IndizesFeld;
            using var sha = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            sha.AppendData(MemoryMarshal.AsBytes(e));
            sha.AppendData(MemoryMarshal.AsBytes(ix));
            var schluessel = Convert.ToHexString(sha.GetHashAndReset()) + art.ToString(CultureInfo.InvariantCulture);
            if (nachSha.TryGetValue(schluessel, out var schon))
            {
                return schon;
            }
            nachSha[schluessel] = d.Netze.Count;
            d.Netze.Add(new Stadtdaten.NetzDaten(name, art, e.ToArray(), MemoryMarshal.Cast<uint, int>(ix).ToArray(), true));
            return d.Netze.Count - 1;
        }
        Netz("boden", 10, grundlage.Boden);
        Netz("fernkaesten", 11, grundlage.FernKaesten);
        var kachelInfo = new List<(Stadtteile.Kachel K, int Mit, int Ohne, int[] HausMit, int[] HausOhne)>();
        foreach (var k in kacheln)
        {
            var pm = mitPakete.First(p => p.Kachel == k);
            var po = ohnePakete.First(p => p.Kachel == k);
            var name = $"kachel:{k.Spalte},{k.Reihe}";
            kachelInfo.Add((k, Netz(name + ":mit", 12, pm.Fest), Netz(name + ":ohne", 13, po.Fest),
                [.. pm.Haeuser.Select(h => Netz(name + ":haus:" + h.Haus.Id, 1, h.Netz))],
                [.. po.Haeuser.Select(h => Netz(name + ":haus_ohne:" + h.Haus.Id, 1, h.Netz))]));
        }
        for (var i = 0; i < grundlage.AmpelLichter.Count; i++)
        {
            Netz("ampel:" + i, 4, grundlage.AmpelLichter[i]);
        }
        var saetze = grundlage.Instanzen?.Saetze ?? [];
        foreach (var s in saetze)
        {
            var nr = Netz("instanz:" + s.Modell + "@" + s.Ziel, 5, s.Nah);
            // Werte des Instanz-Shaders je Satz wie StadtFlaeche.Instanzen (nahe Form): Tanne an, Saat, Breite, Hoehe, Fuss, Laub-Hoehe
            var streck = Tannenersatz.Streckung(s.Modell);
            var lagen = new float[s.Lagen.Length * 16];
            for (var i = 0; i < s.Lagen.Length; i++)
            {
                var m = s.Lagen[i];
                ReadOnlySpan<float> f = [m.M11, m.M12, m.M13, m.M14, m.M21, m.M22, m.M23, m.M24, m.M31, m.M32, m.M33, m.M34, m.M41, m.M42, m.M43, m.M44];
                f.CopyTo(lagen.AsSpan(i * 16));
            }
            d.Saetze.Add(new Stadtdaten.Satz(nr, streck is null ? 0f : 1f, (float)Tannenersatz.Saat, streck?.X ?? 1f, streck?.Y ?? 1f, streck?.Z ?? 0f,
                Laubersatz.SatzHoehe(s.Modell) ?? 0f, lagen));
            d.SatzGruen.Add(s.Ziel == Instanzen.Gruen);
        }
        // Laternen wie StadtFlaeche.Jahreszeiten (Lampenlicht im Shader, hoechstens 22)
        foreach (var l in szene.Laternen)
        {
            d.Lampen.Add((l.Ort.X + (l.Richtung.X * 0.15f), 0.75f, l.Ort.Y + (l.Richtung.Y * 0.15f)));
        }
        // Lichtkarte nur aus der Stadt-Datei (StadtSzene.LichtRechnen), nie selbst gerechnet
        if (szene.LichtRechnen().Result is { } licht)
        {
            (d.LichtBreite, d.LichtHoehe, d.LichtX, d.LichtZ, d.LichtZelle, d.LichtRg) = (licht.Breite, licht.Hoehe, licht.X, licht.Z, Lichtkarte.Zelle, licht.Rg);
        }
        // Laufraster und Bodenhoehe je Zelle (Mitte) fuer die Figur
        var weg = szene.Laufraster;
        d.Schritt = weg.Schritt;
        d.Spalten = (int)Math.Ceiling(szene.Breite / weg.Schritt);
        d.Zeilen = (int)Math.Ceiling(szene.Tiefe / weg.Schritt);
        d.Frei = new byte[((d.Spalten * d.Zeilen) + 7) / 8];
        d.Boden = new float[d.Spalten * d.Zeilen];
        for (var z = 0; z < d.Zeilen; z++)
        {
            for (var x = 0; x < d.Spalten; x++)
            {
                var i = (z * d.Spalten) + x;
                if (weg.IstFrei((x, z)))
                {
                    d.Frei[i / 8] |= (byte)(1 << (i % 8));
                }
                var (mx, mz) = weg.Mitte((x, z));
                d.Boden[i] = szene.BodenHoehe((float)mx, (float)mz);
            }
        }
        // Startpunkt wie im Spiel: Stehplatz des Start-Orts, sonst Mitte der Haeuser
        if (szene.Ort(((IStadtSicht)stadt).StartOrt) is { } startOrt)
        {
            (d.StartX, d.StartZ) = (startOrt.StehX, startOrt.StehZ);
        }
        else
        {
            var mx0 = szene.Haeuser.Count > 0 ? szene.Haeuser.Average(h => (h.Min.X + h.Max.X) / 2) : szene.Breite / 2;
            var mz0 = szene.Haeuser.Count > 0 ? szene.Haeuser.Average(h => (h.Min.Z + h.Max.Z) / 2) : szene.Tiefe / 2;
            var (fx, fz) = weg.Mitte(weg.NaechsteFreie(mx0, mz0) ?? (0, 0));
            (d.StartX, d.StartZ) = ((float)fx, (float)fz);
        }
        // Tageslicht im Winter je 10 Spielminuten (Hell, Ton, Nacht, Himmel) wie Tageslicht.Fuer
        for (var m = 0; m < 1440; m += 10)
        {
            var t = Tageslicht.Fuer(m, jahreszeit);
            d.Tageslicht.Add([t.Hell, t.Ton.X, t.Ton.Y, t.Ton.Z, t.Nacht, t.Himmel.X, t.Himmel.Y, t.Himmel.Z]);
        }
        // Stadtteile (GP-10)
        foreach (var (k, mit, ohne, hm, ho) in kachelInfo)
        {
            var (kugelMitte, halb) = Nachlader.Kugel(grundlage, k);
            var fb = grundlage.FernBereiche.TryGetValue(k, out var b) ? b : (0, 0);
            d.Kacheln.Add(new Stadtdaten.Kachel(k.Spalte, k.Reihe, k.Min.X, k.Min.Y, k.Max.X, k.Max.Y, kugelMitte.X, kugelMitte.Y, kugelMitte.Z, halb,
                fb.Item1, fb.Item2, mit, ohne, hm, ho));
        }
        d.Nah = Ladeplan.Nah;
        d.NahWeg = Ladeplan.NahWeg;
        d.LadenMs = ladenMs;
        d.BauenMs = bauMs;
        d.GesamtMs = uhr.ElapsedMilliseconds;
        protokoll?.Invoke(string.Create(CultureInfo.InvariantCulture,
            $"Stadt gerechnet: {d.Titel}; Inhalt {ladenMs} ms, Bauen {bauMs} ms, zusammen {d.GesamtMs} ms, Netze {d.Netze.Count}, Haeuser {fertig.Haeuser.Count}"));
        return d;
    }

    /// <summary>Pruefsummen je Netz wie stadt1_pruefsummen.txt des Auslesers (SHA-256 der Ecken- und Indexbytes, Name), zum
    /// Vergleich "bytegleich" mit der Probe.</summary>
    public static string Pruefsummen(Stadtdaten d)
    {
        var s = new StringBuilder();
        foreach (var n in d.Netze)
        {
            using var sha = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            sha.AppendData(MemoryMarshal.AsBytes(n.Ecken.AsSpan()));
            sha.AppendData(MemoryMarshal.AsBytes(n.Indizes.AsSpan()));
            s.Append(Convert.ToHexString(sha.GetHashAndReset())).Append(' ').Append(n.Name).Append('\n');
        }
        return s.ToString();
    }
}
