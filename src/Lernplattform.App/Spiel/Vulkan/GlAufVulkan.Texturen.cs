using static Lernplattform.Spiel.VulkanRoh;

namespace Lernplattform.Spiel.Vulkan;

/// <summary>Welle Grafik G4b: Texturen, Renderspeicher und Bildspeicher der Zeichen-Schicht.</summary>
internal sealed unsafe partial class GlAufVulkan
{
    private const int Gl2D = 0x0DE1, Gl2DArray = 0x8C1A;

    internal sealed class Stufe
    {
        public int B, H, D;
        public uint Format;
    }

    internal sealed class Textur
    {
        public int Ziel;
        public readonly List<Stufe?> Stufen = [];
        public Anhang? A;
        public Speicherstueck? Speicher;
        public uint Stufenzahl;
        public int Min = 0x2702, Mag = 0x2601, WrapS = 0x2901, WrapT = 0x2901, MaxStufe = 1000, Aniso = 1;
        public bool Angelegt;
        public ulong SichtAlle;
    }

    /// <summary>Format nach (internes Format, Format, Typ): Vulkan-Format, Byte je Bildpunkt (0 = gepackt), Blockgroesse.</summary>
    private (uint Vk, int Bpp, int Block, int BlockBytes) Formatwahl(int intern)
    {
        return intern switch
        {
            0x8058 or 0x1908 => (FmtRgba8, 4, 1, 4),
            0x822B or 0x8227 => (FmtRg8, 2, 1, 2),
            0x8229 or 0x1903 => (FmtR8, 1, 1, 1),
            0x83F0 when G.Bc => (FmtBc1Rgb, 0, 4, 8),
            0x8DBD when G.Bc => (FmtBc5, 0, 4, 16),
            0x93B4 when G.Astc => (FmtAstc6x6, 0, 6, 16),
            _ => (0, 0, 0, 0),
        };
    }

    private static int Blockgroesse(uint vk) => vk switch { FmtBc1Rgb or FmtBc5 => 4, FmtAstc6x6 => 6, _ => 1 };

    private static int Blockbytes(uint vk) => vk switch { FmtBc1Rgb => 8, FmtBc5 or FmtAstc6x6 => 16, FmtRgba8 or FmtBgra8 => 4, FmtRg8 => 2, _ => 1 };

    private int Slot(int ziel) => ziel == Gl2DArray ? 1 : 0;

    private Textur? Gebunden(int ziel) => _texturen.GetValueOrDefault(_gebunden[_einheit, Slot(ziel)]);

    private void GenTextures(int n, int* ids)
    {
        for (var i = 0; i < n; i++)
        {
            var id = NeueId();
            _texturen[id] = new Textur();
            ids[i] = id;
        }
    }

    private void DeleteTextures(int n, int* ids)
    {
        for (var i = 0; i < n; i++)
        {
            if (_texturen.Remove(ids[i], out var t))
            {
                TexturLeeren(t);
            }
            for (var e = 0; e < 32; e++)
            {
                for (var s = 0; s < 2; s++)
                {
                    if (_gebunden[e, s] == ids[i])
                    {
                        _gebunden[e, s] = 0;
                    }
                }
            }
        }
    }

    private void TexturLeeren(Textur t)
    {
        if (t.A is { } a)
        {
            if (t.SichtAlle != 0 && t.SichtAlle != a.Sicht)
            {
                var s2 = t.SichtAlle;
                G.Spaeter(() => ((delegate* unmanaged<nint, ulong, nint, void>)G.F("vkDestroyImageView"))(G.Geraet, s2, 0));
            }
            G.BildWeg(a.Bild, a.Sicht, t.Speicher);
            t.A = null;
            t.Speicher = null;
            t.SichtAlle = 0;
        }
        t.Angelegt = false;
    }

    private void BindTexture(int ziel, int id)
    {
        if (ziel != Gl2D && ziel != Gl2DArray)
        {
            GlFehlerSetzen(GlInvalidEnum);
            return;
        }
        if (id != 0 && _texturen.TryGetValue(id, out var t) && t.Ziel == 0)
        {
            t.Ziel = ziel;
        }
        _gebunden[_einheit, Slot(ziel)] = id;
    }

