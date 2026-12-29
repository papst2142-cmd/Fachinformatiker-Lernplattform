using Godot;

namespace Lernplattform.GodotSpiel.Arkade.Strategie;

/// <summary>
/// Kurze Filme fuer die Meldung (Weisung ARK-97): <c>--spielprobe film --teil bauen|trupp|tafeln|flug|flug_rund</c>, dazu die Godot-Angaben
/// <c>--write-movie DATEI --fixed-fps 30</c>. Alle Handgriffe laufen als echte Mausereignisse; der gezeichnete Zeiger zeigt, wo die Maus ist
/// (der Mauszeiger des Systems steht nicht im Film).
/// </summary>
public sealed partial class AeSpielprobe
{
    private readonly AeZeiger _filmZeiger = new();
    private Vector2 _filmOrt = new(960, 700);

    private async Task FilmFahren(Vector2 ziel, int bilder = 18)
    {
        var von = _filmOrt;
        for (var i = 1; i <= bilder; i++)
        {
            _filmOrt = von.Lerp(ziel, Mathf.SmoothStep(0, 1, (float)i / bilder));
            Input.WarpMouse(_filmOrt);
            ArkadeFesthalten.Senden(new InputEventMouseMotion { Position = _filmOrt, GlobalPosition = _filmOrt });
            _filmZeiger.Zeigen(true, _filmOrt);
            await Bilder(1);
        }
        await Bilder(6);
    }

    private async Task FilmKlick(Vector2 ziel, MouseButton taste = MouseButton.Left)
    {
        await FilmFahren(ziel);
        foreach (var an in new[] { true, false })
        {
            ArkadeFesthalten.Senden(new InputEventMouseButton { ButtonIndex = taste, Pressed = an, Position = ziel, GlobalPosition = ziel });
            await Bilder(3);
        }
        await Bilder(20);
    }

    private async Task FilmKnopf(string anfang)
    {
        var k = Knoepfe().LastOrDefault(k => k.Text.StartsWith(anfang, StringComparison.Ordinal));
        Pruefen($"Knopf „{anfang}“ ist da", k is not null, "", immer: true);
        if (k is not null)
        {
            await FilmKlick(k.GetGlobalRect().GetCenter());
        }
    }

    private async Task Film()
    {
        var a = OS.GetCmdlineUserArgs();
        var teil = a[Array.IndexOf(a, "--teil") + 1];
        var ebene = new CanvasLayer { Layer = 100 };
        AddChild(ebene);
        ebene.AddChild(_filmZeiger);
        for (var i = 0; i < AeWerte.Waren; i++)
        {
            Sim.S.Vorrat[i] += 200;
        }
        switch (teil)
        {
            case "bauen":
                await Schauen(AeKarte.Lager + new Vector3(0, 0, 3), 26);
                await Bilder(20);
                await FilmKlick(Schirm(Sim.Lager!.Pos, 1));
                await Bilder(15);
                await FilmKnopf("Bauen");
                await FilmKnopf("Leute");
                await FilmKnopf("Zelt (");
                var platz = Platz(GebArt.Zelt, AeKarte.Lager + new Vector3(-7, 0, 4));
                await FilmKlick(Schirm(platz, 0));
                var zelt = Sim.S.Gebaeude.FirstOrDefault(g => g.Art == GebArt.Zelt);
                Pruefen("Zelt gesetzt", zelt is not null, "", immer: true);
                // ein Arbeiter baut es von selbst
                for (var i = 0; i < 30 * 45 && zelt is { Fertig: false }; i++)
                {
                    await Bilder(1);
                }
                Pruefen("Zelt fertig gebaut", zelt is { Fertig: true }, "", immer: true);
                await Bilder(45);
                break;
            case "trupp":
                Engine.TimeScale = 20;
                var trupp = await Anwerben(Beruf.Speer, 1);
                Engine.TimeScale = 1;
                await Schauen(Mitte(trupp), 20);
                Zeile($"SPIELPROBE Film beginnt bei Bild {Engine.GetFramesDrawn()}");
                await Bilder(20);
                await FilmKlick(Schirm(trupp[0].Pos));
                Pruefen("ein Klick waehlt den ganzen Trupp", trupp.All(p => _spiel.Bild.Auswahl.Contains(p.Id)), $"{_spiel.Bild.Auswahl.Count} gewaehlt", immer: true);
                await FilmKlick(Schirm(Sim.Karte.Auf(Mitte(trupp) + new Vector3(9, 0, 3)), 0), MouseButton.Right);
                await Bilder(30 * 7);
                break;
            case "tafeln":
                await Schauen(AeKarte.Lager, 26);
                await Bilder(20);
                await Taste(Key.Escape);
                await Bilder(30);
                await FilmKnopf("Feldbuch");
                await Bilder(30);
                await FilmKnopf("Schließen");
                await FilmKnopf("Weiter");
                await Bilder(20);
                break;
            default:
                var br = Sim.Bauplan(GebArt.Bruecke, Vector3.Zero, 0, pruefen: false)!;
                br.Fortschritt = 1;
                Sim.FertigFuerProbe(br);
                var mitte = new Vector3(AeKarte.BrueckeX, 0, AeKarte.Fluss(AeKarte.BrueckeX));
                var geist = new Wesen { Id = 90001, Art = WesenArt.Irrgeist, Pos = Sim.Karte.Auf(mitte + new Vector3(0, 0, -9)), Leben = 1000 };
                Sim.S.Wesen.Add(geist);
                var rund = teil == "flug_rund";
                await Schauen(mitte, 26);
                // ringsum: eigene Kamera um das Wesen (die Spielkamera sieht immer auf den Boden, hier also ins Flussbett)
                var kreis = new Camera3D { Fov = 50, Environment = _spiel.Bild.Kamera.Environment, Attributes = _spiel.Bild.Kamera.Attributes };
                AddChild(kreis);
                var tief = float.MaxValue;
                for (var i = 0; i < 30 * 12; i++)
                {
                    if (rund)
                    {
                        var auge = geist.Pos + new Vector3(0, 1, 0);
                        var w = Mathf.DegToRad(i * 1.5f);
                        kreis.GlobalPosition = auge + new Vector3(Mathf.Sin(w) * 7, 3, Mathf.Cos(w) * 7);
                        kreis.LookAt(auge);
                        kreis.Current = true;
                        _spiel.Oberflaeche.Visible = false;
                    }
                    if (Mathf.Abs(geist.Pos.Z - mitte.Z) < 6)
                    {
                        tief = Mathf.Min(tief, geist.Pos.Y - Sim.FlugBoden(geist.Pos));
                    }
                    await Bilder(1);
                }
                Pruefen("Irrgeist kommt ueber die Bruecke und bleibt ueber ihr", geist.Pos.Z > mitte.Z + 3 && tief > -0.01f, $"Ende bei z {geist.Pos.Z - mitte.Z:0.0} vom Fluss, kleinster Abstand ueber Bruecke, Gelaender und Schlucht {tief:0.00} m", immer: true);
                break;
        }
    }
}
