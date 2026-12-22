

namespace Stadtbau.Messung;

/// <summary>
/// Prueft eine gezeichnete Seite des Werkzeugs wie die Layoutpruefung der Lernplattform (src/Lernplattform.App/Messung), eine Zeile je
/// Fund: (1) kein Wort bricht mittendrin um, (2) kein Knopf ragt aus seiner Karte, (3) keine einzeilige Beschriftung ist abgeschnitten,
/// (4) nichts geht ueber den rechten Fensterrand, (6) nichts liegt unter der senkrechten Scrollleiste, (7) ein Fenster beginnt oben beim
/// Titel, (9) die waagrechte Scrollleiste liegt nie ueber einer Zeile, (10) kein Eingabefeld ragt aus seiner Karte, (11) jedes bedienbare
/// Element hat einen Namen fuer den Screenreader (<see cref="Namenspruefung"/>), (12) Nur-Lese-Text ist kein Eingabefeld, (14) kein Text
/// ragt links aus dem Fenster oder aus seinem Kasten. (5) entfaellt: die Leiste zeichnet der Baustein selbst, immer 6 breit und ohne
/// Pfeile; (8) und (13) betreffen nur Seiten der Lernplattform.
/// </summary>
public static class Layoutpruefung
{
    private const double Toleranz = 0.5;

