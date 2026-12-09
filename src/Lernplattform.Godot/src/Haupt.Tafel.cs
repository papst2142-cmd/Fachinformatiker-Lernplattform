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
            return Math.Min(45.0, _tafelUhr.Elapsed.TotalSeconds / 30.0 * 45.0);
        }
        if (_vorwaermen >= 0 || _messPhase == 0)
        {
            return 50 + (20.0 * (VorwaermBilder - Math.Max(0, _vorwaermen)) / VorwaermBilder);
        }
        return _messPhase switch
        {
            1 => 70 + (5 * Math.Clamp((jetzt - _messAb) / MessEinschwingenMs, 0, 1)),
            2 => 75 + (25 * Math.Clamp((jetzt - _messAb) / MessDauerMs, 0, 1)),
            _ => 100,
        };
    }

    private CanvasLayer? _startbild;

    /// <summary>
    /// GP-38 Startbild: Godot zeigt beim Start res://bilder/startbild.png auf dem Hintergrund der Farbwelt (project.godot,
    /// boot_splash). Damit danach kein schwarzes Bild kommt, solange die Stadt gerechnet wird, bleibt dasselbe Bild als Ebene
    /// stehen, bis die Stadt da ist (auch zwischen den beiden Mess-Schritten). Nicht in Fotos der Stadt.
    /// </summary>
    private void StartbildSchritt()
    {
        var fotoStartbild = Arg("--startbild-prozent");   // nur Bau-Bilder: Startbild fest ueber der Stadt
        if (!fotoStartbild && (_d is not null || Arg("--foto")))
        {
            if (_startbild is not null)
            {
                _startbild.QueueFree();
                _startbild = null;
            }
            return;
        }
        if (_startbild is null)
        {
            _startbild = new CanvasLayer { Layer = 4 };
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
        // langsam drehen: eine Umdrehung in 4 s (Fotos: fest nach --startbild-drehung Grad)
        _startbildRing!.Drehung = fotoStartbild ? Mathf.DegToRad((float)FotoZahl("--startbild-drehung"))
            : (float)(_tafelUhr.Elapsed.TotalSeconds % 4.0 / 4.0 * Mathf.Tau);
        // Prozent: waehrend einer Messung dieselbe Zahl wie die Tafel (die Tafel kommt erst, wenn die Stadt da ist), sonst
        // nach Zeit bis 95 % (Stadt rechnen, erwartet 30 s)
        var fest = fotoStartbild ? FotoZahl("--startbild-prozent") : (double?)null;
        var prozent = (int)Math.Floor(fest ?? (_grafikweg is { MessBeginn: true }
            ? TafelProzent(_uhr.Elapsed.TotalMilliseconds)
            : Math.Min(95.0, _tafelUhr.Elapsed.TotalSeconds / 30.0 * 95.0)));
        if (prozent != _startbildRing!.Prozent)
        {
            _startbildRing.Prozent = prozent;
            _startbildZahl!.Text = prozent + " %";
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

    /// <summary>Je Bild: Tafel zeigen, solange eine Messung laeuft (auch waehrend die Stadt gerechnet wird).</summary>
    private void TafelSchritt()
    {
        var fotoWeg = FotoTafelWeg();
        var weg = fotoWeg ?? (_grafikweg is { MessBeginn: true } g ? g.Laeuft : null);
        if (_tafelEbene is null)
        {
            if (weg is null)
            {
                return;
            }
            TafelBauen();
        }
        // GP-42/46: solange das Startbild steht (Stadt wird gerechnet), zeigt sein Ring den Fortschritt; nie zwei Ringe
        _tafelEbene!.Visible = weg is not null && _startbild is null;
        if (weg is null)
        {
            return;
        }
        TafelMasse();
        if (!ReferenceEquals(weg, _tafelWeg) && weg != _tafelWeg)
        {
            _tafelWeg = weg;
            _tafelSchritt.Text = TafelSchrittText(weg);
        }
        var prozent = (int)Math.Floor(_fotoTafelProzent ?? TafelProzent(_uhr.Elapsed.TotalMilliseconds));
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
