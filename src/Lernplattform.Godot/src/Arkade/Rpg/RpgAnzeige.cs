using System;
using System.Collections.Generic;
using System.Globalization;
using Godot;
using Lernplattform.GodotTeil;
using Lernplattform.GodotTeil.Arkade.Rpg;

namespace Lernplattform.GodotSpiel.Arkade.Rpg;

/// <summary>
/// Alles ueber dem Spielfeld: Leben, Seelen, Welle, Punkte, kleine Lebensbalken, Meldungen, Zielkreuz, auf Touch Stick und runde Knoepfe.
/// Bleibt auch in der Pixel-Optik scharf. Masse gelten fuer 720 Zeilen und wachsen mit der Hoehe.
/// </summary>
public sealed partial class RpgAnzeige : Control
{
    private static readonly Color Schrift = new(1f, 0.95f, 0.84f), Gold = new(0.93f, 0.75f, 0.40f), Tuerkis = new(0.50f, 0.92f, 0.82f), Rot = new(0.80f, 0.20f, 0.17f), Dunkel = new(0.09f, 0.07f, 0.12f, 0.82f);

    private readonly List<(Vector2 Ort, float Anteil, Color Farbe, float Breite)> _balken = [];
    private Func<string, string> _t = null!;
    private RpgSteuerung _steuerung = null!;
    private RpgWelt _welt = null!;
    private Font _normal = null!, _fett = null!;
    private VirtualJoystick? _stick;
    private RpgKnopf? _angriff, _ausweichen, _krieger, _laterne;
    private RpgKnopf _pause = null!;
    private string _meldung = "", _banner = "";
    private float _meldungZeit, _bannerZeit, _rotZeit, _lebenGezeigt = 1f, _seeleZeit;

    public event Action? PauseGewuenscht;

    /// <summary>Lage des Zielkreuzes in Bildpunkten oder null.</summary>
    public Vector2? Zielkreuz { get; set; }

    /// <summary>Hoehe des Streifens am oberen Rand (bei 720 Zeilen), in dem Leben, Seelen, Tasten und Punkte stehen.</summary>
    public const float Streifen = 66;

    private float S => Size.Y / 720f;

    public void Beginnen(Func<string, string> texte, RpgSteuerung steuerung, RpgWelt welt, Font normal, Font fett)
    {
        (_t, _steuerung, _welt, _normal, _fett) = (texte, steuerung, welt, normal, fett);
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Ignore;
        _pause = new RpgKnopf(ArkadeBelegung.Pause, fett);
        _pause.Ausgeloest += _ => PauseGewuenscht?.Invoke();
        AddChild(_pause);
        steuerung.GeraetGewechselt += TouchBauen;
        TouchBauen();
        Resized += Anordnen;
        Anordnen();
    }

    /// <summary>Neue Runde: dieselbe Anzeige, neue Welt.</summary>
    public void Runde(RpgWelt welt)
    {
        _welt = welt;
        (_meldungZeit, _bannerZeit, _rotZeit, _lebenGezeigt) = (0, 0, 0, 1f);
    }

    private void TouchBauen()
    {
        var touch = _steuerung.Geraet == RpgGeraet.Touch;
        if (touch && _stick is null)
        {
            _stick = new VirtualJoystick
            {
                JoystickMode = VirtualJoystick.JoystickModeEnum.Following,
                VisibilityMode = VirtualJoystick.VisibilityModeEnum.Always,
                ActionLeft = ArkadeBelegung.StickLinks, ActionRight = ArkadeBelegung.StickRechts, ActionUp = ArkadeBelegung.StickHoch, ActionDown = ArkadeBelegung.StickRunter,
                DeadzoneRatio = 0.08f,
            };
            AddChild(_stick);
            MoveChild(_stick, 0);
            RpgKnopf K(string aktion, string text, Color farbe, bool zieht = false)
            {
                var k = new RpgKnopf(aktion, _normal) { Text = text, Farbe = farbe, Zieht = zieht };
                k.Ausgeloest += _steuerung.Gedrueckt;
                k.Gezogen += r => _steuerung.Gezogen = r;
                AddChild(k);
                return k;
            }
            _angriff = K(ArkadeBelegung.Schiessen, _t("angriff"), Gold, true);
            _ausweichen = K(ArkadeBelegung.Ausweichen, _t("ausweichen"), new Color(0.80f, 0.70f, 0.47f));
            _krieger = K(ArkadeBelegung.Kraft1, _t("krieger"), Tuerkis);
            _laterne = K(ArkadeBelegung.Laterne, _t("laterne"), new Color(1f, 0.72f, 0.32f));
            _krieger.Zusatz = F("kosten", _welt.Z.Krieger.Seelen);
            _laterne.Zusatz = F("kosten", _welt.Z.Laterne.Seelen);
            Anordnen();
        }
        foreach (var c in new Control?[] { _stick, _angriff, _ausweichen, _krieger, _laterne }) { if (c is not null) { c.Visible = touch; } }
        QueueRedraw();
    }

