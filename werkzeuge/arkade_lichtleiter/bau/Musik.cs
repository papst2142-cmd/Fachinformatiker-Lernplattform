using Godot;

namespace Lichtleiter.Bau;

/// <summary>
/// Die Musik, selbst gerechnet: sieben Spuren von 32 Sekunden (acht Akkorde zu 4 s), die genau aufeinander passen und nahtlos schleifen. Das Spiel
/// startet alle zugleich und blendet mit jedem geflickten Bruch eine weitere ein (Konzept Abschnitt 3, „Ton“).
/// </summary>
public static class Musik
{
    private const int Rate = 22050;
    private const float Dauer = 32, Akkord = 4;

    /// <summary>Grundton und Dreiklang je Akkord als Halbtoene ueber dem tiefen A: Am F C G, Dm Am F E.</summary>
    private static readonly int[][] Folge = [[0, 3, 7], [-4, 0, 3], [3, 7, 10], [-2, 2, 5], [5, 8, 12], [0, 3, 7], [-4, 0, 3], [-5, -1, 2]];

    public static IEnumerable<(string Name, AudioStreamWav Ton)> Alle()
    {
        var z = new Random(23);
        yield return ("musik_1_flaeche", Spur(s =>
        {
            for (var a = 0; a < 8; a++)
            {
                foreach (var h in Folge[a].Append(Folge[a][0] + 12))
                {
                    foreach (var stimmung in new[] { -0.4f, 0.4f })
                    {
                        s.Dazu(a * Akkord, 5.2f, t => 0.05f * Mathf.Min(1f, Mathf.Min(t / 1.1f, (5.2f - t) / 1.4f)) * (Sinus(Hz(h + 12) + stimmung, t) + (0.22f * Sinus((Hz(h + 24)) + stimmung, t))));
                    }
                }
            }
        }));
        yield return ("musik_2_bass", Spur(s =>
        {
            for (var a = 0; a < 8; a++)
            {
                foreach (var (ab, h) in new[] { (0f, 0), (1.5f, 0), (2f, 7), (3f, 0) })
                {
                    s.Dazu((a * Akkord) + ab, 1.6f, t => 0.24f * Aus(t, 2.6f) * (Sinus(Hz(Folge[a][0] + h), t) + (0.3f * Sinus(Hz(Folge[a][0] + h + 12), t) * Aus(t, 5))));
                }
            }
        }));
        yield return ("musik_3_puls", Spur(s =>
        {
            int[] muster = [0, 1, 2, 1, 0, 2, 1, 2];
            for (var i = 0; i < 64; i++)
            {
                var (a, k) = (i / 8, i % 8);
                var h = Folge[a][muster[k]] + 24;
                Hall(s, i * 0.5f, 0.9f, 0.09f, t => Aus(t, 7) * (Sinus(Hz(h), t) + (0.25f * Sinus(Hz(h + 12), t))));
            }
        }));
        yield return ("musik_4_schlag", Spur(s =>
        {
            for (var i = 0; i < 64; i++)
            {
                if (i % 4 == 0 || i % 16 == 11)
                {
                    s.Dazu(i * 0.5f, 0.5f, t => 0.34f * Aus(t, 9) * Mathf.Sin(Mathf.Tau * ((52 * t) + (4f * (1 - Mathf.Exp(-t * 28))))));
                }
                if (i % 4 == 2)
                {
                    s.Dazu(i * 0.5f, 0.3f, t => 0.05f * Aus(t, 22) * ((z.NextSingle() * 2) - 1));
                }
                s.Dazu((i * 0.5f) + 0.25f, 0.12f, t => 0.022f * Aus(t, 55) * ((z.NextSingle() * 2) - 1));
            }
        }));
        yield return ("musik_5_melodie", Spur(s =>
        {
            // Schlag (in halben Sekunden) und Ton; Lücken lassen Platz
            foreach (var (schlag, h) in new[] { (0, 12), (3, 15), (4, 19), (8, 20), (11, 19), (12, 15), (16, 19), (19, 22), (20, 27), (24, 26), (27, 22), (28, 17), (32, 17), (35, 20), (36, 24), (40, 24), (43, 19), (44, 15), (48, 20), (51, 24), (52, 27), (56, 26), (59, 23), (60, 19) })
            {
                Hall(s, schlag * 0.5f, 1.8f, 0.11f, t => Aus(t, 2.6f) * (Sinus(Hz(h + 12), t) + (0.35f * Sinus(Hz(h + 24), t) * Aus(t, 4)) + (0.12f * Sinus(Hz(h + 31), t) * Aus(t, 9))));
            }
        }));
        yield return ("musik_6_glanz", Spur(s =>
        {
            for (var i = 0; i < 128; i++)
            {
                var a = i / 16;
                var h = Folge[a][((i % 16) * 2) % 3] + 36 + (i % 4 == 3 ? 12 : 0);
                Hall(s, i * 0.25f, 0.5f, 0.028f * (0.6f + (0.4f * Mathf.Sin(i * Mathf.Tau / 64))), t => Aus(t, 11) * Sinus(Hz(h), t));
            }
        }));
        // nur bei den grossen Gegnern: dumpfes Pochen, dazu ein reibender Halbton
        yield return ("musik_7_gefahr", Spur(s =>
        {
            for (var i = 0; i < 64; i++)
            {
                s.Dazu(i * 0.5f, 0.45f, t => (i % 2 == 0 ? 0.3f : 0.17f) * Aus(t, 11) * (Sinus(58 - (18 * t), t) + (0.4f * Sinus(116, t))));
            }
            for (var i = 0; i < 16; i++)
            {
                s.Dazu(i * 2, 1.9f, t => 0.05f * Mathf.Min(1f, Mathf.Min(t * 2, (1.9f - t) * 2)) * (Sinus(Hz(i % 4 == 3 ? 13 : 12), t) + (0.6f * Sinus(Hz(i % 4 == 3 ? 1 : 0), t))));
            }
        }));
    }

