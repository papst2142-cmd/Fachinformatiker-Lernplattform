using Lernplattform.GodotEngine;

namespace Lernplattform.GodotSpiel;

/// <summary>
/// A 1.67.8 (Weisung GU-45bo Punkt 2, Meldung GU-95 Befund B3): GPU-Zeit unter OpenGL ES (<see cref="GpuUhrGl"/>). Am Handy (Android, OpenGL)
/// misst Godot keine GPU-Zeit; dort ersetzt die eigene Uhr fuer die Messung der Durchsicht (DurchWege) die 0 von Godot. Am PC misst Godot
/// selbst; mit <c>--gpu-uhr-gl</c> laeuft die eigene Uhr daneben (Gegenprobe: beide Mittel im Bericht). <c>--ohne-gpu-uhr</c> schaltet sie ab
/// (Messung "nie langsamer": Bildzeit mit und ohne Uhr).
/// </summary>
public partial class Haupt
{
    private GpuUhrGl? _gpuUhr;
    private double _gpuGodotSumme, _gpuUhrSumme;
    private long _gpuBeideBilder;

    /// <summary>Gegenprobe: Haeufigkeit beider Zahlen in Schritten von 0,1 ms bis 1000 ms (fuer die Mitte; Mittel allein kippt durch
    /// einzelne Ladebilder), einmal angelegt.</summary>
    private long[]? _gpuGodotFach, _gpuUhrFach;

    /// <summary>Einmal in _Ready: Uhr anlegen und an Godots Signale haengen (nur Android oder Schalter), beim Verlassen loesen.</summary>
    private void GpuUhrStarten()
    {
        if (_gpuUhr is not null || Arg("--ohne-gpu-uhr") || !(OperatingSystem.IsAndroid() || Arg("--gpu-uhr-gl")))
        {
            return;
        }
        _gpuUhr = new GpuUhrGl();
        _gpuUhr.Anschliessen();
        TreeExiting += () => _gpuUhr?.Loesen();
    }

    /// <summary>GPU-Zeit fuer die Messung: Godots Zahl, wo Godot misst; sonst die eigene Uhr (0 ohne beide).</summary>
    private double GpuFuerMessung(double godotGpu)
    {
        if (_gpuUhr is not { Aktiv: true, LetzteMs: > 0 } u)
        {
            return godotGpu;
        }
        if (godotGpu > 0)
        {
            _gpuGodotSumme += godotGpu;
            _gpuUhrSumme += u.LetzteMs;
            _gpuBeideBilder++;
            (_gpuGodotFach ??= new long[10_001])[(int)Math.Min(Math.Round(godotGpu * 10), 10_000)]++;
            (_gpuUhrFach ??= new long[10_001])[(int)Math.Min(Math.Round(u.LetzteMs * 10), 10_000)]++;
            return godotGpu;
        }
        return u.LetzteMs;
    }

    /// <summary>Zeile fuer den Bericht (leer ohne Uhr); bei der Gegenprobe am PC mit beiden Mitteln.</summary>
    private string GpuUhrZeile() => _gpuUhr is null
        ? ""
        : _gpuUhr.Zeile() + (_gpuBeideBilder > 0
            ? string.Create(System.Globalization.CultureInfo.InvariantCulture, $"; Gegenprobe {_gpuBeideBilder} Bilder: Godot Mitte {Mitte(_gpuGodotFach!, _gpuBeideBilder):0.0} ms Mittel {_gpuGodotSumme / _gpuBeideBilder:0.00} ms, eigene Uhr Mitte {Mitte(_gpuUhrFach!, _gpuBeideBilder):0.0} ms Mittel {_gpuUhrSumme / _gpuBeideBilder:0.00} ms (eigene Uhr misst das ganze Bild mit Oberflaeche und Abgabe, Godot nur das 3D-Bild)")
            : "");

    private static double Mitte(long[] fach, long n)
    {
        long summe = 0;
        for (var i = 0; i < fach.Length; i++)
        {
            summe += fach[i];
            if (summe * 2 >= n)
            {
                return i / 10.0;
            }
        }
        return 1000;
    }
}
