using static Lernplattform.Spiel.VulkanRoh;

namespace Lernplattform.Spiel.Vulkan;

/// <summary>
/// Welle Grafik G4b: ein Abschnitt = alle Befehle bis zum naechsten Abschicken (in der Regel ein Bild): Befehle zum Hochladen
/// (laufen zuerst), Befehle zum Zeichnen, ein Zaun, Bereiche fuer Uniforms und Hochladen, Beschreibungen (Descriptor Sets).
/// </summary>
internal sealed unsafe partial class VulkanGeraet
{
    private const ulong Bereichsgroesse = 4UL << 20;

    private sealed class Abschnitt
    {
        public ulong Zaun;
        public ulong Pool;
        public nint Hoch;
        public nint Zeichnen;
        public bool HochOffen;
        public bool ZeichnenOffen;
        public bool Unterwegs;
        public ulong Nummer;
        public readonly List<ulong> Beschreibungen = [];
        public int BeschreibungAktiv;
        public readonly List<(ulong Puffer, Speicherstueck Speicher, ulong Groesse)> Bereiche = [];
        public int BereichAktiv;
        public ulong BereichBelegt;
    }

    private readonly Abschnitt[] _abschnitte = new Abschnitt[Abschnitte];
    private int _aktuell;
    private ulong _abschnittNummer = 1;
    private ulong _fertigBis;

    /// <summary>Nummer des laufenden (noch nicht abgeschickten) Abschnitts.</summary>
    public ulong AbschnittNummer => _abschnittNummer;

    private void AbschnitteAnlegen()
    {
        var cb = stackalloc nint[2];
        for (var i = 0; i < Abschnitte; i++)
        {
            var a = new Abschnitt();
            var cpci = new CommandPoolCreateInfo { SType = StCommandPoolCreateInfo, Flags = 1, QueueFamilyIndex = Familie };
            ulong pool;
            P(((delegate* unmanaged<nint, CommandPoolCreateInfo*, nint, ulong*, int>)F("vkCreateCommandPool"))(Geraet, &cpci, 0, &pool), "vkCreateCommandPool");
            a.Pool = pool;
            var cbai = new CommandBufferAllocateInfo { SType = StCommandBufferAllocateInfo, CommandPool = pool, CommandBufferCount = 2 };
            P(((delegate* unmanaged<nint, CommandBufferAllocateInfo*, nint*, int>)F("vkAllocateCommandBuffers"))(Geraet, &cbai, cb), "vkAllocateCommandBuffers");
            a.Hoch = cb[0];
            a.Zeichnen = cb[1];
            var fci = new FenceCreateInfo { SType = StFenceCreateInfo };
            ulong zaun;
            P(((delegate* unmanaged<nint, FenceCreateInfo*, nint, ulong*, int>)F("vkCreateFence"))(Geraet, &fci, 0, &zaun), "vkCreateFence");
            a.Zaun = zaun;
            a.Nummer = (ulong)i + 1;
            _abschnitte[i] = a;
        }
        _abschnittNummer = 1;
    }

    private Abschnitt A => _abschnitte[_aktuell];

    private void Beginnen(nint cb)
    {
        var bi = new CommandBufferBeginInfo { SType = StCommandBufferBeginInfo, Flags = 1 };
        P(((delegate* unmanaged<nint, CommandBufferBeginInfo*, int>)F("vkBeginCommandBuffer"))(cb, &bi), "vkBeginCommandBuffer");
    }

    /// <summary>Befehle zum Hochladen dieses Abschnitts (laufen vor dem Zeichnen).</summary>
    public nint Hoch
    {
        get
        {
            var a = A;
            if (!a.HochOffen)
            {
                Beginnen(a.Hoch);
                a.HochOffen = true;
            }
            return a.Hoch;
        }
    }

    /// <summary>Befehle zum Zeichnen dieses Abschnitts.</summary>
    public nint Zeichnen
    {
        get
        {
            var a = A;
            if (!a.ZeichnenOffen)
            {
                Beginnen(a.Zeichnen);
                a.ZeichnenOffen = true;
            }
            return a.Zeichnen;
        }
    }

    /// <summary>Hat der Abschnitt schon Zeichenbefehle?</summary>
    public bool ZeichnenBegonnen => A.ZeichnenOffen;

