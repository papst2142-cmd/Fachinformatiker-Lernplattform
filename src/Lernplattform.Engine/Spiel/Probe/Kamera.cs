using System.Numerics;

namespace Lernplattform.Core.Spiel.Probe;

/// <summary>
/// Kamera der 3D-Stichprobe: schaut schraeg von oben auf einen Zielpunkt am Boden (Y = 0).
/// Ziehen verschiebt das Ziel am Boden, Zoomen aendert den Abstand. Matrizen mit
/// System.Numerics (Zeilenvektoren); die Speicherfolge passt so ohne Umdrehen zu GLSL
/// (<c>uMvp * vec4(p, 1)</c>).
/// </summary>
public sealed class Kamera
{
    /// <summary>Naechster Abstand: 2 (Nachtrag 1 zu P7-12: die Figur ist jetzt 1,8 m = 0,36 hoch, vorher 5 bei 1,24).</summary>
    public const float AbstandMin = 2f;
    public const float AbstandMax = 40f;

    public Kamera(float zielX, float zielZ, float abstand)
    {
        ZielX = zielX;
        ZielZ = zielZ;
        Abstand = Math.Clamp(abstand, AbstandMin, AbstandMax);
    }

    /// <summary>
    /// Welle A 0.80.0 (Weisung P12-268, Nico Antworten 1 und 3): erlaubter Bereich des Abstands. Ohne Angabe wie bisher
    /// <see cref="AbstandMin"/> bis <see cref="AbstandMax"/> (Werkzeug, Innenraeume); die Spielkamera draussen nimmt
    /// <c>SpielKamera.AbstandMin</c> bis <c>SpielKamera.AbstandMax</c> (Lernplattform.Core). Setzen holt den Abstand in den Bereich.
    /// </summary>
    public (float Min, float Max) Bereich
    {
        get => _bereich;
        set
        {
            var min = Math.Clamp(value.Min, AbstandMin, AbstandMax);
            _bereich = (min, Math.Clamp(value.Max, min, AbstandMax));
            Abstand = Math.Clamp(Abstand, _bereich.Min, _bereich.Max);
        }
    }

    private (float Min, float Max) _bereich = (AbstandMin, AbstandMax);

    /// <summary>
    /// Welle A 0.80.0 (Nico Antwort 2): erlaubter Bereich der Neigung in Grad. Ohne Angabe 0 bis 90 (Werkzeug, Innenraeume:
    /// dort setzt nur der Code die Neigung, keine Grenze greift); die Spielkamera draussen nimmt 35 bis 70.
    /// </summary>
    public (float Min, float Max) NeigungBereich
    {
        get => _neigungBereich;
        set
        {
            _neigungBereich = (value.Min, Math.Max(value.Min, value.Max));
            _neigung = Math.Clamp(_neigung, _neigungBereich.Min, _neigungBereich.Max);
        }
    }

    private (float Min, float Max) _neigungBereich = (0f, 90f);

    /// <summary>
    /// Nur fuer Messungen (Start-Test, Leistungsprobe): Abstand voruebergehend frei von <see cref="AbstandMin"/> bis
    /// <see cref="AbstandMax"/> (Gesamtansicht, feste Messabstaende); beim Ende kommt der vorige Bereich zurueck (der Abstand
    /// wird dabei in ihn geholt). Sonst wuerden Messungen der Gesamtansicht still bei 9 messen.
    /// </summary>
    public IDisposable MessungFrei()
    {
        var vorher = Bereich;
        Bereich = (AbstandMin, AbstandMax);
        _messungen++;
        return new Zurueck(() =>
        {
            _messungen--;
            Bereich = vorher;
        });
    }

    private int _messungen;

    /// <summary>
    /// Welle A 0.97.0 (Weisung P12-312 Punkt 1): eine Messung haelt den Bereich gerade frei (<see cref="MessungFrei"/>); dann
    /// setzt die Spielflaeche den Bereich drinnen nicht neu (die Messung misst ihre festen Abstaende).
    /// </summary>
    public bool MessungLaeuft => _messungen > 0;

    private sealed class Zurueck(Action ende) : IDisposable
    {
        private Action? _ende = ende;

        public void Dispose()
        {
            _ende?.Invoke();
            _ende = null;
        }
    }

