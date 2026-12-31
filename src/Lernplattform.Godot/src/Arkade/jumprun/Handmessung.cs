using System.Globalization;
using System.Threading.Tasks;
using Godot;

namespace Lernplattform.GodotSpiel.Arkade.Jumprun;

/// <summary>
/// Probe ARK-139 (nur mit <c>--armprobe</c>): sitzen die Haende an der Waffe? Bis JR-43 wurde nur gemessen, ob das Handgelenk an seinem Ziel liegt;
/// das Ziel selbst lag neben dem Griff. Hier zaehlt die Haut (oder der Handschuh), wie Godot sie zeichnet, gegen die Dreiecke der Waffe.
/// </summary>
public sealed class Handmessung
{
    /// <summary>Alle Maße in Millimetern. Finger: Daumen, Zeige-, Mittel-, Ringfinger, kleiner Finger (Abstand der vorderen zwei Glieder zur Waffe).</summary>
    public sealed record Griff(Seite Rechts, Seite Links, float Abzug);

    /// <param name="Flaeche">Abstand der Handflaeche.</param>
    /// <param name="Tief">So tief steckt die Haut hoechstens in der Waffe.</param>
    /// <param name="Herum">So viele der drei hinteren Finger enden auf der anderen Seite der Waffe (bei der linken Hand oberhalb der Unterkante).</param>
    /// <param name="Spitze">Je Finger (Daumen bis kleiner Finger) Abstand der Fingerkuppe (Endglied) zur Waffe, an der Pistole links auch zur rechten Hand.</param>
    /// <param name="Durch">Je Finger: so tief (mm) geht die gerade Linie vom Grundglied zur Kuppe durch die Waffe (links an der Pistole auch durch die rechte Hand).
    /// Liegt die Waffe in der gekruemmten Hand, geht diese Linie durch sie hindurch; bei einer offenen Hand neben der Waffe nicht.</param>
    public sealed record Seite(float Flaeche, float[] Finger, float Tief, int Herum, float[] Spitze, float[] Durch);

    private static readonly string[] Namen = ["thumb", "index", "middle", "ring", "pinky"];

    /// <summary>Vorderkante des Abzugs je Waffe, vom Griff aus (Hoehe, vorn).</summary>
    private static readonly Vector3[] Abzuege = [new(0, 0.024f, 0.060f), new(0, 0.034f, 0.082f), new(0, 0.034f, 0.082f)];

    /// <summary>Hoechstens so weit (mm) duerfen Handflaeche und Finger weg sein, so tief darf der weiche Handschuh eingedrueckt sein, so weit der Finger vom Abzug.</summary>
    public const float Weg = 8, Eingedrueckt = 8, AmAbzug = 22;

    /// <summary>So tief (mm) duerfen Unterarm oder Oberarm und Waffe hoechstens ineinander liegen (wie beim Pruefprogramm, P12-1167).</summary>
    public const float ArmFrei = 0.5f;

    private readonly Dictionary<int, Vector3[]> _dreiecke = [];

    private Vector3[] Dreiecke(int waffe, Node3D griff, Node3D modell)
    {
        if (!_dreiecke.TryGetValue(waffe, out var d))
        {
            var zu = griff.GlobalTransform.AffineInverse();
            _dreiecke[waffe] = d = [.. modell.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>().SelectMany(m => m.Mesh.GetFaces().Select(p => zu * m.GlobalTransform * p))];
        }
        return d;
    }

    /// <summary>Kleinster Abstand (Meter) von Ecken des Kopfes (oder Helms) zur Waffe und wie tief eine davon in ihr liegt.</summary>
    public (float Nah, float Tief) Kopf(int waffe, Node3D griff, Node3D modell, Vector3[] ecken)
    {
        var (weg, tief) = Abstaende(Dreiecke(waffe, griff, modell), ecken);
        return (weg.Min() / 1000, tief.Max() / 1000);
    }

    /// <summary>So tief (Meter) liegt einer der Punkte hoechstens in dem Koerper aus diesen Dreiecken; 0 = keiner. Offene Raender (Aermel, Kragen) schaden nicht.</summary>
    public static float Tief(Vector3[] dreiecke, Vector3[] punkte) => dreiecke.Length == 0 || punkte.Length == 0 ? 0 : Abstaende(dreiecke, punkte).Tief.Max() / 1000;

    public enum ArmTeil
    {
        Oberarm,
        Unterarm,
        Hand,
    }

    /// <summary>Mitte der hintersten Flaeche der Waffe (Kolben), im Raum des Griffs.</summary>
    public Vector3 Ende(int waffe, Node3D griff, Node3D modell)
    {
        var d = Dreiecke(waffe, griff, modell);
        var hinten = d.Min(p => p.Z);
        var (unten, oben) = (float.MaxValue, float.MinValue);
        foreach (var p in d.Where(p => p.Z < hinten + 0.01f))
        {
            (unten, oben) = (Math.Min(unten, p.Y), Math.Max(oben, p.Y));
        }
        return new(0, (unten + oben) / 2, hinten);
    }

