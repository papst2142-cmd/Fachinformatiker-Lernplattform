using Godot;

namespace Lichtleiter.Bau;

/// <summary>
/// Versunkene Stadt der Abschnitte 31 bis 40 (Weisung ARK-88, Plan SS-22): Bauten (<c>st_</c>), der steinerne Waechter (<c>w_</c>) und drei Tiere (<c>g_</c>).
/// Farbregel: Gelb = Schallziel, gelber Griffring = greifen, Weiss-Hellblau = Minenziel, Orange/Rot = Gefahr. Tiere tragen nie die Oberflaeche der Umgebung.
/// </summary>
public static partial class Modelle
{
    private const string Marmor = "#d8ccae", MarmorTief = "#8f8468", Moos = "#5f7a52", Gold = "#c9a04a", Bronze = "#7a6238", Patina = "#4d7f6c", HelmDunkel = "#1b1a1c";

    public static IEnumerable<(string Name, Netz Netz)> Stadt()
    {
        yield return ("st_saeule", SaeuleGanz(6.4f, true));
        yield return ("st_stumpf", SaeuleGanz(3.1f, false));
        yield return ("st_trommel", Verwittert(new Netz().Ort(0, 0.55f, 0), n => Kannelur(n.Ort(-0.7f, 0.55f, 0, rz: -90), 1.4f, 0.62f, 0.62f), 5));
        yield return ("st_tempel", Tempel());
        yield return ("st_aquaedukt", Aquaedukt());
        yield return ("st_haus", StadtHaus());
        yield return ("st_amphore", Amphore());
        yield return ("st_statue", Statue());
        yield return ("st_koralle", Koralle());
        yield return ("st_treppe", Treppe());
        yield return ("st_pflaster", Pflaster());
        yield return ("st_spiegel", Spiegel());
        yield return ("st_kugel", Steinkugel());
        yield return ("st_tor", Tor());
        yield return ("st_torplatte", Torplatte());
        yield return ("st_platte", Bodenplatte());
        yield return ("st_gesicht", Steingesicht());
        yield return ("st_waechter", KleinerWaechter());
        yield return ("w_koerper", WaechterKoerper());
        yield return ("w_glied", WaechterGlied());
        yield return ("w_faust", WaechterFaust());
        yield return ("w_hand", WaechterHand());
        yield return ("w_siegel", Siegel());
        yield return ("w_kern", Kern());
        yield return ("g_krebshaus", Krebshaus());
        yield return ("g_krebs", Krebs());
        yield return ("g_feuerfisch", Rotfeuerfisch());
        yield return ("g_rochen", Rochen());
    }

    /// <summary>Weiches Rauschen (etwa -1 bis 1) aus drei Lagen, ueberall stetig: gleiche Ecke = gleicher Wert.</summary>
    private static float Rauschen(Vector3 p, int zufall)
    {
        var (summe, staerke) = (0f, 0.55f);
        for (var i = 0; i < 3; i++)
        {
            summe += Gitter((p * (1 << i)) + new Vector3(zufall * 7.31f, zufall * 3.17f, i * 5.7f)) * staerke;
            staerke *= 0.5f;
        }
        return summe;

        static float Gitter(Vector3 q)
        {
            var g = q.Floor();
            var f = q - g;
            f = f * f * ((Vector3.One * 3) - (f * 2));
            float W(float x, float y, float z)
            {
                var h = Mathf.Sin(((g.X + x) * 127.1f) + ((g.Y + y) * 311.7f) + ((g.Z + z) * 74.7f)) * 43758.547f;
                return ((h - Mathf.Floor(h)) * 2) - 1;
            }
            float X(float y, float z) => Mathf.Lerp(W(0, y, z), W(1, y, z), f.X);
            return Mathf.Lerp(Mathf.Lerp(X(0, 0), X(1, 0), f.Y), Mathf.Lerp(X(0, 1), X(1, 1), f.Y), f.Z);
        }
    }

    /// <summary>Stein mit Flecken: hell, dunkel in den Tiefen, Moos in Placken.</summary>
    private static Netz Verwittert(Netz n, Action<Netz> bauen, int zufall, string hell = Marmor, string tief = MarmorTief, string moos = Moos, float viel = 0.5f)
    {
        var ab = n.Dreiecke;
        bauen(n);
        n.Ort();
        var (h, t, m) = (Color.FromHtml(hell), Color.FromHtml(tief), Color.FromHtml(moos));
        return n.Bunt(ab, e => (h.Lerp(t, Mathf.SmoothStep(-0.3f, 0.55f, Rauschen(e * 0.9f, zufall))).Lerp(m, Mathf.SmoothStep(0.05f, 0.4f, Rauschen(e * 0.55f, zufall + 7)) * viel), 0));
    }

    /// <summary>Kannelierter Schaft ab dem Ursprung nach oben.</summary>
    private static void Kannelur(Netz n, float hoehe, float unten, float oben, int rillen = 12, int stufen = 1)
    {
        var ringe = new List<Vector3[]>();
        for (var k = 0; k <= stufen; k++)
        {
            var t = k / (float)stufen;
            var r = Mathf.Lerp(unten, oben, t);
            var ring = new Vector3[rillen * 2];
            for (var i = 0; i < ring.Length; i++)
            {
                var w = Mathf.Tau * i / ring.Length;
                var rr = r * (i % 2 == 0 ? 1f : 0.87f);
                ring[i] = new Vector3(Mathf.Cos(w) * rr, hoehe * t, Mathf.Sin(w) * rr);
            }
            ringe.Add(ring);
        }
        for (var k = 0; k < stufen; k++)
        {
            var mitte = (Netz.Mitte(ringe[k]) + Netz.Mitte(ringe[k + 1])) / 2;
            for (var i = 0; i < ringe[k].Length; i++)
            {
                var j = (i + 1) % ringe[k].Length;
                n.Viereck(ringe[k][i], ringe[k][j], ringe[k + 1][j], ringe[k + 1][i], mitte);
            }
        }
        foreach (var (ring, y) in new[] { (ringe[0], -1f), (ringe[^1], 1f) })
        {
            for (var i = 0; i < ring.Length; i++)
            {
                n.Dreieck(Netz.Mitte(ring), ring[i], ring[(i + 1) % ring.Length], Netz.Mitte(ring) - new Vector3(0, y, 0));
            }
        }
    }

    private static Netz SaeuleGanz(float hoehe, bool kapitell) => Verwittert(new Netz(), n =>
    {
        n.Ort(0, 0.15f).Kasten(1.7f, 0.3f, 1.7f);
        n.Ort(0, 0.3f).Saeule(12, 0.8f, 0.68f, 0.28f);
        Kannelur(n.Ort(0, 0.58f), hoehe - (kapitell ? 1.3f : 0.9f), 0.62f, 0.5f, 12, 3);
        if (kapitell)
        {
            n.Ort(0, hoehe - 0.72f).Saeule(12, 0.5f, 0.86f, 0.38f);
            n.Ort(0, hoehe - 0.17f).Kasten(1.75f, 0.34f, 1.75f);
        }
        else
        {
            // Bruchkante
            n.Ort(0.1f, hoehe - 0.4f, 0, rz: 24, gx: 0.5f, gy: 0.42f, gz: 0.5f).Kugel(1f, 1, 0.2f, 4);
        }
    }, 3);

