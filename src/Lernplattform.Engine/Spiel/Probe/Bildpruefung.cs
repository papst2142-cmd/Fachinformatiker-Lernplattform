using System.Globalization;

namespace Lernplattform.Core.Spiel.Probe;

/// <summary>
/// Patch A 1.20.4 (Weisung P12-457 Punkt 1, Nico: „30 FPS Vorgabe an schwachen Geraeten“): prueft einmal nach dem Start des Spiels,
/// ob das Geraet ohne Bildbremse den Takt des Bildschirms haelt. Nur wenn die Grafikstufe automatisch gewaehlt wurde (nie eine eigene
/// Wahl), nur an Bildschirmen mit 50 bis 65 Hz (am PC ohne Takt-Rueckruf nie) und nur bei Stufen ohne Bremse oder mit 60.
/// Gemessen wird ein Fenster von <see cref="FensterSekunden"/> Sekunden laufender Bilder nach <see cref="VorlaufSekunden"/> Sekunden
/// Vorlauf. Schwach (Ergebnis 30) ist es, wenn eins von beiden gilt (E1, Werte des Galaxy Tab A8 in A 1.20.3: Mitte „bis Abgabe“
/// 32,6 bis 33,3 ms, 50 bis 56 Bilder je s bei 60 Hz):
/// <list type="number">
/// <item>die Mitte von „bis Abgabe“ (Beginn des Zeichnens bis der Bildschirm das Bild uebernimmt) liegt bei mindestens
/// <see cref="AbgabeTakte"/> Takten (60 Hz: 29,2 ms; ein Geraet, das mithaelt, liegt bei rund einem Takt) und mindestens
/// <see cref="VerpasstAnteil"/> der laufenden Bilder kommen mehr als <see cref="VerpasstTakte"/> Takte nach dem Bild davor (das
/// Geraet verpasst Takte; nur spaete Abgabe bei vollen 60 Bildern je Sekunde ist kein Grund);</item>
/// <item>es kommen im Lauf weniger als <see cref="BilderAnteil"/> der Bildwiederholrate je Sekunde (60 Hz: 51).</item>
/// </list>
/// Sonst bleibt alles, wie es ist. Kommt in der ganzen Zeit kein volles Fenster zusammen, gibt es kein Ergebnis (naechster Start).
/// </summary>
public sealed class Bildpruefung
{
    /// <summary>So lange nach dem ersten Bild wird nicht gemessen (Laden, erste Bilder).</summary>
    public const double VorlaufSekunden = 5;

    /// <summary>So lange laufen die Bilder in die Messung ein.</summary>
    public const double FensterSekunden = 10;

    /// <summary>Mindestens so viele laufende Bilder je Takt im Fenster (sonst lief zu wenig, kein Urteil).</summary>
    public const double MindestAnteil = 0.5;

    /// <summary>Ab so vielen Takten „bis Abgabe“ (Mitte) gilt das Geraet als zu langsam fuer jeden Takt.</summary>
    public const double AbgabeTakte = 1.75;

    /// <summary>Ein laufendes Bild mehr als so viele Takte nach dem Bild davor hat einen Takt verpasst (60 Hz: 25 ms).</summary>
    public const double VerpasstTakte = 1.5;

    /// <summary>Ab diesem Anteil verpasster Takte zaehlt die spaete Abgabe.</summary>
    public const double VerpasstAnteil = 0.05;

    /// <summary>Unter diesem Anteil der Bildwiederholrate je Sekunde gilt es als zu langsam.</summary>
    public const double BilderAnteil = 0.85;

    /// <summary>Bilder je Sekunde, mit denen ein schwaches Geraet startet (Nicos Wahl).</summary>
    public const int BilderSchwach = Grafikstufen.BilderNiedrig;

    /// <summary>Ergebnis: <see cref="Bilder"/> = 30 (schwach) oder 0 (bleibt), dazu die gemessenen Werte fuer den Bericht.</summary>
    public sealed record Ergebnis(int Bilder, double AbgabeMitteMs, double BilderJeSekunde, double Hertz, int Zahl, double Verpasst)
    {
        public bool Schwach => Bilder > 0;

