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
    public LernRahmen(Palette p, Kopftitel kopf, Control seite, string? markiert = null, Control? kopfZusatz = null, Action? beenden = null)
    {
        _p = p;
        _beenden = beenden;
        _kopfZusatz = kopfZusatz;
        SetAnchorsPreset(LayoutPreset.FullRect);
        AddThemeConstantOverride("separation", 0);
        AddChild(Seitenleiste(markiert));
        var rechts = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        rechts.AddThemeConstantOverride("separation", 0);
        rechts.AddChild(Kopfleiste(kopf));
        seite.SizeFlagsVertical = SizeFlags.ExpandFill;
        rechts.AddChild(seite);
        AddChild(rechts);
    }

    private readonly Control? _kopfZusatz;

    /// <summary>A 1.67.6 (EE-W8 A2): "Programm beenden" (fuer die Emulator-Probe: Lage in Bildpunkten).</summary>
    public Button? BeendenKnopf { get; private set; }

    private Color F(string n) => AppStil.F(_p, n);

    /// <summary>Anzeige wie die App ("A 1.67.2"): Stufe aus den Metadaten des Core, Version ohne Zusatz nach '+'.</summary>
    public static string Version()
    {
        var a = typeof(Lernplattform.Core.Inhalte.Lerninhalte).Assembly;
        var stufe = a.GetCustomAttributes<AssemblyMetadataAttribute>().FirstOrDefault(m => m.Key == "Stufe")?.Value ?? "A";
        var v = a.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion.Split('+')[0] ?? "?";
        return (stufe + " " + v).Trim();
    }

    private Control Seitenleiste(string? markiert)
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
        var oben = Rand(12, 0, 12 - 6, 8, out var obenStapel);   // Scrollleiste 6 steht in Godot neben dem Inhalt (App: darueber)
        oben.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        rollen.AddChild(oben);
        foreach (var z in Pruefungsteile.Seitenleiste(Lernplattform.Core.Pruefung.Fachrichtung.Nach("si")))
        {
            // EE-W6 F6: wie die App (Navigationsleisten.Markiere) traegt der Hauptpunkt die Flaeche auch fuer seinen Unterpunkt, der
            // Unterpunkt selbst wird fett in text
            obenStapel.AddChild(z.Art == LeistenArt.Gruppe ? Gruppenkopf(z.Titel)
                : Eintrag(z, markiert is not null && (z.Id == markiert || (z.Art != LeistenArt.Unter && Pruefungsteile.Oberpunkt(markiert) == z.Id))));
        }
        var unten = Rand(12, 8, 12, 12 - 1, out var untenStapel);   // Bildvergleich: auf App-Hoehe
        foreach (var z in Pruefungsteile.SeitenleisteUnten)
        {
            untenStapel.AddChild(Eintrag(z, z.Id == markiert));
        }
        var beenden = Eintrag(new LeistenZeile(LeistenArt.Eintrag, Pruefungsteile.Beenden, Navigation.ProgrammBeenden), false);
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
    private Button Eintrag(LeistenZeile z, bool gewaehlt)
    {
        var unter = z.Art == LeistenArt.Unter;
        var k = new Button { AccessibilityName = z.Titel, FocusMode = FocusModeEnum.All, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        var flaeche = gewaehlt && !unter ? new StyleBoxFlat { BgColor = F("card_hi"), BorderColor = F("accent"), BorderWidthLeft = 3 } : new StyleBoxFlat { BgColor = Colors.Transparent };
        flaeche.SetCornerRadiusAll(12);
        AppStil.Flaechen(k, flaeche);
        var inhalt = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        inhalt.AddThemeConstantOverride("separation", 0);
        var rand = new MarginContainer { MouseFilter = MouseFilterEnum.Ignore };
        rand.AddThemeConstantOverride("margin_top", unter ? 5 + 1 : 7 + 1);
        rand.AddThemeConstantOverride("margin_bottom", unter ? 5 + 1 : 7 + 1);   // + Rand des Fluent-Knopfs der App (Zeilenabstand 37 bzw. 29 wie die App; EE-W5: Unterpunkt-Text 13 jetzt aufgerundet 16 hoch wie die App, vorher 15 und hier 5 + 2)
        rand.AddThemeConstantOverride("margin_left", unter ? 48 : 3 + 9);
        rand.AddThemeConstantOverride("margin_right", 8);
        rand.AddChild(inhalt);
        Label text;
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
        return k;
    }

    /// <summary>Kopfleiste wie die App (bg, 56 hoch): Brotkrumen 12 fett (Seite in accent, "/" muted, Abstand 7), rechts Hilfe und Lupe (je 48, Symbol 24 text_dim, Rand rechts 6).</summary>
    private Control Kopfleiste(Kopftitel kopf)
    {
        // EE-W14 (Fund U1): die Kopfleiste waechst mit dem Knopf "Zurueck zur App" mit (je 5 Rand oben und unten wie bei Stufe normal,
        // dort bleibt sie 56 hoch)
        var hoehe = AppStil.KopfAltFuerGegenprobe ? 56 : Math.Max(56, AppStil.KnopfHoehe + 10);
        var leiste = new PanelContainer { CustomMinimumSize = new Vector2(0, hoehe) };
        leiste.AddThemeStyleboxOverride("panel", new StyleBoxFlat { BgColor = F("bg") });
        var zeile = new HBoxContainer();
        zeile.AddThemeConstantOverride("separation", 0);
        leiste.AddChild(zeile);
        var krumen = new HBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ShrinkCenter };
        krumen.AddThemeConstantOverride("separation", 7);
        krumen.AddChild(new Control { CustomMinimumSize = new Vector2(16 - 7, 0) });
        krumen.AddChild(AppStil.Zeile(kopf.Bereich, AppStil.Klein, true, F("text")));
        krumen.AddChild(AppStil.Zeile("/", AppStil.Klein, false, F("muted")));
        if (kopf.Mitte is { } mitte)
        {
            krumen.AddChild(AppStil.Zeile(mitte, AppStil.Klein, true, F("text")));
            krumen.AddChild(AppStil.Zeile("/", AppStil.Klein, false, F("muted")));
        }
        krumen.AddChild(AppStil.Zeile(kopf.Seite, AppStil.Klein, true, F("accent")));
        zeile.AddChild(krumen);
        if (_kopfZusatz is not null)
        {
            zeile.AddChild(_kopfZusatz);
            zeile.AddChild(new Control { CustomMinimumSize = new Vector2(8, 0) });
        }
        zeile.AddChild(Symbolknopf(LernSymbol.Satz(Pruefungsteile.Symbole["help"], F("text_dim"), F("accent2"), F("bg"), 24), Navigation.Hilfe));
        zeile.AddChild(Symbolknopf(LernSymbol.Pfad(LernSymbol.Lupe, F("text_dim"), 24), "Suche"));
        zeile.AddChild(new Control { CustomMinimumSize = new Vector2(6, 0) });
        return leiste;
    }

    private static Button Symbolknopf(Texture2D bild, string name)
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
        return k;
    }
}
