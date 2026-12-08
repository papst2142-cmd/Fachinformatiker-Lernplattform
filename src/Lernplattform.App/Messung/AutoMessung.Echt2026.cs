using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.VisualTree;
using Lernplattform.Core.Pruefung.Echt;
using Lernplattform.Views;

namespace Lernplattform.Messung;

/// <summary>
/// Pruefung 2026 (L-A A4, Nico Bild-OK L-28): Messpunkte der neuen Antwortformen im Probesatz <see cref="EchtProbesatz2026"/> und
/// Bedienproben mit Maus und Finger, je mit Gegenprobe:
/// Netzplan (Vorgang antippen = gewaehlt; Ziehen im Werkzeug "Wählen und verschieben" verschiebt, macht aber keinen Pfeil; Pfeil
/// ziehen und wieder entfernen; Pfeil durch zweimal Antippen; kritischer Pfad antippen; Rückgängig),
/// Sequenz (Ziehen im Werkzeug "Wählen" macht keine Nachricht; Nachricht ziehen; zwei Lebenslinien antippen; Rückgängig),
/// Tabellen-Formular (Tabelle anfügen, FK ankreuzen und Zieltabelle waehlen, FK wieder weg).
/// Dazu: jedes Bild gezeichnet, mit Namen, passt oder ist wischbar; alle acht Sinnbilder der eEPK untereinander, ohne Wischen;
/// Netzplan-Anlage auf Spaltenbreite (L-10 Frage 2 a): am breiten PC ohne Wischen.
/// Die Ansichten selbst prueft die Layoutpruefung in jeder Groesse ueber <see cref="EchtFormatTeil.ProbeNamen"/>.
/// </summary>
public static partial class AutoMessung
{
    private static async Task<int> Echt2026Async(MainView ansicht, KlausurTeil k, EchtFormatTeil e,
        Func<string, Action, Action?, bool, Task> messpunkt)
    {
        var funde = 0;
        void Fund(string text)
        {
            Messwerte.Notiere("  FEHLER: Pruefung 2026 (neue Formen): " + text);
            funde++;
        }
        var inv = System.Globalization.CultureInfo.InvariantCulture;
        var ab = KlausurTeil.EchtAb + 1 + EchtFormatTeil.Neu2026Ab;
        await messpunkt("Pruefung 2026 Sequenz im Lauf (bis zum Bild)", () => k.Probe(ab), null, true);
        await messpunkt("Pruefung 2026 Netzplan im Lauf (bis zum Bild)", () => k.Probe(ab + 1), null, true);
        await messpunkt("Pruefung 2026 Tabellen-Formular (bis zum Bild)", () => k.Probe(ab + 2), null, true);
        await messpunkt("Pruefung 2026 Sinnbilder eEPK (bis zum Bild)", () => k.Probe(ab + 3), null, true);
        await messpunkt("Pruefung 2026 SQL mit Datenbank (bis zum Bild)", () => k.Probe(ab + 4), null, true);
        await messpunkt("Pruefung 2026 Bewertung Netzplan (bis zum Bild)", () => k.Probe(ab + 5), null, true);

        // Bilder: gezeichnet, mit Namen, passen in den Platz oder sind wischbar (mit Hinweis)
        for (var art = ab; art <= ab + 5; art++)
        {
            k.Probe(art);
            await ansicht.BildFertigAsync();
            // SQL: die Anweisung des Probesatzes ausfuehren, damit das Ergebnis als Tabelle auf jedem System geprueft wird
            // (Fund Lauf 1482 Intel-Mac: Ergebnistabelle ohne Namen, unter Linux war das Ergebnis nie zu sehen)
            if (art == ab + 4)
            {
                var sql = e.ProbeInhalt?.GetVisualDescendants().OfType<EchtSqlTeil>().FirstOrDefault();
                sql?.ProbeAusfuehren();
                await ansicht.BildFertigAsync();
                if (sql is null || !sql.GetVisualDescendants().OfType<Bildkasten>().Any(x => x.Bild is TabelleBild && x.IsEffectivelyVisible))
                {
                    Fund(KlausurTeil.ProbeNamen[art] + ": nach \"Abfrage ausführen\" (SELECT * auf die erste Tabelle) keine Ergebnistabelle");
                }
            }
            var kaesten = e.ProbeInhalt?.GetVisualDescendants().OfType<Bildkasten>().Where(x => x.IsEffectivelyVisible).ToList() ?? [];
            // Tabellen-Formular und SQL haben kein gezeichnetes Bild (Formular, Textfeld; das SQL-Ergebnis erst nach "Ausführen")
            if (kaesten.Count == 0 && art != ab + 2 && art != ab + 4)
            {
                Fund(KlausurTeil.ProbeNamen[art] + ": kein gezeichnetes Bild");
            }
            // Nico L-24 Frage 4 b: alle acht Sinnbilder der eEPK untereinander, jedes gezeichnet und mit Namen
            if (art == ab + 3)
            {
                var sinnbilder = e.ProbeInhalt?.GetVisualDescendants().OfType<DiagrammBild>()
                    .Where(d => (Avalonia.Automation.AutomationProperties.GetName(d) ?? "").StartsWith("Sinnbild ", StringComparison.Ordinal)).ToList() ?? [];
                if (sinnbilder.Count != 8 || sinnbilder.Any(d => BildPixel(d).Item1 == 0))
                {
                    Fund(KlausurTeil.ProbeNamen[art] + ": " + sinnbilder.Count + " statt 8 gezeichnete Sinnbilder");
                }
                if (sinnbilder.Count > 1 && sinnbilder.Zip(sinnbilder.Skip(1)).Any(p => p.Second.TranslatePoint(default, p.First) is not { Y: > 0 }))
                {
                    Fund(KlausurTeil.ProbeNamen[art] + ": Sinnbilder nicht untereinander");
                }
                // die Liste ist so hoch wie ihr Inhalt (sonst liegt der Text darunter ueber dem letzten Sinnbild)
                foreach (var liste in e.ProbeInhalt?.GetVisualDescendants().OfType<SinnbildListe>() ?? [])
                {
                    var unten = liste.Children.Select(c => c.Bounds.Bottom).DefaultIfEmpty(0).Max();
                    if (unten > liste.Bounds.Height + 0.5)
                    {
                        Fund(KlausurTeil.ProbeNamen[art] + ": Sinnbild-Liste " + liste.Bounds.Height.ToString("0", inv) + " hoch, Inhalt bis "
                            + unten.ToString("0", inv) + " (ueberdeckt den Text darunter)");
                    }
                    Messwerte.Notiere("Pruefung 2026 Sinnbilder: Namen " + (liste.Nebeneinander ? "neben" : "unter") + " den Sinnbildern, Liste "
                        + liste.Bounds.Width.ToString("0", inv) + " x " + liste.Bounds.Height.ToString("0", inv));
                }
                // nie seitlich wischen: jedes Sinnbild samt Namen liegt ganz in der Breite der Ansicht
                if (e.ProbeInhalt is { } inhaltSb && sinnbilder.Any(d => d.TranslatePoint(new Point(d.Bounds.Width, 0), inhaltSb) is not { } r || r.X > inhaltSb.Bounds.Width + 0.5))
                {
                    Fund(KlausurTeil.ProbeNamen[art] + ": Sinnbild ragt rechts aus der Ansicht (nur mit Wischen zu sehen)");
                }
            }
            foreach (var kasten in kaesten)
            {
                var platz = kasten.Rollen.Viewport.Width;
                if (kasten.Bild.Bounds.Width > platz + 1 && !kasten.WischHinweis)
                {
                    Fund(KlausurTeil.ProbeNamen[art] + ": Bild " + kasten.Bild.GetType().Name + " " + kasten.Bild.Bounds.Width.ToString("0", inv)
                        + " breiter als der Platz " + platz.ToString("0", inv) + " ohne Hinweis \"wischen\"");
                }
                var (gezeichnet, flaeche) = BildPixel(kasten.Bild);
                if (gezeichnet * 100 < flaeche)
                {
                    Fund(KlausurTeil.ProbeNamen[art] + ": Bild " + kasten.Bild.GetType().Name + " leer (" + gezeichnet + " von " + flaeche + " Bildpunkten gezeichnet)");
                }
                if (string.IsNullOrEmpty(Avalonia.Automation.AutomationProperties.GetName(kasten.Bild)))
                {
                    Fund(KlausurTeil.ProbeNamen[art] + ": Bild " + kasten.Bild.GetType().Name + " ohne Namen fuer den Screenreader");
                }
                Messwerte.Notiere("Pruefung 2026 " + KlausurTeil.ProbeNamen[art] + ": Bild " + kasten.Bild.GetType().Name + " "
                    + kasten.Bild.Bounds.Width.ToString("0", inv) + " x " + kasten.Bild.Bounds.Height.ToString("0", inv) + ", Platz "
                    + platz.ToString("0", inv) + (kasten.WischHinweis ? ", wischen" : ""));
            }
        }
        funde += await NetzplanAnlageSpaltenbreiteAsync(ansicht, k, e, Fund);

        foreach (var art in new[] { PointerType.Mouse, PointerType.Touch })
        {
            var name = art == PointerType.Mouse ? "Maus" : "Finger";
            await Netzplan2026ProbeAsync(ansicht, k, e, ab + 1, art, t => Fund(name + ", Netzplan: " + t));
            await Sequenz2026ProbeAsync(ansicht, k, e, ab, art, t => Fund(name + ", Sequenz: " + t));
            await Relational2026ProbeAsync(ansicht, k, e, ab + 2, art, t => Fund(name + ", Tabellen-Formular: " + t));
        }
        k.Probe(ab);
        await ansicht.BildFertigAsync();
        Messwerte.Notiere("Pruefung 2026 neue Formen: " + (funde == 0 ? "keine Funde" : funde + " Funde")
            + " (Bilder, Sinnbilder ohne Wischen, Netzplan-Anlage, Bedienproben Maus und Finger mit Gegenproben)");
        return funde;
    }

