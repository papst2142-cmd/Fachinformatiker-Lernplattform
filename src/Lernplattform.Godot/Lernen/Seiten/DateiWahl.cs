using Godot;

namespace Lernplattform.GodotLernen.Seiten;

/// <summary>
/// U4 (EE-W33): Dateiwahl wie StorageProvider der App (OpenFilePickerAsync, SaveFilePickerAsync) ueber Godots FileDialog: mit
/// <c>UseNativeDialog</c> nimmt Godot den Dialog des Systems (Windows, Mac, Linux ueber das Portal, Android ueber die
/// Dokumentenwahl), sonst seinen eigenen. Am Handy liefert die Wahl einen <c>content://</c>-Pfad, den nur Godots
/// <see cref="Godot.FileAccess"/> oeffnet; darum lesen und schreiben <see cref="Lesen"/> und <see cref="Schreiben"/> ueber ihn.
/// </summary>
internal static class DateiWahl
{
    /// <summary>Datei zum Lesen waehlen; null bei Abbruch. Filter wie Godot: "Muster;Name".</summary>
    public static Task<string?> OeffnenAsync(Node wirt, string titel, IReadOnlyList<string> filter) =>
        ZeigenAsync(wirt, titel, FileDialog.FileModeEnum.OpenFile, filter, null);

    /// <summary>Ort zum Speichern waehlen (Vorschlag als Dateiname); null bei Abbruch.</summary>
    public static Task<string?> SpeichernAsync(Node wirt, string titel, string vorschlag, IReadOnlyList<string> filter) =>
        ZeigenAsync(wirt, titel, FileDialog.FileModeEnum.SaveFile, filter, vorschlag);

    private static Task<string?> ZeigenAsync(Node wirt, string titel, FileDialog.FileModeEnum art, IReadOnlyList<string> filter, string? vorschlag)
    {
        var fertig = new TaskCompletionSource<string?>();
        var dialog = new FileDialog
        {
            Title = titel, FileMode = art, Access = FileDialog.AccessEnum.Filesystem, UseNativeDialog = true, Filters = [.. filter],
        };
        if (vorschlag is not null)
        {
            dialog.CurrentFile = vorschlag;
        }
        void Ende(string? pfad)
        {
            fertig.TrySetResult(pfad);
            dialog.QueueFree();
        }
        dialog.FileSelected += pfad => Ende(pfad);
        dialog.Canceled += () => Ende(null);
        wirt.GetTree().Root.AddChild(dialog);
        dialog.PopupCentered(new Vector2I(720, 480));
        return fertig.Task;
    }

    /// <summary>Ganze Datei lesen (auch <c>content://</c>).</summary>
    public static byte[] Lesen(string pfad)
    {
        using var datei = Godot.FileAccess.Open(pfad, Godot.FileAccess.ModeFlags.Read) ?? throw new IOException("nicht lesbar");
        return datei.GetBuffer((long)datei.GetLength());
    }

    /// <summary>Ganze Datei schreiben (auch <c>content://</c>).</summary>
    public static void Schreiben(string pfad, byte[] bytes)
    {
        using var datei = Godot.FileAccess.Open(pfad, Godot.FileAccess.ModeFlags.Write) ?? throw new IOException("nicht schreibbar");
        datei.StoreBuffer(bytes);
        datei.Flush();
        if (datei.GetError() != Error.Ok)
        {
            throw new IOException("nicht geschrieben");
        }
    }

    /// <summary>Lokaler Pfad (nicht am Handy, kein <c>content://</c>): dort schreibt der Kern selbst atomar.</summary>
    public static bool Lokal(string pfad) => !OperatingSystem.IsAndroid() && !pfad.Contains("://", StringComparison.Ordinal);

    /// <summary>Strom zum Schreiben, der beim Schliessen ueber Godot an den Pfad schreibt (fuer Ruecksicherung.SpeichernUeberAsync).</summary>
    public static Stream Schreibstrom(string pfad) => new GodotSchreibstrom(pfad);

    private sealed class GodotSchreibstrom(string pfad) : MemoryStream
    {
        private bool _fertig;

        protected override void Dispose(bool disposing)
        {
            if (disposing && !_fertig)
            {
                _fertig = true;
                Schreiben(pfad, ToArray());
            }
            base.Dispose(disposing);
        }

        public override async ValueTask DisposeAsync()
        {
            if (!_fertig)
            {
                _fertig = true;
                var bytes = ToArray();
                await Task.Run(() => Schreiben(pfad, bytes));
            }
            await base.DisposeAsync();
        }
    }
}
