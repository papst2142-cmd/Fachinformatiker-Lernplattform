using System.Diagnostics;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Layout;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Avalonia.Platform.Storage;
using Lernplattform.Core.Daten;
using Lernplattform.Design;
using Update = Lernplattform.Aktualisierung.Aktualisierung;
using Lernplattform.Messung;
using Lernplattform.ViewModels;

namespace Lernplattform.Views;

/// <summary>
/// Phase 1, K6: Seitengeruest fuer PC und Handy in einem Aufbau. Breites Fenster:
/// Seitenleiste wie am PC; schmales Fenster (Handy hoch): untere Leiste mit 6
/// Eintraegen und Sammelseite "Lernen" wie am Handy. Hilfe und Suche als Symbole
/// in der Kopfleiste. Die Seiten werden beim ersten Oeffnen gebaut und danach
/// wiederverwendet; ein Wechsel von breit auf schmal baut nichts neu.
/// </summary>
public partial class MainView : UserControl
{
    /// <summary>Ab dieser Breite (Punkte) gilt der PC-Aufbau mit Seitenleiste.</summary>
    public const double BreitAb = 720;

    private readonly ContentControl _inhalt = new();
    // Sammelliste 543/545 (Weisung L-45): gebaute Seiten bleiben im Stapel und werden nur unsichtbar geschaltet; die Huelle
    // nimmt oben den Rahmenkopf einer eingebetteten Seite auf (frueher ein eigenes DockPanel um die Seite)
    private readonly Panel _stapel = new();
    private readonly DockPanel _huelle = new();
    private readonly Dictionary<string, Control> _seiten = new(StringComparer.Ordinal);
    private readonly TextBox _ergebnis = new() { IsReadOnly = true, TextWrapping = TextWrapping.Wrap, AcceptsReturn = true, MinHeight = 160 };
    private readonly TextBlock _zustand = new() { TextWrapping = TextWrapping.Wrap };
    private readonly Navigationsleisten _leisten;
    // A 0.12.2: Kopfzeile wie _appbar am Handy (Brotkrumen "BEREICH / SEITE", Version nur auf Start, Logo-Ring)
    private readonly TextBlock _krumeBereich = Schrift.Text("", "Klein", FontWeight.Bold);
    private readonly TextBlock _krumeSeite = Schrift.Text("", "Klein", FontWeight.Bold, "Pinsel.accent");
    private readonly TextBlock _krumeMitte = Schrift.Text("", "Klein", FontWeight.Bold);
    private readonly TextBlock _trennerMitte = Schrift.Text("/", "Klein", FontWeight.Normal, "Pinsel.muted");
    private readonly TextBlock _versionZeile = Schrift.Text(Core.Texte.Beschriftungen.Einsetzen(Core.Texte.Navigation.Fusszeile, Update.Anzeige), "Winzig", FontWeight.Normal, "Pinsel.muted");
    private readonly Control _logo = Logo();
    // Ab 160 % im schmalen Aufbau stehen die Brotkrumen in einer eigenen Zeile unter Logo und Symbolen
    // (LARGE_FACTOR): neben Logo, Hilfe und Suche blieben bei 384 Punkten nur etwa 200 fuer ein Wort
    // wie "ABSCHLUSSPROJEKT"
    private readonly Panel _kopfUnten = new StackPanel();
    private DockPanel? _kopf;
    private readonly Border _kopfleiste;
    // Phase 7 W4: Seite vor dem Spiel (Ziel von "Spiel verlassen") und ob gerade Vollbild gilt
    private string _vorSpiel = Seiten.Dashboard;
    private bool _vollbild;
    private StackPanel? _kopfTitel;
    private bool? _breit;
    private readonly Button _beendenOben;
    // Weisung P11-35: X nur auf Android im schmalen Aufbau (am PC und am Tablet quer steht "Programm beenden" in der
    // Seitenleiste bzw. es gibt das Fensterkreuz); der Start-Test schaltet es unter Linux fuer die Handy-Groessen ein
    private bool _beendenAmGeraet = OperatingSystem.IsAndroid();

    /// <summary>Weisung P11-35: X oben rechts (Start-Test, Fotos).</summary>
    public Button BeendenOben => _beendenOben;

    /// <summary>Nur Start-Test und Fotos: X wie auf Android zeigen (Handy-Groessen unter Linux).</summary>
    public void BeendenObenFuerTests(bool an)
    {
        _beendenAmGeraet = an;
        BeendenObenSichtbar();
    }

    private void BeendenObenSichtbar()
    {
        _beendenOben.IsVisible = _beendenAmGeraet && _breit == false;
        KopfAnordnen();
    }

    /// <summary>
    /// Weisung P11-35, Start-Test (Layoutpruefung je Schriftstufe und Groesse): im schmalen Aufbau ist das X sichtbar,
    /// hat den Namen "Programm beenden", liegt ganz im Fenster und ueberdeckt weder die Lupe noch den Seitentitel;
    /// im breiten Aufbau ist es verborgen. Rueckgabe null = in Ordnung, sonst der Fund.
    /// </summary>
    public string? BeendenObenFund()
    {
        if (_breit != false)
        {
            return _beendenOben.IsVisible ? "X oben rechts im breiten Aufbau sichtbar" : null;
        }
        if (!_beendenOben.IsVisible || _beendenOben.Bounds.Width <= 0)
        {
            return "X oben rechts fehlt im schmalen Aufbau";
        }
        if (Avalonia.Automation.AutomationProperties.GetName(_beendenOben) != Core.Texte.VorleseTexte.ProgrammBeenden)
        {
            return "X oben rechts ohne Namen";
        }
        Rect? Lage(Control c) => c.IsVisible && c.TranslatePoint(default, this) is { } p ? new Rect(p, c.Bounds.Size) : null;
        var x = Lage(_beendenOben)!.Value;
        if (x.X < -0.5 || x.Right > Bounds.Width + 0.5 || x.Y < -0.5)
        {
            return string.Create(CultureInfo.InvariantCulture, $"X oben rechts ragt aus dem Fenster ({x.X:0.#}..{x.Right:0.#} von {Bounds.Width:0.#})");
        }
        foreach (var (name, anderes) in ((string, Control?)[])[("Lupe", (_beendenOben.Parent as Panel)?.Children[1]), ("Seitentitel", _kopfTitel)])
        {
            if (anderes is not null && Lage(anderes) is { } r && r.Intersects(x.Deflate(0.5)))
            {
                return "X oben rechts ueberdeckt " + name;
            }
        }
        return null;
    }

    public static bool AutoModus => Environment.GetEnvironmentVariable("LERNPLATTFORM_MESSUNG_AUTO") == "1";

    public string AktuelleSeite { get; private set; } = Seiten.Dashboard;

    /// <summary>Welle A 0.98.0 (Weisung P12-315, Sammelliste 391): die zuletzt gebaute Ansicht (nur fuer die Touch-Probe im Emulator).</summary>
    public static MainView? Zuletzt { get; private set; }

    public MainView()
    {
        Zuletzt = this;
        InitializeComponent();
        // Datenordner-Probe (Phase 0, Spike D) beim Start wie frueher mit der Startseite,
        // damit die Android-Update-Probe nicht erst das Oeffnen der Optionen braucht
        try
        {
            Ablage.UpdateProbe(Update.PaketVersion);
        }
        catch (Exception fehler)
        {
            Core.Diagnose.Fehlerprotokoll.Schreiben(fehler);
        }
        _leisten = new Navigationsleisten(id => _ = ZeigeAsync(id));

        // Wie am Handy: Hilfe vor Suche, Symbole text_dim, rechts 6 Punkte Abstand
        // A 1.17.0 (Weisung P12-430, Entwurf P12-271): Hilfe mit dem Wegweiser aus Satz 3, die Lupe bleibt (Nico 4a)
        var hilfe = Symbolknopf(Core.Texte.Pruefungsteile.Symbole[Seiten.Hilfe], Seiten.Titel(Seiten.Hilfe), Seiten.Hilfe);
        var suche = Symbolknopf("SEARCH_ROUNDED", Seiten.Titel(Seiten.Suche), Seiten.Suche);
        var kopf = new DockPanel { Margin = new Thickness(0, 0, 6, 0) };
        // Patch A 0.37.0 (Weisung P11-35, Nico): am Handy (Kopfleiste ohne Seitenleiste) X rechts neben der Lupe,
        // beendet das Programm wie der Knopf "Programm beenden" (gleiche Schritte, ohne Rueckfrage)
        _beendenOben = Symbolknopf("CLOSE_ROUNDED", Core.Texte.VorleseTexte.ProgrammBeenden, null);
        _beendenOben.IsVisible = false;
        var symbole = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Children = { hilfe, suche, _beendenOben } };
        DockPanel.SetDock(symbole, Dock.Right);
        kopf.Children.Add(symbole);
        DockPanel.SetDock(_logo, Dock.Left);
        kopf.Children.Add(_logo);
        var trenner = Schrift.Text("/", "Klein", FontWeight.Normal, "Pinsel.muted");
        var krumen = new WrapPanel { ItemSpacing = 7, LineSpacing = 1, Children = { _krumeBereich, trenner, _krumeMitte, _trennerMitte, _krumeSeite } };
        _kopfTitel = new StackPanel { Spacing = 1, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(16, 6, 12, 6), Children = { krumen, _versionZeile } };
        _kopf = kopf;
        kopf.Children.Add(_kopfTitel);
        var kopfleiste = new Border { Child = new StackPanel { Children = { kopf, _kopfUnten } } }.Farbe(Border.BackgroundProperty, "Pinsel.bg");
        _kopfleiste = kopfleiste;
        Schrift.Geaendert += KopfAnordnen;
        // Flutter-Kopfzeile 56 hoch, waechst mit der Schrift
        kopfleiste.Bind(MinHeightProperty, kopfleiste.GetResourceObservable("Schrift.Normal", v => v is double d ? 56 * d / Schrift.Grundgroessen["Normal"] : 56));

