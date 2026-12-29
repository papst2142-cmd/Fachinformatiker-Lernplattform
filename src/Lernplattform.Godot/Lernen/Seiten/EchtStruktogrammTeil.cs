using Godot;
using Lernplattform.Core.Design;
using Lernplattform.Core.Pruefung.Echt;
using Lernplattform.Core.Texte;

namespace Lernplattform.GodotLernen.Seiten;

/// <summary>
/// U3: Baukasten fuer ein Struktogramm wie Views/EchtStruktogrammTeil der App (A 1.12.0, Weisung P12-390). Ein Aufbau fuer PC und
/// Handy und fuer alle Eingaben:
/// <list type="bullet">
/// <item>Knopf je Baustein (sieben): der Block kommt an die Stelle, die die Auswahl "Neuer Block kommt …" nennt.</item>
/// <item>Maus und Finger: Antippen eines Blocks oder Zweigs waehlt ihn (kein Ziehen).</item>
/// <item>Tastatur und Screenreader: Liste "Deine Zeichnung" (Pfeil hoch/runter wandert, Eingabetaste oeffnet den Text), beim
/// gewaehlten Block Textfeld, "Neuer Block kommt …", "Nach oben", "Nach unten", "Heraus", "Entfernen" (Rueckfrage, wenn er
/// Bloecke enthaelt), bei der Fallauswahl "Fall hinzufügen", beim Fall "Fall entfernen".</item>
/// </list>
/// Alle Aenderungen laufen ueber <see cref="EchtStruktogramm"/> (Core); <see cref="Json"/> ist die Zeichnung zum Speichern.
/// Godot: Bausteine aus <see cref="BaukastenBausteine"/> (TextBox = TextEdit ohne Zeilenumbruch per Eingabetaste, ComboBox = OptionButton).
/// </summary>
internal sealed partial class EchtStruktogrammTeil : VBoxContainer
{
    private readonly Palette _p;
    private readonly EchtStruktogramm _bau;
    private readonly Action<bool> _geaendert;
    private readonly Action<string?>? _gewaehltGeaendert;
    private readonly Zeichnen.StruktogrammBild _bild;
    private readonly Zeichnen.Bildkasten _kasten;
    private readonly LernText _status;
    private readonly VBoxContainer _karte = AppStil.Stapel(8);
    private readonly VBoxContainer _liste = AppStil.Stapel(4);
    private readonly Dictionary<string, Button> _setzen = new(StringComparer.Ordinal);
    private string? _gewaehlt;
    private int _ziel;
    private Vector2? _druck;

    /// <param name="p">Farbwelt (Godot: die App nimmt sie aus den Ressourcen).</param>
    /// <param name="bau">Zeichnung (Core).</param>
    /// <param name="geaendert">Zeichnung geaendert; true = sofort speichern, false = nach kurzer Pause (Text).</param>
    /// <param name="gewaehlt">Gewaehlte Stelle beim Aufbau (die Seite baut sich z. B. bei neuer Breite neu).</param>
    /// <param name="gewaehltGeaendert">Meldet jede neue Wahl, damit sie einen Neuaufbau uebersteht.</param>
    public EchtStruktogrammTeil(Palette p, EchtStruktogramm bau, Action<bool> geaendert, string? gewaehlt = null, Action<string?>? gewaehltGeaendert = null)
    {
        _p = p;
        _bau = bau;
        _geaendert = geaendert;
        _gewaehltGeaendert = gewaehltGeaendert;
        _gewaehlt = bau.IstBlock(gewaehlt) || bau.IstZweig(gewaehlt) ? gewaehlt : null;
        AddThemeConstantOverride("separation", 8);
        SizeFlagsHorizontal = SizeFlags.ExpandFill;
        AddChild(LernTeile.Beschriftung(EchtTexte.Baukasten, p));
        AddChild(new LernText(EchtTexte.StruktogrammAnleitung, AppStil.Klein, false, F("muted")));
        if (bau.Unlesbar)
        {
            AddChild(new LernText(EchtTexte.StruktogrammUnlesbar, AppStil.Klein, true, F("red")));
        }
        var (palette, leiste) = BaukastenBausteine.Leiste();
        foreach (var typ in EchtStruktogramm.Bausteine)
        {
            var knopf = BaukastenBausteine.Knopf(p, EchtStruktogramm.Knopf(typ));
            knopf.Pressed += () => Setzen(typ);
            _setzen[typ] = knopf;
            palette.AddChild(knopf);
        }
        AddChild(leiste);
        Zeichnen.EchtBild.Farbwelt = p;
        _bild = new Zeichnen.StruktogrammBild(bau.Bloecke) { Gewaehlt = _gewaehlt };
        _bild.AccessibilityName = Beschriftungen.Einsetzen(EchtTexte.BildName, EchtTexte.StruktogrammFlaeche);
        _bild.GuiInput += e =>
        {
            // Tippen = Druecken und Loslassen an fast derselben Stelle (kein Ziehen; Finger kommen als Mausereignisse)
            if (e is not InputEventMouseButton { ButtonIndex: MouseButton.Left } m)
            {
                return;
            }
            if (m.Pressed)
            {
                _druck = m.Position;
                return;
            }
            if (_druck is { } druck && Math.Abs(m.Position.X - druck.X) < 12 && Math.Abs(m.Position.Y - druck.Y) < 12)
            {
                Tippen(m.Position);
            }
            _druck = null;
        };
        _kasten = new Zeichnen.Bildkasten(p, _bild);
        AddChild(_kasten);
        _status = new LernText("", AppStil.Klein, true, F("accent")) { Visible = false };
        AddChild(_status);
        AddChild(BaukastenBausteine.Karte(p, _karte));
        AddChild(LernTeile.Beschriftung(EchtTexte.DeineZeichnung, p));
        AddChild(_liste);
        KarteMalen();
        ListeMalen();
    }

