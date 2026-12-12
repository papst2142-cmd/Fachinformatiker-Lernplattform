using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.TextFormatting;

namespace Lernplattform.Design;

/// <summary>
/// A 1.60.0 (Weisung P12-888, Teil B3): Bausteine fuer gezeichnete Teile, die viele kleine Elemente ersetzen (Lenovo:
/// das erste Fuellen des Dashboards kostete Layout fuer rund 450 Elemente). Jede Rechnung folgt Schritt fuer Schritt dem,
/// was <see cref="TextBlock"/>, <see cref="Border"/> und <see cref="Layoutable"/> mit Layout-Rundung tun, damit das Bild
/// Pixel fuer Pixel gleich bleibt: Text messen wie <c>TextBlock.MeasureOverride</c> (links ausgerichtet, Breite mit
/// Leerzeichen am Ende), auf Bildpunkte aufrunden wie <c>Layoutable.MeasureCore</c>, Anordnen wie
/// <c>Layoutable.ArrangeCore</c> (Ausrichtung, Rundung des Ursprungs), Zeichnen des Textes mit der Breite der Anordnung
/// und Rahmen wie der einfache Weg von <c>BorderRenderHelper</c>.
/// </summary>
public static class Zeichnen
{
    /// <summary>Schriftgroesse wie <see cref="Schrift.Pt"/> (waechst mit der Stufe "Normal").</summary>
    public static double Pt(Control wirt, double groesse) =>
        wirt.FindResource("Schrift.Normal") is double d ? groesse * d / Schrift.Grundgroessen["Normal"] : groesse;

    /// <summary>Laenge wie <see cref="Schrift.Breite{T}"/> und <see cref="Schrift.HoeheMitSchrift{T}"/>.</summary>
    public static double MitSchrift(Control wirt, double basis) =>
        wirt.FindResource("Schrift.Normal") is double d ? basis * d / Schrift.Grundgroessen["Normal"] : basis;

    /// <summary>Pinsel aus den Ressourcen (wie <c>Farbe(…, "Pinsel.x")</c>).</summary>
    public static IBrush? Pinsel(Control wirt, string schluessel) => wirt.FindResource(schluessel) as IBrush;

    /// <summary>Textsatz wie <c>TextBlock.CreateTextLayout</c> (Umbruch an, keine Kuerzung, Schrift vom Wirt geerbt).</summary>
    public static TextLayout Satz(Control wirt, string text, double groesse, FontWeight gewicht, IBrush? farbe, TextAlignment ausrichtung,
        double maxBreite, double maxHoehe, TextWrapping umbruch = TextWrapping.Wrap, TextTrimming? kuerzen = null)
    {
        var schrift = new Typeface(wirt.GetValue(TextElement.FontFamilyProperty), wirt.GetValue(TextElement.FontStyleProperty), gewicht,
            wirt.GetValue(TextElement.FontStretchProperty));
        return new TextLayout(text, schrift, groesse, farbe, ausrichtung, umbruch, kuerzen ?? TextTrimming.None, null, wirt.FlowDirection,
            maxBreite, maxHoehe, double.NaN, 0.0, 0, wirt.GetValue(TextElement.FontFeaturesProperty), null, Laeufe(wirt, text, groesse, gewicht, farbe));
    }

    /// <summary>
    /// Gewuenschte Groesse eines Textes wie <c>TextBlock.Measure</c> (ohne Rand, ohne Innenabstand): Textsatz links mit
    /// der verfuegbaren Breite, Breite mit Leerzeichen am Ende, aufgerundet auf Bildpunkte, hoechstens das Verfuegbare.
    /// </summary>
    public static Size TextMessen(Control wirt, string text, double groesse, FontWeight gewicht, Size verfuegbar, double skala,
        TextWrapping umbruch = TextWrapping.Wrap, TextTrimming? kuerzen = null, IBrush? farbe = null)
    {
        using var satz = Satz(wirt, text, groesse, gewicht, farbe, TextAlignment.Left, Breite(verfuegbar.Width), Breite(verfuegbar.Height), umbruch, kuerzen);
        var (b, h) = LayoutHelper.RoundLayoutSizeUp(new Size(satz.WidthIncludingTrailingWhitespace, satz.Height), skala);
        return new Size(Math.Min(b, verfuegbar.Width), Math.Min(h, verfuegbar.Height));
    }

