using Godot;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel.Arkade.Strategie;

/// <summary>
/// Weisung ARK-93 (Nico 28.12.2026: jede Bestzeit muss im echten Spiel ohne Schummeln erreichbar sein). Der Probespieler spielt den ganzen
/// Abschnitt im echten Ablauf: Vorrat, Leute und Bauten wie beim Spieler, Befehle nur als Maus- und Tastenereignisse, ohne Pause.
/// Jeder Klick kostet <see cref="KlickSekunden"/> und jeder Weg der Ansicht seine Zeit, waehrend das Spiel weiterlaeuft. Gezaehlt wird die Zeit
/// der Ende-Tafel. Mit <c>--fixed-fps 60</c> starten. Derselbe Spielplan wie die Durchlauf-Probe, die den Bestwert B misst.
/// </summary>
public sealed partial class AeSpielprobe
{
    /// <summary>So lange braucht der Spieler fuer einen gezielten Klick oder eine Taste (Spielzeit laeuft weiter); <c>--klick 2</c> = langsamer.</summary>
    private static readonly float KlickSekunden = OS.GetCmdlineUserArgs() is var a && Array.IndexOf(a, "--klick") is >= 0 and var i && i + 1 < a.Length
        ? float.Parse(a[i + 1], System.Globalization.CultureInfo.InvariantCulture) : 0.6f;

    /// <summary>So schnell schiebt ein Mensch die Ansicht (Meter je Sekunde; die Tasten schaffen aus 34 m Abstand rund 30).</summary>
    private const float AnsichtJeSekunde = 25;

    /// <summary><c>--rissangriff N</c>: ab N Wachen greift der Spieler die Risse bei Tag selbst an, statt eine Nacht lang Licht daneben brennen zu lassen; 0 = nie.</summary>
    private static readonly int RissAb = OS.GetCmdlineUserArgs() is var a && Array.IndexOf(a, "--rissangriff") is >= 0 and var i && i + 1 < a.Length
        ? int.Parse(a[i + 1], System.Globalization.CultureInfo.InvariantCulture) : 0;

    private readonly HashSet<string> _getan = [];
    private readonly Dictionary<string, float> _naechster = [];
    private int _klicks, _fehlklicks, _spaeher;
    private Vector3 _ansicht = AeKarte.Landestelle;

    private async Task Bestzeit()
    {
        _spiel.SchritteJeBild = 8; // wie im Spiel
        var datei = $"{(_aus.Length > 0 ? _aus : OS.GetUserDataDir())}/bestenliste_probe.json";
        if (Godot.FileAccess.FileExists(datei))
        {
            DirAccess.RemoveAbsolute(datei);
        }
        _spiel.BestenlisteFuerProbe = datei;
        GetViewport().Disable3D = true; // geprueft wird die Zeit, nicht das Bild
        var stand = 0;
        while (!Sim.S.Sieg && !Sim.S.Niederlage && Sim.Tag < 6)
        {
            await Zug();
            await Vergehen(0.5f);
            if (Sim.Tag * 2 + (Sim.IstNacht ? 1 : 0) is var h && h != stand)
            {
                stand = h;
                Zeile($"SPIELPROBE {(Sim.IstNacht ? "Nacht" : "Tag")} {Sim.Tag}, Zeit {_spiel.Spielzeit:0}: Leute {Sim.S.Leute.Count(p => !p.Umgefallen)} von {Sim.S.Leute.Count}, Vorrat {string.Join(",", Sim.S.Vorrat)}, Bauten {Sim.S.Gebaeude.Count(g => g.Fertig)} von {Sim.S.Gebaeude.Count}, Risse zu {Sim.S.Risse.Count(r => r.Versiegelt)}, {_klicks} Klicks");
            }
        }
        Engine.TimeScale = 1;
        await Bilder(5);
        GetViewport().Disable3D = false;
        var zeit = _spiel.Spielzeit;
        Pruefen("ganzer Abschnitt mit Maus und Tasten gewonnen", Sim.S.Sieg, $"Tag {Sim.Tag}, Spielzeit {zeit:0.0} s, Rechnung {Sim.S.Zeit:0.0} s, {_klicks} Klicks und Tasten zu {KlickSekunden} s, {_fehlklicks} daneben, Neustarts {Sim.Neustarts}", immer: true);
        if (!Sim.S.Sieg)
        {
            return;
        }
        var erste = AeBestenliste.Neu(_spiel.Bestwert).Liste[0];
        var liste = AeBestenliste.Laden(datei, _spiel.Bestwert).Liste;
        Pruefen("Platz 1 der Bestenliste erreicht", !liste[0].Erfunden, $"{AeBestenliste.Uhr(zeit)} ({zeit:0.0} s) gegen {erste.Wer} {AeBestenliste.Uhr(erste.Sekunden)} ({erste.Sekunden:0} s)", immer: true);
        // Gegenprobe: eine gewuerfelte, zu schnelle Liste faellt auf
        var zuSchnell = AeBestenliste.Neu(zeit / 1.5);
        Zeile(zuSchnell.Eintragen("Du", zeit) > 1 ? "SPIELPROBE Gegenprobe zu schnelle Liste: rot wie verlangt" : "FEHLER: Gegenprobe zu schnelle Liste: gruen");
        await Bilder(5);
        await Bild("bestzeit_ende");
    }

