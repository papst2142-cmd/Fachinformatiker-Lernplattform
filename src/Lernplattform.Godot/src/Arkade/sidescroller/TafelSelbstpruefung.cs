using Godot;

namespace Lernplattform.GodotSpiel.Arkade.SideScroller;

/// <summary>
/// Selbstpruefung der Hinweistafeln (Weisung ARK-157 F2): liest jede Tafel EINMAL nach dem Malen von der Grafikkarte zurueck (nie je Bild) und schreibt je Tafel eine
/// Zeile in den Arkade-Bericht: Zeichen, die anders aussehen, als Godots Schriftbild es verlangt ("falsch"), und Farbe ausserhalb aller Zeichen und Formen ("fremd"). Einmal je Start dazu eine Kopfzeile mit
/// Darsteller, Chip, Treiber und ob ein Gleitkomma-Bild (RGBA32F) voll genau ankommt. So zeigt ein Bericht vom Geraet, ob die Tafeln dort richtig gemalt sind.
/// Geprueft wird nur, solange <see cref="An"/> gilt (beim Laden, hinter dem Startbild), nie waehrend des Spiels.
/// </summary>
internal sealed class TafelSelbstpruefung : IDisposable
{
    /// <summary>So nah (je Farbanteil, 0 bis 255) muss ein Bildpunkt der Farbe seines Zeichens kommen, damit er als Tinte zaehlt (Deckung 0,9 auf dunklem Grund: hoechstens 26).</summary>
    private const int Nah = 48;

    /// <summary>So weit darf ein Bildpunkt neben allen Zeichen und Formen von Grund und Rahmen abweichen (Kanten der Verkleinerung, Saum).</summary>
    private const int Fern = 64;

    /// <summary>Um so viele Bildpunkte wird jedes Zeichen und jede Form fuer "fremd" vergroessert (weiche Kante).</summary>
    private const float Kante = 6;

    private static bool _kopfGeschrieben;
    /// <summary>Ein Schriftbild als Bytes RGBA8 (schneller als je Bildpunkt bei Godot nachzufragen).</summary>
    internal sealed record Schriftbild(byte[] Daten, int Breit, int Hoch, int JePunkt);
    private readonly Action<string> _zeile;
    private int _nummer;

    /// <summary>Nur solange dies gilt, wird eine gemalte Tafel geprueft.</summary>
    public bool An { get; set; }

    /// <summary>So lange stand das Spiel fuer alle Pruefungen zusammen, in Mikrosekunden (fuer die Messung "nie langsamer"; der Vergleich selbst laeuft nebenher).</summary>
    public ulong Mikrosekunden { get; private set; }

    public TafelSelbstpruefung(Action<string> zeile)
    {
        _zeile = zeile;
        ArkadeSchild.Bemalt += Pruefen;
        if (!_kopfGeschrieben)
        {
            _kopfGeschrieben = true;
            var von = Time.GetTicksUsec();
            _zeile($"SCHILDPRUEFUNG kopf darsteller={RenderingServer.GetCurrentRenderingDriverName()} methode={RenderingServer.GetCurrentRenderingMethod()} " +
                $"api={RenderingServer.GetVideoAdapterApiVersion()} chip=\"{RenderingServer.GetVideoAdapterName()}\" hersteller=\"{RenderingServer.GetVideoAdapterVendor()}\" " +
                $"treiber=\"{string.Join(' ', OS.GetVideoAdapterDriverInfo())}\" gleitkommabild={Gleitkomma()} us={Time.GetTicksUsec() - von}");
        }
    }

    /// <summary>Nach dem Verlassen schreibt ein spaet fertiger Hilfsstrang nichts mehr.</summary>
    private bool _aus;

    public void Dispose()
    {
        _aus = true;
        ArkadeSchild.Bemalt -= Pruefen;
    }

