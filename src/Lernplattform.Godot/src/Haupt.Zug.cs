using Godot;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel;

/// <summary>
/// Phase 3 Welle 3a T3 (Plan P3, Teil P3-Z): Zug, Stundenzug und Schranke im Godot-Spiel zeichnen. Rechnen tun Engine und Kern im
/// Takt (<see cref="BewegtTakt"/>: <c>StadtSpiel.ZugTakt</c> mit Stundenzug, <c>Schranken.Weiter</c>); hier stehen nur die Haken
/// der Schnittstelle T0 (<see cref="BewegtZugNeu"/>, <see cref="BewegtZugZeichnen"/>, <see cref="BewegtZugWeg"/>):
/// <list type="bullet">
/// <item>je Wagen eine Gruppe (ein Stueck, Lage aus <see cref="ZugAnsicht.WagenLagen"/>), Zuglicht nachts kommt mit der Nachtmarke im
/// Netz wie in der App;</item>
/// <item>je Laenge des Schrankenbaums eine Gruppe (alle Baeume der Stadt), dazu die Lichter dunkel, leuchtend am Tag und leuchtend
/// in der Nacht (je eine Gruppe; sichtbar ist hoechstens eine der beiden leuchtenden);</item>
/// <item>die Ebene der Zugszene "Zug nach ..." (Ab- und Aufblenden, zwei Zeilen, Balken) wie <c>SpielSeite.Zug.cs</c>; sie faengt
/// waehrend der Szene jedes Tippen und Klicken ab.</item>
/// </list>
/// Je Bild keine neuen Objekte (Lagen in festen Feldern, Texte nur bei Aenderung).
/// </summary>
public partial class Haupt
{
    /// <summary>Breite des Balkens beim Ab- und Aufblenden (wie die App, Punkte).</summary>
    public const double ZugBalkenBreite = 320;

    private ZugAnsicht? _zugAnsicht;
    private ZugAnsicht? _zugVorab;
    private BewegtGruppe?[] _zugWagen = [];
    private BewegtGruppe?[] _zugBaeume = [];
    private BewegtGruppe? _zugLichtAnTag;
    private BewegtGruppe? _zugLichtAnNacht;
    private bool _zugNacht;
    private BewegtGruppe? _zugLichtAus;
    private CanvasLayer? _zugEbene;
    private ColorRect? _zugDunkel;
    private Control? _zugMitte;
    private Godot.Label? _zugOben;
    private Godot.Label? _zugUnten;
    private ColorRect? _zugBalken;
    private ColorRect? _zugBalkenFuellung;

    partial void BewegtZugNeu(BewegtTakt takt)
    {
        // GU-16: im Strang des Oeffnens schon gerechnet (nur fuer genau diese Szene), sonst wie bisher hier
        var a = _zugVorab is { } z && ReferenceEquals(z.Szene, takt.Szene) ? z : new ZugAnsicht(takt.Szene);
        _zugVorab = null;
        _zugAnsicht = a;
        GD.Print($"Zug-Ebenen: Paare vorher {a.EbenenPaareVorher}, nachher {a.Wagen.Sum(ZugEbenen.Paare)}");
        _zugWagen = new BewegtGruppe?[a.Wagen.Count];
        for (var k = 0; k < a.Wagen.Count; k++)
        {
            _zugWagen[k] = BewegtGruppeAnlegen("Zug" + k, a.Wagen[k], 1);
        }
        _zugBaeume = new BewegtGruppe?[a.Baeume.Count];
        for (var g = 0; g < a.Baeume.Count; g++)
        {
            _zugBaeume[g] = BewegtGruppeAnlegen("Schrankenbaum" + g, a.Baeume[g], a.BaumHoechstens(g));
        }
        _zugLichtAnTag = BewegtGruppeAnlegen("SchrankenLichtAnTag", a.LichterAnTag, a.LichterHoechstens);
        _zugLichtAnNacht = BewegtGruppeAnlegen("SchrankenLichtAnNacht", a.LichterAnNacht, a.LichterHoechstens);
        _zugLichtAus = BewegtGruppeAnlegen("SchrankenLichtAus", a.LichterAus, a.LichterHoechstens);
    }

    partial void BewegtZugZeichnen(BewegtTakt takt)
    {
        if (_zugAnsicht is not { } a)
        {
            return;
        }
        a.Rechnen(takt);
        ZeigenAlle(_zugWagen, a);
        for (var g = 0; g < _zugBaeume.Length; g++)
        {
            Zeigen(_zugBaeume[g], a.BaumLagen(g));
        }
        // tags hellrot, nachts rot leuchtend (Entwurf v2): Nachtanteil des gesetzten Lichts (im Spiel nach der Spieluhr, P12-790 C2)
        if (_d is not null)
        {
            _zugNacht = (_lichtSpiel ?? _d.LichtUm(_minute))[4] >= ZugAnsicht.NachtAb;
        }
        Zeigen(_zugNacht ? _zugLichtAnNacht : _zugLichtAnTag, a.AnLagen);
        Zeigen(_zugNacht ? _zugLichtAnTag : _zugLichtAnNacht, []);
        Zeigen(_zugLichtAus, a.AusLagen);
        ZugEbeneSetzen(takt.Spiel);
    }

    partial void BewegtZugWeg()
    {
        // die Gruppen raeumt BewegtEntfernen weg
        _zugAnsicht = null;
        _zugWagen = [];
        _zugBaeume = [];
        _zugLichtAnTag = null;
        _zugLichtAnNacht = null;
        _zugLichtAus = null;
        if (_zugEbene is not null)
        {
            _zugEbene.QueueFree();
            _zugEbene = null;
        }
    }

