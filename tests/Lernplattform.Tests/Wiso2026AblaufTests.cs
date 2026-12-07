using System.Globalization;
using System.Text.Json.Nodes;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Fortschritt;
using Lernplattform.Core.Lernen;
using Lernplattform.Core.Pruefung;
using Lernplattform.Core.Pruefung.Wiso2026;
using Xunit;

namespace Lernplattform.Tests;

/// <summary>
/// Pruefung 2026 (Zusammenbau Thread L mit L-D): Ablauf WiSo im Format 2026: Uhr ohne Pause, Bogen festhalten, eine
/// Buchung unter echt_wiso (nie doppelt), Note aus dem einen Notenschluessel, naechster Satz wie im echten Format.
/// </summary>
public sealed class Wiso2026AblaufTests
{
    private static readonly DateTimeOffset Start = DateTimeOffset.Parse("2026-12-07T14:00:00Z", CultureInfo.InvariantCulture);

    private static IReadOnlyList<WisoSatz> Saetze() =>
        WisoLader.Laden(File.ReadAllText(Path.Combine(Pfade.Wurzel, "inhalte_csharp", "lernen", "wiso_2026.json")));

    [Fact]
    public void Uhr_60Minuten_OhnePause_NieNegativ()
    {
        var stand = Wiso2026Ablauf.Neu(Saetze()[0], Start, amStueck: false);
        Assert.Equal(3600, Wiso2026Ablauf.Rest(stand, Start));
        Assert.Equal("60:00", Wiso2026Ablauf.UhrText(Wiso2026Ablauf.Rest(stand, Start)));
        Assert.Equal("59:59", Wiso2026Ablauf.UhrText(Wiso2026Ablauf.Rest(stand, Start.AddSeconds(1))));
        Assert.Equal("00:01", Wiso2026Ablauf.UhrText(Wiso2026Ablauf.Rest(stand, Start.AddMinutes(60).AddSeconds(-1))));
        Assert.Equal(0, Wiso2026Ablauf.Rest(stand, Start.AddHours(3)));
        // Uhr des Geraets zurueckgestellt: nie mehr als 60 Minuten
        Assert.Equal(3600, Wiso2026Ablauf.Rest(stand, Start.AddHours(-1)));
    }

    [Fact]
    public void Bogen_FesthaltenUndLaden_GleicheEintraege()
    {
        var satz = Saetze()[0];
        var stand = Wiso2026Ablauf.Neu(satz, Start, amStueck: true);
        Assert.True(Wiso2026Ablauf.AmStueck(stand));
        var bogen = Wiso2026Ablauf.Bogen(satz, stand);
        var a = satz.Aufgaben[0];
        for (var i = 0; i < a.Soll.Count; i++)
        {
            bogen.Setzen(a.Nummer, i, a.Soll[i]);
        }
        Wiso2026Ablauf.Festhalten(stand, bogen);
        var geladen = Wiso2026Ablauf.Bogen(satz, JsonNode.Parse(stand.ToJsonString())!.AsObject());
        Assert.True(geladen.Richtig(a.Nummer));
        Assert.Equal(a.Punkte, geladen.Erreicht);
    }

    [Fact]
    public void Buchen_EineZeile_EchtWiso_NoteAusNotenschluessel_NieDoppelt()
    {
        using var ordner = new TempOrdner();
        var jetzt = Start;
        var lernstand = new Lernstand(Path.Combine(ordner.Pfad, Lernstand.DateiName));
        var schreiber = new LernstandSchreiber(lernstand, SpeichernTests.FesteUhr(() => jetzt));
        var satz = Saetze()[0];
        var stand = Wiso2026Ablauf.Neu(satz, Start, amStueck: false);
        var bogen = Wiso2026Ablauf.Bogen(satz, stand);
        // alle Aufgaben richtig bis auf so viele, dass genau 80 Punkte bleiben (Grenze Note 3/2, Fund L06-1)
        var richtig = 0;
        foreach (var a in satz.Aufgaben)
        {
            if (richtig + a.Punkte > 80)
            {
                continue;
            }
            richtig += a.Punkte;
            for (var i = 0; i < a.Soll.Count; i++)
            {
                bogen.Setzen(a.Nummer, i, a.Soll[i]);
            }
        }
        Wiso2026Ablauf.Festhalten(stand, bogen);
        jetzt = Start.AddMinutes(75);       // Zeit laengst um: Dauer hoechstens 60 Minuten
        Assert.True(Wiso2026Ablauf.Buchen(schreiber, satz, stand, jetzt));
        Assert.True(Wiso2026Ablauf.Buchen(schreiber, satz, stand, jetzt));     // zweiter Versuch bucht nichts dazu
        var verlauf = Gesamtstand.Verlauf(lernstand);
        var eintrag = Assert.Single(verlauf);
        Assert.Equal(WisoLader.Art, eintrag.Art);
        Assert.Equal(richtig, eintrag.Punkte);
        Assert.Equal(Trainer.Note(richtig), eintrag.Note);
        Assert.Equal(satz.Kennung, Json.Text(((JsonObject)eintrag.Daten!)[Wiso2026Ablauf.SatzSchluessel]));
        Assert.Equal(3600L, (long)lernstand.Abfragen("SELECT dauer FROM pruefungen")[0][0]!);
        // Gegenprobe ohne Kennung: nichts gebucht
        var ohne = Wiso2026Ablauf.Neu(satz, Start, amStueck: false);
        ohne.Remove("kennung");
        Assert.False(Wiso2026Ablauf.Buchen(schreiber, satz, ohne, jetzt));
        Assert.Single(Gesamtstand.Verlauf(lernstand));
    }

    [Fact]
    public void NaechsterSatz_ErstNeue_DannDerAmLaengstenHer()
    {
        var saetze = Saetze();
        Assert.Equal(saetze[0].Kennung, Wiso2026Ablauf.NaechsterSatz(saetze, [])!.Kennung);
        KlausurEintrag E(string kennung, string art = WisoLader.Art) =>
            new("2026-12-07 10:00:00", art, 50, "4", new JsonObject { ["satz"] = kennung }, null);
        // Verlauf neueste zuerst: alle schon gelaufen, saetze[0] am laengsten her
        List<KlausurEintrag> verlauf = [.. saetze.Skip(1).Reverse().Select(s => E(s.Kennung)), E(saetze[0].Kennung)];
        Assert.Equal(saetze[0].Kennung, Wiso2026Ablauf.NaechsterSatz(saetze, verlauf)!.Kennung);
        // alte WiSo (Art "wiso") zaehlt nicht als gelaufen
        Assert.Equal(saetze[0].Kennung, Wiso2026Ablauf.NaechsterSatz(saetze, [E(saetze[0].Kennung, "wiso")])!.Kennung);
        Assert.Null(Wiso2026Ablauf.NaechsterSatz([], verlauf));
    }
}
