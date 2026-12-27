using Godot;

namespace Lernplattform.GodotSpiel.Arkade.SideScroller;

/// <summary>
/// Der grosse Waechter (Abschnitt 40, Plan SS-22 Abschnitt 3): Rumpf mit Helm, zwei Arme aus starren Steingliedern (Ellbogen gerechnet), Faeuste, Siegel, Risse und
/// der dunkle Stein in seiner Brust. Er haelt das Kabel und schlaegt zu; am Ende ist er friedlich und legt die Haende schuetzend um das Kabel.
/// </summary>
public sealed partial class Meereswelt
{
    private const float WaechterGross = 1.12f, WaechterZ = -3.4f, OberarmLang = 3.1f, UnterarmLang = 2.9f;
    internal const float FaustGross = 1.25f;

    /// <summary>So tief sitzt der dunkle Stein in der Brust; gezogen kommt er nach vorn.</summary>
    private const float KernZ = -1.6f;

    /// <summary>Tiefe des dunklen Steins in diesem Bild (der Greifarm reicht bis dorthin).</summary>
    private float KernTiefe { get; set; } = KernZ;

    private Vector3 _waechterLinks, _waechterRechts;
    private float _waechterDreh, _waechterSinkt;
    private bool _waechterDa;

    private void WaechterZeigen(Regeln r, Boss b)
    {
        var dt = Mathf.Clamp((float)GetProcessDeltaTime(), 0f, 0.1f);
        var friedlich = b.Zustand == BossZustand.Besiegt;
        var benommen = b.Stufe == 3 && !friedlich;
        var kommt = b.Zustand == BossZustand.Kommt ? 1f - Mathf.SmoothStep(0f, 1f, Mathf.Min(1f, b.Uhr / 2f)) : 0f;
        var linksHaelt = b.Arme.Count > 1 && !b.Arme[1].Los && !friedlich;
        var rechtsHaelt = b.Arme.Count > 0 && !b.Arme[0].Los && !friedlich;
        // die freie Hand schlaegt: haelt die linke das Kabel, dreht er sich und schlaegt mit der rechten
        var rechteSchlaegt = linksHaelt && b.Schlag > 0;
        var linkeSchlaegt = !linksHaelt && b.Schlag > 0 && !friedlich && !benommen;

        // ---------- Koerper ----------
        var weich = 1f - Mathf.Exp(-dt * 5f);
        var drehen = friedlich ? -0.3f : rechteSchlaegt ? -0.85f : linksHaelt ? -0.55f : -0.42f;
        var sinken = friedlich ? 0.7f : benommen ? 0.5f : 0f;
        if (!_waechterDa)
        {
            (_waechterDreh, _waechterSinkt) = (drehen, sinken);
        }
        _waechterDreh = Mathf.Lerp(_waechterDreh, drehen, weich);
        _waechterSinkt = Mathf.Lerp(_waechterSinkt, sinken, weich);
        var zuckt = b.Zuckt < 1f && !friedlich ? 1f - b.Zuckt : 0f;
        var nickt = friedlich ? 0.12f : benommen ? 0.1f + (0.03f * Mathf.Sin(_zeit * 1.9f)) : 0.02f;
        var ort = new Vector3(b.X + (Mathf.Sin(_zeit * 39f) * 0.12f * zuckt), b.Y - 0.6f - _waechterSinkt - (9f * kommt), WaechterZ);
        var dreh = new Basis(Vector3.Up, _waechterDreh) * new Basis(Vector3.Right, nickt) * new Basis(Vector3.Back, Mathf.Sin(_zeit * (benommen ? 1.7f : 0.6f)) * (benommen ? 0.04f : 0.012f));
        var koerper = new Transform3D(dreh.Scaled(Vector3.One * WaechterGross), ort);
        _scharen["w_koerper"].Dazu(koerper, Colors.White);
        // Risse und Stein liegen in den Regeln fest; der Rumpf traegt sie mit, wenn er sich bewegt
        var ruhig = new Transform3D(new Basis(Vector3.Up, -0.42f).Scaled(Vector3.One * WaechterGross), new Vector3(b.X, b.Y - 0.6f, WaechterZ)).AffineInverse();
        Vector3 AmRumpf(float x, float y, float z) => koerper * (ruhig * new Vector3(x, y, z));
        if (kommt > 0.02f)
        {
            Staub(new Vector3(b.X, b.Y, -1.2f), 26, 3.6f, 2.4f, 0.5f);
        }

        // ---------- Augen: im Kampf orange (Gefahr), benommen matt, am Ende tuerkis wie das Signal ----------
        var wach = benommen ? (b.Benommen < 4f && Mathf.PosMod(_zeit, 0.4f) < 0.2f ? 1f : 0.3f) : 1f;
        foreach (var s in new[] { -1f, 1f })
        {
            var auge = koerper * new Vector3(s * 0.42f, 7.3f, 1.02f);
            _scharen["blase"].Dazu(new Transform3D(dreh.Scaled(new Vector3(0.24f, 0.13f, 0.1f)), auge), friedlich ? new Color(0.62f, 0.97f, 1f, 1f) : new Color(1f * wach, 0.5f * wach, 0.12f * wach, wach));
            Licht(auge + new Vector3(0, 0, 0.35f), friedlich ? Signallicht : Glutfarbe, 2f, (friedlich ? 0.5f : 0.7f) * wach, ohneKern: true);
        }

        // ---------- Arme ----------
        var schulterL = koerper * new Vector3(-2.75f, 5.1f, 0.1f);
        var schulterR = koerper * new Vector3(2.75f, 5.1f, 0.1f);
        var atmet = 0.15f * Mathf.Sin(_zeit * 1.2f);
        // Handgelenk und Richtung der Faust: Ruhe, halten, schlagen, haengen, schuetzen
        var zielL = friedlich ? Schuetzt(b.X - 3.7f) : benommen ? new Vector3(b.X - 4.3f, b.Y + 1.5f, -1.9f) : linksHaelt ? Haelt(b.Arme[1].X) : new Vector3(b.X - 4.8f, b.Y + 3.6f + atmet - (6f * kommt), -1.2f);
        var zielR = friedlich ? Schuetzt(b.X + 2.6f) : benommen ? new Vector3(b.X + 4f, b.Y + 1.5f, -2.3f) : rechtsHaelt ? Haelt(b.Arme[0].X) : new Vector3(b.X + 4f, b.Y + 3.8f - atmet - (6f * kommt), -1.6f);
        if (!_waechterDa)
        {
            (_waechterLinks, _waechterRechts, _waechterDa) = (zielL, zielR, true);
        }
        if (linkeSchlaegt || rechteSchlaegt)
        {
            var (faust, genau) = Schlagfaust(r, b, linkeSchlaegt ? _waechterLinks : _waechterRechts, dt);
            (zielL, zielR) = linkeSchlaegt ? (faust, zielR) : (zielL, faust);
            if (genau)
            {
                (_waechterLinks, _waechterRechts) = linkeSchlaegt ? (faust, _waechterRechts) : (_waechterLinks, faust);
            }
        }
        _waechterLinks = _waechterLinks.Lerp(zielL, 1f - Mathf.Exp(-dt * 6f));
        _waechterRechts = _waechterRechts.Lerp(zielR, 1f - Mathf.Exp(-dt * 6f));
        ArmZeigen(schulterL, _waechterLinks, -1f, linksHaelt, linkeSchlaegt, friedlich || benommen);
        ArmZeigen(schulterR, _waechterRechts, 1f, rechtsHaelt, rechteSchlaegt, friedlich || benommen);

        Vector3 Haelt(float x) => new(x - 0.05f, _abschnitt.KabelHoehe(x) + 1.55f, -0.15f);
        Vector3 Schuetzt(float x) => new(x, _abschnitt.KabelHoehe(x) + 0.25f, -1.3f);

        void ArmZeigen(Vector3 schulter, Vector3 hand, float seite, bool haelt, bool schlaegt, bool offen)
        {
            var ell = Ellbogen(schulter, hand, new Vector3(seite, schlaegt ? 0.5f : -0.1f, haelt ? 0.1f : 0.5f));
            if (haelt)
            {
                // der Unterarm steht fast senkrecht ueber dem Kabel: dort sitzt das Siegel, wo die Regeln es treffen
                ell = ell.Lerp(new Vector3(hand.X + (seite * 0.55f), hand.Y + 2.6f, hand.Z - 0.9f), 0.75f);
            }
            Glied(schulter, ell, 1.75f);
            Glied(ell, hand, 1.6f);
            if (offen)
            {
                var wie = friedlich
                    ? new Transform3D(new Basis(Vector3.Up, Mathf.Pi / 2).Scaled(Vector3.One * 1.4f), new Vector3(hand.X, hand.Y - 0.23f, hand.Z + 0.85f))
                    : new Transform3D(new Basis(Vector3.Up, 0.5f) * new Basis(Vector3.Back, 0.9f) * Basis.FromScale(Vector3.One * 1.2f), hand + new Vector3(0, -0.4f, 0.2f));
                _scharen["w_hand"].Dazu(wie, Colors.White);
                return;
            }
            _scharen["w_faust"].Dazu(Laengs(ell, hand, hand, FaustGross), Colors.White);
            if (haelt && kommt < 0.3f)
            {
                var arm = seite < 0 ? b.Arme[1] : b.Arme[0];
                var hoch = _abschnitt.KabelHoehe(arm.X) + Regeln.ArmZielHoehe(b);
                var sitzt = ell.Lerp(hand, Mathf.Clamp((ell.Y - hoch) / Mathf.Max(0.1f, ell.Y - hand.Y), 0.2f, 0.95f));
                var puls = 1.62f + (0.05f * Mathf.Sin(_zeit * (4f + (4f * arm.Treffer))));
                _scharen["w_siegel"].Dazu(Laengs(ell, hand, sitzt, puls), Colors.White);
                Licht(sitzt + new Vector3(0, 0, 1.3f), Warngelb, 3f, 0.4f + (0.12f * Mathf.Sin(_zeit * 5f)), ohneKern: true);
            }
        }

        // ---------- Risse im Panzer (Minenziel) ----------
        for (var i = 0; i < Regeln.PanzerRisse.Length && b.Stufe >= 2; i++)
        {
            var leuchtet = b.RissImPanzer && i == b.AugenTreffer;
            if (!leuchtet && i >= b.AugenTreffer && !benommen && !friedlich)
            {
                continue;
            }
            var (x, y) = Regeln.PanzerRisse[i];
            var o = AmRumpf(b.X + x, b.Y + y, i == 1 ? -0.95f : -1.7f);
            _scharen["riss"].Dazu(new Transform3D(dreh * new Basis(Vector3.Back, 0.5f - (0.45f * i)) * Basis.FromScale(Vector3.One * 0.85f), o), leuchtet ? new Color(0.88f, 0.97f, 1f, 1f) : new Color(0.3f, 0.36f, 0.36f, 0.1f));
            if (leuchtet)
            {
                Licht(o + new Vector3(0, 0, 0.6f), Eislicht, 3.2f + (0.4f * Mathf.Sin(_zeit * 8f)), 0.7f);
            }
        }

        // ---------- der dunkle Stein ----------
        var (fx, fy) = r.KernFassung(b);
        var loch = AmRumpf(fx, fy, KernZ);
        if (benommen)
        {
            var raus = Mathf.Clamp(b.KernWeg / 2.2f, 0f, 1f);
            var kern = loch.Lerp(new Vector3(b.KernX, b.KernY, 0.3f), Mathf.Clamp(b.KernWeg * 2f, 0f, 1f));
            KernTiefe = kern.Z = Mathf.Lerp(loch.Z + 0.25f, 0.3f, raus);
            _scharen["w_kern"].Dazu(new Transform3D(new Basis(Vector3.Up, -0.4f).Scaled(Vector3.One * (1.15f + (0.05f * Mathf.Sin(_zeit * 6f)))), kern), Colors.White);
            Licht(kern + new Vector3(-0.1f, -0.3f, 0.9f), Warngelb, 2.6f, 0.4f, ohneKern: true);
            Licht(loch + new Vector3(0, 0, 0.3f), Eislicht, 2f + (2f * raus), 0.35f + (0.4f * raus));
            for (var i = 0; i < 14 && r.AmKern; i++)
            {
                var t = Mathf.PosMod((_zeit * 1.1f) + (i * 0.37f), 1f);
                _scharen["funke"].Dazu(new Transform3D(new Basis(Vector3.Back, i).Scaled(Vector3.One * 0.14f * (1 - t)), loch + new Vector3(-t * 1.6f, Mathf.Sin(i * 2.1f) * t * 1.6f, 0.8f)), Colors.White);
            }
        }
        else if (friedlich)
        {
            // der Stein sinkt neben dem Kabel in den Sand, in der Brust leuchtet es tuerkis
            var boden = _kabel.Boden(b.KernX, 1.4f) + 0.3f;
            var y = Mathf.Max(boden, b.KernY - (2.4f * b.Uhr * b.Uhr));
            _scharen["w_kern"].Dazu(new Transform3D(new Basis(Vector3.Back, Mathf.Min(1.2f, b.Uhr)) * Basis.FromScale(Vector3.One * 1.1f), new Vector3(b.KernX, y, Mathf.Lerp(0.3f, 1.4f, Mathf.Min(1f, b.Uhr)))), new Color(0.6f, 0.6f, 0.6f, 0f));
            Licht(loch + new Vector3(0, 0, 0.4f), Signallicht, 3.4f, 0.75f * Mathf.Min(1f, b.Uhr));
        }
        else
        {
            _scharen["w_kern"].Dazu(new Transform3D(dreh.Scaled(Vector3.One * 0.95f), loch), new Color(0.6f, 0.6f, 0.6f, 0.1f));
        }
    }