    /// <summary>
    /// Welle Grafik G2b (A 1.45.0, Weisung P12-567, Nico 2a): Kopie fuer den Zeichen-Strang. Rechnet die Oberflaeche gerade lange
    /// (langer Tipp), zeichnet der Zeichen-Strang Zwischenbilder mit dieser Kopie (die Kamera laeuft weiter, ohne dass zwei Faeden
    /// dieselbe Kamera aendern). Einmal angelegt, danach je Bild nur <see cref="ZustandVon"/> (kein neuer Speicher je Bild).
    /// </summary>
    public Kamera Kopie() => (Kamera)MemberwiseClone();

    /// <summary>
    /// Welle Grafik G2b: allen veraenderlichen Zustand von <paramref name="k"/> uebernehmen (wie <see cref="Kopie"/>, ohne neuen
    /// Speicher). Test <c>ZeichenStrangTests.KameraZustandVollstaendig</c> prueft, dass kein Feld fehlt.
    /// </summary>
    public void ZustandVon(Kamera k)
    {
        _bereich = k._bereich;
        _neigungBereich = k._neigungBereich;
        _messungen = k._messungen;
        ZielX = k.ZielX;
        ZielZ = k.ZielZ;
        ZielY = k.ZielY;
        Abstand = k.Abstand;
        _neigung = k._neigung;
        Drehung = k.Drehung;
        _ichBlickfeld = k._ichBlickfeld;
        _ichAnteil = k._ichAnteil;
        IchGesperrt = k.IchGesperrt;
        _ichZiel = k._ichZiel;
        IchErlaubt = k.IchErlaubt;
        IchMitSchulter = k.IchMitSchulter;
        IchAuge = k.IchAuge;
        _ichNeigung = k._ichNeigung;
        _ichNeigungBereich = k._ichNeigungBereich;
        Versatz = k.Versatz;
        HangBoden = k.HangBoden;
        (_hangGelaende, _hangZiel, _hangDrehung, _hangNeigung, _hangAbstandWunsch, _hangVersatz, _hangAbstand, _hangNeigungSicht) =
            (k._hangGelaende, k._hangZiel, k._hangDrehung, k._hangNeigung, k._hangAbstandWunsch, k._hangVersatz, k._hangAbstand, k._hangNeigungSicht);
    }

    /// <summary>Welle Grafik G2b: nur das Ziel (X, Y, Z) von <paramref name="k"/> uebernehmen (Kamera folgte im Zwischenbild).</summary>
    public void ZielVon(Kamera k)
    {
        ZielX = k.ZielX;
        ZielZ = k.ZielZ;
        ZielY = k.ZielY;
    }

    public float ZielX { get; private set; }

    public float ZielZ { get; private set; }

    public float Abstand { get; private set; }

    /// <summary>
    /// Neigung ueber dem Boden in Grad. S 0.7.0 (Weisung P12-45, Plan P12-26b Abschnitt 9): setzbar, damit das
    /// Stadtbau-Werkzeug die Kamera kippen kann; das Spiel setzt sie nur beim Anlegen (unveraendert).
    /// </summary>
    public float Neigung
    {
        get => _neigung;
        set => _neigung = Math.Clamp(value, _neigungBereich.Min, _neigungBereich.Max);
    }

    private float _neigung = 52f;

    /// <summary>Welle A 0.80.0: um <paramref name="grad"/> neigen (positiv = steiler), immer im <see cref="NeigungBereich"/>.</summary>
    public void Neigen(float grad) => Neigung += grad;

    /// <summary>Drehung um die Hochachse in Grad (0 = Blick nach -Z), W4: per zwei Finger oder Tasten Q/E.</summary>
    public float Drehung { get; set; } = 0f;

    public float Sichtfeld { get; init; } = 40f;

    // ---- Welle A 1.1.0 (Sammelliste 409, Weisung P12-328 Punkt 2): Blickfeld der Ich-Sicht ---------------------------------

    /// <summary>Welle A 1.1.0: kleinstes Blickfeld der Ich-Sicht (waagrecht, Grad).</summary>
    public const float IchBlickfeldMin = 60f;

    /// <summary>Welle A 1.1.0: groesstes Blickfeld der Ich-Sicht (waagrecht, Grad).</summary>
    public const float IchBlickfeldMax = 110f;

    /// <summary>
    /// Vorgabe des Blickfelds der Ich-Sicht (waagrecht, Grad). Welle A 1.1.0: 90; Welle A 1.2.0 (Weisung P12-332, Nico 2c): 75,
    /// das Ende eines Flurs rueckt naeher, der Flur wirkt nicht mehr so lang.
    /// </summary>
    public const float IchBlickfeldVorgabe = 75f;

