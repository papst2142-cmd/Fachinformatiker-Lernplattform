using Godot;

namespace Lernplattform.GodotLernen;

/// <summary>
/// A 1.68.3 (Weisung EE-W52, Nico 30.12. "Ich konnte sonst egal wo mit dem Finger hoch oder runter wischen"): EINE Stelle fuer das
/// Wischen auf allen Lernseiten, auch fuer Knoten, die spaeter dazukommen.
/// <para>Ursache: Godot rollt einen ScrollContainer per Finger nur, wenn der Zug (InputEventScreenTouch/-Drag) bei ihm ankommt
/// (ScrollContainer.gui_input). Karten (PanelContainer), Knoepfe und eigene Tipp-Flaechen stehen in Godot auf Filter "Stop" und
/// behalten den Zug; nur ueber Text (Label: "Ignore") oder der Scrollleiste rollte die Seite. Seit A 1.67.6 (EE-W8) liess allein das
/// Fragen-Lernen den Finger durch (FragenLernen.FingerDurchlassen); beim Umzug aller Lernseiten nach Godot (A 1.68.0) wurde das nicht
/// zentral uebernommen, und keine Probe wischte.</para>
/// <para>Regel: jedes Control unter einem ScrollContainer einer angemeldeten Wurzel mit Filter "Stop" bekommt "Pass": es sieht den
/// Finger zuerst (Tippen bleibt Tippen) und reicht ihn dann an den Bildlauf weiter. Beginnt der Bildlauf, bricht Godot den Druck
/// auf einen Knopf ab (BaseButton bei NOTIFICATION_SCROLL_BEGIN; Knoepfe, die schon beim Druck ausloesen wie OptionButton, loesen
/// erst beim Loslassen aus); eigene Tipp-Flaechen fragen <see cref="Tippen"/>. Ausnahmen:
/// Eingabefelder (TextEdit, LineEdit: Text waehlen), Regler und Leisten (Range: ziehen) und echte Zeichenflaechen, die
/// <see cref="Halten"/> rufen (dort zieht der Finger Knoten oder Striche wie in der alten App, PreventGestureRecognition).</para>
/// <para>PC: das Mausrad reicht Godot ohnehin weiter (mouse_force_pass_scroll_events), Maus-Klicks bleiben gleich.</para>
/// </summary>
internal static class FingerWischen
{
    private const string MarkeHalten = "finger_halten";
    private const string MarkeRollen = "finger_rollen";
    private static readonly List<Node> Wurzeln = [];
    private static SceneTree? _baum;

    /// <summary>Gegenprobe (Schalter <c>--wischen-alt</c>): Stand bis A 1.68.2, kein Control wird umgestellt.</summary>
    public static bool AusFuerGegenprobe { get; set; }

    /// <summary>Hat seit dem letzten Fingerdruck ein Bildlauf begonnen? Dann ist das Loslassen kein Tippen.</summary>
    public static bool Gewischt { get; private set; }

    /// <summary>Wie oft eine eigene Tipp-Flaeche ueber <see cref="Tippen"/> ausgeloest hat (nur Probe: Wischen loest nichts aus).</summary>
    public static int Getippt { get; private set; }

    /// <summary>Umgestellte Controls (nur Probe).</summary>
    public static int Umgestellt { get; private set; }

    /// <summary>Wurzel anmelden (Lern-Start, Dialog-Schicht, Rundgang): alles darunter, jetzt und spaeter.</summary>
    public static void Anmelden(Node wurzel)
    {
        if (AusFuerGegenprobe || Wurzeln.Contains(wurzel))
        {
            return;
        }
        Wurzeln.Add(wurzel);
        wurzel.TreeExiting += () => Wurzeln.Remove(wurzel);
        var baum = wurzel.GetTree();
        if (baum is not null && _baum != baum)
        {
            _baum = baum;
            baum.NodeAdded += Neu;
        }
        Alle(wurzel);
    }

    /// <summary>Zeichenflaeche: behaelt den Finger (Filter bleibt, wie er gesetzt ist). Vor dem Einhaengen rufen.</summary>
    public static T Halten<T>(T c) where T : Control
    {
        c.SetMeta(MarkeHalten, true);
        return c;
    }

    /// <summary>Fuer jeden Fingerdruck und jede Maustaste (aus <c>LernStart._Input</c>): ein neuer Druck ist wieder ein Tippen.</summary>
    public static void Eingabe(InputEvent e)
    {
        if (e is InputEventScreenTouch { Pressed: true } or InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left })
        {
            Gewischt = false;
        }
        else if (e is InputEventScreenTouch { Pressed: false })
        {
            Losgelassen?.Invoke();
        }
    }

    /// <summary>Nur Probe (<see cref="WischProbe"/>): der Finger hat losgelassen (fuer das Weiterrollen danach, den Schwung).</summary>
    public static event Action? Losgelassen;

    /// <summary>
    /// Fuer eigene Tipp-Flaechen (PanelContainer mit GuiInput): linke Taste losgelassen und kein Bildlauf seit dem Druck. Ersetzt
    /// <c>e is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: false }</c> (Waechter <c>GodotFingerWischenTests</c>).
    /// </summary>
    public static bool Tippen(InputEvent e)
    {
        if (e is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: false } && !Gewischt)
        {
            Getippt++;
            return true;
        }
        return false;
    }

    private static void Neu(Node n)
    {
        if (n is Control c && !AusFuerGegenprobe && Wurzeln.Any(w => GodotObject.IsInstanceValid(w) && w.IsAncestorOf(c)))
        {
            Pruefen(c);
        }
    }

    private static void Alle(Node n)
    {
        if (n is Control c)
        {
            Pruefen(c);
        }
        foreach (var k in n.GetChildren(includeInternal: true))
        {
            Alle(k);
        }
    }

    private static void Pruefen(Control c)
    {
        if (c is ScrollContainer s)
        {
            if (!s.HasMeta(MarkeRollen))
            {
                s.SetMeta(MarkeRollen, true);
                s.ScrollStarted += () => Gewischt = true;
            }
            return;
        }
        if (c.MouseFilter != Control.MouseFilterEnum.Stop || c is TextEdit or LineEdit or Godot.Range || c.HasMeta(MarkeHalten)
            || !InBildlauf(c))
        {
            return;
        }
        c.MouseFilter = Control.MouseFilterEnum.Pass;
        if (c is BaseButton { ActionMode: BaseButton.ActionModeEnum.Press } b)
        {
            // OptionButton und MenuButton oeffnen ihre Liste in Godot schon beim Druck (Popup = eigenes Fenster, das den Zug
            // behaelt): erst beim Loslassen, wie die Auswahlliste der alten App, dann bricht ein Bildlauf den Druck ab
            b.ActionMode = BaseButton.ActionModeEnum.Release;
        }
        Umgestellt++;
    }

    /// <summary>Liegt das Control in einem ScrollContainer (ohne ein Fenster dazwischen, z. B. das Popup einer OptionButton)?</summary>
    internal static bool InBildlauf(Node c)
    {
        for (var n = c.GetParent(); n is not null; n = n.GetParent())
        {
            if (n is Window)
            {
                return false;
            }
            if (n is ScrollContainer)
            {
                return true;
            }
            if (n.HasMeta(MarkeHalten))
            {
                return false;   // Teil einer Zeichenflaeche
            }
        }
        return false;
    }
}
