using System.Numerics;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.GodotTeil;

namespace Lernplattform.Tests;

/// <summary>
/// Phase 3 Welle 3a T3 (Plan P3, Teil P3-Z): was der Godot-Teil vom Zug und von der Schranke zeichnet (<see cref="ZugAnsicht"/>).
/// Abnahmesaetze: Z1 der Zug faehrt sichtbar: Lagen der Wagen in Godot = Lagen der Engine (<see cref="Zugbahn.Lagen"/>) an jeder Front,
/// die Netze sind die der App (<see cref="StadtSzene.ZugNetze"/>, mit Zuglicht; seit A 1.58.3 ohne verdeckte Flaechen gleicher Ebene, <see cref="ZugEbenen"/>); Z2 ohne Front oder drinnen kein Zug; Z3 der Baum jeder
/// Stelle steht an <see cref="Bahnuebergang.Kreuz.BaumLage"/>(Zu) der Engine, ueber einen ganzen Stundenzug plus Grenze und an
/// mehreren Spieltagen; Z4 die Lichter leuchten genau, wenn die Engine <see cref="Schranken.Stelle.LichtAn"/> sagt, sonst dunkel (auch
/// nachts bei offener Schranke); Z5 leuchtende und dunkle Lichter haben dieselbe Form, leuchtend tags hellrot ohne Marke und nachts mit
/// Nachtmarke (Entwurf v2), dunkel dunkelrot ohne Marke; Z6 je Bild keine neuen Objekte.
/// </summary>
public sealed class GodotP3ZugTests
{
    private static int Bits(float f) => BitConverter.SingleToInt32Bits(f);

    private static bool Gleich(in Matrix4x4 a, in Matrix4x4 b)
    {
        for (var r = 0; r < 4; r++)
        {
            for (var c = 0; c < 4; c++)
            {
                if (Bits(a[r, c]) != Bits(b[r, c]))
                {
                    return false;
                }
            }
        }
        return true;
    }

    /// <summary>Fehler der Ansicht gegen die Stellen der Engine (Baum, Licht an/aus, Zahl); 0 = alles gleich.</summary>
    private static int Fehler(ZugAnsicht a, Schranken sch)
    {
        var fehler = 0;
        var jeGruppe = new int[a.BaumLaengen.Count];
        var an = 0;
        var aus = 0;
        foreach (var s in sch.Stellen)
        {
            var g = a.BaumLaengen.ToList().IndexOf(s.Kreuz.Baum);
            if (g < 0 || jeGruppe[g] >= a.BaumZahl(g) || !Gleich(a.BaumLagen(g)[jeGruppe[g]++], s.Kreuz.BaumLage(s.Zu)))
            {
                fehler++;
            }
            if (s.LichtAn)
            {
                fehler += an < a.AnZahl && Gleich(a.AnLagen[an], s.Kreuz.Lage) ? 0 : 1;
                an++;
            }
            else
            {
                fehler += aus < a.AusZahl && Gleich(a.AusLagen[aus], s.Kreuz.Lage) ? 0 : 1;
                aus++;
            }
        }
        fehler += Math.Abs(an - a.AnZahl) + Math.Abs(aus - a.AusZahl);
        for (var g = 0; g < jeGruppe.Length; g++)
        {
            fehler += Math.Abs(jeGruppe[g] - a.BaumZahl(g));
        }
        return fehler;
    }

