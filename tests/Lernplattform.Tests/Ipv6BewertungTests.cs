using System.Text;
using System.Text.Json.Nodes;
using Lernplattform.Core.Pruefung.Echt;

namespace Lernplattform.Tests;

/// <summary>
/// U525 (Weisung P12-773 A1, U0 baut): IPv6-Adressen und -Praefixe in der Uebungsbewertung. Abnahmesaetze: (1) kurze,
/// lange und gemischte Schreibweise sowie Gross/Klein gelten gleich; (2) die Praefixlaenge muss stimmen; (3) eine falsche
/// Adresse bleibt falsch; (4) das gilt fuer Lueckenfelder und offene Tabellenzellen (Feld- bzw. Zellenart "ipv6", ab Format 7);
/// (5) aeltere Formate kennen "ipv6" nicht (klarer Ladefehler), und eine Loesung, die keine IPv6-Angabe ist, wird abgewiesen.
/// </summary>
public class Ipv6BewertungTests
{
    // -- (1) bis (3) Vergleich ------------------------------------------------------------------------------

    [Theory]
    [InlineData("2001:db8:acad:10::/64", "2001:db8:acad:10::/64")]
    [InlineData("2001:0db8:acad:0010:0000:0000:0000:0000/64", "2001:db8:acad:10::/64")]
    [InlineData("2001:db8:acad:10:0:0:0:0/64", "2001:db8:acad:10::/64")]
    [InlineData("2001:0DB8:ACAD:0010::/64", "2001:db8:acad:10::/64")]
    [InlineData(" 2001:db8:acad:10:: /64 ", "2001:db8:acad:10::/64")]
    [InlineData("2001:db8:acad:10::/ 64", "2001:db8:acad:10::/64")]
    [InlineData("2001:0db8:acad:0010:0000:0000:0000:0001", "2001:db8:acad:10::1")]
    [InlineData("2001:db8:acad:10::0001", "2001:db8:acad:10::1")]
    [InlineData("FE80::1", "fe80::1")]
    [InlineData("::", "::")]
    [InlineData("::/0", "::/0")]
    [InlineData("::ffff:192.0.2.1", "::ffff:192.0.2.1")]
    [InlineData("0:0:0:0:0:ffff:c000:0201", "::ffff:192.0.2.1")]
    [InlineData("2001:db8:0:0:1:0:0:1", "2001:db8::1:0:0:1")]
    // UP-13 Auflage 4 (RFC 5952): eine einzelne Nullgruppe wird nie zu "::", die laengste Nullfolge gewinnt,
    // eine gemappte Adresse in Grossschrift gleicht der kleinen Form
    [InlineData("2001:db8:0:1:1:1:1:1", "2001:db8:0:1:1:1:1:1")]
    [InlineData("2001:0:0:1:0:0:0:1", "2001:0:0:1::1")]
    [InlineData("::FFFF:C000:201", "::ffff:192.0.2.1")]
    [InlineData("::FFFF:C000:201/128", "::ffff:192.0.2.1/128")]
    public void Normal_KurzLangGemischtUndGrossKlein_GleicheForm(string eingabe, string erwartet) =>
        Assert.Equal(erwartet, EchtBewertung.Normal(EchtSaetze.ArtIpv6, eingabe));

    [Theory]
    [InlineData("")]
    [InlineData("192.168.1.1")]                 // IPv4 allein
    [InlineData("2001:db8::g")]                 // kein Hex-Zeichen
    [InlineData("2001:db8::1::2")]              // zweimal "::"
    [InlineData("2001:db8:1:2:3:4:5:6:7")]      // neun Gruppen
    [InlineData("2001:00db8::1")]               // Gruppe mit fuenf Stellen
    [InlineData("fe80::1%eth0")]                // Zone
    [InlineData("[2001:db8::1]")]               // Klammern
    [InlineData("2001:db8::/129")]              // Praefix zu lang
    [InlineData("2001:db8::/")]                 // Laenge fehlt
    [InlineData("2001:db8::/-1")]
    [InlineData("2001:db8::/64/64")]
    [InlineData("2001:db8::/0064")]
    [InlineData("2001:db8::/064")]               // UP-13 Auflage 3: fuehrende Null in der Laenge immer abweisen
    [InlineData("2001:db8::/00")]
    [InlineData("1:2:3:4:5:6:7::8")]              // "::" fuer null Gruppen bei schon acht Gruppen
    public void Normal_Ungueltig_IstNull(string eingabe) => Assert.Null(EchtBewertung.Normal(EchtSaetze.ArtIpv6, eingabe));

