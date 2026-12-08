using System.Globalization;
using System.Text;
using Godot;

namespace GodotProbe;

/// <summary>
/// Wechselprobe (Weisung GP-03): das Spiel laeuft als eigener Prozess, das Menue startet es und bekommt es zurueck.
/// Mit dem Schalter <c>--wechselprobe</c> (Android: Intent-Zusatz vom Menue, PC: Startzeile vom Menue-Programm)
/// liest das Spiel die Uebergabe des Menues (Lernstand-Auszug), schreibt beim ersten Stadtbild Zeitmarken
/// und einen Spielstand-Auszug zurueck und beendet sich nach kurzer Zeit selbst (wie "Zurueck zum Menue").
/// Ein Schreiber je Datei: das Menue schreibt nur die Uebergabe, das Spiel nur die Rueckgabe.
/// </summary>
internal static class Wechsel
{
    /// <summary>Startzeit des Spiel-Prozesses (Betriebssystem), sonst die erste Nutzung.</summary>
    private static readonly long StartUnixMs = ProzessStart();
    private static long _readyUnixMs = -1, _bildUnixMs = -1;
    private static double _endeNachMs = -1;

    private static bool? _an;

    // GP-27: einmal pruefen (wird jedes Bild gefragt; vorher je Bild neue Argument-Felder)
    public static bool An => _an ??= Hat("--wechselprobe");

    private static bool Hat(string s) => OS.GetCmdlineArgs().Contains(s) || OS.GetCmdlineUserArgs().Contains(s);

    private static string Ordner()
    {
        var args = OS.GetCmdlineUserArgs().Concat(OS.GetCmdlineArgs()).ToArray();
        var i = Array.IndexOf(args, "--austausch");
        return i >= 0 && i + 1 < args.Length ? args[i + 1] : OS.GetUserDataDir();
    }

    private static long ProzessStart()
    {
        try
        {
            return new DateTimeOffset(System.Diagnostics.Process.GetCurrentProcess().StartTime.ToUniversalTime()).ToUnixTimeMilliseconds();
        }
        catch (Exception)
        {
            return (long)(Time.GetUnixTimeFromSystem() * 1000.0);
        }
    }

    private static long Jetzt() => (long)(Time.GetUnixTimeFromSystem() * 1000.0);

    private static string Prozessname()
    {
        try
        {
            return System.IO.File.Exists("/proc/self/cmdline")
                ? System.IO.File.ReadAllText("/proc/self/cmdline").Split('\0')[0]
                : System.Diagnostics.Process.GetCurrentProcess().ProcessName;
        }
        catch (Exception e)
        {
            return "unbekannt (" + e.GetType().Name + ")";
        }
    }

    public static void Bereit()
    {
        if (!An)
        {
            return;
        }
        _readyUnixMs = Jetzt();
        GD.Print(string.Create(CultureInfo.InvariantCulture,
            $"GPWECHSEL spiel_bereit pid={OS.GetProcessId()} prozess={Prozessname()} start_ms={StartUnixMs} bereit_ms={_readyUnixMs} ordner={Ordner()}"));
    }

    /// <summary>Beim ersten gezeichneten Stadtbild aufrufen; liefert true, wenn das Spiel jetzt enden soll.</summary>
    public static bool Bild(double uhrMs)
    {
        if (!An)
        {
            return false;
        }
        if (_bildUnixMs < 0)
        {
            _bildUnixMs = Jetzt();
            var ordner = Ordner();
            string uebergabe;
            try
            {
                uebergabe = System.IO.File.ReadAllText(System.IO.Path.Combine(ordner, "uebergabe.json")).Trim();
            }
            catch (Exception e)
            {
                uebergabe = "FEHLT (" + e.GetType().Name + ")";
            }
            var rueck = new StringBuilder();
            rueck.Append(CultureInfo.InvariantCulture, $"{{\"pid\":{OS.GetProcessId()},\"prozess\":\"{Prozessname()}\",");
            rueck.Append(CultureInfo.InvariantCulture, $"\"start_ms\":{StartUnixMs},\"bereit_ms\":{_readyUnixMs},\"erstes_bild_ms\":{_bildUnixMs},");
            rueck.Append(CultureInfo.InvariantCulture, $"\"renderer\":\"{RenderingServer.GetCurrentRenderingDriverName()}\",");
            rueck.Append("\"uebergabe_gelesen\":").Append(uebergabe.StartsWith('{') ? uebergabe : "\"" + uebergabe.Replace("\"", "'") + "\"");
            rueck.Append(",\"spielstand\":{\"muenzen_dazu\":3}}");
            try
            {
                var ziel = System.IO.Path.Combine(ordner, "rueckgabe.json");
                System.IO.File.WriteAllText(ziel + ".neu", rueck.ToString());
                System.IO.File.Move(ziel + ".neu", ziel, true);
            }
            catch (Exception e)
            {
                GD.PrintErr("GPWECHSEL rueckgabe_fehler " + e.Message);
            }
            GD.Print("GPWECHSEL spiel_erstes_bild " + rueck);
            _endeNachMs = uhrMs + 2000;
        }
        if (_endeNachMs > 0 && uhrMs >= _endeNachMs)
        {
            var ende = Jetzt();
            try
            {
                System.IO.File.WriteAllText(System.IO.Path.Combine(Ordner(), "ende.txt"), ende.ToString(CultureInfo.InvariantCulture));
            }
            catch (Exception e)
            {
                GD.PrintErr("GPWECHSEL ende_fehler " + e.Message);
            }
            GD.Print(string.Create(CultureInfo.InvariantCulture, $"GPWECHSEL spiel_ende ende_ms={ende}"));
            _endeNachMs = -1;
            return true;
        }
        return false;
    }
}