    private static Netz Tempel() => Verwittert(new Netz(), n =>
    {
        for (var s = 0; s < 3; s++)
        {
            n.Ort(0, 0.2f + (s * 0.4f)).Kasten(15f - (s * 1f), 0.4f, 7f - (s * 0.8f));
        }
        foreach (var x in new[] { -5.6f, -3.36f, -1.12f, 1.12f, 3.36f, 5.6f })
        {
            if (x > 3.4f && x < 5.7f)
            {
                Kannelur(n.Ort(x, 1.2f, 2.1f), 2.3f, 0.52f, 0.47f, 9, 2);
                continue;
            }
            Kannelur(n.Ort(x, 1.2f, 2.1f), 5f, 0.52f, 0.42f, 9, 2);
            n.Ort(x, 6.2f, 2.1f).Saeule(9, 0.42f, 0.72f, 0.3f);
            n.Ort(x, 6.6f, 2.1f).Kasten(1.45f, 0.24f, 1.45f);
        }
        // Rueckwand mit dunklem Tor, Gebaelk und Giebel (rechte Ecke abgebrochen)
        n.Ort(-4.2f, 3.7f, -1.4f).Kasten(4.6f, 5.2f, 0.6f);
        n.Ort(4.2f, 3.2f, -1.4f).Kasten(4.6f, 4.2f, 0.6f);
        n.Ort(-1.1f, 7.1f, 1.6f).Kasten(11.2f, 0.8f, 2.6f);
        n.Ort(-1.1f, 7.65f, 1.6f).Kasten(11.9f, 0.3f, 3f);
        var (l, r, o) = (-7f, 4.4f, 10.2f);
        foreach (var z in new[] { 0.4f, 2.9f })
        {
            n.Ort().Dreieck(new(l, 7.8f, z), new(-0.6f, o, z), new(r, 7.8f, z), new(0, 8.5f, 1.6f));
        }
        n.Viereck(new(l, 7.8f, 0.4f), new(-0.6f, o, 0.4f), new(-0.6f, o, 2.9f), new(l, 7.8f, 2.9f), new(0, 8f, 1.6f));
        n.Viereck(new(r, 7.8f, 0.4f), new(-0.6f, o, 0.4f), new(-0.6f, o, 2.9f), new(r, 7.8f, 2.9f), new(0, 8f, 1.6f));
        n.Ort(-0.8f, 8.75f, 2.95f, rx: 90).Saeule(14, 0.75f, 0.75f, 0.16f);
    }, 11);

    private static Netz Aquaedukt() => Verwittert(new Netz(), n =>
    {
        // ein Joch, 8 m breit, laesst sich aneinanderreihen
        const float Halb = 2.9f, Fuss = 4.6f;
        foreach (var s in new[] { -1f, 1f })
        {
            n.Ort(s * 3.45f, (Fuss / 2) - 1f).Kasten(1.1f, Fuss + 2f, 2.2f);
            n.Ort(s * 3.45f, 0.35f).Kasten(1.15f, 0.7f, 2.7f);
            n.Ort(s * 3.45f, Fuss).Kasten(1.15f, 0.3f, 2.6f);
        }
        const int Steine = 11;
        for (var i = 0; i < Steine; i++)
        {
            var (a, b) = (Mathf.Pi * i / Steine, Mathf.Pi * (i + 1) / Steine);
            Vector3 P(float w, float r, float z) => new(Mathf.Cos(w) * r, Fuss + 0.15f + (Mathf.Sin(w) * r), z);
            var mitte = (P(a, Halb + 0.3f, 0) + P(b, Halb + 0.3f, 0)) / 2;
            foreach (var z in new[] { -1.2f, 1.2f })
            {
                n.Ort().Viereck(P(a, Halb, z), P(b, Halb, z), P(b, Halb + 0.55f, z), P(a, Halb + 0.55f, z), mitte);
                // Fuellung bis zur Rinne
                Vector3 O(float w) => new(Mathf.Cos(w) * 4f, Fuss + 3.75f, z * 0.88f);
                n.Viereck(P(a, Halb + 0.5f, z * 0.88f), P(b, Halb + 0.5f, z * 0.88f), O(b), O(a), new Vector3(0, Fuss + 3f, 0));
            }
            if (i is 0 or Steine - 1)
            {
                // Zwickel zwischen Bogenanfang und Pfeilermitte
                var s = i == 0 ? 1f : -1f;
                foreach (var z in new[] { -1.05f, 1.05f })
                {
                    n.Dreieck(new(s * (Halb + 0.4f), Fuss + 0.1f, z), new(s * 4f, Fuss + 0.1f, z), new(s * 4f, Fuss + 3.75f, z), new Vector3(s * 3.6f, Fuss + 1f, 0));
                }
            }
            n.Viereck(P(a, Halb, -1.2f), P(b, Halb, -1.2f), P(b, Halb, 1.2f), P(a, Halb, 1.2f), mitte + ((mitte - new Vector3(0, Fuss, 0)) * 0.2f));
        }
        n.Ort(0, Fuss + 3.9f).Kasten(8.05f, 0.35f, 2.6f);
        n.Ort(0, Fuss + 4.4f, 0.95f).Kasten(8f, 0.7f, 0.4f);
        n.Ort(0, Fuss + 4.4f, -0.95f).Kasten(8f, 0.7f, 0.4f);
    }, 17, "#cdb98e", "#8a7a58");

    private static Netz StadtHaus()
    {
        var n = Verwittert(new Netz(), n =>
        {
            n.Ort(-2.4f, 1.9f, 0).Kasten(1.8f, 3.8f, 0.6f);
            n.Ort(0, 3.3f, 0).Kasten(3.2f, 1f, 0.6f);
            n.Ort(0, 0.45f, 0).Kasten(3.2f, 0.9f, 0.6f);
            n.Ort(2.3f, 1.5f, 0).Kasten(1.6f, 3f, 0.6f);
            n.Ort(0, 1.85f, 0).Kasten(0.3f, 1.9f, 0.4f);
            n.Ort(-3f, 1.6f, -2f).Kasten(0.6f, 3.2f, 4f);
            n.Ort(2.8f, 0.8f, -2f).Kasten(0.6f, 1.6f, 4f);
            n.Ort(-2.4f, 3.9f, 0).Kasten(2.1f, 0.3f, 0.9f);
        }, 23, "#c8a884", "#86694e");
        return n;
    }

    private static Netz Amphore()
    {
        var n = new Netz();
        n.Mit("#b8623a").Ort(0, 0, 0, rz: 90).Gedreht(10, (0, 0.08f), (0.12f, 0.16f), (0.5f, 0.42f), (0.85f, 0.46f), (1.12f, 0.3f), (1.25f, 0.14f), (1.5f, 0.13f), (1.56f, 0.2f));
        n.Mit("#2a2226").Ort(0, 0.62f).Saeule(10, 0.452f, 0.468f, 0.1f);
        n.Ort(0, 0.8f).Saeule(10, 0.472f, 0.47f, 0.05f);
        n.Mit("#a05230");
        foreach (var s in new[] { -1f, 1f })
        {
            n.Ort().Stange(new(s * 0.12f, 1.42f, 0), new(s * 0.36f, 1.36f, 0), 0.04f, 0.04f, 4);
            n.Stange(new(s * 0.36f, 1.36f, 0), new(s * 0.36f, 1.02f, 0), 0.04f, 0.04f, 4);
        }
        return n;
    }

