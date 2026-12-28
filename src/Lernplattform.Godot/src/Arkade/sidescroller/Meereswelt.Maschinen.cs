using Godot;

namespace Lernplattform.GodotSpiel.Arkade.SideScroller;

/// <summary>Licht des Abschnitts und alles, was erst ab dem Leuchtgarten vorkommt: Dampf, Bohrer, Stroemung und das Knaeuel.</summary>
public sealed partial class Meereswelt
{
    private static readonly string[] Leuchtfarben = ["#ff5ec4", "#3fe0ff", "#58f0a8", "#b07cff"];
    private static readonly Color Warnrot = Color.FromHtml("#ff3b2e"), Warnorange = new(1.15f, 0.42f, 0.12f, 1.8f);

    private Godot.Environment _umgebung = null!;
    private DirectionalLight3D _mond = null!;
    private int _helligkeit;
    /// <summary>Farbe des Wassers ohne Tinte (Hintergrund und Nebel).</summary>
    private Color _wasserFarbe;

    /// <summary>Vom Spieler gewaehlt: 0 = wie gedacht, 1 = heller, 2 = viel heller (Tablet bei Tageslicht).</summary>
    public int Helligkeit
    {
        get => _helligkeit;
        set
        {
            _helligkeit = value;
            if (_umgebung is not null)
            {
                Beleuchten();
            }
        }
    }

    private void Beleuchten()
    {
        var (raum, mond, grund, kabel) = _abschnitt.Licht switch
        {
            "tag" => (0.7f, 0.7f, 0f, 0f),
            "nacht" => (0.36f, 0.16f, _niedrig ? 0.46f : 0.34f, 0.3f),
            _ => (0.13f, 0.05f, _niedrig ? 0.4f : 0.3f, 0.13f),
        };
        var mehr = _helligkeit * (_abschnitt.Nacht ? 1f : 0.3f);
        _umgebung.AmbientLightEnergy = raum + (0.24f * mehr);
        _wasserFarbe = Wasser.Lightened(0.09f * mehr);
        _umgebung.BackgroundColor = _umgebung.FogLightColor = _wasserFarbe;
        _grundStoff.SetShaderParameter("wasser", new Vector3(_wasserFarbe.R, _wasserFarbe.G, _wasserFarbe.B));
        _mond.LightEnergy = mond + (0.12f * mehr);
        _spielStoff.SetShaderParameter("grundlicht", grund + (0.12f * mehr));
        _gemeinsamStoff.SetShaderParameter("grundlicht", grund + (0.12f * mehr));
        _armStoff.SetShaderParameter("grundlicht", grund + (0.12f * mehr));
        _kabelStoff.SetShaderParameter("grundlicht", kabel + (0.12f * mehr));
    }

    // ---------- Tiefsee ----------

    /// <summary>In der Tiefsee sind Stoerer nur im Schein von Lampe, Schallring oder geflicktem Kabel ganz zu sehen, sonst ein Schatten.</summary>
    private Color Hell(Regeln r, float x, float y)
    {
        if (!_abschnitt.Tiefsee)
        {
            return Colors.White;
        }
        var lampe = r.Lahm > 0 ? 0f : 1f - Mathf.SmoothStep(3f, 5.5f, Mathf.Abs(x - r.LampenMeter));
        var ring = r.Ringe.Select(g => 1f - Mathf.SmoothStep(1.5f, 4.5f, new Vector2(g.X - x, g.Y - y).Length())).DefaultIfEmpty(0f).Max();
        var kabel = 1f - Mathf.SmoothStep(0f, 4f, x - r.Signal);
        var h = Mathf.Lerp(0.34f + (0.2f * _helligkeit), 1f, Mathf.Max(lampe, Mathf.Max(ring, kabel)));
        return new Color(Mathf.Min(1f, h), Mathf.Min(1f, h), Mathf.Min(1f, h));
    }

    /// <summary>Das geflickte Kabel hinter dem Signal beleuchtet den Boden.</summary>
    private void KabelLicht(Regeln r)
    {
        for (var x = r.Signal - 1.5f; x > Mitte(r) - _halb - 4f; x -= 4.5f)
        {
            Licht(new Vector3(x, _abschnitt.KabelHoehe(x) + 0.3f, 1.1f), Signallicht, 8.5f, 0.2f, ohneKern: true);
        }
        foreach (var ring in r.Ringe)
        {
            Licht(new Vector3(ring.X, ring.Y, -0.5f), Signallicht, 5f, 0.3f, ohneKern: true);
        }
    }