        /// <summary>Zeile fuer den Bericht (einstellungen.json und spiel_bilder.log).</summary>
        public string Text => string.Create(CultureInfo.InvariantCulture,
            $"Prüfung 60 FPS nach dem Start: {(Schwach ? "hält den Takt nicht, Vorgabe " + Bilder + " Bilder je s" : "hält den Takt, bleibt")} (bis Abgabe Mitte {BildZeiten.Ms(AbgabeMitteMs)} ms, {BildZeiten.Ms(BilderJeSekunde)} Bilder je s im Lauf, {Verpasst * 100:0} % mit verpasstem Takt, {Hertz:0} Hz, {Zahl} Bilder)");
    }

    private double _erstes = double.NaN;
    private readonly List<double> _abgaben = [];
    private double _laufSumme;
    private int _lauf;
    private int _verpasst;

    /// <summary>Das Ergebnis, sobald das Fenster voll ist (sonst null).</summary>
    public Ergebnis? Fertig { get; private set; }

    /// <summary>Wird nach dieser Stufe und diesem Bildschirm geprueft? (Bremse 0 oder 60, 50 bis 65 Hz.)</summary>
    public static bool Pruefbar(int bilderHoechstens, double hertz) =>
        !Alt.Value && (bilderHoechstens is 0 or 60) && hertz is >= 50 and <= 65;

    /// <summary>Ein gezeichnetes Bild: Zeit (s), Abstand zum Bild davor (ms), Stufe und Bildwiederholrate.</summary>
    public void Bild(double zeit, double abstandMs, int bilderHoechstens, double hertz)
    {
        if (Fertig is not null || !Pruefbar(bilderHoechstens, hertz))
        {
            return;
        }
        if (double.IsNaN(_erstes))
        {
            _erstes = zeit;
        }
        var ab = _erstes + VorlaufSekunden;
        if (zeit < ab)
        {
            return;
        }
        if (abstandMs > 0 && abstandMs < BildZeiten.PauseAb * 1000)
        {
            _laufSumme += abstandMs;
            _lauf++;
            _verpasst += abstandMs > VerpasstTakte * 1000 / hertz ? 1 : 0;
        }
        if (zeit >= ab + FensterSekunden)
        {
            Abschliessen(hertz);
        }
    }

    /// <summary>„Bis Abgabe“ eines Bilds im Fenster (kommt ein bis zwei Bilder spaeter).</summary>
    public void Abgabe(double zeit, double ms)
    {
        if (Fertig is null && !double.IsNaN(_erstes) && zeit >= _erstes + VorlaufSekunden && ms >= 0)
        {
            _abgaben.Add(ms);
        }
    }

    private void Abschliessen(double hertz)
    {
        var takt = 1000 / hertz;
        if (_lauf < MindestAnteil * FensterSekunden * hertz || _abgaben.Count < MindestAnteil * FensterSekunden * hertz)
        {
            // zu wenig gelaufen (Pausen): neu beginnen
            _erstes = double.NaN;
            _abgaben.Clear();
            (_laufSumme, _lauf, _verpasst) = (0, 0, 0);
            return;
        }
        _abgaben.Sort();
        var mitte = _abgaben[_abgaben.Count / 2];
        var jeSekunde = 1000 / (_laufSumme / _lauf);
        var verpasst = (double)_verpasst / _lauf;
        var schwach = (mitte >= AbgabeTakte * takt && verpasst >= VerpasstAnteil) || jeSekunde < BilderAnteil * hertz;
        Fertig = new Ergebnis(schwach ? BilderSchwach : 0, mitte, jeSekunde, hertz, _lauf, verpasst);
    }

    private static readonly AsyncLocal<bool> Alt = new();

    /// <summary>Nur Gegenprobe: ohne Pruefung wie bis A 1.20.3 (nie eine Vorgabe von 30).</summary>
    public static bool AltFuerTests { get => Alt.Value; set => Alt.Value = value; }
}
