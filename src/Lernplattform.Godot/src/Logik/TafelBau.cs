using Lernplattform.Core.Design;

namespace Lernplattform.GodotTeil.TafelModell;

/// <summary>
/// Phase 2 Teil P2-C: dieselben Bausteine wie <c>Lernplattform.Spiel.Tafel.Bau</c> der App (ui.py: text, label, Card,
/// GradientButton, GradientBar, PillGroup, entry, as_button), Groessen und Farben gleich. Farben kommen als Name der Farbwelt
/// ("accent"), als fester Wert ("#22D3EE") oder als Schluessel ("Pinsel.text"); gezeichnet wird im Godot-Teil.
/// </summary>
public static class Bau
{
    /// <summary>Farbwelt der Tafel (im Godot-Teil aus den Optionen der App, Vorgabe wie die App beim Start).</summary>
    public static Palette Farben { get; set; } =
        Farbwelt.Berechne(Farbwelt.Dunkel, Farbwelt.StandardGrundfarbe, Farbwelt.StandardHintergrund);

    /// <summary>C[name]: Farbe der aktuellen Farbwelt.</summary>
    public static string C(string name) => Farben.Farben.TryGetValue(name, out var hex) ? hex : "#808080";

    public static string Mix(string a, string b, double t) => Farbwelt.Mischen(Hex(a), Hex(b), t);

    public static string Hell(string farbe, double anteil = 0.15) => Mix(farbe, "#FFFFFF", anteil);

    /// <summary>Hexwert zu einem Farbnamen, Hexwert oder Schluessel ("Pinsel.x"). Verlaeufe: erste Farbe.</summary>
    public static string Hex(string farbe)
    {
        if (farbe.StartsWith('#'))
        {
            return farbe;
        }
        if (farbe.StartsWith("Verlauf", StringComparison.Ordinal) && farbe.IndexOf('.') is > 0 and var p
            && Farben.Verlaeufe.TryGetValue(farbe[(p + 1)..], out var v))
        {
            return Hex(v.Von);
        }
        return C(farbe.StartsWith("Pinsel.", StringComparison.Ordinal) ? farbe["Pinsel.".Length..] : farbe);
    }

    /// <summary>Verlauf (von, bis) als Hexwerte, falls <paramref name="farbe"/> einer ist ("Verlauf.primary", "VerlaufW.success").</summary>
    public static (string Von, string Bis)? VerlaufVon(string farbe) =>
        farbe.StartsWith("Verlauf", StringComparison.Ordinal) && farbe.IndexOf('.') is > 0 and var p
            && Farben.Verlaeufe.TryGetValue(farbe[(p + 1)..], out var v) ? (Hex(v.Von), Hex(v.Bis)) : null;

    /// <summary>Pinsel der App: hier bleibt die Farbe ein Name (gezeichnet wird im Godot-Teil).</summary>
    public static string Pinsel(string farbe) => farbe;

    /// <summary>Ton der App (Ressourcen-Schluessel): hier dieselbe Farbe.</summary>
    public static string Ton(string farbe) => farbe;

    public static TextBlock T(string text, double groesse = 14, string farbe = "text", bool fett = false) =>
        new() { Text = text, Groesse = groesse, Farbe = farbe, Fett = fett };

    public static TextBlock Label(string text, string farbe = "muted") =>
        T(Core.Texte.Beschriftungen.Gross(text), 11, farbe, true);

    public static Karte Karte(string titel, IEnumerable<Control?> inhalt, string akzent = "accent", string? unter = null, Control? aktion = null) =>
        new()
        {
            Titel = titel,
            Unter = string.IsNullOrEmpty(unter) ? null : unter,
            Akzent = akzent,
            Aktion = aktion,
            Child = Stapel(10, inhalt),
            Background = "card",
            BorderBrush = "border",
            BorderThickness = new Thickness(1),
            CornerRadius = 16,
            Padding = new Thickness(16),
        };

    public static StackPanel Stapel(double abstand, IEnumerable<Control?> inhalt)
    {
        var stapel = new StackPanel { Spacing = abstand };
        stapel.Children.AddRange(inhalt.OfType<Control>());
        return stapel;
    }

    public static StackPanel Stapel(params Control?[] inhalt) => Stapel(6, inhalt);

    public static WrapPanel Reihe(IEnumerable<Control?> teile)
    {
        var reihe = new WrapPanel();
        reihe.Children.AddRange(teile.OfType<Control>());
        return reihe;
    }

    public static WrapPanel Reihe(params Control?[] teile) => Reihe((IEnumerable<Control?>)teile);

