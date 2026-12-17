using System.Diagnostics;
using System.Numerics;
using Lernplattform.Core.Stadtbau;

namespace Stadtbau.Core;

/// <summary>
/// Welle W-B S 0.30.0 (Weisung P12-136), seit S 0.83.0 in Stadtbau.Core: Mehrfachauswahl und Reihe in der 3D-Ansicht, gleiche
/// Schritte wie die Draufsicht. Maus: Umschalt+Klick nimmt dazu oder heraus, Umschalt+Ziehen ueber freie Flaeche zieht einen
/// Rahmen im Bild (gewaehlt wird, dessen Mitte im Rahmen liegt), Ziehen an einem gewaehlten Stueck schiebt die ganze Gruppe
/// (Schatten gruen/rot wie beim einzelnen Stueck). Finger: mit „Mehrere wählen“ dasselbe mit einem Finger, zwei Finger bewegen
/// die Kamera wie immer. Reihe: Tipp Anfang, Tipp Ende oder ein Finger zieht in einem Zug. Dazu Gelaende-Pinsel und Tuer.
/// </summary>
public sealed partial class DreiAblauf
{
    private sealed record MehrDruck(AussenStelle? Stueck, bool Umschalten, Punkt Start, Vector2? Boden);

    private MehrDruck? _mehr;
    private Punkt? _mehrRahmenEnde;
    private bool _gruppeZiehen;
    private bool _reiheAnfangHier;

    /// <summary>Rahmen im Bild, den die Maus oder der Finger gerade zieht (Anfang, Ende); null = keiner.</summary>
    public (Punkt Start, Punkt Ende)? MehrRahmen => _mehr is { Stueck: null } md && _mehrRahmenEnde is { } ende ? (md.Start, ende) : null;

    /// <summary>Druck mit mehreren Stuecken? (Umschalt mit der Maus, „Mehrere wählen“, ein Stueck der Gruppe)</summary>
    private bool MehrDrucken(bool umschalt, AussenStelle? s, Punkt p)
    {
        var inGruppe = s is not null && _karte.GruppeAktiv && _karte.Gruppe.Contains(AussenBearbeitung.Ganz(s));
        if (!_karte.MehrereWaehlen && !umschalt && !inGruppe)
        {
            _mehr = null;
            return false;
        }
        _mehr = new MehrDruck(s, _karte.MehrereWaehlen || umschalt, p, BodenAn(p));
        _mehrRahmenEnde = null;
        return true;
    }

    private (double X, double Y)? BildVon(double x, double y) => Bildpunkt(x, y) is { } b ? (b.X, b.Y) : null;

    /// <summary>Fingerauswertung eines Drucks mit mehreren Stuecken (true = verarbeitet).</summary>
    private bool MehrAnwenden(Fingergeste.Schritt s)
    {
        if (_mehr is not { } md)
        {
            return false;
        }
        switch (s.Art)
        {
            case Fingergeste.Art.Tippen:
                _mehr = null;
                if (md.Stueck is { } st)
                {
                    if (md.Umschalten)
                    {
                        _karte.UmschaltenMitMeldung(st);
                    }
                    else
                    {
                        _karte.WaehlenMitMeldung(st);
                    }
                }
                else if (md.Umschalten && md.Boden is { } boden)
                {
                    // S 0.51.0: Umschalt+Klick auf gemalten Boden nimmt den ganzen Bereich dazu oder heraus
                    _karte.BereichUmschalten(boden.X, boden.Y);
                }
                return true;
            case Fingergeste.Art.StueckZiehen when md.Stueck is { } zst:
            {
                if (Projekt is not { NurLesen: false } proj || md.Boden is not { } a || BodenAn(new Punkt(s.X, s.Y)) is not { } b)
                {
                    return true;
                }
                if (!_gruppeZiehen && !_karte.Gewaehlt.Contains(AussenBearbeitung.Ganz(zst)))
                {
                    _karte.GruppeSetzen(AussenBearbeitung.Umschalten(_karte.Gewaehlt, zst));
                }
                _gruppeZiehen = true;
                GruppeVorschau(proj, b.X - a.X, b.Y - a.Y);
                return true;
            }
            case Fingergeste.Art.StueckZiehen:
                _mehrRahmenEnde = new Punkt(s.X, s.Y);
                _bild.NeuZeichnen();
                return true;
            case Fingergeste.Art.StueckFertig when _gruppeZiehen:
            {
                _mehr = null;
                _gruppeZiehen = false;
                _ziehen = false;
                var (dx, dy) = _ziehDelta;
                SchattenWeg();
                _karte.GruppeVerschieben(dx, dy);
                return true;
            }
            case Fingergeste.Art.StueckFertig:
                _mehr = null;
                if (_mehrRahmenEnde is { } ende && Projekt is { } p)
                {
                    var drin = AussenBearbeitung.ImBildRahmen(p.AussenStand, BildVon, md.Start.X, md.Start.Y, ende.X, ende.Y);
                    _karte.RahmenWaehlen(drin, md.Umschalten);
                }
                _mehrRahmenEnde = null;
                _bild.NeuZeichnen();
                return true;
            case Fingergeste.Art.StueckAbbrechen:
                _mehr = null;
                _mehrRahmenEnde = null;
                if (_gruppeZiehen)
                {
                    _gruppeZiehen = false;
                    _ziehen = false;
                    SchattenWeg();
                }
                _bild.NeuZeichnen();
                return true;
            default:
                return false;
        }
    }

