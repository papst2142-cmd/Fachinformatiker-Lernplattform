using System.Numerics;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Texte;

namespace Lernplattform.Tests;

/// <summary>
/// Welle A 0.93.0 „Haltungen“ (Weisung P12-303, Sammelliste 352, Nico 5a). Abnahmesaetze und ihre Belege:
/// <list type="number">
/// <item>Springen: die Figur springt kurz in die Hoehe, an der Stelle und im Gehen; ihr Weg ist Bild fuer Bild derselbe wie ohne
/// Sprung, sie kommt also nie ueber Hindernisse, Waende oder Fahrbahn; drinnen nur, wo ueber dem Kopf Platz ist.</item>
/// <item>Ducken und Kriechen: seit A 0.99.0 auch im Gehen, nur Aufstehen oder ein Hindernis beendet sie; die Figur in der Haltung beruehrt nichts (Einrichtung,
/// Fest-Deko, Personen; 0 Ecken bei 0,02 Spiel) und reicht nicht ueber die Mitte einer Wand (Gegenprobe ohne Pruefung findet Funde).</item>
/// <item>Zurueckgelehnt sitzen: auf Sofa, Sessel und Liegestuhl „Zurücklehnen“, zurueck mit „Aufrichten“ (Platzregeln: Test
/// <c>SpielHaltungTests</c> prueft jeden Platz, auch die zurueckgelehnten).</item>
/// <item>Nur Darstellung: kein Ereignis, keine Spielzeit; Modelle nur angehaengt und ueber die Tabelle <see cref="Figur.HaltungBild"/> gewaehlt.</item>
/// </list>
/// </summary>
public class SpielHaltungenTests
{
    private static List<Vector3> Ecken(Netz n) => [.. Enumerable.Range(0, n.AnzahlEcken).Select(n.Ort)];

    /// <summary>Kleidung, die am Koerper haengt (Rock, Mantel mit Kragen, Tasche) und die Kopfbedeckungen.</summary>
    private static IReadOnlyList<IReadOnlyList<Figur.Stueck>?> AlleKleider()
    {
        var stuecke = Kleidung.Alle(SpielGeschaefteTests.Daten.Value).GroupBy(k => (k.Slot, k.Form)).Select(g => new Figur.Stueck(g.Key.Slot, g.Key.Form, g.First().Farbe)).ToList();
        return [null, .. stuecke.Select(s => (IReadOnlyList<Figur.Stueck>?)[s])];
    }

    /// <summary>Wie weit eine Ecke ausserhalb der Quader liegt (0 = in einem Quader).</summary>
    private static float Ausserhalb(Vector3 p, IReadOnlyList<(float Halb, float Y1, float Y2, float Z1, float Z2)> quader) =>
        quader.Min(q => MathF.Max(MathF.Max(MathF.Abs(p.X) - q.Halb, 0f), MathF.Max(MathF.Max(q.Y1 - p.Y, p.Y - q.Y2), MathF.Max(q.Z1 - p.Z, p.Z - q.Z2))));

    [Fact]
    public void KoerperQuader_UmfassenJedeEckeDerHaltung_JedeKleidung_GegenprobeKleidungFolgtNicht()
    {
        var g = SpielGrafikTests.Bibliothek.Value;
        var kleider = AlleKleider();
        Assert.True(kleider.Count > 20, "Kleidung fehlt");
        var funde = new List<string>();
        // seit A 1.7.0 Kriechen = flach auf dem Bauch robben (jedes Bild der Bewegung und das stille Bild); das alte Kriechen mit
        // seinem Quader unter der Gegenprobe KriechenAltFuerTests
        var faelle = new List<(Koerperhaltung Haltung, string Modell, int Bild, bool Alt)>
        {
            (Koerperhaltung.Ducken, Figur.Ducken, 0, false), (Koerperhaltung.Stehen, Figur.Springen, 0, false),
            (Koerperhaltung.Kriechen, Figur.RobbenStill, 0, false), (Koerperhaltung.Kriechen, Figur.Kriechen, 0, true),
        };
        faelle.AddRange(Enumerable.Range(0, Figur.RobbenBilder).Select(b => (Koerperhaltung.Kriechen, Figur.Robben, b, false)));
        foreach (var (haltung, modell, bild, alt) in faelle)
        {
            Figur.KriechenAltFuerTests = alt;
            try
            {
                var quader = Innenraum.KoerperQuader(haltung);
                foreach (var k in kleider)
                {
                    var weit = Ecken(Figur.Netz(g, null, 1f, k, modell, bild)).Max(p => Ausserhalb(p, quader));
                    if (weit > 0.001f)
                    {
                        var e = Ecken(Figur.Netz(g, null, 1f, k, modell, bild)).MaxBy(p => Ausserhalb(p, quader));
                        funde.Add($"{modell} {bild} {k?[0].Form ?? "ohne"}: {weit:0.000} bei {e}");
                    }
                }
            }
            finally
            {
                Figur.KriechenAltFuerTests = false;
            }
        }
        // Gegenprobe A 1.7.0: im alten Kriechen-Quader hat die flach liegende Figur keinen Platz
        Figur.KriechenAltFuerTests = true;
        try
        {
            Assert.True(Ecken(Figur.Netz(g, null, 1f, null, Figur.RobbenStill, 0)).Max(p => Ausserhalb(p, Innenraum.KoerperQuader(Koerperhaltung.Kriechen))) > 0.05f);
        }
        finally
        {
            Figur.KriechenAltFuerTests = false;
        }
        Assert.True(funde.Count == 0, string.Join("\n", funde));
        // Gegenprobe: Rock, Mantel, Tasche und Muetze in Stehhoehe (Stand vor A 0.93.0) ragen geduckt aus dem Quader
        Figur.FolgenAltFuerTests = true;
        try
        {
            var muetze = kleider.First(k => k?[0].Form == "muetze");
            Assert.True(Ecken(Figur.Netz(g, null, 1f, muetze, Figur.Ducken, 0)).Max(p => Ausserhalb(p, Innenraum.KoerperQuader(Koerperhaltung.Ducken))) > 0.05f);
        }
        finally
        {
            Figur.FolgenAltFuerTests = false;
        }
    }

