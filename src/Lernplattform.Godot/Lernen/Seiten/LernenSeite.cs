using Godot;
using Lernplattform.Core.Design;
using Lernplattform.Core.Inhalte;
using Lernplattform.Core.Texte;

namespace Lernplattform.GodotLernen.Seiten;

/// <summary>
/// A 1.68.2 (EE-W49/49a, Handy hochkant 1:1 wie die App): Sammelseiten "Lernen" (<see cref="Navigation.Lernen"/>) und "Mehr"
/// (<see cref="Pruefungsteile.MehrFuer"/>) wie <c>Views/LernenSeite.Bauen</c> der App. Bis A 1.68.1 fehlten beide im Godot-Teil: die
/// untere Leiste (Lernen, Mehr) und der Seitenleisten-Punkt "Lernen" oeffneten nichts ("SEITEN fehlt").
/// Masse wie die App: Liste Abstand 12, Rand 16/4/16/24; Kachel card mit Rand border 1, Ecken 16, Innenabstand 14; Symbolfeld 52
/// (Ecken 16, Verlauf schraeg oder Farbwelt-Verlauf, Symbol 26 on_accent, waechst nicht mit der Schrift), Titel 16 fett, Unterzeile 12
/// muted, Abstand 2; Pfeil chevron_right 24 muted; Spalten 14 auseinander. Ab 160 % stehen Titel und Unterzeile unter Symbol und
/// Pfeil in voller Breite (Zeilenabstand 10).
/// </summary>
internal sealed partial class LernenSeite : ScrollContainer
{
    /// <summary>Material-Zeichen der Sammelseiten (fisi_symbole.otf der App, Material Icons Apache-2.0), Raster 24.</summary>
    internal static readonly IReadOnlyDictionary<string, string> Pfade = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["STYLE_ROUNDED"] = "M2.53 19.64 3.89 20.2V11.2L1.45 17.06C1.03 18.05 1.5 19.22 2.53 19.64ZM22.03 15.94 17.06 3.98C16.78 3.23 16.03 2.77 15.28 2.77C15 2.77 14.72 2.81 14.48 2.91L7.08 5.95C6.33 6.28 5.91 6.98 5.86 7.73C5.86 8.02 5.91 8.3 6 8.53L10.97 20.53C11.3 21.28 12.05 21.75 12.8 21.75C13.08 21.75 13.31 21.7 13.59 21.61L20.95 18.56C21.94 18.14 22.45 16.97 22.03 15.94ZM7.88 8.77C7.31 8.77 6.89 8.3 6.89 7.73C6.89 7.22 7.31 6.75 7.88 6.75C8.44 6.75 8.86 7.22 8.86 7.73C8.86 8.3 8.44 8.77 7.88 8.77ZM5.86 19.73C5.86 20.86 6.8 21.75 7.88 21.75H9.33L5.86 13.41V19.73Z",
        ["EDIT_NOTE_ROUNDED"] = "M14.02 11.02C14.02 11.53 13.55 12 12.98 12H3.98C3.47 12 3 11.53 3 11.02C3 10.45 3.47 9.98 3.98 9.98H12.98C13.55 9.98 14.02 10.45 14.02 11.02ZM3 6.98C3 7.55 3.47 8.02 3.98 8.02H12.98C13.55 8.02 14.02 7.55 14.02 6.98C14.02 6.47 13.55 6 12.98 6H3.98C3.47 6 3 6.47 3 6.98ZM9.98 15C9.98 14.44 9.56 14.02 9 14.02H3.98C3.47 14.02 3 14.44 3 15C3 15.56 3.47 15.98 3.98 15.98H9C9.56 15.98 9.98 15.56 9.98 15ZM18 12.89 18.7 12.14C19.12 11.77 19.73 11.77 20.11 12.14L20.86 12.89C21.23 13.27 21.23 13.88 20.86 14.3L20.11 15L18 12.89ZM17.3 13.59 12.14 18.75C12.05 18.84 12 18.94 12 19.08V20.48C12 20.77 12.23 21 12.52 21H13.92C14.06 21 14.16 20.95 14.25 20.86L19.41 15.7L17.3 13.59Z",
        ["CALCULATE_ROUNDED"] = "M18.98 3H5.02C3.89 3 3 3.89 3 5.02V18.98C3 20.11 3.89 21 5.02 21H18.98C20.11 21 21 20.11 21 18.98V5.02C21 3.89 20.11 3 18.98 3ZM13.55 6.52C13.83 6.23 14.34 6.23 14.62 6.52L15.52 7.41L16.36 6.52C16.69 6.23 17.16 6.23 17.44 6.52C17.72 6.8 17.72 7.31 17.44 7.59L16.55 8.48L17.44 9.33C17.72 9.66 17.72 10.12 17.44 10.41C17.16 10.69 16.69 10.69 16.36 10.41L15.52 9.56L14.62 10.41C14.34 10.69 13.83 10.69 13.55 10.41C13.27 10.12 13.27 9.66 13.55 9.38L14.44 8.48L13.55 7.59C13.27 7.31 13.27 6.8 13.55 6.52ZM6.98 7.73H10.5C10.92 7.73 11.25 8.06 11.25 8.48C11.25 8.86 10.92 9.23 10.5 9.23H6.98C6.61 9.23 6.23 8.86 6.23 8.48C6.23 8.06 6.61 7.73 6.98 7.73ZM10.73 15.98H9.52V17.25C9.52 17.67 9.14 18 8.77 18C8.34 18 8.02 17.67 8.02 17.25V15.98H6.75C6.33 15.98 6 15.66 6 15.23C6 14.86 6.33 14.48 6.75 14.48H8.02V13.27C8.02 12.84 8.34 12.52 8.77 12.52C9.14 12.52 9.52 12.84 9.52 13.27V14.48H10.73C11.16 14.48 11.48 14.86 11.48 15.23C11.48 15.66 11.16 15.98 10.73 15.98ZM17.25 17.25H13.73C13.36 17.25 12.98 16.92 12.98 16.5C12.98 16.08 13.36 15.75 13.73 15.75H17.25C17.67 15.75 18 16.08 18 16.5C18 16.92 17.67 17.25 17.25 17.25ZM17.25 14.77H13.73C13.36 14.77 12.98 14.39 12.98 14.02C12.98 13.59 13.36 13.27 13.73 13.27H17.25C17.67 13.27 18 13.59 18 14.02C18 14.39 17.67 14.77 17.25 14.77Z",
        ["INSIGHTS_ROUNDED"] = "M21 8.02C19.55 8.02 18.75 9.42 19.08 10.5L15.52 14.06C15.23 13.97 14.77 13.97 14.48 14.06L11.95 11.53C12.28 10.45 11.44 9 9.98 9C8.53 9 7.73 10.45 8.06 11.53L3.52 16.08C2.44 15.75 0.98 16.55 0.98 18C0.98 19.08 1.92 20.02 3 20.02C4.45 20.02 5.25 18.56 4.92 17.48L9.47 12.94C9.8 13.03 10.22 13.03 10.5 12.94L13.08 15.47C12.75 16.55 13.55 18 15 18C16.45 18 17.25 16.55 16.92 15.47L20.48 11.95C21.56 12.28 23.02 11.44 23.02 9.98C23.02 8.91 22.08 8.02 21 8.02ZM15 9 15.94 6.94 18 6 15.94 5.06 15 3 14.06 5.06 12 6 14.06 6.94 15 9ZM3.52 11.02 3.98 9 6 8.48 3.98 8.02 3.52 6 3 8.02 0.98 8.48 3 9 3.52 11.02Z",
        ["SETTINGS_ROUNDED"] = "M19.5 12C19.5 11.77 19.5 11.53 19.45 11.3L21.33 9.89C21.75 9.61 21.84 9.05 21.61 8.62L19.73 5.39C19.45 4.92 18.94 4.78 18.47 4.97L16.31 5.86C15.94 5.62 15.56 5.39 15.14 5.2L14.86 2.86C14.81 2.39 14.39 2.02 13.88 2.02H10.12C9.61 2.02 9.19 2.39 9.14 2.86L8.86 5.2C8.44 5.39 8.06 5.62 7.69 5.86L5.53 4.97C5.06 4.78 4.55 4.92 4.27 5.39L2.39 8.62C2.16 9.05 2.25 9.61 2.67 9.94L4.55 11.34C4.5 11.53 4.5 11.77 4.5 12C4.5 12.23 4.5 12.47 4.55 12.7L2.67 14.11C2.25 14.39 2.16 14.95 2.39 15.38L4.27 18.61C4.55 19.08 5.06 19.22 5.53 19.03L7.69 18.14C8.06 18.38 8.44 18.61 8.86 18.8L9.14 21.14C9.19 21.61 9.61 21.98 10.12 21.98H13.88C14.34 21.98 14.81 21.61 14.86 21.14L15.14 18.8C15.56 18.61 15.94 18.38 16.31 18.14L18.47 19.03C18.94 19.22 19.45 19.08 19.69 18.61L21.56 15.38C21.84 14.95 21.7 14.39 21.33 14.11L19.45 12.7C19.5 12.47 19.5 12.23 19.5 12ZM12.05 15.52C10.12 15.52 8.53 13.92 8.53 12C8.53 10.08 10.12 8.48 12.05 8.48C13.97 8.48 15.56 10.08 15.56 12C15.56 13.92 13.97 15.52 12.05 15.52Z",
        ["HELP_OUTLINE_ROUNDED"] = "M12 2.02C6.47 2.02 2.02 6.47 2.02 12C2.02 17.53 6.47 21.98 12 21.98C17.53 21.98 21.98 17.53 21.98 12C21.98 6.47 17.53 2.02 12 2.02ZM12 20.02C7.59 20.02 3.98 16.41 3.98 12C3.98 7.59 7.59 3.98 12 3.98C16.41 3.98 20.02 7.59 20.02 12C20.02 16.41 16.41 20.02 12 20.02ZM11.02 15.98H12.98V18H11.02V15.98ZM12.61 6.05C10.55 5.72 8.72 7.03 8.2 8.81C8.02 9.42 8.44 9.98 9.05 9.98H9.23C9.66 9.98 9.98 9.7 10.12 9.33C10.45 8.44 11.39 7.83 12.42 8.06C13.36 8.25 14.06 9.19 14.02 10.17C13.92 11.48 12.38 11.77 11.53 13.03C11.53 13.08 11.53 13.08 11.53 13.08C11.44 13.27 11.34 13.41 11.25 13.59C11.25 13.64 11.25 13.64 11.2 13.69V13.73C11.06 14.11 11.02 14.48 11.02 15H12.98C12.98 14.58 13.12 14.25 13.27 13.92C13.31 13.92 13.31 13.88 13.31 13.83C13.41 13.69 13.5 13.55 13.59 13.45C13.64 13.45 13.64 13.41 13.64 13.41C13.73 13.31 13.83 13.17 13.97 13.08C14.95 12.14 16.22 11.44 15.94 9.52C15.7 7.78 14.34 6.28 12.61 6.05Z",
        ["FLAG_ROUNDED"] = "M14.39 6 14.16 4.78C14.06 4.36 13.64 3.98 13.17 3.98H6C5.44 3.98 5.02 4.45 5.02 5.02V20.02C5.02 20.53 5.44 21 6 21C6.56 21 6.98 20.53 6.98 20.02V14.02H12.61L12.84 15.19C12.94 15.66 13.36 15.98 13.83 15.98H18.98C19.55 15.98 20.02 15.56 20.02 15V6.98C20.02 6.47 19.55 6 18.98 6H14.39Z",
        ["WORKSPACE_PREMIUM_ROUNDED"] = "M10.92 12.75 12 11.95 13.08 12.75C13.45 13.03 13.97 12.66 13.83 12.19L13.45 10.83L14.62 9.89C15 9.61 14.81 9 14.3 9H12.89L12.47 7.64C12.33 7.22 11.67 7.22 11.53 7.64L11.11 9H9.7C9.19 9 9 9.61 9.38 9.89L10.55 10.83L10.12 12.19C9.98 12.66 10.55 13.03 10.92 12.75ZM6 21.61C6 22.31 6.66 22.78 7.31 22.55L12 21L16.69 22.55C17.34 22.78 18 22.31 18 21.61V15.28C19.22 13.88 20.02 12.05 20.02 9.98C20.02 5.58 16.41 2.02 12 2.02C7.59 2.02 3.98 5.58 3.98 9.98C3.98 12.05 4.78 13.88 6 15.28V21.61ZM12 3.98C15.33 3.98 18 6.7 18 9.98C18 13.31 15.33 15.98 12 15.98C8.67 15.98 6 13.31 6 9.98C6 6.7 8.67 3.98 12 3.98Z",
    };

    /// <summary>chevron_right (fisi_symbole.otf der App), Raster 24.</summary>
    private const string Pfeil = "M9.98 6 8.58 7.41 13.17 12 8.58 16.59 9.98 18 15.98 12 9.98 6Z";

    /// <summary>Gezeigte Eintraege (fuer Proben und Tests).</summary>
    public IReadOnlyList<LernenEintrag> Eintraege { get; }

    private readonly Action<string> _oeffnen;
    private readonly Dictionary<string, PanelContainer> _kacheln = new(StringComparer.Ordinal);

    public LernenSeite(Palette p, Action<string> oeffnen, IReadOnlyList<LernenEintrag>? eintraege = null)
    {
        _oeffnen = oeffnen;
        Eintraege = eintraege ?? Navigation.Lernen;
        HorizontalScrollMode = ScrollMode.Disabled;
        SizeFlagsHorizontal = SizeFlagsVertical = SizeFlags.ExpandFill;
        AddThemeStyleboxOverride("panel", new StyleBoxFlat { BgColor = AppStil.F(p, "bg") });
        var rand = new MarginContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        rand.AddThemeConstantOverride("margin_left", 16);
        rand.AddThemeConstantOverride("margin_right", 16);
        rand.AddThemeConstantOverride("margin_top", 4);
        rand.AddThemeConstantOverride("margin_bottom", 24);
        var liste = AppStil.Stapel(12);
        liste.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        rand.AddChild(liste);
        AddChild(rand);
        AppStil.RandNebenLeiste(this, rand);   // A 1.68.3: Scrollleiste ueber dem Rand wie die App

        var laden = Programm.Zustand.Inhalte;
        var inhalte = laden.IsCompletedSuccessfully ? laden.Result : null;
        var unterZeilen = new List<(LernenEintrag Eintrag, Label Zeile)>();
        foreach (var eintrag in Eintraege)
        {
            var unter = AppStil.Text(inhalte is null ? FarbenTexte.Laden : Navigation.LernenUntertitel(eintrag, inhalte), 12, false, AppStil.F(p, "muted"));
            unterZeilen.Add((eintrag, unter));
            var kachel = Kachel(p, eintrag, unter);
            _kacheln[eintrag.Id] = kachel;
            liste.AddChild(kachel);
        }
        if (inhalte is null)
        {
            // Inhalte laden noch im Hintergrund: Zahlen nachtragen, sobald sie da sind (wie die App)
            _ = laden.ContinueWith(t =>
            {
                if (t.IsCompletedSuccessfully && t.Result is { } fertig)
                {
                    Callable.From(() =>
                    {
                        foreach (var (eintrag, zeile) in unterZeilen.Where(z => GodotObject.IsInstanceValid(z.Zeile)))
                        {
                            zeile.Text = Navigation.LernenUntertitel(eintrag, fertig);
                        }
                    }).CallDeferred();
                }
            }, TaskScheduler.Default);
        }
    }

    /// <summary>Antippen einer Kachel (fuer Proben und Tests; wie ein Klick).</summary>
    public void Antippen(string id) => _oeffnen(id);

    private PanelContainer Kachel(Palette p, LernenEintrag eintrag, Label unter)
    {
        var feld = new Control { CustomMinimumSize = new Vector2(52, 52), SizeFlagsVertical = SizeFlags.ShrinkCenter, MouseFilter = MouseFilterEnum.Ignore };
        var verlauf = new Verlauf(eintrag.Farben.Count == 2 ? (eintrag.Farben[0], eintrag.Farben[1]) : p.Verlaeufe[eintrag.Farben[0]], waagerecht: false, ecke: 16);
        feld.AddChild(verlauf);
        verlauf.SetAnchorsPreset(LayoutPreset.FullRect);
        var symbol = new TextureRect
        {
            Texture = LernSymbol.Pfad(Pfade[eintrag.Symbol], AppStil.F(p, "on_accent"), 26),
            StretchMode = TextureRect.StretchModeEnum.KeepCentered,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        feld.AddChild(symbol);
        symbol.SetAnchorsPreset(LayoutPreset.FullRect);

        var titel = AppStil.Text(eintrag.Titel, 16, true, AppStil.F(p, "text"));
        var text = AppStil.Stapel(2);
        text.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        text.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        text.AddChild(titel);
        text.AddChild(unter);
        var pfeil = new TextureRect
        {
            Texture = LernSymbol.Pfad(Pfeil, AppStil.F(p, "muted"), 24),
            StretchMode = TextureRect.StretchModeEnum.KeepCentered,
            SizeFlagsVertical = SizeFlags.ShrinkCenter,
            MouseFilter = MouseFilterEnum.Ignore,
        };

        var zeile = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        zeile.AddThemeConstantOverride("separation", 14);
        zeile.AddChild(feld);
        Control inhalt = zeile;
        if (AppStil.Faktor >= 1.6)
        {
            // Ab 160 % (Schrift.Gross der App, "Kacheln untereinander"): Titel und Unterzeile unter Symbol und Pfeil in voller Breite
            zeile.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore });
            zeile.AddChild(pfeil);
            var stapel = AppStil.Stapel(10);
            stapel.AddChild(zeile);
            stapel.AddChild(text);
            inhalt = stapel;
        }
        else
        {
            zeile.AddChild(text);
            zeile.AddChild(pfeil);
        }
        foreach (var t in (Control[])[titel, unter, text, inhalt])
        {
            t.MouseFilter = MouseFilterEnum.Ignore;
        }

        var kachel = new PanelContainer
        {
            FocusMode = FocusModeEnum.All,
            MouseDefaultCursorShape = CursorShape.PointingHand,
            AccessibilityName = eintrag.Titel,
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
        };
        kachel.AddThemeStyleboxOverride("panel", LernThema.Kasten(AppStil.F(p, "card"), AppStil.F(p, "border"), 1, 16, 14));
        kachel.AddChild(inhalt);
        var gedrueckt = false;
        kachel.GuiInput += e =>
        {
            switch (e)
            {
                case InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true }:
                    gedrueckt = true;
                    break;
                case InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: false } when gedrueckt && FingerWischen.Tippen(e):   // EE-W52: Wischen ist kein Tippen
                    gedrueckt = false;
                    kachel.AcceptEvent();
                    _oeffnen(eintrag.Id);
                    break;
                case InputEventKey { Pressed: true, Echo: false, Keycode: Key.Enter or Key.KpEnter or Key.Space }:
                    kachel.AcceptEvent();
                    _oeffnen(eintrag.Id);
                    break;
            }
        };
        kachel.MouseExited += () => gedrueckt = false;
        return kachel;
    }
}
