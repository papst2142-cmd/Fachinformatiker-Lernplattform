using Godot;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.GodotTeil;
using Dialog = Lernplattform.GodotTeil.TafelModell.Dialog;
using Schrift = Lernplattform.GodotTeil.TafelModell.Schrift;
using Bau = Lernplattform.GodotTeil.TafelModell.Bau;
using E = Lernplattform.GodotTeil.SpielHudEinrichten;

namespace Lernplattform.GodotSpiel;

/// <summary>
/// Weisung GP-73 (Frage 1 = a): beim Einrichten steht unten die volle Tafel wie in der App (<c>SpielSeite</c>: Karte <c>_unten</c>
/// hoechstens 720 Punkte breit, mittig, Innenabstand 14/10/2/2; darin die Rolle mit Zeile und Einrichten-Tafel, hoechstens ein
/// Viertel der Seite hoch, Platz 12 fuer die Bildlaufleiste; darunter die Knoepfe des Orts mittig). Inhalt und Ausfuehren:
/// <see cref="SpielHudEinrichten"/> (nur ueber den Kern); Zurueckverkaufen und Umziehen fragen wie die App ueber <see cref="Dialog"/>.
/// </summary>
public partial class Haupt
{
    private PanelContainer? _hudUnten;
    private ScrollContainer? _hudUntenRolle;
    private VBoxContainer? _hudUntenText;
    private HFlowContainer? _hudUntenKnoepfe;
    private string? _hudUntenSchluessel;

    /// <summary>Legt die Tafel beim Einrichten (sonst aus); liefert ihre Oberkante in Bildpunkten oder null.</summary>
    private float? HudEinrichtenLegen(StadtSpiel spiel, Vector2 bild, bool modus)
    {
        if (modus || HudHandyOffen || _hudWurzel is null)
        {
            if (_hudUnten is not null)
            {
                _hudUnten.Visible = false;
            }
            return null;
        }
        if (_hudUnten is null)
        {
            HudEinrichtenBauen();
        }
        var unten = _hudUnten!;
        unten.Visible = true;
        var rand = HudP(SpielHud.Rand);
        var breite = Math.Min(HudP(720), bild.X - (2 * rand));
        var rahmen = Math.Max(1, (int)HudP(1));
        // Textbreite wie die App: Karte minus Rahmen, Innenabstand 14 + 2 und Rand 12 fuer die Bildlaufleiste
        var textBreite = Math.Max(HudP(40), breite - (2 * rahmen) - HudP(14 + 2 + 12));
        var tafel = E.Tafel(spiel);
        var knoepfe = E.OrtKnoepfe(spiel);
        var zeile = E.Zeile(spiel, Core.Spiel.Gehbedienung.AntippenAn);
        var schluessel = string.Join("|", tafel.Select(t => t.ToString())) + "#" + string.Join("|", knoepfe) + "#" + zeile + "#" + breite;
        if (schluessel != _hudUntenSchluessel)
        {
            _hudUntenSchluessel = schluessel;
            HudEinrichtenFuellen(spiel, zeile, tafel, knoepfe, textBreite);
        }
        // Rolle: so hoch wie der Inhalt, hoechstens ein Viertel der Ebene (ZeileHoehe der App ohne Handlung, mindestens 40; die
        // Ebene der App ist das Bild ohne den Rand ringsum)
        _hudUntenText!.CustomMinimumSize = new Vector2(textBreite, 0);
        var inhaltHoehe = _hudUntenText.GetCombinedMinimumSize().Y;
        var hoechstens = Math.Max(HudP(40), (bild.Y - (2 * rand)) / 4);
        var rolleHoehe = Math.Min(inhaltHoehe, hoechstens);
        _hudUntenRolle!.CustomMinimumSize = new Vector2(textBreite + HudP(12), rolleHoehe);
        unten.Size = Vector2.Zero;
        var g = unten.GetCombinedMinimumSize();
        // wie ZeileKuerzen der App: ragt die Karte oben aus dem Bild oder im Hochformat ueber die Mitte (+ 8), wird die Rolle
        // kuerzer (hoechstens bis 40), die Knoepfe bleiben ganz zu sehen
        var oben = bild.Y - rand - g.Y;
        var ueber = Math.Max(-oben, bild.X < bild.Y ? (bild.Y / 2) + HudP(8) - oben : 0);
        if (ueber > 0.5f && rolleHoehe > HudP(40))
        {
            _hudUntenRolle.CustomMinimumSize = new Vector2(textBreite + HudP(12), Math.Max(HudP(40), MathF.Floor(rolleHoehe - ueber)));
            unten.Size = Vector2.Zero;
            g = unten.GetCombinedMinimumSize();
        }
        unten.Size = new Vector2(breite, g.Y);
        unten.Position = new Vector2((bild.X - breite) / 2, bild.Y - rand - g.Y);
        return unten.Position.Y;
    }