    private void TexParameteri(int ziel, int was, int wert)
    {
        if (Gebunden(ziel) is not { } t)
        {
            return;
        }
        switch (was)
        {
            case 0x2801: t.Min = wert; break;
            case 0x2800: t.Mag = wert; break;
            case 0x2802: t.WrapS = wert; break;
            case 0x2803: t.WrapT = wert; break;
            case 0x813D: t.MaxStufe = wert; break;
            case 0x84FE:
                if (!G.Anisotropie)
                {
                    GlFehlerSetzen(GlInvalidEnum);
                    return;
                }
                t.Aniso = Math.Clamp(wert, 1, 16);
                break;
        }
    }

    /// <summary>Eine Stufe festlegen (TexImage2D/3D, CompressedTexImage3D); mit Daten gleich hochladen.</summary>
    private void Festlegen(int ziel, int stufe, int intern, int b, int h, int d, void* daten, int bytes, bool gepackt)
    {
        if (Gebunden(ziel) is not { } t || stufe < 0 || stufe > 16)
        {
            GlFehlerSetzen(GlInvalidOperation);
            return;
        }
        var f = Formatwahl(intern);
        if (f.Vk == 0 || (G.Formatmerkmale(f.Vk) & FormatSampled) == 0 || (gepackt != (f.Bpp == 0)))
        {
            GlFehlerSetzen(GlInvalidEnum);
            return;
        }
        t.Ziel = ziel;
        while (t.Stufen.Count <= stufe)
        {
            t.Stufen.Add(null);
        }
        var neu = new Stufe { B = b, H = h, D = d, Format = f.Vk };
        var alt = t.Stufen[stufe];
        if (t.Angelegt && (alt is null || alt.B != b || alt.H != h || alt.D != d || alt.Format != f.Vk))
        {
            // neu festgelegt: Bild neu anlegen (wie OpenGL, aber der Inhalt anderer Stufen ist danach leer)
            TexturLeeren(t);
        }
        t.Stufen[stufe] = neu;
        if (daten != null)
        {
            Hochladen(t, stufe, 0, 0, 0, b, h, d, daten, bytes);
        }
    }

    /// <summary>Bild zur Textur anlegen (alle zusammenhaengend festgelegten Stufen ab 0).</summary>
    private bool Anlegen(Textur t)
    {
        if (t.Angelegt)
        {
            return true;
        }
        if (t.Stufen.Count == 0 || t.Stufen[0] is not { } s0)
        {
            return false;
        }
        uint stufen = 1;
        while (stufen < t.Stufen.Count && t.Stufen[(int)stufen] is { } s && s.Format == s0.Format
            && s.B == Math.Max(1, s0.B >> (int)stufen) && s.H == Math.Max(1, s0.H >> (int)stufen) && s.D == s0.D)
        {
            stufen++;
        }
        var schichten = (uint)Math.Max(1, s0.D);
        var ici = new ImageCreateInfo
        {
            ImageType = 1, Format = s0.Format, W = (uint)s0.B, H = (uint)s0.H, D = 1, MipLevels = stufen, ArrayLayers = schichten, Samples = 1,
            Tiling = 0, Usage = ImgSampled | ImgTransferDst,
        };
        var (bild, speicher) = G.Bild(ici);
        var art = t.Ziel == Gl2DArray ? 5u : 1u;
        var sicht = G.Sicht(bild, s0.Format, art, AspectColor, stufen, schichten);
        t.A = new Anhang { Bild = bild, Sicht = sicht, Format = s0.Format, B = s0.B, H = s0.H, Lage = LayoutUndefined };
        t.Speicher = speicher;
        t.Stufenzahl = stufen;
        t.Angelegt = true;
        // gleich lesbar machen (ohne Inhalt ist der Inhalt unbestimmt, wie bei OpenGL)
        Uebergang(G.Hoch, t.A, LayoutShaderRead, AspectColor, stufen, schichten);
        return true;
    }

