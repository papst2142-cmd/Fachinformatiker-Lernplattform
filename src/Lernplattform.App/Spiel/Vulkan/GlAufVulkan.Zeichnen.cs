using static Lernplattform.Spiel.VulkanRoh;

namespace Lernplattform.Spiel.Vulkan;

/// <summary>Welle Grafik G4b: Durchgaenge (Render Passes), Pipelines, Zeichnen, Loeschen, Strecken und Lesen der Zeichen-Schicht.</summary>
internal sealed unsafe partial class GlAufVulkan
{
    private Bildspeicher? _passFb;
    private bool _passAktiv;
    private ulong _passPipeline;
    private bool _bereichNeu = true;
    private readonly Dictionary<(uint, uint, uint, uint, uint, uint), ulong> _paesse = [];
    private readonly Dictionary<PipelineSchluessel, ulong> _pipelines = [];
    private ulong _pipelineSpeicher;
    private Textur? _leer2D;
    private Textur? _leerFeld;
    private ulong _nullPuffer;
    private Speicherstueck? _nullSpeicher;

    private readonly record struct PipelineSchluessel(int Programm, ulong E0, ulong E1, ulong E2, ulong E3, int Zustand, uint Farbe, uint Tiefe);

    private readonly record struct SatzSchluessel(int Programm, ulong Ubo, ulong V0, ulong S0, ulong V1, ulong S1, ulong V2, ulong S2, ulong V3, ulong S3);

    private readonly Dictionary<SatzSchluessel, ulong> _saetze = [];
    private ulong _saetzeAbschnitt;

    /// <summary>Gespeicherte Pipelines (Pipeline-Speicher auf der Platte, sonst kostet das erste Betreten Zeit).</summary>
    public void PipelineSpeicherLaden(byte[]? daten)
    {
        fixed (byte* p = daten)
        {
            var pcci = new PipelineCacheCreateInfo { SType = StPipelineCacheCreateInfo, InitialDataSize = (nuint)(daten?.Length ?? 0), PInitialData = (nint)p };
            ulong c;
            var rc = ((delegate* unmanaged<nint, PipelineCacheCreateInfo*, nint, ulong*, int>)G.F("vkCreatePipelineCache"))(G.Geraet, &pcci, 0, &c);
            if (rc != 0 && daten is not null)
            {
                // Speicher passt nicht (anderer Treiber): leer anlegen
                pcci.InitialDataSize = 0;
                pcci.PInitialData = 0;
                rc = ((delegate* unmanaged<nint, PipelineCacheCreateInfo*, nint, ulong*, int>)G.F("vkCreatePipelineCache"))(G.Geraet, &pcci, 0, &c);
            }
            P(rc, "vkCreatePipelineCache");
            _pipelineSpeicher = c;
        }
    }

    /// <summary>Inhalt des Pipeline-Speichers (zum Sichern auf der Platte); null = keiner.</summary>
    public byte[]? PipelineSpeicherDaten()
    {
        lock (_sperre)
        {
            if (_pipelineSpeicher == 0 || G.Kaputt is not null)
            {
                return null;
            }
            nuint n = 0;
            var f = (delegate* unmanaged<nint, ulong, nuint*, void*, int>)G.F("vkGetPipelineCacheData");
            if (f(G.Geraet, _pipelineSpeicher, &n, null) != 0 || n == 0)
            {
                return null;
            }
            var daten = new byte[(int)n];
            fixed (byte* p = daten)
            {
                return f(G.Geraet, _pipelineSpeicher, &n, p) == 0 ? daten[..(int)n] : null;
            }
        }
    }

    private void DummiesAnlegen()
    {
        PipelineSpeicherLaden(null);
        var schwarz = stackalloc byte[4] { 0, 0, 0, 255 };
        _leer2D = new Textur { Ziel = Gl2D, Min = 0x2600, Mag = 0x2600 };
        _leer2D.Stufen.Add(new Stufe { B = 1, H = 1, D = 0, Format = FmtRgba8 });
        Hochladen(_leer2D, 0, 0, 0, 0, 1, 1, 1, schwarz, 4);
        _leerFeld = new Textur { Ziel = Gl2DArray, Min = 0x2600, Mag = 0x2600 };
        _leerFeld.Stufen.Add(new Stufe { B = 1, H = 1, D = 1, Format = FmtRgba8 });
        Hochladen(_leerFeld, 0, 0, 0, 0, 1, 1, 1, schwarz, 4);
        var (np, ns) = G.Puffer(64, BufVertex | BufTransferDst, false);
        _nullPuffer = np;
        _nullSpeicher = ns;
        var z = G.Bereich(64, 16, out var q, out var v);
        new Span<byte>(z, 64).Clear();
        var kopie = new BufferCopy { SrcOffset = v, Size = 64 };
        ((delegate* unmanaged<nint, ulong, ulong, uint, BufferCopy*, void>)G.F("vkCmdCopyBuffer"))(G.Hoch, q, np, 1, &kopie);
    }

