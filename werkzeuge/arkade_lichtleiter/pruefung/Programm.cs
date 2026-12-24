using Lernplattform.GodotSpiel.Arkade.SideScroller;
using Lichtleiter.Werkzeug;

// Aufruf: dotnet run -- <Paketordner> [ruhig|normal <aufzeichnung> [<mission>]]. Rueckgabe 0 = alles gruen. Mit Aufzeichnung: schreibt die Eingaben
// des automatischen Spielers fuer --wiedergabe im Spiel.
var ordner = args[0];
var werte = Werte.Lesen(File.ReadAllText(Path.Combine(ordner, "werte.json")));
var missionen = Directory.GetFiles(Path.Combine(ordner, "abschnitte"), "*.json").Order(StringComparer.Ordinal)
    .Select(d => (Name: Path.GetFileNameWithoutExtension(d), Abschnitt: Abschnitt.Lesen(File.ReadAllText(d)))).ToList();
var abschnitt = missionen[0].Abschnitt;
using var schildtexte = System.Text.Json.JsonDocument.Parse(File.ReadAllText(Path.Combine(ordner, "schilder.json")));
var rot = 0;
var daneben = 0;

void Pruefe(string was, bool gut, string wert)
{
    rot += gut ? 0 : 1;
    Console.WriteLine($"{(gut ? "gruen" : "FEHLER")}: {was}: {wert}");
}

(Regeln R, Dictionary<Ereignis, int> Zahl) Spiele(bool ruhig, Func<Regeln, Eingabe> wer)
{
    var r = new Regeln(abschnitt, werte, ruhig);
    var zahl = new Dictionary<Ereignis, int>();
    while (r.Ausgang == Ausgang.Laeuft)
    {
        foreach (var m in r.Schritt(wer(r)))
        {
            zahl[m.Art] = zahl.GetValueOrDefault(m.Art) + 1;
            daneben += m is { Art: Ereignis.MineKnall, Text: "daneben" } ? 1 : 0;
        }
        Unversehrt(r);
    }
    return (r, zahl);
}

void Unversehrt(Regeln r)
{
    if (!float.IsFinite(r.BootX + r.BootY) || r.BootX < r.Links || r.BootX > r.Rechts || r.BootY < abschnitt.KabelHoehe(r.BootX) + werte.MindestHoehe - 0.001f
        || r.BootY > werte.FeldHoehe || r.Balken < 0 || r.Balken > werte.Balken || r.Brueche.Any(b => b.Fortschritt is < 0 or > 1)
        || r.Minen.Count(m => m.Zustand == MinenZustand.AmArm) > 1 || r.Krabben.Any(k => k.Schnitte > werte.KrabbeSchnitte))
    {
        throw new InvalidOperationException($"Spiel ausserhalb seiner Regeln bei {r.Zeit:0.00} s");
    }
}

static string Kurz((Regeln R, Dictionary<Ereignis, int> Z) e) =>
    $"{e.R.Ausgang} nach {e.R.Zeit:0} s, Balken {e.R.Balken}, Punkte {e.R.Punkte}, " + string.Join(" ", e.Z.OrderBy(z => z.Key).Select(z => $"{z.Key}={z.Value}"));

if (args.Length >= 3)
{
    abschnitt = missionen.Single(m => args.Length == 3 ? m == missionen[0] : m.Name == args[3]).Abschnitt;
    var zeilen = new List<string> { args[1] };
    var spieler = new Automatik();
    var e = Spiele(args[1] == "ruhig", r =>
    {
        var ein = spieler.Naechste(r);
        zeilen.Add(Aufzeichnung.Schreiben(ein));
        return ein;
    });
    File.WriteAllLines(args[2], zeilen);
    Console.WriteLine("Aufzeichnung: " + Kurz(e));
    return 0;
}

