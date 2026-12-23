using Godot;
using Lernplattform.Core.Design;
using Stadtbau.GodotWerkzeug.Flaeche;
using E = Stadtbau.GodotWerkzeug.Oberflaechenprobe.Echt;

namespace Stadtbau.GodotWerkzeug.Oberflaechenprobe;

/// <summary>
/// Weg "godot": dieselben Karten mit denselben Namen wie im eigenen Baukasten (<see cref="E.StackPanel"/>, <see cref="E.Button"/>,
/// <see cref="E.TextBlock"/>, <see cref="E.Border"/>, <see cref="E.Grid"/>, <see cref="E.ScrollViewer"/>, <see cref="E.TextBox"/>),
/// darunter echte Godot-Controls. Kein eigenes Anordnen, kein eigenes Zeichnen, kein eigenes Textfeld: Godot ordnet (Container),
/// zeichnet (Theme, StyleBox, Schrift) und nimmt Eingaben (LineEdit, Bildschirmtastatur). Skalierung ueber Godots
/// <c>content_scale_factor</c>, Farben aus derselben Farbwelt des Core, Schriften dieselben Dateien wie im Werkzeug.
/// </summary>
internal sealed class GodotWeg : IWeg
{
    private E.ScrollViewer _rollen = null!;
    private Node _wirt = null!;
    private ConfirmationDialog? _dialog;
    private Theme _thema = null!;

    public void Bauen(Node wirt, IReadOnlyList<QuestKarten.Karte> karten, double skala, bool dunkel)
    {
        _wirt = wirt;
        var palette = Farbwelt.Berechne(dunkel ? Farbwelt.Dunkel : Farbwelt.Hell, Farbwelt.StandardGrundfarbe, Farbwelt.StandardHintergrund);
        E.Farben.Palette = palette;
        wirt.GetWindow().ContentScaleFactor = (float)skala;
        var schriften = new Schriften();
        _thema = E.Thema.Bauen(schriften, palette);
        var wurzel = new PanelContainer { Theme = _thema };
        wurzel.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        wurzel.AddThemeStyleboxOverride("panel", new StyleBoxFlat { BgColor = E.Farben.Von("bg") });
        var liste = new E.StackPanel { Spacing = 4 };
        foreach (var k in karten)
        {
            liste.Children.Add(Zeile(k));
        }
        _rollen = new E.ScrollViewer { Content = new E.Border { Padding = 12, Child = liste } };
        wurzel.AddChild(_rollen);
        wirt.AddChild(wurzel);
    }

    private static Control Zeile(QuestKarten.Karte q)
    {
        var t = new E.TextBlock(q.Titel, "Klein", fett: true);
        var u = new E.TextBlock(q.Unter, "Klein", farbe: "muted");
        var k = new E.Button { Content = new E.StackPanel { Spacing = 2, Children = { t, u } }, Padding = (8, 6), Flaeche = "card" };
        k.Vorlese(q.Titel + ". " + q.Unter);
        var farbe = q.Marke switch { "ae" => "accent", "dpa" => "purple", "dv" => "green", _ => "cyan" };
        var marke = new E.Border
        {
            Child = new E.TextBlock(q.Marke.ToUpperInvariant(), "Klein", fett: true, farbe: farbe, umbruch: false),
            Ecken = 8,
            Padding = 0,
            Rand = farbe,
            Flaeche = "card_alt",
        };
        marke.InnenAbstand(8, 2);
        marke.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        return new E.Grid { ColumnSpacing = 6, Children = { k, marke } };
    }

    public double SichtHoehe => _rollen.Size.Y * _rollen.GetWindow().ContentScaleFactor;

    public double GesamtHoehe => _rollen.GetVScrollBar().MaxValue * _rollen.GetWindow().ContentScaleFactor;

    public void Rollen(double y) => _rollen.ScrollVertical = (int)Math.Round(y / _rollen.GetWindow().ContentScaleFactor);

    public void DialogOeffnen()
    {
        var feld = new E.TextBox { Text = "Neue Quest" };
        _dialog = new ConfirmationDialog { Title = "Quest umbenennen", OkButtonText = "Übernehmen", CancelButtonText = "Abbrechen", Theme = _thema, TransparentBg = true };
        _dialog.AddChild(feld);
        _dialog.RegisterTextEnter(feld);
        _wirt.AddChild(_dialog);
        _dialog.PopupCentered(new Vector2I(420, 0));
        feld.GrabFocus();
    }

    public void DialogSchliessen()
    {
        _dialog?.Hide();
        _dialog?.QueueFree();
        _dialog = null;
    }
}
