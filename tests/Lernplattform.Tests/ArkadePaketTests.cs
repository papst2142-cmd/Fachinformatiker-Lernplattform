using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.GodotTeil;

namespace Lernplattform.Tests;

/// <summary>Weisung ARK-2: Pruefung der Arkade-Pakete vor dem Laden und die Vorgaben der gemeinsamen Eingabe.</summary>
public sealed class ArkadePaketTests : IDisposable
{
    private readonly string _ordner = Directory.CreateTempSubdirectory("arkade").FullName;

    public void Dispose() => Directory.Delete(_ordner, true);

    private const string Szene = "arkade/arkade_x/start.tscn.remap";

    private static byte[] Pck(uint format = 3, uint kopfMerkmale = 2, params (string Pfad, uint Merkmale)[] dateien)
    {
        using var s = new MemoryStream();
        using var w = new BinaryWriter(s);
        w.Write("GDPC"u8);
        w.Write(format);
        w.Write(4u);
        w.Write(8u);
        w.Write(0u);
        w.Write(kopfMerkmale);
        w.Write(112ul);
        if (format >= 3)
        {
            w.Write(116ul);
            w.Write(new byte[112 - (int)s.Position]);
        }
        else
        {
            w.Write(new byte[64]);
        }
        if (format >= 3)
        {
            w.Write("abcd"u8);
        }
        w.Write((uint)dateien.Length);
        foreach (var (pfad, merkmale) in dateien)
        {
            var p = Encoding.UTF8.GetBytes(pfad);
            var lang = (p.Length + 3) / 4 * 4;
            w.Write((uint)lang);
            w.Write(p);
            w.Write(new byte[lang - p.Length]);
            w.Write(0ul);
            w.Write(4ul);
            w.Write(new byte[16]);
            w.Write(merkmale);
        }
        return s.ToArray();
    }

    private void Schreiben(byte[] pck, string? summe = null, string braucht = "1.67.3", int stand = 1, string szene = "res://arkade/arkade_x/start.tscn")
    {
        File.WriteAllBytes(Path.Combine(_ordner, ArkadePaket.InhaltDatei), pck);
        File.WriteAllText(Path.Combine(_ordner, ArkadePaket.KopfDatei), JsonSerializer.Serialize(new Dictionary<string, object>
        {
            ["kennung"] = "arkade_x", ["titel"] = "X", ["stand"] = stand, ["braucht_app"] = braucht, ["startszene"] = szene,
            ["sha256"] = summe ?? Convert.ToHexStringLower(SHA256.HashData(pck)), ["erfolge"] = new[] { "geschafft" },
        }));
    }

    private ArkadeStatus Status(int? geladen = null) => ArkadePaket.Pruefen(_ordner, "arkade_x", "1.67.3", geladen).Status;

    [Fact]
    public void HeilesPaket_IstBereit()
    {
        Schreiben(Pck(dateien: [(Szene, 0), (".godot/exported/1/export-a-start.scn", 0), ("res://arkade/arkade_x/bild.png.import", 0)]));
        var b = ArkadePaket.Pruefen(_ordner, "arkade_x", "1.67.3");
        Assert.Equal(ArkadeStatus.Bereit, b.Status);
        Assert.Equal(["geschafft"], b.Kopf!.Erfolge);
    }

