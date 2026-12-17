using System.Security.Cryptography;
using System.Text;

namespace Lernplattform.GodotEngine;

/// <summary>
/// Phase 2 (Weisung GP-59 Antwort 3a, Nico 12:22: "spaeter pruefen wir es erneut"): die fertig gerechnete Stadt im Datenordner
/// zwischenspeichern (<c>&lt;Datenordner&gt;/godot/stadt_&lt;Schluessel&gt;.bin</c>, nie im Installationsordner) und beim naechsten
/// Start nur lesen. Der Schluessel haengt an allem, was das Ergebnis aendert: dem gebauten Programm (Modulkennungen von Godot-Teil,
/// Core und Engine; jeder neue Bau rechnet neu) und den Eingaben (Stadt-Fassung, Jahreszeit, Fest, Schalter). Eine kaputte oder
/// fremde Datei wird nie benutzt: Kopf, Format, Schluessel und eine Pruefsumme ueber den ganzen Inhalt muessen stimmen, sonst wird
/// neu gerechnet (und die Datei ersetzt). Reines C# ohne Godot (Tests in Lernplattform.Tests).
/// </summary>
public static class StadtSpeicher
{
    public const string Vorsatz = "stadt_";
    private static readonly byte[] Kopf = "FISTADTZ"u8.ToArray();
    // 2: mit der Pruefzeile Tuerwege (GP-56, A 1.55.4); 3: mit den Pruefzeilen Tuerplatten und Wege-Stoss (A 1.56.1, GP-71/GP-72)
    // 4: mit der Pruefzeile Modelle und Schere nach Herkunft (A 1.57.1, Sammelliste 561)
    // 5: mit Bodenflicken je Stadtteil und ihrer Pruefzeile (A 1.58.2, Sammelliste 567)
    // 6: mit der Pruefzeile Parks (A 1.58.3, Sammelliste 580)
    private const int Format = 6;

