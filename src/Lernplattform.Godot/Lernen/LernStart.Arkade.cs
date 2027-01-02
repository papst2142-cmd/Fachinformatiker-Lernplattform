using Godot;
using Lernplattform.GodotEngine;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotLernen;

/// <summary>
/// Weisung EE-W11 (Nico 25.12.2026 14:55, U1 Geruest): dritte Wahl "Arkade" des Startbildschirms. Die Seite zeigt die FERTIGEN
/// Arkade-Spiele aus <see cref="ArkadeListe.Spiele"/>; ein Spiel fuellt den Bildschirm (Szene im selben Programm, kein zweiter Prozess),
/// danach geht es zurueck zur Arkade-Liste (EE-W12, Nico 15:57). Gleiches Muster wie spaeter der Automat in der Arkadehalle (Stadt 3).
/// <para>Schalter nach <c>--</c>: <c>--arkade</c> (Seite gleich zeigen, fuer Bilder), <c>--arkade-pakete &lt;ordner&gt;</c> (Ordner der
/// Pakete, Vorgabe <c>arkade/</c> neben dem Programm).</para>
/// </summary>
public partial class LernStart
{
    /// <summary>Kennwort des eigenen Symbols (Spielautomat, <see cref="LernSymbol.Automat"/>); Satz 3 des Core hat keins.</summary>
    private const string ArkadeSymbol = "ARKADE";

    /// <summary>Mindestbreite einer Karte: darunter bricht die Zeile um (Handy hochkant), statt ueber den Rand zu ragen.</summary>
    private const int KarteMinBreite = 240;

    /// <summary>
    /// Startet ein Spiel unter dem uebergebenen Knoten und ruft am Ende den Rueckweg; false = konnte nicht starten. Gesetzt von der
    /// Arkade-Grundlage (Paket pruefen und laden, <c>ArkadeLader</c>), sobald sie auf main ist; bis dahin zeigt die Karte den Grund.
    /// </summary>
    /// EE-W14: angebunden an <see cref="LernArkadeStart.Starten"/> (Lader der Grundlage); Proben duerfen ihn ersetzen.
    public static Func<ArkadeSpielEintrag, string, Node, Action, bool>? SpielStarten { get; set; } = LernArkadeStart.Starten;

    private Control? _arkadeSeite;
    private readonly List<(Control Karte, Button Knopf)> _startKarten = [];
    private readonly List<(Control Karte, Button Knopf)> _arkadeKarten = [];
    private Label? _arkadeHinweis;

    private bool ArkadeSichtbar => _arkadeSeite is { Visible: true };

    /// <summary>Ordner der Arkade-Pakete (je Spiel ein Unterordner mit <c>arkade.json</c> und <c>spiel.pck</c>).</summary>
    /// EE-W14: am Mac in <c>Spiel.app/Contents/Resources/arkade</c>, auf Android aus der APK in den Datenordner kopiert
    /// (<see cref="ArkadeApk.Bereitstellen"/>).
    private string ArkadePakete() => ArkadeDienst.PaketOrdner = ArkadePaketeBestimmen();

    private string ArkadePaketeBestimmen()
    {
        if (Wert("--arkade-pakete") is { } ordner)
        {
            return ordner;
        }
        var programm = Path.GetDirectoryName(OS.GetExecutablePath()) ?? ".";
        if (_args.Contains("--arkade-apk"))
        {
            return ArkadeApk.Bereitstellen();   // Probe am PC: Weg wie auf Android (aus res://arkade_apk kopieren)
        }
        return OS.GetName() switch
        {
            "Android" => ArkadeApk.Bereitstellen(),
            "macOS" => Path.Combine(programm, "..", "Resources", ArkadeListe.Ordner),
            _ => Path.Combine(programm, ArkadeListe.Ordner),
        };
    }

    private void ArkadeZeigen()
    {
        _arkadeSeite ??= ArkadeSeiteBauen();
        if (_arkadeSeite.GetParent() is null)
        {
            AddChild(_arkadeSeite);
        }
        _arkadeSeite.Visible = true;
        if (_start is not null)
        {
            _start.Visible = false;
        }
        GD.Print("LERNPROBE seite=arkade");
        _ = ArkadeKartenPruefen();
        if (Wert("--arkade-karte") is { } kennung)
        {
            _ = ArkadeKarteZeigen(kennung);
        }
    }

