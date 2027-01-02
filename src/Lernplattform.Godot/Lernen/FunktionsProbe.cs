using System.Security.Cryptography;
using System.Text;
using Godot;
using Lernplattform.Core.Design;
using Lernplattform.GodotLernen.Seiten;

namespace Lernplattform.GodotLernen;

/// <summary>
/// A 1.69.1 (Weisung EE-W62i Auflage 1, EE-W62f „jede Funktion“): Funktionsprobe der Lernseiten in der echten App.
/// <c>--seite &lt;id&gt; --funktionsprobe</c> baut die Seite wie die App (<see cref="SeitenProbe.Bauen"/>) und drueckt JEDEN sichtbaren
/// Knopf des Seiteninhalts einmal mit einem echten Mausklick (<see cref="Input.ParseInputEvent"/> in der Mitte des Knopfs, vorher in
/// den sichtbaren Bereich gerollt). Vor jedem Knopf wird die Seite frisch gebaut, damit kein Knopf vom vorigen abhaengt. Wirkung =
/// nach dem Klick hat sich etwas geaendert: sichtbarer Text im ganzen Fenster, gespeicherte Einstellungen, ein offenes Fenster oder
/// eine Dateiwahl (Dateiwahl und Fenster schliesst die Probe danach wieder, ohne etwas zu waehlen). Knoepfe, die das Programm
/// verlassen (Beenden, Spielen, Stadt, Arkade), stehen mit Grund als „ausgelassen“ in der Liste. Je Knopf eine Zeile
/// <c>FUNKTION &lt;seite&gt; &lt;nr&gt; wirkt|OHNE_WIRKUNG|ausgelassen &lt;Text&gt; (&lt;was sich aenderte&gt;)</c>, am Ende
/// <c>FUNKTION ENDE &lt;seite&gt; knoepfe=&lt;n&gt; wirkt=&lt;n&gt; ohne=&lt;n&gt; ausgelassen=&lt;n&gt;</c>. Ein Knopf ohne Wirkung ist ein
/// Fund (oder ein Knopf, der nur den schon gewaehlten Zustand zeigt: dann steht er mit Grund in der Matrix).
/// </summary>
internal static class FunktionsProbe
{
    /// <summary>Texte, die das Programm oder die Seite verlassen (nicht in dieser Probe: Home-Probe, Arkade- und Stadt-Proben).</summary>
    private static readonly string[] Verlassen = ["beenden", "spielen", "stadt", "arkade", "zur app", "neu starten", "programm"];

