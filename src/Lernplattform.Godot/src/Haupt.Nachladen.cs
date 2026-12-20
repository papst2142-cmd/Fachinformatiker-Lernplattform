using System.Collections.Concurrent;
using System.Diagnostics;
using System.Globalization;
using Godot;
using Lernplattform.Core.Stadtbau;
using Lernplattform.GodotEngine;

namespace Lernplattform.GodotSpiel;

/// <summary>
/// GU-15 Schritt 3/4 (Nachladen, Weisungen GU-17/GU-23/GU-24): die Stadt kommt in zwei Teilen. Vor "Stadt gerechnet" die Grundlage
/// (<see cref="StadtRechnen.Vorbereiten"/>) und die Stadtteile im Ring <c>Ladeplan.Vor</c> um den Start (parallel); die uebrigen
/// Stadtteile schneidet danach ein Hintergrund-Strang (zwei Kerne bleiben frei), immer der zur Figur naechste zuerst. Fertige
/// Stadtteile setzt das Bild je Bild ein (<see cref="NachladenSchritt"/>), gebaut werden sie erst nahe der Figur
/// (<c>StadtBild.KachelnNachladen</c>). Sind alle da: Pruefzeilen und Zwischenspeicher im Hintergrund wie bis Schritt 2.
/// Ergebnis bitgleich mit dem Bau der ganzen Stadt (Probe <c>--stadtteile-pruefen</c>).
/// </summary>
public partial class Haupt
{
    private Nachladen? _nachArbeit;
    private readonly ConcurrentQueue<Nachladen.Teil> _nachFertig = new();
    private TaskCompletionSource? _nachHintergrund;
    private (string? Speicher, string Schluessel, string[] Behalten) _nachSpeicher;
    private volatile float _nachOrtX, _nachOrtZ;
    private int _nachVergeben = -1;
    private bool[] _nachGenommen = [];
    private readonly object _nachSperre = new();
    private double _nachHoechstMs, _nachSummeMs;
    private int _nachZahl;
    private bool _pruefsummenOffen;

    /// <summary>S 0.83.0 (Lauf 1681, Start-Test aus dem Export "Kamera: keine Zeile"): die Kamera-Fahrt der Pruefung im Hintergrund;
    /// <c>--ende-nach</c> wartet auf sie wie auf die Pruefzeilen (sonst endete die zweite Runde, bevor ihre Zeile geschrieben war).</summary>
    private Task? _kameraHang;

    /// <summary>GU-15 Schritt 5 (zweiter Start): Grundlage gelesen; die Stadtteile im Ring Vor um den Start jetzt aus ihren Dateien,
    /// den Rest im Hintergrund (gleiche Reihenfolge wie beim Schneiden).</summary>
    private void NachladenAusSpeicher(Stadtdaten d, string speicher, string schluessel)
    {
        var arbeit = Nachladen.AusSpeicher(d, k => StadtSpeicher.TeilLesen(speicher, schluessel, k));
        _nachAusSpeicher = true;
        NachladenBeginnen(d, arbeit, null, schluessel, [], alles: false);
    }

    private bool _nachAusSpeicher;

