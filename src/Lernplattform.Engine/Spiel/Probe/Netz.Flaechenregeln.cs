using System.Numerics;

namespace Lernplattform.Core.Spiel.Probe;

/// <summary>
/// A 1.52.0 (Entwurf P12-680, Weisungen P12-682/683): Regeln je ganzer Flaeche nach den Materialmarken (<see cref="HausMarkieren"/>),
/// aus Netz.Texturen.cs verschoben (Dateigroesse der Engine).
/// </summary>
public sealed partial class Netz
{
    /// <summary>
    /// Entwurf P12-680 (Funde 1 bis 8, Fehlerart k der Baupruefung): eine Flaeche des Modells (zusammenhaengende Dreiecke einer
    /// Ebene mit gleicher Modellfarbe, <see cref="Baupruefung.Teile"/>) bekommt genau ein Aussehen. Die Regeln davor entscheiden je
    /// Dreieck (Mindestbreite der Dachflaechen 0,15 m, schmale Dreiecke der Fassadenregel, Umfaerben je Dreieck); geteilte Flaechen
    /// uebernehmen ganz das Aussehen (Marke und Farbe) ihres groessten Teils. Ecken, die ein Dreieck ausserhalb der Flaeche mitnutzt,
    /// werden dafuer verdoppelt (kein Verlauf in den Nachbarn). Fensterbild-Flaechen bleiben (die Farbe traegt dort die Lage im Raster).
    /// </summary>
    private void EineFlaecheEinAussehen()
    {
        var teile = Baupruefung.Teile(this);
        if (teile.Count == 0)
        {
            return;
        }
        var gruppeVon = new Dictionary<int, int>();
        foreach (var t in teile)
        {
            gruppeVon[t.D] = t.Gruppe;
        }
        // welche Gruppen nutzen eine Ecke (Index); P12-684: als Feld (alter Weg mit Mengen hinter SucheAltFuerTests)
        var alt = Baupruefung.SucheAltFuerTests;
        var nutzer = new Dictionary<int, HashSet<int>>();
        int G1(int d) => gruppeVon.TryGetValue(d, out var x) ? x : -1 - d;
        for (var d = 0; alt && d < _indizes.Count / 3; d++)
        {
            var g = G1(d);
            for (var k = 0; k < 3; k++)
            {
                var e = (int)_indizes[(d * 3) + k];
                (nutzer.TryGetValue(e, out var l) ? l : nutzer[e] = []).Add(g);
            }
        }
        var mehrere = alt ? null : MehrereGruppenJeEcke(_indizes.Count / 3, G1);
        var geaendert = 0;
        foreach (var g in teile.GroupBy(t => t.Gruppe).Where(g => g.Count() > 1))
        {
            var erste = g.First();
            if (g.All(t => Baupruefung.GleichesAussehen(t, erste)) || g.Any(t => t.Schicht == Texturen.Fenster))
            {
                continue;
            }
            // Aussehen-Klassen nach Flaeche; die groesste gewinnt
            var klassen = new List<List<Baupruefung.Teil>>();
            foreach (var t in g)
            {
                (klassen.FirstOrDefault(kl => Baupruefung.GleichesAussehen(kl[0], t)) ?? AddKlasse(klassen)).Add(t);
            }
            var sieger = klassen.OrderByDescending(kl => kl.Sum(t => t.Flaeche)).First();
            var vorbild = sieger.OrderByDescending(t => t.Flaeche).First();
            var quelle = (int)_indizes[vorbild.D * 3];
            var farbe = (_ecken[(quelle * Zahlen) + 6], _ecken[(quelle * Zahlen) + 7], _ecken[(quelle * Zahlen) + 8]);
            var kopien = new Dictionary<int, int>();
            foreach (var t in g.Where(t => !Baupruefung.GleichesAussehen(t, vorbild)))
            {
                for (var k = 0; k < 3; k++)
                {
                    var e = (int)_indizes[(t.D * 3) + k];
                    if (mehrere?[e] ?? nutzer[e].Count > 1)
                    {
                        if (!kopien.TryGetValue(e, out var neu))
                        {
                            neu = _ecken.Count / Zahlen;
                            for (var z = 0; z < Zahlen; z++)
                            {
                                _ecken.Add(_ecken[(e * Zahlen) + z]);
                            }
                            Kopie(neu, e);
                            kopien[e] = neu;
                        }
                        _indizes[(t.D * 3) + k] = (uint)neu;
                        e = neu;
                    }
                    // A 1.52.0: das Leuchten nachts entscheidet nur Nachtlicht.GlasMarkieren je Scheibe (schmale Scheiben nie); die Flaeche
                    // uebernimmt Aussehen und Marke, nie das Leuchten des Vorbilds (Zuhause-Tuer: schmaler Glasstreifen neben der Scheibe)
                    var ziel = farbe;
                    var leuchtetZiel = _ecken[(e * Zahlen) + 6] >= Nachtlicht.Marke - 0.5f;
                    if (!Gegenprobe.Ohne("P682H") && leuchtetZiel != (farbe.Item1 >= Nachtlicht.Marke - 0.5f))
                    {
                        var m = leuchtetZiel ? Nachtlicht.Marke : -Nachtlicht.Marke;
                        ziel = (farbe.Item1 + m, farbe.Item2 + m, farbe.Item3 + m);
                    }
                    (_ecken[(e * Zahlen) + 6], _ecken[(e * Zahlen) + 7], _ecken[(e * Zahlen) + 8]) = ziel;
                }
                geaendert++;
            }
            // die Ecken des Siegers, die andere Dreiecke der Gruppe mitnutzen, tragen schon dieselbe Farbe
        }
        static List<Baupruefung.Teil> AddKlasse(List<List<Baupruefung.Teil>> klassen)
        {
            var neu = new List<Baupruefung.Teil>();
            klassen.Add(neu);
            return neu;
        }
    }

