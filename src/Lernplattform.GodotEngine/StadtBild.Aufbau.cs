using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using Godot;

namespace Lernplattform.GodotEngine;

/// <summary>A 1.61.0 (P456 Welle 0): die Stadt aus <see cref="Stadtdaten"/> in Godot aufbauen (Netze, Materialien, Instanz-Saetze,
/// Fernkaesten), unveraendert aus dem Godot-Spiel (bis A 1.60.0 <c>Haupt.Aufbauen</c>). Was das Spiel dazu tut (Figur,
/// Bewegtes, Vorwaermen), haengt es ueber die ueberschreibbaren Methoden an derselben Stelle ein.</summary>
public partial class StadtBild
{
    private protected string _ladeZeilen = "";
    private protected double _aufbauMs;
    private protected double _ausSpeicherMs = -1;

    /// <summary>Nach den Instanz-Saetzen, vor den Fernkaesten (Spiel: Figur als Kapsel).</summary>
    private protected virtual void NachDenSaetzen()
    {
    }

    /// <summary>Material-Geber fuer alles Bewegte (Spiel: Autos, Zug, Bus, Leute).</summary>
    private protected virtual void MaterialFuerBewegtes(Func<Shader, int, ShaderMaterial> material)
    {
    }

    /// <summary>Ganz am Ende des Aufbaus (Spiel: Vorwaermen der Shader).</summary>
    private protected virtual void AufbauFertig()
    {
    }

