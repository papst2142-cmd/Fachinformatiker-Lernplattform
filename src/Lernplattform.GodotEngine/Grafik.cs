using System.Globalization;
using System.Text;
using Godot;

namespace Lernplattform.GodotEngine;

/// <summary>
/// Weisungen GP-06/GP-07: Variante (V1 gleich wie heute, V2 Godot wie gezeichnet, V3 Godot kann mehr) und Grafik-Optionen
/// (Voreinstellung niedrig/mittel/hoch plus Einzelschalter). Gespeichert in user://grafik.cfg (bleibt beim Renderer-Wechsel),
/// auf der Befehlszeile ueberschreibbar: <c>--variante 1|2|3</c>, <c>--stufe niedrig|mittel|hoch</c>,
/// <c>--grafik schatten=2,kanten=3,aufloesung=75,...</c> (Fotos und Messungen ohne Bedienung).
/// </summary>
public sealed class Grafik
{
    public static readonly string[] VariantenNamen = ["", "V1 gleich wie heute", "V2 Godot wie gezeichnet", "V3 Godot kann mehr"];
    public static readonly string[] StufenNamen = ["niedrig", "mittel", "hoch", "eigene"];
    public static readonly string[] SchattenNamen = ["aus", "niedrig", "hoch"];
    public static readonly string[] KantenNamen = ["aus", "FXAA", "SMAA", "MSAA 2x", "MSAA 4x"];
    public static readonly int[] AufloesungWahl = [50, 60, 75, 85, 100];
    public static readonly string[] FilterNamen = ["aus (bilinear)", "anisotrop 2x", "anisotrop 4x", "anisotrop 8x", "anisotrop 16x"];
    public static readonly int[] SichtWahl = [30, 60, 120];

    public int Variante = 1;
    public int Stufe = 1;
    public int Schatten;
    public int Kanten;
    public int Aufloesung = 100;
    public bool Fsr;
    public bool Leuchten;
    public int Filter = 1;
    public int Sicht = 60;
    public bool Nebel;
    public bool Gruen = true;

    /// <summary>Teilprobe (GP-10, nur in der Kostenmessung, nie gespeichert): 0 alles, 1 nur Boden, 2 Boden + Stadtteile,
    /// 3 Boden + Stadtteile + Haeuser (ohne Instancing).</summary>
    public int Teil;

    /// <summary>Shader-Probe (GP-15, nur in der Kostenmessung, nie gespeichert): 0 Shader wie im Spiel, 1 Einheitsfarbe
    /// (Untergrenze Fuellrate), 2 ohne Texturen (OHNE_TEX), 3 ohne Normal-Map, 4 Winter-Teile aus (JZ 1), 5 ohne sRGB-Umrechnung
    /// (wirkt nur unter Mobile; Compatibility rechnet ohnehin nicht um), 6 Einheitsfarbe mit einem Texturabruf, 7 ohne Lichtkarte.</summary>
    public int ShaderProbe;

    /// <summary>GP-16 Gegenprobe (nur Kostenmessung, nie gespeichert): alle Flaechen mit dem vollen Programm (Stand vor den Teilprogrammen).</summary>
    public bool OhneTeile;

    /// <summary>GP-18 Gegenprobe (nur Kostenmessung und Fotos): Shader ohne die rechnerisch gleichen Abruf-Einsparungen.</summary>
    public bool OhneSparen;

    /// <summary>GP-22 Gegenprobe (nur Kostenmessung und Fotos): Schalter-Uniforms (uTexAn, uTiefeAn, ...) bleiben Uniforms statt
    /// fester Werte im Programm (gleiches Bild, nur der Uebersetzer kann weniger wegfalten).</summary>
    public bool OhneFestwerte;

    /// <summary>GP-23 Gegenprobe: grosser Boden und Fernkaesten wieder im gleichen Rang wie alles andere (Stand vor GP-23).</summary>
    public bool BodenZuerst;

    /// <summary>GP-27 Gegenprobe: Schachbrett-discard bleibt im Programm (Stand APK 29, gleiches Bild).</summary>
    public bool MitDurch;

