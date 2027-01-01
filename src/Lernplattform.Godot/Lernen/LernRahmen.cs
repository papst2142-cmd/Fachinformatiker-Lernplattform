using System.Reflection;
using Godot;
using Lernplattform.Core.Design;
using Lernplattform.Core.Texte;

namespace Lernplattform.GodotLernen;

/// <summary>
/// Weisung EE-W2 (1:1 wie die heutige App am PC, breiter Aufbau): Rahmen um eine Lernseite wie MainView der App: links die
/// Seitenleiste (Views/Navigationsleisten.cs: Breite 244, Logo-Zeile, Zeilen der Fachrichtung aus dem Core, unten Hilfe, Optionen,
/// Programm beenden), rechts die Kopfleiste (56 hoch, Brotkrumen, Symbole Hilfe und Lupe) und darunter die Seite.
/// Texte, Zeilen und Symbole kommen aus dem Core (<see cref="Pruefungsteile"/>, <see cref="Navigation"/>, <see cref="SymbolSatz"/>).
/// Nur Probe: die Zeilen sind sichtbar und bedienbar (Fokus, Bildschirmleser-Name), oeffnen aber noch keine Seiten.
/// </summary>
internal sealed partial class LernRahmen : HBoxContainer
{
    private readonly Palette _p;

    /// <summary>A 1.67.6 (EE-W8 A2): "Programm beenden" in der Seitenleiste (in der Probe: Ende der Probe, zurueck in die App).</summary>
    private readonly Action? _beenden;

    /// <summary>A 1.67.6 (EE-W8 A1): <paramref name="kopfZusatz"/> steht rechts in der Kopfleiste vor Hilfe und Lupe (Knopf
    /// "Zurueck zur App", immer ohne Bildlauf sichtbar).</summary>
    public LernRahmen(Palette p, Kopftitel kopf, Control seite, string? markiert = null, Control? kopfZusatz = null, Action? beenden = null,
        Kopftitel? kopfSchmal = null)
    {
        _p = p;
        _beenden = beenden;
        _kopfZusatz = kopfZusatz;
        _kopfBreit = kopf;
        _kopfSchmal = kopfSchmal ?? kopf;
        SetAnchorsPreset(LayoutPreset.FullRect);
        AddThemeConstantOverride("separation", 0);
        _seitenleiste = Seitenleiste();
        AddChild(_seitenleiste);
        _rechts = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        _rechts.AddThemeConstantOverride("separation", 0);
        _rechts.AddChild(Kopfleiste());
        _seite = seite;
        seite.SizeFlagsVertical = SizeFlags.ExpandFill;
        _rechts.AddChild(seite);
        _untereLeiste = UntereLeiste();
        _rechts.AddChild(_untereLeiste);
        _rechts.AddChild(_tastaturPlatz);
        AddChild(_rechts);
        Markieren(markiert ?? kopf.Id);
        _versionZeile.Visible = kopf.Id == Dashboard;
        AufbauWaehlen(1360);
    }

    /// <summary>
    /// EE 31 (U2): Antippen einer Zeile der Seitenleiste, der unteren Leiste oder eines Kopf-Symbols (Hilfe "help", Lupe "search") mit
    /// der Kennung wie in der App (Navigation.KopfPc, Seitenleiste, Navigation.Handy). Der Rahmen selbst oeffnet nichts.
    /// </summary>
    public event Action<string>? Oeffnen;

    /// <summary>
    /// EE 31 (U2): Seitenwechsel ohne Neubau des Rahmens (wie MainView.Zeige der App): die Seite tauschen, Brotkrumen (breit und schmal)
    /// und Markierung beider Leisten setzen; die Versionszeile unter den Brotkrumen nur auf dem Dashboard wie die App. Die alte Seite
    /// wird nur aus dem Baum genommen, nicht freigegeben (der Aufrufer darf sie wieder zeigen oder freigeben).
    /// </summary>
    public void SeiteSetzen(Control seite, Kopftitel kopf, string? markiert, Kopftitel? kopfSchmal = null, string? eltern = null)
    {
        if (seite != _seite)
        {
            var stelle = _seite.GetIndex();
            _rechts.RemoveChild(_seite);
            seite.SizeFlagsVertical = SizeFlags.ExpandFill;
            _rechts.AddChild(seite);
            _rechts.MoveChild(seite, stelle);
            _seite = seite;
        }
        _kopfBreit = kopf;
        _kopfSchmal = kopfSchmal ?? kopf;
        KrumenSetzen(Breit ? _kopfBreit : _kopfSchmal);
        _versionZeile.Visible = kopf.Id == Dashboard;
        Markieren(markiert ?? kopf.Id, eltern);
        KopfAnordnen(GetViewport()?.GetVisibleRect().Size.X ?? 1360);
    }

    /// <summary>Gezeigte Seite (fuer die Proben).</summary>
    public Control Seite => _seite;

    /// <summary>A 1.68.3 (EE-W50 Punkt 3): stehen die Brotkrumen in der Zeile unter Logo und Symbolen (sonst daneben)?</summary>
    public bool KrumenUnten => _krumenRand.GetParent() == _kopfUnten;

    /// <summary>
    /// A 1.68.3 (EE-W50a Fund 3, Waechter): Abstand des letzten sichtbaren Kopf-Symbols (X, sonst Lupe) zum rechten Rand der Kopfleiste
    /// in Bildpunkten der Oberflaeche. Wie in der App stehen die Symbole rechts: Abstand = der feste Rand 6 (bis A 1.68.2 bei Brotkrumen
    /// unter der Zeile mehrere hundert, die Symbole standen links neben dem Logo).
    /// </summary>
    public float SymboleAbstandRechts
    {
        get
        {
            var letztes = BeendenOben is { Visible: true } x ? (Control)x : LupeKnopf;
            if (letztes is null)
            {
                return -1;
            }
            return _kopfZeile.GetGlobalRect().End.X - letztes.GetGlobalRect().End.X;
        }
    }

