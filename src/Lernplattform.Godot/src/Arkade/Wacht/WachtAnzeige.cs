using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using Godot;
using Lernplattform.GodotTeil.Arkade.Wacht;

namespace Lernplattform.GodotSpiel.Arkade.Wacht;

/// <summary>Zeichnungen des Pakets (<c>daten/wacht_zeichen.json</c>, SVG): je Fenstergroesse einmal scharf gerechnet.</summary>
/// <summary>Was die Anzeige ueber den Dungeon wissen muss: welcher, welcher Raum, wo man schon war, wo noch Gegner sind.</summary>
public sealed record WachtLage(WachtDungeon Dungeon, int Raum, IReadOnlySet<int> Besucht, IReadOnlyDictionary<int, int> Gegner);

public sealed class WachtZeichen(string json)
{
    private const int Luft = 2;

    private readonly Dictionary<string, string> _quelle = JsonSerializer.Deserialize<Dictionary<string, string>>(json)!;
    private readonly Dictionary<(string Name, float Mass), AtlasTexture> _fertig = [];
    private Image _bild = null!;
    private int _x, _y, _reihe;

    /// <summary>Alle Bildchen der Anzeige in einem gemeinsamen Bild: so zeichnet Godot sie zusammen in einem Aufruf.</summary>
    public ImageTexture Atlas { get; private set; } = null!;

    /// <summary>Mitte des weissen Flecks im gemeinsamen Bild, in Anteilen: daraus werden einfarbige Flaechen.</summary>
    public Vector2 Weiss { get; private set; }

    /// <summary>Ein eigenes Bild, z. B. fuer den Mauszeiger.</summary>
    public Image Malen(string name, float mass)
    {
        var b = new Image();
        if (b.LoadSvgFromString(_quelle[name], mass) != Error.Ok) { throw new InvalidOperationException("Zeichen nicht lesbar: " + name); }
        b.Convert(Image.Format.Rgba8);
        return b;
    }

    public AtlasTexture Bild(string name, float mass)
    {
        if (_fertig.TryGetValue((name, mass), out var da)) { return da; }
        // nicht im Vorrat: dazulegen, solange Platz ist
        using var b = Malen(name, mass);
        Ablegen(name, mass, b);
        Atlas.Update(_bild);
        return _fertig[(name, mass)];
    }

    /// <summary>Wo ein Bildchen im gemeinsamen Bild liegt, in Bildpunkten.</summary>
    public Rect2 Stelle(string name, float mass) => Bild(name, mass).Region;

    private Vector2I Platz(Vector2I gross)
    {
        if (_x + gross.X + Luft > _bild.GetWidth()) { (_x, _y, _reihe) = (Luft, _y + _reihe + Luft, 0); }
        var ort = new Vector2I(_x, _y);
        (_x, _reihe) = (_x + gross.X + Luft, Math.Max(_reihe, gross.Y));
        return ort;
    }

    private void Ablegen(string name, float mass, Image b)
    {
        var ort = Platz(b.GetSize());
        if (ort.Y + b.GetHeight() > _bild.GetHeight()) { throw new InvalidOperationException($"Zeichen {name} mal {mass} passt nicht mehr ins gemeinsame Bild"); }
        _bild.BlitRect(b, new Rect2I(Vector2I.Zero, b.GetSize()), ort);
        _fertig[(name, mass)] = new AtlasTexture { Atlas = Atlas, Region = new Rect2(ort, b.GetSize()) };
    }

    /// <summary>Neue Fenstergroesse: alle Bildchen in den Groessen, in denen Leiste (1, halb) und Tafeln (0,5 bis 0,8) sie brauchen, neu malen.</summary>
    public void Vorrat(float f)
    {
        _fertig.Clear();
        var alle = _quelle.Keys.Where(n => n is not ("pfeil" or "klinge")).Select(n => (n, f))
            .Concat(_quelle.Keys.Where(n => n.StartsWith("stein_", StringComparison.Ordinal) || n == "fassung").Select(n => (n, f * 0.6f)))
            .Concat(from n in new[] { "maus_links", "maus_rechts" } from g in new[] { 0.5f, 0.55f, 0.8f } select (n, f * g))
            .Concat(new[] { "schwert", "wirbel", "eisen", "laterne" }.Select(n => (n, f * 0.5f))).Distinct()
            .Select(z => (Name: z.n, Mass: z.Item2, Bild: Malen(z.n, z.Item2))).OrderByDescending(z => z.Bild.GetHeight()).ToList();
        // zwei Durchgaenge: erst zaehlen, wie hoch das gemeinsame Bild wird, dann ablegen; etwas Platz bleibt fuer Groessen ausserhalb des Vorrats
        var breit = (int)Mathf.NearestPo2(Math.Max(512, alle.Max(z => z.Bild.GetWidth()) + (2 * Luft)));
        _bild = Image.CreateEmpty(breit, 4, false, Image.Format.Rgba8);
        void Vorn() => (_x, _y, _reihe) = (Luft + 8, Luft, 8);
        Vorn();
        foreach (var z in alle) { Platz(z.Bild.GetSize()); }
        _bild = Image.CreateEmpty(breit, _y + _reihe + Luft + (int)(80 * MathF.Max(1, f)), false, Image.Format.Rgba8);
        _bild.FillRect(new Rect2I(0, 0, 8, 8), Colors.White);
        Weiss = new Vector2(4, 4) / _bild.GetSize();
        Atlas = ImageTexture.CreateFromImage(_bild);
        Vorn();
        foreach (var z in alle) { Ablegen(z.Name, z.Mass, z.Bild); z.Bild.Dispose(); }
        Atlas.Update(_bild);
    }
}

