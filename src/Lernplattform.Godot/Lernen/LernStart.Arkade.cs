using Godot;
using Lernplattform.GodotEngine;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotLernen;

/// <summary>
/// Weisung EE-W11 (Nico 25.12.2026 14:55, U1 Geruest): dritte Wahl "Arkade" des Startbildschirms. Die Seite zeigt die FERTIGEN
/// Arkade-Spiele aus <see cref="ArkadeListe.Spiele"/>; ein Spiel fuellt den Bildschirm (Szene im selben Programm, kein zweiter Prozess),
/// danach geht es zurueck zur Arkade-Liste (EE-W12, Nico 15:57). Gleiches Muster wie spaeter der Automat in der Arkadehalle (Stadt 3).
/// <para>Schalter nach <c>--</c>: <c>--arkade</c> (Seite gleich zeigen, fuer Bilder), <c>--arkade-pakete &lt;ordner&gt;</c> (Ordner der
/// Pakete, Vorgabe <c>arkade/</c> neben dem Programm).</para>
/// </summary>
public partial class LernStart
{
    /// <summary>Kennwort des eigenen Symbols (Spielautomat, <see cref="LernSymbol.Automat"/>); Satz 3 des Core hat keins.</summary>
    private const string ArkadeSymbol = "ARKADE";

    /// <summary>Mindestbreite einer Karte: darunter bricht die Zeile um (Handy hochkant), statt ueber den Rand zu ragen.</summary>
    private const int KarteMinBreite = 240;

    /// <summary>
    /// Startet ein Spiel unter dem uebergebenen Knoten und ruft am Ende den Rueckweg; false = konnte nicht starten. Gesetzt von der
    /// Arkade-Grundlage (Paket pruefen und laden, <c>ArkadeLader</c>), sobald sie auf main ist; bis dahin zeigt die Karte den Grund.
    /// </summary>
    public static Func<ArkadeEintrag, string, Node, Action, bool>? SpielStarten { get; set; }

    private Control? _arkadeSeite;
    private readonly List<(Control Karte, Button Knopf)> _startKarten = [];
    private readonly List<(Control Karte, Button Knopf)> _arkadeKarten = [];
    private Label? _arkadeHinweis;

    private bool ArkadeSichtbar => _arkadeSeite is { Visible: true };

    /// <summary>Ordner der Arkade-Pakete (je Spiel ein Unterordner mit <c>arkade.json</c> und <c>spiel.pck</c>).</summary>
    private string ArkadePakete() => Wert("--arkade-pakete")
        ?? Path.Combine(Path.GetDirectoryName(OS.GetExecutablePath()) ?? ".", ArkadeListe.Ordner);

    private void ArkadeZeigen()
    {
        _arkadeSeite ??= ArkadeSeiteBauen();
        if (_arkadeSeite.GetParent() is null)
        {
            AddChild(_arkadeSeite);
        }
        _arkadeSeite.Visible = true;
        if (_start is not null)
        {
            _start.Visible = false;
        }
        GD.Print("LERNPROBE seite=arkade");
        _ = ArkadeKartenPruefen();
    }

    private async Task ArkadeKartenPruefen()
    {
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        KartenPruefen("arkade", _arkadeKarten);
    }

    /// <summary>
    /// EE-W12 Fund 1: Karten einer Reihe gleich hoch, Knoepfe auf einer Linie (<see cref="KartenReihe"/>). Zeile
    /// <c>LERNPROBE karten &lt;name&gt; gleich</c> oder <c>LERNPROBE FEHLER karten &lt;name&gt;: ...</c> (die Bilder-Probe wertet sie aus).
    /// </summary>
    private static void KartenPruefen(string name, List<(Control Karte, Button Knopf)> reihe)
    {
        var lagen = reihe.Where(k => k.Karte.IsVisibleInTree())
            .Select(k => new KartenLage(k.Karte.GlobalPosition.Y, k.Karte.Size.Y, k.Knopf.GlobalPosition.Y)).ToList();
        var fehler = lagen.Count == 0 ? "keine Karten sichtbar" : KartenReihe.Fehler(lagen);
        GD.Print(fehler is null ? $"LERNPROBE karten {name} gleich ({lagen.Count} Karten)" : $"LERNPROBE FEHLER karten {name}: {fehler}");
    }

    /// <summary>Von der Arkade-Seite zurueck zum Startbildschirm; false = die Arkade-Seite war nicht offen.</summary>
    private bool ArkadeZurueck()
    {
        if (!ArkadeSichtbar)
        {
            return false;
        }
        _arkadeSeite!.Visible = false;
        if (_start is not null)
        {
            _start.Visible = true;
        }
        GD.Print("LERNPROBE seite=start");
        return true;
    }