    /// <summary>
    /// Geformte Schrift je Text wiederverwenden wie <c>TextBlock</c> (ein <see cref="TextRunCache"/> je Text): Messen und
    /// Zeichnen formen denselben Text sonst zweimal. Schluessel mit Pinsel, weil die geformten Laeufe ihn tragen.
    /// </summary>
    private static TextRunCache Laeufe(Control wirt, string text, double groesse, FontWeight gewicht, IBrush? farbe)
    {
        var speicher = Speicher.GetOrCreateValue(wirt);
        var schluessel = (text, groesse, gewicht, farbe);
        if (!speicher.TryGetValue(schluessel, out var laeufe))
        {
            if (speicher.Count >= 256)
            {
                foreach (var alt in speicher.Values)
                {
                    alt.Dispose();
                }
                speicher.Clear();
            }
            speicher[schluessel] = laeufe = new TextRunCache();
        }
        return laeufe;
    }

    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Control, Dictionary<(string, double, FontWeight, IBrush?), TextRunCache>> Speicher = [];

    private static double Breite(double wert) => double.IsNaN(wert) ? 0.0 : wert;

    /// <summary>
    /// Anordnen eines Elements in seinem Platz wie <c>Layoutable.ArrangeCore</c> (ohne Rand): nicht gestreckt hoechstens
    /// die gewuenschte Groesse, feste Breite/Hoehe gewinnt, beide Groessen aufgerundet, gestreckt oder mittig zentriert,
    /// Ursprung gerundet. Ergebnis im selben Koordinatensystem wie <paramref name="platz"/>.
    /// </summary>
    public static Rect Anordnen(Rect platz, Size gewuenscht, HorizontalAlignment waagrecht, VerticalAlignment senkrecht, double skala,
        double festeBreite = double.NaN, double festeHoehe = double.NaN)
    {
        var groesse = platz.Size;
        var grenzen = groesse;
        if (waagrecht != HorizontalAlignment.Stretch)
        {
            grenzen = grenzen.WithWidth(Math.Min(grenzen.Width, gewuenscht.Width));
        }
        if (senkrecht != VerticalAlignment.Stretch)
        {
            grenzen = grenzen.WithHeight(Math.Min(grenzen.Height, gewuenscht.Height));
        }
        if (!double.IsNaN(festeBreite))
        {
            grenzen = grenzen.WithWidth(festeBreite);
        }
        if (!double.IsNaN(festeHoehe))
        {
            grenzen = grenzen.WithHeight(festeHoehe);
        }
        grenzen = LayoutHelper.RoundLayoutSizeUp(grenzen, skala);
        groesse = LayoutHelper.RoundLayoutSizeUp(groesse, skala);
        var x = 0.0;
        var y = 0.0;
        switch (waagrecht)
        {
            case HorizontalAlignment.Stretch:
            case HorizontalAlignment.Center:
                x += (groesse.Width - grenzen.Width) / 2.0;
                break;
            case HorizontalAlignment.Right:
                x += groesse.Width - grenzen.Width;
                break;
        }
        switch (senkrecht)
        {
            case VerticalAlignment.Stretch:
            case VerticalAlignment.Center:
                y += (groesse.Height - grenzen.Height) / 2.0;
                break;
            case VerticalAlignment.Bottom:
                y += groesse.Height - grenzen.Height;
                break;
        }
        var ursprung = LayoutHelper.RoundLayoutPoint(new Point(x, y), skala);
        return new Rect(platz.Position + ursprung, grenzen);
    }

