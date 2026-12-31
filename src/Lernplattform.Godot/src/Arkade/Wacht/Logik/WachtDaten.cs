using System.Numerics;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Lernplattform.GodotTeil.Arkade.Wacht;

/// <summary>Alle Zahlen der Laternenwacht (<c>daten/wacht_zahlen.json</c>); eine fehlende Angabe ist ein Fehler, keine Null.</summary>
public sealed record WachtZahlen(WachtZahlen.HeldWerte Held, Dictionary<string, WachtZahlen.WaffeWerte> Waffen, WachtZahlen.HiebWerte Seelenhieb, WachtZahlen.EisenWerte Eisenhaut,
    WachtZahlen.LaternenWerte Laterne, WachtZahlen.AschlingWerte Aschling, float SeeleAnziehen, float SeeleNehmen, Dictionary<string, WachtZahlen.BossWerte> Bosse,
    WachtZahlen.Anstieg[] Abschnitte, Dictionary<string, WachtZahlen.ArtWerte> Arten)
{
    public sealed record HeldWerte(int Leben, float Tempo, float Radius, int SeelenStart, int SeelenGrenze, float AusweichWeg, float AusweichDauer, float AusweichPause, float SchutzNachTreffer);

    /// <summary>Die Waffe, mit der jeder Lauf beginnt.</summary>
    public const string Grundwaffe = "schwert";

    [JsonIgnore]
    public WaffeWerte Schwert => Waffen[Grundwaffe];

    /// <summary>
    /// Eine Waffenart (Weisung ARK-81 L8): Axt, Armbrust, Bogen oder Stab sind ein weiterer Eintrag unter <c>waffen</c> und ihre Toene. <c>Alle</c> = Sekunden von
    /// Schlag zu Schlag, <c>TrifftNach</c> = so lange holt sie aus, <c>Reichweite</c> = so nah (Meter) geht der Held heran, <c>Winkel</c> = Grad zu jeder
    /// Seite, <c>Geschoss</c> = sie schiesst, statt zu schlagen.
    /// </summary>
    public sealed record WaffeWerte(int Schaden, float Alle, float TrifftNach, float Reichweite, float Winkel, KlangWerte Klang, WuchtWerte Wucht, GeschossWerte? Geschoss = null);

    /// <summary>Tondateien unter <c>ton/wacht/</c> (ohne Endung); bei mehreren wechselt Godot sie ab.</summary>
    public sealed record KlangWerte(string[] Schwung, string[] Treffer);

    /// <summary>
    /// Wie schwer sich ein Treffer anfuehlt (L7): <c>Ruck</c> = so weit (Meter) stoesst die Kamera in Schlagrichtung, <c>Halt</c> = so lange (Sekunden) steht
    /// das Bild still, <c>HaltTod</c> = dasselbe, wenn der Gegner zerfaellt. Nur Bild: die Spielzeit und die Regeln laufen davon unberuehrt.
    /// </summary>
    public sealed record WuchtWerte(float Ruck, float Halt, float HaltTod);

    /// <summary>Geschoss: Meter je Sekunde, so weit fliegt es, so dick ist es (Meter).</summary>
    public sealed record GeschossWerte(float Tempo, float Weite, float Radius);

    public sealed record HiebWerte(int Seelen, int Schaden, float Radius, float Dauer, float TrifftNach, float Stoss);
    public sealed record EisenWerte(int Seelen, float Dauer, float Anteil);
    public sealed record LaternenWerte(int Seelen, int Heilt);
    /// <summary>
    /// Ein Boss: <c>Leben</c> = so viel mal das Leben eines Aschlings derselben Stufe, <c>Pause</c> = Sekunden zwischen zwei Angriffen, <c>Eile</c> = Anteil
    /// der Pause, sobald er unter halbem Leben ist. Je Angriff: <c>Warnung</c> = so lange steht die Warnung am Boden, bevor er trifft, <c>Schaden</c> = so
    /// viel mal der Schaden eines Aschlings; die anderen Angaben nutzt nur der Angriff, der sie braucht (Breite eines Rings oder einer Linie, Tempo einer
    /// Welle, Zahl der Blitze oder Federn, Weite = Abstand oder Folgezeit, Dauer = wie lange der Engel erschoepft ist).
    /// </summary>
    /// <param name="Platz">Wie weit seine Gestalt (Kutte, Glocke, Schulterstuecke, Fluegel) von der Mitte reicht: so weit bleibt er von Saeulen, Mauern und anderen
    /// Gegnern weg (Weisung ARK-46 Fund 2 und 3). <c>Radius</c> ist sein Koerper fuer Treffer und Held.</param>
    public sealed record BossWerte(float Leben, float Radius, float Platz, float Tempo, float Pause, float Eile, Dictionary<string, AngriffWerte> Angriffe);
    public sealed record AngriffWerte(float Warnung, float Radius, float Schaden, float Breite = 0, float Tempo = 0, int Zahl = 0, float Weite = 0, float Dauer = 0);
    /// <summary>
    /// Wie viel mal das Leben und den Schaden aus <see cref="AschlingWerte"/> die Gegner eines Abschnitts haben, im ersten und im zehnten Dungeon, dazwischen
    /// gleichmaessig ansteigend (Nico 28.12.2026: nach dem ersten Abschnitt fiel jeder mit einem Schlag).
    /// </summary>
    public sealed record Anstieg(float[] Leben, float[] Schaden)
    {
        public float LebenBei(int dungeon) => Leben[0] + ((Leben[1] - Leben[0]) * (dungeon - 1) / 9f);

        public float SchadenBei(int dungeon) => Schaden[0] + ((Schaden[1] - Schaden[0]) * (dungeon - 1) / 9f);
    }

    public Anstieg Fuer(int stufe) => Abschnitte[WachtPlan.AbschnittAus(stufe)];

    /// <summary>Ein Gegner, der anders ist als der Aschling: jede Zahl mal so viel. <c>Standfest</c> = Schlaege bringen ihn nicht ins Taumeln.</summary>
    public sealed record ArtWerte(float Leben, float Schaden, float Tempo, float HoltAus, float Groesse, bool Standfest);

    public sealed record AschlingWerte(int Leben, float Tempo, float Radius, int Schaden, float HoltAus, float Erholt, float Reichweite, float Sieht, float Taumelt, float Stoss);

    public static WachtZahlen Lesen(string json) => WachtJson.Lesen<WachtZahlen>(json);
}