    /// <summary>Platz im Bereich dieses Abschnitts (fuer den Prozessor sichtbar); gilt bis zum Ende des Abschnitts.</summary>
    public byte* Bereich(ulong groesse, ulong ausrichtung, out ulong puffer, out ulong versatz)
    {
        var a = A;
        while (true)
        {
            if (a.BereichAktiv < a.Bereiche.Count)
            {
                var (p, s, g) = a.Bereiche[a.BereichAktiv];
                var start = (a.BereichBelegt + ausrichtung - 1) / ausrichtung * ausrichtung;
                if (start + groesse <= g)
                {
                    a.BereichBelegt = start + groesse;
                    puffer = p;
                    versatz = start;
                    return s.Zeiger + start;
                }
                a.BereichAktiv++;
                a.BereichBelegt = 0;
                continue;
            }
            var neu = Math.Max(Bereichsgroesse, groesse);
            var (np, ns) = Puffer(neu, BufTransferSrc | BufUniform | BufVertex | BufIndex, true);
            a.Bereiche.Add((np, ns, neu));
        }
    }

    /// <summary>Beschreibung (Descriptor Set) fuer diesen Abschnitt.</summary>
    public ulong Beschreibung(ulong layout)
    {
        var a = A;
        var groessen = stackalloc DescriptorPoolSize[2];
        while (true)
        {
            if (a.BeschreibungAktiv < a.Beschreibungen.Count)
            {
                var dsai = new DescriptorSetAllocateInfo { SType = StDescriptorSetAllocateInfo, DescriptorPool = a.Beschreibungen[a.BeschreibungAktiv], DescriptorSetCount = 1, PSetLayouts = &layout };
                ulong satz;
                var rc = ((delegate* unmanaged<nint, DescriptorSetAllocateInfo*, ulong*, int>)F("vkAllocateDescriptorSets"))(Geraet, &dsai, &satz);
                if (rc == 0)
                {
                    return satz;
                }
                if (rc != -1000069000 && rc != -1000072003 && rc != -2)
                {
                    P(rc, "vkAllocateDescriptorSets");
                }
                a.BeschreibungAktiv++;
                continue;
            }
            groessen[0] = new DescriptorPoolSize { Type = 8, Count = 256 };
            groessen[1] = new DescriptorPoolSize { Type = 1, Count = 1024 };
            var dpci = new DescriptorPoolCreateInfo { SType = StDescriptorPoolCreateInfo, MaxSets = 256, PoolSizeCount = 2, PPoolSizes = groessen };
            ulong pool;
            P(((delegate* unmanaged<nint, DescriptorPoolCreateInfo*, nint, ulong*, int>)F("vkCreateDescriptorPool"))(Geraet, &dpci, 0, &pool), "vkCreateDescriptorPool");
            a.Beschreibungen.Add(pool);
        }
    }

    /// <summary>
    /// Alles Aufgezeichnete abschicken (erst Hochladen, dann Zeichnen) mit Zaun. <paramref name="warten"/> = ein Semaphor, auf das
    /// die Grafikkarte vorher wartet (0 = keins), <paramref name="melden"/> = Semaphor, das sie danach setzt. Rueckgabe: Nummer
    /// des Abschnitts (fuer <see cref="Warten"/>).
    /// </summary>
    public ulong Abschicken(Action<nint>? vorEnde = null)
    {
        var a = A;
        vorEnde?.Invoke(Zeichnen);
        var cbs = stackalloc nint[2];
        uint n = 0;
        if (a.HochOffen)
        {
            P(((delegate* unmanaged<nint, int>)F("vkEndCommandBuffer"))(a.Hoch), "vkEndCommandBuffer");
            cbs[n++] = a.Hoch;
        }
        if (a.ZeichnenOffen)
        {
            P(((delegate* unmanaged<nint, int>)F("vkEndCommandBuffer"))(a.Zeichnen), "vkEndCommandBuffer");
            cbs[n++] = a.Zeichnen;
        }
        var si = new SubmitInfo { SType = StSubmitInfo, CommandBufferCount = n, PCommandBuffers = cbs };
        var zaun = a.Zaun;
        P(((delegate* unmanaged<nint, uint, SubmitInfo*, ulong, int>)F("vkQueueSubmit"))(Schlange, 1, &si, zaun), "vkQueueSubmit");
        a.Unterwegs = true;
        a.HochOffen = false;
        a.ZeichnenOffen = false;
        var nummer = a.Nummer;
        // naechster Abschnitt: warten, bis er frei ist
        _aktuell = (_aktuell + 1) % Abschnitte;
        _abschnittNummer = nummer + 1;
        Freimachen(A);
        A.Nummer = _abschnittNummer;
        return nummer;
    }

