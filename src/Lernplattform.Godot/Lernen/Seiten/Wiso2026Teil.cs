using System.Globalization;
using Godot;
using Lernplattform.Core.Design;
using Lernplattform.Core.Pruefung.Wiso2026;
using Lernplattform.Views;

namespace Lernplattform.GodotLernen.Seiten;

/// <summary>
/// U3 (GU 73): Ansicht WiSo im Format 2026 wie Views/Wiso2026Teil der App (Teil-Thread L-D, Bild-OK Nico L-12): Kopf mit Uhr,
/// Abgeben und Abbrechen, Reiter Hinweise | Aufgaben | Lösungsbogen (| Gesetzesauszug | Bild). Breit (ab 1000 x Schriftfaktor, Faktor
/// unter 1,3): links die Aufgabe, rechts der ganze Loesungsbogen; schmal: die Aufgabe, darunter ihre Zeile im Loesungsbogen, der ganze
/// Bogen im Reiter. Texte aus <see cref="Wiso2026Texte"/> (dieselbe Datei wie die App), Ablauf und Bewertung aus dem Core.
/// </summary>
internal sealed class Wiso2026Teil
{
    public const string ReiterHinweise = "hinweise";
    public const string ReiterAufgaben = "aufgaben";
    public const string ReiterBogen = "bogen";
    public const string ReiterAnlage = "anlage";
    public const string ReiterBild = "bild";

    private readonly Palette _p;
    private readonly VBoxContainer _koerper;
    private readonly WisoSatz _satz;
    private readonly WisoBogen _bogen;
    private readonly string _fachrichtung;
    private readonly Dictionary<(int, int), List<LineEdit>> _kaestchen = [];
    private VBoxContainer? _inhalt;
    private Label? _fortschritt;
    private Label? _uhrText;
    private string _reiter = ReiterHinweise;
    private int _aufgabe = 1;

    public Wiso2026Teil(Palette p, VBoxContainer koerper, WisoSatz satz, WisoBogen bogen, string fachrichtung)
    {
        _p = p;
        _koerper = koerper;
        _satz = satz;
        _bogen = bogen;
        _fachrichtung = fachrichtung;
    }

    public bool Bewertet { get; set; }

    /// <summary>Knopf „Abgeben“ (der Ablauf wertet, speichert und zeigt die Auswertung).</summary>
    public event Action<WisoBogen>? Abgegeben;

    /// <summary>Knopf „Abbrechen“ (der Ablauf fragt nach und beendet den Lauf).</summary>
    public event Action? Abgebrochen;

    /// <summary>Jede Aenderung am Bogen (der Ablauf haelt den Laufzustand fest).</summary>
    public event Action<WisoBogen>? Geaendert;

    public string Uhr { get; set; } = "60:00";

    /// <summary>Gezeigter Reiter und Aufgabe (fuer die Proben).</summary>
    public (string Reiter, int Aufgabe) Stelle => (_reiter, _aufgabe);

    /// <summary>Restzeit anzeigen (jede Sekunde), ohne neu zu zeichnen.</summary>
    public void UhrZeigen(string text)
    {
        Uhr = text;
        if (_uhrText is not null && GodotObject.IsInstanceValid(_uhrText))
        {
            _uhrText.Text = text;
        }
    }

    private Color F(string n) => AppStil.F(_p, n);

    private bool ZweiSpalten => AppStil.Faktor < 1.3 && _koerper.Size.X >= EchtFormatTeil.ZweiSpaltenAb * (float)AppStil.Faktor;

