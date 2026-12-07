using static Lernplattform.Spiel.VulkanRoh;

namespace Lernplattform.Spiel.Vulkan;

/// <summary>Ein Stueck Grafikspeicher (aus einem Block oder eigen).</summary>
internal sealed class Speicherstueck
{
    public ulong Speicher;
    public ulong Versatz;
    public ulong Groesse;
    public unsafe byte* Zeiger;
    public VulkanGeraet.Block? Block;
}

/// <summary>
/// Welle Grafik G4b: Speicher, Puffer, Bilder und Abschnitte. Speicher kommt aus Bloecken zu 64 MB (viele Netze, aber Treiber
/// erlauben oft nur 4096 Zuteilungen); Puffer und Bilder liegen in getrennten Bloecken (keine Granularitaets-Konflikte).
/// Freigaben warten, bis die Grafikkarte den Abschnitt fertig hat, in dem das Stueck zuletzt benutzt sein konnte.
/// </summary>
internal sealed unsafe partial class VulkanGeraet
{
    private const ulong Blockgroesse = 64UL << 20;

    internal sealed class Block
    {
        public ulong Speicher;
        public ulong Groesse;
        public int Art;
        public bool Bild;
        public unsafe byte* Zeiger;
        public readonly List<(ulong Von, ulong Groesse)> Frei = [];
    }

    private readonly List<Block> _bloecke = [];
    private readonly List<(ulong Abschnitt, Action Tun)> _spaeter = [];

    private ulong Zuteilen(ulong groesse, int art, nint pNext = 0)
    {
        var mai = new MemoryAllocateInfo { SType = StMemoryAllocateInfo, PNext = pNext, AllocationSize = groesse, MemoryTypeIndex = (uint)art };
        ulong mem;
        P(((delegate* unmanaged<nint, MemoryAllocateInfo*, nint, ulong*, int>)F("vkAllocateMemory"))(Geraet, &mai, 0, &mem), "vkAllocateMemory");
        return mem;
    }

    private byte* Abbilden(ulong mem)
    {
        void* p;
        P(((delegate* unmanaged<nint, ulong, ulong, ulong, uint, void**, int>)F("vkMapMemory"))(Geraet, mem, 0, ~0UL, 0, &p), "vkMapMemory");
        return (byte*)p;
    }

    /// <summary>Speicher fuer Anforderungen <paramref name="anf"/> mit Merkmalen <paramref name="will"/> (aus einem Block).</summary>
    public Speicherstueck Holen(MemoryRequirements anf, uint will, bool bild, uint lieber = 0)
    {
        var art = Speicherart(anf.MemoryTypeBits, will, lieber);
        if (art < 0)
        {
            throw new VulkanFehler("keine passende Speicherart");
        }
        if (anf.Size > Blockgroesse / 4)
        {
            var eigen = new Speicherstueck { Speicher = Zuteilen(anf.Size, art), Groesse = anf.Size };
            if (Sichtbar(art))
            {
                eigen.Zeiger = Abbilden(eigen.Speicher);
            }
            return eigen;
        }
        lock (_bloecke)
        {
            foreach (var b in _bloecke)
            {
                if (b.Art != art || b.Bild != bild)
                {
                    continue;
                }
                if (Nehmen(b, anf) is { } s)
                {
                    return s;
                }
            }
            var neu = new Block { Speicher = Zuteilen(Blockgroesse, art), Groesse = Blockgroesse, Art = art, Bild = bild };
            neu.Frei.Add((0, Blockgroesse));
            if (Sichtbar(art))
            {
                neu.Zeiger = Abbilden(neu.Speicher);
            }
            _bloecke.Add(neu);
            return Nehmen(neu, anf) ?? throw new VulkanFehler("Block zu klein");
        }
    }

    private static Speicherstueck? Nehmen(Block b, MemoryRequirements anf)
    {
        var ausr = Math.Max(1UL, anf.Alignment);
        for (var i = 0; i < b.Frei.Count; i++)
        {
            var (von, groesse) = b.Frei[i];
            var start = (von + ausr - 1) / ausr * ausr;
            var ende = von + groesse;
            if (start + anf.Size > ende)
            {
                continue;
            }
            b.Frei.RemoveAt(i);
            if (start + anf.Size < ende)
            {
                b.Frei.Insert(i, (start + anf.Size, ende - (start + anf.Size)));
            }
            if (start > von)
            {
                b.Frei.Insert(i, (von, start - von));
            }
            return new Speicherstueck { Speicher = b.Speicher, Versatz = start, Groesse = anf.Size, Zeiger = b.Zeiger == null ? null : b.Zeiger + start, Block = b };
        }
        return null;
    }

    /// <summary>Stueck sofort zurueckgeben (nur, wenn die Grafikkarte es sicher nicht mehr liest).</summary>
    public void Zurueck(Speicherstueck s)
    {
        if (s.Block is not { } b)
        {
            ((delegate* unmanaged<nint, ulong, nint, void>)F("vkFreeMemory"))(Geraet, s.Speicher, 0);
            return;
        }
        lock (_bloecke)
        {
            var i = 0;
            while (i < b.Frei.Count && b.Frei[i].Von < s.Versatz)
            {
                i++;
            }
            b.Frei.Insert(i, (s.Versatz, s.Groesse));
            // Nachbarn zusammenlegen
            if (i + 1 < b.Frei.Count && b.Frei[i].Von + b.Frei[i].Groesse == b.Frei[i + 1].Von)
            {
                b.Frei[i] = (b.Frei[i].Von, b.Frei[i].Groesse + b.Frei[i + 1].Groesse);
                b.Frei.RemoveAt(i + 1);
            }
            if (i > 0 && b.Frei[i - 1].Von + b.Frei[i - 1].Groesse == b.Frei[i].Von)
            {
                b.Frei[i - 1] = (b.Frei[i - 1].Von, b.Frei[i - 1].Groesse + b.Frei[i].Groesse);
                b.Frei.RemoveAt(i);
            }
        }
    }