    private Control ArkadeSeiteBauen()
    {
        var p = _palette;
        Color F(string n) => AppStil.F(p, n);
        var flaeche = new PanelContainer();
        flaeche.SetAnchorsPreset(LayoutPreset.FullRect);
        flaeche.AddThemeStyleboxOverride("panel", new StyleBoxFlat { BgColor = F("bg") });
        var rollen = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        flaeche.AddChild(rollen);
        var rand = new MarginContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        foreach (var seite in (string[])["left", "right", "top", "bottom"])
        {
            rand.AddThemeConstantOverride("margin_" + seite, 16);
        }
        rollen.AddChild(rand);
        var stapel = AppStil.Stapel(14);
        rand.AddChild(stapel);
        // Kopfzeile wie die Seiten der App: Titel links, "Zurueck" rechts
        var kopf = new HBoxContainer();
        kopf.AddThemeConstantOverride("separation", 12);
        kopf.AddChild(new TextureRect
        {
            Texture = LernSymbol.Automat(F("muted"), F("accent2"), F("bg"), 34),
            CustomMinimumSize = new Vector2(34, 34),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            SizeFlagsVertical = SizeFlags.ShrinkCenter,
        });
        var titel = AppStil.Zeile("Arkade", 21, true, F("text"));
        titel.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        kopf.AddChild(titel);
        var zurueck = AppStil.Knopf("Zurück", false, p);
        zurueck.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        zurueck.Pressed += () => ArkadeZurueck();
        kopf.AddChild(zurueck);
        stapel.AddChild(kopf);
        stapel.AddChild(AppStil.Text("Wähle ein Spiel. Es füllt den ganzen Bildschirm; danach kommst du zurück zu dieser Liste.", AppStil.Klein, false, F("muted")));
        var karten = AppStil.Umbruch(14, 14);
        var pakete = ArkadePakete();
        Button? erster = null;
        foreach (var spiel in ArkadeListe.Spiele)
        {
            var da = ArkadeListe.PaketDa(pakete, spiel);
            var knopf = AppStil.Knopf(da ? "Spielen" : "Nicht installiert", true, p);
            knopf.Disabled = !da;
            knopf.Pressed += () => SpielStarten_(spiel, pakete);
            erster ??= da ? knopf : null;
            karten.AddChild(StartKarte(spiel.Symbol, spiel.Titel, spiel.Zeile, knopf, _arkadeKarten, spiel.Art, ArkadeListe.KartenBild(pakete, spiel)));
            GD.Print("LERNPROBE arkade spiel=" + spiel.Kennung + " paket=" + (da ? "da" : "fehlt"));
        }
        stapel.AddChild(karten);
        _arkadeHinweis = AppStil.Text("", AppStil.Klein, false, F("muted"));
        _arkadeHinweis.Visible = false;
        stapel.AddChild(_arkadeHinweis);
        (erster ?? zurueck).CallDeferred(Control.MethodName.GrabFocus);
        return flaeche;
    }

    private void SpielStarten_(ArkadeEintrag spiel, string pakete)
    {
        GD.Print("LERNPROBE arkade start=" + spiel.Kennung);
        var buehne = new Control { MouseFilter = MouseFilterEnum.Ignore };
        buehne.SetAnchorsPreset(LayoutPreset.FullRect);
        AddChild(buehne);
        _arkadeSeite!.Visible = false;
        // EE-W12 (Nico 15:57): nach dem Spiel zurueck zur Arkade-Liste, dort das naechste Spiel waehlen
        void Rueckweg()
        {
            buehne.QueueFree();
            _arkadeSeite!.Visible = true;
            GD.Print("LERNPROBE arkade ende=" + spiel.Kennung + " seite=arkade");
        }
        if (SpielStarten?.Invoke(spiel, pakete, buehne, Rueckweg) == true)
        {
            return;
        }
        buehne.QueueFree();
        _arkadeSeite.Visible = true;
        _arkadeHinweis!.Text = SpielStarten is null
            ? spiel.Titel + " startet, sobald die Arkade-Grundlage in der App ist."
            : spiel.Titel + " konnte nicht starten.";
        _arkadeHinweis.Visible = true;
        GD.Print("LERNPROBE arkade start_fehlt=" + spiel.Kennung + (SpielStarten is null ? " grund=keine_grundlage" : " grund=start"));
    }
}