    /// <summary>Hoehen an der Waffe im Raum des Griffs: hoechster Punkt (Visier oder Korn), Oberkante des Laufs (vordere 10 cm) und die Oberkante des Kolbens (hintere 6 cm).</summary>
    public (float Visier, float Lauf, Vector3 Kolben) Hoehen(int waffe, Node3D griff, Node3D modell)
    {
        if (!_hoehen.TryGetValue(waffe, out var h))
        {
            var d = Dreiecke(waffe, griff, modell);
            var (hinten, vorn) = (d.Min(p => p.Z), d.Max(p => p.Z));
            _hoehen[waffe] = h = (d.Max(p => p.Y), d.Where(p => p.Z > vorn - 0.1f).Max(p => p.Y), d.Where(p => p.Z < hinten + 0.06f).MaxBy(p => p.Y));
        }
        return h;
    }

    private readonly Dictionary<int, (float Visier, float Lauf, Vector3 Kolben)> _hoehen = [];

    /// <summary>
    /// Weisung ARK-145, Haltung angelegt: Grad ueber der Waagrechten (vom Oberkoerper aus), die ein Oberarm hoechstens hat. Lange Waffen: rechts klar unter der
    /// Schulter, links hoechstens waagerecht. Pistole ebenso, nur ueber <see cref="Hoch"/> Grad gehen beide Arme mit nach oben.
    /// </summary>
    public const float OberarmLinks = 0, OberarmRechts = -10, OberarmPistole = 0, OberarmPistoleHoch = 25, Hoch = 60;

    /// <summary>
    /// Der Kolben liegt in der Schultertasche: hoechstens so viele mm vor der Haut (oder dem Anzug), so viele vom Schultergelenk und so tief im Polster. Steiler als
    /// <see cref="SchaftBis"/> Grad nach unten nimmt ihn auch ein Mensch von der Schulter; die Waffe liegt dann neben dem Koerper.
    /// </summary>
    public const float KolbenAnliegt = 12, KolbenGelenk = 195, KolbenPolster = 20, SchaftBis = -50;

    /// <summary>
    /// Wo an der Schulter der Kolben liegt (mm), von vorn gesehen: hoechstens so weit neben dem Gelenk zur Brust hin (die kurze Schrotflinte, die anderen) und nach außen.
    /// Der Abstand zum Gelenk allein sah nicht, dass die Schrotflinte vor der Brustmitte oder unter der Achsel lag (ARK-148).
    /// </summary>
    public const float KolbenInnenSchrot = 80, KolbenInnen = 90, KolbenAussen = 50;

    /// <summary>So weit (mm) liegt die Mitte des Kolbens der Schrotflinte hoechstens unter dem Gelenk, solange sie hoechstens 30 Grad nach unten und 60 nach oben zielt.</summary>
    public const float KolbenTiefer = 95, KolbenTieferAb = -31, KolbenTieferBis = 61;

    /// <summary>
    /// Weisung ARK-150 (Nicos Vorlagen: Waffe in Schulter- und Augenhoehe, Kopf an der Waffe), alles in mm. Das Auge (mit Helm die Unterkante des Visiers) liegt
    /// hoechstens so weit ueber oder unter der Visierlinie: geradeaus (bis 20 Grad) und beim Zielen von -45 bis 60 Grad.
    /// </summary>
    public const float AugeGerade = 30, AugeSchraeg = 60, Gerade = 20, SchraegVon = -45, SchraegBis = 60;

    /// <summary>Oberkante des Kolbens geradeaus: hoechstens so weit unter und ueber der Oberkante der Schulter.</summary>
    public const float KolbenUnterSchulter = 30, KolbenUeberSchulter = 60;

    /// <summary>So weit liegt die lange Waffe hoechstens neben der Mitte der Augen: die Wange ist am Schaft (ein halber Kopf und ein halber Schaft), der Helm ist breiter.</summary>
    public const float WangeAmSchaft = 125, HelmAmSchaft = 215;

    /// <summary>Die Pistole halten beide Arme gerade nach vorn (Ellenbogen, Grad; 180 ist ganz gestreckt), und sie liegt vor dem Gesicht: so weit rechts oder links neben der Mitte der Augen.</summary>
    public const float ArmGerade = 150, PistoleRechts = 60, PistoleLinks = 30;

    /// <summary>Der Rueckstoß (mehr als 1 cm) federt in den Ellenbogen: solange er sie zurueckdrueckt, sind sie mindestens so weit gestreckt.</summary>
    public const float ArmRueckstoss = 115, ImRueckstoss = 10;

    /// <summary>Nicos Vorlage 3: hinter der Pistole ist der Kopf aufrecht. So weit ist das Gesicht geradeaus hoechstens gegen die Zielrichtung geneigt (Grad).</summary>
    public const float KopfAufrecht = 15;

    /// <summary>Hoehe der Waffe gegen Auge und Schulter, ein Bild (Grad der Zielrichtung, sonst mm).</summary>
    public sealed record Hoehe(float Grad, float UeberVisier, float UeberLauf, float Neben, float KolbenUeberSchulter, float ArmLinks, float ArmRechts, float Rueckstoss, float KopfGesenkt);

