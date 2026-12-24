using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using Godot;
using Lernplattform.Core.Design;

namespace Lernplattform.GodotLernen;

/// <summary>
/// Weisung EE-W1 (gemeinsame Oberflaechen-Probe, Teil Lernen; Plan GU-79 Abschnitt 5, Nico 2a/4a): Startbildschirm
/// "Lernen | Spielen" in Godot, rein 2D, ohne Stadt. "Lernen" oeffnet sofort das Fragen-Lernen (<see cref="FragenLernen"/>) mit
/// dem echten Core; "Spielen" laedt die Stadt wie heute (<c>res://Haupt.tscn</c>). Nur Probe: gestartet mit der Szene
/// <c>res://Lernen/LernStart.tscn</c> auf der Befehlszeile; das Spiel und die App bleiben unveraendert.
/// <para>Schalter nach <c>--</c>: <c>--skala 1|1.5|2</c>, <c>--dunkel</c>, <c>--lernen</c> (selbst "Lernen" tippen), <c>--ap1</c> (Weg der App am Tablet: Trainer eingebettet in AP1, EE-W6 F6), <c>--messen</c> (selbst "Lernen" tippen, drei Fragen
/// beantworten, Zeiten messen, beenden), <c>--aus &lt;datei&gt;</c> (JSON-Zeile anhaengen), <c>--bild &lt;praefix&gt;</c> (Bilder
/// Startbildschirm, Frage, Antwort speichern), <c>--uhr &lt;s&gt;</c> (vor den Bildern s Sekunden warten, EE-W3 F2), <c>--lernstand &lt;db&gt;</c> (Lernstand, Vorgabe die Datei im Datenordner; immer
/// nur eine Kopie wird gelesen, nie geschrieben).</para>
/// </summary>
public partial class LernStart : Control
{
    private static readonly double ProzessStart = (DateTime.Now - Process.GetCurrentProcess().StartTime).TotalMilliseconds;
    private readonly Stopwatch _uhr = Stopwatch.StartNew();
    private string[] _args = [];
    private Palette _palette = null!;
    private Theme _thema = null!;

    private string? Wert(string schalter)
    {
        var i = Array.IndexOf(_args, schalter);
        return i >= 0 && i + 1 < _args.Length ? _args[i + 1] : null;
    }

    /// <summary>Millisekunden seit dem Start des Prozesses.</summary>
    private double SeitStart => ProzessStart + _uhr.Elapsed.TotalMilliseconds;