    private protected void Aufbauen(Stadtdaten d, bool tausch = false)
    {
        var uhr = Stopwatch.StartNew();
        var lesenMs = (double)d.LadenMs;
        var pruefMs = (double)d.BauenMs;
        _d = d;
        var farbe = GD.Load<TextureLayered>("res://daten/texturen_farbe.png");
        var normal = GD.Load<TextureLayered>("res://daten/texturen_normal.png");
        Shader stadtShader, instanzShader;
        if (tausch && _stadtShader is { } schonStadt && _instanzShader is { } schonInstanz)
        {
            // Umstieg Godot (GU-02, L2): beim Tausch der Stadt dieselben Programme (keine neue Uebersetzung, gleiches Bild)
            (stadtShader, instanzShader) = (schonStadt, schonInstanz);
        }
        else
        {
            stadtShader = MitJahreszeit(GD.Load<Shader>("res://daten/stadt.gdshader"));
            instanzShader = MitJahreszeit(GD.Load<Shader>("res://daten/instanz.gdshader"));
            _stadtShader = stadtShader;
            _instanzShader = instanzShader;
            TeileLaden(stadtShader, instanzShader);
            SparenLaden(GodotObject.IsInstanceValid(farbe), d.LichtRg is not null);
            TexturenMerken(farbe, normal);
        }
        var texMs = uhr.Elapsed.TotalMilliseconds;
        ImageTexture? schatten = null;
        if (d.LichtRg is { } rg)
        {
            schatten = ImageTexture.CreateFromImage(Image.CreateFromData(d.LichtBreite, d.LichtHoehe, false, Image.Format.Rg8, rg));
        }
        var lampen = new Vector4[22];
        for (var i = 0; i < lampen.Length; i++)
        {
            lampen[i] = i < d.Lampen.Count ? new Vector4(d.Lampen[i].X, d.Lampen[i].Y, d.Lampen[i].Z, 1f) : new Vector4(0f, -100f, 0f, 0f);
        }
        ShaderMaterial Material(Shader s, int teil = 0)
        {
            var m = new ShaderMaterial { Shader = s };
            _matTeil[m] = teil;
            m.SetShaderParameter("uTexFarbe", farbe);
            m.SetShaderParameter("uTexTiefe", normal);
            m.SetShaderParameter("uTexAn", farbe is null ? 0f : 1f);
            m.SetShaderParameter("uMeter", d.Meter);
            m.SetShaderParameter("uDurch", 0f);
            m.SetShaderParameter("uKarteAn", 0f);
            m.SetShaderParameter("uWasserAn", 1f);
            m.SetShaderParameter("uLampen", lampen);
            m.SetShaderParameter("uSchattenAn", schatten is null ? 0f : 1f);
            if (schatten is not null)
            {
                m.SetShaderParameter("uSchatten", schatten);
                m.SetShaderParameter("uSchattenRahmen", new Vector4(d.LichtX, d.LichtZ, d.LichtBreite * d.LichtZelle, d.LichtHoehe * d.LichtZelle));
            }
            _materialien.Add(m);
            return m;
        }
        var stadtMaterial = Material(stadtShader);
        var stadtTeile = new[] { stadtMaterial, Material(_stadtTeile[1], 1), Material(_stadtTeile[2], 2), Material(_stadtTeile[3], 3) };
        // GP-23: der grosse Boden (Art 10) bekommt eigene Materialien, damit er nach den Stadtteilen gezeichnet wird (was Haeuser,
        // Strassen und Gelaende verdecken, rechnet die Grafik dann nicht mehr; gleiches Bild)
        var bodenTeile = new[] { Material(stadtShader), Material(_stadtTeile[1], 1), Material(_stadtTeile[2], 2), Material(_stadtTeile[3], 3) };
        _bodenMaterialien.UnionWith(bodenTeile);
        _stadtTeileMat = stadtTeile;
        // GU-15 Schritt 4 (Nachladen): mit _nachladen baut die Stadt die Netze der Stadtteile (fest mit/ohne Kleingruen, Haeuser)
        // erst, wenn der Stadtteil nahe ist (KachelnNachladen); hier nur die im Nahkreis um den Start
        _kachelNetze.Clear();
        _gebaut.Clear();
        if (_nachladen)
        {
            for (var k = 0; k < d.Kacheln.Count; k++)
            {
                _kachelNetze.UnionWith(KachelNetze(k));
            }
        }
        var meshes = new ArrayMesh?[d.Netze.Count];
        _netzKnoten = new MeshInstance3D?[d.Netze.Count];
        _flickenKachel.Clear();
        long dreiecke = 0;
        for (var i = 0; i < d.Netze.Count; i++)
        {
            var n = d.Netze[i];
            if (_kachelNetze.Contains(i) && d.Netze[i].Art != 5)
            {
                // Platzhalter an derselben Stelle im Baum wie der fertige Bau (KachelBauen setzt nur noch das Netz): die Grafik
                // zeichnet gleich tiefe Flaechen in der Reihenfolge des Baums (Fund Godot-Lauf 93: Bach und Wege fehlten im Bild,
                // wenn ein Stadtteil hinten angehaengt war)
                var platz = new MeshInstance3D { CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Visible = false };
                AddChild(platz);
                _koerper.Add(platz);
                _netzKnoten[i] = platz;
                continue;
            }
            (meshes[i], var flaechenTeile) = NetzMitVorrat(n, i);
            dreiecke += n.Indizes.Length / 3;
            // GP-10: Boden (10) und Ampellichter (4) immer; Stadtteil-Netze (12 mit, 13 ohne Kleingruen, 1 Haus) schaltet
            // KachelnAnwenden wie das Nachladen des Spiels; Fernkaesten (11) als ein Netz der nicht geladenen Stadtteile
            if (n.Art is not (5 or 11) && meshes[i] is { } mesh)
            {
                // GP-16: je Flaeche das Teilprogramm (Boden/Haus/Baum) wie das Spiel ab A 1.53.3
                var mi = new MeshInstance3D { Mesh = mesh, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Visible = n.Art is 10 or 4 };
                for (var f = 0; f < flaechenTeile.Length; f++)
                {
                    mi.SetSurfaceOverrideMaterial(f, (n.Art is 10 or 20 or 24 ? bodenTeile : stadtTeile)[flaechenTeile[f]]);
                    _teilZahl[flaechenTeile[f]]++;
                }
                AddChild(mi);
                _koerper.Add(mi);
                _netzKnoten[i] = mi;
                // A 1.58.2 (Sammelliste 567): Bodenflicken (24) gehoeren zu einem Stadtteil, KachelnAnwenden zeigt sie,
                // solange dieser nicht geladen ist (dann fehlt sonst der Boden unter seinen Schichten, Loch grau statt Schnee)
                if (n.Art == 24)
                {
                    _flickenKachel[i] = d.Kacheln.FindIndex(k => n.Name == $"kachel:{k.Spalte},{k.Reihe}:flicken");
                }
            }
        }
        var instanzen = 0;
        foreach (var s in d.Saetze)
        {
            if (meshes[s.Netz] is not { } mesh)
            {
                _saetzeKnoten.Add((null, false));
                continue;
            }
            // GP-16: Satz bekommt eine eigene Kopie des Netzes, damit jede Flaeche ihr Teilprogramm mit den Werten des Satzes traegt
            var satzMesh = (ArrayMesh)mesh.Duplicate();
            var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = satzMesh, InstanceCount = s.Lagen.Length / 16 };
            for (var k = 0; k < mm.InstanceCount; k++)
            {
                var m = s.Lagen.AsSpan(k * 16, 16);
                mm.SetInstanceTransform(k, new Transform3D(new Basis(new Vector3(m[0], m[1], m[2]), new Vector3(m[4], m[5], m[6]), new Vector3(m[8], m[9], m[10])), new Vector3(m[12], m[13], m[14])));
            }
            instanzen += mm.InstanceCount;
            var satzTeile = _flaechenTeile.TryGetValue(s.Netz, out var st) ? st : [0];
            for (var f = 0; f < satzMesh.GetSurfaceCount(); f++)
            {
                var teil = f < satzTeile.Length ? satzTeile[f] : 0;
                var mat = Material(_instanzTeile[teil], teil);
                _instanzMaterialien.Add(mat);
                mat.SetShaderParameter("uTanneAn", s.TanneAn);
                mat.SetShaderParameter("uTanneSaat", s.TanneSaat);
                mat.SetShaderParameter("uTanneB", s.TanneB);
                mat.SetShaderParameter("uTanneH", s.TanneH);
                mat.SetShaderParameter("uTanneFuss", s.TanneFuss);
                mat.SetShaderParameter("uLaubH", s.LaubH);
                satzMesh.SurfaceSetMaterial(f, mat);
                _teilZahl[teil]++;
            }
            var mmi = new MultiMeshInstance3D { Multimesh = mm, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
            AddChild(mmi);
            _koerper.Add(mmi);
            _saetzeKnoten.Add((mmi, d.SatzGruen.Count > _saetzeKnoten.Count && d.SatzGruen[_saetzeKnoten.Count]));
            SatzMerken(mm, satzMesh);
        }
        // A 1.61.0: hier haengt das Spiel seine Figur an (gleiche Stelle im Baum wie bis A 1.60.0, gleiche Zeichenreihenfolge)
        NachDenSaetzen();
        // GU-15 Schritt 4: die fertigen Stadtteile im Nahkreis um den Start gleich bauen (erstes Bild ohne Loch)
        if (_nachladen)
        {
            var start = tausch ? (_ort.X, _ort.Z) : (d.StartX, d.StartZ);
            for (var k = 0; k < d.Kacheln.Count; k++)
            {
                if (KachelBereit(k) && d.Kacheln[k].Abstand(start.Item1, start.Item2) <= d.Nah)
                {
                    KachelBauen(k);
                }
            }
        }
        // Umstieg Godot (GU-02, L2): beim Tausch der Stadt bleibt die Figur, wo sie ist
        if (!tausch)
        {
            _ort = new Vector3(d.StartX, d.BodenAn(d.StartX, d.StartZ), d.StartZ);
        }
        GD.Print(string.Create(CultureInfo.InvariantCulture, $"Start {_ort.X:R} {_ort.Y:R} {_ort.Z:R}"));
        var gesamt = uhr.Elapsed.TotalMilliseconds;
        _aufbauMs = gesamt;
        var ausSpeicher = _ausSpeicherMs >= 0
            ? string.Create(CultureInfo.InvariantCulture, $"Stadt aus dem Zwischenspeicher gelesen in {_ausSpeicherMs:0} ms (nicht neu gerechnet)\n") : "";
        _ladeZeilen = ausSpeicher + string.Create(CultureInfo.InvariantCulture,
            $"Laden (ms): Inhalt {lesenMs:0}, Stadt rechnen {pruefMs:0} (Hintergrund, zusammen {d.GesamtMs}), Texturen + Shader {texMs:0}, Szene bauen {gesamt - texMs:0}, Aufbau zusammen {gesamt:0}\n"
            + $"{d.Titel}\nNetze {d.Netze.Count}, Dreiecke aller Netze {dreiecke}, Stadtteile {d.Kacheln.Count} (geladen im Kreis {d.Nah} um die Figur, frei ab {d.NahWeg}), Instanz-Saetze {d.Saetze.Count} mit {instanzen} Stuecken, Laternen {d.Lampen.Count}") + "\n" + TeileZeile();
        GD.Print(_ladeZeilen);
        // GP-23: Fernkaesten ebenfalls mit eigenem Material, das nach den nahen Netzen gezeichnet wird
        var fernMaterial = Material(stadtShader);
        _bodenMaterialien.Add(fernMaterial);
        FernVorbereiten(fernMaterial);
        // S 0.82.0 (P12-959): Koerper der Stadt merken (Bildvergleich Werkzeug = Spiel, StadtBild.NurStadt; das Bild bleibt gleich)
        StadtKoerperMerken();
        // Phase 3 T0: Material fuer alles Bewegte (im Spiel Haupt.Bewegt.cs)
        MaterialFuerBewegtes((s, t) => Material(s, t));
        GrafikAnwenden();
        AufbauFertig();
    }