    /// <summary>
    /// Zeichnet einen Text wie <c>TextBlock.Render</c> in seinem angeordneten Rechteck: Textsatz mit dessen Breite und
    /// Hoehe (Ausrichtung im Satz), ist der Text hoeher als das Rechteck, verschiebt die senkrechte Ausrichtung ihn.
    /// </summary>
    public static void Text(DrawingContext dc, Control wirt, Rect rahmen, string text, double groesse, FontWeight gewicht, IBrush? farbe,
        TextAlignment ausrichtung, VerticalAlignment senkrecht = VerticalAlignment.Stretch, TextWrapping umbruch = TextWrapping.Wrap,
        TextTrimming? kuerzen = null)
    {
        using var satz = Satz(wirt, text, groesse, gewicht, farbe, ausrichtung, rahmen.Width, rahmen.Height, umbruch, kuerzen);
        var oben = 0.0;
        if (rahmen.Height < satz.Height)
        {
            if (senkrecht == VerticalAlignment.Center)
            {
                oben += (rahmen.Height - satz.Height) / 2.0;
            }
            else if (senkrecht == VerticalAlignment.Bottom)
            {
                oben += rahmen.Height - satz.Height;
            }
        }
        using (dc.PushTransform(Matrix.CreateTranslation(rahmen.X, rahmen.Y)))
        {
            satz.Draw(dc, new Point(0, oben));
        }
    }

    /// <summary>Rahmen wie <c>Border.Render</c> bei gleich dicken Kanten und gleichen Ecken (einfacher Weg).</summary>
    public static void Rahmen(DrawingContext dc, Rect rahmen, double dicke, CornerRadius ecken, IBrush? flaeche, IBrush? kante)
    {
        var innen = new Rect(rahmen.Size);
        IPen? stift = kante is null && dicke == 0 ? null : new Pen(kante, dicke);
        if (dicke != 0)
        {
            innen = innen.Deflate(dicke * 0.5);
        }
        using (dc.PushTransform(Matrix.CreateTranslation(rahmen.X, rahmen.Y)))
        {
            dc.DrawRectangle(flaeche, stift, new RoundedRect(innen, ecken.TopLeft, ecken.TopRight, ecken.BottomRight, ecken.BottomLeft));
        }
    }

    /// <summary>
    /// Anordnen mit Rand wie <c>Layoutable.ArrangeCore</c>: Ursprung = Platz + Rand (ungerundet) + Ausrichtung im Platz
    /// ohne gerundeten Rand, dann gerundet. <paramref name="gewuenscht"/> ist die gewuenschte Groesse ohne Rand.
    /// </summary>
    public static Rect MitRand(Rect platz, Size gewuenscht, Thickness rand, HorizontalAlignment waagrecht, VerticalAlignment senkrecht, double skala)
    {
        var x = platz.X + rand.Left;
        var y = platz.Y + rand.Top;
        var r = LayoutHelper.RoundLayoutThickness(rand, skala);
        var groesse = new Size(Math.Max(0, platz.Width - r.Left - r.Right), Math.Max(0, platz.Height - r.Top - r.Bottom));
        var grenzen = groesse;
        if (waagrecht != HorizontalAlignment.Stretch)
        {
            grenzen = grenzen.WithWidth(Math.Min(grenzen.Width, gewuenscht.Width));
        }
        if (senkrecht != VerticalAlignment.Stretch)
        {
            grenzen = grenzen.WithHeight(Math.Min(grenzen.Height, gewuenscht.Height));
        }
        grenzen = LayoutHelper.RoundLayoutSizeUp(grenzen, skala);
        groesse = LayoutHelper.RoundLayoutSizeUp(groesse, skala);
        switch (waagrecht)
        {
            case HorizontalAlignment.Stretch:
            case HorizontalAlignment.Center:
                x += (groesse.Width - grenzen.Width) / 2.0;
                break;
            case HorizontalAlignment.Right:
                x += groesse.Width - grenzen.Width;
                break;
        }
        switch (senkrecht)
        {
            case VerticalAlignment.Stretch:
            case VerticalAlignment.Center:
                y += (groesse.Height - grenzen.Height) / 2.0;
                break;
            case VerticalAlignment.Bottom:
                y += groesse.Height - grenzen.Height;
                break;
        }
        return new Rect(LayoutHelper.RoundLayoutPoint(new Point(x, y), skala), grenzen);
    }

    /// <summary>Ellipse wie <c>Shapes.Ellipse</c> (Stretch None): Kreis im um die halbe Strichdicke verkleinerten Feld.</summary>
    public static void Ellipse(DrawingContext dc, Rect rahmen, double strich, IBrush? flaeche, IBrush? kante)
    {
        using (dc.PushTransform(Matrix.CreateTranslation(rahmen.X, rahmen.Y)))
        {
            dc.DrawGeometry(flaeche, new Pen(kante, strich), new EllipseGeometry(new Rect(rahmen.Size).Deflate(strich / 2.0)));
        }
    }

