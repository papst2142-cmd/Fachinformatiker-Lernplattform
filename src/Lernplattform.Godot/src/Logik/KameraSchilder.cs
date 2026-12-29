using System.Numerics;
using Lernplattform.Core.Spiel.Probe;

namespace Lernplattform.GodotTeil;

/// <summary>
/// Phase 2, Teil P2-B (Weisung GP-64 Punkt 2): die Namensschilder ueber den Haeusern („Zuhause“, „Bitweiche“, auch Haeuser ohne
/// Ort wie das Stellwerk) wie im bisherigen Spiel (<c>SpielSeite.SchilderListe</c>, <c>SchildAnlegen</c>, <c>SchilderSetzen</c>):
/// Mitte unten des Schilds am Punkt <c>Schild</c> des Hauses, auf ganze Bildpunkte gerundet; liegt es ueber dem freien Bereich
/// (unter der Kopfzeile), steht aber die Front des Hauses im freien Bereich, haengt es oben an dessen Rand; nur ganz sichtbare
/// Schilder werden gezeigt, drinnen keines. Tippen fuehrt die Figur zum Ort (Zierhaus: ans Ende seines Gehwegs).
/// Ohne Godot (Tests in Lernplattform.Tests); gezeichnet in Haupt.KameraSchilder.cs.
/// </summary>
public static class KameraSchilder
{
    /// <summary>Ein Schild: Kennung, Name, Punkt ueber dem Haus, Kasten des Hauses und der Weg beim Tippen.</summary>
    public sealed record Schild(string Id, string Name, Vector3 Punkt, Vector3 KastenMin, Vector3 KastenMax, Action Gehe);

    /// <summary>Alle Schilder der Stadt: zuerst die Orte, dann die Zierhaeuser (wie die App).</summary>
    public static List<Schild> Liste(StadtSpiel spiel) =>
        [.. spiel.Szene.Orte.Select(o => new Schild(o.Id, o.Name, o.Schild, o.KastenMin, o.KastenMax, () => spiel.GeheZu(o.Id))),
            .. spiel.Szene.Zierhaeuser.Select(z => new Schild(ZierId(z), z.Name, z.Schild, z.KastenMin, z.KastenMax, () => spiel.GeheZu(z.GehX, z.GehZ)))];

    /// <summary>
    /// A 1.67.10 (Fund GU-45bs H1, Weisung GU-45bx Frage 2 = a): die Schilder gehoeren zu einer Szene. Nach der Zugfahrt (oder wenn
    /// die Szene neu geladen wird) standen sonst die Schilder der alten Stadt im Bild („Amt“ im Arkadeviertel, Knopf mit Weg in die
    /// alte Stadt), die Orte der neuen Stadt hatten keins. <see cref="Neu"/> sagt, ob die Schilder (neu) anzulegen sind: beim ersten
    /// Mal und bei jeder anderen Szene als der, fuer die sie angelegt wurden.
    /// </summary>
    public sealed class Satz
    {
        private StadtSzene? _szene;

        /// <summary>true = Schilder fuer <paramref name="spiel"/> (neu) anlegen; merkt sich dessen Szene.</summary>
        public bool Neu(StadtSpiel spiel)
        {
            if (ReferenceEquals(_szene, spiel.Szene))
            {
                return false;
            }
            _szene = spiel.Szene;
            return true;
        }
    }

    /// <summary>Kennung eines Zierhauses wie <c>SpielSeite.ZierId</c>.</summary>
    public static string ZierId(StadtZierhaus z) => "zier:" + z.Name;

    /// <summary>
    /// Lage (links, oben in Punkten) und ob das Schild ganz sichtbar ist; null = nicht zu zeigen (drinnen oder hinter der Kamera).
    /// <paramref name="w"/>/<paramref name="h"/> = Groesse des Schilds in Punkten, <paramref name="skalierung"/> = Bildpunkte je Punkt.
    /// </summary>
    public static (double Links, double Oben, bool Sichtbar)? Lage(StadtSpiel spiel, Kamera kamera, Schild s, float breite, float hoehe,
        double w, double h, (double Oben, double Unten) frei, double skalierung)
    {
        if (spiel.ImInnenraum || kamera.Bildpunkt(s.Punkt, breite, hoehe) is not { } p)
        {
            return null;
        }
        skalierung = Math.Max(1, skalierung);
        var links = Math.Round((p.X - (w / 2)) * skalierung) / skalierung;
        var oben = Math.Round((p.Y - h) * skalierung) / skalierung;
        // Nachtrag 1 zu P7-13 (Wunsch 2): nah an der Figur liegt das Schild eines Hauses oft ueber dem Bild; steht das Haus (Mitte
        // der Front am Boden) im freien Bereich, haengt das Schild oben an dessen Rand
        if (oben < frei.Oben && kamera.Bildpunkt(new Vector3((s.KastenMin.X + s.KastenMax.X) / 2, 0, s.KastenMax.Z), breite, hoehe) is { } front
            && front.Y >= frei.Oben + h && front.Y <= hoehe - frei.Unten)
        {
            oben = Math.Round(frei.Oben * skalierung) / skalierung;
        }
        var sichtbar = links >= 0 && oben >= 0 && links + w <= breite && oben + h <= hoehe;
        return (links, oben, sichtbar);
    }
}
