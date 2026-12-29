using Godot;
using Lernplattform.GodotTeil;
using N = System.Numerics;

namespace Lernplattform.GodotSpiel;

/// <summary>
/// Phase 2, Teil P2-B3 (Weisung GP-59): die Karte der Stadt im Godot-Spiel, gezeichnet aus <see cref="KarteModell"/> (gleiche Formen,
/// Farben und Reihenfolge wie <c>StadtKarteBild</c> der App). Das Spiel-Handy (P2-C2) setzt das Bild in seinen Reiter „Karte“
/// (<see cref="KarteBildErzeugen"/>); Antippen eines Orts meldet seine Kennung, nach dem Schliessen des Handys geht die Figur los
/// (<see cref="KarteModell.Ausfuehren"/>). Kein eigenes Steuerelement mit Skript: gezeichnet wird im Draw-Signal eines Control.
/// </summary>
public partial class Haupt
{
    private Font? _karteFett;

    /// <summary>Fette Schrift der Karte (wie die Tafel Roboto Bold, sonst die Schrift von Godot).</summary>
    private Font KarteSchrift() =>
        _karteFett ??= ResourceLoader.Exists("res://schrift/Roboto-Bold.ttf") ? GD.Load<FontFile>("res://schrift/Roboto-Bold.ttf") : ThemeDB.FallbackFont;

    private static Color KarteFarbe(KarteModell.Farbe f) => Color.Color8(f.R, f.G, f.B, f.A);

    /// <summary>Ring „Du“ eines Kartenbilds neu zeichnen (nach dem Oeffnen des Handys, die Figur kann woanders stehen).</summary>
    private static void KarteDuNeu(Control? bild)
    {
        if (bild is not null && GodotObject.IsInstanceValid(bild) && bild.GetNodeOrNull<Control>("Du") is { } du)
        {
            du.QueueRedraw();
        }
    }

