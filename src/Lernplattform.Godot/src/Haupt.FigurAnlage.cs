using Godot;
using Lernplattform.GodotTeil;
using M = Lernplattform.GodotTeil.TafelModell;

namespace Lernplattform.GodotSpiel;

/// <summary>
/// Phase 2 Teil P2-C (Weisung GP-59 Antwort 1b): Figur anlegen im Godot-Teil, Ablauf wie das alte Spiel. Ohne Figur oeffnet der
/// Kern nur zum Ansehen (<see cref="SpielAnbindung.GrundOhneFigur"/>); die Tafel zeigt dann Platzwahl bzw. „Figur anlegen“ (Name,
/// Aussehen, Schwierigkeitsgrad, „Los geht's“). Gespeichert wird ueber den Spielablauf des Kerns (Profil), danach oeffnet der
/// Godot-Teil den Kern neu und die Figur (Kapsel bis Beta) steht in der Stadt. Fenster mit Knoepfen (Dialog) zeichnet diese Datei.
/// </summary>
public partial class Haupt
{
    private void FigurAnlageGeoeffnet(SpielAnbindung kern) =>
        GD.Print("TAFEL offen=" + (_spielTafel?.Offen ?? false) + " krumen=" + _spielTafel?.KrumenText + " figur=" + (kern.NurAnsehen != SpielAnbindung.GrundOhneFigur));

    private CanvasLayer? _dialogEbene;

    /// <summary>Dialog.Zeigen der App: Titel, Text oder Bausteine, Knoepfe nebeneinander; Ergebnis = Nummer des Knopfs.</summary>
    private Task<int> DialogZeigen(string titel, object inhalt, IReadOnlyList<string> knoepfe)
    {
        var fertig = new TaskCompletionSource<int>();
        _dialogEbene?.QueueFree();
        _dialogEbene = new CanvasLayer { Layer = 8 };
        AddChild(_dialogEbene);
        var dunkel = new ColorRect { Color = new Color(0, 0, 0, 0.55f), MouseFilter = Godot.Control.MouseFilterEnum.Stop };
        dunkel.SetAnchorsPreset(Godot.Control.LayoutPreset.FullRect);
        _dialogEbene.AddChild(dunkel);
        var mitte = new CenterContainer();
        mitte.SetAnchorsPreset(Godot.Control.LayoutPreset.FullRect);
        _dialogEbene.AddChild(mitte);
        var teile = new List<M.Control?>();
        if (titel.Length > 0)
        {
            teile.Add(M.Bau.T(titel, 18, "text", true));
        }
        teile.Add(inhalt as M.Control ?? M.Bau.T(inhalt.ToString() ?? "", 14, "text_soft"));
        var ebene = _dialogEbene;
        var reihe = M.Bau.Reihe(knoepfe.Select((k, i) => (M.Control?)M.Bau.Knopf(k, () =>
        {
            ebene.QueueFree();
            if (ReferenceEquals(_dialogEbene, ebene))
            {
                _dialogEbene = null;
            }
            fertig.TrySetResult(i);
        }, i == 0 ? "primary" : "ghost", 46)));
        // wie Dialog.Zeigen der App (Fund P2-C2): Knoepfe rechtsbuendig mit Abstand oben, der ERSTE Knopf betont (Schrift.Knopf)
        reihe.HorizontalAlignment = M.HorizontalAlignment.Right;
        reihe.Margin = new M.Thickness(0, 8, 0, 0);
        teile.Add(reihe);
        var koerper = M.Bau.Stapel(10, teile);
        // wie Dialog.Zeigen der App (FW6): rechts Platz fuer die Bildlaufleiste (RandFuerLeiste 12), Fund P2-C2
        koerper.Margin = new M.Thickness(0, 0, 12, 0);
        var kasten = M.Bau.Flaeche(koerper, "card", "border", ecken: 16, innen: new M.Thickness(16));
        var c = TafelZeichnen(kasten)!;
        // wie Dialog.Zeigen der App (karte.MaxWidth = 560, Schrift.Karte Innenabstand 16, Abstand 10; Funde D1/D2 GP-78)
        var breite = Math.Min(GetViewport().GetVisibleRect().Size.X - Px(32), Px(560));
        c.CustomMinimumSize = new Vector2(breite, 0);
        mitte.AddChild(c);
        // wie Dialog.Zeigen der App (Phase 11 W2): der Bildschirmleser liest Titel und Text (Umstieg Godot GU-02, L5)
        HudVorlesen(Vorlesen.Dialogtext(titel, inhalt));
        return fertig.Task;
    }
}
