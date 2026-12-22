using Stadtbau.Core;
using Texte = Stadtbau.Core.Texte;

namespace Stadtbau.Oberflaeche;

/// <summary>Knoepfe unten im Bild der Innenraeume und der „Räume des Spiels“ und ihr Wechsel nach 3D (<see cref="DreiZeigen"/>).</summary>
public sealed partial class Hauptansicht
{
    private readonly List<(ContentControl Platz, Button Menue)> _innenMenues3D = [];

    private readonly List<Fussleiste> _innenFuss = [];

    /// <summary>Knoepfe unten im Bild eines Innenraums. <paramref name="einrasten"/>: ohne = nur ansehen.</summary>
    private Fussleiste InnenFussBauen(ContentControl platz, GrundrissFlaeche bild, CheckBox? einrasten)
    {
        var fuss = new Fussleiste(MitteBauen(platz, bild));
        fuss.Knopf("+", Texte.Vergroessern, Texte.ZoomTipp, () => KameraSchritt(DreiKamera.Naeher, bild.Vergroessern));
        fuss.Knopf("−", Texte.Verkleinern, Texte.ZoomTipp, () => KameraSchritt(DreiKamera.Weiter, bild.Verkleinern));
        fuss.Knopf(Texte.GanzerRaumKurz, Texte.GanzenRaumZeigen, Texte.GanzenRaumZeigenTipp, () => KameraSchritt(DreiKamera.Ganz, bild.Einpassen));
        _innenMenues3D.Add((platz, Menue3D(fuss)));
        if (einrasten is not null)
        {
            EinrastenKnopf(fuss, einrasten, Texte.EinrastenInnenTipp);
        }
        fuss.HoeheGeaendert += h => bild.UntenFrei = h;
        fuss.SeitenGeaendert += (links, rechts) => bild.SeitenFrei = (links, rechts);
        _innenFuss.Add(fuss);
        InnenLeistenZeigen();
        return fuss;
    }

    /// <summary>„Anzeigen ▾“ gibt es drinnen nur in 3D.</summary>
    private void InnenLeistenZeigen()
    {
        foreach (var (platz, menue) in _innenMenues3D)
        {
            menue.IsVisible = _dreiRahmen is not null && platz.Content == _dreiRahmen;
        }
    }

    private void Innen3DOeffnen()
    {
        if ((ZeigtSpielRaeume ? _spielRaumOffen : _ort) is not { } ort)
        {
            return;
        }
        if (Innen3D.Nicht(ort) is { } grund)
        {
            Melden(grund);
            return;
        }
        DreiZeigen(GodotAnsicht.ZielInnen(ort));
    }
}