    /// <summary>
    /// Kartenbild fuer <paramref name="breite"/> Punkte (Hoehe aus der Stadt), <paramref name="schrift"/> = Schriftfaktor der App,
    /// <paramref name="punkt"/> = Bildpunkte je Punkt (Handy/PC). <paramref name="gewaehlt"/> bekommt die Kennung des angetippten Orts,
    /// <paramref name="gedrueckt"/> schon beim Druecken (Weg vorab rechnen, wie die App).
    /// </summary>
    /// <remarks>
    /// A 1.67.10 (Weisung GU-45bv Punkt 9): <paramref name="grund"/> = Farbe der Flaeche, auf der das Bild liegt (sie fuellt die runden
    /// Ecken des eigenen Bilds der Stadt, so wie sie vorher durchschienen). Die Stadt (Strassen, Haeuser, Marken) und der Ring „Du“ sind zwei Ebenen. Der Ring liest
    /// die Stelle der Figur bei jedem Zeichnen aus <paramref name="jetzt"/> (ohne Angabe aus <paramref name="m"/>), so bleibt das
    /// Bild der Stadt beim naechsten Oeffnen des Handys stehen und nur der Ring wird neu gezeichnet (<see cref="KarteDuNeu"/>).
    /// </remarks>
    public Control KarteBildErzeugen(KarteModell m, float breite, float schrift, float punkt, Color grund, Action<string> gewaehlt,
        Action<string>? gedrueckt = null, Func<KarteModell>? jetzt = null)
    {
        var bild = new Control
        {
            CustomMinimumSize = new Vector2(breite, m.Hoehe(breite)) * punkt,
            ClipContents = true,
            MouseDefaultCursorShape = Control.CursorShape.PointingHand,
            // A 1.59.1 (P12-866): Pass statt Stop: Druck und Ziehen gehen weiter an die Rolle des Spiel-Handys (Wischen scrollt)
            MouseFilter = Control.MouseFilterEnum.Pass,
            TooltipText = "",
        };
        bild.SetMeta("vorlesen", m.BildName);
        var formen = m.Zeichnung(breite, schrift);
        formen.RemoveRange(formen.Count - KarteModell.DuAnzahl, KarteModell.DuAnzahl);
        // A 1.67.10 (Weisung GU-45bv Punkt 9): die Stadt (82 Linienzuege, ueber 800 runde Ecken als Kreise, Flaechen, Schilder)
        // zeichnet Godot einmal in ein eigenes Bild (SubViewport, Godots Weg fuer "einmal zeichnen, oft zeigen"); jedes Bild danach
        // zeigt nur noch dieses Bild. Bis A 1.67.9 gingen alle Formen in jedem Bild an die Grafikkarte, solange der Reiter offen war
        // (im Container jedes Bild etwa 35 ms laenger, am Lenovo Bilder bis 147 ms).
        var px = new Vector2I((int)MathF.Ceiling(bild.CustomMinimumSize.X), (int)MathF.Ceiling(bild.CustomMinimumSize.Y));
        var leinwand = new SubViewport
        {
            Size = new Vector2I(Math.Max(1, px.X), Math.Max(1, px.Y)),
            Disable3D = true,
            RenderTargetUpdateMode = SubViewport.UpdateMode.Once,
            GuiDisableInput = true,
        };
        var stadt = new Control { MouseFilter = Control.MouseFilterEnum.Ignore };
        stadt.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        // erst die Flaeche darunter (in den runden Ecken sichtbar), dann die Stadt: dasselbe Bild wie vorher direkt auf dem Geraet,
        // ohne Durchsichtigkeit (kein eigener Shader fuer das Mischen noetig)
        stadt.Draw += () =>
        {
            stadt.DrawRect(new Rect2(Vector2.Zero, leinwand.Size), grund);
            KarteZeichnen(stadt, formen, schrift, punkt);
        };
        leinwand.AddChild(stadt);
        bild.AddChild(leinwand);
        bild.Draw += () => bild.DrawTexture(leinwand.GetTexture(), Vector2.Zero);
        var du = new Control { MouseFilter = Control.MouseFilterEnum.Ignore, Name = "Du" };
        du.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        du.Draw += () => KarteZeichnen(du, (jetzt?.Invoke() ?? m).DuFormen(breite, schrift), schrift, punkt);
        bild.AddChild(du);
        Vector2? druck = null;
        // A 1.59.1 (P12-866): je System nur eine Eingabeart (Android meldet jeden Finger zusaetzlich als Maus, wie Haupt.Spiel.cs)
        var handy = FingerWieHandy;
        bild.GuiInput += e =>
        {
            var (an, aus, stelle) = e switch
            {
                InputEventMouseButton { ButtonIndex: MouseButton.Left } b when !handy => (b.Pressed, !b.Pressed, b.Position),
                InputEventScreenTouch t when handy => (t.Pressed, !t.Pressed, t.Position),
                _ => (false, false, Vector2.Zero),
            };
            if (!an && !aus)
            {
                return;
            }
            var p = stelle / punkt;
            // Bewegung auf dem Bildschirm: die Rolle schiebt das Bild unter dem Finger mit, im Bild selbst bliebe der Punkt fast gleich
            var schirm = bild.GetGlobalTransformWithCanvas() * stelle / punkt;
            if (an)
            {
                druck = schirm;
                if (gedrueckt is not null && m.Treffer(new N.Vector2(p.X, p.Y), breite, schrift) is { } id)
                {
                    gedrueckt(id);
                }
            }
            else if (aus)
            {
                // nur ein Tipp (kein Wischen der Rolle): wenig Bewegung zwischen Druecken und Loslassen, wie die App
                if (druck is { } d && KarteModell.IstTipp(schirm.X - d.X, schirm.Y - d.Y) && m.Treffer(new N.Vector2(p.X, p.Y), breite, schrift) is { } id)
                {
                    gewaehlt(id);
                    bild.AcceptEvent();
                }
                druck = null;
            }
        };
        return bild;
    }

