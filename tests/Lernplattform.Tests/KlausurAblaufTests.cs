using System.Reflection;
using Lernplattform.Core.Pruefung;
using Lernplattform.Core.Texte;

namespace Lernplattform.Tests;

/// <summary>
/// Phase 4, W2: Texte der Pruefung (Wortliste W2 Abschnitte 4 und 9) und Sammelliste 51 (offene Eingaben vor jedem Vorgang
/// festhalten). Pruefung 2026 (Weisungen L-06/L-08): die Verhaltenstabellen des Ablaufs der alten Probeklausur (KlausurAblauf:
/// Starten, Abbrechen, Abgeben, Zeit abgelaufen, Bewertung, Abschliessen, Probe) sind mit ihm entfernt; den einmaligen Abbruch
/// eines offenen alten Laufs pruefen <see cref="AlteKlausurTests"/>, den Ablauf des echten Formats EchtFormatTests.
/// </summary>
public class KlausurAblaufTests
{
    // -- Texte ---------------------------------------------------------------------------------

    /// <summary>Nur Einfachleerzeichen im Zeilenkern, feste Ausnahmeliste (Wortliste W2 Abschnitt 9).</summary>
    [Fact]
    public void Texte_NurEinfachleerzeichen()
    {
        Assert.Equal([PruefungTexte.Erfuellt, PruefungTexte.Offen, PruefungTexte.NoteDauer, PruefungTexte.Teilaufgabe],
            PruefungTexte.DoppelleerzeichenAusnahmen);
        var texte = typeof(PruefungTexte).GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(f => f.IsLiteral && f.FieldType == typeof(string))
            .Select(f => (Name: f.Name, Text: (string)f.GetRawConstantValue()!)).ToList();
        texte.AddRange(PruefungTexte.Fachrichtungen.Select(f => ("Fachrichtung " + f.Wert, f.Text)));
        texte.AddRange(PruefungTexte.AusbildungSuchwoerter.Select(w => ("Suchwort", w)));
        foreach (var f in Fachrichtung.Alle)
        {
            texte.AddRange(f.Bereiche.Select(b => ("Bereich " + f.Id, b.Kurz + " " + b.Name)));
            var kachel = Gesamtstand.Kachel(f, [], 70);
            texte.AddRange(kachel.Zeilen.Select(z => ("Kachel " + f.Id, z)));
            var voll = Bewertung.Gesamt(f, new Dictionary<string, double> { ["ap1"] = 60, ["projekt"] = 70, ["b1"] = 45, ["b2"] = 40, ["wiso"] = 55 });
            texte.AddRange(voll.Regeln.Select(r => ("Regelzeile " + f.Id, Gesamtstand.Regel(r))));
            texte.Add(("Ergaenzung " + f.Id, voll.Ergaenzung));
        }
        // je Muster genau die eine freigegebene Stelle (Wortliste W2 Abschnitt 4), sonst nichts
        var stellen = new Dictionary<string, (string Alt, string Neu)>(StringComparer.Ordinal)
        {
            [PruefungTexte.Erfuellt] = (":  ", ": "),
            [PruefungTexte.Offen] = (":  ", ": "),
            [PruefungTexte.NoteDauer] = ("  ·  ", " · "),
            [PruefungTexte.Teilaufgabe] = ("  (", " ("),
        };
        var mitAusnahme = 0;
        var regelzeilen = 0;
        foreach (var (name, text) in texte)
        {
            var kern = string.Join("\n", text.Split('\n').Select(z => z.TrimStart(' ')));
            if (stellen.TryGetValue(text, out var stelle))
            {
                mitAusnahme++;
                var i = kern.IndexOf(stelle.Alt, StringComparison.Ordinal);
                kern = kern[..i] + stelle.Neu + kern[(i + stelle.Alt.Length)..];
            }
            else if (name.StartsWith("Regelzeile", StringComparison.Ordinal))
            {
                // erfuellt/offen davor (Gesamtstand.Regel): nur dieses Praefix hat zwei Leerzeichen
                regelzeilen++;
                var praefix = text.StartsWith(PruefungTexte.Erfuellt, StringComparison.Ordinal) ? PruefungTexte.Erfuellt : PruefungTexte.Offen;
                Assert.StartsWith(praefix, text, StringComparison.Ordinal);
                kern = text[praefix.Length..];
            }
            Assert.False(kern.Contains("  ", StringComparison.Ordinal), name + ": Doppelleerzeichen in \"" + text + "\"");
            Assert.DoesNotContain(' ', kern);
        }
        Assert.Equal(4, mitAusnahme);
        Assert.True(regelzeilen >= 4 * 4);
        // Kontrollfehler: ohne Ausnahmeliste waeren die vier Muster rot
        Assert.All(PruefungTexte.DoppelleerzeichenAusnahmen, t => Assert.Contains("  ", t, StringComparison.Ordinal));
    }

