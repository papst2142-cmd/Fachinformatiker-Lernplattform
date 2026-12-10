using System.Numerics;
using System.Text.RegularExpressions;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.GodotTeil;

namespace Lernplattform.Tests;

/// <summary>
/// Phase 3 Welle 3a T4 "Leute" (Plan P3 Abschnitt 1 und 3, Uebergabe P3-L): die Leute im Godot-Teil wie im alten Spiel. Nicos Ziel
/// (Plan Fassung 4, Nico 2a): Leute gibt es nur innen an ihren Plaetzen (sitzend/stehend, als echte Figur statt Kapsel) und als
/// Wartende an Haltestellen, die in den Bus steigen und nach 25 s wieder dastehen; keine Fussgaenger. Beleg: Lagen und Netze von
/// <see cref="LeuteAnsicht"/> gleich der Regel der bisherigen Spielseite (<c>StadtFlaeche.PersonenRechnen</c>, <c>Vorladen</c>,
/// <c>AutoLagenRechnen</c>), mit Gegenproben; je Bild keine neuen Objekte.
/// </summary>
public sealed class GodotP3LeuteTests
{
    private static float Oben(Netz n)
    {
        var e = n.Ecken;
        var y = float.MinValue;
        for (var i = 0; i < e.Count / Netz.Zahlen; i++)
        {
            y = MathF.Max(y, e[(i * Netz.Zahlen) + 1]);
        }
        return y;
    }

    [Fact]
    public void AutosHoechstens_GleichDerApp()
    {
        var text = File.ReadAllText(Path.Combine(Pfade.Wurzel, "src", "Lernplattform.App", "Spiel", "StadtFlaeche.cs"));
        var m = Regex.Match(text, @"public const int AutosHoechstens = (\d+);");
        Assert.True(m.Success);
        Assert.Equal(LeuteAnsicht.AutosHoechstens, int.Parse(m.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture));
    }

    /// <summary>
    /// Jede Person jedes Innenraums (drei Spielstaende): echte Figur mit ihrem Aussehen (sitzend das Sitzbild), Lage wie die App;
    /// stehende schauen zur Spielfigur (Gegenprobe: Figur woanders = andere Lage), sitzende bleiben zum Tisch gedreht.
    /// </summary>
    [Fact]
    public void Innen_JedePerson_EchteFigur_LageWieDieApp()
    {
        var grafik = SpielGrafikTests.Bibliothek.Value;
        int sitzend = 0, stehend = 0, auftrag = 0;
        foreach (var (stand, innen) in SpielSitzenTests.AlleRaeume())
        {
            foreach (var p in innen.Personen)
            {
                var wo = $"{stand} {innen.Ansicht} {p.Id}";
                var netz = LeuteAnsicht.PersonNetz(innen, p);
                Assert.True(netz.Indizes.Count > 0, wo);
                var (fx, fz) = (p.X + 1.3f, p.Z - 0.7f);
                var lage = LeuteAnsicht.PersonLage(innen, p, fx, fz);
                var g = Innenraum.FigurHoehe;
                if (innen.Sitz(p) is { } sitz)
                {
                    sitzend++;
                    // Sitzbild der Figur mit dem Aussehen der Person (wie Vorladen), auf dem Stuhl mit dem Gesicht zum Tisch
                    Assert.Equal(Figur.Netz(grafik, p.Aussehen, 1f, null, Figur.Sitzen, 0).Ecken, netz.Ecken);
                    Assert.Equal(Matrix4x4.CreateScale(g) * Matrix4x4.CreateRotationY(sitz.Blick) * Matrix4x4.CreateTranslation(sitz.X, 0, sitz.Z), lage);
                    Assert.Equal(lage, LeuteAnsicht.PersonLage(innen, p, fx - 3f, fz + 2f));
                    // Gegenprobe Fehlerart "steht im Stuhl": das Sitzbild ist ein anderes Netz als die stehende Figur
                    Assert.NotEqual(Figur.Netz(grafik, p.Aussehen, 1f).Ecken, netz.Ecken);
                }
                else
                {
                    stehend++;
                    Assert.Equal(Figur.Netz(grafik, p.Aussehen, 1f).Ecken, netz.Ecken);
                    var blick = MathF.Atan2(fx - p.X, fz - p.Z);
                    Assert.Equal(Matrix4x4.CreateScale(g) * Matrix4x4.CreateRotationY(blick) * Matrix4x4.CreateTranslation(p.X, 0, p.Z), lage);
                    // Vorderseite (+Z) zeigt zur Spielfigur; Gegenprobe: Figur woanders = andere Lage
                    var vorn = Vector3.Normalize(Vector3.TransformNormal(Vector3.UnitZ, lage));
                    var ziel = Vector3.Normalize(new Vector3(fx - p.X, 0, fz - p.Z));
                    Assert.True(Vector3.Dot(vorn, ziel) > 0.999f, wo);
                    Assert.NotEqual(lage, LeuteAnsicht.PersonLage(innen, p, p.X - 1.3f, p.Z + 0.7f));
                    Assert.Equal(new Vector3(p.X, 0, p.Z), lage.Translation);
                }
                // so gross wie die Figur der App (Netz der Hoehe 1 mal FigurHoehe), keine Kapsel
                Assert.InRange(Oben(netz) * g, 0.5f * g, 1.05f * g);
                if (p.Auftrag)
                {
                    auftrag++;
                    var o = LeuteAnsicht.AusrufOrt(innen, p);
                    Assert.Equal(g + 0.25f, o.Y, 5);
                    Assert.Equal(lage.Translation.X, o.X);
                    Assert.Equal(lage.Translation.Z, o.Z);
                }
            }
        }
        // alle drei Arten kommen vor (sonst prueft der Test nichts)
        Assert.True(sitzend > 0 && stehend > 0 && auftrag > 0, $"{sitzend} {stehend} {auftrag}");
    }

