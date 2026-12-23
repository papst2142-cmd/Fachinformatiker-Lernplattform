using System.Globalization;
using System.Text;

namespace Lernplattform.Core.Spiel.Probe;

/// <summary>
/// Nachtrag 1 zu P7-13 (Wunsch 4): Zeitmessung je 3D-Bild (Abstand zum letzten Bild, Logik,
/// Vorbereitung, Zeichnen, Arbeit danach, Speicherbereinigung je Stufe, angelegter Speicher). Haelt die
/// letzten Bilder in einem festen Ring (je Bild nichts Neues im Speicher) und fasst je 10 Sekunden eine
/// Zeile zusammen. Der Text steht in <see cref="DateiName"/> im Datenordner und im Problembericht.
/// Nichts davon geht in den Spielstand.
/// Weisung P7-15 (Haenger): dazu die Luecke vom Ende des letzten Bildes bis zum Beginn dieses Bildes,
/// was in dieser Luecke auf dem Oberflaechen-Thread lief (Layout-Durchlaeufe, Layout der Spielseite,
/// eigene Auftraege wie die Textzeile), der Speicher nur im Bild und je Bild der Teil, dem die meiste
/// Zeit gehoert (<see cref="Teil"/>). Nur Messung, keine Grenze.
/// </summary>
public sealed class BildZeiten
{
    public const string DateiName = "spiel_bilder.log";
    public const int DateiMax = 16 * 1024;

    /// <summary>
    /// A 1.67.2 (Weisung GU-45al Punkt 3, Meldung GU-75): Grenze dieses Texts in Bytes (Vorgabe <see cref="DateiMax"/>). Der Godot-Teil
    /// setzt eine eigene, weil sein fester Kopf (Durchsicht-Wege, Zeitbuch, Eingabe-Messung) allein schon ueber 16 KB kommen kann.
    /// </summary>
    public int Max { get; set; } = DateiMax;

    /// <summary>A 1.67.2: Zeile am Ende, wenn selbst Kopf und feste Zeilen nicht in <see cref="Max"/> passen ({0} = Grenze in KB).</summary>
    public const string GekuerztZeile = "… gekürzt: der Bericht ist länger als {0} KB, die Zeilen ab hier fehlen";

    /// <summary>Laenger als dies zwischen zwei Bildern gilt als Pause (nichts zu zeichnen), nicht als langsames Bild.</summary>
    public const double PauseAb = 0.25;

    /// <summary>Ein Bild gilt als langsam, wenn es laenger als dies dauerte (60 Bilder/s = 16,7 ms).</summary>
    public const double LangsamAbMs = 20;

    public const double FensterSekunden = 10;
    public const int FensterMax = 40;
    public const int LangsamMax = 12;

    /// <summary>
    /// Ein Bild. <paramref name="LueckeMs"/>: vom Ende des letzten Bildes bis zum Beginn dieses;
    /// <paramref name="Layouts"/>/<paramref name="LayoutMs"/>: Layout-Durchlaeufe des Fensters und Zeit fuer
    /// das Layout der Spielseite in der Luecke; <paramref name="AuftraegeMs"/>: eigene Auftraege des
    /// Oberflaechen-Threads in der Luecke (Textzeile, Tafel, Eingaben); <paramref name="BytesBild"/>:
    /// Speicher, den das Zeichnen selbst anlegt (<paramref name="Bytes"/> zaehlt auch die Luecke).
    /// </summary>
    public readonly record struct Bild(double Zeit, double AbstandMs, double LogikMs, double VorbereitungMs, double ZeichnenMs, double DanachMs,
        int Gc0, int Gc1, int Gc2, long Bytes, bool Innen, double LueckeMs = 0, int Layouts = 0, double LayoutMs = 0, double AuftraegeMs = 0,
        long BytesBild = 0, double WegMs = 0, double EreignisMs = 0, string? System = null, double RuheMs = 0, string? Eingabe = null,
        string? Takt = null, double GpuMs = -1, double AbgabeMs = -1, int Breite = 0, int Hoehe = 0, int Grenze = -1, string? Zusatz = null,
        double FadenMs = -1, double KopieMs = -1, double GpuWarteMs = -1, int GpuMhz = -1, double LesenMs = 0, double UhrMs = -1);

    /// <summary>Welle A 1.22.0 (Weisung P12-467 Punkt 4): laengste glaubhafte Wartezeit des 3D-Bilds in der Warteschlange der GPU.</summary>
    public const double GpuWarteHoechstensMs = 1000;

