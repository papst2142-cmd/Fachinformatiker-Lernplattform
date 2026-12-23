using Lernplattform.Core.Stadtbau;
using Stadtbau.Core;

namespace Stadtbau.GodotWerkzeug;

/// <summary>„Gebäude entwerfen“ fuer das Fenster des Werkzeugs (<see cref="IDreiEntwurf"/>): hier nur Bild, Eingabe und Vorschau.</summary>
public partial class Ansicht : IDreiEntwurf
{
    private event Action? EntwurfAnders;
    private event Action? EntwurfBereit;
    private event Action? EntwurfZurueck;

    EntwurfAblauf? IDreiEntwurf.Ablauf => _entwurf;

    IReadOnlyList<StadtbauFund> IDreiEntwurf.Funde => _entwurfFunde;

    event Action? IDreiEntwurf.Geaendert { add => EntwurfAnders += value; remove => EntwurfAnders -= value; }

    event Action? IDreiEntwurf.Bereit { add => EntwurfBereit += value; remove => EntwurfBereit -= value; }

    event Action? IDreiEntwurf.ZurueckGewuenscht { add => EntwurfZurueck += value; remove => EntwurfZurueck -= value; }

    bool IDreiEntwurf.Raster
    {
        get => _entwurfRaster;
        set => RasterSetzen(value);
    }

    bool IDreiEntwurf.Nacht
    {
        get => _entwurfNacht;
        set
        {
            EntwurfNachtSetzen(value);
            EntwurfAnders?.Invoke();
        }
    }

    void IDreiEntwurf.Oeffnen(Blueprint? weiter) => EntwurfOeffnen(weiter);

    void IDreiEntwurf.Schliessen() => EntwurfSchliessen();

    void IDreiEntwurf.TeilWaehlen(string? id) => EntwurfTeilWaehlen(id);

    void IDreiEntwurf.EbeneSetzen(int ebene) => EntwurfEbeneSetzen(ebene);

    void IDreiEntwurf.InnenraumNeu()
    {
        if (_entwurf is { } a)
        {
            a.Entwurf.EtagenNeu = true;
            EntwurfNeu();
        }
    }

    string? IDreiEntwurf.Speichern(string name) => EntwurfSpeichern(name);

    void IDreiEntwurf.KameraDrehen() => _entwurfDrei?.Drehen(45);
}