    /// <summary>Daten einer Stufe (Ausschnitt) hochladen: ueber den Bereich in die Textur.</summary>
    private void Hochladen(Textur t, int stufe, int x, int y, int z, int b, int h, int d, void* daten, int bytes)
    {
        if (!Anlegen(t) || stufe >= t.Stufenzahl)
        {
            GlFehlerSetzen(GlInvalidOperation);
            return;
        }
        var a = t.A!;
        var block = Blockgroesse(a.Format);
        var bb = Blockbytes(a.Format);
        var zeilen = (h + block - 1) / block;
        var zeileEng = (b + block - 1) / block * bb;
        // OpenGL-Zeilen sind auf GL_UNPACK_ALIGNMENT ausgerichtet (nur ungepackt), Vulkan liest eng
        var zeileGl = block == 1 ? (zeileEng + _ausrichtung - 1) / _ausrichtung * _ausrichtung : zeileEng;
        var groesse = (ulong)zeileEng * (ulong)zeilen * (ulong)Math.Max(1, d);
        var ziel = G.Bereich(groesse, 16, out var puffer, out var versatz);
        var q = (byte*)daten;
        for (var s = 0; s < Math.Max(1, d); s++)
        {
            for (var r = 0; r < zeilen; r++)
            {
                Buffer.MemoryCopy(q + (((long)s * zeilen) + r) * zeileGl, ziel + ((((long)s * zeilen) + r) * zeileEng), zeileEng, zeileEng);
            }
        }
        var schichten = (uint)Math.Max(1, t.Stufen[0]!.D);
        var cb = G.Hoch;
        Uebergang(cb, a, LayoutTransferDst, AspectColor, t.Stufenzahl, schichten);
        var kopie = new BufferImageCopy
        {
            BufferOffset = versatz, AspectMask = AspectColor, MipLevel = (uint)stufe, BaseArrayLayer = (uint)z, LayerCount = (uint)Math.Max(1, d),
            X = x, Y = y, W = (uint)b, H = (uint)h, D = 1,
        };
        if (t.Ziel != Gl2DArray)
        {
            kopie.BaseArrayLayer = 0;
            kopie.LayerCount = 1;
        }
        ((delegate* unmanaged<nint, ulong, ulong, uint, uint, BufferImageCopy*, void>)G.F("vkCmdCopyBufferToImage"))(cb, puffer, a.Bild, LayoutTransferDst, 1, &kopie);
        Uebergang(cb, a, LayoutShaderRead, AspectColor, t.Stufenzahl, schichten);
        _ = bytes;
    }

    private void TexSub(int ziel, int stufe, int x, int y, int z, int b, int h, int d, void* daten, int bytes)
    {
        if (Gebunden(ziel) is not { } t || daten == null)
        {
            GlFehlerSetzen(GlInvalidOperation);
            return;
        }
        Hochladen(t, stufe, x, y, z, b, h, d, daten, bytes);
    }

    /// <summary>Bildlage wechseln (mit Barriere); <paramref name="cb"/> = Befehle, in die die Barriere kommt.</summary>
    internal void Uebergang(nint cb, Anhang a, uint neu, uint aspekt, uint stufen = 1, uint schichten = 1)
    {
        if (a.Lage == neu && neu != LayoutTransferDst)
        {
            return;
        }
        var b = new ImageMemoryBarrier
        {
            SType = StImageMemoryBarrier, SrcAccessMask = Zugriff(a.Lage), DstAccessMask = Zugriff(neu), OldLayout = a.Lage, NewLayout = neu,
            SrcQueueFamilyIndex = QueueFamilyIgnored, DstQueueFamilyIndex = QueueFamilyIgnored, Image = a.Bild,
            SubresourceRange = new ImageSubresourceRange { AspectMask = aspekt, LevelCount = stufen, LayerCount = schichten },
        };
        ((delegate* unmanaged<nint, uint, uint, uint, uint, nint, uint, nint, uint, ImageMemoryBarrier*, void>)G.F("vkCmdPipelineBarrier"))(
            cb, StufeAlle, StufeAlle, 0, 0, 0, 0, 0, 1, &b);
        a.Lage = neu;
    }