    public static string BerichtHoehe(bool lang, bool anzug, IReadOnlyCollection<Hoehe> alle)
    {
        var schraeg = alle.Where(h => h.Grad is >= SchraegVon and <= SchraegBis).ToList();
        var gerade = alle.Where(h => Math.Abs(h.Grad) <= Gerade).ToList();
        if (gerade.Count == 0 || schraeg.Count == 0)
        {
            return "WAFFENHOEHE FEHLER: geradeaus nie gemessen";
        }
        var wange = anzug ? HelmAmSchaft : WangeAmSchaft;
        bool Schlecht(Hoehe h)
        {
            var g = Math.Abs(h.Grad) <= Gerade;
            var arm = h.Rueckstoss > ImRueckstoss ? ArmRueckstoss : ArmGerade;
            var pistole = h.Grad >= -Gerade && (h.ArmLinks < arm || h.ArmRechts < arm || h.Neben > PistoleRechts || h.Neben < -PistoleLinks || (g && Math.Abs(h.KopfGesenkt) > KopfAufrecht));
            return Math.Abs(h.UeberVisier) > (g ? AugeGerade : AugeSchraeg) || (lang ? h.Neben > wange || (g && (h.KolbenUeberSchulter > KolbenUeberSchulter || h.KolbenUeberSchulter < -KolbenUnterSchulter)) : pistole);
        }
        var schlecht = schraeg.Where(Schlecht).ToList();
        string Von(IEnumerable<Hoehe> z, Func<Hoehe, float> w) => string.Create(CultureInfo.InvariantCulture, $"{z.Min(w):0} bis {z.Max(w):0}");
        var auge = anzug ? "Unterkante Visier am Helm" : "Auge";
        var vorn = schraeg.Where(h => h.Grad >= -Gerade && h.Rueckstoss <= ImRueckstoss).ToList();
        var stoss = schraeg.Where(h => h.Grad >= -Gerade && h.Rueckstoss > ImRueckstoss).ToList();
        if (!lang && vorn.Count == 0)
        {
            return "WAFFENHOEHE FEHLER: Arme an der Pistole nie ohne Rueckstoß gemessen";
        }
        return $"WAFFENHOEHE {(schlecht.Count == 0 ? "gut" : "FEHLER")}: in {schlecht.Count} von {schraeg.Count} Bildern{(schlecht.Count == 0 ? "" : string.Create(CultureInfo.InvariantCulture, $" (zuerst bei {schlecht[0].Grad:0} Grad)"))}; {auge} ueber der Visierlinie geradeaus {Von(gerade, h => h.UeberVisier)} mm (Grenze {AugeGerade}), schraeg {Von(schraeg, h => h.UeberVisier)} (Grenze {AugeSchraeg}), ueber der Oberkante des Laufs geradeaus {Von(gerade, h => h.UeberLauf)}; Waffe rechts neben der Mitte der Augen {Von(schraeg, h => h.Neben)}{(lang ? $" (Grenze {wange}); Kolben-Oberkante ueber der Schulter geradeaus {Von(gerade, h => h.KolbenUeberSchulter)} (Grenze {-KolbenUnterSchulter} bis {KolbenUeberSchulter})" : $" (Grenze {-PistoleLinks} bis {PistoleRechts}); Ellenbogen links {Von(vorn, h => h.ArmLinks)}, rechts {Von(vorn, h => h.ArmRechts)} Grad (mindestens {ArmGerade}); Kopf geradeaus um {Von(gerade, h => h.KopfGesenkt)} Grad gesenkt (hoechstens {KopfAufrecht}){(stoss.Count == 0 ? "" : $", im Rueckstoß ab {stoss.Min(h => Math.Min(h.ArmLinks, h.ArmRechts)):0} (mindestens {ArmRueckstoss})")}")}";
    }

    /// <summary>ARK-150: die Waffe steckt nie im Kopf, Helm oder Haar, auch nicht beim Heben, Rutschen, Stampfen und Haften (Grenze 0 wie im Anschlag).</summary>
    public static string BerichtKopf(IReadOnlyList<float> tief, IReadOnlyList<float> anlegen)
    {
        var (drin, wo) = (tief.Count(t => t > 0), tief.Count == 0 ? 0 : Enumerable.Range(0, tief.Count).MaxBy(i => tief[i]));
        return string.Create(CultureInfo.InvariantCulture, $"WAFFE AM KOPF {(drin == 0 && tief.Count > 0 ? "gut" : "FEHLER")}: in {drin} von {tief.Count} Bildern im Kopf, Helm oder Haar (Grenze 0){(drin == 0 ? "" : $", bis {tief[wo] * 1000:0.0} mm, dort zu {anlegen[wo] * 100:0} Prozent angelegt; {Enumerable.Range(0, tief.Count).Count(i => tief[i] > 0 && anlegen[i] < 0.99f)} davon auf dem Weg an die Schulter oder beim Tragen")}");
    }

    private readonly Dictionary<int, Vector3[]> _flaeche = [];