    /// <summary>A 1.68.3: Fachrichtung, deren Teile die Seitenleiste zeigt (die Sicht beim Bau des Rahmens).</summary>
    public string LeisteSicht { get; private set; } = "";

    private const string Dashboard = "dashboard";
    private Control _seite;
    private readonly VBoxContainer _rechts;
    private Label _versionZeile = null!;
    private readonly Dictionary<string, (Button Knopf, LeistenZeile Zeile, TextureRect? Symbol, Label Text)> _seitenTeile = [];
    private readonly Dictionary<string, (StyleBoxFlat Pille, TextureRect Symbol, Label Wort)> _untenTeile = [];

    /// <summary>
    /// Wie Navigationsleisten.Markiere der App: Seitenleiste = die Seite selbst oder ihr Eintrag aus <see cref="Pruefungsteile.Eltern"/>;
    /// der Hauptpunkt traegt die Flaeche (auch fuer seinen Unterpunkt), der Unterpunkt wird fett in text. Untere Leiste ebenso mit
    /// Eltern(id, unten).
    /// </summary>
    /// <remarks>U3 (GU 73): <paramref name="eltern"/> wie Markiere(id, eltern) der App: steht <paramref name="id"/> in keiner Leiste
    /// (eingebetteter Pruefungstrainer, Szenarien), markiert die Herkunft (Pruefungsteil bzw. Haelfte).</remarks>
    private void Markieren(string? id, string? eltern = null)
    {
        var seite = Ziel(id, eltern, _seitenTeile.ContainsKey, false);
        var haupt = seite.Length > 0 && _seitenTeile[seite].Zeile.Art == LeistenArt.Unter ? Pruefungsteile.Oberpunkt(seite) ?? "" : seite;
        foreach (var (kennung, teile) in _seitenTeile)
        {
            EintragStil(teile, teile.Zeile.Art == LeistenArt.Unter ? kennung == seite : kennung == haupt);
        }
        var unten = Ziel(id, eltern, _untenTeile.ContainsKey, true);
        foreach (var (kennung, teile) in _untenTeile)
        {
            UntenStil(kennung, teile, kennung == unten);
        }
        // A 1.68.3 (EE-W50a Fund 5): wie Navigationsleisten.Hervorheben der App (Sidebar.set_active, B-D-09) den aktiven Eintrag ganz
        // ins Bild rollen, erst den Hauptpunkt, dann den Unterpunkt (bis A 1.68.2 stand die Leiste immer oben: am Tablet war der
        // aktive Eintrag von Karteikarten, Rechner, Fortschritt, Mehr usw. nicht zu sehen)
        _aktivEintraege = [.. new[] { haupt, seite }.Distinct().Where(k => k.Length > 0 && _seitenTeile.ContainsKey(k)).Select(k => (Control)_seitenTeile[k].Knopf)];
        if (_leisteRolle is not null && !LeisteRollenAusFuerGegenprobe)
        {
            Callable.From(AktivInsBild).CallDeferred();
        }
    }

    private List<Control> _aktivEintraege = [];
    private ScrollContainer? _leisteRolle;

    /// <summary>Nur Gegenprobe (Schalter --leiste-oben): die Seitenleiste rollt nicht mit wie bis A 1.68.2.</summary>
    public static bool LeisteRollenAusFuerGegenprobe { get; set; }

    /// <summary>Rollt die Seitenleiste, bis die aktiven Eintraege ganz zu sehen sind (Knopf.BringIntoView der App).</summary>
    private async void AktivInsBild()
    {
        if (_leisteRolle is not { } rolle || !IsInsideTree())
        {
            return;
        }
        // erst nach dem Anordnen (Groessen stehen nach dem naechsten Bild fest)
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        foreach (var k in _aktivEintraege)
        {
            if (IsInstanceValid(k) && k.IsInsideTree() && rolle.IsAncestorOf(k))
            {
                rolle.EnsureControlVisible(k);
            }
        }
    }

    /// <summary>
    /// A 1.68.3 (EE-W50a Fund 5, Waechter): Zeile fuer die Probe - aktiver Eintrag der Seitenleiste, ganz im sichtbaren Teil des
    /// Bildlaufs (ja/nein; nur Eintraege im Bildlauf, Hilfe/Optionen/Beenden stehen fest unten), dazu die Eintraege der Leiste, die
    /// gegenueber der Liste des Core fehlen (dieselbe Liste baut die App, Navigationsleisten.ZeilenBauen).
    /// </summary>
    public string LeisteZeile()
    {
        var aktiv = _aktivEintraege.Where(k => _leisteRolle?.IsAncestorOf(k) == true).ToList();
        string sichtbar;
        if (!_seitenleiste.IsVisibleInTree() || _leisteRolle is null)
        {
            sichtbar = "-";
        }
        else if (aktiv.Count == 0)
        {
            sichtbar = "fest";
        }
        else
        {
            var feld = _leisteRolle.GetGlobalRect();
            sichtbar = aktiv.All(k => feld.Grow(0.5f).Encloses(k.GetGlobalRect())) ? "ja" : "nein";
        }
        var soll = Pruefungsteile.Seitenleiste(Lernplattform.Core.Pruefung.Fachrichtung.Nach(LeisteSicht)).Where(z => z.Art != LeistenArt.Gruppe)
            .Concat(Pruefungsteile.SeitenleisteUnten).Select(z => z.Id!).Append(Pruefungsteile.Beenden);
        var fehlt = soll.Where(k => !_seitenTeile.ContainsKey(k) && k != Pruefungsteile.Beenden).ToList();
        return "aktiv=" + string.Join(",", _aktivEintraege.Select(k => _seitenTeile.First(e => e.Value.Knopf == k).Key)) + " sichtbar=" + sichtbar
            + " eintraege=" + _seitenTeile.Count + " fehlt=" + (fehlt.Count == 0 ? "-" : string.Join(",", fehlt));
    }

