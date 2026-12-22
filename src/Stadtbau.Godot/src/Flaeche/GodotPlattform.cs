using Godot;
using Lernplattform.Core.Diagnose;
using B = Stadtbau.Bausteine;

namespace Stadtbau.GodotWerkzeug.Flaeche;

/// <summary>Dateiauswahl, Browser, Zwischenablage und Bildschirmangaben ueber Godot.</summary>
internal sealed class GodotPlattform : B.IPlattform
{
    public Task<bool> OeffnenAsync(Uri adresse) => Task.FromResult(OS.ShellOpen(adresse.AbsoluteUri) == Error.Ok);

    private static Task<string?> WaehlenAsync(string titel, string vorschlag, B.Dateiart art, DisplayServer.FileDialogMode weise)
    {
        var fertig = new TaskCompletionSource<string?>();
        var filter = string.Join(",", art.Muster) + ";" + art.Name;
        var ordner = OS.GetSystemDir(OS.SystemDir.Documents);
        var fehler = DisplayServer.FileDialogShow(titel, ordner, vorschlag, false, weise, [filter], Callable.From((bool ja, string[] pfade, int _) =>
            fertig.TrySetResult(ja && pfade.Length > 0 ? pfade[0] : null)));
        if (fehler != Error.Ok)
        {
            fertig.TrySetException(new IOException("Dateiauswahl: " + fehler));
        }
        return fertig.Task;
    }

    public async Task<(string Name, Stream Inhalt)?> DateiOeffnenAsync(string titel, B.Dateiart art)
    {
        if (await WaehlenAsync(titel, "", art, DisplayServer.FileDialogMode.OpenFile) is not { } pfad)
        {
            return null;
        }
        using var datei = Godot.FileAccess.Open(pfad, Godot.FileAccess.ModeFlags.Read) ?? throw new IOException("Datei öffnen: " + Godot.FileAccess.GetOpenError());
        return (Path.GetFileName(Uri.UnescapeDataString(pfad)), new MemoryStream(datei.GetBuffer((long)datei.GetLength())));
    }

    public async Task<string?> DateiSpeichernAsync(string titel, string vorschlag, B.Dateiart art, byte[] inhalt)
    {
        if (await WaehlenAsync(titel, vorschlag, art, DisplayServer.FileDialogMode.SaveFile) is not { } pfad)
        {
            return null;
        }
        using var datei = Godot.FileAccess.Open(pfad, Godot.FileAccess.ModeFlags.Write) ?? throw new IOException("Datei schreiben: " + Godot.FileAccess.GetOpenError());
        if (!datei.StoreBuffer(inhalt))
        {
            throw new IOException("Datei schreiben: " + datei.GetError());
        }
        return Path.GetFileName(Uri.UnescapeDataString(pfad));
    }

    public string? BildschirmText(B.Wurzel fenster)
    {
        var i = DisplayServer.WindowGetCurrentScreen();
        var g = DisplayServer.ScreenGetSize(i);
        return Hardware.BildschirmPcText(g.X, g.Y, fenster.RenderScaling, Math.Max(0, DisplayServer.ScreenGetRefreshRate(i)), DisplayServer.GetScreenCount());
    }

    public void Kopieren(string text) => DisplayServer.ClipboardSet(text);

    public void Systemleisten(bool sichtbar) =>
        DisplayServer.WindowSetMode(sichtbar ? DisplayServer.WindowMode.Maximized : DisplayServer.WindowMode.Fullscreen);
}
