using System.Numerics;
using Lernplattform.Core.Daten;
using static Lernplattform.Core.Spiel.SpielDaten;

namespace Lernplattform.Core.Spiel.Probe;

/// <summary>Ein Haus ohne Ort mit Gehweg, Tuer und Namensschild (nicht betretbar, Phase 8 W8b: Stellwerk).</summary>
public sealed record StadtZierhaus(string Name, Vector3 Schild, Vector3 KastenMin, Vector3 KastenMax, float GehX, float GehZ);

/// <summary>
/// Phase 8 W8b (Weisung P8-20, Nico 4a): Tueren und Gehwege der Stadt, nur Darstellung. Jeder Fussweg endet
/// mittig an einer Tuer auf der Wand: hat das CC0-Modell selbst eine Tuer zum Weg, wird es in x so verschoben,
/// dass sie auf dem Weg sitzt (<c>darstellung.modell_tuer</c> in stadt.json), sonst bekommt das Haus eine Tuer
/// aus einfachen Kaesten (Rahmen, zwei Glasfluegel, Stufe, Vordach).
/// </summary>
public static partial class StadtTueren
{
    public static readonly Vector3 Rahmen = Netz.Farbe("#3A3550");
    public static readonly Vector3 Glas = Netz.Farbe("#7FB8D6");
    public static readonly Vector3 GlasHell = Netz.Farbe("#A5E9F5");
    public static readonly Vector3 Stufe = Netz.Farbe("#8E8AA3");
    public static readonly Vector3 Vordach = Netz.Farbe("#F4B942");

    /// <summary>Abschnitt <c>darstellung</c> aus stadt.json (leer, wenn er fehlt).</summary>
    public static PyObjekt Darstellung(IStadtSicht stadt) => Get(stadt.Daten, "darstellung") as PyObjekt ?? [];

    /// <summary>Versatz des Modells in x, wenn es seine eigene Tuer zum Weg hat; sonst null.</summary>
    public static float? ModellVersatz(IStadtSicht stadt, string ort) =>
        Get(Get(Darstellung(stadt), "modell_tuer") as PyObjekt ?? [], ort) is { } v ? (float)Py.F(v) : null;

    /// <summary>Gehwege mit Tuer an Haeusern ohne Ort (zierwege).</summary>
    public static IEnumerable<PyObjekt> Zierwege(IStadtSicht stadt) =>
        (Get(Darstellung(stadt), "zierwege") as List<object?> ?? []).Select(Objekt);

    /// <summary>Welle A 0.70.0 (Weisung P12-218 Punkt 1): Orte mit Windfang (<c>darstellung.windfang</c> {Ort: true}).</summary>
    public static bool MitWindfang(IStadtSicht stadt, string ort) => Py.Wahr(Get(Get(Darstellung(stadt), "windfang") as PyObjekt ?? [], ort));

    /// <summary>So weit steht der Vorbau vor dem, was an der Tuerstelle am weitesten aus der Fassade ragt.</summary>
    public const float WindfangVor = 0.06f;

    /// <summary>Wandfarbe des Vorbaus (helles Grau, wie Putz) und Farbe seines flachen Dachs.</summary>
    public static readonly Vector3 WindfangWand = Netz.Farbe("#D9D4CA");
    public static readonly Vector3 WindfangDach = Netz.Farbe("#5C6068");

    /// <summary>
    /// Welle A 0.70.0 (Weisung P12-218 Punkt 1 = a): vorderste und tiefste Stelle der Fassade auf der Flaeche des Vorbaus
    /// (9 Spalten ueber Tuer und Rahmen, Hoehen vom Sockel bis zur Tuer). Abstand hinter <paramref name="wand"/>: negativ = ragt
    /// davor. Ohne Treffer (0, 0).
    /// </summary>
    public static (float Vor, float Tief) Ausdehnung(IReadOnlyList<ModellStueck> stuecke, GrafikBibliothek grafik, Vector2 wand, Vector2 aussen, float hoehe)
    {
        var quer = new Vector2(-aussen.Y, aussen.X);
        var halb = HalbeFlaeche + 0.06f;
        float vor = float.MaxValue, tief = float.MinValue;
        for (var i = -4; i <= 4; i++)
        {
            for (var j = 1; j <= 5; j++)
            {
                var p = wand + (quer * (i * halb / 4)) + (aussen * 1f);
                if (Treffer(stuecke, grafik, new Vector3(p.X, (hoehe + 0.12f) * j / 5.5f, p.Y), new Vector3(-aussen.X, 0, -aussen.Y), 2f) is { } t)
                {
                    (vor, tief) = (MathF.Min(vor, t.T - 1f), MathF.Max(tief, t.T - 1f));
                }
            }
        }
        return vor == float.MaxValue ? (0f, 0f) : (vor, MathF.Max(0f, tief));
    }

    /// <summary>
    /// Welle A 0.70.0 (Weisung P12-218 Punkt 1 = a): kleiner Vorbau (Windfang) von <paramref name="hinten"/> (in der Wand) bis
    /// <paramref name="vorn"/>, Breite der Tuer mit Rahmen und Pfeilern, flaches Dach mit Ueberstand; die Tuer (Rahmen, Glas, Stufe,
    /// ohne Vordach) sitzt buendig vorn.
    /// </summary>
    public static void Windfang(List<Teil> teile, Vector2 hinten, Vector2 vorn, Vector2 n, float hoehe, Vector3? rahmen = null)
    {
        var quer = new Vector2(-n.Y, n.X);
        var tiefe = Vector2.Dot(vorn - hinten, n);
        void Q(float a1, float a2, float y1, float y2, float d1, float d2, Vector3 f)
        {
            // a = entlang der Wand, d = nach aussen ab der Vorderseite
            var p1 = vorn + (quer * a1) + (n * d1);
            var p2 = vorn + (quer * a2) + (n * d2);
            teile.Add(new Teil(TeilArt.Quader, MathF.Min(p1.X, p2.X), y1, MathF.Min(p1.Y, p2.Y), MathF.Max(p1.X, p2.X), y2, MathF.Max(p1.Y, p2.Y), f));
        }
        var halb = (StadtSzene.TuerBreite / 2) + 0.12f;
        Q(-halb, halb, 0f, hoehe + 0.12f, -tiefe, -0.005f, WindfangWand);
        Q(-halb - 0.04f, halb + 0.04f, hoehe + 0.12f, hoehe + 0.17f, -tiefe, 0.06f, WindfangDach);
        Tuer(teile, vorn.X, vorn.Y, n, hoehe, 0f, vordach: false, rahmen);
    }

    /// <summary>
    /// Tuer aus Kaesten: Mitte (x, z) auf der Wand, Richtung n zeigt nach aussen. Rahmen, zwei Glasfluegel
    /// mit hellem Oberlicht, Stufe davor, Vordach darueber.
    /// </summary>
    public static void Tuer(List<Teil> teile, float x, float z, Vector2 n, float hoehe, float hinten = 0f, bool vordach = true, Vector3? rahmen = null)
    {
        var b = StadtSzene.TuerBreite;
        var quer = new Vector2(-n.Y, n.X);
        void Q(float a1, float a2, float y1, float y2, float d1, float d2, Vector3 f)
        {
            // a = entlang der Wand, d = nach aussen
            var p1 = new Vector2(x, z) + (quer * a1) + (n * d1);
            var p2 = new Vector2(x, z) + (quer * a2) + (n * d2);
            teile.Add(new Teil(TeilArt.Quader, MathF.Min(p1.X, p2.X), y1, MathF.Min(p1.Y, p2.Y), MathF.Max(p1.X, p2.X), y2, MathF.Max(p1.Y, p2.Y), f));
        }
        var h = hoehe;
        // P8-28: der Rahmen reicht nach hinten bis an die tiefste Stelle der Wand dahinter (kein Spalt)
        Q(-(b / 2) - 0.05f, (b / 2) + 0.05f, 0f, h + 0.05f, -0.02f - hinten, 0.03f, rahmen ?? Rahmen);
        Q(-(b / 2) + 0.03f, -0.015f, 0.02f, h - 0.03f, 0.03f, 0.045f, Glas);
        Q(0.015f, (b / 2) - 0.03f, 0.02f, h - 0.03f, 0.03f, 0.045f, Glas);
        Q(-(b / 2) + 0.06f, -0.04f, h * 0.55f, h - 0.06f, 0.045f, 0.05f, GlasHell);
        Q(0.04f, (b / 2) - 0.06f, h * 0.55f, h - 0.06f, 0.045f, 0.05f, GlasHell);
        Q(-(b / 2) - 0.08f, (b / 2) + 0.08f, 0f, 0.035f, 0.0f, 0.16f, Stufe);
        if (vordach)
        {
            Q(-(b / 2) - 0.12f, (b / 2) + 0.12f, h + 0.05f, h + 0.1f, 0f, 0.3f, Vordach);
        }
    }

    /// <summary>
    /// P8-30: hat das CC0-Modell ueber dem Platz vor der Tuer schon ein Dach (Gewerbehof: gruenes Vordach), kommt kein
    /// eigenes Vordach dazu, sonst steckt eines im anderen. Geprueft mit 15 Strahlen nach oben (quer ueber die Breite des
    /// Vordachs, bis 0,3 vor der Wand), Treffer bis 0,3 ueber der Tuer.
    /// </summary>
    public static bool Ueberdacht(IReadOnlyList<ModellStueck> stuecke, GrafikBibliothek grafik, Vector2 mitte, Vector2 aussen, float hoehe)
    {
        var quer = new Vector2(-aussen.Y, aussen.X);
        var halb = (StadtSzene.TuerBreite / 2) + 0.12f;
        foreach (var a in (ReadOnlySpan<float>)[-halb, -halb / 2, 0f, halb / 2, halb])
        {
            foreach (var d in (ReadOnlySpan<float>)[0.05f, 0.15f, 0.28f])
            {
                var p = mitte + (quer * a) + (aussen * d);
                if (Treffer(stuecke, grafik, new Vector3(p.X, 0.1f, p.Y), Vector3.UnitY, hoehe + 0.2f) is not null)
                {
                    return true;
                }
            }
        }
        return false;
    }

    /// <summary>Rand um die Tuer (Rahmen, Vordach), in dem kein Fenster liegen darf (Weisung P8-28).</summary>
    public const float Rand = 0.05f;

    /// <summary>Halbe Breite der Tuer mit Rahmen und Rand, quer zur Wand.</summary>
    public static float HalbeFlaeche => (StadtSzene.TuerBreite / 2) + 0.05f + Rand;

    /// <summary>Glas eines CC0-Modells: deutlich blau (Fensterscheiben der Pakete, z. B. #BCE2FF, #87AEE5).</summary>
    public static bool IstGlas(Vector3 f) => f.Z >= 0.85f && f.Z - f.X >= 0.2f;

