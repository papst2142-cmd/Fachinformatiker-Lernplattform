using LibTessDotNet.Double;

namespace Lernplattform.GodotEngine;

/// <summary>
/// A 1.67.1 (Weisung GU-45j): eigener Vorrat fuer die kleinen Bausteine (Ecken, Kanten, Flaechen) von LibTessDotNet, je Faden getrennt.
/// Der mitgelieferte Vorrat (<see cref="DefaultPool"/>) haelt je Art EINE Schlange fuer das ganze Programm und sperrt sie bei jedem
/// Nehmen und Zuruecklegen. Schneiden mehrere Faeden gleichzeitig, warten sie fast nur aufeinander (gemessen im Werkzeug mit vier
/// Kernen: rund zwei Drittel der Zeit des Schneidens in dieser Sperre). Ein <see cref="Tess"/> lebt ganz auf einem Faden, also braucht
/// der Vorrat keine Sperre. Das Ergebnis haengt nicht davon ab, woher ein leerer Baustein kommt.
/// </summary>
internal sealed class TessVorrat : IPool
{
    /// <summary>So viele Bausteine je Art und Faden bleiben hoechstens liegen (der Rest geht an die Speicherbereinigung).</summary>
    private const int Hoechstens = 16384;

    public static readonly TessVorrat Einer = new();

    private static class Fach<T>
    {
        [ThreadStatic]
        internal static Stack<T>? Stapel;
    }

    public override void Register<T>(ITypePool typePool)
    {
    }

    public override T Get<T>()
    {
        var bau = Fach<T>.Stapel is { Count: > 0 } s ? s.Pop() : new T();
        bau.Init(this);
        return bau;
    }

    public override void Return<T>(ref T obj)
    {
        if (obj is null)
        {
            return;
        }
        obj.Reset(this);
        var s = Fach<T>.Stapel ??= new Stack<T>();
        if (s.Count < Hoechstens)
        {
            s.Push(obj);
        }
        obj = null!;
    }
}
