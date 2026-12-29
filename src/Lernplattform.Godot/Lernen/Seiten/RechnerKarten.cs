using BigInteger = System.Numerics.BigInteger;
using Godot;
using Lernplattform.Core.Design;
using Lernplattform.Core.Rechner;
using Lernplattform.Core.Texte;
using static Lernplattform.Core.Texte.RechnerTexte;

namespace Lernplattform.GodotLernen.Seiten;

/// <summary>
/// U2 (GU 69): Karte "Subnetting" wie Views/SubnetKarte der App: Schalter IPv4/IPv6, darunter die Ansichten des Modus (Netzdaten, Netz
/// aufteilen, Nach Hostbedarf nur IPv4). Jede Ansicht hat eigene Eingaben, eigenes Ergebnis, eigene Seite und eigenen Rechenweg; beim
/// Wechsel wird nichts neu gerechnet, der Rechenweg klappt zu. Eine Ansicht entsteht erst beim ersten Zeigen.
/// </summary>
internal sealed class SubnetKarte
{
    private readonly Palette _p;
    private readonly Func<bool> _schmal;
    private readonly Label _unter;
    private readonly PillenReihe _modusPillen;
    private readonly Dictionary<string, PillenReihe> _ansichtPillen = new(StringComparer.Ordinal);
    private readonly Dictionary<(string, string), Ansicht> _ansichten = [];
    private readonly Dictionary<string, string> _ansichtVon = new(StringComparer.Ordinal) { ["ipv4"] = "netzdaten", ["ipv6"] = "netzdaten" };
    private readonly VBoxContainer _pillenPlatz = new();
    private readonly VBoxContainer _ansichtPlatz = new();

    public SubnetKarte(Palette p, Func<bool> schmal)
    {
        (_p, _schmal) = (p, schmal);
        _unter = RechnerTeile.Unterschrift(SUBNET_SUBTITLE["ipv4"], p);
        _modusPillen = new PillenReihe(p, SUBNET_MODES, "ipv4", ModusSetzen);
        var inhalt = AppStil.Stapel(4);
        inhalt.AddChild(_modusPillen);
        inhalt.AddChild(_pillenPlatz);
        inhalt.AddChild(_ansichtPlatz);
        Karte = RechnerTeile.Karte(p, SUBNET_TITLE, "accent", _unter, inhalt);
        Zeigen();
    }

    public PanelContainer Karte { get; }

    public string Modus { get; private set; } = "ipv4";

    private Ansicht Aktuell => Holen(Modus, _ansichtVon[Modus]);

    private Ansicht Holen(string modus, string schluessel)
    {
        if (!_ansichten.TryGetValue((modus, schluessel), out var ansicht))
        {
            ansicht = new Ansicht(this, modus, schluessel);
            ansicht.Kasten.Einheitlich = _schmal();
            ansicht.Weg.Kasten.Einheitlich = _schmal();
            _ansichten[(modus, schluessel)] = ansicht;
        }
        return ansicht;
    }

    private PillenReihe AnsichtPillen(string modus)
    {
        if (!_ansichtPillen.TryGetValue(modus, out var pillen))
        {
            pillen = new PillenReihe(_p, SUBNET_VIEWS[modus], _ansichtVon[modus], s => AnsichtSetzen(modus, s));
            _ansichtPillen[modus] = pillen;
        }
        return pillen;
    }

    private void Zeigen()
    {
        foreach (var k in _pillenPlatz.GetChildren())
        {
            _pillenPlatz.RemoveChild(k);
        }
        foreach (var k in _ansichtPlatz.GetChildren())
        {
            _ansichtPlatz.RemoveChild(k);
        }
        // Rand 4 oben und 6 unten um die Ansicht-Pillen (Margin der App)
        var pillen = AnsichtPillen(Modus);
        if (pillen.GetParent() is MarginContainer alt)
        {
            alt.RemoveChild(pillen);
        }
        var rand = new MarginContainer();
        rand.AddThemeConstantOverride("margin_top", 4);
        rand.AddThemeConstantOverride("margin_bottom", 6);
        rand.AddChild(pillen);
        _pillenPlatz.AddChild(rand);
        _ansichtPlatz.AddChild(Aktuell.Panel);
    }

