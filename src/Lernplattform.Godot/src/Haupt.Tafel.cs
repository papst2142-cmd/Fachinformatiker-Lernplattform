using System.Globalization;
using Godot;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel;

/// <summary>
/// Weisung GP-38 (Nico Bild-OK 08.12.2026 18:04 MEZ, Mess-Tafel wie GP-16 Ordner 3): waehrend der Grafikweg-Messung beim ersten
/// Start laeuft die Stadt sichtbar weiter, unten steht eine Tafel mit Titel, Schritt (1 von 2 OpenGL, 2 von 2 Vulkan),
/// Ladebalken mit Prozent und Hinweis. Alle Masse folgen der Hoehe des Bildes (Entwurf: 1080 Bildpunkte hoch = Tafel 1026 breit,
/// Titel 32, Schritt 28, Hinweis 23), so sieht sie am PC, am Lenovo und am Handy gleich aus. Je Bild nur Zahlen (kein Text,
/// ausser wenn sich die Prozentzahl aendert).
/// </summary>
public partial class Haupt
{
    public const string TafelTitel = "Grafik wird für dieses Gerät eingerichtet (einmalig)";
    public const string TafelHinweis = "Danach startet das Spiel kurz neu und nimmt den schnelleren Weg. Dauer etwa eine halbe Minute.";

    private CanvasLayer? _tafelEbene;
    private PanelContainer _tafel = null!;
    private Label _tafelSchritt = null!;
    private Ring _tafelRing = null!;
    private Label _tafelTitelText = null!, _tafelHinweisText = null!;
    private float _tafelHoehe = -1;
    private readonly System.Diagnostics.Stopwatch _tafelUhr = System.Diagnostics.Stopwatch.StartNew();

    /// <summary>Schrittzeile der Tafel, z. B. "Schritt 1 von 2: OpenGL wird gemessen …".</summary>
    public static string TafelSchrittText(string weg) =>
        (weg == GrafikwegStand.Vulkan ? "Schritt 2 von 2: " : "Schritt 1 von 2: ") + GrafikwegStand.Name(weg) + " wird gemessen …";

