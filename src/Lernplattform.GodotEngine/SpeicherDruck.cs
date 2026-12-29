using System;
using System.Runtime.CompilerServices;
using System.Threading;

namespace Lernplattform.GodotEngine;

/// <summary>
/// Messhilfe der Belegprobe zu Weisung EE-W35 Punkt 4 (Felder an <c>AddSurfaceFromArrays</c>): mit <c>LERNPLATTFORM_GC_DRUCK=1</c> raeumt ein eigener Strang
/// ohne Pause die juengsten Objekte auf (<c>GC.Collect(0)</c> und Finalisierer; dort liegen die kurzlebigen Felder). Das macht selten, was ein echter Lauf zufaellig tut: die Speicherbereinigung
/// laeuft, waehrend Godot gerade ein Feld liest, das C# nicht mehr festhaelt. Ohne den Schalter passiert nichts (kein Strang, keine Kosten).
/// </summary>
public static class SpeicherDruck
{
    public static bool An { get; private set; }

#pragma warning disable CA2255 // Modul-Start ist hier gewollt: der Druck muss vor dem ersten Netz da sein
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Starten()
    {
        if (Environment.GetEnvironmentVariable("LERNPLATTFORM_GC_DRUCK") != "1")
        {
            return;
        }
        An = true;
        Console.WriteLine("GCDRUCK an");
        new Thread(() =>
        {
            while (true)
            {
                GC.Collect(0);
                GC.WaitForPendingFinalizers();
            }
        }) { IsBackground = true, Name = "GC-Druck" }.Start();
    }
}