    private void ModusSetzen(string modus)
    {
        if (modus == Modus)
        {
            return;
        }
        Aktuell.Weg.Zeigen(false);
        Modus = modus;
        _modusPillen.Waehle(modus);
        _unter.Text = SUBNET_SUBTITLE[modus];
        Zeigen();
        Aktuell.Netz.CallDeferred(Control.MethodName.GrabFocus);
    }

    private void AnsichtSetzen(string modus, string schluessel)
    {
        var alt = Holen(modus, _ansichtVon[modus]);
        if (alt.Schluessel == schluessel)
        {
            return;
        }
        alt.Weg.Zeigen(false);
        _ansichtVon[modus] = schluessel;
        AnsichtPillen(modus).Waehle(schluessel);
        if (modus == Modus)
        {
            Zeigen();
            Aktuell.Netz.CallDeferred(Control.MethodName.GrabFocus);
        }
    }

    public void AufbauGeaendert()
    {
        foreach (var ansicht in _ansichten.Values)
        {
            ansicht.Kasten.Einheitlich = _schmal();
            ansicht.Weg.Kasten.Einheitlich = _schmal();
            ansicht.Anzeigen();
            ansicht.Weg.Fassung();
        }
    }

    public void RechenwegZeigen(bool offen) => Aktuell.Weg.Zeigen(offen);

    /// <summary>Eine Ansicht der Karte (Eingaben, Berechnen, Hinweis, Ergebnis, Blaettern, Rechenweg).</summary>
    private sealed class Ansicht
    {
        private readonly SubnetKarte _karte;
        private readonly VBoxContainer _blaettern = AppStil.Stapel(6);
        private readonly Dictionary<string, Button> _seitenKnoepfe = new(StringComparer.Ordinal);
        private readonly Label _seiteText;
        private Aufteilung? _aufteilung;
        private Hostbedarf? _bedarf;
        private string? _netzdaten;
        private bool _gueltig;

        public Ansicht(SubnetKarte karte, string modus, string schluessel)
        {
            _karte = karte;
            var p = karte._p;
            Modus = modus;
            Schluessel = schluessel;
            _blaettern.Visible = false;
            _seiteText = RechnerTeile.Beschriftung("", p);
            Kasten = new Ergebniskasten(p);
            Fehler = new Fehlerhinweis(p);
            var vorgabe = SUBNET_DEFAULTS.TryGetValue((modus, schluessel), out var v) ? v : default;
            Netz = RechnerTeile.Feld(p, schluessel == "netzdaten" ? (modus == "ipv4" ? "192.168.1.50/24" : "2001:db8:abcd:12::1/64") : vorgabe.Item1,
                SUBNET_FIELD_NET[modus]);
            Panel = AppStil.Stapel(10);
            Panel.AddChild(RechnerTeile.Beschriftung(SUBNET_FIELD_NET[modus], p));
            Panel.AddChild(Hoechstens(Netz, 560));
            RechnerTeile.EnterRechnet(Rechnen, Netz);
            if (schluessel == "aufteilen")
            {
                var anzahl = RechnerTeile.Feld(p, vorgabe.Item2, SUBNET_FIELD_COUNT, zahl: true, breite: 110);
                Zweites = () => anzahl.Text;
                RechnerTeile.EnterRechnet(Rechnen, anzahl);
                var zeile = RechnerTeile.Zeile(p, SUBNET_FIELD_COUNT, anzahl);
                zeile.Hoechst = 420;
                Panel.AddChild(zeile);
            }
            else if (schluessel == "bedarf")
            {
                // Ein Subnetz je Zeile; Eingabetaste = neue Zeile, gerechnet wird nur mit dem Knopf
                var bedarf = LernTeile.Eingabe(p, SUBNET_FIELD_NEEDS);
                bedarf.WrapMode = TextEdit.LineWrappingMode.None;
                bedarf.Text = vorgabe.Item2;
                Zweites = () => bedarf.Text;
                Panel.AddChild(RechnerTeile.Beschriftung(SUBNET_FIELD_NEEDS, p));
                Panel.AddChild(Hoechstens(bedarf, 560));
            }
            Panel.AddChild(RechnerTeile.Knopf(p, RechnerTexte.Berechnen, Rechnen));
            Panel.AddChild(Fehler);
            Panel.AddChild(Kasten);
            if (schluessel == "aufteilen")
            {
                var knoepfe = AppStil.Umbruch(8, 0);
                foreach (var (wo, text) in new[] { ("first", SUBNET_PAGE_FIRST), ("back", SUBNET_PAGE_BACK), ("next", SUBNET_PAGE_NEXT), ("last", SUBNET_PAGE_LAST) })
                {
                    var knopf = RechnerTeile.KnopfNackt(p, text, () => Blaettern(wo), betont: false);
                    _seitenKnoepfe[wo] = knopf;
                    knoepfe.AddChild(RechnerTeile.Rand(knopf));
                }
                var sprung = RechnerTeile.Feld(p, "", SUBNET_PAGE_JUMP_FIELD, zahl: true, breite: 90);
                sprung.PlaceholderText = SUBNET_PAGE_JUMP_FIELD;
                RechnerTeile.EnterRechnet(() => Springen(sprung.Text), sprung);
                var springen = RechnerTeile.KnopfNackt(p, SUBNET_PAGE_JUMP, () => Springen(sprung.Text), betont: false);
                var unten = AppStil.Umbruch(0, 0);
                unten.AddChild(RandRechtsUnten(_seiteText, 16));
                unten.AddChild(RandRechtsUnten(sprung, 8));
                unten.AddChild(RechnerTeile.Rand(springen));
                _blaettern.AddChild(knoepfe);
                _blaettern.AddChild(unten);
                Panel.AddChild(_blaettern);
            }
            Weg = new Rechenweg(p, Erklaerung);
            Weg.Anhaengen(Panel);
        }