    /// <summary>
    /// Welle A 1.22.0 (Weisung P12-467 Punkt 4): Wartezeit des 3D-Bilds in der Warteschlange der GPU aus dem Zeitstempel der
    /// Grafikkarte am Beginn des Bilds (<paramref name="beginnNs"/>) und ihrer Uhr beim Abschicken (<paramref name="abgeschicktNs"/>).
    /// Manche Treiber (Mali am Galaxy Tab A8) liefern die zwei Werte auf verschiedenen Uhren; dann kam als „Wartezeit“ eine absolute
    /// Zeit heraus (etwa 1 528 000 000 ms). Werte ausserhalb von 0 bis <see cref="GpuWarteHoechstensMs"/> (mit 1 ms Spielraum nach
    /// unten fuer Rundung) sind darum nicht messbar: NaN, der Bericht laesst sie weg. Nur Anzeige, kein Programmverhalten.
    /// </summary>
    public static double GpuWarte(long beginnNs, long abgeschicktNs)
    {
        var ms = (beginnNs - (double)abgeschicktNs) / 1_000_000.0;
        return ms < -1 || ms > GpuWarteHoechstensMs ? double.NaN : Math.Max(0, ms);
    }

    /// <summary>
    /// Patch A 1.20.3 (Weisung P12-454 Punkt 1): Werte eines Bilds, die erst ein bis zwei Bilder spaeter feststehen, nachtragen:
    /// <paramref name="gpuMs"/> = Zeit der Grafikkarte fuer das 3D-Bild (Zeitabfrage), <paramref name="abgabeMs"/> = Beginn des
    /// Zeichnens bis zur Uebernahme durch den Bildschirm (Pufferwechsel). NaN = nichts nachzutragen. Gesucht wird das Bild mit genau
    /// dieser <paramref name="zeit"/> unter den letzten Bildern (sonst nichts, es fiel schon aus dem Ring).
    /// </summary>
    /// <remarks>
    /// Patch A 1.20.4 (Weisung P12-457 Punkt 2): die Strecke „bis Abgabe“ in Teilen. <paramref name="fadenMs"/> = Beginn des
    /// Zeichnens bis der Faden des Bildschirms den Stapel mit diesem Bild uebernimmt (eigenes Zeichnen und Warten auf seinen Takt);
    /// <paramref name="kopieMs"/> = von der Uebernahme bis der Bildschirm die Oberflaeche zu zeichnen beginnt (dazwischen kopiert
    /// Avalonia das ganze 3D-Bild in eine neue Textur); der Rest bis zur Abgabe ist Zeichnen der Oberflaeche und Pufferwechsel (mit
    /// Warten auf einen freien Puffer). <paramref name="gpuWarteMs"/> = so lange wartete das 3D-Bild in der Warteschlange der
    /// Grafikkarte, bevor sie es zeichnete (sie war mit anderem beschaeftigt, z. B. dem Bild des Bildschirms davor).
    /// </remarks>
    public void Nachtragen(double zeit, double gpuMs = double.NaN, double abgabeMs = double.NaN, double fadenMs = double.NaN,
        double kopieMs = double.NaN, double gpuWarteMs = double.NaN)
    {
        static double W(double neu, double alt) => double.IsNaN(neu) ? alt : neu;
        Bild Neu(Bild b) => b with
        {
            GpuMs = W(gpuMs, b.GpuMs), AbgabeMs = W(abgabeMs, b.AbgabeMs), FadenMs = W(fadenMs, b.FadenMs), KopieMs = W(kopieMs, b.KopieMs),
            GpuWarteMs = W(gpuWarteMs, b.GpuWarteMs),
        };
        for (var i = 1; i <= Math.Min(NachtragTiefe, _anzahl); i++)
        {
            var k = (_naechster - i + _ring.Length) % _ring.Length;
            if (_ring[k].Zeit == zeit)
            {
                _ring[k] = Neu(_ring[k]);
                break;
            }
        }
        for (var i = 0; i < _langsam.Count; i++)
        {
            if (_langsam[i].Zeit == zeit)
            {
                _langsam[i] = Neu(_langsam[i]);
            }
        }
    }

    /// <summary>Nachtragen sucht unter so vielen letzten Bildern (die Zeitabfrage liegt hoechstens drei Bilder zurueck).</summary>
    public const int NachtragTiefe = 8;

    /// <summary>Patch A 1.20.2 (Nachtrag P12-452): hoechstens so viele Zeilen „zurueck“ (die ersten und die letzten je zur Haelfte).</summary>
    public const int ZurueckMax = 24;

    private readonly List<string> _zurueck = [];
    private readonly Queue<string> _zurueckLetzte = new();

    /// <summary>Patch A 1.20.2: alle Bilder, in denen Figur oder Kamera gegen die Gehrichtung gingen (seit dem Start).</summary>
    public long ZurueckGesamt { get; private set; }

