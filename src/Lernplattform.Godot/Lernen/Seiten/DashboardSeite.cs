using Godot;
using Lernplattform.Core.Dashboard;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Design;
using Lernplattform.Core.Texte;
using Lernplattform.Programm;

namespace Lernplattform.GodotLernen.Seiten;

/// <summary>
/// U2 (EE-W31): Dashboard wie Views/DashboardSeite der App. Werte aus <see cref="DashboardWerte"/> (Core, nur lesend), Reihenfolge,
/// Texte, Farben und Abstaende wie die App: Banner, Heute, Abschlusspruefung und Quote, Verlauf und Abdeckung, Fachbereiche,
/// Aktivitaeten und Kalender, AP1/AP2-Themen; breit (DashboardAnordnung.Breit) paarweise nebeneinander, sonst untereinander.
/// Hinweiskarten oben (Fachrichtung waehlen, Fachrichtung fehlt, neuer Paketstand) seit A 1.68.3 wie die App (DashboardSeite.Fachrichtung.cs).
/// </summary>
internal sealed partial class DashboardSeite : ScrollContainer, ISeiteGeladen
{
    private static readonly bool Pc = OS.GetName() != "Android";
    private static readonly (string A, string B)[] RingFarben = [("accent", "purple"), ("purple", "accent2"), ("blue", "accent"), ("accent2", "orange")];
    private static readonly string[] ThemenFarben = ["cyan", "pink", "purple", "blue", "green"];

    private readonly Palette _p;
    private readonly Action _wiederholen;
    private readonly Action<string>? _oeffnen;
    private readonly Action? _nachWahl;
    private readonly VBoxContainer _liste;
    private DashboardWerte? _letzte;
    private bool _breit;

    /// <param name="nachWahl">nach "Fachrichtung wählen" der Karte: wie MainView.Neu der App (Sicht pruefen, Seiten neu zeigen).</param>
    public DashboardSeite(Palette p, Action wiederholen, Action<string>? oeffnen = null, Action? nachWahl = null)
    {
        (_p, _wiederholen, _oeffnen, _nachWahl) = (p, wiederholen, oeffnen, nachWahl);
        HorizontalScrollMode = ScrollMode.Disabled;
        AddThemeStyleboxOverride("panel", new StyleBoxFlat { BgColor = AppStil.F(p, "bg") });
        SizeFlagsHorizontal = SizeFlags.ExpandFill;
        SizeFlagsVertical = SizeFlags.ExpandFill;
        var rand = new MarginContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        rand.AddThemeConstantOverride("margin_left", 16);
        rand.AddThemeConstantOverride("margin_right", 16);
        rand.AddThemeConstantOverride("margin_top", 4);
        rand.AddThemeConstantOverride("margin_bottom", 24);
        _liste = AppStil.Stapel(14);
        _liste.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        rand.AddChild(_liste);
        AddChild(rand);
        AppStil.RandNebenLeiste(this, rand);   // A 1.68.3: Scrollleiste ueber dem Rand wie die App
        DefektKarte();
        FachrichtungsKarte();
        _liste.AddChild(AppStil.Text(FarbenTexte.Laden, 14, false, AppStil.F(p, "text_dim")));
        Geladen = LadenAsync();
        Resized += () =>
        {
            if (_letzte is { } w && BreitJetzt() != _breit)
            {
                Aufbauen(w);
            }
        };
    }

    /// <summary>Die zuletzt gestartete Rechnung (wie die App: fuer Messung und Probe).</summary>
    public Task Geladen { get; private set; }

    /// <summary>Bei jedem erneuten Zeigen neu rechnen wie die App (refresh).</summary>
    public void Neu()
    {
        if (Geladen.IsCompleted)
        {
            Geladen = LadenAsync();
        }
    }

    private void DefektKarte()
    {
        if (Zustand.DefektHinweis is { } defekt)
        {
            var s = AppStil.Stapel(4);
            s.AddChild(AppStil.Text(defekt.Titel, 16, true, AppStil.F(_p, "orange")));
            s.AddChild(AppStil.Text(defekt.Text, 14, false, AppStil.F(_p, "text")));
            _liste.AddChild(AppStil.Karte(s, _p));
        }
    }