/// <summary>Schriften des Pakets (Alegreya und Alegreya Sans, OFL).</summary>
public sealed class WachtSchrift(string ordner)
{
    public Font Titel { get; } = Laden(ordner + "schrift/alegreya_fett.woff2", true);
    public Font Text { get; } = Laden(ordner + "schrift/alegreya_sans.woff2");
    public Font Fett { get; } = Laden(ordner + "schrift/alegreya_sans_fett.woff2");

    /// <summary>
    /// Als Abstandsbild (MSDF): alle Schriftgroessen kommen aus einem Bild je Schrift, sonst waere jede Groesse ein eigener
    /// Zeichenaufruf. Ab Groesse 65 legt Godot die Zeichen in Bilder von 1024 Bildpunkten statt 512: so passt jede Schrift ganz in eins.
    /// Der schmale Rand und bei der Titelschrift verkleinerte Stufen halten sie sauber: sonst standen helle Punkte an den Fuessen der Buchstaben.
    /// Die feine Textschrift bleibt ohne Stufen, sie wuerde damit blasser.
    /// </summary>
    private static FontFile Laden(string datei, bool stufen = false)
    {
        var f = GD.Load<FontFile>(datei);
        if (!f.MultichannelSignedDistanceField) { (f.MsdfSize, f.MsdfPixelRange, f.GenerateMipmaps, f.MultichannelSignedDistanceField) = (72, 6, stufen, true); }
        return f;
    }
}

/// <summary>
/// Leiste unten wie in Skizze 01: links das Leben, in der Mitte die Laterne mit dem Seelenvorrat, rechts die vier Kraefte mit ihrem Preis. Dazu oben Name
/// und Leben des Gegners unter dem Zeiger und die Schadenszahlen. Unter jedem Feld der Leiste das Zeichen seiner Taste (Nico 25.12., Weisung ARK-26):
/// Maus-Zeichen mit markierter Taste statt „L“/„R“, sonst der Tastenname, mit Controller der Knopf.
/// </summary>
public sealed partial class WachtAnzeige : Control
{
    private static readonly Color Knochen = new("ece0c8"), Seele = new("62e6cf"), Rot = new("ff6a4a"), Dunkel = new(0.02f, 0.02f, 0.03f, 0.9f);
    private static readonly string[] Felder = ["schwert", "wirbel", "eisen", "laterne"];

    private readonly List<(Vector3 Ort, string Text, Color Farbe, float Alter)> _zahlen = [];
    private WachtZeichen _zeichen = null!;
    private WachtSchrift _schrift = null!;
    private WachtWelt _welt = null!;
    private Func<string, string> _t = null!;
    private Func<Vector3, Vector2> _bildpunkt = null!;

    /// <summary>Wo ein Punkt der Welt im Bild liegt (nach jedem Raumwechsel die neue Kamera).</summary>
    public Func<Vector3, Vector2> Bildpunkt { set => _bildpunkt = value; }
    private int[] _kosten = [];
    private float _f = 1, _lebenSpur = 1, _satzAlter = 99, _blinkt, _einblenden;
    private float[] _gedrueckt = new float[4];
    private string _satz = "";

    /// <summary>Taste eines Feldes (0 bis 3): Maus-Zeichnung oder leer, Text, ob es ein Controller-Knopf ist.</summary>
    public Func<int, (string Maus, string Text, bool Knopf)> Tasten { get; set; } = _ => ("", "", false);

    /// <summary>
    /// Wo der Held ist (oben links, Karte, Titel); null = die alte Halle ohne Dungeon. Neu zeichnen, sobald sie sich aendert (ARK-67 F9: vorher
    /// zeichnete nur <see cref="Zeigen"/> neu, das laeuft nicht, solange das Spiel steht, und die Ortstafel zeigte noch den vorigen Raum).
    /// </summary>
    public WachtLage? Lage
    {
        get => _lage;
        set { _lage = value; if (!AlteTafel) { QueueRedraw(); } }
    }

    private WachtLage? _lage;

    /// <summary>Gegenprobe ARK-67 F9: wie vorher nur im laufenden Spiel neu zeichnen.</summary>
    public bool AlteTafel { get; set; }

    /// <summary>Was die Ortstafel zuletzt wirklich gezeichnet hat (erste Zeile und Boss), fuer die Bossprobe.</summary>
    public string GezeichneterOrt { get; private set; } = "";

    /// <summary>Karte zeigen (Tab).</summary>
    public bool Karte { get; set; }

    /// <summary>Mit dem Finger liegt die Karte in der Mitte, rechts sind die Knoepfe.</summary>
    public bool KarteMitte { get; set; }

    private float _titelAlter = 99;

    /// <summary>Beim Betreten eines Dungeons: Titel fuer 3 Sekunden.</summary>
    public void Titel() => _titelAlter = 0;

    /// <summary>Gegner, dessen Leben oben steht (0 = keiner).</summary>
    public int Gegner { get; set; }

