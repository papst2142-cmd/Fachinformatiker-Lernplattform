using Godot;

namespace Lichtleiter.Bau;

/// <summary>
/// Anbauten der 15 Ausbauteile am Boot (Weisung ARK-23, nach den Skizzen SS-12a Bild 1 bis 3, die Nico gelobt hat). Je Teil ein Netz fuer den Rumpf
/// (<c>anbau_&lt;kennung&gt;</c>, in Koordinaten des Boots), fuer manche eins fuer den Arm (<c>anbau_&lt;kennung&gt;_arm</c>, in Koordinaten des Arms) und je eins fuer
/// die zweite Stufe (<c>…_2</c>). Das Spiel schmilzt sie beim Start eines Abschnitts in die Netze von Rumpf und Arm, sie kosten keinen eigenen Zeichenaufruf.
/// Die Dateien von Rumpf, Arm und Schraube bleiben dabei unveraendert.
/// </summary>
public static class Anbauten
{
    private const string Grau = "#2a2f36", Tuerkis = "#3fe0f0", Gelb = "#f2c230", Rot = "#d23a2a", Silber = "#c8d0d6", Kupfer = "#c0703a", Orange = "#ff8a2a", Schwarz = "#1a1d22";

    public static IEnumerable<(string Name, Netz Netz)> Alle()
    {
        foreach (var k in new[] { "schnellflicker", "langer_arm", "breiter_schall", "weiter_schall", "schneller_schall", "starker_schall", "kraeftiger_motor", "isolierung",
            "laengerer_schutz", "reservebalken", "notflicken", "koeder", "grosser_knall", "magnetgreifer", "scharfe_schere" })
        {
            foreach (var stufe in new[] { 1, 2 })
            {
                var (rumpf, arm) = (new Netz(), new Netz());
                Bauen(k, stufe, rumpf, arm);
                var name = "anbau_" + k + (stufe == 2 ? "_2" : "");
                if (rumpf.Dreiecke > 0)
                {
                    yield return (name, rumpf);
                }
                if (arm.Dreiecke > 0)
                {
                    yield return (name + "_arm", arm);
                }
            }
        }
    }

    // ---------- Grundformen wie in der Skizze (Godot-Grundkoerper sind mittig, die eigenen Formen nicht) ----------

    private static Basis Dreh(Vector3 grad) => Basis.FromEuler(new Vector3(Mathf.DegToRad(grad.X), Mathf.DegToRad(grad.Y), Mathf.DegToRad(grad.Z)));

    /// <summary>Zylinder oder Kegel, mittig um <paramref name="p"/>, Achse nach oben, gedreht um <paramref name="grad"/>.</summary>
    private static void Zyl(Netz n, Vector3 p, float oben, float unten, float hoch, string farbe, Vector3 grad = default, int seiten = 8, float leuchtet = 0)
    {
        n.Mit(farbe, leuchtet).Lage = new Transform3D(Dreh(grad), p) * new Transform3D(Basis.Identity, new Vector3(0, -hoch / 2, 0));
        var von = n.EckenZahl;
        n.Saeule(seiten, unten, Mathf.Max(oben, 0.001f), hoch);
        Merken(n, von, "Zylinder", l =>
        {
            var rho = new Vector2(l.X, l.Z).Length();
            return Mathf.Min(Mathf.Min(l.Y, hoch - l.Y), Mathf.Lerp(unten, oben, Mathf.Clamp(l.Y / hoch, 0, 1)) - rho);
        });
    }

    private static void Kugel(Netz n, Vector3 p, float r, string farbe, float leuchtet = 0, Vector3? form = null)
    {
        n.Mit(farbe, leuchtet).Lage = new Transform3D(Basis.FromScale(form ?? Vector3.One), p);
        var von = n.EckenZahl;
        n.Kugel(r, 0);
        Merken(n, von, "Kugel", l => r - l.Length());
    }

    /// <summary>Ring wie Godots Torus: liegt flach, Achse nach oben, dann gedreht.</summary>
    private static void Ring(Netz n, Vector3 p, float r, float dick, string farbe, Vector3 grad = default, float leuchtet = 0, int seiten = 12, Vector3? form = null)
    {
        n.Mit(farbe, leuchtet).Lage = new Transform3D(Dreh(grad) * Basis.FromScale(form ?? Vector3.One) * new Basis(Vector3.Back, Mathf.Pi / 2), p);
        var von = n.EckenZahl;
        n.Reif(r, dick, seiten, 4);
        Merken(n, von, "Ring", l => dick - new Vector2(new Vector2(l.Y, l.Z).Length() - r, l.X).Length());
    }

