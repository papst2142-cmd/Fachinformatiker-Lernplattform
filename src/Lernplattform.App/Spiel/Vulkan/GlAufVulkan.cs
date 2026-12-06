using Avalonia.OpenGL;
using static Lernplattform.Spiel.VulkanRoh;

namespace Lernplattform.Spiel.Vulkan;

/// <summary>
/// Welle Grafik G4b (A 1.52.0, Weisung P12-684, Nico 1a „Weg A“): die Zeichen-Schicht der 3D-Flaeche auf Vulkan. Sie bietet dem
/// 3D-Teil dieselben OpenGL-ES-3.0-Aufrufe (ueber ein eigenes <see cref="GlInterface"/> mit eigenen Funktionszeigern), fuehrt sie
/// aber mit Vulkan aus. So zeichnet der 3D-Teil (Spiel und Werkzeug) unveraendert und Zeile fuer Zeile gleich wie unter OpenGL;
/// die Shader kommen als SPIR-V aus derselben Quelle (<see cref="VulkanProgramme"/>). Nur die Aufrufe, die der 3D-Teil nutzt,
/// sind da; alles Weitere meldet „fehlt“ (Zeiger 0), wie ein Treiber ohne die Erweiterung.
/// <para>
/// Fehler: ein Vulkan-Fehler (Anlegen, Geraet verloren, Zeitueberschreitung) setzt <see cref="Fehler"/>; ab dann tut die Schicht
/// nichts mehr, und die Flaeche schaltet fuer die Sitzung auf OpenGL (<c>GlFlaeche</c>). Kein Aufruf wirft je eine Ausnahme
/// zurueck in den 3D-Teil (Aufrufe kommen ueber Funktionszeiger).
/// </para>
/// </summary>
internal sealed unsafe partial class GlAufVulkan : IDisposable
{
    public const int GlNoError = 0, GlInvalidEnum = 0x500, GlInvalidValue = 0x501, GlInvalidOperation = 0x502, GlOutOfMemory = 0x505;

    /// <summary>Die Schicht, an die die Funktionszeiger gerade gehen (eine 3D-Flaeche zeichnet zur Zeit ueber Vulkan).</summary>
    internal static volatile GlAufVulkan? Aktiv;

    private readonly object _sperre = new();

    public VulkanGeraet G { get; }

    /// <summary>Die OpenGL-Schnittstelle fuer den 3D-Teil (Funktionszeiger dieser Schicht).</summary>
    public GlInterface Gl { get; }

    /// <summary>Erster Vulkan-Fehler (dann OpenGL fuer die Sitzung); null = alles gut.</summary>
    public volatile string? Fehler;

    private int _glFehler;
    private int _naechsteId = 1;

    public GlAufVulkan(VulkanGeraet g)
    {
        G = g;
        Aktiv = this;
        _vao0 = new Vao();
        Gl = new GlInterface(VulkanShaderQuellen.Version, Adresse);
        DummiesAnlegen();
    }

    /// <summary>Vulkan-Fehler merken (nur der erste zaehlt).</summary>
    private void Kaputt(Exception ex)
    {
        Fehler ??= ex is VulkanFehler ? ex.Message : ex.GetType().Name + ": " + ex.Message;
        _glFehler = GlOutOfMemory;
    }

    private void GlFehlerSetzen(int f)
    {
        if (_glFehler == GlNoError)
        {
            _glFehler = f;
        }
    }

    private int NeueId() => _naechsteId++;

    // ---- Objekte ---------------------------------------------------------------------------------------------------------

    internal sealed class Puffer
    {
        public ulong VkPuffer;
        public Speicherstueck? Speicher;
        public ulong Groesse;
        public bool Dynamisch;
        public byte[]? Kopie;
        public ulong BereichAbschnitt;
        public ulong BereichPuffer;
        public ulong BereichVersatz;
    }

    /// <summary>Ein Bild als Ziel oder Quelle (Farbe oder Tiefe); Lage wird mitgefuehrt.</summary>
    internal sealed class Anhang
    {
        public ulong Bild;
        public ulong Sicht;
        public uint Format;
        public int B;
        public int H;
        public uint Lage;
        public bool Tiefe;
        public int Erzeugung;
    }

    internal sealed class Renderspeicher
    {
        public Anhang? A;
        public Speicherstueck? Speicher;
    }

