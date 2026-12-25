using Lernplattform.Core.Daten;
using Lernplattform.Core.Pakete;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Stadtbau;
using Stadtbau.Core;

namespace Stadtbau.Tests;

/// <summary>
/// Weisung GU-45bs (H1, Nicos Antworten 1a 2a): das Arkadeviertel ist eine kleine Paket-Stadt wie das von Nico angenommene
/// Entwurfsbild 1 zu GU-97 (Bahnhof, Arkadehalle, Kiosk, Strasse, Gruen). Gebaut wird es hier mit dem Werkzeug-Kern (dieselben
/// Befehle wie die Knoepfe); Stand 1 im Repo (<c>pakete/arkadeviertel/stadt.fistadt</c>) ist genau dieses Ergebnis. Neu schreiben
/// nur mit <c>LERNPLATTFORM_ARKADE_SCHREIBEN=1</c>. Baut Nico im Werkzeug um, wird das ein neuer Paket-Stand (dann prueft nur
/// noch <see cref="PaketeImRepoTests"/>).
/// </summary>
public class ArkadeviertelTests
{
    public const string Kennung = "arkadeviertel";
    public const string Name = "Arkadeviertel";
    public const string BahnhofName = "Bahnhof Arkadeviertel";

    private static Spieldaten D => Daten.Spiel;

    private static string Datei => Path.Combine(Daten.Wurzel, "pakete", Kennung, Paket.StadtDatei);

    private static List<object?> P(params double[] xy) =>
        [.. Enumerable.Range(0, xy.Length / 2).Select(i => (object?)new List<object?> { xy[2 * i], xy[(2 * i) + 1] })];

    private static void Bau(Projekt p, string modell, double x, double y)
    {
        AussenStelle? s = null;
        p.AussenAendern("Bau " + modell, a => (s = AussenBearbeitung.SetzenUndDrehen(a, AussenArt.Gebaeude, x, y, true, modell, 0)) is null ? "nein" : null);
        Assert.NotNull(s);
    }

    private static void Ort(Projekt p, string modell, string ort, string name)
    {
        var s = TorEingangTests.Gebaeude(p, modell);
        if (Blueprint.ZierwegVon(p.AussenStand, s) is null)
        {
            Assert.Null(TorEingangTests.TuerDazu(p, s));
            s = TorEingangTests.Gebaeude(p, modell == "bahnhof" ? "bahnhof_2" : modell);
        }
        string? grund = "nicht gelaufen";
        p.AussenAendern("Spielort " + ort, a => grund = Spielort.Festlegen(a, s, ort, D.Fassung));
        Assert.Null(grund);
        if (name.Length > 0)
        {
            p.AussenAendern("Name " + ort, a => AussenBearbeitung.OrtUmbenennen(a, ort, name));
            Assert.Equal(name, Py.Str(AussenBearbeitung.Ort(p.AussenStand, ort)!["name"]));
        }
    }

    private static void Strasse(Projekt p) => p.AussenAendern("Strasse", a =>
        Aussen.Landschaft(a).Add(new PyObjekt { { "typ", "strasse" }, { "punkte", P(1, 11, 43, 11) }, { "gehweg", 0.35 } }));

