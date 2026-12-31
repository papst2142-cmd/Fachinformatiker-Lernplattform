using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Lernplattform.GodotTeil;
using Lernplattform.GodotTeil.Arkade.Wacht;

namespace Lernplattform.GodotSpiel.Arkade.Wacht;

/// <summary>
/// Spielen nur mit den Fingern (Weisung ARK-86a, Nico 27.12.2026: jedes Spiel muss am Tablet spielbar sein): links gehen, rechts in alle Richtungen
/// zielen und dabei zuschlagen (die gemeinsamen <see cref="ArkadeTouchSticks"/>), im Bogen um den rechten Daumen die drei Kraefte und die Rolle mit
/// denselben Bildern wie in der Leiste, oben rechts Tasche, Karte und Pause.
/// </summary>
public sealed partial class WachtSpiel
{
    private ArkadeTouchSticks _sticks = null!;
    private ArkadeTouchKnoepfe _knoepfe = null!;
    private ArkadeKnopf[] _fingerKnoepfe = [];
    private float _fingerMass = 1;
    private bool _mausAusFinger;

    /// <summary>Gegenprobe: Godots Maus aus dem ersten Finger bleibt an, dann schlaegt schon der linke Daumen zu.</summary>
    private static bool MitFingermaus => Angabe("--wacht-fingerprobe") is not null && Hat("--wacht-eingabeprobe-alt");

    private bool Finger => Geraet.Jetzt == ArkadeGeraet.Art.Finger;

    private void FingerEinrichten(Node ebene)
    {
        _mausAusFinger = Input.EmulateMouseFromTouch;
        ArkadeEingabe.FingerNamen(FingerZeilen().ToDictionary(z => z.Aufgabe, z => z.Taste.Text));
        // ueber der Anzeige: die deckt das ganze Bild und liesse den Finger nicht nach unten durch
        ebene.AddChild(_sticks = new ArkadeTouchSticks(Geraet) { ZiehenLoestAus = ArkadeBelegung.Schiessen });
        ebene.AddChild(_knoepfe = new ArkadeTouchKnoepfe(() => _fingerKnoepfe) { An = false });
    }

    /// <summary>Dieselbe Liste der Steuerung, mit dem, was der Finger beruehrt. Stehen gibt es nur fuer die Maus, die sonst beim Zuschlagen hingeht.</summary>
    private IReadOnlyList<WachtTafel.Zeile> FingerZeilen() =>
        [.. WachtSteuerung.Liste.Where(e => !e.Gehen && e.Aufgabe != ArkadeBelegung.Stehen).Select(e => new WachtTafel.Zeile(
            T(e.Aufgabe switch { ArkadeBelegung.Schiessen => "schlag_finger", ArkadeBelegung.Pause => "pause_finger", _ => e.Text }),
            new("", e.Aufgabe switch
            {
                ArkadeBelegung.Schiessen => T("finger_schlag"), ArkadeBelegung.Ausweichen => T("finger_rolle"), ArkadeBelegung.Karte => T("finger_karte"),
                ArkadeBelegung.Ausruestung => T("finger_tasche"), ArkadeBelegung.Pause => "II", _ => T("finger_kraft"),
            }), e.Feld, Knopf(e.Aufgabe), e.Aufgabe))];

    /// <summary>Sticks und Knoepfe zur Fenstergroesse, in den Einheiten der Skizze (<paramref name="f"/> Bildpunkte je Einheit).</summary>
    private void FingerLegen(Vector2 g, float f)
    {
        _fingerMass = f;
        var (b, h) = (g.X / f, g.Y / f);
        const float Gross = 285, Rand = 235, Bogen = 240, R = 52;
        // im schmalen Bild reicht die Leiste unter die Sticks: dann stehen sie darueber
        var y = (b / 2) + 540 > b - Rand - (Gross / 2) - 20 ? h - 420 : h - Rand;
        var (links, rechts) = (new Vector2(Rand, y), new Vector2(b - Rand, y));
        _sticks.Legen(new Rect2(0, g.Y * 0.28f, g.X * 0.45f, g.Y * 0.72f), links * f, new Rect2(g.X * 0.5f, g.Y * 0.28f, g.X * 0.5f, g.Y * 0.72f), rechts * f, Gross * f);
        Vector2 Am(float grad) => (rechts + (new Vector2(MathF.Cos(Mathf.DegToRad(grad)), -MathF.Sin(Mathf.DegToRad(grad))) * Bogen)) * f;
        ArkadeKnopf Bild(string aufgabe, float grad) => new(aufgabe, "", Am(grad), R * f, _zeichen.Bild(WachtSteuerung.Zu(aufgabe).Feld, f), AlsEreignis: true);
        ArkadeKnopf Wort(string aufgabe, string text, Vector2 mitte) => new(aufgabe, text, mitte, R * f, AlsEreignis: true);
        _fingerKnoepfe =
        [
            Wort(ArkadeBelegung.Ausweichen, T("finger_rolle"), Am(165)), Bild(ArkadeBelegung.Kraft1, 135), Bild(ArkadeBelegung.Kraft2, 105), Bild(ArkadeBelegung.Laterne, 75),
            Wort(ArkadeBelegung.Ausruestung, T("finger_tasche"), new Vector2(b - 330, 70) * f), Wort(ArkadeBelegung.Karte, T("finger_karte"), new Vector2(b - 200, 70) * f),
            Wort(ArkadeBelegung.Pause, "II", new Vector2(b - 70, 70) * f),
        ];
    }

    /// <summary>
    /// Je Bild: Sticks und Knoepfe nur im laufenden Spiel und nur mit dem Finger. Solange sie da sind, macht Godot aus dem ersten Finger keine Maus: der
    /// linke Daumen waere sonst zugleich die linke Maustaste und schluege zu. In den Tafeln braucht Godot diese Maus fuer seine Knoepfe.
    /// </summary>
    private void FingerZeigen()
    {
        var an = (_laeuft || _zaehlt) && !_ende && Finger;
        _sticks.An = an;
        if (_knoepfe.An != an) { _knoepfe.An = an; }
        _anzeige.KarteMitte = Finger;
        Input.EmulateMouseFromTouch = !an || MitFingermaus;
    }
}