    private string F(string name, params object[] werte) => string.Format(CultureInfo.InvariantCulture, _t(name), werte);

    private void Anordnen()
    {
        var s = S;
        void Lage(Control? c, float rechts, float unten, float d)
        {
            if (c is null) { return; }
            c.Size = new Vector2(d, d) * s;
            c.Position = new Vector2(Size.X - ((rechts + (d / 2)) * s), Size.Y - ((unten + (d / 2)) * s));
            c.QueueRedraw();
        }
        Lage(_angriff, 98, 112, 128);
        Lage(_ausweichen, 214, 74, 92);
        Lage(_krieger, 206, 186, 92);
        Lage(_laterne, 322, 74, 92);
        _pause.Size = Vector2.One * 50 * s;
        _pause.Position = new Vector2(Size.X - (66 * s), 8 * s);
        if (_stick is not null)
        {
            _stick.JoystickSize = 168 * s;
            _stick.TipSize = 74 * s;
            // Der Finger darf irgendwo links unten aufsetzen; der Stick folgt ihm
            _stick.Position = new Vector2(0, Size.Y * 0.40f);
            _stick.Size = new Vector2(Size.X * 0.42f, Size.Y * 0.60f);
            _stick.InitialOffsetRatio = new Vector2(140 * s / _stick.Size.X, 1f - (130 * s / _stick.Size.Y));
        }
        QueueRedraw();
    }

    public void Ereignis(in Ereignis e)
    {
        switch (e.Art)
        {
            case EreignisArt.ZuWenigSeelen: Melden(F("zu_wenig", (int)e.Wert)); break;
            case EreignisArt.KeinPlatz: Melden(_t("kein_platz")); break;
            case EreignisArt.GrenzeErreicht: Melden(F("grenze", _welt.Z.Krieger.Hoechstens)); break;
            case EreignisArt.SeeleGefressen: Melden(_t("gefressen")); break;
            case EreignisArt.HeldGetroffen: _rotZeit = 0.45f; break;
            case EreignisArt.SeeleGenommen: _seeleZeit = 0.35f; break;
            case EreignisArt.Welle:
                _banner = e.Nr == _welt.Raum.Wellen.Count ? _t("letzte_welle") : F("welle", e.Nr);
                _bannerZeit = 2f;
                break;
        }
    }

    private void Melden(string text) => (_meldung, _meldungZeit) = (text, 1.8f);

    public void Zeigen(float zeit, IEnumerable<(Wesen Wer, Vector2 Bildpunkt)> koepfe, float massstab, Vector2 ort)
    {
        _balken.Clear();
        foreach (var (w, p) in koepfe)
        {
            if (w == _welt.Held || w.Leben >= w.LebenVoll) { continue; }
            _balken.Add(((p * massstab) + ort, w.Leben / w.LebenVoll, w.IstGegner ? new Color(0.95f, 0.35f, 0.22f) : Tuerkis, w.Art == WesenArt.Seelenfresser ? 64 : 44));
        }
        (_meldungZeit, _bannerZeit, _rotZeit, _seeleZeit) = (_meldungZeit - zeit, _bannerZeit - zeit, _rotZeit - zeit, _seeleZeit - zeit);
        _lebenGezeigt = Mathf.MoveToward(_lebenGezeigt, _welt.Held.Leben / _welt.Held.LebenVoll, zeit * 0.6f);
        if (_krieger is not null && _laterne is not null)
        {
            Matt(_krieger, _welt.Vorrat < _welt.Z.Krieger.Seelen || _welt.Krieger >= _welt.Z.Krieger.Hoechstens);
            Matt(_laterne, _welt.Vorrat < _welt.Z.Laterne.Seelen || _welt.Held.Leben >= _welt.Held.LebenVoll);
        }
        QueueRedraw();
    }

    /// <summary>Mitte eines sichtbaren Bildschirmknopfs (fuer die Eingabeprobe).</summary>
    public Vector2? KnopfMitte(string aktion)
    {
        foreach (var k in GetChildren()) { if (k is RpgKnopf r && r.Aktion == aktion && r.IsVisibleInTree()) { return r.GetGlobalRect().GetCenter(); } }
        return null;
    }

    private static void Matt(RpgKnopf k, bool matt)
    {
        if (k.Matt != matt) { k.Matt = matt; k.QueueRedraw(); }
    }