    /// <summary>GP-27 Ruckler im Takt, Gegenproben (Stand APK 31): Fernnetz bei jedem Wechsel der Kaesten im Sichtkegel neu bauen.</summary>
    public bool TaktFernSichtkegel;

    /// <summary>GP-27 Gegenprobe (Stand APK 31): Lagen der Instanz-Saetze (Baeume, Laternen, Geschenke) jedes Bild neu schreiben.</summary>
    public bool TaktInstanzenJedesBild;

    /// <summary>GP-27 Gegenprobe: Augenort (uAugeX/Y/Z) nicht jedes Bild in alle Materialien schreiben (Bild aendert sich leicht:
    /// Dunst und Glanz rechnen vom ersten Augenort aus). Prueft, ob die Uniform-Schreibvorgaenge je Bild den Takt machen.</summary>
    public bool TaktAugeFest;

    /// <summary>GP-27 Gegenprobe (Stand APK 31): Augenort und Zeit jedes Bild mit Text-Namen in alle Materialien schreiben.</summary>
    public bool TaktAltUniforms;

    /// <summary>GP-25 Entwurf "Boden mit der Schere": ausgeschnittener Boden, Strassen/Wege/Gehweg flach (Netze aus dem Ausleser).</summary>
    public bool Schere;

    /// <summary>GP-26 Messung: Haeuser ohne Auflagen (Flaechen knapp vor einer Wand) - nur fuer den Kostenfall, Bild fehlt Fenster usw.</summary>
    public bool OhneAuflagen;

    /// <summary>GP-27 Gegenprobe: keine Protokollzeile alle 30 Bilder und kein Restzeit-Text im Messlauf.</summary>
    public bool TaktOhneProtokoll;

    /// <summary>GP-22: Normal-Maps wie im Spiel: an in Mittel/Hoch/eigene (Spiel: uTiefeAn 1, sobald Texturen da sind), aus in Niedrig
    /// (Nico B-13 "Niedrig ohne Normal-Maps", gilt auch fuer Godot-Niedrig).</summary>
    public bool NormalMaps => NormalMapsAn;

    /// <summary>GP-23: eigener Schalter (nicht an die Stufe gekoppelt; "eigene" behaelt den Wert der letzten Voreinstellung).</summary>
    public bool NormalMapsAn = true;

    /// <summary>Was der laufende Renderer kann (Godot-Doku "Overview of renderers" 4.5/4.6, ehrlich, ohne Forward+).</summary>
    public static bool KannBildschirmKanten => RenderingServer.GetCurrentRenderingMethod() != "gl_compatibility";

    public static bool KannFsr => RenderingServer.GetCurrentRenderingMethod() != "gl_compatibility";

    /// <summary>Voreinstellung setzen. V1/V2 = Grafikstufen des Spiels (Niedrig 75 %, Filter aus, ohne Kleingruen; Mittel 100 %,
    /// anisotrop 2x; Hoch 100 %, anisotrop 8x), ohne V3-Merkmale und ohne Kantenglaettung (wie heute im Spiel). V3 = mit Godot-Merkmalen.</summary>
    public void Voreinstellung(int stufe)
    {
        Stufe = stufe;
        NormalMapsAn = stufe != 0;
        if (Variante < 3)
        {
            Schatten = 0;
            Leuchten = false;
            Nebel = false;
            Kanten = 0;
            Fsr = false;
            Aufloesung = stufe == 0 ? 75 : 100;
            Filter = stufe switch { 0 => 0, 1 => 1, _ => 3 };
            Sicht = 60;
            Gruen = stufe > 0;
            return;
        }
        Gruen = stufe > 0;
        Fsr = false;
        switch (stufe)
        {
            case 0:
                Schatten = 0; Kanten = KannBildschirmKanten ? 1 : 0; Aufloesung = 75; Leuchten = false; Filter = 1; Sicht = 30; Nebel = true;
                break;
            case 1:
                Schatten = 1; Kanten = 3; Aufloesung = 100; Leuchten = true; Filter = 2; Sicht = 60; Nebel = true;
                break;
            default:
                Schatten = 2; Kanten = 4; Aufloesung = 100; Leuchten = true; Filter = 4; Sicht = 120; Nebel = true;
                break;
        }
    }

