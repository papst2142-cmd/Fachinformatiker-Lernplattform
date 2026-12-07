using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.OpenGL;
using Avalonia.OpenGL.Controls;
using Avalonia.Rendering;
using Avalonia.Rendering.Composition;
using Avalonia.Skia;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Messung;
using SkiaSharp;

namespace Lernplattform.Spiel;

/// <summary>
/// Welle A 1.21.0 „3D ohne Kopie“ (Weisung P12-459, Nico 1a 2a): Grundklasse der 3D-Flaeche (Spiel und Werkzeug, 1:1) mit
/// denselben Schritten wie Avalonias <see cref="OpenGlControlBase"/> (Einrichten, Zeichnen, Verlust, Ende).
/// <para>
/// Warum: Avalonia 12.1.4 (gleich in 12.1.6 und 12.2.0) legt beim alten Weg fuer jedes 3D-Bild auf dem Faden des Bildschirms eine
/// neue Textur an und kopiert das ganze Bild hinein (<c>GlSkiaImportedImage.TakeSnapshot</c> → <c>CopyToNewTexture</c>), erst
/// dann setzt es die Oberflaeche zusammen. Der neue Weg „Ring“: die Flaeche zeichnet wie bisher auf dem Oberflaechen-Faden im
/// eigenen, mit Avalonia geteilten Kontext, aber in einen Ring aus 3 fest angelegten Bildern (<see cref="Bildring"/>, je ein
/// Bildspeicher mit eigener Textur und gemeinsamer Tiefe wie bei Avalonia); der Faden des Bildschirms zeichnet das neueste Bild
/// direkt (<see cref="SKImage.FromTexture(GRContext, GRBackendTexture, GRSurfaceOrigin, SKColorType)"/>, nicht uebernommen),
/// mit denselben Einstellungen wie Avalonia (lineares Lesen ohne Stufen, Deckkraft, Kantenglaettung, Ursprung unten links).
/// Gewartet wird nur auf der Grafikkarte (<c>glFenceSync</c>/<c>glWaitSync</c>), nie auf dem Prozessor. Neue Texturen nur beim
/// ersten Bild und bei einer neuen Groesse.
/// </para>
/// <para>
/// Alter Weg als Rueckfall (Nico 2a): automatisch, wenn Avalonia keine Texturen teilt (Mac nur mit Metal, Zeichnen ohne
/// Grafikkarte), wenn Zaun-Befehle fehlen (unter OpenGL ES 3.0 / OpenGL 3.2) oder beim Anlegen etwas fehlschlaegt; zur Laufzeit
/// schaltet ein Fehler die Flaeche fuer die Sitzung auf den alten Weg (statt ein schwarzes Bild zu zeigen). Notschalter
/// <see cref="NotschalterName"/>=1. Der alte Weg ist Avalonias <see cref="OpenGlControlBase"/> selbst (unveraendert, als Kind).
/// </para>
/// </summary>
public abstract class GlFlaeche : Control
{
    /// <summary>Notschalter: 1 = immer der alte Weg (Avalonia kopiert jedes Bild).</summary>
    public const string NotschalterName = "LERNPLATTFORM_3D_KOPIE";

    /// <summary>Weg, auf dem das 3D-Bild auf den Bildschirm kommt.</summary>
    public enum Ausgabe
    {
        /// <summary>Ring aus 3 festen Bildern, ohne Kopie (Vorgabe ab A 1.21.0).</summary>
        Ring,

        /// <summary>Alter Weg: Avalonia kopiert jedes Bild in eine neue Textur.</summary>
        Kopie,
    }

    private static readonly object Bote = new();

    private readonly Action _update;
    private KopieKind? _kopie;
    private Compositor? _compositor;
    private RingTeile? _ring;
    private Task<bool>? _ringStart;
    private CompositionCustomVisual? _visual;
    private bool _angefordert;

    protected GlFlaeche()
    {
        _update = RingUpdate;
        if (Environment.GetEnvironmentVariable(NotschalterName) == "1")
        {
            Weg = Ausgabe.Kopie;
            WegGrund = "Notschalter " + NotschalterName + "=1";
        }
    }

    /// <summary>Aktueller Weg (Ring oder alter Weg).</summary>
    public Ausgabe Weg { get; private set; } = Ausgabe.Ring;

    /// <summary>Grund fuer den alten Weg (leer beim Ring).</summary>
    public string WegGrund { get; private set; } = "";

    /// <summary>Weg als Text fuer Bericht und Start-Test.</summary>
    public string WegText => Weg == Ausgabe.Ring
        ? "Ring (3 feste Bilder, ohne Kopie)"
        : "alter Weg (Avalonia kopiert jedes Bild)" + (WegGrund.Length > 0 ? ": " + WegGrund : "");

    /// <summary>Im Ring angelegte Texturen seit dem Start (3 beim ersten Bild, 3 mehr je neuer Groesse).</summary>
    /// <summary>Welle Grafik G2b: letzte neu angelegte Textur des Rings (Platz, Groesse vorher und nachher, Faden), fuer Funde.</summary>
    public string? LetzteNeueTextur => _ring?.LetzteNeu;

    public long TexturenAngelegt { get => Interlocked.Read(ref _texturenAngelegt); private set => Interlocked.Exchange(ref _texturenAngelegt, value); }

    private long _texturenAngelegt;

    /// <summary>Bilder ueber den Ring (ohne Kopie).</summary>
    public long RingBilder { get => Interlocked.Read(ref _ringBilder); private set => Interlocked.Exchange(ref _ringBilder, value); }

    private long _ringBilder;

    /// <summary>Bilder ueber den alten Weg (Avalonia legt je Bild eine neue Textur an und kopiert das ganze Bild).</summary>
    public long KopieBilder { get; private set; }

    /// <summary>Welle Grafik G2b: Notschalter „aus“ = kein eigener Zeichen-Strang (das Bild entsteht wie bis A 1.44.0 auf der Oberflaeche).</summary>
    public const string StrangNotschalterName = Zeichenstrangwahl.NotschalterName;

    private Strang? _strang;
    private string? _strangAusGrund = Zeichenstrangwahl.OhneStrang(Environment.GetEnvironmentVariable(Zeichenstrangwahl.NotschalterName));
    private long _strangBilder;
    private long _zwischenBilder;

    /// <summary>Welle Grafik G2b: zeichnet gerade der eigene Zeichen-Strang (nur mit dem Ring)?</summary>
    public bool StrangAktiv => _strang is not null;

    /// <summary>Welle Grafik G2b: Grund, warum ohne eigenen Strang gezeichnet wird (null = Strang erlaubt).</summary>
    public string? StrangAusGrund => _strangAusGrund;

    /// <summary>Welle Grafik G2b: Strang als Text fuer Bericht und Start-Test.</summary>
    public string StrangText => _strang is not null ? "eigener Zeichen-Strang"
        : _strangAusGrund is { } g ? "ohne eigenen Strang: " + g : Weg == Ausgabe.Ring ? "Strang startet" : "ohne eigenen Strang (alter Weg)";

    /// <summary>Welle Grafik G2b: im Zeichen-Strang gezeichnete Bilder (ohne Zwischenbilder).</summary>
    public long StrangBilder => Interlocked.Read(ref _strangBilder);

    /// <summary>Welle Grafik G2b: Zwischenbilder, waehrend die Oberflaeche rechnete (Nico 2a).</summary>
    public long ZwischenBilder => Interlocked.Read(ref _zwischenBilder);

    /// <summary>Welle Grafik G2b: Zeitpunkte (Stopwatch) der zuletzt vom Bildschirm gezeigten neuen Bilder (Messpunkt Z2).</summary>
    public long[] GezeigtSeit(long ab) => _ring?.GezeigtSeit(ab) ?? [];

    /// <summary>Welle Grafik G2b: Dauer des vorderen Teils des letzten geteilten Bilds auf der Oberflaeche in ms (Messpunkt Z3).</summary>
    public double LetzteVorneMs { get; private set; }

    /// <summary>Welle Grafik G2b: Dauer des Zeichnens des letzten Bilds im Zeichen-Strang in ms (Messpunkt Z3).</summary>
    public double LetzteHintenMs { get; private set; }

    /// <summary>Welle Grafik G2b: Faden, der zuletzt im Strang gezeichnet hat (Messpunkt Z3: nie die Oberflaeche).</summary>
    public int ZeichenFaden { get; private set; }

    /// <summary>Welle Grafik G2b: Wechsel des Strangs (Rueckfall) gemeldet (Oberflaeche).</summary>
    public event Action? StrangGewechselt;

    /// <summary>Welle Grafik G2b, nur Start-Test: Fehler im Zeichen-Strang beim naechsten Bild vortaeuschen (Rueckfall muss von allein kommen).</summary>
    internal void StrangFehlerFuerTests(string fehler)
    {
        if (_strang is { } st)
        {
            st.FehlerFuerTests = fehler;
            RequestNextFrameRendering();
        }
    }

