using Godot;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Spiel.Ton;
using Lernplattform.GodotEngine;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel;

/// <summary>
/// Umstieg Godot (Weisung GU-02, Luecke L3): Ton und Musik im Godot-Teil. Regeln wie in der App (<see cref="Spielton"/>): Schritte je
/// Boden, Tueren, Kasse und Melodien aus den Ereignissen des Spielkerns (<see cref="StadtSpiel.Ton"/>), Grundklang je Jahreszeit,
/// Fluss und Autos nach Naehe zur Bildmitte (nur draussen, Autos nur, solange Autos fahren und keine Festgestalten), Vogelrufe,
/// eigene Lieder aus dem Datenordner (<c>musik</c>; OGG/WAV selbst, MP3/FLAC ueber <see cref="Lernplattform.Spiel.SoundFlowLeser"/>). Regler aus einstellungen.json (Optionen der App, jede Sekunde neu gelesen).
/// Ausgegeben wird ueber einen <see cref="AudioStreamGenerator"/>, den ein eigener Faden aus dem <see cref="Mischer"/> fuellt (so reisst
/// der Ton auch bei langen Bildern, etwa beim Tausch der Stadt, nicht ab). Still mit <c>LERNPLATTFORM_TON=aus</c>, im Messlauf, in
/// der Bilderprobe und ohne Audiogeraet (nur gezaehlt, Probe <c>--tonprobe</c>).
/// </summary>
public partial class Haupt
{
    private Spielton? _ton;
    private StadtSpiel? _tonSpiel;
    private double _tonPflege;
    private bool _tonMinimiert;
    private readonly System.Diagnostics.Stopwatch _tonUhr = System.Diagnostics.Stopwatch.StartNew();

    /// <summary>Der Spielton (Proben); null bis die Stadt steht.</summary>
    internal Spielton? Ton => _ton;

    /// <summary>Je Bild (aus <see cref="SpielHakenTakt"/>): Ton anlegen, Ereignisse des Kerns anhaengen, Schleifen der Stadt.</summary>
    private void TonTakt()
    {
        if (_d is null || _vorwaermen >= 0)
        {
            return;
        }
        var jetzt = _tonUhr.Elapsed.TotalSeconds;
        if (_ton is null)
        {
            var still = _messlauf || BilderprobeAn || Arg("--ohne-ton");
            var schalter = still ? "aus" : System.Environment.GetEnvironmentVariable(Tonwahl.Schalter);
            // GU-11 Punkt 2: eigene Lieder als MP3/FLAC wie in der App (SoundFlow/miniaudio, nur Lesen, Godot spielt ab)
            Lernplattform.Spiel.SoundFlowLeser.OhneGeraetAnmelden();
            var lieder = Datenordner() is { } ordner ? new EigeneLieder(ordner) : null;
            _ton = new Spielton(() => new GodotTonausgabe(this), () => TonGodot.Lesen(Quelle.Lesen), lieder, schalter: schalter);
            _ton.Regler(TonEinstellungen.Lesen(EinstellungWerte()));
            _ton.Betreten(Jahreszeiten.Heute(), jetzt);
            var ton = _ton;
            GD.Print("TON " + ton.Zeile);
            ton.Bereit.ContinueWith(_ => GD.Print("TON geladen " + ton.GeladenMs.ToString("F0", System.Globalization.CultureInfo.InvariantCulture) + " ms"), TaskScheduler.Default);
        }
        var spiel = _kern?.Spiel;
        if (!ReferenceEquals(spiel, _tonSpiel))
        {
            if (_tonSpiel is not null)
            {
                _tonSpiel.Ton -= _ton.Anlass;
            }
            if (spiel is not null)
            {
                spiel.Ton += _ton.Anlass;
            }
            _tonSpiel = spiel;
        }
        var innen = spiel?.ImInnenraum == true;
        Stadtlage? lage = null;
        if (!innen && (spiel?.Szene ?? _bewegt?.Szene) is { } szene)
        {
            var mitte = spiel is not null ? new Vector3(spiel.FigurX, 0, spiel.FigurZ) : _kamZiel ?? Vector3.Zero;
            var autos = _verkehrAnsicht is { } v && v.Satz == FestVerkehr.Satz.Autos;
            lage = TonGodot.Stadt(szene, mitte.X, mitte.Z, _bewegt?.Verkehr, autos);
        }
        _ton.Takt(innen, lage, jetzt);
        if (jetzt - _tonPflege >= 1.0)
        {
            _tonPflege = jetzt;
            var minimiert = DisplayServer.WindowGetMode() == DisplayServer.WindowMode.Minimized;
            if (minimiert != _tonMinimiert)
            {
                _tonMinimiert = minimiert;
                _ton.Hintergrund(minimiert);
            }
            _ton.Regler(TonEinstellungen.Lesen(EinstellungWerte()));
            _ton.Pflege(jetzt);
        }
    }

