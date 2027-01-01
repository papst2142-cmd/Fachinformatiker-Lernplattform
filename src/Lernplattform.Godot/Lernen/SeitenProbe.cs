using Godot;
using Lernplattform.Core.Design;
using Lernplattform.GodotLernen.Seiten;

namespace Lernplattform.GodotLernen;

/// <summary>
/// U2 (EE-W31): Probe fuer die Bildpaare App gegen Godot je Seite. <c>--seite &lt;id&gt;</c> zeigt die Seite im Rahmen (Seitenleiste,
/// Kopfleiste) wie die App sie nach dem Oeffnen zeigt; mit <c>--bild &lt;datei&gt;</c> wird nach dem Laden ein Bild gespeichert und das
/// Programm beendet. Ids wie <c>Navigation.KopfPc</c> (dashboard, ...).
/// </summary>
internal static class SeitenProbe
{
    /// <summary>Zusatz nach dem Doppelpunkt (<c>help:offen</c> = Abschnitt lernen aufgeklappt, <c>&lt;id&gt;:unten</c> = ganz nach unten gerollt),
    /// wie das Foto-Werkzeug der App.</summary>
    private static string _zusatz = "";

    private static Palette? _palette;

    public static Control? Bauen(string id, Palette p, Action beenden)
    {
        var teile = id.Split(':');
        // U3 (GU 71): weitere Zusaetze nach einem zweiten Doppelpunkt wie "|" ("abschluss:reiter=antrag:unten")
        _zusatz = teile.Length > 1 ? string.Join('|', teile[1..]) : "";
        var wahl = new Seitenwahl(p);
        var rahmen = wahl.Rahmen(teile[0], beenden);
        if (rahmen is null && wahl.Rahmen("dashboard", beenden) is { } start)
        {
            // A 1.68.2: Eintraege ohne eigene Seite (Pruefung, b1, b2, wiso) oeffnen wie ein Antippen der Leiste (Seitenwahl.Zeige);
            // bleibt das Dashboard stehen, gibt es die Seite nicht (z. B. Handy "Lernen"/"Mehr" fehlen bis heute: rot)
            wahl.Zeige(teile[0]);
            rahmen = wahl.Aktuell == "dashboard" ? null : start;
        }
        _palette = p;
        if (rahmen is not null)
        {
            // U2 (GU 70): "Rundgang starten" der Hilfe oeffnet den Rundgang (RundgangEbene)
            RundgangEbene.Anbinden(wahl, rahmen, p);
        }
        if (rahmen is null)
        {
            GD.PrintErr("SEITENPROBE FEHLER unbekannte Seite " + id);
        }
        return rahmen;
    }

    /// <summary>
    /// A 1.68.2 (EE-W49 Punkt 3): wie <see cref="BildAsync"/> bis die Seite steht, dann (nach Drehen und Leisten, 2 s) die Zeilen
    /// "AUSSPARUNG anlass=seite=&lt;id&gt; ..." und "SEITENPROBE bereit &lt;id&gt;"; das Bild macht die Emulator-Probe vom Geraet.
    /// </summary>
    public static async Task BereitAsync(Control wurzel, Control rahmen, string id)
    {
        foreach (var g in AlleSeiten(rahmen).OfType<ISeiteGeladen>())
        {
            await g.Geladen;
        }
        await SuchenAsync(wurzel, rahmen);
        await wurzel.ToSignal(wurzel.GetTree().CreateTimer(2.0, processAlways: true), SceneTreeTimer.SignalName.Timeout);
        LernGeraet.Pruefen(wurzel, "seite=" + id);
        KrumenZeile(rahmen, id);
        GD.Print("SEITENPROBE bereit " + id);
    }

    /// <summary>
    /// A 1.68.3 (EE-W50 Punkt 3): Lage der Brotkrumen fuer den Vergleich mit der alten App (Handy: immer neben dem Logo); EE-W50a
    /// Fund 3: dazu der Abstand der Symbole (Wegweiser, Lupe, X) zum rechten Rand, Tor in handy_emulator.sh (soll 6).
    /// </summary>
    private static IEnumerable<Node> Nachfahren(Node n)
    {
        foreach (var k in n.GetChildren())
        {
            yield return k;
            foreach (var e in Nachfahren(k))
            {
                yield return e;
            }
        }
    }