    /// <summary>Godots Schriftbilder je Schrift, Groesse und Seite, mit den Zeichen, die beim Holen schon darin standen.</summary>
    private readonly Dictionary<(Rid, Vector2I, long), (Schriftbild? Bild, HashSet<long> Zeichen)> _seiten = [];

    /// <summary>
    /// Godots Schriftbild eines Zeichens aus dem Speicher der Schrift (nicht von der Grafikkarte). Es waechst mit jedem neuen Zeichen: neu geholt wird es nur, wenn
    /// ein Zeichen der Tafel beim letzten Holen noch nicht darin stand.
    /// </summary>
    private Schriftbild? Seite(ArkadeSchild.Schriftzeichen z, IReadOnlyList<ArkadeSchild.Schriftzeichen> tafel)
    {
        var ts = TextServerManager.GetPrimaryInterface();
        var nr = ts.FontGetGlyphTextureIdx(z.Schrift, z.Groesse, z.Glyphe);
        var schluessel = (z.Schrift, z.Groesse, nr);
        if (!_seiten.TryGetValue(schluessel, out var seite) || !seite.Zeichen.Contains(z.Glyphe))
        {
            var bild = ts.FontGetTextureImage(z.Schrift, z.Groesse, nr);
            if (bild is not null && bild.GetFormat() is not (Image.Format.Rgba8 or Image.Format.Rgb8))
            {
                bild.Decompress();
                bild.Convert(Image.Format.Rgba8);
            }
            var bekannt = seite.Zeichen ?? [];
            // nur Zeichen derselben Schrift und Groesse: dieselbe Nummer in anderer Groesse steht woanders (oder noch gar nicht) im Schriftbild
            bekannt.UnionWith(tafel.Where(t => t.Schrift == z.Schrift && t.Groesse == z.Groesse).Select(t => t.Glyphe));
            _seiten[schluessel] = seite = (bild is null ? null : new(bild.GetData(), bild.GetWidth(), bild.GetHeight(), bild.GetFormat() == Image.Format.Rgb8 ? 3 : 4), bekannt);
        }
        return seite.Bild;
    }

    /// <summary>
    /// Kommt ein Gleitkomma-Bild (RGBA32F) voll genau in der Rechnung an? "voll" oder "halb" (Godot wandelt es unter OpenGL ES ohne GL_OES_texture_float_linear still
    /// in RGBA16F: daran zerfiel bis A 1.69.0 die Schrift). Ein Bildpunkt, eine Rechnung, einmal je Start.
    /// </summary>
    private static string Gleitkomma()
    {
        const float Wert = 1234.5678f;
        // alles Neue festgehalten wie in ArkadeSchild (die Speicherbereinigung darf es nicht mitten im Aufruf wegraeumen)
        var quelle = ArkadeFesthalten.Halten(Image.CreateEmpty(1, 1, false, Image.Format.Rgbaf));
        quelle.SetPixel(0, 0, new Color(Wert, 0, 0, 1));
        var tabelle = ArkadeFesthalten.Halten(ImageTexture.CreateFromImage(ArkadeFesthalten.Halten(quelle)));
        var rechnung = ArkadeFesthalten.Halten(new ShaderMaterial
        {
            Shader = ArkadeFesthalten.Halten(new Shader
            {
                Code = """
                    shader_type texture_blit;
                    uniform highp sampler2D tabelle : filter_nearest, repeat_disable;
                    void blit() {
                        float w = texelFetch(tabelle, ivec2(0), 0).r;
                        COLOR0 = abs(w - 1234.5678) < 0.01 ? vec4(1.0) : vec4(0.0, 0.0, 0.0, 1.0);
                    }
                    """,
            }),
        });
        rechnung.SetShaderParameter("tabelle", tabelle);
        var bild = ArkadeFesthalten.Halten(new DrawableTexture2D());
        bild.Setup(1, 1, DrawableTexture2D.DrawableFormat.Rgba8, Colors.Black, false);
        bild.BlitRect(new(0, 0, 1, 1), null, null, 0, rechnung);
        var ergebnis = bild.GetImage();
        return ergebnis is null ? "unbekannt" : ergebnis.GetPixel(0, 0).R > 0.5f ? "voll" : "halb";
    }

