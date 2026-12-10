using System.Numerics;
using Lernplattform.Core.Texte;

namespace Lernplattform.Core.Spiel.Probe;

/// <summary>
/// Welle A 1.22.0 (V2 „Zug sichtbar“, Weisung P12-463, Entwurf P12-293 mit Nicos Bild-OK; Antworten 2a etwa 10 s, 3a Kamera bleibt
/// beim Spieler, 5b kein Ueberspringen): nach „Zug nach …“ laeuft eine kurze Szene. Die Figur geht auf den Bahnsteig, der Zug faehrt
/// ein (<see cref="Zugbahn.EinfahrtSekunden"/>) und haelt am Bahnsteig wie bisher, die Figur steigt an der Tuer des mittleren Wagens
/// ein (<see cref="Zugbahn.EinsteigenSekunden"/>), das Bild wird dunkel (<see cref="Zugbahn.AbblendenSekunden"/>, „Fahrt nach …“,
/// Dauer, Balken). Dann schreibt die Sitzung wie bisher genau ein Ereignis <see cref="Ereignisse.ZugGefahren"/>
/// (<see cref="ZugFahren"/>) und zeigt die Zielstadt; dort blendet sie auf (<see cref="ZugAnkunft"/>, „Ankunft in …“), die Figur
/// steht am Bahnsteig, der Zug faehrt weiter (<see cref="Zugbahn.AusfahrtSekunden"/>, danach bis er weg ist). Waehrend der Szene
/// geht kein Schritt (Gehen, Tippen, Ortsliste und Knoepfe; E1 in Meldung P12-294). Alles ausser dem einen Ereignis ist nur
/// Darstellung: kein weiteres Ereignis, keine Spielzeit, die Fingerabdruecke bleiben.
/// </summary>
public sealed partial class StadtSpiel
{
    /// <summary>Welle A 1.22.0: Schritt der Szene am Bahnhof.</summary>
    public enum Zugschritte
    {
        /// <summary>Keine Szene.</summary>
        Keiner,

        /// <summary>Ein durchfahrender Zug verlaesst zuegig das Bild (Nico 3a), danach beginnt die Einfahrt.</summary>
        Raeumen,

        /// <summary>Der Zug faehrt ein, die Figur geht auf den Bahnsteig.</summary>
        Einfahrt,

        /// <summary>Der Zug haelt, die Figur geht zur Tuer und steigt ein.</summary>
        Einsteigen,

        /// <summary>Das Bild wird dunkel; ganz dunkel wechselt die Sitzung die Stadt (<see cref="ZugUmsteigen"/>).</summary>
        Abblenden,

        /// <summary>In der Zielstadt: das Bild wird hell, der Zug steht am Bahnsteig.</summary>
        Aufblenden,

        /// <summary>Der Zug faehrt aus, die Figur steht am Bahnsteig.</summary>
        Ausfahrt,
    }

    /// <summary>Nach so vielen Sekunden des Einsteigens ist die Figur im Zug (danach wird sie nicht mehr gezeichnet).</summary>
    public const double ImZugNach = 1.0;

    /// <summary>So viel Zeit der Szene vergeht hoechstens je Bild.</summary>
    public const double ZugHoechstensJeBild = 0.1;

    /// <summary>Schritt der Szene (<see cref="Zugschritte.Keiner"/> = keine).</summary>
    public Zugschritte Zugschritt { get; private set; }

    /// <summary>Sekunden im jetzigen Schritt.</summary>
    public double ZugschrittZeit { get; private set; }

    /// <summary>Laeuft die Szene (dann geht kein Schritt)?</summary>
    public bool ZugszeneAktiv => Zugschritt != Zugschritte.Keiner;

    /// <summary>Die Figur sitzt im Zug (sie wird nicht gezeichnet).</summary>
    public bool FigurImZug { get; private set; }

    /// <summary>Ziel der Fahrt (Kennung wie im Knopf, Name), solange die Szene laeuft.</summary>
    public (string Kennung, string Name)? ZugZiel { get; private set; }

    /// <summary>Ganz dunkel: die Sitzung soll jetzt fahren und die Zielstadt zeigen (einmal je Szene).</summary>
    public event Action? ZugUmsteigen;

    private float? _zugVorne;
    private double? _zugNachlauf;
    private IReadOnlyList<(double X, double Y)> _zugWeg = [];
    private bool _zugUmgestiegen;
    private long _zugMinuten;
    private float _raeumStart;
    private double _durchUhr;
    private double _durchZeit;
    private Durch _durch;

