using Godot;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;
using Lernplattform.GodotTeil.TafelModell;
using M = Lernplattform.GodotTeil.TafelModell;

namespace Lernplattform.GodotSpiel;

/// <summary>
/// Phase 2 Teil P2-C: zeichnet die Bausteine der Tafel (<c>Logik/TafelBausteine.cs</c>) mit Godot. Masse wie die Avalonia-Tafel:
/// Schrift in Punkten mal Schriftstufe (Optionen der App) mal <see cref="TafelMassstab"/>; Knoepfe als Pillen (46/42/38/30 hoch,
/// betont mit Verlauf), Karten mit Strich, Titel in Grossbuchstaben und Unterschrift, Pillen-Gruppen, Balken, Figur im Kreis.
/// </summary>
public partial class Haupt
{
    /// <summary>A 1.59.1 (P12-866): leerer Platzhalter, laesst den Finger zur Rolle durch.</summary>
    private static Godot.Control Leer() => new() { MouseFilter = Godot.Control.MouseFilterEnum.Ignore };

    private Font? _schriftNormal;
    private Font? _schriftFett;
    private Font? _schriftFest;

    private Font SchriftArt(bool fett, bool fest = false)
    {
        // Roboto und JetBrains Mono wie die App (schrift/, Lizenzen wie in der App: Apache-2.0 bzw. OFL)
        if (fest)
        {
            return _schriftFest ??= SchriftLaden("JetBrainsMono-Regular");
        }
        return fett ? _schriftFett ??= SchriftLaden("Roboto-Bold") : _schriftNormal ??= SchriftLaden("Roboto-Regular");
    }

    /// <summary>
    /// Zeichen auf Viertel-Bildpunkte gesetzt wie Skia in der App (sonst rundet Godot ab Groesse 20 jeden Vorschub auf ganze
    /// Bildpunkte, und am Handy bricht eine Zeile ein Wort frueher um als in der App).
    /// </summary>
    private static Font SchriftLaden(string name)
    {
        var f = GD.Load<FontFile>("res://schrift/" + name + ".ttf");
        f.SubpixelPositioning = TextServer.SubpixelPositioning.OneQuarter;
        return f;
    }

    /// <summary>Farbe der Farbwelt (Name, Hexwert, "Pinsel.x", Verlauf = erste Farbe).</summary>
    private static Color TafelFarbe(string farbe) => Color.FromString(Bau.Hex(farbe), Colors.Magenta);

    private int Pt(double punkte) => Math.Max(1, (int)MathF.Round((float)(punkte * M.Schrift.Faktor) * TafelMassstab));

    private float Px(double punkte) => (float)punkte * TafelMassstab;

    private void SchriftSetzen(Godot.Label l, double groesse, string farbe, bool fett, bool fest = false)
    {
        l.AddThemeFontOverride("font", SchriftArt(fett, fest));
        l.AddThemeFontSizeOverride("font_size", Pt(groesse));
        // Zeilenabstand wie die App (Avalonia: Zeilenhoehe der Schrift); Godot gibt Labels sonst 3 Bildpunkte je Zeile dazu
        l.AddThemeConstantOverride("line_spacing", 0);
        l.AddThemeColorOverride("font_color", TafelFarbe(farbe));
        // GP-61 Fund C5: die App (Skia) zeichnet Text kraeftiger als Godot; ein Umriss von 1 Bildpunkt in der Textfarbe mit
        // Deckkraft 0,7 gleicht die Strichstaerke an (gemessen: Anteil heller Bildpunkte wie die App), ohne Breite und Umbruch
        // zu aendern (ein fetterer Schriftschnitt wuerde die Zeilen verlaengern)
        var tc = TafelFarbe(farbe);
        l.AddThemeColorOverride("font_outline_color", new Color(tc.R, tc.G, tc.B, tc.A * 0.7f));
        l.AddThemeConstantOverride("outline_size", 1);
    }

    /// <summary>Ein Baustein der Tafel als Godot-Control (null = unsichtbar).</summary>
    private Godot.Control? TafelZeichnen(M.Control m)
    {
        if (!m.IsVisible)
        {
            return null;
        }
        Godot.Control c = m switch
        {
            M.TextBlock t => TextZeichnen(t),
            M.Button b => KnopfZeichnen(b),
            // wie Avalonia-WrapPanel ohne Abstand: den Abstand 8 bringt jeder Knopf als Rand (0, 0, 8, 8) mit
            M.Pillen p => FlussZeichnen(p, 0, 0),
            M.WrapPanel w => FlussZeichnen(w, 0, 0),
            M.StackPanel s => StapelZeichnen(s),
            M.Grid g => RasterZeichnen(g),
            M.Karte k => KarteZeichnen(k),
            M.Border b => KastenZeichnen(b),
            M.TextBox e => EingabeZeichnen(e),
            M.Schieber sc => SchieberZeichnen(sc),
            M.Balken b => BalkenZeichnen(b),
            M.Avatar a => FigurZeichnen(a.Aussehen, a.Groesse),
            M.FigurDreh d => new FigurDrehGodot(d.Aussehen, Px(d.Groesse), d.VornPendeln),
            M.Formen f => FormenZeichnen(f),
            M.Symbol s => SymbolZeichnen(s),
            M.Pfeil p => PfeilZeichnen(p),
            M.LinienDiagramm d => DiagrammZeichnen(d),
            M.ContentControl cc => InhaltZeichnen(cc),
            M.CodeZeile z => CodeZeichnen(z),
            M.NebenOderUnter n => new NebenOderUnterGodot(TafelZeichnen(n.Text) ?? Leer(), TafelZeichnen(n.Knoepfe) ?? Leer(),
                Px(M.NebenOderUnter.Abstand), Px(M.NebenOderUnter.AbstandUnter), LaengstesWort),
            M.ComboBox cb => AuswahlZeichnen(cb),
            M.ScrollViewer sv => RolleZeichnen(sv),
            M.KopfZeile kz => new KopfZeileGodot(TafelZeichnen(kz.Links)!, TafelZeichnen(kz.Rechts)!, (float)kz.Abstand, () => TafelMassstab),
            _ => new Godot.Label { Text = "[" + m.GetType().Name + "]" },
        };
        return Allgemein(m, c);
    }

