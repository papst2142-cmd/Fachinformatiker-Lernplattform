using Godot;
using Lernplattform.Core.Design;
using Lernplattform.Core.Inhalte;
using Lernplattform.Core.Texte;

namespace Lernplattform.GodotLernen.Seiten;

/// <summary>
/// U3 (EE-W34/GU-45cn): Text der Aufgaben und Musterloesungen mit eingerueckten Tabellen wie Views/TabellenText der App. Fliesstext in
/// <see cref="LernText"/>, jede Tabelle (<see cref="Tabellenzeilen.Teile"/>) in einem <see cref="Tabellenkasten"/>: feste Zeichenbreite,
/// nie umgebrochen; passt sie auch in der Stufe Klein nicht, laesst sie sich seitlich rollen und darunter steht "→ wischen".
/// </summary>
internal sealed partial class TabellenText : VBoxContainer
{
    private readonly Palette _p;
    private readonly int _groesse;
    private readonly bool _fett;
    private readonly string _farbe;
    private string _text = "\u0000";

    public TabellenText(Palette p, string text, int grundgroesse, bool fett, string farbe)
    {
        (_p, _groesse, _fett, _farbe) = (p, grundgroesse, fett, farbe);
        AddThemeConstantOverride("separation", 0);
        SizeFlagsHorizontal = SizeFlags.ExpandFill;
        Text = text;
    }

    /// <summary>Der ganze Text (Fliesstext und Tabellen).</summary>
    public string Text
    {
        get => _text;
        set
        {
            value ??= "";
            if (value == _text)
            {
                return;
            }
            _text = value;
            foreach (var kind in GetChildren())
            {
                RemoveChild(kind);
                kind.QueueFree();
            }
            var teile = Tabellenzeilen.Teile(value);
            for (var i = 0; i < teile.Count; i++)
            {
                var (teil, tabelle) = teile[i];
                // ein leerer letzter Teil ist nur der Umbruch nach einer Tabelle am Textende
                if (!tabelle && teil.Length == 0 && i == teile.Count - 1 && i > 0)
                {
                    continue;
                }
                AddChild(tabelle ? new Tabellenkasten(_p, teil, _groesse, _fett, _farbe)
                    : new LernText(teil, _groesse, _fett, AppStil.F(_p, _farbe)) { SizeFlagsHorizontal = SizeFlags.ExpandFill });
            }
        }
    }

    /// <summary>Die Tabellen dieses Textes (Proben).</summary>
    public IEnumerable<Tabellenkasten> Tabellen => GetChildren().OfType<Tabellenkasten>();
}

/// <summary>
/// Eine Tabelle aus <see cref="TabellenText"/>: Zeilen in JetBrains Mono (Festbreite der App) ohne Umbruch, Groesse nach
/// <see cref="Tabellenzeilen.Schriftgroesse"/> (Text, kleiner bis zur Stufe Klein, sonst seitlich rollen mit Hinweis).
/// Godot kennt nur ganze Schriftgroessen: die Groesse wird abgerundet (die App setzt Zehntel); Festbreite nur normal (die App hat
/// keine fette Festbreite ausser im Fett-Fall, der in Aufgaben nicht vorkommt).
/// </summary>
internal sealed partial class Tabellenkasten : VBoxContainer
{
    private readonly Label _zeilen;
    private readonly ScrollContainer _rollen;
    private readonly Label _hinweis;
    private readonly int _zeichen;
    private readonly int _soll;
    private float _breite = -1;

    public Tabellenkasten(Palette p, string zeilen, int grundgroesse, bool fett, string farbe)
    {
        AddThemeConstantOverride("separation", 2);
        SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _soll = AppStil.G(grundgroesse);
        _zeichen = zeilen.Split('\n').Max(z => z.TrimEnd().Length);
        _zeilen = new Label { Text = zeilen, AutowrapMode = TextServer.AutowrapMode.Off };
        _zeilen.AddThemeFontOverride("font", RechnerTeile.Festbreite);
        _zeilen.AddThemeFontSizeOverride("font_size", _soll);
        _zeilen.AddThemeColorOverride("font_color", AppStil.F(p, farbe));
        _rollen = new ScrollContainer
        {
            HorizontalScrollMode = ScrollContainer.ScrollMode.Auto,
            VerticalScrollMode = ScrollContainer.ScrollMode.Disabled,
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
        };
        _rollen.AddChild(_zeilen);
        _hinweis = new Label { Text = RechnerTexte.Wischen, HorizontalAlignment = HorizontalAlignment.Right, Visible = false };
        _hinweis.AddThemeFontOverride("font", RechnerTeile.Festbreite);
        _hinweis.AddThemeFontSizeOverride("font_size", AppStil.G(AppStil.Klein));
        _hinweis.AddThemeColorOverride("font_color", AppStil.F(p, "muted"));
        AddChild(_rollen);
        AddChild(_hinweis);
        Resized += Anpassen;
    }

    /// <summary>Die Zeilen der Tabelle.</summary>
    public Label Zeilen => _zeilen;

    /// <summary>Steht "→ wischen" unter der Tabelle?</summary>
    public bool WischHinweis => _hinweis.Visible;

    private void Anpassen()
    {
        var breite = Size.X;
        if (breite <= 0 || Mathf.IsEqualApprox(breite, _breite))
        {
            return;
        }
        _breite = breite;
        var untergrenze = _soll * (double)AppStil.Klein / AppStil.Normal;
        var (groesse, wischen) = Tabellenzeilen.Schriftgroesse(_soll, untergrenze, _zeichen, RechnerTeile.Zeichenbreite(100) / 100.0, breite);
        var ganz = (int)Math.Floor(groesse);
        _zeilen.AddThemeFontSizeOverride("font_size", ganz);
        if (wischen)
        {
            // wie die App: passt die Tabelle in der kleinsten Stufe nach Bildpunkt-Rundung doch ganz, kein Hinweis
            var b = RechnerTeile.Festbreite.GetMultilineStringSize(_zeilen.Text, HorizontalAlignment.Left, -1, ganz).X;
            wischen = Mathf.Round(b) > Mathf.Round(breite);
        }
        if (_hinweis.Visible != wischen)
        {
            _hinweis.Visible = wischen;
            // Platz unter der letzten Zeile fuer die waagrechte Scrollleiste (sonst liegt sie ueber der Zeile)
            _zeilen.CustomMinimumSize = new Vector2(0, wischen ? _zeilen.GetMinimumSize().Y + 12 : 0);
        }
    }
}
