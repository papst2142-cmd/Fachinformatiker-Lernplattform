using Godot;
using Lernplattform.Core.Design;
using Lernplattform.GodotLernen.Seiten;

namespace Lernplattform.GodotLernen;

/// <summary>
/// U2 (EE-W31): Probe fuer die Bildpaare App gegen Godot je Seite. <c>--seite &lt;id&gt;</c> zeigt die Seite im Rahmen (Seitenleiste,
/// Kopfleiste) wie die App sie nach dem Oeffnen zeigt; mit <c>--bild &lt;datei&gt;</c> wird nach dem Laden ein Bild gespeichert und das
/// Programm beendet. Ids wie <c>Navigation.KopfPc</c> (dashboard, ...).
/// </summary>
internal static class SeitenProbe
{
    public static Control? Bauen(string id, Palette p, Action beenden)
    {
        Control? seite = id switch
        {
            "dashboard" => new DashboardSeite(p, () => { }),
            "cards" => new KarteikartenSeite(p),
            _ => null,
        };
        if (seite is null)
        {
            GD.PrintErr("SEITENPROBE FEHLER unbekannte Seite " + id);
            return null;
        }
        var kopf = Core.Texte.Navigation.KopfPc.First(k => k.Id == id);
        return new LernRahmen(p, kopf, seite, id, null, beenden);
    }

    /// <summary>Nach dem Laden der Seite (Dashboard: Werte gerechnet) einige Bilder warten, dann das Bild speichern.</summary>
    public static async Task BildAsync(Node wirt, Control rahmen, string datei)
    {
        var baum = wirt.GetTree();
        if (rahmen.FindChild("*", true, false) is not null)
        {
            foreach (var d in AlleSeiten(rahmen).OfType<DashboardSeite>())
            {
                await d.Geladen;
            }
            foreach (var k in AlleSeiten(rahmen).OfType<KarteikartenSeite>())
            {
                await k.Geladen;
            }
        }
        for (var i = 0; i < 20; i++)
        {
            await wirt.ToSignal(baum, SceneTree.SignalName.ProcessFrame);
        }
        await wirt.ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        wirt.GetViewport().GetTexture().GetImage().SavePng(datei);
        GD.Print("SEITENPROBE bild " + datei);
    }

    private static IEnumerable<Node> AlleSeiten(Node n)
    {
        foreach (var k in n.GetChildren())
        {
            yield return k;
            foreach (var e in AlleSeiten(k))
            {
                yield return e;
            }
        }
    }
}
