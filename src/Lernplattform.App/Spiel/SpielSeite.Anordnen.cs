using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.TextFormatting;
using Avalonia.Threading;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Texte;
using Lernplattform.Design;
using Lernplattform.Views;
using Knopf = Lernplattform.Core.Spiel.KnopfAnordnung.Knopf;
using Platz = Lernplattform.Core.Spiel.KnopfAnordnung.Platz;

namespace Lernplattform.Spiel;

/// <summary>
/// Welle A 1.9.0 (Sammelliste 450, Weisungen P12-375 bis P12-377, Nico 1a 2b 3a 4a 5a+b, Frage 1a): „Knöpfe anordnen“. Am Handy
/// und Tablet lassen sich die sechs runden Knoepfe (Springen, Hinknien, Hinlegen, Handlung, Ich-Sicht, Spiel-Handy) verschieben und
/// je Knopf von 50 bis 150 % vergroessern oder verkleinern (100 % = Mitte = heute); X und Sticks bleiben fest. Hoch und quer haben
/// je eine eigene Anordnung. Der Bearbeiten-Modus liegt ueber dem angehaltenen Spiel (Sticks, Antippen und Tasten gesperrt): oben
/// die Leiste mit Name, Regler, Raster-Schalter, Pfeilen, „Standard“, „Abbrechen“, „Fertig“ (Abnahmebilder P12-240 und P12-241).
/// Ohne eigene Anordnung bleibt alles genau wie in A 1.8.0 (Abnahmesatz A1). Gespeichert wird nur ueber
/// <c>Einstellungen.Aendern</c> (<see cref="KnopfAnordnung.Schluessel"/>, <see cref="KnopfAnordnung.SchluesselRaster"/>).
/// </summary>
public sealed partial class SpielSeite
{
    private Anordnung? _anordnen;
    private (Sticks.Bereich B, (double L, double O, double R, double U) S, object G, Dictionary<Knopf, Platz>? A)? _eigeneCache;
    private bool _passtNichtGezeigt;
    private Border? _passtNichtHinweis;

    private Grid? _anordnenEbene;
    private AnordnenBild? _anordnenBild;
    private AnordnenBild? _anordnenRingOben;
    private List<Rect> _anordnenStickTexte = [];
    private Canvas? _anordnenFlaeche;
    private readonly Dictionary<Knopf, DaumenKnopf> _anordnenKnoepfe = [];
    private Border? _anordnenLeiste;
    private TextBlock? _anordnenTitel;
    private TextBlock? _anordnenName;
    private Slider? _anordnenRegler;
    private TextBlock? _anordnenProzent;
    private ToggleSwitch? _anordnenRaster;
    private StackPanel? _anordnenPfeile;
    private Button? _anordnenAusblenden;
    private Button? _anordnenAlleEin;
    private WrapPanel? _anordnenRechts;
    private Border? _anordnenHinweis;
    private TextBlock? _anordnenHinweisText;
    private bool _anordnenSetzen;
    private string _anordnenSchluessel = "";

    /// <summary>Laeuft der Bearbeiten-Modus „Knöpfe anordnen“?</summary>
    public bool AnordnenAktiv => _anordnen is not null;

    /// <summary>Sicherer Bereich des Geraets (Kerbe, Systemleisten) als links, oben, rechts, unten.</summary>
    private (double L, double O, double R, double U) SicherRand
    {
        get
        {
            var s = _oben?.InsetsManager?.SafeAreaPadding ?? default;
            return (s.Left, s.Top, s.Right, s.Bottom);
        }
    }

    private static (double X, double Y) Mitte(Platz p) => (p.X, p.Y);

    /// <summary>
    /// Wirksame eigene Anordnung fuer die aktuelle Groesse und Ausrichtung (null = Standard wie A 1.8.0). Passt die gemerkte
    /// Anordnung hier nicht, gilt der Standard und einmal je Sitzung erscheint ein Hinweis.
    /// </summary>
    private Dictionary<Knopf, Platz>? EigeneLagen
    {
        get
        {
            var g = KnopfAnordnung.Gespeichert;
            if (g.Count == 0)
            {
                return null;
            }
            var b = Flaeche.GrundBereich;
            if (b.Breite <= 1 || b.Hoehe <= 1)
            {
                return null;
            }
            var s = SicherRand;
            if (_eigeneCache is { } c && c.B == b && c.S == s && ReferenceEquals(c.G, g))
            {
                return c.A;
            }
            var a = KnopfAnordnung.Wirksam(b, s, out var passtNicht);
            _eigeneCache = (b, s, g, a);
            if (passtNicht && !_passtNichtGezeigt)
            {
                _passtNichtGezeigt = true;
                Dispatcher.UIThread.Post(PasstNichtZeigen);
            }
            return a;
        }
    }

    /// <summary>Start-Test: der Hinweis „passt hier nicht“ wurde in dieser Sitzung gezeigt.</summary>
    public bool AnordnenPasstNichtGezeigt => _passtNichtGezeigt;

    private void PasstNichtZeigen()
    {
        if (_passtNichtHinweis is null)
        {
            _passtNichtHinweis = Pille(out var text);
            text.Text = SpielProbeTexte.AnordnenPasstNicht;
            _passtNichtHinweis.HorizontalAlignment = HorizontalAlignment.Center;
            _passtNichtHinweis.VerticalAlignment = VerticalAlignment.Center;
            _passtNichtHinweis.IsHitTestVisible = false;
            Children.Add(_passtNichtHinweis);
        }
        _passtNichtHinweis.IsVisible = true;
        DispatcherTimer.RunOnce(() => _passtNichtHinweis.IsVisible = false, TimeSpan.FromSeconds(4));
    }

    /// <summary>Dunkle Pille mit weissem Text (Hinweis im Bearbeiten-Modus und im Spiel).</summary>
    private static Border Pille(out TextBlock text)
    {
        text = new TextBlock { Foreground = Brushes.White, TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center }.Groesse("Klein");
        return new Border
        {
            Background = new SolidColorBrush(Color.FromArgb(200, 20, 28, 36)),
            CornerRadius = new CornerRadius(16),
            Padding = new Thickness(14, 6),
            MaxWidth = 560,
            Child = text,
        };
    }

    // ---------------------------------------------------------------- Sitzung

    /// <summary>Zustand einer Sitzung im Bearbeiten-Modus.</summary>
    private sealed class Anordnung
    {
        public Action? Danach { get; init; }

        public bool TafelWar { get; init; }

        /// <summary>Entwurf je Ausrichtung (null = Standard); nur geaenderte Ausrichtungen werden gespeichert.</summary>
        public Dictionary<string, Dictionary<Knopf, KnopfAnordnung.Gemerkt>?> Entwurf { get; } = [];

        public HashSet<string> Geaendert { get; } = [];

        public string Ausrichtung { get; set; } = "";

        public Sticks.Bereich Bereich { get; set; }

        public (double L, double O, double R, double U) Sicher { get; set; }

        public Dictionary<Knopf, Platz> Lagen { get; set; } = [];

        public Knopf? Gewaehlt { get; set; }

        public long? Finger { get; set; }

        public Point Versatz { get; set; }

        public Platz LetzteGute { get; set; }

        public KnopfAnordnung.Fehler Fehler { get; set; }

        /// <summary>Knopf, der gerade rot ist (Ziehen an eine ungueltige Stelle oder zu gross).</summary>
        public Knopf? Rot { get; set; }

        /// <summary>Grund, warum <see cref="Rot"/> rot ist (Groesse oder Pfeil ohne Ziehen).</summary>
        public KnopfAnordnung.Fehler RotFehler { get; set; }

        public bool Gezogen { get; set; }

        public bool SpeichernFehlgeschlagen { get; set; }

        /// <summary>Welle A 1.23.0: ausgeblendete Knoepfe und Sticks dieser Sitzung (gilt hoch und quer zusammen, Nico 5a).</summary>
        public HashSet<Knopf> Aus { get; } = [.. KnopfAnordnung.Ausgeblendet];

        /// <summary>Wurde in dieser Sitzung aus- oder eingeblendet (dann wird die Liste beim Speichern geschrieben)?</summary>
        public bool AusGeaendert { get; set; }
    }

    /// <summary>Start-Test: aktuelle Lagen im Bearbeiten-Modus (Punkte der Spielflaeche), gewaehlter Knopf und Fehler.</summary>
    public (IReadOnlyDictionary<Knopf, Platz> Lagen, Knopf? Gewaehlt, KnopfAnordnung.Fehler Fehler)? AnordnenStand =>
        _anordnen is { } s ? (s.Lagen, s.Gewaehlt, s.Fehler) : null;

    /// <summary>Start-Test: Knoepfe, Regler, Raster-Schalter und Leiste des Bearbeiten-Modus.</summary>
    internal (IReadOnlyDictionary<Knopf, DaumenKnopf> Knoepfe, Slider? Regler, ToggleSwitch? Raster, Border? Leiste, Border? Hinweis) AnordnenTeile =>
        (_anordnenKnoepfe, _anordnenRegler, _anordnenRaster, _anordnenLeiste, _anordnenHinweis);

