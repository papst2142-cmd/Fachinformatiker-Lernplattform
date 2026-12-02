using System.Collections.Concurrent;
using System.Diagnostics;
using System.Numerics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.OpenGL;
using Avalonia.OpenGL.Controls;
using Avalonia.Rendering;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Spiel.Ton;
using Lernplattform.Core.Texte;
using static Avalonia.OpenGL.GlConsts;

namespace Lernplattform.Spiel;

/// <summary>
/// Engine festigen 3 (A 1.16.0, Weisung P12-395/P12-399): Teil von <see cref="StadtFlaeche"/> mit dem Zeichnen eines Bildes
/// (<c>OnOpenGlRender</c>). Reiner Umzug aus StadtFlaeche.cs, nichts geaendert.
/// </summary>
public sealed partial class StadtFlaeche
{
    protected override unsafe void OnOpenGlRender(GlInterface gl, int fb)
    {
        _busMitFigur = false;
        var jetzt = _uhr.Elapsed.TotalSeconds;
        var startStempel = Stopwatch.GetTimestamp();
        var ruhte = _ruht;
        _ruht = false;
        var bytesBeginn = GC.GetAllocatedBytesForCurrentThread();
        var abstandMs = _letztesBild < 0 ? 0 : (jetzt - _letztesBild) * 1000;
        // Patch A 1.20.1 (Weisung P12-449 Punkt 1): Zeitschritt auf ganze Takte des Bildschirms (am PC unbekannt: wie bisher)
        var dt = _letztesBild < 0 ? 0 : Math.Min(BildtaktAlt.Value ? jetzt - _letztesBild : Bildtakt.Schritt(jetzt - _letztesBild, Systemwerte.Bildwiederholrate), 0.1);
        // Patch A 1.20.3 (Weisung P12-454 Punkt 1): Schluessel dieses Bilds fuer Werte, die spaeter kommen (GPU, Abgabe)
        _bildZeit = jetzt;
        AbgabenNachtragen();
        if (MitTakt)
        {
            // Patch A 1.20.2 (Weisung P12-451 Punkt 1/5, P12-452): Zeitschritt = ganze Takte seit dem letzten Bild (die Zeit zwischen
            // zwei gezeigten Bildern), nicht mehr die gemessene Zeit zwischen zwei Zeichenbeginnen
            _taktzaehler.Setzen(_gw.BilderHoechstens, Systemwerte.Bildwiederholrate);
            var wechsel = Volatile.Read(ref _wechselLetztes);
            var taktDt = _taktzaehler.Bild(Sekunden(startStempel), _taktDauerZuletzt,
                wechsel > _taktBildBeginn && _taktBildBeginn > 0 ? Sekunden(wechsel) : double.NaN);
            dt = _letztesBild < 0 ? 0 : Math.Min(taktDt, 0.1);
            TaktBildMerken(startStempel);
        }
        _aufrufe = 0;
        _dreiecke = 0;
        _festAufrufe = 0;
        _festDreiecke = 0;
        _letztesBild = jetzt;
        _zielFb = fb;
        // Welle G1 A 1.43.0: Waerme und Last melden, bevor die Werte dieses Bilds feststehen
        AnpassungMelden(jetzt, abstandMs, ruhte);
        GrafikWerteUebernehmen(gl);
        if (GlBereit)
        {
            GenauigkeitMelden(gl, fb);
        }
        if (_laedtVor && GlBereit)
        {
            VorladenBild(gl, jetzt, abstandMs, bytesBeginn, ruhte, startStempel);
            return;
        }
        if (_spiel is { ImInnenraum: false } spielModus && GlBereit && !_szeneNeu && NachladenGewuenscht() != (_lader is not null))
        {
            // Welle Nachladen: Kamerabereich geoeffnet (Messung) oder wieder fest: Szene in der anderen Art neu laden
            _szeneNeu = true;
        }
        if (_spiel is { } spiel && _szeneNeu && GlBereit)
        {
            // Stadt in die Grafikkarte laden: beim Start und wenn sich die sichtbaren Orte aendern;
            // jedes Haus fuer sich (es kann durchsichtig werden)
            foreach (var alt in _flaechen.Values.Concat(_haeuser.Values).Concat(_haeuserFern.Values))
            {
                alt.Freigeben(gl);
            }
            _flaechen.Clear();
            _haeuser.Clear();
            _haeuserFern.Clear();
            _hausKugel.Clear();
            if (NachladenGewuenscht())
            {
                // Welle Nachladen A 0.82.0: nur Grundlage und die noetigen Kacheln, der Rest kommt beim Gehen
                spiel.NurGrundlage = true;
                NachladenSzeneLaden(gl, spiel);
            }
            else
            {
            spiel.NurGrundlage = false;
            NachladenFrei(gl);
            // Weisung P8-55 (W12): die Netze baut die Szene einmal (bei einem Fest- oder Jahreszeitwechsel schon im
            // Haus im Hintergrund), hier wird nur noch hochgeladen
            var fertig = spiel.Szene.Vorbereiten();
            _flaechen[ProbeWelt.Stadt] = GlNetz.Laden(gl, fertig.Stadt);
            if (fertig.StadtFern is { } stadtFern)
            {
                _flaechen[StadtFern] = GlNetz.Laden(gl, stadtFern);
            }
            foreach (var haus in spiel.Szene.Haeuser)
            {
                _haeuser[haus] = GlNetz.Laden(gl, fertig.Haeuser[haus]);
                _hausKugel[haus] = fertig.Haeuser[haus].Kugel();
                if (fertig.HaeuserFern?.GetValueOrDefault(haus) is { } hausFern)
                {
                    _haeuserFern[haus] = GlNetz.Laden(gl, hausFern);
                }
            }
            _gruen?.Freigeben(gl);
            _gruen = fertig.Gruen is { } gn ? GlNetz.Laden(gl, gn) : null;
            InstanzenLaden(gl, fertig.Instanzen);
            foreach (var alt in _paket.Values)
            {
                alt.Freigeben(gl);
            }
            _paket.Clear();
            if (fertig.PaketNah is { } nah && fertig.PaketFern is { } fernNetz)
            {
                // W11 (Nico 5a): Laternen, Tannen und Kuerbisse, nah die Paket-Modelle, fern einfache Kaesten
                _paket[false] = GlNetz.Laden(gl, nah);
                _paket[true] = GlNetz.Laden(gl, fernNetz);
            }
            _ampelLichter?.Freigeben(gl);
            _ampelLichter = fertig.AmpelLichter is { } lichter ? GlNetz.LadenMitNummern(gl, lichter) : null;
            }
            // die Autos behalten ihre Lage, wenn die Szene neu geladen wird (neue Orte sichtbar); eine Szene mit
            // anderer Festzeit (neuer Tag) oder ein neues Spiel bekommt sofort seinen eigenen Satz; aendert sich draussen
            // in derselben Stadt nur die Uhr, wechselt der Satz nach und nach (Patch A 0.29.1)
            if (spiel.Grafik is not null
                && FestVerkehr.Fuer(spiel.Szene.Fest, Tageslicht.FesteUhr ?? spiel.Jetzt.Uhr, spiel.Szene.Jahreszeit) is var satzNeu
                && (_verkehr is null || !_verkehr.Passt(spiel.Szene)
                    || (satzNeu != (_uebergang?.Neu ?? _satz) && (spiel.ImInnenraum || _spielNeu || _szeneFest != spiel.Szene.Fest))))
            {
                SatzSetzen(gl, spiel, satzNeu, jetzt);
            }
            _spielNeu = false;
            _szeneFest = spiel.Szene.Fest;
            _szeneNeu = false;
        }
        if (_spiel is { } s2 && _innenNeu && GlBereit)
        {
            // Weisung P8-55 (W12): schon hochgeladene Innenraeume (Vorrat) werden genommen, nicht mehr gebrauchte freigegeben
            if (s2.Innen is { } innen)
            {
                var geladen = InnenHochladen(gl, innen);
                _innen = geladen.Netz;
                _innenWaende = geladen.Waende;
            }
            else
            {
                _innen = null;
                _innenWaende = [];
            }
            InnenAufraeumen(gl, s2);
            _innenGeladen = s2.Innen;
            _innenNeu = false;
        }
        if (UhrSanft && Tageslicht.FesteUhr != _satzUhr)
        {
            _satzPruefen = true;
        }
        if (_spiel is { } s3 && GlBereit && _verkehr is not null && s3.Grafik is not null
            && ((_satzInnen && !s3.ImInnenraum) || (Tageslicht.FesteUhr != _satzUhr && !UhrSanft)))
        {
            // W11 (Teilplan 1): beim Betreten der Stadt (oder fester Uhr im Start-Test) sofort der richtige Satz
            var neu = FestVerkehr.Fuer(s3.Szene.Fest, Tageslicht.FesteUhr ?? s3.Jetzt.Uhr, s3.Szene.Jahreszeit);
            if (neu != _satz || _uebergang is not null)
            {
                SatzSetzen(gl, s3, neu, jetzt);
            }
            _satzPruefen = false;
        }
        else if (_spiel is { } s4 && GlBereit && _verkehr is not null && s4.Grafik is { } grafikU && !_laedtVor)
        {
            UebergangTakt(gl, s4, grafikU, jetzt);
        }
        _satzInnen = _spiel?.ImInnenraum ?? true;
        _satzUhr = Tageslicht.FesteUhr;
        var nachLaden = _uhr.Elapsed.TotalSeconds;
        // Welle Grafik G2a (Weisung P12-567): 1. Spiel-Lage, 2. Kamera, 3. Darstellung rechnen (ohne Grafikkarte),
        // 4. Zeichnen nur aus der fertigen Lage ueber die Zeichen-Schicht
        var (geht, springt) = SpielLageRechnen(jetzt, dt);
        var nachLogik = _uhr.Elapsed.TotalSeconds;
        var ichBewegt = KameraRechnen(jetzt, dt, geht, springt);
        var verdecktSek = DarstellungRechnen(_lage, jetzt, dt);
        _glSchicht ??= new GlSchicht(this);
        _glSchicht.Gl = gl;
        BildZeichnen(_glSchicht, _lage);
        LetzteZeichenaufrufe = _aufrufe;
        LetzteDreiecke = _dreiecke;
        LetzteStadtAufrufe = _festAufrufe;
        LetzteStadtDreiecke = _festDreiecke;
        LetzteZeichenzeitMs = (_uhr.Elapsed.TotalSeconds - jetzt) * 1000;
        BilderGesamt++;
        _bilder.Enqueue(jetzt);
        while (_bilder.Count > 0 && _bilder.Peek() < jetzt - 1)
        {
            _bilder.Dequeue();
        }
        var nachZeichnen = _uhr.Elapsed.TotalSeconds;
        BildGezeichnet?.Invoke();
        Messen(jetzt, abstandMs, nachLaden, nachLogik, verdecktSek, nachZeichnen, bytesBeginn, ruhte, startStempel);
        // Patch A 1.20.2: Dauer dieses Bilds fuer die Schaetzung, zu welchem Takt das naechste gezeigt wird
        _taktDauerZuletzt = Stopwatch.GetElapsedTime(startStempel).TotalSeconds;
        if (_spiel is not null && GlBereit)
        {
            Belastung.Bild(jetzt, LetzteZeichenzeitMs);
        }
        if (geht || springt || ichBewegt || Dauerlauf || jetzt < _nachlaufBis || jetzt < _weiterBis || (_verkehr is not null && _spiel is { ImInnenraum: false } && _verkehr.Laeuft(jetzt, VerkehrNurNachBedienen)))
        {
            // Welle Grafik G1: mit Bildbremse (Niedrig) erst nach 1 / Bilder Sekunden, sonst sofort wie vorher
            NaechstesBildAnfordern(jetzt);
        }
        else
        {
            _ruht = true;
        }
    }
}