    private enum Durch
    {
        Keine,
        Einfahrt,
        Halt,
        Durchzug,
    }

    /// <summary>
    /// Welle A 1.59.0 (Nico P12-736 "jede volle Spielstunde ein Zug"): statt der Durchfahrt nach echter Zeit faehrt ein Zug ohne Halt
    /// (<see cref="Zugbahn.Durchzug"/>), sobald die Spieluhr eine volle Stunde ueberschreitet (am Kopfbahnhof die Durchfahrt mit Halt).
    /// Auch ohne Fahrplan. Vorgabe aus (das Spiel der App bleibt unveraendert); das Godot-Spiel schaltet ihn an. Nur Darstellung:
    /// kein Ereignis, keine Spielzeit.
    /// </summary>
    public bool Stundenzug { get; set; }

    /// <summary>So oft (Sekunden echter Zeit) schaut der Stundenzug auf die Spieluhr.</summary>
    public const double StundenzugPruefen = 0.5;

    private double _stundePruefen;
    private long? _stunde;
    private long _stundeTag;
    private bool _stundeErzwingen;

    /// <summary>Nur Tests und Start-Test: der Stundenzug faehrt mit dem naechsten Bild los.</summary>
    public void StundenzugJetzt() => _stundeErzwingen = true;

    /// <summary>Faehrt gerade ein Zug ohne Fahrgast durch (Einfahrt, Halt oder Weiterfahrt, Weisung P12-466)?</summary>
    public bool DurchfahrtAktiv => !ZugszeneAktiv && (_durch != Durch.Keine || _zugNachlauf is not null);

    /// <summary>Sekunden echter Zeit seit dem letzten Zug (naechste Durchfahrt bei <see cref="Zugbahn.DurchfahrtAbstand"/>).</summary>
    public double DurchfahrtUhr => _durchUhr;

    /// <summary>Nur Tests und Start-Test: die naechste Durchfahrt beginnt mit dem naechsten Bild.</summary>
    public void DurchfahrtJetzt() => _durchUhr = Zugbahn.DurchfahrtAbstand;

    /// <summary>
    /// Wo die Front des Zugs steht (Weg auf <see cref="StadtSzene.Zug"/>), null = kein Zug zu sehen. Im Spiel (mit Fahrplan) nur
    /// waehrend der Szene und solange er danach ausfaehrt (Nico 1c: der Bahnsteig ist sonst leer, die Durchfahrt kommt mit ihrer
    /// eigenen Weisung); im Werkzeug und in Tests (ohne Fahrplan) steht er wie bisher am Bahnsteig.
    /// </summary>
    public float? ZugVorne => Szene.Zug is not { } bahn || ImInnenraum ? null : _zugVorne ?? (Fahrplan is null && !Stundenzug ? bahn.HaltVorne : null);

    /// <summary>Bewegt sich gerade etwas am Zug (dann braucht die Darstellung jedes Bild)?</summary>
    public bool ZugBewegt => ZugszeneAktiv || _zugNachlauf is not null || _durch != Durch.Keine;

    /// <summary>
    /// Ab- oder Aufblenden fuer die Oberflaeche: Deckung 0 bis 1 (schwarz), die zwei Zeilen in der Mitte und der Balken 0 bis 1;
    /// null = nichts zu zeigen.
    /// </summary>
    public (double Deckung, string Oben, string Unten, double Balken)? ZugBlende => Zugschritt switch
    {
        Zugschritte.Abblenden when ZugZiel is { } z => (Math.Clamp(ZugschrittZeit / Zugbahn.AbblendenSekunden, 0, 1),
            ZugTexte.Format(ZugTexte.FahrtNach, z.Name), ZugTexte.Dauer(_zugMinuten), 0.5 * Math.Clamp(ZugschrittZeit / Zugbahn.AbblendenSekunden, 0, 1)),
        Zugschritte.Aufblenden when ZugZiel is { } z => (1 - Math.Clamp(ZugschrittZeit / Zugbahn.AufblendenSekunden, 0, 1),
            ZugTexte.Format(ZugTexte.AnkunftIn, z.Name), "", 1.0),
        _ => null,
    };