    /// <summary>
    /// Bearbeiten-Modus oeffnen (Optionen > Steuerung > „Knöpfe anordnen“). <paramref name="danach"/> laeuft nach „Fertig“ und
    /// „Abbrechen“ (zurueck zu den Optionen).
    /// </summary>
    public void AnordnenStarten(Action? danach = null)
    {
        if (_anordnen is not null)
        {
            return;
        }
        AnordnenAnlegen();
        Flaeche.GehTastenLos();
        var s = new Anordnung { Danach = danach, TafelWar = Tafel?.IsVisible ?? false };
        foreach (var (ausrichtung, gemerkt) in KnopfAnordnung.Gespeichert)
        {
            s.Entwurf[ausrichtung] = new Dictionary<Knopf, KnopfAnordnung.Gemerkt>(gemerkt);
        }
        _anordnen = s;
        if (Tafel is { IsVisible: true } tafel)
        {
            tafel.IsVisible = false;
        }
        if (_auswahl is { IsVisible: true })
        {
            AuswahlZu();
        }
        _anordnenSchluessel = "";
        _anordnenEbene!.IsVisible = true;
        DaumenSetzen();
        AnordnenLegen();
        _anordnenRegler?.Focus();
    }

    /// <summary>„Fertig“ (speichern = true) oder „Abbrechen“; false = Speichern fehlgeschlagen, der Modus bleibt offen.</summary>
    public bool AnordnenEnde(bool speichern)
    {
        if (_anordnen is not { } s)
        {
            return true;
        }
        if (speichern)
        {
            s.Entwurf[s.Ausrichtung] = Merken(s);
            s.Geaendert.Add(s.Ausrichtung);
            if (!Programm.Zustand.Aendere(werte =>
                {
                    foreach (var ausrichtung in s.Geaendert)
                    {
                        KnopfAnordnung.Wert(werte, ausrichtung, s.Entwurf.GetValueOrDefault(ausrichtung));
                    }
                    if (s.AusGeaendert)
                    {
                        KnopfAnordnung.AusWert(werte, s.Aus);
                    }
                }))
            {
                // nicht gespeichert (Datei gesperrt, nur Anzeige): nichts geht still verloren, der Modus bleibt offen
                s.SpeichernFehlgeschlagen = true;
                _anordnenSchluessel = "";
                AnordnenLegen();
                return false;
            }
            KnopfAnordnung.Uebernehmen(Programm.Zustand.Werte);
        }
        _anordnen = null;
        _eigeneCache = null;
        _passtNichtGezeigt = false;
        _anordnenEbene!.IsVisible = false;
        if (s.TafelWar && Tafel is { } tafel)
        {
            tafel.Zeichnen();
        }
        DaumenSetzen();
        Flaeche.AnfordernBild();
        s.Danach?.Invoke();
        return true;
    }

    /// <summary>Lagen der aktuellen Ausrichtung zum Speichern (null = Standard oder nicht alle sechs Knoepfe da).</summary>
    private static Dictionary<Knopf, KnopfAnordnung.Gemerkt>? Merken(Anordnung s)
    {
        if (!KnopfAnordnung.Alle.All(s.Lagen.ContainsKey) || KnopfAnordnung.IstStandard(s.Lagen, s.Bereich))
        {
            return null;
        }
        return s.Lagen.Keys.ToDictionary(k => k, k => KnopfAnordnung.Merken(s.Lagen[k], s.Bereich, s.Sicher));
    }

    /// <summary>„Standard“: nach einer Rueckfrage alle Knoepfe dieser Ausrichtung zurueck (Lage und Groesse).</summary>
    public async Task AnordnenStandardAsync()
    {
        if (_anordnen is not { } s)
        {
            return;
        }
        var quer = s.Ausrichtung == "quer";
        var wahl = await Dialog.Zeigen(SpielProbeTexte.AnordnenStandardTitel,
            string.Format(CultureInfo.InvariantCulture, SpielProbeTexte.AnordnenStandardFrage,
                quer ? SpielProbeTexte.Querformat : SpielProbeTexte.Hochformat, quer ? SpielProbeTexte.Hochformat : SpielProbeTexte.Querformat),
            SpielProbeTexte.AnordnenZuruecksetzen, SpielProbeTexte.AnordnenAbbrechen);
        if (wahl == 0)
        {
            AnordnenStandardSetzen();
        }
    }

    /// <summary>Standard der aktuellen Ausrichtung setzen (ohne Rueckfrage; Start-Test).</summary>
    public void AnordnenStandardSetzen()
    {
        if (_anordnen is not { } s)
        {
            return;
        }
        s.Lagen = KnopfAnordnung.Standard(s.Bereich);
        s.Entwurf[s.Ausrichtung] = null;
        s.Geaendert.Add(s.Ausrichtung);
        // Nico 5a: „Standard“ holt auch alle ausgeblendeten zurueck
        if (s.Aus.Count > 0)
        {
            s.Aus.Clear();
            s.AusGeaendert = true;
        }
        s.Gewaehlt = null;
        s.Rot = null;
        s.Fehler = KnopfAnordnung.Fehler.Keiner;
        AnordnenLegen();
    }

    // ---------------------------------------------------------------- Bedienung

    /// <summary>Knopf waehlen (antippen oder Screenreader).</summary>
    public void AnordnenWaehlen(Knopf? k)
    {
        if (_anordnen is not { } s)
        {
            return;
        }
        s.Gewaehlt = k is { } w && s.Lagen.ContainsKey(w) ? w : null;
        s.Rot = null;
        AnordnenLegen();
    }

    /// <summary>Ziehen beginnen: Finger an (x, y) in Punkten der Spielflaeche; true = ein Knopf liegt dort.</summary>
    public bool AnordnenDruecken(long finger, Point p)
    {
        if (_anordnen is not { } s)
        {
            return false;
        }
        Knopf? treffer = null;
        var bester = double.MaxValue;
        foreach (var (k, platz) in s.Lagen)
        {
            var t = KnopfAnordnung.Treffer(KnopfAnordnung.Durchmesser(k, s.Bereich, platz.Prozent)) / 2;
            var weg = Math.Sqrt(((p.X - platz.X) * (p.X - platz.X)) + ((p.Y - platz.Y) * (p.Y - platz.Y)));
            // Welle A 1.23.0: ein ausgeblendeter Knopf gibt seinen Platz frei; liegt dort ein sichtbarer, gewinnt der sichtbare
            var wert = weg + (s.Aus.Contains(k) ? 10_000 : 0);
            if (weg <= t && wert < bester)
            {
                bester = wert;
                treffer = k;
            }
        }
        s.Rot = null;
        s.SpeichernFehlgeschlagen = false;
        if (treffer is not { } knopf)
        {
            s.Gewaehlt = null;
            AnordnenLegen();
            return false;
        }
        s.Gewaehlt = knopf;
        s.Finger = finger;
        var mitte = s.Lagen[knopf];
        s.Versatz = new Point(p.X - mitte.X, p.Y - mitte.Y);
        s.LetzteGute = mitte;
        s.Gezogen = false;
        s.Fehler = KnopfAnordnung.Fehler.Keiner;
        AnordnenLegen();
        return true;
    }

    /// <summary>Finger bewegt (Punkte der Spielflaeche): der Knopf folgt, rastet ein (Raster an) und wird rot an ungueltiger Stelle.</summary>
    public void AnordnenZiehen(long finger, Point p)
    {
        if (_anordnen is not { Finger: { } f, Gewaehlt: { } k } s || f != finger)
        {
            return;
        }
        var wunsch = new Platz(p.X - s.Versatz.X, p.Y - s.Versatz.Y, s.Lagen[k].Prozent);
        if (KnopfAnordnung.RasterAn)
        {
            wunsch = KnopfAnordnung.Einrasten(wunsch);
        }
        s.Fehler = KnopfAnordnung.PruefenEiner(s.Lagen, k, wunsch, s.Bereich, s.Sicher, aus: AusOhne(s, k));
        s.Lagen[k] = wunsch;
        s.Rot = s.Fehler == KnopfAnordnung.Fehler.Keiner ? null : k;
        if (s.Fehler == KnopfAnordnung.Fehler.Keiner)
        {
            s.LetzteGute = wunsch;
        }
        s.Gezogen = true;
        AnordnenLegen();
    }

    /// <summary>Finger los: an ungueltiger Stelle springt der Knopf an die letzte erlaubte zurueck.</summary>
    public void AnordnenLoslassen(long finger)
    {
        if (_anordnen is not { Finger: { } f } s || f != finger)
        {
            return;
        }
        if (s.Gewaehlt is { } k && s.Fehler != KnopfAnordnung.Fehler.Keiner)
        {
            s.Lagen[k] = s.LetzteGute;
        }
        if (s.Gezogen)
        {
            s.Geaendert.Add(s.Ausrichtung);
        }
        s.Finger = null;
        s.Fehler = KnopfAnordnung.Fehler.Keiner;
        s.Rot = null;
        AnordnenLegen();
    }