    /// <summary>Schluessel aus Programmstand und Eingaben (hex, 16 Zeichen). <paramref name="rechner"/>: je ein Typ aus jedem
    /// Programmteil, der die Stadt rechnet (Spiel: Engine und Spiel-Kern; A 1.61.0: die Darstellung kennt den Spiel-Kern nicht).</summary>
    public static string Schluessel(IReadOnlyList<Type> rechner, params string[] eingaben)
    {
        var teile = new List<string> { typeof(StadtSpeicher).Assembly.ManifestModule.ModuleVersionId.ToString() };
        teile.AddRange(rechner.Select(t => t.Assembly.ManifestModule.ModuleVersionId.ToString()));
        teile.AddRange(eingaben);
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(string.Join("\n", teile))))[..16].ToLowerInvariant();
    }

    public static string Datei(string ordner, string schluessel) => Path.Combine(ordner, Vorsatz + schluessel + ".bin");

    /// <summary>Schreibt die Stadt (erst in eine Nebendatei, dann umbenennen); alte Staende mit anderem Schluessel werden entfernt,
    /// ausser denen in <paramref name="behalten"/> (Umstieg Godot, GU-02 L2: die Stadt eines neuen Spielstands und die mit den
    /// freigespielten Orten des Spielers liegen nebeneinander, sonst rechnete jeder Start eine der beiden neu).</summary>
    public static void Schreiben(string ordner, string schluessel, Stadtdaten d, params string[] behalten)
    {
        Directory.CreateDirectory(ordner);
        using var inhalt = new MemoryStream();
        using (var w = new BinaryWriter(inhalt, Encoding.UTF8, leaveOpen: true))
        {
            InhaltSchreiben(w, d);
        }
        var bytes = inhalt.ToArray();
        var ziel = Datei(ordner, schluessel);
        var neu = ziel + ".neu";
        using (var f = File.Create(neu))
        using (var w = new BinaryWriter(f, Encoding.UTF8))
        {
            w.Write(Kopf);
            w.Write(Format);
            w.Write(schluessel);
            w.Write(SHA256.HashData(bytes));
            w.Write(bytes.Length);
            w.Write(bytes);
        }
        File.Move(neu, ziel, true);
        foreach (var alt in Directory.EnumerateFiles(ordner, Vorsatz + "*.bin"))
        {
            if (!string.Equals(alt, ziel, StringComparison.Ordinal) && !behalten.Any(b => string.Equals(alt, Datei(ordner, b), StringComparison.Ordinal)))
            {
                File.Delete(alt);
            }
        }
    }

    /// <summary>Umstieg Godot (GU-02, L2): Datei mit der zuletzt gezeigten Stadt mit freigespielten Orten (Zeilen: Grund-Schluessel,
    /// Schluessel dieser Stadt, Kennung ihrer Orte). So zeigt der naechste Start gleich die Stadt des Spielers.</summary>
    public const string ZuletztName = Vorsatz + "orte_zuletzt.txt";

    /// <summary>Merkt die Stadt mit den Orten des Spielers (<paramref name="schluessel"/>) zum Grund-Schluessel <paramref name="basis"/>.</summary>
    public static void ZuletztSchreiben(string ordner, string basis, string schluessel, string kennung)
    {
        Directory.CreateDirectory(ordner);
        var ziel = Path.Combine(ordner, ZuletztName);
        File.WriteAllText(ziel + ".neu", basis + "\n" + schluessel + "\n" + kennung + "\n");
        File.Move(ziel + ".neu", ziel, true);
    }

    /// <summary>Schluessel und Kennung der zuletzt gezeigten Stadt mit Orten, wenn sie zum Grund-Schluessel passt; sonst null.</summary>
    public static (string Schluessel, string Kennung)? ZuletztLesen(string ordner, string basis)
    {
        try
        {
            var z = File.ReadAllLines(Path.Combine(ordner, ZuletztName));
            return z.Length >= 3 && z[0] == basis && z[1].Length > 0 && z[2].Length > 0 ? (z[1], z[2]) : null;
        }
        catch (Exception f) when (f is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>Liest die Stadt zum Schluessel oder null (fehlt, anderer Stand, kaputt).</summary>
    public static Stadtdaten? Lesen(string ordner, string schluessel)
    {
        var datei = Datei(ordner, schluessel);
        if (!File.Exists(datei))
        {
            return null;
        }
        try
        {
            using var f = File.OpenRead(datei);
            using var r = new BinaryReader(f, Encoding.UTF8);
            if (!r.ReadBytes(Kopf.Length).AsSpan().SequenceEqual(Kopf) || r.ReadInt32() != Format || r.ReadString() != schluessel)
            {
                return null;
            }
            var summe = r.ReadBytes(32);
            var laenge = r.ReadInt32();
            var bytes = r.ReadBytes(laenge);
            if (bytes.Length != laenge || !SHA256.HashData(bytes).AsSpan().SequenceEqual(summe) || f.Position != f.Length)
            {
                return null;
            }
            using var inhalt = new BinaryReader(new MemoryStream(bytes), Encoding.UTF8);
            return InhaltLesen(inhalt);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or EndOfStreamException or ArgumentException or FormatException)
        {
            return null;
        }
    }

    private static void Feld(BinaryWriter w, float[] f)
    {
        w.Write(f.Length);
        foreach (var x in f)
        {
            w.Write(x);
        }
    }

    private static void Feld(BinaryWriter w, int[] f)
    {
        w.Write(f.Length);
        foreach (var x in f)
        {
            w.Write(x);
        }
    }

    private static float[] Floats(BinaryReader r)
    {
        var f = new float[r.ReadInt32()];
        for (var i = 0; i < f.Length; i++)
        {
            f[i] = r.ReadSingle();
        }
        return f;
    }

    private static int[] Ints(BinaryReader r)
    {
        var f = new int[r.ReadInt32()];
        for (var i = 0; i < f.Length; i++)
        {
            f[i] = r.ReadInt32();
        }
        return f;
    }

    private static void InhaltSchreiben(BinaryWriter w, Stadtdaten d)
    {
        w.Write(d.Format);
        w.Write(d.Titel);
        w.Write(d.Abgesenkt);
        w.Write(d.Tuerwege);
        w.Write(d.Tuerplatten);
        w.Write(d.WegeStoss);
        w.Write(d.Modelle);
        w.Write(d.Bodenflicken);
        w.Write(d.Parks);
        w.Write(d.Nah);
        w.Write(d.NahWeg);
        w.Write(d.Breite);
        w.Write(d.Tiefe);
        w.Write(d.Meter);
        w.Write(d.Schritt);
        w.Write(d.Spalten);
        w.Write(d.Zeilen);
        w.Write(d.StartX);
        w.Write(d.StartZ);
        w.Write(d.LadenMs);
        w.Write(d.BauenMs);
        w.Write(d.GesamtMs);
        w.Write(d.SchereMs);
        w.Write(d.Frei.Length);
        w.Write(d.Frei);
        Feld(w, d.Boden);
        w.Write(d.Netze.Count);
        foreach (var n in d.Netze)
        {
            w.Write(n.Name);
            w.Write(n.Art);
            Feld(w, n.Ecken);
            Feld(w, n.Indizes);
            w.Write(n.PruefsummeGleich);
        }
        w.Write(d.Saetze.Count);
        foreach (var s in d.Saetze)
        {
            w.Write(s.Netz);
            w.Write(s.TanneAn);
            w.Write(s.TanneSaat);
            w.Write(s.TanneB);
            w.Write(s.TanneH);
            w.Write(s.TanneFuss);
            w.Write(s.LaubH);
            Feld(w, s.Lagen);
        }
        w.Write(d.SatzGruen.Count);
        foreach (var g in d.SatzGruen)
        {
            w.Write(g);
        }
        w.Write(d.Kacheln.Count);
        foreach (var k in d.Kacheln)
        {
            w.Write(k.Spalte);
            w.Write(k.Reihe);
            w.Write(k.MinX);
            w.Write(k.MinZ);
            w.Write(k.MaxX);
            w.Write(k.MaxZ);
            w.Write(k.KugelX);
            w.Write(k.KugelY);
            w.Write(k.KugelZ);
            w.Write(k.Halb);
            w.Write(k.FernStart);
            w.Write(k.FernAnzahl);
            w.Write(k.FestMit);
            w.Write(k.FestOhne);
            Feld(w, k.HausMit);
            Feld(w, k.HausOhne);
        }
        w.Write(d.Lampen.Count);
        foreach (var (x, y, z) in d.Lampen)
        {
            w.Write(x);
            w.Write(y);
            w.Write(z);
        }
        w.Write(d.LichtRg is not null);
        if (d.LichtRg is { } rg)
        {
            w.Write(rg.Length);
            w.Write(rg);
        }
        w.Write(d.LichtBreite);
        w.Write(d.LichtHoehe);
        w.Write(d.LichtX);
        w.Write(d.LichtZ);
        w.Write(d.LichtZelle);
        w.Write(d.Tageslicht.Count);
        foreach (var t in d.Tageslicht)
        {
            Feld(w, t);
        }
    }

    private static Stadtdaten InhaltLesen(BinaryReader r)
    {
        var d = new Stadtdaten
        {
            Format = r.ReadInt32(),
            Titel = r.ReadString(),
            Abgesenkt = r.ReadString(),
            Tuerwege = r.ReadString(),
            Tuerplatten = r.ReadString(),
            WegeStoss = r.ReadString(),
            Modelle = r.ReadString(),
            Bodenflicken = r.ReadString(),
            Parks = r.ReadString(),
            Nah = r.ReadSingle(),
            NahWeg = r.ReadSingle(),
            Breite = r.ReadSingle(),
            Tiefe = r.ReadSingle(),
            Meter = r.ReadSingle(),
            Schritt = r.ReadDouble(),
            Spalten = r.ReadInt32(),
            Zeilen = r.ReadInt32(),
            StartX = r.ReadSingle(),
            StartZ = r.ReadSingle(),
            LadenMs = r.ReadInt64(),
            BauenMs = r.ReadInt64(),
            GesamtMs = r.ReadInt64(),
            SchereMs = r.ReadInt64(),
        };
        d.Frei = r.ReadBytes(r.ReadInt32());
        d.Boden = Floats(r);
        for (var i = r.ReadInt32(); i > 0; i--)
        {
            d.Netze.Add(new Stadtdaten.NetzDaten(r.ReadString(), r.ReadInt32(), Floats(r), Ints(r), r.ReadBoolean()));
        }
        for (var i = r.ReadInt32(); i > 0; i--)
        {
            d.Saetze.Add(new Stadtdaten.Satz(r.ReadInt32(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), Floats(r)));
        }
        for (var i = r.ReadInt32(); i > 0; i--)
        {
            d.SatzGruen.Add(r.ReadBoolean());
        }
        for (var i = r.ReadInt32(); i > 0; i--)
        {
            d.Kacheln.Add(new Stadtdaten.Kachel(r.ReadInt32(), r.ReadInt32(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle(),
                r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadInt32(), r.ReadInt32(), r.ReadInt32(), r.ReadInt32(), Ints(r), Ints(r)));
        }
        for (var i = r.ReadInt32(); i > 0; i--)
        {
            d.Lampen.Add((r.ReadSingle(), r.ReadSingle(), r.ReadSingle()));
        }
        if (r.ReadBoolean())
        {
            d.LichtRg = r.ReadBytes(r.ReadInt32());
        }
        d.LichtBreite = r.ReadInt32();
        d.LichtHoehe = r.ReadInt32();
        d.LichtX = r.ReadSingle();
        d.LichtZ = r.ReadSingle();
        d.LichtZelle = r.ReadSingle();
        for (var i = r.ReadInt32(); i > 0; i--)
        {
            d.Tageslicht.Add(Floats(r));
        }
        return d;
    }
}