foreach (var (mission, a) in missionen)
{
    abschnitt = a;
    foreach (var ruhig in new[] { true, false })
    {
        var stufe = ruhig ? "Ruhig" : "Normal";
        foreach (var reaktion in new[] { 15, 30 })
        {
            var bot = new Automatik(reaktion);
            var e = Spiele(ruhig, bot.Naechste);
            Pruefe($"{mission}: {stufe}, automatischer Spieler mit {reaktion / 60.0:0.00} s Reaktion schafft es", e.R.Ausgang == Ausgang.Geschafft, Kurz(e));
            Pruefe($"{mission}: {stufe}, Dauer 2 bis 3 Minuten", e.R.Zeit is >= 120 and <= 180, $"{e.R.Zeit:0} s");
        }
        var nichts = Spiele(ruhig, _ => default);
        Pruefe($"{mission}: {stufe}, Gegenprobe: wer nichts tut, verliert", nichts.R.Ausgang == Ausgang.Verloren, Kurz(nichts));
        if (a.Vorkommen.Any(v => v.Verdeckt))
        {
            var taub = Spiele(ruhig, new Automatik(15, mitEcholot: false).Naechste);
            Pruefe($"{mission}: {stufe}, ohne Echolot findet man die verdeckten Brueche nicht", taub.R.Ausgang == Ausgang.Verloren && taub.Zahl.GetValueOrDefault(Ereignis.Entdeckt) == 0, Kurz(taub));
        }
        if (a.Vorkommen.Any(v => v.Art == "netz"))
        {
            var mit = Spiele(ruhig, new Automatik().Naechste);
            var ueber = a.Vorkommen.Where(v => v.Art == "netz" && a.Vorkommen.Any(b => b.Art == "bruch" && b.Meter == v.Meter)).Select(v => v.Meter).ToHashSet();
            var geflickt = mit.R.Brueche.Where(b => b.Geflickt && ueber.Contains(b.Meter)).ToList();
            Pruefe($"{mission}: {stufe}, unter einem Netz wird erst nach dem Aufschneiden geflickt", geflickt.Count > 0 && geflickt.All(b => mit.R.Netze.Single(n => n.X == b.Meter).Weg), $"{geflickt.Count} von {ueber.Count} Bruechen, {mit.Zahl.GetValueOrDefault(Ereignis.NetzWeg)} von {mit.R.Netze.Count} Netzen geschnitten");
        }
        if (a.Vorkommen.Any(v => v.Art == "anker"))
        {
            var mit = Spiele(ruhig, new Automatik().Naechste);
            Pruefe($"{mission}: {stufe}, das Echolot sprengt jede Ankerkette", mit.R.AlleAnker.All(k => k.Zustand == AnkerZustand.Gefallen && k.Glieder.All(g => g.Auf)), $"{mit.Zahl.GetValueOrDefault(Ereignis.AnkerFaellt)} von {mit.R.AlleAnker.Count} Ankern, {mit.Zahl.GetValueOrDefault(Ereignis.GliedAuf)} Glieder");
            // ohne Echolot kommt er auch dem schnellsten Flicker teuer
            var nie = Spiele(ruhig, new Automatik(15, mitEcholot: false).Naechste);
            Pruefe($"{mission}: {stufe}, ohne Echolot faellt kein Anker und er reisst mehr als doppelt so viel auf", nie.Zahl.GetValueOrDefault(Ereignis.AnkerFaellt) == 0 && nie.R.Punkte < mit.R.Punkte
                && nie.Zahl.GetValueOrDefault(Ereignis.NeuerBruch) > 2 * mit.Zahl.GetValueOrDefault(Ereignis.NeuerBruch), $"{nie.Zahl.GetValueOrDefault(Ereignis.NeuerBruch)} statt {mit.Zahl.GetValueOrDefault(Ereignis.NeuerBruch)} neue Brueche, {nie.R.Ausgang} mit {nie.R.Punkte} statt {mit.R.Punkte} Punkten");
        }
        var ohne = new Automatik(15, mitEcholot: false, kenntAlles: true);
        daneben = 0;
        var o = Spiele(ruhig, ohne.Naechste);
        Console.WriteLine($"Info: {mission}: {stufe} ohne Echolot: " + Kurz(o));
        // ohne Echolot kann nur eine geworfene Mine einen Gegner vertreiben
        var (wuerfe, treffer) = (o.Zahl.GetValueOrDefault(Ereignis.MineGeworfen), o.Zahl.GetValueOrDefault(Ereignis.GegnerWeg));
        if (a.Vorkommen.Any(v => v.Panzer))
        {
            // hier wirft er auch mal eine Mine nur weg, dafuer trifft ein Knall mehrere
            Pruefe($"{mission}: {stufe}, gezielt geworfene Minen treffen", wuerfe > 0 && treffer > 0 && daneben == 0, $"{wuerfe} Wuerfe, {treffer} Gegner, {daneben} daneben");
            foreach (var reaktion in new[] { 15, 30 })
            {
                var mit = Spiele(ruhig, new Automatik(reaktion).Naechste);
                var nie = Spiele(ruhig, new Automatik(reaktion, wirft: false).Naechste);
                Console.WriteLine($"Info: {mission}: {stufe} ohne Greifen von Minen, {reaktion / 60.0:0.00} s: " + Kurz(nie));
                Pruefe($"{mission}: {stufe}, {reaktion / 60.0:0.00} s Reaktion, Werfen lohnt sich", nie.Zahl.GetValueOrDefault(Ereignis.MineGeworfen) == 0 && mit.R.Punkte > nie.R.Punkte + werte.PunkteBalken, $"{mit.R.Punkte} statt {nie.R.Punkte} Punkte");
            }
        }
        else if (a.Vorkommen.Any(v => v.Art == "mine"))
        {
            Pruefe($"{mission}: {stufe}, geworfene Minen treffen", wuerfe > 0 && treffer == wuerfe && daneben == 0, $"{treffer} von {wuerfe}");
        }
    }

    // gleiche Eingaben = gleiches Spiel
    var b1 = new Automatik();
    var b2 = new Automatik();
    var (l1, l2) = (Spiele(false, b1.Naechste), Spiele(false, b2.Naechste));
    Pruefe(mission + ": gleiche Eingaben ergeben dasselbe Spiel", l1.R.Punkte == l2.R.Punkte && l1.R.BootX == l2.R.BootX && l1.R.BootY == l2.R.BootY, $"{l1.R.Punkte} Punkte");

    // Zufallseingaben: nichts darf aus den Regeln fallen (Unversehrt wirft)
    var laeufe = 0;
    for (var s = 0; s < 300; s++)
    {
        var z = new Random(s);
        var ein = default(Eingabe);
        Spiele(s % 2 == 0, r =>
        {
            if (z.Next(12) == 0)
            {
                ein = new Eingabe((z.NextSingle() * 2) - 1, (z.NextSingle() * 2) - 1, z.Next(2) == 0, z.Next(2) == 0, s % 3 == 0 ? (r.Links + (z.NextSingle() * 24), z.NextSingle() * 11) : null);
            }
            return ein;
        });
        laeufe++;
    }
    Pruefe(mission + ": Zufallseingaben bleiben in den Regeln", laeufe == 300, $"{laeufe} Spiele");

    // Maus (Nico 24.12.2026): Ring und geworfene Mine laufen genau durch den Punkt unter dem Zeiger, auch schraeg nach hinten
    var weitDaneben = 0f;
    var gezeigt = 0;
    foreach (var (dx, dy) in new[] { (7f, 0f), (5f, 3f), (5f, -2f), (-6f, 1f), (0f, -3f), (-3f, 3f) })
    {
        var r = new Regeln(a, werte, false);
        for (var i = 0; i < 60; i++)
        {
            r.Schritt(new Eingabe(0, i < 30 ? 0.3f : 0, false, false));
        }
        var ziel = (X: r.BootX + dx, Y: r.BootY + dy);
        r.Schritt(new Eingabe(0, 0, true, false, ziel));
        var naechst = float.MaxValue;
        var links = r.Links;
        for (var i = 0; i < 60 && r.Ringe.Count > 0; i++)
        {
            // der Ring wandert mit dem Bild, der Zeiger auch
            var (x, y) = (ziel.X + r.Links - links - r.Ringe[0].X, ziel.Y - r.Ringe[0].Y);
            naechst = MathF.Min(naechst, MathF.Sqrt((x * x) + (y * y)));
            r.Schritt(default);
        }
        weitDaneben = MathF.Max(weitDaneben, naechst);
        gezeigt++;
    }
    Pruefe(mission + ": Echolot laeuft zum Mauszeiger", weitDaneben < 0.5f, $"{gezeigt} Richtungen, hoechstens {weitDaneben:0.00} m daneben");

    // Hinweisschilder: jedes hat seinen Text (ob etwas davor liegt, prueft das Spiel selbst je Bild, siehe SchilderPruefung)
    var schilder = a.Vorkommen.Where(v => v.Art == "hinweis").OrderBy(v => v.Meter).ToList();
    var ohneText = schilder.Where(v => !schildtexte.RootElement.TryGetProperty(v.Text, out _)).Select(v => v.Text).ToList();
    Pruefe(mission + ": jedes Schild hat seinen Text", ohneText.Count == 0, ohneText.Count == 0 ? $"{schilder.Count} Schilder" : string.Join(" ", ohneText));

    // Minenknall: nur ab Wrackfeld trifft er alles in der Naehe (Riff und Tangwald bleiben, wie Nico sie gespielt hat)
    Pruefe(mission + ": Kettenknall nur ab Wrackfeld", a.Kettenknall == (a.Nummer >= 3), a.Kettenknall ? "an" : "aus");
}

