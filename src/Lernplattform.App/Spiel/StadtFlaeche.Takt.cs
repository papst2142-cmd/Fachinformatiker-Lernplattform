using System.Diagnostics;
using System.Globalization;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Rendering.Composition;
using Lernplattform.Core.Spiel.Probe;

namespace Lernplattform.Spiel;

/// <summary>
/// Patch A 1.20.2 (Weisung P12-451 Punkt 2 und 5, Nachtrag P12-452): Messung im Takt des Bildschirms fuer den Bericht
/// (<c>spiel_bilder.log</c>). Je langsamem Bild: wann nach seinem Takt das Bild angefordert wurde und das Zeichnen begann, wie
/// viele Takte seit dem Bild davor vergingen und wann der Bildschirm das Bild davor uebernahm (Pufferwechsel). Je Bild, in dem
/// die Figur oder die Kamera gegen die Gehrichtung geht: eine Zeile mit Wert, Stelle im Ablauf und Zeit. Nur Messung, sie
/// aendert nichts am Spiel.
/// </summary>
public sealed partial class StadtFlaeche
{
    /// <summary>Ab so viel (Welt-Einheiten) gegen die Gehrichtung in einem Teil des Bilds zaehlt es als „zurueck“.</summary>
    public const float ZurueckAb = Rueckgang.Ab;

    private long _taktBildBeginn;
    private long _taktAnforderungBild;
    private long _wechselVorher;
    private long _wechselLetztes;
    private double _taktDauerZuletzt;

    /// <summary>Takt-Angaben des laufenden Bilds (fuer die Zeile eines langsamen Bilds), null ohne Takt-Rueckruf.</summary>
    private string? TaktText()
    {
        if (!MitTakt || _taktBildBeginn == 0)
        {
            return null;
        }
        var z = _taktzaehler;
        var beginn = z.NachTaktMs(Sekunden(_taktBildBeginn));
        var teile = new List<string>(4)
        {
            string.Create(CultureInfo.InvariantCulture, $"Takt: {z.TakteZuletzt} Takte seit dem Bild davor (Soll {z.TakteJeBild}), Zeichnen ab +{BildZeiten.Ms(beginn)} ms nach dem Takt"),
        };
        if (_taktAnforderungBild > 0)
        {
            var vor = (_taktBildBeginn - _taktAnforderungBild) * 1000.0 / Stopwatch.Frequency;
            teile.Add("angefordert " + BildZeiten.Ms(vor) + " ms vorher");
        }
        if (_wechselVorher > 0)
        {
            var wechsel = (_taktBildBeginn - _wechselVorher) * 1000.0 / Stopwatch.Frequency;
            teile.Add("Pufferwechsel des Bilds davor " + BildZeiten.Ms(wechsel) + " ms vorher");
        }
        return string.Join(", ", teile);
    }

