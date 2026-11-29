using Avalonia;
using Avalonia.Controls;
using Avalonia.LogicalTree;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Texte;
using Lernplattform.Spiel;
using Lernplattform.Views;

namespace Lernplattform.Messung;

/// <summary>
/// Patch A 1.22.1 (Sammelliste 478, Weisungen P12-470/P12-471, Nico 29.11.2026: beim Spielstart erscheint kurz das alte Menue,
/// „das ist irrefuehrend … es soll wegfallen“). Abnahmesatz: zwischen dem Betreten des Spiels und der Spielstand-Auswahl ist kein
/// Element der Ebene zu sehen, also keiner der alten Knoepfe („Spiel verlassen“ unten, „Einrichten“, „Orte“, „Ich-Sicht“, Handy) und
/// keine Karte „3D startet …“. Geprueft an einer frisch gebauten Spielseite, deren Laden der Test anhaelt (so bleibt die Zeit vor
/// der Auswahl beliebig lang offen); sichtbar heisst: das Element und jedes Elternteil bis zur Seite ist sichtbar. Gegenprobe:
/// mit dem Stand bis A 1.22.0 (<see cref="SpielSeite.LeisteVorAuswahlAltFuerTests"/>) findet dieselbe Pruefung die alten Knoepfe.
/// Dazu: schlaegt das Laden fehl, kommt die Ebene wie bis A 1.22.0 zurueck (ein Weg hinaus: X oder „Spiel verlassen“), und auf der
/// echten Spielseite ist die Ebene genau dann zu sehen, wenn die Tafel nicht zu sehen ist (mit der Tafel und im Spiel).
/// </summary>
public static partial class AutoMessung
{
    private static async Task<int> Startbild478Async(MainView ansicht)
    {
        var funde = 0;
        void Pruefe(string punkt, bool ok, string wert)
        {
            Messwerte.Notiere("Spiel: Startbild 478 " + punkt + ": " + wert);
            if (!ok)
            {
                Messwerte.Notiere("  FEHLER: Spiel Startbild 478 " + punkt + ": " + wert);
                funde++;
            }
        }
        foreach (var alt in new[] { false, true })
        {
            var (sichtbar, xNachFehler) = await VorAuswahlAsync(alt);
            var text = sichtbar.Count == 0 ? "nichts zu sehen" : "zu sehen: " + string.Join(", ", sichtbar);
            if (alt)
            {
                // Gegenprobe: die Pruefung muss den alten Stand erkennen (sonst waere ihr Gruen nichts wert)
                Pruefe("Gegenprobe Stand bis A 1.22.0", sichtbar.Contains(SpielProbeTexte.Einrichten) && sichtbar.Contains(SpielProbeTexte.Orte)
                    && sichtbar.Contains(SpielProbeTexte.IchSichtKnopf) && sichtbar.Contains(StadtTexte.Verlassen), text);
            }
            else
            {
                Pruefe("vor der Spielstand-Auswahl", sichtbar.Count == 0, text);
                Pruefe("Laden fehlgeschlagen", xNachFehler, xNachFehler ? "Ebene wieder da, Weg hinaus zu sehen" : "kein Weg hinaus (X und Spiel verlassen FEHLEN)");
            }
        }
        var seite = await SpielSeiteAsync(ansicht);
        if (seite?.Tafel is not { } tafel)
        {
            Pruefe("echte Spielseite", false, "Spielseite nicht gebaut");
            return funde;
        }
        // Weisung P12-472 (A4): auch nach der Auswahl erscheint vor dem Spielbild nichts von der Ebene. Frische Seite mit Spiel, ohne
        // Tafel und ohne 3D-Entscheidung (die Seite haengt nicht im Fenster, also kommt weder ein Spielbild noch der Ersatz)
        foreach (var alt in new[] { false, true })
        {
            var (vorBild, mitOrtsliste) = await NachAuswahlAsync(seite, alt);
            var text = vorBild.Count == 0 ? "nichts zu sehen" : "zu sehen: " + string.Join(", ", vorBild);
            if (alt)
            {
                Pruefe("Gegenprobe nach der Auswahl (erster Stand A 1.22.1)", vorBild.Count > 0, text);
            }
            else
            {
                Pruefe("nach der Auswahl vor dem Spielbild", vorBild.Count == 0, text);
                Pruefe("ohne 3D mit der Ortsliste", mitOrtsliste, mitOrtsliste ? "Ebene mit Ortsliste da" : "Ebene FEHLT ohne 3D (kein Weg)");
            }
        }
        var vorher = seite.Spiel;
        try
        {
            seite.TafelZeigen();
            await ansicht.BildFertigAsync();
            var mitTafel = (tafel.IsVisible, seite.Ebene.IsVisible);
            Frisch(seite);
            await ansicht.BildFertigAsync();
            var ohneTafel = (tafel.IsVisible, seite.Ebene.IsVisible);
            // ob die Tafel nach TafelZeigen offen ist, haengt vom Spielstand ab (mit laufendem Durchgang geht es gleich in die Stadt)
            Pruefe("Tafel deckt die Ebene", mitTafel.Item1 != mitTafel.Item2 && ohneTafel == (false, true),
                $"mit Tafel: Tafel {mitTafel.Item1}, Ebene {mitTafel.Item2}; im Spiel: Tafel {ohneTafel.Item1}, Ebene {ohneTafel.Item2}");
        }
        finally
        {
            if (vorher is not null)
            {
                seite.SpielSetzen(vorher);
            }
        }
        return funde;
    }