    /// <summary>
    /// „Zug nach …“ am Bahnhof: die Szene beginnen (noch kein Ereignis). Geht es nicht (nicht am Bahnhof, kein Zug in dieser
    /// Stadt), steht der Grund in der Zeile bzw. kommt <see cref="StadtGrund.Unbekannt"/> zurueck (die Sitzung faehrt dann wie
    /// bisher sofort).
    /// </summary>
    public StadtGrund ZugszeneBeginnen(string kennung, string name)
    {
        FreiHalt();
        if (!AmBahnhof)
        {
            Zeile = ZugTexte.NichtAmBahnhof;
            Geaendert?.Invoke();
            return StadtGrund.NichtAmBahnhof;
        }
        if (Szene.Zug is not { } bahn || ZugszeneAktiv)
        {
            return StadtGrund.Unbekannt;
        }
        Aufstehen();
        ZugZiel = (kennung, name);
        _zugMinuten = Stadt.ZugMinutenUm(Jetzt.Uhr);
        _zugUmgestiegen = false;
        FigurImZug = false;
        Zugschritt = Zugschritte.Einfahrt;
        ZugschrittZeit = 0;
        // faehrt gerade ein Zug durch oder haelt, verlaesst er erst zuegig das Bild (Nico 3a), dann beginnt die Einfahrt
        if (_zugVorne is { } durch && (_durch != Durch.Keine || _zugNachlauf is not null))
        {
            Zugschritt = Zugschritte.Raeumen;
            _raeumStart = durch;
        }
        else
        {
            _zugVorne = bahn.Einfahrt(0);
        }
        _zugNachlauf = null;
        _durch = Durch.Keine;
        _durchUhr = 0;
        // die Figur geht auf dem Laufraster auf den Bahnsteig (ohne Weg geradeaus); nur Darstellung, kein Ereignis
        var ziel = bahn.Warteplatz;
        var weg = Szene.LaufWeg((FigurX, FigurZ), (ziel.X, ziel.Y));
        _zugWeg = [.. weg, (ziel.X, ziel.Y)];
        Zeile = ZugTexte.Format(ZugTexte.FaehrtEin, name);
        Knoepfe = [];
        Geaendert?.Invoke();
        return StadtGrund.Ok;
    }

    /// <summary>
    /// In der Zielstadt (neu gebaut nach dem Ereignis): aufblenden, die Figur steht am Bahnsteig, der Zug haelt dort und faehrt
    /// danach weiter. Ohne Zug in der Zielstadt nur das Aufblenden (die Figur steht vor dem Bahnhof wie bisher).
    /// </summary>
    public void ZugAnkunft(string kennung, string name, long minuten)
    {
        ZugZiel = (kennung, name);
        _zugMinuten = minuten;
        _zugUmgestiegen = true;
        FigurImZug = false;
        _durch = Durch.Keine;
        _durchUhr = 0;
        Zugschritt = Zugschritte.Aufblenden;
        ZugschrittZeit = 0;
        _zugNachlauf = null;
        if (Szene.Zug is { } bahn)
        {
            _zugVorne = bahn.HaltVorne;
            var aus = bahn.Ausstieg;
            (FigurX, FigurZ) = (aus.X, aus.Y);
            FigurRichtung = MathF.Atan2(bahn.Richtung.X, bahn.Richtung.Y) * 180f / MathF.PI;
        }
        Zeile = ZugTexte.Format(ZugTexte.Angekommen, name);
        Knoepfe = [];
        Geaendert?.Invoke();
    }

    /// <summary>
    /// Ganz dunkel ging das Fahren nicht (z. B. ein anderer Vorgang lief): die Szene endet in dieser Stadt, die Figur steht am
    /// Bahnsteig, der Zug ist weg, der Grund steht in der Zeile (die Sitzung ruft das).
    /// </summary>
    public void ZugAbgebrochen(string? grund)
    {
        if (Szene.Zug is { } bahn)
        {
            var w = bahn.Warteplatz;
            (FigurX, FigurZ) = (w.X, w.Y);
        }
        Zugschritt = Zugschritte.Keiner;
        ZugschrittZeit = 0;
        ZugZiel = null;
        FigurImZug = false;
        _zugVorne = null;
        _zugNachlauf = null;
        _durch = Durch.Keine;
        _durchUhr = 0;
        _zugWeg = [];
        FahrplanNeu(grund);
    }