    /// <summary>Schatten der verschobenen Gruppe (gleich dem Schritt, ohne Einrasten), Pruefung im Hintergrund.</summary>
    private void GruppeVorschau(Projekt proj, double dx, double dy)
    {
        _ziehen = true;
        _ziehDelta = (dx, dy);
        var schluessel = Runden(dx, dy);
        if (_schluessel == schluessel && _vorschau is not null)
        {
            return;
        }
        _schluessel = schluessel;
        var uhr = Stopwatch.StartNew();
        _vorschau = Bauen3D.GruppeVerschieben(proj.AussenStand, _karte.Gewaehlt, dx, dy, _karte.Raster);
        SchattenMs = uhr.Elapsed.TotalMilliseconds;
        PruefungAnstossen();
    }

    // ---- Reihe --------------------------------------------------------------------------------------

    private bool Reiht => _karte.ReiheAktiv && !FigurLaufen && Projekt is { NurLesen: false };

    /// <summary>Tippen und Ziehen beim Setzen einer Reihe (true = verarbeitet).</summary>
    private bool ReiheAnwenden(Fingergeste.Schritt s)
    {
        var b = BodenAn(new Punkt(s.X, s.Y));
        switch (s.Art)
        {
            case Fingergeste.Art.Tippen when b is { } t:
                ReiheTippen(t);
                return true;
            case Fingergeste.Art.StueckZiehen:
                if (_karte.ReiheAnfang is null && BodenAn(new Punkt(s.X - s.Dx, s.Y - s.Dy)) is { } start)
                {
                    _karte.ReiheAnfangSetzen(start.X, start.Y);
                    _reiheAnfangHier = true;
                }
                if (b is { } z)
                {
                    _karte.ReiheZielSetzen(z.X, z.Y);
                }
                return true;
            case Fingergeste.Art.StueckFertig when b is { } f:
                _karte.ReiheBis(f.X, f.Y);
                return true;
            case Fingergeste.Art.StueckAbbrechen:
                if (_reiheAnfangHier)
                {
                    _karte.ReiheAbbrechen();
                }
                return true;
            default:
                return false;
        }
    }

    /// <summary>Erster Tipp = Anfang, zweiter = Reihe setzen (auch fuer den Start-Test).</summary>
    public void ReiheTippen(Vector2 b)
    {
        if (_karte.ReiheAnfang is null)
        {
            _karte.ReiheAnfangSetzen(b.X, b.Y);
        }
        else
        {
            _karte.ReiheBis(b.X, b.Y);
        }
    }

    /// <summary>Start-Test: Tipp der Reihe an einem Bildpunkt.</summary>
    public void ReiheTippenFuerTests(Punkt p)
    {
        if (BodenAn(p) is { } b)
        {
            ReiheTippen(b);
        }
    }

    /// <summary>Start-Test: Maus schwebt beim Setzen einer Reihe (Vorschau bis hier).</summary>
    public void ReiheSchwebenFuerTests(Punkt p)
    {
        if (BodenAn(p) is { } b)
        {
            _karte.ReiheZielSetzen(b.X, b.Y);
        }
    }