    /// <summary>Patch A 1.20.3 (Weisung P12-454 Punkt 3): davon ohne Anlass (weder Umkehr der Eingabe noch Ecke oder neuer Weg).</summary>
    public long ZurueckOhneAnlass { get; private set; }

    /// <summary>Patch A 1.20.2 (Nachtrag P12-452): eine Zeile „Figur/Kamera zurueck“ aufnehmen (die ersten und die letzten bleiben).</summary>
    public void Zurueck(string zeile) => Zurueck(zeile, ohneAnlass: true);

    /// <summary>Patch A 1.20.3: eine Zeile „zurueck“ mit Angabe, ob sie einen Anlass hatte (Umkehr der Eingabe, Ecke, neuer Weg).</summary>
    public void Zurueck(string zeile, bool ohneAnlass)
    {
        ZurueckGesamt++;
        ZurueckOhneAnlass += ohneAnlass ? 1 : 0;
        if (_zurueck.Count < ZurueckMax / 2)
        {
            _zurueck.Add(zeile);
            return;
        }
        _zurueckLetzte.Enqueue(zeile);
        if (_zurueckLetzte.Count > ZurueckMax / 2)
        {
            _zurueckLetzte.Dequeue();
        }
    }

    /// <summary>
    /// Weisung P7-17: der Teil der Luecke nach der Ruhe. Stand die Bildschleife (nichts zu zeichnen), gehoert die
    /// Zeit bis zum ersten Anlass (Beruehrung, Anforderung) keinem Bild; nur der Rest bis zum Bildbeginn zaehlt.
    /// </summary>
    public static double LueckeOhneRuhe(Bild b) => Math.Max(0, b.LueckeMs - b.RuheMs);

    /// <summary>Weisung P7-16: Teile der Auftraege eines Bildes (Wegsuche, Ereignis schreiben), leer ohne beide.</summary>
    /// <remarks>Welle A 1.41.0 (Weisung P12-548 Punkt 4): dazu "Datenbank" = Lesen aus der Datenbank mit Warten auf den Schreiber (nur wenn gemessen).</remarks>
    public static string Davon(Bild b) => b.WegMs > 0 || b.EreignisMs > 0
        ? " (davon Wegsuche " + Ms(b.WegMs) + ", Ereignis " + Ms(b.EreignisMs) + (b.LesenMs > 0 ? ", Datenbank " + Ms(b.LesenMs) : "") + ")"
        : "";

    /// <summary>Zeit der Luecke, die keinem gemessenen Teil gehoert (Oberflaeche ohne eigene Auftraege, Grafiktreiber, System).</summary>
    public static double AusserhalbMs(Bild b) => b.LueckeMs < PauseAb * 1000 ? Math.Max(0, LueckeOhneRuhe(b) - b.LayoutMs - b.AuftraegeMs) : 0;

    /// <summary>
    /// Teil mit der meisten Zeit in diesem Bild: Logik, Vorbereitung, Zeichnen, Danach, Layout, Auftraege
    /// oder ausserhalb (Luecke ohne gemessene Arbeit); mit Speicherbereinigung der Zusatz "+ GC".
    /// </summary>
    public static string Teil(Bild b) => Teil(b, "Zeichnen");

    /// <summary>Wie <see cref="Teil(Bild)"/>, der Teil „Zeichnen“ heisst <paramref name="zeichnenName"/> (<see cref="ZeichnenName"/>).</summary>
    public static string Teil(Bild b, string zeichnenName)
    {
        var (name, wert) = ("Logik", b.LogikMs);
        foreach (var (n, w) in (ReadOnlySpan<(string, double)>)[("Vorbereitung", b.VorbereitungMs), (zeichnenName, b.ZeichnenMs), ("Danach", b.DanachMs),
            ("Layout", b.LayoutMs), ("Aufträge", b.AuftraegeMs), ("außerhalb", AusserhalbMs(b))])
        {
            if (w > wert)
            {
                (name, wert) = (n, w);
            }
        }
        return b.Gc0 + b.Gc1 + b.Gc2 > 0 ? name + " + GC" : name;
    }

    private readonly Bild[] _ring = new Bild[2048];   // 10 s bei 120 Bildern/s passen hinein
    private int _anzahl;
    private int _naechster;
    private double _fensterAb = -1;
    private readonly List<string> _fenster = [];
    private readonly List<Bild> _langsam = [];