    /// <summary>
    /// Weisung P8-28 (Nico: Tueren sitzen nicht am Haus): die CC0-Modelle fuellen ihren Kasten nicht ganz, ihre
    /// Wand liegt oft hinter der Kastenwand (Vorbau, Vordach, Saeulen). Gemessen mit Strahlen von aussen auf die
    /// Tuerflaeche (9 Spalten ueber die Glasbreite, 4 Hoehen): Tiefe der Tuer hinter der Kastenwand und Tiefe der
    /// hintersten getroffenen Stelle. Steht in der Mitte ein Pfeiler vor der Wand, sitzt die Tuer vor dem Pfeiler
    /// (sonst stuende er mitten in der Tuer), sonst auf der Wand (Mittel der Spalten). Null, wenn das Modell dort fehlt.
    /// </summary>
    public static (float Tiefe, float Hinten)? Wandtiefe(IReadOnlyList<ModellStueck> stuecke, GrafikBibliothek grafik, Vector2 wand, Vector2 aussen, float hoehe)
    {
        var quer = new Vector2(-aussen.Y, aussen.X);
        var halb = (StadtSzene.TuerBreite / 2) - 0.03f;
        var spalten = new List<(int I, float T)>();
        var hinten = 0f;
        for (var i = -4; i <= 4; i++)
        {
            var treffer = new List<float>();
            for (var j = 1; j <= 4; j++)
            {
                var p = wand + (quer * (i * halb / 4)) + (aussen * 0.5f);
                if (Treffer(stuecke, grafik, new Vector3(p.X, hoehe * j / 5f, p.Y), new Vector3(-aussen.X, 0, -aussen.Y), 1.4f) is { } t && t.T - 0.5f >= -0.02f)
                {
                    treffer.Add(t.T - 0.5f);
                }
            }
            if (treffer.Count >= 2)
            {
                spalten.Add((i, Mitte(treffer)));
                hinten = MathF.Max(hinten, treffer.Max());
            }
        }
        if (spalten.Count < 5)
        {
            return null;
        }
        var mittel = Mitte([.. spalten.Select(s => s.T)]);
        var mitteSpalte = spalten.Where(s => s.I == 0).Select(s => (float?)s.T).FirstOrDefault();
        var tiefe = mitteSpalte is { } m && m < mittel - 0.03f ? m : mittel;
        return (MathF.Max(0f, tiefe), MathF.Max(0f, hinten - MathF.Max(0f, tiefe)));
    }

    private static float Mitte(List<float> werte)
    {
        werte.Sort();
        return werte.Count % 2 == 1 ? werte[werte.Count / 2] : (werte[(werte.Count / 2) - 1] + werte[werte.Count / 2]) / 2;
    }

    /// <summary>
    /// Liegt ein Dreieck (a, b, c) auf der Flaeche einer Tuer? Quer zur Wand innerhalb von <see cref="HalbeFlaeche"/>,
    /// unten bis ueber das Vordach (Hoehe + 0,1 + Rand), in der Tiefe zwischen Rand vor der Tuer und Rand hinter der
    /// hintersten Stelle der Wand (mitte = Tuer auf der Wand, aussen = Richtung nach draussen).
    /// </summary>
    public static bool AufTuerFlaeche(Vector3 a, Vector3 b, Vector3 c, Vector2 mitte, Vector2 aussen, float hoehe, float hinten)
    {
        var quer = new Vector2(-aussen.Y, aussen.X);
        float qmin = float.MaxValue, qmax = float.MinValue, dmin = float.MaxValue, dmax = float.MinValue;
        foreach (var p in (ReadOnlySpan<Vector3>)[a, b, c])
        {
            var r = new Vector2(p.X, p.Z) - mitte;
            var q = Vector2.Dot(r, quer);
            var d = -Vector2.Dot(r, aussen);
            (qmin, qmax, dmin, dmax) = (MathF.Min(qmin, q), MathF.Max(qmax, q), MathF.Min(dmin, d), MathF.Max(dmax, d));
        }
        var unten = MathF.Min(a.Y, MathF.Min(b.Y, c.Y));
        return qmax > -HalbeFlaeche && qmin < HalbeFlaeche && unten < hoehe + 0.1f + Rand && dmin < hinten + Rand && dmax > -Rand;
    }

    /// <summary>
    /// Weisung P8-28 (Nico: "Bitte dann die Fenster entfernen, wenn dort eine Tuer ist."): Glas-Dreiecke der
    /// CC0-Stuecke [von, bis), die auf der Tuerflaeche liegen, bekommen die haeufigste Wandfarbe dieses Stuecks
    /// an der Tuer. Das Stueck behaelt Namen und Lage; die umgefaerbte Fassung steht in <paramref name="umgefaerbt"/>.
    /// </summary>
    public static void FensterWeg(List<ModellStueck> stuecke, int von, int bis, GrafikBibliothek grafik, Dictionary<int, GrafikModell> umgefaerbt,
        Vector2 mitte, Vector2 aussen, float hoehe, float hinten)
    {
        for (var i = von; i < bis; i++)
        {
            var gm = umgefaerbt.GetValueOrDefault(i) ?? grafik.Modell(stuecke[i].Name);
            if (gm is null)
            {
                continue;
            }
            var weg = new List<int>();
            var wand = new Dictionary<Vector3, int>();
            for (var d = 0; d < gm.Dreiecke; d++)
            {
                var (a, b, c) = Ecken(gm, d, stuecke[i].Lage);
                var f = new Vector3(gm.Farben[d * 3], gm.Farben[(d * 3) + 1], gm.Farben[(d * 3) + 2]) / 255f;
                if (!AufTuerFlaeche(a, b, c, mitte, aussen, hoehe, hinten))
                {
                    continue;
                }
                if (IstGlas(f))
                {
                    weg.Add(d);
                }
                else
                {
                    wand[f] = wand.GetValueOrDefault(f) + 1;
                }
            }
            if (weg.Count == 0)
            {
                continue;
            }
            // haeufigste Farbe ohne Glas (bei Gleichstand die zuerst gezaehlte), ohne Wand dort Grau
            var farbe = wand.Count > 0 ? wand.MaxBy(w => w.Value).Key : new Vector3(0.56f, 0.57f, 0.6f);
            var farben = (byte[])gm.Farben.Clone();
            foreach (var d in weg)
            {
                farben[d * 3] = (byte)MathF.Round(farbe.X * 255);
                farben[(d * 3) + 1] = (byte)MathF.Round(farbe.Y * 255);
                farben[(d * 3) + 2] = (byte)MathF.Round(farbe.Z * 255);
            }
            umgefaerbt[i] = gm.MitFarben(farben);
        }
    }

    /// <summary>
    /// Eine Tuer eines CC0-Modells an der Fassade einer Tuer (P8-30): Stueck, Dreiecke, Spanne quer zur Wand (A1..A2,
    /// 0 = Mitte der Tuer, positiv in Richtung (-aussen.Y, aussen.X)), Tiefe hinter der Tuer, Oberkante.
    /// </summary>
    public sealed record ModellTuer(int Stueck, List<int> Dreiecke, float A1, float A2, float Tiefe, float Oben)
    {
        public float Mitte => (A1 + A2) / 2;
    }

    /// <summary>Wie weit seitlich (quer zur Wand) Tueren der Modelle als "zweite Tuer" zaehlen (P8-30).</summary>
    public const float NebenTuerWeite = 1.2f;

    private static float Helligkeit(Vector3 f) => (0.2126f * f.X) + (0.7152f * f.Y) + (0.0722f * f.Z);

    /// <summary>
    /// Weisung P8-30 (Nico: "versetzt noch die Hintergrundtuer zu sehen"): Tueren der CC0-Stuecke [von, bis) an der
    /// Fassade der Tuer (mitte, aussen) erkennen. Eine Modell-Tuer ist ein dunkles Rechteck (Helligkeit unter 0,45,
    /// kein Glas; Rahmen, Fluegel und Stufe zusammen, alles unter 0,66) parallel zur Wand, unten am Boden (bis 0,05),
    /// mindestens 0,25 hoch und 0,15 bis 0,55 breit, hoechstens
    /// 0,4 vor bis 0,5 hinter der Tuer und hoechstens <see cref="NebenTuerWeite"/> + 0,3 seitlich. Mit
    /// <paramref name="hell"/> zaehlt jede Farbe und die Breite bis 5,5 (Rolltor der Werkstatt).
    /// </summary>
    public static List<ModellTuer> ModellTueren(IReadOnlyList<ModellStueck> stuecke, int von, int bis, Func<int, GrafikModell?> modell,
        Vector2 mitte, Vector2 aussen, bool hell = false, float weite = NebenTuerWeite, float tief = 0.5f, bool glas = false, float oben = 0.66f)
    {
        var quer = new Vector2(-aussen.Y, aussen.X);
        var ergebnis = new List<ModellTuer>();
        for (var i = von; i < bis; i++)
        {
            if (modell(i) is not { } gm)
            {
                continue;
            }
            // Dreiecke je Ebene (Tiefe auf 0,01 gerundet)
            var ebenen = new SortedDictionary<int, List<(int D, float A1, float A2, float Y1, float Y2)>>();
            for (var d = 0; d < gm.Dreiecke; d++)
            {
                var f = new Vector3(gm.Farben[d * 3], gm.Farben[(d * 3) + 1], gm.Farben[(d * 3) + 2]) / 255f;
                // Fund 262: mit glas zaehlt auch eine Glastuer am Boden (Tuer-Teile des Gebaeude-Editors, Kenney Modular Buildings)
                // Sammelliste 267: das Tuerblatt an der Stelle der Glastuer zaehlt wie die Glastuer (gleiche Erkennung wie vorher)
                var istGlas = IstGlas(f) || IstTuerblatt(f);
                if ((istGlas && !glas) || (!hell && !istGlas && Helligkeit(f) >= 0.45f))
                {
                    continue;
                }
                var (a, b, c) = Ecken(gm, d, stuecke[i].Lage);
                float qmin = float.MaxValue, qmax = float.MinValue, dmin = float.MaxValue, dmax = float.MinValue;
                foreach (var p in (ReadOnlySpan<Vector3>)[a, b, c])
                {
                    var r = new Vector2(p.X, p.Z) - mitte;
                    var q = Vector2.Dot(r, quer);
                    var t = -Vector2.Dot(r, aussen);
                    (qmin, qmax, dmin, dmax) = (MathF.Min(qmin, q), MathF.Max(qmax, q), MathF.Min(dmin, t), MathF.Max(dmax, t));
                }
                var y1 = MathF.Min(a.Y, MathF.Min(b.Y, c.Y));
                var y2 = MathF.Max(a.Y, MathF.Max(b.Y, c.Y));
                // Fund 262: Glas zaehlt nur, wenn es bis zum Boden reicht (Fenster daneben gehoeren nicht zur Tuer)
                if ((glas && istGlas && y1 > 0.05f) || dmax - dmin > 0.02f || dmin < -0.4f || dmax > tief || qmax < -weite - 0.3f || qmin > weite + 0.3f || y1 > 0.7f || qmax - qmin < 0.005f)
                {
                    continue;
                }
                var k = (int)MathF.Round((dmin + dmax) / 2 * 100);
                if (!ebenen.TryGetValue(k, out var liste))
                {
                    ebenen[k] = liste = [];
                }
                liste.Add((d, qmin, qmax, y1, y2));
            }
            foreach (var (k, liste) in ebenen)
            {
                // Tueren bestehen aus mehreren Stuecken (Rahmen, Fluegel, Stufe): seitlich zusammenhaengende Dreiecke
                // einer Ebene, die ganz unter 0,66 liegen, zu Rechtecken fassen
                var unten = liste.Where(e => e.Y2 <= oben).OrderBy(e => e.A1).ToList();
                var gruppe = new List<(int D, float A1, float A2, float Y1, float Y2)>();
                var rechts = float.MinValue;
                void Fertig()
                {
                    if (gruppe.Count == 0)
                    {
                        return;
                    }
                    float a1 = gruppe.Min(g => g.A1), a2 = gruppe.Max(g => g.A2), y1 = gruppe.Min(g => g.Y1), y2 = gruppe.Max(g => g.Y2);
                    if (y1 <= 0.05f && y2 >= 0.25f && a2 - a1 >= 0.15f && a2 - a1 <= (hell ? 5.5f : glas ? GlasTuerBreit : 0.55f))
                    {
                        ergebnis.Add(new ModellTuer(i, [.. gruppe.Select(g => g.D)], a1, a2, k / 100f, y2));
                    }
                    gruppe.Clear();
                }
                foreach (var e in unten)
                {
                    if (gruppe.Count > 0 && e.A1 > rechts + 0.01f)
                    {
                        Fertig();
                    }
                    gruppe.Add(e);
                    rechts = gruppe.Max(g => g.A2);
                }
                Fertig();
            }
        }
        return ergebnis;
    }