    public void Zeigen(string reiter, int aufgabe)
    {
        _reiter = reiter;
        _aufgabe = aufgabe;
        foreach (var c in _koerper.GetChildren())
        {
            _koerper.RemoveChild(c);
            c.QueueFree();
        }
        var kopf = AppStil.Stapel(6);
        _fortschritt = T("", AppStil.Klein, false, F("muted"));
        if (Bewertet)
        {
            var erreicht = _bogen.Erreicht;
            var zeile = new HBoxContainer();
            zeile.AddThemeConstantOverride("separation", 0);
            zeile.AddChild(T(erreicht.ToString(CultureInfo.InvariantCulture), Zahl, true, F("accent")));
            zeile.AddChild(Unten(T("von 100 Punkten · " + Note(erreicht), AppStil.Klein, false, F("muted")), 10, 6));
            kopf.AddChild(zeile);
            kopf.AddChild(T(string.Create(CultureInfo.InvariantCulture,
                $"{_satz.Aufgaben.Count(a => _bogen.Richtig(a.Nummer))} von 30 Aufgaben richtig"), AppStil.Klein, false, F("muted")));
        }
        else
        {
            var uhr = _uhrText = T(Uhr, Zahl, true, F("accent"));
            uhr.AutowrapMode = TextServer.AutowrapMode.Off;
            var uhrZeile = new HBoxContainer();
            uhrZeile.AddThemeConstantOverride("separation", 0);
            uhrZeile.AddChild(uhr);
            var verbleibend = T(Wiso2026Texte.Verbleibend, AppStil.Klein, false, F("muted"));
            verbleibend.AutowrapMode = TextServer.AutowrapMode.Off;
            uhrZeile.AddChild(Unten(verbleibend, 10, 6));
            var uhrRand = new MarginContainer();
            uhrRand.AddThemeConstantOverride("margin_right", 16);
            uhrRand.AddThemeConstantOverride("margin_bottom", 8);
            uhrRand.AddChild(uhrZeile);
            var abgeben = Knopf(Wiso2026Texte.Abgeben, true);
            abgeben.Pressed += () => Abgegeben?.Invoke(_bogen);
            var abbrechen = Knopf(Wiso2026Texte.Abbrechen, false);
            abbrechen.Pressed += () => Abgebrochen?.Invoke();
            var reihe = AppStil.Umbruch(0, 0);
            reihe.AddChild(uhrRand);
            reihe.AddChild(Rand(abgeben));
            reihe.AddChild(Rand(abbrechen));
            kopf.AddChild(reihe);
            kopf.AddChild(_fortschritt);
        }
        _koerper.AddChild(LernTeile.KopfKarte(_p, Wiso2026Texte.Titel, _satz.Firma, kopf));
        var reiterListe = new List<(string, string)>
        {
            (ReiterHinweise, Wiso2026Texte.Hinweise), (ReiterAufgaben, Wiso2026Texte.Aufgaben),
            (ReiterBogen, Bewertet ? Wiso2026Texte.Auswertung : Wiso2026Texte.Bogen),
        };
        if (_satz.Anlagen.Count > 0)
        {
            reiterListe.Add((ReiterAnlage, Wiso2026Texte.Anlage));
        }
        if (_satz.Bild is not null)
        {
            reiterListe.Add((ReiterBild, Wiso2026Texte.Bild));
        }
        _koerper.AddChild(new PillenReihe(_p, reiterListe, _reiter, w => Callable.From(() => Zeigen(w, _aufgabe)).CallDeferred()));
        _inhalt = AppStil.Stapel(14);
        _koerper.AddChild(_inhalt);
        Malen();
    }

    /// <summary>Schriftstufe "Zahl" der App (30 bei Normal).</summary>
    private const int Zahl = 30;

    /// <summary>Weisung L-13: die Note kommt nur aus einer Stelle (Trainer.Note, IHK-Schluessel).</summary>
    private static string Note(int p) => "Note " + Core.Lernen.Trainer.Note(p);