    /// <summary>
    /// Welle A 1.1.0 (Weisung P12-328): Blickfeld der Ich-Sicht waagrecht in Grad (60 bis 110, Vorgabe <see cref="IchBlickfeldVorgabe"/>). Die normale Kamera
    /// bleibt bei <see cref="Sichtfeld"/> (40 Grad senkrecht); beim Uebergang gleitet das Blickfeld mit dem Anteil der Ich-Sicht.
    /// </summary>
    public float IchBlickfeld
    {
        get => _ichBlickfeld;
        set => _ichBlickfeld = Math.Clamp(value, IchBlickfeldMin, IchBlickfeldMax);
    }

    private float _ichBlickfeld = IchBlickfeldVorgabe;

    /// <summary>
    /// Welle A 1.1.0: senkrechtes Sichtfeld (Grad) zu einem waagrechten Blickfeld <paramref name="waagrecht"/> bei dem
    /// Seitenverhaeltnis <paramref name="seiten"/> (Breite durch Hoehe). Im Hochformat gilt das Blickfeld fuer die lange
    /// (senkrechte) Seite, sonst wuerde das Bild nach oben und unten uebermaessig weit.
    /// </summary>
    public static float IchSenkrecht(float waagrecht, float seiten) =>
        2f * MathF.Atan(MathF.Tan(waagrecht * MathF.PI / 360f) / Math.Max(seiten, 1f)) * 180f / MathF.PI;

    /// <summary>Welle A 1.1.0: senkrechtes Sichtfeld jetzt (normale Kamera, Ich-Sicht oder der Weg dazwischen).</summary>
    public float SichtfeldJetzt(float seiten) =>
        IchAnteilBild <= 0f ? Sichtfeld : Sichtfeld + ((IchSenkrecht(IchBlickfeld, seiten) - Sichtfeld) * IchAnteilBild);

    /// <summary>Grenzen fuer das Ziel (Welt), damit man die Stadt nicht verliert.</summary>
    public (float X1, float Z1, float X2, float Z2) Grenzen { get; init; } = (-100, -100, 100, 100);

    /// <summary>
    /// Welle A 0.66.0 (Gelaende): Hoehe des Ziels (die Kamera schaut auf die Figur auf dem Huegel); ohne Gelaende 0, dann
    /// ist alles wie vorher.
    /// </summary>
    public float ZielY { get; set; }

    public Vector3 Ziel => new(ZielX, ZielY, ZielZ);

    /// <summary>Auge der normalen Kamera (schraeg von oben auf das Ziel), ohne Ich-Sicht.</summary>
    private Vector3 AugeNormal
    {
        get
        {
            var a = AbstandSicht;
            var n = _hangNeigungSicht * MathF.PI / 180f;
            var d = Drehung * MathF.PI / 180f;
            var waagrecht = a * MathF.Cos(n);
            return Ziel + new Vector3(MathF.Sin(d) * waagrecht, a * MathF.Sin(n), MathF.Cos(d) * waagrecht);
        }
    }

    // ---- Welle A 0.92.0 (Weisung P12-301, Kurzplan P12-181): Ich-Sicht ------------------------------------------------------

    /// <summary>
    /// Welle A 0.92.0: Anteil der Ich-Sicht, 0 = normale Kamera, 1 = Auge im Kopf der Figur (<see cref="IchAuge"/>). Dazwischen
    /// liegt der Weg dorthin: Blickpunkt vom Ziel zum Auge, Neigung zur <see cref="IchNeigung"/>, Weite vom Abstand bis 0
    /// (Schulterblick). Ohne Ich-Sicht (Werkzeug, Messungen) bleibt er 0 und alles ist wie vorher.
    /// </summary>
    public float IchAnteil
    {
        get => _ichAnteil;
        set => _ichAnteil = Math.Clamp(value, 0f, 1f);
    }

    private float _ichAnteil;

    /// <summary>Welle A 0.92.0: wohin der Anteil weich laeuft (<see cref="IchTakt"/>); beim Zoomen setzen ihn die Regeln mit.</summary>
    public float IchZiel
    {
        get => _ichZiel;
        set => _ichZiel = Math.Clamp(value, 0f, 1f);
    }

    private float _ichZiel;

    /// <summary>Welle A 0.92.0: so viel Anteil je Sekunde laeuft der Uebergang (ganz hinein in rund 0,6 s).</summary>
    public const float IchTempo = 1.7f;

    /// <summary>Welle A 0.92.0: Anteil weich zum <see cref="IchZiel"/> bewegen; true = er hat sich bewegt.</summary>
    public bool IchTakt(float dt)
    {
        if (_ichAnteil == _ichZiel)
        {
            return false;
        }
        var schritt = IchTempo * Math.Max(0f, dt);
        _ichAnteil = _ichAnteil < _ichZiel ? Math.Min(_ichZiel, _ichAnteil + schritt) : Math.Max(_ichZiel, _ichAnteil - schritt);
        return true;
    }