    private static Netz Statue() => Verwittert(new Netz(), n =>
    {
        n.Ort(0, 0.5f).Kasten(1.9f, 1f, 1.9f, 0.9f);
        n.Ort(0, 1.05f).Kasten(1.9f, 0.16f, 1.9f);
        // Gewand mit Falten
        Kannelur(n.Ort(0, 1.1f, 0, gx: 1f, gy: 1f, gz: 0.8f), 2.3f, 0.72f, 0.5f, 9, 3);
        n.Ort(0, 3.85f, 0, gx: 0.68f, gy: 0.75f, gz: 0.42f).Kugel(1f, 2);
        n.Ort(0.05f, 3.6f, 0.12f, rz: 32, gx: 0.72f, gy: 0.2f, gz: 0.42f).Kugel(1f, 1);
        n.Ort(0, 4.45f).Saeule(7, 0.19f, 0.16f, 0.35f);
        n.Ort(0, 5f, 0, gx: 0.31f, gy: 0.4f, gz: 0.34f).Kugel(1f, 2);
        n.Ort(0, 5.18f, -0.04f, gx: 0.38f, gy: 0.3f, gz: 0.38f).Kugel(1f, 1, 0.08f, 3);
        // erhobener Arm mit Schale; der andere ist abgebrochen
        n.Ort().Stange(new(-0.6f, 4.2f, 0), new(-1.05f, 4.9f, 0.25f), 0.2f, 0.16f, 7);
        n.Stange(new(-1.05f, 4.9f, 0.25f), new(-0.95f, 5.7f, 0.4f), 0.15f, 0.11f, 7);
        n.Ort(-0.95f, 5.7f, 0.4f).Saeule(9, 0.12f, 0.46f, 0.3f);
        n.Ort().Stange(new(0.6f, 4.2f, 0), new(0.92f, 3.7f, 0.1f), 0.2f, 0.17f, 7);
    }, 29);

    private static Netz Koralle()
    {
        var n = new Netz();
        var z = new Random(9);
        void Ast(Vector3 von, float w, float lang, float dick, int tiefe)
        {
            var bis = von + new Vector3(Mathf.Sin(w) * lang, Mathf.Cos(w) * lang, (z.NextSingle() - 0.5f) * lang * 0.5f);
            n.Mit(tiefe == 0 ? "#ffffff" : "#dedede", 0, 0.03f).Ort().Stange(von, bis, dick, dick * 0.7f, 4);
            if (tiefe == 0)
            {
                return;
            }
            Ast(bis, w - 0.45f - (z.NextSingle() * 0.25f), lang * 0.78f, dick * 0.7f, tiefe - 1);
            Ast(bis, w + 0.4f + (z.NextSingle() * 0.25f), lang * 0.78f, dick * 0.7f, tiefe - 1);
        }
        Ast(Vector3.Zero, 0f, 0.42f, 0.1f, 3);
        Ast(new(0.05f, 0, 0.05f), 0.8f, 0.3f, 0.08f, 2);
        Ast(new(-0.05f, 0, 0.05f), -0.8f, 0.3f, 0.08f, 2);
        return n;
    }

    private static Netz Treppe() => Verwittert(new Netz(), n =>
    {
        for (var i = 0; i < 6; i++)
        {
            n.Ort(0, 0.2f + (i * 0.4f), -i * 0.55f).Kasten(9f - (i * 0.25f), 0.4f, 6f - (i * 0.6f));
        }
    }, 31);

    private static Netz Pflaster()
    {
        var n = new Netz();
        var z = new Random(3);
        for (var x = 0; x < 5; x++)
        {
            for (var y = 0; y < 3; y++)
            {
                if (z.NextSingle() < 0.14f)
                {
                    continue;
                }
                var f = Color.FromHtml(Marmor).Lerp(Color.FromHtml(MarmorTief), z.NextSingle() * 0.7f);
                n.Mit("#" + f.ToHtml(false)).Ort((x - 2) * 1.25f, 0.02f + (z.NextSingle() * 0.05f), (y - 1) * 1.25f, rx: (z.NextSingle() - 0.5f) * 5, rz: (z.NextSingle() - 0.5f) * 5).Kasten(1.17f, 0.16f, 1.17f, 0.96f);
            }
        }
        return n;
    }

    private static Netz Spiegel()
    {
        var n = Verwittert(new Netz(), n =>
        {
            n.Ort(0, 0.25f).Kasten(1.5f, 0.5f, 1.1f, 0.85f);
            n.Ort(-0.95f, 0.4f).Saeule(7, 0.16f, 0.12f, 2.1f);
            n.Ort(0.95f, 0.4f).Saeule(7, 0.16f, 0.12f, 2.1f);
        }, 37);
        // blanke Bronzescheibe, schraeg gestellt; gelber Griffring darunter
        n.Mit(Bronze).Ort(0, 2.1f, 0, rx: 90 - 18).Saeule(18, 0.95f, 0.95f, 0.12f);
        n.Mit("#f6e2a4", 0.55f).Ort(0, 2.14f, 0.1f, rx: 90 - 18).Saeule(18, 0.8f, 0.8f, 0.06f);
        n.Mit("#ffd23a", 0.8f).Ort(0, 0.95f, 0.35f, ry: 90).Reif(0.26f, 0.07f, 12, 5);
        return n;
    }

    private static Netz Steinkugel()
    {
        var n = Verwittert(new Netz(), n => n.Ort().Kugel(1.05f, 3, 0.012f, 3), 41);
        n.Mit("#6d6248");
        foreach (var (rx, ry) in new[] { (0f, 0f), (0f, 90f), (90f, 0f) })
        {
            n.Ort(0, 0, 0, rx: rx, ry: ry, rz: rx).Reif(1.03f, 0.07f, 22, 4);
        }
        return n;
    }

    /// <summary>Halbe Tiefe und Lage der Torplatte: sie laeuft vor dem Rahmen, das Boot faehrt davor und dahinter nie vorbei, nur darueber oder darunter.</summary>
    private const float TorTief = 1.3f;

    /// <summary>Torrahmen hinter dem Kabel: zwei Pfeiler, oben ein Sturz bis ueber das Kabel, in dem die Platte haengt; vorn unten ist er offen, damit man das Boot immer sieht.</summary>
    private static Netz Tor() => Verwittert(new Netz(), n =>
    {
        foreach (var s in new[] { -1f, 1f })
        {
            n.Ort(s * 1.75f, 5.2f, -2.1f).Kasten(1.1f, 11.4f, 1.5f);
            n.Ort(s * 1.75f, 0.2f, -2.1f).Kasten(1.5f, 1.4f, 1.9f);
            n.Ort(s * 1.75f, 9.9f, -2.1f).Kasten(1.4f, 0.4f, 1.8f);
        }
        // der Sturz ragt nach vorn ueber das Kabel: die Platte haengt sichtbar in ihm und nicht frei davor
        n.Ort(0, 10.9f, -0.5f).Kasten(5.2f, 1.1f, 4.4f);
        n.Ort(0, 11.6f, -0.5f).Kasten(5.6f, 0.3f, 4.8f);
    }, 43);

