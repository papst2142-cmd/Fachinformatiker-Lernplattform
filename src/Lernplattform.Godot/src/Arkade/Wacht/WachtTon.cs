using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Lernplattform.GodotTeil.Arkade.Wacht;

namespace Lernplattform.GodotSpiel.Arkade.Wacht;

/// <summary>
/// Toene der Laternenwacht (selbst gerechnet, Schritte und Ruestung aus echten Aufnahmen gemischt, <c>werkzeug/</c>). Der Anfang ist leise: die Stimmung blendet langsam ein, kein Schlag auf den Start.
/// Je Raumart liegt eine eigene Stimmung (<see cref="WachtKlang"/>), und Schritte und Schlaege klingen nach dem Raum: sie laufen ueber einen eigenen
/// Tonkanal mit Godots Nachhall.
/// </summary>
public sealed partial class WachtTon : Node
{
    private const float Einblenden = 4;
    private const string Raumkanal = "WachtRaum";

    /// <summary>Ton und Lautstaerke je Ereignis; Schwung und Treffer kommen von der Waffe (<c>daten/wacht_zahlen.json</c>).</summary>
    private static readonly Dictionary<WachtArt, (string Datei, float Laut)> Klaenge = new()
    {
        [WachtArt.Zerfallen] = ("zerfallen", 0.75f), [WachtArt.HeldGetroffen] = ("held_getroffen", 1f),
        [WachtArt.HeldGefallen] = ("verloren", 0.8f), [WachtArt.Seele] = ("seele", 0.65f), [WachtArt.Seelenhieb] = ("wacht/seelenhieb", 1f), [WachtArt.Eisenhaut] = ("wacht/eisenhaut", 0.8f),
        [WachtArt.Geheilt] = ("laterne", 0.85f), [WachtArt.Ausgewichen] = ("ausweichen", 0.6f), [WachtArt.ZuWenigSeelen] = ("geht_nicht", 0.6f), [WachtArt.LebenIstVoll] = ("geht_nicht", 0.6f), [WachtArt.Nachschub] = ("wacht/tor", 0.7f), [WachtArt.Bemerkt] = ("wacht/fauchen", 0.6f),
        [WachtArt.BossHolt] = ("wacht/fauchen", 0.75f), [WachtArt.BossSchlag] = ("welle", 0.85f), [WachtArt.BossRuf] = ("wacht/tor", 0.85f), [WachtArt.BossLandet] = ("treffer", 0.9f),
    };

    private const float SchwungLaut = 0.5f, TrefferLaut = 1, PanzerLaut = 0.6f, SchrittLaut = 0.7f;

    /// <summary>Wie laut die Ruestung bei jedem Schritt mitklingt.</summary>
    private static float RuestungLaut(WachtGewicht g) => g switch { WachtGewicht.Leicht => 0.18f, WachtGewicht.Mittel => 0.24f, _ => 0.34f };

    /// <summary>Nachhall je Stimmung: Groesse des Raums, Anteil, wie schnell die Hoehen verschwinden.</summary>
    private static (float Raum, float Anteil, float Dumpf) Nachhall(string stimmung) => stimmung switch
    {
        "gruft" => (0.85f, 0.24f, 0.6f), "schlund" => (0.7f, 0.16f, 0.5f), "nebenraum" => (0.3f, 0.10f, 0.6f), "boss" => (0.9f, 0.20f, 0.4f), _ => (0.8f, 0.18f, 0.4f),
    };

    private readonly Dictionary<string, AudioStream> _toene = new(StringComparer.Ordinal);
    private readonly Dictionary<string, ulong> _zuletzt = new(StringComparer.Ordinal);
    private readonly Dictionary<string, AudioStreamPlayer> _stimmungen = new(StringComparer.Ordinal);
    private readonly AudioStreamPlayer[] _spieler = new AudioStreamPlayer[14];
    private AudioEffectReverb? _hall;
    private float _laut, _musikLaut, _seitStart;
    private bool _leise = true;
    private int _naechster;

    /// <summary>Welche Stimmung gerade liegt.</summary>
    public string Liegt { get; private set; } = "";

    /// <summary>Nur zum Pruefen: Stimmungen, die Godot gerade hoerbar spielt.</summary>
    public IEnumerable<string> Hoerbar => _stimmungen.Where(s => s.Value.Playing && s.Value.VolumeLinear > 0.01f).Select(s => s.Key);

    /// <summary>Nur zum Pruefen (Klangprobe): jeder abgespielte Ton mit seiner Lautstaerke.</summary>
    public Action<string, float>? Gespielt { get; set; }

