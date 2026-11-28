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
    public const float ZurueckAb = 0.002f;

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
        try
        {
            // das Zeichnen laeuft vor dem Abschicken der Aenderungen: der naechste Stapel enthaelt dieses Bild
            ElementComposition.GetElementVisual(this)?.Compositor.RequestCompositionBatchCommitAsync().Rendered
                .ContinueWith(_ => Volatile.Write(ref _wechselLetztes, Stopwatch.GetTimestamp()), CancellationToken.None,
                    TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
        }
        catch (InvalidOperationException)
        {
            // ohne Compositor (Tests): keine Angabe
        }
    }

    /// <summary>
    /// Lage von Figur und Kamera an einer Stelle im Bild (Messung „zurueck“). Kamera = der Punkt, dem sie folgt (in der Ich-Sicht das
    /// Auge); so zaehlt Drehen der Kamera um die Figur nicht als „zurueck“.
    /// </summary>
    private readonly record struct Lage(float FigurX, float FigurZ, float KameraX, float KameraZ);

    private Lage? _lageEnde;
    private (float X, float Z) _gehRichtung;
    private Lage _lageTeil;
    private bool _zurueckGeht;

    private Lage? LageJetzt() => _spiel is { } s && AktuelleKamera is { } k
        ? k.IchAnteil > 0f ? new Lage(s.FigurX, s.FigurZ, k.IchAuge.X, k.IchAuge.Z) : new Lage(s.FigurX, s.FigurZ, k.ZielX, k.ZielZ)
        : null;

    /// <summary>Beginn der Messung „zurueck“ im Bild: Aenderung seit dem Ende des Bilds davor (ausserhalb des Bilds).</summary>
    private void ZurueckBeginn(double zeit, double dt)
    {
        _zurueckGeht = false;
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

    /// <summary>Nach einem Teil des Bilds: ging Figur oder Kamera in diesem Teil gegen die Gehrichtung?</summary>
    private void ZurueckTeil(string teil, double zeit, double dt)
    {
        if (LageJetzt() is not { } jetzt)
        {
            return;
        }
        ZurueckPruefen(_lageTeil, jetzt, teil, zeit, dt);
        _lageTeil = jetzt;
    }

    /// <summary>Ende des Bilds: Lage merken; die Gehrichtung ist die Richtung der Figur in diesem Bild (wenn sie ging).</summary>
    private void ZurueckEnde(bool geht)
    {
        var vorher = _lageEnde;
        _lageEnde = LageJetzt();
        if (!geht || vorher is not { } v || _lageEnde is not { } n)
        {
            if (!geht)
            {
                _gehRichtung = default;
            }
            return;
        }
        var dx = n.FigurX - v.FigurX;
        var dz = n.FigurZ - v.FigurZ;
        var laenge = MathF.Sqrt((dx * dx) + (dz * dz));
        if (laenge > ZurueckAb)
        {
            _gehRichtung = (dx / laenge, dz / laenge);
        }
        _zurueckGeht = true;
    }

    private void ZurueckPruefen(Lage von, Lage bis, string teil, double zeit, double dt)
    {
        var (rx, rz) = _gehRichtung;
        if (rx == 0 && rz == 0)
        {
            return;
        }
        var figur = ((bis.FigurX - von.FigurX) * rx) + ((bis.FigurZ - von.FigurZ) * rz);
        var kamera = ((bis.KameraX - von.KameraX) * rx) + ((bis.KameraZ - von.KameraZ) * rz);
        if (figur >= -ZurueckAb && kamera >= -ZurueckAb)
        {
            return;
        }
        var wer = figur < -ZurueckAb && kamera < -ZurueckAb ? "Figur und Kamera" : figur < -ZurueckAb ? "Figur" : "Kamera";
        Zeiten.Zurueck(string.Create(CultureInfo.InvariantCulture,
            $"  {TimeSpan.FromSeconds(zeit):hh\\:mm\\:ss\\.ff} {wer} zurück: Figur {BildZeiten.Ms(figur * 1000)} mm, Kamera {BildZeiten.Ms(kamera * 1000)} mm, Stelle: {teil}, Zeitschritt {BildZeiten.Ms(dt * 1000)} ms{(_zurueckGeht ? "" : ", erstes Bild")}"));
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
        _fingerZiel = e.Source is Control c
            ? art + " " + c.GetType().Name + (AutomationProperties.GetName(c) is { Length: > 0 } name ? " „" + name + "“" : c.Name is { Length: > 0 } n ? " " + n : "")
            : art;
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
