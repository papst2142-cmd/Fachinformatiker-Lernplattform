using System.Globalization;
using Godot;
using Lernplattform.Core.Design;
using Lernplattform.Core.Rechner;
using Lernplattform.Core.Texte;
using Lernplattform.Programm;
using static Lernplattform.Core.Texte.RechnerTexte;

namespace Lernplattform.GodotLernen.Seiten;

/// <summary>
/// U2 (GU 69): Reiter "Trainer" der Rechner-Seite wie Views/RechenTrainerTeil der App: Karte "Rechen-Trainer" (Bereich, Aufgabenart,
/// Schwierigkeit, "Runde starten", Statistikzeile) und Karte "Aufgabe" (Kopf, Aufgabentext, Felder mit Rueckmeldung, Rechenweg im
/// Ergebniskasten, Knopf und Zaehler). Der Ablauf (Speichern, Statistik, Zustaende) steht im Core (<see cref="RechenTrainerAblauf"/>)
/// und schreibt ueber denselben Lernstand wie die App (<see cref="Zustand.Schreiber"/>). Der Knopf ist ohne Runde gesperrt.
/// </summary>
internal sealed partial class RechenTrainerTeil : VBoxContainer
{
    private readonly Palette _p;
    private readonly Func<bool> _schmal;
    private readonly PillenReihe _bereich;
    private readonly Dictionary<string, PillenReihe> _arten = new(StringComparer.Ordinal);
    private readonly PillenReihe _stufen;
    private readonly Label _statistik;
    private readonly Label _kopf;
    private readonly Label _aufgabe;
    private readonly VBoxContainer _felder = AppStil.Stapel(10);
    private readonly Label _rueckmeldung;
    private readonly Ergebniskasten _rechenweg;
    private readonly Fehlerhinweis _fehler;
    private readonly Button _knopf;
    private readonly Label _zaehler;
    private readonly Dictionary<string, LineEdit> _eingaben = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Label> _marken = new(StringComparer.Ordinal);
    private RechenTrainerAblauf? _ablauf;

    public RechenTrainerTeil(Palette p, Func<bool> schmal)
    {
        (_p, _schmal) = (p, schmal);
        AddThemeConstantOverride("separation", 14);
        _statistik = AppStil.Text("", AppStil.Klein, false, AppStil.F(p, "muted"));
        _kopf = RechnerTeile.Unterschrift("", p);
        _aufgabe = AppStil.Text("", AppStil.Mittel, true, AppStil.F(p, "text_soft"));
        _rueckmeldung = AppStil.Text("", AppStil.Normal, true, AppStil.F(p, "text"));
        _rueckmeldung.AccessibilityLive = AccessibilityServer.AccessibilityLiveMode.Polite;   // Phase 11 W2: wird vorgelesen
        _rechenweg = new Ergebniskasten(p) { Visible = false };
        _fehler = new Fehlerhinweis(p);
        _zaehler = AppStil.Text("", AppStil.Klein, false, AppStil.F(p, "muted"));
        foreach (var (wert, _, arten) in RechenTrainer.Bereiche)
        {
            _arten[wert] = new PillenReihe(p, arten, arten[0].Art, art => _ablauf?.SetzeArt(art)) { Visible = wert == RechenTrainer.Bereiche[0].Wert };
        }
        _bereich = new PillenReihe(p, RechenTrainer.Bereiche.Select(b => (b.Wert, b.Name)), RechenTrainer.Bereiche[0].Wert, BereichWechseln);
        _stufen = new PillenReihe(p, RechenTrainer.Stufen.Select(s => (s.Stufe.ToString(CultureInfo.InvariantCulture), s.Name)),
            RechenTrainer.Stufen[0].Stufe.ToString(CultureInfo.InvariantCulture),
            stufe => _ablauf?.SetzeStufe(int.Parse(stufe, CultureInfo.InvariantCulture)));
        var einstellung = AppStil.Stapel(8);
        einstellung.AddChild(LernTeile.Beschriftung(TrainerBereich, p));
        einstellung.AddChild(_bereich);
        einstellung.AddChild(RechnerTeile.Oben(LernTeile.Beschriftung(TrainerArt, p), 6));
        foreach (var bereich in (string[])["netzwerk", "daten", "wiso"])
        {
            einstellung.AddChild(_arten[bereich]);
        }
        einstellung.AddChild(RechnerTeile.Oben(LernTeile.Beschriftung(TrainerStufe, p), 6));
        einstellung.AddChild(_stufen);
        var startZeile = AppStil.Umbruch(0, 0);
        startZeile.AddChild(RechnerTeile.Knopf(p, RundeStarten, Starten));
        var statistikRand = new MarginContainer();
        statistikRand.AddThemeConstantOverride("margin_bottom", 8);
        _statistik.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        statistikRand.AddChild(_statistik);
        startZeile.AddChild(statistikRand);
        einstellung.AddChild(startZeile);

        _knopf = RechnerTeile.KnopfNackt(p, Pruefen, Druecken);
        var aufgabe = AppStil.Stapel(12);
        aufgabe.AddChild(_aufgabe);
        aufgabe.AddChild(_felder);
        aufgabe.AddChild(_fehler);
        aufgabe.AddChild(_rueckmeldung);
        aufgabe.AddChild(_rechenweg);
        var knopfZeile = AppStil.Umbruch(0, 0);
        knopfZeile.AddChild(RechnerTeile.Rand(_knopf));
        var zaehlerRand = new MarginContainer();
        zaehlerRand.AddThemeConstantOverride("margin_left", 8);
        zaehlerRand.AddThemeConstantOverride("margin_bottom", 8);
        _zaehler.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        zaehlerRand.AddChild(_zaehler);
        knopfZeile.AddChild(zaehlerRand);
        aufgabe.AddChild(knopfZeile);
        AddChild(RechnerTeile.Karte(p, RechenTrainer.Titel, "accent", RechnerTeile.Unterschrift(TrainerUnter, p), einstellung));
        AddChild(RechnerTeile.Karte(p, RechnerTexte.Aufgabe, "purple", _kopf, aufgabe));
        Anzeigen();
    }

