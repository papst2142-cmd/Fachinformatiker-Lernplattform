using Godot;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel.Arkade.Strategie;

/// <summary>Was unter dem Zeiger liegt.</summary>
public readonly record struct Treffer(Vector3 Boden, Person? Person, Gebaeude? Gebaeude, Wesen? Wesen, Quelle? Quelle, Fund? Fund, bool Obelisk);

/// <summary>
/// Kamera und Eingabe (Nico: Maus ist die Hauptsteuerung am PC, Tasten zusaetzlich, Controller gleichwertig, Tablet mit dem Finger).
/// Linke Maustaste waehlt (Rahmen ziehen fuer mehrere), rechte gibt den Befehl. Controller: linker Stick fuehrt einen Zeiger, A waehlt,
/// X gibt den Befehl, rechter Stick schiebt die Karte. Finger: tippen waehlt bzw. gibt den Befehl, ziehen schiebt, zwei Finger zoomen,
/// lange halten und ziehen = Rahmen. Alles ueber die Aktionen der Arkade-Grundlage.
/// </summary>
public sealed partial class AeSteuerung : Node
{
    private AeSim _sim = null!;
    private AeBild _bild = null!;
    public Vector3 Fokus = AeKarte.Landestelle + new Vector3(0, 0, -8);
    public float Abstand = 34, Neigung = 54, Dreh;
    public float ZielAbstand = 34;
    public Vector2 Zeiger;
    public bool ControllerZeiger;
    public Func<Vector2, bool>? AufOberflaeche;
    public event Action<Treffer, bool>? Klick;
    public event Action<Treffer>? Befehl;
    public event Action<Rect2>? RahmenFertig;
    public event Action? Abbruch;
    private Vector2? _rahmenStart;
    private bool _mitte;
    private readonly Dictionary<int, Vector2> _finger = [];
    private float _fingerAbstand;
    private double _fingerZeit;
    private Vector2 _fingerStart;
    private bool _fingerGezogen, _fingerRahmen;

    public void Einrichten(AeSim sim, AeBild bild)
    {
        (_sim, _bild) = (sim, bild);
        Zeiger = GetViewport().GetVisibleRect().Size / 2;
        Kamera();
    }

    public void Kamera()
    {
        var r = Mathf.DegToRad(Neigung);
        var richt = new Basis(Vector3.Up, Mathf.DegToRad(Dreh)) * new Vector3(0, Mathf.Sin(r), Mathf.Cos(r));
        var ziel = new Vector3(Fokus.X, _sim.Karte.Boden(Fokus.X, Fokus.Z), Fokus.Z);
        _bild.Kamera.LookAtFromPosition(ziel + (richt * Abstand), ziel, Vector3.Up);
        _bild.Fokus = ziel;
    }

    public void Schauen(Vector3 ziel, float abstand)
    {
        Fokus = ziel;
        Abstand = ZielAbstand = abstand;
        Kamera();
    }