    private static uint Zugriff(uint lage) => lage switch
    {
        LayoutColor => AccColorRead | AccColorWrite,
        LayoutDepth => AccDepthRead | AccDepthWrite,
        LayoutShaderRead => AccShaderRead,
        LayoutTransferSrc => AccTransferRead,
        LayoutTransferDst => AccTransferWrite,
        LayoutGeneral => AccMemoryRead | AccMemoryWrite,
        _ => 0,
    };

    // ---- Sampler ---------------------------------------------------------------------------------------------------------

    private readonly Dictionary<(int, int, int, int, int, bool), ulong> _sampler = [];

    private ulong Sampler(Textur t)
    {
        var mip = t.Min is >= 0x2700 and <= 0x2703;
        var schluessel = (t.Min, t.Mag, t.WrapS, t.WrapT, t.Aniso, mip && t.Stufenzahl > 1);
        if (_sampler.TryGetValue(schluessel, out var s))
        {
            return s;
        }
        static uint Wrap(int w) => w switch { 0x812F => 2u, 0x8370 => 1u, _ => 0u };
        var minLinear = t.Min is 0x2601 or 0x2701 or 0x2703;
        var sci = new SamplerCreateInfo
        {
            SType = StSamplerCreateInfo, MagFilter = t.Mag == 0x2600 ? 0u : 1u, MinFilter = minLinear ? 1u : 0u,
            MipmapMode = t.Min is 0x2702 or 0x2703 ? 1u : 0u, AddressModeU = Wrap(t.WrapS), AddressModeV = Wrap(t.WrapT), AddressModeW = 0,
            AnisotropyEnable = t.Aniso > 1 && G.Anisotropie ? 1u : 0u, MaxAnisotropy = t.Aniso, MinLod = 0,
            // ohne Mipmap-Filter liest OpenGL nur Stufe 0 (Vulkan: maxLod 0,25 wie in der Vulkan-Beschreibung empfohlen)
            MaxLod = mip ? Math.Min(t.MaxStufe, 1000) : 0.25f,
        };
        P(((delegate* unmanaged<nint, SamplerCreateInfo*, nint, ulong*, int>)G.F("vkCreateSampler"))(G.Geraet, &sci, 0, &s), "vkCreateSampler");
        _sampler[schluessel] = s;
        return s;
    }

    private void P(int rc, string was) => G.P(rc, was);

    /// <summary>Ist die Textur vollstaendig (sonst liest OpenGL schwarz)? Mit Mipmap-Filter braucht sie alle Stufen bis 1x1.</summary>
    private bool Vollstaendig(Textur t)
    {
        if (!Anlegen(t))
        {
            return false;
        }
        if (t.Min is >= 0x2700 and <= 0x2703)
        {
            var s0 = t.Stufen[0]!;
            var noetig = 1;
            var groesst = Math.Max(s0.B, s0.H);
            while (groesst > 1)
            {
                groesst >>= 1;
                noetig++;
            }
            noetig = Math.Min(noetig, t.MaxStufe + 1);
            return t.Stufenzahl >= noetig;
        }
        return true;
    }

    // ---- Renderspeicher und Bildspeicher ---------------------------------------------------------------------------------

    private void GenRenderbuffers(int n, int* ids)
    {
        for (var i = 0; i < n; i++)
        {
            var id = NeueId();
            _renderspeicher[id] = new Renderspeicher();
            ids[i] = id;
        }
    }

    private void DeleteRenderbuffers(int n, int* ids)
    {
        for (var i = 0; i < n; i++)
        {
            if (_renderspeicher.Remove(ids[i], out var r) && r.A is { } a)
            {
                G.BildWeg(a.Bild, a.Sicht, r.Speicher);
            }
        }
    }

