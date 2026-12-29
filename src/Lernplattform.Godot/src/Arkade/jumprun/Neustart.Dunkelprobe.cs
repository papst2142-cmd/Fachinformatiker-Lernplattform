using Godot;

namespace Lernplattform.GodotSpiel.Arkade.Jumprun;

/// <summary>
/// Weisung ARK-99: <c>--dunkelprobe [Level,Level] [--bogen Ordner]</c> sucht in jedem Level feste Teile, die schwarz oder viel dunkler als ihre Umgebung sind.
/// Gemessen wird am fertigen Bild, mit der Kamera des Spiels entlang aller Boeden, einmal ohne und einmal mit Strom. Ein zweites Bild sagt, was ein festes Teil ist
/// (gruen: im Freien, dort scheint immer die Sonne); Umrisse im Vordergrund, Leuchtendes, Glas und das Weltall zaehlen nicht.
/// Drei Regeln: kein zusammenhaengendes Stueck von mehr als <see cref="Fleck"/> m² ist im Mittel dunkler als <see cref="Schwarz"/>, keines im Freien haengt am
/// Strom (<see cref="Abhaengig"/>), und keines ist dunkler als <see cref="Schatten"/> und dazu <see cref="Vielfach"/>mal dunkler als das, was darum herum zu sehen ist.
/// </summary>
public sealed partial class Neustart
{
    /// <summary>Helligkeit von 0 bis 255, wie sie auf dem Bildschirm steht.</summary>
    private const float Schwarz = 13, Schatten = 26;
    private const float Vielfach = 5, Abhaengig = 0.3f, Fleck = 3;

    /// <summary>Kantenlaenge der Felder, in denen das Bild gemittelt wird, in Bildpunkten.</summary>
    private const int Feld = 8;

