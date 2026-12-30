using System.Globalization;
using Godot;
using Lernplattform.Core.Design;
using Lernplattform.Core.Fortschritt;
using Lernplattform.Core.Texte;

namespace Lernplattform.GodotLernen.Seiten;

/// <summary>
/// U2 (EE-W31): Kacheln nebeneinander wie Spaltenraster der App (Views/Tabelle.cs): so viele gleich breite Spalten, wie bei
/// <c>mindestens</c> x Schriftfaktor passen, Zeilen so hoch wie die hoechste Kachel. Godot-Container (Sortieren der Kinder).
/// </summary>
internal sealed partial class SpaltenRaster(float mindestens, float abstand = 12) : Container
{
    public SpaltenRaster() : this(200)
    {
    }

    private List<Control> Kinder => [.. GetChildren().OfType<Control>().Where(k => k.Visible)];

    /// <summary>A 1.68.3 (EE-W50a Fund 4b, Waechter): Spalten bei der jetzigen Breite (Zeile "SEITENPROBE raster").</summary>
    public int SpaltenJetzt => Spalten(Size.X, Kinder.Count);

    private int Spalten(float breite, int anzahl) =>
        Math.Clamp((int)((breite + abstand) / (mindestens * (float)AppStil.Faktor + abstand)), 1, Math.Max(1, anzahl));

    private (int Spalten, float Breite, List<float> Hoehen) Rechnen()
    {
        var kinder = Kinder;
        var spalten = Spalten(Size.X, kinder.Count);
        var breite = (Size.X - abstand * (spalten - 1)) / spalten;
        var hoehen = new List<float>();
        for (var start = 0; start < kinder.Count; start += spalten)
        {
            hoehen.Add(kinder.Skip(start).Take(spalten).Max(k => Hoehe(k, breite)));
        }
        return (spalten, breite, hoehen);
    }

    /// <summary>Hoehe eines Kinds bei dieser Breite (umbrechende Texte melden ihre Hoehe erst nach dem Setzen der Breite).</summary>
    private static float Hoehe(Control k, float breite)
    {
        if (!Mathf.IsEqualApprox(k.Size.X, breite))
        {
            k.Size = new Vector2(breite, k.Size.Y);
        }
        return k.GetCombinedMinimumSize().Y;
    }

    public override Vector2 _GetMinimumSize()
    {
        if (Size.X <= 0)
        {
            return Vector2.Zero;
        }
        var (_, _, hoehen) = Rechnen();
        return new Vector2(0, hoehen.Sum() + abstand * Math.Max(0, hoehen.Count - 1));
    }

    public override void _Notification(int what)
    {
        if (what == NotificationSortChildren)
        {
            var kinder = Kinder;
            var (spalten, breite, hoehen) = Rechnen();
            float y = 0;
            for (var i = 0; i < kinder.Count; i++)
            {
                var zeile = i / spalten;
                FitChildInRect(kinder[i], new Rect2((i % spalten) * (breite + abstand), y, breite, hoehen[zeile]));
                if (i % spalten == spalten - 1 || i == kinder.Count - 1)
                {
                    y += hoehen[zeile] + abstand;
                }
            }
            UpdateMinimumSize();
        }
        else if (what == NotificationResized)
        {
            UpdateMinimumSize();
        }
    }
}

/// <summary>
/// TitelUndWert der App: Titel links, Wert rechts, solange dem Titel mindestens <c>mindestens</c> x Schriftfaktor bleiben; sonst steht
/// der Wert 2 Punkte unter dem Titel.
/// </summary>
internal sealed partial class TitelUndWert(float mindestens, float abstand = 10) : Container
{
    public TitelUndWert() : this(220)
    {
    }

    private bool Nebeneinander(Control wert) => Size.X - wert.GetCombinedMinimumSize().X - abstand >= mindestens * (float)AppStil.Faktor;

    public override Vector2 _GetMinimumSize()
    {
        var kinder = GetChildren().OfType<Control>().ToList();
        if (kinder.Count < 2)
        {
            return kinder.FirstOrDefault()?.GetCombinedMinimumSize() ?? Vector2.Zero;
        }
        var wert = kinder[1].GetCombinedMinimumSize();
        var titel = kinder[0].GetCombinedMinimumSize();
        return Nebeneinander(kinder[1]) ? new Vector2(0, Mathf.Max(titel.Y, wert.Y)) : new Vector2(0, titel.Y + 2 + wert.Y);
    }

