using System.Globalization;
using System.Text.Json.Nodes;
using Godot;
using Json = Lernplattform.Core.Pruefung.Json;
using Lernplattform.Core.Design;
using Lernplattform.Core.Pruefung;
using Lernplattform.Core.Pruefung.Echt;
using Lernplattform.Core.Texte;
using Lernplattform.Programm;
using Z = Lernplattform.GodotLernen.Seiten.Zeichnen;

namespace Lernplattform.GodotLernen.Seiten;

/// <summary>
/// U3 (GU 72): Pruefung im echten Format wie Views/EchtFormatTeil der App. Ablauf ohne Oberflaeche im Core (<see cref="EchtAblauf"/>,
/// <see cref="EchtBewertung"/>, <see cref="EchtAmStueck"/>); die Seite zeichnet in den Koerper von <see cref="KlausurTeil"/>: Lauf mit Uhr
/// ohne Pause, Reiter Ausgangssituation, Aufgaben und Zeitfrage, Umschalter Aufgabe/Anlagen, am breiten PC zwei Spalten, Bewertung
/// (gruen/rot vom Programm, Haekchen selbst) und Ergebnis "Nach Aufgaben", mit Zeichen-Baukaesten, Schreibtischtest, den Formen 2026 und
/// gezeichneten Anlagen (Ordner Zeichnen) wie die App.
/// </summary>
internal sealed partial class EchtFormatTeil
{
    private const string Ausgang = "ausgang";
    private const string Zeit = "zeit";

    /// <summary>Ab dieser Breite des Koerpers (mal Schriftfaktor) stehen Aufgabe und Anlagen nebeneinander.</summary>
    internal const float ZweiSpaltenAb = 1000;

    /// <summary>Schluessel der Antwort "Auf Papier gezeichnet" einer Zeichenaufgabe.</summary>
    internal const string Papier = "papier";

    private readonly Palette _p;
    private readonly Node _wirt;
    private readonly VBoxContainer _koerper;
    private readonly Action _leeren;
    private readonly Action _zurAuswahl;
    private readonly Func<bool> _andereLaeuft;
    private readonly EchtAblauf _pruefung;
    private readonly EchtAblauf _uebung;
    private EchtAblauf _a;
    private Action? _zurListe;
    private readonly Godot.Timer _takt = new() { WaitTime = 1 };
    private readonly Godot.Timer _speichern = new() { WaitTime = 1.2, OneShot = true };
    private readonly Dictionary<string, Func<string>> _felder = new(StringComparer.Ordinal);
    private readonly Dictionary<string, bool> _alsTabelle = new(StringComparer.Ordinal);
    private readonly Dictionary<string, EchtBaukastenTeil> _baukaesten = new(StringComparer.Ordinal);
    private readonly Dictionary<string, EchtStruktogrammTeil> _struktogramme = new(StringComparer.Ordinal);
    private readonly Dictionary<string, IEchtEingabe2026> _neu2026 = new(StringComparer.Ordinal);
    private readonly HashSet<string> _bauOffen = new(StringComparer.Ordinal);
    private readonly Dictionary<string, EchtSchreibtischTeil> _schreibtische = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Z.CodeBlatt> _codeBlaetter = new(StringComparer.Ordinal);
    /// <summary>Gewaehlter Schritt je Code-Anlage (Zeile, Schritt), gilt nur fuer den Lauf <see cref="_codeMarkeLauf"/> (wie die App).</summary>
    private readonly Dictionary<string, (int Zeile, int Schritt)> _codeMarke = new(StringComparer.Ordinal);
    private JsonObject? _codeMarkeLauf;
    private readonly Dictionary<string, string?> _bauGewaehlt = new(StringComparer.Ordinal);
    private JsonObject? _bauZustand;
    private bool _alsText;
    private EchtBestand? _probeBestand;
    private readonly EchtAmStueckAblage _amStueck = new(() => Zustand.Einstellungen.Laden(), Zustand.Aendere);
    private (string Kennung, EchtBestand Basis, UebungBestand Uebungen, EchtBestand Mit)? _probeSatz;