    public override void _Process(double delta)
    {
        var d = (float)delta;
        // Karte schieben: Tasten (WASD, Pfeile), rechter Stick, Bildrand mit der Maus
        var schub = new Vector2(
            Input.GetActionStrength(ArkadeBelegung.Rechts) - Input.GetActionStrength(ArkadeBelegung.Links) + Input.GetActionStrength(ArkadeBelegung.ZielRechts) - Input.GetActionStrength(ArkadeBelegung.ZielLinks),
            Input.GetActionStrength(ArkadeBelegung.Runter) - Input.GetActionStrength(ArkadeBelegung.Hoch) + Input.GetActionStrength(ArkadeBelegung.ZielRunter) - Input.GetActionStrength(ArkadeBelegung.ZielHoch));
        var groesse = GetViewport().GetVisibleRect().Size;
        var maus = GetViewport().GetMousePosition();
        if (!ControllerZeiger && DisplayServer.WindowIsFocused() && _finger.Count == 0 && maus.X >= 0 && maus.Y >= 0 && maus.X < groesse.X && maus.Y < groesse.Y && Rand)
        {
            if (maus.X < 4) { schub.X -= 1; }
            if (maus.X > groesse.X - 5) { schub.X += 1; }
            if (maus.Y < 4) { schub.Y -= 1; }
            if (maus.Y > groesse.Y - 5) { schub.Y += 1; }
        }
        if (schub.LengthSquared() > 0.01f)
        {
            Schieben(schub.LimitLength(1.4f) * Abstand * 0.9f * d);
        }
        // Zoom: Abzuege am Controller
        var zoom = Input.GetActionStrength(ArkadeBelegung.Ausweichen) - Input.GetActionStrength(ArkadeBelegung.Schiessen);
        if (Mathf.Abs(zoom) > 0.05f)
        {
            ZielAbstand = Mathf.Clamp(ZielAbstand * (1 + (zoom * d * 1.2f)), 14, 110);
        }
        // Zeiger des Controllers (linker Stick)
        var stick = new Vector2(
            Input.GetActionStrength(ArkadeBelegung.StickRechts) - Input.GetActionStrength(ArkadeBelegung.StickLinks),
            Input.GetActionStrength(ArkadeBelegung.StickRunter) - Input.GetActionStrength(ArkadeBelegung.StickHoch));
        if (stick.LengthSquared() > 0.02f)
        {
            ControllerZeiger = true;
            Zeiger = (Zeiger + (stick * 900 * d)).Clamp(Vector2.Zero, groesse);
        }
        Abstand = Mathf.Lerp(Abstand, ZielAbstand, Mathf.Min(1, d * 10));
        Kamera();
        if (_rahmenStart is { } a)
        {
            _bild.Rahmen(RahmenKanten(new Rect2(a, Vector2.Zero).Expand(ZeigerJetzt)));
        }
    }

    /// <summary>Bildrand schiebt die Karte (aus beim Testen ohne Fenster).</summary>
    public bool Rand { get; set; } = true;

    private Vector2 ZeigerJetzt => ControllerZeiger ? Zeiger : GetViewport().GetMousePosition();

    public void Schieben(Vector2 s)
    {
        var b = new Basis(Vector3.Up, Mathf.DegToRad(Dreh));
        var neu = Fokus + (b * new Vector3(s.X, 0, s.Y));
        Fokus = new Vector3(Mathf.Clamp(neu.X, AeKarte.X0 + 8, AeKarte.X1 - 8), 0, Mathf.Clamp(neu.Z, AeKarte.Z0 + 10, AeKarte.Z1 - 6));
    }

    public override void _UnhandledInput(InputEvent e)
    {
        switch (e)
        {
            case InputEventMouseButton mb:
                ControllerZeiger = false;
                Maustaste(mb);
                break;
            case InputEventMouseMotion mm:
                ControllerZeiger = false;
                if (_mitte)
                {
                    Dreh -= mm.Relative.X * 0.3f;
                    Neigung = Mathf.Clamp(Neigung + (mm.Relative.Y * 0.2f), 35, 80);
                }
                break;
            case InputEventScreenTouch st:
                Finger(st);
                break;
            case InputEventScreenDrag sd:
                Ziehen(sd);
                break;
            default:
                if (e.IsActionPressed(ArkadeBelegung.Handeln) && e is InputEventJoypadButton)
                {
                    // Controller A: wie linke Maustaste am Zeiger (auch auf Knoepfen der Oberflaeche)
                    ControllerKlick(MouseButton.Left);
                }
                else if (e.IsActionPressed(ArkadeBelegung.Laterne) && e is InputEventJoypadButton)
                {
                    Befehl?.Invoke(Unter(Zeiger));
                }
                else if (e.IsActionPressed(ArkadeBelegung.Zurueck) && e is InputEventJoypadButton)
                {
                    Abbruch?.Invoke();
                }
                break;
        }
    }

    private void ControllerKlick(MouseButton taste)
    {
        if (AufOberflaeche?.Invoke(Zeiger) == true)
        {
            Input.WarpMouse(Zeiger);
            Input.ParseInputEvent(new InputEventMouseButton { ButtonIndex = taste, Pressed = true, Position = Zeiger, GlobalPosition = Zeiger });
            Input.ParseInputEvent(new InputEventMouseButton { ButtonIndex = taste, Pressed = false, Position = Zeiger, GlobalPosition = Zeiger });
            return;
        }
        Klick?.Invoke(Unter(Zeiger), false);
    }

