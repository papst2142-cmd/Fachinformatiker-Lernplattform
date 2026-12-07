using System.Numerics;

namespace Lernplattform.Spiel;

/// <summary>
/// Welle Grafik G2a (A 1.44.0, Weisung P12-567, Nico 1a): der Zeichnen-Teil eines Bilds. Er liest nur die fertige
/// <see cref="BildLage"/> und ruft die Grafikkarte nur ueber die Zeichen-Schicht (<see cref="IZeichenSchicht"/>); hier steht
/// keine Spielregel und kein direkter GL-Aufruf (Test <c>ZeichenSchichtTests</c>). Reihenfolge der Aufrufe wie vor G2a
/// (pixelgleich).
/// </summary>
public sealed partial class StadtFlaeche
{
    private static void BildZeichnen(IZeichenSchicht s, BildLage l)
    {
        s.BildBeginnen(l.Breite, l.Hoehe, l.Himmel);
        s.ZeitabfrageBeginnen();
        if (l.Szene)
        {
            SzeneZeichnen(s, l);
        }
        s.BildEnde(l.Breite, l.Hoehe);
    }

    private static void SzeneZeichnen(IZeichenSchicht s, BildLage l)
    {
        var sichtProj = l.SichtProj;
        s.SzeneBeginnen(l.Hell, l.Licht, l.Auge, l.Draussen, l.JahreszeitSzene);
        s.LichtBinden(l.Lichtkarte);
        if (l.Nachladen)
        {
            // Welle Nachladen: freigeben, hochladen, noetige Kacheln im Bild sofort (vor dem Zeichnen)
            s.KachelnNachladen(l.NachladenZiel, l.NachladenMitteX, l.NachladenMitteZ, sichtProj);
        }
        // A 1.53.1 (Weisung P12-695/697, B2): draussen die Haeuser zuerst; der Tiefentest verwirft danach die Bildpunkte von Boden,
        // Gruen und Kacheln hinter den Haeusern, bevor der teure Pixel-Shader fuer sie laeuft (vorher zuletzt: Boden gerechnet, dann
        // ueberdeckt). Gegenprobe "P695B2" zeichnet wie vorher.
        var haeuserZuerst = l.Innen is null && !Lernplattform.Core.Spiel.Probe.Gegenprobe.Ohne("P695B2");
        if (haeuserZuerst)
        {
            s.Lieferpaket(sichtProj);
            s.Haeuser(l.FernBild, sichtProj);
        }
        for (var mal = 0; mal < l.Mehrfach; mal++)
        {
            if (l.Nachladen)
            {
                // Welle Nachladen: Boden, Kacheln nah (Stadt, Paket, Kleingruen in einem Netz je Kachel), sonst Fernkaesten
                s.KachelnZeichnen(sichtProj);
            }
            else
            {
                s.Fest(l.Flaeche!, sichtProj);
            }
            if (l.Gruen is { } gruen)
            {
                s.Fest(gruen, sichtProj);
            }
            if (l.Paket is { } paket)
            {
                // Welle 327 (Weisung P12-244, Weg a): nur die Zellen im Bild, aufeinanderfolgende in einem Aufruf
                s.FestImBild(paket, sichtProj);
            }
            if (l.Ampel is { } ampel)
            {
                s.AmpelLichter(ampel, l.AmpelZeit, sichtProj);
            }
            if (l.Draussen)
            {
                // Welle D2 (Weisung P12-157): oft gleiche Modelle, je Satz ein Aufruf, nur Stuecke im Bild
                s.Instanzen(sichtProj, l.FernBild, l.Abstand, l.Licht, l.Auge);
            }
            if (mal > 0)
            {
                s.HaeuserNochmal(l.FernBild, sichtProj);
            }
        }
        if (l.Verkehr)
        {
            s.Freigeben(l.Freigeben);
            s.Autos(false, l.AltGestalten, l.AltVorlage!, l.AutoFern, l.Grafik!, l.AltLagen, l.AltAnzahl, sichtProj);
            if (l.NeuVorlage is { } neu)
            {
                s.Autos(true, l.NeuGestalten, neu, l.AutoFern, l.Grafik!, l.NeuLagen, l.NeuAnzahl, sichtProj);
            }
        }
        if (l.ZugSzene is { } zugSzene)
        {
            s.Zug(zugSzene, l.ZugLagen, l.ZugWagen, sichtProj);
        }
        if (l.ZielMarke is { } marke)
        {
            s.Marke(marke, sichtProj);
        }
        var spieler = s.Figur(l.Spieler);
        if (!l.FigurWeg)
        {
            // Welle A 0.67.0 (Sammelliste 302): im Bus sitzt die Figur im Bus der Linie (siehe Autos), sie selbst nicht
            s.Netz(spieler, l.FigurLage, sichtProj);
        }
        if (l.Innen is { } innen)
        {
            foreach (var person in l.Personen)
            {
                s.Netz(s.Figur(person.Wahl), person.Lage, sichtProj);
                if (person.Ausruf is { } ausruf)
                {
                    s.Ausruf(ausruf, sichtProj);
                }
            }
            // Welle A 0.99.0: Glastueren der Serverschraenke (zu oder offen, Scheibe halb durchsichtig)
            s.Glastueren(innen, sichtProj);
            // Welle A 1.6.0 (Sammelliste 443): Blaetter der Raumtueren (zu oder offen)
            s.TuerBlaetter(innen, sichtProj, l.IchNah);
            if (l.IchNah)
            {
                // Welle A 0.92.0: Waende 2,5 m und Decke in einem Netz (ein Aufruf; nichts ist halb durchsichtig)
                s.Decke(innen, sichtProj);
            }
            else
            {
                s.InnenWaende(sichtProj);
            }
            s.Durchsicht(false);
            s.Markierung(sichtProj);
        }
        else
        {
            if (!haeuserZuerst)
            {
                s.Lieferpaket(sichtProj);
                s.Haeuser(l.FernBild, sichtProj);
            }
            if (l.RingZeigen)
            {
                s.RingUndFigur(l.Aussehen, l.Ring, spieler, l.FigurLage, sichtProj);
            }
        }
        // Weisung P8-52 (nur Leistungsprobe): weitere Zeichenaufrufe bis zur Zahl der Stufe, ein kleines Netz unter dem Boden
        s.ProbeAufrufe(sichtProj);
        s.SzeneEnde();
    }
}
