using System.Diagnostics;
using System.Globalization;
using Godot;
using Lernplattform.Core.Design;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Texte;
using Lernplattform.GodotTeil;
using Bau = Lernplattform.GodotTeil.TafelModell.Bau;
using M = Lernplattform.GodotTeil.TafelModell;

namespace Lernplattform.GodotSpiel;

/// <summary>
/// Phase 2 Teil P2-C2 (Weisung GP-59, Uebergabe GP_P2-C2): was im alten Spiel ueber der Stadt liegt, ausser der Tafel. Kopfzeile oben
/// links (Tag und Uhr des Kerns), daneben bzw. darunter die Hinweiszeile (6 s ganz, dann blass der Titel, Taste H / Tippen ganz),
/// oben rechts das X „Spiel verlassen“ (das Zurueck des Godot-Teils), Ort-Handlungen (PC: Anzeige „F: …“ unten mittig, Taste F;
/// Handy/Tablet: runder Knopf ueber dem linken Stick mit Namen; gehalten die Auswahl aller Handlungen) und das Spiel-Handy (Symbol
/// mit der Zahl offener Auftraege; Reiter wie die App, der Reiter „Übersicht“ zeichnet die Bausteine der Tafel). Rechnen und
/// Ausfuehren nur ueber den Kern (<see cref="SpielHud"/>), hier nur Zeichnen und Eingabe. Haken aus Haupt.SpielTafel.cs (P2-C).
/// </summary>
public partial class Haupt
{
    private SpielHud? _hud;
    private CanvasLayer? _hudEbene;
    private Control? _hudWurzel;
    private PanelContainer? _hudKopf;
    private VBoxContainer? _hudKopfZeilen;
    private PanelContainer? _hudHinweis;
    private HBoxContainer? _hudHinweisZeile;
    private Label? _hudHinweisFett;
    private Label? _hudHinweisRest;
    private ScrollContainer? _hudHinweisRolle;
    private Label? _hudHinweisTitel;
    private Label? _hudHinweisGanz;
    private HudSymbol? _hudHinweisSymbol;
    private HudRund? _hudX;
    private Godot.Control? _hudF;
    private string? _hudFText;
    private HudRund? _hudHandlung;
    private PanelContainer? _hudName;
    private Label? _hudNameText;
    private HudRund? _hudHandy;
    private HudRund? _hudIch;
    private readonly Dictionary<HaltungKnopf.Knopf, HudRund> _hudHaltungen = [];
    private readonly Dictionary<HaltungKnopf.Knopf, (PanelContainer Schild, Label Text)> _hudTastenSchilder = [];
    private HudSticks? _hudSticks;
    private (HaltungKnopf.Knopf Knopf, TimeSpan Ab, Vector2 Start, bool Ausgeloest)? _hudHaltungDruck;

    private bool _eingabeKnoepfe;
    private PanelContainer? _hudHandyZahl;
    private Label? _hudHandyZahlText;
    private PanelContainer? _hudAuswahl;
    private VBoxContainer? _hudAuswahlListe;
    private string _hudAuswahlSchluessel = "";
    private Control? _hudHandyFenster;
    private SpielHud.Reiter _hudReiter;
    private readonly Stopwatch _hudUhr = Stopwatch.StartNew();
    private (HinweisOben.Stufe, string, string, string, bool)? _hudHinweisZuletzt;

    /// <summary>Ist das Spiel-Handy offen (die runden Knoepfe sind dann weg, wie in der App)?</summary>
    private bool HudHandyOffen => _hudHandyFenster is { } f && IsInstanceValid(f) && f.Visible && !HudHandyWarm;

    /// <summary>
    /// Das Spiel-Handy schliessen (X, Ort gewaehlt, Seite der Tafel). A 1.67.10 (Weisung GU-45bv Punkt 9): es wird nur verborgen und
    /// bleibt gebaut (bis A 1.67.9 geloescht und beim naechsten Oeffnen ganz neu gebaut).
    /// </summary>
    private void HudHandyZu()
    {
        if (!HudHandyOffen)
        {
            return;
        }
        BerichtEreignis("Handy zu");
        _hudHandyFenster!.Visible = false;
    }

    /// <summary>
    /// Reiter des Handys, die andere Teile fuellen (P2-D: Offen/Erledigt = Questlog, P2-B: Karte). Ohne Umsetzung steht dort ein
    /// leerer Platz. <paramref name="gefuellt"/> = der Teil hat <paramref name="seite"/> gefuellt.
    /// </summary>
    partial void HandyReiterFuellen(SpielHud.Reiter reiter, HandySeite seite, Action schliessen, ref bool gefuellt);

    /// <summary>
    /// Ich-Sicht-Knopf (Auge, Weisung GP-64, umgesetzt von P2-B in Haupt.Kamera.cs): <paramref name="moeglich"/> = Kamera gefuehrt
    /// und nicht beim Einrichten (wie IchKnopfSetzen der App), <paramref name="an"/> = Ich-Sicht aktiv (Knopf leuchtet),
    /// <paramref name="name"/> = Text fuer Tooltip/Bildschirmleser. Ohne Umsetzung bleibt der Platz frei.
    /// </summary>
    partial void KameraIchZustand(ref bool moeglich, ref bool an, ref string name);

    /// <summary>Ich-Sicht ein/aus (wie _ichRund.Getippt der App), umgesetzt von P2-B.</summary>
    partial void KameraIchUmschalten();

    /// <summary>
    /// Laufende Sticks (Daumen auf dem Bild) fuer die Zeichnung (Weisung GP-64), umgesetzt von P2-B (KameraFuehrung, Sticks wie
    /// StadtFlaeche.Sticks). Ohne Umsetzung stehen nur die festen Sticks in Ruhe.
    /// </summary>
    partial void KameraSticksZustand(ref Sticks.Stick? links, ref Sticks.Stick? rechts);

    /// <summary>
    /// Bereich der Sticks je Bild in Punkten (Bildpunkte / TafelMassstab) wie StadtFlaeche.StickBereich der App: Sperren der runden
    /// Knoepfe und die festen Sticks (Handy, Tablet). P2-B nimmt ihn fuer das Aufsetzen der Daumen statt des eigenen Grundbereichs.
    /// </summary>
    partial void KameraStickBereichSetzen(Sticks.Bereich bereich);

    /// <summary>Punkte -> Bildpunkte wie die Tafel (<see cref="TafelMassstab"/>).</summary>
    private float HudP(double punkte) => Px(punkte);

    /// <summary>Schriftgroesse der App (Klein 12, Normal 14, Mittel 16) mal Schriftstufe in Bildpunkten, wie die Tafel.</summary>
    /// <summary>Schriftgroesse wie Schrift.Grundgroessen der App (Fund C6: "Gross" fiel vorher auf 14 zurueck).</summary>
    private int HudS(string groesse) => Pt(groesse switch
    {
        "Winzig" => 11, "Klein" => 12, "Normal" => 14, "Mittel" => 16, "Gross" => 18, "Titel" => 22, "Banner" => 26, "Zahl" => 30,
        _ => throw new ArgumentException("unbekannte Schriftgroesse " + groesse, nameof(groesse)),
    });

    private static Color HudFarbe(string name, float deckkraft = 1f)
    {
        var c = TafelFarbe(name);
        c.A *= deckkraft;
        return c;
    }

    /// <summary>Einmal, sobald der Kern offen ist (Haken aus P2-C): nur mit Spielstand, nie im Messlauf.</summary>
    private string? _hudGrafik;

    /// <summary>Kurzname der Grafik fuer die Probezeile (einmal gelesen, Treiber und Chip aendern sich nicht).</summary>
    private string HudGrafik() => _hudGrafik ??= SpielHud.GrafikKurz(RenderingServer.GetCurrentRenderingDriverName(),
        RenderingServer.GetVideoAdapterApiVersion(), RenderingServer.GetVideoAdapterName());

    partial void HudGeoeffnet(SpielAnbindung kern)
    {
        if (kern.Spiel is null || _hudEbene is not null)
        {
            return;
        }
        _hud = new SpielHud(SpielHud.Optionen.AusOrdner(Datenordner()), FingerWieHandy || Arg("--hud-daumen"));
        if (!_eingabeKnoepfe)
        {
            // A 1.67.2 (GU-45al Punkt 2): Druck und Tippen jedes runden Knopfs zaehlen (einmal je Prozess)
            _eingabeKnoepfe = true;
            HudRund.Gezaehlt += _eingabe.Knopf;
        }
        HudBauen();
    }