    /// <summary>Breiteste Glastuer eines Editor-Teils (Kenney "building-door": 0,75).</summary>
    public const float GlasTuerBreit = 0.8f;

    /// <summary>
    /// Fund 262 (Weisung P12-122): so nah muss ein Tuerpunkt an der Mitte einer CC0-Tuer eines Stadt-Modells liegen, damit
    /// sie die Tuer ist (Einrasten im Werkzeug setzt den Punkt genau auf die Mitte, auf 0,01 gerundet).
    /// </summary>
    public const float EigeneTuerFang = 0.02f;

    /// <summary>
    /// Weisung P12-640 (Chat-Fund Filiale Stufe 1: schwarze Keile, Griff ueber dem Tuerblatt): eine dunkle Tuer eines Stadt-Modells,
    /// die breiter ist als dies, ist mit dem Haus gedehnt (Kenney-Tueren sonst 0,29 bis 0,34; Filiale 0,47) und wird nicht als Tuer
    /// benutzt; dort zeichnet das Spiel eine eigene Tuer mit glattem Tuerfeld (<see cref="Tuerfeld"/>).
    /// </summary>
    public const float GedehntAb = 0.4f;

    /// <summary>Fund 262: so weit (zur Wand hin) darf die Wand unter einer gezeichneten Tuer von ihrer Flaeche abweichen.</summary>
    public const float BuendigGrenze = 0.01f;

    /// <summary>Halbe Breite der gezeichneten Tuer samt Rahmen (<see cref="Tuer"/>).</summary>
    public static float HalbRahmen => (StadtSzene.TuerBreite / 2) + 0.05f;

    /// <summary>Hat das Modell eigene Glastueren am Boden (Gebaeude aus dem Gebaeude-Editor, Modellname "bau:…")?</summary>
    public static bool MitGlasTuer(string modell) => modell.StartsWith(Lernplattform.Core.Stadtbau.Bauteile.ModellPraefix, StringComparison.Ordinal);

    /// <summary>Gegenprobe Fund 262: Tuer wie bis A 0.54.0 (immer eine gezeichnete Tuer, nur in Tests, je Ablauf).</summary>
    public static bool EigeneTuerAltFuerTests { get => EigeneAlt.Value; set => EigeneAlt.Value = value; }
    private static readonly AsyncLocal<bool> EigeneAlt = new();

    /// <summary>
    /// Fund 262 (Weisung P12-122, Nico: Tueren glitchen in der Fassade): die eigene Tuer des Modells an der Tuerstelle
    /// (Wandpunkt <paramref name="wand"/>, Richtung <paramref name="aussen"/>), falls es eine gibt. Stadt-Modelle: eine
    /// dunkle CC0-Tuer genau an der Stelle (bis <see cref="EigeneTuerFang"/>). Gebaeude aus dem Editor (<paramref name="glas"/>):
    /// jede Glastuer am Boden, die eine gezeichnete Tuer samt Rahmen ueberdecken wuerde (die naechste). Dann zeichnet das
    /// Spiel keine zweite Tuer darueber.
    /// </summary>
    /// <param name="gedehnt">auch eine gedehnte Tuer des Modells (wie vor Weisung P12-640; fuer <see cref="StadtTuer.Vorher"/>)</param>
    public static ModellTuer? EigeneTuer(IReadOnlyList<ModellStueck> stuecke, int von, int bis, Func<int, GrafikModell?> modell, Vector2 wand, Vector2 aussen, bool glas,
        bool gedehnt = false)
    {
        if (EigeneAlt.Value)
        {
            return null;
        }
        var fang = glas ? HalbRahmen : EigeneTuerFang;
        var gefunden = ModellTueren(stuecke, von, bis, modell, wand, aussen, weite: fang + GlasTuerBreit, glas: glas)
            .Where(t => glas ? t.A1 < fang && t.A2 > -fang : MathF.Abs(t.Mitte) <= fang && (Tuerfeld.IstAlt || gedehnt || t.A2 - t.A1 <= GedehntAb))
            // S 0.31.0: Mitte auf 0,01 gerundet, sonst gewinnt bei einem Tuerblatt mit Vorder- und Rueckseite (Halle) die Seite,
            // deren Mitte im Rechnen zufaellig naeher an 0 liegt; gleich weit = die vordere Flaeche
            .OrderBy(t => glas && !GlasOderBlatt(t) ? 1 : 0).ThenBy(t => MathF.Round(MathF.Abs(t.Mitte) * 100)).ThenBy(t => t.Tiefe).FirstOrDefault();
        if (gefunden is not null || glas || GlastuerAlt.Value)
        {
            return gefunden;
        }
        // Sammelliste 276 (A 0.59.1): Stadt-Modell mit Glastuer im Rahmen (Kenney Commercial): liegt der Tuerpunkt genau auf der
        // Mitte der Glastuer (bis EigeneTuerFang), ist sie die Tuer. Nur zusaetzlich: wo vorher eine dunkle Tuer gefunden wurde,
        // bleibt sie; ohne Treffer bleibt null (Fassung 0 unveraendert)
        return Tuergruppen(stuecke, von, bis, modell, wand, aussen, weite: EigeneTuerFang + GlasTuerBreit, glas: false)
            .Where(t => t.Glas && MathF.Abs(t.Tuer.Mitte) <= EigeneTuerFang).Select(t => t.Tuer).FirstOrDefault();

        // S 0.31.0: mit glas zuerst eine Tuer aus Glas oder Tuerblatt (Halle: der dunkle Rahmen des Tuerteils davor zaehlt nicht)
        bool GlasOderBlatt(ModellTuer t) => modell(t.Stueck) is { } m && t.Dreiecke.Count > 0
            && (IstGlas(m.Farbe(t.Dreiecke[0])) || IstTuerblatt(m.Farbe(t.Dreiecke[0])));
    }

    /// <summary>Gegenprobe Sammelliste 276: keine Glastuer an Stadt-Modellen als eigene Tuer (wie bis A 0.59.0, nur in Tests).</summary>
    public static bool GlastuerAltFuerTests { get => GlastuerAlt.Value; set => GlastuerAlt.Value = value; }
    private static readonly AsyncLocal<bool> GlastuerAlt = new();

    /// <summary>Wie weit (seitlich) ein dunkler Rahmen bzw. eine Laibung von der Glastuer liegen darf, um zu ihr zu gehoeren.</summary>
    public const float RahmenAbstand = 0.1f;

    /// <summary>
    /// Sammelliste 276 (Weisung P12-164): die Tueren eines Modells an einer Fassade, je Tuer genau EINE Gruppe (Glastuer bzw.
    /// Tuerblatt bis zum Boden oder dunkle Tuer), ohne Laibungen, Rahmen und Schaufenster. Grundlage sind die Gruppen von
    /// <see cref="ModellTueren"/> (mit Glas):
    /// <list type="bullet">
    /// <item>Glas oder Tuerblatt bis zum Boden ist eine Tuer, bei Stadt-Modellen (ohne <paramref name="glas"/>) nur mit einem
    /// dunklen Rahmen bzw. einer Laibung daneben (bis <see cref="RahmenAbstand"/>, nicht tiefer als das Glas); Glas ohne Rahmen
    /// (Schaufenster bis zum Boden, Kaufhaus-Galerie) ist keine Tuer.</item>
    /// <item>Eine dunkle Gruppe ist Rahmen oder Laibung einer Glastuer (keine eigene Tuer), wenn eine Glastuer bis
    /// <see cref="RahmenAbstand"/> daneben liegt und nicht weiter vorne; sonst ist sie selbst eine Tuer.</item>
    /// <item>Gruppen gleicher Spanne in mehreren Ebenen (Vorder- und Rueckseite eines Tuerblatts) zaehlen einmal (die vordere).</item>
    /// </list>
    /// Glas = die Gruppe ist Glas oder Tuerblatt.
    /// </summary>
    public static List<(ModellTuer Tuer, bool Glas)> Tuergruppen(IReadOnlyList<ModellStueck> stuecke, int von, int bis, Func<int, GrafikModell?> modell,
        Vector2 mitte, Vector2 aussen, float weite, bool glas, float tief = 0.6f)
    {
        bool IstGlasGruppe(ModellTuer t) => modell(t.Stueck) is { } m && t.Dreiecke.Count > 0
            && (IstGlas(m.Farbe(t.Dreiecke[0])) || IstTuerblatt(m.Farbe(t.Dreiecke[0])));
        var alle = ModellTueren(stuecke, von, bis, modell, mitte, aussen, weite: weite, tief: tief, glas: true)
            .Select(t => (Tuer: t, Glas: IstGlasGruppe(t))).ToList();
        static float Luecke(ModellTuer a, ModellTuer b) => MathF.Max(a.A1 - b.A2, b.A1 - a.A2);
        var dunkel = alle.Where(t => !t.Glas).Select(t => t.Tuer).ToList();
        var glasTueren = alle.Where(t => t.Glas && t.Tuer.A2 - t.Tuer.A1 <= GlasTuerBreit
            && (glas || dunkel.Any(d => Luecke(d, t.Tuer) <= RahmenAbstand && d.Tiefe <= t.Tuer.Tiefe + 0.01f))).Select(t => t.Tuer).ToList();
        var ergebnis = new List<(ModellTuer, bool)>();
        foreach (var t in glasTueren.OrderBy(t => t.Tiefe))
        {
            if (!ergebnis.Any(e => MathF.Abs(e.Item1.A1 - t.A1) <= 0.02f && MathF.Abs(e.Item1.A2 - t.A2) <= 0.02f))
            {
                ergebnis.Add((t, true));
            }
        }
        foreach (var d in dunkel.OrderBy(t => t.Tiefe))
        {
            if (d.A2 - d.A1 > 0.55f || glasTueren.Any(g => Luecke(d, g) <= RahmenAbstand && d.Tiefe <= g.Tiefe + 0.01f)
                || ergebnis.Any(e => Luecke(e.Item1, d) < -0.02f))
            {
                continue;
            }
            ergebnis.Add((d, false));
        }
        return [.. ergebnis.OrderBy(e => e.Item1.Mitte)];
    }

