using System.Globalization;
using System.Text;

namespace Lernplattform.GodotEngine;

/// <summary>
/// Patch 2 Teil 1 (Weisung GU-45au, Kurzplan GU-81 Abschnitt 1): Verlauf der Godot-Monitore (Speicher, Objekte, Knoten, verwaiste
/// Knoten, Video-/Textur-/Pufferspeicher, Shader-Uebersetzungen, Prozess- und Physikzeit) fuer den Problembericht und den Start-Test.
/// Gelesen wird nur selten (alle 10 s mit dem Bericht und am Ende einer Messung, <see cref="Monitore"/>), nie je Bild: die Messung
/// macht das Spiel nicht langsamer. So sieht man Speicher- und Knotenlecks (Anfang gegen jetzt) und ob in einem Abschnitt Shader
/// neu uebersetzt wurden (z. B. beim ersten Durchsicht-Bild am Lenovo). Reine Logik ohne Godot (Tests in Lernplattform.Tests).
/// </summary>
public sealed class MonitorVerlauf
{
    /// <summary>Ein Wert: Schluessel (fuer Tests), Text im Bericht, Teiler (Bytes -> MB), Art.</summary>
    public sealed record Wert(string Schluessel, string Text, double Teiler, bool Zaehler);

    /// <summary>
    /// Die Werte in fester Reihenfolge (gleiche Reihenfolge liefert <see cref="Monitore.Lesen"/>). Zaehler = Godot zaehlt seit dem
    /// Start hoch (Shader-Uebersetzungen); dafuer steht im Verlauf der Zuwachs je Abschnitt, sonst der Stand.
    /// </summary>
    public static readonly IReadOnlyList<Wert> Werte =
    [
        new("speicher", "Speicher Godot MB", 1024 * 1024, false),
        new("verwaltet", "Speicher .NET MB", 1024 * 1024, false),
        new("objekte", "Objekte", 1, false),
        new("ressourcen", "Ressourcen", 1, false),
        new("knoten", "Knoten", 1, false),
        new("verwaist", "verwaiste Knoten", 1, false),
        new("video", "Videospeicher MB", 1024 * 1024, false),
        new("textur", "Texturspeicher MB", 1024 * 1024, false),
        new("puffer", "Pufferspeicher MB", 1024 * 1024, false),
        new("prozess", "Prozesszeit ms", 0.001, false),
        new("physik", "Physikzeit ms", 0.001, false),
        new("uebersetzt", "Shader-Uebersetzungen", 1, true),
    ];

    /// <summary>Hoechstens so viele Zeilen je 10 s (gut drei Minuten); aeltere fallen weg, Anfang und Hoechstwerte bleiben.</summary>
    public const int ZeilenMax = 18;

    private double[]? _anfang;
    private double[]? _letzter;
    private double[]? _hoechst;
    private readonly List<(double ZeitS, double[] Werte, double[] Vorher)> _zeilen = [];
    private int _weg;

    /// <summary>Anzahl aller Messpunkte seit dem Start.</summary>
    public int Anzahl { get; private set; }

    /// <summary>Ein Messpunkt bei <paramref name="zeitS"/> Sekunden (Zeit wie die Bildzeiten), Werte wie <see cref="Werte"/>.</summary>
    public void Aufnehmen(double zeitS, IReadOnlyList<double> werte)
    {
        if (werte.Count != Werte.Count)
        {
            throw new ArgumentException($"{werte.Count} Werte statt {Werte.Count}", nameof(werte));
        }
        var w = werte.ToArray();
        var vorher = _letzter ?? w;
        _anfang ??= w;
        _hoechst = _hoechst is null ? (double[])w.Clone() : _hoechst.Zip(w, Math.Max).ToArray();
        _letzter = w;
        _zeilen.Add((zeitS, w, vorher));
        if (_zeilen.Count > ZeilenMax)
        {
            _zeilen.RemoveAt(0);
            _weg++;
        }
        Anzahl++;
    }

    private static string Zahl(Wert w, double roh)
    {
        var v = roh / w.Teiler;
        return w.Teiler == 1 ? v.ToString("0", CultureInfo.InvariantCulture) : v.ToString("0.0", CultureInfo.InvariantCulture);
    }

    /// <summary>Zeilen fuer den Bericht: Anfang, jetzt, Hoechstwert je Wert, dann je 10 s der Stand (Zaehler als Zuwachs). Leer ohne Messpunkt.</summary>
    public IReadOnlyList<string> Zeilen()
    {
        if (_anfang is null || _letzter is null || _hoechst is null)
        {
            return [];
        }
        var z = new List<string>(_zeilen.Count + 2);
        var s = new StringBuilder("Godot-Monitore (Anfang / jetzt / hoechster, gelesen alle 10 s, nie je Bild): ");
        for (var i = 0; i < Werte.Count; i++)
        {
            var w = Werte[i];
            s.Append(i > 0 ? "; " : "").Append(w.Text).Append(' ')
                .Append(Zahl(w, _anfang[i])).Append(" / ").Append(Zahl(w, _letzter[i])).Append(" / ").Append(Zahl(w, _hoechst[i]));
        }
        z.Add(s.ToString());
        z.Add($"Godot-Monitore je 10 s ({Anzahl} Messpunkte" + (_weg > 0 ? $", die ersten {_weg} weggelassen" : "")
            + "; Speicher Godot/.NET MB, Knoten, verwaist, Video MB, neue Shader-Uebersetzungen):");
        foreach (var (zeit, werte, vorher) in _zeilen)
        {
            var uhr = TimeSpan.FromSeconds(Math.Max(0, zeit)).ToString(@"hh\:mm\:ss", CultureInfo.InvariantCulture);
            z.Add(string.Create(CultureInfo.InvariantCulture,
                $"  {uhr} {Zahl(Werte[0], werte[0])}/{Zahl(Werte[1], werte[1])} MB, Knoten {werte[4]:0}, verwaist {werte[5]:0}, Video {Zahl(Werte[6], werte[6])} MB, neu uebersetzt {Math.Max(0, werte[11] - vorher[11]):0}"));
        }
        return z;
    }

    /// <summary>Eine Zeile (Anfang gegen Ende) fuer den Start-Test, beginnt mit "MONITORE" (nur Angabe, kein Messpunkt). Null ohne Messpunkt.</summary>
    public string? StartTestZeile() => _anfang is null || _letzter is null
        ? null
        : "MONITORE (nur Angabe, Anfang -> Ende): " + string.Join("; ", Werte.Select((w, i) => w.Text + " " + Zahl(w, _anfang[i]) + " -> " + Zahl(w, _letzter[i])));
}
