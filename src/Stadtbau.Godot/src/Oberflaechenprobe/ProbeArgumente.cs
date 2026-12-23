using Godot;

namespace Stadtbau.GodotWerkzeug.Oberflaechenprobe;

/// <summary>
/// Weisung EE-W1 (Oberflaechen-Probe, Android-Emulator): Godot 4.8 entfernt im exportierten Start-Activity den Intent-Zusatz
/// <c>command_line_params</c> (GodotActivity.sanitizeLaunchIntent, shouldSanitizeLaunchIntent = true; Lauf 5 der Probe: "Launch intent
/// ... with parameters []"). Die Probe liest ihre Schalter darum nur dann, wenn die Befehlszeile leer ist, auf Android aus dem
/// Zusatz <c>ee_args</c> (Komma-Liste) ueber Godots eigene Bruecke <c>AndroidRuntime</c> (getActivity().getIntent()). Ohne diesen
/// Zusatz bleibt alles wie bisher (leere Liste). Am PC immer nur die Befehlszeile.
/// </summary>
internal static class ProbeArgumente
{
    public static string[] Lesen()
    {
        var args = OS.GetCmdlineUserArgs();
        if (args.Length > 0 || OS.GetName() != "Android" || !Engine.HasSingleton("AndroidRuntime"))
        {
            return args;
        }
        var aktivitaet = Engine.GetSingleton("AndroidRuntime").Call("getActivity").AsGodotObject();
        var absicht = aktivitaet?.Call("getIntent").AsGodotObject();
        var text = absicht?.Call("getStringExtra", "ee_args").AsString();
        return string.IsNullOrEmpty(text) ? args : text.Split(',');
    }
}