    /// <summary>
    /// Groesse des gewaehlten Knopfs setzen (50 bis 150 %). Ragt er dann ueber den Rand, rueckt er nach innen; wuerde er einen
    /// anderen Knopf beruehren, wird er rot und bleibt bei der letzten passenden Groesse. true = gesetzt.
    /// </summary>
    public bool AnordnenGroesse(int prozent)
    {
        if (_anordnen is not { Gewaehlt: { } k } s)
        {
            return false;
        }
        var neu = s.Lagen[k] with { Prozent = KnopfAnordnung.GroesseBegrenzen(prozent) };
        var fehler = KnopfAnordnung.PruefenEiner(s.Lagen, k, neu, s.Bereich, s.Sicher, aus: AusOhne(s, k));
        if (fehler == KnopfAnordnung.Fehler.Aussen)
        {
            var t = KnopfAnordnung.Treffer(KnopfAnordnung.Durchmesser(k, s.Bereich, neu.Prozent)) / 2;
            var (x1, y1, x2, y2) = KnopfAnordnung.Erlaubt(s.Bereich, s.Sicher);
            if (x2 - x1 >= 2 * t && y2 - y1 >= 2 * t)
            {
                neu = neu with { X = Math.Clamp(neu.X, x1 + t, x2 - t), Y = Math.Clamp(neu.Y, y1 + t, y2 - t) };
                fehler = KnopfAnordnung.PruefenEiner(s.Lagen, k, neu, s.Bereich, s.Sicher, aus: AusOhne(s, k));
            }
        }
        if (fehler != KnopfAnordnung.Fehler.Keiner)
        {
            s.Rot = k;
            s.RotFehler = fehler;
            AnordnenLegen();
            return false;
        }
        s.Lagen[k] = neu;
        s.Rot = null;
        s.Geaendert.Add(s.Ausrichtung);
        AnordnenLegen();
        return true;
    }

    /// <summary>Pfeil-Knopf: den gewaehlten Knopf um einen Rasterschritt verschieben (nur an eine erlaubte Stelle). true = verschoben.</summary>
    public bool AnordnenSchritt(int dx, int dy)
    {
        if (_anordnen is not { Gewaehlt: { } k } s)
        {
            return false;
        }
        var p = s.Lagen[k];
        var neu = p with { X = p.X + (dx * KnopfAnordnung.Raster), Y = p.Y + (dy * KnopfAnordnung.Raster) };
        if (KnopfAnordnung.RasterAn)
        {
            neu = KnopfAnordnung.Einrasten(neu);
        }
        var fehler = KnopfAnordnung.PruefenEiner(s.Lagen, k, neu, s.Bereich, s.Sicher, aus: AusOhne(s, k));
        if (fehler != KnopfAnordnung.Fehler.Keiner)
        {
            s.Rot = k;
            s.RotFehler = fehler;
            AnordnenLegen();
            return false;
        }
        s.Lagen[k] = neu;
        s.Rot = null;
        s.Geaendert.Add(s.Ausrichtung);
        AnordnenLegen();
        return true;
    }

    /// <summary>Raster-Schalter: wirkt sofort und wird gleich gemerkt; false = nicht gespeichert (Schalter zeigt wieder, was gilt).</summary>
    public bool AnordnenRasterSetzen(bool an)
    {
        var ok = Programm.Zustand.Aendere(werte => KnopfAnordnung.RasterWert(werte, an));
        if (ok)
        {
            KnopfAnordnung.RasterAn = an;
        }
        if (_anordnenRaster is { } schalter && schalter.IsChecked != KnopfAnordnung.RasterAn)
        {
            _anordnenSetzen = true;
            schalter.IsChecked = KnopfAnordnung.RasterAn;
            _anordnenSetzen = false;
        }
        if (_anordnen is { } s)
        {
            s.SpeichernFehlgeschlagen = !ok;
        }
        AnordnenLegen();
        return ok;
    }

    /// <summary>
    /// Ausgeblendete dieser Sitzung ohne <paramref name="k"/>: ein ausgeblendeter Knopf, den man zieht oder groesser macht, wird
    /// wie ein sichtbarer geprueft (er soll beim Einblenden passen); die anderen ausgeblendeten geben ihren Platz frei.
    /// </summary>
    private static HashSet<Knopf> AusOhne(Anordnung s, Knopf k) => [.. s.Aus.Where(a => a != k)];

    /// <summary>
    /// Welle A 1.23.0: gewaehlten Knopf oder Stick aus- oder einblenden (gilt hoch und quer, gespeichert mit „Fertig“). Beim
    /// Einblenden rueckt er an die naechste freie Stelle, wenn sein Platz inzwischen belegt ist (E1 P12-300); gibt es keine, bleibt
    /// er ausgeblendet und wird rot. true = umgeschaltet.
    /// </summary>
    public bool AnordnenAusblendenUmschalten()
    {
        if (_anordnen is not { Gewaehlt: { } k } s)
        {
            return false;
        }
        if (!s.Aus.Contains(k))
        {
            s.Aus.Add(k);
        }
        else if (!Einblenden(s, k))
        {
            s.Rot = k;
            s.RotFehler = KnopfAnordnung.Fehler.Ueberlappt;
            AnordnenLegen();
            return false;
        }
        s.AusGeaendert = true;
        s.Rot = null;
        AnordnenLegen();
        return true;
    }

    /// <summary>„Alle einblenden“: jeden ausgeblendeten zurueck (an die naechste freie Stelle); false = mindestens einer passte nicht.</summary>
    public bool AnordnenAlleEinblenden()
    {
        if (_anordnen is not { } s)
        {
            return false;
        }
        var alle = true;
        foreach (var k in KnopfAnordnung.MitSticks.Where(s.Aus.Contains).ToList())
        {
            if (Einblenden(s, k))
            {
                s.AusGeaendert = true;
            }
            else
            {
                alle = false;
                s.Rot = k;
                s.RotFehler = KnopfAnordnung.Fehler.Ueberlappt;
            }
        }
        if (alle)
        {
            s.Rot = null;
        }
        AnordnenLegen();
        return alle;
    }

    /// <summary>Einen ausgeblendeten Knopf einblenden: an seinem Platz oder dem naechsten freien (mit Platz fuer die Sticks).</summary>
    private static bool Einblenden(Anordnung s, Knopf k)
    {
        if (!s.Lagen.TryGetValue(k, out var platz))
        {
            s.Aus.Remove(k);
            return true;
        }
        var ohne = AusOhne(s, k);
        if (KnopfAnordnung.NaechsteErlaubte(s.Lagen, k, platz, s.Bereich, s.Sicher, ohneStick: false, aus: ohne) is not { } neu)
        {
            return false;
        }
        s.Lagen[k] = neu;
        s.Aus.Remove(k);
        s.Geaendert.Add(s.Ausrichtung);
        return true;
    }

    private static string AusFolge(Knopf k) => k switch
    {
        Knopf.Springen => SpielProbeTexte.AusFolgeSpringen,
        Knopf.Knien => SpielProbeTexte.AusFolgeKnien,
        Knopf.Liegen => SpielProbeTexte.AusFolgeLiegen,
        Knopf.Handlung => SpielProbeTexte.AusFolgeHandlung,
        Knopf.Ich => SpielProbeTexte.AusFolgeIch,
        Knopf.Telefon => SpielProbeTexte.AusFolgeTelefon,
        _ => SpielProbeTexte.AusFolgeStick,
    };

    // ---------------------------------------------------------------- Aufbau