    private void Pruefen(ArkadeSchild.Gemalt g)
    {
        if (!An)
        {
            return;
        }
        var von = Time.GetTicksUsec();
        var nr = _nummer++;
        // die Schriftbilder so, wie sie beim Malen waren (vor der Antwort der Grafikkarte)
        var seiten = g.Zeichen.Select(z => Seite(z, g.Zeichen)).ToList();
        var rd = RenderingServer.GetRenderingDevice();
        if (rd is not null && RenderingServer.TextureGetRdTexture(g.Bild.GetRid()) is { IsValid: true } textur)
        {
            // Vulkan/Direct3D: ohne Warten zurueckholen, die Antwort kommt ein paar Bilder spaeter (ein Warten kostete je Tafel rund 45 ms)
            var bild = g.Bild;
            ulong stand = 0;
            rd.TextureGetDataAsync(textur, 0, Callable.From<byte[]>(daten =>
            {
                GC.KeepAlive(bild);
                Ergebnis(nr, g, seiten, daten, stand);
            }));
            stand = Time.GetTicksUsec() - von;
            return;
        }
        // OpenGL: Godot liest ueber ein RGBA8-Bild zurueck (auf dem Handy immer so)
        var gelesen = g.Bild.GetImage();
        if (gelesen is null)
        {
            _zeile($"SCHILDPRUEFUNG tafel={nr} ergebnis=unlesbar");
            return;
        }
        if (gelesen.GetFormat() != Image.Format.Rgba8)
        {
            gelesen.Convert(Image.Format.Rgba8);
        }
        Ergebnis(nr, g, seiten, gelesen.GetData(), Time.GetTicksUsec() - von);
    }

    /// <summary>
    /// Vergleicht in einem Hilfsstrang (das Spiel wartet nie darauf) und schreibt die Zeile danach wieder im Hauptstrang. <paramref name="stand"/> = so lange stand das
    /// Spiel fuer diese Tafel (Schriftbilder holen, bei OpenGL auch das Zurueckholen).
    /// </summary>
    private void Ergebnis(int nr, ArkadeSchild.Gemalt g, IReadOnlyList<Schriftbild?> seiten, byte[] daten, ulong stand)
    {
        Mikrosekunden += stand;
        if (daten.Length < 4 * g.Mass.X * g.Mass.Y)
        {
            _zeile($"SCHILDPRUEFUNG tafel={nr} ergebnis=unlesbar bytes={daten.Length} stand_us={stand}");
            return;
        }
        Task.Run(() =>
        {
            var uhr = System.Diagnostics.Stopwatch.StartNew();
            var (falsch, fremd) = Zaehlen(daten, g.Mass.X, g.Mass.Y, g, seiten);
            var zeile = $"SCHILDPRUEFUNG tafel={nr} gross={g.Mass.X}x{g.Mass.Y} zeichen={g.Zeichen.Count} falsch={falsch} fremd={fremd} " +
                $"ergebnis={(falsch == 0 && fremd == 0 ? "gut" : "ABWEICHUNG")} stand_us={stand} nebenher_us={uhr.Elapsed.Ticks / 10}";
            Callable.From(() =>
            {
                if (!_aus)
                {
                    _zeile(zeile);
                }
            }).CallDeferred();
        });
    }

