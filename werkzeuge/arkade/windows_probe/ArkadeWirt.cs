// Platzhalter fuer ArkadeWirt.exe in startprobe.ps1: schreibt, wann er lief, auf Wunsch Godots Zeile beim Tonausfall, und wartet kurz.
using System;
using System.IO;
using System.Threading;

static class Platzhalter
{
    static int Main(string[] args)
    {
        var jetzt = DateTime.UtcNow.Ticks;
        var i = Array.IndexOf(args, "--log-file");
        if (i < 0) { Thread.Sleep(600000); return 0; }
        File.AppendAllText(Environment.GetEnvironmentVariable("PROBE_ZEITEN"), jetzt + Environment.NewLine);
        var text = Environment.GetEnvironmentVariable("PROBE_TONAUSFALL") == "ja" ? "WARNING: All audio drivers failed, falling back to the dummy driver." : "Ton WASAPI";
        File.WriteAllText(args[i + 1], text + Environment.NewLine + string.Join("|", args));
        Thread.Sleep(int.Parse(Environment.GetEnvironmentVariable("PROBE_WARTEN") ?? "0"));
        return int.Parse(Environment.GetEnvironmentVariable("PROBE_ENDE") ?? "0");
    }
}
