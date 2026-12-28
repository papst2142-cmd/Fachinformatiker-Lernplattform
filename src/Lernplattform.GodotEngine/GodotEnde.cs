using Godot;

namespace Lernplattform.GodotEngine;

/// <summary>
/// A 1.67.7 (Weisung GU-45bh, Meldung GU-90): die eine Stelle, an der Spiel und Werkzeug Godot beenden. Godot 4.8 bleibt beim Beenden
/// sonst ewig haengen, wenn noch Auftraege niedrigen Vorrangs in der Schlange der Hilfsarbeiter stehen (unter Vulkan uebersetzt die
/// Grafik kurz nach dem Start ihre Pipelines so): <c>WorkerThreadPool::exit_languages_threads()</c> wartet, bis jeder Hilfsarbeiter
/// "untaetig" meldet, das meldet er nur bei leeren Schlangen, und schlafende Arbeiter werden danach nie mehr geweckt (Fenster bleibt
/// sichtbar, Prozess bleibt; im Container 12 von 12 Laeufen beim Schliessen nach 10 s). Darum vor dem Beenden: nichts mehr zeichnen
/// (sonst kommen im letzten Bild neue Auftraege dazu), einen eigenen leeren Auftrag niedrigen Vorrangs hinten anstellen und auf ihn
/// warten. Die Schlange niedrigen Vorrangs laeuft der Reihe nach, also sind danach alle frueheren Auftraege durch.
/// Alle Stellen, die Godot beenden, rufen <see cref="Beenden"/> (Gegenliste <c>GodotEndeTests</c>); das Fenster-X laeuft mit
/// <c>AutoAcceptQuit = false</c> ueber die Benachrichtigung <c>NotificationWMCloseRequest</c> ebenfalls hierher.
/// </summary>
public static class GodotEnde
{
    /// <summary>Schalter nur fuer die Gegenprobe der Ende-Probe (Job godot_spiel): ohne Leeren, Godot haengt dann wie vorher.</summary>
    public const string OhneLeerenSchalter = "--ende-ohne-leeren";

    /// <summary>Schalter nur fuer die Gegenprobe der Last-Probe (GU-45bk 2a): ohne .NET-Aufraeumen vor dem Beenden, sonst wie GodotEnde.</summary>
    public const string OhneAufraeumenSchalter = "--ende-ohne-aufraeumen";

    /// <summary>Schalter nur fuer die Gegenprobe der Leck-Pruefung im Start-Test (Weisung GU-45bl 2a, <c>starttest.sh --leck-gegenprobe</c>):
    /// laesst beim Beenden absichtlich einen Knoten liegen, Godot meldet dann "1 ObjectDB instance was leaked at exit" auf stderr.</summary>
    public const string LeckProbeSchalter = "--ende-leck-probe";

    // haelt den absichtlich liegen gelassenen Knoten der Leck-Gegenprobe fest (nie im normalen Spiel)
    private static Node? _leckProbe;

    /// <summary>Schalter nur fuer die Ende-Probe (Weisung GU-45bj 2a): Stand der Schlange messen und melden (<see cref="SchlangenStand"/>),
    /// damit die Probe das X erst bei voller Schlange sendet und die Gegenprobe nur zaehlt, wenn sie beim X voll war.</summary>
    public const string SchlangeMessenSchalter = "--schlange-messen";

    /// <summary>Schalter nur fuer die Gegenprobe "Schliessen waehrend des Ladens" (Weisung GU-45cp, AR-24): ohne Ruhe-Schranke, nur das
    /// eine Leeren wie bis A 1.67.10. Mit <see cref="EndeBlocker.LadeSchalter"/> haengt Godot dann beim Beenden.</summary>
    public const string OhneRuheSchalter = "--ende-ohne-ruhe";

    /// <summary>Schalter nur fuer die Gegenprobe "Bild nach dem Ende" (Weisung GU-45cq, Ursache 2 von AR-24): ohne eigenen Abbau der Szene
    /// und ohne Warten auf ein Bild ohne Zeichnen, beendet im selben Bild wie bis A 1.67.10. Mit <see cref="EndeBlocker.ZeichenSchalter"/>
    /// haengt Godot dann beim Beenden.</summary>
    public const string OhneAbbauSchalter = "--ende-ohne-abbau";