    [Fact]
    public void FehltOderBeschaedigt_WirdNieGeladen()
    {
        Assert.Equal(ArkadeStatus.Fehlt, Status());
        var heil = Pck(dateien: (Szene, 0));
        var summe = Convert.ToHexStringLower(SHA256.HashData(heil));
        Schreiben(heil[..^9], summe);
        Assert.Equal(ArkadeStatus.Beschaedigt, Status());
        // auch mit passender Pruefsumme: abgeschnitten, kein Godot-Paket, verschluesselt, unbekanntes Format
        Schreiben(heil[..^9]);
        Assert.Equal(ArkadeStatus.Beschaedigt, Status());
        Schreiben([1, 2, 3, 4, 5]);
        Assert.Equal(ArkadeStatus.Beschaedigt, Status());
        Schreiben(Pck(kopfMerkmale: 3, dateien: (Szene, 0)));
        Assert.Equal(ArkadeStatus.Beschaedigt, Status());
        Schreiben(Pck(format: 9, dateien: (Szene, 0)));
        Assert.Equal(ArkadeStatus.Beschaedigt, Status());
        File.WriteAllText(Path.Combine(_ordner, ArkadePaket.KopfDatei), "{\"kennung\":\"arkade_x\"}");
        Assert.Equal(ArkadeStatus.Beschaedigt, Status());
    }

    /// <summary>
    /// A 1.68.4 (EE-W56c, Ursache am Handy): eine LEERE Kopie (0 Byte, wie sie <c>DirAccess.CopyAbsolute</c> auf Android aus der APK
    /// anlegte) gilt nie als stimmend, ebenso falsche Groesse oder Pruefsumme; nur die echte Datei stimmt. Die Pruefung beim Start meldet
    /// die leere Datei weiter als beschaedigt (keine Lockerung).
    /// </summary>
    [Fact]
    public void Kopie_LeerOderFalsch_StimmtNie()
    {
        var heil = Pck(dateien: (Szene, 0));
        Schreiben(heil);
        var kopf = File.ReadAllText(Path.Combine(_ordner, ArkadePaket.KopfDatei));
        var pck = Path.Combine(_ordner, ArkadePaket.InhaltDatei);
        Assert.Null(ArkadePaket.KopieStimmt(pck, heil.Length, kopf));
        Assert.StartsWith("Groesse", ArkadePaket.KopieStimmt(pck, heil.Length + 1, kopf), StringComparison.Ordinal);
        var falsch = (byte[])heil.Clone();
        falsch[^1] ^= 1;
        File.WriteAllBytes(pck, falsch);
        Assert.StartsWith("Pruefsumme", ArkadePaket.KopieStimmt(pck, heil.Length, kopf), StringComparison.Ordinal);
        File.WriteAllBytes(pck, []);
        Assert.StartsWith("Groesse 0", ArkadePaket.KopieStimmt(pck, 0, kopf), StringComparison.Ordinal);
        Assert.StartsWith("Groesse 0", ArkadePaket.KopieStimmt(pck, heil.Length, kopf), StringComparison.Ordinal);
        Assert.NotNull(ArkadePaket.KopieStimmt(pck, heil.Length, "{kaputt"));
        Assert.Equal(ArkadeStatus.Beschaedigt, Status());
    }

