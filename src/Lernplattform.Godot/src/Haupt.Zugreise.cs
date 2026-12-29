using System.Diagnostics;
using System.Globalization;
using Godot;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Stadtbau;
using Lernplattform.Core.Texte;
using Lernplattform.GodotEngine;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel;

/// <summary>
/// A 1.67.0 (Weisung GU-45b Punkt 1 = a, Nico): die Zugreise im Godot-Spiel wie im alten Spiel der App (<c>SpielSitzung</c>,
/// <c>SpielZug</c>). Am Bahnhof zeigt der Kern den Fahrplan aus der Uebergabe (<see cref="Uebergabe.Fahrplan"/>: Stadt 1 und jede
/// Stadt der Paketliste). „Zug nach …“ beginnt die Szene am Bahnhof; waehrend der Zug einfaehrt, entstehen im Hintergrund die Daten
/// der Zielstadt (Paket-Datei mit derselben Pruefung wie die App, <see cref="SpielGrundlage.PaketStadt"/>) und ihr Bild
/// (<see cref="StadtRechnen.Rechnen"/>). Ganz dunkel schreibt der Kern genau ein Ereignis (<see cref="StadtSpiel.ZugFahren"/>), der
/// Spielstand oeffnet neu (die Figur ist jetzt in der Zielstadt, <see cref="SpielAnbindung.Oeffnen"/> nimmt deren Daten), das Bild
/// wird getauscht (<see cref="StadtBild.StadtTauschen"/>) und erst dann blendet es auf (<see cref="StadtSpiel.ZugAnkunft"/>).
/// Laedt die Zielstadt nicht, endet die Szene am Bahnsteig mit dem Grund (kein Ereignis). „Paket fehlt – Laden“ und „Weitere
/// Städte suchen“ fuehrt die App aus (Netz, Rueckfrage am Handy): das Spiel endet dafuer mit der Rueckgabe
/// <see cref="Rueckgabe.FahrplanKnopf"/> und startet danach wieder mit der Zeile des Ergebnisses.
/// </summary>
public partial class Haupt
{
    /// <summary>Daten von Stadt 1 des letzten Oeffnens (Grundlage jeder Paket-Stadt).</summary>
    private SpielGrundlage.Daten? _stadt1Daten;

    private readonly object _paketDatenSperre = new();

    /// <summary>Gebaute Paket-Staedte je Kennung (Stand des Pakets, Stadt 1, zu der sie gebaut wurde, Daten; null = laedt nicht).</summary>
    private readonly Dictionary<string, (long Stand, SpielGrundlage.Daten Haupt, SpielGrundlage.Daten? Daten)> _paketDaten = new(StringComparer.Ordinal);

    /// <summary>Kennung der Stadt im Bild (null = Stadt 1).</summary>
    private string? _bildStadt;

    /// <summary>Im Hintergrund: Stadt 1 frisch, Daten und Bild der Zielstadt (Kennung null = Stadt 1).</summary>
    private Task<ZugZiel>? _zugVorrat;

    /// <summary>Ganz dunkel: fahren, sobald der Vorrat fertig ist (Kennung wie im Knopf, Name).</summary>
    private (string Kennung, string Name)? _zugUmsteigen;

    /// <summary>Nach dem Fahren: in der Zielstadt aufblenden (Kennung wie im Knopf, Name, Dauer in Minuten).</summary>
    private (string Kennung, string Name, long Minuten)? _zugAnkunft;

    /// <summary>Bild der Stadt, in der die Figur jetzt ist (fertig gerechnet, noch nicht getauscht).</summary>
    private (string? Kennung, Stadtdaten Bild)? _zugBild;

    private Task<(string? Kennung, Stadtdaten Bild)>? _zugBildRechnen;

    /// <summary>Waehrend Stadt und Bild wechseln: das Bild bleibt schwarz (eigene Ebene, faengt jede Eingabe ab).</summary>
    private bool _zugWechsel;

    private CanvasLayer? _zugDecke;
    private Godot.Label? _zugDeckeText;
    private string? _fahrplanZeile;
    private long _zugAb;