    /// <summary>Die Zeichnung zum Speichern (leer = nichts Eigenes).</summary>
    public string Json => _bau.Json();

    private Color F(string n) => AppStil.F(_p, n);

    // -- Bedienung -------------------------------------------------------------------------------------------------------

    private void Setzen(string typ)
    {
        if (_bau.Einfuegen(typ, _gewaehlt, _ziel) is not { } pfad)
        {
            Hinweis(EchtTexte.StruktogrammVoll);
            return;
        }
        Waehlen(pfad, aenderung: true);
        // Text gleich eintippen (Tastatur): Fokus ins Textfeld des neuen Blocks
        TextFokus();
    }

    private void TextFokus() => Callable.From(() => BaukastenBausteine.Nachfahren<TextEdit>(_karte).FirstOrDefault()?.GrabFocus()).CallDeferred();

    private void Tippen(Vector2 punkt)
    {
        if (_bild.Stelle(new Zeichnen.Point(punkt.X, punkt.Y)) is { } stelle)
        {
            Waehlen(stelle.Length == 0 ? null : stelle, aenderung: false);
        }
    }

    private void Waehlen(string? pfad, bool aenderung)
    {
        _gewaehlt = pfad;
        _ziel = 0;
        _gewaehltGeaendert?.Invoke(pfad);
        Hinweis(null);
        if (aenderung)
        {
            Neu(sofort: true);
        }
        else
        {
            _bild.Gewaehlt = pfad;
            KarteMalen();
            ListeMalen();
        }
    }

    /// <summary>Nach einer Aenderung: Bild, Karte und Liste neu, speichern.</summary>
    private void Neu(bool sofort)
    {
        if (!_bau.IstBlock(_gewaehlt) && !_bau.IstZweig(_gewaehlt))
        {
            _gewaehlt = null;
            _gewaehltGeaendert?.Invoke(null);
        }
        _bild.Daten = _bau.Bloecke;
        _bild.Gewaehlt = _gewaehlt;
        KarteMalen();
        ListeMalen();
        _geaendert(sofort);
    }

    /// <summary>Nach einer Text-Aenderung: Bild und Liste neu, die Karte bleibt (Fokus im Feld), speichern nach Pause.</summary>
    private void TextNeu()
    {
        _bild.Daten = _bau.Bloecke;
        ListeMalen();
        _geaendert(false);
    }

    private void Hinweis(string? text)
    {
        _status.Neu(text ?? "");
        _status.Visible = text is not null;
    }

