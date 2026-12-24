using Lernplattform.GodotSpiel.Arkade.SideScroller;

namespace Lichtleiter.Werkzeug;

/// <summary>
/// Automatischer Spieler: nutzt nur, was ein Mensch auch sieht und drueckt (Stick, Echolot, Greifarm). Er dient der Pruefung und den Videos.
/// <paramref name="reaktion"/> = Verzoegerung in Schritten, damit er nicht schneller ist als ein Mensch.
/// <paramref name="kenntAlles"/> = weiss auswendig, wo verdeckte Brueche liegen.
/// <paramref name="wirft"/> = holt sich Magnetminen fuer gepanzerte Krabben; sonst weicht er Minen dort nur aus.
/// </summary>
public sealed class Automatik(int reaktion = 15, bool mitEcholot = true, bool kenntAlles = false, bool wirft = true)
{
    private readonly Queue<(float X, float Y, bool Echolot, bool Greifarm)> _spaeter = new();
    private int _griff;
    private int _ruhe;

    public Eingabe Naechste(Regeln r)
    {
        // Was er vorhat (Ziel, Knoepfe), kommt verspaetet; gelenkt wird wie von Hand laufend zum gemerkten Ziel
        _ruhe--;
        _spaeter.Enqueue(Entscheiden(r));
        if (_spaeter.Count <= reaktion)
        {
            return default;
        }
        var (x, y, echolot, greifarm) = _spaeter.Dequeue();
        // gegen die Stroemung haelt er dagegen
        return new Eingabe(Math.Clamp(((x - r.BootX) * 0.7f) - (r.StromX / r.Werte.BootTempo), -1, 1), Math.Clamp(((y - r.BootY) * 0.7f) - (r.StromY / r.Werte.BootTempo), -1, 1), echolot, greifarm);
    }

