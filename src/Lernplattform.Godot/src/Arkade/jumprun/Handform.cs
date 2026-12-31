using System.Globalization;
using Godot;

namespace Lernplattform.GodotSpiel.Arkade.Jumprun;

/// <summary>
/// Probe ARK-151 (nur mit <c>--armprobe</c>): sieht die Hand aus wie eine Hand, und passt die Waffe zu ihr? Bis JR-46 zaehlte nur, ob die Finger anliegen. Eine
/// Hand mit seitlich verdrehten Fingern, die ineinander liegen, war damit „gut“ (Fund Nico 31.12.2026). Gemessen wird am fertigen Skelett, wie Godot es zeichnet.
/// </summary>
public sealed class Handform
{
    /// <summary>
    /// Grenzen eines Menschen (Grad). Mittel- und Endgelenke der Finger und die zwei vorderen Gelenke des Daumens sind Scharniere: sie beugen, seitlich und um sich
    /// selbst gehen sie nicht (<see cref="ScharnierSchief"/> ist Spiel). Das Grundgelenk spreizt etwas, der Daumensattel schwenkt.
    /// </summary>
    public const float ScharnierSchief = 10, ScharnierVon = -15, ScharnierBis = 115, GrundVon = -20, GrundBis = 95, GrundSchief = 25, Daumensattel = 60;

    /// <summary>Das Endglied beugt sich nie viel weiter als das Mittelglied (Grad): eine Sehne zieht beide.</summary>
    public const float EndeWeiter = 25;

    /// <summary>So weit (mm bei einer Hand in Dateigroeße) liegen die Mitten zweier Finger mindestens auseinander, sonst stecken sie ineinander (ein Finger ist 16 bis 19 mm dick).</summary>
    public const float FingerAbstand = 14;

    /// <summary>Rauminhalt der Hand gegen die Hand in Ruhe: darunter ist sie gequetscht, darueber aufgeblaeht.</summary>
    public const float InhaltVon = 0.92f, InhaltBis = 1.08f;

    /// <summary>Grad, um die sich die Haut am Handgelenk hoechstens verdreht; darueber schnuert sie sich ein wie ein Bonbonpapier.</summary>
    public const float HandgelenkHaut = 90;

    /// <summary>
    /// Laenge der Waffe in Handlaengen (Handgelenk bis Spitze des Mittelfingers). Echte Maße: Hand 19 cm; große Pistole 27 cm (1,4), Flinte und Gewehr rund 1 m (5,3).
    /// Die Hoehe der Pistole gegen dieselbe Hand: echt 16 cm (0,84).
    /// </summary>
    public const float PistoleVon = 0.9f, PistoleBis = 1.7f, PistoleHoch = 1.1f, LangVon = 4, LangBis = 6.2f;

    /// <param name="Schief">Groeßte seitliche Drehung eines Scharniers und welches Gelenk es ist.</param>
    /// <param name="Beugung">So weit liegt die schlimmste Beugung (auch Grundgelenk, Daumensattel und Endglied gegen Mittelglied) ueber ihrer Grenze; hoechstens 0 ist gut.</param>
    public sealed record Hand(float Schief, string Wo, float Beugung, string WoBeugung, float Abstand, float Inhalt, float Haut)
    {
        public bool Gut => Schief <= ScharnierSchief && Beugung <= 0 && Abstand >= FingerAbstand && Inhalt is >= InhaltVon and <= InhaltBis && Haut <= HandgelenkHaut;
    }

    private static readonly string[] Finger = ["thumb", "index", "middle", "ring", "pinky"];

    private readonly Skeleton3D _skelett;
    private readonly string _seite;
    private readonly int[][] _knochen;
    private readonly int[] _dreiecke;
    private readonly bool[] _rand;
    private readonly float _ruhe;