    // ---------------- Haende: jeder Klick und jeder Blick kostet Spielzeit
    private async Task Vergehen(float sekunden)
    {
        var ende = _spiel.Spielzeit + sekunden;
        Engine.TimeScale = 8;
        while (_spiel.Spielzeit < ende - 0.14 && !Sim.S.Sieg && !Sim.S.Niederlage)
        {
            await Bilder(1);
        }
        Engine.TimeScale = 1;
        while (_spiel.Spielzeit < ende && !Sim.S.Sieg && !Sim.S.Niederlage)
        {
            await Bilder(1);
        }
    }

    private async Task Blick(Vector3 p, float abstand = 26)
    {
        var weg = AeSim.Flach(_ansicht, p);
        _ansicht = p;
        await Vergehen(weg / AnsichtJeSekunde);
        await Schauen(p, abstand);
    }

    private async Task Klicken(MouseButton taste, Vector2 wo)
    {
        _klicks++;
        await Vergehen(KlickSekunden);
        await Maus(taste, wo);
    }

    private async Task Taste(Key k)
    {
        _klicks++;
        await Vergehen(KlickSekunden);
        ArkadeFesthalten.Senden(new InputEventKey { Keycode = k, PhysicalKeycode = k, Pressed = true });
        await Bilder(2);
        ArkadeFesthalten.Senden(new InputEventKey { Keycode = k, PhysicalKeycode = k, Pressed = false });
        await Bilder(2);
    }

    /// <summary>Anklicken, bis genau diese Person (bei Wachen ihr Trupp) gewaehlt ist; das Ziel laeuft vielleicht gerade.</summary>
    private async Task<bool> Anklicken(Person p)
    {
        for (var v = 0; v < 3 && !p.Umgefallen; v++)
        {
            await Blick(p.Pos, 16);
            _klicks++;
            await Vergehen(KlickSekunden);
            await Schauen(p.Pos, 16);
            await Maus(MouseButton.Left, Schirm(p.Pos));
            if (_spiel.Bild.Auswahl.Contains(p.Id))
            {
                return true;
            }
            _fehlklicks++;
        }
        return false;
    }

    /// <summary>Gewaehlte Person(en) mit der rechten Maustaste schicken; <paramref name="hoehe"/> = wohin am Ding geklickt wird.</summary>
    private async Task Schicken(Person p, Vector3 ort, float hoehe = 0, float abstand = 26)
    {
        if (await Anklicken(p))
        {
            await Blick(ort, abstand);
            await Klicken(MouseButton.Right, Schirm(Sim.Karte.Auf(ort), hoehe));
        }
    }

    private bool Darf(string was, float alle)
    {
        if (_naechster.TryGetValue(was, out var t) && Sim.S.Zeit < t)
        {
            return false;
        }
        _naechster[was] = Sim.S.Zeit + alle;
        return true;
    }

    /// <summary>Freier Platz nahe dem Ort (der Spieler sieht ihn an der gruenen Vorschau).</summary>
    private Vector3? Frei(GebArt art, Vector3 nahe, float rmax)
    {
        for (var r = 0f; r <= rmax; r += 1.5f)
        {
            var n = Math.Max(1, (int)(r * 2.5f));
            for (var k = 0; k < n; k++)
            {
                var w = (k * Mathf.Tau / n) + (r * 0.37f);
                var p = Sim.Karte.Auf(nahe + new Vector3(Mathf.Cos(w) * r, 0, Mathf.Sin(w) * r));
                if (Sim.Bauverbot(art, p) is null)
                {
                    return p;
                }
            }
        }
        return null;
    }