    public override void _Notification(int what)
    {
        if (what != NotificationSortChildren)
        {
            return;
        }
        var kinder = GetChildren().OfType<Control>().ToList();
        if (kinder.Count < 2)
        {
            if (kinder.Count == 1)
            {
                FitChildInRect(kinder[0], new Rect2(Vector2.Zero, Size));
            }
            return;
        }
        var wert = kinder[1].GetCombinedMinimumSize();
        if (Nebeneinander(kinder[1]))
        {
            FitChildInRect(kinder[0], new Rect2(0, 0, Mathf.Max(0, Size.X - wert.X - abstand), Size.Y));
            FitChildInRect(kinder[1], new Rect2(Size.X - wert.X, 0, wert.X, wert.Y));
        }
        else
        {
            kinder[0].Size = new Vector2(Size.X, kinder[0].Size.Y);
            var titel = kinder[0].GetCombinedMinimumSize().Y;
            FitChildInRect(kinder[0], new Rect2(0, 0, Size.X, titel));
            FitChildInRect(kinder[1], new Rect2(0, titel + 2, wert.X, wert.Y));
        }
        UpdateMinimumSize();
    }
}

/// <summary>
/// Tabelle der App (Fortschritt): Kopfzeile (Klein fett muted, mittig, Rand unten border), Zeilen (Klein text, mittig, Innenabstand 5),
/// hoechstens <c>zeilen</c> x 2,6 x Klein hoch, darin rollbar; erste Spalte 1,6-mal so breit. Schmaler als 110 je Spalte x Schriftfaktor:
/// jede Zeile als Block ("Spalte: Wert"). Godot: HBox mit Streckverhaeltnis, ScrollContainer.
/// </summary>
internal sealed partial class Tabelle : VBoxContainer
{
    private readonly Palette _p;
    private readonly IReadOnlyList<string> _spalten;
    private readonly int _zeilen;
    private IReadOnlyList<IReadOnlyList<string>> _werte = [];
    private bool? _breit;

    public Tabelle(Palette p, IReadOnlyList<string> spalten, int zeilen)
    {
        (_p, _spalten, _zeilen) = (p, spalten, zeilen);
        AddThemeConstantOverride("separation", 4);
        SizeFlagsHorizontal = SizeFlags.ExpandFill;
        Resized += () => Aufbau(false);
    }

    public void Daten(IReadOnlyList<IReadOnlyList<string>> werte)
    {
        _werte = werte;
        Aufbau(true);
    }

    private void Aufbau(bool neu)
    {
        var breit = Size.X <= 0 || Size.X >= 110 * _spalten.Count * AppStil.Faktor;
        if (!neu && _breit == breit)
        {
            return;
        }
        _breit = breit;
        foreach (var k in GetChildren())
        {
            k.QueueFree();
        }
        if (breit)
        {
            AddChild(Rand(Reihe(_spalten, true), 4));
        }
        var rollen = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        var liste = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        liste.AddThemeConstantOverride("separation", 0);
        foreach (var zeile in _werte)
        {
            liste.AddChild(breit ? Rand(Reihe(zeile, false), 5) : Rand(Block(zeile), 6));
        }
        rollen.AddChild(liste);
        var hoechstens = _zeilen * (breit ? 2.6f : 2.6f * (_spalten.Count + 1)) * AppStil.G(AppStil.Klein);
        liste.MinimumSizeChanged += () => rollen.CustomMinimumSize = new Vector2(0, Mathf.Min(hoechstens, liste.GetCombinedMinimumSize().Y));
        AddChild(rollen);
    }

    private HBoxContainer Reihe(IReadOnlyList<string> werte, bool kopf)
    {
        var reihe = new HBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        reihe.AddThemeConstantOverride("separation", 8);
        for (var i = 0; i < _spalten.Count; i++)
        {
            var text = new LernText(i < werte.Count ? werte[i] : "", AppStil.Klein, kopf, AppStil.F(_p, kopf ? "muted" : "text"))
            {
                HorizontalAlignment = HorizontalAlignment.Center,
                SizeFlagsHorizontal = SizeFlags.ExpandFill,
                SizeFlagsStretchRatio = i == 0 ? 1.6f : 1,
                CustomMinimumSize = new Vector2(1, 0),
            };
            reihe.AddChild(text);
        }
        return reihe;
    }

