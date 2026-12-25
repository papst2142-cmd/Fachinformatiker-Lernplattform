using System.Globalization;
using Godot;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Stadtbau;
using Lernplattform.GodotEngine;
using Lernplattform.GodotSpiel;
using Lernplattform.GodotTeil;
using Stadtbau.Core;

namespace Stadtbau.GodotWerkzeug;

/// <summary>
/// S 0.82.0 (Weisung P12-959, Plan P456-03 Stufe W1 "Ansicht + Speichern"): das Stadtbau-Werkzeug in Godot (Test). Oeffnet ein
/// Projekt (<c>--projekt &lt;datei&gt;</c>, vom bisherigen Werkzeug uebergeben) oder eine Fassung von Stadt 1 (<c>--fassung &lt;n&gt;</c>),
/// sonst zeigt es die Projektliste. Die Stadt rechnet es mit derselben Rechnung wie das Godot-Spiel (<see cref="StadtRechnen"/>,
/// WG-01 Frage 1a und 3a) und zeigt sie mit derselben Darstellung (<see cref="StadtBild"/>) und der Kamera der Engine
/// (<see cref="SpielKamera.Draussen"/>, Lage ueber <see cref="KameraFuehrung.LageVon"/> wie im Spiel). "Projekt speichern" geht
/// ueber <see cref="GodotAnsicht.Speichern"/> (dieselbe Datei wie das bisherige Werkzeug). Keine Bearbeitung (ab W2).
/// </summary>
public partial class Ansicht : StadtBild
{
    private Werkzeugordner _ordner = null!;
    private Spieldatenvorrat _vorrat = null!;
    private Projekt? _projekt;
    private Task<(Stadtdaten Daten, StadtSzene Szene)>? _rechnen;
    private StadtSzene? _szene;
    private Kamera? _k;
    private double _zeit;
    private bool _augeGesetzt;
    private Vector3 _letztesAuge;
    private float _letzteZeit;
    private static readonly StringName NameAugeX = "uAugeX", NameAugeY = "uAugeY", NameAugeZ = "uAugeZ", NameZeit = "uZeit";

    public override void _Ready()
    {
        // wie das Godot-Spiel (Haupt._Ready, Welle A 1.58.0): neue Schranke am Bahnuebergang, die Rechnung der Stadt ist dieselbe
        Bahnuebergang.NeuImProzess();
        // S 0.84.0: Fenster zu und Zurueck-Taste laufen ueber FensterBeenden (Rueckfrage, wenn das Speichern scheiterte)
        GetTree().AutoAcceptQuit = false;
        GetTree().QuitOnGoBack = false;
        // Weisung P12-978 (Nico): das Werkzeug zeichnet ohne Dunst
        _ohneDunst = true;
        _ordner = _teil is { } teil ? teil.Ordner : Wert("--daten") is { } w ? new Werkzeugordner(w) : Werkzeugordner.Standard();
        GodotAnsicht.GrafikMerken(_ordner, RenderingServer.GetCurrentRenderingDriverName() + " " + RenderingServer.GetVideoAdapterApiVersion()
            + " · " + RenderingServer.GetVideoAdapterVendor() + " " + RenderingServer.GetVideoAdapterName());
        _vorrat = new Spieldatenvorrat(Quelle.Lesen);
        (_fest, _jahreszeit) = (GodotAnsicht.FestAus(Wert("--fest")), GodotAnsicht.JahreszeitAus(Wert("--jahreszeit")));
        UmgebungUndKameraBauen();
        _g.Laden(AlleArgs());
        _minute = NachtGewaehlt() ? Nacht : Tag;
        SonneBauen();
        OberflaecheBauen();
        BauenEinrichten();
        LeistenBauen();
        if (_teil is not null)
        {
            TeilEinrichten();
        }
        else if ((Wert("--projekt") ?? BauprobeProjektAnlegen()) is { } datei)
        {
            ProjektOeffnen(datei);
            if (AlleArgs().Contains("--baeume-zaehlen") && _projekt is { } gelesen)
            {
                // Emulator-Probe B2 (Teil T7): dieselbe Datei in einem neuen Prozess frisch von der Platte gelesen, dann zu
                FingerMelden("gelesen " + Baeume(gelesen));
                AustauschEnde("zaehlen");
                GodotEnde.Beenden(GetTree());
            }
        }
        else if (Wert("--fassung") is { } n)
        {
            FassungOeffnen(long.Parse(n, CultureInfo.InvariantCulture));
        }
        else if (_ziel == GodotAnsicht.ZielEntwurf)
        {
            // „Gebäude entwerfen“ ohne offenes Projekt: ueber der geltenden Stadt 1
            FassungOeffnen(GodotAnsicht.Fassungen(Quelle.Lesen)[^1]);
        }
        else
        {
            ListeZeigen();
        }
        GD.Print("STADTBAU_GODOT bereit " + Werkzeug.Kennzeile + " args=" + string.Join(" ", AlleArgs()));
    }

