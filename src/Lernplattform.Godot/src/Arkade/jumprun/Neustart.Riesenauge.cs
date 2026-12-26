using Godot;

namespace Lernplattform.GodotSpiel.Arkade.Jumprun;

/// <summary>Bild des Riesenauges (Ende der zweiten Welt), des Schalters auf dem Ruecken der Riesen und des Windes.</summary>
public sealed partial class Neustart
{
    /// <summary>Fuer den Strahl weicht das Auge so weit nach hinten aus.</summary>
    private const float AugeHinten = -3.4f;

    private MeshInstance3D? _klappe;

    private bool _schalterFrei;

    /// <summary>
    /// Der Schalter auf dem Ruecken: kann man ihn treffen, blinkt er hart und ein Lichtkegel steigt ueber ihm auf; sonst ist er dunkel (Weisung ARK-8).
    /// </summary>
    private void SchalterZeigen(bool frei)
    {
        _schalterFrei = frei;
        // der Knopf ist erst gebaut, wenn die zweite Welt steht; vorher gibt es nichts zu zeigen
        if (_knopf is MeshInstance3D { MaterialOverride: ShaderMaterial bild })
        {
            bild.SetShaderParameter("hell", frei ? 0.5f + (1.1f * Blinken) : 0.02f);
        }
    }

    /// <summary>
    /// Weisung ARK-30 (Nico: der Schalter blieb in der Luft stehen und glitschte beim Fliegen aus dem Boss heraus): Schalter und Klappe waren eigene
    /// Knoten der Welt, die jedes Bild an einen gerechneten Ort gesetzt wurden. Der Koerper bewegt sich aber auch mit seinen Knochen (Schuetteln, Gehen,
    /// Abschalten), und ausser Sicht wurde der Ort gar nicht mehr gesetzt. Darum haengt jedes solche Teil jetzt fest am Koerper: an seinem Knochen
    /// „Body“ (Modelle mit Gerippe) oder am Koerper selbst; Godot bewegt und verbirgt es mit ihm, in jedem Bild, auch ausser Sicht.
    /// <paramref name="ueberUrsprung"/> ist der Ort in Metern ueber dem Ursprung des Modells, wie es gerade steht (in Ruhe).
    /// </summary>
    private static T Anheften<T>(T teil, Node3D koerper, Vector3 ueberUrsprung) where T : Node3D
    {
        Node3D halter = koerper;
        var lage = koerper.GlobalTransform;
        if (koerper.FindChildren("*", "Skeleton3D", true, false).OfType<Skeleton3D>().FirstOrDefault() is { } gerippe && gerippe.FindBone("Body") is var k and >= 0)
        {
            halter = new BoneAttachment3D { Name = teil.Name + "Halter", BoneName = "Body" };
            gerippe.AddChild(halter);
            lage = gerippe.GlobalTransform * gerippe.GetBoneGlobalRest(k);
        }
        teil.Transform = lage.AffineInverse() * new Transform3D(Basis.Identity, koerper.GlobalPosition + ueberUrsprung);
        halter.AddChild(teil);
        return teil;
    }

    /// <summary>0 bis 1, gut drei Mal in der Sekunde, mit harten Kanten.</summary>
    private float Blinken => Math.Clamp(0.5f + (1.6f * MathF.Sin(_zeit * 20)), 0, 1);

    private delegate void Schein(Vector3 ort, float breit, float hoch, float winkel, Color farbe, int form);

    private void SchalterSchein(Schein dazu)
    {
        if (_knopf is null || !_knopf.IsVisibleInTree() || !_schalterFrei)
        {
            return;
        }
        var orange = new Color("ff7a1a");
        var o = _knopf.GlobalPosition + new Vector3(0, 0.3f, 0.6f);
        dazu(o, 1.7f, 1.7f, 0, orange with { A = 0.55f + (0.45f * Blinken) }, 3);
        // Lichtkegel nach oben und Ringe, die aufsteigen
        dazu(o + new Vector3(0, 1.5f, -0.1f), 1.7f, 0.5f, Mathf.Pi / 2, orange with { A = 0.35f + (0.35f * Blinken) }, 3);
        for (var i = 0; i < 2; i++)
        {
            var t = Mathf.PosMod((_zeit * 1.1f) + (i * 0.5f), 1);
            dazu(o + new Vector3(0, 0.2f + (t * 2.2f), 0), 0.55f - (0.25f * t), 0.07f, 0, orange with { A = 1 - t }, 1);
        }
    }

