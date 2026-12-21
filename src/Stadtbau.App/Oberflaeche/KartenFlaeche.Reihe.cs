using Avalonia;
using Avalonia.Media;
using Stadtbau.Core;
using Texte = Stadtbau.Core.Texte;

namespace Stadtbau.Oberflaeche;

/// <summary>
/// Welle W-B S 0.30.0 (Weisung P12-136, Kurzplan P12-79 Wunsch 2): ein Baum oder Katalog-Stueck als Reihe setzen. Bedienung
/// wie „Fußweg ziehen“: Tipp Anfang, Tipp Ende (oder ein Finger zieht in einem Zug); die Vorschau zeigt jedes Stueck gruen
/// oder rot (rot = Grund, wird ausgelassen) und „+n Dreiecke“. Setzen ist EIN Schritt im Verlauf
/// (<see cref="AussenBearbeitung.ReiheSetzen"/>, gleiche Rechnung wie die Vorschau <see cref="AussenBearbeitung.ReihePlanen"/>).
/// </summary>
public sealed partial class KartenFlaeche
{

    private bool _reiheAnfangInDieserGeste;


    /// <summary>Tippen, Ziehen und Loslassen beim Setzen einer Reihe (true = verarbeitet).</summary>
    private bool ReiheAnwenden(Fingergeste.Schritt s)
    {
        var w = WeltPunkt(new Point(s.X, s.Y));
        switch (s.Art)
        {
            case Fingergeste.Art.Tippen when _nurSchieben:
                if (_rechtsDruck && !ReiheAbbrechen())
                {
                    SetzenBeenden();
                }
                return true;
            case Fingergeste.Art.Tippen:
                if (ReiheAnfang is null)
                {
                    ReiheAnfangSetzen(w.X, w.Y);
                }
                else
                {
                    ReiheBis(w.X, w.Y);
                }
                return true;
            case Fingergeste.Art.StueckZiehen:
                if (ReiheAnfang is null)
                {
                    var start = WeltPunkt(new Point(s.X - s.Dx, s.Y - s.Dy));
                    ReiheAnfangSetzen(start.X, start.Y);
                    _reiheAnfangInDieserGeste = true;
                }
                ReiheZielSetzen(w.X, w.Y);
                return true;
            case Fingergeste.Art.StueckFertig:
                ReiheBis(w.X, w.Y);
                return true;
            case Fingergeste.Art.StueckAbbrechen:
                if (_reiheAnfangInDieserGeste)
                {
                    Ablauf.ReiheZuruecksetzen();
                }
                else
                {
                    Ablauf.ReiheZielWeg();
                }
                return true;
            default:
                return false;
        }
    }

    /// <summary>Vorschau der Reihe: Linie, jedes Stueck gruen (wird gesetzt) oder rot (wird ausgelassen).</summary>
    private void ReiheZeichnen(DrawingContext ctx)
    {
        if (!ReiheAktiv)
        {
            return;
        }
        var akzent = Farbe("accent");
        if (ReiheAnfang is { } anfang)
        {
            var pa = P(anfang.X, anfang.Y);
            if (ReiheZiel is { } ziel)
            {
                ctx.DrawLine(new Pen(Pinsel("#111827"), 1.5, new DashStyle([4, 3], 0)), pa, P(ziel.X, ziel.Y));
            }
            ctx.DrawEllipse(Brushes.White, new Pen(akzent, 2), pa, GriffRadius, GriffRadius);
        }
        if (ReiheVorschau is not { } plan)
        {
            return;
        }
        var rand = new Pen(Pinsel("#111827"), 1);
        foreach (var st in plan.Stuecke)
        {
            var fuellung = Pinsel(st.Frei ? "#34D399" : "#F87171", 0.7);
            if (SetzenArt == AussenArt.Baum)
            {
                var r = Math.Max(4, AussenBearbeitung.ReiheBaumRadius * _zoom);
                ctx.DrawEllipse(fuellung, rand, P(st.X, st.Y), r, r);
            }
            else
            {
                var r = new Rect(P(st.X - (st.W / 2), st.Y - (st.T / 2)), P(st.X + (st.W / 2), st.Y + (st.T / 2)));
                if (r.Width < 6 || r.Height < 6)
                {
                    r = r.Inflate(new Thickness(Math.Max(0, (6 - r.Width) / 2), Math.Max(0, (6 - r.Height) / 2)));
                }
                ctx.DrawRectangle(fuellung, rand, r);
            }
        }
    }
}