    /// <summary>Welle A 0.92.0: ganz in der Ich-Sicht (Anteil 1).</summary>
    public bool Ich => _ichAnteil >= 1f;

    /// <summary>Welle A 0.92.0: diese Kamera darf in die Ich-Sicht (nur die Spielkamera; das Werkzeug nie).</summary>
    public bool IchErlaubt { get; set; }

    /// <summary>Welle A 0.92.0: der Weg in die Ich-Sicht fuehrt ueber den Schulterblick (draussen); sonst nur weich hinein.</summary>
    public bool IchMitSchulter { get; set; }

    /// <summary>Welle A 0.92.0: Stelle des Auges in der Ich-Sicht (Kopf der Figur; setzt die Spielflaeche je Bild).</summary>
    public Vector3 IchAuge { get; set; }

    /// <summary>Welle A 0.92.0: Blick in der Ich-Sicht nach unten in Grad (negativ = nach oben), im <see cref="IchNeigungBereich"/>.</summary>
    public float IchNeigung
    {
        get => _ichNeigung;
        set => _ichNeigung = Math.Clamp(value, _ichNeigungBereich.Min, _ichNeigungBereich.Max);
    }

    private float _ichNeigung = 5f;

    /// <summary>Welle A 0.92.0: erlaubter Blick nach oben (negativ) und unten in der Ich-Sicht.</summary>
    public (float Min, float Max) IchNeigungBereich
    {
        get => _ichNeigungBereich;
        set
        {
            _ichNeigungBereich = (value.Min, Math.Max(value.Min, value.Max));
            _ichNeigung = Math.Clamp(_ichNeigung, _ichNeigungBereich.Min, _ichNeigungBereich.Max);
        }
    }

    private (float Min, float Max) _ichNeigungBereich = (-40f, 75f);

    /// <summary>Welle A 0.92.0: naechste Ebene in der Ich-Sicht (das Auge sitzt im Kopf; die Figur hat 0,3 Einheiten).</summary>
    public const float IchNah = 0.01f;

    /// <summary>Welle A 0.92.0: Blickrichtung (Laenge 1) in der Ich-Sicht aus <see cref="Drehung"/> und <see cref="IchNeigung"/>.</summary>
    public Vector3 IchBlick
    {
        get
        {
            var d = Drehung * MathF.PI / 180f;
            var n = IchNeigung * MathF.PI / 180f;
            return new Vector3(-MathF.Sin(d) * MathF.Cos(n), -MathF.Sin(n), -MathF.Cos(d) * MathF.Cos(n));
        }
    }

    /// <summary>Welle A 0.92.0: weicher Verlauf des Anteils (langsam am Anfang und am Ende).</summary>
    private static float Weich(float a) => a * a * (3f - (2f * a));

    /// <summary>
    /// Welle A 0.92.0: Blickpunkt, Blickrichtung und Weite der Kamera. Ohne Ich-Sicht genau wie bisher (Ziel, Richtung vom Auge
    /// zum Ziel, Abstand); mit Anteil a laeuft der Blickpunkt zum Auge der Figur, die Neigung zur Neigung der Ich-Sicht und die
    /// Weite von Abstand bis 0.
    /// </summary>
    private (Vector3 Punkt, Vector3 Richtung, float Weite) Blick() => Blick(IchAnteilBild);

    private (Vector3 Punkt, Vector3 Richtung, float Weite) Blick(float anteil)
    {
        var normalAuge = AugeNormal;
        if (anteil <= 0f)
        {
            return (Ziel, Vector3.Normalize(Ziel - normalAuge), AbstandSicht);
        }
        var s = Weich(anteil);
        var d = Drehung * MathF.PI / 180f;
        var n = (Neigung + ((IchNeigung - Neigung) * s)) * MathF.PI / 180f;
        var richtung = new Vector3(-MathF.Sin(d) * MathF.Cos(n), -MathF.Sin(n), -MathF.Cos(d) * MathF.Cos(n));
        return (Vector3.Lerp(Ziel, IchAuge, s), richtung, Abstand * (1f - anteil));
    }

