using Godot;

namespace Lernplattform.GodotSpiel.Arkade;

/// <summary>
/// Gemeinsame Lautstaerke aller Automatenspiele (Nico 24.12.2026: Geraeusche beim Start zu laut). <see cref="ArkadeSpiel.Starten"/> haengt
/// den Baustein ein; jeder <see cref="AudioStreamPlayer"/> des Spiels laeuft von selbst ueber den Tonkanal <see cref="Kanal"/>, das Spiel tut nichts
/// dazu. Der Kanal hat einen festen Grundpegel, gleicht laute und leise Toene einander an und kommt in den ersten Sekunden sanft hoch.
/// </summary>
public sealed partial class ArkadeTon : Node
{
    public const string Kanal = "Arkade";

    /// <summary>Grundpegel (dB) aller Spiele und um so viel leiser beginnt ein Spiel; nach <see cref="Anlauf"/> Sekunden gilt der Grundpegel.</summary>
    public const float Grundpegel = -3, StartLeiser = -7, Anlauf = 5;

    /// <summary>Nur fuer die Gegenprobe des Wirts (<c>--pegel-alt</c>): alles so laut wie vor diesem Baustein.</summary>
    public static bool Aus { get; set; }

    private float _zeit;

    /// <summary>Noch einmal sanft von vorn, z. B. wenn die Starttafel zugeht und erst dann die Startmusik kommt.</summary>
    public void VonVorn()
    {
        _zeit = 0;
        SetProcess(true);
    }

    public override void _EnterTree()
    {
        Name = "Ton";
        ProcessMode = ProcessModeEnum.Always;
        if (Aus)
        {
            return;
        }
        if (AudioServer.GetBusIndex(Kanal) < 0)
        {
            AudioServer.AddBus();
            var nr = AudioServer.BusCount - 1;
            AudioServer.SetBusName(nr, Kanal);
            AudioServer.SetBusSend(nr, "Master");
            // laute Toene (Gong, Knall) heben sich nur noch wenig von den leisen ab
            AudioServer.AddBusEffect(nr, new AudioEffectCompressor { Threshold = -18, Ratio = 2.5f, AttackUs = 2000, ReleaseMs = 180 });
            AudioServer.AddBusEffect(nr, new AudioEffectHardLimiter { CeilingDb = -3 });
        }
        Pegel();
        GetTree().NodeAdded += Zuordnen;
    }

    public override void _ExitTree()
    {
        if (Aus)
        {
            return;
        }
        GetTree().NodeAdded -= Zuordnen;
        if (AudioServer.GetBusIndex(Kanal) is > 0 and var nr)
        {
            AudioServer.RemoveBus(nr);
        }
    }

    public override void _Process(double delta)
    {
        _zeit += (float)delta;
        if (!Aus)
        {
            Pegel();
        }
        if (Aus || _zeit > Anlauf)
        {
            SetProcess(false);
        }
    }

    private void Pegel() => AudioServer.SetBusVolumeDb(AudioServer.GetBusIndex(Kanal), Grundpegel + (StartLeiser * (1 - Mathf.SmoothStep(Anlauf * 0.5f, Anlauf, _zeit))));

    private void Zuordnen(Node n)
    {
        if (n is AudioStreamPlayer { Bus: var kanal } spieler && kanal == "Master" && GetParent().IsAncestorOf(n))
        {
            spieler.Bus = Kanal;
        }
    }
}
