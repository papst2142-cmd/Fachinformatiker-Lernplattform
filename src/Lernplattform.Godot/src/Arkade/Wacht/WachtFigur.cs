using System;
using System.Linq;
using Godot;
using Lernplattform.GodotSpiel.Arkade.Rpg;
using Lernplattform.GodotSpiel.Figuren;

namespace Lernplattform.GodotSpiel.Arkade.Wacht;

/// <summary>
/// Wer die Laterne traegt (Weisung ARK-26 Punkt 7, Skizze 01_b): der Waechter mit Kapuze und kurzem braunem Haar, die Waechterin ohne Kapuze mit
/// langem rotbraunem Haar. Beide aus den Figuren der App in Waldlaeufer-Kleidung; die Kraefte sind gleich, nur das Aussehen unterscheidet sich.
/// </summary>
public static class WachtFigur
{
    public static Node3D Bauen(bool frau)
    {
        // ohne Kapuze braucht das Haar seine ganze Form (Haar statt Haar_kapuze), deshalb rohesHaar fuer die Waechterin
        var f = frau ? FigurModell.Bauen("frau", "ranger", "lang", false, fern: false, rohesHaar: true) : FigurModell.Bauen("mann", "ranger", "kurz", false, fern: false);
        f.Wurzel.Scale = Vector3.One * f.Skala;
        // vor allem anderen: auch die Kapuze teilt ihr Netz mit anderen Figuren
        RpgHalten.Alles(f.Wurzel);
        if (frau)
        {
            foreach (var kapuze in f.Kleidung.Where(n => n.Name.ToString().Contains("_Hood", StringComparison.Ordinal)).ToList())
            {
                kapuze.GetParent().RemoveChild(kapuze);
                kapuze.Free();
            }
        }
        // Haar und Brauen sind grau gemalt und werden wie in der Stadt eingefaerbt
        var farbe = new Color(frau ? "8c3f22" : "6b4a33") / (141f / 255f);
        foreach (var netz in f.Haar.Concat(f.Haut))
        {
            for (var i = 0; i < netz.Mesh.GetSurfaceCount(); i++)
            {
                if (netz.Mesh.SurfaceGetMaterial(i) is StandardMaterial3D m && m.ResourceName.Contains("Hair", StringComparison.Ordinal))
                {
                    var neu = RpgHalten.Fest((StandardMaterial3D)m.Duplicate());
                    neu.AlbedoColor = farbe;
                    netz.SetSurfaceOverrideMaterial(i, neu);
                }
            }
        }
        return f.Wurzel;
    }
}
