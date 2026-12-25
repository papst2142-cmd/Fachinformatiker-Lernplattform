using Godot;

namespace Lichtleiter.Bau;

/// <summary>
/// Pruefung der Anbauten (Weisung ARK-48 Punkt 3): baut alle 15 Teile in beiden Stufen (dazu die Fassungen fuer das Teleskop) und prueft jeden
/// Grundkoerper (Zylinder, Kugel, Ring, Kasten, Prisma, Trichter, Hufeisen) gegen jeden anderen Anbau, gegen den Rumpf und gegen die festen Teile des Boots
/// (Turm, Sehrohr, Flossen, Kufen, Schutzring der Schraube, Rahmen der Kuppel, Greifarm), fuer jede Armlaenge (ohne, mit Langem Arm Stufe 1 und 2). Der Arm
/// wird dabei so gestreckt wie im Spiel (<see cref="Anbauten.ArmY"/>, nur der Oberarm waechst). Weil die Teile nur hinzukommen, deckt das jede Kombination
/// ab: zwei Teile stossen nur aneinander, wenn ein Paar ihrer Grundkoerper es tut. Geprueft werden die Ecken und ein Raster von Punkten auf jeder
/// Dreiecksflaeche (flache Teile wie Schuesseln schneiden sich sonst unerkannt an Flaechen).
/// <list type="bullet">
/// <item>„steckt im Rumpf“ bzw. „steckt in &lt;festes Teil&gt;“: mehr als die Haelfte der Punkte eines Grundkoerpers liegt tiefer als 2 cm darin
/// (aufgesetzt ist gewollt: ein Mast steht im Turm, ein Lautsprecher liegt auf der Flanke).</item>
/// <item>„ineinander“: ein Punkt eines Grundkoerpers liegt tiefer als 3 cm in einem Grundkoerper eines anderen Teils oder der anderen Stufe.</item>
/// <item>„Arm geht durch“: ein Punkt eines Anbaus am Rumpf liegt tiefer als 3 cm im Greifarm.</item>
/// </list>
/// Geeicht (jeder Fall am Nahbild nachgesehen, nichts still ausgenommen):
/// <list type="bullet">
/// <item>Stuecke desselben Teils und derselben Stufe werden nicht gegeneinander geprueft (ein Lautsprecher auf seinem Ring).</item>
/// <item>Liegt ein Stueck GANZ in einem Stueck desselben Teils (andere Stufe), ist es verdeckt und gewollt: so ersetzt die grosse Schuessel der
/// zweiten Stufe die kleine (Nico, ARK-48: aus zwei kleinen eine grosse).</item>
/// <item>Anbauten AM Arm sitzen auf dem Arm (Spule, Schlauch, Duese, Magnet): sie werden gegen den Arm selbst nicht geprueft, wohl aber gegeneinander.</item>
/// </list>
/// Aufruf: <c>modelle.sh --anbauten-pruefen</c>, Gegenprobe <c>modelle.sh --anbauten-pruefen alt</c> (baut die zwei Fehler aus Testprogramm 13 wieder ein,
/// muss sie finden).
/// </summary>
public static class AnbauPruefung
{
    /// <summary>
    /// Teile, deren zweite Stufe an der ersten anschliesst wie ein Gitter oder Gelenk (gewollt, am Nahbild belegt): die Streben des Laengeren Schutzes
    /// laufen durch den mittleren Buegel, das zweite Teleskopstueck sitzt mit seinem Gelenk am Ende des ersten.
    /// </summary>
    private static readonly string[] Gitter = ["laengerer_schutz", "langer_arm"];

    private const float FestTiefe = 0.02f, Tiefe = 0.03f, FestAnteil = 0.5f;

    /// <param name="Traegt">Auf diesem Teil sitzen Anbauten auf (Rumpf, Turm, Flosse): erst mehr als die Haelfte darin ist ein Fehler; sonst wie zwischen
    /// zwei Anbauten schon 3 cm.</param>
    private sealed record Fest(string Name, bool AmArm, Func<Vector3, float> Tiefe, bool Traegt = false);

