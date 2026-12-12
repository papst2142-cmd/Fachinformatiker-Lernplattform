namespace Lernplattform.Tests;

/// <summary>
/// A 1.60.0 (Weisungen P12-888/889): die Grenze von hoechstens 160 Elementen im Dashboard und der Bau erst bei echter Breite
/// werden im Start-Test an der echten Oberflaeche geprueft (<c>AutoMessung.A160DashboardAsync</c>); dieses Projekt kennt Avalonia
/// nicht. Hier steht fest, dass die Grenze 160 bleibt (nie erhoehen) und dass die Pruefung im Start-Test aufgerufen wird.
/// </summary>
public class DashboardAufbauTests
{
    private static string Quelle(string pfad) => File.ReadAllText(Path.Combine(Pfade.Wurzel, pfad));

    [Fact]
    public void Grenze160_FestUndImStartTestGeprueft()
    {
        var mess = Quelle("src/Lernplattform.App/Messung/AutoMessung.P8W10.cs");
        Assert.Contains("public const int DashboardHoechstElemente = 160;", mess, StringComparison.Ordinal);
        Assert.Contains("funde += await A160DashboardAsync(", mess, StringComparison.Ordinal);
    }

    [Fact]
    public void Dashboard_BautErstBeiEchterBreite()
    {
        var seite = Quelle("src/Lernplattform.App/Views/DashboardSeite.cs");
        Assert.Contains("private bool EchteBreite() => Bounds.Width > 1;", seite, StringComparison.Ordinal);
        Assert.Contains("if (werte is not null && !EchteBreite())", seite, StringComparison.Ordinal);
        Assert.Contains("if (_offen is { } offen && EchteBreite())", seite, StringComparison.Ordinal);
    }
}