    private void Malen()
    {
        _kaestchen.Clear();
        switch (_reiter)
        {
            case ReiterHinweise:
                var h = AppStil.Stapel(6);
                foreach (var z in Wiso2026Texte.HinweisZeilen)
                {
                    h.AddChild(Lern("• " + z, AppStil.Normal, false, "text_soft"));
                }
                var t = AppStil.Stapel(8);
                foreach (var z in _satz.Ausgangssituation)
                {
                    t.AddChild(Lern(z, AppStil.Normal, false, "text_soft"));
                }
                _inhalt!.AddChild(LernTeile.KopfKarte(_p, Wiso2026Texte.Hinweise, "Fachrichtung " + _fachrichtung, h));
                _inhalt.AddChild(LernTeile.KopfKarte(_p, "Ausgangssituation", _satz.Firma, t));
                break;
            case ReiterAnlage:
                foreach (var a in _satz.Anlagen)
                {
                    var p = AppStil.Stapel(8);
                    foreach (var z in a.Zeilen)
                    {
                        p.AddChild(Lern(z, AppStil.Normal, false, "text_soft"));
                    }
                    _inhalt!.AddChild(LernTeile.KopfKarte(_p, a.Titel, "Anlage", p, "cyan"));
                }
                break;
            case ReiterBild when _satz.Bild is { } bild:
                _inhalt!.AddChild(LernTeile.KopfKarte(_p, bild.Titel, Wiso2026Texte.Bild, Wiso2026Bild.Zeichnen(_p, bild), "cyan"));
                break;
            case ReiterBogen:
                _inhalt!.AddChild(BogenKarte(ZweiSpalten ? 3 : 1));
                break;
            default:
                _inhalt!.AddChild(Nummernleiste());
                var aufgabe = AufgabeTeil();
                if (ZweiSpalten)
                {
                    // Grid "13*,14,7*" der App
                    var spalten = new HBoxContainer();
                    spalten.AddThemeConstantOverride("separation", 14);
                    aufgabe.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
                    aufgabe.SizeFlagsStretchRatio = 13;
                    var rechts = BogenKarte(1);
                    rechts.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
                    rechts.SizeFlagsVertical = Control.SizeFlags.ShrinkBegin;
                    rechts.SizeFlagsStretchRatio = 7;
                    spalten.AddChild(aufgabe);
                    spalten.AddChild(rechts);
                    _inhalt.AddChild(spalten);
                }
                else
                {
                    _inhalt.AddChild(aufgabe);
                }
                break;
        }
        Fortschritt();
    }

    private void Fortschritt()
    {
        if (_fortschritt is not null && GodotObject.IsInstanceValid(_fortschritt))
        {
            _fortschritt.Text = string.Format(CultureInfo.InvariantCulture, Wiso2026Texte.Fortschritt, _bogen.AusgefuellteZeilen);
        }
    }

    // -- Nummernleiste: 30 kleine Felder, ausgefuellte gefuellt, die aktuelle mit Rand -------------------------------

    private HFlowContainer Nummernleiste()
    {
        var leiste = AppStil.Umbruch(0, 0);
        foreach (var a in _satz.Aufgaben)
        {
            var nr = a.Nummer;
            var aktiv = nr == _aufgabe;
            var voll = _bogen.Ausgefuellt(nr);
            var feld = new Button
            {
                Text = nr.ToString(CultureInfo.InvariantCulture),
                CustomMinimumSize = new Vector2(36, 32),
                AccessibilityName = string.Format(CultureInfo.InvariantCulture, Wiso2026Texte.AufgabeTitel, nr),
                MouseDefaultCursorShape = Control.CursorShape.PointingHand,
            };
            AppStil.Schrift(feld, AppStil.Klein, aktiv);
            string flaeche, rand;
            if (Bewertet)
            {
                flaeche = "card_alt";
                rand = _bogen.Richtig(nr) ? "green" : "red";
            }
            else
            {
                flaeche = voll ? "card_hi" : "card_alt";
                rand = voll ? "accent" : "border";
            }
            AppStil.Flaechen(feld, AppStil.Kasten(aktiv ? Colors.Transparent : F(flaeche), F(rand), 1, 8, 0, 0));
            AppStil.SchriftFarbe(feld, F(aktiv ? "on_accent" : voll || Bewertet ? "text" : "text_dim"));
            if (aktiv)
            {
                var v = new Verlauf(_p.Verlaeufe["primary"], waagerecht: false, ecke: 8) { ShowBehindParent = true, MouseFilter = Control.MouseFilterEnum.Ignore };
                feld.AddChild(v);
                v.SetAnchorsPreset(Control.LayoutPreset.FullRect);
            }
            feld.Pressed += () => Callable.From(() => Zeigen(ReiterAufgaben, nr)).CallDeferred();
            var m = new MarginContainer();
            m.AddThemeConstantOverride("margin_right", 6);
            m.AddThemeConstantOverride("margin_bottom", 6);
            m.AddChild(feld);
            leiste.AddChild(m);
        }
        return leiste;
    }

