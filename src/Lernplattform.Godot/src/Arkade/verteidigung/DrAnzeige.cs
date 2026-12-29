using Godot;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel.Arkade.Verteidigung;

/// <summary>
/// Was die Anzeige zeigt: Leisten und Turm-Tafel im Spiel, Missionskarte, Menue, Chronik, Bestenlisten, Ende. Liest nur den Zustand von
/// <see cref="Drachen"/>; jeder Knopf nennt seine Kennung, die <see cref="Drachen.Ausloesen"/> auswertet. Jede Tafel hat eine feste Groesse nach
/// ihrem laengsten Text (ARK-59); was nicht passt, meldet <see cref="DrMaler.ZuLang"/>.
/// </summary>
public sealed partial class DrAnzeige : Node
{
    /// <summary>Platz der Missionstafel am rechten Rand der Karte, samt Abstand.</summary>
    public const float MissionstafelBreite = 372;

    private const float KartenRadius = 31, KreisRadius = 92;

    private static readonly Color Rot = new(1, 0.45f, 0.4f), Gruen = new(0.62f, 1, 0.55f), Blau = new(0.55f, 0.82f, 1), Tafel = new(0.09f, 0.075f, 0.13f, 0.97f), Schleier = new(0.02f, 0.02f, 0.05f, 0.55f);

    /// <summary>Punkte der Missionskarte: dunkler Rand, damit sie auf Schnee wie auf Wald zu sehen sind.</summary>
    private static readonly Color KartenRand = new(0.05f, 0.04f, 0.07f, 0.92f), OffenerPunkt = new(0.35f, 1, 0.4f);

    private readonly Drachen _s = null!;
    private readonly SubViewport _schau = null!;
    private readonly TextureRect _schauBild = null!;
    private readonly MeshInstance3D _schauWesen = null!;
    private Dictionary<string, Mesh>? _modelle;

    public DrAnzeige()
    {
    }

    public DrAnzeige(Drachen spiel)
    {
        _s = spiel;
        Name = "Tafeln";
        ProcessMode = ProcessModeEnum.Always;
        // Schaukasten der Chronik: ein eigenes kleines Bild, das nur gezeichnet wird, solange die Tafel offen ist
        AddChild(_schau = new SubViewport { OwnWorld3D = true, TransparentBg = true, Size = new Vector2I(520, 400), RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled, Msaa3D = Viewport.Msaa.Msaa4X });
        _schau.AddChild(_schauWesen = new MeshInstance3D());
        var kamera = new Camera3D { Fov = 30 };
        _schau.AddChild(kamera);
        kamera.LookAtFromPosition(new Vector3(0, 1.7f, 5), new Vector3(0, 0.45f, 0));
        _schau.AddChild(new DirectionalLight3D { RotationDegrees = new Vector3(-40, 35, 0), LightEnergy = 1.5f });
        _schau.AddChild(new WorldEnvironment
        {
            Environment = ArkadeFesthalten.Halten(new Godot.Environment { BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = Colors.Black, AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = new Color(0.7f, 0.72f, 0.85f), AmbientLightEnergy = 0.8f, TonemapMode = Godot.Environment.ToneMapper.Filmic }),
        });
        AddChild(_schauBild = new TextureRect { Texture = _schau.GetTexture(), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, MouseFilter = Control.MouseFilterEnum.Ignore, Visible = false });
    }

    private DrMaler M => _s.Anzeige;
    private DrWerte W => _s.Werte;
    private Vector2 G => M.Flaeche;

    public static Color Elementfarbe(string element) => element switch { "kristall" => Blau, "gift" => new Color(0.55f, 1, 0.35f), "feuer" => new Color(1, 0.5f, 0.2f), _ => DrMaler.Gold };

    public void Malen()
    {
        M.Unter = _s.Steuerung.ZeigerOrt is { } z ? M.KnopfBei(z)?.Id ?? "" : "";
        M.Neu();
        var chronik = _s.Seite == DrSeite.Chronik;
        _schauBild.Visible = chronik;
        _schau.RenderTargetUpdateMode = chronik ? SubViewport.UpdateMode.Always : SubViewport.UpdateMode.Disabled;
        if (_s.Sim is not null)
        {
            Spielanzeige(_s.Sim);
        }
        else
        {
            Missionskarte();
        }
        if (_s.Seite is not (DrSeite.Spiel or DrSeite.Karte))
        {
            // unter einer Tafel ist nichts anderes zu druecken
            M.Knoepfe.Clear();
            M.Ebene = 2;
            M.Flaechig(new Rect2(Vector2.Zero, G), Schleier);
            switch (_s.Seite)
            {
                case DrSeite.Start:
                    Bedienung(start: true);
                    break;
                case DrSeite.Bedienung:
                    Bedienung(start: false);
                    break;
                case DrSeite.Menue:
                    Menue();
                    break;
                case DrSeite.Chronik:
                    Chronik();
                    break;
                case DrSeite.Listen:
                    Listen();
                    break;
                case DrSeite.Ende:
                    Ende(_s.Sim!);
                    break;
            }
        }
        if (_s.Meldung.Noch > 0 && _s.Seite is (DrSeite.Spiel or DrSeite.Karte))
        {
            M.Ebene = 4;
            M.Text(new Vector2(0, 104), _s.Meldung.Text, 26, Colors.White with { A = Math.Min(1, _s.Meldung.Noch * 2) }, G.X, HorizontalAlignment.Center, fett: true, schatten: _s.Meldung.Noch > 0.4f);
        }
        if (_s.Steuerung.ZeigerSichtbar)
        {
            M.Ebene = 5;
            M.Symbol("reif", M.InEinheiten(_s.Steuerung.Zeiger), 30, Colors.White);
            M.Symbol("scheibe", M.InEinheiten(_s.Steuerung.Zeiger), 8, Colors.White);
        }
    }