    /// <summary>
    /// L-10 Frage 2 a: die Netzplan-Anlage (Welle 2) passt sich der Spalte an. Wo der Platz fuer die kleinste Verkleinerung reicht,
    /// darf nicht gewischt werden; wo gewischt wird, steht das Bild in voller Schrift.
    /// </summary>
    private static async Task<int> NetzplanAnlageSpaltenbreiteAsync(MainView ansicht, KlausurTeil k, EchtFormatTeil e, Action<string> fund)
    {
        var inv = System.Globalization.CultureInfo.InvariantCulture;
        k.Probe(KlausurTeil.EchtAb + 1 + EchtFormatTeil.Welle2Ab + 1);
        await ansicht.BildFertigAsync();
        var funde = 0;
        foreach (var kasten in e.ProbeInhalt?.GetVisualDescendants().OfType<Bildkasten>().Where(x => x.IsEffectivelyVisible && x.Bild is NetzplanBild) ?? [])
        {
            var bild = kasten.Bild;
            var platz = kasten.Rollen.Viewport.Width;
            // gewischt nur in voller Schrift und nur, wenn auch die kleinste Verkleinerung nicht gereicht haette
            if (kasten.WischHinweis && (bild.Massstab < 0.999 || bild.Mindestbreite * NetzplanBild.KleinsterMassstab <= platz - 1))
            {
                fund("Netzplan-Anlage: gewischt bei Massstab " + bild.Massstab.ToString("0.00", inv) + ", kleinste Breite "
                    + bild.Mindestbreite.ToString("0", inv) + ", Spalte " + platz.ToString("0", inv) + " (verkleinert bis "
                    + NetzplanBild.KleinsterMassstab.ToString("0.00", inv) + " haette gepasst)");
                funde++;
            }
            if (!kasten.WischHinweis && bild.Bounds.Width > platz + 1)
            {
                fund("Netzplan-Anlage: " + bild.Bounds.Width.ToString("0", inv) + " breiter als die Spalte " + platz.ToString("0", inv));
                funde++;
            }
            Messwerte.Notiere("Pruefung 2026 Netzplan-Anlage auf Spaltenbreite: Bild " + bild.Bounds.Width.ToString("0", inv) + ", Spalte "
                + platz.ToString("0", inv) + ", Massstab " + bild.Massstab.ToString("0.00", inv) + (kasten.WischHinweis ? ", wischen" : ", ganz"));
        }
        return funde;
    }

