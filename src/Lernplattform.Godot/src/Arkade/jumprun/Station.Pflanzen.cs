using Godot;

namespace Lernplattform.GodotSpiel.Arkade.Jumprun;

/// <summary>
/// Alle Pflanzen und Felsen von „Neustart“, je Art genau eine Stelle: kommt spaeter ein fertiges Pflanzenpaket dazu, wird nur der Rumpf der Methode
/// getauscht (Weisung ARK-8). Blaetter sind flache Streifen mit wenigen Dreiecken und landen wie alles Feste in den Netzen der Station.
/// </summary>
internal sealed partial class Station
{
    /// <summary>Glimmt von selbst, mit und ohne Strom (Pilze, Blueten).</summary>
    private const int Glimmen = -5;

    /// <summary>Das Moos haengt vor den Rohren und Klappen des Bodenschnitts (<see cref="Schnitt"/>, vorderste Stelle 2,24).</summary>
    private const float VornMoos = 2.28f;

    private static readonly Color Laub = new("37802f"), Tief = new("1f5530"), Jung = new("6a9c2c"), Holz = new("7a5a3c"), Erde = new("4a3526"), Stein = new("6f7d78"), Rosa = new("e0609a"), Pilzrot = new("c9503c");

    /// <summary>Sammelt die Blaetter einer Pflanze zu einem Netz.</summary>
    private sealed class Blattwerk
    {
        private readonly List<Vector3> _orte = [], _normalen = [];

        /// <summary>Ein Blatt von <paramref name="fuss"/> aus: erst breiter, dann spitz, unter seinem Gewicht gebogen.</summary>
        public void Blatt(Vector3 fuss, Vector3 weg, float breit, float haengt, int teile = 3)
        {
            var quer = new Vector3(-weg.Y, weg.X, 0).Normalized() * breit;
            Vector3 Mitte(float t) => fuss + (weg * t) - new Vector3(0, haengt * t * t, 0);
            // der Rand ist leicht gewellt
            static float Breite(float t) => Math.Max(0, 0.35f + (1.3f * t) - (1.65f * t * t)) * (1 + (0.07f * MathF.Sin(t * 26)));
            var stufen = teile * 2;
            foreach (var seite in new[] { -1f, 1 })
            {
                // laengs der Mitte gefaltet: jede Haelfte faengt das Licht anders
                var n = (new Vector3(0, 0.75f, 0.6f) + (quer.Normalized() * seite * 0.75f)).Normalized();
                for (var i = 0; i < stufen; i++)
                {
                    var (a, b) = (i / (float)stufen, (i + 1) / (float)stufen);
                    var (ma, mb, vor) = (Mitte(a), Mitte(b), new Vector3(0, 0, 0.02f));
                    var (ra, rb) = (ma + (quer * seite * Breite(a)) + vor, mb + (quer * seite * Breite(b)) + vor);
                    Dreieck(ma, ra, rb, n);
                    Dreieck(ma, rb, mb, n);
                }
            }
        }

        public void Dreieck(Vector3 a, Vector3 b, Vector3 c, Vector3? normale = null)
        {
            if ((c - a).Cross(b - a).Z < 0)
            {
                (b, c) = (c, b);
            }
            _orte.AddRange([a, b, c]);
            // nach oben geneigt: so faengt das Laub das Licht der Lampen
            var n = normale ?? ((c - a).Cross(b - a).Normalized() + new Vector3(0, 0.9f, 0.4f)).Normalized();
            _normalen.AddRange([n, n, n]);
        }

        public Godot.Collections.Array Fertig()
        {
            var a = new Godot.Collections.Array();
            a.Resize((int)Mesh.ArrayType.Max);
            a.Eintragen(Mesh.ArrayType.Vertex, _orte.ToArray());
            a.Eintragen(Mesh.ArrayType.Normal, _normalen.ToArray());
            a.Eintragen(Mesh.ArrayType.TexUV, Array.Empty<Vector2>());
            a.Eintragen(Mesh.ArrayType.Index, Enumerable.Range(0, _orte.Count).ToArray());
            return a;
        }
    }

    private void Laubwerk(float x, Blattwerk b, Color farbe, int schicht = -1) => Stelle(x).Dazu(b.Fertig(), Transform3D.Identity, schicht, farbe with { A = _klar }, _lampe, _grund);

    private static Vector3 Strahl(float grad, float lang, float vor = 0) => new(MathF.Sin(Mathf.DegToRad(grad)) * lang, MathF.Cos(Mathf.DegToRad(grad)) * lang, vor);

