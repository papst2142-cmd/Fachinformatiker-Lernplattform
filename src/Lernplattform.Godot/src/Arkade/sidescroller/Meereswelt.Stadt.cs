using Godot;

namespace Lernplattform.GodotSpiel.Arkade.SideScroller;

/// <summary>
/// Bild der versunkenen Stadt (Abschnitte 31 bis 40, Weisung ARK-88, Plan SS-22): kippende Saeulen, Steintore, Steinkugeln, Bronzespiegel, Steingesichter,
/// kleine Steinwaechter, Bodenplatten ueber verdeckten Bruechen, drei Tiere und der grosse Waechter. Alles liegt in Scharen wie sonst auch.
/// Farbregel: Tuerkis = Strom, Gelb = Schallziel, gelber Griffring = greifen, Orange/Rot = Gefahr, Weiss-Hellblau leuchtend = Minenziel.
/// </summary>
public sealed partial class Meereswelt
{
    private static readonly Color Sonnenlicht = Color.FromHtml("#ffe6a0"), Steinfarbe = new(1.0f, 0.85f, 0.62f), Staubfarbe = new(0.78f, 0.7f, 0.52f);

    /// <summary>So weit hinten steht, was nur zum Anschauen da ist (Gefahr zeigt sich zuerst harmlos).</summary>
    private const float FernZ = -9f;

    /// <summary>Hoehe der Saeule im Modell.</summary>
    private const float SaeuleModell = 6.4f;

    /// <summary>Oberste Stufe der Treppe (Modell <c>st_treppe</c>): so hoch, und so weit hinter ihrer Mitte.</summary>
    private const float TreppeHoch = 2.4f, TreppeOben = 2.7f, TreppeVorn = 3f, TreppeZ = -9.5f;

    /// <summary>Jede Steinkugel kommt eine Treppe herab: wo die Kulisse keine hat, wird eine gestellt.</summary>
    private void TreppenStellen()
    {
        foreach (var v in _abschnitt.Vorkommen.Where(v => v.Art == "kugel" && !_abschnitt.Kulisse.Stuecke.Any(s => s.Modell == "st_treppe" && Mathf.Abs(s.Meter - v.Meter) < 3.6f)))
        {
            if (!_kulisse.TryGetValue("st_treppe", out var liste))
            {
                liste = _kulisse["st_treppe"] = [];
            }
            liste.Add((new Transform3D(Basis.Identity, new Vector3(v.Meter, _kabel.Boden(v.Meter, TreppeZ) - 0.35f, TreppeZ)), Colors.White));
        }
    }

    // ---------- Licht der Stadt ----------

    /// <summary>Bei Tag Sonnenstrahlen von der Oberflaeche, bei Nacht Leuchtalgen an den Ruinen; beides in der Schar der Lichter, ohne eigenen Aufruf.</summary>
    private void StadtLicht(float mitte, float oben)
    {
        if (_abschnitt.Nacht)
        {
            for (var i = 0; i < 9; i++)
            {
                var x = mitte - 24f + Mathf.PosMod((i * 5.9f) - (mitte * 0.1f), 48f);
                Licht(new Vector3(x, _kabel.Boden(x, -10f) + 1.2f + (i % 3 * 1.6f), -9f - (i % 3 * 2f)), Color.FromHtml(i % 2 == 0 ? "#3fb8a0" : "#5a8fd8"), 3.6f, 0.16f + (0.05f * Mathf.Sin(_zeit + i)), ohneKern: true);
            }
            return;
        }
        for (var i = 0; i < 7; i++)
        {
            var x = mitte - 26f + Mathf.PosMod((i * 7.7f) - (mitte * 0.35f), 52f);
            var vor = new Vector3(-0.34f - (0.05f * Mathf.Sin(i * 2f)), -1f, 0).Normalized();
            var lang = 27f + (3f * Mathf.Sin(i * 1.7f));
            var staerke = 0.3f + (0.09f * Mathf.Sin((_zeit * 0.6f) + (i * 1.9f)));
            Kegel(new Vector3(x + 8f, oben + 11f, -7f - (i % 4 * 3f)), vor, lang, 4.5f + (i % 3 * 1.4f), Color.FromHtml("#ffedb0"), staerke);
        }
    }