    /// <summary>Wert nach einem Schalter der Befehlszeile (null = fehlt).</summary>
    private static string? Wert(string schalter)
    {
        var a = AlleArgs();
        var i = Array.IndexOf(a, schalter);
        return i >= 0 && i + 1 < a.Length ? a[i + 1] : null;
    }

    /// <summary>Fest der Stadt nach <c>--fest</c> (Vorschau des bisherigen Werkzeugs, Weisung P12-964 G1); ohne: kein Fest.</summary>
    private string? Fest() => _fest;

    private string? _fest;

    private Jahreszeit _jahreszeit = Lernplattform.Core.Spiel.Jahreszeit.Sommer;

    /// <summary>Jahreszeit nach <c>--jahreszeit</c> (Vorschau des bisherigen Werkzeugs, Weisung P12-964 G1); ohne: Sommer.</summary>
    private Jahreszeit Jahreszeit() => _jahreszeit;

    /// <summary>Uhr nach <c>--uhr tag|nacht</c>; ohne: Tag (die Bilderprobe setzt die Uhr je Zeile).</summary>
    private static bool NachtGewaehlt() => Wert("--uhr") switch
    {
        null or "tag" => false,
        "nacht" => true,
        var w => throw new ArgumentException("--uhr unbekannt: " + w),
    };

    private void ProjektOeffnen(string datei)
    {
        try
        {
            ProjektZeigen(GodotAnsicht.Oeffnen(datei, _vorrat, _ordner));
            AuswahlZeigen(datei, null);
        }
        catch (Exception f) when (f is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            Melden(f is StadtbauFehler sf ? string.Join(" ", sf.Funde) : f.Message);
            GD.PrintErr("STADTBAU_GODOT_FEHLER " + f);
            ListeZeigen();
        }
    }

    private void ProjektZeigen(Projekt p)
    {
        _projekt = p;
        _fassung = null;
        _speichern.Disabled = p.NurLesen;
        BauenMitProjekt(p);
        Rechnen(GodotAnsicht.Stadt(p), "Projekt „" + p.Name + "“");
    }

    private long? _fassung;

    private void FassungOeffnen(long nummer)
    {
        _projekt = null;
        _fassung = nummer;
        _speichern.Disabled = true;
        AuswahlZeigen(null, nummer);
        Rechnen(GodotAnsicht.Fassung(Quelle.Lesen, nummer), "Stadt 1, Fassung " + nummer.ToString(CultureInfo.InvariantCulture));
    }

    /// <summary>Die Stadt im Hintergrund rechnen (wie das Spiel); das Bild bleibt bedienbar.</summary>
    private void Rechnen(StadtFassung fassung, string titel)
    {
        Melden(Texte.Ansicht3DBaut);
        _titel = titel;
        var fest = Fest();
        var jahreszeit = Jahreszeit();
        // Weisung P12-964 G1: die erzeugten Shader tragen fest Winter (wie das Godot-Spiel); hier die gewaehlte Jahreszeit (JZ =
        // Reihenfolge der Jahreszeiten: 0 Fruehling, 1 Sommer, 2 Herbst, 3 Winter)
        _shaderJahreszeit = (int)jahreszeit;
        var vorrat = _teilbau;
        _rechnen = Task.Run(() =>
        {
            StadtSzene? szene = null;
            Stadtdaten d;
            lock (vorrat)
            {
                vorrat.Pruefen = true;
                d = StadtRechnen.Rechnen(Quelle.Lesen, GD.Print, true, true, fest, jahreszeit, fassung, s => szene = s, alleOrte: true, grafikDazu: GrafikDazu(fassung),
                    teilbau: BauprobeOhneTeilbau ? null : vorrat);
            }
            return (d, szene ?? throw new InvalidOperationException("keine Szene"));
        });
    }

