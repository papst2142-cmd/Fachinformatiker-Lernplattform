using Godot;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotLernen;

/// <summary>
/// Eine Engine U6 (Teil GU): liest einen Godot-Baum fuer die Layoutpruefung (<see cref="LayoutRegeln"/>): je sichtbarem Baustein Art,
/// Lage im Fenster (<c>GetGlobalRect</c>), Text mit den Zeilenumbruechen, wie Godot sie wirklich setzt (TextServer mit denselben
/// Bruchregeln wie das Label, RichTextLabel ueber <c>GetLineRange</c>), naechste Karte (Kasten mit gefuelltem Hintergrund, ohne
/// ihren Rand), sichtbarer Bereich des naechsten ScrollContainer und Name fuer den Bildschirmleser. Nur lesen, aendert nichts.
/// </summary>
internal static class LayoutSammler
{
    public static List<LayoutTeil> Sammeln(Control wurzel)
    {
        var teile = new List<LayoutTeil>();
        Besuchen(wurzel, teile);
        return teile;
    }

    private static void Besuchen(Node n, List<LayoutTeil> teile)
    {
        if (n is CanvasItem { Visible: false })
        {
            return;
        }
        if (n is Control c && c.IsVisibleInTree() && c.Size.X > 0)
        {
            Lesen(c, teile);
        }
        foreach (var k in n.GetChildren())
        {
            // Teile, die Godot selbst in Bausteine haengt (Leisten des ScrollContainer, Popup der OptionButton), liest Lesen()
            if (n is ScrollContainer && k is ScrollBar)
            {
                continue;
            }
            Besuchen(k, teile);
        }
    }