    private void RenderbufferStorage(int intern, int b, int h)
    {
        if (!_renderspeicher.TryGetValue(_rb, out var r))
        {
            GlFehlerSetzen(GlInvalidOperation);
            return;
        }
        if (r.A is { } alt)
        {
            G.BildWeg(alt.Bild, alt.Sicht, r.Speicher);
        }
        var tiefe = intern is 0x81A5 or 0x81A6 or 0x81A7 or 0x1902 or 0x8CAC or 0x88F0;
        var format = tiefe ? G.Tiefenformat : intern is 0x8058 or 0x1908 ? FmtRgba8 : 0u;
        if (format == 0)
        {
            GlFehlerSetzen(GlInvalidEnum);
            return;
        }
        var ici = new ImageCreateInfo
        {
            ImageType = 1, Format = format, W = (uint)Math.Max(1, b), H = (uint)Math.Max(1, h), D = 1, MipLevels = 1, ArrayLayers = 1, Samples = 1,
            Usage = tiefe ? ImgDepth : ImgColor | ImgTransferSrc | ImgTransferDst | ImgSampled,
        };
        var (bild, speicher) = G.Bild(ici);
        var aspekt = tiefe ? AspectDepth : AspectColor;
        r.A = new Anhang
        {
            Bild = bild, Sicht = G.Sicht(bild, format, 1, aspekt, 1, 1), Format = format, B = b, H = h, Lage = LayoutUndefined, Tiefe = tiefe,
            Erzeugung = NeueId(),
        };
        r.Speicher = speicher;
    }

    private void GenFramebuffers(int n, int* ids)
    {
        for (var i = 0; i < n; i++)
        {
            var id = NeueId();
            _bildspeicher[id] = new Bildspeicher();
            ids[i] = id;
        }
    }

    private void DeleteFramebuffers(int n, int* ids)
    {
        for (var i = 0; i < n; i++)
        {
            if (_bildspeicher.Remove(ids[i], out var f))
            {
                if (ReferenceEquals(_passFb, f))
                {
                    PassEnde();
                }
                BildspeicherVkFrei(f);
            }
            if (_drawFb == ids[i])
            {
                _drawFb = 0;
            }
            if (_readFb == ids[i])
            {
                _readFb = 0;
            }
        }
    }

    private void BildspeicherVkFrei(Bildspeicher f)
    {
        foreach (var vk in f.Vk.Values)
        {
            var v = vk;
            G.Spaeter(() => ((delegate* unmanaged<nint, ulong, nint, void>)G.F("vkDestroyFramebuffer"))(G.Geraet, v, 0));
        }
        f.Vk.Clear();
    }

    private void BindFramebuffer(int ziel, int id)
    {
        if (ziel is 0x8D40 or 0x8CA9)
        {
            _drawFb = id;
        }
        if (ziel is 0x8D40 or 0x8CA8)
        {
            _readFb = id;
        }
    }

    private Bildspeicher? FbZiel(int ziel) => _bildspeicher.GetValueOrDefault(ziel == 0x8CA8 ? _readFb : _drawFb);

    private void FramebufferRenderbuffer(int ziel, int anhang, int rb)
    {
        if (FbZiel(ziel) is not { } f)
        {
            GlFehlerSetzen(GlInvalidOperation);
            return;
        }
        if (anhang == 0x8CE0)
        {
            (f.FarbeArt, f.Farbe, f.Fremd) = (rb == 0 ? 0 : 2, rb, null);
        }
        else if (anhang is 0x8D00 or 0x821A)
        {
            (f.TiefeArt, f.Tiefe) = (rb == 0 ? 0 : 2, rb);
        }
    }

    private void FramebufferTexture2D(int ziel, int anhang, int textur)
    {
        if (FbZiel(ziel) is not { } f)
        {
            GlFehlerSetzen(GlInvalidOperation);
            return;
        }
        if (anhang == 0x8CE0)
        {
            (f.FarbeArt, f.Farbe, f.Fremd) = (textur == 0 ? 0 : 1, textur, null);
        }
    }

