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
    private readonly Dictionary<string, string> _quelle = JsonSerializer.Deserialize<Dictionary<string, string>>(json)!;
    private readonly Dictionary<(string, float), ImageTexture> _fertig = [];

    public ImageTexture Bild(string name, float mass)
    {
        if (_fertig.TryGetValue((name, mass), out var da)) { return da; }
        var b = new Image();
        if (b.LoadSvgFromString(_quelle[name], mass) != Error.Ok) { throw new InvalidOperationException("Zeichnung nicht lesbar: " + name); }
        return _fertig[(name, mass)] = ImageTexture.CreateFromImage(b);
    }

    /// <summary>Andere Fenstergroesse: die alten Bilder braucht niemand mehr.</summary>
    public void Vergessen() => _fertig.Clear();
}

/// <summary>Schriften des Pakets (Alegreya und Alegreya Sans, OFL).</summary>
public sealed class WachtSchrift(string ordner)
{
    public Font Titel { get; } = GD.Load<Font>(ordner + "schrift/alegreya_fett.woff2");
    public Font Text { get; } = GD.Load<Font>(ordner + "schrift/alegreya_sans.woff2");
    public Font Fett { get; } = GD.Load<Font>(ordner + "schrift/alegreya_sans_fett.woff2");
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
        AddChild(_leiste = new WachtLeiste { Zeichnen = LeisteZeichnen, MouseFilter = MouseFilterEnum.Ignore });
        _leiste.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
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
        if (_leiste is not null) { _leiste.Modulate = Colors.White; }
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
        if (_leiste is not null) { _leiste.Modulate = new Color(1, 1, 1, LeisteSicht); }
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
        DrawStringOutline(schrift, ort, text, fontSize: g, size: Math.Max(2, (int)(7 * _f)), modulate: Dunkel with { A = Dunkel.A * farbe.A });
        DrawString(schrift, ort, text, fontSize: g, modulate: farbe);
    }

    private void Malen(CanvasItem z, string name, Vector2 ort, Color? farbe = null, float gross = 1) => z.DrawTextureRect(_zeichen.Bild(name, _f), new Rect2(ort, _zeichen.Bild(name, _f).GetSize() * gross), false, farbe);

    public override void _Draw()
    {
        if (_welt is null) { return; }
        var (b, h) = (Size.X, Size.Y);
        foreach (var z in _zahlen)
        {
            var p = _bildpunkt(z.Ort) - new Vector2(0, 46 * _f * MathF.Sqrt(z.Alter / 0.9f));
            Schreiben(_schrift.Fett, p, z.Text, 40, z.Farbe with { A = Math.Clamp((0.9f - z.Alter) * 4, 0, 1) }, HorizontalAlignment.Center);
        }

        // oben links: wo man ist, wer am Ende wartet, wie schwer (Skizze 03_b); ohne Dungeon wie in Schritt 1 nur der Name am Anfang
        if (Lage is { } lage) { Ortstafel(lage); }
        else if (_einblenden < 5) { Schreiben(_schrift.Titel, new Vector2(34, 56) * _f, _welt.Raum.Name, 32, Knochen with { A = Math.Clamp(5 - _einblenden, 0, 1) }); }
        _tafel = ("Bild", new Rect2(Vector2.Zero, Size));
        if (_welt.Finden(Gegner) is { } g)
        {
            Schreiben(_schrift.Titel, new Vector2(b / 2, 52 * _f), g.Boss ? _welt.Raum.Name : _t("aschling"), 30, g.Boss ? new Color("ff7a5a") : Knochen, HorizontalAlignment.Center);
            Balken(new Rect2((b / 2) - (250 * _f), 66 * _f, 500 * _f, 18 * _f), (float)g.Leben / g.Voll);
        }
        else if (_satzAlter < 4) { Schreiben(_schrift.Titel, new Vector2(b / 2, 60 * _f), _satz, 34, Knochen with { A = Math.Clamp(MathF.Min(_satzAlter * 3, 4 - _satzAlter), 0, 1) }, HorizontalAlignment.Center); }
        _tafel = null;
        KarteFlaeche = null;
        if (Lage is { } l2 && Karte && (AlteKarte || TafelOffen?.Invoke() != true)) { KarteZeichnen(l2); }
        if (Lage is { } l3 && _titelAlter < 3.6f) { Titeltafel(l3); }

        // unten: die Leiste zeichnet sich selbst (eigene Ebene, damit sie durchsichtig werden kann, ARK-46 Fund 4)
        _leiste?.QueueRedraw();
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

    private WachtLeiste? _leiste;

    /// <summary>Unten: alles in den Einheiten der Skizze, Leiste 260 hoch.</summary>
    private void LeisteZeichnen(CanvasItem z)
    {
        if (_welt is null) { return; }
        var (b, h) = (Size.X, Size.Y);
        Vector2 P(float x, float y) => new((b / 2) + ((x - 960) * _f), h - ((260 - y) * _f));
        Malen(z, "leiste", P(420, 0));
        var leben = (float)_welt.Leben / _welt.LebenVoll;
        var balken = _zeichen.Bild("leben", _f);
        z.DrawRect(new Rect2(P(493, 199), new Vector2(334 * _lebenSpur, 28) * _f), new Color(1, 0.86f, 0.70f, 0.55f));
        z.DrawTextureRectRegion(balken, new Rect2(P(493, 199), new Vector2(334 * leben, 28) * _f), new Rect2(0, 0, balken.GetWidth() * leben, balken.GetHeight()), leben < 0.3f ? Colors.White.Lerp(new Color(1.6f, 1.2f, 1.2f), 0.5f + (0.5f * MathF.Sin(Time.GetTicksMsec() * 0.008f))) : Colors.White);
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
    private void Taste(CanvasItem z, Vector2 ecke, (string Maus, string Text, bool Knopf) t)
    {
        if (t.Maus.Length > 0)
        {
            var bild = _zeichen.Bild(t.Maus, _f * 0.5f);
            var r = new Rect2(ecke - bild.GetSize() + new Vector2(4, 0) * _f, bild.GetSize());
            z.DrawRect(r.Grow(3 * _f), new Color("f3ead8"));
            z.DrawRect(r.Grow(3 * _f), new Color("a9977a"), false, MathF.Max(1, 1.5f * _f));
            z.DrawTextureRect(bild, r, false);
            return;
        }
        if (t.Text.Length == 0) { return; }
        var g = Math.Max(8, (int)MathF.Round(19 * _f));
        var breit = MathF.Max(26 * _f, _schrift.Fett.GetStringSize(t.Text, fontSize: g).X + (12 * _f));
        var kasten = new Rect2(ecke - new Vector2(breit - (4 * _f), 26 * _f), new Vector2(breit, 28 * _f));
        z.DrawRect(kasten, t.Knopf ? new Color("232a33") : new Color("f3ead8"));
        z.DrawRect(new Rect2(kasten.Position + new Vector2(0, kasten.Size.Y - (3 * _f)), new Vector2(kasten.Size.X, 3 * _f)), t.Knopf ? new Color("4a5562") : new Color("a9977a"));
        z.DrawString(_schrift.Fett, new Vector2(kasten.Position.X + ((breit - _schrift.Fett.GetStringSize(t.Text, fontSize: g).X) / 2), kasten.Position.Y + (20 * _f)), t.Text, fontSize: g, modulate: t.Knopf ? Knochen : new Color("1c1712"));
    }

    private static readonly Color Gold = new("f0b04c"), Matt = new("9a8f7c"), Feind = new("e0523a"), Tuerkis = new("5fd3c3"), Grund = new(0.03f, 0.035f, 0.05f, 0.82f);

    private void Raute(Vector2 m, float r, Color farbe, bool voll)
    {
        Vector2[] p = [m + new Vector2(0, -r), m + new Vector2(r, 0), m + new Vector2(0, r), m + new Vector2(-r, 0)];
        if (voll) { DrawColoredPolygon(p, farbe); }
        DrawPolyline([.. p, p[0]], farbe, MathF.Max(1, 1.6f * _f), true);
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
        DrawRect(rahmen, Grund);
        Schreiben(_schrift.Titel, new Vector2(30, 44) * _f, oben, 30, Knochen);
        GezeichneterOrt = OrtSoll(l);
        Schreiben(_schrift.Text, new Vector2(30, 76) * _f, raum, 21, Matt);
        for (var i = 0; i < 10; i++)
        {
            var nr = i + 1;
            Raute(new Vector2(42 + (i * 31), 108) * _f, 10.5f * _f, nr <= d.Nummer ? Gold : Matt with { A = 0.7f }, nr < d.Nummer);
        }
        DrawCircle(new Vector2(372, 108) * _f, 13 * _f, Feind, false, MathF.Max(1, 2 * _f), true);
        DrawCircle(new Vector2(368, 106) * _f, 2.5f * _f, Feind, true, -1, true);
        DrawCircle(new Vector2(376, 106) * _f, 2.5f * _f, Feind, true, -1, true);
        DrawLine(new Vector2(367, 113) * _f, new Vector2(377, 113) * _f, Feind, MathF.Max(1, 1.5f * _f), true);
        Schreiben(_schrift.Titel, new Vector2(396, 117) * _f, WachtGenerator.Bosse[d.Abschnitt], 24, Feind);
        Schreiben(_schrift.Text, new Vector2(30, 152) * _f, _t("schwierigkeit"), 18, Knochen);
        var punkte = (int)MathF.Ceiling(d.Schwierigkeit / 3f);
        for (var i = 0; i < 10; i++) { DrawCircle(new Vector2(142 + (i * 13), 146) * _f, 4 * _f, i < punkte ? Gold : Matt with { A = 0.5f }, true, -1, true); }
        Schreiben(_schrift.Text, new Vector2(282, 152) * _f, string.Format(CultureInfo.InvariantCulture, _t("stufe"), d.Schwierigkeit), 18, Matt);
        _tafel = null;
    }

    /// <summary>Karte des Dungeons (Tab): jedes Zeichen steht in der Legende darunter (Fund Chat: rote und gelbe Punkte fehlten).</summary>
    private void KarteZeichnen(WachtLage l)
    {
        var d = l.Dungeon;
        var (minX, maxX, maxY) = (d.Lage.Min(p => p.X), d.Lage.Max(p => p.X), d.Lage.Max(p => p.Y));
        const float Feld = 46, Abst = 64;
        var kartentitel = string.Format(CultureInfo.InvariantCulture, _t("karte_titel"), d.Nummer, d.Titel);
        var breit = MathF.Max(520, ((maxX - minX + 1) * Abst) + 60);
        if (!AlteBreiten)
        {
            // Titel und die zwei Spalten der Legende muessen hineinpassen
            var legende = new[] { "legende_du", "legende_betreten", "legende_offen", "legende_neben", "legende_gegner", "legende_treppe", "legende_boss" }.Max(n => Breite(_schrift.Text, _t(n), 17));
            breit = MathF.Max(breit, MathF.Max(Breite(_schrift.Titel, kartentitel, 26) + 60, 2 * (58 + legende + 16)));
        }
        var hoch = ((maxY + 1) * Abst) + 220;
        var o = new Vector2(KarteMitte ? ((Size.X / _f) - breit) / 2 : (Size.X / _f) - breit - 40, 200);
        _tafel = ("Karte", new Rect2(o * _f, new Vector2(breit, hoch) * _f));
        KarteFlaeche = _tafel.Value.Rahmen;
        DrawRect(new Rect2(o * _f, new Vector2(breit, hoch) * _f), new Color(0.03f, 0.035f, 0.05f, 0.92f));
        DrawRect(new Rect2(o * _f, new Vector2(breit, hoch) * _f), new Color("8a6630"), false, MathF.Max(1, 2 * _f));
        Schreiben(_schrift.Titel, (o + new Vector2(24, 40)) * _f, kartentitel, 26, Knochen);
        // Norden oben: Y waechst nach oben, also von unten zeichnen
        Vector2 M(int r) => o + new Vector2(30 + ((d.Lage[r].X - minX) * Abst) + (Feld / 2), 70 + ((maxY - d.Lage[r].Y) * Abst) + (Feld / 2));
        bool Bekannt(int r) => l.Besucht.Contains(r) || d.Raeume[r].Tueren.Any(t => t.Ziel >= 0 && l.Besucht.Contains(t.Ziel));
        for (var r = 0; r < d.Raeume.Count; r++)
        {
            foreach (var t in d.Raeume[r].Tueren.Where(t => t.Ziel > r && Bekannt(r) && Bekannt(t.Ziel))) { DrawLine(M(r) * _f, M(t.Ziel) * _f, Matt, MathF.Max(1, 3 * _f)); }
        }
        for (var r = 0; r < d.Raeume.Count; r++)
        {
            if (!Bekannt(r)) { continue; }
            var neben = !d.Hauptweg.Contains(r);
            var rect = new Rect2((M(r) - new Vector2(Feld / 2, Feld / 2)) * _f, new Vector2(Feld, Feld) * _f);
            var rand = r == l.Raum ? Gold : neben ? Tuerkis : new Color("c9c0ae");
            DrawRect(rect, l.Besucht.Contains(r) ? new Color(0.13f, 0.14f, 0.17f) : new Color(0.05f, 0.06f, 0.08f));
            if (l.Besucht.Contains(r)) { DrawRect(rect, rand, false, MathF.Max(1, 2.5f * _f)); }
            else { Gestrichelt(rect, rand); }
            var m = M(r) * _f;
            if (r == l.Raum) { DrawCircle(m, 7 * _f, Gold, true, -1, true); }
            else if (l.Gegner.TryGetValue(r, out var n) && n > 0) { DrawCircle(m, 6 * _f, Feind, true, -1, true); }
            if (d.Raeume[r].Art == WachtRaumArt.Treppe) { Treppe(m); }
            if (d.Raeume[r].Art == WachtRaumArt.Boss) { DrawCircle(m + (new Vector2(14, -14) * _f), 7 * _f, Feind, false, MathF.Max(1, 2 * _f), true); }
        }
        // Legende: jedes Zeichen der Karte
        var y = o.Y + 70 + ((maxY + 1) * Abst) + 12;
        var zeilen = new (Action<Vector2> Zeichen, string Text)[]
        {
            (p => { DrawRect(new Rect2(p - new Vector2(9, 9) * _f, new Vector2(18, 18) * _f), Gold, false, 2 * _f); DrawCircle(p, 4 * _f, Gold, true, -1, true); }, _t("legende_du")),
            (p => DrawRect(new Rect2(p - new Vector2(9, 9) * _f, new Vector2(18, 18) * _f), new Color("c9c0ae"), false, 2 * _f), _t("legende_betreten")),
            (p => Gestrichelt(new Rect2(p - new Vector2(9, 9) * _f, new Vector2(18, 18) * _f), new Color("c9c0ae")), _t("legende_offen")),
            (p => DrawRect(new Rect2(p - new Vector2(9, 9) * _f, new Vector2(18, 18) * _f), Tuerkis, false, 2 * _f), _t("legende_neben")),
            (p => DrawCircle(p, 5 * _f, Feind, true, -1, true), _t("legende_gegner")),
            (Treppe, _t("legende_treppe")),
            (p => DrawCircle(p, 7 * _f, Feind, false, 2 * _f, true), _t("legende_boss")),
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
        for (var k = 0; k < 4; k++) { DrawDashedLine(e[k], e[(k + 1) % 4], farbe, dick, 5 * _f); }
    }

    private void Treppe(Vector2 m)
    {
        for (var k = 0; k < 3; k++) { DrawLine(m + (new Vector2(-8 + (k * 5), 6 - (k * 5)) * _f), m + (new Vector2(-3 + (k * 5), 6 - (k * 5)) * _f), Tuerkis, MathF.Max(1, 2 * _f)); DrawLine(m + (new Vector2(-3 + (k * 5), 6 - (k * 5)) * _f), m + (new Vector2(-3 + (k * 5), 1 - (k * 5)) * _f), Tuerkis, MathF.Max(1, 2 * _f)); }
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
        _tafel = ("Titeltafel", r);
        DrawRect(r, new Color(0.03f, 0.035f, 0.05f, 0.92f * a));
        DrawRect(r, new Color(0.54f, 0.4f, 0.19f, a), false, MathF.Max(1, 2 * _f));
        Schreiben(_schrift.Titel, new Vector2(b / 2, h - 386) * _f, titel, 38, Knochen with { A = a }, HorizontalAlignment.Center);
        Schreiben(_schrift.Text, new Vector2(b / 2, h - 352) * _f, unter, 21, Matt with { A = a }, HorizontalAlignment.Center);
        _tafel = null;
    }

    private void Balken(Rect2 r, float anteil)
    {
        DrawRect(r, new Color("0a0d12"));
        DrawRect(new Rect2(r.Position, new Vector2(r.Size.X * anteil, r.Size.Y)), new Color("d8452c"));
        DrawRect(r, new Color("8a6630"), false, MathF.Max(1, 2 * _f));
    }
}