    /// <summary>Kennung des Spiels an seiner Karte (Meta), fuer <see cref="ArkadeKarteZeigen"/>.</summary>
    private const string KarteKennung = "arkade_kennung";

    private ScrollContainer? _arkadeRollen;

    /// <summary>
    /// Nur Probe (Schalter <c>--arkade-karte &lt;kennung&gt;</c>, Weisung EE-W57 Punkt 3): rollt die Arkade-Liste mit Godots eigenem
    /// Mittel (<see cref="ScrollContainer.EnsureControlVisible"/>) bis zur Karte dieses Spiels; Rueckfall der Belege, wenn das Wischen
    /// die Karte nicht ins Bild bringt. Der Knopf "Spielen" dieser Karte bekommt den Fokus (wie nach Tastatur oder Controller), die
    /// Probe drueckt ihn dann mit der Eingabetaste (ui_accept). Kein Bedienelement, die Liste sieht aus wie sonst.
    /// </summary>
    private async Task ArkadeKarteZeigen(string kennung)
    {
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        var (karte, knopf) = _arkadeKarten.FirstOrDefault(k => IsInstanceValid(k.Karte) && k.Karte.GetMeta(KarteKennung, "").AsString() == kennung);
        if (karte is null || knopf is null || _arkadeRollen is null)
        {
            GD.Print("LERNPROBE FEHLER arkade karte_gezeigt kennung=" + kennung + " (keine Karte)");
            return;
        }
        _arkadeRollen.EnsureControlVisible(karte);
        knopf.GrabFocus();
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        GD.Print($"LERNPROBE arkade karte_gezeigt kennung={kennung} wert={_arkadeRollen.ScrollVertical} fokus={(knopf.HasFocus() ? "ja" : "nein")}");
    }

    private async Task ArkadeKartenPruefen()
    {
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        KartenPruefen("arkade", _arkadeKarten);
    }

    /// <summary>
    /// EE-W12 Fund 1: Karten einer Reihe gleich hoch, Knoepfe auf einer Linie (<see cref="KartenReihe"/>). Zeile
    /// <c>LERNPROBE karten &lt;name&gt; gleich</c> oder <c>LERNPROBE FEHLER karten &lt;name&gt;: ...</c> (die Bilder-Probe wertet sie aus).
    /// </summary>
    private static void KartenPruefen(string name, List<(Control Karte, Button Knopf)> reihe)
    {
        var lagen = reihe.Where(k => k.Karte.IsVisibleInTree())
            .Select(k => new KartenLage(k.Karte.GlobalPosition.Y, k.Karte.Size.Y, k.Knopf.GlobalPosition.Y)).ToList();
        var fehler = lagen.Count == 0 ? "keine Karten sichtbar" : KartenReihe.Fehler(lagen);
        GD.Print(fehler is null ? $"LERNPROBE karten {name} gleich ({lagen.Count} Karten)" : $"LERNPROBE FEHLER karten {name}: {fehler}");
    }

    /// <summary>Von der Arkade-Seite zurueck zum Startbildschirm; false = die Arkade-Seite war nicht offen.</summary>
    private bool ArkadeZurueck()
    {
        // A 1.68.4 (EE-W54a/56a, Lauf 52868144895): waehrend ein Spiel laedt oder laeuft, ist die Liste verborgen; die Zurueck-Geste
        // fiel darum bis Beenden() durch und schloss am Handy die ganze App (alle 6 Spiele, Handy und Tablet). Die Geste gehoert dann
        // dem Spiel (Pause, soweit es sie kennt); die App bleibt offen.
        if (_arkadeLaeuft is not null || _ladeHinweis is not null)
        {
            GD.Print("LERNPROBE arkade zurueck_taste im_spiel app_bleibt");
            return true;
        }
        if (!ArkadeSichtbar)
        {
            return false;
        }
        if (_arkadeAusApp)
        {
            GD.Print("LERNPROBE arkade zurueck_zur_app");
            Beenden();
            return true;
        }
        _arkadeSeite!.Visible = false;
        if (_start is not null)
        {
            _start.Visible = true;
        }
        GD.Print("LERNPROBE seite=start");
        return true;
    }

