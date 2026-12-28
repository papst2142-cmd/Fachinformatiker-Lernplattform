using Godot;
using Lernplattform.Core.Stadtbau;

namespace Lernplattform.GodotEngine;

/// <summary>
/// GP-10: zeichnen wie unser Spiel MIT Nachladen (StadtFlaeche.NachladenZeichnen, Ladeplan): Boden immer; geladen sind die
/// Stadtteile im Kreis Nah (24) um die Figur, frei erst ab NahWeg (28); geladene Stadtteile mit ihrem festen Netz (mit
/// Kleingruen, wenn die Stufe Kleingruen hat, sonst ohne) und ihren Haeusern, die uebrigen nur als Fernkaesten; Saetze des
/// Instancing: Stadt immer, Kleingruen nur mit Kleingruen. Unterschied zur Engine (Godot kann es nicht anders): Godot
/// verwirft nur ganze Netze ausserhalb des Bilds (je Stadtteil, je Haus; die Engine je Zelle von 8 m); die Fernkaesten aller
/// nicht geladenen Stadtteile sind ein Netz, das nur die Stadtteile im Sichtkegel enthaelt (GP-12, je Kamera neu, wie die
/// Engine nur sichtbare Fernkaesten zeichnet). Die Stuecke des Instancing waehlt die Probe je Bild selbst aus wie die Engine
/// (Kugel im Sichtkegel, ein Aufruf je Satz), weil Godot ein MultiMesh sonst immer mit allen Stuecken zeichnet.
/// </summary>
public partial class StadtBild
{
    private protected MeshInstance3D?[] _netzKnoten = [];
    private protected readonly List<(MultiMeshInstance3D? Knoten, bool Gruen)> _saetzeKnoten = [];
    private protected readonly HashSet<int> _geladen = [];
    /// <summary>A 1.58.2: Netz eines Bodenflickens (Art 24) -> Index seines Stadtteils in Stadtdaten.Kacheln.</summary>
    private protected readonly Dictionary<int, int> _flickenKachel = [];
    private protected MeshInstance3D? _fern;
    private Vector3[] _fernLage = [];
    private Vector3[] _fernNormale = [];
    private float[] _fernFarbe = [];
    private int[] _fernIndizes = [];
    private bool? _gruenAngewandt;
    private int _teilAngewandt = -1;
    private readonly List<(MultiMesh Mm, Transform3D[] Alle, Vector3 Mitte, float Halb)> _satzDaten = [];
    private Transform3D _letzteKamera;
    private readonly HashSet<int> _fernSichtbar = [];
    private readonly List<List<int>> _satzAuswahl = [];
    private readonly HashSet<int> _fernNeu = [];
    private string _fernSchluessel = "";

    private protected void SatzMerken(MultiMesh mm, Mesh mesh)
    {
        var alle = new Transform3D[mm.InstanceCount];
        for (var k = 0; k < alle.Length; k++)
        {
            alle[k] = mm.GetInstanceTransform(k);
        }
        var box = mesh.GetAabb();
        _satzDaten.Add((mm, alle, box.GetCenter(), box.Size.Length() / 2f));
        _satzAuswahl.Add([]);
    }