    /// <summary>
    /// Handgelenk der schlagenden Faust: hoch ueber die Stelle, dort zittert sie und glueht rot, am Ende der Warnung saust sie genau auf den Schlag der Regeln herab und
    /// bleibt kurz liegen. <c>Genau</c> = nicht weich nachfuehren.
    /// </summary>
    private (Vector3 Ort, bool Genau) Schlagfaust(Regeln r, Boss b, Vector3 jetzt, float dt)
    {
        const float Saust = 0.16f;
        var warnung = r.Werte.SchlagWarnung;
        var boden = _abschnitt.KabelHoehe(b.SchlagX);
        var unten = new Vector3(b.SchlagX, boden + 1.7f, -0.35f);
        var oben = new Vector3(b.SchlagX + 0.3f, boden + 7.2f, -0.6f);
        if (b.Schlag < warnung)
        {
            var nah = b.Schlag / warnung;
            Schattenfleck(b.SchlagX, 0.9f + (0.35f * nah), 0.45f + (0.55f * nah));
            Licht(jetzt + new Vector3(0, 0.2f, 1.4f), Warnrot, 4f, 0.45f + (0.35f * Mathf.Sin(_zeit * 14f)));
        }
        if (b.Schlag < warnung - Saust)
        {
            return (oben + new Vector3(0, Mathf.Sin(_zeit * 24f) * 0.08f, 0), false);
        }
        if (b.Schlag < warnung)
        {
            var t = (b.Schlag - warnung + Saust) / Saust;
            return (jetzt.Lerp(unten, Mathf.Clamp(t * t, dt * 4f, 1f)), true);
        }
        if (b.Schlag < warnung + 0.4f)
        {
            Staub(new Vector3(b.SchlagX, boden, 0.3f), 14, 2f, 1.6f, 0.34f);
        }
        return (unten, true);
    }

