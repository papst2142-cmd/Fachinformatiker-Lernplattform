using System.Numerics;
using Avalonia;
using Avalonia.Controls;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Stadtbau;
using Lernplattform.Core.Spiel.Ton;
using Lernplattform.Core.Texte;

namespace Lernplattform.Spiel;

/// <summary>
/// Welle Grafik G2a (A 1.44.0, Weisung P12-567, Nico 1a): die Rechen-Teile eines Bilds, getrennt vom Zeichnen. Hier steht keine
/// Grafikkarte (kein GlInterface, Test <c>ZeichenSchichtTests</c>): 1. <see cref="SpielLageRechnen"/> (Spiel-Lage: Takt, Wege,
/// Haltung, Seite vor dem Bild), 2. <see cref="KameraRechnen"/> (Kamera folgt, Ich-Sicht), 3. <see cref="DarstellungRechnen"/>
/// (Ton, Licht, Sichtkegel, Verkehr, Bus, Zug, Figur, Personen, Durchsicht). Das Ergebnis steht in <see cref="BildLage"/>, das
/// Zeichnen (<see cref="BildZeichnen"/>) liest nur sie. Reihenfolge und Werte wie vor G2a (pixelgleich); was vorher mitten im
/// Zeichnen gerechnet wurde, steht jetzt davor, mit den Werten von damals (Ampelzeit vor dem Schritt, Mitte des Nachladens vor
/// der Fahrt).
/// </summary>
public sealed partial class StadtFlaeche
{
    /// <summary>Welle Grafik G2a: alles, was das Zeichnen eines Bilds braucht (ein Satz je Flaeche, jedes Bild neu gefuellt).</summary>
    private sealed class BildLage
    {
        public int Breite;
        public int Hoehe;
        public Vector3 Himmel;

        /// <summary>wird die Szene gezeichnet (GL bereit, Spiel, Kamera, Flaeche)? Sonst nur Loeschen.</summary>
        public bool Szene;

        /// <summary>Welle Grafik G2b: gibt es ein Spiel (Aufloesung unter 100 % nur dann)?</summary>
        public bool MitSpiel;

        /// <summary>Welle Grafik G2b: Ich-Sicht mit weniger als 24 Bit Tiefe (eigener Bildspeicher), vorn gerechnet.</summary>
        public bool IchTiefe;
        public Tageslicht.Licht Licht;
        public float Hell;
        public Vector3 Auge;
        public Matrix4x4 SichtProj;
        public bool Nachladen;
        public (float X, float Z)? NachladenZiel;
        public float NachladenMitteX;
        public float NachladenMitteZ;
        public GlNetz? Flaeche;
        public GlNetz? Gruen;
        public GlNetz? Paket;
        public GlNetz? Ampel;
        public double AmpelZeit;
        public bool Draussen;

        /// <summary>A 1.51.0: Szene fuer Jahreszeit, Bodenkarte und Laternen im Shader, vorn gelesen (der Strang liest kein Spiel).</summary>
        public StadtSzene? JahreszeitSzene;
        public Lichtkarte? Lichtkarte;
        public bool FernBild;

        /// <summary>Welle Grafik G3a: Tiefenbild der Verdeckung (null = ohne Verdeckung zeichnen).</summary>
        public Tiefenbild? Tiefe;
        public float Abstand;
        public int Mehrfach;

        public bool Verkehr;
        public readonly List<GlNetz> Freigeben = [];
        public bool AutoFern;
        public GrafikBibliothek? Grafik;
        public Verkehr? AltVorlage;
        public List<FestVerkehr.Gestalt>? AltGestalten;
        public int AltAnzahl;
        public Verkehr? NeuVorlage;
        public List<FestVerkehr.Gestalt>? NeuGestalten;
        public int NeuAnzahl;
        public Matrix4x4[] AltLagen = [];
        public Matrix4x4[] NeuLagen = [];
        public Matrix4x4[] ZugLagen = [];

        public StadtSzene? ZugSzene;
        public int ZugWagen;

        public Matrix4x4? ZielMarke;
        public FigurWahl Spieler;
        public Matrix4x4 FigurLage;
        public bool FigurWeg;
        public Innenraum? Innen;
        public readonly List<PersonBild> Personen = [];
        public bool IchNah;
        public bool RingZeigen;
        public Matrix4x4 Ring;
        public PyObjekt? Aussehen;

        // Welle Grafik G2b: was die Zeichen-Hilfen vorher selbst aus dem Spiel lasen (das Zeichnen liest kein Spiel mehr)
        public GrafikBibliothek? SpielGrafik;
        public int LieferZahl;
        public (Vector2 Mitte, Vector2 Aussen)? LieferLage;
        public IReadOnlyList<Innenraum.GlastuerLage> GlasLagen = [];
        public string TuerSchluessel = "";
        public IReadOnlyDictionary<int, TuerOffen>? TuerOffen;
        public List<Teil>? MarkTeile;
        public string MarkSchluessel = "";
    }

