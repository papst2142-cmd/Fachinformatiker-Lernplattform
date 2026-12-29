namespace Lernplattform.GodotTeil;

/// <summary>Art eines Bausteins fuer die Layoutpruefung im Godot-Baum.</summary>
public enum LayoutArt
{
    /// <summary>Label oder RichTextLabel.</summary>
    Text,
    /// <summary>Button, CheckBox, OptionButton (bedienbar, mit Beschriftung).</summary>
    Knopf,
    /// <summary>LineEdit oder TextEdit.</summary>
    Feld,
    /// <summary>Senkrechte Scrollleiste eines ScrollContainer.</summary>
    LeisteSenkrecht,
    /// <summary>Waagrechte Scrollleiste eines ScrollContainer.</summary>
    LeisteWaagrecht,
    /// <summary>Fenster (Window/Popup) mit Bildlauf.</summary>
    Fenster,
    /// <summary>Anderer sichtbarer Baustein ohne Kinder (Bild, Flaeche, Symbol).</summary>
    Sonst,
}

/// <summary>Rechteck in Bildpunkten des Fensters.</summary>
public readonly record struct LayoutRechteck(float X, float Y, float B, float H)
{
    public float Rechts => X + B;

    public float Unten => Y + H;

    public bool Schneidet(LayoutRechteck o, float tol) =>
        MathF.Min(Rechts, o.Rechts) - MathF.Max(X, o.X) > tol && MathF.Min(Unten, o.Unten) - MathF.Max(Y, o.Y) > tol;
}

/// <summary>
/// Ein sichtbarer Baustein, wie ihn der Sammler im Godot-Baum liest (<c>Lernen/LayoutSammler.cs</c>).
/// <paramref name="Umbruchstellen"/>: Zeichenstelle, an der eine neue Zeile beginnt (aus dem TextServer, wie Godot den Text
/// wirklich bricht); leer bei einzeiligem Text. <paramref name="TextBreite"/>: Breite des Texts in einer Zeile (nur bei Text ohne
/// Umbruch geprueft). <paramref name="Kasten"/>: naechster Kasten mit Hintergrund (PanelContainer/Panel mit gefuelltem Stil, die
/// "Karte" der App) im Inneren ohne Rand, sonst null. <paramref name="Rollbereich"/>: sichtbarer Bereich des naechsten
/// ScrollContainer (Leisten: ihr eigener Bereich). <paramref name="WaagrechtRollbar"/>: liegt in einem seitlich verschiebbaren Bereich.
/// <paramref name="Leistenknoepfe"/>: Scrollleiste mit Pfeilknoepfen (Symbol increment/decrement im Stil).
/// <paramref name="Versatz"/>: nur Fenster, wie weit sein Bildlauf von oben weg steht.
/// </summary>
public sealed record LayoutTeil(
    LayoutArt Art,
    string Name,
    LayoutRechteck Lage,
    string Text = "",
    bool Umbruch = false,
    IReadOnlyList<int>? Umbruchstellen = null,
    float TextBreite = 0,
    LayoutRechteck? Kasten = null,
    LayoutRechteck? Rollbereich = null,
    bool WaagrechtRollbar = false,
    bool Bedienbar = false,
    string Barrierename = "",
    bool NurLesen = false,
    bool Leistenknoepfe = false,
    float Versatz = 0);

/// <summary>
/// Eine Engine U6 (Plan EE-12, Teil GU, Weisungen GU-45cg/45ci): die Layoutpruefung der Lernplattform (Avalonia,
/// <c>App/Messung/Layoutpruefung.cs</c>, Regeln 1 bis 14, REGELN "Oberflaeche der Lernplattform und Layoutpruefung") gleich streng
/// auf dem Godot-Baum. Reines C#, damit die Tests jede Regel mit Gegenprobe pruefen; der Sammler liest nur Lagen und Texte.
/// (1) kein Wort wird mitten im Wort getrennt, (2) kein Knopf ragt aus seiner Karte, (3) keine einzeilige Beschriftung ist
/// abgeschnitten, (4) kein Text und kein Knopf ragt ueber den rechten Fensterrand, (5) jede Scrollleiste ist schmal (hoechstens
/// <see cref="LeisteDicke"/>) und ohne Pfeilknoepfe, (6) nichts Sichtbares liegt unter einer senkrechten Scrollleiste, (7) ein Fenster
/// beginnt oben, (8) Tabellen: gibt es im Godot-Baum noch nicht (kommen mit U2/U3, dann hier mit eigener Art), (9) eine waagrechte
/// Scrollleiste liegt nie ueber einer Textzeile, (10) kein Eingabefeld ragt aus seiner Karte, (11) jedes bedienbare Element hat
/// einen Namen fuer den Bildschirmleser, (12) Nur-Lese-Felder nur aus <see cref="NurLesenErlaubt"/>, (13) "Zurueck"/Geld der
/// Spiel-Tafel: die Tafel ist im Godot-Spiel nicht vorhanden (Spiel-Handy und Laeden laufen in der Stadt-Oberflaeche), (14) kein
/// Text ragt links aus dem Fenster oder links/rechts aus seinem Kasten.
/// </summary>
public static class LayoutRegeln
{
    /// <summary>Wie die App (Layoutpruefung.Toleranz): halber Bildpunkt.</summary>
    public const float Toleranz = 0.5f;