    /// <summary>
    /// A 1.58.1 (Weisung P12-814 Punkt 1 (1)): Name der Spalte „Zeichnen“ im Text. Der Godot-Teil schreibt dort die CPU-Zeit des
    /// Zeichnens (Name „CPU Zeichnen“) und in „Logik“ die echte Spiel-Logik; die App bleibt bei „Zeichnen“.
    /// </summary>
    public string ZeichnenName { get; set; } = "Zeichnen";

    /// <summary>Kopf (Grafik, Geraet), steht ueber den Zeilen.</summary>
    public string Kopf { get; set; } = "";

    /// <summary>Patch A 1.20.4 (Weisung P12-457 Punkt 4): wie oft (Bilder) der Stick-Filter ein Rueckfedern ausfilterte.</summary>
    public long StickGefiltert { get; set; }

    /// <summary>Weisung P8-52: Zeilen der Leistungsprobe (nur Probe-APK), stehen unter dem Kopf; sonst leer.</summary>
    public List<string> Probe { get; } = [];

    /// <summary>
    /// Welle Grafik G4a (A 1.49.0): weitere Zeilen unter der Leistungsprobe, die nicht vom Spiel kommen (Ergebnis der
    /// Vulkan-Probe der App); null oder leer = keine.
    /// </summary>
    public static Func<IReadOnlyList<string>>? Zusatz { get; set; }

    /// <summary>Bilder seit dem Start (ohne Pausen-Abstaende).</summary>
    public long Gesamt { get; private set; }

    /// <summary>Summe der Bilddauern seit dem Start in ms (<see cref="Dauer"/>, ohne Pausen).</summary>
    public double SummeMs { get; private set; }

    /// <summary>Laengste Bilddauer seit dem Start in ms.</summary>
    public double LangsamsteMs { get; private set; }

    /// <summary>Ein gezeichnetes Bild aufnehmen; <paramref name="bild"/>.Zeit in Sekunden seit dem Start.</summary>
    public void Aufnehmen(Bild bild)
    {
        if (_fensterAb < 0)
        {
            _fensterAb = bild.Zeit;
        }
        else if (bild.Zeit - _fensterAb >= FensterSekunden)
        {
            FensterSchliessen(bild.Zeit);
        }
        _ring[_naechster] = bild;
        _naechster = (_naechster + 1) % _ring.Length;
        _anzahl = Math.Min(_anzahl + 1, _ring.Length);
        Gesamt++;
        var dauer = Dauer(bild);
        // Weisung P12-499: Kennzahlen der Sitzung fuer den Problembericht (Bilder/s im Mittel, langsamstes Bild)
        SummeMs += dauer;
        LangsamsteMs = Math.Max(LangsamsteMs, dauer);
        if (dauer > LangsamAbMs)
        {
            _langsam.Add(bild);
            if (_langsam.Count > LangsamMax * 4)
            {
                // nur die langsamsten behalten (selten, nicht je Bild)
                _langsam.Sort((a, b) => Dauer(b).CompareTo(Dauer(a)));
                _langsam.RemoveRange(LangsamMax, _langsam.Count - LangsamMax);
            }
        }
    }

    /// <summary>
    /// Dauer eines Bildes. Mit gemessener Luecke (Weisung P7-15): Luecke plus eigene Rechenzeit, also vom Ende
    /// des letzten Bildes bis zum Ende dieses Bildes; nach einer Pause (Luecke ab <see cref="PauseAb"/>) nur die
    /// gemessene Arbeit. Vorher zaehlte der Abstand von Beginn zu Beginn: dann stand die Zeit eines langsamen
    /// Bildes beim naechsten Bild, dessen eigene Teile fast 0 waren. Ohne Luecke (aeltere Messung) wie vorher.
    /// </summary>
    public static double Dauer(Bild b)
    {
        var eigen = b.LogikMs + b.VorbereitungMs + b.ZeichnenMs + b.DanachMs;
        if (b.LueckeMs > 0)
        {
            return eigen + (b.LueckeMs < PauseAb * 1000 ? LueckeOhneRuhe(b) : b.LayoutMs + b.AuftraegeMs);
        }
        return b.AbstandMs > 0 && b.AbstandMs < PauseAb * 1000 ? b.AbstandMs : eigen;
    }

    // Arbeitsflaechen fuer Zeilen und Text: je Fenster nichts Neues im Speicher ausser der Zeile selbst
    private readonly Bild[] _arbeit = new Bild[2048];
    private readonly double[] _werte = new double[2048];

    /// <summary>Bilder ab <paramref name="ab"/> der Reihe nach in die Arbeitsflaeche; gibt die Anzahl.</summary>
    private int Seit(double ab)
    {
        var n = 0;
        for (var i = 0; i < _anzahl; i++)
        {
            var b = _ring[(_naechster - _anzahl + i + _ring.Length) % _ring.Length];
            if (b.Zeit >= ab)
            {
                _arbeit[n++] = b;
            }
        }
        return n;
    }

