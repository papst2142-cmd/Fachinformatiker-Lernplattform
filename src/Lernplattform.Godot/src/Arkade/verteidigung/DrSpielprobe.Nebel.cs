using System.Globalization;
using Godot;

namespace Lernplattform.GodotSpiel.Arkade.Verteidigung;

/// <summary>
/// Giftnebel (Weisungen AE-14, AE-19, AE-65): <c>--spielprobe nebel [--ziel ordner]</c>, je einmal mit <c>--rendering-method forward_plus</c> und
/// <c>mobile</c>. Zu mehreren Zeitpunkten eines echten Kampfes vier Aufnahmen derselben Stelle: mit und ohne Nebel, mit und ohne Wesen.
/// A „Wand sichtbar“ = Anteil der Bildpunkte ueber den Wolken, die der Nebel deutlich veraendert. B „Wesen erkennbar“ = Kontrast eines Wesens im
/// Nebel gegen den ohne Nebel. Zum Schluss beide Gegenproben: zu lichter Nebel und Wesen ohne Umriss muessen rot sein.
/// </summary>
public sealed partial class DrSpielprobe
{
    private const float WandDeckung = 0.50f, KontrastErhalt = 0.10f;   // Nico, Weisung AE-19: nie lockern
    private const float WandStufe = 0.12f, WesenStufe = 0.08f;

    private sealed record Aufnahme(byte[] Punkte, int Breit, int Hoch)
    {
        public float Anders(Aufnahme b, int x, int y)
        {
            var i = ((y * Breit) + x) * 3;
            return (Math.Abs(Punkte[i] - b.Punkte[i]) + Math.Abs(Punkte[i + 1] - b.Punkte[i + 1]) + Math.Abs(Punkte[i + 2] - b.Punkte[i + 2])) / 765f;
        }
    }

    /// <summary>Wilds 1 mit zwei voll ausgebauten Giftkelchen im Bund und einem, der allein steht.</summary>
    private DrSim NebelSzene()
    {
        _s.Starten("wilds_1", "veyra");
        var s = _s.Sim!;
        s.SchenkenFuerProbe(9000);
        // zwei Kelche im Bund, einer allein weiter hinten am Weg
        foreach (var (sockel, stufen) in new[] { (1, 3), (3, 3), (11, 1) })
        {
            s.Bauen(sockel, "gift");
            for (var i = 1; i < stufen; i++)
            {
                s.Ausbauen(sockel);
            }
        }
        Pruefen("Giftbund steht, ein Kelch bleibt allein", s.Tuerme[1]!.ImGiftbund && s.Tuerme[3]!.ImGiftbund && !s.Tuerme[11]!.ImGiftbund, "Sockel 1, 3 und 11");
        return s;
    }

    private static DrWolke[] Giftwand(DrSim s) => [.. s.Wolken.Where(w => w.Bund && s.Zeit - w.Von > 0.6f && w.Bis - s.Zeit > 1)];

    private static IEnumerable<DrWesen> ImGiftnebel(DrSim s) => s.Wesen.Where(w => w.Sichtbar && Giftwand(s).Any(q => q.Ort.DistanceTo(w.Ort) < q.Radius * 0.85f));

    /// <summary>Spielt ohne Bild, bis mindestens drei Wesen in der Wand stehen.</summary>
    private void BisNebelwand(DrSim s)
    {
        for (var i = 0; i < 9000; i++)
        {
            if (s.WelleRufbar && s.Wesen.Count < 6)
            {
                s.WelleRufen();
            }
            s.Schritt();
            s.Ereignisse.ForEach(_s.Feld!.Vorfall);
            s.Ereignisse.Clear();
            if (i > 150 && Giftwand(s).Length > 1 && ImGiftnebel(s).Count() > 2)
            {
                break;
            }
        }
    }

