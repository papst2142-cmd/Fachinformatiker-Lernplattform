using System.Diagnostics;
using Godot;

namespace Lernplattform.GodotLernen;

/// <summary>
/// Nur Probe (A 1.68.3, Weisung EE-W52 Punkt 2): Wischen mit dem Finger wie ein Mensch, im Android-Emulator. Die Probe nennt einen
/// Knopf im sichtbaren Teil der Seite (sonst die Flaeche in der Mitte) in Bildpunkten des Bildschirms (Zeile "WISCH ziel ..."),
/// <c>werkzeuge/godot/handy_emulator.sh</c> zieht mit <c>adb shell input swipe</c> von dort nach oben (steht der Bildlauf schon am Ende: nach unten,
/// Zeile endet mit "richtung hoch|runter"). Danach die Zeile
/// "WISCH ergebnis &lt;id&gt; vorher a nachher b gerollt c schwung d ausgeloest ja|nein seite_gleich ja|nein umgestellt n"
/// (Tor: gerollt &gt; 0, ausgeloest nein, seite_gleich ja). Dann "WISCH tippen ..." mit der neuen Lage des Knopfs: die Probe
/// tippt hinein, Zeile "WISCH getippt &lt;id&gt; ja|nein" (ein Tippen bleibt ein Tippen). Gegenprobe <c>--wischen-alt</c>
/// (Stand A 1.68.2): ueber einem Knopf rollt nichts.
/// </summary>
internal static class WischProbe
{
    public static async Task Async(Node knoten, LernRahmen rahmen, string id, bool tastaturLassen = false)
    {
        // A 1.68.3 (EE-W52 Punkt 2, Lauf 52752673632): die Suche fokussiert ihr Feld, die Bildschirmtastatur ist offen und liegt ueber
        // der Ergebnisliste; ein Zug dort landet auf der Tastatur (in der alten App genauso). Wie ein Mensch erst die Tastatur
        // schliessen (alte App: MainActivity alt_seite gleich), dann ueber der Liste wischen. Gegenprobe --tastatur-lassen: sie bleibt offen.
        if (!tastaturLassen)
        {
            rahmen.GetViewport().GuiReleaseFocus();
            DisplayServer.VirtualKeyboardHide();
        }
        for (var i = 0; i < 20; i++)
        {
            await Bild(knoten);
        }
        GD.Print("WISCH tastatur " + id + " hoehe " + DisplayServer.VirtualKeyboardGetHeight() + (tastaturLassen ? " gegenprobe" : ""));
        var rollen = Nachfahren(rahmen).OfType<ScrollContainer>()
            .Where(s => s.IsVisibleInTree() && s.VerticalScrollMode != ScrollContainer.ScrollMode.Disabled && s.GetVScrollBar().MaxValue > s.Size.Y + 1)
            .OrderByDescending(s => s.Size.X * s.Size.Y).FirstOrDefault();
        if (rollen is null)
        {
            GD.Print("WISCH fehlt " + id + " (kein Bildlauf mit mehr Inhalt als Platz)");
            return;
        }
        var sicht = rollen.GetGlobalRect();
        // Steht der Bildlauf schon am Ende (z. B. Seitenleiste am Tablet, zum aktiven Eintrag gerollt), zieht der Finger nach unten:
        // sonst kann nichts rollen, in der alten App genauso wenig
        var hoechst = (int)(rollen.GetVScrollBar().MaxValue - rollen.Size.Y);
        var runter = rollen.ScrollVertical >= hoechst - 1;
        var (von, bis, mitte) = runter ? (0.15f, 0.6f, 0.4f) : (0.4f, 0.85f, 0.6f);
        // ein Knopf ganz im sichtbaren Teil, Mitte im Band 40..85 % der Hoehe (runter 15..60 %: Platz fuer den Zug)
        var knopf = Nachfahren(rollen).OfType<BaseButton>()
            .Where(b => b.IsVisibleInTree() && !b.Disabled && sicht.Encloses(b.GetGlobalRect())
                && b.GetGlobalRect().GetCenter().Y > sicht.Position.Y + sicht.Size.Y * von
                && b.GetGlobalRect().GetCenter().Y < sicht.Position.Y + sicht.Size.Y * bis)
            .OrderBy(b => Math.Abs(b.GetGlobalRect().GetCenter().Y - (sicht.Position.Y + sicht.Size.Y * mitte))).FirstOrDefault();
        var ausgeloest = 0;
        if (knopf is not null)
        {
            knopf.Pressed += () => ausgeloest++;
            knopf.Toggled += _ => ausgeloest++;
        }
        var getipptVorher = FingerWischen.Getippt;
        var seite = rahmen.Seite;
        var r = knopf is not null ? TippProbe.Bildpunkte(knopf)
            : TippProbe.Bildpunkte(rollen) is var g ? new Rect2(g.Position + g.Size * new Vector2(0.4f, 0.55f), g.Size * 0.2f) : default;
        var vorher = rollen.ScrollVertical;
        var beimLoslassen = -1;
        void Los() => beimLoslassen = rollen.ScrollVertical;
        FingerWischen.Losgelassen += Los;
        var lage = LernGeraet.FensterLage();
        GD.Print("WISCH ziel " + id + " " + (knopf is not null ? "knopf " + knopf.GetType().Name : "flaeche -") + " " + TippProbe.Text(r)
            + " lage " + lage.X + " " + lage.Y + " rollen " + vorher + " max " + hoechst
            + " umgestellt " + FingerWischen.Umgestellt + (FingerWischen.AusFuerGegenprobe ? " gegenprobe" : "") + " richtung " + (runter ? "runter" : "hoch"));
        // hoechstens 60 s auf den Zug (bewegt oder losgelassen), dann 3 s Weiterrollen
        var uhr = Stopwatch.StartNew();
        while (uhr.Elapsed.TotalSeconds < 60 && rollen.ScrollVertical == vorher && beimLoslassen < 0)
        {
            await Bild(knoten);
        }
        uhr.Restart();
        while (uhr.Elapsed.TotalSeconds < 3 || (beimLoslassen < 0 && uhr.Elapsed.TotalSeconds < 10))
        {
            await Bild(knoten);
        }
        FingerWischen.Losgelassen -= Los;
        var nachher = rollen.ScrollVertical;
        var ausgeloestJa = ausgeloest > 0 || FingerWischen.Getippt != getipptVorher;
        GD.Print("WISCH ergebnis " + id + " vorher " + vorher + " nachher " + nachher + " gerollt " + Math.Abs(nachher - vorher)
            + " schwung " + (beimLoslassen < 0 ? "-" : Math.Abs(nachher - beimLoslassen).ToString(System.Globalization.CultureInfo.InvariantCulture))
            + " ausgeloest " + (ausgeloestJa ? "ja" : "nein") + " seite_gleich " + (ReferenceEquals(seite, rahmen.Seite) ? "ja" : "nein")
            + " umgestellt " + FingerWischen.Umgestellt);
        if (knopf is null || !GodotObject.IsInstanceValid(knopf) || !knopf.IsVisibleInTree())
        {
            return;
        }
        // ein Tippen bleibt ein Tippen: den Knopf (neue Lage) ganz ins Bild holen und nennen
        rollen.EnsureControlVisible(knopf);
        for (var i = 0; i < 20; i++)
        {
            await Bild(knoten);
        }
        ausgeloest = 0;
        GD.Print("WISCH tippen " + id + " " + TippProbe.Text(TippProbe.Bildpunkte(knopf)) + " lage " + lage.X + " " + lage.Y);
        uhr.Restart();
        while (uhr.Elapsed.TotalSeconds < 30 && ausgeloest == 0)
        {
            await Bild(knoten);
        }
        GD.Print("WISCH getippt " + id + " " + (ausgeloest > 0 ? "ja" : "nein"));
    }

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

    private static async Task Bild(Node knoten) => await knoten.ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
}
