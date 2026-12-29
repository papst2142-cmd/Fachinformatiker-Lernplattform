using System.Globalization;
using Godot;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.GodotTeil;
using Lernplattform.GodotEngine;

namespace Lernplattform.GodotSpiel;

/// <summary>
/// A 1.58.3 (Weisung P12-827, Kurzplan in Meldung P3-15, Chat P12-842 Frage 4 = a): Rueckschritt-Bilderprobe. Mit
/// <c>--bilderprobe &lt;liste&gt; &lt;ordner&gt; [--fest kein|ostern|halloween|weihnachten] [--jahreszeit fruehling|sommer|herbst|winter]
/// [--stufe niedrig|mittel]</c> rechnet der Godot-Teil die Stadt mit diesem Fest und dieser Jahreszeit, legt in einem leeren
/// Ordner (<c>&lt;ordner&gt;/spiel</c>) eine Figur an und macht je Zeile der Liste ein Bild ohne Bedienelemente. Alles ist fest,
/// damit zwei Laeufe desselben Stands bildgleich sind: Uhr je Zeile, Bildtakt fest 1/60 s (Verkehr, Zug und Leute laufen in
/// festen Schritten, <see cref="BewegtTakt"/>), feste Wartezeit je Bild. <c>werkzeuge/godot/bilderprobe.py</c> vergleicht die
/// Bilder mit denen der Vorversion. Gegenprobe <c>--bilderprobe-gegenprobe</c>: ohne Autos und Festgestalten (muss als Abweichung erscheinen).
/// Listenzeile: <c>name ort x z drehung abstand neigung uhr [zug anteil]</c>; ort = <c>xz</c> (dann x z), <c>ort:&lt;id&gt;</c> (Tuer des
/// Orts), <c>park:&lt;n&gt;</c> (Mitte des n-ten Parks) oder <c>mitte</c> (Mitte der Stadt); x z sind dann ein Versatz.
/// </summary>
public partial class Haupt
{
    /// <summary>Bilder vor dem ersten Bild (Stadt, Kacheln und Licht stehen) und Bilder je Bild.</summary>
    private const int BpVorlauf = 300, BpJeBild = 60;

    private static string[]? _bpArgs;
    private int _bpBild = -1, _bpNr, _bpWarte;
    private string[][] _bpListe = [];
    private string _bpOrdner = "";
    private bool _bpZugGerufen;

    /// <summary>Laeuft die Bilderprobe (Schalter <c>--bilderprobe</c>)?</summary>
    private static bool BilderprobeAn => BpArgs().Length > 0;

    private static string[] BpArgs()
    {
        if (_bpArgs is null)
        {
            var a = AlleArgs();
            var i = Array.IndexOf(a, "--bilderprobe");
            _bpArgs = i >= 0 && i + 2 < a.Length ? [a[i + 1], a[i + 2]] : [];
        }
        return _bpArgs;
    }

    private static string? BpWert(string schalter)
    {
        var a = AlleArgs();
        var i = Array.IndexOf(a, schalter);
        return i >= 0 && i + 1 < a.Length ? a[i + 1] : null;
    }

    /// <summary>Fest der Stadt: in der Bilderprobe nach <c>--fest</c>, sonst wie bisher fest Weihnachten.</summary>
    private static string? BilderprobeFest() => !BilderprobeAn ? Festzeit.Weihnachten : BpWert("--fest") switch
    {
        null or "weihnachten" => Festzeit.Weihnachten,
        "kein" => null,
        "ostern" => Festzeit.Ostern,
        "halloween" => Festzeit.Halloween,
        var w => throw new ArgumentException("--fest unbekannt: " + w),
    };

    /// <summary>Jahreszeit der Stadt: in der Bilderprobe nach <c>--jahreszeit</c>, sonst wie bisher fest Winter.</summary>
    private static Jahreszeit BilderprobeJahreszeit() => !BilderprobeAn ? Jahreszeit.Winter : BpWert("--jahreszeit") switch
    {
        null or "winter" => Jahreszeit.Winter,
        "fruehling" => Jahreszeit.Fruehling,
        "sommer" => Jahreszeit.Sommer,
        "herbst" => Jahreszeit.Herbst,
        var w => throw new ArgumentException("--jahreszeit unbekannt: " + w),
    };

    /// <summary>Bildtakt: in der Bilderprobe fest 1/60 s (gleiche Lagen bei jeder Rechnergeschwindigkeit).</summary>
    private static double BilderprobeTakt(double delta) => BilderprobeAn ? 1.0 / 60 : delta;