    // ---- Programme -------------------------------------------------------------------------------------------------------

    private ulong Modul(uint[] code)
    {
        fixed (uint* c = code)
        {
            var smci = new ShaderModuleCreateInfo { SType = StShaderModuleCreateInfo, CodeSize = (nuint)(code.Length * 4), PCode = c };
            ulong m;
            P(((delegate* unmanaged<nint, ShaderModuleCreateInfo*, nint, ulong*, int>)G.F("vkCreateShaderModule"))(G.Geraet, &smci, 0, &m), "vkCreateShaderModule");
            return m;
        }
    }

    private void ProgrammAnlegen(Programm p, VulkanProgrammDaten d)
    {
        p.Daten = d;
        p.Block = new byte[d.Blockgroesse];
        p.Sampler.Clear();
        p.Sampler.AddRange(d.Uniforms.Where(u => u.IstSampler).OrderBy(u => u.Bindung));
        p.Einheiten = new int[p.Sampler.Count];
        p.ModulEcke = Modul(d.Ecke);
        p.ModulPixel = Modul(d.Pixel);
        var bindungen = stackalloc DescriptorSetLayoutBinding[1 + p.Sampler.Count];
        bindungen[0] = new DescriptorSetLayoutBinding { Binding = 0, DescriptorType = 8, DescriptorCount = 1, StageFlags = 0x11 };
        for (var i = 0; i < p.Sampler.Count; i++)
        {
            bindungen[i + 1] = new DescriptorSetLayoutBinding { Binding = (uint)p.Sampler[i].Bindung, DescriptorType = 1, DescriptorCount = 1, StageFlags = 0x10 };
        }
        var dslci = new DescriptorSetLayoutCreateInfo { SType = StDescriptorSetLayoutCreateInfo, BindingCount = (uint)(1 + p.Sampler.Count), PBindings = bindungen };
        ulong satz;
        P(((delegate* unmanaged<nint, DescriptorSetLayoutCreateInfo*, nint, ulong*, int>)G.F("vkCreateDescriptorSetLayout"))(G.Geraet, &dslci, 0, &satz), "vkCreateDescriptorSetLayout");
        p.SatzLayout = satz;
        var plci = new PipelineLayoutCreateInfo { SType = StPipelineLayoutCreateInfo, SetLayoutCount = 1, PSetLayouts = (nint)(&satz) };
        ulong layout;
        P(((delegate* unmanaged<nint, PipelineLayoutCreateInfo*, nint, ulong*, int>)G.F("vkCreatePipelineLayout"))(G.Geraet, &plci, 0, &layout), "vkCreatePipelineLayout");
        p.Layout = layout;
    }

    private void ProgrammFrei(Programm p)
    {
        foreach (var k in _pipelines.Keys.Where(k => k.Programm == p.Id).ToList())
        {
            var pipe = _pipelines[k];
            _pipelines.Remove(k);
            G.Spaeter(() => ((delegate* unmanaged<nint, ulong, nint, void>)G.F("vkDestroyPipeline"))(G.Geraet, pipe, 0));
        }
        var (e, f, s, l) = (p.ModulEcke, p.ModulPixel, p.SatzLayout, p.Layout);
        G.Spaeter(() =>
        {
            if (e != 0)
            {
                ((delegate* unmanaged<nint, ulong, nint, void>)G.F("vkDestroyShaderModule"))(G.Geraet, e, 0);
                ((delegate* unmanaged<nint, ulong, nint, void>)G.F("vkDestroyShaderModule"))(G.Geraet, f, 0);
                ((delegate* unmanaged<nint, ulong, nint, void>)G.F("vkDestroyDescriptorSetLayout"))(G.Geraet, s, 0);
                ((delegate* unmanaged<nint, ulong, nint, void>)G.F("vkDestroyPipelineLayout"))(G.Geraet, l, 0);
            }
        });
    }

    // ---- Durchgaenge -----------------------------------------------------------------------------------------------------

    private ulong Durchgang(uint farbe, uint tiefe, uint cLaden, uint tLaden, uint cVorher, uint tVorher)
    {
        var schluessel = (farbe, tiefe, cLaden, tLaden, cVorher, tVorher);
        if (_paesse.TryGetValue(schluessel, out var rp))
        {
            return rp;
        }
        var anh = stackalloc AttachmentDescription[2];
        anh[0] = new AttachmentDescription
        {
            Format = farbe, Samples = 1, LoadOp = cLaden, StoreOp = 0, StencilLoadOp = 2, StencilStoreOp = 1, InitialLayout = cVorher, FinalLayout = LayoutColor,
        };
        anh[1] = new AttachmentDescription
        {
            Format = tiefe, Samples = 1, LoadOp = tLaden, StoreOp = 0, StencilLoadOp = 2, StencilStoreOp = 1, InitialLayout = tVorher, FinalLayout = LayoutDepth,
        };
        var cref = new AttachmentReference { Attachment = 0, Layout = LayoutColor };
        var tref = new AttachmentReference { Attachment = 1, Layout = LayoutDepth };
        var sub = new SubpassDescription { ColorAttachmentCount = 1, PColorAttachments = &cref, PDepthStencilAttachment = tiefe != 0 ? (nint)(&tref) : 0 };
        var rpci = new RenderPassCreateInfo { SType = StRenderPassCreateInfo, AttachmentCount = tiefe != 0 ? 2u : 1u, PAttachments = anh, SubpassCount = 1, PSubpasses = &sub };
        P(((delegate* unmanaged<nint, RenderPassCreateInfo*, nint, ulong*, int>)G.F("vkCreateRenderPass"))(G.Geraet, &rpci, 0, &rp), "vkCreateRenderPass");
        _paesse[schluessel] = rp;
        return rp;
    }