    private VBoxContainer Block(IReadOnlyList<string> zeile)
    {
        var block = AppStil.Stapel(2);
        block.AddChild(AppStil.Text(zeile.Count > 0 ? zeile[0] : "", AppStil.Klein, true, AppStil.F(_p, "text")));
        for (var i = 1; i < _spalten.Count && i < zeile.Count; i++)
        {
            block.AddChild(AppStil.Text(_spalten[i] + ": " + zeile[i], AppStil.Klein, false, AppStil.F(_p, "text_soft")));
        }
        return block;
    }

    /// <summary>Border der App: Innenabstand oben/unten, Rand 1 unten border.</summary>
    private PanelContainer Rand(Control inhalt, int innen)
    {
        var rand = new PanelContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        var stil = new StyleBoxFlat { BgColor = Colors.Transparent, BorderColor = AppStil.F(_p, "border"), BorderWidthBottom = 1, ContentMarginTop = innen, ContentMarginBottom = innen + 1 };
        rand.AddThemeStyleboxOverride("panel", stil);
        rand.AddChild(inhalt);
        return rand;
    }
}

/// <summary>
/// AnteilBalken der App (ShareBars): gestapelte Balken in Prozent je Tag, richtig unten (green), falsch oben (red, schraffiert jedes zweite
/// Pixel), Anteil richtig ueber dem Balken, Tage ohne Aufgaben mit Strich; Legende oben, Hinweis daneben oder darunter.
/// </summary>
internal sealed partial class AnteilFeld : Control
{
    private readonly Palette _p;
    private IReadOnlyList<TagesAnteil> _tage = [];