    [Fact]
    public void Modelle_NurAngehaengt_WahlUeberDieTabelle_KopfSinkt()
    {
        var g = SpielGrafikTests.Bibliothek.Value;
        var steht = g.Modell(Figur.Modell)!;
        foreach (var name in Figur.NeueHaltungen)
        {
            var m = g.Modell(Figur.BildName(name, 0));
            Assert.NotNull(m);
            Assert.Equal(steht.Dreiecke, m!.Dreiecke);
        }
        Assert.Equal(Figur.Springen, Figur.HaltungBild(Koerperhaltung.Stehen, true));
        Assert.Equal(Figur.Ducken, Figur.HaltungBild(Koerperhaltung.Ducken, false));
        Assert.Equal(Figur.RobbenStill, Figur.HaltungBild(Koerperhaltung.Kriechen, false));
        Assert.Equal(Figur.Robben, Figur.HaltungBild(Koerperhaltung.Kriechen, false, true));
        Assert.Equal(Figur.Ducken, Figur.HaltungBild(Koerperhaltung.Ducken, false, true));
        for (var b = 1; b < Figur.RobbenBilder; b++)
        {
            Assert.Equal(steht.Dreiecke, g.Modell(Figur.BildName(Figur.Robben, b))!.Dreiecke);
        }
        Figur.KriechenAltFuerTests = true;
        try
        {
            Assert.Equal(Figur.Kriechen, Figur.HaltungBild(Koerperhaltung.Kriechen, false, true));
        }
        finally
        {
            Figur.KriechenAltFuerTests = false;
        }
        Assert.Null(Figur.HaltungBild(Koerperhaltung.Stehen, false));
        Assert.Equal(Figur.SitzenZurueck2, Figur.SitzBild(SitzArt.Zurueck));
        Assert.True(Figur.KopfSenkung(g, Figur.Kriechen) > 0.15f && Figur.KopfSenkung(g, Figur.Ducken) > 0.15f && Figur.KopfSenkung(g, Figur.RobbenStill) > 0.15f);
    }

    /// <summary>
    /// Welle A 0.98.0 (Weisung P12-315, Sammelliste 395): je Hand der Abstand ihrer tiefsten Ecke zum Oberschenkel darunter, in
    /// Figurhoehen. Die Dreiecke gehoeren in jedem Bild derselben Figur zum selben Teil (gleiche Reihenfolge, Test
    /// <see cref="Modelle_NurAngehaengt_WahlUeberDieTabelle_KopfSinkt"/>): Haende sind in der stehenden Figur die Dreiecke ganz
    /// aussen und unten (|x| ab 0,496, y bis 1,3667, genau 224), Beine die uebrigen ganz unter der Huefte (y unter 1,30). Unter
    /// einer Ecke der Hand liegt ein Bein, wenn eine Bein-Ecke waagrecht hoechstens 0,12 entfernt ist.
    /// </summary>
    internal static (float Links, float Rechts) HandUeberOberschenkel(string modell)
    {
        var g = SpielGrafikTests.Bibliothek.Value;
        var steht = g.Modell(Figur.Modell)!.Ecken;
        var sitzt = g.Modell(Figur.BildName(modell, 0))!.Ecken;
        Assert.Equal(steht.Length, sitzt.Length);
        var hoehe = Enumerable.Range(0, steht.Length / 3).Max(i => steht[(i * 3) + 1]);
        var hand = new List<int>();
        var bein = new List<int>();
        for (var t = 0; t < steht.Length / 9; t++)
        {
            var ecken = Enumerable.Range(0, 3).Select(e => new Vector3(steht[(t * 9) + (e * 3)], steht[(t * 9) + (e * 3) + 1], steht[(t * 9) + (e * 3) + 2])).ToList();
            if (ecken.All(e => MathF.Abs(e.X) >= 0.496f && e.Y <= 1.3667f))
            {
                hand.Add(t);
            }
            else if (ecken.All(e => e.Y < 1.30f))
            {
                bein.Add(t);
            }
        }
        Assert.Equal(224, hand.Count);
        IEnumerable<Vector3> Ecken(IEnumerable<int> dreiecke) =>
            dreiecke.SelectMany(t => Enumerable.Range(0, 3).Select(e => new Vector3(sitzt[(t * 9) + (e * 3)], sitzt[(t * 9) + (e * 3) + 1], sitzt[(t * 9) + (e * 3) + 2])));
        float Seite(int vorzeichen)
        {
            var beine = Ecken(bein).Where(e => e.X * vorzeichen > 0).ToList();
            var abstaende = Ecken(hand).Where(e => e.X * vorzeichen > 0).Select(e =>
            {
                var unter = beine.Where(b => MathF.Sqrt(((b.X - e.X) * (b.X - e.X)) + ((b.Z - e.Z) * (b.Z - e.Z))) < 0.12f && b.Y < e.Y + 0.3f).ToList();
                return unter.Count == 0 ? (float?)null : e.Y - unter.Max(b => b.Y);
            }).Where(a => a is not null).Select(a => a!.Value).ToList();
            Assert.True(abstaende.Count > 100, $"{modell}: nur {abstaende.Count} Hand-Ecken ueber dem Bein");
            return abstaende.Min() / hoehe;
        }
        return (Seite(1), Seite(-1));
    }

