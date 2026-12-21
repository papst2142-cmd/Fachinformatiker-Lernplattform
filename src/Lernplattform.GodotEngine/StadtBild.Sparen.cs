using Godot;

namespace Lernplattform.GodotEngine;

/// <summary>
/// GP-18 Punkt 1 (Nico Lenovo: Texturarbeit des Boden-Shaders kostet rund 17 ms): Texturabrufe, deren Ergebnis fuer den
/// Bildpunkt nicht zaehlt, nicht mehr ausfuehren. Jede Aenderung ist rechnerisch gleich (mix(a, b, 0) = a), das Bild bleibt
/// gleich (Beleg: Fotos vorher/nachher pixelgleich). Gegenprobe: <see cref="Grafik.OhneSparen"/> nimmt die Shader wie erzeugt.
/// <list type="number">
/// <item>Normal-Map: der zweite Abruf (Rand-Textur st2) nur, wenn wirklich gemischt wird (misch &gt; 0); sonst war st2 = st.</item>
/// <item>Rand-Mischung: der Abruf der Aussen-Textur nur, wenn misch &gt; 0 (misch haengt nur an der inneren Textur).</item>
/// <item>Winter-Strasse: der Schnee-Abruf nur, wenn Schnee deckt (cov &gt; 0; auf der Strasse meist 0).</item>
/// </list>
/// </summary>
public partial class StadtBild
{
    private readonly Shader[] _stadtOrig = new Shader[4], _instanzOrig = new Shader[4];
    private int _sparenGefunden = -1;

    private static readonly (string Alt, string Neu)[] Sparen =
    [
        ("vec2 t2 = (mix(texture(uTexTiefe, st).rg, texture(uTexTiefe, st2).rg, misch) * 2.0 - 1.0) * tg;",
         "vec2 tz = texture(uTexTiefe, st).rg; if (misch > 0.0) { tz = mix(tz, texture(uTexTiefe, st2).rg, misch); } vec2 t2 = (tz * 2.0 - 1.0) * tg;"),
        ("""
            vec3 tex2 = texture(uTexFarbe, st2).rgb;
            float stein = dot(tex, vec3(0.333));
            misch = clamp((anteil - 0.5) * 2.4 + 0.5 - (stein - 0.45) * 1.6, 0.0, 1.0);
            tex = mix(tex, tex2, misch);
""",
         """
            float stein = dot(tex, vec3(0.333));
            misch = clamp((anteil - 0.5) * 2.4 + 0.5 - (stein - 0.45) * 1.6, 0.0, 1.0);
            if (misch > 0.0) { vec3 tex2 = texture(uTexFarbe, st2).rgb; tex = mix(tex, tex2, misch); }
"""),
        ("""
            vec3 sf = texture(uTexFarbe, vec3(uv / (uKachel[cSchneeBoden] * uMeter), float(cSchneeBoden))).rgb;
            float fleck = texture(uTexFarbe, vec3(uv / (uKachel[cSchneeBoden] * uMeter * 3.7), float(cSchneeBoden))).r;
            float cov = basis == cGehweg ? 0.8 + 0.15 * smoothstep(0.4, 0.7, fleck) : 0.3 * smoothstep(0.55, 0.8, fleck);
            tex = mix(tex, basis == cStrasse ? sf * vec3(0.78, 0.76, 0.74) : sf, cov);
""",
         """
            float fleck = texture(uTexFarbe, vec3(uv / (uKachel[cSchneeBoden] * uMeter * 3.7), float(cSchneeBoden))).r;
            float cov = basis == cGehweg ? 0.8 + 0.15 * smoothstep(0.4, 0.7, fleck) : 0.3 * smoothstep(0.55, 0.8, fleck);
            if (cov > 0.0) { vec3 sf = texture(uTexFarbe, vec3(uv / (uKachel[cSchneeBoden] * uMeter), float(cSchneeBoden))).rgb; tex = mix(tex, basis == cStrasse ? sf * vec3(0.78, 0.76, 0.74) : sf, cov); }
"""),
    ];

    /// <summary>Spar-Fassung eines Shaders; zaehlt, wie viele der Ersetzungen im Stadt-Shader (voll) greifen.</summary>
    private Shader SparShader(Shader s, bool zaehlen)
    {
        var code = s.Code.Replace("\r", "", StringComparison.Ordinal);
        var n = 0;
        foreach (var (alt, neu) in Sparen)
        {
            var a = alt.Replace("\r", "", StringComparison.Ordinal);
            if (code.Contains(a, StringComparison.Ordinal))
            {
                code = code.Replace(a, neu.Replace("\r", "", StringComparison.Ordinal), StringComparison.Ordinal);
                n++;
            }
        }
        if (zaehlen)
        {
            _sparenGefunden = n;
        }
        return n == 0 ? s : ShaderVomVorrat(code);
    }