        public string Modus { get; }

        public string Schluessel { get; }

        public VBoxContainer Panel { get; }

        public LineEdit Netz { get; }

        /// <summary>Anzahl Subnetze bzw. Hostbedarf (Netzdaten: null).</summary>
        private Func<string>? Zweites { get; }

        public Ergebniskasten Kasten { get; }

        public Fehlerhinweis Fehler { get; }

        public Rechenweg Weg { get; }

        private BigInteger SeiteNr { get; set; } = 1;

        private int Version => Modus == "ipv4" ? 4 : 6;

        private static Control Hoechstens(Control feld, int basis)
        {
            var h = new HoechstBreite(basis);
            feld.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            h.AddChild(feld);
            return h;
        }

        private static MarginContainer RandRechtsUnten(Control kind, int rechts)
        {
            var r = new MarginContainer();
            r.AddThemeConstantOverride("margin_right", rechts);
            r.AddThemeConstantOverride("margin_bottom", 8);
            if (kind is Label l)
            {
                l.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
                l.AutowrapMode = TextServer.AutowrapMode.Off;
            }
            r.AddChild(kind);
            return r;
        }

        private void Rechnen()
        {
            try
            {
                switch (Schluessel)
                {
                    case "netzdaten":
                        _netzdaten = Subnetting.Netzdaten(Netz.Text, Modus);
                        break;
                    case "aufteilen":
                        _aufteilung = Subnetting.Aufteilen(Netz.Text, Zweites!(), Version);
                        SeiteNr = 1;
                        break;
                    default:
                        _bedarf = Subnetting.NachBedarf(Netz.Text, Zweites!(), 4);
                        break;
                }
            }
            catch (RechnerFehler f)
            {
                // B-D-04 (D-4): Kasten leer, Blaettern weg, Rechenweg zu, dann die Meldung als roter Hinweis
                _gueltig = false;
                Kasten.Setzen("");
                _blaettern.Visible = false;
                Weg.Zeigen(false);
                Fehler.Zeigen(f.Message);
                return;
            }
            _gueltig = true;
            Fehler.Zeigen(null);
            Anzeigen();
            if (Weg.Offen)
            {
                Weg.Zeigen(true);
            }
        }

        /// <summary>show: Ergebnis der Ansicht in den Kasten, ohne neu zu rechnen.</summary>
        public void Anzeigen()
        {
            if (!_gueltig)
            {
                return;
            }
            var schmal = _karte._schmal();
            switch (Schluessel)
            {
                case "netzdaten":
                    Kasten.Setzen(_netzdaten!);
                    break;
                case "aufteilen":
                    Kasten.Setzen(Subnetting.AufteilenBericht(_aufteilung!, SeiteNr, schmal));
                    BlaetternZeichnen();
                    break;
                default:
                    Kasten.Setzen(Subnetting.BedarfBericht(_bedarf!, schmal));
                    break;
            }
        }

