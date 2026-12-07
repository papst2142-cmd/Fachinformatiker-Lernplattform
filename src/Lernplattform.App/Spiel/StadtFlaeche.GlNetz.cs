using System.Collections.Concurrent;
using System.Diagnostics;
using System.Numerics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.OpenGL;
using Avalonia.OpenGL.Controls;
using Avalonia.Rendering;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Spiel.Ton;
using Lernplattform.Core.Texte;
using static Avalonia.OpenGL.GlConsts;

namespace Lernplattform.Spiel;

/// <summary>
/// Engine festigen 3 (A 1.16.0, Weisung P12-395/P12-399): Teil von <see cref="StadtFlaeche"/> mit dem Netz auf der
/// Grafikkarte (<c>GlNetz</c>). Reiner Umzug aus StadtFlaeche.cs, nichts geaendert.
/// </summary>
public sealed partial class StadtFlaeche
{
    /// <summary>Welle Grafik G3b (V5, Weisung P12-581): Netze auf der Grafikkarte, die gerade leben (Zahl, Bytes), fuer den Start-Test.</summary>
    public static (long Zahl, long Bytes) NetzeAufGrafikkarte => GlNetz.Lebend;

    /// <summary>Ein Dreiecksnetz in Puffern der Grafikkarte (mit Vertex-Array, wo vorhanden).</summary>
    private sealed class GlNetz
    {
        private int _ecken;
        private int _indizes;
        private int _vao;
        private bool _nummern;

        public int Anzahl { get; private set; }

        // Welle Grafik G3b (V5, Weisung P12-581): Bytes dieses Netzes auf der Grafikkarte (bis zum Freigeben)
        private long _bytes;

        private static long _lebendZahl;
        private static long _lebendBytes;

        /// <summary>Welle Grafik G3b (V5): Netze, die gerade auf der Grafikkarte liegen (hochgeladen, noch nicht freigegeben), und ihre Bytes.</summary>
        public static (long Zahl, long Bytes) Lebend => (Interlocked.Read(ref _lebendZahl), Interlocked.Read(ref _lebendBytes));

        private void Lebt(long bytes)
        {
            _bytes = bytes;
            Interlocked.Increment(ref _lebendZahl);
            Interlocked.Add(ref _lebendBytes, bytes);
        }

        /// <summary>
        /// Weisung P8-14b: mehrere Netze in einem, jede Ecke mit der Nummer ihres Netzes als zehnte Zahl
        /// (Attribut 3, aNummer), fuer einen Zeichenaufruf mit je einer Lage aus einem Feld.
        /// </summary>
        /// <summary>Patch A 1.20.3 (Weisung P12-454 Punkt 2): seit dem Start hochgeladene Netze und Bytes (Bericht: langsames Zeichnen).</summary>
        public static long HochgeladenZahl { get; private set; }

        /// <summary>Patch A 1.20.3: seit dem Start hochgeladene Bytes (Ecken und Indizes).</summary>
        public static long HochgeladenBytes { get; private set; }

