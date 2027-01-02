using System.Diagnostics;
using Godot;

namespace Lernplattform.GodotLernen;

/// <summary>
/// Nur Probe (Weisung EE-W5): Hilfen fuer das echte Tippen im Android-Emulator. Punkt 2: die Probe nennt das Textfeld in
/// Bildpunkten des Bildschirms (Zeile "&lt;kennwort&gt; feld x y b h"), <c>werkzeuge/oberflaechenprobe/emulator.sh</c> tippt mit
/// <c>adb shell input tap</c> in die Mitte (Godot 4.8 oeffnet die Bildschirmtastatur erst beim Tippen ins Feld; ein GrabFocus aus dem
/// Programm setzt nur den Fokus, Lauf 7 und 8: Hoehe 0), danach Hoehe der Tastatur und ob das Feld sichtbar bleibt.
/// Punkt 1: die aehnlichste Frage zu einem Text aus der Texterkennung (Bildpaar App | Godot mit derselben Frage).
/// </summary>
internal static class TippProbe
{
    /// <summary>EE-W51 Fund 2: liegt ein Teil der unteren Leiste ueber der Oberkante der Bildschirmtastatur (Hoehe in Bildpunkten)?</summary>
    private static bool LeisteUeberTastatur(LernRahmen rahmen, int tastatur)
    {
        var leiste = rahmen.UntereLeisteKnoten;
        return leiste.IsVisibleInTree() && Bildpunkte(leiste).Position.Y < DisplayServer.WindowGetSize().Y - Math.Max(0, tastatur) - 0.5f;
    }

    /// <summary>Rechteck eines Controls in Bildpunkten des Fensters (mit der Skala des Fensters).</summary>
    public static Rect2 Bildpunkte(Control c)
    {
        var t = c.GetGlobalTransformWithCanvas();
        var vp = c.GetViewport();
        var wurzel = c.GetTree().Root;
        while (vp is Window w && w != wurzel && w.GetParent() is { } eltern)
        {
            // eingebettetes Fenster (Dialog): eigene Skala, dann Lage im einbettenden Fenster
            t = new Transform2D(0, w.Position) * w.GetFinalTransform() * t;
            vp = eltern.GetViewport();
        }
        return vp.GetFinalTransform() * t * new Rect2(Vector2.Zero, c.Size);
    }

    public static string Text(Rect2 r) => $"{(int)r.Position.X} {(int)r.Position.Y} {(int)r.Size.X} {(int)r.Size.Y}";

    /// <summary>
    /// Nennt das Feld, wartet hoechstens 30 s auf die Bildschirmtastatur (nach dem Tippen von aussen), dann 60 Bilder fuer die
    /// angepasste Flaeche, und schreibt Hoehe, Feld, Fokus und ob das Feld ueber der Tastatur steht.
    /// </summary>
    public static async Task Ablauf(Node knoten, string kennwort, Func<Control> feld, Action<int>? nachTastatur = null)
    {
        // das Feld erst in den sichtbaren Teil rollen (im Fragen-Lernen steht es unter den Antworten)
        for (var n = feld().GetParent(); n is not null; n = n.GetParent())
        {
            if (n is ScrollContainer rollen)
            {
                await Bild(knoten);
                rollen.EnsureControlVisible(feld());
                break;
            }
        }
        for (var i = 0; i < 30; i++)
        {
            await Bild(knoten);
        }
        GD.Print(kennwort + " feld " + Text(Bildpunkte(feld())) + " fenster " + DisplayServer.WindowGetSize().X + " " + DisplayServer.WindowGetSize().Y);
        var uhr = Stopwatch.StartNew();
        var hoehe = 0;
        while (uhr.Elapsed.TotalSeconds < 30 && hoehe <= 0)
        {
            await Bild(knoten);
            hoehe = DisplayServer.VirtualKeyboardGetHeight();
        }
        var bis = uhr.Elapsed.TotalMilliseconds;
        nachTastatur?.Invoke(hoehe);
        for (var i = 0; i < 60; i++)
        {
            await Bild(knoten);
        }
        hoehe = DisplayServer.VirtualKeyboardGetHeight();
        var f = feld();
        var r = Bildpunkte(f);
        var frei = DisplayServer.WindowGetSize().Y - hoehe;
        GD.Print(kennwort + " Tastatur: Hoehe " + hoehe + " px nach " + (int)bis + " ms, Feld " + Text(r) + ", Fokus " + (f.HasFocus() ? "ja" : "nein")
            + ", frei bis " + frei + " px, Feld sichtbar " + (hoehe > 0 && r.End.Y <= frei && r.Position.Y >= 0 ? "ja" : "nein"));
    }