    /// <summary>
    /// P12-1012 (Teilbau unter 400 ms): das Werkzeug baut die Stadt nach jeder Aenderung neu auf. Jeder Aufruf in
    /// <see cref="SparenLaden"/> (feste Reihenfolge, Nummer <see cref="_shaderNr"/>) bekommt seinen Shader vom letzten Aufbau wieder,
    /// wenn der Code genau gleich ist; vorher war es jedes Mal ein neuer Shader, den Godot vor dem ersten Bild neu uebersetzte.
    /// Gleicher Code, gleiches Bild; verschiedene Aufrufe bleiben verschiedene Shader wie bisher. Das Spiel baut einmal auf.
    /// </summary>
    private readonly Dictionary<int, (string Code, Shader Shader)> _shaderVorrat = [];
    private int _shaderNr;

    private Shader ShaderVomVorrat(string code)
    {
        var nr = _shaderNr++;
        if (_shaderVorrat.TryGetValue(nr, out var alt) && string.Equals(alt.Code, code, StringComparison.Ordinal))
        {
            return alt.Shader;
        }
        var neu = new Shader { Code = code };
        _shaderVorrat[nr] = (code, neu);
        return neu;
    }

    /// <summary>Nach TeileLaden: Originale merken, Teile durch die Spar-Fassung ersetzen, dazu die Fest-Fassungen (GP-22).</summary>
    private protected void SparenLaden(bool texAn, bool schattenAn)
    {
        // S 0.83.0 (P12-1049, Teilbau unter 400 ms): gleiche Eingaben wie beim letzten Aufbau (dieselben Shader-Objekte aus TeileLaden,
        // gleiche Schalter) = dieselben Fassungen; dann ohne die Text-Ersetzungen (vorher 16-110 ms je Neubau im Bild-Faden). Gleiche
        // Shader-Objekte, gleiches Bild. Das Spiel laedt einmal.
        var schluessel = (string.Join(",", _stadtTeile.Concat(_instanzTeile).Select(x => x.GetInstanceId())), texAn, schattenAn);
        if (_sparenLetzt is { } l && l.Schluessel == schluessel)
        {
            l.Ergebnis.Zurueck(this);
            GD.Print("GPBERICHT " + SparZeile());
            GD.Print("GPBERICHT " + FestZeile());
            return;
        }
        SparenRechnen(texAn, schattenAn);
        _sparenLetzt = (schluessel, SparStand.Von(this));
    }

    private ((string, bool, bool) Schluessel, SparStand Ergebnis)? _sparenLetzt;

    /// <summary>P12-1049: alle Felder, die <see cref="SparenRechnen"/> setzt (Kopien der Felder, dieselben Shader-Objekte).</summary>
    private sealed record SparStand(Shader[] StadtOrig, Shader[] InstanzOrig, Shader[] StadtTeile, Shader[] InstanzTeile, Shader[][] StadtFest, Shader[][] InstanzFest,
        Shader[][] BewegtFest, Shader[][] StadtFestDurch, Shader[][] InstanzFestDurch, int SparenGefunden, int FestGefunden, string FestWerte, bool DurchWeg, int ShaderNr)
    {
        private static Shader[][] Kopie(Shader[][] x) => [.. x.Select(y => (Shader[])y.Clone())];

        public static SparStand Von(StadtBild b) => new((Shader[])b._stadtOrig.Clone(), (Shader[])b._instanzOrig.Clone(), (Shader[])b._stadtTeile.Clone(),
            (Shader[])b._instanzTeile.Clone(), Kopie(b._stadtFest), Kopie(b._instanzFest), Kopie(b._bewegtFest), Kopie(b._stadtFestDurch), Kopie(b._instanzFestDurch),
            b._sparenGefunden, b._festGefunden, b._festWerte, b._durchWeg, b._shaderNr);

        public void Zurueck(StadtBild b)
        {
            static void In(Shader[] von, Shader[] nach) => Array.Copy(von, nach, von.Length);
            In(StadtOrig, b._stadtOrig);
            In(InstanzOrig, b._instanzOrig);
            In(StadtTeile, b._stadtTeile);
            In(InstanzTeile, b._instanzTeile);
            for (var i = 0; i < 2; i++)
            {
                In(StadtFest[i], b._stadtFest[i]);
                In(InstanzFest[i], b._instanzFest[i]);
                In(BewegtFest[i], b._bewegtFest[i]);
                In(StadtFestDurch[i], b._stadtFestDurch[i]);
                In(InstanzFestDurch[i], b._instanzFestDurch[i]);
            }
            (b._sparenGefunden, b._festGefunden, b._festWerte, b._durchWeg, b._shaderNr) = (SparenGefunden, FestGefunden, FestWerte, DurchWeg, ShaderNr);
        }
    }