    private void HudBauen()
    {
        // A 1.67.10 (GU-104): Gegenprobe, runde Knoepfe direkt zeichnen wie bis A 1.67.9 (Haupt.HudRundBild.cs)
        HudRund.Direkt = Arg("--hud-knoepfe-direkt");
        _hudEbene = new CanvasLayer { Layer = 2 };
        AddChild(_hudEbene);
        (_hudFarbeCard, _hudFarbeText, _hudFarbeAkzent) = (HudFarbe("card"), HudFarbe("text"), HudFarbe("accent"));
        _hudStand.Vergessen();
        _hudWurzel = new Control { MouseFilter = Control.MouseFilterEnum.Ignore };
        _hudWurzel.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        _hudEbene.AddChild(_hudWurzel);

        // Kopfzeile: Karte (Rand 1, Ecken 16, Innenabstand 14/8) mit der Uhr fett
        _hudKopfZeilen = new VBoxContainer();
        _hudKopf = HudKarte(_hudKopfZeilen, 14, 8, 16);
        _hudKopf.MouseFilter = Control.MouseFilterEnum.Ignore;
        _hudWurzel.AddChild(_hudKopf);

        // Hinweiszeile oben: eine Zeile (Titel fett, Rest mit „…“) oder offen der ganze Text (rollbar), rechts Pfeil bzw. X
        _hudHinweisFett = HudLabel("", "Normal", fett: true);
        _hudHinweisRest = HudLabel("", "Normal");
        _hudHinweisRest.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        _hudHinweisRest.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        _hudHinweisRest.ClipText = true;
        _hudHinweisZeile = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        _hudHinweisZeile.AddThemeConstantOverride("separation", 0);
        _hudHinweisZeile.AddChild(_hudHinweisFett);
        _hudHinweisZeile.AddChild(_hudHinweisRest);
        _hudHinweisTitel = HudLabel("", "Normal", fett: true);
        _hudHinweisTitel.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _hudHinweisGanz = HudLabel("", "Normal");
        _hudHinweisGanz.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        var ganz = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        ganz.AddThemeConstantOverride("separation", (int)HudP(2));
        ganz.AddChild(_hudHinweisTitel);
        ganz.AddChild(_hudHinweisGanz);
        _hudHinweisRolle = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, Visible = false };
        LeisteStil(_hudHinweisRolle);
        _hudHinweisRolle.AddChild(ganz);
        ganz.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        var text = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        text.AddChild(_hudHinweisZeile);
        text.AddChild(_hudHinweisRolle);
        _hudHinweisSymbol = new HudSymbol { Zeichen = "chevron_right", Farbe = HudFarbe("muted"), CustomMinimumSize = new Vector2(HudP(26), HudP(18)) };
        var inhalt = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        inhalt.AddThemeConstantOverride("separation", 0);
        inhalt.AddChild(text);
        inhalt.AddChild(_hudHinweisSymbol);
        _hudHinweis = HudKarte(inhalt, 14, 6, 16, rechts: 10);
        _hudHinweis.Visible = false;
        _hudHinweis.GuiInput += e =>
        {
            if (e is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: false })
            {
                HudHinweisTippen();
                _hudHinweis.AcceptEvent();
            }
        };
        _hudWurzel.AddChild(_hudHinweis);

        // X oben rechts in der Ecke, hinterlegt mit der Farbe des Programms (Symbol schwarz oder weiss)
        _hudX = new HudRund { Ecke = HudP(10), Symbol = "close_rounded", Fuellung = HudFarbe("accent"), Rand = Colors.Transparent,
            SymbolFarbe = Color.FromHtml(SpielHud.XSymbolFarbe(Bau.Hex("accent"))), SymbolAnteil = 22.0 / 40, TooltipText = SpielHud.XName };
        _hudX.Getippt += Zurueck;
        _hudWurzel.AddChild(_hudX);

        // PC: Anzeige „F: …“ unten mittig (betont), Klick = Haupthandlung
        // (der Knopf entsteht mit seinem Text in HudLegen, wie die Bausteine der Tafel)

        // Handy/Tablet: runder Knopf der Handlung (kurz = Haupthandlung, lang = Auswahl) und sein Name
        _hudHandlung = new HudRund { Symbol = "hand", Visible = false };
        _hudHandlung.Gedrueckt += () => _hud?.Druecken(HudJetzt);
        _hudHandlung.Losgelassen += HudLoslassen;
        _hudWurzel.AddChild(_hudHandlung);
        _hudNameText = HudLabel("", "Klein");
        _hudName = HudKarte(_hudNameText, 10, 3, 999, rand: false);
        _hudName.MouseFilter = Control.MouseFilterEnum.Ignore;
        _hudName.Visible = false;
        _hudWurzel.AddChild(_hudName);

        // feste Sticks (Handy, Tablet) unter allen Knoepfen
        _hudSticks = new HudSticks { MouseFilter = Control.MouseFilterEnum.Ignore };
        _hudSticks.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        _hudWurzel.AddChild(_hudSticks);
        _hudWurzel.MoveChild(_hudSticks, 0);

        // Haltungen (Weisung GP-64): Springen, Hinknien, Hinlegen als dunkle Scheiben mit weisser Figur; am PC die Taste darunter
        foreach (var art in new[] { HaltungKnopf.Knopf.Springen, HaltungKnopf.Knopf.Knien, HaltungKnopf.Knopf.Liegen })
        {
            var rund = new HudRund { Symbol = "springen", Scheibe = true, Visible = false };
            rund.Gedrueckt += () => _hudHaltungDruck = (art, HudJetzt, rund.Zeiger, false);
            rund.Losgelassen += () => HudHaltungLoslassen(art);
            _hudHaltungen[art] = rund;
            _hudWurzel.AddChild(rund);
            var tasteText = HudLabel("", "Klein", fett: true);
            // wie die App (SpielSeite.Daumen.cs: TextBlock FontSize = 12, ohne Schriftstufe): das Tastenschild waechst nicht mit der
            // Schrift; bei "riesig" ueberdeckte "Leertaste" sonst das Schild "C" und ragte aus dem Bild (Umstieg Godot GU-02, L6)
            tasteText.AddThemeFontSizeOverride("font_size", TastenSchildPunkte());
            var schild = HudKarte(tasteText, 6, 1, 5, rand: true);
            ((StyleBoxFlat)schild.GetThemeStylebox("panel")).BorderColor = HudFarbe("text");
            schild.MouseFilter = Control.MouseFilterEnum.Ignore;
            schild.Visible = false;
            _hudTastenSchilder[art] = (schild, tasteText);
            _hudWurzel.AddChild(schild);
        }

        // Ich-Sicht (Auge): Zustand und Umschalten kommen von P2-B (Haken oben)
        _hudIch = new HudRund { Symbol = "auge", Visible = false };
        _hudIch.Getippt += () => KameraIchUmschalten();
        _hudWurzel.AddChild(_hudIch);

        // Spiel-Handy: rundes Symbol mit der Zahl offener Auftraege oben rechts (gruener Rand)
        _hudHandy = new HudRund { Symbol = "telefon", Visible = false };
        _hudHandy.Getippt += () => HudHandyZeigen(SpielHud.Reiter.Offen);
        _hudWurzel.AddChild(_hudHandy);
        _hudHandyZahlText = HudLabel("", "Klein", fett: true);
        _hudHandyZahlText.HorizontalAlignment = HorizontalAlignment.Center;
        _hudHandyZahl = new PanelContainer { MouseFilter = Control.MouseFilterEnum.Ignore, Visible = false };
        _hudHandyZahl.AddThemeStyleboxOverride("panel", new StyleBoxFlat
        {
            BgColor = HudFarbe("card"), BorderColor = HudFarbe("green"),
            BorderWidthLeft = (int)HudP(2), BorderWidthRight = (int)HudP(2), BorderWidthTop = (int)HudP(2), BorderWidthBottom = (int)HudP(2),
            CornerRadiusTopLeft = 999, CornerRadiusTopRight = 999, CornerRadiusBottomLeft = 999, CornerRadiusBottomRight = 999,
            ContentMarginLeft = HudP(5), ContentMarginRight = HudP(5),
        });
        _hudHandyZahl.CustomMinimumSize = new Vector2(HudP(20), 0);
        _hudHandyZahl.AddChild(_hudHandyZahlText);
        _hudWurzel.AddChild(_hudHandyZahl);

        // Auswahl aller Handlungen: Karte (Innenabstand 12/10, hoechstens 300 breit) mit Titel, Knoepfen und „Schließen“
        _hudAuswahlListe = new VBoxContainer();
        _hudAuswahlListe.AddThemeConstantOverride("separation", (int)HudP(6));
        var spalte = new VBoxContainer();
        spalte.AddThemeConstantOverride("separation", (int)HudP(8));
        spalte.AddChild(HudLabel(SpielHud.AuswahlTitel, "Normal", fett: true));
        spalte.AddChild(_hudAuswahlListe);
        spalte.AddChild(HudKnopf(SpielHud.AuswahlSchliessen, betont: false, () => _hud?.AuswahlZu()));
        _hudAuswahl = HudKarte(spalte, 12, 10, 16);
        _hudAuswahl.Visible = false;
        _hudWurzel.AddChild(_hudAuswahl);
    }

    private TimeSpan HudJetzt => _hudUhr.Elapsed;

    private void HudLoslassen()
    {
        if (_hud is null || _kern?.Spiel is not { } spiel)
        {
            return;
        }
        if (_hud.Loslassen() == SpielHud.Schritt.Haupthandlung)
        {
            _hud.HaupthandlungAusfuehren(spiel);
        }
    }

    private void HudHaupthandlung()
    {
        if (_hud is not null && _kern?.Spiel is { } spiel)
        {
            _hud.HaupthandlungAusfuehren(spiel);
        }
    }

    private void HudHinweisTippen()
    {
        if (_hud is not null && _kern?.Spiel is { } spiel)
        {
            _hud.HinweisTippen(spiel);
        }
    }

    /// <summary>
    /// Je Bild (Haken aus P2-C): Texte, Sichtbarkeit und Lagen; die Oberflaeche nur bei einer Aenderung anfassen. A 1.58.1 (Weisung
    /// P12-814 Punkt 1 (3), Sammelliste 577): Kopfzeile und Lagen nur, wenn sich etwas aendert, das sie zeigen (<see cref="HudStand"/>);
    /// vorher jedes Bild neu gelegt (Lage, Groesse, Tooltip, Texte, Listen). Die Sticks folgen dem Daumen jedes Bild (nur der Knopf
    /// bewegt sich). Gegenprobe <c>--hud-je-bild</c> (wie vorher jedes Bild).
    /// </summary>
    partial void HudTakt(double dt)
    {
        if (_hud is not { } hud || _hudWurzel is null || _kern?.Spiel is not { } spiel)
        {
            return;
        }
        HudHandyLegen();
        var an = !TafelOffen;
        // Luecke L4 Teil 2: im Bearbeiten-Modus „Knöpfe anordnen“ ist das HUD weg, gelegt wird weiter (Bereich fuer den Modus)
        var zeigen = an && _anordnen is null;
        if (_hudWurzel.Visible != zeigen)
        {
            _hudWurzel.Visible = zeigen;
        }
        if (!an)
        {
            hud.AuswahlZu();
            return;
        }
        if (HudMessAusTakt())
        {
            return;
        }
        var jetzt = HudJetzt;
        // Kopfzeile (Probezeile mit Bilder/s, mit der Option „Leistungsanzeige“ die Aufrufe): Text nur bei einer Aenderung
        var bilder = Mathf.RoundToInt(Engine.GetFramesPerSecond());
        var aufrufe = hud.Werte.Leistung ? (int)RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame) : 0;
        // A 1.69.1 (EE-39a F6, EE-W62g 2): Dreiecke aus Godot (bis A 1.69.0 seit A 1.58.1 fest 0 uebergeben); auf Tausend gerundet
        // fuer den Vergleich, damit der Text nicht jedes Bild neu gesetzt wird
        var dreiecke = hud.Werte.Leistung ? (long)RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalPrimitivesInFrame) : 0;
        var jeBild = Arg("--hud-je-bild");
        if (_hudStand.KopfGeaendert(spiel, bilder, aufrufe, hud.Werte.Leistung, HudGrafik().Length > 0, dreiecke / 1000) || jeBild)
        {
            HudKopfSetzen(hud.Kopf(spiel, (bilder, dreiecke, aufrufe), HudGrafik()));
        }
        // Hinweis (neuer Text: Bildschirmleser liest vor, wie die App)
        // Umstieg Godot (GU-02, L5, Sammelliste 550): wie die App jeder neue Text ganz (nicht beim Einrichten, dort kein Hinweis oben)
        if (hud.HinweisTakt(spiel, jetzt) && !spiel.Einrichten)
        {
            HudVorlesen(hud.HinweisText);
        }
        VorlesenTakt(spiel);
        // Handlung: gehalten -> Auswahl
        hud.HaltenTakt(spiel, jetzt);
        var bild = GetViewport().GetVisibleRect().Size;
        var (ichMoeglich, ichAn, ichName) = (false, false, "");
        KameraIchZustand(ref ichMoeglich, ref ichAn, ref ichName);
        Vector2 Min(Control? c) => c is { Visible: true } ? c.GetCombinedMinimumSize() : Vector2.Zero;
        var (kopf, hinweis, name, zahl, f, auswahl) = (Min(_hudKopf), Min(_hudHinweis), Min(_hudName), Min(_hudHandyZahl), Min(_hudF), Min(_hudAuswahl));
        var rahmen = new HudStand.Rahmen(bild.X, bild.Y, TafelMassstab, HudHandyOffen, ichMoeglich, ichAn, kopf.X, kopf.Y, hinweis.X, hinweis.Y,
            name.X, name.Y, zahl.X, zahl.Y, f.X, f.Y, auswahl.X, auswahl.Y, _hudHaltungDruck is { Ausgeloest: false });
        // beim Einrichten aendert jede Beruehrung die untere Tafel (Moebel, Knoepfe): dort wie vorher jedes Bild
        if (_hudStand.Geaendert(spiel, hud, rahmen) || spiel.Einrichten || _hudHaltungDruck is { Ausgeloest: false } || jeBild)
        {
            HudLegen(spiel);
        }
        HudSticksTakt();
        // Luecke L4 Teil 2: Bearbeiten-Modus „Knöpfe anordnen“ (Haupt.Anordnen.cs) mit dem Bereich aus dem letzten Legen
        AnordnenTakt();
        // Umstieg Godot (GU-02, L8): Stadtteil-Schild unter Kopfzeile und Hinweis (oberer freier Rand aus dem letzten Legen)
        StadtteilSchildTakt(dt, spiel, KameraFreiBildpunkte.Oben);
        // Umstieg Godot (GU-02, L9): Umbau-Hinweis ueber dem Kartonstapel in der eigenen Wohnung
        UmbauHinweisTakt(spiel, KameraFreiBildpunkte);
    }

    private readonly HudStand _hudStand = new();

    /// <summary>Bereich der Sticks aus dem letzten Legen (fuer die Sticks je Bild).</summary>
    private (Sticks.Bereich Bereich, float M)? _hudStickBereich;

    private void HudKopfSetzen(IReadOnlyList<string> zeilen)
    {
        var liste = _hudKopfZeilen!;
        while (liste.GetChildCount() < zeilen.Count)
        {
            var neu = liste.GetChildCount() == 0 ? HudLabel("", "Normal", fett: true) : HudLabel("", "Klein", farbe: "muted");
            liste.AddChild(neu);
        }
        for (var i = 0; i < liste.GetChildCount(); i++)
        {
            var l = liste.GetChild<Label>(i);
            l.Visible = i < zeilen.Count;
            if (i < zeilen.Count && l.Text != zeilen[i])
            {
                l.Text = zeilen[i];
            }
        }
    }

    /// <summary>Lagen und Inhalte aller Teile (Punkte -> Bildpunkte wie die Tafel).</summary>
    private void HudLegen(StadtSpiel spiel)
    {
        var hud = _hud!;
        var bild = GetViewport().GetVisibleRect().Size;
        var m = TafelMassstab;
        var (breite, hoehe) = (bild.X / m, bild.Y / m);
        var rand = HudP(SpielHud.Rand);
        // Kopf oben links
        _hudKopf!.Position = new Vector2(rand, rand);
        _hudKopf.Size = _hudKopf.GetCombinedMinimumSize();
        var kopfBreite = _hudKopf.Size.X / m;
        var kopfUnten = (_hudKopf.Position.Y + _hudKopf.Size.Y) / m;
        // X oben rechts
        var x = HudP(SpielHud.XGroesse);
        _hudX!.Position = new Vector2(bild.X - rand - x, rand);
        _hudX.Size = new Vector2(x, x);
        // Hinweis daneben oder darunter, nur so breit wie der Text (hoechstens bis vor das X)
        var daneben = SpielHud.HinweisDaneben(breite - (2 * SpielHud.Rand), kopfBreite);
        // Weisung GP-70/GP-73: beim Einrichten kein Hinweis oben, die Zeile steht in der Tafel unten (HinweisObenAn der App)
        var modus = SpielHud.HandlungModus(spiel);
        HudHinweisZeigen(modus ? hud.Hinweis : hud.Hinweis with { Stufe = HinweisOben.Stufe.Aus }, daneben);
        if (_hudHinweis!.Visible)
        {
            var links = daneben ? rand + _hudKopf.Size.X + HudP(8) : rand;
            var oben = daneben ? rand : (kopfUnten * m) + HudP(8);
            var bis = daneben ? _hudX.Position.X - HudP(SpielHud.XAbstand) : bild.X - rand;
            var hoechstens = Math.Max(HudP(60), bis - links);
            if (_hudHinweisRolle!.Visible)
            {
                HudHinweisOffenMasse(hoechstens - HudP(14 + 10 + 26), bild.Y);
            }
            _hudHinweis.Size = Vector2.Zero;
            var mindest = _hudHinweis.GetCombinedMinimumSize();
            var wunsch = HudHinweisWunschBreite();
            _hudHinweis.Position = new Vector2(links, oben);
            _hudHinweis.Size = new Vector2(Math.Min(hoechstens, Math.Max(mindest.X, wunsch)), mindest.Y);
            if (!daneben)
            {
                kopfUnten = (_hudHinweis.Position.Y + _hudHinweis.Size.Y) / m;
            }
        }
        // runde Knoepfe und Name
        var haupt = SpielHud.Haupt(spiel);
        var knoepfeAn = !HudHandyOffen && modus;
        var nameGroesse = (0.0, 0.0);
        if (hud.Daumen && haupt is { } h0)
        {
            _hudNameText!.Text = h0.Name;
            var ng = _hudName!.GetCombinedMinimumSize();
            nameGroesse = (ng.X / m, ng.Y / m);
        }
        // Luecke L4: eigene Anordnung der Knoepfe aus den Optionen (null = Standard), dieselbe fuer Handlung, Haltungen und Sticks.
        // L4 Teil 2: die untere Tafel beim Einrichten zaehlt wie Frei.Unten und LeisteX der App (GrundBereich) mit: eine eigene
        // Anordnung, die auf der Leiste laege, gilt dann nicht (Standard und einmal der Hinweis „passt hier nicht“)
        var einrichtenOben = HudEinrichtenLegen(spiel, bild, modus);
        _hudGrund = einrichtenOben is { } eo && _hudUnten is { } leiste
            ? new Sticks.Bereich(breite, hoehe, kopfUnten, (bild.Y - eo) / m, leiste.Position.X / m, (leiste.Position.X + leiste.Size.X) / m)
            : new Sticks.Bereich(breite, hoehe, kopfUnten, 0);
        _hudSicherRand = HudSicher(m);
        _hudEigene = hud.Eigene(_hudGrund, _hudSicherRand);
        HudPasstNichtTakt(hud.PasstNicht, bild);
        var lage = hud.Lage(breite, hoehe, kopfUnten, nameGroesse, _hudEigene);
        _hudHandlung!.Visible = knoepfeAn && hud.Daumen && haupt is not null && lage.Handlung is not null;
        if (_hudHandlung.Visible && haupt is { } h && lage.Handlung is { } lh)
        {
            _hudHandlung.Symbol = SpielHud.Symbol(h);
            _hudHandlung.TooltipText = h.Name;
            HudRundLegen(_hudHandlung, lh, m);
        }
        _hudName!.Visible = _hudHandlung.Visible && lage.Name is not null;
        if (_hudName.Visible && lage.Name is { } ecke)
        {
            _hudName.Position = new Vector2((float)ecke.X * m, (float)ecke.Y * m);
            _hudName.Size = _hudName.GetCombinedMinimumSize();
        }
        var (ichMoeglich, ichAn, ichName) = (false, false, "");
        KameraIchZustand(ref ichMoeglich, ref ichAn, ref ichName);
        _hudIch!.Visible = knoepfeAn && ichMoeglich && lage.Ich is not null;
        if (_hudIch.Visible && lage.Ich is { } li)
        {
            _hudIch.TooltipText = ichName;
            if (_hudIch.Leuchtet != ichAn)
            {
                _hudIch.Leuchtet = ichAn;
                _hudIch.QueueRedraw();
            }
            HudRundLegen(_hudIch, li, m);
        }
        // untere Tafel beim Einrichten (oben vor der eigenen Anordnung gelegt): ihr Platz zaehlt wie Frei.Unten der App nicht zum
        // Bereich der Sticks
        HudHaltungenLegen(spiel, breite, hoehe, m, knoepfeAn);
        var zahl = hud.OffenZahl(spiel);
        _hudHandy!.Visible = knoepfeAn && lage.Telefon is not null;
        if (_hudHandy.Visible && lage.Telefon is { } lt)
        {
            _hudHandy.TooltipText = SpielHud.HandyName(zahl);
            HudRundLegen(_hudHandy, lt, m);
        }
        var zahlText = SpielHud.HandyZahlText(zahl);
        _hudHandyZahl!.Visible = _hudHandy.Visible && zahlText.Length > 0;
        if (_hudHandyZahl.Visible && lage.Telefon is { } t)
        {
            _hudHandyZahlText!.Text = zahlText;
            var zs = _hudHandyZahl.GetCombinedMinimumSize();
            // oben rechts am Symbol (halb darueber), nie ueber den Rand
            var zx = Math.Min((float)(t.X + (t.D * 0.2)) * m, bild.X - zs.X - 2);
            var zy = Math.Max((float)(t.Y - (t.D / 2)) * m - (zs.Y * 0.35f), 2);
            _hudHandyZahl.Position = new Vector2(zx, zy);
            _hudHandyZahl.Size = zs;
        }
        // PC: Anzeige „F: …“ unten mittig
        var f = hud.FAnzeige(spiel);
        if (f != _hudFText)
        {
            _hudFText = f;
            _hudF?.QueueFree();
            // Weisung GP-60 Fund C2 (Vergleich mit der App): der Knopf steht wie in der App in der unteren Karte
            // (SpielSeite: Schrift.Karte, Innenabstand 14/10/2/2, dazu Rand des Knopfs rechts und unten 8 und der Stapelabstand)
            _hudF = f is null ? null : HudKarte(HudKnopf(f, betont: true, HudHaupthandlung), 14, 10, 16, rechts: 2, unten: 11);
            if (_hudF is not null)
            {
                _hudF.TooltipText = f;
                _hudWurzel!.AddChild(_hudF);
            }
        }
        if (_hudF is not null)
        {
            _hudF.Visible = knoepfeAn;
        }
        if (_hudF is { Visible: true })
        {
            var fs = _hudF.GetCombinedMinimumSize();
            _hudF.Size = fs;
            _hudF.Position = new Vector2((bild.X - fs.X) / 2, bild.Y - HudP(SpielHud.Rand) - fs.Y);
        }
        // freier Bereich fuer Kamera-Versatz und Ortsschilder wie SpielSeite.FreiSetzen der App (Wunsch P2-B): oben die tiefere
        // Unterkante von Kopfzeile und Hinweis, unten ab der Oberkante der unteren Leiste (Anzeige „F: …“) bis zum Rand, sonst 0
        var obenFrei = Math.Max(_hudKopf.Position.Y + _hudKopf.Size.Y, _hudHinweis.Visible ? _hudHinweis.Position.Y + _hudHinweis.Size.Y : 0);
        var untenOben = einrichtenOben ?? (_hudF is { Visible: true } ? _hudF.Position.Y : bild.Y);
        KameraFreiBildpunkte = (Math.Clamp(obenFrei, 0, bild.Y), Math.Clamp(bild.Y - untenOben, 0, bild.Y));
        // Auswahl
        if (hud.AuswahlOffen && (!knoepfeAn || haupt is null))
        {
            hud.AuswahlZu();
        }
        _hudAuswahl!.Visible = hud.AuswahlOffen;
        if (_hudAuswahl.Visible)
        {
            HudAuswahlFuellen(spiel);
            // wie AuswahlLegen der App: so breit wie der Inhalt, hoechstens 300 Punkte (Weisung GP-60 Fund C2, Vergleich mit der App)
            _hudAuswahl.Size = Vector2.Zero;
            var a = _hudAuswahl.GetCombinedMinimumSize();
            a.X = Math.Min(a.X, Math.Min(HudP(300), bild.X - HudP(16)));
            var untenPc = _hudF is { Visible: true } ? _hudF.Position.Y / m : hoehe - 16;
            var (ax, ay) = hud.AuswahlEcke(breite, hoehe, (a.X / m, a.Y / m), lage, untenPc);
            _hudAuswahl.Position = new Vector2((float)ax * m, (float)ay * m);
            _hudAuswahl.Size = a;
        }
    }

    private void HudRundLegen(HudRund knopf, SpielHud.Rund r, float m)
    {
        var d = (float)r.D * m;
        // L4 Teil 2: mit eigener Anordnung bleibt die Trefferflaeche mindestens 40 Punkte (wie Treffer der App, Frage 1a A 1.9.0)
        knopf.Treffer = _hudEigene is not null && _hud is { Daumen: true } ? (float)KnopfAnordnung.Treffer(r.D) * m : 0f;
        knopf.Position = new Vector2(((float)r.X * m) - (d / 2), ((float)r.Y * m) - (d / 2));
        knopf.Size = new Vector2(d, d);
        if (knopf.Massstab != m)
        {
            knopf.Massstab = m;
            knopf.QueueRedraw();
        }
    }

    private float HudHinweisWunschBreite()
    {
        // Breite des Texts in einer Zeile plus Innenabstand und Symbol (die Leiste ist nur so breit wie ihr Text)
        var schrift = _hudHinweisRest!.GetThemeFont("font");
        var groesse = HudS("Normal");
        var fett = _hudHinweisFett!.Visible ? schrift.GetStringSize(_hudHinweisFett.Text, HorizontalAlignment.Left, -1, groesse).X * 1.06f : 0;
        var rest = _hudHinweisRest.Visible ? schrift.GetStringSize(_hudHinweisRest.Text, HorizontalAlignment.Left, -1, groesse).X : 0;
        var offen = _hudHinweisRolle!.Visible ? _hudHinweisGanz!.CustomMinimumSize.X : 0;
        // Innenabstand links 14 und rechts 10, Symbol 26 (8 Abstand + 18), dazu 4 Bildpunkte gegen Rundung (Text nie mit „…“, wenn er passt)
        return fett + rest + offen + HudP(14 + 10 + 26) + 4;
    }

    /// <summary>
    /// Offen: der ganze Text umbricht in der Breite bis vor das X (kurzer Text = schmale Leiste); hoechstens 40 % der Hoehe,
    /// darueber rollbar (wie <c>OffenHoeheSetzen</c> der App).
    /// </summary>
    private void HudHinweisOffenMasse(float platz, float bildHoehe)
    {
        var schrift = _hudHinweisGanz!.GetThemeFont("font");
        var fett = _hudHinweisTitel!.GetThemeFont("font");
        var groesse = HudS("Normal");
        float Zeilen(Font f, string text) => text.Split('\n').Select(z => f.GetStringSize(z, HorizontalAlignment.Left, -1, groesse).X).DefaultIfEmpty(0).Max();
        var breite = Math.Min(platz, Math.Max(Zeilen(schrift, _hudHinweisGanz.Text), _hudHinweisTitel.Visible ? Zeilen(fett, _hudHinweisTitel.Text) : 0) + 2);
        breite = Math.Max(HudP(40), breite);
        float Hoehe(Font f, string text) => f.GetMultilineStringSize(text, HorizontalAlignment.Left, breite, groesse, -1, TextServer.LineBreakFlag.WordBound | TextServer.LineBreakFlag.Mandatory).Y;
        var hoehe = Hoehe(schrift, _hudHinweisGanz.Text) + (_hudHinweisTitel.Visible ? Hoehe(fett, _hudHinweisTitel.Text) + HudP(2) : 0) + HudP(4);
        _hudHinweisGanz.CustomMinimumSize = new Vector2(breite, 0);
        _hudHinweisTitel.CustomMinimumSize = new Vector2(breite, 0);
        _hudHinweisRolle!.CustomMinimumSize = new Vector2(breite, Math.Min(bildHoehe * 0.4f, hoehe));
    }

    private void HudHinweisZeigen(SpielHud.HinweisBild b, bool daneben)
    {
        var an = b.Stufe != HinweisOben.Stufe.Aus;
        var stand = (b.Stufe, b.Fett, b.Rest, b.TextGanz, daneben);
        if (_hudHinweisZuletzt == stand && _hudHinweis!.Visible == an)
        {
            return;
        }
        _hudHinweisZuletzt = stand;
        _hudHinweis!.Visible = an;
        if (!an)
        {
            return;
        }
        var offen = b.Stufe == HinweisOben.Stufe.Offen;
        _hudHinweisZeile!.Visible = !offen;
        _hudHinweisRolle!.Visible = offen;
        _hudHinweisFett!.Text = b.Fett;
        _hudHinweisFett.Visible = b.Fett.Length > 0;
        _hudHinweisRest!.Text = b.Rest;
        _hudHinweisRest.Visible = b.Rest.Length > 0;
        _hudHinweisTitel!.Text = b.TitelGanz;
        _hudHinweisTitel.Visible = b.TitelGanz.Length > 0;
        _hudHinweisGanz!.Text = b.TextGanz;
        _hudHinweis.Modulate = new Color(1, 1, 1, (float)b.Deckkraft);
        _hudHinweisSymbol!.Zeichen = b.Symbol;
        _hudHinweisSymbol.QueueRedraw();
        _hudHinweis.TooltipText = b.Vorlesen;
    }

    private void HudAuswahlFuellen(StadtSpiel spiel)
    {
        var liste = SpielHud.AuswahlListe(spiel);
        var schluessel = string.Join("|", liste.Select(h => h.Aktion + "#" + h.Name));
        if (schluessel == _hudAuswahlSchluessel)
        {
            return;
        }
        _hudAuswahlSchluessel = schluessel;
        foreach (var k in _hudAuswahlListe!.GetChildren())
        {
            k.QueueFree();
        }
        foreach (var (aktion, name) in liste)
        {
            var knopf = HudKnopf(name, betont: true, () =>
            {
                if (_kern?.Spiel is { } s)
                {
                    _hud?.Ausfuehren(s, aktion);
                }
            });
            knopf.SizeFlagsHorizontal = Godot.Control.SizeFlags.ExpandFill;
            _hudAuswahlListe.AddChild(knopf);
        }
    }

    /// <summary>
    /// EE-W62h 10: welche Eingabe gerade echt benutzt wird (am PC Tastatur/Maus oder Controller), fuer die Schilder im Spiel. Gleiche Regeln
    /// wie die Arkade (<see cref="Arkade.ArkadeGeraet"/>): nur Tasten einer echten Tastatur (<see cref="Arkade.ArkadeGeraet.IstTastatur"/>),
    /// aus Fingern nachgebildete Mausereignisse zaehlen nicht, ein Stick erst ab halbem Ausschlag. Handy und Tablet zeigen ohnehin Finger-Knoepfe.
    /// </summary>
    private void HudEingabeArt(InputEvent e)
    {
        if (_hud is not { Daumen: false } hud)
        {
            return;
        }
        bool? controller = e switch
        {
            InputEventMouse { Device: (int)InputEvent.DeviceIdEmulation } => null,
            InputEventJoypadButton { Pressed: true } => true,
            InputEventJoypadMotion j when Math.Abs(j.AxisValue) > 0.5f => true,
            InputEventKey { Pressed: true } k when Arkade.ArkadeGeraet.IstTastatur(k.Keycode, DisplayServer.HasHardwareKeyboard()) => false,
            InputEventMouseButton { Pressed: true } => false,
            InputEventMouseMotion m when m.Relative.Length() > Arkade.ArkadeGeraet.MausWeg => false,
            _ => null,
        };
        if (controller is { } neu && neu != hud.Controller)
        {
            hud.Controller = neu;
            GD.Print("LERNPROBE eingabe_art=" + (neu ? "controller" : "tastatur"));
        }
    }

    /// <summary>Eingabe nach der Tafel (Haken aus P2-C): Taste F (Handeln) und H (Hinweis) nach der Tastenbelegung der Optionen.</summary>
    partial void HudEingabe(InputEvent e, ref bool verbraucht)
    {
        if (_hud is not { } hud || _kern?.Spiel is not { } spiel || TafelOffen || HudHandyOffen || e is not InputEventKey k)
        {
            return;
        }
        if (_anordnen is null && !OperatingSystem.IsAndroid() && GodotLernen.LernVollbild.EscImVollbild(k))
        {
            // A 1.69.1 (EE-W62j F4 a): im Vollbild verlaesst Escape erst das Vollbild wie die alte App (P8-56), erst dann zurueck
            GD.Print("STADT esc=vollbild_aus");
            GodotLernen.LernVollbild.Umschalten();
            verbraucht = true;
            return;
        }
        if (k is { Pressed: true, Echo: false, Keycode: Key.Escape } && _anordnen is null)
        {
            // EE-W62h 11: Escape im Spiel (keine Tafel, kein Handy offen) wie die Zurueck-Geste: speichern und zum Home-Bildschirm
            GD.Print("STADT zurueck_eingabe art=tastatur");
            Zurueck();
            verbraucht = true;
            return;
        }
        var taste = HudTaste(k);
        if (hud.HaltungTaste(taste) is { } haltung)
        {
            // wie die App: Leertaste springt, C kniet (ducken), X legt hin (kriechen), frei belegbar
            if (k.Pressed && !k.Echo)
            {
                HudHaltung(spiel, haltung);
            }
            verbraucht = true;
        }
        else if (hud.Aufgabe(taste) == Tastenbelegung.Auftraege && k.Pressed && !k.Echo && !spiel.Einrichten)
        {
            // wie die App: die Taste „Aufträge“ oeffnet das Spiel-Handy (Reiter Offen)
            HudHandyZeigen(SpielHud.Reiter.Offen);
            verbraucht = true;
        }
        else if (hud.IstHandeln(taste))
        {
            if (k.Pressed && !k.Echo)
            {
                hud.Druecken(HudJetzt);
            }
            else if (!k.Pressed)
            {
                HudLoslassen();
            }
            verbraucht = true;
        }
        else if (hud.IstHinweis(taste) && k.Pressed && !k.Echo)
        {
            hud.HinweisTippen(spiel);
            verbraucht = true;
        }
    }

    /// <summary>
    /// Haltung ueber den Kern (Taste oder Knopf); der Hinweis (gelungen oder warum nicht) geht wie in der App an den Bildschirmleser
    /// (Umstieg Godot GU-02 L5, Sammelliste 550).
    /// </summary>
    private void HudHaltung(StadtSpiel spiel, string aufgabe) => HudVorlesen(SpielHud.HaltungAusfuehren(spiel, aufgabe) ?? "");

    /// <summary>Haltungs-Knopf losgelassen: kurz = tippen; lang oder nach unten gewischt hat <see cref="HudHaltungTakt"/> schon ausgeloest.</summary>
    private void HudHaltungLoslassen(HaltungKnopf.Knopf art)
    {
        if (_hudHaltungDruck is { } d && d.Knopf == art && !d.Ausgeloest && _kern?.Spiel is { } spiel
            && SpielHud.HaltungAufgabe(art, spiel.Koerper, lang: false) is { } aufgabe)
        {
            HudHaltung(spiel, aufgabe);
        }
        _hudHaltungDruck = null;
    }

    /// <summary>Gehalten ab <see cref="HaltungKnopf.LangAb"/> oder (Hinknien) nach unten gewischt ab <see cref="HaltungKnopf.WischAb"/> = lang.</summary>
    private void HudHaltungTakt(StadtSpiel spiel)
    {
        if (_hudHaltungDruck is not { Ausgeloest: false } d)
        {
            return;
        }
        var weg = (_hudHaltungen[d.Knopf].Zeiger - d.Start) / TafelMassstab;
        var gewischt = d.Knopf == HaltungKnopf.Knopf.Knien && weg.Y >= HaltungKnopf.WischAb && weg.Y > Math.Abs(weg.X);
        if (gewischt || (HudJetzt - d.Ab).TotalSeconds >= HaltungKnopf.LangAb)
        {
            _hudHaltungDruck = d with { Ausgeloest = true };
            if (SpielHud.HaltungAufgabe(d.Knopf, spiel.Koerper, lang: true) is { } aufgabe)
            {
                HudHaltung(spiel, aufgabe);
            }
        }
    }

    /// <summary>L4 Teil 2: freier Bereich dieses Bilds in Punkten wie GrundBereich der App (Kopfzeile, untere Tafel beim Einrichten).</summary>
    private Sticks.Bereich _hudGrund;

    /// <summary>L4 Teil 2: sicherer Rand dieses Bilds (fuer den Bearbeiten-Modus).</summary>
    private (double L, double O, double R, double U) _hudSicherRand;

    private PanelContainer? _hudPasstNicht;
    private bool _hudPasstNichtGezeigt;
    private double _hudPasstNichtBis;

    /// <summary>
    /// L4 Teil 2: passt die gemerkte Anordnung hier nicht (es gilt der Standard), steht einmal je Runde 4 Sekunden lang mittig der
    /// Hinweis „Deine Knöpfe passen hier nicht hin …“ (wie PasstNichtZeigen der App; dunkle Pille, weisser Text, nicht antippbar).
    /// </summary>
    private void HudPasstNichtTakt(bool passtNicht, Vector2 bild)
    {
        var jetzt = HudJetzt.TotalSeconds;
        // erst, wenn das Spiel zu sehen ist (nicht hinter dem Startbild, sonst liefen die 4 Sekunden ungesehen ab)
        if (passtNicht && !_hudPasstNichtGezeigt && _ladeFertig && _startbild is null)
        {
            _hudPasstNichtGezeigt = true;
            _hudPasstNichtBis = jetzt + 4;
            if (_hudPasstNicht is null)
            {
                var text = HudLabel(SpielProbeTexte.AnordnenPasstNicht, "Klein");
                text.AddThemeColorOverride("font_color", Colors.White);
                text.HorizontalAlignment = HorizontalAlignment.Center;
                text.AutowrapMode = TextServer.AutowrapMode.WordSmart;
                _hudPasstNicht = HudKarte(text, 14, 6, 16, rand: false);
                ((StyleBoxFlat)_hudPasstNicht.GetThemeStylebox("panel")).BgColor = new Color(20 / 255f, 28 / 255f, 36 / 255f, 200 / 255f);
                _hudPasstNicht.MouseFilter = Control.MouseFilterEnum.Ignore;
                _hudWurzel!.AddChild(_hudPasstNicht);
            }
        }
        var sichtbar = _hudPasstNicht is not null && jetzt < _hudPasstNichtBis;
        if (_hudPasstNicht is not { } p)
        {
            return;
        }
        p.Visible = sichtbar;
        if (sichtbar)
        {
            var breite = Math.Min(HudP(560), bild.X - HudP(32));
            ((Label)p.GetChild(0)).CustomMinimumSize = new Vector2(breite - HudP(28), 0);
            p.Size = Vector2.Zero;
            var g = p.GetCombinedMinimumSize();
            p.Size = g;
            p.Position = (bild - g) / 2;
        }
    }

    /// <summary>Start-Test und Bilder: der Hinweis „passt hier nicht“ wurde in dieser Runde gezeigt.</summary>
    internal bool HudPasstNichtGezeigt => _hudPasstNichtGezeigt;

    /// <summary>Luecke L4: wirksame eigene Anordnung der Knoepfe in diesem Bild (null = Standard).</summary>
    private Dictionary<KnopfAnordnung.Knopf, KnopfAnordnung.Platz>? _hudEigene;

    /// <summary>
    /// Luecke L4: sicherer Rand des Geraets (Kerbe, Systemleisten) in Punkten der Spielflaeche, wie <c>SpielSeite.SicherRand</c> der App;
    /// am PC und ohne Angabe 0.
    /// </summary>
    private (double L, double O, double R, double U) HudSicher(float m)
    {
        if (_hud is not { Daumen: true } || m <= 0)
        {
            return default;
        }
        var fenster = DisplayServer.WindowGetSize();
        var sicher = DisplayServer.GetDisplaySafeArea();
        if (sicher.Size.X <= 0 || sicher.Size.Y <= 0 || fenster.X <= 0 || fenster.Y <= 0)
        {
            return default;
        }
        return (Math.Max(0, sicher.Position.X) / m, Math.Max(0, sicher.Position.Y) / m,
            Math.Max(0, fenster.X - sicher.End.X) / m, Math.Max(0, fenster.Y - sicher.End.Y) / m);
    }

    /// <summary>Haltungs-Knoepfe, Tastenschilder und Sticks legen (wie DaumenSetzen und SticksZeichnen der App).</summary>
    private void HudHaltungenLegen(StadtSpiel spiel, double breite, double hoehe, float m, bool knoepfeAn)
    {
        var hud = _hud!;
        var oben = _hudGrund.Oben;
        HudHaltungTakt(spiel);
        var bilder = knoepfeAn ? hud.Haltungen(spiel, breite, hoehe, oben, _hudEigene) : [];
        foreach (var (art, rund) in _hudHaltungen)
        {
            var bild = bilder.FirstOrDefault(x => x.Art == art);
            rund.Visible = bild is not null;
            var (schild, text) = _hudTastenSchilder[art];
            schild.Visible = bild is { Taste: not null };
            if (bild is null)
            {
                continue;
            }
            if (rund.Symbol != bild.Symbol || rund.Leuchtet != bild.Leuchtet)
            {
                rund.Symbol = bild.Symbol;
                rund.Leuchtet = bild.Leuchtet;
                rund.QueueRedraw();
            }
            rund.TooltipText = bild.Name;
            HudRundLegen(rund, bild.Kreis, m);
            if (bild.Taste is { } t)
            {
                if (text.Text != t)
                {
                    text.Text = t;
                }
                schild.Size = Vector2.Zero;
                var ss = schild.GetCombinedMinimumSize();
                schild.Size = ss;
                schild.Position = new Vector2(((float)bild.Kreis.X * m) - (ss.X / 2), (float)(bild.Kreis.Y + (bild.Kreis.D / 2) + 4) * m);
            }
        }
        // Sticks: Bereich an P2-B, feste Sticks in Ruhe oder laufende unter dem Daumen
        var grund = _hudGrund;
        var bereich = hud.StickBereich(grund, bilder.Count > 0, _hudIch is { Visible: true }, _hudHandy is { Visible: true }, _hudEigene);
        KameraStickBereichSetzen(bereich);
        _hudStickBereich = (bereich, m);
    }

    /// <summary>
    /// Je Bild: die Sticks unter dem Daumen oder fest in Ruhe (wie vorher am Ende von HudHaltungenLegen); A 1.58.1: der Ring wird nur
    /// neu gezeichnet, wenn er sich aendert, der Knopf wird nur verschoben (<see cref="HudSticks"/>).
    /// </summary>
    private void HudSticksTakt()
    {
        if (_hud is not { } hud || _hudStickBereich is not { } sb)
        {
            return;
        }
        Sticks.Stick? links = null, rechts = null;
        KameraSticksZustand(ref links, ref rechts);
        // wie die App (SpielSeite.Sticks FesteSticks/SticksGesperrt): die festen Sticks bleiben auch beim Einrichten, nur das offene Handy sperrt sie
        var feste = hud.Daumen && !HudHandyOffen;
        _hudSticks!.Setzen(
            feste || links is not null ? SpielHud.Stick(links, feste ? sb.Bereich.FestLinks : null) : null,
            feste || rechts is not null ? SpielHud.Stick(rechts, feste ? sb.Bereich.FestRechts : null) : null,
            sb.M, _hudFarbeCard, _hudFarbeText, _hudFarbeAkzent);
    }

    // Farben der Sticks: einmal beim Bauen der Ebene gelesen (vorher je Bild aus dem Text der Farbe)
    private Color _hudFarbeCard, _hudFarbeText, _hudFarbeAkzent;

    /// <summary>Godot-Taste als Avalonia-Name (wie die Tastenbelegung der App speichert); Buchstaben und Ziffern.</summary>
    private static string? HudTaste(InputEventKey k)
    {
        var text = OS.GetKeycodeString(k.Keycode);
        return text.Length == 1 && text[0] is >= 'A' and <= 'Z' ? text
            : text.Length == 1 && text[0] is >= '0' and <= '9' ? "D" + text
            : text switch { "Space" => "Space", "Enter" => "Enter", _ => null };
    }

    // ---------- Spiel-Handy ----------

    /// <summary>Das Spiel-Handy oeffnen (Fenster „Handy“ mit X, Geraet mit Lautsprecher-Schlitz, Reiter wie die App).</summary>
    /// <remarks>
    /// A 1.67.10 (Weisung GU-45bv Punkt 9): Fenster und Geraet werden nur einmal gebaut (neu nur bei anderem Massstab, anderer Schrift
    /// oder Farbwelt, <see cref="HudHandyBauStand"/>); jeder Reiter ist eine eigene <see cref="HandySeite"/>, die nur Teile mit neuem
    /// Stand baut. Lenovo A 1.67.9: Bilder bis 212 ms beim Auf- und Zuklappen; im Container baute das Oeffnen bis 296 ms.
    /// </remarks>
    private void HudHandyZeigen(SpielHud.Reiter start)
    {
        if (_kern?.Spiel is not { } spiel || _hudWurzel is null)
        {
            return;
        }
        _hud?.AuswahlZu();
        HudHandyZu();
        BerichtEreignis("Handy auf");
        // P12-902 (3): wie die App (SpielSeite.Questlog) die Zeiten zu Fuss / mit dem Bus fuer den Reiter „Karte“ schon beim
        // Oeffnen des Handys im Hintergrund rechnen; bis A 1.62.0 begann die Rechnung erst beim Antippen von „Karte“
        spiel.BusZeitenVorbereiten();
        _hudReiter = SpielHud.Start(start, HudUebersichtMoeglich());
        // A 1.67.10: oeffnet jemand das Handy, waehrend es noch unsichtbar vorgebaut wird, ist es ab jetzt einfach offen
        HudVorbauWarmEnde();
        HudHandyBauen();
        _hudHandyFenster!.Visible = true;
        HudHandyReiterZeigen(_hudReiter);
        HudHandyLegen();
    }

    private string _hudHandyBau = "";
    private SpielAnbindung? _hudHandyKern;

    /// <summary>true, solange <see cref="HudHandyVorbauen"/> die Seiten baut (kein Ereignis „Reiter“ im Bericht).</summary>
    private bool _hudHandyVorbau;

    /// <summary>Schritt des Vorbaus: 0 keiner, 1 Seiten gebaut und warten auf die Zeiten der Karte, ab 2 Bilder mit unsichtbarem Fenster, -1 fertig.</summary>
    private int _hudVorbauSchritt;
    private readonly Stopwatch _hudVorbauUhr = new();
    private double _hudVorbauKnoten;

    /// <summary>Bilder, in denen das fertige Handy unsichtbar im Bild steht (Godot legt dabei alle Seiten an und schreibt die Texte).</summary>
    private const int HudVorbauBilder = 3;

    /// <summary>Das Handy steht gerade unsichtbar im Bild (<see cref="HudVorbauSchrittTakt"/>), es ist nicht „offen“.</summary>
    private bool HudHandyWarm => _hudVorbauSchritt >= 2;

    /// <summary>Fuer <see cref="LadeFolge"/>: das Handy ist fertig vorgebaut (oder es gibt keins vorzubauen).</summary>
    private bool HudHandyBereit => _hudVorbauSchritt <= 0;

    /// <summary>
    /// A 1.67.10 (Weisung GU-45bv Punkt 9, Messreihe Teil 58): Fenster und alle Reiter-Seiten des Spiel-Handys einmal bauen, sobald ein
    /// Spielstand offen ist: beim Start aus der App, bevor das Startbild weggeht (<see cref="LadeFolge"/> wartet darauf), nach Platzwahl
    /// oder Zugfahrt mit dem neuen Spielstand. Das Handy bleibt seit A 1.67.10 gebaut; ohne diesen Schritt baute das erste Oeffnen im
    /// Spiel Fenster, Seite und Kartenbild (im Container Aufruf 48 statt 28 ms beim ersten Oeffnen). Ablauf: Fenster und die Seiten
    /// Offen, Erledigt, Uebersicht sofort; die Karte, sobald die Zeiten zu Fuss/mit dem Bus im Hintergrund gerechnet sind (sonst
    /// wartet der Bau auf sie, im Container 460 ms); dann steht das Fenster <see cref="HudVorbauBilder"/> Bilder unsichtbar
    /// (durchsichtig, ohne Maus und Finger) im Bild, damit Godot die Seiten anlegt, die Texte setzt und das Bild der Stadt zeichnet:
    /// das kostet ein Oeffnen beim ersten Mal sonst im Spiel. Gegenprobe <c>--ohne-handy-vorbau</c>.
    /// </summary>
    private void HudHandyVorbauen()
    {
        if (Arg("--ohne-handy-vorbau") || _kern?.Spiel is not { } spiel || _hudWurzel is null || _hudEbene is null || HudHandyOffen)
        {
            return;
        }
        HudVorbauWarmEnde();
        _hudVorbauUhr.Restart();
        _hudVorbauKnoten = Performance.GetMonitor(Performance.Monitor.ObjectNodeCount);
        HudHandyBauen();
        spiel.BusZeitenVorbereiten();
        HudVorbauSeiten(r => r != SpielHud.Reiter.Karte);
        _hudVorbauSchritt = 1;
    }

    /// <summary>Seiten der Reiter bauen, fuer die <paramref name="welche"/> gilt (ohne Ereignis im Bericht, Fenster bleibt verborgen).</summary>
    private void HudVorbauSeiten(Func<SpielHud.Reiter, bool> welche)
    {
        var vorher = _hudReiter;
        _hudHandyVorbau = true;
        try
        {
            foreach (var r in ReiterListe().Where(welche))
            {
                HudHandyReiterZeigen(r);
            }
        }
        finally
        {
            _hudHandyVorbau = false;
            _hudReiter = vorher;
        }
    }

    /// <summary>Je Bild (auch hinter dem Startbild): den Vorbau weiterfuehren.</summary>
    private void HudVorbauSchrittTakt()
    {
        if (_hudVorbauSchritt <= 0)
        {
            return;
        }
        if (_kern?.Spiel is not { } spiel || _hudHandyFenster is not { } f || !IsInstanceValid(f))
        {
            _hudVorbauSchritt = 0;
            return;
        }
        if (_hudVorbauSchritt == 1)
        {
            // die Karte erst mit fertig gerechneten Zeiten (hoechstens 10 s warten, dann baut sie wie beim Oeffnen)
            if (!spiel.BusZeitenBereit && _hudVorbauUhr.Elapsed.TotalSeconds < 10)
            {
                return;
            }
            HudVorbauSeiten(r => r == SpielHud.Reiter.Karte);
            f.Modulate = HudVorbauDeckkraft();
            f.MouseBehaviorRecursive = Control.MouseBehaviorRecursiveEnum.Disabled;
            foreach (var s in _hudHandySeite.Values)
            {
                s.Box.Visible = true;
            }
            f.Visible = true;
            _hudVorbauSchritt = 2;
            HudHandyLegen();
            return;
        }
        if (++_hudVorbauSchritt < 2 + HudVorbauBilder)
        {
            f.Modulate = HudVorbauDeckkraft();
            return;
        }
        HudVorbauWarmEnde();
        f.Visible = false;
        _hudVorbauSchritt = -1;
        GD.Print(string.Create(CultureInfo.InvariantCulture,
            $"HANDY vorgebaut ms={_hudVorbauUhr.Elapsed.TotalMilliseconds:0} reiter={_hudHandySeite.Count} knoten={Performance.GetMonitor(Performance.Monitor.ObjectNodeCount) - _hudVorbauKnoten:+0;-0;0}"));
    }

    /// <summary>
    /// Deckkraft des Fensters in den Bildern des Vorbaus (<see cref="HandyStand.VorbauDeckend"/>). Godot zeichnet ein CanvasItem gar
    /// nicht, dessen Deckkraft unter <see cref="HandyStand.GodotZeichnetNichtUnter"/> liegt: durchsichtig legt Godot nur die Seiten an und setzt
    /// die Texte; Schriftzeichen, Kartenbild und Zeichenwege kommen erst beim ersten echten Oeffnen dran (Fund Teil 59: erstes Oeffnen
    /// der Karte bis 169 ms, ~60 ms ausserhalb von Logik und Zeichnen). Liegt eine deckende Ebene davor (Startbild Ebene 20,
    /// schwarzes Bild des Zugwechsels Ebene 6, das Handy liegt in Ebene 2), zeichnet der Vorbau das Fenster deshalb voll; sonst
    /// bleibt es durchsichtig. Gegenprobe <c>--handy-vorbau-durchsichtig</c>.
    /// </summary>
    private Color HudVorbauDeckkraft() =>
        HandyStand.VorbauDeckend(StartbildVorn, _zugWechsel && _zugDecke is { Visible: true }, Arg("--handy-vorbau-durchsichtig"))
            ? Colors.White
            : Colors.Transparent;

    /// <summary>Ende der unsichtbaren Bilder: Fenster wieder sichtbar zu machen, Maus und Finger wieder an, nur die Seite des Reiters.</summary>
    private void HudVorbauWarmEnde()
    {
        if (!HudHandyWarm || _hudHandyFenster is not { } f || !IsInstanceValid(f))
        {
            return;
        }
        _hudVorbauSchritt = -1;
        f.Modulate = Colors.White;
        f.MouseBehaviorRecursive = Control.MouseBehaviorRecursiveEnum.Inherited;
        foreach (var (art, s) in _hudHandySeite)
        {
            s.Box.Visible = art == _hudReiter;
        }
    }

    private HFlowContainer? _hudHandyReiterLeiste;
    private string _hudHandyReiterStand = "";
    private VBoxContainer? _hudHandySeiten;
    private readonly Dictionary<SpielHud.Reiter, HandySeite> _hudHandySeite = [];

    /// <summary>Was das gebaute Fenster festlegt: Massstab, Schrift, Farbwelt und die Ebene, in der es liegt.</summary>
    private string HudHandyBauStand() => string.Create(CultureInfo.InvariantCulture,
        $"{TafelMassstab} {M.Schrift.Faktor} {M.Bau.Hex("card_alt")} {M.Bau.Hex("text")} {M.Bau.Hex("border_hi")} {_hudEbene?.GetInstanceId()}");

    /// <summary>Fenster, Titel, Geraet und Rolle einmal bauen (verborgen); neu nur, wenn sich <see cref="HudHandyBauStand"/> aendert.</summary>
    private void HudHandyBauen()
    {
        var stand = HudHandyBauStand();
        // ein neuer Spielstand (Platzwahl, Zugfahrt, Figur-Anlage) baut alles neu: die Knoepfe der Seiten tragen Aktionen des alten
        if (_hudHandyFenster is { } alt && IsInstanceValid(alt) && stand == _hudHandyBau && ReferenceEquals(_hudHandyKern, _kern))
        {
            return;
        }
        _hudHandyKern = _kern;
        if (_hudHandyFenster is { } weg && IsInstanceValid(weg))
        {
            weg.QueueFree();
        }
        _hudHandyBau = stand;
        _hudHandySeite.Clear();
        _hudHandyReiterStand = "";
        var huelle = new Control { Visible = false };
        huelle.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        var abdunkeln = new ColorRect { Color = new Color(0, 0, 0, 0.45f) };
        abdunkeln.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        huelle.AddChild(abdunkeln);
        var titelZeile = new HBoxContainer();
        // Weisung GP-60 Fund C2/C3 (Vergleich mit der App): Fenster wie Dialog.ZeigenMitKreuz (Titel „Gross“, X ohne Flaeche,
        // Symbol 24 in text_dim mit Innenabstand 12, Karte hoechstens 560 breit mit Rand 16, Bildlauf ueber das ganze Geraet)
        var titel = HudLabel(SpielHud.HandyTitel, "Gross", fett: true);
        titel.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        titelZeile.AddChild(titel);
        var zu = new HudRund { Symbol = "close_rounded", Fuellung = Colors.Transparent, Rand = Colors.Transparent,
            SymbolFarbe = HudFarbe("text_dim"), SymbolAnteil = 0.5, CustomMinimumSize = new Vector2(HudP(48), HudP(48)), TooltipText = SpielHud.HandySchliessen };
        zu.Getippt += HudHandyZu;
        titelZeile.AddChild(zu);
        var reiter = new HFlowContainer();
        // wie WrapPanel der App ohne eigenen Abstand: den Rand rechts und unten (je 8) bringt der Knopf mit (Bau.Knopf wie
        // Schrift.Knopf); auf schmalen Handys brechen die Reiter wie in der App um (Fund C3)
        reiter.AddThemeConstantOverride("h_separation", 0);
        reiter.AddThemeConstantOverride("v_separation", 0);
        _hudHandyReiterLeiste = reiter;
        // je Reiter eine Seite (nur die gewaehlte ist sichtbar)
        var inhalt = new VBoxContainer();
        inhalt.AddThemeConstantOverride("separation", 0);
        inhalt.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        _hudHandySeiten = inhalt;
        var schlitz = new Panel { CustomMinimumSize = new Vector2(HudP(56), HudP(6)), SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter };
        schlitz.AddThemeStyleboxOverride("panel", new StyleBoxFlat
        {
            BgColor = HudFarbe("border_hi"),
            CornerRadiusTopLeft = (int)HudP(3), CornerRadiusTopRight = (int)HudP(3), CornerRadiusBottomLeft = (int)HudP(3), CornerRadiusBottomRight = (int)HudP(3),
        });
        var geraetSpalte = new VBoxContainer();
        geraetSpalte.AddThemeConstantOverride("separation", (int)HudP(8));
        // App: Schlitz mit Rand unten 8, dazu der Stapelabstand 8
        var schlitzRand = new MarginContainer();
        schlitzRand.AddThemeConstantOverride("margin_bottom", (int)HudP(8));
        schlitzRand.AddChild(schlitz);
        geraetSpalte.AddChild(schlitzRand);
        geraetSpalte.AddChild(reiter);
        geraetSpalte.AddChild(inhalt);
        var geraet = new PanelContainer { SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin };
        var b6 = (int)HudP(6);
        var r28 = (int)HudP(28);
        geraet.AddThemeStyleboxOverride("panel", new StyleBoxFlat
        {
            BgColor = HudFarbe("card_alt"), BorderColor = HudFarbe("border_hi"),
            BorderWidthLeft = b6, BorderWidthRight = b6, BorderWidthTop = b6, BorderWidthBottom = b6,
            CornerRadiusTopLeft = r28, CornerRadiusTopRight = r28, CornerRadiusBottomLeft = r28, CornerRadiusBottomRight = r28,
            // Avalonia: Innenabstand innerhalb des Rahmens; Godot misst ab der Aussenkante, darum Rahmen 6 + Abstand 12 (Fund C7)
            ContentMarginLeft = b6 + HudP(12), ContentMarginRight = b6 + HudP(12), ContentMarginTop = b6 + HudP(12), ContentMarginBottom = b6 + HudP(12),
        });
        geraet.AddChild(geraetSpalte);
        _hudHandyGeraet = geraet;
        // Bildlauf ueber das ganze Geraet, rechts Platz fuer die Scrollleiste (Dialog.RandFuerLeiste der App, 12)
        var rolle = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        // Fund C8 (GP-64): Bildlaufleiste wie die App (6 breit, Griff accent), dieselbe Regel wie die Tafel von P2-C
        LeisteStil(rolle);
        var randLeiste = new MarginContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        randLeiste.AddThemeConstantOverride("margin_right", (int)HudP(12));
        randLeiste.AddChild(geraet);
        rolle.AddChild(randLeiste);
        // A 1.64.0 (Weisung P12-916): Wischen an jeder Stelle des Geraets rollt (Haupt.HandyWischen.cs)
        HandyWischenEinrichten(rolle);
        titelZeile.AddThemeConstantOverride("separation", 0);
        var kopfAbstand = new MarginContainer();
        kopfAbstand.AddThemeConstantOverride("margin_bottom", (int)HudP(10));
        kopfAbstand.AddChild(titelZeile);
        var fensterSpalte = new VBoxContainer();
        fensterSpalte.AddThemeConstantOverride("separation", 0);
        fensterSpalte.AddChild(kopfAbstand);
        fensterSpalte.AddChild(rolle);
        var fenster = HudKarte(fensterSpalte, 16, 16, 16);
        huelle.AddChild(fenster);
        _hudHandyKarte = fenster;
        _hudHandyKopf = kopfAbstand;
        _hudHandyFenster = huelle;
        // ueber allem (auch ueber der Kopfzeile), wie das Fenster der App
        _hudEbene!.AddChild(huelle);
    }

    /// <summary>
    /// Reiter <paramref name="r"/> zeigen (beim Oeffnen und beim Antippen eines Reiters): Leiste der Reiter nur bei Aenderung neu,
    /// die Seite des Reiters abgleichen (<see cref="HandySeite"/>), die anderen Seiten verbergen.
    /// </summary>
    private void HudHandyReiterZeigen(SpielHud.Reiter r)
    {
        if (_kern?.Spiel is not { } spiel || _hudHandyReiterLeiste is not { } reiter || _hudHandySeiten is not { } seiten)
        {
            return;
        }
        _hudReiter = r;
        if (!_hudHandyVorbau)
        {
            BerichtEreignis("Reiter " + r);
        }
        var uebersicht = HudUebersichtMoeglich();
        var liste = SpielHud.Reiterliste(spiel, uebersicht);
        var leisteStand = r + "|" + string.Join("|", liste.Select(x => x.Reiter + "=" + x.Text));
        if (leisteStand != _hudHandyReiterStand)
        {
            _hudHandyReiterStand = leisteStand;
            foreach (var k in reiter.GetChildren())
            {
                reiter.RemoveChild(k);
                k.QueueFree();
            }
            foreach (var (art, text) in liste)
            {
                reiter.AddChild(HudKnopf(text, betont: art == r, () => HudHandyReiterZeigen(art)));
            }
        }
        if (!_hudHandySeite.TryGetValue(r, out var seite))
        {
            var box = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            box.AddThemeConstantOverride("separation", (int)HudP(10));
            seiten.AddChild(box);
            _hudHandySeite[r] = seite = new HandySeite(box);
        }
        foreach (var (art, s) in _hudHandySeite)
        {
            s.Box.Visible = art == r;
        }
        var gefuellt = false;
        if (r == SpielHud.Reiter.Uebersicht)
        {
            HudUebersichtFuellen(seite, () => HudHandyReiterZeigen(SpielHud.Reiter.Uebersicht), HudHandyZu, ref gefuellt);
        }
        else
        {
            HandyReiterFuellen(r, seite, HudHandyZu, ref gefuellt);
        }
        if (!gefuellt)
        {
            // Platz fuer den Teil, der diesen Reiter baut (Questlog P2-D, Karte P2-B)
            seite.Abgleichen([new HandyTeil("leer", () => HudLabel("", "Normal"))]);
        }
    }

    private PanelContainer? _hudHandyKarte;
    private PanelContainer? _hudHandyGeraet;
    private Control? _hudHandyKopf;

    /// <summary>
    /// Fenster wie Dialog der App: hoechstens 560 breit (Rand 16), Geraet hoechstens 460 breit links, Hoehe nach Inhalt bis zum
    /// Rand, senkrecht in der Mitte. Je Bild, weil sich die Hoehe mit dem Reiter aendert.
    /// </summary>
    private void HudHandyLegen()
    {
        if (_hudHandyFenster is not { Visible: true } || _hudHandyKarte is not { } karte || _hudHandyGeraet is not { } geraet || _hudHandyKopf is not { } kopf)
        {
            return;
        }
        var bild = GetViewport().GetVisibleRect().Size;
        var breite = Math.Max(0, Math.Min(HudP(560), bild.X - HudP(32)));
        var rahmen = 2 * Math.Max(1, (int)HudP(1));
        var innen = breite - HudP(32) - rahmen - HudP(12);
        geraet.CustomMinimumSize = new Vector2(Math.Min(HudP(460), innen), 0);
        var wunsch = HudP(32) + rahmen + kopf.GetCombinedMinimumSize().Y + geraet.GetCombinedMinimumSize().Y + 2;
        var hoehe = Math.Min(wunsch, bild.Y - HudP(32));
        karte.Position = new Vector2((bild.X - breite) / 2, (bild.Y - hoehe) / 2);
        karte.Size = new Vector2(breite, hoehe);
    }

    /// <summary>
    /// Reiter „Übersicht“: dieselben Bausteine wie die Seite der Tafel (<c>Tafel.UebersichtAlsReiter</c> von P2-C), gezeichnet wie
    /// die Tafel. Knoepfe, die eine Seite der Tafel oeffnen (Ticket, Platz wechseln), schliessen zuerst das Handy (wie die App).
    /// </summary>
    private void HudUebersichtFuellen(HandySeite seite, Action neu, Action schliessen, ref bool gefuellt)
    {
        if (_spielTafel is not { } tafel)
        {
            return;
        }
        // A 1.67.10 (GU-45bv Punkt 9): nur Teile mit neuem Stand bauen
        var teile = new List<HandyTeil>();
        foreach (var teil in tafel.UebersichtAlsReiter(neu, aktion => { schliessen(); aktion(); }))
        {
            teile.Add(new HandyTeil(HandyStand.Von(teil), () => TafelZeichnen(teil)));
        }
        seite.Abgleichen(teile);
        gefuellt = true;
    }

    /// <summary>Gibt es den Reiter „Übersicht“ (nur mit Spielstand und Figur, wie die App)?</summary>
    private bool HudUebersichtMoeglich() => _spielTafel is { HatFigur: true };

    // ---------- Bausteine ----------

    /// <summary>Feste Schrift des Tastenschilds (12 Punkte wie die App, nur mit dem Massstab der Tafel, ohne Schriftstufe).</summary>
    private int TastenSchildPunkte() => Math.Max(1, (int)MathF.Round((float)SpielHud.TastenSchildSchrift * TafelMassstab));

    private Label HudLabel(string text, string groesse, bool fett = false, string farbe = "text")
    {
        var l = new Label { Text = text, MouseFilter = Control.MouseFilterEnum.Ignore };
        l.AddThemeFontSizeOverride("font_size", HudS(groesse));
        l.AddThemeColorOverride("font_color", HudFarbe(farbe));
        l.AddThemeFontOverride("font", SchriftArt(fett));
        return l;
    }

    /// <summary>Karte wie <c>Schrift.Karte</c> der App: Flaeche card, Rand border 1, Ecken, Innenabstand.</summary>
    private PanelContainer HudKarte(Control inhalt, double waagerecht, double senkrecht, double ecke, double? rechts = null, bool rand = true,
        double? unten = null)
    {
        var e = ecke >= 999 ? 999 : (int)HudP(ecke);
        var r = rand ? Math.Max(1, (int)HudP(1)) : 0;
        var p = new PanelContainer();
        p.AddThemeStyleboxOverride("panel", new StyleBoxFlat
        {
            BgColor = HudFarbe("card"), BorderColor = HudFarbe("border"),
            BorderWidthLeft = r, BorderWidthRight = r, BorderWidthTop = r, BorderWidthBottom = r,
            CornerRadiusTopLeft = e, CornerRadiusTopRight = e, CornerRadiusBottomLeft = e, CornerRadiusBottomRight = e,
            // wie Border der App: Innenabstand innerhalb des Rahmens (Godot misst ab der Aussenkante)
            ContentMarginLeft = r + HudP(waagerecht), ContentMarginRight = r + HudP(rechts ?? waagerecht),
            ContentMarginTop = r + HudP(senkrecht), ContentMarginBottom = r + HudP(unten ?? senkrecht),
        });
        p.AddChild(inhalt);
        return p;
    }

    /// <summary>Knopf wie <c>Schrift.Knopf</c> der App (betont mit Verlauf primary, sonst card_alt mit Rand), gezeichnet wie die Tafel.</summary>
    private Godot.Control HudKnopf(string text, bool betont, Action klick) =>
        TafelZeichnen(Bau.Knopf(text, klick, betont ? "primary" : "ghost"))!;
}

