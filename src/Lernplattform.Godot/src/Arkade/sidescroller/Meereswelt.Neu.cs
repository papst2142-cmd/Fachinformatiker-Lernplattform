using Godot;
using Lernplattform.GodotEngine;

namespace Lernplattform.GodotSpiel.Arkade.SideScroller;

/// <summary>
/// Bild der Abschnitte 11 bis 30 (Weisung ARK-23, Plan SS-12 mit SS-12a): neue Gefahren, die vier grossen Gegner, Landschaften und Ziele, dazu die
/// Anbauten der Ausbauteile am Boot. Jede Art ist eine <see cref="Schar"/> (ein Zeichenaufruf fuer alle gleichen Stuecke, keiner, solange keins zu sehen ist);
/// die Anbauten werden in Rumpf und Arm geschmolzen und kosten keinen eigenen Aufruf. Farbregel 4a: Tuerkis = Strom/Bruch, Gelb = Schallziel, gelber
/// Griffring = greifen, Orange/Rot = Gefahr, Weiss-Hellblau leuchtend = Ziel fuer eine Mine.
/// </summary>
public sealed partial class Meereswelt
{
    private static readonly Color Eislicht = Color.FromHtml("#e6f6ff"), Koederfarbe = Color.FromHtml("#7fd8de"), Glutfarbe = Color.FromHtml("#ff7a2a"), Lavahell = Color.FromHtml("#ffd9a0");
    private static readonly Color Warngelb = Color.FromHtml("#ffd23a"), Kranlicht = Color.FromHtml("#ff8a2a"), Tintenfarbe = Color.FromHtml("#1b1730");

    /// <summary>So weit zieht sich die geschlagene Krake nach hinten zurueck: ihr Koerper (halb 2,2 tief) bleibt dann ganz hinter Stationsrohr und Boot.</summary>
    private const float KrakeZurueck = 4.2f;

    /// <summary>Mittellinie der Schiffe ueber der Fahrrinne: hinter dem Boot, so dass weder Rumpf (halbe Breite 1,3) noch Schraube (1,5) es schneiden.</summary>
    private const float SchiffZ = -2.6f;

    /// <summary>Spielfiguren der neuen Gefahren und Gegner: bei Nacht nie ganz dunkel.</summary>
    private static readonly (string Name, int Zahl)[] NeueFiguren =
    [
        ("zapfen", 10), ("kruste", 8), ("frost", 16), ("kiel", 2), ("bims", 10), ("koeder_klein", 6), ("koederlicht", 8), ("schiffsschraube", 2), ("baggerkopf", 2),
        ("eisberg", 1), ("riss", 5), ("brocken", 20), ("schlot_gross", 3), ("deckel", 3), ("deckel_zu", 3), ("lavabombe", 8), ("faenger", 1), ("kiefer", 1), ("krake", 1), ("tentakel", 180), ("saugnapf", 60),
        ("auge", 2), ("spalte", 5), ("geroell", 4), ("rauch", 90),
        // die 15 Tiere (ARK-62): so viele, wie davon gleichzeitig im Bild sein koennen (zwei Reihen Barrakudas, zwei Ketten Staatsquallen, zwei Zuege Krabben)
        ("g_muraene", 3), ("g_muraenenfels", 3), ("g_kugelfisch", 3), ("g_barrakuda", 2 * Regeln.Barrakudas), ("g_robbe", 2), ("g_hai", 2), ("g_maehne", 3), ("g_maehne_faeden", 3),
        ("g_glutaal", 3), ("g_eisenschnecke", 4), ("g_spuckfisch", 3), ("g_glutblase", 9), ("g_viperfisch", 3), ("g_schleimaal", 3), ("g_schleim", 12), ("g_staatsglied", 2 * Regeln.StaatsGlieder),
        ("g_muell", 4), ("g_kormoran", 2), ("g_blase", 24), ("g_wollkrabbe", 2 * Regeln.Wollkrabben),
        // versunkene Stadt (31 bis 40): was sich bewegt oder gegriffen wird, der Waechter, drei Tiere
        ("st_faellt", 10), ("st_torplatte", 3), ("st_kugel", 4), ("st_spiegel", 3), ("st_gesicht", 4), ("st_waechter", 3), ("st_platte", 24), ("st_truemmer", 6),
        ("w_koerper", 1), ("w_glied", 4), ("w_faust", 2), ("w_hand", 2), ("w_siegel", 4), ("w_kern", 1), ("g_krebshaus", 4), ("g_krebs", 4), ("g_feuerfisch", 4), ("g_rochen", 4),
    ];

    /// <summary>Kulisse der neuen Landschaften: bei Nacht so dunkel wie Fels und Klippen.</summary>
    private static readonly (string Name, int Zahl)[] NeueKulisse =
    [
        ("eisfels", 70), ("eisdecke", 4), ("lavastein", 70), ("roehrenwurm", 60), ("reifen", 20), ("poller", 12), ("walskelett", 2), ("feuerberg", 1),
        ("rumpf", 2), ("furche", 40),
        ("st_saeule", 50), ("st_stumpf", 30), ("st_trommel", 36), ("st_tempel", 6), ("st_aquaedukt", 40), ("st_haus", 20), ("st_amphore", 40), ("st_statue", 10), ("st_koralle", 90), ("st_treppe", 6),
        ("st_pflaster", 60), ("st_tor", 3),
    ];

    /// <summary>Stuecke, die dasselbe Netz wie ein Bauwerk der Kulisse zeigen, aber als Spielfigur (bei Nacht nie ganz dunkel).</summary>
    private static string NetzVon(string name) => name switch { "st_faellt" => "st_saeule", "st_truemmer" => "st_trommel", _ => name };

    /// <summary>Bei Tag haben beide denselben Stoff: dann kommen die Stuecke in die Schar der Kulisse, das spart je einen Zeichenaufruf.</summary>
    private Schar SpielSchar(string name) => _scharen[_abschnitt.Nacht ? name : NetzVon(name)];

    private readonly HashSet<string> _neueNamen = [];
    private string _neuerAnbau = "";
    private Einzeln _rumpf = null!;
    private Mesh? _rumpfLeuchtet, _armLeuchtet, _rumpfNormal, _armNormal;
    /// <summary>So viel laenger haengt der Arm mit dem Ausbauteil „Langer Arm“ (sieht man auch in Ruhe).</summary>
    private float _armZusatz;
    /// <summary>Wie dicht die Tinte der Krake gerade ist (0 bis 1) und wann zuletzt gerechnet.</summary>
    private float _tinte, _tintenUhr;

    /// <summary>Kleine Modelle mit gleichem Stoff teilen sich je einen Zeichenaufruf; das Netz jeder Gruppe bleibt klein (<see cref="Schar.Gemeinsam"/>).</summary>
    private void GemeinsameScharen()
    {
        Gemeinsam("kleinteile", _gemeinsamStoff, 100, "muffe", "funke");
        Gemeinsam("kabelteile", _gemeinsamStoff, 20, "bruch", "ring", "kiste");
        Gemeinsam("waechterteile", _gemeinsamStoff, 12, "w_glied", "w_kern", "riss");
        if (_abschnitt.Kulisse.Landschaft == "stadt")
        {
            Gemeinsam("stadtteile", ArkadeFesthalten.Halten((ShaderMaterial)KulissenStoff("st_tor").Duplicate()), 60, "st_trommel", "st_treppe", "st_tor", "st_haus");
        }
    }

    private void Gemeinsam(string gruppe, ShaderMaterial stoff, int platz, params string[] namen)
    {
        var scharen = Schar.Gemeinsam([.. namen.Select(Netz)], stoff, platz);
        foreach (var (name, schar) in namen.Prepend(gruppe).Zip(scharen))
        {
            AddChild(_scharen[name] = schar);
        }
    }