    /// <summary>
    /// Bildpruefung P12-640 Runde 2 (Chat-Fund Filiale Stufe 2: "Glas-Doppeltuer des Modells"): zwei Glasfluegel bis zum Boden
    /// nebeneinander (je 0,12 bis 0,3 breit, Spalt hoechstens 0,06, gleiche Tiefe) ohne dunklen Rahmen; <see cref="Tuergruppen"/>
    /// zaehlt Glas ohne Rahmen nicht als Tuer (Schaufenster). Spanne quer zu <paramref name="mitte"/>, beide Fluegel als eine Tuer.
    /// </summary>
    public static List<ModellTuer> GlasDoppeltueren(IReadOnlyList<ModellStueck> stuecke, int von, int bis, Func<int, GrafikModell?> modell,
        Vector2 mitte, Vector2 aussen, float weite)
    {
        var glas = ModellTueren(stuecke, von, bis, modell, mitte, aussen, weite: weite, tief: 0.6f, glas: true)
            .Where(t => modell(t.Stueck) is { } m && t.Dreiecke.Count > 0 && IstGlas(m.Farbe(t.Dreiecke[0])) && t.A2 - t.A1 is >= 0.12f and <= 0.3f)
            .OrderBy(t => t.A1).ToList();
        var ergebnis = new List<ModellTuer>();
        for (var i = 0; i + 1 < glas.Count; i++)
        {
            var (a, b) = (glas[i], glas[i + 1]);
            if (a.Stueck == b.Stueck && b.A1 - a.A2 is >= 0f and <= 0.06f && MathF.Abs(a.Tiefe - b.Tiefe) <= 0.01f)
            {
                ergebnis.Add(new ModellTuer(a.Stueck, [.. a.Dreiecke, .. b.Dreiecke], a.A1, b.A2, a.Tiefe, MathF.Max(a.Oben, b.Oben)));
                i++;
            }
        }
        return ergebnis;
    }

    /// <summary>
    /// Sammelliste 292 (Weisung P12-196, Nico 4a): eine gewaehlte Tuer-Farbe faerbt die Tuer eines Stadt-Modells: nur die
    /// Dreiecke der Tuer (Tuerblatt bzw. Glas der Glastuer), Rahmen und Fenster daneben bleiben. Ohne gewaehlte Farbe wird diese
    /// Funktion nie gerufen (die Tuer bleibt wie im Modell).
    /// </summary>
    public static void ModellTuerFaerben(IReadOnlyList<ModellStueck> stuecke, Func<int, GrafikModell?> modell, Dictionary<int, GrafikModell> umgefaerbt,
        ModellTuer tuer, Vector3 farbe)
    {
        if (modell(tuer.Stueck) is not { } gm)
        {
            return;
        }
        umgefaerbt[tuer.Stueck] = TuerFaerben(gm, (byte[])gm.Farben.Clone(), tuer.Dreiecke, farbe);
    }

    /// <summary>
    /// Weisung P12-1037 (Spiel = Werkzeug): alle Dreiecke in einer Tuer-Farbe (Tuerblatt der Werkzeug-Tuer) gleich im Modell in
    /// <paramref name="farbe"/>, auch ohne gesetzte Tuer (Vorschau des Gebaeude-Editors hat keine Strasse und darum keine Tuer).
    /// Im Spiel faerbt <see cref="TuerblattSetzen"/> danach dieselben Dreiecke noch einmal gleich (nichts aendert sich).
    /// </summary>
    public static GrafikModell TuerblattFaerben(GrafikModell gm, Vector3 farbe)
    {
        var liste = Enumerable.Range(0, gm.Dreiecke).Where(d => IstTuerblatt(gm.Farbe(d))).ToList();
        return liste.Count == 0 ? gm : TuerFaerben(gm, (byte[])gm.Farben.Clone(), liste, farbe);
    }

    /// <summary>Gegenprobe P12-1037: eigene Tuer-Farbe auch im Dreieck (nicht mehr als Tuer erkennbar; nur Tests, je Ablauf).</summary>
    public static bool TuerMarkeAusFuerTests { get => TuerMarkeAus.Value; set => TuerMarkeAus.Value = value; }
    private static readonly AsyncLocal<bool> TuerMarkeAus = new();

    /// <summary>
    /// Die Dreiecke <paramref name="dreiecke"/> eines Modells in der Tuer-Farbe <paramref name="farbe"/>. Eine feste Tuer-Farbe
    /// (<see cref="IstTuerblatt"/>) bekommen Dreieck und Ecken wie bisher. Weisung P12-1037 (eigene Tuer-Farbe): das Dreieck behaelt
    /// zum Erkennen die Farbe des <see cref="Tuerblatt"/> (so bleibt es fuer Glas, Licht, Pflanzen, Hausfarben und Texturen eine
    /// Tuer), nur seine Ecken bekommen die eigene Farbe (gezeichnet wird mit den Eckfarben). Gegenprobe
    /// <see cref="TuerMarkeAusFuerTests"/>: auch das Dreieck bekommt die eigene Farbe (nur Tests, je Ablauf).
    /// </summary>
    private static GrafikModell TuerFaerben(GrafikModell gm, byte[] farben, IEnumerable<int> dreiecke, Vector3 farbe)
    {
        var eigene = !IstTuerblatt(farbe) && !TuerMarkeAus.Value;
        var marke = eigene ? Tuerblatt : farbe;
        var liste = dreiecke as IReadOnlyCollection<int> ?? [.. dreiecke];
        foreach (var d in liste)
        {
            farben[d * 3] = (byte)MathF.Round(marke.X * 255);
            farben[(d * 3) + 1] = (byte)MathF.Round(marke.Y * 255);
            farben[(d * 3) + 2] = (byte)MathF.Round(marke.Z * 255);
        }
        var neu = gm.MitFarben(farben);
        if (!eigene)
        {
            return neu;
        }
        byte[] eck;
        if (neu.EckFarben is { } e)
        {
            eck = (byte[])e.Clone();
        }
        else
        {
            eck = new byte[neu.Farben.Length * 3];
            for (var d = 0; d < neu.Dreiecke; d++)
            {
                for (var k = 0; k < 3; k++)
                {
                    Array.Copy(neu.Farben, d * 3, eck, (d * 9) + (k * 3), 3);
                }
            }
        }
        var c = new[] { (byte)MathF.Round(farbe.X * 255), (byte)MathF.Round(farbe.Y * 255), (byte)MathF.Round(farbe.Z * 255) };
        foreach (var d in liste)
        {
            for (var k = 0; k < 3; k++)
            {
                Array.Copy(c, 0, eck, (d * 9) + (k * 3), 3);
            }
        }
        return new GrafikModell(neu.Name, neu.Ecken, neu.Farben, eck);
    }

    /// <summary>Sammelliste 267: Farbe des Tuerblatts an der Glastuer eines Gebaeudes aus dem Editor (dunkles Holz).</summary>
    public static readonly Vector3 Tuerblatt = Netz.Farbe("#4A3426");

    /// <summary>Das Tuerblatt als Farbe je Dreieck (R, G, B), z. B. fuer das Tuerblatt im Tuerteil einer Halle.</summary>
    public static byte[] TuerblattBytes => [0x4A, 0x34, 0x26];

    /// <summary>Hat ein Dreieck genau die Farbe des Tuerblatts (auf ein Byte genau)?</summary>
    public static bool IstTuerblatt(Vector3 f) => TuerblattFarben.Any(t => Vector3.Distance(f, t) < 0.5f / 255f);

    /// <summary>Alle Farben, die ein Tuerblatt haben kann (Tuer-Varianten, Nico 10.11.2026).</summary>
    private static readonly Vector3[] TuerblattFarben = [.. Gebaeudefarben.TuerVarianten.Select(v => Netz.Farbe(v.Wert))];

    /// <summary>Sammelliste 267: Farbe der Klinke (Messing).</summary>
    public static readonly Vector3 Klinke = Netz.Farbe("#D8B85A");

    /// <summary>Groesse der Klinke (quer, hoch) und wie weit sie vor dem Tuerblatt steht.</summary>
    public const float KlinkeBreit = 0.05f;
    public const float KlinkeHoch = 0.025f;
    public const float KlinkeVor = 0.025f;

    /// <summary>Gegenprobe Sammelliste 267: Glastuer wie in A 0.55.0 (bleibt Glas, keine Klinke).</summary>
    public static bool TuerblattAltFuerTests { get => TuerblattAlt.Value; set => TuerblattAlt.Value = value; }
    private static readonly AsyncLocal<bool> TuerblattAlt = new();

    /// <summary>
    /// Sammelliste 267 (Weisung P12-129, Nico: die Glastuer der Editor-Tuerteile sieht aus der Naehe wie ein Fenster aus):
    /// die eigene Glastuer <paramref name="tuer"/> wird zum dunklen <see cref="Tuerblatt"/> (nur ihre Dreiecke, Rahmen
    /// und Fenster daneben bleiben), dazu eine Klinke auf der Seite zur naeheren Kante (rechts, wenn die Tuer mittig sitzt).
    /// Das Tuerblatt bleibt genau in der Ebene der Glastuer (0,1 hinter der Fassade, Regel 262 unveraendert), die Klinke
    /// steht <see cref="KlinkeVor"/> davor und damit noch in der Laibung. Kein neuer Zeichenaufruf (Kasten im Stadtnetz).
    /// </summary>
    public static void TuerblattSetzen(List<Teil> teile, IReadOnlyList<ModellStueck> stuecke, Func<int, GrafikModell?> modell,
        Dictionary<int, GrafikModell> umgefaerbt, ModellTuer tuer, Vector2 wand, Vector2 aussen, Vector3? farbe = null)
    {
        var blatt = farbe ?? Tuerblatt;
        if (TuerblattAlt.Value || modell(tuer.Stueck) is not { } gm)
        {
            return;
        }
        var farben = (byte[])gm.Farben.Clone();
        var quer = new Vector2(-aussen.Y, aussen.X);
        var alle = new HashSet<int>(tuer.Dreiecke);
        // S 0.31.0 (Halle): das Tuerblatt im Tuerteil der Halle hat schon die Farbe des Tuerblatts und liegt in mehreren Ebenen
        // (Rahmen vorn, Fuellung etwas tiefer, Rueckseite); alle diese Dreiecke auf der Tuer bekommen die gewaehlte Farbe.
        // Glastueren der Wohnhaeuser haben vorher keine solchen Dreiecke (nichts aendert sich).
        for (var d = 0; d < gm.Dreiecke; d++)
        {
            if (alle.Contains(d) || !IstTuerblatt(new Vector3(gm.Farben[d * 3], gm.Farben[(d * 3) + 1], gm.Farben[(d * 3) + 2]) / 255f))
            {
                continue;
            }
            var (a, b, c) = Ecken(gm, d, stuecke[tuer.Stueck].Lage);
            var m = (a + b + c) / 3;
            var r = new Vector2(m.X, m.Z) - wand;
            var q = Vector2.Dot(r, quer);
            var t = -Vector2.Dot(r, aussen);
            if (q >= tuer.A1 - 0.05f && q <= tuer.A2 + 0.05f && t >= tuer.Tiefe - 0.05f && t <= tuer.Tiefe + 0.15f && m.Y <= tuer.Oben + 0.1f)
            {
                alle.Add(d);
            }
        }
        umgefaerbt[tuer.Stueck] = TuerFaerben(gm, farben, alle, blatt);
        // Weisung P12-1030 Punkt 2: das Tuerteil bringt seine Klinke schon mit (Werkzeug und Spiel gleich), keine zweite
        var klinke = new byte[] { (byte)MathF.Round(Klinke.X * 255), (byte)MathF.Round(Klinke.Y * 255), (byte)MathF.Round(Klinke.Z * 255) };
        for (var d = 0; d < gm.Dreiecke; d++)
        {
            if (gm.Farben.AsSpan(d * 3, 3).SequenceEqual(klinke))
            {
                var (a, b, c) = Ecken(gm, d, stuecke[tuer.Stueck].Lage);
                var m = (a + b + c) / 3;
                var r = new Vector2(m.X, m.Z) - wand;
                var t = -Vector2.Dot(r, aussen);
                if (Vector2.Dot(r, quer) is var q && q >= tuer.A1 - 0.05f && q <= tuer.A2 + 0.05f && t >= tuer.Tiefe - 0.1f && t <= tuer.Tiefe + 0.15f
                    && m.Y <= tuer.Oben + 0.1f)
                {
                    return;
                }
            }
        }
        // Klinke 0,06 vor der Kante, auf der Seite, auf der weniger Tuer liegt (Kenney-Tueren sind mittig: Seite +quer)
        var seite = tuer.A2 - 0.06f - (KlinkeBreit / 2);
        var mitte = wand + (quer * seite) - (aussen * tuer.Tiefe);
        var y = MathF.Min(tuer.Oben * 0.45f, 0.3f);
        var p1 = mitte - (quer * (KlinkeBreit / 2));
        var p2 = mitte + (quer * (KlinkeBreit / 2)) + (aussen * KlinkeVor);
        teile.Add(new Teil(TeilArt.Quader, MathF.Min(p1.X, p2.X), y, MathF.Min(p1.Y, p2.Y), MathF.Max(p1.X, p2.X), y + KlinkeHoch, MathF.Max(p1.Y, p2.Y), Klinke));
    }