/// <summary>Eine Halle (<c>daten/wacht_halle.json</c>): Masse in Metern, x nach rechts hinten, y nach links vorn, Ursprung in der hinteren Ecke.</summary>
/// <remarks>
/// Gewuerfelte Raeume (<see cref="WachtPlan"/>, Schritt 2) kommen ueber <see cref="AusPlan"/> dazu: <c>Kaesten</c> sperren rechteckige Flaechen
/// (Zellen ausserhalb der Grundform, Glutspalt, Innenwand, Kante des Podests), <c>Plan</c> traegt den Bauplan fuer das Bild.
/// </remarks>
public sealed partial record WachtRaum(string Name, float Breite, float Tiefe, float[] Start, float[] Zeichen, WachtRaum.Saeule[] Saeulen, float[][] Feuer, float[][] Kerzen, WachtRaum.Ding[] Dinge,
    WachtRaum.Bogen[] BoegenHinten, WachtRaum.Bogen[] BoegenLinks, float[] Tor, float[][][] Gruppen, float NachschubPause, int[] Nachschub, float[][]? Kaesten = null)
{
    public sealed record Saeule(float[] Ort, float Hoch);

    /// <param name="Radius">Womit man es erreicht und anklickt; ohne <paramref name="Halb"/> ist das auch die Sperrflaeche (0 = sperrt nichts).</param>
    /// <param name="Halb">Halbe Breite und halbe Laenge, wenn das Ding eckig sperrt (Sarg, Regal, Altar): in einen Kreis liefe der Held an den Enden hinein.</param>
    public sealed record Ding(string Teil, float[] Ort, float Drehung, float Groesse, float Radius, float[]? Halb = null);

    /// <summary>Gedrehter Kasten eines Dings; <c>Quer</c> und <c>Laengs</c> sind seine Achsen (gleich gedreht wie das Bild in <c>WachtHalle.Ding</c>).</summary>
    public readonly record struct Klotz(Vector2 Mitte, Vector2 Quer, Vector2 Laengs, Vector2 Halb)
    {
        public static Klotz Aus(Ding d)
        {
            var (s, c) = MathF.SinCos(d.Drehung);
            return new(Punkt(d.Ort), new(c, -s), new(s, c), Punkt(d.Halb!));
        }

        public Vector2 Ecke(float quer, float laengs) => Mitte + (Quer * (Halb.X * quer)) + (Laengs * (Halb.Y * laengs));

        /// <summary>Abstand eines Punkts; 0 = darin.</summary>
        public float Abstand(Vector2 p) { var q = Lokal(p); return Vector2.Distance(q, Vector2.Clamp(q, -Halb, Halb)); }

        /// <summary>Auf dem kuerzesten Weg heraus, bis <paramref name="radius"/> frei ist.</summary>
        public Vector2 Heraus(Vector2 p, float radius)
        {
            var q = Lokal(p);
            var nah = Vector2.Clamp(q, -Halb, Halb);
            var ab = q - nah;
            var weit = ab.Length();
            if (weit >= radius) { return p; }
            if (weit > 1e-4f) { q = nah + (ab / weit * radius); }
            else if (Halb.X - MathF.Abs(q.X) < Halb.Y - MathF.Abs(q.Y)) { q.X = (q.X < 0 ? -1 : 1) * (Halb.X + radius); }
            else { q.Y = (q.Y < 0 ? -1 : 1) * (Halb.Y + radius); }
            return Mitte + (Quer * q.X) + (Laengs * q.Y);
        }

        private Vector2 Lokal(Vector2 p) => new(Vector2.Dot(p - Mitte, Quer), Vector2.Dot(p - Mitte, Laengs));
    }

    /// <summary>Oeffnung in einer Mauer; <c>Art</c>: leer = Fenster ins Mondlicht, <c>gang</c> = dunkler Gang, <c>glut</c> = das rote Tor.</summary>
    public sealed record Bogen(float Bei, float Breite, float Hoch, float Ab = 0, string Art = "");

    public const float SaeulenRadius = 0.62f, FeuerRadius = 0.42f, Rand = 0.12f;

    public static Vector2 Punkt(float[] p) => new(p[0], p[1]);

    /// <summary>Alles Runde, wogegen man laeuft.</summary>
    [JsonIgnore]
    public IReadOnlyList<(Vector2 Ort, float Radius)> Kreise { get; private init; } = [];

    /// <summary>Alles Eckige, wogegen man laeuft (Dinge mit <see cref="Ding.Halb"/>).</summary>
    [JsonIgnore]
    public IReadOnlyList<Klotz> Kloetze { get; private init; } = [];

    public static WachtRaum Lesen(string json)
    {
        var r = WachtJson.Lesen<WachtRaum>(json);
        r = r.MitKreisen();
        foreach (var p in r.Gruppen.SelectMany(g => g).Append(r.Start).Append(r.Tor))
        {
            if (!r.Frei(Punkt(p), 0.3f)) { throw new JsonException($"Platz {p[0]}/{p[1]} liegt in etwas Festem"); }
        }
        return r;
    }

    /// <summary>Kreise aus Saeulen, Feuern und Dingen (ein Ding mit Radius 0 sperrt nichts, z. B. Gras oder Stacheln).</summary>
    private WachtRaum MitKreisen() => this with { Kreise = [.. Saeulen.Select(s => (Punkt(s.Ort), SaeulenRadius)), .. Feuer.Select(f => (Punkt(f), FeuerRadius)), .. Dinge.Where(d => d.Radius > 0 && d.Halb is null).Select(d => (Punkt(d.Ort), d.Radius))],
        Kloetze = [.. Dinge.Where(d => d.Halb is not null).Select(Klotz.Aus)] };

    public bool Frei(Vector2 p, float radius) =>
        p.X >= radius && p.Y >= radius && p.X <= Breite - radius && p.Y <= Tiefe - radius && Kreise.All(k => Vector2.Distance(k.Ort, p) >= k.Radius + radius)
        && Kloetze.All(k => k.Abstand(p) >= radius)
        && (Kaesten is null || Kaesten.All(k => Abstand(k, p) >= radius));

    /// <summary>Abstand eines Punkts von einem Kasten (x0, y0, x1, y1); 0 = darin.</summary>
    private static float Abstand(float[] k, Vector2 p) => Vector2.Distance(p, Vector2.Clamp(p, new(k[0], k[1]), new(k[2], k[3])));

    /// <summary>Kommt man auf gerader Linie hin?</summary>
    public bool FreieLinie(Vector2 von, Vector2 nach, float radius)
    {
        var d = nach - von;
        if (Kaesten is { Length: > 0 } || Kloetze.Count > 0)
        {
            // in Schritten von hoechstens 0,2 m: duenner ist kein Kasten
            var n = (int)MathF.Ceiling(d.Length() / 0.2f);
            for (var i = 0; i <= n; i++)
            {
                var p = von + (d * (n == 0 ? 0 : (float)i / n));
                if (Kaesten?.Any(k => Abstand(k, p) < radius) == true || Kloetze.Any(k => k.Abstand(p) < radius)) { return false; }
            }
        }
        foreach (var (ort, r) in Kreise)
        {
            var t = d.LengthSquared() < 1e-6f ? 0 : Math.Clamp(Vector2.Dot(ort - von, d) / d.LengthSquared(), 0, 1);
            if (Vector2.Distance(von + (d * t), ort) < r + radius) { return false; }
        }
        return true;
    }

    /// <summary>
    /// Aus Mauern und festen Dingen herausschieben. Wer aus einem Kreis geschoben wird, kann im naechsten landen (zwei Saeulen nah beieinander, Saeule an
    /// der Mauer): darum in Runden, bis die Stelle frei ist (ARK-46 Fund 2: der Boss stand sonst in der Saeule).
    /// </summary>
    public Vector2 Herausschieben(Vector2 p, float radius)
    {
        var wunsch = p;
        for (var runde = 0; runde < 6; runde++)
        {
            p = EinmalHeraus(p, radius);
            if (Frei(p, radius - 1e-3f)) { return p; }
        }
        // in einem Winkel, der schmaler ist als er selbst (Saeule an der Mauer), hilft Schieben nicht: dann die naechste freie Stelle
        return Suchen(wunsch, radius, null) ?? p;
    }

    private Vector2? Suchen(Vector2 wunsch, float radius, Func<Vector2, bool>? auch)
    {
        for (var ring = 0; ring < 40; ring++)
        {
            var weit = ring * 0.25f;
            var zahl = ring == 0 ? 1 : 8 + (ring * 4);
            for (var i = 0; i < zahl; i++)
            {
                var w = i * MathF.Tau / zahl;
                var p = wunsch + (new Vector2(MathF.Cos(w), MathF.Sin(w)) * weit);
                if (Frei(p, radius) && (auch is null || auch(p))) { return p; }
            }
        }
        return null;
    }

    private Vector2 EinmalHeraus(Vector2 p, float radius)
    {
        foreach (var (ort, r) in Kreise)
        {
            var ab = p - ort;
            var weit = ab.Length();
            if (weit < r + radius) { p = ort + ((weit < 1e-4f ? Vector2.UnitX : ab / weit) * (r + radius)); }
        }
        foreach (var k in Kloetze) { p = k.Heraus(p, radius); }
        // aus Kaesten auf dem kuerzesten Weg heraus; zweimal, falls zwei Kaesten in einer Ecke zusammenstossen
        for (var runde = 0; runde < 2 && Kaesten is { Length: > 0 }; runde++)
        {
            foreach (var k in Kaesten)
            {
                var nah = Vector2.Clamp(p, new(k[0], k[1]), new(k[2], k[3]));
                var ab = p - nah;
                var weit = ab.Length();
                if (weit >= radius) { continue; }
                if (weit > 1e-4f) { p = nah + (ab / weit * radius); continue; }
                // Mitte im Kasten: zur naechsten Kante
                var (l, r, o, u) = (p.X - k[0], k[2] - p.X, p.Y - k[1], k[3] - p.Y);
                var min = MathF.Min(MathF.Min(l, r), MathF.Min(o, u));
                p = min == l ? p with { X = k[0] - radius } : min == r ? p with { X = k[2] + radius } : min == o ? p with { Y = k[1] - radius } : p with { Y = k[3] + radius };
            }
        }
        return Vector2.Clamp(p, new(radius + Rand), new(Breite - radius - Rand, Tiefe - radius - Rand));
    }

    /// <summary>
    /// Die naechste freie Stelle zu <paramref name="wunsch"/>, an der <paramref name="auch"/> gilt (z. B. Abstand zum Boss): sucht in Ringen von 0,25 m
    /// nach aussen. Gibt es keine, die Stelle aus <see cref="Herausschieben"/>.
    /// </summary>
    public Vector2 FreierPlatz(Vector2 wunsch, float radius, Func<Vector2, bool>? auch = null) => Suchen(wunsch, radius, auch) ?? Herausschieben(wunsch, radius);

    /// <summary>Wie <see cref="FreierPlatz"/>, aber ohne Ausweichstelle: gibt es keine freie Stelle, an der <paramref name="auch"/> gilt, dann null.</summary>
    public Vector2? FreierPlatzNurWenn(Vector2 wunsch, float radius, Func<Vector2, bool> auch) => Suchen(wunsch, radius, auch);
}

internal static class WachtJson
{
    private static readonly JsonSerializerOptions Art = new() { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower, RespectRequiredConstructorParameters = true, RespectNullableAnnotations = true, UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow };

    public static T Lesen<T>(string json) => JsonSerializer.Deserialize<T>(json, Art) ?? throw new JsonException("leer");
}
