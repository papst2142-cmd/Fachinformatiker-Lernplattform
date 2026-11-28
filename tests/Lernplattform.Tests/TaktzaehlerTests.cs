using Lernplattform.Core.Spiel.Probe;
using Xunit;

namespace Lernplattform.Tests;

/// <summary>
/// Patch A 1.20.2 (Weisung P12-451 Punkt 1, 2 und 5, Nachtrag P12-452): Nachbildung des Bildablaufs auf dem Tab A8, so wie
/// Avalonia 12.1.4 ihn macht (gelesen im Quelltext: MediaContext, Compositor, OpenGlControlBase, ChoreographerTimer):
/// <list type="bullet">
/// <item>Der Bildschirm hat einen festen Takt (60 Hz). Zu jedem Takt uebernimmt der Bild-Faden den letzten fertigen Stapel
/// (das gezeichnete Bild) und zeigt ihn; danach meldet er dem Oberflaechen-Faden „fertig“.</item>
/// <item>Das Spiel zeichnet im Oberflaechen-Faden, sobald es ein Bild angefordert hat und der Stapel davor uebernommen ist
/// (nicht erst zum Takt). Gezeigt wird es zum naechsten Takt nach dem Ende des Zeichnens.</item>
/// <item>Der Takt-Rueckruf (Choreographer) kommt im Oberflaechen-Faden kurz nach dem Takt, spaeter, wenn der Faden belegt ist.</item>
/// </list>
/// Die Nachbildung von A 1.20.1 (<see cref="BildtaktTests"/>) nahm an, ein Bild warte nach der Anforderung bis zum Takt; das stimmt
/// so nicht. Mit dieser Nachbildung zeigt die Bremse von A 1.20.1 bei 30 FPS genau, was der Bericht vom 28.11. 13:25 zeigt:
/// Abstaende abwechselnd 16,7 und 33,3 ms, rund 40 Bilder je Sekunde. Grenzen der Nachbildung: Zeichnen 2 bis 3,5 ms, Rueckrufe
/// 0,1 bis 1,5 ms nach dem Takt, Wecker 0,5 bis 4 ms zu spaet, gelegentlich 6 bis 20 ms Arbeit der Oberflaeche und ein Haenger von
/// 180 ms; am Geraet nicht gemessen, darum mit mehreren Startwerten. Den echten Beweis liefert der Bericht der Probe-APK.
/// </summary>
public sealed class TaktzaehlerTests
{
    private const double Hz = 60;
    private const double T = 1.0 / Hz;

    public enum Art { Alt1200, Alt1201, Neu }

    /// <summary>Ein gezeigtes Bild: Zeitpunkt des Zeigens und der Zeitschritt, mit dem es gerechnet wurde.</summary>
    public readonly record struct Gezeigt(double Zeit, double Dt);

    private sealed class Ablauf(Art art, int bilder, int seed, bool haenger, double lastAbstand)
    {
        private readonly Random _z = new(seed);
        private readonly Taktzaehler _zaehler = new();
        private readonly List<(double Zeit, int Nr, Action Tun)> _schlange = [];
        private int _nr;
        private double _frei;                       // Oberflaechen-Faden frei ab
        private bool _angefordert;                  // Anforderung liegt vor (OpenGlControlBase._updateQueued)
        private double? _stapelFertig;              // gezeichnetes Bild wartet auf den Takt
        private double _stapelDt;
        private bool _zeichnetGleich;
        private double _letzterBeginn = double.NaN;
        private bool _weckerLaeuft;
        private double _gezeigtZeit = double.NaN;   // Pufferwechsel des letzten gezeigten Bilds (Bild-Faden)
        private double _dauerZuletzt;

        public List<Gezeigt> Bilder { get; } = [];

        private void Spaeter(double zeit, Action tun) => _schlange.Add((zeit, _nr++, tun));

        /// <summary>Arbeit im Oberflaechen-Faden: beginnt, sobald er frei ist.</summary>
        private void ImFaden(double zeit, double dauer, Action tun)
        {
            Spaeter(zeit, () =>
            {
                var beginn = Math.Max(zeit, _frei);
                _frei = beginn + dauer;
                _jetzt = beginn;
                tun();
            });
        }

        private double _jetzt;