    /// <summary>Je Satz nur die Stuecke, deren Kugel im Sichtkegel liegt, vorn ins MultiMesh (sichtbare Anzahl = diese).</summary>
    private protected void InstanzenAuswaehlen()
    {
        var kam = _kamera.GlobalTransform;
        if (kam == _letzteKamera && !_instanzenNeu)
        {
            return;
        }
        _letzteKamera = kam;
        _instanzenNeu = false;
        var ebenen = Sichtkegel();
        FernAuswaehlen(ebenen);
        for (var si = 0; si < _satzDaten.Count; si++)
        {
            var (mm, alle, mitte, halb) = _satzDaten[si];
            var n = 0;
            var auswahl = _satzAuswahl[si];
            var vorher = auswahl.Count;
            var gleich = true;
            var ti = 0;
            foreach (var t in alle)
            {
                var m = t * mitte;
                var r = halb * Math.Max(t.Basis.Scale.X, Math.Max(t.Basis.Scale.Y, t.Basis.Scale.Z));
                var drin = true;
                foreach (var e in ebenen)
                {
                    if (e.DistanceTo(m) > r)
                    {
                        drin = false;
                        break;
                    }
                }
                if (drin)
                {
                    if (n >= vorher || auswahl[n] != ti)
                    {
                        gleich = false;
                    }
                    if (n < auswahl.Count) { auswahl[n] = ti; } else { auswahl.Add(ti); }
                    if (_g.TaktInstanzenJedesBild || !gleich)
                    {
                        mm.SetInstanceTransform(n, t);
                    }
                    n++;
                }
                ti++;
            }
            if (n != vorher)
            {
                gleich = false;
                auswahl.RemoveRange(n, auswahl.Count - n);
            }
            // GP-27 Takt: Lagen nur neu schreiben, wenn sich die Auswahl aendert (vorher jedes Bild: Puffer jedes Bild neu)
            if (!gleich)
            {
                // ab der ersten Abweichung wurden alle folgenden Lagen geschrieben; die davor waren gleich
                Ereignis(TaktEreignis.InstanzenNeu);
            }
            if (mm.VisibleInstanceCount != n)
            {
                mm.VisibleInstanceCount = n;
            }
        }
    }

    private protected bool _instanzenNeu = true;

    private Dictionary<string, int> _ersatzNamen = [];

    private void ErsatzNamenLaden()
    {
        if (_ersatzNamen.Count == 0 && _d is not null)
        {
            _ersatzNamen = _d.Netze.Select((n, k) => (n.Name, k)).Where(x => x.Name.EndsWith(":schere", StringComparison.Ordinal) || x.Name.EndsWith(":ohne_auflagen", StringComparison.Ordinal))
                .ToDictionary(x => x.Name, x => x.k);
        }
    }

    /// <summary>Index des Ersatz-Netzes (Name + ":schere" bzw. ":ohne_auflagen"), sonst das Netz selbst.</summary>
    private int Ersatz(int i)
    {
        if (_d is null)
        {
            return i;
        }
        ErsatzNamenLaden();
        var n = _d.Netze[i];
        var endung = n.Art is 12 or 13 && _g.Schere ? ":schere" : n.Art == 1 && _g.OhneAuflagen ? ":ohne_auflagen" : null;
        return endung is not null && _ersatzNamen.TryGetValue(n.Name + endung, out var e) ? e : i;
    }

    // ---------- GP-27 Takt: Sichtkegel ohne neuen Speicher je Bild ----------
    // Camera3D.GetFrustum legt je Aufruf ein neues Godot-Feld an (~3 KB verwaltet je Bild). Die sechs Ebenen kommen hier aus
    // Projektion x Kamera (Gribb/Hartmann) in ein festes Feld. Alle 300 Bilder Vergleich mit GetFrustum; weicht es ab
    // (mehr als 0,001), nimmt die Probe ab dann wieder GetFrustum (und meldet es im Bericht).
    private readonly Plane[] _kegel = new Plane[6];
    private int _kegelBilder;
    private float _kegelAbweichung;
    private bool _kegelGodot;

    private Plane[] Sichtkegel()
    {
        if (_kegelGodot || _g.TaktInstanzenJedesBild)
        {
            return [.. _kamera.GetFrustum()];
        }
        var c = _kamera.GetCameraProjection() * new Projection(_kamera.GlobalTransform.AffineInverse());
        var w = Zeile(c, 3);
        Span<Vector4> roh = stackalloc Vector4[6];
        roh[0] = w + Zeile(c, 0); roh[1] = w - Zeile(c, 0); roh[2] = w + Zeile(c, 1); roh[3] = w - Zeile(c, 1); roh[4] = w + Zeile(c, 2); roh[5] = w - Zeile(c, 2);
        for (var k = 0; k < 6; k++)
        {
            var n = new Vector3(roh[k].X, roh[k].Y, roh[k].Z);
            var l = n.Length();
            _kegel[k] = new Plane(-n / l, roh[k].W / l);
        }
        if (_kegelBilder++ % 300 == 0)
        {
            var godot = _kamera.GetFrustum();
            float hoechst = 0;
            foreach (var e in _kegel)
            {
                var best = float.MaxValue;
                foreach (var g in godot)
                {
                    best = Math.Min(best, (e.Normal - g.Normal).Length() + (Math.Abs(e.D - g.D) / Math.Max(1f, Math.Abs(g.D))));
                }
                hoechst = Math.Max(hoechst, best);
            }
            _kegelAbweichung = Math.Max(_kegelAbweichung, hoechst);
            if (hoechst > 1e-3f)
            {
                _kegelGodot = true;
                GD.Print(string.Create(System.Globalization.CultureInfo.InvariantCulture, $"GPBERICHT sichtkegel_abweichung {hoechst:0.000000} -> GetFrustum"));
                return [.. godot];
            }
        }
        return _kegel;
    }