    private async Task Bauen(string k, GebArt art, Vector3 nahe, float rmax)
    {
        if (_getan.Contains(k) || Sim.IstNacht || Frei(art, nahe, rmax) is not { } p || !Darf("bau " + k, 5))
        {
            return;
        }
        var vorher = Sim.S.Gebaeude.Count(g => g.Art == art);
        await Blick(p);
        // Gruppe waehlen, Gebaeude waehlen, setzen (das Menue schliesst sich beim Waehlen von selbst)
        _klicks += 3;
        await Vergehen(3 * KlickSekunden);
        if (!await Waehlen(art))
        {
            return;
        }
        await Klicken(MouseButton.Left, Schirm(p, 0));
        if (Sim.S.Gebaeude.Count(g => g.Art == art) > vorher)
        {
            _getan.Add(k);
            Zeile($"SPIELPROBE baut {art} bei ({p.X:0},{p.Z:0}), Zeit {_spiel.Spielzeit:0}");
        }
        else
        {
            // das Spiel bleibt beim Setzen, bis ein guter Platz getroffen ist; der Spieler liest den Grund und bricht ab
            _fehlklicks++;
            Zeile($"SPIELPROBE {art} nicht gesetzt bei ({p.X:0.0},{p.Z:0.0}), Meldung „{Letzte}“, Bauverbot dort „{Sim.Bauverbot(art, p)}“, Zeit {_spiel.Spielzeit:0}");
            await Klicken(MouseButton.Right, Schirm(p, 0));
            Pruefen("rechte Maustaste beendet das Setzen", !_spiel.Steuerung.TippenWaehlt && Knoepfe().Any(b => b.Text == "Bauen"), "");
        }
    }

    /// <summary>Die Bruecke hat ihren festen Platz: der Knopf im Baumenue genuegt.</summary>
    private async Task Bruecke()
    {
        if (_getan.Contains("bruecke") || !Darf("bau bruecke", 5))
        {
            return;
        }
        _klicks += 3;
        await Vergehen(3 * KlickSekunden);
        if (await Waehlen(GebArt.Bruecke) && Sim.S.Gebaeude.Any(g => g.Art == GebArt.Bruecke))
        {
            _getan.Add("bruecke");
            Zeile($"SPIELPROBE baut Bruecke, Zeit {_spiel.Spielzeit:0}");
        }
    }

    /// <summary>Zeltlager anklicken und dort „Ausbauen zum Holzlager“.</summary>
    private async Task Holzlager(Gebaeude lager)
    {
        if (_getan.Contains("lager2") || !Darf("bau lager2", 5) || !await LagerWaehlen(lager))
        {
            return;
        }
        _klicks++;
        await Vergehen(KlickSekunden);
        if (await Druecken("Ausbauen zum Holzlager", genau: false) && Sim.Lager is { Art: GebArt.Lager2 })
        {
            _getan.Add("lager2");
            Zeile($"SPIELPROBE baut Holzlager, Zeit {_spiel.Spielzeit:0}");
        }
    }

    private bool Fertige(GebArt art) => Sim.S.Gebaeude.Any(g => g.Art == art && g.Fertig);

    private Person? Heil(Beruf b) => Sim.HeldVon(b) is { Umgefallen: false } p ? p : null;

    // ---------------- der Spielplan (wie AeProben.Spieler)
    private static readonly Vector3[] Orte =
    [
        new(20, 0, 16), AeKarte.RissOst, AeKarte.Steinhuegel, new(4, 0, -2), new(-6, 0, -16), AeKarte.Ahnenstein, AeKarte.Ader, AeKarte.Pass, AeKarte.Obelisk, AeKarte.RissWest,
    ];

