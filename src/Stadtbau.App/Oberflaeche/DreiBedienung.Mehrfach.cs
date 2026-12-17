using System.Globalization;
using System.Numerics;
using Avalonia;
using Avalonia.Media;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel.Probe;
using Stadtbau.Core;
using Point = Avalonia.Point;
using Texte = Stadtbau.Core.Texte;

namespace Stadtbau.Oberflaeche;

/// <summary>
/// Welle W-B S 0.30.0 (Weisung P12-136): Mehrfachauswahl und Reihe in der 3D-Ansicht zeichnen. Die Auswertung (Umschalt+Klick,
/// Rahmen, Gruppe ziehen, Reihe) steht seit S 0.83.0 in <see cref="DreiAblauf"/> (Stadtbau.Core).
/// </summary>
public sealed partial class DreiBedienung
{
    /// <summary>Rahmen beim letzten Zeichnen in Bildpunkten (Start-Test).</summary>
    public Rect RahmenBild { get; private set; }

    /// <summary>Rahmen der Vorschau einer Reihe beim letzten Zeichnen (Start-Test).</summary>
    public Rect ReiheRahmen { get; private set; }

    private (double X, double Y)? BildVon(double x, double y) => Ablauf.Bildpunkt(x, y) is { } b ? (b.X, b.Y) : null;

    // ---- Zeichnen -----------------------------------------------------------------------------------

    private void MehrZeichnen(DrawingContext ctx, Kamera k, PyObjekt stand)
    {
        RahmenBild = default;
        var akzent = new SolidColorBrush(Color.Parse(Lernplattform.Design.FarbenAnwenden.Aktuell.Farben["accent"]));
        if (_karte.GruppeAktiv && !Ablauf.ZiehtStueck)
        {
            var stift = new Pen(akzent, 3);
            var huelle = default(Rect?);
            foreach (var s in _karte.Gruppe.Where(s => AussenBearbeitung.Gueltig(stand, s)))
            {
                foreach (var vieleck in Bauen3D.Umriss(stand, s))
                {
                    if (Geometrie(k, vieleck) is { } g)
                    {
                        ctx.DrawGeometry(null, RandHell, g);
                        ctx.DrawGeometry(null, stift, g);
                        huelle = huelle is { } h ? h.Union(g.Bounds) : g.Bounds;
                    }
                }
            }
            if (huelle is { } r)
            {
                var ft = new FormattedText(Texte.GruppeGewaehlt(_karte.Gruppe.Count), CultureInfo.GetCultureInfo("de-DE"), FlowDirection.LeftToRight,
                    new Typeface(FontFamily.Default), 13, Brushes.White);
                var ort = new Point(Math.Clamp(r.X, 4, Math.Max(4, Bounds.Width - ft.Width - 12)), Math.Max(4, r.Y - ft.Height - 10));
                Anzeigen.Zeichnen(ctx, ft, Texte.GruppeGewaehlt(_karte.Gruppe.Count), ort, new Size(5, 2), akzent, null, 4, Verdeckt, Bounds.Size, _anzeigen);
            }
        }
        if (Ablauf.MehrRahmen is { } mr)
        {
            var r = new Rect(new Point(mr.Start.X, mr.Start.Y), new Point(mr.Ende.X, mr.Ende.Y)).Normalize();
            ctx.DrawRectangle(new SolidColorBrush(akzent.Color, 0.12), new Pen(akzent, 2, new DashStyle([6, 4], 0)), r);
            RahmenBild = r;
        }
    }

    private void ReiheZeichnen(DrawingContext ctx, Kamera k)
    {
        ReiheRahmen = default;
        if (!_karte.ReiheAktiv)
        {
            return;
        }
        if (_karte.ReiheAnfang is { } a && BildVon(a.X, a.Y) is { } pa)
        {
            if (_karte.ReiheZiel is { } z && BildVon(z.X, z.Y) is { } pz)
            {
                ctx.DrawLine(new Pen(new SolidColorBrush(Color.Parse("#111827")), 1.5, new DashStyle([4, 3], 0)), new Point(pa.X, pa.Y), new Point(pz.X, pz.Y));
            }
            ctx.DrawEllipse(Brushes.White, RandDunkel, new Point(pa.X, pa.Y), 7, 7);
        }
        if (_karte.ReiheVorschau is not { } plan)
        {
            return;
        }
        var rahmen = default(Rect?);
        foreach (var (vieleck, frei) in Ablauf.ReiheStuecke())
        {
            if (Geometrie(k, vieleck) is { } g)
            {
                ctx.DrawGeometry(frei ? Gruen : Rot, RandDunkel, g);
                rahmen = rahmen is { } r ? r.Union(g.Bounds) : g.Bounds;
            }
        }
        ReiheRahmen = rahmen ?? default;
        var text = Texte.ReiheInfo(plan.Frei, plan.Ausgelassen, plan.Dreiecke);
        var ft = new FormattedText(text, CultureInfo.GetCultureInfo("de-DE"), FlowDirection.LeftToRight, new Typeface(FontFamily.Default), 15, Brushes.White)
        {
            MaxTextWidth = Math.Max(40, Bounds.Width - 40),
        };
        Anzeigen.Zeichnen(ctx, ft, text, new Point(8, Bounds.Height - ft.Height - 27), new Size(8, 5), new SolidColorBrush(Color.Parse("#111827"), 0.8), null, 6,
            Verdeckt, Bounds.Size, _anzeigen);
    }
}
