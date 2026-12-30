using System.Diagnostics;
using Godot;
using Lernplattform.Core.Design;
using Lernplattform.Core.Inhalte;
using Lernplattform.Core.Suche;
using Lernplattform.Core.Texte;
using Lernplattform.Programm;

namespace Lernplattform.GodotLernen.Seiten;

/// <summary>
/// U2 (EE-W31): Suche wie Views/SucheSeite der App: Suchfeld (Godot-LineEdit, Enter sucht), Karte "Suchergebnisse" mit der Trefferzeile,
/// darunter hoechstens 60 Treffer, die ersten 12 sofort, dann je 12 alle 15 ms (Godot-Timer); eine neue Suche bricht die alte ab.
/// Gesucht wird im Hintergrund im einmal vorbereiteten <see cref="Zustand.Suchtext"/> (dieselbe Core-Suche wie die App).
/// </summary>
internal sealed partial class SucheSeite : ScrollContainer
{
    public const int ErsteZeilen = 12, SchrittZeilen = 12, SchrittMs = 15;

    private static readonly bool Pc = OS.GetName() != "Android";

    private static readonly IReadOnlyDictionary<string, string> Farben = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        [Fachbereiche.Netzwerk] = "cyan",
        [Fachbereiche.Sicherheit] = "pink",
        [Fachbereiche.Systeme] = "purple",
        [Fachbereiche.Wirtschaft] = "green",
        [Fachbereiche.Datenbanken] = "orange",
    };

    private readonly Palette _p;
    private readonly Action<SuchTreffer, string> _oeffnen;
    private readonly LineEdit _feld;
    private readonly Label _info;
    private readonly VBoxContainer _treffer;
    private readonly Godot.Timer _schritt = new() { WaitTime = SchrittMs / 1000.0, OneShot = false };
    private CancellationTokenSource? _abbruch;
    private Queue<SuchTreffer>? _rest;
    private (string Anfrage, string? Weitere) _lauf;

    /// <param name="oeffnen">Treffer oeffnen (Treffer, Suchbegriff).</param>
    public SucheSeite(Palette p, Action<SuchTreffer, string> oeffnen)
    {
        (_p, _oeffnen) = (p, oeffnen);
        HorizontalScrollMode = ScrollMode.Disabled;
        SizeFlagsHorizontal = SizeFlagsVertical = SizeFlags.ExpandFill;
        AddThemeStyleboxOverride("panel", new StyleBoxFlat { BgColor = F("bg") });
        var rand = new MarginContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        foreach (var seite in (string[])["left", "right", "top", "bottom"])
        {
            rand.AddThemeConstantOverride("margin_" + seite, 16);
        }
        var liste = AppStil.Stapel(14);
        liste.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        rand.AddChild(liste);
        AddChild(rand);
        AppStil.RandNebenLeiste(this, rand);   // A 1.68.3: Scrollleiste ueber dem Rand wie die App

        _feld = Suchfeld(p);
        _feld.TextSubmitted += text =>
        {
            if (GlobaleSuche.Anfrage(text) is { } anfrage)
            {
                _ = SuchenAsync(anfrage);
            }
        };
        liste.AddChild(_feld);
        _info = AppStil.Text("", AppStil.Normal, false, F("text_dim"));
        var kopf = AppStil.Stapel(6);
        kopf.AddChild(AppStil.Text(SucheTexte.Titel, AppStil.Mittel, true, F("text")));
        kopf.AddChild(_info);
        liste.AddChild(AppStil.Karte(kopf, p));
        _treffer = AppStil.Stapel(8);
        liste.AddChild(_treffer);
        _schritt.Timeout += Schritt;
        AddChild(_schritt);
    }

    private Color F(string n) => AppStil.F(_p, n);

    /// <summary>
    /// TextBox der App (Fluent): Hoehe 32, Ecken 4, Innenabstand 10/5, Schrift Normal; im Fokus Flaeche weiss (hell) bzw. schwarz
    /// (dunkel) mit Rand 2 in der Akzentfarbe des Systems, sonst card mit duennem Rand (am Bild der App gemessen).
    /// </summary>
    private static LineEdit Suchfeld(Palette p)
    {
        var feld = new LineEdit { PlaceholderText = SucheTexte.Feld, AccessibilityName = SucheTexte.Feld, CustomMinimumSize = new Vector2(0, 32), SizeFlagsHorizontal = SizeFlags.ExpandFill };
        AppStil.Schrift(feld, AppStil.Normal, false);
        var rand = p.Hell ? new Color(0, 0, 0, 0.6f) : new Color(1, 1, 1, 0.6f);
        var normal = AppStil.Kasten(AppStil.F(p, "card"), rand, 1, 4, 10, 5);
        var fokus = AppStil.Kasten(p.Hell ? Colors.White : Colors.Black, AppStil.Akzent(), 2, 4, 9, 4);
        feld.AddThemeStyleboxOverride("normal", normal);
        feld.AddThemeStyleboxOverride("read_only", normal);
        feld.AddThemeStyleboxOverride("focus", fokus);
        var text = AppStil.F(p, "text");
        feld.AddThemeColorOverride("font_color", text);
        feld.AddThemeColorOverride("caret_color", text);
        feld.AddThemeColorOverride("font_placeholder_color", p.Hell ? new Color(0, 0, 0, 0.3f) : new Color(1, 1, 1, 0.3f));
        return feld;
    }

    /// <summary>Das Suchfeld (Probe der Bildschirmtastatur).</summary>
    public LineEdit Feld => _feld;

    /// <summary>Strg+F und das Suchsymbol: Feld fokussieren, Text markieren.</summary>
    public void Fokus() => Callable.From(() =>
    {
        _feld.GrabFocus();
        _feld.SelectAll();
    }).CallDeferred();

    /// <summary>Alle geplanten Zeilen stehen (fuer die Layoutpruefung und die Proben).</summary>
    public bool Fertig => _schritt.IsStopped();

    /// <summary>
    /// do_search/search: alte Suche und geplante Zeilen verwerfen, im Hintergrund suchen, die ersten Zeilen zeigen.
    /// Ergebnis: Millisekunden bis die ersten Zeilen stehen (null bei Abbruch).
    /// </summary>
    public async Task<double?> SuchenAsync(string anfrage)
    {
        var uhr = Stopwatch.StartNew();
        _abbruch?.Cancel();
        _schritt.Stop();
        var abbruch = new CancellationTokenSource();
        _abbruch = abbruch;
        _feld.Text = anfrage;
        SuchErgebnis? ergebnis = null;
        try
        {
            if (await Zustand.Suchtext is { } text)
            {
                ergebnis = await Task.Run(() => GlobaleSuche.Suchen(text, anfrage, Pc, abbruch.Token), abbruch.Token);
            }
        }
        catch (OperationCanceledException)
        {
            return null;
        }
        catch (Exception fehler)
        {
            Core.Diagnose.Fehlerprotokoll.Schreiben(fehler);
        }
        if (abbruch.IsCancellationRequested)
        {
            return null;
        }
        ergebnis ??= new SuchErgebnis(anfrage, GlobaleSuche.SchnelleTreffer(anfrage, Pc));
        // nach await kann es ein anderer Faden sein: Baum nur im Hauptfaden aendern
        var fertig = new TaskCompletionSource();
        Callable.From(() =>
        {
            Zeigen(ergebnis, anfrage);
            fertig.SetResult();
        }).CallDeferred();
        await fertig.Task;
        return uhr.Elapsed.TotalMilliseconds;
    }

    private void Zeigen(SuchErgebnis ergebnis, string anfrage)
    {
        foreach (var k in _treffer.GetChildren())
        {
            k.QueueFree();
        }
        _info.Text = ergebnis.Info;
        if (ergebnis.Treffer.Count == 0)
        {
            _treffer.AddChild(AppStil.Text(SucheTexte.Keine, AppStil.Normal, false, F("muted")));
            return;
        }
        var gezeigt = ergebnis.Gezeigt;
        foreach (var treffer in gezeigt.Take(ErsteZeilen))
        {
            _treffer.AddChild(Zeile(treffer, anfrage));
        }
        _rest = new Queue<SuchTreffer>(gezeigt.Skip(ErsteZeilen));
        _lauf = (anfrage, ergebnis.Weitere);
        if (_rest.Count == 0)
        {
            Abschluss(ergebnis.Weitere);
        }
        else
        {
            _schritt.Start();
        }
    }

    private void Schritt()
    {
        if (_rest is null)
        {
            _schritt.Stop();
            return;
        }
        for (var i = 0; i < SchrittZeilen && _rest.Count > 0; i++)
        {
            _treffer.AddChild(Zeile(_rest.Dequeue(), _lauf.Anfrage));
        }
        if (_rest.Count == 0)
        {
            _schritt.Stop();
            Abschluss(_lauf.Weitere);
        }
    }

    private void Abschluss(string? weitere)
    {
        if (weitere is not null)
        {
            var rand = new MarginContainer();
            rand.AddThemeConstantOverride("margin_top", 8);
            rand.AddThemeConstantOverride("margin_bottom", 8);
            rand.AddChild(AppStil.Text(weitere, AppStil.Klein, false, F("muted")));
            _treffer.AddChild(rand);
        }
    }

    /// <summary>Trefferzeile der App: Knopf card, Rand 1 border, Ecken 12, Innenabstand 10; Marke 4 (Rand 0/2/10/2), Kopf, Titel, Ausschnitt.</summary>
    private Button Zeile(SuchTreffer treffer, string anfrage)
    {
        var farbe = treffer.Fachbereich is { } f && Farben.TryGetValue(f, out var k) ? k : "purple";
        var inhalt = AppStil.Stapel(3);
        inhalt.MouseFilter = MouseFilterEnum.Ignore;
        inhalt.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        foreach (var l in (Label[])[AppStil.Text(treffer.Kopf, AppStil.Klein, false, F("muted")), AppStil.Text(treffer.Titel, AppStil.Normal, true, F("text")),
            AppStil.Text(treffer.Ausschnitt, AppStil.Klein, false, F("text_dim"))])
        {
            l.MouseFilter = MouseFilterEnum.Ignore;
            inhalt.AddChild(l);
        }
        var marke = new Panel { CustomMinimumSize = new Vector2(4, 0), MouseFilter = MouseFilterEnum.Ignore };
        var stil = new StyleBoxFlat { BgColor = F(farbe) };
        stil.SetCornerRadiusAll(2);
        marke.AddThemeStyleboxOverride("panel", stil);
        var markenRand = new MarginContainer { MouseFilter = MouseFilterEnum.Ignore };
        markenRand.AddThemeConstantOverride("margin_top", 2);
        markenRand.AddThemeConstantOverride("margin_bottom", 2);
        markenRand.AddChild(marke);
        var zeile = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        zeile.AddThemeConstantOverride("separation", 10);
        zeile.AddChild(markenRand);
        zeile.AddChild(inhalt);
        var innen = new MarginContainer { MouseFilter = MouseFilterEnum.Ignore };
        foreach (var seite in (string[])["left", "right", "top", "bottom"])
        {
            innen.AddThemeConstantOverride("margin_" + seite, 11);
        }
        innen.AddChild(zeile);
        var knopf = new Button { AccessibilityName = treffer.Kopf + ": " + treffer.Titel, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        AppStil.Flaechen(knopf, LernThema.Kasten(F("card"), F("border"), 1, 12, 0));
        knopf.AddChild(innen);
        innen.SetAnchorsPreset(LayoutPreset.FullRect);
        innen.MinimumSizeChanged += () => knopf.CustomMinimumSize = new Vector2(0, innen.GetCombinedMinimumSize().Y);
        knopf.Pressed += () => _oeffnen(treffer, anfrage);
        return knopf;
    }
}