    [Fact]
    public void Zug_LagenUndNetze_WieDieEngine()
    {
        var szene = SchrankenTests.SzeneNeu.Value;
        var bahn = szene.Zug!;
        var a = new ZugAnsicht(szene);
        // Z1: Netze der App (mit Zuglicht nachts), seit A 1.58.3 ohne verdeckte Flaechen gleicher Ebene (Sammelliste 572,
        // Bildgleichheit prueft ZugEbenenTests)
        var app = szene.ZugNetze();
        Assert.Equal(bahn.Wagen.Count, a.Wagen.Count);
        for (var k = 0; k < app.Count; k++)
        {
            var soll = ZugEbenen.OhneVerdeckte(app[k], out _);
            Assert.Equal(soll.Ecken, a.Wagen[k].Ecken);
            Assert.Equal(soll.Indizes, a.Wagen[k].Indizes);
        }
        Assert.Contains(a.Wagen.SelectMany(n => n.Ecken.Where((_, i) => i % Netz.Zahlen == 6)), r => r > 3.5f);
        // ganzer Stundenzug plus 2 s Grenze: an jeder Front die Lagen der Engine
        var erwartet = new Matrix4x4[bahn.Wagen.Count];
        var gezeigt = 0;
        double? weg = null;
        for (var t = 0.0; t < 300 && (weg is null || t < weg + 2); t += 1.0 / 60)
        {
            var vorne = bahn.Durchzug(t);
            a.Rechnen(vorne, null, draussen: true);
            if (vorne is not { } v)
            {
                Assert.Equal(0, a.WagenZahl);
                weg ??= gezeigt > 0 ? t : null;
                continue;
            }
            gezeigt++;
            bahn.Lagen(szene, v, erwartet);
            Assert.Equal(bahn.Wagen.Count, a.WagenZahl);
            for (var k = 0; k < erwartet.Length; k++)
            {
                Assert.True(Gleich(erwartet[k], a.WagenLagen[k]), $"Wagen {k} bei Front {v}");
            }
        }
        Assert.True(gezeigt > 60, $"Zug nur {gezeigt} Schritte zu sehen");
        // Z2: drinnen kein Zug, ohne Front kein Zug
        a.Rechnen(bahn.HaltVorne, null, draussen: false);
        Assert.Equal(0, a.WagenZahl);
        a.Rechnen(null, null, draussen: true);
        Assert.Equal(0, a.WagenZahl);
        // am Halt genau die Lagen der stehenden Stuecke (wie die App)
        a.Rechnen(bahn.HaltVorne, null, draussen: true);
        for (var k = 0; k < bahn.Wagen.Count; k++)
        {
            Assert.True(Gleich(szene.Stuecke[bahn.StueckeVon + k].Lage, a.WagenLagen[k]));
        }
    }

    [Fact]
    public void Schranke_BaumUndLichter_WieDieEngine_UeberStundenzuegeUndSpieltage()
    {
        var szene = SchrankenTests.SzeneNeu.Value;
        var bahn = szene.Zug!;
        var a = new ZugAnsicht(szene);
        Assert.Equal(6, szene.Andreaskreuze.Count(k => k.Beweglich));
        // drei "Spieltage": je ein Stundenzug ganz durch plus Pause, die Schranken laufen durch (wie im Spiel ohne Neubau)
        var verkehr = Verkehr.Fuer(szene);
        var sch = verkehr.Schranken!;
        var zu = 0;
        var blinkAn = 0;
        var dunkelOffen = 0;
        for (var tag = 0; tag < 3; tag++)
        {
            var t = 0.0;
            var warDa = false;
            // Zug ganz durch, danach die Grenze: 10 s (Heben 2 s plus Reserve)
            for (var nach = 0.0; nach < 10; t += BewegtTakt.Schritt)
            {
                var vorne = bahn.Durchzug(t);
                warDa |= vorne is not null;
                if (warDa && vorne is null)
                {
                    nach += BewegtTakt.Schritt;
                }
                sch.Weiter(BewegtTakt.Schritt, vorne);
                a.Rechnen(vorne, sch, draussen: true);
                Assert.Equal(0, Fehler(a, sch));
                zu += sch.Stellen.Count(s => s.Zu >= 1f);
                blinkAn += a.AnZahl;
                if (sch.Stellen.All(s => s.Offen))
                {
                    // Z4: offen = alle Lichter dunkel (auch nachts: dunkles Netz ohne Marke)
                    Assert.Equal(0, a.AnZahl);
                    dunkelOffen++;
                }
            }
            Assert.All(sch.Stellen, s => Assert.True(s.Offen, "nach dem Zug wieder offen"));
            Assert.Equal(sch.Stellen.Count, a.AusZahl);
            Assert.Equal(sch.Stellen.Count, a.BaumLagen(0).Length);
        }
        Assert.True(zu > 0, "Schranke war nie ganz zu");
        Assert.True(blinkAn > 0, "Lichter haben nie geleuchtet");
        Assert.True(dunkelOffen > 0);
        // drinnen nichts
        a.Rechnen(bahn.HaltVorne, sch, draussen: false);
        Assert.Equal(0, a.AnZahl + a.AusZahl + a.WagenZahl + Enumerable.Range(0, a.BaumLaengen.Count).Sum(a.BaumZahl));
    }