    /// <summary>Lichtkegel ab <paramref name="von"/> in Richtung <paramref name="vor"/>, am Ende <paramref name="breit"/> Meter breit.</summary>
    private void Kegel(Vector3 von, Vector3 vor, float lang, float breit, Color farbe, float staerke) =>
        _scharen["licht"].Dazu(new Transform3D(new Basis(vor * lang, Vector3.Back.Cross(vor).Normalized() * breit, Vector3.Back), von + (vor * lang / 2)), new Color(farbe, staerke), new Color(1, 0, 0, 0));

    /// <summary>Gleichmaessiger Lichtstrahl: zwei Kegel gegeneinander.</summary>
    private void Strahl(Vector3 von, Vector3 bis, float breit, Color farbe, float staerke)
    {
        var weg = bis - von;
        Kegel(von, weg.Normalized(), weg.Length() * 1.15f, breit, farbe, staerke);
        Kegel(bis, -weg.Normalized(), weg.Length() * 1.15f, breit, farbe, staerke);
    }

    // ---------- Gefahren ----------

    private void StadtZeigen(Regeln r)
    {
        foreach (var s in r.Saeulen.Where(s => Mathf.Abs(s.X - Mitte(r)) < _halb + 9f))
        {
            SaeuleZeigen(r, s);
        }
        foreach (var t in r.Tore.Where(t => Mathf.Abs(t.X - Mitte(r)) < _halb + 6f))
        {
            TorZeigen(r, t);
        }
        foreach (var k in r.Kugeln.Where(k => Mathf.Abs(k.X - Mitte(r)) < _halb + 5f))
        {
            KugelZeigen(r, k);
        }
        foreach (var s in r.AlleSpiegel.Where(s => Mathf.Abs(s.X - Mitte(r)) < _halb + 13f))
        {
            SpiegelZeigen(r, s);
        }
        foreach (var g in r.Gesichter.Where(g => Mathf.Abs(g.X - Mitte(r)) < _halb + 5f))
        {
            GesichtZeigen(r, g);
        }
        foreach (var s in r.AlleSteinwaechter.Where(s => Sichtbar(r, s.X)))
        {
            SteinwaechterZeigen(r, s);
        }
    }

    /// <summary>Staub, der vom Boden aufsteigt und verweht.</summary>
    private void Staub(Vector3 ort, int zahl, float breit, float hoch, float gross)
    {
        for (var i = 0; i < zahl; i++)
        {
            var t = Mathf.PosMod((_zeit * 0.9f) + (i * 0.137f), 1f);
            var w = i * 2.4f;
            _scharen["blase"].Dazu(new Transform3D(Basis.FromScale(Vector3.One * gross * (0.4f + t)), ort + new Vector3(Mathf.Cos(w) * breit * (0.4f + t), 0.1f + (t * hoch), Mathf.Sin(w) * 0.8f)), new Color(Staubfarbe, 1f - t));
        }
    }