    public static int Pruefen(bool alt)
    {
        Anbauten.AlteFehler = alt;
        Anbauten.Aufnahme = [];
        _ = Anbauten.Alle().ToList();
        var stuecke = Anbauten.Aufnahme;
        Anbauten.Aufnahme = null;
        var funde = new SortedSet<string>();
        var (paare, verdeckt) = (0, new SortedSet<string>());
        foreach (var stufe in new[] { 0, 1, 2 })
        {
            // wie im Spiel (Meereswelt.BootZeigen): Gelenk bei (0.2, -0.95, 0.15), das Armnetz auf seine Laenge gestreckt (Stoff: nur der Oberarm)
            var strecke = new Vector3(0.12f, -0.85f - Anbauten.ArmZusatz(stufe), 0);
            var laenge = strecke.Length();
            var runter = -strecke.Normalized();
            var quer = runter.Cross(Vector3.Back).Normalized();
            var arm = new Transform3D(new Basis(quer, runter * laenge, Vector3.Back), new Vector3(0.2f, -0.95f, 0.15f));
            var armZurueck = arm.AffineInverse();
            Vector3 InWelt(Anbauten.Stueck s, Vector3 p) => s.AmArm ? arm * new Vector3(p.X, Anbauten.ArmY(p.Y, laenge), p.Z) : p;
            Vector3 InNetz(bool amArm, Vector3 w)
            {
                if (!amArm)
                {
                    return w;
                }
                var q = armZurueck * w;
                return new Vector3(q.X, Anbauten.ArmYZurueck(q.Y, laenge), q.Z);
            }
            var dabei = stuecke.Where(s => (s.Teil != "langer_arm" || (stufe > 0 && s.Stufe <= stufe)) && s.Lang != (stufe == 0)).ToList();
            var welt = dabei.ToDictionary(s => s, s => s.Ecken.Select(p => InWelt(s, p)).ToArray());
            foreach (var s in dabei)
            {
                foreach (var f in Feste())
                {
                    if (f.AmArm)
                    {
                        // das Gehaeuse des Langen Arms sitzt gewollt um die Wurzel des Arms
                        if (!s.AmArm && !(s.Teil == "langer_arm" && s.Form == "Kasten"))
                        {
                            var tiefste = welt[s].Max(w => f.Tiefe(InNetz(true, w)));
                            if (tiefste > Tiefe)
                            {
                                funde.Add($"Arm geht durch: {Name(s)} ({tiefste * 100:0} cm)");
                            }
                        }
                        continue;
                    }
                    if (f.Traegt)
                    {
                        var tief = welt[s].Count(w => f.Tiefe(w) > FestTiefe);
                        if (tief > welt[s].Length * FestAnteil)
                        {
                            funde.Add($"steckt {f.Name}: {Name(s)} zu {100 * tief / welt[s].Length} %");
                        }
                    }
                    else if (welt[s].Max(f.Tiefe) is var t && t > Tiefe)
                    {
                        funde.Add($"geht {f.Name}: {Name(s)} ({t * 100:0} cm)");
                    }
                }
            }
            // ganz verdeckt: jeder Punkt liegt in einem Stueck desselben Teils, anderer Stufe (die kleine Schuessel in der grossen)
            var ganzVerdeckt = dabei.Where(a => welt[a].All(w => dabei.Any(b => b.Teil == a.Teil && b.Stufe != a.Stufe
                && b.Tiefe(b.Lage.AffineInverse() * InNetz(b.AmArm, w)) > 0))).ToHashSet();
            foreach (var a in ganzVerdeckt)
            {
                verdeckt.Add($"{Name(a)} liegt ganz in der anderen Stufe");
            }
            for (var i = 0; i < dabei.Count; i++)
            {
                for (var j = 0; j < dabei.Count; j++)
                {
                    var (a, b) = (dabei[i], dabei[j]);
                    if (i == j || (a.Teil == b.Teil && (a.Stufe == b.Stufe || ganzVerdeckt.Contains(a) || ganzVerdeckt.Contains(b) || Gitter.Contains(a.Teil))))
                    {
                        continue;
                    }
                    paare++;
                    var hin = b.Lage.AffineInverse();
                    var tiefen = welt[a].Select(w => b.Tiefe(hin * InNetz(b.AmArm, w))).ToArray();
                    if (tiefen.Max() > Tiefe)
                    {
                        var (x, y) = string.CompareOrdinal(Name(a), Name(b)) < 0 ? (a, b) : (b, a);
                        funde.Add($"ineinander: {Name(x)} und {Name(y)}");
                    }
                }
            }
        }
        foreach (var v in verdeckt)
        {
            GD.Print("ANBAU verdeckt (gewollt): " + v);
        }
        foreach (var f in funde)
        {
            GD.Print("ANBAU " + f);
        }
        GD.Print($"ANBAUTEN Grundkoerper {stuecke.Count} Paare {paare} (drei Armlaengen) verdeckt {verdeckt.Count} Funde {funde.Count}{(alt ? " (Gegenprobe mit den alten Fehlern)" : "")}");
        return funde.Count;
    }

    private static string Name(Anbauten.Stueck s) =>
        $"{s.Teil} Stufe {s.Stufe}{(s.Lang == true ? " (Teleskop-Fassung)" : "")} {s.Form}{(s.AmArm ? " am Arm" : "")} bei {Mitte(s):0.00}";

    private static Vector3 Mitte(Anbauten.Stueck s) => s.Ecken.Aggregate(Vector3.Zero, (a, p) => a + p) / s.Ecken.Length;