    /// <summary>Im Rechen-Strang (Laden): Stadtteile um den Start schneiden, den Rest dem Hintergrund geben (mit <paramref name="alles"/> alles vorab).</summary>
    private void NachladenBeginnen(Stadtdaten d, Nachladen arbeit, string? speicher, string schluessel, string[] behalten, bool alles)
    {
        var uhr = Stopwatch.StartNew();
        _nachSpeicher = (speicher, schluessel, behalten);
        _nachHintergrund = new TaskCompletionSource();
        // --ende-nach und das Testkarten-Ende warten auf Pruefzeilen und Zwischenspeicher (also auch auf alle Stadtteile)
        _pruefzeilen = _nachHintergrund.Task;
        _nachGenommen = new bool[arbeit.Anzahl];
        _nachTeilMs = new double[arbeit.Anzahl];
        _nachLangsam = Arg("--nachladen-gegenprobe-langsam");
        var vorab = Enumerable.Range(0, arbeit.Anzahl)
            .Where(k => alles || d.Kacheln[k].Abstand(d.StartX, d.StartZ) <= Ladeplan.Vor).ToArray();
        var teile = new Nachladen.Teil[vorab.Length];
        Parallel.For(0, vorab.Length, i => teile[i] = arbeit.Schneiden(vorab[i]));
        foreach (var t in teile)
        {
            arbeit.Einsetzen(t);
            _nachGenommen[t.Kachel] = true;
            Merken(t.Ms);
            _nachTeilMs[t.Kachel] = t.Ms;
        }
        if (!_nachAusSpeicher)
        {
            d.SchereMs += uhr.ElapsedMilliseconds;
        }
        GD.Print(string.Create(CultureInfo.InvariantCulture,
            $"NACHLADEN vor dem Start: {vorab.Length} von {arbeit.Anzahl} Stadtteilen in {uhr.ElapsedMilliseconds} ms (Ring {Ladeplan.Vor} um den Start){(alles ? ", alle vorab" : "")}{(_nachAusSpeicher ? ", aus dem Zwischenspeicher" : "")}"));
        // GU-23 F3: Art der Speicherbereinigung ins Protokoll (der Start-Test aus dem Export verlangt "Server")
        GD.Print($"NACHLADEN Speicherbereinigung: {(System.Runtime.GCSettings.IsServerGC ? "Server" : "Arbeitsplatz")}");
        _nachArbeit = arbeit;
        _nachOrtX = d.StartX;
        _nachOrtZ = d.StartZ;
        if (arbeit.AlleDa)
        {
            Abschliessen(d, arbeit);
            return;
        }
        // GU-23 F3 (kein Bild ueber 400 ms auch kalt): die Hintergrund-Straenge belegen viel Speicher; eine blockierende
        // Speicherbereinigung der Generation 2 hielt das Bild bis 494 ms an (lokal gemessen, Testkarte kalt). Bis Pruefzeilen und
        // Zwischenspeicher fertig sind, nur noch Bereinigung im Hintergrund (SustainedLowLatency), danach wie vorher.
        // Gegenprobe --nachladen-gc-alt (ohne den Schalter).
        if (!Arg("--nachladen-gc-alt"))
        {
            var vorher = System.Runtime.GCSettings.LatencyMode;
            System.Runtime.GCSettings.LatencyMode = System.Runtime.GCLatencyMode.SustainedLowLatency;
            _nachHintergrund.Task.ContinueWith(_ => System.Runtime.GCSettings.LatencyMode = vorher, TaskScheduler.Default);
        }
        // Hintergrund: so viele Straenge, dass zwei Kerne frei bleiben (mindestens einer; in der Gegenprobe genau einer)
        var straenge = _nachLangsam ? 1 : Math.Max(1, System.Environment.ProcessorCount - 2);
        for (var s = 0; s < straenge; s++)
        {
            NiedrigStarten("Nachladen", () => HintergrundStrang(d, arbeit));
        }
    }

    /// <summary>Je Stadtteil: Schneiden bzw. Lesen aus dem Zwischenspeicher (ms), fuer den Messpunkt "Kachel bauen".</summary>
    private double[] _nachTeilMs = [];
    private bool _nachLangsam;

    // A 1.66.0 (GU-25, Testkarte kalt Mitte 101,6/102,3 ms in den Laeufen 94/97): die Pruefzeilen rechnen im Hintergrund lange
    // (Testkarte lokal 95 s, davon Wege-Stoss 80 s) und liefen auf einem Strang mit gewoehnlichem Vorrang. Unter Linux und Android
    // wirkt ThreadPriority in .NET nicht; jeder Strang hier bekommt darum selbst den geringsten Vorrang des Systems (nice 19), so
    // dass Bild- und Zeichen-Straenge zuerst rechnen. Lokal gemessen (Testkarte kalt, Bild Mitte): mit Pruefzeilen 61-64 ms,
    // ohne Pruefzeilen 53 ms. Gegenprobe --hintergrund-normal (wie vorher). Nie fuer Straenge des Thread-Pools (bliebe haengen).
    private static int _niedrigZahl;
    private static bool HintergrundNormal => Arg("--hintergrund-normal");

    [System.Runtime.InteropServices.DllImport("libc", EntryPoint = "setpriority", SetLastError = true)]
    private static extern int SetPriority(int welche, int wer, int vorrang);

    [System.Runtime.InteropServices.DllImport("libc", EntryPoint = "gettid")]
    private static extern int GetTid();