    /// <summary>Gemeinsame Angaben: Ausrichtung, feste Groesse, Deckkraft, Rand aussen.</summary>
    private Godot.Control Allgemein(M.Control m, Godot.Control c)
    {
        c.SizeFlagsHorizontal = m.HorizontalAlignment switch
        {
            M.HorizontalAlignment.Left => Godot.Control.SizeFlags.ShrinkBegin,
            M.HorizontalAlignment.Center => Godot.Control.SizeFlags.ShrinkCenter,
            M.HorizontalAlignment.Right => Godot.Control.SizeFlags.ShrinkEnd,
            _ => Godot.Control.SizeFlags.Fill,
        };
        // Reihe (WrapPanel) wie Avalonia: rechts/mittig ausgerichtet bekommt sie die ganze Breite und bricht erst um, wenn die Knoepfe
        // nicht nebeneinander passen; Godots Schrumpfen nimmt sonst nur die Mindestbreite (ein Knopf je Zeile, Fund P2-C2 an DialogZeigen)
        if (c is FlowContainer fluss && m.HorizontalAlignment is M.HorizontalAlignment.Right or M.HorizontalAlignment.Center)
        {
            fluss.Alignment = m.HorizontalAlignment == M.HorizontalAlignment.Right ? FlowContainer.AlignmentMode.End : FlowContainer.AlignmentMode.Center;
            c.SizeFlagsHorizontal = Godot.Control.SizeFlags.Fill;
        }
        c.SizeFlagsVertical = m.VerticalAlignment switch
        {
            M.VerticalAlignment.Top => Godot.Control.SizeFlags.ShrinkBegin,
            M.VerticalAlignment.Center => Godot.Control.SizeFlags.ShrinkCenter,
            M.VerticalAlignment.Bottom => Godot.Control.SizeFlags.ShrinkEnd,
            _ => Godot.Control.SizeFlags.Fill,
        };
        var w = double.IsNaN(m.Width) ? m.MinWidth : m.Width;
        var h = double.IsNaN(m.Height) ? m.MinHeight : m.Height;
        if (w > 0 || h > 0)
        {
            c.CustomMinimumSize = new Vector2(Math.Max(c.CustomMinimumSize.X, Px(w)), Math.Max(c.CustomMinimumSize.Y, Px(h)));
        }
        if (m.Opacity < 1)
        {
            c.Modulate = new Color(1, 1, 1, (float)m.Opacity);
        }
        if (m.Margin != default)
        {
            var rand = new MarginContainer { SizeFlagsHorizontal = c.SizeFlagsHorizontal, SizeFlagsVertical = c.SizeFlagsVertical };
            rand.AddThemeConstantOverride("margin_left", (int)Px(m.Margin.Left));
            rand.AddThemeConstantOverride("margin_top", (int)Px(m.Margin.Top));
            rand.AddThemeConstantOverride("margin_right", (int)Px(m.Margin.Right));
            rand.AddThemeConstantOverride("margin_bottom", (int)Px(m.Margin.Bottom));
            rand.AddChild(c);
            c.SizeFlagsHorizontal = Godot.Control.SizeFlags.Fill;
            c = rand;
        }
        c.SetMeta("raster", new Vector4I(M.Grid.GetColumn(m), M.Grid.GetRow(m), M.Grid.GetColumnSpan(m), M.Grid.GetRowSpan(m)));
        if (m.Name is { Length: > 0 } name)
        {
            c.TooltipText = "";
            c.SetMeta("name", name);
        }
        return c;
    }

    private Godot.Label TextZeichnen(M.TextBlock t)
    {
        var l = new Godot.Label
        {
            Text = t.Inlines is { } teile ? string.Concat(teile.Select(r => r.Text)) : t.Text,
            AutowrapMode = t.TextWrapping == M.TextWrapping.Wrap ? TextServer.AutowrapMode.WordSmart : TextServer.AutowrapMode.Off,
            HorizontalAlignment = t.TextAlignment switch
            {
                M.TextAlignment.Center => Godot.HorizontalAlignment.Center,
                M.TextAlignment.Right => Godot.HorizontalAlignment.Right,
                _ => Godot.HorizontalAlignment.Left,
            },
            MouseFilter = Godot.Control.MouseFilterEnum.Ignore,
        };
        if (t.TextTrimming == M.TextTrimming.CharacterEllipsis)
        {
            l.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
            l.ClipText = true;
        }
        SchriftSetzen(l, t.Groesse, t.Inlines is { Count: > 0 } i ? i[0].Foreground : t.Farbe, t.Fett, t.FontFamily == M.Festbreite.Schrift);
        if (l.AutowrapMode != TextServer.AutowrapMode.Off && l.HorizontalAlignment == Godot.HorizontalAlignment.Left)
        {
            l.SetMeta(RohMeta, l.Text);
            l.Resized += () => UmbruchSetzen(l);
        }
        if (t.WortGanz && l.AutowrapMode != TextServer.AutowrapMode.Off)
        {
            // wie TafelText der App: ist das laengste Wort breiter als die Zeile, wird nur dieser Text kleiner (nie unter Normal)
            var normal = Math.Max(1, (int)MathF.Round((float)t.Groesse * TafelMassstab));
            l.Resized += () => WortGanzHalten(l, normal);
        }
        return l;
    }