    public void Laden(string[] args)
    {
        var cfg = new ConfigFile();
        if (cfg.Load("user://grafik.cfg") == Error.Ok)
        {
            Variante = (int)cfg.GetValue("g", "variante", Variante);
            Stufe = (int)cfg.GetValue("g", "stufe", Stufe);
            Schatten = (int)cfg.GetValue("g", "schatten", Schatten);
            Kanten = (int)cfg.GetValue("g", "kanten", Kanten);
            Aufloesung = (int)cfg.GetValue("g", "aufloesung", Aufloesung);
            Fsr = (bool)cfg.GetValue("g", "fsr", Fsr);
            Leuchten = (bool)cfg.GetValue("g", "leuchten", Leuchten);
            Filter = (int)cfg.GetValue("g", "filter", Filter);
            Sicht = (int)cfg.GetValue("g", "sicht", Sicht);
            Nebel = (bool)cfg.GetValue("g", "nebel", Nebel);
            Gruen = (bool)cfg.GetValue("g", "gruen", Gruen);
            NormalMapsAn = (bool)cfg.GetValue("g", "normalmaps", Stufe != 0);
        }
        else
        {
            Voreinstellung(1);
        }
        var i = Array.IndexOf(args, "--variante");
        if (i >= 0 && i + 1 < args.Length)
        {
            Variante = Math.Clamp(int.Parse(args[i + 1], CultureInfo.InvariantCulture), 1, 3);
            Voreinstellung(Stufe == 3 ? 1 : Stufe);
        }
        i = Array.IndexOf(args, "--stufe");
        if (i >= 0 && i + 1 < args.Length)
        {
            Voreinstellung(Math.Max(0, Array.IndexOf(StufenNamen, args[i + 1])));
        }
        // GP-16 Gegenprobe der Teilprogramme (Fotos vorher/nachher): alle Flaechen mit dem vollen Programm
        OhneTeile = args.Contains("--ohne-teile");
        OhneSparen = args.Contains("--ohne-sparen");
        OhneFestwerte = args.Contains("--ohne-festwerte");
        BodenZuerst = args.Contains("--boden-zuerst");
        MitDurch = args.Contains("--mit-durch");
        TaktFernSichtkegel = args.Contains("--takt-fern-sichtkegel") || args.Contains("--takt-alt");
        TaktInstanzenJedesBild = args.Contains("--takt-instanzen-jedes-bild") || args.Contains("--takt-alt");
        TaktAugeFest = args.Contains("--takt-auge-fest");
        Schere = args.Contains("--schere");
        OhneAuflagen = args.Contains("--ohne-auflagen");
        TaktAltUniforms = args.Contains("--takt-alt-uniforms") || args.Contains("--takt-alt");
        TaktOhneProtokoll = args.Contains("--takt-ohne-protokoll");
        i = Array.IndexOf(args, "--grafik");
        if (i >= 0 && i + 1 < args.Length)
        {
            foreach (var teil in args[i + 1].Split(',', StringSplitOptions.RemoveEmptyEntries))
            {
                var kv = teil.Split('=');
                var v = int.Parse(kv[1], CultureInfo.InvariantCulture);
                switch (kv[0])
                {
                    case "schatten": Schatten = v; break;
                    case "kanten": Kanten = v; break;
                    case "aufloesung": Aufloesung = v; break;
                    case "fsr": Fsr = v != 0; break;
                    case "leuchten": Leuchten = v != 0; break;
                    case "filter": Filter = v; break;
                    case "sicht": Sicht = v; break;
                    case "nebel": Nebel = v != 0; break;
                    case "gruen": Gruen = v != 0; break;
                    case "normalmaps": NormalMapsAn = v != 0; break;
                }
                Stufe = 3;
            }
        }
        Bereinigen();
    }

    /// <summary>Was der Renderer nicht kann, faellt auf "aus" (die Anzeige sagt es).</summary>
    public void Bereinigen()
    {
        if (!KannBildschirmKanten && Kanten is 1 or 2)
        {
            Kanten = 0;
        }
        if (!KannFsr)
        {
            Fsr = false;
        }
    }

