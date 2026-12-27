using System.Linq;
using Godot;

namespace Lernplattform.GodotSpiel.Arkade.SideScroller;

/// <summary>
/// Uebersicht der eingebauten Teile (Weisung ARK-54, Nico 25.12.2026 20:15/20:16): eine kleine Tafel statt einer langen Liste, nur dort, wo man ein neues
/// Teil waehlt. Je Teil ein Feld mit Symbol und zwei Stufenpunkten, der Name steht in einer festen Zeile unter dem Raster, sobald man auf ein Feld zeigt oder tippt (ARK-62a); voll ausgebaut (Stufe 2) = goldener Rahmen und zwei goldene Punkte, veredelt (Stufe Gold, ARK-88) = das ganze Feld golden und drei Punkte.
/// Darueber die Gesamtzahl. Gezeichnet mit einfachen Formen in den Farben des Anbaus am Boot (keine Bilder, kein eigener Zeichenaufruf in der Welt).
/// </summary>
public sealed partial class Teiletafel : VBoxContainer
{
    public const int Spalten = 5;
    private static readonly Color Voll = Color.FromHtml("#ffd24a"), Feld = new(0f, 0.1f, 0.16f), Edel = Color.FromHtml("#5c4310"), Leer = new(1, 1, 1, 0.25f);

    /// <param name="teile">Kennung, Name und Stufe (1 bis 3) jedes eingebauten Teils, in der Reihenfolge des Einbaus.</param>
    /// <param name="alleNamen">Namen aller Teile, die es gibt: fuer jedes ein Feld (noch nicht eingebaute leer und blass), und nach ihnen richtet sich die Schrift.
    /// So hat die Tafel immer dieselbe Groesse, ob wenig oder alles eingebaut ist (ARK-59, ARK-62a).</param>
    /// <param name="kopf">Zeile ueber den Feldern (Gesamtzahl).</param>
    public Teiletafel(IReadOnlyList<(string Kennung, string Name, int Stufe)> teile, IReadOnlyList<string> alleNamen, string kopf, float m, float breite, Color hell)
    {
        AddThemeConstantOverride("separation", (int)(8 * m));
        var titel = new Label { Text = kopf, HorizontalAlignment = HorizontalAlignment.Center, CustomMinimumSize = new Vector2(breite, 0), AutowrapMode = TextServer.AutowrapMode.WordSmart };
        titel.AddThemeFontSizeOverride("font_size", (int)(21 * m));
        titel.AddThemeColorOverride("font_color", hell);
        AddChild(titel);
        var gitter = new GridContainer { Columns = Spalten, SizeFlagsHorizontal = SizeFlags.ShrinkCenter };
        var abstand = 8 * m;
        gitter.AddThemeConstantOverride("h_separation", (int)abstand);
        gitter.AddThemeConstantOverride("v_separation", (int)abstand);
        AddChild(gitter);
        var feldBreite = Mathf.Floor((breite - (abstand * (Spalten - 1))) / Spalten);

        // Der Name steht nicht unter dem Symbol, sondern in EINER festen Zeile unter dem Raster (ARK-62a, Entscheidung Chat 252): Zeigen mit der Maus
        // oder Tippen auf ein Feld setzt nur den Text. Groesse fest nach dem laengsten Namen, eine Zeile, nie groesser oder kleiner (ARK-59).
        var groesse = (int)(20 * m);
        while (groesse > 8 && alleNamen.Any(n => ThemeDB.FallbackFont.GetStringSize(n, HorizontalAlignment.Left, -1, groesse).X > breite))
        {
            groesse--;
        }

        var namenszeile = new Label
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            AutowrapMode = TextServer.AutowrapMode.Off,
            ClipText = true,
            MouseFilter = MouseFilterEnum.Ignore,
            CustomMinimumSize = new Vector2(breite, ThemeDB.FallbackFont.GetHeight(groesse)),
        };
        namenszeile.AddThemeFontSizeOverride("font_size", groesse);
        Namenszeile = namenszeile;