    private void Maustaste(InputEventMouseButton mb)
    {
        switch (mb.ButtonIndex)
        {
            case MouseButton.WheelUp when mb.Pressed:
                ZielAbstand = Mathf.Clamp(ZielAbstand * 0.88f, 14, 110);
                break;
            case MouseButton.WheelDown when mb.Pressed:
                ZielAbstand = Mathf.Clamp(ZielAbstand * 1.13f, 14, 110);
                break;
            case MouseButton.Middle:
                _mitte = mb.Pressed;
                break;
            case MouseButton.Left:
                if (mb.Pressed)
                {
                    _rahmenStart = mb.Position;
                }
                else if (_rahmenStart is { } a)
                {
                    _rahmenStart = null;
                    _bild.Rahmen(null);
                    var r = new Rect2(a, Vector2.Zero).Expand(mb.Position);
                    if (r.Size.Length() > 12)
                    {
                        RahmenFertig?.Invoke(r);
                    }
                    else
                    {
                        Klick?.Invoke(Unter(mb.Position), mb.ShiftPressed);
                    }
                }
                break;
            case MouseButton.Right when mb.Pressed:
                Befehl?.Invoke(Unter(mb.Position));
                break;
        }
    }

    private void Finger(InputEventScreenTouch st)
    {
        if (st.Pressed)
        {
            _finger[st.Index] = st.Position;
            if (_finger.Count == 1)
            {
                (_fingerStart, _fingerZeit, _fingerGezogen, _fingerRahmen) = (st.Position, Time.GetTicksMsec() / 1000.0, false, false);
            }
            if (_finger.Count == 2)
            {
                var p = _finger.Values.ToArray();
                _fingerAbstand = p[0].DistanceTo(p[1]);
            }
            return;
        }
        var war = _finger.Count;
        _finger.Remove(st.Index);
        if (war != 1)
        {
            return;
        }
        if (_fingerRahmen && _rahmenStart is { } a)
        {
            _rahmenStart = null;
            _bild.Rahmen(null);
            RahmenFertig?.Invoke(new Rect2(a, Vector2.Zero).Expand(st.Position));
            return;
        }
        if (!_fingerGezogen)
        {
            // Tippen: auf eigene Leute = waehlen, sonst Befehl an die Auswahl (oder waehlen, wenn nichts gewaehlt ist)
            var t = Unter(st.Position);
            if (t.Person is not null || _bild.Auswahl.Count == 0 || TippenWaehlt)
            {
                Klick?.Invoke(t, false);
            }
            else
            {
                Befehl?.Invoke(t);
            }
        }
    }

    /// <summary>Im Baumodus waehlt Tippen immer (setzt den Bauplan).</summary>
    public bool TippenWaehlt { get; set; }

    private void Ziehen(InputEventScreenDrag sd)
    {
        _finger[sd.Index] = sd.Position;
        if (_finger.Count == 2)
        {
            var p = _finger.Values.ToArray();
            var ab = p[0].DistanceTo(p[1]);
            if (_fingerAbstand > 1)
            {
                ZielAbstand = Mathf.Clamp(ZielAbstand * _fingerAbstand / ab, 14, 110);
            }
            _fingerAbstand = ab;
            Schieben(-sd.Relative * Abstand / 900 * 0.5f);
            _fingerGezogen = true;
            return;
        }
        if (!_fingerGezogen && sd.Position.DistanceTo(_fingerStart) > 14)
        {
            _fingerGezogen = true;
            // lange gehalten, dann gezogen: Rahmen
            if ((Time.GetTicksMsec() / 1000.0) - _fingerZeit > 0.4)
            {
                _fingerRahmen = true;
                _rahmenStart = _fingerStart;
            }
        }
        if (_fingerGezogen && !_fingerRahmen)
        {
            Schieben(-sd.Relative * Abstand / 900);
        }
    }