    private async void Entfernen(string pfad)
    {
        var inhalt = _bau.Inhalt(pfad);
        if (inhalt > 0 && _bau.Block(pfad) is { } block)
        {
            var frage = Beschriftungen.Einsetzen(EchtTexte.EntfernenFrage, EchtStruktogramm.Kurz(block), inhalt);
            if (await BaukastenBausteine.Rueckfrage(this, _p, EchtTexte.EntfernenFrageTitel, frage, 1, TrainerTexte.Ja, TrainerTexte.Nein) != 0)
            {
                return;
            }
        }
        if (_bau.Entfernen(pfad))
        {
            _gewaehlt = null;
            _gewaehltGeaendert?.Invoke(null);
            Neu(sofort: true);
        }
    }

    // -- Karte des gewaehlten Blocks --------------------------------------------------------------------------------------

    private void KarteMalen()
    {
        BaukastenBausteine.Leeren(_karte);
        var block = _bau.Block(_gewaehlt);
        var zweig = block is null ? _bau.Zweig(_gewaehlt) : null;
        if (block is null && zweig is null)
        {
            _karte.AddChild(new LernText(EchtTexte.NichtsGewaehltBlock, AppStil.Klein, false, F("muted")));
        }
        else
        {
            _karte.AddChild(new LernText(Beschriftungen.Einsetzen(EchtTexte.Gewaehlt, _bau.Beschreibung(_gewaehlt)), AppStil.Normal, true, F("text")));
            var feldname = block is not null ? EchtStruktogramm.Feldname(block.Typ) : zweig!.Art == EchtStruktogramm.Fall ? EchtTexte.FeldFall : null;
            if (feldname is not null)
            {
                var pfad = _gewaehlt!;
                var feld = BaukastenBausteine.Feld(_p, block?.Text ?? zweig!.Text, feldname, EchtStruktogramm.TextLaenge, text =>
                {
                    if (_bau.Beschriften(pfad, text))
                    {
                        TextNeu();
                    }
                });
                _karte.AddChild(new FeldZeile(Beschriftung(feldname), BaukastenBausteine.Breite(feld, 380)));
            }
        }

        // "Neuer Block kommt …" (Vorgabe: nach dem gewaehlten Block, in einen Zweig ans Ende, sonst ans Ende)
        var ziele = _bau.Ziele(_gewaehlt);
        var auswahl = BaukastenBausteine.Auswahl(_p, ziele, EchtTexte.NeuerBlockKommt);
        auswahl.Selected = Math.Clamp(_ziel, 0, ziele.Count - 1);
        auswahl.ItemSelected += i => _ziel = Math.Max(0, (int)i);
        _karte.AddChild(new FeldZeile(Beschriftung(EchtTexte.NeuerBlockKommt), BaukastenBausteine.Breite(auswahl, 380)));

        if (block is not null || zweig is not null)
        {
            var (knoepfe, reihe) = BaukastenBausteine.Leiste();
            var pfad = _gewaehlt!;
            void Dazu(string text, string name, bool an, Action tun)
            {
                var k = BaukastenBausteine.Knopf(_p, text, name);
                k.Disabled = !an;
                k.Pressed += tun;
                knoepfe.AddChild(k);
            }
            if (block is not null)
            {
                Dazu(EchtTexte.NachOben, EchtTexte.NachOben, _bau.Schiebbar(pfad, -1), () => Schieben(pfad, -1, EchtTexte.NachOben));
                Dazu(EchtTexte.NachUnten, EchtTexte.NachUnten, _bau.Schiebbar(pfad, 1), () => Schieben(pfad, 1, EchtTexte.NachUnten));
                Dazu(EchtTexte.Heraus, EchtTexte.HerausName, _bau.Herausbar(pfad), () =>
                {
                    if (_bau.Heraus(pfad) is { } neu)
                    {
                        _gewaehlt = neu;
                        _gewaehltGeaendert?.Invoke(neu);
                        Neu(sofort: true);
                    }
                });
                Dazu(EchtTexte.Entfernen, EchtTexte.Entfernen, true, () => Entfernen(pfad));
                if (block.Typ == EchtStruktogramm.Fallauswahl)
                {
                    Dazu(EchtTexte.FallNeu, EchtTexte.FallNeu, _bau.FallMoeglich(pfad), () =>
                    {
                        if (_bau.FallNeu(pfad) is { } neu)
                        {
                            Waehlen(neu, aenderung: true);
                            TextFokus();
                        }
                    });
                }
            }
            else if (zweig!.Art == EchtStruktogramm.Fall)
            {
                Dazu(EchtTexte.FallEntfernen, EchtTexte.FallEntfernen, _bau.FallEntfernbar(pfad), () =>
                {
                    if (_bau.FallEntfernen(pfad) is { } neu)
                    {
                        Waehlen(neu, aenderung: true);
                    }
                });
            }
            _karte.AddChild(reihe);
        }
    }