    private void FensterSchliessen(double jetzt)
    {
        var n = Seit(_fensterAb);
        _fensterAb = jetzt;
        if (n == 0)
        {
            return;
        }
        _fenster.Add(Zeile(_arbeit.AsSpan(0, n), _werte, ZeichnenName));
        if (_fenster.Count > FensterMax)
        {
            _fenster.RemoveAt(0);
        }
    }

    /// <summary>Ein Bild im Lauf: Abstand unter der Pause und ohne Ruhe davor (Weisung P7-17: nach Ruhe zaehlt es wie nach einer Pause).</summary>
    private static bool ImLauf(Bild b) => b.AbstandMs > 0 && b.AbstandMs < PauseAb * 1000 && b.RuheMs <= 0;

    public static string Ms(double wert) => wert.ToString("0.0", CultureInfo.InvariantCulture).Replace('.', ',');

    /// <summary>
    /// Eine Zeile fuer die Bilder eines Fensters: Anzahl, Bilder je Sekunde im Lauf (ohne Pausen), Abstand
    /// Mitte/95 %/hoechster, je Teil Mittel/hoechster, Speicherbereinigungen je Stufe, KB je Bild; dazu
    /// Luecke Mitte/95 %/hoechste, Layout-Durchlaeufe, Auftraege, Speicher im Bild und der groesste Speicher eines Bildes.
    /// </summary>
    public static string Zeile(IReadOnlyList<Bild> bilder) => Zeile([.. bilder], new double[bilder.Count]);

    private static string Zeile(ReadOnlySpan<Bild> bilder, double[] werte, string zeichnenName = "Zeichnen")
    {
        var lauf = 0;
        foreach (var b in bilder)
        {
            if (ImLauf(b))
            {
                werte[lauf++] = b.AbstandMs;
            }
        }
        var abstaende = werte.AsSpan(0, lauf);
        abstaende.Sort();
        double summe = 0;
        var langsam = 0;
        foreach (var a in abstaende)
        {
            summe += a;
            langsam += a > LangsamAbMs ? 1 : 0;
        }
        var proSekunde = lauf > 0 ? 1000 / (summe / lauf) : 0;
        var abstand = Verteilung(abstaende);
        var l = 0;
        foreach (var b in bilder)
        {
            if (ImLauf(b))
            {
                werte[l++] = b.LueckeMs;
            }
        }
        werte.AsSpan(0, l).Sort();
        var luecke = Verteilung(werte.AsSpan(0, l));
        // Patch A 1.20.3 (Weisung P12-454 Punkt 1): Zeit der Grafikkarte und Zeit bis zur Abgabe an den Bildschirm
        var gpu = GpuTeil(bilder, werte);
        var nAbgabe = 0;
        foreach (var b in bilder)
        {
            if (b.AbgabeMs >= 0)
            {
                werte[nAbgabe++] = b.AbgabeMs;
            }
        }
        werte.AsSpan(0, nAbgabe).Sort();
        var abgabe = nAbgabe > 0 ? ", bis Abgabe " + Verteilung(werte.AsSpan(0, nAbgabe)) + " ms" + AbgabeTeile(bilder, werte) : "";
        var letztes = bilder[^1];
        // Patch A 1.20.4 (Weisung P12-457 Punkt 3): Takt der Grafikkarte laut System (nur wo lesbar), Mitte und kleinster
        var nMhz = 0;
        foreach (var b in bilder)
        {
            if (b.GpuMhz > 0)
            {
                werte[nMhz++] = b.GpuMhz;
            }
        }
        werte.AsSpan(0, nMhz).Sort();
        var mhz = nMhz > 0 ? string.Create(CultureInfo.InvariantCulture, $", GPU-Takt {werte[nMhz / 2]:0}/{werte[0]:0}/{werte[nMhz - 1]:0} MHz (Mitte/kleinster/größter)") : "";
        var groesse = letztes.Breite > 0
            ? string.Create(CultureInfo.InvariantCulture, $"; Bild {letztes.Breite}x{letztes.Hoehe}, {(letztes.Grenze > 0 ? "höchstens " + letztes.Grenze.ToString(CultureInfo.InvariantCulture) + " je s" : "ohne Grenze je s")}")
            : "";
        int innen = 0, gc0 = 0, gc1 = 0, gc2 = 0, layouts = 0;
        long bytes = 0, bytesBild = 0, bytesMax = 0;
        foreach (var b in bilder)
        {
            innen += b.Innen ? 1 : 0;
            (gc0, gc1, gc2, layouts) = (gc0 + b.Gc0, gc1 + b.Gc1, gc2 + b.Gc2, layouts + b.Layouts);
            bytes += b.Bytes;
            bytesBild += b.BytesBild;
            bytesMax = Math.Max(bytesMax, b.Bytes);
        }
        string Teil(ReadOnlySpan<Bild> alle, Func<Bild, double> wert)
        {
            double s = 0, m = 0;
            foreach (var b in alle)
            {
                var w = wert(b);
                s += w;
                m = Math.Max(m, w);
            }
            return Ms(s / alle.Length) + "/" + Ms(m);
        }
        return string.Create(CultureInfo.InvariantCulture,
            $"{TimeSpan.FromSeconds(bilder[0].Zeit):hh\\:mm\\:ss} {(innen * 2 >= bilder.Length ? "innen" : "Stadt")}: {bilder.Length} Bilder, {proSekunde:0} je s im Lauf, Abstand {abstand} ms, " +
            $"Logik {Teil(bilder, b => b.LogikMs)}, Vorbereitung {Teil(bilder, b => b.VorbereitungMs)}, {zeichnenName} {Teil(bilder, b => b.ZeichnenMs)}, Danach {Teil(bilder, b => b.DanachMs)} ms, " +
            $"GC {gc0}/{gc1}/{gc2}, {(double)bytes / bilder.Length / 1024:0.0} KB je Bild, " +
            $"{langsam} langsam; Lücke {luecke} ms, Layout {layouts}x {Teil(bilder, b => b.LayoutMs)} ms, " +
            $"Aufträge {Teil(bilder, b => b.AuftraegeMs)} ms, im Bild {(double)bytesBild / bilder.Length / 1024:0.0} KB, höchstens {bytesMax / 1024} KB{gpu}{abgabe}{mhz}{groesse}");
    }