    /// <summary>Saeule: Staub und Schatten am Grund warnen, dann kippt sie auf das Kabel und rollt dahinter; von einer Mine getroffen faellt sie nach hinten.</summary>
    private void SaeuleZeigen(Regeln r, Saeule s)
    {
        const float Steht = -1.6f, Schlaegt = -0.45f;
        // eine ganze Reihe rollt verschieden weit weg, damit die Saeulen nebeneinander liegen und nicht ineinander stecken
        var liegt = -2.1f - (s.Platz * 1.15f);
        var hinten = s.Fern ? FernZ + 1.6f : 0f;
        var gross = r.Werte.SaeuleHoch / SaeuleModell;
        var kippt = s.Neigung / (Mathf.Pi / 2f);
        var rollt = s.Zustand == SaeulenZustand.Liegt ? Mathf.SmoothStep(0f, 1f, Mathf.Min(1f, s.Uhr / 0.7f)) : 0f;
        var nachHinten = s.Zustand == SaeulenZustand.NachHinten;
        var z = hinten + (nachHinten ? Steht : Mathf.Lerp(Mathf.Lerp(Steht, Schlaegt, kippt), liegt, rollt));
        var ruck = s.Zustand == SaeulenZustand.Warnt ? Mathf.Sin(_zeit * 43f) * 0.012f : 0f;
        // liegend folgt sie dem Hang und liegt mit halber Dicke auf dem Sand
        var boden = _kabel.Boden(s.X, z);
        var hang = Mathf.Atan2(_kabel.Boden(s.X + (s.Richtung * r.Werte.SaeuleHoch), z) - boden, r.Werte.SaeuleHoch) * s.Richtung;
        var fuss = new Vector3(s.X, boden - 0.1f + (0.85f * gross * kippt), z);
        // nach hinten faellt jede ein wenig anders schraeg, damit man im Liegen den Schaft sieht und nicht nur die Fussplatte
        var steil = Mathf.Atan2(_kabel.Boden(s.X, z - r.Werte.SaeuleHoch) - boden, r.Werte.SaeuleHoch);
        var dreh = nachHinten ? new Basis(Vector3.Up, kippt * (-0.95f + (s.Platz % 2 * 0.35f) - (s.Platz * 0.06f))) * new Basis(Vector3.Right, -s.Neigung + (steil * kippt * kippt)) : new Basis(Vector3.Back, (-s.Richtung * s.Neigung) + ruck + (hang * kippt * kippt));
        // liegend dreht sie sich beim Wegrollen um ihre eigene Achse
        dreh *= new Basis(Vector3.Up, rollt * 2.2f);
        SpielSchar("st_faellt").Dazu(new Transform3D(dreh.Scaled(Vector3.One * gross), fuss), Colors.White);
        if (s.Zustand is SaeulenZustand.Warnt or SaeulenZustand.Faellt || (nachHinten && s.Uhr is > 0f and < 1.4f))
        {
            Staub(fuss, 12, 1.2f, 1.1f, 0.24f);
        }
        if (s.Zustand == SaeulenZustand.Liegt && s.Uhr < 1f)
        {
            for (var i = 0; i < 4; i++)
            {
                var x = s.X + (s.Richtung * (1f + (i * 1.4f)));
                Staub(new Vector3(x, _kabel.Boden(x, z), z + 0.6f), 4, 0.8f, 1.2f, 0.26f * (1f - s.Uhr));
            }
        }
        // der Schatten liegt schon dort, wo sie aufschlaegt; in einer Reihe zeigen ihn alle, sobald die erste grollt
        var warnt = s.Zustand is SaeulenZustand.Warnt or SaeulenZustand.Faellt || (s.Zustand == SaeulenZustand.Steht && s.Reihe.Any(k => k.Zustand is SaeulenZustand.Warnt or SaeulenZustand.Faellt));
        if (warnt && !s.Fern)
        {
            var mitte = s.X + (s.Richtung * r.Werte.SaeuleHoch * 0.52f);
            var staerke = s.Zustand switch { SaeulenZustand.Faellt => 0.75f + (0.25f * kippt), SaeulenZustand.Warnt => 0.75f * Mathf.Min(1f, s.Uhr / 0.6f), _ => 0.45f };
            var steigt = Mathf.Atan((_kabel.Boden(mitte + 2f, 0.4f) - _kabel.Boden(mitte - 2f, 0.4f)) / 4f);
            _scharen["schatten"].Dazu(new Transform3D(new Basis(Vector3.Back, steigt).Scaled(new Vector3(r.Werte.SaeuleHoch / 2.6f * 1.25f, 1f, 1.05f)), new Vector3(mitte, _kabel.Boden(mitte, 0.4f) + 0.12f, 0.4f)), new Color(1, 1, 1, staerke));
        }
        if (s.Minenziel && s.X > r.Signal && !s.Fern)
        {
            // weiss-hellblau leuchtender Riss: hierhin mit der Mine
            var (x, y) = r.SaeulenZiel(s);
            _scharen["riss"].Dazu(new Transform3D(new Basis(Vector3.Back, 0.3f).Scaled(Vector3.One * 0.7f), new Vector3(x, y, Steht + 0.62f)), new Color(0.88f, 0.97f, 1f, 1f));
            Licht(new Vector3(x, y, -0.6f), Eislicht, 2.6f + (0.3f * Mathf.Sin(_zeit * 6f)), 0.55f);
        }
    }