    /// <summary>Vierecke der Vorschau einer Reihe am Boden (Welt) und ob das Stueck frei ist.</summary>
    public IEnumerable<(Vector2[] Vieleck, bool Frei)> ReiheStuecke()
    {
        if (!_karte.ReiheAktiv || _karte.ReiheVorschau is not { } plan)
        {
            yield break;
        }
        foreach (var st in plan.Stuecke)
        {
            var (hw, ht) = _karte.SetzenArt == AussenArt.Baum ? (AussenBearbeitung.ReiheBaumRadius, AussenBearbeitung.ReiheBaumRadius) : (st.W / 2, st.T / 2);
            Vector2[] vieleck =
            [
                new((float)(st.X - hw), (float)(st.Y - ht)), new((float)(st.X + hw), (float)(st.Y - ht)),
                new((float)(st.X + hw), (float)(st.Y + ht)), new((float)(st.X - hw), (float)(st.Y + ht)),
            ];
            yield return (vieleck, st.Frei);
        }
    }

    // ---- Gelaende-Pinsel (Welle E4 Nachtrag, P12-249) --------------------------------------------------

    private readonly List<Vector2> _pinselZug = [];

    /// <summary>Start-Test: Stellen des laufenden Zugs in 3D (Welt).</summary>
    public IReadOnlyList<Vector2> PinselZugPunkte => _pinselZug;

    /// <summary>Malt der Pinsel gerade in 3D (an, nicht im Figur-Modus)?</summary>
    public bool Malt => _karte.GelaendePinsel is not null && !FigurLaufen;

    /// <summary>Hoehe des Gelaendes an (x, z) aus dem aktuellen Stand (null = kein Gelaende).</summary>
    public Func<float, float, float>? GelaendeHoehe() =>
        Projekt is { } proj && AussenBearbeitung.GelaendeVon(proj.AussenStand) is { } g ? g.Hoehe : null;

    /// <summary>Punkt auf dem Gelaende unter dem Bildpunkt (auch auf schon gehobenem Gelaende).</summary>
    public Vector2? GelaendeAn(Punkt p) => Kamera?.Boden((float)p.X, (float)p.Y, Breite, Hoehe, GelaendeHoehe());

    private void PinselDruecken(Punkt p)
    {
        _pinselZug.Clear();
        if (GelaendeAn(p) is { } w)
        {
            _pinselZug.Add(w);
        }
        _bild.NeuZeichnen();
    }

    private bool PinselAnwenden(Fingergeste.Schritt s)
    {
        switch (s.Art)
        {
            case Fingergeste.Art.StueckZiehen when _pinselZug.Count > 0:
                if (GelaendeAn(new Punkt(s.X, s.Y)) is { } w && Vector2.Distance(w, _pinselZug[^1]) >= Lernplattform.Core.Spiel.Probe.Gelaende.Raster / 4)
                {
                    _pinselZug.Add(w);
                    _bild.NeuZeichnen();
                }
                return true;
            case Fingergeste.Art.StueckFertig or Fingergeste.Art.Tippen when _pinselZug.Count > 0:
                _karte.PinselZugAnwenden([.. _pinselZug]);
                _pinselZug.Clear();
                _bild.NeuZeichnen();
                return true;
            case Fingergeste.Art.StueckAbbrechen:
                // ein zweiter Finger: die Kamera bewegt sich, der angefangene Zug faellt weg (kein Schritt)
                _pinselZug.Clear();
                _bild.NeuZeichnen();
                return true;
            default:
                return false;
        }
    }

    /// <summary>Pinselkreise des laufenden Zugs als Bildpunkte (24 Ecken je Kreis, Halbmesser = Pinselgroesse).</summary>
    public IEnumerable<List<Punkt>> PinselKreise()
    {
        if (!Malt || _pinselZug.Count == 0 || Kamera is not { } k)
        {
            yield break;
        }
        var hoehe = GelaendeHoehe();
        var r = _karte.PinselGroesse;
        foreach (var m in _pinselZug)
        {
            var punkte = new List<Punkt>(24);
            for (var i = 0; i < 24; i++)
            {
                var w = i * MathF.PI * 2 / 24;
                var x = m.X + (r * MathF.Cos(w));
                var z = m.Y + (r * MathF.Sin(w));
                var y = (hoehe?.Invoke(x, z) ?? 0f) + Bauen3D.SchattenHoehe;
                if (k.Bildpunkt(new Vector3(x, y, z), Breite, Hoehe) is { } b)
                {
                    punkte.Add(new Punkt(b.X, b.Y));
                }
            }
            if (punkte.Count >= 3)
            {
                yield return punkte;
            }
        }
    }

    // ---- Tuer (S 0.28.0, Weisung P12-121) ------------------------------------------------------------