    /// <summary>
    /// A 1.58.1 (Weisung P12-814 Punkt 2 und P12-815, Sammelliste 575): Ich-Sicht fuer diese Zeit gesperrt, weil ihr Auge in einem
    /// Fahrzeug laege (Zug, Bus, Auto; setzt die Spielflaeche je Bild aus <see cref="AugeIch"/>). Dann zeigt die Kamera die normale
    /// Sicht hinter der Figur (Blick, Sichtfeld, naechste Ebene und Versatz wie Anteil 0); <see cref="IchAnteil"/>, <see cref="Ich"/>
    /// und alle Regeln bleiben gleich, ohne Sperre ist alles wie vorher.
    /// </summary>
    public bool IchGesperrt { get; set; }

    /// <summary>A 1.58.1: Anteil der Ich-Sicht, den das Bild zeigt (0 waehrend <see cref="IchGesperrt"/>, sonst <see cref="IchAnteil"/>).</summary>
    public float IchAnteilBild => IchGesperrt ? 0f : _ichAnteil;

    /// <summary>A 1.58.1: wo das Auge ohne Sperre waere (zum Pruefen, ob es in einem Fahrzeug laege).</summary>
    public Vector3 AugeIch
    {
        get
        {
            if (_ichAnteil <= 0f)
            {
                return AugeNormal;
            }
            var (punkt, richtung, weite) = Blick(_ichAnteil);
            return punkt - (richtung * weite);
        }
    }

    public Vector3 Auge
    {
        get
        {
            if (IchAnteilBild <= 0f)
            {
                return AugeNormal;
            }
            var (punkt, richtung, weite) = Blick();
            return punkt - (richtung * weite);
        }
    }

    public Matrix4x4 Sicht
    {
        get
        {
            if (IchAnteilBild <= 0f)
            {
                return Matrix4x4.CreateLookAt(AugeNormal, Ziel, Vector3.UnitY);
            }
            var (punkt, richtung, weite) = Blick();
            var auge = punkt - (richtung * weite);
            // ganz senkrecht waere die Hochachse ungeeignet; die Ich-Neigung bleibt unter 90 Grad
            return Matrix4x4.CreateLookAt(auge, auge + richtung, Vector3.UnitY);
        }
    }

    /// <summary>
    /// Naechste Ebene des Sichtraums: je weiter vorn, desto genauer der Tiefenpuffer (am Handy 16 Bit;
    /// mit 0,5 flimmerten Fussweg/Strasse und Wasser/Bruecke, Wunsch Nico 25.10.2026). Sie waechst mit
    /// dem Abstand (bei 5 wie bisher 1,5), damit die Kamera nah an die kleinere Figur kann, ohne vorn etwas
    /// abzuschneiden, und weit weg der Tiefenpuffer genau bleibt.
    /// </summary>
    public float Nah => IchAnteilBild <= 0f ? NahBei(AbstandSicht)
        : Math.Clamp(Abstand * (1f - IchAnteilBild) * 0.3f, IchNah, Math.Max(0.3f, Abstand * 0.3f));

    /// <summary>Naechste Ebene der normalen Kamera beim Abstand <paramref name="abstand"/> (wie seit A 0.80.0: 0,3 x Abstand, mindestens 0,3).</summary>
    public static float NahBei(float abstand) => Math.Max(0.3f, abstand * 0.3f);

    // ---- S 0.83.0 (Weisung P12-1043 Fund H3, Sammelliste 608): Kamera nie im Gelaende ---------------------------------------

    /// <summary>
    /// S 0.83.0 (P12-1043 H3): Gelaende, ueber dem die naechste Ebene der normalen Kamera bleiben muss (Spiel draussen und Werkzeug
    /// setzen es; null = wie bisher). Seit der Boden unter dem Hang weggeschnitten ist (P12-1042), saehe eine Kamera, deren naechste
    /// Ebene im Huegel liegt, statt Boden den Hintergrund. Dann rueckt die Kamera auf ihrem Strahl zum Ziel naeher heran
    /// (<see cref="AbstandSicht"/>), bei sehr flachem Blick steigt sie hoeher (<see cref="NeigungSicht"/>); Ziel, Drehung und die
    /// gewaehlten <see cref="Abstand"/> und <see cref="Neigung"/> bleiben. In den Bereichen des
    /// Spiels und des Werkzeugs (Abstand 7 bis 9, Neigung 35 bis 70) liegt die naechste Ebene nie im Gelaende (Test), dort aendert
    /// sich nichts; nur freie Kameras (Bilderprobe, Messungen) kommen so tief.
    /// </summary>
    public Gelaende? HangBoden { get; set; }

    /// <summary>S 0.83.0: so weit muss jeder Punkt der naechsten Ebene ueber dem Gelaende liegen.</summary>
    public const float HangLuft = 0.02f;