    /// <summary>
    /// Entwurf P12-680 (Fund 1/2, Fehlerart v): eine getoente Wandtextur (Schicht 0 bis 8, Shader tint) zeigt die Eckfarbe des Modells.
    /// Modelle tragen gebackenes Licht (Verlauf je Ecke); auf einer Vieleck-Zerlegung ist dieser Verlauf nicht linear, je Dreieck
    /// gerechnet entsteht eine schraege Naht (Keil im dunklen Pfeiler). Getoente Flaechen (zusammenhaengend, eine Ebene, gleiche
    /// Textur, gleicher Farbton, Helligkeit bis 0,12 auseinander) bekommen darum eine Farbe: das Mittel nach Flaeche. Marken bleiben.
    /// </summary>
    private void GetoenteFlaechenGlatt()
    {
        var dn = _indizes.Count / 3;
        Vector3 P(int e) => new(_ecken[e * Zahlen], _ecken[(e * Zahlen) + 1], _ecken[(e * Zahlen) + 2]);
        (int Schicht, Vector3 Farbe) Lies(int e)
        {
            var x = _ecken[e * Zahlen + 6];
            x = x >= 3.5f ? x - Nachtlicht.Marke : x;
            x = x >= 1.5f ? x - Jahreszeitfarben.SchneeMarke : x;
            return Texturen.Lesen(new Vector3(x, _ecken[(e * Zahlen) + 7], _ecken[(e * Zahlen) + 8]));
        }
        var schicht = new int[dn];
        var farbe = new Vector3[dn];
        var n = new Vector3[dn];
        var flaeche = new float[dn];
        for (var d = 0; d < dn; d++)
        {
            int a = (int)_indizes[d * 3], b = (int)_indizes[(d * 3) + 1], c = (int)_indizes[(d * 3) + 2];
            var k = Vector3.Cross(P(b) - P(a), P(c) - P(a));
            var s0 = Lies(a);
            schicht[d] = k.LengthSquared() < 1e-14f || Lies(b).Schicht != s0.Schicht || Lies(c).Schicht != s0.Schicht ? -1 : s0.Schicht;
            if (schicht[d] is < 0 or > 8)
            {
                schicht[d] = -1;
                continue;
            }
            n[d] = Vector3.Normalize(k);
            flaeche[d] = k.Length() / 2f;
            farbe[d] = (s0.Farbe + Lies(b).Farbe + Lies(c).Farbe) / 3f;
        }
        static Vector3 Ton(Vector3 f) => f.Length() > 1e-4f ? Vector3.Normalize(f) : f;
        (long, long, long) R(Vector3 p) => ((long)MathF.Round(p.X * 2000), (long)MathF.Round(p.Y * 2000), (long)MathF.Round(p.Z * 2000));
        var eltern = Enumerable.Range(0, dn).ToArray();
        int W(int x) { while (eltern[x] != x) { eltern[x] = eltern[eltern[x]]; x = eltern[x]; } return x; }
        var kanten = new Dictionary<((long, long, long), (long, long, long)), int>();
        for (var d = 0; d < dn; d++)
        {
            if (schicht[d] < 0)
            {
                continue;
            }
            for (var j = 0; j < 3; j++)
            {
                var (u, v) = (R(P((int)_indizes[(d * 3) + j])), R(P((int)_indizes[(d * 3) + ((j + 1) % 3)])));
                var key = u.CompareTo(v) < 0 ? (u, v) : (v, u);
                if (!kanten.TryGetValue(key, out var a))
                {
                    kanten[key] = d;
                    continue;
                }
                if (schicht[a] == schicht[d] && Vector3.Dot(n[a], n[d]) > 0.999f && MathF.Abs(Vector3.Dot(P((int)_indizes[d * 3]) - P((int)_indizes[a * 3]), n[a])) < 0.002f
                    && Vector3.Dot(Ton(farbe[a]), Ton(farbe[d])) > 0.999f && Vector3.Distance(farbe[a], farbe[d]) <= 0.12f)
                {
                    eltern[W(a)] = W(d);
                }
            }
        }
        var gruppe = new int[dn];
        var summe = new Dictionary<int, (Vector3 F, float A)>();
        for (var d = 0; d < dn; d++)
        {
            gruppe[d] = schicht[d] < 0 ? -1 - d : W(d);
            if (schicht[d] >= 0)
            {
                var (f, a) = summe.GetValueOrDefault(gruppe[d]);
                summe[gruppe[d]] = (f + (farbe[d] * flaeche[d]), a + flaeche[d]);
            }
        }
        // P12-684: als Feld (alter Weg mit Mengen hinter SucheAltFuerTests)
        var alt = Baupruefung.SucheAltFuerTests;
        var nutzer = new Dictionary<int, HashSet<int>>();
        for (var d = 0; alt && d < dn; d++)
        {
            for (var k = 0; k < 3; k++)
            {
                var e = (int)_indizes[(d * 3) + k];
                (nutzer.TryGetValue(e, out var l) ? l : nutzer[e] = []).Add(gruppe[d]);
            }
        }
        var mehrere = alt ? null : MehrereGruppenJeEcke(dn, d => gruppe[d]);
        var kopien = new Dictionary<(int, int), int>();
        for (var d = 0; d < dn; d++)
        {
            if (schicht[d] < 0 || summe[gruppe[d]].A <= 0)
            {
                continue;
            }
            var mittel = summe[gruppe[d]].F / summe[gruppe[d]].A;
            for (var k = 0; k < 3; k++)
            {
                var e = (int)_indizes[(d * 3) + k];
                if (mehrere?[e] ?? nutzer[e].Count > 1)
                {
                    if (!kopien.TryGetValue((e, gruppe[d]), out var neu))
                    {
                        neu = _ecken.Count / Zahlen;
                        for (var z = 0; z < Zahlen; z++)
                        {
                            _ecken.Add(_ecken[(e * Zahlen) + z]);
                        }
                        Kopie(neu, e);
                        kopien[(e, gruppe[d])] = neu;
                    }
                    _indizes[(d * 3) + k] = (uint)neu;
                    e = neu;
                }
                var x = _ecken[e * Zahlen + 6];
                var ohne = x >= 3.5f ? x - Nachtlicht.Marke : x;
                var marken = x - (ohne >= 1.5f ? ohne - Jahreszeitfarben.SchneeMarke : ohne);
                var g = _ecken[(e * Zahlen) + 7];
                var gm = g >= 15.5f ? MathF.Floor(g / 16f) * 16f : 0f;
                _ecken[e * Zahlen + 6] = mittel.X + marken;
                _ecken[(e * Zahlen) + 7] = mittel.Y + gm;
                _ecken[(e * Zahlen) + 8] = mittel.Z;
            }
        }
    }