    private void Text(Vector2 p, string t, int g, Color f, HorizontalAlignment lage = HorizontalAlignment.Left, bool fett = false)
    {
        var (sch, gr) = (fett ? _fett : _normal, (int)MathF.Round(g * S));
        var breite = sch.GetStringSize(t, HorizontalAlignment.Left, -1, gr).X;
        var x = lage switch { HorizontalAlignment.Right => p.X - breite, HorizontalAlignment.Center => p.X - (breite / 2), _ => p.X };
        DrawStringOutline(sch, new Vector2(x, p.Y), t, HorizontalAlignment.Left, -1, gr, (int)MathF.Max(3, 5 * S), new Color(0.03f, 0.02f, 0.05f, 0.85f * f.A));
        DrawString(sch, new Vector2(x, p.Y), t, HorizontalAlignment.Left, -1, gr, f);
    }

    private void Kasten(Rect2 r, Color f, float rund, Color? rand = null)
    {
        var wie = (f, (int)(rund * S), rand, Math.Max(1, (int)(2 * S)));
        if (!_kaesten.TryGetValue(wie, out var b))
        {
            _kaesten[wie] = b = new StyleBoxFlat { BgColor = f };
            b.SetCornerRadiusAll(wie.Item2);
            if (rand is { } c) { b.BorderColor = c; b.SetBorderWidthAll(wie.Item4); }
        }
        DrawStyleBox(b, r);
    }

    /// <summary>
    /// Jeder Kasten nur einmal: Je Bild neue sammelten sich zu Zehntausenden, bis .NET aufraeumte. Geschah das erst beim Beenden, stuerzte
    /// das Programm dabei oft ab (Linux, 6 von 16 Laeufen mit rund 29 700 Objekten).
    /// </summary>
    private readonly Dictionary<(Color, int, Color?, int), StyleBoxFlat> _kaesten = [];

    public override void _Draw()
    {
        if (_welt is null) { return; }
        var s = S;
        var h = _welt.Held;
        if (_rotZeit > 0)
        {
            // roter Rand beim Treffer
            var a = _rotZeit / 0.45f * 0.5f;
            var (d, klar, voll) = (90 * s, Rot with { A = 0 }, Rot with { A = a });
            Verlauf(new Vector2(0, 0), new Vector2(Size.X, 0), new Vector2(Size.X, d), new Vector2(0, d), voll, klar);
            Verlauf(new Vector2(0, Size.Y), new Vector2(Size.X, Size.Y), new Vector2(Size.X, Size.Y - d), new Vector2(0, Size.Y - d), voll, klar);
            Verlauf(new Vector2(0, 0), new Vector2(0, Size.Y), new Vector2(d, Size.Y), new Vector2(d, 0), voll, klar);
            Verlauf(new Vector2(Size.X, 0), new Vector2(Size.X, Size.Y), new Vector2(Size.X - d, Size.Y), new Vector2(Size.X - d, 0), voll, klar);
        }
        foreach (var (p, anteil, f, breite) in _balken)
        {
            if (p.Y < (Streifen + 5) * s) { continue; }
            var b = breite * s;
            var r = new Rect2(p.X - (b / 2), p.Y - (3 * s), b, 6 * s);
            DrawRect(r.Grow(1.5f * s), new Color(0.03f, 0.02f, 0.05f, 0.85f));
            DrawRect(new Rect2(r.Position, new Vector2(b * anteil, r.Size.Y)), f);
        }

        DrawRect(new Rect2(0, 0, Size.X, Streifen * s), new Color(0.055f, 0.045f, 0.085f));
        DrawRect(new Rect2(0, (Streifen - 2) * s, Size.X, 2 * s), new Color(0.52f, 0.42f, 0.30f));

        var leiste = new Rect2(20 * s, 8 * s, 262 * s, 24 * s);
        Kasten(leiste, Dunkel, 5, new Color(0.52f, 0.42f, 0.30f));
        var innen = leiste.Grow(-3 * s);
        if (_lebenGezeigt > 0.01f) { Kasten(new Rect2(innen.Position, new Vector2(innen.Size.X * _lebenGezeigt, innen.Size.Y)), new Color(1f, 0.75f, 0.5f), 3); }
        if (h.Leben > 0) { Kasten(new Rect2(innen.Position, new Vector2(MathF.Max(4 * s, innen.Size.X * h.Leben / h.LebenVoll), innen.Size.Y)), Rot, 3); }
        Text(new Vector2(151, 26) * s, F("leben", (int)MathF.Ceiling(h.Leben), (int)h.LebenVoll), 16, Schrift, HorizontalAlignment.Center);

        for (var i = 0; i < _welt.Z.Held.SeelenGrenze; i++)
        {
            var m = new Vector2((29 + (i * 21)) * s, 48 * s);
            var voll = i < _welt.Vorrat;
            var neu = voll && i == _welt.Vorrat - 1 && _seeleZeit > 0 ? 1f + (_seeleZeit * 1.6f) : 1f;
            DrawCircle(m, 7.5f * s * neu, voll ? Tuerkis : Dunkel, antialiased: true);
            DrawArc(m, 7.5f * s * neu, 0, MathF.Tau, 24, new Color(0.35f, 0.66f, 0.60f), 1.8f * s, true);
        }
        Text(new Vector2(238, 54) * s, F("seelen", _welt.Vorrat, _welt.Z.Held.SeelenGrenze), 16, Schrift);

        var rechts = Size.X - (80 * s);
        var ort = _welt.WelleNr == 0 ? _welt.Raum.Name : F("ort", _welt.Raum.Name, _welt.WelleNr, _welt.Raum.Wellen.Count);
        Text(new Vector2(rechts, 27 * s), ort, 17, Schrift, HorizontalAlignment.Right);
        Text(new Vector2(rechts, 52 * s), F("punkte", _welt.Punkte.ToString("#,0", Zahl)), 17, Gold, HorizontalAlignment.Right);

        if (_steuerung.Geraet != RpgGeraet.Touch)
        {
            // Tasten zwischen Leben und Punkten; matt, solange die Seelen nicht reichen
            var x = 366 * s;
            _hinweisEnde = rechts - (22 * s) - MathF.Max(_normal.GetStringSize(ort, HorizontalAlignment.Left, -1, (int)MathF.Round(17 * s)).X, 200 * s);
            Hinweis(ref x, ArkadeBelegung.Kraft1, _t("krieger"), _welt.Z.Krieger.Seelen, _welt.Vorrat >= _welt.Z.Krieger.Seelen && _welt.Krieger < _welt.Z.Krieger.Hoechstens);
            Hinweis(ref x, ArkadeBelegung.Laterne, _t("laterne"), _welt.Z.Laterne.Seelen, _welt.Vorrat >= _welt.Z.Laterne.Seelen && h.Leben < h.LebenVoll);
            Hinweis(ref x, ArkadeBelegung.Ausweichen, _t("ausweichen_lang"), 0, true);
        }
        if (_bannerZeit > 0) { Text(new Vector2(Size.X / 2, Size.Y * 0.27f), _banner, 44, Gold with { A = MathF.Min(1, _bannerZeit * 2f) }, HorizontalAlignment.Center, true); }
        if (_meldungZeit > 0) { Text(new Vector2(Size.X / 2, Size.Y * 0.80f), _meldung, 22, Schrift with { A = MathF.Min(1, _meldungZeit * 2f) }, HorizontalAlignment.Center); }
        if (Zielkreuz is { } z)
        {
            DrawArc(z, 13 * s, 0, MathF.Tau, 32, new Color(0, 0, 0, 0.6f), 4 * s, true);
            DrawArc(z, 13 * s, 0, MathF.Tau, 32, Gold, 2 * s, true);
            DrawCircle(z, 2.4f * s, Schrift, antialiased: true);
        }
    }