    /// <summary>
    /// Meldung GU-93: laeuft auf jedem Weg zum Ende einmal, nachdem <see cref="Beenden"/> allen Tonspielern ihren Ton weggenommen hat und
    /// bevor es wartet, bis Godot die Toene losgelassen hat. Wer eigene Verweise auf Godot-Toene haelt (das Spiel: Generator und Wiedergabe
    /// seiner Tonausgabe), gibt sie hier frei; sonst wartet das Ende vergeblich, und Godot meldet beim Beenden "ObjectDB instances leaked".
    /// </summary>
    public static event Action? VorDemEnde;

    private static bool _laeuft;
    // Weisung GU-45cq: Zahl der Bilder, die Godot seit Beenden gezeichnet hat (Signal frame_pre_draw), und ob Quit schon gerufen ist
    private static int _bilder;
    private static bool _quitGerufen;
    private static bool _zeichenBlocker;
    private static int _zeichenOffen;
    // nur fuer den Lade-Blocker der Ende-Probe: gesetzt, sobald das erste Leeren durch ist
    private static readonly ManualResetEventSlim ErstesLeerenFertig = new(false);
    private static SchlangenStand? _schlange;
    private static readonly System.Diagnostics.Stopwatch SchlangeUhr = new();
    private static long _schlangeErledigtTicks = -1;
    private static bool _schlangeOhneHalten;
    private static int _halteOffen;
    private static bool _halteGemeldet;

    /// <summary>
    /// Nur mit <see cref="SchlangeMessenSchalter"/>: je Bild genau einen eigenen leeren Auftrag niedrigen Vorrangs anstehen lassen und
    /// beim Wechsel <c>SCHLANGE voll|leer wartet_ms=...</c> ausgeben. Ohne Schalter tut es nichts. Einmal beim Start aufrufen.
    /// </summary>
    public static void SchlangeMessenFallsVerlangt(SceneTree baum)
    {
        if (_schlange is not null || Array.IndexOf(OS.GetCmdlineUserArgs(), SchlangeMessenSchalter) < 0)
        {
            return;
        }
        _schlange = new SchlangenStand();
        _schlangeOhneHalten = Array.IndexOf(OS.GetCmdlineUserArgs(), SchlangeHalten.OhneSchalter) >= 0;
        SchlangeUhr.Start();
        baum.ProcessFrame += SchlangeBild;
        GD.Print("SCHLANGE messen ab_ms=" + VollGrenze());
    }

    private static string VollGrenze() => SchlangenStand.VollAbMs.ToString(System.Globalization.CultureInfo.InvariantCulture);

    private static double SchlangeJetztMs() => SchlangeUhr.Elapsed.TotalMilliseconds;

    private static void SchlangeBild()
    {
        if (_schlange is null || _laeuft)
        {
            return;
        }
        var t = Interlocked.Read(ref _schlangeErledigtTicks);
        double? erledigt = t >= 0 ? t * 1000.0 / System.Diagnostics.Stopwatch.Frequency : null;
        var zeile = _schlange.Bild(SchlangeJetztMs(), erledigt);
        if (zeile is not null)
        {
            GD.Print(zeile);
        }
        // GU-45cj (SL 647): ab dem ersten "voll" die Schlange bis zum X selbst belegt halten (SchlangeHalten)
        if (SchlangeHalten.Anstellen(true, _schlangeOhneHalten, _schlange.Voll, Volatile.Read(ref _halteOffen) != 0, _laeuft))
        {
            if (Interlocked.Exchange(ref _halteOffen, 1) == 0 && !_halteGemeldet)
            {
                _halteGemeldet = true;
                GD.Print("SCHLANGE halten ms=" + SchlangeHalten.HalteMs.ToString(System.Globalization.CultureInfo.InvariantCulture));
            }
            HalteAuftrag();
        }
        if (!_schlange.Offen)
        {
            Interlocked.Exchange(ref _schlangeErledigtTicks, -1);
            _schlange.Angestellt(SchlangeJetztMs());
            WorkerThreadPool.AddTask(Callable.From(() => Interlocked.Exchange(ref _schlangeErledigtTicks, SchlangeUhr.ElapsedTicks)),
                highPriority: false, description: "GodotEnde Schlange messen");
        }
    }