        private string Erklaerung()
        {
            var schmal = _karte._schmal();
            if (Schluessel == "netzdaten")
            {
                return Modus == "ipv4"
                    ? (schmal ? CALC_EXPLAIN_SUBNET_HANDY : CALC_EXPLAIN_SUBNET)
                    : (schmal ? CALC_EXPLAIN_SUBNET_V6_HANDY : CALC_EXPLAIN_SUBNET_V6);
            }
            var (netz, zweites) = SUBNET_DEFAULTS[(Modus, Schluessel)];
            if (Schluessel == "aufteilen")
            {
                return Core.Rechner.Rechenweg.Aufteilen(_aufteilung ?? Subnetting.Aufteilen(netz, zweites, Version), schmal);
            }
            return Core.Rechner.Rechenweg.Bedarf(_bedarf ?? Subnetting.NachBedarf(netz, zweites, 4), schmal);
        }

        private void BlaetternZeichnen()
        {
            var seiten = _aufteilung!.Seiten;
            if (seiten <= 1)
            {
                _blaettern.Visible = false;
                return;
            }
            _seiteText.Text = Beschriftungen.Einsetzen(SUBNET_PAGE_OF, Zahlen.DeGanz(SeiteNr), Zahlen.DeGanz(seiten));
            _seitenKnoepfe["first"].Disabled = SeiteNr <= 1;
            _seitenKnoepfe["back"].Disabled = SeiteNr <= 1;
            _seitenKnoepfe["next"].Disabled = SeiteNr >= seiten;
            _seitenKnoepfe["last"].Disabled = SeiteNr >= seiten;
            _blaettern.Visible = true;
        }

        private void Blaettern(string wo)
        {
            if (!_gueltig || _aufteilung is null)
            {
                return;
            }
            Gehe(wo switch
            {
                "first" => 1,
                "back" => SeiteNr - 1,
                "next" => SeiteNr + 1,
                _ => _aufteilung.Seiten,
            });
        }

        private void Gehe(BigInteger seite)
        {
            SeiteNr = BigInteger.Min(BigInteger.Max(seite, 1), _aufteilung!.Seiten);
            Fehler.Zeigen(null);
            Anzeigen();
        }

        private void Springen(string? text)
        {
            if (!_gueltig || _aufteilung is null)
            {
                return;
            }
            BigInteger seite;
            try
            {
                seite = Zahlen.LesenGanz(text, SUBNET_PAGE_JUMP_FIELD);
            }
            catch (RechnerFehler f)
            {
                Fehler.Zeigen(f.Message);
                return;
            }
            Fehler.Zeigen(null);
            Gehe(seite);
        }
    }
}

/// <summary>
/// Haelt ein Feld mit Hoechstbreite am linken Rand (LinksBuendig + HoechstBreite der App): es fuellt die Breite bis zur Hoechstbreite
/// (bei Stufe Normal, waechst mit der Schrift).
/// </summary>
internal sealed partial class HoechstBreite(int basis) : Container
{
    public HoechstBreite() : this(420)
    {
    }

    public override Vector2 _GetMinimumSize()
    {
        var kind = GetChildren().OfType<Control>().FirstOrDefault();
        return kind is null ? Vector2.Zero : new Vector2(0, kind.GetCombinedMinimumSize().Y);
    }

    public override void _Notification(int what)
    {
        if (what == NotificationSortChildren && GetChildren().OfType<Control>().FirstOrDefault() is { } kind)
        {
            FitChildInRect(kind, new Rect2(0, 0, Mathf.Min(Size.X, RechnerTeile.Breite(basis)), Size.Y));
        }
    }
}

/// <summary>
/// Karten "Datenmengen umrechnen" und "Übertragungsdauer" wie Views/DatenKarten der App. Gerechnet und geschrieben wird im Core
/// (<see cref="DatenBerichte"/>, G28). Der Rechenweg nutzt die Zahlen der letzten gueltigen Berechnung (vorher die Vorgabewerte).
/// Uebernahme aus "Bild und Video" mit Hinweiszeile ueber dem Ergebnis (<see cref="UebertragungKarte"/>).
/// </summary>
internal sealed class DatenKarten
{
    private readonly Func<bool> _schmal;
    private readonly LineEdit _wert;
    private readonly PillenReihe _einheit;
    private readonly Ergebniskasten _datenKasten;
    private readonly Fehlerhinweis _datenFehler;
    private DatenmengeEingabe? _daten;
    private readonly LineEdit _groesse;
    private readonly PillenReihe _groesseEinheit;
    private readonly LineEdit _rate;
    private readonly PillenReihe _rateEinheit;
    private readonly LineEdit _prozent;
    private readonly Ergebniskasten _dauerKasten;
    private readonly Fehlerhinweis _dauerFehler;
    private readonly Label _uebernahmeHinweis;
    private UebertragungEingabe? _dauer;