    private void Freimachen(Abschnitt a)
    {
        if (a.Unterwegs)
        {
            var zaun = a.Zaun;
            ZaunWarten(zaun);
            P(((delegate* unmanaged<nint, uint, ulong*, int>)F("vkResetFences"))(Geraet, 1, &zaun), "vkResetFences");
            a.Unterwegs = false;
            _fertigBis = Math.Max(_fertigBis, a.Nummer);
        }
        P(((delegate* unmanaged<nint, ulong, uint, int>)F("vkResetCommandPool"))(Geraet, a.Pool, 0), "vkResetCommandPool");
        foreach (var pool in a.Beschreibungen)
        {
            P(((delegate* unmanaged<nint, ulong, uint, int>)F("vkResetDescriptorPool"))(Geraet, pool, 0), "vkResetDescriptorPool");
        }
        a.BeschreibungAktiv = 0;
        a.BereichAktiv = 0;
        a.BereichBelegt = 0;
        SpaeterAusfuehren(_fertigBis);
    }

    private void ZaunWarten(ulong zaun)
    {
        var grenze = (ulong)Wartegrenze.TotalMilliseconds * 1_000_000UL;
        var rc = ((delegate* unmanaged<nint, uint, ulong*, uint, ulong, int>)F("vkWaitForFences"))(Geraet, 1, &zaun, 1, grenze);
        if (rc == 2)
        {
            Kaputt = "Zeitueberschreitung beim Warten auf die Grafikkarte";
            throw new VulkanFehler(Kaputt);
        }
        P(rc, "vkWaitForFences");
    }

    /// <summary>Warten, bis der Abschnitt <paramref name="nummer"/> fertig ist (Prozessor wartet, hoechstens <see cref="Wartegrenze"/>).</summary>
    public void Warten(ulong nummer)
    {
        if (nummer <= _fertigBis)
        {
            return;
        }
        foreach (var a in _abschnitte)
        {
            if (a.Unterwegs && a.Nummer == nummer)
            {
                ZaunWarten(a.Zaun);
                _fertigBis = Math.Max(_fertigBis, nummer);
                return;
            }
        }
    }

    /// <summary>
    /// A 1.53.2 (Weisung B-06 / P12-702 Punkt 1): ist der Abschnitt <paramref name="nummer"/> schon fertig? Fragt den Zaun nur ab
    /// (vkGetFenceStatus); mit <paramref name="hoechstensNs"/> &gt; 0 wartet der Prozessor hoechstens so lange (vkWaitForFences).
    /// </summary>
    public bool IstFertig(ulong nummer, ulong hoechstensNs = 0)
    {
        if (nummer <= _fertigBis)
        {
            return true;
        }
        foreach (var a in _abschnitte)
        {
            if (a.Unterwegs && a.Nummer == nummer)
            {
                var zaun = a.Zaun;
                var rc = hoechstensNs == 0
                    ? ((delegate* unmanaged<nint, ulong, int>)F("vkGetFenceStatus"))(Geraet, zaun)
                    : ((delegate* unmanaged<nint, uint, ulong*, uint, ulong, int>)F("vkWaitForFences"))(Geraet, 1, &zaun, 1, hoechstensNs);
                // VK_NOT_READY (1) bzw. VK_TIMEOUT (2): noch nicht fertig
                if (rc is 1 or 2)
                {
                    return false;
                }
                P(rc, hoechstensNs == 0 ? "vkGetFenceStatus" : "vkWaitForFences");
                _fertigBis = Math.Max(_fertigBis, nummer);
                return true;
            }
        }
        return true;
    }

    /// <summary>Alles abschicken und warten (glFinish, Lesen).</summary>
    public void AllesFertig()
    {
        var n = Abschicken();
        Warten(n);
    }

    private void AbschnitteFrei()
    {
        foreach (var a in _abschnitte)
        {
            if (a is null)
            {
                continue;
            }
            foreach (var (p, s, _) in a.Bereiche)
            {
                ((delegate* unmanaged<nint, ulong, nint, void>)F("vkDestroyBuffer"))(Geraet, p, 0);
                Zurueck(s);
            }
            foreach (var pool in a.Beschreibungen)
            {
                ((delegate* unmanaged<nint, ulong, nint, void>)F("vkDestroyDescriptorPool"))(Geraet, pool, 0);
            }
            ((delegate* unmanaged<nint, ulong, nint, void>)F("vkDestroyFence"))(Geraet, a.Zaun, 0);
            ((delegate* unmanaged<nint, ulong, nint, void>)F("vkDestroyCommandPool"))(Geraet, a.Pool, 0);
        }
    }
}