    /// <summary>S 0.83.0: breitestes Seitenverhaeltnis, fuer das die naechste Ebene geprueft wird (Breite durch Hoehe).</summary>
    public const float HangSeitenMax = 2.4f;

    // Zwischenspeicher von AbstandSicht: fuer welche Lage (Ziel, Drehung, Neigung, Abstand, Versatz, Gelaende) er gilt
    private Vector3 _hangZiel;
    private float _hangDrehung, _hangNeigung, _hangAbstandWunsch = -1f, _hangVersatz, _hangAbstand, _hangNeigungSicht = 52f;
    private Gelaende? _hangGelaende;

    /// <summary>
    /// S 0.83.0 (P12-1043 H3): Abstand, mit dem die normale Kamera gezeichnet wird: <see cref="Abstand"/>, ausser die naechste Ebene
    /// laege dann im <see cref="HangBoden"/>; dann der groesste kuerzere Abstand bis zu einem Viertel (Schritte 1/64), bei dem sie
    /// frei ist. Reicht das nicht (sehr flacher Blick auf eine Kuppe), bleibt der Abstand und die Kamera steigt in Schritten von
    /// 1 Grad hoeher (<see cref="NeigungSicht"/>), bis die Ebene frei ist. Rechnet zugleich <see cref="NeigungSicht"/>.
    /// </summary>
    public float AbstandSicht
    {
        get
        {
            if (HangBoden is not { } g)
            {
                _hangNeigungSicht = Neigung;
                return Abstand;
            }
            if (ReferenceEquals(_hangGelaende, g) && _hangZiel == Ziel && _hangDrehung == Drehung && _hangNeigung == Neigung
                && _hangAbstandWunsch == Abstand && _hangVersatz == Versatz)
            {
                return _hangAbstand;
            }
            var (a, n) = HangLage(g);
            (_hangGelaende, _hangZiel, _hangDrehung, _hangNeigung, _hangAbstandWunsch, _hangVersatz) = (g, Ziel, Drehung, Neigung, Abstand, Versatz);
            (_hangAbstand, _hangNeigungSicht) = (a, n);
            return a;
        }
    }

    /// <summary>S 0.83.0: Neigung, mit der die normale Kamera gezeichnet wird (<see cref="Neigung"/>, ausser am Hang, siehe
    /// <see cref="AbstandSicht"/>).</summary>
    public float NeigungSicht
    {
        get
        {
            _ = AbstandSicht;
            return _hangNeigungSicht;
        }
    }

    private (float Abstand, float Neigung) HangLage(Gelaende g)
    {
        for (var i = 0; i < 48; i++)
        {
            var a = Abstand * (1f - (i / 64f));
            if (NahFrei(g, a, Neigung))
            {
                return (a, Neigung);
            }
        }
        for (var n = MathF.Floor(Neigung) + 1f; n < 90f; n += 1f)
        {
            if (NahFrei(g, Abstand, n))
            {
                return (Abstand, n);
            }
        }
        return (Abstand, 89.9f);
    }

    /// <summary>S 0.83.0: liegt die naechste Ebene der normalen Kamera beim Abstand <paramref name="abstand"/> ganz ueber dem
    /// Gelaende (9 x 9 Punkte bis in die Ecken, jeder Punkt mindestens <see cref="HangLuft"/> hoeher als das Netz)?</summary>
    public bool NahFrei(Gelaende g, float abstand, float neigung) => NahTiefster(g, abstand, neigung, HangLuft) >= HangLuft;

