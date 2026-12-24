// Messprobe GU-45bb: die App-Seite ("Wirt") laedt ein Arkade-Paket (.pck) zur Laufzeit und startet es.
// Aufruf: Godot --headless -- --fall <name> [--paket <pfad.pck>] [--sha <sha256>] [--szene <res://...>] [--dll <pfad>]
using Godot;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using File = System.IO.File;
using Path = System.IO.Path;
using FileInfo = System.IO.FileInfo;
using FileAccess = Godot.FileAccess;
using Environment = System.Environment;
using System.Security.Cryptography;
using System.Text.Json;

public partial class Wirt : Node
{
    public override void _Ready()
    {
        var a = Argumente();
        var e = new Dictionary<string, object?> { ["fall"] = a.GetValueOrDefault("fall", "?") };
        try { Pruefen(a, e); }
        catch (Exception x) { e["fehler"] = x.GetType().Name + ": " + x.Message; }
        e["arbeitsspeicher_mb"] = Math.Round(Environment.WorkingSet / 1048576.0, 1);
        e["godot_statisch_mb"] = Math.Round(OS.GetStaticMemoryUsage() / 1048576.0, 1);
        GD.Print("ERGEBNIS: " + JsonSerializer.Serialize(e));
        GetTree().Quit();
    }

    static Dictionary<string, string> Argumente()
    {
        var d = new Dictionary<string, string>();
        var l = OS.GetCmdlineUserArgs();
        for (int i = 0; i + 1 < l.Length; i += 2) d[l[i].TrimStart('-')] = l[i + 1];
        return d;
    }

    void Pruefen(Dictionary<string, string> a, Dictionary<string, object?> e)
    {
        e["marker_vorher"] = Marker();
        if (a.TryGetValue("dll", out var dll)) { DllFall(dll, a.GetValueOrDefault("alc", "default"), e); return; }
        var pfad = a.GetValueOrDefault("paket", "");
        if (pfad == "" || !File.Exists(pfad))
        {
            // Gegenprobe: ohne Paket fragt der Automat nach dem Download, nichts wird geladen, kein Absturz.
            e["anzeige"] = "Dieses Spiel ist noch nicht geladen. Jetzt herunterladen?";
            e["geladen"] = false;
            return;
        }
        e["paket_kb"] = Math.Round(new FileInfo(pfad).Length / 1024.0, 1);
        var uhr = Stopwatch.StartNew();
        if (a.TryGetValue("sha", out var soll))
        {
            var ist = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(pfad)));
            e["ms_pruefsumme"] = Math.Round(uhr.Elapsed.TotalMilliseconds, 2);
            if (ist != soll)
            {
                e["anzeige"] = "Das Spiel-Paket ist beschaedigt. Bitte neu herunterladen.";
                e["geladen"] = false;
                return;
            }
        }
        uhr.Restart();
        bool ersetzen = a.GetValueOrDefault("ersetzen", "nein") == "ja";
        bool ok = ProjectSettings.LoadResourcePack(pfad, ersetzen);
        e["ms_pack"] = Math.Round(uhr.Elapsed.TotalMilliseconds, 2);
        e["geladen"] = ok;
        if (a.TryGetValue("paket2", out var p2))
        {
            e["zweites_geladen"] = ProjectSettings.LoadResourcePack(p2, ersetzen);
        }
        e["marker_nachher"] = Marker();
        if (!ok) { e["anzeige"] = "Das Spiel-Paket ist beschaedigt. Bitte neu herunterladen."; return; }
        if (FileAccess.FileExists("res://paket.json")) e["paket_json"] = FileAccess.GetFileAsString("res://paket.json");
        var szene = a.GetValueOrDefault("szene", "");
        uhr.Restart();
        var ps = ResourceLoader.Load<PackedScene>(szene, null, ResourceLoader.CacheMode.Ignore);
        if (ps == null) { e["fehler"] = "Szene nicht ladbar: " + szene; return; }
        var knoten = ps.Instantiate();
        AddChild(knoten);
        e["ms_szene"] = Math.Round(uhr.Elapsed.TotalMilliseconds, 2);
        var skript = knoten.GetScript().As<Script>();
        e["skript"] = skript == null ? "keins" : skript.ResourcePath + " (" + skript.GetClass() + ")";
        if (!knoten.HasMethod("Spielen")) { e["fehler"] = "Knoten hat kein Spielen() - Skript nicht ausfuehrbar"; return; }
        uhr.Restart();
        e["ergebnis"] = knoten.Call("Spielen", 600).ToString();
        e["ms_spiel"] = Math.Round(uhr.Elapsed.TotalMilliseconds, 2);
    }

    static string Marker() => FileAccess.FileExists("res://marker.txt") ? FileAccess.GetFileAsString("res://marker.txt").Trim() : "-";

    static void DllFall(string dll, string alc, Dictionary<string, object?> e)
    {
        // Weg (a): Spielregeln als C#-DLL. Laedt die DLL in den laufenden .NET-Teil und ruft eine Regel auf.
        var uhr = Stopwatch.StartNew();
        var kontext = alc == "wirt" ? System.Runtime.Loader.AssemblyLoadContext.GetLoadContext(typeof(Wirt).Assembly)! : System.Runtime.Loader.AssemblyLoadContext.Default;
        e["kontext_wirt"] = System.Runtime.Loader.AssemblyLoadContext.GetLoadContext(typeof(Wirt).Assembly)?.Name;
        e["kontext_godotsharp"] = System.Runtime.Loader.AssemblyLoadContext.GetLoadContext(typeof(Node).Assembly)?.Name;
        var asm = kontext.LoadFromAssemblyPath(Path.GetFullPath(dll));
        var t = asm.GetType("Regeln.Spiel") ?? throw new Exception("Typ Regeln.Spiel fehlt");
        var r = t.GetMethod("Rechnen")!.Invoke(null, new object[] { 600 });
        e["ms_dll"] = Math.Round(uhr.Elapsed.TotalMilliseconds, 2);
        e["ergebnis"] = r?.ToString();
        // Kann ein Godot-Knoten-Skript aus der DLL kommen? Godot kennt nur Skripte der eigenen Assembly.
        var knotenTyp = asm.GetType("Regeln.KnotenAusDll");
        if (knotenTyp != null)
        {
            try
            {
                var n = (Node)Activator.CreateInstance(knotenTyp)!;
                e["knoten_aus_dll"] = n.GetType().FullName + ", Godot-Skript: " + (n.GetScript().VariantType == Variant.Type.Nil ? "keins" : "ja");
                n.Free();
            }
            catch (Exception x) { e["knoten_aus_dll"] = "Fehler: " + x.GetType().Name + ": " + x.Message; }
        }
    }
}