    public AnteilFeld(Palette p, float hoehe)
    {
        _p = p;
        var d = AppStil.G(12) / 12f;
        CustomMinimumSize = new Vector2(0, hoehe * Mathf.Max(1, d * 0.75f + 0.25f));
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public void Daten(IReadOnlyList<TagesAnteil> tage)
    {
        _tage = tage;
        AccessibilityName = string.Join(", ", tage.Select(t => t.Beschriftung + " " + (t.Richtig?.ToString(CultureInfo.InvariantCulture) ?? "-")));
        QueueRedraw();
    }

    private static float Px(float w) => w * AppStil.G(11) / 11f;

    private void Schreibe(string text, float x, float y, string anker, Color farbe)
    {
        var m = Bild.Mass(text, 11, false);
        var l = anker switch { "e" => x - m.X, "w" => x, _ => x - m.X / 2 };
        Bild.TextZeichnen(this, new Vector2(l, y - m.Y / 2), text, 11, false, farbe);
    }

    /// <summary>Schraffur wie stipple "gray50": jedes zweite Pixel (Rand 1 in falsch).</summary>
    private void Schraffiert(Rect2 r, Color farbe)
    {
        var x0 = Mathf.Floor(r.Position.X);
        var y0 = Mathf.Floor(r.Position.Y);
        for (var y = y0; y < r.End.Y; y++)
        {
            for (var x = x0 + ((int)(x0 + y) & 1); x < r.End.X; x += 2)
            {
                if (x >= r.Position.X)
                {
                    DrawRect(new Rect2(x, y, 1, 1), farbe);
                }
            }
        }
        Rand(r, farbe);
    }

    /// <summary>Stift 1 der App mittig auf der Kante: am Bild der App ein halb deckender Rand auf der Kante.</summary>
    private void Rand(Rect2 r, Color farbe)
    {
        var halb = farbe with { A = farbe.A * 0.5f };
        DrawRect(r, halb, false, 1);
    }

    public override void _Draw()
    {
        var (breite, hoehe) = (Size.X, Size.Y);
        if (breite <= 1 || hoehe <= 1 || _tage.Count == 0)
        {
            return;
        }
        var leise = AppStil.F(_p, "muted");
        var gedimmt = AppStil.F(_p, "text_dim");
        var richtig = AppStil.F(_p, "green");
        var falsch = AppStil.F(_p, "red");
        float links = Px(42), rechts = Px(14), oben = Px(40), unten = Px(30);
        var hinweis = FortschrittTexte.BalkenLegende;
        var legendeBreite = Px(4) + Px(34) * 2 + Bild.Mass(FortschrittTexte.AnteilRichtig, 11, false).X + Bild.Mass(FortschrittTexte.AnteilFalsch, 11, false).X;
        var hinweisDaneben = links + legendeBreite + Px(6) + Bild.Mass(hinweis, 11, false).X <= breite - rechts;
        var hinweisBreite = Mathf.Max(10, breite - links - rechts);
        var schrift = AppStil.Schrift(11, false);
        if (!hinweisDaneben)
        {
            oben += schrift.GetMultilineStringSize(hinweis, HorizontalAlignment.Left, hinweisBreite, AppStil.G(11)).Y + Px(4);
        }
        var (flB, flH) = (breite - links - rechts, hoehe - oben - unten);
        if (flB <= 10 || flH <= 10)
        {
            return;
        }
        for (var i = 0; i < 5; i++)
        {
            var y = oben + flH - flH * i / 4;
            if (i == 0)
            {
                DrawLine(new Vector2(links, y), new Vector2(breite - rechts, y), AppStil.F(_p, "border"), 1);
            }
            else
            {
                Bild.Strichlinie(this, new Vector2(links, y), new Vector2(breite - rechts, y), 2, 4, AppStil.F(_p, "border"), 1);
            }
            Schreibe(string.Create(CultureInfo.InvariantCulture, $"{i * 25} %"), links - Px(8), y, "e", leise);
        }
        var anzahl = _tage.Count;
        var platz = flB / anzahl;
        var balken = Mathf.Max(Px(4), Mathf.Min(Px(34), platz * 0.62f));
        var gezeigt = new HashSet<int>(Diagramm.Gezeigt(anzahl, Diagramm.Schrittweite(anzahl, platz, _tage.Max(t => Bild.Mass(t.Beschriftung, 11, false).X))));
        var boden = oben + flH;
        for (var i = 0; i < anzahl; i++)
        {
            var tag = _tage[i];
            var mitte = links + platz * (i + 0.5f);
            var (x1, x2) = (mitte - balken / 2, mitte + balken / 2);
            if (tag.Richtig is not { } anteil)
            {
                Schreibe(FortschrittTexte.AnteilLeerTag, mitte, boden - Px(8), "c", leise);
            }
            else
            {
                var grenze = boden - flH * anteil / 100f;
                if (anteil != 0)
                {
                    DrawRect(new Rect2(x1, grenze, x2 - x1, boden - grenze), richtig);
                }
                if (tag.Falsch is > 0)
                {
                    Schraffiert(new Rect2(x1, oben, x2 - x1, grenze - oben), falsch);
                }
                if (balken >= Px(18) || anzahl <= 14)
                {
                    Schreibe(anteil.ToString(CultureInfo.InvariantCulture), mitte, oben - Px(8), "c", gedimmt);
                }
            }
            if (gezeigt.Contains(i))
            {
                Schreibe(tag.Beschriftung, mitte, hoehe - unten + Px(15), "c", leise);
            }
        }
        var x = links + Px(4);
        var yLegende = Px(10);
        foreach (var name in (string[])[FortschrittTexte.AnteilRichtig, FortschrittTexte.AnteilFalsch])
        {
            var feld = new Rect2(x, yLegende - Px(5), Px(12), Px(10));
            if (name == FortschrittTexte.AnteilRichtig)
            {
                DrawRect(feld, richtig);
                Rand(feld, richtig);
            }
            else
            {
                Schraffiert(feld, falsch);
            }
            Schreibe(name, x + Px(18), yLegende, "w", gedimmt);
            x += Px(34) + Bild.Mass(name, 11, false).X;
        }
        if (hinweisDaneben)
        {
            Schreibe(hinweis, x + Px(6), yLegende, "w", leise);
        }
        else
        {
            DrawMultilineString(schrift, new Vector2(links + Px(4), yLegende + Px(8) + schrift.GetAscent(AppStil.G(11))), hinweis, HorizontalAlignment.Left, hinweisBreite,
                AppStil.G(11), -1, leise);
        }
    }
}
