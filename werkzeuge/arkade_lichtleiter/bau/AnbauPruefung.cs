using Godot;

namespace Lichtleiter.Bau;

/// <summary>
/// Pruefung der Anbauten (Weisung ARK-48 Punkt 3): baut alle 15 Teile in beiden Stufen und prueft jeden Grundkoerper (Zylinder, Kugel, Ring,
/// Kasten, Prisma) gegen jeden anderen Anbau und gegen den Rumpf, fuer jede Armlaenge (ohne, mit Langem Arm Stufe 1 und 2). Weil die Teile nur
/// hinzukommen, deckt das jede Kombination ab: zwei Teile stossen nur aneinander, wenn ein Paar ihrer Grundkoerper es tut.
/// <list type="bullet">
/// <item>„steckt im Rumpf“: mehr als die Haelfte der Ecken eines Grundkoerpers liegt tiefer als 2 cm im Rumpf (das Ei des Boots).</item>
/// <item>„ineinander“: eine Ecke eines Grundkoerpers liegt tiefer als 3 cm in einem Grundkoerper eines anderen Teils oder der anderen Stufe.</item>
/// </list>
/// Teile, die gewollt aneinander sitzen (ein Lautsprecher auf seinem Ring), gehoeren zum selben Teil und derselben Stufe und werden nicht
/// gegeneinander geprueft. Aufruf: <c>modelle.sh --anbauten-pruefen</c>, Gegenprobe <c>modelle.sh --anbauten-pruefen alt</c> (Fehler aus Testprogramm 13).
/// </summary>
public static class AnbauPruefung
{
    private const float RumpfTiefe = 0.02f, Tiefe = 0.03f, RumpfAnteil = 0.5f;

    public static int Pruefen(bool alt)
    {
        Anbauten.AlteFehler = alt;
        Anbauten.Aufnahme = [];
        _ = Anbauten.Alle().ToList();
        var stuecke = Anbauten.Aufnahme;
        Anbauten.Aufnahme = null;
        var funde = new SortedSet<string>();
        var paare = 0;
        foreach (var zusatz in new[] { 0f, Anbauten.ArmZusatz(1), Anbauten.ArmZusatz(2) })
        {
            // wie im Spiel (Meereswelt.BootZeigen): Gelenk bei (0.2, -0.95, 0.15), das Armnetz auf seine Laenge gestreckt
            var strecke = new Vector3(0.12f, -0.85f - zusatz, 0);
            var runter = -strecke.Normalized();
            var quer = runter.Cross(Vector3.Back).Normalized();
            var arm = new Transform3D(new Basis(quer, runter * strecke.Length(), Vector3.Back), new Vector3(0.2f, -0.95f, 0.15f));
            var dabei = stuecke.Where(s => s.Teil != "langer_arm" || (zusatz > 0 && (s.Stufe == 1 || zusatz > 1f))).ToList();
            Transform3D Welt(Anbauten.Stueck s) => s.AmArm ? arm : Transform3D.Identity;
            foreach (var s in dabei.Where(s => !s.AmArm))
            {
                var tief = s.Ecken.Count(p => EiTiefe(p) > RumpfTiefe);
                if (tief > s.Ecken.Length * RumpfAnteil)
                {
                    funde.Add($"steckt im Rumpf: {Name(s)} zu {100 * tief / s.Ecken.Length} %");
                }
            }
            for (var i = 0; i < dabei.Count; i++)
            {
                for (var j = 0; j < dabei.Count; j++)
                {
                    var (a, b) = (dabei[i], dabei[j]);
                    if (i == j || (a.Teil == b.Teil && a.Stufe == b.Stufe))
                    {
                        continue;
                    }
                    paare++;
                    // Ecken von a in Koordinaten von b
                    var hin = (Welt(b) * b.Lage).AffineInverse() * Welt(a);
                    var tiefste = a.Ecken.Max(p => b.Tiefe(hin * p));
                    if (tiefste > Tiefe)
                    {
                        var (x, y) = string.CompareOrdinal(Name(a), Name(b)) < 0 ? (a, b) : (b, a);
                        funde.Add($"ineinander: {Name(x)} und {Name(y)}");
                    }
                }
            }
        }
        foreach (var f in funde)
        {
            GD.Print("ANBAU " + f);
        }
        GD.Print($"ANBAUTEN Grundkoerper {stuecke.Count} Paare {paare} (drei Armlaengen) Funde {funde.Count}{(alt ? " (Gegenprobe mit den alten Fehlern)" : "")}");
        return funde.Count;
    }

    private static string Name(Anbauten.Stueck s) => $"{s.Teil} Stufe {s.Stufe} {s.Form}{(s.AmArm ? " am Arm" : "")} bei {Mitte(s):0.00}";

    private static Vector3 Mitte(Anbauten.Stueck s) => s.Ecken.Aggregate(Vector3.Zero, (a, p) => a + p) / s.Ecken.Length;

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
