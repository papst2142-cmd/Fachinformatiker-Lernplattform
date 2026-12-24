using Godot;

namespace Lichtleiter.Bau;

/// <summary>Alle Toene, selbst gerechnet (keine fremden Dateien): 22 050 Werte je Sekunde, 16 Bit, ein Kanal.</summary>
public static class Toene
{
    private const int Rate = 22050;

    public static IEnumerable<(string Name, AudioStreamWav Ton)> Alle()
    {
        var z = new Random(11);
        var tief = 0f;
        yield return ("ring", Ton(0.7f, t => 0.32f * (Sinus(980 - (120 * t), t) * Aus(t, 9) + (0.35f * Sinus(980, t - 0.22f) * Aus(t - 0.22f, 10)))));
        yield return ("flicken", Ton(0.6f, t => (0.10f * Sinus(220, t)) + (0.06f * Sinus(330, t)) + (0.05f * Rauschen() * (0.5f + (0.5f * Sinus(20, t)))), schleife: true));
        yield return ("geflickt", Ton(0.8f, t => 0.24f * ((Sinus(523.25f, t) * Aus(t, 6)) + (Sinus(783.99f, t - 0.09f) * Aus(t - 0.09f, 5)))));
        yield return ("durch", Ton(0.5f, t => 0.14f * Sinus(1046.5f + (400 * t), t) * Aus(t, 7)));
        yield return ("balken", Ton(0.9f, t => 0.34f * ((Eckig(110 - (40 * t), t) * 0.5f) + (Sinus(82, t) * 0.6f)) * Aus(t, 4)));
        yield return ("lahm", Ton(0.7f, t => 0.26f * Eckig(70 + (60 * Sinus(23, t)), t) * (0.4f + (0.6f * Rauschen())) * Aus(t, 4)));
        yield return ("krabbe", Ton(0.22f, t => 0.32f * ((Sinus(310, t) * Aus(t, 26)) + (Rauschen() * 0.5f * Aus(t, 60)))));
        yield return ("klappern", Ton(0.36f, t => 0.24f * Rauschen() * (Aus(t % 0.12f, 70) + (0.3f * Sinus(1500, t) * Aus(t % 0.12f, 50)))));
        yield return ("greifen", Ton(0.25f, t => 0.24f * Sinus(260 + (500 * t), t) * Aus(t, 12)));
        yield return ("knall", Ton(1.1f, t => Mathf.Clamp(1.9f * (tief += (Rauschen() - tief) * 0.09f) * Aus(t, 4), -0.8f, 0.8f) + (0.25f * Sinus(55, t) * Aus(t, 5))));
        yield return ("kiste", Ton(0.7f, t => 0.2f * (Note(659.3f, t, 0) + Note(830.6f, t, 0.08f) + Note(987.8f, t, 0.16f) + Note(1318.5f, t, 0.24f))));
        yield return ("hinweis", Ton(0.3f, t => 0.14f * Sinus(740, t) * Aus(t, 14)));
        yield return ("geschafft", Ton(2.2f, t => 0.19f * (Note(523.3f, t, 0, 2.2f) + Note(659.3f, t, 0.18f, 2.2f) + Note(784f, t, 0.36f, 2f) + Note(1046.5f, t, 0.6f, 1.6f))));
        yield return ("verloren", Ton(1.6f, t => 0.24f * (Note(392f, t, 0, 3) + Note(311.1f, t, 0.3f, 3) + Note(233.1f, t, 0.6f, 2.5f))));
        // Schleppanker: Schiffshorn, rasselnde Kette, Aufschlag, Abprallen am Eisen, gesprengtes Glied
        yield return ("schiff", Ton(1.8f, t => 0.16f * Mathf.Min(1f, Mathf.Min(t * 8, (1.7f - t) * 5)) * (Sinus(92.5f, t) + (0.6f * Sinus(138.6f, t)) + (0.35f * Sinus(185f, t)) + (0.15f * Sinus(277.2f, t)))));
        yield return ("kette", Ton(1.1f, t => 0.2f * ((0.7f * Rauschen()) + Sinus(1870, t) + (0.6f * Sinus(2640, t))) * Aus(t % 0.11f, 45)));
        yield return ("anker", Ton(1.0f, t => 0.42f * ((Sinus(62 - (14 * t), t) * Aus(t, 5)) + (0.3f * Rauschen() * Aus(t, 16)) + (0.25f * Sinus(233, t) * Aus(t, 7)))));
        yield return ("abprall", Ton(0.5f, t => 0.17f * ((Sinus(415, t) * Aus(t, 9)) + (0.6f * Sinus(1108, t) * Aus(t, 14)))));
        yield return ("glied", Ton(0.7f, t => 0.24f * ((Sinus(1396.9f, t) * Aus(t, 7)) + (0.6f * Sinus(2217.5f, t) * Aus(t, 10)) + (0.7f * Rauschen() * Aus(t, 40)))));
        // Abschnitte 8 bis 10: Dampf, Warnung und Vorbeisausen des Bohrers, Stroemung, Greifarm, verheddern, Kabel ziehen
        var weich = 0f;
        yield return ("dampf", Ton(1.5f, t => 0.3f * (weich += (Rauschen() - weich) * 0.45f) * Mathf.Min(1f, Mathf.Min(t * 14, (1.5f - t) * 2.5f))));
        yield return ("bohrer_warnt", Ton(1.3f, t => 0.15f * Sinus(620, t) * (t % 0.26f < 0.13f ? 1f : 0f) * Mathf.Min(1f, (0.13f - (t % 0.26f)) * 90)));
        yield return ("bohrer", Ton(1.2f, t => 0.24f * ((0.6f * Eckig(150 - (50 * t), t)) + (0.5f * Rauschen())) * Mathf.Min(1f, t * 5) * Aus(Mathf.Max(0, t - 0.45f), 5)));
        yield return ("stroemung", Ton(1.8f, t => 0.42f * (weich += (Rauschen() - weich) * (0.05f + (0.05f * Mathf.Sin(t * 3)))) * Mathf.Min(1f, Mathf.Min(t * 3, (1.8f - t) * 2))));
        yield return ("greifer", Ton(0.5f, t => 0.2f * Eckig(130 + (420 * t), t) * Aus(t, 7)));
        yield return ("verheddert", Ton(0.6f, t => 0.26f * ((Sinus(520 - (380 * t), t) * Aus(t, 6)) + (0.5f * Rauschen() * Aus(t % 0.15f, 60)))));
        yield return ("ende_frei", Ton(0.9f, t => 0.2f * (Note(587.3f, t, 0) + Note(880f, t, 0.12f) + Note(1174.7f, t, 0.24f))));
        yield return ("kabel", Ton(1.0f, t => 0.28f * ((Sinus(180 + (520 * t), t) * Aus(t, 4)) + (0.5f * Sinus(1318.5f, t - 0.3f) * Aus(t - 0.3f, 5)))));
        // 4 s, alle Anteile gehen ganzzahlig auf: ohne Knacken in der Schleife
        yield return ("brummen", Ton(4f, t => (0.15f * Sinus(55, t)) + (0.07f * Sinus(82.5f, t) * (0.6f + (0.4f * Sinus(0.5f, t)))) + (0.035f * Sinus(110, t) * (0.5f + (0.5f * Sinus(0.25f, t)))), schleife: true));

        float Rauschen() => (z.NextSingle() * 2) - 1;
    }