    /// <summary>
    /// Breiten von Stern-Spalten wie <c>Grid.SetFinalSizeMaxDiscrepancy</c> mit Layout-Rundung: Anteile nach Gewicht
    /// aufsteigend (gleiche in Reihenfolge), von hinten verteilt, jede Breite gerundet; fehlt oder bleibt durch Runden ein
    /// Bildpunkt, bekommen ihn die Spalten mit dem kleinsten (beim Zuviel: groessten) Rundungsfehler. Mindestbreiten sind
    /// die gewuenschten Breiten der Inhalte (wie Grid); reicht der Platz fuer sie nicht, gilt die einfache Untergrenze.
    /// </summary>
    public static double[] SternSpalten(IReadOnlyList<double> gewichte, IReadOnlyList<double> mindest, double gesamt, double skala, bool runden = true)
    {
        var n = gewichte.Count;
        var reihe = new int[n];
        for (var i = 0; i < n; i++)
        {
            reihe[i] = i;
        }
        Einfuegen(reihe, (a, b) => gewichte[a].CompareTo(gewichte[b]));
        var summen = new double[n];
        var summe = 0.0;
        for (var k = 0; k < n; k++)
        {
            summe += gewichte[reihe[k]];
            summen[k] = summe;
        }
        var breiten = new double[n];
        var vergeben = 0.0;
        for (var k = n - 1; k >= 0; k--)
        {
            var i = reihe[k];
            var wert = gewichte[i] > 0.0 ? Math.Max(gesamt - vergeben, 0.0) * (gewichte[i] / summen[k]) : 0.0;
            wert = Math.Max(mindest[i], wert);
            vergeben += wert;
            breiten[i] = wert;
        }
        if (!runden)
        {
            return breiten;   // wie beim Messen im Grid (Sterne aufgeloest, noch nicht gerundet)
        }
        var fehler = new double[n];
        var gerundet = 0.0;
        for (var i = 0; i < n; i++)
        {
            var r = LayoutHelper.RoundLayoutValue(breiten[i], skala);
            fehler[i] = r - breiten[i];
            breiten[i] = r;
            gerundet += r;
        }
        if (!Nah(gerundet, gesamt))
        {
            for (var i = 0; i < n; i++)
            {
                reihe[i] = i;
            }
            Einfuegen(reihe, (a, b) => fehler[a].CompareTo(fehler[b]));
            var schritt = 1.0 / skala;
            var jetzt = gerundet;
            if (gerundet > gesamt)
            {
                for (var k = n - 1; jetzt > gesamt && !Nah(jetzt, gesamt) && k >= 0; k--)
                {
                    var i = reihe[k];
                    var wert = Math.Max(breiten[i] - schritt, mindest[i]);
                    if (wert < breiten[i])
                    {
                        jetzt -= schritt;
                    }
                    breiten[i] = wert;
                }
            }
            else
            {
                for (var k = 0; jetzt < gesamt && !Nah(jetzt, gesamt) && k < n; k++)
                {
                    var i = reihe[k];
                    var wert = Math.Max(breiten[i] + schritt, mindest[i]);
                    if (wert > breiten[i])
                    {
                        jetzt += schritt;
                    }
                    breiten[i] = wert;
                }
            }
        }
        return breiten;
    }

    /// <summary>Stabiles Sortieren durch Einfuegen (wie Array.Sort bei hoechstens 16 Eintraegen).</summary>
    private static void Einfuegen(int[] reihe, Comparison<int> vergleich)
    {
        for (var i = 0; i < reihe.Length - 1; i++)
        {
            var t = reihe[i + 1];
            var j = i;
            while (j >= 0 && vergleich(t, reihe[j]) < 0)
            {
                reihe[j + 1] = reihe[j];
                j--;
            }
            reihe[j + 1] = t;
        }
    }

    /// <summary>Wie <c>MathUtilities.AreClose</c>.</summary>
    private static bool Nah(double a, double b)
    {
        if (a == b)
        {
            return true;
        }
        var eps = (Math.Abs(a) + Math.Abs(b) + 10.0) * 2.220446049250313E-16;
        var d = a - b;
        return -eps < d && eps > d;
    }
}