    public static void KrumenZeile(Control rahmen, string id)
    {
        // EE-W50a Fund 4a (Waechter): keine Unterschrift eines Kartenkopfs endet mit einem einzelnen Wort in der letzten Zeile
        // (Tor: Unter nie breiter als die 2/5-Spalte der App, dann bricht es um wie alt; die Waisen selbst nur zur Auskunft, auch die
        // alte App hat welche, z. B. "Tagesziel und | Wiederholung")
        var koepfe = Nachfahren(rahmen).OfType<Seiten.KartenKopf>().Where(k => k.IsVisibleInTree()).ToList();
        var waisen = koepfe.Select(k => k.Waise()).OfType<string>().ToList();
        var breit = koepfe.Where(k => k.UnterZuBreit).Select(k => k.Waise() ?? "").ToList();
        GD.Print("SEITENPROBE unter " + id + " zu_breit=" + breit.Count + " waisen=" + waisen.Count + string.Concat(waisen.Select(w => " [" + w + "]")));
        // EE-W50a Fund 4b (Waechter): Spalten der Kachel-Raster (Fortschritt: alt am Tablet drei nebeneinander)
        var raster = Nachfahren(rahmen).OfType<Seiten.SpaltenRaster>().Where(k => k.IsVisibleInTree()).Select(k => k.SpaltenJetzt).ToList();
        GD.Print("SEITENPROBE raster " + id + " spalten=" + (raster.Count == 0 ? "-" : string.Join(",", raster)));
        if (rahmen is LernRahmen r)
        {
            GD.Print("SEITENPROBE leiste " + id + " " + r.LeisteZeile());   // EE-W50a Fund 5 (Waechter)
            // EE-W50a Fund 6 (Waechter): hinter der Oberflaeche die Hintergrundfarbe bg (sonst heller Strich an halben Bildpunkten)
            GD.Print("SEITENPROBE grund " + id + " gleich=" + (_palette is { } pal && RenderingServer.GetDefaultClearColor().IsEqualApprox(AppStil.F(pal, "bg")) ? "ja" : "nein"));
            GD.Print("SEITENPROBE krumen " + id + " lage=" + (r.KrumenUnten ? "unten" : "neben") + " symbole_rechts="
                + Mathf.RoundToInt(r.SymboleAbstandRechts));
        }
    }

    /// <summary>
    /// Zusatz "such=&lt;Begriff&gt;" (Suche-Seite mit Treffern): sucht wie ein Druck auf die Eingabetaste und wartet, bis alle Zeilen
    /// stehen. A 1.68.3 (EE-W52 Punkt 2): auch in der Emulator-Probe (BereitAsync), damit das Wischen ueber der Ergebnisliste laeuft.
    /// </summary>
    private static async Task SuchenAsync(Node wirt, Control rahmen)
    {
        var baum = wirt.GetTree();
        if (_zusatz.StartsWith("such=", StringComparison.Ordinal))
        {
            foreach (var s in AlleSeiten(rahmen).OfType<SucheSeite>())
            {
                await s.SuchenAsync(_zusatz[5..]);
                while (!s.Fertig)
                {
                    await wirt.ToSignal(baum, SceneTree.SignalName.ProcessFrame);
                }
            }
        }
    }

    /// <summary>Nach dem Laden der Seite (Dashboard: Werte gerechnet) einige Bilder warten, dann das Bild speichern.</summary>
    /// <summary>A 1.69.1 (Funktionsprobe): warten, bis jede Seite im Rahmen geladen ist (wie am Anfang von <see cref="BildAsync"/>).</summary>
    public static async Task GeladenAsync(Node wirt, Control rahmen)
    {
        foreach (var g in AlleSeiten(rahmen).OfType<ISeiteGeladen>())
        {
            await g.Geladen;
        }
        await wirt.ToSignal(wirt.GetTree(), SceneTree.SignalName.ProcessFrame);
        if (_zusatz == "alle")
        {
            foreach (var o in AlleSeiten(rahmen).OfType<OptionenSeite>())
            {
                o.AllesAufklappen();
            }
        }
    }