    /// <summary>
    /// A 1.57.1 (Sammelliste 564): Umbruch wie die App. Avalonia zaehlt das Leerzeichen am Zeilenende nicht mit, Godot schon: ein
    /// Wort, das ohne das folgende Leerzeichen gerade noch passt (Willkommen-Text am Handy hoch: 586 von 592 Bildpunkten, mit
    /// Leerzeichen 593), kam in Godot schon in die naechste Zeile. Darum bricht die Tafel links ausgerichtete Texte selbst um:
    /// Wort fuer Wort, eine Zeile passt, wenn sie OHNE Leerzeichen am Ende in die Breite geht (wie die App), und setzt feste
    /// Zeilenumbrueche. Bei jeder Groessenaenderung neu (<see cref="UmbruchSetzen"/>); Godots eigener Umbruch bleibt an und
    /// greift nur noch bei einem Wort, das allein breiter als die Zeile ist.
    /// </summary>
    internal static string UmbruchWieApp(string text, Func<string, float> breite, float platz)
    {
        if (platz <= 1)
        {
            return text;
        }
        var aus = new System.Text.StringBuilder(text.Length + 8);
        var absaetze = text.Split('\n');
        for (var i = 0; i < absaetze.Length; i++)
        {
            if (i > 0)
            {
                aus.Append('\n');
            }
            var zeile = "";
            foreach (var wort in absaetze[i].Split(' '))
            {
                var probe = zeile.Length == 0 ? wort : zeile + " " + wort;
                if (zeile.Length == 0 || breite(probe.TrimEnd(' ')) <= platz)
                {
                    zeile = probe;
                }
                else
                {
                    aus.Append(zeile.TrimEnd(' ')).Append('\n');
                    zeile = wort;
                }
            }
            aus.Append(zeile);
        }
        return aus.ToString();
    }

    private const string RohMeta = "text_roh";
    private const string UmbruchMeta = "text_umbruch";

    /// <summary>Ungebrochener Text eines Labels (wurde der Text von aussen neu gesetzt, gilt der neue).</summary>
    internal static string RohText(Godot.Label l) =>
        l.HasMeta(RohMeta) && !(l.HasMeta(UmbruchMeta) && (string)l.GetMeta(UmbruchMeta) != l.Text) ? (string)l.GetMeta(RohMeta) : l.Text;

    /// <summary>Text des Labels, wie er bei der Breite <paramref name="platz"/> umgebrochen wird (fuer Hoehen-Rechnungen).</summary>
    internal static string TextBei(Godot.Label l, float platz)
    {
        if (!l.HasMeta(RohMeta))
        {
            return l.Text;
        }
        var s = l.GetThemeFont("font");
        var g = l.GetThemeFontSize("font_size");
        return UmbruchWieApp(RohText(l), z => s.GetStringSize(z, Godot.HorizontalAlignment.Left, -1, g).X, platz);
    }

    private static void UmbruchSetzen(Godot.Label l)
    {
        var roh = RohText(l);
        l.SetMeta(RohMeta, roh);
        var neu = TextBei(l, l.Size.X);
        l.SetMeta(UmbruchMeta, neu);
        if (neu != l.Text)
        {
            l.Text = neu;
        }
    }

    private static void WortGanzHalten(Godot.Label l, int normal)
    {
        var schrift = l.GetThemeFont("font");
        var soll = l.HasMeta("soll") ? (int)l.GetMeta("soll") : l.GetThemeFontSize("font_size");
        l.SetMeta("soll", soll);
        if (soll <= normal || l.Size.X <= 0)
        {
            return;
        }
        var laengstes = l.Text.Split([' ', '\n', '-', '/', '​']).Max(w => schrift.GetStringSize(w, Godot.HorizontalAlignment.Left, -1, soll).X);
        var groesse = laengstes > l.Size.X ? Math.Max(normal, (int)MathF.Floor(soll * l.Size.X / laengstes) - 1) : soll;
        if (groesse != l.GetThemeFontSize("font_size"))
        {
            l.AddThemeFontSizeOverride("font_size", groesse);
        }
    }

    /// <summary>Natuerliche Breite (ohne Umbruch) fuer Auto-Spalten.</summary>
    private float NatuerlicheBreite(Godot.Control c) => Math.Max(c.CustomMinimumSize.X, NatuerlicheBreiteInhalt(c));

    private float NatuerlicheBreiteInhalt(Godot.Control c)
    {
        switch (c)
        {
            case Godot.Label l:
                var s = l.GetThemeFont("font");
                var g = l.GetThemeFontSize("font_size");
                return RohText(l).Split('\n').Select(z => s.GetStringSize(z, Godot.HorizontalAlignment.Left, -1, g).X).DefaultIfEmpty(0).Max() + 1;
            case Kasten k:
                return (k.GetChildCount() > 0 && k.GetChild(0) is Godot.Control kind ? NatuerlicheBreite(kind) : 0) + k.Innen.X + k.Innen.Z;
            case MarginContainer m:
                return (m.GetChildCount() > 0 && m.GetChild(0) is Godot.Control mk ? NatuerlicheBreite(mk) : 0)
                    + m.GetThemeConstant("margin_left") + m.GetThemeConstant("margin_right");
            case VBoxContainer v:
                return v.GetChildren().OfType<Godot.Control>().Select(NatuerlicheBreite).DefaultIfEmpty(0).Max();
            case HBoxContainer h:
                var kinder = h.GetChildren().OfType<Godot.Control>().ToList();
                return kinder.Sum(NatuerlicheBreite) + (h.GetThemeConstant("separation") * Math.Max(0, kinder.Count - 1));
            default:
                return c.GetCombinedMinimumSize().X;
        }
    }

    private float LaengstesWort(Godot.Control c) => c switch
    {
        Godot.Label l => l.Text.Split([' ', '\n', '-', '/', '​'])
            .Max(w => l.GetThemeFont("font").GetStringSize(w, Godot.HorizontalAlignment.Left, -1, l.GetThemeFontSize("font_size")).X),
        _ => c.GetChildren().OfType<Godot.Control>().Select(LaengstesWort).DefaultIfEmpty(0).Max(),
    };

