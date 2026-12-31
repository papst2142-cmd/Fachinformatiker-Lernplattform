using Lernplattform.GodotSpiel.Arkade.SideScroller;
using Lichtleiter.Werkzeug;

// Aufruf: dotnet run -- <Paketordner> [<mission>|allgemein|teile|voll|reise|einzeln|endlos|besten|besten-schreiben | ruhig|normal <aufzeichnung> [<mission>]]. Mit Mission oder „allgemein“, „reise“, „endlos“ laeuft nur dieser Teil
// (pruefen.sh laesst alle Teile nebeneinander laufen). Rueckgabe 0 = alles gruen. Mit Aufzeichnung: schreibt die Eingaben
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
        || r.BootY > r.Decke + 0.001f || r.Balken < 0 || r.Balken > werte.Balken || r.Brueche.Any(b => b.Fortschritt is < 0 or > 1)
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
    // fuenfte Angabe "ohne-echolot": der Spieler benutzt das Echolot nie (fuer Bilder, in denen Gefahren ungestoert wachsen)
    var spieler = new Automatik(mitEcholot: !(args.Length > 4 && args[4] == "ohne-echolot"));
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

// Gefahrendichte (Weisung ARK-62 Frage 4 a, Nico: kein Abschnitt darf leer wirken): auf Normal mindestens 7 Gefahren je Minute, nie laenger als
// 15 s ohne Gefahr, mindestens 3 Arten (jede Tier-Sorte eine eigene Art). Bims zaehlt nicht (Bimsbrocken treiben nur). Wo ein grosser Gegner kommt,
// zaehlt das Ende nach ihm nicht als Luecke (die Arena haelt das Signal an).
static (bool Gut, string Text) Dichte(Abschnitt a)
{
    string[] gefahren = ["krabbe", "qualle", "mine", "netz", "anker", "ventil", "bohrer", "stroemung", "knaeuel", "faellt", "sog", "koeder", "eisfinger", "kiel", "boss", "tier", "saeule", "tor", "kugel", "gesicht", "steinwaechter"];
    var g = a.Vorkommen.Where(v => gefahren.Contains(v.Art)).OrderBy(v => v.Meter).ToList();
    var (vor, luecke) = (0f, 0f);
    foreach (var v in g)
    {
        luecke = MathF.Max(luecke, v.Meter - vor);
        vor = MathF.Max(vor, v.Meter + v.Laenge);
    }
    if (!g.Any(v => v.Art == "boss"))
    {
        luecke = MathF.Max(luecke, a.Laenge - vor);
    }
    var jeMinute = g.Count / (a.Laenge / a.TempoNormal) * 60f;
    var sekunden = luecke / a.TempoNormal;
    var arten = g.Select(v => v.Art == "tier" ? "tier:" + v.Sorte : v.Art).Distinct().Count();
    return (jeMinute >= 7f && sekunden <= 15f && arten >= 3, $"{jeMinute:0.0} je Minute, laengste Luecke {sekunden:0.0} s, {arten} Arten");
}

