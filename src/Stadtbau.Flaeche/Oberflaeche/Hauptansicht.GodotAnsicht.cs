using Stadtbau.Core;
using Texte = Stadtbau.Core.Texte;

namespace Stadtbau.Oberflaeche;

/// <summary>
/// 3D aus <see cref="StadtbauApp.Drei"/> an der Stelle der Karte oder des Grundrisses: dieselben Spalten links und rechts, dasselbe
/// Projekt, derselbe Ablauf. „Gebäude entwerfen“ hat eigene Spalten (<see cref="EntwurfBauen"/>).
/// </summary>
public partial class Hauptansicht
{
    private Border? _dreiRahmen;
    private ContentControl? _dreiPlatz;
    private readonly ContentControl _entwurfMitte = new();
    private readonly ContentControl _aussenMitte = new();
    private readonly ContentControl _innenMitte = new();
    private readonly ContentControl _spielRaumMitte = new();

    /// <summary>Das 2D-Bild je Platz (Karte, Grundriss, Raum des Spiels).</summary>
    private readonly Dictionary<ContentControl, Control> _zweiDBild = [];
    private bool _dreiDa;

    /// <summary>Ist 3D gerade zu sehen (Stadt, Innenraum oder „Gebäude entwerfen“)?</summary>
    public bool ZeigtDrei => _dreiDa;

    /// <summary>Ist „Gebäude entwerfen“ offen?</summary>
    public bool ZeigtEntwurf => _dreiDa && _dreiPlatz == _entwurfMitte;

    /// <summary>3D mit dem offenen Projekt zeigen. <paramref name="ziel"/>: <see cref="GodotAnsicht.ZielSchalter"/>. Ohne Projekt
    /// nur fuer „Gebäude entwerfen“.</summary>
    public void DreiZeigen(string? ziel = null)
    {
        if (_projekt is null && ziel != GodotAnsicht.ZielEntwurf)
        {
            return;
        }
        if (StadtbauApp.Drei is not { } drei)
        {
            Melden(Texte.Ansicht3DFehlt);
            return;
        }
        if (ziel != GodotAnsicht.ZielEntwurf && EntwurfOffen is not null)
        {
            // fuer Stadt und Raeume macht der Editor Platz
            _ = EntwurfVerlassenAsync(() => DreiZeigen(ziel));
            return;
        }
        if (ziel == GodotAnsicht.ZielEntwurf)
        {
            Karte.SetzenBeenden();
            _innen = false;
            _geschichteOffen = false;
            _inhalt.Content = _entwurfSeite ??= EntwurfBauen(drei);
            DreiEinsetzen(drei, _entwurfMitte);
        }
        else if (GodotAnsicht.InnenAus(ziel) is { } ort)
        {
            var raum = SpielRaeume.Ist(ort);
            if (raum ? !ZeigtSpielRaeume || _spielRaumOffen != ort : !_innen || ZeigtSpielRaeume || _ort != ort)
            {
                if (raum)
                {
                    SpielRaeumeZeigen(ort);
                }
                else
                {
                    OrtOeffnen(ort);
                }
            }
            DreiEinsetzen(drei, raum ? _spielRaumMitte : _innenMitte);
        }
        else
        {
            if (_innen || _geschichteOffen || _inhalt.Content != _kartenAnsicht)
            {
                ReiterZeigen(innen: false);
            }
            DreiEinsetzen(drei, _aussenMitte);
        }
        drei.Zeigen(_projekt, ziel);
        VorschauZeigen();
        drei.Platz.Focus();
        KnoepfeFreigeben();
        LeisteZeigen();
        InnenLeistenZeigen();
    }

    private void DreiEinsetzen(IDreiAnsicht drei, ContentControl platz)
    {
        if (_dreiRahmen is null)
        {
            // ist 3D schon wieder zu, gehoert seine Meldung nicht mehr in die Zeile unten
            drei.Meldung = text =>
            {
                if (ZeigtDrei || ZeigtEntwurf)
                {
                    Melden(text);
                }
            };
            drei.Aussen = Karte.Ablauf;
            drei.Innen = ort => (SpielRaeume.Ist(ort) ? SpielRaumFlaeche : Flaeche).Ablauf;
            drei.VorschauGeaendert += VorschauZeigen;
            var warten = Schrift.Text("", "Mittel", farbe: "Pinsel.muted");
            warten.HorizontalAlignment = HorizontalAlignment.Center;
            warten.VerticalAlignment = VerticalAlignment.Center;
            warten.IsHitTestVisible = false;
            drei.Platz.BildlosGeaendert += text => warten.Text = text ?? "";
            _dreiRahmen = BildRahmen(new Panel { Children = { drei.Platz, warten } });
            drei.Platz.Gezeigt += da =>
            {
                _dreiDa = da;
                if (!da && _dreiPlatz == _entwurfMitte && _projekt is not null)
                {
                    // im Editor gespeicherte Gebaeude stehen danach links bei den Blueprints
                    BlueprintsZeigen();
                }
            };
        }
        if (_dreiPlatz != platz || platz.Content != _dreiRahmen)
        {
            if (_dreiPlatz is { } alt && alt.Content == _dreiRahmen)
            {
                alt.Content = _zweiDBild.GetValueOrDefault(alt);
            }
            _dreiPlatz = platz;
            platz.Content = _dreiRahmen;
        }
    }

    private static Border BildRahmen(Control bild) =>
        new Bildrahmen { Child = bild, CornerRadius = new CornerRadius(12), ClipToBounds = true, BorderThickness = new Thickness(1) }
            .Farbe(Border.BorderBrushProperty, "Pinsel.border").Farbe(Border.BackgroundProperty, "Pinsel.bg");

    /// <summary>Das 2D-Bild eines Platzes anmelden und zeigen.</summary>
    private ContentControl MitteBauen(ContentControl platz, Control bild)
    {
        _zweiDBild[platz] = BildRahmen(bild);
        platz.Content = _zweiDBild[platz];
        return platz;
    }

    /// <summary>Statt 3D wieder die Karte, den Grundriss oder den Raum des Spiels zeigen (derselbe Ort, dieselbe Auswahl).</summary>
    private void ZweiDZeigen()
    {
        if (_dreiPlatz is not { } platz || platz == _entwurfMitte || platz.Content != _dreiRahmen)
        {
            return;
        }
        platz.Content = _zweiDBild[platz];
        if (platz == _aussenMitte)
        {
            Karte.InvalidateVisual();
        }
        KnoepfeFreigeben();
        LeisteZeigen();
        InnenLeistenZeigen();
    }

    /// <summary>Die Stadt draussen zeigen; ist sie schon zu sehen (Karte oder 3D), bleibt sie so.</summary>
    private void DraussenZeigen()
    {
        if (_innen || _geschichteOffen || _inhalt.Content != _kartenAnsicht)
        {
            ReiterZeigen(innen: false);
        }
    }
}