    private Kasten KnopfZeichnen(M.Button b)
    {
        var betont = !b.Pille && b.Art != "ghost";
        var l = new Godot.Label { Text = b.Text, HorizontalAlignment = Godot.HorizontalAlignment.Center, VerticalAlignment = Godot.VerticalAlignment.Center, MouseFilter = Godot.Control.MouseFilterEnum.Ignore };
        string hinten, schrift;
        string? rand;
        if (b.Pille)
        {
            (hinten, schrift, rand) = (b.Aktiv ? "Verlauf.primary" : "card_alt", b.Aktiv ? "on_accent" : "text_dim", "border");
        }
        else
        {
            hinten = b.Hintergrund ?? (betont ? "VerlaufW." + (b.Art == "primary" ? "primary" : b.Art) : "card_alt");
            (schrift, rand) = (betont ? "on_accent" : "text", betont ? null : "border_hi");
        }
        SchriftSetzen(l, 14, schrift, !b.Pille);
        var k = new Kasten
        {
            Ecken = b.Pille ? Px(16) : 999,
            Innen = b.Pille ? new Vector4(Px(14), Px(6), Px(14), Px(6)) : b.Hoehe < 46 ? new Vector4(Px(16), Px(4), Px(16), Px(4)) : new Vector4(Px(20), Px(6), Px(20), Px(6)),
            MindestHoehe = b.Pille ? 0 : Px(b.Hoehe * M.Schrift.Faktor),
            RandBreite = rand is null ? 0 : Math.Max(1, Px(1)),
            Rand = rand is null ? Colors.Transparent : TafelFarbe(rand),
            MouseDefaultCursorShape = Godot.Control.CursorShape.PointingHand,
        };
        FlaecheFarbe(k, hinten);
        if (!b.IsEnabled && !b.Pille)
        {
            // wie FluentTheme bei Button:disabled: Flaeche ButtonBackgroundDisabled (dunkel #33FFFFFF, hell #33000000),
            // kein Rand; die Schrift behaelt ihre Farbe, dazu Deckkraft 0.4 aus Bau.Knopf
            k.Fuellung = Bau.Farben.Hell ? new Color(0, 0, 0, 0.2f) : new Color(1, 1, 1, 0.2f);
            k.Bis = null;
            k.RandBreite = 0;
            k.Rand = Colors.Transparent;
        }
        k.AddChild(l);
        if (b.IsEnabled && b.Klick is { } klick)
        {
            k.Klick = () =>
            {
                KnopfGedrueckt(b.Text);
                klick();
                TafelBedient();
            };
        }
        if (!b.Pille)
        {
            // Rand aussen (0, 0, 8, 8) wie Schrift.Knopf der App; in Pillen-Gruppen kommt der Abstand vom Fluss
            k.SizeFlagsHorizontal = Godot.Control.SizeFlags.ShrinkBegin;
        }
        return k;
    }

    private static void FlaecheFarbe(Kasten k, string farbe)
    {
        if (Bau.VerlaufVon(farbe) is { } v)
        {
            k.Fuellung = TafelFarbe(v.Von);
            k.Bis = TafelFarbe(v.Bis);
        }
        else
        {
            k.Fuellung = TafelFarbe(farbe);
        }
    }

    private HFlowContainer FlussZeichnen(M.Panel p, double h, double v)
    {
        var f = new HFlowContainer();
        f.AddThemeConstantOverride("h_separation", (int)Px(h));
        f.AddThemeConstantOverride("v_separation", (int)Px(v));
        foreach (var kind in p.Children)
        {
            if (TafelZeichnen(kind) is { } c)
            {
                c.SizeFlagsHorizontal = Godot.Control.SizeFlags.ShrinkBegin;
                f.AddChild(c);
            }
        }
        return f;
    }

    private BoxContainer StapelZeichnen(M.StackPanel s)
    {
        BoxContainer box = s.Waagrecht ? new HBoxContainer() : new VBoxContainer();
        box.AddThemeConstantOverride("separation", (int)MathF.Round(Px(s.Spacing)));
        foreach (var kind in s.Children)
        {
            if (TafelZeichnen(kind) is { } c)
            {
                box.AddChild(c);
            }
        }
        return box;
    }

    private Raster RasterZeichnen(M.Grid g)
    {
        var r = new Raster
        {
            Spalten = g.ColumnDefinitions.Count > 0 ? [.. g.ColumnDefinitions] : ["*"],
            Reihen = g.RowDefinitions.Count > 0 ? [.. g.RowDefinitions] : ["Auto"],
            SpaltenAbstand = Px(g.ColumnSpacing),
            ReihenAbstand = Px(g.RowSpacing),
            Massstab = TafelMassstab,
            NatuerlicheBreite = NatuerlicheBreite,
            FesteHoehe = double.IsNaN(g.Height) ? -1 : Px(g.Height),
        };
        foreach (var kind in g.Children)
        {
            if (TafelZeichnen(kind) is { } c)
            {
                r.AddChild(c);
            }
        }
        return r;
    }

    private Kasten KastenZeichnen(M.Border b)
    {
        var k = new Kasten
        {
            Ecken = Px(b.CornerRadius),
            Innen = new Vector4(Px(b.Padding.Left), Px(b.Padding.Top), Px(b.Padding.Right), Px(b.Padding.Bottom)),
            RandBreite = b.BorderThickness.Left > 0 ? Math.Max(1, Px(b.BorderThickness.Left)) : 0,
            Rand = b.BorderBrush is { } rand ? TafelFarbe(rand) : Colors.Transparent,
        };
        if (b.Background is { } hinten)
        {
            FlaecheFarbe(k, hinten);
        }
        else if (b.Verlauf is { } v)
        {
            (k.Fuellung, k.Bis) = (TafelFarbe(v.Von), TafelFarbe(v.Bis));
        }
        k.AddChild(b.Child is not null && TafelZeichnen(b.Child) is { } kind ? kind : Leer());
        if (b.Klick is { } klick)
        {
            k.MouseDefaultCursorShape = Godot.Control.CursorShape.PointingHand;
            k.Klick = () =>
            {
                KnopfGedrueckt("Feld");
                klick();
                TafelBedient();
            };
        }
        return k;
    }