    private readonly BildLage _lage = new();

    /// <summary>Lagen der Fahrzeuge des neuen Satzes im Uebergang (die alten stehen in <see cref="_autoLagen"/>).</summary>
    private readonly Matrix4x4[] _autoLagenNeu = new Matrix4x4[AutosHoechstens];

    /// <summary>
    /// Teil 1 (Spiel-Lage): gehaltene Gehtasten, Weg, Mitfahrt, Zug, Haltung, Seite vor dem Bild. Gibt zurueck, ob die Figur
    /// geht und ob sie springt.
    /// </summary>
    private (bool Geht, bool Springt) SpielLageRechnen(double jetzt, double dt)
    {
        // Welle A 0.73.0: mit dem Bus unterwegs (selbst gefahren) folgt die Kamera dem Bus wie der gehenden Figur
        // Welle A 0.95.0 (Sammelliste 385): gehaltene Gehtasten zuerst (sie beenden einen angetippten Weg)
        // Patch A 1.20.2 (Nachtrag P12-452): je Teil des Bilds messen, ob Figur oder Kamera gegen die Gehrichtung gehen
        ZurueckBeginn(jetzt, dt);
        var freiGeht = FreiTakt(dt);
        ZurueckTeil(TeilFrei, jetzt, dt);
        var geht = (_spiel?.Fortschreiten(dt) ?? false) | (_spiel?.MitfahrtAktiv ?? false) | freiGeht | (_spiel?.ZugTakt(dt) ?? false);
        ZurueckTeil(TeilWeg, jetzt, dt);
        // Welle A 0.93.0 (Weisung P12-303): der Sprung laeuft je Bild weiter (nur Darstellung)
        var springt = _spiel?.HaltungTakt((float)dt) ?? false;
        VorBild?.Invoke();
        ZurueckTeil("Haltung und Seite vor dem Bild", jetzt, dt);
        return (geht, springt);
    }

    /// <summary>Teil 2 (Kamera): folgt der Figur, Ich-Sicht weiterfuehren. Gibt zurueck, ob sich die Ich-Sicht bewegt.</summary>
    private bool KameraRechnen(double jetzt, double dt, bool geht, bool springt)
    {
        var kamera = AktuelleKamera;
        if (geht)
        {
            _nachlaufBis = jetzt + 1.5;
            _verkehr?.Bedient(jetzt);
        }
        if ((geht || jetzt < _nachlaufBis) && kamera is not null && jetzt >= _folgenAb)
        {
            // Kamera folgt der Figur weich (nach der Ankunft noch kurz, bis sie mittig steht), solange
            // niemand selbst verschiebt
            var k = kamera.Folgen(_spiel!.FigurX, _spiel.FigurZ, dt);
            // Welle A 0.66.0 (Gelaende): die Hoehe folgt genauso weich (kein Ruckeln am Hang); ohne Gelaende bleibt sie 0
            if (!_spiel.ImInnenraum && _spiel.Szene.Gelaende is not null)
            {
                kamera.ZielY += (KameraZielHoehe(_spiel) - kamera.ZielY) * k;
            }
        }
        ZurueckTeil("Kamera folgt", jetzt, dt);
        var ichBewegt = false;
        if (_spiel is { } ichSpiel && kamera is not null && FesteKamera)
        {
            // Welle A 0.92.0 (Weisung P12-301): Ich-Sicht weiterfuehren (Auge, Uebergang, Gehrichtung, Pause beim Sitzen/Bus)
            ichBewegt = _ich.Takt(kamera, ichSpiel, (float)dt, _busMitFigur) && (kamera.IchAnteil != kamera.IchZiel || geht || springt);
            if (kamera.Ich != _ichWarAn)
            {
                _ichWarAn = kamera.Ich;
                _ich.RichtungNeu(kamera);
                IchAnsage?.Invoke(kamera.Ich, (kamera.Ich ? SpielProbeTexte.IchSichtAn + " " + IchSicht.Ansage(kamera, ichSpiel) : SpielProbeTexte.IchSichtAus));
            }
            else if (_ich.RichtungNeu(kamera))
            {
                IchAnsage?.Invoke(true, IchSicht.Ansage(kamera, ichSpiel));
            }
        }
        ZurueckTeil("Ich-Sicht", jetzt, dt);
        ZurueckEnde(geht);
        return ichBewegt;
    }