    /// <summary>
    /// P12-682 N1/N3 (Frage 2 Variante b, Fehlerart j): ein Dachrand (<see cref="Baupruefung.Raender"/>: schmale waagrechte Flaeche
    /// ueber dem Dachbelag und ihre Innenseiten) behaelt ringsum die Farbe seiner Oberseite, ohne Textur. Schnee- und Nachtmarken
    /// bleiben; Ecken, die ein Dreieck ausserhalb des Rands mitnutzt, werden verdoppelt.
    /// </summary>
    /// <summary>
    /// A 1.52.0 (Weisung P12-682 N2, Fehlerart z): ein kleines Teil, das deckungsgleich auf einer groesseren Flaeche gleicher
    /// Modellfarbe liegt (<see cref="Baupruefung.Deckungen"/>), bekommt deren Aussehen (Marke und Farbe); seine Ecken werden eigene.
    /// </summary>
    private void RahmenGlatt()
    {
        foreach (var rahmen in Baupruefung.RahmenUmScheiben(this, Baupruefung.Teile(this)))
        {
            foreach (var t in rahmen)
            {
                var farbe = Texturen.Lesen(t.Ur).Farbe;
                for (var k = 0; k < 3; k++)
                {
                    var e = (int)_indizes[(t.D * 3) + k];
                    var neu = AnzahlEcken;
                    for (var z = 0; z < Zahlen; z++)
                    {
                        _ecken.Add(z >= 6 ? farbe[z - 6] : _ecken[(e * Zahlen) + z]);
                    }
                    Kopie(neu, e);
                    _indizes[(t.D * 3) + k] = (uint)neu;
                }
            }
        }
    }