/// <summary>Symbol als Linien (Raster 24 x 24, <see cref="SpielHudSymbole"/>), in der Mitte des Felds.</summary>
public partial class HudSymbol : Control
{
    public string Zeichen { get; set; } = "chevron_right";

    public Color Farbe { get; set; } = Colors.White;

    public override void _Draw()
    {
        var k = Math.Min(Size.X, Size.Y);
        HudZeichnen.Symbol(this, Zeichen, new Vector2((Size.X - k) / 2, (Size.Y - k) / 2), k, Farbe);
    }
}

/// <summary>
/// Runder Knopf wie <c>DaumenKnopf</c> der App: Kartenfarbe halb durchsichtig, Rand in der Textfarbe, Symbol als Linien; kurz
/// getippt oder gedrueckt/losgelassen (fuer den langen Druck). Mit <see cref="Ecke"/> ein Quadrat mit runden Ecken (X).
/// </summary>
public partial class HudRund : Control
{
    public string Symbol { get; set; } = "hand";

    public float Ecke { get; set; } = -1;

    public Color Fuellung { get; set; } = Color.FromHtml(Bau.Hex("card")) with { A = 0.5f };

    public Color Rand { get; set; } = Color.FromHtml(Bau.Hex("text")) with { A = 0.55f };

    public Color SymbolFarbe { get; set; } = Color.FromHtml(Bau.Hex("text"));