    private void NeueScharen()
    {
        foreach (var (name, zahl) in NeueFiguren.Concat(NeueKulisse))
        {
            if (!_scharen.ContainsKey(name))
            {
                _scharen[name] = new Schar(Netz(NetzVon(name)), NeueKulisse.Any(k => k.Name == name) ? KulissenStoff(name) : _spielStoff, zahl);
                AddChild(_scharen[name]);
                _neueNamen.Add(name);
            }
        }
        // Tinte der Krake: weiche, durchscheinende Wolken (eigener Stoff, ein Aufruf, keiner, solange keine Tinte da ist)
        if (!_scharen.ContainsKey("tinte"))
        {
            _scharen["tinte"] = new Schar(ArkadeFesthalten.Halten(new QuadMesh { Size = Vector2.One }), UeberDemLicht("tinte"), 40, mitForm: true);
            AddChild(_scharen["tinte"]);
        }
        if (!_scharen.ContainsKey("welle"))
        {
            _wellenStoff = Stoff("welle");
            _wellenStoff.SetShaderParameter("grund", Bild("grund"));
            _scharen["welle"] = new Schar(Netz("welle"), _wellenStoff, 1);
            AddChild(_scharen["welle"]);
        }
        // weicher Schatten am Grund (Weisung ARK-88): ein flaches Viereck mit eigenem Stoff statt einer schwarzen Scheibe
        if (!_scharen.ContainsKey("schatten"))
        {
            _scharen["schatten"] = new Schar(ArkadeFesthalten.Halten(new PlaneMesh { Size = new Vector2(2.6f, 1.9f) }), UeberDemLicht("schatten"), 12);
            AddChild(_scharen["schatten"]);
        }
        // das Ziel des Abschnitts: nur sein eigenes Modell
        if (!_scharen.ContainsKey(_abschnitt.Kulisse.Ziel))
        {
            _scharen[_abschnitt.Kulisse.Ziel] = new Schar(Netz(_abschnitt.Kulisse.Ziel), _spielStoff, 1);
            AddChild(_scharen[_abschnitt.Kulisse.Ziel]);
        }
    }

    /// <summary>Wie tief und wie gross ein Stueck der neuen Kulisse steht; null = wie bisher.</summary>
    private static (float Tiefe, float Gross)? NeueKulisseStellen(string name, float w, Random z) => name switch
    {
        "eisfels" or "lavastein" => (-3.5f - (w * w * 26f), 0.7f + (z.NextSingle() * 1.5f) + (w * w * 1.6f)),
        "roehrenwurm" => (w < 0.3f ? 0.9f + (z.NextSingle() * 2.2f) : -1f - (z.NextSingle() * 9f), 0.7f + (z.NextSingle() * 0.7f)),
        "st_saeule" or "st_stumpf" => (-3.2f - (w * 20f), 0.85f + (z.NextSingle() * 0.4f)),
        "st_trommel" => (-2.2f - (w * 12f), 0.8f + (z.NextSingle() * 0.4f)),
        "st_haus" => (-11f - (w * 16f), 1f + (z.NextSingle() * 0.6f)),
        "st_amphore" => (-1.3f - (w * 6f), 0.75f + (z.NextSingle() * 0.45f)),
        "st_koralle" => (w < 0.15f ? 3f + (z.NextSingle() * 1.2f) : -1.6f - (w * 12f), w < 0.15f ? 0.6f + (z.NextSingle() * 0.3f) : 0.8f + (z.NextSingle() * 1.1f)),
        "st_pflaster" => (-1.6f - (w * 5f), 1f),
        "reifen" or "poller" => (-1.8f - (w * 6f), 0.9f + (z.NextSingle() * 0.3f)),
        _ => null,
    };

    /// <summary>
    /// Ein durchsichtiger Stoff, der immer nach dem Schein der Lampen gezeichnet wird (Godots <see cref="Material.RenderPriority"/>). Alle Scharen liegen fuer Godot
    /// gleich weit weg; ohne Rang entschied, welche zuletzt sichtbar wurde, und je nach Rechner lag das Licht ueber dem Warnschatten eines fallenden Containers.
    /// </summary>
    private static ShaderMaterial UeberDemLicht(string name)
    {
        var stoff = Stoff(name);
        stoff.RenderPriority = 1;
        return stoff;
    }

    // ---------- Anbauten der Ausbauteile ----------

    /// <summary>
    /// Schmilzt die Anbauten der eingebauten Teile mit Godots <see cref="SurfaceTool.AppendFrom"/> in Rumpf und Arm (die Dateien bleiben unveraendert).
    /// <paramref name="neu"/> = das zuletzt gewaehlte Teil: zu Beginn des Abschnitts leuchtet dieser Anbau kurz auf.
    /// </summary>
    public void Ausbauen(IReadOnlyList<string> teile, string neu)
    {
        _neuerAnbau = neu;
        var stufen = teile.GroupBy(t => t).Select(g => (Kennung: g.Key, Stufe: Math.Min(2, g.Count()), Gold: g.Count() >= Ausbau.HoechsteStufe)).ToList();
        var namen = stufen.SelectMany(s => s.Stufe == 2 ? new[] { s.Kennung, s.Kennung + "_2" } : [s.Kennung]).ToList();
        var neuNamen = neu.Length == 0 ? [] : stufen.Where(s => s.Kennung == neu).Select(s => s.Stufe == 2 ? neu + "_2" : neu).ToList();
        var gold = stufen.Where(s => s.Gold).SelectMany(s => new[] { s.Kennung, s.Kennung + "_2" }).ToHashSet();
        // wie weit der Arm mit Langem Arm tiefer haengt, wie in der Skizze SS-12a (dieselben Zahlen im Bau: Anbauten.ArmZusatz)
        _armZusatz = stufen.FirstOrDefault(s => s.Kennung == "langer_arm").Stufe switch { 1 => 0.9f, 2 => 1.6f, _ => 0f };
        (_rumpfNormal, _rumpfLeuchtet) = (Geschmolzen("boot", "", namen, [], gold), neuNamen.Count > 0 ? Geschmolzen("boot", "", namen, neuNamen, gold) : null);
        // mit Langem Arm nehmen Teile am Arm ihre Fassung fuer das Teleskop (anbau_<teil>_lang_arm), wo es eine gibt: die Spule sitzt dann um das dicke Rohr
        var lang = _armZusatz > 0;
        (_armNormal, _armLeuchtet) = (Geschmolzen("arm", "_arm", namen, [], gold, lang), neuNamen.Count > 0 ? Geschmolzen("arm", "_arm", namen, neuNamen, gold, lang) : null);
        _rumpf.Mesh = _rumpfNormal;
        _arm.Mesh = _armNormal;
    }

    private static Mesh Geschmolzen(string grund, string endung, List<string> namen, List<string> leuchten, HashSet<string> gold, bool lang = false)
    {
        var basis = Netz(grund);
        var dazu = namen.Select(n => (Name: n, Pfad: Pfad(n))).Where(n => ResourceLoader.Exists(n.Pfad)).ToList();
        if (dazu.Count == 0)
        {
            return basis;
        }
        var st = new SurfaceTool();
        st.AppendFrom(basis, 0, Transform3D.Identity);
        foreach (var (name, pfad) in dazu)
        {
            var netz = ArkadeFesthalten.Laden<Mesh>(pfad);
            netz = gold.Contains(name) ? Golden(netz) : netz;
            netz = leuchten.Contains(name) ? Leuchtend(netz) : netz;
            st.AppendFrom(netz, 0, Transform3D.Identity);
            // das eben gebaute Netz gehoert nur diesem Aufruf: bis hierher festhalten
            GC.KeepAlive(netz);
        }
        return ArkadeFesthalten.Halten(st.Commit());

        string Pfad(string n) => lang && ResourceLoader.Exists($"{Ordner}modelle/anbau_{n}_lang{endung}.res")
            ? $"{Ordner}modelle/anbau_{n}_lang{endung}.res" : $"{Ordner}modelle/anbau_{n}{endung}.res";
    }

    /// <summary>Dasselbe Netz, ganz selbstleuchtend (UV.x = 1 im Stoff): so blinkt ein neuer Anbau einmal auf.</summary>
    private static ArrayMesh Leuchtend(Mesh m)
    {
        var f = m.SurfaceGetArrays(0);
        var werte = f.Hole<Vector2[]>(Mesh.ArrayType.TexUV);
        for (var i = 0; i < werte.Length; i++)
        {
            werte[i].X = 1f;
        }
        f.Eintragen(Mesh.ArrayType.TexUV, werte);
        var farben = f.Hole<Color[]>(Mesh.ArrayType.Color);
        for (var i = 0; i < farben.Length; i++)
        {
            farben[i] = farben[i].Lerp(Colors.White, 0.35f);
        }
        f.Eintragen(Mesh.ArrayType.Color, farben);
        var neu = new ArrayMesh();
        NetzFelder.Flaeche(neu, Mesh.PrimitiveType.Triangles, f);
        return neu;
    }

