using System.Numerics;
using Avalonia.OpenGL;
using Lernplattform.Core.Spiel.Probe;

namespace Lernplattform.Spiel;

/// <summary>
/// Welle A 1.22.0 (V2 „Zug sichtbar“, Weisung P12-463): Teil von <see cref="StadtFlaeche"/>, der den Zug am Bahnhof zeichnet. Die
/// drei Wagen stehen nicht mehr im festen Netz der Stadt (<see cref="StadtSzene.IstZug"/>), sondern in einem eigenen Netz
/// (<see cref="StadtSzene.ZugNetze"/>, ein Zeichenaufruf mit einer Lage je Wagen wie die Autos). Wo die Front steht, sagt das
/// Spiel (<see cref="StadtSpiel.ZugVorne"/>: im Werkzeug immer am Bahnsteig, im Spiel nur waehrend einer Fahrt). Der Zug zaehlt
/// zum festen Teil des Bilds wie bisher (<c>StadtbauGrenzen.Draussen</c>).
/// </summary>
public sealed partial class StadtFlaeche
{
    private GlNetz? _zugNetz;
    private StadtSzene? _zugSzene;
    private readonly Matrix4x4[] _zugLagen = new Matrix4x4[AutosHoechstens];

    /// <summary>Zeichenaufrufe und Dreiecke des Zugs im letzten Bild (0 = kein Zug im Bild).</summary>
    public int LetzteZugAufrufe { get; private set; }

    /// <inheritdoc cref="LetzteZugAufrufe"/>
    public int LetzteZugDreiecke { get; private set; }

    /// <summary>Lagen der Wagen im letzten Bild (nur Tests und Start-Test: liegen sie auf dem Gleis?); leer = kein Zug.</summary>
    public IReadOnlyList<Matrix4x4> LetzteZugLagen { get; private set; } = [];

    private void ZugZeichnen(GlInterface gl, StadtSpiel spiel, Matrix4x4 sichtProj)
    {
        LetzteZugAufrufe = 0;
        LetzteZugDreiecke = 0;
        var szene = spiel.Szene;
        if (szene.Zug is not { } bahn || spiel.ZugVorne is not { } vorne)
        {
            LetzteZugLagen = [];
            return;
        }
        if (!ReferenceEquals(_zugSzene, szene) || _zugNetz is null)
        {
            _zugNetz?.Freigeben(gl);
            _zugNetz = GlNetz.LadenMitNummern(gl, szene.ZugNetze());
            _zugSzene = szene;
        }
        bahn.Lagen(szene, vorne, _zugLagen);
        LetzteZugLagen = [.. _zugLagen.AsSpan(0, bahn.Wagen.Count)];
        var aufrufe = _aufrufe;
        ZeichnenAutos(gl, _zugNetz, bahn.Wagen.Count, sichtProj, _zugLagen);
        LetzteZugAufrufe = _aufrufe - aufrufe;
        LetzteZugDreiecke = _zugNetz.Anzahl / 3;
        _festAufrufe++;
        _festDreiecke += _zugNetz.Anzahl / 3;
    }

    private void ZugFrei(GlInterface? gl)
    {
        if (gl is not null)
        {
            _zugNetz?.Freigeben(gl);
        }
        _zugNetz = null;
        _zugSzene = null;
    }
}