    /// <summary>
    /// Fund 262: Gruende, warum eine gezeichnete Tuer (nicht die eigene des Modells) nicht sauber sitzt, leer = bündig.
    /// Strahlen von aussen auf die ganze Flaeche samt Rahmen (9 Spalten, 3 Hoehen ueber dem Sockel): jede Stelle der Wand liegt hoechstens
    /// <see cref="BuendigGrenze"/> vor oder hinter der Tuer (sonst steckt der Rahmen in der Wand oder steht vor einer Nische),
    /// die Wand fehlt an keiner Stelle, und keine noch sichtbare Tuer des Modells (auch Glastuer) liegt unter ihr.
    /// </summary>
    public static List<string> NichtBuendig(StadtSzene szene, StadtTuer tuer)
    {
        var gruende = new List<string>();
        // Haus aus Kaesten (ohne CC0-Stuecke): die Tuer sitzt genau auf der Kastenwand; Windfang: der Vorbau ist buendig gebaut
        if (tuer.NicoModell || tuer.Windfang || szene.Grafik is null || HausVon(szene, tuer) is not { } haus || haus.StueckeBis == haus.StueckeVon)
        {
            return gruende;
        }
        var stuecke = Enumerable.Range(haus.StueckeVon, haus.StueckeBis - haus.StueckeVon)
            .Select(i => szene.Stuecke[i]).ToList();
        // A 1.51.0 (Weisung P12-640): geprueft wird Nicos Punkt wie vorher (StadtTuer.Vorher), nicht die Tuer, die das Spiel daraus macht
        // (gerueckt, auf der Platte des Tuerfelds oder auf der Tuer des Modells): Nico sieht im Werkzeug weiter, wo eine Tuer nicht passt
        var mitte = tuer.NicoMitte;
        gruende.AddRange(Flaeche(stuecke, szene.Grafik, mitte, tuer.Aussen, tuer.Hoehe));
        var halb = HalbRahmen;
        if (ModellTueren(szene.Stuecke, haus.StueckeVon, haus.StueckeBis, szene.ModellAn, mitte, tuer.Aussen, weite: halb + GlasTuerBreit, glas: true)
            .Any(t => t.A1 < halb && t.A2 > -halb && !InWandfarbeSichtbar(szene, t, mitte, tuer.Aussen)))
        {
            gruende.Add("tuer");
        }
        return gruende;
    }

    /// <summary>
    /// Fund 262, Welle A 0.58.0 (Weisung P12-148 Frage 4 = a): die Flaeche einer gezeichneten Tuer (Mitte, Richtung, Hoehe) vor den
    /// Stuecken eines Hauses: Strahlen von aussen (9 Spalten ueber Tuer und Rahmen, 3 Hoehen ueber dem Sockel). Gruende "vorne"
    /// (die Wand steht irgendwo mehr als <see cref="BuendigGrenze"/> vor der Tuer), "hinten" (Nische dahinter), "fehlt" (Loch);
    /// leer = glatt. <see cref="NichtBuendig"/> nutzt dieselbe Rechnung, das Werkzeug sucht damit glatte Stellen.
    /// </summary>
    public static List<string> Flaeche(IReadOnlyList<ModellStueck> stuecke, GrafikBibliothek grafik, Vector2 mitte, Vector2 aussen, float hoehe)
    {
        var gruende = new List<string>();
        var quer = new Vector2(-aussen.Y, aussen.X);
        var halb = HalbRahmen;
        float vorne = 0f, hinten = 0f;
        var fehlt = false;
        for (var i = -4; i <= 4; i++)
        {
            // j = 1 (Hoehe 0,09) liegt im Sockel, den fast jedes CC0-Modell hat (0,035 bis 0,07 vor der Wand); davor steht
            // die Stufe der Tuer (E1: zaehlt nicht, sonst liesse sich an kaum einem Haus eine Tuer setzen)
            for (var j = 2; j <= 4; j++)
            {
                var p = mitte + (quer * (i * halb / 4)) + (aussen * 0.5f);
                if (Treffer(stuecke, grafik, new Vector3(p.X, hoehe * j / 5f, p.Y), new Vector3(-aussen.X, 0, -aussen.Y), 1.4f) is { } t)
                {
                    var d = t.T - 0.5f;
                    (vorne, hinten) = (MathF.Min(vorne, d), MathF.Max(hinten, d));
                }
                else
                {
                    fehlt = true;
                }
            }
        }
        if (vorne < -BuendigGrenze)
        {
            gruende.Add("vorne");
        }
        if (hinten > BuendigGrenze)
        {
            gruende.Add("hinten");
        }
        if (fehlt)
        {
            gruende.Add("fehlt");
        }
        return gruende;
    }

    /// <summary>
    /// Haus einer Tuer: der Ort selbst (Haus-Kennung = Ort), sonst das Haus ohne Ort dieses Modells ("modell#n"), dessen
    /// Kasten die Tuer beruehrt (bis 0,05).
    /// </summary>
    public static StadtHaus? HausVon(StadtSzene szene, StadtTuer tuer) =>
        szene.Haeuser.FirstOrDefault(h => h.Id == tuer.Ort)
        ?? szene.Haeuser.FirstOrDefault(h => h.Id.StartsWith(tuer.Ort + "#", StringComparison.Ordinal)
            && h.Min.X - 0.05f <= tuer.Mitte.X && tuer.Mitte.X <= h.Max.X + 0.05f && h.Min.Z - 0.05f <= tuer.Mitte.Y && tuer.Mitte.Y <= h.Max.Z + 0.05f);

    private static bool InWandfarbeSichtbar(StadtSzene szene, ModellTuer t, Vector2 mitte, Vector2 aussen) =>
        InWandfarbe(szene.ModellAn(t.Stueck)!, szene.Stuecke[t.Stueck].Lage, t, mitte, aussen);

    /// <summary>
    /// Weisung P8-30 (Nico: "bei einigen Tueren sind dann versetzt noch die Hintergrundtuer zu sehen"): Tueren der
    /// CC0-Stuecke [von, bis) neben einer eigenen Tuer (bis <paramref name="weite"/> seitlich) bekommen samt ihrem Rahmen
    /// die Farbe der Wand um sie herum, damit an jedem Haus nur eine Tuer zu sehen ist.
    /// </summary>
    public static void TuerenWeg(List<ModellStueck> stuecke, int von, int bis, GrafikBibliothek grafik, Dictionary<int, GrafikModell> umgefaerbt,
        Vector2 mitte, Vector2 aussen, float weite = NebenTuerWeite, float tief = 0.5f)
    {
        GrafikModell? An(int i) => umgefaerbt.GetValueOrDefault(i) ?? grafik.Modell(stuecke[i].Name);
        // A 1.51.0 (P12-633, Zuhause Zweizimmer/Altbau): die Tueren der Haeuser house_type* sind hoeher als 0,66 (0,68); sie blieben
        // neben der gezeichneten Tuer als zweite Tuer stehen
        foreach (var t in ModellTueren(stuecke, von, bis, An, mitte, aussen, weite: weite, tief: tief, oben: TuerenWegAlt.Value ? 0.66f : TuerenWegOben)
            .Where(t => t.A2 > -weite && t.A1 < weite))
        {
            var gm = An(t.Stueck)!;
            var lage = stuecke[t.Stueck].Lage;
            var farbe = Wandfarbe(gm, lage, t, mitte, aussen);
            var farben = (byte[])gm.Farben.Clone();
            foreach (var d in t.Dreiecke.Concat(TuerRahmen(gm, lage, t, mitte, aussen)))
            {
                farben[d * 3] = (byte)MathF.Round(farbe.X * 255);
                farben[(d * 3) + 1] = (byte)MathF.Round(farbe.Y * 255);
                farben[(d * 3) + 2] = (byte)MathF.Round(farbe.Z * 255);
            }
            umgefaerbt[t.Stueck] = gm.MitFarben(farben);
        }
    }

    /// <summary>Gegenprobe P12-633: keine Platten ueber weggenommenen Tueren und Fenstern (wie bis A 1.50.0; nur Tests, je Ablauf).</summary>
    public static bool AbdeckenAltFuerTests { get => AbdeckenAlt.Value; set => AbdeckenAlt.Value = value; }
    private static readonly AsyncLocal<bool> AbdeckenAlt = new();