    /// <summary>
    /// GU-45cq (Wackelfehler der Haltprobe, lokal 28.12.: Bilder bis 463 ms lang, Halte-Auftrag 300 ms, dazwischen war die Schlange leer):
    /// der Halte-Auftrag stellt seinen Nachfolger selbst an, bevor er endet, bis das Ende laeuft; so bleibt die Schlange ohne Luecke belegt,
    /// egal wie lang ein Bild dauert. Nur mit <see cref="SchlangeMessenSchalter"/>.
    /// </summary>
    private static void HalteAuftrag() =>
        WorkerThreadPool.AddTask(Callable.From(() =>
        {
            Thread.Sleep(SchlangeHalten.HalteMs);
            if (Volatile.Read(ref _laeuft))
            {
                Interlocked.Exchange(ref _halteOffen, 0);
            }
            else
            {
                HalteAuftrag();
            }
        }), highPriority: false, description: "GodotEnde Schlange halten");

    /// <summary>
    /// Haelt Zeichnen und Verarbeitung an und beendet Godot mit <paramref name="code"/> im naechsten Bild, nachdem die Schlange der
    /// Hilfsarbeiter geleert ist (ausser mit <see cref="OhneLeerenSchalter"/>). Zweiter Aufruf (zweites Fenster-X) tut nichts.
    /// Warum erst im naechsten Bild (Ende-Probe 25.12., 2 von 16 Laeufen mit warmem Shader-Vorrat hingen trotz Leeren): der Rest des
    /// laufenden Bildes (Vorwaermen, _Process anderer Knoten) stellt nach dem Leeren neue Pipeline-Auftraege an; Godot beendet erst am
    /// Ende des Bildes. Mit angehaltener Verarbeitung kommt im naechsten Bild nichts mehr dazu, dort wird geleert und beendet.
    /// </summary>
    public static void Beenden(SceneTree baum, int code = 0)
    {
        if (_laeuft)
        {
            return;
        }
        _laeuft = true;
        if (_schlange is not null)
        {
            // Meldung GU-122: ein schon gelaufener eigener Auftrag zaehlt mit seiner echten Wartezeit, nicht mit der Dauer des Bildes
            var t = Interlocked.Read(ref _schlangeErledigtTicks);
            double? erledigt = t >= 0 ? t * 1000.0 / System.Diagnostics.Stopwatch.Frequency : null;
            GD.Print("GODOTENDE " + _schlange.Ende(SchlangeJetztMs(), erledigt));
        }
        var argumente = OS.GetCmdlineUserArgs();
        if (EndeBlocker.Verlangt(argumente))
        {
            // nur Ende-Probe (GU-45bk 1a): Godots Haenger-Bedingung fest herstellen, ein Auftrag belegt den Platz, einer wartet dahinter
            GD.Print("GODOTENDE blocker ms=" + EndeBlocker.SchlafMs.ToString(System.Globalization.CultureInfo.InvariantCulture));
            WorkerThreadPool.AddTask(Callable.From(() => Thread.Sleep(EndeBlocker.SchlafMs)), highPriority: false, description: "GodotEnde Blocker");
            WorkerThreadPool.AddTask(Callable.From(() => { }), highPriority: false, description: "GodotEnde Blocker wartet");
        }
        if (EndeBlocker.LadeVerlangt(argumente))
        {
            // nur Ende-Probe (GU-45cp): wie ein Laden kurz nach dem Start; ein laufender Auftrag hohen Vorrangs stellt erst NACH dem
            // ersten Leeren neue Auftraege niedrigen Vorrangs an (so die Pipeline-Auftraege der Grafik), fest auf jedem Rechner
            GD.Print("GODOTENDE lade_blocker");
            WorkerThreadPool.AddTask(Callable.From(() =>
            {
                ErstesLeerenFertig.Wait();
                WorkerThreadPool.AddTask(Callable.From(() => Thread.Sleep(EndeBlocker.SchlafMs)), highPriority: false, description: "GodotEnde Lade-Blocker");
                WorkerThreadPool.AddTask(Callable.From(() => { }), highPriority: false, description: "GodotEnde Lade-Blocker wartet");
            }), highPriority: true, description: "GodotEnde Lade-Auftrag");
        }
        if (EndeBlocker.ZeichenVerlangt(argumente))
        {
            // nur Ende-Probe (GU-45cq): jedes gezeichnete Bild stellt Auftraege an (siehe Gezeichnet), Speicher frei nach dem Ton (Bild)
            _zeichenBlocker = true;
            GD.Print("GODOTENDE zeichen_blocker");
        }
        // Weisung GU-45cq: jedes Bild zaehlen, das Godot nach dem X noch zeichnet; eines nach Quit wird gemeldet (Ende-Probe: nie)
        RenderingServer.FramePreDraw += Gezeichnet;
        var ohneLeeren = Array.IndexOf(argumente, OhneLeerenSchalter) >= 0;
        if (ohneLeeren)
        {
            GD.Print($"GODOTENDE ohne_leeren code={code}");
            QuitRufen(baum, code);
            return;
        }
        var uhr = System.Diagnostics.Stopwatch.StartNew();
        RenderingServer.RenderLoopEnabled = false;
        baum.Root.ProcessMode = Node.ProcessModeEnum.Disabled;
        var toene = TonWegnehmen(baum);
        VorDemEnde?.Invoke();
        var ton = new TonWarten(LetzteMischung());
        void NaechstesBild() => baum.Connect(SceneTree.SignalName.ProcessFrame, Callable.From(Bild), (uint)GodotObject.ConnectFlags.OneShot);
        void Bild()
        {
            // Meldung GU-93: erst beenden, wenn der Tonfaden die weggenommenen Toene ausgeblendet hat (zwei Mischungen); dann loest Godot
            // sie aus seiner Liste und gibt sie beim Abbau vor seiner Zaehlung frei. Sofort beendet blieben sie in 4 von 10 Laeufen liegen.
            if (ton.Weiter(toene.Count(GodotObject.IsInstanceIdValid), LetzteMischung(), AudioServer.GetTimeSinceLastMix()))
            {
                NaechstesBild();
                return;
            }
            GD.Print($"GODOTENDE ton toene={toene.Count} offen={toene.Count(GodotObject.IsInstanceIdValid)} mischungen={ton.Mischungen} ms={uhr.ElapsedMilliseconds}");
            if (_zeichenBlocker)
            {
                // nur Ende-Probe: wie ein Spiel, das in seinem letzten Bild Grafikspeicher freigegeben hat (Arkade neustart): an genau
                // dieser Stelle in beiden Wegen, danach zeichnet Godot noch Bilder, auch mit abgeschalteter Zeichenschleife
                RenderingServer.FreeRid(RenderingServer.Texture2DCreate(Image.CreateEmpty(4, 4, false, Image.Format.Rgba8)));
            }
            if (Array.IndexOf(OS.GetCmdlineUserArgs(), OhneAbbauSchalter) >= 0)
            {
                // Gegenprobe: Stand bis A 1.67.10, im selben Bild leeren und beenden
                GD.Print("GODOTENDE ohne_abbau");
                LeerenUndBeenden();
                return;
            }
            // Weisung GU-45cq (Ursache 2 von AR-24): Godot zeichnet trotz RenderLoopEnabled=false weiter, solange die Grafik frei gewordenen
            // Speicher abraeumen muss (Main::iteration, has_pending_resources_for_processing: nach jedem free_rid so viele Bilder, wie die
            // Grafik Bilder im Flug hat). Ein solches Bild nach dem Leeren stellt neue Pipeline-Auftraege niedrigen Vorrangs an, und Godot
            // wartet beim Beenden ewig. Darum zuerst die Szene selbst abbauen (dann zeichnet ein solches Bild nichts mehr, das neue
            // Pipelines braucht, und der Abbau gibt seinen Speicher noch vor dem Warten frei), .NET aufraeumen, und erst in einem Bild
            // leeren und beenden, vor dem Godot nichts mehr gezeichnet hat.
            var knoten = Abbauen(baum);
            NetAufraeumen();
            GD.Print($"GODOTENDE abbau knoten={knoten} ms={uhr.ElapsedMilliseconds}");
            var bilderVorher = Volatile.Read(ref _bilder);
            void Still()
            {
                var jetzt = Volatile.Read(ref _bilder);
                if (jetzt != bilderVorher)
                {
                    // seit dem letzten Bild hat Godot gezeichnet: ein Bild weiter, bis eines ohne Zeichnen vergeht (ohne Frist, GU-41b)
                    bilderVorher = jetzt;
                    baum.Connect(SceneTree.SignalName.ProcessFrame, Callable.From(Still), (uint)GodotObject.ConnectFlags.OneShot);
                    return;
                }
                GD.Print($"GODOTENDE still bilder={jetzt} ms={uhr.ElapsedMilliseconds}");
                LeerenUndBeenden();
            }
            baum.Connect(SceneTree.SignalName.ProcessFrame, Callable.From(Still), (uint)GodotObject.ConnectFlags.OneShot);
        }
        void LeerenUndBeenden()
        {
            Leeren();
            ErstesLeerenFertig.Set();
            if (Array.IndexOf(OS.GetCmdlineUserArgs(), OhneRuheSchalter) >= 0)
            {
                GD.Print("GODOTENDE ohne_ruhe");
            }
            else
            {
                var arbeiter = Ruhe();
                Leeren();
                GD.Print($"GODOTENDE ruhe arbeiter={arbeiter} ms={uhr.ElapsedMilliseconds}");
            }
            GD.Print($"GODOTENDE geleert ms={uhr.ElapsedMilliseconds} code={code}");
            if (Array.IndexOf(OS.GetCmdlineUserArgs(), OhneAbbauSchalter) >= 0)
            {
                NetAufraeumen();
            }
            LeckProbeFallsVerlangt();
            QuitRufen(baum, code);
        }
        NaechstesBild();
    }

