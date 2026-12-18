// A 1.62.0 (Weisung P12-861 Schritt E2): die Spielfigur als 3D-Modell statt der Kapsel (GP-37). Koerper, Kleidung, Frisur und
// Bart aus dem Aussehen (FigurWahl), Hautton, Haarfarbe und Farbe des Alltags-Oberteils eingefaerbt (B2P-30 Abschnitt 2, B2P-32
// Frage 2 = a). Bewegungen: Stehen = Idle_Loop, Gehen und Joggen stufenlos gemischt nach dem echten Tempo (B2P-31 F2 = a) mit
// Phase nach dem Standfuss und Fuss-Halt (Zwei-Knochen-Halt nur solange der Fuss steht), Ducken, Kriechen, Sitzen, Liegen.
// Fusshoehe je Bewegung und Bild aus fusshoehe.json (P12-851 a).
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel.Figuren;

/// <summary>Was die Figur gerade tut (der Kern bestimmt es, die Figur zeigt es).</summary>
public enum FigurTun
{
    Stehen,
    Gehen,
    Ducken,
    Kriechen,
    Sitzen,
    Liegen,
}

/// <summary>Gemessene Gang-Daten je Koerper (Fussweg je Umlauf, Lage der Ballen je Mischung und Phase), einmal je Koerper.</summary>
public sealed class FigurGangDaten
{
    public const int Phasen = 120;

    /// <summary>Stuetzstellen je Abschnitt der Mischung (Gehen-Joggen, Joggen-Rennen).</summary>
    public const int JeAbschnitt = 10;

    /// <summary>Bewegungen der Mischung 0, 1, 2 (A 1.63.0, P12-902 Punkt 2b: Rennen dazu, B2P-39 Frage 3 a).</summary>
    public static readonly string[] Namen = ["Walk_Loop", "Jog_Fwd_Loop", "Sprint_Loop"];

    /// <summary>Hoechste Mischung (= Rennen).</summary>
    public static readonly float MischungMax = Namen.Length - 1;

    public static readonly int Mischungen = (JeAbschnitt * (Namen.Length - 1)) + 1;
    public const float Kontakt = 0.015f;

    /// <summary>Die Bewegungen zu <see cref="Namen"/>.</summary>
    public required Animation[] Folge { get; init; }

    public Animation Gehen => Folge[0];
    public Animation Joggen => Folge[1];

    /// <summary>Phase "linker Ballen ganz vorn" je Bewegung (gleiche Phase in allen Bewegungen).</summary>
    public float[] Vorn0 = [];
    public float VornGehen => Vorn0[0];
    public float VornJoggen => Vorn0[1];

    /// <summary>Eigenes Tempo je Bewegung (Wurzelweg je Umlauf durch Laenge, Modell-Meter je Sekunde).</summary>
    public float[] Eigen = [];

    /// <summary>Laufrichtung im Raum des Modells (waagerecht, Laenge 1).</summary>
    public Vector3 Vorn;

    /// <summary>Ballen links/rechts im Raum des Modells je Mischung und Phase (Phasen + 1 Werte).</summary>
    public readonly Vector3[,] Links = new Vector3[Mischungen, Phasen + 1], Rechts = new Vector3[Mischungen, Phasen + 1];

    /// <summary>
    /// Haltung zur Mischung <paramref name="m"/> (0..<see cref="MischungMax"/>) und Phase: die zwei benachbarten Bewegungen
    /// gemischt (<paramref name="a"/> und <paramref name="b"/> sind Zwischenspeicher, Ergebnis in <paramref name="ziel"/>).
    /// </summary>
    public void Abtasten(FigurGelenke gl, float m, float phase, Haltung a, Haltung b, Haltung ziel)
    {
        var (i, f) = Abschnitt(m);
        gl.Abtasten(Folge[i], Zeit(Folge[i], Vorn0[i], phase), a);
        gl.Abtasten(Folge[i + 1], Zeit(Folge[i + 1], Vorn0[i + 1], phase), b);
        FigurGelenke.Mischen(a, b, f, ziel);
    }

    /// <summary>Abschnitt (erste Bewegung) und Anteil der zweiten zur Mischung <paramref name="m"/>.</summary>
    public static (int I, float F) Abschnitt(float m)
    {
        var x = Math.Clamp(m, 0f, MischungMax);
        var i = Math.Min(Namen.Length - 2, (int)x);
        return (i, x - i);
    }

    /// <summary>Tiefster Ballen je Mischung und Fuss (fuer "steht").</summary>
    public readonly float[] TiefL = new float[Mischungen], TiefR = new float[Mischungen];

    /// <summary>Fussweg je Umlauf (Modell-Meter) je Mischung.</summary>
    public readonly float[] Weg = new float[Mischungen];

    /// <summary>Tiefster Ballen im Gehen (Ruhehoehe der Mischung).</summary>
    public float BallRuhe;

    public double Zeit(Animation a, float vorn, float phase) => ((((phase + vorn) % 1f) + 1f) % 1f) * a.Length;

    private static float Lin(float[] w, float m)
    {
        var f = Math.Clamp(m, 0f, MischungMax) * JeAbschnitt;
        var i = Math.Min(Mischungen - 2, (int)f);
        return w[i] + ((w[i + 1] - w[i]) * (f - i));
    }

    public float WegBei(float m) => Lin(Weg, m);

    /// <summary>Ballen (links oder rechts) bei Phase und Mischung, linear in beiden.</summary>
    public Vector3 Ballen(bool links, float phase, float m)
    {
        var t = links ? Links : Rechts;
        var f = Math.Clamp(m, 0f, MischungMax) * JeAbschnitt;
        var i = Math.Min(Mischungen - 2, (int)f);
        var p = ((((phase % 1f) + 1f) % 1f) * Phasen);
        var j = Math.Min(Phasen - 1, (int)p);
        var fp = p - j;
        Vector3 Bei(int k) => t[k, j].Lerp(t[k, j + 1], fp);
        return Bei(i).Lerp(Bei(i + 1), f - i);
    }

    public bool Steht(bool links, float phase, float m) => Ballen(links, phase, m).Y <= Lin(links ? TiefL : TiefR, m) + Kontakt;

    /// <summary>Teil 22: Hoehe des Ballens ueber seiner tiefsten Stelle in der Bewegung (Modell-Einheiten).</summary>
    public float Hoehe(bool links, float phase, float m) => Ballen(links, phase, m).Y - Lin(links ? TiefL : TiefR, m);

    private static readonly Dictionary<string, FigurGangDaten> Fertig = new(StringComparer.Ordinal);

    public static FigurGangDaten Fuer(string koerper, FigurGelenke gl, Transform3D skelZuModell)
    {
        if (Fertig.TryGetValue(koerper, out var d)) { return d; }
        d = new FigurGangDaten { Folge = Namen.Select(FigurBewegungen.Hole).ToArray() };
        var bl = gl.Knochen("ball_l");
        var br = gl.Knochen("ball_r");
        var h = gl.Neu();
        var g = new Transform3D[gl.Anzahl];
        // Laufrichtung aus der Wurzelspur des Gehens (Skelettraum), ins Modell gedreht
        var a = d.Gehen;
        var wurzel = Enumerable.Range(0, a.GetTrackCount()).FirstOrDefault(i => a.TrackGetType(i) == Animation.TrackType.Position3D
            && FigurHaltung.Knochen(a.TrackGetPath(i).ToString()) == FigurTabelle.Wurzel, -1);
        var dw = wurzel >= 0 ? a.PositionTrackInterpolate(wurzel, a.Length) - a.PositionTrackInterpolate(wurzel, 0) : new Vector3(0, 0, 1);
        var vorn = skelZuModell.Basis * dw;
        vorn.Y = 0;
        d.Vorn = vorn.LengthSquared() > 1e-8f ? vorn.Normalized() : new Vector3(0, 0, 1);
        // Phase "linker Ballen ganz vorn" je Bewegung
        float VornPhase(Animation an)
        {
            var best = 0f;
            var wert = float.MinValue;
            for (var i = 0; i < Phasen; i++)
            {
                gl.Abtasten(an, an.Length * i / Phasen, h);
                gl.Global(h, g);
                var x = (skelZuModell * g[bl].Origin).Dot(d.Vorn) - (skelZuModell * g[br].Origin).Dot(d.Vorn);
                if (x > wert) { wert = x; best = (float)i / Phasen; }
            }
            return best;
        }
        d.Vorn0 = d.Folge.Select(VornPhase).ToArray();
        // eigenes Tempo je Bewegung aus der Wurzelspur (Weg je Umlauf / Laenge), ins Modell gedreht
        d.Eigen = d.Folge.Select(an =>
        {
            var w = Enumerable.Range(0, an.GetTrackCount()).FirstOrDefault(i => an.TrackGetType(i) == Animation.TrackType.Position3D
                && FigurHaltung.Knochen(an.TrackGetPath(i).ToString()) == FigurTabelle.Wurzel, -1);
            if (w < 0) { return 0f; }
            var dd = skelZuModell.Basis * (an.PositionTrackInterpolate(w, an.Length) - an.PositionTrackInterpolate(w, 0));
            dd.Y = 0;
            return dd.Length() / (float)an.Length;
        }).ToArray();
        var hg = gl.Neu();
        var hj = gl.Neu();
        for (var k = 0; k < Mischungen; k++)
        {
            var m = k / (float)JeAbschnitt;
            for (var i = 0; i <= Phasen; i++)
            {
                var phase = (float)i / Phasen;
                d.Abtasten(gl, m, phase, hg, hj, h);
                gl.Global(h, g);
                d.Links[k, i] = skelZuModell * g[bl].Origin;
                d.Rechts[k, i] = skelZuModell * g[br].Origin;
            }
            d.TiefL[k] = Enumerable.Range(0, Phasen + 1).Min(i => d.Links[k, i].Y);
            d.TiefR[k] = Enumerable.Range(0, Phasen + 1).Min(i => d.Rechts[k, i].Y);
            // Fussweg je Umlauf: Weg des stehenden Ballens rueckwaerts je Anteil Standzeit (wie B2P-31, T31MixMessen)
            float weg = 0f, anteil = 0f;
            foreach (var links in new[] { true, false })
            {
                var t = links ? d.Links : d.Rechts;
                var tief = links ? d.TiefL[k] : d.TiefR[k];
                var a0 = -1;
                for (var i = 0; i <= Phasen + 1; i++)
                {
                    var steht = i <= Phasen && t[k, i].Y <= tief + Kontakt;
                    if (steht && a0 < 0) { a0 = i; }
                    if (!steht && a0 >= 0)
                    {
                        var e = i - 1;
                        if (e > a0) { weg += -(t[k, e] - t[k, a0]).Dot(d.Vorn); anteil += (float)(e - a0) / Phasen; }
                        a0 = -1;
                    }
                }
            }
            d.Weg[k] = anteil > 0f ? weg / anteil : 1f;
        }
        // A 1.63.0 (P12-902 Punkt 2, P12-906 F3): zwischen Joggen und Rennen mischt die Phase zwei Laeufe mit Flugphase; der gemischte
        // Ballen beruehrt den Boden kaum noch (kurze, flache Standzeit), die Messung oben faellt dort auf 4,7 (Mann) bzw. 3,5 (Frau)
        // statt 5,8..6,2 Modell-Meter je Umlauf, und die Beine liefen bei 6 m/s 1,5-mal so schnell wie ihre eigene Bewegung (Pruefung
        // "gang" rot). Darum hier der Fussweg je Umlauf gleitend zwischen den reinen Bewegungen (Joggen und Rennen gemessen wie oben);
        // der Fuss-Halt im Stand bleibt (Takt in Spielfigur.GangSchritt).
        for (var k = JeAbschnitt + 1; k < Mischungen - 1; k++)
        {
            var f = (k - JeAbschnitt) / (float)(Mischungen - 1 - JeAbschnitt);
            d.Weg[k] = d.Weg[JeAbschnitt] + ((d.Weg[Mischungen - 1] - d.Weg[JeAbschnitt]) * f);
        }
        d.BallRuhe = Math.Min(d.TiefL[0], d.TiefR[0]);
        GD.Print($"FIGURGANG {koerper} vorn {d.Vorn} weg gehen {d.Weg[0]:0.000} joggen {d.Weg[JeAbschnitt]:0.000} rennen {d.Weg[Mischungen - 1]:0.000} m je Umlauf, eigenes Tempo {string.Join(" / ", d.Eigen.Select(e => e.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture)))} m/s (Datei)");
        Fertig[koerper] = d;
        return d;
    }
}

public sealed class Spielfigur
{
    private readonly FigurModell _m;
    private readonly FigurGelenke _gl;
    private readonly FigurGangDaten _gang;
    private readonly Transform3D _skelZuModell;
    private readonly Haltung _h, _hA, _hB, _von;
    private readonly Transform3D[] _g;
    private readonly int _beckenK;
    private readonly int _ballL, _ballR, _obenL, _knieL, _fussL, _obenR, _knieR, _fussR, _kopfK, _armL, _armR, _handL, _handR, _ellL, _ellR;

    /// <summary>Teil 15: tiefster Punkt von Haut und Kleidung beim Liegen (Modell-Einheiten gegen die Bauchseite, ab der Sohlen-Mitte).</summary>
    private float? _liegeTief;
    private readonly float[][] _fussFolge;
    private readonly float _vornWinkel;
    private readonly Dictionary<string, float> _bewegungTempo = new(StringComparer.Ordinal);

    // Zustand
    private string _art = "";
    private double _zeit;

    /// <summary>Beginn der Bewegung in Sekunden (Leute: je Person anders, damit nicht alle im Gleichtakt atmen).</summary>
    public float ZeitVersatz { get; set; }
    private float _phase;
    private float _mischung;
    private float _wechsel = 1f;
    private bool _vonGang;
    // A 1.65.0 Teil 10 (Fund Schuhe beim Hocken/Sitzen): Hoehe und Lage der alten Haltung beim Wechsel, weich in die neue gemischt
    private float _hebungVon;
    private float _hebungZuletzt;
    private Transform3D? _lageVon;
    private float _bodenVon;
    private bool _vonLiegen;

    /// <summary>A 1.68.0 Teil 17: Aufstehen aus dem Liegen (0 = aus, 1 = laeuft), Zeit, Sitzstelle an der Bettkante (null = Boden).</summary>
    private int _auf;
    private float _aufZeit, _aufBlickGrad, _aufBoden;
    private Vector3 _aufHuefte;
    private Vector2? _aufWurzel;
    // A 1.68.0 Teil 18: Huefte der Sitzhaltung an der Bettkante (Welt, waagrecht), tiefster Punkt von Haut und Kleidung im Sitzen am
    // Boden (Datei-Einheiten, je Figur einmal), Gang nach GroundSit_Exit zur Steh-Stelle (Lage, Tempo)
    private Vector2 _aufKante;
    private float? _grundTief, _aufKnie;

    /// <summary>Teil 22: Hebung der Figur (Datei-Einheiten), damit die Schuhsohle im Stehen auf dem Boden steht und nicht darunter.</summary>
    private float? _sohleZugabe;

    /// <summary>Teil 22: unterste Punkte von Schuh und Fuss je Knochen (Ballen, Fuss) im Raum des Knochens.</summary>
    private SohlePunkt[][]? _sohle;
    private Vector3? _aufGang, _aufSteh;
    private float _aufGangMs, _aufStehZeit;
    private bool _aufGangLos;
    private Vector3? _aufRest;
    private float _aufRestZeit, _aufRestBlick;
    private (Vector2 Mitte, Vector2 Versatz, float Blick)? _aufMitte;
    // Teil 19 (Fund Pruefung aufstehen "Rueckweg", Szene bett: am Ende drehte die Figur um die Ballen in den Blick des Spiels, das Becken
    // schwang 8 cm zurueck): Wurzel minus Becken im Blick 0 (Welt-Einheiten), Gangziel so, dass die Enddrehung um das Becken genau an der
    // Steh-Stelle endet, Enddrehung (Becken-Ziel, Winkel zu Beginn)
    private Vector2? _aufOff;
    private Vector2 _aufW;
    private (Vector2 Ziel, float Von)? _aufEnde;
    // Teil 19: Drehen vor dem Gang (Becken-Ziel, Winkel zu Beginn, Ziel-Blick)
    private (Vector2 Ziel, float Von, float A)? _aufDreh;

    /// <summary>Teil 19: Vektor um d drehen wie (sin r, cos r) zu (sin(r+d), cos(r+d)).</summary>
    private static Vector2 Dreh(Vector2 v, float d) => new((v.X * MathF.Cos(d)) + (v.Y * MathF.Sin(d)), (v.Y * MathF.Cos(d)) - (v.X * MathF.Sin(d)));

    /// <summary>Nur die Gegenprobe der Pruefung Aufstehen (Rueckweg, Szene bett): am Ende um die Ballen in den Blick des Spiels drehen wie
    /// vor dieser Aenderung (AsyncLocal).</summary>
    public static readonly System.Threading.AsyncLocal<bool> AufEndeUmBallenFuerPruefung = new();

    private (Vector3 Ort, float Blick, float AlteGroesse)? _aufSitz, _liegeHl;
    private (float X1, float Z1, float X2, float Z2)? _liegeBett;

    /// <summary>Dauer (s) des Aufsetzens, Halten im Sitzen, Huefte so weit (m) innen von der Bettkante.</summary>
    public const float AufSitzS = 1.0f, AufDrehS = 0.8f, AufHaltS = 0.3f, AufKanteM = 0.12f;

    /// <summary>A 1.68.0 Teil 18: Dauer (s) des Rueckens im Sitzen zur Bettkante und des Wechsels ins Sitzen an der Kante; Gang zur
    /// Steh-Stelle nach dem Aufstehen am Boden: hoechstens so schnell (m/s), Beschleunigung und Bremsen (m/s^2).</summary>
    public const float AufRueckS = 0.7f, AufKanteS = 0.6f, AufGangMs = 0.9f, AufGangA = 1.5f;

    /// <summary>Teil 18: Abstand (m) der Sitzstelle von den Bettecken; Dauer (s) des Aufstehens von der Bettkante, bevor sie zur Steh-Stelle geht.</summary>
    public const float AufEckeM = 0.3f, AufStehS = 0.8f;

    /// <summary>A 1.68.0 Teil 19: Abstand (m) der Aufsteh-Stelle (Wurzel, 9 cm vor dem Becken) von der Bettkante, mindestens (bei 25 cm streifte
    /// das Hosenbein des Mann-Anzugs beim Drehen die Bettseite; f951b71 hatte 35 cm, weil bei 30 cm das schwingende Knie der Frau beim
    /// ersten Schritt die Bettseite streifte, seit AufDirektM geht sie dort nicht mehr)..</summary>
    public const float AufKanteAbstandM = 0.3f;

    /// <summary>Teil 19: liegt die Steh-Stelle hoechstens so weit (m) von der Aufsteh-Stelle und mindestens AufDirektKanteM vor der Kante,
    /// steht die Figur gleich an der Steh-Stelle auf (kein Gang).</summary>
    public const float AufDirektM = 0.25f, AufDirektKanteM = 0.25f;

    /// <summary>Nur die Gegenprobe der Pruefung Aufstehen (Hin und zurueck): Aufsteh-Stelle wie f951b71 (35 cm vor der Kante, nie direkt,
    /// am Ende ohne Drehung um das Becken).</summary>
    public static readonly System.Threading.AsyncLocal<bool> AufstehenV4FuerPruefung = new();

    /// <summary>Teil 19: anhalten, sobald die Fuesse nebeneinander sind und die Steh-Stelle hoechstens so weit (m) entfernt ist (sonst an der
    /// Steh-Stelle); den Rest gleicht die Figur in AufRestS Sekunden waehrend des Wechsels ins Stehen aus. Nie darueber hinaus (Fund
    /// aufstehen4: am Boden ging sie 8 cm hinaus und trat zurueck).</summary>
    public const float AufRestM = 0.15f, AufRestS = 0.6f;

    /// <summary>Teil 19: weicht die Richtung zur Steh-Stelle mehr als so viele Grad vom Blick ab, dreht die Figur erst im Stehen.</summary>
    public const float AufGangDrehGrad = 30f;

    /// <summary>Teil 19: so weit (m) rueckt das Becken beim Drehen vor dem Gang von der Bettkante weg.</summary>
    public const float AufDrehWegM = 0.05f;

    /// <summary>A 1.68.0 Teil 20 (Fund Probe-Video aufstehen5: die Enddrehung von 90 Grad dauerte 0,2 s, die Fuesse drehten und rutschten
    /// ohne Schritt): beim Drehen im Stehen nach dem Aufstehen hoechstens AufDrehGradS Grad je Sekunde, weich mit AufDrehA Grad je s^2
    /// an- und abschwellend; die Fuesse setzen dabei nacheinander auf ihre Stelle nach der Drehung um (DrehSchritt).</summary>
    public const float AufDrehGradS = 160f, AufDrehA = 480f;

    /// <summary>Nur die Gegenprobe der Pruefung Aufstehen (Teil 20): Drehen und Anhalten wie 8da18a3 (540 Grad/s ohne Schritt, Anhalten an
    /// der Wurzel; AsyncLocal).</summary>
    public static readonly System.Threading.AsyncLocal<bool> AufstehenV5FuerPruefung = new();

    /// <summary>Nur die Gegenprobe der Pruefung Aufstehen (Teil 20, aufstehen6): Uebergaenge wie fa190fa (AsyncLocal).</summary>
    public static readonly System.Threading.AsyncLocal<bool> AufstehenV6FuerPruefung = new();

    /// <summary>Nur die Gegenprobe (Teil 22): beim Ruheschritt setzt immer zuerst der Fuss mit dem weiteren Weg um, auch wenn der andere
    /// noch in der Luft haengt (Stand Teil 21; AsyncLocal).</summary>
    public static readonly System.Threading.AsyncLocal<bool> RuheErsterNachWegFuerPruefung = new();

    /// <summary>Nur die Gegenprobe (Teil 22, Nico 18.12.2026 11:03 MEZ "das normale Gehen ruckelt, wie ein Stottern"): Aufsetzen wie bis Teil 21,
    /// die Ferse rutscht nach dem Aufsetzen mit, bis der Ballen am Boden ist (AsyncLocal).</summary>
    public static readonly System.Threading.AsyncLocal<bool> FersenHaltAusFuerPruefung = new();

    /// <summary>Gegenprobe (Pruefung Anhalten aus dem Rennen): beim Bremsen aus dem Joggen/Rennen wie bis Teil 22 erst stehen, wenn die
    /// Fuesse nebeneinander sind.</summary>
    public static readonly System.Threading.AsyncLocal<bool> BremsStehenAltFuerPruefung = new();

    /// <summary>Gegenprobe (Pruefung Anhalten): Hoehe beim Wechsel aus dem Gehen ins Stehen springt wie bis Teil 22 im ersten Bild.</summary>
    public static readonly System.Threading.AsyncLocal<bool> HebungSprungAltFuerPruefung = new();

    /// <summary>Nur die Gegenprobe (Teil 22 Punkt 2): beim Nachsetzen haelt die Landestelle den Fuss ab e = 0,7 fest, auch wenn er
    /// noch in der Luft ist (Stand bis Teil 21; AsyncLocal).</summary>
    public static readonly System.Threading.AsyncLocal<bool> NachsetzenLandungAltFuerPruefung = new();

    /// <summary>Nur die Gegenprobe (Teil 22, Anhalten aus dem Sprint): beim Ruheschritt wartet der zweite Fuss die erste Haelfte in der
    /// Luft (Stand bis Teil 21; AsyncLocal).</summary>
    public static readonly System.Threading.AsyncLocal<bool> RuheZweiterWartetFuerPruefung = new();

    /// <summary>Teil 22: ein Punkt der Sohle gilt als aufgesetzt bis so hoch (m) ueber dem Boden; die Ferse laesst los ab FerseLosM.</summary>
    public const float FerseBodenM = 0.01f, FerseLosM = 0.02f, LuftM = 0.03f;

    /// <summary>Teil 22: die Ferse haelt beim Aufsetzen nur, wenn die Bewegung den Fuss in diesem Anteil des Umlaufs stehen laesst.</summary>
    public const float AufsetzenPhase = 0.2f;
    /// <summary>Nur die Gegenprobe (Teil 22, Sammelliste 588): Schuhsohle wie bis Teil 21 (Figur ohne Sohlen-Zugabe, Zehen und Fuss
    /// nicht ueber den Boden gehoben; AsyncLocal).</summary>
    public static readonly System.Threading.AsyncLocal<bool> SohleAltFuerPruefung = new();

    /// <summary>Teil 22: so tief (m) darf ein Punkt der Sohle unter dem Boden liegen, bevor Zehen oder Fuss gehoben werden.</summary>
    public const float SohleSpielM = 0.001f;

    /// <summary>Teil 22: Sohlenpunkte (unterste Punkte von Schuh und Fuss) nur auf diesem Raster (m) je Knochen gesammelt.</summary>
    private const float SohleRasterM = 0.01f;

    /// <summary>Teil 23 (Nico 18.12.2026 16:06 MEZ, Video Schuh-Fix beim Losgehen: "wenn mein Fuss sich so bewegen wuerde, haette ich
    /// mir den Fuss gebrochen"): die Zehen heben sich hoechstens so weit (Grad, wie ein Fuss beim Abrollen); reicht das nicht, hebt
    /// sich das Bein (bisher bis 80 Grad, in 2 Bildern beim Losgehen ganz abgeknickt).</summary>
    public const float ZehMaxGrad = 35f;

    /// <summary>Teil 24 (Nico 18.12.2026 18:32 MEZ zum Video Zehen 35 Grad: "er flippt noch mal ein bisschen nach oben ... wenn man das
    /// noch ein bisschen abschwaechen koennte, dann gerne"): die Zehen-Hebung aendert sich hoechstens so schnell (Grad je Sekunde; bisher
    /// in einem Bild von 6,6 auf 35 Grad, 28 Grad je Bild bei 30 Bildern/s); was beim Heben dann noch fehlt, hebt das Bein.</summary>
    public const float ZehGradJeS = 300f;

    /// <summary>Nur die Gegenprobe (Teil 24): Zehen-Hebung ohne Tempo-Grenze wie Teil 23 (AsyncLocal).</summary>
    public static readonly System.Threading.AsyncLocal<bool> ZehSprungAltFuerPruefung = new();

    /// <summary>Teil 24: Zehen-Hebung (Grad) je Fuss (0 links, 1 rechts) in diesem Bild (fuer die Pruefung "Zehen springen").</summary>
    public float[] ZehGrad { get; } = new float[2];

    private readonly Vector3[] _zehAchse = new Vector3[2];

    private static bool SohleDrehFuss => System.Environment.GetEnvironmentVariable("B2SOHLEFUSS") == "an";

    /// <summary>Teil 22: so lange (s) nach dem Wechsel ins Gehen gilt das Anlaufen (erster Schritt).</summary>
    private const float AnlaufZeit = 0.6f;

    private float _anlaufRest;

    /// <summary>Teil 22: liegt ein Ballen beim Wechsel ins Stehen so viel (m) hoeher als der andere, haengt er in der Luft.</summary>
    private const float RuheLuftM = 0.03f;

    // Teil 20: Drehschritt (Stelle der Figur nach der Drehung, Anteil der Drehung, Winkel zu Beginn), Anker der Ballen, erster Fuss,
    // Drehtempo; Anhalten am Becken (Becken beim Anhalten, Becken-Ziel)
    private (Transform3D Ende, float P, float Von)? _ds;
    private Vector3 _dsAnkerL, _dsAnkerR;
    private bool? _dsErster;
    private float _aufDrehV;
    private (Vector2 Von, Vector2 Ziel)? _aufRestB;

    /// <summary>Nur die Gegenprobe der Pruefung Aufstehen (Rueckweg): aufstehen immer an der Stelle der Fuesse wie Teil 18 (AsyncLocal).</summary>
    public static readonly System.Threading.AsyncLocal<bool> AufstehenAnFuessenFuerPruefung = new();