    /// <summary>
    /// P12-1012 (Teilbau unter 400 ms): das Werkzeug baut die Stadt nach jeder Aenderung neu auf. Ein Netz mit gleichem Namen, gleicher
    /// Art und Bit fuer Bit gleichen Ecken und Indizes (bei gleicher Merkmal-Tabelle der Shader-Teile) bekommt sein Godot-Netz vom letzten
    /// Aufbau wieder, statt es neu anzulegen und hochzuladen. Gleiche Daten, gleiches Bild (Bauprobe gegen frisch geoeffnet, 0
    /// Bildpunkte). Das Spiel baut einmal auf und merkt nichts.
    /// </summary>
    private readonly Dictionary<string, (int Art, float[] Ecken, int[] Indizes, int[] Merkmale, ArrayMesh? Mesh, int[] Teile)> _netzVorrat = [];

    private protected (ArrayMesh?, int[]) NetzMitVorrat(Stadtdaten.NetzDaten n, int nr)
    {
        var schluessel = n.Name;
        if (_netzVorrat.TryGetValue(schluessel, out var alt) && alt.Art == n.Art && MemoryMarshal.AsBytes(alt.Ecken.AsSpan()).SequenceEqual(MemoryMarshal.AsBytes(n.Ecken.AsSpan()))
            && alt.Indizes.AsSpan().SequenceEqual(n.Indizes) && alt.Merkmale.AsSpan().SequenceEqual(_merkmale))
        {
            if (alt.Mesh is not null)
            {
                _flaechenTeile[nr] = alt.Teile;
            }
            return (alt.Mesh, alt.Teile);
        }
        var (mesh, teile) = Netz(n, nr);
        _netzVorrat[schluessel] = (n.Art, n.Ecken, n.Indizes, _merkmale, mesh, teile);
        return (mesh, teile);
    }