        public List<Gezeigt> Laufen(double sekunden)
        {
            _zaehler.Setzen(bilder, Hz);
            for (var i = 1; i * T < sekunden; i++)
            {
                var takt = i * T;
                Spaeter(takt, () => Takt(takt));
            }
            if (haenger)
            {
                // ein Finger-Haenger (Oberflaeche 180 ms belegt) und gelegentlich Arbeit von 6 bis 20 ms (Layout, Ereignis)
                ImFaden(5.003, 0.180, () => { });
            }
            for (var t = 0.5; t < sekunden; t += lastAbstand * (0.5 + _z.NextDouble()))
            {
                ImFaden(t, 0.006 + (_z.NextDouble() * 0.014), () => { });
            }
            Anfordern(0);
            while (_schlange.Count > 0)
            {
                var i = 0;
                for (var k = 1; k < _schlange.Count; k++)
                {
                    if (_schlange[k].Zeit < _schlange[i].Zeit || (_schlange[k].Zeit == _schlange[i].Zeit && _schlange[k].Nr < _schlange[i].Nr))
                    {
                        i = k;
                    }
                }
                var e = _schlange[i];
                _schlange.RemoveAt(i);
                _jetzt = e.Zeit;
                e.Tun();
            }
            return Bilder;
        }

        private void Takt(double takt)
        {
            // Bild-Faden: der fertige Stapel wird gezeigt, dann „fertig“ an die Oberflaeche
            if (_stapelFertig is { } fertig && fertig <= takt)
            {
                Bilder.Add(new Gezeigt(takt, _stapelDt));
                _stapelFertig = null;
                _gezeigtZeit = takt + 0.0008;
                ImFaden(takt + 0.0002 + (_z.NextDouble() * 0.0013), 0.0001, Pruefen);
            }
            // Takt-Rueckruf (Choreographer) im Oberflaechen-Faden
            ImFaden(takt + 0.0001 + (_z.NextDouble() * 0.0014), 0.00005, () =>
            {
                if (art == Art.Neu && _zaehler.Takten(takt))
                {
                    _angefordert = true;
                    Pruefen();
                }
            });
        }

        /// <summary>Wie MediaContext: liegt eine Anforderung vor und kein Stapel wartet, wird gleich gezeichnet.</summary>
        private void Pruefen()
        {
            if (!_angefordert || _stapelFertig is not null || _zeichnetGleich)
            {
                return;
            }
            _zeichnetGleich = true;
            var dauer = 0.002 + (_z.NextDouble() * 0.0015);
            ImFaden(_jetzt, dauer, () =>
            {
                _zeichnetGleich = false;
                _angefordert = false;
                var beginn = _jetzt;
                double dt;
                if (art == Art.Neu)
                {
                    // wie die App: Pufferwechsel des Bilds davor nur, wenn er schon gemeldet ist
                    dt = _zaehler.Bild(beginn, _dauerZuletzt, _gezeigtZeit > _letzterBeginn ? _gezeigtZeit : double.NaN);
                }
                else
                {
                    var gemessen = double.IsNaN(_letzterBeginn) ? 0 : beginn - _letzterBeginn;
                    dt = art == Art.Alt1201 ? Bildtakt.Schritt(gemessen, Hz) : gemessen;
                }
                _letzterBeginn = beginn;
                _dauerZuletzt = dauer;
                _stapelFertig = beginn + dauer;
                _stapelDt = dt;
                // Ende des Zeichnens: das naechste Bild wuenschen (Bildbremse)
                Spaeter(beginn + dauer, () => Wunsch(beginn));
            });
        }

        private void Wunsch(double beginn)
        {
            _jetzt = Math.Max(_jetzt, _frei);
            if (art == Art.Neu)
            {
                if (_zaehler.Anfordern(_jetzt))
                {
                    Anfordern(_jetzt);
                }
                return;
            }
            var warten = art == Art.Alt1200 ? beginn + (1.0 / bilder) - _jetzt : Bildtakt.Warten(_jetzt - beginn, bilder, Hz);
            if (warten <= 0)
            {
                Anfordern(_jetzt);
                return;
            }
            if (_weckerLaeuft)
            {
                return;
            }
            _weckerLaeuft = true;
            ImFaden(_jetzt + warten + 0.0005 + (_z.NextDouble() * 0.0035), 0.00005, () =>
            {
                _weckerLaeuft = false;
                Anfordern(_jetzt);
            });
        }

