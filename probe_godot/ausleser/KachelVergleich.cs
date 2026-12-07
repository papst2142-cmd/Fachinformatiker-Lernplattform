using System.Globalization;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Stadtbau;

namespace GodotProbe.Ausleser;

/// <summary>
/// Pruefung (GP-05 F1/F2): zeichnet das Spiel am Start-Ort dieselben Ecken wie das ganze Stadtnetz der Probe? Vergleicht
/// Farben (mit Materialmarken) der Ecken in einem Kasten um den Start-Ort: ganzes Netz (Vorbereiten) gegen Bodennetz +
/// Kachelnetze (wie das Spiel mit Nachladen zeichnet) und Hausnetze.
/// </summary>
internal static class KachelVergleich
{
    public static void Zeigen(StadtSzene szene, StadtSzene.Fertig fertig)
    {
        const float x0 = 36f, x1 = 46f, z0 = 26f, z1 = 31f;
        var k = Stadtteile.Von(37.4f, 28.63f, szene.Breite, szene.Tiefe);
        var kn = szene.KachelVorbereiten(k);
        var g = szene.GrundlageVorbereiten();
        Ausgeben("ganz: Stadt", fertig.Stadt);
        Ausgeben("Spiel: Boden", g.Boden);
        Ausgeben("Spiel: Kachel-Stadt", kn.Stadt);
        if (kn.Paket is { } p) { Ausgeben("Spiel: Kachel-Paket", p); }
        if (fertig.PaketNah is { } pn) { Ausgeben("ganz: PaketNah", pn); }
        foreach (var (h, n) in kn.Haeuser.Where(h => h.Haus.Min.X < x1 && h.Haus.Max.X > x0 - 10 && h.Haus.Min.Z < z1 + 5 && h.Haus.Max.Z > z0 - 5))
        {
            Ausgeben("Spiel: Haus " + h.Id, n);
            if (fertig.Haeuser.TryGetValue(h, out var gn))
            {
                Ausgeben("ganz: Haus " + h.Id, gn);
            }
        }

        void Ausgeben(string name, Netz n)
        {
            var e = n.Ecken;
            var arten = new SortedDictionary<string, int>(StringComparer.Ordinal);
            for (var i = 0; i + 8 < e.Count; i += 9)
            {
                if (e[i] < x0 - 10 || e[i] > x1 || e[i + 2] < z0 - 5 || e[i + 2] > z1 + 5)
                {
                    continue;
                }
                var schluessel = string.Create(CultureInfo.InvariantCulture, $"y{MathF.Round(e[i + 1], 3):0.000} rgb {e[i + 6]:0.00}/{e[i + 7]:0.00}/{e[i + 8]:0.00}");
                arten[schluessel] = arten.GetValueOrDefault(schluessel) + 1;
            }
            Console.WriteLine($"== {name}: {arten.Count} Arten");
            foreach (var (s, c) in arten.OrderByDescending(a => a.Value).Take(14))
            {
                Console.WriteLine($"   {c,6}  {s}");
            }
        }
    }
}