    /// <summary>Die Platte des Steintors, 4,2 m hoch und 1,2 m dick (Regeln: TorPlatte, TorDick), Ursprung an der Unterkante; unten ausgeklinkt fuer das Kabel.</summary>
    private static Netz Torplatte()
    {
        var n = Verwittert(new Netz(), n =>
        {
            n.Ort(0, 2.45f, -0.1f).Kasten(1.2f, 3.5f, 2f * TorTief);
            n.Ort(0, 0.35f, -0.95f).Kasten(1.2f, 0.7f, 0.9f);
            n.Ort(0, 0.35f, 0.85f).Kasten(1.2f, 0.7f, 0.7f);
            n.Ort(0, 4.05f, -0.1f).Kasten(1.36f, 0.3f, (2f * TorTief) + 0.2f);
        }, 44, "#b9ab8a", "#6f6650");
        // Kerben auf der Vorderkante: man sieht sofort, dass sich dieser Stein bewegt
        n.Mit("#5b5240");
        for (var i = 0; i < 4; i++)
        {
            n.Ort(0, 1.25f + (i * 0.75f), 1.19f).Kasten(0.72f, 0.14f, 0.06f);
        }
        return n;
    }

    /// <summary>Eine Bodenplatte des Mosaiks (Versteck ueber einem Bruch): 1,1 m im Quadrat, oben ein Stern aus roten und blauen Steinen.</summary>
    private static Netz Bodenplatte()
    {
        var n = new Netz();
        n.Mit("#cdbf9c").Kasten(1.08f, 0.16f, 1.08f, 0.96f);
        n.Mit("#7a4436").Ort(0, 0.085f, 0).Kasten(0.86f, 0.03f, 0.86f);
        n.Mit("#d8ccae").Ort(0, 0.095f, 0).Kasten(0.72f, 0.03f, 0.72f);
        n.Mit("#3f6076").Ort(0, 0.105f, 0, ry: 45).Kasten(0.46f, 0.03f, 0.46f);
        n.Mit("#7a4436").Ort(0, 0.115f, 0).Kasten(0.24f, 0.03f, 0.24f);
        return n;
    }

    /// <summary>Steingesicht mit offenem Maul nach -x (die Meereswelt dreht es), Mitte des Mauls im Ursprung, dahinter ein Mauerblock bis zum Grund.</summary>
    private static Netz Steingesicht()
    {
        var n = Verwittert(new Netz(), n =>
        {
            // Pfeiler, auf dem es sitzt
            n.Ort(1.05f, -4.6f, 0).Kasten(1.5f, 8f, 1.7f);
            n.Ort(1.05f, -0.75f, 0).Kasten(1.8f, 0.3f, 2f);
            n.Ort(1.05f, 1.65f, 0).Kasten(1.9f, 0.3f, 2.1f);
            n.Ort(1.2f, 0.45f, 0).Kasten(1.3f, 2.3f, 1.7f);
            // Kopf: Schaedel, Wangen, Stirnwulst, Nase, wulstige Lippen um das Maul
            n.Ort(0.45f, 0.35f, 0, gx: 0.75f, gy: 1.1f, gz: 0.9f).Kugel(1f, 2, 0.03f, 5);
            n.Ort(-0.08f, 0.78f, 0, gx: 0.3f, gy: 0.16f, gz: 0.78f).Kugel(1f, 1);
            n.Ort(-0.28f, 0.42f, 0, rz: 14, gx: 0.2f, gy: 0.34f, gz: 0.17f).Kugel(1f, 1);
            foreach (var s in new[] { -1f, 1f })
            {
                n.Ort(0.05f, 0.05f, s * 0.6f, gx: 0.3f, gy: 0.32f, gz: 0.26f).Kugel(1f, 1);
                // Bart und Haar in Straehnen
                for (var i = 0; i < 4; i++)
                {
                    n.Ort().Stange(new(0.05f + (i * 0.14f), -0.42f, s * (0.12f + (i * 0.2f))), new(0.1f + (i * 0.16f), -1f + (i * 0.06f), s * (0.1f + (i * 0.22f))), 0.15f, 0.06f, 5);
                }
            }
            n.Ort(-0.2f, -0.05f, 0).Reif(0.36f, 0.13f, 14, 5);
        }, 71, "#c9bb98", "#7d7258");
        n.Mit(HelmDunkel).Ort(-0.14f, -0.05f, 0, gx: 0.16f, gy: 0.34f, gz: 0.34f).Kugel(1f, 1);
        foreach (var s in new[] { -1f, 1f })
        {
            n.Mit(HelmDunkel).Ort(-0.14f, 0.55f, s * 0.36f, gx: 0.14f, gy: 0.13f, gz: 0.18f).Kugel(1f, 1);
        }
        return n;
    }

    /// <summary>Kleiner Steinwaechter hinter dem Kabel, Ursprung auf Kabelhoehe: hockt, greift mit beiden Haenden zu; auf der Brust sitzt das Siegel (eigenes Modell).</summary>
    private static Netz KleinerWaechter()
    {
        var n = Verwittert(new Netz(), n =>
        {
            n.Ort(0, -0.1f, -1.2f).Kasten(1.7f, 0.9f, 1.1f, 0.85f);
            n.Ort(0, 1.15f, -1.05f).Kasten(1.25f, 1.7f, 0.8f, 1.25f);
            foreach (var s in new[] { -1f, 1f })
            {
                n.Ort(s * 0.88f, 1.85f, -1f, gx: 0.42f, gy: 0.36f, gz: 0.42f).Kugel(1f, 1);
                n.Ort().Stange(new(s * 0.95f, 1.75f, -0.95f), new(s * 1.12f, 0.95f, -0.35f), 0.25f, 0.22f, 7);
                n.Stange(new(s * 1.12f, 0.95f, -0.35f), new(s * 0.98f, 0.3f, 0.12f), 0.22f, 0.2f, 7);
                // Hand liegt auf dem Kabel
                n.Ort(s * 0.98f, 0.28f, 0.2f).Kasten(0.52f, 0.3f, 0.6f, 0.85f);
                for (var i = 0; i < 3; i++)
                {
                    n.Ort().Stange(new((s * 0.98f) + ((i - 1) * 0.17f), 0.3f, 0.42f), new((s * 0.98f) + ((i - 1) * 0.17f), -0.12f, 0.5f), 0.08f, 0.07f, 5);
                }
                n.Ort(s * 0.55f, 0.35f, -0.75f, gx: 0.4f, gy: 0.42f, gz: 0.6f).Kugel(1f, 1);
            }
        }, 73);
        // Bronzehelm mit Kamm wie beim grossen Waechter
        Verwittert(n, m => m.Ort(0, 2.45f, -0.95f, gx: 0.52f, gy: 0.62f, gz: 0.55f).Kugel(1f, 2), 75, "#8a6e3e", "#54432a", Patina, 0.8f);
        n.Mit(HelmDunkel).Ort(0, 2.42f, -0.45f).Kasten(0.62f, 0.15f, 0.12f);
        n.Ort(0, 2.2f, -0.45f).Kasten(0.12f, 0.45f, 0.12f);
        for (var i = 0; i < 7; i++)
        {
            var w = Mathf.Lerp(-0.7f, 1.7f, i / 6f);
            n.Mit(i % 2 == 0 ? "#8c2f2a" : "#a43c30").Ort(0, 2.45f + (Mathf.Cos(w) * 0.78f), -0.95f - (Mathf.Sin(w) * 0.7f), rx: -Mathf.RadToDeg(w)).Kasten(0.12f, 0.36f, 0.26f);
        }
        return n;
    }

