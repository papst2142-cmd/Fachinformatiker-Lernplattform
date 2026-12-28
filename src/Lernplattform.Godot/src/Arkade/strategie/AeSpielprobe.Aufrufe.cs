using Godot;

namespace Lernplattform.GodotSpiel.Arkade.Strategie;

/// <summary>
/// Weisung ARK-107: Aufrufe der schwersten Szene mit Oberflaeche. Alles, was im Spiel gezeichnet werden kann, steht zugleich im Bild
/// (alle Gebaeudearten fertig und als Baustelle, alle sechs Wesenarten, beide Baumformen, Leute mit Hut und Werkzeug, Schuesse, Auswahl),
/// dazu nacheinander jede Tafel in jedem Auswahlzustand. Schwerer kann kein Bild des Spiels werden.
/// Aufruf: <c>--spielprobe aufrufe [--touch] [--grafik niedrig|mittel|hoch] [--aus ORDNER]</c>.
/// </summary>
public sealed partial class AeSpielprobe
{
    private string _lage = "";
    private AeAufrufwacht? _wacht;

    private string Lage() => $"{_was} {_lage} Tag {Sim.Tag} {(Sim.IstNacht ? "Nacht" : "Tag")}, {Sim.S.Leute.Count} Leute, {Sim.S.Wesen.Count} Wesen, {Sim.S.Gebaeude.Count} Gebaeude, gewaehlt {_spiel.Bild.Auswahl.Count}/{_spiel.Bild.GewaehltesGebaeude}/{_spiel.Bild.GewaehltesWesen}, Baumenue {Ob.BauOffen}, Feldbuch {Ob.FeldbuchOffen}, Uebersicht {Ob.PauseOffen}, Ende {Ob.EndeOffen}";

    private async Task Aufrufe()
    {
        await Aufstellen();
        // alle Arten Leute, damit Huete und Werkzeuge im Bild sind
        var mitte = AeKarte.Lager;
        var arten = Enum.GetValues<WesenArt>();
        for (var i = 0; i < arten.Length * 3; i++)
        {
            Sim.S.Wesen.Add(new Wesen { Id = 91000 + i, Art = arten[i % arten.Length], Pos = Sim.Karte.Auf(mitte + new Vector3(-10 + (i % 6 * 4), 0, -14 - (i / 6 * 3))), Leben = 5000 });
        }
        var gesetzt = 0;
        foreach (var art in AeOberflaeche.BauGruppen.SelectMany(g => g.Arten).Where(a => a != GebArt.Bruecke))
        {
            foreach (var fertig in new[] { true, false })
            {
                if (Platz(art) is { } p && Sim.Bauplan(art, p, 0, pruefen: false) is { } g)
                {
                    g.Fortschritt = fertig ? 1 : 0.5f;
                    if (fertig)
                    {
                        Sim.FertigFuerProbe(g);
                    }
                    gesetzt++;
                }
            }
        }
        var feuer = Sim.S.Gebaeude.Count(g => g.Art == GebArt.Leuchtfeuer);
        Zeile($"SPIELPROBE aufgestellt: {gesetzt} Gebaeude ({feuer} Leuchtfeuer), {Sim.S.Wesen.Count} Wesen aller {arten.Length} Arten, {Sim.S.Leute.Count} Leute");
        await Bilder(3);
        GetViewport().Scaling3DScale = 0.25f; // nur weniger Bildpunkte, gleiche Aufrufe
        foreach (var w in Enum.GetValues<Wahl>())
        {
            foreach (var t in Enum.GetValues<Tafel>())
            {
                for (var gr = 0; gr < (t == Tafel.Baumenue ? AeOberflaeche.BauGruppen.Count : 1); gr++)
                {
                    _lage = $"{w}, {t}" + (gr > 0 ? $", {AeOberflaeche.BauGruppen[gr].Name}" : "");
                    GetViewport().Disable3D = true; // Vorbereiten ohne 3D-Bild (schneller), gemessen wird mit
                    await Herstellen(w, t);
                    GetViewport().Disable3D = false;
                    if (gr > 0)
                    {
                        Ob.BauGruppe = gr;
                        Ob.BauOffen = true;
                    }
                    Sim.Effekte.Add(new Effekt(mitte + new Vector3(-3, 1, -4), mitte + new Vector3(6, 1, -12), Sim.S.Zeit + 5, 0));
                    _spiel.Steuerung.Schauen(mitte + new Vector3(0, 0, -6), 44);
                    await Bilder(2);
                    var b = AeAufrufwacht.Messen(GetViewport());
                    Zeile($"MESS Aufrufe {_lage}: gesamt {b.Gesamt} = Szene {b.Szene} + Schatten {b.Schatten} + Oberflaeche {b.Oberflaeche}, {b.Dreiecke} Dreiecke");
                }
            }
        }
        // dieselbe Szene aus groesserer Ferne, alles aufgedeckt: dort stehen die meisten Dreiecke im Bild (weiter als 110 geht die Kamera nicht)
        Sim.Aufdecken(Vector3.Zero, 120);
        // so viele Leute wie am Ende eines guten Durchlaufs (der Probespieler hat 34)
        for (var i = 0; Sim.S.Leute.Count < 42; i++)
        {
            Sim.S.Leute.Add(new Person { Id = 92000 + i, Beruf = Beruf.Speer, Leben = 50, Pos = Sim.Karte.Auf(mitte + new Vector3(-12 + (i % 8 * 1.5f), 0, 8 + (i / 8 * 1.5f))) });
        }
        foreach (var ort in new[] { mitte, Vector3.Zero, AeKarte.Obelisk })
        {
            foreach (var abstand in new[] { 49f, 60f, 80f, 95f, 110f })
            {
                foreach (var dreh in new[] { 0f, 45f, 90f, 180f })
                {
                    _lage = $"Ferne {abstand:0} m um {ort.X:0}/{ort.Z:0}, gedreht {dreh:0}";
                    _spiel.Steuerung.Dreh = dreh;
                    _spiel.Steuerung.Schauen(ort, abstand);
                    await Bilder(2);
                    var b = AeAufrufwacht.Messen(GetViewport());
                    Zeile($"MESS Aufrufe {_lage}: gesamt {b.Gesamt}, {b.Dreiecke} Dreiecke");
                }
            }
        }
        _spiel.Steuerung.Dreh = 0;
        if (_aus.Length > 0)
        {
            GetViewport().Scaling3DScale = 1;
            await Herstellen(Wahl.Lager, Tafel.Zu);
            _spiel.Steuerung.Schauen(mitte + new Vector3(0, 0, -6), 44);
            await Bilder(40);
            await Bild("schwerste_Szene");
        }
    }

    private Vector3? Platz(GebArt art)
    {
        for (var r = 5f; r < 30; r += 1.5f)
        {
            for (var w = 0f; w < 6.2f; w += 0.25f)
            {
                var q = Sim.Karte.Auf(AeKarte.Lager + new Vector3(Mathf.Cos(w) * r, 0, -6 + (Mathf.Sin(w) * r)));
                if (Sim.Bauverbot(art, q) is null && Sim.S.Gebaeude.All(g => AeSim.Flach(g.Pos, q) > 4.5f))
                {
                    return q;
                }
            }
        }
        return null;
    }
}