    /// <summary>Links ein Teil, das den Platz nimmt, rechts ein schmales (Spalten "Auto,*,Auto").</summary>
    public static Grid Zeile(Control links, Control? rechts, double abstand = 10, Control? vorne = null)
    {
        var raster = new Grid { ColumnDefinitions = ["Auto", "*", "Auto"], ColumnSpacing = abstand };
        if (vorne is not null)
        {
            vorne.VerticalAlignment = VerticalAlignment.Center;
            raster.Children.Add(vorne);
        }
        links.VerticalAlignment = VerticalAlignment.Center;
        Grid.SetColumn(links, 1);
        raster.Children.Add(links);
        if (rechts is not null)
        {
            rechts.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(rechts, 2);
            raster.Children.Add(rechts);
        }
        return raster;
    }

    public static Button Knopf(string text, Action? klick, string art = "primary", double hoehe = 46, bool frei = true) =>
        new() { Text = text, Klick = klick, Art = art, Hoehe = hoehe, IsEnabled = frei, Opacity = frei ? 1.0 : 0.4, Name = text, Margin = new Thickness(0, 0, 8, 8) };

    public static Control Balken(string name, string a, string b, double prozent, string wert = "", bool untereinander = false) =>
        new Balken
        {
            Titel = name,
            Von = a,
            Bis = b,
            Anteil = (int)Math.Round(Math.Max(0, Math.Min(100, prozent)) * 10, MidpointRounding.ToEven),
            Wert = wert,
            Untereinander = untereinander,
            Name = name + " " + wert,
        };

    public static Pillen Pillen(IEnumerable<(string Wert, string Text)> optionen, string gewaehlt, Action<string> geaendert) =>
        new(optionen, gewaehlt, geaendert);

    public static TextBox Eingabe(string wert, string? hinweis = null, Action<string>? geaendert = null, int laenge = 0) =>
        new() { Text = wert, PlaceholderText = hinweis, Geaendert = geaendert, MaxLength = laenge, Name = hinweis };

    public static Border Flaeche(Control inhalt, string hinten = "card_alt", string rand = "border", Action? klick = null,
        double ecken = 12, Thickness? innen = null, double randBreite = 1) =>
        new()
        {
            Child = inhalt,
            Background = hinten,
            BorderBrush = rand,
            Klick = klick,
            CornerRadius = ecken,
            Padding = innen ?? new Thickness(12, 10),
            BorderThickness = new Thickness(randBreite),
        };

    public static Border Hinweis(IEnumerable<Control?> inhalt, string farbe = "purple") =>
        Flaeche(Stapel(4, inhalt), Mix("card", farbe, 0.1), Mix(farbe, "card", 0.45), innen: new Thickness(12));

    public static Border Strich(string farbe, double breite = 4, double hoehe = 40) =>
        new() { Width = breite, Height = hoehe, CornerRadius = 2, Background = farbe };

    public static string Euro(object? wert) => Core.Spiel.PyFormat.GanzPunkt(wert) + " €";

    /// <summary>Hinweis unten (app.toast) in der Farbe des Spiels.</summary>
    public static void Hinweisen(string text, string farbe = "yellow") => Kurzhinweis.Zeigen(text, farbe);
}

/// <summary>Kurzer Hinweis unten (wie Kurzhinweis der App); der Godot-Teil zeigt ihn, Tests lesen ihn.</summary>
public static class Kurzhinweis
{
    public static event Action<string, string>? Gezeigt;

    /// <summary>Letzter Hinweis (Text, Farbe), fuer Tests und den Spieltest.</summary>
    public static (string Text, string Farbe)? Letzter { get; private set; }

    public static void Zeigen(string text, string farbe)
    {
        Letzter = (text, farbe);
        Gezeigt?.Invoke(text, farbe);
    }
}

/// <summary>Fenster mit Knoepfen (Dialog.Zeigen der App). Der Godot-Teil setzt <see cref="Anzeige"/>; ohne Anzeige: Knopf 0.</summary>
public static class Dialog
{
    public const string Ok = "OK";

    /// <summary>(Titel, Inhalt als Text oder Baustein, Knoepfe) -> Nummer des Knopfs (-1 = geschlossen).</summary>
    public static Func<string, object, IReadOnlyList<string>, Task<int>>? Anzeige { get; set; }

    public static Task<int> Zeigen(string titel, object inhalt, params string[] knoepfe) =>
        Anzeige?.Invoke(titel, inhalt, knoepfe) ?? Task.FromResult(0);
}

/// <summary>Schriftstufe der Tafel (Schrift.Faktor der App, Stufe aus den Optionen).</summary>
public static class Schrift
{
    /// <summary>Ab diesem Faktor stehen Teile untereinander (Card.STACK_FACTOR).</summary>
    public const double UntereinanderAb = 1.3;

    public static double Faktor { get; set; } = 1;

    /// <summary>Ab 160 % (ui.large()), wie Schrift.GrossAb der App.</summary>
    public const double GrossAb = 1.6;

    public static bool Gross => Faktor >= GrossAb;
}