    private void Schieben(string pfad, int richtung, string name)
    {
        if (_bau.Schieben(pfad, richtung) is not { } neu)
        {
            return;
        }
        _gewaehlt = neu;
        _gewaehltGeaendert?.Invoke(neu);
        Neu(sofort: true);
        // Fokus bleibt auf dem gleichen Knopf (Tastatur: mehrmals druecken)
        BaukastenBausteine.KnopfFokus(_karte, name);
    }

    private LernText Beschriftung(string text) => new(text, AppStil.Klein, false, F("text_soft"));

    // -- Liste fuer Screenreader und Tastatur --------------------------------------------------------------------------------

    private void ListeMalen()
    {
        BaukastenBausteine.Leeren(_liste);
        var zeilen = _bau.Zeilen();
        if (zeilen.Count == 0)
        {
            _liste.AddChild(new LernText(EchtTexte.StruktogrammLeer, AppStil.Klein, false, F("muted")));
            return;
        }
        var knoepfe = new List<Button>();
        foreach (var (pfad, zeile, ebene) in zeilen)
        {
            var knopf = BaukastenBausteine.ListenKnopf(_p, zeile, pfad == _gewaehlt, _bau.Beschreibung(pfad));
            knopf.Pressed += () => Waehlen(pfad, aenderung: false);
            var nr = knoepfe.Count;
            knopf.GuiInput += e =>
            {
                // Pfeil hoch/runter wandert durch die Liste und waehlt, Eingabetaste oeffnet den Text (vor dem Knopf selbst wie Tunnel)
                if (e is not InputEventKey { Pressed: true } taste)
                {
                    return;
                }
                if (taste.Keycode is Key.Down or Key.Up)
                {
                    var ziel = nr + (taste.Keycode == Key.Down ? 1 : -1);
                    if (ziel >= 0 && ziel < zeilen.Count)
                    {
                        Waehlen(zeilen[ziel].Pfad, aenderung: false);
                        Callable.From(() => (_liste.GetChildren().OfType<Control>().ElementAtOrDefault(ziel) as MarginContainer)
                            ?.GetChildOrNull<Button>(0)?.GrabFocus()).CallDeferred();
                    }
                    knopf.AcceptEvent();
                }
                else if (taste.Keycode is Key.Enter or Key.KpEnter)
                {
                    Waehlen(pfad, aenderung: false);
                    TextFokus();
                    knopf.AcceptEvent();
                }
            };
            knoepfe.Add(knopf);
            // Einrueckung je Ebene (Margin der App: hoechstens 6 Ebenen je 14)
            var rand = new MarginContainer();
            rand.AddThemeConstantOverride("margin_left", Math.Min(ebene, 6) * 14);
            rand.AddChild(knopf);
            _liste.AddChild(rand);
        }
    }

    // -- Probe (Start-Test) ------------------------------------------------------------------------------------------------

    internal EchtStruktogramm ProbeBau => _bau;

    internal Zeichnen.StruktogrammBild ProbeBild => _bild;

    internal Zeichnen.Bildkasten ProbeKasten => _kasten;

    internal string? ProbeGewaehlt => _gewaehlt;

    internal VBoxContainer ProbeKarte => _karte;

    internal VBoxContainer ProbeListe => _liste;

    internal Button ProbeSetzen(string typ) => _setzen[typ];

    /// <summary>Probe: Stelle waehlen wie mit einem Klick in der Liste.</summary>
    internal void ProbeWaehlen(string? pfad) => Waehlen(pfad, aenderung: false);

    /// <summary>Probe: Ziel "Neuer Block kommt …" setzen (Nummer in <see cref="EchtStruktogramm.Ziele"/>).</summary>
    internal void ProbeZiel(int ziel)
    {
        _ziel = ziel;
        KarteMalen();
    }
}
