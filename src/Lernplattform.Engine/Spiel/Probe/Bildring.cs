namespace Lernplattform.Core.Spiel.Probe;

/// <summary>
/// Welle A 1.21.0 (Weisung P12-459, Nico 1a): Buchfuehrung des Rings aus <see cref="Zahl"/> festen Bildern der 3D-Flaeche
/// (<c>GlFlaeche</c> in der App). Der Oberflaechen-Faden zeichnet ein Bild in einen freien Platz und schickt es; der Faden des
/// Bildschirms zeigt immer das neueste geschickte Bild ohne Kopie. Ein Platz wird erst wieder beschrieben, wenn der Bildschirm
/// ihn nicht mehr liest: das zuletzt gezeigte Bild bleibt gesperrt, bis ein neueres gezeigt wird; dann bekommt es einen Zaun
/// (Grafikkarte), auf den das naechste Zeichnen in diesen Platz wartet. Ein geschicktes, aber nie gezeigtes Bild (der Bildschirm
/// war langsamer) wird sofort wieder frei. Nur Zahlen und Griffe (Zaun als Zahl), kein OpenGL: so in Tests pruefbar.
/// </summary>
public sealed class Bildring
{
    /// <summary>Feste Zahl der Bilder im Ring.</summary>
    public const int Zahl = 3;

    private enum Lage
    {
        Frei,
        Gesendet,
        Gezeigt,
    }

    /// <summary>Ein geschicktes Bild: Platz, Textur, Groesse in Bildpunkten, Erzeugung der Textur und Zaun „fertig gezeichnet“.</summary>
    public readonly record struct Bild(int Platz, int Textur, int Breite, int Hoehe, long Erzeugung, nint Zaun);

    private readonly object _sperre = new();
    private readonly Lage[] _lage = new Lage[Zahl];
    private readonly nint[] _freiZaun = new nint[Zahl];
    private readonly List<nint> _wegwerfen = [];
    private Bild? _neu;
    private Bild? _aktuell;
    private int _zuletztGeschrieben = -1;
    private string? _fehler;

    /// <summary>
    /// Oberflaechen-Faden: freien Platz waehlen (der Reihe nach nach dem zuletzt beschriebenen). Rueckgabe Platz (-1 = keiner frei,
    /// kann mit 3 Plaetzen nicht vorkommen) und der Zaun, auf den vor dem Zeichnen zu warten ist (0 = keiner); der Zaun gehoert ab
    /// jetzt dem Aufrufer (warten und loeschen). A 1.53.2 (Weisung B-06 / P12-702 Punkt 1): <paramref name="ausser"/> = Platz eines
    /// Bilds, das die Grafikkarte noch zeichnet und das noch nicht geschickt ist (Vulkan zeichnet zwei Bilder ueberlappend); er
    /// wird nie gewaehlt (-1 = keiner).
    /// </summary>
    public (int Platz, nint Zaun) Waehlen(int ausser = -1)
    {
        lock (_sperre)
        {
            for (var i = 1; i <= Zahl; i++)
            {
                var p = (_zuletztGeschrieben + i + Zahl) % Zahl;
                if (_lage[p] == Lage.Frei && p != ausser)
                {
                    var zaun = _freiZaun[p];
                    _freiZaun[p] = 0;
                    return (p, zaun);
                }
            }
            return (-1, 0);
        }
    }

    /// <summary>Oberflaechen-Faden: fertiges Bild schicken. Ein noch nicht gezeigtes Bild davor wird frei (sein Zaun weggeworfen).</summary>
    public void Senden(Bild bild)
    {
        lock (_sperre)
        {
            if (_neu is { } alt)
            {
                _lage[alt.Platz] = Lage.Frei;
                if (alt.Zaun != 0)
                {
                    _wegwerfen.Add(alt.Zaun);
                }
            }
            _lage[bild.Platz] = Lage.Gesendet;
            _zuletztGeschrieben = bild.Platz;
            _neu = bild;
        }
    }

    /// <summary>
    /// Faden des Bildschirms, zu Beginn seines Zeichnens: neuestes Bild uebernehmen. Gibt es ein neues, wird das bisher gezeigte
    /// frei mit einem frischen Zaun (<paramref name="zaunAnlegen"/>: nach allem, was der Bildschirm bisher gezeichnet hat).
    /// Rueckgabe: zu zeichnendes Bild (null = noch keins) und ob es neu ist (dann vorher auf seinen Zaun warten).
    /// </summary>
    public (Bild? Bild, bool Neu) Uebernehmen(Func<nint> zaunAnlegen)
    {
        lock (_sperre)
        {
            if (_neu is not { } n)
            {
                return (_aktuell, false);
            }
            if (_aktuell is { } alt && alt.Platz != n.Platz)
            {
                _lage[alt.Platz] = Lage.Frei;
                _freiZaun[alt.Platz] = zaunAnlegen();
            }
            _lage[n.Platz] = Lage.Gezeigt;
            _aktuell = n;
            _neu = null;
            return (n, true);
        }
    }