    // ---------------- Zeiger in die Welt
    public Vector3? Boden(Vector2 bild)
    {
        var k = _bild.Kamera;
        var a = k.ProjectRayOrigin(bild);
        var r = k.ProjectRayNormal(bild);
        var t = 0f;
        for (var i = 0; i < 400; i++)
        {
            var p = a + (r * t);
            if (p.Y <= _sim.Hoehe(p))
            {
                // genauer zwischen letztem und diesem Punkt
                var lo = Mathf.Max(0, t - 0.5f);
                for (var j = 0; j < 10; j++)
                {
                    var m = (lo + t) / 2;
                    var q = a + (r * m);
                    if (q.Y <= _sim.Hoehe(q)) { t = m; } else { lo = m; }
                }
                var e = a + (r * t);
                return new Vector3(e.X, _sim.Hoehe(e), e.Z);
            }
            t += 0.5f;
        }
        return null;
    }

    public Treffer Unter(Vector2 bild)
    {
        var boden = Boden(bild) ?? Fokus;
        var k = _bild.Kamera;
        float Abst(Vector3 p, float hoehe = 0.9f)
        {
            var w = p + new Vector3(0, hoehe, 0);
            return k.IsPositionBehind(w) ? 1e9f : k.UnprojectPosition(w).DistanceTo(bild);
        }
        var nah = 28f * 34 / Mathf.Max(14, Abstand);
        Person? person = null;
        var bp = Mathf.Max(18, nah);
        foreach (var p in _sim.S.Leute.Where(p => !p.Umgefallen))
        {
            var d = Abst(p.Pos);
            if (d < bp) { (person, bp) = (p, d); }
        }
        Wesen? wesen = null;
        var bw = Mathf.Max(22, nah * 1.2f);
        foreach (var w in _sim.S.Wesen.Where(w => _sim.Erkundet(w.Pos)))
        {
            var d = Abst(w.Pos, w.Art == WesenArt.Golem ? 2 : 0.8f);
            if (d < bw) { (wesen, bw) = (w, d); }
        }
        Gebaeude? geb = null;
        var bg = float.MaxValue;
        foreach (var g in _sim.S.Gebaeude)
        {
            var r = g.Art == GebArt.Bruecke ? 4 : _sim.W.Gebaeude[g.Art].Radius;
            var d = AeSim.Flach(g.Pos, boden);
            if (d < r + 0.6f && d < bg) { (geb, bg) = (g, d); }
        }
        Quelle? quelle = null;
        var bq = 2.2f;
        foreach (var q in _sim.S.Quellen.Where(q => q.Menge > 0))
        {
            var d = AeSim.Flach(q.Pos, boden) - (q.Art == QuelleArt.Ader ? 1 : 0);
            if (d < bq) { (quelle, bq) = (q, d); }
        }
        var fund = _sim.S.Funde.FirstOrDefault(f => AeSim.Flach(f.Pos, boden) < 2.5f);
        var obelisk = AeSim.Flach(boden, AeKarte.Obelisk) < 6;
        // Leute und Wesen gehen vor (sie stehen oft vor Gebaeuden)
        if (person is not null && (wesen is null || bp <= bw))
        {
            return new(boden, person, null, null, null, null, false);
        }
        if (wesen is not null)
        {
            return new(boden, null, null, wesen, null, null, false);
        }
        return new(boden, null, geb, null, quelle, fund, obelisk);
    }

    public List<Person> ImRahmen(Rect2 r) => [.. _sim.S.Leute.Where(p => !p.Umgefallen && !_bild.Kamera.IsPositionBehind(p.Pos) && r.Grow(6).HasPoint(_bild.Kamera.UnprojectPosition(p.Pos + new Vector3(0, 0.9f, 0))))];

    private List<(Vector3, Vector3)>? RahmenKanten(Rect2 r)
    {
        var ecken = new[] { r.Position, new Vector2(r.End.X, r.Position.Y), r.End, new Vector2(r.Position.X, r.End.Y) }.Select(Boden).ToArray();
        if (ecken.Any(e => e is null))
        {
            return null;
        }
        var l = new List<(Vector3, Vector3)>();
        for (var i = 0; i < 4; i++)
        {
            l.Add((ecken[i]!.Value + new Vector3(0, 0.15f, 0), ecken[(i + 1) % 4]!.Value + new Vector3(0, 0.15f, 0)));
        }
        return l;
    }
}