    /// <summary>
    /// A 1.68.4 (Weisung EE-W57 Punkt 1, EE-W54a Punkt 3 "jedes Spiel start- und verlassbar"): der App-eigene Rueckweg aus JEDEM
    /// Arkade-Spiel, unabhaengig vom Spielcode. Die Zurueck-Geste (Handy, Tablet) im laufenden Spiel geht denselben Weg wie das Ende
    /// des Spiels (<c>Rueckweg</c> aus <see cref="SpielStarten_"/>: Buehne frei, die Szene verlaesst den Baum, das Laufbuch notiert
    /// das saubere Ende, Skala zurueck) und zeigt wieder die Arkade-Liste; die App bleibt offen. Waehrend das Spiel noch laedt, tut
    /// die Geste nichts (die App bleibt offen, das Laden laeuft zu Ende). Nur die Geste, nicht Escape am PC (Escape gehoert der
    /// Pause der Spiele). false = kein Arkade-Spiel offen.
    /// </summary>
    private bool ArkadeGesteImSpiel()
    {
        if (_arkadeLaeuft is not null && _args.Contains("--arkade-geste-aus"))
        {
            // nur Gegenprobe der Belege (EE-W57 Punkt 3): der Stand vor Punkt 1, die Geste gehoert dem Spiel
            GD.Print("LERNPROBE arkade zurueck_taste im_spiel app_bleibt gegenprobe");
            return true;
        }
        if (_arkadeLaeuft is { } laeuft)
        {
            GD.Print("LERNPROBE arkade zurueck_taste im_spiel -> liste kennung=" + _arkadeKennung);
            laeuft.Rueckweg();
            return true;
        }
        if (_ladeHinweis is not null)
        {
            GD.Print("LERNPROBE arkade zurueck_taste im_spiel laedt app_bleibt");
            return true;
        }
        return false;
    }

    /// <summary>Kennung des laufenden Arkade-Spiels (fuer die Zeilen der Probe), null = keins.</summary>
    private string? _arkadeKennung;

    private Control ArkadeSeiteBauen()
    {
        var p = _palette;
        Color F(string n) => AppStil.F(p, n);
        var flaeche = new PanelContainer();
        flaeche.SetAnchorsPreset(LayoutPreset.FullRect);
        flaeche.AddThemeStyleboxOverride("panel", new StyleBoxFlat { BgColor = F("bg") });
        var rollen = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        flaeche.AddChild(rollen);
        _arkadeRollen = rollen;
        // EE-W57 Punkt 3 (Belege): jedes Ende eines Bildlaufs steht im Protokoll, damit die Probe sieht, ob ein Wischen gewirkt hat
        rollen.ScrollEnded += () => GD.Print($"LERNPROBE arkade rollen wert={rollen.ScrollVertical} max={(int)rollen.GetVScrollBar().MaxValue}");
        var rand = new MarginContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        foreach (var seite in (string[])["left", "right", "top", "bottom"])
        {
            rand.AddThemeConstantOverride("margin_" + seite, 16);
        }
        rollen.AddChild(rand);
        var stapel = AppStil.Stapel(14);
        rand.AddChild(stapel);
        // Kopfzeile wie die Seiten der App: Titel links, "Zurueck" rechts
        var kopf = new HBoxContainer();
        kopf.AddThemeConstantOverride("separation", 12);
        kopf.AddChild(new TextureRect
        {
            Texture = LernSymbol.Automat(F("muted"), F("accent2"), F("bg"), 34),
            CustomMinimumSize = new Vector2(34, 34),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            SizeFlagsVertical = SizeFlags.ShrinkCenter,
        });
        var titel = AppStil.Zeile("Arkade", 21, true, F("text"));
        titel.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        kopf.AddChild(titel);
        var zurueck = AppStil.Knopf("Zurück", false, p);
        zurueck.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        zurueck.Pressed += () => ArkadeZurueck();
        kopf.AddChild(zurueck);
        stapel.AddChild(kopf);
        stapel.AddChild(AppStil.Text("Wähle ein Spiel. Es füllt den ganzen Bildschirm; danach kommst du zurück zu dieser Liste.", AppStil.Klein, false, F("muted")));
        var karten = AppStil.Umbruch(14, 14);
        var pakete = ArkadePakete();
        Button? erster = null;
        foreach (var spiel in ArkadeListe.Spiele)
        {
            var da = ArkadeListe.PaketDa(pakete, spiel);
            var knopf = AppStil.Knopf(da ? "Spielen" : "Nicht installiert", true, p);
            knopf.Disabled = !da;
            knopf.Pressed += () => _ = SpielStartenMitHinweis(spiel, pakete);
            erster ??= da ? knopf : null;
            var karte = StartKarte(spiel.Symbol, spiel.Titel, spiel.Zeile, knopf, _arkadeKarten, spiel.Schild, ArkadeListe.KartenBild(pakete, spiel));
            karte.SetMeta(KarteKennung, spiel.Kennung);
            karten.AddChild(karte);
            GD.Print("LERNPROBE arkade spiel=" + spiel.Kennung + " paket=" + (da ? "da" : "fehlt"));
        }
        stapel.AddChild(karten);
        _arkadeHinweis = AppStil.Text("", AppStil.Klein, false, F("muted"));
        _arkadeHinweis.Visible = false;
        stapel.AddChild(_arkadeHinweis);
        (erster ?? zurueck).CallDeferred(Control.MethodName.GrabFocus, true);   // Fokus ohne Ring (Ring nur nach Tastatur)
        return flaeche;
    }