    /// <summary>Anteil des Symbols am Durchmesser (App: Rand 6 Punkte um das Symbol).</summary>
    public double SymbolAnteil { get; set; } = -1;

    /// <summary>
    /// Leuchtet wie DaumenKnopf.Setzen der App (aktiv): Grundfarbe accent fast deckend (0,9), Rand und Symbol in der Farbe, die
    /// auf accent lesbar ist (<c>Symbolfarbe.Auf</c>), leichter Schein.
    /// </summary>
    public bool Leuchtet { get; set; }

    /// <summary>
    /// Dunkle Scheibe wie die Haltungs-Knoepfe der App (Welle A 1.7.0): Flaeche #182028 mit Deckkraft 0,47, weisser Rand (0,59,
    /// Dicke 3 % des Durchmessers), weisse Figur mit Rand 17 % des Durchmessers.
    /// </summary>
    public bool Scheibe { get; set; }

    /// <summary>Bildpunkte je Punkt (TafelMassstab) fuer Masse in Punkten wie den Schein.</summary>
    public float Massstab { get; set; } = 1f;

    /// <summary>
    /// L4 Teil 2: Trefferflaeche (Durchmesser in Bildpunkten) um die Mitte, wenn sie groesser als der Knopf ist (eigene Anordnung:
    /// mindestens 40 Punkte, <c>KnopfAnordnung.Treffer</c>); 0 = nur der Knopf selbst.
    /// </summary>
    public float Treffer { get; set; }