    private static async Task Netzplan2026ProbeAsync(MainView ansicht, KlausurTeil k, EchtFormatTeil e, int probe, PointerType art, Action<string> fund)
    {
        k.Probe(probe);
        await ansicht.BildFertigAsync();
        if (e.ProbeNeu2026.Values.OfType<EchtNetzplanTeil>().FirstOrDefault() is not { } netz)
        {
            fund("keine Eingabe im Lauf");
            return;
        }
        var bild = netz.Bild;
        // Vorgang antippen = gewaehlt, Karte mit seinen Feldern
        await Ziehen2026Async(ansicht, bild, bild.Mitte("C"), bild.Mitte("C"), art);
        if (bild.Gewaehlt != "C" || !netz.GetVisualDescendants().OfType<TextBox>().Any(t => Avalonia.Automation.AutomationProperties.GetName(t) == "C FAZ"))
        {
            fund("Antippen von C waehlt ihn nicht (gewaehlt " + (bild.Gewaehlt ?? "nichts") + ")");
        }
        // Gegenprobe: im Werkzeug "Wählen und verschieben" macht Ziehen von A auf D keinen Pfeil und verschiebt nicht auf D
        var pfeile = netz.Pfeile.Count;
        var lageA = bild.Orte["A"];
        await Ziehen2026Async(ansicht, bild, bild.Mitte("A"), bild.Mitte("D"), art);
        if (netz.Pfeile.Count != pfeile || bild.Orte["A"] != lageA)
        {
            fund("Gegenprobe: Ziehen im Werkzeug Wählen von A auf D aenderte Pfeile oder Lage");
        }
        // verschieben an eine freie Stelle (Zeile unter C), dann Rueckgaengig
        var lageD = bild.Orte["D"];
        var frei = new Point(bild.Mitte("C").X, bild.Mitte("C").Y + (bild.Mitte("C").Y - bild.Mitte("A").Y));
        await Ziehen2026Async(ansicht, bild, bild.Mitte("D"), frei, art);
        if (bild.Orte["D"] == lageD)
        {
            fund("D laesst sich nicht an eine freie Stelle ziehen");
        }
        await TippenAsync(ansicht, netz, "Rückgängig", art);
        if (bild.Orte["D"] != lageD)
        {
            fund("Rückgängig bringt D nicht zurueck");
        }
        // Pfeil ziehen C -> D, noch einmal = wieder weg; dann durch zweimal Antippen
        await TippenAsync(ansicht, netz, "Pfeil ziehen", art);
        await Ziehen2026Async(ansicht, bild, bild.Mitte("C"), bild.Mitte("D"), art);
        if (!netz.Pfeile.Contains(("C", "D")))
        {
            fund("Pfeil von C nach D laesst sich nicht ziehen");
        }
        await Ziehen2026Async(ansicht, bild, bild.Mitte("C"), bild.Mitte("D"), art);
        if (netz.Pfeile.Contains(("C", "D")))
        {
            fund("zweites Ziehen entfernt den Pfeil C-D nicht");
        }
        await Ziehen2026Async(ansicht, bild, bild.Mitte("C"), bild.Mitte("C"), art);
        await Ziehen2026Async(ansicht, bild, bild.Mitte("D"), bild.Mitte("D"), art);
        if (!netz.Pfeile.Contains(("C", "D")) || !netz.Json.Contains("\"D\":\"B, C\"", StringComparison.Ordinal))
        {
            fund("Pfeil durch Antippen von C und D fehlt oder wird nicht gespeichert (" + netz.Json + ")");
        }
        // kritischer Pfad: D antippen, Rueckgaengig nimmt ihn wieder heraus
        await TippenAsync(ansicht, netz, "Kritischer Pfad", art);
        await Ziehen2026Async(ansicht, bild, bild.Mitte("D"), bild.Mitte("D"), art);
        if (!netz.Kritisch.Contains("D"))
        {
            fund("Antippen im Werkzeug Kritischer Pfad setzt D nicht");
        }
        await TippenAsync(ansicht, netz, "Rückgängig", art);
        if (netz.Kritisch.Contains("D"))
        {
            fund("Rückgängig nimmt D nicht aus dem kritischen Pfad");
        }
    }

