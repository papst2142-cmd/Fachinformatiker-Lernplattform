using Godot;
using Lernplattform.Core.Design;
using Lernplattform.Core.Hilfe;

namespace Lernplattform.GodotLernen.Seiten;

/// <summary>
/// U2 (EE-W31): Hilfe wie Views/HilfeSeite der App: Kopfkarte (Titel, Untertitel, Einleitung, "Rundgang starten") mit gruener Marke,
/// darunter alle Abschnitte aus <see cref="HilfeTexte"/> als <see cref="Klappe"/> mit der Farbe aus HELP_ACCENTS. Beim Zeigen ist alles
/// eingeklappt; ein Suchtreffer klappt seinen Abschnitt auf und rollt ihn nach oben (10 Punkte Abstand).
/// </summary>
internal sealed partial class HilfeSeite : ScrollContainer
{
    private readonly Dictionary<string, Klappe> _klappen = new(StringComparer.Ordinal);
    private readonly VBoxContainer _liste;

    /// <summary>HELP_ACCENTS (wie HilfeSeite.Farbe der App), Name der Farbe der Farbwelt.</summary>
    public static string Farbe(string id) => id switch
    {
        "lernen" or "update" => "accent",
        "pruefung" or "fortschritt" => "purple",
        "rechner" => "green",
        "spiel" or "sicherung" => "accent2",
        "problem" => "orange",
        "schutzprogramm" => "red",
        _ => "accent",
    };

    public HilfeSeite(Palette p, Action rundgangStarten)
    {
        HorizontalScrollMode = ScrollMode.Disabled;
        SizeFlagsHorizontal = SizeFlagsVertical = SizeFlags.ExpandFill;
        AddThemeStyleboxOverride("panel", new StyleBoxFlat { BgColor = AppStil.F(p, "bg") });
        var rand = new MarginContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        foreach (var seite in (string[])["left", "right", "top", "bottom"])
        {
            rand.AddThemeConstantOverride("margin_" + seite, 16);
        }
        var liste = _liste = AppStil.Stapel(14);
        liste.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        rand.AddChild(liste);
        AddChild(rand);
        AppStil.RandNebenLeiste(this, rand);   // A 1.68.3: Scrollleiste ueber dem Rand wie die App

        var starten = AppStil.Knopf(RundgangTexte.RundgangStarten, false, p);
        starten.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        starten.Pressed += rundgangStarten;
        var kopf = AppStil.Stapel(8);
        kopf.AddChild(AppStil.Text(RundgangTexte.HilfeTitel, AppStil.Gross, true, AppStil.F(p, "text")));
        kopf.AddChild(AppStil.Text(RundgangTexte.HilfeUntertitel, AppStil.Klein, false, AppStil.F(p, "muted")));
        kopf.AddChild(new LernText(HilfeTexte.Einleitung, AppStil.Normal, false, AppStil.F(p, "text_dim")));
        // Schrift.Knopf der App hat Rand 8 rechts und unten
        var knopfRand = new MarginContainer();
        knopfRand.AddThemeConstantOverride("margin_bottom", 8);
        knopfRand.AddChild(starten);
        kopf.AddChild(knopfRand);
        liste.AddChild(AppStil.Karte(MitMarke(kopf, AppStil.F(p, "green")), p));
        foreach (var abschnitt in HilfeTexte.Abschnitte)
        {
            var titel = MitMarke(new LernText(abschnitt.Titel, AppStil.Mittel, true, AppStil.F(p, "text")), AppStil.F(p, Farbe(abschnitt.Id)));
            var klappe = new Klappe(p, titel, new LernText(abschnitt.Text, AppStil.Normal, false, AppStil.F(p, "text_soft")), abschnitt.Titel);
            _klappen[abschnitt.Id] = klappe;
            liste.AddChild(klappe);
        }
    }

    /// <summary>Marke links (Breite 4, Ecken 2, Rand 0/2/12/2) wie MitMarke der App.</summary>
    private static Control MitMarke(Control inhalt, Color farbe)
    {
        var zeile = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        zeile.AddThemeConstantOverride("separation", 12);
        var marke = new Panel { CustomMinimumSize = new Vector2(4, 0), MouseFilter = MouseFilterEnum.Ignore };
        var stil = new StyleBoxFlat { BgColor = farbe };
        stil.SetCornerRadiusAll(2);
        marke.AddThemeStyleboxOverride("panel", stil);
        var markenRand = new MarginContainer { MouseFilter = MouseFilterEnum.Ignore };
        markenRand.AddThemeConstantOverride("margin_top", 2);
        markenRand.AddThemeConstantOverride("margin_bottom", 2);
        markenRand.AddChild(marke);
        inhalt.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        zeile.AddChild(markenRand);
        zeile.AddChild(inhalt);
        return zeile;
    }

    /// <summary>Abschnitte (fuer Proben und Suche).</summary>
    public IReadOnlyDictionary<string, Klappe> Klappen => _klappen;

    /// <summary>reset_folds: beim Zeigen der Hilfe alles einklappen und nach oben.</summary>
    public void Gezeigt()
    {
        foreach (var klappe in _klappen.Values)
        {
            klappe.Offen = false;
        }
        ScrollVertical = 0;
    }

    /// <summary>open_section (Suche): Abschnitt aufklappen und oben (10 Punkte Abstand) zeigen.</summary>
    public void Oeffnen(string id)
    {
        if (!_klappen.TryGetValue(id, out var klappe))
        {
            return;
        }
        klappe.Offen = true;
        Callable.From(() =>
        {
            var y = klappe.GlobalPosition.Y - _liste.GlobalPosition.Y;
            ScrollVertical = (int)Math.Max(0, y - 10);
        }).CallDeferred();
    }
}
