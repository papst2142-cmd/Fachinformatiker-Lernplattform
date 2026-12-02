using System.Numerics;
using Avalonia.OpenGL;
using Lernplattform.Core.Spiel.Probe;

namespace Lernplattform.Spiel;

/// <summary>
/// Welle A 1.22.0 (V2 „Zug sichtbar“, Weisung P12-463): Teil von <see cref="StadtFlaeche"/>, der den Zug am Bahnhof zeichnet. Die
/// drei Wagen stehen nicht mehr im festen Netz der Stadt (<see cref="StadtSzene.IstZug"/>), sondern in einem eigenen Netz
/// (<see cref="StadtSzene.ZugNetze"/>, ein Zeichenaufruf mit einer Lage je Wagen wie die Autos). Wo die Front steht, sagt das
/// Spiel (<see cref="StadtSpiel.ZugVorne"/>: im Werkzeug immer am Bahnsteig, im Spiel nur waehrend der Szene und der Durchfahrt).
/// Der Zug zaehlt zu dem, was sich bewegt (<c>StadtbauSpiel.Bewegt</c>, ein Aufruf), nicht mehr zum festen Netz der Stadt.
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