    private static void QuitRufen(SceneTree baum, int code)
    {
        _quitGerufen = true;
        baum.Quit(code);
    }

    // Weisung GU-45cq: frame_pre_draw kommt im Hauptfaden vor jedem Bild, das Godot zeichnet
    private static void Gezeichnet()
    {
        Interlocked.Increment(ref _bilder);
        if (_zeichenBlocker && Interlocked.Exchange(ref _zeichenOffen, 1) == 0)
        {
            // nur Ende-Probe: wie die Pipeline-Auftraege, die ein gezeichnetes Bild anstellt (fest auf jedem Rechner); ein Paar zur Zeit
            WorkerThreadPool.AddTask(Callable.From(() => Thread.Sleep(EndeBlocker.SchlafMs)), highPriority: false, description: "GodotEnde Zeichen-Blocker");
            WorkerThreadPool.AddTask(Callable.From(() => Interlocked.Exchange(ref _zeichenOffen, 0)), highPriority: false, description: "GodotEnde Zeichen-Blocker wartet");
        }
        if (_quitGerufen)
        {
            GD.Print("GODOTENDE bild_nach_quit");
        }
    }

    /// <summary>
    /// Weisung GU-45cq: baut die Szene selbst ab (jeden Knoten unter der Wurzel, mit allen Kindern), wie Godot es nach Quit taete; die
    /// Knoten bekommen dabei wie sonst ihr _ExitTree. Gibt die Zahl der abgebauten Knoten zurueck.
    /// </summary>
    private static int Abbauen(SceneTree baum)
    {
        var zahl = 0;
        foreach (var kind in baum.Root.GetChildren())
        {
            if (GodotObject.IsInstanceValid(kind))
            {
                zahl += 1 + kind.FindChildren("*", "", true, false).Count;
                kind.Free();
            }
        }
        return zahl;
    }

