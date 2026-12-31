using System.Diagnostics;
using System.Globalization;
using Lernplattform.GodotSpiel.Arkade.SideScroller;
using Lichtleiter.Werkzeug;

// Aufruf: spielen.sh daneben. Liest die Mitschrift des laufenden Spiels, rechnet sie mit denselben Regeln nach und weiss so, was gerade zu sehen ist.
// Entschieden wird wie beim automatischen Spieler, gespielt aber nur ueber den Bildschirm: W A S D, Mauszeiger, linke und rechte Maustaste, Klicks auf die
// Knoepfe der Tafeln. Damit laeuft alles durch, was auch bei einem Menschen durchlaeuft (Eingabe, Fadenkreuz, Kamera, Tafeln, Speichern).
var (paket, mitschrift, stufe, endlos) = (args[0], args[1], args[2], args.Length > 3 && args[3] == "endlos");
var werteJson = File.ReadAllText(Path.Combine(paket, "werte.json"));
var ausbau = new Ausbau(File.ReadAllText(Path.Combine(paket, "ausbau.json")), werteJson);
var missionen = Directory.GetFiles(Path.Combine(paket, "abschnitte"), "*.json").Order(StringComparer.Ordinal).ToDictionary(d => Path.GetFileNameWithoutExtension(d), d => Abschnitt.Lesen(File.ReadAllText(d)));

using var xdotool = Process.Start(new ProcessStartInfo("xdotool", "-") { RedirectStandardInput = true })!;
var hand = xdotool.StandardInput;
hand.AutoFlush = true;
var gedrueckt = new HashSet<string>();
void Halten(string was, bool an, bool maus = false)
{
    if (an ? gedrueckt.Add(was) : gedrueckt.Remove(was))
    {
        hand.WriteLine($"{(maus ? "mouse" : "key")}{(an ? "down" : "up")} {was}");
    }
}

void AllesLos()
{
    foreach (var t in gedrueckt.ToList())
    {
        Halten(t, false, char.IsDigit(t[0]));
    }
}

Regeln? regeln = null;
var bot = new Automatik();
var bild = (X: 0f, Y: 0f, JeMeter: 0f);
var maus = (X: -100f, Y: -100f);
var (verloren, klicks, spielzeit) = (0, 0, 0f);
var zufall = new Random(1);
string tafel = "";
var tafelSeit = Stopwatch.StartNew();
var fertig = false;

void Zeigen(float x, float y)
{
    var (sx, sy) = (bild.X + (x * bild.JeMeter), bild.Y - (y * bild.JeMeter));
    if (MathF.Abs(sx - maus.X) + MathF.Abs(sy - maus.Y) > 5)
    {
        maus = (sx, sy);
        hand.WriteLine(string.Create(CultureInfo.InvariantCulture, $"mousemove {Math.Max(1, sx):0} {Math.Max(1, sy):0}"));
    }
}

// Titel der letzten Ergebnistafel: danach richtet sich der Knopf auf der Wissen-Karte
var ergebnis = "";

void Tafel(string zeile)
{
    var teile = zeile.Split('|');
    var knoepfe = teile[1..].Select(k => k.Split(';')).Select(k => (Text: k[0], X: k[1], Y: k[2])).ToList();
    (string Text, string X, string Y) Knopf(string anfang) => knoepfe.First(k => k.Text.StartsWith(anfang, StringComparison.Ordinal));
    if (fertig)
    {
        return;
    }
    var wahl = teile[0] switch
    {
        // mit --alles-offen steht die Endlosfahrt schon auf der Starttafel, sonst kommt sie nach der ganzen Reise
        "Lichtleiter" => endlos && knoepfe.Any(k => k.Text == "Endlosfahrt") ? Knopf("Endlosfahrt") : Knopf(stufe),
        "Signal verloren" => Knopf("Noch einmal"),
        // nach dem Schaffen erst das Ergebnis mit "Weiter", dann die Karte "Hast du schon gewusst?" mit den Knoepfen fuer den naechsten Schritt (ARK-62 Frage 1 a)
        "Das Signal ist durch!" or "Signal angekommen!" or "Die Vulkaninsel leuchtet!" or "Die Stadt ist online!" or "Das Netz ist vollständig!" => Knopf("Weiter"),
        // nach 10, 20 und 30 geht die Reise im naechsten Meer weiter, nach 40 ist sie zu Ende
        "Hast du schon gewusst?" when ergebnis is "Signal angekommen!" or "Die Vulkaninsel leuchtet!" or "Die Stadt ist online!" => endlos ? Knopf("Endlosfahrt") : Knopf("Weiter"),
        "Hast du schon gewusst?" when ergebnis == "Das Netz ist vollständig!" => endlos ? Knopf("Endlosfahrt") : Knopf("Zurück"),
        "Hast du schon gewusst?" => Knopf("Weiter"),
        "Ende der Endlosfahrt" => Knopf("Zurück"),
        "Pause" => Knopf("Weiter"),
        _ => knoepfe[zufall.Next(knoepfe.Count)],
    };
    var wissen = teile[0] == "Hast du schon gewusst?";
    ergebnis = wissen ? ergebnis : teile[0];
    fertig = wahl.Text.StartsWith("Zurück", StringComparison.Ordinal);
    verloren += teile[0] == "Signal verloren" ? 1 : 0;
    klicks++;
    Console.WriteLine($"TAFEL „{teile[0]}“: Klick auf „{wahl.Text}“");
    // erst hinfahren, dann druecken wie von Hand
    // die Knoepfe der Wissen-Karte nehmen erst nach 1 s einen Druck an: so lange liest ein Mensch
    hand.WriteLine($"mousemove {wahl.X} {wahl.Y}\nsleep {(wissen ? "1.2" : "0.25")}\nmousedown 1\nsleep 0.12\nmouseup 1");
    maus = (-100, -100);
}