    /// <summary>Liegt der Punkt (im Knopf gemessen) auf dem Knopf oder in seiner Trefferflaeche?</summary>
    public bool Trifft(Vector2 p) =>
        new Rect2(Vector2.Zero, Size).HasPoint(p) || (Treffer > 0 && p.DistanceTo(Size / 2) <= Treffer / 2);

    public override bool _HasPoint(Vector2 point) => Trifft(point);

    public event Action? Getippt;

    public event Action? Gedrueckt;

    public event Action? Losgelassen;

    private bool _unten;

    public HudRund()
    {
        MouseFilter = MouseFilterEnum.Stop;
        MouseDefaultCursorShape = CursorShape.PointingHand;
        Resized += QueueRedraw;
    }

    /// <summary>
    /// A 1.64.0 (Weisung P12-916): in der Rolle des Spiel-Handys (Haupt.HandyWischen.cs) nimmt der Knopf den Finger nicht weg:
    /// Druck und Ziehen gehen weiter an die Rolle, getippt ist er nur beim Loslassen ohne Ziehen (unter 12 Punkten wie die Tafel).
    /// </summary>
    public bool WischenDurch { get; set; }

    private Vector2 _druckBei;

    private void NotificationKnopf(int what)
    {
        // Godot: die Rolle beginnt zu ziehen, dann ist es kein Tippen mehr
        if (what == NotificationScrollBegin && _unten)
        {
            _unten = false;
            Losgelassen?.Invoke();
        }
        // A 1.67.2 (GU-45an): wie Godots TouchScreenButton (NOTIFICATION_VISIBILITY_CHANGED) ist ein Knopf, der verschwindet, los;
        // sein Loslassen bekaeme er sonst nie (Godot gibt es nur an sichtbare Oberflaeche)
        else if (what == NotificationVisibilityChanged && !IsVisibleInTree())
        {
            Abbrechen();
        }
    }