    public void Beginnen(WachtZeichen zeichen, WachtSchrift schrift, Func<string, string> t, Func<Vector3, Vector2> bildpunkt, WachtWelt welt)
    {
        (_zeichen, _schrift, _t, _bildpunkt) = (zeichen, schrift, t, bildpunkt);
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        // liegt ueber dem ganzen Bild und laesst jeden Klick ans Spiel durch: darunter schluckte sonst eine Flaeche des Startprogramms die Klicks am oberen Rand
        MouseFilter = MouseFilterEnum.Pass;
        _z = new WachtFlaeche(zeichen);
        Runde(welt);
    }

    public void Runde(WachtWelt welt)
    {
        _welt = welt;
        _kosten = [0, welt.Z.Seelenhieb.Seelen, welt.Z.Eisenhaut.Seelen, welt.Z.Laterne.Seelen];
        _zahlen.Clear();
        (_lebenSpur, _satzAlter, _einblenden, Gegner) = (1, 99, 0, 0);
        // neuer Raum: noch keine Warnung, die Leiste ist voll zu sehen (ARK-63 Fund 6: vorher blieb sie so durchsichtig wie bei der letzten Warnung
        // im vorigen Raum, bis das Spiel wieder lief; in der Bossprobe blieb sie das fuer jedes folgende Bild)
        LeisteSicht = 1;
        if (!AlteTafel) { QueueRedraw(); }
    }

    /// <summary>Bildpunkte je Einheit der Skizze (1920 x 1080).</summary>
    public void Mass(float f) => _f = f;

    public void Ereignis(in WachtEreignis e)
    {
        switch (e.Art)
        {
            case WachtArt.Treffer: Zahl(WachtBild.Welt(e.Ort, 1.75f), e.Wert, Colors.White); break;
            case WachtArt.HeldGetroffen: Zahl(WachtBild.Welt(e.Ort, 2.1f), e.Wert, Rot); break;
            case WachtArt.Geheilt: _gedrueckt[3] = 1; if (e.Wert > 0) { Zahl(WachtBild.Welt(e.Ort, 2.1f), e.Wert, new Color("ffd27a"), "+"); } break;
            case WachtArt.Schlag: _gedrueckt[0] = 1; break;
            case WachtArt.Seelenhieb: _gedrueckt[1] = 1; break;
            case WachtArt.Eisenhaut: _gedrueckt[2] = 1; break;
            case WachtArt.ZuWenigSeelen: _blinkt = 1; break;
            case WachtArt.HalleStill: (_satz, _satzAlter) = (_t("still"), 0); break;
            case WachtArt.TascheVoll: (_satz, _satzAlter) = (_t("tasche_voll"), 0); break;
            case WachtArt.Wachfeuer: (_satz, _satzAlter) = (_t("am_feuer"), 0); break;
            case WachtArt.Beute when e.Nr > 0: (_satz, _satzAlter) = (string.Format(CultureInfo.InvariantCulture, _t("truhe_stein"), _t("stein_" + ((WachtStein)(e.Nr - 1)).ToString().ToLowerInvariant())).TrimStart(',', ' '), 0); break;
            case WachtArt.Truhe when _welt.Zuletzt is { } b:
                var stein = b.Stein is { } st ? string.Format(CultureInfo.InvariantCulture, _t("truhe_stein"), _t("stein_" + st.ToString().ToLowerInvariant())) : "";
                var fund = b.Fund is { } f ? string.Format(CultureInfo.InvariantCulture, _t("truhe_fund"), WachtTafel.FundName(f, _t)) : "";
                (_satz, _satzAlter) = (string.Format(CultureInfo.InvariantCulture, _t("truhe"), b.Asche, stein + fund), 0);
                break;
        }
    }

    private void Zahl(Vector3 ort, int wert, Color farbe, string davor = "") => _zahlen.Add((ort, davor + wert.ToString(CultureInfo.InvariantCulture), farbe, 0));

    public void Zeigen(float zeit)
    {
        var soll = (float)_welt.Leben / _welt.LebenVoll;
        _lebenSpur = soll > _lebenSpur ? soll : Mathf.MoveToward(_lebenSpur, soll, zeit * 0.35f);
        _satzAlter += zeit;
        _einblenden += zeit;
        _titelAlter += zeit;
        _blinkt = Mathf.MoveToward(_blinkt, 0, zeit * 1.8f);
        for (var i = 0; i < 4; i++) { _gedrueckt[i] = Mathf.MoveToward(_gedrueckt[i], 0, zeit * 5); }
        for (var i = _zahlen.Count - 1; i >= 0; i--) { var z = _zahlen[i]; if ((z.Alter += zeit) > 0.9f) { _zahlen.RemoveAt(i); } else { _zahlen[i] = z; } }
        // liegt eine Warnung unter der Leiste, wird sie schnell durchsichtig, damit man die Warnung ganz sieht (ARK-46 Fund 4)
        var soll2 = !AlteLeiste && WarnungIn?.Invoke(LeisteFlaeche) == true ? 0.15f : 1f;
        LeisteSicht = Mathf.MoveToward(LeisteSicht, soll2, zeit * 7);
        QueueRedraw();
    }

    /// <summary>
    /// Pruefung „Text passt in die Tafel“ (Weisung ARK-31 Fund 3): ist die Liste da, traegt jeder Text, der ueber den Rand seiner Tafel
    /// (<see cref="_tafel"/>, abzueglich 6 Punkte Rand) ragt, eine Zeile <c>FEHLER:</c> ein. <see cref="AlteBreiten"/> ist die Gegenprobe:
    /// feste Breiten wie vorher, dann muss die Pruefung anschlagen.
    /// </summary>
    public List<string>? Pruefung { get; set; }