    private void SockelStufenGlaetten()
    {
        var teile = Baupruefung.Teile(this);
        // Weisung P12-683 M1 (Fehlerart y): ebenso schmale Leisten und Schwellen in jeder Hoehe der Wand (Gegenprobe P683M1)
        var liste = Baupruefung.SockelStufen(this, teile);
        if (!Gegenprobe.Ohne("P683M1"))
        {
            liste.AddRange(Baupruefung.LeistenOben(this, teile));
        }
        foreach (var (flaeche, vorn) in liste)
        {
            foreach (var t in flaeche)
            {
                for (var k = 0; k < 3; k++)
                {
                    var e = (int)_indizes[(t.D * 3) + k];
                    var neu = AnzahlEcken;
                    for (var z = 0; z < Zahlen; z++)
                    {
                        _ecken.Add(z is >= 3 and < 6 ? vorn.N[z - 3] : _ecken[(e * Zahlen) + z]);
                    }
                    Kopie(neu, e);
                    _indizes[(t.D * 3) + k] = (uint)neu;
                }
            }
        }
    }

    private void DeckungenAngleichen()
    {
        var teile = Baupruefung.Teile(this);
        var paare = Baupruefung.Deckungen(this, teile, auchGleich: !Gegenprobe.Ohne("P682D"));
        foreach (var (klein, gross) in paare)
        {
            var quelle = (int)_indizes[gross.D * 3];
            for (var k = 0; k < 3; k++)
            {
                var e = (int)_indizes[(klein.D * 3) + k];
                var neu = AnzahlEcken;
                for (var z = 0; z < Zahlen; z++)
                {
                    _ecken.Add(z < 6 ? _ecken[(e * Zahlen) + z] : _ecken[(quelle * Zahlen) + z]);
                }
                Kopie(neu, e);
                _indizes[(klein.D * 3) + k] = (uint)neu;
            }
        }
        if (!Gegenprobe.Ohne("P684K"))
        {
            FlaecheGanzWieDeckung(teile, paare);
        }
    }

