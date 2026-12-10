using System.Text.Json.Nodes;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Pruefung;
using Lernplattform.Core.Pruefung.Echt;
using Lernplattform.Core.Texte;

namespace Lernplattform.Tests;

/// <summary>
/// Pruefung 2026 (Weisung L-08 Punkt 5 a, Nico): ein offener Lauf der entfernten alten Probeklausur wird beim ersten Start beendet
/// und mit dem bisherigen Stand als „alte Form – abgebrochen“ in den Verlauf gelegt; Lernstand-Eintraege bleiben. Laeufe aus dem
/// Sollwert G1 ("abschluss": WiSo im Lauf, AP1/Konzeption/Netzwerke in der Bewertung). Gegenproben: ohne offenen Lauf, mit fremder
/// Art und mit laufender Pruefung im echten Format bucht der Start nichts; misslingt das Entfernen, bucht ein zweiter Start nichts doppelt.
/// </summary>
public class AlteKlausurTests
{
    private static readonly DateTimeOffset Jetzt = new(2026, 12, 9, 8, 0, 0, TimeSpan.FromHours(1));

    private sealed class Geraet : IDisposable
    {
        private readonly TempOrdner _ordner = new();
        public JsonObject Werte { get; set; } = [];
        public bool EntfernenGeht { get; set; } = true;
        public Lernstand Lernstand { get; }
        public LernstandSchreiber Schreiber { get; }

        public Geraet()
        {
            Lernstand = new Lernstand(Path.Combine(_ordner.Pfad, Lernstand.DateiName));
            Schreiber = new LernstandSchreiber(Lernstand, SpeichernTests.FesteUhr(() => Jetzt));
        }

        public bool Aendern(Action<JsonObject> aendern)
        {
            var neu = Werte.DeepClone().AsObject();
            aendern(neu);
            if (!EntfernenGeht && !neu.ContainsKey(LaufendePruefung.Schluessel) && Werte.ContainsKey(LaufendePruefung.Schluessel))
            {
                return false;       // Absturz oder Schreibfehler genau beim Entfernen
            }
            Werte = neu;
            return true;
        }

        public KlausurErgebnis? Beenden() => AlteKlausur.Beenden(KlausurTests.Klausurinhalte, Schreiber, () => Werte.DeepClone().AsObject(),
            Aendern, Jetzt, KlausurTests.Berlin);

        public long Zeilen(string tabelle) => (long)Lernstand.Abfragen($"SELECT COUNT(*) FROM {tabelle}")[0][0]!;

        public void Dispose() => _ordner.Dispose();
    }

    private static IEnumerable<JsonObject> AlteLaeufe() => KlausurTests.G32["abschluss"]!["aufrufe"]!.AsArray()
        .Select(a => KlausurTests.LaufendeNachStart(a!["zustand"]!));

    public static TheoryData<int> Faelle() => [.. Enumerable.Range(0, AlteLaeufe().Count())];

    [Theory]
    [MemberData(nameof(Faelle))]
    public void OffenerAlterLauf_WirdEinmalAbgebrochenGebucht(int fall)
    {
        var lauf = AlteLaeufe().ElementAt(fall);
        var art = Json.Text(lauf["art"])!;
        using var g = new Geraet();
        // ein frueheres Ergebnis bleibt unveraendert (Lernstand-Eintraege bleiben)
        Assert.True(g.Schreiber.PruefungAbschliessen("vorher", "netzwerke", 61, "4 (Ausreichend)", 3000, "{}", []));
        var vorher = g.Lernstand.Abfragen("SELECT timestamp, art, punkte, note, dauer, daten, uid FROM pruefungen");
        g.Werte = new JsonObject { [LaufendePruefung.Schluessel] = lauf.DeepClone(), ["anderes"] = 1 };
        Assert.True(AlteKlausur.Offen(g.Werte));

        var ergebnis = g.Beenden();
        Assert.NotNull(ergebnis);
        // Gegenrechnung: dieselben Punkte wie der bisherige Abschluss mit dem Stand bis jetzt (Abgabe jetzt, falls noch im Lauf)
        var erwartet = lauf.DeepClone().AsObject();
        if (Json.Text(erwartet["phase"]) != Klausur.Bewertung)
        {
            Klausur.Abgeben(erwartet, Klausur.Sekunden(Jetzt), KlausurTests.Berlin);
        }
        var soll = Bewertung.Auswerten(KlausurTests.Klausurinhalte, erwartet);
        Assert.Equal(soll.Punkte, ergebnis.Punkte);
        Assert.Equal(soll.Note, ergebnis.Note);
        Assert.Equal(soll.Dauer, ergebnis.Dauer);

        // genau eine neue Zeile, keine Antwortzeilen, Schluessel weg, andere Einstellungen bleiben
        Assert.Equal(2, g.Zeilen("pruefungen"));
        Assert.Equal(0, g.Zeilen("quiz_answers") + g.Zeilen("ap1_events") + g.Zeilen("scenario_events"));
        Assert.False(g.Werte.ContainsKey(LaufendePruefung.Schluessel));
        Assert.Equal(1, (int)g.Werte["anderes"]!);
        Assert.Equal(vorher, g.Lernstand.Abfragen("SELECT timestamp, art, punkte, note, dauer, daten, uid FROM pruefungen WHERE uid = 'vorher'"));

        // im Verlauf: alte Form, abgebrochen; das fruehere Ergebnis alte Form ohne „abgebrochen“
        var verlauf = Gesamtstand.Verlauf(g.Lernstand);
        var neu = Assert.Single(verlauf, e => e.Kennung != "vorher");
        Assert.Equal(art, neu.Art);
        Assert.True(EchtArten.AlteForm(neu));
        Assert.True(EchtArten.Abgebrochen(neu));
        Assert.False(EchtArten.Abgebrochen(Assert.Single(verlauf, e => e.Kennung == "vorher")));
        Assert.Empty(EchtArten.Gesamt(verlauf));          // zaehlt nicht ins Gesamtergebnis 2026
        var zeilen = Core.Fortschritt.Auswertung.Lesen(g.Lernstand.Pfad).Pruefungen;
        Assert.Single(zeilen, z => z.Name.EndsWith(EchtTexte.FortschrittAbgebrochen, StringComparison.Ordinal));
        Assert.Single(zeilen, z => z.Name.EndsWith(EchtTexte.FortschrittAlteForm, StringComparison.Ordinal));

        // zweiter Start: nichts mehr offen, nichts gebucht
        Assert.Null(g.Beenden());
        Assert.Equal(2, g.Zeilen("pruefungen"));
    }