    private static async Task Sequenz2026ProbeAsync(MainView ansicht, KlausurTeil k, EchtFormatTeil e, int probe, PointerType art, Action<string> fund)
    {
        k.Probe(probe);
        await ansicht.BildFertigAsync();
        if (e.ProbeNeu2026.Values.OfType<EchtSequenzTeil>().FirstOrDefault() is not { } seq)
        {
            fund("keine Eingabe im Lauf");
            return;
        }
        var bild = seq.Bild;
        var t = seq.Ganz.Teilnehmer;
        var vorher = seq.Ganz.Nachrichten.Count;
        Point Linie(int i) => new(bild.LinieX(t[i].Id), bild.NeueY);
        // Gegenprobe: im Werkzeug "Wählen" macht Ziehen keine Nachricht
        await Ziehen2026Async(ansicht, bild, Linie(1), Linie(0), art);
        if (seq.Ganz.Nachrichten.Count != vorher || seq.Json.Length > 0)
        {
            fund("Gegenprobe: Ziehen im Werkzeug Wählen macht eine Nachricht");
        }
        await TippenAsync(ansicht, seq, "Nachricht ziehen", art);
        await Ziehen2026Async(ansicht, bild, Linie(1), Linie(0), art);
        var n = seq.Ganz.Nachrichten;
        if (n.Count != vorher + 1 || n[^1].Von != t[1].Id || n[^1].Nach != t[0].Id)
        {
            fund("Ziehen von " + t[1].Text + " nach " + t[0].Text + " macht keine Nachricht");
        }
        await Ziehen2026Async(ansicht, bild, Linie(2), Linie(2), art);
        await Ziehen2026Async(ansicht, bild, Linie(0), Linie(0), art);
        n = seq.Ganz.Nachrichten;
        if (n.Count != vorher + 2 || n[^1].Von != t[2].Id || n[^1].Nach != t[0].Id || !seq.Json.Contains("\"nachrichten\"", StringComparison.Ordinal))
        {
            fund("Antippen von " + t[2].Text + " und " + t[0].Text + " macht keine Nachricht oder speichert sie nicht");
        }
        await TippenAsync(ansicht, seq, "Rückgängig", art);
        if (seq.Ganz.Nachrichten.Count != vorher + 1)
        {
            fund("Rückgängig nimmt die letzte Nachricht nicht weg");
        }
    }