    /// <summary>S 0.83.0: kleinster Abstand der naechsten Ebene ueber dem Gelaende-Netz (negativ = darin). Nur Punkte ueber Zellen
    /// des Gelaendes zaehlen (der flache Boden bleibt wie bisher). Die Ebene wird grosszuegig genommen: Seitenverhaeltnis bis
    /// <see cref="HangSeitenMax"/>, Bildversatz nach oben und unten.</summary>
    public float NahTiefster(Gelaende g, float abstand, float neigung, float abbruchUnter = float.NegativeInfinity)
    {
        var n = neigung * MathF.PI / 180f;
        var d = Drehung * MathF.PI / 180f;
        var zurueck = new Vector3(MathF.Sin(d) * MathF.Cos(n), MathF.Sin(n), MathF.Cos(d) * MathF.Cos(n));
        var auge = Ziel + (zurueck * abstand);
        var vor = -zurueck;
        var rechts = Vector3.Normalize(new Vector3(MathF.Cos(d), 0f, -MathF.Sin(d)));
        var hoch = Vector3.Cross(rechts, vor);
        var nah = NahBei(abstand);
        var halbHoch = nah * MathF.Tan(Sichtfeld * MathF.PI / 360f) * (1f + MathF.Abs(Versatz));
        var halbBreit = nah * MathF.Tan(Sichtfeld * MathF.PI / 360f) * HangSeitenMax;
        var mitte = auge + (vor * nah);
        var tiefster = float.MaxValue;
        for (var sx = -4; sx <= 4; sx++)
        {
            for (var sy = -4; sy <= 4; sy++)
            {
                var p = mitte + (rechts * (sx / 4f * halbBreit)) + (hoch * (sy / 4f * halbHoch));
                // mit Abbruch: Punkte hoch ueber jedem moeglichen Gelaende brauchen keine Hoehe
                if ((float.IsNegativeInfinity(abbruchUnter) || p.Y - abbruchUnter < Gelaende.HoeheMax + Gelaende.Ueber) && g.NetzHoehe(p.X, p.Z) is { } h)
                {
                    tiefster = MathF.Min(tiefster, p.Y - h);
                    if (tiefster < abbruchUnter)
                    {
                        return tiefster;
                    }
                }
            }
        }
        return tiefster;
    }

    /// <summary>
    /// Nachtrag 1 zu P7-13 (Wunsch 2): das Bild um diesen Anteil der halben Bildhoehe nach oben schieben
    /// (Bildraum, 0 = Ziel in der Mitte). So steht das Ziel (die Figur) in der Mitte des freien Bereichs
    /// zwischen Kopfzeile und Textkarte statt hinter der Karte; Tippen rechnet mit demselben Bild.
    /// </summary>
    public float Versatz { get; set; }

    public Matrix4x4 Projektion(float breite, float hoehe) =>
        Matrix4x4.CreatePerspectiveFieldOfView(SichtfeldJetzt(Math.Max(breite, 1) / Math.Max(hoehe, 1)) * MathF.PI / 180f, Math.Max(breite, 1) / Math.Max(hoehe, 1), Nah, 200f)
        * Matrix4x4.CreateTranslation(0, Versatz * (1f - IchAnteilBild), 0);

    /// <summary>Wie schnell die Kamera der gehenden Figur weich folgt (Anteil des Abstands je Sekunde).</summary>
    public const float FolgenTempo = 2.5f;

    /// <summary>
    /// Der Figur bei (<paramref name="x"/>, <paramref name="z"/>) weich folgen: je Bild ein Teil des Abstands (<see cref="FolgenTempo"/>
    /// mal <paramref name="dt"/> Sekunden, hoechstens alles). Rechnung wie bis A 1.20.0 in der Stadtflaeche (Patch A 1.20.1 nur hierher
    /// geholt, damit ein Test sie pruefen kann); gibt den Anteil zurueck.
    /// </summary>
    public float Folgen(float x, float z, double dt)
    {
        var k = (float)Math.Min(1, dt * FolgenTempo);
        Setzen(ZielX + ((x - ZielX) * k), ZielZ + ((z - ZielZ) * k));
        return k;
    }

    public void Setzen(float zielX, float zielZ)
    {
        ZielX = Math.Clamp(zielX, Grenzen.X1, Grenzen.X2);
        ZielZ = Math.Clamp(zielZ, Grenzen.Z1, Grenzen.Z2);
    }

    /// <summary>
    /// Ziehen um <paramref name="dx"/>/<paramref name="dy"/> Bildpunkte bei Bildhoehe <paramref name="hoehe"/>:
    /// der Boden folgt dem Finger ungefaehr (Massstab aus Abstand und Sichtfeld).
    /// </summary>
    public void Verschieben(float dx, float dy, float hoehe)
    {
        var proPunkt = 2f * Abstand * MathF.Tan(Sichtfeld * MathF.PI / 360f) / Math.Max(hoehe, 1);
        var d = Drehung * MathF.PI / 180f;
        var rechts = new Vector2(MathF.Cos(d), -MathF.Sin(d));
        var vor = new Vector2(-MathF.Sin(d), -MathF.Cos(d));
        var n = Neigung * MathF.PI / 180f;
        var schritt = (-dx * proPunkt * rechts) + (dy * proPunkt / MathF.Max(MathF.Sin(n), 0.3f) * vor);
        Setzen(ZielX + schritt.X, ZielZ + schritt.Y);
    }

    /// <summary>Faktor &gt; 1 = naeher heran.</summary>
    public void Zoomen(float faktor)
    {
        if (faktor > 0)
        {
            Abstand = Math.Clamp(Abstand / faktor, _bereich.Min, _bereich.Max);
        }
    }

