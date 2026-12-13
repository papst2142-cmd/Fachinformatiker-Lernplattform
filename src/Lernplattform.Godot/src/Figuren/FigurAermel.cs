using Godot;

namespace Lernplattform.GodotSpiel.Figuren;

/// <summary>
/// P12-885 (Nico B2P-34a F2 = a) "Durchstich Arm": die Ecken eines Aermels (Kleidung an Ober- oder Unterarm einer Seite) mit der
/// Achse ihres Knochens (Oberarm: Schulter zum Ellbogen, Unterarm: Ellbogen zur Hand). Fuer eine Haut-Ecke zaehlt die naechste
/// Aermel-Ecke im Umkreis von <see cref="Suche"/>, laengs nicht hinter ihr (sonst freie Haut unter dem Saum): Ueberstand = Abstand der Haut zur Achse minus Abstand der Aermel-Ecke zur
/// Achse (beide um die Achse der Aermel-Ecke). Positiv = die Haut liegt weiter aussen als der Aermel (sticht durch).
/// Bau (Ruhe, <see cref="FigurBau"/>) und Pruefung (je Bild, <see cref="FigurPruefung"/>) rechnen gleich.
/// </summary>
internal sealed class FigurAermel
{
    /// <summary>Umkreis, in dem eine Aermel-Ecke zur Haut-Ecke zaehlt (weiter weg: Haut liegt frei, nicht unter dem Aermel).</summary>
    public const float Suche = 0.03f;

    private readonly List<(Vector3 P, Vector3 A, Vector3 D)> _ecken = [];
    private readonly List<(FigurHaut H, int V)> _quelle = [];
    private readonly Dictionary<(int, int, int), List<int>> _gitter = [];

    public int Anzahl => _ecken.Count;

    /// <summary>Unterarm-Achse dieser Seite (Ellbogen, Richtung zur Hand).</summary>
    private (Vector3 A, Vector3 D) _unterarm;
    private bool _auchUnterarm;

    private static (int, int, int) Zelle(Vector3 p) => ((int)Mathf.Floor(p.X / Suche), (int)Mathf.Floor(p.Y / Suche), (int)Mathf.Floor(p.Z / Suche));

    /// <summary>Abstand von <paramref name="p"/> zur Achse durch <paramref name="a"/> mit Richtung <paramref name="d"/> (Einheitsvektor).</summary>
    public static float Radial(Vector3 p, Vector3 a, Vector3 d)
    {
        var r = p - a;
        return (r - (d * r.Dot(d))).Length();
    }

    /// <summary>Aermel einer Seite aus Kleidungsteilen: <paramref name="lage"/> gibt die Ecken (Ruhe oder gehaeutet),
    /// <paramref name="knochen"/> den Ursprung eines Knochens im selben Raum.</summary>
    public static FigurAermel Bauen(Skeleton3D sk, IEnumerable<(FigurHaut H, Vector3[] P)> stoff, string seite, Func<int, Vector3> knochen, bool auchUnterarmAchse = false)
    {
        var schulter = knochen(sk.FindBone($"upperarm_{seite}"));
        var ellbogen = knochen(sk.FindBone($"lowerarm_{seite}"));
        var hand = knochen(sk.FindBone($"hand_{seite}"));
        var ober = (schulter, (ellbogen - schulter).Normalized());
        var unter = (ellbogen, (hand - ellbogen).Normalized());
        var a = new FigurAermel { _unterarm = unter, _auchUnterarm = auchUnterarmAchse };
        foreach (var (h, p) in stoff)
        {
            foreach (var v in h.Punkte)
            {
                var bn = sk.GetBoneName(h.Knochen[h.Bo[(v * h.St) + FigurNetz.Staerkster(h, v)]]);
                if (!bn.EndsWith("_" + seite, StringComparison.Ordinal)) { continue; }
                var g = FigurNetz.Gruppe(bn);
                if (g is not ("oberarm" or "unterarm")) { continue; }
                var (aa, dd) = g == "oberarm" ? ober : unter;
                a._ecken.Add((p[v], aa, dd));
                a._quelle.Add((h, v));
                var z = Zelle(p[v]);
                if (!a._gitter.TryGetValue(z, out var l)) { a._gitter[z] = l = []; }
                l.Add(a._ecken.Count - 1);
            }
        }
        return a;
    }

    /// <summary>Naechste Aermel-Ecke im Umkreis <see cref="Suche"/> (false: Haut liegt frei).</summary>
    public bool Naechste(Vector3 q, out (Vector3 P, Vector3 A, Vector3 D) ecke) => NaechsteIndex(q, out ecke) >= 0;