    public DatenKarten(Palette p, Func<bool> schmal)
    {
        _schmal = schmal;
        _datenKasten = new Ergebniskasten(p, NochKeineBerechnung);
        _datenFehler = new Fehlerhinweis(p);
        _wert = RechnerTeile.Feld(p, DataDefault, DataField, zahl: true, breite: 160);
        _einheit = new PillenReihe(p, Datenmenge.Einheiten.Select(e => (e, e)), DataDefaultUnit, _ => { });
        DatenWeg = new Rechenweg(p, () => DatenBerichte.DatenmengeRechenweg(_daten ?? Vorgabe()));
        var daten = AppStil.Stapel(10);
        daten.AddChild(RechnerTeile.Felder(RechnerTeile.Zeile(p, DataField, _wert)));
        daten.AddChild(RechnerTeile.Beschriftung(DataUnit, p));
        daten.AddChild(_einheit);
        daten.AddChild(RechnerTeile.Knopf(p, Berechnen, DatenRechnen));
        daten.AddChild(_datenFehler);
        daten.AddChild(_datenKasten);
        DatenWeg.Anhaengen(daten);
        RechnerTeile.EnterRechnet(DatenRechnen, _wert);
        DatenKarte = RechnerTeile.Karte(p, DataTitle, "accent", RechnerTeile.Unterschrift(DataSubtitle, p), daten);

        _dauerKasten = new Ergebniskasten(p, NochKeineBerechnung);
        _dauerFehler = new Fehlerhinweis(p);
        _uebernahmeHinweis = AppStil.Text("", AppStil.Klein, false, AppStil.F(p, "text_dim"));
        _uebernahmeHinweis.Visible = false;
        _groesse = RechnerTeile.Feld(p, TransferDefaultSize, TransferSize, zahl: true, breite: 160);
        _groesseEinheit = new PillenReihe(p, Uebertragung.Einheiten.Select(e => (e, e)), DataDefaultUnit, _ => { });
        _rate = RechnerTeile.Feld(p, TransferDefaultRate, TransferRate, zahl: true, breite: 160);
        _rateEinheit = new PillenReihe(p, Uebertragung.Raten.Select(e => (e, e)), Uebertragung.VorgabeRate, _ => { });
        _prozent = RechnerTeile.Feld(p, TransferDefaultPercent, TransferPercent, zahl: true, breite: 110);
        DauerWeg = new Rechenweg(p, () => DatenBerichte.UebertragungRechenweg(_dauer ?? VorgabeDauer()));
        var dauer = AppStil.Stapel(10);
        dauer.AddChild(RechnerTeile.Felder(RechnerTeile.Zeile(p, TransferSize, _groesse)));
        dauer.AddChild(RechnerTeile.Beschriftung(DataUnit, p));
        dauer.AddChild(_groesseEinheit);
        dauer.AddChild(RechnerTeile.Felder(RechnerTeile.Zeile(p, TransferRate, _rate)));
        dauer.AddChild(RechnerTeile.Beschriftung(DataUnit, p));
        dauer.AddChild(_rateEinheit);
        dauer.AddChild(RechnerTeile.Felder(RechnerTeile.Zeile(p, TransferPercent, _prozent)));
        dauer.AddChild(RechnerTeile.Knopf(p, Berechnen, DauerRechnen));
        dauer.AddChild(_dauerFehler);
        dauer.AddChild(_uebernahmeHinweis);
        dauer.AddChild(_dauerKasten);
        DauerWeg.Anhaengen(dauer);
        RechnerTeile.EnterRechnet(DauerRechnen, _groesse, _rate, _prozent);
        DauerKarte = RechnerTeile.Karte(p, TransferTitle, "cyan", RechnerTeile.Unterschrift(TransferSubtitle, p), dauer);
    }