    /// <param name="wurzel">Seite oder Fenster.</param>
    /// <param name="schiebbar">Nur Handy: Flaeche, die man mit dem Finger verschiebt und die am Rand abschneidet; was darin rechts oder
    /// links weitergeht, ist kein Fund. Sonst null: in PC- und Tablet-Groesse muss alles ins Bild passen.</param>
    public static List<string> Pruefe(Control wurzel, Control? schiebbar = null)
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
                case ScrollViewer rollen:
                    PruefeUnterLeiste(rollen, wurzel, funde);
                    PruefeUeberText(rollen, funde);
                    break;
            }
            var verschiebbar = InWaagrechtVerschiebbar(element, wurzel) || (schiebbar is not null && element.GetVisualAncestors().Contains(schiebbar));
            if (element is TextBlock or Button && element.TranslatePoint(new Point(element.Bounds.Width, 0), wurzel) is { } rechts
                && rechts.X > breite + Toleranz && !verschiebbar)
            {
                funde.Add($"ragt ueber den Rand: {Name(element)} ({rechts.X:F0} > {breite:F0})");
            }
            // Pruefung 2026 (Weisung L-23, Fund F-K4-1): (14) kein Text ragt links aus dem Fenster oder aus seinem Kasten (Border
            // mit Hintergrund: Karte, Zeile); bisher prueften (3)/(4) nur den rechten Rand, ein zu breiter Text in einer
            // zentrierten Spalte rutschte unbemerkt nach links hinaus
            if (element is TextBlock aus && !verschiebbar && AusDemKasten(aus, wurzel, breite) is { } kasten)
            {
                funde.Add($"ragt aus dem Kasten: {Name(element)} ({kasten})");
            }
        }
        // Phase 11 W2 (Weisung P11-20): (11) jedes bedienbare Element hat einen Namen fuer den Screenreader
        Namenspruefung.Pruefe(wurzel, funde);
        if (Dialog.Offen is { IsEffectivelyVisible: true } fenster && fenster.GetVisualAncestors().Contains(wurzel)
            && fenster.GetVisualDescendants().OfType<ScrollViewer>().FirstOrDefault() is { } bildlauf && bildlauf.Offset.Y > Toleranz)
        {
            funde.Add($"Fenster beginnt nicht oben: {Name(fenster)} (gerollt um {bildlauf.Offset.Y:F0})");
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
        [Lernplattform.Core.Texte.LoeschenTexte.DatenbankTitel, Lernplattform.Core.Texte.DiagnoseTexte.Titel, Lernplattform.Core.Texte.VorleseTexte.SicherungErgebnis];

    /// <summary>Klasse einer Eingabe, die nach dem Antworten gesperrt ist (bleibt ein Eingabefeld).</summary>
    public const string GesperrteEingabe = "gesperrte_eingabe";

    public const string NurLesenKennung = "Nur-Lese-Feld statt Text: ";

    private static void PruefeNurLesen(TextBox feld, List<string> funde)
    {
        if (!feld.IsReadOnly || feld.Classes.Contains(GesperrteEingabe))
        {
            return;
        }
        var name = AutomationProperties.GetName(feld);
        if (name is null || !NurLesenErlaubt.Contains(name))
        {
            funde.Add(NurLesenKennung + Name(feld) + " (" + (name ?? "ohne Namen") + ")");
        }
    }

    /// <summary>FW6 (Sammelliste 61): Text, Knopf, Feld oder Form unter einer sichtbaren senkrechten Scrollleiste.</summary>
    private static void PruefeUnterLeiste(ScrollViewer rollen, Control wurzel, List<string> funde)
    {
        // FW9 (Weisung P11-17, Sammelliste 192): in Fenstern (Rundgang, Dialog) und auf allen Seiten
        if (rollen.Griff == default || rollen.Content is not Control inhalt
            || rollen.TranslatePoint(new Point(rollen.Viewport.Width - ScrollViewer.Leiste, 0), wurzel) is not { } oben)
        {
            return;
        }
        var flaeche = new Rect(oben, new Size(ScrollViewer.Leiste, rollen.Viewport.Height));
        var sichtbar = new Rect(rollen.TranslatePoint(default, wurzel) ?? default, rollen.Bounds.Size);
        foreach (var element in inhalt.GetSelfAndVisualDescendants().OfType<Control>())
        {
            if (element is not (TextBlock or Button or TextBox or Bausteine.Path) || !element.IsEffectivelyVisible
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
        if (element.RechteckIn(wurzel) is not { } flaeche)
        {
            return null;
        }
        foreach (var vorfahr in element.GetVisualAncestors().TakeWhile(v => v != bis))
        {
            if (vorfahr.ClipToBounds && vorfahr.RechteckIn(wurzel) is { } sichtbar)
            {
                flaeche = flaeche.Intersect(sichtbar);
            }
        }
        return flaeche;
    }

    /// <summary>
    /// FW7 Nachbesserung (Weisung P11-14): eine sichtbare waagrechte Scrollleiste liegt unter dem Text ihres Bereichs,
    /// nicht ueber einer Zeile (Unterlaengen und Kommas abgeschnitten). Gilt fuer jeden seitlich verschiebbaren Bereich.
    /// </summary>
    private static void PruefeUeberText(ScrollViewer rollen, List<string> funde)
    {
        if (rollen.GriffQuer == default || rollen.Content is not Control inhalt)
        {
            return;
        }
        var flaeche = new Rect(0, rollen.Viewport.Height - ScrollViewer.Leiste, rollen.Viewport.Width, ScrollViewer.Leiste);
        var sichtbar = new Rect(rollen.Bounds.Size);
        foreach (var text in inhalt.GetSelfAndVisualDescendants().OfType<TextBlock>())
        {
            if (!text.IsEffectivelyVisible || string.IsNullOrEmpty(text.Text) || text.Bounds.Width <= 0
                || text.TranslatePoint(new Point(text.Padding.Left, text.Padding.Top), rollen) is not { } p)
            {
                continue;
            }
            var zeilen = new Rect(p, new Size(text.ZeilenImBild.Max(z => z.Breite), text.Bounds.Height - text.Padding.Top - text.Padding.Bottom)).Intersect(sichtbar);
            var schnitt = zeilen.Intersect(flaeche);
            if (schnitt.Width > Toleranz && schnitt.Height > Toleranz)
            {
                funde.Add($"Scrollleiste ueber dem Bereich: \"{Kurz(text.Text)}\" ({zeilen.Bottom:F0} > {flaeche.Y:F0})");
            }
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
            // die gemessene Zeile, nicht DesiredSize: die ist nie breiter als der angebotene Platz und verriet einen zu schmalen Text nicht
            var breite = text.ZeilenImBild.Max(z => z.Breite) + text.Padding.Left + text.Padding.Right;
            if (breite > text.Bounds.Width + Toleranz && text.TextTrimming == TextTrimming.None)
            {
                funde.Add($"abgeschnitten: \"{Kurz(inhalt)}\" ({breite:F0} > {text.Bounds.Width:F0})");
            }
            return;
        }
        var zeilen = text.ZeilenImBild;
        for (var i = 0; i < zeilen.Count - 1; i++)
        {
            var ende = zeilen[i].Von + zeilen[i].Laenge;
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
            .FirstOrDefault(x => x.HorizontalScrollBarVisibility != ScrollBarVisibility.Disabled);
        if (wisch?.Content is Control inhalt && feld.TranslatePoint(default, inhalt) is { } imInhalt)
        {
            var bis = Math.Max(wisch.Extent.Width, inhalt.Bounds.Width);
            if (imInhalt.X < -Toleranz || imInhalt.X + feld.Bounds.Width > bis + Toleranz)
            {
                funde.Add($"Feld ragt aus dem wischbaren Bereich: {Name(feld)} {Kurz(AutomationProperties.GetName(feld) ?? "")} "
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
            funde.Add($"Feld ragt aus der Karte: {Name(feld)} {Kurz(AutomationProperties.GetName(feld) ?? "")} "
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
            .Any(s => s.HorizontalScrollBarVisibility != ScrollBarVisibility.Disabled);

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
