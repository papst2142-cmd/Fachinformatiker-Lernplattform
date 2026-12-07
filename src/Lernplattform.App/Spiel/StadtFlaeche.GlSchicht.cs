using System.Numerics;
using Avalonia.OpenGL;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using static Avalonia.OpenGL.GlConsts;

namespace Lernplattform.Spiel;

/// <summary>
/// Welle Grafik G2a (A 1.44.0, Weisung P12-567): die Zeichen-Schicht mit OpenGL hinter <see cref="IZeichenSchicht"/>. Jede Methode
/// macht genau die GL-Aufrufe, die das Bild vor G2a an dieser Stelle machte (die Teile stammen woertlich aus dem alten
/// <c>OnOpenGlRender</c>); laden, was noch fehlt (Figuren, Ring, Decke, Zug, Autos), bleibt hier, weil es die Grafikkarte braucht.
/// </summary>
public sealed partial class StadtFlaeche
{
    private GlSchicht? _glSchicht;

    private sealed class GlSchicht(StadtFlaeche f) : IZeichenSchicht
    {
        /// <summary>GL-Zugang dieses Bilds (vor jedem Bild gesetzt).</summary>
        public GlInterface Gl { get; set; } = null!;

        public void BildBeginnen(int breite, int hoehe, Vector3 himmel)
        {
            var gl = Gl;
            // Welle Grafik G1: bei Aufloesung unter 100 % in den eigenen Bildspeicher (Mittel: wie vorher)
            var (zeichenBreite, zeichenHoehe) = f.GrafikBildBeginnen(gl, breite, hoehe);
            gl.Viewport(0, 0, zeichenBreite, zeichenHoehe);
            gl.ClearColor(himmel.X, himmel.Y, himmel.Z, 1f);
            gl.ClearDepth(1f);
            gl.Enable(GL_DEPTH_TEST);
            gl.DepthFunc(GlLequal);
            gl.DepthMask(1);
            gl.Clear(GL_COLOR_BUFFER_BIT | GL_DEPTH_BUFFER_BIT);
        }

        public void ZeitabfrageBeginnen() => f.ZeitabfrageBeginnen();

        public void SzeneBeginnen(float hell, Tageslicht.Licht licht, Vector3 auge, bool draussen, StadtSzene? szene)
        {
            var gl = Gl;
            // A 1.53.1 (Weisung P12-695): Programmsatz der Jahreszeit dieser Szene (fest im Shader)
            f.ProgrammeWaehlen(gl, Jahreszeitnummer(draussen, szene));
            f.TexturenBinden(gl, draussen);
            f.JahreszeitBinden(gl, draussen, szene);
            // B-08 (B3): dieselben Werte in jedes Stadt-Programm (voll und Teile), dann das volle benutzen
            foreach (var o in f.HauptFamilie())
            {
                gl.UseProgram(o.Programm);
                gl.Uniform1f(o.Hell, hell);
                LichtSetzen(gl, o.Licht, licht, auge);
                f.DunstSetzen(gl, o.Dunst);
                gl.Uniform1f(o.Durch, 0f);
            }
            f._durchJetzt = 0f;
            f.ProgrammNormal(gl);
        }

        public void LichtBinden(Lichtkarte? karte) => f.LichtkarteBinden(Gl, karte);

        public void KachelnNachladen((float X, float Z)? ziel, float mitteX, float mitteZ, Matrix4x4 sichtProj)
        {
            f.NachladenTakt(Gl, ziel, mitteX, mitteZ, sichtProj);
            f.ProgrammNormal(Gl);
        }

        public void KachelnZeichnen(Matrix4x4 sichtProj) => f.NachladenZeichnen(Gl, sichtProj);

        public void Fest(GlNetz netz, Matrix4x4 sichtProj) => f.ZeichnenFest(Gl, netz, sichtProj);

        public void FestImBild(GlNetz netz, Matrix4x4 sichtProj) => f.ZeichnenFestImBild(Gl, netz, sichtProj);

        public void AmpelLichter(GlNetz netz, double zeit, Matrix4x4 sichtProj) => f.AmpelLichterZeichnen(Gl, netz, zeit, sichtProj);

        public void Instanzen(Matrix4x4 sichtProj, bool fernBild, float abstand, Tageslicht.Licht licht, Vector3 auge) =>
            f.InstanzenZeichnen(Gl, sichtProj, fernBild, abstand, licht, auge);

        public void HaeuserNochmal(bool fernBild, Matrix4x4 sichtProj)
        {
            foreach (var haus in f._haeuser.Keys)
            {
                if (f.HausNetzImBild(haus, fernBild, sichtProj) is { } netz && !f.HausVerdeckt(haus, netz))
                {
                    f.ZeichnenFest(Gl, netz, sichtProj);
                }
            }
        }

        public void Freigeben(List<GlNetz> netze)
        {
            foreach (var netz in netze)
            {
                netz.Freigeben(Gl);
            }
            netze.Clear();
        }

        public void Autos(bool neu, List<FestVerkehr.Gestalt>? gestalten, Verkehr vorlage, bool fern, GrafikBibliothek grafik, Matrix4x4[] lagen, int anzahl,
            Matrix4x4 sichtProj)
        {
            var netze = neu ? f._neuNetze : f._autoNetze;
            if (!netze.TryGetValue(fern, out var netz))
            {
                netz = GlNetz.LadenMitNummern(Gl, AutoNetze(vorlage, gestalten, grafik, fern, f._gw.AutosHalb));
                netze[fern] = netz;
            }
            f.ZeichnenAutos(Gl, netz, anzahl, sichtProj, lagen);
        }