    /// <summary>Reiter "Trainer" wird gezeigt: beim ersten Mal Ablauf anlegen und Statistik lesen.</summary>
    public void Gezeigt()
    {
        if (_ablauf is null)
        {
            _ablauf = new RechenTrainerAblauf(Zustand.Schreiber);
            _ablauf.SetzeArt(GewaehlteArt);
            _ablauf.SetzeStufe(int.Parse(_stufen.Wert, CultureInfo.InvariantCulture));
            // L10 (Abgleich nach dem Lernen) haengt die App an AbgleichDienst.NachDemLernen; der Abgleich im Godot-Teil kommt mit U4
        }
        _ablauf.ErstesZeigen();
        Anzeigen();
    }

    private string GewaehlteArt => _arten[_bereich.Wert].Wert;

    private void BereichWechseln(string bereich)
    {
        foreach (var (wert, pillen) in _arten)
        {
            pillen.Visible = wert == bereich;
        }
        _ablauf?.SetzeArt(GewaehlteArt);
    }

    private void Starten()
    {
        Gezeigt();
        _ablauf!.RundeStarten();
        FelderBauen();
        Anzeigen();
        if (_eingaben.Count > 0)
        {
            _eingaben.Values.First().CallDeferred(Control.MethodName.GrabFocus);
        }
    }

    private void Druecken()
    {
        if (_ablauf is null)
        {
            return;
        }
        var antworten = _eingaben.ToDictionary(e => e.Key, e => e.Value.Text, StringComparer.Ordinal);
        var vorher = _ablauf.Zustand;
        var pruefung = _ablauf.Druecken(antworten, _schmal());
        if (pruefung is not null)
        {
            MarkenSetzen(pruefung);
        }
        else if (vorher == TrainerZustand.Geprueft)
        {
            FelderBauen();
        }
        Anzeigen();
    }

    private void MarkenSetzen(TrainerPruefung pruefung)
    {
        foreach (var marke in pruefung.Marken)
        {
            var text = _marken[marke.Schluessel];
            text.Text = marke.Text;
            text.AddThemeColorOverride("font_color", AppStil.F(_p, marke.Richtig ? "green" : "red"));
            text.Visible = true;
        }
        _rechenweg.Setzen(pruefung.Rechenweg);
    }

