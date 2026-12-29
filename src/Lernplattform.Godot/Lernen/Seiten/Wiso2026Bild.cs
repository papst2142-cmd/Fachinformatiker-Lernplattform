using System.Globalization;
using Godot;
using Lernplattform.Core.Design;
using Lernplattform.Core.Pruefung.Wiso2026;

namespace Lernplattform.GodotLernen.Seiten;

/// <summary>
/// U3 (GU 73): das Bild eines WiSo-Satzes wie Views/Wiso2026Bild der App (Weisung L-10 Frage 5 a, L-17), nur aus Formen gezeichnet:
/// Balken mit Werten und Gruppen, Organigramm mit Linien- und Stabsstellen (ab 600 x Schriftfaktor in Spalten, schmaler als Baum),
/// Sicherheitszeichen aus Form und Farbe mit einem selbst gezeichneten Bildzeichen (keine fremde Grafik).
/// </summary>
internal static partial class Wiso2026Bild
{
    /// <summary>Feste Farben der Sicherheitszeichen (nach Farbe, nicht nach Farbwelt).</summary>
    private static readonly Dictionary<string, Color> Zeichenfarben = new(StringComparer.Ordinal)
    {
        ["blau"] = Color.FromHtml("#005387"),
        ["rot"] = Color.FromHtml("#C1121C"),
        ["gelb"] = Color.FromHtml("#F9A800"),
        ["gruen"] = Color.FromHtml("#237F52"),
    };

    private static readonly string[] Gruppenfarben = ["accent", "pink", "cyan"];

    /// <summary>Ab dieser Breite steht das Organigramm in Spalten, schmaler als Baum untereinander (kein Wort wird getrennt).</summary>
    public const float OrganigrammSpaltenAb = 600;

    public static Control Zeichnen(Palette p, WisoBild bild) => bild.Art switch
    {
        WisoBild.ArtBalken => Balken(p, bild),
        WisoBild.ArtOrganigramm => OrganigrammPassend(p, bild),
        _ => Zeichen(p, bild),
    };

    private static string Zahl(double w) => w.ToString("#,##0.##", CultureInfo.GetCultureInfo("de-DE"));

    private static Color F(Palette p, string n) => AppStil.F(p, n);

    private static ColorRect Flaeche(Color farbe, float breite, float hoehe) =>
        new() { Color = farbe, CustomMinimumSize = new Vector2(breite, hoehe), MouseFilter = Control.MouseFilterEnum.Ignore };

    private static Control Balken(Palette p, WisoBild bild)
    {
        const float hoehe = 200;
        var groesster = bild.Balken.SelectMany(b => b.Werte).DefaultIfEmpty(1).Max();
        var reihe = new HBoxContainer();
        reihe.AddThemeConstantOverride("separation", 0);
        foreach (var b in bild.Balken)
        {
            var saeulen = new HBoxContainer { CustomMinimumSize = new Vector2(0, hoehe + 24), SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter };
            saeulen.AddThemeConstantOverride("separation", 4);
            for (var g = 0; g < b.Werte.Count; g++)
            {
                var w = b.Werte[g];
                var saeule = AppStil.Stapel(2);
                saeule.SizeFlagsVertical = Control.SizeFlags.ShrinkEnd;
                var wert = AppStil.Text(Zahl(w), AppStil.Winzig, false, F(p, "text"));
                wert.AutowrapMode = TextServer.AutowrapMode.Off;
                wert.HorizontalAlignment = HorizontalAlignment.Center;
                saeule.AddChild(wert);
                var kasten = new PanelContainer
                {
                    CustomMinimumSize = new Vector2(b.Werte.Count > 1 ? 26 : 40, (float)Math.Max(2, hoehe * w / groesster)),
                    SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter,
                };
                var stil = new StyleBoxFlat { BgColor = F(p, Gruppenfarben[g % Gruppenfarben.Length]), CornerRadiusTopLeft = 4, CornerRadiusTopRight = 4 };
                kasten.AddThemeStyleboxOverride("panel", stil);
                saeule.AddChild(kasten);
                saeulen.AddChild(saeule);
            }
            var spalte = AppStil.Stapel(4);
            spalte.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            spalte.AddChild(saeulen);
            spalte.AddChild(Flaeche(F(p, "border_hi"), 0, 1));
            var name = new LernText(b.Name, AppStil.Klein, false, F(p, "text_soft")) { HorizontalAlignment = HorizontalAlignment.Center };
            spalte.AddChild(name);
            reihe.AddChild(spalte);
        }
        var alles = AppStil.Stapel(10);
        alles.AddChild(AppStil.Text("Angaben in " + bild.Einheit, AppStil.Klein, false, F(p, "muted")));
        alles.AddChild(reihe);
        if (bild.Gruppen.Count > 0)
        {
            var legende = AppStil.Umbruch(16, 0);
            for (var g = 0; g < bild.Gruppen.Count; g++)
            {
                var eintrag = new HBoxContainer();
                eintrag.AddThemeConstantOverride("separation", 6);
                var punkt = new PanelContainer { CustomMinimumSize = new Vector2(14, 14), SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };
                punkt.AddThemeStyleboxOverride("panel", AppStil.Kasten(F(p, Gruppenfarben[g % Gruppenfarben.Length]), Colors.Transparent, 0, 3, 0, 0));
                eintrag.AddChild(punkt);
                var gruppe = AppStil.Text(bild.Gruppen[g], AppStil.Klein, false, F(p, "text_soft"));
                gruppe.AutowrapMode = TextServer.AutowrapMode.Off;
                eintrag.AddChild(gruppe);
                legende.AddChild(eintrag);
            }
            alles.AddChild(legende);
        }
        return alles;
    }