    public static async Task BildAsync(Node wirt, Control rahmen, string datei)
    {
        var baum = wirt.GetTree();
        if (rahmen.FindChild("*", true, false) is not null)
        {
            foreach (var g in AlleSeiten(rahmen).OfType<ISeiteGeladen>())
            {
                await g.Geladen;
            }
        }
        await wirt.ToSignal(baum, SceneTree.SignalName.ProcessFrame);
        if (_zusatz == "offen")
        {
            foreach (var h in AlleSeiten(rahmen).OfType<HilfeSeite>())
            {
                h.Oeffnen("lernen");
            }
        }
        if (_zusatz.StartsWith("auf=", StringComparison.Ordinal) || _zusatz == "alle")
        {
            foreach (var o in AlleSeiten(rahmen).OfType<OptionenSeite>())
            {
                if (_zusatz == "alle")
                {
                    o.AllesAufklappen();
                }
                else
                {
                    foreach (var id in _zusatz[4..].Split('|')[0].Split('+'))
                    {
                        o.OeffneBereich(id, false);
                    }
                    await wirt.ToSignal(baum, SceneTree.SignalName.ProcessFrame);
                    await o.SpielZeileGelesen;   // Karte "Spiel": Zeile zum Platz liest im Hintergrund
                    await o.SpielstandTextGelesen;
                }
            }
        }
        // U4 (EE-W33): "|wahl=<wert>" waehlt in den Optionen die Auswahl mit diesem Wert (Schrift, Darstellung) wie ein Antippen;
        // danach baut die Seitenwahl die Oberflaeche neu (Bild zeigt den neuen Rahmen an derselben Stelle)
        if (_zusatz.Split('|').FirstOrDefault(t => t.StartsWith("wahl=", StringComparison.Ordinal)) is { } wahl)
        {
            await wirt.ToSignal(baum, SceneTree.SignalName.ProcessFrame);
            await wirt.ToSignal(baum, SceneTree.SignalName.ProcessFrame);
            var knopf = AlleSeiten(rahmen).OfType<CheckBox>().FirstOrDefault(c => c.HasMeta("wert") && c.GetMeta("wert").AsString() == wahl[5..]);
            GD.Print("SEITENPROBE wahl " + wahl[5..] + (knopf is null ? " fehlt" : ""));
            if (knopf is not null)
            {
                knopf.ButtonPressed = true;
            }
        }
        await SuchenAsync(wirt, rahmen);
        // U3 (GU 71): "reiter=<schluessel>" zeigt im Abschlussprojekt den Reiter (wie ein Klick), "hinweis" dazu den Hinweis der Frage
        if (_zusatz.Split('|').FirstOrDefault(t => t.StartsWith("reiter=", StringComparison.Ordinal)) is { } reiter
            && AlleSeiten(rahmen).OfType<Seiten.AbschlussprojektSeite>().FirstOrDefault() is { } abschluss)
        {
            abschluss.Probe(reiter[7..]);
            if (_zusatz.Split('|').Contains("hinweis"))
            {
                abschluss.ProbeHinweis(true);
            }
        }
        // U3 (GU 72): "probe=<n>" zeigt im Pruefungstrainer die Probe der App (0 Frage, 1 Ergebnis), "klausur=<n>" die Art Prüfung mit der
        // Ansicht n von KlausurTeil.Probe (0 Uebersicht SI, 1 AE, 2 DV mit Meldungen, ab 3 die Ansicht n - 3 von EchtFormatTeil.Probe wie
        // ProbeNamen der App, z. B. "quiz:klausur=57" SQL 2026; mit "|unten" ganz nach unten gerollt); speichert nichts
        if (AlleSeiten(rahmen).OfType<Seiten.TrainerSeite>().FirstOrDefault() is { } trainer)
        {
            if (_zusatz.StartsWith("probe=", StringComparison.Ordinal))
            {
                trainer.Probe(int.Parse(_zusatz[6..], System.Globalization.CultureInfo.InvariantCulture));
            }
            // U3 (GU 73): "wiso=<reiter>#<aufgabe>[#b]" zeigt die WiSo-Ansicht 2026 des ersten Satzes (b = bewertet), ohne Lauf
            if (_zusatz.StartsWith("wiso=", StringComparison.Ordinal))
            {
                trainer.ArtWaehlen(Lernplattform.Core.Texte.TrainerTexte.Pruefung);
                await wirt.ToSignal(baum, SceneTree.SignalName.ProcessFrame);
                var w = _zusatz[5..].Split('|')[0].Split('#');
                trainer.Klausur?.Echt.WisoProbe(w[0], w.Length > 1 ? int.Parse(w[1], System.Globalization.CultureInfo.InvariantCulture) : 1,
                    w.Length > 2 && w[2] == "b");
            }
            if (_zusatz.StartsWith("klausur=", StringComparison.Ordinal))
            {
                trainer.ArtWaehlen(Lernplattform.Core.Texte.TrainerTexte.Pruefung);
                await wirt.ToSignal(baum, SceneTree.SignalName.ProcessFrame);
                trainer.Klausur?.Probe(int.Parse(_zusatz[8..].Split('|')[0], System.Globalization.CultureInfo.InvariantCulture));
            }
        }
        // U3 (GU 73): "klick=<text>#<n>" drueckt den n-ten sichtbaren Knopf mit diesem Text (ab 1; mehrere mit "+" nacheinander), z. B.
        // "klick=Üben#1" oeffnet in AP1 die Prüfungsfragen eingebettet; gleich in der Fotoprobe der App
        if (_zusatz.Split('|').FirstOrDefault(t => t.StartsWith("klick=", StringComparison.Ordinal)) is { } klick)
        {
            foreach (var schritt in klick[6..].Split('+'))
            {
                for (var i = 0; i < 10; i++)
                {
                    await wirt.ToSignal(baum, SceneTree.SignalName.ProcessFrame);
                }
                var (text, nummer) = schritt.Split('#') is [var t, var n] ? (t, int.Parse(n, System.Globalization.CultureInfo.InvariantCulture)) : (schritt, 1);
                var knopf = AlleSeiten(rahmen).OfType<Button>().Where(b => b.IsVisibleInTree() && b.Text == text && !InPillen(b)).Skip(nummer - 1).FirstOrDefault();
                if (knopf is null)
                {
                    GD.Print("SEITENPROBE FEHLER kein Knopf " + schritt);
                    break;
                }
                knopf.EmitSignal(BaseButton.SignalName.Pressed);
            }
        }
        // U2 (GU 70): "rundgang=<n>" zeigt ueber der Seite den Rundgang (Probe, speichert nichts) auf Seite n (1 bis 5)
        if (_zusatz.StartsWith("rundgang=", StringComparison.Ordinal) && _palette is not null
            && RundgangEbene.Probe(wirt, _palette) is { } rundgang)
        {
            rundgang.Springen(int.Parse(_zusatz[9..], System.Globalization.CultureInfo.InvariantCulture) - 1);
        }
        for (var i = 0; i < 20; i++)
        {
            if (i == 5 && (_zusatz == "unten" || _zusatz.EndsWith("|unten", StringComparison.Ordinal)) && AlleSeiten(rahmen).OfType<ScrollContainer>().FirstOrDefault(s => s.GetParent() is not ScrollContainer && s.IsVisibleInTree() && s.HorizontalScrollMode == ScrollContainer.ScrollMode.Disabled && s is not null && s.Size.X > 300) is { } rolle)
            {
                rolle.ScrollVertical = (int)rolle.GetVScrollBar().MaxValue;
            }
            // GU 74: "|zu=<Text>[#n]" rollt den n-ten sichtbaren Text mit genau diesem Inhalt (ohne Gross/Klein) an den oberen Rand (10 Luft),
            // gleich im Foto-Werkzeug der App
            if (i == 5 && _zusatz.Split('|').FirstOrDefault(t => t.StartsWith("zu=", StringComparison.Ordinal)) is { } zu)
            {
                var ziel = zu[3..].Split('#');
                var nummer = ziel.Length > 1 ? int.Parse(ziel[1], System.Globalization.CultureInfo.InvariantCulture) : 1;
                var rollen = AlleSeiten(rahmen).OfType<ScrollContainer>().FirstOrDefault(s => s.GetParent() is not ScrollContainer && s.IsVisibleInTree()
                    && s.HorizontalScrollMode == ScrollContainer.ScrollMode.Disabled && s.Size.X > 300);
                var text = AlleSeiten(rahmen).OfType<Label>().Where(l => l.IsVisibleInTree() && string.Equals(l.Text, ziel[0].Replace("_", " "), StringComparison.OrdinalIgnoreCase))
                    .Skip(nummer - 1).FirstOrDefault();
                if (rollen is null || text is null || rollen.GetChildCount() == 0 || rollen.GetChild(0) is not Control inhalt)
                {
                    GD.Print("SEITENPROBE FEHLER zu " + zu);
                }
                else
                {
                    rollen.ScrollVertical = (int)Math.Max(0, text.GlobalPosition.Y - inhalt.GlobalPosition.Y - 10);
                }
            }
            await wirt.ToSignal(baum, SceneTree.SignalName.ProcessFrame);
        }
        await wirt.ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        wirt.GetViewport().GetTexture().GetImage().SavePng(datei);
        GD.Print("SEITENPROBE bild " + datei);
    }

    /// <summary>Knopf einer Pillen-Reihe (Üben | Prüfen); die Probe "klick" zaehlt nur Knoepfe der Seite selbst.</summary>
    private static bool InPillen(Node n) => n.GetParent() is { } e && (e is Seiten.PillenReihe || InPillen(e));

    private static IEnumerable<Node> AlleSeiten(Node n)
    {
        foreach (var k in n.GetChildren())
        {
            yield return k;
            foreach (var e in AlleSeiten(k))
            {
                yield return e;
            }
        }
    }
}