    /// <summary>Video: dieselbe Kamera auf beiden Wegen, erst ruhig, dann langsam um die Wand herum.</summary>
    private async Task VideoGift()
    {
        _pfeil.Visible = false;
        var s = NebelSzene();
        BisNebelwand(s);
        var mitte = Giftwand(s).Aggregate(Vector2.Zero, (p, w) => p + w.Ort) / Math.Max(1, Giftwand(s).Length);
        var ziel = s.Karte.Stand(mitte, 1);
        var kamera = new Camera3D { Fov = 40 };
        _s.AddChild(kamera);
        kamera.MakeCurrent();
        _s.Anzeige.Visible = false;
        Zeile($"SPIELPROBE Video ab Bild {Engine.GetFramesDrawn()}");
        for (var i = 0; i < 540; i++)
        {
            if (s.WelleRufbar && s.Wesen.Count < 14)   // Nachschub, damit der Nebel bis zum Schluss zu tun hat
            {
                s.WelleRufen();
            }
            var t = Mathf.SmoothStep(0, 1, Mathf.Clamp((i - 120) / 380f, 0, 1));
            var hoch = Mathf.Lerp(0.788f, 0.5f, t);
            var weit = Mathf.Sqrt(1 - (hoch * hoch));
            kamera.LookAtFromPosition(ziel + (new Vector3(Mathf.Sin(t * 0.9f) * weit, hoch, Mathf.Cos(t * 0.9f) * weit) * 22), ziel);
            await Bild();
        }
        kamera.QueueFree();
        _s.Anzeige.Visible = true;
    }

