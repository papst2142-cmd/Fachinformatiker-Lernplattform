using Godot;

namespace Lernplattform.GodotLernen;

/// <summary>
/// A 1.69.1 (Weisung EE-W62k Punkt 4): Controller-Probe im echten Programm (Hauptweg ohne Schalter) mit
/// <c>LERNPLATTFORM_CONTROLLER_PROBE=1</c>. Nur Controller-Ereignisse (<see cref="Input.ParseInputEvent"/>: Steuerkreuz, A, B):
/// Startbildschirm (jeder Knopf per Steuerkreuz erreichbar) -> A auf "Arkade" -> Arkade-Liste (jeder Knopf erreichbar, die Liste
/// rollt mit) -> B zurueck zum Startbildschirm -> A auf "Lernen" (ein Fenster beim ersten Start wird per Controller beantwortet) ->
/// Lernbereich (jeder Knopf der Seitenleiste erreichbar, A auf "Optionen" wechselt die Seite) -> B bis zum Startbildschirm. Je
/// Schritt <c>CONTROLLERPROBE schritt=... ok=ja|nein ...</c>, am Ende <c>CONTROLLERPROBE fertig fehler=n</c>. Gegenprobe
/// <c>--eingabeprobe-ohne-loesung</c> gibt es hier nicht (der Hauptweg hat keine Schalter); die Gegenprobe des Fokus laeuft in
/// der Funktionsprobe. Jede Seite und jeder Knopf des Seiteninhalts: <see cref="FunktionsProbe"/> mit <c>--funktionsprobe-controller</c>.
/// </summary>
public partial class LernStart
{
    private static bool ControllerProbe => System.Environment.GetEnvironmentVariable("LERNPLATTFORM_CONTROLLER_PROBE") == "1";

    private async Task ControllerProbeAsync()
    {
        try
        {
            await ControllerProbeLaufAsync();
        }
        catch (Exception fehler)
        {
            // nie still: ein Fehler der Probe beendet sie rot mit Grund (sonst lief sie bis zur Zeitgrenze)
            GD.Print("CONTROLLERPROBE FEHLER " + fehler.GetType().Name + ": " + fehler.Message.Replace('\n', ' '));
            GodotEnde.Beenden(GetTree(), 1);
        }
    }