    private protected (ArrayMesh?, int[]) Netz(Stadtdaten.NetzDaten n, int nr)
    {
        var anzahl = n.Ecken.Length / 9;
        if (anzahl == 0 || n.Indizes.Length == 0)
        {
            return (null, []);
        }
        var lage = new Vector3[anzahl];
        var normale = new Vector3[anzahl];
        var farbe = new float[anzahl * 3];
        for (var e = 0; e < anzahl; e++)
        {
            var o = e * 9;
            lage[e] = new Vector3(n.Ecken[o], n.Ecken[o + 1], n.Ecken[o + 2]);
            var nv = new Vector3(n.Ecken[o + 3], n.Ecken[o + 4], n.Ecken[o + 5]);
            normale[e] = nv.LengthSquared() > 1e-12f ? nv.Normalized() : Vector3.Up;
            farbe[e * 3] = n.Ecken[o + 6];
            farbe[(e * 3) + 1] = n.Ecken[o + 7];
            farbe[(e * 3) + 2] = n.Ecken[o + 8];
        }
        var arrays = new Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays.Eintragen(Mesh.ArrayType.Vertex, lage);
        arrays.Eintragen(Mesh.ArrayType.Normal, normale);
        arrays.Eintragen(Mesh.ArrayType.Custom0, farbe);
        var mesh = new ArrayMesh();
        var format = (Mesh.ArrayFormat)((long)Mesh.ArrayCustomFormat.RgbFloat << (int)Mesh.ArrayFormat.FormatCustom0Shift);
        // GP-16: Dreiecke, die nur Baum-Code brauchen, bilden eine eigene Flaeche (wie "Kacheln teilen" des Spiels); jede Flaeche
        // nimmt den kleinsten Teil, der keinen gebrauchten Code weglaesst (ShaderTeile.AusMerkmalen)
        var (gruppen, teile) = TeileFuer(n);
        foreach (var g in gruppen)
        {
            arrays.Eintragen(Mesh.ArrayType.Index, g);
            NetzFelder.Flaeche(mesh, Mesh.PrimitiveType.Triangles, arrays, format);
        }
        _flaechenTeile[nr] = teile;
        return (mesh, teile);
    }
}