    /// <summary>Weltstelle (x, y der Karte) fuer die Tuer unter dem Bildpunkt: Treffer auf dem Kasten des Hauses, sonst Boden.</summary>
    public Vector2? TuerPunktAn(Punkt p)
    {
        if (Kamera is not { } k || Projekt is not { } proj || _karte.TuerFuer is not { } s
            || k.Strahl((float)p.X, (float)p.Y, Breite, Hoehe) is not { } strahl)
        {
            return null;
        }
        var haus = Haeuser(proj).FirstOrDefault(h => h.Stelle == s);
        // S 0.33.0 (Weisung P12-148 Frage 1 = a): Treffer auf die gezeichneten Bloecke des Hauses (dort sitzt die Tuer)
        if (haus is not null && _karte.Fassade is { } f)
        {
            // S 0.49.0: die Bloecke eines schraeg gedrehten Hauses liegen im Rahmen des Hauses, der Strahl wird dorthin gedreht
            var fein = f.Fein;
            var s0 = fein.Zurueck(new Vector2(strahl.Start.X, strahl.Start.Z));
            var r0 = fein.RichtungZurueck(new Vector2(strahl.Richtung.X, strahl.Richtung.Z));
            var (start, richtung) = (new Vector3(s0.X, strahl.Start.Y, s0.Y), new Vector3(r0.X, strahl.Richtung.Y, r0.Y));
            var naechster = f.Bloecke.Select(b => Bauen3D.Schnitt(start, richtung, new Vector3(b.X1, 0, b.Z1), new Vector3(b.X2, haus.Max.Y, b.Z2)))
                .Where(t => t is not null).Min();
            if (naechster is { } tb)
            {
                var q = start + (richtung * tb);
                return fein.Punkt(new Vector2(q.X, q.Z));
            }
        }
        if (haus is not null && Bauen3D.Schnitt(strahl.Start, strahl.Richtung, haus.Min, haus.Max) is { } t)
        {
            var q = strahl.Start + (strahl.Richtung * t);
            return new Vector2(q.X, q.Z);
        }
        return BodenAn(p);
    }

    private bool TuerAnwenden(Fingergeste.Schritt s)
    {
        var p = new Punkt(s.X, s.Y);
        switch (s.Art)
        {
            case Fingergeste.Art.Tippen:
            case Fingergeste.Art.StueckFertig:
                if (TuerPunktAn(p) is { } t)
                {
                    _karte.TuerSetzenAn(t.X, t.Y, Kamera is { } k ? Math.Max(1.5, Bauen3D.Greifen(k.Abstand) * 3) : null);
                }
                return true;
            case Fingergeste.Art.StueckZiehen:
                if (TuerPunktAn(p) is { } v)
                {
                    _karte.TuerVorschauAn(v.X, v.Y);
                }
                return true;
            case Fingergeste.Art.StueckAbbrechen:
                _karte.TuerVorschauWeg();
                return true;
            default:
                return false;
        }
    }

    /// <summary>Start-Test: Tippen beim Tuer-Setzen an einem Bildpunkt.</summary>
    public void TuerTippenFuerTests(Punkt p) => TuerAnwenden(new Fingergeste.Schritt(Fingergeste.Art.Tippen, p.X, p.Y, 0, 0, 1));

    /// <summary>Tuer des Hauses beim Tuer-Setzen als Bildpunkte: Strich am Fuss der Wand (A bis B) und Pfeil hinaus (Mitte bis Vor).</summary>
    public (Punkt A, Punkt B, Punkt Mitte, Punkt Vor)? TuerStrich()
    {
        if (Kamera is not { } k || _karte.TuerFuer is not { } s || Projekt is not { } proj || !AussenBearbeitung.Gueltig(proj.AussenStand, s))
        {
            return null;
        }
        (Vector2 P, Vector2 N)? tuer = _karte.TuerVorschau is { } v ? (v.Punkt, v.Aussen)
            : TuerSetzen.Tuer(proj.AussenStand, s) is { } t ? (t, AussenBearbeitung.HausTuerSeite(proj.AussenStand, s)) : null;
        if (tuer is not { } d)
        {
            return null;
        }
        var quer = new Vector2(-d.N.Y, d.N.X) * (Lernplattform.Core.Spiel.Probe.StadtSzene.TuerBreite / 2);
        Punkt? Bild(Vector2 q) => k.Bildpunkt(new Vector3(q.X, 0.05f, q.Y), Breite, Hoehe) is { } b ? new Punkt(b.X, b.Y) : null;
        return Bild(d.P - quer) is { } a && Bild(d.P + quer) is { } b && Bild(d.P) is { } m && Bild(d.P + (d.N * 0.5f)) is { } vor ? (a, b, m, vor) : null;
    }
}