    /// <summary>
    /// Ein Bild der Szene weiter (die Oberflaeche ruft das je Bild mit der Zeit seit dem letzten); true = es bewegt sich etwas.
    /// Ganz dunkel meldet <see cref="ZugUmsteigen"/> einmal, dass die Sitzung fahren soll.
    /// </summary>
    public bool ZugTakt(double sekunden)
    {
        // hoechstens 0,1 s je Bild: nach einem langen Bild (Zielstadt hochgeladen) springt die Szene nicht
        var dt = Math.Clamp(sekunden, 0, ZugHoechstensJeBild);
        // die Uhr der Durchfahrt zaehlt echte Zeit (bei wenigen Bildern je Sekunde nicht langsamer), hoechstens 1 s je Bild
        var echt = Math.Clamp(sekunden, 0, 1);
        if (_zugNachlauf is { } nach && Szene.Zug is { } nb)
        {
            _zugNachlauf = nach + dt;
            _zugVorne = nb.Ausfahrt(_zugNachlauf.Value);
            if (_zugVorne is null)
            {
                _zugNachlauf = null;
            }
        }
        if (!ZugszeneAktiv)
        {
            return Durchfahrt(echt, dt) | (_zugNachlauf is not null);
        }
        var bahn = Szene.Zug;
        ZugschrittZeit += dt;
        switch (Zugschritt)
        {
            case Zugschritte.Raeumen:
                _zugVorne = bahn?.Raeumen(_raeumStart, ZugschrittZeit);
                if (_zugVorne is null)
                {
                    Zugschritt = Zugschritte.Einfahrt;
                    ZugschrittZeit = 0;
                    _zugVorne = bahn?.Einfahrt(0);
                }
                break;
            case Zugschritte.Einfahrt:
                _zugVorne = bahn?.Einfahrt(ZugschrittZeit);
                var da = ZugGehen(dt);
                if (ZugschrittZeit >= Zugbahn.EinfahrtSekunden && da)
                {
                    Zugschritt = Zugschritte.Einsteigen;
                    ZugschrittZeit = 0;
                    _zugVorne = bahn?.HaltVorne;
                    if (bahn is not null)
                    {
                        _zugWeg = [(bahn.Tuer.X, bahn.Tuer.Y)];
                    }
                    Zeile = ZugTexte.Format(ZugTexte.Einsteigen, ZugZiel?.Name);
                    Geaendert?.Invoke();
                }
                break;
            case Zugschritte.Einsteigen:
                var an = ZugGehen(dt);
                if (an && ZugschrittZeit >= ImZugNach && !FigurImZug)
                {
                    FigurImZug = true;
                    Geaendert?.Invoke();
                }
                if (ZugschrittZeit >= Zugbahn.EinsteigenSekunden && FigurImZug)
                {
                    Zugschritt = Zugschritte.Abblenden;
                    ZugschrittZeit = 0;
                    Zeile = "";
                    Geaendert?.Invoke();
                }
                break;
            case Zugschritte.Abblenden:
                if (ZugschrittZeit >= Zugbahn.AbblendenSekunden && !_zugUmgestiegen)
                {
                    _zugUmgestiegen = true;
                    // die Sitzung baut dann die Zielstadt: erst nach dem laufenden Bild (nie mitten darin), ohne Darstellung sofort
                    if (NachDemBild is { } nachher)
                    {
                        nachher(() => ZugUmsteigen?.Invoke());
                    }
                    else
                    {
                        ZugUmsteigen?.Invoke();
                    }
                }
                break;
            case Zugschritte.Aufblenden:
                if (ZugschrittZeit >= Zugbahn.AufblendenSekunden)
                {
                    Zugschritt = Zugschritte.Ausfahrt;
                    ZugschrittZeit = 0;
                }
                break;
            case Zugschritte.Ausfahrt:
                _zugVorne = bahn?.Ausfahrt(ZugschrittZeit);
                if (ZugschrittZeit >= Zugbahn.AusfahrtSekunden)
                {
                    // die Szene ist zu Ende, man darf gleich gehen; der Zug faehrt weiter, bis er weg ist
                    _zugNachlauf = _zugVorne is null ? null : ZugschrittZeit;
                    Zugschritt = Zugschritte.Keiner;
                    ZugschrittZeit = 0;
                    var name = ZugZiel?.Name ?? "";
                    ZugZiel = null;
                    FahrplanNeu(ZugTexte.Format(ZugTexte.Angekommen, name));
                }
                break;
        }
        return true;
    }