    public PanelContainer DatenKarte { get; }

    public PanelContainer DauerKarte { get; }

    public Rechenweg DatenWeg { get; }

    public Rechenweg DauerWeg { get; }

    private static DatenmengeEingabe Vorgabe() => DatenBerichte.DatenmengeLesen(DataDefault, DataDefaultUnit);

    private static UebertragungEingabe VorgabeDauer() =>
        DatenBerichte.UebertragungLesen(TransferDefaultSize, DataDefaultUnit, TransferDefaultRate, Uebertragung.VorgabeRate, TransferDefaultPercent);

    private void DatenRechnen()
    {
        try
        {
            _daten = DatenBerichte.DatenmengeLesen(_wert.Text, _einheit.Wert);
            _datenKasten.Setzen(DatenBerichte.DatenmengeBericht(_daten, _schmal()));
            _datenFehler.Zeigen(null);
        }
        catch (RechnerFehler f)
        {
            _datenKasten.Setzen("");
            _datenFehler.Zeigen(f.Message);
        }
        DatenWeg.Fassung();
    }

    private void DauerRechnen() => DauerRechnen(null);

    private void DauerRechnen(string? hinweis)
    {
        var a = UebertragungKarte.Rechnen(_groesse.Text, _groesseEinheit.Wert, _rate.Text, _rateEinheit.Wert, _prozent.Text, _schmal(), hinweis);
        if (a.Eingabe is not null)
        {
            _dauer = a.Eingabe;
        }
        _dauerKasten.Setzen(a.Text);
        _dauerFehler.Zeigen(a.Fehler.Length > 0 ? a.Fehler : null);
        _uebernahmeHinweis.Text = a.Hinweis;
        _uebernahmeHinweis.Visible = a.Hinweis.Length > 0;
        DauerWeg.Fassung();
    }

    /// <summary>Uebernahme aus "Bild und Video" (V2): Dateigroesse und Einheit setzen, sofort rechnen, Hinweiszeile ueber dem Ergebnis.</summary>
    public void Uebernehmen(string groesse, string einheit, string hinweis)
    {
        _groesse.Text = groesse;
        _groesseEinheit.Waehle(einheit);
        DauerRechnen(hinweis);
    }

    public void AufbauGeaendert()
    {
        if (_daten is not null && _datenKasten.Roh.Length > 0)
        {
            _datenKasten.Setzen(DatenBerichte.DatenmengeBericht(_daten, _schmal()));
        }
        if (_dauer is not null && _dauerKasten.Roh.Length > 0)
        {
            _dauerKasten.Setzen(DatenBerichte.UebertragungBericht(_dauer, _schmal()));
        }
    }
}

/// <summary>
/// Karte "Bild und Video" wie Views/VideoKarte der App (Core <see cref="VideoBerichte"/>, <see cref="VideoKartenZustand"/>). Der Knopf
/// "In Übertragungsdauer übernehmen" ist nur mit Video-Ergebnis aktiv und gibt Wert, Einheit und Hinweiszeile weiter.
/// </summary>
internal sealed class VideoKarte
{
    private readonly Func<bool> _schmal;
    private readonly VideoKartenZustand _zustand = new();
    private readonly LineEdit _breite;
    private readonly LineEdit _hoehe;
    private readonly LineEdit _fps;
    private readonly LineEdit _minuten;
    private readonly LineEdit _kompression;
    private readonly PillenReihe _tiefe;
    private readonly Ergebniskasten _kasten;
    private readonly Fehlerhinweis _fehler;
    private readonly Button _uebernehmen;
    private readonly Action<string, string, string> _weitergeben;