        var raster = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("Auto,*"),
            RowDefinitions = new RowDefinitions("Auto,*,Auto"),
        };
        Grid.SetRowSpan(_leisten.Seitenleiste, 3);
        raster.Children.Add(_leisten.Seitenleiste);
        Grid.SetColumn(kopfleiste, 1);
        raster.Children.Add(kopfleiste);
        Grid.SetColumn(_inhalt, 1);
        Grid.SetRow(_inhalt, 1);
        raster.Children.Add(_inhalt);
        _huelle.Children.Add(_stapel);
        _inhalt.Content = _huelle;
        SeitenSicht.VorRessourcenwechsel += UnsichtbareAushaengen;
        Grid.SetColumn(_leisten.UntereLeiste, 1);
        Grid.SetRow(_leisten.UntereLeiste, 2);
        raster.Children.Add(_leisten.UntereLeiste);

        // Ebene fuer Hinweis- und Rueckfragefenster ueber allen Seiten (Phase 2)
        var ebene = new Panel { IsVisible = false };
        Dialog.Ebene(ebene);
        // A 1.20.0 (W2, Nico 3a): Ebene fuer "Groß öffnen" einer Ausgabe oder eines Datenauszugs, unter allen anderen Ebenen
        var grossesBlatt = new Panel { IsVisible = false };
        AnlageGross.Ebene(grossesBlatt);
        // W3: Ebene fuer Kurzhinweise (show_badge_toast) unter den Fenstern, laesst Klicks daneben durch
        var hinweise = new Panel { IsVisible = false };
        Kurzhinweis.Ebene(hinweise);
        // W4: Ebene fuer den Rundgang ueber allen Seiten, unter den Hinweisfenstern
        var rundgang = new Panel { IsVisible = false };
        RundgangEbene.Ebene(rundgang);
        // Phase 10 W1 (Weisung P9-13, Nico 5): kleine Ladeanzeige beim Nachladen einer Fachrichtung (ab 0,3 s wie beim
        // Spiel, ein schnelles Nachladen blitzt nicht auf); sperrt nichts, Klicks gehen durch
        _nachladeRing = new VerlaufRing(0, "accent", "accent2", 5) { Width = 28, Height = 28 };
        var nachladeText = Schrift.Text(Core.Texte.FachrichtungTexte.Nachladen, "Normal", FontWeight.SemiBold);
        nachladeText.TextWrapping = TextWrapping.Wrap;     // grosse Schrift am Handy: Umbruch statt ueber den Rand
        nachladeText.VerticalAlignment = VerticalAlignment.Center;
        _nachladeRing.Margin = new Thickness(0, 0, 12, 0);
        DockPanel.SetDock(_nachladeRing, Dock.Left);
        _nachladeAnzeige = Schrift.Karte(new DockPanel { Children = { _nachladeRing, nachladeText } });
        _nachladeAnzeige.Padding = new Thickness(18, 12);
        _nachladeAnzeige.Margin = new Thickness(16);
        _nachladeAnzeige.HorizontalAlignment = HorizontalAlignment.Center;
        _nachladeAnzeige.VerticalAlignment = VerticalAlignment.Center;
        _nachladeAnzeige.IsHitTestVisible = false;
        _nachladeAnzeige.IsVisible = false;
        _nachladeTakt = new DispatcherTimer(TimeSpan.FromMilliseconds(50), DispatcherPriority.Background, (_, _) => NachladeanzeigeSetzen());
        // Phase 11 W2 (Weisung P11-20): unsichtbarer Ansagetext fuer den Screenreader (Kurzhinweise, Fenster)
        Content = new Panel { Children = { new Border { Child = raster }.Farbe(Border.BackgroundProperty, "Pinsel.bg"), grossesBlatt, _nachladeAnzeige, hinweise, rundgang, ebene, Ansage.Ziel() } };
        Programm.Zustand.Fehlermeldung = text => Dispatcher.UIThread.Post(() => _ = Dialog.Zeigen(Core.Texte.KartenTexte.Datenbankfehler, text, Dialog.Ok));
        _inhalt.Farbe(ContentControl.ForegroundProperty, "Pinsel.text");
        Zeige(Seiten.Dashboard);
        // Phase 9 W2: nach der Wahl in den Optionen die Inhalte der neuen Fachrichtung zeigen
        Programm.Zustand.AusbildungGeaendert += () => SichtPruefen();
        // L10 (refresh_after_sync): nach einem Abgleich mit neuen oder entfernten Eintraegen die offene Seite neu rechnen
        Programm.AbgleichDienst.Fertig += (ergebnis, _) =>
        {
            if (ergebnis is { } e && (e.Erhalten > 0 || e.Entfernt > 0))
            {
                NachAbgleich();
            }
            // W4: Fachrichtung von einem anderen Geraet (Merker ausbildung_zuletzt, Frage 2 a)
            if (ergebnis is not null)
            {
                Dispatcher.UIThread.Post(async () => await AusbildungAnderswoAsync());
                // Welle A 0.91.0: kennt der Lernstand Inhalte, die hier fehlen, einmal der Hinweis aufs Fachrichtungs-Paket
                Dispatcher.UIThread.Post(async () => await Programm.FachrichtungsPaketDienst.NachAbgleichAsync());
            }
        };
        // Welle A 0.91.0: nach Laden oder Entfernen eines Fachrichtungs-Pakets die Seiten mit Lerninhalten neu bauen
        Programm.Zustand.InhalteGeaendert += () => Dispatcher.UIThread.Post(SeitenNeu);
        // Strg+F wie am PC (root.bind("<Control-f>")): Suche zeigen, Feld fokussieren
        AddHandler(KeyDownEvent, (_, e) =>
        {
            if (e.Key == Key.F && e.KeyModifiers.HasFlag(KeyModifiers.Control) && Dialog.Offen is null && RundgangEbene.Offen is null)
            {
                e.Handled = true;
                _ = ZeigeAsync(Seiten.Suche);
            }
            // Phase 8 W8 (Sammelliste 131/133): Vollbild ein und aus (Standard F11) auf jeder Seite;
            // nicht, solange die Tastenbelegung auf eine neue Taste wartet
            else if (!Lernplattform.Spiel.Vollbild.TasteWartet && e.KeyModifiers == KeyModifiers.None
                && Core.Spiel.Probe.Tastenbelegung.Aktuell.AufgabeFuer(e.Key.ToString()) == Core.Spiel.Probe.Tastenbelegung.Vollbild)
            {
                e.Handled = true;
                Lernplattform.Spiel.Vollbild.Umschalten();
            }
        }, Avalonia.Interactivity.RoutingStrategies.Tunnel);
        // Weisung P8-56 (Nico, Wahl b): Esc verlaesst das Vollbild; am Fenster (auch ohne Fokus in der Ansicht) und erst
        // nach allen anderen (Bubble, nicht behandelt): ein offenes Fenster, der Rundgang und die Spielseite (Esc = zurueck)
        // behalten ihr Esc
        AttachedToVisualTree += (_, _) => TopLevel.GetTopLevel(this)?.AddHandler(KeyDownEvent, EscVollbild, Avalonia.Interactivity.RoutingStrategies.Bubble);
        DetachedFromVisualTree += (_, e) => (e.RootVisual as TopLevel)?.RemoveHandler(KeyDownEvent, EscVollbild);
        // Weisung L-49 (Plan V): jede Eingabe (Zeiger, Taste, Rad) beendet die Ruhe, in der vorgebaut wird
        AttachedToVisualTree += (_, _) =>
        {
            if (TopLevel.GetTopLevel(this) is { } oben)
            {
                const Avalonia.Interactivity.RoutingStrategies Wege = Avalonia.Interactivity.RoutingStrategies.Tunnel | Avalonia.Interactivity.RoutingStrategies.Bubble;
                oben.AddHandler(PointerPressedEvent, EingabeUnruhe, Wege, handledEventsToo: true);
                oben.AddHandler(PointerMovedEvent, EingabeUnruhe, Wege, handledEventsToo: true);
                oben.AddHandler(PointerWheelChangedEvent, EingabeUnruhe, Wege, handledEventsToo: true);
                oben.AddHandler(KeyDownEvent, EingabeUnruhe, Wege, handledEventsToo: true);
            }
        };
        DetachedFromVisualTree += (_, e) =>
        {
            if (e.RootVisual is TopLevel oben)
            {
                oben.RemoveHandler(PointerPressedEvent, EingabeUnruhe);
                oben.RemoveHandler(PointerMovedEvent, EingabeUnruhe);
                oben.RemoveHandler(PointerWheelChangedEvent, EingabeUnruhe);
                oben.RemoveHandler(KeyDownEvent, EingabeUnruhe);
            }
        };
        // Patch A 0.41.1 (Sammelliste 218): am Handy den Wunsch "Systemleisten aus" an Avalonia geben, damit er nach dem
        // Start und nach der Rueckkehr aus dem Hintergrund bleibt (Lernplattform.Spiel.Vollbild.Leisten). Am PC hat
        // Avalonia keinen InsetsManager (Windows, X11, macOS: null), dort aendert sich nichts.
        AttachedToVisualTree += (_, _) =>
        {
            Lernplattform.Spiel.Vollbild.Leisten = TopLevel.GetTopLevel(this)?.InsetsManager;
            Lernplattform.Spiel.Vollbild.LeistenMerken();
        };

        SizeChanged += (_, e) =>
        {
            // Weisung L-49: neue Fenstergroesse (z. B. Bildschirmtastatur) steht beim naechsten langsamen Bild in lernteil_bilder.log
            Programm.OberflaechenArbeit.Ereignis(string.Create(System.Globalization.CultureInfo.InvariantCulture,
                $"Fenstergröße {e.PreviousSize.Width:F0}×{e.PreviousSize.Height:F0} -> {e.NewSize.Width:F0}×{e.NewSize.Height:F0}"));
            AufbauWaehlen(e.NewSize.Width);
        };
        Schrift.Geaendert += SchriftGeaendert;
        DetachedFromVisualTree += (_, _) => Schrift.Geaendert -= SchriftGeaendert;
        AttachedToVisualTree += (_, _) => TopLevel.GetTopLevel(this)?.RequestAnimationFrame(_ =>
        {
            Messwerte.ErstesBild ??= Messwerte.SeitStart.Elapsed.TotalMilliseconds;
            // Phase 5 W2: Startzeile der Messung, Herzschlag, Antworten auf einen zweiten Start
            Programm.Diagnosedienst.Verbinden(this);
            // Phase 5 BE10: Pruefung des letzten Updates und Suche beim Start (einmal je Programmstart)
            Programm.UpdateDienst.Starten();
            // Phase 11 W1 (Sammelliste 180): Erinnerung ans Tagesziel (einmal je Programmstart)
            Programm.ErinnerungDienst.Starten();
            // Weisung L-46 Frage 2a: Rechner und Optionen im Leerlauf vorbauen (einmal je Programmstart)
            if (!_vorbauenGestartet)
            {
                _vorbauenGestartet = true;
                Dispatcher.UIThread.Post(async () => await VorbauenAsync(), DispatcherPriority.Background);
            }
            if (AutoModus)
            {
                Dispatcher.UIThread.Post(async () => await AutoLaufAsync(), DispatcherPriority.Background);
            }
            else if (!_startGelaufen)
            {
                _startGelaufen = true;
                Dispatcher.UIThread.Post(async () => await StartAblaufAsync(), DispatcherPriority.Background);
            }
        });
    }

    public bool Breit => _breit ?? true;

    private static void EingabeUnruhe(object? sender, Avalonia.Interactivity.RoutedEventArgs e) => Programm.Vorbauen.Unruhe();

    private static void EscVollbild(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape && !e.Handled && e.KeyModifiers == KeyModifiers.None && Lernplattform.Spiel.Vollbild.Dauerhaft
            && !Lernplattform.Spiel.Vollbild.TasteWartet && Dialog.Offen is null && RundgangEbene.Offen is null)
        {
            e.Handled = true;
            Lernplattform.Spiel.Vollbild.Umschalten();
        }
    }

    private bool _startGelaufen;

    /// <summary>
    /// W4, Plan 2.3: beim Start erst bestimmen, ob der Rundgang faellig ist (vor der Frage, die eine Zeile
    /// anlegt), dann Ausbildungsfrage (mit Warnhinweis) bzw. Vergleich des Merkers, dann der Rundgang.
    /// Bei nur lesbaren Einstellungen und im Start ohne Bedienung erscheint nichts von selbst.
    /// </summary>
    private async Task StartAblaufAsync()
    {
        try
        {
            var schritte = await Core.Hilfe.AusbildungFrage.Ablauf(Programm.Zustand.Einstellungen.NurAnzeige, AutoModus, () => Programm.Zustand.Werte,
                () => Task.Run(() =>
                {
                    var lernstand = Programm.Zustand.Lernstand;
                    var schreiber = Programm.Zustand.Schreiber;
                    return new Core.Hilfe.StartLage(Core.Hilfe.Einrichten.HatDaten(lernstand.Pfad), lernstand.NurLesenGrund is null,
                        Core.Pruefung.Ausbildung.Gewaehlt(schreiber), Core.Pruefung.Ausbildung.Gespeichert(schreiber));
                }),
                async () =>
                {
                    await AusbildungTeil.FrageAsync();
                    Neu();
                },
                AusbildungAnderswoAsync, RundgangAsync);
            // Welle A 1.5.0 (Weisung P12-358, Nico 1a): fehlen der gewaehlten Fachrichtung die Inhalte, einmal die Rueckfrage
            await Programm.FachrichtungsPaketDienst.BeimStartAsync();
            // Phase 6 W2 (maybe_ask_shortcut): unter Linux im AppImage einmal fragen, 400 ms nach dem Rundgang, sonst nach 2,5 s
            if (Programm.VerknuepfungDienst.Unterstuetzt)
            {
                await Task.Delay(schritte.Rundgang ? 400 : 2500);
                await Programm.VerknuepfungDienst.StartFrageAsync();
            }
        }
        catch (Exception fehler)
        {
            Core.Diagnose.Fehlerprotokoll.Schreiben(fehler);
        }
    }

    /// <summary>W4: Merker ausbildung_zuletzt vergleichen (Start, nach Abgleich, Uebernahme, Ruecksicherung).</summary>
    public async Task AusbildungAnderswoAsync()
    {
        await AusbildungTeil.VergleichenAsync();
        Neu();
    }

    /// <summary>Rundgang starten (Optionen, Hilfe, Start); nach dem Speichern zeigen Optionen und Dashboard die neuen Werte.</summary>
    /// <summary>
    /// Welle A 1.9.0 (Sammelliste 450, Nico 1a): Optionen > Steuerung > „Knöpfe anordnen“ oeffnet das angehaltene Spiel im
    /// Bearbeiten-Modus; „Fertig“ und „Abbrechen“ fuehren zurueck zu den Optionen.
    /// </summary>
    public async Task KnoepfeAnordnenAsync()
    {
        // Luecke L4 Teil 2 (Umstieg Godot): bei „Godot (Test)“ im Godot-Teil; die App bleibt auf den Optionen
        if (Lernplattform.Spiel.Godot.GodotStart.StattSpielseite(Programm.Zustand.Werte))
        {
            await GodotSpielAsync(anordnen: true);
            return;
        }
        await OhneGodotAsync(() => ZeigeAsync(Seiten.Spiel));
        if (!_seiten.TryGetValue(Seiten.Spiel, out var seite) || seite is not Lernplattform.Spiel.SpielSeite spiel)
        {
            return;
        }
        try
        {
            await spiel.Geladen;
        }
        catch (Exception)
        {
            // Laden fehlgeschlagen: die Spielseite zeigt den Fehler wie beim gewoehnlichen Betreten
            return;
        }
        if (AktuelleSeite == Seiten.Spiel)
        {
            spiel.AnordnenStarten(() => _ = ZeigeAsync(Seiten.Optionen));
        }
    }

    public async Task RundgangAsync()
    {
        if (await RundgangEbene.Starten())
        {
            Neu();
        }
    }

    /// <summary>Optionen (Name, Rahmenplan, Fachrichtung) und Dashboard (Begruessung) neu zeigen.</summary>
    public void Neu()
    {
        SichtPruefen();
        if (_seiten.TryGetValue(Seiten.Optionen, out var optionen))
        {
            ((OptionenSeite)optionen).Gezeigt();
        }
        if (AktuelleSeite == Seiten.Dashboard && _seiten.TryGetValue(Seiten.Dashboard, out var dashboard))
        {
            ((DashboardSeite)dashboard).Neu();
        }
    }

    /// <summary>
    /// Phase 9 W2: gilt eine andere Fachrichtung als die der gezeigten Inhalte (Wahl in den Optionen, erste Frage,
    /// Abgleich, Uebernahme, Ruecksicherung), die Sicht umstellen und die Seiten mit Lerninhalten verwerfen; sie
    /// bauen sich beim naechsten Zeigen mit der neuen Sicht. Vorher speichern sie Offenes. Der Lernstand bleibt.
    /// </summary>
    public bool SichtPruefen()
    {
        Programm.Zustand.OffenNeu();
        string fachrichtung;
        try
        {
            fachrichtung = Core.Pruefung.Ausbildung.Aktuell(Programm.Zustand.Schreiber);
        }
        catch (Exception fehler)
        {
            Core.Diagnose.Fehlerprotokoll.Schreiben(fehler);
            return false;
        }
        var neu = SichtAnwenden(fachrichtung);
        Programm.FachrichtungsPaketDienst.NachWahlVergessen();
        return neu;
    }

    /// <summary>Sicht auf <paramref name="fachrichtung"/> stellen (ohne zu speichern, auch fuer den Start-Test); false = schon so.</summary>
    public bool SichtAnwenden(string fachrichtung)
    {
        if (!Programm.Zustand.SichtSetzen(fachrichtung))
        {
            return false;
        }
        SeitenNeu();
        // Welle A 0.91.0 (Weisung P12-300 Punkt 4): fehlen der Fachrichtung alle Inhalte, die Rueckfrage zum Laden
        // Welle A 1.30.0: nicht, solange noch keine Fachrichtung gewaehlt ist (Karte Bild 7) oder direkt nach der Rueckfrage zur Wahl
        if (Programm.Zustand.Aktuell.Fehlt(fachrichtung) && !Programm.Zustand.FachrichtungOffen
            && !Programm.FachrichtungsPaketDienst.NachWahlGefragt(fachrichtung))
        {
            Dispatcher.UIThread.Post(async () => await Programm.FachrichtungsPaketDienst.FehltAsync(fachrichtung));
        }
        return true;
    }

    /// <summary>
    /// Seiten mit Lerninhalten verwerfen (sie bauen sich beim naechsten Zeigen mit den neuen Inhalten); Seiten mit Eingaben
    /// frischen nur ihre Sicht auf. Nach einem Wechsel der Fachrichtung und seit A 0.91.0 nach Laden oder Entfernen eines
    /// Fachrichtungs-Pakets. Der Lernstand bleibt.
    /// </summary>
    private void SeitenNeu()
    {
        foreach (var (id, seite) in _seiten.ToList())
        {
            if (seite is not (KarteikartenSeite or TrainerSeite or FortschrittSeite or SucheSeite
                or SzenarioSeite or NotizblockSeite or DashboardSeite or PruefungsteilSeite) && id != Seiten.Lernen)
            {
                // Seiten mit Eingaben bleiben stehen und frischen nur ihre Sicht auf
                (seite as OptionenSeite)?.SichtNeu();
                (seite as AbschlussprojektSeite)?.SichtNeu();
                continue;
            }
            switch (seite)
            {
                case KarteikartenSeite karten:
                    karten.Abmelden();
                    break;
                case TrainerSeite trainer:
                    trainer.Abmelden();
                    break;
                case SzenarioSeite szenarien:
                    szenarien.Abmelden();
                    break;
            }
            _seiten.Remove(id);
        }
        // A 1.15.0: Seitenleiste mit den Namen der Teile der neuen Fachrichtung, Zahlen der Pruefungsteile neu
        PruefungsteilDaten.Vergessen();
        _leisten.ZeilenBauen(Core.Pruefung.Fachrichtung.Nach(Programm.Zustand.Sicht));
        // die gezeigte Seite gleich mit der neuen Sicht bauen
        if (!_seiten.ContainsKey(AktuelleSeite))
        {
            Zeige(AktuelleSeite);
        }
        NachladeanzeigeSetzen();
    }

    private readonly Border _nachladeAnzeige;
    private readonly VerlaufRing _nachladeRing;
    private readonly DispatcherTimer _nachladeTakt;

    /// <summary>Phase 10 W1: Ladeanzeige nach dem Stand des Nachladens (Ring dreht sich als Zeichen, dass es weitergeht).</summary>
    private void NachladeanzeigeSetzen()
    {
        var (laedt, sekunden) = Programm.Zustand.Nachladestand;
        _nachladeAnzeige.IsVisible = NachladeanzeigeErzwungen || Core.Spiel.Probe.Ladeanzeige.Zeigen(laedt, sekunden);
        _nachladeRing.Anteil = laedt ? sekunden % 1 : 0;
        if (laedt)
        {
            _nachladeTakt.Start();
        }
        else
        {
            _nachladeTakt.Stop();
        }
    }

    /// <summary>Phase 10 W1: ist die Ladeanzeige gerade zu sehen (Start-Test)?</summary>
    public bool NachladeanzeigeSichtbar => _nachladeAnzeige.IsVisible;

    /// <summary>Phase 10 W1: die Ladeanzeige selbst (Start-Test: Layoutpruefung, Fotos).</summary>
    public Border NachladeanzeigeKarte => _nachladeAnzeige;

    /// <summary>Phase 10 W1, nur Start-Test und Fotos: Ladeanzeige stehen lassen, um sie in jeder Schriftstufe zu pruefen.</summary>
    public bool NachladeanzeigeErzwungen
    {
        get => _nachladeErzwungen;
        set
        {
            _nachladeErzwungen = value;
            NachladeanzeigeSetzen();
        }
    }

    private bool _nachladeErzwungen;

    private void SchriftGeaendert()
    {
        if (Bounds.Width > 0)
        {
            AufbauWaehlen(Bounds.Width);
        }
    }

    /// <summary>
    /// Phase 7 W4 (Weisung P7-9 Punkt 2, Wunsch Nico): "Spiel" im Vollbild, PC = Handy. Kopfleiste,
    /// Seitenleiste und untere Leiste verschwinden, der Inhalt fuellt das ganze Fenster; am Handy
    /// zusaetzlich Querformat und Systemleisten aus (<see cref="Lernplattform.Spiel.Vollbild"/>). Zurueck ueber
    /// "Spiel verlassen", Esc oder die Zurueck-Taste.
    /// </summary>
    private void VollbildSetzen(bool an)
    {
        if (_vollbild == an)
        {
            return;
        }
        _vollbild = an;
        _kopfleiste.IsVisible = !an;
        Grid.SetColumn(_inhalt, an ? 0 : 1);
        Grid.SetColumnSpan(_inhalt, an ? 2 : 1);
        Grid.SetRow(_inhalt, an ? 0 : 1);
        Grid.SetRowSpan(_inhalt, an ? 3 : 1);
        if (an)
        {
            _leisten.Seitenleiste.IsVisible = false;
            _leisten.UntereLeiste.IsVisible = false;
        }
        else
        {
            _breit = null;
            AufbauWaehlen(Bounds.Width);
        }
        Lernplattform.Spiel.Vollbild.Setzen(an);
    }

    /// <summary>true, solange das Spiel im Vollbild laeuft (Start-Test).</summary>
    public bool Vollbild => _vollbild;

    /// <summary>
    /// Die Seitenleiste braucht mit groesserer Schrift mehr Platz: breit erst ab
    /// BreitAb x Schriftfaktor (wie Umbruchpunkte in em), darunter der Handy-Aufbau.
    /// </summary>
    public static double BreitGrenze => BreitAb * Schrift.Faktor;

    private void AufbauWaehlen(double breite)
    {
        var breit = breite >= BreitGrenze;
        if (_breit == breit || _vollbild)
        {
            if (!_vollbild)
            {
                KopfAnordnen();   // Weisung P11-35: andere Breite im selben Aufbau (Platz neben dem X)
            }
            return;
        }
        _breit = breit;
        _leisten.Seitenleiste.IsVisible = breit;
        _leisten.UntereLeiste.IsVisible = !breit;
        // Logo-Ring der Kopfleiste nur im schmalen Aufbau (breit steht das Logo in der Seitenleiste)
        _logo.IsVisible = !breit;
        // A 1.27.0 (Wunsch 479 a): „Mehr“ zeigt je Aufbau andere Karten, darum beim Wechsel neu bauen
        if (_seiten.Remove(Core.Texte.Pruefungsteile.Mehr) && AktuelleSeite == Core.Texte.Pruefungsteile.Mehr)
        {
            Zeige(Core.Texte.Pruefungsteile.Mehr);
        }
        BeendenObenSichtbar();
        KopfAnordnen();
        _leisten.Markiere(AktuelleSeite);
        Brotkrumen(AktuelleSeite);
    }

    /// <summary>Brotkrumen neben den Symbolen oder (ab 160 % im schmalen Aufbau) in einer Zeile darunter.</summary>
    private void KopfAnordnen()
    {
        if (_kopf is null || _kopfTitel is null)
        {
            return;
        }
        var unten = _breit == false && (Schrift.Gross || TitelNebenXZuLang());
        if (unten == (_kopfTitel.Parent == _kopfUnten))
        {
            return;
        }
        (_kopfTitel.Parent as Panel)?.Children.Remove(_kopfTitel);
        _kopfTitel.Margin = unten ? new Thickness(16, 0, 12, 8) : new Thickness(16, 6, 12, 6);
        (unten ? _kopfUnten.Children : _kopf.Children).Add(_kopfTitel);
    }

    /// <summary>
    /// Weisung P11-35: mit dem X oben rechts bleibt neben Logo, Hilfe, Lupe und X weniger Platz; passt das laengste
    /// Wort der Brotkrumen dort nicht (z. B. "ABSCHLUSSPROJEKT" bei 130 % auf 384 Punkten), stehen die Brotkrumen wie
    /// ab 160 % in der Zeile darunter. Ohne X (PC, schmales Fenster) bleibt alles wie bisher.
    /// </summary>
    private bool TitelNebenXZuLang()
    {
        if (!_beendenOben.IsVisible || Bounds.Width <= 0 || _kopfTitel is null)
        {
            return false;
        }
        // Kopf rechts 6, Logo 30 mit 16 + 6, drei Symbolknoepfe je 48, Brotkrumen links 16 und rechts 12 Abstand
        var platz = Bounds.Width - 6 - (_logo.IsVisible ? 52 : 0) - 3 * 48 - 28;
        var skalierung = TopLevel.GetTopLevel(this)?.RenderScaling is > 0 and var s ? s : 1;
        platz = Math.Floor(platz * skalierung) / skalierung;
        return Math.Max(Schrift.LaengstesWort(_krumeBereich), Schrift.LaengstesWort(_krumeSeite)) > platz;
    }

    /// <summary>Symbolknopf wie ft.IconButton (48 x 48, Symbol 24, text_dim).</summary>
    private Button Symbolknopf(string symbol, string name, string? ziel)
    {
        var knopf = new Button
        {
            Content = Symbole.Satz3.ContainsKey(symbol) ? new SatzSymbol(symbol, "Pinsel.text_dim", "Pinsel.bg", 24) : Symbole.Block(symbol, 24, "Pinsel.text_dim"),
            Padding = new Thickness(12),
            Background = Brushes.Transparent,
            CornerRadius = new CornerRadius(999),
            VerticalAlignment = VerticalAlignment.Center,
        };
        ToolTip.SetTip(knopf, name);
        Avalonia.Automation.AutomationProperties.SetName(knopf, name);
        knopf.Click += async (_, _) =>
        {
            if (ziel is null)
            {
                Programm.Programmende.Beenden();
                return;
            }
            await ZeigeAsync(ziel);
        };
        return knopf;
    }

    /// <summary>Logo wie am Handy: Ring 30 (Dicke 4, Verlauf accent nach accent2) mit Punkt accent2 (10), links 16 Abstand.</summary>
    private static Control Logo()
    {
        var ring = new VerlaufRing(1, "accent", "accent2", 4) { Width = 30, Height = 30 };
        var punkt = new Border { Width = 10, Height = 10, CornerRadius = new CornerRadius(5), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }
            .Farbe(Border.BackgroundProperty, "Pinsel.accent2");
        var logo = new Grid { Width = 30, Height = 30, Margin = new Thickness(16, 0, 6, 0), HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center, Children = { ring, punkt } };
        Avalonia.Automation.AutomationProperties.SetAccessibilityView(logo, Avalonia.Automation.AccessibilityView.Raw);
        return logo;
    }

    /// <summary>Brotkrumen der Seite (Navigation.KopfPc bzw. KopfHandy); Versionszeile nur auf der Startseite.</summary>
    private void Brotkrumen(string id)
    {
        var breit = _breit ?? true;
        // A 1.15.0: neue Seiten der Pruefungsteile (die bisherigen behalten ihre Kopfzeile, G9)
        var titel = Core.Texte.Pruefungsteile.Kopf(id, Core.Pruefung.Fachrichtung.Nach(Programm.Zustand.Sicht), breit)
            ?? Core.Texte.Geraetetexte.Kopfzeilen(breit).FirstOrDefault(k => k.Id == id)
            ?? Core.Texte.Geraetetexte.Kopfzeilen(!breit).FirstOrDefault(k => k.Id == id);
        _krumeBereich.Text = titel?.Bereich ?? "";
        _krumeSeite.Text = titel?.Seite ?? Seiten.Titel(id);
        _krumeMitte.Text = titel?.Mitte ?? "";
        _krumeMitte.IsVisible = _trennerMitte.IsVisible = titel?.Mitte is not null;
        _versionZeile.IsVisible = id == Seiten.Dashboard;
        KopfAnordnen();   // Weisung P11-35: ob die Brotkrumen neben dem X passen, haengt vom Seitentitel ab
    }

    /// <summary>
    /// Sammelliste 364 (Weisung P12-288): wie <see cref="BildFertigAsync"/> wartet. <see cref="WartenArt.Bild"/> = zwei
    /// gezeichnete Bilder (wie immer); <see cref="WartenArt.Layout"/> = bis alle Arbeit der Oberflaeche (auch die niedrigste
    /// Stufe) erledigt ist und das Layout steht, ohne auf ein gezeichnetes Bild zu warten. Nur die Layoutpruefung des
    /// Start-Tests nutzt Layout: sie liest nur Lage und Groesse, nie Pixel; am Intel-Mac kostete das Warten auf rund 24 000
    /// Bilder dort 17 bis 21 Minuten (Haenger Lauf 1035). Dass Layout dasselbe ergibt, prueft der Start-Test je Lauf
    /// (<c>AutoMessung.LayoutGleichAsync</c>). <see cref="WartenArt.Ohne"/> nur fuer dessen Gegenprobe.
    /// </summary>
    internal enum WartenArt { Bild, Layout, Ohne }

    /// <summary>Sammelliste 364: Art des Wartens in <see cref="BildFertigAsync"/> (nur der Start-Test setzt sie).</summary>
    internal WartenArt Warten { get; set; } = WartenArt.Bild;

    /// <summary>Wartet, bis das naechste Bild fertig gezeichnet ist (zwei Bildaufrufe; im Start-Test siehe <see cref="Warten"/>).</summary>
    public Task BildFertigAsync()
    {
        var fertig = new TaskCompletionSource();
        var top = TopLevel.GetTopLevel(this);
        if (top is null || Warten == WartenArt.Ohne)
        {
            fertig.SetResult();
            return fertig.Task;
        }
        if (Warten == WartenArt.Layout)
        {
            return LayoutFertigAsync(top);
        }
        top.RequestAnimationFrame(_ => top.RequestAnimationFrame(_ => fertig.TrySetResult()));
        if (AutoModus)
        {
            var sekunden = KeinBildZahl == 0 ? KeinBildSekunden : KeinBildDanachSekunden;
            KeinBildWache(top, fertig, TimeSpan.FromSeconds(sekunden), zustand =>
            {
                KeinBildZahl++;
                Messwerte.Notiere(string.Create(CultureInfo.InvariantCulture,
                    $"  FEHLER: kein Bild nach {sekunden} s (Fenster verdeckt?), {KeinBildZahl}. Mal: {zustand}"));
                Console.Error.WriteLine("KEIN BILD nach " + sekunden + " s: " + zustand);
                if (KeinBildZahl == 1)
                {
                    (top as Window)?.Activate();   // fuer die folgenden Schritte nach vorn holen; der Fund bleibt
                }
            });
        }
        return fertig.Task;
    }

    /// <summary>
    /// Weisung P12-380 W6 (Sammelliste 459): kommt im Start-Test <see cref="KeinBildSekunden"/> lang kein Bild (Intel-Mac
    /// Lauf 1229: Fenster ohne Bildtakt, der Lauf hing 19 Minuten bis zum Wachhund), wird das sofort ein Fund mit dem
    /// Fensterzustand statt eines stillen Haengers. Der Fund bleibt rot (zaehlt in <see cref="KeinBildZahl"/>); das Warten
    /// endet nur, damit der Lauf seine Angaben schreibt. Danach wartet jedes weitere Bild hoechstens
    /// <see cref="KeinBildDanachSekunden"/>. Nur im Start-Test (<see cref="AutoModus"/>); das Programm wartet sonst wie immer.
    /// </summary>
    internal const int KeinBildSekunden = 10;
    internal const int KeinBildDanachSekunden = 1;
    internal static int KeinBildZahl { get; private set; }

    /// <summary>W6: kommt <paramref name="fertig"/> nicht binnen <paramref name="zeit"/>, <paramref name="melden"/> mit dem
    /// Fensterzustand aufrufen und das Warten beenden (Start-Test prueft die Wache selbst, <c>AutoMessung.KeinBildProbeAsync</c>).</summary>
    internal static void KeinBildWache(TopLevel top, TaskCompletionSource fertig, TimeSpan zeit, Action<string> melden)
    {
        DispatcherTimer.RunOnce(() =>
        {
            if (fertig.Task.IsCompleted)
            {
                return;
            }
            var fenster = top as Window;
            melden(string.Create(CultureInfo.InvariantCulture,
                $"Fenster sichtbar {fenster?.IsVisible}, aktiv {fenster?.IsActive}, Zustand {fenster?.WindowState}, Groesse {top.ClientSize.Width:0}x{top.ClientSize.Height:0}, Vorgang {Core.Diagnose.Haenger.Kuerzlich(0)}"));
            fertig.TrySetResult();
        }, zeit);
    }

    /// <summary>Sammelliste 364: zweimal alle Arbeit bis zur niedrigsten Stufe abwarten und das Layout ganz durchrechnen.</summary>
    private static async Task LayoutFertigAsync(TopLevel top)
    {
        for (var i = 0; i < 2; i++)
        {
            await Dispatcher.UIThread.InvokeAsync(() => { }, DispatcherPriority.SystemIdle);
            top.UpdateLayout();
        }
    }

    private Control Seite(string id)
    {
        if (!_seiten.TryGetValue(id, out var seite))
        {
            seite = id switch
            {
                Seiten.Dashboard => new DashboardSeite(() => _ = WiederholenAsync(), ziel => _ = ZeigeAsync(ziel)),
                Seiten.Optionen => new OptionenSeite(BaueSicherung, () => _ = RundgangAsync(), () => _ = ZeigeAsync(Seiten.Hilfe), () => _ = KnoepfeAnordnenAsync()),
                // Phase 4, W4: Hilfe
                Seiten.Hilfe => new HilfeSeite(() => _ = RundgangAsync()),
                Seiten.Lernen => LernenSeite.Bauen(ziel => _ = ZeigeAsync(ziel), Programm.Zustand.Inhalte),
                Seiten.Karteikarten => new KarteikartenSeite(),
                Seiten.Trainer => new TrainerSeite(ThemaUebenAsync),
                Seiten.Fortschritt => new FortschrittSeite(JetztUebenAsync),
                Seiten.Suche => new SucheSeite((treffer, anfrage) => _ = TrefferOeffnenAsync(treffer, anfrage)),
                // Phase 3, W2: Rechner (der Trainer im Umschalter kommt mit Welle 3)
                Seiten.Rechner => new RechnerSeite(),
                // Phase 4, W1: Lernseiten
                Seiten.Ap1Szenarien => new SzenarioSeite(Core.Lernen.Quellen.Ap1),
                Seiten.Ap2Szenarien => new SzenarioSeite(Core.Lernen.Quellen.Ap2),
                Seiten.Testprojekt => new SzenarioSeite(Core.Lernen.Quellen.Projekt, vorlage => _ = AlsVorlageAsync(vorlage)),
                // Phase 4, W3: Abschlussprojekt
                Seiten.Abschluss => new AbschlussprojektSeite(),
                // Phase 7, W4: begehbare 3D-Stadt im Vollbild (W1 war die Stichprobe), "Spiel verlassen" fuehrt zurueck
                Seiten.Spiel => new Lernplattform.Spiel.SpielSeite(Lernplattform.Spiel.SpielStart.Laden, () => _ = ZeigeAsync(_vorSpiel),
                    new Lernplattform.Spiel.Tafel.SpielWege((fach, thema) => _ = SpielKartenAsync(fach, thema), t => _ = TrefferOeffnenAsync(t, "", ausSpiel: true))),
                // Welle A 1.15.0 (Weisungen P12-406/P12-407, Variante B): Seiten der Pruefungsteile und Sammelseite „Mehr“
                Core.Texte.Pruefungsteile.Teil1 or Core.Texte.Pruefungsteile.Teil2 or Core.Texte.Pruefungsteile.B1 or Core.Texte.Pruefungsteile.B2
                    or Core.Texte.Pruefungsteile.Wiso => new PruefungsteilSeite(id, PruefungsteilWege()),
                Core.Texte.Pruefungsteile.Mehr => LernenSeite.Bauen(ziel => _ = ZeigeAsync(ziel), Programm.Zustand.Inhalte, 
                    Core.Texte.Pruefungsteile.MehrFuer(_breit ?? true)),   // A 1.27.0 (Wunsch 479 a): Karten je Aufbau
                Seiten.Notizblock => new NotizblockSeite((quelle, schluessel, erste) => _ = NotizblockUebenAsync(quelle, schluessel, erste)),
                // Unterpunkte der Karteikarten (ein Fachbereich): dieselbe Seite wie "Karteikarten"
                _ when Core.Inhalte.Fachbereiche.Alle.Contains(id) => Seite(Seiten.Karteikarten),
                _ => Platzhalter.Bauen(Seiten.Titel(id)),
            };
            _seiten[id] = seite;
        }
        return seite;
    }

    /// <summary>
    /// Sammelliste 534: Zeitpunkte der Schritte im letzten <see cref="Zeige"/> ab seinem Beginn (nur fuer die Teilschritte
    /// im Start-Test; aendert nichts am Ablauf).
    /// </summary>
    internal List<(string Name, double Ms)> ZeigeSchritte { get; } = [];

    /// <summary>Sammelliste 534: im naechsten <see cref="Zeige"/> auch die Baum-Ereignisse notieren (nur Start-Test).</summary>
    internal bool ZeigeGenau { get; set; }

    /// <summary>Die sichtbare Seite im Stapel (null = keine).</summary>
    internal Control? GezeigteSeite => _stapel.Children.FirstOrDefault(c => c.IsVisible);

    private bool _vorbauenGestartet;

    /// <summary>Im Leerlauf vorgebaut und noch nie gezeigt: das erste Zeigen zaehlt in der Messung weiter als erstes Oeffnen.</summary>
    private readonly HashSet<string> _vorgebaut = [];

    /// <summary>
    /// Weisung L-46 Frage 2a: nach dem ersten Bild und erst nach dem Laden der Lerninhalte Rechner und Optionen einzeln im
    /// Leerlauf bauen und unsichtbar in den Stapel legen; nie bei knappem Speicher (<see cref="Programm.Vorbauen.SpeicherKnapp"/>).
    /// Weisung L-49 (Plan V): jedes Stueck nur in Ruhe (<see cref="Programm.Vorbauen.Ruhig"/>) und als eigener Auftrag: Bauen
    /// (Optionen je Gruppe), Einhaengen, Vorvermessen (Rechner je Karte). Oeffnet jemand die Seite vorher, baut sie sich wie
    /// immer und das Vorbauen hoert auf.
    /// </summary>
    private async Task VorbauenAsync()
    {
        try
        {
            await Programm.Zustand.Inhalte;
            foreach (var id in (string[])[Seiten.Rechner, Seiten.Optionen])
            {
                await VorbauenSeiteAsync(id);
            }
        }
        catch (Exception fehler)
        {
            Core.Diagnose.Fehlerprotokoll.Schreiben(fehler);
        }
    }

    private async Task VorbauenSeiteAsync(string id)
    {
        var teile = new List<(string Teil, double Ms, double Jit)>();
        (double Arbeit, double Verwaltet) speicher = default;
        Control? seite = null;
        OptionenSeite? optionen = null;
        var ok = await VorbauStueckAsync(id, "bauen", teile, () =>
        {
            if (_seiten.ContainsKey(id))
            {
                return false;
            }
            if (Programm.Vorbauen.SpeicherKnapp())
            {
                Programm.Vorbauen.Notiere("Vorbauen " + id + " ausgelassen: Speicher knapp");
                return false;
            }
            speicher = Programm.Vorbauen.Speicher();
            seite = id == Seiten.Optionen
                ? optionen = new OptionenSeite(BaueSicherung, () => _ = RundgangAsync(), () => _ = ZeigeAsync(Seiten.Hilfe),
                    () => _ = KnoepfeAnordnenAsync(), stueckweise: true)
                : new RechnerSeite(stueckweise: true);
            (seite as RechnerSeite)?.TeileLoesen();   // Karten kommen einzeln beim Vorvermessen zurueck
            return true;
        });
        // Rechner: erste USV-Aufgabe und Empfehlung als eigenes Stueck
        if (ok && seite is RechnerSeite nachholen)
        {
            ok = await VorbauStueckAsync(id, "rechnen", teile, () =>
            {
                nachholen.Nachholen();
                return !_seiten.ContainsKey(id);
            });
        }
        var weiter = optionen is not null;
        while (ok && weiter)
        {
            ok = await VorbauStueckAsync(id, "Gruppe", teile, () =>
            {
                weiter = optionen!.GruppeBauen();
                return !_seiten.ContainsKey(id);
            });
        }
        ok = ok && await VorbauStueckAsync(id, "einhaengen", teile, () =>
        {
            if (_seiten.ContainsKey(id) || seite is null)
            {
                return false;
            }
            _seiten[id] = seite;
            SeitenSicht.AlsSeite(seite);
            seite.IsVisible = false;
            _stapel.Children.Add(seite);
            _vorgebaut.Add(id);
            return true;
        });
        var zahl = seite is RechnerSeite r ? r.VorvermessenTeile : 1;
        for (var i = 0; ok && i < zahl; i++)
        {
            var teil = i;
            ok = await VorbauStueckAsync(id, "vorvermessen", teile, () =>
            {
                var groesse = _stapel.Bounds.Size;
                if (seite is null || seite.IsVisible || !_stapel.Children.Contains(seite) || groesse.Width <= 0 || groesse.Height <= 0)
                {
                    return false;
                }
                if (seite is RechnerSeite rechner)
                {
                    rechner.Vorvermessen(teil, groesse);
                }
                else
                {
                    try
                    {
                        seite.IsVisible = true;
                        seite.Measure(groesse);
                        seite.Arrange(new Rect(groesse));
                    }
                    finally
                    {
                        seite.IsVisible = false;
                    }
                }
                return true;
            });
        }
        if (teile.Count > 0)
        {
            Programm.Vorbauen.Notiere(Programm.Vorbauen.Zeile(id, teile, speicher, Programm.Vorbauen.Speicher())
                + (ok ? "" : " (abgebrochen: Seite vorher geoeffnet)"));
        }
    }

    /// <summary>
    /// Weisung L-49: ein Stueck Vorbauen als eigener Auftrag im Oberflaechen-Faden, erst nach einer kurzen Pause und in Ruhe;
    /// Dauer kommt in <paramref name="teile"/> und als benannte Arbeit in lernteil_bilder.log. Rueckgabe des Schritts: false =
    /// aufhoeren.
    /// </summary>
    private static async Task<bool> VorbauStueckAsync(string id, string teil, List<(string Teil, double Ms, double Jit)> teile, Func<bool> schritt)
    {
        while (true)
        {
            await Task.Delay(TimeSpan.FromMilliseconds(250));
            await Programm.Vorbauen.RuheAbwartenAsync();
            // A 1.58.4 (Weisung P12-863 Punkt 3): kam zwischen Pruefen und Auftrag ein Finger oder eine Eingabe dazu (Eingaben laufen
            // vor dem Auftrag mit Stufe ApplicationIdle), wartet das Stueck auf die naechste Ruhe statt die Eingabe aufzuhalten
            var (lief, ok) = await Dispatcher.UIThread.InvokeAsync(() => Programm.Vorbauen.Ruhig() ? (true, VorbauStueck(id, teil, teile, schritt)) : (false, false),
                DispatcherPriority.ApplicationIdle);
            if (lief)
            {
                return ok;
            }
        }
    }

    /// <summary>Ein Stueck Vorbauen im Oberflaechen-Faden; Dauer in <paramref name="teile"/> und als benannte Arbeit.</summary>
    private static bool VorbauStueck(string id, string teil, List<(string Teil, double Ms, double Jit)> teile, Func<bool> schritt)
    {
        var ab = Stopwatch.GetTimestamp();
        var jit = System.Runtime.JitInfo.GetCompilationTime(currentThread: true);
        Programm.Vorbauen.ImStueck = true;
        try
        {
            return schritt();
        }
        finally
        {
            Programm.Vorbauen.ImStueck = false;
            var ms = Stopwatch.GetElapsedTime(ab).TotalMilliseconds;
            teile.Add((teil, ms, (System.Runtime.JitInfo.GetCompilationTime(currentThread: true) - jit).TotalMilliseconds));
            Programm.OberflaechenArbeit.Fertig("Vorbauen " + id + " " + teil, ms);
        }
    }

    /// <summary>Unsichtbare Seiten im Stapel (Gegenprobe L-46 im Start-Test).</summary>
    internal IReadOnlyList<Control> UnsichtbareSeiten => [.. _stapel.Children.Where(c => !c.IsVisible)];

    /// <summary>Seiten, die beim Verstecken ausgehaengt werden statt unsichtbar zu bleiben (das Spiel gibt sonst seine
    /// Grafik und seinen Takt nicht frei).</summary>
    private static bool Aushaengen(Control seite) => seite is Lernplattform.Spiel.SpielSeite;

    /// <summary>
    /// Sammelliste 543/545: <paramref name="neu"/> zeigen. Verworfene Seiten (nicht mehr in <c>_seiten</c>) verlassen den Stapel,
    /// die bisher sichtbare Seite wird unsichtbar (ohne Aus- und Einhaengen; Fokus darin wird geloest), die neue Seite kommt beim
    /// ersten Mal in den Stapel, sonst wird sie nur sichtbar.
    /// </summary>
    private void SeiteImStapel(Control neu)
    {
        var gebaute = new HashSet<Control>(_seiten.Values);
        foreach (var c in _stapel.Children.ToList())
        {
            if (ReferenceEquals(c, neu))
            {
                continue;
            }
            if (!gebaute.Contains(c) || Aushaengen(c))
            {
                FokusLoesen(c);
                _stapel.Children.Remove(c);
            }
            else if (c.IsVisible)
            {
                FokusLoesen(c);
                c.IsVisible = false;
                SeitenSicht.Melden(c, false);
            }
        }
        if (!_stapel.Children.Contains(neu))
        {
            SeitenSicht.AlsSeite(neu);
            neu.IsVisible = true;
            _stapel.Children.Add(neu);
        }
        else if (!neu.IsVisible)
        {
            neu.IsVisible = true;
            SeitenSicht.Melden(neu, true);
        }
    }

    /// <summary>Sammelliste 543: vor einem Farb- oder Schriftwechsel die unsichtbaren Seiten aushaengen (siehe
    /// <see cref="SeitenSicht.VorRessourcenwechsel"/>); sie bleiben gebaut und kommen beim naechsten Zeigen zurueck.</summary>
    private void UnsichtbareAushaengen()
    {
        foreach (var c in _stapel.Children.Where(c => !c.IsVisible).ToList())
        {
            _stapel.Children.Remove(c);
        }
    }

    /// <summary>Liegt der Tastaturfokus in der versteckten Seite, wird er geloest (frueher tat das das Aushaengen).</summary>
    private void FokusLoesen(Control seite)
    {
        if (TopLevel.GetTopLevel(this)?.FocusManager is { } fokus && fokus.GetFocusedElement() is Visual v
            && (ReferenceEquals(v, seite) || seite.IsVisualAncestorOf(v)))
        {
            fokus.Focus(null);   // null loest den Fokus (wie beim Aushaengen)
        }
    }

    private void Zeige(string id)
    {
        ZeigeSchritte.Clear();
        var zeigeUhr = Stopwatch.StartNew();
        // W3: beim Verlassen der Seite "Abschlussprojekt" offene Eingaben speichern
        if (AktuelleSeite != id && _seiten.TryGetValue(AktuelleSeite, out var vorher) && vorher is AbschlussprojektSeite verlassen)
        {
            verlassen.Speichern();
        }
        if (id == Seiten.Spiel && AktuelleSeite != Seiten.Spiel)
        {
            _vorSpiel = AktuelleSeite;
        }
        AktuelleSeite = id;
        var gebaut = _seiten.ContainsKey(id);
        VollbildSetzen(id == Seiten.Spiel);
        if (_rahmenKopfDrin is { } altKopf)
        {
            _huelle.Children.Remove(altKopf);
            _rahmenKopfDrin = null;
        }
        if (id != _herkunftSeite || id is not (Seiten.Trainer or Seiten.Ap1Szenarien or Seiten.Ap2Szenarien))
        {
            _rahmen = null;
        }
        ZeigeSchritte.Add(("Vollbild und Rahmen", zeigeUhr.Elapsed.TotalMilliseconds));
        var neueSeite = Seite(id);
        ZeigeSchritte.Add(("Seite gebaut", zeigeUhr.Elapsed.TotalMilliseconds));
        // Sammelliste 534: nur im Start-Test die Baum-Ereignisse der alten und neuen Seite mit Zeit notieren (nur Bericht)
        var alteSeite = ZeigeGenau ? GezeigteSeite : null;
        void Notiz(string name) => ZeigeSchritte.Add((name, zeigeUhr.Elapsed.TotalMilliseconds));
        EventHandler<LogicalTreeAttachmentEventArgs> alteLogik = (_, _) => Notiz("alte Seite aus dem Logikbaum");
        EventHandler<VisualTreeAttachmentEventArgs> alteSicht = (_, _) => Notiz("alte Seite aus dem Bildbaum");
        EventHandler<LogicalTreeAttachmentEventArgs> neueLogik = (_, _) => Notiz("neue Seite im Logikbaum");
        EventHandler<VisualTreeAttachmentEventArgs> neueSicht = (_, _) => Notiz("neue Seite im Bildbaum");
        if (ZeigeGenau)
        {
            if (alteSeite is not null)
            {
                Notiz("alte Seite (" + alteSeite.GetType().Name + ", " + alteSeite.Nachfahren().Count() + " Elemente) wird ersetzt");
                alteSeite.DetachedFromLogicalTree += alteLogik;
                alteSeite.DetachedFromVisualTree += alteSicht;
            }
            neueSeite.AttachedToLogicalTree += neueLogik;
            neueSeite.AttachedToVisualTree += neueSicht;
        }
        if (gebaut && neueSeite is OptionenSeite zuVor)
        {
            // Weisung L-65 (L-30): die Gruppen schon vor dem Einsetzen zu (sonst erst in Gezeigt): haengt die Seite nach
            // Schriftstufe oder Farbwelt neu ins Fenster, kommen so nur die Gruppenkoepfe mit, nicht alle Karten
            zuVor.GruppenZu();
        }
        SeiteImStapel(neueSeite);
        if (ZeigeGenau)
        {
            if (alteSeite is not null)
            {
                alteSeite.DetachedFromLogicalTree -= alteLogik;
                alteSeite.DetachedFromVisualTree -= alteSicht;
            }
            neueSeite.AttachedToLogicalTree -= neueLogik;
            neueSeite.AttachedToVisualTree -= neueSicht;
        }
        ZeigeSchritte.Add(("Seite eingesetzt", zeigeUhr.Elapsed.TotalMilliseconds));
        if (_rahmen is { } r)
        {
            // A 1.19.0 (Nico 1): die alte Seite erscheint in AP1 bzw. AP2 unter AP1 | AP2, Üben | Prüfen und der Zurück-Zeile
            var breite = _inhalt.Bounds.Width > 0 ? _inhalt.Bounds.Width : Bounds.Width;
            var kopf = PruefungsteilSeite.RahmenKopf(r.Haelfte, r.Reiter, r.Titel, breite >= PruefungsteilSeite.BreitAb,
                (ziel, reiter) => _ = ZeigeTeilAsync(ziel, reiter), () => _ = r.Zurueck());
            DockPanel.SetDock(kopf, Dock.Top);
            _huelle.Children.Insert(0, kopf);
            _rahmenKopfDrin = kopf;
            RahmenKopf = kopf;
        }
        else
        {
            RahmenKopf = null;
        }
        if (_seiten[id] is TrainerSeite trainerArt)
        {
            trainerArt.Eingebettet(_rahmen is not null);
        }
        if (gebaut && _seiten[id] is DashboardSeite dashboard)
        {
            dashboard.Neu();
        }
        if (_seiten[id] is KarteikartenSeite karten)
        {
            if (Core.Inhalte.Fachbereiche.Alle.Contains(id))
            {
                karten.SetzeFachbereich(id);      // open_cards(category)
            }
            else if (gebaut)
            {
                karten.Gezeigt();
            }
        }
        if (gebaut && _seiten[id] is PruefungsteilSeite teil)
        {
            // aus Leiste, Startseite oder Brotkrumen immer zuerst „Üben“ (wie der Entwurf), so bleibt jede Seite in zwei Klicks
            teil.Gezeigt(_reiterBeimZeigen ?? Core.Texte.Pruefungsteile.Ueben, _bereichBeimZeigen);
        }
        else if (_seiten[id] is PruefungsteilSeite neu && _bereichBeimZeigen is { } bereich)
        {
            _ = neu.Geladen.ContinueWith(_ => Dispatcher.UIThread.Post(() => neu.Gezeigt(Core.Texte.Pruefungsteile.Ueben, bereich)),
                TaskScheduler.Default);
        }
        _reiterBeimZeigen = null;
        var bereichMarke = _bereichBeimZeigen;
        _bereichBeimZeigen = null;
        if (gebaut && _seiten[id] is TrainerSeite trainer)
        {
            trainer.Gezeigt();
        }
        if (gebaut && _seiten[id] is FortschrittSeite fortschritt)
        {
            fortschritt.Gezeigt();
        }
        if (gebaut && _seiten[id] is SzenarioSeite szenarien)
        {
            szenarien.Gezeigt();
        }
        if (gebaut && _seiten[id] is NotizblockSeite notizblock)
        {
            notizblock.Gezeigt();
        }
        if (gebaut && _seiten[id] is AbschlussprojektSeite abschluss)
        {
            abschluss.Gezeigt();
        }
        if (gebaut && _seiten[id] is OptionenSeite optionen)
        {
            optionen.Gezeigt();
        }
        if (gebaut && _seiten[id] is HilfeSeite hilfe)
        {
            hilfe.Gezeigt();
        }
        if (_seiten[id] is SucheSeite suche)
        {
            suche.Fokus();
        }
        ZeigeSchritte.Add(("Seitenaufrufe fertig", zeigeUhr.Elapsed.TotalMilliseconds));
        // eingebettet: Kopfzeile der Haelfte („PRÜFUNG / AP1“) statt „LERNEN / PRÜFUNGSTRAINER“
        Brotkrumen(_rahmen?.Haelfte ?? id);
        ZeigeSchritte.Add(("Brotkrumen gesetzt", zeigeUhr.Elapsed.TotalMilliseconds));
        // A 1.15.0: Uebung oder Pruefung aus einem Pruefungsteil markiert diesen Teil (sonst bleibt die Herkunft stehen,
        // solange dieselbe Seite gezeigt wird)
        if (id != _herkunftSeite)
        {
            _herkunft = null;
        }
        _leisten.Markiere(bereichMarke ?? id, _herkunft);
        ZeigeSchritte.Add(("Leiste markiert", zeigeUhr.Elapsed.TotalMilliseconds));
        Core.Diagnose.Haenger.Seite(id);   // Phase 5 W2: Seite fuer die Haenger-Diagnose
    }

    private void NachAbgleich()
    {
        if (!_seiten.TryGetValue(AktuelleSeite, out var seite))
        {
            return;
        }
        switch (seite)
        {
            case DashboardSeite dashboard:
                dashboard.Neu();
                break;
            case FortschrittSeite fortschritt:
                fortschritt.Neu();
                break;
            case KarteikartenSeite karten:
                karten.Gezeigt();
                break;
            case TrainerSeite trainer:
                trainer.Gezeigt();
                break;
            case SzenarioSeite szenarien:
                szenarien.Gezeigt();
                break;
            case NotizblockSeite notizblock:
                notizblock.Gezeigt();
                break;
            case OptionenSeite optionen:
                optionen.Gezeigt();
                break;
            case AbschlussprojektSeite abschluss:
                abschluss.Gezeigt();
                break;
            case Lernplattform.Spiel.SpielSeite spiel:
                // Weisung P8-5 (L1): wie Python, nicht waehrend eines offenen Tickets
                spiel.NachAbgleich();
                break;
        }
    }

    // -- Welle A 1.15.0: Wege der Pruefungsteile ---------------------------------------------------------

    private string? _reiterBeimZeigen;
    private string? _bereichBeimZeigen;

    /// <summary>A 1.17.0: zuletzt gezeigte Haelfte der Pruefung (AP1 oder AP2), dorthin fuehrt „Prüfung“ in den Leisten.</summary>
    public string LetzteHaelfte { get; private set; } = Core.Texte.Pruefungsteile.Teil1;
    private string? _herkunft;
    private string? _herkunftSeite;
    // A 1.19.0 (Weisung P12-440): eingebettete alte Seite (Haelfte, Reiter, Titel der Zurück-Zeile, wohin „Zurück“ fuehrt) und ihr Rahmen
    private (string Haelfte, string Reiter, string Titel, Func<Task> Zurueck)? _rahmen;
    private Control? _rahmenKopfDrin;

    /// <summary>A 1.19.0: Rahmen der eingebetteten Seite (null = keine eingebettet); fuer den Start-Test.</summary>
    internal Control? RahmenKopf { get; private set; }

    /// <summary>A 1.19.0: eingebettet zeigt gerade AP1 bzw. AP2 (null = keine eingebettete Seite).</summary>
    internal string? RahmenHaelfte => _rahmen?.Haelfte;

    private static string HaelfteVon(string teil) => teil == Core.Texte.Pruefungsteile.Teil1 ? Core.Texte.Pruefungsteile.Teil1 : Core.Texte.Pruefungsteile.Teil2;

    /// <summary>
    /// A 1.19.0 (Nico 1, 5a): <paramref name="ziel"/> (Pruefungstrainer oder Szenarien) eingebettet in <paramref name="haelfte"/> zeigen;
    /// die Zurück-Zeile nennt <paramref name="titel"/>, „Zurück“ fuehrt nach <paramref name="zurueck"/>. <paramref name="herkunft"/>
    /// markiert die Leisten (Teil bzw. Haelfte).
    /// </summary>
    private async Task EingebettetAsync(string ziel, string haelfte, string reiter, string titel, Func<Task> zurueck, string herkunft)
    {
        _rahmen = (haelfte, reiter, titel, zurueck);
        LetzteHaelfte = haelfte;
        await MitHerkunftAsync(ziel, herkunft);
    }

    /// <summary>A 1.19.0 (Nico 5a): Pruefungstrainer eingebettet in die zuletzt gewaehlte Haelfte (Suche, Notizblock, Fortschritt, Start).</summary>
    private Task TrainerEingebettetAsync(string titel, Func<Task> zurueck) =>
        EingebettetAsync(Seiten.Trainer, LetzteHaelfte, Core.Texte.Pruefungsteile.Ueben, titel, zurueck, LetzteHaelfte);

    /// <summary>A 1.19.0 (Nico 5a): Szenarien einer Quelle eingebettet in AP1 bzw. AP2, ganze Liste dieser Quelle.</summary>
    /// <param name="passt">das gesuchte Szenario: gehoert es zu den AP1-Fallaufgaben unter AP2 › WiSo (Weisung P12-442, Nico 2b),
    /// erscheint es in AP2</param>
    private async Task SzenarienEingebettetAsync(string quelle, string titel, Func<Task> zurueck, Func<Core.Inhalte.Lerninhalt, bool>? passt = null)
    {
        var haelfte = HaelfteFuerQuelle(quelle);
        if (quelle == Core.Lernen.Quellen.Ap1 && passt is not null
            && await PruefungsteilDaten.Fuer(Programm.Zustand.Sicht, Programm.Zustand.Inhalte) is { } daten
            && daten.Teile.TryGetValue(Core.Texte.Pruefungsteile.Wiso, out var wiso)
            && wiso.SzenarienQuelle == Core.Lernen.Quellen.Ap1 && wiso.Szenarien.Any(passt))
        {
            haelfte = Core.Texte.Pruefungsteile.Teil2;
        }
        var ziel = quelle == Core.Lernen.Quellen.Ap1 ? Seiten.Ap1Szenarien : Seiten.Ap2Szenarien;
        await EingebettetAsync(ziel, haelfte, Core.Texte.Pruefungsteile.Ueben, titel, zurueck, haelfte);
        ((SzenarioSeite)_seiten[ziel]).AlleZeigen();
    }

    private static string ZurueckTitel(string teil, string ziel) =>
        Core.Texte.Beschriftungen.Einsetzen(Core.Texte.Pruefungsteile.ZurueckTitel, teil, ziel);

    /// <summary>Haelfte fuer Szenarien einer Quelle (AP1 bzw. AP2).</summary>
    private static string HaelfteFuerQuelle(string quelle) =>
        quelle == Core.Lernen.Quellen.Ap1 ? Core.Texte.Pruefungsteile.Teil1 : Core.Texte.Pruefungsteile.Teil2;

    /// <summary>Seite eines Pruefungsteils mit gewaehltem Reiter zeigen (Teil 2: Karten „Üben“ und „Prüfen“).</summary>
    internal async Task ZeigeTeilAsync(string id, string? reiter)
    {
        _reiterBeimZeigen = reiter;
        await ZeigeAsync(id);
        if (reiter is not null && _seiten[id] is PruefungsteilSeite teil && teil.Reiter != reiter)
        {
            teil.Gezeigt(reiter);
        }
    }

    /// <summary>Zielseite zeigen und dabei den Pruefungsteil merken, aus dem man kam (Markierung in den Leisten).</summary>
    private async Task MitHerkunftAsync(string ziel, string herkunft)
    {
        _herkunft = herkunft;
        _herkunftSeite = ziel;
        await ZeigeAsync(ziel);
    }

    private PruefungsteilWege PruefungsteilWege() => new(
        (seite, fragen) => _ = TeilFragenAsync(seite, fragen),
        (seite, quelle, eintraege) => _ = TeilSzenarienAsync(seite, quelle, eintraege),
        (seite, satz) => _ = TeilPruefenAsync(seite, Core.Texte.Pruefungsteile.PruefungZeile, k =>
            k.Echt.SatzStartenAsync(Core.Pruefung.Fachrichtung.Nach(Programm.Zustand.Sicht), Core.Texte.Pruefungsteile.Rolle(seite), satz)),
        (ziel, reiter) => _ = ZeigeTeilAsync(ziel, reiter),
        () => _ = TeilPruefenAsync(Core.Texte.Pruefungsteile.B1, Core.Texte.EchtTexte.AmStueckKnopf, k =>
            k.Echt.AmStueckStartenAsync(Core.Pruefung.Fachrichtung.Nach(Programm.Zustand.Sicht))),
        (seite, aufgabe) => _ = TeilUebungAsync(seite, aufgabe),
        (seite, pool) => _ = TeilPruefenAsync(seite, Core.Texte.Pruefungsteile.ProbeklausurZeile, k =>
            k.Echt.ProbeStartenAsync(Core.Pruefung.Fachrichtung.Nach(Programm.Zustand.Sicht), Core.Texte.Pruefungsteile.Rolle(seite), pool)));

    /// <summary>
    /// U525 U0 (Entwurf v2 Bild 4 bis 8): eine Übungsaufgabe im Format 2026 im Pruefungstrainer, eingebettet unter „Üben“ mit der
    /// Zeile „Bereich n · Übungsaufgaben“; „Zurück“ und „Zurück zur Liste“ fuehren zur Liste der Übungsaufgaben des Teils.
    /// </summary>
    /// <summary>Start-Test (FW6 seit U525 Schritt 7): eine Übungsaufgabe zeigen wie der Knopf „Üben“ ihres Teils.</summary>
    internal Task UebungFuerTestsAsync(string seite, Core.Pruefung.Echt.Uebungsaufgabe aufgabe) => TeilUebungAsync(seite, aufgabe);

    private async Task TeilUebungAsync(string seite, Core.Pruefung.Echt.Uebungsaufgabe aufgabe)
    {
        var haelfte = HaelfteVon(seite);
        async Task ZurListeAsync()
        {
            await ZeigeTeilAsync(haelfte, Core.Texte.Pruefungsteile.Ueben);
            if (_seiten.GetValueOrDefault(haelfte) is PruefungsteilSeite teil)
            {
                teil.UebungListeZeigen(seite);
            }
        }
        await EingebettetAsync(Seiten.Trainer, haelfte, Core.Texte.Pruefungsteile.Ueben,
            ZurueckTitel(Core.Texte.Pruefungsteile.BereichKurz(seite), Core.Texte.Pruefungsteile.Szenarien), ZurListeAsync, seite);
        ((TrainerSeite)_seiten[Seiten.Trainer]).Pruefen(k => k.Echt.UebungStartenAsync(aufgabe, () => _ = ZurListeAsync()));
    }

    private async Task TeilFragenAsync(string seite, IReadOnlyList<string> fragen)
    {
        var haelfte = HaelfteVon(seite);
        await EingebettetAsync(Seiten.Trainer, haelfte, Core.Texte.Pruefungsteile.Ueben,
            ZurueckTitel(Core.Texte.Pruefungsteile.BereichKurz(seite), Core.Texte.Pruefungsteile.Pruefungsfragen),
            () => ZeigeTeilAsync(haelfte, Core.Texte.Pruefungsteile.Ueben), seite);
        ((TrainerSeite)_seiten[Seiten.Trainer]).Ueben(fragen);
    }

    private async Task TeilSzenarienAsync(string seite, string quelle, IReadOnlyList<Core.Inhalte.Lerninhalt> eintraege)
    {
        var ziel = quelle == Core.Lernen.Quellen.Ap1 ? Seiten.Ap1Szenarien : Seiten.Ap2Szenarien;
        var haelfte = HaelfteVon(seite);
        await EingebettetAsync(ziel, haelfte, Core.Texte.Pruefungsteile.Ueben,
            ZurueckTitel(Core.Texte.Pruefungsteile.BereichKurz(seite), Core.Texte.Pruefungsteile.Szenarien),
            () => ZeigeTeilAsync(haelfte, Core.Texte.Pruefungsteile.Ueben), seite);
        var fr = Core.Pruefung.Fachrichtung.Nach(Programm.Zustand.Sicht);
        var name = seite == Core.Texte.Pruefungsteile.Teil1 ? Core.Texte.Pruefungsteile.Teil1Titel
            : Core.Texte.Pruefungsteile.Deckblattname(fr, Core.Texte.Pruefungsteile.Rolle(seite));
        ((SzenarioSeite)_seiten[ziel]).NurTeil(eintraege, name);
    }

    private async Task TeilPruefenAsync(string seite, string was, Func<KlausurTeil, Task> starten)
    {
        var haelfte = HaelfteVon(seite);
        await EingebettetAsync(Seiten.Trainer, haelfte, Core.Texte.Pruefungsteile.Pruefen,
            ZurueckTitel(Core.Texte.Pruefungsteile.BereichKurz(seite), was), () => ZeigeTeilAsync(haelfte, Core.Texte.Pruefungsteile.Pruefen), seite);
        ((TrainerSeite)_seiten[Seiten.Trainer]).Pruefen(starten, () => _ = ZeigeTeilAsync(haelfte, Core.Texte.Pruefungsteile.Pruefen));
    }

    public async Task ZeigeAsync(string id)
    {
        // Phase 1 (GP-14 Schritt 4): mit "Godot (Test)" startet der Spiel-Knopf den Godot-Teil (MainView.Godot.cs)
        if (GodotStatt(id))
        {
            await GodotSpielAsync();
            return;
        }
        // A 1.17.0 (Weisung P12-430, Reiter B): „Prüfung“ zeigt die zuletzt gewaehlte Haelfte AP1 oder AP2 (zuerst AP1)
        if (id == Core.Texte.Pruefungsteile.Pruefung)
        {
            id = LetzteHaelfte;
        }
        else if (id is Core.Texte.Pruefungsteile.B1 or Core.Texte.Pruefungsteile.B2 or Core.Texte.Pruefungsteile.Wiso)
        {
            // A 1.19.0 (Nico 4a): die Bereiche haben keine eigene Seite mehr; ihr Unterpunkt am PC oeffnet AP2 › Üben bei diesem Bereich
            _bereichBeimZeigen = id;
            _reiterBeimZeigen ??= Core.Texte.Pruefungsteile.Ueben;
            id = Core.Texte.Pruefungsteile.Teil2;
            LetzteHaelfte = id;
        }
        else if (id is Core.Texte.Pruefungsteile.Teil1 or Core.Texte.Pruefungsteile.Teil2)
        {
            LetzteHaelfte = id;
        }
        var erstes = !_seiten.ContainsKey(id) | _vorgebaut.Remove(id);
        var vorher = AktuelleSeite;
        var uhr = Stopwatch.StartNew();
        // Phase 5 W2 (BE8): Vorgang fuer die Haenger-Diagnose, solange die Seite gebaut wird
        var vorgang = Core.Diagnose.Haenger.Vorgang("seite:" + id);
        // Sammelliste 545 (Weisung L-45): Teile des Wechsels bis zum ersten Bild, getrennt vom Scrollen (nur Messung)
        Programm.SeitenwechselMessung.Beginn(vorher, id, erstes, GezeigteSeite?.GetType().Name ?? "");
        try
        {
            Zeige(id);
        }
        finally
        {
            Core.Diagnose.Haenger.Vorgang(vorgang);
        }
        Programm.SeitenwechselMessung.Gezeigt(TopLevel.GetTopLevel(this), this, ZeigeSchritte, GezeigteSeite);
        var bauen = uhr.Elapsed.TotalMilliseconds;
        await BildFertigAsync();
        var ms = uhr.Elapsed.TotalMilliseconds;
        // Weisung P12-369 Punkt 4: langsamer Seitenwechsel (ueber 400 ms) mit Teilschritten notieren, nur Bericht
        // und nur im Start-Test (AutoModus)
        if (ms > 400 && AutoModus)
        {
            Messung.AutoMessung.Teilschritte((erstes ? "erstes Oeffnen " : "Seitenwechsel (gebaute Seite) ") + id,
                [("Bauen", bauen), ("erstes Bild", ms)]);
        }
        Programm.Diagnosedienst.Seite(vorher, id, ms);
        if (erstes)
        {
            Messwerte.ErstesOeffnen[id] = ms;
        }
        else
        {
            Messwerte.Reihe("Seitenwechsel (gebaute Seite)", ms);
        }
    }

    /// <summary>use_as_template (Seite Testprojekt): erst das Abschlussprojekt zeigen, dann uebernehmen.</summary>
    private async Task AlsVorlageAsync(Core.Inhalte.Lerninhalt vorlage)
    {
        await ZeigeAsync(Seiten.Abschluss);
        ((AbschlussprojektSeite)_seiten[Seiten.Abschluss]).Vorlage(vorlage);
    }

    /// <summary>
    /// "Jetzt wiederholen" (start_review): erst faellige Karteikarten, dann faellige
    /// Pruefungstrainer-Fragen; ohne faellige Aufgaben Hinweis "Wiederholung".
    /// </summary>
    private async Task WiederholenAsync()
    {
        if (await Programm.Zustand.Inhalte is not { } inhalte)
        {
            return;
        }
        var plan = Core.Lernen.Wiederholungsplan.Aus(Programm.Zustand.BuchLesen(), DateOnly.FromDateTime(DateTime.Now), inhalte);
        if (plan.ErsteQuelle() is not { } quelle)
        {
            await Dialog.Zeigen(Core.Texte.KartenTexte.WiederholungTitel, Core.Texte.KartenTexte.NichtsFaellig, Dialog.Ok);
            return;
        }
        var ziel = quelle == Core.Lernen.Quellen.Karte ? Seiten.Karteikarten : Seiten.Trainer;
        if (ziel == Seiten.Trainer)
        {
            // A 1.19.0 (Nico 5a): Pruefungsfragen eingebettet in die zuletzt gewaehlte Haelfte, Zurück zur Startseite
            await TrainerEingebettetAsync(ZurueckTitel(Core.Texte.Pruefungsteile.HerkunftStart, Core.Texte.Pruefungsteile.Wiederholen), () => ZeigeAsync(Seiten.Dashboard));
        }
        else
        {
            await ZeigeAsync(ziel);
        }
        switch (_seiten[ziel])
        {
            case KarteikartenSeite karten:
                karten.Ueben(plan.Sitzung(quelle));
                break;
            case TrainerSeite trainer:
                trainer.Ueben(plan.Sitzung(quelle));
                break;
        }
    }

    /// <summary>
    /// "Jetzt üben" (practice_topic, practice_point, _practice_part): ohne Teile Hinweis; erster
    /// Teil Karteikarten -> Karteikarten ueben; erster Teil Pruefungsfragen -> Pruefungstrainer in
    /// fester Reihenfolge und nach der Runde Rueckfrage zum naechsten Teil.
    /// </summary>
    private Task JetztUebenAsync(List<(string Quelle, List<string> Schluessel)> teile) =>
        JetztUebenAsync(teile, ZurueckTitel(Core.Texte.Pruefungsteile.HerkunftFortschritt, Core.Texte.Pruefungsteile.Pruefungsfragen), () => ZeigeAsync(Seiten.Fortschritt));

    /// <param name="titel">Zurück-Zeile, wenn die Pruefungsfragen eingebettet erscheinen (A 1.19.0, Nico 5a)</param>
    /// <param name="zurueck">wohin „Zurück“ fuehrt</param>
    private async Task JetztUebenAsync(List<(string Quelle, List<string> Schluessel)> teile, string titel, Func<Task> zurueck)
    {
        if (teile.Count == 0)
        {
            await Dialog.Zeigen(Core.Texte.FortschrittTexte.Ueben, Core.Texte.FortschrittTexte.UebenKeine, Dialog.Ok);
            return;
        }
        var (quelle, schluessel) = teile[0];
        var rest = teile.Skip(1).ToList();
        if (quelle == Core.Lernen.Quellen.Karte)
        {
            await ZeigeAsync(Seiten.Karteikarten);
            ((KarteikartenSeite)_seiten[Seiten.Karteikarten]).Ueben(schluessel);
            return;
        }
        await TrainerEingebettetAsync(titel, zurueck);
        var trainer = (TrainerSeite)_seiten[Seiten.Trainer];
        Func<Task>? nachher = null;
        if (rest.Count > 0)
        {
            nachher = async () =>
            {
                var (naechste, fragen) = rest[0];
                if (await Dialog.Zeigen(Core.Texte.FortschrittTexte.WeiterTitel, Core.Texte.FortschrittTexte.WeiterText(naechste, fragen.Count),
                    Core.Texte.TrainerTexte.Ja, Core.Texte.TrainerTexte.Nein) == 0)
                {
                    await JetztUebenAsync(rest);
                }
            };
        }
        trainer.Ueben(schluessel, reihenfolgeBehalten: true, nachher: nachher);
    }

    /// <summary>practice_topic aus "Nach Themen" der Pruefung (Phase 4 W2): wie im Fortschritt.</summary>
    private async Task ThemaUebenAsync(string name)
    {
        if (await FortschrittSeite.ThemaTeileAsync(name) is { } teile)
        {
            var haelfte = _rahmen?.Haelfte ?? LetzteHaelfte;
            await JetztUebenAsync(teile, ZurueckTitel(haelfte == Core.Texte.Pruefungsteile.Teil1 ? Core.Texte.Pruefungsteile.Teil1Titel : Core.Texte.Pruefungsteile.Teil2Titel, Core.Texte.Pruefungsteile.Pruefungsfragen),
                () => ZeigeTeilAsync(haelfte, Core.Texte.Pruefungsteile.Pruefen));
        }
    }

    /// <summary>open_search_hit: Hilfe (Abschnitt aufklappen), Optionen (Bereich aufklappen), Karteikarte, Pruefungsfrage, Szenarien.</summary>
    /// <summary>Aus dem Spiel zu den Karteikarten (open_cards(category, topic)); ohne Fachbereich alle Karteikarten.</summary>
    private async Task SpielKartenAsync(string? fachbereich, string? thema)
    {
        if (fachbereich is null || !Core.Inhalte.Fachbereiche.Alle.Contains(fachbereich))
        {
            await ZeigeAsync(Seiten.Karteikarten);
            return;
        }
        await ZeigeAsync(fachbereich);
        if (thema is not null && _seiten[fachbereich] is KarteikartenSeite karten)
        {
            karten.SetzeFachbereich(fachbereich, thema);
        }
    }

    /// <summary>
    /// A 1.19.0 (Weisung P12-440, Test „andere Wege“): oeffnet Pruefungsfragen bzw. Szenarien ueber Suche, Spiel-Tafel,
    /// Notizblock und Fortschritt genau wie ein Klick dort. Rueckgabe: die Seite, zu der „Zurück“ fuehren muss.
    /// </summary>
    internal async Task<string> AndererWegFuerTestsAsync(string weg)
    {
        var inhalte = (await Programm.Zustand.Inhalte)!;
        var frage = inhalte.Quizfragen.First(q => q.Frage is not null).Frage!;
        var ap1 = inhalte.Ap1Szenarien.FirstOrDefault()?.Titel ?? "";
        var ap2 = inhalte.Ap2Szenarien.FirstOrDefault()?.Titel ?? "";
        var wiso = (await PruefungsteilDaten.Fuer(Programm.Zustand.Sicht, Programm.Zustand.Inhalte))!.Teile[Core.Texte.Pruefungsteile.Wiso].Szenarien.FirstOrDefault();
        switch (weg)
        {
            case "suche-ap1-wiso":
                await TrefferOeffnenAsync(new(Core.Texte.SucheTexte.ArtAp1, null, wiso!.Titel ?? "", ""), wiso.Titel ?? "");
                return Seiten.Suche;
            case "notizblock-ap1-wiso":
                await NotizblockUebenAsync(Core.Lernen.Quellen.Ap1, [(long)(wiso!.Nummer - 1)], null);
                return Seiten.Notizblock;
            case "suche-frage":
                await TrefferOeffnenAsync(new(Core.Texte.SucheTexte.ArtQuiz, null, frage, ""), frage);
                return Seiten.Suche;
            case "suche-ap1":
                await TrefferOeffnenAsync(new(Core.Texte.SucheTexte.ArtAp1, null, ap1, ""), ap1);
                return Seiten.Suche;
            case "suche-ap2":
                await TrefferOeffnenAsync(new(Core.Texte.SucheTexte.ArtAp2, null, ap2, ""), ap2);
                return Seiten.Suche;
            case "spiel-frage":
                await TrefferOeffnenAsync(new(Core.Texte.SucheTexte.ArtQuiz, null, frage, ""), frage, ausSpiel: true);
                return Seiten.Spiel;
            case "notizblock-frage":
                await NotizblockUebenAsync(Core.Lernen.Quellen.Quiz, [frage], null);
                return Seiten.Notizblock;
            case "notizblock-ap1":
                await NotizblockUebenAsync(Core.Lernen.Quellen.Ap1, [0L], null);
                return Seiten.Notizblock;
            case "notizblock-ap2":
                await NotizblockUebenAsync(Core.Lernen.Quellen.Ap2, [0L], null);
                return Seiten.Notizblock;
            case "fortschritt-jetzt-ueben":
                await JetztUebenAsync([(Core.Lernen.Quellen.Quiz, [frage])]);
                return Seiten.Fortschritt;
            default:
                throw new ArgumentException(weg, nameof(weg));
        }
    }

    private async Task TrefferOeffnenAsync(Core.Suche.SuchTreffer treffer, string anfrage, bool ausSpiel = false)
    {
        // A 1.19.0 (Nico 5a): Pruefungsfragen und Szenarien eingebettet, „Zurück“ fuehrt zur Suche bzw. ins Spiel
        var herkunft = ausSpiel ? Core.Texte.Pruefungsteile.HerkunftSpiel : Core.Texte.Pruefungsteile.HerkunftSuche;
        Func<Task> zurueck = ausSpiel ? () => ZeigeAsync(Seiten.Spiel) : () => ZeigeAsync(Seiten.Suche);
        switch (treffer.Art)
        {
            case Core.Hilfe.RundgangTexte.SucheArt:
                // open_section: Abschnitt mit diesem Titel aufklappen (W4)
                await ZeigeAsync(Seiten.Hilfe);
                if (Core.Hilfe.HilfeTexte.Abschnitte.FirstOrDefault(a => a.Titel == treffer.Titel) is { } abschnitt)
                {
                    ((HilfeSeite)_seiten[Seiten.Hilfe]).Oeffnen(abschnitt.Id);
                }
                break;
            case Core.Texte.Optionen.SucheArt:
                var (bereich, vorlagen) = Core.Suche.GlobaleSuche.Ziel(treffer.Titel, anfrage);
                if (bereich is not null)
                {
                    await ZeigeAsync(Seiten.Optionen);
                    ((OptionenSeite)_seiten[Seiten.Optionen]).OeffneBereich(bereich, vorlagen);
                }
                break;
            case Core.Texte.SucheTexte.ArtKarte:
                await ZeigeAsync(Seiten.Karteikarten);
                ((KarteikartenSeite)_seiten[Seiten.Karteikarten]).Springen(treffer.Titel);
                break;
            case Core.Texte.SucheTexte.ArtQuiz:
                await TrainerEingebettetAsync(ZurueckTitel(herkunft, Core.Texte.Pruefungsteile.Pruefungsfrage), zurueck);
                ((TrainerSeite)_seiten[Seiten.Trainer]).Springen(treffer.Titel);
                break;
            case Core.Texte.SucheTexte.ArtAp1:
                // das erste Szenario mit gleichem Titel (Phase 4, W1)
                await SzenarienEingebettetAsync(Core.Lernen.Quellen.Ap1, ZurueckTitel(herkunft, Core.Texte.Pruefungsteile.Szenario), zurueck, s => s.Titel == treffer.Titel);
                ((SzenarioSeite)_seiten[Seiten.Ap1Szenarien]).Springen(treffer.Titel);
                break;
            default:
                await SzenarienEingebettetAsync(Core.Lernen.Quellen.Ap2, ZurueckTitel(herkunft, Core.Texte.Pruefungsteile.Szenario), zurueck);
                ((SzenarioSeite)_seiten[Seiten.Ap2Szenarien]).Springen(treffer.Titel);
                break;
        }
    }

    /// <summary>
    /// Notizblock "Üben"/"Jetzt üben" (NotebookView.practice): Karteikarten bzw. Pruefungstrainer
    /// mit den Fragen der Liste ("Jetzt üben": diese Frage zuerst, Reihenfolge bleibt), Szenarien
    /// und Testprojekte oeffnen den ersten Eintrag.
    /// </summary>
    private async Task NotizblockUebenAsync(string quelle, List<object> schluessel, object? erste)
    {
        switch (quelle)
        {
            case Core.Lernen.Quellen.Karte:
                await ZeigeAsync(Seiten.Karteikarten);
                ((KarteikartenSeite)_seiten[Seiten.Karteikarten]).Ueben(schluessel.Cast<string>());
                break;
            case Core.Lernen.Quellen.Quiz:
                await TrainerEingebettetAsync(ZurueckTitel(Core.Texte.Pruefungsteile.HerkunftNotizblock, Core.Texte.Pruefungsteile.Pruefungsfragen), () => ZeigeAsync(Seiten.Notizblock));
                ((TrainerSeite)_seiten[Seiten.Trainer]).Ueben(schluessel.Cast<string>(), reihenfolgeBehalten: erste is not null);
                break;
            default:
                var ziel = quelle switch
                {
                    Core.Lernen.Quellen.Ap1 => Seiten.Ap1Szenarien,
                    Core.Lernen.Quellen.Ap2 => Seiten.Ap2Szenarien,
                    _ => Seiten.Testprojekt,
                };
                if (ziel == Seiten.Testprojekt)
                {
                    await ZeigeAsync(ziel);
                }
                else
                {
                    var nummer = (int)Convert.ToInt64(schluessel[0], CultureInfo.InvariantCulture) + 1;
                    await SzenarienEingebettetAsync(quelle, ZurueckTitel(Core.Texte.Pruefungsteile.HerkunftNotizblock, Core.Texte.Pruefungsteile.Szenarien), () => ZeigeAsync(Seiten.Notizblock),
                        s => s.Nummer == nummer);
                }
                ((SzenarioSeite)_seiten[ziel]).Oeffnen((int)Convert.ToInt64(schluessel[0], CultureInfo.InvariantCulture));
                break;
        }
    }

    private static TextBlock Text(string text, double groesse = 14, FontWeight gewicht = FontWeight.Normal) =>
        new() { Text = text, FontSize = groesse, FontWeight = gewicht, TextWrapping = TextWrapping.Wrap };

    /// <summary>
    /// Phase 1, K9: "Alte Sicherung pruefen" und "Ergebnis kopieren" wie auf der frueheren
    /// Startseite, jetzt in Optionen &gt; Sicherung (Nico, Frage 4a). Knoepfe, Texte und die
    /// Pruefung selbst (SicherungPruefenAsync, SicherungsPruefung) sind unveraendert.
    /// </summary>
    private Control BaueSicherung()
    {
        var panel = new StackPanel { Spacing = 8 };
        // Phase 5 BE1/BE3 (_build_sicherung): Hilfe, dann [Sicherung erstellen] [Sicherung einspielen]
        panel.Children.Add(Schrift.Text(Core.Texte.SicherungTexte.Hilfe + " " + Core.Texte.SicherungTexte.HilfeAlteApp,
            "Normal", FontWeight.Normal, "Pinsel.text_dim"));
        var zustand = Schrift.Text("", "Normal", FontWeight.Normal, "Pinsel.text_dim");
        zustand.IsVisible = false;
        var erstellen = new RuecksicherungTeil(panel, zustand);
        var einspielen = new EinspielenTeil(panel, zustand, NachAbgleich);
        panel.Children.Add(new WrapPanel { Margin = new Thickness(0, 4, 0, 0), Children = { erstellen.Knopf, einspielen.Knopf } });
        panel.Children.Add(zustand);
        // Phase 2, L5: Lernstand übernehmen (Sicherung, Abgleich-Datei; seit A 1.18.0 ohne die alte Datenbank)
        panel.Children.Add(new UebernahmeTeil(panel).Teil);

        var kopieren = new Button { Content = "Ergebnis kopieren" };
        kopieren.Farbe(Button.BackgroundProperty, "Pinsel.card_alt").Farbe(Button.ForegroundProperty, "Pinsel.text");
        kopieren.Click += async (_, _) =>
        {
            if (TopLevel.GetTopLevel(this)?.Clipboard is { } ablage)
            {
                await ablage.SetTextAsync(_ergebnis.Text ?? "");
                _zustand.Text = "Ergebnis kopiert.";
            }
        };
        var sicherung = new Button { Content = "Alte Sicherung pruefen" };
        sicherung.Farbe(Button.BackgroundProperty, "Pinsel.card_alt").Farbe(Button.ForegroundProperty, "Pinsel.text");
        sicherung.Click += async (_, _) => await SicherungPruefenAsync();
        panel.Children.Add(new WrapPanel { Children = { sicherung, kopieren } });
        panel.Children.Add(Text("\"Alte Sicherung pruefen\" liest eine Kopie einer Sicherung (.fisisicherung) nur lesend. Die Datei bleibt auf diesem Geraet; im Ergebnis stehen nur Zaehlwerte und Pruefsummen, keine Inhalte, kein Dateiname."));
        panel.Children.Add(Text("Linux: Zeigt das Fenster Bildfehler (z. B. ueber eine VNC-Konsole), das Programm mit --software starten (oder LERNPLATTFORM_SOFTWARE=1). Haengt das Tippen, mit --ohne-eingabemethode starten (oder LERNPLATTFORM_IME=0)."));
        panel.Children.Add(_zustand);
        _ergebnis.Farbe(TextBox.ForegroundProperty, "Pinsel.text").Farbe(TextBox.BackgroundProperty, "Pinsel.card");
        // Phase 11 W2: Name fuer den Screenreader (das Feld hat keine sichtbare Beschriftung)
        panel.Children.Add(_ergebnis.Vorlese(Core.Texte.VorleseTexte.SicherungErgebnis));
        _ergebnis.Text = BerichtText();
        return panel;
    }

    /// <summary>Alle schon gebauten Seiten (fuer die Layoutpruefung im Start ohne Bedienung).</summary>
    public IReadOnlyDictionary<string, Control> GebauteSeiten => _seiten;

    /// <summary>A 1.27.0 (Wunsch 479 c, Start-Test): die sichtbaren Teile des Pfads oben, von links nach rechts.</summary>
    public IReadOnlyList<string> PfadFuerTests =>
        [.. new[] { _krumeBereich, _krumeMitte, _krumeSeite }.Where(t => t.IsVisible && !string.IsNullOrEmpty(t.Text)).Select(t => t.Text!)];

    /// <summary>Seitenleiste und untere Leiste (Start-Test, Phase 8 W2b).</summary>
    public Navigationsleisten Leisten => _leisten;

    /// <summary>
    /// Weisung P1-3: Zustand und Ergebnisfeld der Sicherung haengen genau in der
    /// gebauten Optionen-Seite (BaueSicherung laeuft nur einmal, die Seite bleibt im Speicher).
    /// </summary>
    public bool SicherungInOptionen(Control optionen) =>
        _zustand.GetLogicalAncestors().Contains(optionen) && _ergebnis.GetLogicalAncestors().Contains(optionen);

    private string Geraet()
    {
        var top = TopLevel.GetTopLevel(this);
        return top is null ? "" : string.Create(CultureInfo.InvariantCulture,
            $"{top.Bounds.Width:F0}x{top.Bounds.Height:F0} Punkte, Skalierung {top.RenderScaling:F2}");
    }


    private string BerichtText()
    {
        string probe;
        try
        {
            probe = Ablage.UpdateProbe(Update.PaketVersion);
        }
        catch (Exception fehler)
        {
            probe = "nicht lesbar (" + fehler.GetType().Name + ")";
        }
        return Messwerte.Bericht(Geraet())
            + "Version: " + Update.Anzeige + " (Paketversion " + Update.PaketVersion + ")" + Environment.NewLine
            + "Updater: " + (Update.Zustand?.Invoke() ?? "keiner (Android: Update ueber neue APK)") + Environment.NewLine
            + "Datenordner-Probe: " + probe + Environment.NewLine;
    }


    /// <summary>
    /// Spike C mit echtem Lernstand (Auflage A3, Weisung CC P0-3): die Datei wird nur
    /// in den Speicher gelesen; ausgegeben wird nur, was SicherungsPruefung liefert.
    /// Kein Dateiname, kein Pfad, kein Fehlertext.
    /// </summary>
    private async Task SicherungPruefenAsync()
    {
        var top = TopLevel.GetTopLevel(this);
        if (top is null)
        {
            return;
        }
        var auswahl = await top.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Kopie der alten Sicherung (.fisisicherung) waehlen",
            AllowMultiple = false,
        });
        if (auswahl.Count == 0)
        {
            return;
        }
        IReadOnlyList<string> zeilen;
        try
        {
            using var puffer = new MemoryStream();
            await using (var lesen = await auswahl[0].OpenReadAsync())
            {
                await lesen.CopyToAsync(puffer);
            }
            zeilen = SicherungsPruefung.Pruefe(puffer.ToArray());
        }
        catch (Exception)
        {
            zeilen = ["FEHLER C0 (Datei nicht lesbar)"];
        }
        Messwerte.Notiere("ALTE SICHERUNG (nur Zaehlwerte):");
        foreach (var z in zeilen)
        {
            Messwerte.Notiere("  " + z);
        }
        _zustand.Text = "Alte Sicherung geprueft. Jetzt \"Ergebnis kopieren\".";
        _ergebnis.Text = BerichtText();
    }

    /// <summary>Start ohne Bedienung (Umgebungsvariable LERNPLATTFORM_MESSUNG_AUTO=1), fuer Xvfb und CI.</summary>
    private async Task AutoLaufAsync()
    {
        int fehler;
        try
        {
            fehler = await AutoMessung.LaufAsync(this);
        }
        catch (Exception ausnahme)
        {
            // Absturz im Start ohne Bedienung: festhalten und rot beenden statt haengen
            Core.Diagnose.Fehlerprotokoll.Schreiben(ausnahme);
            Messwerte.Notiere("URTEIL: rot (Ausnahme " + ausnahme.GetType().Name + ": " + ausnahme.Message + ")");
            // Sammelliste 418 (Lauf 1150): ohne Stapel war die Stelle des Absturzes nicht zu finden (fehler.log liegt im
            // Datenordner, der in der CI nicht hochgeladen wird); jetzt steht er in der Messdatei
            foreach (var zeile in ausnahme.ToString().Split('\n').Take(80))
            {
                Messwerte.Notiere("Stapel: " + zeile.TrimEnd('\r'));
            }
            fehler = 1;
        }
        _ergebnis.Text = BerichtText();
        var datei = Environment.GetEnvironmentVariable("LERNPLATTFORM_MESSUNG_DATEI") is { Length: > 0 } d ? d : "messung_auto.txt";
        await File.WriteAllTextAsync(datei, _ergebnis.Text);
        Console.WriteLine(_ergebnis.Text);
        if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.Shutdown(fehler == 0 ? 0 : 3);
        }
    }
}