    [Fact]
    public void Zurueckgelehnt_HaendeRuhenAufDenOberschenkeln_KeineUnterarmeInDerLuft_GegenprobeAlteHaltung()
    {
        // Abnahmesatz 395: „Wer zurueckgelehnt sitzt, hat keine Unterarme in der Luft; die Haende ruhen auf Oberschenkel oder Lehne.“
        // Grenze: die tiefste Ecke jeder Hand hoechstens 0,05 Figurhoehe ueber dem Oberschenkel und nicht tiefer als 0,05 darin.
        // Durchdringung mit Sofa, Sessel und Liegestuhl (0 Ecken, ±0,02) prueft SpielHaltungTests an jedem Platz mit diesem Bild.
        var (links, rechts) = HandUeberOberschenkel(Figur.SitzBild(SitzArt.Zurueck));
        Assert.InRange(links, -0.05f, 0.05f);
        Assert.InRange(rechts, -0.05f, 0.05f);
        // Gegenprobe: die alte Haltung (bis A 0.97.0) haelt die Haende gut 0,1 Figurhoehe ueber den Beinen
        Figur.ZurueckAltFuerTests(true);
        try
        {
            Assert.Equal(Figur.SitzenZurueck, Figur.SitzBild(SitzArt.Zurueck));
            var (altL, altR) = HandUeberOberschenkel(Figur.SitzBild(SitzArt.Zurueck));
            Assert.True(altL > 0.05f && altR > 0.05f, $"alt {altL:0.000} {altR:0.000}");
        }
        finally
        {
            Figur.ZurueckAltFuerTests(false);
        }
    }

    /// <summary>
    /// Welle A 0.98.0 (Weisung P12-315, Sammelliste 396). Abnahmesatz: „Kriechen auf eine Tuer zu und hindurch aendert die
    /// Blickrichtung der Figur nicht von selbst.“ An jeder Tuer der Stadt 1 (Fassung 2) mit geradem Zugang: draussen mit dem Stick
    /// (freies Gehen) bis vor die Tuer, drinnen gleich hinter der Tuer mit Blick zur Tuer; je Stelle „Kriechen“ wie am PC (ohne Blick)
    /// und wie mit Stick in der Ich-Sicht (mit Blick). Die Richtung bleibt immer gleich. Gegenprobe: mit der alten Regel (Drehung in
    /// eine freie Richtung) dreht sich die Figur an Tueren von selbst.
    /// </summary>
    [Fact]
    public void Kriechen_VorUndHinterJederTuer_BehaeltDieRichtung_GegenprobeAlteDrehung()
    {
        var (pruefungen, gekrochen, gedreht) = KriechenAnTueren(alt: false);
        Assert.True(pruefungen >= 20, "geprueft: " + pruefungen);
        Assert.True(gekrochen >= pruefungen / 2, $"gekrochen {gekrochen} von {pruefungen}");
        Assert.Equal(0, gedreht);
        var altGedreht = 0;
        StadtSpiel.KoerperDrehenAltFuerTests(true);
        try
        {
            altGedreht = KriechenAnTueren(alt: true).Gedreht;
        }
        finally
        {
            StadtSpiel.KoerperDrehenAltFuerTests(false);
        }
        Assert.True(altGedreht > 0, "Gegenprobe: die alte Regel dreht an keiner Tuer");
    }

    private static (int Pruefungen, int Gekrochen, int Gedreht) KriechenAnTueren(bool alt)
    {
        var gedreht = 0;
        var s = SpielMitfahrtTests.StadtNachFassung(2, grafik: SpielGrafikTests.Bibliothek.Value);
        var sz = s.Szene;
        int pruefungen = 0, gekrochen = 0;
        void Pruefen(string wo, float? blick)
        {
            var vorher = blick ?? s.FigurRichtung;
            var richtungVorher = s.FigurRichtung;
            var (x, z) = (s.FigurX, s.FigurZ);
            var ok = s.Kriechen(blick);
            // seit A 1.7.0 (flach liegen braucht mehr Platz) kann Kriechen mit Blick abgelehnt werden: dann bleibt die Figur, wie sie stand
            if (!ok)
            {
                vorher = richtungVorher;
            }
            pruefungen++;
            if (ok)
            {
                gekrochen++;
                Assert.Equal(Koerperhaltung.Kriechen, s.Koerper);
                // gerutscht hoechstens 0,4 Figurhoehen, nur laengs, nie zur Seite
                var h = s.ImInnenraum ? Innenraum.FigurHoehe : Figur.StadtHoehe;
                var b = vorher * MathF.PI / 180f;
                var weg = new Vector2(s.FigurX - x, s.FigurZ - z);
                Assert.True(weg.Length() <= (0.4f * h) + 1e-4f, $"{wo}: {weg.Length():0.000}");
                Assert.True(MathF.Abs((weg.X * MathF.Cos(b)) - (weg.Y * MathF.Sin(b))) < 1e-3f, $"{wo}: seitlich");
                Assert.True(s.Kriechen(blick));
                Assert.Equal(Koerperhaltung.Stehen, s.Koerper);
            }
            else
            {
                Assert.Equal(SpielProbeTexte.KeinPlatzKriechen, s.HaltungHinweis);
            }
            var d = MathF.Abs((((s.FigurRichtung - vorher) % 360f) + 540f) % 360f - 180f);
            if (d > 0.01f)
            {
                gedreht++;
                Assert.True(alt, $"{wo}: Richtung {vorher:0} -> {s.FigurRichtung:0}");
            }
        }
        foreach (var ort in sz.Orte.Where(o => s.HatInnenraum(o.Id)))
        {
            foreach (var g in Enumerable.Range(0, 24).Select(i => i * 15.0))
            {
                var (rx, rz) = (Math.Sin(g * Math.PI / 180), Math.Cos(g * Math.PI / 180));
                var (sx, sz0) = (ort.StehX - (rx * 0.8), ort.StehZ - (rz * 0.8));
                if (!Enumerable.Range(0, 41).All(i => sz.Laufraster.KannStehen(sx + (rx * i * 0.02), sz0 + (rz * i * 0.02))
                    && !sz.Laufraster.FeinGesperrt(sx + (rx * i * 0.02), sz0 + (rz * i * 0.02)))
                    || sz.Orte.Any(o => o != ort && Math.Abs(o.StehX - ort.StehX) + Math.Abs(o.StehZ - ort.StehZ) < 1.2))
                {
                    continue;
                }
                // draussen: mit dem Stick bis vor die Tuer, dann wie am PC und wie in der Ich-Sicht
                s.StelleFuerTests(sx, sz0);
                for (var i = 0; i < 6; i++)
                {
                    s.FreiGehen(rx, rz, 1.0 / 30);
                }
                s.FreiGehen(0, 0, 1);
                // den kurzen Rest bis vor die Tuer zu Ende gehen
                SpielHaltungBedienungTests.Ankommen(s);
                Pruefen($"{ort.Id} draussen PC", null);
                Pruefen($"{ort.Id} draussen Stick", s.FigurRichtung);
                // drinnen: gleich hinter der Tuer, Blick zur Tuer (naechste Wand vom Startplatz)
                if (!s.Betreten())
                {
                    break;
                }
                var innen = s.Innen!;
                var tuer = new[] { (innen.StartX, 270f), (innen.Breite - innen.StartX, 90f), (innen.StartZ, 180f), (innen.Tiefe - innen.StartZ, 0f) }.MinBy(t => t.Item1).Item2;
                Pruefen($"{ort.Id} drinnen Stick", tuer);
                Pruefen($"{ort.Id} drinnen PC", null);
                s.Verlassen();
                break;
            }
        }
        return (pruefungen, gekrochen, gedreht);
    }