    /// <summary>Das Viertel wie im Entwurfsbild 1 bauen (Werkzeug-Kern).</summary>
    public static Projekt Bauen()
    {
        var p = Projekt.Neu(Name, D, Daten.NeueAblage(), leer: (44, 30), paket: (Kennung, Name));
        p.AussenAendern("Bahn und Strasse", a =>
        {
            var land = Aussen.Landschaft(a);
            land.Add(new PyObjekt { { "typ", "bahn" }, { "punkte", P(1, 3, 22, 3, 43, 3) } });
            land.Add(new PyObjekt { { "typ", "strasse" }, { "punkte", P(1, 11, 43, 11) }, { "gehweg", 0.35 } });
            var sd = Aussen.Stadtdaten(a);
            if (sd["zebrastreifen"] is not List<object?> zl)
            {
                zl = [];
                Py.Setzen(sd, "zebrastreifen", zl);
            }
            foreach (var zx in new[] { 10.0, 22.0, 33.0 })
            {
                zl.Add(new PyObjekt { { "x", zx }, { "y", 11.0 } });
            }
        });
        Bau(p, "bahnhof", 22, 7);
        Bau(p, "lokschuppen", 30, 16);
        // Kiosk (Nico 2a laut Empfehlung GU-99): Gebaeude ohne Ort
        Bau(p, "kaufhaus", 15, 14.5);
        p.AussenAendern("Gruen", a =>
        {
            AussenBearbeitung.Setzen(a, AussenArt.Park, 14, 22);
            AussenBearbeitung.Setzen(a, AussenArt.Park, 26, 23);
            AussenBearbeitung.Setzen(a, AussenArt.Park, 4, 23);
            foreach (var (x, y) in new[] { (2.0, 9.0), (6.0, 9.0), (12.0, 9.0), (28.0, 9.0), (31.0, 9.0), (38.0, 9.0), (43.0, 9.0), (2.0, 13.0),
                (10.0, 13.0), (19.0, 13.0), (25.0, 13.0), (36.0, 13.0), (42.0, 20.0), (35.0, 24.0), (9.0, 27.0), (20.0, 27.0), (32.0, 28.0), (40.0, 27.0) })
            {
                AussenBearbeitung.Setzen(a, AussenArt.Baum, x, y);
            }
        });
        Ort(p, "bahnhof", Stadt.Bahnhof, BahnhofName);
        Ort(p, "lokschuppen", SpielKern.Arkadehalle, "");
        var land2 = Aussen.Landschaft(p.AussenStand);
        for (var i = 0; i < land2.Count; i++)
        {
            var st = new AussenStelle(AussenArt.Gebaeude, i);
            if (land2[i] is PyObjekt g && Py.Gleich(g["typ"], "gebaeude") && BahnsteigVerknuepfung.BahnsteigBei(p.AussenStand, st) is not null)
            {
                string? r = "nicht gelaufen";
                p.AussenAendern("Bahnsteig", a => r = BahnsteigVerknuepfung.Verknuepfen(a, st, Stadt.Bahnhof, D.Fassung));
                Assert.Null(r);
            }
        }
        return p;
    }

    [Fact]
    public void Gebaut_NullRot_OrteBahnhofUndHalle_Stand1GleichDerDatei()
    {
        var p = Bauen();
        var rot = p.PruefenAussen().Where(f => f.Rot).Select(f => f.Text).ToList();
        Assert.True(rot.Count == 0, string.Join(" | ", rot));
        var innenRot = InnenFunde.Rechnen(InnenFunde.Vorbereiten(p)).SelectMany(o => o.Funde.Where(f => f.Rot).Select(f => o.Schluessel + ": " + f.Text)).ToList();
        Assert.True(innenRot.Count == 0, string.Join(" | ", innenRot));
        Assert.Equal([Stadt.Bahnhof, SpielKern.Arkadehalle], AussenBearbeitung.Orte(p.AussenStand).Select(o => Py.Str(o["id"])).Order(StringComparer.Ordinal).Reverse());
        var halle = AussenBearbeitung.Ort(p.AussenStand, SpielKern.Arkadehalle)!;
        Assert.Equal("arkade", Py.Str(halle["rolle"]));
        Assert.Equal(Spielort.ArkadeName, Py.Str(halle["name"]));

        var neu = p.Stand().Schreiben();
        if (Environment.GetEnvironmentVariable("LERNPLATTFORM_ARKADE_SCHREIBEN") == "1")
        {
            File.WriteAllBytes(Datei, neu);
        }
        // Stand 1 ist genau das Ergebnis des Werkzeug-Kerns (spaetere Staende baut Nico im Werkzeug)
        using var kopf = System.Text.Json.JsonDocument.Parse(File.ReadAllText(Path.Combine(Daten.Wurzel, "pakete", Kennung, "paket.json")));
        if (kopf.RootElement.GetProperty("stand").GetInt32() == 1)
        {
            // ohne Kopfzeile des Werkzeugs (Version) und Pruefsumme: der Inhalt ist gleich
            Assert.Equal(OhneKopf(neu), OhneKopf(File.ReadAllBytes(Datei)));
        }
    }