    /// <summary>
    /// Teil 3 (Darstellung rechnen): Ton, Groesse, Licht und Himmel, Sichtkegel, Verkehr und Bus, Zug, Figur, Personen und was
    /// durchsichtig wird; alles in <paramref name="l"/>. Gibt die Zeit fuer „verdeckt/durchsichtig“ in Sekunden zurueck.
    /// </summary>
    private double DarstellungRechnen(BildLage l, double jetzt, double dt)
    {
        var verdecktSek = 0.0;
        var kamera = AktuelleKamera;
        if (_spiel is { } tonSpiel && kamera is not null && TonDienst.Aktiv)
        {
            // Phase 8 W8: Schleifen der Stadt nach der Bildmitte (Fluss, Autos nach Naehe, Voegel)
            TonDienst.Takt(tonSpiel.ImInnenraum, tonSpiel.ImInnenraum ? null
                : Tonplan.Stadt(tonSpiel.Szene, kamera.ZielX, kamera.ZielZ, TonVerkehr(), _verkehr?.Laeuft(jetzt, VerkehrNurNachBedienen) == true && (_gestalten is null || _uebergang is not null)));
        }
        var skalierung = TopLevel.GetTopLevel(this)?.RenderScaling ?? 1;
        _aufloesungHoechstens = AufloesungHoechstens(skalierung);
        l.Breite = (int)Math.Max(1, Bounds.Width * skalierung);
        l.Hoehe = (int)Math.Max(1, Bounds.Height * skalierung);
        var himmel = Himmel();
        // Welle Grafik G2b: Farbe des Themas und „dunkel“ fuer das Zeichnen und Zwischenbilder festhalten (nur die Oberflaeche fragt Avalonia)
        _zwThemaHimmel = new Vector3(himmel.R / 255f, himmel.G / 255f, himmel.B / 255f);
        _bildDunkel = IstDunkel();
        l.MitSpiel = _spiel is not null;
        l.IchTiefe = IchTiefeNoetig;
        var licht = AktuellesLicht();
        var tagAnteil = (licht.Hell - 0.42f) / 0.58f;
        var hv = Vector3.Lerp(licht.Himmel, new Vector3(himmel.R / 255f, himmel.G / 255f, himmel.B / 255f), Math.Clamp(tagAnteil, 0f, 1f));
        l.Himmel = hv;
        DunstFestlegen(_spiel is { ImInnenraum: false }, hv);
        // Welle D1 (Teil C): ab dem Abstand der Fernformen (wie Autos und Laternen) die Stadt mit vereinfachter Fest-Deko
        // Welle Grafik G1: Abstand der Fernformen und des Kleingruens aus der Grafikstufe (Mittel = 25 und 18 wie vorher)
        var fernBild = kamera is not null && _gw.Fern(kamera.Abstand) && !OhneSparenFuerTests;
        var nachladen = _lader is not null && _spiel is { ImInnenraum: false };
        var flaeche = _spiel is null ? null : _spiel.ImInnenraum ? _innen
            : nachladen ? _boden
            : (fernBild ? _flaechen.GetValueOrDefault(StadtFern) : null) ?? _flaechen.GetValueOrDefault(ProbeWelt.Stadt);
        l.Szene = GlBereit && _spiel is not null && kamera is not null && flaeche is not null;
        l.Freigeben.Clear();
        l.Personen.Clear();
        l.Tiefe = null;
        if (!l.Szene)
        {
            return verdecktSek;
        }
        var spiel = _spiel!;
        var kam = kamera!;
        HilfenRechnen(l, spiel);
        l.Licht = licht;
        l.Hell = (_bildDunkel ? 0.72f : 1f) * licht.Hell;
        l.Auge = kam.Auge;
        _bildAuge = kam.Auge;
        l.Flaeche = flaeche;
        l.FernBild = fernBild;
        l.Nachladen = nachladen;
        l.Abstand = kam.Abstand;
        l.Draussen = !spiel.ImInnenraum;
        l.Lichtkarte = l.Draussen ? spiel.Szene.LichtFuerBild() : null;
        l.JahreszeitSzene = spiel.Szene;
        // Welle A 1.1.0 (Weisung P12-328): Blickfeld der Ich-Sicht aus dem Regler in der Karte „Steuerung“
        kam.IchBlickfeld = Lernplattform.Core.Spiel.Blickfeldbedienung.Grad;
        var sichtProj = kam.Sicht * kam.Projektion(l.Breite, l.Hoehe);
        l.SichtProj = sichtProj;
        LetzteSichtProj = sichtProj;
        LetzterAbstand = kam.Abstand;
        if (nachladen)
        {
            // Welle Nachladen: Ziel und Mitte mit der Lage der Figur vor der Fahrt dieses Bilds (wie vor G2a)
            l.NachladenZiel = ZielFuerProbe ?? (!NachladenGrosseKarte && spiel.WegEnde is { } ende && !spiel.ImInnenraum
                && MathF.Abs(ende.X - spiel.FigurX) + MathF.Abs(ende.Z - spiel.FigurZ) > Ladeplan.Vor ? ende : null);
            (l.NachladenMitteX, l.NachladenMitteZ) = NachladenMitte(spiel);
        }
        // Welle A 0.92.0: grosse Karte in der Ich-Sicht: nah voll, weiter Fernformen, hinter der Sichtweite (Dunst) nichts
        // A 1.58.1: was das Bild zeigt (gesperrte Ich-Sicht = Sicht hinter der Figur, IchSchutzRechnen)
        _ichFern = kam.IchAnteilBild > 0f && nachladen && !IchSichtweiteAusFuerTests ? new Vector2(kam.IchAuge.X, kam.IchAuge.Z) : null;
        _ichAnteil = kam.IchAnteilBild;
        // Weisung P8-52 (nur Leistungsprobe der Probe-APK): die Stadt mehrfach an derselben Stelle (sonst einmal)
        l.Mehrfach = spiel.ImInnenraum ? 1 : ProbeMehrfach;
        l.Gruen = !nachladen && !spiel.ImInnenraum && _gruen is not null && _gw.Gruen(kam.Abstand) ? _gruen : null;
        l.Paket = !nachladen && !spiel.ImInnenraum && _paket.TryGetValue(_gw.Fern(kam.Abstand), out var paket) ? paket : null;
        l.Ampel = !spiel.ImInnenraum ? _ampelLichter : null;
        // Welle A 0.60.0: Lampen der Ampeln nach dem Takt des Verkehrs (ohne Verkehr: Zeit 0), Zeit vor dem Schritt dieses Bilds
        l.AmpelZeit = _verkehr?.Zeit ?? 0;
        VerkehrRechnen(l, spiel, kam, jetzt, dt, sichtProj);
        ZugRechnen(l, spiel);
        if (IchSchutzRechnen(l, spiel, kam))
        {
            // A 1.58.1 (Sammelliste 575): die Sperre der Ich-Sicht hat sich in diesem Bild geaendert: Sicht und Auge neu
            l.Auge = kam.Auge;
            _bildAuge = kam.Auge;
            sichtProj = kam.Sicht * kam.Projektion(l.Breite, l.Hoehe);
            l.SichtProj = sichtProj;
            LetzteSichtProj = sichtProj;
            _ichFern = kam.IchAnteilBild > 0f && nachladen && !IchSichtweiteAusFuerTests ? new Vector2(kam.IchAuge.X, kam.IchAuge.Z) : null;
            _ichAnteil = kam.IchAnteilBild;
        }
        l.ZielMarke = spiel.Ziel is { } ziel ? Matrix4x4.CreateTranslation((float)ziel.X, spiel.ImInnenraum ? 0.03f
            : MathF.Max(StadtSzene.Hoehe.Uebergang + 0.012f, spiel.Szene.BodenHoehe((float)ziel.X, (float)ziel.Y) + 0.012f), (float)ziel.Y) : null;
        FigurRechnen(l, spiel, kam);
        var innen = spiel.Innen;
        l.Innen = innen;
        l.IchNah = IchNahBild(kam);
        if (innen is not null)
        {
            PersonenRechnen(l, spiel, innen);
            // Waende vor der Kamera und zwischen Auge und Figur halb durchsichtig (Sammelliste 102); Welle A 0.92.0 (Nico 4a):
            // in der Ich-Sicht keine Wand durchsichtig, Waende 2,5 m hoch und eine Decke darueber
            var d0 = _uhr.Elapsed.TotalSeconds;
            if (l.IchNah)
            {
                _durchsichtig.Clear();
            }
            else
            {
                innen.Durchsichtig(kam.Auge, spiel.FigurX, spiel.FigurZ, Innenraum.FigurHoehe, _durchsichtig);
            }
            verdecktSek += _uhr.Elapsed.TotalSeconds - d0;
            LetzteIchDecke = l.IchNah;
            VerdecktZahl = _durchsichtig.Count;
            l.RingZeigen = false;
        }
        else
        {
            LetzteIchDecke = false;
            // Haeuser; wer zwischen Auge und Figur steht, halb durchsichtig (Sammelliste 102)
            var v0 = _uhr.Elapsed.TotalSeconds;
            if (l.IchNah)
            {
                // Welle A 0.92.0: in der Ich-Sicht steht nichts zwischen Auge und Figur
                _verdeckt.Clear();
            }
            else
            {
                spiel.Szene.Verdeckt(kam.Auge, spiel.FigurX, spiel.FigurZ, Figur.StadtHoehe, _verdeckt);
            }
            // Welle Grafik G3a (Weisung P12-578): Tiefenbild der Verdeckung (ohne die durchsichtigen Haeuser)
            VerdeckungRechnen(l, kam, sichtProj);
            verdecktSek += _uhr.Elapsed.TotalSeconds - v0;
            VerdecktZahl = _verdeckt.Count;
            // Nachtrag 1 zu P7-13 (Wunsch 2): Kreis um die Figur in ihrer Kreisfarbe, ohne Tiefenpruefung
            // (kein Haus, Baum oder Schild verdeckt ihn), danach die Figur noch einmal ganz vorn
            // Welle A 1.22.0: sitzt die Figur im Zug, auch kein Kreis und keine Figur ganz vorn
            l.RingZeigen = !_busMitFigur && !spiel.FigurImZug && !l.IchNah;
            if (l.RingZeigen)
            {
                var ring = spiel.Haltung is { } hr ? new Vector2(hr.Ort.X, hr.Ort.Z) : new Vector2(spiel.FigurX, spiel.FigurZ);
                l.Ring = Matrix4x4.CreateTranslation(ring.X, FigurHoehe(spiel) + 0.01f, ring.Y);
            }
        }
        return verdecktSek;
    }