    public bool AlteBreiten { get; set; }

    private (string Name, Rect2 Rahmen)? _tafel;

    private float Breite(Font schrift, string text, float groesse) => schrift.GetStringSize(text, fontSize: Math.Max(8, (int)MathF.Round(groesse * _f))).X / _f;

    private void Schreiben(Font schrift, Vector2 ort, string text, float groesse, Color farbe, HorizontalAlignment wo = HorizontalAlignment.Left)
    {
        var g = Math.Max(8, (int)MathF.Round(groesse * _f));
        var groesseText = schrift.GetStringSize(text, fontSize: g);
        if (wo == HorizontalAlignment.Center) { ort.X -= groesseText.X / 2; }
        if (Pruefung is not null && _tafel is { } t && text.Length > 0)
        {
            var innen = t.Rahmen.Grow(-6 * _f);
            var feld = new Rect2(ort.X, ort.Y - schrift.GetAscent(g), groesseText.X, groesseText.Y);
            if (feld.Position.X < innen.Position.X - 0.5f || feld.End.X > innen.End.X + 0.5f || feld.Position.Y < innen.Position.Y - 0.5f || feld.End.Y > innen.End.Y + 0.5f)
            {
                Pruefung.Add(string.Create(CultureInfo.InvariantCulture, $"FEHLER: \"{text}\" ragt aus {t.Name} (Text {feld.Position.X:0}..{feld.End.X:0} x {feld.Position.Y:0}..{feld.End.Y:0}, Tafel {innen.Position.X:0}..{innen.End.X:0} x {innen.Position.Y:0}..{innen.End.Y:0})"));
            }
        }
        // auf einer dunklen Tafel ist der dunkle Umriss nicht zu sehen und kostet nur einen Aufruf je Schrift
        _z.Text(schrift, ort, text, g, farbe, _tafel is { Name: not "Bild" } ? 0 : Math.Max(2, (int)(7 * _f)), Dunkel with { A = Dunkel.A * farbe.A });
    }

    private void Malen(WachtFlaeche z, string name, Vector2 ort, Color? farbe = null, float gross = 1)
    {
        var r = _zeichen.Stelle(name, _f);
        z.Bild(r, new Rect2(ort, r.Size * gross), farbe ?? Colors.White);
    }

    private readonly List<Rect2> _belegt = [];

    /// <summary>Kommt eine Tafel ueber etwas zu liegen, das schon da ist (Zahl, andere Tafel), beginnt eine neue Schicht, damit sie auch dessen Schrift verdeckt.</summary>
    private void Belegen(Rect2 flaeche)
    {
        if (_belegt.Any(r => r.Intersects(flaeche))) { _z.Schicht(); _belegt.Clear(); }
        _belegt.Add(flaeche);
    }

    public override void _Draw()
    {
        if (_welt is null) { return; }
        var (b, h) = (Size.X, Size.Y);
        _z.Beginnen(this);
        _belegt.Clear();
        // hinter einer offenen Tafel steht das Spiel: Karte, Schadenszahlen und Titel warten, bis sie zu ist (zusammen mit der Tasche waeren es sonst ueber 32 Aufrufe)
        var tafel = TafelOffen?.Invoke() == true;
        KarteFlaeche = Lage is { } offen && Karte && (AlteKarte || !tafel) ? KartenRahmen(offen) : null;
        foreach (var z in tafel ? [] : _zahlen)
        {
            var p = _bildpunkt(z.Ort) - new Vector2(0, 46 * _f * MathF.Sqrt(z.Alter / 0.9f));
            var platz = new Rect2(p - (new Vector2(60, 50) * _f), new Vector2(120, 70) * _f);
            // ganz unter der Karte sieht man sie nicht, sie kostete nur Zeichenaufrufe
            if (KarteFlaeche?.Encloses(platz) == true) { continue; }
            _belegt.Add(platz);
            Schreiben(_schrift.Fett, p, z.Text, 40, z.Farbe with { A = Math.Clamp((0.9f - z.Alter) * 4, 0, 1) }, HorizontalAlignment.Center);
        }

        // oben links: wo man ist, wer am Ende wartet, wie schwer (Skizze 03_b); ohne Dungeon wie in Schritt 1 nur der Name am Anfang
        if (Lage is { } lage) { Ortstafel(lage); }
        else if (_einblenden < 5) { Schreiben(_schrift.Titel, new Vector2(34, 56) * _f, _welt.Raum.Name, 32, Knochen with { A = Math.Clamp(5 - _einblenden, 0, 1) }); }
        _tafel = ("Bild", new Rect2(Vector2.Zero, Size));
        if (_welt.Finden(Gegner) is { } g)
        {
            Schreiben(_schrift.Titel, new Vector2(b / 2, 52 * _f), g.Boss ? _welt.Raum.Name : _t("aschling"), 30, g.Boss ? new Color("ff7a5a") : Knochen, HorizontalAlignment.Center);
            Belegen(new Rect2((b / 2) - (250 * _f), 20 * _f, 500 * _f, 66 * _f));
            Balken(new Rect2((b / 2) - (250 * _f), 66 * _f, 500 * _f, 18 * _f), (float)g.Leben / g.Voll);
        }
        else if (_satzAlter < 4) { Schreiben(_schrift.Titel, new Vector2(b / 2, 60 * _f), _satz, 34, Knochen with { A = Math.Clamp(MathF.Min(_satzAlter * 3, 4 - _satzAlter), 0, 1) }, HorizontalAlignment.Center); }
        _tafel = null;
        if (Lage is { } l2 && KarteFlaeche is { } rahmen) { KarteZeichnen(l2, rahmen); }
        if (!tafel && Lage is { } l3 && _titelAlter < 3.6f) { Titeltafel(l3); }

        // unten: die Leiste, durchsichtig, wenn eine Warnung darunter liegt (ARK-46 Fund 4)
        Belegen(LeisteFlaeche);
        _z.Ton = new Color(1, 1, 1, LeisteSicht);
        LeisteZeichnen(_z);
        _z.Schicht();
    }