    /// <summary>Farn: gefiederte Wedel, die sich nach außen biegen.</summary>
    private void Farn(float x, float y, float z, float gross)
    {
        var (hell, dunkel) = (new Blattwerk(), new Blattwerk());
        for (var i = 0; i < 7; i++)
        {
            var weg = Strahl(-72 + (24 * i) + (10 * (Wuerfel(x, i) - 0.5f)), gross * (0.85f + (0.3f * Wuerfel(x, i + 20))), 0.15f * (i % 3));
            var b = i % 2 == 0 ? hell : dunkel;
            var (fuss, haengt) = (new Vector3(x, y, z + (0.05f * (i % 3))), gross * 0.45f * (Math.Abs(i - 3) / 3f));
            b.Blatt(fuss, weg, 0.035f * gross, haengt, 2);
            var quer = new Vector3(-weg.Y, weg.X, 0).Normalized();
            for (var f = 1; f <= 12; f++)
            {
                var t = 0.12f + (f * 0.07f);
                var ort = fuss + (weg * t) - new Vector3(0, haengt * t * t, 0);
                var lang = gross * 0.24f * (1.1f - t);
                foreach (var s in new[] { -1, 1 })
                {
                    var spitze = ort + (quer * s * lang) + (weg.Normalized() * lang * 0.5f);
                    b.Dreieck(ort, ort + (weg.Normalized() * gross * 0.1f), spitze);
                }
            }
        }
        Laubwerk(x, dunkel, Tief);
        Laubwerk(x, hell, Laub);
    }

    /// <summary>Pilz mit rundem Hut und glimmenden Punkten.</summary>
    private void Pilz(float x, float y, float z, float hoch, float radius, Color farbe)
    {
        Form(new CylinderMesh { TopRadius = radius * 0.2f, BottomRadius = radius * 0.3f, Height = hoch, RadialSegments = 9, Rings = 1, CapBottom = false, CapTop = false }, new(Basis.Identity, new(x, y + (hoch / 2), z)), new("d9cdb4"));
        Form(new CylinderMesh { TopRadius = radius * 0.95f, BottomRadius = radius * 0.3f, Height = radius * 0.22f, RadialSegments = 14, Rings = 1, CapTop = false, CapBottom = false }, new(Basis.Identity, new(x, y + hoch - (radius * 0.1f), z)), new Color("d9cdb4").Darkened(0.25f));
        Form(new SphereMesh { Radius = radius, Height = radius, IsHemisphere = true, RadialSegments = 16, Rings = 4 }, new(Basis.FromScale(new(1, 0.62f, 1)), new(x, y + hoch, z)), farbe);
        for (var i = 0; i < 5; i++)
        {
            var (w, h) = ((-0.9f + (0.45f * i)) + (0.2f * (Wuerfel(x, i) - 0.5f)), 0.35f + (0.75f * Wuerfel(x, i + 3)));
            var n = new Vector3(MathF.Sin(w) * MathF.Cos(h), MathF.Sin(h) * 0.62f, MathF.Cos(w) * MathF.Cos(h));
            Form(new SphereMesh { Radius = radius * 0.12f, Height = radius * 0.24f, RadialSegments = 6, Rings = 2 }, new(Basis.FromScale(new(1, 0.7f, 0.6f)), new Vector3(x, y + hoch, z) + (n * radius * 0.98f)), new("9ff0d0"), Glimmen);
        }
    }

    /// <summary>Haengende Ranke mit Blaettern, von <paramref name="y"/> nach unten; <paramref name="weht"/> = schraeg im Wind.</summary>
    private void Ranke(float x, float y, float z, float lang, float weht = 0)
    {
        var (stiel, laub) = (new Blattwerk(), new Blattwerk());
        Vector3 P(float t) => new(x + (weht * t * t * lang) + (0.14f * MathF.Sin((t * 7) + x)), y - (t * lang), z);
        var n = Math.Max(3, (int)(lang / 0.42f));
        for (var i = 0; i < n; i++)
        {
            var (a, b, d) = (P(i / (float)n), P((i + 1f) / n), new Vector3(0.025f, 0, 0));
            stiel.Dreieck(a - d, a + d, b + d);
            stiel.Dreieck(a - d, b + d, b - d);
            var s = i % 2 == 0 ? 1 : -1;
            laub.Blatt(b, new Vector3((s * 0.34f) + (weht * 0.3f), -0.16f, 0.05f) * (0.8f + (0.5f * Wuerfel(x, i))), 0.11f, 0.05f, 2);
        }
        Laubwerk(x, stiel, Tief);
        Laubwerk(x, laub, Wuerfel(x, 9) < 0.5f ? Laub : Jung);
    }