    /// <summary>Welle Grafik G2b, nur Start-Test: nach einem Rueckfall wieder mit eigenem Strang (Notschalter bleibt Notschalter).</summary>
    internal void StrangWiederFuerTests()
    {
        if (_strang is not null || Zeichenstrangwahl.OhneStrang(Environment.GetEnvironmentVariable(Zeichenstrangwahl.NotschalterName)) is not null)
        {
            return;
        }
        _strangAusGrund = null;
        if (_ring is { } teile && RingGestartet)
        {
            _strang = new Strang(this, teile);
        }
        StrangMelden();
        RequestNextFrameRendering();
    }

    /// <summary>Welle Grafik G2b, nur Start-Test (Gegenprobe Z2): fuer die Sitzung ohne eigenen Strang zeichnen.</summary>
    internal void StrangAusFuerTests(string grund) => StrangAusschalten(grund);

    /// <summary>Welle Grafik G2b: eigenen Strang fuer die Sitzung beenden (Rueckfall auf die Oberflaeche wie bis A 1.44.0).</summary>
    private void StrangAusschalten(string grund)
    {
        var st = _strang;
        _strang = null;
        _strangAusGrund = grund;
        st?.Beenden();
        Messwerte.Notiere("3D-Strang: ohne eigenen Strang (" + grund + ")");
        StrangMelden();
        StrangGewechselt?.Invoke();
        RequestNextFrameRendering();
    }

    /// <summary>Meldet einen Wechsel auf den alten Weg (Oberflaechen-Faden).</summary>
    public event Action? WegGewechselt;

    /// <summary>OpenGL-Version des Kontexts, in dem die Flaeche zeichnet.</summary>
    protected GlVersion GlVersion => Weg == Ausgabe.Ring
        ? (_ring?.Vk is not null ? Vulkan.VulkanShaderQuellen.Version : _ring?.Kontext.Version ?? default)
        : _kopie?.Version ?? default;

    /// <summary>Welle Grafik G4b: darf diese Flaeche ueber Vulkan zeichnen (3D-Stadt in Spiel und Werkzeug)?</summary>
    protected virtual bool VulkanErlaubt => false;

    /// <summary>Welle Grafik G4b: zeichnet die Flaeche gerade ueber Vulkan?</summary>
    public bool ZeichnetMitVulkan => _ring?.Vk is not null || _kopie?.MitVulkan == true;

    /// <summary>
    /// Welle Grafik G4b: Vulkan-Fehler (Anlegen, Geraet verloren, Zeitueberschreitung, Probe des ersten Bilds): fuer die Sitzung
    /// OpenGL. Der Ring wird abgebaut und ohne Vulkan neu eingerichtet (der 3D-Teil bekommt Ende-Schritt und neuen Anfang).
    /// </summary>
    private void VulkanAus(string grund)
    {
        if (_ring?.Vk is null)
        {
            return;
        }
        Vulkan.ZeichenwegJetzt.Fehler(grund);
        RingAbbauen(true);
        RequestNextFrameRendering();
    }

    /// <summary>
    /// A 1.53.2 (Weisung P12-710): Vulkan ist gemessen langsamer als OpenGL. Wie bei einem Vulkan-Fehler wird der Ring abgebaut und
    /// neu eingerichtet; die Wahl (<see cref="Vulkan.ZeichenwegJetzt.Wahl"/>) liest den neuen Vergleich und nimmt OpenGL. Kein Fehler:
    /// die Optionen sagen "langsamer". Auf dem alten Weg (Kopie, Windows mit ANGLE und Mac) gilt die Wahl ab dem naechsten Betreten.
    /// </summary>
    protected void VulkanLangsamAus()
    {
        if (_ring?.Vk is null)
        {
            return;
        }
        Vulkan.ZeichenwegJetzt.MerkerWeg();
        RingAbbauen(true);
        RequestNextFrameRendering();
    }

    /// <summary>Welle Grafik G4b, nur Start-Test: Ausgabe neu einrichten (neue Wahl des Zeichenwegs wie beim naechsten Betreten).</summary>
    internal void ZeichenwegNeuFuerTests()
    {
        if (Weg == Ausgabe.Ring)
        {
            RingAbbauen(true);
        }
        else if (_kopie is not null)
        {
            VisualChildren.Remove(_kopie);
            _kopie = null;
            KopieAnlegen();
        }
        RequestNextFrameRendering();
    }

    /// <summary>Welle Grafik G4b: Fehler beim Zeichnen ein Vulkan-Fehler?</summary>
    private static bool VulkanSchuld(RingTeile teile, Exception ex) =>
        teile.Vk is { } vk && (ex is Vulkan.VulkanFehler || vk.Schicht.Fehler is not null);

    private static string VulkanGrund(RingTeile teile, Exception ex) => teile.Vk?.Schicht.Fehler ?? ex.Message;

    /// <summary>Wie <see cref="OpenGlControlBase"/>: einmal nach dem Anlegen des Kontexts.</summary>
    protected virtual void OnOpenGlInit(GlInterface gl)
    {
    }

    /// <summary>Wie <see cref="OpenGlControlBase"/>: vor dem Abbau des Kontexts (Kontext gilt noch).</summary>
    protected virtual void OnOpenGlDeinit(GlInterface gl)
    {
    }

    /// <summary>Wie <see cref="OpenGlControlBase"/>: Kontext verloren (kein OpenGL mehr erlaubt).</summary>
    protected virtual void OnOpenGlLost()
    {
    }

    /// <summary>Wie <see cref="OpenGlControlBase"/>: ein Bild zeichnen, <paramref name="fb"/> ist der Ziel-Bildspeicher.</summary>
    protected abstract void OnOpenGlRender(GlInterface gl, int fb);

    /// <summary>
    /// Welle Grafik G2b (A 1.45.0, Weisung P12-567, Nico 1a 2a 3a 4a): kann dieses Bild geteilt werden (vorn auf der Oberflaeche
    /// rechnen, hinten im Zeichen-Strang zeichnen)? Nein = das ganze Bild auf der Oberflaeche (<see cref="OnOpenGlRender"/>).
    /// </summary>
    protected virtual bool TeilbarJetzt => false;

    /// <summary>Welle Grafik G2b: vorderer Teil (Oberflaeche, Kontext gilt). Rueckgabe: soll gezeichnet werden?</summary>
    protected virtual bool OnBildVorne(GlInterface gl) => false;

    /// <summary>Welle Grafik G2b: Zeichnen (Zeichen-Strang, Kontext gilt) in den Bildspeicher <paramref name="fb"/>.</summary>
    protected virtual void OnBildHinten(GlInterface gl, int fb)
    {
    }

    /// <summary>Welle Grafik G2b: Abschluss des Bilds (Oberflaeche), immer vor dem vorderen Teil des naechsten Bilds.</summary>
    protected virtual void OnBildNachher()
    {
    }

    /// <summary>
    /// Welle Grafik G2b (Nico 2a): haengt die Oberflaeche, fragt der Zeichen-Strang, ob ein Zwischenbild etwas Neues zeigt (Autos,
    /// Licht, Kamera laufen weiter, die Figur wartet). Nur der Zeichen-Strang ruft das, nie zugleich mit einem Bild.
    /// </summary>
    protected virtual bool ZwischenbildNoetig() => false;

    /// <summary>Welle Grafik G2b: ein Zwischenbild zeichnen (Zeichen-Strang, Kontext gilt).</summary>
    protected virtual void OnZwischenbild(GlInterface gl, int fb)
    {
    }

    private volatile bool _bilderGewuenscht;

    /// <summary>Welle Grafik G2b: wuenscht die Flaeche weitere Bilder (dann prueft der Zeichen-Strang, ob die Oberflaeche haengt)?</summary>
    protected bool BilderGewuenscht
    {
        get => _bilderGewuenscht;
        set
        {
            _bilderGewuenscht = value;
            if (_ring is { } teile)
            {
                teile.Weiter = value && _strang is not null;
            }
        }
    }

    /// <summary>Welle Grafik G2b: der Strang hat gewechselt (an, aus mit Grund); die Flaeche nennt ihn im Bericht (Oberflaeche).</summary>
    protected virtual void StrangMelden()
    {
    }

    /// <summary>Welle Grafik G2b: Abstand zweier Bilder bei Bildbremse in Sekunden (0 = keine Bremse).</summary>
    protected virtual double BremseSekunden => 0;

    /// <summary>Welle Grafik G2b: Dauer eines Takts des Bildschirms in Sekunden (unbekannt: 60 Hz).</summary>
    protected virtual double TaktSekunden => 1.0 / 60;

    /// <summary>Naechstes Bild anfordern (wie <see cref="OpenGlControlBase.RequestNextFrameRendering"/>).</summary>
    public void RequestNextFrameRendering()
    {
        if (Weg == Ausgabe.Kopie)
        {
            _kopie?.RequestNextFrameRendering();
            return;
        }
        if ((_ringStart is null || RingGestartet) && !_angefordert && _compositor is not null)
        {
            _angefordert = true;
            _compositor.RequestCompositionUpdate(_update);
        }
    }