    private void Sperre(nint cb)
    {
        var mb = new MemoryBarrier { SType = StMemoryBarrier, SrcAccessMask = AccMemoryWrite | AccColorWrite | AccDepthWrite | AccTransferWrite, DstAccessMask = AccMemoryRead | AccMemoryWrite };
        ((delegate* unmanaged<nint, uint, uint, uint, uint, MemoryBarrier*, uint, nint, uint, nint, void>)G.F("vkCmdPipelineBarrier"))(
            cb, StufeAlle, StufeAlle, 0, 1, &mb, 0, 0, 0, 0);
    }

    private bool PassFuer(Bildspeicher f)
    {
        if (_passAktiv && ReferenceEquals(_passFb, f))
        {
            return true;
        }
        PassEnde();
        if (FarbeVon(f) is not { } farbe)
        {
            GlFehlerSetzen(0x506);
            return false;
        }
        var tiefe = TiefeVon(f);
        var cb = G.Zeichnen;
        Sperre(cb);
        if (farbe.Lage is not LayoutUndefined and not LayoutColor)
        {
            Uebergang(cb, farbe, LayoutColor, AspectColor);
        }
        if (tiefe is not null && tiefe.Lage is not LayoutUndefined and not LayoutDepth)
        {
            Uebergang(cb, tiefe, LayoutDepth, AspectDepth);
        }
        var cLaden = f.ClearFarbe ? 1u : farbe.Lage == LayoutUndefined ? 2u : 0u;
        var tLaden = tiefe is null ? 2u : f.ClearTiefe ? 1u : tiefe.Lage == LayoutUndefined ? 2u : 0u;
        var rp = Durchgang(farbe.Format, tiefe?.Format ?? 0, cLaden, tLaden, farbe.Lage, tiefe?.Lage ?? LayoutUndefined);
        var schluessel = (farbe.Sicht, tiefe?.Sicht ?? 0UL, farbe.Format, tiefe?.Format ?? 0u);
        if (!f.Vk.TryGetValue(schluessel, out var vkfb))
        {
            var sichten = stackalloc ulong[2] { farbe.Sicht, tiefe?.Sicht ?? 0 };
            var fbci = new FramebufferCreateInfo
            {
                SType = StFramebufferCreateInfo, RenderPass = rp, AttachmentCount = tiefe is null ? 1u : 2u, PAttachments = sichten, Width = (uint)farbe.B,
                Height = (uint)farbe.H, Layers = 1,
            };
            P(((delegate* unmanaged<nint, FramebufferCreateInfo*, nint, ulong*, int>)G.F("vkCreateFramebuffer"))(G.Geraet, &fbci, 0, &vkfb), "vkCreateFramebuffer");
            f.Vk[schluessel] = vkfb;
        }
        var werte = stackalloc float[8] { f.C0, f.C1, f.C2, f.C3, f.CTiefe, 0, 0, 0 };
        var rpbi = new RenderPassBeginInfo
        {
            SType = StRenderPassBeginInfo, RenderPass = rp, Framebuffer = vkfb, RenderArea = new Rect2D { Width = (uint)farbe.B, Height = (uint)farbe.H },
            ClearValueCount = tiefe is null ? 1u : 2u, PClearValues = werte,
        };
        ((delegate* unmanaged<nint, RenderPassBeginInfo*, uint, void>)G.F("vkCmdBeginRenderPass"))(cb, &rpbi, 0);
        farbe.Lage = LayoutColor;
        if (tiefe is not null)
        {
            tiefe.Lage = LayoutDepth;
        }
        f.ClearFarbe = false;
        f.ClearTiefe = false;
        _passAktiv = true;
        _passFb = f;
        _passPipeline = 0;
        _bereichNeu = true;
        _passB = farbe.B;
        _passH = farbe.H;
        return true;
    }

    private int _passB, _passH;

    private void PassEnde()
    {
        if (!_passAktiv)
        {
            return;
        }
        ((delegate* unmanaged<nint, void>)G.F("vkCmdEndRenderPass"))(G.Zeichnen);
        _passAktiv = false;
        _passFb = null;
    }