    private string _reiter = Ausgang;
    private bool _anlagen;
    private bool _abgeben;
    private Label? _uhr;
    private Label? _fortschritt;
    private Label? _summe;
    private VBoxContainer? _inhalt;
    private PillenReihe? _reiterPillen;
    private PillenReihe? _umschalter;
    private bool _zweiSpalten;

    public EchtFormatTeil(Palette p, Node wirt, VBoxContainer koerper, Action leeren, Action zurAuswahl, Func<bool> andereLaeuft)
    {
        _p = p;
        _wirt = wirt;
        _koerper = koerper;
        _leeren = leeren;
        _zurAuswahl = zurAuswahl;
        _andereLaeuft = andereLaeuft;
        _pruefung = new EchtAblauf(PruefungBestand, new EchtAblage(() => Zustand.Einstellungen.Laden(), Zustand.Aendere), () => Zustand.Schreiber,
            () => DateTimeOffset.Now, TimeZoneInfo.Local);
        _uebung = new EchtAblauf(() => Zustand.UebungBestand.AlsSaetze(),
            new EchtAblage(() => Zustand.Einstellungen.Laden(), Zustand.Aendere, Uebung2026.Ablage), () => Zustand.Schreiber,
            () => DateTimeOffset.Now, TimeZoneInfo.Local);
        _a = _pruefung;
        wirt.AddChild(_takt);
        wirt.AddChild(_speichern);
        _takt.Timeout += Ticken;
        _speichern.Timeout += Festhalten;
        _koerper.Resized += () =>
        {
            // Breite geaendert (Fenster, Drehen): zwei Spalten an oder aus, nur im Lauf
            if (Aktiv && !Bewertet && _inhalt is not null && _umschalter is not null && _a.Satz is not null && ZweiSpalten != _zweiSpalten)
            {
                Callable.From(() =>
                {
                    if (Aktiv && !Bewertet && _inhalt is not null && ZweiSpalten != _zweiSpalten)
                    {
                        Festhalten();
                        LaufMalen();
                    }
                }).CallDeferred();
            }
        };
        Zustand.EchtVorab();
        GrossEbene(wirt);
    }

    private static CanvasLayer? _grossSchicht;

    /// <summary>
    /// Ebene fuer "Groß öffnen" einer Ausgabe oder eines Datenauszugs wie MainView der App (eigene Flaeche ueber dem ganzen Fenster,
    /// unter Rundgang (40), Dialogen (50) und Kurzhinweisen (90)); einmal je Baum, an der Wurzel.
    /// </summary>
    private static void GrossEbene(Node wirt)
    {
        if (_grossSchicht is not null && GodotObject.IsInstanceValid(_grossSchicht))
        {
            return;
        }
        var schicht = new CanvasLayer { Layer = 30, Name = "AnlageGross" };
        var flaeche = new Control { MouseFilter = Control.MouseFilterEnum.Ignore };
        flaeche.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        var ebene = new Control();
        ebene.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        flaeche.AddChild(ebene);
        schicht.AddChild(flaeche);
        _grossSchicht = schicht;
        Z.AnlageGross.Ebene(ebene);
        void Einhaengen() => wirt.GetTree().Root.CallDeferred(Node.MethodName.AddChild, schicht);
        if (wirt.IsInsideTree())
        {
            Einhaengen();
        }
        else
        {
            wirt.Connect(Node.SignalName.TreeEntered, Callable.From(Einhaengen), (uint)GodotObject.ConnectFlags.OneShot);
        }
    }

    private Color F(string n) => AppStil.F(_p, n);

    private Task<int> Frage(string titel, string text, params string[] knoepfe) => Dialoge.Zeigen(_wirt, _p, titel, text, knoepfe);