    public static async Task LaufAsync(Node wirt, string id, Palette p, Action<Control> setzen, bool controller = false)
    {
        var baum = wirt.GetTree();
        var anzahl = -1;
        var (wirkt, ohne, aus, nichtErreicht) = (0, 0, 0, 0);
        // EE-W62k Punkt 4: mit --funktionsprobe-controller wird jeder Knopf nur mit Controller-Ereignissen erreicht und ausgeloest
        // (Steuerkreuz ueber die Fokus-Fuehrung von Godot, dann A); die Wege sucht ein erster Bau der Seite (Wege.cs unten)
        var wege = controller ? await WegeSuchenAsync(wirt, id, p, setzen) : null;
        for (var nr = 0; anzahl < 0 || nr < anzahl; nr++)
        {
            if (SeitenProbe.Bauen(id, p, () => GD.Print("FUNKTION beenden_gedrueckt")) is not { } rahmen)
            {
                GD.Print("FUNKTION FEHLER " + id + " Seite fehlt");
                return;
            }
            // Lauf 53222447574 (settings:alle Knopf 3 "Anwendungsentwicklung"): der Wechsel der Fachrichtung baut die Seite neu und gibt den
            // Rahmen frei; rahmen.QueueFree() warf dann ObjectDisposedException, die Probe stand bis zur Zeitgrenze. Darum nach jedem Knopf
            // alles freigeben, was seit dem Bau der Seite unter dem Wirt haengt (auch ein neu gebauter Rahmen), nie einen freigegebenen Knoten
            var vorhanden = wirt.GetChildren().ToHashSet();
            setzen(rahmen);
            wirt.AddChild(rahmen);
            await SeitenProbe.GeladenAsync(wirt, rahmen);
            for (var i = 0; i < 10; i++)
            {
                await Bild(baum);
            }
            var knoepfe = Knoepfe(rahmen is LernRahmen r ? r.Seite : rahmen);
            if (anzahl < 0)
            {
                anzahl = knoepfe.Count;
                GD.Print("FUNKTION START " + id + " knoepfe=" + anzahl);
                if (anzahl == 0)
                {
                    // Lauf 53192957445: eine Seite ohne Knopf ist ein Fund, keine Zeile "FEHLT" fuer Knopf 0
                    GD.Print("FUNKTION " + id + " KEIN_KNOPF (Seite hat nichts zum Klicken)");
                    ohne++;
                    Frei(wirt, vorhanden);
                    break;
                }
            }
            if (nr >= knoepfe.Count)
            {
                GD.Print("FUNKTION " + id + " " + nr + " FEHLT (Seite hat jetzt " + knoepfe.Count + " Knoepfe)");
                ohne++;
                Frei(wirt, vorhanden);
                continue;
            }
            var k = knoepfe[nr];
            var text = Name(k);
            if (Verlassen.Any(v => text.Contains(v, StringComparison.OrdinalIgnoreCase)))
            {
                GD.Print("FUNKTION " + id + " " + nr + " ausgelassen " + text + " (verlaesst die Seite, eigene Probe)");
                aus++;
                Frei(wirt, vorhanden);
                await Bild(baum);
                continue;
            }
            // Lauf 53192957445: Zustand VOR dem Klick lesen; ein Knopf, der die Seite neu baut, ist danach freigegeben
            // (ObjectDisposedException in k.Disabled hielt die Probe an, Seite lief bis zur Zeitgrenze 1500 s)
            var gesperrt = k is BaseButton { Disabled: true };
            var schonGewaehlt = k is BaseButton { ToggleMode: true, ButtonPressed: true } || Vorfahren(k).OfType<PillenReihe>().Any(r => r.IstGewaehlt(k));
            // gewaehlter Reiter/gewaehlte Pille wie die App (SegmentLeiste/PillenReihe haengen an die aktive Haelfte keinen Klick): ein Knopf
            // ohne jede Verbindung an "pressed"/"toggled"/"gui_input" ist bewusst ohne Wirkung; die Zeile nennt das ("ohne_handler")
            var ohneHandler = k is BaseButton && k.GetSignalConnectionList(BaseButton.SignalName.Pressed).Count == 0
                && k.GetSignalConnectionList(BaseButton.SignalName.Toggled).Count == 0 && k.GetSignalConnectionList(Control.SignalName.GuiInput).Count == 0
                && k.GetSignalConnectionList(BaseButton.SignalName.ButtonDown).Count == 0;
            try
            {
            for (var n = k.GetParent(); n is not null; n = n.GetParent())
            {
                if (n is ScrollContainer s)
                {
                    s.EnsureControlVisible(k);
                }
            }
            await Bild(baum);
            await Bild(baum);
            var vorher = wege is null ? Abdruck(baum) : null;   // mit Controller erst nach dem Weg (der Weg selbst aendert nichts)
            if (wege is not null)
            {
                // Weg aus dem ersten Bau nachspielen: Fokus weg, dann nur Steuerkreuz; erreicht er den Knopf nicht, ist das ein Fund
                // ein gesperrter Knopf (Blaettern auf der einzigen Seite) braucht keinen Weg: er wirkt auch mit der Maus nicht (Zeile "gesperrt")
                if (gesperrt && !wege.ContainsKey(nr))
                {
                    GD.Print("FUNKTION " + id + " " + nr + " ohne " + text + " gesperrt (Controller: kein Weg noetig)");
                    ohne++;
                    Aufraeumen(baum);
                    Frei(wirt, vorhanden);
                    await Bild(baum);
                    continue;
                }
                if (!wege.TryGetValue(nr, out var weg) || !await WegGehenAsync(baum, k, weg))
                {
                    GD.Print("FUNKTION " + id + " " + nr + " NICHT_ERREICHT " + text + " (Controller: " + (weg is null ? "kein Weg" : "Weg " + WegText(weg) + " endet bei "
                        + (k.GetViewport().GuiGetFocusOwner() is { } f ? Name(f) : "nichts")) + ")");
                    ohne++;
                    nichtErreicht++;
                    Aufraeumen(baum);
                    Frei(wirt, vorhanden);
                    await Bild(baum);
                    continue;
                }
                vorher = Abdruck(baum);
                // ein Regler wird wie von einem Menschen mit links/rechts verstellt (A tut dort nichts), sonst A
                Knopf(k is Godot.Range rg ? (rg.Value >= rg.MaxValue ? JoyButton.DpadLeft : JoyButton.DpadRight) : k is Seiten.FarbRegler ? JoyButton.DpadRight : JoyButton.A);
            }
            else
            {
            var mitte = TippProbe.Bildpunkte(k).GetCenter();
            Input.ParseInputEvent(new InputEventMouseButton { Position = mitte, GlobalPosition = mitte, ButtonIndex = MouseButton.Left, Pressed = true, ButtonMask = MouseButtonMask.Left });
            await Bild(baum);
            Input.ParseInputEvent(new InputEventMouseButton { Position = mitte, GlobalPosition = mitte, ButtonIndex = MouseButton.Left, Pressed = false });
            }
            for (var i = 0; i < 8; i++)
            {
                await Bild(baum);
            }
            var nachher = Abdruck(baum);
            var was = Unterschied(vorher!, nachher);
            if (was.Length > 0)
            {
                wirkt++;
            }
            else
            {
                ohne++;
            }
            GD.Print("FUNKTION " + id + " " + nr + " " + (was.Length > 0 ? "wirkt " : "OHNE_WIRKUNG ") + text + " (" + (was.Length > 0 ? was : "nichts") + ")"
                + (gesperrt ? " gesperrt" : "") + (schonGewaehlt ? " schon_gewaehlt" : "") + (ohneHandler ? " ohne_handler" : ""));
            }
            catch (Exception ex)
            {
                // nie still: der Fehler steht als eigene Zeile in der Liste und zaehlt als Knopf ohne Wirkung (Fund)
                GD.Print("FUNKTION " + id + " " + nr + " FEHLER " + text + " (" + ex.GetType().Name + ": " + ex.Message.Replace('\n', ' ') + ")");
                ohne++;
            }
            Aufraeumen(baum);
            Frei(wirt, vorhanden);
            await Bild(baum);
            await Bild(baum);
        }
        GD.Print($"FUNKTION ENDE {id} knoepfe={anzahl} wirkt={wirkt} ohne={ohne} ausgelassen={aus}" + (wege is null ? "" : $" nicht_erreicht={nichtErreicht} eingabe=controller"));
    }