    private static float Sinus(float hz, float t) => Mathf.Sin(Mathf.Tau * hz * t);
    private static float Eckig(float hz, float t) => Sinus(hz, t) >= 0 ? 1 : -1;
    private static float Aus(float t, float schnell) => t < 0 ? 0 : Mathf.Min(1, t * 200) * Mathf.Exp(-t * schnell);
    private static float Note(float hz, float t, float ab, float schnell = 6) => Sinus(hz, t - ab) * Aus(t - ab, schnell);

    private static AudioStreamWav Ton(float dauer, Func<float, float> wert, bool schleife = false)
    {
        var zahl = (int)(dauer * Rate);
        var b = new byte[zahl * 2];
        for (var i = 0; i < zahl; i++)
        {
            var ende = schleife ? 1f : Mathf.Min(1f, (zahl - i) / 400f);
            BitConverter.TryWriteBytes(b.AsSpan(i * 2), (short)(Mathf.Clamp(wert(i / (float)Rate) * ende, -1f, 1f) * 32767));
        }
        return new AudioStreamWav
        {
            Format = AudioStreamWav.FormatEnum.Format16Bits, MixRate = Rate, Data = b,
            LoopMode = schleife ? AudioStreamWav.LoopModeEnum.Forward : AudioStreamWav.LoopModeEnum.Disabled, LoopEnd = schleife ? zahl : 0,
        };
    }
}