    /// <summary>
    /// Soll gegen Ist (<paramref name="daten"/> RGBA8, Stufe 0 vorn): rechnet je Schriftzeichen aus Godots Schriftbild nach, welche Bildpunkte Tinte tragen muessen und welche
    /// frei bleiben (wie die Rechnung auf der Grafikkarte, nur auf dem Prozessor), und zaehlt die Zeichen, bei denen das gelesene Bild davon abweicht. Dazu Bildpunkte
    /// ausserhalb aller Zeichen und Formen, die weder Grund noch Rahmen noch eine Mischung der beiden sind.
    /// </summary>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveOptimization)]
    internal static (int Falsch, int Fremd) Zaehlen(byte[] daten, int breit, int hoch, ArkadeSchild.Gemalt g, IReadOnlyList<Schriftbild?> seiten)
    {
        var falsch = 0;
        // wie viele Zeichen jeden Bildpunkt beanspruchen: wo sich zwei ueberlappen, zaehlt Farbe an freier Stelle nicht (sie kann vom Nachbarn sein)
        var zeichen = new byte[breit * hoch];
        foreach (var z in g.Zeichen)
        {
            var (x0, y0, x1, y1) = Kasten(z.Wo, breit, hoch);
            for (var y = y0; y <= y1; y++)
            {
                for (var x = x0; x <= x1; x++)
                {
                    zeichen[(y * breit) + x] = (byte)Math.Min(zeichen[(y * breit) + x] + 1, 2);
                }
            }
        }
        for (var i = 0; i < g.Zeichen.Count; i++)
        {
            var z = g.Zeichen[i];
            if (seiten[i] is not { } schrift || Abweichend(daten, breit, hoch, z, schrift, g.Schriftbild, g.Reichweite, zeichen))
            {
                falsch++;
            }
        }
        var belegt = new bool[breit * hoch];
        foreach (var wo in g.Zeichen.Select(z => z.Wo).Concat(g.Formen))
        {
            Markieren(belegt, breit, hoch, wo.Grow(Kante));
        }
        var fremd = 0;
        var (grund, rahmen) = (g.Grund, g.Rahmen);
        for (var i = 0; i < belegt.Length; i++)
        {
            if (!belegt[i] && !ZwischenGrundUndRahmen(daten, 4 * i, grund, rahmen))
            {
                fremd++;
            }
        }
        return (falsch, fremd);
    }

    /// <summary>
    /// Weicht ein Zeichen ab? Soll-Tinte (Deckung ab 0,9) ohne Farbe des Zeichens oder Farbe des Zeichens, wo es frei sein muss (Deckung bis 0,1, und kein Nachbar
    /// beansprucht den Bildpunkt): mehr als ein Zwanzigstel seiner Soll-Tinte, mindestens 3 Bildpunkte. Weiche Kanten dazwischen zaehlen nicht.
    /// </summary>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveOptimization)]
    private static bool Abweichend(byte[] daten, int breit, int hoch, ArkadeSchild.Schriftzeichen z, Schriftbild schrift, float schriftbild, float reichweite,
        byte[] zeichen)
    {
        var (x0, y0, x1, y1) = Kasten(z.Wo, breit, hoch);
        var (soll, fehler) = (0, 0);
        for (var y = y0; y <= y1; y++)
        {
            for (var x = x0; x <= x1; x++)
            {
                var hier = new Vector2(x + 0.5f, y + 0.5f);
                var deckt = Deckung(z, hier, schrift, schriftbild, reichweite);
                var tinte = Farbe(daten, 4 * ((y * breit) + x), z.Farbe);
                if (deckt >= 0.9f)
                {
                    soll++;
                    fehler += tinte ? 0 : 1;
                }
                else if (deckt <= 0.1f && tinte && zeichen[(y * breit) + x] < 2)
                {
                    fehler++;
                }
            }
        }
        return fehler > Math.Max(3, soll / 20);
    }