    /// <summary>Verkehr einen Schritt weiter (oder Uebergang), Bus der Figur, Lagen der Fahrzeuge.</summary>
    private void VerkehrRechnen(BildLage l, StadtSpiel spiel, Kamera kamera, double jetzt, double dt, Matrix4x4 sichtProj)
    {
        l.Verkehr = !spiel.ImInnenraum && _verkehr is not null && spiel.Grafik is not null;
        if (!l.Verkehr)
        {
            return;
        }
        var grafikA = spiel.Grafik!;
        var schritt = AutoSchritt > 0 ? AutoSchritt : _verkehr!.Laeuft(jetzt, VerkehrNurNachBedienen) ? dt : 0;
        if (_verkehrVoraus > 0)
        {
            // Welle Grafik G2b: was im Zwischenbild schon gefahren ist, faehrt nicht noch einmal (ohne Zwischenbild 0: wie vorher)
            var voraus = Math.Min(_verkehrVoraus, schritt);
            schritt -= voraus;
            _verkehrVoraus = 0;
        }
        if (_uebergang is { } u)
        {
            // Patch A 0.29.1: tauschen nur ausserhalb des Sichtkegels, am Rundlauf oder nach der Hoechstzeit
            u.Schritt(schritt, spiel.FigurX, spiel.FigurZ, (p, halb) => FestUebergang.ImSichtkegel(sichtProj, p, halb));
            if (u.Fertig)
            {
                // Welle Grafik G2a: der neue Satz ist sofort da; die alten Netze gibt das Zeichnen an derselben Stelle frei
                UebergangZustandAbschliessen(l.Freigeben);
            }
        }
        else if (schritt > 0)
        {
            // Welle A 0.73.0: sitzt die Figur im Bus, haelt kein Auto fuer sie (sie ist nicht auf der Fahrbahn)
            var (fx, fz) = spiel.SitztImBus ? (-1000f, -1000f) : (spiel.FigurX, spiel.FigurZ);
            _verkehr!.Weiter(schritt, fx, fz);
        }
        // Welle A 0.73.0 (Weisung P12-239): Bus an der Haltestelle der Figur, Ein- und Aussteigen, im Bus mitfahren
        spiel.MitfahrtTakt(_uebergang?.Verkehr ?? _verkehr, schritt);
        if (spiel.SitztImBus)
        {
            // die Figur sitzt im Bus (sie selbst wird nicht gezeichnet, der Bus faehrt sie)
            _busMitFigur = true;
        }
        AutoLagenSetzen(l, kamera, grafikA, spiel.ImBus);
    }

