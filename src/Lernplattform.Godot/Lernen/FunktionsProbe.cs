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

    public static async Task LaufAsync(Node wirt, string id, Palette p, Action<Control> setzen)
    {
        var baum = wirt.GetTree();
        var anzahl = -1;
        var (wirkt, ohne, aus) = (0, 0, 0);
        for (var nr = 0; anzahl < 0 || nr < anzahl; nr++)
        {
            if (SeitenProbe.Bauen(id, p, () => GD.Print("FUNKTION beenden_gedrueckt")) is not { } rahmen)
            {
                GD.Print("FUNKTION FEHLER " + id + " Seite fehlt");
                return;
            }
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
            }
            if (nr >= knoepfe.Count)
            {
                GD.Print("FUNKTION " + id + " " + nr + " FEHLT (Seite hat jetzt " + knoepfe.Count + " Knoepfe)");
                ohne++;
                rahmen.QueueFree();
                continue;
            }
            var k = knoepfe[nr];
            var text = Name(k);
            if (Verlassen.Any(v => text.Contains(v, StringComparison.OrdinalIgnoreCase)))
            {
                GD.Print("FUNKTION " + id + " " + nr + " ausgelassen " + text + " (verlaesst die Seite, eigene Probe)");
                aus++;
                rahmen.QueueFree();
                await Bild(baum);
                continue;
            }
            for (var n = k.GetParent(); n is not null; n = n.GetParent())
            {
                if (n is ScrollContainer s)
                {
                    s.EnsureControlVisible(k);
                }
            }
            await Bild(baum);
            await Bild(baum);
            var vorher = Abdruck(baum);
            var mitte = TippProbe.Bildpunkte(k).GetCenter();
            Input.ParseInputEvent(new InputEventMouseButton { Position = mitte, GlobalPosition = mitte, ButtonIndex = MouseButton.Left, Pressed = true, ButtonMask = MouseButtonMask.Left });
            await Bild(baum);
            Input.ParseInputEvent(new InputEventMouseButton { Position = mitte, GlobalPosition = mitte, ButtonIndex = MouseButton.Left, Pressed = false });
            for (var i = 0; i < 8; i++)
            {
                await Bild(baum);
            }
            var nachher = Abdruck(baum);
            var was = Unterschied(vorher, nachher);
            if (was.Length > 0)
            {
                wirkt++;
            }
            else
            {
                ohne++;
            }
            GD.Print("FUNKTION " + id + " " + nr + " " + (was.Length > 0 ? "wirkt " : "OHNE_WIRKUNG ") + text + " (" + (was.Length > 0 ? was : "nichts") + ")"
                + (k.Disabled ? " gesperrt" : ""));
            Aufraeumen(baum);
            rahmen.QueueFree();
            await Bild(baum);
            await Bild(baum);
        }
        GD.Print($"FUNKTION ENDE {id} knoepfe={anzahl} wirkt={wirkt} ohne={ohne} ausgelassen={aus}");
    }

    private static SignalAwaiter Bild(SceneTree baum) => baum.ToSignal(baum, SceneTree.SignalName.ProcessFrame);

    /// <summary>Sichtbare Knoepfe des Seiteninhalts in Baum-Reihenfolge (ohne Seitenleiste und Kopfzeile des Rahmens).</summary>
    private static List<BaseButton> Knoepfe(Node seite)
    {
        var liste = new List<BaseButton>();
        void Suchen(Node n)
        {
            foreach (var c in n.GetChildren())
            {
                if (c is BaseButton b && b.IsVisibleInTree() && b.MouseFilter != Control.MouseFilterEnum.Ignore)
                {
                    liste.Add(b);
                }
                Suchen(c);
            }
        }
        Suchen(seite);
        return liste;
    }

    private static string Name(BaseButton b)
    {
        var t = b is Button k && k.Text.Length > 0 ? k.Text : b.AccessibilityName.Length > 0 ? b.AccessibilityName : b.TooltipText;
        if (t.Length == 0)
        {
            t = string.Join(" ", Nachfahren(b).OfType<Label>().Select(l => l.Text).Where(x => x.Length > 0));
        }
        t = t.Replace('\n', ' ');
        return (t.Length > 60 ? t[..60] : t).Length == 0 ? "[" + b.GetType().Name + "]" : (t.Length > 60 ? t[..60] : t);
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

    private sealed record Stand(string Texte, string Werte, int Dialoge, int Fenster, int Gedrueckt);

    private static Stand Abdruck(SceneTree baum)
    {
        var sb = new StringBuilder();
        var gedrueckt = 0;
        var fenster = 0;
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
        return new Stand(Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(sb.ToString()))), werte, Dialoge.Offen, fenster, gedrueckt);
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
        return string.Join(", ", teile);
    }

    /// <summary>Offene Dateiwahl und Fenster schliessen, ohne etwas zu waehlen (wie Abbrechen).</summary>
    private static void Aufraeumen(SceneTree baum)
    {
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
}
