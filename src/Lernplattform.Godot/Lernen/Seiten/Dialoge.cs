using Godot;
using Lernplattform.Core.Design;

namespace Lernplattform.GodotLernen.Seiten;

/// <summary>
/// U2 (EE-W31): Dialog wie Views/Dialog der App: abgedunkelte Flaeche (schwarz 0x99) ueber dem ganzen Fenster, mittig eine Karte
/// (hoechstens 560 breit, Rand 16), Titel 18 fett, Inhalt, darunter rechts die Knoepfe (der erste betont). Rueckgabe: Nummer des
/// Knopfs (Esc/Zurueck = letzter Knopf). Godot-Container statt eines eigenen Fensters (gleiches Bild wie die App).
/// </summary>
internal static partial class Dialoge
{
    public const string Ok = "OK";

    public static Task<int> Zeigen(Node wirt, Palette p, string titel, string text, IReadOnlyList<string> knoepfe) =>
        Zeigen(wirt, p, titel, AppStil.Text(text, AppStil.Normal, false, AppStil.F(p, "text")), knoepfe);

    /// <summary>Wie viele Dialoge gerade offen sind (Dialog.Offen der App).</summary>
    public static int Offen { get; private set; }

    public static Task<int> Zeigen(Node wirt, Palette p, string titel, Control inhalt, IReadOnlyList<string> knoepfe) =>
        Zeigen(wirt, p, titel, inhalt, knoepfe, null);

    /// <summary>Wie oben; <paramref name="vorbereiten"/> bekommt die Knoepfe vor dem Zeigen (Dialog.Zeigen der App mit Knopf-Rueckruf).</summary>
    public static Task<int> Zeigen(Node wirt, Palette p, string titel, Control inhalt, IReadOnlyList<string> knoepfe,
        Action<IReadOnlyList<Button>>? vorbereiten) => Zeigen(wirt, p, titel, inhalt, knoepfe, vorbereiten, null);

    /// <summary>
    /// Wie oben mit <paramref name="gewaehlt"/> wie Dialog.Zeigen der App: bekommt die Nummer des Knopfs (Escape = der letzte) und
    /// gibt true zurueck, wenn der Dialog offen bleibt (Update: "Jetzt aktualisieren" laedt im Fenster).
    /// </summary>
    public static Task<int> Zeigen(Node wirt, Palette p, string titel, Control inhalt, IReadOnlyList<string> knoepfe,
        Action<IReadOnlyList<Button>>? vorbereiten, Func<int, bool>? gewaehlt)
    {
        var fertig = new TaskCompletionSource<int>();
        var ebene = new DialogEbene(knoepfe.Count - 1, fertig) { Gewaehlt = gewaehlt };
        ebene.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        var dunkel = new ColorRect { Color = new Color(0, 0, 0, 0x99 / 255f), MouseFilter = Control.MouseFilterEnum.Stop };
        dunkel.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        ebene.AddChild(dunkel);
        var mitte = new CenterContainer();
        mitte.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        var stapel = AppStil.Stapel(10);
        var kopf = AppStil.Text(titel, 18, true, AppStil.F(p, "text"));
        stapel.AddChild(kopf);
        inhalt.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        stapel.AddChild(inhalt);
        var reihe = AppStil.Umbruch();
        reihe.Alignment = FlowContainer.AlignmentMode.End;
        var knopfListe = new List<Button>();
        for (var i = 0; i < knoepfe.Count; i++)
        {
            var nr = i;
            var k = LernTeile.Knopf(knoepfe[i], i == 0, p);
            k.Pressed += () => ebene.Schliessen(nr);
            reihe.AddChild(k);
            knopfListe.Add(k);
        }
        var oben = new MarginContainer();
        oben.AddThemeConstantOverride("margin_top", 8);
        oben.AddChild(reihe);
        stapel.AddChild(oben);
        var karte = AppStil.Karte(stapel, p);
        var fenster = wirt.GetViewport().GetVisibleRect().Size;
        karte.CustomMinimumSize = new Vector2(Mathf.Min(560, fenster.X - 32), 0);
        mitte.AddChild(karte);
        ebene.AddChild(mitte);
        var schicht = new CanvasLayer { Layer = 50 };
        schicht.AddChild(ebene);
        wirt.GetTree().Root.AddChild(schicht);
        FingerWischen.Anmelden(schicht);   // EE-W52: auch im Dialog ueberall wischen
        ebene.Schicht = schicht;
        vorbereiten?.Invoke(knopfListe);
        Offen++;
        if (knopfListe.Count > 0)
        {
            knopfListe[0].CallDeferred(Control.MethodName.GrabFocus, true);   // Fokus ohne Ring wie Focus() der App (Ring nur nach Tastatur)
        }
        return fertig.Task;
    }

    private sealed partial class DialogEbene(int abbruch, TaskCompletionSource<int> fertig) : Control
    {
        public CanvasLayer? Schicht { get; set; }

        public Func<int, bool>? Gewaehlt { get; init; }

        public void Schliessen(int nr)
        {
            if (Gewaehlt is { } bleiben && bleiben(nr))
            {
                return;
            }
            if (fertig.TrySetResult(nr))
            {
                Offen--;
            }
            Schicht?.QueueFree();
        }

        public override void _UnhandledInput(InputEvent e)
        {
            if (e.IsActionPressed("ui_cancel"))
            {
                GetViewport().SetInputAsHandled();
                Schliessen(abbruch);
            }
        }
    }
}