    /// <summary>
    /// Fernform und Lagen der Fahrzeuge beider Saetze in die Lage (Bild und Zwischenbild); <paramref name="imBus"/> = die Figur faehrt im
    /// ersten Bus der Linie (im Zwischenbild nie).
    /// </summary>
    private void AutoLagenSetzen(BildLage l, Kamera kamera, GrafikBibliothek grafikA, bool imBus)
    {
        // ab AutoFern Abstand eine einfache Fernform (zwei Kaesten in der Hauptfarbe des Autos)
        l.AutoFern = _gw.Fern(kamera.Abstand);
        l.Grafik = grafikA;
        Func<Verkehr.Auto, bool>? zeigen = _uebergang is { } u2 ? u2.Aktiv : null;
        l.AltVorlage = _uebergang?.AltVerkehr ?? _verkehr!;
        l.AltGestalten = _gestalten;
        l.AltLagen = _autoLagen;
        l.NeuLagen = _autoLagenNeu;
        l.AltAnzahl = AutoLagenRechnen(_gestalten, l.AltVorlage, zeigen, l.AutoFern, grafikA, _autoLagen, imBus, _autoKaesten);
        l.NeuVorlage = null;
        l.NeuGestalten = null;
        l.NeuAnzahl = 0;
        if (_uebergang is { } u3)
        {
            l.NeuVorlage = u3.NeuVerkehr;
            l.NeuGestalten = _neuGestalten;
            l.NeuAnzahl = AutoLagenRechnen(_neuGestalten, u3.NeuVerkehr, zeigen, l.AutoFern, grafikA, _autoLagenNeu, imBus, _autoKaestenNeu);
        }
    }