    // -- Aufgabe -------------------------------------------------------------------------------------------------------

    private VBoxContainer AufgabeTeil()
    {
        var a = _satz.Aufgaben[_aufgabe - 1];
        var spalte = AppStil.Stapel(14);
        if (a.Situation is { } s)
        {
            var sit = _satz.Situationen[s];
            var p = AppStil.Stapel(6);
            foreach (var z in sit.Text)
            {
                p.AddChild(Lern(z, AppStil.Normal, false, "text_soft"));
            }
            spalte.AddChild(LernTeile.KopfKarte(_p, sit.Titel, null, p, "cyan"));
        }
        var inhalt = AppStil.Stapel(10);
        inhalt.AddChild(Fett(a.Text));
        switch (a.Form)
        {
            case WisoForm.EineAusFuenf:
            case WisoForm.ZweiAusSechs:
                for (var i = 0; i < a.Optionen.Count; i++)
                {
                    inhalt.AddChild(OptionZeile(a, i + 1));
                }
                break;
            case WisoForm.Reihenfolge:
                for (var i = 0; i < a.Schritte.Count; i++)
                {
                    inhalt.AddChild(KaestchenZeile(a, i, a.Schritte[i]));
                }
                break;
            case WisoForm.Zuordnung:
                var begriffe = AppStil.Stapel(4);
                begriffe.AddChild(LernTeile.Beschriftung(Wiso2026Texte.Begriffe, _p));
                for (var i = 0; i < a.Begriffe.Count; i++)
                {
                    begriffe.AddChild(Lern((i + 1).ToString(CultureInfo.InvariantCulture) + "  " + a.Begriffe[i], AppStil.Normal, false, "text"));
                }
                inhalt.AddChild(Zeile(begriffe));
                for (var i = 0; i < a.Faelle.Count; i++)
                {
                    inhalt.AddChild(KaestchenZeile(a, i, a.Faelle[i]));
                }
                break;
            default:
                inhalt.AddChild(LernTeile.Beschriftung(Wiso2026Texte.Ergebnis, _p));
                inhalt.AddChild(BetragKaestchen(a));
                break;
        }
        spalte.AddChild(LernTeile.KopfKarte(_p, string.Format(CultureInfo.InvariantCulture, Wiso2026Texte.AufgabeTitel, a.Nummer),
            Wiso2026Texte.Punkte(a.Punkte) + " · " + Wiso2026Texte.Form(a.Form), inhalt));
        if (!ZweiSpalten)
        {
            spalte.AddChild(LernTeile.KopfKarte(_p, Wiso2026Texte.EintragTitel,
                string.Format(CultureInfo.InvariantCulture, Wiso2026Texte.AufgabeTitel, a.Nummer), BogenZeile(a, mitNummer: false)));
        }
        var nav = AppStil.Umbruch(0, 0);
        if (a.Nummer > 1)
        {
            var z = Knopf(string.Format(CultureInfo.InvariantCulture, Wiso2026Texte.Zurueck, a.Nummer - 1), false);
            z.Pressed += () => Callable.From(() => Zeigen(ReiterAufgaben, a.Nummer - 1)).CallDeferred();
            nav.AddChild(Rand(z));
        }
        if (a.Nummer < _satz.Aufgaben.Count)
        {
            var w = Knopf(string.Format(CultureInfo.InvariantCulture, Wiso2026Texte.Weiter, a.Nummer + 1), true);
            w.Pressed += () => Callable.From(() => Zeigen(ReiterAufgaben, a.Nummer + 1)).CallDeferred();
            nav.AddChild(Rand(w));
        }
        spalte.AddChild(nav);
        return spalte;
    }