    private static string OhneKopf(byte[] datei)
    {
        var o = System.Text.Json.Nodes.JsonNode.Parse(datei)!.AsObject();
        o.Remove("werkzeug");
        o.Remove("pruefsumme");
        return o.ToJsonString();
    }

    [Fact]
    public void PaketStadt_NurBahnhofPflicht_GegenprobeOhnePaketAlleOrte()
    {
        // Paket-Stadt mit Halle, aber ohne Bahnhof: genau ein roter Fund, er nennt nur den Bahnhof
        var p = Projekt.Neu("Ohne Bahnhof", D, Daten.NeueAblage(), leer: (44, 30), paket: ("ohne_bahnhof", "Ohne Bahnhof"));
        Strasse(p);
        Bau(p, "lokschuppen", 30, 16);
        Assert.Equal([Stadt.Bahnhof, SpielKern.Arkadehalle], Spielort.Angebot(p.AussenStand, D.Fassung).Take(2).Select(x => Py.Str(x.Ort["id"])));
        Ort(p, "lokschuppen", SpielKern.Arkadehalle, "");
        var funde = Spielort.Pruefen(p.AussenStand, D.Fassung);
        var f = Assert.Single(funde);
        Assert.True(f.Rot);
        Assert.Contains(Spielort.Name(Spielort.Stadt1Orte(D.Fassung).First(x => Py.Gleich(x.Ort["id"], Stadt.Bahnhof)).Ort), f.Text, StringComparison.Ordinal);
        Assert.DoesNotContain("Möbelhaus", f.Text, StringComparison.Ordinal);
        Assert.Equal(Texte.SpielortFehltTippPaket, f.Tipp);

        // Gegenprobe: leere Stadt ohne Paket (Nicos erste Stadt) verlangt weiter alle Orte der Stadt 1, die Halle gibt es dort nicht
        var q = Projekt.Neu("Ohne Paket", D, Daten.NeueAblage(), leer: (44, 30));
        Assert.Equal(Spielort.Stadt1Orte(D.Fassung).Count, Spielort.Angebot(q.AussenStand, D.Fassung).Count);
        Assert.DoesNotContain(Spielort.Angebot(q.AussenStand, D.Fassung), x => Py.Gleich(x.Ort["id"], SpielKern.Arkadehalle));
        Strasse(q);
        Bau(q, "lokschuppen", 30, 16);
        var s = TorEingangTests.Gebaeude(q, "lokschuppen");
        if (Blueprint.ZierwegVon(q.AussenStand, s) is null)
        {
            Assert.Null(TorEingangTests.TuerDazu(q, s));
            s = TorEingangTests.Gebaeude(q, "lokschuppen");
        }
        string? grund = null;
        q.AussenAendern("Halle", a => grund = Spielort.Festlegen(a, s, SpielKern.Arkadehalle, D.Fassung));
        Assert.Equal(Texte.SpielortUnbekannt, grund);
    }

    [Fact]
    public void Halle_InnenraumAusDerVorlage_RolleArkade_SpielKennt()
    {
        var p = Bauen();
        var innen = Spielort.InnenFuer(p.AussenStand, D.Fassung.Innenraeume);
        Assert.Equal(PythonJson.Standard(Spielort.ArkadeInnen()), PythonJson.Standard(innen[SpielKern.Arkadehalle]));
        Assert.Equal(18, Spielort.ArkadeInnen()["gebaeude"] is PyObjekt g && g["raeume"] is List<object?> r && r[0] is PyObjekt raum && raum["deko"] is List<object?> deko
            ? deko.OfType<PyObjekt>().Count(d => Py.Gleich(d["typ"], "automat")) : 0);
        Assert.Contains("arkade", Stadt.NeueOrtRollen);
        Assert.Equal(SpielKern.Arkadehalle, Innenraum.OrtFuer("arkade:" + SpielKern.Arkadehalle));
        Assert.Null(Innenraum.OrtFuer("arkade:elektromarkt"));
    }
}
