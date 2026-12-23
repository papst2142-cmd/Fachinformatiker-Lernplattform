using Lernplattform.Core.Daten;
using Stadtbau.Core;
using Stadtbau.Oberflaeche;

namespace Stadtbau.Messung;

/// <summary>
/// 3D im selben Fenster: „3D“ zeigt Stadt, Innenraum und „Räume des Spiels“ auf demselben Projekt, eine Aenderung steht sofort in beiden,
/// „Karte“ und „Grundriss“ kommen an denselben Ort zurueck, „Entwerfen“ ist ein eigener Bereich. Was das Bild zeigt, pruefen die Proben
/// im Export (godot_spiel.yml). Gegenprobe: ohne 3D-Ansicht meldet das Werkzeug, dass sie fehlt.
/// </summary>
public static partial class StadtbauMessung
{
    private static async Task Ansicht3DAsync(Hauptansicht a, IFenster? f)
    {
        // Stadt 1: nur dort gibt es Innenraeume der Stadt und die Räume des Spiels
        a.NeuAnlegen("Starttest 3D", null);
        await a.AussenGeprueft;
        a.ReiterZeigen(innen: false);
        await GroesseAsync(a, f, Groessen[0].B, Groessen[0].H);

        await WechselnAsync("Stadt", KopfKnopf(a, Texte.Ansicht3D), drei: true);
        var p = a.Projekt!;
        var vorher = Aussen.Landschaft(p.AussenStand).Count;
        p.AussenAendern("Starttest in 3D", aa => Aussen.Landschaft(aa).Add(new PyObjekt
        {
            { "typ", "strasse" },
            { "punkte", new List<object?> { new List<object?> { 2.0, 3.0 }, new List<object?> { 30.0, 3.0 } } },
            { "gehweg", 0.35 },
        }));
        await a.AussenGeprueft;
        Layout(a, "3D Stadt");
        await WechselnAsync("Karte", a.ZweiDKnopf, drei: false);
        if (a.Projekt != p || Aussen.Landschaft(p.AussenStand).Count != vorher + 1)
        {
            Fund("3D: eine Aenderung in 3D steht danach nicht in der Karte");
        }
        a.Rueckgaengig();

        a.OrtOeffnen("elektromarkt");
        await a.Geprueft;
        await BildAsync(a);
        await WechselnAsync("Innenraum", KopfKnopf(a, Texte.Ansicht3D), drei: true);
        Layout(a, "3D Innenraum");
        await WechselnAsync("Grundriss", a.ZweiDKnopf, drei: false);
        if (a.OffenerOrt != "elektromarkt" || !a.ZeigtGrundriss)
        {
            Fund("3D: „" + Texte.AlsGrundriss + "“ kommt nicht an denselben Ort zurueck (" + a.OffenerOrt + ")");
        }
        const string Farm = "spiel:serverfarm";
        a.SpielRaeumeZeigen(Farm);
        await BildAsync(a);
        await WechselnAsync("Raum des Spiels", KopfKnopf(a, Texte.Ansicht3D), drei: true);
        await WechselnAsync("Raum des Spiels zurueck", a.ZweiDKnopf, drei: false);
        if (a.SpielRaumOffen != Farm)
        {
            Fund("3D: danach steht man nicht wieder im Raum des Spiels (" + a.SpielRaumOffen + ")");
        }

        await WechselnAsync("Entwerfen", KopfKnopf(a, Texte.GebaeudeEntwerfen), drei: true);
        if (!a.ZeigtEntwurf)
        {
            Fund("3D: „" + Texte.GebaeudeEntwerfen + "“ zeigt den Editor nicht");
        }
        await DialogKnopfAsync(Texte.Abbrechen);
        // Statuszeile folgt dem Bereich (GU-45ad F1): nach dem Editor im Bereich Spiel nicht mehr „Gebäude entwerfen“
        a.GeschichteZeigen();
        await BildAsync(a);
        if (a.StatusText == Texte.GebaeudeEntwerfen)
        {
            Fund("Statuszeile: im Bereich Spiel steht noch „" + Texte.GebaeudeEntwerfen + "“");
        }
        await WechselnAsync("Stadt nach Entwerfen", KopfKnopf(a, Texte.Draufsicht), drei: false);

        // Gegenprobe: ohne 3D-Ansicht eine klare Meldung, kein Wechsel
        var echt = StadtbauApp.Drei;
        StadtbauApp.Drei = null;
        try
        {
            a.DreiZeigen();
            if (a.ZeigtDrei || a.StatusText != Texte.Ansicht3DFehlt)
            {
                Fund("3D Gegenprobe: ohne 3D-Ansicht keine klare Meldung (\"" + a.StatusText + "\")");
            }
        }
        finally
        {
            StadtbauApp.Drei = echt;
        }
        a.ReiterZeigen(innen: false);
        await BildAsync(a);

        async Task WechselnAsync(string name, Button knopf, bool drei)
        {
            if (knopf is not { IsEffectivelyVisible: true, IsEffectivelyEnabled: true })
            {
                Fund("3D: Knopf fuer " + name + " fehlt oder ist gesperrt");
                return;
            }
            new Zeiger(PointerType.Mouse).Klick(knopf, MitteVon(knopf));
            if (!await BisAsync(a, () => a.ZeigtDrei == drei))
            {
                Fund("3D: " + name + " zeigt " + (drei ? "3D nicht" : "weiter 3D") + " (\"" + a.StatusText + "\")");
            }
        }
    }
}
