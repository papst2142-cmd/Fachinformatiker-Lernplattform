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
                if (MitTeleskopFassung.Contains(k))
                {
                    var lang = new Netz();
                    Bauen(k, stufe, new Netz(), lang, true);
                    yield return (name + "_lang_arm", lang);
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
    internal sealed record Stueck(string Teil, int Stufe, bool AmArm, string Form, Transform3D Lage, Func<Vector3, float> Tiefe, Vector3[] Ecken, bool? Lang = null);

    /// <summary>Nur waehrend der Pruefung gesetzt: hier landet jeder Grundkoerper.</summary>
    internal static List<Stueck>? Aufnahme;

    private static (string Teil, int Stufe, Netz Arm, bool Lang) _gerade;

    /// <summary>
    /// Teile, deren Stuecke am Arm mit Langem Arm anders sitzen (eigene Fassung <c>anbau_&lt;teil&gt;_lang_arm</c>, das Spiel nimmt sie, wenn der Lange Arm
    /// dabei ist): die Spule des Grossen Knalls muss dann um das dicke Teleskop passen, ohne Teleskop saesse sie lose um den duennen Arm.
    /// </summary>
    internal static readonly string[] MitTeleskopFassung = ["grosser_knall", "schnellflicker"];

    private static void Merken(Netz n, int von, string form, Func<Vector3, float> tiefe)
    {
        if (Aufnahme is null)
        {
            return;
        }
        // Ecken und Punkte auf den Dreiecksflaechen (Raster mit Schritt 1/4): duenne Teile wie flache Schuesseln schneiden sich sonst an Kanten
        // und Flaechen, ohne dass eine Ecke im anderen Teil liegt
        var punkte = new List<Vector3>();
        for (var i = von; i + 2 < n.EckenZahl; i += 3)
        {
            var (e0, e1, e2) = (n.Ecke(i), n.Ecke(i + 1), n.Ecke(i + 2));
            for (var u = 0; u <= 4; u++)
            {
                for (var v = 0; u + v <= 4; v++)
                {
                    punkte.Add(e0 + ((e1 - e0) * (u / 4f)) + ((e2 - e0) * (v / 4f)));
                }
            }
        }
        var ecken = punkte.Distinct().ToArray();
        var amArm = ReferenceEquals(n, _gerade.Arm);
        if (_gerade.Lang && !amArm)
        {
            return;
        }
        // Lang: true = nur mit Langem Arm im Spiel, false = nur ohne, null = immer
        bool? lang = _gerade.Lang ? true : amArm && MitTeleskopFassung.Contains(_gerade.Teil) ? false : null;
        Aufnahme.Add(new Stueck(_gerade.Teil, _gerade.Stufe, amArm, form, n.Lage, tiefe, ecken, lang));
    }

    /// <summary>Gegenprobe der Pruefung: baut die zwei Fehler, die Nico mit Testprogramm 13 sah (ARK-48 3a und 3b), wieder ein.</summary>
    internal static bool AlteFehler;

    private static void Bauen(string k, int stufe, Netz b, Netz a, bool lang = false)
    {
        _gerade = (k, stufe, a, lang);
        if (stufe == 2)
        {
            Zweite(k, b, a);
            return;
        }
        switch (k)
        {
            case "schnellflicker":
                // rote Gasflasche am Bauch, Schlauch zur Klaue, gluehende Schweissduese mit Funken an der Klaue
                // aussen neben der Kufe an der Flanke (vorher z 0,62 und tiefer: ging durch Kufe und Sprengkiste), Ventil unten
                Zyl(b, V(0.42f, -0.66f, 0.8f), 0.11f, 0.11f, 0.5f, Rot, V(0, 0, 10));
                Zyl(b, V(0.47f, -0.95f, 0.8f), 0.05f, 0.05f, 0.1f, Grau, default, 6);
                // mit Langem Arm aussen am Teleskop entlang (Halbmesser 0,14), sonst am duennen Arm
                Zyl(a, V(0.02f, -0.5f, _gerade.Lang ? 0.2f : 0.06f), 0.025f, 0.025f, 0.6f, Schwarz, V(0, 0, 8), 4);
                Kugel(a, V(0, -0.8f, 0.08f), 0.11f, Orange, 0.9f);
                for (var i = 0; i < 5; i++)
                {
                    Kugel(a, V(0.12f * Mathf.Cos(i * 1.3f), -0.86f - (0.05f * i), (0.12f * Mathf.Sin(i * 1.3f)) + 0.12f), 0.03f, Gelb, 1f);
                }
                break;
            case "langer_arm":
                // dickes gelbes Teleskop mit vier grauen Baendern wie in der Skizze: der Arm haengt 0,9 tiefer (Spiel: Meereswelt.ArmZusatz),
                // das Spiel streckt das Armnetz auf seine Laenge, darum sind die Hoehen hier durch diese Laenge geteilt
                Teleskop(a, 0, Oberarm(ArmZusatz(1), 1), 0.14f, 4, 1);
                Kugel(a, V(0, 0, 0), 0.2f, Grau, 0, V(1, Oberarm(1, 1) * -1, 1));
                Box(b, V(0.2f, -0.86f, 0.15f), V(0.36f, 0.16f, 0.36f), Gelb);
                break;
            case "breiter_schall":
                // breiter Schalltrichter um die Kuppel mit tuerkisem Rand
                // offen wie ein Trichter: Buegel des Laengeren Schutzes und Schneidblatt gehen durch die Oeffnung (als Kegel mit Deckel stachen sie hindurch)
                Trichter(b, 1.0f, 0.84f, 1.02f, 0.32f, 0.06f);
                Ring(b, V(1.17f, 0f, 0), 0.98f, 0.045f, Tuerkis, V(0, 0, 90), 1f, 16);
                break;
            case "weiter_schall":
                // lange Schallroehre ueber dem Boot nach vorn
                // hoch genug, dass sie ueber den Ringen des Breiten Schalls Stufe 2 bleibt (vorher y 1,05: ging durch den Ring)
                Zyl(b, V(0.95f, 1.19f, 0), 0.05f, 0.05f, 1.7f, Grau, V(0, 0, -90), 6);
                Box(b, V(0.42f, 1.12f, 0), V(0.2f, 0.12f, 0.12f), Grau);
                Zyl(b, V(1.86f, 1.19f, 0), 0.13f, 0.05f, 0.16f, Grau, V(0, 0, -90), 8);
                Ring(b, V(1.93f, 1.19f, 0), 0.11f, 0.028f, Tuerkis, V(0, 0, 90), 1f);
                break;
            case "schneller_schall":
                // grosse Radarschuessel oben auf dem Sehrohr, nach hinten geneigt, oben ein Licht (vorher auf dem Turm: das Sehrohr ging mitten durch die
                // Schuessel; ARK-48 Punkt 3)
                if (AlteFehler)
                {
                    // bis Testprogramm 13 auf dem Turm (fuer die Gegenprobe)
                    Zyl(b, V(-0.35f, 1.36f, 0), 0.04f, 0.04f, 0.32f, Grau, default, 6);
                    Zyl(b, V(-0.37f, 1.58f, 0.04f), 0.44f, 0.08f, 0.13f, Silber, V(35, 0, -25), 12);
                    Kugel(b, V(-0.3f, 1.74f, 0), 0.08f, Tuerkis, 1f);
                    break;
                }
                // Kragen oben auf der Spitze des Sehrohrs (1,95), traegt die Schuessel
                Zyl(b, V(-0.25f, 2.0f, 0), 0.07f, 0.07f, 0.1f, Grau, default, 6);
                Schuessel(b, 1f);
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
                // liegt aussen auf dem Schutzring der Schraube (aussen 0,62)
                Ring(b, V(-1.62f, 0, 0), 0.67f, 0.05f, Orange, V(0, 0, 90), 0.6f, 14);
                break;
            case "isolierung":
                // gelbe Gummiringe am Heck, Blitzableiter auf der Flosse
                Zyl(b, V(-1.35f, 1.2f, 0), 0.03f, 0.03f, 0.75f, Silber, V(0, 0, 30), 6);
                Kugel(b, V(-1.53f, 1.53f, 0), 0.08f, Silber);
                // ganz hinten am Rumpf, hinter den Motorgondeln (vorher bei x -1,12 und -0,98 gingen die Gondeln durch die Ringe)
                Gummiring(b, -1.34f, 0.06f);
                Gummiring(b, -1.27f, 0.06f);
                break;
            case "laengerer_schutz":
                // Schutzbuegel vor der Kuppel: liegen waagerecht um die Kuppel, die Streben stehen darauf (bis Testprogramm 13 standen die Buegel
                // senkrecht, gingen durch Glas und Trichter, die Streben trafen sie nicht; ARK-48 Punkt 3)
                // Jeder Buegel ist ein halber Bogen von Rahmen zu Rahmen um die Kuppel; Streben gehen vom unteren ueber den mittleren Buegel (Platz der
                // zweiten Stufe) zum oberen und folgen dabei der Kuppel, ohne sie zu beruehren
                Buegel(b, 0.45f);
                Buegel(b, -0.35f);
                Streben(b, 0.55f);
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
                Spule(a, 1, _gerade.Lang);
                Kiste(b, 0.55f, -0.72f, 0.55f);
                break;
            case "magnetgreifer":
                // roter Hufeisenmagnet an der Klaue
                Magnet(a, 0.28f, -0.9f);
                break;
            case "scharfe_schere":
                // gezacktes Schneidblatt vorn unten
                Blatt(b, -0.88f);
                break;
        }
    }

    /// <summary>Die zweite Stufe: der Anbau waechst sichtbar (zweite Gondel, zweiter Akku, noch ein Armstueck …).</summary>
    private static void Zweite(string k, Netz b, Netz a)
    {
        switch (k)
        {
            case "schnellflicker":
                Zyl(b, V(0.08f, -0.66f, 0.8f), 0.1f, 0.1f, 0.46f, Rot, V(0, 0, -10));
                Zyl(b, V(0.04f, -0.93f, 0.8f), 0.045f, 0.045f, 0.1f, Grau, default, 6);
                Kugel(a, V(-0.19f, -0.72f, 0.2f), 0.07f, Orange, 0.9f);
                break;
            case "langer_arm":
                // zweites, duenneres Teleskopstueck unter dem ersten mit eigenem Gelenk: der Arm haengt 1,6 tiefer
                // beginnt, wo das erste Stueck endet (beide Netze werden mit derselben Laenge gestreckt)
                Teleskop(a, Oberarm(ArmZusatz(1), 1), Oberarm(ArmZusatz(2), 2), 0.11f, 3, 2);
                Kugel(a, V(0, Oberarm(ArmZusatz(1), 1), 0), 0.16f, Grau, 0, V(1, Oberarm(1, 2) * -1, 1));
                break;
            case "breiter_schall":
                Ring(b, V(1.32f, 0f, 0), 1.08f, 0.04f, Tuerkis, V(0, 0, 90), 1f, 16);
                // als Ring, nicht als Scheibe: die Kuppel bleibt frei
                Ring(b, V(1.25f, 0f, 0), 1.05f, 0.07f, Grau, V(0, 0, 90), 0f, 16);
                break;
            case "weiter_schall":
                Zyl(b, V(0.9f, 1.37f, 0), 0.04f, 0.04f, 1.8f, Grau, V(0, 0, -90), 6);
                Zyl(b, V(1.8f, 1.37f, 0), 0.11f, 0.04f, 0.14f, Grau, V(0, 0, -90), 8);
                Ring(b, V(1.86f, 1.37f, 0), 0.09f, 0.025f, Tuerkis, V(0, 0, 90), 1f);
                Box(b, V(0.02f, 1.3f, 0), V(0.1f, 0.2f, 0.1f), Grau);
                break;
            case "schneller_schall":
                if (AlteFehler)
                {
                    // bis Testprogramm 13: zweite Schuessel vorn am Turm, beide schnitten sich (ARK-48 Punkt 3b)
                    Zyl(b, V(0.12f, 1.36f, 0), 0.04f, 0.04f, 0.32f, Grau, default, 6);
                    Zyl(b, V(0.14f, 1.58f, 0.04f), 0.44f, 0.08f, 0.13f, Silber, V(35, 0, 25), 12);
                    Kugel(b, V(0.07f, 1.74f, 0), 0.08f, Tuerkis, 1f);
                    break;
                }
                // Nico (ARK-48): aus zwei kleinen eine grosse. Die Schuessel der ersten Stufe, 1,4-fach um ihren Fuss vergroessert: die kleine liegt ganz darin
                // (Halbmesser ueberall groesser), auf demselben Mast; das Licht an derselben Stelle, groesser
                Zyl(b, V(-0.25f, 2.0f, 0), 0.09f, 0.09f, 0.14f, Grau, default, 6);
                Schuessel(b, 1.4f);
                break;
            case "starker_schall":
                foreach (var z in new[] { 0.86f, -0.86f })
                {
                    // sitzt AUF der Flanke (Rumpf dort bei z 0,88), nicht halb darin wie bis Testprogramm 13 (ARK-48 Punkt 3a)
                    var (zl, zr) = AlteFehler ? (z * 0.92f, z) : (z * 1.05f, z * 1.11f);
                    Zyl(b, V(-0.2f, 0.25f, zl), 0.18f, 0.21f, 0.1f, Grau, V(90, 0, 0), 10);
                    Ring(b, V(-0.2f, 0.25f, zr), 0.13f, 0.025f, Tuerkis, V(90, 0, 0), 1f);
                }
                break;
            case "kraeftiger_motor":
                foreach (var z in new[] { 0.72f, -0.72f })
                {
                    Gondel(b, 0.55f, z, 0.16f);
                }
                break;
            case "isolierung":
                Gummiring(b, -1.2f, 0.055f);
                // zweiter Blitzableiter hinter dem ersten auf der Flosse (vorher auf dem Turm: ging durch den Akku)
                Zyl(b, V(-1.5375f, 1.138f, 0), 0.025f, 0.025f, 0.55f, Silber, V(0, 0, 30), 6);
                Kugel(b, V(-1.675f, 1.376f, 0), 0.06f, Silber);
                break;
            case "laengerer_schutz":
                // dritter Buegel in der Mitte (dort laufen die Streben schon hindurch) und zwei Streben mehr
                Buegel(b, 0.05f);
                Streben(b, 0.25f);
                break;
            case "reservebalken":
                Akku(b, 1.12f, 0.26f);
                break;
            case "notflicken":
                // mehr Kabel auf derselben Rolle: dicker, die erste liegt ganz darin (vorher zweite Rolle bei x 0,15: der Arm ging hindurch)
                Rolle(b, -0.55f, 2);
                break;
            case "koeder":
                Angel(b, -0.3f);
                break;
            case "grosser_knall":
                // zweite Sprengkiste neben der ersten, weiter hinten (beide zur Kamera hin), die Spule bekommt eine zweite, dickere Lage
                Kiste(b, 0.08f, -0.72f, 0.55f);
                Spule(a, 2, _gerade.Lang);
                break;
            case "magnetgreifer":
                // zweiter, groesserer Hufeisenmagnet um den ersten: zwei Boegen uebereinander
                Magnet(a, 0.5f, -0.95f);
                break;
            case "scharfe_schere":
                Blatt(b, 0.83f);
                break;
        }
    }

    /// <summary>
    /// Gelber Gummiring eng um den Rumpf bei <paramref name="x"/> (Halbmesser = Rumpf dort plus 4 cm), mit einer Luecke links und rechts, wo die Querflosse
    /// durchgeht.
    /// </summary>
    private static void Gummiring(Netz b, float x, float dick)
    {
        var r = (0.92f * Mathf.Sqrt(1 - ((x + 0.02f) * (x + 0.02f) / (1.42f * 1.42f)))) + 0.04f;
        b.Mit(Gelb).Lage = new Transform3D(Basis.Identity, V(x, 0, 0));
        var von = b.EckenZahl;
        b.Reif(r, dick, 8, 4, 104, 256);
        b.Reif(r, dick, 8, 4, 284, 436);
        Merken(b, von, "Ring", l =>
        {
            var w = Mathf.RadToDeg(Mathf.Atan2(l.Z, l.Y));
            return Mathf.Abs(Mathf.Abs(w) - 90) < 14 ? -1f : dick - new Vector2(new Vector2(l.Y, l.Z).Length() - r, l.X).Length();
        });
    }

    /// <summary>Offener Trichter um die x-Achse, mittig bei <paramref name="x"/>: hinten Halbmesser <paramref name="unten"/>, vorn <paramref name="oben"/>, Wand <paramref name="wand"/>.</summary>
    private static void Trichter(Netz b, float x, float unten, float oben, float hoch, float wand)
    {
        b.Mit(Grau).Lage = new Transform3D(Basis.Identity, V(x, 0, 0));
        var von = b.EckenZahl;
        const int seiten = 14;
        Vector3 P(float px, float r, int i) => new(px, Mathf.Cos(Mathf.Tau * (i + 0.5f) / seiten) * r, Mathf.Sin(Mathf.Tau * (i + 0.5f) / seiten) * r);
        var (h, v) = (-hoch / 2, hoch / 2);
        for (var i = 0; i < seiten; i++)
        {
            var aussen = P(0, (unten + oben) * 0.25f, i);
            var weit = P(0, (unten + oben) * 2f, i);
            b.Viereck(P(h, unten, i), P(h, unten, i + 1), P(v, oben, i + 1), P(v, oben, i), aussen);
            b.Viereck(P(h, unten - wand, i), P(h, unten - wand, i + 1), P(v, oben - wand, i + 1), P(v, oben - wand, i), weit);
            b.Viereck(P(h, unten, i), P(h, unten, i + 1), P(h, unten - wand, i + 1), P(h, unten - wand, i), P(0, unten - (wand / 2), i));
            b.Viereck(P(v, oben, i), P(v, oben, i + 1), P(v, oben - wand, i + 1), P(v, oben - wand, i), P(0, oben - (wand / 2), i));
        }
        Merken(b, von, "Trichter", l =>
        {
            var r = Mathf.Lerp(unten, oben, Mathf.Clamp((l.X + v) / hoch, 0, 1));
            var rho = new Vector2(l.Y, l.Z).Length();
            return Mathf.Min(Mathf.Min(l.X + v, v - l.X), Mathf.Min(r - rho, rho - (r - wand)));
        });
    }

    /// <summary>Halbe Ellipse vor der Kuppel bei Hoehe <paramref name="y"/>: endet beidseits am Rahmen (Halbmesser 0,773), vorn 0,1 vor dem Glas.</summary>
    private static void Buegel(Netz b, float y)
    {
        var (a, c) = BuegelMass(y);
        var punkte = Enumerable.Range(0, 13).Select(i => Mathf.DegToRad(-90 + (15 * i))).Select(t => V(0.91f + (a * Mathf.Cos(t)), y, c * Mathf.Sin(t))).ToArray();
        for (var i = 0; i + 1 < punkte.Length; i++)
        {
            Stab(b, punkte[i], punkte[i + 1], 0.035f, Silber);
        }
    }

    /// <summary>Halbachsen eines Buegels: seitlich bis an den Rahmen, nach vorn die Kuppel (0,58 tief) dort plus 0,11.</summary>
    private static (float A, float C) BuegelMass(float y)
    {
        var s = Mathf.Sqrt(1 - (y * y / (0.686f * 0.686f)));
        return ((0.58f * s) + 0.11f, Mathf.Sqrt((0.773f * 0.773f) - (y * y)));
    }

    /// <summary>Zwei Streben bei z = ±<paramref name="z"/>: vom unteren Buegel (y -0,35) ueber den mittleren (0,05) zum oberen (0,45), je genau auf den Buegeln.</summary>
    private static void Streben(Netz b, float z)
    {
        foreach (var seite in new[] { 1f, -1f })
        {
            var p = new[] { -0.35f, 0.05f, 0.45f }.Select(y =>
            {
                var (a, c) = BuegelMass(y);
                return V(0.91f + (a * Mathf.Sqrt(1 - (z * z / (c * c)))), y, z * seite);
            }).ToArray();
            Stab(b, p[0], p[1], 0.03f, Silber);
            Stab(b, p[1], p[2], 0.03f, Silber);
        }
    }

    /// <summary>Runde Stange von <paramref name="von"/> nach <paramref name="bis"/>.</summary>
    private static void Stab(Netz b, Vector3 von, Vector3 bis, float dick, string farbe)
    {
        b.Mit(farbe).Lage = Transform3D.Identity;
        var erste = b.EckenZahl;
        b.Stange(von, bis, dick, dick, 6);
        Merken(b, erste, "Stange", p =>
        {
            var t = Mathf.Clamp((p - von).Dot(bis - von) / (bis - von).LengthSquared(), 0, 1);
            return dick - (p - (von + ((bis - von) * t))).Length();
        });
    }

    /// <summary>
    /// Radarschuessel auf dem Sehrohr (Spitze bei y 1,95), um ihren Fuss <paramref name="gross"/>-fach vergroessert: die kleine (1) liegt ganz in der grossen
    /// (1,4), weil ihr Halbmesser ueberall kleiner ist; das Licht an derselben Stelle, in der grossen etwas groesser.
    /// </summary>
    private static void Schuessel(Netz b, float gross)
    {
        var grad = V(35, 0, -25);
        var achse = Dreh(grad) * Vector3.Up;
        var fuss = V(-0.25f, 2.02f, 0);
        // die grosse beginnt 1 cm unter der kleinen: sonst laegen beide Boeden in einer Ebene und flackerten
        fuss -= achse * (gross > 1 ? 0.01f : 0f);
        Zyl(b, fuss + (achse * 0.065f * gross), 0.44f * gross, 0.08f * gross, 0.13f * gross, Silber, grad, gross > 1 ? 14 : 12);
        Kugel(b, V(-0.25f, 2.02f, 0) + (achse * 0.065f) + V(0.07f, 0.16f, -0.04f), gross > 1 ? 0.11f : 0.08f, Tuerkis, 1f);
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

    /// <summary>
    /// Kabelrolle unter dem Bauch, mittig zwischen den Kufen (vorher z 0,1: der Rand ging durch die Kufe), der Halter reicht bis in den Rumpf. Stufe 2 =
    /// mehr Kabel: dickerer Wickel und breite Flansche, die Rolle der ersten Stufe liegt ganz darin.
    /// </summary>
    private static void Rolle(Netz b, float x, int stufe = 1)
    {
        Zyl(b, V(x, -1.28f, 0), stufe == 1 ? 0.22f : 0.27f, stufe == 1 ? 0.22f : 0.27f, 0.44f, Tuerkis, V(90, 0, 0), 10, 0.6f);
        foreach (var z in new[] { 0.24f, -0.24f })
        {
            if (stufe == 1)
            {
                Ring(b, V(x, -1.28f, z), 0.26f, 0.04f, Schwarz, V(90, 0, 0));
            }
            else
            {
                Zyl(b, V(x, -1.28f, z), 0.33f, 0.33f, 0.1f, Schwarz, V(90, 0, 0), 10);
            }
        }
        Box(b, V(x, -0.97f, 0), stufe == 1 ? V(0.1f, 0.3f, 0.1f) : V(0.13f, 0.34f, 0.13f), Grau);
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
        // an der Flanke ueber der Kufe (vorher y -0,96: die Kufe ging durch die Kiste), kuerzer, damit zwei hintereinander vor die Motorgondel passen
        Box(b, V(x, y, z), V(0.45f, 0.32f, 0.16f), Rot);
        Prisma(b, V(x, y, z + (0.09f * Mathf.Sign(z))), V(0.16f, 0.26f, 0.02f), Gelb, V(0, 0, 15), 0.8f);
    }

    /// <summary>Wie weit der Arm mit Langem Arm tiefer haengt (Skizze SS-12a: 0,9 und 1,6); dieselben Zahlen nutzt das Spiel.</summary>
    public static float ArmZusatz(int stufe) => stufe switch { 1 => 0.9f, 2 => 1.6f, _ => 0f };

    /// <summary>Laenge des Arms in Ruhe (vom Gelenk 0,12 nach vorn, 0,85 plus Zusatz nach unten): um sie streckt das Spiel das Armnetz.</summary>
    public static float ArmLaenge(int stufe) => new Vector2(0.12f, 0.85f + ArmZusatz(stufe)).Length();

    /// <summary>
    /// Wie der Stoff des Arms (<c>stoff.gdshader</c>, <c>arm_laenge</c>) eine Hoehe im Armnetz auf eine Laenge streckt: nur der Oberarm (0 bis -0,45) waechst mit,
    /// Unterarm und Klaue behalten die Groesse wie beim Arm in Ruhe ohne Langen Arm; die Spitze -1 landet immer am Ziel.
    /// </summary>
    public static float ArmY(float y, float laenge)
    {
        var (kopf, schaft) = Streckung(laenge);
        return y >= -0.45f ? y * schaft : (-0.45f * schaft) + ((y + 0.45f) * kopf);
    }

    /// <summary>Umkehrung von <see cref="ArmY"/>.</summary>
    public static float ArmYZurueck(float y, float laenge)
    {
        var (kopf, schaft) = Streckung(laenge);
        return y >= -0.45f * schaft ? y / schaft : ((y + (0.45f * schaft)) / kopf) - 0.45f;
    }

    private static (float Kopf, float Schaft) Streckung(float laenge)
    {
        var kopf = Mathf.Min(1f, ArmLaenge(0) / laenge);
        return (kopf, (1f - (0.55f * kopf)) / 0.45f);
    }

    /// <summary>Hoehe im Armnetz (Oberarm) fuer <paramref name="meter"/> unter dem Gelenk, wenn der Arm mit dieser Stufe Langer Arm in Ruhe haengt.</summary>
    private static float Oberarm(float meter, int stufe) => -meter / (Streckung(ArmLaenge(stufe)).Schaft * ArmLaenge(stufe));

    /// <summary>Gelbes Teleskoprohr von <paramref name="von"/> bis <paramref name="bis"/> (Hoehen im Armnetz) mit grauen Baendern, deren Dicke die Streckung ausgleicht.</summary>
    private static void Teleskop(Netz a, float von, float bis, float r, int baender, int stufe)
    {
        var mass = Streckung(ArmLaenge(stufe)).Schaft * ArmLaenge(stufe);
        Zyl(a, V(0.03f, (von + bis) / 2, 0), r, r, von - bis, Gelb);
        for (var i = 0; i < baender; i++)
        {
            Box(a, V(0.03f, von + ((bis - von) * (i + 0.6f) / (baender + 0.2f)), 0), V(r * 2.3f, 0.07f / mass, r * 2.3f), Grau, V(0, 45, 0));
        }
    }

    /// <summary>
    /// Kupferspule am Oberarm: ohne Langen Arm eng um den duennen Arm, mit ihm (<paramref name="lang"/>) weit genug um das Teleskop samt seinen Baendern und
    /// nur so lang wie das Teleskop; Stufe 2 legt eine zweite, dickere Lage darueber.
    /// </summary>
    private static void Spule(Netz a, int stufe, bool lang)
    {
        // unter den Kufen (Gelenk bei y -0,95, Kufen bis -1,13)
        var (r, von, bis) = lang ? (0.26f, Oberarm(0.3f, 1), Oberarm(0.85f, 1)) : (0.16f, -0.2f, -0.34f);
        var dick = lang ? 0.035f : 0.045f;
        for (var i = 0; i < 5; i++)
        {
            var y = von + ((bis - von) * i / 4f);
            // um die Mitte des Teleskops (x 0,03) oder des schraegen Oberarms (von 0 nach 0,1 bei -0,45)
            Ring(a, V(lang ? 0.03f : -0.222f * y, y, 0), r + (stufe == 2 ? 0.075f : 0f), dick, Kupfer, default, 0.2f, 10);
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