    private void RiesenaugeZeigen(int i, Gegner g, float dt)
    {
        var (n, spieler, jetzt) = _gegner[i];
        var hinten = g is { Aus: false, Blickt: Riesenauge.Zielt or Riesenauge.Strahlt } ? AugeHinten : 0;
        var zittern = !g.Aus && g.Blickt is Riesenauge.Erwacht or Riesenauge.Schuettelt or Riesenauge.Zielt ? 0.07f * MathF.Sin(_zeit * 60) : 0;
        var schweben = !g.Aus && g.Blickt is Riesenauge.Schwebt or Riesenauge.Zielt or Riesenauge.Strahlt ? 0.15f * MathF.Sin(_zeit * 2) : 0;
        n.Position = new(g.X + zittern + (_zuckt[i] * 0.8f * Math.Sign(g.X - _lauf.X)), g.Y + schweben, Mathf.MoveToward(n.Position.Z, hinten, dt * 7));
        // schaut dorthin, wo der Strahl trifft, sonst auf die Figur; liegt es am Boden, haengt der Blick
        var ziel = g.Blickt is Riesenauge.Zielt or Riesenauge.Strahlt ? new Vector3(g.StrahlX, g.Angabe.Y, 0) : g.Feuert ? new(g.ZielX, g.ZielY, 1.5f) : new(_lauf.X, _lauf.Y + 1, 2.5f);
        var weg = ziel - n.Position;
        var schlapp = g.Aus || g.Blickt is Riesenauge.Schlaeft or Riesenauge.Heiss or Riesenauge.Offen;
        var drehung = schlapp ? 0.5f * g.Richtung : Math.Clamp(MathF.Atan2(weg.X, weg.Z), -1.25f, 1.25f);
        var neigung = schlapp ? 0.45f : MathF.Atan2(-weg.Y, new Vector2(weg.X, weg.Z).Length());
        n.Rotation = new(Mathf.MoveToward(n.Rotation.X, neigung, dt * 5), Mathf.MoveToward(n.Rotation.Y, drehung, dt * 5), 0);
        var will = schlapp ? "" : g.Blickt == Riesenauge.Schuettelt ? "Hit" : g.Feuert || g.Blickt is Riesenauge.Zielt or Riesenauge.Strahlt ? "Charging" : "Idle";
        if (will != jetzt)
        {
            spieler = will.Length > 0 ? Station.Spielen(n, will, will == "Idle") ?? spieler : spieler;
            _gegner[i] = (n, spieler, will);
        }
        if (spieler is not null)
        {
            spieler.SpeedScale = dt <= 0 || schlapp ? 0 : 1;
        }
        // Klappe und Schalter haengen am Koerper (Anheften): sie schweben, zittern und schuetteln mit
        var offen = g.Aus || g.Blickt is Riesenauge.Offen or Riesenauge.Schuettelt;
        _klappe!.Visible = !offen;
        var heiss = g.Blickt == Riesenauge.Heiss;
        ((ShaderMaterial)_klappe.MaterialOverride).SetShaderParameter("hell", heiss ? 0.5f + (0.9f * (1 - (g.Klappe / (float)_werte.KlappeLeben))) + (0.25f * MathF.Sin(_zeit * 8)) : 0.05f);
        _knopf!.Visible = offen && !g.Aus;
        SchalterZeigen(g is { Aus: false, Blickt: Riesenauge.Offen });
    }

    /// <summary>Strahl des Riesenauges: erst eine duenne flackernde Linie zu der Stelle, an der er beginnt, dann der volle Strahl; am Boden ein heller Fleck.</summary>
    private void StrahlSchein(Gegner g, Vector3 auge, Action<Vector3, Vector3, float, Color> strich, Schein dazu, Action<Vector3, float, Color> fleck)
    {
        var orange = new Color("ff6a1a");
        var unten = new Vector3(g.StrahlX, g.Angabe.Y + 0.03f, 0);
        if (g.Blickt == Riesenauge.Zielt)
        {
            var w = 1 - (g.TutNoch / 1.1f);
            strich(auge, unten, 0.05f + (0.05f * Blinken), orange with { A = 0.4f + (0.5f * Blinken) });
            dazu(auge + new Vector3(0, 0, 0.3f), 0.3f + (1.1f * w), 0.3f + (1.1f * w), _zeit * 5, orange, w > 0.7f ? 2 : 0);
            fleck(unten, 0.5f + w, orange with { A = 0.5f + (0.5f * Blinken) });
        }
        else if (g.Blickt == Riesenauge.Strahlt)
        {
            strich(auge, unten, 0.62f, orange with { A = 0.55f });
            strich(auge + new Vector3(0, 0, 0.05f), unten, 0.24f, new Color("ffc070"));
            dazu(auge + new Vector3(0, 0, 0.3f), 1.2f, 1.2f, _zeit * 9, orange, 2);
            fleck(unten, 2, orange);
            dazu(unten + new Vector3(0, 0.25f, 0.3f), 0.8f + (0.15f * MathF.Sin(_zeit * 50)), 0.6f, 0, new Color("ffb050"), 2);
        }
        else if (g.Blickt == Riesenauge.Heiss)
        {
            // ueberhitzt: Dampf steigt auf
            for (var i = 0; i < 5; i++)
            {
                var t = Mathf.PosMod((_zeit * 0.7f) + (i * 0.2f), 1);
                dazu(new(g.X + (1.1f * (((i * 0.618f) % 1 * 2) - 1)), g.Y + 0.6f + (t * 2.2f), 0.9f), 0.35f + (0.5f * t), 0.35f + (0.5f * t), 0, new Color("e8eefc") with { A = 0.7f * (1 - t) }, 3);
            }
        }
    }