    /// <summary>
    /// Fuer die Sitzung auf den alten Weg wechseln (Fehler im Ring; auch Start-Test als Gegenprobe). Der Ring wird abgebaut
    /// (Ende-Schritt im alten Kontext), danach richtet der alte Weg die Flaeche neu ein.
    /// </summary>
    public void AufKopieWechseln(string grund)
    {
        if (Weg == Ausgabe.Kopie)
        {
            return;
        }
        Weg = Ausgabe.Kopie;
        WegGrund = grund;
        Messwerte.Notiere("3D-Ausgabe: alter Weg (" + grund + ")");
        RingAbbauen(true);
        if (this.IsAttachedToVisualTree())
        {
            KopieAnlegen();
        }
        WegGewechselt?.Invoke();
    }

    /// <summary>Nur Start-Test (Gegenprobe): nach <see cref="AufKopieWechseln"/> wieder auf den Ring (alter Weg wird abgebaut).</summary>
    internal void RingWiederFuerTests()
    {
        if (Weg == Ausgabe.Ring)
        {
            return;
        }
        if (_kopie is not null)
        {
            VisualChildren.Remove(_kopie);
            _kopie = null;
        }
        Weg = Ausgabe.Ring;
        WegGrund = "";
        _compositor = ElementComposition.GetElementVisual(this)?.Compositor;
        RequestNextFrameRendering();
    }