    /// <summary>
    /// So tief (Meter) liegt die Waffe hoechstens im Unterarm und im Oberarm. Nur Ecken des Arms gegen die Waffe zu messen genuegt nicht: geht ein flacher Schaft quer durch
    /// den Arm, ist jede Ecke hoechstens seine halbe Dicke tief (18 statt 58 mm, P12-1154e). Darum hier die Waffe (Punkte alle 8 mm) gegen Haut oder Ärmel;
    /// es zaehlen Punkte, deren naechstes Dreieck zum Unterarm oder zum Oberarm gehoert (die Hand muss anliegen).
    /// </summary>
    public (float Unterarm, float Oberarm) WaffeImArm(int waffe, Node3D griff, Node3D modell, Vector3[] arm, ArmTeil[] teile) => PunkteIn(Punkte(waffe, griff, modell), arm, teile);

    private Vector3[] Punkte(int waffe, Node3D griff, Node3D modell)
    {
        if (!_flaeche.TryGetValue(waffe, out var punkte))
        {
            var (d, dicht) = (Dreiecke(waffe, griff, modell), new HashSet<Vector3>());
            for (var i = 0; i < d.Length; i += 3)
            {
                var (ab, ac) = (d[i + 1] - d[i], d[i + 2] - d[i]);
                var n = Math.Max(1, (int)MathF.Ceiling(MathF.Max(MathF.Max(ab.Length(), ac.Length()), (ac - ab).Length()) / 0.008f));
                for (var u = 0; u <= n; u++)
                {
                    for (var v = 0; v <= n - u; v++)
                    {
                        dicht.Add(d[i] + (ab * u / n) + (ac * v / n));
                    }
                }
            }
            _flaeche[waffe] = punkte = [.. dicht];
        }
        return punkte;
    }

    private static (float Unterarm, float Oberarm) PunkteIn(Vector3[] punkte, Vector3[] arm, ArmTeil[] teile)
    {
        var kasten = new Aabb();
        for (var (i, erster) = (0, true); i < arm.Length; i++)
        {
            if (teile[i / 3] != ArmTeil.Hand)
            {
                (kasten, erster) = (erster ? new(arm[i], Vector3.Zero) : kasten.Expand(arm[i]), false);
            }
        }
        var (unten, oben) = (0f, 0f);
        var schloss = new object();
        var rundum = new Rundum(arm);
        Parallel.ForEach(punkte.Where(kasten.HasPoint), p =>
        {
            if (!rundum.Drin(p))
            {
                return;
            }
            var (nah, welches) = (float.MaxValue, 0);
            for (var t = 0; t < arm.Length; t += 3)
            {
                var ab = Abstand2(p, arm[t], arm[t + 1], arm[t + 2]);
                (nah, welches) = ab < nah ? (ab, t / 3) : (nah, welches);
            }
            if (teile[welches] != ArmTeil.Hand)
            {
                lock (schloss)
                {
                    var tief = MathF.Sqrt(nah);
                    (unten, oben) = teile[welches] == ArmTeil.Unterarm ? (Math.Max(unten, tief), oben) : (unten, Math.Max(oben, tief));
                }
            }
        });
        return (unten, oben);
    }

    private readonly Dictionary<int, Vector3[]> _kolben = [];

    /// <summary>So tief (Meter) liegt der Kolben (die hinteren 15 cm der Waffe, Punkte etwa alle 12 mm) hoechstens in diesem Koerper (Brust, Schultern, Hals).</summary>
    public float KolbenImKoerper(int waffe, Node3D griff, Node3D modell, Vector3[] koerper)
    {
        if (koerper.Length == 0)
        {
            return 0;
        }
        if (!_kolben.TryGetValue(waffe, out var punkte))
        {
            var alle = Punkte(waffe, griff, modell);
            var hinten = alle.Min(p => p.Z);
            _kolben[waffe] = punkte = [.. alle.Where(p => p.Z < hinten + 0.15f).DistinctBy(p => (p / 0.012f).Round())];
        }
        return PunkteIn(punkte, koerper, [.. Enumerable.Repeat(ArmTeil.Oberarm, koerper.Length / 3)]).Oberarm;
    }