    public void Speichern()
    {
        var cfg = new ConfigFile();
        cfg.SetValue("g", "variante", Variante);
        cfg.SetValue("g", "stufe", Stufe);
        cfg.SetValue("g", "schatten", Schatten);
        cfg.SetValue("g", "kanten", Kanten);
        cfg.SetValue("g", "aufloesung", Aufloesung);
        cfg.SetValue("g", "fsr", Fsr);
        cfg.SetValue("g", "leuchten", Leuchten);
        cfg.SetValue("g", "filter", Filter);
        cfg.SetValue("g", "sicht", Sicht);
        cfg.SetValue("g", "nebel", Nebel);
        cfg.SetValue("g", "gruen", Gruen);
        cfg.SetValue("g", "normalmaps", NormalMapsAn);
        cfg.Save("user://grafik.cfg");
    }

    public Grafik Kopie() => (Grafik)MemberwiseClone();

    /// <summary>Eine Zeile fuer Anzeige und Bericht mit allen Einstellungen.</summary>
    public string Zeile()
    {
        var v3 = Variante == 3;
        return string.Create(CultureInfo.InvariantCulture,
            $"{VariantenNamen[Variante]} | Voreinstellung {StufenNamen[Stufe]} | Schatten {(v3 ? SchattenNamen[Schatten] : "aus (nur V3)")} | Kanten {KantenNamen[Kanten]} | Aufloesung {Aufloesung} %{(Fsr ? " FSR 1" : " bilinear")} | Leuchten {(v3 && Leuchten ? "an" : "aus")} | Texturfilter {FilterNamen[Filter]} | Sichtweite {Sicht} | Nebel {(v3 && Nebel ? "an" : "aus")} | Kleingruen {(Gruen ? "an" : "aus")}{(OhneTeile ? " | Teilprogramme aus (Gegenprobe)" : "")}{(OhneSparen ? " | Abrufe sparen aus (Gegenprobe)" : "")}{(OhneFestwerte ? " | Festwerte aus (Gegenprobe)" : "")}{(BodenZuerst ? " | Boden zuerst (Gegenprobe)" : "")}{(MitDurch ? " | mit Schachbrett-discard (Gegenprobe)" : "")}{(TaktFernSichtkegel ? " | Fernnetz je Sichtkegel neu (Gegenprobe)" : "")}{(TaktInstanzenJedesBild ? " | Instanz-Lagen jedes Bild (Gegenprobe)" : "")}{(TaktAugeFest ? " | Augenort fest (Gegenprobe)" : "")}{(Schere ? " | Boden ausgeschnitten (Entwurf GP-25)" : "")}{(OhneAuflagen ? " | Haeuser ohne Auflagen (Messung GP-26)" : "")}{(TaktAltUniforms ? " | Uniforms je Bild alt (Gegenprobe)" : "")}{(TaktOhneProtokoll ? " | ohne Protokoll/Restzeit (Gegenprobe)" : "")} | Normal-Maps {(NormalMaps ? "an" : "aus")}{(ShaderProbe > 0 ? " | Shader-Probe " + ShaderProbe : "")}");
    }

    /// <summary>Ehrliche Liste: was Mobile und Compatibility koennen (Doku Godot 4.5/4.6 "Overview of renderers").</summary>
    public static string KoennenText()
    {
        var s = new StringBuilder();
        s.Append("Renderer kann: ");
        if (RenderingServer.GetCurrentRenderingMethod() == "gl_compatibility")
        {
            s.Append("Compatibility: Schatten ja (ohne weiche PCSS), MSAA ja, FXAA/SMAA nein, TAA nein, FSR nein (nur bilinear), Leuchten ja, Nebel (Tiefe/Hoehe) ja, SSAO/SSIL/SSR/SDFGI nein");
        }
        else
        {
            s.Append("Mobile: Schatten ja (Sonne ohne PCSS), MSAA ja, FXAA ja, SMAA ja, TAA nein, FSR 1 ja (FSR 2 nein), Leuchten ja, Nebel (Tiefe/Hoehe) ja, SSAO/SSIL/SSR/SDFGI nein");
        }
        return s.ToString();
    }
}