    internal sealed class Bildspeicher
    {
        public int FarbeArt; // 0 keine, 1 Textur, 2 Renderspeicher, 3 fremd (Ring)
        public int Farbe;
        public Anhang? Fremd;
        public int TiefeArt;
        public int Tiefe;
        public bool ClearFarbe;
        public bool ClearTiefe;
        public float C0, C1, C2, C3, CTiefe;
        public readonly Dictionary<(ulong, ulong, uint, uint), ulong> Vk = [];
    }

    internal sealed class Shader
    {
        public int Art;
        public string Quelle = "";
    }

    internal sealed class Programm
    {
        public int Id;
        public readonly List<int> Shader = [];
        public readonly Dictionary<string, int> Attribute = [];
        public VulkanProgrammDaten? Daten;
        public string Log = "";
        public byte[] Block = [];
        public ulong ModulEcke;
        public ulong ModulPixel;
        public ulong SatzLayout;
        public ulong Layout;
        public readonly List<VulkanUniform> Sampler = [];
        public int[] Einheiten = [];
    }

    internal struct Attribut
    {
        public bool An;
        public int Puffer;
        public int Groesse;
        public int Typ;
        public int Schritt;
        public long Versatz;
        public int Teiler;
    }

    internal sealed class Vao
    {
        public readonly Attribut[] A = new Attribut[16];
        public int Index;
    }

    private readonly Dictionary<int, Puffer> _puffer = [];
    private readonly Dictionary<int, Textur> _texturen = [];
    private readonly Dictionary<int, Renderspeicher> _renderspeicher = [];
    private readonly Dictionary<int, Bildspeicher> _bildspeicher = [];
    private readonly Dictionary<int, Shader> _shader = [];
    private readonly Dictionary<int, Programm> _programme = [];
    private readonly Dictionary<int, Vao> _vaos = [];
    private readonly Vao _vao0;

    // ---- Zustand ---------------------------------------------------------------------------------------------------------

    private int _arrayPuffer;
    private int _vao;
    private int _programm;
    private int _einheit;
    private readonly int[,] _gebunden = new int[32, 2];
    private int _drawFb;
    private int _readFb;
    private int _rb;
    private int _vx, _vy, _vb = 1, _vh = 1;
    private bool _tiefeTest;
    private bool _tiefeSchreiben = true;
    private int _tiefeFunk = 0x201;
    private float _c0, _c1, _c2, _c3;
    private float _cTiefe = 1f;
    private int _ausrichtung = 4;

    private Vao AktVao => _vao == 0 ? _vao0 : _vaos.TryGetValue(_vao, out var v) ? v : _vao0;

    // ---- Puffer ----------------------------------------------------------------------------------------------------------

    private void GenBuffers(int n, int* ids)
    {
        for (var i = 0; i < n; i++)
        {
            var id = NeueId();
            _puffer[id] = new Puffer();
            ids[i] = id;
        }
    }

    private void DeleteBuffers(int n, int* ids)
    {
        for (var i = 0; i < n; i++)
        {
            if (_puffer.Remove(ids[i], out var p) && p.Speicher is not null)
            {
                G.PufferWeg(p.VkPuffer, p.Speicher);
            }
            if (_arrayPuffer == ids[i])
            {
                _arrayPuffer = 0;
            }
        }
    }

    private void BindBuffer(int ziel, int id)
    {
        if (ziel == 0x8892)
        {
            _arrayPuffer = id;
        }
        else if (ziel == 0x8893)
        {
            AktVao.Index = id;
        }
    }

    private void BufferData(int ziel, nint groesse, void* daten, int nutzung)
    {
        var id = ziel == 0x8892 ? _arrayPuffer : ziel == 0x8893 ? AktVao.Index : 0;
        if (!_puffer.TryGetValue(id, out var p))
        {
            GlFehlerSetzen(GlInvalidOperation);
            return;
        }
        var g = (ulong)groesse;
        if (p.Speicher is not null)
        {
            G.PufferWeg(p.VkPuffer, p.Speicher);
            p.Speicher = null;
            p.VkPuffer = 0;
        }
        p.Groesse = g;
        // GL_STATIC_DRAW: fester Puffer im Grafikspeicher; alles andere: Kopie, je Abschnitt in den Bereich (wie „Verwaisen“)
        p.Dynamisch = nutzung != 0x88E4;
        if (p.Dynamisch)
        {
            if (p.Kopie is null || p.Kopie.Length != (int)g)
            {
                p.Kopie = new byte[g];
            }
            if (daten != null)
            {
                new ReadOnlySpan<byte>(daten, (int)g).CopyTo(p.Kopie);
            }
            else
            {
                Array.Clear(p.Kopie);
            }
            p.BereichAbschnitt = 0;
            return;
        }
        p.Kopie = null;
        var (vk, s) = G.Puffer(g, BufVertex | BufIndex | BufTransferDst, false);
        p.VkPuffer = vk;
        p.Speicher = s;
        if (daten != null && g > 0)
        {
            var ziel2 = G.Bereich(g, 16, out var quelle, out var versatz);
            new ReadOnlySpan<byte>(daten, (int)g).CopyTo(new Span<byte>(ziel2, (int)g));
            var kopie = new BufferCopy { SrcOffset = versatz, DstOffset = 0, Size = g };
            ((delegate* unmanaged<nint, ulong, ulong, uint, BufferCopy*, void>)G.F("vkCmdCopyBuffer"))(G.Hoch, quelle, vk, 1, &kopie);
        }
    }

