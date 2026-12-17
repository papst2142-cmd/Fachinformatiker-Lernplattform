using System.Numerics;
using Avalonia;
using Avalonia.Media;
using Lernplattform.Core.Spiel.Probe;
using Stadtbau.Core;
using Texte = Stadtbau.Core.Texte;

namespace Stadtbau.Oberflaeche;

/// <summary>
/// Welle S 0.28.0 (Weisung P12-121, Nico 2a 3a, Sammelliste 260): Tuer selbst setzen in der Draufsicht (die 3D-Ansicht
/// nutzt dieselben Schritte, <see cref="DreiBedienung"/>). Knopf „Tür setzen“ am gewaehlten Haus, dann eine Wand antippen
/// oder die Tuer an der Wand entlang ziehen (auch um die Ecke); jedes Loslassen ist ein Schritt. Ohne den Knopf greift ein
/// Druck auf die Tuer des gewaehlten Hauses sie direkt zum Ziehen.
/// </summary>
public sealed partial class KartenFlaeche
{

    /// <summary>Druck nah an der Tuer des gewaehlten Hauses? Dann wird sie direkt gezogen (nur dieser Zug).</summary>
    private bool TuerDirektGreifen(Point bild)
    {
        if (TuerFuer is not null || Auswahl is not { } s || _projekt is not { NurLesen: false } p || s.Art is not (AussenArt.Haus or AussenArt.Gebaeude)
            || TuerSetzen.Nicht(p.AussenStand, s) is not null || TuerSetzen.Tuer(p.AussenStand, s) is not { } t)
        {
            return false;
        }
        var b = P(t.X, t.Y);
        if (Math.Abs(b.X - bild.X) > AussenAblauf.TuerGreifen || Math.Abs(b.Y - bild.Y) > AussenAblauf.TuerGreifen)
        {
            return false;
        }
        TuerSetzenStarten(s, still: true);
        Ablauf.TuerNurZiehen = true;
        return true;
    }

    /// <summary>Fingerschritt beim Tuer-Setzen (true = verarbeitet; Ansicht schieben und zoomen gehen weiter).</summary>
    private bool TuerAnwenden(Fingergeste.Schritt s)
    {
        var w = WeltPunkt(new Point(s.X, s.Y));
        switch (s.Art)
        {
            case Fingergeste.Art.Tippen when _nurSchieben:
                if (_rechtsDruck)
                {
                    // Rechtsklick ohne Bewegung beendet das Tuer-Setzen wie Escape
                    TuerSetzenBeenden();
                }
                return true;
            case Fingergeste.Art.Tippen:
            case Fingergeste.Art.StueckFertig:
                TuerSetzenAn(w.X, w.Y);
                return true;
            case Fingergeste.Art.StueckZiehen:
                TuerVorschauAn(w.X, w.Y);
                return true;
            case Fingergeste.Art.StueckAbbrechen:
                TuerVorschauWeg();
                return true;
            default:
                return false;
        }
    }

    private static readonly IBrush TuerFarbe = new SolidColorBrush(Color.Parse("#E08A00"));

    /// <summary>Die Tuer des Hauses beim Tuer-Setzen: Waende hervorgehoben, Vorschau als Rechteck mit Pfeil hinaus.</summary>
    private void TuerZeichnen(DrawingContext ctx)
    {
        if (TuerFuer is not { } s || _projekt is not { } p || !AussenBearbeitung.Gueltig(p.AussenStand, s))
        {
            return;
        }
        var stift = new Pen(TuerFarbe, 3, new DashStyle([2, 2], 0));
        if (Fassade is { } f)
        {
            // S 0.33.0: die gezeichneten Waende (Bloecke des Hauses), an die die Tuer kommt
            foreach (var b in f.Bloecke)
            {
                if (!f.Fein.Aktiv)
                {
                    ctx.DrawRectangle(null, stift, new Rect(P(b.X1, b.Z1), P(b.X2, b.Z2)));
                    continue;
                }
                // S 0.49.0: schraeg gedrehtes Haus, die Bloecke gedreht wie im Spiel
                var e = f.Fein.Ecken(b.X1, b.Z1, b.X2, b.Z2);
                for (var i = 0; i < e.Length; i++)
                {
                    var (a, c) = (e[i], e[(i + 1) % e.Length]);
                    ctx.DrawLine(stift, P(a.X, a.Y), P(c.X, c.Y));
                }
            }
        }
        else
        {
            var e = AussenBearbeitung.HausEcken(p.AussenStand, s);
            for (var i = 0; i < e.Length; i++)
            {
                var (a, c) = (e[i], e[(i + 1) % e.Length]);
                ctx.DrawLine(stift, P(a.X, a.Y), P(c.X, c.Y));
            }
        }
        if (TuerVorschau is { } v)
        {
            TuerMarke(ctx, v.Punkt, v.Aussen);
        }
        else if (TuerSetzen.Tuer(p.AussenStand, s) is { } t)
        {
            TuerMarke(ctx, t, AussenBearbeitung.HausTuerSeite(p.AussenStand, s));
        }
    }

    private void TuerMarke(DrawingContext ctx, Vector2 t, Vector2 n)
    {
        var quer = new Vector2(-n.Y, n.X) * (StadtSzene.TuerBreite / 2);
        var a = P(t.X - quer.X, t.Y - quer.Y);
        var b = P(t.X + quer.X, t.Y + quer.Y);
        ctx.DrawLine(new Pen(Brushes.White, 9, lineCap: PenLineCap.Round), a, b);
        ctx.DrawLine(new Pen(TuerFarbe, 6, lineCap: PenLineCap.Round), a, b);
        var m = P(t.X, t.Y);
        ctx.DrawLine(new Pen(TuerFarbe, 3, lineCap: PenLineCap.Round), m, new Point(m.X + (n.X * 20), m.Y + (n.Y * 20)));
    }
}