    /// <summary>Stufe Gold (Weisung ARK-88): dieselbe Form in Gold; Hell und Dunkel der alten Farben bleiben, damit man die Einzelheiten weiter sieht.</summary>
    private static ArrayMesh Golden(Mesh m)
    {
        var f = m.SurfaceGetArrays(0);
        var farben = f.Hole<Color[]>(Mesh.ArrayType.Color);
        for (var i = 0; i < farben.Length; i++)
        {
            var hell = Mathf.Clamp(0.62f + (farben[i].Luminance * 0.5f), 0f, 1.08f);
            farben[i] = farben[i].Lerp(new Color(hell, 0.76f * hell, 0.2f * hell), 0.85f);
        }
        f.Eintragen(Mesh.ArrayType.Color, farben);
        var neu = new ArrayMesh();
        NetzFelder.Flaeche(neu, Mesh.PrimitiveType.Triangles, f);
        return neu;
    }

    /// <summary>Die ersten Sekunden eines Abschnitts nach der Wahl: der neue Anbau leuchtet kurz auf, das Boot bleibt ruhig (Nico 27.12.2026, ARK-85).</summary>
    private void AnbauMoment(Regeln r)
    {
        const float Dauer = 1.6f;
        if (_neuerAnbau.Length == 0 || r.Zeit >= Dauer || _rumpfLeuchtet is null)
        {
            if (_rumpf.Mesh != _rumpfNormal)
            {
                (_rumpf.Mesh, _arm.Mesh) = (_rumpfNormal, _armNormal);
            }
            return;
        }
        var an = Mathf.PosMod(r.Zeit, 0.4f) < 0.24f;
        (_rumpf.Mesh, _arm.Mesh) = an ? (_rumpfLeuchtet, _armLeuchtet ?? _armNormal) : (_rumpfNormal, _armNormal);
    }

    // ---------- Pruefung der Eisfinger (mit --zaehlen) ----------

    /// <summary>Gegenprobe <c>--eis-falsch</c>: der Frost beginnt 1,2 m unter der Eisdecke, wie vor der Verbesserung; dann muss die Pruefung Luecken melden.</summary>
    public bool EisFalsch { get; set; }

    /// <summary>Unterkante der gezeichneten Eisdecke in diesem Bild (NaN ohne Eisdecke).</summary>
    private float _eisdeckeUnten = float.NaN;

    private int _eisBilder, _eisLuecken, _eisAmGrund;

    /// <summary>Wo jeder Eisfinger zuletzt gezeichnet wurde, damit ein Schallring ihn in ganzer Laenge zerspringen laesst.</summary>
    private readonly Dictionary<float, (float Oben, float Spitze)> _fingerZuletzt = [];

    private readonly List<(float X, float Oben, float Spitze, float Seit)> _eisScherben = [];

    /// <summary>Ein Schallring hat einen Eisfinger getroffen: er zerspringt sichtbar.</summary>
    private void FingerZerspringt(float x)
    {
        if (_fingerZuletzt.Remove(x, out var z))
        {
            _eisScherben.Add((x, z.Oben, z.Spitze, _zeit));
        }
    }

    /// <summary>Jeder gezeichnete Eisfinger muss oben in der gezeichneten Eisdecke stecken (sein oberes Ende ueber ihrer Unterkante).</summary>
    private void EisPruefen(float oberstesGlied, float spitze, float grund)
    {
        _eisBilder++;
        if (float.IsNaN(_eisdeckeUnten) || oberstesGlied < _eisdeckeUnten)
        {
            _eisLuecken++;
        }
        if (spitze <= grund + 0.05f)
        {
            _eisAmGrund++;
        }
    }

    /// <summary>
    /// Eiszapfen (ARK-52, ARK-57 Punkt 3): ein Netz, oben breit in der Eisdecke, spitz nach unten; in y auf seine Laenge gestreckt, so folgt die
    /// Breite genau <see cref="Regeln.ZapfenHalb"/> (so weit macht er lahm). <paramref name="zerfall"/> 0 bis 1 = vom Schallring zerschlagen: er
    /// bricht ab, kippt, sinkt und zerfaellt in Splitter.
    /// </summary>
    private void EiszapfenZeigen(Regeln r, float x, float oben, float spitze, float zerfall)
    {
        // der Kragen des Netzes reicht 0,12 ueber den Ursprung: oben = Eisdecke + 0,3 setzt den Ursprung genau an die Unterkante der Decke
        var decke = oben - 0.3f;
        var lang = Mathf.Max(0.3f, decke - spitze);
        var drehen = new Basis(Vector3.Up, x * 0.7f);
        var ort = new Vector3(x, decke, 0.1f);
        var gross = Vector3.One;
        if (zerfall > 0)
        {
            var seite = Mathf.Sin(x) < 0 ? -1f : 1f;
            ort += new Vector3(seite * 0.6f * zerfall, -3f * zerfall * zerfall, 0);
            drehen = new Basis(Vector3.Back, seite * 1.2f * zerfall) * drehen;
            gross *= 1f - (0.8f * zerfall);
            for (var i = 0; i < 6; i++)
            {
                var w = (i * 1.05f) + x;
                var p = new Vector3(x + (Mathf.Cos(w) * 1.8f * zerfall), decke - (lang * (0.2f + (0.13f * i))) - (2f * zerfall * zerfall), 0.3f + (Mathf.Sin(w) * 0.4f));
                _scharen["brocken"].Dazu(new Transform3D(new Basis(Vector3.Back, w + (zerfall * 6f)).Scaled(Vector3.One * 0.12f * (1f - zerfall)), p), Colors.White);
            }
        }
        _scharen["frost"].Dazu(new Transform3D(drehen.Scaled(new Vector3(gross.X, lang * gross.Y, gross.Z)), ort), Colors.White);
    }

    /// <summary>
    /// Ein Zapfen, der gleich faellt, haengt an der Eisdecke (ARK-108): er reicht von ihr bis zu seiner Spitze, die bleibt genau, wo die Regeln sie haben.
    /// Reisst er ab, zerbricht der lange Schaft auf den ersten anderthalb Metern bis auf das Stueck, das trifft.
    /// </summary>
    private (Vector3 Ort, Vector3 Form) ZapfenLage(Regeln r, Faller f, Vector3 ort)
    {
        const float Lang = 1.6f;
        if (f.Zustand == FallZustand.Zittert)
        {
            _hingAmEis[f] = f.Y;
        }
        if (_abschnitt.Kulisse.Landschaft != "nordmeer" || !_hingAmEis.TryGetValue(f, out var anfang))
        {
            return (ort, Vector3.One);
        }
        var fest = 1f - Mathf.Clamp((anfang - f.Y) / 1.5f, 0f, 1f);
        var lang = Lang + ((r.Eisdecke - anfang) * fest);
        return (ort + (Vector3.Up * (lang - Lang)), new Vector3(1f + (0.5f * fest), lang / Lang, 1f + (0.5f * fest)));
    }

    /// <summary>Ort neben dem grossen Zapfen, Dicke und Laenge (mal 1,6 m).</summary>
    private static readonly (float X, float Z, float Dick, float Lang)[] KleineZapfen = [(-0.42f, -0.9f, 1.1f, 0.95f), (0.38f, 0.45f, 1f, 0.75f), (-0.8f, 0.7f, 0.8f, 0.55f), (0.85f, -1.4f, 0.95f, 0.7f), (1.2f, -0.4f, 0.65f, 0.45f)];

    /// <summary>Hoehe, auf der ein Zapfen hing, bevor er abriss.</summary>
    private readonly Dictionary<Faller, float> _hingAmEis = [];

    public string EisErgebnis() => $"EISFINGER Finger-Bilder {_eisBilder} lose unter der Decke {_eisLuecken} | bis zum Grund {_eisAmGrund}";

    // ---------- Landschaft und Ziel ----------