    // ---------- Tiere der Stadt (Kopf bei -x, Kamera bei +z) ----------

    private const string Ton1 = "#b8623a", Ton2 = "#2a2226";

    /// <summary>Liegendes Tongefaess, in dem der Krebs wohnt (Ursprung am Boden, Oeffnung nach -x).</summary>
    private static void Gefaess(Netz n, float dx = 0, float dy = 0, float kippen = 10)
    {
        n.Mit(Ton1).Ort(dx - 0.55f, dy + 0.42f, 0, rz: kippen).Gedreht(12, (-0.2f, 0.3f), (-0.12f, 0.24f), (0.02f, 0.22f), (0.2f, 0.36f), (0.55f, 0.46f), (0.95f, 0.4f), (1.3f, 0.16f), (1.38f, 0.05f));
        n.Mit(Ton2).Ort(dx - 0.55f, dy + 0.42f, 0, rz: kippen).Gedreht(12, (0.5f, 0.45f), (0.52f, 0.475f), (0.62f, 0.472f), (0.64f, 0.445f));
        n.Ort(dx - 0.55f, dy + 0.42f, 0, rz: kippen).Gedreht(12, (0.74f, 0.43f), (0.75f, 0.456f), (0.8f, 0.45f), (0.81f, 0.42f));
        // dunkles Inneres
        n.Mit("#1a1214").Ort(dx - 0.74f, dy + 0.39f, 0, gx: 0.05f, gy: 0.25f, gz: 0.25f).Kugel(1f, 1);
        n.Mit("#a05230").Ort(dx, dy).Stange(new(-0.5f, 0.68f, 0), new(-0.28f, 0.98f, 0), 0.05f, 0.05f, 5);
        n.Stange(new(-0.28f, 0.98f, 0), new(0.02f, 0.9f, 0), 0.05f, 0.05f, 5);
    }

    private static Netz Krebshaus()
    {
        var n = new Netz();
        Gefaess(n);
        // zwei Augen und eine Scherenspitze schauen heraus
        foreach (var s in new[] { -1f, 1f })
        {
            n.Mit("#d8482e").Ort().Stange(new(-0.78f, 0.44f, s * 0.09f), new(-0.92f, 0.6f, s * 0.11f), 0.03f, 0.025f, 5);
            n.Mit("#101010").Ort(-0.93f, 0.63f, s * 0.11f).Kugel(0.055f, 1);
        }
        n.Mit("#d8482e").Ort(-0.86f, 0.2f, 0.1f, gx: 0.16f, gy: 0.09f, gz: 0.09f).Kugel(1f, 1);
        return n;
    }

    /// <summary>Einsiedlerkrebs, der sein Tongefaess mitschleppt: roter Panzer, grosse Schere vorn (Gefahr), Stielaugen, laufende Beine.</summary>
    private static Netz Krebs()
    {
        const string Rotpanzer = "#d8482e", Hell = "#f0a070";
        var n = new Netz();
        Gefaess(n, 0.35f, 0.16f, 18);
        var ab = n.EckenZahl;
        n.Mit(Rotpanzer).Ort(-0.62f, 0.42f, 0, rz: -8, gx: 0.42f, gy: 0.26f, gz: 0.32f).Kugel(1f, 2);
        n.Glatt(ab, 80);
        // Beine in Knien, unten hell
        foreach (var s in new[] { -1f, 1f })
        {
            for (var i = 0; i < 3; i++)
            {
                var x = -0.85f + (i * 0.26f);
                var knie = new Vector3(x - 0.12f, 0.55f, s * (0.5f + (i * 0.06f)));
                n.Mit(Rotpanzer).Ort().Stange(new(x, 0.36f, s * 0.22f), knie, 0.07f, 0.055f, 6);
                n.Mit(Hell).Stange(knie, new(x - 0.2f, 0f, s * (0.66f + (i * 0.07f))), 0.05f, 0.015f, 6);
            }
            n.Mit(Rotpanzer).Ort().Stange(new(-0.92f, 0.56f, s * 0.1f), new(-1.06f, 0.82f, s * 0.13f), 0.03f, 0.026f, 5);
            n.Mit("#101010").Ort(-1.07f, 0.86f, s * 0.13f).Kugel(0.062f, 1);
            n.Mit("#f2ece0").Ort(-1.1f, 0.885f, (s * 0.13f) + 0.035f).Kugel(0.017f, 0);
            n.Mit(Rotpanzer).Ort().Stange(new(-0.98f, 0.5f, s * 0.05f), new(-1.65f, 0.95f, s * 0.25f), 0.014f, 0.006f, 4);
        }
        // Scheren: vorn die grosse, dahinter die kleine
        foreach (var (z, g) in new[] { (0.34f, 1f), (-0.34f, 0.68f) })
        {
            var hand = new Vector3(-1.12f, 0.42f + (0.08f * g), z * 1.15f);
            n.Mit(Rotpanzer).Ort().Stange(new(-0.78f, 0.38f, z * 0.6f), hand, 0.09f * g, 0.1f * g, 7);
            ab = n.EckenZahl;
            n.Ort(hand.X - (0.16f * g), hand.Y, hand.Z, rz: -14, gx: 0.28f * g, gy: 0.2f * g, gz: 0.13f * g).Kugel(1f, 2);
            n.Glatt(ab, 80);
            n.Mit(Hell).Ort().Stange(hand + new Vector3(-0.34f * g, 0.1f * g, 0), hand + new Vector3(-0.62f * g, 0.2f * g, 0), 0.09f * g, 0.02f, 6);
            n.Stange(hand + new Vector3(-0.34f * g, -0.04f * g, 0), hand + new Vector3(-0.6f * g, 0.02f * g, 0), 0.075f * g, 0.02f, 6);
        }
        return n;
    }