        private void Anfordern(double zeit)
        {
            _angefordert = true;
            _jetzt = zeit;
            Pruefen();
        }
    }

    /// <summary>
    /// Nachbildung ueber <paramref name="sekunden"/>; <paramref name="haenger"/> = ein Haenger von 180 ms bei 5 s und Arbeit der
    /// Oberflaeche (6 bis 20 ms) etwa alle <paramref name="lastAbstand"/> s (dicht: viele Bilder kommen einen Takt spaeter).
    /// </summary>
    public static List<Gezeigt> Nachbilden(Art art, int bilder, int seed, bool haenger = false, double sekunden = 20, double lastAbstand = 0.6) =>
        new Ablauf(art, bilder, seed, haenger, lastAbstand).Laufen(sekunden);

    private static (double Mitte, double Hoch95, int JeSekunde, double Langsam) Werte(List<Gezeigt> bilder, int soll)
    {
        var abstaende = bilder.Zip(bilder.Skip(1), (a, b) => (b.Zeit - a.Zeit) * 1000).Order().ToList();
        var jeSekunde = bilder.GroupBy(b => (int)Math.Floor(b.Zeit)).Where(g => g.Key > 0).Max(g => g.Count());
        var langsam = abstaende.Count(a => a > (1000.0 / soll) + 1) / (double)abstaende.Count;
        return (abstaende[abstaende.Count / 2], abstaende[(int)(abstaende.Count * 0.95)], jeSekunde, langsam);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void Fps30_GanzeTakte_GegenprobeA1201WieImBericht(int seed)
    {
        var neu = Werte(Nachbilden(Art.Neu, 30, seed), 30);
        Assert.True(Math.Abs(neu.Mitte - 33.33) < 0.1, $"30 FPS: Mitte {neu.Mitte:F1} ms");
        Assert.True(neu.Hoch95 <= 36, $"30 FPS: 95 % {neu.Hoch95:F1} ms (Grenze 36)");
        Assert.True(neu.JeSekunde <= 30, $"30 FPS: {neu.JeSekunde} Bilder in einer Sekunde");
        Assert.True(neu.Langsam <= 0.05, $"30 FPS: {neu.Langsam:P1} langsam");
        // Gegenprobe A 1.20.1: Pendel 16,7/33,3 ms, mehr als 30 Bilder je Sekunde (Bericht: 39-43 Bilder je Sekunde; der Bericht
        // misst den Abstand der Zeichenbeginne, Mitte 25-28 ms; hier zaehlt der Abstand der gezeigten Bilder)
        var altBilder = Nachbilden(Art.Alt1201, 30, seed);
        var alt = Werte(altBilder, 30);
        var kurz = altBilder.Zip(altBilder.Skip(1)).Count(p => p.Second.Zeit - p.First.Zeit < 0.02) / (double)altBilder.Count;
        Assert.True(alt.JeSekunde > 33 && kurz > 0.1, $"Gegenprobe A 1.20.1: {alt.JeSekunde} je Sekunde, {kurz:P0} nach nur einem Takt");
        // Gegenprobe A 1.20.0: 50 ms (Bericht 09:54: 95 % bei 50 ms)
        var alt0 = Werte(Nachbilden(Art.Alt1200, 30, seed), 30);
        Assert.True(alt0.Hoch95 > 36, $"Gegenprobe A 1.20.0: 95 % {alt0.Hoch95:F1} ms");
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void Fps60_JedesTaktEinBild_GegenprobeA1200(int seed)
    {
        var neu = Werte(Nachbilden(Art.Neu, 60, seed), 60);
        Assert.True(neu.Hoch95 <= 20, $"60 FPS: 95 % {neu.Hoch95:F1} ms (Grenze 20)");
        Assert.True(neu.JeSekunde <= 60, $"60 FPS: {neu.JeSekunde} Bilder in einer Sekunde");
        Assert.True(neu.Langsam <= 0.05, $"60 FPS: {neu.Langsam:P1} langsam");
        var alt0 = Werte(Nachbilden(Art.Alt1200, 60, seed), 60);
        Assert.True(alt0.Hoch95 > 20, $"Gegenprobe A 1.20.0: 95 % {alt0.Hoch95:F1} ms");
    }

    /// <summary>
    /// Punkt 5 und P12-452: der Zeitschritt jedes Bilds ist genau die Zeit seit dem gezeigten Bild davor, auch wenn Bilder einen
    /// Takt frueher oder spaeter kommen (Arbeit der Oberflaeche, Haenger von 180 ms). Dann geht die Figur im Bild gleichmaessig,
    /// die Kamera folgt ihr ohne Vor und Zurueck (hoechstens 1 % der Bilder weichen ab). Gegenprobe A 1.20.1: mehr als 2 % der
    /// Bilder weichen um ganze Takte ab.
    /// </summary>
    [Theory]
    [InlineData(30, 4)]
    [InlineData(60, 5)]
    [InlineData(30, 6)]
    public void Zeitschritt_GleichGezeigterZeit_AuchBeiUnregelmaessigemTakt(int bilder, int seed)
    {
        var neu = Nachbilden(Art.Neu, bilder, seed, haenger: true, lastAbstand: 0.05);
        var abweichend = Abweichend(neu);
        Assert.True(neu.Zip(neu.Skip(1)).Count(p => p.Second.Zeit - p.First.Zeit > (1.0 / bilder) + (T / 2)) >= 10, "die Nachbildung hat unregelmaessige Takte");
        // ein Takt Unterschied bleibt nur, wenn das Zeichnen genau ueber einen Takt hinaus reichte (Schaetzung der Dauer daneben);
        // das naechste Bild gleicht es aus: hoechstens 1,5 % der Bilder, nie zwei hintereinander
        Assert.True(abweichend * 1000 <= neu.Count * 15, $"{abweichend} von {neu.Count} Bildern weichen ab");
        var folge = neu.Zip(neu.Skip(1)).Select(p => Abweicht(p.First, p.Second)).ToList();
        Assert.Equal(0, folge.Zip(folge.Skip(1)).Count(p => p.First && p.Second));
        var alt = Nachbilden(Art.Alt1201, bilder, seed, haenger: true, lastAbstand: 0.05);
        Assert.True(Abweichend(alt) > alt.Count / 50 && Abweichend(alt) >= 3 * Math.Max(1, abweichend),
            $"Gegenprobe A 1.20.1: {Abweichend(alt)} von {alt.Count} Bildern weichen ab");
    }

    /// <summary>Bilder, deren Zeitschritt nicht der gezeigten Zeit seit dem Bild davor entspricht (ausser nach dem Haenger: Grenze 0,1 s).</summary>
    private static int Abweichend(List<Gezeigt> bilder) => bilder.Zip(bilder.Skip(1)).Count(p => Abweicht(p.First, p.Second));

    private static bool Abweicht(Gezeigt vorher, Gezeigt bild) =>
        Math.Abs(bild.Dt - Math.Min(0.1, bild.Zeit - vorher.Zeit)) > 0.001 && bild.Zeit - vorher.Zeit < 0.1;

    /// <summary>
    /// Punkt 5: Figur und Kamera (weich folgend wie im Spiel, <see cref="Kamera.Folgen"/>) gehen nie zurueck (in der Welt), und im
    /// gezeigten Bild geht die Figur gleichmaessig: hoechstens 1 % der Bilder weichen mehr als 2 mm vom gleichmaessigen Lauf ab.
    /// Gegenprobe A 1.20.1 (mehr als 2 % der Bilder): die Figur geht je gezeigtem Bild mal doppelt, mal gar nicht weit (gegen die Umgebung sieht das wie
    /// Vor und Zurueck aus); in der Welt geht sie auch dort nie zurueck, das Zurueck am Geraet hat also noch eine andere Ursache
    /// (Messung „zurueck“ im Bericht der Probe-APK).
    /// </summary>
    [Theory]
    [InlineData(30, 7)]
    [InlineData(60, 8)]
    public void Kamera_NieZurueck_VersatzRuhig_GegenprobeA1201(int bilder, int seed)
    {
        var neuBilder = Nachbilden(Art.Neu, bilder, seed, haenger: true, lastAbstand: 0.1);
        var (zurueckNeu, unruhigNeu) = Gehen(neuBilder);
        Assert.Equal(0, zurueckNeu);
        Assert.True(unruhigNeu * 100 <= neuBilder.Count, $"{unruhigNeu} von {neuBilder.Count} Bildern unruhig");
        var altBilder = Nachbilden(Art.Alt1201, bilder, seed, haenger: true, lastAbstand: 0.1);
        var (zurueckAlt, unruhigAlt) = Gehen(altBilder);
        Assert.Equal(0, zurueckAlt);
        Assert.True(unruhigAlt > altBilder.Count / 50 && unruhigAlt >= 3 * Math.Max(1, unruhigNeu), $"Gegenprobe A 1.20.1: nur {unruhigAlt} von {altBilder.Count} Bildern unruhig");
    }

    /// <summary>
    /// Figur geht mit 3 Einheiten je Sekunde geradeaus, die Kamera folgt weich. Rueckgabe: wie oft Figur oder Kamera zurueckgingen
    /// und wie viele gezeigte Bilder mehr als 2 mm vom gleichmaessigen Lauf (Tempo mal gezeigter Zeit) abwichen (ohne die Bilder
    /// um den Haenger).
    /// </summary>
    private static (int Zurueck, int Unruhig) Gehen(List<Gezeigt> bilder)
    {
        var kamera = new Kamera(0, 0, 8f) { Grenzen = (-10000, -10000, 10000, 10000) };
        kamera.Setzen(0, 0);
        const float tempo = 3f;
        float figur = 0, figurVor = 0, kameraVor = 0;
        var zurueck = 0;
        var unruhig = 0;
        double? zeitVor = null;
        foreach (var b in bilder)
        {
            figur += (float)(tempo * b.Dt);
            kamera.Folgen(0, figur, b.Dt);
            if (figur < figurVor - 1e-6 || kamera.ZielZ < kameraVor - 1e-6)
            {
                zurueck++;
            }
            if (zeitVor is { } v && Math.Abs(b.Zeit - 5.1) > 0.4 && Math.Abs((figur - figurVor) - (tempo * (b.Zeit - v))) > 0.002)
            {
                // im gezeigten Bild ging die Figur nicht so weit, wie die gezeigte Zeit verlangt (Tempo mal Zeit)
                unruhig++;
            }
            figurVor = figur;
            kameraVor = kamera.ZielZ;
            zeitVor = b.Zeit;
        }
        return (zurueck, unruhig);
    }

    [Fact]
    public void Takte_NieMehrBilderAlsGewaehlt()
    {
        Assert.Equal(1, Taktzaehler.Takte(60, 60));
        Assert.Equal(2, Taktzaehler.Takte(30, 60));
        Assert.Equal(2, Taktzaehler.Takte(45, 60));
        Assert.Equal(2, Taktzaehler.Takte(60, 120));
        Assert.Equal(4, Taktzaehler.Takte(30, 120));
        Assert.Equal(1, Taktzaehler.Takte(0, 60));
        Assert.Equal(1, Taktzaehler.Takte(30, 0));
        Assert.Equal(1, Taktzaehler.Takte(120, 60));
    }

    [Fact]
    public void AusgelasseneTakte_ZaehlenMit_Notfall()
    {
        var z = new Taktzaehler();
        z.Setzen(30, Hz);
        Assert.True(z.Anfordern(0));        // noch kein Takt: sofort
        z.Takten(0);
        Assert.Equal(0, z.Bild(0.001));
        Assert.False(z.Anfordern(0.004));   // wartet auf Takt 2
        Assert.False(z.Takten(T));
        // Takt 2 kommt 3 Takte zu spaet (Faden belegt): er zaehlt als Takt 5, das Bild ist faellig
        Assert.True(z.Takten(5 * T));
        Assert.Equal(5 * T, z.Bild((5 * T) + 0.001), 9);
        Assert.Equal(5, z.TakteZuletzt);
        // Sicherung: kein Rueckruf mehr
        Assert.False(z.Anfordern((5 * T) + 0.004));
        Assert.False(z.Notfall((5 * T) + (2 * T)));
        Assert.True(z.Notfall((5 * T) + (4 * T)));
    }
}