    /// <summary>Buehne des laufenden Spiels (null = kein Spiel) und ihr Rueckweg, fuer die Probe <c>--arkade-start</c>.</summary>
    private (Control Buehne, Action Rueckweg)? _arkadeLaeuft;

    /// <summary>EE-W14: die App hat gleich die Arkade gewuenscht (Optionen &gt; "Arkade"); "Zurueck" endet dann in der App.</summary>
    private bool _arkadeAusApp;

    /// <summary>EE-W14 Probe: Spiel starten wie der Knopf, nach <paramref name="sekunden"/> Bild und Rueckweg, Bild der Liste;
    /// EE-W15: mit <c>--arkade-zurueck</c> danach "Zurueck" der Liste (aus der App = zurueck in die App).</summary>
    private async Task ArkadeProbe(ArkadeSpielEintrag spiel, string? bild, double sekunden)
    {
        // A 1.69.1 (EE-W62i, Fund Teil 81): die Probe geht denselben Weg wie der Knopf "Spielen" (Ladehinweis, am Handy erst quer,
        // Messung der Startaufrufe); bis 1.69.1 rief sie SpielStarten_ direkt: keine Zeile lade_hinweis=weg (Emulator meldete
        // "Ladehinweis nach 120 s noch da"), keine Zeile startaufrufe, und Fehler 9 (Tafel vor dem Querdrehen) war so nicht pruefbar
        await SpielStartenMitHinweis(spiel, ArkadePakete());
        if (_arkadeLaeuft is not { } laeuft)
        {
            GD.Print("LERNPROBE FEHLER arkade probe: " + spiel.Kennung + " startet nicht");
            return;
        }
        _ = KnopfNennen(spiel.Kennung, laeuft.Buehne);
        await ToSignal(GetTree().CreateTimer(sekunden), SceneTreeTimer.SignalName.Timeout);
        GD.Print($"LERNPROBE arkade laeuft={spiel.Kennung} knoten={laeuft.Buehne.GetChildCount()} bilder_je_s={Engine.GetFramesPerSecond():0}");
        if (bild is not null)
        {
            GetViewport().GetTexture().GetImage().SavePng(bild + "_5_" + spiel.Kennung + ".png");
        }
        laeuft.Rueckweg();
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        GD.Print("LERNPROBE arkade zurueck liste_sichtbar=" + ArkadeSichtbar + " buehne_frei=" + !IsInstanceValid(laeuft.Buehne));
        if (bild is not null)
        {
            GetViewport().GetTexture().GetImage().SavePng(bild + "_6_zurueck.png");
        }
        // EE-W15 Antwort 4 (Beleg "Lernstand bleibt unberuehrt"): --arkade-zurueck geht danach wie der Knopf "Zurueck" der Liste
        // weiter; aus der App (Uebergabe arkade) ist das der Rueckweg in die App (Ende-Datei, Programmende), Probe arkade_lernstand.sh
        if (_args.Contains("--arkade-zurueck") && !ArkadeZurueck())
        {
            GD.Print("LERNPROBE FEHLER arkade probe: Liste nach dem Spiel nicht offen");
        }
    }

    /// <summary>Ladehinweis waehrend ein Spiel startet (null = keiner).</summary>
    private Control? _ladeHinweis;