    /// <summary>A 1.68.0 Teil 19 (Fund Probe-Video aufstehen3: der Mann stand an der Stelle seiner Fuesse auf, 20 cm hinter der Steh-Stelle,
    /// drehte sich um und ging zurueck, der hintere Schuh streifte die Bettseite): aufstehen auf der Strecke von der Sitz-Wurzel zu den
    /// Fuessen an dem Punkt, der der Steh-Stelle am naechsten ist (die Fuesse setzen mit dem Ruheschritt darunter), aber mindestens
    /// AufKanteAbstandM vor der Bettkante. Liegt die Steh-Stelle weiter vorn, steht die Figur an den Fuessen auf (wie Teil 18), liegen die Fuesse
    /// naeher als AufKanteAbstandM an der Kante, etwas vor ihnen.</summary>
    private static Vector2 AufstehStelle(Vector2 sitz, Vector2 fuss, Vector2 ziel, (Vector3 Ort, float Blick, float AlteGroesse) sz, float einheiten)
    {
        var ab = fuss - sitz;
        var l2 = ab.LengthSquared();
        if (l2 < 1e-8f) { return fuss; }
        var n = new Vector2(MathF.Sin(sz.Blick), MathF.Cos(sz.Blick));
        var t = (ziel - sitz).Dot(ab) / l2;
        var vor = ab.Dot(n);
        var tMin = 0f;
        if (vor > 1e-6f)
        {
            var kante = new Vector2(sz.Ort.X, sz.Ort.Z).Dot(n) + (AufKanteM * einheiten);
            // stehen die Fuesse naeher an der Kante (Frau: 31 cm), steht sie mit einem kleinen Ruheschritt nach vorn auf (hoechstens 1,5-mal
            // der Weg zu den Fuessen; Fund Pruefung bett_nah: sonst streifte beim ersten Schritt das schwingende Knie die Bettseite)
            var abstand = AufstehenV4FuerPruefung.Value ? 0.35f : AufKanteAbstandM;
            tMin = Math.Clamp((kante + (abstand * einheiten) - sitz.Dot(n)) / vor, 0f, 1.5f);
        }
        var bis = Math.Max(1f, tMin);
        if (!AufstehenV5FuerPruefung.Value && !AufstehenV4FuerPruefung.Value && vor > 1e-6f)
        {
            // Teil 20 (Szene mitte_vorn: die Steh-Stelle lag 0,9 m am Bett entlang; der Weg laengs zaehlte in t mit, die Figur stand an den
            // Fuessen 5 cm weiter draussen auf und ging schraeg zum Bett zurueck): nie weiter von der Kante als die Steh-Stelle
            bis = Math.Max(tMin, Math.Min(bis, (ziel - sitz).Dot(n) / vor));
        }
        var stelle = sitz + (ab * Math.Clamp(t, tMin, bis));
        // Teil 19 (Fund Probe-Video aufstehen4: die Steh-Stelle lag 5 cm hinter der Aufsteh-Stelle; die Figur drehte sich zum Bett, ging
        // zurueck und drehte sich wieder um, das Becken schwang 14-18 cm hin und her): liegt die Steh-Stelle hoechstens AufDirektM entfernt
        // und mindestens AufDirektKanteM vor der Kante, steht die Figur gleich dort auf (die Fuesse setzen mit dem Ruheschritt darunter)
        if (!AufstehenV4FuerPruefung.Value && (ziel - stelle).Length() <= AufDirektM * einheiten
            && ziel.Dot(n) >= new Vector2(sz.Ort.X, sz.Ort.Z).Dot(n) + ((AufKanteM + AufDirektKanteM) * einheiten))
        {
            return ziel;
        }
        return stelle;
    }

    /// <summary>Nur die Gegenprobe der Pruefung Aufstehen: Ablauf wie Teil 17 (AsyncLocal, Sammelliste 307).</summary>
    public static readonly System.Threading.AsyncLocal<bool> AufstehenTeil17FuerPruefung = new();

    private static bool AufstehenV3 => !AufstehenTeil17FuerPruefung.Value && System.Environment.GetEnvironmentVariable("B2AUFSTEHEN") != "v2";

    public static bool AufstehenAn => System.Environment.GetEnvironmentVariable("B2AUFSTEHEN") != "aus" && !FigurUebergangPruefung.AlteUebergaengeFuerPruefung.Value;

    /// <summary>Laeuft gerade das Aufstehen aus dem Liegen (Pruefung, Probe-Video).</summary>
    public bool StehtAuf => _auf > 0;
    private float _wechselDauer = 0.25f;
    private bool _ruheSchritt;
    private bool? _ruheErster;

    /// <summary>Teil 22: Tempo im letzten Gang-Bild und ob die Figur gerade bremst (Auslauf).</summary>
    private float _msLetzt;
    private bool _bremst;

    /// <summary>Teil 22: Mischung beim Beginn des Bremsens (ab BremsVonMischung = aus dem Joggen/Rennen).</summary>
    private float _bremsMischung;

    private const float BremsVonMischung = 0.5f;

    /// <summary>Teil 22: so viel (Welt) fehlt dem Becken beim weichen Wechsel aus dem Gehen noch bis zur Hoehe der Ruhehaltung; die Ziele
    /// des Ruheschritts liegen um so viel hoeher (sonst setzten die Fuesse unter dem Boden auf).</summary>
    private float _ruheHoehe;
    private Vector3 _ankerL, _ankerR;
    // Teil 20: Stelle der Figur am Ende des Ruheschritts (Anhalten nach dem Aufstehen: die Wurzel folgt dem Becken noch), sonst null
    private Transform3D? _ruheEnde;
    private Transform3D[]? _g2;
    private float _drehung;
    private bool _gedreht;
    private readonly Fuss _links = new(), _rechts = new();

    private sealed class Fuss
    {
        public bool Haelt;
        public Vector3 Anker;
        public float Drehung;
        public Vector3 Rest;
        public float RestZeit;
        /// <summary>Teil 15: nach dem Loesen (HaltHoch) setzt der Fuss angehoben nach statt zu schleifen.</summary>
        public bool Nachsetzen;

        /// <summary>Teil 22: Nachsetzen im ersten Schritt (Sammelliste 599): der Fuss laeuft in die Bewegung zurueck, ohne an einer Landestelle
        /// neu gehalten zu werden.</summary>
        public bool AnlaufNach;
        /// <summary>Teil 15: Stelle (Welt), an der der nachsetzende Fuss aufsetzt (fest ab 70 % des Nachsetzens).</summary>
        public Vector3? Landung;

        /// <summary>Teil 22: der Fuss war seit dem letzten Halt in der Luft (nur dann haelt die Ferse beim Aufsetzen).</summary>
        public bool WarInLuft;

        /// <summary>Teil 22: Punkt der Sohle, der beim Aufsetzen zuerst den Boden beruehrt hat, und seine Stelle (Welt).</summary>
        public int? FerseIdx;
        public Vector3 FerseAnker;

        /// <summary>Teil 22: zuletzt angewandter waagrechter Versatz des Fersen-Halts (Welt).</summary>
        public Vector3 FerseVerschub;
    }

    /// <summary>Gehtempo (m/s) dieses Koerpers im Original (Phase nach dem Standfuss): bis hier geht die Figur.</summary>
    public float GehMs { get; }

    /// <summary>Eigenes Tempo (m/s) des Joggens und des Rennens dieses Koerpers (Wurzelweg der Bewegung, A 1.63.0 P12-902 2b).</summary>
    public float JoggMs { get; }

    public float RennMs { get; }

    /// <summary>Gang-Daten dieses Koerpers (Pruefung FigurGangPruefung).</summary>
    public FigurGangDaten Gang => _gang;

    /// <summary>Mischung der Beine zum Tempo (Gegenprobe der Pruefung: Mischung bis A 1.62.0).</summary>
    private float MischungZu(float ms) => FigurGangPruefung.AlteMischungFuerPruefung.Value
        ? FigurGangPruefung.AlteMischung(ms, GehMs)
        : FigurGang.Mischung(ms, GehMs, JoggMs, RennMs);

    /// <summary>Groesse der Figur im Spiel in Metern (Mann 1,85, Frau 1,65).</summary>
    public float GroesseM => FigurTabelle.Groesse(_m.Koerper);

    public string Schluessel { get; }

    public Node3D Knoten { get; }

    public FigurModell Modell => _m;

    /// <summary>Letzter Fuss-Halt-Verschub (Welt-Einheiten, fuer die Gleit-Pruefung).</summary>
    public float HaltVerschub { get; private set; }

    /// <param name="zusammen">E3 (Leute): alle Netze zu einem mit Atlas-Textur zusammenlegen (<see cref="FigurZusammen"/>,
    /// ein Zeichenaufruf je Figur, Schatten dazu); die Spielfigur behaelt ihre Netze und vollen Texturen.</param>
    /// <param name="nahBis">mit <paramref name="zusammen"/>: groesser 0 = Nahfassung bis zu diesem Kameraabstand (Welt-Einheiten),
    /// dahinter die Fernfassung (B2P-30 Abschnitt 5).</param>
    /// <param name="nurFern">mit <paramref name="zusammen"/>: nur die Fernfassung (Wartende, <see cref="RuheNetz"/>).</param>
    public Spielfigur(PyObjekt? aussehen, bool zusammen = false, float nahBis = 0f, bool nurFern = false)
        : this(FigurModell.Bauen(FigurWahl.Koerper(aussehen), FigurWahl.Kleidung(aussehen), FigurWahl.Frisur(aussehen), FigurWahl.Bart(aussehen),
            zusammen && nurFern ? true : zusammen && nahBis > 0f ? null : false), aussehen, zusammen, nahBis, einfaerben: true)
    {
    }

    /// <summary>
    /// A 1.65.0 (Weisung P12-965 M3): Spielfigur um ein schon gebautes Modell (noch ohne Eltern), ohne Einfaerben. Fuer Pruefungen,
    /// die die Figur in genau der Haltung des Spiels brauchen (Stehen = entspannt, Gehen/Joggen/Rennen gemischt), nicht nur in der
    /// rohen Bewegungsdatei.
    /// </summary>
    public static Spielfigur UmModell(FigurModell m) => new(m, null, false, 0f, einfaerben: false);

    private Spielfigur(FigurModell modell, PyObjekt? aussehen, bool zusammen, float nahBis, bool einfaerben)
    {
        Schluessel = FigurWahl.Schluessel(aussehen);
        _m = modell;
        if (einfaerben) { Einfaerben(aussehen); }
        if (zusammen)
        {
            var mat = FigurZusammen.Machen(_m, nahBis);
            Materialien.Clear();
            Materialien.Add(mat);
        }
        Knoten = new Node3D { Name = "Spielfigur" };
        Knoten.AddChild(_m.Wurzel);
        _skelZuModell = SkelettZuModell(_m.Skelett, _m.Wurzel);
        _gl = new FigurGelenke(_m.Skelett);
        _h = _gl.Neu();
        _hA = _gl.Neu();
        _hB = _gl.Neu();
        _von = _gl.Neu();
        _g = new Transform3D[_gl.Anzahl];
        _ballL = _gl.Knochen("ball_l");
        _ballR = _gl.Knochen("ball_r");
        _beckenK = _gl.Knochen("pelvis");
        _obenL = _gl.Knochen("thigh_l");
        _knieL = _gl.Knochen("calf_l");
        _fussL = _gl.Knochen("foot_l");
        _obenR = _gl.Knochen("thigh_r");
        _knieR = _gl.Knochen("calf_r");
        _fussR = _gl.Knochen("foot_r");
        _kopfK = _gl.Knochen("Head");
        _armL = _gl.Knochen("upperarm_l");
        _armR = _gl.Knochen("upperarm_r");
        _handL = _gl.Knochen("hand_l");
        _ellL = _gl.Knochen("lowerarm_l");
        _ellR = _gl.Knochen("lowerarm_r");
        _handR = _gl.Knochen("hand_r");
        _halsK = HalsWurzel(_m.Skelett, _kopfK);
        _gang = FigurGangDaten.Fuer(_m.Koerper, _gl, _skelZuModell);
        var fuss = FigurModell.Tabelle().Fuss[_m.Koerper];
        _fussFolge = FigurGangDaten.Namen.Select(n => fuss[n]).ToArray();
        _vornWinkel = MathF.Atan2(_gang.Vorn.X, _gang.Vorn.Z);
        GehMs = _gang.Weg[0] * _m.Skala / (float)_gang.Gehen.Length;
        JoggMs = _gang.Eigen[1] * _m.Skala;
        RennMs = _gang.Eigen[2] * _m.Skala;
        foreach (var m in _m.Haut.Concat(_m.Kleidung).Concat(_m.Haar))
        {
            m.CastShadow = GeometryInstance3D.ShadowCastingSetting.On;
        }
        _gl.Abtasten(FigurBewegungen.Hole("Idle_Loop"), 0, _h);
        _gl.Anwenden(_h);
        _augeImKopf = AugeImKopf();
    }

    /// <summary>
    /// A 1.63.0 (Weisung P12-902 Punkt 1, Nico: „Kamera dreht sich im Kopf“): so weit liegt das Auge der Ich-Sicht vor der
    /// vordersten Ecke der Augen (m, Figur in Spielgroesse). Davor liegt nichts von Kopf, Haar oder Kapuze.
    /// </summary>
    public const float AugeVorGesicht = 0.08f;

    private readonly Vector3 _augeImKopf;

    private bool _ichZuletzt;

    /// <summary>A 1.64.0 (P12-913): Zeitkonstante (s), mit der das ruhige Auge beim Wechsel Stehen/Ducken/Kriechen weich folgt.</summary>
    public const float RuhigNachlauf = 0.2f;

    private Vector3? _augeRuhig;

    /// <summary>Proben je Umlauf von Gehen, Joggen und Rennen fuer die Huelle des ruhigen Auges.</summary>
    public const int RuhigProben = 48;

    private readonly Dictionary<string, Vector3> _ruheAugen = new(StringComparer.Ordinal);

    /// <summary>Ruhehaltung, deren Augenhoehe die ruhige Ich-Sicht fuer <paramref name="tun"/> nimmt (null = Kopf folgt wie bisher).</summary>
    private static string? RuheArt(FigurTun tun) => tun switch
    {
        FigurTun.Stehen or FigurTun.Gehen => "Idle_Loop",
        FigurTun.Ducken => "Crouch_Idle_Loop",
        FigurTun.Kriechen => "Crawl_Idle_Loop",
        _ => null,
    };

    /// <summary>
    /// A 1.64.0 (P12-913): Auge der Ich-Sicht im Raum der Figur (ohne Drehung und Groesse, Boden = 0) im ersten Bild der Ruhehaltung
    /// <paramref name="art"/>, mit ihrer Hebung wie im Takt (Stehen entspannt). Fest je Art: so wackelt nichts beim Laufen.
    /// </summary>
    private Vector3 RuheAuge(string art)
    {
        if (_ruheAugen.TryGetValue(art, out var fertig)) { return fertig; }
        var h = _gl.Neu();
        var g = new Transform3D[_gl.Anzahl];
        _gl.Abtasten(FigurBewegungen.Hole(art), 0f, h);
        var hebung = FigurFusshoehe.Bei(FigurModell.Tabelle().Fuss[_m.Koerper][art], 0f);
        if (art == "Idle_Loop")
        {
            var vorher = TiefsterPunkt(h);
            Entspannt(h);
            hebung += vorher - TiefsterPunkt(h);
        }
        _gl.Global(h, g);
        var auge = (_skelZuModell * (g[_kopfK] * _augeImKopf)) + new Vector3(0f, hebung, 0f);
        if (art == "Idle_Loop")
        {
            // A 1.64.0 (P12-913, Fund der vollen Figurpruefung 14.12.: mit dem Auge der Ruhehaltung sah die ruhige Ich-Sicht beim Gehen
            // und Joggen den Kragen, weil der Koerper im Gang vor und unter das Auge der Ruhehaltung kommt): das ruhige Auge steht so weit
            // vorn und so tief, wie das Auge in Gehen, Joggen und Rennen hoechstens kommt (Huelle ueber den ganzen Umlauf). Fest fuer
            // Stehen und Gehen, damit der Wechsel nichts bewegt.
            foreach (var n in FigurGangDaten.Namen)
            {
                var a = FigurBewegungen.Hole(n);
                for (var i = 0; i < RuhigProben; i++)
                {
                    var t = a.Length * i / RuhigProben;
                    _gl.Abtasten(a, t, h);
                    _gl.Global(h, g);
                    var e = (_skelZuModell * (g[_kopfK] * _augeImKopf)) + new Vector3(0f, FigurFusshoehe.Bei(FigurModell.Tabelle().Fuss[_m.Koerper][n], t), 0f);
                    auge = new Vector3(auge.X, Math.Min(auge.Y, e.Y), Math.Max(auge.Z, e.Z));
                }
            }
        }
        _ruheAugen[art] = auge;
        return auge;
    }

    /// <summary>Unterster Hals-Knochen (neck_*; ohne Hals der Kopf): in der Ich-Sicht zieht er Hals, Kopf, Haar und Kapuze auf einen Punkt.</summary>
    private readonly int _halsK;

    private static int HalsWurzel(Skeleton3D sk, int kopf)
    {
        var r = kopf;
        for (var b = sk.GetBoneParent(kopf); b >= 0 && sk.GetBoneName(b).ToString().StartsWith("neck", StringComparison.Ordinal); b = sk.GetBoneParent(b)) { r = b; }
        return r;
    }

    /// <summary>Groesse des Kopfs der eigenen Figur in der Ich-Sicht (Anteil; P12-902: Kopf, Haar und Kapuze nie im Bild).</summary>
    public const float KopfIchSkala = 0.001f;

    /// <summary>Blick der Figur (Grad wie <see cref="StadtSpiel.FigurRichtung"/>) nach dem letzten <see cref="Takt"/>.</summary>
    public float Richtung => Mathf.RadToDeg(_drehung);

    /// <summary>Auge der Ich-Sicht nach dem letzten <see cref="Takt"/> mit Ich-Sicht (Welt), sonst null.</summary>
    public Vector3? Auge { get; private set; }

    /// <summary>
    /// Auge der Ich-Sicht im Raum des Kopf-Knochens: Mitte der Augen, <see cref="AugeVorGesicht"/> vor ihrer vordersten Ecke in
    /// Blickrichtung der Figur (Ruhehaltung). Es bewegt sich so mit dem Kopf in jeder Haltung und Bewegung.
    /// </summary>
    private Vector3 AugeImKopf()
    {
        _gl.Global(_h, _g);
        // Fernfassung ohne Augen (Wartende, nur fern): keine Ich-Sicht, also kein Auge. Bis zum Fund warf der Bau hier eine Ausnahme
        // und die Wartenden an den Haltestellen fehlten.
        if (_m.Haut.FirstOrDefault(m => m.Name.ToString().StartsWith("Eyes", StringComparison.Ordinal)) is not { } augen)
        {
            return Vector3.Zero;
        }
        var punkte = new List<Vector3>();
        foreach (var h in FigurNetz.HautVon(_m.Skelett, augen, null))
        {
            var g = FigurNetz.Gehaeutet(_m.Skelett, h, i => _g[i]);
            punkte.AddRange(h.Punkte.Select(v => _skelZuModell * g[v]));
        }
        var mitte = punkte.Aggregate(Vector3.Zero, (x, y) => x + y) / punkte.Count;
        var vorn = new Vector3(_gang.Vorn.X, 0f, _gang.Vorn.Z).Normalized();
        var vornste = punkte.Max(q => (q - mitte).Dot(vorn));
        var auge = mitte + (vorn * (vornste + (AugeVorGesicht / _m.Skala)));
        return (_skelZuModell * _g[_kopfK]).AffineInverse() * auge;
    }

    /// <summary>
    /// A 1.63.0 (P12-902 Punkt 1): Auge der Ich-Sicht in der Welt (wie <see cref="Knoten"/>), in der Haltung des letzten
    /// <see cref="Takt"/>: vorn vor den Augen der Figur; die Ich-Sicht dreht die ganze Figur in den Blick.
    /// </summary>
    public Vector3 AugeWelt()
    {
        _gl.Global(_h, _g);
        return Knoten.GlobalTransform * (_skelZuModell * (_g[_kopfK] * _augeImKopf));
    }

    /// <summary>A 1.65.0 (F2, Pruefung der Kaufhaus-Vorschau): Kopfknochen in Weltkoordinaten; Auge minus Kopf = Blick des Gesichts.</summary>
    public Vector3 KopfWelt()
    {
        _gl.Global(_h, _g);
        return Knoten.GlobalTransform * (_skelZuModell * _g[_kopfK].Origin);
    }