    /// <summary>Text mit **fett** markierten Stellen (hervorgehobene Verneinung wie im Heft: fett und unterstrichen).</summary>
    private RichTextLabel Fett(string text)
    {
        var (normal, zeile) = AppStil.SchriftRichText(AppStil.Normal, false);
        var (fett, _) = AppStil.SchriftRichText(AppStil.Normal, true);
        var r = new RichTextLabel
        {
            FitContent = true,
            BbcodeEnabled = true,
            ScrollActive = false,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
        };
        r.AddThemeFontOverride("normal_font", normal);
        r.AddThemeFontOverride("bold_font", fett);
        r.AddThemeFontSizeOverride("normal_font_size", AppStil.G(AppStil.Normal));
        r.AddThemeFontSizeOverride("bold_font_size", AppStil.G(AppStil.Normal));
        r.AddThemeConstantOverride("line_separation", zeile);
        r.AddThemeColorOverride("default_color", F("text"));
        var teile = text.Split("**");
        var b = new System.Text.StringBuilder();
        for (var i = 0; i < teile.Length; i++)
        {
            var stueck = teile[i].Replace("[", "[lb]", StringComparison.Ordinal);
            b.Append(i % 2 == 1 && stueck.Length > 0 ? "[b][u]" + stueck + "[/u][/b]" : stueck);
        }
        r.Text = b.ToString();
        return r;
    }

    private PanelContainer OptionZeile(WisoAufgabe a, int option)
    {
        var gewaehlt = _bogen.Gewaehlt(a.Nummer, option);
        var ziffer = new PanelContainer { CustomMinimumSize = new Vector2(30, 30), SizeFlagsVertical = Control.SizeFlags.ShrinkBegin };
        ziffer.AddThemeStyleboxOverride("panel", AppStil.Kasten(gewaehlt ? Colors.Transparent : F("card"), F(gewaehlt ? "accent" : "border_hi"), 1, 8, 0, 0));
        if (gewaehlt)
        {
            var v = new Verlauf(_p.Verlaeufe["primary"], waagerecht: false, ecke: 8) { ShowBehindParent = true, MouseFilter = Control.MouseFilterEnum.Ignore };
            ziffer.AddChild(v);
        }
        var zahl = T(option.ToString(CultureInfo.InvariantCulture), AppStil.Normal, true, F(gewaehlt ? "on_accent" : "text"));
        zahl.HorizontalAlignment = HorizontalAlignment.Center;
        zahl.VerticalAlignment = VerticalAlignment.Center;
        ziffer.AddChild(zahl);
        var text = Lern(a.Optionen[option - 1], AppStil.Normal, gewaehlt, "text_soft");
        text.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        var reihe = new HBoxContainer();
        reihe.AddThemeConstantOverride("separation", 0);
        reihe.AddChild(ziffer);
        reihe.AddChild(Innen(text, 12, 4));
        var randFarbe = gewaehlt ? "accent" : "border";
        if (Bewertet)
        {
            var richtig = a.Loesung.Contains(option);
            if (richtig || gewaehlt)
            {
                randFarbe = richtig ? "green" : "red";
            }
        }
        var rahmen = new PanelContainer { MouseDefaultCursorShape = Control.CursorShape.PointingHand };
        rahmen.AddThemeStyleboxOverride("panel", AppStil.Kasten(F("card_alt"), F(randFarbe), gewaehlt ? 2 : 1, 12, 10, 8));
        rahmen.AddChild(reihe);
        if (!Bewertet)
        {
            void Waehlen()
            {
                _bogen.Waehlen(a.Nummer, option);
                Geaendert?.Invoke(_bogen);
                Callable.From(() => Zeigen(ReiterAufgaben, a.Nummer)).CallDeferred();
            }
            rahmen.GuiInput += e =>
            {
                if (FingerWischen.Tippen(e))   // EE-W52: Wischen ist kein Tippen
                {
                    Waehlen();
                }
            };
            // A 1.69.1 (EE-W62k): Controller und Tastatur wie ein Knopf (vorher ohne Fokus, nur Maus und Finger)
            Klickflaeche.Bedienbar(rahmen, _p, 12, Waehlen);
        }
        return rahmen;
    }