    private void AnordnenAnlegen()
    {
        if (_anordnenEbene is not null)
        {
            return;
        }
        _anordnenBild = new AnordnenBild { IsHitTestVisible = false };
        // Weisung P12-378 (A10): der Ring des gewaehlten oder gezogenen Knopfs liegt ueber allem (auch ueber Leiste und Hinweis)
        _anordnenRingOben = new AnordnenBild { IsHitTestVisible = false, NurRing = true };
        _anordnenFlaeche = new Canvas();
        var ebene = new Grid { Background = Brushes.Transparent, IsVisible = false, ClipToBounds = true };
        ebene.Children.Add(_anordnenBild);
        ebene.Children.Add(_anordnenFlaeche);
        ebene.Children.Add(_anordnenRingOben);
        var symbole = new Dictionary<Knopf, DaumenSymbol>
        {
            [Knopf.Springen] = DaumenSymbol.Springen,
            [Knopf.Knien] = DaumenSymbol.Knien,
            [Knopf.Liegen] = DaumenSymbol.Liegen,
            [Knopf.Handlung] = DaumenSymbol.Hand,
            [Knopf.Ich] = DaumenSymbol.Auge,
            [Knopf.Telefon] = DaumenSymbol.Telefon,
        };
        foreach (var k in KnopfAnordnung.Alle)
        {
            // nur Anzeige: gezogen wird auf der Ebene; der Screenreader waehlt den Knopf (danach die Pfeile oben)
            var knopf = new DaumenKnopf(symbole[k]) { IsHitTestVisible = false };
            var kk = k;
            knopf.Getippt += () => AnordnenWaehlen(kk);
            _anordnenKnoepfe[k] = knopf;
            _anordnenFlaeche.Children.Add(knopf);
        }
        _anordnenLeiste = LeisteBauen();
        _anordnenFlaeche.Children.Add(_anordnenLeiste);
        _anordnenHinweis = Pille(out var hinweis);
        _anordnenHinweis.IsHitTestVisible = false;
        _anordnenHinweisText = hinweis;
        _anordnenFlaeche.Children.Add(_anordnenHinweis);
        ebene.AddHandler(PointerPressedEvent, (_, e) =>
        {
            if (LiegtAufLeiste(e))
            {
                return;
            }
            e.Handled = true;
            if (AnordnenDruecken(e.Pointer.Id, e.GetPosition(Flaeche)))
            {
                e.Pointer.Capture(ebene);
            }
        }, Avalonia.Interactivity.RoutingStrategies.Tunnel);
        ebene.AddHandler(PointerMovedEvent, (_, e) =>
        {
            if (_anordnen is { Finger: { } f } && f == e.Pointer.Id)
            {
                e.Handled = true;
                AnordnenZiehen(e.Pointer.Id, e.GetPosition(Flaeche));
            }
        }, Avalonia.Interactivity.RoutingStrategies.Tunnel);
        ebene.AddHandler(PointerReleasedEvent, (_, e) =>
        {
            if (_anordnen is { Finger: { } f } && f == e.Pointer.Id)
            {
                e.Handled = true;
                e.Pointer.Capture(null);
                AnordnenLoslassen(e.Pointer.Id);
            }
        }, Avalonia.Interactivity.RoutingStrategies.Tunnel);
        ebene.PointerCaptureLost += (_, e) => AnordnenLoslassen(e.Pointer.Id);
        _anordnenEbene = ebene;
        Children.Add(ebene);
    }

    private bool LiegtAufLeiste(PointerEventArgs e) =>
        _anordnenLeiste is { IsVisible: true } leiste && e.GetPosition(leiste) is var p && p.X >= 0 && p.Y >= 0
        && p.X <= leiste.Bounds.Width && p.Y <= leiste.Bounds.Height;