    // ---------- Dampf ----------

    private void VentileZeigen(Regeln r)
    {
        var schlot = _abschnitt.Kulisse.Ventil is "schlot" or "spalte";
        var dampf = schlot ? new Color(1.1f, 0.66f, 0.36f, 0.9f) : new Color(0.86f, 0.95f, 1f, 0.8f);
        foreach (var v in r.Ventile.Where(v => Sichtbar(r, v.Meter)))
        {
            var fuss = new Vector3(v.Meter, _abschnitt.KabelHoehe(v.Meter), -0.9f);
            var ruck = v.Warnt ? Mathf.Sin(_zeit * 55f) * 0.03f : 0f;
            _scharen[_abschnitt.Kulisse.Ventil].Dazu(new Transform3D(new Basis(Vector3.Back, ruck), fuss), Colors.White);
            if (v.Warnt)
            {
                Licht(fuss + new Vector3(0, 1.6f, 0.7f), Warnrot, 3.4f, 0.35f + (0.4f * Mathf.Abs(Mathf.Sin(_zeit * 13f))));
            }
            // An: volle Saeule, waechst schnell hoch; Warnung: kleine Stoesse; danach verweht der Rest
            var an = v.An ? v.Takt - r.Werte.DampfAus : 0f;
            var hoch = v.An ? Mathf.Min(v.Hoch - 1.5f, an * 16f) : v.Warnt ? 1.3f : 0f;
            var zahl = v.An ? 30 : v.Warnt ? 7 : 0;
            for (var i = 0; i < zahl; i++)
            {
                var t = Mathf.PosMod((_zeit * (v.An ? 1.5f : 2.2f)) + (i / (float)zahl), 1f);
                var s = Mathf.PosMod(Mathf.Sin((i * 91.7f) + v.Meter) * 43.7f, 1f);
                var breit = r.Werte.DampfBreite * (0.35f + (0.75f * t));
                var gross = (v.An ? 0.3f + (0.42f * t) : 0.12f + (0.14f * t)) * (0.75f + (0.5f * s));
                _scharen["blase"].Dazu(new Transform3D(new Basis(Vector3.Up, i + (_zeit * 2f)).Scaled(Vector3.One * gross), fuss + new Vector3(((s * 2f) - 1f) * breit, 1.5f + (t * hoch), 0.6f + (Mathf.Sin(i * 2.4f) * 0.5f))), dampf);
            }
        }
    }

    // ---------- Bohrer ----------

    private void BohrerZeigen(Regeln r)
    {
        foreach (var b in r.AlleBohrer)
        {
            if (b.Zustand == BohrerZustand.Warnt)
            {
                // hier kommt er gleich: roter Schein am Bildrand und seine Bahn als Punkte
                var blinkt = Mathf.Sin(_zeit * 24f) > -0.2f;
                var rand = Mitte(r) + _halb - 1.2f;
                if (blinkt)
                {
                    Licht(new Vector3(rand, b.Y, 0.8f), Warnrot, 5f, 0.95f);
                    for (var x = rand - 1.4f; x > Mitte(r) - _halb; x -= 1.5f)
                    {
                        _scharen["blase"].Dazu(new Transform3D(Basis.FromScale(Vector3.One * 0.1f), new Vector3(x, b.Y, 0.9f)), Warnorange);
                    }
                }
            }
            else if (b.Zustand == BohrerZustand.Saust)
            {
                // Geroell (Abschnitt 19) rollt den Hang hinab, der Bohrer dreht sich um seine Achse
                var geroell = _abschnitt.Kulisse.Bohrer == "geroell";
                _scharen[_abschnitt.Kulisse.Bohrer].Dazu(new Transform3D(new Basis(geroell ? Vector3.Back : Vector3.Right, _zeit * (geroell ? 9f : 22f)), new Vector3(b.X, b.Y, 0)), Colors.White);
                Licht(new Vector3(b.X + 0.1f, b.Y + 0.4f, 0.8f), Warnrot, 2.4f, 0.8f);
                for (var i = 0; i < 14; i++)
                {
                    var t = Mathf.PosMod((_zeit * 2f) + (i * 0.37f), 1f);
                    _scharen["blase"].Dazu(new Transform3D(Basis.FromScale(Vector3.One * (0.07f + (0.15f * (1 - t)))), new Vector3(b.X + 1.7f + (t * 4.5f), b.Y + (Mathf.Sin(i * 2.7f) * 0.45f), Mathf.Cos(i * 2.7f) * 0.4f)), Colors.White);
                }
            }
        }
    }