    private async Task Nebel()
    {
        await AusStart(new DrMausHand(_s));
        var ziel = Angabe("--ziel", "");
        var erwartet = OS.HasFeature("mobile") ? "mobile" : Angabe("--weg", "forward_plus");
        Pruefen("Darsteller", RenderingServer.GetCurrentRenderingMethod() == erwartet, $"{RenderingServer.GetCurrentRenderingMethod()}, Volumennebel {DrNebel.Volumen}");
        var s = NebelSzene();
        _s.Anzeige.Visible = false;
        var kamera = new Camera3D { Fov = 40 };
        _s.AddChild(kamera);
        kamera.MakeCurrent();
        var (a, b, verschluckt) = (new List<float>(), new List<float>(), new List<float>());
        for (var n = 0; n < int.Parse(Angabe("--mal", "4"), CultureInfo.InvariantCulture); n++)
        {
            await Weiter(n);
            var (deckung, erhalt) = await Messen(kamera, ziel.Length > 0 ? $"{ziel}/{n}" : "");
            a.Add(deckung);
            b.AddRange(erhalt);
            var nah = n % 2 == 0;
            Pruefen($"A Wand sichtbar, Zeitpunkt {n + 1}{(nah ? " nah" : " Uebersicht")}", deckung >= WandDeckung, string.Create(CultureInfo.InvariantCulture, $"{deckung:0.00}, Grenze {WandDeckung:0.00}"));
            Pruefen($"B Wesen im Nebel erkennbar, Zeitpunkt {n + 1}", erhalt.Count > 0 && erhalt.Min() >= KontrastErhalt, $"{erhalt.Count} Wesen: {string.Join(" ", erhalt.Select(e => e.ToString("0.00", CultureInfo.InvariantCulture)))}, Grenze 0.10");
            // Gegenprobe mit demselben Massstab: jeder Zeitpunkt, das schlechteste Wesen zaehlt
            _s.Feld!.OhneUmrissFuerProbe(true);
            verschluckt.AddRange((await Messen(kamera, "")).Erhalt);
            _s.Feld.OhneUmrissFuerProbe(false);
        }
        Zeile(string.Create(CultureInfo.InvariantCulture, $"SPIELPROBE Streuung A {a.Min():0.00} bis {a.Max():0.00}, B {b.Min():0.00} bis {b.Max():0.00} ({b.Count} Wesen)"));
        _s.Feld!.Nebel.DichteFuerProbe = 0.05f;
        var licht = await Messen(kamera, "");
        Pruefen("Gegenprobe zu lichter Nebel: A ist rot", licht.Deckung < WandDeckung, licht.Deckung.ToString("0.00", CultureInfo.InvariantCulture));
        _s.Feld.Nebel.DichteFuerProbe = 1;
        Pruefen("Gegenprobe ohne Umriss: B ist rot", verschluckt.Count > 0 && verschluckt.Min() < KontrastErhalt, string.Join(" ", verschluckt.Select(e => e.ToString("0.00", CultureInfo.InvariantCulture))));

        // Laeuft bis zum naechsten Zeitpunkt mit mindestens drei Wesen in der Wand; ab dort steht das Spiel
        async Task Weiter(int n)
        {
            _s.Feld!.NurFuerProbe(null, null);
            BisNebelwand(s);
            if (!_s.Pause)
            {
                _s.Ausloesen("pause");
            }
            var mitte = Wand().Aggregate(Vector2.Zero, (p, w) => p + w.Ort) / Math.Max(1, Wand().Length);
            var fern = n % 2 == 0 ? 20 : 34;
            var blick = s.Karte.Stand(mitte, 1);
            kamera.LookAtFromPosition(blick + (new Vector3(0, 0.788f, 0.616f) * fern), blick);
            await Bild(2);
        }
        DrWolke[] Wand() => Giftwand(s);
        IEnumerable<DrWesen> ImNebel() => ImGiftnebel(s);

        async Task<(float Deckung, List<float> Erhalt)> Messen(Camera3D k, string datei)
        {
            async Task<Aufnahme> Bildaufnahme(bool wesen, bool nebel)
            {
                _s.Feld!.NurFuerProbe(wesen, nebel);
                for (var i = 0; i < 3; i++)
                {
                    await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
                }
                var bild = GetViewport().GetTexture().GetImage();
                if (datei.Length > 0)
                {
                    bild.SavePng($"{datei}_{(nebel ? "nebel" : "klar")}_{(wesen ? "wesen" : "leer")}.png");
                }
                bild.Convert(Image.Format.Rgb8);
                return new Aufnahme(bild.GetData(), bild.GetWidth(), bild.GetHeight());
            }
            if (datei.Length > 0)
            {
                _s.Feld!.NurFuerProbe(null, null);
                await Bild(3);
                await Ablegen($"{datei}_spiel.png");
            }
            var (nm, no, km, ko) = (await Bildaufnahme(true, true), await Bildaufnahme(false, true), await Bildaufnahme(true, false), await Bildaufnahme(false, false));
            float JeMeter(Vector3 p) => ko.Hoch / 2f / Mathf.Tan(Mathf.DegToRad(k.Fov / 2)) / k.GlobalPosition.DistanceTo(p);
            var gesehen = new HashSet<int>();
            var gedeckt = 0;
            foreach (var w in Wand())
            {
                var p = s.Karte.Stand(w.Ort, 1.5f);
                foreach (var (x, y) in Kreis(k.UnprojectPosition(p), 1.26f * JeMeter(p), ko))
                {
                    if (gesehen.Add((y * ko.Breit) + x) && no.Anders(ko, x, y) > WandStufe)
                    {
                        gedeckt++;
                    }
                }
            }
            var erhalt = new List<float>();
            foreach (var w in ImNebel())
            {
                var p = s.Karte.Stand(w.Ort, 0.5f);
                var (mit, ohneNebel, zahl) = (0f, 0f, 0);
                foreach (var (x, y) in Kreis(k.UnprojectPosition(p), 1.5f * JeMeter(p), ko))
                {
                    var d = km.Anders(ko, x, y);
                    if (d >= WesenStufe)
                    {
                        (mit, ohneNebel, zahl) = (mit + nm.Anders(no, x, y), ohneNebel + d, zahl + 1);
                    }
                }
                if (zahl >= 30)   // sonst verdeckt ihn ein Turm oder Baum
                {
                    erhalt.Add(mit / ohneNebel);
                }
            }
            return (gedeckt / (float)Math.Max(1, gesehen.Count), erhalt);
        }
    }

    private static IEnumerable<(int X, int Y)> Kreis(Vector2 m, float r, Aufnahme b)
    {
        for (var y = Math.Max(0, (int)(m.Y - r)); y < Math.Min(b.Hoch, m.Y + r); y++)
        {
            for (var x = Math.Max(0, (int)(m.X - r)); x < Math.Min(b.Breit, m.X + r); x++)
            {
                if (new Vector2(x, y).DistanceTo(m) <= r)
                {
                    yield return (x, y);
                }
            }
        }
    }
}