    /// <summary>Deckung des Zeichens an einem Ort der Tafel, genau wie die Rechnung in <see cref="ArkadeSchild"/> (Stufe 0, Schriftbild linear gefiltert).</summary>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveOptimization)]
    private static float Deckung(ArkadeSchild.Schriftzeichen z, Vector2 hier, Schriftbild schrift, float schriftbild, float reichweite)
    {
        var ort = hier - z.Wo.Position;
        if (ort.X < 0 || ort.Y < 0 || ort.X > z.Wo.Size.X || ort.Y > z.Wo.Size.Y)
        {
            return 0;
        }
        var f = Linear(schrift, (new Vector2(z.Bildort.X, z.Bildort.Y) + (ort * z.Bildort.Z)) / schriftbild);
        var d = Math.Max(Math.Min(f.X, f.Y), Math.Min(Math.Max(f.X, f.Y), f.Z)) - 0.5f;
        return Math.Clamp((d * Math.Max(reichweite / z.Bildort.Z, 1)) + 0.5f, 0, 1);
    }

    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveOptimization)]
    private static Vector3 Linear(Schriftbild bild, Vector2 uv)
    {
        var (w, h) = (bild.Breit, bild.Hoch);
        var p = (uv * new Vector2(w, h)) - new Vector2(0.5f, 0.5f);
        var (ix, iy) = ((int)Math.Floor(p.X), (int)Math.Floor(p.Y));
        var (fx, fy) = (p.X - ix, p.Y - iy);
        Vector3 Punkt(int x, int y)
        {
            var o = bild.JePunkt * ((Math.Clamp(y, 0, h - 1) * w) + Math.Clamp(x, 0, w - 1));
            return new Vector3(bild.Daten[o], bild.Daten[o + 1], bild.Daten[o + 2]) / 255f;
        }
        return Punkt(ix, iy).Lerp(Punkt(ix + 1, iy), fx).Lerp(Punkt(ix, iy + 1).Lerp(Punkt(ix + 1, iy + 1), fx), fy);
    }

    private static bool Farbe(byte[] daten, int o, Color farbe) =>
        Math.Abs(daten[o] - farbe.R8) <= Nah && Math.Abs(daten[o + 1] - farbe.G8) <= Nah && Math.Abs(daten[o + 2] - farbe.B8) <= Nah;

    /// <summary>Bildpunkte, die ein Rechteck beruehrt, auf die Tafel begrenzt (beide Enden eingeschlossen).</summary>
    private static (int X0, int Y0, int X1, int Y1) Kasten(Rect2 wo, int breit, int hoch) =>
        (Math.Max(0, (int)Math.Floor(wo.Position.X)), Math.Max(0, (int)Math.Floor(wo.Position.Y)),
         Math.Min(breit - 1, (int)Math.Ceiling(wo.End.X)), Math.Min(hoch - 1, (int)Math.Ceiling(wo.End.Y)));

    private static void Markieren(bool[] belegt, int breit, int hoch, Rect2 wo)
    {
        var (x0, y0, x1, y1) = Kasten(wo, breit, hoch);
        for (var y = y0; y <= y1; y++)
        {
            Array.Fill(belegt, true, (y * breit) + x0, Math.Max(0, x1 - x0 + 1));
        }
    }

    /// <summary>Liegt der Bildpunkt nah an der Strecke von Grund nach Rahmen (weiche Kante des Rahmens eingeschlossen)?</summary>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveOptimization)]
    private static bool ZwischenGrundUndRahmen(byte[] daten, int o, Color grund, Color rahmen)
    {
        var (gx, gy, gz) = (grund.R8, grund.G8, grund.B8);
        var (dx, dy, dz) = (rahmen.R8 - gx, rahmen.G8 - gy, rahmen.B8 - gz);
        var (px, py, pz) = (daten[o] - gx, daten[o + 1] - gy, daten[o + 2] - gz);
        var t = Math.Clamp(((px * dx) + (py * dy) + (pz * dz)) / (float)((dx * dx) + (dy * dy) + (dz * dz)), 0, 1);
        var (ax, ay, az) = (px - (t * dx), py - (t * dy), pz - (t * dz));
        return (ax * ax) + (ay * ay) + (az * az) <= Fern * Fern;
    }
}