    private async Task Zug()
    {
        var s = Sim.S;
        int V(Gut g) => s.Vorrat[(int)g];
        if (Heil(Beruf.Professor) is { } prof && s.Funde.Find(f => !f.Gelesen) is { } fund && prof.Tun != Tun.Liest && Darf("lesen", 10))
        {
            await Schicken(prof, fund.Pos);
        }
        var karto = Heil(Beruf.Kartografin);
        if (karto is not null && _spaeher < Orte.Length)
        {
            var ziel = Orte[_spaeher];
            if (_spaeher > 0 && Sim.Erkundet(ziel))
            {
                _spaeher++;
            }
            else if (karto.Faehigkeit <= 0 && AeSim.Flach(karto.Pos, ziel) <= 45)
            {
                await Blick(ziel);
                Input.WarpMouse(Schirm(Sim.Karte.Auf(ziel), 0));
                await Bilder(2);
                await Taste(Key.Q);
                if (karto.Faehigkeit > 0)
                {
                    _spaeher++;
                }
            }
        }
        if (Sim.BisNacht is > 0 and < 15)
        {
            if (_getan.Add("dunkel" + Sim.Tag))
            {
                await Taste(Key.E);
                foreach (var trupp in s.Leute.Where(p => AeSim.Wache(p.Beruf) && !p.Umgefallen).GroupBy(p => p.Gruppe).ToList())
                {
                    if (!s.Risse[0].Versiegelt)
                    {
                        await Schicken(trupp.First(), AeKarte.RissOst + new Vector3(-9, 0, 1));
                    }
                }
            }
        }
        else if (!Sim.IstNacht)
        {
            await Tagwerk(V);
        }
        var bruecke = Fertige(GebArt.Bruecke);
        if (karto is { Tun: Tun.Steht } && (bruecke ? AeKarte.Ahnenstein + new Vector3(4, 0, 6) : new Vector3(14, 0, 22)) is var platz && AeSim.Flach(karto.Pos, platz) > 6 && Darf("karto", 5))
        {
            await Schicken(karto, platz);
        }
        if (bruecke && karto is not null && AeSim.Flach(karto.Pos, AeKarte.Ahnenstein) < 12)
        {
            await Bauen("vorposten", GebArt.Vorposten, AeKarte.Ahnenstein + new Vector3(5, 0, 4), 7);
            if (_getan.Contains("vorposten"))
            {
                await Bauen("lf_ahnen", GebArt.Leuchtfeuer, AeKarte.Ahnenstein + new Vector3(2, 0, 6), 7);
            }
        }
        if (!Sim.IstNacht && s.Wesen.Find(w => w.Art == WesenArt.Golem) is { } golem && Sim.Verwundbar(golem))
        {
            await Golem(golem);
        }
        if (RissAb > 0 && !Sim.IstNacht && Sim.BisNacht > 40)
        {
            await Rissangriff(bruecke);
        }
        if (s.GolemBesiegt && Heil(Beruf.Professor) is { } p2 && AeSim.Flach(p2.Pos, AeKarte.Obelisk) > 6.5f && p2.Tun != Tun.Geht && Darf("obelisk", 5))
        {
            Zeile($"SPIELPROBE Professor zum Obelisken, Zeit {_spiel.Spielzeit:0}");
            await Schicken(p2, AeKarte.Obelisk + new Vector3(0, 0, 4));
        }
    }

    /// <summary>Alle Wachen auf den naechsten offenen Riss; erst der im Osten, der im Westen braucht die Bruecke.</summary>
    private async Task Rissangriff(bool bruecke)
    {
        var wachen = Sim.S.Leute.Where(p => AeSim.Wache(p.Beruf) && !p.Umgefallen).ToList();
        if (Sim.S.Risse.Find(r => !r.Versiegelt && (r.Name == "Ost" || bruecke)) is not { } riss || (wachen.Count < RissAb && !_getan.Contains("riss " + riss.Name)) || !Darf("riss", 4))
        {
            return;
        }
        foreach (var trupp in wachen.Where(p => p.Tun is not (Tun.Zerstoert or Tun.Kaempft)).GroupBy(p => p.Gruppe).ToList())
        {
            if (_getan.Add("riss " + riss.Name))
            {
                Zeile($"SPIELPROBE Angriff auf den Riss {riss.Name}, Zeit {_spiel.Spielzeit:0}, {wachen.Count} Wachen");
            }
            await Schicken(trupp.First(), riss.Pos, 0.3f);
        }
    }