    /// <summary>Steintor: die Platte faehrt in ihrem Rahmen; kurz vorher rieselt Staub aus der Rille.</summary>
    private void TorZeigen(Regeln r, Steintor t)
    {
        var z = t.Fern ? FernZ : 0f;
        var boden = _abschnitt.KabelHoehe(t.X);
        _scharen["st_tor"].Dazu(new Transform3D(Basis.Identity, new Vector3(t.X, boden - 0.8f, z)), Colors.White);
        var (unten, oben) = r.TorPlatte(t);
        var ruck = t.Warnt ? Mathf.Sin(_zeit * 47f) * 0.025f : 0f;
        _scharen["st_torplatte"].Dazu(new Transform3D(Basis.FromScale(new Vector3(1f, r.Werte.TorPlatte / 4.2f, 1f)), new Vector3(t.X + ruck, unten, z)), Colors.White);
        if (!t.Warnt && !t.Faehrt)
        {
            return;
        }
        for (var i = 0; i < 18; i++)
        {
            // Staub rieselt aus der Rille und von der Platte
            var a = Mathf.PosMod((_zeit * 0.8f) + (i * 0.231f), 1f);
            var seite = i % 2 == 0 ? -1f : 1f;
            _scharen["blase"].Dazu(new Transform3D(Basis.FromScale(Vector3.One * (0.07f + (0.1f * a))), new Vector3(t.X + (seite * (0.75f + (0.2f * Mathf.Sin(i * 3f)))), oben - 0.3f - (a * 3f), z + 0.2f + (Mathf.Sin(i * 1.7f) * 0.9f))), new Color(Staubfarbe, 1.1f - a));
        }
        if (t.Oben < 0.4f)
        {
            Staub(new Vector3(t.X, boden - 0.1f, z + 0.5f), 10, 1.4f, 0.9f, 0.2f);
        }
    }

    /// <summary>Steinkugel: liegt oben auf der Treppe, poltert Stufe fuer Stufe herab nach vorn und huepft dann ueber das Kabel.</summary>
    private void KugelZeigen(Regeln r, Steinkugel k)
    {
        if (k.Zustand == KugelZustand.Weg && !k.Fern)
        {
            return;
        }
        var radius = r.Werte.KugelRadius;
        var oben = new Vector3(k.Meter, _kabel.Boden(k.Meter, TreppeZ) - 0.35f + TreppeHoch + radius, TreppeZ - TreppeOben);
        var ort = oben;
        var dreh = Basis.Identity;
        if (k.Zustand == KugelZustand.Rollt)
        {
            ort = new Vector3(k.X, _abschnitt.KabelHoehe(k.X) + k.Hoch, 0);
            dreh = new Basis(Vector3.Back, (k.Meter - k.X) / radius);
            Schattenfleck(k.X, 0.8f, 1f - Mathf.Clamp((k.Hoch - radius) / 3f, 0f, 0.6f));
            if (k.Hoch < radius + 0.35f)
            {
                Staub(new Vector3(k.X + 0.4f, _abschnitt.KabelHoehe(k.X), 0.5f), 8, 1.1f, 0.8f, 0.2f);
            }
        }
        else if (k.Zustand != KugelZustand.Liegt)
        {
            var t = k.Zustand == KugelZustand.Weg ? 1f : Mathf.Min(1f, k.Uhr / r.Werte.KugelPoltert);
            var ende = k.Fern ? TreppeZ + TreppeVorn + 1.5f : 0f;
            var z = Mathf.Lerp(oben.Z, ende, t * t * (1.6f - (0.6f * t)));
            // Hoehe der Stufe unter ihr, vor der Treppe der Boden; auf jeder Stufe ein kleiner Sprung
            var hinab = Mathf.Clamp((TreppeZ + TreppeVorn - z) / (TreppeVorn + TreppeOben), 0f, 1f);
            var stufe = hinab * TreppeHoch;
            var sprung = t < 1f ? Mathf.Abs(Mathf.Sin(t * Mathf.Pi * 6f)) * 0.35f : 0f;
            ort = new Vector3(k.Meter, _kabel.Boden(k.Meter, z) - (0.35f * hinab) + stufe + radius + sprung, z);
            dreh = new Basis(Vector3.Right, (z - oben.Z) / radius);
            if (k.Zustand == KugelZustand.Poltert)
            {
                Staub(ort + (Vector3.Down * radius), 8, 1.2f, 0.7f, 0.22f);
            }
        }
        _scharen["st_kugel"].Dazu(new Transform3D(dreh.Scaled(Vector3.One * (radius / 1.05f)), ort), Colors.White);
    }

    private void Schattenfleck(float x, float gross, float staerke) =>
        _scharen["schatten"].Dazu(new Transform3D(Basis.FromScale(Vector3.One * gross), new Vector3(x, _abschnitt.KabelHoehe(x) + 0.05f, 0.4f)), new Color(1, 1, 1, staerke));