    /// <summary>
    /// Wartende an den Haltestellen der Stadt: anfangs stehen alle da (am Ort der Haltestelle auf dem Gehweg, so hoch wie die
    /// Spielfigur); haelt ein Bus, fehlt die Figur, genau 25 s spaeter steht sie wieder da. Ueber den Takt des Godot-Teils.
    /// </summary>
    [Fact]
    public void Wartende_SteigenEin_UndKommenNach25sWieder()
    {
        var szene = SchrankenTests.SzeneNeu.Value;
        var grafik = szene.Grafik!;
        var takt = new BewegtTakt(szene, null);
        var v = takt.Verkehr;
        Assert.Equal(szene.Haltestellen.Count, v.Wartende.Count);
        Assert.NotEmpty(v.Wartende);
        var lagen = new Matrix4x4[v.Wartende.Count];
        var platz = LeuteAnsicht.AutosHoechstens - LeuteAnsicht.GezeigteFahrzeuge(v, false);
        var erwartet = Math.Clamp(platz, 0, v.Wartende.Count);
        Assert.True(erwartet > 0, "kein Platz fuer Wartende: der Test prueft nichts");
        Assert.Equal(erwartet, LeuteAnsicht.WartendeLagen(v, grafik, false, lagen));
        var fm = grafik.Modell(FestVerkehr.WartendModell)!;
        for (var i = 0; i < erwartet; i++)
        {
            var w = v.Wartende[i];
            // Fusspunkt des Modells (Mitte unten) steht am Ort der Wartenden auf dem Gehweg
            var unten = Vector3.Transform(new Vector3((fm.Min.X + fm.Max.X) / 2, fm.Min.Y, (fm.Min.Z + fm.Max.Z) / 2), lagen[i]);
            Assert.Equal(w.Ort.X, unten.X, 4);
            Assert.Equal(w.Ort.Y, unten.Z, 4);
            Assert.Equal(StadtSzene.Hoehe.Gehweg + 0.012f, unten.Y, 4);
            // so hoch wie die Spielfigur
            var oben = Vector3.Transform(new Vector3((fm.Min.X + fm.Max.X) / 2, fm.Max.Y, (fm.Min.Z + fm.Max.Z) / 2), lagen[i]);
            Assert.Equal(Figur.StadtHoehe, oben.Y - unten.Y, 3);
        }
        // fahren, bis ein Bus haelt und eine Figur einsteigt (hoechstens 30 Spielminuten echte Zeit)
        Verkehr.Wartend? weg = null;
        var bis = 30 * 60 * 60;
        for (var s = 0; s < bis && weg is null; s++)
        {
            takt.Weiter(BewegtTakt.Schritt, -1000f, -1000f, draussen: true);
            weg = v.Wartende.Take(erwartet).FirstOrDefault(w => !v.Sichtbar(w));
        }
        Assert.NotNull(weg);
        var eingestiegen = v.Zeit;
        Assert.Equal(Verkehr.WiederkommenSekunden, weg.WegBis - eingestiegen, 3);
        Assert.Equal(erwartet - 1, LeuteAnsicht.WartendeLagen(v, grafik, false, lagen));
        // Gegenprobe: die fehlende Figur ist nicht unter den Lagen
        bool Steht(Matrix4x4 l)
        {
            var f = Vector3.Transform(new Vector3((fm.Min.X + fm.Max.X) / 2, fm.Min.Y, (fm.Min.Z + fm.Max.Z) / 2), l);
            return Math.Abs(f.X - weg.Ort.X) < 1e-3f && Math.Abs(f.Z - weg.Ort.Y) < 1e-3f;
        }
        Assert.DoesNotContain(lagen.Take(erwartet - 1), Steht);
        while (v.Zeit < weg.WegBis - (2 * BewegtTakt.Schritt))
        {
            takt.Weiter(BewegtTakt.Schritt, -1000f, -1000f, draussen: true);
        }
        Assert.False(v.Sichtbar(weg));
        while (v.Zeit < weg.WegBis + (2 * BewegtTakt.Schritt))
        {
            takt.Weiter(BewegtTakt.Schritt, -1000f, -1000f, draussen: true);
        }
        Assert.True(v.Sichtbar(weg));
        Assert.Contains(lagen.Take(LeuteAnsicht.WartendeLagen(v, grafik, false, lagen)), Steht);
    }