        public static unsafe GlNetz LadenMitNummern(GlInterface gl, IReadOnlyList<Netz> netze)
        {
            var ecken = new List<float>();
            var indizes = new List<uint>();
            for (var n = 0; n < netze.Count; n++)
            {
                var basis = (uint)(ecken.Count / (Netz.Zahlen + 1));
                var quelle = netze[n].EckenFeld;
                for (var e = 0; e < quelle.Length; e += Netz.Zahlen)
                {
                    for (var k = 0; k < Netz.Zahlen; k++)
                    {
                        ecken.Add(quelle[e + k]);
                    }
                    ecken.Add(n);
                }
                foreach (var i in netze[n].IndizesFeld)
                {
                    indizes.Add(basis + i);
                }
            }
            var g = new GlNetz { Anzahl = indizes.Count, _nummern = true };
            if (gl.IsGenVertexArraysAvailable)
            {
                g._vao = gl.GenVertexArray();
                gl.BindVertexArray(g._vao);
            }
            g._ecken = gl.GenBuffer();
            gl.BindBuffer(GL_ARRAY_BUFFER, g._ecken);
            fixed (float* zeiger = System.Runtime.InteropServices.CollectionsMarshal.AsSpan(ecken))
            {
                gl.BufferData(GL_ARRAY_BUFFER, new IntPtr(ecken.Count * sizeof(float)), new IntPtr(zeiger), GL_STATIC_DRAW);
            }
            g._indizes = gl.GenBuffer();
            gl.BindBuffer(GL_ELEMENT_ARRAY_BUFFER, g._indizes);
            fixed (uint* zeiger = System.Runtime.InteropServices.CollectionsMarshal.AsSpan(indizes))
            {
                gl.BufferData(GL_ELEMENT_ARRAY_BUFFER, new IntPtr(indizes.Count * sizeof(uint)), new IntPtr(zeiger), GL_STATIC_DRAW);
            }
            g.Attribute(gl);
            if (gl.IsGenVertexArraysAvailable)
            {
                gl.BindVertexArray(0);
            }
            HochgeladenZahl++;
            HochgeladenBytes += (ecken.Count * sizeof(float)) + (indizes.Count * sizeof(uint));
            g.Lebt(((long)ecken.Count * sizeof(float)) + ((long)indizes.Count * sizeof(uint)));
            return g;
        }

        /// <summary>Welle 327: Zellen des Netzes (nur das Paket-Netz), null = immer ganz zeichnen.</summary>
        public IReadOnlyList<Netz.Zelle>? Zellen { get; private init; }

        /// <summary>B-08 (B3): Teilprogramm dieses Netzes nach seinen Farbmarken (Netze mit Nummern: Autos, immer voll).</summary>
        public ShaderTeil Teil { get; private init; }

        /// <summary>B-08 (1a): ab diesem Index die Gruppe 1 der Zellen (nur Baeume) mit <see cref="TeilBaum"/>; int.MaxValue = keine.</summary>
        public int GruppeAb { get; private init; } = int.MaxValue;

        /// <summary>B-08 (1a): Teilprogramm der Gruppe 1 (ab <see cref="GruppeAb"/>).</summary>
        public ShaderTeil TeilBaum { get; private init; }

        /// <summary>Teilprogramm fuer einen Lauf ab Index <paramref name="start"/> (Laeufe gehen nie ueber die Gruppengrenze).</summary>
        public ShaderTeil TeilAb(int start) => start >= GruppeAb ? TeilBaum : Teil;

        private static (ShaderTeil Teil, int Ab, ShaderTeil Baum) TeileVon(Netz netz)
        {
            var e = netz.EckenFeld;
            var i = netz.IndizesFeld;
            var ab = int.MaxValue;
            if (netz.Zellen is { } zellen)
            {
                foreach (var z in zellen)
                {
                    if (z.Gruppe == 1)
                    {
                        ab = z.Start;
                        break;
                    }
                }
            }
            return ab == int.MaxValue
                ? (ShaderTeile.Fuer(e, i, Netz.Zahlen), ab, ShaderTeil.Voll)
                : (ShaderTeile.Fuer(e, i[..ab], Netz.Zahlen), ab, ShaderTeile.Fuer(e, i[ab..], Netz.Zahlen));
        }

