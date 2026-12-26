using Godot;
using Lernplattform.Core.Design;
using Lernplattform.Core.Pruefung;
using Lernplattform.Core.Texte;

namespace Lernplattform.GodotLernen;

/// <summary>
/// EE-W6 F6 (Tablet-Weg wie die App): Kopf ueber dem eingebetteten Pruefungstrainer in AP1, wie
/// <c>PruefungsteilSeite.RahmenKopf</c> der App: Segment-Leiste "AP1 / 20 % | AP2 / 80 %", Pillen "Üben | Prüfen" und die
/// Zurück-Zeile "← Zurück  AP1 · Prüfungsfragen" (Stapel mit Abstand 12, Rand 16/4/16/4). Steht fest ueber dem Bildlauf des
/// Trainers wie in der App (DockPanel oben). Nur Anzeige: die Knoepfe fuehren in der Probe nirgends hin, ausser "← Zurück" (A 1.67.6, EE-W8 A3: zum Startbildschirm).
/// </summary>
internal static class Ap1Kopf
{
    /// <summary>Breite der Segment-Leiste am PC und Tablet (SegmentLeiste.BreiteHoechstens, Seite ab 600 breit).</summary>
    private const int SegmentBreite = 420;

    /// <summary>PruefungsteilSeite.BreitAb der App: ab dieser Breite der Seite steht die Segment-Leiste fest 420 breit links.</summary>
    private const int BreitAb = 600;

    /// <param name="zurueck">A 1.67.6 (EE-W8 A3): "← Zurück" blaettert eine Seite zurueck (in der Probe zum Startbildschirm).</param>
    public static Control Bauen(Palette p, Fachrichtung fr, Action? zurueck = null)
    {
        var flaeche = new PanelContainer();
        flaeche.AddThemeStyleboxOverride("panel", new StyleBoxFlat { BgColor = AppStil.F(p, "bg") });
        var rand = new MarginContainer();
        rand.AddThemeConstantOverride("margin_left", 16);
        rand.AddThemeConstantOverride("margin_top", 4);
        rand.AddThemeConstantOverride("margin_right", 16);
        rand.AddThemeConstantOverride("margin_bottom", 4);
        flaeche.AddChild(rand);
        var kopf = AppStil.Stapel(12);
        rand.AddChild(kopf);
        var ap2 = 0;
        foreach (var r in Fachrichtung.Teil2)
        {
            ap2 += fr.Bereich(r).Gewicht;
        }
        kopf.AddChild(Segment(p, fr.Bereich("ap1").Gewicht, ap2));
        kopf.AddChild(FragenLernen.Pillen(p, [(Pruefungsteile.Ueben, Pruefungsteile.Ueben), (Pruefungsteile.Pruefen, Pruefungsteile.Pruefen)], Pruefungsteile.Ueben));
        kopf.AddChild(ZurueckZeile(p, Beschriftungen.Einsetzen(Pruefungsteile.ZurueckTitel,
            Pruefungsteile.BereichKurz(Pruefungsteile.Teil1), Pruefungsteile.Pruefungsfragen), zurueck));
        return flaeche;
    }

    /// <summary>
    /// SegmentLeiste der App: Flaeche card_alt, Rand 1 border, Ecken 14, Innenabstand 3; zwei gleich breite Haelften (Innenabstand
    /// 4/6, Ecken 11), oben der Titel 13 fett, darunter das Gewicht (App 10,5 mittel; Godot kennt nur ganze Groessen und hier
    /// fett/normal: 11 normal); die gezeigte Haelfte im Verlauf primary (waagerecht wie im App-Bild) mit on_accent, die andere text_dim.
    /// </summary>
    private static Control Segment(Palette p, int ap1, int ap2)
    {
        // wie die App (SegmentLeiste mit breit = Seite ab PruefungsteilSeite.BreitAb 600): breit fest 420 links, schmal ueber die ganze Breite
        var leiste = new PanelContainer();
        void Breite()
        {
            var breit = leiste.GetParentControl() is not { } eltern || eltern.Size.X + 32 >= BreitAb;
            leiste.CustomMinimumSize = new Vector2(breit ? SegmentBreite : 0, 0);
            leiste.SizeFlagsHorizontal = breit ? Control.SizeFlags.ShrinkBegin : Control.SizeFlags.Fill;
        }
        leiste.Ready += () => leiste.GetParentControl()!.Resized += Breite;
        Breite();
        leiste.AddThemeStyleboxOverride("panel", AppStil.Kasten(AppStil.F(p, "card_alt"), AppStil.F(p, "border"), 1, 14, 3, 3));
        var reihe = new HBoxContainer();
        reihe.AddThemeConstantOverride("separation", 0);
        leiste.AddChild(reihe);
        foreach (var (titel, gewicht, aktiv) in new[] { (Pruefungsteile.Teil1Titel, ap1, true), (Pruefungsteile.Teil2Titel, ap2, false) })
        {
            var farbe = AppStil.F(p, aktiv ? "on_accent" : "text_dim");
            var gewichtText = Beschriftungen.Einsetzen(Pruefungsteile.SegmentGewicht, gewicht);
            var haelfte = new PanelContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, AccessibilityName = titel + " " + gewichtText };
            haelfte.AddThemeStyleboxOverride("panel", new StyleBoxEmpty());
            if (aktiv)
            {
                var v = new Verlauf(p.Verlaeufe["primary"], waagerecht: true, ecke: 11);
                haelfte.AddChild(v);
            }
            var stapel = AppStil.Stapel(0);
            var oben = AppStil.Zeile(titel, 13, true, farbe);
            var unten = AppStil.Zeile(gewichtText, AppStil.Winzig, false, farbe);
            oben.HorizontalAlignment = unten.HorizontalAlignment = HorizontalAlignment.Center;
            stapel.AddChild(oben);
            stapel.AddChild(unten);
            // Innenabstand 4/6 nur um den Text: der Verlauf fuellt die ganze Haelfte (die Container setzen jedes Kind auf ihre Flaeche)
            var innen = new MarginContainer();
            innen.AddThemeConstantOverride("margin_left", 4);
            innen.AddThemeConstantOverride("margin_right", 4);
            innen.AddThemeConstantOverride("margin_top", 6);
            innen.AddThemeConstantOverride("margin_bottom", 6);
            innen.AddChild(stapel);
            haelfte.AddChild(innen);
            reihe.AddChild(haelfte);
        }
        return leiste;
    }

    /// <summary>Zurück-Zeile der App: Knopf "← Zurück" (wie "Session abbrechen", Rand rechts 12), daneben der Titel 14 fett text_soft.</summary>
    private static Control ZurueckZeile(Palette p, string titel, Action? zurueck)
    {
        var zeile = new HBoxContainer();
        zeile.AddThemeConstantOverride("separation", 12);
        var knopf = AppStil.Knopf("← " + Pruefungsteile.Zurueck, false, p);
        knopf.AccessibilityName = Pruefungsteile.Zurueck;
        knopf.Pressed += () =>
        {
            GD.Print("LERNPROBE knopf zurueck_oben");
            zurueck?.Invoke();
        };
        knopf.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        zeile.AddChild(knopf);
        // die App nimmt LernText (bricht um, lange Woerter bleiben ganz) im Rest der Zeile
        var text = new LernText(titel, AppStil.Normal, true, AppStil.F(p, "text_soft"));
        text.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        text.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        zeile.AddChild(text);
        return zeile;
    }
}