    /// <summary>ui.Card: Kopf (Strich 4 x 14, Titel gross 11 fett in der Akzentfarbe, Unterschrift 11 muted rechts), Inhalt mit 12 Abstand.</summary>
    private Kasten KarteZeichnen(M.Karte karte)
    {
        var k = KastenZeichnen(karte);
        var inhalt = k.GetChild<Godot.Control>(0);
        k.RemoveChild(inhalt);
        var stapel = new VBoxContainer();
        stapel.AddThemeConstantOverride("separation", (int)Px(12));
        var strich = new Zeichenflaeche { CustomMinimumSize = new Vector2(Px(4), Px(14)), SizeFlagsVertical = Godot.Control.SizeFlags.ShrinkBegin };
        var akzent = TafelFarbe(karte.Akzent);
        strich.Malen = z => TafelMalen.Flaeche(z, new Rect2(Vector2.Zero, z.Size), akzent, null, Colors.Transparent, 0, Px(2));
        var titel = new Godot.Label { Text = Core.Texte.Beschriftungen.Gross(karte.Titel), AutowrapMode = TextServer.AutowrapMode.WordSmart };
        SchriftSetzen(titel, 11, karte.Akzent, true);
        var kopf = new Raster { Spalten = karte.Unter is null ? ["Auto", "*"] : ["Auto", "3*", "2*"], SpaltenAbstand = Px(8), NatuerlicheBreite = NatuerlicheBreite, Massstab = TafelMassstab };
        strich.SetMeta("raster", new Vector4I(0, 0, 1, 1));
        titel.SetMeta("raster", new Vector4I(1, 0, 1, 1));
        titel.SizeFlagsVertical = Godot.Control.SizeFlags.ShrinkCenter;
        strich.SizeFlagsVertical = Godot.Control.SizeFlags.ShrinkCenter;
        kopf.AddChild(strich);
        kopf.AddChild(titel);
        if (karte.Unter is { } unter)
        {
            var u = new Godot.Label { Text = unter, AutowrapMode = TextServer.AutowrapMode.WordSmart, HorizontalAlignment = Godot.HorizontalAlignment.Right };
            SchriftSetzen(u, 11, "muted", false);
            u.SetMeta("raster", new Vector4I(2, 0, 1, 1));
            u.SizeFlagsVertical = Godot.Control.SizeFlags.ShrinkCenter;
            kopf.AddChild(u);
        }
        Godot.Control kopfZeile = kopf;
        if (karte.Aktion is not null && TafelZeichnen(karte.Aktion) is { } aktion)
        {
            var reihe = new HBoxContainer();
            kopf.SizeFlagsHorizontal = Godot.Control.SizeFlags.ExpandFill;
            reihe.AddChild(kopf);
            reihe.AddChild(aktion);
            kopfZeile = reihe;
        }
        stapel.AddChild(kopfZeile);
        stapel.AddChild(inhalt);
        k.AddChild(stapel);
        return k;
    }

    private Godot.Control EingabeZeichnen(M.TextBox e)
    {
        var feld = new LineEdit
        {
            Text = e.Text,
            PlaceholderText = e.PlaceholderText ?? "",
            MaxLength = e.MaxLength,
            Editable = !e.IsReadOnly,
            CustomMinimumSize = new Vector2(0, Px(32)),
        };
        // wie das FluentTheme-TextBox der App (Bau.Eingabe setzt nur Text und Hinweis): Hoehe mindestens 32, Innen 10/6/6/5,
        // Rand 1, Ecken 3; dunkel Flaeche #66000000 und Rand #99FFFFFF, hell #66FFFFFF und #99000000; Schrift 14
        var hell = Bau.Farben.Hell;
        feld.AddThemeFontOverride("font", SchriftArt(false));
        feld.AddThemeFontSizeOverride("font_size", Pt(14));
        feld.AddThemeColorOverride("font_color", TafelFarbe("text"));
        feld.AddThemeColorOverride("font_placeholder_color", TafelFarbe("muted"));
        var stil = new StyleBoxFlat
        {
            BgColor = hell ? new Color(1, 1, 1, 0.4f) : new Color(0, 0, 0, 0.4f),
            BorderColor = e.BorderBrush is { } rand ? TafelFarbe(rand) : hell ? new Color(0, 0, 0, 0.6f) : new Color(1, 1, 1, 0.6f),
        };
        stil.SetBorderWidthAll(Math.Max(1, (int)Px(e.BorderThickness.Left)));
        stil.SetCornerRadiusAll((int)MathF.Round(Px(3)));
        stil.ContentMarginLeft = Px(10);
        // A 1.57.1 (Sammelliste 565): Godot setzt die Zeile mittig zwischen Innen oben und unten, die App ab Innen oben (6):
        // mit 6/5 stand der Text 1 Punkt tiefer als in der App; 5/6 legt ihn auf dieselbe Hoehe (Bild hoch: 20 statt 22 Bildpunkte
        // unter dem oberen Rand, wie die App). Feldhoehe und Breite bleiben.
        stil.ContentMarginTop = Px(5);
        stil.ContentMarginRight = Px(6);
        stil.ContentMarginBottom = Px(6);
        feld.AddThemeStyleboxOverride("normal", stil);
        feld.AddThemeStyleboxOverride("read_only", stil);
        // Fokus: Godot legt diesen Stil ueber den normalen; unten ein Strich 2 in der Programmfarbe (Fluent-Art)
        var fokus = new StyleBoxFlat { BgColor = Colors.Transparent, BorderColor = TafelFarbe("accent"), BorderWidthBottom = Math.Max(2, (int)Px(2)) };
        fokus.SetCornerRadiusAll((int)MathF.Round(Px(3)));
        feld.AddThemeStyleboxOverride("focus", fokus);
        feld.TextChanged += t => e.Eintippen(t);
        if (e.InnerRightContent is { } rechts && TafelZeichnen(rechts) is { } r)
        {
            var reihe = new HBoxContainer();
            feld.SizeFlagsHorizontal = Godot.Control.SizeFlags.ExpandFill;
            reihe.AddChild(feld);
            reihe.AddChild(r);
            return reihe;
        }
        return feld;
    }