    // ---------------- im Spiel
    private void Spielanzeige(DrSim s)
    {
        M.Ebene = 0;
        // oben links: was man hat
        M.Kasten(new Rect2(14, 12, 440, 50));
        var herz = Mathf.Clamp(1 - _s.SeitTreffer, 0, 1);
        M.Symbol("herz", new Vector2(40, 37), 28 + (herz * 10));
        M.Text(new Vector2(60, 45), $"{s.Leben}", 23, s.Leben <= 5 || herz > 0 ? Rot : null, 36, fett: true);
        M.Symbol("kristall", new Vector2(116, 37), 28);
        M.Text(new Vector2(134, 45), $"{s.Kristalle}", 23, DrMaler.Gold, 80, fett: true);
        M.Text(new Vector2(220, 45), $"Welle {s.Welle}/{s.Mission.Wellen}", 21, null, 122, fett: true);
        M.Text(new Vector2(350, 45), Zeit(s.Zeit), 21, DrMaler.Leise, 88, HorizontalAlignment.Right);
        // oben rechts
        M.Rund("menue", new Vector2(G.X - 42, 40), 27, "zahnrad");
        M.Rund("tempo", new Vector2(G.X - 106, 40), 27, "", $"×{_s.Tempo}", gewaehlt: _s.Tempo == 2);
        M.Rund("pause", new Vector2(G.X - 170, 40), 27, _s.Pause ? "weiter" : "pause", gewaehlt: _s.Pause);
        if (_s.Pause && _s.Seite == DrSeite.Spiel)
        {
            M.Text(new Vector2(0, 52), "PAUSE", 32, DrMaler.Gold, G.X, HorizontalAlignment.Center, fett: true, schatten: true);
        }
        // unten links: der Drache
        var fliegt = _s.Steuerung.Direkt;
        var f = Elementfarbe(s.Drache.Element);
        if (!fliegt)
        {
            M.Rund("drache", new Vector2(62, G.Y - 60), 40, "drache", gewaehlt: _s.DracheGewaehlt, rand: f, farbe: f);
        }
        var ruf = new Vector2(156, G.Y - 60);
        var bereit = s.Phase == DrPhase.Laeuft && s.FaehigkeitRest <= 0;
        M.Rund("ruf", ruf, 40, s.Drache.Faehigkeit.Art == "wand" ? "kristall" : "turm_gift", aktiv: bereit, gewaehlt: _s.Zielen, rand: f);
        if (s.FaehigkeitRest > 0)
        {
            M.SymbolTeil("scheibe", ruf, 74, f with { A = 0.35f }, 1 - (s.FaehigkeitRest / s.Drache.Faehigkeit.Abklingzeit));
            M.Text(ruf + new Vector2(-40, 10), $"{Mathf.CeilToInt(s.FaehigkeitRest)}", 28, null, 80, HorizontalAlignment.Center, fett: true, schatten: true);
        }
        M.Rund("direkt", new Vector2(250, G.Y - 60), 40, fliegt ? "oben" : "fliegen", rand: f);
        // unten rechts: die naechste Welle
        var letzte = s.Welle == s.Mission.Wellen;
        var platz = new Rect2(G.X - 252, G.Y - 76, 236, 58);
        M.Knopf("welle", platz, letzte ? "Letzte Welle" : !s.WelleRufbar ? "Welle läuft ein" : s.RufBonus > 0 ? $"Welle rufen  +{s.RufBonus}" : "Welle rufen", s.WelleRufbar, groesse: 21, stark: true);
        if (s.NaechsteWelleUm is { } um)
        {
            M.Text(new Vector2(platz.Position.X, platz.Position.Y - 10), $"Nächste Welle in {Mathf.CeilToInt(Math.Max(0, um - s.Zeit))} s", 17, null, platz.Size.X, HorizontalAlignment.Center, schatten: true);
        }
        if (_s.Fliegt)
        {
            var kreuz = M.InEinheiten(_s.Steuerung.Kreuz);
            M.Symbol("reif", kreuz, 34, Colors.White with { A = 0.9f });
            M.Symbol("scheibe", kreuz, 6, Colors.White);
            if (_s.Hand == ArkadeGeraet.Art.Finger)
            {
                M.Rund("angriff", new Vector2(G.X - 330, G.Y - 130), 46, "angriff", rand: f);
            }
        }
        if (_s.Zielen)
        {
            M.Text(new Vector2(0, G.Y - 120), $"{s.Drache.Faehigkeit.Name}: Ziel wählen", 24, f, G.X, HorizontalAlignment.Center, fett: true, schatten: true);
        }
        if (_s.Betrachtet is { } w)
        {
            Wesen(w);
        }
        if (_s.Sockel >= 0 && _s.FeldFrei)
        {
            M.Ebene = 1;
            Turmtafel(s, _s.Sockel);
        }
    }