    /// <summary>
    /// A 1.67.2 (Weisung GU-45al, Meldung GU-76): Stelle (im Bild) des Zeigers, der den Knopf gerade drueckt (Maus oder Finger), fuer
    /// das Wischen am Hinknien-Knopf. Bis A 1.67.1 las das HUD dafuer die Maus, die es fuer einen zweiten Finger nicht gibt.
    /// </summary>
    public Vector2 Zeiger { get; private set; }

    /// <summary>Finger, der den Knopf gerade drueckt (-1 = keiner oder die Maus).</summary>
    private int _finger = -1;

    /// <summary>
    /// A 1.67.2 (Weisung GU-45an Punkt 1/3): alle runden Knoepfe los, ohne Tippen (das Spiel sieht das Loslassen nicht mehr:
    /// Fokus verloren, Pause, Abbruch durch das System). Ruft <c>Haupt.FingerAlleLos</c>.
    /// </summary>
    public static void AlleLos() => AlleLosen?.Invoke();

    private static event Action? AlleLosen;

    public override void _EnterTree() => AlleLosen += Abbrechen;

    public override void _ExitTree()
    {
        AlleLosen -= Abbrechen;
        Abbrechen();
    }

    /// <summary>Druck endet ohne Tippen (Finger oder Maus).</summary>
    public void Abbrechen()
    {
        _finger = -1;
        Los(Vector2.Zero, Zeiger, true);
    }