    private static void ZeigenAlle(BewegtGruppe?[] wagen, ZugAnsicht a)
    {
        var lagen = a.WagenLagen;
        for (var k = 0; k < wagen.Length; k++)
        {
            if (wagen[k] is not { } g)
            {
                continue;
            }
            if (k < lagen.Length)
            {
                g.Setzen(0, lagen[k]);
                g.Zeigen(1);
            }
            else
            {
                g.Zeigen(0);
            }
        }
    }

    private static void Zeigen(BewegtGruppe? g, ReadOnlySpan<System.Numerics.Matrix4x4> lagen)
    {
        if (g is null)
        {
            return;
        }
        var n = Math.Min(lagen.Length, g.Hoechstens);
        for (var i = 0; i < n; i++)
        {
            g.Setzen(i, lagen[i]);
        }
        g.Zeigen(n);
    }

    /// <summary>Je Bild: Ebene der Zugszene zeigen, solange sie laeuft (Deckung, Texte, Balken), sonst verstecken.</summary>
    private void ZugEbeneSetzen(Lernplattform.Core.Spiel.Probe.StadtSpiel? spiel)
    {
        var aktiv = spiel is { ZugszeneAktiv: true };
        if (!aktiv)
        {
            if (_zugEbene is not null)
            {
                _zugEbene.Visible = false;
            }
            return;
        }
        ZugEbeneAnlegen();
        _zugEbene!.Visible = true;
        if (spiel!.ZugBlende is { } b)
        {
            _zugDunkel!.Color = new Color(0, 0, 0, (float)b.Deckung);
            TextSetzen(_zugOben!, b.Oben);
            TextSetzen(_zugUnten!, b.Unten);
            _zugUnten!.Visible = b.Unten.Length > 0;
            _zugBalkenFuellung!.Size = new Vector2((float)(ZugBalkenBreite * Math.Clamp(b.Balken, 0, 1)) * TafelMassstab, Px(8));
            _zugBalken!.Visible = true;
            // die Schrift wird mit dem Bild dunkel bzw. hell (wie die App: voll lesbar, sobald es dunkel ist)
            _zugMitte!.Modulate = new Color(1, 1, 1, (float)Math.Clamp(b.Deckung * 1.6, 0, 1));
        }
        else
        {
            _zugDunkel!.Color = new Color(0, 0, 0, 0);
            TextSetzen(_zugOben!, "");
            TextSetzen(_zugUnten!, "");
            _zugUnten!.Visible = false;
            _zugBalken!.Visible = false;
        }
    }

    private static void TextSetzen(Godot.Label l, string text)
    {
        if (l.Text != text)
        {
            l.Text = text;
        }
    }

    /// <summary>Die Ebene der Zugszene einmal anlegen (wie <c>SpielSeite.ZugEbeneAnlegen</c>: Farben, Groessen, Balken 320 x 8).</summary>
    private void ZugEbeneAnlegen()
    {
        if (_zugEbene is not null)
        {
            return;
        }
        var hell = Color.Color8(245, 240, 250);
        _zugEbene = new CanvasLayer { Layer = 5, Name = "Zugszene", Visible = false };
        // faengt Tippen und Klicken ab (kein Schritt waehrend der Szene), beim Blenden schwarz mit der Deckung der Szene
        _zugDunkel = new ColorRect { Color = new Color(0, 0, 0, 0), MouseFilter = Control.MouseFilterEnum.Stop };
        _zugDunkel.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        _zugEbene.AddChild(_zugDunkel);
        var mitte = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center, MouseFilter = Control.MouseFilterEnum.Ignore };
        mitte.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        mitte.AddThemeConstantOverride("separation", (int)MathF.Round(Px(6)));
        _zugOben = new Godot.Label { HorizontalAlignment = HorizontalAlignment.Center, AutowrapMode = TextServer.AutowrapMode.WordSmart };
        _zugOben.AddThemeFontOverride("font", SchriftArt(true));
        _zugOben.AddThemeFontSizeOverride("font_size", Pt(22));
        _zugOben.AddThemeColorOverride("font_color", hell);
        _zugUnten = new Godot.Label { HorizontalAlignment = HorizontalAlignment.Center, AutowrapMode = TextServer.AutowrapMode.WordSmart };
        _zugUnten.AddThemeFontOverride("font", SchriftArt(false));
        _zugUnten.AddThemeFontSizeOverride("font_size", Pt(14));
        _zugUnten.AddThemeColorOverride("font_color", hell);
        var balkenRand = new CenterContainer { MouseFilter = Control.MouseFilterEnum.Ignore, CustomMinimumSize = new Vector2(0, Px(14 + 8)) };
        _zugBalken = new ColorRect
        {
            Color = Color.Color8(70, 60, 90),
            CustomMinimumSize = new Vector2(Px(ZugBalkenBreite), Px(8)),
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        _zugBalkenFuellung = new ColorRect { Color = Color.Color8(34, 211, 238), Size = new Vector2(0, Px(8)), MouseFilter = Control.MouseFilterEnum.Ignore };
        _zugBalken.AddChild(_zugBalkenFuellung);
        balkenRand.AddChild(_zugBalken);
        mitte.AddChild(_zugOben);
        mitte.AddChild(_zugUnten);
        mitte.AddChild(balkenRand);
        _zugMitte = mitte;
        _zugEbene.AddChild(mitte);
        AddChild(_zugEbene);
    }
}