    /// <param name="seite"><c>r</c> oder <c>l</c>.</param>
    /// <param name="ruhelage">Dreiecke der Haut dieser Hand in der Ruhelage (je drei Ecken); in derselben Reihenfolge kommen sie bei <see cref="Messen"/>.</param>
    public Handform(Skeleton3D skelett, string seite, Vector3[] ruhelage)
    {
        (_skelett, _seite) = (skelett, seite);
        _knochen = [.. Finger.Select(f => new[] { $"{f}_01_{seite}", $"{f}_02_{seite}", $"{f}_03_{seite}", $"{f}_04_leaf_{seite}" }.Select(skelett.FindBone).ToArray())];
        // Ecken am selben Ort sind eine Ecke (Naht der Textur); Kanten mit nur einem Dreieck sind der offene Rand am Handgelenk
        var orte = new Dictionary<Vector3I, int>();
        _dreiecke = [.. ruhelage.Select(p => (Vector3I)(p * 100000).Round()).Select(p => orte.TryGetValue(p, out var n) ? n : orte[p] = orte.Count)];
        var kanten = new Dictionary<(int, int), int>();
        for (var i = 0; i < _dreiecke.Length; i++)
        {
            var (a, b) = (_dreiecke[i], _dreiecke[i % 3 == 2 ? i - 2 : i + 1]);
            var kante = (Math.Min(a, b), Math.Max(a, b));
            kanten[kante] = kanten.GetValueOrDefault(kante) + (a == b ? 2 : 1);
        }
        var rand = kanten.Where(k => k.Value == 1).SelectMany(k => new[] { k.Key.Item1, k.Key.Item2 }).ToHashSet();
        _rand = [.. _dreiecke.Select(rand.Contains)];
        _ruhe = Inhalt(ruhelage);
    }

    /// <summary>Rauminhalt, am Handgelenk mit einem Deckel geschlossen.</summary>
    private float Inhalt(Vector3[] d)
    {
        var am = Enumerable.Range(0, d.Length).Where(i => _rand[i]).Select(i => d[i]).Distinct().ToArray();
        var mitte = am.Length == 0 ? Vector3.Zero : am.Aggregate(Vector3.Zero, (s, p) => s + p) / am.Length;
        var summe = 0.0;
        for (var i = 0; i < d.Length; i += 3)
        {
            summe += (d[i] - mitte).Dot((d[i + 1] - mitte).Cross(d[i + 2] - mitte));
        }
        return (float)Math.Abs(summe / 6);
    }

    /// <param name="haut">Dieselben Dreiecke wie beim Anlegen, jetzt gezeichnet, im Raum des Skeletts.</param>
    /// <param name="verdreht">Grad, um die die Hand gegen den Unterarm gedreht gezeichnet ist.</param>
    public Hand Messen(Vector3[] haut, float verdreht)
    {
        var (schief, wo, beugung, woBeugung) = (0f, "", float.MinValue, "");
        void Beugung(float drueber, string name) => (beugung, woBeugung) = drueber > beugung ? (drueber, name) : (beugung, woBeugung);
        var mitten = new List<Vector3>[Finger.Length];
        for (var f = 0; f < Finger.Length; f++)
        {
            var vorher = 0f;
            for (var g = 0; g < 3; g++)
            {
                var k = _knochen[f][g];
                var q = (_skelett.GetBoneRest(k).Basis.GetRotationQuaternion().Inverse() * _skelett.GetBonePoseRotation(k)).Normalized();
                q = q.W < 0 ? -q : q;
                // Beugung um die Querachse (X) des Fingers, alles uebrige ist schief
                var beugt = Mathf.RadToDeg(2 * MathF.Atan2(q.X, q.W));
                var rest = Mathf.RadToDeg(2 * MathF.Acos(Math.Min(1, new Vector2(q.X, q.W).Length())));
                var name = $"{Finger[f]}_0{g + 1}_{_seite}";
                if (f == 0 && g == 0)
                {
                    Beugung(Mathf.RadToDeg(2 * MathF.Acos(Math.Min(1, q.W))) - Daumensattel, name);
                }
                else if (g == 0)
                {
                    Beugung(Math.Max(Math.Max(beugt - GrundBis, GrundVon - beugt), rest - GrundSchief), name);
                }
                else
                {
                    (schief, wo) = rest > schief ? (rest, name) : (schief, wo);
                    Beugung(Math.Max(beugt - ScharnierBis, ScharnierVon - beugt), name);
                    if (g == 2 && f > 0)
                    {
                        Beugung(beugt - vorher - EndeWeiter, name + " gegen Mittelglied");
                    }
                }
                vorher = beugt;
            }
            // Mittellinie: beim Daumen das Endglied, bei den anderen ab dem Mittelgelenk
            var o = _knochen[f].Select(k => _skelett.GetBoneGlobalPose(k).Origin).ToArray();
            mitten[f] = [.. from s in Enumerable.Range(1, 2) where f > 0 || s == 2 from t in Enumerable.Range(0, 11) select o[s].Lerp(o[s + 1], t / 10f)];
        }
        var nah = (from a in Enumerable.Range(0, 5) from b in Enumerable.Range(a + 1, 4 - a) from p in mitten[a] from r in mitten[b] select p.DistanceTo(r)).Min();
        return new(schief, wo, beugung, woBeugung, nah * 1000, Inhalt(haut) / _ruhe, Math.Abs(verdreht));
    }