    /// <summary>Dicke der Scrollleisten (App.axaml, Weisung P8-10).</summary>
    public const float LeisteDicke = 6;

    /// <summary>(12) Texte, die man kopieren koennen soll (wie die App: Datenbank-Pfad, Diagnose-Bericht, Ergebnis der Sicherung).</summary>
    public static readonly string[] NurLesenErlaubt =
        [Core.Texte.LoeschenTexte.DatenbankTitel, Core.Texte.DiagnoseTexte.Titel, Core.Texte.VorleseTexte.SicherungErgebnis];

    /// <summary>Leere Liste = alles in Ordnung, sonst je Fund ein Satz (mit Nummer der Regel).</summary>
    public static List<string> Pruefe(IReadOnlyList<LayoutTeil> teile, float fensterBreite)
    {
        var funde = new List<string>();
        foreach (var t in teile)
        {
            if (t.Lage.B <= 0)
            {
                continue;
            }
            switch (t.Art)
            {
                case LayoutArt.Text:
                    Text(t, funde);
                    break;
                case LayoutArt.Knopf:
                    if (t.Kasten is { } karte && (t.Lage.X < karte.X - Toleranz || t.Lage.Rechts > karte.Rechts + Toleranz))
                    {
                        funde.Add($"(2) Knopf ragt aus der Karte: {t.Name} ({t.Lage.X:F0}..{t.Lage.Rechts:F0} von {karte.X:F0}..{karte.Rechts:F0})");
                    }
                    break;
                case LayoutArt.Feld:
                    if (t.Kasten is { } k && (t.Lage.X < k.X - Toleranz || t.Lage.Rechts > k.Rechts + Toleranz))
                    {
                        funde.Add($"(10) Feld ragt aus der Karte: {t.Name} ({t.Lage.X:F0}..{t.Lage.Rechts:F0} von {k.X:F0}..{k.Rechts:F0})");
                    }
                    if (t.NurLesen && !NurLesenErlaubt.Contains(t.Barrierename))
                    {
                        funde.Add($"(12) Nur-Lese-Feld statt Text: {t.Name} \"{Kurz(t.Text)}\"");
                    }
                    break;
                case LayoutArt.LeisteSenkrecht:
                case LayoutArt.LeisteWaagrecht:
                    Leiste(t, teile, funde);
                    break;
                case LayoutArt.Fenster:
                    if (t.Versatz > Toleranz)
                    {
                        funde.Add($"(7) Fenster beginnt nicht oben: {t.Name} (gerollt um {t.Versatz:F0})");
                    }
                    break;
            }
            if (t.Art is LayoutArt.Text or LayoutArt.Knopf && t.Lage.Rechts > fensterBreite + Toleranz && !t.WaagrechtRollbar)
            {
                funde.Add($"(4) ragt ueber den Rand: {t.Name} ({t.Lage.Rechts:F0} > {fensterBreite:F0})");
            }
            if (t.Art is LayoutArt.Text && !t.WaagrechtRollbar && AusDemKasten(t) is { } aus)
            {
                funde.Add($"(14) ragt aus dem Kasten: {t.Name} ({aus})");
            }
            if (t.Bedienbar && !Brauchbar(t.Barrierename))
            {
                funde.Add($"(11) ohne Namen fuer den Bildschirmleser: {t.Name}" + (string.IsNullOrWhiteSpace(t.Barrierename) ? "" : $" (liest \"{t.Barrierename}\")"));
            }
        }
        return funde;
    }