    private string _titel = "";

    private string? _ziel = Wert(GodotAnsicht.ZielSchalter);

    /// <summary>S 0.84.0: einmal, sobald die Stadt steht, an die Stelle aus <c>--ziel</c> gehen (<see cref="GodotAnsicht.ZielSchalter"/>).</summary>
    private void ZielOeffnen()
    {
        if (_ziel is not { } ziel || _d is null || _k is null || _neubau is not null)
        {
            return;
        }
        _ziel = null;
        if (ziel == GodotAnsicht.ZielEntwurf)
        {
            EntwerfenFragen();
        }
        else if (GodotAnsicht.InnenAus(ziel) is { } ort)
        {
            InnenOeffnen(ort);
        }
        GD.Print("STADTBAU_GODOT ziel " + ziel + " offen=" + (InnenOffen || EntwurfOffen));
    }

    /// <summary>Prueft je Bild, ob die Stadt fertig ist, und baut sie dann auf (einmal je Stadt).</summary>
    private bool NochAmRechnen()
    {
        if (_d is not null)
        {
            return false;
        }
        if (_rechnen is not { IsCompleted: true } r)
        {
            return true;
        }
        _rechnen = null;
        if (r.IsFaulted)
        {
            var f = r.Exception?.GetBaseException();
            Melden(Texte.Ansicht3DFehler);
            GD.PrintErr("STADTBAU_GODOT_FEHLER Stadt rechnen: " + f);
            return true;
        }
        var (d, szene) = r.Result;
        _szene = szene;
        // S 0.84.0 (P12-1008): Protokollzeilen fuer die Emulator-Probe (Android zeigt sonst nicht, wo die Ansicht steht)
        GD.Print("STADTBAU_GODOT stadt_gerechnet ms=" + Time.GetTicksMsec().ToString(CultureInfo.InvariantCulture));
        Aufbauen(d);
        GD.Print("STADTBAU_GODOT stadt_aufgebaut ms=" + Time.GetTicksMsec().ToString(CultureInfo.InvariantCulture));
        // Stadtteile laden um den Startpunkt der Stadt (wie das Spiel um die Figur am Start)
        _ort = new Vector3(d.StartX, d.BodenAn(d.StartX, d.StartZ), d.StartZ);
        _k = SpielKamera.Draussen(d.StartX, d.StartZ, szene.Breite, szene.Tiefe);
        _k.ZielY = szene.Gelaende is null ? 0f : szene.BodenHoehe(d.StartX, d.StartZ);
        Melden(_titel + (_projekt is null ? " (nur ansehen)" : ""));
        InnenVorwaermen();
        BilderprobeStarten();
        if (_neubauNoetig)
        {
            // Jahreszeit oder Fest gewechselt, waehrend die Stadt noch rechnete
            NeubauAnstossen();
        }
        return _d is null;
    }