    private static Vector4 Zeile(in Projection c, int i) => new(c.X[i], c.Y[i], c.Z[i], c.W[i]);

    private protected string KegelZeile() => string.Create(System.Globalization.CultureInfo.InvariantCulture,
        $"Sichtkegel selbst gerechnet (GP-27, ohne Speicher je Bild): hoechste Abweichung zu Godot {_kegelAbweichung:0.000000}{(_kegelGodot ? " -> ZU GROSS, Probe nimmt GetFrustum" : " (gleich)")}");

    /// <summary>GP-12: nicht geladene Stadtteile, deren Kugel im Sichtkegel liegt; aendert sich die Menge, Fernnetz neu.</summary>
    private void FernAuswaehlen(Plane[] ebenen)
    {
        if (_d is null || _fern is null)
        {
            return;
        }
        _fernNeu.Clear();
        for (var i = 0; i < _d.Kacheln.Count; i++)
        {
            var k = _d.Kacheln[i];
            if (_geladen.Contains(i) || k.FernAnzahl == 0)
            {
                continue;
            }
            var m = new Vector3(k.KugelX, k.KugelY, k.KugelZ);
            var drin = true;
            foreach (var e in ebenen)
            {
                if (e.DistanceTo(m) > k.Halb)
                {
                    drin = false;
                    break;
                }
            }
            if (drin)
            {
                _fernNeu.Add(i);
            }
        }
        if (!_fernNeu.SetEquals(_fernSichtbar))
        {
            _fernSichtbar.Clear();
            _fernSichtbar.UnionWith(_fernNeu);
            // GP-27 Takt: das Fernnetz wurde bei jedem Wechsel der Menge im Sichtkegel neu gebaut (neuer Grafikpuffer im Messlauf
            // etwa einmal je Viertel-Drehung). Heute nur noch bei der Gegenprobe; sonst haengt das Fernnetz nur an den geladenen
            // Stadtteilen (Kaesten ausserhalb des Bilds zeichnet die Grafik ohnehin nicht, gleiches Bild)
            if (_g.TaktFernSichtkegel)
            {
                FernBauen();
            }
        }
    }