// Maus: eine geworfene Mine fliegt durch den Punkt unter dem Zeiger, auch nach hinten
var wurfWeg = 0f;
foreach (var (dx, dy) in new[] { (7f, 1f), (6f, -1.5f), (-5f, 1f), (2f, 3f) })
{
    var r = new Regeln(Abschnitt.Lesen("{\"laenge\":80,\"tempo_ruhig\":2,\"tempo_normal\":2,\"wellen\":[0,1,0,1],\"vorkommen\":[{\"meter\":14,\"art\":\"mine\",\"hoehe\":5}]}"), werte, false);
    for (var i = 0; i < 900 && r.AmArm is null; i++)
    {
        var (mx, my) = (r.Minen[0].X - r.BootX, r.Minen[0].Y + 1 - r.BootY);
        r.Schritt(new Eingabe(Math.Clamp(mx, -1, 1), Math.Clamp(my, -1, 1), false, i % 2 == 0));
    }
    var naechst = float.MaxValue;
    if (r.AmArm is { } mine)
    {
        r.Schritt(default);
        var ziel = (X: mine.X + dx, Y: mine.Y + dy);
        r.Schritt(new Eingabe(0, 0, false, true, ziel));
        for (var i = 0; i < 90 && mine.Zustand == MinenZustand.Fliegt; i++)
        {
            naechst = MathF.Min(naechst, MathF.Sqrt(((mine.X - ziel.X) * (mine.X - ziel.X)) + ((mine.Y - ziel.Y) * (mine.Y - ziel.Y))));
            r.Schritt(default);
        }
    }
    wurfWeg = MathF.Max(wurfWeg, naechst);
}
Pruefe("Maus: geworfene Mine fliegt zum Zeiger", wurfWeg < 0.5f, $"4 Richtungen, hoechstens {wurfWeg:0.00} m daneben");

