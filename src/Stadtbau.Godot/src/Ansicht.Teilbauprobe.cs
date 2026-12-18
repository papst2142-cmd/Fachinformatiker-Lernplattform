using System.Globalization;
using System.Runtime.InteropServices;
using Godot;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.GodotSpiel;
using Lernplattform.GodotTeil;
using Stadtbau.Core;

namespace Stadtbau.GodotWerkzeug;

/// <summary>
/// S 0.83.0 (Weisung P12-1012, Teilbau): <c>--bauprobe &lt;ordner&gt; --teilbau-folge</c> fuehrt nach dem Baum der Bauprobe weitere
/// Aenderungsarten aus (Laterne setzen, Haus setzen, Haus drehen, Haus verschieben, Baum loeschen). Nach jeder Aenderung: Zeit bis zum
/// neuen Bild (Zeile <c>TEILBAU &lt;art&gt; &lt;ms&gt; ms</c>, Grenze 400 ms) und Bytes der Stadt gegen eine frische Rechnung ohne Vorrat
/// (eigene Rechnung, nie derselbe Vorrat: Zeile <c>TEILBAU BYTES gleich</c> oder <c>TEILBAU FEHLER Bytes ...</c>). Danach Bild
/// <c>1_nach_aenderung.png</c> und Projekt wie die Bauprobe (der zweite Lauf mit <c>--bauprobe-frisch</c> vergleicht das Bild).
/// Gegenprobe <c>--ohne-teilbau</c>: jede Rechnung ohne Vorrat, die Zeiten liegen ueber der Grenze.
/// </summary>
public partial class Ansicht
{
    /// <summary>Grenze fuer den Neubau nach einer Aenderung (P12-1012, nie lockern).</summary>
    public const double TeilbauGrenzeMs = 400;

    private static bool TeilbauFolge => AlleArgs().Contains("--teilbau-folge");

    private readonly List<(string Art, double Ms, string Bytes)> _teilbauErgebnis = [];
    private int _folgeKamera = -1;
    private int _folgeSchritt;
    private int _folgeVersuch;
    private int _folgeNeubauten;
    private int _folgeWarte;
    private Task<string>? _folgeBytes;
    private string _folgeArt = "";
    private AussenStelle? _folgeHaus;

    private static readonly (string Art, AussenArt? Setzen)[] FolgeSchritte =
    [
        ("Baum setzen", null), ("Laterne setzen", AussenArt.Laterne), ("Beet setzen", AussenArt.Beet), ("Haus drehen", null),
        ("Haus verschieben", null), ("Baum loeschen", null), ("Laterne loeschen", null),
    ];