    /// <summary>Was der Vorrat einer Fahrt liefert: Stadt 1 (frisch gelesen), Daten der Zielstadt (null = laedt nicht) und ihr Bild.</summary>
    private sealed record ZugZiel(string? Kennung, SpielGrundlage.Daten Stadt1, SpielGrundlage.Daten? Daten, Stadtdaten? Bild, string? Grund);

    /// <summary>
    /// Daten der Paket-Stadt <paramref name="kennung"/> zu Stadt 1 <paramref name="haupt"/> (einmal je Stand und Stadt 1 gebaut);
    /// null = das Paket fehlt hier oder laedt nicht (Grund im Fehlerprotokoll). Laeuft auch im Hintergrund.
    /// </summary>
    private SpielGrundlage.Daten? PaketDaten(string kennung, SpielGrundlage.Daten haupt, string? fehlerLog)
    {
        if (_uebergabe?.PaketStaedte.FirstOrDefault(p => p.Kennung == kennung) is not { } paket)
        {
            return null;
        }
        lock (_paketDatenSperre)
        {
            if (_paketDaten.TryGetValue(kennung, out var fertig) && fertig.Stand == paket.Stand && ReferenceEquals(fertig.Haupt, haupt))
            {
                return fertig.Daten;
            }
        }
        SpielGrundlage.Daten? daten = null;
        var uhr = Stopwatch.StartNew();
        try
        {
            daten = SpielGrundlage.PaketStadt(Quelle.Lesen, File.ReadAllBytes(paket.Datei), kennung, paket.Name, haupt);
            GD.Print($"ZUGREISE Paket-Stadt {kennung} Stand {paket.Stand} gebaut in {uhr.ElapsedMilliseconds} ms");
        }
        catch (Exception f) when (f is IOException or UnauthorizedAccessException or InvalidDataException or SpielFehler or KeyNotFoundException
            or InvalidCastException or FormatException or System.Text.Json.JsonException)
        {
            GD.PrintErr($"ZUGREISE Paket-Stadt {kennung} laedt nicht: {f.GetType().Name}: {f.Message}");
            Core.Diagnose.Fehlerprotokoll.Schreiben("Godot-Spiel: Paket-Stadt " + kennung + " laedt nicht: " + f.GetType().Name,
                fehlerLog ?? (Datenordner() is { } o ? Path.Combine(o, Core.Diagnose.Fehlerprotokoll.DateiName) : null));
        }
        lock (_paketDatenSperre)
        {
            _paketDaten[kennung] = (paket.Stand, haupt, daten);
        }
        return daten;
    }

    /// <summary>Laedt diese Paket-Stadt nicht (schon einmal versucht)?</summary>
    private bool PaketFehlerhaft(string kennung)
    {
        lock (_paketDatenSperre)
        {
            return _paketDaten.TryGetValue(kennung, out var p) && p.Daten is null;
        }
    }

    /// <summary>Der Fahrplan fuer den Kern (aus der Uebergabe); eine Stadt, die hier nicht laedt, ist nicht fahrbar und nennt den Grund.</summary>
    private IReadOnlyList<FahrplanStadt> ZugFahrplan() =>
        [.. (_uebergabe?.Fahrplan ?? []).Select(s => s.Kennung is { } k && s.Fahrbar && PaketFehlerhaft(k)
            ? s with { Fahrbar = false, Hinweis = ZugTexte.Format(ZugTexte.Fehlerhaft, s.Name) } : s)];

    /// <summary>Kern offen: Fahrplan und Umsteigen anhaengen (nur aus der App mit Fahrplan; sonst bleibt alles wie bisher).</summary>
    private void ZugreiseAnhaengen(StadtSpiel spiel)
    {
        if (_uebergabe is not { Fahrplan.Count: > 0 } u)
        {
            return;
        }
        spiel.Fahrplan = ZugFahrplan;
        spiel.ZugUmsteigen += () =>
        {
            if (ReferenceEquals(_kern?.Spiel, spiel) && spiel.ZugZiel is { } z)
            {
                _zugUmsteigen = z;
            }
        };
        _fahrplanZeile ??= u.FahrplanZeile;
    }