// Treibnetz: bremst das Boot, bis der Greifarm es aufschneidet
(float Weg, bool Offen) Durchs(bool mitNetz, bool schneiden)
{
    var netz = mitNetz ? "{\"meter\":16,\"art\":\"netz\",\"hoehe\":5}" : "";
    var r = new Regeln(Abschnitt.Lesen("{\"laenge\":80,\"tempo_ruhig\":2,\"tempo_normal\":2,\"wellen\":[0,1,0,1],\"vorkommen\":[" + netz + "]}"), werte, false);
    while (r.BootX < 14.6f)
    {
        r.Schritt(new Eingabe(1, Math.Clamp(5 - r.BootY, -1, 1), false, false));
    }
    var von = r.BootX;
    for (var i = 0; i < 90; i++)
    {
        r.Schritt(new Eingabe(1, 0, false, schneiden));
    }
    return (r.BootX - von, mitNetz && r.Netze[0].Weg);
}

var (frei, haengt, auf) = (Durchs(false, false), Durchs(true, false), Durchs(true, true));
Pruefe("Netz: bremst, aufgeschnitten ist der Weg frei", haengt.Weg < frei.Weg * 0.5f && !haengt.Offen && auf.Offen && auf.Weg > haengt.Weg * 1.4f, $"in 1,5 s frei {frei.Weg:0.0} m, im Netz {haengt.Weg:0.0} m, mit Schneiden {auf.Weg:0.0} m");