    /// <summary>
    /// Welle A 1.51.0 (Weisung P12-633, Nico-Fund Bild 5 Zuhause Altbau): <see cref="TuerenWeg"/> und <see cref="FensterWeg"/>
    /// faerben Tuer und Glas nur in Wandfarbe; Laibung, Rahmen und Luecke im Sockel blieben als zweiter Umriss neben der
    /// gezeichneten Tuer stehen, und ein Fenster, das die Tuer halb ueberdeckt, blieb als Nische hinter ihr. Darueber kommt jetzt je
    /// Stelle eine flache Platte auf die Fassade: unten in der Farbe des Sockels (falls das Modell einen hat), darueber in der
    /// Wandfarbe daneben. Abgedeckt werden die Tueren des Modells bis <paramref name="weite"/> neben der Tuer und jedes Fenster,
    /// das die Tuer (samt Rahmen) seitlich schneidet. Zurueck: Anzahl der Platten-Stellen.
    /// </summary>
    public static int Abdecken(List<Teil> teile, List<ModellStueck> stuecke, int von, int bis, GrafikBibliothek grafik, Vector2 mitte, Vector2 aussen,
        float hoehe, float weite = NebenTuerWeite, Tuerfeld.Feld? feld = null)
    {
        if (AbdeckenAlt.Value || bis <= von)
        {
            return 0;
        }
        var quer = new Vector2(-aussen.Y, aussen.X);
        var halbTuer = (StadtSzene.TuerBreite / 2) + 0.05f;
        var stellen = new List<(float A1, float A2, float Oben)>();
        GrafikModell? Original(int i) => grafik.Modell(stuecke[i].Name);
        foreach (var t in ModellTueren(stuecke, von, bis, Original, mitte, aussen, weite: weite, oben: TuerenWegOben).Where(t => t.A2 > -weite && t.A1 < weite))
        {
            // die Tuer des Modells genau an der gezeichneten Tuer deckt diese selbst ab
            if (t.A2 < -halbTuer - 0.02f || t.A1 > halbTuer + 0.02f)
            {
                stellen.Add((t.A1 - AbdeckRand, t.A2 + AbdeckRand, t.Oben + AbdeckRand));
            }
        }
        // Fenster (Glas), das die Tuer samt Rahmen seitlich schneidet: ganze Glasflaeche je Stueck und Ebene
        for (var i = von; i < bis; i++)
        {
            if (Original(i) is not { } gm)
            {
                continue;
            }
            var glas = new List<(float Q1, float Q2, float Y1, float Y2)>();
            for (var d = 0; d < gm.Dreiecke; d++)
            {
                if (!IstGlas(gm.Farbe(d)))
                {
                    continue;
                }
                var (a, b, c) = Ecken(gm, d, stuecke[i].Lage);
                float q1 = float.MaxValue, q2 = float.MinValue, t1 = float.MaxValue, t2 = float.MinValue;
                foreach (var p in (ReadOnlySpan<Vector3>)[a, b, c])
                {
                    var r = new Vector2(p.X, p.Z) - mitte;
                    (q1, q2) = (MathF.Min(q1, Vector2.Dot(r, quer)), MathF.Max(q2, Vector2.Dot(r, quer)));
                    (t1, t2) = (MathF.Min(t1, -Vector2.Dot(r, aussen)), MathF.Max(t2, -Vector2.Dot(r, aussen)));
                }
                // nur Glas dieser Fassade (flach, bis 0,5 hinter der Tuer) und unter der Oberkante der Tuer
                if (t2 - t1 > 0.02f || t1 < -0.1f || t2 > 0.5f || MathF.Min(a.Y, MathF.Min(b.Y, c.Y)) > hoehe + 0.05f)
                {
                    continue;
                }
                glas.Add((q1, q2, MathF.Min(a.Y, MathF.Min(b.Y, c.Y)), MathF.Max(a.Y, MathF.Max(b.Y, c.Y))));
            }
            // zusammenhaengende Glasflaechen (seitlich bis 0,08 Abstand) zu einem Fenster fassen
            foreach (var g in glas.OrderBy(g => g.Q1).Aggregate(new List<(float Q1, float Q2, float Y1, float Y2)>(), (liste, g) =>
            {
                if (liste.Count > 0 && g.Q1 <= liste[^1].Q2 + 0.08f)
                {
                    var l = liste[^1];
                    liste[^1] = (l.Q1, MathF.Max(l.Q2, g.Q2), MathF.Min(l.Y1, g.Y1), MathF.Max(l.Y2, g.Y2));
                }
                else
                {
                    liste.Add(g);
                }
                return liste;
            }))
            {
                // nur Fenster ueber dem Boden; Glas bis zum Boden ist ein Schaufenster oder ein Eingang (Kaufhaus, Loft) und bleibt
                if (g.Q2 > -halbTuer && g.Q1 < halbTuer && g.Y1 > 0.08f)
                {
                    stellen.Add((g.Q1 - AbdeckRand, g.Q2 + AbdeckRand, g.Y2 + AbdeckRand));
                }
            }
        }
        var anzahl = 0;
        foreach (var (a1, a2, oben) in stellen)
        {
            // P12-640: was ganz im Tuerfeld liegt, deckt schon dessen Platte ab (keine zweite Platte in anderer Tiefe darueber)
            if (feld is { } fd && a1 >= fd.Q1 - 0.01f && a2 <= fd.Q2 + 0.01f && oben <= fd.Oben + 0.01f)
            {
                continue;
            }
            // Fassade, Wand- und Sockelfarbe neben der Stelle (dort, wo kein Fenster und keine Tuer ist)
            (float Vor, Vector3 Farbe)? Probe(float a, float y) =>
                Treffer(stuecke.GetRange(von, bis - von), grafik, new Vector3(mitte.X + (quer.X * a) + aussen.X, y, mitte.Y + (quer.Y * a) + aussen.Y),
                    new Vector3(-aussen.X, 0, -aussen.Y), 2f) is { } tr ? (1f - tr.T, tr.Farbe) : null;
            // beide Seiten proben; es zaehlt die Seite mit der flachsten Fassade (daneben kann ein Pfeiler oder Vorbau stehen)
            var proben = new[] { a2 + 0.06f, a1 - 0.06f }.Select(a => (A: a, P: Probe(a, oben * 0.6f))).Where(x => x.P is not null)
                .Select(x => (x.A, x.P!.Value)).OrderBy(x => x.Value.Vor).ToList();
            var seite = proben.Count > 0 ? proben[0] : ((float, (float Vor, Vector3 Farbe))?)null;
            if (seite is not { } s)
            {
                continue;
            }
            var (aProbe, (fassade, wand)) = s;
            // Rahmen und Gesimse ragen vor die Fassade: die Platte liegt vor dem, was in der Stelle am weitesten herausragt
            var vor = MathF.Max(fassade, Vorderste(a1, a2, oben));
            var anTuer = a2 > -halbTuer && a1 < halbTuer;
            if (anTuer && fassade > 0.05f)
            {
                // die Tuer steht in einer Nische des Modells: das Fenster daneben gehoert zur Nische und bleibt
                continue;
            }
            if (anTuer)
            {
                // an der Tuer liegt die Platte auf der Fassade neben ihr (ein Pfeiler davor bleibt sichtbar); die Tuer selbst bleibt
                // frei (Platte)
                vor = fassade + 0.012f;
            }
            var sockelTop = 0f;
            if (Probe(aProbe, 0.01f) is { } unten && Vector3.Distance(unten.Farbe, wand) > 0.01f)
            {
                for (var y = 0.03f; y < oben * 0.6f; y += 0.02f)
                {
                    if (Probe(aProbe, y) is not { } p || Vector3.Distance(p.Farbe, unten.Farbe) > 0.01f)
                    {
                        sockelTop = y - 0.01f;
                        break;
                    }
                }
                if (sockelTop > 0f)
                {
                    Platte(a1, a2, 0f, sockelTop, unten.Vor, unten.Farbe);
                }
            }
            Platte(a1, a2, sockelTop, oben, vor, wand);
            anzahl++;
        }
        return anzahl;

        float Vorderste(float a1, float a2, float oben)
        {
            var best = float.MinValue;
            for (var i = von; i < bis; i++)
            {
                if (Original(i) is not { } gm)
                {
                    continue;
                }
                for (var d = 0; d < gm.Dreiecke; d++)
                {
                    var (a, b, c) = Ecken(gm, d, stuecke[i].Lage);
                    // nur Flaechen parallel zur Fassade (Rahmen, Leisten), keine Daecher oder Stufen davor
                    var n = Vector3.Cross(b - a, c - a);
                    if (n.LengthSquared() < 1e-12f || MathF.Abs(Vector3.Dot(Vector3.Normalize(n), new Vector3(aussen.X, 0, aussen.Y))) < 0.9f)
                    {
                        continue;
                    }
                    foreach (var p in (ReadOnlySpan<Vector3>)[a, b, c])
                    {
                        var r = new Vector2(p.X, p.Z) - mitte;
                        var q = Vector2.Dot(r, quer);
                        var v = Vector2.Dot(r, aussen);
                        if (q > a1 + 0.005f && q < a2 - 0.005f && p.Y > 0.005f && p.Y < oben - 0.005f && v > -0.5f && v < 0.3f)
                        {
                            best = MathF.Max(best, v);
                        }
                    }
                }
            }
            return best;
        }

        void Platte(float a1, float a2, float y1, float y2, float vor, Vector3 farbe)
        {
            if (a2 > -halbTuer && a1 < halbTuer && (a1 < -halbTuer || a2 > halbTuer))
            {
                // die Tuer samt Rahmen bleibt frei (sie liegt selbst auf der Fassade)
                if (a1 < -halbTuer)
                {
                    Platte(a1, -halbTuer, y1, y2, vor, farbe);
                }
                if (a2 > halbTuer)
                {
                    Platte(halbTuer, a2, y1, y2, vor, farbe);
                }
                // ueber der Tuer samt Rahmen ganz
                if (y2 > hoehe + 0.05f)
                {
                    Platte(MathF.Max(a1, -halbTuer), MathF.Min(a2, halbTuer), MathF.Max(y1, hoehe + 0.05f), y2, vor, farbe);
                }
                return;
            }
            if (a2 > -halbTuer && a1 < halbTuer && y1 < hoehe + 0.05f)
            {
                if (y2 > hoehe + 0.05f)
                {
                    Platte(a1, a2, hoehe + 0.05f, y2, vor, farbe);
                }
                return;
            }
            var p1 = mitte + (quer * a1) + (aussen * (vor - 0.002f));
            var p2 = mitte + (quer * a2) + (aussen * (vor + 0.004f));
            teile.Add(new Teil(TeilArt.Quader, MathF.Min(p1.X, p2.X), y1, MathF.Min(p1.Y, p2.Y), MathF.Max(p1.X, p2.X), y2, MathF.Max(p1.Y, p2.Y), farbe));
        }
    }

    /// <summary>A 1.51.0: so weit reicht eine Platte von <see cref="Abdecken"/> ueber Tuer bzw. Glas hinaus (Rahmen und Laibung).</summary>
    public const float AbdeckRand = 0.12f;

    /// <summary>A 1.51.0: so hoch darf eine Modell-Tuer sein, die <see cref="TuerenWeg"/> neben der gezeichneten Tuer wegnimmt.</summary>
    public const float TuerenWegOben = 0.9f;

    /// <summary>Gegenprobe P12-633: nur Tueren bis 0,66 hoch wegnehmen (wie bis A 1.50.0; nur Tests, je Ablauf).</summary>
    public static bool TuerenWegAltFuerTests { get => TuerenWegAlt.Value; set => TuerenWegAlt.Value = value; }
    private static readonly AsyncLocal<bool> TuerenWegAlt = new();

