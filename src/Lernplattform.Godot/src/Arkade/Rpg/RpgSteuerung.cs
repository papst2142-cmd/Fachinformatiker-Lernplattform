using System;
using System.Linq;
using Godot;
using Lernplattform.GodotTeil;
using Lernplattform.GodotTeil.Arkade.Rpg;
using NVec = System.Numerics.Vector2;

namespace Lernplattform.GodotSpiel.Arkade.Rpg;

/// <summary>
/// Macht aus den gemeinsamen Arkade-Aktionen die Eingabe der Regeln (Konzept Abschnitt 5): Maus und rechter Stick zielen frei, die Pfeiltasten
/// zielen und greifen zugleich an, auf Touch hilft ein kleines Auto-Aim. Kurze Druecke werden gemerkt, bis der naechste Takt sie abholt.
/// </summary>
public sealed partial class RpgSteuerung : Node
{
    private static readonly StringName Schiessen = ArkadeBelegung.Schiessen, Ausweichen = ArkadeBelegung.Ausweichen, Kraft1 = ArkadeBelegung.Kraft1, Laterne = ArkadeBelegung.Laterne;
    private static readonly StringName[] Zielen = [ArkadeBelegung.ZielLinks, ArkadeBelegung.ZielRechts, ArkadeBelegung.ZielHoch, ArkadeBelegung.ZielRunter];

    private readonly bool[] _pfeile = new bool[4];
    private bool _ausweichen, _kraft1, _laterne;
    private ArkadeGeraet _geraet = null!;

    /// <summary>Zielrichtung vom gezogenen Angriffsknopf (nur Touch), y nach unten.</summary>
    public Vector2? Gezogen { get; set; }

    /// <summary>Es zielt gerade die Maus (dann zeigt das Spiel ein Zielkreuz).</summary>
    public bool MausZielt => _geraet.Maus;

    public void Beginnen(ArkadeGeraet geraet, bool touch)
    {
        _geraet = geraet;
        if (!touch) { ArkadeEingabe.MausSchiesst(); }
    }

    public override void _Input(InputEvent e)
    {
        if (e is InputEventKey k)
        {
            for (var i = 0; i < 4; i++)
            {
                if (!e.IsAction(Zielen[i])) { continue; }
                _pfeile[i] = k.Pressed;
                if (k.Pressed) { _geraet.MausAus(); }
            }
        }
        if (e.IsEcho()) { return; }
        _ausweichen |= e.IsActionPressed(Ausweichen);
        _kraft1 |= e.IsActionPressed(Kraft1);
        _laterne |= e.IsActionPressed(Laterne);
    }

    /// <summary>Bildschirmknoepfe loesen die Aktion ueber <c>Input.ActionPress</c> aus; das kommt nicht durch <see cref="_Input"/>.</summary>
    public void Gedrueckt(string aktion)
    {
        _ausweichen |= aktion == ArkadeBelegung.Ausweichen;
        _kraft1 |= aktion == ArkadeBelegung.Kraft1;
        _laterne |= aktion == ArkadeBelegung.Laterne;
    }

    /// <summary>Alles loslassen (Pause, Fenster verloren).</summary>
    public void Loslassen()
    {
        Array.Clear(_pfeile);
        (_ausweichen, _kraft1, _laterne, Gezogen) = (false, false, false, null);
    }

    /// <param name="maus">Punkt auf dem Spielfeld unter der Maus oder null.</param>
    public RpgEingabe Holen(RpgWelt w, NVec? maus)
    {
        var g = ArkadeEingabe.Richtung();
        var z = ArkadeEingabe.Ziel();
        var pfeile = Array.IndexOf(_pfeile, true) >= 0;
        NVec? ziel = z.LengthSquared() > 0.04f ? new NVec(z.X, -z.Y) : null;
        var selbst = Gezogen is not null;
        if (Gezogen is { } zug) { ziel = new NVec(zug.X, zug.Y); }
        if (ziel is null && MausZielt && maus is { } m) { ziel = m - w.Held.Ort; }
        var e = new RpgEingabe(new NVec(g.X, -g.Y), ziel, Input.IsActionPressed(Schiessen) || pfeile, _ausweichen, _kraft1, _laterne, _geraet.Jetzt == ArkadeGeraet.Art.Finger && !selbst);
        (_ausweichen, _kraft1, _laterne) = (false, false, false);
        return e;
    }

    /// <summary>Beschriftung einer Aufgabe fuer die Uebersicht in der Pause, aus der gueltigen Belegung.</summary>
    public string Taste(string aufgabe, ArkadeGeraet.Art? geraet = null) => string.Join(" ", ArkadeEingabe.Zeichen(aufgabe, geraet ?? _geraet.Jetzt).Select(z => z.Text));
}