    private EchtBestand PruefungBestand()
    {
        var basis = _probeBestand ?? Zustand.EchtBestand;
        var kennung = Json.Text(_pruefung?.Zustand?["satz"]);
        if (!Probe2026.IstKennung(kennung))
        {
            return basis;
        }
        var uebungen = Zustand.UebungBestand;
        if (_probeSatz is { } c && c.Kennung == kennung && ReferenceEquals(c.Basis, basis) && ReferenceEquals(c.Uebungen, uebungen))
        {
            return c.Mit;
        }
        var satz = Probe2026.Bauen(kennung, uebungen, ProbeZeitfrage(basis));
        var mit = satz is null
            ? basis with { Geloescht = new HashSet<(string, int)>(basis.Geloescht) { (kennung!, 1) } }
            : basis with { Saetze = [.. basis.Saetze, satz] };
        _probeSatz = (kennung!, basis, uebungen, mit);
        return mit;
    }

    private static EchtZeitfrage ProbeZeitfrage(EchtBestand basis) =>
        basis.Saetze.FirstOrDefault(s => s.Zeitfrage.Text.Length > 0)?.Zeitfrage ?? new EchtZeitfrage("", []);

    private bool ProbeLauf => _a == _pruefung && Probe2026.IstProbe(_a.Art);

    /// <summary>Probeklausur (P12-802): je Thema eine Übungsaufgabe ziehen, zusammensetzen und nach der Rueckfrage starten.</summary>
    internal async Task ProbeStartenAsync(Fachrichtung fachrichtung, string rolle, IReadOnlyList<Uebungsaufgabe> pool)
    {
        _a = _pruefung;
        _zurListe = null;
        if (_andereLaeuft())
        {
            await Frage(KartenTexte.HinweisTitel, EchtTexte.AndereLaeuft, Dialoge.Ok);
            return;
        }
        if (Laeuft || _amStueck.Laden() is not null)
        {
            Zeigen();
            return;
        }
        var gezogen = Probe2026.Ziehen(pool, Probe2026.Zuletzt(Gesamtstand.Verlauf(Zustand.Lernstand), fachrichtung.Id, rolle), Random.Shared);
        var kennung = Probe2026.Kennung(fachrichtung.Id, rolle, gezogen);
        if (gezogen.Count == 0 || Probe2026.Bauen(kennung, Zustand.UebungBestand, ProbeZeitfrage(_probeBestand ?? Zustand.EchtBestand)) is not { } satz)
        {
            return;
        }
        var text = Beschriftungen.Einsetzen(EchtTexte.ProbeStartFrage, fachrichtung.Bereich(rolle).Name, gezogen.Count, Probe2026.Summe, satz.Minuten);
        if (await Frage(PruefungTexte.StartTitel, text, TrainerTexte.Ja, TrainerTexte.Nein) != 0 || _andereLaeuft() || Laeuft)
        {
            return;
        }
        _amStueckFertig = null;
        await SchrittAsync(_pruefung.Starten(satz, Probe2026.Art));
    }

    /// <summary>Gespeicherte Pruefung im echten Format (auch in der Bewertung)?</summary>
    public bool Laeuft => _pruefung.Laeuft || WisoLaeuft;

    /// <summary>Wird gerade eine Übungsaufgabe im Format 2026 gezeigt?</summary>
    internal bool Uebung => _a == _uebung;

    /// <summary>Wird gerade eine Pruefung im echten Format gezeigt (Lauf, Bewertung, Ergebnis)?</summary>
    public bool Aktiv { get; private set; }

    /// <summary>Bewertung wird gezeigt.</summary>
    public bool Bewertet { get; private set; }

    /// <summary>Vom Koerper geleert: Uhr und Felder los.</summary>
    public void Geleert()
    {
        Aktiv = false;
        Bewertet = false;
        _takt.Stop();
        _speichern.Stop();
        _felder.Clear();
        _baukaesten.Clear();
        _struktogramme.Clear();
        _neu2026.Clear();
        _schreibtische.Clear();
        _codeBlaetter.Clear();
        Z.AnlageGross.Schliessen();
        _uhr = _fortschritt = _summe = null;
        _inhalt = null;
        _reiterPillen = _umschalter = null;
        WisoGeleert();
    }