    private sealed class Band
    {
        public float[] Werte { get; } = new float[(int)(Dauer * Rate)];

        /// <summary>Was ueber das Ende hinausklingt, klingt am Anfang weiter: so ist die Schleife nahtlos.</summary>
        public void Dazu(float ab, float lang, Func<float, float> wert)
        {
            var von = (int)(ab * Rate);
            for (var i = 0; i < (int)(lang * Rate); i++)
            {
                Werte[(von + i) % Werte.Length] += wert(i / (float)Rate) * Mathf.Min(1f, ((lang * Rate) - i) / 300f);
            }
        }
    }

    private static void Hall(Band s, float ab, float lang, float laut, Func<float, float> wert)
    {
        foreach (var (spaeter, leiser) in new[] { (0f, 1f), (0.375f, 0.4f), (0.75f, 0.17f) })
        {
            s.Dazu(ab + spaeter, lang, t => laut * leiser * wert(t));
        }
    }

    private static float Hz(int halbtoene) => 55f * Mathf.Pow(2f, halbtoene / 12f);
    private static float Sinus(float hz, float t) => Mathf.Sin(Mathf.Tau * hz * t);
    private static float Aus(float t, float schnell) => t < 0 ? 0 : Mathf.Min(1, t * 120) * Mathf.Exp(-t * schnell);

    /// <summary>Als WAV gerechnet und von Godot in sein sparsames QOA-Format gewandelt (ein Viertel der Groesse).</summary>
    private static AudioStreamWav Spur(Action<Band> spielen)
    {
        var s = new Band();
        spielen(s);
        using var m = new MemoryStream();
        using var w = new BinaryWriter(m);
        w.Write("RIFF"u8);
        w.Write(36 + (s.Werte.Length * 2));
        w.Write("WAVEfmt "u8);
        w.Write(16);
        w.Write((short)1);
        w.Write((short)1);
        w.Write(Rate);
        w.Write(Rate * 2);
        w.Write((short)2);
        w.Write((short)16);
        w.Write("data"u8);
        w.Write(s.Werte.Length * 2);
        foreach (var x in s.Werte)
        {
            w.Write((short)(Mathf.Clamp(x, -1f, 1f) * 32767));
        }
        var ton = AudioStreamWav.LoadFromBuffer(m.ToArray(), new Godot.Collections.Dictionary { ["compress/mode"] = 2 });
        (ton.LoopMode, ton.LoopBegin, ton.LoopEnd) = (AudioStreamWav.LoopModeEnum.Forward, 0, s.Werte.Length);
        return ton;
    }
}