    private void FelderBauen()
    {
        foreach (var k in _felder.GetChildren())
        {
            k.QueueFree();
        }
        _eingaben.Clear();
        _marken.Clear();
        if (_ablauf?.Aufgabe is not { } aufgabe)
        {
            return;
        }
        foreach (var (schluessel, beschriftung) in aufgabe.Felder)
        {
            var feld = RechnerTeile.Feld(_p, "", beschriftung, breite: 260);
            feld.TextSubmitted += _ => Druecken();
            var marke = AppStil.Text("", AppStil.Klein, true, AppStil.F(_p, "muted"));
            marke.Visible = false;
            _eingaben[schluessel] = feld;
            _marken[schluessel] = marke;
            var zeile = RechnerTeile.Zeile(_p, beschriftung, feld);
            zeile.Hoechst = 560;
            var stapel = AppStil.Stapel(4);
            stapel.AddChild(zeile);
            stapel.AddChild(marke);
            _felder.AddChild(stapel);
        }
    }

    private void Anzeigen()
    {
        var a = _ablauf;
        _statistik.Text = a?.Statistik ?? "";
        _statistik.Visible = _statistik.Text.Length > 0;
        _kopf.Text = a?.Kopf ?? "";
        _kopf.Visible = _kopf.Text.Length > 0;
        // FW7 (Sammelliste 40): Einheit bleibt in der Anzeige bei ihrer Zahl ("50 %")
        _aufgabe.Text = Zahlbindung.Binden(a?.AufgabeText ?? Beschriftungen.Einsetzen(TrainerStart, RechenTrainer.Runde));
        _rueckmeldung.Text = Zahlbindung.Binden(a?.Rueckmeldung ?? "");
        _rueckmeldung.Visible = _rueckmeldung.Text.Length > 0;
        var zustand = a?.Zustand ?? TrainerZustand.KeineRunde;
        _rueckmeldung.AddThemeColorOverride("font_color", AppStil.F(_p, zustand switch
        {
            TrainerZustand.Geprueft => a!.Pruefung!.AllesRichtig ? "green" : "yellow",
            TrainerZustand.Beendet => "text_dim",
            _ => "text",
        }));
        _rechenweg.Visible = zustand == TrainerZustand.Geprueft;
        _fehler.Zeigen(zustand == TrainerZustand.Offen ? a?.Eingabefehler : null);
        if (zustand != TrainerZustand.Offen && zustand != TrainerZustand.Geprueft)
        {
            foreach (var k in _felder.GetChildren())
            {
                k.QueueFree();
            }
            _eingaben.Clear();
            _marken.Clear();
        }
        _knopf.Text = a?.Knopf ?? Pruefen;
        _knopf.AccessibilityName = _knopf.Text;
        _knopf.Disabled = !(a?.KnopfAktiv ?? false);
        _zaehler.Text = a?.Zaehler ?? "";
    }
}