    /// <summary>
    /// Lagen der Autos oder Festgestalten eines Satzes (wie vor G2a in <c>SatzZeichnen</c>); <paramref name="vorlage"/> = Verkehr
    /// des Satzes (gleiche Reihenfolge wie die Netze), <paramref name="zeigen"/> = nur diese Fahrzeuge zeigen. Gibt die Zahl der
    /// Lagen zurueck; der erste Bus der Linie faehrt die Figur (<see cref="_busMitFigur"/>). A 1.58.1: <paramref name="kaesten"/>
    /// bekommt je Lage den Kasten des Fahrzeugs (Schutz der Ich-Sicht, <see cref="IchSchutzRechnen"/>; Wartende: leer).
    /// </summary>
    private int AutoLagenRechnen(List<FestVerkehr.Gestalt>? gestalten, Verkehr vorlage, Func<Verkehr.Auto, bool>? zeigen, bool fern,
        GrafikBibliothek grafik, Matrix4x4[] lagen, bool imBus, FahrzeugKasten[] kaesten)
    {
        if (gestalten is not null)
        {
            // W11: Festgestalten im selben Zeichenaufruf wie die Autos (nah alle Schrittbilder, das gezeigte je Gestalt)
            var gezeigt = FestVerkehr.Gezeigt(gestalten, _gw.AutosHalb);
            var zahl = FestVerkehr.Lagen(gezeigt, vorlage, fern, lagen, zeigen);
            GestaltKaesten(gezeigt, fern, kaesten, zahl);
            return zahl;
        }
        // Welle Grafik G1: bei „halb“ nur jedes zweite Auto (gleiche Auswahl wie die Netze)
        var autos = FestVerkehr.Gezeigt(vorlage, _gw.AutosHalb);
        // Welle A 0.61.0: nach den Fahrzeugen die wartenden Figuren der Haltestellen (gleiche Reihenfolge wie die Netze)
        var anzahl = Math.Min(autos.Count + vorlage.Wartende.Count, AutosHoechstens);
        for (var i = autos.Count; i < anzahl; i++)
        {
            var w = vorlage.Wartende[i - autos.Count];
            kaesten[i] = FahrzeugKasten.Leer;
            if (!vorlage.Sichtbar(w) || (zeigen is not null && _uebergang is not null) || grafik.Modell(FestVerkehr.WartendModell) is not { } fm)
            {
                lagen[i] = Matrix4x4.CreateScale(0) * Matrix4x4.CreateTranslation(0, -1000, 0);
                continue;
            }
            var fa = new Vector3((fm.Min.X + fm.Max.X) / 2, fm.Min.Y, (fm.Min.Z + fm.Max.Z) / 2);
            lagen[i] = StadtSzene.Lage(fm, fa, new Vector3(FestVerkehr.Massstab(fm)), new Vector3(w.Ort.X, StadtSzene.Hoehe.Gehweg + 0.012f, w.Ort.Y), w.Blick);
        }
        for (var i = 0; i < Math.Min(autos.Count, anzahl); i++)
        {
            var auto = autos[i];
            kaesten[i] = FahrzeugKasten.Leer;
            if (zeigen is not null && !zeigen(auto))
            {
                lagen[i] = Matrix4x4.CreateScale(0) * Matrix4x4.CreateTranslation(0, -1000, 0);
            }
            else if (grafik.Modell(Fahrzeugmodelle.Zeichnen(auto.Modell)) is { } am)
            {
                // Sammelliste 493: Ort wie bisher, Blick als Achse Heck-Front (glatt in Kurven)
                var (ort, richtung) = (auto.Lage(auto.Weg).Ort, auto.Blick(auto.Weg));
                if (imBus && _spiel is { } mitfahrt && auto.Nummer == Buslinie.ErsteNummer)
                {
                    _busMitFigur = true;
                    // Welle A 0.67.0 (Sammelliste 302, Nico 5a): der erste Bus der Linie faehrt die Figur im Zeitraffer
                    // (kein eigener Zeichenaufruf); danach steht er wieder auf seinem Umlauf
                    var winkel = mitfahrt.FigurRichtung * MathF.PI / 180f;
                    (ort, richtung) = (new Vector2(mitfahrt.FigurX, mitfahrt.FigurZ), new Vector2(MathF.Sin(winkel), MathF.Cos(winkel)));
                }
                var anker = new Vector3((am.Min.X + am.Max.X) / 2, am.Min.Y, (am.Min.Z + am.Max.Z) / 2);
                kaesten[i] = new FahrzeugKasten(am.Min, am.Max);
                lagen[i] = StadtSzene.Lage(am, anker, new Vector3(StadtSzene.Meter * 1.1f), new Vector3(ort.X, StadtSzene.Hoehe.Strasse, ort.Y), richtung);
            }
        }
        return anzahl;
    }