    public VideoKarte(Palette p, Func<bool> schmal, Action<string, string, string> uebernehmen)
    {
        _schmal = schmal;
        _kasten = new Ergebniskasten(p, NochKeineBerechnung);
        _fehler = new Fehlerhinweis(p);
        _breite = RechnerTeile.Feld(p, "1920", SCREEN_FIELD_WIDTH, zahl: true, breite: 110);
        _hoehe = RechnerTeile.Feld(p, "1080", SCREEN_FIELD_HEIGHT, zahl: true, breite: 110);
        _fps = RechnerTeile.Feld(p, "30", SCREEN_FIELD_FPS, zahl: true, breite: 110);
        _minuten = RechnerTeile.Feld(p, "", VideoFieldMinutes, zahl: true, breite: 110);
        _kompression = RechnerTeile.Feld(p, VideoDefaultCompression, VideoFieldCompression, zahl: true, breite: 110);
        _tiefe = new PillenReihe(p, COLOR_DEPTHS, COLOR_DEPTHS[2].Item1, _ => Geaendert());
        _weitergeben = uebernehmen;
        _uebernehmen = RechnerTeile.KnopfNackt(p, VideoTakeOver, Uebernehmen);
        _uebernehmen.Disabled = !_zustand.KnopfAktiv;
        Weg = new Rechenweg(p, () => VideoBerichte.Rechenweg(_zustand.Weg, _schmal()));
        var inhalt = AppStil.Stapel(10);
        inhalt.AddChild(RechnerTeile.Felder(RechnerTeile.Zeile(p, SCREEN_FIELD_WIDTH, _breite), RechnerTeile.Zeile(p, SCREEN_FIELD_HEIGHT, _hoehe),
            RechnerTeile.Zeile(p, SCREEN_FIELD_FPS, _fps)));
        inhalt.AddChild(RechnerTeile.Beschriftung(SCREEN_FIELD_DEPTH, p));
        inhalt.AddChild(_tiefe);
        inhalt.AddChild(RechnerTeile.Felder(RechnerTeile.Zeile(p, VideoFieldMinutes, _minuten), RechnerTeile.Zeile(p, VideoFieldCompression, _kompression)));
        inhalt.AddChild(RechnerTeile.Knopf(p, Berechnen, Rechnen));
        inhalt.AddChild(_fehler);
        inhalt.AddChild(_kasten);
        inhalt.AddChild(RechnerTeile.Rand(_uebernehmen));
        Weg.Anhaengen(inhalt);
        foreach (var feld in new[] { _breite, _hoehe, _fps, _minuten, _kompression })
        {
            feld.TextChanged += _ => Geaendert();
        }
        RechnerTeile.EnterRechnet(Rechnen, _breite, _hoehe, _fps, _minuten, _kompression);
        Karte = RechnerTeile.Karte(p, VideoTitle, "green", RechnerTeile.Unterschrift(VideoSubtitle, p), inhalt);
    }

    public PanelContainer Karte { get; }

    public Rechenweg Weg { get; }

    private void Rechnen()
    {
        try
        {
            _kasten.Setzen(_zustand.Rechnen(_breite.Text, _hoehe.Text, _tiefe.Wert, _fps.Text, _minuten.Text, _kompression.Text));
            _fehler.Zeigen(null);
        }
        catch (RechnerFehler f)
        {
            _kasten.Setzen("");
            _fehler.Zeigen(f.Message);
        }
        _uebernehmen.Disabled = !_zustand.KnopfAktiv;
        Weg.Fassung();
    }

    private void Uebernehmen()
    {
        Geaendert();
        if (!_uebernehmen.Disabled && _zustand.Video is { } v)
        {
            var (text, einheit, hinweis) = VideoBerichte.Uebernahme(v);
            _weitergeben(text, einheit, hinweis);
        }
    }

    private void Geaendert()
    {
        _zustand.Geaendert(_breite.Text, _hoehe.Text, _tiefe.Wert, _fps.Text, _minuten.Text, _kompression.Text);
        _uebernehmen.Disabled = !_zustand.KnopfAktiv;
    }
}

/// <summary>
/// Karte "WiSo-Rechner" wie Views/WisoKarte der App: Hinweiszeile, innere Pillen fuer sechs Rechner (immer nur einer sichtbar), je
/// Rechner Felder mit Vorgaben, "Berechnen", roter Hinweis, Ergebniskasten und Rechenweg; Zinsen mit den Laufzeit-Pillen. Gerechnet und
/// geschrieben wird im Core (<see cref="WisoBerichte"/>, G30); nichts wird gespeichert.
/// </summary>
internal sealed class WisoKarte
{
    private readonly Func<bool> _schmal;
    private readonly Dictionary<string, Teil> _teile = new(StringComparer.Ordinal);

    private sealed class Teil
    {
        public required VBoxContainer Inhalt;
        public required Dictionary<string, LineEdit> Felder;
        public required Ergebniskasten Kasten;
        public required Fehlerhinweis Fehler;
        public required Rechenweg Weg;
        public PillenReihe? Laufzeit;
        public WisoEingabe? Letzte;
    }

