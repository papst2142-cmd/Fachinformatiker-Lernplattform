using Godot;
using Lernplattform.GodotTeil.Arkade.Rpg;
using NVec = System.Numerics.Vector2;

namespace Lernplattform.GodotSpiel.Arkade.Rpg;

/// <summary>Wege um Saeulen und Mauern mit Godots <see cref="AStarGrid2D"/> (Konzept Abschnitt 8: Godot nutzen).</summary>
public sealed class RpgWege : IRpgWege, System.IDisposable
{
    private readonly AStarGrid2D _netz = new();

    public RpgWege(RpgRaum raum)
    {
        _netz.Region = new Rect2I(0, 0, raum.Breite, raum.Hoehe);
        _netz.CellSize = Vector2.One;
        // schraeg nur, wenn beide Nachbarfelder frei sind: sonst bleiben Figuren an Ecken haengen
        _netz.DiagonalMode = AStarGrid2D.DiagonalModeEnum.OnlyIfNoObstacles;
        _netz.Update();
        for (var y = 0; y < raum.Hoehe; y++)
        {
            for (var x = 0; x < raum.Breite; x++)
            {
                if (!raum.Frei(x, y)) { _netz.SetPointSolid(new Vector2I(x, y)); }
            }
        }
    }

    public NVec Naechster(NVec von, NVec nach)
    {
        var weg = _netz.GetIdPath(new Vector2I((int)von.X, (int)von.Y), new Vector2I((int)nach.X, (int)nach.Y));
        return weg.Count > 1 ? RpgRaum.Mitte(weg[1].X, weg[1].Y) : nach;
    }

    public void Dispose() => _netz.Dispose();
}