    /// <summary>Teil der Zeile zur Grafikkarte: Mittel/hoechster der Zeitabfrage und wie viele Bilder einen Wert haben.</summary>
    private static string GpuTeil(ReadOnlySpan<Bild> bilder, double[] werte)
    {
        var n = 0;
        double summe = 0;
        foreach (var b in bilder)
        {
            if (b.GpuMs >= 0)
            {
                werte[n++] = b.GpuMs;
                summe += b.GpuMs;
            }
        }
        if (n == 0)
        {
            return "; GPU 3D nicht gemessen";
        }
        var feld = werte.AsSpan(0, n);
        feld.Sort();
        return string.Create(CultureInfo.InvariantCulture, $"; GPU 3D {Ms(summe / n)}/{Ms(feld[Math.Min(n - 1, (int)(n * 0.95))])}/{Ms(feld[^1])} ms ({n} von {bilder.Length} Bildern)");
    }

    /// <summary>Werte der Grafikkarte eines langsamen Bilds (leer ohne Wert).</summary>
    public static string GpuText(Bild b) => (b.GpuMs >= 0 ? ", GPU 3D " + Ms(b.GpuMs) + " ms" : "")
        + (b.GpuWarteMs >= 0 ? ", davor in der Warteschlange der GPU " + Ms(b.GpuWarteMs) + " ms" : "")
        + (b.AbgabeMs >= 0 ? ", bis Abgabe " + Ms(b.AbgabeMs) + " ms" + AbgabeTeileText(b.FadenMs, b.KopieMs, b.AbgabeMs) : "")
        + (b.UhrMs >= UhrAbMs ? ", GPU-Uhr lesen " + Ms(b.UhrMs) + " ms" : "");

    /// <summary>
    /// Welle A 1.41.0 (Weisung P12-551 Punkt 2): das Lesen der GPU-Uhr je Bild (glGetInteger64v GL_TIMESTAMP und Stempel) steht
    /// im langsamen Bild erst ab dieser Dauer (am PC gemessen im Mittel 0,011 ms; ab 0,1 ms waere es ein Warten auf die GPU).
    /// </summary>
    public const double UhrAbMs = 0.1;