    public WisoKarte(Palette p, Func<bool> schmal)
    {
        _schmal = schmal;
        var auswahl = new PillenReihe(p, WisoAuswahl, WisoAuswahl[0].Wert, AuswahlWechseln);
        var inhalt = AppStil.Stapel(10);
        inhalt.AddChild(AppStil.Text(WisoHinweis, AppStil.Klein, false, AppStil.F(p, "text_dim")));
        inhalt.AddChild(auswahl);
        foreach (var (rechner, _) in WisoAuswahl)
        {
            var teil = Bauen(p, rechner);
            teil.Inhalt.Visible = rechner == WisoAuswahl[0].Wert;
            _teile[rechner] = teil;
            inhalt.AddChild(teil.Inhalt);
        }
        Karte = RechnerTeile.Karte(p, WisoTitle, "pink", RechnerTeile.Unterschrift(WisoSubtitle, p), inhalt);
    }

    public PanelContainer Karte { get; }

    public IEnumerable<Rechenweg> Rechenwege => _teile.Values.Select(t => t.Weg);

    private Teil Bauen(Palette p, string rechner)
    {
        var felder = new Dictionary<string, LineEdit>(StringComparer.Ordinal);
        var zeilen = new List<FeldZeile>();
        foreach (var (schluessel, beschriftung, vorgabe) in WisoFelder[rechner])
        {
            var feld = RechnerTeile.Feld(p, vorgabe, beschriftung, zahl: true, breite: 160);
            felder[schluessel] = feld;
            zeilen.Add(RechnerTeile.Zeile(p, beschriftung, feld));
        }
        Teil? teil = null;
        var weg = new Rechenweg(p, () => WisoBerichte.Rechenweg(teil!.Letzte ?? Vorgabe(rechner)));
        var panel = AppStil.Stapel(10);
        panel.AddChild(RechnerTeile.Felder([.. zeilen]));
        PillenReihe? laufzeit = null;
        if (rechner == "zinsen")
        {
            laufzeit = new PillenReihe(p, LaufzeitEinheiten, LaufzeitEinheiten[0].Wert, _ => { });
            panel.AddChild(laufzeit);
        }
        var kasten = new Ergebniskasten(p, NochKeineBerechnung);
        var fehler = new Fehlerhinweis(p);
        teil = new Teil { Inhalt = panel, Felder = felder, Kasten = kasten, Fehler = fehler, Weg = weg, Laufzeit = laufzeit };
        panel.AddChild(RechnerTeile.Knopf(p, Berechnen, () => Rechnen(rechner)));
        panel.AddChild(fehler);
        panel.AddChild(kasten);
        weg.Anhaengen(panel);
        RechnerTeile.EnterRechnet(() => Rechnen(rechner), [.. felder.Values]);
        return teil;
    }

    private static WisoEingabe Vorgabe(string rechner) =>
        WisoBerichte.Lesen(rechner, WisoFelder[rechner].ToDictionary(f => f.Schluessel, f => (string?)f.Vorgabe));

    private void AuswahlWechseln(string wert)
    {
        foreach (var (rechner, teil) in _teile)
        {
            teil.Inhalt.Visible = rechner == wert;
        }
    }

    private void Rechnen(string rechner)
    {
        var teil = _teile[rechner];
        try
        {
            teil.Letzte = WisoBerichte.Lesen(rechner, teil.Felder.ToDictionary(e => e.Key, e => (string?)e.Value.Text), teil.Laufzeit?.Wert ?? "tage");
            teil.Kasten.Setzen(WisoBerichte.Bericht(teil.Letzte, _schmal()));
            teil.Fehler.Zeigen(null);
        }
        catch (RechnerFehler f)
        {
            teil.Kasten.Setzen("");
            teil.Fehler.Zeigen(f.Message);
        }
        teil.Weg.Fassung();
    }

    public void AufbauGeaendert()
    {
        foreach (var teil in _teile.Values)
        {
            if (teil.Letzte is not null && teil.Kasten.Roh.Length > 0)
            {
                teil.Kasten.Setzen(WisoBerichte.Bericht(teil.Letzte, _schmal()));
            }
        }
    }
}