    [Fact]
    public void Gegenprobe_OhneOffenenLauf_FremdeArt_EchtesFormat_BuchtNichts()
    {
        using var g = new Geraet();
        Assert.False(AlteKlausur.Offen(g.Werte));
        Assert.Null(g.Beenden());
        // fremde Art (neuere Fassung) bleibt unberuehrt
        var fremd = new JsonObject { ["art"] = "neu_in_version_9", ["phase"] = Klausur.Laeuft };
        g.Werte = new JsonObject { [LaufendePruefung.Schluessel] = fremd.DeepClone() };
        Assert.False(AlteKlausur.Offen(g.Werte));
        Assert.Null(g.Beenden());
        Assert.Equal(fremd.ToJsonString(), g.Werte[LaufendePruefung.Schluessel]!.ToJsonString());
        // eine laufende Pruefung im echten Format hat ihren eigenen Schluessel und bleibt
        var echt = new JsonObject { ["art"] = "echt_ap1", ["phase"] = Klausur.Laeuft };
        g.Werte = new JsonObject { [EchtAblage.Schluessel] = echt.DeepClone() };
        Assert.False(AlteKlausur.Offen(g.Werte));
        Assert.Null(g.Beenden());
        Assert.Equal(echt.ToJsonString(), g.Werte[EchtAblage.Schluessel]!.ToJsonString());
        Assert.Equal(0, g.Zeilen("pruefungen"));
    }

    [Fact]
    public void EntfernenMisslingt_ZweiterStartBuchtNichtsDoppelt()
    {
        var lauf = AlteLaeufe().First(z => Json.Text(z["art"]) == Klausur.Wiso);
        using var g = new Geraet { EntfernenGeht = false };
        g.Werte = new JsonObject { [LaufendePruefung.Schluessel] = lauf.DeepClone() };
        g.Beenden();
        Assert.Equal(1, g.Zeilen("pruefungen"));
        Assert.True(AlteKlausur.Offen(g.Werte));        // bleibt stehen, mit Kennung der Buchung
        g.EntfernenGeht = true;
        Assert.NotNull(g.Beenden());
        Assert.Equal(1, g.Zeilen("pruefungen"));        // gleiche Kennung: keine zweite Zeile
        Assert.False(AlteKlausur.Offen(g.Werte));
    }

