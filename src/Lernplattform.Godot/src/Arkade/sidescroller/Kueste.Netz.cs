using Godot;

namespace Lernplattform.GodotSpiel.Arkade.SideScroller;

/// <summary>Schluss nach Abschnitt 40: der Waechter im Hafen, der Tempel auf dem Huegel und die Lichtboegen zu den Staedten am Horizont.</summary>
public sealed partial class Kueste
{
    /// <summary>Sekunden: die Augen gehen auf und der Arm hebt sich, dann springen die Boegen, zuletzt steht das ganze Netz.</summary>
    private const float Erwacht = 4.4f, Springt = 6.2f, NetzSteht = 9.4f;
    private static readonly Vector3 Hafen = new(11.2f, -1.9f, 3.2f), Huegel = new(-1.5f, 5.3f, -19.5f);
    private const float Riese = 0.86f;

    /// <summary>Die Staedte am Horizont, von links nach rechts.</summary>
    private static readonly Vector3[] Staedte = [new(-27, 8.6f, -30), new(-18.5f, 11.4f, -31), new(-9.5f, 9.9f, -32), new(-0.5f, 13.2f, -32), new(9, 10.6f, -32), new(19, 12.6f, -31), new(28, 9.2f, -30)];

    private bool Netz => _art == "netz";

    private void WaechterBauen(Material stoff)
    {
        AddChild(new MeshInstance3D
        {
            Mesh = ArkadeFesthalten.Halten(GD.Load<Mesh>(Ordner + "modelle/st_tempel.res")), MaterialOverride = stoff,
            Transform = new Transform3D(new Basis(Vector3.Up, 0.1f).Scaled(Vector3.One * 0.75f), Huegel),
        });
        _scharen["w_koerper"] = new Schar(ArkadeFesthalten.Halten(GD.Load<Mesh>(Ordner + "modelle/w_koerper.res")), stoff, 1);
        _scharen["w_glied"] = new Schar(ArkadeFesthalten.Halten(GD.Load<Mesh>(Ordner + "modelle/w_glied.res")), stoff, 4);
        _scharen["w_faust"] = new Schar(ArkadeFesthalten.Halten(GD.Load<Mesh>(Ordner + "modelle/w_faust.res")), stoff, 2);
    }