    /// <summary>
    /// Eine frische Spielseite, deren Laden bis zum Ende der Pruefung wartet: die Texte aller sichtbaren Knoepfe und Textzeilen der
    /// Ebene vor der Auswahl; danach schlaegt das Laden fehl (true = dann ist ein Weg hinaus zu sehen, X oder „Spiel verlassen“).
    /// </summary>
    private static async Task<(List<string> Sichtbar, bool XNachFehler)> VorAuswahlAsync(bool alt)
    {
        var tor = new ManualResetEventSlim(false);
        SpielSitzung Laden()
        {
            tor.Wait(TimeSpan.FromSeconds(60));
            throw new InvalidOperationException("Start-Test 478: Laden absichtlich angehalten");
        }
        SpielSeite seite;
        SpielSeite.LeisteVorAuswahlAltFuerTests.Value = alt;
        try
        {
            seite = new SpielSeite(Laden, () => { }, null);
        }
        finally
        {
            SpielSeite.LeisteVorAuswahlAltFuerTests.Value = false;
        }
        await Task.Delay(200);
        var sichtbar = SichtbareTeile(seite);
        tor.Set();
        try
        {
            await seite.Geladen;
        }
        catch (InvalidOperationException)
        {
            // gewollt: das Laden schlaegt fehl
        }
        var x = (seite.XKnopf is { } xKnopf && SichtbarBis(xKnopf, seite)) || SichtbarBis(seite.VerlassenKnopf, seite);
        return (sichtbar, x);
    }

    /// <summary>
    /// Weisung P12-472: frische Seite mit einem frischen Spiel (wie nach „Starten“), ohne Spielbild und ohne Ersatz: die Texte der
    /// sichtbaren Teile der Ebene; danach ohne 3D (Ersatz mit Ortsliste vorgefuehrt): ist die Ebene dann da?
    /// </summary>
    private static async Task<(List<string> VorBild, bool MitOrtsliste)> NachAuswahlAsync(SpielSeite echt, bool alt)
    {
        var a = echt.Spiel!;
        SpielSeite seite;
        SpielSeite.LeisteNachAuswahlAltFuerTests.Value = alt;
        try
        {
            seite = new SpielSeite(() => SpielStart.Neu(a.Stadt, a.Grafik, a.Innenraeume, a.GeschaefteDaten, a.Feste, Festzeit.Heute, Jahreszeiten.Heute), () => { });
        }
        finally
        {
            SpielSeite.LeisteNachAuswahlAltFuerTests.Value = false;
        }
        await Task.WhenAny(seite.Geladen, Task.Delay(TimeSpan.FromSeconds(30)));
        await Task.Delay(200);
        var vorBild = seite.Spiel is null ? ["kein Spiel geladen"] : SichtbareTeile(seite);
        seite.ErsatzVorfuehren(true);
        var mitOrtsliste = seite.Ebene.IsVisible && SichtbarBis(seite.Ebene, seite);
        return (vorBild, mitOrtsliste);
    }

    /// <summary>Texte aller sichtbaren Knoepfe und Textzeilen der Ebene (sichtbar bis zur Seite).</summary>
    private static List<string> SichtbareTeile(SpielSeite seite)
    {
        var sichtbar = new List<string>();
        foreach (var teil in seite.Ebene.GetSelfAndLogicalDescendants().OfType<Control>())
        {
            if (teil is not (Button or TextBlock) || !SichtbarBis(teil, seite))
            {
                continue;
            }
            var name = teil is TextBlock block ? block.Text ?? "" : KnopfText(teil);
            if (name.Length > 0 && !sichtbar.Contains(name))
            {
                sichtbar.Add(name);
            }
        }
        return sichtbar;
    }

    /// <summary>Text eines Knopfs (Inhalt Text oder TextBlock, sonst Name fuer den Screenreader).</summary>
    private static string KnopfText(Control knopf) => knopf switch
    {
        ContentControl { Content: string s } => s,
        ContentControl { Content: TextBlock t } => t.Text ?? "",
        _ => Avalonia.Automation.AutomationProperties.GetName(knopf) ?? "",
    };

    /// <summary>Sichtbar, wenn das Element und jedes logische Elternteil bis <paramref name="bis"/> sichtbar ist.</summary>
    private static bool SichtbarBis(Control teil, Control bis)
    {
        for (ILogical? c = teil; c is not null; c = c.LogicalParent)
        {
            if (c is Visual { IsVisible: false })
            {
                return false;
            }
            if (ReferenceEquals(c, bis))
            {
                return true;
            }
        }
        return false;
    }
}