    private PanelContainer KaestchenZeile(WisoAufgabe a, int i, string text)
    {
        var buchstabe = ((char)('a' + i)).ToString();
        var t = Lern(buchstabe + ")  " + text, AppStil.Normal, false, "text_soft");
        t.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        var reihe = new HBoxContainer();
        reihe.AddThemeConstantOverride("separation", 0);
        var k = Kaestchen(a, i);
        k.SizeFlagsVertical = Control.SizeFlags.ShrinkBegin;
        reihe.AddChild(k);
        reihe.AddChild(Innen(t, 12, 4));
        return Zeile(reihe);
    }

    private HBoxContainer BetragKaestchen(WisoAufgabe a)
    {
        var reihe = new HBoxContainer();
        reihe.AddThemeConstantOverride("separation", 4);
        for (var i = 0; i < a.Kaestchen; i++)
        {
            if (i == a.VorKomma && a.NachKomma > 0)
            {
                reihe.AddChild(Unten(T(",", AppStil.Gross, true, F("text")), 0, 0));
            }
            reihe.AddChild(Kaestchen(a, i));
        }
        reihe.AddChild(Unten(T(a.Einheit, AppStil.Normal, true, F("text")), 6, 6));
        return reihe;
    }

    // -- Loesungsbogen -------------------------------------------------------------------------------------------------

    private PanelContainer BogenKarte(int spalten)
    {
        var raster = new HBoxContainer();
        raster.AddThemeConstantOverride("separation", 28);
        var proSpalte = (_satz.Aufgaben.Count + spalten - 1) / spalten;
        for (var s = 0; s < spalten; s++)
        {
            var liste = AppStil.Stapel(4);
            liste.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            foreach (var a in _satz.Aufgaben.Skip(s * proSpalte).Take(proSpalte))
            {
                liste.AddChild(BogenZeile(a, mitNummer: true));
            }
            raster.AddChild(liste);
        }
        return LernTeile.KopfKarte(_p, Bewertet ? Wiso2026Texte.Auswertung : Wiso2026Texte.Bogen, "Fachrichtung " + _fachrichtung, raster);
    }