    private static void Box(Netz n, Vector3 p, Vector3 g, string farbe, Vector3 grad = default, float leuchtet = 0)
    {
        n.Mit(farbe, leuchtet).Lage = new Transform3D(Dreh(grad), p);
        var von = n.EckenZahl;
        n.Kasten(g.X, g.Y, g.Z);
        Merken(n, von, "Kasten", l => Mathf.Min(Mathf.Min((g.X / 2) - Mathf.Abs(l.X), (g.Y / 2) - Mathf.Abs(l.Y)), (g.Z / 2) - Mathf.Abs(l.Z)));
    }

    /// <summary>Dreieckige Platte wie Godots Prisma: Spitze oben in der Mitte, Dicke nach vorn.</summary>
    private static void Prisma(Netz n, Vector3 p, Vector3 g, string farbe, Vector3 grad = default, float leuchtet = 0)
    {
        n.Mit(farbe, leuchtet).Lage = new Transform3D(Dreh(grad), p);
        var von = n.EckenZahl;
        var (x, y, z) = (g.X / 2, g.Y / 2, g.Z / 2);
        Vector3 A(float s) => new(-x, -y, s * z);
        Vector3 B(float s) => new(x, -y, s * z);
        Vector3 C(float s) => new(0, y, s * z);
        var innen = Vector3.Zero;
        n.Dreieck(A(1), B(1), C(1), innen);
        n.Dreieck(A(-1), B(-1), C(-1), innen);
        n.Viereck(A(1), B(1), B(-1), A(-1), innen);
        n.Viereck(B(1), C(1), C(-1), B(-1), innen);
        n.Viereck(C(1), A(1), A(-1), C(-1), innen);
        Merken(n, von, "Prisma", l => Mathf.Min(Mathf.Min(z - Mathf.Abs(l.Z), Mathf.Min(l.Y + y, y - l.Y)), (x * (y - l.Y) / (2 * y)) - Mathf.Abs(l.X)));
    }

    private static Vector3 V(float x, float y, float z) => new(x, y, z);

    // ---------- die Teile ----------

    // ---------- Aufnahme fuer die Pruefung der Anbauten (AnbauPruefung, Weisung ARK-48 Punkt 3) ----------

    /// <summary>Ein Grundkoerper eines Anbaus: Lage im Netz, wie tief ein Punkt (in seinen eigenen Koordinaten) in ihm steckt (positiv = innen), seine Ecken.</summary>
    internal sealed record Stueck(string Teil, int Stufe, bool AmArm, string Form, Transform3D Lage, Func<Vector3, float> Tiefe, Vector3[] Ecken);

    /// <summary>Nur waehrend der Pruefung gesetzt: hier landet jeder Grundkoerper.</summary>
    internal static List<Stueck>? Aufnahme;

    private static (string Teil, int Stufe, Netz Arm) _gerade;

    private static void Merken(Netz n, int von, string form, Func<Vector3, float> tiefe)
    {
        if (Aufnahme is null)
        {
            return;
        }
        var ecken = Enumerable.Range(von, n.EckenZahl - von).Select(n.Ecke).Distinct().ToArray();
        Aufnahme.Add(new Stueck(_gerade.Teil, _gerade.Stufe, ReferenceEquals(n, _gerade.Arm), form, n.Lage, tiefe, ecken));
    }

    /// <summary>Gegenprobe der Pruefung: baut die zwei Fehler, die Nico mit Testprogramm 13 sah (ARK-48 3a und 3b), wieder ein.</summary>
    internal static bool AlteFehler;