    /// <summary>
    /// "Zeilen ≤ 28" gilt fuer Text in Festbreitenschrift am Handy (Plan Phase 4, Abschnitt 7). In W2
    /// steht kein Text in Festbreitenschrift: das Gesamtergebnis bricht in der normalen Schrift um
    /// (Layoutpruefung im Start ohne Bedienung). Kommt Festbreite dazu, wird dieser Test rot.
    /// </summary>
    [Fact]
    public void Texte_KeineFestbreiteInDerKlausur()
    {
        var datei = Path.Combine(Pfade.Wurzel, "src", "Lernplattform.App", "Views", "KlausurTeil.cs");
        Assert.DoesNotContain("Festbreite", File.ReadAllText(datei), StringComparison.Ordinal);
    }

    /// <summary>
    /// Sammelliste 51 (Weisung P8-3, wie Python flush_inputs/_flush_inputs/_lifecycle): Jede Stelle, an
    /// der Python offene Eingaben speichert, ruft Zustand.EingabenSpeichern: Sicherung erstellen,
    /// Sicherung einspielen, Lernstand uebernehmen, Update (vor der Kopie vor_update_*), Beenden und
    /// der Wechsel der Handy-App in den Hintergrund (Avalonia und Android OnPause).
    /// </summary>
    [Theory]
    [InlineData("Lernplattform.App/Views/RuecksicherungTeil.cs", 1)]
    [InlineData("Lernplattform.App/Views/EinspielenTeil.cs", 1)]
    [InlineData("Lernplattform.App/Views/UebernahmeTeil.cs", 1)]
    [InlineData("Lernplattform.App/Programm/UpdateDienst.cs", 1)]
    [InlineData("Lernplattform.App/App.axaml.cs", 1)]
    [InlineData("Lernplattform.Android/MainActivity.cs", 1)]
    public void EingabenSpeichernVorJedemVorgang(string datei, int anzahl)
    {
        var quelle = File.ReadAllText(Path.Combine([Pfade.Wurzel, "src", .. datei.Split('/')]));
        var treffer = System.Text.RegularExpressions.Regex.Matches(quelle, @"Zustand\.EingabenSpeichern\(\);").Count;
        Assert.Equal(anzahl, treffer);
        var zustand = File.ReadAllText(Path.Combine(Pfade.Wurzel, "src", "Lernplattform.App", "Programm", "Zustand.cs"));
        Assert.Contains("EingabenSpeichern();\n        BeimBeenden?.Invoke();", zustand.Replace("\r\n", "\n"), StringComparison.Ordinal);
        if (datei.EndsWith("UpdateDienst.cs", StringComparison.Ordinal))
        {
            // vor dem Laden und Installieren (dort entsteht die Kopie vor_update_*)
            Assert.True(quelle.IndexOf("Zustand.EingabenSpeichern();", StringComparison.Ordinal)
                < quelle.IndexOf("UpdateAblauf.Installieren(", StringComparison.Ordinal));
        }
    }
}