    /// <summary>
    /// Schieber (P12-881 Fund 4): Godot-HSlider in Stufen zu 1, Spur als Farbverlauf (<see cref="M.Schieber.Spur"/>), 20 hoch mit
    /// runden Ecken. Gemeldet wird beim Loslassen (Ziehen zeichnet die Seite sonst mitten im Zug neu) und bei Tasten/Rad ohne Ziehen.
    /// </summary>
    private Godot.Control SchieberZeichnen(M.Schieber s)
    {
        var verlauf = new Gradient();
        var n = Math.Max(2, s.Spur.Count);
        var farben = new Color[n];
        var stellen = new float[n];
        for (var i = 0; i < n; i++)
        {
            farben[i] = s.Spur.Count == 0 ? TafelFarbe("muted") : Color.FromHtml(s.Spur[Math.Min(i, s.Spur.Count - 1)]);
            stellen[i] = i / (float)(n - 1);
        }
        verlauf.Offsets = stellen;
        verlauf.Colors = farben;
        var bild = new GradientTexture2D { Gradient = verlauf, Width = Math.Min(1024, Math.Max(64, n)), Height = 1 };
        var spur = new StyleBoxTexture { Texture = bild, ContentMarginTop = Px(10), ContentMarginBottom = Px(10) };
        var zug = new HSlider
        {
            MinValue = s.Min,
            MaxValue = s.Max,
            Step = 1,
            Value = s.Wert,
            CustomMinimumSize = new Vector2(Px(240), Px((float)(double.IsNaN(s.Height) ? 34 : s.Height))),
            SizeFlagsHorizontal = Godot.Control.SizeFlags.ExpandFill,
            Scrollable = false,
        };
        zug.AddThemeStyleboxOverride("slider", spur);
        zug.AddThemeStyleboxOverride("grabber_area", new StyleBoxEmpty());
        zug.AddThemeStyleboxOverride("grabber_area_highlight", new StyleBoxEmpty());
        var zieht = false;
        zug.DragStarted += () => zieht = true;
        zug.DragEnded += geaendert =>
        {
            zieht = false;
            if (geaendert) { s.Setzen((int)Math.Round(zug.Value)); }
        };
        zug.ValueChanged += v =>
        {
            if (!zieht) { s.Setzen((int)Math.Round(v)); }
        };
        return zug;
    }

    /// <summary>ui.GradientBar: Name links (13 text_dim), Wert rechts (12 muted), Spur 8 hoch mit Verlauf.</summary>
    private Godot.Control BalkenZeichnen(M.Balken b)
    {
        var name = new Godot.Label { Text = b.Titel, AutowrapMode = TextServer.AutowrapMode.WordSmart };
        SchriftSetzen(name, 13, "text_dim", false);
        var wert = new Godot.Label { Text = b.Wert };
        SchriftSetzen(wert, 12, "muted", false);
        var kopf = new Raster { Spalten = b.Untereinander ? ["*"] : ["*", "Auto"], Reihen = b.Untereinander ? ["Auto", "Auto"] : ["Auto"], SpaltenAbstand = Px(8), NatuerlicheBreite = NatuerlicheBreite, Massstab = TafelMassstab };
        name.SetMeta("raster", new Vector4I(0, 0, 1, 1));
        wert.SetMeta("raster", b.Untereinander ? new Vector4I(0, 1, 1, 1) : new Vector4I(1, 0, 1, 1));
        kopf.AddChild(name);
        kopf.AddChild(wert);
        var (von, bis, anteil) = (TafelFarbe(b.Von), TafelFarbe(b.Bis), b.Anteil / 1000f);
        var spur = new Zeichenflaeche { CustomMinimumSize = new Vector2(0, Px(8)) };
        spur.Malen = z =>
        {
            TafelMalen.Flaeche(z, new Rect2(Vector2.Zero, z.Size), TafelFarbe("ring_bg"), null, Colors.Transparent, 0, Px(4));
            if (anteil > 0)
            {
                TafelMalen.Flaeche(z, new Rect2(0, 0, z.Size.X * anteil, z.Size.Y), von, bis, Colors.Transparent, 0, Px(4));
            }
        };
        var stapel = new VBoxContainer();
        stapel.AddThemeConstantOverride("separation", (int)Px(6));
        stapel.AddChild(kopf);
        stapel.AddChild(spur);
        return stapel;
    }

    /// <summary>avatar(): Kreis card_hi, Figur auf 84 %, Unterkante im Kreis (wie Avatar der App).</summary>
    private Zeichenflaeche FigurZeichnen(PyObjekt? aussehen, double groesse)
    {
        var size = Px(groesse);
        var z = new Zeichenflaeche { CustomMinimumSize = new Vector2(size, size), SizeFlagsHorizontal = Godot.Control.SizeFlags.ShrinkCenter };
        var teile = SpielBilder.Avatar(aussehen);
        z.Malen = f =>
        {
            f.DrawCircle(new Vector2(size / 2, size / 2), (size / 2) - 1, TafelFarbe("card_hi"), true, -1, true);
            var inner = 0.84f;
            var offset = size * (1 - inner) / 2;
            var s = size / 100f * inner;
            foreach (var (art, (x1, y1, x2, y2), farbe) in teile)
            {
                float ax = offset + ((float)x1 * s), ay = offset + (size * 0.04f) + ((float)y1 * s);
                float bx = offset + ((float)x2 * s), by = offset + (size * 0.04f) + ((float)y2 * s);
                by = Math.Min(by, size * 0.93f);
                var c = TafelFarbe(farbe);
                if (art == "oval")
                {
                    f.DrawColoredPolygon(TafelMalen.Ellipse(new Vector2((ax + bx) / 2, (ay + by) / 2), Math.Max(0, (bx - ax) / 2), Math.Max(0, (by - ay) / 2)), c);
                }
                else if (art == "rect")
                {
                    TafelMalen.Flaeche(f, new Rect2(ax, ay, Math.Max(0, bx - ax), Math.Max(0, by - ay)), c, null, Colors.Transparent, 0, 6 * s);
                }
                else
                {
                    f.DrawLine(new Vector2(ax, ay), new Vector2(bx, by), c, Math.Max(2, 3 * s), true);
                }
            }
        };
        return z;
    }