    private void LandschaftZeigen(Regeln r, float mitte)
    {
        var land = _abschnitt.Kulisse.Landschaft;
        var oben = r.Eisdecke;
        _eisdeckeUnten = land == "nordmeer" ? oben : float.NaN;
        switch (land)
        {
            case "nordmeer":
                // Eisdecke ueber dem ganzen Abschnitt, Stuecke zu 40 m; ganz hinten sieht man viel weiter nach links und rechts als am Kabel
                var weit = _halb * (_kamera.Position.Z + 44f) / Mathf.Max(1f, _kamera.Position.Z);
                for (var x = Mathf.Round((mitte - weit) / 40f) * 40f; x - 20f < mitte + weit; x += 40f)
                {
                    _scharen["eisdecke"].Dazu(new Transform3D(Basis.Identity, new Vector3(x, oben, 0)), Colors.White);
                }
                if (_abschnitt.Nacht)
                {
                    // Polarlicht faellt durch die Eisloecher: gruene Schleier weit hinten
                    for (var i = 0; i < 6; i++)
                    {
                        var x = mitte - 22f + Mathf.PosMod((i * 9.3f) - (mitte * 0.3f), 44f);
                        Licht(new Vector3(x, oben - 2.5f + Mathf.Sin((_zeit * 0.4f) + i), -14f), Color.FromHtml(i % 2 == 0 ? "#5cff9a" : "#3ae0c0"), 9f, 0.22f + (0.12f * Mathf.Sin((_zeit * 0.7f) + (i * 1.7f))), ohneKern: true);
                    }
                }
                break;
            case "feuergrund":
                // Glut am Grund weit hinten
                for (var i = 0; i < 4; i++)
                {
                    var x = mitte - 20f + Mathf.PosMod((i * 11.7f) - (mitte * 0.2f), 40f);
                    Licht(new Vector3(x, _abschnitt.Grund(x) - _abschnitt.Tiefer - 1.5f, -16f), Glutfarbe, 8f, 0.3f + (0.1f * Mathf.Sin((_zeit * 1.3f) + i)), ohneKern: true);
                }
                break;
            case "stadt":
                StadtLicht(mitte, oben);
                break;
            case "hafen":
                if (_abschnitt.Nacht)
                {
                    // Hafenlichter oben an der Oberflaeche
                    for (var i = 0; i < 7; i++)
                    {
                        var x = mitte - 24f + Mathf.PosMod((i * 7.1f) - (mitte * 0.15f), 48f);
                        Licht(new Vector3(x, oben + 0.5f, -12f), Color.FromHtml("#ffd890"), 2.6f, 0.65f, ohneKern: true);
                    }
                }
                break;
        }
    }

    // ---------- Gefahren ab Abschnitt 11 ----------

    private void NeueGefahrenZeigen(Regeln r)
    {
        foreach (var f in r.Faller.Where(f => f.Zustand != FallZustand.Wartet && Sichtbar(r, f.X)))
        {
            var boden = _abschnitt.KabelHoehe(f.X);
            if (f.Zustand == FallZustand.Weg)
            {
                // zersprungen oder aufgeschlagen: Splitter oder Staub verwehen
                if (f.Liegt < 1.2f)
                {
                    for (var i = 0; i < 8; i++)
                    {
                        var w = i * 0.8f;
                        _scharen[f.Container ? "blase" : "brocken"].Dazu(new Transform3D(Basis.FromScale(Vector3.One * (f.Container ? 0.25f : 0.1f) * (1.2f - f.Liegt)), new Vector3(f.X + (Mathf.Cos(w) * f.Liegt * 1.6f), boden + 0.3f + (Mathf.Sin(w) * 0.4f * f.Liegt), 0.4f)), f.Container ? new Color(0.7f, 0.65f, 0.55f) : f.Sorte == "stein" ? Steinfarbe : Colors.White);
                    }
                }
                if (f.Container)
                {
                    _scharen["container"].Dazu(new Transform3D(new Basis(Vector3.Up, 0.15f), new Vector3(f.X, boden - 0.2f, -0.8f)), Color.FromHtml("#7d3033"));
                }
                continue;
            }
            var zittern = f.Zustand == FallZustand.Zittert ? Mathf.Sin(_zeit * 60f) * 0.04f : 0f;
            var ort = new Vector3(f.X + zittern, f.Y, f.Container ? -0.6f : 0.2f);
            if (f.Container)
            {
                _scharen["container"].Dazu(new Transform3D(new Basis(Vector3.Back, zittern), ort + (Vector3.Down * 1.3f)), Color.FromHtml("#7d3033"));
                if (Mathf.PosMod(_zeit, 0.6f) < 0.3f && f.Zustand == FallZustand.Zittert)
                {
                    // oranges Kranlicht (Farbregel 4a: Gefahr, nicht Schallziel)
                    Licht(ort + new Vector3(0, 0.6f, 0.5f), Kranlicht, 2.4f, 0.9f);
                }
            }
            else if (f.Sorte == "stein")
            {
                // ein Stueck Saeule aus dem Tempel, taumelt beim Fallen
                SpielSchar("st_truemmer").Dazu(new Transform3D(new Basis(Vector3.Back, (f.X * 1.7f) + (f.Y * 0.5f) + (zittern * 2f)).Scaled(Vector3.One * 0.62f), ort), Colors.White);
            }
            else
            {
                var (lage, form) = ZapfenLage(r, f, ort);
                _scharen["zapfen"].Dazu(new Transform3D(new Basis(Vector3.Back, zittern * 2f) * Basis.FromScale(form), lage), Colors.White);
                if (f.Zustand == FallZustand.Zittert)
                {
                    // Splitter rieseln
                    for (var i = 0; i < 3; i++)
                    {
                        var t = Mathf.PosMod((_zeit * 1.6f) + (i * 0.33f), 1f);
                        _scharen["brocken"].Dazu(new Transform3D(Basis.FromScale(Vector3.One * 0.05f), ort + new Vector3((i - 1) * 0.12f, -1.6f - (t * 3f), 0.1f)), f.Sorte == "stein" ? Steinfarbe : Colors.White);
                    }
                }
            }
            // dunkler Schatten am Grund zeigt, wo es aufschlaegt; je naeher, desto dunkler und kleiner
            var nah = Mathf.Clamp(1f - ((f.Y - boden) / 9f), 0.2f, 1f);
            _scharen["schatten"].Dazu(new Transform3D(Basis.FromScale(Vector3.One * ((f.Container ? 1.3f : 0.55f) * (1.4f - (nah * 0.5f)))), new Vector3(f.X, boden + 0.04f, 0.4f)), new Color(1, 1, 1, nah));
        }
        // kleine Zapfen rings um den, der faellt: dort ist das Eis duenn; sie bleiben an der Decke, wenn er abreisst
        foreach (var (f, _) in _hingAmEis.Where(h => _abschnitt.Kulisse.Landschaft == "nordmeer" && h.Key.Sorte == "zapfen" && Sichtbar(r, h.Key.X)))
        {
            foreach (var (x, z, dick, lang) in KleineZapfen)
            {
                _scharen["zapfen"].Dazu(new Transform3D(new Basis(Vector3.Up, f.X + x) * Basis.FromScale(new Vector3(dick, lang, dick)), new Vector3(f.X + (x * (Mathf.Sin(f.X) < 0 ? -1f : 1f)), r.Eisdecke, 0.2f + z)), Colors.White);
            }
        }
        foreach (var f in r.Eisfinger.Where(f => f.Laenge > 0.05f && Sichtbar(r, f.X)))
        {
            // Frost waechst fest an der Eisdecke herab (oben beginnt er in der Decke): Glied an Glied bis zur Spitze, mit der Zeit bis auf den Grund
            var spitze = r.FingerSpitze(f);
            var oben = r.Eisdecke + 0.3f - (EisFalsch ? 1.2f : 0f);
            EisPruefen(oben, spitze, r.FingerGrund(f));
            _fingerZuletzt[f.X] = (oben, spitze);
            EiszapfenZeigen(r, f.X, oben, spitze, 0f);
            // kein Licht an der Spitze: leuchtendes Weiss-Hellblau ist nach der Farbregel ein Minenziel (ARK-52)
        }
        // vom Schallring zerschlagen: die Glieder fallen auseinander, sinken und vergehen in einer Dreiviertelsekunde
        foreach (var (x, oben, spitze, seit) in _eisScherben)
        {
            EiszapfenZeigen(r, x, oben, spitze, Mathf.Clamp((_zeit - seit) / 0.75f, 0f, 1f));
        }
        _eisScherben.RemoveAll(e => _zeit - e.Seit >= 0.75f);
        foreach (var k in r.Kiele.Where(k => k.Da && !k.Weg && Mathf.Abs(k.X - Mitte(r)) < _halb + 6f))
        {
            var boden = _kabel.Boden(k.X, -2.6f);
            _scharen["kiel"].Dazu(new Transform3D(new Basis(Vector3.Up, 0.3f), new Vector3(k.X, boden - 0.4f, -2.6f)), Colors.White);
            // die Furche, die er zieht, und die vor ihm, wo gleich der Bruch kommt
            for (var x = k.X - 0.6f; x > k.X - 14f; x -= 0.9f)
            {
                _scharen["furche"].Dazu(new Transform3D(Basis.FromScale(new Vector3(0.6f, 1f, 1f)), new Vector3(x, _kabel.Boden(x, -1.2f) + 0.02f, -1.2f)), Colors.White);
            }
            if (!float.IsNaN(k.Naechster) && Mathf.PosMod(_zeit, 0.5f) < 0.3f)
            {
                Licht(new Vector3(k.Naechster, _abschnitt.KabelHoehe(k.Naechster) + 0.2f, 0.6f), Warnorange, 2.2f, 0.5f);
            }
        }
        foreach (var b in r.AlleBims.Where(b => b.Wach && Sichtbar(r, b.X)))
        {
            var (x, y) = r.BimsOrt(b);
            if (b.Weg)
            {
                for (var i = 0; i < 10 && b.Zerfaellt < 1f; i++)
                {
                    var w = i * 0.63f;
                    _scharen["blase"].Dazu(new Transform3D(Basis.FromScale(Vector3.One * 0.16f * (1f - b.Zerfaellt)), new Vector3(x + (Mathf.Cos(w) * b.Zerfaellt * 1.5f), y + (Mathf.Sin(w) * b.Zerfaellt * 1.5f), 0.2f)), new Color(0.78f, 0.76f, 0.7f));
                }
                continue;
            }
            var riss = 1f - (0.18f * b.Treffer);
            _scharen["bims"].Dazu(new Transform3D(new Basis(Vector3.Back, (_zeit * 0.3f) + b.X).Scaled(Vector3.One * r.Werte.BimsRadius * riss), new Vector3(x, y, 0)), Colors.White);
        }
        foreach (var k in r.AlleKoeder.Where(k => Sichtbar(r, k.X)))
        {
            var (x, y) = r.KoederOrt(k);
            var weg = k.Flucht;
            var fisch = new Vector3(x + 1.1f + (weg * 3f), y + 0.35f, -0.4f - (weg * 2f));
            _scharen["koeder_klein"].Dazu(new Transform3D(new Basis(Vector3.Back, k.Biss > 0 ? 0.25f : 0f), fisch), Hell(r, x, y));
            if (!k.Weg)
            {
                // blasses Tuerkis, langsamer Puls, keine Funken: so sieht ein Koeder aus, nie ein Bruch
                var puls = 0.5f + (0.5f * Mathf.Sin(_zeit * 1.6f));
                _scharen["koederlicht"].Dazu(new Transform3D(Basis.FromScale(Vector3.One * 0.13f), new Vector3(x, y, 0)), new Color(Koederfarbe, 0.4f + (0.4f * puls)));
                Licht(new Vector3(x, y, 0.3f), Koederfarbe, 1.8f + puls, 0.25f + (0.25f * puls), ohneKern: true);
            }
        }
        WellenZeigen(r, Mitte(r));
        foreach (var s in r.Soege.Where(s => s.Laenge > 0))
        {
            SogZeigen(r, s);
        }
    }

