using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Media;
using Avalonia.VisualTree;

namespace Lernplattform.Messung;

/// <summary>
/// Phase 1, K5 (Sammelliste Nr. 5 und 6): prueft eine gezeichnete Seite auf
/// (1) Woerter, die mitten im Wort umbrechen, (2) Knoepfe, die aus ihrer Karte
/// ragen, (3) abgeschnittene einzeilige Beschriftungen und (4) Inhalte, die
/// ueber den rechten Fensterrand hinausgehen. Liefert je Fund eine Zeile.
/// A 0.15.0 (Weisung P8-10): (5) jede sichtbare Scrollleiste traegt den schmalen Stil aus App.axaml
/// (hoechstens 6 px dick, keine Pfeilknoepfe).
/// FW6 (Weisung P11-12): (6) nichts Sichtbares liegt unter der senkrechten Scrollleiste eines Fensters (Sammelliste 61),
/// (7) ein Fenster (Dialog) beginnt oben beim Titel (Sammelliste 62), (8) Tabellen brechen nie um und zeigen
/// "→ wischen" genau dann, wenn sie breiter als ihr Bereich sind (Sammelliste 177 Teil 2).
/// FW7 Nachbesserung (Weisung P11-14): (9) die waagrechte Scrollleiste jedes wischbaren Kastens (Tabelle,
/// Ergebnis- und Rechenweg-Kasten der Rechner, jeder andere seitlich verschiebbare Bereich) liegt unter dem Text,
/// nie ueber einer Zeile.
/// FW9 (Weisung P11-17): (6) gilt auch fuer die Seiten selbst (Sammelliste 192); (10) kein Eingabefeld ragt aus
/// seiner Karte (Sammelliste 194).
/// Phase 11 W2 (Weisung P11-20): (11) jedes bedienbare Element hat einen Namen fuer den Screenreader
/// (<see cref="Namenspruefung"/>).
/// Welle A 0.81.0 (Weisung P12-273): (13) „Zurück“ jeder offenen Spiel-Tafel steht fest oben (<c>SpielTafel.ZurueckFund</c>);
/// seit A 0.90.0 (Sammelliste 381) auch das Geld jeder Seite mit Einkauf daneben (<c>SpielTafel.GeldFund</c>).
/// Pruefung 2026 (Weisung L-23): (14) kein Text ragt links aus dem Fenster oder aus seinem Kasten.
/// </summary>
public static class Layoutpruefung
{
    private const double Toleranz = 0.5;

    public static List<string> Pruefe(Control wurzel)
    {
        var funde = new List<string>();
        var breite = wurzel.Bounds.Width;
        foreach (var element in wurzel.GetVisualDescendants().OfType<Control>())
        {
            if (!element.IsEffectivelyVisible || element.Bounds.Width <= 0)
            {
                continue;
            }
            switch (element)
            {
                case TextBlock text:
                    PruefeText(text, funde);
                    break;
                case Button knopf:
                    PruefeKnopf(knopf, funde);
                    break;
                case TextBox feld:
                    PruefeFeld(feld, funde);
                    PruefeNurLesen(feld, funde);
                    break;
                case ScrollBar leiste:
                    PruefeLeiste(leiste, funde);
                    PruefeUnterLeiste(leiste, wurzel, funde);
                    PruefeUeberText(leiste, funde);
                    break;
                case Views.Tabellenkasten tabelle:
                    PruefeTabelle(tabelle, funde);
                    break;
            }
            if (element is TextBlock or Button && element.TranslatePoint(new Point(element.Bounds.Width, 0), wurzel) is { } rechts
                && rechts.X > breite + Toleranz && !InWaagrechtVerschiebbar(element, wurzel))
            {
                funde.Add($"ragt ueber den Rand: {Name(element)} ({rechts.X:F0} > {breite:F0})");
            }
            // Pruefung 2026 (Weisung L-23, Fund F-K4-1): (14) kein Text ragt links aus dem Fenster oder aus seinem Kasten (Border
            // mit Hintergrund: Karte, Zeile); bisher prueften (3)/(4) nur den rechten Rand, ein zu breiter Text in einer
            // zentrierten Spalte rutschte unbemerkt nach links hinaus
            if (element is TextBlock aus && !InWaagrechtVerschiebbar(element, wurzel) && AusDemKasten(aus, wurzel, breite) is { } kasten)
            {
                funde.Add($"ragt aus dem Kasten: {Name(element)} ({kasten})");
            }
        }
        // Phase 11 W2 (Weisung P11-20): (11) jedes bedienbare Element hat einen Namen fuer den Screenreader
        Namenspruefung.Pruefe(wurzel, funde);
        // Welle A 0.81.0 (Weisung P12-273, Nico 5a): (13) in jeder offenen Spiel-Tafel steht „Zurueck“ fest oben, auch ganz
        // nach unten gerollt
        foreach (var tafel in wurzel.GetVisualDescendants().OfType<Spiel.Tafel.SpielTafel>().Where(t => t.IsEffectivelyVisible && t.Bounds.Width > 0))
        {
            if (tafel.ZurueckFund() is { } fund)
            {
                funde.Add("Spiel-Tafel: " + fund);
            }
            // Sammelliste 381 (Weisung P12-298): in jedem Laden das Geld fest oben neben „Zurueck“
            if (tafel.GeldFund() is { } geld)
            {
                funde.Add("Spiel-Tafel: " + geld);
            }
        }
        if (Views.Dialog.Offen is { IsEffectivelyVisible: true } fenster && fenster.GetVisualAncestors().Contains(wurzel)
            && fenster.GetVisualDescendants().OfType<ScrollViewer>().FirstOrDefault() is { } rollen && rollen.Offset.Y > Toleranz)
        {
            funde.Add($"Fenster beginnt nicht oben: {Name(fenster)} (gerollt um {rollen.Offset.Y:F0})");
        }
        return funde;
    }