    /// <summary>Formen aus SpielBilder (rect, oval, line, poly), eingepasst (Formen der App).</summary>
    private Zeichenflaeche FormenZeichnen(M.Formen formen)
    {
        var z = new Zeichenflaeche { CustomMinimumSize = new Vector2(Px(formen.Breite), Px(formen.Hoehe)) };
        z.Malen = f =>
        {
            var s = Math.Min(f.Size.X / (float)formen.QuellBreite, f.Size.Y / (float)formen.QuellHoehe);
            var ox = (f.Size.X - (s * (float)formen.QuellBreite)) / 2;
            var oy = (f.Size.Y - (s * (float)formen.QuellHoehe)) / 2;
            float D(object? w) => (float)Py.F(w);
            foreach (var form in formen.Liste)
            {
                var fuell = form["fill"] is string fs && fs.Length > 0 ? TafelFarbe(fs) : (Color?)null;
                var linie = form["line"] is string ls && ls.Length > 0 ? TafelFarbe(ls) : (Color?)null;
                var breite = Math.Max(1f, D(form["lw"]) * s);
                switch (form["k"] as string)
                {
                    case "rect" or "oval":
                    {
                        var r = new Rect2(ox + (D(form["x"]) * s), oy + (D(form["y"]) * s), Math.Max(0, D(form["w"]) * s), Math.Max(0, D(form["h"]) * s));
                        if ((string)form["k"]! == "oval")
                        {
                            var pkt = TafelMalen.Ellipse(r.GetCenter(), r.Size.X / 2, r.Size.Y / 2);
                            if (fuell is { } fc)
                            {
                                f.DrawColoredPolygon(pkt, fc);
                            }
                            if (linie is { } lc)
                            {
                                f.DrawPolyline([.. pkt, pkt[0]], lc, breite, true);
                            }
                        }
                        else
                        {
                            TafelMalen.Flaeche(f, r, fuell ?? Colors.Transparent, null, linie ?? Colors.Transparent, linie is null ? 0 : breite, D(form["r"]) * s);
                        }
                        break;
                    }
                    case "line":
                    {
                        var p = (List<object?>)form["pts"]!;
                        f.DrawLine(new Vector2(ox + (D(p[0]) * s), oy + (D(p[1]) * s)), new Vector2(ox + (D(p[2]) * s), oy + (D(p[3]) * s)),
                            TafelFarbe((string)form["color"]!), breite, true);
                        break;
                    }
                    case "poly":
                    {
                        var p = (List<object?>)form["pts"]!;
                        var pkt = Enumerable.Range(0, p.Count / 2).Select(i => new Vector2(ox + (D(p[2 * i]) * s), oy + (D(p[(2 * i) + 1]) * s))).ToArray();
                        if (fuell is { } fc)
                        {
                            f.DrawColoredPolygon(pkt, fc);
                        }
                        if (linie is { } lc)
                        {
                            f.DrawPolyline([.. pkt, pkt[0]], lc, breite, true);
                        }
                        break;
                    }
                }
            }
        };
        return z;
    }

    private Zeichenflaeche SymbolZeichnen(M.Symbol sym)
    {
        var z = new Zeichenflaeche();
        var farbe = TafelFarbe(sym.Farbe);
        z.Malen = f =>
        {
            var r = Math.Min(f.Size.X, f.Size.Y) / 2 * (20f / 24f);
            var m = f.Size / 2;
            f.DrawCircle(m, r, farbe, true, -1, true);
            var hinten = TafelFarbe("card");
            var b = Math.Max(1.5f, r * 0.22f);
            if (sym.Haken)
            {
                f.DrawPolyline([m + new Vector2(-0.45f * r, 0), m + new Vector2(-0.12f * r, 0.35f * r), m + new Vector2(0.5f * r, -0.35f * r)], hinten, b, true);
            }
            else
            {
                f.DrawLine(m + new Vector2(-0.4f * r, -0.4f * r), m + new Vector2(0.4f * r, 0.4f * r), hinten, b, true);
                f.DrawLine(m + new Vector2(0.4f * r, -0.4f * r), m + new Vector2(-0.4f * r, 0.4f * r), hinten, b, true);
            }
        };
        return z;
    }

    private Zeichenflaeche PfeilZeichnen(M.Pfeil p)
    {
        var z = new Zeichenflaeche();
        var farbe = TafelFarbe(p.Farbe);
        z.Malen = f =>
        {
            var m = f.Size / 2;
            var a = Math.Min(f.Size.X, f.Size.Y) * 0.18f;
            Vector2[] pkt = p.Offen ? [m + new Vector2(-a * 1.4f, -a * 0.7f), m + new Vector2(0, a * 0.7f), m + new Vector2(a * 1.4f, -a * 0.7f)]
                : [m + new Vector2(-a * 0.7f, -a * 1.4f), m + new Vector2(a * 0.7f, 0), m + new Vector2(-a * 0.7f, a * 1.4f)];
            f.DrawPolyline(pkt, farbe, Math.Max(1.5f, a * 0.6f), true);
        };
        return z;
    }

    /// <summary>Liniendiagramm (einfach): Raster, Linie der Werte, Beschriftung erster/letzter Tag.</summary>
    private Zeichenflaeche DiagrammZeichnen(M.LinienDiagramm d)
    {
        var z = new Zeichenflaeche { CustomMinimumSize = new Vector2(0, Px(d.Hoehe)) };
        var linie = TafelFarbe(d.Linie);
        var raster = TafelFarbe("border");
        var schrift = SchriftArt(false);
        var gr = Pt(11);
        var leise = TafelFarbe("muted");
        z.Malen = f =>
        {
            var unten = f.Size.Y - (gr * 1.6f);
            for (var i = 0; i <= 4; i++)
            {
                var y = unten * i / 4f;
                f.DrawLine(new Vector2(0, y), new Vector2(f.Size.X, y), raster, 1);
            }
            if (d.Werte.Count == 0)
            {
                return;
            }
            var hoch = d.Fest ?? Math.Max(1, d.Werte.Max());
            var pkt = d.Werte.Select((w, i) => new Vector2(d.Werte.Count == 1 ? f.Size.X / 2 : f.Size.X * i / (d.Werte.Count - 1), unten - (unten * (float)(w / hoch)))).ToArray();
            if (pkt.Length > 1)
            {
                f.DrawPolyline(pkt, linie, Math.Max(2, Px(2)), true);
            }
            foreach (var p in pkt)
            {
                f.DrawCircle(p, Px(2.5), linie, true, -1, true);
            }
            if (d.Beschriftungen.Count > 0)
            {
                f.DrawString(schrift, new Vector2(0, f.Size.Y - 2), d.Beschriftungen[0], Godot.HorizontalAlignment.Left, -1, gr, leise);
                var letzte = d.Beschriftungen[^1];
                var w = schrift.GetStringSize(letzte, Godot.HorizontalAlignment.Left, -1, gr).X;
                f.DrawString(schrift, new Vector2(f.Size.X - w, f.Size.Y - 2), letzte, Godot.HorizontalAlignment.Left, -1, gr, leise);
            }
        };
        return z;
    }