    /// <summary>Wo die Leiste unten das Bild verdeckt (Lampe, Lebensbalken, Felder), in Bildpunkten.</summary>
    public Rect2 LeisteFlaeche => new(new Vector2((Size.X / 2) + ((420 - 960) * _f), Size.Y - (260 * _f)), new Vector2(1080 * _f, 260 * _f));

    /// <summary>Wie deckend die Leiste gerade ist (1 = ganz, sonst durchsichtig, weil eine Warnung darunter liegt).</summary>
    public float LeisteSicht { get; private set; } = 1;

    /// <summary>Liegt eine Warnung eines Bosses in dieser Flaeche des Bildes? (WachtBild rechnet die Warnungen am Boden ins Bild.)</summary>
    public Func<Rect2, bool>? WarnungIn { get; set; }

    /// <summary>Gegenprobe der Bossprobe: die Leiste bleibt wie vorher immer deckend.</summary>
    public bool AlteLeiste { get; set; }

    /// <summary>Ist gerade eine Tafel offen (Schnipsel, Tasche, Pause)? Dann zeichnet sich die Karte nicht, damit sich Tafel und Karte nie
    /// ueberlappen (ARK-46 Fund 6); nach dem Schliessen ist sie wieder da, wenn sie vorher offen war.</summary>
    public Func<bool>? TafelOffen { get; set; }

    /// <summary>Gegenprobe der Textprobe: die Karte zeichnet sich wie vorher auch unter einer offenen Tafel.</summary>
    public bool AlteKarte { get; set; }

    /// <summary>Wo die Karte beim letzten Zeichnen lag, in Bildpunkten; null = nicht gezeichnet.</summary>
    public Rect2? KarteFlaeche { get; private set; }

    private WachtFlaeche _z = null!;

    /// <summary>Unten: alles in den Einheiten der Skizze, Leiste 260 hoch.</summary>
    private void LeisteZeichnen(WachtFlaeche z)
    {
        if (_welt is null) { return; }
        var (b, h) = (Size.X, Size.Y);
        Vector2 P(float x, float y) => new((b / 2) + ((x - 960) * _f), h - ((260 - y) * _f));
        Malen(z, "leiste", P(420, 0));
        var leben = (float)_welt.Leben / _welt.LebenVoll;
        var balken = _zeichen.Stelle("leben", _f);
        z.DrawRect(new Rect2(P(493, 199), new Vector2(334 * _lebenSpur, 28) * _f), new Color(1, 0.86f, 0.70f, 0.55f));
        z.Bild(balken, new Rect2(P(493, 199), new Vector2(334 * leben, 28) * _f), leben < 0.3f ? Colors.White.Lerp(new Color(1.6f, 1.2f, 1.2f), 0.5f + (0.5f * MathF.Sin(Time.GetTicksMsec() * 0.008f))) : Colors.White, leben);
        Malen(z, "lampe", P(830, 0), _welt.Lebt ? null : new Color(0.35f, 0.35f, 0.40f));
        var voll = _welt.Z.Held.SeelenGrenze;
        for (var i = 0; i < voll; i++)
        {
            var a = MathF.PI * (0.92f + ((float)i / (voll - 1) * 1.16f));
            Malen(z, i < _welt.Seelenvorrat ? "tropfen_voll" : "tropfen_leer", P(960 + (MathF.Cos(a) * 112) - 10, 138 + (MathF.Sin(a) * 112) - 16), i >= _welt.Seelenvorrat && _blinkt > 0 ? new Color(1 + (_blinkt * 2), 1, 1) : null);
        }
        for (var i = 0; i < 4; i++)
        {
            var geht = _welt.Seelenvorrat >= _kosten[i] && (i != 3 || _welt.KannHeilen);
            var o = P(1092 + (89 * i), 144);
            Malen(z, "feld", o, new Color(1, 1, 1).Lerp(new Color(2.2f, 1.9f, 1.3f), _gedrueckt[i]));
            Malen(z, Felder[i], o + (new Vector2(12, 8) * _f), geht ? null : new Color(0.45f, 0.45f, 0.5f, 0.45f), 0.875f);
            if (i == 2 && _welt.Eisen > 0) { z.DrawRect(new Rect2(o + (new Vector2(2, 66) * _f), new Vector2(76 * _welt.Eisen / _welt.Z.Eisenhaut.Dauer, 4) * _f), new Color("dfe3ea")); }
            Taste(z, o + (new Vector2(80, 76) * _f), Tasten(i));
            for (var k = 0; k < _kosten[i]; k++) { z.DrawCircle(o + (new Vector2(40 + ((k - ((_kosten[i] - 1) / 2f)) * 16), 90) * _f), 5.5f * _f, geht ? Seele : new Color("3a5550"), antialiased: true); }
        }
    }

