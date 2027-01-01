using System.Globalization;
using System.Text.Json;
using Godot;
using Lernplattform.GodotSpiel.Figuren;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel.Arkade;

/// <summary>
/// Weisung ARK-2: vertritt beim Testen den Automaten der App. Startet ein Spiel aus einem Paket-Ordner (<c>--paket</c>) oder, wenn das
/// Spiel im selben Projekt liegt, direkt. Wird nie ausgeliefert. Aufruf nach <c>--</c>: <c>--kennung arkade_x [--paket ordner] [--touch]
/// [--pegel datei.wav [--dauer 30]] (nimmt auf, was aus den Lautsprechern kaeme, und beendet) [--grafik niedrig|mittel|hoch] (ohne Angabe niedrig; hoch auf Wunsch mit Godots Angabe <c>--rendering-method forward_plus</c> vor dem <c>--</c>) [--stumm] [--kleidung alltag] [--app 1.67.3] [--nur-pruefen] [--klickprobe [--klickprobe-alt]] [--beendenprobe "Text des Knopfs" [--womit Maus|Enter|Leertaste|Controller|Finger] [--beenden-alt]] [--start-alt] [--belegenprobe [--belegenprobe-alt taste|ohne-aufraeumen]]</c>. Andere Angaben darf das Spiel selbst lesen.
/// Ohne Angaben (Doppelklick auf das Programm) nimmt er das Paket im Ordner <c>paket</c> neben dem Programm. Schreibt laufend ein Protokoll
/// (Godots <c>logs/godot.log</c>, jede Zeile sofort), damit nach einem Absturz dasteht, was zuletzt geschah.
/// </summary>
public partial class Wirt : Control
{
    private string[] _angaben = [];
    private string _kennung = "";
    private Label _text = null!;
    private CenterContainer _schirm = null!;
    private ColorRect _grund = null!;
    private Button _knopf = null!;
    private string? _paket;
    private double _seitZeile;
    private int _bilder;
    private double _laengstes;
    private ArkadeGeraet? _geraet;
    private AudioEffectRecord? _aufnahme;

    public override void _Ready()
    {
        _angaben = OS.GetCmdlineUserArgs();
        // der Endbildschirm gehoert dem Wirt: das Spiel raeumt seine Belegung beim Beenden weg, dann waere A am Controller ohne Wirkung
        InputMap.ActionAddEvent("ui_accept", ArkadeFesthalten.Halten(new InputEventJoypadButton { ButtonIndex = JoyButton.A, Device = -1 }));
        AppDomain.CurrentDomain.UnhandledException += (_, e) => Protokoll("FEHLER ohne Fang: " + e.ExceptionObject);
        TaskScheduler.UnobservedTaskException += (_, e) => Protokoll("FEHLER in Aufgabe: " + e.Exception);
        _paket = Wert("--paket") ?? PaketDaneben();
        _kennung = Wert("--kennung") ?? PaketWert(_paket, "kennung") ?? ErsteKennung() ?? "";
        Mindestgroesse();
        Protokoll($"Start {Time.GetDatetimeStringFromSystem()} {_kennung}, {OS.GetName()} {OS.GetVersion()}, {OS.GetProcessorName()}, "
            + $"{RenderingServer.GetVideoAdapterName()} {RenderingServer.GetVideoAdapterApiVersion()} Treiber {string.Join(' ', OS.GetVideoAdapterDriverInfo())}, "
            + $"Fenster {DisplayServer.WindowGetSize()} bei {DisplayServer.ScreenGetRefreshRate():0} Hz, Ton {AudioServer.GetDriverName()} {AudioServer.GetMixRate():0} {AudioServer.GetSpeakerMode()}, "
            + $"Controller [{string.Join(", ", Input.GetConnectedJoypads().Select(Input.GetJoyName))}], Beruehrungsbildschirm {(DisplayServer.IsTouchscreenAvailable() ? "ja" : "nein")}");
        // SetAnchorsPreset allein behaelt die Groesse 0: der Text laege oben links statt in der Mitte
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Ignore;
        // dunkel wie Godots Startfenster (project.godot, boot_splash), sonst stuende der Text vor Godots Grau
        _grund = new ColorRect { Color = new(0.02f, 0.03f, 0.07f), MouseFilter = MouseFilterEnum.Ignore, Visible = false };
        AddChild(_grund);
        _grund.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _schirm = new CenterContainer();
        AddChild(_schirm);
        _schirm.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var kasten = new VBoxContainer { CustomMinimumSize = new(560, 0) };
        kasten.AddThemeConstantOverride("separation", 24);
        _schirm.AddChild(kasten);
        _text = new Label { HorizontalAlignment = HorizontalAlignment.Center, AutowrapMode = TextServer.AutowrapMode.WordSmart };
        _text.AddThemeFontSizeOverride("font_size", 26);
        kasten.AddChild(_text);
        _knopf = new Button { Text = "Noch einmal spielen", CustomMinimumSize = new(0, 64), Visible = false };
        _knopf.AddThemeFontSizeOverride("font_size", 24);
        _knopf.Pressed += Starten;
        kasten.AddChild(_knopf);
        if (Wert("--pegel") is not null)
        {
            _aufnahme = new AudioEffectRecord { Format = AudioStreamWav.FormatEnum.Format16Bits };
            AudioServer.AddBusEffect(0, _aufnahme);
            _aufnahme.SetRecordingActive(true);
            ArkadeTon.Aus = Hat("--pegel-alt");
        }
        // das Schliessen uebernimmt ArkadeEnde, siehe dort
        GetTree().AutoAcceptQuit = false;
        if (Hat("--belegenprobe"))
        {
            Belegenprobe(Wert("--belegenprobe-alt"));
            return;
        }
        if (Hat("--geraetprobe"))
        {
            Geraetprobe(Hat("--geraetprobe-alt"));
            return;
        }
        Startbild();
    }