    /// <summary>Rotfeuerfisch: rotbraun-weisse Querstreifen, hohe Rueckenstacheln und faecherfoermige Brustflossen mit freien Strahlen; Halbmesser rund 0,95 m.</summary>
    private static Netz Rotfeuerfisch()
    {
        const float Band = 0.055f;
        const string Dunkelrot = "#8e2a1c", Creme = "#f4e4d0", Haut = "#c8543a";
        var n = new Netz();
        var ab = n.EckenZahl;
        n.Ort().LeibBei(16, 5, [.. Enumerable.Range(0, 23).Select(i => -0.655f + (i * Band))], (-0.66f, -0.02f, 0.05f, 0.05f, 0.05f), (-0.55f, 0f, 0.13f, 0.12f, 0.11f), (-0.3f, 0.02f, 0.25f, 0.22f, 0.18f), (0f, 0.02f, 0.27f, 0.25f, 0.18f), (0.32f, 0.02f, 0.17f, 0.16f, 0.11f), (0.52f, 0.02f, 0.09f, 0.09f, 0.05f), (0.58f, 0.02f, 0.08f, 0.08f, 0.03f));
        n.Glatt(ab, 75);
        n.Faerben(ab, (e, m) =>
        {
            return ((int)Mathf.Floor((m.X + 0.655f) / Band) & 3) switch { 0 or 1 => Ton(Dunkelrot), 2 => Ton(Creme), _ => Ton(Haut) };
        });
        // Rueckenstacheln: je ein gestreifter Strahl mit schmaler Haut daran
        for (var i = 0; i < 9; i++)
        {
            var x = -0.34f + (i * 0.088f);
            var fuss = new Vector3(x, 0.26f - (0.1f * Mathf.Abs(i - 3) / 5f), 0);
            var lang = 0.62f - (0.05f * Mathf.Abs(i - 3));
            var spitze = fuss + (new Vector3(-0.12f + (i * 0.055f), 1f, 0).Normalized() * lang);
            Strahl(fuss, spitze, 0.022f);
            n.Mit(i % 2 == 0 ? Haut : Dunkelrot).Ort().Flosse(fuss, fuss.Lerp(spitze, 0.62f), fuss + new Vector3(0.09f, 0.02f, 0));
        }
        // Brustflossen als Faecher, beide Seiten; die vordere zeigt zur Kamera
        foreach (var s in new[] { -1f, 1f })
        {
            for (var i = 0; i < 8; i++)
            {
                var w = Mathf.DegToRad(150f + (i * 24f));
                var fuss = new Vector3(-0.18f, -0.04f, s * 0.17f);
                var spitze = fuss + (new Vector3(Mathf.Cos(w) * -0.8f, Mathf.Sin(w) * 0.8f, s * 0.42f) * (0.92f - (0.04f * Mathf.Abs(i - 3))));
                Strahl(fuss, spitze, 0.02f);
                var w2 = w + Mathf.DegToRad(24f);
                var nachbar = fuss + (new Vector3(Mathf.Cos(w2) * -0.8f, Mathf.Sin(w2) * 0.8f, s * 0.42f) * 0.55f);
                n.Mit(i % 2 == 0 ? "#b5432e" : "#e8b8a0").Ort().Flosse(fuss, fuss.Lerp(spitze, 0.6f), nachbar);
            }
        }
        // Schwanz und Afterflosse
        n.Mit("#e8b8a0").Ort().Flosse(new(0.54f, 0.02f, 0), new(0.62f, 0.14f, 0), new(0.92f, 0.3f, 0), new(1.0f, 0.02f, 0), new(0.92f, -0.26f, 0), new(0.62f, -0.1f, 0));
        n.Mit(Haut).Flosse(new(0.2f, -0.16f, 0), new(0.34f, -0.46f, 0), new(0.52f, -0.42f, 0), new(0.46f, -0.06f, 0));
        // Fuehler ueber dem Auge, Maul, Auge
        n.Mit(Dunkelrot).Stange(new(-0.5f, 0.12f, 0.08f), new(-0.6f, 0.34f, 0.12f), 0.018f, 0.01f, 4);
        n.Mit("#2a1210").Ort(-0.63f, -0.05f, 0, gx: 0.06f, gy: 0.02f, gz: 0.06f).Kugel(1f, 1);
        Augen(n, -0.48f, 0.07f, 0.115f, 0.045f, "#ff7a2a", 0.6f);
        return n;

        void Strahl(Vector3 a, Vector3 b, float dick)
        {
            const int Baender = 4;
            for (var k = 0; k < Baender; k++)
            {
                n.Mit(k % 2 == 0 ? Dunkelrot : Creme).Ort().Stange(a.Lerp(b, k / (float)Baender), a.Lerp(b, (k + 1f) / Baender), dick * (1f - (k * 0.18f)), dick * (0.82f - (k * 0.18f)), 4);
            }
        }
    }

    /// <summary>Rochen: rautenfoermige Scheibe mit hochgezogenen Fluegelspitzen, blaue Tupfen auf dunklem Ruecken, heller Bauch, Peitschenschwanz. Fluegel in z, 2,6 m breit.</summary>
    private static Netz Rochen()
    {
        var n = new Netz();
        var ab = n.EckenZahl;
        const int Laengs = 14, Quer = 16;
        Vector3 P(int i, int k, float oben)
        {
            // k quer von Spitze zu Spitze, i laengs von der Nase zum Hinterrand
            var q = ((k / (float)Quer) * 2f) - 1f;
            var t = i / (float)Laengs;
            var a = Mathf.Abs(q);
            var vorn = -1.05f + (1.0f * Mathf.Pow(a, 1.15f));
            var hinten = 0.75f - (0.62f * Mathf.Pow(a, 1.4f));
            var x = Mathf.Lerp(vorn, hinten, t);
            var dick = 0.27f * Mathf.Pow(1f - (a * a), 1.3f) * Mathf.Sin(Mathf.Pi * Mathf.Clamp((t * 0.92f) + 0.04f, 0f, 1f));
            return new Vector3(x, (oben * dick * (oben > 0 ? 1f : 0.45f)) + (0.3f * a * a), q * 1.3f);
        }
        n.Ort();
        foreach (var oben in new[] { 1f, -1f })
        {
            for (var i = 0; i < Laengs; i++)
            {
                for (var k = 0; k < Quer; k++)
                {
                    var (a, b, c, d) = (P(i, k, oben), P(i, k + 1, oben), P(i + 1, k + 1, oben), P(i + 1, k, oben));
                    n.Viereck(a, b, c, d, ((a + b + c + d) / 4f) - new Vector3(0, oben, 0));
                }
            }
        }
        n.Glatt(ab, 60);
        n.Faerben(ab, (e, m) =>
        {
            var a = Mathf.Abs(m.Z) / 1.3f;
            var mitte = (0.3f * a * a) + 0.005f;
            if (m.Y < mitte)
            {
                return Ton("#e9e6da");
            }
            return Ton("#3b4a63").Lerp(Ton("#566a86"), Mathf.SmoothStep(0.3f, 1f, a));
        });
        // blaue Tupfen
        var z = new Random(5);
        for (var i = 0; i < 26; i++)
        {
            var (q, t) = ((z.NextSingle() * 1.7f) - 0.85f, 0.18f + (z.NextSingle() * 0.66f));
            var a = Mathf.Abs(q);
            var x = Mathf.Lerp(-1.05f + (1.0f * Mathf.Pow(a, 1.15f)), 0.75f - (0.62f * Mathf.Pow(a, 1.4f)), t);
            var dick = 0.27f * Mathf.Pow(1f - (a * a), 1.3f) * Mathf.Sin(Mathf.Pi * ((t * 0.92f) + 0.04f));
            var r = 0.04f + (z.NextSingle() * 0.035f);
            n.Mit("#4fa8e8", 0.15f).Ort(x, dick + (0.3f * a * a), q * 1.3f, rx: -Mathf.Sign(q) * a * 24f, gx: r, gy: 0.015f, gz: r).Kugel(1f, 1);
        }
        // Augenhoecker, Schwanz mit Stachel
        foreach (var s in new[] { -1f, 1f })
        {
            n.Mit("#4a5c78").Ort(-0.62f, 0.24f, s * 0.2f, gx: 0.12f, gy: 0.09f, gz: 0.08f).Kugel(1f, 1);
            n.Mit("#ffb040", 0.7f).Ort(-0.68f, 0.28f, s * 0.24f).Kugel(0.045f, 1);
            n.Mit("#101010").Ort(-0.7f, 0.285f, s * 0.265f).Kugel(0.026f, 0);
        }
        n.Mit("#2e3a50").Ort().Stange(new(0.65f, 0.04f, 0), new(1.35f, 0.1f, 0.04f), 0.07f, 0.04f, 6);
        n.Stange(new(1.35f, 0.1f, 0.04f), new(2.15f, 0.02f, -0.05f), 0.04f, 0.012f, 6);
        n.Mit("#f4e4d0").Stange(new(1.2f, 0.12f, 0.03f), new(1.5f, 0.26f, 0.03f), 0.025f, 0.006f, 4);
        return n;
    }