    /// <summary>Bronzespiegel: ein Lichtstrahl faellt immer auf ihn; am gelben Ring gedreht, wirft er ihn auf das Kabel rechts von sich.</summary>
    private void SpiegelZeigen(Regeln r, Spiegel s)
    {
        const float Z = -1.4f;
        var t = s.Gedreht ? Mathf.SmoothStep(0f, 1f, Mathf.Min(1f, s.Uhr / 0.8f)) : 0f;
        var fuss = new Vector3(s.X, _kabel.Boden(s.X, Z) - 0.05f, Z);
        _scharen["st_spiegel"].Dazu(new Transform3D(new Basis(Vector3.Up, Mathf.Lerp(-0.75f, 0.45f, t)).Scaled(Vector3.One * 1.15f), fuss), Colors.White);
        var blank = fuss + new Vector3(0.1f, 2.45f, 0.3f);
        Strahl(new Vector3(s.X - 5.5f, _abschnitt.Grund(s.X) - _abschnitt.Tiefer + 13.5f, -2.5f), blank, 2.2f, Sonnenlicht, 0.3f + (0.3f * t));
        Licht(blank + new Vector3(0, 0, 0.3f), Sonnenlicht, 2f + (1.4f * t), 0.35f + (0.45f * t));
        if (!s.Gedreht)
        {
            return;
        }
        // schwenkt von oben auf das Kabel, dort liegt das Licht in ganzer Breite
        var (von, bis) = r.SpiegelLicht(s);
        for (var i = 0; i < 3; i++)
        {
            var x = Mathf.Lerp(von + 1.2f, bis - 1.2f, i / 2f);
            var ziel = new Vector3(x, _abschnitt.KabelHoehe(x) + 0.1f, 0.3f);
            Strahl(blank, (blank + new Vector3(5f + i, 5f, 0)).Lerp(ziel, t), 2.4f, Sonnenlicht, 0.42f);
        }
        for (var x = von + 0.8f; x < bis && s.Leuchtet; x += 1.8f)
        {
            Licht(new Vector3(x, _abschnitt.KabelHoehe(x) + 0.2f, 0.9f), Sonnenlicht, 3.4f, 0.24f, ohneKern: true);
        }
    }

    /// <summary>Steingesicht: die Augen gluehen orange auf, dann schiesst ein breiter Wasserstoss aus dem Maul.</summary>
    private void GesichtZeigen(Regeln r, Steingesicht g)
    {
        var z = g.Fern ? FernZ : -1.7f;
        var y = _abschnitt.KabelHoehe(g.X) + g.Hoehe;
        var seite = g.Rechts ? 1f : -1f;
        var dreh = new Basis(Vector3.Up, g.Rechts ? Mathf.Pi - 0.6f : 0.6f);
        var kopf = new Transform3D(dreh.Scaled(Vector3.One * 1.15f), new Vector3(g.X, y, z));
        _scharen["st_gesicht"].Dazu(kopf, Colors.White);
        var glut = g.An ? 1f : g.Warnt ? 0.6f + (0.4f * Mathf.Sin(_zeit * 16f)) : 0f;
        if (glut > 0f)
        {
            foreach (var s in new[] { -1f, 1f })
            {
                var auge = kopf * new Vector3(-0.26f, 0.56f, s * 0.36f);
                _scharen["blase"].Dazu(new Transform3D(Basis.FromScale(Vector3.One * 0.13f), auge), new Color(Warnorange, Warnorange.A * glut));
                Licht(auge + new Vector3(0, 0, 0.4f), Warnorange, 1.5f, 0.6f * glut, ohneKern: true);
            }
        }
        var maul = kopf * new Vector3(-0.3f, -0.05f, 0);
        if (g.Warnt)
        {
            // ein paar Blasen quellen schon heraus
            for (var i = 0; i < 6; i++)
            {
                var t = Mathf.PosMod((_zeit * 1.4f) + (i * 0.17f), 1f);
                _scharen["blase"].Dazu(new Transform3D(Basis.FromScale(Vector3.One * (0.06f + (0.08f * t))), maul + new Vector3(seite * t * 0.9f, t * 0.5f, 0.3f)), Colors.White);
            }
        }
        if (!g.An)
        {
            return;
        }
        for (var i = 0; i < 46; i++)
        {
            var t = Mathf.PosMod((_zeit * 1.9f) + (i * 0.6180f), 1f);
            var h = Mathf.PosMod(i * 0.7549f, 1f) * 2f - 1f;
            var weit = t * r.Werte.GesichtWeite;
            var ort = new Vector3(maul.X + (seite * weit), y + (h * Regeln.StossHalb * Mathf.Min(1f, 0.3f + (t * 1.4f))), Mathf.Lerp(maul.Z, z + 1.7f, Mathf.Min(1f, t * 2.5f)) + (Mathf.Sin(i * 2.7f) * 0.5f));
            var dick = i % 3 == 0 ? Vector3.One * (0.1f + (0.16f * t)) : new Vector3(0.75f, 0.05f, 0.05f);
            _scharen["blase"].Dazu(new Transform3D(Basis.FromScale(dick * (1f - (0.5f * t))), ort), new Color(0.8f, 0.94f, 1f, 1.2f));
        }
    }