    /// <summary>
    /// Durchfahrt ohne Fahrgast (Weisung P12-466, Nico 1c 2a): nur im Spiel (mit Fahrplan), etwa alle
    /// <see cref="Zugbahn.DurchfahrtAbstand"/> Sekunden echter Zeit faehrt ein Zug ein wie in der Szene, haelt
    /// <see cref="Zugbahn.DurchfahrtHalt"/> Sekunden und faehrt weiter, bis er weg ist. Nur Darstellung: kein Ereignis, keine
    /// Spielzeit. true = es bewegt sich etwas.
    /// </summary>
    private bool Durchfahrt(double echt, double dt)
    {
        if ((Fahrplan is null && !Stundenzug) || Szene.Zug is not { } bahn)
        {
            return false;
        }
        switch (_durch)
        {
            case Durch.Durchzug:
                _durchZeit += dt;
                _zugVorne = bahn.Durchzug(_durchZeit);
                if (_zugVorne is null)
                {
                    _durch = Durch.Keine;
                }
                return true;
            case Durch.Einfahrt:
                _durchZeit += dt;
                _zugVorne = bahn.Einfahrt(_durchZeit);
                if (_durchZeit >= Zugbahn.EinfahrtSekunden)
                {
                    _durch = Durch.Halt;
                    _durchZeit = 0;
                    _zugVorne = bahn.HaltVorne;
                }
                return true;
            case Durch.Halt:
                _durchZeit += dt;
                if (_durchZeit >= Zugbahn.DurchfahrtHalt)
                {
                    _durch = Durch.Keine;
                    _zugNachlauf = 0;
                }
                return true;
            default:
                if (_zugNachlauf is not null)
                {
                    return false;
                }
                if (Stundenzug)
                {
                    return StundenzugStart(echt, bahn);
                }
                _durchUhr += echt;
                if (_durchUhr < Zugbahn.DurchfahrtAbstand)
                {
                    return false;
                }
                _durchUhr = 0;
                _durch = Durch.Einfahrt;
                _durchZeit = 0;
                _zugVorne = bahn.Einfahrt(0);
                return true;
        }
    }

    /// <summary>
    /// Welle A 1.59.0: alle <see cref="StundenzugPruefen"/> Sekunden die Spieluhr ansehen; hat sie seit dem letzten Blick eine volle
    /// Stunde ueberschritten (am selben Spieltag), faehrt der Stundenzug los. Der erste Blick und ein neuer Tag merken sich nur die Stunde.
    /// </summary>
    private bool StundenzugStart(double echt, Zugbahn bahn)
    {
        _stundePruefen += echt;
        if (_stundePruefen < StundenzugPruefen && !_stundeErzwingen)
        {
            return false;
        }
        _stundePruefen = 0;
        var jetzt = Jetzt;
        var stunde = jetzt.Uhr / 60;
        var los = _stundeErzwingen || (_stunde is { } vorher && _stundeTag == jetzt.Tag && stunde > vorher);
        _stundeErzwingen = false;
        _stunde = stunde;
        _stundeTag = jetzt.Tag;
        if (!los)
        {
            return false;
        }
        _durchZeit = 0;
        if (bahn.Durchzug(0) is { } vorne)
        {
            _durch = Durch.Durchzug;
            _zugVorne = vorne;
        }
        else
        {
            _durch = Durch.Einfahrt;
            _zugVorne = bahn.Einfahrt(0);
        }
        return true;
    }

    /// <summary>Die Figur geht ein Stueck auf ihrem Weg der Szene; true = angekommen.</summary>
    private bool ZugGehen(double sekunden)
    {
        var rest = sekunden * Tempo;
        while (_zugWeg.Count > 0)
        {
            var (zx, zz) = _zugWeg[0];
            var dx = zx - FigurX;
            var dz = zz - FigurZ;
            var weite = Math.Sqrt((dx * dx) + (dz * dz));
            if (weite > 1e-6)
            {
                FigurRichtung = (float)(Math.Atan2(dx, dz) * 180 / Math.PI);
            }
            if (weite <= rest)
            {
                (FigurX, FigurZ) = ((float)zx, (float)zz);
                Schrittweg += weite;
                rest -= weite;
                _zugWeg = [.. _zugWeg.Skip(1)];
                continue;
            }
            if (rest <= 0)
            {
                return false;
            }
            FigurX += (float)(dx / weite * rest);
            FigurZ += (float)(dz / weite * rest);
            Schrittweg += rest;
            return false;
        }
        return true;
    }

    /// <summary>Geht die Figur in der Szene gerade (Bild der Schrittbewegung)?</summary>
    public bool ZugFigurGeht => ZugszeneAktiv && _zugWeg.Count > 0;
}