    [Fact]
    public void Gegenprobe_VeralteteSchranken_FindetFehler()
    {
        var szene = SchrankenTests.SzeneNeu.Value;
        var bahn = szene.Zug!;
        var a = new ZugAnsicht(szene);
        var echt = Verkehr.Fuer(szene).Schranken!;
        var alt = Verkehr.Fuer(szene).Schranken!;
        var fehler = 0;
        for (var t = 0.0; t < 40; t += BewegtTakt.Schritt)
        {
            var vorne = bahn.Durchzug(t);
            echt.Weiter(BewegtTakt.Schritt, vorne);
            // Fehlerart "zeichnet einen alten Stand": die Ansicht liest Schranken, die eine Sekunde zurueck sind
            alt.Weiter(BewegtTakt.Schritt, bahn.Durchzug(t - 1));
            a.Rechnen(vorne, alt, draussen: true);
            fehler += Fehler(a, echt);
        }
        Assert.True(fehler > 100, $"Gegenprobe fand nur {fehler} Fehler");
    }

    [Fact]
    public void Lichter_GleicheForm_TagHellrot_NachtMitMarke_AusDunkelOhneMarke()
    {
        var a = new ZugAnsicht(SchrankenTests.SzeneNeu.Value);
        var aus = a.LichterAus;
        Assert.Equal(Bahnuebergang.LichterNetz().Ecken, aus.Ecken);
        foreach (var (an, farbe) in new[] { (a.LichterAnTag, ZugAnsicht.TagRot), (a.LichterAnNacht, Bahnuebergang.Licht + new Vector3(Nachtlicht.Marke)) })
        {
            Assert.Equal(aus.AnzahlEcken, an.AnzahlEcken);
            Assert.Equal(aus.Indizes, an.Indizes);
            Assert.Equal(2 * ZugAnsicht.QuaderEcken, an.AnzahlEcken);
            for (var e = 0; e < an.AnzahlEcken; e++)
            {
                // gleiche Form (Ort und Normale bitgleich)
                for (var z = 0; z < 6; z++)
                {
                    Assert.Equal(Bits(aus.Ecken[(e * Netz.Zahlen) + z]), Bits(an.Ecken[(e * Netz.Zahlen) + z]));
                }
                Assert.Equal(farbe, new Vector3(an.Ecken[(e * Netz.Zahlen) + 6], an.Ecken[(e * Netz.Zahlen) + 7], an.Ecken[(e * Netz.Zahlen) + 8]));
                // dunkel: Farbe des Bahnuebergangs ohne Marke (nachts nicht leuchtend)
                Assert.Equal(Bahnuebergang.Licht, new Vector3(aus.Ecken[(e * Netz.Zahlen) + 6], aus.Ecken[(e * Netz.Zahlen) + 7], aus.Ecken[(e * Netz.Zahlen) + 8]));
            }
        }
        // die Tagfarbe traegt keine Marke und ist nicht die Lichtfarbe (sonst wuerde sie nachts anders leuchten)
        Assert.True(ZugAnsicht.TagRot.X < 3.5f && Vector3.Distance(ZugAnsicht.TagRot, Bahnuebergang.Licht) > 0.02f);
        // Gegenprobe: ein Netz mit anderer Form faellt auf
        var anders = ZugAnsicht.Umgefaerbt(Bahnuebergang.BaumNetz(0.5f), ZugAnsicht.TagRot, false);
        Assert.NotEqual(aus.AnzahlEcken, anders.AnzahlEcken);
    }

    [Fact]
    public void JeBild_KeineNeuenObjekte()
    {
        var szene = SchrankenTests.SzeneNeu.Value;
        var bahn = szene.Zug!;
        var a = new ZugAnsicht(szene);
        var sch = Verkehr.Fuer(szene).Schranken!;
        for (var t = 0.0; t < 5; t += BewegtTakt.Schritt)
        {
            sch.Weiter(BewegtTakt.Schritt, bahn.Durchzug(t));
            a.Rechnen(bahn.Durchzug(t), sch, true);
        }
        var vor = GC.GetAllocatedBytesForCurrentThread();
        for (var t = 5.0; t < 60; t += BewegtTakt.Schritt)
        {
            var vorne = bahn.Durchzug(t);
            sch.Weiter(BewegtTakt.Schritt, vorne);
            a.Rechnen(vorne, sch, true);
        }
        var neu = GC.GetAllocatedBytesForCurrentThread() - vor;
        Assert.True(neu < 512, $"{neu} Byte in 3300 Bildern");
    }
}