    public override void _GuiInput(InputEvent e)
    {
        // A 1.67.2 (Weisung GU-45al): am Geraet zaehlt jeder Finger (Godot bildet nur aus EINEM Finger eine Maus nach; lag schon ein
        // Daumen auf dem Stick, reagierte kein Knopf, und haengt dieser eine Finger, reagierte nie mehr einer). Die nachgebildete
        // Maus zaehlt dort nicht mehr, sonst kaeme ein Tippen doppelt. In der Rolle des Spiel-Handys (WischenDurch) wie bisher die
        // Maus: dort zieht die Rolle mit ihr.
        if (!WischenDurch && !Haupt.EingabeOhneLoesung && e is InputEventScreenTouch t)
        {
            if (t.Pressed && _finger < 0 && !_unten)
            {
                _finger = t.Index;
                Druck(t.Position, GetGlobalTransformWithCanvas() * t.Position);
            }
            else if (!t.Pressed && t.Index == _finger)
            {
                _finger = -1;
                Los(t.Position, GetGlobalTransformWithCanvas() * t.Position, t.Canceled);
            }
            AcceptEvent();
            return;
        }
        if (!WischenDurch && !Haupt.EingabeOhneLoesung && e is InputEventScreenDrag d)
        {
            if (d.Index == _finger)
            {
                Zeiger = GetGlobalTransformWithCanvas() * d.Position;
            }
            AcceptEvent();
            return;
        }
        if (e is InputEventMouseButton { ButtonIndex: MouseButton.Left } m)
        {
            if (!WischenDurch && !Haupt.EingabeOhneLoesung && m.Device == InputEvent.DeviceIdEmulation)
            {
                AcceptEvent();
                return;
            }
            if (m.Pressed)
            {
                Druck(m.Position, m.GlobalPosition);
            }
            else if (_unten)
            {
                Los(m.Position, m.GlobalPosition, false);
            }
            if (!WischenDurch)
            {
                AcceptEvent();
            }
        }
        else if (e is InputEventMouseMotion mm && _unten && _finger < 0)
        {
            Zeiger = mm.GlobalPosition;
        }
    }

    /// <summary>A 1.67.2 (GU-45al Punkt 2): jeder Druck (false) und jedes Tippen (true) eines runden Knopfs, fuer die Eingabe-Messung.</summary>
    public static event Action<bool>? Gezaehlt;

    private void Druck(Vector2 hier, Vector2 global)
    {
        Gezaehlt?.Invoke(false);
        _unten = true;
        _druckBei = global;
        Zeiger = global;
        Gedrueckt?.Invoke();
    }

    private void Los(Vector2 hier, Vector2 global, bool abgebrochen)
    {
        if (!_unten)
        {
            return;
        }
        _unten = false;
        Zeiger = global;
        Losgelassen?.Invoke();
        if (!abgebrochen && Trifft(hier) && (!WischenDurch || global.DistanceTo(_druckBei) < 12))
        {
            Gezaehlt?.Invoke(true);
            Getippt?.Invoke();
        }
    }