    /// <summary>
    /// U525 (Weisung UP-18 Frage 3 = a): ein offener alter Lauf, dessen Aufgabe inzwischen entfernt ist, wird als „abgebrochen“
    /// gebucht; die entfernte Aufgabe zaehlt 0 Punkte, die uebrigen genau wie bisher (Gegenrechnung: Gesamt des unveraenderten Laufs
    /// minus Punkte der entfernten Aufgabe). Gegenprobe ohne Fix: Beenden wirft, der Lauf bliebe fuer immer stehen.
    /// </summary>
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void OffenerAlterLauf_MitEntfernterAufgabe_WirdMitNullPunktenGebucht(int welche)
    {
        var lauf = AlteLaeufe().First(z => Json.Text(z["art"]) != Klausur.Wiso && z["aufgaben"] is JsonArray { Count: >= 2 }
            && z["punkte"] is JsonObject { Count: > 0 });
        var vorher = lauf.DeepClone().AsObject();
        if (Json.Text(vorher["phase"]) != Klausur.Bewertung)
        {
            Klausur.Abgeben(vorher, Klausur.Sekunden(Jetzt), KlausurTests.Berlin);
        }
        var soll = Bewertung.Auswerten(KlausurTests.Klausurinhalte, vorher);
        var sollZeilen = (List<object?>)soll.Daten["aufgaben"]!;
        var weg = Convert.ToInt64(((PyObjekt)sollZeilen[welche]!)["punkte"], System.Globalization.CultureInfo.InvariantCulture);

        // die Aufgabe "welche" gibt es nicht mehr (Stelle hinter dem Ende der Liste)
        var mitEntfernter = lauf.DeepClone().AsObject();
        mitEntfernter["aufgaben"]![welche]!["index"] = 999_999;
        Assert.Equal([welche], AlteKlausur.Entfernte(KlausurTests.Klausurinhalte, mitEntfernter));
        Assert.Empty(AlteKlausur.Entfernte(KlausurTests.Klausurinhalte, lauf));
        using var g = new Geraet();
        g.Werte = new JsonObject { [LaufendePruefung.Schluessel] = mitEntfernter.DeepClone() };

        var ergebnis = g.Beenden();
        Assert.NotNull(ergebnis);
        Assert.Equal(soll.Punkte - weg, ergebnis.Punkte);
        Assert.Equal(soll.Dauer, ergebnis.Dauer);
        var zeilen = (List<object?>)ergebnis.Daten["aufgaben"]!;
        Assert.Equal(sollZeilen.Count, zeilen.Count);
        for (var i = 0; i < zeilen.Count; i++)
        {
            var z = (PyObjekt)zeilen[i]!;
            if (i == welche)
            {
                Assert.Equal(0L, z["punkte"]);
                Assert.Equal(0L, z["max"]);
                Assert.Equal(true, z[AlteKlausur.EntferntFeld]);
                Assert.Equal(999_999L, Convert.ToInt64(z["index"], System.Globalization.CultureInfo.InvariantCulture));
            }
            else
            {
                Assert.Equal(PythonDump.Text((PyObjekt)sollZeilen[i]!), PythonDump.Text(z));
            }
        }
        Assert.Equal(1, g.Zeilen("pruefungen"));
        Assert.False(AlteKlausur.Offen(g.Werte));
        Assert.True(EchtArten.Abgebrochen(Assert.Single(Gesamtstand.Verlauf(g.Lernstand))));
        Assert.Null(g.Beenden());
    }

    private static JsonObject LaufMitZweiAufgaben() => AlteLaeufe().First(z => Json.Text(z["art"]) != Klausur.Wiso
        && z["aufgaben"] is JsonArray { Count: >= 2 } && z["punkte"] is JsonObject { Count: > 0 });

    /// <summary>P12-799 A3: alle Punkte-Schluessel der G32-Laeufe haben die Form &lt;Aufgabe&gt;-&lt;Teil&gt;; ein anderer ist ein klarer Fehler (nie still weg), der Lauf bleibt stehen.</summary>
    [Fact]
    public void A3_PunkteSchluessel_NurAufgabeTeil_SonstKlarerFehler()
    {
        foreach (var lauf in AlteLaeufe())
        {
            Assert.All(((lauf["punkte"] as JsonObject) ?? []).Select(p => p.Key), k => Assert.Matches(@"^\d+-\d+$", k));
        }
        var mit = LaufMitZweiAufgaben().DeepClone().AsObject();
        mit["aufgaben"]![0]!["index"] = 999_999;
        mit["punkte"]!["frei"] = 3;
        using var g = new Geraet();
        g.Werte = new JsonObject { [LaufendePruefung.Schluessel] = mit.DeepClone() };
        Assert.Contains("frei", Assert.Throws<InvalidDataException>(() => g.Beenden()).Message, StringComparison.Ordinal);
        Assert.True(AlteKlausur.Offen(g.Werte));
        Assert.Equal(0, g.Zeilen("pruefungen"));
    }

