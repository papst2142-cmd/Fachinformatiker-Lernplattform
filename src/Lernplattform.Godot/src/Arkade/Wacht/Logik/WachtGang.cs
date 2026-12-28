using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Lernplattform.GodotTeil.Arkade.Wacht;

/// <summary>
/// Gehen und Joggen in acht Richtungen (Quaternius, <c>grafik/wacht/gangarten.glb</c>), ohne Godot: welche Bewegung wo in der Mischung liegt und wie
/// schnell sie sich wirklich bewegt. Die Tempi stehen in der Wurzelspur der Originale. Bis Testprogramm 8 galt fuer jede Richtung das Tempo nach vorn;
/// seitwaerts ist das Joggen aber nur 3,2 statt 5,4 m/s schnell, darum rutschten die Fuesse (Nico 28.12.2026).
/// </summary>
public static class WachtGang
{
    /// <param name="Grad">Laufrichtung zum Blick: 0 = vorwaerts, 90 = nach links, 180 = rueckwaerts, -90 = nach rechts.</param>
    /// <param name="Tempo">Meter je Sekunde fuer eine Figur in der Groesse des Originals.</param>
    public readonly record struct Gangart(string Name, int Grad, float Tempo);

    /// <summary>Stelle des Gehens zwischen Stehen (0) und Joggen (1) in der Mischung.</summary>
    public const float Gehstelle = 0.4f;

    /// <summary>Laenge einer Runde (zwei Schritte) in Sekunden.</summary>
    public const float GehRunde = 40 / 30f, JogRunde = 28 / 30f;

    public static readonly IReadOnlyList<Gangart> Gehen =
    [
        new("Walk_Fwd", 0, 1.013f), new("Walk_Fwd_L", 45, 1.061f), new("Walk_L", 90, 0.675f), new("Walk_Bwd_L", 135, 1.379f),
        new("Walk_Bwd", 180, 1.050f), new("Walk_Bwd_R", -135, 1.379f), new("Walk_R", -90, 0.600f), new("Walk_Fwd_R", -45, 1.061f),
    ];

    public static readonly IReadOnlyList<Gangart> Joggen =
    [
        new("Jog_Fwd", 0, 5.357f), new("Jog_Fwd_L", 45, 6.061f), new("Jog_Left", 90, 3.214f), new("Jog_Bwd_L", 135, 4.546f),
        new("Jog_Bwd", 180, 3.214f), new("Jog_Bwd_R", -135, 4.546f), new("Jog_Right", -90, 3.214f), new("Jog_Fwd_R", -45, 6.061f),
    ];

    /// <summary>Stelle einer Richtung in der Mischung: vorwaerts oben, links links.</summary>
    public static Vector2 Stelle(float winkel, float weit) => new Vector2(-MathF.Sin(winkel), MathF.Cos(winkel)) * weit;

    private static float Tempo(IReadOnlyList<Gangart> ring, float winkel)
    {
        var w = MathF.IEEERemainder(winkel, MathF.Tau) / (MathF.PI / 4);
        w = w < 0 ? w + 8 : w;
        var i = (int)w % 8;
        return ring[i].Tempo + ((ring[(i + 1) % 8].Tempo - ring[i].Tempo) * (w - MathF.Floor(w)));
    }

    /// <summary>
    /// Wo in der Mischung eine Bewegung mit <paramref name="tempo"/> liegt und wie schnell sie abgespielt wird, damit ein stehender Fuss stehen bleibt.
    /// Langsam geht er, ab der Haelfte des Joggens joggt er ganz; dazwischen mischt Godot beide im Takt.
    /// </summary>
    /// <param name="winkel">Laufrichtung zum Blick (Bogenmass, positiv = nach links).</param>
    /// <param name="tempo">Meter je Sekunde.</param>
    /// <param name="groesse">Groesse der Figur gegen das Original: groessere Beine, groessere Schritte.</param>
    public static (Vector2 Stelle, float Abspielen, float Joggt) Mischung(float winkel, float tempo, float groesse)
    {
        var (geht, joggt) = (Tempo(Gehen, winkel) * groesse, Tempo(Joggen, winkel) * groesse);
        var j = Math.Clamp((tempo - (1.5f * geht)) / (MathF.Max(0.5f * joggt, 2 * geht) - (1.5f * geht)), 0, 1);
        // im Takt gemischt: Schrittlaenge und Dauer einer Runde liegen je anteilig dazwischen
        var weg = (geht * GehRunde * (1 - j)) + (joggt * JogRunde * j);
        var runde = (GehRunde * (1 - j)) + (JogRunde * j);
        return (Stelle(winkel, Gehstelle + ((1 - Gehstelle) * j)), Math.Clamp(tempo / (weg / runde), 0.4f, 1.6f), j);
    }

    /// <summary>Welche der sechzehn Bewegungen einer Stelle in der Mischung am naechsten liegt.</summary>
    public static string Naechste(Vector2 stelle) => Gehen.Select(g => (g.Name, Ort: Stelle(g.Grad * MathF.PI / 180, Gehstelle))).Concat(Joggen.Select(g => (g.Name, Ort: Stelle(g.Grad * MathF.PI / 180, 1))))
        .MinBy(g => Vector2.DistanceSquared(g.Ort, stelle)).Name;

    /// <summary>Aufgesetzte Fuesse je Sekunde bei diesem Tempo; nur zum Pruefen.</summary>
    public static float SchritteJeSekunde(float winkel, float tempo, float groesse)
    {
        var (_, ab, j) = Mischung(winkel, tempo, groesse);
        return 2 * ab / ((GehRunde * (1 - j)) + (JogRunde * j));
    }

    /// <summary>
    /// Umdrehen auf der Stelle: die Bewegung von Quaternius, ihr Winkel (Grad), und wie lange sie sich im Original dreht (Sekunden, gleichmaessig; danach
    /// steht sie still). Links hat positive Winkel.
    /// </summary>
    public static (string Name, float Winkel, float Dreht) Drehung(float grad) =>
        MathF.Abs(grad) > 135 ? (grad > 0 ? "Turn180_L" : "Turn180_R", 180, 50 / 30f) : (grad > 0 ? "Turn90_L" : "Turn90_R", 90, 1f);
}