    /// <summary>Ein noch ausstehendes Loeschen ausfuehren (Bildspeicher wird gelesen oder abgegeben).</summary>
    private void Ausstehend(Bildspeicher f)
    {
        if (f.ClearFarbe || f.ClearTiefe)
        {
            PassFuer(f);
        }
    }

    private void Clear(int maske)
    {
        if (_bildspeicher.GetValueOrDefault(_drawFb) is not { } f)
        {
            return;
        }
        var farbe = (maske & 0x4000) != 0;
        var tiefe = (maske & 0x100) != 0 && _tiefeSchreiben;
        if (farbe)
        {
            (f.C0, f.C1, f.C2, f.C3) = (_c0, _c1, _c2, _c3);
        }
        if (tiefe)
        {
            f.CTiefe = _cTiefe;
        }
        if (_passAktiv && ReferenceEquals(_passFb, f))
        {
            var ca = stackalloc ClearAttachment[2];
            uint n = 0;
            if (farbe)
            {
                ca[n++] = new ClearAttachment { AspectMask = AspectColor, ColorAttachment = 0, W0 = _c0, W1 = _c1, W2 = _c2, W3 = _c3 };
            }
            if (tiefe && TiefeVon(f) is not null)
            {
                ca[n++] = new ClearAttachment { AspectMask = AspectDepth, W0 = _cTiefe };
            }
            if (n == 0)
            {
                return;
            }
            var rect = new ClearRect { Rect = new Rect2D { Width = (uint)_passB, Height = (uint)_passH }, LayerCount = 1 };
            ((delegate* unmanaged<nint, uint, ClearAttachment*, uint, ClearRect*, void>)G.F("vkCmdClearAttachments"))(G.Zeichnen, n, ca, 1, &rect);
            return;
        }
        f.ClearFarbe |= farbe;
        f.ClearTiefe |= tiefe && TiefeVon(f) is not null;
    }

    // ---- Zeichnen --------------------------------------------------------------------------------------------------------

    private static uint Topologie(int modus) => modus switch { 0 => 0u, 1 => 1u, 3 => 2u, 4 => 3u, 5 => 4u, 6 => 5u, _ => 3u };

    private static uint Eckformat(int groesse, int typ) => typ switch
    {
        0x1406 => groesse switch { 1 => 100u, 2 => 103u, 3 => 106u, _ => 109u },
        0x1401 => groesse == 4 ? 37u : 0u,
        _ => 0u,
    };