using var lesen = new StreamReader(new FileStream(mitschrift, FileMode.Open, FileAccess.Read, FileShare.ReadWrite));
var rest = "";
var still = Stopwatch.StartNew();
while (still.Elapsed.TotalSeconds < 40)
{
    var neu = lesen.ReadToEnd();
    if (neu.Length == 0)
    {
        // eine Tafel, auf die der Klick nicht gewirkt hat, faellt hier auf
        if (tafel.Length > 0 && !fertig && tafelSeit.Elapsed.TotalSeconds > 6)
        {
            Console.WriteLine("FEHLER: der Klick hat nicht gewirkt: " + tafel);
            Tafel(tafel);
            tafelSeit.Restart();
        }
        if (fertig && still.Elapsed.TotalSeconds > 5)
        {
            break;
        }
        Thread.Sleep(4);
        continue;
    }
    still.Restart();
    var zeilen = (rest + neu).Split('\n');
    rest = zeilen[^1];
    Eingabe? tun = null;
    foreach (var z in zeilen[..^1])
    {
        if (z.StartsWith("E ", StringComparison.Ordinal))
        {
            var vorher = regeln!.Ausgang;
            regeln.Schritt(Aufzeichnung.Lesen(z[2..]));
            spielzeit += Regeln.Takt;
            tun = bot.Naechste(regeln);
            if (vorher == Ausgang.Laeuft && regeln.Ausgang != Ausgang.Laeuft)
            {
                Console.WriteLine($"ENDE {regeln.Abschnitt.Name}: {regeln.Ausgang}, {regeln.Zeit:0} s, Balken {regeln.Balken} von {regeln.Werte.Balken}, Punkte {regeln.Punkte}");
            }
        }
        else if (z.StartsWith("BILD ", StringComparison.Ordinal))
        {
            var t = z.Split(' ');
            bild = (float.Parse(t[1], CultureInfo.InvariantCulture), float.Parse(t[2], CultureInfo.InvariantCulture), float.Parse(t[3], CultureInfo.InvariantCulture));
        }
        else if (z.StartsWith("SPIEL ", StringComparison.Ordinal))
        {
            var t = z.Split(' ');
            var (etappe, zahl) = (int.Parse(t[4], CultureInfo.InvariantCulture), int.Parse(t[5], CultureInfo.InvariantCulture));
            regeln = new Regeln(etappe > 0 ? Reise.Etappe([.. missionen.Values], etappe, zahl, t.Length > 8 ? int.Parse(t[8], CultureInfo.InvariantCulture) : Reise.JeMeer) : missionen[t[1]], ausbau.Werte(ausbau.Zu(t[3]["teile:".Length..].Split(','))), t[2] == "ruhig",
                (int.Parse(t[6], CultureInfo.InvariantCulture), int.Parse(t[7], CultureInfo.InvariantCulture)));
            // die Verzoegerung von Bild und Hand kommt hier noch dazu
            (bot, tafel) = (new Automatik(9), "");
            Console.WriteLine($"SPIEL {(etappe > 0 ? $"Etappe {etappe}, " : "")}{regeln.Abschnitt.Name}, {t[2]}, {t[3]}");
        }
        else if (z.StartsWith("TAFEL ", StringComparison.Ordinal))
        {
            AllesLos();
            tafel = z[6..];
            tafelSeit.Restart();
            Tafel(tafel);
        }
    }
    if (tun is not { } e || regeln is not { Ausgang: Ausgang.Laeuft } r || tafel.Length > 0)
    {
        continue;
    }
    Halten("d", e.X > (gedrueckt.Contains("d") ? 0.18f : 0.32f));
    Halten("a", e.X < (gedrueckt.Contains("a") ? -0.18f : -0.32f));
    Halten("w", e.Y > (gedrueckt.Contains("w") ? 0.18f : 0.32f));
    Halten("s", e.Y < (gedrueckt.Contains("s") ? -0.18f : -0.32f));
    // der Zeiger liegt immer auf dem, was gerade zaehlt
    var ziel = r.AmArm is { } mine ? r.WurfPlanen(mine, null).Wurf.Ziel : r.NaechsterStoerer(r.BootX, r.BootY, r.Werte.RingWeite, mitMinen: true) ?? (r.BootX + 7, r.BootY);
    Zeigen(ziel.X, ziel.Y);
    Halten("1", e.Echolot, maus: true);
    Halten("3", e.Greifarm, maus: true);
}

AllesLos();
hand.Close();
Console.WriteLine($"{(fertig ? "GANZ DURCHGESPIELT" : "FEHLER: haengen geblieben")}: {spielzeit / 60:0.0} Minuten Spielzeit, {klicks} Klicks auf Tafeln, {verloren}-mal verloren");
return fertig ? 0 : 1;
