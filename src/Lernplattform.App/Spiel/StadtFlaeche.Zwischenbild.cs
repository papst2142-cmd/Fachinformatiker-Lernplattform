using System.Numerics;
using Avalonia.OpenGL;
using Lernplattform.Core.Spiel.Probe;

namespace Lernplattform.Spiel;

/// <summary>
/// Welle Grafik G2b (A 1.45.0, Weisung P12-567, Nico 2a): Zwischenbilder des eigenen Zeichen-Strangs. Rechnet die Oberflaeche lange
/// (Tipp mit Ereignis, Laden), zeichnet der Strang weiter: Autos und Festgestalten fahren, das Licht blendet weiter, die Kamera
/// folgt weiter; die Figur wartet, bis die Oberflaeche wieder frei ist. Der Strang liest dabei nie das Spiel: alles, was er
/// braucht, legt der vordere Teil jedes Bilds ab (<see cref="ZwischenVormerken"/>), die Kamera ist eine Kopie. Nur draussen, nie im
/// Bus, im Zug, beim Vorladen. Die Zeit, die die Autos im Zwischenbild fuhren, zieht das naechste Bild ab (nichts faehrt doppelt).
/// </summary>
public sealed partial class StadtFlaeche
{
    private volatile bool _zwMoeglich;
    private Kamera? _zwKamera;
    private Kamera? _zwQuelle;
    private (float X, float Y, float Z) _zwZielStart;
    private volatile bool _zwKameraGefolgt;
    private float _zwFigurX;
    private float _zwFigurZ;
    private float _zwZielHoehe = float.NaN;
    private StadtSzene? _zwSzene;
    private double _zwLetzt;
    private Vector3 _zwThemaHimmel;
    private bool _imZwischenbild;

    /// <summary>Welle Grafik G2b: im Zwischenbild schon gefahrene Zeit (das naechste Bild faehrt so viel weniger).</summary>
    private double _verkehrVoraus;

    /// <summary>Dunkle Darstellung (aus dem vorderen Teil, das Zeichnen fragt Avalonia nicht selbst).</summary>
    private bool _bildDunkel;

    /// <summary>Auge der Kamera dieses Bilds (das Zeichnen liest die Kamera nicht selbst).</summary>
    private Vector3 _bildAuge;

    protected override double TaktSekunden => 1.0 / (Systemwerte.Bildwiederholrate > 0 ? Systemwerte.Bildwiederholrate : 60);

    protected override double BremseSekunden => _gw.BilderHoechstens > 0 ? 1.0 / _gw.BilderHoechstens : 0;

    /// <summary>Welle Grafik G2b: der Bericht nennt den Strang in der ersten Zeile (wie den Weg der 3D-Ausgabe).</summary>
    protected override void StrangMelden()
    {
        const string marke = " · 3D-Strang: ";
        var kopf = Zeiten.Kopf;
        if (!kopf.StartsWith("Grafik:", StringComparison.Ordinal))
        {
            return;
        }
        var ende = kopf.IndexOf('\n', StringComparison.Ordinal);
        var erste = ende < 0 ? kopf : kopf[..ende];
        var rest = ende < 0 ? "" : kopf[ende..];
        var alt = erste.IndexOf(marke, StringComparison.Ordinal);
        Zeiten.Kopf = (alt < 0 ? erste : erste[..alt]) + marke + StrangText + rest;
    }

    /// <summary>Ende des vorderen Teils: Werte fuer ein moegliches Zwischenbild ablegen, Wunsch nach weiteren Bildern melden.</summary>
    private void ZwischenVormerken(double jetzt, bool bewegt)
    {
        var l = _lage;
        var kam = AktuelleKamera;
        var moeglich = StrangAktiv && l.Szene && l.Draussen && kam is not null && !_busMitFigur && !_laedtVor
            && _spiel is { SitztImBus: false, FigurImZug: false, MitfahrtAktiv: false, ImBus: false };
        if (moeglich)
        {
            var spiel = _spiel!;
            if (_zwKamera is null || !ReferenceEquals(_zwQuelle, kam))
            {
                _zwKamera = kam!.Kopie();
                _zwQuelle = kam;
            }
            else
            {
                _zwKamera.ZustandVon(kam!);
            }
            _zwZielStart = (kam!.ZielX, kam.ZielY, kam.ZielZ);
            _zwKameraGefolgt = false;
            _zwFigurX = spiel.FigurX;
            _zwFigurZ = spiel.FigurZ;
            _zwZielHoehe = spiel.Szene.Gelaende is not null ? KameraZielHoehe(spiel) : float.NaN;
            _zwSzene = spiel.Szene;
            _zwLetzt = jetzt;
        }
        _zwMoeglich = moeglich;
        BilderGewuenscht = bewegt || Dauerlauf || jetzt < _nachlaufBis || jetzt < _weiterBis
            || (_verkehr is not null && _spiel is { ImInnenraum: false } && _verkehr.Laeuft(jetzt, VerkehrNurNachBedienen));
    }