    /// <summary>Welle A 1.22.0 (V2 „Zug sichtbar“): Lagen der Wagen (der Zug einzeln, damit er fahren kann); drinnen kein Zug.</summary>
    private void ZugRechnen(BildLage l, StadtSpiel spiel)
    {
        LetzteZugAufrufe = 0;
        LetzteZugDreiecke = 0;
        l.ZugSzene = null;
        l.ZugWagen = 0;
        var szene = spiel.Szene;
        if (spiel.ImInnenraum || szene.Zug is not { } bahn || spiel.ZugVorne is not { } vorne)
        {
            LetzteZugLagen = [];
            return;
        }
        bahn.Lagen(szene, vorne, _zugLagen);
        LetzteZugLagen = [.. _zugLagen.AsSpan(0, bahn.Wagen.Count)];
        l.ZugSzene = szene;
        l.ZugLagen = _zugLagen;
        l.ZugWagen = bahn.Wagen.Count;
    }

    /// <summary>Die Spielfigur: welches Netz (Haltung, Bewegung, Bild) und wo; weg im Bus oder Zug.</summary>
    private void FigurRechnen(BildLage l, StadtSpiel spiel, Kamera kamera)
    {
        var innen = spiel.Innen;
        var groesse = innen is null ? Figur.StadtHoehe : Innenraum.FigurHoehe;
        var aussehen = spiel.Ablauf.Stand.Profil is { } profil ? SpielDaten.Get(profil, "aussehen") as PyObjekt : null;
        l.Aussehen = aussehen;
        // Sammelliste 125: Bild der Schrittbewegung nach dem zurueckgelegten Weg (nie nach der Uhr)
        var bild = ProbeBild >= 0 ? ProbeBild : spiel.SchrittBild;
        if (spiel.Haltung is { } h)
        {
            // Welle A 0.81.0 (Sammelliste 349): sitzend (Haltung der Personen am Schreibtisch) oder liegend (stehende Figur
            // auf dem Ruecken, Kopf gegen den Blick, ohne Kopfbedeckung) auf dem Platz
            // Sammelliste 351 (Weisung P12-276): ohne Tisch die Haltung mit den Haenden auf den Knien, Lage aus StadtSpiel.HaltungLage
            l.Spieler = h.Liegt
                ? new FigurWahl("#spieler-liegt", aussehen, OhneKopf(spiel.Kleidung), null, -1)
                : new FigurWahl("#spieler", aussehen, spiel.Kleidung, Figur.SitzBild(spiel.HaltungArt ?? SitzArt.Sitzen, spiel.MeinPlatz?.Modell), 0);
            l.FigurLage = StadtSpiel.HaltungLage(h, groesse, innen is null ? FigurHoehe(spiel) : 0f);
        }
        else
        {
            // Welle A 0.92.0 (Weisung P12-301 Punkt 3): in der Ich-Sicht ohne Kopf (das Auge sitzt darin)
            // Welle A 0.93.0 (Weisung P12-303): geduckt, kriechend oder im Sprung das Modell der Haltung (Tabelle Figur.HaltungBild),
            // im Sprung um die Sprunghoehe angehoben; die Figur steht logisch weiter an ihrer Stelle
            l.Spieler = spiel.HaltungModell is { } modell
                ? new FigurWahl("#spieler", aussehen, spiel.Kleidung, modell, spiel.HaltungBildNummer, IchNahBild(kamera))
                : new FigurWahl("#spieler", aussehen, spiel.Kleidung, spiel.Bewegung, bild, IchNahBild(kamera));
            // Welle A 0.99.0 (Sammelliste 400): geduckt oder kriechend gehend wiegt sich die Figur leicht im Schritt (die Haltung
            // hat kein eigenes Gehbild; Wiegen um die Laengsachse und kleines Heben nach dem Weg, nur Darstellung)
            // Welle A 1.7.0 (Sammelliste 447): robbend bewegt sich die Figur selbst, sie wiegt sich nicht
            var wiegen = spiel.HaltungModell is { } hm && hm != Figur.Robben && !spiel.Springt && (spiel.Geht || spiel.FreiUnterwegs)
                ? Matrix4x4.CreateRotationZ(0.06f * MathF.Sin((float)(spiel.Schrittweg / spiel.Zyklus * 4 * Math.PI)))
                    * Matrix4x4.CreateTranslation(0, 0.012f * MathF.Abs(MathF.Sin((float)(spiel.Schrittweg / spiel.Zyklus * 4 * Math.PI))), 0)
                : Matrix4x4.Identity;
            l.FigurLage = Matrix4x4.CreateScale(groesse) * wiegen * Matrix4x4.CreateRotationY(IchSicht.FigurDrehung(kamera, spiel) * MathF.PI / 180f)
                * Matrix4x4.CreateTranslation(spiel.FigurX, (innen is null ? FigurHoehe(spiel) : 0f) + (spiel.SprungHoehe * groesse), spiel.FigurZ);
        }
        // Welle A 1.22.0: im Zug sitzt die Figur im Zug (sie selbst wird nicht gezeichnet)
        l.FigurWeg = _busMitFigur || spiel.FigurImZug;
        LetzteFigurLage = l.FigurWeg ? null : l.FigurLage;
    }