// Schleppanker: am Eisen prallt das Echolot ab, nur gelbe Glieder gehen auf; wer nicht trifft, wird ihn nach einigen Malen von selbst los
(Regeln R, int Abgeprallt) AmAnker(Func<Regeln, Anker, (float X, float Y)> ziel)
{
    var r = new Regeln(Abschnitt.Lesen("{\"laenge\":400,\"tempo_ruhig\":2,\"tempo_normal\":2,\"wellen\":[0,1,0,1],\"vorkommen\":[{\"meter\":24,\"art\":\"anker\",\"glieder\":[1,3]}]}"), werte with { Balken = 1000 }, false);
    var ab = 0;
    while (r.AlleAnker[0].Zustand is not (AnkerZustand.Gefallen or AnkerZustand.Weg))
    {
        var k = r.AlleAnker[0];
        ab += r.Schritt(new Eingabe(Math.Clamp(k.X - 6 - r.BootX, -1, 1), Math.Clamp(4 - r.BootY, -1, 1), k.Haengt, false, ziel(r, k))).Count(m => m.Art == Ereignis.AnkerAbprall);
    }
    return (r, ab);
}

var eisen = AmAnker((_, k) => (k.X, k.Hoch + 2));
Pruefe("Anker: unzerstoerbar, nach einigen Malen faehrt das Schiff weiter", eisen is { Abgeprallt: > 20 } && eisen.R.AlleAnker[0] is { Zustand: AnkerZustand.Weg } heil && heil.Glieder.All(g => g.Treffer == 0) && heil.Aufgesetzt == 2 + werte.AnkerGeduld, $"{eisen.Abgeprallt} Ringe abgeprallt, {eisen.R.AlleAnker[0].Aufgesetzt}-mal aufgesetzt");
var gelb = AmAnker((r, k) => r.GliedOrt(k, (k.Glieder.FirstOrDefault(g => !g.Auf) ?? k.Glieder[0]).Platz));
Pruefe("Anker: sind alle gelben Glieder offen, reisst die Kette", gelb.R.AlleAnker[0].Zustand == AnkerZustand.Gefallen && gelb.R.Punkte == (2 * werte.PunkteGegner) + werte.PunkteAnker, $"nach {gelb.R.AlleAnker[0].Aufgesetzt}-mal Aufsetzen, {gelb.R.Punkte} Punkte");

// Das U-Boot (Form, Kuppel, Lampe, Farben) und die Fische sind von Nico abgenommen und bleiben, wie sie sind
foreach (var zeile in File.ReadLines(Path.Combine(AppContext.BaseDirectory, "abgenommen.sha256")).Where(z => z.Length > 0 && z[0] != '#'))
{
    var (soll, datei) = (zeile[..64], zeile[66..]);
    var ist = Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(Path.Combine(ordner, "modelle", datei))));
    Pruefe("abgenommenes Modell unveraendert, " + datei, ist == soll, ist[..12]);
}

// Gegenproben: kaputte Paketdaten sind ein klarer Fehler
foreach (var (was, json) in new[]
{
    ("unbekannte Art", "{\"laenge\":10,\"tempo_ruhig\":1,\"tempo_normal\":1,\"wellen\":[0,1,0,1],\"vorkommen\":[{\"meter\":1,\"art\":\"hai\"}]}"),
    ("unbekanntes Feld", "{\"laenge\":10,\"tempo\":1}"),
    ("ohne Laenge", "{}"),
    ("Anker ohne gelbes Glied", "{\"laenge\":10,\"tempo_ruhig\":1,\"tempo_normal\":1,\"wellen\":[0,1,0,1],\"vorkommen\":[{\"meter\":1,\"art\":\"anker\"}]}"),
    ("gelbes Glied zu hoch", "{\"laenge\":10,\"tempo_ruhig\":1,\"tempo_normal\":1,\"wellen\":[0,1,0,1],\"vorkommen\":[{\"meter\":1,\"art\":\"anker\",\"glieder\":[9]}]}"),
    ("unbekanntes Licht", "{\"laenge\":10,\"tempo_ruhig\":1,\"tempo_normal\":1,\"wellen\":[0,1,0,1],\"licht\":\"abend\"}"),
})
{
    var geworfen = "";
    try
    {
        Abschnitt.Lesen(json);
    }
    catch (Exception x) when (x is InvalidDataException or System.Text.Json.JsonException)
    {
        geworfen = x.GetType().Name;
    }
    Pruefe("Gegenprobe Paketdaten, " + was, geworfen.Length > 0, geworfen);
}
Console.WriteLine(rot == 0 ? "PRUEFUNG GRUEN" : $"PRUEFUNG ROT: {rot}");
return rot == 0 ? 0 : 1;