    /// <summary>
    /// Wasseroberflaeche im Sturm (ARK-108): eine Flaeche ueber das ganze Bild statt einzelner Boegen. Der Stoff bekommt die beiden Stellen, an denen es
    /// zieht: von, bis und wie hoch sich die Wellen dort gerade auftuermen.
    /// </summary>
    private void WellenZeigen(Regeln r, float mitte)
    {
        if (!r.Soege.Any(s => s.Welle) && !_wellenDa)
        {
            return;
        }
        _wellenDa = true;
        var nah = r.Soege.Where(s => s.Welle && !s.Weg && s.Laenge > 0).OrderBy(s => Mathf.Max(0f, Mathf.Max(s.Meter - mitte, mitte - s.Meter - s.Laenge))).Take(2).ToList();
        for (var i = 0; i < 2; i++)
        {
            var s = i < nah.Count ? nah[i] : null;
            // sie waechst und faellt weich, auch wenn der Sog schlagartig einsetzt
            var ziel = s is null ? 0f : s.An ? 1f : s.Warnt ? 0.45f + (0.15f * Mathf.Sin(_zeit * 6f)) : 0.15f;
            if (s is not null)
            {
                _wellenHoch[s] = _wellenHoch.TryGetValue(s, out var war) ? Mathf.Lerp(war, ziel, 1f - Mathf.Exp(-6f * Mathf.Clamp(_zeit - _wellenUhr, 0f, 0.2f))) : ziel;
            }
            _wellenZug[i] = s is null ? Vector4.Zero : new Vector4(s.Meter, s.Meter + s.Laenge, _wellenHoch[s], 0f);
            _wellenStoff.SetShaderParameter(i == 0 ? "zug_a" : "zug_b", _wellenZug[i]);
        }
        _wellenUhr = _zeit;
        _wellenStoff.SetShaderParameter("zeit", _zeit);
        // dieselbe Wasserfarbe wie Dunst und Fernsicht, auch wenn der Spieler das Bild heller stellt
        _wellenStoff.SetShaderParameter("wasser", new Vector3(_wasserFarbe.R, _wasserFarbe.G, _wasserFarbe.B));
        // das Netz rueckt in ganzen Maschen mit, die Wellen haengen am Ort in der Welt
        _scharen["welle"].Dazu(new Transform3D(Basis.Identity, new Vector3(Mathf.Round(mitte / 4f) * 4f, r.Eisdecke, 0f)), Colors.White);
    }

    /// <summary>Hoehe der gezeichneten Wasseroberflaeche an einer Stelle: dieselbe Rechnung wie in <c>welle.gdshader</c>, damit schwimmt, was darauf treibt.</summary>
    private float WellenHoehe(Regeln r, float x, float z)
    {
        var zug = Mathf.Max(Bereich(_wellenZug[0]), Bereich(_wellenZug[1]));
        var h = Welle(0.23f, 0.11f, 1.1f, 0.34f) + Welle(0.41f, -0.29f, 1.6f, 0.2f) + Welle(-0.13f, 0.37f, 1.3f, 0.22f) + Welle(0.71f, 0.17f, 2.1f, 0.1f) + Welle(0.59f, 0.53f, 2.4f, 0.08f);
        return r.Eisdecke + (h * (0.75f + (1.1f * zug)));

        float Welle(float kx, float kz, float tempo, float hoch) => Mathf.Sin((x * kx) + (z * kz) + (_zeit * tempo)) * hoch;
        float Bereich(Vector4 b) => b.Z * Mathf.SmoothStep(b.X - 5f, b.X + 3f, x) * (1f - Mathf.SmoothStep(b.Y - 3f, b.Y + 5f, x));
    }

    private readonly Vector4[] _wellenZug = new Vector4[2];
    private readonly Dictionary<Sog, float> _wellenHoch = [];
    private ShaderMaterial _wellenStoff = null!;
    private float _wellenUhr;
    private bool _wellenDa;