    private Godot.Control InhaltZeichnen(M.ContentControl cc)
    {
        var halter = new CenterContainer();
        void Fuellen()
        {
            foreach (var k in halter.GetChildren())
            {
                k.QueueFree();
            }
            if (cc.Content is not null && TafelZeichnen(cc.Content) is { } c)
            {
                halter.AddChild(c);
            }
        }
        Fuellen();
        cc.Getauscht += () =>
        {
            if (GodotObject.IsInstanceValid(halter))
            {
                Fuellen();
            }
        };
        return halter;
    }

    /// <summary>Codezeile in Festbreite mit Nummer (Umbruch wie CodeZeile der App).</summary>
    private Zeichenflaeche CodeZeichnen(M.CodeZeile zeile)
    {
        var schrift = SchriftArt(false, true);
        var anteil = schrift.GetStringSize("0000000000", Godot.HorizontalAlignment.Left, -1, 100).X / 10f / 100f;
        var z = new Zeichenflaeche();
        var vorne = TafelFarbe(zeile.NummerPinsel);
        var text = TafelFarbe(zeile.Vordergrund);
        z.HoeheBeiBreite = b => (float)zeile.Messen(b / TafelMassstab, anteil).Hoehe * TafelMassstab;
        z.CustomMinimumSize = new Vector2(0, (float)M.CodeZeile.Hoehe(13 * M.Schrift.Faktor) * TafelMassstab);
        z.Malen = f =>
        {
            zeile.Messen(f.Size.X / TafelMassstab, anteil);
            var gr = (int)MathF.Round((float)zeile.Groesse * TafelMassstab);
            var h = (float)M.CodeZeile.Hoehe(zeile.Groesse) * TafelMassstab;
            f.DrawString(schrift, new Vector2(0, gr), zeile.Nummer, Godot.HorizontalAlignment.Left, -1, gr, vorne);
            for (var i = 0; i < zeile.Umbrochen.Count; i++)
            {
                f.DrawString(schrift, new Vector2((float)zeile.TextAb * TafelMassstab, (i * h) + gr), zeile.Umbrochen[i], Godot.HorizontalAlignment.Left, -1, gr, text);
            }
        };
        return z;
    }

    private OptionButton AuswahlZeichnen(M.ComboBox cb)
    {
        var o = new OptionButton { Disabled = !cb.IsEnabled };
        foreach (var eintrag in cb.ItemsSource)
        {
            o.AddItem(eintrag);
        }
        o.Selected = cb.SelectedIndex;
        o.AddThemeFontSizeOverride("font_size", Pt(14));
        o.ItemSelected += i =>
        {
            cb.Waehlen((int)i);
            TafelBedient();
        };
        return o;
    }

    private ScrollContainer RolleZeichnen(M.ScrollViewer sv)
    {
        var r = new ScrollContainer
        {
            HorizontalScrollMode = sv.HorizontalScrollBarVisibility == M.ScrollBarVisibility.Disabled ? ScrollContainer.ScrollMode.Disabled : ScrollContainer.ScrollMode.Auto,
            VerticalScrollMode = sv.VerticalScrollBarVisibility == M.ScrollBarVisibility.Disabled ? ScrollContainer.ScrollMode.Disabled : ScrollContainer.ScrollMode.Auto,
        };
        LeisteStil(r);
        if (sv.Content is not null && TafelZeichnen(sv.Content) is { } c)
        {
            r.AddChild(c);
            // senkrecht nicht rollen: die Hoehe des Inhalts gilt
            r.Ready += () => r.CustomMinimumSize = new Vector2(0, c.GetCombinedMinimumSize().Y + Px(4));
        }
        return r;
    }

    /// <summary>
    /// Scrollleisten wie App.axaml (A 0.15.0, Python 0.63.2): 6 breit, runde Enden (3), keine Pfeilknoepfe, Spur
    /// Pinsel.scrollbar, Griff Pinsel.accent (auch unter der Maus und beim Ziehen gleich).
    /// </summary>
    private void LeisteStil(ScrollContainer r)
    {
        var breite = Px(6);
        StyleBoxFlat Stil(string farbe)
        {
            var st = new StyleBoxFlat { BgColor = TafelFarbe(farbe) };
            st.SetCornerRadiusAll((int)MathF.Round(Px(3)));
            st.ContentMarginLeft = st.ContentMarginRight = breite / 2;
            return st;
        }
        foreach (var leiste in new ScrollBar[] { r.GetVScrollBar(), r.GetHScrollBar() })
        {
            leiste.AddThemeStyleboxOverride("scroll", Stil("scrollbar"));
            leiste.AddThemeStyleboxOverride("scroll_focus", Stil("scrollbar"));
            leiste.AddThemeStyleboxOverride("grabber", Stil("accent"));
            leiste.AddThemeStyleboxOverride("grabber_highlight", Stil("accent"));
            leiste.AddThemeStyleboxOverride("grabber_pressed", Stil("accent"));
            var leer = new ImageTexture();
            foreach (var name in new[] { "increment", "increment_highlight", "increment_pressed", "decrement", "decrement_highlight", "decrement_pressed" })
            {
                leiste.AddThemeIconOverride(name, leer);
            }
            leiste.CustomMinimumSize = new Vector2(breite, breite);
        }
    }
}