    /// <summary>Auswahl wie der eine Aufruf der Autos der App: nach den gezeigten Fahrzeugen, zusammen hoechstens 16; "halb" = jedes zweite Auto, Busse immer.</summary>
    [Fact]
    public void Wartende_PlatzImAufrufDerAutos_WieDieApp()
    {
        var szene = SchrankenTests.SzeneNeu.Value;
        var v = Verkehr.Fuer(szene);
        foreach (var halb in (bool[])[false, true])
        {
            Assert.Equal(FestVerkehr.Gezeigt(v, halb).Count, LeuteAnsicht.GezeigteFahrzeuge(v, halb));
        }
        Assert.True(LeuteAnsicht.GezeigteFahrzeuge(v, true) < LeuteAnsicht.GezeigteFahrzeuge(v, false));
        // Gegenprobe: zu viele Fahrzeuge = kein Platz, keine Wartenden (wie die App: anzahl = min(Autos + Wartende, 16))
        var voll = Verkehr.Fuer(szene);
        while (voll.Autos.Count < LeuteAnsicht.AutosHoechstens)
        {
            voll.Autos.Add(voll.Autos[0]);
        }
        Assert.Equal(0, LeuteAnsicht.WartendeLagen(voll, szene.Grafik!, false, new Matrix4x4[voll.Wartende.Count]));
        // Festgestalten (eigener Verkehr ohne Bus): keine Wartenden
        Assert.Empty(FestVerkehr.VerkehrFuer(szene, FestVerkehr.Satz.Halloween).Wartende);
    }

    /// <summary>
    /// Die App nimmt fuer Wartende ab <see cref="Grafikwerte.FernAb"/> die Fernform; die Spielkamera draussen kommt aber nie so weit
    /// (hoechstens <see cref="Core.Spiel.SpielKamera.AbstandMax"/>), darum zeichnet der Godot-Teil nur das nahe Netz. Wird die Kamera
    /// einmal weiter, wird dieser Test rot (dann Fernform wie die App einbauen).
    /// </summary>
    [Fact]
    public void Wartende_Fernform_KommtImSpielNieVor()
    {
        foreach (var w in (Grafikwerte[])[Grafikstufen.Niedrig, Grafikstufen.Mittel, Grafikstufen.Hoch])
        {
            Assert.False(w.Fern(Core.Spiel.SpielKamera.AbstandMax));
        }
        // Gegenprobe: die Regel selbst kennt die Fernform
        Assert.True(Grafikstufen.Niedrig.Fern(Grafikstufen.FernAbNiedrig + 0.1f));
    }

    [Fact]
    public void JeBild_KeineNeuenObjekte()
    {
        var szene = SchrankenTests.SzeneNeu.Value;
        var v = Verkehr.Fuer(szene);
        var lagen = new Matrix4x4[v.Wartende.Count];
        var (_, innen) = SpielSitzenTests.AlleRaeume().First(r => r.Innen.Personen.Count > 0);
        // einschwingen
        _ = LeuteAnsicht.WartendeLagen(v, szene.Grafik!, true, lagen);
        _ = LeuteAnsicht.PersonLage(innen, innen.Personen[0], 1f, 1f);
        var vorher = GC.GetAllocatedBytesForCurrentThread();
        var summe = 0f;
        for (var i = 0; i < 1000; i++)
        {
            summe += LeuteAnsicht.WartendeLagen(v, szene.Grafik!, (i & 1) == 0, lagen);
            for (var p = 0; p < innen.Personen.Count; p++)
            {
                summe += LeuteAnsicht.PersonLage(innen, innen.Personen[p], i * 0.01f, 2f).M41;
            }
        }
        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - vorher);
        Assert.NotEqual(0f, summe);
    }
}