    /// <summary>Je Punkt der Abstand (mm) zur Waffe und, falls er in ihr liegt, wie tief.</summary>
    private static (float[] Weg, float[] Tief) Abstaende(Vector3[] d, Vector3[] punkte)
    {
        // an Naht und Kante liegen mehrere Ecken der Haut auf demselben Ort: jeder Ort nur einmal
        var orte = punkte.Distinct().ToArray();
        var (weg, tief) = (new float[orte.Length], new float[orte.Length]);
        var kasten = d.Aggregate(new Aabb(d[0], Vector3.Zero), (k, o) => k.Expand(o)).Grow(0.001f);
        // je 32 Dreiecke ein Kasten: liegt er weiter weg als der bisher naechste Punkt, kann keins davon naeher sein (gleiches Ergebnis, viel schneller)
        const int Gruppe = 96;
        var kaesten = d.Chunk(Gruppe).Select(g => g.Aggregate(new Aabb(g[0], Vector3.Zero), (k, o) => k.Expand(o))).ToArray();
        var rundum = new Rundum(d);
        Parallel.For(0, orte.Length, i =>
        {
            var nah = float.MaxValue;
            var p = orte[i];
            for (var g = 0; g < kaesten.Length; g++)
            {
                if (p.DistanceSquaredTo(p.Clamp(kaesten[g].Position, kaesten[g].End)) >= nah)
                {
                    continue;
                }
                for (var t = g * Gruppe; t < Math.Min(d.Length, (g + 1) * Gruppe); t += 3)
                {
                    nah = Math.Min(nah, Abstand2(p, d[t], d[t + 1], d[t + 2]));
                }
            }
            weg[i] = MathF.Sqrt(nah) * 1000;
            // ausserhalb des Kastens um die Waffe kann der Punkt nicht in ihr liegen
            tief[i] = kasten.HasPoint(p) && rundum.Drin(p) ? weg[i] : 0;
        });
        var platz = orte.Select((o, i) => (o, i)).ToDictionary(x => x.o, x => x.i);
        return ([.. punkte.Select(p => weg[platz[p]])], [.. punkte.Select(p => tief[platz[p]])]);
    }

    /// <param name="rechteHand">Dreiecke der Haut (oder des Handschuhs) der rechten Hand im Raum des Griffs: an der Pistole greift die linke Hand um sie.</param>
    public Griff Messen(int waffe, Node3D griff, Node3D modell, (string Knochen, Vector3 Ort)[] haut, Vector3[] rechteHand)
    {
        var dreiecke = Dreiecke(waffe, griff, modell);
        var (weg, tief) = Abstaende(dreiecke, [.. haut.Select(h => h.Ort)]);
        Seite Hand(string s)
        {
            float Nah(Func<string, bool> welche, bool auchRechteHand)
            {
                var beste = float.MaxValue;
                for (var i = 0; i < haut.Length; i++)
                {
                    if (welche(haut[i].Knochen))
                    {
                        beste = Math.Min(beste, weg[i]);
                        if (auchRechteHand)
                        {
                            foreach (var (k, o) in haut)
                            {
                                beste = k.EndsWith("_r", StringComparison.Ordinal) ? Math.Min(beste, o.DistanceTo(haut[i].Ort) * 1000) : beste;
                            }
                        }
                    }
                }
                return beste;
            }
            // an der Pistole liegt die linke Hand um die rechte
            var umDieRechte = s == "_l" && waffe == 0;
            bool Vorn(string k, string finger) => k.StartsWith(finger, StringComparison.Ordinal) && k.EndsWith(s, StringComparison.Ordinal) && !k.Contains("_01", StringComparison.Ordinal);
            var herum = 0;
            foreach (var f in Namen[2..])
            {
                var spitze = haut.Where(h => h.Knochen.StartsWith(f + "_03", StringComparison.Ordinal) && h.Knochen.EndsWith(s, StringComparison.Ordinal)).Select(h => h.Ort).Aggregate((Summe: Vector3.Zero, Zahl: 0), (a, o) => (a.Summe + o, a.Zahl + 1));
                var mitte = spitze.Summe / Math.Max(1, spitze.Zahl);
                herum += (s == "_r" ? mitte.X > 0.01f : umDieRechte || mitte.Y > -0.012f) ? 1 : 0;
            }
            // ARK-152: umschliessen die Finger die Waffe? Kuppe liegt an, und die Linie Grundglied -> Kuppe geht durch die Waffe
            Vector3 Mitte(string knochen)
            {
                var (summe, zahl) = haut.Where(h => h.Knochen == knochen).Aggregate((Summe: Vector3.Zero, Zahl: 0), (a, h) => (a.Summe + h.Ort, a.Zahl + 1));
                return summe / Math.Max(1, zahl);
            }
            var kuppen = Namen.Select(f => Nah(k => k == $"{f}_03{s}", umDieRechte)).ToArray();
            var durch = Namen.Select(f =>
            {
                var (von, bis) = (Mitte($"{f}_01{s}"), Mitte($"{f}_03{s}"));
                Vector3[] linie = [.. Enumerable.Range(0, Linie + 1).Select(i => von.Lerp(bis, i / (float)Linie))];
                var tiefste = Abstaende(dreiecke, linie).Tief.Max();
                return umDieRechte && rechteHand.Length > 0 ? Math.Max(tiefste, Abstaende(rechteHand, linie).Tief.Max()) : tiefste;
            }).ToArray();
            return new(Nah(k => k == "hand" + s, umDieRechte), [.. Namen.Select(f => Nah(k => Vorn(k, f), umDieRechte))],
                haut.Select((h, i) => h.Knochen.EndsWith(s, StringComparison.Ordinal) ? tief[i] : 0).Max(), herum, kuppen, durch);
        }
        var abzug = haut.Where(h => h.Knochen.StartsWith("index", StringComparison.Ordinal) && h.Knochen.EndsWith("_r", StringComparison.Ordinal)).Min(h => h.Ort.DistanceTo(Abzuege[waffe])) * 1000;
        return new(Hand("_r"), Hand("_l"), abzug);
    }