    private void DrawElements(int modus, int anzahl, int typ, nint indizes, int instanzen)
    {
        if (anzahl <= 0 || instanzen <= 0)
        {
            return;
        }
        if (AktProgramm is not { Daten: { } d } p || _bildspeicher.GetValueOrDefault(_drawFb) is not { } f)
        {
            GlFehlerSetzen(GlInvalidOperation);
            return;
        }
        var vao = AktVao;
        if (!_puffer.TryGetValue(vao.Index, out var ip))
        {
            GlFehlerSetzen(GlInvalidOperation);
            return;
        }
        // Eingaenge der Ecken (nach Lage im SPIR-V sortiert) und ihre Quellen
        var eingaenge = d.Eingaenge;
        var lagen = stackalloc uint[16];
        var quellen = stackalloc int[16];
        var n = 0;
        foreach (var (name, lage) in eingaenge.OrderBy(e => e.Value))
        {
            lagen[n] = lage;
            quellen[n] = p.Attribute.TryGetValue(name, out var gl) ? gl : (int)lage;
            n++;
            if (n == 16)
            {
                break;
            }
        }
        Span<ulong> e = stackalloc ulong[4];
        for (var i = 0; i < n; i++)
        {
            var a = vao.A[quellen[i]];
            var an = a.An && _puffer.ContainsKey(a.Puffer);
            var fmt = an ? Eckformat(a.Groesse, a.Typ) : 109u;
            var schritt = an ? (a.Schritt != 0 ? a.Schritt : a.Groesse * (a.Typ == 0x1406 ? 4 : 1)) : 0;
            var wert = (ulong)lagen[i] | ((ulong)fmt << 5) | ((ulong)schritt << 13) | ((a.Teiler > 0 && an ? 1UL : 0UL) << 29);
            e[i / 2] |= wert << (i % 2 * 32);
        }
        if (!PassFuer(f))
        {
            return;
        }
        var farbe = FarbeVon(f)!;
        var tiefe = TiefeVon(f);
        var zustand = (_tiefeTest ? 1 : 0) | (_tiefeSchreiben ? 2 : 0) | ((_tiefeFunk & 0xF) << 2) | ((int)Topologie(modus) << 6);
        var schluessel = new PipelineSchluessel(p.Id, e[0], e[1], e[2], e[3], zustand, farbe.Format, tiefe?.Format ?? 0);
        if (!_pipelines.TryGetValue(schluessel, out var pipe))
        {
            pipe = PipelineAnlegen(p, n, lagen, quellen, vao, zustand, farbe.Format, tiefe?.Format ?? 0, modus);
            _pipelines[schluessel] = pipe;
        }
        var cb = G.Zeichnen;
        if (_passPipeline != pipe)
        {
            ((delegate* unmanaged<nint, uint, ulong, void>)G.F("vkCmdBindPipeline"))(cb, 0, pipe);
            _passPipeline = pipe;
        }
        if (_bereichNeu)
        {
            var vp = new Viewport { X = _vx, Y = _vy, Width = _vb, Height = _vh, MinDepth = 0, MaxDepth = 1 };
            ((delegate* unmanaged<nint, uint, uint, Viewport*, void>)G.F("vkCmdSetViewport"))(cb, 0, 1, &vp);
            var sc = new Rect2D { Width = (uint)_passB, Height = (uint)_passH };
            ((delegate* unmanaged<nint, uint, uint, Rect2D*, void>)G.F("vkCmdSetScissor"))(cb, 0, 1, &sc);
            _bereichNeu = false;
        }
        // Uniforms in den Bereich des Abschnitts, Beschreibung mit Texturen
        var block = G.Bereich((ulong)p.Block.Length, 256, out var ubo, out var uboVersatz);
        p.Block.CopyTo(new Span<byte>(block, p.Block.Length));
        var satz = Beschreibung(p, ubo);
        var dyn = (uint)uboVersatz;
        ((delegate* unmanaged<nint, uint, ulong, uint, uint, ulong*, uint, uint*, void>)G.F("vkCmdBindDescriptorSets"))(cb, 0, p.Layout, 0, 1, &satz, 1, &dyn);
        var puffer = stackalloc ulong[16];
        var versatz = stackalloc ulong[16];
        for (var i = 0; i < n; i++)
        {
            var a = vao.A[quellen[i]];
            if (a.An && _puffer.TryGetValue(a.Puffer, out var vp))
            {
                var (b, v) = Lage(vp);
                puffer[i] = b;
                versatz[i] = v + (ulong)a.Versatz;
            }
            else
            {
                puffer[i] = _nullPuffer;
                versatz[i] = 0;
            }
        }
        ((delegate* unmanaged<nint, uint, uint, ulong*, ulong*, void>)G.F("vkCmdBindVertexBuffers"))(cb, 0, (uint)n, puffer, versatz);
        var (ib, iv) = Lage(ip);
        ((delegate* unmanaged<nint, ulong, ulong, uint, void>)G.F("vkCmdBindIndexBuffer"))(cb, ib, iv + (ulong)indizes, typ == 0x1403 ? 0u : 1u);
        ((delegate* unmanaged<nint, uint, uint, uint, int, uint, void>)G.F("vkCmdDrawIndexed"))(cb, (uint)anzahl, (uint)instanzen, 0, 0, 0);
    }

    private ulong Beschreibung(Programm p, ulong ubo)
    {
        if (_saetzeAbschnitt != G.AbschnittNummer)
        {
            _saetze.Clear();
            _saetzeAbschnitt = G.AbschnittNummer;
        }
        Span<ulong> sichten = stackalloc ulong[8];
        Span<ulong> sampler = stackalloc ulong[8];
        var zahl = Math.Min(p.Sampler.Count, 8);
        for (var i = 0; i < zahl; i++)
        {
            var feld = p.Sampler[i].Typ == "sampler2DArray";
            var einheit = Math.Clamp(p.Einheiten[i], 0, 31);
            var t = _texturen.GetValueOrDefault(_gebunden[einheit, feld ? 1 : 0]);
            if (t is null || t.Ziel != (feld ? Gl2DArray : Gl2D) || !Vollstaendig(t))
            {
                t = feld ? _leerFeld! : _leer2D!;
            }
            sichten[i] = t.A!.Sicht;
            sampler[i] = Sampler(t);
        }
        var schluessel = new SatzSchluessel(p.Id, ubo, sichten[0], sampler[0], sichten[1], sampler[1], sichten[2], sampler[2], sichten[3], sampler[3]);
        if (zahl <= 4 && _saetze.TryGetValue(schluessel, out var alt))
        {
            return alt;
        }
        var satz = G.Beschreibung(p.SatzLayout);
        var bi = new DescriptorBufferInfo { Buffer = ubo, Offset = 0, Range = (ulong)p.Block.Length };
        var ii = stackalloc DescriptorImageInfo[8];
        var w = stackalloc WriteDescriptorSet[9];
        w[0] = new WriteDescriptorSet { SType = StWriteDescriptorSet, DstSet = satz, DstBinding = 0, DescriptorCount = 1, DescriptorType = 8, PBufferInfo = &bi };
        for (var i = 0; i < zahl; i++)
        {
            ii[i] = new DescriptorImageInfo { Sampler = sampler[i], ImageView = sichten[i], ImageLayout = LayoutShaderRead };
            w[i + 1] = new WriteDescriptorSet
            {
                SType = StWriteDescriptorSet, DstSet = satz, DstBinding = (uint)p.Sampler[i].Bindung, DescriptorCount = 1, DescriptorType = 1, PImageInfo = &ii[i],
            };
        }
        ((delegate* unmanaged<nint, uint, WriteDescriptorSet*, uint, nint, void>)G.F("vkUpdateDescriptorSets"))(G.Geraet, (uint)(zahl + 1), w, 0, 0);
        if (zahl <= 4)
        {
            _saetze[schluessel] = satz;
        }
        return satz;
    }