    /// <summary>
    /// E3 (Wartende, B2P-30 F5 = a): die zusammengelegte Figur (<see cref="FigurZusammen"/>) in der Ruhehaltung (erstes Bild von
    /// Idle_Loop) als festes Netz ohne Knochen, in Metern, Fuesse auf y = 0, Blick nach +Z. Eckfarbe wie <see cref="FigurZusammen"/>
    /// (Farbe/2, Bereich im Alpha). Fuer viele gleiche Stuecke in einem Aufruf (MultiMesh).
    /// </summary>
    /// <param name="oberteil">Farbe des Oberteils im Aussehen dieser Figur (die Bereiche bekommen ihre Farbe spaeter je Stueck).</param>
    public ArrayMesh RuheNetz(Color oberteil)
    {
        // P12-882 F1 = a: Takt steht schon entspannt (Beine gerade, Sohle auf der Hoehe der Ruhehaltung, Finger offen)
        Takt(0f, Vector3.Zero, 0f, 1f, 0f, FigurTun.Stehen);
        var mi = _m.Haut[0];
        var skin = mi.Skin;
        var welt = Knoten.Transform * _skelZuModell;
        var lage = new Transform3D[skin.GetBindCount()];
        for (var b = 0; b < lage.Length; b++)
        {
            var knochen = _m.Skelett.FindBone(skin.GetBindName(b));
            lage[b] = welt * _m.Skelett.GetBoneGlobalPose(knochen) * skin.GetBindPose(b);
        }
        var ar = mi.Mesh.SurfaceGetArrays(0);
        var v = (Vector3[])ar[(int)Mesh.ArrayType.Vertex];
        var n = (Vector3[])ar[(int)Mesh.ArrayType.Normal];
        var bo = (int[])ar[(int)Mesh.ArrayType.Bones];
        var we = (float[])ar[(int)Mesh.ArrayType.Weights];
        var st = bo.Length / v.Length;
        var nv = new Vector3[v.Length];
        var nn = new Vector3[v.Length];
        for (var i = 0; i < v.Length; i++)
        {
            var p = Vector3.Zero;
            var q = Vector3.Zero;
            for (var s = 0; s < st; s++)
            {
                var w = we[(i * st) + s];
                if (w <= 0f) { continue; }
                var t = lage[bo[(i * st) + s]];
                p += (t * v[i]) * w;
                q += (t.Basis * n[i]) * w;
            }
            nv[i] = p;
            nn[i] = q.Normalized();
        }
        var neu = new Godot.Collections.Array();
        neu.Resize((int)Mesh.ArrayType.Max);
        neu[(int)Mesh.ArrayType.Vertex] = nv;
        neu[(int)Mesh.ArrayType.Normal] = nn;
        neu[(int)Mesh.ArrayType.TexUV] = ar[(int)Mesh.ArrayType.TexUV];
        // Bereiche Haut/Haar: Faktor 1 (Eckfarbe 1 / EckTeiler; die Farbe der Wahl kommt je Stueck), Oberteil: nur die Abdunklung des Materials
        var farben = (Color[])ar[(int)Mesh.ArrayType.Color];
        var oben = Math.Max(0.05f, Math.Max(oberteil.R, Math.Max(oberteil.G, oberteil.B)));
        for (var i = 0; i < farben.Length; i++)
        {
            var c = farben[i];
            if (c.A >= 0.9f) { continue; }
            var f = c.A < 0.4f ? Math.Clamp(Math.Max(c.R, Math.Max(c.G, c.B)) / oben, 0f, 1f) : 1f / FigurZusammen.EckTeiler;
            farben[i] = new Color(f, f, f, c.A);
        }
        neu[(int)Mesh.ArrayType.Color] = farben;
        neu[(int)Mesh.ArrayType.Custom0] = ar[(int)Mesh.ArrayType.Custom0];
        neu[(int)Mesh.ArrayType.Index] = ar[(int)Mesh.ArrayType.Index];
        var netz = new ArrayMesh();
        netz.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, neu, null, null,
            (Mesh.ArrayFormat)((long)Mesh.ArrayCustomFormat.RgbaFloat << (int)Mesh.ArrayFormat.FormatCustom0Shift));
        // A 1.64.0 (P12-929): Herkunft der Flaechen mitnehmen (gleiche Ecken in gleicher Folge, fuer FigurLeuteFarbPruefung)
        foreach (var name in new[] { FigurZusammen.HerkunftNamen, FigurZusammen.HerkunftAb })
        {
            if (mi.Mesh.HasMeta(name)) { netz.SetMeta(name, mi.Mesh.GetMeta(name)); }
        }
        return netz;
    }

    /// <summary>
    /// Entspanntes Stehen (P12-881 Fund 1/2 fuer die Wartenden, P12-882 F1 = a fuer alle Stehenden: Leute, Kollegen, Spielfigur,
    /// Vorschau der Anlage): die Ruhehaltung der Bewegungsdatei (Idle_Loop, auch Idle_Talking und Idle_LookAround) ist eine
    /// Bereitschaftshaltung (Fuesse versetzt und breit, Knie gebeugt, Faeuste). Hier stehen Becken und Beine in der Ruhelage des
    /// Skeletts (Fuesse etwa hueftbreit nebeneinander, Spitzen nach vorn, Knie gerade) und die Finger zu <see cref="FingerOffen"/>
    /// in der Ruhelage (offene, leicht gebeugte Hand). Oberkoerper, Arme und Kopf bewegen sich weiter wie in der Bewegung (Atmen):
    /// die Aufrichtung der Wirbelsaeule (<see cref="Aufrichten"/>) wird einmal aus dem ersten Bild gerechnet und in jedem Bild gleich
    /// gedreht, so bleibt das Heben und Senken des Oberkoerpers erhalten.
    /// </summary>
    private void Entspannt(Haltung h)
    {
        foreach (var k in new[] { _obenL, _knieL, _fussL, _ballL, _obenR, _knieR, _fussR, _ballR })
        {
            _gl.Ruhe(h, k);
        }
        // Becken: nur die Drehung (gerade nach vorn), die Hoehe gleicht Takt ueber den tiefsten Punkt aus
        var becken = _gl.Knochen("pelvis");
        var p = h.P[becken];
        _gl.Ruhe(h, becken);
        h.P[becken] = p;
        if (_aufrichten is null)
        {
            // einmal aus dem ersten Bild der Ruhehaltung (mit geraden Beinen)
            var erst = _gl.Neu();
            _gl.Abtasten(FigurBewegungen.Hole("Idle_Loop"), 0, erst);
            foreach (var k in new[] { _obenL, _knieL, _fussL, _ballL, _obenR, _knieR, _fussR, _ballR }) { _gl.Ruhe(erst, k); }
            var pe = erst.P[becken];
            _gl.Ruhe(erst, becken);
            erst.P[becken] = pe;
            _aufrichten = Aufrichten(erst);
        }
        Drehen(h, _gl.Knochen("spine_01"), _aufrichten.Value);
        _ruheFinger ??= _gl.Neu();
        foreach (var k in FingerKnochen())
        {
            _gl.Ruhe(_ruheFinger, k);
            h.R[k] = h.R[k].Normalized().Slerp(_ruheFinger.R[k].Normalized(), FingerOffen);
        }
    }

    private void FingerOeffnen(Haltung h)
    {
        _ruheFinger ??= _gl.Neu();
        foreach (var k in FingerKnochen())
        {
            _gl.Ruhe(_ruheFinger, k);
            h.R[k] = h.R[k].Normalized().Slerp(_ruheFinger.R[k].Normalized(), FingerOffen);
        }
    }

    private Quaternion? _aufrichten;
    private Haltung? _ruheFinger;
    private int[]? _finger;

    private int[] FingerKnochen() => _finger ??= [.. new[] { "_l", "_r" }.SelectMany(seite => new[] { "index", "middle", "ring", "pinky", "thumb" }
        .SelectMany(f => Enumerable.Range(1, 3).Select(g => _gl.Knochen($"{f}_0{g}{seite}"))))];

    /// <summary>
    /// Aufrichten: die Bereitschaftshaltung neigt den Oberkoerper ueber die gebeugten Knie nach vorn; mit geraden Beinen kaeme der
    /// Hals vor die Fuesse (Bild seitlich: vornuebergebeugt). Die Drehung (Skelettraum) des spine_01, mit der der Hals senkrecht
    /// ueber der Mitte der Knoechel steht (nur vor/zurueck, nicht seitlich).
    /// </summary>
    private Quaternion Aufrichten(Haltung h)
    {
        var wirbel = _gl.Knochen("spine_01");
        var hals = _gl.Knochen("neck_01");
        _gl.Global(h, _g);
        var inv = _skelZuModell.Basis.Inverse();
        var oben = (inv * Vector3.Up).Normalized();
        var vorn = (inv * _gang.Vorn).Normalized();
        vorn = (vorn - (oben * vorn.Dot(oben))).Normalized();
        var seite = oben.Cross(vorn).Normalized();
        var knoechel = (_g[_fussL].Origin + _g[_fussR].Origin) / 2f;
        var w = _g[wirbel].Origin;
        // Ziel: Hals ueber den Knoecheln, Abstand Wirbel-Hals bleibt
        var v = _g[hals].Origin - w;
        var zielVor = (knoechel - w).Dot(vorn);
        var laenge = new Vector2(v.Dot(vorn), v.Dot(oben)).Length();
        var hoch = MathF.Sqrt(Math.Max(1e-6f, (laenge * laenge) - (zielVor * zielVor)));
        var jetzt = MathF.Atan2(v.Dot(vorn), v.Dot(oben));
        var soll = MathF.Atan2(zielVor, hoch);
        // Drehung um die Seitenachse: positiv kippt "oben" nach "vorn"
        var q = new Quaternion(seite, soll - jetzt);
        if ((q * oben).Dot(vorn) * (soll - jetzt) < 0f) { q = new Quaternion(seite, jetzt - soll); }
        return q;
    }

    /// <summary>Anteil der Ruhelage an den Fingern der Wartenden (1 = ganz gestreckt, 0 = Faust der Bewegungsdatei).</summary>
    public const float FingerOffen = 0.9f;

    /// <summary>Tiefster Punkt (y im Raum des Figur-Knotens, Datei-Einheiten) der Fuesse in der Haltung: Ballen- und Fussknochen beider Seiten.</summary>
    private float TiefsterPunkt(Haltung h)
    {
        _gl.Global(h, _g);
        return Math.Min(Math.Min((_skelZuModell * _g[_ballL].Origin).Y, (_skelZuModell * _g[_ballR].Origin).Y),
            Math.Min((_skelZuModell * _g[_fussL].Origin).Y, (_skelZuModell * _g[_fussR].Origin).Y));
    }

    /// <summary>
    /// Farben je Wahl fuer die Wartenden (<see cref="FigurLicht.WartendMaterial"/>), gerechnet wie beim Einfaerben: Haut und Haarfarbe
    /// als Verhaeltnis zum Mittel der Textur, Oberteil die Farbe selbst (mal Abdunklung in der Eckfarbe).
    /// </summary>
    public static (Vector3[] Haut, Vector3[] Haar, Vector3[] Oben) WartendFarben(string koerper)
    {
        var hautMittel = HautMittel(koerper);
        static Vector3 V(Color c) => new(c.R, c.G, c.B);
        Vector3[] Je(string teil, Func<(string Oben, string Haut, string Haar), Vector3> wert) => [.. Lernplattform.Core.Spiel.Aussehen.WahlFuer(teil).Select(w =>
        {
            var a = new PyObjekt { { "haut", "hell" }, { "frisur", "kurz" }, { "haarfarbe", "braun" }, { "oberteil", "cyan" } };
            Lernplattform.Core.Spiel.Py.Setzen(a, teil, w.Kennung);
            return wert(Lernplattform.GodotTeil.FigurAnlageFarben.Kapsel(a));
        })];
        var haut = Je("haut", f => HautFaktor(Hex(f.Haut), hautMittel));
        var haar = Je("haarfarbe", f => { var z = Hex(f.Haar); return new Vector3(Math.Min(2f, z.R / HaarMittel), Math.Min(2f, z.G / HaarMittel), Math.Min(2f, z.B / HaarMittel)); });
        var oben = Je("oberteil", f => V(Hex(f.Oben)));
        return (haut, haar, oben);
    }

    /// <summary>Atlas-Textur der zusammengelegten Figur (fuer <see cref="RuheNetz"/>).</summary>
    public Texture2D? AtlasBild => Materialien.Count == 1 ? Materialien[0].GetShaderParameter("uBild").As<Texture2D>() : null;

    private static Transform3D SkelettZuModell(Node3D sk, Node3D wurzel)
    {
        var t = Transform3D.Identity;
        for (Node? n = sk; n is Node3D k && !ReferenceEquals(k, wurzel); n = n.GetParent())
        {
            t = k.Transform * t;
        }
        return t;
    }

    // ---------- Farben ----------

    private static readonly Dictionary<string, ImageTexture> Grau = new(StringComparer.Ordinal);

    /// <summary>Alle Materialien der Figur (Licht der Stadt, <see cref="FigurLicht"/>); <see cref="LichtSetzen"/> setzt ihre Lichtwerte.</summary>
    public List<ShaderMaterial> Materialien { get; } = [];

    /// <summary>Lichtwerte (Namen <see cref="FigurLicht.Werte"/>) auf alle Materialien der Figur.</summary>
    public void LichtSetzen(StringName name, Variant wert)
    {
        foreach (var m in Materialien) { m.SetShaderParameter(name, wert); }
    }

    private static Color Hex(string hex) => Color.FromHtml(hex);

    /// <summary>
    /// Hautton (Haut-Textur mal Verhaeltnis Ziel/Mittel der Textur), Haarfarbe (graue Haar-Textur mal Farbe, auch die Augenbrauen),
    /// Alltags-Oberteil in der Farbe des Oberteils (Textur als Grauwerte mal Farbe). Bauer und Waldlaeufer bleiben in ihren Farben.
    /// </summary>
    private void Einfaerben(PyObjekt? aussehen)
    {
        var (oberteil, haut, haar) = FigurAnlageFarben.Kapsel(aussehen);
        // A 1.64.0 (Kurzplan B2P-42, P12-919): Farben des gekauften Outfits je Gruppe (fehlt eine: Vorwahl des Modells);
        // beim Alltag ersetzt die Farbe "oberteil" die Oberteil-Farbe der Anlage
        var norm = Aussehen.Normalisieren(aussehen);
        var (modell, farben) = Outfits.Traegt(norm);
        var vorwahl = Outfits.Finden(_m.Koerper, modell) is { } om ? Outfits.VorwahlFarben(om) : new PyObjekt();
        string? Gruppe(string g) => Outfits.Farbe(farben, modell, g) ?? vorwahl[g] as string;
        if (modell == "alltag" && farben["oberteil"] is string eigen) { oberteil = eigen; }
        // A 1.65.0 (Weisung P12-958): gemischte Stuecke je Stelle in ihrem Modell und ihren Farben (die Hose des Anzugs hat die Farbe
        // "Anzug" ihres Stuecks, nicht die des Oberteils)
        var gemischt = FigurMischung.IstMischung(_m.KleidungName);
        var wahl = gemischt ? Kleidungsteile.Traegt(_m.Koerper, norm) : null;
        var neu = new Dictionary<(Material, string, Mesh?, int), Material>();
        foreach (var mi in _m.Haut.Concat(_m.Kleidung).Concat(_m.Haar))
        {
            var stelle = gemischt && _m.Kleidung.Contains(mi) ? _m.StelleVon(mi) : Kleidungsteile.Oberteil;
            var teil = wahl?.GetValueOrDefault(stelle == Kleidungsteile.Unterteil && !wahl.ContainsKey(stelle) ? Kleidungsteile.Oberteil : stelle);
            var tModell = teil?.Modell ?? modell;
            string? TeilGruppe(string g) => teil is null ? Gruppe(g) : Outfits.Farbe(teil.Farben, tModell, g) ?? Kleidungsteile.FarbenAus(_m.Koerper, tModell, teil.Stelle, null)[g] as string;
            for (var k = 0; k < mi.Mesh.GetSurfaceCount(); k++)
            {
                if (mi.Mesh.SurfaceGetMaterial(k) is not StandardMaterial3D mat) { continue; }
                // A 1.65.0 (P12-940 Punkt 4): Haar je Flaeche eingefaerbt (Haar, Bart und Brauen liegen auf verschiedenen Stellen der
                // gemeinsamen Haar-Textur, die verschieden hell sind)
                var haarFlaeche = IstHaar(mat.ResourceName) && mat.AlbedoTexture is not null;
                var schluessel = (mat, stelle, haarFlaeche ? mi.Mesh : null, haarFlaeche ? k : -1);
                if (!neu.TryGetValue(schluessel, out var ersatz))
                {
                    // eingefaerbt, dann mit dem Licht der Stadt (FigurLicht): ein Standardmaterial bliebe im Spiel schwarz
                    Vector3? bezug = haarFlaeche ? FigurHautTon.UvMedian(mat.AlbedoTexture!, mi.Mesh, k) : null;
                    var licht = FigurLicht.Aus(KwErsatz(mat, _m.Koerper, tModell, TeilGruppe) ?? Ersatz(mat, oberteil, haut, haar, bezug) ?? mat,
                        stoff: !IstHaut(mat.ResourceName) && !IstHaar(mat.ResourceName));
                    if (IstHaut(mat.ResourceName) && mat.AlbedoTexture is { } ht) { licht.SetMeta(Bezug, HautBezug(_m.Koerper, ht)); }
                    if (bezug is { } b) { licht.SetMeta(Bezug, b); }
                    Materialien.Add(licht);
                    ersatz = licht;
                    neu[schluessel] = ersatz;
                }
                mi.SetSurfaceOverrideMaterial(k, ersatz);
            }
        }
    }

    /// <summary>
    /// Name der Meta-Angabe am Material von Haut und Haar: die Farbe der Textur, auf die sich der Faktor der gewaehlten Farbe bezieht
    /// (<see cref="FigurHautTon.UvMedian"/>); die Farbpruefungen rechnen damit statt mit dem Mittel der ganzen Textur.
    /// </summary>
    public static readonly StringName Bezug = "bezug";

    private static bool IstHaut(string name) => name.Contains("Superhero", StringComparison.Ordinal);

    private static bool IstHaar(string name) => name.Contains("Hair", StringComparison.Ordinal);

    private static readonly Dictionary<ulong, Vector3> HautBezugJe = [];

    /// <summary>
    /// A 1.65.0 (Weisung P12-932 Fix B): Bezug der Haut = Median der Haut-Bildpunkte (UV-Dreiecke des ganzen Koerpers, Alltag), nicht
    /// das Mittel der ganzen Textur (mit Lippen, Brauen, dunklen Raendern und leeren Stellen: Mann #9F6D4E statt Haut #AA7451, Faktor
    /// rund 7 % zu gross). Je Textur einmal gerechnet; gleich fuer jedes Outfit, damit die Haut beim Umziehen gleich bleibt.
    /// </summary>
    public static Vector3 HautBezug(string koerper, Texture2D tex)
    {
        lock (HautBezugJe)
        {
            if (HautBezugJe.TryGetValue(tex.GetRid().Id, out var b)) { return b; }
        }
        var m = FigurModell.Bauen(koerper, "alltag", "kurz", false, false);
        try
        {
            var netz = m.HautNetz ?? throw new InvalidOperationException("Haut-Netz fehlt: " + koerper);
            var wert = FigurHautTon.UvMedian(tex, netz.Mesh, 0);
            lock (HautBezugJe) { HautBezugJe[tex.GetRid().Id] = wert; }
            return wert;
        }
        finally { m.Wurzel.Free(); }
    }

    /// <summary>
    /// Mittlere Farbe der Haut-Textur eines Koerpers (wie <see cref="FigurFarbPruefung.Mittel"/>, gecacht). A 1.64.0 (Weisung P12-929,
    /// Fund der Farbpruefung): bis dahin fest 160/112/79 fuer beide Koerper; die echten Texturen (nach dem Hautton-Ausgleich) liegen
    /// darunter, die gewaehlte Haut kam deshalb dunkler an (helle Haut #F5D0B5 als #D8B395).
    /// </summary>
    public static Vector3 HautMittel(string koerper)
    {
        lock (HautMittelJe)
        {
            if (HautMittelJe.TryGetValue(koerper, out var m)) { return m; }
        }
        var ubc = FigurTabelle.Koerper.First(x => x.Schluessel == koerper).Ubc;
        var mat = GD.Load<BaseMaterial3D>($"res://{FigurTabelle.Ordner}/materialien/{koerper}_MI_Superhero_{ubc}.tres")
            ?? throw new InvalidOperationException("Haut-Material fehlt: " + koerper);
        var wert = FigurFarbPruefung.Mittel(mat.AlbedoTexture ?? throw new InvalidOperationException("Haut-Textur fehlt: " + koerper));
        lock (HautMittelJe) { HautMittelJe[koerper] = wert; }
        return wert;
    }

    private static readonly Dictionary<string, Vector3> HautMittelJe = [];

    /// <summary>Faktor auf die Haut-Textur fuer die gewaehlte Hautfarbe (Mittel der Textur = gewaehlte Farbe, hoechstens HautHoechst).</summary>
    private static Vector3 HautFaktor(Color z, Vector3 mittel) =>
        new(Math.Min(HautHoechst, z.R / mittel.X), Math.Min(HautHoechst, z.G / mittel.Y), Math.Min(HautHoechst, z.B / mittel.Z));

    /// <summary>
    /// Hoechster Faktor auf die Haut-Textur. A 1.64.0 (Weisung P12-929, Fund FigurFarbPruefung): bis dahin 2; die helle Haut #F5D0B5
    /// braucht im Blau 181/79 = 2,29, mit 2 war sie gelblicher als gewaehlt.
    /// </summary>
    private const float HautHoechst = 3f;

    /// <summary>Mittlerer Grauwert der Haar-Texturen (143/144/141 bzw. 140/141/137).</summary>
    private const float HaarMittel = 141f / 255f;

    /// <summary>
    /// A 1.64.0: Material der Kleidungswelle (<c>&lt;koerper&gt;_KW_&lt;schluessel&gt;[_xNNN]__&lt;teil&gt;</c>, farbneutral) in der Farbe seiner
    /// Gruppe mal Faktor (<see cref="Outfits.Stoff"/>, dazu NNN/100 aus dem Namen); feste Farben bleiben fest. Sonst null.
    /// </summary>
    /// <summary>Schluessel im glTF-Extra eines Stoffs der Kleidungswelle: 1 / Mittel seiner Textur (FigurBau.Material, P12-950).</summary>
    public const string FarbFaktorSchluessel = "farbfaktor";

    /// <summary>
    /// Faktor 1 / Mittel der Stofftextur aus dem glTF-Extra (Meta "extras"); ohne Extra 1. Seit A 1.65.0 (Weisung P12-950) steht er
    /// nicht mehr in der Farbe, weil glTF dort nur 0..1 erlaubt.
    /// </summary>
    public static float FarbFaktor(Material mat) =>
        mat.HasMeta("extras") && mat.GetMeta("extras").AsGodotDictionary() is { } ex && ex.TryGetValue(FarbFaktorSchluessel, out var f)
            ? (float)f.AsDouble() : 1f;

    private static StandardMaterial3D? KwErsatz(StandardMaterial3D mat, string koerper, string modell, Func<string, string?> gruppe)
    {
        var name = mat.ResourceName;
        var i = name.IndexOf("_KW_", StringComparison.Ordinal);
        if (i < 0) { return null; }
        var rest = name[(i + 4)..];
        var ende = rest.IndexOf("__", StringComparison.Ordinal);
        var schluessel = ende >= 0 ? rest[..ende] : rest;
        var faktor = 1f;
        var x = schluessel.LastIndexOf("_x", StringComparison.Ordinal);
        if (x > 0 && int.TryParse(schluessel[(x + 2)..], System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var nnn))
        {
            faktor = nnn / 100f;
            schluessel = schluessel[..x];
        }
        if (Outfits.Stoff(koerper, modell, schluessel, ende >= 0 ? rest[(ende + 2)..] : null) is not { } st) { return null; }
        var m = (StandardMaterial3D)mat.Duplicate();
        var basis = mat.AlbedoColor * FarbFaktor(mat);
        basis.A = mat.AlbedoColor.A;
        if (st.Gruppe == "fest")
        {
            m.AlbedoColor = new Color(st.Fest.R * basis.R, st.Fest.G * basis.G, st.Fest.B * basis.B, basis.A);
            return m;
        }
        var z = gruppe(st.Gruppe) is { } hex ? Hex(hex) : new Color(0.55f, 0.55f, 0.55f);
        // A 1.64.0 (Weisung P12-925 K1): basis ist seit dem Bau 1 / Mittel der Stofftextur (FigurBau.Material), die Textur zaehlt
        // also im Mittel 1 (Falten und Naehte bleiben); vorher machte eine dunkle Textur (Schuhe) jede gewaehlte Farbe dunkler
        var f = st.Faktor * faktor;
        m.AlbedoColor = new Color(z.R * f * basis.R, z.G * f * basis.G, z.B * f * basis.B, basis.A);
        return m;
    }

    private static StandardMaterial3D? Ersatz(StandardMaterial3D mat, string oberteil, string haut, string haar, Vector3? haarBezug = null)
    {
        var name = mat.ResourceName;
        if (IstHaut(name))
        {
            var m = (StandardMaterial3D)mat.Duplicate();
            // A 1.65.0 (P12-932 Fix B): Bezug = Median der Haut-Bildpunkte dieser Textur (je Koerper eigene Haut-Textur)
            var koerper = name.Contains("Female", StringComparison.Ordinal) ? "frau" : "mann";
            var f = HautFaktor(Hex(haut), mat.AlbedoTexture is { } hautTex ? HautBezug(koerper, hautTex) : HautMittel(koerper));
            m.AlbedoColor = new Color(f.X, f.Y, f.Z);
            return m;
        }
        if (IstHaar(name))
        {
            var z = Hex(haar);
            var m = (StandardMaterial3D)mat.Duplicate();
            // A 1.65.0 (Weisung P12-940 Punkt 4: Frauenhaar bis 30/255 zu hell, Maennerhaar zu dunkel): Bezug = Median der Bildpunkte,
            // die diese Flaeche der Haar-Textur wirklich benutzt (Frau-Haar liegt auf einer hellen, Mann-Haar auf einer dunklen Stelle
            // der gemeinsamen Textur; bis A 1.64.0 fest das Mittel der ganzen Textur 141/255)
            var b = haarBezug ?? new Vector3(HaarMittel, HaarMittel, HaarMittel);
            m.AlbedoColor = new Color(Math.Min(HautHoechst, z.R / b.X), Math.Min(HautHoechst, z.G / b.Y), Math.Min(HautHoechst, z.B / b.Z));
            return m;
        }
        if (IstAlltagOberteil(name) && mat.AlbedoTexture is { } tex)
        {
            var m = (StandardMaterial3D)mat.Duplicate();
            m.AlbedoTexture = GrauVon(tex);
            var z = Hex(oberteil);
            // A 1.64.0 (Weisung P12-925 K1: was man waehlt, muss man sehen): die Grau-Textur hat das Mittel 200/255, die Farbe gleicht
            // das aus; bis A 1.64.0 machte die Farbe des alten Materials (etwa 0,64) das Oberteil zusaetzlich dunkler
            const float ausgleich = 255f / GrauMittel;
            m.AlbedoColor = new Color(z.R * ausgleich, z.G * ausgleich, z.B * ausgleich);
            return m;
        }
        return null;
    }

    /// <summary>Oberteil der Alltagskleidung (Farbe "oberteil" der Wahl).</summary>
    private static bool IstAlltagOberteil(string name) =>
        name.Contains("_M_Pullover_", StringComparison.Ordinal) || name.Contains("_M_Oberteil_", StringComparison.Ordinal);

    /// <summary>Mittel der Grau-Textur (0..255); Platz nach oben fuer helle Falten.</summary>
    private const float GrauMittel = 200f;

    /// <summary>Textur als Grauwerte, so dass das Mittel 1 ist (Falten und Naehte bleiben, die Farbe kommt vom Oberteil).</summary>
    private static ImageTexture GrauVon(Texture2D tex)
    {
        var pfad = tex.ResourcePath;
        if (Grau.TryGetValue(pfad, out var fertig)) { return fertig; }
        // Kopie: ohne Grafikchip (--headless) gibt GetImage das gespeicherte Bild selbst zurueck, Aendern veraenderte die Textur (A 1.65.0)
        var bild = (Image)tex.GetImage().Duplicate();
        if (bild.IsCompressed()) { bild.Decompress(); }
        bild.Convert(Image.Format.Rgba8);
        // nur die oberste Stufe (sonst passt die Datenlaenge nicht zu Breite mal Hoehe und die Textur bleibt leer)
        if (bild.HasMipmaps()) { bild.ClearMipmaps(); }
        var w = bild.GetWidth();
        var hh = bild.GetHeight();
        var daten = bild.GetData();
        double summe = 0;
        var n = w * hh;
        for (var i = 0; i < n; i++)
        {
            summe += (0.299 * daten[i * 4]) + (0.587 * daten[(i * 4) + 1]) + (0.114 * daten[(i * 4) + 2]);
        }
        var mittel = Math.Max(1.0, summe / n);
        for (var i = 0; i < n; i++)
        {
            var l = (0.299 * daten[i * 4]) + (0.587 * daten[(i * 4) + 1]) + (0.114 * daten[(i * 4) + 2]);
            var v = (byte)Math.Clamp(Math.Round(l / mittel * GrauMittel), 0, 255);
            daten[i * 4] = v;
            daten[(i * 4) + 1] = v;
            daten[(i * 4) + 2] = v;
        }
        var neu = Image.CreateFromData(w, hh, false, Image.Format.Rgba8, daten);
        neu.GenerateMipmaps();
        fertig = ImageTexture.CreateFromImage(neu);
        Grau[pfad] = fertig;
        return fertig;
    }

    // ---------- Bewegung ----------

    /// <summary>Tempo (Modell-Meter je Sekunde) einer Vorwaerts-Bewegung aus dem Fussweg des stehenden Ballens (wie FigurGangDaten).</summary>
    private float BewegungTempo(string name)
    {
        if (_bewegungTempo.TryGetValue(name, out var v)) { return v; }
        var a = FigurBewegungen.Hole(name);
        const int n = 120;
        var pl = new Vector3[n + 1];
        var pr = new Vector3[n + 1];
        for (var i = 0; i <= n; i++)
        {
            _gl.Abtasten(a, a.Length * i / n, _hA);
            _gl.Global(_hA, _g);
            pl[i] = _skelZuModell * _g[_ballL].Origin;
            pr[i] = _skelZuModell * _g[_ballR].Origin;
        }
        float weg = 0f, zeit = 0f;
        foreach (var p in new[] { pl, pr })
        {
            var tief = p.Min(q => q.Y);
            var a0 = -1;
            for (var i = 0; i <= n + 1; i++)
            {
                var steht = i <= n && p[i].Y <= tief + FigurGangDaten.Kontakt;
                if (steht && a0 < 0) { a0 = i; }
                if (!steht && a0 >= 0)
                {
                    var e = i - 1;
                    if (e > a0) { weg += -(p[e] - p[a0]).Dot(_gang.Vorn); zeit += (float)((e - a0) * a.Length / n); }
                    a0 = -1;
                }
            }
        }
        v = zeit > 0f && weg > 0f ? weg / zeit : 0.3f;
        _bewegungTempo[name] = v;
        return v;
    }

    /// <summary>
    /// Ein Bild. <paramref name="ort"/>: Boden unter der Figur (Welt), <paramref name="richtung"/>: Blick in Grad wie
    /// <see cref="StadtSpiel.FigurRichtung"/>, <paramref name="einheiten"/>: Welt-Einheiten je Meter, <paramref name="ms"/>: echtes
    /// Tempo (m/s), <paramref name="haltung"/>: Sitz- oder Liegestelle (Welt) mit Blick (Bogenmass) und Groesse der alten Figur.
    /// </summary>
    public void Takt(float dt, Vector3 ort, float richtung, float einheiten, float ms, FigurTun tun,
        (Vector3 Ort, float Blick, float AlteGroesse)? haltung = null, (float X1, float Z1, float X2, float Z2)? bett = null,
        bool ichSicht = false)
    {
        var skala = _m.Skala * einheiten;
        var spielBlick = Mathf.DegToRad(richtung);
        var neuEnde = !AufEndeUmBallenFuerPruefung.Value && !AufstehenV4FuerPruefung.Value;
        var neu20 = neuEnde && !AufstehenV5FuerPruefung.Value;
        var neu21 = neu20 && !AufstehenV6FuerPruefung.Value;
        _ruheEnde = null;
        // A 1.68.0 Teil 18: bewegt sich die Figur oder legt/setzt sie sich, endet das Aufstehen aus dem Liegen sofort. Nach dem Aufstehen am
        // Boden geht sie von der Aufsteh-Stelle zur Steh-Stelle (Fund Probe-Video v2: Sprung 878 mm in einem Bild); das Tempo steigt und
        // faellt weich (hoechstens AufGangMs, AufGangA), die Fuesse setzen wie im Gehen auf.
        if (_auf > 0 && (ms > 0.05f || tun is not (FigurTun.Stehen or FigurTun.Gehen))) { _auf = 0; _aufGang = null; _aufSteh = null; _aufRest = null; _aufEnde = null; }
        if (_auf > 0 && _aufSteh is { } st)
        {
            // Bett: von der Kante aufstehen an der Stelle der Fuesse, danach zur Steh-Stelle gehen
            _aufStehZeit += dt;
            if (_aufStehZeit >= AufStehS)
            {
                _aufSteh = null;
                // Teil 19: auch ohne Weg zur Steh-Stelle (die Enddrehung um das Becken braucht ihr Gangziel)
                if (neuEnde || new Vector2(ort.X - st.X, ort.Z - st.Z).Length() / einheiten >= 0.05f) { _aufGang = st; _aufGangMs = FigurGang.Anlauf; _aufGangLos = false; _aufMitte = null; _aufOff = null; _aufDreh = null; }
                else { _auf = 0; }
            }
            else { ort = st with { Y = ort.Y }; ms = 0f; tun = FigurTun.Stehen; if (_aufSitz is { } sb) { richtung = Mathf.RadToDeg(sb.Blick); } }
        }
        if (_auf > 0 && _aufRest is { } ar)
        {
            // Teil 19: angehalten; die letzten Zentimeter zur Steh-Stelle gleicht die Figur waehrend des Wechsels ins Stehen (Ruheschritt) aus
            _aufRestZeit += dt;
            var wz = neuEnde && _aufOff is not null ? new Vector3(_aufW.X, ar.Y, _aufW.Y) : ort with { Y = ar.Y };
            if (_aufRestZeit >= AufRestS && neuEnde && _aufOff is { } of0)
            {
                // Teil 19: angehalten; jetzt um das Becken in den Blick des Spiels drehen, das Becken rueckt dabei auf sein Ziel
                _aufRest = null;
                _aufGang = wz with { Y = ort.Y };
                var vs = Dreh(of0, _drehung);
                _aufMitte = (new Vector2(wz.X, wz.Z) - vs, vs, _drehung);
                if (neu20)
                {
                    // Teil 20 (Pruefung aufstehen, Frau am Boden: das Becken trat bei der Enddrehung 16 mm zurueck): die Drehung beginnt am
                    // gemessenen Becken, nicht an seiner Lage aus dem Versatz zu Beginn des Gangs
                    _gl.Global(_h, _g);
                    var hbE = BeckenWelt(neu20);
                    var vsE = new Vector2(wz.X - hbE.X, wz.Z - hbE.Z);
                    _aufMitte = (new Vector2(hbE.X, hbE.Z), vsE, _drehung);
                }
                _aufEnde = (new Vector2(ort.X, ort.Z) - Dreh(of0, spielBlick), Math.Max(Math.Abs(Mathf.Wrap(spielBlick - _drehung, -Mathf.Pi, Mathf.Pi)), 1e-4f));
            }
            else if (_aufRestZeit >= AufRestS) { _auf = 0; _aufRest = null; _aufGang = null; }
            else if (neu20 && _aufRestB is { } rb)
            {
                // Teil 20 (Fund Probe-Video aufstehen5: nach dem Gang schoss das Becken 3-5 cm ueber das Ziel und trat zurueck; im Gehen
                // liegt das Becken 4 cm weiter vorn ueber der Wurzel als im Stehen): das Becken geht weich vom Anhalten zu seinem Ziel, die
                // Wurzel folgt ihm (Lage des Beckens aus dem letzten Bild), so tritt es beim Wechsel ins Stehen nicht zurueck
                _gl.Global(_h, _g);
                var hbR = BeckenWelt(neu20);
                var soll = rb.Von.Lerp(rb.Ziel, Glatt(_aufRestZeit / AufRestS));
                var wo = new Vector2(Knoten.Position.X, Knoten.Position.Z) + (soll - new Vector2(hbR.X, hbR.Z));
                ort = new Vector3(wo.X, ort.Y, wo.Y);
                // die Fuesse setzen gleich auf ihre Stelle am Ende (sonst rutschten sie nach dem Aufsetzen mit der Wurzel mit)
                _ruheEnde = new Transform3D(Knoten.Transform.Basis, new Vector3(wz.X, Knoten.Position.Y, wz.Z));
                ms = 0f;
                tun = FigurTun.Stehen;
                richtung = Mathf.RadToDeg(_aufRestBlick);
            }
            else
            {
                ort = ar.Lerp(wz, Glatt(_aufRestZeit / AufRestS)) with { Y = ort.Y };
                ms = 0f;
                tun = FigurTun.Stehen;
                richtung = Mathf.RadToDeg(_aufRestBlick);
            }
        }
        var drehMitte = false;
        if (_auf > 0 && _aufEnde is not null && _aufGang is { } eg)
        {
            if (Math.Abs(Mathf.Wrap(spielBlick - _drehung, -Mathf.Pi, Mathf.Pi)) < Mathf.DegToRad(0.5f)) { _auf = 0; _aufEnde = null; _aufGang = null; _aufMitte = null; }
            else { drehMitte = true; ort = eg; ms = 0f; tun = FigurTun.Stehen; }
        }
        else if (_auf > 0 && _aufRest is null && _aufGang is { } gh && neuEnde && _aufOff is null && !_aufGangLos && _wechsel < 1f)
        {
            // Teil 19: erst ganz stehen (Wechsel aus dem Sitzen fertig), dann drehen oder gehen (Fund Pruefung aufstehen: beim Drehen im
            // Wechsel kam die Wade der Alltag-Hose in die Bettseite)
            ort = gh;
            ms = 0f;
            tun = FigurTun.Stehen;
            richtung = Mathf.RadToDeg(_drehung);
        }
        else if (_auf > 0 && _aufRest is null && _aufGang is { } gp)
        {
            if (neuEnde && _aufOff is null)
            {
                // Teil 19: Gangziel, von dem aus die Enddrehung um das Becken genau an der Steh-Stelle (ort) endet
                _gl.Global(_h, _g);
                var hb0 = BeckenWelt(neu20);
                var of = Dreh(new Vector2(gp.X - hb0.X, gp.Z - hb0.Z), -_drehung);
                _aufOff = of;
                var z = new Vector2(ort.X, ort.Z);
                var pEnd = z - Dreh(of, spielBlick);
                var w = z;
                for (var i = 0; i < 4; i++)
                {
                    var hw = w - new Vector2(gp.X, gp.Z);
                    var a = hw.Length() / einheiten > 0.02f ? MathF.Atan2(hw.X, hw.Y) : _drehung;
                    w = pEnd + Dreh(of, a);
                }
                _aufW = w;
                if (!_aufGangLos && (z - new Vector2(gp.X, gp.Z)).Length() / einheiten < AufRestM)
                {
                    // Teil 19 (Fund Pruefung aufstehen, Szene bett_vorn): steht die Figur schon an der Steh-Stelle, geht sie nicht erst zum
                    // Gangziel, sondern dreht gleich in den Blick des Spiels; das Becken rueckt dabei gerade auf sein Ziel (von der Kante weg)
                    var vs = new Vector2(gp.X - hb0.X, gp.Z - hb0.Z);
                    _aufMitte = (new Vector2(hb0.X, hb0.Z), vs, _drehung);
                    _aufEnde = (pEnd, Math.Max(Math.Abs(Mathf.Wrap(spielBlick - _drehung, -Mathf.Pi, Mathf.Pi)), 1e-4f));
                }
            }
            if (neuEnde) { ort = new Vector3(_aufW.X, ort.Y, _aufW.Y); }
            var hin = new Vector2(ort.X - gp.X, ort.Z - gp.Z);
            var rest = hin.Length() / einheiten;
            var alt = AufstehenAnFuessenFuerPruefung.Value;
            // Teil 20: anhalten nach dem Weg des Beckens zu seinem Ziel (vor der Enddrehung), nicht der Wurzel (im Gehen liegt das Becken
            // weiter vorn; sonst schoss es ueber das Ziel und trat beim Wechsel ins Stehen zurueck)
            var restB = rest;
            Vector2? beckenJetzt = null, beckenZiel = null;
            if (neu20 && _aufOff is { } ofB && _aufGangLos && _aufEnde is null && rest > 1e-4f)
            {
                _gl.Global(_h, _g);
                var hbG = BeckenWelt(neu20);
                var aG = MathF.Atan2(hin.X, hin.Y);
                beckenJetzt = new Vector2(hbG.X, hbG.Z);
                beckenZiel = new Vector2(ort.X, ort.Z) - Dreh(ofB, aG);
                restB = (beckenZiel.Value - beckenJetzt.Value).Dot(hin / (rest * einheiten)) / einheiten;
            }
            if (_aufEnde is not null) { drehMitte = true; ort = gp; ms = 0f; tun = FigurTun.Stehen; }
            else if (alt && rest < 0.01f) { _auf = 0; _aufGang = null; }
            else if (!alt && ((_aufGangLos && restB < AufRestM && KannStehen) || rest < 0.01f || restB < 0.005f))
            {
                _aufRestB = beckenJetzt is { } bj && beckenZiel is { } bzl ? (bj, bzl) : null;
                // Teil 19 (Fund Pruefung aufstehen: blieb die Figur genau an der Steh-Stelle stehen, mitten im Schritt, hob sich das Becken in
                // einem Bild um 44 mm; das Spiel haelt nur an, wenn die Fuesse nebeneinander sind, FigurGang.Auslauf): anhalten, sobald die
                // Fuesse nebeneinander sind und die Steh-Stelle hoechstens AufRestM entfernt ist (sonst an der Steh-Stelle)
                _aufRest = gp;
                _aufRestZeit = 0f;
                _aufRestBlick = _drehung;
                ort = gp;
                ms = 0f;
                tun = FigurTun.Stehen;
                richtung = Mathf.RadToDeg(_drehung);
            }
            else if (!_aufGangLos && !alt && (_aufDreh is not null
                || Math.Abs(Mathf.Wrap(MathF.Atan2(hin.X, hin.Y) - _drehung, -Mathf.Pi, Mathf.Pi)) > Mathf.DegToRad(AufGangDrehGrad)))
            {
                // Teil 19 (Fund Pruefung aufstehen, Szene bett_nah: der erste Schritt quer zur Blickrichtung setzte den hinteren Fuss in die
                // Bettseite): erst im Stehen zur Steh-Stelle drehen, dann losgehen. Gedreht wird um das Becken (Fund aufstehen4: um die Ballen
                // schwang es 8 cm zur Seite und zurueck), dabei rueckt das Becken AufDrehWegM von der Bettkante weg (Fund Pruefung aufstehen:
                // sonst kam beim Drehen die Wade der Alltag-Hose 12-20 mm in die Bettseite)
                if (_aufDreh is null)
                {
                    _gl.Global(_h, _g);
                    var hb = BeckenWelt(neu20);
                    var vs = new Vector2(gp.X - hb.X, gp.Z - hb.Z);
                    var a = MathF.Atan2(hin.X, hin.Y);
                    _aufMitte = (new Vector2(hb.X, hb.Z), vs, _drehung);
                    var weg = _aufSitz is { } sw ? new Vector2(MathF.Sin(sw.Blick), MathF.Cos(sw.Blick)) * (AufDrehWegM * einheiten) : Vector2.Zero;
                    _aufDreh = (new Vector2(hb.X, hb.Z) + weg, Math.Max(Math.Abs(Mathf.Wrap(a - _drehung, -Mathf.Pi, Mathf.Pi)), 1e-4f), a);
                }
                var ad = _aufDreh.Value;
                ort = gp;
                ms = 0f;
                tun = FigurTun.Stehen;
                richtung = Mathf.RadToDeg(ad.A);
                if (Math.Abs(Mathf.Wrap(ad.A - _drehung, -Mathf.Pi, Mathf.Pi)) < Mathf.DegToRad(0.5f)) { _aufDreh = null; _aufMitte = null; _aufGangLos = true; }
                else { drehMitte = true; }
            }
            else
            {
                _aufGangLos = true;
                // wie das Anhalten im Spiel (FigurGang.Auslauf): nie langsamer als FigurGang.Anlauf, dann stehen
                var v = Math.Max(FigurGang.Anlauf, Math.Min(AufGangMs, Math.Min(MathF.Sqrt(2f * AufGangA * rest), _aufGangMs + (AufGangA * dt))));
                var schritt = Math.Min(rest, v * dt);
                var r = hin.Normalized() * (schritt * einheiten);
                _aufGang = new Vector3(gp.X + r.X, ort.Y, gp.Z + r.Y);
                _aufGangMs = v;
                richtung = Mathf.RadToDeg(MathF.Atan2(hin.X, hin.Y));
                ort = _aufGang.Value;
                ms = v;
                tun = FigurTun.Gehen;
            }
        }
        // Drehung weich nachfuehren (hoechstens 540 Grad je Sekunde), beim ersten Bild sofort; in der Ich-Sicht sofort
        // (P12-902: die ganze Figur dreht mit dem Blick, das Auge bleibt vor dem Gesicht)
        var ziel = Mathf.DegToRad(richtung);
        if (!_gedreht || ichSicht) { _drehung = ziel; _gedreht = true; }
        var diff = Mathf.Wrap(ziel - _drehung, -Mathf.Pi, Mathf.Pi);
        var max = Mathf.DegToRad(540f) * dt;
        var drehVor = _drehung;
        if (drehMitte && neu20)
        {
            // Teil 20: im Stehen nach dem Aufstehen langsam und weich drehen (AufDrehGradS, AufDrehA)
            var a = Mathf.DegToRad(AufDrehA);
            _aufDrehV = Math.Max(Mathf.DegToRad(5f), Math.Min(Mathf.DegToRad(AufDrehGradS), Math.Min(MathF.Sqrt(2f * a * Math.Abs(diff)), _aufDrehV + (a * dt))));
            max = _aufDrehV * dt;
        }
        else { _aufDrehV = 0f; }
        _drehung += Math.Clamp(diff, -max, max);
        if (drehMitte && _aufMitte is { } am)
        {
            // Teil 19: Wurzel um das Becken mitdrehen (Winkel wie (sin r, cos r)); bei der Enddrehung rueckt das Becken mit dem Winkel auf sein Ziel
            var d = _drehung - am.Blick;
            var mitte = am.Mitte;
            if (_aufEnde is { } ae) { mitte = am.Mitte.Lerp(ae.Ziel, Math.Clamp(1f - (Math.Abs(Mathf.Wrap(spielBlick - _drehung, -Mathf.Pi, Mathf.Pi)) / ae.Von), 0f, 1f)); }
            else if (_aufDreh is { } ad2) { mitte = am.Mitte.Lerp(ad2.Ziel, Math.Clamp(1f - (Math.Abs(Mathf.Wrap(ad2.A - _drehung, -Mathf.Pi, Mathf.Pi)) / ad2.Von), 0f, 1f)); }
            var neu = mitte + Dreh(am.Versatz, d);
            ort = new Vector3(neu.X, ort.Y, neu.Y);
            _aufGang = ort;
            if (neu20 && (_aufEnde is not null || _aufDreh is not null))
            {
                // Teil 20: Stelle der Figur nach der Drehung (Becken-Ziel, Wurzel darum gedreht) fuer den Drehschritt der Fuesse
                var (f, mEnd) = _aufEnde is { } ae3 ? (spielBlick, ae3.Ziel) : (_aufDreh!.Value.A, _aufDreh.Value.Ziel);
                var rEnd = mEnd + Dreh(am.Versatz, f - am.Blick);
                var ende = new Transform3D(new Basis(Vector3.Up, f - _vornWinkel).Scaled(new Vector3(skala, skala, skala)), new Vector3(rEnd.X, Knoten.Position.Y, rEnd.Y));
                if (_ds is null)
                {
                    _gl.Global(_h, _g);
                    var weltA = Knoten.Transform * _skelZuModell;
                    _dsAnkerL = weltA * _g[_ballL].Origin;
                    _dsAnkerR = weltA * _g[_ballR].Origin;
                    _dsErster = null;
                    _ds = (ende, 0f, Math.Max(Math.Abs(Mathf.Wrap(f - drehVor, -Mathf.Pi, Mathf.Pi)), 1e-4f));
                }
                var von = _ds.Value.Von;
                _ds = (ende, Math.Clamp(1f - (Math.Abs(Mathf.Wrap(f - _drehung, -Mathf.Pi, Mathf.Pi)) / von), 0f, 1f), von);
            }
            else { _ds = null; }
        }
        else { _ds = null; }
        // A 1.68.0 Teil 17 (Nico 17.12.2026 22:26 MEZ: "Aufstehen aus dem Liegen schoener: zur Seite, Sitzen, Stehen"): Ablauf statt
        // 0,25 s Mischung vom Liegen ins Stehen. Bett: 1 s auf der Matratze aufsetzen (am Boden sitzen, Blick zu den Fuessen), 0,8 s zur
        // Bettkante drehen (Sitzen an der Kante zur Stelle, an der die Figur danach steht), kurz sitzen, dann das Aufstehen aus dem Sitzen
        // (Ruheschritt). Boden (kein Bett): 1 s an der Liegestelle aufsetzen, dann die Bewegung GroundSit_Exit, dann Stehen mit Ruheschritt. Bewegt sich die Figur oder legt sie sich wieder
        // hin, endet der Ablauf sofort. B2AUFSTEHEN=aus = Stand bis Teil 16.
        if (tun == FigurTun.Liegen) { _auf = 0; _aufGang = null; _aufSteh = null; _aufRest = null; _aufEnde = null; _liegeHl = haltung; _liegeBett = bett; }
        else if (_auf == 0 && _art == "liegen" && tun is FigurTun.Stehen or FigurTun.Gehen && ms <= 0.05f && AufstehenAn && _liegeHl is { } lh)
        {
            _auf = 1;
            _aufZeit = 0f;
            _aufWurzel = null;
            _aufGang = null;
            _aufSteh = null;
            _aufRest = null;
            _aufEnde = null;
            _aufGangMs = 0f;
            _grundTief = null;
            _aufKnie = null;
            _aufBlickGrad = Mathf.RadToDeg(lh.Blick);
            // Huefte der liegenden Figur (Welt): dort setzt sie sich auf (Fund Probe-Video: am Boden glitt sie 0,8 m zur Steh-Stelle)
            _gl.Global(_h, _g);
            _aufHuefte = Knoten.Transform * (_skelZuModell * ((_g[_obenL].Origin + _g[_obenR].Origin) / 2f));
            _aufBoden = _liegeBett is null ? ort.Y : lh.Ort.Y - ((Figur.LiegenRuecken + Figur.LiegenUeber) * lh.AlteGroesse);
            if (_liegeBett is { } bt)
            {
                // Sitzstelle: naechster Punkt der Bettkante zur Stelle nach dem Aufstehen, AufKanteM nach innen; Blick nach aussen
                var x = Math.Clamp(ort.X, Math.Min(bt.X1, bt.X2), Math.Max(bt.X1, bt.X2));
                var z = Math.Clamp(ort.Z, Math.Min(bt.Z1, bt.Z2), Math.Max(bt.Z1, bt.Z2));
                var d = new[] { (Math.Abs(x - Math.Min(bt.X1, bt.X2)), new Vector2(Math.Min(bt.X1, bt.X2), z), new Vector2(-1, 0)), (Math.Abs(x - Math.Max(bt.X1, bt.X2)), new Vector2(Math.Max(bt.X1, bt.X2), z), new Vector2(1, 0)),
                    (Math.Abs(z - Math.Min(bt.Z1, bt.Z2)), new Vector2(x, Math.Min(bt.Z1, bt.Z2)), new Vector2(0, -1)), (Math.Abs(z - Math.Max(bt.Z1, bt.Z2)), new Vector2(x, Math.Max(bt.Z1, bt.Z2)), new Vector2(0, 1)) }
                    .OrderBy(q => q.Item1).First();
                var kante = d.Item2;
                if (AufstehenV3)
                {
                    // Teil 18: an der Kante zur Steh-Stelle, aber auf Hoehe der Huefte der liegenden Figur (kurzer Weg im Sitzen; den Rest zur
                    // Steh-Stelle geht sie nach dem Aufstehen), mit AufEckeM Abstand von den Ecken
                    var rand = AufEckeM * einheiten;
                    float An(float w, float a, float b) => Math.Clamp(w, Math.Min(a, b) + rand, Math.Max(Math.Min(a, b) + rand, Math.Max(a, b) - rand));
                    kante = d.Item3.X != 0f ? new Vector2(kante.X, An(_aufHuefte.Z, bt.Z1, bt.Z2)) : new Vector2(An(_aufHuefte.X, bt.X1, bt.X2), kante.Y);
                }
                var sitz = kante - (d.Item3 * (AufKanteM * einheiten));
                var matratze = lh.Ort.Y - ((Figur.LiegenRuecken + Figur.LiegenUeber) * lh.AlteGroesse);
                _aufSitz = (new Vector3(sitz.X, matratze - ((Figur.SitzUnten + Figur.SitzSpalt) * lh.AlteGroesse), sitz.Y), MathF.Atan2(d.Item3.X, d.Item3.Y), lh.AlteGroesse);
                // Teil 18: Huefte der Sitzhaltung (HaltungLage: SitzHuefteM vor der Sitzstelle), dorthin rueckt die Figur im Sitzen am Boden
                _aufKante = sitz + (d.Item3 * (SitzHuefteM * einheiten));
            }
            else
            {
                // am Boden: sitzen mit Blick zu den Fuessen (gegen die Laengsachse der liegenden Figur)
                _aufSitz = null;
            }
        }
        string? aufArt = null;
        if (_auf > 0 && _aufGang is null && _aufSteh is null)
        {
            _aufZeit += dt;
            if (_aufSitz is { } sz && AufstehenV3)
            {
                // Teil 18 (Fund Probe-Video v2: im Sitzen an der Kante rutschte die Figur 36 cm zur Kante, Schuhe bis 318 mm durch die
                // Matratze): aufsetzen, im Sitzen auf der Matratze zur Kante drehen (Beine waagrecht ueber der Matratze), zur Kante ruecken
                // (Beine ragen waagrecht ueber die Kante), erst dann ins Sitzen an der Kante (die Unterschenkel fallen ausserhalb des Betts)
                var t1 = AufSitzS;
                var t2 = t1 + AufDrehS;
                var t3 = t2 + AufRueckS;
                var von = Mathf.DegToRad(_aufBlickGrad);
                if (_aufZeit < t1) { aufArt = "GroundSit_Idle_Loop"; _drehung = von; }
                else if (_aufZeit < t2) { aufArt = "GroundSit_Idle_Loop"; _drehung = von + (Mathf.Wrap(sz.Blick - von, -Mathf.Pi, Mathf.Pi) * Glatt((_aufZeit - t1) / AufDrehS)); }
                else if (_aufZeit < t3) { aufArt = "GroundSit_Idle_Loop"; _drehung = sz.Blick; }
                else if (_aufZeit < t3 + AufKanteS + AufHaltS) { tun = FigurTun.Sitzen; haltung = sz; aufArt = "Sitting_Idle_Loop"; _drehung = sz.Blick; }
                else
                {
                    // Mitte der Ballen und Fussknochen der Sitzhaltung
                    _gl.Global(_h, _g);
                    var welt = Knoten.Transform * _skelZuModell;
                    var fuss = (welt * _g[_ballL].Origin + welt * _g[_ballR].Origin + welt * _g[_fussL].Origin + welt * _g[_fussR].Origin) / 4f;
                    // Teil 19: auf der Strecke Sitz-Wurzel -> Fuesse moeglichst nah an der Steh-Stelle (AufstehStelle)
                    var stelle = AufstehenAnFuessenFuerPruefung.Value ? new Vector2(fuss.X, fuss.Z)
                        : AufstehStelle(new Vector2(Knoten.Position.X, Knoten.Position.Z), new Vector2(fuss.X, fuss.Z), new Vector2(ort.X, ort.Z), sz, einheiten);
                    _aufSteh = new Vector3(stelle.X, ort.Y, stelle.Y);
                    _aufStehZeit = 0f;
                    ort = _aufSteh.Value;
                    _drehung = sz.Blick;
                }
            }
            else if (_aufSitz is { } sz2)
            {
                // Bett (Fund Probe-Video: beim direkten Drehen zur Kante schwangen die Unterschenkel bis 23 cm durch die Matratze): erst auf
                // der Matratze aufsetzen (am Boden sitzen, Knie oben), dann zur Kante drehen und die Beine ueber die Kante ins Sitzen
                if (_aufZeit < AufSitzS) { aufArt = "GroundSit_Idle_Loop"; _drehung = Mathf.DegToRad(_aufBlickGrad); }
                else if (_aufZeit < AufSitzS + AufDrehS + AufHaltS) { tun = FigurTun.Sitzen; haltung = sz2; aufArt = "Sitting_Idle_Loop"; _drehung = sz2.Blick; }
                else { _auf = 0; }
            }
            else
            {
                var exit = FigurBewegungen.Hole("GroundSit_Exit").Length;
                if (_aufZeit < AufSitzS + AufHaltS) { aufArt = "GroundSit_Idle_Loop"; _drehung = Mathf.DegToRad(_aufBlickGrad); }
                else if (_aufZeit < AufSitzS + AufHaltS + exit) { aufArt = "GroundSit_Exit"; _drehung = Mathf.DegToRad(_aufBlickGrad); }
                else if (AufstehenV3 && _aufWurzel is { } aw && (neuEnde || new Vector2(ort.X - aw.X, ort.Z - aw.Y).Length() / einheiten >= 0.05f))
                {
                    // Teil 18: ab hier zur Steh-Stelle gehen (erstes Bild hier, die weiteren oben)
                    _aufGang = new Vector3(aw.X, ort.Y, aw.Y);
                    _aufOff = null;
                    _aufMitte = null;
                    _aufDreh = null;
                    _aufGangMs = FigurGang.Anlauf;
                    // Teil 21 (Fund Probe-Video aufstehen6, Boden: vor dem Gang drehte die Figur in 0,2 s um 135 Grad, bis 596 Grad/s, die
                    // Fuesse sprangen 15-30 cm je Bild): erst im Stehen mit Schritten zur Steh-Stelle drehen (wie vom Bett, _aufDreh), dann gehen
                    _aufGangLos = !neu21;
                    ort = _aufGang.Value;
                    (ms, tun) = neu21 ? (0f, FigurTun.Stehen) : (FigurGang.Anlauf, FigurTun.Gehen);
                    if (neu21) { richtung = Mathf.RadToDeg(_drehung); }
                }
                else { _auf = 0; }
            }
        }
        var gehend = tun is FigurTun.Stehen or FigurTun.Gehen && ms > 0.05f;
        var art = aufArt ?? tun switch
        {
            FigurTun.Stehen or FigurTun.Gehen => gehend ? "gang" : "Idle_Loop",
            FigurTun.Ducken => ms > 0.05f ? "Crouch_Fwd_Loop" : "Crouch_Idle_Loop",
            FigurTun.Kriechen => ms > 0.05f ? "Crawl_Fwd_Loop" : "Crawl_Idle_Loop",
            FigurTun.Sitzen => "Sitting_Idle_Loop",
            _ => "liegen",
        };
        if (art != _art)
        {
            // Uebergang: die letzte Haltung in 0,25 s in die neue mischen; aus dem Gehen ins Stehen 0,6 s mit Ruheschritt
            _von.Von(_h);
            _vonGang = _art == "gang";
            // Hoehe und Lage der alten Haltung (Wechsel ins/aus dem Sitzen und Liegen: ganze Lage; sonst nur die Hoehe), sonst springt
            // die Figur beim ersten Bild auf die Hoehe der neuen Haltung, waehrend die Beine noch in der alten stehen (Schuhe im Boden)
            _hebungVon = _hebungZuletzt;
            _vonLiegen = _art == "liegen";
            _handHeben = null;
            _handSchwenk = null;
            _handSchleife = null;
            _fingerKruemmen = null;
            _bodenVon = Knoten.Transform.Origin.Y + (Knoten.Transform.Basis.Y.Length() * TiefsterPunkt(_h));
            _lageVon = _art != "" && (art is "Sitting_Idle_Loop" or "liegen" || _art is "Sitting_Idle_Loop" or "liegen") ? Knoten.Transform : null;
            _wechsel = _art == "" ? 1f : 0f;
            _wechselDauer = 0.25f;
            _ruheSchritt = false;
            _liegeTief = null;
            if (art == "gang" && _art != "gang")
            {
                _bremst = false;
                _msLetzt = ms;
                _mischung = MischungZu(ms);
                _phase = _art == "" ? 0f : PassendePhase();
                _wechselDauer = 0.4f;
                _anlaufRest = _art == "" ? 0f : AnlaufZeit;
                if (_art != "")
                {
                    // die Ballen halten ab dem letzten Bild der alten Haltung (kein Sprung beim ersten Gang-Bild)
                    _gl.Global(_h, _g);
                    var welt = Knoten.Transform * _skelZuModell;
                    foreach (var (f, b, links) in new[] { (_links, _ballL, true), (_rechts, _ballR, false) })
                    {
                        // nur ein Fuss, der in der gewaehlten Phase laut Bewegung steht (ein schwingender bliebe sonst am Boden
                        // haengen und spraenge nach 25 cm, Fund Frau/Waldlaeufer)
                        if (!_gang.Steht(links, _phase, _mischung) && !Rueckwaerts(links)) { f.Haelt = false; continue; }
                        f.Haelt = true;
                        f.Anker = welt * _g[b].Origin;
                        f.Drehung = _drehung;
                    }
                }
            }
            // A 1.66.0 Teil 15 (Pruefung Rutschen): auch aus dem Hocken und Sitzen setzen die Fuesse beim Aufstehen nacheinander um
            // (bisher rutschte ein Fuss 37 cm (Hocken) bzw. 55 cm (Sitzen) flach ueber den Boden in die Ruhehaltung)
            if (art == "Idle_Loop" && (_vonGang || (!FigurUebergangPruefung.AlteUebergaengeFuerPruefung.Value && _art is "Crouch_Idle_Loop" or "Crouch_Fwd_Loop" or "Sitting_Idle_Loop" or "GroundSit_Exit")))
            {
                _gl.Global(_h, _g);
                var welt = Knoten.Transform * _skelZuModell;
                _ankerL = welt * _g[_ballL].Origin;
                _ankerR = welt * _g[_ballR].Origin;
                _ruheSchritt = true;
                _ruheErster = null;
                _wechselDauer = 0.6f;
            }
            if (art != "gang") { _zeit = ZeitVersatz; }
            if (_auf > 0 && _art == "liegen") { _wechselDauer = AufSitzS; }
            if (_auf > 0 && _art == "GroundSit_Idle_Loop" && art == "Sitting_Idle_Loop") { _wechselDauer = AufstehenV3 ? AufKanteS : AufDrehS; }
            if (art == "GroundSit_Exit") { _zeit = 0f; }
            _art = art;
        }
        _wechsel = Math.Min(1f, _wechsel + (dt / _wechselDauer));
        float hebung;
        if (art == "gang")
        {
            hebung = GangSchritt(dt, ms);
        }
        else if (art == "liegen")
        {
            _gl.Abtasten(FigurBewegungen.Hole("Idle_Loop"), 0, _hB);
            // P12-873 Fund 3: die Ruhehaltung steht mit einem Fuss 43 cm hinter dem anderen; liegend hob sich dadurch ein Bein.
            // Beim Liegen sind die Beine gerade (Ruhelage des Skeletts), Oberkoerper und Arme bleiben aus der Ruhehaltung.
            foreach (var k in new[] { _obenL, _knieL, _fussL, _ballL, _obenR, _knieR, _fussR, _ballR }) { _gl.Ruhe(_hB, k); }
            hebung = 0f;
        }
        else
        {
            var a = FigurBewegungen.Hole(art);
            var tempo = ms > 0.05f && art.Contains("_Fwd_", StringComparison.Ordinal) ? ms / _m.Skala / BewegungTempo(art) : 1f;
            _zeit = art == "GroundSit_Exit" ? Math.Min(_zeit + dt, a.Length - 1e-3f) : (_zeit + (dt * tempo)) % a.Length;
            _gl.Abtasten(a, _zeit, _hB);
            hebung = FigurFusshoehe.Bei(FigurModell.Tabelle().Fuss[_m.Koerper][art], _zeit);
            if (art == "Sitting_Idle_Loop")
            {
                // A 1.68.0 Teil 18 (Fund Pruefbilder 4 haende3: Zeige- und Mittelfinger standen wie eine Kralle in der Luft): die Finger der
                // Sitz-Bewegung sind gekruemmt; im Sitzen wie im entspannten Stehen offen (FingerOffen der Ruhelage), die Hand liegt flach auf
                if (!FigurHandSitz.AusFuerPruefung.Value && !FigurHandSitz.KralleFuerPruefung.Value) { FingerOeffnen(_hB); }
                HaendeUeberKleidung(_hB);
            }
            // Teil 18: an der Bettkante reichen lange Beine unter den Boden (Mann 31 mm bei 45 cm Matratze): Unterschenkel nach vorn strecken
            if (art == "Sitting_Idle_Loop" && _auf > 0 && _aufKnie is > 0f and var kw) { KnieStrecken(_hB, kw); }
            if (art == "Idle_Loop")
            {
                // P12-882 F1 = a: entspannt stehen; die Sohle bleibt auf der Hoehe der Ruhehaltung (die geraden Beine heben das Becken)
                var vorher = TiefsterPunkt(_hB);
                Entspannt(_hB);
                hebung += vorher - TiefsterPunkt(_hB);
            }
        }
        // A 1.68.0 Teil 22 (Sammelliste 588): die Fusshoehe stellt den Ballen-Knochen wie beim Original ohne Schuh; die Schuhsohle lag
        // darunter (Mann Alltag 12 mm, Hosenanzug 10 mm im Boden). Die Figur steht um die Dicke der Sohle hoeher.
        if (art != "liegen" && !SohleAltFuerPruefung.Value) { hebung += SohleZugabe(); }
        FigurGelenke.Mischen(_von, _hB, Glatt(_wechsel), _h);
        var hebungZiel = hebung;
        var alteUebergaenge = FigurUebergangPruefung.AlteUebergaengeFuerPruefung.Value;
        // A 1.68.0 Teil 22 (Nico 18.12.2026 11:58 MEZ, Anhalten aus dem Rennen: "das Knie drueckt nach vorne durch"): aus dem Gehen sprang
        // das Becken im ersten Bild des Stehens um bis 22 mm auf die Hoehe der Ruhehaltung, das Standbein streckte sich in einem Bild durch
        // (Knie 27 -> 3 Grad); jetzt geht auch aus dem Gehen die Hoehe weich in die Ruhehaltung ueber
        if (_wechsel < 1f && art != "gang" && (!_vonGang || !HebungSprungAltFuerPruefung.Value) && !alteUebergaenge) { hebung = Mathf.Lerp(_hebungVon, hebung, Glatt(_wechsel)); }
        _ruheHoehe = _vonGang && art != "gang" ? (hebungZiel - hebung) * skala : 0f;
        _hebungZuletzt = hebung;
        // Lage der Figur
        var basis = new Basis(Vector3.Up, _drehung - _vornWinkel).Scaled(new Vector3(skala, skala, skala));
        var lage = ort + new Vector3(0, hebung * skala, 0);
        if (haltung is { } hl && tun is FigurTun.Sitzen or FigurTun.Liegen)
        {
            (basis, lage) = HaltungLage(hl, skala, tun == FigurTun.Liegen, einheiten, bett);
            if (_auf > 0 && AufstehenV3 && tun == FigurTun.Sitzen && _aufKnie is null)
            {
                // Teil 18: einmal je Aufstehen messen, wie weit Schuhe und Haut der Sitzhaltung unter dem Boden (ort) liegen, und daraus den
                // Winkel, um den die Unterschenkel nach vorn gehen (Hebung = Knie bis tiefster Punkt mal (1 - cos)), hoechstens 50 Grad
                // Hoehe der fertigen Sitzhaltung wie HaltungLage, aber aus der Zielhaltung _hB (die gemischte Haltung _h ist im ersten Bild
                // noch die Haltung am Boden)
                var tief = GrundTiefe();
                _gl.Global(_hB, _g);
                var knieY = Math.Min((_skelZuModell * _g[_knieL].Origin).Y, (_skelZuModell * _g[_knieR].Origin).Y);
                var huefteY = (_skelZuModell * ((_g[_obenL].Origin + _g[_obenR].Origin) / 2f)).Y;
                var knieMitte = (_skelZuModell * ((_g[_knieL].Origin + _g[_knieR].Origin) / 2f)).Y;
                var gesaess = Math.Min(huefteY, knieMitte) - (0.05f * _m.DateiHoehe);
                var sitzY = hl.Ort.Y + ((Figur.SitzUnten + Figur.SitzSpalt) * hl.AlteGroesse) - (gesaess * skala);
                var fehlt = ort.Y - (sitzY + (skala * tief));
                var lang = skala * (knieY - tief);
                _aufKnie = fehlt > 0f && lang > 1e-4f ? MathF.Acos(Math.Clamp(1f - (fehlt / lang), MathF.Cos(Mathf.DegToRad(50f)), 1f)) : 0f;
                if (System.Environment.GetEnvironmentVariable("B2AUFSTEHENDIAG") == "1") { GD.Print($"AUFKNIE fehlt {fehlt:0.000} lang {lang:0.000} winkel {Mathf.RadToDeg(_aufKnie.Value):0.0}"); }
            }
        }
        else if (_auf > 0 && AufstehenV3 && art is "GroundSit_Idle_Loop" or "GroundSit_Exit")
        {
            // Teil 18: im Sitzen am Boden bleibt die Huefte an ihrer Stelle (ueber der Huefte der liegenden Figur, im Bett beim Ruecken
            // weich zur Huefte der Sitzhaltung an der Kante); der tiefste Punkt von Haut und Kleidung liegt genau auf Boden bzw. Matratze
            // (Fund v2: Schuhe bis 27 mm im Boden). Beim GroundSit_Exit bleibt die Wurzel stehen, die Hoehe geht weich in die des Stehens.
            _grundTief ??= GrundTiefe();
            var sitzY = _aufBoden - (_grundTief.Value * skala);
            if (art == "GroundSit_Idle_Loop" || _aufWurzel is null)
            {
                var hz = new Vector2(_aufHuefte.X, _aufHuefte.Z);
                if (_aufSitz is not null) { hz = hz.Lerp(_aufKante, Glatt(Math.Clamp((_aufZeit - AufSitzS - AufDrehS) / AufRueckS, 0f, 1f))); }
                _gl.Global(_hB, _g);
                var off = basis * (_skelZuModell * ((_g[_obenL].Origin + _g[_obenR].Origin) / 2f));
                _aufWurzel = new Vector2(hz.X - off.X, hz.Y - off.Z);
                lage = new Vector3(_aufWurzel.Value.X, sitzY, _aufWurzel.Value.Y);
            }
            else
            {
                var w = Glatt(Math.Clamp((float)(_zeit / FigurBewegungen.Hole("GroundSit_Exit").Length), 0f, 1f));
                lage = new Vector3(_aufWurzel.Value.X, Mathf.Lerp(sitzY, _aufBoden + (hebung * skala), w), _aufWurzel.Value.Y);
            }
        }
        else if (_auf > 0 && art is "GroundSit_Idle_Loop" or "GroundSit_Exit")
        {
            // Wurzel einmal so, dass die Huefte der Sitzhaltung ueber der Huefte der liegenden Figur steht (bleibt fuer GroundSit_Exit)
            if (_aufWurzel is null)
            {
                _gl.Global(_hB, _g);
                var off = basis * (_skelZuModell * ((_g[_obenL].Origin + _g[_obenR].Origin) / 2f));
                _aufWurzel = new Vector2(_aufHuefte.X - off.X, _aufHuefte.Z - off.Z);
            }
            lage = new Vector3(_aufWurzel.Value.X, _aufBoden + (hebung * skala), _aufWurzel.Value.Y);
        }
        Knoten.Transform = _lageVon is { } lv && _wechsel < 1f && !alteUebergaenge
            ? lv.InterpolateWith(new Transform3D(basis, lage), Glatt(_wechsel))
            : new Transform3D(basis, lage);
        if (_wechsel < 1f && art is not ("gang" or "liegen") && _art != "" && !_vonGang && !_vonLiegen && !alteUebergaenge)
        {
            // A 1.65.0 Teil 10 (Fund Schuhe beim Hocken/Sitzen): waehrend des Wechsels liegt der tiefste Fusspunkt nie unter dem Boden
            // der alten und der neuen Haltung (das Mischen der Gelenke allein senkte die Fuesse beim Aufstehen bis 12 cm in den Boden)
            var sitztLage = haltung is not null && tun is FigurTun.Sitzen or FigurTun.Liegen;
            var zu = lage.Y + (sitztLage ? 0f : (hebungZiel - hebung) * skala) + (skala * TiefsterPunkt(_hB));
            var jetzt = Knoten.Transform.Origin.Y + (Knoten.Transform.Basis.Y.Length() * TiefsterPunkt(_h));
            var boden = Math.Min(_bodenVon, zu);
            if (jetzt < boden) { Knoten.Transform = Knoten.Transform with { Origin = Knoten.Transform.Origin + new Vector3(0f, boden - jetzt, 0f) }; }
        }
        if (_ds is not null)
        {
            DrehSchritt(einheiten);
        }
        else if (_ruheSchritt && _wechsel < 1f)
        {
            RuheSchritt(einheiten);
        }
        else if (art == "gang" || (_vonGang && _wechsel < 1f))
        {
            FussHalt(dt, skala, ort.Y, einheiten, art == "gang");
        }
        else
        {
            _links.Haelt = _rechts.Haelt = false;
            HaltVerschub = 0f;
        }
        if (!SohleAltFuerPruefung.Value && tun is not (FigurTun.Sitzen or FigurTun.Liegen) && art is not ("liegen" or "Sitting_Idle_Loop")
            && !art.StartsWith("GroundSit", StringComparison.Ordinal))
        {
            SohleUeberBoden(ort.Y, dt);
        }
        else { ZehGrad[0] = ZehGrad[1] = 0f; }
        if (ichSicht != _ichZuletzt)
        {
            // P12-902: Haar und Kopfbedeckung (Kapuze, Hut) zeichnet die Ich-Sicht nicht (auch nicht ihre Teile auf den Schultern)
            _ichZuletzt = ichSicht;
            foreach (var mi in _m.Haar.Concat(_m.Kopfbedeckung)) { mi.Visible = !ichSicht; }
        }
        if (ichSicht)
        {
            // P12-902 Punkt 1: Auge vor dem Gesicht dieser Haltung; danach Hals und Kopf (mit Haar, Kapuze, Augen) auf einen Punkt
            // am Halsansatz ziehen, nur fuer die Knochen des Bilds (die Haltung _h bleibt fuer das naechste Bild unveraendert): von innen sieht
            // man so nie Haare, Kopf oder Kapuze der eigenen Figur, auch nicht beim Blick steil nach unten
            Auge = AugeWelt();
            // A 1.64.0 (Weisung P12-913 Punkt 1, Nico): Schalter „Kamera wackelt in der Ich-Sicht beim Laufen“ aus = das Auge steht
            // ruhig auf der Hoehe der Ruhehaltung dieser Art (Stehen/Gehen, Ducken, Kriechen) ueber dem Boden der Figur
            if (Ichwackeln.Ruhig && RuheArt(tun) is { } ruheArt)
            {
                var zielAuge = RuheAuge(ruheArt);
                _augeRuhig = _augeRuhig is { } alt && dt > 0f ? alt.Lerp(zielAuge, 1f - MathF.Exp(-dt / RuhigNachlauf)) : zielAuge;
                var eltern = Knoten.GlobalTransform * Knoten.Transform.AffineInverse();
                Auge = eltern * (ort + (basis * _augeRuhig.Value));
            }
            else
            {
                _augeRuhig = null;
            }
            var s = _h.S[_halsK];
            _h.S[_halsK] = s * KopfIchSkala;
            _gl.Anwenden(_h);
            _h.S[_halsK] = s;
        }
        else
        {
            Auge = null;
            _gl.Anwenden(_h);
        }
    }

    /// <summary>Ballen links und rechts in Welt-Einheiten in der zuletzt gesetzten Haltung (Gleit-Pruefung).</summary>
    public (Vector3 L, Vector3 R) BallenWelt()
    {
        _gl.Global(_h, _g);
        var welt = Knoten.GlobalTransform * _skelZuModell;
        return (welt * _g[_ballL].Origin, welt * _g[_ballR].Origin);
    }

    /// <summary>Mischung Gehen (0) bis Joggen (1) und Phase des letzten Bilds (Gleit-Pruefung).</summary>
    public (float Mischung, float Phase, string Art) Stand => (_mischung, _phase, _art);

    private static float Glatt(float w) => w * w * (3f - (2f * w));

    /// <summary>Gehen/Joggen: Mischung nach dem Tempo, Phase so, dass der stehende Ballen genau den Weg zuruecklegt.</summary>
    private float GangSchritt(float dt, float ms)
    {
        var g = _gang;
        // Mischung folgt dem Tempo, hoechstens 2 je Sekunde (kein Ruck beim Umschalten; 0 Gehen, 1 Joggen, 2 Rennen)
        var soll = MischungZu(ms);
        var dm = 2f * dt;
        _mischung = Math.Clamp(soll, _mischung - dm, _mischung + dm);
        var m = _mischung;
        var weg = ms * dt / _m.Skala;
        var nominal = weg / Math.Max(1e-4f, g.WegBei(m));
        var schritt = nominal;
        // Standfuss: der tiefere stehende Ballen
        bool? stand = null;
        var sl = g.Steht(true, _phase, m);
        var sr = g.Steht(false, _phase, m);
        if (sl && sr) { stand = g.Ballen(true, _phase, m).Y <= g.Ballen(false, _phase, m).Y; }
        else if (sl) { stand = true; }
        else if (sr) { stand = false; }
        if (stand is { } links && weg > 0f)
        {
            const float eps = 0.002f;
            var f0 = g.Ballen(links, _phase, m).Dot(g.Vorn);
            var steigung = (g.Ballen(links, _phase + eps, m).Dot(g.Vorn) - f0) / eps;
            if (steigung < -1e-3f)
            {
                schritt = Math.Clamp(-weg / steigung, 0.5f * nominal, 2f * nominal);
                // einmal nachbessern
                var f1 = g.Ballen(links, _phase + schritt, m).Dot(g.Vorn);
                var fehler = (f1 - f0) + weg;
                schritt = Math.Clamp(schritt - (fehler / steigung), 0.5f * nominal, 2f * nominal);
            }
        }
        // Teil 22: bremst die Figur (Auslauf)? Mischung beim Beginn merken (KannStehen)
        var bremstJetzt = ms < _msLetzt - 1e-4f || (_bremst && ms <= _msLetzt + 1e-4f);
        if (bremstJetzt && !_bremst) { _bremsMischung = _mischung; }
        _bremst = bremstJetzt;
        _msLetzt = ms;
        _phase = (_phase + schritt) % 1f;
        g.Abtasten(_gl, m, _phase, _hA, _hB, _hB);
        // Fusshoehe (P12-851 a) gemischt, in der Mischung zusaetzlich so hoch, dass kein Ballen tiefer als im Gehen steht
        var (ai, af) = FigurGangDaten.Abschnitt(m);
        var hoehe = (FigurFusshoehe.Bei(_fussFolge[ai], g.Zeit(g.Folge[ai], g.Vorn0[ai], _phase)) * (1f - af))
            + (FigurFusshoehe.Bei(_fussFolge[ai + 1], g.Zeit(g.Folge[ai + 1], g.Vorn0[ai + 1], _phase)) * af);
        if (af > 0.001f && af < 0.999f)
        {
            var tief = Math.Min(g.Ballen(true, _phase, m).Y, g.Ballen(false, _phase, m).Y);
            hoehe += Math.Max(0f, g.BallRuhe - tief);
        }
        return hoehe;
    }

    /// <summary>
    /// Fuss-Halt (B2P-31 F2 = a): solange ein Ballen steht (hoechstens 2 cm ueber dem Boden, loslassen ab 3 cm), bleibt er an der
    /// Stelle, an der er aufgesetzt hat (Zwei-Knochen-Halt); hebt er ab, laeuft der Rest in 0,1 s aus. Bei einer Drehung ueber
    /// 25 Grad setzt er neu auf. <paramref name="neu"/> = false: nur bestehende Halte weiterfuehren (Uebergang ins Stehen).
    /// </summary>
    /// <summary>Hebt der Fuss-Halt einen Fuss hoeher als so (m) ueber seine Stelle (Bein zu kurz), loest er sich.</summary>
    public const float HaltHoch = 0.03f;

    /// <summary>Teil 21: bis zu diesem Abstand (m) setzt ein zu weit gehaltener Fuss nach; darueber hat der Kern die Figur versetzt.</summary>
    public const float NachsetzenMaxM = 0.6f;

    /// <summary>Nachsetzen nach dem Loesen (Teil 15): Dauer (s) und hoechste Hebung (m).</summary>
    public const float NachsetzenZeit = 0.2f, NachsetzenHub = 0.04f;

    /// <summary>Teil 22: ab so viel (m) Zug am gehaltenen Fuss setzt er im ersten Schritt nach.</summary>
    private const float AnlaufLosM = 0.02f;

    /// <summary>Hoehe des tieferen Ballens ueber dem Boden (m) im ersten Bild der Ruhehaltung, wie im Takt gehoben (Teil 15).</summary>
    private float? _ballBoden;

    private float BallStand()
    {
        var h = _gl.Neu();
        var g = new Transform3D[_gl.Anzahl];
        _gl.Abtasten(FigurBewegungen.Hole("Idle_Loop"), 0f, h);
        var hebung = FigurFusshoehe.Bei(FigurModell.Tabelle().Fuss[_m.Koerper]["Idle_Loop"], 0f);
        var vorher = TiefsterPunkt(h);
        Entspannt(h);
        hebung += vorher - TiefsterPunkt(h);
        _gl.Global(h, g);
        var ball = Math.Min((_skelZuModell * g[_ballL].Origin).Y, (_skelZuModell * g[_ballR].Origin).Y);
        // Teil 23 (Sammelliste 588): die Figur steht um die Sohlen-Zugabe hoeher, der Ballen im Stand also auch
        return Math.Max(0f, (ball + hebung + SohleZugabeHalt()) * _m.Skala);
    }

    /// <summary>Teil 23 (Sammelliste 588): Sohlen-Zugabe (Datei-Einheiten), um die Ballen- und Fersen-Halt ihre Hoehen ueber dem Boden
    /// verschieben, damit sie wie bis Teil 22 greifen (sonst setzte die Ferse der Frau beim Losgehen 1 Bild frueher auf, Rutschen 2,7 cm).</summary>
    private float SohleZugabeHalt() => SohleAltFuerPruefung.Value ? 0f : SohleZugabe();

    private void FussHalt(float dt, float skala, float boden, float einheiten, bool neu)
    {
        _anlaufRest = Math.Max(0f, _anlaufRest - dt);
        _gl.Global(_h, _g);
        var welt = Knoten.Transform * _skelZuModell;
        var inv = welt.Basis.Inverse();
        HaltVerschub = 0f;
        _ballBoden ??= BallStand();
        if (_sohle is null && neu && !FersenHaltAusFuerPruefung.Value) { SohleZugabe(); }
        foreach (var links in new[] { true, false })
        {
            var f = links ? _links : _rechts;
            var ball = welt * _g[links ? _ballL : _ballR].Origin;
            // A 1.66.0 Teil 15 (Nico 17.12.2026 21:28 MEZ, Beine glitschen beim Anhalten aus dem Rennen): "ueber dem Boden" zaehlt ab der
            // Hoehe des Ballens im Stand (BallStand, rund 1,7 cm), nicht ab der Sohle; bisher griff der
            // Halt nach dem Loesen erst wieder bei 0,3 cm ueber der Standhoehe, der Fuss schliff 2 cm hoch bis 20 cm ueber den Boden
            var ueber = ((ball.Y - boden) / einheiten) - _ballBoden.Value;
            // nach dem Loesen (HaltHoch) erst wieder halten, wenn der Rest ausgelaufen ist (sonst spraenge der Fuss zurueck)
            var steht = f.Haelt ? ueber <= 0.03f : neu && ueber <= 0.02f && (f.RestZeit <= 0f || FigurUebergangPruefung.AlteUebergaengeFuerPruefung.Value);
            // Teil 22 (Sammelliste 599): im ersten Schritt keinen Fuss neu halten, den die Bewegung schwingen laesst (im langsamen Anlaufen
            // bleibt er unter 2 cm hoch, der Halt hielte ihn fest, bis er 25 cm hinter dem Bein laege)
            // (nicht beim Weggehen nach dem Aufstehen: dort gilt das eigene Nachsetzen von Teil 21, Pruefung aufstehen)
            var anlauf = _anlaufRest > 0f && neu && _auf <= 0 && !FigurUebergangPruefung.AlteUebergaengeFuerPruefung.Value;
            if (anlauf && !f.Haelt && !_gang.Steht(links, _phase, _mischung) && !Rueckwaerts(links)) { steht = false; }
            // A 1.68.0 Teil 22 (Nico 18.12.2026 11:03 MEZ, Rock-Video 0:10-0:22: "das normale Gehen ruckelt, wie ein Stottern, die Beine
            // glitschen"): der Halt griff erst, wenn der Ballen am Boden war; beim Aufsetzen setzt aber die Ferse zuerst auf und rutschte bis
            // dahin 0,1 s mit 1,2-1,7 m/s ueber den Boden (10-15 cm), dann stand der Fuss ruckartig still. Jetzt haelt der Punkt der Sohle, der
            // zuerst aufsetzt, seine Stelle, bis der Ballen-Halt uebernimmt (dieser beginnt genau an der gehaltenen Stelle).
            // (Punkt 2: nur im Gehen; im Joggen und Rennen (Mischung ab 1) setzt der Fuss laut Bewegung mit bis 7 m/s auf, der Fersen-Halt
            // sammelte bis 22 cm Versatz, der Ballen-Halt setzte dann neu auf und der Fuss sprang 30 cm, Pruefung uebergang anhalten_zeit8)
            var fersePunkte = !FersenHaltAusFuerPruefung.Value && neu && _mischung < 1f && _sohle is { } so ? so[links ? 0 : 1] : null;
            var ferseVerschub = Vector3.Zero;
            if (fersePunkte is { Length: > 0 })
            {
                var tief = float.MaxValue;
                var tiefIdx = 0;
                var lagen = new Vector3[fersePunkte.Length];
                for (var q = 0; q < lagen.Length; q++)
                {
                    lagen[q] = welt * Lage(fersePunkte[q], _g);
                    if (lagen[q].Y < tief) { (tief, tiefIdx) = (lagen[q].Y, q); }
                }
                var zug = SohleZugabeHalt() * _m.Skala;
                var hoch = ((tief - boden) / einheiten) - zug;
                if (hoch > LuftM) { f.WarInLuft = true; }
                if (f.Haelt || f.Nachsetzen || (anlauf && !_gang.Steht(links, _phase, _mischung) && !Rueckwaerts(links))) { f.FerseIdx = null; }
                else if (f.FerseIdx is { } fi)
                {
                    if (((lagen[fi].Y - boden) / einheiten) - zug > FerseLosM) { f.FerseIdx = null; }
                }
                else if (f.WarInLuft && hoch <= FerseBodenM && _gang.Steht(links, (_phase + AufsetzenPhase) % 1f, _mischung))
                {
                    // (nur kurz vor dem Stand laut Bewegung: im Laufen streift der schwingende Fuss mitten im Schwung den Boden, der soll
                    // weiterschwingen und nicht festgehalten werden)
                    f.FerseIdx = tiefIdx;
                    f.FerseAnker = lagen[tiefIdx];
                    f.WarInLuft = false;
                }
                if (f.FerseIdx is { } fj)
                {
                    ferseVerschub = f.FerseAnker - lagen[fj];
                    ferseVerschub.Y = 0f;
                    if (ferseVerschub.Length() > 0.25f * einheiten) { f.FerseIdx = null; ferseVerschub = Vector3.Zero; }
                }
            }
            Vector3 verschub;
            if (steht)
            {
                if (!f.Haelt || Math.Abs(Mathf.Wrap(_drehung - f.Drehung, -Mathf.Pi, Mathf.Pi)) > Mathf.DegToRad(25f))
                {
                    // Teil 22: hielt bis hier die Ferse, beginnt der Ballen-Halt an der gehaltenen Stelle (sonst spraenge der Fuss zurueck)
                    // (Versatz der Ferse in diesem Bild, damit der Fuss beim Wechsel nicht springt)
                    f.Anker = ball + (f.FerseIdx is not null && !f.Haelt ? ferseVerschub : Vector3.Zero);
                    f.Haelt = true;
                    f.Drehung = _drehung;
                    f.WarInLuft = false;
                }
                f.FerseVerschub = Vector3.Zero;
                f.FerseIdx = null;
                verschub = f.Anker - ball;
                verschub.Y = 0;
                var nachsetzen = false;
                if (anlauf && verschub.Length() > AnlaufLosM * einheiten && !_gang.Steht(links, _phase, _mischung) && !Rueckwaerts(links))
                {
                    // A 1.68.0 Teil 22 (Sammelliste 599: beim Losgehen aus dem Stehen hielt der Fuss-Halt den Fuss, den die Bewegung schon
                    // vorschwang, weil er im langsamen Anlaufen unter 3 cm hoch bleibt; bei 25 cm loeste er sich und sprang 26-29 cm in einem
                    // Bild): im ersten Schritt setzt ein gehaltener Fuss, den die Bewegung schwingen laesst, angehoben nach (wie beim Aufstehen)
                    nachsetzen = true;
                }
                else if (verschub.Length() > 0.25f * einheiten)
                {
                    if (_auf > 0 && !AufstehenV6FuerPruefung.Value && !FigurUebergangPruefung.AlteUebergaengeFuerPruefung.Value && verschub.Length() <= NachsetzenMaxM * einheiten)
                    {
                        // A 1.68.0 Teil 21 (Fund Probe-Video aufstehen6, Bett vorn: nach dem Drehen mit Schritten hielt der Anker den linken Fuss,
                        // waehrend er im Gehen schon vorschwang; bei 25 cm loeste sich der Halt und der Ballen sprang 25-29 cm in einem Bild):
                        // der Fuss setzt wie nach HaltHoch angehoben in NachsetzenZeit nach, statt zu springen (nur beim Aufstehen: im
                        // gewoehnlichen Anhalten aus dem Rennen sprang die Frau damit 53 cm, Pruefung uebergang)
                        nachsetzen = true;
                    }
                    else
                    {
                        // zu weit (Kern versetzt die Figur): neu aufsetzen
                        f.Anker = ball;
                        verschub = Vector3.Zero;
                    }
                }
                f.Rest = verschub;
                f.RestZeit = 0.1f;
                if (nachsetzen)
                {
                    f.Haelt = false;
                    f.Nachsetzen = true;
                    f.AnlaufNach = anlauf;
                    f.Landung = null;
                    f.RestZeit = NachsetzenZeit;
                }
            }
            else
            {
                f.Haelt = false;
                f.RestZeit = Math.Max(0f, f.RestZeit - dt);
                if (f.Nachsetzen)
                {
                    // A 1.66.0 Teil 15 (Nico 17.12.2026 21:28 MEZ, Beine glitschen beim Anhalten aus dem Rennen): der geloeste Fuss gleitet
                    // nicht ueber den Boden in die Bewegung zurueck, sondern setzt in NachsetzenZeit angehoben (bis NachsetzenHub) nach,
                    // waagrecht weich (wie RuheSchritt)
                    // (erst heben, dann vor; die letzten 30 % senkt er sich nur noch an der festen Landestelle und haelt dort sofort)
                    var e = 1f - (f.RestZeit / NachsetzenZeit);
                    var hub = new Vector3(0f, NachsetzenHub * einheiten * MathF.Sin(MathF.PI * e), 0f);
                    // A 1.68.0 Teil 22 (Nico 18.12.2026 11:03 MEZ Punkt 2, "das Bein beim Stehenbleiben aus dem Rennen ist nicht behoben"):
                    // die feste Landestelle nur, wenn der Fuss dort auch am Boden ist; beim Bremsen aus dem Rennen (Spiel-Tempo RennMs) war
                    // der Fuss bei e = 0,7 noch 18 cm hoch im Schwung, die Landestelle hielt ihn dort in der Luft fest, die Figur lief weiter,
                    // nach 0,07 s hing er 78 cm hinter dem Bein, der Halt loeste sich und er sprang 80-94 cm in einem Bild nach vorn
                    // (Pruefung uebergang anhalten_zeit1..10). Ist er noch in der Luft, schwingt er mit der Bewegung weiter (Rest ist hier 0).
                    var landen = f.Landung is not null || ueber <= HaltHoch || NachsetzenLandungAltFuerPruefung.Value;
                    if (e < 0.7f || f.AnlaufNach || !landen)
                    {
                        verschub = (f.Rest * (1f - Glatt(Math.Clamp((e - 0.15f) / 0.55f, 0f, 1f)))) + hub;
                    }
                    else
                    {
                        if (f.Landung is null) { f.Landung = ball; }
                        verschub = f.Landung.Value - ball;
                        verschub.Y = 0f;
                        verschub += hub;
                    }
                    if (f.RestZeit <= 0f)
                    {
                        f.Nachsetzen = false;
                        if (f.Landung is { } la && neu && (!anlauf || _gang.Steht(links, _phase, _mischung) || Rueckwaerts(links)))
                        {
                            f.Haelt = true;
                            f.Anker = la;
                            f.Drehung = _drehung;
                            verschub = la - ball;
                            verschub.Y = 0f;
                        }
                        f.Landung = null;
                    }
                }
                else { verschub = f.Rest * (f.RestZeit / 0.1f); }
                if (f.FerseIdx is not null) { verschub += ferseVerschub; }
                f.FerseVerschub = f.FerseIdx is not null ? ferseVerschub : Vector3.Zero;
                // Teil 22 (Sammelliste 599): im ersten Schritt senkt das Mischen aus dem Stehen den schwingenden Fuss (das Stehen hat beide Fuesse
                // am Boden), er schliff bis 44 cm flach ueber den Boden; ein freier Fuss, den die Bewegung schwingen laesst, hat hier mindestens
                // die Hoehe, die er in der Bewegung haette
                if (anlauf && !f.Nachsetzen && !_gang.Steht(links, _phase, _mischung) && !Rueckwaerts(links))
                {
                    var soll = _gang.Hoehe(links, _phase, _mischung) * _m.Skala;
                    if (soll > ueber) { verschub += new Vector3(0f, (soll - ueber) * einheiten, 0f); }
                }
            }
            if (verschub.LengthSquared() < 1e-12f) { continue; }
            HaltVerschub = Math.Max(HaltVerschub, verschub.Length() / einheiten);
            _gl.BeinHalt(_h, _g, links ? _obenL : _obenR, links ? _knieL : _knieR, links ? _fussL : _fussR, inv * verschub);
            _gl.Global(_h, _g);
            if (f.Haelt && !FigurUebergangPruefung.AlteUebergaengeFuerPruefung.Value && (welt * _g[links ? _ballL : _ballR].Origin).Y - f.Anker.Y > HaltHoch * einheiten)
            {
                // A 1.65.0 Teil 10 (Nico 16.12. 17:33 MEZ, Anhalten aus dem Rennen): erreicht das Bein den gehaltenen Fuss nicht mehr (der
                // Fuss hebt sich), loest sich der Halt und der Fuss laeuft wie beim Abheben in 0,1 s in die Bewegung zurueck. Bisher blieb der
                // hintere Fuss beim Bremsen bis 24 cm hinter seiner Stelle, hob sich 9 cm und sprang dann in einem Bild nach vorn.
                f.Haelt = false;
                f.Nachsetzen = true;
                f.Landung = null;
                f.RestZeit = NachsetzenZeit;
            }
        }
    }

    /// <summary>Laeuft der Ballen in der Bewegung gerade nach hinten (Stand, nicht Schwung)?</summary>
    private bool Rueckwaerts(bool links) =>
        _gang.Ballen(links, (_phase + 0.01f) % 1f, _mischung).Dot(_gang.Vorn) < _gang.Ballen(links, _phase, _mischung).Dot(_gang.Vorn);

    /// <summary>
    /// Anlaufen aus einer anderen Haltung: die Phase des Gehens, in der beide Ballen am naechsten an ihrer heutigen Stelle sind
    /// (dann muss der Fuss-Halt beim Anlaufen kaum etwas ausgleichen).
    /// </summary>
    private float PassendePhase()
    {
        _gl.Global(_h, _g);
        var l = _skelZuModell * _g[_ballL].Origin;
        var r = _skelZuModell * _g[_ballR].Origin;
        var best = 0f;
        var wert = float.MaxValue;
        // nur Phasen, in denen laut Bewegung beide Fuesse stehen (aus dem Stand setzt keiner im Rutschen an), sonst alle
        var beide = Enumerable.Range(0, 48).Any(i => _gang.Steht(true, i / 48f, _mischung) && _gang.Steht(false, i / 48f, _mischung));
        for (var i = 0; i < 48; i++)
        {
            var p = i / 48f;
            if (beide && !(_gang.Steht(true, p, _mischung) && _gang.Steht(false, p, _mischung))) { continue; }
            var dl = _gang.Ballen(true, p, _mischung) - l;
            var dr = _gang.Ballen(false, p, _mischung) - r;
            dl.Y = 0;
            dr.Y = 0;
            var w = dl.LengthSquared() + dr.LengthSquared();
            if (w < wert) { wert = w; best = p; }
        }
        return best;
    }

    /// <summary>
    /// Aus dem Gehen ins Stehen (Ruhehaltung mit weitem Stand): die Fuesse rutschen nicht in die neue Stelle, sondern setzen
    /// nacheinander um (erst der mit dem weiteren Weg, je 0,3 s, angehoben bis 5 cm), bis dahin bleiben sie, wo sie standen.
    /// </summary>
    private void RuheSchritt(float einheiten)
    {
        _g2 ??= new Transform3D[_gl.Anzahl];
        _gl.Global(_h, _g);
        _gl.Global(_hB, _g2);
        var welt = Knoten.Transform * _skelZuModell;
        var inv = welt.Basis.Inverse();
        var weltZiel = _ruheEnde is { } re ? re * _skelZuModell : welt;
        var zielL = weltZiel * _g2[_ballL].Origin + new Vector3(0f, _ruheHoehe, 0f);
        var zielR = weltZiel * _g2[_ballR].Origin + new Vector3(0f, _ruheHoehe, 0f);
        if (_ruheErster is null)
        {
            var wl = _ankerL - zielL;
            var wr = _ankerR - zielR;
            wl.Y = 0;
            wr.Y = 0;
            _ruheErster = wl.LengthSquared() >= wr.LengthSquared();
            // A 1.68.0 Teil 22 (Nico 18.12.2026 07:51 MEZ, Rock-Video Sekunde 44: "wenn sie stehen bleibt, knickt das linke Bein auf
            // einmal nach"): beim Anhalten aus dem Rennen ist der schwingende Fuss beim Wechsel ins Stehen noch 15 cm in der Luft; bisher
            // setzte erst der andere Fuss um (weiterer Weg), der Fuss in der Luft hing 0,3 s still und fiel dann mit 500 Grad/s Knie.
            // Haengt ein Fuss in der Luft, setzt er zuerst auf.
            var hoeher = (_ankerL.Y - _ankerR.Y) / einheiten;
            if (Math.Abs(hoeher) > RuheLuftM && !RuheErsterNachWegFuerPruefung.Value) { _ruheErster = hoeher > 0f; }
        }
        HaltVerschub = 0f;
        foreach (var links in new[] { true, false })
        {
            var erst = links == _ruheErster;
            // A 1.68.0 Teil 22 (Nico 18.12.2026 11:58 MEZ: "aus dem Sprint ins Stehen knickt das Bein nach hinten weg, das Knie drueckt
            // durch, dann wird das Bein hinterhergezogen"): sind beim Halt beide Fuesse in der Luft, hing der zweite bisher die erste Haelfte
            // des Ruheschritts (0,3 s) still in der Luft, bis 50 cm vor oder hinter dem Koerper (das Bein erreicht den Boden dort nicht, das
            // Knie streckt sich durch); jetzt setzt er gleichzeitig mit dem ersten auf seine Stelle um
            if (!erst && !RuheZweiterWartetFuerPruefung.Value && ((links ? _ankerL : _ankerR).Y - (links ? zielL : zielR).Y) / einheiten > RuheLuftM) { erst = true; }
            var e = Math.Clamp((_wechsel - (erst ? 0f : 0.5f)) / 0.5f, 0f, 1f);
            var ee = Glatt(e);
            // Teil 15: erst heben, dann vor, zuletzt nur senken (sonst schleift der Fuss am Anfang und Ende flach ueber den Boden)
            var ew = Glatt(Math.Clamp((e - 0.15f) / 0.7f, 0f, 1f));
            var anker = links ? _ankerL : _ankerR;
            var ziel = links ? zielL : zielR;
            var weg = ziel - anker;
            weg.Y = 0;
            var hub = weg.Length() > 0.02f * einheiten ? 0.05f * einheiten * MathF.Sin(MathF.PI * ee) : 0f;
            var soll = anker.Lerp(ziel, ew) + new Vector3(0, hub, 0);
            var ball = welt * _g[links ? _ballL : _ballR].Origin;
            var verschub = soll - ball;
            if (verschub.LengthSquared() < 1e-12f) { continue; }
            HaltVerschub = Math.Max(HaltVerschub, verschub.Length() / einheiten);
            _gl.BeinHalt(_h, _g, links ? _obenL : _obenR, links ? _knieL : _knieR, links ? _fussL : _fussR, inv * verschub);
            _gl.Global(_h, _g);
        }
    }

    /// <summary>Becken (Welt) der Haltung aus dem letzten Bild (_g muss aus _h stammen): Teil 19 die Mitte der Hueftgelenke; Teil 20 der
    /// Knochen pelvis (Fund Pruefung aufstehen, Frau am Boden: um die Hueftgelenke gedreht rueckte pelvis 16 mm zurueck).</summary>
    private Vector3 BeckenWelt(bool neu20) => Knoten.Transform * (_skelZuModell * (neu20 ? _g[_beckenK].Origin : (_g[_obenL].Origin + _g[_obenR].Origin) / 2f));

    /// <summary>
    /// A 1.68.0 Teil 20: Drehen im Stehen nach dem Aufstehen (Fund Probe-Video aufstehen5: die Fuesse drehten und rutschten ohne Schritt):
    /// die Ballen bleiben, wo sie standen, und setzen nacheinander auf ihre Stelle nach der Drehung um (erst der mit dem weiteren Weg in der
    /// ersten Haelfte der Drehung, der andere in der zweiten; angehoben bis 5 cm wie beim Ruheschritt).
    /// </summary>
    private void DrehSchritt(float einheiten)
    {
        var ds = _ds!.Value;
        _g2 ??= new Transform3D[_gl.Anzahl];
        _gl.Global(_h, _g);
        _gl.Global(_hB, _g2);
        var welt = Knoten.Transform * _skelZuModell;
        var inv = welt.Basis.Inverse();
        var weltEnde = ds.Ende * _skelZuModell;
        var zielL = weltEnde * _g2[_ballL].Origin;
        var zielR = weltEnde * _g2[_ballR].Origin;
        if (_dsErster is null)
        {
            var wl = _dsAnkerL - zielL;
            var wr = _dsAnkerR - zielR;
            wl.Y = 0;
            wr.Y = 0;
            _dsErster = wl.LengthSquared() >= wr.LengthSquared();
        }
        HaltVerschub = 0f;
        foreach (var links in new[] { true, false })
        {
            var erst = links == _dsErster;
            var e = Math.Clamp((ds.P - (erst ? 0f : 0.5f)) / 0.5f, 0f, 1f);
            var ee = Glatt(e);
            var ew = Glatt(Math.Clamp((e - 0.15f) / 0.7f, 0f, 1f));
            var anker = links ? _dsAnkerL : _dsAnkerR;
            var ziel = links ? zielL : zielR;
            var weg = ziel - anker;
            weg.Y = 0;
            var hub = weg.Length() > 0.02f * einheiten ? 0.05f * einheiten * MathF.Sin(MathF.PI * ee) : 0f;
            var soll = anker.Lerp(ziel, ew) + new Vector3(0, hub, 0);
            var ball = welt * _g[links ? _ballL : _ballR].Origin;
            var verschub = soll - ball;
            if (verschub.LengthSquared() < 1e-12f) { continue; }
            HaltVerschub = Math.Max(HaltVerschub, verschub.Length() / einheiten);
            _gl.BeinHalt(_h, _g, links ? _obenL : _obenR, links ? _knieL : _knieR, links ? _fussL : _fussR, inv * verschub);
            _gl.Global(_h, _g);
        }
    }

    /// <summary>
    /// Darf die Figur jetzt stehen bleiben, ohne dass ein Fuss rutscht? Im Gehen, wenn der schwingende Fuss am stehenden vorbei
    /// ist (beide Ballen hoechstens 12 cm auseinander in Laufrichtung), sonst immer.
    /// </summary>
    public bool KannStehen
    {
        get
        {
            if (_art != "gang") { return true; }
            // A 1.68.0 Teil 22 (Nico 18.12.2026 12:40 MEZ, Anhalten aus dem Rennen: "das Bein knickt komplett nach hinten durch, dann ist es
            // wie ein C, dann fiedelt es sich hin"): beim Bremsen aus dem Joggen/Rennen wartete der Auslauf bei 0,3 m/s, bis die Fuesse
            // nebeneinander waren; der Schritt lief dabei in Zeitlupe, der schwingende Fuss hing bis 0,5 s mit 87 Grad Knie hinter dem
            // Koerper in der Luft. Jetzt darf die Figur stehen, sobald ein Fuss steht und der andere in der Luft ist: der Ruheschritt setzt
            // den Fuss in der Luft zuerst neben den stehenden (Gehen unveraendert)
            if (_bremst && _bremsMischung >= BremsVonMischung && !BremsStehenAltFuerPruefung.Value && _links.Haelt != _rechts.Haelt) { return true; }
            if (_mischung > 0.05f) { return false; }
            return Math.Abs((_gang.Ballen(true, _phase, 0f) - _gang.Ballen(false, _phase, 0f)).Dot(_gang.Vorn)) * _m.Skala <= 0.12f;
        }
    }

    /// <summary>
    /// Sitzen und Liegen an der Stelle des Kerns (gemacht fuer die alte Figur der Groesse <c>AlteGroesse</c>, Welle A 0.81.0):
    /// sitzend das Gesaess auf der Sitzhoehe der alten Figur (Figur.SitzUnten + SitzSpalt), die Knie kurz vor der Vorderkante
    /// (Figur.SitzVor); liegend auf dem Ruecken wie die alte Figur (stehende Haltung um 90 Grad gekippt, Kopf gegen den Blick).
    /// </summary>
    /// <summary>
    /// Matratze laengs (Welt-Einheiten, 0 = Fuss-Stelle des Kerns, + = Blick zum Fussende): vom Kopfende hinter dem Kopfteil
    /// (<see cref="Figur.LiegenKopfteil"/> der Laenge, wie der Kern) bis zum Fussende, je mit <see cref="LiegeRandM"/> Rand.
    /// </summary>
    private static (float VonKopf, float BisFuss) Matratze((Vector3 Ort, float Blick, float AlteGroesse) hl, (float X1, float Z1, float X2, float Z2) r, float meter)
    {
        var blick = new Vector3(MathF.Sin(hl.Blick), 0f, MathF.Cos(hl.Blick));
        var ecken = new[] { new Vector3(r.X1, 0, r.Z1), new Vector3(r.X2, 0, r.Z1), new Vector3(r.X1, 0, r.Z2), new Vector3(r.X2, 0, r.Z2) };
        var p = ecken.Select(e => (e - (hl.Ort with { Y = 0 })).Dot(blick)).ToArray();
        var lo = p.Min();
        var hi = p.Max();
        return (lo + (Figur.LiegenKopfteil * (hi - lo)) + (LiegeRandM * meter), hi - (LiegeRandM * meter));
    }

    /// <summary>Rand zwischen Figur und Kopfteil bzw. Bettende beim Liegen (Meter).</summary>
    public const float LiegeRandM = 0.03f;

    /// <summary>Letzte Lage im Bett (Welt-Einheiten laengs): Scheitel, Fersen, Matratze von/bis (Pruefung, Bilder).</summary>
    public (float Scheitel, float Ferse, float VonKopf, float BisFuss) LiegeMass { get; private set; }

    /// <summary>
    /// Kopfknochen bis Scheitel und Fussknochen bis Sohle in Dateimetern (gemessen in den Figurteilen, groesster Wert ueber alle
    /// Frisuren und Kleidungen: Mann 0,24 und 0,098, Frau 0,23 und 0,081).
    /// </summary>
    public static float Scheitel(string koerper) => koerper == "frau" ? 0.23f : 0.24f;

    public static float Sohle(string koerper) => koerper == "frau" ? 0.081f : 0.098f;

    /// <summary>Laenge der liegenden Figur (Dateimeter) laengs ihrer Achse: Scheitel bis Fersen in der gesetzten Haltung.</summary>
    private float Laenge()
    {
        _gl.Global(_h, _g);
        var kopf = _skelZuModell * _g[_kopfK].Origin;
        var fuss = ((_skelZuModell * _g[_fussL].Origin) + (_skelZuModell * _g[_fussR].Origin)) / 2f;
        return (kopf - fuss).Length() + Scheitel(_m.Koerper) + Sohle(_m.Koerper);
    }

    /// <summary>
    /// Beide Knie so anwinkeln, dass Huefte bis Knoechel um <paramref name="kuerzer"/> (Dateimeter) kuerzer wird: Oberschenkel
    /// um den Winkel a zum Bauch hin, Unterschenkel um -2a, Fuss um +a (die Sohle bleibt quer zur Koerperachse). Hoechstens 60 Grad.
    /// </summary>
    private void KnieAnwinkeln(float kuerzer)
    {
        foreach (var (oben, knie, fuss) in new[] { (_obenL, _knieL, _fussL), (_obenR, _knieR, _fussR) })
        {
            _gl.Global(_h, _g);
            var a0 = _g[oben].Origin;
            var b0 = _g[knie].Origin;
            var c0 = _g[fuss].Origin;
            var bein = (b0 - a0).Length() + (c0 - b0).Length();
            var winkel = MathF.Acos(Math.Clamp((bein - kuerzer) / bein, MathF.Cos(Mathf.DegToRad(60f)), 1f));
            if (winkel < 1e-4f) { continue; }
            // Bauchseite der Figur (Skelettraum): vorn der Gangdaten
            var vorn = (_skelZuModell.Basis.Inverse() * _gang.Vorn).Normalized();
            var richtung = (c0 - a0).Normalized();
            var achse = richtung.Cross(vorn).Normalized();
            // Vorzeichen: das Knie geht zum Bauch
            if ((new Quaternion(achse, winkel) * (b0 - a0)).Dot(vorn) < (b0 - a0).Dot(vorn)) { achse = -achse; }
            Drehen(oben, new Quaternion(achse, winkel));
            Drehen(knie, new Quaternion(achse, -2f * winkel));
            Drehen(fuss, new Quaternion(achse, winkel));
        }
    }

    /// <summary>Hebung (Skelettraum) je Hand beim Sitzen, gemessen beim ersten Bild jedes Sitzens (null = noch nicht gemessen).</summary>
    private (float L, float R)? _handHeben;

    /// <summary>Meter (Spielgroesse) je Einheit des Skelettraums.</summary>
    private float MeterJeSkelett => _skelZuModell.Basis.Y.Length() * _m.Skala;

    /// <summary>Zuletzt gemessene Tiefe der Haende in der Kleidung (Skelettraum, vor dem Heben), fuer die Pruefung.</summary>
    public FigurHandSitz.Tiefe? HandTiefe { get; private set; }

    /// <summary>
    /// A 1.68.0 (Nico 17.12.2026 21:21 MEZ, Haende in der Hose beim Sitzen, FigurHandSitz): die Sitz-Bewegung legt die Haende auf die
    /// nackten Oberschenkel. Beim ersten Bild des Sitzens misst die Figur mit ihrer sichtbaren Kleidung, wie tief jede Hand im Stoff
    /// steckt, und hebt sie danach um Tiefe + Spalt: Unterarm um den Ellbogen so gedreht, dass das Handgelenk steigt (der Unterarm liegt
    /// beim Sitzen fast waagrecht; um die Schulter gedreht schwang die Hand bei haengendem Oberarm nur nach vorn, 6 statt 42 mm hoeher).
    /// </summary>
    private void HaendeUeberKleidung(Haltung h)
    {
        if (FigurHandSitz.AusFuerPruefung.Value) { return; }
        var diag = System.Environment.GetEnvironmentVariable("B2HANDDIAG") == "1";
        var schluessel = _m.Koerper + "|" + string.Join(",", _m.Kleidung.Where(k => k.Visible).Select(k => k.Name.ToString()).Order(StringComparer.Ordinal))
            + (FigurHandSitz.OhneSchwenkenFuerPruefung.Value ? "|ohne_schwenken" : "") + (FigurHandSitz.OhneNaechsteFuerPruefung.Value ? "|ohne_naechste" : "")
            + (FigurHandSitz.KralleFuerPruefung.Value ? "|kralle" : "") + (FigurHandSitz.OhneFingerFuerPruefung.Value ? "|ohne_finger" : "")
            + (FigurHandSitz.OhneAbstandFuerPruefung.Value ? "|ohne_abstand" : "") + (FigurHandSitz.OhneSchleifeFuerPruefung.Value ? "|ohne_schleife" : "")
            + (FigurHandSitz.OhneNachbarnFuerPruefung.Value ? "|ohne_nachbarn" : "");
        if (_handHeben is null && HandHebenVorrat.TryGetValue(schluessel, out var gemerkt))
        {
            (_handHeben, _handSchwenk) = ((gemerkt.L, gemerkt.R), (gemerkt.SL, gemerkt.SR));
            _fingerKruemmen = FingerVorrat.TryGetValue(schluessel, out var fk) ? fk : null;
            _handSchleife = SchleifeVorrat.TryGetValue(schluessel, out var hs) ? hs : null;
        }
        if (_handHeben is null)
        {
            // Winkel je Hand schrittweise: messen, so heben, dass die tiefste Ecke Spalt ueber dem Stoff liegt, nachmessen. A 1.68.0 Teil 17
            // (Fund Pruefbilder 4: linke Hand schwebte nach dem Heben 1-4 cm ueber dem Stoff, weil die Fingerspitze weiter vom Ellbogen liegt als
            // das Handgelenk und jede Runde nur hob): Ziel ist der Abstand Spalt (Fehler e = Tiefe + Spalt, ueber dem Stoff negativ), nach der
            // ersten Runde Sekante, hoechstens 6 Runden. Nach haende2 (Hand schwebte weiter, weil die Bewegung selbst sie zu hoch haelt): auch
            // senken erlaubt (Winkel -25..25 Grad); Tiefe und frei misst FigurHandSitz jetzt senkrecht gegen die Stoff-Dreiecke.
            // Rest-Fund Pruefung handsitz (Kleid rechts): die Tiefe aenderte sich zwischen 0 und 10 Grad kaum (Finger in einer Rockfalte), die
            // Sekante sprang ans Ende. Jetzt mit Klammer: unten = noch im Stoff (oder neben dem Bein ohne Stoff), oben = frei (oder ueber 8 cm ohne
            // Stoff); sobald beide Seiten bekannt sind, Regula falsi in der Klammer, sonst Halbierung. Hoechstens 8 Runden; ohne Treffer der beste
            // freie Winkel.
            _hT ??= _gl.Neu();
            _hS ??= _gl.Neu();
            var uhr = System.Diagnostics.Stopwatch.StartNew();
            _gl.Global(h, _g);
            var gStoff = (Transform3D[])_g.Clone();
            _stoff = FigurHandSitz.Stoff.Bauen(_m.Skelett, _m.Haut, _m.Kleidung, i => gStoff[i]);
            _hSuchStart = h;
            var basis = Suchen(h, diag);
            // A 1.68.0 Teil 18 (Fund Pruefbilder 4 haende3: linke Hand mit dem kleinen Finger seitlich im Rock bzw. danach 12 mm darueber):
            // bleibt eine Hand nach dem Heben im Stoff oder schwebt, liegt sie am Rand des Oberschenkels; dann den Unterarm um den Ellbogen
            // waagrecht schwenken (SchwenkGrad, beide Richtungen) und erneut heben, das beste Ergebnis gilt (Bewertung Guete)
            var schwenk = (L: 0f, R: 0f);
            var ergebnis = basis;
            for (var s = 0; s < 2; s++)
            {
                if (!LiegtNicht(basis[s]) || FigurHandSitz.OhneSchwenkenFuerPruefung.Value) { continue; }
                foreach (var grad in SchwenkGrad)
                {
                    _hS.Von(h);
                    Schwenken(_hS, s == 0 ? Mathf.DegToRad(grad) : 0f, s == 1 ? Mathf.DegToRad(grad) : 0f);
                    var v = Suchen(_hS, diag, s);
                    // Teil 19 (Fund haende4: die geschwenkte linke Hand kam bis an die rechte, Daumen in der rechten Hand): Schwenk nur, wenn
                    // die Haende danach mindestens HaendeMinM auseinander bleiben; gemessen in der Haltung wie danach im Spiel (beide Haende
                    // gehoben, die andere mit ihrem Ergebnis; Fund Pruefung handsitz: mit nur einer gehobenen Hand gemessen, Bluse 8 mm)
                    _hAb ??= _gl.Neu();
                    _hAb.Von(h);
                    var kandidat = s == 0 ? (Mathf.DegToRad(grad), schwenk.R) : (schwenk.L, Mathf.DegToRad(grad));
                    Schwenken(_hAb, kandidat.Item1, kandidat.Item2);
                    Heben(_hAb, s == 0 ? v[0].W : ergebnis[0].W, s == 1 ? v[1].W : ergebnis[1].W);
                    var abstandA = Abstand(_hAb);
                    if (!FigurHandSitz.OhneAbstandFuerPruefung.Value && abstandA < FigurHandSitz.HaendeMinM)
                    {
                        // die andere Hand um denselben Winkel mitschwenken (beide Richtungen) und neu heben, wenn sie dabei so gut liegt wie
                        // vorher (Fund Pruefung handsitz: Kleid und Bluse, die linke Hand fand neben der rechten keinen Platz)
                        var o = 1 - s;
                        var mit = false;
                        foreach (var og in new[] { grad, -grad })
                        {
                            var sl = s == 0 ? Mathf.DegToRad(grad) : Mathf.DegToRad(og);
                            var sr = s == 0 ? Mathf.DegToRad(og) : Mathf.DegToRad(grad);
                            _hS.Von(h);
                            Schwenken(_hS, sl, sr);
                            var vo = Suchen(_hS, diag, o);
                            if (Guete(vo[o]) > Guete(ergebnis[o]) + 0.001f) { continue; }
                            _hAb.Von(h);
                            Schwenken(_hAb, sl, sr);
                            Heben(_hAb, s == 0 ? v[0].W : vo[0].W, s == 1 ? v[1].W : vo[1].W);
                            var ab2 = Abstand(_hAb);
                            if (ab2 < FigurHandSitz.HaendeMinM) { continue; }
                            if (diag) { GD.Print(string.Create(System.Globalization.CultureInfo.InvariantCulture, $"HANDSITZ schwenk {(s == 0 ? "l" : "r")} {grad:0} Grad, andere {og:0} Grad: Haende {ab2 * 1000:0} mm, guete {Guete(v[s]):0.0000}/{Guete(vo[o]):0.0000}")); }
                            if (Guete(v[s]) < Guete(ergebnis[s]))
                            {
                                ergebnis[s] = v[s];
                                ergebnis[o] = vo[o];
                                schwenk = (sl, sr);
                                mit = true;
                            }
                            break;
                        }
                        if (diag && !mit) { GD.Print(string.Create(System.Globalization.CultureInfo.InvariantCulture, $"HANDSITZ schwenk {(s == 0 ? "l" : "r")} {grad:0} Grad: Haende {abstandA * 1000:0} mm, verworfen")); }
                        if (Guete(ergebnis[s]) <= 0.001f) { break; }
                        continue;
                    }
                    if (diag) { GD.Print(string.Create(System.Globalization.CultureInfo.InvariantCulture, $"HANDSITZ schwenk {(s == 0 ? "l" : "r")} {grad:0} Grad: tiefe {v[s].T * 1000:0.0} frei {v[s].F * 1000:0.0} mm guete {Guete(v[s]):0.0000}")); }
                    if (Guete(v[s]) < Guete(ergebnis[s]))
                    {
                        ergebnis[s] = v[s];
                        schwenk = s == 0 ? (Mathf.DegToRad(grad), schwenk.R) : (schwenk.L, Mathf.DegToRad(grad));
                    }
                    // gut genug (hoechstens 1 mm neben dem Ziel-Spalt): nicht weiter schwenken
                    if (Guete(ergebnis[s]) <= 0.001f) { break; }
                }
            }
            _handHeben = (ergebnis[0].W, ergebnis[1].W);
            _handSchwenk = schwenk;
            HandHebenVorrat[schluessel] = (ergebnis[0].W, ergebnis[1].W, schwenk.L, schwenk.R);
            // Teil 19 (Fund haende4: Zeigefinger gestreckt in der Luft): je Finger so weit kruemmen, dass er auf dem Stoff aufliegt
            _hT!.Von(h);
            if (Math.Abs(schwenk.L) > 1e-6f || Math.Abs(schwenk.R) > 1e-6f) { Schwenken(_hT, schwenk.L, schwenk.R); }
            Heben(_hT, ergebnis[0].W, ergebnis[1].W);
            _fingerKruemmen = FigurHandSitz.OhneFingerFuerPruefung.Value ? null : FingerSuchen(_hT, diag);
            if (_fingerKruemmen is { } fs) { FingerVorrat[schluessel] = fs; }
            if (!FigurHandSitz.OhneSchleifeFuerPruefung.Value)
            {
                // Teil 20 (Fund Pruefung handsitz, Bluse/Rock links: gesucht im ersten Bild, im Lauf der Sitz-Bewegung kippte die Hand bei
                // der Haelfte der Bilder 37 mm unter den Rock): ueber die ganze Sitz-Schleife nachpruefen und die Hand heben, bis sie in keinem
                // Bild im Stoff liegt
                _handSchleife = SchleifeNachpruefen(ergebnis[0].W, ergebnis[1].W, schwenk, _fingerKruemmen, diag);
                SchleifeVorrat[schluessel] = _handSchleife.Value;
            }
            HandSucheMs = uhr.Elapsed.TotalMilliseconds;
            _stoff = null;
        }
        if (_handSchwenk is { } sw && (sw.L != 0f || sw.R != 0f)) { Schwenken(h, sw.L, sw.R); }
        var (l, r) = _handHeben.Value;
        var zusatz = FigurHandSitz.ZusatzFuerPruefung.Value;
        var (zsl, zsr) = HebenSchleife();
        Heben(h, l + zsl + (zusatz != 0f ? WinkelFuer(h, _ellL, _handL, zusatz) : 0f), r + zsr + (zusatz != 0f ? WinkelFuer(h, _ellR, _handR, zusatz) : 0f));
        if (_fingerKruemmen is { } fk2 && !FigurHandSitz.OhneFingerFuerPruefung.Value) { Rollen(h, fk2[8], fk2[9]); FingerKruemmen(h, fk2); }
    }

    /// <summary>Teil 20: so viele Bilder der Sitz-Schleife prueft die Nachpruefung; so tief (m) darf eine Hand darin hoechstens im Stoff
    /// liegen.</summary>
    private const int SchleifeBilder = 12;
    private const float SchleifeTiefeM = 0.003f;

    /// <summary>Teil 21: so hoch (m) darf eine Hand in der Suche ueber dem Stoff liegen; so viel (Grad) darf sie tiefer als gefunden.</summary>
    private const float SchleifeFreiM = 0.005f, SchleifeMinGrad = 3f, SchleifeMaxSucheGrad = 4f, SchleifeOhneM = 0.1f, SchleifeFeinGrad = 0.5f;

    private Haltung? _hP;

    /// <summary>Teil 21: zusaetzlicher Winkel je Bild der Sitz-Schleife (SchleifeBilder, links und rechts); null = keiner.</summary>
    private (float[] L, float[] R)? _handSchleife;

    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, (float[] L, float[] R)> SchleifeVorrat = new(StringComparer.Ordinal);

    /// <summary>Teil 21: zusaetzlicher Winkel je Hand zur Zeit der Sitz-Bewegung (_zeit), zwischen den Bildern der Schleife weich verbunden.</summary>
    private (float L, float R) HebenSchleife()
    {
        if (_handSchleife is not { } hs) { return (0f, 0f); }
        var lang = (float)FigurBewegungen.Hole("Sitting_Idle_Loop").Length;
        var p = (float)(((_zeit % lang) + lang) % lang / lang * SchleifeBilder);
        var k0 = Math.Clamp((int)MathF.Floor(p), 0, SchleifeBilder - 1);
        var k1 = (k0 + 1) % SchleifeBilder;
        var u = Glatt(Math.Clamp(p - k0, 0f, 1f));
        return (Mathf.Lerp(hs.L[k0], hs.L[k1], u), Mathf.Lerp(hs.R[k0], hs.R[k1], u));
    }

    /// <summary>
    /// Teil 20: die gefundene Lage der Haende (Schwenk, Heben, Rollen, Finger) in SchleifeBilder Bildern der Sitz-Bewegung pruefen (Stoff
    /// je Bild aus der Haltung dieses Bilds); Teil 21: je Bild und Hand den besten zusaetzlichen Winkel (SchleifeFeinGrad-Schritte) suchen.
    /// </summary>
    private (float[] L, float[] R) SchleifeNachpruefen(float wl, float wr, (float L, float R) schwenk, float[]? finger, bool diag)
    {
        var a = FigurBewegungen.Hole("Sitting_Idle_Loop");
        _hP ??= _gl.Neu();
        var m = MeterJeSkelett;
        void Haltung(int k)
        {
            _gl.Abtasten(a, a.Length * k / SchleifeBilder, _hP);
            if (!FigurHandSitz.KralleFuerPruefung.Value) { FingerOeffnen(_hP); }
        }
        var stoffe = new FigurHandSitz.Stoff[SchleifeBilder];
        for (var k = 0; k < SchleifeBilder; k++)
        {
            Haltung(k);
            _gl.Global(_hP, _g);
            var gs = (Transform3D[])_g.Clone();
            stoffe[k] = FigurHandSitz.Stoff.Bauen(_m.Skelett, _m.Haut, _m.Kleidung, i => gs[i]);
        }
        // Teil 21 (Pruefung handsitz nach Teil 20: ein Winkel fuer die ganze Schleife liess die Haende in anderen Bildern 9-12 mm ueber dem
        // Stoff schweben bzw. 5 mm darin; der Oberschenkel hebt und senkt sich in der Sitz-Bewegung): je Bild der Schleife und je Hand den
        // zusaetzlichen Winkel (auch tiefer) suchen, bei dem die Hand am besten aufliegt; im Spiel zwischen den Bildern weich verbunden
        // (HebenSchleife). Guete je Bild = max(Tiefe - SchleifeTiefeM, frei - SchleifeFreiM), ohne Stoff in Reichweite am schlechtesten.
        (float L, float R) Guete(int k, float zl0, float zr0)
        {
            Haltung(k);
            if (Math.Abs(schwenk.L) > 1e-6f || Math.Abs(schwenk.R) > 1e-6f) { Schwenken(_hP, schwenk.L, schwenk.R); }
            Heben(_hP, wl + zl0, wr + zr0);
            if (finger is { } f) { Rollen(_hP, f[8], f[9]); FingerKruemmen(_hP, f); }
            _gl.Global(_hP, _g);
            var t = stoffe[k].Messen(i => _g[i], Vector3.Zero);
            var fl = float.IsNaN(t.FreiL) ? (t.L > 0f ? 0f : SchleifeOhneM) : (t.FreiL * m) - SchleifeFreiM;
            var fr = float.IsNaN(t.FreiR) ? (t.R > 0f ? 0f : SchleifeOhneM) : (t.FreiR * m) - SchleifeFreiM;
            return (Math.Max((t.L * m) - SchleifeTiefeM, fl), Math.Max((t.R * m) - SchleifeTiefeM, fr));
        }
        var zl = new float[SchleifeBilder];
        var zr = new float[SchleifeBilder];
        var schritt = Mathf.DegToRad(SchleifeFeinGrad / 2f);
        // schnell (Fund Teil 21: 15 Winkel je Bild kosteten beim Hinsetzen 1,6-5,9 s): vom besten Winkel des Bilds davor aus (die Bewegung
        // ist stetig) in SchleifeFeinGrad-Schritten nach beiden Seiten, solange es besser wird (hoechstens -SchleifeMinGrad..SchleifeMaxSucheGrad)
        var (minZ, maxZ) = (Mathf.DegToRad(-SchleifeMinGrad), Mathf.DegToRad(SchleifeMaxSucheGrad));
        for (var k = 0; k < SchleifeBilder; k++)
        {
            var (sl0, sr0) = k > 0 ? (zl[k - 1], zr[k - 1]) : (0f, 0f);
            var (bl, br) = Guete(k, sl0, sr0);
            (zl[k], zr[k]) = (sl0, sr0);
            var proben = 1;
            if (bl > 0f || br > 0f || k == 0)
            {
                // je Seite: Richtung suchen, dann laufen, solange es besser wird
                foreach (var richt in new[] { schritt, -schritt })
                {
                    var (gehL, gehR) = (true, true);
                    var (cl, cr) = (zl[k], zr[k]);
                    while (gehL || gehR)
                    {
                        var nl = gehL ? Math.Clamp(cl + richt, minZ, maxZ) : cl;
                        var nr = gehR ? Math.Clamp(cr + richt, minZ, maxZ) : cr;
                        if (Math.Abs(nl - cl) < 1e-6f) { gehL = false; }
                        if (Math.Abs(nr - cr) < 1e-6f) { gehR = false; }
                        if (!gehL && !gehR) { break; }
                        var (ql, qr) = Guete(k, nl, nr);
                        proben++;
                        if (gehL) { if (ql < bl - 1e-5f) { (bl, zl[k], cl) = (ql, nl, nl); } else { gehL = false; } }
                        if (gehR) { if (qr < br - 1e-5f) { (br, zr[k], cr) = (qr, nr, nr); } else { gehR = false; } }
                    }
                }
            }
            if (diag) { GD.Print(string.Create(System.Globalization.CultureInfo.InvariantCulture, $"HANDSITZ schleife bild {k}: zusaetzlich {Mathf.RadToDeg(zl[k]):0.0}/{Mathf.RadToDeg(zr[k]):0.0} Grad, Guete {bl * 1000:0.0}/{br * 1000:0.0} mm, {proben} Proben")); }
        }
        return (zl, zr);
    }

    /// <summary>Teil 19: Kruemmung je Finger (Bogenmass, links Zeige-, Mittel-, Ring-, kleiner Finger, dann rechts).</summary>
    private float[]? _fingerKruemmen;

    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, float[]> FingerVorrat = new(StringComparer.Ordinal);

    /// <summary>Teil 19: Ziel-Abstand (m) eines Fingers ueber dem Stoff, Schritt und groesste Kruemmung (Grad), Anteile der drei Glieder.</summary>
    private const float FingerZielM = 0.003f, FingerSchrittGrad = 3f, FingerMaxGrad = 60f;

    /// <summary>Teil 22: groesste Kruemmung (Grad) eines Fingers ohne Auflage, der sich an seine Nachbarn anlegt (Faust-Haltung ~90 Grad).</summary>
    private const float FingerNachbarMaxGrad = 90f;
    private static readonly float[] FingerAnteil = [0.45f, 0.35f, 0.2f];

    /// <summary>Kleinster Abstand (Meter) der Gelenke beider Haende in der Haltung <paramref name="h"/>.</summary>
    private float Abstand(Haltung h)
    {
        _gl.Global(h, _g);
        var g = (Transform3D[])_g.Clone();
        return FigurHandSitz.HaendeAbstand(_m.Skelett, i => g[i]) * MeterJeSkelett;
    }

    /// <summary>
    /// Teil 19: je Finger (ohne Daumen) die Kruemmung suchen, bei der er auf dem Stoff aufliegt: alle noch freien Finger schrittweise
    /// (FingerSchrittGrad) nach unten kruemmen, bis ihr Abstand hoechstens FingerZielM ist (oder FingerMaxGrad); Finger ohne Stoff darunter
    /// bleiben gestreckt.
    /// </summary>
    private float[] FingerSuchen(Haltung basis, bool diag)
    {
        var w = new float[10];
        var fertig = new bool[8];
        _hF ??= _gl.Neu();
        _hR ??= _gl.Neu();
        var m0 = MeterJeSkelett;
        // Tiefe der Haende im Stoff ohne Rollen und Kruemmen: Rollen und Kruemmen duerfen keine Hand tiefer in den Stoff bringen (Fund
        // Pruefung handsitz: Kleid 37 mm, Bauernhose 5 mm nach dem Kruemmen)
        _gl.Global(basis, _g);
        var t0 = _stoff!.Messen(i => _g[i], Vector3.Zero);
        var grenzeL = Math.Max(t0.L * m0, 0f) + FingerTiefeZugabeM;
        var grenzeR = Math.Max(t0.R * m0, 0f) + FingerTiefeZugabeM;
        // 1. je Hand um den Unterarm rollen (Fund haende4: Hand auf der Kleinfinger-Kante, Zeigefinger in der Luft): der Winkel mit der
        //    kleinsten Summe der Finger-Abstaende (je Finger hoechstens 4 cm), ohne dass die Hand tiefer als 4 mm in den Stoff kommt
        for (var s = 0; s < 2; s++)
        {
            var (bester, besteGuete) = (0f, float.PositiveInfinity);
            foreach (var grad in RollGrad)
            {
                _hR.Von(basis);
                Rollen(_hR, s == 0 ? Mathf.DegToRad(grad) : 0f, s == 1 ? Mathf.DegToRad(grad) : 0f);
                _gl.Global(_hR, _g);
                var frei = _stoff!.FingerFrei(i => _g[i]);
                var tiefe = _stoff.Messen(i => _g[i], Vector3.Zero, s);
                var t = (s == 0 ? tiefe.L : tiefe.R) * m0;
                var summe = 0f;
                for (var i = 0; i < 4; i++) { var x = frei[(s * 4) + i]; summe += float.IsNaN(x) ? 0f : Math.Min(x * m0, 0.04f); }
                // gleich gut: der kleinere Winkel (weniger Drehung als die Bewegung); tiefer im Stoff als ohne Rollen: nie
                if (t > (s == 0 ? grenzeL : grenzeR)) { continue; }
                var guete = summe + (Math.Abs(grad) * 1e-5f);
                if (diag) { GD.Print(string.Create(System.Globalization.CultureInfo.InvariantCulture, $"HANDSITZ rollen {(s == 0 ? "l" : "r")} {grad:0} Grad: finger {summe * 1000:0} mm, tiefe {t * 1000:0.0} mm")); }
                if (guete < besteGuete) { (bester, besteGuete) = (Mathf.DegToRad(grad), guete); }
            }
            w[8 + s] = bester;
        }
        // 2. noch freie Finger kruemmen; kaeme eine Hand dabei tiefer in den Stoff als ohne, bleiben ihre noch freien Finger beim letzten
        //    Winkel davor
        var letzte = new float[8];
        var ohneStoff = new bool[8];
        for (var grad = 0f; grad <= FingerMaxGrad + 0.01f; grad += FingerSchrittGrad)
        {
            _hF.Von(basis);
            Rollen(_hF, w[8], w[9]);
            var probe = new float[8];
            for (var i = 0; i < 8; i++) { probe[i] = fertig[i] ? w[i] : Mathf.DegToRad(grad); }
            FingerKruemmen(_hF, probe);
            _gl.Global(_hF, _g);
            var frei = _stoff!.FingerFrei(i => _g[i]);
            var m = MeterJeSkelett;
            var tk = _stoff.Messen(i => _g[i], Vector3.Zero);
            for (var i = 0; i < 8; i++)
            {
                if (fertig[i]) { continue; }
                if ((i < 4 ? tk.L * m > grenzeL : tk.R * m > grenzeR)) { (w[i], fertig[i]) = (letzte[i], true); continue; }
                letzte[i] = probe[i];
                if (float.IsNaN(frei[i])) { if (grad == 0f) { fertig[i] = true; } continue; }
                if (frei[i] * m <= FingerZielM) { (w[i], fertig[i]) = (probe[i], true); }
            }
            if (diag) { GD.Print(string.Create(System.Globalization.CultureInfo.InvariantCulture, $"HANDSITZ finger {grad:0} Grad: frei {string.Join("/", frei.Select(x => (x * m * 1000).ToString("0", System.Globalization.CultureInfo.InvariantCulture)))} mm")); }
            if (grad == 0f) { for (var i = 0; i < 8; i++) { ohneStoff[i] = float.IsNaN(frei[i]); } }
            if (fertig.All(x => x)) { break; }
        }
        // 3. Teil 22 (Fund haende5: der Zeigefinger ohne Stoff darunter blieb gestreckt und stand 16-24 mm ueber den gekruemmten Nachbarn in
        //    der Luft; Mann Peasant 72 mm: der Stoff lag tiefer, als FingerMaxGrad reicht, der Finger blieb ganz gestreckt): Finger ohne Stoff
        //    darunter oder ohne Auflage bis FingerMaxGrad kruemmen, bis ihre Spitze hoechstens FingerZielM ueber der Spitze eines Nachbarfingers
        //    liegt (oder FingerNachbarMaxGrad, Peasant: Zeigefinger brauchte mehr als 60 Grad); auch hier nie eine Hand tiefer in den Stoff
        for (var i = 0; i < 8; i++) { ohneStoff[i] |= !fertig[i]; }
        if (!FigurHandSitz.OhneNachbarnFuerPruefung.Value && ohneStoff.Any(x => x))
        {
            var offen = (bool[])ohneStoff.Clone();
            var besteUeber = Enumerable.Repeat(float.PositiveInfinity, 8).ToArray();
            for (var grad = FingerSchrittGrad; grad <= FingerNachbarMaxGrad + 0.01f && offen.Any(x => x); grad += FingerSchrittGrad)
            {
                _hF.Von(basis);
                Rollen(_hF, w[8], w[9]);
                var probe = (float[])w.Clone();
                for (var i = 0; i < 8; i++) { if (offen[i]) { probe[i] = Mathf.DegToRad(grad); } }
                FingerKruemmen(_hF, probe);
                _gl.Global(_hF, _g);
                var tk = _stoff!.Messen(i => _g[i], Vector3.Zero);
                var m = MeterJeSkelett;
                var ueber = FigurHandSitz.FingerUeber(_m.Skelett, i => _g[i]);
                var freiN = _stoff.FingerFrei(i => _g[i]);
                for (var i = 0; i < 8; i++)
                {
                    if (!offen[i]) { continue; }
                    if (i < 4 ? tk.L * m > grenzeL : tk.R * m > grenzeR) { offen[i] = false; continue; }
                    // liegt der Finger jetzt auf dem Stoff (Peasant: Stoff tiefer, als FingerMaxGrad reicht), ist er fertig
                    if (!float.IsNaN(freiN[i]) && freiN[i] * m <= FingerZielM) { (w[i], offen[i]) = (probe[i], false); continue; }
                    if (float.IsNaN(ueber[i])) { (w[i], offen[i]) = (probe[i], false); continue; }
                    // der beste Winkel gilt (Peasant: ab 75 Grad kam die Spitze wieder hoeher, die Kruemmung lief unter der Hand durch)
                    if (ueber[i] < besteUeber[i]) { (w[i], besteUeber[i]) = (probe[i], ueber[i]); }
                    else if (ueber[i] > besteUeber[i] + (0.5f * FingerZielM / m)) { offen[i] = false; }
                    if (ueber[i] * m <= FingerZielM) { offen[i] = false; }
                }
                if (diag) { GD.Print(string.Create(System.Globalization.CultureInfo.InvariantCulture, $"HANDSITZ finger ohne stoff {grad:0} Grad: ueber {string.Join("/", ueber.Select(x => (x * m * 1000).ToString("0", System.Globalization.CultureInfo.InvariantCulture)))} mm, frei {string.Join("/", freiN.Select(x => (x * m * 1000).ToString("0", System.Globalization.CultureInfo.InvariantCulture)))} mm")); }
            }
        }
        return w;
    }

    private Haltung? _hF, _hR, _hAb;

    /// <summary>Teil 19: so viel (m) tiefer als ohne Rollen und Kruemmen darf eine Hand dabei in den Stoff kommen.</summary>
    private const float FingerTiefeZugabeM = 0.0005f;

    /// <summary>Teil 19: versuchte Roll-Winkel (Grad) der Hand um den Unterarm.</summary>
    private static readonly float[] RollGrad = [0f, -6f, 6f, -12f, 12f, -18f, 18f, -24f, 24f, -30f, 30f, -36f, 36f];

    /// <summary>Teil 19: beide Haende um die Achse Ellbogen-Handgelenk rollen (Bogenmass).</summary>
    private void Rollen(Haltung h, float wl, float wr)
    {
        foreach (var (ell, hand, w) in new[] { (_ellL, _handL, wl), (_ellR, _handR, wr) })
        {
            if (Math.Abs(w) < 1e-6f) { continue; }
            _gl.Global(h, _g);
            var achse = _g[hand].Origin - _g[ell].Origin;
            if (achse.LengthSquared() < 1e-12f) { continue; }
            Drehen(h, hand, new Quaternion(achse.Normalized(), w));
        }
    }

    /// <summary>Teil 19: Finger um die Querachse (Finger-Richtung x Welt-Unten) kruemmen, verteilt auf die Glieder 01-03.</summary>
    private void FingerKruemmen(Haltung h, float[] w)
    {
        var unten = -(_skelZuModell.Basis.Inverse() * Vector3.Up).Normalized();
        for (var i = 0; i < 8; i++)
        {
            if (Math.Abs(w[i]) < 1e-6f) { continue; }
            var seite = i < 4 ? "_l" : "_r";
            var name = FigurHandSitz.FingerNamen[i % 4];
            for (var g = 0; g < 3; g++)
            {
                var k = _m.Skelett.FindBone($"{name}_0{g + 1}{seite}");
                var spitze = _m.Skelett.FindBone($"{name}_04_leaf{seite}");
                if (k < 0 || spitze < 0) { break; }
                _gl.Global(h, _g);
                var richtung = _g[spitze].Origin - _g[k].Origin;
                var achse = richtung.Cross(unten);
                if (achse.LengthSquared() < 1e-12f) { continue; }
                Drehen(h, k, new Quaternion(achse.Normalized(), w[i] * FingerAnteil[g]));
            }
        }
    }

    /// <summary>Suche des Hebe-Winkels einer Hand mit Klammer (unten = im Stoff, oben = frei).</summary>
    private sealed class HandSuche
    {
        public HandSuche(float min, float max) => (_min, _max, _unten, _oben) = (min, max, min, max);

        private readonly float _min, _max;
        public float W;
        public bool Fertig;
        private float _unten, _oben, _eUnten = float.NaN, _eOben = float.NaN, _besterFrei = float.NaN, _bestesE = float.NegativeInfinity;
        private bool _hatUnten, _hatOben;

        public float Ende => Fertig ? W : (!float.IsNaN(_besterFrei) ? _besterFrei : W);

        /// <summary>Messung beim Winkel W einordnen und den naechsten Winkel waehlen (<paramref name="frei"/> = zu hoch).</summary>
        public void Weiter(float e, bool frei, Func<float, float> ohneKlammer)
        {
            if (frei)
            {
                (_oben, _eOben, _hatOben) = (W, e, true);
                if (!float.IsNaN(e) && e > _bestesE) { (_bestesE, _besterFrei) = (e, W); }
            }
            else { (_unten, _eUnten, _hatUnten) = (W, e, true); }
            float neu;
            if (_hatUnten && _hatOben)
            {
                neu = !float.IsNaN(_eUnten) && !float.IsNaN(_eOben) && _eUnten - _eOben > 1e-6f
                    ? _unten + ((_oben - _unten) * _eUnten / (_eUnten - _eOben))
                    : (_unten + _oben) / 2f;
                // nie an den Rand der Klammer kleben (Regula falsi kann einseitig kriechen)
                var rand = (_oben - _unten) * 0.1f;
                neu = Math.Clamp(neu, _unten + rand, _oben - rand);
            }
            else if (float.IsNaN(e)) { neu = (W + (frei ? _unten : _oben)) / 2f; }
            else { neu = Math.Clamp(ohneKlammer(W), _min, _max); }
            if (Math.Abs(neu - W) < 1e-4f) { Fertig = true; }
            W = neu;
        }
    }

    private Haltung? _hT;

    /// <summary>Gemessene Winkel je Koerper und sichtbarer Kleidung (die Messung kostet einige Millisekunden; Leute mit gleicher Kleidung teilen sie).</summary>
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, (float L, float R, float SL, float SR)> HandHebenVorrat = new(StringComparer.Ordinal);

    /// <summary>A 1.68.0 Teil 18: Schwenk je Hand (Bogenmass, waagrecht um den Ellbogen).</summary>
    private (float L, float R)? _handSchwenk;

    private Haltung? _hS;

    /// <summary>Schwenk-Winkel (Grad), die versucht werden, wenn eine Hand nach dem Heben im Stoff bleibt oder schwebt.</summary>
    private static readonly float[] SchwenkGrad = [-4f, 4f, -8f, 8f, -12f, 12f, -16f, 16f];

    /// <summary>Bewertung einer Hand (kleiner = besser): im Stoff (ueber 4 mm) 1 + Tiefe mal 10, sonst Abstand des freien Spalts vom Ziel
    /// FigurHandSitz.Spalt (Meter); ohne Stoff darunter (NaN): 0.</summary>
    private static float Guete((float W, float T, float F) e) => e.T > 0.004f ? 1f + (e.T * 10f) : float.IsNaN(e.F) ? 0f : Math.Abs(e.F - FigurHandSitz.Spalt);

    /// <summary>Hand liegt nicht richtig auf (Grenzen der Pruefung handsitz: mehr als 4 mm im Stoff oder mehr als 8 mm darueber).</summary>
    private static bool LiegtNicht((float W, float T, float F) e) => e.T > 0.004f || (!float.IsNaN(e.F) && e.F > 0.008f);

    /// <summary>
    /// Hebe-Winkel je Hand ab der Haltung <paramref name="basis"/> suchen (Klammer, hoechstens 8 Runden) und am Ende nachmessen: Winkel,
    /// Tiefe und frei (Meter; frei NaN ohne Stoff).
    /// </summary>
    private (float W, float T, float F)[] Suchen(Haltung basis, bool diag, int nur = -1)
    {
        // Winkel je Hand schrittweise: messen, so heben, dass die tiefste Ecke Spalt ueber dem Stoff liegt, nachmessen. A 1.68.0 Teil 17
        // (Fund Pruefbilder 4: linke Hand schwebte nach dem Heben 1-4 cm ueber dem Stoff, weil die Fingerspitze weiter vom Ellbogen liegt als
        // das Handgelenk und jede Runde nur hob): Ziel ist der Abstand Spalt (Fehler e = Tiefe + Spalt, ueber dem Stoff negativ), nach der
        // ersten Runde Sekante. Nach haende2 (Hand schwebte weiter, weil die Bewegung selbst sie zu hoch haelt): auch senken erlaubt
        // (Winkel -25..25 Grad); Tiefe und frei misst FigurHandSitz senkrecht gegen die Stoff-Dreiecke (seit Teil 18 auch gegen die naechste
        // Flaeche). Rest-Fund Pruefung handsitz (Kleid rechts): die Tiefe aenderte sich zwischen 0 und 10 Grad kaum (Finger in einer Rockfalte),
        // die Sekante sprang ans Ende. Jetzt mit Klammer: unten = noch im Stoff (oder neben dem Bein ohne Stoff), oben = frei (oder ueber 8 cm
        // ohne Stoff); sobald beide Seiten bekannt sind, Regula falsi in der Klammer, sonst Halbierung. Hoechstens 8 Runden; ohne Treffer der
        // beste freie Winkel.
        float Fehler(float tiefe, float frei) => ((tiefe > 0f ? tiefe : -frei) * MeterJeSkelett) + FigurHandSitz.Spalt;
        var max = Mathf.DegToRad(25f);
        var such = new[] { new HandSuche(-max, max), new HandSuche(-max, max) };
        // nur eine Hand (Schwenken): die andere bleibt in der Bewegung und wird nicht gemessen
        if (nur >= 0) { such[1 - nur].Fertig = true; }
        for (var runde = 0; runde < 8 && !(such[0].Fertig && such[1].Fertig); runde++)
        {
            _hT!.Von(basis);
            Heben(_hT, such[0].W, such[1].W);
            _gl.Global(_hT, _g);
            var t = _stoff!.Messen(i => _g[i], Vector3.Zero, nur);
            if (runde == 0 && ReferenceEquals(basis, _hSuchStart)) { HandTiefe = t; }
            if (diag) { GD.Print(string.Create(System.Globalization.CultureInfo.InvariantCulture, $"HANDSITZ runde {runde} tiefe {t.L * MeterJeSkelett * 1000:0.0}/{t.R * MeterJeSkelett * 1000:0.0} frei {t.FreiL * MeterJeSkelett * 1000:0.0}/{t.FreiR * MeterJeSkelett * 1000:0.0} mm winkel {Mathf.RadToDeg(such[0].W):0.0}/{Mathf.RadToDeg(such[1].W):0.0} ({t.WoL}; {t.WoR})")); }
            for (var s = 0; s < 2; s++)
            {
                var (tiefe, frei, ell, hand) = s == 0 ? (t.L, t.FreiL, _ellL, _handL) : (t.R, t.FreiR, _ellR, _handR);
                if (such[s].Fertig) { continue; }
                // ohne Stoff in Reichweite: bei 0 Grad (Bewegung) nichts zu tun; gehoben = zu hoch, gesenkt = neben das Bein gerutscht
                if (float.IsNaN(frei) && tiefe <= 0f)
                {
                    if (such[s].W == 0f) { such[s].Fertig = true; continue; }
                    such[s].Weiter(float.NaN, such[s].W > 0f, w => w);
                    continue;
                }
                var e = Fehler(tiefe, frei);
                if (Math.Abs(e) < 0.001f) { such[s].Fertig = true; continue; }
                var schritt = WinkelFuer(_hT, ell, hand, e);
                such[s].Weiter(e, e < 0f, w => w + schritt);
            }
        }
        var (wl, wr) = (such[0].Ende, such[1].Ende);
        _hT!.Von(basis);
        Heben(_hT, wl, wr);
        _gl.Global(_hT, _g);
        var z = _stoff!.Messen(i => _g[i], Vector3.Zero, nur);
        var m = MeterJeSkelett;
        return [(wl, z.L * m, z.FreiL * m), (wr, z.R * m, z.FreiR * m)];
    }

    private Haltung? _hSuchStart;
    private FigurHandSitz.Stoff? _stoff;

    /// <summary>Dauer (ms) der letzten Suche der Handlage beim ersten Sitzen (Pruefung handsitz meldet sie).</summary>
    public static double HandSucheMs { get; private set; }

    /// <summary>Beide Unterarme um den Ellbogen waagrecht (um Welt-Oben) um die Winkel schwenken.</summary>
    private void Schwenken(Haltung h, float wl, float wr)
    {
        var oben = (_skelZuModell.Basis.Inverse() * Vector3.Up).Normalized();
        if (Math.Abs(wl) > 1e-6f) { Drehen(h, _ellL, new Quaternion(oben, wl)); }
        if (Math.Abs(wr) > 1e-6f) { Drehen(h, _ellR, new Quaternion(oben, wr)); }
    }

    /// <summary>Winkel (Bogenmass) um den Ellbogen, der das Handgelenk um <paramref name="meter"/> hebt (Bogen, Unterarm-Laenge).</summary>
    private float WinkelFuer(Haltung h, int ell, int hand, float meter)
    {
        _gl.Global(h, _g);
        var len = (_g[hand].Origin - _g[ell].Origin).Length() * MeterJeSkelett;
        var w = Math.Clamp(meter / Math.Max(0.05f, len), -1f, 1f);
        var max = Mathf.DegToRad(25f);
        return Math.Clamp(w, -max, max);
    }

    /// <summary>Beide Unterarme um den Ellbogen in der senkrechten Ebene durch den Unterarm um die Winkel nach oben drehen.</summary>
    private void Heben(Haltung h, float wl, float wr)
    {
        var oben = (_skelZuModell.Basis.Inverse() * Vector3.Up).Normalized();
        foreach (var (ell, hand, w) in new[] { (_ellL, _handL, wl), (_ellR, _handR, wr) })
        {
            if (Math.Abs(w) < 1e-6f) { continue; }
            _gl.Global(h, _g);
            var arm = _g[hand].Origin - _g[ell].Origin;
            var achse = arm.Cross(oben);
            if (achse.LengthSquared() < 1e-12f) { continue; }
            // positive Drehung um arm x oben hebt die Hand (Rechte-Hand-Regel: arm dreht zu oben)
            Drehen(h, ell, new Quaternion(achse.Normalized(), w));
        }
    }

    /// <summary>A 1.68.0 Teil 18: beide Unterschenkel um <paramref name="winkel"/> (Bogenmass) um das Knie nach vorn strecken, der Fuss
    /// behaelt seine Richtung (die Sohle bleibt waagrecht).</summary>
    private void KnieStrecken(Haltung h, float winkel)
    {
        foreach (var (knie, fuss) in new[] { (_knieL, _fussL), (_knieR, _fussR) })
        {
            _gl.Global(h, _g);
            var b0 = _g[knie].Origin;
            var c0 = _g[fuss].Origin;
            var vorn = (_skelZuModell.Basis.Inverse() * _gang.Vorn).Normalized();
            var achse = (c0 - b0).Cross(vorn).Normalized();
            var q = new Quaternion(achse, winkel);
            if ((q * (c0 - b0)).Dot(vorn) < (c0 - b0).Dot(vorn)) { q = new Quaternion(achse, -winkel); }
            Drehen(h, knie, q);
            Drehen(h, fuss, q.Inverse());
        }
    }

    /// <summary>Knochen <paramref name="i"/> im Skelettraum um <paramref name="q"/> drehen (Kinder drehen mit).</summary>
    private void Drehen(int i, Quaternion q) => Drehen(_h, i, q);

    private void Drehen(Haltung h, int i, Quaternion q)
    {
        _gl.Global(h, _g);
        var e = _gl.Eltern(i);
        var eltern = e < 0 ? Quaternion.Identity : _g[e].Basis.GetRotationQuaternion();
        var selbst = _g[i].Basis.GetRotationQuaternion();
        h.R[i] = (eltern.Inverse() * q * selbst).Normalized();
    }

    /// <summary>P12-873 Fund 3: Hoehe der Koerperachse ueber der Matratze und Verschub zum Kopfende (Meter), gemessen im Bild.</summary>
    private const float LiegeZurueckM = 0.08f, SitzHuefteM = -0.03f;

    /// <summary>
    /// Liegen (Teil 15, Nico 17.12.2026 21:31 MEZ "liegt schraeg"): Sohlen-Mitte, Laengsachse (Sohle -> Kopf) und Bauchseite im
    /// Modellraum. Die Bauchseite steht senkrecht auf der Linie zwischen den Schultern und Hueften (nicht mehr "vorn" der Gangdaten:
    /// die Ruhehaltung ist gegen sie um etwa 18 Grad gedreht, die Figur lag darum um ihre Laengsachse gekippt).
    /// </summary>
    private (Vector3 Sohle, Vector3 Achse, Vector3 Vorn) LiegeAchsen(Transform3D[] g)
    {
        var fussL = _skelZuModell * g[_fussL].Origin;
        var fussR = _skelZuModell * g[_fussR].Origin;
        var sohle = new Vector3((fussL.X + fussR.X) / 2f, 0f, (fussL.Z + fussR.Z) / 2f);
        var achse = ((_skelZuModell * g[_kopfK].Origin) - sohle).Normalized();
        var quer = (_skelZuModell * g[_obenR].Origin) - (_skelZuModell * g[_obenL].Origin)
            + (_skelZuModell * g[_armR].Origin) - (_skelZuModell * g[_armL].Origin);
        quer -= achse * quer.Dot(achse);
        var vorn = quer.LengthSquared() > 1e-10f ? achse.Cross(quer).Normalized() : (_gang.Vorn - (achse * _gang.Vorn.Dot(achse))).Normalized();
        if (vorn.Dot(_gang.Vorn) < 0f) { vorn = -vorn; }
        return (sohle, achse, vorn);
    }

    /// <summary>Tiefster Punkt (gegen die Bauchseite) aller sichtbaren Netze in der Liegehaltung (Endhaltung _hB, gerade Beine).</summary>
    private float LiegeTiefe()
    {
        var g = new Transform3D[_gl.Anzahl];
        _gl.Global(_hB, g);
        var (sohle, _, vorn) = LiegeAchsen(g);
        var tief = 0f;
        foreach (var m in _m.Haut.Concat(_m.Kleidung).Concat(_m.Haar).Where(m => m.Visible && m.Mesh is not null && m.Skin is not null))
        {
            foreach (var h in FigurNetz.HautVon(_m.Skelett, m, null))
            {
                var p = FigurNetz.Gehaeutet(_m.Skelett, h, i => g[i]);
                foreach (var v in h.Punkte) { tief = Math.Min(tief, ((_skelZuModell * p[v]) - sohle).Dot(vorn)); }
            }
        }
        return tief;
    }

    /// <summary>A 1.68.0 Teil 18: tiefster Punkt (y, Datei-Einheiten im Raum des Figur-Knotens) aller sichtbaren Netze in der Haltung _hB
    /// (Sitzen am Boden).</summary>
    /// <summary>Teil 22: ein Punkt der Sohle mit seinen Knochen, Gewichten und Lagen im Raum jedes Knochens (wie das Haeuten).</summary>
    private readonly record struct SohlePunkt(int[] B, float[] W, Vector3[] L);

    private static Vector3 Lage(SohlePunkt p, Transform3D[] g, int dreh = -1, Basis? um = null, Vector3 mitte = default)
    {
        var s = Vector3.Zero;
        for (var i = 0; i < p.B.Length; i++)
        {
            var q = g[p.B[i]] * p.L[i];
            if (p.B[i] == dreh && um is { } b) { q = mitte + (b * (q - mitte)); }
            s += p.W[i] * q;
        }
        return s;
    }

    /// <summary>Teil 22 (Pruefung): Punkte der Sohle beider Fuesse (links, rechts) in Welt-Einheiten in der zuletzt gesetzten Haltung.</summary>
    public (Vector3[] Links, Vector3[] Rechts) SohleWelt()
    {
        if (_sohle is null) { SohleZugabe(); }
        var g = new Transform3D[_gl.Anzahl];
        _gl.Global(_h, g);
        var welt = Knoten.GlobalTransform * _skelZuModell;
        Vector3[] Seite(int s) => _sohle is null ? [] : _sohle[s].Select(p => welt * Lage(p, g)).ToArray();
        return (Seite(0), Seite(1));
    }

    /// <summary>Teil 22: so weit (Datei-Einheiten) liegt die Schuhsohle im entspannten Stehen unter dem Boden (einmal je Figur).</summary>
    private float SohleZugabe()
    {
        if (_sohleZugabe is { } z) { return z; }
        var h = _gl.Neu();
        _gl.Abtasten(FigurBewegungen.Hole("Idle_Loop"), 0f, h);
        var hebung = FigurFusshoehe.Bei(FigurModell.Tabelle().Fuss[_m.Koerper]["Idle_Loop"], 0f);
        var vorher = TiefsterPunkt(h);
        Entspannt(h);
        hebung += vorher - TiefsterPunkt(h);
        var g = new Transform3D[_gl.Anzahl];
        _gl.Global(h, g);
        var tief = float.MaxValue;
        var links = new HashSet<int> { _ballL, _fussL };
        var rechts = new HashSet<int> { _ballR, _fussR };
        var roh = new[] { new List<(Vector3 Modell, SohlePunkt P)>(), new List<(Vector3 Modell, SohlePunkt P)>() };
        foreach (var m in _m.Haut.Concat(_m.Kleidung).Where(m => m.Visible && m.Mesh is not null && m.Skin is not null))
        {
            foreach (var hv in FigurNetz.HautVon(_m.Skelett, m, null))
            {
                var p = FigurNetz.Gehaeutet(_m.Skelett, hv, i => g[i]);
                foreach (var v in hv.Punkte)
                {
                    var k = hv.Knochen[hv.Bo[(v * hv.St) + FigurNetz.Staerkster(hv, v)]];
                    var seite = links.Contains(k) ? 0 : rechts.Contains(k) ? 1 : -1;
                    if (seite < 0) { continue; }
                    var (bs, ws, ls, sw) = (new List<int>(), new List<float>(), new List<Vector3>(), 0f);
                    for (var q = 0; q < hv.St; q++)
                    {
                        var w = hv.We[(v * hv.St) + q];
                        if (w <= 0f) { continue; }
                        var bi = hv.Bo[(v * hv.St) + q];
                        bs.Add(hv.Knochen[bi]);
                        ws.Add(w);
                        ls.Add(hv.Bind[bi] * hv.V[v]);
                        sw += w;
                    }
                    var modell = _skelZuModell * p[v];
                    roh[seite].Add((modell, new SohlePunkt(bs.ToArray(), ws.Select(w => w / sw).ToArray(), ls.ToArray())));
                    tief = Math.Min(tief, modell.Y);
                }
            }
        }
        // je Seite die Punkte bis 6 cm ueber dem tiefsten, auf einem Raster von SohleRasterM (auch in der Hoehe: Ferse und Spitze sind
        // hochgezogen und werden erst tiefster Punkt, wenn der Fuss kippt) je der tiefste; Modell-Einheiten = Datei-Meter
        _sohle = roh.Select(liste =>
        {
            if (liste.Count == 0) { return Array.Empty<SohlePunkt>(); }
            var unten = liste.Min(x => x.Modell.Y);
            return liste.Where(x => x.Modell.Y <= unten + 0.06f)
                .GroupBy(x => ((int)MathF.Floor(x.Modell.X / SohleRasterM), (int)MathF.Floor(x.Modell.Y / SohleRasterM), (int)MathF.Floor(x.Modell.Z / SohleRasterM)))
                .Select(gr => gr.MinBy(x => x.Modell.Y).P).ToArray();
        }).ToArray();
        _sohleZugabe = tief == float.MaxValue ? 0f : Math.Max(0f, -(hebung + tief));
        return _sohleZugabe.Value;
    }

    /// <summary>
    /// Teil 22 (Sammelliste 588, Fund Pruefbilder 4: Schuh beim Gehen bis 55 mm, beim Anhalten bis 86 mm im Boden): die Zehen der
    /// Bewegungsdatei zeigen beim Abrollen und im Ruheschritt nach unten, mit den laengeren Schuhen reicht die Spitze unter den Boden.
    /// Je Fuss: zuerst die Zehen (Ballen-Knochen) um das Ballengelenk hoch drehen, bis die Sohle auf dem Boden liegt (wie ein Fuss beim
    /// Abrollen); liegt dann noch ein Punkt unter dem Boden (Ferse), den Fuss um den Knoechel so drehen, dass der tiefste Punkt am hoechsten
    /// liegt; zuletzt das Bein (Fuss mit seiner Drehung) so weit heben. Die Punkte werden wie beim Haeuten mit allen Gewichten gerechnet.
    /// </summary>
    private void SohleUeberBoden(float boden, float dt)
    {
        if (_sohle is null) { SohleZugabe(); }
        if (_sohle is null) { return; }
        var welt = Knoten.Transform * _skelZuModell;
        var spiel = SohleSpielM * Knoten.Transform.Basis.Y.Length() / Math.Max(_m.Skala, 1e-6f);
        var zuSkel = welt.Basis.Inverse();
        foreach (var (seite, ball, fuss, oben, knie) in new[] { (0, _ballL, _fussL, _obenL, _knieL), (1, _ballR, _fussR, _obenR, _knieR) })
        {
            var punkte = _sohle[seite];
            if (punkte.Length == 0) { continue; }
            _gl.Global(_h, _g);
            // im Skelettraum rechnen: Hoehe ueber dem Boden = Weltlage y
            float Tiefst(int dreh, Basis? um, Vector3 mitte)
            {
                var t = float.MaxValue;
                foreach (var p in punkte) { t = Math.Min(t, (welt * Lage(p, _g, dreh, um, mitte)).Y); }
                return t;
            }
            Vector3 TiefsterPunkt()
            {
                var (t, w) = (float.MaxValue, Vector3.Zero);
                foreach (var p in punkte) { var q = Lage(p, _g); var y = (welt * q).Y; if (y < t) { (t, w) = (y, q); } }
                return w;
            }
            var zehVorher = ZehGrad[seite];
            ZehGrad[seite] = 0f;
            foreach (var (knochen, bis) in SohleDrehFuss ? new[] { (ball, ZehMaxGrad), (fuss, 30f) } : new[] { (ball, ZehMaxGrad) })
            {
                var zehTempo = knochen == ball && !ZehSprungAltFuerPruefung.Value;
                if (Tiefst(-1, null, default) >= boden - spiel)
                {
                    // Teil 24: die Zehen senken sich nur mit der Tempo-Grenze wieder (um die zuletzt benutzte Achse)
                    if (zehTempo && zehVorher > 0f && _zehAchse[seite] != Vector3.Zero)
                    {
                        var rest = Math.Max(0f, zehVorher - (ZehGradJeS * dt));
                        if (rest > 0f)
                        {
                            _h.R[knochen] = (new Quaternion(_zehAchse[seite], Mathf.DegToRad(rest)) * _h.R[knochen]).Normalized();
                            _gl.Global(_h, _g);
                            ZehGrad[seite] = rest;
                        }
                    }
                    break;
                }
                var mitte = _g[knochen].Origin;
                var oben2 = (zuSkel * Vector3.Up).Normalized();
                var achse = (TiefsterPunkt() - mitte).Cross(oben2);
                if (achse.LengthSquared() < 1e-12f) { continue; }
                achse = achse.Normalized();
                // groesster tiefster Punkt ueber dem Winkel (beim Fuss heben sich Ferse und senkt sich die Spitze)
                var (bester, besterWert) = (0f, Tiefst(-1, null, default));
                for (var i = 1; i <= 32; i++)
                {
                    var a = Mathf.DegToRad(bis * i / 32f);
                    var w = Tiefst(knochen, new Basis(achse, a), mitte);
                    if (w > besterWert + 1e-6f) { (bester, besterWert) = (a, w); }
                    if (w >= boden) { break; }
                }
                if (zehTempo)
                {
                    // Teil 24: hoechstens ZehGradJeS je Sekunde mehr oder weniger als im Bild davor; den Rest hebt das Bein
                    var grad = Mathf.RadToDeg(bester);
                    grad = Math.Clamp(grad, Math.Max(0f, zehVorher - (ZehGradJeS * dt)), zehVorher + (ZehGradJeS * dt));
                    bester = Mathf.DegToRad(Math.Min(grad, bis));
                }
                if (bester <= 0f) { continue; }
                var eltern = _gl.Eltern(knochen);
                var elternB = eltern >= 0 ? _g[eltern].Basis.Orthonormalized() : Basis.Identity;
                var achseLokal = (elternB.Inverse() * achse).Normalized();
                _h.R[knochen] = (new Quaternion(achseLokal, bester) * _h.R[knochen]).Normalized();
                _gl.Global(_h, _g);
                if (knochen == ball) { (ZehGrad[seite], _zehAchse[seite]) = (Mathf.RadToDeg(bester), achseLokal); }
            }
            var unten = Tiefst(-1, null, default);
            if (unten < boden - spiel)
            {
                _gl.BeinHalt(_h, _g, oben, knie, fuss, zuSkel * new Vector3(0f, boden - unten, 0f));
            }
        }
    }

    private float GrundTiefe()
    {
        var g = new Transform3D[_gl.Anzahl];
        _gl.Global(_hB, g);
        var tief = float.MaxValue;
        foreach (var m in _m.Haut.Concat(_m.Kleidung).Where(m => m.Visible && m.Mesh is not null && m.Skin is not null))
        {
            foreach (var h in FigurNetz.HautVon(_m.Skelett, m, null))
            {
                var p = FigurNetz.Gehaeutet(_m.Skelett, h, i => g[i]);
                foreach (var v in h.Punkte) { tief = Math.Min(tief, (_skelZuModell * p[v]).Y); }
            }
        }
        return tief == float.MaxValue ? TiefsterPunkt(_hB) : tief;
    }

    private (Basis, Vector3) HaltungLage((Vector3 Ort, float Blick, float AlteGroesse) hl, float skala, bool liegt, float meter,
        (float X1, float Z1, float X2, float Z2)? bett = null)
    {
        var dreh = new Basis(Vector3.Up, hl.Blick - _vornWinkel);
        if (liegt)
        {
            var (vonKopf, bisFuss) = bett is { } bt ? Matratze(hl, bt, meter) : (float.NaN, float.NaN);
            if (!float.IsNaN(vonKopf))
            {
                // P12-881 Fund 3: passt die Figur nicht zwischen Kissen und Bettende (Mann 1,85 m, Matratze 1,73 m), die Knie so
                // weit anwinkeln, wie es fehlt (Hueftgelenk bis Knoechel kuerzer, Fuesse bleiben auf der Linie der Beine)
                var fehlt = (Laenge() * skala) - (bisFuss - vonKopf);
                if (fehlt > 0f) { KnieAnwinkeln(fehlt / skala); }
            }
            // P12-873 Fund 3: die Ruhehaltung steht nicht genau senkrecht (Fuesse vor/hinter dem Becken). Darum wird die Achse
            // Fuesse -> Kopf der Haltung waagrecht gegen den Blick gelegt und die Vorderseite nach oben, statt das Modell starr um
            // 90 Grad zu kippen (sonst hob sich ein Bein ueber die Matratze und das andere hing ueber das Bettende). Die Sohlen-
            // Mitte liegt an der Stelle der Fuesse aus dem Kern.
            _gl.Global(_h, _g);
            var fussL = _skelZuModell * _g[_fussL].Origin;
            var fussR = _skelZuModell * _g[_fussR].Origin;
            var (sohle, achse, vornM) = LiegeAchsen(_g);
            var modell = new Basis(achse, vornM, achse.Cross(vornM));
            var gegenBlick = -new Vector3(MathF.Sin(hl.Blick), 0f, MathF.Cos(hl.Blick));
            var welt0 = new Basis(gegenBlick, Vector3.Up, gegenBlick.Cross(Vector3.Up));
            var lageB = (welt0 * modell.Transposed()).Scaled(new Vector3(skala, skala, skala));
            // Hoehe: der Kern legt die Fuss-Stelle auf die Mittellinie der alten Figur (LiegenRuecken + LiegenUeber ueber der
            // Matratze); die neue Figur liegt mit dem Ruecken auf der Matratze (bis Teil 14 fest 12 cm Koerperachse ueber ihr). Laenge: Kopf zum
            // Kissen um LiegeZurueckM, damit die Fussspitzen nicht ueber das Bettende ragen.
            var matratze = hl.Ort.Y - ((Figur.LiegenRuecken + Figur.LiegenUeber) * hl.AlteGroesse);
            // A 1.66.0 Teil 15 (Nico 17.12.2026 21:31 MEZ: Arm und Gesaess im Boden): die Hoehe nicht mehr fest (12 cm), sondern
            // so, dass der tiefste Punkt von Haut und Kleidung (Ruecken, Gesaess, Arme) genau auf der Matratze liegt
            _liegeTief ??= LiegeTiefe();
            var ort = new Vector3(hl.Ort.X, matratze - (_liegeTief.Value * skala), hl.Ort.Z) + (gegenBlick * (LiegeZurueckM * meter));
            var lage0 = ort - (lageB * sohle);
            if (!float.IsNaN(vonKopf))
            {
                // Fersen bis hoechstens an das Bettende (mit Rand), der Scheitel nicht ueber das Kissen hinaus zum Kopfteil
                var blick = -gegenBlick;
                float Laengs(Vector3 modellPunkt) => ((lageB * modellPunkt) + lage0 - hl.Ort).Dot(blick);
                var kopfM = _skelZuModell * _g[_kopfK].Origin;
                var scheitel = Laengs(kopfM + (achse * Scheitel(_m.Koerper)));
                var ferse = Math.Max(Laengs(fussL - (achse * Sohle(_m.Koerper))), Laengs(fussR - (achse * Sohle(_m.Koerper))));
                var schub = 0f;
                if (ferse > bisFuss) { schub = bisFuss - ferse; }
                if (scheitel + schub < vonKopf) { schub = vonKopf - scheitel; }
                lage0 += blick * schub;
                LiegeMass = (scheitel + schub, ferse + schub, vonKopf, bisFuss);
            }
            return (lageB, lage0);
        }
        _gl.Global(_h, _g);
        // Gesaess: tiefste Stelle unter den Oberschenkeln (Mitte der Huefte bis Knie), Knie = Anfang Unterschenkel
        var obenL = _skelZuModell * _g[_obenL].Origin;
        var obenR = _skelZuModell * _g[_obenR].Origin;
        var knieL = _skelZuModell * _g[_knieL].Origin;
        var knieR = _skelZuModell * _g[_knieR].Origin;
        var huefte = (obenL + obenR) / 2f;
        var knie = (knieL + knieR) / 2f;
        // Abstand Knochen bis Unterseite des Gesaesses: 5 % der Figurhoehe (Datei), gemessen an UBC Mann/Frau im Sitzen
        var gesaess = Math.Min(huefte.Y, knie.Y) - (0.05f * _m.DateiHoehe);
        var welt = dreh.Scaled(new Vector3(skala, skala, skala));
        var vorn = new Vector3(MathF.Sin(hl.Blick), 0, MathF.Cos(hl.Blick));
        var sitzHoehe = hl.Ort.Y + ((Figur.SitzUnten + Figur.SitzSpalt) * hl.AlteGroesse);
        // P12-873 Fund 4: der Kern legt die Sitzstelle fuer die alte Figur (kurze Oberschenkel); die Knie dorthin gelegt, sass die
        // neue Figur 20-30 cm zu weit hinten (Gesaess in und hinter der Lehne, gemessen am Sessel und am PC-Stuhl). Jetzt liegt
        // die Huefte an der Sitzstelle (SitzHuefteM vor ihr), die Knie ragen nach vorn so weit wie die Oberschenkel lang sind.
        var huefteZiel = hl.Ort + (vorn * (SitzHuefteM * meter));
        var k = welt * huefte;
        var lage = new Vector3(huefteZiel.X - k.X, sitzHoehe - (gesaess * skala), huefteZiel.Z - k.Z);
        return (welt, lage);
    }
}
