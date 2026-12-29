using Godot;

namespace Lernplattform.GodotSpiel.Arkade.SideScroller;

/// <summary>
/// Mit <c>--zaehlen</c>: sieht in jedem Bild nach, ob eine Tafel unter der Anzeige, hinter Stick oder Knoepfen, hinter dem Boot oder hinter der Ankerkette liegt, und misst,
/// wie lange jede Tafel ganz zu lesen ist. Gegenprobe: <c>--schild-falsch</c> haengt die Tafeln abwechselnd zu hoch und zu tief, dann muss sie Funde melden.
/// </summary>
public sealed class SchilderPruefung(Vector3[] boot)
{
    private readonly Vector3[] _boot = [.. boot.Distinct()];
    private readonly Dictionary<string, double> _lesbar = [];
    private readonly Dictionary<string, int> _funde = [];
    private int _bilder;
    private float _schrift = float.MaxValue, _anzeigeSchrift;

    public void Bild(IReadOnlyDictionary<string, Schildtext> texte, int anzeigeSchrift, Schilder schilder, Camera3D kamera, Transform3D bootLage, IReadOnlyList<Vector3> anker, IEnumerable<(string Name, Rect2 Wo)> anzeige, double dt)
    {
        _bilder++;
        var tafeln = schilder.ImBild(kamera).ToList();
        if (tafeln.Count == 0)
        {
            return;
        }
        var punkte = _boot.Select(p => kamera.UnprojectPosition(bootLage * p)).ToList();
        var kette = anker.Select(p => kamera.UnprojectPosition(p)).ToList();
        var felder = anzeige.ToList();
        foreach (var (name, wo, ganz) in tafeln)
        {
            if (ganz)
            {
                (_schrift, _anzeigeSchrift) = (Mathf.Min(_schrift, Schrift(texte[name], wo.Size.Y)), anzeigeSchrift);
            }
            var hinter = felder.Where(f => f.Wo.Intersects(wo)).Select(f => f.Name).ToList();
            if (punkte.Any(wo.HasPoint))
            {
                hinter.Add("Boot");
            }
            if (kette.Any(wo.HasPoint))
            {
                hinter.Add("Ankerkette");
            }
            hinter.AddRange(tafeln.Where(t => t.Name != name && t.Wo.Intersects(wo)).Select(_ => "Tafel"));
            foreach (var h in hinter)
            {
                _funde[h] = _funde.GetValueOrDefault(h) + 1;
            }
            _lesbar[name] = _lesbar.GetValueOrDefault(name) + (ganz && hinter.Count == 0 ? dt : 0);
        }
    }

    /// <summary>
    /// Kleinste Schrift einer Tafel in Bildpunkten. Das gemeinsame <see cref="ArkadeSchild"/> malt mit 0,44 m und verkleinert nur, was nicht passt:
    /// die breitesten Tasten (W A S D) brauchen 2,9 m.
    /// </summary>
    private static float Schrift(Schildtext t, float hoch) => t.Zeilen.Min(z => Mathf.Min(1f, (t.Breite - 0.55f - (z.Aufgaben.Count > 0 ? 2.9f : 0)) / (ThemeDB.FallbackFont.GetStringSize(z.Text, HorizontalAlignment.Left, -1, 70).X / 160f)))
        * 0.44f * hoch / ((t.Zeilen.Count * 0.72f) + 0.4f + 0.14f);

    public string Ergebnis() => $"SCHILDER Bilder {_bilder} verdeckt {(_funde.Count == 0 ? "nie" : string.Join(", ", _funde.Select(f => $"{f.Key} {f.Value}")))} | Schrift ab {_schrift:0.0} Punkte, Anzeige {_anzeigeSchrift} | lesbar in s: {string.Join(", ", _lesbar.Select(l => $"{l.Key} {l.Value:0.0}"))}";
}