    /// <summary>
    /// P12-684 (Baupruefung k, Gewerbehof Stufe 4, Sockelleiste 8 cm hoch): liegt nur ein Teil einer Flaeche des Modells auf einem
    /// groesseren Teil einer anderen Flaeche, bekam nur dieser Teil dessen Aussehen, die Flaeche hatte zwei. Ist die Flaeche nicht
    /// groesser als die deckende Flaeche, nehmen ihre uebrigen Dreiecke dasselbe Aussehen an. Nur die Farbe ihrer eigenen Ecken
    /// aendert sich (keine neuen Ecken: die Zahl der Ecken haengt so nie am Farbverlauf, SpielFarbverlaufTests); Ecken, die auch
    /// ein Dreieck ausserhalb der Flaeche nutzt, bleiben. Gegenprobe P684K.
    /// </summary>
    private void FlaecheGanzWieDeckung(List<Baupruefung.Teil> teile, List<(Baupruefung.Teil Klein, Baupruefung.Teil Gross)> paare)
    {
        var flaecheJe = teile.GroupBy(t => t.Gruppe).ToDictionary(g => g.Key, g => (Summe: g.Sum(t => t.Flaeche), Teile: g.ToList()));
        var gedeckt = paare.Select(x => x.Klein.D).ToHashSet();
        var ganz = new List<(List<Baupruefung.Teil> Uebrig, Baupruefung.Teil Gross)>();
        foreach (var g in paare.GroupBy(x => x.Klein.Gruppe))
        {
            var gross = g.OrderByDescending(x => x.Gross.Flaeche).First().Gross;
            if (gross.Gruppe != g.Key && flaecheJe[g.Key].Summe <= flaecheJe[gross.Gruppe].Summe)
            {
                var rest = flaecheJe[g.Key].Teile.Where(t => !gedeckt.Contains(t.D)).ToList();
                if (rest.Count > 0)
                {
                    ganz.Add((rest, gross));
                }
            }
        }
        if (ganz.Count == 0)
        {
            return;
        }
        // P12-684: als Feld (alter Weg mit Mengen hinter SucheAltFuerTests)
        var alt = Baupruefung.SucheAltFuerTests;
        var nutzer = new Dictionary<int, HashSet<int>>();
        for (var d = 0; alt && d < _indizes.Count / 3; d++)
        {
            for (var k = 0; k < 3; k++)
            {
                var e = (int)_indizes[(d * 3) + k];
                (nutzer.TryGetValue(e, out var l) ? l : nutzer[e] = []).Add(d);
            }
        }
        var jeEcke = alt ? null : new DreieckeJeEcke(this);
        foreach (var (rest, gross) in ganz)
        {
            var quelle = (int)_indizes[gross.D * 3];
            var menge = rest.Select(t => t.D).ToHashSet();
            foreach (var t in rest)
            {
                for (var k = 0; k < 3; k++)
                {
                    var e = (int)_indizes[(t.D * 3) + k];
                    if (!(jeEcke?.AlleIn(e, menge) ?? nutzer[e].IsSubsetOf(menge)))
                    {
                        continue;
                    }
                    for (var z = 6; z < Zahlen; z++)
                    {
                        _ecken[(e * Zahlen) + z] = _ecken[(quelle * Zahlen) + z];
                    }
                }
            }
        }
    }