    /// <summary>Die Flaeche ruht (nichts bewegt sich): keine Zwischenbilder.</summary>
    private void ZwischenRuht() => BilderGewuenscht = false;

    /// <summary>
    /// Beginn des vorderen Teils: folgte die Kamera-Kopie im Zwischenbild und hat niemand die Kamera inzwischen bewegt, uebernimmt
    /// die echte Kamera das Ziel der Kopie (kein Sprung zurueck).
    /// </summary>
    private void ZwischenUebernehmen()
    {
        if (!_zwKameraGefolgt || _zwKamera is not { } kopie || AktuelleKamera is not { } kam || !ReferenceEquals(kam, _zwQuelle))
        {
            return;
        }
        _zwKameraGefolgt = false;
        if ((kam.ZielX, kam.ZielY, kam.ZielZ) == _zwZielStart)
        {
            kam.ZielVon(kopie);
        }
    }

    protected override bool ZwischenbildNoetig()
    {
        if (!_zwMoeglich || _zwKamera is null || !GlBereit)
        {
            return false;
        }
        var jetzt = _uhr.Elapsed.TotalSeconds;
        return Dauerlauf || jetzt < _nachlaufBis || _uebergang is not null || (_verkehr?.Laeuft(jetzt, VerkehrNurNachBedienen) ?? false);
    }

    protected override void OnZwischenbild(GlInterface gl, int fb)
    {
        var jetzt = _uhr.Elapsed.TotalSeconds;
        var bytesBeginn = GC.GetAllocatedBytesForCurrentThread();
        var dt = Math.Clamp(jetzt - _zwLetzt, 0, 0.1);
        _zwLetzt = jetzt;
        var l = _lage;
        var kam = _zwKamera!;
        if (jetzt < _nachlaufBis && jetzt >= _folgenAb)
        {
            // die Kamera folgt der wartenden Figur weiter (wie im Bild, nur auf der Kopie)
            var k = kam.Folgen(_zwFigurX, _zwFigurZ, dt);
            if (!float.IsNaN(_zwZielHoehe))
            {
                kam.ZielY += (_zwZielHoehe - kam.ZielY) * k;
            }
            _zwKameraGefolgt = true;
        }
        // Licht blendet weiter (nur die Mischung der Werte, die der vordere Teil festgelegt hat)
        var licht = LichtBei(jetzt);
        var tagAnteil = (licht.Hell - 0.42f) / 0.58f;
        var hv = Vector3.Lerp(licht.Himmel, _zwThemaHimmel, Math.Clamp(tagAnteil, 0f, 1f));
        l.Himmel = hv;
        DunstFestlegen(true, hv);
        l.Licht = licht;
        l.Hell = (_bildDunkel ? 0.72f : 1f) * licht.Hell;
        l.Auge = kam.Auge;
        _bildAuge = l.Auge;
        var sichtProj = kam.Sicht * kam.Projektion(l.Breite, l.Hoehe);
        l.SichtProj = sichtProj;
        // Welle Grafik G3a: Zwischenbilder ohne Verdeckung (andere Kamera, andere durchsichtige Haeuser)
        l.Tiefe = null;
        l.AmpelZeit = _verkehr?.Zeit ?? 0;
        if (l.Verkehr && _verkehr is { } verkehr && l.Grafik is { } grafik)
        {
            var schritt = AutoSchritt > 0 ? 0 : verkehr.Laeuft(jetzt, VerkehrNurNachBedienen) ? dt : 0;
            _verkehrVoraus += schritt;
            if (_uebergang is { } u)
            {
                u.Schritt(schritt, _zwFigurX, _zwFigurZ, (p, halb) => FestUebergang.ImSichtkegel(sichtProj, p, halb));
                if (u.Fertig)
                {
                    UebergangZustandAbschliessen(l.Freigeben);
                }
            }
            else if (schritt > 0)
            {
                verkehr.Weiter(schritt, _zwFigurX, _zwFigurZ);
            }
            AutoLagenSetzen(l, kam, grafik, false);
        }
        if (!l.IchNah && _zwSzene is { } szene)
        {
            szene.Verdeckt(kam.Auge, _zwFigurX, _zwFigurZ, Figur.StadtHoehe, _verdeckt);
        }
        _aufrufe = 0;
        _dreiecke = 0;
        _festAufrufe = 0;
        _festDreiecke = 0;
        _zielFb = fb;
        _imZwischenbild = true;
        try
        {
            _glSchicht ??= new GlSchicht(this);
            _glSchicht.Gl = gl;
            BildZeichnen(_glSchicht, l);
        }
        finally
        {
            _imZwischenbild = false;
            // Speicher des Zwischenbilds zaehlt im naechsten Bild mit (Spalte „KB je Bild“)
            Interlocked.Add(ref _bytesZwischen, GC.GetAllocatedBytesForCurrentThread() - bytesBeginn);
        }
    }
}