    private void SogZeigen(Regeln r, Sog s)
    {
        if (s.Welle)
        {
            if (s.Meter > Mitte(r) + _halb + 6f || s.Meter + s.Laenge < Mitte(r) - _halb - 6f)
            {
                return;
            }
            // wo es zieht, tuermt sich die Oberflaeche auf und schaeumt (WellenZeigen); hier wandern die Schaumstriche nach oben
            for (var i = 0; i < (s.An ? 24 : 0); i++)
            {
                var t = Mathf.PosMod((_zeit * 1.2f) + (i * 0.137f), 1f);
                var x = Mathf.Clamp(Mitte(r) - _halb + (Mathf.PosMod(i * 3.7f, 1f) * 2f * _halb), s.Meter, s.Meter + s.Laenge);
                _scharen["blase"].Dazu(new Transform3D(Basis.FromScale(new Vector3(0.04f, 0.35f, 0.04f)), new Vector3(x, r.Decke - 6f + (t * 7f), -0.5f + (Mathf.Sin(i) * 1.2f))), new Color(0.85f, 0.95f, 1f, 1.1f));
            }
            return;
        }
        // ein Schiff ist sichtbar, sobald irgendein Teil von Bug bis Heck im Bild ist, nicht erst seine Schraube
        var sichtbar = s.Sorte == "schraube" ? Mathf.Abs(s.X + ((Regeln.SchiffHeck - Regeln.SchiffBug) / 2f) - Mitte(r)) < _halb + 3f + ((Regeln.SchiffBug + Regeln.SchiffHeck) / 2f) : Sichtbar(r, s.X);
        if (!s.Da || s.Weg || !sichtbar)
        {
            return;
        }
        var kopf = new Vector3(s.X, s.Y, -0.6f);
        if (s.Sorte == "schraube")
        {
            // Schraube und Schiff teilen einen Ort: der Rumpf liegt vor der Schraube (das Schiff faehrt nach links), seine Mittellinie hinter dem Boot
            var heck = new Vector3(s.X, s.Y, SchiffZ);
            _scharen["schiffsschraube"].Dazu(new Transform3D(new Basis(Vector3.Right, _zeit * (s.An ? 9f : 2f)), heck), Colors.White);
            _scharen["rumpf"].Dazu(new Transform3D(Basis.Identity, heck), Colors.White);
        }
        else
        {
            _scharen["baggerkopf"].Dazu(new Transform3D(new Basis(Vector3.Back, Mathf.Sin(_zeit * 2f) * 0.03f), new Vector3(s.X, _abschnitt.KabelHoehe(s.X) - 0.3f, -0.9f)), Colors.White);
        }
        // was er ansaugt: Blasen oder Sand stroemen zu ihm hin
        for (var i = 0; i < (s.An ? 26 : 8); i++)
        {
            var t = Mathf.PosMod((_zeit * (s.An ? 1.3f : 0.5f)) + (i * 0.113f), 1f);
            var w = i * 2.39f;
            var weit = s.Sorte == "bagger" ? 4.5f : 5.5f;
            var von = kopf + new Vector3(Mathf.Cos(w) * weit, Mathf.Sin(w) * weit * 0.6f, 0.3f);
            _scharen["blase"].Dazu(new Transform3D(Basis.FromScale(Vector3.One * 0.07f), von.Lerp(kopf, t)), s.Sorte == "bagger" ? new Color(0.85f, 0.78f, 0.6f, 1f) : Colors.White);
        }
        if (s.Warnt)
        {
            Licht(kopf + new Vector3(0, 0, 1f), Warnorange, 3.2f, 0.25f + (0.25f * Mathf.Abs(Mathf.Sin(_zeit * 9f))));
        }
    }

    /// <summary>Vereiste und schwingende Brueche: die Kruste liegt darueber, sonst wie jeder Bruch.</summary>
    private void KrusteZeigen(Regeln r, Bruch b, Transform3D ort)
    {
        if (b.Vereist && !b.Geflickt)
        {
            _scharen["kruste"].Dazu(ort, Colors.White);
        }
    }

    // ---------- grosse Gegner ----------

    private void BossZeigen(Regeln r)
    {
        if (r.Boss is not { Zustand: not BossZustand.Wartet } b)
        {
            return;
        }
        switch (b.Sorte)
        {
            case "eisberg": EisbergZeigen(r, b); break;
            case "feuerberg": FeuerbergZeigen(r, b); break;
            case "lichtfaenger": FaengerZeigen(r, b); break;
            case "krake": KrakeZeigen(r, b); break;
            case "waechter": WaechterZeigen(r, b); break;
        }
    }

    private void EisbergZeigen(Regeln r, Boss b)
    {
        var knarrt = b.RissLeuchtet ? Mathf.Sin(_zeit * 30f) * 0.02f : 0f;
        _scharen["eisberg"].Dazu(new Transform3D(new Basis(Vector3.Back, knarrt).Scaled(new Vector3(0.75f, 1f, 1f)), new Vector3(b.X, b.Y - 1.2f + b.Hub, -1.6f)), Colors.White);
        for (var i = 0; i < Regeln.Risse.Length; i++)
        {
            var (x, y) = r.RissOrt(b, i);
            var offen = i == b.Treffer && b.Zustand == BossZustand.Kampf;
            var leuchtet = offen && b.RissLeuchtet;
            // geschlagene Risse bleiben dunkel als Narbe, der offene leuchtet weiss-hellblau (Minenziel, Farbregel 4a)
            _scharen["riss"].Dazu(new Transform3D(new Basis(Vector3.Back, 0.2f * i), new Vector3(x, y, 1.2f)), leuchtet ? new Color(0.88f, 0.97f, 1f, 1f) : new Color(0.55f, 0.7f, 0.8f, i < b.Treffer ? 0.15f : 0.3f));
            if (leuchtet)
            {
                Licht(new Vector3(x, y, 1.6f), Eislicht, 3.4f + Mathf.Sin(_zeit * 8f), 0.75f);
            }
        }
    }

    private const float SchlotZuDauer = 2f;

    /// <summary>Schlote, die eben zugesetzt wurden (Ort des Steins, seit wann), fuer Dampfstoss und erloeschende Glut.</summary>
    private readonly List<(float X, float Y, float Seit)> _schlotZu = [];

    /// <summary>Tiefe der Schlote am Feuerberg; ein Deckelstein darauf sitzt genau hier.</summary>
    private const float SchlotTiefe = -1.3f;

    private void FeuerbergZeigen(Regeln r, Boss b)
    {
        _scharen["feuerberg"].Dazu(new Transform3D(Basis.Identity, new Vector3(b.X, _abschnitt.KabelHoehe(b.X) - 1.2f, -12f)), Colors.White);
        foreach (var s in b.Schlote)
        {
            var fuss = new Vector3(s.X, _abschnitt.KabelHoehe(s.X) - 0.5f, SchlotTiefe);
            _scharen["schlot_gross"].Dazu(new Transform3D(Basis.Identity, fuss), Colors.White);
            var muendung = fuss + new Vector3(0, 3.3f, 0.4f);
            switch (s.Zustand)
            {
                case SchlotZustand.Warm: Licht(muendung, Color.FromHtml("#a8281c"), 2.4f, 0.55f); break;
                case SchlotZustand.Heiss: Licht(muendung, Lavahell, 3.4f + Mathf.Sin(_zeit * 12f), 0.6f + (0.35f * Mathf.Abs(Mathf.Sin(_zeit * 9f)))); break;
                case SchlotZustand.Ausbruch:
                    Licht(muendung, Lavahell, 5.2f, 0.95f);
                    for (var i = 0; i < 12; i++)
                    {
                        var t = Mathf.PosMod((_zeit * 1.8f) + (i / 12f), 1f);
                        _scharen["blase"].Dazu(new Transform3D(Basis.FromScale(Vector3.One * (0.2f + (0.35f * t))), muendung + new Vector3(Mathf.Sin(i * 2.1f) * t * 0.9f, t * 4f, 0)), new Color(1.1f, 0.5f, 0.25f, 0.9f));
                    }
                    break;
            }
        }
        foreach (var d in b.Deckel)
        {
            // auf dem Schlot sitzt er gerade auf der Muendung (gleiche Tiefe wie der Schlot), dunkel und ohne Griffring: zu ist fertig (ARK-52);
            // sonst liegt er schraeg vorn am Grund, mit gelbem Griffring
            var (dreh, tiefe) = d.Auf is not null ? (Basis.Identity, SchlotTiefe) : (new Basis(Vector3.Back, 0.15f), 0f);
            _scharen[d.Auf is not null ? "deckel_zu" : "deckel"].Dazu(new Transform3D(dreh, new Vector3(d.X, d.Y, tiefe)), Colors.White);
        }
        // eben zugesetzt: die Glut unter dem Stein erlischt, ein Dampfstoss zischt aus den Fugen und steigt auf
        foreach (var (x, y, seit) in _schlotZu)
        {
            var t = (_zeit - seit) / SchlotZuDauer;
            var ort = new Vector3(x, y, SchlotTiefe + 0.4f);
            Licht(ort, Glutfarbe, 3f * (1f - t), 0.8f * (1f - t) * (1f - t));
            for (var i = 0; i < 24; i++)
            {
                var a = Mathf.PosMod((t * 1.6f) + (i / 24f), 1f) * Mathf.Min(1f, t * 6f);
                var seite = Mathf.Sin(i * 2.4f);
                _scharen["blase"].Dazu(new Transform3D(Basis.FromScale(Vector3.One * (0.08f + (0.22f * a))), ort + new Vector3((seite * 0.8f) + (seite * a * 0.6f), 0.2f + (a * 3f), Mathf.Cos(i * 1.7f) * 0.3f)),
                    new Color(0.92f, 0.94f, 0.96f, 0.75f * (1f - a) * (1f - t)));
            }
        }
        _schlotZu.RemoveAll(z => _zeit - z.Seit >= SchlotZuDauer);
        foreach (var bombe in b.Bomben.Where(x => !x.Weg))
        {
            var t = Mathf.Clamp(bombe.Geflogen / r.Werte.BombeFlug, 0f, 1f);
            var (x, y) = bombe.Wurf.Ort(t);
            _scharen["lavabombe"].Dazu(new Transform3D(new Basis(Vector3.Back, _zeit * 5f).Scaled(Vector3.One * 0.42f), new Vector3(x, y, 0.2f)), Colors.White);
            Licht(new Vector3(x, y, 0.6f), Glutfarbe, 2f, 0.7f);
            // ihr Ziel gluehlt vorher als orange-roter Kreis am Grund
            Licht(new Vector3(bombe.Wurf.Ziel.X, bombe.Wurf.Ziel.Y + 0.1f, 0.5f), Color.FromHtml("#ff4a20"), 1.8f + (t * 1.6f), 0.35f + (0.5f * t));
        }
    }