    private static void Bauen(string k, int stufe, Netz b, Netz a)
    {
        _gerade = (k, stufe, a);
        if (stufe == 2)
        {
            Zweite(k, b, a);
            return;
        }
        switch (k)
        {
            case "schnellflicker":
                // rote Gasflasche am Bauch, Schlauch zur Klaue, gluehende Schweissduese mit Funken an der Klaue
                Zyl(b, V(0.42f, -1.05f, 0.62f), 0.11f, 0.11f, 0.5f, Rot, V(0, 0, 10));
                Zyl(b, V(0.38f, -0.77f, 0.62f), 0.05f, 0.05f, 0.1f, Grau, default, 6);
                Zyl(a, V(0.02f, -0.5f, 0.06f), 0.025f, 0.025f, 0.6f, Schwarz, V(0, 0, 8), 4);
                Kugel(a, V(0, -0.8f, 0.08f), 0.11f, Orange, 0.9f);
                for (var i = 0; i < 5; i++)
                {
                    Kugel(a, V(0.12f * Mathf.Cos(i * 1.3f), -0.86f - (0.05f * i), (0.12f * Mathf.Sin(i * 1.3f)) + 0.12f), 0.03f, Gelb, 1f);
                }
                break;
            case "langer_arm":
                // dickes gelbes Teleskop mit vier grauen Baendern wie in der Skizze: der Arm haengt 0,9 tiefer (Spiel: Meereswelt.ArmZusatz),
                // das Spiel streckt das Armnetz auf seine Laenge, darum sind die Hoehen hier durch diese Laenge geteilt
                Teleskop(a, 0, LangerArmTeil(1), 0.14f, 4, ArmLaenge(1));
                Kugel(a, V(0, 0, 0), 0.2f, Grau, 0, V(1, 1 / ArmLaenge(1), 1));
                Box(b, V(0.2f, -0.86f, 0.15f), V(0.36f, 0.16f, 0.36f), Gelb);
                break;
            case "breiter_schall":
                // breiter Schalltrichter um die Kuppel mit tuerkisem Rand
                Zyl(b, V(1.0f, 0f, 0), 1.02f, 0.84f, 0.32f, Grau, V(0, 0, -90), 14);
                Ring(b, V(1.17f, 0f, 0), 0.98f, 0.045f, Tuerkis, V(0, 0, 90), 1f, 16);
                break;
            case "weiter_schall":
                // lange Schallroehre ueber dem Boot nach vorn
                Zyl(b, V(0.95f, 1.05f, 0), 0.05f, 0.05f, 1.7f, Grau, V(0, 0, -90), 6);
                Box(b, V(0.25f, 0.98f, 0), V(0.25f, 0.12f, 0.12f), Grau);
                Zyl(b, V(1.86f, 1.05f, 0), 0.13f, 0.05f, 0.16f, Grau, V(0, 0, -90), 8);
                Ring(b, V(1.93f, 1.05f, 0), 0.11f, 0.028f, Tuerkis, V(0, 0, 90), 1f);
                break;
            case "schneller_schall":
                // grosse Radarschuessel auf dem Turm, nach hinten geneigt, oben ein Licht (das Spiel laesst es blinken)
                Zyl(b, V(-0.35f, 1.36f, 0), 0.04f, 0.04f, 0.32f, Grau, default, 6);
                Zyl(b, V(-0.37f, 1.58f, 0.04f), 0.44f, 0.08f, 0.13f, Silber, V(35, 0, -25), 12);
                Kugel(b, V(-0.3f, 1.74f, 0), 0.08f, Tuerkis, 1f);
                break;
            case "starker_schall":
                // zwei Lautsprecher an den Flanken
                foreach (var z in new[] { 0.86f, -0.86f })
                {
                    Zyl(b, V(0.35f, -0.1f, z), 0.26f, 0.3f, 0.12f, Grau, V(90, 0, 0), 10);
                    Ring(b, V(0.35f, -0.1f, z * 1.08f), 0.18f, 0.03f, Tuerkis, V(90, 0, 0), 1f);
                    Kugel(b, V(0.35f, -0.1f, z * 1.07f), 0.08f, Tuerkis, 1f);
                }
                break;
            case "kraeftiger_motor":
                // zwei Antriebsgondeln unten mit orangem Duesenring, dazu ein Duesenring um die Schraube
                foreach (var z in new[] { 0.78f, -0.78f })
                {
                    Gondel(b, -0.62f, z, 0.2f);
                }
                Ring(b, V(-1.62f, 0, 0), 0.64f, 0.05f, Orange, V(0, 0, 90), 0.6f, 14);
                break;
            case "isolierung":
                // gelbe Gummiringe am Heck, Blitzableiter auf der Flosse
                Zyl(b, V(-1.35f, 1.2f, 0), 0.03f, 0.03f, 0.75f, Silber, V(0, 0, 30), 6);
                Kugel(b, V(-1.53f, 1.53f, 0), 0.08f, Silber);
                foreach (var x in new[] { -1.12f, -0.98f })
                {
                    Ring(b, V(x, 0, 0), 0.64f + ((x + 1.12f) * 0.5f), 0.06f, Gelb, V(0, 0, 90), 0, 14);
                }
                break;
            case "laengerer_schutz":
                // Schutzbuegel vor der Kuppel
                foreach (var y in new[] { 0.45f, -0.35f })
                {
                    Ring(b, V(1.05f, y, 0), 0.62f, 0.035f, Silber, V(90, 0, 0), 0, 12, V(0.75f, 1, 1));
                }
                // die Streben sitzen genau auf den Buegeln (Buegel: Mitte x 1,05, Halbachse vorn 0,62 x 0,75)
                foreach (var z in new[] { 0.55f, -0.55f })
                {
                    Zyl(b, V(1.05f + (0.465f * MathF.Sqrt(1f - (z * z / (0.62f * 0.62f)))), 0.05f, z), 0.035f, 0.035f, 0.85f, Silber, default, 6);
                }
                break;
            case "reservebalken":
                // Akku hinter dem Turm mit einem leuchtenden Balken wie in der Signal-Anzeige
                Akku(b, 0.82f, 0.3f);
                break;
            case "notflicken":
                // Kabelrolle unter dem Bauch
                Rolle(b, -0.55f);
                break;
            case "koeder":
                // Angel am Heck mit leuchtendem Koederfisch
                Angel(b, 0.3f);
                break;
            case "grosser_knall":
                // Kupferspule am Arm, rote Sprengkiste mit Blitz an der Flanke
                for (var i = 0; i < 5; i++)
                {
                    Ring(a, V(0.04f - (i * 0.008f), -0.14f - (i * 0.07f), 0), 0.16f, 0.045f, Kupfer, default, 0.2f, 10);
                }
                Kiste(b, 0.5f, -0.96f, 0.6f);
                break;
            case "magnetgreifer":
                // roter Hufeisenmagnet an der Klaue
                Magnet(a, 0.28f, -0.9f);
                break;
            case "scharfe_schere":
                // gezacktes Schneidblatt vorn unten
                Blatt(b, -0.8f);
                break;
        }
    }

