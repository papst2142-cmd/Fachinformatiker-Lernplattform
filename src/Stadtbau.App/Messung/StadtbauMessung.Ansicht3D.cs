using Avalonia.Controls;
using Avalonia.Interactivity;
using Lernplattform.Core.Daten;
using Lernplattform.Messung;
using Stadtbau.Core;
using Stadtbau.Oberflaeche;

namespace Stadtbau.Messung;

/// <summary>
/// S 0.84.0: die Knoepfe fuer 3D („3D-Ansicht“ und „Gebäude entwerfen“ in der Kopfleiste, „In 3D bauen“ im Grundriss, „Räume des
/// Spiels“ in 3D) starten das 3D-Fenster (Godot) mit dem offenen Projekt und dem richtigen Ziel, vorher ist gespeichert, danach ist
/// das Projekt neu geladen und man steht wieder am selben Ort. Der Start-Test ersetzt nur den Starter; das Fenster selbst pruefen die
/// Proben im Export (godot_spiel.yml). Gegenprobe: ohne Starter meldet das Werkzeug, dass das Fenster fehlt, und startet nichts.
/// </summary>
public static partial class StadtbauMessung
{
    private static async Task Ansicht3DAsync(Hauptansicht a, Window? f)
    {
        // Stadt 1: nur dort gibt es Innenraeume der Stadt und die Räume des Spiels
        a.NeuAnlegen("Starttest 3D-Fenster", null);
        await a.AussenGeprueft;
        a.ReiterZeigen(innen: false);
        await GroesseAsync(a, f, Groessen[0].B, Groessen[0].H);
        var echt = GodotAnsicht.Starter;
        var starts = 0;
        var eingriff = (Action<string>?)null;
        GodotAnsicht.Starter = async argumente =>
        {
            starts++;
            await Task.Yield();
            if (argumente.ToList().IndexOf("--projekt") is var i and >= 0)
            {
                eingriff?.Invoke(argumente[i + 1]);
            }
            return 0;
        };
        try
        {
            // Aenderung im Fenster: danach steht sie im Werkzeug
            var vorher = Aussen.Landschaft(a.Projekt!.AussenStand).Count;
            eingriff = datei =>
            {
                var p = Projekt.Oeffnen(datei, a.Daten!, a.Ablage);
                p.AussenAendern("Starttest im Fenster", aa => Aussen.Landschaft(aa).Add(new PyObjekt
                {
                    { "typ", "strasse" },
                    { "punkte", new List<object?> { new List<object?> { 2.0, 3.0 }, new List<object?> { 30.0, 3.0 } } },
                    { "gehweg", 0.35 },
                }));
                p.Speichern(vonHand: true);
            };
            await StartenAsync("3D-Ansicht", KopfKnopf(a, Texte.Ansicht3D), null);
            eingriff = null;
            await a.AussenGeprueft;
            if (Aussen.Landschaft(a.Projekt!.AussenStand).Count != vorher + 1)
            {
                Fund("3D-Fenster: eine Aenderung im Fenster steht danach nicht im Werkzeug");
            }
            await StartenAsync("Gebaeude entwerfen", KopfKnopf(a, Texte.GebaeudeEntwerfen), GodotAnsicht.ZielEntwurf);
            a.OrtOeffnen("elektromarkt");
            await a.Geprueft;
            await BildAsync(a);
            await StartenAsync("In 3D bauen", a.Innen3DKnopf, GodotAnsicht.ZielInnen("elektromarkt"));
            if (a.OffenerOrt != "elektromarkt" || !a.ZeigtGrundriss)
            {
                Fund("3D-Fenster: nach „" + Texte.Innen3DKnopf + "“ steht man nicht wieder im Grundriss (" + a.OffenerOrt + ")");
            }
            const string Farm = "spiel:serverfarm";
            a.SpielRaeumeZeigen(Farm);
            await BildAsync(a);
            await StartenAsync("Raum des Spiels", a.SpielRaum3DKnopf, GodotAnsicht.ZielInnen(Farm));
            if (a.SpielRaumOffen != Farm)
            {
                Fund("3D-Fenster: nach „" + Texte.SpielRaum3DKnopf + "“ steht man nicht wieder im Raum (" + a.SpielRaumOffen + ")");
            }
            // Gegenprobe: ohne 3D-Fenster im Paket eine klare Meldung, kein Start
            GodotAnsicht.Starter = null;
            starts = 0;
            await a.GodotAnsichtAsync();
            if (starts != 0 || a.StatusText != Texte.Ansicht3DFehlt)
            {
                Fund("3D-Fenster Gegenprobe: ohne Fenster im Paket keine klare Meldung (\"" + a.StatusText + "\")");
            }
        }
        finally
        {
            GodotAnsicht.Starter = echt;
        }
        a.ReiterZeigen(innen: false);
        await BildAsync(a);

        async Task StartenAsync(string name, Button? knopf, string? ziel)
        {
            if (knopf is not { IsEffectivelyVisible: true, IsEffectivelyEnabled: true })
            {
                Fund("3D-Fenster: Knopf fuer " + name + " fehlt oder ist gesperrt");
                return;
            }
            var vor = starts;
            var datei = a.Projekt!.Datei;
            knopf.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            if (!await BisAsync(a, () => starts == vor + 1 && a.StatusText == Texte.AnsichtGodotFertig))
            {
                Fund("3D-Fenster: " + name + " startet nicht genau einmal (" + (starts - vor) + " Starts, \"" + a.StatusText + "\")");
                return;
            }
            var arg = (a.GodotArgumenteFuerTests ?? []).ToList();
            string? Wert(string s) => arg.IndexOf(s) is var i and >= 0 && i + 1 < arg.Count ? arg[i + 1] : null;
            if (Wert("--projekt") != datei || Wert(GodotAnsicht.ZielSchalter) != ziel || Wert("--daten") != a.Ablage.Wurzel)
            {
                Fund("3D-Fenster: " + name + " startet mit falschen Angaben: " + string.Join(" ", arg));
            }
            Messwerte.Notiere("3D-Fenster " + name + ": Ziel " + (ziel ?? "Stadt"));
        }
    }
}