    [Fact]
    public void Passt_PraefixlaengeMussStimmen_FalscheAdresseBleibtFalsch()
    {
        string[] loesung = ["2001:db8:acad:10::/64"];
        Assert.True(EchtBewertung.Passt(EchtSaetze.ArtIpv6, "2001:0DB8:ACAD:0010:0:0:0:0/64", loesung));
        Assert.False(EchtBewertung.Passt(EchtSaetze.ArtIpv6, "2001:db8:acad:10::/48", loesung));     // andere Laenge
        Assert.False(EchtBewertung.Passt(EchtSaetze.ArtIpv6, "2001:db8:acad:10::", loesung));        // Laenge fehlt
        Assert.False(EchtBewertung.Passt(EchtSaetze.ArtIpv6, "2001:db8:acad:20::/64", loesung));     // falsches Netz
        Assert.False(EchtBewertung.Passt(EchtSaetze.ArtIpv6, "2001:db8:acad:10::1/64", loesung));    // Adresse statt Netz
        Assert.False(EchtBewertung.Passt(EchtSaetze.ArtIpv6, "2001:db8:aca:d10::/64", loesung));     // Gruppen verschoben
        Assert.False(EchtBewertung.Passt(EchtSaetze.ArtIpv6, "", loesung));
        string[] adresse = ["2001:db8:acad:10::1"];
        Assert.True(EchtBewertung.Passt(EchtSaetze.ArtIpv6, "2001:0db8:acad:0010::0001", adresse));
        Assert.False(EchtBewertung.Passt(EchtSaetze.ArtIpv6, "2001:db8:acad:10::1/64", adresse));     // Laenge zu viel
        Assert.False(EchtBewertung.Passt(EchtSaetze.ArtIpv6, "2001:db8:acad:10::10", adresse));
        // Gegenprobe: als Text verglichen gilt nur die woertliche Schreibweise
        Assert.False(EchtBewertung.Passt("text", "2001:0db8:acad:0010::0001", adresse));
    }

    // -- (4) Lueckenfeld und Tabellenzelle in einer Uebungsaufgabe ------------------------------------------

    private static UebungBestand Mit(Action<JsonArray> teile)
    {
        var json = (JsonObject)JsonNode.Parse(Uebung2026.ProbeDatei())!;
        teile((JsonArray)json["aufgaben"]![0]!["aufgabe"]!["teile"]!);
        return Uebung2026.Laden(Encoding.UTF8.GetBytes(json.ToJsonString()));
    }

    private static JsonObject Zelle(string loesung, string? art = EchtSaetze.ArtIpv6)
    {
        var z = new JsonObject { ["loesung"] = new JsonArray(loesung), ["punkte"] = 2 };
        if (art is not null)
        {
            z["art"] = art;
        }
        return z;
    }

    private static void Ipv6Teile(JsonArray teile, string? zellenArt = EchtSaetze.ArtIpv6, string feldArt = EchtSaetze.ArtIpv6,
        string feldLoesung = "2001:db8:acad:10::1")
    {
        teile[3]!["antwort"] = new JsonObject
        {
            ["form"] = "tabelle",
            ["spalten"] = new JsonArray("VLAN", "Präfix (/64)"),
            ["zeilen"] = new JsonArray(new JsonArray("10", Zelle("2001:db8:acad:10::/64", zellenArt)),
                new JsonArray("20", Zelle("2001:db8:acad:20::/64", zellenArt))),
        };
        var f = (JsonObject)teile[7]!;
        f["antwort"] = new JsonObject
        {
            ["form"] = "luecke",
            ["felder"] = new JsonArray(
                new JsonObject { ["name"] = "Gateway VLAN 10", ["art"] = feldArt, ["loesung"] = new JsonArray(feldLoesung), ["punkte"] = 1 },
                new JsonObject { ["name"] = "Gateway VLAN 20", ["art"] = EchtSaetze.ArtIpv6, ["loesung"] = new JsonArray("2001:db8:acad:20::1"), ["punkte"] = 1 }),
        };
    }