    /// <summary>Grasbueschel.</summary>
    private void Gras(float x, float y, float z, float hoch)
    {
        var b = new Blattwerk();
        for (var i = 0; i < 9; i++)
        {
            b.Blatt(new(x + (0.13f * (i - 4)), y, z - 0.1f), Strahl((i - 4) * 9, hoch * (0.4f + (0.45f * Wuerfel(x, i + 30)))), 0.04f, 0.05f, 2);
        }
        for (var i = 0; i < 7; i++)
        {
            b.Blatt(new(x + (0.07f * (i - 3)), y, z), Strahl((i - 3) * 13, hoch * (0.6f + (0.5f * Wuerfel(x, i)))), 0.045f, 0.03f, 2);
        }
        Laubwerk(x, b, Wuerfel(x) < 0.5f ? Laub : Jung);
    }

    /// <summary>Staude mit breiten Blaettern, dazu Fruechte oder Blueten in <paramref name="frucht"/>.</summary>
    private void Staude(float x, float y, float z, float gross, Color? frucht = null)
    {
        var (hell, dunkel) = (new Blattwerk(), new Blattwerk());
        for (var i = 0; i < 11; i++)
        {
            var hoch = Wuerfel(x, i + 40) * gross * 0.55f;
            (i % 3 == 0 ? hell : dunkel).Blatt(new(x + ((Wuerfel(x, i + 60) - 0.5f) * gross * 0.5f), y + hoch, z - 0.1f - (0.03f * i)), Strahl((Wuerfel(x, i + 50) - 0.5f) * 150, gross * (0.5f + (0.3f * Wuerfel(i, x))), 0.1f), gross * 0.13f, gross * 0.15f);
        }
        for (var i = 0; i < 9; i++)
        {
            var hoch = i / 9f * gross * 0.7f;
            (i % 2 == 0 ? hell : dunkel).Blatt(new(x, y + hoch, z + (0.04f * (i % 4))), Strahl((i % 2 == 0 ? 1 : -1) * (75 - (6 * i)), gross * (0.75f - (0.045f * i)), 0.1f), gross * 0.16f, gross * 0.18f);
        }
        Laubwerk(x, dunkel, Tief);
        Laubwerk(x, hell, Laub);
        for (var i = 0; frucht is { } f && i < 4; i++)
        {
            Form(new SphereMesh { Radius = gross * 0.075f, Height = gross * 0.15f, RadialSegments = 7, Rings = 3 }, new(Basis.Identity, new(x + (gross * 0.75f * (Wuerfel(x, i) - 0.5f)), y + (gross * (0.25f + (0.16f * i))), z + 0.2f)), f);
        }
    }

    /// <summary>Bluete auf einem Stiel, die im Dunkeln glimmt.</summary>
    private void Blume(float x, float y, float z, float hoch, Color farbe)
    {
        var (stiel, bluete) = (new Blattwerk(), new Blattwerk());
        var kopf = new Vector3(x, y + hoch, z + 0.05f);
        stiel.Blatt(new(x, y, z), new(0, hoch, 0), 0.03f, 0, 2);
        stiel.Blatt(new(x, y + (hoch * 0.2f), z), Strahl(50, hoch * 0.5f), 0.08f, 0.05f, 2);
        for (var i = 0; i < 6; i++)
        {
            bluete.Blatt(kopf, Strahl(i * 60, hoch * 0.28f, 0.03f), hoch * 0.085f, 0, 2);
        }
        Laubwerk(x, stiel, Laub);
        Laubwerk(x, bluete, farbe, Glimmen);
        Form(new SphereMesh { Radius = hoch * 0.075f, Height = hoch * 0.15f, RadialSegments = 7, Rings = 3 }, new(Basis.Identity, kopf + new Vector3(0, 0, 0.05f)), Gelb);
    }