    private static double LetzteMischung() => (Time.GetTicksUsec() / 1e6) - AudioServer.GetTimeSinceLastMix();

    /// <summary>
    /// Meldung GU-93 (Grundgedanke wie <c>ArkadeEnde</c> 58df9bd): nimmt jedem Tonspieler seinen Ton weg (das haelt ihn an) und merkt sich die Toene.
    /// Godot gibt einen Ton erst nach mehreren Mischungen frei (der Tonfaden blendet aus, aufgeraeumt wird in einem Bild, in dem er nicht
    /// mischt). Beendet Godot vorher, bleibt der Ton liegen ("2 ObjectDB instances were leaked at exit", im Spiel Generator und Wiedergabe);
    /// die Warnung kam auf stderr mitten in eine Messzeile des Start-Tests (Lauf 1766).
    /// </summary>
    private static List<ulong> TonWegnehmen(SceneTree baum)
    {
        var toene = new List<ulong>();
        foreach (var knoten in baum.Root.FindChildren("*", "", true, false))
        {
            var ton = knoten switch
            {
                AudioStreamPlayer p => Weg(p.Stream, () => p.Stream = null),
                AudioStreamPlayer2D p => Weg(p.Stream, () => p.Stream = null),
                AudioStreamPlayer3D p => Weg(p.Stream, () => p.Stream = null),
                _ => 0UL,
            };
            if (ton != 0)
            {
                toene.Add(ton);
            }
        }
        return toene;
    }