    /// <summary>
    /// A 0.61.0 (Sammelliste 284): (12) ein Text, den man nur lesen soll, ist kein Eingabefeld (sonst markiert ein
    /// Tipp am Handy Woerter und zeigt Kopieren/Einfuegen). Nur-Lese-Felder gibt es nur fuer Texte, die man
    /// kopieren koennen soll: feste Liste <see cref="NurLesenErlaubt"/> (Datenbank-Pfad, Diagnose-Bericht, Ergebnis
    /// der Sicherung) und gesperrte Eingaben (<see cref="GesperrteEingabe"/>).
    /// </summary>
    public static readonly string[] NurLesenErlaubt =
        [Core.Texte.LoeschenTexte.DatenbankTitel, Core.Texte.DiagnoseTexte.Titel, Core.Texte.VorleseTexte.SicherungErgebnis];

    /// <summary>Klasse einer Eingabe, die nach dem Antworten gesperrt ist (bleibt ein Eingabefeld).</summary>
    public const string GesperrteEingabe = "gesperrte_eingabe";

    public const string NurLesenKennung = "Nur-Lese-Feld statt Text: ";

    private static void PruefeNurLesen(TextBox feld, List<string> funde)
    {
        if (!feld.IsReadOnly || feld.Classes.Contains(GesperrteEingabe))
        {
            return;
        }
        var name = Avalonia.Automation.AutomationProperties.GetName(feld);
        if (name is null || !NurLesenErlaubt.Contains(name))
        {
            funde.Add(NurLesenKennung + Name(feld) + " (" + (name ?? "ohne Namen") + ")");
        }
    }

    /// <summary>FW6 (Sammelliste 61): Text, Knopf, Feld oder Form unter einer sichtbaren senkrechten Scrollleiste.</summary>
    private static void PruefeUnterLeiste(ScrollBar leiste, Control wurzel, List<string> funde)
    {
        // FW9 (Weisung P11-17, Sammelliste 192): in Fenstern (Rundgang, Dialog) und auf allen Seiten
        if (leiste.Orientation != Avalonia.Layout.Orientation.Vertical || leiste.Bounds.Height <= 0
            || leiste.GetVisualAncestors().OfType<ScrollViewer>().FirstOrDefault() is not { Content: Control inhalt } rollen
            || rollen.Extent.Height <= rollen.Viewport.Height + Toleranz
            || leiste.TranslatePoint(default, wurzel) is not { } oben)
        {
            return;
        }
        var flaeche = new Rect(oben, leiste.Bounds.Size);
        var sichtbar = new Rect(rollen.TranslatePoint(default, wurzel) ?? default, rollen.Bounds.Size);
        foreach (var element in inhalt.GetSelfAndVisualDescendants().OfType<Control>())
        {
            if (element is not (TextBlock or Button or TextBox or Avalonia.Controls.Shapes.Shape) || !element.IsEffectivelyVisible
                || element.Bounds.Width <= 0 || Flaeche(element, wurzel, rollen) is not { } stelle)
            {
                continue;
            }
            stelle = stelle.Intersect(sichtbar);
            var schnitt = stelle.Intersect(flaeche);
            if (schnitt.Width > Toleranz && schnitt.Height > Toleranz)
            {
                funde.Add($"liegt unter der Scrollleiste: {Name(element)} ({stelle.Right:F0} > {flaeche.X:F0})");
            }
        }
    }

