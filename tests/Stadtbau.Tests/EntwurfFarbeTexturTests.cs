using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Stadtbau;
using Stadtbau.Core;

namespace Stadtbau.Tests;

/// <summary>
/// S 0.83.0 (Weisung P12-1009 F3, Bild Entwerfen3D/6_farbe_nachher): die Fassadenfarbe eines Entwurfs faerbt nur den Sims rot, die
/// Wand bleibt in ihrer Wandtextur. Ursache belegt: die Wand traegt die Vorgabe-Wandtextur (Texturen.WandSchicht, Welle G5a, Nico b
/// „die Texturfarbe zaehlt“), und die Textur ersetzt die Farbe; erst mit „Keine Textur (Farbe des Hauses)“ wird die Wand rot. Das
/// Spiel baut dieselbe Stadt mit demselben Engine-Weg (StadtSzene) und zeigt dasselbe. Gegenprobe: ohne Textur ist die Wand rot.
/// </summary>
public class EntwurfFarbeTexturTests
{
    private static Spieldaten D => Daten.Spiel;

    private static Entwurf Haus()
    {
        var e = new Entwurf();
        e.Setzen(Bauteile.Praefix + "building-door", 0, 0, 0, 0);
        e.Setzen(Bauteile.Praefix + "building-window-wide", 1, 0, 0, 0);
        Assert.True(e.EingangFestlegen(0));
        Assert.True(e.FarbeSetzen("fassade", "#A8452E"));
        return e;
    }

    /// <summary>Ecken des Hauses mit der Wandtextur und Ecken in einem Rotton (ohne Marke, Rot deutlich ueber Gruen).</summary>
    private static (int Textur, int Rot) Zaehlen(StadtSzene szene)
    {
        var netz = szene.HausNetz(szene.Haeuser.Single(h => h.Id.StartsWith(EntwurfAnsicht3D.ModellName, StringComparison.Ordinal)));
        var wand = Texturen.WandSchicht(EntwurfAnsicht3D.ModellName);
        var (textur, rot) = (0, 0);
        for (var i = 0; i < netz.AnzahlEcken; i++)
        {
            var (s, f) = Texturen.Lesen(netz.FarbeAn(i));
            if (s == wand)
            {
                textur++;
            }
            else if (s < 0 && f.X > f.Y * 1.8f && f.X > f.Z * 1.8f)
            {
                rot++;
            }
        }
        return (textur, rot);
    }

    [Fact]
    public void Fassadenfarbe_WandMitVorgabeTextur_NurSimsRot_OhneTexturWandRot()
    {
        var stand = EntwurfAnsicht3D.Stadt(Haus(), 0, D);
        var mit = Zaehlen(Ansicht3D.Bauen(stand, D, Ansicht3D.Einstellung.Standard).Szene);
        // so wie im Bild: die Wand traegt die Textur, rot sind nur wenige Ecken (Sims unter dem Fenster)
        Assert.True(mit.Textur > 0, "Wand ohne Vorgabe-Textur");
        Assert.True(mit.Rot > 0, "Sims nicht rot");
        Assert.True(mit.Rot < mit.Textur, $"rot {mit.Rot}, Textur {mit.Textur}");

        // Gegenprobe: Wand „Keine Textur (Farbe des Hauses)“ -> die Wandecken werden rot, keine Wandtextur mehr
        Py.Setzen(stand.Stadtdaten, Texturen.Schluessel, new PyObjekt { { EntwurfAnsicht3D.ModellName, new PyObjekt { { "wand", Texturen.WandFarbe } } } });
        var ohne = Zaehlen(Ansicht3D.Bauen(stand, D, Ansicht3D.Einstellung.Standard).Szene);
        Assert.Equal(0, ohne.Textur);
        Assert.True(ohne.Rot >= mit.Rot + mit.Textur, $"ohne Textur rot {ohne.Rot}, vorher rot {mit.Rot} + Textur {mit.Textur}");
    }
}