    private void RaenderEigeneFarbe()
    {
        var teile = Baupruefung.Teile(this);
        var raender = Baupruefung.Raender(this, teile);
        if (raender.Count == 0)
        {
            return;
        }
        // P12-684: als Feld (alter Weg mit Mengen hinter SucheAltFuerTests)
        var alt = Baupruefung.SucheAltFuerTests;
        var nutzer = new Dictionary<int, HashSet<int>>();
        for (var d = 0; alt && d < _indizes.Count / 3; d++)
        {
            for (var k = 0; k < 3; k++)
            {
                var e = (int)_indizes[(d * 3) + k];
                (nutzer.TryGetValue(e, out var l) ? l : nutzer[e] = []).Add(d);
            }
        }
        var jeEcke = alt ? null : new DreieckeJeEcke(this);
        foreach (var (rand, seiten) in raender)
        {
            // je Flaeche des Modells ihre Modellfarbe (Mittel nach Flaeche) ohne Schnee; jede Ecke behaelt ihren eigenen Schnee
            // (Oberseite im Winter weiss, Innenseiten nicht)
            var zielJe = rand.Concat(seiten).GroupBy(t => t.Gruppe).ToDictionary(g => g.Key, g =>
            {
                var f = g.Aggregate(Vector3.Zero, (a, t) => a + (Texturen.Lesen(t.Ur).Farbe * t.Flaeche)) / MathF.Max(g.Sum(t => t.Flaeche), 1e-9f);
                return f.Y >= Jahreszeitfarben.SchneeMarke - 0.5f ? f - new Vector3(0, Jahreszeitfarben.SchneeMarke, Jahreszeitfarben.SchneeMarke) : f;
            });
            var gruppeVon = rand.Concat(seiten).ToDictionary(t => t.D, t => t.Gruppe);
            var menge = gruppeVon.Keys.ToHashSet();
            var kopien = new Dictionary<int, int>();
            foreach (var d in menge)
            {
                var ziel = zielJe[gruppeVon[d]];
                for (var k = 0; k < 3; k++)
                {
                    var e = (int)_indizes[(d * 3) + k];
                    if (!(jeEcke?.AlleIn(e, menge) ?? nutzer[e].IsSubsetOf(menge)))
                    {
                        if (!kopien.TryGetValue(e, out var neu))
                        {
                            neu = _ecken.Count / Zahlen;
                            for (var z = 0; z < Zahlen; z++)
                            {
                                _ecken.Add(_ecken[(e * Zahlen) + z]);
                            }
                            Kopie(neu, e);
                            kopien[e] = neu;
                        }
                        _indizes[(d * 3) + k] = (uint)neu;
                        e = neu;
                    }
                    var x = _ecken[(e * Zahlen) + 6];
                    var ohne = x >= 3.5f ? x - Nachtlicht.Marke : x;
                    var marken = x - (ohne >= 1.5f ? ohne - Jahreszeitfarben.SchneeMarke : ohne);
                    var schnee = ohne >= 1.5f ? Jahreszeitfarben.SchneeMarke : 0f;
                    if (schnee > 0f && !Gegenprobe.Ohne("P684S"))
                    {
                        // P12-684: Schnee behaelt seine eigene Farbe (Helligkeit nach der Neigung), nur ohne Textur; sonst bekam er das
                        // Mittel der Sommerfarben, das mit Farbverlauf anders ist als je Dreieck (Bitweiche, Gegenprobe P684S)
                        var y = _ecken[(e * Zahlen) + 7];
                        _ecken[(e * Zahlen) + 7] = y >= 15.5f ? y - (MathF.Floor(y / 16f) * 16f) : y;
                        continue;
                    }
                    _ecken[(e * Zahlen) + 6] = ziel.X + marken;
                    _ecken[(e * Zahlen) + 7] = ziel.Y + schnee;
                    _ecken[(e * Zahlen) + 8] = ziel.Z + schnee;
                }
            }
        }
    }