    /// <summary>Welle Grafik G2b: liegt ein geschicktes, noch nicht gezeigtes Bild bereit?</summary>
    public bool HatNeues
    {
        get
        {
            lock (_sperre)
            {
                return _neu is not null;
            }
        }
    }

    /// <summary>Zaeune, die niemand mehr braucht (vom Faden des Bildschirms zu loeschen, solange sein Zeichenkontext gilt).</summary>
    public nint[] Wegwerfen()
    {
        lock (_sperre)
        {
            var z = _wegwerfen.ToArray();
            _wegwerfen.Clear();
            return z;
        }
    }

    /// <summary>Alle noch offenen Zaeune (beim Abbau; Zaeune gelten in beiden Kontexten derselben Gruppe).</summary>
    public nint[] AlleZaeune()
    {
        lock (_sperre)
        {
            var z = new List<nint>(_wegwerfen);
            z.AddRange(_freiZaun.Where(f => f != 0));
            if (_neu is { Zaun: not 0 } n)
            {
                z.Add(n.Zaun);
            }
            _wegwerfen.Clear();
            Array.Clear(_freiZaun);
            _neu = null;
            return [.. z];
        }
    }

    /// <summary>Faden des Bildschirms meldet einen Fehler (die Flaeche wechselt dann fuer die Sitzung auf den alten Weg).</summary>
    public void FehlerMelden(string fehler)
    {
        lock (_sperre)
        {
            _fehler ??= fehler;
        }
    }

    /// <summary>Gemeldeter Fehler (null = keiner).</summary>
    public string? Fehler
    {
        get
        {
            lock (_sperre)
            {
                return _fehler;
            }
        }
    }

    /// <summary>Nur Tests und Bericht: Lage eines Platzes als Text (frei, gesendet, gezeigt).</summary>
    public string LageText(int platz)
    {
        lock (_sperre)
        {
            return _lage[platz] switch
            {
                Lage.Frei => "frei",
                Lage.Gesendet => "gesendet",
                _ => "gezeigt",
            };
        }
    }
}

/// <summary>Welle A 1.21.0: Regeln, wann die 3D-Flaeche den alten Weg nehmen muss (ohne OpenGL pruefbar).</summary>
public static class Ausgabewahl
{
    /// <summary>Grund fuer den alten Weg, wenn Avalonia keine Texturen teilt (null = Ring moeglich).</summary>
    public static string? OhneTeilen(bool teilenDa, bool geteilterKontext) =>
        !teilenDa ? "Avalonia teilt keine Texturen (Zeichnen ohne OpenGL, z. B. Metal oder Software)"
        : !geteilterKontext ? "Avalonia legt keinen geteilten Kontext an"
        : null;

    /// <summary>
    /// Lauf 1306 (Start-Test): wo der alte Weg die erwartete Ausgabe ist. Windows: Avalonia zeichnet dort ueber ANGLE und
    /// Direct3D 11 und teilt nur Bildspeicher, keinen Kontext (Grund „kein geteilter Kontext“). macOS: Metal oder ohne
    /// OpenGL. Ueberall sonst (Linux, Android) muss der Ring zeichnen; jeder andere Grund ist ein Fehler.
    /// </summary>
    public static bool AlterWegErwartet(string grund, bool windows, bool macos) =>
        (windows && grund == OhneTeilen(true, false))
        || (macos && (grund == OhneTeilen(false, false) || grund == OhneTeilen(true, false)));

    /// <summary>Grund fuer den alten Weg, wenn Zaun-Befehle fehlen (null = Ring moeglich): ab OpenGL ES 3.0 bzw. OpenGL 3.2.</summary>
    public static string? OhneZaun(bool es, int major, int minor, bool befehleDa) =>
        (es ? major < 3 : major < 3 || (major == 3 && minor < 2)) ? "OpenGL zu alt für Zaun-Befehle (" + (es ? "ES " : "") + major + "." + minor + ")"
        : !befehleDa ? "Zaun-Befehle fehlen im Treiber"
        : null;
}