    /// <summary>
    /// Welle Grafik G2b (offener Punkt aus P12-348): Spielwerte der Zeichen-Hilfen (Figuren-Grafik, Lieferpaket, Glastueren, Raumtueren,
    /// Markierung beim Einrichten) vorn ablegen; Werte und Reihenfolge wie vorher im Zeichnen (pixelgleich).
    /// </summary>
    private void HilfenRechnen(BildLage l, StadtSpiel spiel)
    {
        l.SpielGrafik = spiel.Grafik;
        var innen = spiel.Innen;
        if (innen is null)
        {
            l.LieferZahl = spiel.PaketeVorDerTuer;
            l.LieferLage = l.LieferZahl > 0 ? Lieferpaket.Lage(spiel.Szene, spiel.Stadt) : null;
            l.GlasLagen = [];
            l.TuerOffen = null;
            l.MarkTeile = null;
            return;
        }
        l.LieferZahl = 0;
        l.LieferLage = null;
        l.GlasLagen = innen.GlastuerZahl == 0 ? [] : spiel.GlastuerLagen();
        if (innen.RaumTueren.Count > 0)
        {
            var offen = spiel.TuerenAn ? spiel.OffeneTueren : AlleZu;
            l.TuerSchluessel = string.Join(",", offen.OrderBy(o => o.Key).Select(o => $"{o.Key}:{o.Value.AngelVon}:{o.Value.Seite}"));
            // nur wenn das Netz neu gebaut wird, eine eigene Kopie (die Tueren des Spiels aendert die Oberflaeche)
            l.TuerOffen = _tuerBlaetter is { } t && ReferenceEquals(t.Raum, innen) && t.Schluessel == l.TuerSchluessel ? null
                : new Dictionary<int, TuerOffen>(offen);
        }
        else
        {
            l.TuerOffen = null;
        }
        MarkierungRechnen(l, spiel);
    }

    /// <summary>Personen drinnen: sitzend am Schreibtisch mit dem Gesicht zum Tisch, sonst stehend mit Blick zur Spielfigur.</summary>
    private static void PersonenRechnen(BildLage l, StadtSpiel spiel, Innenraum innen)
    {
        var groesse = Innenraum.FigurHoehe;
        foreach (var person in innen.Personen)
        {
            if (innen.Sitz(person) is { } sitz)
            {
                // Phase 9 W1 (Weisung P9-3): auf dem Schreibtischstuhl sitzend, mit dem Gesicht zum Tisch
                l.Personen.Add(new PersonBild(new FigurWahl(person.Id, person.Aussehen, null, Figur.Sitzen, 0), Matrix4x4.CreateScale(groesse)
                    * Matrix4x4.CreateRotationY(sitz.Blick) * Matrix4x4.CreateTranslation(sitz.X, 0, sitz.Z),
                    person.Auftrag ? Matrix4x4.CreateTranslation(sitz.X, groesse + 0.25f, sitz.Z) : null));
                continue;
            }
            // Personen schauen zur Spielfigur
            var blick = MathF.Atan2(spiel.FigurX - person.X, spiel.FigurZ - person.Z);
            l.Personen.Add(new PersonBild(new FigurWahl(person.Id, person.Aussehen), Matrix4x4.CreateScale(groesse) * Matrix4x4.CreateRotationY(blick)
                * Matrix4x4.CreateTranslation(person.X, 0, person.Z),
                person.Auftrag ? Matrix4x4.CreateTranslation(person.X, groesse + 0.25f, person.Z) : null));
        }
    }
}
