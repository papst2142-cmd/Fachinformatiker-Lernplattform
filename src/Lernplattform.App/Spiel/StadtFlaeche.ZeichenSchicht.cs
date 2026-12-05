using System.Numerics;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;

namespace Lernplattform.Spiel;

public sealed partial class StadtFlaeche
{
    /// <summary>
    /// Welle Grafik G2a (A 1.44.0, Weisung P12-567): die Zeichen-Schicht der 3D-Flaeche. Der Zeichnen-Teil eines Bilds
    /// (<c>StadtFlaeche.BildZeichnen</c>) ruft die Grafikkarte nur ueber diese Schnittstelle, nie direkt; heute steht OpenGL dahinter
    /// (<c>StadtFlaeche.GlSchicht</c>), spaeter auch ein eigener Zeichen-Strang (G2b) oder Vulkan (G4). Jede Methode macht genau die
    /// Aufrufe, die das Bild vor G2a an dieser Stelle machte (gleiche Reihenfolge, darum pixelgleich).
    /// </summary>
    private interface IZeichenSchicht
    {
        /// <summary>Bildspeicher waehlen (Aufloesung der Grafikstufe), Bereich setzen, Farbe und Tiefe loeschen.</summary>
        void BildBeginnen(int breite, int hoehe, Vector3 himmel);

        /// <summary>Zeitmessung der Grafikkarte fuer dieses Bild beginnen.</summary>
        void ZeitabfrageBeginnen();

        /// <summary>Programm der Szene mit Helligkeit, Licht, Dunst; nichts durchsichtig.</summary>
        void SzeneBeginnen(float hell, Tageslicht.Licht licht, Vector3 auge, bool draussen, StadtSzene? szene);

        /// <summary>Welle G5b: gebackenes Licht des Bodens binden (null = aus, innen und solange es gerechnet wird).</summary>
        void LichtBinden(Lichtkarte? karte);

        /// <summary>Kacheln freigeben und hochladen (Nachladen), danach wieder das Programm der Szene.</summary>
        void KachelnNachladen((float X, float Z)? ziel, float mitteX, float mitteZ, Matrix4x4 sichtProj);

        /// <summary>Boden und Kacheln der Karte mit Nachladen.</summary>
        void KachelnZeichnen(Matrix4x4 sichtProj);

        /// <summary>Ein festes Netz (Stadt, Kleingruen) ganz.</summary>
        void Fest(GlNetz netz, Matrix4x4 sichtProj);

        /// <summary>Ein festes Netz, nur die Zellen im Bild (Paket-Netz).</summary>
        void FestImBild(GlNetz netz, Matrix4x4 sichtProj);

        /// <summary>Lampen der Ampeln zur Fahrzeit <paramref name="zeit"/>.</summary>
        void AmpelLichter(GlNetz netz, double zeit, Matrix4x4 sichtProj);

        /// <summary>Oft gleiche Modelle (je Satz ein Aufruf).</summary>
        void Instanzen(Matrix4x4 sichtProj, bool fernBild, float abstand, Tageslicht.Licht licht, Vector3 auge);

        /// <summary>Alle Haeuser im Bild ohne Durchsicht (nur die Leistungsprobe zeichnet die Stadt mehrfach).</summary>
        void HaeuserNochmal(bool fernBild, Matrix4x4 sichtProj);

        /// <summary>Netze, die nach einem fertigen Uebergang nicht mehr gebraucht werden, freigeben.</summary>
        void Freigeben(List<GlNetz> netze);

        /// <summary>Autos oder Festgestalten eines Satzes (<paramref name="neu"/> = neuer Satz im Uebergang) mit fertigen Lagen.</summary>
        void Autos(bool neu, List<FestVerkehr.Gestalt>? gestalten, Verkehr vorlage, bool fern, GrafikBibliothek grafik, Matrix4x4[] lagen, int anzahl,
            Matrix4x4 sichtProj);

        /// <summary>Der Zug mit fertigen Lagen der Wagen.</summary>
        void Zug(StadtSzene szene, Matrix4x4[] lagen, int wagen, Matrix4x4 sichtProj);

        /// <summary>Netz einer Figur (einmal geladen je Schluessel).</summary>
        GlNetz Figur(in FigurWahl wahl);

        /// <summary>Ein Netz mit einer Lage.</summary>
        void Netz(GlNetz netz, Matrix4x4 modell, Matrix4x4 sichtProj);

        /// <summary>Marke am Ziel (wenn geladen).</summary>
        void Marke(Matrix4x4 modell, Matrix4x4 sichtProj);

        /// <summary>Ausrufezeichen ueber einer Person (wenn geladen).</summary>
        void Ausruf(Matrix4x4 modell, Matrix4x4 sichtProj);

        /// <summary>Glastueren der Serverschraenke.</summary>
        void Glastueren(Innenraum innen, Matrix4x4 sichtProj);

        /// <summary>Blaetter der Raumtueren.</summary>
        void TuerBlaetter(Innenraum innen, Matrix4x4 sichtProj, bool ich);

        /// <summary>Waende und Decke der Ich-Sicht drinnen (ein Netz).</summary>
        void Decke(Innenraum innen, Matrix4x4 sichtProj);

        /// <summary>Waende drinnen, die verdeckenden halb durchsichtig.</summary>
        void InnenWaende(Matrix4x4 sichtProj);

        /// <summary>Durchsicht des Programms der Szene an oder aus.</summary>
        void Durchsicht(bool an);

        /// <summary>Vorschau und Rahmen beim Einrichten (wenn noetig).</summary>
        void Markierung(Matrix4x4 sichtProj);

        /// <summary>Pakete vor der Haustuer.</summary>
        void Lieferpaket(Matrix4x4 sichtProj);

        /// <summary>Haeuser im Bild, die verdeckenden halb durchsichtig.</summary>
        void Haeuser(bool fernBild, Matrix4x4 sichtProj);

        /// <summary>Kreis um die Figur ohne Tiefenpruefung, danach die Figur noch einmal ganz vorn.</summary>
        void RingUndFigur(Core.Daten.PyObjekt? aussehen, Matrix4x4 ring, GlNetz spieler, Matrix4x4 figurLage, Matrix4x4 sichtProj);

        /// <summary>Nur Leistungsprobe: weitere Aufrufe bis zur Zahl der Stufe.</summary>
        void ProbeAufrufe(Matrix4x4 sichtProj);

        /// <summary>Ende der Szene (Vertex-Array loesen).</summary>
        void SzeneEnde();

        /// <summary>Zeitmessung beenden, eigenen Bildspeicher strecken, Tiefe aus.</summary>
        void BildEnde(int breite, int hoehe);
    }
}

/// <summary>Welle Grafik G2a: welche Figur gezeichnet wird (Schluessel des Netzes; wie die Argumente von <c>FigurNetz</c>).</summary>
internal readonly record struct FigurWahl(string Id, Core.Daten.PyObjekt? Aussehen, IReadOnlyList<Figur.Stueck>? Kleidung = null, string? Bewegung = null,
    int Bild = -1, bool OhneKopf = false);

/// <summary>Welle Grafik G2a: eine Person drinnen (Figur, Lage, Ausrufezeichen darueber oder null).</summary>
internal readonly record struct PersonBild(FigurWahl Wahl, Matrix4x4 Lage, Matrix4x4? Ausruf);