    /// <summary>Zu Beginn eines Bilds mit Takt: Zeitpunkte merken und den Pufferwechsel dieses Bilds abwarten (Faden des Bildschirms).</summary>
    private void TaktBildMerken(long startStempel)
    {
        _taktBildBeginn = startStempel;
        _taktAnforderungBild = _anforderungTakt > 0 && _anforderungTakt <= startStempel ? _anforderungTakt : 0;
        _wechselVorher = Volatile.Read(ref _wechselLetztes);
        var zeit = _bildZeit;
        var marke = Marke;
        try
        {
            // das Zeichnen laeuft vor dem Abschicken der Aenderungen: der naechste Stapel enthaelt dieses Bild
            // Patch A 1.20.3 (Weisung P12-454 Punkt 1): dazu die Zeit vom Beginn des Zeichnens bis zur Uebernahme (Abgabe)
            // Patch A 1.20.4 (Weisung P12-457 Punkt 2): dazu die Teile: Uebernahme des Stapels durch den Faden des Bildschirms
            // (Processed) und Beginn seines Zeichnens der Oberflaeche (Marke hinter der Flaeche)
            var stapel = ElementComposition.GetElementVisual(this)?.Compositor.RequestCompositionBatchCommitAsync();
            if (stapel is null)
            {
                return;
            }
            marke?.Melden();
            var uebernommen = new System.Runtime.CompilerServices.StrongBox<long>();
            stapel.Processed.ContinueWith(_ => Volatile.Write(ref uebernommen.Value, Stopwatch.GetTimestamp()),
                CancellationToken.None, TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
            stapel.Rendered.ContinueWith(_ =>
                {
                    var wechsel = Stopwatch.GetTimestamp();
                    Volatile.Write(ref _wechselLetztes, wechsel);
                    var ueber = Volatile.Read(ref uebernommen.Value);
                    var gezeichnet = marke?.Gezeichnet ?? 0;
                    AbgabeMelden(zeit, Ms(startStempel, wechsel), ueber > 0 ? Ms(startStempel, ueber) : double.NaN,
                        ueber > 0 && gezeichnet >= ueber && gezeichnet <= wechsel ? Ms(ueber, gezeichnet) : double.NaN);
                }, CancellationToken.None, TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
        }
        catch (InvalidOperationException)
        {
            // ohne Compositor (Tests): keine Angabe
        }
    }

    private static double Ms(long von, long bis) => (bis - von) * 1000.0 / Stopwatch.Frequency;

    /// <summary>
    /// Patch A 1.20.4 (Weisung P12-457 Punkt 2): Marke hinter der Flaeche, die der Faden des Bildschirms zu Beginn seines Zeichnens
    /// stempelt (setzt die Spielseite; ohne Marke fehlt im Bericht der Teil „Kopie“).
    /// </summary>
    public BildschirmMarke? Marke { get; set; }

    /// <summary>Patch A 1.20.4 (Weisung P12-457 Punkt 1): laufende Pruefung 60 FPS (setzt die Spielseite, null = keine).</summary>
    public Bildpruefung? Pruefung { get; set; }

    private readonly object _abgabeSperre = new();
    private readonly Queue<(double Zeit, double Ms, double Faden, double Kopie)> _abgaben = new();

    /// <summary>Patch A 1.20.3: Abgabe eines Bilds melden (Faden des Bildschirms); eingetragen wird zu Beginn des naechsten Bilds.</summary>
    private void AbgabeMelden(double zeit, double ms, double faden, double kopie)
    {
        lock (_abgabeSperre)
        {
            if (_abgaben.Count < BildZeiten.NachtragTiefe)
            {
                _abgaben.Enqueue((zeit, ms, faden, kopie));
            }
        }
    }

    /// <summary>Patch A 1.20.3: gemeldete Abgaben in die Bildzeiten eintragen (Oberflaechen-Faden, zu Beginn eines Bilds).</summary>
    private void AbgabenNachtragen()
    {
        lock (_abgabeSperre)
        {
            while (_abgaben.TryDequeue(out var a))
            {
                Zeiten.Nachtragen(a.Zeit, abgabeMs: a.Ms, fadenMs: a.Faden, kopieMs: a.Kopie);
                Pruefung?.Abgabe(a.Zeit, a.Ms);
            }
        }
    }

    private Rueckgang.Lage? _lageEnde;
    private (float X, float Z) _gehRichtung;
    private Rueckgang.Lage _lageTeil;
    private int _gehBilder;

    // Patch A 1.20.3 (Weisung P12-454 Punkt 3): Anlass einer Rueckbewegung der Figur
    private (double X, double Z) _eingabe;
    private (double X, double Z) _eingabeVorher;
    private (double X, double Y)? _wegErster;
    private int _wegZahl;
    private (double X, double Y)? _wegErsterEnde;
    private int _wegZahlEnde;
    private int _wegZahlBild;
    private bool _eckeBildDavor;

    private Rueckgang.Lage? LageJetzt() => _spiel is { } s && AktuelleKamera is { } k
        ? k.IchAnteil > 0f ? new Rueckgang.Lage(s.FigurX, s.FigurZ, k.IchAuge.X, k.IchAuge.Z) : new Rueckgang.Lage(s.FigurX, s.FigurZ, k.ZielX, k.ZielZ)
        : null;

    /// <summary>Beginn der Messung „zurueck“ im Bild: Aenderung seit dem Ende des Bilds davor (ausserhalb des Bilds).</summary>
    private void ZurueckBeginn(double zeit, double dt)
    {
        _wegErster = _spiel?.NaechsterWegpunkt;
        _wegZahl = _spiel?.Wegpunkte ?? 0;
        _wegZahlBild = _wegZahl;
        if (LageJetzt() is not { } jetzt)
        {
            _lageEnde = null;
            return;
        }
        if (_lageEnde is { } ende)
        {
            ZurueckPruefen(ende, jetzt, "außerhalb des Bilds (Ereignis, Tafel, Eingabe)", zeit, dt);
        }
        _lageTeil = jetzt;
    }

    /// <summary>Nach einem Teil des Bilds: ging Figur oder Kamera in diesem Teil zurueck?</summary>
    private void ZurueckTeil(string teil, double zeit, double dt)
    {
        if (LageJetzt() is not { } jetzt)
        {
            return;
        }
        ZurueckPruefen(_lageTeil, jetzt, teil, zeit, dt);
        _lageTeil = jetzt;
        if (ReferenceEquals(teil, TeilWeg))
        {
            (_wegErster, _wegZahl) = (_spiel?.NaechsterWegpunkt, _spiel?.Wegpunkte ?? 0);
        }
    }

    /// <summary>Teil „angetippter Weg“ (der Anlass einer Rueckbewegung haengt am Weg).</summary>
    private const string TeilWeg = "angetippter Weg oder Bus";

    /// <summary>Teil „freies Gehen“ (der Anlass haengt an der Eingabe).</summary>
    private const string TeilFrei = "freies Gehen";

    /// <summary>Ende des Bilds: Lage merken; die Gehrichtung ist die Richtung der Figur in diesem Bild (wenn sie ging).</summary>
    private void ZurueckEnde(bool geht)
    {
        var vorher = _lageEnde;
        _lageEnde = LageJetzt();
        (_wegErsterEnde, _wegZahlEnde) = (_spiel?.NaechsterWegpunkt, _spiel?.Wegpunkte ?? 0);
        // Patch A 1.20.4: ging die Figur in diesem Bild um eine Ecke des Wegs? (die Gehrichtung des Bilds laeuft dann ueber die Ecke)
        _eckeBildDavor = _wegZahlEnde < _wegZahlBild;
        _eingabeVorher = _eingabe;
        if (!geht || vorher is not { } v || _lageEnde is not { } n)
        {
            if (!geht)
            {
                _gehRichtung = default;
                _gehBilder = 0;
            }
            return;
        }
        var dx = n.FigurX - v.FigurX;
        var dz = n.FigurZ - v.FigurZ;
        var laenge = MathF.Sqrt((dx * dx) + (dz * dz));
        if (laenge > Rueckgang.Ab)
        {
            _gehRichtung = (dx / laenge, dz / laenge);
        }
        _gehBilder++;
    }

    /// <summary>
    /// Patch A 1.20.3: Anlass einer Rueckbewegung der Figur im Teil <paramref name="teil"/>: die Eingabe kehrte um (Stick oder Tasten
    /// gegen die Richtung davor, auch beim Loslassen des Sticks), der Weg hatte eine Ecke, es kam ein neuer Weg, sonst „ohne Anlass“.
    /// </summary>
    private string Anlass(string teil)
    {
        if (ReferenceEquals(teil, TeilFrei))
        {
            var (ex, ez) = _eingabe;
            var (vx, vz) = _eingabeVorher;
            if ((ex * vx) + (ez * vz) < 0 || (ex * _gehRichtung.X) + (ez * _gehRichtung.Z) < 0)
            {
                return AnlassEingabe;
            }
            // Patch A 1.20.4 (Weisung P12-457 Punkt 4): eine Sperre hielt den Schritt auf (Gleiten an der Wand, seitliches Einrasten)
            return _spiel is { ZuletztAngestossen: true } ? AnlassSperre : AnlassOhne;
        }
        if (ReferenceEquals(teil, TeilWeg) && _spiel is { } s)
        {
            if (s.Wegpunkte < _wegZahl)
            {
                return "Anlass: Ecke des Wegs";
            }
            if (_wegErster != _wegErsterEnde || _wegZahl != _wegZahlEnde)
            {
                return "Anlass: neuer Weg";
            }
            if (_eckeBildDavor)
            {
                // Patch A 1.20.4: im Bild davor ging die Figur um eine spitze Ecke; dessen Richtung lief schraeg ueber die Ecke
                return "Anlass: Ecke des Wegs im Bild davor";
            }
        }
        return AnlassOhne;
    }

    private const string AnlassEingabe = "Anlass: Eingabe umgekehrt (Stick oder Tasten)";
    private const string AnlassOhne = "ohne Anlass";

    private const string AnlassSperre = "Anlass: an einer Sperre entlang (Gleiten an der Wand oder seitliches Einrasten)";

    private const string AnlassAufholen = "Anlass: Kamera holt die Figur ein (Figur hinter ihr, nach einer Wende)";

    private void ZurueckPruefen(Rueckgang.Lage von, Rueckgang.Lage bis, string teil, double zeit, double dt)
    {
        var richtung = _gehRichtung;
        if (richtung.X == 0 && richtung.Z == 0)
        {
            return;
        }
        var e = Rueckgang.Pruefen(von, bis, richtung);
        if (!e.FigurZurueck && !e.KameraZurueck)
        {
            return;
        }
        var wer = e.FigurZurueck && e.KameraZurueck ? "Figur und Kamera" : e.FigurZurueck ? "Figur" : "Kamera";
        // Patch A 1.20.4 (Weisung P12-457 Punkt 4): die Kamera allein geht zurueck, wenn sie die Figur einholt, die nach einer Wende
        // hinter ihr liegt (nah an der Figur, z. B. Ich-Sicht, gilt die Regel der Figur)
        var anlass = e.FigurZurueck ? Anlass(teil)
            : ((bis.FigurX - von.KameraX) * richtung.X) + ((bis.FigurZ - von.KameraZ) * richtung.Z) < 0 ? AnlassAufholen : AnlassOhne;
        Zeiten.Zurueck(string.Create(CultureInfo.InvariantCulture,
            $"  {TimeSpan.FromSeconds(zeit):hh\\:mm\\:ss\\.ff} {wer} zurück: Figur {BildZeiten.Ms(e.Figur * 1000)} mm, Kamera {BildZeiten.Ms(e.Kamera * 1000)} mm, Stelle: {teil}, Zeitschritt {BildZeiten.Ms(dt * 1000)} ms, {_gehBilder + 1}. Bild beim Gehen, {anlass}"),
            ReferenceEquals(anlass, AnlassOhne));
    }

    private TopLevel? _fingerOben;
    private long _fingerZielStempel;
    private long _fingerZielEnde;
    private string? _fingerZiel;

    /// <summary>
    /// Patch A 1.20.2 (Weisung P12-451 Punkt 3): fuer jeden Finger auf/ab im Fenster merken, welches Element ihn bekam und wie lange
    /// alle Handler brauchten (Bericht bei einem langsamen Bild). Nur Messung, die Eingabe geht unveraendert weiter.
    /// </summary>
    private void FingerZielAnmelden()
    {
        if (_fingerOben is not null || TopLevel.GetTopLevel(this) is not { } oben)
        {
            return;
        }
        _fingerOben = oben;
        oben.AddHandler(PointerPressedEvent, FingerZielBeginn, RoutingStrategies.Tunnel, handledEventsToo: true);
        oben.AddHandler(PointerReleasedEvent, FingerZielBeginn, RoutingStrategies.Tunnel, handledEventsToo: true);
        oben.AddHandler(PointerPressedEvent, FingerZielFertig, RoutingStrategies.Bubble, handledEventsToo: true);
        oben.AddHandler(PointerReleasedEvent, FingerZielFertig, RoutingStrategies.Bubble, handledEventsToo: true);
    }

    private void FingerZielAbmelden()
    {
        if (_fingerOben is not { } oben)
        {
            return;
        }
        oben.RemoveHandler(PointerPressedEvent, FingerZielBeginn);
        oben.RemoveHandler(PointerReleasedEvent, FingerZielBeginn);
        oben.RemoveHandler(PointerPressedEvent, FingerZielFertig);
        oben.RemoveHandler(PointerReleasedEvent, FingerZielFertig);
        _fingerOben = null;
    }

    private void FingerZielBeginn(object? sender, RoutedEventArgs e)
    {
        _fingerZielStempel = Stopwatch.GetTimestamp();
        _fingerZielEnde = 0;
        var art = e.RoutedEvent == PointerPressedEvent ? "auf" : "ab";
        _fingerZiel = e.Source is Control c ? art + " " + ZielName(c) : art;
    }

    /// <summary>
    /// Name des Elements unter dem Finger. Patch A 1.20.3 (Weisung P12-454 Punkt 2): hat es selbst keinen Namen (z. B. ein Text in einem
    /// Knopf), dazu das naechste Element darueber mit Namen („TextBlock in Klickflaeche „Hineingehen““), damit der Bericht zeigt, wessen
    /// Handler lange brauchte.
    /// </summary>
    internal static string ZielName(Control c)
    {
        static string? Name(Control k) => AutomationProperties.GetName(k) is { Length: > 0 } name ? "„" + name + "“" : k.Name is { Length: > 0 } n ? n : null;
        if (Name(c) is { } eigen)
        {
            return c.GetType().Name + " " + eigen;
        }
        var oben = c.Parent as Control;
        for (var i = 0; i < 12 && oben is not null; i++, oben = oben.Parent as Control)
        {
            if (Name(oben) is { } name)
            {
                return c.GetType().Name + " in " + oben.GetType().Name + " " + name;
            }
        }
        return c.GetType().Name;
    }

    private void FingerZielFertig(object? sender, RoutedEventArgs e) => _fingerZielEnde = Stopwatch.GetTimestamp();

    /// <summary>Text zum Finger vor einem langsamen Bild: Ziel, Dauer der Handler, Arbeit der Plattform; null = nichts.</summary>
    private string? FingerText()
    {
        var teile = new List<string>(2);
        if (_fingerZiel is { } ziel && _fingerZielStempel > _endeVorherStempel)
        {
            teile.Add(_fingerZielEnde >= _fingerZielStempel
                ? "Ziel " + ziel + ", Handler " + BildZeiten.Ms((_fingerZielEnde - _fingerZielStempel) * 1000.0 / Stopwatch.Frequency) + " ms"
                : "Ziel " + ziel);
        }
        if (Systemwerte.Finger > _endeVorherStempel && Systemwerte.FingerArbeit is { Art: { Length: > 0 } } arbeit)
        {
            teile.Add("Finger " + arbeit.Art + " in der App " + BildZeiten.Ms(arbeit.Ms) + " ms, " + (arbeit.Bytes / 1024) + " KB");
        }
        return teile.Count == 0 ? null : string.Join(", ", teile);
    }
}