    /// <summary>
    /// Patch A 1.20.4 (Weisung P12-457 Punkt 2): Teile von „bis Abgabe“ (je Teil die Mitte) und die Warteschlange der Grafikkarte
    /// (Mitte/95 %/hoechste) fuer die Zeile eines Fensters; leer ohne Werte.
    /// </summary>
    private static string AbgabeTeile(ReadOnlySpan<Bild> bilder, double[] werte)
    {
        double Mitte(ReadOnlySpan<Bild> alle, Func<Bild, double> wert, out int n)
        {
            n = 0;
            foreach (var b in alle)
            {
                if (wert(b) >= 0)
                {
                    werte[n++] = wert(b);
                }
            }
            var feld = werte.AsSpan(0, n);
            feld.Sort();
            return n > 0 ? feld[n / 2] : -1;
        }
        var faden = Mitte(bilder, b => b.FadenMs, out _);
        var kopie = Mitte(bilder, b => b.KopieMs, out _);
        var rest = Mitte(bilder, b => b.FadenMs >= 0 && b.KopieMs >= 0 && b.AbgabeMs >= 0 ? Math.Max(0, b.AbgabeMs - b.FadenMs - b.KopieMs) : -1, out _);
        var text = faden >= 0 ? AbgabeTeileText(faden, kopie, kopie >= 0 && rest >= 0 ? faden + kopie + rest : -1) : "";
        Mitte(bilder, b => b.GpuWarteMs, out var nWarte);
        if (nWarte > 0)
        {
            text += ", Warteschlange der GPU vor dem 3D " + Verteilung(werte.AsSpan(0, nWarte)) + " ms";
        }
        return text;
    }

    /// <summary>Text der Teile von „bis Abgabe“ (leer ohne Teile; ohne Kopie nur das Warten auf den Faden).</summary>
    private static string AbgabeTeileText(double fadenMs, double kopieMs, double abgabeMs)
    {
        if (fadenMs < 0)
        {
            return "";
        }
        var text = " (davon bis Übernahme durch den Bildschirm-Faden " + Ms(fadenMs);
        if (kopieMs >= 0 && abgabeMs >= 0)
        {
            text += ", Kopie und Vorbereitung " + Ms(kopieMs) + ", Oberfläche zeichnen und Pufferwechsel " + Ms(Math.Max(0, abgabeMs - fadenMs - kopieMs));
        }
        return text + ")";
    }

    private static string Verteilung(ReadOnlySpan<double> werte) =>
        werte.Length > 0 ? Ms(werte[werte.Length / 2]) + "/" + Ms(werte[Math.Min(werte.Length - 1, (int)(werte.Length * 0.95))]) + "/" + Ms(werte[^1]) : "-";