    /// <summary>
    /// Eine Handlung des Fahrplans; true = war eine davon. „Zug nach …“: Szene beginnen und die Zielstadt vorbereiten (ohne Zug in
    /// dieser Stadt gleich dunkel fahren). „Laden“, „Suchen“: das Spiel endet, die App fuehrt den Knopf aus.
    /// </summary>
    private bool ZugAktion(string aktion)
    {
        if (_kern?.Spiel is not { } spiel)
        {
            return false;
        }
        if (aktion.StartsWith(StadtSpiel.AktionPaketLaden, StringComparison.Ordinal) || aktion == StadtSpiel.AktionPaketSuchen)
        {
            GD.Print("ZUGREISE Knopf fuer die App: " + aktion);
            _fahrplanKnopf = aktion;
            AustauschEnde("fahrplan");
            GodotEnde.Beenden(GetTree());
            return true;
        }
        if (!aktion.StartsWith(StadtSpiel.AktionZug, StringComparison.Ordinal) || _zugVorrat is not null || _zugWechsel)
        {
            return aktion.StartsWith(StadtSpiel.AktionZug, StringComparison.Ordinal);
        }
        var kennung = aktion[StadtSpiel.AktionZug.Length..];
        var ziel = kennung == StadtSpiel.ZugStadt1 ? null : kennung;
        var name = ZugFahrplan().FirstOrDefault(s => s.Kennung == ziel)?.Name ?? kennung;
        var szene = spiel.ZugszeneBeginnen(kennung, name);
        if (szene == StadtGrund.NichtAmBahnhof)
        {
            return true;
        }
        _zugAb = Stopwatch.GetTimestamp();
        GD.Print($"ZUGREISE Zug nach {name} ({kennung}), Szene {szene}");
        ZugVorbereiten(ziel, spiel.Ablauf.Stand.Kopie());
        if (szene == StadtGrund.Unbekannt)
        {
            // kein Zug in dieser Stadt: wie die App gleich fahren (hier dunkel, bis die Zielstadt steht)
            _zugUmsteigen = (kennung, name);
            ZugDeckeZeigen(ZugTexte.Format(ZugTexte.FahrtNach, name));
        }
        return true;
    }

    private string? _fahrplanKnopf;

    /// <summary>Im Hintergrund: Stadt 1 frisch lesen, dazu Daten und Bild der Zielstadt (<paramref name="ziel"/> null = Stadt 1).</summary>
    private void ZugVorbereiten(string? ziel, Spielstand kopie)
    {
        var e = _stadtEingaben;
        var log = Datenordner() is { } o ? Path.Combine(o, Core.Diagnose.Fehlerprotokoll.DateiName) : null;
        var paket = ziel is null ? null : _uebergabe?.PaketStaedte.FirstOrDefault(p => p.Kennung == ziel);
        _zugVorrat = Task.Run(() =>
        {
            var uhr = Stopwatch.StartNew();
            var stadt1 = SpielGrundlage.Laden(Quelle.Lesen);
            var daten = ziel is null ? stadt1 : PaketDaten(ziel, stadt1, log);
            Stadtdaten? bild = null;
            if (daten is not null && e is { } ein)
            {
                bild = ZugBildRechnen(ziel, paket, stadt1, kopie, ein.Schere, ein.Stellen, ein.Fest, ein.Jahreszeit, ein.Speicher, ein.Grund);
            }
            GD.Print($"ZUGREISE Zielstadt {ziel ?? "Stadt 1"} vorbereitet in {uhr.ElapsedMilliseconds} ms (Daten {(daten is null ? "laden nicht" : "da")})");
            return new ZugZiel(ziel, stadt1, daten, bild, daten is null && paket is not null ? ZugTexte.Format(ZugTexte.Fehlerhaft, paket.Name) : null);
        });
    }