        foreach (var (kennung, name, stufe) in teile.Concat(Enumerable.Repeat(("", "", 0), Math.Max(0, alleNamen.Count - teile.Count))))
        {
            var feld = new PanelContainer { CustomMinimumSize = new Vector2(feldBreite, 0), MouseFilter = MouseFilterEnum.Stop };
            var kasten = new StyleBoxFlat { BgColor = Feld, CornerDetail = 4 };
            kasten.SetCornerRadiusAll((int)(10 * m));
            kasten.SetBorderWidthAll((int)Mathf.Max(1, (stufe >= 2 ? 3 : 1) * m));
            kasten.BorderColor = stufe >= 2 ? Voll : stufe == 0 ? Leer : new Color(hell, 0.35f);
            kasten.BgColor = stufe switch { 0 => new Color(Feld, 0.45f), >= Ausbau.HoechsteStufe => Edel, _ => Feld };
            kasten.SetContentMarginAll(4 * m);
            feld.AddThemeStyleboxOverride("panel", kasten);
            // ein noch freier Platz: leeres Feld in Symbolgroesse, ohne Punkte
            var groesseSymbol = new Vector2(feldBreite - (8 * m), 54 * m);
            feld.AddChild(stufe == 0
                ? new Control { CustomMinimumSize = groesseSymbol, MouseFilter = MouseFilterEnum.Ignore }
                : new Symbol(kennung, stufe, m, hell) { CustomMinimumSize = groesseSymbol, MouseFilter = MouseFilterEnum.Ignore });
            var farbe = stufe >= 2 ? Voll : Colors.White;
            void Zeigen()
            {
                namenszeile.Text = name;
                namenszeile.AddThemeColorOverride("font_color", farbe);
            }

            feld.MouseEntered += Zeigen;
            feld.GuiInput += e =>
            {
                if (e is InputEventMouseButton { Pressed: true } or InputEventScreenTouch { Pressed: true })
                {
                    Zeigen();
                }
            };
            gitter.AddChild(feld);
        }

