using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Lernplattform.GodotTeil.Arkade.Wacht;

namespace Lernplattform.GodotSpiel.Arkade.Wacht;

/// <summary>Toene der Laternenwacht (selbst gerechnet, <c>werkzeug/</c>). Der Anfang ist leise: Wind und Klang blenden langsam ein, kein Schlag auf den Start.</summary>
public sealed partial class WachtTon : Node
{
    private const float Einblenden = 4;

    /// <summary>Ton und Lautstaerke je Ereignis.</summary>
    private static readonly Dictionary<WachtArt, (string Datei, float Laut)> Klaenge = new()
    {
        [WachtArt.Schlag] = ("wacht/schwung", 0.55f), [WachtArt.Treffer] = ("wacht/klinge", 0.9f), [WachtArt.Zerfallen] = ("zerfallen", 0.75f), [WachtArt.HeldGetroffen] = ("held_getroffen", 1f),
        [WachtArt.HeldGefallen] = ("verloren", 0.8f), [WachtArt.Seele] = ("seele", 0.65f), [WachtArt.Seelenhieb] = ("wacht/seelenhieb", 1f), [WachtArt.Eisenhaut] = ("wacht/eisenhaut", 0.8f),
        [WachtArt.Geheilt] = ("laterne", 0.85f), [WachtArt.Ausgewichen] = ("ausweichen", 0.6f), [WachtArt.ZuWenigSeelen] = ("geht_nicht", 0.6f), [WachtArt.Nachschub] = ("wacht/tor", 0.7f), [WachtArt.Bemerkt] = ("wacht/fauchen", 0.6f),
        [WachtArt.BossHolt] = ("wacht/fauchen", 0.75f), [WachtArt.BossSchlag] = ("welle", 0.85f), [WachtArt.BossRuf] = ("wacht/tor", 0.85f), [WachtArt.BossLandet] = ("treffer", 0.9f),
    };

    private readonly Dictionary<WachtArt, AudioStream> _toene = [];
    private readonly Dictionary<WachtArt, ulong> _zuletzt = [];
    private readonly AudioStreamPlayer[] _spieler = new AudioStreamPlayer[10];
    private readonly Random _w = new(3);
    private AudioStreamPlayer? _musik;
    private float _laut, _musikLaut, _seitStart;
    private bool _leise = true;
    private int _naechster;

    public void Beginnen(string ordner, float ton, float musik)
    {
        (_laut, _musikLaut) = (ton, musik * 0.5f);
        if (ton > 0)
        {
            foreach (var (art, (datei, _)) in Klaenge) { _toene[art] = GD.Load<AudioStream>($"{ordner}ton/{datei}.wav"); }
            for (var i = 0; i < _spieler.Length; i++) { AddChild(_spieler[i] = new AudioStreamPlayer()); }
        }
        if (musik <= 0) { return; }
        var s = GD.Load<AudioStreamWav>(ordner + "ton/hintergrund.wav");
        s.LoopMode = AudioStreamWav.LoopModeEnum.Forward;
        s.LoopEnd = (int)(s.GetLength() * s.MixRate);
        AddChild(_musik = new AudioStreamPlayer { Stream = s, VolumeDb = -60 });
        _musik.Play();
    }

    public override void _Process(double delta)
    {
        if (_musik is null) { return; }
        _seitStart += (float)delta;
        var soll = _musikLaut * MathF.Min(1, _seitStart / Einblenden) * (_leise ? 0.45f : 1);
        _musik.VolumeLinear = Mathf.MoveToward(_musik.VolumeLinear, soll, (float)delta * 0.5f);
    }

    public void Ereignis(in WachtEreignis e)
    {
        // derselbe Ton hoechstens alle 45 ms, sonst uebersteuert ein Seelenhieb durch viele Gegner
        var jetzt = Time.GetTicksMsec();
        if (_laut <= 0 || !_toene.TryGetValue(e.Art, out var ton) || (_zuletzt.TryGetValue(e.Art, out var z) && jetzt - z < 45)) { return; }
        _zuletzt[e.Art] = jetzt;
        var s = _spieler[_naechster];
        _naechster = (_naechster + 1) % _spieler.Length;
        s.Stream = ton;
        s.VolumeLinear = _laut * Klaenge[e.Art].Laut;
        s.PitchScale = 0.93f + (_w.NextSingle() * 0.14f);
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
        _laut = 0;
        foreach (var s in _spieler.Append(_musik)) { s?.Stop(); }
    }
}