    // ---------- Stroemung ----------

    /// <summary>Striche, die mit der Stroemung ziehen; je staerker sie ist, desto laenger. Sie stehen nur dort, wo sie auch drueckt.</summary>
    private void StroemungZeigen(Regeln r)
    {
        const int Striche = 46;
        foreach (var s in r.Stroemungen.Where(s => s.Bis > Mitte(r) - _halb && s.Von < Mitte(r) + _halb))
        {
            if (_abschnitt.Kulisse.Stroemung == "blasen")
            {
                // Gasblasen-Saeulen (Abschnitt 21): steigen vom Grund auf, hellblau ohne Leuchten, so breit wie die Stroemung
                for (var i = 0; i < 60; i++)
                {
                    var a = Mathf.PosMod(Mathf.Sin(i * 57.3f) * 431.7f, 1f);
                    var t = Mathf.PosMod((_zeit * (0.35f + (a * 0.2f))) + a, 1f);
                    var x = s.Von + (Mathf.PosMod(i * 0.618f, 1f) * s.Laenge) + (Mathf.Sin((_zeit * 3f) + i) * 0.12f);
                    var y = _abschnitt.KabelHoehe(x) - 0.5f + (t * 11f);
                    _scharen["blase"].Dazu(new Transform3D(Basis.FromScale(Vector3.One * (0.08f + (0.12f * t))), new Vector3(x, Mathf.Min(y, r.Decke + 0.8f), -0.6f + (a * 1.4f))), new Color(0.72f, 0.88f, 1f, 0.8f));
                }
                continue;
            }
            var kraft = new Vector3(s.KraftX, s.KraftY, 0);
            var dreh = new Basis(Vector3.Back, Mathf.Atan2(s.KraftY, s.KraftX));
            for (var i = 0; i < Striche; i++)
            {
                var a = Mathf.PosMod(Mathf.Sin(i * 57.3f) * 431.7f, 1f);
                var b = Mathf.PosMod(Mathf.Sin(i * 91.1f) * 217.3f, 1f);
                var t = Mathf.PosMod((_zeit * 0.55f) + a, 1f);
                var weg = kraft * ((t - 0.5f) * 2.4f);
                var x = s.Von + (Mathf.PosMod((i / (float)Striche) + (b * 0.1f), 1f) * s.Laenge) + weg.X;
                if (x < s.Von || x > s.Bis)
                {
                    continue;
                }
                var y = _abschnitt.KabelHoehe(x) + 1f + (b * 9f) + weg.Y;
                var dick = Mathf.Sin(t * Mathf.Pi);
                _scharen["blase"].Dazu(new Transform3D(dreh * Basis.FromScale(new Vector3(kraft.Length() * 0.24f, 0.034f, 0.034f) * dick), new Vector3(x, Mathf.Min(y, r.Decke + 0.8f), -1f + (a * 1.8f))), new Color(0.75f, 0.92f, 1f, 1.1f));
            }
        }
    }

    // ---------- Knaeuel ----------

    /// <summary>Schulter und Ruhelage der Klaue je Greifarm, von der Mitte des Knaeuels aus.</summary>
    private static readonly (Vector3 Schulter, Vector3 Ruhe, Vector3 Knoten)[] Arme =
    [
        (new(-0.7f, 1.7f, 0.7f), new(-2.6f, 4.3f, 0.7f), new(0.4f, 1.9f, 2.2f)),
        (new(-1.7f, 0.7f, 0.9f), new(-5.3f, 2.1f, 0.9f), new(-1.9f, 1.3f, 1.9f)),
        (new(-1.7f, -0.6f, 1.0f), new(-4.6f, -0.7f, 1.0f), new(-1.5f, -1.2f, 2.0f)),
    ];