    public int NaechsteIndex(Vector3 q, out (Vector3 P, Vector3 A, Vector3 D) ecke)
    {
        var (x, y, z) = Zelle(q);
        var best = -1;
        var bestD = Suche * Suche;
        for (var i = -1; i <= 1; i++)
        {
            for (var j = -1; j <= 1; j++)
            {
                for (var k = -1; k <= 1; k++)
                {
                    if (!_gitter.TryGetValue((x + i, y + j, z + k), out var l)) { continue; }
                    foreach (var n in l)
                    {
                        var d = (_ecken[n].P - q).LengthSquared();
                        if (d < bestD) { bestD = d; best = n; }
                    }
                }
            }
        }
        ecke = best < 0 ? default : _ecken[best];
        return best;
    }

    /// <summary>Alle Aermel-Ecken im Umkreis <see cref="Suche"/> um <paramref name="q"/>.</summary>
    public IEnumerable<(Vector3 P, Vector3 A, Vector3 D)> Umkreis(Vector3 q)
    {
        var (x, y, z) = Zelle(q);
        for (var i = -1; i <= 1; i++)
        {
            for (var j = -1; j <= 1; j++)
            {
                for (var k = -1; k <= 1; k++)
                {
                    if (!_gitter.TryGetValue((x + i, y + j, z + k), out var l)) { continue; }
                    foreach (var n in l)
                    {
                        if ((_ecken[n].P - q).LengthSquared() < Suche * Suche) { yield return _ecken[n]; }
                    }
                }
            }
        }
    }

    /// <summary>P12-885 (A 1.62.0, Fund Bauer Mann: die Ellbogen-Haut stach in Bewegung hinten aus dem kurzen Aermel): Knochen
    /// (Skelett) und Gewichte der Aermel-Ecke <paramref name="i"/> (<see cref="NaechsteIndex"/>), damit die Haut dort dem Aermel folgt.</summary>
    public (int Knochen, float Gewicht)[] Gewichte(int i)
    {
        var (h, v) = _quelle[i];
        var r = new List<(int, float)>();
        for (var k = 0; k < h.St; k++)
        {
            var w = h.We[(v * h.St) + k];
            if (w > 0f) { r.Add((h.Knochen[h.Bo[(v * h.St) + k]], w)); }
        }
        return [.. r];
    }

    /// <summary>Liegt die Haut-Ecke laengs der Achse mehr als 5 mm hinter der Aermel-Ecke (Richtung Hand), ist sie aus dem Aermel
    /// heraus (freie Haut unter dem Saum) und zaehlt nicht.</summary>
    public const float Saum = 0.005f;

    /// <summary>Unter dem Aermel: naechste Aermel-Ecke im Umkreis und laengs nicht hinter ihr (<see cref="Saum"/>).</summary>
    public bool Unter(Vector3 q, out (Vector3 P, Vector3 A, Vector3 D) ecke) =>
        Naechste(q, out ecke) && (q - ecke.A).Dot(ecke.D) <= (ecke.P - ecke.A).Dot(ecke.D) + Saum
        && (!_auchUnterarm || (q - _unterarm.A).Dot(_unterarm.D) <= (ecke.P - _unterarm.A).Dot(_unterarm.D) + Saum);
    // P12-893 (B2P-37 F1 = a): die Pruefung rechnet immer mit der Unterarm-Achse (auchUnterarmAchse = true), der Hautschnitt in Ruhe ohne

    /// <summary>P12-893 (B2P-37 F1 = a): <paramref name="q"/> um <paramref name="d"/> radial von der Achse durch
    /// <paramref name="a"/> mit Richtung <paramref name="r"/> weg geschoben (Gegenprobe der Pruefung: Haut unter dem Aermel nach aussen).</summary>
    public static Vector3 Aussen(Vector3 q, Vector3 a, Vector3 r, float d)
    {
        var p = q - a;
        var rad = p - (r * p.Dot(r));
        return rad.Length() < 1e-5f ? q : q + (rad.Normalized() * d);
    }

    /// <summary>Ueberstand der Haut-Ecke ueber den Aermel (m, positiv = sticht durch); null, wenn sie nicht unter dem Aermel liegt.</summary>
    public float? Ueber(Vector3 q) => Ueber(q, out _);

    /// <summary>Wie <see cref="Ueber(Vector3)"/>, dazu die Aermel-Ecke, gegen die gemessen wurde.</summary>
    public float? Ueber(Vector3 q, out (Vector3 P, Vector3 A, Vector3 D) e) => Unter(q, out e) ? Radial(q, e.A, e.D) - Radial(e.P, e.A, e.D) : null;
}