    /// <summary>Ellbogen zwischen Schulter und Hand (zwei feste Laengen, bei weitem Griff leicht gestreckt), gebeugt zur Seite <paramref name="pol"/>.</summary>
    internal static Vector3 Ellbogen(Vector3 schulter, Vector3 hand, Vector3 pol)
    {
        var weg = hand - schulter;
        var d = Mathf.Max(0.5f, weg.Length());
        var mehr = Mathf.Max(1f, d / (0.985f * (OberarmLang + UnterarmLang)));
        var (oben, unten) = (OberarmLang * mehr, UnterarmLang * mehr);
        var vor = weg / d;
        var a = Mathf.Clamp(((oben * oben) - (unten * unten) + (d * d)) / (2f * d), 0f, oben);
        var quer = (pol - (vor * pol.Dot(vor))).Normalized();
        return schulter + (vor * a) + (quer * Mathf.Sqrt(Mathf.Max(0f, (oben * oben) - (a * a))));
    }

    private void Glied(Vector3 a, Vector3 b, float dick) => _scharen["w_glied"].Dazu(GliedOrt(a, b, dick), Colors.White);

    /// <summary>Ein Armglied von <paramref name="a"/> nach <paramref name="b"/> (auch im Schlussbild an der Kueste).</summary>
    internal static Transform3D GliedOrt(Vector3 a, Vector3 b, float dick)
    {
        var x = b - a;
        var y = Quer(x) * dick;
        return new Transform3D(new Basis(x, y, x.Normalized().Cross(y)), a);
    }

    /// <summary>Eine Richtung quer zu <paramref name="x"/>, moeglichst in der Bildebene.</summary>
    private static Vector3 Quer(Vector3 x) => Vector3.Back.Cross(x) is var q && q.LengthSquared() > 1e-4f ? q.Normalized() : Vector3.Up;

    /// <summary>Stueck an <paramref name="ort"/>, dessen x-Achse von <paramref name="a"/> nach <paramref name="b"/> zeigt.</summary>
    internal static Transform3D Laengs(Vector3 a, Vector3 b, Vector3 ort, float gross)
    {
        var x = (b - a).Normalized();
        var y = Quer(x);
        return new Transform3D(new Basis(x, y, x.Cross(y)).Scaled(Vector3.One * gross), ort);
    }
}