    /// <summary>Alle Raeume, je Raum ein Raster von Stellen, an denen die Figur steht (Laufraster), Blick in 8 Richtungen.</summary>
    private static IEnumerable<(string Wo, Innenraum Innen, Vector2 Ort, float Blick)> Stellen()
    {
        var gesehen = new HashSet<string>();
        foreach (var (name, innenraeume) in SpielWandTests.Fassungen())
        {
            foreach (var innen in SpielWandTests.AlleRaeume(innenraeume).Where(i => i.Fest is null))
            {
                if (!gesehen.Add(innen.Ansicht + "|" + innen.Breite + "|" + innen.Tiefe + "|" + innen.Stuecke.Count + "|" + innen.Personen.Count))
                {
                    continue;
                }
                for (var x = 0.4f; x < innen.Breite; x += 1.2f)
                {
                    for (var z = 0.4f; z < innen.Tiefe; z += 1.2f)
                    {
                        for (var r = 0; r < 8; r++)
                        {
                            yield return ($"{name} {innen.Ansicht} ({x:0.0}, {z:0.0}) {r * 45}°", innen, new Vector2(x, z), r * MathF.PI / 4f);
                        }
                    }
                }
            }
        }
    }

    /// <summary>
    /// A 1.17.0 (REGELN „Ablauf einer Welle“ C, lokal im vollen Lauf 91-101 s, allein rund 53 s): der Test laeuft ohne
    /// Nebenlaeufer in der Sammlung <c>Figur allein</c>, damit seine Arbeit nebeneinander alle Kerne hat; Stellen, Figuren und
    /// Pruefungen sind unveraendert.
    /// </summary>
    [Collection("Figur allein")]
    public class Allein
    {
        [Fact]
        public void DuckenUndKriechen_WoErlaubt_BeruehrtNichtsUndNieDurchDieWand_GegenprobeOhnePruefung()
        {
            var g = SpielGrafikTests.Bibliothek.Value;
            var figuren = new Dictionary<(Koerperhaltung, int), List<List<SpielSitzenTests.Dreieck>>>();
            List<List<SpielSitzenTests.Dreieck>> Bilder(Koerperhaltung h, int kleid)
            {
                if (!figuren.TryGetValue((h, kleid), out var d))
                {
                    // Kriechen seit A 1.7.0: das stille Bild und jedes Bild der Bewegung Robben, JEDES FUER SICH (Innen zaehlt Strahl-Treffer
                    // gerade/ungerade; mehrere Bilder in einem Netz liessen einen Punkt in zwei Bildern als "draussen" gelten)
                    d = h == Koerperhaltung.Ducken
                        ? [SpielSitzenTests.Dreiecke(Figur.Netz(g, null, 1f, SpielHaltungTests.Kleider[kleid], Figur.Ducken, 0), Matrix4x4.Identity)]
                        : [SpielSitzenTests.Dreiecke(Figur.Netz(g, null, 1f, SpielHaltungTests.Kleider[kleid], Figur.RobbenStill, 0), Matrix4x4.Identity),
                            .. Enumerable.Range(0, Figur.RobbenBilder).Select(b => SpielSitzenTests.Dreiecke(Figur.Netz(g, null, 1f, SpielHaltungTests.Kleider[kleid], Figur.Robben, b), Matrix4x4.Identity))];
                    figuren[(h, kleid)] = d;
                }
                return d;
            }
            var hindernisse = new Dictionary<Innenraum, List<(string Name, List<SpielSitzenTests.Dreieck> D, Vector3 Min, Vector3 Max)>>();
            var wandListen = new Dictionary<Innenraum, List<SpielWandTests.WandTeil>>();
            var funde = new List<string>();
            int erlaubt = 0, verboten = 0, gegenFunde = 0;
            var zaehler = 0;
            // Sammelliste 453: zuerst nacheinander wie bisher entscheiden, welche Stellen geprueft werden (KoerperFrei, jede 7. verbotene),
            // dann die teure Pruefung der Figur nebeneinander; gezaehlt und gesammelt wird danach in derselben Reihenfolge wie vorher
            var arbeit = new List<(string Wo, Innenraum Innen, Vector2 Ort, float Blick, Koerperhaltung Haltung, bool Frei)>();
            foreach (var (wo, innen, ort, blick) in Stellen())
            {
                foreach (var haltung in new[] { Koerperhaltung.Ducken, Koerperhaltung.Kriechen })
                {
                    var frei = innen.KoerperFrei(ort, blick, haltung);
                    // jede 7. verbotene Stelle als Gegenprobe pruefen (die Figur dort zeigt Funde), alle erlaubten ganz
                    if (!frei && ++zaehler % 7 != 0)
                    {
                        verboten++;
                        continue;
                    }
                    if (!hindernisse.ContainsKey(innen))
                    {
                        // A 1.17.0: begehbare Teile schon hier heraus statt bei jedem Bild der Figur (gleiche Auswahl wie vorher)
                        hindernisse[innen] = SpielHaltungTests.Hindernisse(innen)
                            .Where(x => !ProbeWelt.BegehbareTypen.Any(b => x.Name.StartsWith(b + " ", StringComparison.Ordinal)))
                            .Select(x => SpielSitzenTests.Huelle(x.D) is var (mi, ma) ? (x.Name, x.D, mi, ma) : default).ToList();
                        wandListen[innen] = SpielWandTests.WandQuader(innen).ToList();
                    }
                    arbeit.Add((wo, innen, ort, blick, haltung, frei));
                }
            }
            // ohne Kopfbedeckung und mit dem Spitzhut (breiteste Krempe; die Muetze liegt innerhalb, Test KoerperQuader)
            int[] kleider = [0, 2];
            foreach (var haltung in new[] { Koerperhaltung.Ducken, Koerperhaltung.Kriechen })
            {
                foreach (var kleid in kleider)
                {
                    Bilder(haltung, kleid);
                }
            }
            var ergebnisse = new List<string>[arbeit.Count];
            Nebeneinander.Fuer(arbeit.Count, i =>
            {
                var (_, innen, ort, blick, haltung, _) = arbeit[i];
                var hin = hindernisse[innen];
                var waende = wandListen[innen].Select(w => SpielWandTests.Halbe(w, ort)).ToList();
                var gefunden = new List<string>();
                foreach (var kleid in kleider)
                {
                    if (gefunden.Count > 0)
                    {
                        break;
                    }
                    var lage = SpielHaltungTests.Lage(new Vector3(ort.X, 0, ort.Y), blick, Innenraum.FigurHoehe, Vector2.Zero);
                    foreach (var (bild, nr) in figuren[(haltung, kleid)].Select((b, k) => (b, k)))
                    {
                        var figur = bild.Select(d => new SpielSitzenTests.Dreieck(Vector3.Transform(d.A, lage), Vector3.Transform(d.B, lage), Vector3.Transform(d.C, lage))).ToList();
                        var text = haltung == Koerperhaltung.Kriechen ? $"{haltung} (Bild {nr})" : $"{haltung}";
                        // A 1.7.0: Huellen-Vorpruefung vor jeder teuren Pruefung (ergibt genau dasselbe: ohne Ueberschneidung der Huellen meldet
                        // Durchdringung 0 und KanteDurch nichts, Muster wie in SpielWandTests); noetig, weil Kriechen jetzt neun Bilder prueft
                        var (fmin, fmax) = SpielSitzenTests.Huelle(figur);
                        foreach (var (name, d, dmin, dmax) in hin)
                        {
                            if (fmin.X > dmax.X || fmin.Y > dmax.Y || fmin.Z > dmax.Z || dmin.X > fmax.X || dmin.Y > fmax.Y || dmin.Z > fmax.Z)
                            {
                                continue;
                            }
                            if (SpielHaltungTests.Durchdringung(figur, d) is > 0 and var n)
                            {
                                gefunden.Add($"{text} mit {name}: {n} Ecken");
                            }
                        }
                        if (waende.Where(w => w is var (lo, hi) && fmin.X < hi.X && fmax.X > lo.X && fmin.Y < hi.Y && fmax.Y > lo.Y && fmin.Z < hi.Z && fmax.Z > lo.Z)
                            .Any(w => figur.Any(d => SpielWandTests.KanteDurch(d.A, d.B, w.Lo, w.Hi) || SpielWandTests.KanteDurch(d.B, d.C, w.Lo, w.Hi) || SpielWandTests.KanteDurch(d.C, d.A, w.Lo, w.Hi))))
                        {
                            gefunden.Add($"{text} durch die Wand");
                        }
                        if (fmin.X < 0 || fmin.Z < 0 || fmax.X > innen.Breite || fmax.Z > innen.Tiefe)
                        {
                            gefunden.Add($"{text} aus dem Raum");
                        }
                        if (gefunden.Count > 0)
                        {
                            break;
                        }
                    }
                }
                ergebnisse[i] = gefunden;
            });
            for (var i = 0; i < arbeit.Count; i++)
            {
                if (arbeit[i].Frei)
                {
                    erlaubt++;
                    funde.AddRange(ergebnisse[i].Select(f => $"{arbeit[i].Wo}: {f}"));
                }
                else
                {
                    verboten++;
                    gegenFunde += ergebnisse[i].Count > 0 ? 1 : 0;
                }
            }
            Assert.True(funde.Count == 0, funde.Count + " Funde:\n" + string.Join("\n", funde.Take(30)));
            Assert.True(erlaubt > 1000, "erlaubt: " + erlaubt);
            Assert.True(verboten > 300, "verboten: " + verboten);
            // Gegenprobe: ohne Pruefung (jede Stelle erlaubt) gaebe es Beruehrungen
            Assert.True(gegenFunde > 20, "Gegenprobe: " + gegenFunde);
        }
    }