    private Control BogenZeile(WisoAufgabe a, bool mitNummer)
    {
        var aktiv = mitNummer && a.Nummer == _aufgabe && _reiter == ReiterAufgaben;
        var reihe = new HBoxContainer();
        reihe.AddThemeConstantOverride("separation", 4);
        if (mitNummer)
        {
            var nr = T(a.Nummer.ToString(CultureInfo.InvariantCulture), AppStil.Klein, true, F(aktiv ? "accent" : "text_dim"));
            nr.CustomMinimumSize = new Vector2(28, 0);
            nr.HorizontalAlignment = HorizontalAlignment.Right;
            nr.VerticalAlignment = VerticalAlignment.Center;
            var m = new MarginContainer();
            m.AddThemeConstantOverride("margin_right", 8);
            m.AddChild(nr);
            reihe.AddChild(m);
        }
        for (var i = 0; i < a.Kaestchen; i++)
        {
            if (a.Form == WisoForm.Rechnung && i == a.VorKomma && a.NachKomma > 0)
            {
                var komma = T(",", AppStil.Normal, true, F("text"));
                komma.SizeFlagsVertical = Control.SizeFlags.ShrinkEnd;
                reihe.AddChild(komma);
            }
            var spalte = AppStil.Stapel(0);
            spalte.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
            if (a.Form is WisoForm.Reihenfolge or WisoForm.Zuordnung)
            {
                var b = T(((char)('a' + i)).ToString(), AppStil.Winzig, false, F("muted"));
                b.HorizontalAlignment = HorizontalAlignment.Center;
                spalte.AddChild(b);
            }
            spalte.AddChild(Kaestchen(a, i, klein: mitNummer));
            reihe.AddChild(spalte);
        }
        if (a.Form == WisoForm.Rechnung)
        {
            var einheit = T(a.Einheit, AppStil.Normal, true, F("text"));
            einheit.VerticalAlignment = VerticalAlignment.Center;
            reihe.AddChild(Innen(einheit, 4, 0));
        }
        Control zeile = reihe;
        if (Bewertet)
        {
            var richtig = _bogen.Richtig(a.Nummer);
            var leer = !_bogen.Ausgefuellt(a.Nummer);
            var soll = a.Form == WisoForm.Rechnung ? a.LoesungBetrag + " " + a.Einheit : string.Join(" ", a.Soll);
            var urteil = Lern(richtig ? "✓ " + Wiso2026Texte.Richtig + " · " + Wiso2026Texte.Punkte(a.Punkte)
                : "✗ " + (leer ? Wiso2026Texte.Leer : Wiso2026Texte.Falsch) + ": " + soll, AppStil.Winzig, true, richtig ? "green" : "red");
            var m = new MarginContainer();
            m.AddThemeConstantOverride("margin_left", mitNummer ? 40 : 0);
            m.AddThemeConstantOverride("margin_top", 2);
            m.AddChild(urteil);
            var stapel = AppStil.Stapel(0);
            stapel.AddChild(reihe);
            stapel.AddChild(m);
            zeile = stapel;
        }
        var rahmen = new PanelContainer();
        rahmen.AddThemeStyleboxOverride("panel", AppStil.Kasten(aktiv ? F("card_alt") : Colors.Transparent, aktiv ? F("accent") : Colors.Transparent,
            aktiv ? 2 : 0, 8, 4, 3));
        rahmen.AddChild(zeile);
        if (mitNummer && !Bewertet)
        {
            // die Kaestchen fangen ihren Klick selbst (TextBox der App: e.Source is TextBox)
            rahmen.GuiInput += e =>
            {
                if (FingerWischen.Tippen(e))   // EE-W52: Wischen ist kein Tippen
                {
                    Callable.From(() => Zeigen(ReiterAufgaben, a.Nummer)).CallDeferred();
                }
            };
        }
        return rahmen;
    }

    /// <summary>Ein Kaestchen fuer eine Ziffer. Aufgabe und Bogen zeigen dasselbe Feld des <see cref="WisoBogen"/>.</summary>
    private Control Kaestchen(WisoAufgabe a, int i, bool klein = false)
    {
        var wert = _bogen.Zeile(a.Nummer)[i];
        var groesse = klein ? 26 : 34;
        if (Bewertet)
        {
            var ok = a.Form switch
            {
                WisoForm.ZweiAusSechs => a.Soll.Contains(wert),
                WisoForm.Rechnung => _bogen.Richtig(a.Nummer),
                _ => a.Soll[i] == wert,
            };
            var kasten = new PanelContainer { CustomMinimumSize = new Vector2(groesse, groesse) };
            kasten.AddThemeStyleboxOverride("panel", AppStil.Kasten(F("card"), F(ok ? "green" : "red"), 2, 4, 0, 0));
            var z = T(wert, AppStil.Normal, true, F("text"));
            z.HorizontalAlignment = HorizontalAlignment.Center;
            z.VerticalAlignment = VerticalAlignment.Center;
            kasten.AddChild(z);
            return kasten;
        }
        var feld = new LineEdit
        {
            Text = wert,
            MaxLength = 1,
            CustomMinimumSize = new Vector2(groesse, groesse),
            Alignment = HorizontalAlignment.Center,
            AccessibilityName = string.Format(CultureInfo.InvariantCulture, "Aufgabe {0}, Kästchen {1}", a.Nummer, i + 1),
            SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin,
            ExpandToTextLength = false,
        };
        AppStil.Schrift(feld, AppStil.Normal, true);
        feld.AddThemeConstantOverride("minimum_character_width", 0);   // sonst ist das Feld breiter als das Kaestchen der App
        feld.AddThemeColorOverride("font_color", F("text"));
        void Rand(string farbe)
        {
            var s = AppStil.Kasten(F("card"), F(farbe), 2, 4, 0, 0);
            feld.AddThemeStyleboxOverride("normal", s);
            feld.AddThemeStyleboxOverride("focus", AppStil.Kasten(F("card"), F("accent"), 2, 4, 0, 0));
            feld.AddThemeStyleboxOverride("read_only", s);
        }
        Rand(wert.Length > 0 ? "accent" : "border_hi");
        if (!_kaestchen.TryGetValue((a.Nummer, i), out var gleiche))
        {
            _kaestchen[(a.Nummer, i)] = gleiche = [];
        }
        gleiche.Add(feld);
        feld.TextChanged += neu =>
        {
            _bogen.Setzen(a.Nummer, i, neu);
            var jetzt = _bogen.Zeile(a.Nummer)[i];
            if (neu != jetzt)
            {
                feld.Text = jetzt;
                feld.CaretColumn = jetzt.Length;
            }
            Rand(jetzt.Length > 0 ? "accent" : "border_hi");
            foreach (var andere in _kaestchen[(a.Nummer, i)].Where(x => x != feld && GodotObject.IsInstanceValid(x) && x.Text != jetzt))
            {
                andere.Text = jetzt;
            }
            Fortschritt();
            Geaendert?.Invoke(_bogen);
        };
        return feld;
    }