    private async void Dunkelprobe(string welche, string bogen)
    {
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        SetProcess(false);
        _anzeige.Visible = false;
        var kennungen = welche.Length > 0 ? welche.Split(',') : [.. _alle.Keys];
        var (bilder, funde) = (0, 0);
        var maske = new Shader
        {
            Code = """
                shader_type spatial;
                render_mode unshaded;
                varying flat vec2 art;
                void vertex() { art = UV2; }
                void fragment() { ALBEDO = art.x > -1.5 || (art.x < -5.5 && art.x > -6.5) ? vec3(1.0, art.y < -1500.0 ? 1.0 : 0.0, 0.0) : art.x < -6.5 ? vec3(0.0, 0.0, 1.0) : vec3(0.0); }
                """,
        };
        var festes = new ShaderMaterial { Shader = maske };
        // Pflanzenkarten sind nur dort, wo ihr Bild nicht durchsichtig ist
        var karten = new ShaderMaterial { Shader = ArkadeFesthalten.Halten(new Shader { Code = maske.Code.Replace("varying", "uniform sampler2D farbe : filter_linear_mipmap;\nvarying", StringComparison.Ordinal).Replace("fragment() {", "fragment() { if (texture(farbe, UV).a < 0.35) discard;", StringComparison.Ordinal) }) };
        karten.SetShaderParameter("farbe", Vorrat.Laden<Texture2D>(_ordner + "/grafik/kulisse/pflanzen_farbe.png"));
        var rot = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = new(1, 0, 0) };
        foreach (var k in kennungen)
        {
            _kennung = k;
            Aufbauen();
            foreach (var n in _welt!.GetChildren().OfType<Node3D>().Where(n => n != _station && n is not Light3D and not Camera3D))
            {
                n.Visible = false;
            }
            foreach (var g in _gegner)
            {
                g.Item1.Visible = false;
            }
            var teile = _station.FindChildren("*", "GeometryInstance3D", true, false).OfType<GeometryInstance3D>().Select(t =>
                (Teil: t, Eigen: t.MaterialOverride, Da: t.Visible, Art: t.Name.ToString() == "Weltall" || t.MaterialOverride is ShaderMaterial { Shader: var s } && !s.ResourcePath.Contains("/station.") && !s.ResourcePath.Contains("/form.") && !s.ResourcePath.Contains("/pflanzen.") ? 0 : t.GetParent() == _station && t.Name.ToString().StartsWith('S') && t.Name != "Sperre" ? 2 : 1)).ToList();
            var gemeldet = new HashSet<string>();
            foreach (var (x, y) in Standorte(_level))
            {
                var abstand = _station.Abstand(x);
                _kamera.Position = new(x, y + (abstand * 0.125f) + 1.6f, abstand);
                _kamera.Rotation = new(-MathF.Atan2(1.6f, abstand), 0, 0);
                _station.Mitwandern(_kamera.Position);
                _station.Strom = -9999;
                var aus = await Aufnahme();
                _station.Strom = 9999;
                var an = await Aufnahme();
                foreach (var t in teile)
                {
                    (t.Teil.MaterialOverride, t.Teil.Visible) = (t.Teil.Name == Station.Pflanzennetz ? karten : t.Art == 2 ? festes : rot, t.Da && t.Art > 0);
                }
                var wo = await Aufnahme();
                foreach (var t in teile)
                {
                    (t.Teil.MaterialOverride, t.Teil.Visible) = (t.Eigen, t.Da);
                }
                bilder++;
                var meter = 2 * abstand * MathF.Tan(Mathf.DegToRad(_kamera.Fov / 2)) / wo.GetWidth();
                var neu = 0;
                foreach (var (licht, bild, anders) in new[] { ("ohne Strom", aus, an), ("mit Strom", an, (Image?)null) })
                {
                    foreach (var f in Flecken(bild, anders, wo, meter, x, y + (abstand * 0.125f)))
                    {
                        // dieselbe Stelle ist auf zwei Bildern zu sehen: nur einmal melden
                        if (gemeldet.Add($"{licht}{f.Warum}{MathF.Round(f.X / 6)}/{MathF.Round(f.Y / 6)}"))
                        {
                            neu++;
                            GD.Print(FormattableString.Invariant($"DUNKELPROBE FEHLER {k} {licht}: {f.Warum}, bei x {f.X:0} y {f.Y:0}, {f.Gross:0.0} m², Helligkeit {f.Hell:0.0}, Umgebung {f.Umgebung:0.0}, mit Strom {f.An:0.0}"));
                        }
                    }
                }
                funde += neu;
                if (bogen.Length > 0)
                {
                    aus.SavePng(FormattableString.Invariant($"{bogen}/{k}_{x:000}_{y:0}_aus.png"));
                    an.SavePng(FormattableString.Invariant($"{bogen}/{k}_{x:000}_{y:0}_an.png"));
                }
            }
        }
        GD.Print($"DUNKELPROBE {(funde == 0 ? "gut" : "FEHLER")}: {kennungen.Length} Level, {bilder} Standorte mit und ohne Strom, {funde} Stellen zu dunkel");
        ArkadeEnde.Beenden(GetTree());
    }

    /// <summary>Alle 12 m auf jedem Boden, auch auf denen, die uebereinander liegen, dazu beide Enden jedes Bodens: dort sieht man die Stirnseiten.</summary>
    private static IEnumerable<(float X, float Y)> Standorte(Level l) => l.Boeden.SelectMany(b =>
    {
        var n = Math.Max(1, (int)MathF.Ceiling((b.Bis - b.Von) / 12));
        return Enumerable.Range(0, n + 1).Select(i => (X: b.Von + (i * (b.Bis - b.Von) / n), b.Y));
    }).DistinctBy(p => (MathF.Round(p.X / 4), MathF.Round(p.Y / 2))).OrderBy(p => p.X);

    private async Task<Image> Aufnahme()
    {
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        return GetViewport().GetTexture().GetImage();
    }

    private readonly record struct Dunkelstelle(string Warum, float X, float Y, float Gross, float Hell, float Umgebung, float An);

    private static IEnumerable<Dunkelstelle> Flecken(Image bild, Image? mitStrom, Image wo, float meter, float kx, float ky)
    {
        var (b, h) = (bild.GetWidth() / Feld, bild.GetHeight() / Feld);
        var (hell, an, fest, frei, zaehlt) = (new float[b, h], new float[b, h], new bool[b, h], new bool[b, h], new bool[b, h]);
        for (var i = 0; i < b; i++)
        {
            for (var j = 0; j < h; j++)
            {
                var (s, t, f, g, v) = (0f, 0f, 0, 0, 0);
                for (var p = 0; p < Feld * Feld; p++)
                {
                    var (px, py) = ((i * Feld) + (p % Feld), (j * Feld) + (p / Feld));
                    s += Helligkeit(bild.GetPixel(px, py));
                    t += mitStrom is null ? 0 : Helligkeit(mitStrom.GetPixel(px, py));
                    var w = wo.GetPixel(px, py);
                    f += w.R > 0.4f ? 1 : 0;
                    g += w.R > 0.4f && w.G > 0.4f ? 1 : 0;
                    v += w.B > 0.4f && w.R < 0.4f ? 1 : 0;
                }
                (hell[i, j], an[i, j], fest[i, j], frei[i, j], zaehlt[i, j]) = (s / (Feld * Feld), t / (Feld * Feld), f > Feld * Feld * 0.9f, g > Feld * Feld * 0.9f, v < Feld * Feld * 0.1f);
            }
        }
        var je = Feld * Feld * meter * meter;
        foreach (var (warum, trifft) in new (string, Func<int, int, bool>)[]
        {
            ("schwarz", (i, j) => fest[i, j] && hell[i, j] < Schwarz),
            ("im Freien und doch vom Strom abhaengig", (i, j) => mitStrom is not null && frei[i, j] && an[i, j] > Schatten && hell[i, j] < an[i, j] * Abhaengig),
            ("viel dunkler als die Umgebung", (i, j) => fest[i, j] && hell[i, j] < Schatten),
        })
        {
            var war = new bool[b, h];
            for (var i = 0; i < b; i++)
            {
                for (var j = 0; j < h; j++)
                {
                    if (war[i, j] || !trifft(i, j))
                    {
                        continue;
                    }
                    var (offen, fleck) = (new Queue<(int I, int J)>([(i, j)]), new HashSet<(int I, int J)>());
                    war[i, j] = true;
                    while (offen.TryDequeue(out var o))
                    {
                        fleck.Add(o);
                        foreach (var (di, dj) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                        {
                            var (ni, nj) = (o.I + di, o.J + dj);
                            if (ni >= 0 && nj >= 0 && ni < b && nj < h && !war[ni, nj] && trifft(ni, nj))
                            {
                                war[ni, nj] = true;
                                offen.Enqueue((ni, nj));
                            }
                        }
                    }
                    if (fleck.Count * je < Fleck)
                    {
                        continue;
                    }
                    // drei Felder rundherum, ohne den Fleck selbst und ohne Vordergrund
                    float[] ring = [.. fleck.SelectMany(o => Enumerable.Range(0, 49).Select(n => (I: o.I + (n % 7) - 3, J: o.J + (n / 7) - 3))).Distinct()
                        .Where(o => o.I >= 0 && o.J >= 0 && o.I < b && o.J < h && !fleck.Contains(o) && zaehlt[o.I, o.J]).Select(o => hell[o.I, o.J]).Order()];
                    var umgebung = ring.Length > 0 ? ring[ring.Length / 2] : 0;
                    var mittel = fleck.Average(o => hell[o.I, o.J]);
                    if (warum[0] != 'v' || umgebung > mittel * Vielfach)
                    {
                        yield return new(warum, kx + (((float)fleck.Average(o => (o.I + 0.5f) * Feld) - (bild.GetWidth() / 2f)) * meter), ky - (((float)fleck.Average(o => (o.J + 0.5f) * Feld) - (bild.GetHeight() / 2f)) * meter), fleck.Count * je, mittel, umgebung, mitStrom is null ? mittel : fleck.Average(o => an[o.I, o.J]));
                    }
                }
            }
        }
    }

    private static float Helligkeit(Color c) => 255 * ((0.2126f * c.R) + (0.7152f * c.G) + (0.0722f * c.B));
}