    private static PanelContainer Stelle(Palette p, string text, bool stab)
    {
        var k = new PanelContainer { SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter };
        k.AddThemeStyleboxOverride("panel", AppStil.Kasten(F(p, "card_alt"), F(p, stab ? "pink" : "accent"), 2, stab ? 14 : 6, 10, 6));
        var t = new LernText(text, AppStil.Klein, true, F(p, "text")) { HorizontalAlignment = HorizontalAlignment.Center };
        k.AddChild(t);
        return k;
    }

    private static ColorRect Linie(Palette p, float breite, float hoehe)
    {
        var l = Flaeche(F(p, "border_hi"), breite, hoehe);
        l.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter;
        return l;
    }

    private static Control OrganigrammPassend(Palette p, WisoBild bild)
    {
        var breit = Organigramm(p, bild);
        var schmal = OrganigrammSchmal(p, bild);
        var huelle = new VBoxContainer();
        huelle.AddChild(breit);
        huelle.AddChild(schmal);
        void Waehlen()
        {
            var w = huelle.Size.X >= OrganigrammSpaltenAb * AppStil.Faktor;
            breit.Visible = w;
            schmal.Visible = !w;
        }
        huelle.Resized += () => Callable.From(Waehlen).CallDeferred();
        schmal.Visible = false;
        return huelle;
    }

    private static Control OrganigrammSchmal(Palette p, WisoBild bild)
    {
        var spitze = bild.Knoten.Single(k => k.Ueber is null);
        var liste = AppStil.Stapel(6);
        void Ebene(WisoKnoten k, int tiefe)
        {
            var stelle = Stelle(p, k.Text, k.Stab);
            stelle.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin;
            var zeile = new HBoxContainer();
            zeile.AddThemeConstantOverride("separation", 0);
            var rand = new MarginContainer();
            rand.AddThemeConstantOverride("margin_left", tiefe * 22);
            rand.AddChild(zeile);
            if (tiefe > 0)
            {
                var strich = Flaeche(F(p, "border_hi"), 14, 2);
                strich.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
                zeile.AddChild(strich);
            }
            zeile.AddChild(stelle);
            liste.AddChild(rand);
            foreach (var u in bild.Knoten.Where(u => u.Ueber == k.Kennung).OrderBy(u => u.Stab ? 0 : 1))
            {
                Ebene(u, tiefe + 1);
            }
        }
        Ebene(spitze, 0);
        if (bild.Knoten.Any(k => k.Stab))
        {
            liste.AddChild(Legende(p));
        }
        return liste;
    }

    private static MarginContainer Legende(Palette p)
    {
        var reihe = new HBoxContainer();
        reihe.AddThemeConstantOverride("separation", 8);
        reihe.AddChild(Stelle(p, " ", true));
        var t = new LernText("Stabsstelle (berät, gibt keine Weisungen)", AppStil.Klein, false, F(p, "text_soft"))
        {
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
        };
        reihe.AddChild(t);
        var m = new MarginContainer();
        m.AddThemeConstantOverride("margin_top", 16);
        m.AddChild(reihe);
        return m;
    }