    public void Beginnen(string ordner, float ton, float musik, WachtZahlen zahlen)
    {
        (_laut, _musikLaut) = (ton, musik);
        AudioStream Laden(string datei) => GD.Load<AudioStream>($"{ordner}ton/{datei}.wav");
        // mehrere Fassungen eines Tons: Godot nimmt nie zweimal dieselbe nacheinander und verstimmt jede ein wenig, sonst rattert es
        AudioStreamRandomizer Wechselnd(IEnumerable<string> dateien)
        {
            var r = new AudioStreamRandomizer { PlaybackMode = AudioStreamRandomizer.PlaybackModeEnum.RandomNoRepeats, RandomPitch = 1.07f, RandomVolumeOffsetDb = 1 };
            foreach (var d in dateien) { r.AddStream(-1, Laden(d)); }
            return r;
        }
        if (ton > 0)
        {
            RaumkanalBauen();
            foreach (var (art, (datei, _)) in Klaenge) { _toene[art.ToString()] = Wechselnd([datei]); }
            foreach (var (art, w) in zahlen.Waffen)
            {
                _toene["schwung " + art] = Wechselnd(w.Klang.Schwung.Select(d => "wacht/" + d));
                _toene["treffer " + art] = Wechselnd(w.Klang.Treffer.Select(d => "wacht/" + d));
            }
            _toene["panzer"] = Wechselnd(["wacht/klinge"]);
            foreach (var b in Enum.GetValues<WachtBoden>()) { _toene["schritt " + b] = Fuenffach("schritt_" + b); }
            foreach (var g in Enum.GetValues<WachtGewicht>()) { _toene["ruestung " + g] = Fuenffach("ruestung_" + g); }
            for (var i = 0; i < _spieler.Length; i++) { AddChild(_spieler[i] = new AudioStreamPlayer { Bus = Raumkanal }); }
        }
        if (musik <= 0) { return; }
        foreach (var name in WachtKlang.Stimmungen)
        {
            var s = (AudioStreamWav)Laden("wacht/stimmung_" + name);
            s.LoopMode = AudioStreamWav.LoopModeEnum.Forward;
            s.LoopEnd = (int)(s.GetLength() * s.MixRate);
            AddChild(_stimmungen[name] = new AudioStreamPlayer { Stream = s, VolumeLinear = 0 });
        }

        AudioStreamRandomizer Fuenffach(string name) => Wechselnd(Enumerable.Range(1, 5).Select(n => $"wacht/{name.ToLowerInvariant()}_{n}"));
    }

    private void RaumkanalBauen()
    {
        AudioServer.AddBus();
        var nr = AudioServer.BusCount - 1;
        AudioServer.SetBusName(nr, Raumkanal);
        AudioServer.SetBusSend(nr, AudioServer.GetBusIndex(ArkadeTon.Kanal) >= 0 ? ArkadeTon.Kanal : "Master");
        AudioServer.AddBusEffect(nr, _hall = new AudioEffectReverb { Dry = 1, Hipass = 0.15f, PredelayMsec = 30 });
    }

    /// <summary>Stimmung des Raums; die alte blendet aus, waehrend die neue einblendet.</summary>
    public void Stimmung(string name)
    {
        if (name == Liegt) { return; }
        Liegt = name;
        if (_hall is { } h && name != "wachfeuer") { (h.RoomSize, h.Wet, h.Damping) = Nachhall(name); }
    }

    public override void _Process(double delta)
    {
        _seitStart += (float)delta;
        foreach (var (name, s) in _stimmungen)
        {
            var soll = name == Liegt ? _musikLaut * MathF.Min(1, _seitStart / Einblenden) * (_leise ? 0.45f : 1) : 0;
            if (soll > 0 && !s.Playing) { s.Play(); }
            s.VolumeLinear = Mathf.MoveToward(s.VolumeLinear, soll, (float)delta * 0.5f);
            if (soll <= 0 && s.VolumeLinear <= 0 && s.Playing) { s.Stop(); }
        }
    }

    /// <param name="waffe">Waffenart in der Hand: sie bestimmt Schwung und Treffer.</param>
    /// <param name="panzer">Der Treffer geht auf einen Boss: Glocke, Ruestung oder Schein klingen mit.</param>
    public void Ereignis(in WachtEreignis e, string waffe, bool panzer)
    {
        if (e.Art == WachtArt.Schlag) { Spielen("schwung " + waffe, SchwungLaut); }
        else if (e.Art == WachtArt.Treffer)
        {
            Spielen("treffer " + waffe, TrefferLaut);
            if (panzer) { Spielen("panzer", PanzerLaut); }
        }
        else if (Klaenge.TryGetValue(e.Art, out var k)) { Spielen(e.Art.ToString(), k.Laut); }
    }

    /// <summary>Ein Fuss setzt auf: der Boden klingt und darueber leise die Ruestung.</summary>
    public void Schritt(WachtBoden boden, WachtGewicht last)
    {
        Spielen("schritt " + boden, SchrittLaut);
        Spielen("ruestung " + last, RuestungLaut(last));
    }

    private void Spielen(string name, float laut)
    {
        // derselbe Ton hoechstens alle 45 ms, sonst uebersteuert ein Seelenhieb durch viele Gegner
        var jetzt = Time.GetTicksMsec();
        if (_zuletzt.TryGetValue(name, out var z) && jetzt - z < 45) { return; }
        _zuletzt[name] = jetzt;
        Gespielt?.Invoke(name, laut);
        if (_laut <= 0) { return; }
        var s = _spieler[_naechster];
        _naechster = (_naechster + 1) % _spieler.Length;
        s.Stream = _toene[name];
        s.VolumeLinear = _laut * laut;
        s.Play();
    }

    public void Leise(bool leise) => _leise = leise;

    /// <summary>Alles beenden und warten, bis Godots Tonausgabe die Wiedergaben freigegeben hat (sie laeuft in einem eigenen Strang).</summary>
    public async Task Verstummen()
    {
        Aus();
        var bis = Time.GetTicksMsec() + 150;
        while (Time.GetTicksMsec() < bis) { await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); }
    }

    /// <summary>Dasselbe, wenn das Programm mit dem laufenden Bild endet.</summary>
    public void SofortVerstummen() { Aus(); OS.DelayMsec(150); }

    private void Aus()
    {
        (_laut, _musikLaut) = (0, 0);
        SetProcess(false);
        foreach (var s in _spieler.Concat(_stimmungen.Values)) { s?.Stop(); }
    }

    public override void _ExitTree()
    {
        if (AudioServer.GetBusIndex(Raumkanal) is > 0 and var nr) { AudioServer.RemoveBus(nr); }
    }
}