    /// <summary>Ist eine Modell-Tuer samt Rahmen ganz in der Farbe der Wand um sie herum (also nicht zu sehen)?</summary>
    public static bool InWandfarbe(GrafikModell gm, Matrix4x4 lage, ModellTuer tuer, Vector2 mitte, Vector2 aussen)
    {
        var farbe = Wandfarbe(gm, lage, tuer, mitte, aussen);
        return tuer.Dreiecke.Concat(TuerRahmen(gm, lage, tuer, mitte, aussen)).All(d => Vector3.Distance(new Vector3(gm.Farben[d * 3], gm.Farben[(d * 3) + 1], gm.Farben[(d * 3) + 2]) / 255f, farbe) < 0.01f);
    }

    /// <summary>
    /// Weisung P8-30: Tueren der CC0-Stuecke [von, bis) an den beiden Seitenwaenden des Hauses (Kasten min/max, quer zur
    /// Tuer mit Richtung <paramref name="aussen"/>) wie <see cref="TuerenWeg"/> in Wandfarbe; sie sind beim Blick auf die
    /// eigene Tuer von schraeg zu sehen. Die Rueckseite bleibt, wie das Modell sie hat.
    /// </summary>
    public static void SeitenTuerenWeg(List<ModellStueck> stuecke, int von, int bis, GrafikBibliothek grafik, Dictionary<int, GrafikModell> umgefaerbt,
        Vector2 aussen, Vector3 min, Vector3 max)
    {
        foreach (var n in SeitenWaende(aussen, min, max))
        {
            TuerenWeg(stuecke, von, bis, grafik, umgefaerbt, n.Mitte, n.Aussen, n.Weite, n.Tief);
        }
    }

    /// <summary>Gegenprobe P12-645: weitere Tueren des Modells nur bis <see cref="NebenTuerWeite"/> neben der gezeichneten Tuer weg (nur Tests, je Ablauf).</summary>
    public static bool WeitereTuerenAltFuerTests { get => WeitereTuerenAlt.Value; set => WeitereTuerenAlt.Value = value; }
    private static readonly AsyncLocal<bool> WeitereTuerenAlt = new();

    /// <summary>
    /// Gegenprobe Bildpruefung P12-645: Wandtextur der Haeuser mit weggefaerbten Tueren nach der Fassade mit diesen Tueren (wie vor der
    /// Bildpruefung; <see cref="StadtSzene.WeitereVorher"/> wirkt nicht; nur Tests, je Ablauf).
    /// </summary>
    public static bool FassadeAltFuerTests { get => FassadeAlt.Value; set => FassadeAlt.Value = value; }
    private static readonly AsyncLocal<bool> FassadeAlt = new();

    /// <summary>
    /// Weisung P12-647 Fund 1 (Gewerbehof Stufe 3: Tuer im weissen Teil blieb): Hoehen, bis zu denen dunkle Dreiecke einer Ebene zu einer
    /// weiteren Tuer zusammengefasst werden. Bis <see cref="TuerenWegOben"/> allein verband die dunkle Wand ueber einer kleinen Tuer (Fassade
    /// im selben Grau wie der Rahmen) die Tuer mit ihren Nachbarn zu einem Rechteck ueber 0,55 Breite; darum auch niedriger.
    /// </summary>
    public static IReadOnlyList<float> WeitereOben => WeitereObenAlt.Value ? [TuerenWegOben] : WeitereObenAlle;

    /// <summary>Alle Hoehen von <see cref="WeitereOben"/> (auch fuer die Pruefung in Tests, unabhaengig von der Gegenprobe).</summary>
    public static readonly IReadOnlyList<float> WeitereObenAlle = [TuerenWegOben, 0.6f, 0.35f];

    /// <summary>Gegenprobe Weisung P12-647 Fund 1: weitere Tueren nur bis <see cref="TuerenWegOben"/> zusammengefasst (nur Tests, je Ablauf).</summary>
    public static bool WeitereObenAltFuerTests { get => WeitereObenAlt.Value; set => WeitereObenAlt.Value = value; }
    private static readonly AsyncLocal<bool> WeitereObenAlt = new();

    /// <summary>Gegenprobe Bildpruefung P12-645: weitere Tuer auch ohne Wand links und rechts (Fenster im Erker des Moebelhauses; nur Tests, je Ablauf).</summary>
    public static bool WandDanebenAltFuerTests { get => WandDanebenAlt.Value; set => WandDanebenAlt.Value = value; }
    private static readonly AsyncLocal<bool> WandDanebenAlt = new();

    /// <summary>
    /// Weisung P12-645 Punkt 1 (Nico „Ja, genau eine Tuer“): jede Tuer des Modells an der Vorderseite des Hauses (ganze Breite, bis zur
    /// Hausmitte tief) ausser der Tuer an <paramref name="tuer"/> und jede an den beiden Seitenwaenden in Wandfarbe (wie
    /// <see cref="TuerenWeg"/>); auch an Haeusern, deren Tuer die des Modells ist. Die Rueckseite bleibt.
    /// </summary>
    public static void WeitereTuerenWeg(List<ModellStueck> stuecke, int von, int bis, GrafikBibliothek grafik, Dictionary<int, GrafikModell> umgefaerbt,
        Vector2 tuer, Vector2 aussen, Vector3 min, Vector3 max, bool modell, Dictionary<int, GrafikModell?>? vorher = null)
    {
        if (WeitereTuerenAlt.Value || Tuerfeld.IstAlt || bis <= von)
        {
            return;
        }
        GrafikModell? An(int i) => umgefaerbt.GetValueOrDefault(i) ?? grafik.Modell(stuecke[i].Name);
        var c = new Vector2((min.X + max.X) / 2, (min.Z + max.Z) / 2);
        var halb = new Vector2((max.X - min.X) / 2, (max.Z - min.Z) / 2);
        var tief = MathF.Abs(aussen.X) > 0.5f ? halb.X : halb.Y;
        var lang = MathF.Abs(aussen.X) > 0.5f ? halb.Y : halb.X;
        var quer = new Vector2(-aussen.Y, aussen.X);
        var vorn = c + (aussen * tief);
        var tuerQ = Vector2.Dot(tuer - vorn, quer);
        // was die gezeichnete Tuer (samt Rahmen) oder die benutzte Tuer des Modells (bis zur breitesten Glastuer) ueberdeckt, bleibt
        var halbTuer = (modell ? MathF.Max(HalbRahmen, GlasTuerBreit / 2) : HalbRahmen) + 0.02f;
        foreach (var oben in WeitereOben)
        {
            foreach (var t in ModellTueren(stuecke, von, bis, An, vorn, aussen, weite: lang, tief: tief, oben: oben)
                .Where(t => t.A2 > -lang && t.A1 < lang && (t.A2 < tuerQ - halbTuer || t.A1 > tuerQ + halbTuer)))
            {
                Faerben(t, vorn, aussen);
            }
            foreach (var n in SeitenWaende(aussen, min, max))
            {
                foreach (var t in ModellTueren(stuecke, von, bis, An, n.Mitte, n.Aussen, weite: n.Weite, tief: n.Tief, oben: oben)
                    .Where(t => t.A2 > -n.Weite && t.A1 < n.Weite && !AnDerTuer(t, n.Mitte, n.Aussen)))
                {
                    Faerben(t, n.Mitte, n.Aussen);
                }
            }
        }
        // die Kanten der Tuer selbst (Laibung, Dicke des Tuerblatts) liegen parallel zu den Seitenwaenden und gehoeren zu ihr
        bool AnDerTuer(ModellTuer t, Vector2 mitte, Vector2 richtung)
        {
            var p = mitte + (new Vector2(-richtung.Y, richtung.X) * t.Mitte) - (richtung * t.Tiefe);
            return MathF.Abs(Vector2.Dot(p - tuer, quer)) <= halbTuer + 0.1f && Vector2.Dot(tuer - p, aussen) is >= -0.6f and <= 1.0f;
        }
        void Faerben(ModellTuer t, Vector2 mitte, Vector2 richtung)
        {
            var gm = An(t.Stueck)!;
            var lage = stuecke[t.Stueck].Lage;
            if (!IstWeitereTuer(gm, lage, t, mitte, richtung))
            {
                return;
            }
            var farbe = Wandfarbe(gm, lage, t, mitte, richtung);
            // Tuer mit Glas und Griff im dunklen Wandband (Gewerbehof Stufe 3): Farbe der Wand neben ihr in Tuerhoehe (Putz, mit dessen
            // Verlauf von unten nach oben)
            var putz = false;
            if (Vector3.Distance(Hauptfarbe(gm, lage, t), farbe) <= 0.05f && WandfarbeGefunden(gm, lage, t, mitte, richtung, neben: true) is { } nebenFarbe)
            {
                (farbe, putz) = (nebenFarbe, true);
            }
            var farben = (byte[])gm.Farben.Clone();
            var weg = t.Dreiecke.Concat(TuerRahmen(gm, lage, t, mitte, richtung)).Concat(TuerGlas(gm, lage, t, mitte, richtung)).Distinct().ToList();
            foreach (var d in weg)
            {
                farben[d * 3] = (byte)MathF.Round(farbe.X * 255);
                farben[(d * 3) + 1] = (byte)MathF.Round(farbe.Y * 255);
                farben[(d * 3) + 2] = (byte)MathF.Round(farbe.Z * 255);
            }
            if (!farben.AsSpan().SequenceEqual(gm.Farben))
            {
                vorher?.TryAdd(t.Stueck, umgefaerbt.GetValueOrDefault(t.Stueck));
                var ecken = FlachAlt.Value ? gm.Ecken : Flach(gm, lage, weg, mitte, richtung, WandTiefe(gm, lage, t, mitte, richtung, farbe));
                var eckFarben = FlachAlt.Value || !putz ? null : Verlauf(gm, lage, t, weg, mitte, richtung, farbe, farben);
                // Weisung P12-651 Fund 1: der Sockel der Wand daneben laeuft unter der weggefaerbten Tuer gerade durch
                if (!FlachAlt.Value && !SockelAlt.Value && SockelNeben(gm, lage, t, weg, mitte, richtung, farbe) is { } sockel)
                {
                    (ecken, farben, eckFarben) = SockelSchneiden(lage, ecken, farben, eckFarben ?? (gm.EckFarben is null ? null : gm.MitFarben(farben).EckFarben),
                        weg, richtung, sockel);
                }
                umgefaerbt[t.Stueck] = Gemerkt(gm, farben, ecken, eckFarben);
            }
        }
    }

    /// <summary>
    /// Umgefaerbte Modelle je Ausgangsmodell und Farben: derselbe Bau gibt dasselbe Objekt zurueck (der Teilbau des Werkzeugs vergleicht
    /// Modelle nach Objekt und baut sonst jedes Haus mit weiterer Tuer bei jedem Bau neu).
    /// </summary>
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<GrafikModell, List<GrafikModell>> Umfaerbungen = new();

    private static GrafikModell Gemerkt(GrafikModell gm, byte[] farben, float[]? ecken = null, byte[]? eckFarben = null)
    {
        ecken ??= gm.Ecken;
        var liste = Umfaerbungen.GetValue(gm, _ => []);
        lock (liste)
        {
            if (liste.FirstOrDefault(m => m.Farben.AsSpan().SequenceEqual(farben) && m.Ecken.AsSpan().SequenceEqual(ecken)
                && (eckFarben is null || m.EckFarben.AsSpan().SequenceEqual(eckFarben))) is { } da)
            {
                return da;
            }
            var neu = eckFarben is not null ? new GrafikModell(gm.Name, ecken, farben, eckFarben)
                : ReferenceEquals(ecken, gm.Ecken) ? gm.MitFarben(farben) : new GrafikModell(gm.Name, ecken, gm.Farben, gm.EckFarben).MitFarben(farben);
            liste.Add(neu);
            return neu;
        }
    }