    private static async Task Relational2026ProbeAsync(MainView ansicht, KlausurTeil k, EchtFormatTeil e, int probe, PointerType art, Action<string> fund)
    {
        k.Probe(probe);
        await ansicht.BildFertigAsync();
        if (e.ProbeNeu2026.Values.OfType<EchtRelationalTeil>().FirstOrDefault() is not { } rel)
        {
            fund("keine Eingabe im Lauf");
            return;
        }
        var vorher = rel.Tabellen.Count;
        await TippenAsync(ansicht, rel, "Tabelle anfügen", art);
        var felder = rel.GetVisualDescendants().OfType<TextBox>().ToList();
        TextBox? Feld(string n) => felder.FirstOrDefault(f => Avalonia.Automation.AutomationProperties.GetName(f) == n);
        var nr = (vorher + 1).ToString(System.Globalization.CultureInfo.InvariantCulture);
        if (Feld("Tabelle " + nr + " Name") is not { } tabelle)
        {
            fund("Tabelle anfügen macht keine neue Karte");
            return;
        }
        tabelle.Text = "Tier";
        // Zieltabellen werden beim Verlassen des Namens neu gefuellt (wie mit der Tastatur): Fokus weiter auf das Attribut
        var attribut = Feld("Tabelle " + nr + " Attribut 1");
        tabelle.Focus();
        await ansicht.BildFertigAsync();
        attribut?.Focus();
        await ansicht.BildFertigAsync();
        if (attribut is null)
        {
            fund("neue Tabelle ohne Feld fuer das erste Attribut");
            return;
        }
        attribut.Text = "HalterNr";
        var wo = Avalonia.Automation.AutomationProperties.GetName(attribut)!;
        await TippenAsync(ansicht, rel, wo + " Fremdschlüssel", art);
        await ansicht.BildFertigAsync();
        var ziel = rel.GetVisualDescendants().OfType<ComboBox>().FirstOrDefault(c => Avalonia.Automation.AutomationProperties.GetName(c) == wo + " zeigt auf Tabelle");
        if (ziel is not { IsEffectivelyVisible: true })
        {
            fund("FK angekreuzt, aber keine Auswahl der Zieltabelle");
            return;
        }
        ziel.SelectedIndex = ziel.Items.Cast<object>().ToList().FindIndex(x => x as string == "Tierhalter");
        await ansicht.BildFertigAsync();
        if (!rel.Json.Contains("Tier(HalterNr [FK Tierhalter])", StringComparison.Ordinal))
        {
            fund("FK auf Tierhalter wird nicht gespeichert (" + rel.Json.Replace('\n', ' ') + ")");
        }
        // Gegenprobe: FK wieder weg = kein Fremdschluessel mehr, Auswahl verschwindet
        await TippenAsync(ansicht, rel, wo + " Fremdschlüssel", art);
        if (rel.Json.Contains("[FK", StringComparison.Ordinal) || ziel.IsEffectivelyVisible)
        {
            fund("Gegenprobe: FK abgehakt, aber weiter gespeichert oder Auswahl sichtbar");
        }
    }

