
using Lernplattform.Core.Design;
using Stadtbau.Bausteine;
using Stadtbau.GodotWerkzeug.Flaeche;
using B = Stadtbau.Bausteine;

namespace Stadtbau.GodotWerkzeug.Oberflaechenprobe;

/// <summary>
/// Weg "eigen": die Karten mit dem eigenen Baukasten (Stadtbau.Flaeche) wie im Reiter Quests (Knopf mit Titel und Unterzeile,
/// daneben die Marke der Fachrichtung, <c>Hauptansicht.ListenZeile</c>/<c>FrMarke</c>), gezeichnet von der <see cref="Buehne"/>
/// wie im Werkzeug. Der Dialog ist der Dialog des Werkzeugs (<see cref="B.Dialog"/>) mit einem Textfeld.
/// </summary>
internal sealed class EigenWeg : IWeg
{
    private Buehne _buehne = null!;
    private B.ScrollViewer _rollen = null!;

    public void Bauen(Godot.Node wirt, IReadOnlyList<QuestKarten.Karte> karten, double skala, bool dunkel)
    {
        B.Dispatcher.UIThread.Uhr = () => Godot.Time.GetTicksUsec() / 1000.0;
        StadtbauApp.Einrichten();
        if (dunkel)
        {
            FarbenAnwenden.Anwenden(Farbwelt.Berechne(Farbwelt.Dunkel, Farbwelt.StandardGrundfarbe, Farbwelt.StandardHintergrund));
        }
        B.Plattform.Aktuell = new GodotPlattform();
        _buehne = new Buehne();
        wirt.AddChild(_buehne);
        _buehne.Skala = skala;
        var liste = new StackPanel { Spacing = 4 };
        foreach (var k in karten)
        {
            liste.Children.Add(Zeile(k));
        }
        _rollen = new B.ScrollViewer { Content = new Border { Padding = new Thickness(12), Child = liste } };
        var ebene = new Panel { IsVisible = false };
        Dialog.Ebene(ebene);
        _buehne.Wurzel.Inhalt = new Panel
        {
            Children = { new Border { Child = _rollen }.Farbe(Border.BackgroundProperty, "Pinsel.bg"), ebene },
        };
    }

    private static Control Zeile(QuestKarten.Karte q)
    {
        var t = Schrift.Text(q.Titel, "Klein", FontWeight.Bold);
        t.TextWrapping = TextWrapping.Wrap;
        var u = Schrift.Text(q.Unter, "Klein", farbe: "Pinsel.muted");
        u.TextWrapping = TextWrapping.Wrap;
        var k = new Button
        {
            Content = new StackPanel { Spacing = 2, Children = { t, u } },
            HorizontalAlignment = HorizontalAlignment.Stretch,
            HorizontalContentAlignment = HorizontalAlignment.Stretch,
            Padding = new Thickness(8, 6),
        }.Vorlese(q.Titel + ". " + q.Unter);
        k.Farbe(Button.BackgroundProperty, "Pinsel.card");
        var farbe = "Pinsel." + (q.Marke switch { "ae" => "accent", "dpa" => "purple", "dv" => "green", _ => "cyan" });
        var marke = new Border
        {
            Child = Schrift.Text(q.Marke.ToUpperInvariant(), "Klein", FontWeight.Bold, farbe: farbe),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(8, 2),
            BorderThickness = new Thickness(1),
            VerticalAlignment = VerticalAlignment.Center,
        };
        marke.Farbe(Border.BorderBrushProperty, farbe);
        marke.Farbe(Border.BackgroundProperty, "Pinsel.card_alt");
        Grid.SetColumn(marke, 1);
        return new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), ColumnSpacing = 6, Children = { k, marke } };
    }

    public double SichtHoehe => _rollen.Viewport.Height * _buehne.Skala;

    public double GesamtHoehe => _rollen.Extent.Height * _buehne.Skala;

    public void Rollen(double y) => _rollen.Offset = new B.Vector(0, y / _buehne.Skala);

    public void DialogOeffnen()
    {
        // EE-W3 F3: wie im echten Werkzeug (BlueprintUmbenennenAsync) steht das Feld IN einem Stapel; Dialog.Zeigen sucht das Feld
        // nur unter den Nachfahren des Inhalts und setzt dann Fokus und Markierung (vorher stand das Feld selbst als Inhalt da, darum
        // zeigte das Eigenbau-Bild weder Fokus noch Markierung, anders als das Werkzeug heute)
        var feld = new TextBox { Text = "Neue Quest" };
        _ = Dialog.Zeigen("Quest umbenennen", new StackPanel { Children = { feld } }, "Übernehmen", "Abbrechen");
    }

    public void DialogSchliessen() => Dialog.AlleSchliessen();

    /// <summary>Nichts zu tun: die Buehne des Werkzeugs verkleinert die Flaeche um die Tastatur selbst.</summary>
    public void Tastatur(int hoehe)
    {
    }
}