    // ---------- der Waechter ----------

    private static Vector3[] Oval(float y, float x, float z, float vor, int seiten, float versatz = 0)
    {
        var ring = new Vector3[seiten];
        for (var i = 0; i < seiten; i++)
        {
            var w = Mathf.Tau * (i + versatz) / seiten;
            // etwas kastig, damit er gehauen wirkt
            var (c, s) = (Mathf.Cos(w), Mathf.Sin(w));
            var k = 1f / Mathf.Pow(Mathf.Pow(Mathf.Abs(c), 2.8f) + Mathf.Pow(Mathf.Abs(s), 2.8f), 1f / 2.8f);
            ring[i] = new Vector3(c * k * x, y, (s * k * z) + vor);
        }
        return ring;
    }

    private static void Stapel(Netz n, int seiten, params (float Y, float X, float Z, float Vor)[] r)
    {
        var ringe = r.Select((q, i) => Oval(q.Y, q.X, q.Z, q.Vor, seiten, i % 2 * 0.5f)).ToList();
        n.Haut(ringe);
        foreach (var (ring, y) in new[] { (ringe[0], -1f), (ringe[^1], 1f) })
        {
            for (var i = 0; i < seiten; i++)
            {
                n.Dreieck(Netz.Mitte(ring), ring[i], ring[(i + 1) % seiten], Netz.Mitte(ring) - new Vector3(0, y, 0));
            }
        }
    }

    /// <summary>Rumpf ab der Huefte (Ursprung am Grund) mit Helm; Gesicht nach +z. Schultern bei x = +-2,55, y = 5,2.</summary>
    private static Netz WaechterKoerper()
    {
        var n = new Netz();
        // Huefte aus Bruchstein im Sand
        Verwittert(n, m =>
        {
            Stapel(m.Ort(), 16, (-0.6f, 2.5f, 1.7f, 0), (0.5f, 2.2f, 1.5f, 0), (1.4f, 1.75f, 1.2f, 0));
            foreach (var (x, y, z, g) in new[] { (-2.6f, 0.1f, 0.9f, 0.9f), (2.5f, 0f, 1.1f, 1.05f), (-1.1f, -0.1f, 1.9f, 0.75f), (1.2f, 0f, 1.8f, 0.6f) })
            {
                m.Ort(x, y, z, gx: g).Kugel(1f, 1, 0.22f, (int)(g * 20));
            }
            // Hals
            m.Ort(0, 5.6f, 0).Saeule(12, 0.95f, 0.75f, 0.9f);
        }, 51);
        // Lederstreifen am Panzer
        for (var i = -4; i <= 4; i++)
        {
            n.Mit(i % 2 == 0 ? "#6a5232" : "#7a6240").Ort(i * 0.42f, 1.25f, 1.32f - (Mathf.Abs(i) * 0.07f), rx: -8).Kasten(0.36f, 1.2f, 0.14f, 1.05f);
            n.Mit(Gold).Ort(i * 0.42f, 0.78f, 1.45f - (Mathf.Abs(i) * 0.07f)).Kugel(0.11f, 1);
        }
        // Brustpanzer: alte Bronze mit Patina
        Verwittert(n, m =>
        {
            Stapel(m.Ort(), 20, (1.55f, 1.8f, 1.25f, 0), (2.3f, 1.62f, 1.15f, 0.03f), (3.1f, 1.95f, 1.3f, 0.06f), (3.9f, 2.35f, 1.5f, 0.1f), (4.7f, 2.5f, 1.5f, 0.05f), (5.3f, 2.2f, 1.25f, 0), (5.75f, 1.3f, 0.95f, 0));
            foreach (var s in new[] { -1f, 1f })
            {
                m.Ort(s * 0.98f, 4.62f, 1.36f, rx: -8, ry: s * 14).Kasten(1.75f, 1.05f, 0.3f, 0.9f);
                m.Ort(s * 0.62f, 2.45f, 1.16f, rx: 6, ry: s * 10).Kasten(0.95f, 0.5f, 0.16f, 0.9f);
            }
        }, 53, Bronze, "#4a3c26", Patina, 0.95f);
        n.Mit(Gold).Ort(0, 1.62f, 0);
        Stapel(n, 20, (0f, 1.9f, 1.36f, 0), (0.22f, 1.9f, 1.36f, 0));
        // Fassung des Schlusssteins in der Brust, dunkel ausgehoehlt
        n.Mit(Gold).Ort(0, 3.35f, 1.68f, ry: 90).Reif(0.72f, 0.15f, 20, 6);
        n.Mit(HelmDunkel).Ort(0, 3.35f, 1.2f, rx: 90).Saeule(18, 0.72f, 0.68f, 0.44f);
        // Schulterstuecke mit goldenem Rand
        foreach (var s in new[] { -1f, 1f })
        {
            Verwittert(n, m =>
            {
                for (var k = 0; k < 3; k++)
                {
                    m.Ort(s * (2.45f + (k * 0.22f)), 5.35f - (k * 0.45f), 0, rz: -s * (12 + (k * 10)), gx: 1.25f - (k * 0.08f), gy: 0.55f, gz: 1.3f - (k * 0.06f)).Kugel(1f, 2);
                }
            }, 55, Bronze, "#4a3c26", Patina, 0.95f);
        }
        Helm(n.Ort());
        // Bewuchs: Korallen und Algen auf Schulter und Helm
        foreach (var (x, y, z, g, f) in new[] { (2.6f, 5.85f, 0.5f, 0.5f, "#d8663c"), (3.0f, 5.6f, 0.1f, 0.35f, "#c84a78"), (-2.75f, 5.8f, 0.4f, 0.4f, "#c84a78"), (-2.2f, 5.9f, -0.3f, 0.3f, "#e0a040") })
        {
            for (var i = 0; i < 7; i++)
            {
                var w = i * 0.9f;
                n.Mit(f).Ort().Stange(new(x, y - 0.1f, z), new(x + (Mathf.Cos(w) * g * 0.9f), y + (g * (1f + (0.5f * Mathf.Sin(i * 2f)))), z + (Mathf.Sin(w) * g * 0.6f)), 0.09f, 0.05f, 4);
            }
        }
        return n;
    }

