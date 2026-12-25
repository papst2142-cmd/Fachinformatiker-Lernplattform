namespace Lernplattform.GodotSpiel.Arkade.SideScroller;

/// <summary>Dampfventil am Kabel: seine Dampfsaeule sperrt im Takt den Weg.</summary>
public sealed class Ventil(float meter, float hoch)
{
    public float Meter { get; } = meter;
    /// <summary>So hoch reicht der Dampf ueber das Kabel.</summary>
    public float Hoch { get; } = hoch;
    /// <summary>Lauf durch zu - Warnung - offen.</summary>
    public float Takt { get; internal set; }
    public bool An { get; internal set; }
    public bool Warnt { get; internal set; }
}

public enum BohrerZustand
{
    Wartet,
    Warnt,
    Saust,
    Weg,
}

/// <summary>Bohrer: blinkt am rechten Bildrand und saust dann in gerader Linie quer durchs Bild.</summary>
public sealed class Bohrer(float meter, float y)
{
    /// <summary>Er kommt, sobald dieser Meter ins Bild rueckt.</summary>
    public float Meter { get; } = meter;
    public float X { get; internal set; }
    public float Y { get; } = y;
    public float Uhr { get; internal set; }
    public BohrerZustand Zustand { get; internal set; }
}

/// <summary>Stroemung auf einem Stueck des Wegs: drueckt das Boot in eine Richtung. Angedockt haelt der Greifarm es fest.</summary>
public sealed record Stroemung(float Von, float Laenge, float KraftX, float KraftY, bool Lenkt = false)
{
    public float Bis => Von + Laenge;
}

/// <summary>Maschinen des Rohrfelds, Stroemung des Grabens und das Licht der Tiefsee.</summary>
public sealed partial class Regeln
{
    private readonly List<Ventil> _ventile = [];
    private readonly List<Bohrer> _bohrer = [];
    private readonly List<Stroemung> _stroemungen = [];
    private Stroemung? _inStroemung;

    public IReadOnlyList<Ventil> Ventile => _ventile;
    public IReadOnlyList<Bohrer> AlleBohrer => _bohrer;
    public IReadOnlyList<Stroemung> Stroemungen => _stroemungen;
    /// <summary>So stark drueckt die Stroemung das Boot gerade.</summary>
    public float StromX { get; private set; }
    public float StromY { get; private set; }

    // ---------- Dampf ----------

    private void VentileBewegen()
    {
        foreach (var v in _ventile)
        {
            var vorher = v.An;
            v.Takt = (v.Takt + Takt) % (_w.DampfAus + _w.DampfAn);
            v.An = v.Takt >= _w.DampfAus;
            v.Warnt = !v.An && v.Takt >= _w.DampfAus - _w.DampfWarnung;
            if (v.Meter < Links - 3f || v.Meter > Rechts + 1f)
            {
                continue;
            }
            if (v.An && !vorher)
            {
                Melden(Ereignis.Dampf, v.Meter, _a.KabelHoehe(v.Meter) + 1.6f);
            }
            if (v.An && ImDampf(v, BootX, BootY, _w.BootRadius * 0.7f))
            {
                BootTreffen(BootX, BootY);
            }
        }
    }

    public bool ImDampf(Ventil v, float x, float y, float rand) =>
        MathF.Abs(x - v.Meter) < _w.DampfBreite + rand && y < _a.KabelHoehe(v.Meter) + v.Hoch + rand;

    // ---------- Bohrer ----------

    private void BohrerBewegen()
    {
        foreach (var b in _bohrer.Where(b => b.Zustand != BohrerZustand.Weg && Rechts >= b.Meter))
        {
            b.Uhr += Takt;
            switch (b.Zustand)
            {
                case BohrerZustand.Wartet:
                    (b.Zustand, b.Uhr) = (BohrerZustand.Warnt, 0);
                    Melden(Ereignis.BohrerWarnt, Rechts, b.Y);
                    break;
                case BohrerZustand.Warnt when b.Uhr >= _w.BohrerWarnung:
                    (b.Zustand, b.X) = (BohrerZustand.Saust, Rechts + _w.BohrerLang + 1f);
                    Melden(Ereignis.BohrerSaust, b.X, b.Y);
                    break;
                case BohrerZustand.Saust:
                    b.X -= _w.BohrerTempo * Takt;
                    if (MathF.Abs(b.X - BootX) < _w.BohrerLang + (_w.BootRadius * 0.8f) && MathF.Abs(b.Y - BootY) < _w.BohrerDick + (_w.BootRadius * 0.8f))
                    {
                        BootTreffen(BootX, BootY);
                    }
                    if (b.X < Links - _w.BohrerLang - 6f)
                    {
                        b.Zustand = BohrerZustand.Weg;
                    }
                    break;
            }
        }
    }

    /// <summary>Der Knall einer geworfenen Mine haelt auch einen Bohrer auf.</summary>
    private void BohrerKnall(Mine m)
    {
        foreach (var b in _bohrer.Where(b => b.Zustand == BohrerZustand.Saust && Abstand(b.X, b.Y, m.X, m.Y) < KnallWeite + _w.BohrerLang))
        {
            b.Zustand = BohrerZustand.Weg;
            Punkte += _w.PunkteGegner;
            Melden(Ereignis.GegnerWeg, b.X, b.Y);
        }
    }

    // ---------- Stroemung ----------

    private void StroemungSpueren()
    {
        var s = _stroemungen.FirstOrDefault(s => BootX >= s.Von && BootX <= s.Bis);
        if (s is not null && s != _inStroemung)
        {
            Melden(Ereignis.StroemungBeginn, BootX, BootY);
        }
        _inStroemung = s;
        // sie setzt weich ein und hoert weich auf
        var anteil = MathF.Min(1f, Takt * 4f);
        StromX += ((s?.KraftX ?? 0) - StromX) * anteil;
        StromY += ((s?.KraftY ?? 0) - StromY) * anteil;
    }

    // ---------- Tiefsee ----------

    /// <summary>Mitte des Lichtflecks auf dem Kabel vor dem Boot (dieselbe Rechnung wie der gezeichnete Lichtkegel).</summary>
    public float LampenMeter
    {
        get
        {
            var linse = BootX + 1.05f;
            var hoch = MathF.Max(0.4f, BootY - 0.6f - _a.KabelHoehe(linse + 6f));
            return linse + Math.Clamp(hoch * 1.5f, 5.5f, 9f);
        }
    }

    /// <summary>Wer tief genug fliegt, findet erloschene Brueche mit dem Scheinwerfer, ohne Echolot.</summary>
    private void LampeZeigen()
    {
        if (!_a.Tiefsee || BootY - _a.KabelHoehe(BootX) > _w.LampeHoehe || Lahm > 0)
        {
            return;
        }
        foreach (var b in _brueche.Where(b => b is { Verdeckt: true, Geflickt: false, Vorbei: false } && MathF.Abs(b.Meter - LampenMeter) < _w.LampeBreite))
        {
            if (!b.Zusehen)
            {
                Melden(Ereignis.Entdeckt, b.Meter, _a.KabelHoehe(b.Meter));
            }
            b.Gezeigt = MathF.Max(b.Gezeigt, _w.LampeZeigt);
        }
    }
}
