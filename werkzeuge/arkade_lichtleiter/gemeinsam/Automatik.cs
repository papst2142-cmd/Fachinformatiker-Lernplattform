using Lernplattform.GodotSpiel.Arkade.SideScroller;

namespace Lichtleiter.Werkzeug;

/// <summary>
/// Automatischer Spieler: nutzt nur, was ein Mensch auch sieht und drueckt (Stick, Echolot, Greifarm). Er dient der Pruefung und den Videos.
/// <paramref name="reaktion"/> = Verzoegerung in Schritten, damit er nicht schneller ist als ein Mensch.
/// <paramref name="kenntAlles"/> = weiss auswendig, wo verdeckte Brueche liegen.
/// </summary>
public sealed class Automatik(int reaktion = 15, bool mitEcholot = true, bool kenntAlles = false)
{
    private readonly Queue<(float X, float Y, bool Echolot, bool Greifarm)> _spaeter = new();
    private int _griff;

    public Eingabe Naechste(Regeln r)
    {
        // Was er vorhat (Ziel, Knoepfe), kommt verspaetet; gelenkt wird wie von Hand laufend zum gemerkten Ziel
        _spaeter.Enqueue(Entscheiden(r));
        if (_spaeter.Count <= reaktion)
        {
            return default;
        }
        var (x, y, echolot, greifarm) = _spaeter.Dequeue();
        return new Eingabe(Math.Clamp((x - r.BootX) * 0.7f, -1, 1), Math.Clamp((y - r.BootY) * 0.7f, -1, 1), echolot, greifarm);
    }

    private (float X, float Y, bool Echolot, bool Greifarm) Entscheiden(Regeln r)
    {
        var a = r.Abschnitt;
        var w = r.Werte;
        var bruch = r.Brueche.Where(b => !b.Geflickt && !b.Vorbei && (b.Zusehen || kenntAlles) && b.Meter > r.Signal + 0.5f && b.Meter < r.Rechts - 1.7f).MinBy(b => b.Meter);
        // Stoerer nahe am Ziel zuerst wegdraengen
        var krabbe = r.Krabben.Where(k => k is { Weg: false, Wach: true } && k.Meter > r.Signal + 1f).MinBy(k => MathF.Abs(k.Meter - (bruch?.Meter ?? r.BootX)));
        var kiste = r.Kisten.Where(k => !k.Weg && k.X > r.Links + 3f && k.X < r.Rechts - 2f).MinBy(k => k.X);
        var (zx, zy) = (r.Links + 11f, a.KabelHoehe(r.Links + 11f) + 3.4f);
        var (echo, greif) = (false, false);
        if (r.AmArm is not null)
        {
            greif = ++_griff % 40 == 0;
        }
        else if (mitEcholot && krabbe is not null && (bruch is null || MathF.Abs(krabbe.Meter - bruch.Meter) < 4.5f || bruch.Meter - r.Signal > 9f))
        {
            (zx, zy) = (krabbe.Meter - 4.2f, a.KabelHoehe(krabbe.Meter) + 2.6f);
            echo = r.BootX < krabbe.Meter - 2f;
        }
        else if (bruch is not null)
        {
            (zx, zy) = (bruch.Meter, a.KabelHoehe(bruch.Meter) + w.MindestHoehe + 0.6f);
            greif = MathF.Abs(r.BootX - bruch.Meter) < 1.0f && r.BootY - a.KabelHoehe(bruch.Meter) < w.FlickHoehe;
        }
        else if (mitEcholot && a.Vorkommen.Any(v => (v.Verdeckt || v.Art == "tang") && v.Meter > r.BootX - 1f && v.Meter < r.Rechts))
        {
            // Tang in Sicht: hineinhorchen (ob ein Bruch darunter liegt, weiss er nicht)
            echo = true;
            (zx, zy) = kiste is null ? (r.Links + 9f, zy) : (kiste.X, kiste.Y);
        }
        else if (kiste is not null)
        {
            (zx, zy) = (kiste.X, kiste.Y);
        }
        // Stromfeldern und Minen ausweichen
        foreach (var q in r.Quallen.Where(q => !q.Weg && (q.FeldAn || q.Warnt) && Weit(q.X, q.Y, r) < w.QualleFeld + 2.2f))
        {
            (zx, zy, greif) = (zx + ((r.BootX - q.X) * 2f), zy + ((r.BootY - q.Y) * 2f), false);
        }
        foreach (var m in r.Minen.Where(m => m.Zustand == MinenZustand.Treibt && Weit(m.X, m.Y, r) < 2.9f))
        {
            greif = ++_griff % 20 == 0;
            zx = r.BootX - 1f;
        }
        return (zx, zy, echo, greif);
    }

    private static float Weit(float x, float y, Regeln r) => MathF.Sqrt(((x - r.BootX) * (x - r.BootX)) + ((y - r.BootY) * (y - r.BootY)));
}