    /// <summary>
    /// FW9 (Sammelliste 192): gezeichnete Flaeche eines Elements im Bild (mit Skalierung, z. B. Symbole in einer Viewbox,
    /// deren Bounds ungeschnitten 2010 breit sind), beschnitten von jedem Vorfahren mit ClipToBounds bis zum Bereich.
    /// </summary>
    private static Rect? Flaeche(Control element, Control wurzel, Control bis)
    {
        if (element.TransformToVisual(wurzel) is not { } matrix)
        {
            return null;
        }
        var flaeche = new Rect(element.Bounds.Size).TransformToAABB(matrix);
        foreach (var vorfahr in element.GetVisualAncestors().OfType<Control>().TakeWhile(v => v != bis))
        {
            if (vorfahr.ClipToBounds && vorfahr.TransformToVisual(wurzel) is { } m)
            {
                flaeche = flaeche.Intersect(new Rect(vorfahr.Bounds.Size).TransformToAABB(m));
            }
        }
        return flaeche;
    }

    /// <summary>
    /// FW7 Nachbesserung (Weisung P11-14): eine sichtbare waagrechte Scrollleiste liegt unter dem Text ihres Bereichs,
    /// nicht ueber einer Zeile (Unterlaengen und Kommas abgeschnitten). Gilt fuer jeden seitlich verschiebbaren Bereich.
    /// </summary>
    private static void PruefeUeberText(ScrollBar leiste, List<string> funde)
    {
        if (leiste.Orientation != Avalonia.Layout.Orientation.Horizontal || leiste.Bounds.Height <= 0
            || leiste.GetVisualAncestors().OfType<ScrollViewer>().FirstOrDefault() is not { Content: Control inhalt } rollen
            || leiste.TranslatePoint(default, rollen) is not { } oben)
        {
            return;
        }
        var flaeche = new Rect(oben, leiste.Bounds.Size);
        var sichtbar = new Rect(rollen.Bounds.Size);
        foreach (var text in inhalt.GetSelfAndVisualDescendants().OfType<TextBlock>())
        {
            if (!text.IsEffectivelyVisible || string.IsNullOrEmpty(text.Text) || text.Bounds.Width <= 0
                || text.TranslatePoint(new Point(text.Padding.Left, text.Padding.Top), rollen) is not { } p)
            {
                continue;
            }
            var zeilen = new Rect(p, new Size(text.TextLayout.Width, text.TextLayout.Height)).Intersect(sichtbar);
            var schnitt = zeilen.Intersect(flaeche);
            if (schnitt.Width > Toleranz && schnitt.Height > Toleranz)
            {
                funde.Add($"Scrollleiste ueber {Bereich(rollen)}: \"{Kurz(text.Text)}\" ({zeilen.Bottom:F0} > {flaeche.Y:F0})");
            }
        }
    }

    private static string Bereich(ScrollViewer rollen) =>
        rollen.GetVisualAncestors().FirstOrDefault(a => a is Views.Tabellenkasten or Views.Ergebniskasten) switch
        {
            Views.Tabellenkasten => "der Tabelle",
            Views.Ergebniskasten k when k.GetVisualAncestors().OfType<Views.RechenTrainerTeil>().Any(t => t.Rechenweg == k) => "dem Rechenweg",
            Views.Ergebniskasten => "dem Ergebniskasten",
            _ => "dem Bereich",
        };