    private static void Lesen(Control c, List<LayoutTeil> teile)
    {
        var lage = Rechteck(c.GetGlobalRect());
        var kasten = Kasten(c);
        var roll = Rollbereich(c);
        var waagrecht = WaagrechtRollbar(c);
        var bedienbar = c.FocusMode != Control.FocusModeEnum.None && c is not ScrollContainer
            && !(c is BaseButton { Disabled: true }) && c.Size.Y > 0;
        var name = Beschreibung(c);
        switch (c)
        {
            case Label l when l.Text.Length > 0:
                teile.Add(new LayoutTeil(LayoutArt.Text, name, lage, l.Text, l.AutowrapMode != TextServer.AutowrapMode.Off,
                    Umbrueche(l.Text, l.GetThemeFont("font"), l.GetThemeFontSize("font_size"), Innen(l, "normal"), l.AutowrapMode),
                    TextBreiteLabel(l), kasten, roll, waagrecht));
                break;
            case RichTextLabel r when r.GetParsedText().Length > 0:
                teile.Add(new LayoutTeil(LayoutArt.Text, name, lage, r.GetParsedText(), r.AutowrapMode != TextServer.AutowrapMode.Off,
                    UmbruecheRich(r), r.FitContent ? 0 : r.GetContentWidth(), kasten, roll, waagrecht));
                break;
            case LineEdit le:
                teile.Add(new LayoutTeil(LayoutArt.Feld, name, lage, le.Text, Kasten: kasten, Rollbereich: roll, WaagrechtRollbar: waagrecht,
                    Bedienbar: bedienbar, Barrierename: le.AccessibilityName.Length > 0 ? le.AccessibilityName : le.PlaceholderText, NurLesen: !le.Editable));
                break;
            case TextEdit te:
                teile.Add(new LayoutTeil(LayoutArt.Feld, name, lage, te.Text, Kasten: kasten, Rollbereich: roll, WaagrechtRollbar: waagrecht,
                    Bedienbar: bedienbar, Barrierename: te.AccessibilityName.Length > 0 ? te.AccessibilityName : te.PlaceholderText, NurLesen: !te.Editable));
                break;
            case Button b:
                teile.Add(new LayoutTeil(LayoutArt.Knopf, name, lage, b.Text, Kasten: kasten, Rollbereich: roll, WaagrechtRollbar: waagrecht,
                    Bedienbar: bedienbar, Barrierename: b.AccessibilityName.Length > 0 ? b.AccessibilityName : b.Text));
                if (b.Text.Length > 0)
                {
                    // Beschriftung im Knopf wie ein Text der App (dort ein TextBlock im Knopf): Platz = Knopf ohne Innenrand und Symbol
                    var innen = Innen(b, "normal") - (b.Icon is { } sym && !b.ExpandIcon ? sym.GetWidth() + b.GetThemeConstant("h_separation") : 0);
                    var schrift = b.GetThemeFont("font");
                    var groesse = b.GetThemeFontSize("font_size");
                    var umbruch = b.AutowrapMode != TextServer.AutowrapMode.Off;
                    var breit = schrift.GetStringSize(b.Text, HorizontalAlignment.Left, -1, groesse).X;
                    teile.Add(new LayoutTeil(LayoutArt.Text, name + " Beschriftung", lage with { B = MathF.Max(0, innen), X = lage.X + Links(b, "normal") },
                        b.Text, umbruch, umbruch ? Umbrueche(b.Text, schrift, groesse, innen, b.AutowrapMode) : [],
                        b.ClipText || b.TextOverrunBehavior != TextServer.OverrunBehavior.NoTrimming ? breit : 0, kasten, roll, waagrecht));
                }
                break;
            case BaseButton bb:
                teile.Add(new LayoutTeil(LayoutArt.Knopf, name, lage, Kasten: kasten, Rollbereich: roll, WaagrechtRollbar: waagrecht,
                    Bedienbar: bedienbar, Barrierename: bb.AccessibilityName));
                break;
            case ScrollContainer s:
                foreach (ScrollBar leiste in new ScrollBar[] { s.GetVScrollBar(), s.GetHScrollBar() })
                {
                    if (leiste.IsVisibleInTree() && leiste.Size.X > 0 && leiste.Size.Y > 0)
                    {
                        teile.Add(new LayoutTeil(leiste is VScrollBar ? LayoutArt.LeisteSenkrecht : LayoutArt.LeisteWaagrecht, Beschreibung(s) + " Leiste",
                            Rechteck(leiste.GetGlobalRect()), Rollbereich: Rechteck(s.GetGlobalRect()),
                            Leistenknoepfe: Pfeile(leiste)));
                    }
                }
                break;
            default:
                if (c.GetChildCount() == 0 && c.GetType() != typeof(Control) && c.Size.Y > 0)
                {
                    teile.Add(new LayoutTeil(LayoutArt.Sonst, name, lage, Kasten: kasten, Rollbereich: roll, WaagrechtRollbar: waagrecht,
                        Bedienbar: bedienbar, Barrierename: c.AccessibilityName));
                }
                else if (bedienbar)
                {
                    teile.Add(new LayoutTeil(LayoutArt.Sonst, name, lage, Rollbereich: roll, Bedienbar: true, Barrierename: c.AccessibilityName));
                }
                break;
        }
    }

    /// <summary>Godot-Leisten haben Pfeilknoepfe nur mit Symbol increment/decrement im Stil (Vorgabe: leer).</summary>
    private static bool Pfeile(ScrollBar leiste) =>
        new[] { "increment", "decrement" }.Any(s => leiste.HasThemeIcon(s) && leiste.GetThemeIcon(s) is { } i && i.GetWidth() > 0 && i.GetHeight() > 0);

    private static LayoutRechteck Rechteck(Rect2 r) => new(r.Position.X, r.Position.Y, r.Size.X, r.Size.Y);

    private static float Links(Control c, string stil) => c.GetThemeStylebox(stil) is { } s ? s.GetMargin(Side.Left) : 0;

    /// <summary>Breite fuer den Text: Baustein ohne Innenrand seines Stils.</summary>
    private static float Innen(Control c, string stil) =>
        c.Size.X - (c.GetThemeStylebox(stil) is { } s ? s.GetMargin(Side.Left) + s.GetMargin(Side.Right) : 0);

