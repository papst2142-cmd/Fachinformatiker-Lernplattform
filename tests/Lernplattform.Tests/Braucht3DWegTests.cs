using Lernplattform.Core.Texte;

namespace Lernplattform.Tests;

/// <summary>
/// Weisung GU-45c Punkt 3 (Chat): der Weg im Hinweis <see cref="SpielProbeTexte.Braucht3D"/> muss genau den sichtbaren Namen
/// in der App entsprechen (Seite Optionen, Bereich, Abschnitt und Knopf wie auf dem Bildschirm, PC = Handy).
/// </summary>
public sealed class Braucht3DWegTests
{
    [Fact]
    public void Wortlaut_Endgueltig()
    {
        Assert.Equal("Das Spiel braucht 3D-Grafik und konnte auf diesem Gerät nicht starten. Der Lernteil und alle anderen Teile "
            + "der Lernplattform laufen weiter. Passiert das öfter, schicke bitte unter Optionen > Diagnose und Werkzeuge > "
            + "Problem melden einen Bericht („Bericht senden“).", SpielProbeTexte.Braucht3D);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Weg_GleichDenSichtbarenNamen(bool pc)
    {
        // Seite Optionen: PC in der Seitenleiste (unten angeheftet) und Navigation, Handy auf der Sammelseite "Mehr"
        if (pc)
        {
            Assert.Contains(Pruefungsteile.SeitenleisteUnten, z => z.Id == "settings" && z.Titel == SpielProbeTexte.Braucht3DOptionen);
            Assert.Contains(Navigation.Pc, n => n.Id == "settings" && n.Titel == SpielProbeTexte.Braucht3DOptionen);
        }
        else
        {
            Assert.Contains(Navigation.Handy, n => n.Id == Pruefungsteile.Mehr);
            Assert.Contains(Pruefungsteile.MehrEintraege, e => e.Id == "settings" && e.Titel == SpielProbeTexte.Braucht3DOptionen);
        }
        // Bereich und Abschnitt auf der Seite Optionen, auf beiden Geraeten sichtbar
        var bereich = Assert.Single(Optionen.BereicheFuer(pc), b => b.Id == Optionen.Diagnose);
        Assert.Equal("Diagnose und Werkzeuge", bereich.Titel);
        var abschnitt = Assert.Single(bereich.AbschnitteFuer(pc), a => a.Id == Optionen.AbschnittProblem);
        Assert.Equal("Problem melden", abschnitt.Titel);
        Assert.Equal("Bericht senden", BerichtSendenTexte.Knopf);
        var weg = $"unter {SpielProbeTexte.Braucht3DOptionen} > {bereich.Titel} > {abschnitt.Titel} einen Bericht („{BerichtSendenTexte.Knopf}“)";
        Assert.Contains(weg, SpielProbeTexte.Braucht3D);
    }
}