    /// <summary>Etwas freigeben, sobald die Grafikkarte den laufenden Abschnitt fertig hat.</summary>
    public void Spaeter(Action tun)
    {
        lock (_spaeter)
        {
            _spaeter.Add((_abschnittNummer, tun));
        }
    }

    private void SpaeterAusfuehren(ulong fertigBis)
    {
        List<Action>? jetzt = null;
        lock (_spaeter)
        {
            for (var i = _spaeter.Count - 1; i >= 0; i--)
            {
                if (_spaeter[i].Abschnitt <= fertigBis)
                {
                    (jetzt ??= []).Add(_spaeter[i].Tun);
                    _spaeter.RemoveAt(i);
                }
            }
        }
        if (jetzt is null)
        {
            return;
        }
        for (var i = jetzt.Count - 1; i >= 0; i--)
        {
            jetzt[i]();
        }
    }

    private void SpeicherFrei()
    {
        SpaeterAusfuehren(ulong.MaxValue);
        lock (_bloecke)
        {
            foreach (var b in _bloecke)
            {
                ((delegate* unmanaged<nint, ulong, nint, void>)F("vkFreeMemory"))(Geraet, b.Speicher, 0);
            }
            _bloecke.Clear();
        }
    }

    // ---- Puffer und Bilder -----------------------------------------------------------------------------------------------

    /// <summary>Puffer mit Speicher (sichtbar fuer den Prozessor oder schneller Grafikspeicher).</summary>
    public (ulong Puffer, Speicherstueck Speicher) Puffer(ulong groesse, uint nutzung, bool sichtbar)
    {
        var bci = new BufferCreateInfo { SType = StBufferCreateInfo, Size = Math.Max(4, groesse), Usage = nutzung };
        ulong puffer;
        P(((delegate* unmanaged<nint, BufferCreateInfo*, nint, ulong*, int>)F("vkCreateBuffer"))(Geraet, &bci, 0, &puffer), "vkCreateBuffer");
        MemoryRequirements anf;
        ((delegate* unmanaged<nint, ulong, MemoryRequirements*, void>)F("vkGetBufferMemoryRequirements"))(Geraet, puffer, &anf);
        var s = sichtbar ? Holen(anf, MemHostVisible | MemHostCoherent, false) : Holen(anf, MemDeviceLocal, false);
        P(((delegate* unmanaged<nint, ulong, ulong, ulong, int>)F("vkBindBufferMemory"))(Geraet, puffer, s.Speicher, s.Versatz), "vkBindBufferMemory");
        return (puffer, s);
    }

    /// <summary>Puffer spaeter freigeben (nach dem laufenden Abschnitt).</summary>
    public void PufferWeg(ulong puffer, Speicherstueck s)
    {
        Spaeter(() =>
        {
            ((delegate* unmanaged<nint, ulong, nint, void>)F("vkDestroyBuffer"))(Geraet, puffer, 0);
            Zurueck(s);
        });
    }

    /// <summary>Bild mit Speicher (Grafikspeicher) und Sicht.</summary>
    public (ulong Bild, Speicherstueck Speicher) Bild(ImageCreateInfo ici)
    {
        ici.SType = StImageCreateInfo;
        ulong bild;
        P(((delegate* unmanaged<nint, ImageCreateInfo*, nint, ulong*, int>)F("vkCreateImage"))(Geraet, &ici, 0, &bild), "vkCreateImage");
        MemoryRequirements anf;
        ((delegate* unmanaged<nint, ulong, MemoryRequirements*, void>)F("vkGetImageMemoryRequirements"))(Geraet, bild, &anf);
        var s = Holen(anf, MemDeviceLocal, true);
        P(((delegate* unmanaged<nint, ulong, ulong, ulong, int>)F("vkBindImageMemory"))(Geraet, bild, s.Speicher, s.Versatz), "vkBindImageMemory");
        return (bild, s);
    }

    public ulong Sicht(ulong bild, uint format, uint art, uint aspekt, uint stufen, uint schichten)
    {
        var ivci = new ImageViewCreateInfo
        {
            SType = StImageViewCreateInfo, Image = bild, ViewType = art, Format = format, AspectMask = aspekt, LevelCount = stufen, LayerCount = schichten,
        };
        ulong sicht;
        P(((delegate* unmanaged<nint, ImageViewCreateInfo*, nint, ulong*, int>)F("vkCreateImageView"))(Geraet, &ivci, 0, &sicht), "vkCreateImageView");
        return sicht;
    }

    /// <summary>Bild, Sicht und Speicher spaeter freigeben.</summary>
    public void BildWeg(ulong bild, ulong sicht, Speicherstueck? s, ulong eigenerSpeicher = 0)
    {
        Spaeter(() =>
        {
            if (sicht != 0)
            {
                ((delegate* unmanaged<nint, ulong, nint, void>)F("vkDestroyImageView"))(Geraet, sicht, 0);
            }
            ((delegate* unmanaged<nint, ulong, nint, void>)F("vkDestroyImage"))(Geraet, bild, 0);
            if (s is not null)
            {
                Zurueck(s);
            }
            if (eigenerSpeicher != 0)
            {
                ((delegate* unmanaged<nint, ulong, nint, void>)F("vkFreeMemory"))(Geraet, eigenerSpeicher, 0);
            }
        });
    }

    /// <summary>Eigener Speicher (z. B. geteilt mit OpenGL), ohne Block.</summary>
    public ulong EigenerSpeicher(ulong groesse, int art, nint pNext) => Zuteilen(groesse, art, pNext);
}
