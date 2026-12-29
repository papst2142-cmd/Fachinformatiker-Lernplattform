using Godot;
using Lernplattform.Core.Design;
using Lernplattform.Core.Pruefung.Echt;
using Lernplattform.Core.Texte;

namespace Lernplattform.GodotLernen.Seiten;

/// <summary>
/// U3: Zeichen-Baukasten einer Zeichenaufgabe im Lauf wie Views/EchtBaukastenTeil der App (A 0.78.0, Weisung P12-266). Ein Aufbau
/// fuer PC und Handy und fuer alle Eingaben:
/// <list type="bullet">
/// <item>Knopf je Baustein ("Aktion setzen"): der Baustein erscheint an der naechsten freien Stelle (unter dem gewaehlten).</item>
/// <item>Maus und Finger: auf einen Baustein tippen = waehlen, auf ein freies Feld = den gewaehlten dorthin setzen,
/// "Verbinden durch Antippen" und dann das Ziel antippen.</item>
/// <item>Tastatur und Screenreader: Liste "Deine Zeichnung" (je Baustein ein Knopf mit Stelle und "verbunden mit …"), beim
/// gewaehlten Baustein Text, Schluessel, "Nach links/rechts/oben/unten", "Verbinden mit" (Auswahl) und je Verbindung
/// Bedingung, Kardinalitaet und "entfernen".</item>
/// </list>
/// Alle Aenderungen laufen ueber <see cref="EchtBaukasten"/> (Core); der Rueckruf <c>geaendert</c> meldet die Zeichnung zum Speichern
/// (sofort, bei Texten nach einer kurzen Pause).
/// </summary>
internal sealed partial class EchtBaukastenTeil : VBoxContainer
{
    private readonly Palette _p;
    private readonly EchtBaukasten _bau;
    private readonly Action<bool> _geaendert;
    private readonly Action<string?>? _gewaehltGeaendert;
    private readonly Zeichnen.DiagrammBild _bild;
    private readonly Zeichnen.Bildkasten _kasten;
    private readonly LernText _status;
    private readonly VBoxContainer _karte = AppStil.Stapel(8);
    private readonly VBoxContainer _liste = AppStil.Stapel(6);
    private readonly Dictionary<string, Button> _setzen = new(StringComparer.Ordinal);
    // A 1.8.0 Klasse/Use-Case: Knoepfe der Leiste, die vom gewaehlten Baustein abhaengen
    private readonly Button? _attributNeu;
    private readonly Button? _methodeNeu;
    private readonly Button? _verbindenLeiste;
    private string? _gewaehlt;
    private bool _verbinden;
    private Vector2? _druck;