    /// <summary>
    /// Das Bild der Stadt <paramref name="ziel"/> (null = Stadt 1 wie beim Start: Grund-Stadt aus dem Zwischenspeicher oder neu
    /// gerechnet, die Orte des Spielstands tauscht danach <see cref="OrteTakt"/>; Paket-Stadt mit den Orten des Spielstands).
    /// </summary>
    private static Stadtdaten ZugBildRechnen(string? ziel, PaketStadtDatei? paket, SpielGrundlage.Daten stadt1, Spielstand? kopie, bool schere,
        bool stellen, string? fest, Jahreszeit jahreszeit, string? speicher, string grund)
    {
        if (ziel is null || paket is null)
        {
            return speicher is not null && StadtSpeicher.Lesen(speicher, grund) is { } fertig ? fertig
                : StadtRechnen.Rechnen(Quelle.Lesen, null, schere, stellen, fest, jahreszeit);
        }
        var fassung = StadtFassung.Lesen(File.ReadAllBytes(paket.Datei));
        return StadtRechnen.Rechnen(Quelle.Lesen, null, schere, stellen, fest, jahreszeit, fassung: fassung, stand: kopie,
            stadtFertig: s => s.AlsPaket(ziel, paket.Name, stadt1.Stadt));
    }

    /// <summary>Je Bild: ganz dunkel fahren, Bild der neuen Stadt tauschen, dann aufblenden; Zeile nach einem Knopf der App zeigen.</summary>
    private void ZugreiseTakt()
    {
        // 1. ganz dunkel und der Vorrat ist fertig: fahren (ein Ereignis) und den Spielstand in der Zielstadt neu oeffnen
        if (_zugUmsteigen is { } z && _kern?.Spiel is { } sp && _zugVorrat is { IsCompleted: true } v)
        {
            _zugUmsteigen = null;
            _zugVorrat = null;
            var ziel = v.IsCompletedSuccessfully ? v.Result : null;
            if (!v.IsCompletedSuccessfully)
            {
                var f = v.Exception?.GetBaseException();
                GD.PrintErr("ZUGREISE_FEHLER " + f);
                Fehler.Melden("Zielstadt vorbereiten: " + f);
            }
            if (ziel is not { Daten: not null, Bild: not null })
            {
                ZugDeckeWeg();
                sp.ZugAbgebrochen(ziel?.Grund ?? ZugTexte.Format(ZugTexte.Fehlerhaft, z.Name));
                GD.Print("ZUGREISE abgebrochen: Zielstadt laedt nicht");
                return;
            }
            var minuten = Stadt.ZugMinutenUm(sp.Jetzt.Uhr);
            var grund = sp.ZugFahren(z.Kennung, z.Name);
            if (grund != StadtGrund.Ok)
            {
                ZugDeckeWeg();
                sp.ZugAbgebrochen(sp.Zeile);
                GD.Print("ZUGREISE abgebrochen: " + grund);
                return;
            }
            GD.Print($"ZUGREISE gefahren nach {z.Name} ({z.Kennung}), {minuten} min");
            _zugAnkunft = (z.Kennung, z.Name, minuten);
            _zugBild = (ziel.Kennung, ziel.Bild);
            ZugDeckeZeigen(ZugTexte.Format(ZugTexte.FahrtNach, z.Name));
            SpielKernNeuOeffnen(ziel.Stadt1);
            return;
        }
        if (_kern?.Spiel is not { } spiel || _d is null)
        {
            return;
        }
        // 2. die Figur ist in einer anderen Stadt als im Bild (nach der Fahrt, oder beim Start in einer Paket-Stadt): Bild tauschen
        var soll = spiel.Stadt.Kennung;
        if (soll != _bildStadt && !BilderprobeAn && !Arg("--messlauf"))
        {
            if (_zugBild is not { } b || b.Kennung != soll)
            {
                b = default;
                if (_zugBildRechnen is null && _stadtEingaben is { } e)
                {
                    // Start in einer Paket-Stadt (oder zurueck nach Stadt 1 ohne Vorrat): dunkel, bis ihr Bild steht
                    ZugDeckeZeigen("");
                    var paket = soll is null ? null : _uebergabe?.PaketStaedte.FirstOrDefault(p => p.Kennung == soll);
                    var (kopie, stadt1) = (spiel.Ablauf.Stand.Kopie(), _stadt1Daten!);
                    _zugBildRechnen = Task.Run(() => (soll, ZugBildRechnen(soll, paket, stadt1, kopie, e.Schere, e.Stellen, e.Fest, e.Jahreszeit, e.Speicher, e.Grund)));
                }
                if (_zugBildRechnen is not { IsCompleted: true } t)
                {
                    return;
                }
                _zugBildRechnen = null;
                if (!t.IsCompletedSuccessfully)
                {
                    var f = t.Exception?.GetBaseException();
                    GD.PrintErr("ZUGREISE_BILD_FEHLER " + f);
                    Fehler.Melden("Bild der Stadt rechnen: " + f);
                    _bildStadt = soll;   // nicht immer wieder versuchen
                    ZugDeckeWeg();
                    return;
                }
                b = t.Result;
                if (b.Kennung != soll)
                {
                    return;
                }
            }
            var uhr = Stopwatch.StartNew();
            StadtTauschen(b.Bild);
            _zugBild = null;
            _bildStadt = soll;
            // Stadt 1: ihre Orte vergleicht OrteTakt wieder (das Bild ist die Grund-Stadt)
            _orteGezeigt = null;
            _orteGeprueft = null;
            GD.Print(string.Create(CultureInfo.InvariantCulture,
                $"ZUGREISE Bild getauscht: {soll ?? "Stadt 1"} in {uhr.Elapsed.TotalMilliseconds:0} ms (seit Zug nach {Stopwatch.GetElapsedTime(_zugAb).TotalMilliseconds:0} ms)"));
        }
        // 3. Bild und Spielstand passen: aufblenden
        if (_zugWechsel && soll == _bildStadt)
        {
            ZugDeckeWeg();
            if (_zugAnkunft is { } an)
            {
                _zugAnkunft = null;
                spiel.ZugAnkunft(an.Kennung, an.Name, an.Minuten);
                GD.Print($"ZUGREISE Ankunft in {an.Name}");
            }
        }
        ZugreiseProbeTakt(spiel);
        // nach einem Knopf der App (Paket geladen, gesucht): die Zeile einmal am Bahnhof zeigen
        if (_fahrplanZeile is { Length: > 0 } zeile && spiel.AmBahnhof && !spiel.ZugszeneAktiv)
        {
            _fahrplanZeile = "";
            spiel.FahrplanNeu(zeile);
        }
    }