    /// <summary>Um die Hochachse drehen (Grad), Ergebnis immer in [0, 360).</summary>
    public void Drehen(float grad)
    {
        Drehung = ((Drehung + grad) % 360f + 360f) % 360f;
    }

    /// <summary>Strahl vom Auge durch den Bildpunkt (x, y): Start und Richtung (Laenge 1) oder null.</summary>
    public (Vector3 Start, Vector3 Richtung)? Strahl(float x, float y, float breite, float hoehe)
    {
        if (!Matrix4x4.Invert(Sicht * Projektion(breite, hoehe), out var umgekehrt))
        {
            return null;
        }
        var nx = (2f * x / Math.Max(breite, 1)) - 1f;
        var ny = 1f - (2f * y / Math.Max(hoehe, 1));
        var nah = Vector4.Transform(new Vector4(nx, ny, 0f, 1f), umgekehrt);
        var fern = Vector4.Transform(new Vector4(nx, ny, 1f, 1f), umgekehrt);
        var a = new Vector3(nah.X, nah.Y, nah.Z) / nah.W;
        var b = new Vector3(fern.X, fern.Y, fern.Z) / fern.W;
        var r = b - a;
        return r.LengthSquared() < 1e-12f ? null : (a, Vector3.Normalize(r));
    }

    /// <summary>Bildpunkt eines Weltpunkts (x, y in Punkten) oder null, wenn er hinter der Kamera liegt.</summary>
    public (float X, float Y)? Bildpunkt(Vector3 p, float breite, float hoehe)
    {
        var v = Vector4.Transform(new Vector4(p, 1f), Sicht * Projektion(breite, hoehe));
        if (v.W <= 1e-6f)
        {
            return null;
        }
        return ((v.X / v.W + 1f) / 2f * breite, (1f - (v.Y / v.W)) / 2f * hoehe);
    }

    /// <summary>Punkt am Boden (Y = 0) unter dem Bildpunkt (x, y) oder null (Blick in den Himmel).</summary>
    public Vector2? Boden(float x, float y, float breite, float hoehe)
    {
        if (!Matrix4x4.Invert(Sicht * Projektion(breite, hoehe), out var umgekehrt))
        {
            return null;
        }
        var nx = (2f * x / Math.Max(breite, 1)) - 1f;
        var ny = 1f - (2f * y / Math.Max(hoehe, 1));
        var nah = Vector4.Transform(new Vector4(nx, ny, 0f, 1f), umgekehrt);
        var fern = Vector4.Transform(new Vector4(nx, ny, 1f, 1f), umgekehrt);
        var a = new Vector3(nah.X, nah.Y, nah.Z) / nah.W;
        var b = new Vector3(fern.X, fern.Y, fern.Z) / fern.W;
        if (MathF.Abs(b.Y - a.Y) < 1e-6f)
        {
            return null;
        }
        var t = -a.Y / (b.Y - a.Y);
        if (t < 0)
        {
            return null;
        }
        var p = a + ((b - a) * t);
        return new Vector2(p.X, p.Z);
    }

    /// <summary>
    /// Welle A 0.66.0: Punkt auf dem Gelaende unter dem Bildpunkt; <paramref name="hoeheAn"/> = Hoehe des Bodens an (x, z).
    /// Der Strahl wird mit der Ebene in der Hoehe des letzten Treffers geschnitten, bis sich der Punkt kaum noch bewegt
    /// (hoechstens 12 Mal). Ohne Gelaende (null) wie <see cref="Boden(float, float, float, float)"/>.
    /// </summary>
    public Vector2? Boden(float x, float y, float breite, float hoehe, Func<float, float, float>? hoeheAn)
    {
        if (Boden(x, y, breite, hoehe) is not { } p0 || hoeheAn is null || Strahl(x, y, breite, hoehe) is not { } s || MathF.Abs(s.Richtung.Y) < 1e-4f)
        {
            return Boden(x, y, breite, hoehe);
        }
        var p = p0;
        for (var i = 0; i < 12; i++)
        {
            var h = hoeheAn(p.X, p.Y);
            var t = (h - s.Start.Y) / s.Richtung.Y;
            var q = s.Start + (s.Richtung * t);
            var neu = new Vector2(q.X, q.Z);
            // halber Schritt gegen Pendeln an steilen Haengen
            neu = i < 2 ? neu : Vector2.Lerp(p, neu, 0.5f);
            if (Vector2.Distance(neu, p) < 0.002f)
            {
                return neu;
            }
            p = neu;
        }
        return p;
    }
}
