using Godot;
using Lernplattform.Core.Pakete;
using Lernplattform.Core.Texte;
using Lernplattform.Programm;

namespace Lernplattform.GodotLernen.Seiten;

/// <summary>
/// A 1.68.3 (Weisung EE-W50 Punkt 1): die Hinweiskarten oben auf der Startseite wie <c>Views/DashboardSeite.FachrichtungsKarte</c>
/// der App (seit A 1.68.0 fehlten sie, der Vermerk im Kopf der Seite verschob sie auf den Teil Pakete): noch keine Fachrichtung gewaehlt = Karte mit "Fachrichtung
/// wählen" (oeffnet dieselbe Frage wie beim ersten Start, danach zeigt die Seite die gewaehlte Fachrichtung); fehlen der Sicht alle
/// Inhalte = Karte mit "Laden"; neuer Stand des Fachrichtungs-Pakets = Karte mit "Laden" und "Später". Regeln und Texte bleiben im
/// Core bzw. im gemeinsamen <see cref="FachrichtungsPaketDienst"/>; nichts laedt von allein.
/// </summary>
internal sealed partial class DashboardSeite
{
    /// <summary>Namen der Karten wie die App (Proben und Waechter suchen sie so).</summary>
    public const string KarteOffen = "FachrichtungOffen", KarteFehlt = "FachrichtungFehlt", KarteHinweis = "FachrichtungsHinweis";

    private void FachrichtungsKarte()
    {
        // Welle A 1.5.0 der App: fehlen der Sicht alle Inhalte, nur EINE Karte; der Hinweis auf einen neuen Stand kommt nicht dazu
        if (Zustand.Aktuell.Fehlt(Zustand.Sicht))
        {
            if (Zustand.FachrichtungOffen)
            {
                OffenKarte();
            }
            // vor der Wahl und solange die Frage mit ihren Rueckfragen laeuft keine Karte "fehlt" (Weisung P12-489 der App)
            else if (Zustand.FehltKarteErlaubt(AusbildungAblauf.Laeuft))
            {
                FehltKarte();
            }
            return;
        }
        if (FachrichtungsPaketDienst.Hinweis() is { } neu)
        {
            HinweisKarte(neu.Fachrichtung, neu.Angebot);
        }
    }

    /// <summary>Karte der App: Text Normal halbfett (Godot: fett wie <c>Schrift.Text</c> SemiBold) in <paramref name="farbe"/>,
    /// Abstand 6, darunter die Knoepfe in einer umbrechenden Zeile (Schrift.Knopf: nicht betont, Rand rechts 8 und unten 8).</summary>
    private PanelContainer HinweisRahmen(string name, string text, string farbe, params Button[] knoepfe)
    {
        var stapel = AppStil.Stapel(6);
        stapel.AddChild(AppStil.Text(text, AppStil.Normal, true, AppStil.F(_p, farbe)));
        var reihe = AppStil.Umbruch(0, 0);
        for (var i = 0; i < knoepfe.Length; i++)
        {
            // wie die App: der erste von zwei Knoepfen hat Rand rechts 6 und unten 0 (laden.Margin), sonst 8/8
            var zwei = knoepfe.Length > 1 && i == 0;
            var rand = new MarginContainer();
            rand.AddThemeConstantOverride("margin_right", zwei ? 6 : 8);
            rand.AddThemeConstantOverride("margin_bottom", zwei ? 0 : 8);
            knoepfe[i].AccessibilityName = knoepfe[i].Text + ": " + text;
            rand.AddChild(knoepfe[i]);
            reihe.AddChild(rand);
        }
        stapel.AddChild(reihe);
        var karte = AppStil.Karte(stapel, _p);
        karte.Name = name;
        return karte;
    }

    /// <summary>"Überspringen" = noch keine Fachrichtung gewaehlt: Karte mit "Fachrichtung wählen" (Sammelliste 484 der App).</summary>
    private void OffenKarte()
    {
        var waehlen = LernTeile.Knopf(PaketTexte.FrWaehlen, false, _p);
        var karte = HinweisRahmen(KarteOffen, PaketTexte.FrOffen, "accent", waehlen);
        waehlen.Pressed += async () =>
        {
            GD.Print("LERNPROBE knopf fachrichtung_waehlen");
            waehlen.Disabled = true;
            try
            {
                await AusbildungAblauf.FrageAsync(this, _p);
                _nachWahl?.Invoke();
            }
            finally
            {
                if (IsInstanceValid(waehlen))
                {
                    waehlen.Disabled = false;
                }
            }
        };
        _liste.AddChild(karte);
    }

    /// <summary>Der Sicht fehlen alle Inhalte (FIAE, FIDP, FIDV nur als Paket): Karte mit "Laden", sie bleibt, bis das Paket da ist.</summary>
    private void FehltKarte()
    {
        var fr = Zustand.Sicht;
        var text = PaketTexte.Format(PaketTexte.FrFehltSicht, PaketTexte.Fr(fr));
        var laden = LernTeile.Knopf(PaketTexte.Laden, false, _p);
        var karte = HinweisRahmen(KarteFehlt, text, "orange", laden);
        laden.Pressed += async () =>
        {
            laden.Disabled = true;
            var grund = await FachrichtungsPaketDienst.LadenAsync(fr);
            if (!IsInstanceValid(karte))
            {
                return;
            }
            if (grund is null)
            {
                karte.QueueFree();
                return;
            }
            laden.Disabled = false;
            if (grund != PaketTexte.Abgebrochen)
            {
                await Dialoge.Zeigen(this, _p, PaketTexte.Format(PaketTexte.FrName, PaketTexte.Fr(fr)), grund, [Dialoge.Ok]);
            }
        };
        _liste.AddChild(karte);
    }

    /// <summary>Neuer Stand des Fachrichtungs-Pakets der Sicht (nur nach einer Suche): "Laden" und "Später"; als gezeigt gilt der
    /// Hinweis erst, wenn die Karte gezeichnet wurde (eine verworfene Seite verbraucht ihn nicht, wie SeitenSicht der App).</summary>
    private void HinweisKarte(string fachrichtung, PaketAngebot angebot)
    {
        var text = FachrichtungsPaketDienst.HinweisText(fachrichtung, angebot);
        var laden = LernTeile.Knopf(PaketTexte.Laden, false, _p);
        var spaeter = LernTeile.Knopf(PaketTexte.Spaeter, false, _p);
        var karte = HinweisRahmen(KarteHinweis, text, "accent", laden, spaeter);
        var gezeigt = false;
        karte.Draw += () =>
        {
            if (!gezeigt)
            {
                gezeigt = true;
                FachrichtungsPaketDienst.HinweisGezeigt(fachrichtung, angebot.Stand);
            }
        };
        spaeter.Pressed += () => karte.QueueFree();
        laden.Pressed += async () =>
        {
            laden.Disabled = spaeter.Disabled = true;
            var grund = await FachrichtungsPaketDienst.LadenAsync(fachrichtung);
            if (!IsInstanceValid(karte))
            {
                return;
            }
            if (grund is null)
            {
                karte.QueueFree();
                return;
            }
            laden.Disabled = spaeter.Disabled = false;
            await Dialoge.Zeigen(this, _p, PaketTexte.Format(PaketTexte.FrName, PaketTexte.Fr(fachrichtung)), grund, [Dialoge.Ok]);
        };
        _liste.AddChild(karte);
    }
}