    private (float X, float Y, bool Echolot, bool Greifarm) Entscheiden(Regeln r)
    {
        var a = r.Abschnitt;
        var w = r.Werte;
        var bruch = r.Brueche.Where(b => !b.Geflickt && !b.Vorbei && (b.Zusehen || kenntAlles) && b.Meter > r.Signal + 0.5f && b.Meter < r.Rechts - 1.7f).MinBy(b => b.Meter);
        // Stoerer nahe am Ziel zuerst wegdraengen
        // (eine gepanzerte geht dabei nicht weg, das lohnt nur dicht am Bruch)
        var krabbe = r.Krabben.Where(k => k is { Weg: false, Wach: true } && k.Meter > r.Signal + 1f && (!k.Panzer || (bruch is not null && MathF.Abs(k.Meter - bruch.Meter) < 2.6f))).MinBy(k => MathF.Abs(k.Meter - (bruch?.Meter ?? r.BootX)));
        var kiste = r.Kisten.Where(k => !k.Weg && k.X > r.Links + 3f && k.X < r.Rechts - 2f).MinBy(k => k.X);
        var (zx, zy) = (r.Links + 11f, a.KabelHoehe(r.Links + 11f) + 3.4f);
        var (echo, greif) = (false, false);
        var panzer = r.Krabben.Where(k => k is { Weg: false, Wach: true, Panzer: true } && k.Meter > r.Signal + 1f).MinBy(k => k.Meter);
        var minen = r.Minen.Where(m => m is { Zustand: MinenZustand.Treibt, Zuender: 0 } && m.X > r.Signal && m.X < r.Rechts - 3f);
        var holen = wirft && panzer is not null ? minen.Where(m => m.X < panzer.Meter + 3f).MinBy(m => Weit(m.X, m.Y, r)) : null;
        // ein Bruch kurz vor dem Signal geht immer vor
        var wartet = wirft && a.Vorkommen.Any(v => v.Panzer);
        var eilig = bruch is not null && bruch.Meter - r.Signal < 7f;
        if (r.AmArm is not null && !eilig && panzer is not null)
        {
            // so weit weg, dass die Zielhilfe sie erfasst
            (zx, zy) = (panzer.Meter - 5f, a.KabelHoehe(panzer.Meter) + 3f);
            var (dx, dy) = (panzer.Meter - r.BootX - 0.35f, r.BootY - 1.95f - a.KabelHoehe(panzer.Meter));
            greif = dx is > 2f and < 9f && dy < dx && Druecken();
        }
        else if (r.AmArm is not null)
        {
            // ohne gepanzerte Krabbe in Sicht: auf andere Stoerer, spaetestens vor einem eiligen Bruch einfach weg damit
            var ziel = r.Krabben.Any(k => k is { Weg: false, Wach: true } && k.Meter - r.BootX is > 2f and < 9f && r.BootY - 1.95f - a.KabelHoehe(k.Meter) < k.Meter - r.BootX)
                || r.Quallen.Any(q => !q.Weg && q.X - r.BootX is > 2f and < 9f && MathF.Abs(q.Y - r.BootY + 1.45f) < q.X - r.BootX);
            greif = wartet ? (ziel || eilig) && Druecken() : ++_griff % 40 == 0;
        }
        else if (holen is not null && !eilig)
        {
            // von der Seite, auf der er gerade ist: nie quer durch die Mine
            (zx, zy) = (holen.X + (r.BootX > holen.X ? 2.4f : -2.4f), holen.Y - 0.4f);
            greif = Weit(holen.X, holen.Y, r) < w.GreifWeite + 0.3f && Druecken();
            return (zx, zy, false, greif);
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
        else if (mitEcholot && !a.Tiefsee && a.Vorkommen.Any(v => (v.Verdeckt || v.Art == "tang") && v.Meter > r.BootX - 1f && v.Meter < r.Rechts))
        {
            // Tang in Sicht: hineinhorchen (ob ein Bruch darunter liegt, weiss er nicht)
            echo = true;
            (zx, zy) = kiste is null ? (r.Links + 9f, zy) : (kiste.X, kiste.Y);
        }
        else if (kiste is not null)
        {
            (zx, zy) = (kiste.X, kiste.Y);
        }
        // Schleppanker: haengt ein gelbes Glied in Reichweite, von links unten darauf, ausser ein Bruch eilt; einem Bruch dicht am Anker erst nachgehen, wenn er vorbei ist
        if (r.AlleAnker.FirstOrDefault(a => a.Haengt) is { } anker)
        {
            var glied = mitEcholot && !eilig ? anker.Glieder.Where(g => r.Erreichbar(anker, g)).MinBy(g => g.Platz) : null;
            if (glied is not null)
            {
                var (gx, gy) = r.GliedOrt(anker, glied.Platz);
                (zx, zy, greif) = (MathF.Min(gx, anker.X) - 4.4f, gy - 0.6f, false);
                echo = MathF.Abs(gy - r.BootY) < gx - r.BootX && r.BootX < anker.X - 2f;
            }
            if (zx > anker.X - 3.2f && zx < anker.X + 3.2f)
            {
                (zx, greif) = (anker.X - 3.4f, false);
            }
        }
        // Tiefsee: ohne sichtbares Ziel tief bleiben, damit der Scheinwerfer das Kabel absucht
        if (a.Tiefsee && bruch is null && kiste is null)
        {
            zy = a.KabelHoehe(zx) + 3f;
        }
        // Knaeuel: loses Ende holen, sonst hoch vor ihm bleiben und jedem Griff ausweichen
        if (r.Knaeuel is { Da: true } berg && !eilig)
        {
            if (berg.Zustand == KnaeuelZustand.Offen && mitEcholot)
            {
                var (ex, ey) = r.EndeOrt(berg);
                return (ex - 1.2f, ey, false, Weit(ex, ey, r) < w.EndeReichweite);
            }
            if (bruch is null)
            {
                (zx, zy, echo) = (r.Links + 9f, a.KabelHoehe(r.Links + 9f) + 5.2f, false);
            }
            zx = MathF.Min(zx, berg.X - w.KnaeuelRadius - 3f);
        }
        // Netz: haengt er drin oder liegt eins ueber dem Bruch, aufschneiden; sonst drumherum
        var netz = r.Netze.Where(n => !n.Weg && n.X > r.Signal && MathF.Abs(n.X - r.BootX) < w.NetzBreite + 2.6f).MinBy(n => MathF.Abs(n.X - r.BootX));
        if (r.AmArm is null && netz is not null)
        {
            var imWeg = r.ImNetz is not null || (bruch is not null && MathF.Abs(netz.X - bruch.Meter) < w.NetzBreite + 1.2f);
            if (imWeg)
            {
                return (netz.X, netz.Y, false, true);
            }
        }
        // Stromfeldern und Minen ausweichen
        foreach (var q in r.Quallen.Where(q => !q.Weg && (q.FeldAn || q.Warnt) && Weit(q.X, q.Y, r) < w.QualleFeld + 2.2f))
        {
            (zx, zy, greif) = (zx + ((r.BootX - q.X) * 2f), zy + ((r.BootY - q.Y) * 2f), false);
        }
        // Dampf: vor der Saeule warten, bis sie zu ist
        foreach (var v in r.Ventile.Where(v => v.Meter > r.Links && v.Meter < r.Rechts && (v.An || v.Warnt || v.Takt > w.DampfAus - w.DampfWarnung - 0.7f)))
        {
            var rand = w.DampfBreite + w.BootRadius + 0.5f;
            var seite = r.BootX < v.Meter ? -1f : 1f;
            if (r.BootY < a.KabelHoehe(v.Meter) + v.Hoch + 1.2f && (zx - v.Meter) * seite < rand && (r.AmBruch is null || MathF.Abs(r.BootX - v.Meter) < rand))
            {
                (zx, greif) = (v.Meter + (seite * (rand + 0.4f)), greif && MathF.Abs(r.BootX - v.Meter) >= rand);
            }
        }
        foreach (var b in r.AlleBohrer.Where(b => b.Zustand is BohrerZustand.Warnt or BohrerZustand.Saust && b.X >= 0 && (b.Zustand == BohrerZustand.Warnt || b.X > r.BootX - 1f)))
        {
            if (MathF.Abs(r.BootY - b.Y) < 2.4f || MathF.Abs(zy - b.Y) < 2.2f)
            {
                var unten = b.Y - 2.6f > a.KabelHoehe(r.BootX) + w.MindestHoehe;
                (zy, greif) = (unten && (r.BootY < b.Y || b.Y + 2.6f > r.Decke) ? b.Y - 2.8f : b.Y + 2.8f, false);
            }
        }
        foreach (var g in r.Knaeuel?.Greifer.Where(g => g.Fest || g.Zustand == GreiferZustand.Stoesst) ?? [])
        {
            var hoch = r.BootY + 3f < r.Decke;
            (zx, zy, greif) = (r.BootX, r.BootY + (hoch ? 3.5f : -3.5f), false);
        }
        foreach (var m in r.Minen.Where(m => m.Zustand == MinenZustand.Treibt && Weit(m.X, m.Y, r) < 2.9f))
        {
            if (wartet && r.AmArm is not null)
            {
                // Hand voll: drumherum, unten vorbei
                (zx, zy) = (r.BootX - 0.5f, zy + ((r.BootY - m.Y) * 1.5f) - 0.5f);
                continue;
            }
            greif = wirft && ++_griff % 20 == 0;
            zx = r.BootX - 1f;
        }
        return (zx, zy, echo, greif);
    }

    /// <summary>Ein kurzer Druck; der naechste erst, wenn er gesehen haben kann, was der letzte bewirkt hat.</summary>
    private bool Druecken()
    {
        if (_ruhe > 0)
        {
            return false;
        }
        _ruhe = reaktion + 6;
        return true;
    }

    private static float Weit(float x, float y, Regeln r) => MathF.Sqrt(((x - r.BootX) * (x - r.BootX)) + ((y - r.BootY) * (y - r.BootY)));
}