    [Fact]
    public void Uebung_FeldUndZelle_Ipv6_GenormtBewertet()
    {
        var bestand = Mit(t => Ipv6Teile(t));
        Assert.Empty(bestand.Fehler);
        var aufgabe = Assert.Single(bestand.Aufgaben).Aufgabe;
        var b = aufgabe.Teile.First(t => t.Nr == "b");
        var f = aufgabe.Teile.First(t => t.Nr == "f");
        Assert.All(b.Antwort.Tabelle.SelectMany(z => z).Where(z => z.Offen), z => Assert.Equal(EchtSaetze.ArtIpv6, z.Art));
        var zustand = new JsonObject
        {
            ["antworten"] = new JsonObject
            {
                [EchtBewertung.Feld(1, "b", EchtBewertung.Zelle(0, 1))] = "2001:0DB8:ACAD:0010:0000:0000:0000:0000 /64",
                [EchtBewertung.Feld(1, "b", EchtBewertung.Zelle(1, 1))] = "2001:db8:acad:20::/48",
                [EchtBewertung.Feld(1, "f", EchtBewertung.Luecke(0))] = "2001:0db8:acad:0010::0001",
            },
        };
        var wb = EchtBewertung.Teil(zustand, 1, b);
        Assert.Equal([true, false], wb.Felder);
        Assert.Equal(2, wb.Programm);
        var wf = EchtBewertung.Teil(zustand, 1, f);
        Assert.Equal([true, false], wf.Felder);
        Assert.Equal(1, wf.Programm);
    }

    [Fact]
    public void Gegenprobe_ZelleOhneArt_BleibtTextvergleich()
    {
        var bestand = Mit(t => Ipv6Teile(t, zellenArt: null));
        Assert.Empty(bestand.Fehler);
        var b = Assert.Single(bestand.Aufgaben).Aufgabe.Teile.First(t => t.Nr == "b");
        Assert.All(b.Antwort.Tabelle.SelectMany(z => z).Where(z => z.Offen), z => Assert.Equal("text", z.Art));
        var zustand = new JsonObject
        {
            ["antworten"] = new JsonObject { [EchtBewertung.Feld(1, "b", EchtBewertung.Zelle(0, 1))] = "2001:0db8:acad:0010::/64" },
        };
        Assert.Equal([false, false], EchtBewertung.Teil(zustand, 1, b).Felder);
    }

    // -- (5) Ladepruefung --------------------------------------------------------------------------------------

    [Fact]
    public void Ladepruefung_LoesungKeineIpv6_UndUnbekannteZellenart_Abgewiesen()
    {
        Assert.Contains("passt nicht zur Feldart ipv6", Assert.Single(Mit(t => Ipv6Teile(t, feldLoesung: "192.168.1.1")).Fehler).Meldung,
            StringComparison.Ordinal);
        var kaputteZelle = Mit(t =>
        {
            Ipv6Teile(t);
            t[3]!["antwort"]!["zeilen"]![0]![1]!["loesung"] = new JsonArray("2001:db8::/129");
        });
        Assert.Contains("passt nicht zur Zellenart ipv6", Assert.Single(kaputteZelle.Fehler).Meldung, StringComparison.Ordinal);
        Assert.Contains("unbekannte Zellenart \"zahl\"", Assert.Single(Mit(t => Ipv6Teile(t, zellenArt: "zahl")).Fehler).Meldung, StringComparison.Ordinal);
        Assert.Contains("unbekannte Feldart \"ipv7\"", Assert.Single(Mit(t => Ipv6Teile(t, feldArt: "ipv7")).Fehler).Meldung, StringComparison.Ordinal);
    }

    [Fact]
    public void AelteresFormat_KenntIpv6Nicht()
    {
        Assert.DoesNotContain(EchtSaetze.ArtIpv6, EchtSaetze.FeldArten);
        Assert.Contains(EchtSaetze.ArtIpv6, EchtSaetze.FeldArten7);
        var zelle = new JsonObject { ["loesung"] = new JsonArray("2001:db8::/64"), ["art"] = EchtSaetze.ArtIpv6 };
        Assert.Contains("unbekannte Zellenart", Assert.Throws<EchtLadefehler>(() => EchtSaetze.Zelle(zelle, "Probe", 6)).Message, StringComparison.Ordinal);
        Assert.Equal(EchtSaetze.ArtIpv6, EchtSaetze.Zelle(zelle, "Probe", 7).Art);
        Assert.Equal("text", EchtSaetze.Zelle(new JsonObject { ["loesung"] = new JsonArray("x") }, "Probe", 6).Art);
    }
}
