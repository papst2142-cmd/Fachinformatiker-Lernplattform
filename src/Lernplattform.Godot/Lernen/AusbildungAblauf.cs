using Godot;
using Lernplattform.Core.Design;
using Lernplattform.Core.Hilfe;
using Lernplattform.Core.Texte;
using Lernplattform.GodotLernen.Seiten;
using Lernplattform.Programm;

namespace Lernplattform.GodotLernen;

/// <summary>
/// U1-4 (EE-W34): AusbildungTeil der App im Godot-Teil: einmalige Frage nach der Fachrichtung beim Start (Auswahl, "Speichern" erst
/// nach einer Wahl, "Überspringen"), Warnhinweis Rahmenplan und Vergleich des Merkers, wenn die Fachrichtung von anderswo kam
/// (Abgleich, Sicherung, Uebernahme). Regeln und Texte bleiben im Core (<see cref="AusbildungFrage"/>).
/// </summary>
internal static class AusbildungAblauf
{
    private static bool _frageLaeuft;
    private static bool _vergleichLaeuft;

    /// <summary>A 1.68.3 wie AusbildungTeil.Laeuft der App: laeuft gerade die Frage mit Warnhinweis und Rueckfrage zum Laden?</summary>
    public static bool Laeuft => _frageLaeuft;

    /// <summary>FrageAsync der App.</summary>
    public static async Task FrageAsync(Node wirt, Palette p)
    {
        if (_frageLaeuft)
        {
            return;
        }
        _frageLaeuft = true;
        try
        {
            string? wahl = null;
            Button? speichern = null;
            var auswahl = AppStil.Stapel(4);
            var gruppe = new ButtonGroup { AllowUnpress = false };
            foreach (var (wert, text) in PruefungTexte.Fachrichtungen)
            {
                var knopf = OptionenTeile.Auswahl(p, text, gruppe, false);
                knopf.Toggled += an =>
                {
                    if (an)
                    {
                        wahl = wert;
                        speichern?.Disabled = false;
                    }
                };
                auswahl.AddChild(knopf);
            }
            var inhalt = AppStil.Stapel(10);
            inhalt.AddChild(new LernText(HilfeTexte.AusbildungFrage, AppStil.Normal, false, AppStil.F(p, "text")));
            inhalt.AddChild(auswahl);
            var antwort = await Dialoge.Zeigen(wirt, p, RundgangTexte.AusbildungTitel, inhalt,
                [RundgangTexte.AusbildungSpeichern, RundgangTexte.AusbildungUeberspringen], knoepfe =>
                {
                    speichern = knoepfe[0];
                    speichern.Disabled = true;
                });
            var (gespeichert, fehler, merker) = AusbildungFrage.FrageAntwort(Zustand.Schreiber, antwort, wahl, DateOnly.FromDateTime(DateTime.Now));
            Zustand.Aendere(merker);
            if (fehler)
            {
                await Dialoge.Zeigen(wirt, p, Optionen.SpeichernFehlgeschlagenTitel, Optionen.SpeichernFehlgeschlagen, [Dialoge.Ok]);
                return;
            }
            if (gespeichert is null)
            {
                return;
            }
            AbgleichDienst.NachDemLernen();
            await WarnungAsync(wirt, p, gespeichert);
            // Welle A 1.30.0: fehlen der gewaehlten Fachrichtung die Inhalte, gleich die Rueckfrage zum Laden
            await FachrichtungsPaketDienst.NachWahlAsync(gespeichert);
        }
        finally
        {
            _frageLaeuft = false;
        }
    }

    /// <summary>Warnhinweis Rahmenplan (nur wenn noetig): "Ja" schaltet genau den einen Abschnitt ein.</summary>
    public static async Task WarnungAsync(Node wirt, Palette p, string fachrichtung)
    {
        if (!AusbildungFrage.WarnungNoetig(fachrichtung, Zustand.Werte))
        {
            return;
        }
        var antwort = await Dialoge.Zeigen(wirt, p, RundgangTexte.WarnungTitel,
            new LernText(AusbildungFrage.WarnungText(fachrichtung), AppStil.Normal, false, AppStil.F(p, "text")), [RundgangTexte.Ja, RundgangTexte.Nein]);
        if (AusbildungFrage.WarnungAntwort(antwort, fachrichtung) is { } aenderung && !Zustand.Aendere(aenderung))
        {
            await Dialoge.Zeigen(wirt, p, Optionen.SpeichernFehlgeschlagenTitel, Optionen.SpeichernFehlgeschlagen, [Dialoge.Ok]);
        }
    }

    /// <summary>
    /// VergleichenAsync der App: weicht der Merker von der gespeicherten Fachrichtung ab, wird er gesetzt und einmal der Warnhinweis
    /// gezeigt, wenn noetig; laesst sich der Merker nicht speichern, kommt kein Hinweis (er kaeme sonst immer wieder).
    /// </summary>
    public static async Task VergleichenAsync(Node wirt, Palette p)
    {
        if (_vergleichLaeuft || Zustand.Einstellungen.NurAnzeige)
        {
            return;
        }
        _vergleichLaeuft = true;
        try
        {
            var gespeichert = await Task.Run(() => Core.Pruefung.Ausbildung.Gespeichert(Zustand.Schreiber));
            if (gespeichert is null || !AusbildungFrage.VonAnderswo(gespeichert, Zustand.Werte)
                || !Zustand.Aendere(w => AusbildungFrage.Merken(w, gespeichert)))
            {
                return;
            }
            await WarnungAsync(wirt, p, gespeichert);
        }
        finally
        {
            _vergleichLaeuft = false;
        }
    }
}
