// A 1.65.0 (B2P-44 Baustein 3, Fund beim Grundbau 15.12.2026): zwei volle Baeue derselben Quelle gaben in 18 von 26 glb-Dateien
// verschiedene Bytes, obwohl Netze, Gewichte und Bericht gleich waren. Ursache: der glTF-Schreiber von Godot laesst die
// Fuell-Bytes zwischen den Datenbloecken (Ausrichtung auf 4 Bytes) ungesetzt, dort steht zufaelliger Speicherinhalt. Darum setzt der
// Bau nach dem Schreiben jedes Fuell-Byte im Binaerteil, das zu keinem Datenblock (bufferView) gehoert, auf 0. Der Inhalt bleibt
// gleich; erst so kann man einen Teilbau Byte fuer Byte mit dem vollen Bau vergleichen (FigurTeilbau-Abnahme).
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace Lernplattform.GodotSpiel.Figuren;

public static class FigurGlbFuellung
{
    /// <summary>Fuell-Bytes des Binaerteils einer glb-Datei auf 0 setzen; gibt die Zahl der geaenderten Bytes zurueck.</summary>
    public static int Nullen(string datei)
    {
        var b = File.ReadAllBytes(datei);
        if (b.Length < 20 || BitConverter.ToUInt32(b, 0) != 0x46546C67) { throw new InvalidDataException($"keine glb: {datei}"); }
        var jsonLaenge = (int)BitConverter.ToUInt32(b, 12);
        var binStart = 20 + jsonLaenge + 8;
        if (binStart > b.Length) { return 0; }
        var binLaenge = (int)BitConverter.ToUInt32(b, 20 + jsonLaenge);
        var belegt = new bool[binLaenge];
        using (var j = JsonDocument.Parse(new ReadOnlyMemory<byte>(b, 20, jsonLaenge)))
        {
            if (j.RootElement.TryGetProperty("bufferViews", out var views))
            {
                foreach (var v in views.EnumerateArray())
                {
                    var von = v.TryGetProperty("byteOffset", out var o) ? o.GetInt32() : 0;
                    var lang = v.GetProperty("byteLength").GetInt32();
                    for (var i = von; i < von + lang && i < binLaenge; i++) { belegt[i] = true; }
                }
            }
        }
        var geaendert = 0;
        for (var i = 0; i < binLaenge && binStart + i < b.Length; i++)
        {
            if (!belegt[i] && b[binStart + i] != 0) { b[binStart + i] = 0; geaendert++; }
        }
        if (geaendert > 0) { File.WriteAllBytes(datei, b); }
        return geaendert;
    }
}
