using Godot;

namespace Lernplattform.GodotSpiel.Arkade.Jumprun;

/// <summary>
/// Weisungen ARK-40/42: Bild der drei neuen Gegner. Je Gegner ein Netz (<see cref="Formen.Laeufer"/>, <see cref="Formen.Schilddrohne"/>,
/// <see cref="Formen.Spaeher"/>), dazu der Lichtkegel der Suchdrohne und die Kuppel der Schilddrohne (je ein durchsichtiges Netz). Wohin sie
/// gehen, was sie sehen und wen sie schuetzen, sagen allein die Regeln (<see cref="Lauf"/>); hier wird es nur gezeigt.
/// </summary>
public sealed partial class Neustart
{
    /// <summary>Je Suchdrohne ihr Kegel, je Schilddrohne die Kuppel ueber ihrem Schuetzling (Index des Gegners).</summary>
    private readonly Dictionary<int, MeshInstance3D> _kegel = [], _kuppel = [];

    private static readonly Aabb Ueberall2 = new(new(-1000, -1000, -1000), new(2000, 2000, 2000));

    private Node3D NeuerGegner(GegnerAngabe g)
    {
        var i = _gegner.Count;
        var (netz, shader) = g.Art switch
        {
            "laeufer" => (Formen.Laeufer(), "laeufer"),
            "schilddrohne" => (Formen.Schilddrohne(), "form"),
            _ => (Formen.Spaeher(), "form"),
        };
        var n = new MeshInstance3D { Name = g.Art, Mesh = netz, MaterialOverride = _station.Shader(shader), Position = new(g.Von, g.Y, 0) };
        _welt.AddChild(n);
        if (g.Art == "spaeher")
        {
            var kegel = new MeshInstance3D { Name = "Kegel", Mesh = Formen.Kegel(), MaterialOverride = _station.Shader("kegel"), CustomAabb = Ueberall2, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
            // der Kegel rechnet in Weltmetern: er haengt am Gegner nur, damit er mit ihm sichtbar ist
            n.AddChild(kegel);
            _kegel[i] = kegel;
        }
        if (g.Art == "schilddrohne")
        {
            var kuppel = new MeshInstance3D { Name = "Kuppel", Mesh = Formen.Schild(), MaterialOverride = _station.Shader("kuppel"), Visible = false, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
            _welt.AddChild(kuppel);
            _kuppel[i] = kuppel;
        }
        return n;
    }

    /// <summary>Wie hoch die Kuppel ueber dem Boden des Geschuetzten ihre Mitte hat (sie liegt als Halbkugel darueber).</summary>
    private static float KuppelHoch(Gegner g) => (g.Oben - g.Y) * 0.45f;

    /// <summary>Kuppeln: sichtbar, solange die Drohne und ihr Schuetzling da sind; sie flackert kurz, wenn ein Schuss abprallt.</summary>
    private void KuppelnZeigen()
    {
        foreach (var (i, kuppel) in _kuppel)
        {
            var d = _lauf.Gegner[i];
            var s = d.Schuetzling >= 0 ? _lauf.Gegner[d.Schuetzling] : null;
            kuppel.Visible = !d.Aus && s is { Aus: false } && Math.Abs(s.X - _lauf.X) < Sichtweite + 2;
            if (kuppel.Visible)
            {
                var (breit, hoch) = (s!.Halb + 0.45f, s.Oben - s.Y + 0.35f);
                kuppel.Position = new(s.X, s.Y, 0);
                kuppel.Basis = new Basis(new(breit / 0.95f, 0, 0), new(0, 0, breit / 0.95f), new(0, hoch / 0.95f, 0));
                kuppel.SetInstanceShaderParameter("staerke", 0.8f + (0.2f * MathF.Sin(_zeit * 3)) + (_zuckt[d.Schuetzling] * 4));
            }
        }
    }

    private void NeuenZeigen(int i, Gegner g, Node3D n, float dt)
    {
        var zuck = _zuckt[i] / 0.12f * 0.15f * Math.Sign(g.X - _lauf.X);
        var schweben = g.Fliegt ? 0.1f * MathF.Sin((_zeit * 2.2f) + i) : 0;
        n.Position = new(g.X + zuck, g.Y + schweben, 0);
        // wie die Krabbler: zur Laufrichtung, etwas zur Kamera gedreht, damit man Gesicht, Kanone und Schildplatte sieht
        var soll = g.Richtung * Formen.ZurLaufrichtung(g.Angabe.Art);
        var (neigen, kippen) = (0f, 0f);
        if (g.IstLaeufer)
        {
            var m = (MeshInstance3D)n;
            var laeuft = g.AmBoden && !g.Feuert && !g.Aus;
            if (laeuft && dt > 0)
            {
                _schritt[i] = _schritt.GetValueOrDefault(i) + (dt * _werte.LaeuferTempo * 3.2f);
            }
            m.SetInstanceShaderParameter("schritt", _schritt.GetValueOrDefault(i));
            m.SetInstanceShaderParameter("weit", laeuft ? Formen.LaeuferSchwung : 0);
            m.SetInstanceShaderParameter("hocke", g.Aus ? Formen.LaeuferAusAnziehen : g.AmBoden ? 0 : Formen.LaeuferAnziehen);
            m.SetInstanceShaderParameter("heben", Formen.LaeuferHeben);
            // abgeschaltet sichtbar aus: Visier und Muendungslicht dunkel (ARK-58)
            m.SetInstanceShaderParameter("aus", g.Aus ? 1f : 0f);
            // im Sprung etwas geneigt; abgeschaltet knicken die Beine ein, und er sackt ab, bis die Fuesse auf dem Boden stehen
            kippen = g.Aus || g.AmBoden ? 0 : -Formen.LaeuferSprungNeigung;
            if (g.Aus)
            {
                n.Position = new(g.X, g.Y - Formen.LaeuferAusTief, 0);
            }
        }
        else if (g.IstSpaeher)
        {
            neigen = 0.17f;
            var (lx, ly, fl, l, r) = _lauf.Kegel(g);
            var kegel = _kegel[i];
            kegel.Visible = !g.Aus;
            kegel.SetInstanceShaderParameter("lampe", new Vector2(lx, ly + schweben));
            kegel.SetInstanceShaderParameter("flaeche", fl);
            kegel.SetInstanceShaderParameter("kanten", new Vector2(l, r));
            kegel.SetInstanceShaderParameter("sieht", g.Sieht || g.Feuert ? 1f : 0f);
        }
        n.Rotation = new(Mathf.MoveToward(n.Rotation.X, neigen, dt * 6), Mathf.MoveToward(n.Rotation.Y, soll, dt * (g.IstSchilddrohne ? 4 : 8)), Mathf.MoveToward(n.Rotation.Z, kippen * g.Richtung, dt * 6));
    }

    /// <summary>Phase des Laufens je Laeufer (Bild allein, die Regeln kennen sie nicht).</summary>
    private readonly Dictionary<int, float> _schritt = [];
}
