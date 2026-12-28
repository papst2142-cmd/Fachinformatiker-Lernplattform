using Godot;

namespace Lernplattform.GodotSpiel.Arkade.Jumprun;

/// <summary>
/// Alle Pflanzen und Felsen von „Neustart“, je Art genau eine Stelle: kommt spaeter ein fertiges Pflanzenpaket dazu, wird nur der Rumpf der Methode
/// getauscht (Weisung ARK-8). Sie sind Karten mit einem gemeinsamen Bild (<see cref="Karte"/>); nur Pilze und die große Pflanze der Kuppel sind Koerper.
/// </summary>
internal sealed partial class Station
{
    /// <summary>Glimmt von selbst, mit und ohne Strom (Pilze, Blueten).</summary>
    private const int Glimmen = -5;

    /// <summary>Das Moos haengt vor den Rohren und Klappen des Bodenschnitts (<see cref="Schnitt"/>).</summary>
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

    /// <summary>Jede Pflanze etwas anders getoent.</summary>
    private static Color Laubton(float x) => new Color("aae6a0").Lerp(new("e0ffd2"), Wuerfel(x, 17));

    /// <summary>Farn: gefiederte Wedel, die sich nach außen biegen.</summary>
    private void Farn(float x, float y, float z, float gross)
    {
        // hinten ein zweiter, groesserer Busch: so wirkt er voll und bekommt Tiefe
        var links = Wuerfel(x, 4) < 0.5f;
        Karte("farn_b", new(x + (gross * 0.12f), y, z - 0.25f), gross * 1.7f, gross * 1.75f, Wiegt, Laubton(x).Darkened(0.2f), links);
        Karte("farn_a", new(x - (gross * 0.1f), y, z), gross * 1.5f, gross * 1.35f, Wiegt, Laubton(x + 1), !links);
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
        const float ganz = 3.776f;
        var (breit, links, nr) = (1.1f + (lang / ganz * 0.6f), Wuerfel(x, 8) < 0.5f, (int)(Wuerfel(x, 9) * 3));
        Karte("ranke_" + nr, new(x + 0.16f, y, z - 0.12f), breit, lang / ganz * 0.8f, Wiegt, Laubton(x).Darkened(0.2f), !links);
        Karte("ranke_" + (Wuerfel(x, 10) < 0.4f ? 3 : (nr + 1) % 3), new(x, y, z), breit, lang / ganz, Bluehend, Laubton(x + 1), links);
    }

    /// <summary>Grasbueschel.</summary>
    private void Gras(float x, float y, float z, float hoch)
    {
        for (var i = 0; i < 2; i++)
        {
            Karte(Wuerfel(x, i) < 0.5f ? "gras_a" : "gras_b", new(x + (0.35f * i) - 0.15f, y, z - (0.1f * i)), hoch * 1.2f, hoch * (1.5f + (0.4f * i)), Wiegt, Laubton(x + i).Darkened(0.12f), (i & 1) == 0);
        }
    }

    /// <summary>Staude mit breiten Blaettern, dazu Fruechte oder Blueten in <paramref name="frucht"/>.</summary>
    private void Staude(float x, float y, float z, float gross, Color? frucht = null)
    {
        var art = frucht is null ? Wuerfel(x, 9) switch { < 0.34f => "st_a", < 0.67f => "st_b", _ => "st_d" } : "st_c";
        // dahinter ein dunkler Busch: die Beete sind dicht bewachsen
        Karte(art == "st_d" ? "st_a" : "st_d", new(x + (gross * 0.3f), y, z - 0.3f), gross * 1.15f, gross * 1.2f, Wiegt, Laubton(x + 1).Darkened(0.35f), Wuerfel(x, 4) >= 0.5f);
        Karte(art, new(x, y, z), gross * 1.1f, gross * 1.1f, Wiegt, Laubton(x), Wuerfel(x, 4) < 0.5f);
    }

    /// <summary>Bluete auf einem Stiel, die im Dunkeln glimmt.</summary>
    private void Blume(float x, float y, float z, float hoch, Color farbe)
    {
        // ein Busch, darueber drei Bluetenkoepfe
        Karte(farbe.B > farbe.G ? "bl_rosa" : "bl_gelb", new(x, y, z - 0.05f), hoch * 1.35f, hoch * 1.1f, Wiegt, Laubton(x), Wuerfel(x, 4) < 0.5f);
        Bluete(x, y + (hoch * 0.92f), z + 0.05f, hoch * 0.26f, farbe);
        Bluete(x - (hoch * 0.3f), y + (hoch * (0.55f + (0.15f * Wuerfel(x, 5)))), z, hoch * 0.18f, farbe);
        Bluete(x + (hoch * 0.28f), y + (hoch * (0.5f + (0.2f * Wuerfel(x, 6)))), z, hoch * 0.19f, farbe);
    }

    /// <summary>Glimmender Bluetenkopf, Mitte in (x, y).</summary>
    private void Bluete(float x, float y, float z, float radius, Color farbe) =>
        Karte(farbe.B > farbe.G ? "kopf_rosa" : "kopf_gelb", new(x, y - radius, z), radius * 2, radius * 2, Bluehend, Colors.White, false);

    /// <summary>Bemooster Fels.</summary>
    private void Fels(float x, float y, float z, float gross)
    {
        Karte(_vorn || Wuerfel(x, 9) < 0.5f ? "fels_a" : "fels_b", new(x, y - (gross * 0.08f), z), gross, gross, Starr, Colors.White, Wuerfel(x, 4) < 0.5f);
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
                Karte(Wuerfel(x, 14) < 0.5f ? "moos_a" : "moos_b", new(x + (breit / 2), b.Y + 0.02f, VornMoos), breit / 2, 0.8f + (0.8f * Wuerfel(x, 13)), Wiegt, Laubton(x), Wuerfel(x, 16) < 0.5f);
            }
            x += breit + 0.05f + (1.2f * Wuerfel(x, 15));
        }
    }
}