    /// <summary>Kleiner Steinwaechter: haelt das Kabel fest, sein gelbes Siegel ist das Schallziel; ist es zersprungen, faellt er in sich zusammen.</summary>
    private void SteinwaechterZeigen(Regeln r, Steinwaechter s)
    {
        const float Dauer = 1.3f;
        var ort = AmKabel(s.X);
        if (s.Los)
        {
            if (s.Zerfaellt >= Dauer)
            {
                return;
            }
            var t = s.Zerfaellt / Dauer;
            _scharen["st_waechter"].Dazu(new Transform3D(new Basis(Vector3.Right, -0.9f * t * t).Scaled(Vector3.One * (1f - (0.25f * t))), ort.Origin + new Vector3(0, -2.6f * t * t, -1.2f * t)), Colors.White);
            Staub(ort.Origin + new Vector3(0, 0, -0.4f), 12, 1.5f, 1.4f, 0.3f * (1f - t));
            return;
        }
        var ruck = Mathf.Sin((_zeit * 2.3f) + s.X) * 0.02f;
        _scharen["st_waechter"].Dazu(new Transform3D(new Basis(Vector3.Back, ruck), ort.Origin), Colors.White);
        var (x, y) = r.SiegelOrt(s);
        var gross = 1.12f + (0.04f * Mathf.Sin(_zeit * (4f + (6f * s.Treffer))));
        // wie ein Guertel um die Brust, die Scheibe zur Kamera
        _scharen["w_siegel"].Dazu(new Transform3D(new Basis(Vector3.Up, Vector3.Left, Vector3.Back).Scaled(Vector3.One * gross), new Vector3(x, y, -1.05f)), Colors.White);
        Licht(new Vector3(x, y, 0.1f), Warngelb, 2.6f, 0.35f + (0.1f * Mathf.Sin(_zeit * 5f)), ohneKern: true);
        foreach (var seite in new[] { -1f, 1f })
        {
            _scharen["blase"].Dazu(new Transform3D(Basis.FromScale(Vector3.One * 0.07f), ort.Origin + new Vector3(seite * 0.17f, 2.42f, -0.36f)), Warnorange);
        }
    }

    /// <summary>Drei Mosaikplatten liegen ueber einem verdeckten Bruch; aus den Fugen schimmert es tuerkis. Gefunden klappen sie zur Seite und nach hinten weg.</summary>
    private void PlattenZeigen(float m, float auf)
    {
        var y = _abschnitt.KabelHoehe(m);
        var weg = Mathf.SmoothStep(0f, 1f, auf);
        for (var i = -1; i <= 1; i++)
        {
            var zu = new Vector3(m + (i * 1.12f), y + 0.42f, 0.35f);
            var ab = i == 0 ? new Vector3(m + 0.1f, _kabel.Boden(m, -1.9f) + 0.35f, -1.9f) : new Vector3(m + (i * 2.35f), _kabel.Boden(m + (i * 2.35f), 0.9f) + 0.12f, 0.9f);
            var bogen = Mathf.Sin(weg * Mathf.Pi) * 0.7f;
            var dreh = new Basis(Vector3.Up, (0.05f * i) + (0.3f * i * weg)) * new Basis(Vector3.Back, -i * 0.35f * weg) * new Basis(Vector3.Right, Mathf.Lerp(0.62f, i == 0 ? 1.1f : 0.4f, weg));
            _scharen["st_platte"].Dazu(new Transform3D(dreh, zu.Lerp(ab, weg) + (Vector3.Up * bogen)), Colors.White);
        }
        if (weg < 0.9f)
        {
            foreach (var s in new[] { -0.56f, 0.56f })
            {
                Licht(new Vector3(m + s, y + 0.45f, 1f), Signallicht, 1.3f, (0.3f + (0.18f * Mathf.Sin((_zeit * 2.2f) + m))) * (1f - weg), ohneKern: true);
            }
        }
    }