    /// <summary>Die zweite Stufe: der Anbau waechst sichtbar (zweite Gondel, zweiter Akku, noch ein Armstueck …).</summary>
    private static void Zweite(string k, Netz b, Netz a)
    {
        switch (k)
        {
            case "schnellflicker":
                Zyl(b, V(0.1f, -1.05f, 0.64f), 0.1f, 0.1f, 0.46f, Rot, V(0, 0, -10));
                Zyl(b, V(0.12f, -0.8f, 0.64f), 0.045f, 0.045f, 0.1f, Grau, default, 6);
                Kugel(a, V(-0.06f, -0.74f, 0.1f), 0.07f, Orange, 0.9f);
                break;
            case "langer_arm":
                // zweites, duenneres Teleskopstueck unter dem ersten mit eigenem Gelenk: der Arm haengt 1,6 tiefer
                Teleskop(a, LangerArmTeil(1), LangerArmTeil(2), 0.11f, 3, ArmLaenge(2));
                Kugel(a, V(0, -LangerArmTeil(1), 0), 0.16f, Grau, 0, V(1, 1 / ArmLaenge(2), 1));
                break;
            case "breiter_schall":
                Ring(b, V(1.32f, 0f, 0), 1.08f, 0.04f, Tuerkis, V(0, 0, 90), 1f, 16);
                // als Ring, nicht als Scheibe: die Kuppel bleibt frei
                Ring(b, V(1.25f, 0f, 0), 1.05f, 0.07f, Grau, V(0, 0, 90), 0f, 16);
                break;
            case "weiter_schall":
                Zyl(b, V(1.0f, 1.25f, 0), 0.04f, 0.04f, 1.5f, Grau, V(0, 0, -90), 6);
                Zyl(b, V(1.8f, 1.25f, 0), 0.11f, 0.04f, 0.14f, Grau, V(0, 0, -90), 8);
                Ring(b, V(1.86f, 1.25f, 0), 0.09f, 0.025f, Tuerkis, V(0, 0, 90), 1f);
                Box(b, V(0.3f, 1.16f, 0), V(0.1f, 0.2f, 0.1f), Grau);
                break;
            case "schneller_schall":
                // zweite, gleich grosse Schuessel vorn am Turm, nach vorn geneigt: zwei Schuesseln Ruecken an Ruecken
                Zyl(b, V(0.12f, 1.36f, 0), 0.04f, 0.04f, 0.32f, Grau, default, 6);
                Zyl(b, V(0.14f, 1.58f, 0.04f), 0.44f, 0.08f, 0.13f, Silber, V(35, 0, 25), 12);
                Kugel(b, V(0.07f, 1.74f, 0), 0.08f, Tuerkis, 1f);
                break;
            case "starker_schall":
                foreach (var z in new[] { 0.86f, -0.86f })
                {
                    Zyl(b, V(-0.2f, 0.25f, z * 0.92f), 0.18f, 0.21f, 0.1f, Grau, V(90, 0, 0), 10);
                    Ring(b, V(-0.2f, 0.25f, z * 1.0f), 0.13f, 0.025f, Tuerkis, V(90, 0, 0), 1f);
                }
                break;
            case "kraeftiger_motor":
                foreach (var z in new[] { 0.66f, -0.66f })
                {
                    Gondel(b, 0.55f, z, 0.16f);
                }
                break;
            case "isolierung":
                Ring(b, V(-0.84f, 0, 0), 0.8f, 0.055f, Gelb, V(0, 0, 90), 0, 14);
                Zyl(b, V(-0.6f, 1.55f, 0), 0.025f, 0.025f, 0.55f, Silber, V(0, 0, 18), 6);
                Kugel(b, V(-0.68f, 1.8f, 0), 0.06f, Silber);
                break;
            case "laengerer_schutz":
                // dritter Buegel in der Mitte und zwei Streben mehr, alle auf denselben Buegeln
                Ring(b, V(1.05f, 0.05f, 0), 0.62f, 0.035f, Silber, V(90, 0, 0), 0, 12, V(0.75f, 1, 1));
                foreach (var z in new[] { 0.3f, -0.3f })
                {
                    Zyl(b, V(1.05f + (0.465f * MathF.Sqrt(1f - (z * z / (0.62f * 0.62f)))), 0.05f, z), 0.035f, 0.035f, 0.85f, Silber, default, 6);
                }
                break;
            case "reservebalken":
                Akku(b, 1.12f, 0.26f);
                break;
            case "notflicken":
                Rolle(b, 0.15f);
                break;
            case "koeder":
                Angel(b, -0.3f);
                break;
            case "grosser_knall":
                // zweite Sprengkiste neben der ersten, weiter hinten (beide zur Kamera hin), die Spule waechst nach unten weiter
                Kiste(b, -0.2f, -0.96f, 0.6f);
                for (var i = 0; i < 4; i++)
                {
                    Ring(a, V(0.06f, -0.5f - (i * 0.07f), 0), 0.16f, 0.045f, Kupfer, default, 0.2f, 10);
                }
                break;
            case "magnetgreifer":
                // zweiter, groesserer Hufeisenmagnet um den ersten: zwei Boegen uebereinander
                Magnet(a, 0.42f, -0.88f);
                break;
            case "scharfe_schere":
                Blatt(b, 0.75f);
                break;
        }
    }

