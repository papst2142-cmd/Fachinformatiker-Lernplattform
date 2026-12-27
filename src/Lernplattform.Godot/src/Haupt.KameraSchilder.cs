using Godot;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel;

/// <summary>
/// Phase 2, Teil P2-B (Weisung GP-64 Punkt 2): Namensschilder ueber den Haeusern wie im bisherigen Spiel (<c>SpielSeite.SchildAnlegen</c>:
/// Knopf mit Kartenfarbe, Rand border_hi 1, Ecken 10, Innenabstand 10/4, Text „Klein“ halbfett in der Textfarbe). Lage nach
/// <see cref="KameraSchilder.Lage"/> je Bild nach der Kamera; nur bei einer Aenderung gesetzt. Eigene Ebene unter dem HUD (Ebene 2):
/// Sticks, Kopfzeile und Knoepfe liegen darueber wie in der App. Drinnen, bei offener Tafel oder offenem Handy keine Schilder.
/// </summary>
public partial class Haupt
{
    private CanvasLayer? _schildEbene;
    private readonly List<(KameraSchilder.Schild Schild, Button Knopf)> _schilder = [];

    // A 1.67.10 (GU-45bs H1, Fund an den Abnahmebildern): die Schilder gehoeren zu einer Szene. Nach der Zugfahrt (oder wenn die
    // Szene neu geladen wird) standen sonst die Schilder der alten Stadt im Bild („Amt“ im Arkadeviertel, Knopf mit Weg in die
    // alte Stadt), die Orte der neuen Stadt hatten keins. Neue Szene = Schilder neu anlegen.
    private Lernplattform.Core.Spiel.Probe.StadtSzene? _schildSzene;

    private void SchilderAnlegen(KameraFuehrung f)
    {
        _schildEbene = new CanvasLayer { Layer = 1, Name = "Schilder" };
        AddChild(_schildEbene);
        foreach (var s in KameraSchilder.Liste(f.Spiel))
        {
            var l = new Label { Text = s.Name, MouseFilter = Control.MouseFilterEnum.Ignore };
            SchriftSetzen(l, 12, "text", true);
            var box = new StyleBoxFlat
            {
                BgColor = TafelFarbe("card"),
                BorderColor = TafelFarbe("border_hi"),
                ContentMarginLeft = Px(10),
                ContentMarginRight = Px(10),
                ContentMarginTop = Px(4),
                ContentMarginBottom = Px(4),
                AntiAliasing = true,
            };
            box.SetBorderWidthAll((int)Math.Max(1, MathF.Round(Px(1))));
            box.SetCornerRadiusAll((int)MathF.Round(Px(10)));
            var knopf = new Button { Visible = false, TooltipText = s.Name, MouseDefaultCursorShape = Control.CursorShape.PointingHand, FocusMode = Control.FocusModeEnum.None };
            foreach (var art in (ReadOnlySpan<string>)["normal", "hover", "pressed", "focus"])
            {
                knopf.AddThemeStyleboxOverride(art, box);
            }
            knopf.AddChild(l);
            var gehe = s.Gehe;
            knopf.Pressed += gehe;
            _schildEbene.AddChild(knopf);
            _schilder.Add((s, knopf));
        }
    }

    /// <summary>Je Bild nach der Kamera: Schilder an die Haeuser setzen (Punkte wie die Tafel, <see cref="TafelMassstab"/>).</summary>
    partial void SchilderNachKamera(KameraFuehrung f)
    {
        if (_schildEbene is not null && !ReferenceEquals(_schildSzene, f.Spiel.Szene))
        {
            _schildEbene.QueueFree();
            _schildEbene = null;
            _schilder.Clear();
        }
        if (_schildEbene is null)
        {
            _schildSzene = f.Spiel.Szene;
            SchilderAnlegen(f);
        }
        // A 1.58.1 (P12-814 Punkt 1 (4)): mit dem Messschalter „Bedienelemente aus“ auch die Schilder aus
        var aus = TafelOffen || HudHandyOffen || HudMessAus;
        _schildEbene!.Visible = !aus;
        if (aus)
        {
            return;
        }
        var m = TafelMassstab;
        var bild = GetViewport().GetVisibleRect().Size;
        var (breite, hoehe) = (bild.X / m, bild.Y / m);
        var frei = (f.Frei.Oben * _punktFaktor / m, f.Frei.Unten * _punktFaktor / m);
        var kamera = f.Aktuell;
        foreach (var (s, knopf) in _schilder)
        {
            var groesse = knopf.GetChild<Label>(0).GetCombinedMinimumSize() + new Vector2(Px(20), Px(8));
            if (KameraSchilder.Lage(f.Spiel, kamera, s, breite, hoehe, groesse.X / m, groesse.Y / m, frei, m) is not { Sichtbar: true } lage)
            {
                if (knopf.Visible)
                {
                    knopf.Visible = false;
                }
                continue;
            }
            var pos = new Vector2((float)(lage.Links * m), (float)(lage.Oben * m));
            if (!knopf.Visible)
            {
                knopf.Visible = true;
            }
            if (knopf.Position != pos)
            {
                knopf.Position = pos;
            }
            if (knopf.Size != groesse)
            {
                knopf.Size = groesse;
                knopf.GetChild<Label>(0).Position = new Vector2(Px(10), Px(4));
            }
        }
    }
}
