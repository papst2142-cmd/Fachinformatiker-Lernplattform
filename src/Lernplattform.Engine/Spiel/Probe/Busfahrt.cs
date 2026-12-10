namespace Lernplattform.Core.Spiel.Probe;

/// <summary>
/// Welle A 0.67.0 (Weisung P12-204, Sammelliste 302, Kurzplan P12-118 Abschnitt 4, Nico 4a 5a): Busfahrt fuer den Spieler.
/// Rechnet ohne Oberflaeche und ohne Zufall, auf allen Geraeten gleich:
/// <list type="bullet">
/// <item>zu Fuss zur Einstiegs-Haltestelle und von der Ausstiegs-Haltestelle zum Ziel ueber das Laufraster der Stadt, je
/// angefangene Zelle ein Schritt (wie jeder freie Weg), Minuten nach der <see cref="Gehuhr"/> der Stadt;</item>
/// <item>fahren: Weg der Front auf der Spur der Buslinie von Haltestelle zu Haltestelle, je Zelle
/// <see cref="Gehuhr.BusMinutenJeZelle"/> (alte Fassungen <see cref="MinutenJeZelleBus"/>; doppelt so schnell wie zu Fuss);</item>
/// <item>warten: der Takt ist der Umlauf geteilt durch die Zahl der Busse (<see cref="Buslinie.Busse"/>), die Abfahrt an
/// einer Haltestelle folgt aus der Lage des ersten Busses beim Tagesbeginn; gewartet wird von der Ankunft an der Haltestelle
/// bis zur naechsten Abfahrt.</item>
/// </list>
/// Gewaehlt wird das Paar aus Ein- und Ausstieg mit den wenigsten Minuten (gleich: die kleinere Nummer zuerst). Lohnt die
/// Fahrt nicht (nicht weniger Minuten als zu Fuss), entscheidet der Aufrufer.
/// </summary>
public static class Busfahrt
{
    /// <summary>Minuten je Zelle im Bus bis A 1.58.0 und fuer Staedte ohne Nenner der Uhr (zu Fuss 1 Minute je Schritt, der Bus doppelt so schnell).</summary>
    public const double MinutenJeZelleBus = 0.5;

    /// <summary>Hoechstens so lange dauert die Fahrt im Zeitraffer (Nico 5a); Antippen ueberspringt.</summary>
    public const double ZeitrafferSekunden = 8;

    /// <summary>
    /// Laengster Takt in Minuten (Kurzplan P12-118: hoechstens 15 Spielminuten). Die Busse der Darstellung fahren langsamer als
    /// die Spielzeit; wie lange man wartet, rechnet nur dieser Takt.
    /// </summary>
    public const double TaktHoechstens = 15;

    /// <summary>Abstand der Punkte der Fahrt auf der Spur (Feldmass).</summary>
    public const float PunktAbstand = 0.25f;

    /// <summary>
    /// Plan einer Fahrt; die Wege sind Punkte ohne den jeweiligen Startpunkt. <see cref="Vergleich"/> entscheidet, ob der Bus
    /// lohnt (<see cref="Gehuhr.Vergleichswert"/>): ohne Nenner der Uhr die Minuten, mit Nenner die Zeit in Schritten
    /// (Welle A 1.58.0, Weisung P12-763 Frage 1 = b: in Bruchteilen von Minuten, Verhaeltnis wie heute).
    /// </summary>
    public sealed record Plan(
        int Ein, int Aus,
        IReadOnlyList<(double X, double Y)> ZurHaltestelle,
        IReadOnlyList<(double X, double Y)> Fahrt,
        IReadOnlyList<(double X, double Y)> ZumZiel,
        long Schritte, long MinutenZuFuss, long Warten, long MinutenFahrt, long Vergleich)
    {
        /// <summary>Alle Minuten der Fahrt (zu Fuss, warten, fahren).</summary>
        public long Minuten => checked(MinutenZuFuss + Warten + MinutenFahrt);
    }