    /// <summary>Eigener Hintergrund-Strang mit geringstem Vorrang (Linux/Android nice 19, sonst ThreadPriority.Lowest).</summary>
    private static void NiedrigStarten(string name, Action arbeit)
    {
        var strang = new System.Threading.Thread(() =>
        {
            if (!HintergrundNormal && (OperatingSystem.IsLinux() || OperatingSystem.IsAndroid()))
            {
                try
                {
                    // PRIO_PROCESS (0) mit der Kennung des Strangs setzt unter Linux nur diesen Strang
                    if (SetPriority(0, GetTid(), 19) == 0)
                    {
                        Interlocked.Increment(ref _niedrigZahl);
                    }
                }
                catch (Exception f) when (f is DllNotFoundException or EntryPointNotFoundException)
                {
                    GD.Print("NACHLADEN Vorrang nicht gesenkt: " + f.GetType().Name);
                }
            }
            arbeit();
        })
        { IsBackground = true, Name = name, Priority = HintergrundNormal ? System.Threading.ThreadPriority.BelowNormal : System.Threading.ThreadPriority.Lowest };
        strang.Start();
    }

    private void Merken(double ms)
    {
        lock (_nachSperre)
        {
            _nachHoechstMs = Math.Max(_nachHoechstMs, ms);
            _nachSummeMs += ms;
            _nachZahl++;
        }
    }

    /// <summary>Nimmt immer den noch freien Stadtteil, der der Figur am naechsten ist.</summary>
    private void HintergrundStrang(Stadtdaten d, Nachladen arbeit)
    {
        try
        {
            while (true)
            {
                int k = -1;
                lock (_nachSperre)
                {
                    float best = float.MaxValue;
                    for (var i = 0; i < _nachGenommen.Length; i++)
                    {
                        if (_nachGenommen[i])
                        {
                            continue;
                        }
                        var a = d.Kacheln[i].Abstand(_nachOrtX, _nachOrtZ);
                        if (a < best)
                        {
                            (best, k) = (a, i);
                        }
                    }
                    if (k < 0)
                    {
                        return;
                    }
                    _nachGenommen[k] = true;
                }
                // Gegenprobe der Loch-Pruefung (GU-23 F3): Hintergrund kuenstlich langsam, dann muss die Testkarte ein Loch finden
                if (_nachLangsam)
                {
                    System.Threading.Thread.Sleep(1000);
                }
                var t = arbeit.Schneiden(k);
                Merken(t.Ms);
                _nachTeilMs[k] = t.Ms;
                _nachFertig.Enqueue(t);
            }
        }
        catch (Exception f)
        {
            GD.PrintErr("STADT_FEHLER Nachladen: " + f);
            // kaputter Zwischenspeicher: beim naechsten Start neu rechnen
            if (_nachAusSpeicher && _stadtEingaben is { } e && e.Speicher is { } sp)
            {
                try { File.Delete(StadtSpeicher.Datei(sp, e.Grund)); } catch (IOException) { }
            }
            Fehler.Melden("Stadt nachladen: " + f);
            _nachHintergrund?.TrySetException(f);
        }
    }

    /// <summary>Je Bild (Hauptstrang): fertige Stadtteile einsetzen; sind alle da, Pruefzeilen und Zwischenspeicher starten.</summary>
    private void NachladenSchritt()
    {
        if (_nachArbeit is not { } arbeit || _d is null)
        {
            return;
        }
        _nachOrtX = _ort.X;
        _nachOrtZ = _ort.Z;
        if (arbeit.AlleDa)
        {
            return;
        }
        while (_nachFertig.TryDequeue(out var t))
        {
            arbeit.Einsetzen(t);
            if (_teilDa is { } da)
            {
                da[t.Kachel] = true;
            }
        }
        if (arbeit.AlleDa)
        {
            GD.Print(string.Create(CultureInfo.InvariantCulture,
                $"NACHLADEN alle {arbeit.Anzahl} Stadtteile geschnitten: je Stadtteil hoechstens {_nachHoechstMs:0} ms, Mitte {(_nachZahl > 0 ? _nachSummeMs / _nachZahl : 0):0} ms"));
            _teilDa = null;
            PruefsummenSchreiben(_d);
            var d = _d;
            NiedrigStarten("Pruefzeilen", () => Abschliessen(d, arbeit));
        }
    }