    /// <summary>
    /// (11) wie die App (Namenspruefung.Brauchbar): ein Name taugt nur mit Buchstaben oder Ziffern ausserhalb der Symbolschrift
    /// (privater Bereich klingt im Bildschirmleser nach nichts) und ist kein Typname.
    /// </summary>
    public static bool Brauchbar(string? name) =>
        !string.IsNullOrWhiteSpace(name)
        && !System.Text.RegularExpressions.Regex.IsMatch(name, @"^(Godot|Lernplattform|System)(\.[A-Za-z_][A-Za-z0-9_`]*)+$")
        && name.EnumerateRunes().Any(r => System.Text.Rune.IsLetterOrDigit(r) && r.Value is not (>= 0xE000 and <= 0xF8FF or >= 0xF0000));

    private static void Text(LayoutTeil t, List<string> funde)
    {
        if (t.Text.Length == 0)
        {
            return;
        }
        if (!t.Umbruch)
        {
            if (t.TextBreite > t.Lage.B + Toleranz && !t.WaagrechtRollbar)
            {
                funde.Add($"(3) abgeschnitten: \"{Kurz(t.Text)}\" ({t.TextBreite:F0} > {t.Lage.B:F0})");
            }
            return;
        }
        foreach (var ende in t.Umbruchstellen ?? [])
        {
            if (ende <= 0 || ende >= t.Text.Length)
            {
                continue;
            }
            if (char.IsLetterOrDigit(t.Text[ende - 1]) && char.IsLetterOrDigit(t.Text[ende]))
            {
                funde.Add($"(1) Wort getrennt: \"{Wort(t.Text, ende)}\" in \"{Kurz(t.Text)}\"");
            }
        }
    }

    private static void Leiste(LayoutTeil t, IReadOnlyList<LayoutTeil> teile, List<string> funde)
    {
        var senkrecht = t.Art == LayoutArt.LeisteSenkrecht;
        var dicke = senkrecht ? t.Lage.B : t.Lage.H;
        if (dicke > LeisteDicke + Toleranz)
        {
            funde.Add($"(5) Scrollleiste nicht schmal: {dicke:F0} > {LeisteDicke:F0}");
        }
        if (t.Leistenknoepfe)
        {
            funde.Add("(5) Scrollleiste mit Pfeilknoepfen");
        }
        // (6) senkrecht: nichts Sichtbares darunter; (9) waagrecht: keine Textzeile darunter. Nur Bausteine im selben sichtbaren
        // Bereich zaehlen (was ausserhalb gerollt ist, sieht man nicht)
        foreach (var o in teile)
        {
            if (ReferenceEquals(o, t) || o.Art is LayoutArt.LeisteSenkrecht or LayoutArt.LeisteWaagrecht or LayoutArt.Fenster || o.Lage.B <= 0 || o.Lage.H <= 0)
            {
                continue;
            }
            if (!senkrecht && o.Art != LayoutArt.Text)
            {
                continue;
            }
            var sichtbar = t.Rollbereich is { } r ? Schnitt(o.Lage, r) : o.Lage;
            if (sichtbar is { } s && s.Schneidet(t.Lage, Toleranz))
            {
                funde.Add(senkrecht
                    ? $"(6) liegt unter der Scrollleiste: {o.Name}"
                    : $"(9) Scrollleiste ueber Text: \"{Kurz(o.Text)}\"");
            }
        }
    }

    private static LayoutRechteck? Schnitt(LayoutRechteck a, LayoutRechteck b)
    {
        var x = MathF.Max(a.X, b.X);
        var y = MathF.Max(a.Y, b.Y);
        var r = MathF.Min(a.Rechts, b.Rechts);
        var u = MathF.Min(a.Unten, b.Unten);
        return r > x && u > y ? new LayoutRechteck(x, y, r - x, u - y) : null;
    }

    /// <summary>(14) Text links ausserhalb des Fensters oder links/rechts ausserhalb seines Kastens; null = passt.</summary>
    private static string? AusDemKasten(LayoutTeil t)
    {
        if (t.Lage.X < -Toleranz)
        {
            return $"links {t.Lage.X:F0} < 0 (Fenster)";
        }
        if (t.Kasten is { } k && (t.Lage.X < k.X - Toleranz || t.Lage.Rechts > k.Rechts + Toleranz))
        {
            return $"{t.Lage.X:F0}..{t.Lage.Rechts:F0} von {k.X:F0}..{k.Rechts:F0}";
        }
        return null;
    }

    private static string Wort(string text, int stelle)
    {
        var a = stelle;
        while (a > 0 && char.IsLetterOrDigit(text[a - 1]))
        {
            a--;
        }
        var e = stelle;
        while (e < text.Length && char.IsLetterOrDigit(text[e]))
        {
            e++;
        }
        return text[a..e];
    }

    private static string Kurz(string text) => text.Length <= 40 ? text : text[..40] + "…";
}