    private static Control Organigramm(Palette p, WisoBild bild)
    {
        var spitze = bild.Knoten.Single(k => k.Ueber is null);
        var staebe = bild.Knoten.Where(k => k.Stab && k.Ueber == spitze.Kennung).ToList();
        var linie = bild.Knoten.Where(k => !k.Stab && k.Ueber == spitze.Kennung).ToList();
        var alles = AppStil.Stapel(0);
        // oben: Spitze, rechts daneben ihre Stabsstellen mit waagerechter Linie (Grid "*,Auto,*" der App)
        var oben = new HBoxContainer();
        oben.AddThemeConstantOverride("separation", 0);
        var links = new Control { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        oben.AddChild(links);
        oben.AddChild(Stelle(p, spitze.Text, false));
        var rechts = new HBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };
        rechts.AddThemeConstantOverride("separation", 0);
        if (staebe.Count > 0)
        {
            var quer = Flaeche(F(p, "border_hi"), 28, 2);
            quer.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
            rechts.AddChild(quer);
            foreach (var s in staebe)
            {
                rechts.AddChild(Stelle(p, s.Text, true));
            }
        }
        oben.AddChild(rechts);
        alles.AddChild(oben);
        alles.AddChild(Linie(p, 2, 18));
        var spalten = new HBoxContainer();
        spalten.AddThemeConstantOverride("separation", 0);
        for (var i = 0; i < linie.Count; i++)
        {
            var k = linie[i];
            var spalte = AppStil.Stapel(0);
            spalte.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            // waagerechte Verbindung ueber den Spalten: linke Haelfte ausser bei der ersten, rechte ausser bei der letzten
            var quer = new HBoxContainer { CustomMinimumSize = new Vector2(0, 2) };
            quer.AddThemeConstantOverride("separation", 0);
            var l = Flaeche(i > 0 ? F(p, "border_hi") : Colors.Transparent, 0, 2);
            l.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            var r = Flaeche(i < linie.Count - 1 ? F(p, "border_hi") : Colors.Transparent, 0, 2);
            r.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            quer.AddChild(l);
            quer.AddChild(r);
            spalte.AddChild(quer);
            spalte.AddChild(Linie(p, 2, 14));
            spalte.AddChild(Stelle(p, k.Text, false));
            foreach (var u in bild.Knoten.Where(u => u.Ueber == k.Kennung))
            {
                spalte.AddChild(Linie(p, 2, 12));
                spalte.AddChild(Stelle(p, u.Text, u.Stab));
            }
            spalten.AddChild(spalte);
        }
        alles.AddChild(spalten);
        if (bild.Knoten.Any(k => k.Stab))
        {
            alles.AddChild(Legende(p));
        }
        return alles;
    }

    private static Control Zeichen(Palette p, WisoBild bild)
    {
        var reihe = AppStil.Umbruch(0, 0);
        reihe.Alignment = FlowContainer.AlignmentMode.Center;
        foreach (var z in bild.Zeichen)
        {
            var stapel = AppStil.Stapel(8);
            stapel.AddChild(new ZeichenFeld(z) { CustomMinimumSize = new Vector2(90, 90), SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter });
            var name = AppStil.Text("Zeichen " + z.Marke, AppStil.Klein, true, F(p, "text"));
            name.HorizontalAlignment = HorizontalAlignment.Center;
            name.AutowrapMode = TextServer.AutowrapMode.Off;
            stapel.AddChild(name);
            var m = new MarginContainer();
            m.AddThemeConstantOverride("margin_left", 14);
            m.AddThemeConstantOverride("margin_right", 14);
            m.AddThemeConstantOverride("margin_top", 6);
            m.AddThemeConstantOverride("margin_bottom", 6);
            m.AddChild(stapel);
            reihe.AddChild(m);
        }
        return reihe;
    }

    /// <summary>
    /// Ein Zeichen auf 84 x 80 (in einem Feld 90 x 90 oben links wie Border/Canvas der App): Grundform, Bildzeichen, beim Verbot Ring
    /// und Balken obenauf. Pfade wie Geometry.Parse der App (nur M, L, Q, Z), Kurven in kurze Strecken zerlegt.
    /// </summary>
    private sealed partial class ZeichenFeld(WisoZeichen z) : Control
    {
        private static readonly Color Weiss = Colors.White, Schwarz = Colors.Black;