    /// <summary>Ein Bild der Folge; true = Folge fertig (Bauprobe speichert dann Bild und Projekt).</summary>
    private bool TeilbauFolgeSchritt()
    {
        if (_neubau is not null || _neubauNoetig)
        {
            return false;
        }
        if (_folgeBytes is { } t)
        {
            if (!t.IsCompleted)
            {
                return false;
            }
            var bytes = t.IsFaulted ? "Fehler " + t.Exception?.GetBaseException().Message : t.Result;
            _teilbauErgebnis.Add((_folgeArt, _neubauMs, bytes));
            GD.Print(string.Create(CultureInfo.InvariantCulture, $"TEILBAU {_folgeArt} {_neubauMs:0} ms, Neubauten {_neubauten}, Bytes {(bytes.Length == 0 ? "gleich" : "UNGLEICH: " + bytes)}"));
            _folgeBytes = null;
            _folgeSchritt++;
            _folgeVersuch = 0;
            _folgeWarte = 0;
            return false;
        }
        if (_folgeSchritt == 0 && _folgeArt.Length == 0)
        {
            // Schritt 0 (Baum) hat die Bauprobe schon gemacht; seine Bytes pruefen
            _folgeArt = FolgeSchritte[0].Art;
            _folgeNeubauten = _neubauten - 1;
            _folgeWarte = 10;
        }
        if (_neubauten > _folgeNeubauten)
        {
            // die Aenderung ist gebaut: ein paar Bilder warten, dann die Bytes gegen eine frische Rechnung
            if (++_folgeWarte < 10)
            {
                return false;
            }
            _folgeNeubauten = _neubauten;
            var fassung = GodotAnsicht.Stadt(_projekt!);
            var (fest, jahreszeit, jetzt) = (Fest(), Jahreszeit(), _d!);
            _folgeBytes = Task.Run(() =>
            {
                var frisch = StadtRechnen.Rechnen(Quelle.Lesen, _ => { }, true, true, fest, jahreszeit, fassung, _ => { }, alleOrte: true, grafikDazu: GrafikDazu(fassung));
                return Unterschied(jetzt, frisch);
            });
            return false;
        }
        if (_folgeSchritt >= FolgeSchritte.Length)
        {
            // Klicks der Folge koennen die Kamera schieben: fuer den Bildvergleich wieder die Kamera wie beim Oeffnen
            if (_folgeKamera < 0)
            {
                _ort = new Vector3(_d!.StartX, _d.BodenAn(_d.StartX, _d.StartZ), _d.StartZ);
                _k = SpielKamera.Draussen(_d.StartX, _d.StartZ, _szene!.Breite, _szene.Tiefe);
                _k.ZielY = _szene.Gelaende is null ? 0f : _szene.BodenHoehe(_d.StartX, _d.StartZ);
                _folgeKamera = 0;
            }
            if (++_folgeKamera < 10)
            {
                return false;
            }
            var zuLang = _teilbauErgebnis.Where(e => e.Ms > TeilbauGrenzeMs || e.Ms < 0).Select(e => e.Art).ToList();
            var ungleich = _teilbauErgebnis.Where(e => e.Bytes.Length > 0).Select(e => e.Art).ToList();
            GD.Print(string.Create(CultureInfo.InvariantCulture,
                $"TEILBAU ERGEBNIS {_teilbauErgebnis.Count} Aenderungen, groesste {_teilbauErgebnis.Max(e => e.Ms):0} ms (Grenze {TeilbauGrenzeMs:0} ms), ueber der Grenze: {(zuLang.Count == 0 ? "keine" : string.Join(", ", zuLang))}, Bytes ungleich: {(ungleich.Count == 0 ? "keine" : string.Join(", ", ungleich))}"));
            return true;
        }
        var (art, setzen) = FolgeSchritte[_folgeSchritt];
        _folgeArt = art;
        var vorher = _projekt!.Verlauf.Count;
        var g = GetViewport().GetVisibleRect().Size;
        var stand = _projekt.AussenStand;
        switch (art)
        {
            case "Laterne setzen" or "Beet setzen":
            {
                // wie ein Mensch: Knopf waehlen, Klick neben die Bildmitte (bei rot an der naechsten Stelle, hoechstens 25 Versuche)
                var x = (g.X / 2) - 200 + ((_folgeVersuch % 5) * 100);
                var y = (g.Y / 2) - 160 + ((_folgeVersuch / 5) * 80);
                _ablauf.SetzenArt = setzen;
                _drei.Bewegen(1, x, y, true);
                _drei.Druecken(new DreiAblauf.Druck(1, x, y, true));
                _drei.Loslassen(1, x, y);
                _ablauf.SetzenBeenden();
                if (_projekt.Verlauf.Count == vorher)
                {
                    if (++_folgeVersuch >= 25)
                    {
                        GD.PrintErr("TEILBAU FEHLER " + art + ": nichts gesetzt");
                        GetTree().Quit(1);
                    }
                    return false;
                }
                break;
            }
            case "Haus drehen":
            {
                // das Haus, das der Bildmitte am naechsten liegt (Stadt 1 hat feste Haeuser)
                _folgeHaus = AussenBearbeitung.Alle(stand).Where(z => z.Stelle.Art == AussenArt.Haus)
                    .MinBy(z => _drei.Bildpunkt(z.X, z.Y) is { } b ? Math.Pow(b.X - (g.X / 2), 2) + Math.Pow(b.Y - (g.Y / 2), 2) : double.MaxValue).Stelle;
                _ablauf.Waehlen(_folgeHaus);
                _ablauf.Drehen();
                break;
            }
            case "Haus verschieben":
                _ablauf.Waehlen(_folgeHaus);
                _ablauf.Verschieben(0.5, 0);
                break;
            case "Laterne loeschen":
                _ablauf.Waehlen(AussenBearbeitung.Alle(stand).Where(z => z.Stelle.Art == AussenArt.Laterne).Last().Stelle);
                _ablauf.Loeschen();
                break;
            case "Baum loeschen":
                _ablauf.Waehlen(AussenBearbeitung.Alle(stand).Where(z => z.Stelle.Art == AussenArt.Baum).Last().Stelle);
                _ablauf.Loeschen();
                break;
        }
        _ablauf.Waehlen(null);
        if (_projekt.Verlauf.Count == vorher)
        {
            GD.PrintErr("TEILBAU FEHLER " + art + ": keine Aenderung");
            GetTree().Quit(1);
            return false;
        }
        GD.Print(string.Create(CultureInfo.InvariantCulture, $"TEILBAU {art} ausgefuehrt (Versuch {_folgeVersuch + 1}), Schritte {_projekt.Verlauf.Count}"));
        _folgeWarte = 0;
        return false;
    }