    private void KnaeuelZeigen(Regeln r)
    {
        if (r.Knaeuel is not { Zustand: not KnaeuelZustand.Wartet } k || Mathf.Abs(k.X - Mitte(r)) > _halb + 8f)
        {
            return;
        }
        var boden = _abschnitt.KabelHoehe(k.X);
        var mitte = new Vector3(k.X, boden + r.Werte.KnaeuelMitte, -0.6f);
        var gross = 0.95f + (0.2f * k.Kabel / k.Alle);
        if (k.Zustand == KnaeuelZustand.Zerfallen)
        {
            // sackt zusammen und bleibt als flacher Haufen hinter dem Kabel liegen
            var t = Mathf.SmoothStep(0f, 1f, Mathf.Min(1f, k.Uhr / 1.3f));
            _scharen["knaeuel"].Dazu(new Transform3D(new Basis(Vector3.Back, -0.5f * t).Scaled(new Vector3(gross * (1 + (0.25f * t)), gross * (1 - (0.68f * t)), gross)), mitte.Lerp(new Vector3(k.X + 0.6f, boden + 0.5f, -3.6f), t)), Colors.White.Lerp(new Color(0.55f, 0.55f, 0.6f, 0f), t));
            for (var i = 0; i < 16 && k.Uhr < 2f; i++)
            {
                var w = i * 2.4f;
                var t2 = k.Uhr / 2f;
                _scharen["fels"].Dazu(new Transform3D(new Basis(Vector3.Back, w + (t2 * 6f)).Scaled(Vector3.One * 0.4f * (1 - t2)), mitte + new Vector3(Mathf.Cos(w) * (1.5f + (t2 * 3f)), -2f + (Mathf.Sin(t2 * Mathf.Pi) * (1f + (i % 4 * 0.6f))), Mathf.Sin(w))), Sandbrocken);
            }
            return;
        }
        // rollt hin und her und bebt, wenn es offen liegt
        var bebt = k.Zustand == KnaeuelZustand.Offen ? Mathf.Sin(_zeit * 34f) * 0.02f : 0f;
        _scharen["knaeuel"].Dazu(new Transform3D(new Basis(Vector3.Back, (Mathf.Sin(_zeit * 0.9f) * 0.12f) + bebt).Scaled(Vector3.One * gross), mitte + new Vector3(0, Mathf.Sin(_zeit * 1.8f) * 0.08f, 0)), Colors.White);
        var zielt = k.Greifer.Any(g => g.Zustand == GreiferZustand.Zielt);
        Licht(mitte + (new Vector3(-1.2f, 0.55f, 2.9f) * gross), Warnrot, zielt ? 4.4f : 3f, k.Zustand == KnaeuelZustand.Offen ? 0.25f : 0.8f);
        Licht(mitte + (new Vector3(0.12f, -0.25f, 2.9f) * gross), Warnrot, 2f, k.Zustand == KnaeuelZustand.Offen ? 0.2f : 0.7f);
        foreach (var g in k.Greifer)
        {
            GreiferZeigen(r, g, mitte, gross);
        }
        if (k.Zustand == KnaeuelZustand.Offen)
        {
            EndeZeigen(r, k, mitte);
        }
    }