    /// <summary>Nach dem Aufbau: Figur im leeren Ordner anlegen und als Spiel nehmen (Fest und Jahreszeit der Probe).</summary>
    private void BilderprobeStarten()
    {
        if (!BilderprobeAn)
        {
            return;
        }
        try
        {
            _bpOrdner = BpArgs()[1];
            _bpListe = [.. File.ReadAllLines(BpArgs()[0]).Select(z => z.Trim()).Where(z => z.Length > 0 && !z.StartsWith('#'))
                .Select(z => z.Split(' ', StringSplitOptions.RemoveEmptyEntries))];
            var ordner = Path.Combine(_bpOrdner, "spiel");
            if (Directory.Exists(ordner))
            {
                throw new InvalidOperationException("Ordner fuer das Spiel nicht leer: " + ordner);
            }
            Directory.CreateDirectory(ordner);
            var fest = BilderprobeFest();
            var jahreszeit = BilderprobeJahreszeit();
            var g = SpielGrundlage.Laden(Quelle.Lesen);
            var anlegen = SpielAnbindung.Oeffnen(ordner, "PC", g, () => fest, () => jahreszeit);
            anlegen.Verwaltung.NeuerLauf(1);
            anlegen.Verwaltung.Ablauf!.Profil("Bilderprobe", new PyObjekt { { "haut", "hell" }, { "frisur", "kurz" }, { "haarfarbe", "schwarz" }, { "oberteil", "cyan" }, { "kreis", "cyan" } }, Ereignisse.Normal);
            anlegen.Beenden();
            _kern = SpielAnbindung.Oeffnen(ordner, "PC", g, () => fest, () => jahreszeit);
            if (_kern.Spiel is not { } spiel)
            {
                throw new InvalidOperationException("kein Spiel: " + _kern.NurAnsehen);
            }
            spiel.FreiHalt();
            _bpBild = 0;
            GD.Print($"BILDERPROBE start {_bpListe.Length} Bilder, Fest {fest ?? "kein"}, Jahreszeit {jahreszeit}, Stufe {Grafik.StufenNamen[Math.Clamp(_g.Stufe, 0, 3)]}");
        }
        catch (Exception f)
        {
            BilderprobeEnde("FEHLER " + f.GetType().Name + " " + f.Message);
        }
    }

    private void BilderprobeEnde(string zeile)
    {
        GD.Print("BILDERPROBE " + zeile);
        _bpBild = -1;
        GodotEnde.Beenden(GetTree(), zeile.StartsWith("FEHLER", StringComparison.Ordinal) ? 1 : 0);
    }

    /// <summary>Gegenprobe der Bilderprobe: Autos und Festgestalten nicht zeichnen.</summary>
    private static bool BilderprobeGegenprobe => BilderprobeAn && AlleArgs().Contains("--bilderprobe-gegenprobe");

    /// <summary>S 0.82.0 (Weisung P12-959, WG-01 Frage 2a): nur die Stadt zeigen (ohne Figur, Bewegtes, Leute und Durchsicht),
    /// fuer den Bildvergleich mit dem Godot-Werkzeug (StadtBild.NurStadt). Ohne den Schalter unveraendert.</summary>
    private static bool BilderprobeNurStadt => BilderprobeAn && AlleArgs().Contains("--nur-stadt");

    /// <summary>Ohne Bedienelemente und Tafel zeichnen (nur die Stadt).</summary>
    private bool BilderprobeOhneTafel => _bpBild >= 0;