    /// <summary>Korinthischer Helm mit Kamm; dahinter kein Gesicht, nur Dunkel und zwei gluehende Augen (die setzt die Meereswelt).</summary>
    private static void Helm(Netz n)
    {
        const float U = 6.3f;
        // das Dunkel im Helm
        n.Mit(HelmDunkel).Ort(0, U + 0.85f, 0.12f, gx: 0.98f, gy: 1.15f, gz: 1.02f).Kugel(1f, 2);
        Verwittert(n, m =>
        {
            // Glocke mit Ausschnitt fuer Augen und Mund
            m.Ort(0, U + 0.95f, 0, gx: 1.2f, gy: 1.5f, gz: 1.3f).Kugel(1f, 3, 0, 1, p =>
            {
                var x = Mathf.Abs(p.X);
                var auge = p.Z > 0 && x is > 0.13f and < 0.72f && p.Y is > -0.02f and < 0.27f;
                var mund = p.Z > 0 && x < 0.17f && p.Y < -0.18f;
                return !auge && !mund && p.Y > -0.85f;
            });
            // Wangenklappen und Nasenschutz stehen vor
            foreach (var s in new[] { -1f, 1f })
            {
                m.Ort(s * 0.62f, U + 0.28f, 0.98f, rx: -6, ry: s * 26, rz: s * 6).Kasten(0.74f, 1.35f, 0.16f, 1.12f);
            }
            m.Ort(0, U + 0.98f, 1.33f, rx: 4).Kasten(0.3f, 1.0f, 0.16f, 0.7f);
        }, 57, "#8a6e3e", "#54432a", Patina, 0.8f);
        // Brauenwulst
        n.Mit(Gold);
        foreach (var s in new[] { -1f, 1f })
        {
            n.Ort().Stange(new(s * 0.06f, U + 1.42f, 1.33f), new(s * 0.62f, U + 1.5f, 1.12f), 0.09f, 0.08f, 6);
            n.Stange(new(s * 0.62f, U + 1.5f, 1.12f), new(s * 1.02f, U + 1.28f, 0.68f), 0.08f, 0.05f, 6);
        }
        // Kamm: Buegel und rote Borsten aus Algen, von der Stirn bis in den Nacken
        const int Teile = 16;
        for (var i = 0; i < Teile; i++)
        {
            var w = Mathf.Lerp(-0.85f, 2.0f, i / (Teile - 1f));
            var fuss = new Vector3(0, U + 0.95f + (Mathf.Cos(w) * 1.48f), -Mathf.Sin(w) * 1.3f);
            var raus = new Vector3(0, Mathf.Cos(w), -Mathf.Sin(w));
            n.Mit(Gold).Ort(fuss.X, fuss.Y, fuss.Z, rx: -Mathf.RadToDeg(w)).Kasten(0.3f, 0.22f, 0.32f);
            n.Mit(i % 2 == 0 ? "#8c2f2a" : "#a43c30").Ort(0, fuss.Y + (raus.Y * 0.5f), fuss.Z + (raus.Z * 0.5f), rx: -Mathf.RadToDeg(w)).Kasten(0.2f, 0.95f + (0.12f * Mathf.Sin(i * 2.3f)), 0.33f, 1.15f);
        }
    }

    /// <summary>Armstueck aus Stein entlang +x, 1 m lang (die Meereswelt streckt es), dick 1.</summary>
    private static Netz WaechterGlied() => Verwittert(new Netz(), n =>
    {
        n.Ort().Gedreht(12, (0f, 0.42f), (0.12f, 0.56f), (0.4f, 0.6f), (0.75f, 0.5f), (0.92f, 0.46f), (1f, 0.4f));
        n.Ort(0.02f).Kugel(0.56f, 1, 0.05f, 2);
    }, 61);

    private static Netz WaechterFaust() => Verwittert(new Netz(), n =>
    {
        // Faust, Knoechel nach +x
        n.Ort(0.55f, 0, 0).Kasten(1.25f, 1.2f, 1.25f, 0.92f);
        for (var i = 0; i < 4; i++)
        {
            var z = (i - 1.5f) * 0.32f;
            n.Ort(1.15f, 0.22f, z, gx: 0.32f, gy: 0.42f, gz: 0.18f).Kugel(1f, 1);
            n.Ort(1.05f, -0.38f, z, gx: 0.36f, gy: 0.26f, gz: 0.17f).Kugel(1f, 1);
        }
        n.Ort(0.7f, -0.2f, 0.72f, rz: -20, gx: 0.5f, gy: 0.22f, gz: 0.2f).Kugel(1f, 1);
        n.Mit(Gold).Ort(-0.05f).Reif(0.62f, 0.12f, 14, 5);
    }, 63);

    private static Netz WaechterHand() => Verwittert(new Netz(), n =>
    {
        // offene Hand, Flaeche nach oben, Finger nach -x
        n.Ort(0, 0, 0).Kasten(1.5f, 0.42f, 1.5f, 0.94f);
        for (var i = 0; i < 4; i++)
        {
            var z = (i - 1.5f) * 0.38f;
            n.Ort().Stange(new(-0.7f, 0.02f, z), new(-1.35f, 0.1f, z * 1.1f), 0.19f, 0.17f, 7);
            n.Stange(new(-1.35f, 0.1f, z * 1.1f), new(-1.72f, 0.48f, z * 1.12f), 0.17f, 0.13f, 7);
        }
        n.Ort().Stange(new(0.1f, 0, 0.7f), new(-0.3f, 0.2f, 1.15f), 0.21f, 0.18f, 7);
        n.Stange(new(-0.3f, 0.2f, 1.15f), new(-0.55f, 0.6f, 1.12f), 0.18f, 0.13f, 7);
    }, 67);

    /// <summary>Goldenes Siegel um den Arm: Schallziel, darum gelb leuchtend.</summary>
    private static Netz Siegel()
    {
        var n = new Netz();
        n.Mit("#ffcf33", 0.55f).Ort().Reif(0.62f, 0.13f, 18, 6);
        n.Mit("#ffdf6a", 0.85f).Ort(0, 0, 0.6f, rx: 90).Saeule(14, 0.42f, 0.38f, 0.2f);
        n.Mit("#a8781c", 0.2f).Ort(0, 0, 0.8f, ry: 90).Reif(0.24f, 0.05f, 12, 4);
        return n;
    }

    /// <summary>Schlussstein mit gelbem Griffring (greifen).</summary>
    private static Netz Kern()
    {
        var n = new Netz();
        n.Mit("#3c4a52").Ort(0, 0, 0, gx: 0.55f, gy: 0.55f, gz: 0.4f).Kugel(1f, 1);
        n.Mit("#8fd0e0", 0.4f).Ort(0, 0, 0.08f, gx: 0.38f, gy: 0.38f, gz: 0.38f).Kugel(1f, 1);
        n.Mit("#ffd23a", 0.85f).Ort(0, -0.28f, 0.5f, ry: 90).Reif(0.36f, 0.085f, 16, 6);
        return n;
    }
}