/// <summary>
/// Bild des USV-Rechners wie Views/UsvBildAnzeige der App: Last -> USV -> Akku als Kaesten (nebeneinander, solange jeder mindestens
/// 170 x Schriftfaktor breit ist, sonst untereinander), in der USV die Auslastung mit Strich bei der Grenze, darunter die Laufzeit als
/// Balken mit Namen und Minuten, unten die Empfehlung. Daten: Core Usv.Berechnen().Bild; Vorlesetext ups_picture_summary.
/// </summary>
internal sealed partial class UsvBildAnzeige : VBoxContainer
{
    private static readonly IReadOnlyDictionary<string, string> Balkenfarben = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["ziel"] = "accent", ["neu"] = "purple", ["ok"] = "green", ["knapp"] = "red",
    };

    private readonly Palette _p;

    public UsvBildAnzeige(Palette p)
    {
        _p = p;
        AddThemeConstantOverride("separation", 6);
    }

    public void Setzen(UsvBild? bild)
    {
        foreach (var k in GetChildren())
        {
            k.QueueFree();
        }
        AccessibilityName = bild is null ? "" : Usv.Vorlesetext(bild);
        if (bild is null)
        {
            return;
        }
        var reihe = new KastenReihe(_p);
        var kaesten = new (string Titel, string Wert, string Detail, string Farbe, double? Anteil)[]
        {
            (RechnerTexte.BildLast, bild.Last, bild.LastDetail, "accent", null),
            (RechnerTexte.BildUsv, bild.Usv, bild.UsvDetail, "purple", bild.Auslastung),
            (RechnerTexte.BildAkku, bild.Akku, bild.AkkuDetail, "green", null),
        };
        foreach (var (titel, wert, detail, farbe, anteil) in kaesten)
        {
            var zeilen = AppStil.Stapel(2);
            zeilen.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            zeilen.AddChild(AppStil.Text(titel, AppStil.Klein, true, AppStil.F(_p, "muted")));
            zeilen.AddChild(AppStil.Text(wert, AppStil.Gross, true, AppStil.F(_p, "text")));
            zeilen.AddChild(AppStil.Text(detail, AppStil.Klein, false, AppStil.F(_p, "text_dim")));
            if (anteil is { } a)
            {
                zeilen.AddChild(Auslastung(a, bild.Grenze));
            }
            var innen = new HBoxContainer();
            innen.AddThemeConstantOverride("separation", 12);
            var strich = new Panel { CustomMinimumSize = new Vector2(4, 0) };
            var s = new StyleBoxFlat { BgColor = AppStil.F(_p, farbe) };
            s.SetCornerRadiusAll(2);
            strich.AddThemeStyleboxOverride("panel", s);
            innen.AddChild(strich);
            innen.AddChild(zeilen);
            var kasten = new PanelContainer();
            kasten.AddThemeStyleboxOverride("panel", AppStil.Kasten(AppStil.F(_p, "card_alt"), AppStil.F(_p, "border"), 1, 12, 12, 12));
            kasten.AddChild(innen);
            reihe.AddChild(kasten);
        }
        AddChild(reihe);
        var balken = AppStil.Stapel(4);
        foreach (var b in bild.Balken)
        {
            var kopf = new TitelUndWert(120);
            kopf.AddChild(AppStil.Text(b.Beschriftung, AppStil.Klein, false, AppStil.F(_p, "text_dim")));
            kopf.AddChild(AppStil.Zeile(b.Text, AppStil.Klein, false, AppStil.F(_p, "text")));
            balken.AddChild(kopf);
            balken.AddChild(Balken(b.Anteil, Balkenfarben[b.Art], 12, b.Art == "knapp"));
        }
        AddChild(RechnerTeile.Oben(balken, 8));
        if (bild.Urteil is { } urteil)
        {
            AddChild(AppStil.Text(Beschriftungen.Einsetzen(RechnerTexte.BildEmpfehlung, urteil), AppStil.Mittel, true,
                AppStil.F(_p, urteil == "passend" ? "green" : "red")));
        }
    }

    /// <summary>Balken wie ui.UpsPicture._bar (ProgressBar von Godot): unendlich = voll, NaN = leer; "knapp" zusaetzlich blass.</summary>
    private ProgressBar Balken(double anteil, string farbe, int hoehe, bool knapp = false)
    {
        if (double.IsNaN(anteil))
        {
            anteil = 0;
        }
        else if (double.IsInfinity(anteil))
        {
            anteil = anteil > 0 ? 1 : 0;
        }
        var voll = Math.Clamp((int)Math.Round(anteil * 1000, MidpointRounding.ToEven), 0, 1000);
        var b = new ProgressBar { MinValue = 0, MaxValue = 1000, Value = voll, ShowPercentage = false, CustomMinimumSize = new Vector2(0, hoehe) };
        var grund = new StyleBoxFlat { BgColor = AppStil.F(_p, "ring_bg") };
        grund.SetCornerRadiusAll(hoehe / 2);
        var fuell = new StyleBoxFlat { BgColor = AppStil.F(_p, farbe) with { A = knapp ? 0.55f : 1f } };
        fuell.SetCornerRadiusAll(hoehe / 2);
        b.AddThemeStyleboxOverride("background", grund);
        b.AddThemeStyleboxOverride("fill", fuell);
        return b;
    }

    /// <summary>Auslastung der USV mit Strich bei der Grenze (80 %).</summary>
    private Control Auslastung(double anteil, int grenze)
    {
        var gut = anteil <= grenze;
        var balken = Balken(Math.Min(anteil, 100) / 100.0, gut ? "green" : "red", 6);
        var flaeche = new Control { CustomMinimumSize = new Vector2(0, 12) };
        flaeche.AddChild(balken);
        balken.SetAnchorsPreset(LayoutPreset.HcenterWide);
        balken.OffsetTop = 3;
        balken.OffsetBottom = 9;
        var strich = new ColorRect { Color = AppStil.F(_p, "text"), CustomMinimumSize = new Vector2(2, 12) };
        flaeche.AddChild(strich);
        flaeche.Resized += () => strich.Position = new Vector2(flaeche.Size.X * grenze / 100f - 1, 0);
        return RechnerTeile.Oben(flaeche, 4);
    }

    /// <summary>Kaesten nebeneinander, solange jeder mindestens 170 x Schriftfaktor breit ist, sonst untereinander; Pfeile dazwischen.</summary>
    private sealed partial class KastenReihe(Palette p) : Container
    {
        private const float PfeilBreite = 34;
        private const float PfeilHoehe = 26;

        private List<Control> Kaesten => [.. GetChildren().OfType<Control>()];

        private bool Waagrecht(int anzahl) => anzahl > 0 && (Size.X - PfeilBreite * (anzahl - 1)) / anzahl >= 170 * (float)AppStil.Faktor;

        public override Vector2 _GetMinimumSize()
        {
            var kaesten = Kaesten;
            if (kaesten.Count == 0 || Size.X <= 0)
            {
                return Vector2.Zero;
            }
            if (Waagrecht(kaesten.Count))
            {
                var breite = (Size.X - PfeilBreite * (kaesten.Count - 1)) / kaesten.Count;
                return new Vector2(0, kaesten.Max(k => Hoehe(k, breite)));
            }
            return new Vector2(0, kaesten.Sum(k => Hoehe(k, Size.X)) + PfeilHoehe * (kaesten.Count - 1));
        }

        private static float Hoehe(Control k, float breite)
        {
            if (!Mathf.IsEqualApprox(k.Size.X, breite))
            {
                k.Size = new Vector2(breite, k.Size.Y);
            }
            return k.GetCombinedMinimumSize().Y;
        }

        public override void _Notification(int what)
        {
            if (what == NotificationResized)
            {
                UpdateMinimumSize();
                return;
            }
            if (what != NotificationSortChildren)
            {
                return;
            }
            var kaesten = Kaesten;
            if (Waagrecht(kaesten.Count))
            {
                var breite = (Size.X - PfeilBreite * (kaesten.Count - 1)) / kaesten.Count;
                var hoehe = kaesten.Max(k => Hoehe(k, breite));
                for (var i = 0; i < kaesten.Count; i++)
                {
                    FitChildInRect(kaesten[i], new Rect2(i * (breite + PfeilBreite), 0, breite, hoehe));
                }
            }
            else
            {
                float y = 0;
                foreach (var k in kaesten)
                {
                    var h = Hoehe(k, Size.X);
                    FitChildInRect(k, new Rect2(0, y, Size.X, h));
                    y += h + PfeilHoehe;
                }
            }
            UpdateMinimumSize();
            QueueRedraw();
        }

        public override void _Draw()
        {
            var kaesten = Kaesten;
            var farbe = AppStil.F(p, "muted");
            var waagrecht = Waagrecht(kaesten.Count);
            for (var i = 0; i < kaesten.Count - 1; i++)
            {
                var k = kaesten[i];
                if (waagrecht)
                {
                    // Pfeil nach rechts (M 0,9 L 20,9 M 13,3 L 20,9 L 13,15), 7 Punkte nach dem Kasten, mittig
                    var o = new Vector2(k.Position.X + k.Size.X + 7, (Size.Y - 18) / 2);
                    DrawLine(o + new Vector2(0, 9), o + new Vector2(20, 9), farbe, 2, true);
                    DrawPolyline([o + new Vector2(13, 3), o + new Vector2(20, 9), o + new Vector2(13, 15)], farbe, 2, true);
                }
                else
                {
                    // Pfeil nach unten (M 9,0 L 9,16 M 3,9 L 9,16 L 15,9), mittig, 5 Punkte unter dem Kasten
                    var o = new Vector2((Size.X - 18) / 2, k.Position.Y + k.Size.Y + 5);
                    DrawLine(o + new Vector2(9, 0), o + new Vector2(9, 16), farbe, 2, true);
                    DrawPolyline([o + new Vector2(3, 9), o + new Vector2(9, 16), o + new Vector2(15, 9)], farbe, 2, true);
                }
            }
        }
    }
}