    /// <summary>
    /// Die beiden Seitenwaende eines Hauskastens quer zur Richtung <paramref name="aussen"/>: Mitte, Richtung nach aussen,
    /// halbe Laenge und Tiefe (ganzer Kasten, denn Seitenwaende der Modelle koennen weit hinter dem Kasten liegen, z. B.
    /// das schmalere vordere Haus von Lindenau).
    /// </summary>
    public static IEnumerable<(Vector2 Mitte, Vector2 Aussen, float Weite, float Tief)> SeitenWaende(Vector2 aussen, Vector3 min, Vector3 max)
    {
        var c = new Vector2((min.X + max.X) / 2, (min.Z + max.Z) / 2);
        var halb = new Vector2((max.X - min.X) / 2, (max.Z - min.Z) / 2);
        foreach (var n in new[] { new Vector2(-aussen.Y, aussen.X), new Vector2(aussen.Y, -aussen.X) })
        {
            var tief = MathF.Abs(n.X) > 0.5f ? halb.X : halb.Y;
            var lang = MathF.Abs(n.X) > 0.5f ? halb.Y : halb.X;
            yield return (c + (n * tief), n, lang, 2 * tief);
        }
    }

    /// <summary>
    /// Weisung P12-645: Glas in einer Modell-Tuer (Fenster im Tuerblatt, Glastuer im Rahmen): Glas-Dreiecke ganz innerhalb der Tuer
    /// (seitlich bis 0,02 mehr, bis zur Oberkante, 0,12 davor und dahinter). Ohne sie bliebe in der Wandfarbe ein Glasstreifen stehen.
    /// </summary>
    public static IEnumerable<int> TuerGlas(GrafikModell gm, Matrix4x4 lage, ModellTuer tuer, Vector2 mitte, Vector2 aussen)
    {
        var quer = new Vector2(-aussen.Y, aussen.X);
        for (var d = 0; d < gm.Dreiecke; d++)
        {
            if (!IstGlas(gm.Farbe(d)))
            {
                continue;
            }
            var (a, b, c) = Ecken(gm, d, lage);
            var drin = true;
            foreach (var p in (ReadOnlySpan<Vector3>)[a, b, c])
            {
                var r = new Vector2(p.X, p.Z) - mitte;
                var q = Vector2.Dot(r, quer);
                var t = -Vector2.Dot(r, aussen);
                drin &= q >= tuer.A1 - 0.02f && q <= tuer.A2 + 0.02f && p.Y >= -0.01f && p.Y <= tuer.Oben + 0.02f && t >= tuer.Tiefe - 0.12f && t <= tuer.Tiefe + 0.12f;
            }
            if (drin)
            {
                yield return d;
            }
        }
    }

    /// <summary>
    /// Rahmen einer Modell-Tuer: Dreiecke (kein Glas, jede Farbe), die ganz im Kasten um die Tuer liegen (seitlich 0,1 mehr,
    /// bis 0,1 ueber die Tuer, 0,12 davor und dahinter, weil eine Seitenwand auch von der anderen Seite her erkannt wird).
    /// </summary>
    private static IEnumerable<int> TuerRahmen(GrafikModell gm, Matrix4x4 lage, ModellTuer tuer, Vector2 mitte, Vector2 aussen)
    {
        var quer = new Vector2(-aussen.Y, aussen.X);
        for (var d = 0; d < gm.Dreiecke; d++)
        {
            var f = new Vector3(gm.Farben[d * 3], gm.Farben[(d * 3) + 1], gm.Farben[(d * 3) + 2]) / 255f;
            if (IstGlas(f))
            {
                continue;
            }
            var (a, b, c) = Ecken(gm, d, lage);
            var drin = true;
            foreach (var p in (ReadOnlySpan<Vector3>)[a, b, c])
            {
                var r = new Vector2(p.X, p.Z) - mitte;
                var q = Vector2.Dot(r, quer);
                var t = -Vector2.Dot(r, aussen);
                drin &= q >= tuer.A1 - 0.1f && q <= tuer.A2 + 0.1f && p.Y >= -0.01f && p.Y <= tuer.Oben + 0.1f && t >= tuer.Tiefe - 0.12f && t <= tuer.Tiefe + 0.12f;
            }
            if (drin)
            {
                yield return d;
            }
        }
    }

    /// <summary>Die drei Ecken eines Dreiecks in der Welt.</summary>
    public static (Vector3 A, Vector3 B, Vector3 C) Ecken(GrafikModell gm, int d, Matrix4x4 lage)
    {
        var e = gm.Ecken;
        return (Vector3.Transform(new Vector3(e[d * 9], e[(d * 9) + 1], e[(d * 9) + 2]), lage),
            Vector3.Transform(new Vector3(e[(d * 9) + 3], e[(d * 9) + 4], e[(d * 9) + 5]), lage),
            Vector3.Transform(new Vector3(e[(d * 9) + 6], e[(d * 9) + 7], e[(d * 9) + 8]), lage));
    }

    /// <summary>
    /// Erster Treffer eines Strahls (Start, Richtung mit Laenge 1) auf die Dreiecke der CC0-Stuecke, beidseitig,
    /// hoechstens <paramref name="weit"/> weit: Entfernung und Farbe des getroffenen Dreiecks, sonst null.
    /// </summary>
    public static (float T, Vector3 Farbe)? Treffer(IEnumerable<ModellStueck> stuecke, GrafikBibliothek grafik, Vector3 start, Vector3 richtung, float weit)
    {
        (float T, Vector3 Farbe)? best = null;
        foreach (var st in stuecke)
        {
            if (grafik.Modell(st.Name) is not { } gm)
            {
                continue;
            }
            var e = gm.Ecken;
            for (var d = 0; d < gm.Dreiecke; d++)
            {
                var a = Vector3.Transform(new Vector3(e[d * 9], e[(d * 9) + 1], e[(d * 9) + 2]), st.Lage);
                var b = Vector3.Transform(new Vector3(e[(d * 9) + 3], e[(d * 9) + 4], e[(d * 9) + 5]), st.Lage);
                var c = Vector3.Transform(new Vector3(e[(d * 9) + 6], e[(d * 9) + 7], e[(d * 9) + 8]), st.Lage);
                // Moeller-Trumbore
                var k1 = b - a;
                var k2 = c - a;
                var pv = Vector3.Cross(richtung, k2);
                var det = Vector3.Dot(k1, pv);
                if (MathF.Abs(det) < 1e-9f)
                {
                    continue;
                }
                var tv = start - a;
                var u = Vector3.Dot(tv, pv) / det;
                if (u < 0 || u > 1)
                {
                    continue;
                }
                var qv = Vector3.Cross(tv, k1);
                var v = Vector3.Dot(richtung, qv) / det;
                if (v < 0 || u + v > 1)
                {
                    continue;
                }
                var t = Vector3.Dot(k2, qv) / det;
                if (t >= 0 && t <= weit && (best is null || t < best.Value.T))
                {
                    best = (t, new Vector3(gm.Farben[d * 3], gm.Farben[(d * 3) + 1], gm.Farben[(d * 3) + 2]) / 255f);
                }
            }
        }
        return best;
    }

    /// <summary>
    /// Welle A 1.51.0 (Weisung P12-633, Nico-Fund Bild 6 Gewerbehof vor Stufe 2): so weit bleibt die Mitte einer Tuer mindestens von
    /// der Ecke ihrer Wand (halbe Tuerbreite 0,18 plus Rand; gleicher Wert wie das Eckmass des Werkzeugs beim Setzen).
    /// </summary>
    /// <remarks>Weisung P12-640: den Abstand des Rahmens zum Ende der sichtbaren Fassade (0,15) sichern <see cref="Tuerfeld.EckVersatz"/> und <see cref="Tuerfeld.Stelle"/>
    /// am Modell selbst; hier bleibt der Kasten-Rand von P12-633.</remarks>
    public const float EckRand = 0.3f;

    /// <summary>Gegenprobe P12-633: Tuer darf wie bis A 1.50.0 auf der Ecke sitzen (nur Tests, je Ablauf).</summary>
    public static bool AufWandAltFuerTests { get => AufWandAlt.Value; set => AufWandAlt.Value = value; }
    private static readonly AsyncLocal<bool> AufWandAlt = new();

    /// <summary>
    /// Welle A 1.51.0 (Weisung P12-633/635): Punkt <paramref name="wand"/> auf einer Wand des Kastens so weit laengs der Wand
    /// geschoben, dass die ganze Tuer auf der Wand sitzt (Mitte mindestens <see cref="EckRand"/> von jeder Ecke). Liegt die Tuer
    /// schon so, bleibt sie genau dort (Nicos Tuer). Noetig, wenn ein Ort je Stufe ein kleineres Haus zeigt als das, an dem die Tuer
    /// gesetzt wurde: dann endete die Wand an Nicos Punkt und die Tuer hing halb neben dem Haus.
    /// </summary>
    public static Vector2 AufWand(Vector3 min, Vector3 max, Vector2 wand, Vector2 aussen)
    {
        if (AufWandAlt.Value)
        {
            return wand;
        }
        var laengsX = MathF.Abs(aussen.Y) > MathF.Abs(aussen.X);
        var (von, bis, wert) = laengsX ? (min.X, max.X, wand.X) : (min.Z, max.Z, wand.Y);
        var rand = MathF.Min(EckRand, (bis - von) / 2);
        var neu = Math.Clamp(wert, von + rand, bis - rand);
        return laengsX ? new Vector2(neu, wand.Y) : new Vector2(wand.X, neu);
    }

    /// <summary>Naechste Wand eines Kastens zum Punkt p: Punkt auf der Wand und Richtung nach aussen.</summary>
    public static (Vector2 Wand, Vector2 Aussen) Wand(Vector3 min, Vector3 max, Vector2 p)
    {
        var kandidaten = new (float D, Vector2 W, Vector2 N)[]
        {
            (MathF.Abs(p.Y - max.Z), new(Math.Clamp(p.X, min.X, max.X), max.Z), new(0, 1)),
            (MathF.Abs(p.Y - min.Z), new(Math.Clamp(p.X, min.X, max.X), min.Z), new(0, -1)),
            (MathF.Abs(p.X - max.X), new(max.X, Math.Clamp(p.Y, min.Z, max.Z)), new(1, 0)),
            (MathF.Abs(p.X - min.X), new(min.X, Math.Clamp(p.Y, min.Z, max.Z)), new(-1, 0)),
        };
        // nur Waende, deren Spanne den Punkt enthaelt
        var passend = kandidaten.Where(k => k.N.X == 0 ? p.X >= min.X - 0.01f && p.X <= max.X + 0.01f : p.Y >= min.Z - 0.01f && p.Y <= max.Z + 0.01f).ToList();
        var best = (passend.Count > 0 ? passend : [.. kandidaten]).MinBy(k => k.D);
        return (best.W, best.N);
    }
}