    /// <summary>Gespeicherte Pruefung fortsetzen; false = keine (die Auswahl zeigt KlausurTeil).</summary>
    public bool Zeigen()
    {
        _probeBestand = null;
        _a = _pruefung;
        if (WisoLaeuft)
        {
            return WisoZeigen();
        }
        if (_amStueck.Laden() is { } stand)
        {
            if (Zustand.Einstellungen.Laden()[EchtAblage.Schluessel] is JsonObject offen && EchtAmStueck.SchonAbgegeben(stand, offen))
            {
                new EchtAblage(() => Zustand.Einstellungen.Laden(), Zustand.Aendere).Loeschen();
            }
            if (!_a.Laeuft)
            {
                _ = AmStueckWeiterAsync(stand);
                return true;
            }
        }
        if (!_a.Laeuft)
        {
            return false;
        }
        _ = SchrittAsync(_a.Zeigen());
        return true;
    }

    public void Verbergen()
    {
        Z.AnlageGross.Schliessen();
        Festhalten();
        _takt.Stop();
        WisoVerbergen();
    }

    private async Task SchrittAsync(EchtSchritt schritt)
    {
        if (schritt.Hinweis == TrainerTexte.NichtGespeichert && Bewertet)
        {
            await Frage(schritt.HinweisTitel!, schritt.Hinweis, Dialoge.Ok);
            return;
        }
        if (schritt.Ansicht == EchtAnsicht.Bewertung && schritt.Hinweis is { } vorher)
        {
            await Frage(schritt.HinweisTitel!, vorher, Dialoge.Ok);
        }
        switch (schritt.Ansicht)
        {
            case EchtAnsicht.Auswahl:
                if (Uebung && _zurListe is { } liste)
                {
                    liste();
                }
                else
                {
                    _zurAuswahl();
                }
                break;
            case EchtAnsicht.Lauf:
                _reiter = Ausgang;
                _anlagen = false;
                LaufZeigen();
                break;
            case EchtAnsicht.Bewertung:
                _reiter = "1";
                BewertungZeigen();
                break;
            case EchtAnsicht.Ergebnis:
                if (!_a.Probe)
                {
                    AbgleichDienst.NachDemLernen();
                }
                if (!_a.Probe && !Uebung && !Probe2026.IstProbe(_a.ErgebnisArt) && _amStueck.Laden() is { } stand && EchtAmStueck.Rolle(stand) is null)
                {
                    AmStueckBereichMerken(stand, _a.ErgebnisArt!, _a.Ergebnis!);
                    await AmStueckWeiterAsync(stand);
                    return;
                }
                ErgebnisZeigen(_a.ErgebnisArt!, _a.Ergebnis!);
                break;
        }
        if (schritt.Ansicht != EchtAnsicht.Bewertung && schritt.Hinweis is { } nachher)
        {
            await Frage(schritt.HinweisTitel!, nachher, Dialoge.Ok);
        }
    }

    private Pruefungsbereich Bereich => Uebung && _a.Satz is { } u ? UebungBereich(u.Fachrichtung, u.Bereich)
        : Probe2026.Lesen(_a.Satz?.Kennung) is { } probe ? Probe2026.Bereich(probe) : EchtArten.Bereich(_a.Art)!;

    private static Pruefungsbereich UebungBereich(string fachrichtung, string bereich) =>
        Fachrichtung.Nach(fachrichtung == Uebung2026.Alle ? Zustand.Sicht : fachrichtung).Bereich(bereich);

    /// <summary>Aufgabe und Anlagen nebeneinander: breiter Koerper und Schrift unter der Stufe "untereinander" (1,3 wie die App).</summary>
    private bool ZweiSpalten => AppStil.Faktor < 1.3 && _koerper.Size.X >= ZweiSpaltenAb * (float)AppStil.Faktor;

    private string BereichName => ProbeLauf ? Beschriftungen.Einsetzen(EchtTexte.ProbeKopf, Bereich.Name) : Bereich.Name;