    private void Wesen(DrWesen w)
    {
        var r = new Rect2((G.X / 2) - 240, G.Y - 96, 480, 82);
        M.Kasten(r);
        M.Text(r.Position + new Vector2(16, 28), w.Daten.Name, 21, null, 240, fett: true);
        M.Text(r.Position + new Vector2(256, 28), $"Leben {Mathf.CeilToInt(Math.Max(0, w.Leben))} / {Mathf.CeilToInt(w.LebenVoll)}", 18, DrMaler.Leise, 208, HorizontalAlignment.Right);
        M.Text(r.Position + new Vector2(16, 52), "Schwach gegen " + Elemente(w.Daten.Schwach), 17, Gruen, 448);
        M.Text(r.Position + new Vector2(16, 73), w.Daten.Resistent.Length == 0 ? "Keine Resistenz" : "Widersteht " + Elemente(w.Daten.Resistent), 17, DrMaler.Leise, 448);
    }

    private string Elemente(string[] alle) => string.Join(" und ", alle.Select(e => W.Elemente[e]));

    /// <summary>Freier Sockel: Tuerme im Kreis um ihn, rechts die Werte. Belegter Sockel: rechts Werte jetzt und nach dem Ausbau.</summary>
    private void Turmtafel(DrSim s, int sockel)
    {
        var r = new Rect2(G.X - 330, 84, 316, 372);
        M.Kasten(r, Tafel);
        M.Rund("sockel_zu", new Vector2(r.End.X - 26, r.Position.Y + 26), 18, "zu");
        var x = r.Position.X + 18;
        const float breit = 280;
        if (s.Tuerme[sockel] is { } t)
        {
            var neu = t.Voll ? null : t.Daten.Stufen[t.Stufe + 1];
            Kopf(t.Art, $"{t.Daten.Name} {W.StufenNamen[t.Stufe]}");
            Werte(t.Daten, t.Werte, neu, t.Reichweite / t.Werte.Reichweite);
            if (t.ImGiftbund)
            {
                M.Absatz(new Rect2(x, r.Position.Y + 218, breit, 44), $"Giftbund: {W.Giftbund.Text[0]}, wirkt {W.Giftbund.Dauer:0} s", 16, Gruen);
            }
            var preis = s.AusbauPreis(sockel);
            M.Knopf("ausbauen", new Rect2(x, r.End.Y - 104, breit, 40), preis is { } p ? $"Ausbauen  {p}" : "Voll ausgebaut", preis <= s.Kristalle, symbol: preis is null ? "" : "kristall", stark: true);
            M.Knopf("verkaufen", new Rect2(x, r.End.Y - 54, breit, 40), $"Verkaufen  +{s.VerkaufPreis(sockel)}", symbol: "kristall");
            return;
        }
        // Kreis der Tuerme, ganz im Bild und nicht unter der Tafel
        var orte = s.Mission.Tuerme;
        var mitte = M.InEinheiten(_s.Steuerung.Schirm(s.Karte.Sockel[sockel], 0.3f))
            .Clamp(new Vector2(KreisRadius + 50, 74 + KreisRadius + KartenRadius), new Vector2(r.Position.X - KreisRadius - 50, G.Y - KreisRadius - KartenRadius - 128));
        for (var i = 0; i < orte.Length; i++)
        {
            var o = mitte + (Vector2.Up * KreisRadius).Rotated(Mathf.Tau * i / orte.Length);
            var preis = W.Tuerme[orte[i]].Stufen[0].Preis;
            var geht = preis <= s.Kristalle;
            M.Rund($"bau:{orte[i]}", o, KartenRadius, $"turm_{orte[i]}", aktiv: geht || _s.Hand == ArkadeGeraet.Art.Finger, gewaehlt: _s.Bauart == orte[i], symbolGross: 1.3f, farbe: geht ? null : new Color(0.5f, 0.5f, 0.52f));
            M.Text(o + new Vector2(-40, KartenRadius + 14), $"{preis}", 18, geht ? null : Rot, 80, HorizontalAlignment.Center, fett: true, schatten: true);
        }
        // die Tafel zeigt den Turm unter dem Zeiger, sonst den zuletzt angesehenen
        var art = M.Unter.StartsWith("bau:", StringComparison.Ordinal) ? M.Unter[4..] : _s.Bauart;
        var turm = W.Tuerme[art];
        Kopf(art, turm.Name);
        Werte(turm, turm.Stufen[0], null, 1);
        M.Absatz(new Rect2(x, r.Position.Y + 224, breit, 70), turm.Text, 17, DrMaler.Leise);
        M.Knopf("bauen", new Rect2(x, r.End.Y - 58, breit, 44), $"Bauen  {turm.Stufen[0].Preis}", turm.Stufen[0].Preis <= s.Kristalle, symbol: "kristall", stark: true);

        void Kopf(string bild, string name)
        {
            M.Symbol($"turm_{bild}", new Vector2(x + 22, r.Position.Y + 36), 46);
            M.Text(new Vector2(x + 54, r.Position.Y + 44), name, 21, DrMaler.Gold, 196, fett: true);
        }

        void Werte(DrTurmArt d, DrTurmStufe jetzt, DrTurmStufe? neu, float mehr)
        {
            var y = r.Position.Y + 90;
            void Zeile(string was, string wert, string? dann)
            {
                M.Text(new Vector2(x, y), was, 17, DrMaler.Leise, 120);
                M.Text(new Vector2(x + 112, y), wert, 17, null, 84, HorizontalAlignment.Right, fett: true);
                if (dann is not null)
                {
                    M.Text(new Vector2(x + 200, y), $"→ {dann}", 17, dann == wert ? DrMaler.Leise : Gruen, 80, HorizontalAlignment.Right, fett: true);
                }
                y += 25;
            }
            Zeile("Element", d.Element.Length == 0 ? "keins" : W.Elemente[d.Element], null);
            Zeile(d.Form == "wolke" ? "Schaden je s" : "Schaden", $"{jetzt.Schaden:0}", neu is null ? null : $"{neu.Schaden:0}");
            Zeile("Alle", Komma(jetzt.Takt, "s"), neu is null ? null : Komma(neu.Takt, "s"));
            Zeile("Reichweite", Komma(jetzt.Reichweite * mehr, "m"), neu is null ? null : Komma(neu.Reichweite * mehr, "m"));
            if (jetzt.Radius > 0)
            {
                Zeile("Umkreis", Komma(jetzt.Radius, "m"), neu is null ? null : Komma(neu.Radius, "m"));
            }
            if (jetzt.MehrReichweite > 0)
            {
                Zeile("Ring", $"+{jetzt.MehrReichweite * 100:0} %", neu is null ? null : $"+{neu.MehrReichweite * 100:0} %");
            }
        }
    }