    private ulong PipelineAnlegen(Programm p, int n, uint* lagen, int* quellen, Vao vao, int zustand, uint farbe, uint tiefe, int modus)
    {
        var bindungen = stackalloc VertexInputBindingDescription[16];
        var attribute = stackalloc VertexInputAttributeDescription[16];
        for (var i = 0; i < n; i++)
        {
            var a = vao.A[quellen[i]];
            var an = a.An && _puffer.ContainsKey(a.Puffer);
            var fmt = an ? Eckformat(a.Groesse, a.Typ) : 109u;
            if (fmt == 0)
            {
                throw new VulkanFehler("Eckformat nicht unterstuetzt (Typ " + a.Typ + ")");
            }
            var schritt = an ? (a.Schritt != 0 ? a.Schritt : a.Groesse * (a.Typ == 0x1406 ? 4 : 1)) : 0;
            bindungen[i] = new VertexInputBindingDescription { Binding = (uint)i, Stride = (uint)schritt, InputRate = a.Teiler > 0 && an ? 1u : 0u };
            attribute[i] = new VertexInputAttributeDescription { Location = lagen[i], Binding = (uint)i, Format = fmt, Offset = 0 };
        }
        var main = "main\0"u8;
        fixed (byte* name = main)
        {
            var stufen = stackalloc PipelineShaderStageCreateInfo[2];
            stufen[0] = new PipelineShaderStageCreateInfo { SType = StPipelineShaderStageCreateInfo, Stage = 1, Module = p.ModulEcke, PName = name };
            stufen[1] = new PipelineShaderStageCreateInfo { SType = StPipelineShaderStageCreateInfo, Stage = 0x10, Module = p.ModulPixel, PName = name };
            var vi = new PipelineVertexInputStateCreateInfo
            {
                SType = StPipelineVertexInputStateCreateInfo, VertexBindingDescriptionCount = (uint)n, PVertexBindingDescriptions = bindungen,
                VertexAttributeDescriptionCount = (uint)n, PVertexAttributeDescriptions = attribute,
            };
            var ia = new PipelineInputAssemblyStateCreateInfo { SType = StPipelineInputAssemblyStateCreateInfo, Topology = Topologie(modus) };
            var vps = new PipelineViewportStateCreateInfo { SType = StPipelineViewportStateCreateInfo, ViewportCount = 1, ScissorCount = 1 };
            var rs = new PipelineRasterizationStateCreateInfo { SType = StPipelineRasterizationStateCreateInfo, PolygonMode = 0, CullMode = 0, FrontFace = 0, LineWidth = 1 };
            var ms = new PipelineMultisampleStateCreateInfo { SType = StPipelineMultisampleStateCreateInfo, RasterizationSamples = 1 };
            var test = (zustand & 1) != 0;
            var ds = new PipelineDepthStencilStateCreateInfo
            {
                SType = StPipelineDepthStencilStateCreateInfo, DepthTestEnable = test ? 1u : 0u, DepthWriteEnable = test && (zustand & 2) != 0 ? 1u : 0u,
                DepthCompareOp = (uint)((zustand >> 2) & 0xF), MaxDepthBounds = 1,
            };
            var blend = new PipelineColorBlendAttachmentState { ColorWriteMask = 0xF };
            var cbs = new PipelineColorBlendStateCreateInfo { SType = StPipelineColorBlendStateCreateInfo, AttachmentCount = 1, PAttachments = &blend };
            var dyn = stackalloc uint[2] { 0, 1 };
            var dys = new PipelineDynamicStateCreateInfo { SType = StPipelineDynamicStateCreateInfo, DynamicStateCount = 2, PDynamicStates = dyn };
            var rp = Durchgang(farbe, tiefe, 0, 0, LayoutColor, LayoutDepth);
            var gpci = new GraphicsPipelineCreateInfo
            {
                SType = StGraphicsPipelineCreateInfo, StageCount = 2, PStages = stufen, PVertexInputState = &vi, PInputAssemblyState = &ia, PViewportState = &vps,
                PRasterizationState = &rs, PMultisampleState = &ms, PDepthStencilState = tiefe != 0 ? (nint)(&ds) : 0, PColorBlendState = &cbs,
                PDynamicState = (nint)(&dys), Layout = p.Layout, RenderPass = rp, BasePipelineIndex = -1,
            };
            ulong pipe;
            P(((delegate* unmanaged<nint, ulong, uint, GraphicsPipelineCreateInfo*, nint, ulong*, int>)G.F("vkCreateGraphicsPipelines"))(
                G.Geraet, _pipelineSpeicher, 1, &gpci, 0, &pipe), "vkCreateGraphicsPipelines");
            return pipe;
        }
    }