    private void HudEinrichtenBauen()
    {
        _hudUntenText = new VBoxContainer();
        _hudUntenText.AddThemeConstantOverride("separation", (int)HudP(8));
        _hudUntenRolle = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        LeisteStil(_hudUntenRolle);
        _hudUntenRolle.AddChild(_hudUntenText);
        _hudUntenKnoepfe = new HFlowContainer { Alignment = FlowContainer.AlignmentMode.Center };
        _hudUntenKnoepfe.AddThemeConstantOverride("h_separation", 0);
        _hudUntenKnoepfe.AddThemeConstantOverride("v_separation", 0);
        // App: die Knoepfe stehen mit Rand 12 rechts (wie die Rolle) und 6 unten
        var knoepfeRand = new MarginContainer();
        knoepfeRand.AddThemeConstantOverride("margin_right", (int)HudP(12));
        knoepfeRand.AddThemeConstantOverride("margin_bottom", (int)HudP(6));
        knoepfeRand.AddChild(_hudUntenKnoepfe);
        var stapel = new VBoxContainer();
        stapel.AddThemeConstantOverride("separation", (int)HudP(8));
        stapel.AddChild(_hudUntenRolle);
        stapel.AddChild(knoepfeRand);
        _hudUnten = HudKarte(stapel, 14, 10, 16, rechts: 2, unten: 2);
        _hudUnten.MouseFilter = Control.MouseFilterEnum.Stop;
        _hudWurzel!.AddChild(_hudUnten);
    }

    private void HudEinrichtenFuellen(StadtSpiel spiel, string zeile, IReadOnlyList<E.Teil> tafel, IReadOnlyList<E.Knopf> knoepfe, float breite)
    {
        foreach (var c in _hudUntenText!.GetChildren())
        {
            c.QueueFree();
        }
        foreach (var c in _hudUntenKnoepfe!.GetChildren())
        {
            c.QueueFree();
        }
        _hudUntenText.AddChild(HudEinrichtenText(new E.Text(zeile)));
        var stapel = new VBoxContainer();
        stapel.AddThemeConstantOverride("separation", (int)HudP(6));
        foreach (var teil in tafel)
        {
            if (teil.Text is { } text)
            {
                stapel.AddChild(HudEinrichtenText(text));
            }
            else if (teil.Reihe is { } reihe)
            {
                var flow = new HFlowContainer();
                flow.AddThemeConstantOverride("h_separation", 0);
                flow.AddThemeConstantOverride("v_separation", 0);
                foreach (var k in reihe)
                {
                    flow.AddChild(HudEinrichtenKnopf(spiel, k));
                }
                stapel.AddChild(flow);
            }
            else if (teil.Zeilen is { } zeilen)
            {
                // Grid "*,Auto" der App: Zeilen links, Knopf rechts mittig (ab 160 % Schrift der Knopf darunter)
                var links = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
                links.AddThemeConstantOverride("separation", (int)HudP(2));
                foreach (var z in zeilen)
                {
                    links.AddChild(HudEinrichtenText(z));
                }
                if (teil.Rechts is not { } rechts)
                {
                    stapel.AddChild(links);
                    continue;
                }
                var knopf = HudEinrichtenKnopf(spiel, rechts);
                if (Schrift.Gross && rechts.Aufgabe == E.Umziehen)
                {
                    knopf.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin;
                    links.AddChild(knopf);
                    stapel.AddChild(links);
                    continue;
                }
                knopf.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
                if (rechts.Aufgabe == E.Waehlen)
                {
                    // Im Karton: der Name steht wie in der App (VerticalAlignment.Center) mittig zur Zeile (Fund Z2, GP-80)
                    links.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
                }
                var reihe2 = new HBoxContainer();
                reihe2.AddThemeConstantOverride("separation", 0);
                reihe2.AddChild(links);
                reihe2.AddChild(knopf);
                stapel.AddChild(reihe2);
            }
        }
        _hudUntenText.AddChild(stapel);
        foreach (var k in knoepfe)
        {
            _hudUntenKnoepfe.AddChild(HudEinrichtenKnopf(spiel, k));
        }
        _ = breite;
    }

    /// <summary>Text wie <c>Schrift.Text</c> der App (Zeilenumbruch, Gewicht Normal, SemiBold oder Bold).</summary>
    private Label HudEinrichtenText(E.Text t)
    {
        // Roboto liegt nur Regular und Bold bei; SemiBold zeigt die App darum fett (naechste schwerere Schnitt, Avalonia): hier auch
        var l = HudLabel(t.Inhalt, t.Groesse, t.Gewicht is "Bold" or "SemiBold", t.Farbe);
        l.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        // Zeilenabstand wie die App (Zeilenhoehe der Schrift); Godot gibt Labels sonst 3 Bildpunkte je Zeile dazu (Fund Z1, GP-78)
        l.AddThemeConstantOverride("line_spacing", 0);
        l.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        return l;
    }

    private Godot.Control HudEinrichtenKnopf(StadtSpiel spiel, E.Knopf k)
    {
        var c = TafelZeichnen(Bau.Knopf(k.Inhalt, () => HudEinrichtenDruecken(spiel, k), k.Betont ? "primary" : "ghost", frei: k.An))!;
        c.TooltipText = k.Inhalt;
        return c;
    }

    private async void HudEinrichtenDruecken(StadtSpiel spiel, E.Knopf k)
    {
        if (E.Rueckfrage(spiel, k) is { } frage && await Dialog.Zeigen(frage.Titel, frage.Frage, frage.Nein, frage.Ja) != 1)
        {
            return;
        }
        E.Ausfuehren(spiel, k);
        _hudUntenSchluessel = null;
    }
}