    /// <summary>Android pausiert/zurueck (aus <see cref="_Notification"/>).</summary>
    private void TonHintergrund(bool an) => _ton?.Hintergrund(an);

    /// <summary>Ende des Godot-Teils: Ausgabe schliessen (Faden endet, Generator und Wiedergabe frei). Laeuft auch ueber
    /// <see cref="GodotEnde.VorDemEnde"/> auf jedem Weg zum Ende (Meldung GU-93).</summary>
    private void TonEnde() => _ton?.Schliessen();

    /// <summary>
    /// Ausgabe des Godot-Teils: Stereo-Generator mit 44 100 Hz (Rate des Mischers), ein Hintergrund-Faden haelt etwa 80 ms im Puffer.
    /// Angehalten schiebt er nichts nach (der Generator spielt dann Stille, der Mischer bleibt stehen).
    /// </summary>
    private sealed class GodotTonausgabe : ITonausgabe
    {
        private const float PufferSekunden = 0.5f;
        private const int ZielBilder = Mischer.Rate * 8 / 100;
        private readonly AudioStreamPlayer _spieler;
        private readonly AudioStreamGenerator _erzeuger;
        private readonly AudioStreamGeneratorPlayback _wiedergabe;
        private readonly int _groesse;
        private Mischer? _mischer;
        private volatile bool _an;
        private volatile bool _ende;
        private bool _frei;
        private Thread? _faden;

        public GodotTonausgabe(Node eltern)
        {
            if (AudioServer.GetOutputDeviceList().Length == 0)
            {
                throw new InvalidOperationException("kein Audiogerät");
            }
            _erzeuger = new AudioStreamGenerator { MixRate = Mischer.Rate, BufferLength = PufferSekunden };
            _spieler = new AudioStreamPlayer { Stream = _erzeuger, Name = "Spielton" };
            eltern.AddChild(_spieler);
            _spieler.Play();
            _wiedergabe = (AudioStreamGeneratorPlayback)_spieler.GetStreamPlayback();
            _groesse = _wiedergabe.GetFramesAvailable();
            Name = "Godot (" + AudioServer.GetDriverName() + ", " + AudioServer.OutputDevice + ")";
        }

        public string Name { get; }

        public void Starten(Mischer mischer)
        {
            _mischer = mischer;
            _an = true;
            if (_faden is null)
            {
                _faden = new Thread(Fuellen) { IsBackground = true, Name = "Spielton" };
                _faden.Start();
            }
        }

        public void Anhalten() => _an = false;

        public void Dispose() => Freigeben();

        /// <summary>
        /// A 1.67.7 (Meldung GU-93): Faden beenden, dann Wiedergabe und Generator freigeben. Die .NET-Huellen hielten beide bis zum Ende
        /// fest (Wiedergabe als Feld, Generator ueber den Spieler), Godot meldete sie beim Beenden als liegen geblieben ("2 ObjectDB
        /// instances were leaked at exit": AudioStreamGenerator und AudioStreamGeneratorPlayback). Zweimal gerufen tut es nichts mehr.
        /// </summary>
        private void Freigeben()
        {
            _ende = true;
            _an = false;
            if (_frei)
            {
                return;
            }
            _frei = true;
            if (_faden is { } faden && faden != Thread.CurrentThread)
            {
                faden.Join(); // eine Runde Fuellen (hoechstens 80 ms Ton) plus 10 ms Pause, dann endet der Faden
            }
            if (GodotObject.IsInstanceValid(_spieler))
            {
                _spieler.Stop();
                _spieler.Stream = null;
            }
            _wiedergabe.Dispose();
            _erzeuger.Dispose();
        }

        private void Fuellen()
        {
            var proben = new float[ZielBilder * 2];
            var bilder = new Vector2[ZielBilder];
            while (!_ende)
            {
                try
                {
                    if (_an && _mischer is { } mischer)
                    {
                        var n = TonGodot.Nachfuellen(_wiedergabe.GetFramesAvailable(), _groesse, ZielBilder);
                        if (n > 0)
                        {
                            mischer.Fuellen(proben.AsSpan(0, n * 2), 2);
                            if (bilder.Length != n)
                            {
                                bilder = new Vector2[n];
                            }
                            for (var i = 0; i < n; i++)
                            {
                                bilder[i] = new Vector2(proben[2 * i], proben[(2 * i) + 1]);
                            }
                            _wiedergabe.PushBuffer(bilder);
                        }
                    }
                }
                catch (Exception fehler)
                {
                    Core.Diagnose.Fehlerprotokoll.Schreiben("Ton: Ausgabe Godot: " + fehler.GetType().Name);
                    _ende = true;
                }
                Thread.Sleep(10);
            }
        }
    }
}