        public override void _Draw()
        {
            var farbe = Zeichenfarben[z.Farbe];
            switch (z.Form)
            {
                case "kreis":
                    DrawCircle(new Vector2(42, 40), 40, farbe);
                    break;
                case "kreis_balken":
                    DrawCircle(new Vector2(42, 40), 40, Weiss);
                    break;
                case "dreieck":
                    Vector2[] ecken = [new(42, 2), new(82, 76), new(2, 76)];
                    DrawColoredPolygon(ecken, farbe);
                    Strich([.. ecken, ecken[0], ecken[1]], Schwarz, 4);
                    break;
                default:
                    Rechteck(2, 0, 80, 80, 4, farbe);
                    break;
            }
            switch (z.Symbol)
            {
                case "handschuh":
                    foreach (var (x, oben) in new[] { (30f, 22f), (36.5f, 17f), (43f, 16f), (49.5f, 20f) })
                    {
                        Rechteck(x, oben, 5.5f, 46 - oben, 2.75f, Weiss);
                    }
                    Rechteck(30, 38, 25, 22, 5, Weiss);
                    Pfad("M 31,52 L 21,40 Q 19,36 23,35.5 Q 25,35.5 26.5,37.5 L 33,45 Z", Weiss);
                    Rechteck(31, 61, 23, 6, 1.5f, Weiss);
                    break;
                case "zigarette":
                    Rechteck(18, 45, 40, 7, 1, Schwarz);
                    Pfad("M 55,41 Q 51,35 55,29 Q 59,23 55,17", null, Schwarz, 2.5f);
                    Pfad("M 49,41 Q 45,36 49,31 Q 53,26 49,21", null, Schwarz, 2.5f);
                    break;
                case "ausrufezeichen":
                    Pfad("M 37.5,26 L 46.5,26 L 44,55 L 40,55 Z", Schwarz);
                    DrawCircle(new Vector2(42, 63.5f), 4.5f, Schwarz);
                    break;
                case "kreuz":
                    Rechteck(34, 14, 16, 52, 0, Weiss);
                    Rechteck(16, 32, 52, 16, 0, Weiss);
                    break;
                case "feuerloescher":
                    Rechteck(31, 28, 18, 42, 6, Weiss);
                    Rechteck(36, 20, 8, 9, 0, Weiss);
                    Pfad("M 37,22 L 27,17", null, Weiss, 4.5f);
                    Pfad("M 44,22 L 55,22 Q 61,23 60,30 L 58,52", null, Weiss, 4.5f);
                    Rechteck(55, 51, 6, 8, 1, Weiss);
                    break;
            }
            if (z.Form == "kreis_balken")
            {
                // Ellipse 80 x 80 mit Strich 9 (mittig auf dem Rand) und Balken 8 obenauf
                DrawArc(new Vector2(42, 40), 40 - 4.5f, 0, Mathf.Tau, 96, farbe, 9, true);
                DrawLine(new Vector2(18, 16), new Vector2(66, 64), farbe, 8, true);
            }
        }

        private void Rechteck(float x, float y, float b, float h, float ecke, Color farbe)
        {
            var s = new StyleBoxFlat { BgColor = farbe, AntiAliasing = true };
            s.SetCornerRadiusAll((int)Math.Round(ecke));
            s.CornerDetail = 8;
            DrawStyleBox(s, new Rect2(x, y, b, h));
        }

        private void Strich(Vector2[] punkte, Color farbe, float dicke)
        {
            DrawPolyline(punkte, farbe, dicke, true);
            // runde Enden und Ecken (PenLineCap/PenLineJoin.Round der App)
            foreach (var pt in punkte)
            {
                DrawCircle(pt, dicke / 2, farbe);
            }
        }

        private void Pfad(string daten, Color? fuellung, Color? strich = null, float dicke = 0)
        {
            foreach (var (punkte, zu) in Zerlegen(daten))
            {
                if (fuellung is { } f && punkte.Count >= 3)
                {
                    DrawColoredPolygon([.. punkte], f);
                }
                if (strich is { } s && punkte.Count >= 2)
                {
                    Strich(zu ? [.. punkte, punkte[0]] : [.. punkte], s, dicke);
                }
            }
        }

        /// <summary>Pfad-Daten (M, L, Q, Z mit absoluten Koordinaten) in Linienzuege; Kurven mit 12 Strecken.</summary>
        private static List<(List<Vector2> Punkte, bool Zu)> Zerlegen(string daten)
        {
            var zuege = new List<(List<Vector2>, bool)>();
            var teile = daten.Replace(",", " ", StringComparison.Ordinal).Split(' ', StringSplitOptions.RemoveEmptyEntries);
            List<Vector2>? zug = null;
            var i = 0;
            float Z() => float.Parse(teile[i++], CultureInfo.InvariantCulture);
            while (i < teile.Length)
            {
                switch (teile[i++])
                {
                    case "M":
                        zug = [new Vector2(Z(), Z())];
                        zuege.Add((zug, false));
                        break;
                    case "L":
                        zug!.Add(new Vector2(Z(), Z()));
                        break;
                    case "Q":
                        var a = zug![^1];
                        var k = new Vector2(Z(), Z());
                        var e = new Vector2(Z(), Z());
                        for (var t = 1; t <= 12; t++)
                        {
                            var u = t / 12f;
                            zug.Add(a * (1 - u) * (1 - u) + k * 2 * u * (1 - u) + e * u * u);
                        }
                        break;
                    case "Z":
                        zuege[^1] = (zuege[^1].Item1, true);
                        break;
                }
            }
            return zuege;
        }
    }
}