    /// <summary>FW6 (Sammelliste 177 Teil 2): Tabelle ohne Umbruch, Hinweis "→ wischen" genau wenn noetig.</summary>
    private static void PruefeTabelle(Views.Tabellenkasten tabelle, List<string> funde)
    {
        var zeilen = (tabelle.Zeilen.Text ?? "").Split('\n').Length;
        if (tabelle.Zeilen.TextLayout.TextLines.Count != zeilen)
        {
            funde.Add($"Tabelle umgebrochen: \"{Kurz(tabelle.Zeilen.Text ?? "")}\" ({tabelle.Zeilen.TextLayout.TextLines.Count} statt {zeilen} Zeilen)");
        }
        var breiter = tabelle.Rollen.Extent.Width > tabelle.Rollen.Viewport.Width + Toleranz;
        if (breiter != tabelle.WischHinweis)
        {
            funde.Add($"Tabelle {(breiter ? "ohne" : "mit")} Hinweis wischen: \"{Kurz(tabelle.Zeilen.Text ?? "")}\" ({tabelle.Rollen.Extent.Width:F0} / {tabelle.Rollen.Viewport.Width:F0})");
        }
    }

    private static void PruefeText(TextBlock text, List<string> funde)
    {
        var inhalt = text.Text ?? "";
        if (inhalt.Length == 0)
        {
            return;
        }
        if (text.TextWrapping == TextWrapping.NoWrap)
        {
            if (text.DesiredSize.Width > text.Bounds.Width + Toleranz && text.TextTrimming == TextTrimming.None)
            {
                funde.Add($"abgeschnitten: \"{Kurz(inhalt)}\" ({text.DesiredSize.Width:F0} > {text.Bounds.Width:F0})");
            }
            return;
        }
        var zeilen = text.TextLayout.TextLines;
        for (var i = 0; i < zeilen.Count - 1; i++)
        {
            var ende = zeilen[i].FirstTextSourceIndex + zeilen[i].Length;
            if (ende <= 0 || ende >= inhalt.Length)
            {
                continue;
            }
            if (char.IsLetterOrDigit(inhalt[ende - 1]) && char.IsLetterOrDigit(inhalt[ende]))
            {
                funde.Add($"Wort getrennt: \"{Wort(inhalt, ende)}\" in \"{Kurz(inhalt)}\"");
            }
        }
    }

    /// <summary>Weisung P8-10: Scrollleiste schmal und ohne Pfeilknoepfe (Stil in App.axaml).</summary>
    private static void PruefeLeiste(ScrollBar leiste, List<string> funde)
    {
        var dicke = leiste.Orientation == Avalonia.Layout.Orientation.Vertical ? leiste.Bounds.Width : leiste.Bounds.Height;
        if (dicke > LeisteDicke + Toleranz)
        {
            funde.Add($"Scrollleiste nicht schmal: {dicke:F0} > {LeisteDicke:F0}");
        }
        if (leiste.GetVisualDescendants().OfType<Control>().Any(c => c.Name is "PART_LineUpButton" or "PART_LineDownButton"))
        {
            funde.Add("Scrollleiste mit Pfeilknoepfen");
        }
    }

    /// <summary>Dicke der Scrollleisten in App.axaml (Weisung P8-10).</summary>
    public const double LeisteDicke = 6;

    private static void PruefeKnopf(Button knopf, List<string> funde)
    {
        var karte = knopf.GetVisualAncestors().OfType<Border>().FirstOrDefault(b => b.Classes.Contains("karte"));
        if (karte is null || knopf.TranslatePoint(default, karte) is not { } links)
        {
            return;
        }
        var rechts = links.X + knopf.Bounds.Width;
        if (links.X < -Toleranz || rechts > karte.Bounds.Width + Toleranz)
        {
            funde.Add($"Knopf ragt aus der Karte: {Name(knopf)} ({links.X:F0}..{rechts:F0} von 0..{karte.Bounds.Width:F0})");
        }
    }

