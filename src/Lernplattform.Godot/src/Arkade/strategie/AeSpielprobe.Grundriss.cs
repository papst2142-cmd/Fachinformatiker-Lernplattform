using Godot;

namespace Lernplattform.GodotSpiel.Arkade.Strategie;

/// <summary>
/// Fund 28.12.2026 (Film): eine Wache lief durch den Kistenstapel des Lagers, weil das Wegnetz nur einen Kreis um die Zelte sperrte. Hier wird
/// jedes Gebaeudemodell in Koerperhoehe abgetastet und mit dem gesperrten Boden verglichen.
/// </summary>
public sealed partial class AeSpielprobe
{
    private void Grundrisse()
    {
        foreach (var art in Enum.GetValues<GebArt>().Where(a => a is not (GebArt.Bruecke or GebArt.Tor)))
        {
            var g = new Gebaeude { Art = art, Pos = Vector3.Zero, Fertig = true };
            var zellen = AeGrundriss.Zellen(_spiel.Bild.Modell(AeBild.GebModell(g, false)).GetFaces());
            if (zellen.Count == 0 || AeSim.Mauer(art))
            {
                continue;
            }
            const float Zelle = AeGrundriss.Zelle;
            var (mitte, r) = Sim.Grundriss(g);
            var (x0, x1, z0, z1) = (zellen.Min(c => c.X), zellen.Max(c => c.X), zellen.Min(c => c.Y), zellen.Max(c => c.Y));
            Zeile($"GRUNDRISS {art}: x {x0 * Zelle:0.0}..{x1 * Zelle:0.0}, z {z0 * Zelle:0.0}..{z1 * Zelle:0.0}, Kreis {mitte.X:0.0},{mitte.Z:0.0} r {r:0.00}; {Sim.Umrisse[art].Umrisse.Length} Umrisse, Hoehe {Sim.Umrisse[art].Hoehe:0.0}, ausserhalb des alten Kreises {zellen.Count(c => new Vector2((c.X * Zelle) - mitte.X, (c.Y * Zelle) - mitte.Z).Length() > r + 0.25f)} von {zellen.Count}");
            for (var z = z0; z <= z1; z += 2)
            {
                Zeile("  " + string.Concat(Enumerable.Range(x0, x1 - x0 + 1).Select(x =>
                {
                    var da = zellen.Contains(new(x, z)) || zellen.Contains(new(x, z + 1));
                    var innen = Sim.Abstand(g, new Vector3(x * Zelle, 0, z * Zelle)) < 0;
                    return da ? (innen ? 'o' : '#') : innen ? '.' : ' ';
                })));
            }
        }
    }
}