    /// <summary>Bemooster Fels.</summary>
    private void Fels(float x, float y, float z, float gross)
    {
        var dreh = Basis.FromEuler(new(Wuerfel(x) * 2, Wuerfel(x, 1) * 6, Wuerfel(x, 2)));
        Form(new SphereMesh { Radius = gross, Height = gross * 2, RadialSegments = 7, Rings = 3 }, new(dreh.Scaled(new(1.15f, 0.75f, 0.8f)), new(x, y + (gross * 0.3f), z)), Stein);
        Form(new SphereMesh { Radius = gross * 0.72f, Height = gross * 1.44f, RadialSegments = 7, Rings = 3 }, new(dreh.Scaled(new(1.2f, 0.5f, 0.8f)), new(x - (gross * 0.1f), y + (gross * 0.72f), z)), Laub.Darkened(0.2f));
    }

    /// <summary>Wurzel: dicke, gebogene Kette von Rohrstuecken durch die angegebenen Punkte, zum Ende hin duenn.</summary>
    private void Wurzel(float dick, params Vector3[] punkte) => Strang(dick, dick / punkte.Length, punkte);

    /// <summary>Rohrstuecke durch die Punkte, gleichmaessig von <paramref name="anfang"/> zu <paramref name="ende"/> duenner.</summary>
    private void Strang(float anfang, float ende, params Vector3[] punkte) => Kette(anfang, ende, Holz, punkte);

    private void Kette(float anfang, float ende, Color farbe, params Vector3[] punkte)
    {
        for (var i = 0; i + 1 < punkte.Length; i++)
        {
            var (a, b) = (punkte[i], punkte[i + 1]);
            var (unten, oben) = (Mathf.Lerp(anfang, ende, i / (punkte.Length - 1f)), Mathf.Lerp(anfang, ende, (i + 1f) / (punkte.Length - 1)));
            var y = (b - a).Normalized();
            var x = y.Cross(Vector3.Back).Normalized();
            Form(new CylinderMesh { BottomRadius = unten, TopRadius = oben, Height = (b - a).Length() + (anfang * 0.3f), RadialSegments = 8, Rings = 1, CapTop = false, CapBottom = false }, new(new Basis(x, y, x.Cross(y)), (a + b) / 2), farbe);
        }
    }

    /// <summary>Welt 2: Gras und Farne an der hinteren Kante des Weges, Moos ueber der vorderen. Nichts davon steht vor der Figur.</summary>
    private void Bewachsen(Boden b, IReadOnlyList<Luefter> luefter)
    {
        for (var x = b.Von + 0.7f; x < b.Bis - 0.5f; x += 1.1f + (1.6f * Wuerfel(x, 4)))
        {
            Unter(x);
            if (luefter.Any(l => Math.Abs(l.X - x) < l.Halb + 0.4f))
            {
                continue;
            }
            var w = Wuerfel(x, 5);
            if (w < 0.3f)
            {
                Farn(x, b.Y, -2.6f, 0.9f + (1.1f * Wuerfel(x, 6)));
            }
            else if (w < 0.75f)
            {
                Gras(x, b.Y, -2.1f, 0.55f + (0.4f * Wuerfel(x, 6)));
            }
            else if (w < 0.88f)
            {
                Blume(x, b.Y, -2.4f, 0.8f + (0.5f * Wuerfel(x, 6)), Wuerfel(x, 7) < 0.5f ? Rosa : new("f2c14e"));
            }
        }
        // Moos haengt in ungleichen Fetzen ueber die vordere Kante, darunter bleibt die Leuchtkante immer wieder zu sehen
        for (var x = b.Von; x < b.Bis;)
        {
            Unter(x);
            var breit = Math.Min(0.7f + (1.7f * Wuerfel(x, 11)), b.Bis - x);
            if (Wuerfel(x, 12) < 0.55f)
            {
                var moos = new Blattwerk();
                var n = Math.Max(2, (int)(breit / 0.3f));
                for (var i = 0; i < n; i++)
                {
                    var (l, r, tief) = (x + (i * breit / n), x + ((i + 1) * breit / n), 0.25f + (0.75f * Wuerfel(x, i + 13)));
                    moos.Dreieck(new(l, b.Y + 0.02f, VornMoos), new(r, b.Y + 0.02f, VornMoos), new((l + r) / 2, b.Y - tief, VornMoos));
                    moos.Dreieck(new(l - 0.1f, b.Y + 0.02f, VornMoos - 0.02f), new(r + 0.1f, b.Y + 0.02f, VornMoos - 0.02f), new(r, b.Y - (tief * 0.6f), VornMoos - 0.02f));
                }
                Laubwerk(x + 0.01f, moos, Wuerfel(x, 14) < 0.5f ? Tief : Laub);
            }
            x += breit + 0.05f + (1.2f * Wuerfel(x, 15));
        }
    }
}