    /// <summary>SeitenZiel bzw. UntenZiel der App (Navigationsleisten): die Kennung selbst, sonst die Herkunft, sonst ihr Eltern-Eintrag.</summary>
    private static string Ziel(string? id, string? eltern, Func<string, bool> drin, bool unten)
    {
        if (id is null)
        {
            return "";
        }
        if (drin(id))
        {
            return id;
        }
        if (eltern is not null)
        {
            return Ziel(eltern, null, drin, unten);
        }
        return Pruefungsteile.Eltern(id, unten) is { } e && drin(e) ? e : "";
    }

    /// <summary>Breite des Fensters, nicht der eigenen Flaeche: ist der Inhalt breiter als das Fenster, bliebe die eigene Breite stehen.</summary>
    public override void _EnterTree()
    {
        var sicht = GetViewport();
        sicht.SizeChanged += Neu;
        Neu();
    }

    public override void _ExitTree() => GetViewport().SizeChanged -= Neu;

    private void Neu() => AufbauWaehlen(GetViewport().GetVisibleRect().Size.X);

    private Kopftitel _kopfBreit, _kopfSchmal;
    private readonly Control _seitenleiste, _untereLeiste;
    private Control _logo = null!;
    private KrumenFluss _krumen = null!;
    private Label? _krumeBereich, _krumeSeite;
    private MarginContainer _krumenRand = null!;
    private HBoxContainer _kopfZeile = null!;
    private VBoxContainer _kopfUnten = null!;
    private MarginContainer? _zusatzHuelle;
    private Control _kopfFueller = null!;
    private bool? _breit;

    /// <summary>Schmaler Aufbau wie die App (MainView.AufbauWaehlen): unter 720 x Schriftfaktor keine Seitenleiste, dafuer die untere
    /// Leiste und der Logo-Ring in der Kopfleiste; Brotkrumen kurz (Kopf am Handy).</summary>
    public bool Breit => _breit ?? true;

    /// <summary>
    /// A 1.68.3 (Weisung EE-W51 Fund 2): offene Bildschirmtastatur wie in der alten App. Avalonia verkleinert das Fenster nicht, die
    /// Tastatur deckt den unteren Teil zu: am Handy die untere Leiste, am Tablet das untere Ende der Seitenleiste und der Seite. Bis
    /// A 1.68.2 schob das Programm den ganzen Rahmen ueber die Tastatur (untere Leiste ueber der Tastatur, Seitenleiste verschoben).
    /// Jetzt aendert die Tastatur am Rahmen nichts mehr: Kopf, Seitenleiste, Seite und untere Leiste behalten Groesse und Lage, die
    /// Tastatur liegt darueber. Bis 35cc41c endete die Seite an der Oberkante der Tastatur (Platzhalter unter ihr); dadurch war der
    /// Inhalt am Tablet hoeher als der Bildlauf und Godot zeigte rechts die Scrollleiste, die alte App nicht (Tor UEBER_TASTATUR
    /// lenovo 4,62 %, Lauf 52738716710; die alte App zeigt die Leiste nur bei Ueberlauf, Fortschritt-Seite, also lief ihre Seite
    /// unter der Tastatur weiter). Gegenprobe <see cref="LeisteUeberTastaturFuerGegenprobe"/>: Leiste ueber der Tastatur wie bis
    /// A 1.68.2 (Platzhalter <paramref name="hoehe"/> unter der Leiste).
    /// </summary>
    public void TastaturSetzen(float hoehe)
    {
        _tastaturPlatz.CustomMinimumSize = new Vector2(0, Math.Max(0, hoehe));
        _tastaturPlatz.Visible = hoehe > 0 && LeisteUeberTastaturFuerGegenprobe;
    }

    /// <summary>Nur Probe (<c>--leiste-ueber-tastatur</c>): die untere Leiste bleibt ueber der Tastatur wie bis A 1.68.2.</summary>
    public static bool LeisteUeberTastaturFuerGegenprobe { get; set; }

    /// <summary>Die untere Leiste (fuer die Proben: liegt sie ueber oder unter der Oberkante der Tastatur).</summary>
    public Control UntereLeisteKnoten => _untereLeiste;

    private readonly Control _tastaturPlatz = new() { MouseFilter = MouseFilterEnum.Ignore, Visible = false };

    private void UntereLeisteSetzen() => _untereLeiste.Visible = !Breit;

    /// <summary>MainView.BreitGrenze der App: 720 x Schriftfaktor.</summary>
    public static double BreitGrenze => 720 * AppStil.Faktor;

    private void AufbauWaehlen(float breite)
    {
        if (breite <= 0)
        {
            return;
        }
        var breit = breite >= BreitGrenze;
        if (_breit != breit)
        {
            _breit = breit;
            _seitenleiste.Visible = breit;
            UntereLeisteSetzen();
            _logo.Visible = !breit;
            KrumenSetzen(breit ? _kopfBreit : _kopfSchmal);
            if (BeendenOben is not null)
            {
                BeendenOben.Visible = BeendenAmGeraet && _beenden is not null && !breit;
            }
            AufbauGewechselt?.Invoke();
        }
        KopfAnordnen(breite);
    }

    /// <summary>A 1.68.2: breiter oder schmaler Aufbau gewechselt (wie MainView.AufbauWaehlen der App: "Mehr" baut sich neu).</summary>
    public event Action? AufbauGewechselt;

    /// <summary>
    /// MainView.KopfAnordnen der App: im schmalen Aufbau ab 160 % (Schrift.Gross) die Brotkrumen in einer eigenen Zeile unter Logo und
    /// Symbolen (Rand 16/0/12/8), sonst daneben (Rand 16/6/12/6). Wie die App mit dem X (TitelNebenXZuLang) auch darunter, wenn der
    /// laengste Teil neben den uebrigen Knoepfen nicht passt (in Godot steht dort "Zurueck zur App", Abweichung in
    /// EE-Abweichungen_Godot.md).
    /// </summary>
    private void KopfAnordnen(float breite)
    {
        var unten = !Breit && (AppStil.Faktor >= 1.6 || KrumenZuLang(breite));
        ZusatzAnordnen(breite, unten);
        _kopfFueller.Visible = unten && !KopfFuellerAusFuerGegenprobe;
        if (unten == (_krumenRand.GetParent() == _kopfUnten))
        {
            _kopfUnten.Visible = _kopfUnten.GetChildCount() > 0;
            return;
        }
        _krumenRand.GetParent()?.RemoveChild(_krumenRand);
        _krumenRand.AddThemeConstantOverride("margin_top", unten ? 0 : 6);
        _krumenRand.AddThemeConstantOverride("margin_bottom", unten ? 8 : 6);
        if (unten)
        {
            _kopfUnten.AddChild(_krumenRand);
        }
        else
        {
            _kopfZeile.AddChild(_krumenRand);
            _kopfZeile.MoveChild(_krumenRand, 1);
        }
        _kopfUnten.Visible = _kopfUnten.GetChildCount() > 0;
    }