    /// <summary>Die festen Teile des Boots (wie <c>Modelle.Boot</c> und <c>Modelle.Arm</c>), je als Funktion: wie tief ein Punkt darin steckt.</summary>
    private static IEnumerable<Fest> Feste()
    {
        yield return new("im Rumpf", false, EiTiefe, true);
        yield return new("im Turm", false, p => KastenTiefe(p - new Vector3(-0.12f, 1.02f, 0), new Vector3(0.95f, 0.5f, 0.62f)), true);
        yield return new("im Sehrohr", false, p => StangeTiefe(p, new(-0.25f, 1.2f, 0), new(-0.25f, 1.95f, 0), 0.06f));
        yield return new("in der Flosse", false, p => KastenTiefe(new Basis(Vector3.Back, Mathf.DegToRad(32)) * (p - new Vector3(-1.2f, 0.72f, 0)), new Vector3(0.62f, 0.14f, 0.5f)), true);
        yield return new("in der Querflosse", false, p => KastenTiefe(p - new Vector3(-1.15f, 0, 0), new Vector3(0.4f, 0.1f, 1.7f)));
        yield return new("im Schutzring der Schraube", false, p => RohrTiefe(p - new Vector3(-1.66f, 0, 0), 0.62f, 0.54f, 0.17f));
        // Glaskuppel: Halbei vor dem Rahmen (Mitte x 0,91, 0,58 nach vorn, Halbmesser 0,95 des letzten Schnitts 0,722)
        yield return new("durch die Kuppel", false, p => p.X < 0.91f ? -1f : 0.686f * (1f - new Vector3((p.X - 0.91f) / 0.58f, p.Y / 0.686f, p.Z / 0.686f).Length()));
        yield return new("im Rahmen der Kuppel", false, p => RohrTiefe(p - new Vector3(0.86f, 0, 0), 0.773f, 0.67f, 0.07f));
        foreach (var z in new[] { -0.5f, 0.5f })
        {
            yield return new("in einer Kufe", false, p => StangeTiefe(p, new(-1.03f, -1f, z), new(0.93f, -1f, z), 0.13f));
        }
        // Greifarm, Punkte schon im Armnetz (ungestreckt)
        yield return new("im Arm", true, p => Mathf.Max(
            Mathf.Max(StangeTiefe(p, new(0, 0, 0), new(0.1f, -0.45f, 0), 0.09f), StangeTiefe(p, new(0.1f, -0.42f, 0), new(0, -0.82f, 0), 0.07f)),
            new[] { -1f, 1f }.Max(s => Mathf.Max(StangeTiefe(p, new(0, -0.8f, 0), new(0.17f * s, -0.9f, 0), 0.05f),
                StangeTiefe(p, new(0.17f * s, -0.88f, 0), new(0.05f * s, -1.04f, 0), 0.05f)))));
    }

    private static float KastenTiefe(Vector3 l, Vector3 g) =>
        Mathf.Min(Mathf.Min((g.X / 2) - Mathf.Abs(l.X), (g.Y / 2) - Mathf.Abs(l.Y)), (g.Z / 2) - Mathf.Abs(l.Z));

    /// <summary>Stange mit flachen Enden wie <c>Netz.Stange</c>.</summary>
    private static float StangeTiefe(Vector3 p, Vector3 a, Vector3 b, float r)
    {
        var lang = (b - a).Length();
        var t = (p - a).Dot(b - a) / (lang * lang);
        return Mathf.Min(r - (p - (a + ((b - a) * t))).Length(), Mathf.Min(t, 1 - t) * lang);
    }

    private static float RohrTiefe(Vector3 l, float aussen, float innen, float halb)
    {
        var rho = new Vector2(l.Y, l.Z).Length();
        return Mathf.Min(halb - Mathf.Abs(l.X), Mathf.Min(aussen - rho, rho - innen));
    }

    /// <summary>
    /// Wie tief ein Punkt im Rumpf (Ei des Boots, wie <c>Modelle.Boot</c>: Laenge 1,42, Dicke 0,92, Mitte -0,02, Schnitte von -1,38 bis 0,86 mit 20 Ecken)
    /// steckt; die Ecken des Schnitts liegen auf dem Kreis, darum zaehlt der Innenkreis des Zwanzigecks.
    /// </summary>
    private static float EiTiefe(Vector3 p)
    {
        if (p.X < -1.38f || p.X > 0.86f)
        {
            return -1f;
        }
        var radius = 0.92f * Mathf.Sqrt(1 - ((p.X + 0.02f) * (p.X + 0.02f) / (1.42f * 1.42f))) * Mathf.Cos(Mathf.Pi / 20);
        return radius - new Vector2(p.Y, p.Z).Length();
    }
}