    /// <summary>Laenge der Hand (Handgelenk bis Spitze des Mittelfingers, gestreckt) in Metern des Skeletts.</summary>
    public static float Laenge(Skeleton3D skelett)
    {
        var summe = 0f;
        for (var k = skelett.FindBone("middle_04_leaf_r"); k != skelett.FindBone("hand_r"); k = skelett.GetBoneParent(k))
        {
            summe += skelett.GetBoneRest(k).Origin.Length();
        }
        return summe;
    }

    public static string Bericht(IReadOnlyCollection<(Hand Links, Hand Rechts)> bilder)
    {
        if (bilder.Count == 0)
        {
            return "HANDFORM FEHLER: nichts gemessen";
        }
        string Eine(string name, IEnumerable<Hand> alle)
        {
            var h = alle.ToList();
            var (s, b) = (h.MaxBy(x => x.Schief)!, h.MaxBy(x => x.Beugung)!);
            return string.Create(CultureInfo.InvariantCulture, $"{name} Gelenk seitlich verdreht {s.Schief:0} Grad ({s.Wo}, Grenze {ScharnierSchief}), Beugung {b.Beugung:0} Grad ueber der Grenze ({b.WoBeugung}), Finger mindestens {h.Min(x => x.Abstand):0.0} mm auseinander (Grenze {FingerAbstand}), Rauminhalt {h.Min(x => x.Inhalt) * 100:0} bis {h.Max(x => x.Inhalt) * 100:0} Prozent, Haut am Handgelenk {h.Max(x => x.Haut):0} Grad verdreht (Grenze {HandgelenkHaut})");
        }
        var schlecht = bilder.Count(b => !b.Links.Gut || !b.Rechts.Gut);
        return $"HANDFORM {(schlecht == 0 ? "gut" : "FEHLER")}: in {schlecht} von {bilder.Count} Bildern verformt; {Eine("rechts", bilder.Select(b => b.Rechts))}; {Eine("links", bilder.Select(b => b.Links))}";
    }

    /// <summary>Passt die Waffe zur Hand dieser Figur?</summary>
    public static string BerichtGroesse(bool lang, float hand, float laenge, float hoehe)
    {
        var (von, bis) = lang ? (LangVon, LangBis) : (PistoleVon, PistoleBis);
        var gut = laenge / hand >= von && laenge / hand <= bis && (lang || hoehe / hand <= PistoleHoch);
        return string.Create(CultureInfo.InvariantCulture, $"WAFFENGROESSE {(gut ? "gut" : "FEHLER")}: {laenge * 100:0.0} cm lang, {hoehe * 100:0.0} cm hoch, Hand {hand * 100:0.0} cm; Laenge {laenge / hand:0.00} Haende (Grenze {von:0.0} bis {bis:0.0}), Hoehe {hoehe / hand:0.00}{(lang ? "" : $" (Grenze {PistoleHoch:0.0})")}");
    }
}
