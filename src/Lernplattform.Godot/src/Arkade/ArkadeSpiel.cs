using Godot;

namespace Lernplattform.GodotSpiel.Arkade;

/// <summary>
/// Wurzel jeder Startszene <c>res://arkade/&lt;kennung&gt;/start.tscn</c> (Schnittstelle aus Meldung GU-87, Weisung ARK-2). Jedes Spiel leitet
/// davon ab und ueberschreibt <see cref="Beginnen"/>. Ablauf: die App haengt die Szene ein, ruft <see cref="Starten"/>, hoert auf
/// <see cref="Beendet"/> und nimmt die Szene wieder heraus. Vor <see cref="Starten"/> tut ein Spiel nichts.
/// </summary>
public abstract partial class ArkadeSpiel : Node
{
    /// <summary>Das Spiel ist zu Ende oder wurde (auch ueber die Pause) verlassen; kommt genau einmal.</summary>
    [Signal]
    public delegate void BeendetEventHandler(int punkte);

    /// <summary>Ein Erfolg aus <c>arkade.json</c> ist erreicht; je Kennung hoechstens einmal je Start.</summary>
    [Signal]
    public delegate void ErfolgErreichtEventHandler(string kennung);

    private readonly HashSet<string> _erfolge = new(StringComparer.Ordinal);
    private bool _zuEnde;
    private ArkadeTon _ton = null!;

    protected ArkadeKontext Kontext { get; private set; } = null!;

    /// <summary>Womit gerade gespielt wird (ab <see cref="Beginnen"/>).</summary>
    protected ArkadeGeraet Geraet { get; private set; } = null!;

    public void Starten(ArkadeKontext kontext)
    {
        if (Kontext is not null)
        {
            throw new InvalidOperationException("Das Spiel laeuft schon.");
        }
        Kontext = kontext;
        Geraet = new ArkadeGeraet(kontext.Touch);
        AddChild(Geraet);
        AddChild(_ton = new ArkadeTon());
        Beginnen();
    }

    /// <summary>Rufen, wenn das Spiel nach seiner Starttafel wirklich anfaengt: die Lautstaerke kommt dann noch einmal sanft hoch.</summary>
    protected void SanftAnfangen() => _ton.VonVorn();

    /// <summary>Hier baut das Spiel seine Welt auf (der <see cref="Kontext"/> ist gesetzt).</summary>
    protected abstract void Beginnen();

    protected void Beenden(int punkte)
    {
        if (!_zuEnde)
        {
            _zuEnde = true;
            EmitSignal(SignalName.Beendet, punkte);
        }
    }

    protected void Erfolg(string kennung)
    {
        if (_erfolge.Add(kennung))
        {
            EmitSignal(SignalName.ErfolgErreicht, kennung);
        }
    }
}