    // die .NET-Huelle des Tons sofort loslassen, sonst haelt sie ihn bis zum naechsten Aufraeumen fest
    private static ulong Weg(AudioStream? ton, Action wegnehmen)
    {
        if (ton is null)
        {
            return 0;
        }
        var id = ton.GetInstanceId();
        wegnehmen();
        ton.Dispose();
        return id;
    }

    /// <summary>
    /// A 1.67.7 (Weisung GU-45bk Frage 2a, wie <c>ArkadeEnde</c> 76a3f73): .NET raeumt seine weggeworfenen Godot-Dinge (jedes Eingabe-Ereignis
    /// ist eines) jetzt auf, solange Godot noch steht. Laeuft der Aufraeumer erst waehrend Godots Abbau, greift er in freigegebenen Speicher
    /// und das Programm stuerzt beim Beenden ab (Arkade unter Last 12 von 12, SL 641). Nicht im Weg ohne Leeren (Gegenprobe wie vorher).
    /// </summary>
    private static void NetAufraeumen()
    {
        if (Array.IndexOf(OS.GetCmdlineUserArgs(), OhneAufraeumenSchalter) >= 0)
        {
            GD.Print("GODOTENDE ohne_aufraeumen");
            return;
        }
        GC.Collect();
        GC.WaitForPendingFinalizers();
    }

    private static void LeckProbeFallsVerlangt()
    {
        if (Array.IndexOf(OS.GetCmdlineUserArgs(), LeckProbeSchalter) >= 0)
        {
            _leckProbe = new Node { Name = "GodotEndeLeckProbe" };
            GD.Print("GODOTENDE leck_probe");
        }
    }

    /// <summary>
    /// Weisung GU-45cp (AR-24, Haenger beim Schliessen kurz nach dem Start): das Leeren allein reicht nicht, wenn ein Auftrag noch LAEUFT,
    /// der danach neue Auftraege niedrigen Vorrangs anstellt (beim Laden: Pipeline-Auftraege, die das Speichern des Pipeline-Vorrats
    /// anstellen). Diese kommen nach dem Leeren in die Schlange, und Godot wartet beim Beenden ewig (Godot-Fehler, siehe oben).
    /// Darum eine Schranke: je Hilfsarbeiter ein Auftrag hohen Vorrangs, jeder wartet, bis alle laufen. Laufen alle gleichzeitig, hat jeder
    /// Hilfsarbeiter seinen frueheren Auftrag beendet; was diese noch angestellt haben, steht in der Schlange und wird vom zweiten Leeren
    /// abgewartet. Kein Zeitlimit, kein Wiederholen (GU-41b). Gibt die Zahl der Hilfsarbeiter zurueck.
    /// </summary>
    private static int Ruhe()
    {
        var n = ArbeiterZahl();
        if (n <= 0)
        {
            return 0;
        }
        using var alle = new CountdownEvent(n);
        var ids = new long[n];
        for (var i = 0; i < n; i++)
        {
            ids[i] = WorkerThreadPool.AddTask(Callable.From(() => { alle.Signal(); alle.Wait(); }), highPriority: true, description: "GodotEnde Ruhe");
        }
        foreach (var id in ids)
        {
            WorkerThreadPool.WaitForTaskCompletion(id);
        }
        return n;
    }

    /// <summary>So viele Hilfsarbeiter legt Godot an: Einstellung <c>threading/worker_pool/max_threads</c>, bei -1 die Zahl der Prozessoren
    /// (Godot 4.8 <c>WorkerThreadPool::init</c>, <c>OS::get_default_thread_pool_size</c>).</summary>
    private static int ArbeiterZahl()
    {
        var wert = ProjectSettings.GetSetting("threading/worker_pool/max_threads", -1).AsInt32();
        return wert < 0 ? OS.GetProcessorCount() : wert;
    }

    private static void Leeren()
    {
        var letzter = WorkerThreadPool.AddTask(Callable.From(() => { }), highPriority: false, description: "GodotEnde");
        WorkerThreadPool.WaitForTaskCompletion(letzter);
    }
}