    /// <summary>Nur Start-Test: Fehler beim Bildschirm vortaeuschen (die Flaeche muss dann von allein auf den alten Weg wechseln).</summary>
    internal void FehlerFuerTests(string fehler) => _ring?.Zustand.FehlerMelden(fehler);

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        if (Weg == Ausgabe.Kopie)
        {
            KopieNachProbeAnlegen();
            return;
        }
        _compositor = ElementComposition.GetElementVisual(this)?.Compositor;
        RequestNextFrameRendering();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        RingAbbauen(true);
        base.OnDetachedFromVisualTree(e);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        if (_visual is not null && change.Property == BoundsProperty)
        {
            _visual.Size = new Vector(Bounds.Width, Bounds.Height);
            RequestNextFrameRendering();
        }
        base.OnPropertyChanged(change);
    }

    /// <summary>
    /// A 1.53.0 (Weisung P12-694): der alte Weg (Windows mit ANGLE, Mac) waehlt den Zeichenweg beim Anlegen; laeuft noch die erste
    /// Vulkan-Probe dieser Version, erst nach ihrem Ergebnis anlegen (hoechstens <see cref="VulkanMessung.WarteGrenze"/>).
    /// </summary>
    private async void KopieNachProbeAnlegen()
    {
        try
        {
            if (VulkanErlaubt)
            {
                await VulkanMessung.ErgebnisAbwartenAsync();
            }
            if (Weg == Ausgabe.Kopie && this.IsAttachedToVisualTree())
            {
                KopieAnlegen();
            }
        }
        catch (Exception ex)
        {
            Messwerte.Notiere("3D-Ausgabe: alter Weg nicht angelegt (" + ex.Message + ")");
        }
    }

    private void KopieAnlegen()
    {
        if (_kopie is not null)
        {
            return;
        }
        _kopie = new KopieKind(this) { IsHitTestVisible = false, Focusable = false };
        VisualChildren.Add(_kopie);
        InvalidateMeasure();
    }

    private bool RingGestartet => _ringStart is { Status: TaskStatus.RanToCompletion, Result: true };

    private void RingUpdate()
    {
        _angefordert = false;
        if (Weg != Ausgabe.Ring || this.GetPresentationSource() is not { } quelle)
        {
            return;
        }
        if (_ringStart is not null)
        {
            if (!RingGestartet || _ring is null)
            {
                return;
            }
            if (_ring.Zustand.Fehler is { } fehler)
            {
                AufKopieWechseln("Fehler beim Bildschirm: " + fehler);
                return;
            }
            if (_ring.Kontext.IsLost || _ring.Neu)
            {
                // wie Avalonia: Kontext verloren (oder Avalonia zeichnet in einem neuen Kontext) → Verlust melden, neu einrichten
                RingAbbauen(false);
                OnOpenGlLost();
            }
            else
            {
                try
                {
                    if (_strang is { } st)
                    {
                        RingBildGeteilt(quelle, st);
                    }
                    else
                    {
                        RingBild(quelle);
                    }
                }
                catch (Exception ex)
                {
                    if (_ring is { } t && VulkanSchuld(t, ex))
                    {
                        VulkanAus(VulkanGrund(t, ex));
                    }
                    else
                    {
                        AufKopieWechseln("Fehler beim Zeichnen: " + ex.Message);
                    }
                }
                return;
            }
        }
        _ringStart = RingStartenAsync();
        Weiter();

        async void Weiter()
        {
            try
            {
                if (await _ringStart)
                {
                    RequestNextFrameRendering();
                }
            }
            catch
            {
            }
        }
    }

    private async Task<bool> RingStartenAsync()
    {
        if (_compositor is null)
        {
            AufKopieWechseln("kein Compositor");
            return false;
        }
        // A 1.53.0 (Weisung P12-694): vor der Wahl des Zeichenwegs auf die erste Vulkan-Probe dieser Version warten (hoechstens
        // VulkanMessung.WarteGrenze), damit schon das erste Betreten nach Installation oder Update richtig waehlt
        if (VulkanErlaubt)
        {
            await VulkanMessung.ErgebnisAbwartenAsync();
            if (Weg != Ausgabe.Ring || !this.IsAttachedToVisualTree())
            {
                return false;
            }
        }
        var teilen = await _compositor.TryGetRenderInterfaceFeature(typeof(IOpenGlTextureSharingRenderInterfaceContextFeature))
            as IOpenGlTextureSharingRenderInterfaceContextFeature;
        if (Weg != Ausgabe.Ring || !this.IsAttachedToVisualTree())
        {
            return false;
        }
        if (Ausgabewahl.OhneTeilen(teilen is not null, teilen?.CanCreateSharedContext == true) is { } grund)
        {
            AufKopieWechseln(grund);
            return false;
        }
        RingTeile? teile = null;
        try
        {
            var kontext = teilen!.CreateSharedContext();
            if (kontext is null)
            {
                AufKopieWechseln("kein geteilter Kontext");
                return false;
            }
            teile = new RingTeile(kontext);
            if (teile.Einrichten(VulkanErlaubt ? Vulkan.ZeichenwegJetzt.Wahl() : null) is { } fehlt)
            {
                teile.Abbauen(true);
                AufKopieWechseln(fehlt);
                return false;
            }
        }
        catch (Exception ex)
        {
            teile?.Abbauen(true);
            AufKopieWechseln("Fehler beim Anlegen: " + ex.Message);
            return false;
        }
        _ring = teile;
        _visual = _compositor.CreateCustomVisual(new RingZeichner(teile));
        _visual.Size = new Vector(Bounds.Width, Bounds.Height);
        ElementComposition.SetElementChildVisual(this, _visual);
        using (teile.Kontext.MakeCurrent())
        {
            OnOpenGlInit(teile.ZeichenGl);
        }
        if (_strangAusGrund is null)
        {
            _strang = new Strang(this, teile);
        }
        Messwerte.Notiere("3D-Strang: " + StrangText);
        StrangMelden();
        return true;
    }

    /// <summary>
    /// Welle Grafik G2b: ein Bild mit eigenem Zeichen-Strang. Ist der Strang belegt (zeichnet noch, Zwischenbild), merkt er sich die
    /// Anforderung und ruft nach dem Freiwerden wieder. Vorn rechnet die Oberflaeche (Kontext nur fuer das Laden), dann gibt sie
    /// den Kontext frei und der Strang zeichnet; die Oberflaeche wartet nie auf das Zeichnen.
    /// </summary>
    private void RingBildGeteilt(IPresentationSource quelle, Strang st)
    {
        st.NachherNachholen();
        if (!st.Platz.Nehmen(Zeichenplatz.Wer.Vorne))
        {
            st.Ausstehend = true;
            return;
        }
        var teile = _ring!;
        if (!TeilbarJetzt)
        {
            try
            {
                RingBild(quelle);
            }
            finally
            {
                st.Platz.Freigeben(Zeichenplatz.Wer.Vorne);
            }
            return;
        }
        var skala = quelle.RenderScaling;
        var b = Math.Max(1, (int)(Bounds.Width * skala));
        var h = Math.Max(1, (int)(Bounds.Height * skala));
        bool zeichnen;
        var vorne = Stopwatch.GetTimestamp();
        try
        {
            using (teile.Kontext.EnsureCurrent())
            {
                zeichnen = OnBildVorne(teile.ZeichenGl);
                teile.Kontext.GlInterface.Flush();
                if (teile.Vk?.Schicht.Fehler is { } vkFehler)
                {
                    throw new Vulkan.VulkanFehler(vkFehler);
                }
            }
            LetzteVorneMs = Stopwatch.GetElapsedTime(vorne).TotalMilliseconds;
        }
        catch
        {
            st.Platz.Freigeben(Zeichenplatz.Wer.Vorne);
            throw;
        }
        if (!zeichnen)
        {
            st.Platz.Freigeben(Zeichenplatz.Wer.Vorne);
            return;
        }
        st.Zeichnen(b, h);
    }

    private void RingBild(IPresentationSource quelle)
    {
        var teile = _ring!;
        var skala = quelle.RenderScaling;
        var b = Math.Max(1, (int)(Bounds.Width * skala));
        var h = Math.Max(1, (int)(Bounds.Height * skala));
        using (teile.Kontext.EnsureCurrent())
        {
            var (platz, warten) = teile.Zustand.Waehlen();
            if (platz < 0)
            {
                throw new InvalidOperationException("kein freies Bild im Ring");
            }
            var fb = teile.Vorbereiten(platz, warten, b, h, out var neu);
            TexturenAngelegt += neu;
            OnOpenGlRender(teile.ZeichenGl, fb);
            teile.Abschicken(platz);
        }
        RingBilder++;
        _visual?.SendHandlerMessage(Bote);
    }

    /// <summary>Ring abbauen. <paramref name="mitEnde"/>: Ende-Schritt im noch gueltigen Kontext (Abbau, Wechsel), sonst Verlust.</summary>
    private void RingAbbauen(bool mitEnde)
    {
        // Welle Grafik G2b: erst der Zeichen-Strang (er gibt den Kontext frei), dann der Ring
        var st = _strang;
        _strang = null;
        st?.Beenden();
        var teile = _ring;
        var gestartet = RingGestartet;
        _ring = null;
        _ringStart = null;
        _angefordert = false;
        if (_visual is not null)
        {
            ElementComposition.SetElementChildVisual(this, null);
            _visual = null;
        }
        if (teile is null)
        {
            return;
        }
        var gueltig = mitEnde && gestartet && !teile.Kontext.IsLost;
        if (gueltig)
        {
            try
            {
                using (teile.Kontext.EnsureCurrent())
                {
                    OnOpenGlDeinit(teile.ZeichenGl);
                }
            }
            catch (Exception ex)
            {
                Messwerte.Notiere("3D-Ausgabe: Ende-Schritt: " + ex.Message);
            }
        }
        // die Texturen erst loeschen, wenn der Bildschirm das Bild ohne die Flaeche gezeigt hat (wie Avalonia nach LastPresent)
        var stapel = _compositor?.RequestCompositionBatchCommitAsync();
        if (stapel is null)
        {
            teile.Abbauen(gueltig);
            return;
        }
        stapel.Rendered.ContinueWith(_ => Avalonia.Threading.Dispatcher.UIThread.Post(() => teile.Abbauen(!teile.Kontext.IsLost)),
            CancellationToken.None, TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
    }

    /// <summary>Welle Grafik G2b: das gezeichnete Bild an den Bildschirm melden und den Abschluss nachholen (Oberflaeche).</summary>
    private void NachherAufUi(Strang st)
    {
        if (!ReferenceEquals(_strang, st))
        {
            st.NachherNachholen();
            return;
        }
        st.NachherNachholen();
        if (st.Ausstehend && st.Platz.Jetzt == Zeichenplatz.Wer.Frei)
        {
            st.Ausstehend = false;
            _angefordert = false;
            NachgeholteBilder++;
            if (AusstehendSofortFuerTests)
            {
                RingUpdate();
                return;
            }
            // Welle Ruckeln 2 (A 1.48.0, Weisung P12-582 Punkt 9): das nachgeholte Bild wartet auf den naechsten Takt des Bildschirms.
            // Bis A 1.47.0 begann es sofort (mitten im Takt); danach kam beim Takt gleich das naechste, so entstanden mehr Bilder, als
            // der Bildschirm zeigt (S24: 163 bis 167 je s bei 120 Hz, Abstand in der Mitte 6,2 ms statt 8,3 ms)
            RequestNextFrameRendering();
        }
    }

    /// <summary>Welle Ruckeln 2: Bilder, die die Oberflaeche anforderte, waehrend der Strang noch zeichnete (nachgeholt).</summary>
    public long NachgeholteBilder { get; private set; }

    /// <summary>
    /// Welle Ruckeln 2, nur Start-Test (Gegenprobe): das nachgeholte Bild beginnt sofort wie bis A 1.47.0. Gilt nur fuer diese
    /// Flaeche (kein Schalter fuer den ganzen Prozess).
    /// </summary>
    public bool AusstehendSofortFuerTests { get; set; }

    /// <summary>
    /// Welle Grafik G2b (A 1.45.0, Weisung P12-567): der eigene Zeichen-Strang einer Flaeche. Er zeichnet jedes Bild, dessen Lage die
    /// Oberflaeche gerechnet hat, im geteilten Kontext des Rings; die Oberflaeche wartet nie darauf. Haengt die Oberflaeche (sie
    /// antwortet nicht auf einen kleinen Auftrag, <see cref="Zeichenstrangwahl.ZwischenbildJetzt"/>), zeichnet er Zwischenbilder
    /// (Nico 2a). Jeder Fehler hier schaltet die Flaeche fuer die Sitzung auf den Weg ohne eigenen Strang (Z4), nie ein Absturz.
    /// </summary>
    private sealed class Strang
    {
        private readonly GlFlaeche _f;
        private readonly RingTeile _teile;
        private readonly Thread _faden;
        private readonly AutoResetEvent _wecker = new(false);
        private volatile bool _ende;
        private int _breite = 1;
        private int _hoehe = 1;
        private long _letztesBild;
        private long _pulsSeit;
        private volatile bool _pulsOffen;
        private int _nachherOffen;
        private bool _ausgeschaltet;

        /// <summary>
        /// A 1.53.2 (Weisung B-06 / P12-702 Punkt 1): Vulkan-Bild, das die Grafikkarte noch zeichnet und das noch nicht an die
        /// Oberflaeche geschickt ist (null = keins). Waehrenddessen rechnet die Oberflaeche schon das naechste Bild, und der Strang
        /// zeichnet es auf, sobald es da ist (zwei Bilder ueberlappend, wie OpenGL). Nur der Strang liest und schreibt es.
        /// </summary>
        private Vulkan.VulkanRing.Unterwegs? _offen;

        /// <summary>So lange wartet der Strang je Runde auf ein offenes Vulkan-Bild, bevor er wieder nach einem neuen Bild schaut.</summary>
        internal const ulong OffenWarteNs = 1_000_000;

        public Strang(GlFlaeche f, RingTeile teile)
        {
            _f = f;
            _teile = teile;
            // je Takt des Bildschirms wecken (Zwischenbilder beginnen gleich nach dem Takt und sind zum naechsten fertig)
            teile.Takt = () => _wecker.Set();
            _faden = new Thread(Lauf) { IsBackground = true, Name = "3D-Zeichnen" };
            _faden.Start();
        }

        public Zeichenplatz Platz { get; } = new();

        /// <summary>Die Oberflaeche wollte ein Bild, waehrend der Strang belegt war.</summary>
        public volatile bool Ausstehend;

        /// <summary>Nur Start-Test: naechstes Bild im Strang scheitert mit diesem Text.</summary>
        public volatile string? FehlerFuerTests;

        /// <summary>Oberflaeche: Lage ist fertig, jetzt zeichnen (Platz geht von vorn nach hinten).</summary>
        public void Zeichnen(int breite, int hoehe)
        {
            _breite = breite;
            _hoehe = hoehe;
            Platz.Weitergeben(Zeichenplatz.Wer.Vorne, Zeichenplatz.Wer.Hinten);
            _wecker.Set();
        }

        /// <summary>Oberflaeche: Abschluss des letzten Bilds holen, falls er noch aussteht (vor jedem neuen Bild und im gemeldeten Auftrag).</summary>
        public void NachherNachholen()
        {
            if (Interlocked.Exchange(ref _nachherOffen, 0) == 1)
            {
                _f._visual?.SendHandlerMessage(Bote);
                _f.OnBildNachher();
            }
        }

        /// <summary>Oberflaeche: Strang beenden und warten, bis er den Kontext freigegeben hat.</summary>
        public void Beenden()
        {
            _ende = true;
            _wecker.Set();
            if (Thread.CurrentThread != _faden)
            {
                _faden.Join(TimeSpan.FromSeconds(5));
            }
            _teile.Weiter = false;
            _teile.Takt = null;
        }

        private void Lauf()
        {
            while (!_ende)
            {
                if (_offen is not null)
                {
                    OffenPruefen();
                    continue;
                }
                _wecker.WaitOne(Wartezeit());
                if (_ende)
                {
                    break;
                }
                if (Platz.Jetzt == Zeichenplatz.Wer.Hinten)
                {
                    Hinten();
                }
                else
                {
                    ZwischenPruefen();
                }
            }
        }

        private double TaktMs => Math.Max(1, _f.TaktSekunden * 1000);

        private double MsSeit(long stempel) => stempel == 0 ? double.MaxValue : Stopwatch.GetElapsedTime(stempel).TotalMilliseconds;

        /// <summary>Bis zur naechsten Pruefung auf eine haengende Oberflaeche (ohne Wunsch nach Bildern: bis geweckt).</summary>
        private TimeSpan Wartezeit()
        {
            if (!_f.BilderGewuenscht || _ausgeschaltet)
            {
                return TimeSpan.FromMilliseconds(250);
            }
            var takt = TaktMs;
            var seitBild = MsSeit(_letztesBild);
            double ms;
            if (!_pulsOffen)
            {
                ms = Math.Min((Zeichenstrangwahl.PulsNachTakten * takt) - seitBild, Zeichenstrangwahl.SpaetAbMs(takt, _f.BremseSekunden * 1000) - seitBild);
            }
            else
            {
                var abstand = Zeichenstrangwahl.Mindestabstand(takt, _f.BremseSekunden * 1000);
                ms = Math.Max((Zeichenstrangwahl.HaengtNachTakten * takt) - MsSeit(_pulsSeit), abstand - seitBild);
            }
            return TimeSpan.FromMilliseconds(Math.Clamp(ms, 1, 250));
        }

        /// <summary>Kleiner Auftrag an die Oberflaeche: kommt er nicht dran, haengt sie (dann Zwischenbilder).</summary>
        private void PulsSenden()
        {
            _pulsSeit = Stopwatch.GetTimestamp();
            _pulsOffen = true;
            Dispatcher.UIThread.Post(() => _pulsOffen = false, DispatcherPriority.Send);
        }

        /// <summary>
        /// A 1.53.2 (Weisung B-06 / P12-702 Punkt 1): ein Vulkan-Bild ist noch offen. Liegt schon das naechste Bild bereit, wird es
        /// zuerst aufgezeichnet (die Grafikkarte zeichnet das offene derweil fertig); sonst kurz auf die Grafikkarte warten und das
        /// offene Bild schicken, sobald es fertig ist.
        /// </summary>
        private void OffenPruefen()
        {
            if (Platz.Jetzt == Zeichenplatz.Wer.Hinten)
            {
                Hinten();
                return;
            }
            try
            {
                if (_teile.IstFertig(_offen!, OffenWarteNs))
                {
                    using (_teile.Kontext.MakeCurrent())
                    {
                        OffenSchicken();
                    }
                    Interlocked.Increment(ref Vulkan.VulkanRing.Schritte.SofortGeschickt);
                }
            }
            catch (Exception ex)
            {
                _offen = null;
                if (VulkanSchuld(_teile, ex))
                {
                    VulkanFehlerMelden(VulkanGrund(_teile, ex));
                    return;
                }
                Ausschalten("Fehler im Zeichen-Strang: " + ex.Message);
            }
        }

        /// <summary>Offenes Vulkan-Bild abschliessen und schicken (Kontext gilt).</summary>
        private void OffenSchicken()
        {
            if (_offen is { } u)
            {
                _offen = null;
                _teile.Fertig(u);
            }
        }

        private void Hinten()
        {
            Vulkan.VulkanRing.Unterwegs? vorher = null;
            try
            {
                var beginn = Stopwatch.GetTimestamp();
                using (_teile.Kontext.MakeCurrent())
                {
                    if (FehlerFuerTests is { } fehler)
                    {
                        FehlerFuerTests = null;
                        throw new InvalidOperationException(fehler);
                    }
                    // A 1.53.2 (Weisung B-06 / P12-702 Punkt 1): ist das offene Bild schon gezeichnet, gleich schicken (nichts wartet)
                    if (_offen is { } o && _teile.IstFertig(o))
                    {
                        OffenSchicken();
                    }
                    var (platz, warten) = _teile.Zustand.Waehlen(_offen?.Platz ?? -1);
                    if (platz < 0 && _offen is not null)
                    {
                        // kein Platz frei: erst das offene Bild schicken (gibt ein nie gezeigtes Bild frei)
                        OffenSchicken();
                        (platz, warten) = _teile.Zustand.Waehlen();
                    }
                    if (platz < 0)
                    {
                        throw new InvalidOperationException("kein freies Bild im Ring");
                    }
                    var fb = _teile.Vorbereiten(platz, warten, _breite, _hoehe, out var neu);
                    Interlocked.Add(ref _f._texturenAngelegt, neu);
                    _f.OnBildHinten(_teile.ZeichenGl, fb);
                    vorher = _offen;
                    _offen = _teile.Abgeben(platz);
                }
                _f.LetzteHintenMs = Stopwatch.GetElapsedTime(beginn).TotalMilliseconds;
                // A 1.53.1 (Weisung P12-702): der Vergleich Vulkan/OpenGL misst den Abstand der Bilder (StadtFlaeche.Messen), nicht hier
                _f.ZeichenFaden = Environment.CurrentManagedThreadId;
                Interlocked.Increment(ref _f._ringBilder);
                Interlocked.Increment(ref _f._strangBilder);
                _letztesBild = Stopwatch.GetTimestamp();
                Interlocked.Exchange(ref _nachherOffen, 1);
                Platz.Freigeben(Zeichenplatz.Wer.Hinten);
                _pulsSeit = Stopwatch.GetTimestamp();
                _pulsOffen = true;
                Dispatcher.UIThread.Post(() =>
                {
                    _pulsOffen = false;
                    _f.NachherAufUi(this);
                }, DispatcherPriority.Send);
                if (vorher is not null)
                {
                    // A 1.53.2 (Weisung B-06 / P12-702 Punkt 1): das Bild davor erst jetzt abschliessen und schicken; die Oberflaeche
                    // rechnet derweil schon das naechste Bild (meist ist es ohnehin fertig: die Grafikkarte zeichnete es, waehrend
                    // dieses aufgezeichnet wurde)
                    using (_teile.Kontext.MakeCurrent())
                    {
                        _teile.Fertig(vorher);
                    }
                }
            }
            catch (Exception ex)
            {
                _offen = null;
                if (VulkanSchuld(_teile, ex))
                {
                    VulkanFehlerMelden(VulkanGrund(_teile, ex));
                    return;
                }
                Ausschalten("Fehler im Zeichen-Strang: " + ex.Message);
            }
        }

        private void ZwischenPruefen()
        {
            if (!_f.BilderGewuenscht || _ausgeschaltet)
            {
                return;
            }
            var takt = TaktMs;
            var pulsWartet = _pulsOffen ? MsSeit(_pulsSeit) : 0;
            if (!_pulsOffen && MsSeit(_letztesBild) >= Zeichenstrangwahl.PulsNachTakten * takt)
            {
                PulsSenden();
            }
            // erst, wenn der Bildschirm das letzte Bild genommen hat (sonst wird es nie gezeigt und nimmt dem Bildschirm Zeit)
            if (!Zeichenstrangwahl.ZwischenbildJetzt(pulsWartet, MsSeit(_letztesBild), takt, _f.BremseSekunden * 1000)
                || _teile.Zustand.HatNeues || !_teile.AlleInGroesse(_breite, _hoehe) || !Platz.Nehmen(Zeichenplatz.Wer.Zwischen))
            {
                return;
            }
            try
            {
                if (_f.ZwischenbildNoetig())
                {
                    using (_teile.Kontext.MakeCurrent())
                    {
                        var (platz, warten) = _teile.Zustand.Waehlen();
                        if (platz < 0)
                        {
                            throw new InvalidOperationException("kein freies Bild im Ring");
                        }
                        var fb = _teile.Vorbereiten(platz, warten, _breite, _hoehe, out var neu);
                        Interlocked.Add(ref _f._texturenAngelegt, neu);
                        _f.OnZwischenbild(_teile.ZeichenGl, fb);
                        _teile.Abschicken(platz);
                    }
                    Interlocked.Increment(ref _f._zwischenBilder);
                }
                _letztesBild = Stopwatch.GetTimestamp();
                Platz.Freigeben(Zeichenplatz.Wer.Zwischen);
                if (Ausstehend)
                {
                    // die Oberflaeche wollte waehrend des Zwischenbilds ein Bild: jetzt (ihr Auftrag kommt, sobald sie frei ist)
                    Dispatcher.UIThread.Post(() => _f.NachherAufUi(this), DispatcherPriority.Send);
                }
            }
            catch (Exception ex)
            {
                if (VulkanSchuld(_teile, ex))
                {
                    VulkanFehlerMelden(VulkanGrund(_teile, ex));
                    return;
                }
                Ausschalten("Fehler im Zwischenbild: " + ex.Message);
            }
        }

        /// <summary>Welle Grafik G4b: Vulkan-Fehler im Strang: Platz frei, die Oberflaeche richtet den Ring mit OpenGL neu ein.</summary>
        private void VulkanFehlerMelden(string grund)
        {
            _ende = true;
            Platz.Zuruecksetzen();
            Dispatcher.UIThread.Post(() =>
            {
                if (ReferenceEquals(_f._strang, this))
                {
                    _f.VulkanAus(grund);
                }
            }, DispatcherPriority.Send);
        }

        /// <summary>Fehler im Strang: Platz frei, Oberflaeche schaltet fuer die Sitzung auf den Weg ohne Strang.</summary>
        private void Ausschalten(string grund)
        {
            _ausgeschaltet = true;
            _ende = true;
            Platz.Zuruecksetzen();
            Dispatcher.UIThread.Post(() =>
            {
                if (ReferenceEquals(_f._strang, this))
                {
                    _f.StrangAusschalten(grund);
                }
            }, DispatcherPriority.Send);
        }
    }

    /// <summary>Alter Weg: Avalonias <see cref="OpenGlControlBase"/> unveraendert, leitet alle Schritte an die Flaeche weiter.</summary>
    private sealed unsafe class KopieKind(GlFlaeche flaeche) : OpenGlControlBase
    {
        private Vulkan.VulkanRing? _vk;

        public GlVersion Version => _vk is not null ? Vulkan.VulkanShaderQuellen.Version : GlVersion;

        /// <summary>Welle Grafik G4b: zeichnet der alte Weg gerade ueber Vulkan (Windows mit ANGLE, Mac)?</summary>
        public bool MitVulkan => _vk is not null;

        protected override void OnOpenGlInit(GlInterface gl)
        {
            // Welle Grafik G4b: auch der alte Weg (Windows mit ANGLE, Mac) zeichnet ueber Vulkan; das Bild kommt als Kopie
            if (flaeche.VulkanErlaubt && Vulkan.ZeichenwegJetzt.Wahl() is { Vulkan: true } wahl)
            {
                Vulkan.ZeichenwegJetzt.MerkerSetzen("Vulkan angelegt (alter Weg)");
                try
                {
                    var vk = Vulkan.VulkanRing.Anlegen(gl, 1);
                    if (vk.G.OhneGrafikkarte && !wahl.Prozessor)
                    {
                        var name = vk.G.Name;
                        vk.Dispose();
                        Vulkan.ZeichenwegJetzt.MerkerWeg();
                        Vulkan.ZeichenwegJetzt.OpenGlGrund("Vulkan nur auf dem Prozessor (" + name + ")");
                    }
                    else
                    {
                        _vk = vk;
                        Messwerte.Notiere("Zeichenweg: Vulkan angelegt (" + vk.Text + ", alter Weg)");
                    }
                }
                catch (Exception ex) when (ex is Vulkan.VulkanFehler or DllNotFoundException or EntryPointNotFoundException or InvalidOperationException)
                {
                    Vulkan.ZeichenwegJetzt.Fehler(ex.Message);
                }
                gl.GetError();
            }
            flaeche.OnOpenGlInit(_vk?.Schicht.Gl ?? gl);
        }

        protected override void OnOpenGlDeinit(GlInterface gl)
        {
            flaeche.OnOpenGlDeinit(_vk?.Schicht.Gl ?? gl);
            if (_vk is { } vk)
            {
                _vk = null;
                vk.Abbauen(true);
                Vulkan.ZeichenwegJetzt.MerkerWeg();
            }
        }

        protected override void OnOpenGlLost()
        {
            if (_vk is { } vk)
            {
                _vk = null;
                vk.Abbauen(false);
            }
            flaeche.OnOpenGlLost();
        }

        private int _vkBilder;

        protected override void OnOpenGlRender(GlInterface gl, int fb)
        {
            flaeche.KopieBilder++;
            if (_vk is not { } vk)
            {
                flaeche.OnOpenGlRender(gl, fb);
                return;
            }
            try
            {
                var groesse = PixelSize.FromSize(Bounds.Size, TopLevel.GetTopLevel(this)?.RenderScaling ?? 1);
                var (b, h) = (Math.Max(1, groesse.Width), Math.Max(1, groesse.Height));
                var vfb = vk.Vorbereiten(0, b, h, out var neu);
                flaeche._texturenAngelegt += neu;
                flaeche.OnOpenGlRender(vk.Schicht.Gl, vfb);
                vk.Abschicken(0);
                // Bild aus der Textur in den Bildspeicher von Avalonia (gleiche Groesse, ohne Spiegeln)
                var lesen = gl.GenFramebuffer();
                gl.BindFramebuffer(0x8CA8, lesen);
                gl.FramebufferTexture2D(0x8CA8, 0x8CE0, 0x0DE1, vk.Textur(0), 0);
                gl.BindFramebuffer(0x8CA9, fb);
                ((delegate* unmanaged[Stdcall]<int, int, int, int, int, int, int, int, int, int, void>)gl.GetProcAddress("glBlitFramebuffer"))(
                    0, 0, b, h, 0, 0, b, h, 0x4000, 0x2600);
                gl.BindFramebuffer(0x8D40, fb);
                gl.DeleteFramebuffer(lesen);
                if (++_vkBilder == 1)
                {
                    Vulkan.ZeichenwegJetzt.VulkanLaeuft(vk.Text + ", alter Weg");
                }
                else if (_vkBilder == Zeichenweg.BilderBisSicher)
                {
                    Vulkan.ZeichenwegJetzt.MerkerWeg();
                }
            }
            catch (Exception ex) when (ex is Vulkan.VulkanFehler || vk.Schicht.Fehler is not null)
            {
                // Vulkan-Fehler: fuer die Sitzung OpenGL; der 3D-Teil faengt im selben Bild neu an
                Vulkan.ZeichenwegJetzt.Fehler(vk.Schicht.Fehler ?? ex.Message);
                flaeche.OnOpenGlDeinit(vk.Schicht.Gl);
                _vk = null;
                vk.Abbauen(true);
                gl.BindFramebuffer(0x8D40, fb);
                gl.GetError();
                flaeche.OnOpenGlInit(gl);
                flaeche.OnOpenGlRender(gl, fb);
            }
        }
    }

    /// <summary>OpenGL-Teile des Rings im geteilten Kontext (Oberflaechen-Faden).</summary>
    private sealed unsafe class RingTeile(IGlContext kontext)
    {
        private const int GlFramebuffer = 0x8D40;
        private const int GlRenderbuffer = 0x8D41;
        private const int GlColorAttachment0 = 0x8CE0;
        private const int GlDepthAttachment = 0x8D00;
        private const int GlFramebufferComplete = 0x8CD5;
        private const int GlTexture2D = 0x0DE1;
        private const int GlTextureBinding2D = 0x8069;
        private const int GlRenderbufferBinding = 0x8CA7;
        private const uint GlSyncGpuCommandsComplete = 0x9117;
        private const ulong GlTimeoutIgnored = ulong.MaxValue;

        private readonly int[] _fb = new int[Bildring.Zahl];
        private readonly int[] _textur = new int[Bildring.Zahl];
        private readonly (int B, int H)[] _groesse = new (int, int)[Bildring.Zahl];
        private readonly long[] _erzeugung = new long[Bildring.Zahl];
        private int _tiefe;
        private (int B, int H) _tiefeGroesse;
        private long _naechsteErzeugung;
        private int _format;
        private nint _fence;
        private nint _wait;
        private nint _delete;

        public IGlContext Kontext { get; } = kontext;

        /// <summary>Welle Grafik G4b: Bilder kommen aus Vulkan (null = OpenGL).</summary>
        public Vulkan.VulkanRing? Vk { get; private set; }

        /// <summary>Welle Grafik G4b: OpenGL-Schnittstelle fuer den 3D-Teil (unter Vulkan die Schicht <see cref="Vulkan.GlAufVulkan"/>).</summary>
        public GlInterface ZeichenGl => Vk?.Schicht.Gl ?? Kontext.GlInterface;

        private nint _clientWait;
        private int _vkBilder;

        public Bildring Zustand { get; } = new();

        /// <summary>Avalonia zeichnet in einem anderen Kontext als dem, mit dem dieser geteilt ist (setzt der Bildschirm-Faden).</summary>
        public volatile bool Neu;

        /// <summary>Welle Grafik G2b: Bilder laufen (der Bildschirm-Faden schaut je Takt selbst nach neuen Bildern, auch wenn die Oberflaeche haengt).</summary>
        public volatile bool Weiter;

        /// <summary>Welle Grafik G2b: weckt den Zeichen-Strang je Takt des Bildschirms (null = kein Strang).</summary>
        public volatile Action? Takt;

        private readonly long[] _gezeigt = new long[512];
        private int _gezeigtZahl;

        /// <summary>Welle Grafik G2b: der Bildschirm zeigt ein neues Bild (Zeitpunkt fuer Messpunkt Z2).</summary>
        public void Gezeigt(long stempel)
        {
            lock (_gezeigt)
            {
                _gezeigt[_gezeigtZahl++ % _gezeigt.Length] = stempel;
            }
        }

        /// <summary>Welle Grafik G2b: gezeigte Bilder ab <paramref name="ab"/> (hoechstens die letzten 512), in zeitlicher Folge.</summary>
        public long[] GezeigtSeit(long ab)
        {
            lock (_gezeigt)
            {
                var n = Math.Min(_gezeigtZahl, _gezeigt.Length);
                var liste = new List<long>(n);
                for (var i = _gezeigtZahl - n; i < _gezeigtZahl; i++)
                {
                    var t = _gezeigt[i % _gezeigt.Length];
                    if (t >= ab)
                    {
                        liste.Add(t);
                    }
                }
                return [.. liste];
            }
        }

        /// <summary>
        /// Fehlt etwas fuer den Ring, Rueckgabe des Grunds (dann alter Weg). Welle Grafik G4b: mit <paramref name="wahl"/> = Vulkan
        /// kommen die Bilder aus Vulkan; scheitert das Anlegen, zeichnet der Ring mit OpenGL (Grund im Bericht).
        /// </summary>
        public string? Einrichten(ZeichenwegWahl? wahl)
        {
            using (Kontext.MakeCurrent())
            {
                var gl = Kontext.GlInterface;
                var v = Kontext.Version;
                var es = v.Type == GlProfileType.OpenGLES;
                _fence = gl.GetProcAddress("glFenceSync");
                _wait = gl.GetProcAddress("glWaitSync");
                _delete = gl.GetProcAddress("glDeleteSync");
                if (Ausgabewahl.OhneZaun(es, v.Major, v.Minor, _fence != 0 && _wait != 0 && _delete != 0) is { } grund)
                {
                    return grund;
                }
                // wie Avalonia (CreateSharedTextureForComposition): RGBA8, ab OpenGL ES 3 ohnehin
                _format = 0x8058;
                for (var i = 0; i < Bildring.Zahl; i++)
                {
                    _fb[i] = gl.GenFramebuffer();
                }
                if (wahl is { Vulkan: true })
                {
                    VulkanAnlegen(gl, wahl);
                }
                return null;
            }
        }

        /// <summary>Welle Grafik G4b: Vulkan-Ring anlegen (Kontext gilt); Fehler = OpenGL fuer die Sitzung.</summary>
        private void VulkanAnlegen(GlInterface gl, ZeichenwegWahl wahl)
        {
            _clientWait = gl.GetProcAddress("glClientWaitSync");
            if (_clientWait == 0)
            {
                Vulkan.ZeichenwegJetzt.Fehler("OpenGL ohne glClientWaitSync");
                return;
            }
            Vulkan.ZeichenwegJetzt.MerkerSetzen("Vulkan angelegt (Ring)");
            try
            {
                var vk = Vulkan.VulkanRing.Anlegen(gl, Bildring.Zahl);
                if (vk.G.OhneGrafikkarte && !wahl.Prozessor)
                {
                    // Vulkan nur auf dem Prozessor (lavapipe, SwiftShader): wie OpenGL ohne Grafikchip, kein Gewinn
                    var name = vk.G.Name;
                    vk.Dispose();
                    Vulkan.ZeichenwegJetzt.MerkerWeg();
                    Vulkan.ZeichenwegJetzt.OpenGlGrund("Vulkan nur auf dem Prozessor (" + name + ")");
                    return;
                }
                Vk = vk;
                Messwerte.Notiere("Zeichenweg: Vulkan angelegt (" + vk.Text + ")");
            }
            catch (Exception ex) when (ex is Vulkan.VulkanFehler or DllNotFoundException or EntryPointNotFoundException or InvalidOperationException)
            {
                Vulkan.ZeichenwegJetzt.Fehler(ex.Message);
            }
            finally
            {
                gl.GetError();
            }
        }

        /// <summary>Welle Grafik G2b: letzte neu angelegte Textur (Platz, alte und neue Groesse, Faden).</summary>
        public volatile string? LetzteNeu;

        /// <summary>
        /// Welle Grafik G2b: haben Tiefe und alle Bilder des Rings schon diese Groesse? Ein Zwischenbild legt nie eine Textur an
        /// (nach einer Groessenaenderung, bis die echten Bilder den Ring umgestellt haben, sonst wechselten die Texturen hin und her).
        /// </summary>
        public bool AlleInGroesse(int b, int h)
        {
            if (Vk is { } vk)
            {
                return vk.AlleInGroesse(b, h);
            }
            if (_tiefe == 0 || _tiefeGroesse != (b, h))
            {
                return false;
            }
            for (var i = 0; i < _textur.Length; i++)
            {
                if (_textur[i] == 0 || _groesse[i] != (b, h))
                {
                    return false;
                }
            }
            return true;
        }

        /// <summary>Platz vorbereiten: auf den Zaun warten, Textur und Tiefe passend, Bildspeicher binden; Rueckgabe Bildspeicher.</summary>
        public int Vorbereiten(int platz, nint warten, int b, int h, out int neu)
        {
            var gl = Kontext.GlInterface;
            neu = 0;
            if (Vk is { } vk)
            {
                if (warten != 0)
                {
                    // Vulkan schreibt gleich: erst muss der Bildschirm das Bild sicher fertig gelesen haben (Prozessor wartet)
                    var rc = ((delegate* unmanaged[Stdcall]<nint, uint, ulong, uint>)_clientWait)(warten, 1, 3_000_000_000UL);
                    ((delegate* unmanaged[Stdcall]<nint, void>)_delete)(warten);
                    if (rc is 0x911B or 0x911D)
                    {
                        throw new Vulkan.VulkanFehler("Bildschirm gibt das Bild nicht frei (glClientWaitSync " + rc + ")");
                    }
                }
                return vk.Vorbereiten(platz, b, h, out neu);
            }
            if (warten != 0)
            {
                ((delegate* unmanaged[Stdcall]<nint, uint, ulong, void>)_wait)(warten, 0, GlTimeoutIgnored);
                ((delegate* unmanaged[Stdcall]<nint, void>)_delete)(warten);
            }
            gl.BindFramebuffer(GlFramebuffer, _fb[platz]);
            if (_tiefe == 0 || _tiefeGroesse != (b, h))
            {
                // wie Avalonia (OpenGlControlBaseResources.UpdateDepthRenderbuffer): ES 16 Bit, sonst GL_DEPTH_COMPONENT
                gl.GetIntegerv(GlRenderbufferBinding, out var rbAlt);
                if (_tiefe != 0)
                {
                    gl.DeleteRenderbuffer(_tiefe);
                }
                _tiefe = gl.GenRenderbuffer();
                gl.BindRenderbuffer(GlRenderbuffer, _tiefe);
                gl.RenderbufferStorage(GlRenderbuffer, Kontext.Version.Type == GlProfileType.OpenGLES ? 33189 : 6402, b, h);
                gl.BindRenderbuffer(GlRenderbuffer, rbAlt);
                _tiefeGroesse = (b, h);
            }
            if (_textur[platz] == 0 || _groesse[platz] != (b, h))
            {
                TexturAnlegen(gl, platz, b, h);
                neu = 1;
                // Welle Grafik G2b: noch nie benutzte Plaetze gleich mit anlegen (der Compositor haelt sie nicht). Sonst legt der
                // Strang die dritte Textur erst spaet an, wenn sie zum ersten Mal an der Reihe ist (Fund Start-Test Werkzeug).
                for (var i = 0; i < _textur.Length; i++)
                {
                    if (i != platz && _textur[i] == 0)
                    {
                        gl.BindFramebuffer(GlFramebuffer, _fb[i]);
                        TexturAnlegen(gl, i, b, h);
                        neu++;
                        gl.FramebufferRenderbuffer(GlFramebuffer, GlDepthAttachment, GlRenderbuffer, _tiefe);
                    }
                }
                gl.BindFramebuffer(GlFramebuffer, _fb[platz]);
            }
            // Tiefe jedes Bildspeichers zeigt immer auf den aktuellen Tiefenpuffer (neu bei neuer Groesse)
            gl.FramebufferRenderbuffer(GlFramebuffer, GlDepthAttachment, GlRenderbuffer, _tiefe);
            if (neu > 0 && gl.CheckFramebufferStatus(GlFramebuffer) != GlFramebufferComplete)
            {
                throw new InvalidOperationException("Bildspeicher unvollstaendig (Fehler " + gl.GetError() + ")");
            }
            return _fb[platz];
        }

        /// <summary>Textur fuer einen Platz neu anlegen und an seinen (gebundenen) Bildspeicher haengen.</summary>
        private void TexturAnlegen(GlInterface gl, int platz, int b, int h)
        {
            gl.GetIntegerv(GlTextureBinding2D, out var texAlt);
            // Welle Grafik G2b: wer die Textur neu anlegt und warum (Start-Test nennt es bei einem Fund)
            LetzteNeu = string.Create(System.Globalization.CultureInfo.InvariantCulture,
                $"Bild {platz}: {_groesse[platz].Item1}x{_groesse[platz].Item2} -> {b}x{h} im Faden {Environment.CurrentManagedThreadId}");
            if (_textur[platz] != 0)
            {
                gl.DeleteTexture(_textur[platz]);
            }
            var t = gl.GenTexture();
            gl.BindTexture(GlTexture2D, t);
            gl.TexImage2D(GlTexture2D, 0, _format, b, h, 0, 0x1908, 0x1401, IntPtr.Zero);
            gl.TexParameteri(GlTexture2D, 0x2800, 0x2600);
            gl.TexParameteri(GlTexture2D, 0x2801, 0x2600);
            gl.BindTexture(GlTexture2D, texAlt);
            gl.FramebufferTexture2D(GlFramebuffer, GlColorAttachment0, GlTexture2D, t, 0);
            _textur[platz] = t;
            _groesse[platz] = (b, h);
            _erzeugung[platz] = ++_naechsteErzeugung;
        }

        /// <summary>Nach dem Zeichnen: Zaun „fertig“ setzen, an die Grafikkarte geben, Bild schicken.</summary>
        public void Abschicken(int platz)
        {
            if (Abgeben(platz) is { } u)
            {
                Fertig(u);
            }
        }

        /// <summary>
        /// A 1.53.2 (Weisung B-06 / P12-702 Punkt 1): Bild abgeben, ohne auf die Grafikkarte zu warten. OpenGL: wie bisher
        /// geschickt (Zaun, die Oberflaeche wartet auf der Grafikkarte), Rueckgabe null. Vulkan: an die Grafikkarte gegeben, noch
        /// nicht geschickt; <see cref="Fertig"/> schickt es, sobald es gezeichnet ist (vorher wartete der Prozessor hier auf jedes
        /// Bild, am S24 6 bis 11 ms je Bild, „Danach“ im Bericht).
        /// </summary>
        public Vulkan.VulkanRing.Unterwegs? Abgeben(int platz)
        {
            if (Vk is { } vk)
            {
                return vk.Abgeben(platz);
            }
            var zaun = ((delegate* unmanaged[Stdcall]<uint, uint, nint>)_fence)(GlSyncGpuCommandsComplete, 0);
            Kontext.GlInterface.Flush();
            Zustand.Senden(new Bildring.Bild(platz, _textur[platz], _groesse[platz].B, _groesse[platz].H, _erzeugung[platz], zaun));
            return null;
        }

        /// <summary>Vulkan: ist das abgegebene Bild schon gezeichnet (hoechstens <paramref name="hoechstensNs"/> warten, 0 = nur fragen)?</summary>
        public bool IstFertig(Vulkan.VulkanRing.Unterwegs u, ulong hoechstensNs = 0) => Vk is not { } vk || vk.IstFertig(u, hoechstensNs);

        /// <summary>Vulkan: abgegebenes Bild abschliessen (warten, falls noch noetig) und an die Oberflaeche schicken (Kontext gilt).</summary>
        public void Fertig(Vulkan.VulkanRing.Unterwegs u)
        {
            if (Vk is not { } vk)
            {
                return;
            }
            vk.Fertig(u);
            var z = ((delegate* unmanaged[Stdcall]<uint, uint, nint>)_fence)(GlSyncGpuCommandsComplete, 0);
            Kontext.GlInterface.Flush();
            var (vb, vh) = vk.Groesse(u.Platz);
            Zustand.Senden(new Bildring.Bild(u.Platz, vk.Textur(u.Platz), vb, vh, vk.Erzeugung(u.Platz), z));
            if (++_vkBilder == 1)
            {
                Vulkan.ZeichenwegJetzt.VulkanLaeuft(vk.Text);
            }
            else if (_vkBilder == Zeichenweg.BilderBisSicher)
            {
                Vulkan.ZeichenwegJetzt.MerkerWeg();
            }
        }

        /// <summary>Alles freigeben; <paramref name="mitGl"/> nur, wenn der Kontext noch gilt.</summary>
        public void Abbauen(bool mitGl)
        {
            var zaeune = Zustand.AlleZaeune();
            if (!mitGl && Vk is { } vkOhne)
            {
                Vk = null;
                vkOhne.Abbauen(false);
            }
            if (mitGl)
            {
                try
                {
                    using (Kontext.EnsureCurrent())
                    {
                        if (Vk is { } vk)
                        {
                            Vk = null;
                            vk.Abbauen(true);
                            // sauberes Ende: kein Absturz
                            Vulkan.ZeichenwegJetzt.MerkerWeg();
                        }
                        var gl = Kontext.GlInterface;
                        if (_delete != 0)
                        {
                            foreach (var z in zaeune)
                            {
                                ((delegate* unmanaged[Stdcall]<nint, void>)_delete)(z);
                            }
                        }
                        for (var i = 0; i < Bildring.Zahl; i++)
                        {
                            if (_fb[i] != 0)
                            {
                                gl.DeleteFramebuffer(_fb[i]);
                            }
                            if (_textur[i] != 0)
                            {
                                gl.DeleteTexture(_textur[i]);
                            }
                        }
                        if (_tiefe != 0)
                        {
                            gl.DeleteRenderbuffer(_tiefe);
                        }
                    }
                }
                catch
                {
                }
            }
            if (Vk is { } rest)
            {
                Vk = null;
                rest.Abbauen(false);
            }
            Array.Clear(_fb);
            Array.Clear(_textur);
            _tiefe = 0;
            Kontext.Dispose();
        }

        /// <summary>Zeiger fuer den Faden des Bildschirms (gleiche Gruppe: dieselben Befehle gelten dort).</summary>
        public (nint Fence, nint Wait, nint Delete) Befehle => (_fence, _wait, _delete);
    }

    /// <summary>Faden des Bildschirms: zeichnet das neueste Bild des Rings ohne Kopie.</summary>
    private sealed unsafe class RingZeichner(RingTeile teile) : CompositionCustomVisualHandler
    {
        public override void OnMessage(object message)
        {
            Invalidate();
            if (teile.Weiter)
            {
                RegisterForNextAnimationFrameUpdate();
            }
        }

        /// <summary>
        /// Welle Grafik G2b (Nico 2a): solange Bilder laufen, schaut der Bildschirm je Takt selbst nach einem neuen Bild (Zwischenbilder
        /// kommen, waehrend die Oberflaeche haengt und nichts melden kann).
        /// </summary>
        public override void OnAnimationFrameUpdate()
        {
            teile.Takt?.Invoke();
            if (teile.Zustand.HatNeues)
            {
                Invalidate();
            }
            if (teile.Weiter)
            {
                RegisterForNextAnimationFrameUpdate();
            }
        }

        public override void OnRender(ImmediateDrawingContext dc)
        {
            try
            {
                Zeichnen(dc);
            }
            catch (Exception ex)
            {
                teile.Zustand.FehlerMelden(ex.Message);
            }
        }

        private void Zeichnen(ImmediateDrawingContext dc)
        {
            if (dc.TryGetFeature<ISkiaSharpApiLeaseFeature>() is not { } leihe)
            {
                teile.Zustand.FehlerMelden("keine Skia-Leihe");
                return;
            }
            using var lease = leihe.Lease();
            if (lease.GrContext is not { } gr)
            {
                teile.Zustand.FehlerMelden("Avalonia zeichnet ohne Grafikkarte");
                return;
            }
            var (fence, wait, delete) = teile.Befehle;
            Bildring.Bild? bild;
            bool neu;
            using (var api = lease.TryLeasePlatformGraphicsApi())
            {
                if (api?.Context is not IGlContext gl)
                {
                    teile.Zustand.FehlerMelden("kein OpenGL-Kontext beim Bildschirm");
                    return;
                }
                if (!gl.IsSharedWith(teile.Kontext))
                {
                    // Avalonia hat seinen Kontext neu angelegt: Flaeche richtet sich neu ein (wie bei Verlust)
                    teile.Neu = true;
                    return;
                }
                foreach (var z in teile.Zustand.Wegwerfen())
                {
                    ((delegate* unmanaged[Stdcall]<nint, void>)delete)(z);
                }
                (bild, neu) = teile.Zustand.Uebernehmen(() => ((delegate* unmanaged[Stdcall]<uint, uint, nint>)fence)(0x9117, 0));
                if (neu)
                {
                    teile.Gezeigt(Stopwatch.GetTimestamp());
                }
                if (bild is { } b && neu && b.Zaun != 0)
                {
                    ((delegate* unmanaged[Stdcall]<nint, uint, ulong, void>)wait)(b.Zaun, 0, ulong.MaxValue);
                    ((delegate* unmanaged[Stdcall]<nint, void>)delete)(b.Zaun);
                }
            }
            if (bild is not { } x)
            {
                return;
            }
            // wie Avalonia (GlSkiaImportedImage.TryCreateImage, ServerCompositionSurfaceVisual, DrawingContextImpl.DrawBitmap)
            var textur = new GRBackendTexture(x.Breite, x.Hoehe, false, new GRGlTextureInfo(0x0DE1, (uint)x.Textur, 0x8058));
            try
            {
                using var image = SKImage.FromTexture(gr, textur, GRSurfaceOrigin.BottomLeft, SKColorType.Rgba8888);
                if (image is null)
                {
                    teile.Zustand.FehlerMelden("Bild nicht lesbar");
                    return;
                }
                var groesse = EffectiveSize;
                var quelle = new SKRect(0, 0, x.Breite, x.Hoehe);
                var ziel = new SKRect(0, 0, (float)groesse.X, (float)groesse.Y);
                using var farbe = new SKPaint
                {
                    Color = new SKColor(255, 255, 255, (byte)(255.0 * lease.CurrentOpacity)),
                    BlendMode = SKBlendMode.SrcOver,
                    IsAntialias = true,
                };
                lease.SkCanvas.DrawImage(image, quelle, ziel, new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.None), farbe);
            }
            finally
            {
                textur.Dispose();
            }
        }
    }
}