    /// <summary>Alles freigeben, was seit dem Bau der Seite unter <paramref name="wirt"/> haengt (der Rahmen oder ein von der App neu gebauter).</summary>
    private static void Frei(Node wirt, HashSet<Node> vorhanden)
    {
        foreach (var n in wirt.GetChildren())
        {
            if (!vorhanden.Contains(n) && GodotObject.IsInstanceValid(n) && !n.IsQueuedForDeletion())
            {
                n.QueueFree();
            }
        }
    }

    private static SignalAwaiter Bild(SceneTree baum) => baum.ToSignal(baum, SceneTree.SignalName.ProcessFrame);

    /// <summary>
    /// Sichtbare Knoepfe des Seiteninhalts in Baum-Reihenfolge (ohne Seitenleiste und Kopfzeile des Rahmens): jeder BaseButton und jede
    /// anklickbare Flaeche ohne Knopf-Klasse (Kacheln der Seiten "Lernen"/"Mehr", Bilder der Formen: Zeiger-Hand und MouseFilter nicht Ignore).
    /// Lauf 53192957445: nur BaseButton fand auf "learn" und "mehr" 0 Knoepfe, obwohl dort Kacheln stehen.
    /// </summary>
    private static List<Control> Knoepfe(Node seite)
    {
        var liste = new List<Control>();
        void Suchen(Node n)
        {
            foreach (var c in n.GetChildren())
            {
                if (c is BaseButton b && b.IsVisibleInTree() && b.MouseFilter != Control.MouseFilterEnum.Ignore)
                {
                    liste.Add(b);
                }
                // Kacheln sind PanelContainer mit MouseFilter Pass (Godot-Vorgabe, GuiInput kommt trotzdem an): jede Flaeche, die Eingaben
                // annimmt (nicht Ignore) und die Zeiger-Hand zeigt (lokal ff543ea: mit "nur Stop" fand "learn" 0 Knoepfe)
                else if (c is Control f and not BaseButton && f.IsVisibleInTree() && f.MouseFilter != Control.MouseFilterEnum.Ignore
                    && f.MouseDefaultCursorShape == Control.CursorShape.PointingHand)
                {
                    liste.Add(f);
                }
                Suchen(c);
            }
        }
        Suchen(seite);
        return liste;
    }

