using Godot;
using Lernplattform.Core.Diagnose;
using Lernplattform.Core.Update;
using Stadtbau.Core;
using Stadtbau.Oberflaeche;
using B = Stadtbau.Bausteine;
using Lernplattform.GodotEngine;

namespace Stadtbau.GodotWerkzeug.Flaeche;

/// <summary>
/// S 0.84.0 (Teil T7): am Tablet ist dieses Fenster das ganze Werkzeug. Es laeuft als Activity „Ansicht“ im Prozess ":ansicht"; die
/// Start-Activity des Hauptprozesses startet es mit <see cref="GodotAnsicht.AustauschSchalter"/> und spricht ueber
/// <see cref="TabletBote"/> mit ihm. Hier: Update (Suche, Erlaubnis, Einspielen macht die Start-Activity, die Fenster zeigt dieses),
/// Geraeteangaben fuer „Gerät und Hardware“, Rueckmeldungen von Android und das Beenden (ende.txt, dann endet auch die App).
/// Ohne den Schalter (PC) aendert sich nichts.
/// </summary>
internal sealed partial class Fenster
{
    private string? _tablet;
    private double _meldungUhr;

    private void TabletEinrichten()
    {
        if (Wert(GodotAnsicht.AustauschSchalter) is not { } ordner)
        {
            return;
        }
        _tablet = ordner;
        var geraet = new BoteGeraet(ordner);
        TabletUpdate.Geraet = geraet;
        TabletUpdate.Uebergabe = async (_, _) =>
        {
            var z = await TabletBote.FragenAsync(ordner, TabletBote.Einspielen).ConfigureAwait(false);
            // Zeile 1 "ok" = an Android uebergeben, sonst der Grund in einfachen Worten
            return z is ["ok", ..] ? null : z.Length > 1 ? z[1] : "Das Update ließ sich nicht übergeben.";
        };
        Aktualisierung.Pruefen = async () =>
        {
            var z = await TabletBote.FragenAsync(ordner, TabletBote.Suchen).ConfigureAwait(false);
            geraet.Merken(z);
            return TabletBote.ErgebnisLesen(z);
        };
        // Geraeteangaben fragt das Fenster erst, wenn ein Bericht sie braucht (sie aendern sich: Akku, Speicher)
        Hardware.Plattform = () => geraet.Hardware()?.Plattform ?? (null, null, null);
        Hardware.PlattformZusatz = _ => geraet.Hardware()?.Zusatz ?? new Hardware.Zusatz();
        Hardware.KleinsteBreiteDp = () => geraet.Hardware()?.KleinsteBreiteDp;
        StadtbauApp.GeraetBeenden = () =>
        {
            TabletEnde("beenden");
            GodotEnde.Beenden(GetTree());
        };
        GD.Print("STADTBAU_GODOT tablet austausch=" + ordner);
    }

    /// <summary>ende.txt schreiben: die Activity „Ansicht“ schliesst sich, die Start-Activity sieht sie und beendet die App.</summary>
    private void TabletEnde(string grund)
    {
        if (_tablet is not { } ordner)
        {
            return;
        }
        try
        {
            GodotAnsicht.EndeSchreiben(ordner, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
            GD.Print("STADTBAU_GODOT ende grund=" + grund);
        }
        catch (Exception f) when (f is IOException or UnauthorizedAccessException)
        {
            GD.PrintErr("STADTBAU_GODOT ende_fehler " + f.Message);
        }
    }

    public override void _Process(double delta)
    {
        DichteFolgen(delta);
        if (_tablet is not { } ordner)
        {
            return;
        }
        // Rueckmeldungen von Android (Installation gescheitert, abgebrochen) zweimal je Sekunde abholen
        _meldungUhr += delta;
        if (_meldungUhr < 0.5)
        {
            return;
        }
        _meldungUhr = 0;
        foreach (var m in TabletBote.MeldungenHolen(ordner))
        {
            if (m is [var text, ..] && text.Length > 0)
            {
                var seite = m.Length > 1 && m[1].Length > 0 ? m[1] : null;
                B.Dispatcher.UIThread.Post(() => _ = TabletUpdate.FehlerMeldenAsync(text, seite));
            }
        }
    }

    /// <summary>
    /// Was <see cref="TabletUpdate"/> vom Tablet wissen muss. WLAN und Erlaubnis kommen mit der Antwort auf die Suche (kein Warten
    /// beim Zeigen des Angebots); Laden, Pruefen und Einspielen macht die Start-Activity (<see cref="TabletUpdate.Uebergabe"/>), darum
    /// braucht das Fenster Ladeordner, APK-Angaben und Installieren nie.
    /// </summary>
    private sealed class BoteGeraet(string ordner) : IHandyGeraet
    {
        private bool? _wlan;
        private bool _darf;

        public void Merken(string[] z)
        {
            // Zeilen 6 und 7 der Antwort auf "suchen": WLAN (ja/nein/leer), Erlaubnis (ja/nein)
            _wlan = z.Length > 5 && z[5].Length > 0 ? z[5] == "ja" : null;
            _darf = z.Length > 6 && z[6] == "ja";
        }

        public ((string? Hersteller, string? Modell, string? System) Plattform, int? KleinsteBreiteDp, Hardware.Zusatz Zusatz)? Hardware()
        {
            try
            {
                return TabletBote.HardwareLesen(TabletBote.FragenAsync(ordner, TabletBote.Hardware).GetAwaiter().GetResult());
            }
            catch (IOException)
            {
                return null;
            }
        }

        public bool? ImWlan => _wlan;

        public bool DarfInstallieren => _darf;

        public async Task<bool> ErlaubnisHolenAsync()
        {
            var z = await TabletBote.FragenAsync(ordner, TabletBote.ErlaubnisHolen).ConfigureAwait(false);
            _darf = z is ["ja", ..];
            return _darf;
        }

        public string LadeOrdner => throw Nur();

        public long FreierSpeicher => throw Nur();

        public string EigenesPaket => throw Nur();

        public long EigenerVersionscode => throw Nur();

        public ApkAngaben? ApkLesen(string pfad) => throw Nur();

        public void Installieren(string pfad) => throw Nur();

        private static NotSupportedException Nur() =>
            new("Laden, Pruefen und Einspielen macht am Tablet die Start-Activity (TabletBote." + TabletBote.Einspielen + ")");
    }
}