    /// <summary>Erster Unterschied zweier gerechneter Staedte (leer = gleich): Netze (Name, Art, Bytes), Saetze, Lampen, Licht,
    /// Stadtteile, Laufraster, Start, Tageslicht.</summary>
    internal static string Unterschied(Stadtdaten a, Stadtdaten b)
    {
        static bool Gleich<T>(T[] x, T[] y) where T : unmanaged => MemoryMarshal.AsBytes(x.AsSpan()).SequenceEqual(MemoryMarshal.AsBytes(y.AsSpan()));
        if (a.Netze.Count != b.Netze.Count)
        {
            return string.Create(CultureInfo.InvariantCulture, $"Netze {a.Netze.Count} statt {b.Netze.Count}");
        }
        var falsch = new List<string>();
        for (var i = 0; i < a.Netze.Count; i++)
        {
            var (x, y) = (a.Netze[i], b.Netze[i]);
            if (x.Name != y.Name || x.Art != y.Art || !Gleich(x.Ecken, y.Ecken) || !Gleich(x.Indizes, y.Indizes))
            {
                falsch.Add(string.Create(CultureInfo.InvariantCulture, $"{x.Name}/{y.Name} ({x.Indizes.Length / 3}/{y.Indizes.Length / 3} Dreiecke)"));
            }
        }
        if (falsch.Count > 0)
        {
            return "Netze " + string.Join(", ", falsch.Take(8)) + (falsch.Count > 8 ? " ..." : "");
        }
        if (a.Saetze.Count != b.Saetze.Count || Enumerable.Range(0, a.Saetze.Count).Any(i => a.Saetze[i] with { Lagen = Array.Empty<float>() } != b.Saetze[i] with { Lagen = Array.Empty<float>() } || !Gleich(a.Saetze[i].Lagen, b.Saetze[i].Lagen)))
        {
            return "Instanz-Saetze";
        }
        if (!a.SatzGruen.SequenceEqual(b.SatzGruen) || !a.Lampen.SequenceEqual(b.Lampen))
        {
            return "Saetze/Lampen";
        }
        if (a.Kacheln.Count != b.Kacheln.Count || Enumerable.Range(0, a.Kacheln.Count).Any(i => a.Kacheln[i] with { HausMit = Array.Empty<int>(), HausOhne = Array.Empty<int>() } != b.Kacheln[i] with { HausMit = Array.Empty<int>(), HausOhne = Array.Empty<int>() }
            || !Gleich(a.Kacheln[i].HausMit, b.Kacheln[i].HausMit) || !Gleich(a.Kacheln[i].HausOhne, b.Kacheln[i].HausOhne)))
        {
            return "Stadtteile";
        }
        if (!Gleich(a.LichtRg ?? [], b.LichtRg ?? []) || (a.LichtBreite, a.LichtHoehe, a.LichtX, a.LichtZ, a.LichtZelle) != (b.LichtBreite, b.LichtHoehe, b.LichtX, b.LichtZ, b.LichtZelle))
        {
            return "Lichtkarte";
        }
        if (!Gleich(a.Frei, b.Frei) || !Gleich(a.Boden, b.Boden) || (a.Spalten, a.Zeilen, a.Schritt, a.StartX, a.StartZ) != (b.Spalten, b.Zeilen, b.Schritt, b.StartX, b.StartZ))
        {
            return "Laufraster/Start";
        }
        if (a.Tageslicht.Count != b.Tageslicht.Count || Enumerable.Range(0, a.Tageslicht.Count).Any(i => !Gleich(a.Tageslicht[i], b.Tageslicht[i])))
        {
            return "Tageslicht";
        }
        return (a.Breite, a.Tiefe, a.Meter, a.Nah, a.NahWeg, a.Titel) != (b.Breite, b.Tiefe, b.Meter, b.Nah, b.NahWeg, b.Titel) ? "Kopf" : "";
    }
}