    // ---- Strecken, Lesen, Abgeben ----------------------------------------------------------------------------------------

    private void Blit(int sx0, int sy0, int sx1, int sy1, int dx0, int dy0, int dx1, int dy1, int maske, int filter)
    {
        if ((maske & 0x4000) == 0)
        {
            return;
        }
        if (_bildspeicher.GetValueOrDefault(_readFb) is not { } qf || _bildspeicher.GetValueOrDefault(_drawFb) is not { } zf
            || FarbeVon(qf) is not { } q || FarbeVon(zf) is not { } z)
        {
            GlFehlerSetzen(GlInvalidOperation);
            return;
        }
        Ausstehend(qf);
        Ausstehend(zf);
        PassEnde();
        var cb = G.Zeichnen;
        Uebergang(cb, q, LayoutTransferSrc, AspectColor);
        Uebergang(cb, z, LayoutTransferDst, AspectColor);
        var blit = new ImageBlit
        {
            SrcSubresource = new ImageSubresourceLayers { AspectMask = AspectColor, LayerCount = 1 }, Sx0 = sx0, Sy0 = sy0, Sx1 = sx1, Sy1 = sy1, Sz1 = 1,
            DstSubresource = new ImageSubresourceLayers { AspectMask = AspectColor, LayerCount = 1 }, Dx0 = dx0, Dy0 = dy0, Dx1 = dx1, Dy1 = dy1, Dz1 = 1,
        };
        ((delegate* unmanaged<nint, ulong, uint, ulong, uint, uint, ImageBlit*, uint, void>)G.F("vkCmdBlitImage"))(
            cb, q.Bild, LayoutTransferSrc, z.Bild, LayoutTransferDst, 1, &blit, filter == 0x2600 ? 0u : 1u);
    }

    private void ReadPixels(int x, int y, int b, int h, int format, int typ, byte* ziel)
    {
        if (_bildspeicher.GetValueOrDefault(_readFb) is not { } f || FarbeVon(f) is not { } a || format != 0x1908 || typ != 0x1401 || b <= 0 || h <= 0)
        {
            GlFehlerSetzen(GlInvalidOperation);
            return;
        }
        Ausstehend(f);
        PassEnde();
        var cb = G.Zeichnen;
        Uebergang(cb, a, LayoutTransferSrc, AspectColor);
        var groesse = (ulong)b * (ulong)h * 4;
        var bereich = G.Bereich(groesse, 16, out var puffer, out var versatz);
        var kopie = new BufferImageCopy { BufferOffset = versatz, AspectMask = AspectColor, LayerCount = 1, X = x, Y = y, W = (uint)b, H = (uint)h, D = 1 };
        ((delegate* unmanaged<nint, ulong, uint, ulong, uint, BufferImageCopy*, void>)G.F("vkCmdCopyImageToBuffer"))(cb, a.Bild, LayoutTransferSrc, puffer, 1, &kopie);
        Sperre(cb);
        G.AllesFertig();
        Buffer.MemoryCopy(bereich, ziel, (long)groesse, (long)groesse);
        if (a.Format == FmtBgra8)
        {
            for (ulong i = 0; i < groesse; i += 4)
            {
                (ziel[i], ziel[i + 2]) = (ziel[i + 2], ziel[i]);
            }
        }
    }