    /// <summary>Puffer und Versatz fuer einen Zeichenaufruf (dynamische Puffer kommen je Abschnitt neu in den Bereich).</summary>
    private (ulong Puffer, ulong Versatz) Lage(Puffer p)
    {
        if (!p.Dynamisch)
        {
            return (p.VkPuffer, 0);
        }
        if (p.BereichAbschnitt != G.AbschnittNummer)
        {
            var n = (ulong)Math.Max(4, p.Kopie!.Length);
            var z = G.Bereich(n, 16, out var puffer, out var versatz);
            p.Kopie.CopyTo(new Span<byte>(z, p.Kopie.Length));
            p.BereichAbschnitt = G.AbschnittNummer;
            p.BereichPuffer = puffer;
            p.BereichVersatz = versatz;
        }
        return (p.BereichPuffer, p.BereichVersatz);
    }

    // ---- Ecken-Felder (VAO) ----------------------------------------------------------------------------------------------

    private void GenVertexArrays(int n, int* ids)
    {
        for (var i = 0; i < n; i++)
        {
            var id = NeueId();
            _vaos[id] = new Vao();
            ids[i] = id;
        }
    }

    private void DeleteVertexArrays(int n, int* ids)
    {
        for (var i = 0; i < n; i++)
        {
            _vaos.Remove(ids[i]);
            if (_vao == ids[i])
            {
                _vao = 0;
            }
        }
    }

    private void VertexAttribPointer(int index, int groesse, int typ, int normal, int schritt, nint versatz)
    {
        if ((uint)index >= 16)
        {
            GlFehlerSetzen(GlInvalidValue);
            return;
        }
        ref var a = ref AktVao.A[index];
        a.Puffer = _arrayPuffer;
        a.Groesse = groesse;
        a.Typ = typ;
        a.Schritt = schritt;
        a.Versatz = versatz;
    }

    private void AttribAn(int index, bool an)
    {
        if ((uint)index < 16)
        {
            AktVao.A[index].An = an;
        }
    }

    private void Teiler(int index, int teiler)
    {
        if ((uint)index < 16)
        {
            AktVao.A[index].Teiler = teiler;
        }
    }

    // ---- Shader und Programme --------------------------------------------------------------------------------------------

    private int CreateShader(int art)
    {
        var id = NeueId();
        _shader[id] = new Shader { Art = art };
        return id;
    }

    private void ShaderSource(int id, int anzahl, byte** texte, int* laengen)
    {
        if (!_shader.TryGetValue(id, out var s))
        {
            GlFehlerSetzen(GlInvalidValue);
            return;
        }
        var sb = new System.Text.StringBuilder();
        for (var i = 0; i < anzahl; i++)
        {
            var p = texte[i];
            var n = laengen != null && laengen[i] >= 0 ? laengen[i] : new ReadOnlySpan<byte>(p, int.MaxValue).IndexOf((byte)0);
            sb.Append(System.Text.Encoding.UTF8.GetString(p, n));
        }
        s.Quelle = sb.ToString();
    }

    private int CreateProgram()
    {
        var id = NeueId();
        _programme[id] = new Programm { Id = id };
        return id;
    }

    private void AttachShader(int programm, int shader)
    {
        if (_programme.TryGetValue(programm, out var p))
        {
            p.Shader.Add(shader);
        }
    }

    private void BindAttribLocation(int programm, int index, string name)
    {
        if (_programme.TryGetValue(programm, out var p))
        {
            p.Attribute[name] = index;
        }
    }