    /// <summary>
    /// Nur Godot (der Knopf "Zurueck zur App" hat die App nicht): passt die Zeile mit Logo, Knopf und Symbolen im schmalen Aufbau nicht
    /// ins Fenster (Stufe riesig bei 384), steht der Knopf links in der Zeile darunter (Rand 16, unten 5) ueber den Brotkrumen.
    /// </summary>
    private void ZusatzAnordnen(float breite, bool krumenUnten)
    {
        if (_zusatzHuelle is null)
        {
            return;
        }
        var belegt = 0f;
        foreach (var c in _kopfZeile.GetChildren().OfType<Control>())
        {
            if (c != _krumenRand && c != _zusatzHuelle && c.Visible)
            {
                belegt += c.GetCombinedMinimumSize().X;
            }
        }
        var unten = !Breit && krumenUnten && belegt + _zusatzHuelle.GetCombinedMinimumSize().X > breite + LayoutRegelnToleranz;
        if (unten == (_zusatzHuelle.GetParent() == _kopfUnten))
        {
            return;
        }
        _zusatzHuelle.GetParent()?.RemoveChild(_zusatzHuelle);
        _zusatzHuelle.AddThemeConstantOverride("margin_left", unten ? 16 : 0);
        _zusatzHuelle.AddThemeConstantOverride("margin_right", unten ? 12 : 8);
        _zusatzHuelle.AddThemeConstantOverride("margin_bottom", unten ? 5 : 0);
        _zusatzHuelle.SizeFlagsHorizontal = unten ? SizeFlags.ShrinkBegin : SizeFlags.Fill;
        if (unten)
        {
            _kopfUnten.AddChild(_zusatzHuelle);
            _kopfUnten.MoveChild(_zusatzHuelle, 0);
        }
        else
        {
            _kopfZeile.AddChild(_zusatzHuelle);
            _kopfZeile.MoveChild(_zusatzHuelle, _krumenRand.GetParent() == _kopfZeile ? 2 : 1);
        }
    }

    private const float LayoutRegelnToleranz = 0.5f;

    /// <summary>
    /// TitelNebenXZuLang der App (Weisung P11-35): nur mit dem X oben rechts (bzw. dem Godot-Knopf "Zurueck zur App") wird es neben
    /// Logo und Symbolen eng; zu lang ist erst, wenn das laengste WORT von Bereich oder Seite dort nicht passt (die Teile brechen
    /// sonst um wie die TextBlocks der App, A 1.68.3; vorher zaehlte der ganze Teil, "ABSCHLUSSPRÜFUNG FISI" rutschte darum unter
    /// die Zeile). Platz auf ganze Bildpunkte abgerundet wie die App.
    /// </summary>
    private bool KrumenZuLang(float breite)
    {
        if (BeendenOben is not { Visible: true } && _zusatzHuelle is null)
        {
            return false;
        }
        var belegt = 16f + 12f;
        foreach (var c in _kopfZeile.GetChildren().OfType<Control>())
        {
            if (c != _krumenRand && c.Visible)
            {
                belegt += c.GetCombinedMinimumSize().X;
            }
        }
        var laengstes = new[] { _krumeBereich, _krumeSeite }.OfType<Label>().Select(KrumenFluss.LaengstesWort).DefaultIfEmpty(0).Max();
        var skala = GetWindow()?.ContentScaleFactor is > 0 and var s ? s : 1f;
        return laengstes > MathF.Floor((breite - belegt) * skala) / skala;
    }

    private void KrumenSetzen(Kopftitel kopf)
    {
        foreach (var c in _krumen.GetChildren())
        {
            _krumen.RemoveChild(c);
            c.QueueFree();
        }
        _krumeBereich = AppStil.Zeile(kopf.Bereich, AppStil.Klein, true, F("text"));
        _krumen.AddChild(_krumeBereich);
        _krumen.AddChild(AppStil.Zeile("/", AppStil.Klein, false, F("muted")));
        if (kopf.Mitte is { } mitte)
        {
            _krumen.AddChild(AppStil.Zeile(mitte, AppStil.Klein, true, F("text")));
            _krumen.AddChild(AppStil.Zeile("/", AppStil.Klein, false, F("muted")));
        }
        _krumeSeite = AppStil.Zeile(kopf.Seite, AppStil.Klein, true, F("accent"));
        _krumen.AddChild(_krumeSeite);
    }

    private readonly Control? _kopfZusatz;

    /// <summary>A 1.67.6 (EE-W8 A2): "Programm beenden" (fuer die Emulator-Probe: Lage in Bildpunkten).</summary>
    public Button? BeendenKnopf { get; private set; }

    /// <summary>A 1.68.3 (EE-W50 Punkt 2): die Lupe der Kopfleiste (die Emulator-Probe tippt sie an wie ein Mensch).</summary>
    public Button? LupeKnopf { get; private set; }

    /// <summary>A 1.68.2: X "Programm beenden" oben rechts (nur Android im schmalen Aufbau, wie MainView.BeendenOben der App).</summary>
    public Button? BeendenOben { get; private set; }

    /// <summary>Wie MainView._beendenAmGeraet der App: das X gibt es nur am Android-Geraet (Proben schalten es fuer den Test ein).</summary>
    public static bool BeendenAmGeraet { get; set; } = OperatingSystem.IsAndroid();

