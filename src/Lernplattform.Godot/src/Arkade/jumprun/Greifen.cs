using System.Text.Json;
using Godot;

namespace Lernplattform.GodotSpiel.Arkade.Jumprun;

/// <summary>
/// So greifen die Haende eine Waffe (ARK-139): Ort und Drehung der Handgelenke vom Griff der Waffe aus und die Beugung der Finger, je Figur und Waffe
/// in <c>grafik/haende.json</c>. Grundlage ist die Handhaltung aus <c>Pistol_Aim_Neutral</c>; von dort sind die Finger so weit geschlossen, bis sie
/// an der Waffe anliegen; an der Pistole liegt die linke Hand um die rechte. Mit Raumanzug eigene Werte (<c>mann_anzug</c>, <c>frau_anzug</c>), der Handschuh ist dicker.
/// </summary>
public sealed class Greifen
{
    public Transform3D Rechts { get; private init; }

    public Transform3D Links { get; private init; }

    public (int Knochen, Quaternion Um)[] Finger { get; private init; } = [];

    public static Greifen[] Lesen(string json, string wer, Skeleton3D skelett)
    {
        using var d = JsonDocument.Parse(json);
        return [.. d.RootElement.GetProperty(wer).EnumerateArray().Select(w => new Greifen
        {
            Rechts = Hand(w.GetProperty("rechts")),
            Links = Hand(w.GetProperty("links")),
            Finger = [.. w.EnumerateObject().SelectMany(h => h.Value.GetProperty("finger").EnumerateObject())
                .Select(f => (Knochen(skelett, f.Name), Dreh(f.Value)))],
        })];
    }

    private static int Knochen(Skeleton3D skelett, string name) =>
        skelett.FindBone(name) is >= 0 and var k ? k : throw new InvalidDataException($"haende.json: Knochen {name} fehlt");

    private static Transform3D Hand(JsonElement h) => new(new Basis(Dreh(h.GetProperty("dreh"))), new(Zahl(h.GetProperty("ort"), 0), Zahl(h.GetProperty("ort"), 1), Zahl(h.GetProperty("ort"), 2)));

    private static Quaternion Dreh(JsonElement q) => new Quaternion(Zahl(q, 0), Zahl(q, 1), Zahl(q, 2), Zahl(q, 3)).Normalized();

    private static float Zahl(JsonElement e, int i) => e[i].GetSingle();
}