    // -- Bausteine -----------------------------------------------------------------------------------------------------

    /// <summary>Kurzer Text ohne Umbruch (in Zeilen und Umbruch-Reihen hat ein umbrechendes Label keine Mindestbreite).</summary>
    private static Label T(string text, int groesse, bool fett, Color farbe)
    {
        var l = AppStil.Text(text, groesse, fett, farbe);
        l.AutowrapMode = TextServer.AutowrapMode.Off;
        return l;
    }

    private LernText Lern(string text, int groesse, bool fett, string farbe) => new(text, groesse, fett, F(farbe));

    private Button Knopf(string text, bool betont)
    {
        var k = LernTeile.Knopf(text, betont, _p);
        k.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin;
        return k;
    }

    /// <summary>Rand 0,0,8,8 der App-Knoepfe in einer Umbruch-Reihe.</summary>
    private static MarginContainer Rand(Control k)
    {
        var m = new MarginContainer { SizeFlagsVertical = Control.SizeFlags.ShrinkBegin };
        m.AddThemeConstantOverride("margin_right", 8);
        m.AddThemeConstantOverride("margin_bottom", 8);
        m.AddChild(k);
        return m;
    }

    /// <summary>Kasten der App (Zeile): card_alt, Rand 1 border, Ecken 12, innen 12/8.</summary>
    private PanelContainer Zeile(Control inhalt)
    {
        var k = new PanelContainer();
        k.AddThemeStyleboxOverride("panel", AppStil.Kasten(F("card_alt"), F("border"), 1, 12, 12, 8));
        k.AddChild(inhalt);
        return k;
    }

    /// <summary>Abstand links und oben (Margin der App).</summary>
    private static MarginContainer Innen(Control c, int links, int oben)
    {
        var m = new MarginContainer { SizeFlagsHorizontal = c.SizeFlagsHorizontal };
        m.AddThemeConstantOverride("margin_left", links);
        m.AddThemeConstantOverride("margin_top", oben);
        m.AddChild(c);
        return m;
    }

    /// <summary>Abstand der App: links und unten, unten ausgerichtet.</summary>
    private static MarginContainer Unten(Control c, int links, int unten)
    {
        var m = new MarginContainer { SizeFlagsVertical = Control.SizeFlags.ShrinkEnd };
        m.AddThemeConstantOverride("margin_left", links);
        m.AddThemeConstantOverride("margin_bottom", unten);
        m.AddChild(c);
        return m;
    }
}