    /// <summary>Wie bis GU-15 Schritt 2 nach dem Rechnen: Pruefzeilen im Hintergrund, danach Zwischenspeicher.</summary>
    private void Abschliessen(Stadtdaten d, Nachladen arbeit)
    {
        try
        {
            if (_nachAusSpeicher)
            {
                // zweiter Start: Pruefzeilen stehen in der Grundlage, nichts zu schreiben
                _nachHintergrund?.TrySetResult();
                return;
            }
            Action? pruefzeilen = null;
            arbeit.Abschliessen(GD.Print, a => pruefzeilen = a);
            if (Arg("--stadtteile-pruefen"))
            {
                d.Teilbau = arbeit.TeilbauPruefen();
                GD.Print("Teilbau: " + d.Teilbau);
            }
            var u = Stopwatch.StartNew();
            _pruefzeilenAktiv = pruefzeilen is not null;
            pruefzeilen?.Invoke();
            _pruefzeilenAktiv = false;
            GD.Print(string.Create(CultureInfo.InvariantCulture, $"Pruefzeilen im Hintergrund fertig in {u.ElapsedMilliseconds} ms, Straenge mit geringstem Vorrang {Volatile.Read(ref _niedrigZahl)}"));
            // GU-23 (F2 = a, Beleg): mit --pruefzeilen-dauernd rechnen die Pruefzeilen danach immer wieder, bis die Runde endet, damit
            // sie sicher waehrend des Gehens laufen (Runde "pruefzeilen" im Start-Test: Gehen-Grenzen muessen trotzdem halten)
            if (pruefzeilen is not null && Arg("--pruefzeilen-dauernd"))
            {
                NiedrigStarten("Pruefzeilen dauernd", () =>
                {
                    while (!Volatile.Read(ref _smFertig))
                    {
                        _pruefzeilenAktiv = true;
                        pruefzeilen();
                        Interlocked.Increment(ref _pruefzeilenLaeufe);
                    }
                    _pruefzeilenAktiv = false;
                });
            }
            var (speicher, schluessel, behalten) = _nachSpeicher;
            if (speicher is not null)
            {
                try
                {
                    StadtSpeicher.SchreibenJeStadtteil(speicher, schluessel, d, behalten);
                    GD.Print("Stadt im Zwischenspeicher abgelegt: " + StadtSpeicher.Datei(speicher, schluessel));
                }
                catch (Exception f) when (f is IOException or UnauthorizedAccessException)
                {
                    GD.PrintErr("STADT_SPEICHER_FEHLER " + f.Message);
                }
            }
            _nachHintergrund?.TrySetResult();
        }
        catch (Exception f)
        {
            GD.PrintErr("STADT_FEHLER Abschliessen: " + f);
            _nachHintergrund?.TrySetException(f);
        }
    }

    /// <summary>--pruefsummen: Pruefsummen aller Netze, sobald alle Stadtteile da sind (beim Lesen aus dem Speicher sofort).</summary>
    private void PruefsummenSchreiben(Stadtdaten d)
    {
        var pi = Array.IndexOf(AlleArgs(), "--pruefsummen");
        if (pi < 0 || pi + 1 >= AlleArgs().Length)
        {
            return;
        }
        if (_nachArbeit is { AlleDa: false })
        {
            _pruefsummenOffen = true;
            return;
        }
        File.WriteAllText(AlleArgs()[pi + 1], StadtRechnen.Pruefsummen(d));
        GD.Print("PRUEFSUMMEN geschrieben " + AlleArgs()[pi + 1]);
        _pruefsummenOffen = false;
        // P12-1043 H3: im Hintergrund die Kamera-Fahrt (rechnet einige Sekunden; der Waechter der Grafikmessung sieht sonst einen Haenger)
        _kameraHang = Task.Run(() => KameraHangPruefen(d));
    }

    /// <summary>StadtBild: freigegebene Hausnetze aus der Durchsicht nehmen (beim naechsten Bau setzt die Durchsicht sie neu).</summary>
    private protected override void KachelFreigegeben(List<int> netze)
    {
        foreach (var nr in netze)
        {
            foreach (var key in _durchVorher.Keys.Where(x => x.Netz == nr).ToList())
            {
                _durchVorher.Remove(key);
            }
        }
        if (netze.Count > 0)
        {
            _durchGesetzt.Clear();
        }
    }
}