    /// <summary>
    /// Die beste Fahrt von <paramref name="start"/> zu <paramref name="ziel"/>; null ohne Linie, ohne zwei erreichbare
    /// Haltestellen oder ohne Weg zu Fuss. <paramref name="uhr"/> = Uhr beim Losgehen, <paramref name="beginn"/> = Beginn
    /// des Tages (Minuten). Welle A 1.58.0 (Weisung P12-747/753): zu Fuss nach <paramref name="gehuhr"/> ab den heute schon
    /// gegangenen <paramref name="vorher"/> Schritten (ohne Drift), im Bus <see cref="Gehuhr.BusMinutenJeZelle"/>.
    /// </summary>
    public static Plan? Planen(Buslinie.Linie? linie, IReadOnlyList<Haltestelle> haltestellen, Wegsuche raster,
        (double X, double Y) start, (double X, double Y) ziel, double zelle, Gehuhr gehuhr, long vorher, long uhr, long beginn, Merker? merker = null)
    {
        var busJeZelle = gehuhr.BusMinutenJeZelle;
        if (linie is null || linie.Spur.Count < 3 || linie.Halte.Count < 2 || zelle <= 0)
        {
            return null;
        }
        var busse = Buslinie.Busse(linie, haltestellen.Count);
        if (busse.Count == 0)
        {
            return null;
        }
        var laenge = busse[0].Laenge;
        var umlauf = laenge / zelle * busJeZelle;
        var takt = Math.Min(gehuhr.TaktHoechstens, umlauf / busse.Count);
        var startWeg = busse[0].Weg;
        // je Haltestelle der Linie: Weg zu Fuss hin und zurueck (einmal gerechnet)
        var halte = linie.Halte.Select(h => (h.Front, Nr: h.Haltestelle, Punkt: Wartepunkt(haltestellen, h.Haltestelle))).ToList();
        var hin = halte.Select(h => h.Punkt is { } p ? Fussweg(raster, start, p, zelle, merker) : null).ToList();
        var weg = halte.Select(h => h.Punkt is { } p ? Fussweg(raster, p, ziel, zelle, merker) : null).ToList();
        Plan? bester = null;
        for (var a = 0; a < halte.Count; a++)
        {
            if (hin[a] is not { } zuFussHin)
            {
                continue;
            }
            for (var b = 0; b < halte.Count; b++)
            {
                if (a == b || halte[a].Nr == halte[b].Nr || weg[b] is not { } zuFussWeg)
                {
                    continue;
                }
                var schritte = checked(zuFussHin.Schritte + zuFussWeg.Schritte);
                var minutenFuss = gehuhr.Kosten(vorher, schritte);
                // Abfahrt: der erste Bus steht bei Tagesbeginn auf startWeg; die Front erreicht die Haltestelle nach
                // (Front - Weg) mod Laenge, danach alle takt Minuten ein Bus
                // Weisung P12-763 (Frage 1 = b): mit Nenner kommt die Figur in Bruchteilen der Minute an (genau: Uhr plus die
                // Schritte bis zur Haltestelle im Verhaeltnis der Uhr, ab dem Bruchteil, den die heutigen Schritte schon gelaufen sind)
                var ankunft = gehuhr.Schritte == 1
                    ? (double)checked(uhr + gehuhr.Kosten(vorher, zuFussHin.Schritte) - beginn)
                    : checked(uhr - beginn) + ((double)checked(((vorher + zuFussHin.Schritte) * gehuhr.Minuten) - (vorher * gehuhr.Minuten / gehuhr.Schritte * gehuhr.Schritte)) / gehuhr.Schritte);
                var erste = Mod(halte[a].Front - startWeg, laenge) / zelle * busJeZelle;
                var wartenGenau = Mod(erste - ankunft, takt);
                var warten = (long)Math.Ceiling(wartenGenau - 1e-9);
                var strecke = Mod(halte[b].Front - halte[a].Front, laenge);
                var fahrtGenau = strecke / zelle * busJeZelle;
                var fahrt = (long)Math.Ceiling(fahrtGenau - 1e-9);
                if (gehuhr.Schritte > 1)
                {
                    // Welle A 1.58.0 (Weisung P12-753): bei der langsameren Uhr sind Warten und Fahrt nur wenige Minuten; je fuer
                    // sich aufgerundet verlore der Bus bis zu 2 Minuten. Darum Warten abgerundet und die Fahrt bis zur aufgerundeten
                    // Summe (Summe = Warten und Fahrt zusammen aufgerundet); ohne Nenner wie bisher
                    warten = (long)Math.Floor(wartenGenau + 1e-9);
                    fahrt = checked((long)Math.Ceiling(wartenGenau + fahrtGenau - 1e-9) - warten);
                }
                var minuten = checked(minutenFuss + warten + fahrt);
                // Weisung P12-763 Frage 1 = b: mit Nenner zaehlt die Fahrt in Schritten (Bruchteile der Minute): Warten und Fahren
                // je in Schritte umgerechnet und wie bis A 1.58.0 je fuer sich aufgerundet; so lohnt der Bus bei denselben Wegen wie
                // mit einer Minute je Schritt. Ohne Nenner wie bisher die Minuten.
                var vergleich = gehuhr.Schritte == 1 ? minuten
                    : checked(schritte + InSchritten(wartenGenau, gehuhr) + InSchritten(fahrtGenau, gehuhr));
                if (bester is null || vergleich < bester.Vergleich || vergleich == bester.Vergleich && minuten < bester.Minuten)
                {
                    bester = new Plan(halte[a].Nr, halte[b].Nr, zuFussHin.Punkte, FahrtPunkte(busse[0], halte[a].Front, strecke),
                        zuFussWeg.Punkte, schritte, minutenFuss, warten, fahrt, vergleich);
                }
            }
        }
        return bester;
    }

    /// <summary>Minuten (genau) in Schritten der Gehuhr, aufgerundet (Weisung P12-763).</summary>
    private static long InSchritten(double minuten, Gehuhr gehuhr) =>
        (long)Math.Ceiling((minuten * gehuhr.Schritte / gehuhr.Minuten) - 1e-9);