    private void TafelBauen()
    {
        _tafelEbene = new CanvasLayer { Layer = 5, Visible = false };
        AddChild(_tafelEbene);
        _tafel = new PanelContainer();
        _tafelEbene.AddChild(_tafel);
        // GP-41: links der farbig fuellende Ring der App mit Prozent in der Mitte, rechts Titel, Schritt und Hinweis
        var reihe = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Begin };
        _tafel.AddChild(reihe);
        _tafelRing = new Ring { SizeFlagsVertical = Control.SizeFlags.ShrinkCenter, Prozent = 0 };
        RingFarben(_tafelRing);
        reihe.AddChild(_tafelRing);
        var spalte = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };
        reihe.AddChild(spalte);
        _tafelTitelText = TafelLabel(spalte, TafelTitel, new Color(0.96f, 0.95f, 0.99f));
        _tafelTitelText.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _tafelSchritt = TafelLabel(spalte, "", new Color(0.86f, 0.84f, 0.92f));
        _tafelHinweisText = TafelLabel(spalte, TafelHinweis, new Color(0.80f, 0.78f, 0.87f));
        _tafelHinweisText.AutowrapMode = TextServer.AutowrapMode.WordSmart;
    }

    /// <summary>GP-44 Frage 1 = b: Farben der Farbwelt der App aus der Uebergabe; ohne Angabe bleibt die Standard-Farbwelt.</summary>
    private void RingFarben(Ring r)
    {
        if (_uebergabe is { RingA.Length: > 0, RingB.Length: > 0, RingGrund.Length: > 0 } u)
        {
            r.FarbeA = Color.FromHtml(u.RingA);
            r.FarbeB = Color.FromHtml(u.RingB);
            r.Grund = Color.FromHtml(u.RingGrund);
        }
    }

    private static Label TafelLabel(VBoxContainer spalte, string text, Color farbe)
    {
        var l = new Label { Text = text };
        l.AddThemeColorOverride("font_color", farbe);
        spalte.AddChild(l);
        return l;
    }

    /// <summary>Groessen nach der Hoehe des Bildes (nur wenn sie sich aendert).</summary>
    private void TafelMasse()
    {
        var groesse = GetViewport().GetVisibleRect().Size;
        if (Math.Abs(groesse.Y - _tafelHoehe) < 0.5f)
        {
            return;
        }
        _tafelHoehe = groesse.Y;
        var s = groesse.Y / 1080f;
        int P(float v) => Math.Max(1, (int)MathF.Round(v * s));
        var breite = Math.Min(1120f * s, groesse.X - (2 * P(32)));   // GP-41: Platz fuer den Ring links (vorher 1026)
        _tafel.AddThemeStyleboxOverride("panel", new StyleBoxFlat
        {
            BgColor = new Color(0.07f, 0.04f, 0.14f, 0.88f),
            CornerRadiusTopLeft = P(14), CornerRadiusTopRight = P(14), CornerRadiusBottomLeft = P(14), CornerRadiusBottomRight = P(14),
            ContentMarginLeft = P(32), ContentMarginRight = P(32), ContentMarginTop = P(26), ContentMarginBottom = P(26),
        });
        var reihe = _tafel.GetChild<HBoxContainer>(0);
        reihe.AddThemeConstantOverride("separation", P(30));
        reihe.GetChild<VBoxContainer>(1).AddThemeConstantOverride("separation", P(12));
        _tafelRing.CustomMinimumSize = new Vector2(P(150), P(150));
        _tafelTitelText.AddThemeFontSizeOverride("font_size", P(32));
        _tafelSchritt.AddThemeFontSizeOverride("font_size", P(28));
        _tafelHinweisText.AddThemeFontSizeOverride("font_size", P(23));
        _tafelHinweisText.CustomMinimumSize = new Vector2(breite - (2 * P(32)) - P(150) - P(30), 0);
        _tafelTitelText.CustomMinimumSize = _tafelHinweisText.CustomMinimumSize;
        // unten mittig, waechst nach oben (Hoehe aus dem Inhalt)
        _tafel.AnchorLeft = 0.5f;
        _tafel.AnchorRight = 0.5f;
        _tafel.AnchorTop = 1f;
        _tafel.AnchorBottom = 1f;
        _tafel.GrowHorizontal = Control.GrowDirection.Both;
        _tafel.GrowVertical = Control.GrowDirection.Begin;
        _tafel.CustomMinimumSize = new Vector2(breite, 0);
        _tafel.OffsetLeft = -breite / 2f;
        _tafel.OffsetRight = breite / 2f;
        _tafel.OffsetBottom = -P(32);
        _tafel.OffsetTop = -P(32);
    }

    /// <summary>
    /// Prozent der Messung dieses Wegs: Stadt rechnen bis 45 % (nach Zeit, erwartet 30 s), danach Vorwaermen bis 70 %,
    /// Einschwingen bis 75 %, Messen bis 100 % (nach Zeit, 5 s). Fuer Fotos fest mit <c>--tafel-prozent</c>.
    /// </summary>
    private double TafelProzent(double jetzt)
    {
        if (_d is null)
        {
            return 45.0 * LadeAnteil();
        }
        if (_vorwaermen >= 0 || _messPhase == 0)
        {
            return 50 + (20.0 * (_vorwaermBilder - Math.Max(0, _vorwaermen)) / _vorwaermBilder);
        }
        return _messPhase switch
        {
            1 => 70 + (5 * Math.Clamp((jetzt - _messAb) / MessEinschwingenMs, 0, 1)),
            2 => 75 + (25 * Math.Clamp((jetzt - _messAb) / MessDauerMs, 0, 1)),
            _ => 100,
        };
    }

    private CanvasLayer? _startbild;

    /// <summary>Ebene des Startbilds: ueber allen anderen (A 1.58.4; vorher 4, darunter lagen Tafel 6, Hinweise 7, Dialoge 8).</summary>
    public const int StartbildEbene = 20;

    /// <summary>
    /// GP-38 Startbild: Godot zeigt beim Start res://bilder/startbild.png auf dem Hintergrund der Farbwelt (project.godot,
    /// boot_splash). Damit danach kein schwarzes Bild kommt, solange die Stadt gerechnet wird, bleibt dasselbe Bild als Ebene
    /// stehen, bis die Stadt da ist (auch zwischen den beiden Mess-Schritten). Nicht in Fotos der Stadt.
    /// </summary>
    private void StartbildSchritt()
    {
        var fotoStartbild = Arg("--startbild-prozent");   // nur Bau-Bilder: Startbild fest ueber der Stadt
        // GP-53 (Nico F2 = b): waehrend einer Messung bleibt das Startbild mit Ring und Zahl vorn, auch wenn die Stadt
        // schon da ist (die Messung zeichnet die Stadt dahinter); die Stadt erscheint erst bei 100 %
        // A 1.58.4 (P12-863 Punkt 2, Nico: "zuerst komplett fertig laden, bis zu dem Menue, wo ich meinen Spielstand auswaehle,
        // und dann erst das Spiel anzeigen"): nicht schon, wenn die Stadt da ist, sondern erst wenn auch der Spielstand offen
        // und sein Menue gezeichnet ist (LadeFolge); bis dahin laeuft der Ring nach der erwarteten Ladezeit weiter
        if (!fotoStartbild && (LadenFertig() || Arg("--foto")))
        {
            if (_startbild is not null && (Arg("--foto") || StartbildAuslauf()))
            {
                _startbild.QueueFree();
                _startbild = null;
            }
            return;
        }
        // A 1.68.0 (EE-W43, Lauf 52392300456): Gegenprobe --startbild-spaet: das Startbild fehlt im ersten Bild (Weg bis A 1.68.0, wenn
        // die Stadt nach dem Logik-Schritt eines Bilds dazukam)
        if (_startbildSchritte++ == 0 && StartbildSpaet)
        {
            return;
        }
        StartbildAnlegen();
        // langsam drehen: eine Umdrehung in 4 s (Fotos: fest nach --startbild-drehung Grad)
        _startbildRing!.Drehung = fotoStartbild ? Mathf.DegToRad((float)FotoZahl("--startbild-drehung"))
            : (float)(_tafelUhr.Elapsed.TotalSeconds % 4.0 / 4.0 * Mathf.Tau);
        // Prozent: waehrend einer Messung nach ihrem Fortschritt (Stadt rechnen, vorwaermen, messen), sonst nach der
        // erwarteten Ladezeit dieses Geraets (GP-51: Option c); immer ruhig (hoechstens 7 Punkte je Sekunde, nie zurueck)
        var fest = fotoStartbild ? FotoZahl("--startbild-prozent") : (double?)null;
        var prozent = (int)Math.Floor(fest ?? Ruhig(Gesamt(MessungLaeuft
            ? TafelProzent(_uhr.Elapsed.TotalMilliseconds)
            : 100.0 * LadeAnteil())));
        StartbildProzent(prozent);
    }

    private int _startbildSchritte;

    /// <summary>Gegenprobe der Emulator-Probe (nur Probe, am Handy im Start-Zusatz ee_args): Startbild erst ab dem zweiten Bild.</summary>
    private static bool StartbildSpaet => ProbeArg("--startbild-spaet");

    /// <summary>
    /// A 1.68.0 (EE-W43, Ursache des roten Bilds ladefolge_001 in Lauf 52392300456): das Startbild schon in <see cref="_Ready"/>
    /// anlegen, nicht erst im ersten Logik-Schritt. Kommt die Stadt aus dem Lern-Start (StadtImProzess) erst nach dem Logik-Schritt
    /// eines Bilds dazu (z. B. ueber CallDeferred), zeichnete Godot dieses Bild noch ohne Startbild (Lern-Start verborgen, Stadt noch
    /// leer, auf dem Emulator ~150 ms). Beleg je Stadt: Zeile <c>LADEFOLGE erstes_bild startbild=ja</c> (<see cref="ErstesBildMelden"/>).
    /// </summary>
    private void StartbildVorab()
    {
        if (!Arg("--foto") && !StartbildSpaet)
        {
            StartbildAnlegen();
        }
        RenderingServer.FramePreDraw += ErstesBildMelden;
    }

    private bool _erstesBildGemeldet;

    /// <summary>Einmal je Stadt, direkt vor dem ersten Zeichnen nach <see cref="_Ready"/>: ist das Startbild schon da? Nur Protokoll.</summary>
    private void ErstesBildMelden()
    {
        RenderingServer.FramePreDraw -= ErstesBildMelden;
        if (_erstesBildGemeldet || !IsInstanceValid(this))
        {
            return;
        }
        _erstesBildGemeldet = true;
        GD.Print($"LADEFOLGE erstes_bild startbild={(_startbild is { Visible: true } ? "ja" : "nein")} uhr={DateTime.UtcNow:HH:mm:ss.fff} runde={StadtImProzess.Runden}"
            + (StartbildSpaet ? " gegenprobe=ja" : ""));
    }

    /// <summary>Startbild-Ebene anlegen (falls noch nicht da) und an die Groesse des Bilds anpassen.</summary>
    private void StartbildAnlegen()
    {
        if (_startbild is null)
        {
            // A 1.58.4 (P12-863 Punkt 2): ueber allen Ebenen (Tafel 6, Hinweise 7, Dialoge 8), bis alles geladen ist; das Menue
            // wird darunter gezeichnet und erscheint erst, wenn das Startbild ausblendet
            _startbild = new CanvasLayer { Layer = StartbildEbene };
            AddChild(_startbild);
            var grund = new ColorRect { Color = (Color)ProjectSettings.GetSetting("application/boot_splash/bg_color") };
            grund.SetAnchorsPreset(Control.LayoutPreset.FullRect);
            _startbild.AddChild(grund);
            _startbildBild = new TextureRect
            {
                Texture = GD.Load<Texture2D>("res://bilder/startbild.png"),
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                TextureFilter = CanvasItem.TextureFilterEnum.Linear,
            };
            _startbild.AddChild(_startbildBild);
            // GP-42: derselbe fuellende Ring wie die Tafel, genau ueber dem leeren Ring des Startbilds
            // GP-45 (Nico 21:54): der Ring des App-Symbols IST die Ladeanzeige, er fuellt sich und dreht sich langsam
            _startbildRing = new Ring { Prozent = 0, MitZahl = false, DickeAnteil = StartbildRingDicke };
            RingFarben(_startbildRing);
            _startbildRing.Grund = Color.FromHtml("#35205C");   // leere Spur wie im festen Startbild (bilder/startbild.png)
            _startbild.AddChild(_startbildRing);
            _startbildZahl = new Label { HorizontalAlignment = HorizontalAlignment.Center, Visible = StartbildMitZahl || Arg("--startbild-zahl") };
            _startbildZahl.AddThemeColorOverride("font_color", Ring.Schrift);
            _startbild.AddChild(_startbildZahl);
            _startbildHoehe = -1;
        }
        // wie im Entwurf mit der Hoehe des Bildes wachsen (Entwurf 1280x800: Bild in eigener Groesse)
        var groesse = GetViewport().GetVisibleRect().Size;
        if (Math.Abs(groesse.Y - _startbildHoehe) >= 0.5f)
        {
            _startbildHoehe = groesse.Y;
            var t = _startbildBild!.Texture.GetSize() * (groesse.Y / 800f);
            _startbildBild.Size = t;
            _startbildBild.Position = (groesse - t) / 2f;
            var k = groesse.Y / 800f;
            _startbildRing!.Size = new Vector2(StartbildRingD, StartbildRingD) * k;
            _startbildRing.Position = _startbildBild.Position + ((StartbildRingMitte - new Vector2(StartbildRingD / 2f, StartbildRingD / 2f)) * k);
            _startbildZahl!.AddThemeFontSizeOverride("font_size", Math.Max(8, (int)MathF.Round(22 * k)));
            _startbildZahl.Size = new Vector2(t.X, 30 * k);
            _startbildZahl.Position = _startbildBild.Position + new Vector2(0, 236 * k);
        }
    }

    /// <summary>Nur drehen (alter Prozess wartet auf die Uebernahme).</summary>
    private void StartbildDrehen()
    {
        if (_startbildRing is not null)
        {
            _startbildRing.Drehung = (float)(_tafelUhr.Elapsed.TotalSeconds % 4.0 / 4.0 * Mathf.Tau);
        }
    }

    private void StartbildProzent(int prozent)
    {
        if (prozent != _startbildRing!.Prozent)
        {
            _startbildRing.Prozent = prozent;
            _startbildZahl!.Text = prozent + " %";
        }
    }

    /// <summary>GP-50 Fund 6: so lange fuellt der Ring des Startbilds nach dem Laden bis 100 %, dann blendet es aus.</summary>
    public const double StartbildBlendeMs = 300;

    /// <summary>
    /// GP-51 Punkt 1 (Nico: "Ladesequenz noch ein bisschen ruhiger"): der Ring laeuft nach dem Laden hoechstens so schnell aus
    /// (Prozentpunkte der Gesamtzahl je Sekunde), dass er im 1-s-Raster nie mehr als 10 Punkte springt.
    /// </summary>
    public const double AuslaufProSekunde = 7;

    /// <summary>GP-51 Punkt 1 (Option c): erwartete Ladezeit je Geraet aus dem letzten Start (Datei im Austausch-Ordner).</summary>
    public const string LadezeitDatei = "ladezeit.txt";

    /// <summary>Erster Start ohne Schaetzung: eher zu lang (PC rund 10 s, Lenovo laenger), damit der Ring nie lange steht.</summary>
    public const double LadezeitVorgabeMs = 30_000;

    private double? _ladezeitMs;

    /// <summary>
    /// Anteil 0..0,99 waehrend die Stadt gerechnet wird: gleichmaessig bis 90 % bei der erwarteten Ladezeit, danach naehert er
    /// sich langsam 99 % (steht also nie still und springt nie). Erwartung = letzte gemessene Ladezeit dieses Geraets.
    /// </summary>
    private double LadeAnteil()
    {
        _ladezeitMs ??= LadezeitLesen();
        var t = _tafelUhr.Elapsed.TotalMilliseconds;
        var erwartet = _ladezeitMs.Value;
        return t <= erwartet ? 0.9 * t / erwartet : 0.9 + (0.09 * (1 - Math.Exp(-(t - erwartet) / erwartet)));
    }

    private double LadezeitLesen()
    {
        try
        {
            if (AustauschOrdner() is { } o && Austausch.Lesen(Path.Combine(o, LadezeitDatei)) is { } t
                && double.TryParse(t.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var ms) && ms is > 500 and < 600_000)
            {
                return ms;
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
        }
        return LadezeitVorgabeMs;
    }

    /// <summary>Nach dem Aufbau: Ladezeit dieses Starts (ms ab Programmstart) fuer die naechste Schaetzung merken.</summary>
    private void LadezeitMerken()
    {
        try
        {
            if (AustauschOrdner() is { } o)
            {
                Austausch.Schreiben(Path.Combine(o, LadezeitDatei), _tafelUhr.Elapsed.TotalMilliseconds.ToString("0", CultureInfo.InvariantCulture));
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            GD.PrintErr("LADEZEIT " + e.Message);
        }
    }

    private double _ruhig = -1, _ruhigZeit;

    /// <summary>
    /// GP-51 Punkt 1: angezeigte Gesamtzahl. Sie folgt dem Ziel hoechstens <see cref="AuslaufProSekunde"/> Punkte je Sekunde,
    /// geht nie zurueck und beginnt in jedem Prozess bei der Zahl, mit der der Abschnitt beginnt (nach einem Neustart also
    /// dort, wo der vorige Prozess aufgehoert hat).
    /// </summary>
    private double Ruhig(double ziel)
    {
        var t = _tafelUhr.Elapsed.TotalSeconds;
        if (_ruhig < 0)
        {
            _ruhig = _balken.Basis;
            _ruhigZeit = t;
        }
        // nach einem langen Bild (Aufbau der Stadt) nicht nachholen: sonst springt die Zahl genau dann
        var dt = Math.Clamp(t - _ruhigZeit, 0, 0.25);
        _ruhigZeit = t;
        if (ziel > _ruhig)
        {
            _ruhig = Math.Min(ziel, _ruhig + (AuslaufProSekunde * dt));
        }
        return _ruhig;
    }
    private double _startbildEndeAb = -1;

    /// <summary>
    /// GP-50 Fund 6 (Nico: "der Balken laeuft sichtbar bis 100 %, bevor das naechste Bild erscheint"): ist die Stadt da, fuellt
    /// sich der Ring des Startbilds ruhig bis zum Ende seines Abschnitts (100 %) und das Startbild blendet aus, statt bei
    /// etwa 90 % zu verschwinden (GP-53: auch nach einer Messung ohne Neustart erst hier, die Stadt erscheint bei 100 %).
    /// true = fertig, Startbild entfernen.
    /// </summary>
    private bool StartbildAuslauf()
    {
        var t = _tafelUhr.Elapsed.TotalMilliseconds;
        if (_startbildEndeAb < 0)
        {
            _startbildEndeAb = t;
            _startbildFertigAb = -1;
        }
        const double ziel = 100;
        var jetzt = Ruhig(ziel);
        if (_startbildRing is not null && _startbildFertigAb < 0)
        {
            StartbildProzent((int)Math.Floor(jetzt));
        }
        if (_startbildFertigAb < 0 && jetzt >= ziel)
        {
            _startbildFertigAb = t;
        }
        var alpha = _startbildFertigAb < 0 ? 1f : (float)(1 - Math.Clamp((t - _startbildFertigAb) / StartbildBlendeMs, 0, 1));
        foreach (var kind in _startbild!.GetChildren())
        {
            if (kind is CanvasItem c)
            {
                c.Modulate = new Color(1, 1, 1, alpha);
            }
        }
        return alpha <= 0;
    }

    private double _startbildFertigAb = -1;

    /// <summary>true, solange das Startbild steht oder ausblendet (die Tafel der Bau-Bilder nie zugleich: kein Mischbild).</summary>
    private bool StartbildVorn => _startbild is not null;

    /// <summary>Eine Grafikweg-Messung laeuft in diesem Prozess (auch waehrend die Stadt dafuer gerechnet wird).</summary>
    private bool MessungLaeuft => _grafikweg is { MessBeginn: true };

    /// <summary>
    /// GP-50 Fund 6: eine Prozentzahl ueber alle Starts der ersten Einrichtung, sie springt nie zurueck. Abschnitte:
    /// OpenGL messen 0-40, Vulkan messen 40-80, danach das Spiel laden 80-100; ohne Messung 0-100.
    /// </summary>
    private (double Basis, double Breite) _balken = (0, 100);

    public const double AbschnittOpenGl = 0, AbschnittVulkan = 40, AbschnittLaden = 80, AbschnittBreiteMessung = 40;
    /// <summary>Datei im Austausch-Ordner: der naechste Start zeigt den Ladebalken ab dieser Zahl (gilt 2 Minuten).</summary>
    public const string LadebalkenDatei = "ladebalken.txt";

    private double Gesamt(double lokal) => _balken.Basis + (_balken.Breite * Math.Clamp(lokal, 0, 100) / 100.0);

    /// <summary>
    /// Abschnitt nach dem Plan dieses Starts (siehe <see cref="_balken"/>). Eine Datei statt eines Startarguments, weil
    /// Android beim Neustart (ProcessPhoenix) keine eigenen Argumente weitergibt; sie gilt nur einmal und nur 2 Minuten.
    /// </summary>
    private void AbschnittSetzen(string ordner, GrafikwegPlan plan)
    {
        double? ab = null;
        var datei = Path.Combine(ordner, LadebalkenDatei);
        try
        {
            if (File.Exists(datei))
            {
                if (DateTime.UtcNow - File.GetLastWriteTimeUtc(datei) < TimeSpan.FromMinutes(2)
                    && double.TryParse(File.ReadAllText(datei).Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var v))
                {
                    ab = v;
                    _balkenAusDatei = v;
                }
                File.Delete(datei);
            }
        }
        catch (IOException)
        {
            // ohne Datei zaehlt der Balken dieses Starts von 0
        }
        catch (UnauthorizedAccessException)
        {
        }
        _balken = plan.Tun switch
        {
            GrafikwegTun.Messen => (plan.Weg == GrafikwegStand.Vulkan ? AbschnittVulkan : AbschnittOpenGl, AbschnittBreiteMessung),
            GrafikwegTun.Spielen when ab is > 0 and < 100 => (ab.Value, 100 - ab.Value),
            GrafikwegTun.Neustart => _balken,   // die Anzeige dieses Prozesses bleibt bis zum Ende stehen
            _ => (0, 100),
        };
    }

    private double? _balkenAusDatei;

    /// <summary>
    /// Vor jedem Neustart der Einrichtung: ab welcher Zahl der naechste Start weiterzaehlt. Nach OpenGL 40 (Vulkan wird
    /// gemessen), nach der Wahl des Siegers 80 (Spiel laden); ein Neustart dazwischen (z. B. Vulkan fehlt und Godot faellt auf
    /// OpenGL zurueck) gibt die Zahl dieses Starts weiter.
    /// </summary>
    private void AbschnittWeitergeben(string ordner, GrafikwegPlan plan)
    {
        double? ab = plan.Grund.StartsWith("Sieger", StringComparison.Ordinal) ? AbschnittLaden
            : plan.Grund == "naechster Weg" ? AbschnittVulkan
            : _balkenAusDatei;
        if (ab is { } wert)
        {
            Austausch.Schreiben(Path.Combine(ordner, LadebalkenDatei), wert.ToString(CultureInfo.InvariantCulture));
        }
    }

    /// <summary>Lage des Rings im Startbild (bilder/startbild.png, 560x330): Mitte und Durchmesser.</summary>
    private static readonly Vector2 StartbildRingMitte = new(279.8f, 128.8f);
    private const float StartbildRingD = 130.3f;
    /// <summary>Dicke des Symbol-Rings: 50 von 337 Bildpunkten im App-Symbol (Assets/icon.png).</summary>
    private const float StartbildRingDicke = 0.148f;
    /// <summary>GP-45/46: Prozentzahl unter dem Symbol (Nico 22:06 MEZ: mit Zahl).</summary>
    private const bool StartbildMitZahl = true;   // GP-46: Nico Frage 1 = b
    private Label? _startbildZahl;
    private Ring? _startbildRing;

    private double FotoZahl(string schalter)
    {
        var a = AlleArgs();
        var j = Array.IndexOf(a, schalter);
        return j >= 0 && j + 1 < a.Length ? double.Parse(a[j + 1], CultureInfo.InvariantCulture) : 0;
    }

    private TextureRect? _startbildBild;
    private float _startbildHoehe = -1;

    private int _tafelZuletzt = -1;
    private string _tafelWeg = "";

    /// <summary>
    /// Je Bild: Mess-Tafel ueber der Stadt. GP-53 (Nico F2 = b): im Ablauf entfaellt sie, das Startbild zeigt den Fortschritt
    /// der Messung; sie bleibt nur fuer die Bau-Bilder (<c>--tafel</c>).
    /// </summary>
    private void TafelSchritt()
    {
        if (FotoTafelWeg() is not { } weg)
        {
            return;
        }
        if (_tafelEbene is null)
        {
            TafelBauen();
        }
        _tafelEbene!.Visible = !StartbildVorn;
        TafelMasse();
        if (!ReferenceEquals(weg, _tafelWeg) && weg != _tafelWeg)
        {
            _tafelWeg = weg;
            _tafelSchritt.Text = TafelSchrittText(weg);
        }
        var prozent = (int)Math.Floor(_fotoTafelProzent ?? 0);
        if (prozent != _tafelZuletzt)
        {
            _tafelZuletzt = prozent;
            _tafelRing.Prozent = prozent;
        }
    }

    private bool _fotoTafelGelesen;
    private string? _fotoTafelWeg;
    private double? _fotoTafelProzent;

    /// <summary>Nur fuer die Bau-Bilder: <c>--tafel opengl|vulkan --tafel-prozent n</c> zeigt die Tafel fest an.</summary>
    private string? FotoTafelWeg()
    {
        if (!_fotoTafelGelesen)
        {
            _fotoTafelGelesen = true;
            var a = AlleArgs();
            var i = Array.IndexOf(a, "--tafel");
            if (i >= 0 && i + 1 < a.Length)
            {
                _fotoTafelWeg = a[i + 1] == GrafikwegStand.Vulkan ? GrafikwegStand.Vulkan : GrafikwegStand.OpenGl;
                var j = Array.IndexOf(a, "--tafel-prozent");
                _fotoTafelProzent = j >= 0 && j + 1 < a.Length ? double.Parse(a[j + 1], CultureInfo.InvariantCulture) : 35;
            }
        }
        return _fotoTafelWeg;
    }
}