    private static float TextBreiteLabel(Label l) =>
        l.AutowrapMode == TextServer.AutowrapMode.Off && (l.ClipText || l.TextOverrunBehavior != TextServer.OverrunBehavior.NoTrimming)
            ? l.GetThemeFont("font").GetStringSize(l.Text, HorizontalAlignment.Left, -1, l.GetThemeFontSize("font_size")).X
                + (l.GetThemeStylebox("normal") is { } s ? s.GetMargin(Side.Left) + s.GetMargin(Side.Right) : 0)
            : 0;

    /// <summary>Stellen, an denen eine neue Zeile beginnt, mit denselben Bruchregeln wie Label (label.cpp, autowrap).</summary>
    private static int[] Umbrueche(string text, Font schrift, int groesse, float breite, TextServer.AutowrapMode art)
    {
        if (art == TextServer.AutowrapMode.Off || breite <= 0)
        {
            return [];
        }
        var flags = TextServer.LineBreakFlag.Mandatory | TextServer.LineBreakFlag.TrimStartEdgeSpaces | TextServer.LineBreakFlag.TrimEndEdgeSpaces | art switch
        {
            TextServer.AutowrapMode.Arbitrary => TextServer.LineBreakFlag.GraphemeBound,
            TextServer.AutowrapMode.Word => TextServer.LineBreakFlag.WordBound,
            _ => TextServer.LineBreakFlag.WordBound | TextServer.LineBreakFlag.Adaptive,
        };
        var ts = TextServerManager.GetPrimaryInterface();
        var rid = ts.CreateShapedText();
        try
        {
            ts.ShapedTextAddString(rid, text, schrift.GetRids(), groesse);
            var paare = ts.ShapedTextGetLineBreaks(rid, breite, 0, flags);
            var stellen = new List<int>();
            for (var i = 2; i + 1 < paare.Length; i += 2)
            {
                stellen.Add(paare[i]);
            }
            return [.. stellen];
        }
        finally
        {
            ts.FreeRid(rid);
        }
    }

    private static int[] UmbruecheRich(RichTextLabel r)
    {
        var stellen = new List<int>();
        for (var i = 1; i < r.GetLineCount(); i++)
        {
            stellen.Add(r.GetLineRange(i).X);
        }
        return [.. stellen];
    }

    /// <summary>Naechste Karte: PanelContainer/Panel mit gefuelltem Hintergrund, Inneres ohne Rand (wie Border "karte" der App).</summary>
    private static LayoutRechteck? Kasten(Control c)
    {
        for (var n = c.GetParent(); n is not null; n = n.GetParent())
        {
            if (n is ScrollContainer)
            {
                return null;   // ein verschiebbarer Bereich zaehlt wie das Fenster (App: AusDemKasten)
            }
            if (n is PanelContainer or Panel && n is Control k && k.GetThemeStylebox("panel") is StyleBoxFlat { BgColor.A: > 0 } stil)
            {
                var r = k.GetGlobalRect();
                return new LayoutRechteck(r.Position.X + stil.BorderWidthLeft, r.Position.Y, r.Size.X - stil.BorderWidthLeft - stil.BorderWidthRight, r.Size.Y);
            }
        }
        return null;
    }

    private static LayoutRechteck? Rollbereich(Control c)
    {
        for (var n = c.GetParent(); n is not null; n = n.GetParent())
        {
            if (n is ScrollContainer s)
            {
                return Rechteck(s.GetGlobalRect());
            }
        }
        return null;
    }

    private static bool WaagrechtRollbar(Control c)
    {
        for (var n = c.GetParent(); n is not null; n = n.GetParent())
        {
            if (n is ScrollContainer { HorizontalScrollMode: not ScrollContainer.ScrollMode.Disabled })
            {
                return true;
            }
        }
        return false;
    }

    private static string Beschreibung(Control c) => c switch
    {
        Label l => "Text \"" + Kurz(l.Text) + "\"",
        RichTextLabel r => "Text \"" + Kurz(r.GetParsedText()) + "\"",
        Button { Text.Length: > 0 } b => c.GetType().Name + " \"" + Kurz(b.Text) + "\"",
        _ => c.GetType().Name + (c.AccessibilityName.Length > 0 ? " \"" + Kurz(c.AccessibilityName) + "\"" : ""),
    };

    private static string Kurz(string t) => t.Length <= 40 ? t : t[..40] + "…";
}