    /// <summary>
    /// So weit (Grad) kommt ein Handgelenk: um den Unterarm gedreht von 20 (ganz einwaerts) bis -160 (ganz auswaerts), geknickt hoechstens 90. Beide
    /// Haende, jedes Bild: bis JR-44 wurde nur rechts der Knick gemessen, links lag die Drehung bei -260 (P12-1154d).
    /// </summary>
    public const float DrehEinwaerts = 20, DrehAuswaerts = -160, Knick = 90;

    public static string BerichtGelenk(IReadOnlyList<float> linksDreh, IReadOnlyList<float> linksKnick, IReadOnlyList<float> rechtsDreh, IReadOnlyList<float> rechtsKnick, IReadOnlyList<float> grade)
    {
        var rot = 0;
        string Eine(IReadOnlyList<float> dreh, IReadOnlyList<float> knick)
        {
            var schlecht = Enumerable.Range(0, dreh.Count).Where(i => dreh[i] > DrehEinwaerts || dreh[i] < DrehAuswaerts || knick[i] > Knick).ToList();
            rot += schlecht.Count;
            return string.Create(CultureInfo.InvariantCulture, $"in {schlecht.Count} von {dreh.Count} Bildern unmoeglich, gedreht {dreh.Min():0} bis {dreh.Max():0}, geknickt bis {knick.Max():0} Grad{(schlecht.Count == 0 ? "" : $" (zuerst beim Zielen auf {grade[schlecht[0]]:0} Grad)")}");
        }
        var (links, rechts) = (Eine(linksDreh, linksKnick), Eine(rechtsDreh, rechtsKnick));
        return $"HANDGELENK {(rot == 0 ? "gut" : "FEHLER")}: links {links}; rechts {rechts}";
    }

    /// <summary>
    /// Beim Rutschen, Stampfen und Haften und auf dem Weg an die Schulter traegt nur die rechte Hand die Waffe: sie muss dabei genauso sitzen (Fund
    /// P12-1154c Frage 3). Die linke ist unterwegs und liegt noch nicht an, aber auch sie geht nie durch die Waffe (P12-1154d).
    /// </summary>
    public static string BerichtFrei(int waffe, IReadOnlyCollection<Griff> griffe)
    {
        var schlecht = griffe.Count(g => !Sitzt(g.Rechts) || g.Links.Tief > Eingedrueckt);
        return griffe.Count == 0 ? "HAND FREI: kam nicht vor" : string.Create(CultureInfo.InvariantCulture,
            $"HAND FREI {(schlecht == 0 ? "gut" : "FEHLER")}: Waffe {waffe}, in {schlecht} von {griffe.Count} Bildern sitzt die rechte Hand nicht oder steckt die linke in der Waffe; hoechstens Flaeche {griffe.Max(g => g.Rechts.Flaeche):0.0} mm, eingedrueckt {griffe.Max(g => g.Rechts.Tief):0.0} mm, herum mindestens {griffe.Min(g => g.Rechts.Herum)} von 3; links eingedrueckt {griffe.Max(g => g.Links.Tief):0.0} mm in {griffe.Count(g => g.Links.Tief > Eingedrueckt)} Bildern");
    }

    public static string Bericht(int waffe, IReadOnlyCollection<Griff> griffe)
    {
        if (griffe.Count == 0)
        {
            return "HAENDE FEHLER: nichts gemessen";
        }
        string Eine(string name, Func<Griff, Seite> s) => string.Create(CultureInfo.InvariantCulture,
            $"{name} Flaeche {griffe.Max(g => s(g).Flaeche):0.0} mm, Finger {string.Join(" ", Enumerable.Range(0, 5).Select(i => griffe.Max(g => s(g).Finger[i]).ToString("0.0", CultureInfo.InvariantCulture)))} mm, eingedrueckt {griffe.Max(g => s(g).Tief):0.0} mm, herum {griffe.Min(g => s(g).Herum)} von 3");
        var schlecht = griffe.Count(g => !Sitzt(g));
        return string.Create(CultureInfo.InvariantCulture, $"HAENDE {(schlecht == 0 ? "gut" : "FEHLER")}: Waffe {waffe}, in {schlecht} von {griffe.Count} gemessenen Bildern sitzt eine Hand nicht; hoechstens {Eine("rechts", g => g.Rechts)}, Zeigefinger zum Abzug {griffe.Max(g => g.Abzug):0.0} mm; {Eine("links", g => g.Links)}");
    }

    /// <summary>Punkte auf der Linie Grundglied -> Kuppe (je rund 3 mm).</summary>
    private const int Linie = 24;

