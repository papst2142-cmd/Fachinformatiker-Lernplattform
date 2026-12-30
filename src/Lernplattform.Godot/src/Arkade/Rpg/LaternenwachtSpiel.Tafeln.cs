using System;
using System.Collections.Generic;
using System.Globalization;
using Godot;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel.Arkade.Rpg;

/// <summary>
/// Die Steuerung steht als leuchtende Steintafel im Boden der Ruine (Nico 24.12.2026: nie eingeblendet), passend zum Geraet, mit dem gerade
/// gespielt wird. Gemalt wird sie vom gemeinsamen <see cref="ArkadeSchild"/>; hier liegt sie flach, damit niemand dahinter verschwindet und
/// nichts im Weg steht. Den Steinrahmen baut die <see cref="RpgBuehne"/> mit dem Boden zusammen.
/// </summary>
public sealed partial class LaternenwachtSpiel
{
    /// <summary>Masse des gemalten Schilds (m): Breite und bei sechs Zeilen die Hoehe, beides wird auf die Breite aus der Raumdatei gebracht.</summary>
    private const float SchildBreite = 5.8f, SchildHoehe = 4.72f;

    /// <summary>Wie hoch die Tafel fuer diese Breite wird.</summary>
    public static float TafelHoehe(float breite) => breite * SchildHoehe / SchildBreite;

    private readonly Dictionary<ArkadeGeraet.Art, ArkadeSchild> _tafeln = [];

    private void TafelLegen()
    {
        if (_raum.Tafel is not { } t) { return; }
        foreach (var art in Enum.GetValues<ArkadeGeraet.Art>())
        {
            var schild = new ArkadeSchild(Geraet, Steuerzeilen(art), SchildBreite, 0);
            // Pfosten braucht eine liegende Tafel nicht
            schild.GetNode<Node3D>("Gestell").Free();
            schild.GetNode<GeometryInstance3D>("Bild").CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
            schild.RotationDegrees = new Vector3(-90, 0, 0);
            schild.Scale = Vector3.One * (t.Breite / SchildBreite);
            schild.Position = new Vector3(t.Ort.X, RpgBuehne.TafelHoch, t.Ort.Y + (TafelHoehe(t.Breite) / 2f));
            _buehne.AddChild(schild);
            _tafeln[art] = schild;
        }
        TafelWaehlen();
    }

    /// <summary>Zielen und Schiessen heissen je Geraet anders, darum liegt fuer jedes eine Tafel bereit; gezeichnet wird immer nur eine.</summary>
    private void TafelWaehlen()
    {
        foreach (var (art, tafel) in _tafeln) { tafel.Visible = art == Geraet.Jetzt; }
    }

    private IReadOnlyList<ArkadeSchild.Zeile> Steuerzeilen(ArkadeGeraet.Art art)
    {
        string S(string name, int seelen) => string.Format(CultureInfo.InvariantCulture, T(name), seelen);
        return
        [
            new(T("tafel_gehen"), [ArkadeBelegung.Hoch, ArkadeBelegung.Links, ArkadeBelegung.Runter, ArkadeBelegung.Rechts]),
            art switch
            {
                ArkadeGeraet.Art.Controller => new(T("tafel_schiessen_stick"), [ArkadeBelegung.Schiessen]),
                ArkadeGeraet.Art.Finger => new(T("tafel_schiessen_finger"), [ArkadeBelegung.Schiessen]),
                _ => new(T("tafel_schiessen"), [ArkadeBelegung.MausZielen, ArkadeBelegung.Schiessen]),
            },
            new(T("tafel_ausweichen"), [ArkadeBelegung.Ausweichen]),
            new(S("tafel_krieger", _zahlen.Krieger.Seelen), [ArkadeBelegung.Kraft1]),
            new(S("tafel_laterne", _zahlen.Laterne.Seelen), [ArkadeBelegung.Laterne]),
            // „Start“ passt nicht in den runden Knopf des gemeinsamen Schilds, darum als Wort
            art == ArkadeGeraet.Art.Controller ? new($"{T("tafel_pause")}: {_steuerung.Taste(ArkadeBelegung.Pause, art)}", []) : new(T("tafel_pause"), [ArkadeBelegung.Pause]),
        ];
    }

    /// <summary>So heissen Stick und Bildschirmknoepfe auf der Tafel.</summary>
    private Dictionary<string, string> Fingernamen()
    {
        var n = new Dictionary<string, string>
        {
            [ArkadeBelegung.Schiessen] = T("angriff"), [ArkadeBelegung.Ausweichen] = T("ausweichen_lang"), [ArkadeBelegung.Kraft1] = T("krieger"), [ArkadeBelegung.Laterne] = T("laterne"),
        };
        foreach (var a in new[] { ArkadeBelegung.Hoch, ArkadeBelegung.Links, ArkadeBelegung.Runter, ArkadeBelegung.Rechts }) { n[a] = T("stick"); }
        return n;
    }
}
