using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.OpenGL;
using Avalonia.OpenGL.Controls;
using Avalonia.Rendering;
using Avalonia.Rendering.Composition;
using Avalonia.Skia;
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
    public long TexturenAngelegt { get; private set; }

    /// <summary>Bilder ueber den Ring (ohne Kopie).</summary>
    public long RingBilder { get; private set; }

    /// <summary>Bilder ueber den alten Weg (Avalonia legt je Bild eine neue Textur an und kopiert das ganze Bild).</summary>
    public long KopieBilder { get; private set; }

    /// <summary>Meldet einen Wechsel auf den alten Weg (Oberflaechen-Faden).</summary>
    public event Action? WegGewechselt;

    /// <summary>OpenGL-Version des Kontexts, in dem die Flaeche zeichnet.</summary>
    protected GlVersion GlVersion => Weg == Ausgabe.Ring ? _ring?.Kontext.Version ?? default : _kopie?.Version ?? default;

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
            KopieAnlegen();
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
                    RingBild(quelle);
                }
                catch (Exception ex)
                {
                    AufKopieWechseln("Fehler beim Zeichnen: " + ex.Message);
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
            if (teile.Einrichten() is { } fehlt)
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
            OnOpenGlInit(teile.Kontext.GlInterface);
        }
        return true;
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
            OnOpenGlRender(teile.Kontext.GlInterface, fb);
            teile.Abschicken(platz);
        }
        RingBilder++;
        _visual?.SendHandlerMessage(Bote);
    }

    /// <summary>Ring abbauen. <paramref name="mitEnde"/>: Ende-Schritt im noch gueltigen Kontext (Abbau, Wechsel), sonst Verlust.</summary>
    private void RingAbbauen(bool mitEnde)
    {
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
                    OnOpenGlDeinit(teile.Kontext.GlInterface);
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

    /// <summary>Alter Weg: Avalonias <see cref="OpenGlControlBase"/> unveraendert, leitet alle Schritte an die Flaeche weiter.</summary>
    private sealed class KopieKind(GlFlaeche flaeche) : OpenGlControlBase
    {
        public GlVersion Version => GlVersion;

        protected override void OnOpenGlInit(GlInterface gl) => flaeche.OnOpenGlInit(gl);

        protected override void OnOpenGlDeinit(GlInterface gl) => flaeche.OnOpenGlDeinit(gl);

        protected override void OnOpenGlLost() => flaeche.OnOpenGlLost();

        protected override void OnOpenGlRender(GlInterface gl, int fb)
        {
            flaeche.KopieBilder++;
            flaeche.OnOpenGlRender(gl, fb);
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

        public Bildring Zustand { get; } = new();

        /// <summary>Avalonia zeichnet in einem anderen Kontext als dem, mit dem dieser geteilt ist (setzt der Bildschirm-Faden).</summary>
        public volatile bool Neu;

        /// <summary>Fehlt etwas fuer den Ring, Rueckgabe des Grunds (dann alter Weg).</summary>
        public string? Einrichten()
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
                return null;
            }
        }

        /// <summary>Platz vorbereiten: auf den Zaun warten, Textur und Tiefe passend, Bildspeicher binden; Rueckgabe Bildspeicher.</summary>
        public int Vorbereiten(int platz, nint warten, int b, int h, out int neu)
        {
            var gl = Kontext.GlInterface;
            neu = 0;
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
                gl.GetIntegerv(GlTextureBinding2D, out var texAlt);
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
                neu = 1;
            }
            // Tiefe jedes Bildspeichers zeigt immer auf den aktuellen Tiefenpuffer (neu bei neuer Groesse)
            gl.FramebufferRenderbuffer(GlFramebuffer, GlDepthAttachment, GlRenderbuffer, _tiefe);
            if (neu > 0 && gl.CheckFramebufferStatus(GlFramebuffer) != GlFramebufferComplete)
            {
                throw new InvalidOperationException("Bildspeicher unvollstaendig (Fehler " + gl.GetError() + ")");
            }
            return _fb[platz];
        }

        /// <summary>Nach dem Zeichnen: Zaun „fertig“ setzen, an die Grafikkarte geben, Bild schicken.</summary>
        public void Abschicken(int platz)
        {
            var zaun = ((delegate* unmanaged[Stdcall]<uint, uint, nint>)_fence)(GlSyncGpuCommandsComplete, 0);
            Kontext.GlInterface.Flush();
            Zustand.Senden(new Bildring.Bild(platz, _textur[platz], _groesse[platz].B, _groesse[platz].H, _erzeugung[platz], zaun));
        }

        /// <summary>Alles freigeben; <paramref name="mitGl"/> nur, wenn der Kontext noch gilt.</summary>
        public void Abbauen(bool mitGl)
        {
            var zaeune = Zustand.AlleZaeune();
            if (mitGl)
            {
                try
                {
                    using (Kontext.EnsureCurrent())
                    {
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
        public override void OnMessage(object message) => Invalidate();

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