var teil = args.Length == 2 ? args[1] : "";
foreach (var (mission, a) in missionen.Where(m => teil.Length == 0 || m.Name == teil))
{
    abschnitt = a;
    var dichte = Dichte(a);
    Pruefe($"{mission}: Normal, Gefahren dicht genug (mindestens 7 je Minute, Luecke hoechstens 15 s, mindestens 3 Arten, Bims zaehlt nicht)", dichte.Gut, dichte.Text);
    // Gegenproben: ein Loch von 16 s mitten im Abschnitt, und nur noch eine Art, muessen rot werden
    var mitte = a.Laenge / 2;
    var loch = a with { Vorkommen = [.. a.Vorkommen.Where(v => v.Meter + v.Laenge < mitte || v.Meter > mitte + (16f * a.TempoNormal))] };
    Pruefe($"{mission}: Gegenprobe Dichte, 16 s ohne Gefahr wird rot", !Dichte(loch).Gut, Dichte(loch).Text);
    static string Art(Vorkommen v) => v.Art == "tier" ? "tier:" + v.Sorte : v.Art;
    var haeufigste = a.Vorkommen.Where(v => v.Art is not ("bruch" or "bims")).GroupBy(Art).OrderByDescending(x => x.Count()).First().Key;
    var eine = a with { Vorkommen = [.. a.Vorkommen.Where(v => Art(v) == haeufigste || v.Art == "bruch")] };
    Pruefe($"{mission}: Gegenprobe Dichte, nur eine Art wird rot", !Dichte(eine).Gut, Dichte(eine).Text);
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
        if (!a.Tiefsee && a.Vorkommen.Any(v => v.Verdeckt))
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
        if (a.Vorkommen.FirstOrDefault(v => v.Art == "knaeuel") is { } kn)
        {
            foreach (var reaktion in new[] { 15, 30 })
            {
                var mit = Spiele(ruhig, new Automatik(reaktion).Naechste);
                Pruefe($"{mission}: {stufe}, {reaktion / 60.0:0.00} s Reaktion, jedes Kabel kommt aus dem Knaeuel", mit.R.Knaeuel is { Zustand: KnaeuelZustand.Zerfallen, Kabel: 0 } && mit.Zahl[Ereignis.KabelGezogen] == kn.Kabel, $"{mit.Zahl.GetValueOrDefault(Ereignis.KabelGezogen)} von {kn.Kabel} Kabeln, {mit.Zahl.GetValueOrDefault(Ereignis.GreiferVerheddert)} von {mit.Zahl.GetValueOrDefault(Ereignis.GreiferStoesst)} Griffen ins Leere");
            }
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
            // nur wo Minen das Thema sind, muss es sich auch lohnen
            foreach (var reaktion in a.Vorkommen.Count(v => v.Panzer) >= 5 ? new[] { 15, 30 } : [])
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
    // ab Abschnitt 11 steht nirgends ein Hinweis, auch nicht bei den grossen Gegnern (Nico 25.12.2026 08:27, Nachtrag ARK-18): jedes Schild dort ist ein Fehler
    if (a.Nummer >= 11)
    {
        var dort = a.Vorkommen.Where(v => v.Art == "hinweis" || v.Text.StartsWith("hinweis", StringComparison.Ordinal)).Select(v => $"{v.Text}@{v.Meter:0}").ToList();
        Pruefe(mission + ": ab Abschnitt 11 kein Hinweis-Schild", dort.Count == 0, dort.Count == 0 ? "keins" : string.Join(" ", dort));
    }

    // Minenknall: nur ab Wrackfeld trifft er alles in der Naehe (Riff und Tangwald bleiben, wie Nico sie gespielt hat)
    Pruefe(mission + ": Kettenknall nur ab Wrackfeld", a.Kettenknall == (a.Nummer >= 3), a.Kettenknall ? "an" : "aus");
}

// Minenwurf (Nico 24.12.2026: „eigentlich muss sie genau dahin fliegen, wo die Maus auch hinzeigt“): Abstand zwischen Knall und gezeigtem Punkt ueber alle
// Wuerfe, aus echten Spielen, Boot irgendwo in Fahrt, Punkt irgendwo im Bild. Ausser Reichweite landet sie in derselben Richtung am Rand der Reichweite.
(List<float> Nah, List<float> Fern, float Linie) Werfen(Abschnitt a, float verschoben)
{
    var (nah, fern, linie) = (new List<float>(), new List<float>(), 0f);
    for (var s = 0; s < 1200; s++)
    {
        var z = new Random(s);
        var r = new Regeln(a, werte with { Balken = 1000 }, s % 2 == 0);
        var bot = new Automatik();
        var ab = 5 + (z.NextSingle() * 120);
        while (r.Ausgang == Ausgang.Laeuft && (r.Zeit < ab || r.AmArm is null))
        {
            r.Schritt(bot.Naechste(r));
        }
        r.Schritt(default);
        var fahrt = new Eingabe((z.NextSingle() * 2) - 1, (z.NextSingle() * 2) - 1, false, false);
        for (var i = z.Next(60); i > 0; i--)
        {
            r.Schritt(fahrt);
        }
        if (r.AmArm is not { } mine)
        {
            continue;
        }
        var ziel = (X: r.Links + (z.NextSingle() * werte.FeldBreite), Y: 0f);
        ziel.Y = a.KabelHoehe(ziel.X) + (z.NextSingle() * 8);
        var plan = r.WurfPlanen(mine, ziel).Wurf;
        var weit = new Wurf(plan.Von, ziel).Weite;
        // gezeigt wird mit dem naechsten Druck, so schnell wie ein Bild
        var knall = r.Schritt(fahrt with { Greifarm = true, Ziel = ziel }).Where(m => m.Art == Ereignis.MineKnall && mine.Zustand == MinenZustand.Weg).Select(m => (Meldung?)m).FirstOrDefault();
        while (knall is null && mine.Zustand == MinenZustand.Fliegt && r.Ausgang == Ausgang.Laeuft)
        {
            knall = r.Schritt(default).Where(m => m.Art == Ereignis.MineKnall && mine.Zustand == MinenZustand.Weg).Select(m => (Meldung?)m).FirstOrDefault();
        }
        if (knall is not { } k)
        {
            continue;
        }
        linie = MathF.Max(linie, new Wurf((k.X, k.Y), plan.Ziel).Weite);
        var soll = weit <= werte.WurfWeite ? (X: ziel.X + verschoben, ziel.Y) : plan.Ziel;
        (weit <= werte.WurfWeite ? nah : fern).Add(new Wurf((k.X, k.Y), soll).Weite);
        if (weit > werte.WurfWeite && plan.Weite > werte.WurfWeite + 1)
        {
            fern.Add(float.MaxValue);
        }
    }
    return (nah, fern, linie);
}

static string Streuung(List<float> l)
{
    var s = l.Order().ToList();
    return $"{s.Count} Wuerfe, Mitte {s[s.Count / 2]:0.000}, 90 von 100 bis {s[s.Count * 9 / 10]:0.000}, hoechstens {s[^1]:0.000} m daneben";
}

foreach (var (mission, a) in missionen.Where(m => (teil.Length == 0 || m.Name == teil) && m.Abschnitt.Vorkommen.Count(v => v.Art == "mine") >= 5))
{
    var (nah, fern, linie) = Werfen(a, 0);
    Pruefe($"{mission}: geworfene Mine knallt genau am Mauszeiger", nah.Count > 200 && nah.Max() < 0.01f, Streuung(nah));
    Pruefe($"{mission}: zu weit gezeigt, landet sie am Rand der Reichweite", fern.Count > 0 && fern.Max() < 0.05f, $"{fern.Count} Wuerfe");
    Pruefe($"{mission}: die Zielmarke stand dort, wo es knallt", linie < 0.5f, $"hoechstens {linie:0.000} m, so weit faehrt das Boot in dem einen Bild des Drucks");
    Pruefe($"{mission}: Gegenprobe, ein um 0,5 m falscher Punkt faellt auf", Werfen(a, 0.5f).Nah.Min() > 0.4f, "ja");
}

var reise = new Lichtleiter.Pruefung.Reiseprobe(ordner, [.. missionen.Select(m => m.Abschnitt)], Pruefe);
if (teil is "" or "teile")
{
    reise.Teile();
}
if (teil is "" or "voll")
{
    reise.VollAusgebaut();
}
if (teil is "" or "reise")
{
    reise.GanzeReise();
}
if (teil is "" or "einzeln")
{
    reise.EinzelneTeile();
}
if (teil is "" or "endlos")
{
    reise.Endlosfahrt();
}
if (teil is "" or "besten" or "besten-schreiben")
{
    Lichtleiter.Pruefung.Bestwerte.Pruefen(ordner, missionen, werte, teil == "besten-schreiben", Pruefe);
}

if (teil.Length > 0 && teil != "allgemein")
{
    Console.WriteLine(rot == 0 ? "TEIL GRUEN" : $"TEIL ROT: {rot}");
    return rot == 0 ? 0 : 1;
}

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

// Kleine eigene Strecken fuer jede Maschine: flaches Kabel, nur das eine darauf
Regeln Strecke(string vorkommen, Werte? w = null, string dazu = "") =>
    new(Abschnitt.Lesen("{\"laenge\":400,\"tempo_ruhig\":2,\"tempo_normal\":2,\"wellen\":[0,1,0,1]" + dazu + ",\"vorkommen\":[" + vorkommen + "]}"), w ?? werte with { Balken = 1000 }, false);

// steuert das Boot zu einem Punkt und zaehlt Treffer
int Halten(Regeln r, float dauer, Func<Regeln, (float X, float Y)> wohin, bool echolot = false, bool greifarm = false)
{
    var lahm = 0;
    for (var i = 0; i < dauer * 60; i++)
    {
        var (x, y) = wohin(r);
        lahm += r.Schritt(new Eingabe(Math.Clamp(x - r.BootX, -1, 1), Math.Clamp(y - r.BootY, -1, 1), echolot, greifarm)).Count(m => m.Art == Ereignis.Lahm);
    }
    return lahm;
}

// Dampf: sperrt im Takt, darueber und in den Pausen ist frei
var umlauf = werte.DampfAus + werte.DampfAn;
int Dampf(float hoehe) => Halten(Strecke("{\"meter\":16,\"art\":\"ventil\",\"hoehe\":4,\"takt\":0}"), umlauf * 2, _ => (16, hoehe));
Pruefe("Dampf: wer in der Saeule steht, wird getroffen, darueber nicht", Dampf(2.5f) >= 1 && Dampf(6.5f) == 0, $"{Dampf(2.5f)} und {Dampf(6.5f)} Treffer in zwei Umlaeufen");
var zu = Strecke("{\"meter\":16,\"art\":\"ventil\",\"hoehe\":9,\"takt\":0}");
Pruefe("Dampf: in der Pause kommt man hindurch", Halten(zu, 2.7f, _ => (16, 3)) == 0 && zu.BootX > 14, $"{werte.DampfAus:0.0} s frei, davon {werte.DampfWarnung:0.0} s Warnung");

// Bohrer: Warnung, dann eine gerade Bahn
(int Treffer, float Vorher) Bohren(float hoehe)
{
    var r = Strecke("{\"meter\":24,\"art\":\"bohrer\",\"hoehe\":4}");
    var (treffer, warnt, trifft) = (0, 0f, 0f);
    while (r.AlleBohrer[0].Zustand != BohrerZustand.Weg)
    {
        foreach (var m in r.Schritt(new Eingabe(0, Math.Clamp(hoehe - r.BootY, -1, 1), false, false)))
        {
            warnt = m.Art == Ereignis.BohrerWarnt ? r.Zeit : warnt;
            (treffer, trifft) = m.Art == Ereignis.Lahm ? (treffer + 1, r.Zeit) : (treffer, trifft);
        }
    }
    return (treffer, trifft - warnt);
}

var (imWeg, daneben2) = (Bohren(4), Bohren(6.2f));
Pruefe("Bohrer: trifft nur auf seiner Bahn und kuendigt sich an", imWeg.Treffer == 1 && daneben2.Treffer == 0 && imWeg.Vorher > 1.5f, $"{imWeg.Vorher:0.00} s vom ersten Blinken bis zum Treffer in der Bildmitte");

// Stroemung: drueckt das freie Boot weg, der Greifarm am Bruch haelt es
float Treiben(string kraft, bool andocken)
{
    var r = Strecke("{\"meter\":14,\"art\":\"bruch\"},{\"meter\":5,\"art\":\"stroemung\",\"laenge\":200,\"kraft\":" + kraft + "}", werte with { Balken = 1000, FlickDauer = 60 });
    Halten(r, andocken ? 2.5f : 1.5f, _ => (14, 1.6f), greifarm: andocken);
    for (var i = 0; i < 60; i++)
    {
        r.Schritt(new Eingabe(0, 0, false, andocken));
    }
    var von = r.BootX - (andocken ? 0 : r.Links);
    for (var i = 0; i < 60; i++)
    {
        r.Schritt(new Eingabe(0, 0, false, andocken));
    }
    return r.BootX - (andocken ? 0 : r.Links) - von;
}

var (still, treibt, fest) = (Treiben("[0,0]", false), Treiben("[-4,0]", false), Treiben("[-4,0]", true));
Pruefe("Stroemung: treibt das freie Boot ab, am Bruch haelt der Greifarm es fest", MathF.Abs(still) < 0.3f && treibt < -3f && MathF.Abs(fest) < 0.2f, $"in 1 s frei {treibt:0.0} m, ohne Stroemung {still:0.0} m, am Bruch {fest:0.0} m");

// Tiefsee: tief geflogen findet der Scheinwerfer erloschene Brueche, hoch geflogen nur das Echolot
int Finden(float hoehe, bool echolot)
{
    var r = Strecke("{\"meter\":40,\"art\":\"bruch\",\"verdeckt\":true},{\"meter\":60,\"art\":\"bruch\",\"verdeckt\":true}", dazu: ",\"licht\":\"tiefsee\"");
    var funde = 0;
    while (r.Signal < 62)
    {
        funde += r.Schritt(new Eingabe(0, Math.Clamp(hoehe - r.BootY, -1, 1), echolot, false)).Count(m => m.Art == Ereignis.Entdeckt);
    }
    return funde;
}

Pruefe("Tiefsee: tief findet der Scheinwerfer jeden erloschenen Bruch, hoch oben nur das Echolot", Finden(3, false) >= 2 && Finden(7, false) == 0 && Finden(7, true) >= 2, $"tief {Finden(3, false)}, hoch {Finden(7, false)}, hoch mit Echolot {Finden(7, true)} Funde bei 2 Bruechen");

// Knaeuel: wer nicht ausweicht oder nur Ringe schickt, zieht nichts heraus, und jedes Kabel darin kostet einen Balken
(Regeln R, int Balken) AmKnaeuel(Eingabe e)
{
    var r = new Regeln(Abschnitt.Lesen("{\"laenge\":120,\"tempo_ruhig\":2,\"tempo_normal\":2,\"wellen\":[0,1,0,1],\"vorkommen\":[{\"meter\":24,\"art\":\"knaeuel\",\"kabel\":3}]}"), werte with { Balken = 9 }, false);
    while (r.Ausgang == Ausgang.Laeuft)
    {
        r.Schritt(e);
    }
    return (r, 9 - r.Balken);
}

var ringe = AmKnaeuel(new Eingabe(0, 0.2f, true, false));
Pruefe("Knaeuel: das Echolot allein zieht kein Kabel, jedes kostet am Ende einen Balken", ringe.R.Knaeuel!.Kabel == 3 && ringe.Balken == 3, $"{ringe.R.Knaeuel.Kabel} Kabel uebrig, {ringe.Balken} Balken weniger");

// Notflicken (Ausbauteil) schliesst genau so viele offene Brueche
var not = Strecke("{\"meter\":10,\"art\":\"bruch\"},{\"meter\":15,\"art\":\"bruch\"},{\"meter\":20,\"art\":\"bruch\"}", werte with { Notflicken = 2 });
Halten(not, 12, r => (r.BootX, 8));
Pruefe("Notflicken: zwei von drei Bruechen schliessen sich", not.Balken == werte.Balken - 1, $"{werte.Balken - not.Balken} Balken verloren");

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
    ("Stroemung ohne Kraft", "{\"laenge\":10,\"tempo_ruhig\":1,\"tempo_normal\":1,\"wellen\":[0,1,0,1],\"vorkommen\":[{\"meter\":1,\"art\":\"stroemung\",\"laenge\":5}]}"),
    ("Knaeuel ohne Kabel", "{\"laenge\":10,\"tempo_ruhig\":1,\"tempo_normal\":1,\"wellen\":[0,1,0,1],\"vorkommen\":[{\"meter\":1,\"art\":\"knaeuel\"}]}"),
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