    private static string Name(Control b)
    {
        var t = b is Button k && k.Text.Length > 0 ? k.Text : b.AccessibilityName.Length > 0 ? b.AccessibilityName : b.TooltipText;
        if (t.Length == 0)
        {
            t = string.Join(" ", Nachfahren(b).OfType<Label>().Select(l => l.Text).Where(x => x.Length > 0));
        }
        t = t.Replace('\n', ' ');
        return (t.Length > 60 ? t[..60] : t).Length == 0 ? "[" + b.GetType().Name + "]" : (t.Length > 60 ? t[..60] : t);
    }

    private static IEnumerable<Node> Vorfahren(Node n)
    {
        for (var v = n.GetParent(); v is not null; v = v.GetParent())
        {
            yield return v;
        }
    }

    private static IEnumerable<Node> Nachfahren(Node n)
    {
        foreach (var c in n.GetChildren())
        {
            yield return c;
            foreach (var e in Nachfahren(c))
            {
                yield return e;
            }
        }
    }

    private sealed record Stand(string Texte, string Werte, int Dialoge, int Fenster, int Gedrueckt, string Wahl);

    private static Stand Abdruck(SceneTree baum)
    {
        var sb = new StringBuilder();
        var gedrueckt = 0;
        var fenster = 0;
        // lokal 02.01. (notebook 7-11 "ohne Wirkung"): eine Pille zeigt ihre Wahl nur ueber Farbe und Verlauf (kein Text, kein
        // ButtonPressed); der gewaehlte Wert jeder sichtbaren Pillen-Reihe gehoert darum zum Abdruck
        var wahl = new StringBuilder();
        foreach (var n in Nachfahren(baum.Root))
        {
            switch (n)
            {
                case Window w when w != baum.Root && w.Visible:
                    fenster++;
                    break;
                case BaseButton b when b.IsVisibleInTree() && b.ButtonPressed:
                    gedrueckt++;
                    break;
                case PillenReihe r when r.IsVisibleInTree():
                    wahl.Append(r.Wert).Append('\u0001');
                    break;
            }
            if (n is CanvasItem ci && !ci.IsVisibleInTree())
            {
                continue;
            }
            var t = n switch
            {
                Label l => l.Text,
                RichTextLabel r => r.Text,
                LineEdit e => e.Text,
                TextEdit e => e.Text,
                Button b => b.Text,
                _ => null,
            };
            if (t is { Length: > 0 })
            {
                sb.Append(t).Append('\u0001');
            }
        }
        var werte = Programm.Zustand.Werte.ToJsonString();
        return new Stand(Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(sb.ToString()))), werte, Dialoge.Offen, fenster, gedrueckt, wahl.ToString());
    }

    private static string Unterschied(Stand a, Stand b)
    {
        var teile = new List<string>();
        if (a.Texte != b.Texte)
        {
            teile.Add("Text");
        }
        if (a.Werte != b.Werte)
        {
            teile.Add("Einstellung");
        }
        if (a.Dialoge != b.Dialoge)
        {
            teile.Add("Fenster " + a.Dialoge + "->" + b.Dialoge);
        }
        if (a.Fenster != b.Fenster)
        {
            teile.Add("Dateiwahl/Fenster " + a.Fenster + "->" + b.Fenster);
        }
        if (a.Gedrueckt != b.Gedrueckt)
        {
            teile.Add("Schalter");
        }
        if (a.Wahl != b.Wahl)
        {
            teile.Add("Wahl");
        }
        return string.Join(", ", teile);
    }

    /// <summary>Offene Dateiwahl und Fenster schliessen, ohne etwas zu waehlen (wie Abbrechen).</summary>
    private static void Aufraeumen(SceneTree baum)
    {
        // lokal 02.01. (help 1-13 "ohne Wirkung"): "Rundgang starten" legt eine eigene Ebene an die Wurzel (nicht unter den Rahmen), sie
        // blieb liegen und fing jeden weiteren Klick ab; schliessen wie "Ueberspringen"/Esc der App
        RundgangEbene.Offen?.Ueberspringen();
        foreach (var n in Nachfahren(baum.Root).ToList())
        {
            if (n is Window w && w != baum.Root && w.Visible)
            {
                w.Hide();
                w.QueueFree();
            }
        }
        for (var i = 0; i < 3 && Dialoge.Offen > 0; i++)
        {
            Input.ParseInputEvent(new InputEventKey { Keycode = Key.Escape, PhysicalKeycode = Key.Escape, Pressed = true });
            Input.ParseInputEvent(new InputEventKey { Keycode = Key.Escape, PhysicalKeycode = Key.Escape, Pressed = false });
        }
    }

    // ---------- EE-W62k: Controller-Wege (nur Steuerkreuz und A, Godot-Fokus-Fuehrung) ----------

    private static readonly JoyButton[] Kreuz = [JoyButton.DpadDown, JoyButton.DpadUp, JoyButton.DpadRight, JoyButton.DpadLeft];

    private static void Knopf(JoyButton k)
    {
        Input.ParseInputEvent(new InputEventJoypadButton { ButtonIndex = k, Pressed = true, Device = 0 });
        Input.ParseInputEvent(new InputEventJoypadButton { ButtonIndex = k, Pressed = false, Device = 0 });
    }

    private static string WegText(List<JoyButton> weg) => weg.Count == 0 ? "-" : string.Join("", weg.Select(k => k switch
    {
        JoyButton.DpadDown => "v",
        JoyButton.DpadUp => "^",
        JoyButton.DpadRight => ">",
        _ => "<",
    }));

    /// <summary>
    /// Fokus weg, dann der Weg nur mit dem Steuerkreuz (erster Druck setzt den Fokus aufs erste Feld); steht der Fokus am Ende auf
    /// <paramref name="ziel"/>? Wie ein Mensch, der auf den Rahmen schaut: landet der Fokus anderswo (die Richtungssuche haengt vom
    /// Bildlauf-Stand ab, der in der Breitensuche ein anderer war), geht es von dort auf dem kuerzesten bekannten Weg weiter
    /// (Kanten der letzten Breitensuche). Druecke hoechstens Weg plus so viele wie die Seite Felder hat (Plan, mindestens 40), nach Sicht
    /// Weg plus doppelt so viele (mindestens 80; Lauf 53246676666, Optionen: nach "Maximal" ist die Seite viel laenger als im ersten Bau, der nachgespielte
    /// Weg endete weit unter dem Ziel und der Weg nach Sicht ging Feld fuer Feld richtig hoch, brach aber bei festen 80 Druecken ab;
    /// jede Richtung je Feld hoechstens einmal bleibt die Sperre gegen Kreise). Nur Steuerkreuz, kein GrabFocus: ein Feld ohne Weg
    /// bleibt ein Fund.
    /// </summary>
    private static async Task<bool> WegGehenAsync(SceneTree baum, Control ziel, List<JoyButton> weg)
    {
        var vp = ziel.GetViewport();
        vp.GuiReleaseFocus();
        await Bild(baum);
        var druecke = 0;
        foreach (var k in weg)
        {
            Knopf(k);
            druecke++;
            await Bild(baum);
            await Bild(baum);
        }
        await Bild(baum);
        // Kanten, die hier anders fuehrten als in der Breitensuche, meidet der weitere Weg (sonst im Kreis: "Deine Antwort" runter
        // fuehrte einmal zu "Nächste Karte", einmal zu "Zurück"; von dort geht es rechts weiter)
        var gemieden = new HashSet<(int, JoyButton)>();
        var felder = Fokussierbar(ziel.GetTree().Root).Count(c => c.IsVisibleInTree());
        while (vp.GuiGetFocusOwner() is { } hier && hier != ziel && druecke < Math.Max(40, weg.Count + felder) && Plan(hier, ziel, gemieden) is { Count: > 0 } rest)
        {
            var von = Nummer(hier);
            Knopf(rest[0]);
            druecke++;
            await Bild(baum);
            await Bild(baum);
            await Bild(baum);
            if (Kanten.TryGetValue(von, out var aus) && aus.TryGetValue(rest[0], out var soll)
                && (vp.GuiGetFocusOwner() is not { } jetzt || Nummer(jetzt) != soll))
            {
                gemieden.Add((von, rest[0]));
            }
        }
        // kein bekannter Weg mehr (die Seite sieht nach einem frueheren Knopf anders aus, etwa die Projektliste nach dem Oeffnen):
        // nach Sicht steuern wie ein Mensch, Richtung zum Ziel zuerst; jede Richtung je Feld hoechstens einmal
        var versucht = new HashSet<(Control, JoyButton)>();
        while (vp.GuiGetFocusOwner() is { } hier && hier != ziel && druecke < Math.Max(80, weg.Count + 2 * felder))
        {
            var a = hier.GetGlobalRect();
            var b = ziel.GetGlobalRect();
            var dy = b.GetCenter().Y - a.GetCenter().Y;
            var dx = b.GetCenter().X - a.GetCenter().X;
            var senkrecht = b.Position.Y >= a.End.Y - 1 || b.End.Y <= a.Position.Y + 1;
            var reihe = senkrecht
                ? new[] { dy > 0 ? JoyButton.DpadDown : JoyButton.DpadUp, dx > 0 ? JoyButton.DpadRight : JoyButton.DpadLeft, dx > 0 ? JoyButton.DpadLeft : JoyButton.DpadRight, dy > 0 ? JoyButton.DpadUp : JoyButton.DpadDown }
                : new[] { dx > 0 ? JoyButton.DpadRight : JoyButton.DpadLeft, dy > 0 ? JoyButton.DpadDown : JoyButton.DpadUp, dy > 0 ? JoyButton.DpadUp : JoyButton.DpadDown, dx > 0 ? JoyButton.DpadLeft : JoyButton.DpadRight };
            var richtung = reihe.Cast<JoyButton?>().FirstOrDefault(k => !versucht.Contains((hier, k!.Value)));
            if (richtung is null)
            {
                break;
            }
            versucht.Add((hier, richtung.Value));
            Knopf(richtung.Value);
            druecke++;
            await Bild(baum);
            await Bild(baum);
            await Bild(baum);
        }
        return vp.GuiGetFocusOwner() == ziel;
    }

    /// <summary>
    /// Kanten der letzten Breitensuche: von Feld, Richtung, nach Feld; Felder als Nummer in der Baum-Reihenfolge aller fokussierbaren
    /// Felder (<see cref="Nummer"/>), damit sie auch fuer einen Neubau derselben Seite gelten (die Funktionsprobe baut je Knopf neu).
    /// </summary>
    private static readonly Dictionary<int, Dictionary<JoyButton, int>> Kanten = [];

    private static IEnumerable<Control> Fokussierbar(Node n)
    {
        foreach (var c in n.GetChildren())
        {
            if (c is Control { FocusMode: Control.FocusModeEnum.All } f)
            {
                yield return f;
            }
            foreach (var t in Fokussierbar(c))
            {
                yield return t;
            }
        }
    }

    private static int Nummer(Control c) => Fokussierbar(c.GetTree().Root).ToList().IndexOf(c);

    /// <summary>Kuerzester Weg von <paramref name="vonFeld"/> nach <paramref name="zielFeld"/> ueber die bekannten Kanten, null = keiner.</summary>
    private static List<JoyButton>? Plan(Control vonFeld, Control zielFeld, HashSet<(int, JoyButton)> gemieden)
    {
        var von = Nummer(vonFeld);
        var ziel = Nummer(zielFeld);
        var vor = new Dictionary<int, (int, JoyButton)>();
        var schlange = new Queue<int>([von]);
        var gesehen = new HashSet<int> { von };
        while (schlange.Count > 0)
        {
            var u = schlange.Dequeue();
            if (u == ziel)
            {
                var weg = new List<JoyButton>();
                for (var c = ziel; c != von; c = vor[c].Item1)
                {
                    weg.Insert(0, vor[c].Item2);
                }
                return weg;
            }
            if (!Kanten.TryGetValue(u, out var aus))
            {
                continue;
            }
            foreach (var (k, v) in aus)
            {
                if (!gemieden.Contains((u, k)) && gesehen.Add(v))
                {
                    vor[v] = (u, k);
                    schlange.Enqueue(v);
                }
            }
        }
        return null;
    }

    /// <summary>
    /// Erster Bau der Seite: Breitensuche ueber die Fokus-Fuehrung. Start = Fokus weg, Steuerkreuz unten (setzt den Fokus aufs erste
    /// Feld); von jedem erreichten Feld aus jede Richtung des Steuerkreuzes als echtes Ereignis. Ergebnis je Knopf-Nummer der kuerzeste
    /// Weg (Folge von Steuerkreuz-Druecken ab dem Start). Ein Knopf ohne Weg ist mit Controller nicht erreichbar (Fund).
    /// </summary>
    private static async Task<Dictionary<int, List<JoyButton>>> WegeSuchenAsync(Node wirt, string id, Palette p, Action<Control> setzen)
    {
        var baum = wirt.GetTree();
        var wege = new Dictionary<int, List<JoyButton>>();
        if (SeitenProbe.Bauen(id, p, () => { }) is not { } rahmen)
        {
            return wege;
        }
        var vorhanden = wirt.GetChildren().ToHashSet();
        setzen(rahmen);
        wirt.AddChild(rahmen);
        await SeitenProbe.GeladenAsync(wirt, rahmen);
        for (var i = 0; i < 10; i++)
        {
            await Bild(baum);
        }
        var knoepfe = Knoepfe(rahmen is LernRahmen r ? r.Seite : rahmen);
        var vp = rahmen.GetViewport();
        var weg = await FokusGraphAsync(baum, vp);
        var felder = weg.Count;
        for (var i = 0; i < knoepfe.Count; i++)
        {
            if (weg.TryGetValue(knoepfe[i], out var w))
            {
                wege[i] = w;
            }
        }
        GD.Print("FUNKTION WEGE " + id + " felder=" + felder + " erreicht=" + wege.Count + " von " + knoepfe.Count
            + (vp.GuiGetFocusOwner() is null && felder == 0 ? " (kein Fokus nach Steuerkreuz)" : ""));
        Aufraeumen(baum);
        Frei(wirt, vorhanden);
        await Bild(baum);
        await Bild(baum);
        return wege;
    }

    /// <summary>
    /// Fokus-Graph nur mit Controller-Ereignissen: Fokus weg, Steuerkreuz unten (setzt den Fokus aufs erste Feld), dann Breitensuche:
    /// von jedem erreichten Feld aus jede Richtung des Steuerkreuzes als echtes Ereignis. Ergebnis je erreichtem Feld der kuerzeste Weg
    /// ab dem Start (Folge von Steuerkreuz-Druecken). Auch fuer die Controller-Probe von Startbildschirm und Arkade-Liste.
    /// </summary>
    internal static async Task<Dictionary<Control, List<JoyButton>>> FokusGraphAsync(SceneTree baum, Viewport vp)
    {
        var weg = new Dictionary<Control, List<JoyButton>>();
        Kanten.Clear();
        vp.GuiReleaseFocus();
        await Bild(baum);
        Knopf(JoyButton.DpadDown);
        await Bild(baum);
        await Bild(baum);
        if (vp.GuiGetFocusOwner() is not { } start)
        {
            return weg;
        }
        weg[start] = [JoyButton.DpadDown];
        var schlange = new Queue<Control>([start]);
        while (schlange.Count > 0 && weg.Count < 600)
        {
            var u = schlange.Dequeue();
            foreach (var k in Kreuz)
            {
                if (!GodotObject.IsInstanceValid(u) || !u.IsVisibleInTree())
                {
                    break;
                }
                u.GrabFocus();
                await Bild(baum);
                Knopf(k);
                await Bild(baum);
                await Bild(baum);
                if (vp.GuiGetFocusOwner() is { } ueber && ueber != u)
                {
                    var nu = Nummer(u);
                    (Kanten.TryGetValue(nu, out var aus) ? aus : Kanten[nu] = [])[k] = Nummer(ueber);
                }
                if (vp.GuiGetFocusOwner() is { } v && !weg.ContainsKey(v))
                {
                    weg[v] = [.. weg[u], k];
                    schlange.Enqueue(v);
                }
            }
        }
        return weg;
    }

    internal static string Feldname(Control c) => Name(c);

    internal static void ControllerKnopf(JoyButton k) => Knopf(k);

    internal static Task<bool> WegGehen(SceneTree baum, Control ziel, List<JoyButton> weg) => WegGehenAsync(baum, ziel, weg);
}