    private void NetzZeigen()
    {
        var hebt = Mathf.SmoothStep(Erwacht, Springt, Zeit);
        var dreh = new Basis(Vector3.Up, -0.45f) * new Basis(Vector3.Right, Mathf.Lerp(0.16f, -0.05f, hebt));
        var koerper = new Transform3D(dreh.Scaled(Vector3.One * Riese), Hafen);
        _scharen["w_koerper"].Dazu(koerper, Colors.White);
        var wach = Mathf.Clamp((Zeit - Erwacht) * 1.5f, 0f, 1f);
        foreach (var s in new[] { -1f, 1f })
        {
            var auge = koerper * new Vector3(s * 0.42f, 7.3f, 1.02f);
            _scharen["blase"].Dazu(new Transform3D(dreh.Scaled(new Vector3(0.24f, 0.13f, 0.1f) * Riese), auge), new Color(new Color(0.12f, 0.16f, 0.18f).Lerp(new Color(0.62f, 0.97f, 1f), wach), wach));
            Fleck(auge + new Vector3(0, 0, 0.5f), 1.7f, new Color(Signalblau, 0.6f * wach));
        }
        Fleck(koerper * new Vector3(0, 3.1f, 1.9f), 3.2f, new Color(Signalblau, 0.7f * wach));

        // der linke Arm haengt ins Wasser, der rechte hebt das Licht hoch ueber die Stadt
        var hand = Arm(-1f, koerper * new Vector3(-4.1f, 1.2f, 1.6f), koerper * new Vector3(-3.7f, 11.2f, 0.6f), hebt);
        Arm(1f, koerper * new Vector3(4.1f, 0.4f, 1f), koerper * new Vector3(4.1f, 0.4f, 1f), 0f);
        var licht = hand + new Vector3(0, 1.9f * Riese, 0.3f);
        var brennt = Mathf.Clamp((Zeit - Springt + 0.5f) * 2f, 0f, 1f);
        Fleck(licht, 4.6f + (0.3f * Mathf.Sin(Zeit * 5f)), new Color(0.62f, 0.95f, 1f, brennt));

        // Tempel: warmes Licht zwischen den Saeulen
        var tempel = Mathf.Clamp((Zeit - Springt + 0.6f) * 1.5f, 0f, 1f);
        for (var i = -1; i <= 1; i++)
        {
            Fleck(Huegel + new Vector3(i * 2.2f, 2.6f, 2.8f), 3.4f, new Color(Warm, 0.5f * tempel));
        }

        // die Boegen: von der Hand zu jeder Stadt (die naechste zuerst), danach von Stadt zu Stadt
        var folge = Staedte.OrderBy(s => s.DistanceSquaredTo(licht)).ToArray();
        for (var i = 0; i < folge.Length; i++)
        {
            var los = Springt + (i * 0.28f);
            Bogen(licht, folge[i], 3.5f, (Zeit - los) / 0.9f, 34);
            var da = Mathf.Clamp((Zeit - los - 0.9f) * 3f, 0f, 1f);
            Fleck(folge[i], 3.2f + (0.3f * Mathf.Sin((Zeit * 2f) + i)), new Color(0.7f, 0.96f, 1f, da));
        }
        for (var i = 1; i < Staedte.Length; i++)
        {
            Bogen(Staedte[i - 1], Staedte[i], 1.2f, (Zeit - NetzSteht + 0.9f - (i * 0.05f)) / 0.6f, 14);
        }

        Vector3 Arm(float seite, Vector3 unten, Vector3 oben, float hoch)
        {
            var schulter = koerper * new Vector3(seite * 2.75f, 5.1f, 0.1f);
            // der gehobene Arm schwingt vor dem Koerper aussen herum, nicht durch ihn hindurch
            var ziel = unten.Lerp(oben, hoch) + (koerper.Basis * new Vector3(seite * 2.2f * Mathf.Sin(hoch * Mathf.Pi), 0, 1.2f * Mathf.Sin(hoch * Mathf.Pi)));
            var weg = (ziel - schulter) / Riese;
            var ell = schulter + (Meereswelt.Ellbogen(Vector3.Zero, weg, new Vector3(seite, -0.1f, 0.3f)) * Riese);
            _scharen["w_glied"].Dazu(Meereswelt.GliedOrt(schulter, ell, 1.75f * Riese), Colors.White);
            _scharen["w_glied"].Dazu(Meereswelt.GliedOrt(ell, ziel, 1.6f * Riese), Colors.White);
            _scharen["w_faust"].Dazu(Meereswelt.Laengs(ell, ziel, ziel, Meereswelt.FaustGross * Riese), Colors.White);
            return ziel;
        }
    }

    /// <summary>Ein Lichtbogen aus Perlen, bis <paramref name="weit"/> (0 bis 1) gewachsen; ein heller Puls laeuft darin zur Stadt.</summary>
    private void Bogen(Vector3 von, Vector3 nach, float hoch, float weit, int perlen)
    {
        for (var i = 1; i < perlen && i / (float)perlen < weit; i++)
        {
            var t = i / (float)perlen;
            var ort = von.Lerp(nach, t) + new Vector3(0, 4f * hoch * t * (1f - t), 0);
            var puls = Mathf.Max(0f, 1f - (8f * Mathf.Abs(Mathf.PosMod((Zeit * 0.55f) - t, 1f) - 0.5f)));
            // weiter weg etwas groesser, sonst verschwinden die Perlen am Horizont
            _scharen["blase"].Dazu(new Transform3D(Basis.FromScale(Vector3.One * (0.13f + (0.09f * t) + (0.12f * puls))), ort), new Color(Signalblau.Lerp(Colors.White, 0.7f * puls), 1f));
        }
    }
}