    // ---------------- Missionskarte
    private void Missionskarte()
    {
        var insel = _s.Insel!;
        insel.Einpassen(G, M.Mass);
        M.Ebene = 0;
        var tafel = new Rect2(G.X - MissionstafelBreite, 16, MissionstafelBreite - 16, G.Y - 32);
        // der gegangene Weg in Gold, das Stueck zur naechsten offenen Mission hell
        var reihe = _s.Stand.Reihe;
        for (var i = 1; i < reihe.Count && _s.Stand.Frei(reihe[i]); i++)
        {
            foreach (var ort in insel.Weg(reihe[i - 1], reihe[i], 11, 20))
            {
                M.Symbol("scheibe", ort, 9, KartenRand);
                M.Symbol("scheibe", ort, 6, _s.Stand.Sterne(reihe[i]) > 0 ? DrMaler.Gold : Colors.White);
            }
        }
        for (var i = 0; i < insel.Punkte.Count; i++)
        {
            var p = insel.Punkte[i];
            var ort = insel.Schirm(p.Ort);
            var id = $"punkt:{i}";
            var geschafft = p.Mission.Length > 0 && _s.Stand.Sterne(p.Mission) > 0;
            var offen = p.Mission.Length > 0 && _s.Stand.Frei(p.Mission);
            M.Symbol("scheibe", ort, offen ? 28 : 21, KartenRand);
            M.Symbol("scheibe", ort, offen ? 23 : 15, geschafft ? DrMaler.Gold : offen ? OffenerPunkt : new Color(0.62f, 0.6f, 0.58f));
            if (geschafft)
            {
                M.Symbol("stern", ort, 19, Colors.White);
            }
            if (p == _s.Punkt || M.Unter == id)
            {
                M.Symbol("reif", ort, 42, p == _s.Punkt ? Colors.White : DrMaler.Gold);
            }
            M.Knoepfe.Add(new DrKnopf(id, new Rect2(ort - (Vector2.One * 15), Vector2.One * 30), true, true));
        }
        // der Drache schwebt ueber der gewaehlten Mission
        var hier = insel.Schirm(_s.Punkt.Ort) + new Vector2(0, -42 + (Mathf.Sin(Time.GetTicksMsec() * 0.0035f) * 3));
        var farbe = Elementfarbe(W.Drachen[_s.Kommandant].Element);
        M.Symbol("scheibe", hier, 42, KartenRand);
        M.Symbol("drache", hier, 30, farbe);
        M.Symbol("reif", hier, 42, farbe);
        M.Text(new Vector2(24, 50), "Die Drachen", 38, DrMaler.Gold, 420, fett: true, schatten: true);
        M.Symbol("stern", new Vector2(38, 78), 24);
        M.Text(new Vector2(56, 86), $"{_s.Stand.AlleSterne} von {_s.Stand.Reihe.Count * 3} Sternen", 19, null, 300, schatten: true);
        var y = G.Y - 62;
        M.Knopf("chronik", new Rect2(20, y, 186, 46), "Wesen-Chronik", symbol: "buch");
        M.Knopf("listen", new Rect2(216, y, 170, 46), "Bestenlisten", symbol: "stern");
        M.Knopf("bedienung", new Rect2(396, y, 150, 46), "Bedienung");
        M.Knopf("beenden", new Rect2(556, y, 130, 46), "Beenden");
        Missionstafel(tafel);
    }