    private async Task Golem(Wesen golem)
    {
        var frei = Sim.S.Leute.Where(p => !p.Umgefallen && (AeSim.Wache(p.Beruf) || AeSim.Held(p.Beruf)) && p.Tun != Tun.Kaempft).ToList();
        if (frei.Count == 0 || !Darf("golem", 4))
        {
            return;
        }
        if (_getan.Add("golem"))
        {
            Zeile($"SPIELPROBE Angriff auf den Golem, Zeit {_spiel.Spielzeit:0}, {frei.Count} Kaempfer");
        }
        foreach (var trupp in frei.GroupBy(p => p.Gruppe >= 0 ? p.Gruppe : -1000 - p.Id).ToList())
        {
            if (golem.Leben <= 0 || !Sim.S.Wesen.Contains(golem) || !await Anklicken(trupp.First()))
            {
                continue;
            }
            await Blick(golem.Pos);
            await Klicken(MouseButton.Right, Schirm(golem.Pos, 2));
        }
    }

    private async Task Tagwerk(Func<Gut, int> v)
    {
        var s = Sim.S;
        var lager = AeKarte.Lager;
        await Bauen("holz", GebArt.Holzfaeller, lager + new Vector3(-12, 0, -4), 10);
        await Bauen("sammler", GebArt.Sammler, new Vector3(-12, 0, 31), 8);
        await Bauen("stein", GebArt.Steinbruch, AeKarte.Steinhuegel + new Vector3(4, 0, 2), 8);
        await Bauen("lf_lager", GebArt.Leuchtfeuer, lager + new Vector3(7, 0, -2), 6);
        await Bauen("zelt1", GebArt.Zelt, lager + new Vector3(-7, 0, 4), 8);
        await Bauen("fischer", GebArt.Fischer, new Vector3(-4, 0, AeKarte.Fluss(-4) + 7), 6);
        if (Sim.Erkundet(AeKarte.RissOst))
        {
            await Bauen("lf_ost", GebArt.Leuchtfeuer, AeKarte.RissOst + new Vector3(-6, 0, 0), 3);
        }
        await Bauen("zelt2", GebArt.Zelt, lager + new Vector3(7, 0, 5), 8);
        if (v(Gut.Holz) > 30 && Fertige(GebArt.Holzfaeller))
        {
            await Bauen("lf_lager2", GebArt.Leuchtfeuer, lager + new Vector3(-7, 0, -3), 6);
        }
        if (s.BrueckePlan)
        {
            await Bruecke();
            if (s.Gebaeude.Find(g => g.Art == GebArt.Bruecke) is { Fertig: false } br && Heil(Beruf.Techniker) is { } tech && tech.Tun != Tun.Baut && Darf("techniker", 10))
            {
                await Schicken(tech, br.Pos);
            }
        }
        if (Fertige(GebArt.Steinbruch) && v(Gut.Stein) >= 14 && v(Gut.Holz) >= 30 && Sim.Lager is { Art: GebArt.Lager1, Fertig: true } zelte)
        {
            await Holzlager(zelte);
        }
        int Zelte(bool fertig) => s.Gebaeude.Count(g => g.Art == GebArt.Zelt && (!fertig || g.Fertig));
        if (Zelte(false) >= 2 && v(Gut.Holz) > 20)
        {
            await Bauen("zelt3", GebArt.Zelt, lager + new Vector3(-2, 0, 9), 8);
            await Bauen("zelt4", GebArt.Zelt, lager + new Vector3(10, 0, 9), 10);
        }
        if (Zelte(true) >= 3 && v(Gut.Holz) > 30)
        {
            await Bauen("zelt5", GebArt.Zelt, lager + new Vector3(-12, 0, 9), 10);
            await Bauen("zelt6", GebArt.Zelt, lager + new Vector3(12, 0, 0), 10);
        }
        await Leute(v);
        // freie Huetten besetzen, sonst Holz am Waldrand holen
        foreach (var g in s.Gebaeude.Where(g => g.Fertig && AeSim.Huette(g.Art) && g.Arbeiter < 0).ToList())
        {
            if (Freie().OrderBy(p => AeSim.Flach(p.Pos, g.Pos)).FirstOrDefault() is { } p && Darf("huette " + g.Id, 5))
            {
                await Schicken(p, g.Pos, 0.3f);
            }
        }
        if (s.Leute.Count(p => p.Tun == Tun.Sammelt && p.Huette < 0) < (Fertige(GebArt.Holzfaeller) ? 2 : 3) && Freie().FirstOrDefault(p => p.Tun == Tun.Steht) is { } holer
            && s.Quellen.Where(q => q.Art == QuelleArt.Baum && q.Menge > 0 && Sim.Erkundet(q.Pos) && q.Pos.Z > AeKarte.Fluss(q.Pos.X) + 3).OrderBy(q => AeSim.Flach(q.Pos, holer.Pos)).FirstOrDefault() is { } baum)
        {
            await Schicken(holer, baum.Pos);
        }
    }