    public override void _Process(double delta)
    {
        // Patch 2 Teil 1 (Weisung GU-45av): Godot-Monitore, hoechstens alle 10 s gelesen (Ansicht.Monitore.cs)
        MonitoreSchritt();
        if (NochAmRechnen())
        {
            return;
        }
        // S 0.84.0 (P12-1008): nur Emulator-Probe Android (--ende-nach mit --austausch), sonst ohne Wirkung
        EndeNachPruefen();
        FingerprobeSchritt();
        UmbauVorrang();
        NeubauPruefen();
        EntwurfPruefen();
        InnenPruefen();
        GrenzenNachBau();
        ZielOeffnen();
        HinfahrenPruefen();
        _zeichen.QueueRedraw();
        delta = InnenprobeTakt(EntwurfprobeTakt(BauprobeTakt(BilderprobeTakt(WechselprobeTakt(delta)))));
        BauprobeSchritt();
        EntwurfprobeSchritt();
        InnenprobeSchritt();
        WechselprobeSchritt();
        _zeit += delta;
        BilderprobeSchritt();
        KameraSetzen();
        // Weisung P12-964 G2: Stadtteile um das Ziel der Kamera nachladen (die Kamera des Werkzeugs ist frei; im Spiel folgt sie der
        // Figur, dort laedt es um die Figur). Vorher blieb der Ort am Start, aus der Hoehe ueber der Mitte fehlten dann Haeuser.
        if (_k is not null && _d is not null && !InnenOffen)
        {
            _ort = new Vector3(_k.ZielX, _d.BodenAn(_k.ZielX, _k.ZielZ), _k.ZielZ);
        }
        KachelnAnwenden(false);
        InstanzenAuswaehlen();
        AugeUndZeitSetzen();
        InnenTakt();
    }

    /// <summary>Godot-Kamera genau auf die Lage der Engine-Kamera (wie <c>Haupt.KameraAnwenden</c> des Spiels).</summary>
    private void KameraSetzen()
    {
        if (_k is null)
        {
            return;
        }
        // S 0.83.0 (P12-1043 H3): naechste Ebene nie im Huegel, wie im Spiel (KameraFuehrung.Aktuell)
        _k.HangBoden = KameraHang.Fuer(_szene?.Gelaende, InnenOffen || EntwurfOffen);
        var groesse = GetViewport().GetVisibleRect().Size;
        var l = KameraFuehrung.LageVon(_k, groesse.X / Math.Max(groesse.Y, 1f));
        var basis = new Basis(Gd3(l.Rechts), Gd3(l.Hoch), Gd3(l.Zurueck));
        // S 0.83.0 Schritt 3: der Innenraum liegt wie im Godot-Spiel um InnenAnsicht.Tiefe unter der Stadt
        _kamera.GlobalTransform = new Transform3D(basis, Gd3(l.Auge) + (InnenOffen ? new Vector3(0, InnenAnsicht.Tiefe, 0) : Vector3.Zero));
        if (l.Versatz == 0f)
        {
            _kamera.Projection = Camera3D.ProjectionType.Perspective;
            _kamera.KeepAspect = Camera3D.KeepAspectEnum.Height;
            _kamera.Fov = l.Sichtfeld;
            _kamera.Near = l.Nah;
        }
        else
        {
            var (g, versatzY) = KameraFuehrung.Frustum(l);
            _kamera.KeepAspect = Camera3D.KeepAspectEnum.Height;
            _kamera.SetFrustum(g, new Vector2(0, versatzY), l.Nah, _kamera.Far);
        }
    }

    private static Vector3 Gd3(System.Numerics.Vector3 v) => new(v.X, v.Y, v.Z);

    /// <summary>Auge und Uhr der Shader je Bild, nur wenn sie sich aendern (wie das Spiel, <c>Haupt._Process</c>).</summary>
    private void AugeUndZeitSetzen()
    {
        var auge = _kamera.GlobalPosition;
        var zeitWert = _g.Stufe == 0 ? 0f : (float)(_zeit % 3600.0);
        var augeNeu = !_augeGesetzt || auge != _letztesAuge;
        var zeitNeu = !_augeGesetzt || zeitWert != _letzteZeit;
        if (augeNeu || zeitNeu)
        {
            foreach (var m in _materialien)
            {
                if (augeNeu)
                {
                    m.SetShaderParameter(NameAugeX, auge.X);
                    m.SetShaderParameter(NameAugeY, auge.Y);
                    m.SetShaderParameter(NameAugeZ, auge.Z);
                }
                if (zeitNeu)
                {
                    m.SetShaderParameter(NameZeit, zeitWert);
                }
            }
        }
        _letztesAuge = auge;
        _letzteZeit = zeitWert;
        _augeGesetzt = _materialien.Count > 0;
    }
}