    /// <summary>
    /// ARK-152 (Fund Nico/Chat 31.12.2026: ohne Handschuh lag die vordere Hand offen neben dem Vorderschaft, die Finger standen gestreckt in der Luft). Bis JR-47
    /// zaehlte links als „herum“, wenn die Kuppe hoeher lag als die Unterkante; das erfuellt auch ein gestreckter Finger neben der Waffe. Jetzt: die Kuppe liegt
    /// hoechstens <see cref="Weg"/> mm an, und die Linie vom Grundglied zur Kuppe geht mindestens <see cref="DurchMindestens"/> mm durch die Waffe (die Waffe liegt
    /// in der gekruemmten Hand). Rechts Mittel-, Ring- und kleiner Finger (der Zeigefinger liegt am Abzug), links alle vier; der Daumen liegt mit der Kuppe an.
    /// An der Pistole greift die linke Hand um die rechte: dort zaehlt auch die rechte Hand.
    /// </summary>
    /// <remarks>Die Linie verbindet die Mitten der Glieder (die Achse des Fingers). Ein gestreckter Finger an der Waffe hat seine Achse eine halbe Fingerdicke
    /// (8 bis 9 mm) vor der Oberflaeche; damit sie in der Waffe laege, muesste er tiefer stecken, als <see cref="Eingedrueckt"/> erlaubt.</remarks>
    public const float DurchMindestens = 3;

    private static IEnumerable<int> UmFinger(bool rechts) => rechts ? [2, 3, 4] : [1, 2, 3, 4];

    public static bool Umschliesst(Seite s, bool rechts) => s.Spitze[0] <= Weg && UmFinger(rechts).All(f => s.Spitze[f] <= Weg && s.Durch[f] >= DurchMindestens);

    /// <param name="frei">Bilder, in denen nur die rechte Hand die Waffe traegt (die linke ist unterwegs).</param>
    public static string BerichtUm(int waffe, IReadOnlyCollection<Griff> angelegt, IReadOnlyCollection<Griff> frei)
    {
        if (angelegt.Count == 0)
        {
            return "UMSCHLIESSEN FEHLER: nichts gemessen";
        }
        var alle = angelegt.Select(g => (g.Rechts, Links: (Seite?)g.Links)).Concat(frei.Select(g => (g.Rechts, Links: (Seite?)null))).ToList();
        var schlecht = alle.Count(g => !Umschliesst(g.Rechts, true) || (g.Links is { } l && !Umschliesst(l, false)));
        string Eine(string name, bool rechts, IEnumerable<Seite> seiten)
        {
            var s = seiten.ToList();
            var finger = Enumerable.Range(0, 5).Select(f => f == 0 || UmFinger(rechts).Contains(f)
                ? string.Create(CultureInfo.InvariantCulture, $"{Namen[f]} Kuppe bis {s.Max(x => x.Spitze[f]):0.0} mm{(f == 0 ? "" : $" durch mindestens {s.Min(x => x.Durch[f]):0.0} mm")}")
                : null).Where(t => t is not null);
            return $"{name} ({s.Count(x => !Umschliesst(x, rechts))} Bilder offen): {string.Join(", ", finger)}";
        }
        return string.Create(CultureInfo.InvariantCulture, $"UMSCHLIESSEN {(schlecht == 0 ? "gut" : "FEHLER")}: Waffe {waffe}, in {schlecht} von {alle.Count} Bildern umschliesst eine Hand die Waffe nicht (Kuppe hoechstens {Weg} mm weg, Linie Grundglied-Kuppe mindestens {DurchMindestens} mm durch die Waffe); {Eine("rechts", true, alle.Select(g => g.Rechts))}; {Eine("links", false, angelegt.Select(g => g.Links))}");
    }

    /// <summary>Handflaeche und Mittel- und Ringfinger liegen an, die Finger greifen herum, der Zeigefinger ist am Abzug, nichts steckt in der Waffe.</summary>
    public static bool Sitzt(Griff g) => g.Abzug <= AmAbzug && Sitzt(g.Rechts) && Sitzt(g.Links);

    private static bool Sitzt(Seite s) => s.Flaeche <= Weg && s.Finger[2] <= Weg && s.Finger[3] <= Weg && s.Herum >= 2 && s.Tief <= Eingedrueckt;

    /// <summary>
    /// Liegt ein Punkt in dem Koerper aus diesen Dreiecken? Summe der Raumwinkel (van Oosterom und Strackee) wie bisher, aber mehrere Dreiecke zugleich und
    /// ohne Arcustangens je Dreieck: die Winkel werden als Zeiger miteinander malgenommen, gezaehlt wird nur, wie oft das Ergebnis herum ist. Gleiches
    /// Ergebnis, die Probe rechnet damit ein Mehrfaches schneller.
    /// </summary>
    private sealed class Rundum
    {
        private readonly float[][] _ecken = new float[9][];

        public Rundum(Vector3[] dreiecke)
        {
            var (zahl, breit) = (dreiecke.Length / 3, System.Numerics.Vector<float>.Count);
            var voll = (zahl + breit - 1) / breit * breit;
            for (var k = 0; k < 9; k++)
            {
                _ecken[k] = new float[voll];
                for (var t = 0; t < voll; t++)
                {
                    // aufgefuellt mit Dreiecken ohne Flaeche
                    _ecken[k][t] = t < zahl ? dreiecke[(t * 3) + (k / 3)][k % 3] : dreiecke[0][k % 3];
                }
            }
        }