    /// <summary>
    /// A 1.68.3 (Weisung EE-W50 Punkt 2, Frage EE-35 F1 b): wie ein Mensch die Lupe antippen. Nennt die Lupe in Bildpunkten
    /// (Zeile "LUPE knopf x y b h"), die Emulator-Probe tippt mit <c>adb shell input tap</c> hinein; dann hoechstens 60 s auf die
    /// Suche und hoechstens 30 s auf die Bildschirmtastatur warten (die alte App oeffnet sie mit dem Antippen der Lupe). Zeile
    /// "SUCHE nach_lupe Tastatur: Hoehe &lt;px&gt; ..., Fokus ja|nein, bearbeitet ja|nein" (Tor: Hoehe &gt; 0).
    /// </summary>
    public static async Task LupeAsync(Node knoten, LernRahmen rahmen)
    {
        if (rahmen.LupeKnopf is not { } lupe)
        {
            GD.Print("LUPE fehlt");
            return;
        }
        for (var i = 0; i < 10; i++)
        {
            await Bild(knoten);
        }
        GD.Print("LUPE knopf " + Text(Bildpunkte(lupe)) + " fenster " + DisplayServer.WindowGetSize().X + " " + DisplayServer.WindowGetSize().Y
            + " lage " + LernGeraet.FensterLage().X + " " + LernGeraet.FensterLage().Y);
        var uhr = Stopwatch.StartNew();
        while (uhr.Elapsed.TotalSeconds < 60 && rahmen.Seite is not Seiten.SucheSeite)
        {
            await Bild(knoten);
        }
        if (rahmen.Seite is not Seiten.SucheSeite suche)
        {
            GD.Print("SUCHE nach_lupe nicht gezeigt");
            return;
        }
        var bisSuche = uhr.Elapsed.TotalMilliseconds;
        var hoehe = 0;
        uhr.Restart();
        while (uhr.Elapsed.TotalSeconds < 30 && hoehe <= 0)
        {
            await Bild(knoten);
            hoehe = DisplayServer.VirtualKeyboardGetHeight();
        }
        for (var i = 0; i < 30; i++)
        {
            await Bild(knoten);
        }
        hoehe = DisplayServer.VirtualKeyboardGetHeight();
        GD.Print("SUCHE nach_lupe Tastatur: Hoehe " + hoehe + " px nach " + (int)uhr.Elapsed.TotalMilliseconds + " ms (Suche nach " + (int)bisSuche
            + " ms), Fokus " + (suche.Feld.HasFocus() ? "ja" : "nein") + ", bearbeitet " + (suche.Feld.IsEditing() ? "ja" : "nein")
            + ", Tastatur moeglich " + (DisplayServer.HasFeature(DisplayServer.Feature.VirtualKeyboard) ? "ja" : "nein")
            // EE-W50a Fund 2 (Ursache): Godot 4.8 zeigt auf Android keine Bildschirmtastatur, solange es eine Hardware-Tastatur meldet
            // (GodotEditText.showKeyboard: "if (hasHardwareKeyboard()) return"; Konfiguration keyboard != NOKEYS oder ein externes
            // alphabetisches Eingabegeraet); die alte App (Avalonia) zeigt sie immer
            + ", hw_tastatur " + (DisplayServer.HasHardwareKeyboard() ? "ja" : "nein")
            // EE-W51 Fund 2: untere Leiste unter der Tastatur wie alt (Tor leiste_unten nein); Unterkante der Seite und Fenster in
            // Bildpunkten nur zur Auskunft (freier Inhalt)
            // seit 35cc41c+1: die Leiste bleibt im Rahmen stehen wie in der alten App, "ja" heisst ein Teil von ihr liegt ueber der
            // Oberkante der Tastatur (sichtbar), "nein" verdeckt oder ausgeblendet
            + ", leiste_unten " + (LeisteUeberTastatur(rahmen, hoehe) ? "ja" : "nein") + ", seite_unten " + (int)Bildpunkte(rahmen.Seite).End.Y
            + " px, fenster " + DisplayServer.WindowGetSize().Y + " px"
            // A 1.69.1 (F1 edge_to_edge): das Fenster reicht jetzt bis unter die Leisten; das alte Fensterende ist das Ende der sicheren
            // Flaeche (Godot polsterte bis A 1.69.0 den DecorView um genau diese Einsaetze)
            + ", sicher_unten " + DisplayServer.GetDisplaySafeArea().End.Y + " px");
        if (hoehe > 0)
        {
            return;
        }
        // nur Ursachensuche (kein Tor, keine Wiederholung des Tors): zeigt Godot die Tastatur, wenn man sie direkt verlangt?
        DisplayServer.VirtualKeyboardShow(suche.Feld.Text);
        uhr.Restart();
        while (uhr.Elapsed.TotalSeconds < 10 && DisplayServer.VirtualKeyboardGetHeight() <= 0)
        {
            await Bild(knoten);
        }
        GD.Print("SUCHE diagnose direkt Tastatur: Hoehe " + DisplayServer.VirtualKeyboardGetHeight() + " px");
    }