    private async Task LadenAsync()
    {
        DashboardWerte? werte = null;
        try
        {
            var inhalte = await Zustand.DashboardInhalte;
            if (inhalte is not null)
            {
                var ziel = Einstellungen.Ziel(Zustand.Werte);
                var name = Core.Hilfe.Einrichten.NameLesen(Zustand.Werte);
                var pfad = Path.Combine(Ablage.Datenordner(), Lernstand.DateiName);
                werte = await Task.Run(() => DashboardWerte.Lesen(pfad, DateOnly.FromDateTime(DateTime.Now), inhalte, ziel, name));
            }
        }
        catch (Exception fehler)
        {
            Core.Diagnose.Fehlerprotokoll.Schreiben(fehler);
        }
        // A 1.68.3 wie die App (Aufbauen(null)): ohne Werte (der Sicht fehlen alle Inhalte) stehen nur die Hinweiskarten; bisherige
        // Karten bleiben stehen, wenn ein Neurechnen nichts ergibt
        if (werte is not null || _letzte is null)
        {
            // A 1.69.1 (Funktionsprobe, Lauf 53229810377: ObjectDisposedException in Aufbauen): wurde die Seite verlassen, waehrend
            // die Werte noch gerechnet wurden, ist sie schon freigegeben; dann nichts mehr aufbauen
            Callable.From(() =>
            {
                if (IsInstanceValid(this) && IsInstanceValid(_liste))
                {
                    Aufbauen(werte);
                }
            }).CallDeferred();
        }
    }

    private bool BreitJetzt() => DashboardAnordnung.Breit(Size.X - 32, AppStil.Faktor, Gross);

    private static bool Gross => AppStil.Faktor >= 1.6;

    private void Aufbauen(DashboardWerte? w)
    {
        foreach (var k in _liste.GetChildren())
        {
            _liste.RemoveChild(k);
            k.QueueFree();
        }
        DefektKarte();
        FachrichtungsKarte();
        if (w is not null)
        {
            Zeigen(w);
        }
    }