    private async Task ControllerProbeLaufAsync()
    {
        var baum = GetTree();
        var vp = GetViewport();
        var fehler = 0;
        async Task Bilder(int n)
        {
            for (var i = 0; i < n; i++)
            {
                await ToSignal(baum, SceneTree.SignalName.ProcessFrame);
            }
        }
        void Schritt(string name, bool ok, string mehr = "")
        {
            fehler += ok ? 0 : 1;
            GD.Print($"CONTROLLERPROBE schritt={name} ok={(ok ? "ja" : "nein")} {mehr}".TrimEnd());
        }
        static List<BaseButton> Knoepfe(Node wurzel) => [.. Alle(wurzel).OfType<BaseButton>().Where(b => b.IsVisibleInTree() && !b.Disabled
            && b.FocusMode == FocusModeEnum.All && b.MouseFilter != MouseFilterEnum.Ignore)];
        static IEnumerable<Node> Alle(Node n)
        {
            foreach (var c in n.GetChildren())
            {
                yield return c;
                foreach (var t in Alle(c))
                {
                    yield return t;
                }
            }
        }
        async Task<bool> Druecken(Dictionary<Control, List<JoyButton>> graph, Control? ziel)
        {
            if (ziel is null || !graph.TryGetValue(ziel, out var weg) || !await FunktionsProbe.WegGehen(baum, ziel, weg))
            {
                GD.Print("CONTROLLERPROBE nicht_erreicht " + (ziel is null ? "-" : FunktionsProbe.Feldname(ziel)));
                return false;
            }
            FunktionsProbe.ControllerKnopf(JoyButton.A);
            await Bilder(3);
            return true;
        }
        // Bilder fuer die Optik-Pruefung (nur mit LERNPLATTFORM_CONTROLLER_BILDER=<ordner>): Fokus per Steuerkreuz auf dem Feld, dann Bild
        async Task Foto(Dictionary<Control, List<JoyButton>> graph, Control? ziel, string name)
        {
            if (System.Environment.GetEnvironmentVariable("LERNPLATTFORM_CONTROLLER_BILDER") is not { Length: > 0 } ordner
                || ziel is null || !graph.TryGetValue(ziel, out var weg) || !await FunktionsProbe.WegGehen(baum, ziel, weg))
            {
                return;
            }
            await Bilder(5);
            Speichern(System.IO.Path.Combine(ordner, name + ".png"));
        }
        string Fehlend(Dictionary<Control, List<JoyButton>> graph, List<BaseButton> alle) =>
            string.Join(",", alle.Where(b => !graph.ContainsKey(b)).Select(b => FunktionsProbe.Feldname(b)).Take(8));

        await Bilder(30);
        // 1 Startbildschirm
        var start = await FunktionsProbe.FokusGraphAsync(baum, vp);
        var startKnoepfe = _start is null ? [] : Knoepfe(_start);
        Schritt("start_erreichbar", startKnoepfe.Count > 0 && startKnoepfe.All(start.ContainsKey),
            $"knoepfe={startKnoepfe.Count} erreicht={startKnoepfe.Count(start.ContainsKey)} fehlt={Fehlend(start, startKnoepfe)}");
        await Foto(start, _lernenKnopf, "1_start_lernen");
        // 2 Arkade-Liste (nur wenn der Startbildschirm sie anbietet)
        var arkade = startKnoepfe.FirstOrDefault(b => b is Button { Text: "Arkade" });
        if (arkade is not null)
        {
            Schritt("arkade_gedrueckt", await Druecken(start, arkade));
            for (var i = 0; i < 120 && !ArkadeSichtbar; i++)
            {
                await Bilder(1);
            }
            await Bilder(10);
            Schritt("arkade_offen", ArkadeSichtbar);
            if (ArkadeSichtbar && _arkadeSeite is not null)
            {
                var liste = await FunktionsProbe.FokusGraphAsync(baum, vp);
                var arkadeKnoepfe = Knoepfe(_arkadeSeite);
                Schritt("arkade_erreichbar", arkadeKnoepfe.Count > 0 && arkadeKnoepfe.All(liste.ContainsKey),
                    $"knoepfe={arkadeKnoepfe.Count} erreicht={arkadeKnoepfe.Count(liste.ContainsKey)} fehlt={Fehlend(liste, arkadeKnoepfe)}");
                FunktionsProbe.ControllerKnopf(JoyButton.B);
                await Bilder(10);
                Schritt("arkade_zurueck_b", HomeSichtbar);
            }
        }
        // 3 Lernbereich
        start = await FunktionsProbe.FokusGraphAsync(baum, vp);
        Schritt("lernen_gedrueckt", await Druecken(start, _lernenKnopf));
        for (var i = 0; i < 300 && !LernenSichtbar; i++)
        {
            await Bilder(1);
        }
        await Bilder(30);
        // Fenster und Rundgang beim ersten Start (Fachrichtung, Paket-Hinweis, Rundgang): per Controller beantworten wie ein Mensch.
        // Ein Fenster kann einige Bilder nach dem vorigen aufgehen: bis zu 90 Bilder warten, erst dann gilt der Start als fertig.
        var gewaehlt = false;
        for (var n = 0; n < 10; n++)
        {
            for (var i = 0; i < 90 && Seiten.Dialoge.Offen == 0 && RundgangEbene.Offen is null; i++)
            {
                await Bilder(1);
            }
            if (Seiten.Dialoge.Offen == 0 && RundgangEbene.Offen is null)
            {
                break;
            }
            await Bilder(10);
            var fenster = await FunktionsProbe.FokusGraphAsync(baum, vp);
            var frei = fenster.OrderBy(f => f.Value.Count).Select(f => f.Key).OfType<BaseButton>().Where(b => !b.Disabled).ToList();
            Control? erster;
            if (Seiten.Dialoge.Offen == 0)
            {
                // der Rundgang nach dem ersten Start: "Ueberspringen" wie ein Mensch, der gleich lernen will
                erster = frei.FirstOrDefault(b => FunktionsProbe.Feldname(b).Contains("berspringen", StringComparison.Ordinal));
            }
            else if (frei.FirstOrDefault(b => b.ToggleMode && !b.ButtonPressed) is { } wahl && !gewaehlt)
            {
                // Fachrichtung waehlen, danach "Speichern"
                erster = wahl;
                gewaehlt = true;
            }
            else if (gewaehlt && frei.FirstOrDefault(b => !b.ToggleMode && FunktionsProbe.Feldname(b).Contains("Speichern", StringComparison.Ordinal)) is { } speichern)
            {
                erster = speichern;
            }
            else
            {
                // jedes andere Fenster (Paket-Hinweis): B = "Später" (letzter Knopf), wie Escape
                var offen = Seiten.Dialoge.Offen;
                FunktionsProbe.ControllerKnopf(JoyButton.B);
                await Bilder(20);
                Schritt("fenster_" + n + "_b", Seiten.Dialoge.Offen < offen);
                continue;
            }
            // Name vor dem Druck: schliesst der Knopf das Fenster, ist er danach freigegeben
            var name = erster is null ? "-" : FunktionsProbe.Feldname(erster);
            Schritt("fenster_" + n, await Druecken(fenster, erster), "knopf=" + name);
            await Bilder(20);
        }
        Schritt("lernen_offen", LernenSichtbar && Seiten.Dialoge.Offen == 0 && RundgangEbene.Offen is null);
        if (LernenSichtbar && _lernSeite is LernRahmen rahmen)
        {
            var lern = await FunktionsProbe.FokusGraphAsync(baum, vp);
            var leiste = Knoepfe(rahmen).Where(b => !rahmen.Seite.IsAncestorOf(b)).ToList();
            Schritt("leiste_erreichbar", leiste.Count > 0 && leiste.All(lern.ContainsKey),
                $"knoepfe={leiste.Count} erreicht={leiste.Count(lern.ContainsKey)} fehlt={Fehlend(lern, leiste)}");
            // A 1.69.1 (Fund Controller-Bilder): die Seitenleiste zeichnet keinen eigenen Fokusring; der Ring der Ebene FokusRahmen
            // muss um das Feld liegen, auf dem der Controller steht
            var karten = leiste.FirstOrDefault(b => FunktionsProbe.Feldname(b).Contains("Karteikarten", StringComparison.Ordinal));
            var gegangen = karten is not null && lern.TryGetValue(karten, out var kartenWeg) && await FunktionsProbe.WegGehen(baum, karten, kartenWeg);
            await Bilder(3);
            Schritt("fokus_ring", gegangen && FokusRahmen.OhneEigenenRing(karten!) && FokusRahmen.Aktiv?.Feld == karten,
                "feld=" + (karten is null ? "-" : FunktionsProbe.Feldname(karten)));
            await Foto(lern, karten, "2_leiste_karteikarten");
            await Foto(lern, lern.Keys.FirstOrDefault(c => rahmen.Seite.IsAncestorOf(c)), "3_seite_erstes_feld");
            var seiteVorher = rahmen.Seite;
            var optionen = leiste.FirstOrDefault(b => FunktionsProbe.Feldname(b).Contains("Optionen", StringComparison.Ordinal));
            Schritt("optionen_gedrueckt", await Druecken(lern, optionen));
            await Bilder(30);
            var aktiv = _lernSeite as LernRahmen;
            Schritt("seite_gewechselt", aktiv is not null && (aktiv != rahmen || aktiv.Seite != seiteVorher));
            for (var i = 0; i < 6 && !HomeSichtbar; i++)
            {
                FunktionsProbe.ControllerKnopf(JoyButton.B);
                await Bilder(15);
            }
            Schritt("zurueck_b_bis_start", HomeSichtbar);
        }
        GD.Print("CONTROLLERPROBE fertig fehler=" + fehler);
        GodotEnde.Beenden(baum, fehler == 0 ? 0 : 1);
    }
}