    /// <summary>
    /// EE-W62h 10 (Nicos Lenovo ohne Tastatur zeigte WASD): ein Schild am Touch-Geraet zeigt nur Finger-Bedienung, bis wirklich eine Tastatur, Maus oder ein Controller
    /// benutzt wird; Lautstaerke (Bildschirmfoto = Ein/Aus + Leiser), Zurueck-Geste, Medientasten und aus Fingern erzeugte Mausereignisse schalten nicht um; ohne
    /// angeschlossene Tastatur zaehlt keine Taste. Ein Wechsel zeigt sofort die neue Bedienung. <c>--geraetprobe-alt</c> = Gegenprobe: statt der Leiser-Taste
    /// kommt ein W, das muss als Fehler auffallen.
    /// </summary>
    private void Geraetprobe(bool alt)
    {
        var falsch = 0;
        void Pruefen(string was, bool gut, string ist)
        {
            falsch += gut ? 0 : 1;
            GD.Print($"GERAETPROBE {(gut ? "gut" : "FEHLER")}: {was} ({ist})");
        }
        ArkadeEingabe.Einrichten();
        var geraet = new ArkadeGeraet(true);
        var schild = new ArkadeSchild(geraet, [new("Schießen", [ArkadeBelegung.Schiessen]), new("Springen", [ArkadeBelegung.Springen])]);
        AddChild(geraet);
        AddChild(schild);
        string Zeigt() => $"{geraet.Jetzt}: " + string.Join(", ", schild.Gezeigt.Select(z => $"{z.Form} {z.Text}"));
        bool NurFinger() => geraet.Jetzt == ArkadeGeraet.Art.Finger && schild.Gezeigt.Count > 0 && schild.Gezeigt.All(z => z.Form == ArkadeZeichenForm.Wort);
        bool Tasten() => geraet.Jetzt == ArkadeGeraet.Art.Tastatur && schild.Gezeigt.Any(z => z.Form is ArkadeZeichenForm.Taste or ArkadeZeichenForm.MausLinks or ArkadeZeichenForm.MausRechts);
        void Taste(Key k) => geraet._Input(ArkadeFesthalten.Halten(new InputEventKey { Keycode = k, Pressed = true }));
        Pruefen("Start am Touch-Geraet: nur Finger", NurFinger(), Zeigt());
        foreach (var k in alt ? [Key.W] : new[] { Key.Volumedown, Key.Volumeup, Key.Back, Key.Mediaplay })
        {
            Taste(k);
            Pruefen($"Taste {k} (hat auch ein Tablet ohne Tastatur): bleibt Finger", NurFinger(), Zeigt());
        }
        geraet._Input(ArkadeFesthalten.Halten(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = true, Device = (int)InputEvent.DeviceIdEmulation }));
        Pruefen("Maus aus dem Finger erzeugt: bleibt Finger", NurFinger(), Zeigt());
        Pruefen("ohne angeschlossene Tastatur zaehlt keine Taste (W, A, Leertaste)",
            !ArkadeGeraet.IstTastatur(Key.W, false) && !ArkadeGeraet.IstTastatur(Key.A, false) && !ArkadeGeraet.IstTastatur(Key.Space, false), "IstTastatur(…, false)");
        Pruefen("mit Tastatur zaehlen W und Leertaste, Leiser nie", ArkadeGeraet.IstTastatur(Key.W, true) && ArkadeGeraet.IstTastatur(Key.Space, true)
            && !ArkadeGeraet.IstTastatur(Key.Volumedown, true), "IstTastatur(…, true)");
        // am PC meldet Godot immer eine Tastatur: ein W schaltet sofort auf Tasten
        Taste(Key.W);
        Pruefen("echte Taste W: sofort Tasten", Tasten(), Zeigt());
        geraet._Input(ArkadeFesthalten.Halten(new InputEventScreenTouch { Pressed = true }));
        Pruefen("Finger: sofort wieder nur Finger", NurFinger(), Zeigt());
        geraet._Input(ArkadeFesthalten.Halten(new InputEventJoypadButton { Pressed = true }));
        Pruefen("Controller-Knopf: sofort Controller", geraet.Jetzt == ArkadeGeraet.Art.Controller && schild.Gezeigt.Any(z => z.Form == ArkadeZeichenForm.Knopf), Zeigt());
        GD.Print($"GERAETPROBE fertig, {falsch} FEHLER");
        ArkadeEnde.Beenden(GetTree());
    }

    /// <summary>
    /// Weisung ARK-122: <see cref="ArkadeEingabe.Belegen"/> legt eine Aufgabe auf eine andere Taste oder Maustaste, die bisherigen Tasten und Maustasten liegen
    /// beiseite, Controller-Knoepfe bleiben; <see cref="ArkadeEingabe.Aufraeumen"/> (Spiel verlassen) legt alles wieder wie vorher. Prueft das an einer Aufgabe nur
    /// der Arkade (Schiessen) und an einer, die es vorher schon gab (Springen mit eigener Taste, wie in der App die Stadt). Laeuft auch ohne Bildschirm.
    /// <c>--belegenprobe-alt taste</c> = Gegenprobe mit <see cref="ArkadeEingabe.Taste"/> statt Belegen fuer die Maustaste, <c>ohne-aufraeumen</c> = ohne Aufraeumen.
    /// </summary>
    private void Belegenprobe(string? alt)
    {
        static string[] Tasten(string a) => [.. InputMap.ActionGetEvents(a).OfType<InputEventKey>().Select(k => OS.GetKeycodeString(k.Keycode)).Order()];
        static string[] Maus(string a) => [.. InputMap.ActionGetEvents(a).OfType<InputEventMouseButton>().Select(m => m.ButtonIndex.ToString()).Order()];
        static string Controller(string a) => string.Join(", ", InputMap.ActionGetEvents(a).Where(e => e is InputEventJoypadButton or InputEventJoypadMotion).Select(e => e.AsText()).Order());
        static string Alles() => string.Join("\n", InputMap.GetActions().Select(a => a.ToString()).Order()
            .Select(a => a + ": " + string.Join(", ", InputMap.ActionGetEvents(a).Select(e => e.AsText()).Order())));
        var falsch = 0;
        void Pruefen(string was, bool gut, string ist)
        {
            falsch += gut ? 0 : 1;
            GD.Print($"BELEGENPROBE {(gut ? "gut" : "FEHLER")}: {was} ({ist})");
        }
        string Liste(string[] l) => l.Length == 0 ? "nichts" : string.Join(" ", l);
        const string schiessen = ArkadeBelegung.Schiessen, springen = ArkadeBelegung.Springen;
        if (!InputMap.HasAction(springen))
        {
            InputMap.AddAction(springen);
        }
        InputMap.ActionAddEvent(springen, ArkadeFesthalten.Halten(new InputEventKey { Keycode = Key.Kp0, Device = -1 }));
        var vorher = Alles();
        ArkadeEingabe.Einrichten();
        var (knopfSchiessen, knopfSpringen) = (Controller(schiessen), Controller(springen));
        Pruefen("eingerichtet: Schiessen hat Taste und Controller", Tasten(schiessen).Length > 0 && knopfSchiessen.Length > 0, $"Tasten {Liste(Tasten(schiessen))}, Controller {knopfSchiessen}");
        // ARK-137: ein Schild, das schon in der Welt steht, zeigt die neue Belegung sofort
        var geraet = new ArkadeGeraet(false);
        var schild = new ArkadeSchild(geraet, [new("Schießen", [schiessen]), new("Springen", [springen])]);
        AddChild(geraet);
        AddChild(schild);
        var bild = schild.GetNode<MeshInstance3D>("Bild");
        void Schild(string was, ArkadeZeichenForm form, string text, Mesh vor) => Pruefen("Schild zeigt sofort " + was,
            schild.Gezeigt.Count > 0 && schild.Gezeigt[0].Form == form && schild.Gezeigt[0].Text == text && bild.Mesh != vor && bild.Mesh.GetSurfaceCount() > 0,
            string.Join(", ", schild.Gezeigt.Select(z => $"{z.Form} {z.Text}")));
        var netz = bild.Mesh;
        ArkadeEingabe.Belegen(schiessen, "P");
        Schild("P", ArkadeZeichenForm.Taste, "P", netz);
        netz = bild.Mesh;
        Pruefen("Schiessen auf P: nur noch P, keine Maustaste, Controller gleich", Tasten(schiessen) is ["P"] && Maus(schiessen).Length == 0 && Controller(schiessen) == knopfSchiessen,
            $"Tasten {Liste(Tasten(schiessen))}, Maus {Liste(Maus(schiessen))}");
        if (alt == "taste")
        {
            ArkadeEingabe.Taste(schiessen, "Maus rechts");
        }
        else
        {
            ArkadeEingabe.Belegen(schiessen, "Maus rechts");
        }
        Pruefen("Schiessen auf Maus rechts: keine Taste mehr, nur die rechte Maustaste, Controller gleich",
            Tasten(schiessen).Length == 0 && Maus(schiessen) is ["Right"] && Controller(schiessen) == knopfSchiessen, $"Tasten {Liste(Tasten(schiessen))}, Maus {Liste(Maus(schiessen))}");
        Schild("die rechte Maustaste", ArkadeZeichenForm.MausRechts, "rechte Maustaste", netz);
        geraet._Input(ArkadeFesthalten.Halten(new InputEventJoypadButton { Pressed = true }));
        netz = bild.Mesh;
        ArkadeEingabe.Knopf(schiessen, "Y");
        Schild("Y am Controller", ArkadeZeichenForm.Knopf, "Y", netz);
        ArkadeEingabe.Knopf(schiessen, "RT");
        schild.Free();
        geraet.Free();
        ArkadeEingabe.Belegen(springen, "K");
        Pruefen("Springen (gab es vorher) auf K: nur noch K, Controller gleich", Tasten(springen) is ["K"] && Controller(springen) == knopfSpringen, $"Tasten {Liste(Tasten(springen))}");
        if (alt != "ohne-aufraeumen")
        {
            ArkadeEingabe.Aufraeumen();
        }
        var nachher = Alles();
        Pruefen("Spiel verlassen: alle Aufgaben wieder wie vorher (Springen wieder mit eigener Taste, Schiessen weg)", nachher == vorher,
            $"{nachher.Split('\n').Except(vorher.Split('\n')).Count()} Zeilen anders");
        GD.Print($"BELEGENPROBE fertig, {falsch} FEHLER");
        ArkadeEnde.Beenden(GetTree());
    }

    private bool _endet;

    /// <summary>Kleinstes Fenster am PC, wenn das Spiel in <c>arkade.json</c> nichts anderes sagt (ARK-117).</summary>
    internal static readonly Vector2I MindestfensterStandard = new(1280, 720);

    /// <summary>Angabe <c>min_fenster</c> aus <c>arkade.json</c> („Breite x Hoehe“, z. B. „1600x900“); fehlt sie oder ist sie unlesbar, gilt der Standard.</summary>
    internal static Vector2I Mindestfenster(string? angabe) => angabe?.Split('x') is [var b, var h]
        && int.TryParse(b, NumberStyles.None, CultureInfo.InvariantCulture, out var breite) && int.TryParse(h, NumberStyles.None, CultureInfo.InvariantCulture, out var hoehe)
        && breite > 0 && hoehe > 0 ? new(breite, hoehe) : MindestfensterStandard;

    /// <summary>
    /// Am PC laesst sich das Fenster nie kleiner ziehen als das Spiel es braucht (Fund AEA-14: bei 640 x 360 lag „Spiel verlassen“ unter dem Rand);
    /// ist es schon kleiner, wird es so gross. Tablet und Handy fuellen den Bildschirm und bleiben unveraendert. <c>--fenster-alt</c> = Gegenprobe ohne.
    /// </summary>
    private void Mindestgroesse()
    {
        if (OS.HasFeature("mobile") || Hat("--fenster-alt") || !MitBildschirm(DisplayServer.GetName()))
        {
            return;
        }
        var min = Mindestfenster(PaketWert(_paket, "min_fenster"));
        DisplayServer.WindowSetMinSize(min);
        var jetzt = DisplayServer.WindowGetSize();
        if (jetzt.X < min.X || jetzt.Y < min.Y)
        {
            DisplayServer.WindowSetSize(new(Math.Max(jetzt.X, min.X), Math.Max(jetzt.Y, min.Y)));
        }
        Protokoll($"Fenster mindestens {min.X} x {min.Y}");
    }

    /// <summary>Hat Godot einen Bildschirm, auf dem Bilder gezeichnet werden? Mit <c>--headless</c> heisst der Anzeige-Treiber „headless“.</summary>
    internal static bool MitBildschirm(string anzeigeTreiber) => anzeigeTreiber != "headless";

    /// <summary>
    /// Text des Startbilds. Der Titel steht in Anfuehrungszeichen, damit der Satz auch bei Mehrzahl-Titeln stimmt
    /// („Die Drachen“ wird geladen, nicht „Die Drachen wird geladen“). Ohne Titel: „Das Spiel wird geladen“.
    /// </summary>
    internal static string Ladetext(string? titel) => string.IsNullOrWhiteSpace(titel)
        ? "Das Spiel wird geladen …\nDer erste Start dauert etwas länger."
        : $"„{titel}“ wird geladen …\nDer erste Start dauert etwas länger.";

    /// <summary>
    /// Laden und das erste Bild eines Spiels (Godot baut dabei seine Grafik-Programme) dauern beim allerersten Start einige Sekunden. Solange bleibt das
    /// zuletzt gezeigte Bild stehen, und das war bisher ein leeres (ARK-112). Darum zuerst dieses Startbild, und das Laden erst, wenn es auf dem
    /// Bildschirm ist. <c>--start-alt</c> = Gegenprobe ohne Startbild.
    /// </summary>
    private async void Startbild()
    {
        // ohne Bildschirm (--headless) zeichnet Godot keine Bilder, FramePostDraw kommt nie: dann direkt laden (ARK-115)
        var bildschirm = MitBildschirm(DisplayServer.GetName());
        if (!bildschirm)
        {
            Protokoll("Ohne Bildschirm: kein Startbild");
        }
        if (bildschirm && !Hat("--start-alt") && !Hat("--nur-pruefen"))
        {
            Zeigen(Ladetext(PaketWert(_paket, "titel")), false);
            // zwei Bilder: nach dem zweiten ist das erste sicher ausgegeben
            for (var i = 0; i < 2; i++)
            {
                await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            }
            Protokoll("Startbild steht");
        }
        if (!_endet)
        {
            Starten();
            Protokoll("Spiel geladen");
            if (!bildschirm)
            {
                return;
            }
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            Protokoll("Erstes Bild des Spiels");
        }
    }

    private void Starten()
    {
        var szene = $"res://arkade/{_kennung}/start.tscn";
        if (_paket is { } ordner)
        {
            var befund = ArkadeLader.Laden(ordner, _kennung, Wert("--app") ?? "1.67.3");
            GD.Print($"WIRT Paket {befund.Status}: {befund.Grund}");
            if (befund.Status != ArkadeStatus.Bereit)
            {
                Zeigen(befund.Text, false);
                return;
            }
            szene = befund.Kopf!.Startszene;
        }
        if (Hat("--nur-pruefen"))
        {
            ArkadeEnde.Beenden(GetTree());
            return;
        }
        var kontext = new ArkadeKontext
        {
            Kennung = _kennung,
            Speicherort = $"user://arkade/{_kennung}/",
            // ein PC mit Beruehrungsbildschirm oder Stifttablett bleibt ein PC: dort zielt die Maus
            Touch = Hat("--touch") || (OS.HasFeature("mobile") && DisplayServer.IsTouchscreenAvailable()),
            Ton = Hat("--stumm") ? 0 : 1,
            Musik = Hat("--stumm") ? 0 : 1,
            Grafik = Enum.TryParse<ArkadeGrafik>(Wert("--grafik"), true, out var stufe) ? stufe : ArkadeKontext.Grundstellung,
            Figur = () => Stadtfigur(Wert("--kleidung") ?? "alltag"),
            Protokoll = Protokoll,
        };
        Protokoll($"WIRT Grafik {kontext.Grafik}, Darsteller {RenderingServer.GetCurrentRenderingMethod()}");
        var spiel = ArkadeLader.Starten(this, szene, kontext, s =>
        {
            s.ErfolgErreicht += e => GD.Print("WIRT Erfolg " + e);
            s.BildFertig += LadebildWeg;
            // erst nach dem laufenden Bild: ein Spiel darf sich auch schon beim Starten beenden
            s.Beendet += p => Callable.From(() => Fertig(s, p)).CallDeferred();
        });
        // solange gespielt wird, ist der Startbildschirm weg: auch leer finge er sonst Klicks ab (Weisung ARK-10)
        _schirm.Visible = Hat("--klickprobe-alt");
        _grund.Visible = false;
        _knopf.Visible = false;
        _text.Text = "";
        if (spiel is { ErstesBildDa: false })
        {
            LadebildHalten();
        }
        if (spiel?.GetNodeOrNull<ArkadeGeraet>("Geraet") is { } geraet)
        {
            geraet.Gewechselt += () => Protokoll("Bedient mit " + geraet.Jetzt);
            _geraet = geraet;
        }
        if (spiel is null)
        {
            GD.Print("WIRT Startszene fehlt: " + szene);
            Zeigen("Das Spiel lässt sich nicht starten (Startszene fehlt).", false);
        }
        else if (Hat("--klickprobe"))
        {
            Klickprobe();
        }
        else if (Hat("--endprobe") && !_endprobe)
        {
            _endprobe = true;
            Endprobe();
        }
        else if (Wert("--beendenprobe") is { } beenden && !_endprobe)
        {
            _endprobe = true;
            Beendenprobe(beenden, Wert("--womit") ?? "Maus");
        }
    }

    private CanvasLayer? _ladebild;

    /// <summary>
    /// Weisung ARK-122a: ein Spiel, das sein erstes Bild selbst meldet (<see cref="ArkadeSpiel.ErstesBildDa"/>), bekommt bis dahin das Ladebild ueber alles
    /// gelegt, auch ueber seine eigenen Tafeln (sonst saehe man z. B. eine Auswahl vor schwarzem Grund). Es faengt Klicks ab, solange es steht.
    /// </summary>
    private void LadebildHalten()
    {
        _ladebild = new CanvasLayer { Layer = 120, Name = "Ladebild" };
        var grund = new ColorRect { Color = _grund.Color, MouseFilter = MouseFilterEnum.Stop };
        _ladebild.AddChild(grund);
        grund.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var mitte = new CenterContainer { MouseFilter = MouseFilterEnum.Ignore };
        grund.AddChild(mitte);
        mitte.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var text = new Label { Text = Ladetext(PaketWert(_paket, "titel")), HorizontalAlignment = HorizontalAlignment.Center, AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = new(560, 0) };
        text.AddThemeFontSizeOverride("font_size", 26);
        mitte.AddChild(text);
        AddChild(_ladebild);
        Protokoll("Ladebild bleibt, bis das Spiel sein erstes Bild meldet");
    }

    private void LadebildWeg()
    {
        if (_ladebild is not null)
        {
            _ladebild.QueueFree();
            _ladebild = null;
            Protokoll("Ladebild weg: das Spiel meldet sein erstes Bild");
        }
    }

    /// <summary>
    /// Kommt die Maus ueberall beim Spiel an? Faehrt ein Raster ueber das ganze Fenster ab und fragt Godot, wer dort die Klicks bekaeme.
    /// <c>--klickprobe-alt</c> laesst den leeren Startbildschirm liegen (Gegenprobe).
    /// </summary>
    private async void Klickprobe()
    {
        await ToSignal(GetTree().CreateTimer(1), SceneTreeTimer.SignalName.Timeout);
        var (gross, alle, gefangen) = (GetViewport().GetVisibleRect().Size, 0, new List<Vector2>());
        for (var x = 10f; x < gross.X; x += 20)
        {
            for (var y = 10f; y < gross.Y; y += 20)
            {
                ArkadeFesthalten.Senden(GetViewport(), new InputEventMouseMotion { Position = new(x, y), GlobalPosition = new(x, y) });
                alle++;
                if (GetViewport().GuiGetHoveredControl() is { } c && (c == this || c == _schirm || _schirm.IsAncestorOf(c)))
                {
                    gefangen.Add(new(x, y));
                }
            }
        }
        var bereich = gefangen.Count == 0 ? "" : $", von {gefangen.Aggregate((a, b) => a.Min(b)) - new Vector2(10, 10)} bis {gefangen.Aggregate((a, b) => a.Max(b)) + new Vector2(10, 10)}";
        GD.Print($"KLICKPROBE {(gefangen.Count == 0 ? "gut" : "FEHLER")}: der Startbildschirm faengt {gefangen.Count} von {alle} Punkten{bereich}");
        ArkadeEnde.Beenden(GetTree());
    }

    private bool _endprobe;

    private async Task Warten(double s) => await ToSignal(GetTree().CreateTimer(s), SceneTreeTimer.SignalName.Timeout);

    private Button? Suchen(string text) => GetTree().Root.FindChildren("*", "Button", true, false).OfType<Button>().FirstOrDefault(b => b.Text == text && b.IsVisibleInTree());

    /// <summary>Einen Knopf mit echten Ereignissen durch Godots Eingabe druecken.</summary>
    private async Task Druecken(string womit, Button b)
    {
        var mitte = b.GetGlobalRect().GetCenter();
        Action<bool> was = womit switch
        {
            "Maus" => an => ArkadeFesthalten.Senden(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = an, Position = mitte, GlobalPosition = mitte, ButtonMask = an ? MouseButtonMask.Left : 0 }),
            "Finger" => an => ArkadeFesthalten.Senden(new InputEventScreenTouch { Pressed = an, Position = mitte }),
            "Enter" => an => ArkadeFesthalten.Senden(new InputEventKey { Keycode = Key.Enter, PhysicalKeycode = Key.Enter, Pressed = an }),
            "Leertaste" => an => ArkadeFesthalten.Senden(new InputEventKey { Keycode = Key.Space, PhysicalKeycode = Key.Space, Pressed = an }),
            _ => an => ArkadeFesthalten.Senden(new InputEventJoypadButton { ButtonIndex = JoyButton.A, Pressed = an }),
        };
        ArkadeFesthalten.Senden(new InputEventMouseMotion { Position = mitte, GlobalPosition = mitte, Relative = Vector2.One });
        await Warten(0.1);
        was(true);
        await Warten(0.1);
        was(false);
        await Warten(0.8);
    }

    /// <summary>
    /// Chat 29.12.: der Beenden-Knopf des Spiels beendet das Testprogramm. Drueckt den Knopf mit diesem Text; endet das Programm danach nicht von selbst, kommt
    /// nach 20 s die Zeile FEHLER. <c>--beenden-alt</c> = Gegenprobe (bisheriger Endbildschirm). Danach muss der Rueckgabewert 0 sein.
    /// </summary>
    private async void Beendenprobe(string text, string womit)
    {
        ArkadeEingabe.EchtesGamepadFuerProbe = _ => true;
        await Warten(2);
        if (Suchen(text) is not { } knopf)
        {
            GD.Print($"BEENDENPROBE FEHLER: kein Knopf „{text}“ zu sehen");
            ArkadeEnde.Beenden(GetTree());
            return;
        }
        knopf.GrabFocus();
        GD.Print($"BEENDENPROBE drueckt „{text}“ mit {womit}");
        await Druecken(womit, knopf);
        await Warten(20);
        GD.Print("BEENDENPROBE FEHLER: das Programm laeuft nach 20 s noch");
        ArkadeEnde.Beenden(GetTree());
    }

    /// <summary>
    /// Weisung ARK-95: „Zurück zur Halle“ am Titel und danach „Noch einmal spielen“ auf dem Endbildschirm, mit Maus, Tastatur, Controller und Finger. Jedes Mal
    /// muss das Spiel wirklich enden und wirklich neu anfangen. Die Knoepfe bekommen echte Ereignisse durch Godots Eingabe.
    /// </summary>
    private async void Endprobe()
    {
        ArkadeEingabe.EchtesGamepadFuerProbe = _ => true;
        var falsch = 0;
        foreach (var womit in new[] { "Maus", "Enter", "Leertaste", "Controller A", "Finger" })
        {
            await Warten(1);
            var halle = Suchen("Zurück zur Halle");
            // den Weg des Rahmens dorthin prueft die Knopf-Probe des Spiels
            halle?.GrabFocus();
            if (halle is not null)
            {
                await Druecken(womit, halle);
            }
            var ende = _knopf.IsVisibleInTree() && Suchen("Zurück zur Halle") is null;
            if (ende)
            {
                await Druecken(womit, _knopf);
            }
            var neu = ende && !_knopf.IsVisibleInTree() && Suchen("Zurück zur Halle") is not null;
            falsch += neu ? 0 : 1;
            GD.Print($"ENDPROBE {(neu ? "gut" : "FEHLER")}: {womit}, {(halle is null ? "kein Knopf „Zurück zur Halle“" : !ende ? "das Spiel endet nicht" : !neu ? "„Noch einmal spielen“ startet nicht" : "endet und startet neu")}");
            if (!neu && ende)
            {
                // die naechste Eingabe soll trotzdem geprueft werden
                Starten();
            }
        }
        GD.Print($"ENDPROBE fertig, {falsch} FEHLER");
        ArkadeEnde.Beenden(GetTree());
    }

    /// <summary>Jede Sekunde eine Zeile: Bilder, laengstes Bild, Speicher und wie viele Grafik-Programme der Treiber bisher bauen musste.</summary>
    public override void _Process(double delta)
    {
        if (_aufnahme is not null && Wert("--pegel") is { } wav && Time.GetTicksMsec() > double.Parse(Wert("--dauer") ?? "30", CultureInfo.InvariantCulture) * 1000)
        {
            _aufnahme.SetRecordingActive(false);
            _aufnahme.GetRecording().SaveToWav(wav);
            _aufnahme = null;
            ArkadeEnde.Beenden(GetTree());
        }
        _bilder++;
        _laengstes = Math.Max(_laengstes, delta);
        _seitZeile += delta;
        if (_seitZeile < 1)
        {
            return;
        }
        static double Zahl(Performance.Monitor m) => Performance.GetMonitor(m);
        var gebaut = Zahl(Performance.Monitor.PipelineCompilationsCanvas) + Zahl(Performance.Monitor.PipelineCompilationsMesh) + Zahl(Performance.Monitor.PipelineCompilationsSurface)
            + Zahl(Performance.Monitor.PipelineCompilationsDraw) + Zahl(Performance.Monitor.PipelineCompilationsSpecialization);
        Protokoll($"{_bilder / _seitZeile:0} Bilder/s, laengstes {_laengstes * 1000:0} ms, Speicher {Zahl(Performance.Monitor.MemoryStatic) / 1e6:0} + C# {GC.GetTotalMemory(false) / 1e6:0} MB, "
            + $"Grafik {Zahl(Performance.Monitor.RenderVideoMemUsed) / 1e6:0} MB, Knoten {Zahl(Performance.Monitor.ObjectNodeCount):0}, Objekte {Zahl(Performance.Monitor.ObjectCount):0}, "
            + $"Maus {(_geraet is not null && IsInstanceValid(_geraet) && _geraet.Maus ? "zielt" : "aus")}, gebaut {gebaut:0}, Aufraeumen {GC.CollectionCount(0)}/{GC.CollectionCount(2)}");
        (_bilder, _laengstes, _seitZeile) = (0, 0, 0);
    }

    public override void _Notification(int was)
    {
        if (was == NotificationWMCloseRequest)
        {
            Protokoll("Fenster wird geschlossen");
            _endet = true;
            ArkadeEnde.Beenden(GetTree());
        }
        else if (was == NotificationApplicationFocusOut || was == NotificationApplicationFocusIn)
        {
            Protokoll(was == NotificationApplicationFocusIn ? "Fenster vorn" : "Fenster nicht mehr vorn");
        }
        else if (was == NotificationExitTree)
        {
            Protokoll("Ende (ordentlich)");
        }
    }

    private static void Protokoll(string zeile) => GD.Print(string.Create(CultureInfo.InvariantCulture, $"PROTOKOLL {Time.GetTicksMsec() / 1000.0:0.000} {zeile}"));

    /// <summary>Der Mann aus der Stadt in Spielgroesse, Teile unveraendert, immer die Nahfassung (der Fernfassung fehlen aus der Naehe Stiefel). In der App baut sie das Spiel.</summary>
    private static Node3D Stadtfigur(string kleidung)
    {
        var f = FigurModell.Bauen("mann", kleidung, "kurz", false, fern: false);
        f.Wurzel.Scale = Vector3.One * f.Skala;
        // Haar und Brauen sind grau gemalt und werden wie in der Stadt eingefaerbt (hier braun)
        foreach (var netz in f.Haar.Concat(f.Haut))
        {
            for (var i = 0; i < netz.Mesh.GetSurfaceCount(); i++)
            {
                if (netz.Mesh.SurfaceGetMaterial(i) is StandardMaterial3D m && m.ResourceName.Contains("Hair", StringComparison.Ordinal))
                {
                    var braun = (StandardMaterial3D)m.Duplicate();
                    braun.AlbedoColor = new Color("6b4a33") / (141f / 255f);
                    netz.SetSurfaceOverrideMaterial(i, braun);
                }
            }
        }
        return f.Wurzel;
    }

    private void Fertig(ArkadeSpiel spiel, int punkte)
    {
        GD.Print("WIRT Beendet " + punkte);
        // In der App geht es hier zurueck in die Arkadehalle. Im Testprogramm gibt es sie nicht, also endet das Programm, auf demselben Weg wie beim
        // Schliessen des Fensters (AEB-30a). Den Endbildschirm mit „Noch einmal spielen“ braucht nur die Endprobe (startet dasselbe Spiel mehrmals neu).
        if (!Hat("--endprobe") && !Hat("--beenden-alt"))
        {
            ArkadeEnde.Beenden(GetTree());
            return;
        }
        LadebildWeg();
        spiel.QueueFree();
        Zeigen($"Spiel beendet. Punkte: {punkte}", true);
    }

    private void Zeigen(string text, bool nochmal)
    {
        (_schirm.Visible, _grund.Visible) = (true, true);
        _text.Text = text;
        _knopf.Visible = nochmal;
        if (nochmal)
        {
            _knopf.GrabFocus();
        }
        if (Hat("--nur-pruefen"))
        {
            ArkadeEnde.Beenden(GetTree());
        }
    }

    private bool Hat(string name) => _angaben.Contains(name);

    private string? Wert(string name)
    {
        var i = Array.IndexOf(_angaben, name);
        return i >= 0 && i + 1 < _angaben.Length ? _angaben[i + 1] : null;
    }

    /// <summary>Im Testprogramm liegt das Paket neben dem Programm; im Editor gibt es keins.</summary>
    private static string? PaketDaneben()
    {
        var ordner = Path.Combine(Path.GetDirectoryName(OS.GetExecutablePath()) ?? "", "paket");
        return File.Exists(Path.Combine(ordner, ArkadePaket.KopfDatei)) ? ordner : null;
    }

    private static string? PaketWert(string? ordner, string name)
    {
        try
        {
            using var kopf = ordner is null ? null : JsonDocument.Parse(File.ReadAllText(Path.Combine(ordner, ArkadePaket.KopfDatei)));
            return kopf?.RootElement.GetProperty(name).GetString();
        }
        catch (Exception e) when (e is IOException or JsonException or KeyNotFoundException)
        {
            return null;
        }
    }

    private static string? ErsteKennung() =>
        DirAccess.Open("res://arkade")?.GetDirectories().FirstOrDefault(d => ResourceLoader.Exists($"res://arkade/{d}/start.tscn"));
}