    private void SparenRechnen(bool texAn, bool schattenAn)
    {
        _shaderNr = 0;
        for (var t = 0; t < 4; t++)
        {
            _stadtOrig[t] = _stadtTeile[t];
            _instanzOrig[t] = _instanzTeile[t];
            _stadtTeile[t] = SparShader(_stadtTeile[t], t == 0);
            _instanzTeile[t] = SparShader(_instanzTeile[t], false);
            _stadtFest[1][t] = FestShader(_stadtTeile[t], texAn, schattenAn, true, t == 0);
            _stadtFest[0][t] = FestShader(_stadtTeile[t], texAn, schattenAn, false, false);
            _instanzFest[1][t] = FestShader(_instanzTeile[t], texAn, schattenAn, true, false);
            _instanzFest[0][t] = FestShader(_instanzTeile[t], texAn, schattenAn, false, false);
            // A 1.66.0 (Weisung GU-25 F2): ohne gebackenes Licht (schattenAn aus) ist die Fest-Fassung fuer Bewegtes Zeichen fuer Zeichen
            // die der Instanz-Saetze; dann dasselbe Shader-Objekt. Godot (Compatibility) uebersetzt je Shader-Objekt: zwei Objekte mit
            // gleichem Text kosteten jede Fassung zweimal (lokal belegt: dasselbe Programm beim ersten Gehen noch einmal uebersetzt)
            _bewegtFest[1][t] = Gleich(FestShader(_instanzTeile[t], texAn, false, true, false), _instanzFest[1][t]);
            _bewegtFest[0][t] = Gleich(FestShader(_instanzTeile[t], texAn, false, false, false), _instanzFest[0][t]);
            _stadtFestDurch[1][t] = FestShader(_stadtTeile[t], texAn, schattenAn, true, false, true);
            _stadtFestDurch[0][t] = FestShader(_stadtTeile[t], texAn, schattenAn, false, false, true);
            _instanzFestDurch[1][t] = FestShader(_instanzTeile[t], texAn, schattenAn, true, false, true);
            _instanzFestDurch[0][t] = FestShader(_instanzTeile[t], texAn, schattenAn, false, false, true);
        }
        GD.Print("GPBERICHT " + SparZeile());
        GD.Print("GPBERICHT " + FestZeile());
    }

    /// <summary><paramref name="vorhanden"/>, wenn sein Text gleich dem von <paramref name="neu"/> ist, sonst <paramref name="neu"/>.</summary>
    private static Shader Gleich(Shader neu, Shader vorhanden) => string.Equals(neu.Code, vorhanden.Code, StringComparison.Ordinal) ? vorhanden : neu;

    // ---------- GP-22: Schalter-Uniforms als feste Werte ----------
    // Nicos Lenovo (Bericht 08:33): "nur Boden ohne Normal-Map" (tg = 0.0 fest) war 5,4 ms schneller, obwohl die Normal-Map in
    // der Probe nie an war (uTiefeAn nie gesetzt = 0): der Mali-Uebersetzer faltet Code hinter einem Uniform-Schalter nicht weg.
    // Darum werden die Schalter, die waehrend des Spiels fest bleiben, als Konstanten ins Programm geschrieben (gleicher Wert wie
    // das Uniform = gleiches Bild). uTiefeAn folgt der Stufe wie im Spiel: Mittel/Hoch an, Niedrig aus (B-13).
    private readonly Shader[][] _stadtFest = [new Shader[4], new Shader[4]], _instanzFest = [new Shader[4], new Shader[4]];

    /// <summary>GP-27 Gegenprobe "mit Schachbrett-discard" (Stand APK 29): Festwerte wie heute, aber der Block mit discard bleibt
    /// im Programm (wird bei uDurch = 0 nie ausgefuehrt, gleiches Bild). Zeigt am Mali, was allein das discard im Programm kostet.</summary>
    private readonly Shader[][] _stadtFestDurch = [new Shader[4], new Shader[4]], _instanzFestDurch = [new Shader[4], new Shader[4]];
    /// <summary>
    /// P3 Welle 3a (Fund F2, Weisung P12-792): Fest-Fassungen fuer Bewegtes (Zug, Autos, Bus, Wartende) ohne gebackenes Licht. Die App
    /// zeichnet sie mit dem Auto-Programm, das die Lichtkarte nie bekommt (<c>StadtFlaeche.Licht.cs</c>: nur die Stadt-Programme);
    /// mit dem Instanz-Shader der Stadt lag der grobe Bodenschatten sonst auf tiefen, nach oben zeigenden Flaechen der Wagen (Streifen).
    /// </summary>
    private readonly Shader[][] _bewegtFest = [new Shader[4], new Shader[4]];
    private int _festGefunden = -1;
    private string _festWerte = "";
    private bool _durchWeg;