    private void Missionstafel(Rect2 r)
    {
        M.Ebene = 1;
        M.Kasten(r, Tafel);
        var p = _s.Punkt;
        var x = r.Position.X + 20;
        var o = r.Position.Y;
        const float breit = 316;
        var gebiet = W.KarteGebiete.First(g => g[0].GetString() == p.Gebiet);
        M.Absatz(new Rect2(x, o + 16, breit, 52), gebiet[1].GetString()!, 21, DrMaler.Gold, fett: true);
        if (gebiet[2].GetInt32() is var anzahl && anzahl > 1)
        {
            M.Text(new Vector2(x, o + 92), $"Mission {p.Nr} von {anzahl}", 17, DrMaler.Leise, breit);
        }
        if (p.Mission.Length == 0)
        {
            M.Symbol("schloss", new Vector2(r.GetCenter().X, o + 230), 74, new Color(0.7f, 0.68f, 0.66f));
            M.Text(new Vector2(x, o + 310), "Diese Mission kommt später.", 19, null, breit, HorizontalAlignment.Center);
            M.Knopf("starten", new Rect2(x, r.End.Y - 72, breit, 54), "Kommt später", aktiv: false, groesse: 21);
            return;
        }
        var m = W.Missionen[p.Mission];
        var frei = _s.Stand.Frei(p.Mission);
        M.Text(new Vector2(x, o + 122), m.Titel, 24, null, breit, fett: true);
        Sterne(new Vector2(x + 14, o + 150), _s.Stand.Sterne(p.Mission), 28);
        var beste = _s.Stand.Liste(p.Mission).EigenerBestwert;
        M.Text(new Vector2(x + 116, o + 157), beste > 0 ? $"Bestzeit {Zeit(beste)}" : "Noch nicht geschafft", 17, DrMaler.Leise, 200, HorizontalAlignment.Right);
        M.Text(new Vector2(x, o + 196), $"{m.Wellen} Wellen", 17, DrMaler.Leise, breit);
        for (var i = 0; i < m.Mischung.Length; i++)
        {
            var art = W.Wesen[m.Mischung[i][0].GetString()!];
            var neu = m.Neu.Contains(m.Mischung[i][0].GetString());
            M.Text(new Vector2(x, o + 222 + (i * 24)), art.Name, 18, neu ? Gruen : null, 160, fett: true);
            M.Text(new Vector2(x + 160, o + 222 + (i * 24)), neu ? $"{art.Rolle}, neu" : art.Rolle, 16, DrMaler.Leise, 156, HorizontalAlignment.Right);
        }
        M.Text(new Vector2(x, o + 312), "Türme", 17, DrMaler.Leise, 80);
        for (var i = 0; i < m.Tuerme.Length; i++)
        {
            M.Symbol($"turm_{m.Tuerme[i]}", new Vector2(x + 96 + (i * 48), o + 306), 42);
        }
        M.Text(new Vector2(x, o + 362), "Kommandant", 17, DrMaler.Leise, breit);
        for (var i = 0; i < m.Drachen.Length; i++)
        {
            var d = W.Drachen[m.Drachen[i]];
            var mitte = new Vector2(r.GetCenter().X + ((i - ((m.Drachen.Length - 1) / 2f)) * 130), o + 418);
            var f = Elementfarbe(d.Element);
            var gewaehlt = _s.Kommandant == m.Drachen[i];
            M.Rund($"kommandant:{m.Drachen[i]}", mitte, 40, "drache", gewaehlt: gewaehlt, rand: f, farbe: f);
            M.Text(mitte + new Vector2(-65, 62), $"{d.Name} · {W.Elemente[d.Element]}", 17, gewaehlt ? null : DrMaler.Leise, 130, HorizontalAlignment.Center, fett: gewaehlt);
        }
        var ruf = W.Drachen[_s.Kommandant].Faehigkeit;
        M.Text(new Vector2(x, o + 518), $"Drachenruf: {ruf.Name}", 18, Elementfarbe(W.Drachen[_s.Kommandant].Element), breit, HorizontalAlignment.Center, fett: true);
        M.Absatz(new Rect2(x, o + 528, breit, 46), ruf.Text, 16, DrMaler.Leise);
        M.Knopf("starten", new Rect2(x, r.End.Y - 72, breit, 54), frei ? $"Mit {W.Drachen[_s.Kommandant].Name} starten" : $"Erst „{W.Missionen[_s.Stand.Reihe[_s.Stand.Reihe.ToList().IndexOf(p.Mission) - 1]].Titel}“", frei, groesse: 21, symbol: frei ? "weiter" : "schloss", stark: true);
    }

    private void Sterne(Vector2 ort, int anzahl, float gross)
    {
        for (var i = 0; i < 3; i++)
        {
            M.Symbol(i < anzahl ? "stern" : "stern_leer", ort + new Vector2(i * gross * 1.12f, 0), gross);
        }
    }

    // ---------------- Tafeln
    private Rect2 Mitte(float breit, float hoch, string titel, bool zu = true)
    {
        var r = new Rect2((G.X - breit) / 2, (G.Y - hoch) / 2, breit, hoch);
        M.Kasten(r, Tafel);
        M.Text(new Vector2(r.Position.X + 60, r.Position.Y + 48), titel, 30, DrMaler.Gold, breit - 120, HorizontalAlignment.Center, fett: true);
        if (zu)
        {
            M.Rund("schliessen", new Vector2(r.End.X - 34, r.Position.Y + 34), 22, "zu");
        }
        return r;
    }