    private IEnumerable<Person> Freie() => Sim.S.Leute.Where(p => p.Beruf == Beruf.Arbeiter && !p.Umgefallen && p.Huette < 0 && p.Tun is Tun.Steht or Tun.Geht or Tun.Flieht);

    private async Task Leute(Func<Gut, int> v)
    {
        var s = Sim.S;
        var frei = Sim.Plaetze - Sim.Bewohner;
        if (Sim.Lager is not { Fertig: true } lager || frei <= 0)
        {
            return;
        }
        int Zahl(Beruf b) => s.Leute.Count(p => p.Beruf == b) + s.Ausbildung.Count(a => a.Beruf == b);
        var (essen, holz) = (v(Gut.Nahrung), v(Gut.Holz));
        Beruf? wen = Zahl(Beruf.Arbeiter) < 7 ? Beruf.Arbeiter
            : Zahl(Beruf.Traeger) < 4 ? Beruf.Traeger
            : Zahl(Beruf.Speer) < 3 && essen > 30 ? Beruf.Speer
            : Zahl(Beruf.Armbrust) < 3 && essen > 30 && holz > 25 ? Beruf.Armbrust
            : Zahl(Beruf.Arbeiter) < 11 && essen > 40 ? Beruf.Arbeiter
            : Zahl(Beruf.Laterne) < 2 && v(Gut.Kristall) > 2 ? Beruf.Laterne
            : Zahl(Beruf.Speer) < 6 && essen > 45 ? Beruf.Speer
            : Zahl(Beruf.Armbrust) < 6 && essen > 45 && holz > 30 ? Beruf.Armbrust
            : Zahl(Beruf.Traeger) < 6 && essen > 40 ? Beruf.Traeger
            : null;
        var kosten = wen is { } w ? Sim.W.Leute[w].Kosten : [];
        if (wen is not { } b || (AeSim.Wache(b) && frei < 3) || essen <= 12 || kosten.Where((k, i) => s.Vorrat[i] < k).Any() || !Darf("anwerben", 2))
        {
            return;
        }
        if (!await LagerWaehlen(lager))
        {
            return;
        }
        var vorher = s.Ausbildung.Count;
        await Bilder(3);
        _klicks++;
        await Vergehen(KlickSekunden);
        var name = AeSim.Name(b);
        if (Knoepfe().FirstOrDefault(k => k.Text.StartsWith(name, StringComparison.Ordinal)) is { Disabled: false } knopf)
        {
            await Maus(MouseButton.Left, knopf.GetGlobalRect().GetCenter());
        }
        if (s.Ausbildung.Count <= vorher)
        {
            _fehlklicks++;
        }
    }

    /// <summary>Lager anklicken: ein Punkt am Bau, vor dem gerade niemand steht.</summary>
    private async Task<bool> LagerWaehlen(Gebaeude lager)
    {
        for (var n = 0; n < 4 && (_spiel.Bild.GewaehltesGebaeude != lager.Id || _spiel.Bild.Auswahl.Count > 0); n++)
        {
            await Blick(lager.Pos, 18);
            var wo = Enumerable.Range(0, 12).Select(i => Schirm(Sim.Karte.Auf(lager.Pos + (new Vector3(Mathf.Cos(i * 0.52f), 0, Mathf.Sin(i * 0.52f)) * Sim.W.Gebaeude[lager.Art].Radius * 0.8f)), 0))
                .OrderByDescending(q => Sim.S.Leute.Where(p => !p.Umgefallen).Min(p => Schirm(p.Pos).DistanceTo(q))).First();
            await Klicken(MouseButton.Left, wo);
        }
        if (_spiel.Bild.GewaehltesGebaeude == lager.Id)
        {
            return true;
        }
        _fehlklicks++;
        return false;
    }
}