        AddChild(namenszeile);
    }

    /// <summary>Feste Zeile unter dem Raster: zeigt den Namen des Teils, auf das man zeigt oder tippt (fuer Proben und Fotos).</summary>
    public Label Namenszeile { get; }

    /// <summary>Setzt die Namenszeile wie beim Zeigen auf das Feld <paramref name="nummer"/> (0 = erstes Feld; Fotowerkzeug und Proben).</summary>
    public void NameZeigen(int nummer)
    {
        var gitter = GetChild<GridContainer>(1);
        if (nummer >= 0 && nummer < gitter.GetChildCount())
        {
            gitter.GetChild<Control>(nummer).EmitSignal(Control.SignalName.MouseEntered);
        }
    }

    /// <summary>Symbol eines Teils (Zeichenflaeche 64 x 44, mittig skaliert) und darunter die Stufenpunkte.</summary>
    private sealed partial class Symbol(string kennung, int stufe, float m, Color hell) : Control
    {
        private static readonly Color Rot = Color.FromHtml("#d23a2a"), Gelb = Color.FromHtml("#f2c230"), Tuerkis = Color.FromHtml("#3fe0f0"), Silber = Color.FromHtml("#c8d0d6"),
            Kupfer = Color.FromHtml("#c0703a"), Orange = Color.FromHtml("#ff8a2a"), Grau = Color.FromHtml("#6a737d"), Schwarz = Color.FromHtml("#1a1d22");

        private Vector2 _o;
        private float _s;

        private Vector2 P(float x, float y) => _o + (new Vector2(x, y) * _s);

        public override void _Draw()
        {
            var punkte = 12 * m;
            _s = Mathf.Min(Size.X / 64f, (Size.Y - punkte) / 44f);
            _o = new Vector2((Size.X - (64 * _s)) / 2, 0);
            Zeichnen();
            // Stufenpunkte: gefuellt je Stufe, beide gold = voll ausgebaut
            var zahl = Math.Max(2, stufe);
            for (var i = 0; i < zahl; i++)
            {
                var mitte = new Vector2((Size.X / 2) + ((i - ((zahl - 1) / 2f)) * 14 * m), Size.Y - (punkte / 2));
                var an = i < stufe;
                DrawCircle(mitte, 4.5f * m, an ? (stufe >= 2 ? Voll : hell) : Leer);
            }
        }

        private void Kreis(float x, float y, float r, Color c) => DrawCircle(P(x, y), r * _s, c);

        private void Ring(float x, float y, float r, float dick, Color c) => DrawArc(P(x, y), r * _s, 0, Mathf.Tau, 24, c, dick * _s, true);

        private void Linie(float x1, float y1, float x2, float y2, float dick, Color c) => DrawLine(P(x1, y1), P(x2, y2), c, dick * _s, true);

        private void Kasten(float x, float y, float b, float h, Color c) => DrawRect(new Rect2(P(x, y), new Vector2(b, h) * _s), c);

        private void Vieleck(Color c, params float[] xy) => DrawColoredPolygon([.. Enumerable.Range(0, xy.Length / 2).Select(i => P(xy[2 * i], xy[(2 * i) + 1]))], c);

        private void Zeichnen()
        {
            switch (kennung)
            {
                case "schnellflicker":
                    // rote Gasflasche mit Ventil und gluehender Duese
                    Kasten(14, 10, 14, 30, Rot);
                    Kreis(21, 10, 7, Rot);
                    Kasten(18, 1, 6, 4, Grau);
                    Linie(28, 30, 44, 30, 2.5f, Schwarz);
                    Kreis(48, 30, 6, Orange);
                    Kreis(55, 24, 2, Gelb);
                    Kreis(56, 34, 2, Gelb);
                    break;
                case "langer_arm":
                    // gelbes Teleskop mit grauen Baendern und Klaue
                    Kasten(28, 0, 9, 30, Gelb);
                    foreach (var y in new[] { 6f, 14f, 22f })
                    {
                        Kasten(25, y, 15, 3, Grau);
                    }
                    Linie(32, 30, 32, 36, 3, Silber);
                    Linie(32, 36, 25, 43, 3, Schwarz);
                    Linie(32, 36, 39, 43, 3, Schwarz);
                    break;
                case "breiter_schall":
                    // breiter Trichter mit tuerkisem Rand
                    Vieleck(Grau, 20, 14, 40, 2, 40, 42, 20, 30);
                    Linie(40, 2, 40, 42, 3, Tuerkis);
                    Linie(10, 22, 20, 22, 2, Tuerkis);
                    break;
                case "weiter_schall":
                    // lange Schallroehre mit Trichter
                    Kasten(4, 19, 44, 6, Grau);
                    Vieleck(Grau, 46, 16, 58, 8, 58, 36, 46, 28);
                    Linie(59, 8, 59, 36, 3, Tuerkis);
                    break;
                case "schneller_schall":
                    // Radarschuessel auf dem Mast, Licht oben
                    Linie(32, 26, 32, 44, 3, Grau);
                    Vieleck(Silber, 12, 10, 52, 10, 44, 24, 20, 24);
                    Kreis(32, 6, 4, Tuerkis);
                    break;
                case "starker_schall":
                    // Lautsprecher mit tuerkisem Ring
                    Kreis(32, 22, 18, Grau);
                    Ring(32, 22, 11, 3, Tuerkis);
                    Kreis(32, 22, 5, Tuerkis);
                    break;
                case "kraeftiger_motor":
                    // Antriebsgondel mit orangem Duesenring
                    Kasten(12, 14, 36, 16, Grau);
                    Kreis(48, 22, 8, Grau);
                    Linie(12, 10, 12, 34, 4, Orange);
                    break;
                case "isolierung":
                    // gelbe Gummiringe und Blitzableiter
                    Ring(22, 26, 12, 4, Gelb);
                    Ring(36, 26, 12, 4, Gelb);
                    Linie(48, 20, 56, 2, 2, Silber);
                    Kreis(56, 2, 3, Silber);
                    break;
                case "laengerer_schutz":
                    // Buegel als Gitter vor der Kuppel; der unterste Bogen endet bei y 41, die Stufenpunkte liegen darunter
                    Kreis(24, 20, 13, new Color(Tuerkis, 0.35f));
                    foreach (var y in new[] { 8f, 18f, 28f })
                    {
                        DrawArc(P(26, y), 14 * _s, -1.2f, 1.2f, 12, Silber, 2.5f * _s, true);
                    }
                    Linie(38, 6, 40, 34, 2, Silber);
                    break;
                case "reservebalken":
                    // Akku mit leuchtendem Balken
                    Kasten(12, 10, 38, 24, Grau);
                    Kasten(50, 17, 4, 10, Grau);
                    Kasten(16, 18, 30, 8, Tuerkis);
                    break;
                case "notflicken":
                    // Kabelrolle
                    Kreis(32, 22, 18, Schwarz);
                    Kreis(32, 22, 14, Tuerkis);
                    Kreis(32, 22, 4, Schwarz);
                    break;
                case "koeder":
                    // Angel mit leuchtendem Koederfisch
                    Linie(6, 2, 40, 2, 2, Grau);
                    Linie(40, 2, 40, 22, 1, Silber);
                    Kreis(40, 30, 7, Orange);
                    Vieleck(Orange, 46, 30, 54, 24, 54, 36);
                    break;
                case "grosser_knall":
                    // rote Sprengkiste mit Blitz
                    Kasten(10, 10, 44, 26, Rot);
                    Vieleck(Gelb, 34, 12, 26, 24, 32, 24, 28, 34, 38, 20, 32, 20);
                    Ring(56, 8, 5, 2, Kupfer);
                    break;
                case "magnetgreifer":
                    // roter Hufeisenmagnet mit silbernen Polen
                    DrawArc(P(32, 24), 14 * _s, Mathf.Pi, Mathf.Tau, 16, Rot, 9 * _s, true);
                    Kasten(14, 24, 8, 12, Silber);
                    Kasten(42, 24, 8, 12, Silber);
                    break;
                case "scharfe_schere":
                    // gezacktes Schneidblatt
                    Vieleck(Silber, 6, 30, 58, 22, 6, 14);
                    for (var i = 0; i < 4; i++)
                    {
                        Vieleck(Silber, 12 + (i * 10), 30, 17 + (i * 10), 38, 22 + (i * 10), 30);
                    }
                    break;
                default:
                    Kreis(32, 22, 12, hell);
                    break;
            }
        }
    }
}