    /// <summary>Zeitraffer: so schnell faehrt die Figur im Bus, damit die Fahrt hoechstens <see cref="ZeitrafferSekunden"/> dauert.</summary>
    public static double TempoImBus(IReadOnlyList<(double X, double Y)> fahrt, (double X, double Y) von, double tempo)
    {
        var laenge = Wegsuche.Laenge(von, fahrt);
        return Math.Max(tempo, laenge / ZeitrafferSekunden);
    }

    /// <summary>Stelle, an der die Figur auf den Bus wartet (vor dem Haeuschen auf dem Gehweg).</summary>
    public static (double X, double Y)? Wartepunkt(IReadOnlyList<Haltestelle> haltestellen, int nr) =>
        haltestellen.FirstOrDefault(h => h.Nr == nr) is { } h ? (h.Wartend.X, h.Wartend.Y) : null;

    internal sealed record Fuss(IReadOnlyList<(double X, double Y)> Punkte, long Schritte);

    /// <summary>
    /// Welle A 0.83.0 (Weisung P12-282, Laufzeiten der Testkarte im Werkzeug): merkt sich Wege zu Fuss zwischen zwei Punkten
    /// desselben Laufrasters. Die Karte „Laufzeiten“ plant fuer jedes Paar von Orten eine Fahrt; der Weg von einem Ort zu jeder
    /// Haltestelle und von jeder Haltestelle zu einem Ort kommt dabei immer wieder vor. Die Wegsuche ist fest (gleiche Punkte,
    /// gleicher Weg), gemerkt aendert also nichts am Ergebnis. Nur fuer EIN Raster verwenden; das Spiel ruft ohne.
    /// </summary>
    public sealed class Merker
    {
        private readonly Dictionary<((double, double), (double, double)), Fuss?> _wege = [];

        internal Fuss? Holen(Wegsuche raster, (double X, double Y) von, (double X, double Y) nach, double zelle)
        {
            lock (_wege)
            {
                if (_wege.TryGetValue((von, nach), out var f))
                {
                    return f;
                }
            }
            var neu = Fussweg(raster, von, nach, zelle, null);
            lock (_wege)
            {
                _wege[(von, nach)] = neu;
            }
            return neu;
        }

        /// <summary>
        /// V3b (Weisung P12-481): Wege zu Fuss im Voraus, je Start EINE Breitensuche zu allen seinen Zielen
        /// (<see cref="Wegsuche.Wege"/>, gleiches Ergebnis wie je Ziel einzeln), die Starts nebeneinander auf allen Kernen.
        /// Danach findet <see cref="Holen"/> sie im Merker. Nur fuer dasselbe Raster wie die spaeteren Abfragen.
        /// </summary>
        public void Vorab(Wegsuche raster, IReadOnlyList<((double X, double Y) Start, IReadOnlyList<(double X, double Y)> Ziele)> auftraege, double zelle)
        {
            Parallel.For(0, auftraege.Count, a =>
            {
                var (start, ziele) = auftraege[a];
                var wege = raster.Wege(start, ziele);
                lock (_wege)
                {
                    for (var z = 0; z < ziele.Count; z++)
                    {
                        _wege[(start, ziele[z])] = FussAus(wege[z], start, ziele[z], zelle);
                    }
                }
            });
        }
    }

    private static Fuss? FussAus(IReadOnlyList<(double X, double Y)> punkte, (double X, double Y) von, (double X, double Y) nach, double zelle)
    {
        if (punkte.Count == 0 && (Math.Abs(von.X - nach.X) > 0.5 || Math.Abs(von.Y - nach.Y) > 0.5))
        {
            return null;
        }
        return new Fuss(punkte, (long)Math.Ceiling((Wegsuche.Laenge(von, punkte) / zelle) - 1e-9));
    }

    private static Fuss? Fussweg(Wegsuche raster, (double X, double Y) von, (double X, double Y) nach, double zelle, Merker? merker)
    {
        if (merker is not null)
        {
            return merker.Holen(raster, von, nach, zelle);
        }
        return FussAus(raster.Weg(von, nach), von, nach, zelle);
    }

    /// <summary>Punkte der Fahrt: Lage der Front alle <see cref="PunktAbstand"/> von <paramref name="ab"/> bis ab + strecke.</summary>
    private static List<(double X, double Y)> FahrtPunkte(Verkehr.Auto bus, float ab, float strecke)
    {
        var punkte = new List<(double X, double Y)>();
        for (var s = PunktAbstand; s < strecke; s += PunktAbstand)
        {
            var (ort, _) = bus.Lage(Mod(ab + s, bus.Laenge));
            punkte.Add((ort.X, ort.Y));
        }
        var (ende, _) = bus.Lage(Mod(ab + strecke, bus.Laenge));
        punkte.Add((ende.X, ende.Y));
        return punkte;
    }

    private static float Mod(float a, float m) => ((a % m) + m) % m;

    private static double Mod(double a, double m) => ((a % m) + m) % m;
}