    [Fact]
    public void Springen_DrinnenNurMitPlatzUeberDemKopf_UnterDemTischNicht()
    {
        var g = SpielGrafikTests.Bibliothek.Value;
        var funde = new List<string>();
        var erlaubt = 0;
        var gesperrt = 0;
        foreach (var (wo, innen, ort, blick) in Stellen().Where((_, i) => i % 3 == 0))
        {
            if (!innen.KoerperFrei(ort, blick, Koerperhaltung.Ducken) || !innen.SprungFrei(ort, blick))
            {
                gesperrt++;
                continue;
            }
            erlaubt++;
            // hoechster Punkt: die Figur im Sprung beruehrt nichts
            var lage = Matrix4x4.CreateScale(Innenraum.FigurHoehe) * Matrix4x4.CreateRotationY(blick)
                * Matrix4x4.CreateTranslation(ort.X, Innenraum.SprungHoch * Innenraum.FigurHoehe, ort.Y);
            var figur = SpielSitzenTests.Dreiecke(Figur.Netz(g, null, 1f, SpielHaltungTests.Kleider[2], Figur.Springen, 0), lage);
            if (SpielSitzenTests.Huelle(figur).Max.Y > Innenraum.IchWandHoehe)
            {
                funde.Add($"{wo}: an der Decke");
            }
        }
        Assert.True(funde.Count == 0, string.Join("\n", funde.Take(20)));
        Assert.True(erlaubt > 500 && gesperrt > 50, $"erlaubt {erlaubt}, gesperrt {gesperrt}");
    }