    /// <summary>
    /// FW9 (Weisung P11-17, Sammelliste 194): ein Eingabefeld ragt nie ueber den Rand seiner Karte, auch nicht bei
    /// grosser Schrift (wie Knoepfe in (2); innerhalb des Kartenrands, ohne dessen Strich).
    /// </summary>
    private static void PruefeFeld(TextBox feld, List<string> funde)
    {
        var karte = feld.GetVisualAncestors().OfType<Border>().FirstOrDefault(b => b.Classes.Contains("karte"));
        if (karte is null)
        {
            return;
        }
        // A 1.20.0 (Raster des Schreibtischtests): liegt das Feld in einem seitlich wischbaren Bereich innerhalb der Karte, muss
        // es ganz im wischbaren Inhalt liegen und der Bereich selbst ganz in der Karte (gleich streng, nur am richtigen Rahmen)
        var wisch = feld.GetVisualAncestors().TakeWhile(x => x != karte).OfType<ScrollViewer>()
            .FirstOrDefault(x => x.HorizontalScrollBarVisibility != Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled);
        if (wisch?.Content is Control inhalt && feld.TranslatePoint(default, inhalt) is { } imInhalt)
        {
            var bis = Math.Max(wisch.Extent.Width, inhalt.Bounds.Width);
            if (imInhalt.X < -Toleranz || imInhalt.X + feld.Bounds.Width > bis + Toleranz)
            {
                funde.Add($"Feld ragt aus dem wischbaren Bereich: {Name(feld)} {Kurz(Avalonia.Automation.AutomationProperties.GetName(feld) ?? "")} "
                    + $"({imInhalt.X:F0}..{imInhalt.X + feld.Bounds.Width:F0} von 0..{bis:F0})");
            }
            if (wisch.TranslatePoint(default, karte) is { } bereich
                && (bereich.X < karte.BorderThickness.Left - Toleranz || bereich.X + wisch.Bounds.Width > karte.Bounds.Width - karte.BorderThickness.Right + Toleranz))
            {
                funde.Add($"Wischbarer Bereich ragt aus der Karte: {Name(feld)} ({bereich.X:F0}..{bereich.X + wisch.Bounds.Width:F0} von 0..{karte.Bounds.Width:F0})");
            }
            return;
        }
        if (feld.TranslatePoint(default, karte) is not { } links)
        {
            return;
        }
        var innenLinks = karte.BorderThickness.Left;
        var innenRechts = karte.Bounds.Width - karte.BorderThickness.Right;
        var rechts = links.X + feld.Bounds.Width;
        if (links.X < innenLinks - Toleranz || rechts > innenRechts + Toleranz)
        {
            funde.Add($"Feld ragt aus der Karte: {Name(feld)} {Kurz(Avalonia.Automation.AutomationProperties.GetName(feld) ?? "")} "
                + $"({links.X:F0}..{rechts:F0} von {innenLinks:F0}..{innenRechts:F0})");
        }
    }

    /// <summary>
    /// (14) Text links ausserhalb des Fensters oder links/rechts ausserhalb des naechsten Kastens (Border mit Hintergrund); null = passt.
    /// Ein Kasten, der selbst geclippt oder verschiebbar ist, zaehlt wie das Fenster.
    /// </summary>
    private static string? AusDemKasten(TextBlock text, Control wurzel, double breite)
    {
        if (text.TranslatePoint(new Point(0, 0), wurzel) is not { } links)
        {
            return null;
        }
        if (links.X < -Toleranz)
        {
            return $"{links.X:F0} < 0";
        }
        var kasten = text.GetVisualAncestors().TakeWhile(a => a != wurzel).OfType<Border>()
            .FirstOrDefault(b => b.Background is not null && b.Bounds.Width > 0);
        if (kasten is null || kasten.TranslatePoint(new Point(0, 0), wurzel) is not { } k)
        {
            return null;
        }
        var rechts = links.X + text.Bounds.Width;
        if (links.X < k.X - Toleranz || rechts > k.X + kasten.Bounds.Width + Toleranz)
        {
            return $"{links.X:F0}..{rechts:F0} ausserhalb {k.X:F0}..{k.X + kasten.Bounds.Width:F0}";
        }
        return null;
    }

    private static bool InWaagrechtVerschiebbar(Control element, Control wurzel) =>
        element.GetVisualAncestors().TakeWhile(a => a != wurzel).OfType<ScrollViewer>()
            .Any(s => s.HorizontalScrollBarVisibility != Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled);

    private static string Name(Control element) => element switch
    {
        TextBlock t => "\"" + Kurz(t.Text ?? "") + "\"",
        Button { Content: TextBlock t } => "\"" + Kurz(t.Text ?? "") + "\"",
        Button { Content: string s } => "\"" + Kurz(s) + "\"",
        _ => element.GetType().Name,
    };

    private static string Wort(string text, int stelle)
    {
        var von = stelle;
        while (von > 0 && char.IsLetterOrDigit(text[von - 1]))
        {
            von--;
        }
        var bis = stelle;
        while (bis < text.Length && char.IsLetterOrDigit(text[bis]))
        {
            bis++;
        }
        return text[von..stelle] + "|" + text[stelle..bis];
    }

    private static string Kurz(string text) => text.Length <= 40 ? text : text[..40] + "…";
}
