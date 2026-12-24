using Godot;

namespace Lernplattform.GodotSpiel.Arkade.SideScroller;

/// <summary>
/// Mit <c>--zaehlen</c>: sieht in jedem Bild nach, ob eine Tafel unter der Anzeige, hinter Stick oder Knoepfen oder hinter dem Boot liegt, und misst,
/// wie lange jede Tafel ganz zu lesen ist. Gegenprobe: <c>--schild-falsch</c> laesst sie zu lange und jede zweite zu tief haengen, dann muss sie Funde melden.
/// </summary>
public sealed class SchilderPruefung(Vector3[] boot)
{
    private readonly Vector3[] _boot = [.. boot.Distinct()];
    private readonly Dictionary<string, double> _lesbar = [];
    private readonly Dictionary<string, int> _funde = [];
    private int _bilder;

    public void Bild(Schilder schilder, Camera3D kamera, Transform3D bootLage, IEnumerable<(string Name, Rect2 Wo)> anzeige, double dt)
    {
        _bilder++;
        var tafeln = schilder.ImBild(kamera).ToList();
        if (tafeln.Count == 0)
        {
            return;
        }
        var punkte = _boot.Select(p => kamera.UnprojectPosition(bootLage * p)).ToList();
        var felder = anzeige.ToList();
        foreach (var (name, wo, ganz) in tafeln)
        {
            var hinter = felder.Where(f => f.Wo.Intersects(wo)).Select(f => f.Name).ToList();
            if (punkte.Any(wo.HasPoint))
            {
                hinter.Add("Boot");
            }
            hinter.AddRange(tafeln.Where(t => t.Name != name && t.Wo.Intersects(wo)).Select(_ => "Tafel"));
            foreach (var h in hinter)
            {
                _funde[h] = _funde.GetValueOrDefault(h) + 1;
            }
            _lesbar[name] = _lesbar.GetValueOrDefault(name) + (ganz && hinter.Count == 0 ? dt : 0);
        }
    }

    public string Ergebnis() => $"SCHILDER Bilder {_bilder} verdeckt {(_funde.Count == 0 ? "nie" : string.Join(", ", _funde.Select(f => $"{f.Key} {f.Value}")))} | lesbar in s: {string.Join(", ", _lesbar.Select(l => $"{l.Key} {l.Value:0.0}"))}";
}