    /// <summary>A 1.68.4 (EE-W56c): die APK-Kopie laeuft nie wieder ueber <c>DirAccess.CopyAbsolute</c> und prueft jede Kopie.</summary>
    [Fact]
    public void ApkKopie_OhneCopyAbsolute_MitPruefung()
    {
        var wurzel = AppContext.BaseDirectory;
        while (!File.Exists(Path.Combine(wurzel, "Directory.Build.props")))
        {
            wurzel = Path.GetDirectoryName(wurzel)!;
        }
        var apk = File.ReadAllText(Path.Combine(wurzel, "src", "Lernplattform.Godot", "Lernen", "ArkadeApk.cs"));
        Assert.DoesNotContain("DirAccess.CopyAbsolute(", apk, StringComparison.Ordinal);
        Assert.Contains("ArkadePaket.KopieStimmt(ziel, laenge, kopf)", apk, StringComparison.Ordinal);
        Assert.Contains("new FileInfo(inhaltZiel).Length == laenge", apk, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("project.binary", 0)]
    [InlineData("arkade/arkade_y/start.tscn", 0)]
    [InlineData("arkade/arkade_x/../../Haupt.tscn", 0)]
    [InlineData("src/Arkade/ArkadeSpiel.cs", 0)]
    [InlineData("arkade/arkade_x/weg.png", 2)]
    public void DateiAusserhalbDesEigenenOrdners_WirdAbgelehnt(string pfad, uint merkmale)
    {
        Schreiben(Pck(dateien: [(Szene, 0), (pfad, merkmale)]));
        Assert.Equal(ArkadeStatus.FremdeDateien, Status());
    }

    [Fact]
    public void StartszeneAusserhalb_NeuereApp_UndAndererStand()
    {
        var heil = Pck(dateien: (Szene, 0));
        Schreiben(heil, szene: "res://Haupt.tscn");
        Assert.Equal(ArkadeStatus.FremdeDateien, Status());
        Schreiben(heil, braucht: "1.70.0");
        Assert.Equal(ArkadeStatus.AppZuAlt, Status());
        Schreiben(heil, stand: 2);
        Assert.Equal(ArkadeStatus.ErstNachNeustart, Status(geladen: 1));
        Assert.Equal(ArkadeStatus.Bereit, Status(geladen: 2));
    }

    [Fact]
    public void Vorgaben_SindDieDerTastenbelegung()
    {
        var ids = Tastenbelegung.Aufgaben.Select(a => a.Id).ToList();
        foreach (var (id, tasten, _) in ArkadeBelegung.Aufgaben.Where(a => !ArkadeBelegung.NurArkade(a.Id) && a.Id != ArkadeBelegung.Zurueck))
        {
            Assert.Contains(id, ids);
            Assert.Equal(new Tastenbelegung().Tasten(id), tasten);
        }
        // Schiessen und Waffe liegen auf Tasten, die die Stadt frei laesst
        Assert.Null(new Tastenbelegung().AufgabeFuer("J"));
        Assert.Null(new Tastenbelegung().AufgabeFuer("K"));
        Assert.Equal(ArkadeBelegung.Aufgaben.Count, ArkadeBelegung.Aufgaben.Select(a => a.Id).Distinct().Count());
    }

    [Fact]
    public void Tastennamen_PassenZurGegenrichtungDesSpiels()
    {
        foreach (var taste in Tastenbelegung.Aufgaben.SelectMany(a => a.Standard).Append("NumPad4").Append("D7").Append("OemComma"))
        {
            Assert.Equal(taste, Lernplattform.GodotEngine.KameraTasten.Name(ArkadeBelegung.GodotTaste(taste)));
        }
    }

    /// <summary>ARK-86, AEB-23: in einem Strategie-Spiel stoeren sich Zoom, Welle, Tempo, Kamera, Bauen und Pause weder auf Tasten noch am Controller.</summary>
    [Fact]
    public void Strategie_AbWerkOhneDoppelteBelegung()
    {
        string[] spielt = [ArkadeBelegung.Links, ArkadeBelegung.Rechts, ArkadeBelegung.Hoch, ArkadeBelegung.Runter, ArkadeBelegung.ZoomRein, ArkadeBelegung.ZoomRaus,
            ArkadeBelegung.Welle, ArkadeBelegung.Tempo, ArkadeBelegung.Pause, ArkadeBelegung.Kraft1, ArkadeBelegung.Kraft2, ArkadeBelegung.Schiessen];
        var lage = ArkadeBelegung.Aufgaben.Where(a => spielt.Contains(a.Id)).ToList();
        Assert.Equal(spielt.Length, lage.Count);
        Assert.Empty(ArkadeBelegung.Doppelt(lage.Select(a => (a.Id, a.Tasten.Append(a.Knopf)))));
        Assert.All(lage.Where(a => a.Id is ArkadeBelegung.ZoomRein or ArkadeBelegung.ZoomRaus), a => Assert.NotNull(ArkadeBelegung.Knopfnummer(a.Knopf)));
        // Gegenprobe: Bauen auf F stieße mit „Welle rufen“ zusammen
        Assert.Single(ArkadeBelegung.Doppelt(lage.Select(a => (a.Id, a.Tasten.Append(a.Knopf))).Append(("Bauen", ["F"]))));
    }

    /// <summary>Weisung ARK-4: je Lage hat eine Taste nur eine Aufgabe. Zwei Wege zum selben Ergebnis sind erlaubt.</summary>
    [Fact]
    public void Doppelt_FindetZweiAufgabenAufEinerTaste()
    {
        Assert.Empty(ArkadeBelegung.Doppelt([("Springen", ["Space", "A"]), ("Rutschen", ["F", "X"]), ("Zielen", [""]), ("Laufen", [""])]));
        Assert.Empty(ArkadeBelegung.Doppelt([("Menü schließen", ["Escape", "Start"]), ("Menü schließen", ["Escape", "B"])]));
        Assert.Equal(["F: Licht und Rutschen"], ArkadeBelegung.Doppelt([("Licht", ["F", "X"]), ("Springen", ["Space"]), ("Rutschen", ["F", "A"])]));
    }

    [Theory]
    [InlineData("F: Licht einschalten", true)]
    [InlineData("Esc: Pause", true)]
    [InlineData("Drück die Leertaste!", true)]
    [InlineData("Fehler im Flur, Abschnitt 2", false)]
    [InlineData("Maschinengewehr: an", false)]
    [InlineData("", false)]
    public void NenntTaste_FindetNurGanzeNamen(string text, bool nennt) =>
        Assert.Equal(nennt, ArkadeBelegung.NenntTaste(text, ["F", "A", "Esc", "Leertaste", "RT", ""]));

    [Theory]
    [InlineData(0.2f, 0f)]
    [InlineData(-0.6f, -0.5f)]
    [InlineData(1f, 1f)]
    public void Totzone_DanachStufenlos(float ein, float aus) => Assert.Equal(aus, ArkadeBelegung.OhneTotzone(ein), 4);

    /// <summary>Weisung ARK-86: der Zielstick zielt rundum genau dorthin, wohin der Daumen ihn zieht. Gegenprobe: Totzone je Achse biegt die Richtung.</summary>
    [Fact]
    public void Zielstick_BiegtKeineRichtung()
    {
        var alt = 0.0;
        for (var grad = 0; grad < 360; grad++)
        {
            var (s, c) = MathF.SinCos(grad * MathF.PI / 180);
            foreach (var lang in new[] { 0.5f, 0.95f })
            {
                double Ab((float X, float Y) v) => Math.Abs(Math.IEEERemainder((Math.Atan2(v.Y, v.X) * 180 / Math.PI) - grad, 360));
                Assert.True(Ab(ArkadeBelegung.StickOhneTotzone(c * lang, s * lang)) < 0.01, $"{grad} Grad");
                alt = Math.Max(alt, Ab((ArkadeBelegung.OhneTotzone(c * lang), ArkadeBelegung.OhneTotzone(s * lang))));
            }
        }
        Assert.True(alt > 10, $"{alt}");
        Assert.Equal((0f, 0f), ArkadeBelegung.StickOhneTotzone(0.14f, -0.14f));
        Assert.Equal((0f, 1f), ArkadeBelegung.StickOhneTotzone(0, 1));
    }

    /// <summary>Weisung ARK-86a: am Android-Tablet zaehlt jeder Controller, auch einer, den Godot nicht mit Namen kennt; am PC nur bekannte (ARK-80).</summary>
    [Theory]
    [InlineData(true, false, true)]
    [InlineData(false, false, false)]
    [InlineData(false, true, true)]
    public void Gamepad_AmTabletAuchUnbekannteModelle(bool bekannt, bool android, bool zaehlt) =>
        Assert.Equal(zaehlt, ArkadeBelegung.EchtesGamepad(bekannt, android));
}