    /// <summary>Aehnlichkeit zweier Texte 0..1 (Zeichenpaare, Gross/klein und Leerraum egal), robust gegen Lesefehler.</summary>
    public static double Aehnlichkeit(string a, string b)
    {
        static List<string> Paare(string s)
        {
            var t = new string(s.ToLowerInvariant().Where(char.IsLetterOrDigit).ToArray());
            return Enumerable.Range(0, Math.Max(0, t.Length - 1)).Select(i => t.Substring(i, 2)).ToList();
        }
        var pa = Paare(a);
        var pb = Paare(b);
        if (pa.Count == 0 || pb.Count == 0)
        {
            return 0;
        }
        var rest = pb.GroupBy(x => x).ToDictionary(g => g.Key, g => g.Count());
        var gleich = 0;
        foreach (var p in pa)
        {
            if (rest.TryGetValue(p, out var n) && n > 0)
            {
                rest[p] = n - 1;
                gleich++;
            }
        }
        return 2.0 * gleich / (pa.Count + pb.Count);
    }

    /// <summary>
    /// Der aehnlichste Kandidat. Mehrzeiliger Text (alle Zeilen der Texterkennung): je Kandidat zaehlt die beste einzelne Zeile oder
    /// das beste Paar benachbarter Zeilen (lange Fragen brechen um).
    /// </summary>
    public static string Aehnlichste(string text, IEnumerable<string> kandidaten)
    {
        var zeilen = text.Split('\n', StringSplitOptions.RemoveEmptyEntries);
        var stuecke = zeilen.Concat(zeilen.Zip(zeilen.Skip(1), (a, b) => a + " " + b)).ToList();
        return kandidaten.MaxBy(k => stuecke.Max(z => Aehnlichkeit(z, k))) ?? text;
    }

    private static async Task Bild(Node knoten) => await knoten.ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
}