    private void Menue()
    {
        var r = Mitte(400, 420, "Pause", zu: false);
        (string Id, string Text)[] alle = [("weiter", "Weiterspielen"), ("neu", "Mission neu beginnen"), ("chronik", "Wesen-Chronik"), ("bedienung", "Bedienung"), ("karte", "Zur Missionskarte")];
        for (var i = 0; i < alle.Length; i++)
        {
            M.Knopf(alle[i].Id, new Rect2(r.Position.X + 40, r.Position.Y + 76 + (i * 64), 320, 50), alle[i].Text, groesse: 20, stark: i == 0);
        }
    }

    /// <summary>Was man tun kann und womit, fuer das Geraet, das gerade benutzt wird. Tastennamen kommen aus der echten Belegung.</summary>
    private void Bedienung(bool start)
    {
        var zeilen = Bedienung(_s.Hand);
        var kurz = start ? zeilen.Where(z => z.Start).ToList() : zeilen;
        const float hoch = 31;
        // feste Groesse fuer alle Geraete: die Listen sind gleich lang
        var r = Mitte(860, (start ? 196 : 104) + (kurz.Count * hoch), start ? "Die Drachen" : "Bedienung", zu: !start);
        var y = r.Position.Y + 84;
        if (start)
        {
            M.Text(new Vector2(r.Position.X + 30, y), "Beschütze den Obelisken: Türme an den Wegen, dein Drache mitten im Kampf.", 20, null, 800, HorizontalAlignment.Center);
            y += 40;
        }
        foreach (var (was, womit, _) in kurz)
        {
            M.Text(new Vector2(r.Position.X + 40, y + 6), was, 18, DrMaler.Leise, 300);
            M.Text(new Vector2(r.Position.X + 344, y + 6), womit, 18, null, 480, fett: true);
            y += hoch;
        }
        if (start)
        {
            M.Knopf("los", new Rect2(r.GetCenter().X - 120, r.End.Y - 62, 240, 46), "Los geht’s", groesse: 21, stark: true);
        }
    }

    public static List<(string Was, string Womit, bool Start)> Bedienung(ArkadeGeraet.Art hand)
    {
        string T(string aufgabe) => ArkadeEingabe.Zeichen(aufgabe, hand).FirstOrDefault().Text ?? "";
        return hand switch
        {
            ArkadeGeraet.Art.Tastatur =>
            [
                ("Sockel, Turm oder Drache wählen", "Linksklick", true),
                ("Turm bauen", "Sockel anklicken, dann den Turm (oder 1 bis 5)", true),
                ("Drache schicken", "Drache anklicken, dann das Ziel", true),
                ("Drachenruf", $"{T(ArkadeBelegung.Kraft1)} oder Knopf, dann das Ziel", true),
                ("Selbst der Drache sein", $"{T(ArkadeBelegung.Kraft2)} oder Knopf, noch einmal: zurück", true),
                ("… fliegen, zielen, angreifen", $"{T(ArkadeBelegung.Hoch)} {T(ArkadeBelegung.Links)} {T(ArkadeBelegung.Runter)} {T(ArkadeBelegung.Rechts)}, Maus bewegen, linke Maustaste halten", true),
                ("Nächste Welle rufen", $"{T(ArkadeBelegung.Welle)} oder Knopf", true),
                ("Tempo ×1 und ×2", $"{T(ArkadeBelegung.Tempo)} oder Knopf", false),
                ("Pause (Bauen geht weiter)", $"{T(ArkadeBelegung.Pause)} oder Knopf", false),
                ("Karte schieben", $"{T(ArkadeBelegung.Hoch)} {T(ArkadeBelegung.Links)} {T(ArkadeBelegung.Runter)} {T(ArkadeBelegung.Rechts)}, Bildrand oder mittlere Maustaste ziehen", false),
                ("Näher und weiter", "Mausrad", false),
                ("Wesen ansehen", "Maus darüber halten", false),
                ("Zurück, Menü", $"{T(ArkadeBelegung.Zurueck)}, zurück auch mit Rechtsklick", false),
            ],
            ArkadeGeraet.Art.Controller =>
            [
                ("Sockel, Turm oder Drache wählen", $"rechter Stick zeigt, {T(ArkadeBelegung.Handeln)} wählt", true),
                ("Turm bauen", $"Sockel wählen, {T(ArkadeBelegung.Kraft3)} und {T(ArkadeBelegung.Waffe)} wechseln, {T(ArkadeBelegung.Handeln)} baut", true),
                ("Drache schicken", $"Drache wählen, dann das Ziel mit {T(ArkadeBelegung.Handeln)}", true),
                ("Drachenruf", $"{T(ArkadeBelegung.Kraft1)}, dann das Ziel mit {T(ArkadeBelegung.Handeln)}", true),
                ("Selbst der Drache sein", $"{T(ArkadeBelegung.Kraft2)} (rechten Stick drücken), noch einmal: zurück", true),
                ("… fliegen, zielen, angreifen", $"linker Stick, rechter Stick, {T(ArkadeBelegung.Schiessen)} halten", true),
                ("Nächste Welle rufen", T(ArkadeBelegung.Welle), true),
                ("Tempo ×1 und ×2", T(ArkadeBelegung.Tempo), false),
                ("Pause (Bauen geht weiter)", T(ArkadeBelegung.Pause), false),
                ("Karte schieben", "linker Stick", false),
                ("Näher und weiter", "Steuerkreuz hoch und runter", false),
                ("Wesen ansehen", "Zeiger darüber halten", false),
                ("Zurück, Menü", T(ArkadeBelegung.Zurueck), false),
            ],
            _ =>
            [
                ("Sockel, Turm oder Drache wählen", "antippen", true),
                ("Turm bauen", "Sockel antippen, Turm antippen, „Bauen“", true),
                ("Drache schicken", "Drache antippen, dann das Ziel", true),
                ("Drachenruf", "zweiter Knopf unten links, dann das Ziel", true),
                ("Selbst der Drache sein", "dritter Knopf unten links, noch einmal: zurück", true),
                ("… fliegen, zielen, angreifen", "linker Stick, rechter Stick ziehen", true),
                ("Nächste Welle rufen", "Knopf unten rechts", true),
                ("Tempo ×1 und ×2", "Knopf oben rechts", false),
                ("Pause (Bauen geht weiter)", "Knopf oben rechts", false),
                ("Karte schieben", "mit einem Finger ziehen", false),
                ("Näher und weiter", "mit zwei Fingern", false),
                ("Wesen ansehen", "antippen", false),
                ("Zurück, Menü", "daneben tippen, Zahnrad oben rechts", false),
            ],
        };
    }