    /// <param name="p">Farbwelt (Godot: die App nimmt sie aus den Ressourcen).</param>
    /// <param name="bau">Zeichnung (Core).</param>
    /// <param name="geaendert">Zeichnung geaendert; true = sofort speichern, false = nach kurzer Pause (Text).</param>
    /// <param name="gewaehlt">Gewaehlter Baustein beim Aufbau (die Seite baut sich z. B. bei neuer Breite neu).</param>
    /// <param name="gewaehltGeaendert">Meldet jede neue Wahl, damit sie einen Neuaufbau uebersteht.</param>
    public EchtBaukastenTeil(Palette p, EchtBaukasten bau, Action<bool> geaendert, string? gewaehlt = null, Action<string?>? gewaehltGeaendert = null)
    {
        _p = p;
        _bau = bau;
        _geaendert = geaendert;
        _gewaehltGeaendert = gewaehltGeaendert;
        _gewaehlt = bau.Element(gewaehlt)?.Id;
        AddThemeConstantOverride("separation", 8);
        SizeFlagsHorizontal = SizeFlags.ExpandFill;
        AddChild(LernTeile.Beschriftung(EchtTexte.Baukasten, p));
        AddChild(new LernText(EchtTexte.BaukastenAnleitung, AppStil.Klein, false, F("muted")));
        if (bau.Unlesbar)
        {
            AddChild(new LernText(EchtTexte.ZeichnungUnlesbar, AppStil.Klein, true, F("red")));
        }
        var (palette, leiste) = BaukastenBausteine.Leiste();
        foreach (var typ in EchtZeichnung.Bausteine[bau.Art])
        {
            var knopf = BaukastenBausteine.Knopf(p, Beschriftungen.Einsetzen(EchtTexte.BausteinSetzen, EchtZeichnung.Baustein(typ)));
            knopf.Pressed += () => Setzen(typ);
            _setzen[typ] = knopf;
            palette.AddChild(knopf);
        }
        if (bau.MitBeziehungen)
        {
            // A 1.8.0 (Bilder P12-232 02 und 03): "Attribut hinzufügen", "Methode hinzufügen" (Klasse) und "Verbinden …"
            if (bau.Art == EchtZeichnung.Klasse)
            {
                _attributNeu = BaukastenBausteine.Knopf(p, EchtTexte.AttributNeu);
                _attributNeu.Pressed += () => ZeileNeu(methode: false);
                _methodeNeu = BaukastenBausteine.Knopf(p, EchtTexte.MethodeNeu);
                _methodeNeu.Pressed += () => ZeileNeu(methode: true);
                palette.AddChild(_attributNeu);
                palette.AddChild(_methodeNeu);
            }
            _verbindenLeiste = BaukastenBausteine.Knopf(p, EchtTexte.VerbindenLeiste);
            _verbindenLeiste.Pressed += () =>
            {
                _verbinden = !_verbinden;
                KarteMalen();
                Hinweis(null);
            };
            palette.AddChild(_verbindenLeiste);
        }
        AddChild(leiste);
        Zeichnen.EchtBild.Farbwelt = p;
        _bild = new Zeichnen.DiagrammBild(bau.Diagramm, raster: true) { Gewaehlt = _gewaehlt };
        _bild.AccessibilityName = Beschriftungen.Einsetzen(EchtTexte.BildName, EchtTexte.Zeichenflaeche + ": " + EchtZeichnung.Name(bau.Art));
        _bild.GuiInput += e =>
        {
            // Tippen = Druecken und Loslassen an fast derselben Stelle (Finger kommen als Mausereignisse)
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

    // -- Bedienung ------------------------------------------------------------------------------

    private void Setzen(string typ)
    {
        if (_bau.Setzen(typ, _gewaehlt) is not { } id)
        {
            Hinweis(EchtTexte.RasterVoll);
            return;
        }
        _verbinden = false;
        Waehlen(id, aenderung: true);
        // Text gleich eintippen (Tastatur): Fokus ins Textfeld des neuen Bausteins
        if (EchtBaukasten.MitText(typ) && BaukastenBausteine.Nachfahren<TextEdit>(_karte).FirstOrDefault() is { } feld)
        {
            Callable.From(() =>
            {
                if (IsInstanceValid(feld))
                {
                    feld.GrabFocus();
                }
            }).CallDeferred();
        }
    }

    private void Tippen(Vector2 punkt)
    {
        if (_bild.Feld(new Zeichnen.Point(punkt.X, punkt.Y)) is not { } feld)
        {
            return;
        }
        var ziel = _bau.An(feld.X, feld.Y);
        if (_verbinden && _gewaehlt is { } von)
        {
            _verbinden = false;
            if (ziel is not null && ziel.Id != von)
            {
                Verbinden(von, ziel.Id);
            }
            else
            {
                KarteMalen();
                Hinweis(null);
            }
            return;
        }
        if (ziel is not null)
        {
            Waehlen(ziel.Id, aenderung: false);
        }
        else if (_gewaehlt is { } id && !_bau.IstFest(id))
        {
            if (_bau.Verschieben(id, feld.X, feld.Y))
            {
                Neu(sofort: true);
            }
        }
        else
        {
            Waehlen(null, aenderung: false);
        }
    }

    private void Verbinden(string von, string nach)
    {
        var fehler = _bau.Verbinden(von, nach);
        Neu(sofort: fehler is null);
        Hinweis(fehler);
    }

    private void Waehlen(string? id, bool aenderung)
    {
        _gewaehlt = id;
        _gewaehltGeaendert?.Invoke(id);
        _verbinden = false;
        Hinweis(null);
        if (aenderung)
        {
            Neu(sofort: true);
        }
        else
        {
            _bild.Gewaehlt = id;
            KarteMalen();
            ListeMalen();
        }
    }

    /// <summary>Nach einer Aenderung: Bild, Karte und Liste neu, speichern.</summary>
    private void Neu(bool sofort)
    {
        if (_bau.Element(_gewaehlt) is null)
        {
            _gewaehlt = null;
        }
        _bild.Daten = _bau.Diagramm;
        _bild.Gewaehlt = _gewaehlt;
        KarteMalen();
        ListeMalen();
        _geaendert(sofort);
    }

    /// <summary>Nach einer Text-Aenderung: Bild und Liste neu, die Karte bleibt (Fokus im Feld), speichern nach Pause.</summary>
    private void TextNeu()
    {
        _bild.Daten = _bau.Diagramm;
        ListeMalen();
        _geaendert(false);
    }

    private void Hinweis(string? text)
    {
        var zeigen = text ?? (_verbinden && _bau.Element(_gewaehlt) is { } e
            ? Beschriftungen.Einsetzen(EchtTexte.VerbindenHinweis, EchtZeichnung.Bezeichnung(_bau.Diagramm, e)) : null);
        _status.Neu(zeigen ?? "");
        _status.Visible = zeigen is not null;
    }

    /// <summary>A 1.8.0: neue Attribut- oder Methodenzeile an der gewaehlten Klasse, Fokus in ihr Feld.</summary>
    private void ZeileNeu(bool methode)
    {
        if (_gewaehlt is not { } id || _bau.ZeileHinzufuegen(id, methode) is not { } nummer)
        {
            return;
        }
        Neu(sofort: true);
        var name = Beschriftungen.Einsetzen(methode ? EchtTexte.MethodeNr : EchtTexte.AttributNr, nummer + 1);
        Callable.From(() => BaukastenBausteine.Nachfahren<TextEdit>(_karte).FirstOrDefault(t => t.AccessibilityName == name)?.GrabFocus()).CallDeferred();
    }

    /// <summary>A 1.8.0: Knoepfe der Leiste je nach Wahl (Attribut/Methode nur an einer eigenen Klasse, Verbinden mit Wahl).</summary>
    private void LeisteStand()
    {
        var e = _bau.Element(_gewaehlt);
        var eigeneKlasse = e is { Typ: "klasse" } && !_bau.IstFest(e.Id);
        if (_attributNeu is not null)
        {
            _attributNeu.Disabled = !(eigeneKlasse && e!.AttributZeilen.Count < EchtZeichnung.ZeilenMax);
        }
        if (_methodeNeu is not null)
        {
            _methodeNeu.Disabled = !(eigeneKlasse && e!.MethodenZeilen.Count < EchtZeichnung.ZeilenMax);
        }
        if (_verbindenLeiste is not null)
        {
            _verbindenLeiste.Disabled = e is null;
            var text = _verbinden ? EchtTexte.VerbindenAbbrechen : EchtTexte.VerbindenLeiste;
            _verbindenLeiste.Text = text;
            _verbindenLeiste.AccessibilityName = text;
        }
    }

    // -- Karte des gewaehlten Bausteins ---------------------------------------------------------------

    private void KarteMalen()
    {
        BaukastenBausteine.Leeren(_karte);
        LeisteStand();
        if (_bau.Element(_gewaehlt) is not { } e)
        {
            _karte.AddChild(new LernText(EchtTexte.NichtsGewaehlt, AppStil.Klein, false, F("muted")));
            return;
        }
        var d = _bau.Diagramm;
        var fest = _bau.IstFest(e.Id);
        _karte.AddChild(AppStil.Text(Beschriftungen.Einsetzen(EchtTexte.Gewaehlt, _bau.Name(e)), AppStil.Normal, true, F("text")));
        if (fest)
        {
            _karte.AddChild(new LernText(EchtTexte.Fest, AppStil.Klein, false, F("muted")));
        }
        else
        {
            if (EchtBaukasten.MitText(e.Typ) && _bau.MitBeziehungen)
            {
                // A 1.8.0 (Bilder P12-232): "Name", bei der Klasse Attribut- und Methodenzeilen mit "Entfernen"
                var feld = BaukastenBausteine.Feld(_p, e.Text, EchtTexte.NameFeld, EchtBaukasten.TextLaenge, text =>
                {
                    if (_bau.Beschriften(e.Id, text))
                    {
                        TextNeu();
                    }
                });
                _karte.AddChild(new FeldZeile(Beschriftung(EchtTexte.NameFeld), BaukastenBausteine.Breite(feld, 380)));
                if (e.Typ == "klasse")
                {
                    KlassenZeilen(e, methode: false);
                    KlassenZeilen(e, methode: true);
                }
            }
            else if (EchtBaukasten.MitText(e.Typ))
            {
                _karte.AddChild(LernTeile.Beschriftung(EchtTexte.BausteinText, _p));
                _karte.AddChild(BaukastenBausteine.Feld(_p, e.Text, EchtTexte.BausteinText, EchtBaukasten.TextLaenge, text =>
                {
                    if (_bau.Beschriften(e.Id, text))
                    {
                        TextNeu();
                    }
                }));
            }
            if (e.Typ == "attribut")
            {
                var schluessel = PruefTeile.Haken(_p, EchtTexte.SchluesselAttribut, AppStil.Normal, "text_soft", e.Schluessel);
                schluessel.Toggled += an =>
                {
                    if (_bau.Schluessel(e.Id, an))
                    {
                        Neu(sofort: true);
                    }
                };
                _karte.AddChild(schluessel);
            }
            var (schieben, reihe) = BaukastenBausteine.Leiste();
            foreach (var (text, dx, dy) in new[] { (EchtTexte.NachLinks, -1, 0), (EchtTexte.NachRechts, 1, 0), (EchtTexte.NachOben, 0, -1),
                (EchtTexte.NachUnten, 0, 1) })
            {
                var knopf = BaukastenBausteine.Knopf(_p, text);
                knopf.Disabled = !(_bau.An(e.X + dx, e.Y + dy) is null && e.X + dx >= 0 && e.Y + dy >= 0
                    && e.X + dx < EchtZeichnung.RasterBreite && e.Y + dy < EchtZeichnung.RasterHoehe && _bau.Passt(e.Typ, e.X + dx, e.Y + dy));
                knopf.Pressed += () =>
                {
                    if (_bau.Element(e.Id) is { } jetzt && _bau.Verschieben(e.Id, jetzt.X + dx, jetzt.Y + dy))
                    {
                        Neu(sofort: true);
                        // Fokus bleibt auf dem gleichen Knopf (Tastatur: mehrmals druecken)
                        BaukastenBausteine.KnopfFokus(_karte, text);
                    }
                };
                schieben.AddChild(knopf);
            }
            _karte.AddChild(reihe);
        }

        // Verbinden: durch Antippen (Maus, Finger) oder ueber die Auswahl (Tastatur, Screenreader)
        var antippen = BaukastenBausteine.Knopf(_p, _verbinden ? EchtTexte.VerbindenAbbrechen : EchtTexte.VerbindenTippen);
        antippen.Pressed += () =>
        {
            _verbinden = !_verbinden;
            KarteMalen();
            Hinweis(null);
        };
        _karte.AddChild(antippen);
        var andere = d.Elemente.Where(x => x.Id != e.Id && _bau.VerbindungenVon(e.Id).All(v => v.Von != x.Id && v.Nach != x.Id))
            .OrderBy(x => x.Y).ThenBy(x => x.X).ToList();
        if (andere.Count > 0)
        {
            _karte.AddChild(LernTeile.Beschriftung(EchtTexte.VerbindenMit, _p));
            var auswahl = BaukastenBausteine.Auswahl(_p, andere.Select(x => _bau.Name(x)).ToList(), EchtTexte.VerbindenMit);
            auswahl.Selected = 0;
            // A 1.8.0: Art der Beziehung waehlen (gerichtete Arten zeigen vom gewaehlten Baustein zum Ziel)
            var arten = _bau.MitBeziehungen ? EchtZeichnung.Beziehungen[_bau.Art] : [];
            var art = _bau.MitBeziehungen ? BaukastenBausteine.Auswahl(_p, arten.Select(EchtZeichnung.Beziehung).ToList(), EchtTexte.ArtDerBeziehung) : null;
            if (art is not null)
            {
                art.Selected = 0;
            }
            var verbinden = BaukastenBausteine.Knopf(_p, EchtTexte.Verbinden);
            verbinden.Pressed += () =>
            {
                if (auswahl.Selected >= 0 && auswahl.Selected < andere.Count)
                {
                    if (art is not null && art.Selected >= 0)
                    {
                        var fehler = _bau.Verbinden(e.Id, andere[auswahl.Selected].Id, arten[art.Selected]);
                        Neu(sofort: fehler is null);
                        Hinweis(fehler);
                    }
                    else
                    {
                        Verbinden(e.Id, andere[auswahl.Selected].Id);
                    }
                }
            };
            _karte.AddChild(auswahl);
            if (art is not null)
            {
                _karte.AddChild(LernTeile.Beschriftung(EchtTexte.ArtDerBeziehung, _p));
                _karte.AddChild(art);
                _karte.AddChild(new LernText(_bau.Art == EchtZeichnung.Klasse ? EchtTexte.RichtungKlasse : EchtTexte.RichtungUseCase,
                    AppStil.Klein, false, F("muted")));
            }
            _karte.AddChild(verbinden);
        }

        var verbindungen = _bau.VerbindungenVon(e.Id);
        if (verbindungen.Count > 0)
        {
            _karte.AddChild(LernTeile.Beschriftung(EchtTexte.Verbindungen, _p));
        }
        foreach (var v in verbindungen)
        {
            var anderer = d.Element(v.Von == e.Id ? v.Nach : v.Von);
            var name = EchtZeichnung.Bezeichnung(d, anderer);
            var zeile = AppStil.Stapel(4);
            if (_bau.MitBeziehungen)
            {
                zeile.AddChild(new LernText(EchtZeichnung.BeziehungAus(d, e, v), AppStil.Klein, true, F("text_soft")));
                BeziehungBearbeiten(zeile, d, e, v, anderer);
            }
            else
            {
                var muster = _bau.Art == EchtZeichnung.Er ? EchtTexte.LinieZu : v.Von == e.Id ? EchtTexte.PfeilZu : EchtTexte.PfeilVon;
                zeile.AddChild(new LernText(Beschriftungen.Einsetzen(muster, name), AppStil.Klein, true, F("text_soft")));
            }
            if (_bau.BedingungMoeglich(v))
            {
                var titel = Beschriftungen.Einsetzen(EchtTexte.Bedingung, EchtZeichnung.Bezeichnung(d, d.Element(v.Nach)));
                zeile.AddChild(BaukastenBausteine.Feld(_p, v.Text, titel, EchtBaukasten.TextLaenge, text =>
                {
                    if (_bau.Bedingung(v.Von, v.Nach, text))
                    {
                        TextNeu();
                    }
                }));
            }
            if (_bau.KardinalitaetMoeglich(v))
            {
                var entitaet = d.Element(d.Element(v.Von).Typ == "entitaet" ? v.Von : v.Nach);
                var titel = Beschriftungen.Einsetzen(EchtTexte.Kardinalitaet, EchtZeichnung.Bezeichnung(d, entitaet));
                List<string> werte = ["", .. EchtZeichnung.Kardinalitaeten];
                var kard = BaukastenBausteine.Auswahl(_p, werte.Select(w => w.Length == 0 ? EchtTexte.OhneKardinalitaet : w).ToList(), titel);
                kard.Selected = Math.Max(0, werte.IndexOf(v.Kard));
                kard.ItemSelected += i =>
                {
                    if (i >= 0 && _bau.Kardinalitaet(v.Von, v.Nach, werte[(int)i]))
                    {
                        _bild.Daten = _bau.Diagramm;
                        ListeMalen();
                        _geaendert(true);
                    }
                };
                zeile.AddChild(LernTeile.Beschriftung(titel, _p));
                zeile.AddChild(kard);
            }
            if (!_bau.IstFesteVerbindung(v))
            {
                var trennen = BaukastenBausteine.Knopf(_p, Beschriftungen.Einsetzen(EchtTexte.VerbindungEntfernen, name));
                trennen.Pressed += () =>
                {
                    if (_bau.Trennen(v.Von, v.Nach))
                    {
                        Neu(sofort: true);
                    }
                };
                zeile.AddChild(trennen);
            }
            // Border Padding 0,4,0,0 der App
            var rand = new MarginContainer();
            rand.AddThemeConstantOverride("margin_top", 4);
            rand.AddChild(zeile);
            _karte.AddChild(rand);
        }
        if (!fest)
        {
            var entfernen = BaukastenBausteine.Knopf(_p, EchtTexte.BausteinEntfernen);
            entfernen.Pressed += () =>
            {
                if (_bau.Entfernen(e.Id))
                {
                    _gewaehlt = null;
                    Neu(sofort: true);
                }
            };
            _karte.AddChild(entfernen);
        }
    }

    /// <summary>A 1.8.0: Attribut- oder Methodenzeilen einer eigenen Klasse (Feld und "Entfernen" je Zeile, dann "hinzufügen").</summary>
    private void KlassenZeilen(EchtElement e, bool methode)
    {
        var zeilen = methode ? e.MethodenZeilen : e.AttributZeilen;
        for (var i = 0; i < zeilen.Count; i++)
        {
            var nummer = i;
            var name = Beschriftungen.Einsetzen(methode ? EchtTexte.MethodeNr : EchtTexte.AttributNr, nummer + 1);
            var feld = BaukastenBausteine.Feld(_p, zeilen[i].Trim(), name, EchtBaukasten.TextLaenge, text =>
            {
                if (_bau.ZeileSetzen(e.Id, methode, nummer, text))
                {
                    TextNeu();
                }
            });
            var weg = BaukastenBausteine.Knopf(_p, EchtTexte.Entfernen, Beschriftungen.Einsetzen(EchtTexte.ZeileEntfernen, name));
            weg.Pressed += () =>
            {
                if (_bau.ZeileEntfernen(e.Id, methode, nummer))
                {
                    Neu(sofort: true);
                }
            };
            // DockPanel der App: Feld fuellt, "Entfernen" rechts mit 8 Abstand, zusammen 460 breit (waechst mit der Schrift)
            var reihe = new HBoxContainer();
            reihe.AddThemeConstantOverride("separation", 8);
            feld.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            weg.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            reihe.AddChild(feld);
            reihe.AddChild(weg);
            _karte.AddChild(new FeldZeile(Beschriftung(methode ? EchtTexte.Methode : EchtTexte.Attribut), BaukastenBausteine.Breite(reihe, 460)));
        }
        var neu = BaukastenBausteine.Knopf(_p, methode ? EchtTexte.MethodeNeu : EchtTexte.AttributNeu);
        neu.Disabled = zeilen.Count >= EchtZeichnung.ZeilenMax;
        neu.Pressed += () => ZeileNeu(methode);
        _karte.AddChild(neu);
    }

    /// <summary>A 1.8.0: Art, Richtung und Multiplizitaeten einer eigenen Beziehung (die der Vorgabe bleiben, wie sie sind).</summary>
    private void BeziehungBearbeiten(VBoxContainer zeile, EchtDiagramm d, EchtElement e, EchtVerbindung v, EchtElement anderer)
    {
        if (!_bau.ArtFest(v))
        {
            var arten = _bau.ArtenZwischen(v.Von, v.Nach);
            var titel = Beschriftungen.Einsetzen(EchtTexte.ArtZu, EchtZeichnung.Bezeichnung(d, anderer));
            var art = BaukastenBausteine.Auswahl(_p, arten.Select(EchtZeichnung.Beziehung).ToList(), titel);
            art.Selected = Math.Max(0, arten.ToList().IndexOf(v.Typ));
            art.ItemSelected += i =>
            {
                if (i >= 0 && i < arten.Count && arten[(int)i] != v.Typ)
                {
                    var fehler = _bau.ArtSetzen(v.Von, v.Nach, arten[(int)i]);
                    Neu(sofort: fehler is null);
                    Hinweis(fehler);
                }
            };
            zeile.AddChild(LernTeile.Beschriftung(titel, _p));
            zeile.AddChild(art);
            if (EchtZeichnung.Gerichtet(v.Typ))
            {
                var umkehren = BaukastenBausteine.Knopf(_p, Beschriftungen.Einsetzen(EchtTexte.Umkehren, EchtZeichnung.Bezeichnung(d, anderer)));
                umkehren.Pressed += () =>
                {
                    var fehler = _bau.Umkehren(v.Von, v.Nach);
                    Neu(sofort: fehler is null);
                    Hinweis(fehler);
                };
                zeile.AddChild(umkehren);
            }
        }
        if (!_bau.MultMoeglich(v))
        {
            return;
        }
        // Multiplizitaet erst am gewaehlten Baustein, dann am anderen Ende
        foreach (var (ende, amVon) in new[] { (e, v.Von == e.Id), (anderer, v.Von == anderer.Id) })
        {
            var titel = Beschriftungen.Einsetzen(EchtTexte.MultAn, EchtZeichnung.Bezeichnung(d, ende));
            List<string> werte = ["", .. EchtZeichnung.Multiplizitaeten];
            var jetzt = amVon ? v.MultVon : v.MultNach;
            var wahl = BaukastenBausteine.Auswahl(_p, werte.Select(w => w.Length == 0 ? EchtTexte.OhneKardinalitaet : w).ToList(), titel);
            wahl.Selected = Math.Max(0, werte.IndexOf(jetzt));
            wahl.Disabled = _bau.MultFest(v, amVon);
            wahl.ItemSelected += i =>
            {
                if (i >= 0 && _bau.MultSetzen(v.Von, v.Nach, amVon, werte[(int)i]))
                {
                    _bild.Daten = _bau.Diagramm;
                    ListeMalen();
                    _geaendert(true);
                }
                else if (i >= 0 && werte[(int)i] != jetzt)
                {
                    Hinweis(EchtTexte.KompositionGanzes);
                }
            };
            zeile.AddChild(new FeldZeile(Beschriftung(titel), BaukastenBausteine.Breite(wahl, 160)));
        }
    }

    private LernText Beschriftung(string text) => new(text, AppStil.Klein, false, F("text_soft"));

    // -- Liste fuer Screenreader und Tastatur ---------------------------------------------------------

    private void ListeMalen()
    {
        BaukastenBausteine.Leeren(_liste);
        foreach (var grenze in EchtZeichnung.GrenzeText(_bau.Diagramm))
        {
            _liste.AddChild(new LernText(grenze, AppStil.Klein, false, F("text_soft")));
        }
        var zeilen = _bau.Zeilen();
        if (zeilen.Count == 0)
        {
            _liste.AddChild(new LernText(EchtTexte.ZeichnungLeer, AppStil.Klein, false, F("muted")));
            return;
        }
        foreach (var (id, zeile) in zeilen)
        {
            var knopf = BaukastenBausteine.ListenKnopf(_p, zeile, id == _gewaehlt, zeile);
            knopf.Pressed += () => Waehlen(id, aenderung: false);
            _liste.AddChild(knopf);
        }
    }

    // -- Probe (Start-Test) ---------------------------------------------------------------------------

    internal EchtBaukasten ProbeBau => _bau;

    internal Zeichnen.DiagrammBild ProbeBild => _bild;

    internal Zeichnen.Bildkasten ProbeKasten => _kasten;

    internal string? ProbeGewaehlt => _gewaehlt;

    internal VBoxContainer ProbeKarte => _karte;

    internal VBoxContainer ProbeListe => _liste;

    internal Button ProbeSetzen(string typ) => _setzen[typ];

    /// <summary>Probe: Baustein waehlen wie mit einem Klick in der Liste.</summary>
    internal void ProbeWaehlen(string? id) => Waehlen(id, aenderung: false);
}

/// <summary>
/// Gemeinsame Bausteine der Zeichen-Baukaesten (<see cref="EchtBaukastenTeil"/>, <see cref="EchtStruktogrammTeil"/>) als Nachbau der
/// Avalonia-Bausteine, die die App dort nimmt: Knopf (LernTeile.Knopf mit Rand 8 rechts und unten in der Leiste), TextBox mit Umbruch
/// ohne Eingabetaste (TextEdit), ComboBox mit Stretch (OptionButton), Fluent-Button der Liste, Karte und Rueckfrage mit Vorgabe.
/// </summary>
internal static class BaukastenBausteine
{
    /// <summary>LernTeile.Knopf der App (nicht betont) mit Namen fuer den Screenreader; allein in einem Stapel links buendig.</summary>
    public static Button Knopf(Palette p, string text, string? name = null)
    {
        var k = LernTeile.Knopf(text, false, p);
        k.AccessibilityName = name ?? text;
        k.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin;
        Umbrechen(k);
        return k;
    }

    /// <summary>
    /// Knopf der App bricht seinen Text um (TextBlock mit Wrap), wenn er breiter als der Platz waere (z. B. "Verbindung zu Aktion „…“
    /// entfernen" am Handy). Godot-Knoepfe brechen nicht um und machen die Karte breiter als das Fenster: allein in einem Stapel kommt der
    /// Knopf darum in eine <see cref="KnopfHuelle"/> (in einer Leiste mit Umbruch bleibt er, wie er ist).
    /// </summary>
    private static void Umbrechen(Button k) => k.Ready += () => Callable.From(() =>
    {
        // aufgeschoben: waehrend der Stapel seine Kinder einhaengt, darf er keins abgeben
        if (GodotObject.IsInstanceValid(k) && k.GetParent() is VBoxContainer stapel)
        {
            var stelle = k.GetIndex();
            var huelle = new KnopfHuelle(k);
            stapel.RemoveChild(k);
            huelle.AddChild(k);
            stapel.AddChild(huelle);
            stapel.MoveChild(huelle, stelle);
        }
    }).CallDeferred();

    /// <summary>WrapPanel der App mit Knoepfen (Margin 0,0,8,8): Abstand 8 zwischen den Knoepfen und 8 unter der letzten Reihe.</summary>
    public static (HFlowContainer Reihe, MarginContainer Huelle) Leiste()
    {
        var reihe = AppStil.Umbruch(8, 8);
        var huelle = new MarginContainer();
        huelle.AddThemeConstantOverride("margin_bottom", 8);
        huelle.AddChild(reihe);
        return (reihe, huelle);
    }

    /// <summary>Border der App um die Karte des gewaehlten Bausteins: card_alt, Rand 1 border, Ecken 12, innen 12/10.</summary>
    public static PanelContainer Karte(Palette p, Control inhalt)
    {
        var k = new PanelContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        k.AddThemeStyleboxOverride("panel", AppStil.Kasten(AppStil.F(p, "card_alt"), AppStil.F(p, "border"), 1, 12, 12, 10));
        k.AddChild(inhalt);
        return k;
    }

    /// <summary>
    /// TextBox der App (TextWrapping Wrap, ohne AcceptsReturn, MaxLength, Flaeche card, Schrift text): Godot-TextEdit, das mit dem
    /// Text waechst; die Eingabetaste bricht keine Zeile um, eingefuegte Zeilenumbrueche und Zeichen ueber der Hoechstlaenge fallen
    /// weg. <paramref name="geaendert"/> bekommt jeden neuen Text (nicht den Anfangstext).
    /// </summary>
    public static TextEdit Feld(Palette p, string text, string name, int laenge, Action<string> geaendert)
    {
        var feld = PruefTeile.Mitwachsend(p, name, text, 32, 420);
        var rand = p.Hell ? new Color(0, 0, 0, 0.45f) : new Color(1, 1, 1, 0.45f);
        foreach (var n in (string[])["normal", "read_only"])
        {
            feld.AddThemeStyleboxOverride(n, AppStil.Kasten(AppStil.F(p, "card"), rand, 1, 4, 10, 5));
        }
        feld.AddThemeStyleboxOverride("focus", AppStil.Kasten(AppStil.F(p, "card"), AppStil.F(p, "accent"), 2, 4, 9, 4));
        feld.ScrollFitContentHeight = false;
        feld.GuiInput += e =>
        {
            if (e is InputEventKey { Pressed: true, Keycode: Key.Enter or Key.KpEnter })
            {
                feld.AcceptEvent();
            }
        };
        var vorher = text;
        feld.TextChanged += () =>
        {
            var roh = feld.Text;
            var sauber = roh.Replace("\r", "", StringComparison.Ordinal).Replace("\n", "", StringComparison.Ordinal);
            if (sauber.Length > laenge)
            {
                sauber = sauber[..laenge];
            }
            if (sauber != roh)
            {
                feld.Text = sauber;
                feld.SetCaretLine(0);
                feld.SetCaretColumn(sauber.Length);
            }
            if (sauber == vorher)
            {
                return;
            }
            vorher = sauber;
            geaendert(sauber);
        };
        return feld;
    }

    /// <summary>
    /// ComboBox der App (HorizontalAlignment Stretch, Flaeche card, Schrift text, Eintraege umbrechend): OptionButton ueber die ganze
    /// Breite, Rand und Pfeil wie die Themenliste.
    /// </summary>
    public static OptionButton Auswahl(Palette p, IReadOnlyList<string> eintraege, string name)
    {
        var liste = LernTeile.Themenliste(p, name);
        liste.CustomMinimumSize = new Vector2(0, 32);
        liste.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        liste.FitToLongestItem = false;
        liste.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        var rand = p.Hell ? new Color(0, 0, 0, 0.6f) : new Color(1, 1, 1, 0.6f);
        AppStil.Flaechen(liste, AppStil.Kasten(AppStil.F(p, "card"), rand, 1, 4, 11, 5), null, p);
        foreach (var e in eintraege)
        {
            liste.AddItem(e);
        }
        return liste;
    }

    /// <summary>Feste Breite bei Stufe Normal, waechst mit der Schrift (Breite der App), nie breiter als der Platz (FW9).</summary>
    public static Control Breite(Control feld, int basis)
    {
        feld.CustomMinimumSize = new Vector2(0, feld.CustomMinimumSize.Y);
        return new FesteBreite(feld, basis);
    }

    /// <summary>
    /// Knopf der Liste "Deine Zeichnung" (Fluent-Button: Flaeche card_alt, Ecken 4, innen 10/6, ganze Breite, Text links und
    /// umbrechend, Klein; gewaehlt fett in accent, sonst text_soft).
    /// </summary>
    public static Button ListenKnopf(Palette p, string zeile, bool gewaehlt, string name)
    {
        var k = new Button
        {
            Text = zeile, AccessibilityName = name, Alignment = HorizontalAlignment.Left, AutowrapMode = TextServer.AutowrapMode.WordSmart,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, MouseDefaultCursorShape = Control.CursorShape.PointingHand,
        };
        AppStil.Schrift(k, AppStil.Klein, gewaehlt);
        AppStil.Flaechen(k, AppStil.Kasten(AppStil.F(p, "card_alt"), Colors.Transparent, 1, 4, 10, 6), null, p);
        AppStil.SchriftFarbe(k, AppStil.F(p, gewaehlt ? "accent" : "text_soft"));
        return k;
    }

    /// <summary>Children.Clear der App: Kinder heraus und freigeben.</summary>
    public static void Leeren(Node behaelter)
    {
        foreach (var c in behaelter.GetChildren())
        {
            behaelter.RemoveChild(c);
            c.QueueFree();
        }
    }

    /// <summary>LogischeNachfahren der App: alle Nachfahren eines Typs in Baumfolge.</summary>
    public static IEnumerable<T> Nachfahren<T>(Node wurzel) where T : Node
    {
        foreach (var c in wurzel.GetChildren())
        {
            if (c is T t)
            {
                yield return t;
            }
            foreach (var n in Nachfahren<T>(c))
            {
                yield return n;
            }
        }
    }

    /// <summary>Nach dem Neuaufbau den eingeschalteten Knopf mit diesem Namen fokussieren (Tastatur: mehrmals druecken).</summary>
    public static void KnopfFokus(Node wurzel, string name) => Callable.From(() =>
    {
        if (GodotObject.IsInstanceValid(wurzel))
        {
            Nachfahren<Button>(wurzel).FirstOrDefault(b => b.AccessibilityName == name && !b.Disabled)?.GrabFocus();
        }
    }).CallDeferred();

    /// <summary>Dialog.Rueckfrage der App: Knopf <paramref name="vorgabe"/> hat den Fokus (Eingabetaste waehlt ihn).</summary>
    public static Task<int> Rueckfrage(Node wirt, Palette p, string titel, string text, int vorgabe, params string[] knoepfe) =>
        Dialoge.Zeigen(wirt, p, titel, AppStil.Text(text, AppStil.Normal, false, AppStil.F(p, "text")), knoepfe, liste =>
        {
            if (vorgabe > 0 && vorgabe < liste.Count)
            {
                // Dialoge fokussiert danach den ersten Knopf (aufgeschoben); die Vorgabe kommt einen Schritt spaeter
                var k = liste[vorgabe];
                Callable.From(() => k.CallDeferred(Control.MethodName.GrabFocus, true)).CallDeferred();
            }
        });
}

/// <summary>
/// Breite(basis) der App in einer <see cref="FeldZeile"/>: das Feld ist <c>basis</c> breit bei Stufe Normal (waechst mit der Schrift),
/// hoechstens so breit wie die Zeile (BisZumRand der App, FW9). Die Mindestbreite ist diese Breite, damit die Zeile wie die App
/// entscheidet, ob Beschriftung und Feld nebeneinander passen.
/// </summary>
internal sealed partial class FesteBreite : Container
{
    private readonly Control _kind;
    private readonly int _basis;
    private Control? _eltern;

    public FesteBreite(Control kind, int basis)
    {
        _kind = kind;
        _basis = basis;
        kind.SizeFlagsHorizontal = SizeFlags.Fill;
        SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        MouseFilter = MouseFilterEnum.Pass;
        AddChild(kind);
    }

    public override Vector2 _GetMinimumSize()
    {
        var wunsch = RechnerTeile.Breite(_basis);
        var platz = _eltern is not null && IsInstanceValid(_eltern) && _eltern.Size.X > 0 ? _eltern.Size.X : wunsch;
        return new Vector2(Math.Min(wunsch, platz), _kind.GetCombinedMinimumSize().Y);
    }

    public override void _Notification(int what)
    {
        switch (what)
        {
            case (int)NotificationParented:
                _eltern = GetParent() as Control;
                if (_eltern is not null)
                {
                    _eltern.Resized += UpdateMinimumSize;
                }
                break;
            case (int)NotificationUnparented:
                if (_eltern is not null && IsInstanceValid(_eltern))
                {
                    _eltern.Resized -= UpdateMinimumSize;
                }
                _eltern = null;
                break;
            case (int)NotificationSortChildren:
                FitChildInRect(_kind, new Rect2(Vector2.Zero, Size));
                break;
        }
    }
}

/// <summary>
/// Haelt einen Knopf wie die App: so breit wie sein Text, solange er passt (links), sonst ueber die ganze Breite mit umbrochenem Text;
/// die Huelle selbst verlangt keine Breite (der Knopf macht die Karte nie breiter als das Fenster).
/// </summary>
internal sealed partial class KnopfHuelle : Container
{
    private readonly Button _knopf;

    public KnopfHuelle(Button knopf)
    {
        _knopf = knopf;
        SizeFlagsHorizontal = SizeFlags.ExpandFill;
        MouseFilter = MouseFilterEnum.Pass;
    }

    private (float Breite, float Hoehe, bool Umbruch) Mass(float platz)
    {
        var stil = _knopf.GetThemeStylebox("normal");
        var schrift = _knopf.GetThemeFont("font");
        var groesse = _knopf.GetThemeFontSize("font_size");
        var randX = stil.GetMargin(Side.Left) + stil.GetMargin(Side.Right);
        var randY = stil.GetMargin(Side.Top) + stil.GetMargin(Side.Bottom);
        var natuerlich = schrift.GetStringSize(_knopf.Text, HorizontalAlignment.Left, -1, groesse).X + randX;
        if (platz <= 0 || natuerlich <= platz)
        {
            return (Mathf.Max(natuerlich, _knopf.CustomMinimumSize.X), 0, false);
        }
        var text = schrift.GetMultilineStringSize(_knopf.Text, HorizontalAlignment.Center, Mathf.Max(1, platz - randX), groesse, -1,
            TextServer.LineBreakFlag.WordBound | TextServer.LineBreakFlag.Mandatory).Y;
        return (platz, Mathf.Max(_knopf.CustomMinimumSize.Y, text + randY), true);
    }

    public override Vector2 _GetMinimumSize()
    {
        var (_, hoehe, umbruch) = Mass(Size.X);
        return new Vector2(0, umbruch ? hoehe : _knopf.GetCombinedMinimumSize().Y);
    }

    public override void _Notification(int what)
    {
        if (what == NotificationResized)
        {
            UpdateMinimumSize();
            return;
        }
        if (what != NotificationSortChildren)
        {
            return;
        }
        var (breite, hoehe, umbruch) = Mass(Size.X);
        var art = umbruch ? TextServer.AutowrapMode.WordSmart : TextServer.AutowrapMode.Off;
        if (_knopf.AutowrapMode != art)
        {
            _knopf.AutowrapMode = art;
        }
        FitChildInRect(_knopf, new Rect2(0, 0, breite, umbruch ? hoehe : _knopf.GetCombinedMinimumSize().Y));
    }
}
