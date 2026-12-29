using Godot;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel;

/// <summary>
/// A 1.67.10 (Weisung GU-45bv Punkt 9): eine Seite (ein Reiter) des Spiel-Handys, die gebaut bleibt. Jeder Teil der Seite (Karte,
/// Eintrag, Kasten der Tafel) traegt seinen Stand (<see cref="HandyStand"/>); beim Oeffnen des Handys und nach einer Handlung wird
/// nur gebaut, was es mit diesem Stand noch nicht gibt, und nur geloescht, was es nicht mehr gibt. Gleicher Stand = gleiches Bild.
/// Bis A 1.67.9 wurde das ganze Handy bei jedem Oeffnen neu gebaut und beim Schliessen geloescht (Lenovo: Bilder 110-212 ms).
/// </summary>
public partial class Haupt
{
    /// <summary>Ein Teil einer Seite: Stand und wie er gebaut wird (null = nichts zu zeigen).</summary>
    internal readonly record struct HandyTeil(string Stand, Func<Control?> Bauen);

    internal sealed class HandySeite(VBoxContainer box)
    {
        private readonly List<(string Stand, Control? Knoten)> _teile = [];

        public VBoxContainer Box { get; } = box;

        /// <summary>Teile, die der letzte Abgleich neu gebaut hat (Messung, Tests im Export).</summary>
        public int ZuletztGebaut { get; private set; }

        /// <summary>Teile, die der letzte Abgleich behalten hat.</summary>
        public int ZuletztBehalten { get; private set; }

        /// <summary>Die Seite auf <paramref name="teile"/> bringen (Reihenfolge wie angegeben).</summary>
        public void Abgleichen(IReadOnlyList<HandyTeil> teile)
        {
            // vorhandene Teile nach Stand (ein Stand kann mehrfach vorkommen, etwa zwei gleiche Leerzeilen)
            var alt = new Dictionary<string, Queue<Control?>>(StringComparer.Ordinal);
            foreach (var (stand, knoten) in _teile)
            {
                if (knoten is not null && !IsInstanceValid(knoten))
                {
                    continue;
                }
                if (!alt.TryGetValue(stand, out var q))
                {
                    alt[stand] = q = new Queue<Control?>();
                }
                q.Enqueue(knoten);
            }
            var neu = new List<(string, Control?)>(teile.Count);
            var (gebaut, behalten) = (0, 0);
            foreach (var t in teile)
            {
                if (alt.TryGetValue(t.Stand, out var q) && q.Count > 0)
                {
                    neu.Add((t.Stand, q.Dequeue()));
                    behalten++;
                    continue;
                }
                var k = t.Bauen();
                if (k is not null)
                {
                    Box.AddChild(k);
                }
                neu.Add((t.Stand, k));
                gebaut++;
            }
            foreach (var q in alt.Values)
            {
                foreach (var k in q)
                {
                    if (k is not null)
                    {
                        Box.RemoveChild(k);
                        k.QueueFree();
                    }
                }
            }
            _teile.Clear();
            _teile.AddRange(neu);
            var stelle = 0;
            foreach (var (_, k) in _teile)
            {
                if (k is not null)
                {
                    Box.MoveChild(k, stelle++);
                }
            }
            (ZuletztGebaut, ZuletztBehalten) = (gebaut, behalten);
        }
    }
}