    private static Spielablauf Spiel() => SpielHaltungBedienungTests.NeuesSpiel();

    [Fact]
    public void Springen_WegBildFuerBildGleich_KeinEreignis_ImGehenUndAnDerStelle()
    {
        // zweimal derselbe Weg in der Stadt, einmal mit Sprung: jede Stelle gleich, nur die Hoehe im Sprung anders
        var mit = SpielHaltungBedienungTests.ZuHause(Spiel());
        var ohne = SpielHaltungBedienungTests.ZuHause(Spiel());
        foreach (var s in new[] { mit, ohne })
        {
            s.Verlassen();
            Assert.False(s.ImInnenraum);
        }
        var zeilen = mit.Ablauf.Stand.Verlauf.Count;
        var ziel = mit.Szene.Orte.First(o => o.Id != mit.Jetzt.Ort);
        Assert.Equal(StadtGrund.Ok, mit.GeheZu(ziel.Id));
        Assert.Equal(StadtGrund.Ok, ohne.GeheZu(ziel.Id));
        var zeilenNachWeg = mit.Ablauf.Stand.Verlauf.Count;
        var hoch = 0f;
        for (var i = 0; i < 4000 && (mit.Geht || ohne.Geht); i++)
        {
            if (i % 40 == 5)
            {
                Assert.True(mit.Springen());
            }
            mit.HaltungTakt(0.05f);
            hoch = MathF.Max(hoch, mit.SprungHoehe);
            Assert.Equal(mit.Fortschreiten(0.05), ohne.Fortschreiten(0.05));
            Assert.Equal((ohne.FigurX, ohne.FigurZ), (mit.FigurX, mit.FigurZ));
        }
        Assert.InRange(hoch, Innenraum.SprungHoch * 0.95f, Innenraum.SprungHoch);
        // nur Darstellung: das Gehen schreibt wie ohne Sprung, der Sprung selbst nichts
        Assert.Equal(zeilenNachWeg, ohne.Ablauf.Stand.Verlauf.Count + (mit.Ablauf.Stand.Verlauf.Count - zeilenNachWeg));
        Assert.Equal(ohne.Ablauf.Stand.Verlauf.Count, mit.Ablauf.Stand.Verlauf.Count);
        Assert.True(zeilenNachWeg >= zeilen);
        // an der Stelle: Sprung endet nach SprungDauer, Modell nur im Sprung
        Assert.True(mit.Springen());
        Assert.Equal(Figur.Springen, mit.HaltungModell);
        for (var t = 0f; t < StadtSpiel.SprungDauer + 0.1f; t += 0.05f)
        {
            mit.HaltungTakt(0.05f);
        }
        Assert.False(mit.Springt);
        Assert.Null(mit.HaltungModell);
        Assert.Equal(0f, mit.SprungHoehe);
    }