    /// <summary>Kleines Schild an der unteren rechten Ecke eines Feldes (Skizze 02, von Nico angenommen).</summary>
    private void Taste(WachtFlaeche z, Vector2 ecke, (string Maus, string Text, bool Knopf) t)
    {
        if (t.Maus.Length > 0)
        {
            var bild = _zeichen.Stelle(t.Maus, _f * 0.5f);
            var r = new Rect2(ecke - bild.Size + new Vector2(4, 0) * _f, bild.Size);
            z.DrawRect(r.Grow(3 * _f), new Color("f3ead8"));
            z.DrawRect(r.Grow(3 * _f), new Color("a9977a"), false, MathF.Max(1, 1.5f * _f));
            z.Bild(bild, r, Colors.White);
            return;
        }
        if (t.Text.Length == 0) { return; }
        var g = Math.Max(8, (int)MathF.Round(19 * _f));
        var breit = MathF.Max(26 * _f, _schrift.Fett.GetStringSize(t.Text, fontSize: g).X + (12 * _f));
        var kasten = new Rect2(ecke - new Vector2(breit - (4 * _f), 26 * _f), new Vector2(breit, 28 * _f));
        z.DrawRect(kasten, t.Knopf ? new Color("232a33") : new Color("f3ead8"));
        z.DrawRect(new Rect2(kasten.Position + new Vector2(0, kasten.Size.Y - (3 * _f)), new Vector2(kasten.Size.X, 3 * _f)), t.Knopf ? new Color("4a5562") : new Color("a9977a"));
        z.Text(_schrift.Fett, new Vector2(kasten.Position.X + ((breit - _schrift.Fett.GetStringSize(t.Text, fontSize: g).X) / 2), kasten.Position.Y + (20 * _f)), t.Text, g, t.Knopf ? Knochen : new Color("1c1712"));
    }

    private static readonly Color Gold = new("f0b04c"), Matt = new("9a8f7c"), Feind = new("e0523a"), Tuerkis = new("5fd3c3"), Grund = new(0.03f, 0.035f, 0.05f, 0.82f);

    private void Raute(Vector2 m, float r, Color farbe, bool voll)
    {
        Vector2[] p = [m + new Vector2(0, -r), m + new Vector2(r, 0), m + new Vector2(0, r), m + new Vector2(-r, 0)];
        _z.Vieleck(p, farbe, voll, MathF.Max(1, 1.6f * _f));
    }

    /// <summary>Erste Zeile der Ortstafel und Boss des Abschnitts, wie sie fuer diese Lage stehen muessen.</summary>
    public string OrtSoll(WachtLage l) => string.Format(CultureInfo.InvariantCulture, _t("ort_dungeon"), WachtGenerator.Abschnitte[l.Dungeon.Abschnitt], l.Dungeon.Nummer) + " | " + WachtGenerator.Bosse[l.Dungeon.Abschnitt];

    private void Ortstafel(WachtLage l)
    {
        var d = l.Dungeon;
        var oben = string.Format(CultureInfo.InvariantCulture, _t("ort_dungeon"), WachtGenerator.Abschnitte[d.Abschnitt], d.Nummer);
        var haupt = d.Hauptweg.ToList().IndexOf(l.Raum);
        var raum = haupt >= 0 ? string.Format(CultureInfo.InvariantCulture, _t("ort_haupt"), _welt.Raum.Name, haupt + 1, d.Hauptweg.Count) : string.Format(CultureInfo.InvariantCulture, _t("ort_neben"), _welt.Raum.Name);
        // so breit wie der laengste Text (Boss-Name rechts neben den Rauten), mindestens wie in Skizze 03_b
        var breit = AlteBreiten ? 560 : MathF.Max(560, MathF.Max(MathF.Max(30 + Breite(_schrift.Titel, oben, 30), 30 + Breite(_schrift.Text, raum, 21)), 396 + Breite(_schrift.Titel, WachtGenerator.Bosse[d.Abschnitt], 24)) + 30);
        var rahmen = new Rect2(Vector2.Zero, new Vector2(breit, 172) * _f);
        _tafel = ("Ortstafel", rahmen);
        Belegen(rahmen);
        _z.DrawRect(rahmen, Grund);
        Schreiben(_schrift.Titel, new Vector2(30, 44) * _f, oben, 30, Knochen);
        GezeichneterOrt = OrtSoll(l);
        Schreiben(_schrift.Text, new Vector2(30, 76) * _f, raum, 21, Matt);
        for (var i = 0; i < 10; i++)
        {
            var nr = i + 1;
            Raute(new Vector2(42 + (i * 31), 108) * _f, 10.5f * _f, nr <= d.Nummer ? Gold : Matt with { A = 0.7f }, nr < d.Nummer);
        }
        _z.DrawCircle(new Vector2(372, 108) * _f, 13 * _f, Feind, false, MathF.Max(1, 2 * _f), true);
        _z.DrawCircle(new Vector2(368, 106) * _f, 2.5f * _f, Feind, true, -1, true);
        _z.DrawCircle(new Vector2(376, 106) * _f, 2.5f * _f, Feind, true, -1, true);
        _z.DrawLine(new Vector2(367, 113) * _f, new Vector2(377, 113) * _f, Feind, MathF.Max(1, 1.5f * _f), true);
        Schreiben(_schrift.Titel, new Vector2(396, 117) * _f, WachtGenerator.Bosse[d.Abschnitt], 24, Feind);
        Schreiben(_schrift.Text, new Vector2(30, 152) * _f, _t("schwierigkeit"), 18, Knochen);
        var punkte = (int)MathF.Ceiling(d.Schwierigkeit / 3f);
        for (var i = 0; i < 10; i++) { _z.DrawCircle(new Vector2(142 + (i * 13), 146) * _f, 4 * _f, i < punkte ? Gold : Matt with { A = 0.5f }, true, -1, true); }
        Schreiben(_schrift.Text, new Vector2(282, 152) * _f, string.Format(CultureInfo.InvariantCulture, _t("stufe"), d.Schwierigkeit), 18, Matt);
        _tafel = null;
    }