        public void Zug(StadtSzene szene, Matrix4x4[] lagen, int wagen, Matrix4x4 sichtProj)
        {
            if (!ReferenceEquals(f._zugSzene, szene) || f._zugNetz is null)
            {
                f._zugNetz?.Freigeben(Gl);
                f._zugNetz = GlNetz.LadenMitNummern(Gl, szene.ZugNetze());
                f._zugSzene = szene;
            }
            var aufrufe = f._aufrufe;
            f.ZeichnenAutos(Gl, f._zugNetz, wagen, sichtProj, lagen);
            f.LetzteZugAufrufe = f._aufrufe - aufrufe;
            f.LetzteZugDreiecke = f._zugNetz.Anzahl / 3;
        }

        public GlNetz Figur(in FigurWahl wahl) => f.FigurNetz(Gl, wahl.Id, wahl.Aussehen, wahl.Kleidung, wahl.Bewegung, wahl.Bild, wahl.OhneKopf);

        public void Netz(GlNetz netz, Matrix4x4 modell, Matrix4x4 sichtProj) => f.Zeichnen(Gl, netz, modell, sichtProj);

        public void Marke(Matrix4x4 modell, Matrix4x4 sichtProj)
        {
            if (f._marke is not null)
            {
                f.Zeichnen(Gl, f._marke, modell, sichtProj);
            }
        }

        public void Ausruf(Matrix4x4 modell, Matrix4x4 sichtProj)
        {
            if (f._ausruf is not null)
            {
                f.Zeichnen(Gl, f._ausruf, modell, sichtProj);
            }
        }

        public void Glastueren(Innenraum innen, Matrix4x4 sichtProj) => f.GlastuerenZeichnen(Gl, innen, sichtProj);

        public void TuerBlaetter(Innenraum innen, Matrix4x4 sichtProj, bool ich) => f.TuerBlaetterZeichnen(Gl, innen, sichtProj, ich);

        public void Decke(Innenraum innen, Matrix4x4 sichtProj)
        {
            var gl = Gl;
            if (f._decke is not { } decke || !ReferenceEquals(decke.Raum, innen))
            {
                f._decke?.Netz.Freigeben(gl);
                decke = (innen, GlNetz.Laden(gl, innen.IchHuelle()));
                f._decke = decke;
            }
            f.DurchSetzen(gl, 0f);
            f.Zeichnen(gl, decke.Netz, Matrix4x4.Identity, sichtProj);
        }

        public void InnenWaende(Matrix4x4 sichtProj)
        {
            foreach (var (wand, netz) in f._innenWaende)
            {
                f.DurchSetzen(Gl, f._durchsichtig.Contains(wand) ? 1f : 0f);
                f.Zeichnen(Gl, netz, Matrix4x4.Identity, sichtProj);
            }
        }

        public void Durchsicht(bool an) => f.DurchSetzen(Gl, an ? 1f : 0f);

        public void Markierung(Matrix4x4 sichtProj)
        {
            if (f.Markierung(Gl) is { } markierung)
            {
                f.DurchSetzen(Gl, 1f);
                f.Zeichnen(Gl, markierung, Matrix4x4.Identity, sichtProj);
                f.DurchSetzen(Gl, 0f);
            }
        }

        public void Lieferpaket(Matrix4x4 sichtProj) => f.LieferpaketZeichnen(Gl, sichtProj);

        public void Haeuser(bool fernBild, Matrix4x4 sichtProj)
        {
            foreach (var haus in f._haeuser.Keys)
            {
                // Welle D1 (Teile A und B): Haeuser ausserhalb des Bilds nicht zeichnen, fern die Fernform
                if (f.HausNetzImBild(haus, fernBild, sichtProj) is not { } netz)
                {
                    continue;
                }
                // Welle Grafik G3a: sicher hinter anderen Haeusern (zaehlt wie gezeichnet, Bild gleich)
                if (f.HausVerdeckt(haus, netz))
                {
                    continue;
                }
                f.DurchSetzen(Gl, f._verdeckt.Contains(haus) ? 1f : 0f);
                f.ZeichnenFest(Gl, netz, sichtProj);
            }
            f.DurchSetzen(Gl, 0f);
        }

        public void RingUndFigur(PyObjekt? aussehen, Matrix4x4 ring, GlNetz spieler, Matrix4x4 figurLage, Matrix4x4 sichtProj)
        {
            var gl = Gl;
            gl.Disable(GL_DEPTH_TEST);
            f.Zeichnen(gl, f.Ring(gl, aussehen), ring, sichtProj);
            gl.Enable(GL_DEPTH_TEST);
            gl.Clear(GL_DEPTH_BUFFER_BIT);
            f.Zeichnen(gl, spieler, figurLage, sichtProj);
        }

        public void ProbeAufrufe(Matrix4x4 sichtProj)
        {
            while (f._aufrufe < StadtFlaeche.ProbeAufrufe && f._marke is not null)
            {
                f.Zeichnen(Gl, f._marke, Matrix4x4.CreateTranslation(0f, -50f, 0f), sichtProj);
            }
        }

        public void SzeneEnde()
        {
            if (Gl.IsBindVertexArrayAvailable)
            {
                Gl.BindVertexArray(0);
            }
        }

        public void BildEnde(int breite, int hoehe)
        {
            f.ZeitabfrageEnde();
            f.GrafikBildEnde(breite, hoehe);
            Gl.Disable(GL_DEPTH_TEST);
        }
    }
}