    private void FaengerZeigen(Regeln r, Boss b)
    {
        var ort = new Vector3(b.X, b.Y, -0.8f);
        _scharen["faenger"].Dazu(new Transform3D(new Basis(Vector3.Back, Mathf.Sin(_zeit * 0.6f) * 0.04f), ort), Hell(r, b.X - 2f, b.Y));
        var auf = b.Phase switch
        {
            FaengerPhase.Naht => Mathf.Min(1f, b.PhaseUhr * 0.5f) * 0.5f,
            FaengerPhase.Schnappt => 0.9f,
            _ => 0.05f,
        };
        _scharen["kiefer"].Dazu(new Transform3D(new Basis(Vector3.Back, auf), ort + new Vector3(-1.2f, 0.1f, 0)), Hell(r, b.X - 2f, b.Y));
        if (b.Phase == FaengerPhase.Geblendet)
        {
            Licht(ort + new Vector3(-1.6f, 0.55f, 2.2f), Colors.White, 4f, 0.5f + (0.4f * Mathf.Sin(_zeit * 30f)));
        }
        var (ax, ay) = r.AugeOrt(b);
        // das gelbe Auge glaenzt immer ein wenig, im Bootslicht stark
        Licht(new Vector3(ax, ay, 0.8f), Warngelb, 1.6f, 0.35f + (0.3f * (1f - Mathf.SmoothStep(4f, 9f, Mathf.Abs(r.BootX - ax)))));
        foreach (var (x, y) in r.FaengerKoeder(b))
        {
            var puls = 0.5f + (0.5f * Mathf.Sin(_zeit * 1.5f));
            _scharen["koederlicht"].Dazu(new Transform3D(Basis.FromScale(Vector3.One * 0.22f), new Vector3(x, y, 0)), new Color(Koederfarbe, 0.45f + (0.45f * puls)));
            Licht(new Vector3(x, y, 0.3f), Koederfarbe, 2.4f + puls, 0.3f + (0.25f * puls), ohneKern: true);
        }
    }