    private void LinkProgram(int programm)
    {
        if (!_programme.TryGetValue(programm, out var p))
        {
            GlFehlerSetzen(GlInvalidValue);
            return;
        }
        var ecke = p.Shader.Select(s => _shader.GetValueOrDefault(s)).FirstOrDefault(s => s?.Art == 0x8B31)?.Quelle;
        var pixel = p.Shader.Select(s => _shader.GetValueOrDefault(s)).FirstOrDefault(s => s?.Art == 0x8B30)?.Quelle;
        var daten = ecke is null || pixel is null ? null : VulkanProgramme.Finden(ecke, pixel);
        if (daten is null)
        {
            p.Log = "Vulkan: kein SPIR-V zu dieser Shader-Quelle (werkzeuge/shader/spirv.py schreiben)";
            Fehler ??= p.Log;
            return;
        }
        ProgrammAnlegen(p, daten);
    }

    private int GetUniformLocation(int programm, string name)
    {
        if (!_programme.TryGetValue(programm, out var p) || p.Daten is null)
        {
            return -1;
        }
        var element = 0;
        var klammer = name.IndexOf('[', StringComparison.Ordinal);
        if (klammer > 0 && name.EndsWith(']'))
        {
            if (!int.TryParse(name.AsSpan(klammer + 1, name.Length - klammer - 2), System.Globalization.NumberStyles.None,
                System.Globalization.CultureInfo.InvariantCulture, out element))
            {
                return -1;
            }
            name = name[..klammer];
        }
        for (var i = 0; i < p.Daten.Uniforms.Count; i++)
        {
            var u = p.Daten.Uniforms[i];
            if (u.Name == name && element < u.Anzahl)
            {
                return (i << 10) | element;
            }
        }
        return -1;
    }

    private Programm? AktProgramm => _programme.GetValueOrDefault(_programm);

    /// <summary>Schreibt <paramref name="anzahl"/> Elemente zu je <paramref name="bytes"/> Byte an die Stelle <paramref name="ort"/>.</summary>
    private void UniformSchreiben(int ort, void* werte, int anzahl, int bytes)
    {
        if (ort < 0)
        {
            return;
        }
        if (AktProgramm is not { Daten: { } d } p)
        {
            GlFehlerSetzen(GlInvalidOperation);
            return;
        }
        var i = ort >> 10;
        var element = ort & 1023;
        if (i >= d.Uniforms.Count)
        {
            GlFehlerSetzen(GlInvalidOperation);
            return;
        }
        var u = d.Uniforms[i];
        if (u.IstSampler)
        {
            return;
        }
        var schritt = u.Schritt > 0 ? u.Schritt : u.Elementgroesse;
        for (var k = 0; k < anzahl && element + k < u.Anzahl; k++)
        {
            var ziel = u.Versatz + ((element + k) * schritt);
            new ReadOnlySpan<byte>((byte*)werte + (k * bytes), bytes).CopyTo(p.Block.AsSpan(ziel, bytes));
        }
    }

    private void Uniform1i(int ort, int wert)
    {
        if (ort < 0 || AktProgramm is not { Daten: { } d } p)
        {
            return;
        }
        var i = ort >> 10;
        if (i < d.Uniforms.Count && d.Uniforms[i].IstSampler)
        {
            var k = p.Sampler.IndexOf(d.Uniforms[i]);
            if (k >= 0)
            {
                p.Einheiten[k] = wert;
            }
            return;
        }
        UniformSchreiben(ort, &wert, 1, 4);
    }

    // ---- Zustand ---------------------------------------------------------------------------------------------------------

    private void Enable(int was, bool an)
    {
        if (was == 0x0B71)
        {
            _tiefeTest = an;
        }
    }

    private void Viewport(int x, int y, int b, int h)
    {
        (_vx, _vy, _vb, _vh) = (x, y, Math.Max(1, b), Math.Max(1, h));
        _bereichNeu = true;
    }

    private int GetError()
    {
        var f = _glFehler;
        _glFehler = GlNoError;
        return f;
    }

    // ---- Freigeben -------------------------------------------------------------------------------------------------------

    public void Dispose()
    {
        lock (_sperre)
        {
            if (ReferenceEquals(Aktiv, this))
            {
                Aktiv = null;
            }
            try
            {
                if (G.Kaputt is null && G.Geraet != 0)
                {
                    ((delegate* unmanaged<nint, int>)G.F("vkDeviceWaitIdle"))(G.Geraet);
                }
                AllesFrei();
            }
            catch (VulkanFehler)
            {
                // nach einem schweren Fehler bleibt der Rest dem Treiber
            }
        }
    }
}