    /// <summary>Satz eines Teils starten (Reiter „Prüfen“): <paramref name="satz"/> = null der naechste, sonst der gewaehlte.</summary>
    internal Task SatzStartenAsync(Fachrichtung fachrichtung, string rolle, EchtSatz? satz)
    {
        _a = _pruefung;
        if (rolle == EchtAmStueck.Wiso)
        {
            return WisoEinzelnAsync();
        }
        var saetze = (_probeBestand ?? Zustand.EchtBestand).Fuer(rolle, fachrichtung.Id);
        return saetze.Count == 0 ? Task.CompletedTask : StartenAsync(saetze, EchtArten.Art(fachrichtung, rolle), fachrichtung.Bereich(rolle), satz);
    }

    /// <summary>K3 „Ganze AP2 am Stück“: Saetze fuer Bereich 1 und 2 waehlen, eine Rueckfrage fuer alle drei Teile, Bereich 1 starten.</summary>
    internal async Task AmStueckStartenAsync(Fachrichtung fachrichtung)
    {
        _a = _pruefung;
        if (_andereLaeuft())
        {
            await Frage(KartenTexte.HinweisTitel, EchtTexte.AndereLaeuft, Dialoge.Ok);
            return;
        }
        if (Laeuft || _amStueck.Laden() is not null)
        {
            Zeigen();
            return;
        }
        if (EchtAmStueck.Saetze(fachrichtung, _probeBestand ?? Zustand.EchtBestand, Gesamtstand.Verlauf(Zustand.Lernstand)) is not { } paar)
        {
            await Frage(KartenTexte.HinweisTitel, EchtTexte.AmStueckOhneSatz, Dialoge.Ok);
            return;
        }
        var b1 = fachrichtung.Bereich(EchtSaetze.B1);
        var b2 = fachrichtung.Bereich(EchtSaetze.B2);
        var text = Beschriftungen.Einsetzen(EchtTexte.AmStueckFrage, b1.Name, paar.B1.Minuten, paar.B1.Firma, b2.Name, paar.B2.Minuten,
            paar.B2.Firma, fachrichtung.Bereich(EchtAmStueck.Wiso).Minuten);
        if (await Frage(PruefungTexte.StartTitel, text, TrainerTexte.Ja, TrainerTexte.Nein) != 0 || _andereLaeuft() || Laeuft)
        {
            return;
        }
        _amStueckFertig = null;
        var stand = EchtAmStueck.Neu(fachrichtung, paar.B1, paar.B2, DateTimeOffset.Now);
        if (!_amStueck.Speichern(stand))
        {
            await Frage(Optionen.SpeichernFehlgeschlagenTitel, Optionen.SpeichernFehlgeschlagen, Dialoge.Ok);
            return;
        }
        await AmStueckWeiterAsync(stand);
    }

    private async Task AmStueckWeiterAsync(JsonObject stand)
    {
        var fachrichtung = Fachrichtung.Nach(Json.Text(stand["fachrichtung"]) ?? Zustand.Sicht);
        var rolle = EchtAmStueck.Rolle(stand);
        if (rolle is EchtSaetze.B1 or EchtSaetze.B2)
        {
            var bestand = _probeBestand ?? Zustand.EchtBestand;
            if (bestand.Satz(EchtAmStueck.SatzKennung(stand, rolle)) is not { } satz)
            {
                _amStueck.Loeschen();
                await Frage(KartenTexte.HinweisTitel, EchtTexte.SatzEntfernt, Dialoge.Ok);
                _zurAuswahl();
                return;
            }
            await SchrittAsync(_a.Starten(satz, EchtArten.Art(fachrichtung, rolle)));
            return;
        }
        if (rolle == EchtAmStueck.Wiso)
        {
            if (await WisoAmStueckAsync())
            {
                return;
            }
            await Frage(KartenTexte.HinweisTitel, EchtTexte.AmStueckWisoFehlt, Dialoge.Ok);
            EchtAmStueck.Weiter(stand, new JsonObject { ["art"] = EchtAmStueck.Wiso, ["entfallen"] = true });
            _amStueck.Speichern(stand);
        }
        if (EchtAmStueck.NaechsteBewertung(stand) is { } teil && _amStueck.Speichern(stand)
            && new EchtAblage(() => Zustand.Einstellungen.Laden(), Zustand.Aendere).Speichern(teil))
        {
            var name = EchtArten.Bereich(Json.Text(teil["art"]))?.Name ?? "";
            await Frage(KartenTexte.HinweisTitel, Beschriftungen.Einsetzen(EchtTexte.AmStueckBewerten, name), Dialoge.Ok);
            await SchrittAsync(_a.Zeigen());
            return;
        }
        AmStueckAbschliessen(stand);
        _zurAuswahl();
    }