    /// <summary>Druecken bei <paramref name="von"/>, in Schritten ziehen und bei <paramref name="bis"/> loslassen (gleich = Antippen).</summary>
    private static async Task Ziehen2026Async(MainView ansicht, Control bild, Point von, Point bis, PointerType art)
    {
        bild.BringIntoView(new Rect(von.X - 20, von.Y - 20, 40, 40));
        await ansicht.BildFertigAsync();
        if (TopLevel.GetTopLevel(bild) is not { } wurzel)
        {
            return;
        }
        Point W(Point p) => bild.TranslatePoint(p, wurzel) ?? p;
        var zeiger = new Pointer(Pointer.GetNextFreeId(), art, true);
        var druck = new PointerPointProperties(RawInputModifiers.LeftMouseButton, PointerUpdateKind.LeftButtonPressed);
        var halten = new PointerPointProperties(RawInputModifiers.LeftMouseButton, PointerUpdateKind.Other);
        var los = new PointerPointProperties(RawInputModifiers.None, PointerUpdateKind.LeftButtonReleased);
        bild.RaiseEvent(new PointerPressedEventArgs(bild, zeiger, wurzel, W(von), 0, druck, KeyModifiers.None));
        if (von != bis)
        {
            for (var i = 1; i <= 4; i++)
            {
                var p = new Point(von.X + ((bis.X - von.X) * i / 4), von.Y + ((bis.Y - von.Y) * i / 4));
                bild.RaiseEvent(new PointerEventArgs(InputElement.PointerMovedEvent, bild, zeiger, wurzel, W(p), 0, halten, KeyModifiers.None));
            }
        }
        bild.RaiseEvent(new PointerReleasedEventArgs(bild, zeiger, wurzel, W(bis), 0, los, KeyModifiers.None, MouseButton.Left));
        await ansicht.BildFertigAsync();
    }
}
