using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace Lernplattform.GodotSpiel.Arkade.Rpg;

/// <summary>Toene des Pakets (selbst erzeugt): bis zu zehn Geraeusche zugleich, dazu die leise Schleife im Hintergrund.</summary>
public sealed partial class RpgTon : Node
{
    private readonly Dictionary<string, AudioStream> _toene = new(StringComparer.Ordinal);
    private readonly Dictionary<string, ulong> _zuletzt = new(StringComparer.Ordinal);
    private readonly AudioStreamPlayer[] _spieler = new AudioStreamPlayer[10];
    private readonly Random _w = new(3);
    private AudioStreamPlayer? _musik;
    private int _naechster;
    private float _laut;

    private static readonly string[] Namen = ["funke", "treffer", "held_getroffen", "zerfallen", "seele", "seele_gefressen", "krieger", "laterne", "geht_nicht", "ausweichen", "welle", "gewonnen", "verloren"];

    public void Beginnen(string ordner, float ton, float musik)
    {
        _laut = ton;
        if (ton > 0)
        {
            foreach (var n in Namen) { _toene[n] = GD.Load<AudioStream>(Path.Combine(ordner, "ton", n + ".wav")); }
            for (var i = 0; i < _spieler.Length; i++) { AddChild(_spieler[i] = new AudioStreamPlayer()); }
        }
        if (musik > 0)
        {
            var s = GD.Load<AudioStreamWav>(Path.Combine(ordner, "ton", "hintergrund.wav"));
            s.LoopMode = AudioStreamWav.LoopModeEnum.Forward;
            s.LoopEnd = (int)(s.GetLength() * s.MixRate);
            AddChild(_musik = new AudioStreamPlayer { Stream = s, VolumeDb = Mathf.LinearToDb(musik * 0.5f) });
            _musik.Play();
        }
    }

    public void Spielen(string name, float laut = 1f)
    {
        // derselbe Ton hoechstens alle 45 ms, sonst uebersteuert ein voller Raum
        var jetzt = Time.GetTicksMsec();
        if (_laut <= 0 || (_zuletzt.TryGetValue(name, out var z) && jetzt - z < 45)) { return; }
        _zuletzt[name] = jetzt;
        var s = _spieler[_naechster];
        _naechster = (_naechster + 1) % _spieler.Length;
        s.Stream = _toene[name];
        s.VolumeDb = Mathf.LinearToDb(_laut * laut);
        s.PitchScale = 0.94f + (_w.NextSingle() * 0.12f);
        s.Play();
    }

    /// <summary>
    /// Alle Toene beenden und warten, bis Godots Tonausgabe die laufenden Wiedergaben wirklich freigegeben hat (sie tut das erst in
    /// ihrem eigenen Takt, alle paar hundertstel Sekunden). Endet das Programm vorher, bleibt der Hintergrundton belegt.
    /// </summary>
    public async Task Verstummen()
    {
        _laut = 0;   // ab jetzt beginnt auch kein neuer Ton mehr
        foreach (var s in _spieler.Append(_musik)) { s?.Stop(); }
        var bis = Time.GetTicksMsec() + 150;
        while (Time.GetTicksMsec() < bis) { await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); }
    }

    /// <summary>Dasselbe, wenn das Programm mit dem laufenden Bild endet: Die Tonausgabe laeuft in einem eigenen Strang weiter, Godot raeumt am Ende dieses Bildes auf.</summary>
    public void SofortVerstummen()
    {
        _laut = 0;
        foreach (var s in _spieler.Append(_musik)) { s?.Stop(); }
        OS.DelayMsec(150);
    }

    public void MusikLeise(bool leise)
    {
        if (_musik is not null) { _musik.StreamPaused = leise; }
    }
}