    private Shader FestShader(Shader s, bool texAn, bool schattenAn, bool tiefeAn, bool zaehlen, bool durchLassen = false)
    {
        (string Name, float Wert)[] werte =
        [
            ("uTexAn", texAn ? 1f : 0f), ("uTiefeAn", tiefeAn ? 1f : 0f), ("uSchattenAn", schattenAn ? 1f : 0f),
            ("uWasserAn", 1f), ("uKarteAn", 0f), ("uDurch", 0f),
        ];
        var code = s.Code.Replace("\r", "", StringComparison.Ordinal);
        var n = 0;
        foreach (var (name, wert) in werte)
        {
            var alt = "uniform float " + name + ";";
            if (code.Contains(alt, StringComparison.Ordinal))
            {
                code = code.Replace(alt, "const float " + name + " = " + (wert > 0.5f ? "1.0" : "0.0") + ";", StringComparison.Ordinal);
                n++;
            }
        }
        // GP-23: mit uDurch = 0 faellt der Schachbrett-Block samt discard ganz aus dem Text (ein Programm mit discard kann
        // die Tiefenpruefung vor dem Shader verlieren; so haengt es nicht am Wegfalten des Treibers)
        const string Durch = "    if (uDurch > 0.5 && mod(floor(FRAGCOORD.x) + floor(FRAGCOORD.y), 2.0) < 0.5) {\n        discard;\n    }\n";
        if (!durchLassen && code.Contains("const float uDurch = 0.0;", StringComparison.Ordinal) && code.Contains(Durch, StringComparison.Ordinal))
        {
            code = code.Replace(Durch, "", StringComparison.Ordinal);
            if (zaehlen)
            {
                _durchWeg = true;
            }
        }
        if (zaehlen)
        {
            _festGefunden = n;
            _festWerte = string.Join(", ", werte.Where(w => w.Name != "uTiefeAn").Select(w => w.Name + "=" + (w.Wert > 0.5f ? "1" : "0")));
        }
        return n == 0 ? s : ShaderVomVorrat(code);
    }

    private protected string FestZeile() => $"Festwerte (GP-22, gleiches Bild): {_festGefunden} von 6 Schaltern im Stadt-Shader fest ({_festWerte}; uTiefeAn je Stufe: Mittel/Hoch 1, Niedrig 0){(_durchWeg ? "; Schachbrett-discard entfernt" : "; Schachbrett-discard NICHT entfernt")}"
        + (_festGefunden == 6 ? "" : " (FEHLT: nicht alle gefunden)");

    /// <summary>Shader fuer ein Material nach den Gegenproben-Schaltern und der Stufe.</summary>
    private protected Shader ShaderFuer(bool instanz, int teil, bool bewegt = false)
    {
        if (_g.OhneSparen)
        {
            return (instanz ? _instanzOrig : _stadtOrig)[teil];
        }
        if (_g.OhneFestwerte)
        {
            return (instanz ? _instanzTeile : _stadtTeile)[teil];
        }
        if (_g.MitDurch)
        {
            return (instanz ? _instanzFestDurch : _stadtFestDurch)[_g.NormalMaps ? 1 : 0][teil];
        }
        return (bewegt ? _bewegtFest : instanz ? _instanzFest : _stadtFest)[_g.NormalMaps ? 1 : 0][teil];
    }

    private bool IstBodenShader(Shader s) => s == _stadtTeile[0] || s == _stadtTeile[1] || s == _stadtOrig[0] || s == _stadtOrig[1]
        || s == _stadtFest[0][0] || s == _stadtFest[0][1] || s == _stadtFest[1][0] || s == _stadtFest[1][1]
        || s == _stadtFestDurch[0][0] || s == _stadtFestDurch[0][1] || s == _stadtFestDurch[1][0] || s == _stadtFestDurch[1][1];

    private protected string SparZeile() => $"Abrufe sparen (GP-18, rechnerisch gleich): {_sparenGefunden} von {Sparen.Length} Stellen im Stadt-Shader ersetzt"
        + (_sparenGefunden == Sparen.Length ? "" : " (FEHLT: nicht alle gefunden)");
}