    /// <summary>Tausender mit schmalem Abstand wie im Konzept („2 480“).</summary>
    private static readonly NumberFormatInfo Zahl = new() { NumberGroupSeparator = "\u00a0" };

    private float _hinweisEnde;

    private void Hinweis(ref float x, string aktion, string text, int seelen, bool geht)
    {
        var s = S;
        var a = geht ? 1f : 0.45f;
        var taste = _steuerung.Taste(aktion);
        var y = 18 * s;
        var g = (int)MathF.Round(17 * s);
        var b = MathF.Max(28 * s, _fett.GetStringSize(taste, HorizontalAlignment.Left, -1, g).X + (16 * s));
        Kasten(new Rect2(x, y, b, 28 * s), Dunkel, 6, new Color(0.80f, 0.70f, 0.47f, a));
        DrawString(_fett, new Vector2(x, y + (20 * s)), taste, HorizontalAlignment.Center, b, g, Schrift with { A = a });
        x += b + (8 * s);
        // schmales Fenster: nur die Tasten, die Woerter stehen auch in der Pause
        if (_hinweisEnde < 900 * s)
        {
            for (var i = 0; i < seelen; i++) { DrawCircle(new Vector2(x + (6 * s), y + (14 * s)), 5 * s, Tuerkis with { A = a }, antialiased: true); x += 14 * s; }
            x += 14 * s;
            return;
        }
        Text(new Vector2(x, y + (20 * s)), text, 17, Schrift with { A = a });
        x += _normal.GetStringSize(text, HorizontalAlignment.Left, -1, g).X + (8 * s);
        for (var i = 0; i < seelen; i++) { DrawCircle(new Vector2(x + (6 * s), y + (14 * s)), 5 * s, Tuerkis with { A = a }, antialiased: true); x += 14 * s; }
        x += 22 * s;
    }

    private void Verlauf(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color aussen, Color innen) => DrawPolygon([a, b, c, d], [aussen, aussen, innen, innen]);
}
