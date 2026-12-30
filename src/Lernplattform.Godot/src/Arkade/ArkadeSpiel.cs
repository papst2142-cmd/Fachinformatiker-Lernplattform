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

    /// <summary>Das Spiel hat sein erstes fertiges Bild (<see cref="ErstesBildFertig"/>); kommt genau einmal.</summary>
    [Signal]
    public delegate void BildFertigEventHandler();

    private readonly HashSet<string> _erfolge = new(StringComparer.Ordinal);
    private bool _zuEnde;
    private ArkadeTon _ton = null!;

    protected ArkadeKontext Kontext { get; private set; } = null!;

    /// <summary>
    /// Weisung ARK-122a: hat das Spiel sein erstes fertiges Bild? Bis dahin laesst die App (im Testprogramm der Wirt) das Ladebild stehen. Ohne
    /// <see cref="MeldetErstesBild"/> gilt das sofort nach <see cref="Beginnen"/>, wie bisher.
    /// </summary>
    public bool ErstesBildDa { get; private set; }

    /// <summary>
    /// Ein Spiel, das sein erstes Bild erst nach einigen Bildern fertig hat (z. B. Figuren und Halle nacheinander), gibt hier <c>true</c> zurueck und
    /// ruft <see cref="ErstesBildFertig"/>, sobald es steht. Vorgabe <c>false</c>: fertig sofort nach <see cref="Beginnen"/>.
    /// </summary>
    protected virtual bool MeldetErstesBild => false;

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
        if (!MeldetErstesBild)
        {
            ErstesBildFertig();
        }
    }

    /// <summary>Das erste Bild des Spiels ist fertig: das Ladebild darf weg (nur einmal wirksam).</summary>
    protected void ErstesBildFertig()
    {
        if (!ErstesBildDa)
        {
            ErstesBildDa = true;
            EmitSignal(SignalName.BildFertig);
        }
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