    private void ZugDeckeZeigen(string text)
    {
        _zugWechsel = true;
        if (_zugDecke is null)
        {
            _zugDecke = new CanvasLayer { Layer = 6, Name = "Zugwechsel" };
            var dunkel = new ColorRect { Color = new Color(0, 0, 0, 1), MouseFilter = Control.MouseFilterEnum.Stop };
            dunkel.SetAnchorsPreset(Control.LayoutPreset.FullRect);
            _zugDecke.AddChild(dunkel);
            _zugDeckeText = new Godot.Label
            {
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                AutowrapMode = TextServer.AutowrapMode.WordSmart,
                MouseFilter = Control.MouseFilterEnum.Ignore,
            };
            _zugDeckeText.SetAnchorsPreset(Control.LayoutPreset.FullRect);
            _zugDeckeText.AddThemeFontOverride("font", SchriftArt(true));
            _zugDeckeText.AddThemeFontSizeOverride("font_size", Pt(22));
            _zugDeckeText.AddThemeColorOverride("font_color", Color.Color8(245, 240, 250));
            _zugDecke.AddChild(_zugDeckeText);
            AddChild(_zugDecke);
        }
        _zugDeckeText!.Text = text;
        _zugDecke.Visible = true;
    }

    private void ZugDeckeWeg()
    {
        _zugWechsel = false;
        if (_zugDecke is not null)
        {
            _zugDecke.Visible = false;
        }
    }
}
