using Godot;

namespace Lernplattform.GodotSpiel.Arkade.Jumprun;

/// <summary>Bild des Wachkolosses, des Dampfes, des Stoersignals und von NULL.</summary>
public sealed partial class Neustart
{
    /// <summary>NULL haengt hinter der Spielebene; nur seine Sicherungen und Haende reichen nach vorn.</summary>
    private const float NullTiefe = -1.5f, NullRadius = 3.6f;

    private static readonly Color Stoerrot = new("ff2a1e");

    private MeshInstance3D? _kanzel, _auge;
    private ShaderMaterial? _ringFarbe;
    private MultiMesh? _glieder, _gelenke, _enden;
    private readonly Vector3[] _haende = new Vector3[2];

    /// <summary>Vier Beine zu zwei Gliedern oder zwei Arme zu zwei Gliedern: je ein Stapel fuer Glieder, Gelenke und Fueße oder Haende.</summary>
    private void Gliedmassen(int beine, ArrayMesh ende)
    {
        MultiMesh Stapel(Mesh netz, int anzahl)
        {
            var m = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, Mesh = netz, InstanceCount = anzahl };
            _welt.AddChild(new MultiMeshInstance3D { Multimesh = m, MaterialOverride = _station.Shader("form"), CustomAabb = Ueberall });
            return m;
        }
        (_glieder, _gelenke, _enden) = (Stapel(Formen.Glied(), beine * 2), Stapel(Formen.Gelenk(), beine * 2), Stapel(ende, beine));
    }

    private Node3D GrosserBauen(GegnerAngabe g)
    {
        if (g.Art == "koloss")
        {
            _kanzel = new MeshInstance3D { Name = "Koloss", Mesh = Formen.KolossKanzel(), MaterialOverride = _station.Shader("form") };
            _welt.AddChild(_kanzel);
            _knopf = new MeshInstance3D { Name = "Knopf", Mesh = Formen.Knopf(), MaterialOverride = _station.Shader("form"), Visible = false };
            _welt.AddChild(_knopf);
            Gliedmassen(4, Formen.Fuss());
            return _kanzel;
        }
        _ringFarbe = _station.Shader("form");
        var ring = new MeshInstance3D { Name = "Null", Mesh = Formen.NullRing(NullRadius, false), MaterialOverride = _ringFarbe, Position = new((g.Von + g.Bis) / 2, g.Y, NullTiefe) };
        _welt.AddChild(ring);
        _auge = new MeshInstance3D { Name = "Auge", Mesh = Formen.NullAuge(false), MaterialOverride = _station.Shader("form") };
        ring.AddChild(_auge);
        Gliedmassen(2, Formen.NullHand(Lauf.ArmHalb, Lauf.ArmHoch, false));
        return ring;
    }

    private void Glied(int nr, Vector3 a, Vector3 b, float dick, Color farbe)
    {
        var weg = b - a;
        var y = weg.Normalized();
        var x = y.Cross(Vector3.Back).Normalized();
        _glieder!.SetInstanceTransform(nr, new(new Basis(x * dick, weg, x.Cross(y) * dick), (a + b) / 2));
        _glieder.SetInstanceColor(nr, farbe);
    }

    private void Gelenk(int nr, Vector3 ort, float gross, Color farbe)
    {
        _gelenke!.SetInstanceTransform(nr, new(Basis.FromScale(Vector3.One * gross), ort));
        _gelenke.SetInstanceColor(nr, farbe);
    }

    // ---------- Wachkoloss ----------

    private float _kolossOben;

    private void KolossZeigen(int i, Gegner g, float dt)
    {
        var n = _gegner[i].Knoten;
        var kniet = g.Aus || g.Macht == Koloss.Kniet;
        var schlaeft = !g.Aus && g.Macht == Koloss.Schlaeft;
        var soll = g.Aus ? 1.9f : g.Oben - g.Y - (schlaeft ? 1.6f : 0);
        // beim Aufwachen stemmt er sich hoch, beim Knien sackt er schnell ab
        _kolossOben = _kolossOben <= 0 || dt <= 0 ? soll : Mathf.MoveToward(_kolossOben, soll, dt * (kniet ? 14 : 3.5f));
        var hebt = g is { Aus: false, Macht: Koloss.Hebt } ? MathF.Sin(Math.Clamp(1 - (g.TutNoch / 0.85f), 0, 1) * Mathf.Pi * 0.95f) : 0;
        var zittern = !g.Aus && g.Macht is Koloss.Erwacht or Koloss.Schuettelt or Koloss.Hebt ? 0.05f * MathF.Sin(_zeit * 60) : 0;
        var schritt = g.X * 1.6f;
        var mitte = new Vector3(g.X + zittern + (_zuckt[i] * Math.Sign(g.X - _lauf.X)), g.Y + _kolossOben + (g.Macht == Koloss.Geht && !kniet ? 0.07f * MathF.Sin(schritt * 2) : 0) + (0.25f * hebt), RieseTiefe);
        n.Position = mitte;
        n.Rotation = new(kniet ? 0.12f : 0.05f * MathF.Sin(schritt), Mathf.MoveToward(n.Rotation.Y, g.Richtung * ((Mathf.Pi / 2) - 0.45f), dt * 3), 0);
        ((ShaderMaterial)((MeshInstance3D)n).MaterialOverride).SetShaderParameter("hell", schlaeft || g.Aus ? 0.05f : g.Feuert ? 1.6f : 1);
        var heil = g.Beine / (float)_werte.KolossBeine;
        // je naeher am Umfallen, desto heißer gluehen die Beine
        var farbe = Colors.White.Lerp(new("ff8a5a"), g.Macht is Koloss.Geht or Koloss.Hebt ? (1 - heil) * (0.7f + (0.3f * Blinken)) : kniet && !g.Aus ? 1 : 0);
        for (var b = 0; b < 4; b++)
        {
            var (vorn, tief) = (b % 2 == 0 ? 1 : -1, b < 2 ? 1 : -1);
            var huefte = mitte + new Vector3(vorn * 0.85f, -1.95f, tief * 0.75f);
            // je zwei Beine gehen im Wechsel; das vordere hebt sich vor dem Stampfen hoch
            var takt = schritt + (vorn * tief > 0 ? 0 : Mathf.Pi);
            var geht = g.Macht == Koloss.Geht && !g.Feuert && !kniet;
            var fuss = new Vector3(g.X + (vorn * (kniet ? 2.1f : 1.45f)) + (geht ? 0.35f * MathF.Cos(takt) : 0), g.Y + (geht ? 0.35f * MathF.Max(0, MathF.Sin(takt)) : 0), RieseTiefe + (tief * 1.05f));
            if (hebt > 0 && vorn == g.Richtung && tief == 1)
            {
                fuss += new Vector3(g.Richtung * 0.5f, 2.1f * hebt, 0);
            }
            var weg = fuss + new Vector3(0, 0.3f, 0) - huefte;
            const float lang = 1.75f;
            var quer = MathF.Sqrt(Math.Max(0.02f, (lang * lang) - (weg.LengthSquared() / 4)));
            var knie = huefte + (weg / 2) + new Vector3(vorn * quer, quer * 0.35f, 0);
            Glied(b * 2, huefte, knie, 1.25f, farbe);
            Glied((b * 2) + 1, knie, fuss + new Vector3(0, 0.25f, 0), 1, farbe);
            Gelenk(b * 2, huefte, 1.1f, farbe);
            Gelenk((b * 2) + 1, knie, 0.95f, farbe);
            _enden!.SetInstanceTransform(b, new(Basis.Identity, fuss));
            _enden.SetInstanceColor(b, farbe);
        }
        _knopf!.Visible = n.Visible && !g.Aus;
        SchalterZeigen(mitte + new Vector3(0, -0.12f, 0), 0, g is { Aus: false, Macht: Koloss.Kniet });
    }

    /// <summary>Stoßwelle: ein Kamm aus orangem Licht mit Staub dahinter, so hoch, wie sie trifft.</summary>
    private void WellenSchein(Schein dazu)
    {
        foreach (var w in _lauf.Wellen.Where(w => Math.Abs(w.X - _lauf.X) < Sichtweite + 1))
        {
            for (var i = 0; i < 4; i++)
            {
                var hoch = Lauf.WelleHoch * (1 - (0.2f * i));
                dazu(new(w.X - (w.Richtung * 0.32f * i), w.Y + (hoch / 2), 0.7f - (0.05f * i)), 0.4f, hoch * 0.62f, 0, (i == 0 ? new Color("ffd08a") : new Color("ff7a1a")) with { A = 1 - (0.2f * i) }, i == 0 ? 2 : 3);
            }
            dazu(new(w.X, w.Y + 0.1f, 0.8f), 0.75f, 0.14f, 0, new Color("ff8a3a"), 1);
        }
    }

    // ---------- Dampf und Stoersignal ----------

    /// <summary>Erst zischt es in kleinen Wolken am Ventil, dann steht die volle Saeule, genau so breit und hoch, wie sie trifft.</summary>
    private void DampfSchein(Schein dazu)
    {
        var weiss = new Color("eef4ff");
        foreach (var d in _level.Daempfe.Where(d => Math.Abs(d.X - _lauf.X) < Sichtweite))
        {
            var zeit = _lauf.Zeit;
            if (d.Heiss(zeit))
            {
                dazu(new(d.X, d.Y + (d.Hoehe / 2), 0.55f), d.Hoehe * 0.6f, 0.62f, Mathf.Pi / 2, weiss, 3);
                dazu(new(d.X, d.Y + (d.Hoehe / 2), 0.6f), d.Hoehe * 0.52f, 0.3f, Mathf.Pi / 2, weiss with { A = 0.75f }, 1);
                var anzahl = (int)Math.Clamp(d.Hoehe * 2, 6, 14);
                for (var i = 0; i < anzahl; i++)
                {
                    var t = Mathf.PosMod((zeit * 2.6f) + (i / (float)anzahl), 1);
                    var gross = 0.3f + (0.32f * t);
                    dazu(new(d.X + (0.2f * MathF.Sin((i * 2.4f) + (zeit * 9))), d.Y + (t * d.Hoehe), 0.65f), gross, gross, 0, weiss with { A = 0.95f - (0.45f * t) }, 3);
                }
            }
            else if (d.Warnt(zeit))
            {
                for (var i = 0; i < 4; i++)
                {
                    var t = Mathf.PosMod((zeit * 3) + (i * 0.25f), 1);
                    dazu(new(d.X + (0.25f * (((i * 0.618f) % 1 * 2) - 1)), d.Y + (0.7f * t), 0.6f), 0.14f + (0.2f * t), 0.14f + (0.2f * t), 0, weiss with { A = 1 - t }, 3);
                }
            }
        }
    }

    /// <summary>Rote Ringe laufen von den Sendern weg und um Ping zusammen: solange sie da sind, ist sein Schild aus.</summary>
    private void StoerSchein(Schein dazu)
    {
        for (var i = 0; i < _level.Stoerungen.Count; i++)
        {
            if (!_lauf.StoertNoch(i))
            {
                continue;
            }
            var s = _level.Stoerungen[i];
            foreach (var x in new[] { s.Von, s.Bis }.Where(x => Math.Abs(x - _lauf.X) < Sichtweite))
            {
                var y = _level.Boeden.Where(b => x >= b.Von && x <= b.Bis).Select(b => b.Y).DefaultIfEmpty(0).Max();
                for (var k = 0; k < 3; k++)
                {
                    var t = Mathf.PosMod((_zeit * 0.8f) + (k / 3f), 1);
                    dazu(new(x, y + 3.5f, -2.3f), 0.5f + (2.6f * t), 0.5f + (2.6f * t), 0, Stoerrot with { A = 0.7f * (1 - t) }, 4);
                }
            }
        }
        if (_lauf is { PingGestoert: true, PingDa: true })
        {
            for (var k = 0; k < 2; k++)
            {
                var t = 1 - Mathf.PosMod((_zeit * 1.2f) + (k * 0.5f), 1);
                dazu(_pingOrt + new Vector3(0, 0, 0.3f), 0.3f + (0.6f * t), 0.3f + (0.6f * t), 0, Stoerrot with { A = 1 - (0.7f * t) }, 4);
            }
        }
    }

    // ---------- NULL ----------

    private void NullZeigen(Gegner g, float dt)
    {
        var raus = _lauf.NullSicherungen;
        var wach = !g.Aus && g.Blickt != Riesenauge.Schlaeft;
        var gut = _nullGut;
        // mit jeder Sicherung verliert der Ring Licht; ganz ohne Strom ist er dunkel
        _ringFarbe!.SetShaderParameter("hell", gut ? 0.6f : !wach ? 0.04f : 1.3f - (0.35f * raus) + (raus > 0 ? 0.25f * MathF.Sin(_zeit * 13) * MathF.Sin(_zeit * 7) : 0));
        var ziel = new Vector3(_lauf.X, _lauf.Y + 1, 2) - new Vector3(g.X, g.Y, NullTiefe);
        var (drehung, neigung) = wach ? (MathF.Atan2(ziel.X, ziel.Z), MathF.Atan2(-ziel.Y, new Vector2(ziel.X, ziel.Z).Length())) : gut ? (0f, 0f) : (0f, 0.6f);
        _auge!.Rotation = new(Mathf.MoveToward(_auge.Rotation.X, neigung, dt * 4), Mathf.MoveToward(_auge.Rotation.Y, drehung, dt * 4), 0);
        ((ShaderMaterial)_auge.MaterialOverride).SetShaderParameter("hell", gut ? 1.4f : wach ? (g.Feuert ? 1.8f : 1.1f) : 0.02f);
        for (var a = 0; a < 2; a++)
        {
            var seite = a == 0 ? -1 : 1;
            var schulter = new Vector3(g.X + (seite * (NullRadius + 0.3f)), g.Y + 1.5f, NullTiefe);
            var ruhe = new Vector3(g.X + (seite * 7.2f), g.Y - 1.6f + (wach ? 0.25f * MathF.Sin((_zeit * 1.3f) + a) : -1.8f), NullTiefe + 0.2f);
            var arm = _lauf.Arm;
            var hand = ruhe;
            var schnell = 9f;
            if (arm.Tut != Greifarm.Weg && (arm.X < g.X ? 0 : 1) == a)
            {
                var ueber = new Vector3(arm.X + (0.05f * MathF.Sin(_zeit * 55)), arm.Y + 5.5f, 0);
                var unten = new Vector3(arm.X, arm.Y, 0);
                (hand, schnell) = arm.Tut switch
                {
                    Greifarm.Zielt => (ueber, 22f),
                    Greifarm.Schlaegt => (ueber.Lerp(unten, 1 - (arm.Noch / Lauf.ArmFall)), 999f),
                    Greifarm.Steckt => (unten, 999f),
                    _ => (ueber.Lerp(ruhe, 1 - (arm.Noch / Lauf.ArmHebt)), 22f),
                };
            }
            _haende[a] = _haende[a] == Vector3.Zero ? hand : _haende[a].MoveToward(hand, dt * schnell);
            var gelenk = _haende[a] + new Vector3(0, Lauf.ArmHoch - 0.3f, -0.6f);
            var mitte = (schulter + gelenk) / 2;
            var ellbogen = new Vector3(mitte.X + (seite * 0.8f), Math.Max(schulter.Y, gelenk.Y) + 1.7f, mitte.Z - 0.2f);
            Glied(a * 2, schulter, ellbogen, 1.2f, Colors.White);
            Glied((a * 2) + 1, ellbogen, gelenk, 1.05f, Colors.White);
            Gelenk(a * 2, schulter, 1.5f, Colors.White);
            Gelenk((a * 2) + 1, ellbogen, 1.3f, Colors.White);
            _enden!.SetInstanceTransform(a, new(Basis.Identity, _haende[a]));
            _enden.SetInstanceColor(a, Colors.White);
        }
    }

    /// <summary>Wohin der Arm schlaegt, sieht man am wachsenden roten Fleck; steckt er fest, zeigen Pfeile aus Licht, dass man darauf steht.</summary>
    private void ArmSchein(Schein dazu, Action<Vector3, float, Color> fleck)
    {
        var arm = _lauf.Arm;
        if (arm.Tut is Greifarm.Zielt or Greifarm.Schlaegt)
        {
            var w = arm.Tut == Greifarm.Zielt ? 1 - Math.Clamp(arm.Noch / _werte.ArmZielt, 0, 1) : 1;
            fleck(new(arm.X, arm.Y, 0), 0.7f + (0.9f * w), Stoerrot);
            dazu(new(arm.X, arm.Y + 0.12f, 0.9f), Lauf.ArmHalb, 0.12f, 0, Stoerrot with { A = 0.5f + (0.5f * Blinken) }, 1);
        }
        else if (arm.Tut == Greifarm.Steckt)
        {
            dazu(new(arm.X, arm.Y + Lauf.ArmHoch + 0.12f, 0.2f), 1.5f, 0.5f, 0, new Color("2fe6d6") with { A = 0.5f + (0.3f * Blinken) }, 3);
        }
        foreach (var s in _lauf.Gegner.Where(s => s is { IstSicherung: true, Aus: false, Angabe.Gruppe: "null" }))
        {
            // die naechste, an die man herankommt, leuchtet staerker
            var dran = s.Angabe.Weg == (_lauf.NullSicherungen switch { 0 => "", 1 => "ziehen", _ => "stampfen" });
            dazu(new(s.X, s.Y, 0.1f), dran ? 1.3f : 0.7f, dran ? 1.3f : 0.7f, 0, new Color("ffc040") with { A = dran ? 0.55f + (0.4f * Blinken) : 0.35f }, 3);
        }
    }

    // ---------- Neustart: dunkel, still, Licht ----------

    /// <summary>So lange ist es nach dem letzten Hauptschalter voellig dunkel und still, und wann danach die Schlussbilder kommen.</summary>
    private const float DunkelAb = 0.35f, DunkelBis = 3.4f, NeustartEnde = 8.5f;

    private bool _nullGut;

    private bool IstFinale => _level.Gegner.Any(g => g.Art == "null");

    /// <summary>Alles aus, dann laeuft das Licht vom Kern aus durch die Station, und das Auge von NULL leuchtet tuerkis.</summary>
    private void Neustarten(float vorher)
    {
        _anzeige.Dunkel(_ende < DunkelAb ? _ende / DunkelAb : _ende < DunkelBis ? 1 : Math.Max(0, 1 - ((_ende - DunkelBis) / 0.25f)));
        var kern = _level.Gegner.First(g => g.Art == "null");
        if (vorher < DunkelAb && _ende >= DunkelAb)
        {
            _strom = _stromZiel = -60;
            _station.Strom = _strom;
        }
        if (vorher < DunkelBis && _ende >= DunkelBis)
        {
            _nullGut = true;
            _auge!.Mesh = Formen.NullAuge(true);
            _auge.GetParent<MeshInstance3D>().Mesh = Formen.NullRing(NullRadius, true);
            _enden!.Mesh = Formen.NullHand(Lauf.ArmHalb, Lauf.ArmHoch, true);
            _klang.Spielen(Was.Ziel);
            _klang.Musik("5");
            _strom = _stromZiel = 9999;
            _station.Strom = _strom;
            _wackeln = 0.4f;
        }
        _station.Welle = ((kern.Von + kern.Bis) / 2) + ((_ende - DunkelBis) * 9);
        if (vorher < NeustartEnde && _ende >= NeustartEnde)
        {
            BilderZeigen(false, EndeZeigen);
        }
    }
}
