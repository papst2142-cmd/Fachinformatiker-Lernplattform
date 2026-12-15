using Godot;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.GodotSpiel.Figuren;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel;

/// <summary>
/// A 1.62.0 (Weisung P12-861 Schritt E2): die Spielfigur als 3D-Modell (<see cref="Spielfigur"/>) statt der Kapsel. Je Bild aus dem
/// Kern: Stelle, Blick, Haltung (Stehen, Gehen, Ducken, Kriechen, Sitzen, Liegen) und das echte Tempo (Weg je Bild). Aendert sich
/// das Aussehen (Figur-Anlage, Kleiderschrank, Koerper-Wahl), wird die Figur neu zusammengesetzt.
/// </summary>
public partial class Haupt
{
    private Spielfigur? _spielfigur;
    private Vector3 _figurVorher;
    private bool _figurVorherDa;
    private bool _figurVorherInnen;
    private float _figurMs;
    private float _figurRichtung;
    private readonly FigurWahl.SchluesselMerker _figurSchluessel = new();

    /// <summary>Aussehen der Figur: aus dem Spielstand, ohne Spielstand das Vorgabe-Aussehen.</summary>
    private PyObjekt? SpielfigurAussehen() => _kern?.Verwaltung.Ablauf?.Stand.Profil is { } p ? SpielDaten.Get(p, "aussehen") as PyObjekt : null;

    /// <summary>Groesse der gezeigten Figur durch die Groesse der alten Figur (Ich-Sicht, <see cref="StadtSpiel.GroesseFaktor"/>).</summary>
    private float SpielfigurGroesseFaktor(bool innen)
    {
        var m = _spielfigur?.GroesseM ?? 1.8f;
        return innen ? m / 1.75f : m / 1.8f;
    }

    /// <summary>Licht der Figur wie die Stadt nach der Uhr (Werte des ersten Stadt-Materials), drinnen Tageslicht wie der Innenraum
    /// (<see cref="InnenMaterial"/>, ohne Dunst).</summary>
    private void SpielfigurLicht(bool innen)
    {
        if (_spielfigur is null) { return; }
        if (innen)
        {
            var tag = Tageslicht.Tag;
            _spielfigur.LichtSetzen("uHell", (_g.Variante != 2 ? DunkelFaktor : 1f) * tag.Hell);
            _spielfigur.LichtSetzen("uTonR", tag.Ton.X);
            _spielfigur.LichtSetzen("uTonG", tag.Ton.Y);
            _spielfigur.LichtSetzen("uTonB", tag.Ton.Z);
            _spielfigur.LichtSetzen("uDunst", 0f);
            return;
        }
        if (_materialien.Count == 0) { return; }
        var quelle = _materialien[0];
        foreach (var name in FigurLicht.Werte)
        {
            _spielfigur.LichtSetzen(name, quelle.GetShaderParameter(name));
        }
    }

    private void SpielfigurTakt(float dt)
    {
        var aussehen = FigurprobeAussehen() ?? SpielfigurAussehen();
        var schluessel = _figurSchluessel.Schluessel(aussehen);
        if (_spielfigur is null || _spielfigur.Schluessel != schluessel)
        {
            if (_spielfigur is not null)
            {
                foreach (var m in SpielfigurNetze(_spielfigur)) { _koerper.Remove(m); }
                _spielfigur.Knoten.QueueFree();
            }
            _spielfigur = new Spielfigur(aussehen);
            _figur.AddChild(_spielfigur.Knoten);
            foreach (var m in SpielfigurNetze(_spielfigur))
            {
                m.CastShadow = _sonne.ShadowEnabled ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off;
                _koerper.Add(m);
            }
            GD.Print($"SPIELFIGUR {schluessel} dreiecke {_spielfigur.Modell.Dreiecke} gehen {_spielfigur.GehMs:0.000} m/s");
        }
        var spiel = _kern?.Spiel;
        var innen = spiel?.ImInnenraum == true;
        SpielfigurLicht(innen);
        var einheiten = FigurGang.EinheitenJeMeter(innen);
        // Boden unter der Figur: drinnen der Boden des Innenraums (Haupt.Innenraum.cs setzt _ort in Raumhoehe der Kapsel)
        var ort = innen ? new Vector3(_ort.X, InnenAnsicht.Tiefe, _ort.Z) : _ort;
        // echtes Tempo: Weg je Bild (waagerecht); Spruenge (Tuer, Bus, Versetzen) zaehlen nicht
        var ms = 0f;
        if (_figurVorherDa && _figurVorherInnen == innen && dt > 1e-5f)
        {
            var d = ort - _figurVorher;
            d.Y = 0;
            ms = d.Length() / einheiten / dt;
            if (ms > 25f) { ms = 0f; }
            if (d.LengthSquared() > 1e-12f && spiel is null) { _figurRichtung = Mathf.RadToDeg(Mathf.Atan2(d.X, d.Z)); }
        }
        // der Kern geht je Bild genau Tempo mal Zeit: das Tempo dieses Bilds ist das echte (keine Glaettung, sonst liefe die
        // Bewegung nach dem Anhalten weiter und die Fuesse rutschten)
        _figurMs = ms;
        _figurVorher = ort;
        _figurVorherDa = true;
        _figurVorherInnen = innen;
        var tun = FigurTun.Stehen;
        var ich = false;
        (Vector3 Ort, float Blick, float AlteGroesse)? haltung = null;
        (float X1, float Z1, float X2, float Z2)? bett = null;
        if (spiel is not null)
        {
            if (spiel.Haltung is { } h)
            {
                tun = h.Liegt ? FigurTun.Liegen : FigurTun.Sitzen;
                // P12-881 Fund 3: Grundflaeche des Betts, damit die Fersen auf der Matratze liegen
                if (h.Liegt) { bett = spiel.MeinPlatz?.Rechteck; }
                var o = new Vector3(h.Ort.X, h.Ort.Y, h.Ort.Z);
                haltung = innen ? (o + new Vector3(0, InnenAnsicht.Tiefe, 0), h.Blick, Innenraum.FigurHoehe) : (o, h.Blick, Figur.StadtHoehe);
            }
            else
            {
                tun = spiel.Koerper switch
                {
                    Koerperhaltung.Ducken => FigurTun.Ducken,
                    Koerperhaltung.Kriechen => FigurTun.Kriechen,
                    _ => FigurTun.Gehen,
                };
            }
            _figurRichtung = spiel.FigurRichtung;
            // A 1.63.0 (Weisung P12-902 Punkt 1): in der Ich-Sicht dreht die ganze Figur in den Blick (wie die App,
            // IchSicht.FigurDrehung), sofort und auch im Stehen; das Auge sitzt vor ihrem Gesicht (Haupt.Kamera.cs)
            if (IchFigurNah() is { } k && spiel.Haltung is null) { _figurRichtung = IchSicht.FigurDrehung(k, spiel); ich = true; }
        }
        // A 1.65.0 (P12-931 Baustein 5): in der Pruefszene Lage, Bewegung und Stillstand aus dem Plan (Haupt.Figurprobe.cs)
        if (FigurprobeLage(ref ort, ref _figurRichtung, ref tun, ref _figurMs)) { return; }
        _spielfigur.Takt(dt, ort, _figurRichtung, einheiten, _figurMs, tun, haltung, bett, ich);
    }

    private static IEnumerable<GeometryInstance3D> SpielfigurNetze(Spielfigur f) => f.Modell.Haut.Concat(f.Modell.Kleidung).Concat(f.Modell.Haar);
}