    /// <summary>Der ganze Text: Kopf, Erklaerung, Zeilen je 10 s (auch das laufende Fenster), die langsamsten Bilder; hoechstens <see cref="DateiMax"/> Bytes.</summary>
    public string Text()
    {
        var sb = new StringBuilder();
        sb.Append("Bildzeiten im Spiel (je 10 s; Zeiten Mittel/hoechster in ms; Abstand Mitte/95 %/hoechster)\n");
        sb.Append("Lücke = Ende des letzten Bildes bis Beginn des nächsten; Ruhe = Teil der Lücke ohne Anlass (nichts zu zeichnen); außerhalb = Lücke ohne Ruhe, Layout und eigene Aufträge; Dauer = Lücke ohne Ruhe + Bild\n");
        sb.Append("GPU 3D = Zeit der Grafikkarte für das 3D-Bild (Mittel/95 %/höchste); bis Abgabe = Beginn des Zeichnens bis der Bildschirm das Bild übernimmt (Mitte/95 %/höchste)\n");
        sb.Append("Teile von bis Abgabe (je die Mitte): bis Übernahme durch den Bildschirm-Faden (eigenes Zeichnen und Warten auf seinen Takt), Kopie und Vorbereitung (nur beim alten Weg kopiert Avalonia das 3D-Bild, im Ring ohne Kopie), Oberfläche zeichnen und Pufferwechsel (mit Warten auf einen freien Puffer); Warteschlange der GPU = Wartezeit des 3D-Bilds, bis die Grafikkarte frei war\n");
        if (Kopf.Length > 0)
        {
            sb.Append(Kopf).Append('\n');
        }
        sb.Append(string.Create(CultureInfo.InvariantCulture, $"Bilder gesamt: {Gesamt}\n"));
        foreach (var zeile in Probe)
        {
            sb.Append(zeile).Append('\n');
        }
        foreach (var zeile in Zusatz?.Invoke() ?? [])
        {
            sb.Append(zeile).Append('\n');
        }
        var zeilen = new List<string>(_fenster);
        var offen = Seit(Math.Max(_fensterAb, 0));
        if (offen > 0)
        {
            zeilen.Add(Zeile(_arbeit.AsSpan(0, offen), _werte, ZeichnenName) + " (laufend)");
        }
        _langsam.Sort((a, b) => Dauer(b).CompareTo(Dauer(a)));
        var schluss = new StringBuilder();
        for (var i = 0; i < Math.Min(LangsamMax, _langsam.Count); i++)
        {
            var b = _langsam[i];
            schluss.Append(string.Create(CultureInfo.InvariantCulture,
                $"  {TimeSpan.FromSeconds(b.Zeit):hh\\:mm\\:ss\\.ff} {(b.Innen ? "innen" : "Stadt")}: {Ms(Dauer(b))} ms (Logik {Ms(b.LogikMs)}, Vorbereitung {Ms(b.VorbereitungMs)}, " +
                $"{ZeichnenName} {Ms(b.ZeichnenMs)}, Danach {Ms(b.DanachMs)}, GC {b.Gc0}/{b.Gc1}/{b.Gc2}, {b.Bytes / 1024} KB) Lücke {Ms(b.LueckeMs)}{(b.RuheMs > 0 ? ", Ruhe " + Ms(b.RuheMs) : "")}, " +
                $"Layout {b.Layouts}x {Ms(b.LayoutMs)}, Aufträge {Ms(b.AuftraegeMs)}{Davon(b)}, außerhalb {Ms(AusserhalbMs(b))}, im Bild {b.BytesBild / 1024} KB{GpuText(b)}, Teil: {Teil(b, ZeichnenName)}{(b.Eingabe is { Length: > 0 } eingabe ? "; " + eingabe : "")}{(b.Zusatz is { Length: > 0 } zusatz ? "; " + zusatz : "")}{(b.Takt is { Length: > 0 } takt ? "; " + takt : "")}{(b.System is { Length: > 0 } system ? "; " + system : "")}\n"));
        }
        if (schluss.Length > 0)
        {
            schluss.Insert(0, "Langsamste Bilder (über " + Ms(LangsamAbMs) + " ms):\n");
        }
        // Patch A 1.20.2 (Nachtrag P12-452): jedes Bild, in dem Figur oder Kamera gegen die Gehrichtung gingen
        schluss.Append(string.Create(CultureInfo.InvariantCulture, $"Zurück gegen die Gehrichtung (Figur gegen die Gehrichtung, Kamera von der Figur weg, je Teil eines Bilds): {ZurueckGesamt}, davon ohne Anlass {ZurueckOhneAnlass}\n"));
        schluss.Append(string.Create(CultureInfo.InvariantCulture, $"Stick: Rückfedern beim Loslassen ausgefiltert (Bilder): {StickGefiltert}\n"));
        foreach (var zeile in _zurueck)
        {
            schluss.Append(zeile).Append('\n');
        }
        if (ZurueckGesamt > _zurueck.Count + _zurueckLetzte.Count)
        {
            schluss.Append("  …\n");
        }
        foreach (var zeile in _zurueckLetzte)
        {
            schluss.Append(zeile).Append('\n');
        }
        // aelteste Zeilen fallen weg, bis alles in die Grenze passt (jede Zeile nur einmal gezaehlt)
        var groesse = Encoding.UTF8.GetByteCount(sb.ToString()) + Encoding.UTF8.GetByteCount(schluss.ToString()) + 1;
        var laengen = zeilen.Select(z => Encoding.UTF8.GetByteCount(z) + 1).ToList();
        groesse += laengen.Sum() - (zeilen.Count > 0 ? 1 : 0);
        var weg = 0;
        while (zeilen.Count - weg > 1 && groesse > Max)
        {
            groesse -= laengen[weg++];
        }
        sb.Append(string.Join("\n", zeilen.Skip(weg))).Append('\n').Append(schluss);
        var text = sb.ToString();
        return Encoding.UTF8.GetByteCount(text) <= Max ? text : AnZeilenGekuerzt(text, Max);
    }

    /// <summary>
    /// A 1.67.2 (Weisung GU-45al Punkt 3): passt der Text nicht in <paramref name="max"/> Bytes, bleiben ganze Zeilen vom Anfang, dann
    /// die Zeile <see cref="GekuerztZeile"/>. Bis A 1.67.1 blieben nur die ersten <c>DateiMax / 4</c> Zeichen, mitten im Wort (Lenovo
    /// 23.12.2026: "Streuun", danach fehlten alle Wege ausser Weg 1, die Zeilen je 10 s und die langsamsten Bilder).
    /// </summary>
    public static string AnZeilenGekuerzt(string text, int max)
    {
        var hinweis = string.Format(CultureInfo.InvariantCulture, GekuerztZeile, max / 1024) + "\n";
        var rest = max - Encoding.UTF8.GetByteCount(hinweis);
        var sb = new StringBuilder();
        var groesse = 0;
        foreach (var zeile in text.Split('\n'))
        {
            var laenge = Encoding.UTF8.GetByteCount(zeile) + 1;
            if (groesse + laenge > rest)
            {
                break;
            }
            sb.Append(zeile).Append('\n');
            groesse += laenge;
        }
        return sb.Append(hinweis).ToString();
    }
}