    public override async void _Ready()
    {
        _args = ProbeArgumente.Lesen();
        var messen = _args.Contains("--messen");
        if (messen)
        {
            DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled);
        }
        var skala = double.Parse(Wert("--skala") ?? "1", CultureInfo.InvariantCulture);
        GetWindow().ContentScaleFactor = (float)skala;
        LernSymbol.Skala = (float)skala;   // vor dem Thema: Schrift-Varianten und Symbole haengen an der Skala
        _palette = Farbwelt.Berechne(_args.Contains("--dunkel") ? Farbwelt.Dunkel : Farbwelt.Hell, Farbwelt.StandardGrundfarbe, Farbwelt.StandardHintergrund);
        _thema = LernThema.Bauen(_palette);
        Theme = _thema;
        SetAnchorsPreset(LayoutPreset.FullRect);
        // Lerninhalte und Lernstand laden schon im Hintergrund, waehrend der Startbildschirm steht
        // EE-W2: --fragen <datei> = feste Fragen (eine je Zeile) und fester Zufall der Antworten, gleiche Frage wie das App-Bild
        var feste = Wert("--fragen") is { } fragenDatei ? File.ReadAllLines(fragenDatei).Where(z => z.Length > 0).ToList() : null;
        // EE-W5 Punkt 1 (Emulator-Bildpaare): --frage-b64 = Fragetext, wie ihn die Texterkennung im Bild der App las (Base64, UTF-8);
        // die Probe nimmt die aehnlichste Frage des Katalogs; --optionen-b64 = Antworten in der Reihenfolge der App (Zeilen)
        var frageHinweis = B64(Wert("--frage-b64"));
        var laden = Task.Run(() => LernDaten.Laden(Wert("--lernstand"), feste is not null || frageHinweis is not null));
        var start = StartBildschirm(out var lernen, out var spielen);
        AddChild(start);
        await Bild();
        var startbild = SeitStart;
        if (Wert("--bild") is { } praefix)
        {
            Speichern(praefix + "_1_start.png");
        }
        var getippt = new TaskCompletionSource();
        lernen.Pressed += () => getippt.TrySetResult();
        spielen.Pressed += () => GetTree().ChangeSceneToFile("res://Haupt.tscn");
        if (messen || _args.Contains("--lernen"))
        {
            lernen.EmitSignal(BaseButton.SignalName.Pressed);
        }
        await getippt.Task;
        var tipp = SeitStart;
        var daten = await laden;
        if (frageHinweis is not null)
        {
            var gewaehlt = TippProbe.Aehnlichste(frageHinweis, daten.Fragetexte);
            GD.Print("LERNPROBE frage gewaehlt: " + gewaehlt);
            feste = [gewaehlt];
        }
        var seite = new FragenLernen(daten, _palette, _args.Contains("--tastatur") || _args.Contains("--tippen"));
        if (B64(Wert("--optionen-b64")) is { } optionen)
        {
            seite.OptionenVorgabe = optionen.Split('\n', StringSplitOptions.RemoveEmptyEntries);
        }
        start.QueueFree();
        if (_args.Contains("--ap1"))
        {
            // EE-W6 F6: Weg der App am Tablet (Seitenleiste "Prüfung" = AP1, "Prüfungsfragen" Üben): Pruefungstrainer eingebettet
            // unter dem Kopf der Seite AP1, die Uebung startet sofort mit hoechstens 50 Fragen (Uebung.RundeMax) wie in der App;
            // mit der Probe-Frage zuerst, danach die uebrigen in der Reihenfolge des Katalogs
            var fr = Lernplattform.Core.Pruefung.Fachrichtung.Nach("si");
            var teil = Lernplattform.Core.Texte.Pruefungsteile.Teil1;
            var huelle = new VBoxContainer();
            huelle.AddThemeConstantOverride("separation", 0);
            huelle.AddChild(Ap1Kopf.Bauen(_palette, fr));
            seite.Eingebettet();
            seite.SizeFlagsVertical = SizeFlags.ExpandFill;
            huelle.AddChild(seite);
            AddChild(new LernRahmen(_palette, Lernplattform.Core.Texte.Pruefungsteile.Kopf(teil, fr, pc: true)!, huelle, teil));
            if (feste is { Count: > 0 })
            {
                feste = [.. feste, .. daten.Fragetexte.Where(f => !feste.Contains(f))];
            }
        }
        else
        {
            AddChild(new LernRahmen(_palette, Lernplattform.Core.Texte.Navigation.KopfPc.First(k => k.Id == "quiz"), seite));
        }
        seite.Starten(feste);
        await Bild();
        var ersteFrage = SeitStart;
        if (Wert("--bild") is { } p2)
        {
            Speichern(p2 + "_2_frage.png");
        }
        if (!messen)
        {
            await HandProben(seite);
            if (seite.ErsteOption is { } o1)
            {
                GD.Print("LERNPROBE knoepfe option1 " + TippProbe.Text(TippProbe.Bildpunkte(o1)) + " einreichen " + TippProbe.Text(TippProbe.Bildpunkte(seite.EinreichenKnopf)));
                GD.Print("LERNPROBE option1 text: " + seite.ErsteOptionText);
            }
            GD.Print("LERNPROBE hand: Startbild " + Ms(startbild) + " ms, erste Frage " + Ms(ersteFrage - tipp) + " ms nach dem Tippen");
            if (_args.Contains("--ende"))
            {
                GetTree().Quit();
            }
            return;
        }
        // drei Fragen beantworten (immer die erste Option), je Schritt bis zum Bild messen
        var schritte = new List<double>();
        for (var i = 0; i < 3; i++)
        {
            var t0 = SeitStart;
            seite.ErsteOptionWaehlenUndEinreichen();
            await Bild();
            schritte.Add(SeitStart - t0);
            if (i == 0 && Wert("--bild") is { } p3)
            {
                Speichern(p3 + "_3_antwort.png");
            }
            t0 = SeitStart;
            seite.Weiter();
            await Bild();
            schritte.Add(SeitStart - t0);
        }
        schritte.Sort();
        var zeile = new Dictionary<string, object>
        {
            ["teil"] = "lernen",
            ["weg"] = "godot",
            ["system"] = OS.GetName(),
            ["grafik"] = RenderingServer.GetVideoAdapterName(),
            ["startbild_ms"] = Ms(startbild),
            ["erste_frage_nach_tipp_ms"] = Ms(ersteFrage - tipp),
            ["start_bis_erste_frage_ms"] = Ms(ersteFrage),
            ["daten_ms"] = Ms(daten.LadenMs),
            ["fragen"] = daten.Fragen,
            ["lernstand"] = daten.Lernstand,
            ["sicht"] = daten.Sicht,
            ["pakete"] = daten.Pakete,
            ["schritt_mittel_ms"] = Ms(schritte.Average()),
            ["schritt_max_ms"] = Ms(schritte[^1]),
            ["knoten"] = Performance.GetMonitor(Performance.Monitor.ObjectNodeCount),
            ["speicher_godot_mb"] = Math.Round(OS.GetStaticMemoryUsage() / 1048576.0, 2),
            ["speicher_verwaltet_mb"] = Math.Round(GC.GetTotalMemory(false) / 1048576.0, 2),
        };
        var text = JsonSerializer.Serialize(zeile);
        GD.Print("LERNPROBE " + text);
        if (Wert("--aus") is { } aus)
        {
            // Lauf 1 der Probe (Windows): ein falscher Pfad warf hier, das Programm endete nie und lief bis zur Zeitgrenze;
            // jetzt endet es sofort mit Rueckgabe 1 und nennt den Pfad
            try
            {
                File.AppendAllText(aus, text + "\n");
            }
            catch (Exception fehler) when (fehler is IOException or UnauthorizedAccessException)
            {
                GD.PrintErr("FEHLER: Ergebnis nicht geschrieben: " + Path.GetFullPath(aus) + ": " + fehler.Message);
                GetTree().Quit(1);
                return;
            }
        }
        GetTree().Quit();
    }

    /// <summary>
    /// Proben fuer die Bilder "von Hand" (ohne Messung): <c>--markieren</c> markiert den Fragetext und kopiert ihn in die
    /// Zwischenablage (Godot fertig: RichTextLabel.SelectAll, Zwischenablage des Systems), <c>--tastatur</c> setzt den Fokus in das
    /// Freitextfeld (am Tablet oeffnet Godot die Bildschirmtastatur selbst). Danach ein Bild <c>_4_hand.png</c>.
    /// </summary>
    private async Task HandProben(FragenLernen seite)
    {
        if (_args.Contains("--markieren"))
        {
            var kopiert = seite.FrageMarkierenUndKopieren();
            GD.Print("LERNPROBE markiert und kopiert: " + kopiert.Length + " Zeichen, Zwischenablage gleich: " + (DisplayServer.ClipboardGet() == kopiert));
        }
        if (_args.Contains("--einreichen"))
        {
            seite.ErsteOptionWaehlenUndEinreichen();
            await Bild();
        }
        if (_args.Contains("--tippen"))
        {
            // EE-W5 Punkt 2: kein GrabFocus; die Probe nennt das Feld in Bildpunkten, emulator.sh tippt hinein (adb shell input tap)
            seite.FreitextVorbereiten();
            await TippProbe.Ablauf(this, "LERNPROBE", () => seite.Freitext);
        }
        if (_args.Contains("--tastatur"))
        {
            seite.FreitextFokus();
            for (var i = 0; i < 90; i++)
            {
                await Bild();
            }
            GD.Print("LERNPROBE Tastatur: Hoehe " + DisplayServer.VirtualKeyboardGetHeight() + " px");
        }
        // EE-W3 F2: --uhr <s> wartet s Sekunden vor den Bildern (wie das Foto-Werkzeug der App, das zwischen den Bildern ruht);
        // die Uhr der Sitzung laeuft dabei weiter (Zeile im Protokoll vorher und nachher)
        if (Wert("--uhr") is { } warten)
        {
            GD.Print("LERNPROBE Uhr vorher: " + seite.UhrText);
            await ToSignal(GetTree().CreateTimer(double.Parse(warten, System.Globalization.CultureInfo.InvariantCulture)), SceneTreeTimer.SignalName.Timeout);
            await Bild();
            await Bild();
            GD.Print("LERNPROBE Uhr nach " + warten + " s: " + seite.UhrText);
        }
        await Bild();
        if (Wert("--bild") is { } praefix)
        {
            if (_args.Contains("--antwort"))
            {
                // EE-W2: Bildpaar nach dem Einreichen (erste Antwort, wie das App-Bild) und ganz unten
                Speichern(praefix + "_2_frage.png");
                seite.NachUnten();
                await Bild();
                await Bild();
                Speichern(praefix + "_2b_frage_unten.png");
                seite.ScrollVertical = 0;
                seite.ErsteOptionWaehlenUndEinreichen();
                await Bild();
                await Bild();
                Speichern(praefix + "_3_antwort.png");
                seite.NachUnten();
                await Bild();
                await Bild();
                Speichern(praefix + "_3b_antwort_unten.png");
            }
            else
            {
                Speichern(praefix + "_4_hand.png");
            }
        }
    }

    private static string? B64(string? wert) => wert is null ? null : System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(wert));

    private int _tastatur;

    /// <summary>
    /// EE-W5 Punkt 2: die Bildschirmtastatur verkleinert die Flaeche (wie <c>Buehne</c> im Werkzeug), das Feld mit dem Fokus rollt
    /// dann in den sichtbaren Teil. Godot zeichnet auf Android ueber den ganzen Bildschirm, die Tastatur liegt darueber.
    /// </summary>
    public override void _Process(double delta)
    {
        if (!DisplayServer.HasFeature(DisplayServer.Feature.VirtualKeyboard))
        {
            return;
        }
        var hoehe = DisplayServer.VirtualKeyboardGetHeight();
        if (hoehe == _tastatur)
        {
            return;
        }
        _tastatur = hoehe;
        OffsetBottom = -hoehe / GetWindow().ContentScaleFactor;
        if (GetViewport().GuiGetFocusOwner() is { } fokus)
        {
            Callable.From(() => SichtbarRollen(fokus)).CallDeferred();
        }
    }

    private static void SichtbarRollen(Control fokus)
    {
        for (var n = fokus.GetParent(); n is not null; n = n.GetParent())
        {
            if (n is ScrollContainer rollen)
            {
                rollen.EnsureControlVisible(fokus);
                return;
            }
        }
    }

    private static double Ms(double ms) => Math.Round(ms, 1);

    private void Speichern(string datei) => GetViewport().GetTexture().GetImage().SavePng(datei);

    private async Task Bild() => await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);

    /// <summary>
    /// EE-W2: Startbildschirm "Lernen | Spielen" im Stil der heutigen App (keine eigene Gestaltung): Logo-Zeile wie die
    /// Seitenleiste, Banner mit dem Verlauf "hero" wie "Dein Lernstand" auf dem Dashboard, darunter zwei Karten wie "Deine
    /// Abschlusspruefung" (Kopf mit Strich 4 x 14 und Titel 11 fett in Grossbuchstaben, Symbol aus Satz 3, Knopf mit Verlauf).
    /// </summary>
    private Control StartBildschirm(out Button lernen, out Button spielen)
    {
        var p = _palette;
        Color F(string n) => AppStil.F(p, n);
        var flaeche = new PanelContainer();
        flaeche.SetAnchorsPreset(LayoutPreset.FullRect);
        flaeche.AddThemeStyleboxOverride("panel", new StyleBoxFlat { BgColor = F("bg") });
        // EE-W3: wie die Seiten der App ueber die ganze Breite, Rand 16 rundum, oben beginnend (vorher mittig hoechstens 760 breit)
        var mitte = new MarginContainer();
        foreach (var seite in (string[])["left", "right", "top", "bottom"])
        {
            mitte.AddThemeConstantOverride("margin_" + seite, 16);
        }
        flaeche.AddChild(mitte);
        var stapel = AppStil.Stapel(14);
        stapel.SizeFlagsVertical = SizeFlags.ShrinkBegin;
        mitte.AddChild(stapel);
        var logo = new HBoxContainer();
        logo.AddThemeConstantOverride("separation", 0);
        logo.AddChild(new LogoRing(p, 34) { SizeFlagsVertical = SizeFlags.ShrinkCenter });
        logo.AddChild(new Control { CustomMinimumSize = new Vector2(12, 0) });
        logo.AddChild(AppStil.Zeile(Lernplattform.Core.Texte.Navigation.Logo, 21, true, F("text")));
        logo.AddChild(new Control { CustomMinimumSize = new Vector2(7, 0) });
        var logoRechts = new VBoxContainer { SizeFlagsVertical = SizeFlags.ShrinkCenter };
        logoRechts.AddThemeConstantOverride("separation", 0);
        logoRechts.AddChild(AppStil.Zeile(Lernplattform.Core.Texte.Navigation.LogoZusatz, AppStil.Winzig, false, F("muted")));
        logoRechts.AddChild(AppStil.Zeile(Lernplattform.Core.Texte.Beschriftungen.Einsetzen(Lernplattform.Core.Texte.Navigation.Fusszeile, LernRahmen.Version()), AppStil.Winzig, false, F("muted")));
        logo.AddChild(logoRechts);
        stapel.AddChild(logo);
        // Banner wie "Dein Lernstand" (Verlauf hero schraeg, Ecken 16, Titel 22 fett und Zeile 12 in on_accent)
        var banner = new PanelContainer();
        banner.AddThemeStyleboxOverride("panel", new StyleBoxEmpty());
        var verlauf = new Verlauf(p.Verlaeufe["hero"], waagerecht: false, ecke: 16);
        banner.AddChild(verlauf);
        var bannerText = AppStil.Stapel(6);
        bannerText.AddChild(AppStil.Text("Fachinformatiker Lernplattform", AppStil.Titel, true, F("on_accent")));
        bannerText.AddChild(AppStil.Text("Lernen für die Abschlussprüfung oder in der Stadt spielen", AppStil.Klein, false, F("on_accent")));
        var bannerRand = new MarginContainer();
        foreach (var (seite, wert) in (ReadOnlySpan<(string, int)>)[("left", 20), ("right", 20), ("top", 18), ("bottom", 18)])
        {
            bannerRand.AddThemeConstantOverride("margin_" + seite, wert);
        }
        bannerRand.AddChild(bannerText);
        banner.AddChild(bannerRand);
        stapel.AddChild(banner);
        var karten = new HBoxContainer();
        karten.AddThemeConstantOverride("separation", 14);
        lernen = AppStil.Knopf("Lernen", true, p);
        spielen = AppStil.Knopf("Spielen", true, p);
        karten.AddChild(StartKarte("LERNEN", "Lernen", "Prüfungstrainer, Karteikarten und Prüfungen", lernen));
        karten.AddChild(StartKarte("SPIEL", "Spielen", "Die Stadt erkunden und Aufgaben lösen", spielen));
        stapel.AddChild(karten);
        lernen.CallDeferred(Control.MethodName.GrabFocus);
        return flaeche;
    }

    /// <summary>Karte mit Kopf wie Schrift.KopfKarte (Strich 4 x 14 accent, Titel 11 fett accent), Symbol 40, Titel 16 fett, Zeile 12 muted, Knopf.</summary>
    private Control StartKarte(string symbol, string titel, string zeile, Button knopf)
    {
        var p = _palette;
        Color F(string n) => AppStil.F(p, n);
        var inhalt = AppStil.Stapel(12);
        var kopf = new HBoxContainer();
        kopf.AddThemeConstantOverride("separation", 8);
        kopf.AddChild(new ColorRect { Color = F("accent"), CustomMinimumSize = new Vector2(4, 14), SizeFlagsVertical = SizeFlags.ShrinkCenter });
        kopf.AddChild(AppStil.Zeile(titel.ToUpperInvariant(), AppStil.Winzig, true, F("accent")));
        inhalt.AddChild(kopf);
        var zeileOben = new HBoxContainer();
        zeileOben.AddThemeConstantOverride("separation", 12);
        zeileOben.AddChild(new TextureRect
        {
            Texture = LernSymbol.Satz(symbol, F("muted"), F("accent2"), F("card"), 40),
            CustomMinimumSize = new Vector2(40, 40),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            SizeFlagsVertical = SizeFlags.ShrinkCenter,
        });
        var texte = AppStil.Stapel(2);
        texte.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        texte.AddChild(AppStil.Text(titel, AppStil.Mittel, true, F("text")));
        texte.AddChild(AppStil.Text(zeile, AppStil.Klein, false, F("muted")));
        zeileOben.AddChild(texte);
        inhalt.AddChild(zeileOben);
        knopf.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        knopf.CustomMinimumSize = new Vector2(140, AppStil.KnopfHoehe);
        inhalt.AddChild(knopf);
        var karte = AppStil.Karte(inhalt, p);
        karte.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        return karte;
    }
}
