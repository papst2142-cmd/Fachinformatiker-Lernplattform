using Godot;

namespace Lernplattform.GodotSpiel.Arkade.Strategie;

/// <summary>
/// Weisung ARK-107: gleiche Blicke auf die Kulisse fuer den Vergleich vorher/nachher, dazu je Blick Dreiecke und Aufrufe mit Oberflaeche.
/// Aufruf: <c>--spielprobe kulisse --aus ORDNER [--grafik niedrig|mittel|hoch] [--touch] [--teil tag|nacht]</c>. Die Karte ist aufgedeckt, das Spiel steht still.
/// </summary>
public sealed partial class AeSpielprobe
{
    private static readonly (string Name, Vector3 Ort, float Abstand)[] Blicke =
    [
        ("1_Lager", AeKarte.Lager + new Vector3(0, 0, -1), 34),
        ("2_Lager_nah", AeKarte.Lager + new Vector3(-1, 0, 1), 17),
        ("3_Wald", new Vector3(-26, 0, 30), 24),
        ("4_Fluss_Bruecke", new Vector3(AeKarte.BrueckeX, 0, -5), 30),
        ("5_Fluss_nah", new Vector3(-9, 0, -7), 17),
        ("6_Felsen", AeKarte.Steinhuegel, 22),
        ("7_Obelisk", AeKarte.Obelisk + new Vector3(0, 0, 3), 32),
        ("8_ganze_Karte", new Vector3(0, 0, -2), 100),
    ];

    private async Task Kulisse()
    {
        KulisseAufbauen();
        foreach (var (zeit, nacht) in new[] { (Sim.W.TagSekunden * 0.4f, false), (Sim.W.TagSekunden + (Sim.W.NachtSekunden * 0.5f), true) })
        {
            if (OS.GetCmdlineUserArgs().Contains(nacht ? "tag" : "nacht"))
            {
                continue;
            }
            Sim.S.Zeit = zeit;
            Sim.GebaeudeGeaendert = true;
            foreach (var (name, ort, abstand) in Blicke)
            {
                _lage = name;
                await Schauen(Sim.Karte.Auf(ort), abstand);
                await Bilder(3);
                var b = AeAufrufwacht.Messen(GetViewport());
                Zeile($"MESS Kulisse {name}{(nacht ? "_Nacht" : "_Tag")}: gesamt {b.Gesamt} = Szene {b.Szene} + Schatten {b.Schatten} + Oberflaeche {b.Oberflaeche}, {b.Dreiecke} Dreiecke");
                if (!nacht)
                {
                    Zeile($"MESS Teile {name}: " + string.Join(", ", NetzListe(_spiel).OrderByDescending(t => t.Dreiecke).Select(t => $"{t.Name} {t.Dreiecke}")));
                }
                await Bild(name + (nacht ? "_Nacht" : "_Tag"));
            }
        }
        Pruefen("Kulisse aufgenommen", true, $"{Blicke.Length} Blicke bei Tag und Nacht", immer: true);
    }

    /// <summary>Karte aufgedeckt, Spiel steht, Bruecke und jede Bauart einmal um das Lager (auch fuer <c>rechenzeit</c>).</summary>
    private void KulisseAufbauen()
    {
        Sim.Aufdecken(new Vector3(0, 0, 0), 120);
        _spiel.Pausiert = true;
        var bruecke = Sim.Bauplan(GebArt.Bruecke, Vector3.Zero, 0, pruefen: false)!;
        bruecke.Fortschritt = 1;
        Sim.FertigFuerProbe(bruecke);
        // eine kleine Siedlung um das Lager, damit jede Bauart zu sehen ist
        foreach (var art in AeOberflaeche.BauGruppen.SelectMany(g => g.Arten).Where(a => a != GebArt.Bruecke))
        {
            if (Platz(art) is { } p && Sim.Bauplan(art, p, 0, pruefen: false) is { } g)
            {
                g.Fortschritt = 1;
                Sim.FertigFuerProbe(g);
            }
        }
    }

    /// <summary>Wer die Dreiecke im Bild braucht: jedes sichtbare Netz mit seinen Stuecken (ein Netz zaehlt ganz, auch wenn nur ein Teil im Bild ist).</summary>
    private static IEnumerable<(string Name, int Dreiecke)> NetzListe(Node von)
    {
        foreach (var k in von.FindChildren("*", "GeometryInstance3D", true, false))
        {
            var (netz, stueck) = k switch
            {
                MeshInstance3D { Mesh: ArrayMesh m } i when i.IsVisibleInTree() => (m, 1),
                MultiMeshInstance3D { Multimesh: { Mesh: ArrayMesh m } mm } i when i.IsVisibleInTree() => (m, mm.VisibleInstanceCount < 0 ? mm.InstanceCount : mm.VisibleInstanceCount),
                _ => (null, 0),
            };
            if (netz is null || stueck == 0)
            {
                continue;
            }
            var n = 0;
            for (var f = 0; f < netz.GetSurfaceCount(); f++)
            {
                var ecken = netz.SurfaceGetArrayIndexLen(f);
                n += (ecken > 0 ? ecken : netz.SurfaceGetArrayLen(f)) / 3;
            }
            yield return (k.Name + (stueck > 1 ? $" ({stueck} x {n})" : ""), n * stueck);
        }
    }
}