    /// <summary>
    /// Zeichnet den Knopf (Flaeche, Rand, Schein, Symbol) in <paramref name="c"/>: bis A 1.67.9 direkt im Bild, seit A 1.67.10 einmal
    /// je Aenderung in das Bild des Knopfs (<see cref="AlsBild"/>, Haupt.HudRundBild.cs).
    /// </summary>
    internal void Malen(CanvasItem c)
    {
        var d = Math.Min(Size.X, Size.Y);
        var mitte = Size / 2;
        if (Ecke >= 0)
        {
            var box = new StyleBoxFlat { BgColor = Fuellung };
            box.SetCornerRadiusAll((int)Ecke);
            c.DrawStyleBox(box, new Rect2(Vector2.Zero, Size));
        }
        else if (Leuchtet || Scheibe)
        {
            // Rand des Kreises wie DaumenKnopf.Setzen (Scheibe 3 % des Durchmessers, sonst 1,5), Symbol mit Rand 17 % bzw. 6
            var dicke = Scheibe ? Math.Max(1f, d * 0.03f) : 1.5f;
            var s0 = SymbolAnteil > 0 ? (float)(d * SymbolAnteil) : Scheibe ? d * (1 - (2 * 0.17f)) : d - 12;
            Color fuellung, rand, zeichen;
            if (Leuchtet)
            {
                var akzent = Color.FromHtml(Bau.Hex("accent"));
                var auf = Color.FromHtml(Symbolfarbe.Auf("#" + akzent.ToHtml(false)));
                // Schein wie die App (BoxShadow Blur 14, Spread 2, Deckkraft 160/255): Kreis um 2 Punkte groesser, weich auslaufend
                // (Gauss-Kante mit Sigma 7 Punkte als Ringe je Bildpunkt; Vergleichsbild GP-64: der Schein war zu schwach)
                var sigma = 7f * Massstab;
                var kante = (d / 2) + (2f * Massstab);
                for (var x = -2f * Massstab; x < 3f * sigma; x += 1f)
                {
                    var a = (160f / 255f) / (1f + Mathf.Exp(1.702f * x / sigma));
                    c.DrawArc(mitte, kante + x + 0.5f, 0, Mathf.Tau, 96, akzent with { A = a }, 1f, false);
                }
                (fuellung, rand, zeichen) = (akzent with { A = 0.9f }, auf with { A = 0.7f }, auf);
            }
            else
            {
                (fuellung, rand, zeichen) = (new Color(0x18 / 255f, 0x20 / 255f, 0x28 / 255f, 0.47f), Colors.White with { A = 0.59f }, Colors.White);
            }
            c.DrawCircle(mitte, d / 2, fuellung, true, -1, true);
            c.DrawArc(mitte, (d / 2) - (dicke / 2), 0, Mathf.Tau, 64, rand, dicke, true);
            HudZeichnen.Symbol(c, Symbol, mitte - new Vector2(s0 / 2, s0 / 2), s0, zeichen);
            return;
        }
        else
        {
            c.DrawCircle(mitte, d / 2, Fuellung, true, -1, true);
            c.DrawArc(mitte, (d / 2) - 0.75f, 0, Mathf.Tau, 64, Rand, 1.5f, true);
        }
        // App: Viewbox mit Rand 6 um das Raster 24 (gleich gross wie der Kreis abzueglich Rand)
        var s = SymbolAnteil > 0 ? (float)(d * SymbolAnteil) : d - 12;
        HudZeichnen.Symbol(c, Symbol, mitte - new Vector2(s / 2, s / 2), s, SymbolFarbe);
    }
}

/// <summary>Zeichnet ein Symbol aus <see cref="SpielHudSymbole"/> (Raster 24) in ein Quadrat.</summary>
public static class HudZeichnen
{
    public static void Symbol(CanvasItem c, string name, Vector2 ecke, float groesse, Color farbe)
    {
        var k = groesse / 24f;
        foreach (var t in SpielHudSymbole.Teile(name))
        {
            if (t.Kreis)
            {
                var (x, y) = t.Punkte[0];
                c.DrawCircle(ecke + (new Vector2((float)x, (float)y) * k), (float)t.Halbmesser * k, farbe, true, -1, true);
                continue;
            }
            var punkte = t.Punkte.Select(p => ecke + (new Vector2((float)p.X, (float)p.Y) * k)).ToArray();
            if (t.Dicke <= 0)
            {
                // Flaeche (Zeichen der Symbolschrift), ohne den doppelten Schlusspunkt
                var flaeche = punkte.Length > 1 && punkte[0] == punkte[^1] ? punkte[..^1] : punkte;
                c.DrawColoredPolygon(flaeche, farbe);
                continue;
            }
            // Godot legt bei geglaetteten Linien einen halb durchsichtigen Saum von etwa 1 Bildpunkt an: Kern um ihn schmaler,
            // damit die Linie so dick wirkt wie in der App (Vergleichsbild GP-64, Figur 1,5fach zu dick)
            // GU-13 F1: kleine Symbole (Knopf unter etwa 70 %) nicht dicker als in der App (SpielHudSymbole.Linie)
            var (dicke, kappen) = SpielHudSymbole.Linie(t.Dicke, k);
            c.DrawPolyline(punkte, farbe, dicke, true);
            if (!kappen)
            {
                continue;
            }
            // runde Enden und Ecken wie die App (StrokeLineCap/Join Round)
            foreach (var p in punkte)
            {
                c.DrawCircle(p, dicke / 2, farbe, true, -1, true);
            }
        }
    }
}

/// <summary>
/// Die Sticks wie <c>SpielSeite.SticksZeichnen</c> der App: Ring (Flaeche card, Rand text 3, Deckkraft 0,75) und Knopf (Flaeche
/// accent, Rand text 2, Halbmesser 0,45 des Rings); ein fester Stick ohne Daumen steht in Ruhe an seinem Platz. A 1.58.1 (Weisung
/// P12-814 Punkt 1 (3)): die Ringe zeichnet diese Flaeche nur neu, wenn sich ein Ring aendert; jeder Knopf ist ein eigenes Teil
/// (<see cref="HudStickKnopf"/>), das unter dem Daumen allein neu zeichnet (vorher wurden beide Sticks je Bewegung ganz neu gezeichnet).
/// Reihenfolge wie vorher: Ring links, Knopf links, Ring rechts, Knopf rechts (der rechte Ring liegt ueber dem linken Knopf).
/// </summary>
public partial class HudSticks : Control
{
    private SpielHud.StickBild? _links, _rechts;
    private float _m = 1;
    private Color _card, _text, _akzent;
    private readonly HudStickRing _ringLinks = new(), _ringRechts = new();
    private readonly HudStickKnopf _knopfLinks = new(), _knopfRechts = new();

    public HudSticks()
    {
        foreach (Control c in new Control[] { _ringLinks, _knopfLinks, _ringRechts, _knopfRechts })
        {
            c.MouseFilter = MouseFilterEnum.Ignore;
            AddChild(c);
        }
    }

    public void Setzen(SpielHud.StickBild? links, SpielHud.StickBild? rechts, float m, Color card, Color text, Color akzent)
    {
        if (links == _links && rechts == _rechts && m == _m && card == _card && text == _text && akzent == _akzent)
        {
            return;
        }
        (_links, _rechts, _m, _card, _text, _akzent) = (links, rechts, m, card, text, akzent);
        Teil(links, _ringLinks, _knopfLinks);
        Teil(rechts, _ringRechts, _knopfRechts);
    }

    private void Teil(SpielHud.StickBild? s, HudStickRing ring, HudStickKnopf knopf)
    {
        ring.Visible = knopf.Visible = s is not null;
        if (s is not { } b)
        {
            return;
        }
        var r = (float)b.R * _m;
        ring.Setzen(new Vector2((float)b.X, (float)b.Y) * _m, r, _m, _card, _text);
        // nur der Knopf zeichnet neu (an seiner Stelle, nicht ueber Position: Godot rundet die Lage von Bedienelementen auf ganze
        // Bildpunkte, der Knopf saesse dann bis zu einem halben Bildpunkt anders als bisher)
        knopf.Setzen(new Vector2((float)b.KnopfX, (float)b.KnopfY) * _m, (float)b.KnopfR * _m, _m, _akzent, _text,
            b.KnopfX == b.X && b.KnopfY == b.Y);
    }
}

/// <summary>
/// Ring eines Sticks (A 1.58.1): nur neu gezeichnet, wenn sich Mitte, Groesse oder Farbe aendern. A 1.67.10 (GU-105): als eigenes Bild
/// (<see cref="HudBild"/>, 1 statt 5 Aufrufe), dieselben Linien.
/// </summary>
public partial class HudStickRing : Control
{
    private (Vector2 Mitte, float R, float M, Color Card, Color Text) _w;
    private HudBild? _bild;

    /// <summary>Ring als eigenes Bild (Vorgabe); aus nur fuer den Bildvergleich direkt gegen Bild.</summary>
    public bool AlsBild { get; set; } = true;

    public override void _Ready() => SetNotifyTransform(true);

    public override void _Notification(int what)
    {
        if (what == NotificationTransformChanged)
        {
            QueueRedraw();
        }
    }

    public void Setzen(Vector2 mitte, float r, float m, Color card, Color text)
    {
        var w = (mitte, r, m, card, text);
        if (w != _w)
        {
            _w = w;
            QueueRedraw();
        }
    }

    public override void _Draw()
    {
        var (mitte, r, m, card, text) = _w;
        if (!AlsBild || HudRund.Direkt)
        {
            HudBild.Direkt(this);
            Malen(this);
            return;
        }
        _bild ??= new HudBild(Malen);
        var rand = r + 2;
        if (!_bild.Zeichnen(this, new Rect2(mitte - new Vector2(rand, rand), new Vector2(2 * rand, 2 * rand)),
            string.Create(CultureInfo.InvariantCulture, $"{mitte} {r} {m} {card} {text}")))
        {
            Malen(this);
        }
    }

    private void Malen(CanvasItem c)
    {
        var (mitte, r, m, card, text) = _w;
        c.DrawCircle(mitte, r, card with { A = card.A * 0.75f }, true, -1, true);
        c.DrawArc(mitte, r - (1.5f * m), 0, Mathf.Tau, 96, text with { A = text.A * 0.75f }, 3 * m, true);
    }
}

/// <summary>
/// Knopf eines Sticks (A 1.58.1): eigenes Teil, unter dem Daumen zeichnet nur er neu (der Ring bleibt). A 1.67.10 (GU-105): in Ruhe
/// (Knopf in der Mitte des Rings) als eigenes Bild (<see cref="HudBild"/>, 1 statt 5 Aufrufe); unter dem Daumen bewegt er sich um
/// Bruchteile eines Bildpunkts, das Bild entstuende in jedem Bild neu, darum dann direkt wie bisher.
/// </summary>
public partial class HudStickKnopf : Control
{
    private (Vector2 Mitte, float K, float M, Color Akzent, Color Text, bool Ruhe) _w;
    private HudBild? _bild;

    public void Setzen(Vector2 mitte, float k, float m, Color akzent, Color text, bool ruhe)
    {
        var w = (mitte, k, m, akzent, text, ruhe);
        if (w != _w)
        {
            _w = w;
            QueueRedraw();
        }
    }

    public override void _Ready() => SetNotifyTransform(true);

    public override void _Notification(int what)
    {
        if (what == NotificationTransformChanged)
        {
            QueueRedraw();
        }
    }

    public override void _Draw()
    {
        var (mitte, k, m, akzent, text, ruhe) = _w;
        if (!ruhe || HudRund.Direkt)
        {
            HudBild.Direkt(this);
            Malen(this);
            return;
        }
        _bild ??= new HudBild(Malen);
        var rand = k + 2;
        if (!_bild.Zeichnen(this, new Rect2(mitte - new Vector2(rand, rand), new Vector2(2 * rand, 2 * rand)),
            string.Create(CultureInfo.InvariantCulture, $"{mitte} {k} {m} {akzent} {text}")))
        {
            Malen(this);
        }
    }

    private void Malen(CanvasItem c)
    {
        var (mitte, k, m, akzent, text, _) = _w;
        c.DrawCircle(mitte, k, akzent, true, -1, true);
        c.DrawArc(mitte, k - m, 0, Mathf.Tau, 64, text, 2 * m, true);
    }
}
