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
        // gegen Stroemung und Sog haelt er dagegen
        return new Eingabe(Math.Clamp(((x - r.BootX) * 0.7f) - ((r.StromX + r.SogX) / r.Werte.BootTempo), -1, 1), Math.Clamp(((y - r.BootY) * 0.7f) - ((r.StromY + r.SogY) / r.Werte.BootTempo), -1, 1), echolot, greifarm);
    }

    private (float X, float Y, bool Echolot, bool Greifarm) Entscheiden(Regeln r)
    {
        var z = r.Boss is { Haelt: true } ? Boss(r) : Normal(r);
        z = Stadt(r, Tiere(r, z));
        return StadtAusweichen(r, TierAusweichen(r, Ausweichen(r, z)));
    }

    private (float X, float Y, bool Echolot, bool Greifarm) Normal(Regeln r)
    {
        var a = r.Abschnitt;
        var w = r.Werte;
        var bruch = r.Brueche.Where(b => !b.Geflickt && !b.Vorbei && (b.Zusehen || kenntAlles) && b.Meter > r.Signal + 0.5f && b.Meter < r.Rechts - 1.7f).MinBy(b => b.Meter);
        if (bruch is { Vereist: true } eis && mitEcholot)
        {
            // erst die Kruste wegschallen, von links schraeg darauf
            return (eis.Meter - 4.5f, a.KabelHoehe(eis.Meter) + 2.2f, r.BootX < eis.Meter - 2f, false);
        }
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
            var bx = r.BruchX(bruch);
            (zx, zy) = (bx, a.KabelHoehe(bruch.Meter) + w.MindestHoehe + 0.6f);
            greif = MathF.Abs(r.BootX - bx) < (bruch.Schwingt ? 0.5f : 1.0f) && r.BootY - a.KabelHoehe(bruch.Meter) < w.FlickHoehe;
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
        // Bimsbrocken voraus und tiefe Eisfinger: Schallringe darauf
        // ein Eisfinger, der bis ans Kabel gewachsen ist, versperrt den Weg: den zerschlaegt er auch, wenn ein Bruch eilt
        if (mitEcholot && r.AmArm is null && (!eilig || r.Eisfinger.Any(f => f is { AmKabel: true } && f.X > r.BootX + 1.5f && f.X < zx)))
        {
            var bims = r.AlleBims.Where(b => b is { Weg: false, Wach: true } && b.X > r.BootX + 1.5f && b.X < r.BootX + 9f).Select(b => ((float X, float Y)?)r.BimsOrt(b)).MinBy(p => MathF.Abs(p!.Value.Y - r.BootY) + p!.Value.X);
            var finger = r.Eisfinger.Where(f => f.Laenge > 2f && f.X > r.BootX + 1.5f && f.X < r.BootX + 9f).MinBy(f => f.X);
            if (finger is not null)
            {
                (zx, zy, echo, greif) = (finger.X - 4.5f, MathF.Min(MathF.Max(r.BootY, r.FingerSpitze(finger) + 0.6f), r.Decke - 0.3f), true, false);
            }
            else if (bims is { } bo)
            {
                (zx, zy, echo, greif) = (bo.X - 4.5f, bo.Y, true, false);
            }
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

    /// <summary>Grosser Gegner: erst eilige Brueche, dann seine Schwaeche.</summary>
    private (float X, float Y, bool Echolot, bool Greifarm) Boss(Regeln r)
    {
        var a = r.Abschnitt;
        var w = r.Werte;
        var b = r.Boss!;
        var offen = r.Brueche.Where(k => k is { Geflickt: false, Vorbei: false, Vereist: false } && k.Meter < r.Rechts - 1f && k.Meter > r.Links + 1f).ToList();
        var bruch = r.AmBruch ?? offen.OrderByDescending(k => k.Alter).FirstOrDefault();
        var eilig = bruch is not null && (bruch.Alter > w.BossFrist - 7f || r.AmBruch is not null || b.Zustand == BossZustand.Kommt);
        (float, float, bool, bool) Flicken(Bruch k) => (k.Meter, a.KabelHoehe(k.Meter) + w.MindestHoehe + 0.6f, false, MathF.Abs(r.BootX - k.Meter) < 1.0f && r.BootY - a.KabelHoehe(k.Meter) < w.FlickHoehe);
        if (eilig && r.AmArm is null && r.AmDeckel is null)
        {
            return Flicken(bruch!);
        }
        switch (b.Sorte)
        {
            case "eisberg":
                if (r.AmArm is not null)
                {
                    var (rx, ry) = r.RissOrt(b, Math.Min(b.Treffer, Regeln.Risse.Length - 1));
                    var nah = MathF.Sqrt(((rx - r.BootX) * (rx - r.BootX)) + ((ry - r.BootY) * (ry - r.BootY))) < w.WurfWeite - 1.5f;
                    return (rx - 7f, MathF.Max(ry - 1.5f, a.KabelHoehe(rx - 7f) + 2.4f), false, b.RissLeuchtet && nah && Druecken());
                }
                var frei = r.Minen.Where(m => m is { Zustand: MinenZustand.Treibt, Zuender: 0 }).MinBy(m => Weit(m.X, m.Y, r));
                if (frei is not null)
                {
                    return (frei.X - 2.2f, frei.Y - 0.3f, false, Weit(frei.X, frei.Y, r) < w.GreifWeite + 0.2f && Druecken());
                }
                var eis = r.Minen.Where(m => m.Zustand == MinenZustand.Eis).MinBy(m => m.Y);
                if (eis is not null)
                {
                    return (eis.X - 6f, eis.Y, r.BootX < eis.X - 2f, false);
                }
                break;
            case "feuerberg":
                if (r.AmDeckel is not null && bruch is not null && bruch.Alter > w.BossFrist - 4f)
                {
                    // ein Bruch brennt gleich durch: Stein fallen lassen
                    return (r.BootX, r.BootY, false, Druecken());
                }
                if (r.AmDeckel is not null)
                {
                    var s = b.Schlote.Where(s => !s.Zu && s.Zustand == SchlotZustand.Kalt && b.Schlote.IndexOf(s) != AktivIndex(b)).MinBy(s => MathF.Abs(s.X - r.BootX))
                        ?? b.Schlote.Where(s => !s.Zu).MinBy(s => MathF.Abs(s.X - r.BootX));
                    if (s is not null)
                    {
                        var dort = MathF.Abs(r.BootX - s.X) < 1.1f && r.BootY - a.KabelHoehe(s.X) < 5f && s.Zustand == SchlotZustand.Kalt;
                        // erst daneben warten, bis er dunkel ist
                        return (s.Zustand == SchlotZustand.Kalt ? s.X : s.X - 3.2f, a.KabelHoehe(s.X) + 3.6f, false, dort && Druecken());
                    }
                }
                if (bruch is not null && r.AmDeckel is null)
                {
                    return Flicken(bruch);
                }
                var d = b.Deckel.Where(d => d.Auf is null).MinBy(d => MathF.Abs(d.X - r.BootX));
                if (d is not null && r.AmDeckel is null)
                {
                    var (dx, dy) = (d.X - 0.35f, d.Y + 1.6f);
                    return (dx, MathF.Max(dy, a.KabelHoehe(dx) + w.MindestHoehe), false, Weit(d.X, d.Y + 1.45f, r) < 1.2f && r.NaechsterBruch() is null && Druecken());
                }
                break;
            case "lichtfaenger":
                if (b.Phase is FaengerPhase.Naht or FaengerPhase.Schnappt)
                {
                    var (ax, ay) = r.AugeOrt(b);
                    return (ax - 6f, MathF.Min(ay - 1.5f, r.Decke - 0.5f), r.BootX < ax - 2f, false);
                }
                if (bruch is not null)
                {
                    return Flicken(bruch);
                }
                return (r.Links + 6f, a.KabelHoehe(r.Links + 6f) + 3f, false, false);
            case "krake":
                if (b.AugenAuf)
                {
                    var (ax, ay) = r.AugeOrt(b);
                    if (r.AmArm is not null)
                    {
                        var nah = Weit(ax, ay, r) < w.WurfWeite - 1.5f;
                        return (ax - 8f, MathF.Max(ay - 1f, a.KabelHoehe(ax - 8f) + 2.4f), false, nah && Druecken());
                    }
                    var mine = r.Minen.Where(m => m is { Zustand: MinenZustand.Treibt, Zuender: 0 }).MinBy(m => Weit(m.X, m.Y, r));
                    if (mine is not null && bruch is null)
                    {
                        return (mine.X - 2.2f, mine.Y - 0.3f, false, Weit(mine.X, mine.Y, r) < w.GreifWeite + 0.2f && Druecken());
                    }
                }
                var arm = b.Arme.Where(k => !k.Los && k.Da > 1f).MinBy(k => k.X);
                if (arm is not null && (bruch is null || bruch.Alter < w.BossFrist - 9f))
                {
                    return (arm.X - 5f, a.KabelHoehe(arm.X) + 2.6f, r.BootX < arm.X - 2f, false);
                }
                break;
            case "waechter":
                if (b.Stufe == 3)
                {
                    if (r.AmKern)
                    {
                        // nach links wegziehen
                        return (r.Links + 5f, a.KabelHoehe(r.Links + 5f) + 4.5f, false, false);
                    }
                    var (kx, ky) = (b.KernX - 0.35f, b.KernY + 1.45f);
                    return (kx - 1.2f, ky, false, Weit(kx, ky, r) < w.GreifWeite - 0.7f && r.NaechsterBruch() is null && Druecken());
                }
                if (b.RissImPanzer || r.AmArm is not null)
                {
                    var (px, py) = r.PanzerRiss(b);
                    if (r.AmArm is not null)
                    {
                        return (px - 8f, MathF.Max(py, a.KabelHoehe(px - 8f) + 2.6f), false, b.RissImPanzer && Weit(px, py, r) < w.WurfWeite - 1.5f && Druecken());
                    }
                    var mine = r.Minen.Where(m => m is { Zustand: MinenZustand.Treibt, Zuender: 0 }).MinBy(m => Weit(m.X, m.Y, r));
                    if (mine is not null && bruch is null)
                    {
                        return (mine.X - 2.2f, mine.Y - 0.3f, false, Weit(mine.X, mine.Y, r) < w.GreifWeite + 0.2f && Druecken());
                    }
                }
                var hand = b.Arme.Where(k => !k.Los && k.Da > 1f).MinBy(k => k.X);
                if (hand is not null && (bruch is null || bruch.Alter < w.BossFrist - 9f))
                {
                    return (hand.X - 5.5f, a.KabelHoehe(hand.X) + 3f, r.BootX < hand.X - 2f, false);
                }
                break;
        }
        return bruch is not null ? Flicken(bruch) : (r.Links + 8f, a.KabelHoehe(r.Links + 8f) + 3.4f, false, false);
    }

    private static int AktivIndex(Boss b) => b.Schlote.FindIndex(s => s.Zustand is SchlotZustand.Warm or SchlotZustand.Heiss or SchlotZustand.Ausbruch);

    /// <summary>Was faellt, kriecht, zieht, beisst oder einschlaegt: drumherum, und dort nicht greifen.</summary>
    private (float X, float Y, bool Echolot, bool Greifarm) Ausweichen(Regeln r, (float X, float Y, bool Echolot, bool Greifarm) z)
    {
        var (zx, zy, echo, greif) = z;
        var a = r.Abschnitt;
        var w = r.Werte;
        foreach (var f in r.Faller.Where(f => f.Zustand is FallZustand.Zittert or FallZustand.Faellt))
        {
            var breit = (f.Container ? w.ContainerBreite : w.FallBreite) + w.BootRadius + 0.9f;
            if (f.Y > r.BootY - 1f && (MathF.Abs(f.X - r.BootX) < breit || MathF.Abs(f.X - zx) < breit) && r.AmBruch is null || (f.Zustand == FallZustand.Faellt && MathF.Abs(f.X - r.BootX) < breit && f.Y > r.BootY - 1.5f))
            {
                var links = r.BootX < f.X || f.X + breit + 0.6f > r.Rechts - 2f;
                (zx, greif) = (f.X + (links ? -breit - 0.6f : breit + 0.6f), false);
            }
        }
        foreach (var f in r.Eisfinger.Where(f => MathF.Abs(f.X - r.BootX) < 2.6f && r.BootY > r.FingerSpitze(f) - 1.8f))
        {
            (zx, greif) = (f.X + (r.BootX < f.X ? -2.6f : 2.6f), greif && r.AmBruch is not null);
        }
        foreach (var (x, y) in r.AlleBims.Where(b => b is { Weg: false, Wach: true }).Select(r.BimsOrt).Where(p => Weit(p.X, p.Y, r) < w.BimsRadius + w.BootRadius + 1.2f))
        {
            (zx, zy) = (zx + ((r.BootX - x) * 2f), zy + ((r.BootY - y) * 2f));
        }
        foreach (var k in r.AlleKoeder.Where(k => !k.Weg))
        {
            var (x, y) = r.KoederOrt(k);
            if (Weit(x, y + 1.45f, r) < w.KoederBiss + 1.4f)
            {
                greif = greif && r.AmBruch is not null;
            }
        }
        foreach (var s in r.Soege.Where(s => s is { Welle: false, Da: true, Weg: false } && Weit(s.X, s.Y, r) < w.SogBeruehrt + w.BootRadius + 2.4f))
        {
            (zx, zy) = (zx + ((r.BootX - s.X) * 2.5f), zy + ((r.BootY - s.Y) * 2.5f));
        }
        if (r.Boss is { Sorte: "feuerberg", Zustand: BossZustand.Kampf } berg)
        {
            foreach (var bombe in berg.Bomben.Where(x => MathF.Abs(x.Wurf.Ziel.X - r.BootX) < w.BombeWeite + w.BootRadius + 1.2f))
            {
                var links = bombe.Wurf.Ziel.X > r.BootX && r.BootX > r.Links + 4f;
                (zx, greif) = (bombe.Wurf.Ziel.X + (links ? -3.4f : 3.4f), greif && r.AmBruch is not null && bombe.Geflogen < 0.3f);
            }
        }
        if (r.Boss is { Sorte: "krake" or "waechter", Zustand: BossZustand.Kampf, Schlag: > 0 } krake && krake.Schlag < w.SchlagWarnung + 0.3f && MathF.Abs(krake.SchlagX - zx) < 2.8f)
        {
            var links = krake.SchlagX > r.Links + 5f;
            (zx, greif) = (krake.SchlagX + (links ? -3.2f : 3.2f), false);
        }
        if (r.Boss is { Sorte: "lichtfaenger", Zustand: BossZustand.Kampf } fisch)
        {
            foreach (var (x, y) in r.FaengerKoeder(fisch).Where(k => Weit(k.X, k.Y, r) < 3.2f))
            {
                (zx, zy) = (zx + ((r.BootX - x) * 2f), zy + ((r.BootY - y) * 2f));
            }
            if (fisch.Phase == FaengerPhase.Schnappt && Weit(fisch.X - 2.2f, fisch.Y - 0.6f, r) < 5.5f)
            {
                (zx, zy, greif) = (r.BootX - 4f, r.BootY - 1f, false);
            }
        }
        return (zx, zy, echo, greif);
    }

    /// <summary>
    /// Tiere ab ARK-62: Schallringe auf alles, was ein Ring vertreibt und vor dem Boot ist; Eisenschnecke, Schleimaal und Muell mit dem Greifarm.
    /// Was nur ausweicht (Barrakudas, Kormoran), regelt <see cref="TierAusweichen"/>.
    /// </summary>
    private (float X, float Y, bool Echolot, bool Greifarm) Tiere(Regeln r, (float X, float Y, bool Echolot, bool Greifarm) z)
    {
        var (zx, zy, echo, greif) = z;
        var a = r.Abschnitt;
        var w = r.Werte;
        var (ax, ay) = (r.BootX + 0.35f, r.BootY - 1.45f);
        var eilig = r.Brueche.Any(b => !b.Geflickt && !b.Vorbei && b.Zusehen && b.Meter > r.Signal && b.Meter - r.Signal < 6f);
        foreach (var t in r.Tiere.Where(t => t.Zustand is not (TierZustand.Wartet or TierZustand.Weg)))
        {
            switch (t.Sorte)
            {
                case "muell" when t.Haengt:
                    // in der Schraube: sofort greifen
                    return (zx, zy, false, Druecken());
                case "schleimaal" when r.AmArm is null && t.X > r.Signal && t.X < r.Rechts - 1.5f:
                {
                    // haengt er ueber dem naechsten Bruch: hin und abziehen, bevor geflickt wird
                    var reicht = MathF.Sqrt(((t.X - ax) * (t.X - ax)) + ((t.Y - ay) * (t.Y - ay))) < w.GreifWeite - 0.5f;
                    var naechster = r.Brueche.Where(b => !b.Geflickt && !b.Vorbei && b.Meter > r.Signal + 0.5f).MinBy(b => b.Meter);
                    if (naechster is not null && MathF.Abs(naechster.Meter - t.X) < 1.6f)
                    {
                        (zx, zy, greif) = (t.X - 0.6f, a.KabelHoehe(t.X) + w.MindestHoehe + 0.8f, reicht && Druecken());
                        return (zx, zy, false, greif);
                    }
                    break;
                }
                case "muell" or "eisenschnecke" when r.AmBruch is null && r.AmArm is null:
                    var weit = MathF.Sqrt(((t.X - ax) * (t.X - ax)) + ((t.Y - ay) * (t.Y - ay)));
                    if (weit < w.GreifWeite - 0.3f)
                    {
                        greif = Druecken();
                    }
                    else if (t.Sorte == "eisenschnecke" && t.X > r.BootX - 1f && t.X < r.BootX + 9f && !eilig)
                    {
                        // ueber ihr warten, bis sie in Reichweite rollt
                        (zx, zy) = (t.X - 1.2f, a.KabelHoehe(t.X) + 2.8f);
                    }
                    break;
            }
        }
        // Schallringe: ist vor dem Boot etwas, das ein Ring vertreibt, und ist nichts am Arm
        if (mitEcholot && r.AmArm is null && r.AmBruch is null)
        {
            foreach (var t in r.Tiere.Where(t => t.Zustand is TierZustand.Lauert or TierZustand.Warnt or TierZustand.Greift && t.X > r.BootX + 0.5f && t.X < r.BootX + w.RingWeite - 1f))
            {
                switch (t.Sorte)
                {
                    case "wollkrabbe" when !eilig:
                        // von links oben auf den Zug
                        (zx, zy) = (t.X - 4.5f, a.KabelHoehe(t.X) + 2.8f);
                        echo = r.BootX < t.X - 2f;
                        break;
                    // Vorhang und Kette: aufschallen, das Warten davor regelt TierAusweichen
                    case "maehne" or "staatsqualle" when t.X - r.BootX < 8f && t.Riss <= 0:
                        echo = true;
                        break;
                    case "muraene" or "viperfisch" or "kugelfisch" or "glutaal" or "robbe" or "hai" or "krebs" or "feuerfisch" or "rochen" when MathF.Abs(t.Y - r.BootY) < t.X - r.BootX + 1f && t.X - r.BootX < 8f:
                        echo = true;
                        break;
                    case "spuckfisch" when t.Blasen.Any(b => !b.Weg):
                        echo = true;
                        break;
                }
            }
        }
        return (zx, zy, echo, greif);
    }

    /// <summary>Was ein Tier gerade gefaehrlich macht: drumherum, dort nicht greifen.</summary>
    private (float X, float Y, bool Echolot, bool Greifarm) TierAusweichen(Regeln r, (float X, float Y, bool Echolot, bool Greifarm) z)
    {
        var (zx, zy, echo, greif) = z;
        // greift das Knaeuel gerade zu, geht dessen Ausweichen vor
        if (r.Knaeuel?.Greifer.Any(g => g.Fest || g.Zustand == GreiferZustand.Stoesst) == true)
        {
            return z;
        }
        var a = r.Abschnitt;
        var w = r.Werte;
        var unten = a.KabelHoehe(r.BootX) + w.MindestHoehe;
        foreach (var t in r.Tiere.Where(t => t.Zustand is not (TierZustand.Wartet or TierZustand.Weg)))
        {
            switch (t.Sorte)
            {
                case "barrakuda" when t.Zustand is TierZustand.Warnt || (t.Zustand == TierZustand.Greift && r.BarrakudaOrt(t, Regeln.Barrakudas - 1).X > r.BootX - 1.5f):
                    if (MathF.Abs(r.BootY - t.Y) < 2.2f || MathF.Abs(zy - t.Y) < 2.2f)
                    {
                        (zy, greif) = (t.Y - 2.6f > unten && (r.BootY < t.Y || t.Y + 2.6f > r.Decke) ? t.Y - 2.8f : t.Y + 2.8f, false);
                    }
                    break;
                case "kormoran" when t.Zustand == TierZustand.Greift:
                {
                    // senkrecht zur Sturzlinie weg
                    var (px, py) = (r.BootX - t.X, r.BootY - t.Y);
                    var vor = (px * t.ZielX) + (py * t.ZielY);
                    var (nx, ny) = (px - (vor * t.ZielX), py - (vor * t.ZielY));
                    var quer = MathF.Sqrt((nx * nx) + (ny * ny));
                    if (vor > -1f && quer < 2.6f)
                    {
                        var (ex, ey) = quer > 0.05f ? (nx / quer, ny / quer) : (-t.ZielY, t.ZielX);
                        (zx, zy, greif) = (r.BootX + (ex * 3.5f), r.BootY + (ey * 3.5f), false);
                    }
                    break;
                }
                case "kormoran" when t.Zustand == TierZustand.Warnt && MathF.Abs(t.X - r.BootX) < 5f:
                    // gleich stoesst er herab: nicht angedockt bleiben
                    greif = false;
                    break;
                case "muraene" or "viperfisch" when t.Zustand is TierZustand.Warnt or TierZustand.Greift:
                {
                    var (hx, hy) = r.TierHeim(t);
                    var reicht = (t.Sorte == "viperfisch" ? w.ViperWeite : w.MuraeneWeite) + 1.6f;
                    if (Weit(hx, hy, r) < reicht)
                    {
                        var d = MathF.Max(0.1f, Weit(hx, hy, r));
                        (zx, zy, greif) = (hx + ((r.BootX - hx) / d * (reicht + 0.5f)), hy + ((r.BootY - hy) / d * (reicht + 0.5f)), false);
                    }
                    break;
                }
                case "feuerfisch" when Weit(t.X, t.Y, r) < Regeln.FeuerfischRadius + w.BootRadius + 1.4f:
                    (zx, zy) = (zx + ((r.BootX - t.X) * 2f), zy + ((r.BootY - t.Y) * 2f));
                    break;
                case "krebs" when t.Zustand is TierZustand.Warnt or TierZustand.Greift && MathF.Abs(t.X - r.BootX) < 2.4f && r.BootY - t.Y < 2.6f:
                    (zy, greif) = (MathF.Max(zy, t.Y + 3f), greif && r.AmBruch is null);
                    break;
                case "rochen" when t.Zustand is TierZustand.Warnt or TierZustand.Greift && t.Y < r.BootY + 1.5f && t.X - r.BootX is < 5f and > -2.5f:
                {
                    // er steigt schraeg nach links auf: rechts an ihm vorbei oder links genug Abstand
                    var rechts = r.BootX > t.X - 0.5f && t.X + 3.4f < r.Rechts - 2f;
                    (zx, greif) = (rechts ? MathF.Max(zx, t.X + 3.4f) : MathF.Min(zx, t.X - 5f), greif && r.AmBruch is not null && t.Zustand == TierZustand.Warnt && t.Uhr < 0.3f);
                    break;
                }
                case "kugelfisch" when t.Offen > 0.2f && Weit(t.X, t.Y, r) < Regeln.KugelRadius(t) + w.BootRadius + 1.5f:
                    (zx, zy) = (zx + ((r.BootX - t.X) * 2f), zy + ((r.BootY - t.Y) * 2f));
                    break;
                case "robbe" or "hai" when Weit(t.X, t.Y, r) < 3f && t.Zustand != TierZustand.Zurueck:
                    (zx, zy) = (zx + ((r.BootX - t.X) * 1.5f), zy + ((r.BootY - t.Y) * 1.5f));
                    break;
                case "glutaal" when t.Zustand is TierZustand.Warnt or TierZustand.Greift:
                {
                    var rand = 0.45f + w.BootRadius + 0.9f;
                    var seite = r.BootX < t.Meter ? -1f : 1f;
                    if (r.BootY < a.KabelHoehe(t.Meter) + w.GlutHoch + 1.4f && (zx - t.Meter) * seite < rand)
                    {
                        (zx, greif) = (t.Meter + (seite * (rand + 0.4f)), greif && MathF.Abs(r.BootX - t.Meter) >= rand);
                    }
                    break;
                }
                case "eisenschnecke" when MathF.Abs(t.X - r.BootX) < 2.4f && r.BootY - t.Y < 2.4f:
                    (zy, greif) = (MathF.Max(zy, t.Y + 2.8f), greif && r.AmBruch is null);
                    break;
                case "muell" when !t.Haengt && Weit(t.X, t.Y, r) < 2.6f:
                    (zx, zy) = (zx + ((r.BootX - t.X) * 2f), zy + ((r.BootY - t.Y) * 2f));
                    break;
                case "spuckfisch":
                    foreach (var (x, y) in t.Blasen.Where(b => !b.Weg).Select(r.BlasenOrt).Where(p => Weit(p.X, p.Y, r) < 2.6f))
                    {
                        (zx, zy) = (zx + ((r.BootX - x) * 2f), zy + ((r.BootY - y) * 2f));
                    }
                    break;
                case "maehne" when t.Zustand != TierZustand.Zurueck && t.Offen > 0.2f && r.BootX < t.X:
                    zx = MathF.Min(zx, t.X - Regeln.MaehneBreite - w.BootRadius - 0.6f);
                    break;
                case "staatsqualle" when r.BootX < t.X + 1f && t.X - r.BootX < 5f:
                {
                    var (_, ganzUnten) = r.StaatsKette(t);
                    var luecke = t.Riss > 0 ? t.RissY : r.StaatsLuecke(t);
                    var offen = t.Riss > 0 ? w.StaatsLuecke * 1.3f : w.StaatsLuecke;
                    zy = MathF.Max(luecke, ganzUnten + w.MindestHoehe);
                    if (MathF.Abs(r.BootY - luecke) > offen - 0.45f && r.BootX < t.X)
                    {
                        zx = MathF.Min(zx, t.X - 0.45f - w.BootRadius - 0.8f);
                    }
                    greif = greif && r.AmBruch is not null && MathF.Abs(r.BootX - t.X) > 1.6f;
                    break;
                }
            }
        }
        return (zx, zy, echo, greif);
    }

    /// <summary>Versunkene Stadt: was man dort tut (Spiegel drehen, Siegel aufschallen, eine Saeulenreihe mit einer Mine umlegen).</summary>
    private (float X, float Y, bool Echolot, bool Greifarm) Stadt(Regeln r, (float X, float Y, bool Echolot, bool Greifarm) z)
    {
        var a = r.Abschnitt;
        var w = r.Werte;
        var eilig = r.Brueche.Any(b => !b.Geflickt && !b.Vorbei && b.Zusehen && b.Meter > r.Signal && b.Meter - r.Signal < 7f && !r.AlleSteinwaechter.Any(s => !s.Los && MathF.Abs(s.X - b.Meter) < 1.6f));
        if (r.AmBruch is not null || r.Boss is { Haelt: true })
        {
            return z;
        }
        if (r.Saeulen.FirstOrDefault(s => s.Minenziel && s.X < r.Rechts - 1f && s.X > r.BootX) is { } erste && !eilig && wirft)
        {
            var (sx, sy) = r.SaeulenZiel(erste);
            if (r.AmArm is not null)
            {
                return (sx - 9f, sy + 1.5f, false, Weit(sx, sy, r) < w.WurfWeite - 1.5f && Druecken());
            }
            var mine = r.Minen.Where(m => m is { Zustand: MinenZustand.Treibt, Zuender: 0 } && m.X > r.Signal && m.X < sx - 2f).MinBy(m => Weit(m.X, m.Y, r));
            if (mine is not null)
            {
                return (mine.X - 2.2f, mine.Y - 0.3f, false, Weit(mine.X, mine.Y, r) < w.GreifWeite + 0.2f && Druecken());
            }
        }
        if (r.AmArm is not null)
        {
            // kommt bald eine Saeulenreihe, hebt er die Mine dafuer auf
            return a.Vorkommen.Any(v => v is { Art: "saeule", Sorte: "reihe" } && v.Meter > r.BootX && v.Meter < r.BootX + 32f) ? z with { Greifarm = false } : z;
        }
        if (mitEcholot && r.AlleSteinwaechter.Where(s => !s.Los && s.X > r.Signal && s.X < r.Rechts - 2f).MinBy(s => s.X) is { } kleiner && !eilig)
        {
            return (kleiner.X - 4.5f, a.KabelHoehe(kleiner.X) + 2.8f, r.BootX < kleiner.X - 2f, false);
        }
        if (mitEcholot && r.AlleSpiegel.Where(s => !s.Gedreht && s.X > r.Signal + 1f && s.X < r.Rechts - 3f).MinBy(s => s.X) is { } spiegel && !eilig)
        {
            var (rx, ry) = r.SpiegelRing(spiegel);
            return (rx - 0.35f, ry + 2.2f, false, Weit(rx - 0.35f, ry + 1.45f, r) < w.GreifWeite - 0.6f && r.NaechsterBruch() is null && Druecken());
        }
        return z;
    }

    /// <summary>Versunkene Stadt: Saeulen, Tore, Kugeln und Wasserstoesse, dort nicht greifen.</summary>
    private static (float X, float Y, bool Echolot, bool Greifarm) StadtAusweichen(Regeln r, (float X, float Y, bool Echolot, bool Greifarm) z)
    {
        var (zx, zy, echo, greif) = z;
        var a = r.Abschnitt;
        var w = r.Werte;
        foreach (var s in r.Saeulen.Where(s => !s.Fern && s.Zustand is SaeulenZustand.Warnt or SaeulenZustand.Faellt))
        {
            // eine Reihe wird umflogen (oben ist Platz), eine einzelne auch, wenn es seitlich nicht reicht
            var rand = w.BootRadius + 0.8f;
            var (von, bis) = s.Reihe.Count > 0 ? (s.X - rand, s.Reihe[^1].X + w.SaeuleHoch + rand) : (s.X - w.SaeuleHoch - rand, s.X + rand);
            var bald = s.Zustand == SaeulenZustand.Faellt || s.Uhr > (s.Reihe.Count > 0 ? w.ReiheWarnung : w.SaeuleWarnung) - 1.4f;
            if (!bald || ((r.BootX < von || r.BootX > bis) && (zx < von || zx > bis)))
            {
                continue;
            }
            greif = false;
            if (von > r.Links + 2f && r.BootX - von < 5.5f)
            {
                zx = MathF.Min(zx, von - 0.4f);
            }
            else
            {
                zy = MathF.Max(zy, MathF.Min(r.Decke, a.KabelHoehe(s.X) + w.SaeuleHoch + w.BootRadius + 1f));
            }
        }
        foreach (var t in r.Tore.Where(t => !t.Fern && (MathF.Abs(t.X - r.BootX) < 4.5f || (t.X - r.BootX) * (t.X - zx) < 0)))
        {
            // durch die freie Haelfte, und nur, wenn die Platte noch lange genug steht
            var (unten, oben) = r.TorPlatte(t);
            var halb = w.TorUmlauf / 2f;
            var rest = halb - w.TorFaehrt - (t.Takt % halb);
            var untenFrei = t.Oben > 0.5f;
            var ziel = untenFrei ? a.KabelHoehe(t.X) + w.MindestHoehe + 0.7f : MathF.Min(r.Decke - 0.2f, oben + w.BootRadius + 1.2f);
            var durch = (untenFrei ? r.BootY < unten - w.BootRadius - 0.1f : r.BootY > oben + w.BootRadius + 0.1f) && !t.Faehrt && rest > 0.9f;
            var seite = r.BootX < t.X ? -1f : 1f;
            var rand = Regeln.TorDick + w.BootRadius + 1f;
            if (MathF.Abs(r.BootX - t.X) < rand - 0.3f && !t.Faehrt && rest > 0.2f)
            {
                // schon darin: durchfahren
                (zy, greif) = (ziel, false);
                continue;
            }
            if ((zx - t.X) * seite < rand)
            {
                greif = false;
                (zx, zy) = durch ? (t.X - (seite * (rand + 0.8f)), ziel) : (t.X + (seite * (rand + 0.3f)), ziel);
            }
        }
        foreach (var k in r.Kugeln.Where(k => !k.Fern && ((k.Zustand == KugelZustand.Poltert && k.Uhr > w.KugelPoltert - 1f && k.X - r.BootX is < 7f and > -2f) || (k.Zustand == KugelZustand.Rollt && k.X - r.BootX is < 8f and > -2.4f))))
        {
            (zy, greif) = (MathF.Max(zy, a.KabelHoehe(r.BootX) + (2f * w.KugelRadius) + w.KugelSprung + w.BootRadius + 0.9f), false);
        }
        foreach (var g in r.Gesichter.Where(g => !g.Fern && (g.Warnt || g.An)))
        {
            var weit = (r.BootX - g.X) * (g.Rechts ? 1f : -1f);
            var y = a.KabelHoehe(g.X) + g.Hoehe;
            var frei = Regeln.StossHalb + w.BootRadius + 0.6f;
            if (weit > -1.5f && weit < w.GesichtWeite + 0.5f && MathF.Abs(zy - y) < frei)
            {
                var unten = y - frei > a.KabelHoehe(r.BootX) + w.MindestHoehe;
                zy = unten && (r.BootY < y || y + frei > r.Decke) ? y - frei : y + frei;
                greif = greif && zy < y;
            }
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
