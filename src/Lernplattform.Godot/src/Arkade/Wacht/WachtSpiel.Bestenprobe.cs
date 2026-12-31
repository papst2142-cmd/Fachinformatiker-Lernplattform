using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Godot;
using Lernplattform.GodotTeil;
using Lernplattform.GodotTeil.Arkade.Wacht;

namespace Lernplattform.GodotSpiel.Arkade.Wacht;

/// <summary>
/// Nur zum Pruefen (Weisungen ARK-39 und ARK-59): <c>--wacht-bestenprobe ordner</c> zeigt nach jedem der dreissig Dungeons die Zeittafel und danach die
/// Bestenliste jedes Dungeons. Jede Tafel muss ins Bild passen und bei jedem Dungeon gleich gross sein. Geschrieben wird dabei keine Bestenliste.
/// </summary>
public sealed partial class WachtSpiel
{
    private async void Bestenprobe(string ordner)
    {
        using var aus = new StreamWriter(ordner + "/besten.txt") { AutoFlush = true };
        var bild = GetViewport().GetVisibleRect();
        var fehler = 0;
        var masse = new Dictionary<string, HashSet<Vector2>>();
        async System.Threading.Tasks.Task Pruefen(string art, string name, bool speichern)
        {
            for (var w = 0; w < 3; w++) { await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); }
            var f = _tafel.Flaeche;
            if (f is not { } r || !bild.Encloses(r)) { fehler++; aus.WriteLine($"FEHLER: {art} {name} passt nicht ins Bild ({f}, {bild.Size})"); }
            else { (masse.TryGetValue(art, out var m) ? m : masse[art] = []).Add(r.Size.Round()); }
            if (speichern) { GetViewport().GetTexture().GetImage().SavePng($"{ordner}/{art}_{name}.png"); }
        }
        for (var a = 0; a < 3; a++)
        {
            for (var n = 1; n <= 10; n++)
            {
                var k = WachtZeiten.Schluessel(a, n);
                (_besten, var e) = _zeiten.Geschafft(_besten, a, n, _zeiten.Von(k) * (n % 3 == 0 ? 9 : 2), ArkadeBestenTafel.Heute());
                _tafel.Geschafft(string.Format(CultureInfo.InvariantCulture, T("dungeon_geschafft"), Dungeonname(k)), Zeitzeile(e.Dungeon), Liste(k), e.Dungeon.Platz, (T("weiter"), Spielen));
                await Pruefen("dungeon", k, n is 1 or 3 or 10);
                if (e.Durchlauf is not { } d) { continue; }
                _tafel.Geschafft(T("sieg"), Zeitzeile(d), Liste(ArkadeBestenstand.DurchlaufSchluessel), d.Platz, (T("noch_einmal"), Neu), (T("verlassen"), Verlassen));
                await Pruefen("sieg", "durchlauf", true);
            }
        }
        Bestentafel();
        await Pruefen("liste", "durchlauf", true);
        foreach (var b in _tafel.FindChildren("*", "Button", true, false).OfType<Button>().ToArray())
        {
            if (b.Text == T("zurueck")) { continue; }
            b.EmitSignal(BaseButton.SignalName.Pressed);
            await Pruefen("liste", b.Text, b.Text == "10");
        }
        Pausetafel();
        await Pruefen("pause", "pause", true);
        foreach (var (art, m) in masse)
        {
            aus.WriteLine($"{art}: {string.Join(' ', m)}");
            if (m.Count > 1) { fehler++; aus.WriteLine($"FEHLER: {art} wechselt die Groesse"); }
        }
        aus.WriteLine($"fertig: {fehler} Fehler");
        ArkadeEnde.Beenden(GetTree());
    }
}
