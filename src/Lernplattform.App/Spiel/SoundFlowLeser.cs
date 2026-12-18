using Lernplattform.Core.Spiel.Ton;
using SoundFlow.Abstracts;
using SoundFlow.Backends.MiniAudio;
using SoundFlow.Interfaces;
using SoundFlow.Structs;

namespace Lernplattform.Spiel;

/// <summary>
/// Eigene Lieder als MP3 oder FLAC lesen: miniaudio in SoundFlow 1.4.1 (Phase 8 W8). Dieselbe Datei steckt in der App
/// (<see cref="SoundFlowAusgabe"/>, Decoder des offenen Geraets) und im Godot-Teil (Umstieg Godot, Weisung GU-11 Punkt 2,
/// Compile Include in <c>Lernplattform.Godot.csproj</c>): dort ohne Geraet, nur ein Decoder-Kontext, den Godot spielt selbst ab.
/// </summary>
public static class SoundFlowLeser
{
    private static readonly Lock Sperre = new();
    private static MiniAudioEngine? _nurLesen;

    /// <summary>Strom aus einem miniaudio-Decoder der <paramref name="engine"/>; der Strom besitzt <paramref name="stream"/>.</summary>
    public static ITonStrom Oeffnen(AudioEngine engine, Stream stream)
    {
        try
        {
            return new Strom(engine.CreateDecoder(stream, out var format, null), format, stream);
        }
        catch
        {
            stream.Dispose();
            throw;
        }
    }

    /// <summary>
    /// Godot-Teil: MP3 und FLAC ueber eine eigene <see cref="MiniAudioEngine"/> ohne Ausgabegeraet lesen. Die Engine entsteht beim
    /// ersten Lied (fehlt die Bibliothek, wirft das Lesen; der Aufrufer ueberspringt das Lied wie jede unlesbare Datei).
    /// </summary>
    public static void OhneGeraetAnmelden() => Tondekoder.Weitere = (stream, _) => Oeffnen(NurLesen(), stream);

    private static MiniAudioEngine NurLesen()
    {
        lock (Sperre)
        {
            return _nurLesen ??= new MiniAudioEngine();
        }
    }

    /// <summary>Strom aus einem miniaudio-Decoder (eigene Lieder als MP3 oder FLAC).</summary>
    private sealed class Strom(ISoundDecoder decoder, AudioFormat format, Stream stream) : ITonStrom
    {
        public int Rate => format.SampleRate;

        public int Kanaele => Math.Max(1, format.Channels);

        public int Lesen(float[] puffer, int anzahl) => decoder.Decode(puffer.AsSpan(0, anzahl - (anzahl % Kanaele)));

        public void Dispose()
        {
            decoder.Dispose();
            stream.Dispose();
        }
    }
}