    /// <summary>
    /// Ring: Bild fertig. Loeschen nachholen, Durchgang schliessen, Bild an die Oberflaeche abgeben (Lage <paramref name="lage"/>,
    /// Besitz an <paramref name="familie"/>), alles abschicken. Rueckgabe: Nummer des Abschnitts (darauf wartet der Ring).
    /// </summary>
    public ulong Abgeben(int fb, uint lage, uint familie, ulong kopiePuffer = 0, ulong kopieVersatz = 0)
    {
        lock (_sperre)
        {
            if (Fehler is not null)
            {
                throw new VulkanFehler(Fehler);
            }
            try
            {
                if (_bildspeicher.GetValueOrDefault(fb) is { } f)
                {
                    Ausstehend(f);
                }
                PassEnde();
                var nummer = G.Abschicken(cb =>
                {
                    var a = _bildspeicher.GetValueOrDefault(fb) is { } f2 ? FarbeVon(f2) : null;
                    if (a is not null && kopiePuffer != 0)
                    {
                        // Kopie-Weg: Bild in den sichtbaren Puffer des Rings kopieren (die Oberflaeche laedt es in ihre Textur)
                        Uebergang(cb, a, LayoutTransferSrc, AspectColor);
                        var kopie = new BufferImageCopy { BufferOffset = kopieVersatz, AspectMask = AspectColor, LayerCount = 1, W = (uint)a.B, H = (uint)a.H, D = 1 };
                        ((delegate* unmanaged<nint, ulong, uint, ulong, uint, BufferImageCopy*, void>)G.F("vkCmdCopyImageToBuffer"))(cb, a.Bild, LayoutTransferSrc, kopiePuffer, 1, &kopie);
                        var mb = new MemoryBarrier { SType = StMemoryBarrier, SrcAccessMask = AccTransferWrite, DstAccessMask = AccHostRead };
                        ((delegate* unmanaged<nint, uint, uint, uint, uint, MemoryBarrier*, uint, nint, uint, nint, void>)G.F("vkCmdPipelineBarrier"))(
                            cb, StufeTransfer, StufeHost, 0, 1, &mb, 0, 0, 0, 0);
                        a.Lage = LayoutUndefined;
                    }
                    else if (a is not null)
                    {
                        var bar = new ImageMemoryBarrier
                        {
                            SType = StImageMemoryBarrier, SrcAccessMask = Zugriff(a.Lage), DstAccessMask = 0, OldLayout = a.Lage,
                            NewLayout = lage, SrcQueueFamilyIndex = familie == QueueFamilyIgnored ? QueueFamilyIgnored : G.Familie,
                            DstQueueFamilyIndex = familie, Image = a.Bild,
                            SubresourceRange = new ImageSubresourceRange { AspectMask = AspectColor, LevelCount = 1, LayerCount = 1 },
                        };
                        ((delegate* unmanaged<nint, uint, uint, uint, uint, nint, uint, nint, uint, ImageMemoryBarrier*, void>)G.F("vkCmdPipelineBarrier"))(
                            cb, StufeAlle, StufeAlle, 0, 0, 0, 0, 0, 1, &bar);
                        // naechstes Bild beginnt neu (das Bild wird ganz geloescht oder ganz ueberschrieben)
                        a.Lage = LayoutUndefined;
                    }
                });
                _passPipeline = 0;
                return nummer;
            }
            catch (Exception ex)
            {
                Kaputt(ex);
                throw new VulkanFehler(Fehler!);
            }
        }
    }

    /// <summary>Lese-Probe fuer das erste Bild: Bildpunkte eines Ring-Bilds (RGBA, Zeile 0 unten) ueber Vulkan lesen.</summary>
    public byte[] Lesen(int fb, int x, int y, int b, int h)
    {
        lock (_sperre)
        {
            var alt = _readFb;
            _readFb = fb;
            var daten = new byte[b * h * 4];
            fixed (byte* p = daten)
            {
                ReadPixels(x, y, b, h, 0x1908, 0x1401, p);
            }
            _readFb = alt;
            if (Fehler is not null)
            {
                throw new VulkanFehler(Fehler);
            }
            return daten;
        }
    }

    private void AllesFrei()
    {
        var f = (delegate* unmanaged<nint, ulong, nint, void>)G.F("vkDestroyPipeline");
        foreach (var p in _pipelines.Values)
        {
            f(G.Geraet, p, 0);
        }
        _pipelines.Clear();
        foreach (var p in _programme.Values)
        {
            ProgrammFrei(p);
        }
        foreach (var rp in _paesse.Values)
        {
            ((delegate* unmanaged<nint, ulong, nint, void>)G.F("vkDestroyRenderPass"))(G.Geraet, rp, 0);
        }
        _paesse.Clear();
        foreach (var s in _sampler.Values)
        {
            ((delegate* unmanaged<nint, ulong, nint, void>)G.F("vkDestroySampler"))(G.Geraet, s, 0);
        }
        _sampler.Clear();
        foreach (var fb in _bildspeicher.Values)
        {
            BildspeicherVkFrei(fb);
        }
        foreach (var t in _texturen.Values.Concat([_leer2D!, _leerFeld!]))
        {
            if (t is not null)
            {
                TexturLeeren(t);
            }
        }
        foreach (var r in _renderspeicher.Values)
        {
            if (r.A is { } a)
            {
                G.BildWeg(a.Bild, a.Sicht, r.Speicher);
            }
        }
        foreach (var p in _puffer.Values)
        {
            if (p.Speicher is not null)
            {
                G.PufferWeg(p.VkPuffer, p.Speicher);
            }
        }
        if (_nullSpeicher is not null)
        {
            G.PufferWeg(_nullPuffer, _nullSpeicher);
        }
        if (_pipelineSpeicher != 0)
        {
            ((delegate* unmanaged<nint, ulong, nint, void>)G.F("vkDestroyPipelineCache"))(G.Geraet, _pipelineSpeicher, 0);
            _pipelineSpeicher = 0;
        }
        _texturen.Clear();
        _renderspeicher.Clear();
        _puffer.Clear();
        _bildspeicher.Clear();
        _programme.Clear();
    }
}