        /// <summary>Weiter als halb umschlossen: offene Raender (Ärmel, Kragen) schaden nicht.</summary>
        public bool Drin(Vector3 p)
        {
            var (px, py, pz) = (new System.Numerics.Vector<float>(p.X), new System.Numerics.Vector<float>(p.Y), new System.Numerics.Vector<float>(p.Z));
            var (nichts, eins) = (System.Numerics.Vector<float>.Zero, System.Numerics.Vector<float>.One);
            var (re, im, mal) = (eins, nichts, System.Numerics.Vector<int>.Zero);
            for (var t = 0; t < _ecken[0].Length; t += System.Numerics.Vector<float>.Count)
            {
                System.Numerics.Vector<float> Lies(int k) => new(_ecken[k], t);
                var (ax, ay, az) = (Lies(0) - px, Lies(1) - py, Lies(2) - pz);
                var (bx, by, bz) = (Lies(3) - px, Lies(4) - py, Lies(5) - pz);
                var (cx, cy, cz) = (Lies(6) - px, Lies(7) - py, Lies(8) - pz);
                var la = System.Numerics.Vector.SquareRoot((ax * ax) + (ay * ay) + (az * az));
                var lb = System.Numerics.Vector.SquareRoot((bx * bx) + (by * by) + (bz * bz));
                var lc = System.Numerics.Vector.SquareRoot((cx * cx) + (cy * cy) + (cz * cz));
                var y = (ax * ((by * cz) - (bz * cy))) + (ay * ((bz * cx) - (bx * cz))) + (az * ((bx * cy) - (by * cx)));
                var x = (la * lb * lc) + (((ax * bx) + (ay * by) + (az * bz)) * lc) + (((bx * cx) + (by * cy) + (bz * cz)) * la) + (((cx * ax) + (cy * ay) + (cz * az)) * lb);
                // auf einer Ecke gibt es keinen Winkel
                x = System.Numerics.Vector.ConditionalSelect(System.Numerics.Vector.Equals(System.Numerics.Vector.Abs(x) + System.Numerics.Vector.Abs(y), nichts), eins, x);
                var (re2, im2) = ((re * x) - (im * y), (re * y) + (im * x));
                var (oben, danach) = (System.Numerics.Vector.GreaterThanOrEqual(im, nichts), System.Numerics.Vector.GreaterThanOrEqual(im2, nichts));
                var links = System.Numerics.Vector.GreaterThanOrEqual(y, nichts);
                // wahr ist -1: links herum ueber die Grenze zaehlt +1, rechts herum -1
                mal -= System.Numerics.Vector.AndNot(oben & links, danach);
                mal += System.Numerics.Vector.AndNot(danach, oben | links);
                var kurz = eins / (System.Numerics.Vector.Abs(re2) + System.Numerics.Vector.Abs(im2));
                (re, im) = (re2 * kurz, im2 * kurz);
            }
            var rund = 0f;
            for (var i = 0; i < System.Numerics.Vector<float>.Count; i++)
            {
                rund += 2 * ((mal[i] * Mathf.Tau) + MathF.Atan2(im[i], re[i]));
            }
            return MathF.Abs(rund) > Mathf.Tau;
        }
    }

    /// <summary>Quadrat des Abstands von einem Punkt zu einem Dreieck (naechster Punkt nach Ericson, Real-Time Collision Detection 5.1.5).</summary>
    private static float Abstand2(Vector3 p, Vector3 a, Vector3 b, Vector3 c)
    {
        var (ab, ac, ap) = (b - a, c - a, p - a);
        var (d1, d2) = (ab.Dot(ap), ac.Dot(ap));
        if (d1 <= 0 && d2 <= 0)
        {
            return ap.LengthSquared();
        }
        var bp = p - b;
        var (d3, d4) = (ab.Dot(bp), ac.Dot(bp));
        if (d3 >= 0 && d4 <= d3)
        {
            return bp.LengthSquared();
        }
        var vc = (d1 * d4) - (d3 * d2);
        if (vc <= 0 && d1 >= 0 && d3 <= 0)
        {
            return p.DistanceSquaredTo(a + (ab * (d1 / (d1 - d3))));
        }
        var cp = p - c;
        var (d5, d6) = (ab.Dot(cp), ac.Dot(cp));
        if (d6 >= 0 && d5 <= d6)
        {
            return cp.LengthSquared();
        }
        var vb = (d5 * d2) - (d1 * d6);
        if (vb <= 0 && d2 >= 0 && d6 <= 0)
        {
            return p.DistanceSquaredTo(a + (ac * (d2 / (d2 - d6))));
        }
        var va = (d3 * d6) - (d5 * d4);
        if (va <= 0 && d4 - d3 >= 0 && d5 - d6 >= 0)
        {
            return p.DistanceSquaredTo(b + ((c - b) * ((d4 - d3) / (d4 - d3 + (d5 - d6)))));
        }
        var n = 1 / (va + vb + vc);
        return p.DistanceSquaredTo(a + (ab * (vb * n)) + (ac * (vc * n)));
    }
}