    /// <summary>
    /// Entwurf P12-680 (A5 je ganzer Flaeche, Fehlerart p): eine kleine waagrechte Flaeche des Modells (zusammen unter 0,2 m2) ohne Marke,
    /// die an eine senkrechte Wandseite gleicher Modellfarbe mit Wandtextur grenzt, nimmt ganz die Endfarbe dieser Wand (ohne Marke).
    /// </summary>
    private void DeckelJeFlaeche()
    {
        var teile = Baupruefung.Teile(this);
        // P12-682 N4 (Fehlerart l): auch Ober- und Unterseiten schmaler Leisten mit kleiner Vorderseite (Sturz ueber der Loft-Tuer)
        var paare = Baupruefung.Deckel(this, teile).Select(x => (x.Flaeche, x.Wand, Ganz: false)).ToList();
        if (!Gegenprobe.Ohne("P682L"))
        {
            paare.AddRange(Baupruefung.Leisten(this, teile).Select(x => (x.Flaeche, x.Wand, Ganz: true)));
        }
        // A 1.52.0 (P12-684, Fehlerart r, Rundbogen-Tuer building-window-door-window-round): ein Deckel kann Teil eines umlaufenden
        // Saums sein (Laibung eines Bogens: oben fast waagrechte Facetten, seitlich steilere). Nimmt nur der Deckel die Endfarbe der
        // Wand, ist der Saum zweifarbig. Darum nehmen die Facetten, die ohne Marke und in gleicher Modellfarbe ueber eine Kante mit
        // Knick bis 60 Grad anschliessen und sichtbar anders aussehen (wie die Pruefung r), dieselbe Farbe; nur Farben, keine neuen
        // Ecken. Gegenprobe "P684R"
        var saum = !Gegenprobe.Ohne("P684R") && paare.Any(x => !x.Ganz) ? SaumNachbarn(teile) : null;
        var vergeben = new HashSet<int>(paare.SelectMany(x => x.Flaeche).Select(t => t.D));
        foreach (var (deckel, wand, ganz) in paare)
        {
            var q = (int)_indizes[wand.D * 3];
            var roh = new Vector3(_ecken[(q * Zahlen) + 6], _ecken[(q * Zahlen) + 7], _ecken[(q * Zahlen) + 8]);
            var ziel = ganz ? roh : Texturen.Lesen(roh).Farbe;
            var flaeche = deckel;
            if (saum is not null && !ganz)
            {
                var offen = new Stack<Baupruefung.Teil>(flaeche);
                var dazu = new List<Baupruefung.Teil>();
                while (offen.Count > 0)
                {
                    var x = offen.Pop();
                    // nur, wo der Saum sonst sichtbar zweifarbig waere (wie die Pruefung r: Farbabstand ueber AussehenAnders)
                    foreach (var y in saum(x).Where(y => Vector3.Distance(y.Farbe, ziel) > Baupruefung.AussehenAnders))
                    {
                        if (vergeben.Add(y.D))
                        {
                            dazu.Add(y);
                            offen.Push(y);
                        }
                    }
                }
                flaeche = [.. flaeche, .. dazu];
            }
            foreach (var t in flaeche)
            {
                for (var k = 0; k < 3; k++)
                {
                    var e = (int)_indizes[(t.D * 3) + k];
                    (_ecken[(e * Zahlen) + 6], _ecken[(e * Zahlen) + 7], _ecken[(e * Zahlen) + 8]) = (ziel.X, ziel.Y, ziel.Z);
                }
            }
        }
    }

    /// <summary>
    /// A 1.52.0 (P12-684, Fehlerart r): Nachbarn eines Teils im selben Saum: gemeinsame Kante (Enden auf 0,5 mm), ohne Marke und ohne
    /// Schnee, gleiche Modellfarbe (bis <see cref="Baupruefung.UrGleich"/>), Knick bis 60 Grad (Normalen-Dot ab 0,5).
    /// </summary>
    private Func<Baupruefung.Teil, IEnumerable<Baupruefung.Teil>> SaumNachbarn(List<Baupruefung.Teil> teile)
    {
        Vector3 P(int d, int j) { var o = (int)_indizes[(d * 3) + j] * Zahlen; return new(_ecken[o], _ecken[o + 1], _ecken[o + 2]); }
        static (long, long, long) R(Vector3 p) => ((long)MathF.Round(p.X * 2000), (long)MathF.Round(p.Y * 2000), (long)MathF.Round(p.Z * 2000));
        ((long, long, long), (long, long, long)) K(int d, int j) { var (u, v) = (R(P(d, j)), R(P(d, (j + 1) % 3))); return u.CompareTo(v) < 0 ? (u, v) : (v, u); }
        var jeKante = new Dictionary<((long, long, long), (long, long, long)), List<Baupruefung.Teil>>();
        foreach (var t in teile.Where(t => t.Schicht < 0 && !t.Schnee))
        {
            for (var j = 0; j < 3; j++)
            {
                KanteDazu(jeKante, K(t.D, j), t);
            }
        }
        return x => Enumerable.Range(0, 3).SelectMany(j => jeKante.TryGetValue(K(x.D, j), out var l) ? l : [])
            .Where(y => y.D != x.D && Vector3.Dot(x.N, y.N) >= 0.5f
                && Vector3.Distance(Texturen.Lesen(x.Ur).Farbe, Texturen.Lesen(y.Ur).Farbe) <= Baupruefung.UrGleich);
    }