    private protected void FernVorbereiten(ShaderMaterial material)
    {
        if (_d is null)
        {
            return;
        }
        var i = _d.Netze.FindIndex(n => n.Art == 11);
        if (i < 0)
        {
            return;
        }
        var n = _d.Netze[i];
        var anzahl = n.Ecken.Length / 9;
        _fernLage = new Vector3[anzahl];
        _fernNormale = new Vector3[anzahl];
        _fernFarbe = new float[anzahl * 3];
        for (var e = 0; e < anzahl; e++)
        {
            var o = e * 9;
            _fernLage[e] = new Vector3(n.Ecken[o], n.Ecken[o + 1], n.Ecken[o + 2]);
            var nv = new Vector3(n.Ecken[o + 3], n.Ecken[o + 4], n.Ecken[o + 5]);
            _fernNormale[e] = nv.LengthSquared() > 1e-12f ? nv.Normalized() : Vector3.Up;
            _fernFarbe[e * 3] = n.Ecken[o + 6];
            _fernFarbe[(e * 3) + 1] = n.Ecken[o + 7];
            _fernFarbe[(e * 3) + 2] = n.Ecken[o + 8];
        }
        _fernIndizes = n.Indizes;
        _fern = new MeshInstance3D { MaterialOverride = material, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        AddChild(_fern);
        _koerper.Add(_fern);
    }

    // ---------- GU-15 Schritt 4 (Nachladen, Weisung GU-23): Netze der Stadtteile erst bauen, wenn sie nahe sind ----------

    /// <summary>Netze der Stadtteile erst bei Bedarf bauen (Spiel); aus = alles beim Aufbau wie bisher (Werkzeug).</summary>
    private protected bool _nachladen;

    /// <summary>Je Stadtteil: sind seine Netze fertig gerechnet (null = alle, z. B. Werkzeug oder ganz gerechnete Stadt)?</summary>
    private protected bool[]? _teilDa;

    private protected ShaderMaterial[] _stadtTeileMat = [];
    private bool _schattenAn;
    private readonly HashSet<int> _kachelNetze = [];

    /// <summary>Stadtteile, deren Netze auf der Grafikkarte liegen.</summary>
    private protected readonly HashSet<int> _gebaut = [];

    /// <summary>Dauer jedes Baus eines Stadtteils (ms, Bericht "Kachel bauen").</summary>
    private protected readonly List<double> _kachelBauMs = [];

    private protected bool KachelBereit(int k) => _teilDa is null || _teilDa[k];

    private protected IEnumerable<int> KachelNetze(int k)
    {
        var kk = _d!.Kacheln[k];
        return ((int[])[kk.FestMit, kk.FestOhne]).Concat(kk.HausMit).Concat(kk.HausOhne);
    }

    /// <summary>Baut die Netze eines fertigen Stadtteils (unsichtbar; KachelnAnwenden schaltet sie).</summary>
    private protected void KachelBauen(int k)
    {
        if (_d is null || !_gebaut.Add(k))
        {
            return;
        }
        var uhr = System.Diagnostics.Stopwatch.StartNew();
        foreach (var nr in KachelNetze(k))
        {
            // Platzhalter aus dem Aufbau (Stelle im Baum wie ohne Nachladen); schon gebaut (mit anderem Stadtteil geteilt): weiter
            if (_netzKnoten[nr] is not { } mi || mi.Mesh is not null)
            {
                continue;
            }
            var (mesh, flaechenTeile) = Netz(_d.Netze[nr], nr);
            if (mesh is null)
            {
                continue;
            }
            mi.Mesh = mesh;
            mi.CastShadow = _schattenAn ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off;
            for (var f = 0; f < flaechenTeile.Length; f++)
            {
                mi.SetSurfaceOverrideMaterial(f, _stadtTeileMat[flaechenTeile[f]]);
                _teilZahl[flaechenTeile[f]]++;
            }
        }
        _kachelBauMs.Add(uhr.Elapsed.TotalMilliseconds);
        _kachelBauJe[k] = Math.Max(_kachelBauJe.GetValueOrDefault(k), uhr.Elapsed.TotalMilliseconds);
    }

    /// <summary>GU-23 F3: laengstes Bauen je Stadtteil (ms), fuer den Messpunkt "Kachel bauen" der Testkarte.</summary>
    private protected readonly Dictionary<int, double> _kachelBauJe = [];

    /// <summary>Gibt die Netze eines Stadtteils frei (nur Netze, die kein anderer gebauter Stadtteil braucht).</summary>
    private protected void KachelFrei(int k)
    {
        if (_d is null || !_gebaut.Remove(k))
        {
            return;
        }
        var andere = _gebaut.SelectMany(KachelNetze).ToHashSet();
        var frei = new List<int>();
        foreach (var nr in KachelNetze(k))
        {
            if (andere.Contains(nr) || _netzKnoten[nr] is not { Mesh: not null } mi)
            {
                continue;
            }
            // der Platzhalter bleibt an seiner Stelle im Baum, nur das Netz geht
            mi.Mesh = null;
            mi.Visible = false;
            frei.Add(nr);
        }
        KachelFreigegeben(frei);
    }

    /// <summary>Nach dem Freigeben (Spiel: Durchsicht dieser Netze vergessen).</summary>
    private protected virtual void KachelFreigegeben(List<int> netze)
    {
    }

    /// <summary>
    /// Je Bild vor <see cref="KachelnAnwenden"/>: jeden fertigen Stadtteil im Nahkreis sofort, sonst hoechstens einen fertigen im
    /// Ring <c>Ladeplan.Vor</c> um die Figur bauen (der naechste zuerst) und hoechstens einen ueber <c>Ladeplan.VorWeg</c> freigeben
    /// (wie der Nachlader der App).
    /// </summary>
    private protected void KachelnNachladen()
    {
        if (!_nachladen || _d is null)
        {
            return;
        }
        int bauen = -1, frei = -1;
        float bauenAb = float.MaxValue;
        // Ringe nie enger als der Nahkreis (im Bildvergleich --nur-stadt ist er weiter als Ladeplan.Vor): sonst baute er einen
        // Stadtteil im Nahkreis und gaebe ihn im selben Bild wieder frei (Fund Godot-Lauf 93, Werkzeug gegen Spiel)
        var vor = Math.Max(Ladeplan.Vor, _d.Nah);
        var vorWeg = Math.Max(Ladeplan.VorWeg, _d.NahWeg);
        for (var i = 0; i < _d.Kacheln.Count; i++)
        {
            var a = _ohneDunst ? 0f : _d.Kacheln[i].Abstand(_ort.X, _ort.Z);
            // fertig, aber schon im Nahkreis und nicht gebaut (Sprung der Figur: Tuer, Bilderprobe, Ort-Wechsel): sofort bauen,
            // sonst stuende dort ein Loch (Boden und Flicken statt Haeusern); im Gehen baut der Ring Vor sie vorher
            if (!_gebaut.Contains(i) && a <= _d.Nah && KachelBereit(i))
            {
                KachelBauen(i);
                continue;
            }
            if (!_gebaut.Contains(i) && a <= vor && KachelBereit(i) && a < bauenAb)
            {
                (bauen, bauenAb) = (i, a);
            }
            else if (frei < 0 && _gebaut.Contains(i) && a > vorWeg)
            {
                frei = i;
            }
        }
        if (bauen >= 0)
        {
            KachelBauen(bauen);
        }
        if (frei >= 0)
        {
            KachelFrei(frei);
        }
    }

    /// <summary>Geladene Stadtteile nach der Figur nachfuehren und die Netze schalten (nur bei Aenderung, oder mit
    /// <paramref name="neu"/> nach einer Grafik-Aenderung).</summary>
    private protected void KachelnAnwenden(bool neu)
    {
        if (_d is null || _d.Kacheln.Count == 0)
        {
            return;
        }
        var geaendert = neu || _gruenAngewandt != _g.Gruen || _teilAngewandt != _g.Teil;
        for (var i = 0; i < _d.Kacheln.Count; i++)
        {
            // Weisung P12-978: ohne Dunst laedt das Werkzeug alle Stadtteile (sonst stuenden in der Ferne graue Fernkaesten)
            var a = _ohneDunst ? 0f : _d.Kacheln[i].Abstand(_ort.X, _ort.Z);
            // GU-15 Schritt 4: geladen nur, wenn die Netze gebaut sind (sonst zeigt er Boden, Flicken und Fernkaesten)
            if (a <= _d.Nah && (!_nachladen || _gebaut.Contains(i)) && _geladen.Add(i))
            {
                geaendert = true;
            }
            else if ((a > _d.NahWeg || (_nachladen && !_gebaut.Contains(i))) && _geladen.Remove(i))
            {
                geaendert = true;
            }
        }
        if (!geaendert)
        {
            return;
        }
        _gruenAngewandt = _g.Gruen;
        _teilAngewandt = _g.Teil;
        Ereignis(TaktEreignis.Stadtteile);
        var teil = _g.Teil;
        var sichtbar = new HashSet<int>();
        for (var i = 0; i < _d.Kacheln.Count; i++)
        {
            if (!_geladen.Contains(i) || teil is 1 or 4)
            {
                continue;
            }
            var k = _d.Kacheln[i];
            sichtbar.Add(_g.Gruen ? k.FestMit : k.FestOhne);
            if (teil == 2)
            {
                continue;
            }
            foreach (var h in _g.Gruen ? k.HausMit : k.HausOhne)
            {
                sichtbar.Add(h);
            }
        }
        // GP-25/26 Entwurf: Ersatz-Netze aus dem Ausleser (Schere: Stadtteil 22/23 statt 12/13, Boden 20 statt 10; Haeuser ohne
        // Auflagen 31 statt 1), nur wenn der Schalter an ist; sonst bleibt alles wie heute
        if (_g.Schere || _g.OhneAuflagen)
        {
            var ersatz = sichtbar.Select(i => Ersatz(i)).ToList();
            sichtbar.Clear();
            sichtbar.UnionWith(ersatz);
        }
        for (var i = 0; i < _netzKnoten.Length; i++)
        {
            if (_netzKnoten[i] is { } n && _d.Netze[i].Art is 12 or 13 or 1 or 22 or 23 or 31)
            {
                n.Visible = sichtbar.Contains(i);
            }
            else if (_netzKnoten[i] is { } flicken && _d.Netze[i].Art == 24)
            {
                // A 1.58.2 (Sammelliste 567): Flicken nur, solange sein Stadtteil nicht gezeigt wird
                var k = _flickenKachel.GetValueOrDefault(i, -1);
                flicken.Visible = teil != 4 && k >= 0 && (teil == 1 || !_geladen.Contains(k));
            }
            else if (_netzKnoten[i] is { } am && _d.Netze[i].Art == 4)
            {
                am.Visible = teil == 0;
            }
            else if (_netzKnoten[i] is { } boden && _d.Netze[i].Art is 10 or 20)
            {
                // GP-15 Untergrenze: Teil 4 = leere Szene (auch ohne Boden); GP-25: ausgeschnittener Boden (20) nur mit Schere
                // (Namen hier selbst laden: bei "nur Boden" ist keine Kachel sichtbar, Ersatz() lief dann nie; Fund 08.12.)
                ErsatzNamenLaden();
                var schereDa = _ersatzNamen.ContainsKey("boden:schere");
                boden.Visible = teil != 4 && (_d.Netze[i].Art == 20 ? _g.Schere : !(_g.Schere && schereDa));
            }
        }
        foreach (var (knoten, gruen) in _saetzeKnoten)
        {
            if (knoten is not null)
            {
                knoten.Visible = (!gruen || _g.Gruen) && teil == 0;
            }
        }
        FernBauen();
        _instanzenNeu = true;
        if (_fern is not null)
        {
            _fern.Visible = teil is not (1 or 4);
        }
    }

    /// <summary>Ein Netz aus den Fernkaesten aller nicht geladenen Stadtteile (gleiche Ecken, nur ihre Indexbereiche).</summary>
    private void FernBauen()
    {
        if (_fern is null || _d is null)
        {
            return;
        }
        var ix = new List<int>();
        for (var i = 0; i < _d.Kacheln.Count; i++)
        {
            var k = _d.Kacheln[i];
            if (!_geladen.Contains(i) && k.FernAnzahl > 0 && (!_g.TaktFernSichtkegel || _fernSichtbar.Contains(i)))
            {
                ix.AddRange(_fernIndizes.AsSpan(k.FernStart, k.FernAnzahl).ToArray());
            }
        }
        if (ix.Count == 0)
        {
            _fern.Mesh = null;
            return;
        }
        var arrays = new Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays.Eintragen(Mesh.ArrayType.Vertex, _fernLage);
        arrays.Eintragen(Mesh.ArrayType.Normal, _fernNormale);
        arrays.Eintragen(Mesh.ArrayType.Custom0, _fernFarbe);
        arrays.Eintragen(Mesh.ArrayType.Index, ix.ToArray());
        var schluessel = string.Join(",", ix.Count, _g.TaktFernSichtkegel ? string.Join(",", _fernSichtbar) : string.Join(",", _geladen.Order()));
        if (_fern.Mesh is not null && schluessel == _fernSchluessel)
        {
            return;
        }
        _fernSchluessel = schluessel;
        Ereignis(TaktEreignis.FernNeu);
        var mesh = new ArrayMesh();
        var format = (Mesh.ArrayFormat)((long)Mesh.ArrayCustomFormat.RgbFloat << (int)Mesh.ArrayFormat.FormatCustom0Shift);
        NetzFelder.Flaeche(mesh, Mesh.PrimitiveType.Triangles, arrays, format);
        _fern.Mesh = mesh;
    }
}
