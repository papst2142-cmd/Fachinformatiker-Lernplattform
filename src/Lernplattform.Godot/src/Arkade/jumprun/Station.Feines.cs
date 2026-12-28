using Godot;

namespace Lernplattform.GodotSpiel.Arkade.Jumprun;

/// <summary>Was die Station feiner macht (Weisungen ARK-77/89): Kanten, die Licht fangen, Rohre und Klappen unter dem Weg, Lichtkegel unter den Lampen, Schlieren auf den Flaechen.</summary>
internal sealed partial class Station
{
    /// <summary>Duenneres als sieben Zentimeter bleibt ein glatter Kasten: eine Kante daran saehe niemand.</summary>
    private static bool Dick(Vector3 g) => Math.Min(g.X, Math.Min(g.Y, g.Z)) > 0.07f;

    /// <summary>Kasten in beliebiger Lage, wenn er dick genug ist mit abgeschraegten Kanten.</summary>
    private void Koerper(Vector3 groesse, Transform3D lage, Color farbe) =>
        Stelle(lage.Origin.X).Dazu(Dick(groesse) ? Fase(groesse, false, false) : new BoxMesh { Size = groesse }.GetMeshArrays(), lage, -1, farbe with { A = _klar }, _lampe, _grund);

    /// <summary>Kasten mit abgeschraegten Kanten; die Normalen laufen ueber die Schraege weich weiter, dadurch wirkt die Kante rund und faengt Licht.</summary>
    /// <param name="linksWeiter">Links schließt das naechste Stueck an: dort keine Kante.</param>
    /// <param name="rechtsWeiter">Ebenso rechts.</param>
    private static Godot.Collections.Array Fase(Vector3 groesse, bool linksWeiter, bool rechtsWeiter)
    {
        var kante = Math.Min(0.07f, Math.Min(groesse.X, Math.Min(groesse.Y, groesse.Z)) * 0.28f);
        var halb = groesse / 2;
        var (orte, normalen, ecken) = (new List<Vector3>(), new List<Vector3>(), new List<int>());
        // je Ecke (Bits 1, 2, 4 = rechts, oben, vorn) drei Punkte: einer auf jeder der drei Flaechen
        static int Nr(int ecke, int achse) => (ecke * 3) + achse;
        for (var e = 0; e < 8; e++)
        {
            var s = new Vector3((e & 1) == 0 ? -1 : 1, (e & 2) == 0 ? -1 : 1, (e & 4) == 0 ? -1 : 1);
            var quer = (s.X < 0 && linksWeiter) || (s.X > 0 && rechtsWeiter) ? 0 : kante;
            for (var a = 0; a < 3; a++)
            {
                orte.Add(s * new Vector3(halb.X - (a == 0 ? 0 : quer), halb.Y - (a == 1 ? 0 : kante), halb.Z - (a == 2 ? 0 : kante)));
                normalen.Add(a == 0 ? new(s.X, 0, 0) : a == 1 ? new(0, s.Y, 0) : new(0, 0, s.Z));
            }
        }
        for (var a = 0; a < 3; a++)
        {
            var (laengs, b, c) = (1 << a, (a + 1) % 3, (a + 2) % 3);
            var (u, v) = (1 << b, 1 << c);
            foreach (var s in new[] { 0, laengs })
            {
                Viereck(Nr(s, a), Nr(s | u, a), Nr(s | u | v, a), Nr(s | v, a));
            }
            // die vier Schraegen laengs dieser Achse, zwischen den beiden anderen Flaechen
            foreach (var s in new[] { 0, u, v, u | v })
            {
                Viereck(Nr(s, b), Nr(s | laengs, b), Nr(s | laengs, c), Nr(s, c));
            }
        }
        for (var e = 0; e < 8; e++)
        {
            Dreieck(Nr(e, 0), Nr(e, 1), Nr(e, 2));
        }
        var r = new Godot.Collections.Array();
        r.Resize((int)Mesh.ArrayType.Max);
        r.Eintragen(Mesh.ArrayType.Vertex, orte.ToArray());
        r.Eintragen(Mesh.ArrayType.Normal, normalen.ToArray());
        r.Eintragen(Mesh.ArrayType.Tangent, normalen.SelectMany(n => n.X != 0 ? new[] { 0f, 0, -n.X, 1 } : [1f, 0, 0, 1]).ToArray());
        r.Eintragen(Mesh.ArrayType.TexUV, Array.Empty<Vector2>());
        r.Eintragen(Mesh.ArrayType.Index, ecken.ToArray());
        return r;

        void Dreieck(int a, int b, int c)
        {
            // Vorderseite nach außen
            if ((orte[c] - orte[a]).Cross(orte[b] - orte[a]).Dot(normalen[a] + normalen[b] + normalen[c]) < 0)
            {
                (b, c) = (c, b);
            }
            ecken.AddRange([a, b, c]);
        }
        void Viereck(int a, int b, int c, int d)
        {
            Dreieck(a, b, c);
            Dreieck(a, c, d);
        }
    }

    private void Bolzen(float x, float y, float z, float dick, Color farbe) =>
        Form(new CylinderMesh { TopRadius = dick * 0.7f, BottomRadius = dick, Height = dick, RadialSegments = 10, Rings = 1, CapBottom = false }, new(Basis.FromEuler(new(Mathf.Pi / 2, 0, 0)), new(x, y, z + (dick / 2))), farbe);