    /// <summary>
    /// Entwurf P12-676 A5 (Loft: orange Linie ueber der Tuer, orange Streifen am Sockel): kleine waagrechte Seiten (unter 0,2 m2) in
    /// Wandfarbe (Ober- und Unterseiten der Platten ueber weggenommenen Tueren, Stufen) bekamen keine Wandmarke und zeigten die rohe Modellfarbe der Wand (Terrakotta), waehrend
    /// ihre Vorderseite die Wandtextur traegt. Eine waagrechte Seite ohne Marke uebernimmt die Endfarbe (ohne Marke) einer
    /// anschliessenden Wandseite (gemeinsame Kante) derselben Urfarbe.
    /// </summary>
    private void PlattenDeckel(Vector3[] urFarben)
    {
        var bis = AnzahlEcken;
        var dn = _indizes.Count / 3;
        Vector3 P(int e) => new(_ecken[e * Zahlen], _ecken[(e * Zahlen) + 1], _ecken[(e * Zahlen) + 2]);
        (int, int, int) S(Vector3 p) => ((int)MathF.Round(p.X * 1000), (int)MathF.Round(p.Y * 1000), (int)MathF.Round(p.Z * 1000));
        bool Wand(int e) { var m = Texturen.Lesen(new Vector3(_ecken[(e * Zahlen) + 6], _ecken[(e * Zahlen) + 7], _ecken[(e * Zahlen) + 8])); return m.Schicht >= 0 && m.Schicht < Texturen.Gepackt.Count && Texturen.Gepackt[m.Schicht].Art == "wand"; }
        bool Markiert(int e) => Texturen.Lesen(new Vector3(_ecken[(e * Zahlen) + 6], _ecken[(e * Zahlen) + 7], _ecken[(e * Zahlen) + 8])).Schicht >= 0;
        var jeKante = new Dictionary<((int, int, int), (int, int, int)), List<int>>();
        for (var d = 0; d < dn; d++)
        {
            if ((int)_indizes[d * 3] >= bis) { continue; }
            for (var k = 0; k < 3; k++)
            {
                var (a, b) = (S(P((int)_indizes[(d * 3) + k])), S(P((int)_indizes[(d * 3) + ((k + 1) % 3)])));
                var key = a.CompareTo(b) < 0 ? (a, b) : (b, a);
                KanteDazu(jeKante, key, d);
            }
        }
        for (var d = 0; d < dn; d++)
        {
            var e0 = (int)_indizes[d * 3];
            if (e0 >= bis || MathF.Abs(_ecken[(e0 * Zahlen) + 4]) < 0.5f || Markiert(e0) || e0 >= urFarben.Length
                || Jahreszeitfarben.IstSchnee(new Vector3(_ecken[(e0 * Zahlen) + 6], _ecken[(e0 * Zahlen) + 7], _ecken[(e0 * Zahlen) + 8]))
                || Vector3.Cross(P((int)_indizes[(d * 3) + 1]) - P(e0), P((int)_indizes[(d * 3) + 2]) - P(e0)).Length() / 2 > 0.2f)
            {
                continue;
            }
            var quelle = -1;
            for (var k = 0; k < 3 && quelle < 0; k++)
            {
                var (a, b) = (S(P((int)_indizes[(d * 3) + k])), S(P((int)_indizes[(d * 3) + ((k + 1) % 3)])));
                foreach (var t in jeKante[a.CompareTo(b) < 0 ? (a, b) : (b, a)])
                {
                    var et = (int)_indizes[t * 3];
                    if (t != d && MathF.Abs(_ecken[(et * Zahlen) + 4]) < 0.3f && Wand(et) && et < urFarben.Length && Vector3.Distance(Texturen.Lesen(urFarben[et]).Farbe, Texturen.Lesen(urFarben[e0]).Farbe) < 0.06f)
                    {
                        quelle = et;
                        break;
                    }
                }
            }
            if (quelle < 0) { continue; }
            // die Endfarbe der Wandseite ohne Marke (eine Textur auf der waagrechten Seite zeichnet der Shader als Boden)
            var ziel = Texturen.Lesen(new Vector3(_ecken[(quelle * Zahlen) + 6], _ecken[(quelle * Zahlen) + 7], _ecken[(quelle * Zahlen) + 8])).Farbe;
            for (var k = 0; k < 3; k++)
            {
                var e = (int)_indizes[(d * 3) + k];
                (_ecken[(e * Zahlen) + 6], _ecken[(e * Zahlen) + 7], _ecken[(e * Zahlen) + 8]) = (ziel.X, ziel.Y, ziel.Z);
            }
        }
    }
}