    private Border LeisteBauen()
    {
        _anordnenTitel = Schrift.Text(SpielProbeTexte.KnoepfeAnordnen, "Normal", FontWeight.Bold);
        _anordnenTitel.VerticalAlignment = VerticalAlignment.Center;
        _anordnenName = Schrift.Text(SpielProbeTexte.AnordnenTippen, "Normal", FontWeight.Bold, "Pinsel.muted");
        _anordnenName.VerticalAlignment = VerticalAlignment.Center;
        _anordnenRegler = new Slider
        {
            Minimum = KnopfAnordnung.GroesseMin,
            Maximum = KnopfAnordnung.GroesseMax,
            SmallChange = KnopfAnordnung.GroesseSchritt,
            LargeChange = 2 * KnopfAnordnung.GroesseSchritt,
            TickFrequency = KnopfAnordnung.GroesseSchritt,
            IsSnapToTickEnabled = true,
            Value = KnopfAnordnung.GroesseVorgabe,
            Width = 160,
            VerticalAlignment = VerticalAlignment.Center,
            IsEnabled = false,
        };
        Avalonia.Automation.AutomationProperties.SetName(_anordnenRegler, string.Format(CultureInfo.InvariantCulture, SpielProbeTexte.AnordnenGroesse, ""));
        _anordnenRegler.ValueChanged += (_, e) =>
        {
            if (_anordnenSetzen)
            {
                return;
            }
            // zu gross fuer diese Stelle: AnordnenLegen setzt den Regler auf die letzte passende Groesse zurueck
            AnordnenGroesse((int)Math.Round(e.NewValue));
        };
        _anordnenProzent = Schrift.Text("–", "Normal", FontWeight.Normal, "Pinsel.text");
        _anordnenProzent.VerticalAlignment = VerticalAlignment.Center;
        _anordnenProzent.MinWidth = 48 * Schrift.Faktor;
        _anordnenRaster = new ToggleSwitch
        {
            Content = Schrift.Text(SpielProbeTexte.AnordnenRaster),
            IsChecked = KnopfAnordnung.RasterAn,
            OnContent = null,
            OffContent = null,
            VerticalAlignment = VerticalAlignment.Center,
        };
        Avalonia.Automation.AutomationProperties.SetName(_anordnenRaster, SpielProbeTexte.AnordnenRaster);
        _anordnenRaster.IsCheckedChanged += (_, _) =>
        {
            if (!_anordnenSetzen)
            {
                AnordnenRasterSetzen(_anordnenRaster.IsChecked == true);
            }
        };
        _anordnenPfeile = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4, VerticalAlignment = VerticalAlignment.Center, IsVisible = false };
        foreach (var (zeichen, dx, dy) in new[] { ("←", -1, 0), ("→", 1, 0), ("↑", 0, -1), ("↓", 0, 1) })
        {
            var pfeil = KleinerKnopf(zeichen, false);
            pfeil.Click += (_, _) => AnordnenSchritt(dx, dy);
            _anordnenPfeile.Children.Add(pfeil);
        }
        // Welle A 1.23.0 (Sammelliste 481): gewaehlten Knopf aus- oder einblenden, alle wieder einblenden
        _anordnenAusblenden = KleinerKnopf(SpielProbeTexte.AnordnenAusblenden, false);
        _anordnenAusblenden.IsVisible = false;
        _anordnenAusblenden.Click += (_, _) => AnordnenAusblendenUmschalten();
        _anordnenAlleEin = KleinerKnopf(SpielProbeTexte.AnordnenAlleEinblenden, false);
        _anordnenAlleEin.IsVisible = false;
        _anordnenAlleEin.Click += (_, _) => AnordnenAlleEinblenden();
        var standard = KleinerKnopf(SpielProbeTexte.AnordnenStandard, false);
        standard.Click += (_, _) => _ = AnordnenStandardAsync();
        var abbrechen = KleinerKnopf(SpielProbeTexte.AnordnenAbbrechen, false);
        abbrechen.Click += (_, _) => AnordnenEnde(false);
        var fertig = KleinerKnopf(SpielProbeTexte.AnordnenFertig, true);
        fertig.Click += (_, _) => AnordnenEnde(true);
        var links = new WrapPanel { Orientation = Orientation.Horizontal, ItemSpacing = 12, LineSpacing = 4, VerticalAlignment = VerticalAlignment.Center };
        links.Children.Add(_anordnenTitel);
        links.Children.Add(_anordnenName);
        links.Children.Add(_anordnenRegler);
        links.Children.Add(_anordnenProzent);
        links.Children.Add(_anordnenRaster);
        links.Children.Add(_anordnenPfeile);
        links.Children.Add(_anordnenAusblenden);
        links.Children.Add(_anordnenAlleEin);
        var rechts = new WrapPanel { Orientation = Orientation.Horizontal, ItemSpacing = 8, LineSpacing = 4, VerticalAlignment = VerticalAlignment.Center };
        rechts.Children.Add(standard);
        rechts.Children.Add(abbrechen);
        rechts.Children.Add(fertig);
        var zeile = new DockPanel { LastChildFill = true };
        DockPanel.SetDock(rechts, Dock.Right);
        rechts.HorizontalAlignment = HorizontalAlignment.Right;
        _anordnenRechts = rechts;
        zeile.Children.Add(rechts);
        zeile.Children.Add(links);
        var leiste = new Border
        {
            CornerRadius = new CornerRadius(14),
            Padding = new Thickness(12, 6),
            Child = zeile,
        };
        return leiste.Farbe(Border.BackgroundProperty, "Pinsel.card");
    }

    /// <summary>Kleiner Knopf der Leiste (Pille wie <see cref="Schrift.Knopf"/>, aber flacher, damit die Leiste in die Kopfzeile passt).</summary>
    private static Button KleinerKnopf(string text, bool betont)
    {
        var knopf = Schrift.Knopf(text, betont);
        knopf.Margin = default;
        knopf.Padding = new Thickness(12, 2);
        knopf.Bind(MinHeightProperty, knopf.GetResourceObservable("Schrift.Normal", v => v is double d ? 32 * d / 14 : 32));
        Avalonia.Automation.AutomationProperties.SetName(knopf, text);
        return knopf;
    }

    // ---------------------------------------------------------------- Legen und Zeichnen

    /// <summary>Alles im Bearbeiten-Modus an seine Stelle (nur bei einer Aenderung; die Seite ruft es nach jedem Layout).</summary>
    private void AnordnenLegen()
    {
        if (_anordnen is not { } s || _anordnenFlaeche is null || _anordnenBild is null || _anordnenLeiste is null)
        {
            return;
        }
        var b = Flaeche.GrundBereich;
        if (b.Breite <= 1 || b.Hoehe <= 1 || Flaeche.TranslatePoint(default, this) is not { } f0)
        {
            return;
        }
        var sicher = SicherRand;
        var ausrichtung = KnopfAnordnung.Ausrichtung(b);
        if (ausrichtung != s.Ausrichtung)
        {
            if (s.Ausrichtung.Length > 0)
            {
                // gedreht: diese Ausrichtung merken, die andere zeigen (je Ausrichtung eigene Anordnung, Nico 3a)
                s.Entwurf[s.Ausrichtung] = Merken(s);
            }
            s.Ausrichtung = ausrichtung;
            s.Lagen = (s.Entwurf.GetValueOrDefault(ausrichtung) is { } g ? KnopfAnordnung.Einpassen(g, b, sicher, out _) : null)
                ?? KnopfAnordnung.Standard(b);
            s.Gewaehlt = null;
            s.Finger = null;
            s.Rot = null;
        }
        else if (b != s.Bereich || sicher != s.Sicher)
        {
            // andere Groesse in derselben Ausrichtung (Leiste auf- oder zugeklappt, Schrift): einpassen
            var g = Merken(s);
            s.Lagen = (g is not null ? KnopfAnordnung.Einpassen(g, b, sicher, out _) : null) ?? KnopfAnordnung.Standard(b);
        }
        s.Bereich = b;
        s.Sicher = sicher;
        var schluessel = string.Join(";", s.Lagen.Select(e => $"{e.Key}:{e.Value.X:0.##},{e.Value.Y:0.##},{e.Value.Prozent}"))
            + $"|{string.Join(",", s.Aus)}|{AusTextAltFuerTests}|{HinweisAltFuerTests}|{_anordnenLeiste.Bounds.Height:0.#}|{b}|{sicher}|{s.Gewaehlt}|{s.Fehler}|{s.Rot}|{s.RotFehler}|{KnopfAnordnung.RasterAn}|{s.SpeichernFehlgeschlagen}|{Bounds.Width}x{Bounds.Height}|{Schrift.Faktor}|{f0}";
        if (schluessel == _anordnenSchluessel)
        {
            return;
        }
        _anordnenSchluessel = schluessel;
        var namen = new Dictionary<Knopf, string>
        {
            [Knopf.Springen] = SpielProbeTexte.KnopfSpringen,
            [Knopf.Knien] = SpielProbeTexte.KnopfHinknien,
            [Knopf.Liegen] = SpielProbeTexte.KnopfHinlegen,
            [Knopf.Handlung] = SpielProbeTexte.KnopfHandlung,
            [Knopf.Ich] = SpielProbeTexte.IchSichtKnopf,
            [Knopf.Telefon] = SpielProbeTexte.KnopfTelefon,
            [Knopf.StickLinks] = SpielProbeTexte.StickGehen,
            [Knopf.StickRechts] = SpielProbeTexte.StickDrehen,
        };
        // Knoepfe; der gewaehlte (gezogene, rote) liegt obenauf, ueber allen anderen Knoepfen, Leiste und Hinweis (A10)
        var oben = AnordnenOben;
        foreach (var (k, knopf) in _anordnenKnoepfe)
        {
            if (!s.Lagen.TryGetValue(k, out var p))
            {
                knopf.IsVisible = false;
                continue;
            }
            knopf.IsVisible = true;
            var opa = s.Aus.Contains(k) ? 0.35 : 1.0;
            if (Math.Abs(knopf.Opacity - opa) > 1e-9)
            {
                knopf.Opacity = opa;
            }
            var z = k == oben ? 20 : 0;
            if (knopf.ZIndex != z)
            {
                knopf.ZIndex = z;
            }
            var d = KnopfAnordnung.Durchmesser(k, b, p.Prozent);
            var scheibe = k is Knopf.Springen or Knopf.Knien or Knopf.Liegen;
            knopf.Setzen(d, knopf.Symbol, false, string.Format(CultureInfo.InvariantCulture, SpielProbeTexte.AnordnenVerschieben, namen[k]),
                scheibe, KnopfAnordnung.Treffer(d));
            var t = knopf.Width;
            Canvas.SetLeft(knopf, f0.X + p.X - (t / 2));
            Canvas.SetTop(knopf, f0.Y + p.Y - (t / 2));
            knopf.Arrange(new Rect(Canvas.GetLeft(knopf), Canvas.GetTop(knopf), t, t));
        }
        // Leiste oben (statt der Kopfzeile)
        _anordnenSetzen = true;
        try
        {
            var gewaehlt = s.Gewaehlt is { } gw ? namen[gw] : null;
            _anordnenTitel!.IsVisible = b.Breite >= 1000;
            _anordnenName!.Text = gewaehlt is null ? SpielProbeTexte.AnordnenTippen : gewaehlt + ":";
            _anordnenName.Farbe(TextBlock.ForegroundProperty, gewaehlt is null ? "Pinsel.muted" : "Pinsel.accent");
            _anordnenRegler!.Width = b.Breite >= 1000 ? 200 : 120;
            _anordnenRegler.IsEnabled = gewaehlt is not null;
            _anordnenRegler.Value = s.Gewaehlt is { } gk ? s.Lagen[gk].Prozent : KnopfAnordnung.GroesseVorgabe;
            Avalonia.Automation.AutomationProperties.SetName(_anordnenRegler,
                string.Format(CultureInfo.InvariantCulture, SpielProbeTexte.AnordnenGroesse, gewaehlt ?? "").TrimEnd());
            _anordnenProzent!.Text = s.Gewaehlt is { } gp ? KnopfAnordnung.ProzentText(s.Lagen[gp].Prozent) : "–";
            _anordnenRaster!.IsChecked = KnopfAnordnung.RasterAn;
            _anordnenPfeile!.IsVisible = gewaehlt is not null;
            _anordnenAusblenden!.IsVisible = gewaehlt is not null;
            if (s.Gewaehlt is { } ga && _anordnenAusblenden.Content is TextBlock at)
            {
                at.Text = s.Aus.Contains(ga) ? SpielProbeTexte.AnordnenEinblenden : SpielProbeTexte.AnordnenAusblenden;
            }
            _anordnenAlleEin!.IsVisible = s.Aus.Count > 0;
            if (gewaehlt is not null)
            {
                var namenPfeile = new[] { SpielProbeTexte.AnordnenLinks, SpielProbeTexte.AnordnenRechts, SpielProbeTexte.AnordnenOben, SpielProbeTexte.AnordnenUnten };
                for (var i = 0; i < _anordnenPfeile.Children.Count; i++)
                {
                    Avalonia.Automation.AutomationProperties.SetName(_anordnenPfeile.Children[i], string.Format(CultureInfo.InvariantCulture, namenPfeile[i], gewaehlt));
                }
            }
        }
        finally
        {
            _anordnenSetzen = false;
        }
        var breite = Math.Max(0, Bounds.Width - sicher.L - sicher.R - 16);
        // Welle A 1.23.0: bleibt links neben Standard/Abbrechen/Fertig zu wenig Platz (Handy hoch; „Alle einblenden“ wuerde mitten
        // im Wort getrennt), stehen diese drei Knoepfe oben in eigener Zeile (nur bei einer Aenderung setzen)
        if (_anordnenRechts is { } rechtsTeil)
        {
            rechtsTeil.Measure(new Size(breite, double.PositiveInfinity));
            var dock = breite - 24 - rechtsTeil.DesiredSize.Width < 220 ? Dock.Top : Dock.Right;
            if (DockPanel.GetDock(rechtsTeil) != dock)
            {
                DockPanel.SetDock(rechtsTeil, dock);
            }
        }
        _anordnenLeiste.Width = breite;
        _anordnenLeiste.Measure(new Size(breite, double.PositiveInfinity));
        var leisteHoehe = Math.Max(_anordnenLeiste.DesiredSize.Height, _anordnenLeiste.Bounds.Height);
        Canvas.SetLeft(_anordnenLeiste, sicher.L + 8);
        Canvas.SetTop(_anordnenLeiste, sicher.O + 8);
        _anordnenLeiste.Arrange(new Rect(sicher.L + 8, sicher.O + 8, breite, leisteHoehe));
        // Hinweis
        _anordnenHinweisText!.Text = s.SpeichernFehlgeschlagen ? ProjektTexte.SpeichernFehlgeschlagen
            : s.Fehler != KnopfAnordnung.Fehler.Keiner ? FehlerText(s.Fehler) + (s.Finger is not null ? SpielProbeTexte.AnordnenZurueck : "")
            : s.Rot is not null && s.RotFehler != KnopfAnordnung.Fehler.Keiner ? FehlerText(s.RotFehler)
            : s.Gewaehlt is { } ag && s.Aus.Contains(ag) ? string.Format(CultureInfo.InvariantCulture, SpielProbeTexte.AusgeblendetHinweis, namen[ag], AusFolge(ag))
            : KnopfAnordnung.RasterAn ? SpielProbeTexte.AnordnenHinweisRaster : SpielProbeTexte.AnordnenHinweis;
        // das Canvas misst seine Kinder ohne Grenze: die Breite darum ueber MaxWidth begrenzen (sonst ragt ein langer Hinweis
        // am Handy hoch ueber den Rand; nur bei Aenderung setzen, damit das Layout zur Ruhe kommt)
        var hinweisMax = Math.Max(0, Math.Min(560, Bounds.Width - 32));
        // (die Breite setzt unten die Suche nach einer freien Stelle; die Gegenprobe nimmt immer die volle Breite)
        var hs = default(Size);
        var sticks = new List<(double X, double Y, double R)>();
        foreach (var seite in new[] { Sticks.Seite.Links, Sticks.Seite.Rechts })
        {
            if (!KnopfAnordnung.StickSichtbar(seite == Sticks.Seite.Links ? Knopf.StickLinks : Knopf.StickRechts, s.Aus)
                && !s.Lagen.ContainsKey(seite == Sticks.Seite.Links ? Knopf.StickLinks : Knopf.StickRechts)
                && KnopfAnordnung.StickStelle(s.Lagen, b, seite) is { } m)
            {
                sticks.Add(m);
            }
        }
        // Welle A 1.23.0 (Weisung P12-476 Z1): „ausgeblendet“ steht innen im Knopf bzw. im Ring, der Name des Sticks auch
        var texte = new List<(Knopf Knopf, AnordnenBild.Text Text)>();
        foreach (var (k, p) in s.Lagen)
        {
            var d = KnopfAnordnung.Durchmesser(k, b, p.Prozent);
            var aus = s.Aus.Contains(k);
            if (KnopfAnordnung.IstStick(k))
            {
                var name = k == Knopf.StickLinks ? SpielProbeTexte.StickKurzGehen : SpielProbeTexte.StickKurzDrehen;
                string[] varianten = aus
                    ? [name + "\n" + SpielProbeTexte.AusgeblendetKurz, name + "\n" + SpielProbeTexte.AusgeblendetGetrennt]
                    : [name];
                texte.Add((k, AusTextAltFuerTests && aus
                    ? AnordnenBild.TextUnter(varianten[0], p.X, p.Y + (d * 0.225) + 4)
                    : AnordnenBild.TextImKreis(varianten, p.X, p.Y, d / 2, [p.Y + (d * 0.225) + 4, p.Y])));
            }
            else if (aus)
            {
                texte.Add((k, AusTextAltFuerTests
                    ? AnordnenBild.TextUnter(SpielProbeTexte.AusgeblendetKurz, p.X, p.Y + (d / 2) + 12)
                    : AnordnenBild.TextImKreis([SpielProbeTexte.AusgeblendetKurz, SpielProbeTexte.AusgeblendetGetrennt], p.X, p.Y, KnopfAnordnung.Treffer(d) / 2, [p.Y])));
            }
        }
        _anordnenTexte = [.. texte.Select(t => (t.Knopf, t.Text.Rahmen.Translate(new Vector(f0.X, f0.Y))))];
        _anordnenTexteRoh = [.. texte.Select(t => t.Text)];
        // Welle A 1.23.0 (Weisung P12-476 Z2): der Hinweis liegt nie ueber einem Knopf oder Stick (Ring mit Rand), nie ueber dem
        // Text „Platz fuer den Stick“ (Weisung P12-378) und nie ueber der Leiste: naechste freie Stelle zur Wunschstelle
        _anordnenStickTexte = [.. sticks.Select(m => AnordnenBild.StickText(f0, m.X, m.Y).Inflate(4))];
        var hindernisse = new List<Rect>(_anordnenStickTexte);
        foreach (var (k, p) in s.Lagen)
        {
            var rand = (KnopfAnordnung.Treffer(KnopfAnordnung.Durchmesser(k, b, p.Prozent)) / 2) + 9;
            hindernisse.Add(new Rect(f0.X + p.X - rand, f0.Y + p.Y - rand, 2 * rand, 2 * rand));
        }
        hindernisse.AddRange(_anordnenTexte.Select(t => t.Rahmen.Inflate(2)));
        var hyOben = sicher.O + 8 + leisteHoehe + 8;
        double Wunsch(Size groesse) => Math.Max(hyOben, (Bounds.Height * (s.Fehler != KnopfAnordnung.Fehler.Keiner ? 0.42 : 0.36)) - (groesse.Height / 2));
        double hx;
        double hy;
        if (HinweisAltFuerTests)
        {
            if (Math.Abs(_anordnenHinweis!.MaxWidth - hinweisMax) > 1e-9)
            {
                _anordnenHinweis.MaxWidth = hinweisMax;
            }
            _anordnenHinweis.Measure(new Size(hinweisMax, double.PositiveInfinity));
            hs = _anordnenHinweis.DesiredSize;
            hx = (Bounds.Width - hs.Width) / 2;
            // Gegenprobe: wie bis A 1.22.1 (nur die Texte „Platz fuer den Stick“ werden gemieden, nur senkrecht)
            hy = KnopfAnordnung.HinweisOben(Wunsch(hs), hyOben, Bounds.Height - sicher.U - 4, hx, hs.Width, hs.Height,
                [.. _anordnenStickTexte.Select(t => (t.X, t.Y, t.Width, t.Height))]);
        }
        else
        {
            // passt er in voller Breite nirgends daneben (grosse Schrift, Handy quer), wird er schmaler und dafuer hoeher. Die Breite
            // wird geschaetzt (Textlayout wie der Hinweis) und MaxWidth je Durchgang nur einmal gesetzt (Lehre A 1.9.0: zwei Breiten
            // nacheinander hielten das Layout endlos in Bewegung)
            IReadOnlyList<(double X, double Y, double W, double H)> frei = [.. hindernisse.Select(t => (t.X, t.Y, t.Width, t.Height))];
            var tb = _anordnenHinweisText!;
            Size Schaetzen(double w)
            {
                using var tl = new TextLayout(tb.Text ?? "", new Typeface(tb.FontFamily, tb.FontStyle, tb.FontWeight), tb.FontSize, null,
                    TextAlignment.Center, TextWrapping.Wrap, maxWidth: Math.Max(1, w - 28));
                return new Size(Math.Min(w, Math.Ceiling(tl.Width) + 28), Math.Ceiling(tl.Height) + 12);
            }
            var hinweisBreite = hinweisMax;
            foreach (var anteil in new[] { 1.0, 0.8, 0.65, 0.5, 0.4 })
            {
                var w = Math.Max(Math.Min(200, hinweisMax), hinweisMax * anteil);
                var g = Schaetzen(w);
                var (x, y) = KnopfAnordnung.HinweisStelle((Bounds.Width - g.Width) / 2, Wunsch(g), sicher.L + 8, hyOben, Bounds.Width - sicher.R - 8,
                    Bounds.Height - sicher.U - 4, g.Width, g.Height, frei);
                if (KnopfAnordnung.HinweisFrei(x, y, g.Width, g.Height, frei))
                {
                    hinweisBreite = w;
                    break;
                }
            }
            if (Math.Abs(_anordnenHinweis!.MaxWidth - hinweisBreite) > 1e-9)
            {
                _anordnenHinweis.MaxWidth = hinweisBreite;
            }
            // hat sich der Text geaendert, ist nur der Text ungueltig, der Rahmen noch nicht: ohne das gaebe Measure die alte Groesse
            // zurueck (der Hinweis stand dann mit der neuen Groesse an der Stelle fuer die alte, Fund Start-Test A 1.23.0)
            if (!_anordnenHinweisText!.IsMeasureValid)
            {
                _anordnenHinweis.InvalidateMeasure();
            }
            _anordnenHinweis.Measure(new Size(hinweisBreite, double.PositiveInfinity));
            hs = _anordnenHinweis.DesiredSize;
            (hx, hy) = KnopfAnordnung.HinweisStelle((Bounds.Width - hs.Width) / 2, Wunsch(hs), sicher.L + 8, hyOben, Bounds.Width - sicher.R - 8,
                Bounds.Height - sicher.U - 4, hs.Width, hs.Height, frei);
        }
        Canvas.SetLeft(_anordnenHinweis, hx);
        Canvas.SetTop(_anordnenHinweis, hy);
        _anordnenHinweis.Arrange(new Rect(hx, hy, hs.Width, hs.Height));
        _anordnenHinweisStelle = new Rect(hx, hy, hs.Width, hs.Height);
        // Bild darunter: Abdunkeln, Raster, gesperrte Flaechen, Platz fuer die Sticks, Ringe, Hilfslinien
        var (hx0, hy0) = s.Finger is not null && s.Gewaehlt is { } hk && KnopfAnordnung.RasterAn ? KnopfAnordnung.Hilfslinien(s.Lagen, hk) : (null, null);
        var ringe = s.Lagen.Select(e => (e.Key, Ring: (e.Value.X, e.Value.Y, KnopfAnordnung.Durchmesser(e.Key, b, e.Value.Prozent),
            e.Key == s.Rot ? AnordnenBild.Ring.Rot : e.Key == s.Gewaehlt ? AnordnenBild.Ring.Gewaehlt : AnordnenBild.Ring.Normal))).ToList();
        var joy = s.Lagen.Where(e => KnopfAnordnung.IstStick(e.Key)).Select(e => (e.Value.X, e.Value.Y, KnopfAnordnung.Durchmesser(e.Key, b, e.Value.Prozent),
            s.Aus.Contains(e.Key))).ToList();
        _anordnenBild.Setzen(new AnordnenBild.Stand(f0, b, KnopfAnordnung.RasterAn,
            [.. ringe.Where(e => e.Key != oben).Select(e => e.Ring)], sticks, hx0, hy0) { Joysticks = joy });
        // die Texte liegen ueber den (blassen) Knoepfen, darum in der obersten Ebene
        _anordnenRingOben!.Setzen(new AnordnenBild.Stand(f0, b, false, [.. ringe.Where(e => e.Key == oben).Select(e => e.Ring)], [], null, null)
        {
            Texte = [.. texte.Select(t => t.Text)],
        });
    }

    /// <summary>Gegenprobe Z1 (nur Start-Test): „ausgeblendet“ wie im Entwurf unter dem Knopf bzw. unter dem Knopf des Sticks.</summary>
    internal bool AusTextAltFuerTests
    {
        get => _ausTextAlt;
        set
        {
            _ausTextAlt = value;
            _anordnenSchluessel = "";
            AnordnenLegen();
        }
    }

    private bool _ausTextAlt;

    /// <summary>Gegenprobe Z2 (nur Start-Test): der Hinweis meidet wie bis A 1.22.1 nur die Texte „Platz fuer den Stick“.</summary>
    internal bool HinweisAltFuerTests
    {
        get => _hinweisAlt;
        set
        {
            _hinweisAlt = value;
            _anordnenSchluessel = "";
            AnordnenLegen();
        }
    }

    private bool _hinweisAlt;

    private List<(Knopf Knopf, Rect Rahmen)> _anordnenTexte = [];

    private Rect _anordnenHinweisStelle;

    private IReadOnlyList<AnordnenBild.Text> _anordnenTexteRoh = [];

    /// <summary>Start-Test Z1 (Bildpunkte): die Texte im Anordnen, wie sie gezeichnet werden (Punkte der Spielflaeche).</summary>
    internal IReadOnlyList<AnordnenBild.Text> AnordnenTexteRohFuerTests => _anordnenTexteRoh;

    /// <summary>
    /// Start-Test Z1/Z2: Texte in den Knoepfen (Rahmen in Seitenpunkten), Ringe aller Knoepfe und Sticks (Mitte, Radius in
    /// Seitenpunkten, ausgeblendet ja/nein) und die Stelle des Hinweises.
    /// </summary>
    internal (IReadOnlyList<(Knopf Knopf, Rect Rahmen)> Texte, IReadOnlyList<(Knopf Knopf, Point Mitte, double Radius, bool Aus)> Ringe, Rect Hinweis)? AnordnenTexteFuerTests
    {
        get
        {
            if (_anordnen is not { } s || Flaeche.TranslatePoint(default, this) is not { } f0)
            {
                return null;
            }
            var b = s.Bereich;
            return (_anordnenTexte, [.. s.Lagen.Select(e => (e.Key, new Point(f0.X + e.Value.X, f0.Y + e.Value.Y),
                KnopfAnordnung.Durchmesser(e.Key, b, e.Value.Prozent) / 2, s.Aus.Contains(e.Key)))], _anordnenHinweisStelle);
        }
    }

    /// <summary>Start-Test: ist „Alle einblenden“ zu sehen?</summary>
    internal bool AnordnenAlleEinblendenSichtbar => _anordnenAlleEin is { IsVisible: true };

    /// <summary>Knopf, der obenauf liegt (A10): der rote, sonst der gewaehlte (auch beim Ziehen); null = keiner.</summary>
    internal Knopf? AnordnenOben => _anordnen is { } s ? s.Rot ?? s.Gewaehlt : null;

    /// <summary>Start-Test: Ebene des Bearbeiten-Modus (fuer ein Bild ohne das Spiel darunter) und die Flaechen der Texte „Platz fuer den Stick“.</summary>
    internal (Control? Ebene, IReadOnlyList<Rect> StickTexte) AnordnenEbeneFuerTests => (_anordnenEbene, _anordnenStickTexte);

    private static string FehlerText(KnopfAnordnung.Fehler f) => f switch
    {
        KnopfAnordnung.Fehler.Aussen => SpielProbeTexte.AnordnenAussen,
        KnopfAnordnung.Fehler.Leiste => SpielProbeTexte.AnordnenLeiste,
        KnopfAnordnung.Fehler.Ueberlappt => SpielProbeTexte.AnordnenUeberlappt,
        KnopfAnordnung.Fehler.StickPlatz => SpielProbeTexte.AnordnenStickPlatz,
        _ => "",
    };

    /// <summary>Gezeichnete Teile des Bearbeiten-Modus (nur Anzeige, nicht antippbar).</summary>
    internal sealed class AnordnenBild : Control
    {
        public enum Ring { Normal, Gewaehlt, Rot }

        public sealed record Stand(Point F0, Sticks.Bereich B, bool Raster, List<(double X, double Y, double D, Ring Ring)> Knoepfe,
            List<(double X, double Y, double R)> Sticks, double? LinieX, double? LinieY)
        {
            public List<(double X, double Y, double D, bool Aus)> Joysticks { get; init; } = [];

            /// <summary>Texte in den Knoepfen und Sticks (Name, „ausgeblendet“), Punkte der Spielflaeche.</summary>
            public List<Text> Texte { get; init; } = [];
        }

        /// <summary>Ein Text auf einer dunklen Pille: Inhalt, Schriftgroesse und Rahmen der Pille (Punkte der Spielflaeche).</summary>
        public readonly record struct Text(string Inhalt, double Groesse, Rect Rahmen);

        private static FormattedText Format(string inhalt, double groesse) => new(inhalt, CultureInfo.CurrentCulture, FlowDirection.LeftToRight,
            Design.SchriftVorladen.SystemOderFenster(), groesse, new SolidColorBrush(Color.FromArgb(235, 255, 255, 255))) { TextAlignment = TextAlignment.Center };

        private static Rect Pille(FormattedText ft, double x, double obenY) => new(x - (ft.Width / 2) - 2, obenY, ft.Width + 4, ft.Height);

        /// <summary>
        /// Text ganz in einen Kreis (Mitte x, y, Radius r) legen (Weisung P12-476 Z1): je Wunschmitte (senkrecht) und Schriftgroesse
        /// von 11 abwaerts bis 5 die erste Fassung, deren Pille mit allen vier Ecken im Kreis liegt; sonst die kleinste. Bei einem
        /// Knopf ist der Kreis seine Trefferflaeche (mindestens 40 Punkte, so gross wie der Knopf im Anordnen).
        /// </summary>
        public static Text TextImKreis(IReadOnlyList<string> varianten, double x, double y, double r, IReadOnlyList<double> mitten)
        {
            bool Innen(Rect q) => new[] { q.TopLeft, q.TopRight, q.BottomLeft, q.BottomRight }
                .All(e => ((e.X - x) * (e.X - x)) + ((e.Y - y) * (e.Y - y)) <= (r - 1) * (r - 1));
            for (var groesse = 11.0; groesse >= 5 - 1e-9; groesse -= 0.5)
            {
                foreach (var my in mitten)
                {
                    foreach (var v in varianten)
                    {
                        var ft = Format(v, groesse);
                        var q = Pille(ft, x, my - (ft.Height / 2));
                        if (Innen(q))
                        {
                            return new Text(v, groesse, q);
                        }
                    }
                }
            }
            var klein = Format(varianten[^1], 5);
            return new Text(varianten[^1], 5, Pille(klein, x, y - (klein.Height / 2)));
        }

        /// <summary>Gegenprobe Z1: Text wie im Entwurf mit der Oberkante bei <paramref name="obenY"/> (Groesse 11).</summary>
        public static Text TextUnter(string inhalt, double x, double obenY)
        {
            var ft = Format(inhalt, 11);
            return new Text(inhalt, 11, Pille(ft, x, obenY));
        }

        private Stand? _stand;

        /// <summary>Nur die Ringe zeichnen (ohne Abdunkeln, Raster und Flaechen): Ring des Knopfs obenauf.</summary>
        public bool NurRing { get; init; }

        /// <summary>Flaeche des Texts „Platz fuer den Stick“ um die Mitte (x, y) der Flaeche (Seitenkoordinaten).</summary>
        public static Rect StickText(Point f0, double x, double y)
        {
            var text = StickFormat();
            return new Rect(f0.X + x - (text.Width / 2), f0.Y + y - (text.Height / 2), text.Width, text.Height);
        }

        private static FormattedText StickFormat() => new(SpielProbeTexte.PlatzFuerStick, CultureInfo.CurrentCulture, FlowDirection.LeftToRight,
            Design.SchriftVorladen.SystemOderFenster(), 11, new SolidColorBrush(Color.FromArgb(220, 255, 255, 255))) { TextAlignment = TextAlignment.Center };

        public void Setzen(Stand stand)
        {
            _stand = stand;
            InvalidateVisual();
        }

        public override void Render(DrawingContext dc)
        {
            base.Render(dc);
            if (_stand is not { } s)
            {
                return;
            }
            var w = Bounds.Width;
            var h = Bounds.Height;
            if (!NurRing)
            {
                dc.FillRectangle(new SolidColorBrush(Color.FromArgb(95, 0, 0, 0)), new Rect(0, 0, w, h));
            }
            using (dc.PushTransform(Matrix.CreateTranslation(s.F0.X, s.F0.Y)))
            {
                var b = s.B;
                if (s.Raster)
                {
                    // alle 16 Punkte ein Punkt (eingerastet wird auf 8)
                    var punkt = new SolidColorBrush(Color.FromArgb(90, 255, 255, 255));
                    for (var x = 16.0; x < b.Breite; x += 16)
                    {
                        for (var y = (Math.Floor(b.Oben / 16) * 16) + 16; y < b.Hoehe; y += 16)
                        {
                            dc.FillRectangle(punkt, new Rect(x - 0.75, y - 0.75, 1.5, 1.5));
                        }
                    }
                }
                var leiste = KnopfAnordnung.Leiste(b);
                if (!NurRing)
                {
                    Schraffur(dc, new Rect(0, 0, b.Breite, b.Oben + KnopfAnordnung.RandBild));
                }
                if (!NurRing && leiste.X2 > leiste.X1)
                {
                    Schraffur(dc, new Rect(leiste.X1, leiste.Y1, leiste.X2 - leiste.X1, leiste.Y2 - leiste.Y1));
                }
                var hell = new SolidColorBrush(Color.FromArgb(170, 255, 255, 255));
                var gestrichelt = new Pen(hell, 2, new DashStyle([4, 4], 0));
                foreach (var (x, y, r) in s.Sticks)
                {
                    dc.DrawEllipse(null, gestrichelt, new Point(x, y), r, r);
                    var text = StickFormat();
                    dc.DrawText(text, new Point(x - (text.Width / 2) + (text.WidthIncludingTrailingWhitespace / 2), y - (text.Height / 2)));
                }
                // Welle A 1.23.0: feste Sticks wie im Spiel (Ring und Knopf), ausgeblendet blass
                if (!NurRing)
                {
                    SticksZeichnen(dc, s.Joysticks);
                }
                var linie = new Pen(new SolidColorBrush(Color.FromRgb(120, 230, 245)), 3, new DashStyle([2.5, 2.5], 0));
                if (s.LinieX is { } lx)
                {
                    dc.DrawLine(linie, new Point(lx, b.Oben), new Point(lx, b.Hoehe));
                }
                if (s.LinieY is { } ly)
                {
                    dc.DrawLine(linie, new Point(0, ly), new Point(b.Breite, ly));
                }
                var app = Application.Current;
                var akzent = app?.TryFindResource("Pinsel.accent", out var a) == true && a is ISolidColorBrush ab ? ab.Color : Colors.DeepSkyBlue;
                var rot = app?.TryFindResource("Pinsel.red", out var rr) == true && rr is ISolidColorBrush rb ? rb.Color : Colors.Red;
                foreach (var (x, y, d, ring) in s.Knoepfe)
                {
                    var r = d / 2;
                    var m = new Point(x, y);
                    switch (ring)
                    {
                        case Ring.Rot:
                            // gleiche Breite und Deckkraft wie der Ring „gewaehlt“ (A10), aussen derselbe weisse Ring
                            dc.DrawEllipse(null, new Pen(new SolidColorBrush(rot), 4), m, r + 5, r + 5);
                            dc.DrawEllipse(null, new Pen(new SolidColorBrush(Color.FromArgb(230, 255, 255, 255)), 2), m, r + 9, r + 9);
                            break;
                        case Ring.Gewaehlt:
                            dc.DrawEllipse(null, new Pen(new SolidColorBrush(akzent), 4), m, r + 5, r + 5);
                            dc.DrawEllipse(null, new Pen(new SolidColorBrush(Color.FromArgb(230, 255, 255, 255)), 2), m, r + 9, r + 9);
                            if (d < KnopfAnordnung.TrefferMin)
                            {
                                // Trefferflaeche bleibt mindestens 40 Punkte (Frage 1a, Abnahmebild N1)
                                var gelb = new Pen(new SolidColorBrush(Color.FromRgb(255, 220, 120)), 2, new DashStyle([3, 3], 0));
                                dc.DrawEllipse(null, gelb, m, (KnopfAnordnung.TrefferMin / 2) + 10, (KnopfAnordnung.TrefferMin / 2) + 10);
                            }
                            break;
                        default:
                            dc.DrawEllipse(null, new Pen(new SolidColorBrush(Color.FromArgb(235, 255, 255, 255)), 2, new DashStyle([3, 3], 0)), m, r + 5, r + 5);
                            break;
                    }
                }
                TexteZeichnen(dc, s.Texte);
            }
        }

        private static void SticksZeichnen(DrawingContext dc, List<(double X, double Y, double D, bool Aus)> joy)
        {
            var app = Application.Current;
            Color Farbe(string n, Color ersatz) => app?.TryFindResource(n, app.ActualThemeVariant, out var v) == true && v is ISolidColorBrush b ? b.Color : ersatz;
            var text = Farbe("Pinsel.text", Colors.White);
            var karte = Farbe("Pinsel.card", Colors.Black);
            var akzent = Farbe("Pinsel.accent", Colors.DeepSkyBlue);
            foreach (var (x, y, d, istAus) in joy)
            {
                var r = d / 2;
                var m = new Point(x, y);
                using (dc.PushOpacity(istAus ? 0.35 : 0.75))
                {
                    dc.DrawEllipse(new SolidColorBrush(karte), new Pen(new SolidColorBrush(text), 3), m, r, r);
                    dc.DrawEllipse(new SolidColorBrush(akzent), new Pen(new SolidColorBrush(text), 2), m, r * 0.45, r * 0.45);
                }
            }
        }

        /// <summary>
        /// Texte auf ihren Pillen zeichnen. Der Text wird in der Breite der Pille mittig gesetzt (MaxTextWidth); ohne feste Breite
        /// stand er um die halbe Breite nach rechts verschoben und ragte aus Knopf und Bild (Fund Bilder A 1.23.0, Start-Test „Z1
        /// Bildpunkte“). <paramref name="alt"/> = Gegenprobe mit der alten Stelle.
        /// </summary>
        internal static void TexteZeichnen(DrawingContext dc, IEnumerable<Text> texte, bool alt = false)
        {
            foreach (var t in texte)
            {
                var ft = Format(t.Inhalt, t.Groesse);
                dc.DrawRectangle(new SolidColorBrush(Color.FromArgb(190, 20, 28, 36)), null, t.Rahmen, 4, 4);
                if (alt)
                {
                    dc.DrawText(ft, new Point(t.Rahmen.Center.X - (ft.Width / 2) + (ft.WidthIncludingTrailingWhitespace / 2), t.Rahmen.Y));
                    continue;
                }
                ft.MaxTextWidth = t.Rahmen.Width - 3;
                dc.DrawText(ft, new Point(t.Rahmen.X + 1.5, t.Rahmen.Y));
            }
        }

        private static void Schraffur(DrawingContext dc, Rect r)
        {
            if (r.Width <= 0 || r.Height <= 0)
            {
                return;
            }
            dc.FillRectangle(new SolidColorBrush(Color.FromArgb(40, 255, 255, 255)), r);
            var stift = new Pen(new SolidColorBrush(Color.FromArgb(70, 255, 255, 255)), 2);
            using (dc.PushClip(r))
            {
                for (var x = r.X - r.Height; x < r.Right; x += 14)
                {
                    dc.DrawLine(stift, new Point(x, r.Bottom), new Point(x + r.Height, r.Y));
                }
            }
        }
    }
}
