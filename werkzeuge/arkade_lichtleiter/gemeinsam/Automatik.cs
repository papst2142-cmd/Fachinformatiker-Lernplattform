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
        return Ausweichen(r, z);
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
        if (r.Boss is { Sorte: "krake", Zustand: BossZustand.Kampf, Schlag: > 0 } krake && krake.Schlag < w.SchlagWarnung + 0.3f && MathF.Abs(krake.SchlagX - zx) < 2.8f)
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