    private static void Gondel(Netz b, float y, float z, float r)
    {
        Zyl(b, V(-0.75f, y, z), r, r, 0.9f, Grau, V(0, 0, 90), 8);
        Zyl(b, V(-0.28f, y, z), r * 0.5f, r, 0.12f, Grau, V(0, 0, 90), 8);
        Ring(b, V(-1.22f, y, z), r * 0.85f, 0.04f, Orange, V(0, 0, 90), 0.9f);
    }

    private static void Akku(Netz b, float y, float hoch)
    {
        Box(b, V(-0.95f, y, 0), V(0.45f, hoch, 0.55f), Grau, V(0, 0, -18));
        Box(b, V(-0.92f, y + 0.04f, 0.28f), V(0.3f, hoch * 0.4f, 0.02f), Tuerkis, V(0, 0, -18), 1f);
    }

    private static void Rolle(Netz b, float x)
    {
        Zyl(b, V(x, -1.28f, 0.1f), 0.22f, 0.22f, 0.5f, Tuerkis, V(90, 0, 0), 10, 0.6f);
        foreach (var z in new[] { 0.37f, -0.17f })
        {
            Ring(b, V(x, -1.28f, z), 0.26f, 0.04f, Schwarz, V(90, 0, 0));
        }
        Box(b, V(x, -1.02f, 0.1f), V(0.1f, 0.22f, 0.1f), Grau);
    }