    private const float Feld = 46, Abst = 64;

    private string Kartentitel(WachtDungeon d) => string.Format(CultureInfo.InvariantCulture, _t("karte_titel"), d.Nummer, d.Titel);

    /// <summary>Wo die Karte liegt, in Bildpunkten.</summary>
    private Rect2 KartenRahmen(WachtLage l)
    {
        var d = l.Dungeon;
        var (minX, maxX, maxY) = (d.Lage.Min(p => p.X), d.Lage.Max(p => p.X), d.Lage.Max(p => p.Y));
        var breit = MathF.Max(520, ((maxX - minX + 1) * Abst) + 60);
        if (!AlteBreiten)
        {
            // Titel und die zwei Spalten der Legende muessen hineinpassen
            var legende = new[] { "legende_du", "legende_betreten", "legende_offen", "legende_neben", "legende_gegner", "legende_treppe", "legende_boss" }.Max(n => Breite(_schrift.Text, _t(n), 17));
            breit = MathF.Max(breit, MathF.Max(Breite(_schrift.Titel, Kartentitel(d), 26) + 60, 2 * (58 + legende + 16)));
        }
        var o = new Vector2(KarteMitte ? ((Size.X / _f) - breit) / 2 : (Size.X / _f) - breit - 40, 200);
        return new Rect2(o * _f, new Vector2(breit, ((maxY + 1) * Abst) + 220) * _f);
    }

    /// <summary>Karte des Dungeons (Tab): jedes Zeichen steht in der Legende darunter (Fund Chat: rote und gelbe Punkte fehlten).</summary>
    private void KarteZeichnen(WachtLage l, Rect2 rahmen)
    {
        var d = l.Dungeon;
        var (minX, maxY) = (d.Lage.Min(p => p.X), d.Lage.Max(p => p.Y));
        var (o, breit) = (rahmen.Position / _f, rahmen.Size.X / _f);
        _tafel = ("Karte", rahmen);
        Belegen(rahmen);
        _z.DrawRect(rahmen, new Color(0.03f, 0.035f, 0.05f, 0.92f));
        _z.DrawRect(rahmen, new Color("8a6630"), false, MathF.Max(1, 2 * _f));
        Schreiben(_schrift.Titel, (o + new Vector2(24, 40)) * _f, Kartentitel(d), 26, Knochen);
        // Norden oben: Y waechst nach oben, also von unten zeichnen
        Vector2 M(int r) => o + new Vector2(30 + ((d.Lage[r].X - minX) * Abst) + (Feld / 2), 70 + ((maxY - d.Lage[r].Y) * Abst) + (Feld / 2));
        bool Bekannt(int r) => l.Besucht.Contains(r) || d.Raeume[r].Tueren.Any(t => t.Ziel >= 0 && l.Besucht.Contains(t.Ziel));
        for (var r = 0; r < d.Raeume.Count; r++)
        {
            foreach (var t in d.Raeume[r].Tueren.Where(t => t.Ziel > r && Bekannt(r) && Bekannt(t.Ziel))) { _z.DrawLine(M(r) * _f, M(t.Ziel) * _f, Matt, MathF.Max(1, 3 * _f)); }
        }
        for (var r = 0; r < d.Raeume.Count; r++)
        {
            if (!Bekannt(r)) { continue; }
            var neben = !d.Hauptweg.Contains(r);
            var rect = new Rect2((M(r) - new Vector2(Feld / 2, Feld / 2)) * _f, new Vector2(Feld, Feld) * _f);
            var rand = r == l.Raum ? Gold : neben ? Tuerkis : new Color("c9c0ae");
            _z.DrawRect(rect, l.Besucht.Contains(r) ? new Color(0.13f, 0.14f, 0.17f) : new Color(0.05f, 0.06f, 0.08f));
            if (l.Besucht.Contains(r)) { _z.DrawRect(rect, rand, false, MathF.Max(1, 2.5f * _f)); }
            else { Gestrichelt(rect, rand); }
            var m = M(r) * _f;
            if (r == l.Raum) { _z.DrawCircle(m, 7 * _f, Gold, true, -1, true); }
            else if (l.Gegner.TryGetValue(r, out var n) && n > 0) { _z.DrawCircle(m, 6 * _f, Feind, true, -1, true); }
            if (d.Raeume[r].Art == WachtRaumArt.Treppe) { Treppe(m); }
            if (d.Raeume[r].Art == WachtRaumArt.Boss) { _z.DrawCircle(m + (new Vector2(14, -14) * _f), 7 * _f, Feind, false, MathF.Max(1, 2 * _f), true); }
        }
        // Legende: jedes Zeichen der Karte
        var y = o.Y + 70 + ((maxY + 1) * Abst) + 12;
        var zeilen = new (Action<Vector2> Zeichen, string Text)[]
        {
            (p => { _z.DrawRect(new Rect2(p - new Vector2(9, 9) * _f, new Vector2(18, 18) * _f), Gold, false, 2 * _f); _z.DrawCircle(p, 4 * _f, Gold, true, -1, true); }, _t("legende_du")),
            (p => _z.DrawRect(new Rect2(p - new Vector2(9, 9) * _f, new Vector2(18, 18) * _f), new Color("c9c0ae"), false, 2 * _f), _t("legende_betreten")),
            (p => Gestrichelt(new Rect2(p - new Vector2(9, 9) * _f, new Vector2(18, 18) * _f), new Color("c9c0ae")), _t("legende_offen")),
            (p => _z.DrawRect(new Rect2(p - new Vector2(9, 9) * _f, new Vector2(18, 18) * _f), Tuerkis, false, 2 * _f), _t("legende_neben")),
            (p => _z.DrawCircle(p, 5 * _f, Feind, true, -1, true), _t("legende_gegner")),
            (Treppe, _t("legende_treppe")),
            (p => _z.DrawCircle(p, 7 * _f, Feind, false, 2 * _f, true), _t("legende_boss")),
        };
        for (var i = 0; i < zeilen.Length; i++)
        {
            var p = new Vector2(o.X + 40 + ((i % 2) * (breit / 2)), y + ((i / 2) * 28));
            zeilen[i].Zeichen(p * _f);
            Schreiben(_schrift.Text, (p + new Vector2(18, 6)) * _f, zeilen[i].Text, 17, Matt);
        }
        _tafel = null;
    }