    private Anhang? FarbeVon(Bildspeicher f) => f.FarbeArt switch
    {
        1 => _texturen.GetValueOrDefault(f.Farbe)?.A,
        2 => _renderspeicher.GetValueOrDefault(f.Farbe)?.A,
        3 => f.Fremd,
        _ => null,
    };

    private Anhang? TiefeVon(Bildspeicher f) => f.TiefeArt == 2 ? _renderspeicher.GetValueOrDefault(f.Tiefe)?.A : null;

    private int CheckFramebufferStatus(int ziel) =>
        FbZiel(ziel) is { } f && FarbeVon(f) is not null ? 0x8CD5 : 0x8CD7;

    private void GetFramebufferAttachmentParameteriv(int ziel, int anhang, int was, int* wert)
    {
        *wert = 0;
        if (FbZiel(ziel) is not { } f)
        {
            return;
        }
        var a = anhang is 0x8D00 or 0x1801 ? TiefeVon(f) : FarbeVon(f);
        if (a is null)
        {
            return;
        }
        *wert = was switch
        {
            0x8CD0 => anhang is 0x8D00 or 0x1801 || f.FarbeArt == 2 ? 0x8D41 : 0x1702,
            0x8216 => a.Format == FmtD16 ? 16 : a.Format == FmtD32 ? 32 : 24,
            0x8212 or 0x8213 or 0x8214 or 0x8215 => a.Tiefe ? 0 : 8,
            _ => 0,
        };
    }

    // ---- Fremde Bilder (Ring) --------------------------------------------------------------------------------------------

    /// <summary>
    /// Bildspeicher fuer ein fremdes Farbbild (Ring-Bild, geteilt mit der Oberflaeche) mit einer Tiefe dieser Schicht.
    /// Rueckgabe: Nummer des Bildspeichers fuer den 3D-Teil.
    /// </summary>
    public int Ringbildspeicher(Anhang farbe)
    {
        lock (_sperre)
        {
            var tiefe = RingTiefe(farbe.B, farbe.H);
            var id = NeueId();
            _bildspeicher[id] = new Bildspeicher { FarbeArt = 3, Fremd = farbe, TiefeArt = 2, Tiefe = tiefe };
            return id;
        }
    }

    /// <summary>Ring-Bildspeicher freigeben.</summary>
    public void RingbildspeicherWeg(int id)
    {
        lock (_sperre)
        {
            var ids = stackalloc int[1] { id };
            DeleteFramebuffers(1, ids);
        }
    }

    private int _ringTiefe;
    private (int B, int H) _ringTiefeGroesse;

    private int RingTiefe(int b, int h)
    {
        if (_ringTiefe != 0 && _ringTiefeGroesse == (b, h))
        {
            return _ringTiefe;
        }
        if (_ringTiefe != 0)
        {
            var weg = stackalloc int[1] { _ringTiefe };
            DeleteRenderbuffers(1, weg);
        }
        int id;
        GenRenderbuffers(1, &id);
        var alt = _rb;
        _rb = id;
        RenderbufferStorage(0x81A6, b, h);
        _rb = alt;
        _ringTiefe = id;
        _ringTiefeGroesse = (b, h);
        return id;
    }

    /// <summary>Ring: ein fremd angelegtes Bild (geteilt mit der Oberflaeche) als Farbziel; Sicht legt die Schicht an.</summary>
    public Anhang Fremd(ulong bild, uint format, int b, int h)
    {
        lock (_sperre)
        {
            var sicht = G.Sicht(bild, format, 1, AspectColor, 1, 1);
            return new Anhang { Bild = bild, Sicht = sicht, Format = format, B = b, H = h, Lage = LayoutUndefined, Erzeugung = NeueId() };
        }
    }

    /// <summary>Ring: fremdes Bild freigeben, wenn die Grafikkarte damit fertig ist (danach <paramref name="danach"/>).</summary>
    public void FremdWeg(Anhang a, ulong speicher, Action? danach = null)
    {
        lock (_sperre)
        {
            G.BildWeg(a.Bild, a.Sicht, null, speicher);
            if (danach is not null)
            {
                G.Spaeter(danach);
            }
        }
    }
}