    /// <summary>K3: ein Teil „am Stück“ ist abgegeben: merken, weiter.</summary>
    internal async Task AmStueckTeilAbgegebenAsync(JsonObject abgegeben)
    {
        if (_amStueck.Laden() is { } stand && EchtAmStueck.Weiter(stand, abgegeben) && _amStueck.Speichern(stand))
        {
            await AmStueckWeiterAsync(stand);
        }
    }

    private JsonObject? AmStueckFuerLauf() => _amStueck.Laden() is { } stand && EchtAmStueck.Rolle(stand) is EchtSaetze.B1 or EchtSaetze.B2
        && _a.Art == EchtArten.Art(Fachrichtung.Nach(Json.Text(stand["fachrichtung"]) ?? Zustand.Sicht), EchtAmStueck.Rolle(stand)!) ? stand : null;

    private async Task StartenAsync(IReadOnlyList<EchtSatz> saetze, string art, Pruefungsbereich bereich, EchtSatz? gewaehlt = null)
    {
        if (_andereLaeuft())
        {
            await Frage(KartenTexte.HinweisTitel, EchtTexte.AndereLaeuft, Dialoge.Ok);
            return;
        }
        if (Laeuft)
        {
            Zeigen();
            return;
        }
        var satz = gewaehlt ?? EchtAblauf.NaechsterSatz(saetze, art, Gesamtstand.Verlauf(Zustand.Lernstand))!;
        var text = Beschriftungen.Einsetzen(EchtTexte.StartFrage, bereich.Name, satz.Firma, satz.Minuten);
        if (await Frage(PruefungTexte.StartTitel, text, TrainerTexte.Ja, TrainerTexte.Nein) != 0 || _andereLaeuft() || Laeuft)
        {
            return;
        }
        _amStueckFertig = null;
        await SchrittAsync(_a.Starten(satz, art));
    }

    // -- Bausteine ---------------------------------------------------------------------------------

    private Label Text(string text, int groesse, bool fett, string farbe) => AppStil.Text(text, groesse, fett, F(farbe));

    private LernText Lern(string text, int groesse, bool fett, string farbe) => new(text, groesse, fett, F(farbe));

    private TabellenText Tab(string text, int groesse, string farbe) => new(_p, text, groesse, false, farbe);

    private PanelContainer Kopf(string titel, string? unter, Control inhalt, string akzent = "accent") => LernTeile.KopfKarte(_p, titel, unter, inhalt, akzent);

    private static MarginContainer Abstand(Control c, int oben) => KlausurTeil.Abstand(c, oben);

    /// <summary>Kasten der App (Zeile): card_alt, Rand 1 border, Ecken 12, innen 12/10, 10 oben.</summary>
    private MarginContainer Zeile(Control inhalt)
    {
        var k = new PanelContainer();
        k.AddThemeStyleboxOverride("panel", AppStil.Kasten(F("card_alt"), F("border"), 1, 12, 12, 10));
        k.AddChild(inhalt);
        return Abstand(k, 10);
    }

    private PanelContainer Kasten(Control inhalt, int ecken, int innenX, int innenY, bool rand = true, string flaeche = "card_alt")
    {
        var k = new PanelContainer();
        k.AddThemeStyleboxOverride("panel", AppStil.Kasten(F(flaeche), rand ? F("border") : Colors.Transparent, rand ? 1 : 0, ecken, innenX, innenY));
        k.AddChild(inhalt);
        return k;
    }

    private Button Knopf(string text, bool betont)
    {
        var k = LernTeile.Knopf(text, betont, _p);
        k.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin;
        return k;
    }

    private static string Nummer(int n) => n.ToString(CultureInfo.InvariantCulture);
}