    private void Zeigen(DashboardWerte w)
    {
        _letzte = w;
        var breit = _breit = BreitJetzt();
        var gross = Gross;
        if (DashboardTexte.Hinweis(w.Zustand) is { } hinweis)
        {
            _liste.AddChild(AppStil.Karte(AppStil.Text(hinweis, 14, true, AppStil.F(_p, "orange")), _p));
        }
        _liste.AddChild(Banner(w.Banner, gross));

        // Heute: Tagesziel-Ring (74/7/14) mit Text, rechts Faellig und "Jetzt wiederholen"
        var heute = AppStil.Stapel(10);
        heute.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        if (w.Tagesziel.Sichtbar)
        {
            var reihe = new HBoxContainer();
            reihe.AddThemeConstantOverride("separation", 14);
            var ring = new RingFeld(_p, w.Tagesziel.Anteil, w.Tagesziel.Erreicht ? "green" : "accent", null, w.Tagesziel.RingText, 74, 7, 14)
            { SizeFlagsVertical = SizeFlags.ShrinkCenter };
            reihe.AddChild(ring);
            var text = AppStil.Text(w.Tagesziel.Text, 14, true, AppStil.F(_p, "text"));
            text.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            reihe.AddChild(text);
            heute.AddChild(reihe);
        }
        BoxContainer heuteRechts = breit ? new HBoxContainer() : new VBoxContainer();
        heuteRechts.AddThemeConstantOverride("separation", 10);
        var faellig = AppStil.Text(w.Faellig.Text, 14, true, AppStil.F(_p, "text"));
        if (breit)
        {
            faellig.AutowrapMode = TextServer.AutowrapMode.Off;
        }
        heuteRechts.AddChild(faellig);
        if (Pc || w.Faellig.Wiederholen)
        {
            var knopf = AppStil.Knopf(DashboardTexte.Wiederholen, true, _p);
            knopf.Disabled = !w.Faellig.Wiederholen;
            knopf.Pressed += _wiederholen;
            var u = AppStil.Umbruch();
            u.AddChild(knopf);
            heuteRechts.AddChild(u);
        }
        Control heuteInhalt;
        if (breit)
        {
            var zeile = new HBoxContainer();
            zeile.AddThemeConstantOverride("separation", 14);
            zeile.AddChild(heute);
            heuteRechts.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            zeile.AddChild(heuteRechts);
            heuteInhalt = zeile;
        }
        else
        {
            heute.AddChild(heuteRechts);
            heuteInhalt = heute;
        }
        _liste.AddChild(KopfKarte(DashboardTexte.HeuteTitel, DashboardTexte.HeuteUnter, heuteInhalt, "green"));

        // Abschlusspruefung (Teil 1 / Teil 2) und Quote
        var fr = Core.Pruefung.Fachrichtung.Nach(Zustand.Sicht);
        var teil1 = Teilkachel(Pruefungsteile.StartTeil1, Pruefungsteile.Deckblattname(fr, "ap1"), Pruefungsteile.Teil1, Pruefungsteile.Teil1Titel);
        var teil2 = Teilkachel(Pruefungsteile.StartTeil2, Beschriftungen.Einsetzen(Pruefungsteile.StartTeil2Name,
            Pruefungsteile.Deckblattname(fr, Pruefungsteile.B1), Pruefungsteile.Deckblattname(fr, Pruefungsteile.B2)), Pruefungsteile.Teil2,
            Pruefungsteile.Teil2Titel);
        Control teile = breit && !gross ? Paar(teil1, teil2) : Stapel(12, teil1, teil2);
        var abschluss = KopfKarte(Pruefungsteile.StartTitel, Beschriftungen.Einsetzen(Pruefungsteile.StartUntertitel,
            FachrichtungTexte.KuerzelFuer(fr.Id)), teile, "cyan", oben: breit);
        var quote = KopfKarte(DashboardTexte.QuoteTitel, DashboardTexte.QuoteUntertitel,
            Stapel(10, AppStil.Text(w.Quote.Text, 34, true, AppStil.F(_p, "accent")), AppStil.Text(w.Quote.Unter, 13, false, AppStil.F(_p, "muted"))),
            "accent2", oben: breit);
        Hinzu(breit, abschluss, quote, 3, 1);

        // Lernverlauf und Abdeckung
        var diagramm = new LinienFeld(_p, 200, "accent", [.. w.Verlauf.Select(t => t.Beschriftung)], DashboardTexte.VerlaufSerie,
            [.. w.Verlauf.Select(t => (double)t.Anzahl)]);
        var verlauf = KopfKarte(DashboardTexte.VerlaufTitel, Beschriftungen.Einsetzen(DashboardTexte.VerlaufUnter, DashboardWerte.Tage), diagramm);
        var abdeckung = AppStil.Stapel(14);
        for (var i = 0; i < w.Kennzahlen.Count; i++)
        {
            var k = w.Kennzahlen[i];
            var (a, b) = RingFarben[i % RingFarben.Length];
            abdeckung.AddChild(new BalkenFeld(_p, k.Titel, k.BalkenText, k.BalkenProzent, a, b));
        }
        Hinzu(breit, verlauf, KopfKarte(DashboardTexte.AbdeckungTitel, DashboardTexte.AbdeckungUnter, abdeckung, "purple"), 3, 2);

        // Fachbereiche: Reihen von Ringen (74/7/14), je Reihe 5 (breit), 2 (gross) oder 3
        var fach = AppStil.Stapel(16);
        var jeReihe = breit ? 5 : gross ? 2 : 3;
        for (var i = 0; i < w.Fachbereiche.Count; i += jeReihe)
        {
            var reihe = new HBoxContainer();
            reihe.AddThemeConstantOverride("separation", 4);
            for (var j = i; j < i + jeReihe; j++)
            {
                if (j >= w.Fachbereiche.Count)
                {
                    reihe.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill });
                    continue;
                }
                var f = w.Fachbereiche[j];
                var farbe = Fachfarbe(f.Name);
                var feld = AppStil.Stapel(4);
                feld.SizeFlagsHorizontal = SizeFlags.ExpandFill;
                var ring = new RingFeld(_p, Math.Max(0, Math.Min(1, f.Abdeckung / 100.0)), farbe, null, Geraetetexte.Ring(f, Pc), 74, 7, 14)
                { SizeFlagsHorizontal = SizeFlags.ShrinkCenter };
                feld.AddChild(ring);
                var name = AppStil.Text(f.Kurz, 13, true, AppStil.F(_p, "text"));
                name.HorizontalAlignment = HorizontalAlignment.Center;
                feld.AddChild(name);
                var detail = AppStil.Text(f.Detail, 11, false, AppStil.F(_p, "muted"));
                detail.HorizontalAlignment = HorizontalAlignment.Center;
                feld.AddChild(detail);
                reihe.AddChild(feld);
            }
            fach.AddChild(reihe);
        }
        _liste.AddChild(KopfKarte(DashboardTexte.FachTitel, null, fach, "green"));

        // Aktivitaeten und Kalender
        var aktiv = AppStil.Stapel(6);
        if (w.Aktivitaeten.Count == 0)
        {
            aktiv.AddChild(AppStil.Text(Geraetetexte.AktivitaetenLeer(Pc), 13, false, AppStil.F(_p, "muted")));
        }
        foreach (var a in w.Aktivitaeten)
        {
            aktiv.AddChild(new AktivitaetFeld(_p, Geraetetexte.AktivitaetZeile1(a, Pc), Geraetetexte.AktivitaetZeile2(a, Pc), ArtFarbe(a.Art)));
        }
        Hinzu(breit, KopfKarte(DashboardTexte.AktivitaetenTitel, DashboardTexte.AktivitaetenUnter, aktiv),
            KopfKarte(DashboardTexte.KalenderTitel, DashboardTexte.KalenderUnter, new KalenderFeld(_p, w.Kalender), "purple"), 1, 1);

        // AP1- und AP2-Themen
        var karten = new List<Control>();
        foreach (var (titel, unter, themen, akzent) in (ReadOnlySpan<(string, string, IReadOnlyList<DashboardThema>, string)>)
            [(DashboardTexte.Ap1Titel, DashboardTexte.Ap1Unter, w.Ap1Themen, "blue"), (DashboardTexte.Ap2Titel, DashboardTexte.Ap2Unter, w.Ap2Themen, "accent2")])
        {
            var feld = AppStil.Stapel(8);
            for (var i = 0; i < themen.Count; i++)
            {
                var t = themen[i];
                var farbe = ThemenFarben[i % ThemenFarben.Length];
                feld.AddChild(new ThemenZeileFeld(_p, t.Prozent / 100.0, farbe, Bild.Mischung(_p, farbe, "text", 0.25), t.RingText, t.Name));
            }
            karten.Add(KopfKarte(titel, unter, feld, akzent));
        }
        Hinzu(breit, karten[0], karten[1], 1, 1);
    }

    private void Hinzu(bool breit, Control links, Control rechts, float lg, float rg)
    {
        if (breit)
        {
            _liste.AddChild(Paar(links, rechts, lg, rg));
        }
        else
        {
            _liste.AddChild(links);
            _liste.AddChild(rechts);
        }
    }

    private static HBoxContainer Paar(Control links, Control rechts, float lg = 1, float rg = 1)
    {
        var g = new HBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        g.AddThemeConstantOverride("separation", 14);
        links.SizeFlagsHorizontal = rechts.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        links.SizeFlagsStretchRatio = lg;
        rechts.SizeFlagsStretchRatio = rg;
        g.AddChild(links);
        g.AddChild(rechts);
        return g;
    }

    private static VBoxContainer Stapel(int abstand, params Control[] teile)
    {
        var s = AppStil.Stapel(abstand);
        foreach (var t in teile)
        {
            s.AddChild(t);
        }
        return s;
    }

    private PanelContainer KopfKarte(string titel, string? unter, Control inhalt, string akzent = "accent", bool oben = false) =>
        LernTeile.KopfKarte(_p, titel, unter, inhalt, akzent, oben);

    /// <summary>Teilkachel der App: card_alt, Rand border, Ecken 12, innen 14/12; Titel 11 fett cyan, Name 14 fett, Knopf "Oeffnen".</summary>
    private PanelContainer Teilkachel(string titel, string name, string ziel, string knopfName)
    {
        var knopf = AppStil.Knopf(Pruefungsteile.StartOeffnen, true, _p);
        knopf.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        knopf.AccessibilityName = Pruefungsteile.StartOeffnen + " " + knopfName;
        knopf.Pressed += () => _oeffnen?.Invoke(ziel);
        var k = new PanelContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        k.AddThemeStyleboxOverride("panel", AppStil.Kasten(AppStil.F(_p, "card_alt"), AppStil.F(_p, "border"), 1, 12, 14, 12));
        k.AddChild(Stapel(8, AppStil.Text(titel, 11, true, AppStil.F(_p, "cyan")), AppStil.Text(name, 14, true, AppStil.F(_p, "text")), knopf));
        return k;
    }

    /// <summary>Banner der App: Verlauf hero (schraeg, Ecken 18, innen 20), links Titel 22 fett und Text 13, rechts Zahl 30 fett und Unter 12.</summary>
    private Control Banner(DashboardBanner banner, bool gross)
    {
        var hell = Bild.Mischung(_p, "on_accent", "accent2", 0.25);
        var texte = Stapel(6, AppStil.Text(banner.Titel, 22, true, AppStil.F(_p, "on_accent")), AppStil.Text(Geraetetexte.Banner(banner, Pc), 13, false, hell));
        texte.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        texte.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        var zahl = AppStil.Zeile(banner.Gross, 30, true, AppStil.F(_p, "on_accent"));
        var unter = AppStil.Zeile(banner.GrossUnter, 12, false, hell);
        zahl.HorizontalAlignment = unter.HorizontalAlignment = gross ? HorizontalAlignment.Left : HorizontalAlignment.Right;
        var zahlen = Stapel(0, zahl, unter);
        zahlen.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        BoxContainer inhalt = gross ? new VBoxContainer() : new HBoxContainer();
        inhalt.AddThemeConstantOverride("separation", 12);
        inhalt.AddChild(texte);
        inhalt.AddChild(zahlen);
        var rand = new MarginContainer();
        foreach (var seite in (string[])["left", "right", "top", "bottom"])
        {
            rand.AddThemeConstantOverride("margin_" + seite, 20);
        }
        rand.AddChild(inhalt);
        var flaeche = new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        var verlauf = new Verlauf(_p.Verlaeufe["hero"], waagerecht: false, ecke: 18);
        verlauf.SetAnchorsPreset(LayoutPreset.FullRect);
        flaeche.AddChild(verlauf);
        flaeche.AddChild(rand);
        rand.Resized += () => flaeche.CustomMinimumSize = new Vector2(0, rand.Size.Y);
        rand.SetAnchorsPreset(LayoutPreset.TopWide);
        return flaeche;
    }

    private static string ArtFarbe(string art) => art switch
    {
        "Karteikarte" => "accent",
        "Prüfungsfrage" => "purple",
        "AP1-Szenario" => "blue",
        "AP2-Szenario" => "accent2",
        "Testprojekt" => "orange",
        "Test-Session" => "green",
        _ => "muted",
    };

    /// <summary>Farbe je Fachbereich wie ListenTeil.Farben der App (sonst accent).</summary>
    private static string Fachfarbe(string name) => Fachbereichsfarben.TryGetValue(name, out var f) ? f : "accent";

    /// <summary>CATEGORY_COLOR wie ListenTeil.Farben der App (Streifen je Fachbereich).</summary>
    internal static readonly IReadOnlyDictionary<string, string> Fachbereichsfarben = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        [Core.Inhalte.Fachbereiche.Netzwerk] = "cyan",
        [Core.Inhalte.Fachbereiche.Sicherheit] = "pink",
        [Core.Inhalte.Fachbereiche.Systeme] = "purple",
        [Core.Inhalte.Fachbereiche.Wirtschaft] = "green",
        [Core.Inhalte.Fachbereiche.Datenbanken] = "orange",
    };
}