    /// <summary>Nur Gegenprobe (Schalter --kopf-fueller-aus): Kopfzeile ohne Fueller wie bis A 1.68.2.</summary>
    public static bool KopfFuellerAusFuerGegenprobe { get; set; }

    private Color F(string n) => AppStil.F(_p, n);

    /// <summary>Anzeige wie die App ("A 1.67.2"): Stufe aus den Metadaten des Core, Version ohne Zusatz nach '+'.</summary>
    public static string Version()
    {
        var a = typeof(Lernplattform.Core.Inhalte.Lerninhalte).Assembly;
        var stufe = a.GetCustomAttributes<AssemblyMetadataAttribute>().FirstOrDefault(m => m.Key == "Stufe")?.Value ?? "A";
        var v = a.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion.Split('+')[0] ?? "?";
        return (stufe + " " + v).Trim();
    }

    private Control Seitenleiste()
    {
        var leiste = new PanelContainer { CustomMinimumSize = new Vector2(AppStil.M(244), 0) };   // waechst mit der Schrift wie die App (244 x Schrift.Normal / 14)
        var flaeche = new StyleBoxFlat { BgColor = F("sidebar"), BorderColor = F("border"), BorderWidthRight = 1 };
        leiste.AddThemeStyleboxOverride("panel", flaeche);
        var aufbau = new VBoxContainer();
        aufbau.AddThemeConstantOverride("separation", 0);
        leiste.AddChild(aufbau);
        aufbau.AddChild(LogoZeile());
        var rollen = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, SizeFlagsVertical = SizeFlags.ExpandFill };
        aufbau.AddChild(rollen);
        _leisteRolle = rollen;
        rollen.Resized += () =>
        {
            if (!LeisteRollenAusFuerGegenprobe)
            {
                Callable.From(AktivInsBild).CallDeferred();
            }
        };
        var oben = Rand(12, 0, 12 - 6, 8, out var obenStapel);   // Scrollleiste 6 steht in Godot neben dem Inhalt (App: darueber)
        oben.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        rollen.AddChild(oben);
        // A 1.68.3: Teile der gezeigten Fachrichtung wie Navigationsleisten.ZeilenBauen der App (bis A 1.68.2 fest FISI)
        LeisteSicht = Lernplattform.Programm.Zustand.Sicht;
        foreach (var z in Pruefungsteile.Seitenleiste(Lernplattform.Core.Pruefung.Fachrichtung.Nach(LeisteSicht)))
        {
            // EE-W6 F6: wie die App (Navigationsleisten.Markiere) traegt der Hauptpunkt die Flaeche auch fuer seinen Unterpunkt, der
            // Unterpunkt selbst wird fett in text
            obenStapel.AddChild(z.Art == LeistenArt.Gruppe ? Gruppenkopf(z.Titel) : Eintrag(z));
        }
        var unten = Rand(12, 8, 12, 12 - 1, out var untenStapel);   // Bildvergleich: auf App-Hoehe
        foreach (var z in Pruefungsteile.SeitenleisteUnten)
        {
            untenStapel.AddChild(Eintrag(z));
        }
        var beenden = Eintrag(new LeistenZeile(LeistenArt.Eintrag, Pruefungsteile.Beenden, Navigation.ProgrammBeenden), melden: false);
        beenden.Pressed += () =>
        {
            Godot.GD.Print("LERNPROBE knopf programm_beenden");
            _beenden?.Invoke();
        };
        untenStapel.AddChild(beenden);
        BeendenKnopf = beenden;
        aufbau.AddChild(unten);
        return leiste;
    }

    private static MarginContainer Rand(int l, int o, int r, int u, out VBoxContainer stapel)
    {
        var m = new MarginContainer();
        m.AddThemeConstantOverride("margin_left", l);
        m.AddThemeConstantOverride("margin_top", o);
        m.AddThemeConstantOverride("margin_right", r);
        m.AddThemeConstantOverride("margin_bottom", u);
        stapel = AppStil.Stapel(1);
        m.AddChild(stapel);
        return m;
    }

    /// <summary>Logo wie die App (Rand 20/22/20/20): Ring 34, "FI" 21 fett, rechts "Lernplattform" und "Version ..." je 11 muted.</summary>
    private Control LogoZeile()
    {
        var rand = new MarginContainer();
        rand.AddThemeConstantOverride("margin_left", 20);
        rand.AddThemeConstantOverride("margin_top", 22);
        rand.AddThemeConstantOverride("margin_right", 20);
        rand.AddThemeConstantOverride("margin_bottom", 20 + 1);   // Bildvergleich: erste Zeile auf App-Hoehe
        var zeile = new HBoxContainer();
        zeile.AddThemeConstantOverride("separation", 0);
        rand.AddChild(zeile);
        zeile.AddChild(new LogoRing(_p, AppStil.M(34)) { SizeFlagsVertical = SizeFlags.ShrinkCenter });
        zeile.AddChild(new Control { CustomMinimumSize = new Vector2(12, 0) });
        zeile.AddChild(AppStil.Zeile(Navigation.Logo, 21, true, F("text")));
        zeile.AddChild(new Control { CustomMinimumSize = new Vector2(7, 0) });
        var rechts = new VBoxContainer { SizeFlagsVertical = SizeFlags.ShrinkCenter };
        rechts.AddThemeConstantOverride("separation", 0);
        rechts.AddChild(AppStil.Zeile(Navigation.LogoZusatz, AppStil.Winzig, false, F("muted")));
        rechts.AddChild(AppStil.Zeile(Beschriftungen.Einsetzen(Navigation.Fusszeile, Version()), AppStil.Winzig, false, F("muted")));
        zeile.AddChild(rechts);
        return rand;
    }

    /// <summary>Gruppenkopf (11 fett text_dim, Rand 12/8/12/3).</summary>
    private Control Gruppenkopf(string titel)
    {
        var m = new MarginContainer();
        m.AddThemeConstantOverride("margin_left", 12);
        m.AddThemeConstantOverride("margin_top", 8);
        m.AddThemeConstantOverride("margin_right", 12);
        m.AddThemeConstantOverride("margin_bottom", 3);
        m.AddChild(AppStil.Text(titel, 11, true, F("text_dim")));
        return m;
    }

    /// <summary>
    /// Zeile wie die App: Hauptpunkt = Symbol 20 (Abstand links 9), 12 Abstand, Text 14 fett text, Rand oben/unten 7; gewaehlt
    /// Flaeche card_hi, Strich 3 links in accent, Symbol in accent. Unterpunkt = Text 13 text_dim, links 48, oben/unten 5.
    /// </summary>
    private Button Eintrag(LeistenZeile z, bool melden = true)
    {
        const bool gewaehlt = false;   // die Markierung setzt Markieren (EintragStil)
        var unter = z.Art == LeistenArt.Unter;
        var k = new Button { AccessibilityName = z.Titel, FocusMode = FocusModeEnum.All, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        var inhalt = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        inhalt.AddThemeConstantOverride("separation", 0);
        var rand = new MarginContainer { MouseFilter = MouseFilterEnum.Ignore };
        rand.AddThemeConstantOverride("margin_top", unter ? 5 + 1 : 7 + 1);
        rand.AddThemeConstantOverride("margin_bottom", unter ? 5 + 1 : 7 + 1);   // + Rand des Fluent-Knopfs der App (Zeilenabstand 37 bzw. 29 wie die App; EE-W5: Unterpunkt-Text 13 jetzt aufgerundet 16 hoch wie die App, vorher 15 und hier 5 + 2)
        // Unterpunkt: Rand 48 links und 8 rechts innerhalb des Fluent-Knopfs der App, der selbst 1 Rand hat (Abweichungsliste GU 69:
        // ohne ihn war die Zeile 2 Bildpunkte breiter, "Wirtschafts- und Sozialkunde" brach nicht um wie in der App)
        rand.AddThemeConstantOverride("margin_left", unter ? 48 + 1 : 3 + 9);
        rand.AddThemeConstantOverride("margin_right", 8 + 1);
        rand.AddChild(inhalt);
        Label text;
        TextureRect? symbolBild = null;
        if (unter)
        {
            text = AppStil.Text(z.Titel, 13, gewaehlt, F(gewaehlt ? "text" : "text_dim"));
        }
        else
        {
            var symbol = new TextureRect
            {
                Texture = LernSymbol.Satz(Pruefungsteile.Symbole[z.Id!], F(gewaehlt ? "accent" : "muted"), F("accent2"), F(gewaehlt ? "card_hi" : "sidebar"), AppStil.M(20)),
                CustomMinimumSize = new Vector2(AppStil.M(20), AppStil.M(20)),
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                SizeFlagsVertical = SizeFlags.ShrinkCenter,
                MouseFilter = MouseFilterEnum.Ignore,
            };
            symbolBild = symbol;
            inhalt.AddChild(symbol);
            inhalt.AddChild(new Control { CustomMinimumSize = new Vector2(12, 0), MouseFilter = MouseFilterEnum.Ignore });
            text = AppStil.Text(z.Titel, 14, true, F("text"));
        }
        text.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        text.MouseFilter = MouseFilterEnum.Ignore;
        if (unter)
        {
            inhalt.AddChild(text);
        }
        else
        {
            // EE-W5 Punkt 4: der Text (jetzt 17 hoch wie die App) steht mittig in der Zeile des Symbols (20). Die App rundet die
            // halbe Differenz 1,5 zur geraden Zahl (2), Godot schneidet ab (1, Text 1 Bildpunkt zu hoch): Abstand oben wie die App.
            var hoehe = (int)AppStil.Schrift(AppStil.G(14), true).GetHeight(AppStil.G(14));
            var mitte = new MarginContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ShrinkBegin, MouseFilter = MouseFilterEnum.Ignore };
            mitte.AddThemeConstantOverride("margin_top", (int)Math.Round(Math.Max(0, AppStil.M(20) - hoehe) / 2.0, MidpointRounding.ToEven));
            mitte.AddChild(text);
            inhalt.AddChild(mitte);
        }
        k.AddChild(rand);
        rand.SetAnchorsPreset(LayoutPreset.FullRect);
        // Button ordnet seine Kinder nicht: Mindesthoehe aus dem Inhalt (Text kann umbrechen)
        rand.MinimumSizeChanged += () => k.CustomMinimumSize = new Vector2(0, rand.GetCombinedMinimumSize().Y);
        k.CustomMinimumSize = new Vector2(0, rand.GetCombinedMinimumSize().Y);
        var teile = (k, z, symbolBild, text);
        EintragStil(teile, false);
        if (melden && z.Id is { } id)
        {
            _seitenTeile[id] = teile;
            k.Pressed += () => Oeffnen?.Invoke(id);
        }
        return k;
    }

    /// <summary>Hervorhebung wie die App: Hauptpunkt gewaehlt card_hi, Strich 3 links accent, Symbol accent auf card_hi; Unterpunkt
    /// gewaehlt fett in text, sonst normal in text_dim.</summary>
    private void EintragStil((Button Knopf, LeistenZeile Zeile, TextureRect? Symbol, Label Text) t, bool gewaehlt)
    {
        var unter = t.Zeile.Art == LeistenArt.Unter;
        var flaeche = gewaehlt && !unter ? new StyleBoxFlat { BgColor = F("card_hi"), BorderColor = F("accent"), BorderWidthLeft = 3 } : new StyleBoxFlat { BgColor = Colors.Transparent };
        flaeche.SetCornerRadiusAll(12);
        AppStil.Flaechen(t.Knopf, flaeche);
        if (t.Symbol is not null)
        {
            t.Symbol.Texture = LernSymbol.Satz(Pruefungsteile.Symbole[t.Zeile.Id!], F(gewaehlt ? "accent" : "muted"), F("accent2"), F(gewaehlt ? "card_hi" : "sidebar"), AppStil.M(20));
        }
        if (unter)
        {
            AppStil.Schrift(t.Text, 13, gewaehlt);
            t.Text.AddThemeConstantOverride("line_spacing", AppStil.MehrzeilenAusgleich(AppStil.G(13)));
            t.Text.AddThemeColorOverride("font_color", F(gewaehlt ? "text" : "text_dim"));
        }
    }

    /// <summary>Kopfleiste wie die App (bg, 56 hoch): Brotkrumen 12 fett (Seite in accent, "/" muted, Abstand 7), rechts Hilfe und Lupe
    /// (je 48, Symbol 24 text_dim, Rand rechts 6). Schmal links der Logo-Ring 30 (Rand 16/0/6/0) wie MainView.Logo der App.</summary>
    private Control Kopfleiste()
    {
        // EE-W14 (Fund U1): die Kopfleiste waechst mit dem Knopf "Zurueck zur App" mit (je 5 Rand oben und unten wie bei Stufe normal,
        // dort bleibt sie 56 hoch); die App waechst mit der Schrift (56 x Faktor). Die 5 Rand gelten fuer die Zeile mit dem Knopf, auch
        // wenn die Brotkrumen (schmal, ab 160 %) darunter stehen
        var leiste = new PanelContainer { CustomMinimumSize = new Vector2(0, AppStil.KopfAltFuerGegenprobe ? 56 : AppStil.M(56)) };
        leiste.AddThemeStyleboxOverride("panel", new StyleBoxFlat { BgColor = F("bg") });
        var stapel = new VBoxContainer();
        stapel.AddThemeConstantOverride("separation", 0);
        leiste.AddChild(stapel);
        var zeile = new HBoxContainer { SizeFlagsVertical = SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(0, AppStil.KopfAltFuerGegenprobe ? 0 : AppStil.KnopfHoehe + 10) };
        zeile.AddThemeConstantOverride("separation", 0);
        stapel.AddChild(zeile);
        _kopfZeile = zeile;
        var logo = new MarginContainer { SizeFlagsVertical = SizeFlags.ShrinkCenter, Visible = false };
        logo.AddThemeConstantOverride("margin_left", 16);
        logo.AddThemeConstantOverride("margin_right", 6);
        logo.AddChild(new LogoRing(_p, 30, 4, 10));
        _logo = logo;
        zeile.AddChild(logo);
        // A 1.68.3 (EE-W50a Fund 3): Fueller hinter dem Logo, sichtbar nur wenn die Brotkrumen unter der Zeile stehen. Bis A 1.68.2
        // fuellte nur der Rand der Brotkrumen (ExpandFill) die Zeile; ohne ihn rutschten Wegweiser, Lupe und X nach links neben das
        // Logo (alt: die Symbole bleiben rechts, MainView.KopfAnordnen setzt sie in eine eigene rechte Spalte)
        _kopfFueller = new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill, Visible = false, MouseFilter = MouseFilterEnum.Ignore };
        zeile.AddChild(_kopfFueller);
        _krumen = new KrumenFluss(7, 1);   // A 1.68.3: WrapPanel der App mit umbrechenden Teilen (KrumenFluss)
        _krumenRand = new MarginContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ShrinkCenter };
        _krumenRand.AddThemeConstantOverride("margin_left", 16);
        _krumenRand.AddThemeConstantOverride("margin_right", 12);
        _krumenRand.AddThemeConstantOverride("margin_top", 6);
        _krumenRand.AddThemeConstantOverride("margin_bottom", 6);
        var titel = new VBoxContainer();
        titel.AddThemeConstantOverride("separation", 1);
        titel.AddChild(_krumen);
        _versionZeile = AppStil.Zeile(Beschriftungen.Einsetzen(Navigation.Fusszeile, Version()), AppStil.Winzig, false, F("muted"));
        titel.AddChild(_versionZeile);
        _krumenRand.AddChild(titel);
        zeile.AddChild(_krumenRand);
        if (_kopfZusatz is not null)
        {
            _zusatzHuelle = new MarginContainer { SizeFlagsVertical = SizeFlags.ShrinkCenter };
            _zusatzHuelle.AddThemeConstantOverride("margin_right", 8);
            _zusatzHuelle.AddChild(_kopfZusatz);
            zeile.AddChild(_zusatzHuelle);
        }
        zeile.AddChild(Symbolknopf(LernSymbol.Satz(Pruefungsteile.Symbole["help"], F("text_dim"), F("accent2"), F("bg"), 24), Navigation.Hilfe, "help"));
        LupeKnopf = Symbolknopf(LernSymbol.Pfad(LernSymbol.Lupe, F("text_dim"), 24), "Suche", "search");
        zeile.AddChild(LupeKnopf);
        // A 1.68.2 (EE-W49 "1:1 wie frueher", Bild alt|neu): am Handy im schmalen Aufbau das X "Programm beenden" oben rechts wie die App
        // (MainView._beendenOben: sichtbar nur am Android-Geraet und nicht breit); es beendet wie der Eintrag der Seitenleiste
        BeendenOben = Symbolknopf(LernSymbol.Pfad(LernSymbol.Schliessen, F("text_dim"), 24), Navigation.ProgrammBeenden, "programm_beenden", melden: false);
        BeendenOben.Visible = false;
        BeendenOben.Pressed += () =>
        {
            Godot.GD.Print("LERNPROBE knopf programm_beenden_oben");
            _beenden?.Invoke();
        };
        zeile.AddChild(BeendenOben);
        zeile.AddChild(new Control { CustomMinimumSize = new Vector2(6, 0) });
        _kopfUnten = new VBoxContainer { Visible = false };
        _kopfUnten.AddThemeConstantOverride("separation", 0);
        stapel.AddChild(_kopfUnten);
        return leiste;
    }

    /// <summary>
    /// Untere Leiste wie die App am Handy (Navigationsleisten.BaueUntereLeiste, Entwurf P12-271): gleich breite Spalten aus
    /// <see cref="Navigation.Handy"/>, Flaeche sidebar, Strich 1 oben in border; je Spalte Rand oben 8 und unten 12, Pille
    /// min(60 x f, 64) x 32 x min(f, 1,5) mit Symbol 24 x min(f, 1,35), Abstand 4 x f, Wort 11 x min(f, 1,5). Gewaehlt (die Seite oder
    /// <see cref="Pruefungsteile.Eltern"/>): Pille in <see cref="Leistenpille"/>, Symbol accent, Wort text; sonst Symbol und Wort muted.
    /// Antippen meldet <see cref="Oeffnen"/> mit der Kennung.
    /// </summary>
    private Control UntereLeiste()
    {
        var f = (float)AppStil.Faktor;
        var leiste = new PanelContainer { Visible = false };
        leiste.AddThemeStyleboxOverride("panel", new StyleBoxFlat { BgColor = F("sidebar"), BorderColor = F("border"), BorderWidthTop = 1 });
        var raster = new HBoxContainer();
        raster.AddThemeConstantOverride("separation", 0);
        leiste.AddChild(raster);
        var wortGroesse = (int)Math.Round(11 * Math.Min(f, 1.5f));
        var symbolGroesse = (int)Math.Round(24 * Math.Min(f, 1.35f));
        foreach (var punkt in Navigation.Handy)
        {
            var k = new Button { AccessibilityName = punkt.Titel, FocusMode = FocusModeEnum.All, SizeFlagsHorizontal = SizeFlags.ExpandFill, CustomMinimumSize = Vector2.Zero };
            AppStil.Flaechen(k, new StyleBoxEmpty());
            var rand = new MarginContainer { MouseFilter = MouseFilterEnum.Ignore };
            rand.AddThemeConstantOverride("margin_top", 8);
            rand.AddThemeConstantOverride("margin_bottom", 12);
            var spalte = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore, SizeFlagsVertical = SizeFlags.ShrinkCenter };
            spalte.AddThemeConstantOverride("separation", (int)Math.Round(4 * f));
            rand.AddChild(spalte);
            var pille = new PanelContainer
            {
                CustomMinimumSize = new Vector2(Math.Min(60 * f, 64), 32 * Math.Min(f, 1.5f)),
                SizeFlagsHorizontal = SizeFlags.ShrinkCenter,
                MouseFilter = MouseFilterEnum.Ignore,
            };
            var form = new StyleBoxFlat { BgColor = Colors.Transparent };
            form.SetCornerRadiusAll(999);
            pille.AddThemeStyleboxOverride("panel", form);
            var symbol = new TextureRect
            {
                CustomMinimumSize = new Vector2(symbolGroesse, symbolGroesse),
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                SizeFlagsHorizontal = SizeFlags.ShrinkCenter,
                SizeFlagsVertical = SizeFlags.ShrinkCenter,
                MouseFilter = MouseFilterEnum.Ignore,
            };
            pille.AddChild(symbol);
            spalte.AddChild(pille);
            // gewaehlt: die App setzt das Wort halbfett, Godot hat nur normal und fett (Abweichung in EE-Abweichungen_Godot.md)
            var wort = new Label { Text = punkt.Titel, HorizontalAlignment = HorizontalAlignment.Center, MouseFilter = MouseFilterEnum.Ignore };
            wort.AddThemeFontSizeOverride("font_size", wortGroesse);
            spalte.AddChild(wort);
            var id = punkt.Id;
            _untenTeile[id] = (form, symbol, wort);
            UntenStil(id, _untenTeile[id], false);
            k.Pressed += () => Oeffnen?.Invoke(id);
            k.AddChild(rand);
            rand.SetAnchorsPreset(LayoutPreset.FullRect);
            rand.MinimumSizeChanged += () => k.CustomMinimumSize = new Vector2(0, rand.GetCombinedMinimumSize().Y);
            k.CustomMinimumSize = new Vector2(0, rand.GetCombinedMinimumSize().Y);
            raster.AddChild(k);
        }
        return leiste;
    }

    /// <summary>Markierung einer Spalte der unteren Leiste wie Navigationsleisten.Markiere der App.</summary>
    private void UntenStil(string id, (StyleBoxFlat Pille, TextureRect Symbol, Label Wort) t, bool aktiv)
    {
        var f = (float)AppStil.Faktor;
        var pilleFarbe = Color.FromHtml(Leistenpille.Farbe(_p));
        var symbolGroesse = (int)Math.Round(24 * Math.Min(f, 1.35f));
        var wortGroesse = (int)Math.Round(11 * Math.Min(f, 1.5f));
        var punkt = Navigation.Handy.First(e => e.Id == id);
        t.Pille.BgColor = aktiv ? pilleFarbe : Colors.Transparent;
        t.Symbol.Texture = LernSymbol.Satz(punkt.Symbol, F(aktiv ? "accent" : "muted"), F("accent2"), aktiv ? pilleFarbe : F("sidebar"), symbolGroesse);
        t.Wort.AddThemeFontOverride("font", AppStil.Schrift(wortGroesse, aktiv));
        t.Wort.AddThemeColorOverride("font_color", F(aktiv ? "text" : "muted"));
    }

    /// <summary>A 1.69.1 (Rueckfall): Strg+F wie in der alten App (MainView: Strg+F zeigt die Suche).</summary>
    public static bool IstSuchTaste(InputEvent e) =>
        e is InputEventKey { Pressed: true, Echo: false, Keycode: Key.F, CtrlPressed: true, AltPressed: false, ShiftPressed: false, MetaPressed: false };

    /// <summary>Die Suche oeffnen wie die Lupe oben.</summary>
    public void SucheOeffnen() => Oeffnen?.Invoke("search");

    private Button Symbolknopf(Texture2D bild, string name, string id, bool melden = true)
    {
        var k = new Button
        {
            Icon = bild,
            ExpandIcon = true,
            IconAlignment = HorizontalAlignment.Center,
            CustomMinimumSize = new Vector2(48, 48),
            SizeFlagsVertical = SizeFlags.ShrinkCenter,
            TooltipText = name,
            AccessibilityName = name,
        };
        var leer = new StyleBoxEmpty();
        leer.SetContentMarginAll(12);
        AppStil.Flaechen(k, leer);
        if (melden)
        {
            k.Pressed += () => Oeffnen?.Invoke(id);
        }
        return k;
    }
}
