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
    /// <summary>
    /// Welle Grafik G2b (A 1.45.0, Weisung P12-567): Werte eines Bilds vom vorderen Teil (Oberflaeche) fuer das Zeichnen (Zeichen-Strang)
    /// und den Abschluss (wieder Oberflaeche). Ein Satz je Flaeche: das naechste Bild beginnt erst, wenn das Zeichnen fertig ist.
    /// </summary>
    private struct BildSchritte
    {
        public double Jetzt;
        public double AbstandMs;
        public double NachLaden;
        public double NachLogik;
        public double VerdecktSek;
        public double NachZeichnen;
        public long BytesBeginn;
        public bool Ruhte;
        public long StartStempel;
        public bool Geht;
        public bool Springt;
        public bool IchBewegt;

        /// <summary>Welle Grafik G2b: laufende Nummer des vorderen Teils (fuer <see cref="NaechstesBildAsync"/>).</summary>
        public long Nummer;

        /// <summary>Welle Grafik G2b: Speicher, den das Zeichnen im Zeichen-Strang angelegt hat (auf der Oberflaeche 0, dort zaehlt der Faden selbst).</summary>
        public long BytesHinten;
    }

    private BildSchritte _schritte;

    /// <summary>Welle Grafik G2b: Zahl der begonnenen vorderen Teile und Nummer des zuletzt fertigen Bilds.</summary>
    private long _vorneZahl;
    private long _nachherNummer;

    /// <summary>Welle Grafik G2b: Faden der Oberflaeche (vorn gesetzt), damit das Zeichnen seinen Speicher im Strang mitzaehlt.</summary>
    private int _vorneFaden;

    /// <summary>Welle Grafik G2b: Speicher der Zwischenbilder im Strang seit dem letzten Bild (zaehlt im naechsten Bild mit).</summary>
    private long _bytesZwischen;

    /// <summary>Alter Weg und Ring ohne eigenen Strang: das ganze Bild auf der Oberflaeche, Reihenfolge wie vor G2b (pixelgleich).</summary>
    protected override void OnOpenGlRender(GlInterface gl, int fb)
    {
        if (BildVorne(gl, fb))
        {
            BildHinten(gl, fb);
            BildNachher();
        }
    }

    /// <summary>Welle Grafik G2b: mit eigenem Zeichen-Strang zeichnet die Oberflaeche nur, solange vorgeladen wird (Ladeanzeige).</summary>
    protected override bool TeilbarJetzt => GlBereit && !_laedtVor;

    protected override bool OnBildVorne(GlInterface gl) => BildVorne(gl, -1);

    protected override void OnBildHinten(GlInterface gl, int fb) => BildHinten(gl, fb);

    protected override void OnBildNachher() => BildNachher();

    /// <summary>
    /// Vorderer Teil eines Bilds (Oberflaeche, Kontext gilt): Takt, Laden, Spiel-Lage, Kamera, Darstellung rechnen. <paramref name="fb"/>
    /// = Ziel-Bildspeicher, wenn das ganze Bild hier gezeichnet wird, sonst -1 (der Zeichen-Strang waehlt ihn). Gibt zurueck, ob
    /// gezeichnet werden soll (nein: Vorladen hat sein Bild selbst gezeichnet oder kann ohne Bildspeicher nicht zeichnen).
    /// </summary>
    private unsafe bool BildVorne(GlInterface gl, int fb)
    {
        ZwischenUebernehmen();
        _busMitFigur = false;
        var jetzt = _uhr.Elapsed.TotalSeconds;
        var startStempel = Stopwatch.GetTimestamp();
        var ruhte = _ruht;
        _ruht = false;
        var bytesBeginn = GC.GetAllocatedBytesForCurrentThread();
        _vorneFaden = Environment.CurrentManagedThreadId;
        var nummer = ++_vorneZahl;
        PcTaktPruefen(false);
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
            _taktzaehler.Setzen(_gw.BilderHoechstens, TaktHertz);
            var wechsel = Volatile.Read(ref _wechselLetztes);
            var taktDt = _taktzaehler.Bild(Sekunden(startStempel), _taktDauerZuletzt,
                wechsel > _taktBildBeginn && _taktBildBeginn > 0 ? Sekunden(wechsel) : double.NaN);
            dt = _letztesBild < 0 ? 0 : Math.Min(taktDt, 0.1);
            TaktBildMerken(startStempel);
        }
        _aufrufe = 0;
        _dreiecke = 0;
        Array.Clear(_aufrufeTeil);
        _festAufrufe = 0;
        _festDreiecke = 0;
        _letztesBild = jetzt;
        if (fb >= 0)
        {
            _zielFb = fb;
        }
        // Welle G1 A 1.43.0: Waerme und Last melden, bevor die Werte dieses Bilds feststehen
        AnpassungMelden(jetzt, abstandMs, ruhte);
        GrafikWerteUebernehmen(gl);
        if (GlBereit && fb >= 0)
        {
            GenauigkeitMelden(gl, fb);
        }
        if (_laedtVor && GlBereit)
        {
            if (fb < 0)
            {
                // Welle Grafik G2b: Vorladen zeichnet auf der Oberflaeche (das naechste Bild nimmt den ganzen Weg dort)
                RequestNextFrameRendering();
                return false;
            }
            VorladenBild(gl, jetzt, abstandMs, bytesBeginn, ruhte, startStempel);
            return false;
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
            _hausHuelle.Clear();
            // Welle Grafik G3b (V5): das Zugnetz einer anderen Szene (alte Stadt) hielte deren Szene fest, bis wieder ein Zug
            // gezeichnet wird (Rueckfahrt ohne Szene am Bahnhof); es entsteht beim naechsten Zug neu, wie bei jedem Szenenwechsel
            if (_zugSzene is not null && !ReferenceEquals(_zugSzene, spiel.Szene))
            {
                ZugFrei(gl);
            }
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
                HuelleSetzen(haus, Huelle.Fuer(fertig.Haeuser[haus]));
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
        _schritte = new BildSchritte
        {
            Jetzt = jetzt, AbstandMs = abstandMs, NachLaden = nachLaden, NachLogik = nachLogik, VerdecktSek = verdecktSek, BytesBeginn = bytesBeginn,
            Ruhte = ruhte, StartStempel = startStempel, Geht = geht, Springt = springt, IchBewegt = ichBewegt, Nummer = nummer,
        };
        ZwischenVormerken(jetzt, geht || springt || ichBewegt);
        return true;
    }

    /// <summary>Zeichnen eines Bilds aus der fertigen Lage (Zeichen-Strang oder Oberflaeche); keine Spielregel, kein Avalonia.</summary>
    private void BildHinten(GlInterface gl, int fb)
    {
        _zielFb = fb;
        if (GlBereit)
        {
            GenauigkeitMelden(gl, fb);
        }
        var bytesHinten = GC.GetAllocatedBytesForCurrentThread();
        _glSchicht ??= new GlSchicht(this);
        _glSchicht.Gl = gl;
        // Welle Grafik G3a: Verdeckung dieses Bilds (vorn gerechnet), Gespartes gesondert gezaehlt
        _zeichenTiefe = _lage.Tiefe;
        _verdecktDreiecke = 0;
        _verdecktAufrufe = 0;
        try
        {
            BildZeichnen(_glSchicht, _lage);
        }
        finally
        {
            _zeichenTiefe = null;
        }
        LetzteVerdeckungAn = _lage.Tiefe is not null;
        LetzteVerdecktDreiecke = _verdecktDreiecke;
        LetzteVerdecktAufrufe = _verdecktAufrufe;
        LetzteZeichenaufrufe = _aufrufe;
        _aufrufeTeil.CopyTo(LetzteAufrufeJeTeil, 0);
        TeileZeileSetzen();
        LetzteDreiecke = _dreiecke;
        LetzteStadtAufrufe = _festAufrufe;
        LetzteStadtDreiecke = _festDreiecke;
        LetzteZeichenzeitMs = (_uhr.Elapsed.TotalSeconds - _schritte.Jetzt) * 1000;
        _schritte.NachZeichnen = _uhr.Elapsed.TotalSeconds;
        _schritte.BytesHinten = Environment.CurrentManagedThreadId == _vorneFaden ? 0 : GC.GetAllocatedBytesForCurrentThread() - bytesHinten;
        // Welle Grafik G3a: Leseauftrag der Messung zuletzt (alle Werte dieses Bilds stehen schon fest)
        LesenNachBild(gl, fb, _lage.Breite, _lage.Hoehe);
        // B-08 / B-09 (2a): einmal je Version die GPU-Zeit je Teil (nach allen Zaehlern dieses Bilds)
        TeilprobeNachBild(gl);
    }

    /// <summary>Abschluss eines Bilds auf der Oberflaeche: Zaehler, Bild gezeichnet, Messen, naechstes Bild anfordern.</summary>
    private void BildNachher()
    {
        GenauigkeitInDenKopf();
        var b = _schritte;
        var jetzt = b.Jetzt;
        BilderGesamt++;
        _bilder.Enqueue(jetzt);
        _nachherNummer = b.Nummer;
        while (_bilder.Count > 0 && _bilder.Peek() < jetzt - 1)
        {
            _bilder.Dequeue();
        }
        BildGezeichnet?.Invoke();
        Messen(jetzt, b.AbstandMs, b.NachLaden, b.NachLogik, b.VerdecktSek, b.NachZeichnen, b.BytesBeginn, b.Ruhte, b.StartStempel,
            b.BytesHinten + Interlocked.Exchange(ref _bytesZwischen, 0));
        // Patch A 1.20.2: Dauer dieses Bilds fuer die Schaetzung, zu welchem Takt das naechste gezeigt wird
        _taktDauerZuletzt = Stopwatch.GetElapsedTime(b.StartStempel).TotalSeconds;
        if (_spiel is not null && GlBereit)
        {
            Belastung.Bild(jetzt, LetzteZeichenzeitMs);
        }
        if (b.Geht || b.Springt || b.IchBewegt || Dauerlauf || TexturenWarten || jetzt < _nachlaufBis || jetzt < _weiterBis || (_verkehr is not null && _spiel is { ImInnenraum: false } && _verkehr.Laeuft(jetzt, VerkehrNurNachBedienen)))
        {
            // Welle Grafik G1: mit Bildbremse (Niedrig) erst nach 1 / Bilder Sekunden, sonst sofort wie vorher
            NaechstesBildAnfordern(jetzt);
        }
        else
        {
            _ruht = true;
            PcTaktPruefen(true);
            ZwischenRuht();
        }
    }
}