    private void Gestrichelt(Rect2 r, Color farbe)
    {
        var dick = MathF.Max(1, 2 * _f);
        Vector2[] e = [r.Position, r.Position + new Vector2(r.Size.X, 0), r.End, r.Position + new Vector2(0, r.Size.Y)];
        for (var k = 0; k < 4; k++) { _z.DrawDashedLine(e[k], e[(k + 1) % 4], farbe, dick, 5 * _f); }
    }

    private void Treppe(Vector2 m)
    {
        for (var k = 0; k < 3; k++) { _z.DrawLine(m + (new Vector2(-8 + (k * 5), 6 - (k * 5)) * _f), m + (new Vector2(-3 + (k * 5), 6 - (k * 5)) * _f), Tuerkis, MathF.Max(1, 2 * _f)); _z.DrawLine(m + (new Vector2(-3 + (k * 5), 6 - (k * 5)) * _f), m + (new Vector2(-3 + (k * 5), 1 - (k * 5)) * _f), Tuerkis, MathF.Max(1, 2 * _f)); }
    }

    private void Titeltafel(WachtLage l)
    {
        var a = Math.Clamp(MathF.Min(_titelAlter * 3, (3.6f - _titelAlter) * 2), 0, 1);
        var (b, h) = (Size.X / _f, Size.Y / _f);
        var d = l.Dungeon;
        var titel = string.Format(CultureInfo.InvariantCulture, _t("titel_dungeon"), d.Nummer, d.Titel);
        var unter = string.Format(CultureInfo.InvariantCulture, _t("titel_unter"), d.Abschnitt + 1, WachtGenerator.Abschnitte[d.Abschnitt], WachtGenerator.Bosse[d.Abschnitt]);
        // breit genug fuer beide Zeilen mit Rand (Fund ARK-31: die Unterzeile stiess an den Rahmen)
        var breit = AlteBreiten ? 580 : MathF.Max(580, MathF.Max(Breite(_schrift.Titel, titel, 38), Breite(_schrift.Text, unter, 21)) + 64);
        var r = new Rect2(new Vector2((b / 2) - (breit / 2), h - 450) * _f, new Vector2(breit, 118) * _f);
        // die offene Karte nennt denselben Titel: am Tablet liegt sie in der Mitte, beide lagen dort uebereinander
        if (KarteFlaeche?.Intersects(r) == true) { return; }
        _tafel = ("Titeltafel", r);
        Belegen(r);
        _z.DrawRect(r, new Color(0.03f, 0.035f, 0.05f, 0.92f * a));
        _z.DrawRect(r, new Color(0.54f, 0.4f, 0.19f, a), false, MathF.Max(1, 2 * _f));
        Schreiben(_schrift.Titel, new Vector2(b / 2, h - 386) * _f, titel, 38, Knochen with { A = a }, HorizontalAlignment.Center);
        Schreiben(_schrift.Text, new Vector2(b / 2, h - 352) * _f, unter, 21, Matt with { A = a }, HorizontalAlignment.Center);
        _tafel = null;
    }

    private void Balken(Rect2 r, float anteil)
    {
        _z.DrawRect(r, new Color("0a0d12"));
        _z.DrawRect(new Rect2(r.Position, new Vector2(r.Size.X * anteil, r.Size.Y)), new Color("d8452c"));
        _z.DrawRect(r, new Color("8a6630"), false, MathF.Max(1, 2 * _f));
    }
}
