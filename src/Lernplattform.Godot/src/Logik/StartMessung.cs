using System.Globalization;
using System.Text;

namespace Lernplattform.GodotTeil;

/// <summary>
/// Umstieg Godot (GU-01 Frage 3a, GU-08 Punkt 3, Luecken L11/L12): Start-Test des Godot-Spiels ohne Oberflaeche. Sammelt
/// Messpunkte (Dauer in ms ab einer Handlung bis zum gezeichneten Bild), Bildreihen (Abstand je Bild beim Gehen) und Funde der
/// Layoutpruefung der Tafel. Grenzwerte gibt es noch keine: Nico entscheidet sie mit den Messwerten (GU-08 Punkt 3); bis dahin
/// sind die Werte nur Angabe. Rot ist der Lauf heute nur bei echten Fehlern: ein Schritt kommt nicht an (Zeitlimit
/// <see cref="SchrittLimitMs"/>, ein haengender Ablauf), ein Messwert fehlt, oder die Tafel-Layoutpruefung findet etwas.
/// </summary>
public sealed class StartMessung
{
    /// <summary>Ein Schritt, der nach so vielen ms nicht angekommen ist, haengt (Fehler, kein Grenzwert).</summary>
    public const double SchrittLimitMs = 60_000;

    /// <summary>Toleranz der Layoutpruefung in Bildpunkten (Rundung der Lagen auf ganze Bildpunkte).</summary>
    public const float Toleranz = 0.5f;

    private readonly List<(string Name, double Ms)> _punkte = [];
    private readonly Dictionary<string, List<double>> _reihen = new(StringComparer.Ordinal);
    private readonly List<string> _fehler = [];

    /// <summary>Messpunkte in Reihenfolge.</summary>
    public IReadOnlyList<(string Name, double Ms)> Punkte => _punkte;

    /// <summary>Fehlerzeilen (ohne Vorsatz).</summary>
    public IReadOnlyList<string> Fehler => _fehler;

    /// <summary>Gruen = kein Fehler und mindestens ein Messpunkt.</summary>
    public bool Gruen => _fehler.Count == 0 && _punkte.Count > 0;

    public void Punkt(string name, double ms)
    {
        ArgumentException.ThrowIfNullOrEmpty(name);
        if (double.IsNaN(ms) || ms < 0)
        {
            Fehlt(name + ": kein gueltiger Wert (" + ms.ToString(CultureInfo.InvariantCulture) + ")");
            return;
        }
        _punkte.Add((name, ms));
    }

    public void Bild(string reihe, double abstandMs)
    {
        if (!_reihen.TryGetValue(reihe, out var l))
        {
            _reihen[reihe] = l = [];
        }
        l.Add(abstandMs);
    }

    public void Fehlt(string text) => _fehler.Add(text);

    /// <summary>Median, 95-%-Wert und Hoechstwert einer Bildreihe (null = keine Bilder).</summary>
    public (int Anzahl, double Median, double P95, double Max)? Reihe(string name)
    {
        if (!_reihen.TryGetValue(name, out var l) || l.Count == 0)
        {
            return null;
        }
        var s = l.Order().ToList();
        return (s.Count, s[s.Count / 2], s[Math.Min(s.Count - 1, (int)Math.Ceiling(s.Count * 0.95) - 1)], s[^1]);
    }

    /// <summary>Ein Teil der Tafel fuer die Layoutpruefung: Lage des Teils, Lage des Rahmens, in dem er bleiben muss, und fuer
    /// Text ohne Umbruch die Breite, die der Text braucht (0 = umbricht oder kein Text).</summary>
    public readonly record struct Teil(string Art, string Text, float X0, float Y0, float X1, float Y1, float RahmenX0, float RahmenX1, float TextBreite);

    /// <summary>
    /// Layoutpruefung einer Tafelseite wie im alten Start-Test (Pruefung "ragt ueber den Rand" und Pruefung 9 "Scrollleiste nie
    /// ueber Text"): jedes Teil bleibt waagrecht in seinem Rahmen, Text ohne Umbruch passt in sein Teil, und keine Textzeile liegt
    /// unter der Scrollleiste (<paramref name="leiste"/>: deren Lage, null = keine sichtbar). Gibt die Funde zurueck und merkt sie
    /// als Fehler.
    /// </summary>
    public List<string> Layout(string seite, IEnumerable<Teil> teile, (float X0, float Y0, float X1, float Y1)? leiste)
    {
        var funde = new List<string>();
        foreach (var t in teile)
        {
            var wer = $"{t.Art} '{Kurz(t.Text)}'";
            if (t.X0 < t.RahmenX0 - Toleranz || t.X1 > t.RahmenX1 + Toleranz)
            {
                funde.Add(string.Create(CultureInfo.InvariantCulture,
                    $"{wer} ragt ueber den Rand: {t.X0:0.0}..{t.X1:0.0}, Rahmen {t.RahmenX0:0.0}..{t.RahmenX1:0.0}"));
            }
            if (t.TextBreite > 0 && t.TextBreite > (t.X1 - t.X0) + Toleranz)
            {
                funde.Add(string.Create(CultureInfo.InvariantCulture,
                    $"{wer} Text abgeschnitten: braucht {t.TextBreite:0.0}, hat {t.X1 - t.X0:0.0}"));
            }
            if (leiste is { } l && t.Text.Length > 0 && t.X1 > l.X0 + Toleranz && t.X0 < l.X1 - Toleranz && t.Y1 > l.Y0 && t.Y0 < l.Y1)
            {
                funde.Add(string.Create(CultureInfo.InvariantCulture,
                    $"{wer} unter der Scrollleiste: Text bis {t.X1:0.0}, Leiste ab {l.X0:0.0}"));
            }
        }
        foreach (var f in funde)
        {
            Fehlt("Layout " + seite + ": " + f);
        }
        return funde;
    }

    private static string Kurz(string s) => s.Length <= 40 ? s : s[..40] + "…";

    /// <summary>Bericht: je Messpunkt eine Zeile <c>MESSPUNKT name ms</c>, je Reihe <c>BILDREIHE</c>, je Fehler <c>FEHLER:</c>,
    /// am Ende <c>STARTMESSUNG gruen|rot</c>.</summary>
    public string Bericht()
    {
        var inv = CultureInfo.InvariantCulture;
        var sb = new StringBuilder();
        foreach (var (n, ms) in _punkte)
        {
            sb.Append(inv, $"MESSPUNKT {n}: {ms:0} ms\n");
        }
        foreach (var name in _reihen.Keys.Order(StringComparer.Ordinal))
        {
            var r = Reihe(name)!.Value;
            sb.Append(inv, $"BILDREIHE {name}: {r.Anzahl} Bilder, Median {r.Median:0.0} ms, 95 % {r.P95:0.0} ms, Hoechstwert {r.Max:0.0} ms\n");
        }
        foreach (var f in _fehler)
        {
            sb.Append("FEHLER: ").Append(f).Append('\n');
        }
        sb.Append("STARTMESSUNG ").Append(Gruen ? "gruen" : "rot").Append('\n');
        return sb.ToString();
    }
}