    private static void Angel(Netz b, float z)
    {
        Zyl(b, V(-1.5f, -0.7f, z), 0.02f, 0.02f, 1.1f, Grau, V(0, 0, -40), 5);
        Zyl(b, V(-1.85f, -1.35f, z), 0.008f, 0.008f, 0.7f, Silber, default, 4);
        Kugel(b, V(-1.85f, -1.72f, z), 0.12f, Orange, 0.9f, V(1.4f, 1, 1));
        Prisma(b, V(-1.99f, -1.72f, z), V(0.12f, 0.14f, 0.04f), Orange, V(0, 0, 90), 0.9f);
    }

    private static void Kiste(Netz b, float x, float y, float z)
    {
        Box(b, V(x, y, z), V(0.62f, 0.32f, 0.16f), Rot);
        Prisma(b, V(x, y, z + (0.09f * Mathf.Sign(z))), V(0.16f, 0.26f, 0.02f), Gelb, V(0, 0, 15), 0.8f);
    }

    /// <summary>Wie weit der Arm mit Langem Arm tiefer haengt (Skizze SS-12a: 0,9 und 1,6); dieselben Zahlen nutzt das Spiel.</summary>
    public static float ArmZusatz(int stufe) => stufe switch { 1 => 0.9f, 2 => 1.6f, _ => 0f };

    /// <summary>Laenge des Arms in Ruhe (vom Gelenk 0,12 nach vorn, 0,85 plus Zusatz nach unten): um sie streckt das Spiel das Armnetz.</summary>
    private static float ArmLaenge(int stufe) => new Vector2(0.12f, 0.85f + ArmZusatz(stufe)).Length();

    /// <summary>Bis wohin das Teleskop reicht, im Armnetz (0 = Gelenk, 1 = Klauenspitze).</summary>
    private static float LangerArmTeil(int stufe) => ArmZusatz(stufe) / ArmLaenge(stufe);

    /// <summary>Gelbes Teleskoprohr von <paramref name="von"/> bis <paramref name="bis"/> im Armnetz, mit grauen Baendern, deren Dicke die Streckung ausgleicht.</summary>
    private static void Teleskop(Netz a, float von, float bis, float r, int baender, float laenge)
    {
        Zyl(a, V(0.03f, -(von + bis) / 2, 0), r, r, bis - von, Gelb);
        for (var i = 0; i < baender; i++)
        {
            Box(a, V(0.03f, -von - ((bis - von) * (i + 0.6f) / (baender + 0.2f)), 0), V(r * 2.3f, 0.07f / laenge, r * 2.3f), Grau, V(0, 45, 0));
        }
    }

    private static void Magnet(Netz a, float r, float y)
    {
        // Hufeisen: ein halber Ring nach unten offen, silberne Pole an den Enden
        a.Mit(Rot).Lage = new Transform3D(new Basis(Vector3.Up, Mathf.Pi / 2), V(0, y + 0.02f, 0));
        var von = a.EckenZahl;
        a.Reif(r, 0.08f, 12, 4, 180, 360);
        Merken(a, von, "Hufeisen", l => Mathf.Atan2(l.Z, l.Y) > 0.01f ? -1f : 0.08f - new Vector2(new Vector2(l.Y, l.Z).Length() - r, l.X).Length());
        foreach (var x in new[] { -r, r })
        {
            Box(a, V(x, y - 0.1f, 0), V(0.16f, 0.17f, 0.16f), Silber);
        }
    }

    private static void Blatt(Netz b, float y)
    {
        Prisma(b, V(1.55f, y, 0), V(0.5f, 0.75f, 0.06f), Silber, V(0, 0, -90));
        for (var i = 0; i < 5; i++)
        {
            Prisma(b, V(1.32f + (i * 0.1f), y + (y < 0 ? 0.2f : -0.2f), 0), V(0.09f, 0.12f, 0.06f), Silber, y < 0 ? default : V(0, 0, 180));
        }
        Box(b, V(1.2f, y, 0), V(0.25f, 0.1f, 0.1f), Grau);
    }
}