    /// <summary>Wind zeigt sich als waagrechte Striche und fliegende Blaetter, so stark, wie er gerade blaest.</summary>
    private void WindSchein(Schein dazu)
    {
        foreach (var w in _level.Winde)
        {
            var (von, bis, stark) = (Math.Max(w.Von, _lauf.X - Sichtweite), Math.Min(w.Bis, _lauf.X + Sichtweite), w.Staerke(_lauf.Zeit));
            if (bis - von < 1 || stark <= 0)
            {
                continue;
            }
            var (anzahl, hoch) = (Math.Clamp((int)((bis - von) * 0.9f), 3, 22), Math.Min(w.Oben, w.Unten + 9) - w.Unten);
            for (var i = 0; i < anzahl; i++)
            {
                // je Strich eine feste Hoehe; er durchlaeuft den ganzen Bereich und wird an den Raendern duenner
                var weit = w.Bis - w.Von;
                var x = w.Von + Mathf.PosMod((i * 0.618f * weit) + (_zeit * w.Tempo * (2.2f + (0.25f * (i % 4)))), weit);
                if (x < von || x > bis)
                {
                    x = von + Mathf.PosMod(x - von, bis - von);
                }
                var (y, rand) = (w.Unten + 0.3f + (hoch * ((i * 0.7549f) % 1)), Math.Clamp(Math.Min(x - w.Von, w.Bis - x) / 1.5f, 0, 1));
                if (i % 4 == 3)
                {
                    dazu(new(x, y + (0.3f * MathF.Sin((_zeit * 5) + i)), 0.8f), 0.17f, 0.08f, (_zeit * 7) + i, new Color("8cc152") with { A = stark * rand }, 1);
                }
                else
                {
                    dazu(new(x, y, i % 2 == 0 ? -1.2f : 0.9f), 1.1f, 0.045f, 0, new Color("d8f2ff") with { A = 0.6f * stark * rand }, 1);
                }
            }
        }
    }

    /// <summary>So weit (m) hoert man Wind vor seinem Bereich.</summary>
    private const float WindHoerbar = 8;

    /// <summary>Wind und Strahl sind zu hoeren, solange sie da sind; steht das Spiel, ist es still.</summary>
    private void KlangDauern(float dt)
    {
        var (wind, strahl) = (0f, false);
        if (!_anzeige.Steht && !_lauf.Geschafft)
        {
            foreach (var w in _level.Winde)
            {
                var weg = Math.Max(0, Math.Max(w.Von - _lauf.X, _lauf.X - w.Bis));
                wind = Math.Max(wind, w.Staerke(_lauf.Zeit) * Math.Max(0, 1 - (weg / WindHoerbar)));
            }
            strahl = _lauf.Gegner.Any(g => g is { IstRiesenauge: true, Aus: false, Blickt: Riesenauge.Strahlt });
        }
        _klang.Dauern(Klang.Wind, wind * 0.6f, dt);
        _klang.Dauern(Klang.Strahl, strahl ? 0.6f : 0, dt);
    }

    // ---------- Probe: wie stark spuert man einen Treffer? ----------

    private bool _trefferprobe;
    private Was? _trefferWas;
    private float _trefferSteht, _trefferWackelt, _trefferSeit;

    /// <summary>Misst je Ereignis, wie lange die Regeln stehen (ms) und wie weit die Kamera ausschlaegt (cm); <c>Karte</c> und <c>Zelle</c> sind die Gegenprobe.</summary>
    private void TrefferMerken(Was was)
    {
        if (_trefferprobe && was is Was.Kopfsprung or Was.Getroffen or Was.RieseTreffer or Was.RiesePrallt or Was.RieseAus or Was.Explosion or Was.GegnerTreffer or Was.KlappeAuf or Was.Bricht or Was.Stampfer or Was.Presse or Was.Strahl or Was.StrahlLaedt
            or Was.RieseWach or Was.RieseScharrt or Was.Ziel or Was.Karte or Was.Zelle)
        {
            // zwei Ereignisse im selben Bild (letzter Treffer, dann aus): es zaehlt nur das zweite. Gegenproben nur bei ruhiger Kamera
            if (_trefferSeit <= 0)
            {
                _trefferWas = null;
            }
            TrefferMelden();
            if (_wackeln > 0 && was is Was.Karte or Was.Zelle)
            {
                return;
            }
            (_trefferWas, _trefferSteht, _trefferWackelt, _trefferSeit) = (was, 0, 0, 0);
        }
    }

    private void TrefferMessen(float dt, bool steht, float schub)
    {
        if (!_trefferprobe || _trefferWas is null)
        {
            return;
        }
        _trefferSteht += steht ? dt : 0;
        _trefferWackelt = Math.Max(_trefferWackelt, Math.Abs(schub));
        if ((_trefferSeit += dt) > 0.8f)
        {
            TrefferMelden();
        }
    }

    private void TrefferMelden()
    {
        if (_trefferWas is { } w)
        {
            GD.Print($"TREFFER {w}: steht {_trefferSteht * 1000:0} ms, Kamera schlaegt {_trefferWackelt * 100:0.0} cm aus");
        }
        _trefferWas = null;
    }
}