    /// <summary>Kommazahl mit Einheit, auf jedem Rechner deutsch geschrieben.</summary>
    private static string Komma(float zahl, string einheit) => $"{zahl.ToString("0.0#", System.Globalization.CultureInfo.InvariantCulture).Replace('.', ',')} {einheit}";

    private void Chronik()
    {
        var r = Mitte(940, 560, "Wesen-Chronik");
        var arten = _s.Wesenarten;
        for (var i = 0; i < arten.Length; i++)
        {
            var bekannt = _s.Stand.Begegnungen(arten[i]) > 0;
            M.Knopf($"blatt:{i}", new Rect2(r.Position.X + 30, r.Position.Y + 82 + (i * 58), 250, 48), bekannt ? W.Wesen[arten[i]].Name : "Unbekannt", gewaehlt: i == _s.Blatt, symbol: bekannt ? "" : "schloss");
        }
        var art = arten[_s.Blatt];
        var offen = _s.Stand.Zeilen(art);
        var text = W.Chronik.Texte[art];
        (string Titel, string Text)[] zeilen = [("Was es ist", text.Was), ("Was es einmal war", text.Wurde), ("Schwäche", text.Schwach), ("Stärke", text.Stark)];
        var x = r.Position.X + 310;
        for (var i = 0; i < zeilen.Length; i++)
        {
            var y = r.Position.Y + 84 + (i * 114);
            M.Text(new Vector2(x, y + 18), zeilen[i].Titel, 19, i < offen ? DrMaler.Gold : DrMaler.Leise, 600, fett: true);
            M.Absatz(new Rect2(x, y + 26, 600, 76), i < offen ? zeilen[i].Text : $"Öffnet sich nach {W.Chronik.Schwellen[i]} Begegnungen (bisher {_s.Stand.Begegnungen(art)}).", 17, i < offen ? null : DrMaler.Leise);
        }
        // links unten steht das Wesen selbst, vor der ersten Begegnung nur als Schatten
        _modelle ??= DrBild.Modelle();
        _schauWesen.Mesh = _modelle[$"wesen_{art}"];
        _schauWesen.MaterialOverride = offen > 0 ? DrBildMaterial(art) : _schatten;
        _schauWesen.Rotation = new Vector3(0, (Time.GetTicksMsec() / 1000f) * 0.7f, 0);
        (_schauBild.Position, _schauBild.Size) = (new Vector2(r.Position.X + 26, r.Position.Y + 300) * M.Mass, new Vector2(260, 200) * M.Mass);
        M.Text(new Vector2(r.Position.X + 30, r.End.Y - 32), $"Begegnungen: {_s.Stand.Begegnungen(art)}", 17, DrMaler.Leise, 250, HorizontalAlignment.Center);
    }

    private readonly StandardMaterial3D _schatten = new() { AlbedoColor = new Color(0.05f, 0.04f, 0.09f), Roughness = 1 };
    private readonly Dictionary<string, ShaderMaterial> _haut = [];

    private ShaderMaterial DrBildMaterial(string art)
    {
        if (!_haut.TryGetValue(art, out var m))
        {
            _haut[art] = m = DrBild.Haut(art, W.Wesen[art].Unsichtbar);
        }
        return m;
    }

    private void Listen()
    {
        var r = Mitte(860, 560, "Bestenlisten");
        var reihe = _s.Stand.Reihe;
        for (var i = 0; i <= reihe.Count; i++)
        {
            M.Knopf($"blatt:{i}", new Rect2(r.Position.X + 30, r.Position.Y + 82 + (i * 58), 250, 48), i < reihe.Count ? W.Missionen[reihe[i]].Titel : "Alle Missionen", gewaehlt: i == _s.Blatt);
        }
        var liste = _s.Stand.Liste(_s.Blatt < reihe.Count ? reihe[_s.Blatt] : ArkadeBestenstand.DurchlaufSchluessel);
        Tabelle(new Vector2(r.Position.X + 320, r.Position.Y + 84), liste, 0);
        M.Text(new Vector2(r.Position.X + 320, r.End.Y - 62), liste.EigenerBestwert > 0 ? $"Deine Bestzeit: {Zeit(liste.EigenerBestwert)}" : "Noch keine eigene Zeit", 18, ArkadeBestenTafel.Eigen, 500);
        M.Text(new Vector2(r.Position.X + 320, r.End.Y - 34), $"Gesamte Spielzeit: {ArkadeBestenstand.Dauer(_s.Stand.Spielzeit)}", 17, DrMaler.Leise, 500);
    }