    /// <summary>Schnitt durch den Boden: ein Traeger mit Bolzen an der Kante, darunter abwechselnd Rohre, Lueftungsgitter und Wartungsklappen.</summary>
    private void Schnitt(Boden b)
    {
        foreach (var (x, breit, _) in Felder(b.Von, b.Bis))
        {
            Unter(x);
            var ton = _ton.Darkened(0.5f);
            var (l, r) = (x - (breit / 2), x + (breit / 2));
            Quader(new(l, b.Y - 0.55f, 1.9f), new(r, b.Y - 0.14f, 2.16f), ton.Darkened(0.25f));
            for (var i = 0; i < 4; i++)
            {
                Bolzen(l + ((i + 0.5f) * breit / 4), b.Y - 0.34f, 2.16f, 0.07f, ton.Darkened(0.05f));
            }
            Quader(new(l - 0.16f, b.Y - 8, 1.9f), new(l + 0.16f, b.Y - 0.5f, 2.2f), ton.Darkened(0.35f));
            for (var i = 0; i < 3; i++)
            {
                Bolzen(l, b.Y - 0.95f - (i * 0.9f), 2.2f, 0.06f, ton);
            }
            switch ((int)(Wuerfel(x, 77) * 3))
            {
                case 0:
                    foreach (var (tief, dick, farbe) in new[] { (1.05f, 0.17f, Rost), (1.5f, 0.12f, Hell), (1.86f, 0.12f, Gruen) })
                    {
                        Rohr(l + 0.16f, r - 0.16f, b.Y - tief, 2.12f, dick, farbe.Darkened(0.45f));
                    }
                    break;
                case 1:
                    Quader(new(l + 0.6f, b.Y - 2.15f, 1.98f), new(r - 0.6f, b.Y - 0.85f, 2.02f), new("0c1220"));
                    for (var i = 0; i < 7; i++)
                    {
                        Schraeg(new(x, b.Y - 0.98f - (i * 0.17f), 2.08f), new(breit - 1.2f, 0.035f, 0.14f), 35, 0, ton.Darkened(0.2f));
                    }
                    foreach (var mitte in new[] { l + 0.55f, r - 0.55f })
                    {
                        Quader(new(mitte - 0.08f, b.Y - 2.2f, 1.98f), new(mitte + 0.08f, b.Y - 0.8f, 2.16f), ton.Darkened(0.3f));
                    }
                    break;
                default:
                    Quader(new(x - 0.95f, b.Y - 2.1f, 1.98f), new(x + 0.95f, b.Y - 0.85f, 2.12f), ton.Darkened(0.12f));
                    foreach (var (dx, dy) in new[] { (-0.8f, 1f), (0.8f, 1f), (-0.8f, 1.95f), (0.8f, 1.95f) })
                    {
                        Bolzen(x + dx, b.Y - dy, 2.12f, 0.06f, ton.Lightened(0.15f));
                    }
                    Quader(new(x - 0.3f, b.Y - 1.6f, 2.12f), new(x + 0.3f, b.Y - 1.5f, 2.24f), Gelb);
                    Leiste(new(x + 0.5f, b.Y - 1.3f, 2.12f), new(x + 0.68f, b.Y - 1.2f, 2.15f));
                    break;
            }
        }
    }

    /// <summary>Weiche Lichtkegel mit Staub unter den Lampen (alle acht Meter wie die Lichtflecke im Shader), alle zusammen ein Zeichenaufruf.</summary>
    private void Lichtkegel()
    {
        var kegel = new List<Transform3D>();
        foreach (var o in _orte)
        {
            Unter((o.Von + o.Bis) / 2);
            for (var x = (MathF.Ceiling((o.Von - 4) / 8) * 8) + 4; _lampe > Netzsammler.OhneLampe && x < o.Bis; x += 8)
            {
                kegel.Add(new(Basis.FromScale(new(7, _lampe - o.Boden, 1)), new(x, (_lampe + o.Boden) / 2, -4.1f)));
            }
        }
        if (kegel.Count == 0)
        {
            return;
        }
        var m = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = new QuadMesh { Size = Vector2.One }, InstanceCount = kegel.Count };
        for (var i = 0; i < kegel.Count; i++)
        {
            m.SetInstanceTransform(i, kegel[i]);
        }
        _kegel = Shader("lampenkegel");
        AddChild(new MultiMeshInstance3D { Name = "Lichtkegel", Multimesh = m, MaterialOverride = _kegel, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
    }

    private ShaderMaterial? _kegel;

    /// <summary>Zufallszahlen fuer die Schlieren und Laufspuren im Shader: eine kleine Textur statt vieler Rechenschritte je Bildpunkt.</summary>
    private static ImageTexture Rauschen()
    {
        const int Kante = 64;
        return ImageTexture.CreateFromImage(Image.CreateFromData(Kante, Kante, false, Image.Format.L8, [.. Enumerable.Range(0, Kante * Kante).Select(i => (byte)(255 * Wuerfel(i % Kante, i / Kante * 1.37f)))]));
    }
}