    /// <summary>
    /// Ducken und Kriechen, seit A 0.99.0 (Sammelliste 400) auch im Gehen: die Haltung geht beim angetippten Weg mit (langsamer), nur
    /// Aufstehen oder ein Hindernis beendet sie; kein Ereignis. Gegenprobe 1: Stand bis A 0.98.0 (jedes Gehen beendet sie, im Gehen
    /// geht sie nicht). Gegenprobe 2: ohne 3D keine Haltung.
    /// </summary>
    [Fact]
    public void DuckenKriechen_ImGehenMit_NurAufstehenBeendet_KeinEreignis_Gegenproben()
    {
        var spiel = Spiel();
        var s = SpielHaltungBedienungTests.ZuHause(spiel);
        var zeilen = spiel.Speicher.Ereignisse().Count;
        // freie Stelle mitten im Raum suchen, von der aus 1,2 nach rechts (Blick 90 Grad) ueberall gekrochen werden kann
        var innen = s.Innen!;
        var rechts = MathF.PI / 2;
        var stelle = Enumerable.Range(0, 400).Select(i => new Vector2(0.5f + (i % 20 * 0.4f), 0.5f + (i / 20 * 0.4f)))
            .First(p => p.X + 1.2f < innen.Breite && p.Y < innen.Tiefe && innen.KoerperFrei(p, 0f, Koerperhaltung.Kriechen)
                && Enumerable.Range(0, 13).All(i => innen.KoerperFrei(p + new Vector2(i * 0.1f, 0), rechts, Koerperhaltung.Kriechen))
                && s.GeheZu(p.X, p.Y));
        SpielHaltungBedienungTests.Ankommen(s);
        Assert.True(s.Ducken(), s.HaltungHinweis);
        Assert.Equal(Koerperhaltung.Ducken, s.Koerper);
        Assert.Equal(Figur.Ducken, s.HaltungModell);
        Assert.Equal(SpielProbeTexte.DuDuckst, s.HaltungHinweis);
        // von Ducken direkt in Kriechen, dann noch einmal „Kriechen“ = aufstehen
        Assert.True(s.Kriechen());
        Assert.Equal(Koerperhaltung.Kriechen, s.Koerper);
        Assert.True(s.Kriechen());
        Assert.Equal(Koerperhaltung.Stehen, s.Koerper);
        Assert.Equal(SpielProbeTexte.DuStehst, s.HaltungHinweis);
        // kriechend einen Weg gehen: die Haltung bleibt unterwegs und nach der Ankunft
        Assert.True(s.Kriechen());
        Assert.True(s.GeheZu(stelle.X + 1.2, stelle.Y));
        Assert.True(s.Fortschreiten(0.05));
        Assert.Equal(Koerperhaltung.Kriechen, s.Koerper);
        SpielHaltungBedienungTests.Ankommen(s);
        Assert.Equal(Koerperhaltung.Kriechen, s.Koerper);
        // seit A 1.7.0: nach der Ankunft liegt die Figur still auf dem Bauch
        Assert.Equal(Figur.RobbenStill, s.HaltungModell);
        Assert.True(Vector2.Distance(new Vector2(s.FigurX, s.FigurZ), stelle + new Vector2(1.2f, 0)) < 0.05f, $"{s.FigurX}/{s.FigurZ}");
        // im Gehen ducken geht jetzt auch (vorher: „erst ankommen“)
        Assert.True(s.Kriechen());
        Assert.True(s.GeheZu(stelle.X, stelle.Y));
        Assert.True(s.Ducken(), s.HaltungHinweis);
        Assert.Equal(Koerperhaltung.Ducken, s.Koerper);
        SpielHaltungBedienungTests.Ankommen(s);
        Assert.Equal(Koerperhaltung.Ducken, s.Koerper);
        Assert.True(s.Ducken());
        Assert.Equal(Koerperhaltung.Stehen, s.Koerper);
        // nur Darstellung
        Assert.Equal(zeilen, spiel.Speicher.Ereignisse().Count);
        // Gegenprobe 1: Stand bis A 0.98.0, Gehen beendet die Haltung und im Gehen geht sie nicht
        StadtSpiel.HaltungGehenAltFuerTests = true;
        try
        {
            Assert.True(s.Kriechen());
            Assert.True(s.GeheZu(stelle.X + 1.2, stelle.Y));
            Assert.Equal(Koerperhaltung.Stehen, s.Koerper);
            Assert.False(s.Ducken());
            Assert.Equal(SpielProbeTexte.ErstAnkommenHaltung, s.HaltungHinweis);
            SpielHaltungBedienungTests.Ankommen(s);
            Assert.Equal(Koerperhaltung.Stehen, s.Koerper);
        }
        finally
        {
            StadtSpiel.HaltungGehenAltFuerTests = false;
        }
        // Gegenprobe 2: ohne 3D gibt es keine Haltung
        s.OhneDreiDSetzen(true);
        Assert.False(s.KoerperMoeglich);
        Assert.False(s.Ducken());
        Assert.Equal(Koerperhaltung.Stehen, s.Koerper);
    }

    [Fact]
    public void KeinPlatz_HinweisUndDrehung_GegenprobeOhnePruefung()
    {
        var s = SpielHaltungBedienungTests.ZuHause(Spiel());
        var innen = s.Innen!;
        // eine Stelle, an der man stehen, aber in keiner Richtung kriechen kann
        (float X, float Z)? eng = null;
        for (var x = 0.3f; x < innen.Breite && eng is null; x += 0.1f)
        {
            for (var z = 0.3f; z < innen.Tiefe && eng is null; z += 0.1f)
            {
                if (innen.KoerperFrei(new Vector2(x, z), 0, Koerperhaltung.Stehen)
                    && StadtSpiel.KoerperRichtungen.All(r => !innen.KoerperFrei(new Vector2(x, z), r * MathF.PI / 180f, Koerperhaltung.Kriechen))
                    && s.GeheZu(x, z))
                {
                    SpielHaltungBedienungTests.Ankommen(s);
                    // A 0.98.0 (Sammelliste 396): die Figur dreht sich nicht mehr von selbst, sie rutscht nur zurueck; eng = auch das hilft nicht
                    var b = s.FigurRichtung * MathF.PI / 180f;
                    var zurueck = new Vector2(-MathF.Sin(b), -MathF.Cos(b)) * (StadtSpiel.KoerperZurueckSchritt * Innenraum.FigurHoehe);
                    if (StadtSpiel.KoerperRichtungen.All(r => !innen.KoerperFrei(new Vector2(s.FigurX, s.FigurZ), (s.FigurRichtung + r) * MathF.PI / 180f, Koerperhaltung.Kriechen))
                        && Enumerable.Range(-StadtSpiel.KoerperZurueckSchritte, (2 * StadtSpiel.KoerperZurueckSchritte) + 1).All(i => !innen.KoerperFrei(new Vector2(s.FigurX, s.FigurZ) + (zurueck * i), b, Koerperhaltung.Kriechen)))
                    {
                        eng = (s.FigurX, s.FigurZ);
                    }
                }
            }
        }
        Assert.NotNull(eng);
        var richtung = s.FigurRichtung;
        Assert.False(s.Kriechen());
        Assert.Equal(richtung, s.FigurRichtung);
        Assert.Equal(SpielProbeTexte.KeinPlatzKriechen, s.HaltungHinweis);
        Assert.StartsWith(SpielProbeTexte.KeinPlatzKriechen, s.Zeile, StringComparison.Ordinal);
        Assert.False(s.Kriechen());
        // der Hinweis steht nur einmal vor der Zeile
        Assert.Equal(1, s.Zeile.Split(SpielProbeTexte.KeinPlatzKriechen).Length - 1);
        StadtSpiel.KoerperFreiAltFuerTests(true);
        try
        {
            Assert.True(s.Kriechen());
        }
        finally
        {
            StadtSpiel.KoerperFreiAltFuerTests(false);
        }
    }