    /// <summary>Tabelle wie <see cref="ArkadeBestenTafel"/> (Platz, Name, Zeit, Tag; eigene Zeilen tuerkis), 500 Einheiten breit.</summary>
    private void Tabelle(Vector2 ort, ArkadeBestenliste liste, int neu)
    {
        void Zeile(float y, string platz, string name, string zeit, string tag, Color farbe, bool fett)
        {
            M.Text(new Vector2(ort.X, y), platz, 18, farbe, 44, HorizontalAlignment.Right, fett);
            M.Text(new Vector2(ort.X + 64, y), name, 18, farbe, 150, fett: fett);
            M.Text(new Vector2(ort.X + 220, y), zeit, 18, farbe, 100, HorizontalAlignment.Right, fett);
            M.Text(new Vector2(ort.X + 350, y), tag, 18, farbe, 140, fett: fett);
        }
        Zeile(ort.Y + 16, "Platz", "Name", "Zeit", "Tag", DrMaler.Leise, false);
        for (var i = 0; i < liste.Eintraege.Count; i++)
        {
            var e = liste.Eintraege[i];
            var y = ort.Y + 48 + (i * 33);
            if (i + 1 == neu)
            {
                M.Flaechig(new Rect2(ort.X - 4, y - 22, 500, 31), ArkadeBestenTafel.Eigen with { A = 0.16f });
            }
            var tag = DateOnly.TryParseExact(e.Datum, "yyyy-MM-dd", out var d) ? $"{d:dd.MM.yyyy}" : "";
            Zeile(y, $"{i + 1}.", e.Name, Zeit(e.Wert), tag, e.Eigen ? ArkadeBestenTafel.Eigen : ArkadeBestenTafel.Erfunden, i + 1 == neu);
        }
    }

    private void Ende(DrSim s)
    {
        var sieg = _s.Ergebnis is not null;
        var r = Mitte(920, 560, sieg ? "Der Obelisk leuchtet!" : "Der Obelisk ist erloschen", zu: false);
        var x = r.Position.X + 36;
        var o = r.Position.Y;
        const float breit = 300;
        M.Text(new Vector2(x, o + 100), W.Missionen[_s.Mission].Titel, 22, null, breit, HorizontalAlignment.Center, fett: true);
        Sterne(new Vector2(x + 82, o + 150), s.Sterne, 60);
        var y = o + 222;
        void Zeile(string was, string wert, Color? farbe = null)
        {
            // der Wert hat den ganzen Platz hinter seinem Namen, beide beruehren sich nie
            var name = M.Breite(was, 18) + 12;
            M.Text(new Vector2(x, y), was, 18, DrMaler.Leise);
            M.Text(new Vector2(x + name, y), wert, 19, farbe, breit - name, HorizontalAlignment.Right, fett: true);
            y += 32;
        }
        if (_s.Ergebnis is var (e, ganz))
        {
            Zeile("Leben übrig", $"{s.Leben} von {W.ObeliskLeben}");
            Zeile("Deine Zeit", Zeit(e.Wert), ArkadeBestenTafel.Eigen);
            Zeile(e.NeueBestzeit ? "Neue Bestzeit!" : "Deine Bestzeit", Zeit(e.Bestwert), e.NeueBestzeit ? DrMaler.Gold : null);
            Zeile("Platz", e.Platz > 0 ? $"{e.Platz} von 10" : "nicht unter den 10");
            if (ganz is not null)
            {
                Zeile("Alle Missionen", $"{Zeit(ganz.Wert)}{(ganz.Platz > 0 ? $", Platz {ganz.Platz}" : "")}", DrMaler.Gold);
            }
        }
        else
        {
            Zeile("Geschafft", $"Welle {Math.Max(0, s.Welle - 1)} von {s.Mission.Wellen}");
            Zeile("Zeit", Zeit(s.Zeit));
            M.Absatz(new Rect2(x, y - 6, breit, 100), "Mehr Türme an den Stellen, an denen der Weg zweimal vorbeiführt, und der Drache dort, wo die meisten Wesen sind.", 17, DrMaler.Leise);
        }
        Tabelle(new Vector2(r.Position.X + 380, o + 84), _s.Stand.Liste(_s.Mission), _s.Ergebnis?.Mission.Platz ?? 0);
        var weiter = sieg && _s.Mission != _s.Stand.Reihe[^1];
        M.Knopf("neu", new Rect2(x, r.End.Y - 72, 240, 50), "Noch einmal", groesse: 20, stark: !weiter);
        M.Knopf("karte", new Rect2(x + 260, r.End.Y - 72, 280, 50), "Zur Missionskarte", groesse: 20);
        if (weiter)
        {
            M.Knopf("naechste", new Rect2(x + 560, r.End.Y - 72, 288, 50), "Nächste Mission", groesse: 20, symbol: "weiter", stark: true);
        }
    }

    private static string Zeit(double s) => ArkadeBestenliste.Text(s, ArkadeWertung.Zeit);
}