    private void KarteZeichnen(Control c, List<KarteModell.Form> formen, float schrift, float punkt)
    {
        var font = KarteSchrift();
        Vector2 P(N.Vector2 v) => new(v.X * punkt, v.Y * punkt);
        foreach (var f in formen)
        {
            var fuell = f.Fuellung is { } fu ? KarteFarbe(fu) : (Color?)null;
            var rand = f.Rand is { } ra ? KarteFarbe(ra) : (Color?)null;
            switch (f.Art)
            {
                case KarteModell.Art.Rechteck:
                {
                    var r = new Rect2(P(f.Punkte[0]), P(f.Punkte[1]) - P(f.Punkte[0])).Abs();
                    if (f.Rund > 0)
                    {
                        var box = new StyleBoxFlat { BgColor = fuell ?? Colors.Transparent, AntiAliasing = true };
                        box.SetCornerRadiusAll((int)MathF.Round(f.Rund * punkt));
                        c.DrawStyleBox(box, r);
                    }
                    else
                    {
                        if (fuell is { } ff)
                        {
                            c.DrawRect(r, ff);
                        }
                        if (rand is { } rr)
                        {
                            c.DrawRect(r, rr, false, f.Breite * punkt);
                        }
                    }
                    break;
                }
                case KarteModell.Art.Flaeche:
                {
                    if (f.Punkte.Length < 3)
                    {
                        break;
                    }
                    var p = f.Punkte.Select(P).ToArray();
                    if (fuell is { } ff && Geometry2D.TriangulatePolygon(p).Length > 0)
                    {
                        c.DrawColoredPolygon(p, ff);
                    }
                    if (rand is { } rr)
                    {
                        c.DrawPolyline([.. p, p[0]], rr, f.Breite * punkt, true);
                    }
                    break;
                }
                case KarteModell.Art.Linie:
                {
                    if (f.Punkte.Length < 2 || rand is not { } rr)
                    {
                        break;
                    }
                    var p = f.Punkte.Select(P).ToArray();
                    var b = f.Breite * punkt;
                    c.DrawPolyline(p, rr, b, true);
                    // runde Enden und Ecken wie PenLineCap.Round/PenLineJoin.Round der App
                    foreach (var q in p)
                    {
                        c.DrawCircle(q, b / 2, rr, true, -1, true);
                    }
                    break;
                }
                case KarteModell.Art.Rahmen:
                {
                    var r = new Rect2(P(f.Punkte[0]), P(f.Punkte[1]) - P(f.Punkte[0])).Abs();
                    if (fuell is { } ff)
                    {
                        c.DrawRect(r, ff);
                    }
                    if (rand is { } rr)
                    {
                        var b = f.Breite * punkt;
                        // Striche 4, Luecken 3 (mal Breite) wie DashStyle([4, 3]) der App
                        var ecken = new[] { r.Position, new Vector2(r.End.X, r.Position.Y), r.End, new Vector2(r.Position.X, r.End.Y) };
                        for (var i = 0; i < 4; i++)
                        {
                            Gestrichelt(c, ecken[i], ecken[(i + 1) % 4], rr, b);
                        }
                    }
                    break;
                }
                case KarteModell.Art.Kreis:
                {
                    var m = P(f.Punkte[0]);
                    var r = f.Radius * punkt;
                    if (fuell is { } ff)
                    {
                        c.DrawCircle(m, r, ff, true, -1, true);
                    }
                    if (rand is { } rr)
                    {
                        c.DrawArc(m, r, 0, Mathf.Tau, 64, rr, f.Breite * punkt, true);
                    }
                    break;
                }
                case KarteModell.Art.TextMitte:
                {
                    var g = Math.Max(1, (int)MathF.Round(f.Groesse * punkt));
                    var groesse = font.GetStringSize(f.Text, HorizontalAlignment.Left, -1, g);
                    var m = P(f.Punkte[0]);
                    var hoehe = font.GetHeight(g);
                    c.DrawString(font, new Vector2(m.X - (groesse.X / 2), m.Y - (hoehe / 2) + font.GetAscent(g)), f.Text,
                        HorizontalAlignment.Left, -1, g, fuell ?? Colors.White);
                    break;
                }
                case KarteModell.Art.Schild:
                {
                    var g = Math.Max(1, (int)MathF.Round(f.Groesse * punkt));
                    var groesse = font.GetStringSize(f.Text, HorizontalAlignment.Left, -1, g);
                    var hoehe = font.GetHeight(g);
                    var s = schrift * punkt;
                    var unten = P(f.Punkte[0]);
                    var kasten = new Rect2(unten.X - (groesse.X / 2) - (5 * s), unten.Y - hoehe - (5 * s), groesse.X + (10 * s), hoehe + (2 * s));
                    var box = new StyleBoxFlat { BgColor = fuell ?? Colors.White, AntiAliasing = true };
                    box.SetCornerRadiusAll((int)MathF.Round(f.Rund * punkt));
                    c.DrawStyleBox(box, kasten);
                    c.DrawString(font, new Vector2(kasten.Position.X + (5 * s), kasten.Position.Y + s + font.GetAscent(g)), f.Text,
                        HorizontalAlignment.Left, -1, g, rand ?? Colors.Black);
                    break;
                }
            }
        }
    }

