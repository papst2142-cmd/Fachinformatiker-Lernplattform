namespace Lernplattform.Tests;

/// <summary>
/// Ein Ton mit Schleife endet bei „Lichtleiter“ am letzten gueltigen Abtastwert (Anzahl - 1), wie Godots eigener Importer. Mit „Anzahl“ las Godot bei jedem
/// Durchlauf einen Wert hinter dem Ende des Speichers (Fund des Speicherpruefers AddressSanitizer, Weisung ARK-126: heap-buffer-overflow in
/// AudioStreamPlaybackWAV::decode_samples).
/// </summary>
public sealed class ArkadeLichtleiterSchleifeTests
{
    private static string Bau(string datei) => File.ReadAllText(Path.Combine(Pfade.Wurzel, "werkzeuge", "arkade_lichtleiter", "bau", datei));

    private static bool SchleifeZuLang(string text) =>
        text.Contains("LoopEnd = schleife ? zahl :", StringComparison.Ordinal) || text.Contains("0, s.Werte.Length)", StringComparison.Ordinal);

    [Fact]
    public void Schleifen_EndenAmLetztenWert()
    {
        var toene = Bau("Toene.cs");
        var musik = Bau("Musik.cs");
        Assert.Contains("LoopEnd = schleife ? zahl - 1 : 0", toene, StringComparison.Ordinal);
        Assert.Contains("0, s.Werte.Length - 1)", musik, StringComparison.Ordinal);
        Assert.False(SchleifeZuLang(toene));
        Assert.False(SchleifeZuLang(musik));
    }

    /// <summary>Gegenprobe: die alten Zeilen fallen auf.</summary>
    [Theory]
    [InlineData("            LoopMode = x, LoopEnd = schleife ? zahl : 0,", true)]
    [InlineData("        (ton.LoopMode, ton.LoopBegin, ton.LoopEnd) = (AudioStreamWav.LoopModeEnum.Forward, 0, s.Werte.Length);", true)]
    [InlineData("            LoopMode = x, LoopEnd = schleife ? zahl - 1 : 0,", false)]
    [InlineData("        (ton.LoopMode, ton.LoopBegin, ton.LoopEnd) = (AudioStreamWav.LoopModeEnum.Forward, 0, s.Werte.Length - 1);", false)]
    public void Gegenprobe(string zeile, bool faellt) => Assert.Equal(faellt, SchleifeZuLang(zeile));
}