    private void GreiferZeigen(Regeln r, Greifer g, Vector3 mitte, float gross)
    {
        var (schulter, ruhe, knoten) = Arme[g.Platz];
        var von = mitte + (schulter * gross);
        var ruht = mitte + ruhe + new Vector3(Mathf.Sin((_zeit * 1.1f) + g.Platz) * 0.35f, Mathf.Sin((_zeit * 1.6f) + (g.Platz * 2f)) * 0.3f, 0);
        var ziel = new Vector3(g.ZielX, g.ZielY, 0.4f);
        var verheddert = mitte + (knoten * gross);
        var w = r.Werte;
        var spitze = g.Zustand switch
        {
            // holt aus: zieht sich zurueck und zittert, sobald der Punkt feststeht
            GreiferZustand.Zielt => ruht.Lerp(von + ((von - ziel).Normalized() * -1.6f) + (Vector3.Up * 0.8f), Mathf.Min(1f, g.Uhr * 2.5f)) + (g.Fest ? Vector3.Up * Mathf.Sin(_zeit * 50f) * 0.06f : Vector3.Zero),
            GreiferZustand.Stoesst => (von + ((von - ziel).Normalized() * -1.6f) + (Vector3.Up * 0.8f)).Lerp(ziel, Mathf.Min(1f, g.Uhr / w.GreiferStoesst)),
            GreiferZustand.Zurueck => ziel.Lerp(ruht, Mathf.SmoothStep(0f, 1f, Mathf.Min(1f, g.Uhr / w.GreiferZurueck))),
            GreiferZustand.Verheddert => ziel.Lerp(verheddert, Mathf.SmoothStep(0f, 1f, Mathf.Min(1f, g.Uhr / 0.6f))),
            _ => ruht,
        };
        // Ellenbogen: zwei gleich lange Glieder, das Gelenk zeigt nach oben (unten beim untersten Arm nach vorn)
        var strecke = spitze - von;
        var lang = Mathf.Max(5.6f, strecke.Length() * 1.04f) / 2;
        var hoch = Mathf.Sqrt(Mathf.Max(0.02f, (lang * lang) - (strecke.LengthSquared() / 4)));
        var quer = Vector3.Back.Cross(strecke.Normalized()).Normalized();
        quer = quer.Y < 0 ? -quer : quer;
        if (g.Zustand == GreiferZustand.Verheddert && g.Uhr > 0.3f)
        {
            // um das Knaeuel gewickelt statt weit hinausragend
            hoch = Mathf.Min(hoch, 1.5f);
        }
        var gelenk = von + (strecke / 2) + (quer * hoch);
        Glied(von, gelenk);
        Glied(gelenk, spitze);
        foreach (var kugel in new[] { von, gelenk })
        {
            // dunkle Gelenkkugel, ohne eigenes Leuchten
            _scharen["blase"].Dazu(new Transform3D(Basis.FromScale(Vector3.One * 0.42f), kugel), new Color(0.3f, 0.34f, 0.4f, 0f));
        }
        var vor = (spitze - gelenk).Normalized();
        _scharen["klaue"].Dazu(new Transform3D(Richtung(vor) * Basis.FromScale(Vector3.One * (g.Zustand == GreiferZustand.Zielt ? 1.15f : 1f)), spitze), Colors.White);
        if (g.Zustand is GreiferZustand.Zielt or GreiferZustand.Stoesst)
        {
            // dorthin greift er; steht der Punkt fest, wird der Kreis enger und heller
            var radius = w.GreiferRadius + (g.Fest || g.Zustand == GreiferZustand.Stoesst ? 0.15f : 0.55f + (0.15f * Mathf.Sin(_zeit * 9f)));
            for (var i = 0; i < 22; i++)
            {
                var a = (i * Mathf.Tau / 22) - (_zeit * 1.5f);
                _scharen["blase"].Dazu(new Transform3D(Basis.FromScale(Vector3.One * (g.Zustand == GreiferZustand.Zielt && !g.Fest ? 0.075f : 0.13f)), new Vector3(g.ZielX + (Mathf.Cos(a) * radius), g.ZielY + (Mathf.Sin(a) * radius), 1.1f)), Warnorange);
            }
        }

        void Glied(Vector3 a, Vector3 b)
        {
            var d = b - a;
            _scharen["greifer"].Dazu(new Transform3D(Richtung(d.Normalized()) * Basis.FromScale(new Vector3(1, d.Length(), 1)), a), Colors.White);
        }
    }

    /// <summary>Dreht +y in eine Richtung.</summary>
    private static Basis Richtung(Vector3 hoch)
    {
        var quer = hoch.Cross(Vector3.Back).Normalized();
        return new Basis(quer, hoch, quer.Cross(hoch));
    }

    /// <summary>Das lose, leuchtende Kabelende; beim Ziehen strafft es sich zum Greifarm des Bootes.</summary>
    private void EndeZeigen(Regeln r, Knaeuel k, Vector3 mitte)
    {
        const int Perlen = 13;
        var (x, y) = r.EndeOrt(k);
        var zieht = k.Fortschritt * 1.2f;
        var ende = new Vector3(x - zieht, y + (r.AmEnde ? 0 : Mathf.Sin(_zeit * 2.2f) * 0.18f), 0.5f);
        var anfang = mitte + new Vector3(-1.3f, 0.2f, 1.6f);
        var gelb = new Color(1.1f, 0.82f, 0.2f, 1.9f);
        for (var i = 0; i < Perlen; i++)
        {
            var t = i / (Perlen - 1f);
            var haengt = Mathf.Sin(t * Mathf.Pi) * -0.7f * (1 - (r.AmEnde ? 0.8f : 0f));
            _scharen["blase"].Dazu(new Transform3D(Basis.FromScale(Vector3.One * (i == Perlen - 1 ? 0.34f : 0.21f)), anfang.Lerp(ende, t) + new Vector3(0, haengt, 0)), gelb);
        }
        // blinkt schneller, wenn es gleich wieder verschwindet
        var rest = r.Werte.KnaeuelOffen - k.Uhr;
        Licht(ende + (Vector3.Back * 0.6f), Color.FromHtml("#ffd34a"), 4.6f, 0.55f + (0.35f * Mathf.Sin(_zeit * (rest < 2f ? 22f : 7f))));
    }
}