    /// <summary>P12-799 A4: alle Aufgaben eines Laufs entfernt: 0 Punkte, keine Ausnahme, gebucht, Lauf weg.</summary>
    [Fact]
    public void A4_AlleAufgabenEntfernt_NullPunkteGebucht()
    {
        var mit = LaufMitZweiAufgaben().DeepClone().AsObject();
        var liste = (JsonArray)mit["aufgaben"]!;
        for (var i = 0; i < liste.Count; i++)
        {
            liste[i]!["index"] = 999_999;
        }
        using var g = new Geraet();
        g.Werte = new JsonObject { [LaufendePruefung.Schluessel] = mit.DeepClone() };
        var ergebnis = g.Beenden();
        Assert.NotNull(ergebnis);
        Assert.Equal(0, ergebnis.Punkte);
        Assert.All((List<object?>)ergebnis.Daten["aufgaben"]!, z => Assert.Equal(true, ((PyObjekt)z!)[AlteKlausur.EntferntFeld]));
        Assert.Equal(liste.Count, ((List<object?>)ergebnis.Daten["aufgaben"]!).Count);
        Assert.Equal(1, g.Zeilen("pruefungen"));
        Assert.False(AlteKlausur.Offen(g.Werte));
    }

    /// <summary>P12-799 A5: eine Stelle gleich der Listenlaenge (erste hinter dem Ende) wirft genau IndexOutOfRangeException und zaehlt als entfernt.</summary>
    [Theory]
    [InlineData("ap2")]
    [InlineData("ap1")]
    public void A5_StelleHinterDemEnde_IndexOutOfRange_UndEntfernt(string quelle)
    {
        var inhalte = KlausurTests.Klausurinhalte;
        var laenge = inhalte.Quelle(quelle).Count;
        Assert.Throws<IndexOutOfRangeException>(() => inhalte.Teile(quelle, laenge));
        var mit = LaufMitZweiAufgaben().DeepClone().AsObject();
        mit["aufgaben"]![1]!["quelle"] = quelle;
        mit["aufgaben"]![1]!["index"] = laenge;
        Assert.Equal([1], AlteKlausur.Entfernte(inhalte, mit));
    }

    /// <summary>
    /// U525 Schritt 5 (Uebergabe Bau 5): ein echter Platzhalter "entfernt" in szenarien_ap2.json hat keine Aufgabenteile, ein alter Lauf
    /// mit dieser Aufgabe zaehlt sie als entfernt; Gegenprobe: ohne Platzhalter ist dieselbe Stelle eine Aufgabe.
    /// </summary>
    [Fact]
    public void U525_EchterPlatzhalterEntfernt_ZaehltAlsEntfernt()
    {
        var stelle = U525EntferntTests.Stellen("ae", 1)[0];
        var mitPlatzhalter = new KlausurInhalte(U525EntferntTests.Laden(U525EntferntTests.MitPlatzhalter([stelle]), "ae"));
        var ohne = new KlausurInhalte(U525EntferntTests.Laden(name =>
            Path.Combine(Pfade.Wurzel, "inhalte_csharp", "lernen", name + ".json") is var p && File.Exists(p) ? File.ReadAllBytes(p) : null, "ae"));
        var index = mitPlatzhalter.Quelle("ap2_ae").Select((e, i) => (e, i)).Single(x => x.e.Entfernt).i;
        var lauf = LaufMitZweiAufgaben().DeepClone().AsObject();
        lauf["aufgaben"]![1]!["quelle"] = "ap2_ae";
        lauf["aufgaben"]![1]!["index"] = index;
        Assert.Null(mitPlatzhalter.Teile("ap2_ae", index));
        Assert.Equal([1], AlteKlausur.Entfernte(mitPlatzhalter, lauf));
        Assert.NotNull(ohne.Teile("ap2_ae", index));
        Assert.Empty(AlteKlausur.Entfernte(ohne, lauf));
    }

    /// <summary>Der Start ruft den Abbruch auf (Unit-Tests kennen die App nicht; Quelltext-Beleg wie bei Sammelliste 51).</summary>
    [Fact]
    public void Start_RuftDenAbbruchAuf_UndDieAlteProbeklausurIstEntfernt()
    {
        var zustand = File.ReadAllText(Path.Combine(Pfade.Wurzel, "src", "Lernplattform.App", "Programm", "Zustand.cs"));
        Assert.Contains("Core.Pruefung.AlteKlausur.Beenden(", zustand, StringComparison.Ordinal);
        Assert.False(File.Exists(Path.Combine(Pfade.Wurzel, "src", "Lernplattform.Core", "Pruefung", "KlausurAblauf.cs")));
        var teil = File.ReadAllText(Path.Combine(Pfade.Wurzel, "src", "Lernplattform.App", "Views", "KlausurTeil.cs"));
        Assert.DoesNotContain("LaufendePruefung", teil, StringComparison.Ordinal);
        Assert.DoesNotContain("Bewertung.Auswerten", teil, StringComparison.Ordinal);
        Assert.Null(typeof(Klausur).GetMethod("Neu"));
        Assert.Equal("abgebrochen", AlteKlausur.AbgebrochenFeld);
    }
}
