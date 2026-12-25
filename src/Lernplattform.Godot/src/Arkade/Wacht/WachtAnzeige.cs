using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json;
using Godot;
using Lernplattform.GodotTeil.Arkade.Wacht;

namespace Lernplattform.GodotSpiel.Arkade.Wacht;

/// <summary>Zeichnungen des Pakets (<c>daten/wacht_zeichen.json</c>, SVG): je Fenstergroesse einmal scharf gerechnet.</summary>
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
    private int[] _kosten = [];
    private float _f = 1, _lebenSpur = 1, _satzAlter = 99, _blinkt, _einblenden;
    private float[] _gedrueckt = new float[4];
    private string _satz = "";

    /// <summary>Taste eines Feldes (0 bis 3): Maus-Zeichnung oder leer, Text, ob es ein Controller-Knopf ist.</summary>
    public Func<int, (string Maus, string Text, bool Knopf)> Tasten { get; set; } = _ => ("", "", false);

    /// <summary>Gegner, dessen Leben oben steht (0 = keiner).</summary>
    public int Gegner { get; set; }

    public void Beginnen(WachtZeichen zeichen, WachtSchrift schrift, Func<string, string> t, Func<Vector3, Vector2> bildpunkt, WachtWelt welt)
    {
        (_zeichen, _schrift, _t, _bildpunkt) = (zeichen, schrift, t, bildpunkt);
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        // liegt ueber dem ganzen Bild und laesst jeden Klick ans Spiel durch: darunter schluckte sonst eine Flaeche des Startprogramms die Klicks am oberen Rand
        MouseFilter = MouseFilterEnum.Pass;
        Runde(welt);
    }

    public void Runde(WachtWelt welt)
    {
        _welt = welt;
        _kosten = [0, welt.Z.Seelenhieb.Seelen, welt.Z.Eisenhaut.Seelen, welt.Z.Laterne.Seelen];
        _zahlen.Clear();
        (_lebenSpur, _satzAlter, _einblenden, Gegner) = (1, 99, 0, 0);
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
        }
    }

    private void Zahl(Vector3 ort, int wert, Color farbe, string davor = "") => _zahlen.Add((ort, davor + wert.ToString(CultureInfo.InvariantCulture), farbe, 0));

    public void Zeigen(float zeit)
    {
        var soll = (float)_welt.Leben / _welt.Z.Held.Leben;
        _lebenSpur = soll > _lebenSpur ? soll : Mathf.MoveToward(_lebenSpur, soll, zeit * 0.35f);
        _satzAlter += zeit;
        _einblenden += zeit;
        _blinkt = Mathf.MoveToward(_blinkt, 0, zeit * 1.8f);
        for (var i = 0; i < 4; i++) { _gedrueckt[i] = Mathf.MoveToward(_gedrueckt[i], 0, zeit * 5); }
        for (var i = _zahlen.Count - 1; i >= 0; i--) { var z = _zahlen[i]; if ((z.Alter += zeit) > 0.9f) { _zahlen.RemoveAt(i); } else { _zahlen[i] = z; } }
        QueueRedraw();
    }

    private void Schreiben(Font schrift, Vector2 ort, string text, float groesse, Color farbe, HorizontalAlignment wo = HorizontalAlignment.Left)
    {
        var g = Math.Max(8, (int)MathF.Round(groesse * _f));
        if (wo == HorizontalAlignment.Center) { ort.X -= schrift.GetStringSize(text, fontSize: g).X / 2; }
        DrawStringOutline(schrift, ort, text, fontSize: g, size: Math.Max(2, (int)(7 * _f)), modulate: Dunkel with { A = Dunkel.A * farbe.A });
        DrawString(schrift, ort, text, fontSize: g, modulate: farbe);
    }

    private void Malen(string name, Vector2 ort, Color? farbe = null, float gross = 1) => DrawTextureRect(_zeichen.Bild(name, _f), new Rect2(ort, _zeichen.Bild(name, _f).GetSize() * gross), false, farbe);

    public override void _Draw()
    {
        if (_welt is null) { return; }
        var (b, h) = (Size.X, Size.Y);
        foreach (var z in _zahlen)
        {
            var p = _bildpunkt(z.Ort) - new Vector2(0, 46 * _f * MathF.Sqrt(z.Alter / 0.9f));
            Schreiben(_schrift.Fett, p, z.Text, 40, z.Farbe with { A = Math.Clamp((0.9f - z.Alter) * 4, 0, 1) }, HorizontalAlignment.Center);
        }

        // oben: wo man ist (nur am Anfang), Gegner unter dem Zeiger, ein kurzer Satz
        if (_einblenden < 5) { Schreiben(_schrift.Titel, new Vector2(34, 56) * _f, _t("halle"), 32, Knochen with { A = Math.Clamp(5 - _einblenden, 0, 1) }); }
        if (_welt.Finden(Gegner) is { } g)
        {
            Schreiben(_schrift.Titel, new Vector2(b / 2, 52 * _f), _t("aschling"), 30, Knochen, HorizontalAlignment.Center);
            Balken(new Rect2((b / 2) - (250 * _f), 66 * _f, 500 * _f, 18 * _f), (float)g.Leben / _welt.Z.Aschling.Leben);
        }
        else if (_satzAlter < 4) { Schreiben(_schrift.Titel, new Vector2(b / 2, 60 * _f), _satz, 34, Knochen with { A = Math.Clamp(MathF.Min(_satzAlter * 3, 4 - _satzAlter), 0, 1) }, HorizontalAlignment.Center); }

        // unten: alles in den Einheiten der Skizze, Leiste 260 hoch
        Vector2 P(float x, float y) => new((b / 2) + ((x - 960) * _f), h - ((260 - y) * _f));
        Malen("leiste", P(420, 0));
        var leben = (float)_welt.Leben / _welt.Z.Held.Leben;
        var balken = _zeichen.Bild("leben", _f);
        DrawRect(new Rect2(P(493, 199), new Vector2(334 * _lebenSpur, 28) * _f), new Color(1, 0.86f, 0.70f, 0.55f));
        DrawTextureRectRegion(balken, new Rect2(P(493, 199), new Vector2(334 * leben, 28) * _f), new Rect2(0, 0, balken.GetWidth() * leben, balken.GetHeight()), leben < 0.3f ? Colors.White.Lerp(new Color(1.6f, 1.2f, 1.2f), 0.5f + (0.5f * MathF.Sin(Time.GetTicksMsec() * 0.008f))) : Colors.White);
        Malen("lampe", P(830, 0), _welt.Lebt ? null : new Color(0.35f, 0.35f, 0.40f));
        var voll = _welt.Z.Held.SeelenGrenze;
        for (var i = 0; i < voll; i++)
        {
            var a = MathF.PI * (0.92f + ((float)i / (voll - 1) * 1.16f));
            Malen(i < _welt.Seelenvorrat ? "tropfen_voll" : "tropfen_leer", P(960 + (MathF.Cos(a) * 112) - 10, 138 + (MathF.Sin(a) * 112) - 16), i >= _welt.Seelenvorrat && _blinkt > 0 ? new Color(1 + (_blinkt * 2), 1, 1) : null);
        }
        for (var i = 0; i < 4; i++)
        {
            var geht = _welt.Seelenvorrat >= _kosten[i];
            var o = P(1092 + (89 * i), 144);
            Malen("feld", o, new Color(1, 1, 1).Lerp(new Color(2.2f, 1.9f, 1.3f), _gedrueckt[i]));
            Malen(Felder[i], o + (new Vector2(12, 8) * _f), geht ? null : new Color(0.45f, 0.45f, 0.5f, 0.45f), 0.875f);
            if (i == 2 && _welt.Eisen > 0) { DrawRect(new Rect2(o + (new Vector2(2, 66) * _f), new Vector2(76 * _welt.Eisen / _welt.Z.Eisenhaut.Dauer, 4) * _f), new Color("dfe3ea")); }
            Taste(o + (new Vector2(80, 76) * _f), Tasten(i));
            for (var k = 0; k < _kosten[i]; k++) { DrawCircle(o + (new Vector2(40 + ((k - ((_kosten[i] - 1) / 2f)) * 16), 90) * _f), 5.5f * _f, geht ? Seele : new Color("3a5550"), antialiased: true); }
        }
    }

    /// <summary>Kleines Schild an der unteren rechten Ecke eines Feldes (Skizze 02, von Nico angenommen).</summary>
    private void Taste(Vector2 ecke, (string Maus, string Text, bool Knopf) t)
    {
        if (t.Maus.Length > 0)
        {
            var bild = _zeichen.Bild(t.Maus, _f * 0.5f);
            var r = new Rect2(ecke - bild.GetSize() + new Vector2(4, 6) * _f, bild.GetSize());
            DrawRect(r.Grow(3 * _f), new Color("f3ead8"));
            DrawRect(r.Grow(3 * _f), new Color("a9977a"), false, MathF.Max(1, 1.5f * _f));
            DrawTextureRect(bild, r, false);
            return;
        }
        if (t.Text.Length == 0) { return; }
        var g = Math.Max(8, (int)MathF.Round(19 * _f));
        var breit = MathF.Max(26 * _f, _schrift.Fett.GetStringSize(t.Text, fontSize: g).X + (12 * _f));
        var kasten = new Rect2(ecke - new Vector2(breit - (4 * _f), 22 * _f), new Vector2(breit, 28 * _f));
        DrawRect(kasten, t.Knopf ? new Color("232a33") : new Color("f3ead8"));
        DrawRect(new Rect2(kasten.Position + new Vector2(0, kasten.Size.Y - (3 * _f)), new Vector2(kasten.Size.X, 3 * _f)), t.Knopf ? new Color("4a5562") : new Color("a9977a"));
        DrawString(_schrift.Fett, new Vector2(kasten.Position.X + ((breit - _schrift.Fett.GetStringSize(t.Text, fontSize: g).X) / 2), kasten.Position.Y + (20 * _f)), t.Text, fontSize: g, modulate: t.Knopf ? Knochen : new Color("1c1712"));
    }

    private void Balken(Rect2 r, float anteil)
    {
        DrawRect(r, new Color("0a0d12"));
        DrawRect(new Rect2(r.Position, new Vector2(r.Size.X * anteil, r.Size.Y)), new Color("d8452c"));
        DrawRect(r, new Color("8a6630"), false, MathF.Max(1, 2 * _f));
    }
}