    /// <summary>Je Bild (aus <see cref="SpielHakenTakt"/>): Kamera setzen, warten, Bild speichern.</summary>
    private void BilderprobeSchritt()
    {
        if (_bpBild < 0 || _kern?.Spiel is not { } sp || _kameraFuehrung is not { } f)
        {
            return;
        }
        _bpBild++;
        if (_tafelEbeneSpiel is not null)
        {
            _tafelEbeneSpiel.Visible = false;
        }
        foreach (var ebene in GetChildren().OfType<CanvasLayer>())
        {
            ebene.Visible = false;
        }
        if (BilderprobeNurStadt)
        {
            NurStadtZeigen();
        }
        if (_bpBild < BpVorlauf)
        {
            return;
        }
        if (_bpNr >= _bpListe.Length)
        {
            File.WriteAllLines(Path.Combine(_bpOrdner, "bilder.txt"), _bpListe.Select(e => e[0] + ".png"));
            BilderprobeEnde("OK " + _bpListe.Length + " Bilder");
            return;
        }
        var e = _bpListe[_bpNr];
        float F(int n) => float.Parse(e[n], CultureInfo.InvariantCulture);
        var (x, z) = BpOrt(sp.Szene, e[1], F(2), F(3));
        var k = f.Aktuell;
        Tageslicht.FesteUhr = int.Parse(e[7], CultureInfo.InvariantCulture);
        k.Bereich = (2f, 80f);
        k.NeigungBereich = (0f, 90f);
        k.Setzen(x, z);
        k.ZielY = sp.Szene.BodenHoehe(x, z);
        k.Drehung = F(4);
        k.Neigung = F(6);
        if (Math.Abs(k.Abstand - F(5)) > 0.01f)
        {
            k.Zoomen(k.Abstand / F(5));
        }
        if (e.Length > 8 && e[8] == "zug" && sp.Szene.Zug is { } bahn)
        {
            if (!_bpZugGerufen)
            {
                sp.StundenzugJetzt();
                _bpZugGerufen = true;
                _bpWarte = 0;
                return;
            }
            // Bild, sobald die Front des Zugs um den Anteil seiner Laenge hinter dem Punkt ist (feste Schritte: immer dieselbe Lage)
            var (w, _) = bahn.WegBei(new System.Numerics.Vector2(x, z));
            var ziel = w + (bahn.Laenge * float.Parse(e.Length > 9 ? e[9] : "0.5", CultureInfo.InvariantCulture));
            if ((Bewegt?.ZugVorne is not { } vorne || vorne < ziel) && ++_bpWarte < 20000)
            {
                return;
            }
        }
        else if (++_bpWarte < BpJeBild)
        {
            // A 1.66.1 (Weisung GU-29 Punkt 1, Beleg "Wege bildgleich"): mit --bilderprobe-durchsicht ist das Haus, das der Kamera am
            // naechsten im Bild steht, durchsichtig (wie im Start-Test-Schritt "Durchsicht"); seit A 1.67.9 Satz "durchsicht" (ohne
            // discard gegen --durch-discard und --ohne-durchsicht)
            if (AlleArgs().Contains("--bilderprobe-durchsicht"))
            {
                _durchErzwungen = DpHausWaehlen() ?? "";
            }
            return;
        }
        var datei = Path.Combine(_bpOrdner, e[0] + ".png");
        GetViewport().GetTexture().GetImage().SavePng(datei);
        GD.Print(string.Create(CultureInfo.InvariantCulture, $"BILDERPROBE {e[0]} durch {DurchsichtZahl} {_durchErzwungen ?? "-"} weg {(DurchDiscard ? "discard" : "ohne-discard")} ziel {x:F2} {z:F2} abst {k.Abstand:F2} neig {k.Neigung:F1} dreh {k.Drehung:F0} uhr {Tageslicht.FesteUhr} kacheln {string.Join(",", _geladen.Order())} zeit {_zeit:R} kamera {_kamera.GlobalTransform} fov {_kamera.Fov:R} nah {_kamera.Near:R} proj {_kamera.Projection} frustum {_kamera.Size:R}/{_kamera.FrustumOffset} licht {string.Join(";", (_lichtSpiel ?? _d!.LichtUm(_minute)).Select(v => v.ToString("R", CultureInfo.InvariantCulture)))}"));
        _bpNr++;
        _bpWarte = 0;
        _bpZugGerufen = false;
    }

    /// <summary>Ort einer Listenzeile (siehe Klasse) plus Versatz.</summary>
    private static (float X, float Z) BpOrt(StadtSzene s, string ort, float dx, float dz)
    {
        var (x, z) = ort switch
        {
            "xz" => (0f, 0f),
            "mitte" => (s.Breite / 2, s.Tiefe / 2),
            _ when ort.StartsWith("ort:", StringComparison.Ordinal) => s.Ort(ort[4..]) is { } o ? (o.TuerX, o.TuerZ)
                : throw new ArgumentException("Ort unbekannt: " + ort),
            _ when ort.StartsWith("park:", StringComparison.Ordinal) => s.Parks.ElementAtOrDefault(int.Parse(ort[5..], CultureInfo.InvariantCulture)) is var (x1, z1, x2, z2) && x2 > x1
                ? ((x1 + x2) / 2, (z1 + z2) / 2) : throw new ArgumentException("Park unbekannt: " + ort),
            _ => throw new ArgumentException("Ort unbekannt: " + ort),
        };
        return (x + dx, z + dz);
    }
}