    [Theory]
    [InlineData("sofa")]
    [InlineData("sessel")]
    [InlineData("liegestuhl")]
    public void Zuruecklehnen_SofaSesselLiegestuhl_UndAufrichten_KeinEreignis(string moebel)
    {
        var spiel = Spiel();
        SpielHaltungBedienungTests.KaufenUndAufstellen(spiel, moebel);
        var s = SpielHaltungBedienungTests.ZuHause(spiel);
        var zeilen = spiel.Speicher.Ereignisse().Count;
        var platz = SpielHaltungBedienungTests.PlatzVon(s, moebel);
        var zurueck = s.Innen!.ZurueckZu(platz);
        Assert.NotNull(zurueck);
        Assert.Equal(SitzArt.Zurueck, zurueck!.Art);
        Assert.Same(platz, s.Innen.SitzZu(zurueck));
        var vor = platz.Ort + (new Vector3(MathF.Sin(platz.Blick), 0, MathF.Cos(platz.Blick)) * 0.8f);
        s.GeheZu(vor.X, vor.Z);
        SpielHaltungBedienungTests.Ankommen(s);
        // stehend kein „Zurücklehnen“; „Hinsetzen“ setzt gerade hin
        Assert.False(SpielHaltungBedienungTests.Hat(s, StadtSpiel.AktionZuruecklehnen));
        Assert.True(s.Knopf(StadtSpiel.AktionHinsetzen));
        Assert.Equal(SitzArt.Sitzen, s.MeinPlatz?.Art);
        Assert.True(SpielHaltungBedienungTests.Hat(s, StadtSpiel.AktionZuruecklehnen), string.Join(",", s.Knoepfe));
        Assert.True(s.Knopf(StadtSpiel.AktionZuruecklehnen));
        Assert.Equal(SitzArt.Zurueck, s.MeinPlatz?.Art);
        Assert.Equal(SitzArt.Zurueck, s.HaltungArt);
        Assert.StartsWith(SpielProbeTexte.DuSitztZurueck, s.Zeile, StringComparison.Ordinal);
        Assert.True(SpielHaltungBedienungTests.Hat(s, StadtSpiel.AktionAufrichten) && SpielHaltungBedienungTests.Hat(s, StadtSpiel.AktionAufstehen));
        Assert.False(SpielHaltungBedienungTests.Hat(s, StadtSpiel.AktionZuruecklehnen));
        Assert.True(s.Knopf(StadtSpiel.AktionAufrichten));
        Assert.Equal(SitzArt.Sitzen, s.MeinPlatz?.Art);
        Assert.True(s.Knopf(StadtSpiel.AktionZuruecklehnen));
        Assert.True(s.Knopf(StadtSpiel.AktionAufstehen));
        Assert.Null(s.MeinPlatz);
        // im Sitzen keine Haltungen
        Assert.True(s.Knopf(StadtSpiel.AktionHinsetzen));
        Assert.False(s.KoerperMoeglich);
        Assert.False(s.Ducken());
        Assert.Equal(SpielProbeTexte.ErstAufstehen, s.HaltungHinweis);
        Assert.Equal(zeilen, spiel.Speicher.Ereignisse().Count);
    }

    [Fact]
    public void IchSicht_AugeSinktGeducktUndSteigtImSprung_GegenprobeStehhoehe()
    {
        var s = SpielHaltungBedienungTests.ZuHause(Spiel());
        var innen = s.Innen!;
        var stelle = Enumerable.Range(0, 400).Select(i => new Vector2(0.5f + (i % 20 * 0.4f), 0.5f + (i / 20 * 0.4f)))
            // frei in jeder Blickrichtung (die Figur kommt mit dem Blick ihres Wegs an; A 1.62.0: neben der laengeren Matratze
            // war die erste Stelle nur mit Blick 0 frei)
            .First(p => p.X < innen.Breite && p.Y < innen.Tiefe && Enumerable.Range(0, 8).All(r => innen.KoerperFrei(p, r * MathF.PI / 4, Koerperhaltung.Ducken)
                && innen.SprungFrei(p, r * MathF.PI / 4)) && s.GeheZu(p.X, p.Y));
        SpielHaltungBedienungTests.Ankommen(s);
        var stehend = IchSicht.Auge(s).Y;
        Assert.True(s.Ducken());
        var geduckt = IchSicht.Auge(s).Y;
        Assert.Equal(stehend - (Figur.KopfSenkung(s.Grafik, Figur.Ducken) * Innenraum.FigurHoehe), geduckt, 4);
        IchSicht.AugeStehendFuerTests(true);
        try
        {
            Assert.Equal(stehend, IchSicht.Auge(s).Y, 5);
        }
        finally
        {
            IchSicht.AugeStehendFuerTests(false);
        }
        Assert.True(s.Ducken());
        Assert.True(s.Springen());
        s.HaltungTakt(StadtSpiel.SprungDauer / 2);
        Assert.True(IchSicht.Auge(s).Y > stehend + (0.15f * Innenraum.FigurHoehe));
        // Umsehen geduckt: der Koerper dreht nur, wo Platz ist (sonst bleibt er, und IchSicht.Takt stellt die Kamera zurueck)
        s.HaltungTakt(StadtSpiel.SprungDauer);
        Assert.True(s.Ducken());
        for (var r = 0f; r < 360f; r += 15f)
        {
            var vorher = s.FigurRichtung;
            var frei = s.KoerperFreiBei(s.FigurX, s.FigurZ, r, Koerperhaltung.Ducken);
            Assert.Equal(frei, s.KoerperDrehen(r));
            Assert.Equal(frei ? r : vorher, s.FigurRichtung, 3);
        }
    }
}

/// <summary>A 1.17.0: lange Kollisionspruefung der Figur ohne Nebenlaeufer (gleiche Pruefungen, nur mehr Kerne frei).</summary>
[CollectionDefinition("Figur allein", DisableParallelization = true)]
public class FigurAlleinSammlung;