    private void KrakeZeigen(Regeln r, Boss b)
    {
        // geschlagen zieht sich die Krake zuerst nach hinten zurueck (hinter Stationsrohr und Boot), dann stoesst sie sich nach oben rechts davon
        var zurueck = b.Zustand == BossZustand.Besiegt ? Mathf.SmoothStep(0f, 1f, Mathf.Min(1f, b.Uhr / 1.2f)) : 0f;
        var hinten = KrakeZurueck * zurueck;
        // nach einer Mine ins Auge zuckt sie kurz zusammen und schuettelt sich
        var zuck = b.Zuckt < 1.2f ? (1.2f - b.Zuckt) / 1.2f : 0f;
        var atem = 1f + (0.03f * Mathf.Sin(_zeit * 1.3f));
        var koerper = new Vector3(b.X + (Mathf.Sin(_zeit * 40f) * 0.18f * zuck), b.Y, -1.4f - hinten);
        var form = new Vector3(1f + (0.08f * zuck), atem * (1f - (0.12f * zuck)), 1f);
        _scharen["krake"].Dazu(new Transform3D(new Basis(Vector3.Back, Mathf.Sin(_zeit * 0.5f) * 0.04f).Scaled(form), koerper), Colors.White);
        if (b.AugenAuf && b.Zustand != BossZustand.Besiegt)
        {
            // offen: zwei grosse, gelb leuchtende Augen zum Boot hin (Minenziel)
            foreach (var x in new[] { -0.95f, 0.95f })
            {
                _scharen["auge"].Dazu(new Transform3D(Basis.Identity, koerper + new Vector3(x, 0.3f, 1.62f)), new Color(1f, 0.84f, 0.2f, 1f));
            }
            Licht(koerper + new Vector3(0, 0.3f, 2.4f), Warngelb, 2.4f, 0.6f + (0.15f * Mathf.Sin(_zeit * 3f)));
        }
        // alle Arme setzen unten am Kopf an (unter dem Kranz), dick am Ansatz, spitz am Ende (Konzept SS-12 Bild 11)
        Vector3 Ansatz(float x) => koerper + new Vector3(x, -1.6f, 0.9f);
        // vier freie Arme: zwei seitlich hoch, zwei flach ueber den Grund, jede Spitze rollt sich ein; sie halten nichts, nur Gestalt
        for (var i = 0; i < 4; i++)
        {
            var seite = i % 2 == 0 ? 1f : -1f;
            var oben = i < 2;
            var wiegt = Mathf.Sin((_zeit * 0.9f) + (i * 1.7f));
            var (richtung, laenge, biegung, rollt) = oben ? (-0.35f, 6.5f, 0.28f, 2.0f) : (-1.0f, 5.5f, 0.32f, 1.8f);
            FreierArm(Ansatz(seite * (oben ? 1.3f : 0.6f)), seite, richtung + (0.06f * Mathf.Sin((_zeit * 0.7f) + i)), laenge, biegung + (0.05f * wiegt), rollt, 1.5f);
        }
        // losgelassene Arme schwingen zurueck nach oben und rollen sich ein (die letzten zwei, mehr Arme hat sie nicht frei)
        foreach (var arm in b.Arme.Where(a => a.Los || b.Zustand == BossZustand.Besiegt).TakeLast(2))
        {
            var w = Mathf.Sin(_zeit + arm.X);
            FreierArm(Ansatz(-0.3f), -1f, 0.2f + (0.1f * w), 5f, 0.35f, 2.2f, 1.3f);
        }
        foreach (var arm in b.Arme)
        {
            if (arm.Los || b.Zustand == BossZustand.Besiegt)
            {
                continue;
            }
            var kabel = new Vector3(arm.X, _abschnitt.KabelHoehe(arm.X), 0.25f);
            // ein Arm, der eben zugreift, schiesst erst heran (Da laeuft ab dem Zugriff)
            var greift = Mathf.Clamp(arm.Da, 0f, 1f);
            var ruck = Mathf.Sin((_zeit * 2.2f) + arm.X) * 0.15f;
            var von = Ansatz(-0.3f);
            var bis = von.Lerp(kabel + new Vector3(0.6f, 0.35f + ruck, 0), greift);
            // erst nach unten aus dem Kranz, dann im Bogen zum Kabel
            ArmKette(Bogen(von, von + new Vector3(-0.4f, -2.2f, 0), bis + new Vector3(1.6f, 1.2f, 0), bis), 1.4f, 0.55f);
            if (greift < 1f)
            {
                continue;
            }
            // das Ende wickelt sich ums Kabel; die Saugnaepfe darauf leuchten gelb (Schallziel)
            for (var i = 0; i < 4; i++)
            {
                var x = arm.X + 0.5f - (i * 0.55f);
                var y = _abschnitt.KabelHoehe(x) + 0.32f + (Mathf.Sin(i * 1.7f) * 0.08f);
                _scharen["tentakel"].Dazu(new Transform3D(new Basis(Vector3.Back, Mathf.Pi).Scaled(Vector3.One * 0.62f), new Vector3(x + 0.3f, y, 0.25f)), Colors.White);
                _scharen["saugnapf"].Dazu(new Transform3D(Basis.FromScale(Vector3.One * 0.12f), new Vector3(x, y + 0.08f, 0.5f)), Colors.White);
            }
        }
        if (b.Schlag > 0 && b.Zustand != BossZustand.Besiegt)
        {
            var warnung = r.Werte.SchlagWarnung;
            var boden = new Vector3(b.SchlagX, _abschnitt.KabelHoehe(b.SchlagX), 0.2f);
            var oben = boden + new Vector3(0.4f, 6.5f, 0);
            var spitze = b.Schlag < warnung ? oben + new Vector3(0, Mathf.Sin(_zeit * 10f) * 0.2f, 0) : boden.Lerp(oben, Mathf.Clamp((b.Schlag - warnung) * 1.4f, 0f, 1f));
            var ansatz = Ansatz(0.3f);
            ArmKette(Bogen(ansatz, ansatz + new Vector3(-0.6f, -2.4f, 0), spitze + new Vector3(2.4f, -1.4f, 0), spitze), 1.4f, 0.15f);
            Licht(spitze + new Vector3(0, 0, 0.5f), Warnrot, 2.6f, 0.6f + (0.35f * Mathf.Sin(_zeit * 14f)));
            if (b.Schlag < warnung)
            {
                // sein Schatten am Grund zeigt, wo er gleich zuschlaegt
                _scharen["schatten"].Dazu(new Transform3D(Basis.FromScale(Vector3.One * (1.1f + (b.Schlag / warnung))), boden + new Vector3(0, 0.05f, 0.3f)), new Color(1, 1, 1, 0.5f + (0.5f * b.Schlag / warnung)));
            }
        }
        // Tinte macht es dunkel: das Wasser wird langsam tintenblau, dazu weiche Tintenwolken hinter Boot, Kabel und Armen (vorn bleiben Saugnaepfe,
        // Boot und sein Licht zu sehen); jede Wolke aus zwei sich ueberlagernden, ausfransenden Schwaden, die langsam treiben und quellen.
        // Geschlagen zieht die Krake ab und die Tinte verzieht sich
        var ziel = b.Tinte && b.Zustand != BossZustand.Besiegt ? 1f : 0f;
        var dt = Mathf.Clamp(_zeit - _tintenUhr, 0f, 0.1f);
        _tintenUhr = _zeit;
        var vorher = _tinte;
        _tinte = Mathf.MoveToward(_tinte, ziel, dt / (ziel > 0 ? 1.5f : 2.5f));
        if (_tinte > 0f)
        {
            _umgebung.BackgroundColor = _umgebung.FogLightColor = _wasserFarbe.Lerp(Color.FromHtml("#0b0a18"), 0.6f * _tinte);
            for (var i = 0; i < 16; i++)
            {
                var x = Mitte(r) - _halb - 2f + Mathf.PosMod((i * 0.61f * _halb) + (_zeit * 0.4f), (2f * _halb) + 4f);
                var y = r.Decke + 1.5f - Mathf.PosMod(i * 1.37f, 12f);
                var z = -1.2f - Mathf.PosMod(i * 0.53f, 2.4f);
                var gross = (3.2f + Mathf.PosMod(i * 0.77f, 1.8f)) * (0.55f + (0.45f * _tinte));
                for (var s = 0; s < 2; s++)
                {
                    var quillt = 1f + (0.08f * Mathf.Sin((_zeit * 0.7f) + i + (s * 2f)));
                    var w = (i * 2.39f) + (s * 1.3f) + (_zeit * 0.05f * (s == 0 ? 1f : -1f));
                    var ort = new Vector3(x + (s * 0.9f * gross * 0.5f), y - (s * 0.35f * gross * 0.5f), z - (s * 0.15f));
                    _scharen["tinte"].Dazu(new Transform3D(new Basis(Vector3.Back, w).Scaled(new Vector3(1.35f, 1f, 1f) * gross * quillt * (s == 0 ? 1f : 0.8f)), ort),
                        new Color(Tintenfarbe, 0.95f * _tinte), new Color((i * 0.37f) + (s * 0.5f), _zeit, 0, 0));
                }
            }
        }
        else if (vorher > 0f)
        {
            Beleuchten();
        }
    }

    private const int ArmGlieder = 18;

    /// <summary>
    /// Freier Fangarm: waechst ab <paramref name="ansatz"/> in <paramref name="richtung"/> (Bogenmass, fuer die rechte Seite; <paramref name="seite"/> -1
    /// spiegelt), biegt sich gleichmaessig und rollt die Spitze ein (Kruemmung waechst zur Spitze hin mit der dritten Potenz). Glieder werden zur
    /// Spitze hin kuerzer, damit auch die enge Rolle rund bleibt.
    /// </summary>
    private void FreierArm(Vector3 ansatz, float seite, float richtung, float laenge, float biegung, float rollt, float dick)
    {
        var punkte = new Vector3[ArmGlieder + 1];
        punkte[0] = ansatz;
        var summe = 0f;
        for (var i = 0; i < ArmGlieder; i++)
        {
            summe += 0.25f + (0.75f * (1f - ((i + 0.5f) / ArmGlieder)));
        }
        var (w, weg) = (richtung, 0f);
        for (var i = 0; i < ArmGlieder; i++)
        {
            var ds = laenge * (0.25f + (0.75f * (1f - ((i + 0.5f) / ArmGlieder)))) / summe;
            var s = (weg + (ds / 2f)) / laenge;
            w += (biegung + (rollt * s * s * s)) * ds;
            weg += ds;
            punkte[i + 1] = punkte[i] + new Vector3(Mathf.Cos(w) * seite * ds, Mathf.Sin(w) * ds, 0);
        }
        ArmKette(punkte, dick, 0.1f);
    }

    /// <summary>Punkte auf einer kubischen Bezier-Kurve (Arme mit festem Ziel: Halten am Kabel, Schlagen).</summary>
    private static Vector3[] Bogen(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
    {
        var punkte = new Vector3[ArmGlieder + 1];
        for (var i = 0; i <= ArmGlieder; i++)
        {
            var t = i / (float)ArmGlieder;
            var u = 1f - t;
            punkte[i] = (u * u * u * a) + (3f * u * u * t * b) + (3f * u * t * t * c) + (t * t * t * d);
        }
        return punkte;
    }

    /// <summary>Fangarm aus Gliedern entlang der Punkte: <paramref name="dick"/> am Ansatz, zur Spitze hin auf <paramref name="ende"/> davon; wiegt leicht.</summary>
    private void ArmKette(Vector3[] punkte, float dick, float ende)
    {
        var n = punkte.Length - 1;
        var vorher = punkte[0];
        for (var i = 1; i <= n; i++)
        {
            var t = (i - 0.5f) / n;
            var punkt = punkte[i] + (Vector3.Up * Mathf.Sin((_zeit * 2f) + (t * 5f)) * 0.12f * t);
            var stueck = punkt - vorher;
            if (stueck.LengthSquared() < 1e-6f)
            {
                continue;
            }
            var x = stueck.Normalized();
            var y = Vector3.Back.Cross(x).Normalized();
            var gross = dick * (ende + ((1f - ende) * Mathf.Pow(1f - t, 1.1f)));
            _scharen["tentakel"].Dazu(new Transform3D(new Basis(x * stueck.Length(), y * gross, Vector3.Back * gross), vorher), Colors.White);
            vorher = punkt;
        }
    }

}
