using Godot;

namespace Lernplattform.GodotSpiel.Arkade.Jumprun;

/// <summary>
/// Weisung ARK-89: bewegtes Bild der vierten Welt (Huelle) und der fuenften (Gedanken von NULL). Wo etwas ist und wen es trifft, sagen allein die Regeln
/// (<see cref="Lauf"/>). Alles Gleichartige liegt in einem Stapel (<see cref="MultiMesh"/>) oder im Schein: ein Zeichenaufruf je Art, nicht je Ding.
/// </summary>
public sealed partial class Neustart
{
    private MultiMesh? _meteore, _einsen, _nullen;
    private readonly List<(Sturm Regel, MeshInstance3D Bild, ShaderMaterial Farbe)> _stuerme = [];
    private Figur? _kopie;

    /// <summary>So lange (s) ist der letzte Wechsel von Nullen und Einsen her (nur Bild).</summary>
    private float _bitSeit = 9;

    /// <summary>Wo die Laufkatze haengt, an der der Greifarm faehrt.</summary>
    private float _katze;

    private MultiMesh Stapel(Mesh netz, int anzahl, string shader)
    {
        var m = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = netz, InstanceCount = anzahl, VisibleInstanceCount = 0 };
        _welt.AddChild(new Stapelbild { Multimesh = m, MaterialOverride = _station.Shader(shader), CustomAabb = Ueberall, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        return m;
    }

    private void Welt4Bauen(string grafik)
    {
        (_meteore, _einsen, _nullen, _kopie, _bitSeit) = (null, null, null, null, 9);
        _stuerme.Clear();
        if (_level.Meteore.Count > 0)
        {
            _meteore = Stapel(Formen.Meteorit(), _level.Meteore.Count, "form");
        }
        if (_level.Bits.Count > 0)
        {
            (_einsen, _nullen) = (Stapel(Formen.Bit(true), _level.Bits.Count, "form"), Stapel(Formen.Bit(false), _level.Bits.Count, "glas"));
        }
        foreach (var s in _level.Stuerme)
        {
            var farbe = _station.Shader("sturm");
            var daecher = _level.Platten.Where(p => p.X + (p.Breite / 2) > s.Von && p.X - (p.Breite / 2) < s.Bis).Select(p => new Vector3(p.X - (p.Breite / 2), p.X + (p.Breite / 2), p.Y - 0.1f)).ToArray();
            // eigener Wert, erst nach dem Aufruf freigegeben: Godots Anbindung haelt ein uebergebenes Feld nicht fest (siehe NetzFelder)
            using Variant dach = daecher.Concat(Enumerable.Repeat(Vector3.Zero, 24 - daecher.Length)).ToArray();
            farbe.SetShaderParameter("dach", dach);
            farbe.SetShaderParameter("daecher", daecher.Length);
            var n = new MeshInstance3D { Name = "Sturm", Mesh = ArkadeFesthalten.Halten(new QuadMesh { Size = Vector2.One }), MaterialOverride = farbe, Visible = false, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
            _welt.AddChild(n);
            _stuerme.Add((s, n, farbe));
        }
        if (_level.Kopie > 0)
        {
            _kopie = new Figur(Kontext.Figur?.Invoke(), _werte.Waffen, grafik, true, Draussen);
            _welt.AddChild(_kopie);
            var rot = _station.Shader("kopie");
            foreach (var m in _kopie.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>())
            {
                m.MaterialOverride = rot;
            }
        }
    }

    /// <summary>So hoch reicht die Lichtbahn des Sonnensturms ueber das Bild hinaus.</summary>
    private const float SturmHoch = 26;

    /// <summary>So lange (in m Weg) sieht man einen Meteor kommen; er faellt schraeg von rechts.</summary>
    private const float MeteorWeg = 26;

    /// <summary>Er kommt aus der Tiefe und ist erst beim Einschlag auf dem Weg: vorher trifft er nicht, also fliegt er auch nicht durch die Figur.</summary>
    private static readonly Vector3 MeteorVon = new Vector3(0.5f, 1, -1.7f).Normalized();

    private static Vector3 MeteorOrt(Meteor m, float naht) => new Vector3(m.X, m.Y + 0.5f, 0) + (MeteorVon * MeteorWeg * (1 - naht));

    private void Welt4Zeigen(float dt)
    {
        var (zeit, hier) = (_lauf.Zeit, _lauf.X);
        foreach (var (s, bild, farbe) in _stuerme)
        {
            var bahn = s.Bahn(zeit);
            bild.Visible = bahn is { } da && da.R > hier - Sichtweite - 3 && da.L < hier + Sichtweite + 3;
            if (bild.Visible)
            {
                var (l, r) = bahn!.Value;
                bild.Transform = new(Basis.FromScale(new(Math.Max(0.01f, r - l), SturmHoch, 1)), new((l + r) / 2, s.Unten - 1 + (SturmHoch / 2), 1));
                farbe.SetShaderParameter("zeit", zeit);
            }
        }
        if (_meteore is not null)
        {
            var n = 0;
            foreach (var m in _level.Meteore)
            {
                if (m.Naht(zeit) is > 0 and var naht && Math.Abs(m.X - hier) < Sichtweite + 6)
                {
                    _meteore.SetInstanceTransform(n++, new(Basis.FromEuler(new(0, 0, 0.12f * MathF.Sin((zeit * 9) + m.X))), MeteorOrt(m, naht)));
                }
            }
            _meteore.VisibleInstanceCount = n;
        }
        if (_einsen is not null)
        {
            _bitSeit += dt;
            var (eins, nichts) = (0, 0);
            // nach dem Wechsel springen die Bloecke kurz auf ihre Groesse
            var gross = 1 + (0.12f * Math.Max(0, 1 - (_bitSeit / 0.18f)));
            for (var i = 0; i < _level.Bits.Count; i++)
            {
                var b = _level.Bits[i];
                if (Math.Abs(b.X - hier) > Sichtweite + 2)
                {
                    continue;
                }
                var lage = new Transform3D(Basis.FromScale(new(b.Breite / 2.2f, gross, gross)), new(b.X, b.Y, 0));
                if (_lauf.BitTraegt(i))
                {
                    _einsen.SetInstanceTransform(eins++, lage);
                }
                else
                {
                    _nullen!.SetInstanceTransform(nichts++, lage);
                }
            }
            (_einsen.VisibleInstanceCount, _nullen!.VisibleInstanceCount) = (eins, nichts);
        }
        if (_kopie is not null && _lauf.Doppel is { } d)
        {
            _kopie.Zeigen(Figur.Haltung.Von(d, d.Rutscht ? _werte.RutschHoehe : Lauf.Groesse), new(d.X, d.Y, -0.35f), dt, false);
            // am Anfang steht sie noch in der Figur: erst zu sehen, wenn sie ein Stueck auseinander sind
            _kopie.Visible = new Vector2(d.X - _lauf.X, d.Y - _lauf.Y).Length() > 0.5f;
        }
    }

    /// <summary>Wagen stehen auf ihren Schienen, zerfallende Pakete zittern erst und sind dann weg.</summary>
    private void BahnZustand(int i, Node3D n)
    {
        n.Visible = _lauf.BahnDa(i);
        if (_lauf.BahnZerfall(i) is > 0 and var zerfall)
        {
            n.Position += new Vector3(0.07f * zerfall * MathF.Sin(_lauf.Zeit * 70), 0.05f * zerfall * MathF.Sin(_lauf.Zeit * 83), 0);
        }
    }

    // ---------- Schein ----------

    private void Welt4Schein(Schein dazu, Action<Vector3, float, float, Color, int> flach, Vector3 ort)
    {
        var (zeit, hier) = (_lauf.Zeit, _lauf.X);
        var (rot, gold, tuerkis) = (new Color("ff3020"), new Color("ffb04a"), new Color("2fe6d6"));
        foreach (var (s, _, _) in _stuerme)
        {
            if (s.Warnt(zeit) && Math.Abs(s.Von - hier) < Sichtweite + 2)
            {
                // der Rand des Feldes glimmt, dort kommt die Bahn herein
                var w = 0.5f + (0.5f * MathF.Sin(zeit * 14));
                dazu(new(s.Von, s.Unten + 5, 0.9f), 6, 0.5f + (0.3f * w), Mathf.Pi / 2, gold with { A = 0.5f + (0.4f * w) }, 1);
            }
        }
        foreach (var m in _level.Meteore)
        {
            if (m.Naht(zeit) is not (> 0 and var naht) || Math.Abs(m.X - hier) > Sichtweite + 4)
            {
                continue;
            }
            // Zielkreis am Boden, der sich zuzieht, und der Schweif
            flach(new(m.X, m.Y + 0.05f, 0), Meteor.Radius * (1.7f - (0.7f * naht)), 1, rot, 4);
            flach(new(m.X, m.Y + 0.04f, 0), Meteor.Radius, 1, rot with { A = 0.4f + (0.6f * naht) }, 3);
            var o = MeteorOrt(m, naht) + new Vector3(0, 0, -0.3f);
            for (var i = 0; i < 9; i++)
            {
                // nach hinten kleiner und roter, mit leichtem Flackern
                var gross = (1.25f - (0.11f * i)) * (1 + (0.12f * MathF.Sin((zeit * 31) + (i * 2.1f))));
                dazu(o + (MeteorVon * (0.35f + (0.72f * i))) - new Vector3(0, 0, 0.01f * i), gross, gross, 0, new Color("ffc860").Lerp(new("ff3a10"), Math.Min(1, i / 5f)) with { A = 1 - (0.08f * i) }, 3);
            }
        }
        foreach (var f in _level.Luefter.Where(f => f.Art == "funk" && Math.Abs(f.X - hier) < Sichtweite))
        {
            FunkSchein(f, dazu, flach);
        }
        for (var i = 0; i < _level.Knoepfe.Count; i++)
        {
            var k = _level.Knoepfe[i];
            if (Math.Abs(k.X - hier) < Sichtweite && _lauf.KnopfGedrueckt(i))
            {
                var c = i % 2 == 0 ? new Color("ff4070") : new Color("38d8f0");
                flach(new(k.X, k.Y + 0.12f, 0), 1.25f, 1, c, 4);
                dazu(new(k.X, k.Y + 0.9f, -0.6f), 1, 1.3f, 0, c with { A = 0.8f }, 3);
            }
        }
        if (_lauf.Farbe.Length > 0)
        {
            // der Schild traegt die Farbe: ein Ring um die Figur und ein Schein dahinter
            var c = Station.Feuerfarbe(_lauf.Farbe);
            var mitte = ort + new Vector3(0, _lauf.Hoehe / 2, 0);
            dazu(mitte + new Vector3(0, 0, 0.6f), 1.15f, 1.25f, 0, c with { A = 0.55f + (0.15f * MathF.Sin(_zeit * 4)) }, 4);
            dazu(mitte + new Vector3(0, 0, -0.6f), 1.5f, 1.6f, 0, c with { A = 0.75f }, 3);
        }
        for (var i = 0; i < _level.Dinge.Count; i++)
        {
            if (_level.Dinge[i] is { Art: "blume" } b && Math.Abs(b.X - hier) < Sichtweite)
            {
                dazu(new(b.X + 0.1f, b.Y + 2.3f, -1.6f), 1.2f, 1.2f, 0, new Color("ff8ac0") with { A = _lauf.DingFertig[i] ? 1 : 0.55f + (0.25f * MathF.Sin(_zeit * 3)) }, 3);
            }
        }
        for (var i = 0; i < _level.Bahnen.Count; i++)
        {
            if (_level.Bahnen[i] is not { Art: "wagen" } w || Math.Abs(_station.Bahnen[i].Position.X - hier) > Sichtweite)
            {
                continue;
            }
            var (x, y) = _lauf.BahnOrt(i);
            if (Math.Abs(x - _lauf.BahnOrt(i, 1).X) < 0.002f)
            {
                continue;
            }
            // Funken an den Raedern, solange er faehrt
            for (var k = 0; k < 12; k++)
            {
                var t = Mathf.PosMod((zeit * 4.3f) + (k * 0.377f), 1);
                var rad = new[] { -0.33f, -0.14f, 0.14f, 0.33f }[k % 4] * w.Breite;
                dazu(new(x + rad - 0.25f - (1.1f * t), y - 0.8f + (0.5f * t * ((k * 0.618f) % 1)), 1.35f), 0.2f, 0.03f, -0.2f, gold with { A = 1 - t }, 1);
            }
        }
        if (_lauf.Gegner.FirstOrDefault(g => g.IstGreifer) is { Aus: false } arm)
        {
            ArmSchein(dazu, (o, breit, f) => flach(o + new Vector3(0, 0.02f, 0), breit, 0.55f, f, 3));
            if (_lauf.GreiferOffen(arm))
            {
                // jetzt ist das Auge offen: hierhin schiessen
                dazu(new(arm.X, arm.Y + GreiferAugeHoch, 1.2f), 0.75f, 0.75f, 0, tuerkis with { A = 0.6f + (0.4f * Blinken) }, 4);
            }
        }
    }

    /// <summary>Funkstrahl: eine Saeule aus Licht mit Ringen, die nach oben laufen; vorher flimmert er am Sender.</summary>
    private void FunkSchein(Luefter f, Schein dazu, Action<Vector3, float, float, Color, int> flach)
    {
        var (zeit, cyan) = (_lauf.Zeit, new Color("4fe0ff"));
        if (!f.Laeuft(zeit))
        {
            var w = f.Warnt(zeit) ? 0.5f + (0.5f * MathF.Sin(zeit * 40)) : 0.15f;
            flach(new(f.X, f.Y + 0.14f, 0), f.Halb, 1, cyan with { A = w }, 4);
            return;
        }
        var an = f.Warnt(zeit) ? 0.45f + (0.35f * MathF.Sin(zeit * 40)) : 1;
        dazu(new(f.X, f.Y + (f.Hoehe / 2), -0.5f), f.Hoehe / 2, f.Halb * 1.5f, Mathf.Pi / 2, cyan with { A = 0.85f * an }, 3);
        dazu(new(f.X, f.Y + (f.Hoehe / 2), -0.45f), f.Hoehe * 0.55f, f.Halb * 0.7f, Mathf.Pi / 2, cyan with { A = 0.8f * an }, 3);
        for (var i = 0; i < 6; i++)
        {
            var t = Mathf.PosMod((zeit * f.Tempo / f.Hoehe) + (i / 6f), 1);
            var ring = cyan with { A = an * Math.Min(1, 4 * (1 - t)) };
            // als flache Ellipse zur Kamera: so sieht man den Ring auch von der Seite
            dazu(new(f.X, f.Y + (t * f.Hoehe), 0.6f), f.Halb, f.Halb * 0.24f, 0, ring, 4);
        }
    }

    // ---------- Haftlaeufer ----------

    private void HaftlaeuferZeigen(int i, Gegner g, float dt)
    {
        var (n, spieler, jetzt) = _gegner[i];
        // um die Kante der Platte: der Winkel laeuft von 0 (oben) bis Pi (kopfueber) und zurueck
        var halb = 1 - (g.Wende / _werte.HaftWende);
        var weg = g.Wende <= 0 ? 0 : g.Wende > _werte.HaftWende / 2 ? halb : halb - 1;
        var winkel = ((g.Kopfunter ? 1 : 0) + weg) * Mathf.Pi;
        // vor der Haelfte geht er noch in Richtung der Kante, danach schon zurueck
        var kante = g.Wende <= 0 ? 0 : g.Wende > _werte.HaftWende / 2 ? g.Richtung : -g.Richtung;
        var dicke = Umriss.PlatteUnten / 2;
        var (s, c) = MathF.SinCos(winkel);
        var bogen = g.Wende <= 0 ? 0 : Math.Abs(s) * 0.45f;
        var zuck = _zuckt[i] / 0.12f * 0.12f * Math.Sign(g.X - _lauf.X);
        n.Position = g.Aus ? new(g.X, g.Y, 0) : new(g.X + zuck + (kante * bogen), g.Angabe.Y - dicke + (dicke * c), 0);
        var blick = (g.Kopfunter ? -g.Richtung : g.Richtung) * ((Mathf.Pi / 2) - 0.35f);
        _haftBlick[i] = Mathf.MoveToward(_haftBlick.GetValueOrDefault(i, blick), blick, g.Wende > 0 ? 99 : dt * 8);
        n.Basis = (Basis.FromEuler(new(0, 0, -winkel * (kante == 0 ? 1 : kante))) * Basis.FromEuler(new(0, _haftBlick[i], 0))).Scaled(Vector3.One * HaftGross);
        var will = g.Aus ? "TurnOff" : g.Feuert ? "Charge" : "Walk";
        if (will != jetzt)
        {
            spieler = Station.Spielen(n, will, will == "Walk") ?? spieler;
            _gegner[i] = (n, spieler, will);
        }
        if (spieler is not null)
        {
            spieler.SpeedScale = dt <= 0 ? 0 : 1;
        }
    }

    /// <summary>Kleiner als die Krabbler, damit er in den Umriss der Regeln passt.</summary>
    private const float HaftGross = 0.65f;

    private readonly Dictionary<int, float> _haftBlick = [];

    // ---------- Greifarm ----------

    /// <summary>Mitte des Auges ueber den Fingerspitzen.</summary>
    private const float GreiferAugeHoch = Lauf.ArmHoch - 0.8f;

    private Node3D GreiferBauen(GegnerAngabe g)
    {
        Gliedmassen(1, Formen.GreiferHand(Lauf.ArmHalb, Lauf.ArmHoch));
        _auge = new MeshInstance3D { Name = "Auge", Mesh = Formen.GreiferAuge(), MaterialOverride = _station.Shader("form"), Position = new((g.Von + g.Bis) / 2, g.Y + Lauf.GreiferHoch, 0) };
        _welt.AddChild(_auge);
        return _auge;
    }

    /// <summary>Die Hand haengt an zwei Gliedern unter einer Laufkatze, die ihr oben auf der Schiene nachfaehrt.</summary>
    private void GreiferZeigen(int i, Gegner g, float dt)
    {
        var wach = !g.Aus && g.Tut != Riese.Schlaeft;
        var arm = _lauf.Arm;
        var ruhe = new Vector3(g.X, g.Angabe.Y + (wach ? Lauf.GreiferHoch : Lauf.GreiferHoch - 1.5f), g.Aus ? -3 : 0);
        var ueber = new Vector3(arm.X, arm.Y + Lauf.GreiferHoch, 0);
        // kurz vor dem Schlag haelt er still und zittert, die Finger gespannt
        var zittern = arm.Tut == Greifarm.Zielt && arm.Noch < 0.45f ? 0.06f * MathF.Sin(_zeit * 55) : 0;
        var (soll, schnell) = arm.Tut switch
        {
            Greifarm.Zielt => (ueber + new Vector3(zittern, 0, 0), 30f),
            Greifarm.Schlaegt => (ueber.Lerp(new(arm.X, arm.Y, 0), 1 - (arm.Noch / Lauf.ArmFall)), 999f),
            Greifarm.Steckt => (new Vector3(arm.X, arm.Y, 0), 999f),
            Greifarm.Hebt => (new Vector3(arm.X, arm.Y, 0).Lerp(ueber, 1 - Math.Clamp(arm.Noch / Lauf.ArmHebt, 0, 1)), 999f),
            _ => (ruhe, 9f),
        };
        _haende[0] = _haende[0] == Vector3.Zero ? soll : _haende[0].MoveToward(soll, dt * schnell);
        var hand = _haende[0] + new Vector3(_zuckt[i] * 0.6f * Math.Sign(g.X - _lauf.X), 0, 0);
        var seite = hand.X < (g.Angabe.Von + g.Angabe.Bis) / 2 ? 1 : -1;
        _katze = _katze == 0 ? hand.X + (seite * 3.4f) : Mathf.Lerp(_katze, hand.X + (seite * 3.4f), 1 - MathF.Exp(-dt * 2.5f));
        var schulter = new Vector3(_katze, g.Angabe.Y + 11.2f, -5.4f);
        var gelenk = hand + new Vector3(0, Lauf.ArmHoch - 0.1f, -0.1f);
        var ellbogen = ((schulter + gelenk) / 2) + new Vector3(Math.Sign(_katze - hand.X) * 1.6f, 0.4f, -0.6f);
        var gelb = new Color("ffd070");
        Glied(0, schulter, ellbogen, 2, gelb);
        Glied(1, ellbogen, gelenk, 1.7f, gelb);
        Gelenk(0, schulter, 2.2f, Colors.White);
        Gelenk(1, ellbogen, 1.9f, Colors.White);
        _enden!.SetInstanceTransform(0, new(Basis.Identity, hand));
        _enden.SetInstanceColor(0, Colors.White);

        // offen schaut das Auge die Figur an und glueht hell, sonst ist es ein dunkler Schlitz
        var offen = _lauf.GreiferOffen(g) && !g.Aus;
        var nachIhr = new Vector3(_lauf.X - hand.X, _lauf.Y + 1 - hand.Y - GreiferAugeHoch, 1.6f);
        var (drehung, neigung) = wach ? (Math.Clamp(MathF.Atan2(nachIhr.X, nachIhr.Z), -1.1f, 1.1f), Math.Clamp(MathF.Atan2(-nachIhr.Y, new Vector2(nachIhr.X, nachIhr.Z).Length()), -0.5f, 0.9f)) : (0f, 0.7f);
        _auge!.Position = hand + new Vector3(0, GreiferAugeHoch, 0);
        _auge.Rotation = new(Mathf.MoveToward(_auge.Rotation.X, neigung, dt * 5), Mathf.MoveToward(_auge.Rotation.Y, drehung, dt * 5), 0);
        ((ShaderMaterial)_auge.MaterialOverride).SetShaderParameter("hell", offen ? 1.8f : wach ? 0.35f : 0.03f);
    }

    // ---------- Ereignisse ----------

    private void Welt4Geschehen(Ereignis e, Vector3 ort)
    {
        var (tuerkis, orange) = (new Color("2fe6d6"), new Color("ff8a3a"));
        switch (e.Was)
        {
            case Was.Sonnensturm:
                _wackeln = Math.Max(_wackeln, 0.08f);
                break;
            case Was.Meteor:
                _wackeln = Math.Max(_wackeln, Math.Clamp(0.4f - (0.03f * Math.Abs(e.X - _lauf.X)), 0.05f, 0.4f));
                _blitze.Add((ort + new Vector3(0, 0.4f, 0.6f), new Color("ffc060"), 1.5f, 0, 0.25f));
                for (var i = -1; i <= 1; i += 2)
                {
                    _blitze.Add((ort + new Vector3(i * 1.1f, 0.2f, 0.7f), new Color("c8b8a8") with { A = 0.6f }, 0.8f, 0, 0.35f));
                }
                Zerspringen(ort + new Vector3(0, 0.4f, 0), new(1.2f, 0.6f, 1), new Color("6a5850"), 9);
                break;
            case Was.BitWechsel:
                _bitSeit = 0;
                break;
            case Was.Knopf:
                _blitze.Add((ort + new Vector3(0, 0.3f, 0.4f), tuerkis, 0.9f, 0, 0.3f));
                break;
            case Was.Farbe:
                _blitze.Add((ort + new Vector3(0, 0.9f, 0.6f), Station.Feuerfarbe(_lauf.Farbe), 1.6f, 0, 0.35f));
                break;
            case Was.Umkehr:
                _blitze.Add((ort + new Vector3(0, 0.9f, 0.5f), new Color("c090ff"), 1.3f, 0, 0.3f));
                break;
            case Was.Schleife:
                // alles, was im Bild haengt, springt mit der Figur zurueck: der Flur sieht genauso aus
                var weit = _level.Schleifen[e.Nr].Bis - _level.Schleifen[e.Nr].Von;
                for (var i = 0; i < _blitze.Count; i++)
                {
                    _blitze[i] = _blitze[i] with { Ort = _blitze[i].Ort - new Vector3(weit, 0, 0) };
                }
                for (var i = 0; i < _stuecke.Count; i++)
                {
                    _stuecke[i] = _stuecke[i] with { Ort = _stuecke[i].Ort - new Vector3(weit, 0, 0) };
                }
                break;
            case Was.Blume:
                _blitze.Add((ort + new Vector3(0, 2.2f, 0.2f), new Color("ff8ac0"), 1.8f, 0, 0.5f));
                Zerspringen(ort + new Vector3(0, 2.2f, -1), new(0.8f, 0.8f, 0.4f), new Color("ff8ac0"), 14);
                break;
            case Was.PaketZerfaellt:
                Zerspringen(ort + new Vector3(0, -0.6f, 0), new(_level.Bahnen[e.Nr].Breite, 1, 1.4f), new Color("d8483c"), 14);
                break;
            case Was.WagenAb:
                _wackeln = Math.Max(_wackeln, 0.12f);
                break;
            case Was.GreiferTreffer:
                _zuckt[e.Nr] = 0.12f;
                _blitze.Add((ort + new Vector3(0, 0, 1), new Color("ffd060"), 0.6f, 0, 0.15f));
                break;
        }
    }
}