    // ---------- Tiere ----------

    /// <summary>Krebs im Tongefaess: erst liegt da nur ein Gefaess, das zu wackeln beginnt; dann laeuft er damit dem Boot nach.</summary>
    private void KrebsZeigen(Regeln r, Tier t)
    {
        const float Z = 1.0f, Gross = 1.15f;
        var y = _kabel.Boden(t.X, Z) - 0.04f;
        if (t.Zustand is TierZustand.Lauert or TierZustand.Warnt)
        {
            var wackelt = t.Zustand == TierZustand.Warnt ? Mathf.Sin(_zeit * 26f) * 0.13f : 0f;
            Tier("g_krebshaus", t.X, y + Mathf.Abs(wackelt * 0.4f), Z, wackelt, Gross, gespiegelt: r.BootX > t.X);
            if (t.Zustand == TierZustand.Warnt)
            {
                Warnlicht(t.X + (r.BootX > t.X ? 1f : -1f), y + 0.95f, Z + 0.2f, t.Uhr, 0.12f);
            }
            return;
        }
        var rechts = t.Zustand == TierZustand.Weg || r.BootX + 0.8f > t.X;
        Tier("g_krebs", t.X, y + (0.05f * Mathf.Abs(Mathf.Sin(_zeit * 15f))), Z, Mathf.Sin(_zeit * 15f) * 0.05f, Gross, gespiegelt: rechts);
        if (t.Zustand == TierZustand.Greift && t.Graben < r.Werte.KrebsSchneidet && t.Graben > r.Werte.KrebsSchneidet - 1f)
        {
            // gleich schneidet er: die Schere blitzt orange
            Warnlicht(t.X + (rechts ? 1.4f : -1.4f), y + 0.7f, Z + 0.4f, t.Uhr);
        }
    }

    private void FeuerfischZeigen(Tier t) =>
        Tier("g_feuerfisch", t.X, t.Y, 0.3f, Mathf.Sin((_zeit * 0.9f) + t.Meter) * 0.09f, Regeln.FeuerfischRadius, gespiegelt: t.Zustand == TierZustand.Weg);

    /// <summary>Rochen: im Sand sieht man nur Ruecken und Augen; Sand wirbelt auf, dann steigt er mit schlagenden Fluegeln schraeg nach links auf.</summary>
    private void RochenZeigen(Tier t)
    {
        const float Gross = 1.2f;
        if (t.Zustand is TierZustand.Lauert or TierZustand.Warnt)
        {
            const float Z = 1.1f;
            var y = _kabel.Boden(t.X, Z);
            var bebt = t.Zustand == TierZustand.Warnt ? Mathf.Sin(_zeit * 31f) * 0.03f : 0f;
            _scharen["g_rochen"].Dazu(new Transform3D(new Basis(Vector3.Right, 0.2f) * Basis.FromScale(new Vector3(Gross, Gross * 0.75f, Gross)), new Vector3(t.X, y - 0.05f + bebt, Z)), Colors.White);
            if (t.Zustand == TierZustand.Warnt)
            {
                Staub(new Vector3(t.X, y, Z), 16, 1.7f, 1.3f, 0.22f);
                Warnlicht(t.X - 0.85f, y + 0.4f, Z + 0.4f, t.Uhr, 0.12f);
            }
            return;
        }
        // Ruecken zur Kamera geneigt, damit man die ganze Scheibe sieht
        // die Fluegel heben und senken sich (nie ganz flach, sonst wuerden die Flaechen nach innen klappen)
        var schlag = 1.2f + (1f * Mathf.Sin(_zeit * 6f));
        var dreh = new Basis(Vector3.Back, -0.55f) * new Basis(Vector3.Right, 0.95f) * Basis.FromScale(new Vector3(Gross, Gross * schlag, Gross));
        _scharen["g_rochen"].Dazu(new Transform3D(dreh, new Vector3(t.X, t.Y, 0.3f)), Colors.White);
        if (t.Uhr < 0.8f && t.Zustand == TierZustand.Greift)
        {
            Staub(new Vector3(t.Meter, _abschnitt.KabelHoehe(t.Meter), 0.8f), 14, 1.6f, 1.2f, 0.24f * (1f - t.Uhr));
        }
    }
}