        public static unsafe GlNetz Laden(GlInterface gl, Netz netz)
        {
            var (teil, ab, baum) = TeileVon(netz);
            var g = new GlNetz { Anzahl = netz.Indizes.Count, Zellen = netz.Zellen, Teil = teil, GruppeAb = ab, TeilBaum = baum };
            if (gl.IsGenVertexArraysAvailable)
            {
                g._vao = gl.GenVertexArray();
                gl.BindVertexArray(g._vao);
            }
            g._ecken = gl.GenBuffer();
            gl.BindBuffer(GL_ARRAY_BUFFER, g._ecken);
            // Weisung P7-16: direkt aus dem Netz hochladen (keine Kopie als neues Feld)
            var ecken = netz.EckenFeld;
            fixed (float* zeiger = ecken)
            {
                gl.BufferData(GL_ARRAY_BUFFER, new IntPtr(ecken.Length * sizeof(float)), new IntPtr(zeiger), GL_STATIC_DRAW);
            }
            g._indizes = gl.GenBuffer();
            gl.BindBuffer(GL_ELEMENT_ARRAY_BUFFER, g._indizes);
            var indizes = netz.IndizesFeld;
            fixed (uint* zeiger = indizes)
            {
                gl.BufferData(GL_ELEMENT_ARRAY_BUFFER, new IntPtr(indizes.Length * sizeof(uint)), new IntPtr(zeiger), GL_STATIC_DRAW);
            }
            g.Attribute(gl);
            if (gl.IsGenVertexArraysAvailable)
            {
                gl.BindVertexArray(0);
            }
            HochgeladenZahl++;
            HochgeladenBytes += ((long)ecken.Length * sizeof(float)) + ((long)indizes.Length * sizeof(uint));
            g.Lebt(((long)ecken.Length * sizeof(float)) + ((long)indizes.Length * sizeof(uint)));
            return g;
        }

        private void Attribute(GlInterface gl)
        {
            var schritt = _nummern ? Lagen + sizeof(float) : Lagen;
            gl.VertexAttribPointer(0, 3, GL_FLOAT, 0, schritt, IntPtr.Zero);
            gl.VertexAttribPointer(1, 3, GL_FLOAT, 0, schritt, new IntPtr(3 * sizeof(float)));
            gl.VertexAttribPointer(2, 3, GL_FLOAT, 0, schritt, new IntPtr(6 * sizeof(float)));
            gl.EnableVertexAttribArray(0);
            gl.EnableVertexAttribArray(1);
            gl.EnableVertexAttribArray(2);
            if (_nummern)
            {
                gl.VertexAttribPointer(3, 1, GL_FLOAT, 0, schritt, new IntPtr(Netz.Zahlen * sizeof(float)));
                gl.EnableVertexAttribArray(3);
            }
            else if (_vao == 0)
            {
                // ohne Vertex-Array bliebe Attribut 3 vom Netz der Autos eingeschaltet (GlInterface kennt kein Abschalten)
                AttributAus(gl, 3);
            }
        }

        private static unsafe void AttributAus(GlInterface gl, uint stelle)
        {
            var f = gl.GetProcAddress("glDisableVertexAttribArray");
            if (f != IntPtr.Zero)
            {
                ((delegate* unmanaged[Stdcall]<uint, void>)f)(stelle);
            }
        }

        public void Binden(GlInterface gl)
        {
            if (_vao != 0)
            {
                gl.BindVertexArray(_vao);
                return;
            }
            gl.BindBuffer(GL_ARRAY_BUFFER, _ecken);
            gl.BindBuffer(GL_ELEMENT_ARRAY_BUFFER, _indizes);
            Attribute(gl);
        }

        public void Freigeben(GlInterface gl)
        {
            if (_vao != 0)
            {
                gl.DeleteVertexArray(_vao);
            }
            if (_ecken != 0)
            {
                gl.DeleteBuffer(_ecken);
            }
            if (_indizes != 0)
            {
                gl.DeleteBuffer(_indizes);
            }
            if (_ecken != 0 && _bytes > 0)
            {
                Interlocked.Decrement(ref _lebendZahl);
                Interlocked.Add(ref _lebendBytes, -_bytes);
                _bytes = 0;
            }
            // Weisung P8-55 (W12): ein zweites Freigeben (Vorrat und Anzeige teilen Netze) tut nichts
            (_vao, _ecken, _indizes) = (0, 0, 0);
        }
    }
}