    /// <summary>Text des Ladehinweises; {0} = Titel des Spiels.</summary>
    public const string LadeText = "{0} wird geladen …";

    /// <summary>
    /// A 1.68.4 (Weisung EE-W56d Punkt 1, Nico 30.12. 21:37 "man kriegt nicht wirklich ein Feedback, bis das Spiel gestartet ist"): sofort
    /// nach "Spielen" ein Ladehinweis ueber dem ganzen Bild (Godot-Bausteine: abgedunkelte Flaeche, Text, <see cref="ProgressBar"/> mit
    /// <c>Indeterminate</c>), erst dann das Laden (Paket pruefen, LoadResourcePack, Szene), weil das Laden den Oberflaechen-Faden belegt.
    /// Der Hinweis bleibt ueber dem Spiel, bis Godot das erste Spielbild gezeichnet hat (<c>FramePostDraw</c>). Ein zweiter Druck
    /// waehrend des Ladens tut nichts. Zeilen <c>LERNPROBE arkade lade_hinweis ...</c> mit der Zeit vom Druck bis zum ersten Spielbild.
    /// </summary>
    private async Task SpielStartenMitHinweis(ArkadeSpielEintrag spiel, string pakete)
    {
        if (_ladeHinweis is not null || _arkadeLaeuft is not null)
        {
            return;
        }
        var t = Time.GetTicksMsec();
        // A 1.69.1 (F10): Aufrufe des zuletzt gezeichneten Bildes = Arkade-Liste allein, vor dem Ladehinweis (nur lesen)
        var listeAllein = (long)RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame);
        var hinweis = LadeHinweisBauen(spiel.Titel);
        _ladeHinweis = hinweis;
        AddChild(hinweis);
        GD.Print("LERNPROBE arkade lade_hinweis=sichtbar kennung=" + spiel.Kennung);
        try
        {
            // zwei Bilder: der Hinweis ist sicher auf dem Bildschirm, bevor das Laden den Faden belegt
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            // A 1.69.1 (EE-W62i Auflage 4, F10): Aufrufe der App allein mit Ladehinweis (vor dem Spiel), zum Vergleich mit den Bildern danach
            var appAllein = (long)RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame);
            if (QuerNoetig())
            {
                // A 1.69.1 (EE-39a F9, EE-W62e): am Handy aus dem Hochformat erst quer anfordern und auf das quer gemeldete Fenster
                // warten; bis A 1.69.0 baute das Spiel im selben Bild, der Lichtleiter rechnete seine Tafel mit der Hoehe des hohen Fensters
                SkalaFuer(fremd: true);
                await QuerAbwarten(spiel.Kennung);
            }
            SpielStarten_(spiel, pakete);
            if (_arkadeLaeuft is not null)
            {
                _ = StartaufrufeMessen(spiel.Kennung, listeAllein, appAllein);
            }
            if (_arkadeLaeuft is not null && IsInstanceValid(hinweis))
            {
                MoveChild(hinweis, -1);   // ueber der Buehne des Spiels, bis dessen erstes Bild steht
                await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
                await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            }
        }
        finally
        {
            if (IsInstanceValid(hinweis))
            {
                hinweis.QueueFree();
            }
            _ladeHinweis = null;
            GD.Print($"LERNPROBE arkade lade_hinweis=weg kennung={spiel.Kennung} laeuft={(_arkadeLaeuft is not null ? "ja" : "nein")} ms={Time.GetTicksMsec() - t}");
        }
    }

    /// <summary>
    /// A 1.69.1 (ARK-158 Finger-Beleg, Laeufe 53181547457/53192957445: der Fingertipp der Emulator-Probe auf den Lichtleiter traf aus der
    /// PC-Lage umgerechnet neben den Knopf): 5 s nach dem Start nennt die Probe den ersten sichtbaren, freien Knopf des Spiels mit seiner
    /// Mitte in Bildpunkten des Fensters (<c>LERNPROBE arkade knopf kennung=... text=... mitte=x,y</c>, ohne Knopf <c>knopf=keiner</c>);
    /// die Emulator-Probe tippt genau dort wie ein Finger. Nur lesen, aendert nichts am Spiel.
    /// </summary>
    private async Task KnopfNennen(string kennung, Control buehne)
    {
        await ToSignal(GetTree().CreateTimer(5), SceneTreeTimer.SignalName.Timeout);
        if (!IsInstanceValid(buehne))
        {
            return;
        }
        BaseButton? Suchen(Node n)
        {
            foreach (var c in n.GetChildren())
            {
                if (c is BaseButton b && b.IsVisibleInTree() && !b.Disabled && b.MouseFilter != MouseFilterEnum.Ignore && b.Size.X > 1 && b.Size.Y > 1)
                {
                    return b;
                }
                if (Suchen(c) is { } tiefer)
                {
                    return tiefer;
                }
            }
            return null;
        }
        if (Suchen(buehne) is { } knopf)
        {
            var mitte = TippProbe.Bildpunkte(knopf).GetCenter();
            var (fx, fy) = LernGeraet.FensterLage();
            var text = knopf is Button { Text.Length: > 0 } t ? t.Text : knopf.GetChildCount() > 0 && knopf.GetChild(0) is Label l ? l.Text : knopf.Name.ToString();
            GD.Print($"LERNPROBE arkade knopf kennung={kennung} mitte={(int)mitte.X + fx},{(int)mitte.Y + fy} text={text.Replace(' ', '_')}");
        }
        else
        {
            GD.Print($"LERNPROBE arkade knopf kennung={kennung} knopf=keiner");
        }
    }

    /// <summary>
    /// A 1.69.1 (EE-W62i Auflage 4, F10: "55 Aufrufe beim Laden"): die ersten 240 Bilder nach dem Start eines Spiels in der App je Bild die
    /// Aufrufe des ganzen Fensters (Godot <c>TotalDrawCallsInFrame</c>) und welche Teile der App dabei sichtbar sind (Ladehinweis, Arkade-Liste,
    /// Start, Lernseite). Eine Zeile <c>LERNPROBE arkade startaufrufe</c> mit dem Hoechstwert mit und ohne Ladehinweis und der Zahl der Bilder
    /// ueber 32 (Arkade-Grenze); damit ist belegt, ob die App-Oberflaeche in die Grenze des Spiels zaehlt. Nur lesen, nichts wird langsamer.
    /// </summary>
    private async Task StartaufrufeMessen(string kennung, long listeAllein, long appAllein)
    {
        // bis 240 Bilder, hoechstens 30 s: auch ein Spiel mit wenigen Bildern je Sekunde (llvmpipe) bekommt seine Zeile
        var ende = Time.GetTicksMsec() + 30_000;
        long mitHinweis = 0, ohneHinweis = 0;
        int ueber = 0, bilder = 0, ersterUeber = -1;
        var appTeile = "";
        for (var i = 0; i < 240 && _arkadeLaeuft is not null && Time.GetTicksMsec() < ende; i++)
        {
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            var a = (long)RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame);
            var hinweis = _ladeHinweis is { } h && IsInstanceValid(h) && h.Visible;
            bilder++;
            if (hinweis)
            {
                mitHinweis = Math.Max(mitHinweis, a);
            }
            else
            {
                ohneHinweis = Math.Max(ohneHinweis, a);
            }
            if (a > 32)
            {
                ueber++;
                if (ersterUeber < 0)
                {
                    ersterUeber = i;
                    appTeile = $"hinweis={(hinweis ? 1 : 0)} liste={(_arkadeSeite is { Visible: true } ? 1 : 0)} start={(_start is { Visible: true } ? 1 : 0)} lernen={(_lernSeite is { Visible: true } ? 1 : 0)}";
                }
            }
        }
        if (_arkadeLaeuft is not null)
        {
            LernGeraet.Pruefen(this, "arkade_spiel=" + kennung, spiel: true);   // A 1.69.1 (EE-39a Plan 1): Waechter auch im Arkade-Spiel
        }
        GD.Print($"LERNPROBE arkade startaufrufe kennung={kennung} bilder={bilder} liste_allein={listeAllein} app_mit_hinweis_vor_spiel={appAllein} hoechstens_mit_hinweis={mitHinweis} hoechstens_ohne_hinweis={ohneHinweis} ueber32={ueber} erstes_ueber={ersterUeber} {appTeile}".TrimEnd());
    }

    private Control LadeHinweisBauen(string titel)
    {
        var p = _palette;
        var flaeche = new ColorRect { Color = new Color(0, 0, 0, 0.6f), MouseFilter = MouseFilterEnum.Stop };
        flaeche.SetAnchorsPreset(LayoutPreset.FullRect);
        var mitte = new CenterContainer();
        mitte.SetAnchorsPreset(LayoutPreset.FullRect);
        flaeche.AddChild(mitte);
        var karte = new PanelContainer();
        karte.AddThemeStyleboxOverride("panel", AppStil.Kasten(AppStil.F(p, "card"), AppStil.F(p, "border"), 1, 12, 20, 16));
        mitte.AddChild(karte);
        var stapel = AppStil.Stapel(12);
        karte.AddChild(stapel);
        stapel.AddChild(AppStil.Zeile(string.Format(System.Globalization.CultureInfo.InvariantCulture, LadeText, titel), AppStil.Normal, true, AppStil.F(p, "text")));
        stapel.AddChild(new ProgressBar { Indeterminate = true, ShowPercentage = false, CustomMinimumSize = new Vector2(240, 8) });
        return flaeche;
    }

    private void SpielStarten_(ArkadeSpielEintrag spiel, string pakete)
    {
        GD.Print("LERNPROBE arkade start=" + spiel.Kennung);
        var buehne = new Control { MouseFilter = MouseFilterEnum.Ignore };
        buehne.SetAnchorsPreset(LayoutPreset.FullRect);
        AddChild(buehne);
        _arkadeSeite!.Visible = false;
        // EE-W12 (Nico 15:57): nach dem Spiel zurueck zur Arkade-Liste, dort das naechste Spiel waehlen
        void Rueckweg()
        {
            if (!IsInstanceValid(buehne) || buehne.IsQueuedForDeletion())
            {
                return;   // schon zurueck (Spielende und Probe zugleich)
            }
            _arkadeLaeuft = null;
            _arkadeKennung = null;
            WurzelFuerSpiel(laeuft: false);
            buehne.QueueFree();
            // EE-W57 Punkt 1: ein Spiel, das die Maus versteckt oder gefangen hat, gibt sie auf jedem Rueckweg wieder frei
            Input.MouseMode = Input.MouseModeEnum.Visible;
            SkalaFuer(fremd: false);
            _arkadeSeite!.Visible = true;
            GD.Print("LERNPROBE arkade ende=" + spiel.Kennung + " seite=arkade");
        }
        SkalaFuer(fremd: true);   // A 1.68.2: Arkade-Spiele wie bisher mit Skala 1 (eigene Mindestgroesse)
        string? ausnahme = null;
        try
        {
            if (SpielStarten?.Invoke(spiel, pakete, buehne, Rueckweg) == true)
            {
                _arkadeLaeuft = (buehne, Rueckweg);
                _arkadeKennung = spiel.Kennung;
                WurzelFuerSpiel(laeuft: true);
                return;
            }
        }
        catch (Exception fehler)
        {
            // A 1.68.4 (EE-W54b Punkt 2): ein Fehler beim Aufbau des Spiels laesst kein halbes Spiel stehen, die Liste kommt zurueck
            ausnahme = fehler.GetType().Name + ": " + fehler.Message;
            GD.PushError("Arkade " + spiel.Kennung + " Aufbau: " + fehler);
        }
        SkalaFuer(fremd: false);
        buehne.QueueFree();
        _arkadeSeite.Visible = true;
        var text = SpielStarten is null
            ? spiel.Titel + " startet, sobald die Arkade-Grundlage in der App ist."
            : ausnahme is null && LernArkadeStart.LetzterBefund is { Status: not ArkadeStatus.Bereit } befund ? befund.Text : spiel.Titel + " konnte nicht starten.";
        _arkadeHinweis!.Text = text;
        _arkadeHinweis.Visible = true;
        var grund = ausnahme ?? LernArkadeStart.LetzterGrund ?? "ohne Grund";
        if (ausnahme is null && LernArkadeStart.LetzterBefund is { Status: ArkadeStatus.Beschaedigt })
        {
            ArkadeApk.Verwerfen(pakete, spiel.Kennung, grund);   // Android: kaputte Kopie im Datenordner beim naechsten Start neu
        }
        ArkadeDienst.LetzterStartfehler = spiel.Kennung + ": " + text + " Grund: " + grund;
        ArkadeDienst.Laufbuch.Protokoll(spiel.Kennung, "Startfehler: " + grund, DateTime.Now);
        StartFehlerZeigen(spiel, text, grund);
        GD.Print("LERNPROBE arkade start_fehlt=" + spiel.Kennung + (SpielStarten is null ? " grund=keine_grundlage" : " grund=start") + " tafel=sichtbar");
    }

    /// <summary>Gegenprobe zu <see cref="WurzelFuerSpiel"/>: die Wurzel faengt Maus und Finger auch waehrend des Spiels (Stand bis A 1.69.0).</summary>
    public const string WurzelStopGegenprobe = "--arkade-wurzel-stop";

    /// <summary>
    /// A 1.69.1 (EE-39a F2, Weisung EE-W62c, AEB-38): der Lern-Start ist ein Control mit dem Maus-Filter "Stop" und liegt ueber der
    /// Buehne. Er nahm jeden Klick und jeden Finger als seine Eingabe an, darum kamen sie nie im <c>_UnhandledInput</c> der Spiele an
    /// (Lichtleiter-Tafel, Aeterna B "Los geht's", Laternenwacht-Klickort). Waehrend ein Spiel laeuft, ist die Wurzel durchlaessig
    /// (<see cref="EingabeWeg.WurzelDurchlaessig"/>), wie im Test-Wirt (<c>arkade/wirt/Wirt.cs</c>); zurueck in der Liste wieder "Stop".
    /// </summary>
    private void WurzelFuerSpiel(bool laeuft)
    {
        var durch = EingabeWeg.WurzelDurchlaessig(laeuft, ProbeArgumente.Lesen().Contains(WurzelStopGegenprobe) || OS.GetCmdlineArgs().Contains(WurzelStopGegenprobe));
        MouseFilter = durch ? MouseFilterEnum.Ignore : MouseFilterEnum.Stop;
        GD.Print("LERNPROBE arkade wurzel=" + (durch ? "durchlaessig" : "stop") + " laeuft=" + (laeuft ? "ja" : "nein"));
    }

    /// <summary>Die Tafel des letzten gescheiterten Starts (fuer die Probe), null = keine offen.</summary>
    private AcceptDialog? _startFehlerTafel;

    /// <summary>
    /// A 1.68.4 (EE-W54b Punkt 2, Nico 30.12. 20:06 "kurz geflackert, das war's"): ein Startfehler bleibt nie still. Statt nur einer
    /// kleinen Zeile unter der Liste erscheint mitten auf dem Bildschirm Godots eigene Hinweistafel (<see cref="AcceptDialog"/>) mit dem
    /// Grund in Klartext und "OK"; Grund, Kennung und Pfad gehen zusaetzlich ins Fehlerprotokoll der App (fehler.log im Datenordner).
    /// </summary>
    private void StartFehlerZeigen(ArkadeSpielEintrag spiel, string text, string grund)
    {
        Lernplattform.Core.Diagnose.Fehlerprotokoll.Schreiben("Arkade: " + spiel.Kennung + " startet nicht: " + grund);
        GD.PrintErr("ARKADE STARTFEHLER " + spiel.Kennung + ": " + grund);
        _startFehlerTafel?.QueueFree();
        var tafel = new AcceptDialog
        {
            Title = spiel.Titel,
            DialogText = text + "\n\nGrund: " + grund + "\n\nDer Grund steht auch im Fehlerprotokoll der App.",
            OkButtonText = "OK",
            Exclusive = true,
            Unresizable = true,
        };
        tafel.GetLabel().AutowrapMode = TextServer.AutowrapMode.WordSmart;
        tafel.GetLabel().CustomMinimumSize = new Vector2(Mathf.Min(520, GetViewportRect().Size.X - 48), 0);
        tafel.Confirmed += () => GD.Print("LERNPROBE arkade tafel=ok");
        AddChild(tafel);
        tafel.PopupCentered();
        // EE-W56a 4 / EE-W56b 4: die Tafel steht oben (unter der Kopfzeile), nicht nur irgendwo; am Handy hoch frei von der Kamera
        tafel.Position = new Vector2I(tafel.Position.X, Mathf.Max(48, (int)(GetViewportRect().Size.Y * 0.08f)));
        _startFehlerTafel = tafel;
        GD.Print("LERNPROBE arkade tafel kennung=" + spiel.Kennung + " grund=" + grund);
    }
}