    /// <summary>
    /// Legende unter der Karte wie <c>SpielSeite.Legende</c> der App: Zeichen (18 Punkte mal Schrift, Ring 3 fuer „Du“, gruenes „H“,
    /// lila „!“, mit Stadtteilen ein Rahmen 22 x 16 mit Rand 2), 6 Punkte bis zum Text (Groesse „Klein“ = 12), 14 Punkte bis zum naechsten
    /// Teil, Zeilenabstand 4. <paramref name="text"/> = Textfarbe der Farbwelt, <paramref name="schriftArt"/> = Schrift der Tafel.
    /// </summary>
    public Control KarteLegendeErzeugen(KarteModell m, float schrift, float punkt, Color text, Font? schriftArt = null)
    {
        var fluss = new HFlowContainer();
        fluss.AddThemeConstantOverride("h_separation", (int)MathF.Round(14 * punkt));
        fluss.AddThemeConstantOverride("v_separation", (int)MathF.Round(4 * punkt));
        foreach (var (zeichen, wort) in m.Legende)
        {
            var teil = new HBoxContainer();
            teil.AddThemeConstantOverride("separation", (int)MathF.Round(6 * punkt));
            var rahmen = zeichen == "rahmen";
            var groesse = rahmen ? new Vector2(22, 16) * schrift * punkt : new Vector2(18, 18) * schrift * punkt;
            var bild = new Control { CustomMinimumSize = groesse, SizeFlagsVertical = Control.SizeFlags.ShrinkCenter, MouseFilter = Control.MouseFilterEnum.Ignore };
            bild.Draw += () => LegendeZeichen(bild, zeichen, schrift, punkt);
            teil.AddChild(bild);
            var l = new Label { Text = wort, VerticalAlignment = VerticalAlignment.Center, SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };
            if (schriftArt is not null)
            {
                l.AddThemeFontOverride("font", schriftArt);
            }
            l.AddThemeFontSizeOverride("font_size", Math.Max(1, (int)MathF.Round(12 * schrift * punkt)));
            l.AddThemeColorOverride("font_color", text);
            teil.AddChild(l);
            fluss.AddChild(teil);
        }
        return fluss;
    }

    private void LegendeZeichen(Control c, string zeichen, float schrift, float punkt)
    {
        var g = c.Size;
        if (zeichen == "rahmen")
        {
            var b = 2 * punkt;
            c.DrawRect(new Rect2(Vector2.Zero, g), KarteFarbe(KarteModell.Gras));
            c.DrawRect(new Rect2(new Vector2(b / 2, b / 2), g - new Vector2(b, b)), KarteFarbe(KarteModell.Bereich), false, b);
            return;
        }
        var m = g / 2;
        var r = MathF.Min(g.X, g.Y) / 2;
        if (zeichen == "du")
        {
            // Rand 3 innen am Kreis wie Border mit BorderThickness 3 und CornerRadius 999
            var w = 3 * punkt;
            c.DrawArc(m, r - (w / 2), 0, Mathf.Tau, 64, KarteFarbe(KarteModell.Cyan), w, true);
            return;
        }
        c.DrawCircle(m, r, KarteFarbe(zeichen == "H" ? KarteModell.HaltGruen : KarteModell.Lila), true, -1, true);
        var font = KarteSchrift();
        var gr = Math.Max(1, (int)MathF.Round(11 * schrift * punkt));
        var t = font.GetStringSize(zeichen, HorizontalAlignment.Left, -1, gr);
        c.DrawString(font, new Vector2(m.X - (t.X / 2), m.Y - (font.GetHeight(gr) / 2) + font.GetAscent(gr)), zeichen, HorizontalAlignment.Left, -1, gr, Colors.White);
    }

    private static void Gestrichelt(Control c, Vector2 a, Vector2 b, Color farbe, float breite)
    {
        var laenge = a.DistanceTo(b);
        if (laenge < 1e-3f)
        {
            return;
        }
        var richtung = (b - a) / laenge;
        for (var t = 0f; t < laenge; t += 7 * breite)
        {
            c.DrawLine(a + (richtung * t), a + (richtung * MathF.Min(laenge, t + (4 * breite))), farbe, breite, true);
        }
    }
}
