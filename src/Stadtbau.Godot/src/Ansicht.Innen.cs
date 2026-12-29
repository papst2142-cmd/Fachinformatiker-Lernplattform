using System.Diagnostics;
using System.Globalization;
using Godot;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Stadtbau;
using Lernplattform.GodotTeil;
using Stadtbau.Core;

namespace Stadtbau.GodotWerkzeug;

/// <summary>
/// S 0.83.0 Schritt 3 (Weisung P12-994/999/1007, WG-08 Abschnitt 2 „Innenraum“): der Innenraum in 3D im Godot-Werkzeug. Geoeffnet
/// wird er mit einem Doppelklick auf ein Haus (wie bisher in der 3D-Ansicht) oder mit „In 3D ansehen“ in der Kopfleiste. Gebaut wird
/// er wie bisher genau so, wie das Spiel ihn beim Betreten baut (<see cref="Innen3D.Bauen"/>, Stadtbau.Core), und gezeichnet mit
/// derselben Godot-Zeichnung des Innenraums wie das Godot-Spiel (<see cref="InnenAnsicht"/>, per Compile Include): immer Tageslicht,
/// Waende zur Kamera halb durchsichtig. Maus und Finger gehen an <see cref="InnenDreiAblauf"/> (dieselbe Auswertung wie die bisherige
/// Innenraum-3D-Ansicht), jeder Schritt an <see cref="InnenAblauf"/> (derselbe Verlauf wie der Grundriss). Leisten mit denselben Woertern:
/// links Ort und Katalog zum Setzen, rechts „Ausgewähltes Stück“ (Drehen, Kopie, Löschen), unten +, −, „Zurück“, „immer hell“, Etage.
/// Keine Figur (Nico P12-996): freie Kamera. Personen zeigt das Godot-Werkzeug noch nicht (sie sind Figuren des Godot-Spiels).
/// </summary>
public partial class Ansicht : IInnenBild
{
    private InnenAblauf? _innenGrund;
    private InnenDreiAblauf? _innenDrei;
    private string? _innenOrt;
    private Innen3D.Ergebnis? _innenLetzt;
    private readonly StadtSzene.Vorrat _innenVorrat = new();
    private Task<Innen3D.Ergebnis>? _innenBau;
    private Task<Innen3D.Ergebnis?>? _innenVorwaerm;
    private int _innenWunsch, _innenGebaut = -1, _innenBauWunsch;
    private long _innenAenderung;
    private double _innenRechenMs;
    private Kamera? _kStadt, _kInnen;
    private string? _innenKameraOrt;
    private Node3D? _innenKnoten;
    private InnenAnsicht? _innenAnsicht;
    private ShaderMaterial? _innenMat, _innenMatDurch;
    private readonly Dictionary<InnenWand, MeshInstance3D> _innenWaende = [];
    private readonly HashSet<InnenWand> _innenDurch = [];
    private static readonly Color InnenHintergrund = new(0.16f, 0.13f, 0.22f);
    private Control _innenLinks = null!, _innenRechts = null!, _innenKamera = null!;
    private Label _innenStatus = null!, _innenHinweis = null!, _innenBedienung = null!;
    private VBoxContainer _innenAuswahl = null!;
    private OptionButton _ortWahl = null!, _innenEtage = null!;
    private Button _innen3DKnopf = null!;
    private HBoxContainer _innenEtageZeile = null!;
    private bool _innenEtageFuellt;

    /// <summary>Ist der Innenraum in 3D offen?</summary>
    internal bool InnenOffen => _innenOrt is not null;

    /// <summary>Zeit von der letzten Aenderung (oder dem Oeffnen) bis zum gebauten Raum in ms (Messung, -1 = noch keine).</summary>
    internal double InnenMs { get; private set; } = -1;

    Kamera? IInnenBild.Kamera => _kInnen;

    float IInnenBild.Breite => GetViewport().GetVisibleRect().Size.X;

    float IInnenBild.Hoehe => GetViewport().GetVisibleRect().Size.Y;

    Innenraum? IInnenBild.Innen => _innenLetzt?.Innen;

    void IInnenBild.AnfordernBild()
    {
    }

    void IInnenBild.NeuZeichnen() => _zeichen?.QueueRedraw();

    void IInnenBild.FigurTippen(double x, double y)
    {
        // P12-996: im Godot-Werkzeug gibt es keine Figur
    }

    // ---- Oeffnen und Schliessen ------------------------------------------------------------------------

    /// <summary>Innenraum (oder Etage „ort@k“) in 3D oeffnen; die Stadt bleibt gebaut, ihre Kamera bleibt.</summary>
    internal void InnenOeffnen(string ort)
    {
        // S 0.84.0: auch die Raeume des Spiels („spiel:…“, nur ansehen), wie „Räume des Spiels“ des bisherigen Werkzeugs
        var spielRaum = SpielRaeume.Ist(ort);
        if (_projekt is not { } p || EntwurfOffen || !(spielRaum ? p.SpielRaum(ort) is not null : p.GibtInnenort(ort)))
        {
            return;
        }
        if (Innen3D.Nicht(ort) is { } grund)
        {
            Melden(grund);
            return;
        }
        if (_innenOrt is null)
        {
            _kStadt = _k;
        }
        if (_teil is { } teil)
        {
            _innenGrund = teil.Innen(ort);
            _innenDrei = InnenDreiFuer(_innenGrund);
        }
        else if (_innenGrund is null)
        {
            _innenGrund = new InnenAblauf();
            _innenGrund.Gemeldet += Melden;
            _innenDrei = new InnenDreiAblauf(_innenGrund, this) { Zurueck = a => Callable.From(a).CallDeferred() };
            _innenGrund.AuswahlGeaendert += InnenAuswahlZeigen;
        }
        _innenOrt = ort;
        if (!spielRaum)
        {
            p.Ort = ort;
        }
        _innenGrund!.Zeigen(p, ort);
        _innenAenderung = Stopwatch.GetTimestamp();
        _innenWunsch++;
        InnenEtagenFuellen();
        InnenLeistenZeigen();
        LeistenZeigen();
        InnenAuswahlZeigen();
        InnenBauen();
        Melden(Texte.Innen3DKnopf + ": " + (spielRaum ? p.SpielRaumName(ort) : p.OrtName(ort)));
    }

    /// <summary>
    /// S 0.83.0 (Weisung P12-1008, Ursache Messpunkt „Innenraum 3D öffnen“ 2,8-4,2 s gegen 400 ms): beim ersten Raum musste das
    /// Werkzeug das Spiel draussen (Ansicht3D, fuer Spielstand, Grafik und Geschaefte des Raums) erst bauen, mit kaltem Programmcode
    /// (das bisherige Werkzeug ist vorab uebersetzt, ReadyToRun; der Godot-Teil nicht). Gemessen: zweites Oeffnen 331 ms. Darum baut
    /// das Werkzeug gleich nach dem Laden einer Stadt im Hintergrund das Spiel mit dem ersten Raum, der in 3D geht; das erste
    /// Oeffnen nimmt es (oder wartet auf den Rest). Aendert sich draussen etwas, baut Innen3D.Bauen das Spiel wie bisher neu.
    /// </summary>
    private void InnenVorwaermen()
    {
        _innenVorwaerm = null;
        if (_projekt is not { } p || p.Innenorte.FirstOrDefault(o => Innen3D.Nicht(o) is null) is not { } ort)
        {
            return;
        }
        var auftrag = Innen3D.Vorbereiten(p, ort);
        _innenVorwaerm = Task.Run(() =>
        {
            try
            {
                var uhr = Stopwatch.StartNew();
                var e = Innen3D.Bauen(auftrag, null, _innenVorrat);
                GD.Print(string.Create(CultureInfo.InvariantCulture, $"INNENRAUM vorgewaermt ({ort}) in {uhr.Elapsed.TotalMilliseconds:0} ms"));
                return (Innen3D.Ergebnis?)e;
            }
            catch (Exception f) when (f is InvalidDataException or InvalidOperationException)
            {
                // nur Vorwaermen: der echte Bau beim Oeffnen zeigt den Fehler wie bisher
                return null;
            }
        });
    }

    /// <summary>„Zurück“: zur Stadt (ihre Kamera wie vorher).</summary>
    internal void InnenSchliessen()
    {
        if (_innenOrt is null)
        {
            return;
        }
        _innenOrt = null;
        _innenBau = null;
        _innenGrund = null;
        _innenDrei = null;
        InnenAbbauen();
        _innenLetzt = null;
        _innenKameraOrt = null;
        _kInnen = null;
        _k = _kStadt;
        _kStadt = null;
        _sonne.Visible = _g.Variante == 3;
        LichtSetzen();
        InnenLeistenZeigen();
        LeistenZeigen();
        Melden(Texte.Innen3DZurueck);
    }

    /// <summary>Aenderung am Projekt: im offenen Innenraum neu bauen (der neueste Stand gewinnt).</summary>
    private void InnenProjektGeaendert()
    {
        if (_innenOrt is null)
        {
            return;
        }
        _innenWunsch++;
        _innenAenderung = Stopwatch.GetTimestamp();
        _innenDrei?.StandGeaendert();
        InnenAuswahlZeigen();
        InnenEtagenFuellen();
        InnenBauen();
    }

    private void InnenBauen()
    {
        if (_projekt is not { } p || _innenOrt is not { } ort || _innenBau is not null || _innenGebaut == _innenWunsch)
        {
            return;
        }
        var auftrag = Innen3D.Vorbereiten(p, ort);
        var vorher = _innenLetzt;
        var warm = vorher is null ? _innenVorwaerm : null;
        _innenBauWunsch = _innenWunsch;
        InnenStatus(Texte.Innen3DBaut);
        _innenBau = Task.Run(async () =>
        {
            var uhr = Stopwatch.StartNew();
            // erster Raum nach dem Oeffnen: das vorgewaermte Spiel (nur gleich, wenn draussen nichts geaendert ist; sonst baut
            // Innen3D.Bauen es neu, wie ohne Vorwaermen)
            if (warm is not null)
            {
                await ((Task)warm).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
                vorher = warm.IsCompletedSuccessfully ? warm.Result : null;
            }
            var e = Innen3D.Bauen(auftrag, vorher, _innenVorrat);
            _innenRechenMs = uhr.Elapsed.TotalMilliseconds;
            return e;
        });
    }

    /// <summary>Je Bild: ist der Raum fertig, ihn in diesem Bild aufbauen (im selben Raum bleibt die Kamera).</summary>
    private void InnenPruefen()
    {
        if (_innenBau is not { IsCompleted: true } t)
        {
            return;
        }
        _innenBau = null;
        if (_innenOrt is not { } ort)
        {
            return;
        }
        _innenGebaut = _innenBauWunsch;
        if (t.IsFaulted)
        {
            var fehler = t.Exception?.InnerException;
            if (fehler is not InvalidDataException)
            {
                _ordner.FehlerEinmal("Innenraum 3D (Godot)", t.Exception);
            }
            GD.PrintErr("STADTBAU_GODOT_FEHLER Innenraum bauen: " + fehler);
            InnenStatus(fehler is InvalidDataException ? fehler.Message : Texte.Innen3DFehler);
        }
        else
        {
            var e = t.Result;
            _innenLetzt = e;
            e.Spiel.Ansehen(e.Innen, e.Figur.X, e.Figur.Y, e.Figur.Z);
            InnenAbbauen();
            InnenAufbauen(e.Spiel);
            // S 0.50.0 (Weisung P12-234): nach einem Bauschritt im selben Raum bleibt die Kamera, wo sie war; ein anderer Raum oder
            // eine andere Etage beginnt an der Stelle der Figur (wie bisher, nur ohne Figur)
            if (_innenKameraOrt != ort || _kInnen is null)
            {
                // Weisung P12-1009 F6: ohne Figur auf den ganzen Raum (Mitte, Abstand nach der Raumgroesse wie SpielKamera.Drinnen).
                // Vorher Setzen(Figur.X, Figur.Y): Y ist die Hoehe, nicht die Tiefe; das Ziel lag am Rand und der Raum nur oben rechts.
                InnenGanz();
                _innenKameraOrt = ort;
            }
            _k = _kInnen;
            InnenStatus("");
            InnenMs = Stopwatch.GetElapsedTime(_innenAenderung).TotalMilliseconds;
            GD.Print(string.Create(CultureInfo.InvariantCulture, $"INNENRAUM {ort} gebaut in {InnenMs:0} ms (davon Rechnen {_innenRechenMs:0} ms, Stadt neu {e.SpielNeu}), Waende {_innenWaende.Count}"));
            _innenDrei?.StandGeaendert();
        }
        InnenBauen();
    }

    /// <summary>Die Kamera auf den ganzen Raum.</summary>
    private void InnenGanz()
    {
        if (_innenLetzt is not { } e)
        {
            return;
        }
        _kInnen = SpielKamera.Drinnen(e.Innen.Breite, e.Innen.Tiefe, false);
        _kInnen.ZielY = 0f;
        _k = _kInnen;
        _innenDrei?.StandGeaendert();
    }

    private void InnenStatus(string text)
    {
        _innenStatus.Text = text;
        if (_teil is not null && text.Length > 0)
        {
            Melden(text);
        }
    }

    // ---- Zeichnung des Raums (wie Haupt.Innenraum.cs des Godot-Spiels) ---------------------------------

    private void InnenAufbauen(StadtSpiel spiel)
    {
        if (_stadtShader is null || _materialien.Count == 0 || InnenAnsicht.Fuer(spiel) is not { } ansicht)
        {
            return;
        }
        _innenAnsicht = ansicht;
        _innenKnoten = new Node3D { Name = "Innenraum", Position = new Vector3(0, InnenAnsicht.Tiefe, 0) };
        AddChild(_innenKnoten);
        _innenMat ??= InnenMaterial(0f);
        _innenMatDurch ??= InnenMaterial(1f);
        InnenNetz(ansicht.Grund(), _innenMat);
        foreach (var (wand, ecken, indizes) in ansicht.Waende())
        {
            if (InnenNetz((ecken, indizes), _innenMat) is { } mi)
            {
                _innenWaende[wand] = mi;
            }
        }
        InnenNetz(ansicht.TuerBlaetter(new Dictionary<int, TuerOffen>()), _innenMat);
    }

    private void InnenAbbauen()
    {
        _innenKnoten?.QueueFree();
        _innenKnoten = null;
        _innenAnsicht = null;
        _innenWaende.Clear();
        _innenDurch.Clear();
    }

    /// <summary>Je Bild im Innenraum: Licht fest auf Tag, Hintergrund, Auge der Shader, Waende zur Kamera halb durchsichtig.</summary>
    private void InnenTakt()
    {
        if (_innenAnsicht is not { } ansicht || _kInnen is not { } k)
        {
            return;
        }
        _umgebung.Environment.BackgroundColor = InnenHintergrund;
        _umgebung.Environment.FogLightColor = InnenHintergrund;
        _umgebung.Environment.GlowEnabled = false;
        _sonne.Visible = false;
        var auge = _kamera.GlobalPosition;
        foreach (var m in (ShaderMaterial?[])[_innenMat, _innenMatDurch])
        {
            m?.SetShaderParameter("uAugeX", auge.X);
            m?.SetShaderParameter("uAugeY", auge.Y);
            m?.SetShaderParameter("uAugeZ", auge.Z);
        }
        // dieselbe Regel wie im Spiel ohne seine Spielkamera (Messlauf): Auge in Koordinaten des Kerns, Ziel der Kamera statt Figur
        ansicht.Durchsichtig(new System.Numerics.Vector3(auge.X, auge.Y - InnenAnsicht.Tiefe, auge.Z), k.ZielX, k.ZielZ, false, _innenDurch);
        foreach (var (wand, mi) in _innenWaende)
        {
            mi.MaterialOverride = _innenDurch.Contains(wand) ? _innenMatDurch : _innenMat;
        }
    }

    /// <summary>Material des Innenraums: Shader der Stadt mit ihren Texturen, Licht fest auf Tag (wie das Godot-Spiel).</summary>
    private ShaderMaterial InnenMaterial(float durch)
    {
        var m = (ShaderMaterial)_materialien[0].Duplicate();
        m.Shader = _stadtShader;
        var tag = Tageslicht.Tag;
        m.SetShaderParameter("uHell", (_g.Variante != 2 ? DunkelFaktor : 1f) * tag.Hell);
        m.SetShaderParameter("uTag", tag.Hell);
        m.SetShaderParameter("uTonR", tag.Ton.X);
        m.SetShaderParameter("uTonG", tag.Ton.Y);
        m.SetShaderParameter("uTonB", tag.Ton.Z);
        m.SetShaderParameter("uNacht", tag.Nacht);
        m.SetShaderParameter("uDunst", 0f);
        m.SetShaderParameter("uDurch", durch);
        m.SetShaderParameter("uWasserAn", 0f);
        m.SetShaderParameter("uKarteAn", 0f);
        m.SetShaderParameter("uSchattenAn", 0f);
        m.SetShaderParameter("uZeit", 0f);
        var keine = new Vector4[22];
        Array.Fill(keine, new Vector4(0f, -100f, 0f, 0f));
        m.SetShaderParameter("uLampen", keine);
        return m;
    }

    private MeshInstance3D? InnenNetz((float[] Ecken, int[] Indizes) n, ShaderMaterial material)
    {
        var anzahl = n.Ecken.Length / Lernplattform.Core.Spiel.Probe.Netz.Zahlen;
        if (anzahl == 0 || n.Indizes.Length == 0 || _innenKnoten is null)
        {
            return null;
        }
        var lage = new Vector3[anzahl];
        var normale = new Vector3[anzahl];
        var farbe = new float[anzahl * 3];
        for (var e = 0; e < anzahl; e++)
        {
            var o = e * Lernplattform.Core.Spiel.Probe.Netz.Zahlen;
            lage[e] = new Vector3(n.Ecken[o], n.Ecken[o + 1], n.Ecken[o + 2]);
            var nv = new Vector3(n.Ecken[o + 3], n.Ecken[o + 4], n.Ecken[o + 5]);
            normale[e] = nv.LengthSquared() > 1e-12f ? nv.Normalized() : Vector3.Up;
            farbe[e * 3] = n.Ecken[o + 6];
            farbe[(e * 3) + 1] = n.Ecken[o + 7];
            farbe[(e * 3) + 2] = n.Ecken[o + 8];
        }
        var arrays = new Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays.Eintragen(Mesh.ArrayType.Vertex, lage);
        arrays.Eintragen(Mesh.ArrayType.Normal, normale);
        arrays.Eintragen(Mesh.ArrayType.Custom0, farbe);
        arrays.Eintragen(Mesh.ArrayType.Index, n.Indizes);
        var mesh = new ArrayMesh();
        var format = (Mesh.ArrayFormat)((long)Mesh.ArrayCustomFormat.RgbFloat << (int)Mesh.ArrayFormat.FormatCustom0Shift);
        NetzFelder.Flaeche(mesh, Mesh.PrimitiveType.Triangles, arrays, format);
        var mi = new MeshInstance3D { Mesh = mesh, MaterialOverride = material, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        _innenKnoten.AddChild(mi);
        return mi;
    }

    // ---- Leisten --------------------------------------------------------------------------------------

    private void InnenLeistenBauen(Theme thema, float sk)
    {
        Button Knopf(string text, string tipp, Action a, Container wohin)
        {
            var k = new Button { Text = text, TooltipText = tipp, FocusMode = Control.FocusModeEnum.None, CustomMinimumSize = new Vector2(0, 44) * sk };
            k.Pressed += a;
            wohin.AddChild(k);
            return k;
        }

        // ---- Kopfleiste: Ort und „In 3D ansehen“ ----
        _ortWahl = new OptionButton { CustomMinimumSize = new Vector2(220, 40) * sk, FocusMode = Control.FocusModeEnum.None, TooltipText = Texte.Ort + ": " + Texte.TippOrt };
        _kopfReihe.AddChild(_ortWahl);
        _kopfReihe.MoveChild(_ortWahl, _entwerfenKnopf.GetIndex() + 1);
        _innen3DKnopf = new Button { Text = Texte.Innen3DKnopf, TooltipText = Texte.Innen3DTipp, FocusMode = Control.FocusModeEnum.None };
        _innen3DKnopf.Pressed += () =>
        {
            if (_ortWahl.Selected >= 0 && _ortWahl.GetItemMetadata(_ortWahl.Selected).AsString() is { Length: > 0 } ort)
            {
                InnenOeffnen(ort);
            }
        };
        _kopfReihe.AddChild(_innen3DKnopf);
        _kopfReihe.MoveChild(_innen3DKnopf, _ortWahl.GetIndex() + 1);
        OrteFuellen();

        // ---- links: Katalog ----
        var links = new PanelContainer { Theme = thema, Visible = false };
        links.SetAnchorsPreset(Control.LayoutPreset.LeftWide);
        links.OffsetRight = 300 * sk;
        _oberflaeche.AddChild(links);
        _innenLinks = links;
        var rollen = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        links.AddChild(rollen);
        var spalte = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        rollen.AddChild(spalte);
        spalte.AddChild(new Label { Text = Texte.Katalog, TooltipText = Texte.TippKatalog, ThemeTypeVariation = "HeaderSmall", MouseFilter = Control.MouseFilterEnum.Pass });
        _innenHinweis = new Label { Text = Texte.KatalogHinweis, AutowrapMode = TextServer.AutowrapMode.WordSmart, Modulate = new Color(1, 1, 1, 0.75f) };
        spalte.AddChild(_innenHinweis);
        var de = CultureInfo.GetCultureInfo("de-DE");
        foreach (var gruppe in InnenKatalog.Teile.GroupBy(t => t.Gruppe))
        {
            var liste = new HFlowContainer { Visible = gruppe.Key == "Regale" };
            var kopf = new Button { Text = (liste.Visible ? "▾ " : "▸ ") + gruppe.Key, TooltipText = Texte.TippGruppe(gruppe.Key), ToggleMode = true, ButtonPressed = liste.Visible,
                FocusMode = Control.FocusModeEnum.None, Alignment = HorizontalAlignment.Left, CustomMinimumSize = new Vector2(0, 44) * sk };
            kopf.Toggled += an =>
            {
                liste.Visible = an;
                kopf.Text = (an ? "▾ " : "▸ ") + gruppe.Key;
            };
            spalte.AddChild(kopf);
            spalte.AddChild(liste);
            foreach (var teil in gruppe.OrderBy(t => t.Name, StringComparer.Create(de, false)))
            {
                var typ = teil.Typ;
                Knopf(teil.Name, teil.Name + " setzen", () => InnenSetzenWaehlen(typ), liste);
            }
        }

        // ---- rechts: Ausgewähltes Stück ----
        var rechts = new PanelContainer { Theme = thema, Visible = false };
        rechts.SetAnchorsPreset(Control.LayoutPreset.TopRight);
        rechts.OffsetLeft = -300 * sk;
        rechts.GrowHorizontal = Control.GrowDirection.Begin;
        _oberflaeche.AddChild(rechts);
        _innenRechts = rechts;
        _innenAuswahl = new VBoxContainer();
        Rollbar(rechts, _innenAuswahl);

        // ---- unten: Kamera-Karte des Innenraums ----
        var karte = new PanelContainer { Theme = thema, Visible = false };
        karte.SetAnchorsPreset(Control.LayoutPreset.CenterBottom);
        karte.GrowHorizontal = Control.GrowDirection.Both;
        karte.GrowVertical = Control.GrowDirection.Begin;
        _oberflaeche.AddChild(karte);
        _innenKamera = karte;
        var spalteK = new VBoxContainer { CustomMinimumSize = new Vector2(440, 0) * sk };
        karte.AddChild(spalteK);
        var zoom = new HBoxContainer();
        spalteK.AddChild(zoom);
        Knopf("+", Texte.Vergroessern + ": " + Texte.ZoomTipp, () => _innenDrei?.Zoomen(1.25f), zoom);
        Knopf("−", Texte.Verkleinern + ": " + Texte.ZoomTipp, () => _innenDrei?.Zoomen(0.8f), zoom);
        Knopf(Texte.Innen3DZurueck, Texte.Innen3DZurueckTipp, InnenSchliessen, zoom);
        spalteK.AddChild(new Label { Text = Texte.Innen3DImmerHell, Modulate = new Color(1, 1, 1, 0.75f) });
        _innenEtageZeile = new HBoxContainer();
        _innenEtageZeile.AddChild(new Label { Text = Texte.Innen3DEtage });
        _innenEtage = new OptionButton { TooltipText = Texte.Innen3DEtageTipp, FocusMode = Control.FocusModeEnum.None, CustomMinimumSize = new Vector2(160, 40) * sk };
        _innenEtage.ItemSelected += i =>
        {
            if (!_innenEtageFuellt && _innenEtage.GetItemMetadata((int)i).AsString() is { Length: > 0 } ziel && ziel != _innenOrt)
            {
                InnenOeffnen(ziel);
            }
        };
        _innenEtageZeile.AddChild(_innenEtage);
        spalteK.AddChild(_innenEtageZeile);
        _innenBedienung = new Label { Text = Texte.Innen3DHinweis, AutowrapMode = TextServer.AutowrapMode.WordSmart, Modulate = new Color(1, 1, 1, 0.75f) };
        spalteK.AddChild(_innenBedienung);
        _nurGross.Add(_innenBedienung);
        _innenStatus = new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart };
        spalteK.AddChild(_innenStatus);
    }

    /// <summary>Orte der Kopfleiste neu (beim Oeffnen eines Projekts).</summary>
    private void OrteFuellen()
    {
        _ortWahl.Clear();
        // Weisung P12-1009 F5: ohne Projekt oder ohne Innenraeume steht wie im bisherigen Werkzeug "Keine Innenraeume" im Feld
        // (vorher leer und nicht als Ort-Wahl erkennbar)
        var raeume = _projekt?.SpielRaeumeListe() ?? [];
        if (_projekt is not { } p || p.Innenorte.Count == 0)
        {
            _ortWahl.AddItem(Texte.KeineInnenraeume);
            _ortWahl.SetItemMetadata(0, "");
            _ortWahl.Select(0);
            _ortWahl.Disabled = _innen3DKnopf.Disabled = raeume.Count == 0;
        }
        else
        {
            foreach (var o in p.Innenorte)
            {
                _ortWahl.AddItem(p.OrtName(o));
                _ortWahl.SetItemMetadata(_ortWahl.ItemCount - 1, o);
            }
            _ortWahl.Disabled = _innen3DKnopf.Disabled = false;
        }
        // S 0.84.0: darunter die Raeume des Spiels (Wohnungen, Buero, Firma, Serverfarm, Zweigstelle, Kunden) mit ihren Gruppen
        if (raeume.Count > 0)
        {
            _ortWahl.AddSeparator(Texte.SpielRaeumeTitel);
            foreach (var r in raeume)
            {
                _ortWahl.AddItem(r.Gruppe + ": " + r.Name);
                _ortWahl.SetItemMetadata(_ortWahl.ItemCount - 1, r.Schluessel);
            }
        }
    }

    private void InnenLeistenZeigen()
    {
        var an = _innenOrt is not null;
        // ein Raum des Spiels ist hier nur zum Ansehen: kein Katalog und keine Auswahl
        KlappenLegen();
        _innenBedienung.Text = SpielRaeume.Ist(_innenOrt) ? Texte.SpielRaum3DTipp : Texte.Innen3DHinweis;
        _entwerfenKnopf.Disabled = _jahrWahl.Disabled = _festWahl.Disabled = an || EntwurfOffen;
        _oeffnen.Disabled = an || EntwurfOffen;
        _liste.Disabled = an || EntwurfOffen;
    }

    private void InnenEtagenFuellen()
    {
        if (_projekt is not { } p || _innenOrt is not { } ort)
        {
            return;
        }
        var etagen = SpielRaeume.Ist(ort) ? [] : p.EtagenVon(Etagen.Teilen(ort).Ort);
        _innenEtageFuellt = true;
        _innenEtage.Clear();
        foreach (var e in etagen)
        {
            _innenEtage.AddItem(p.OrtName(e));
            _innenEtage.SetItemMetadata(_innenEtage.ItemCount - 1, e);
            if (e == ort)
            {
                _innenEtage.Select(_innenEtage.ItemCount - 1);
            }
        }
        _innenEtageFuellt = false;
        _innenEtageZeile.Visible = etagen.Count > 1;
    }

    /// <summary>Stueck aus dem Katalog zum Setzen waehlen (wie <c>SetzenWaehlen</c> des bisherigen Werkzeugs).</summary>
    internal void InnenSetzenWaehlen(string? typ)
    {
        if (_innenGrund is not { } g || _projekt is null || _projekt.NurLesen)
        {
            return;
        }
        g.SetzenTyp = typ;
        _innenHinweis.Text = typ is null ? Texte.KatalogHinweis : Bearbeitung.TeilName(typ) + ": " + Texte.SetzenAktiv;
        Melden(_innenHinweis.Text);
        if (typ is null)
        {
            _innenDrei?.SchattenWeg();
        }
        else
        {
            KlappenZu();
        }
    }

    private void InnenAuswahlZeigen()
    {
        if (_innenAuswahl is null || _teil is not null)
        {
            return;
        }
        foreach (var k in _innenAuswahl.GetChildren())
        {
            k.QueueFree();
        }
        _innenAuswahl.AddChild(new Label { Text = Texte.Auswahl, ThemeTypeVariation = "HeaderSmall" });
        if (_innenGrund is not { } g || g.Auswahl is not { } a || _projekt is not { } p || _innenOrt is not { } ort)
        {
            _innenAuswahl.AddChild(new Label { Text = Texte.NichtsGewaehlt, Modulate = new Color(1, 1, 1, 0.7f) });
            return;
        }
        PyObjekt d;
        try
        {
            d = Bearbeitung.Deko(p.Grundriss(ort), a);
        }
        catch (ArgumentOutOfRangeException)
        {
            g.Waehlen(null);
            return;
        }
        _innenAuswahl.AddChild(new Label { Text = Bearbeitung.Beschreibung(d), AutowrapMode = TextServer.AutowrapMode.WordSmart });
        var reihe = new HFlowContainer();
        _innenAuswahl.AddChild(reihe);
        var sk = Skalierung();
        void Knopf(string text, string tipp, Action aktion)
        {
            var k = new Button { Text = text, TooltipText = tipp, FocusMode = Control.FocusModeEnum.None, CustomMinimumSize = new Vector2(0, 44) * sk, Disabled = g.Gesperrt };
            k.Pressed += aktion;
            reihe.AddChild(k);
        }
        Knopf(Texte.Drehen, Texte.DrehenTipp, g.Drehen);
        Knopf(Texte.Kopie, Texte.Kopie, g.Kopieren);
        Knopf(Texte.Loeschen, Texte.Loeschen, g.Loeschen);
    }

    // ---- Eingabe und Zeichnen -------------------------------------------------------------------------

    /// <summary>Tasten wie im Grundriss: R dreht, Entf loescht, Esc hoert auf zu setzen, Bild hoch/runter kippt.</summary>
    private bool InnenTaste(string taste, bool strg, bool umschalt)
    {
        if (_innenGrund is not { } g || _innenDrei is not { } d)
        {
            return false;
        }
        switch (taste)
        {
            case "Escape" when g.SetzenTyp is not null && _teil is null:
                InnenSetzenWaehlen(null);
                return true;
            case "PageUp":
                d.Kippen(8);
                return true;
            case "PageDown":
                d.Kippen(-8);
                return true;
            case "E" when !strg && !g.Gesperrt && _teil is null:
                g.Raster = !g.Raster;
                Melden(Texte.Einrasten + (g.Raster ? ": an" : ": aus"));
                return true;
            case "Z" or "Y" or "S" when strg && _teil is null:
                // wie im Hauptfenster und draussen
                return DreiTaste(taste, strg, umschalt);
            default:
                return g.Taste(taste, strg, umschalt);
        }
    }

    /// <summary>Maus und Finger im Innenraum an <see cref="InnenDreiAblauf"/> (wie <see cref="EingabeAnDrei"/>).</summary>
    private void EingabeAnInnen(InputEvent e)
    {
        if (_innenDrei is not { } d)
        {
            return;
        }
        const long MausId = 1;
        switch (e)
        {
            case InputEventKey t:
                if (t.Pressed)
                {
                    InnenTaste(AussenAblauf.TasteAusGodot(t.Keycode.ToString()), t.CtrlPressed || t.MetaPressed, t.ShiftPressed);
                }
                return;
            case InputEventMouse em when em.Device == (int)InputEvent.DeviceIdEmulation:
                return;
            case InputEventMouseButton { ButtonIndex: MouseButton.WheelUp or MouseButton.WheelDown, Pressed: true } rad:
                d.Rad((rad.ButtonIndex == MouseButton.WheelUp ? 1 : -1) * (rad.Factor > 0 ? rad.Factor : 1f));
                return;
            case InputEventMouseButton { ButtonIndex: MouseButton.Left or MouseButton.Right or MouseButton.Middle } m when m.Pressed:
                d.Druecken(new DreiAblauf.Druck(MausId, m.Position.X, m.Position.Y, true, m.ButtonIndex == MouseButton.Left,
                    m.ButtonIndex == MouseButton.Right, m.ButtonIndex == MouseButton.Middle, m.ShiftPressed, Input.IsKeyPressed(Key.Space)));
                return;
            case InputEventMouseButton { ButtonIndex: MouseButton.Left or MouseButton.Right or MouseButton.Middle }:
                d.Loslassen(MausId);
                return;
            case InputEventMouseMotion mm:
                d.Bewegen(MausId, mm.Position.X, mm.Position.Y, true);
                return;
            case InputEventScreenTouch t when t.Pressed:
                _finger.Add(t.Index + 100);
                d.Druecken(new DreiAblauf.Druck(t.Index + 100, t.Position.X, t.Position.Y, false));
                return;
            case InputEventScreenTouch t:
                if (t.Canceled)
                {
                    d.Verloren(t.Index + 100);
                }
                else
                {
                    d.Loslassen(t.Index + 100);
                }
                _finger.Remove(t.Index + 100);
                return;
            case InputEventScreenDrag dr when _finger.Contains(dr.Index + 100):
                d.Bewegen(dr.Index + 100, dr.Position.X, dr.Position.Y, false);
                return;
        }
    }

    /// <summary>Auswahl (Kasten unten und oben) und Schatten mit Text, gleiche Farben wie die bisherige Innenraum-3D-Ansicht.</summary>
    private void InnenZeichnen(Control c)
    {
        if (_innenDrei is not { } d || _kInnen is null)
        {
            return;
        }
        static Vector2[] V(Punkt[] p) => [.. p.Select(q => new Vector2((float)q.X, (float)q.Y))];
        foreach (var v in d.AuswahlVielecke())
        {
            var p = V(v);
            Rand(c, p, Colors.White, 3);
            Rand(c, p, Dunkel, 1.5f);
        }
        if (!d.VorschauDa)
        {
            return;
        }
        if (d.SchattenVieleck() is { } umriss)
        {
            var p = V(umriss);
            c.DrawColoredPolygon(p, d.Passt switch { true => Gruen, false => Rot, null => Grau });
            Rand(c, p, Dunkel, 1.5f);
        }
        if (d.SchattenText is { } text)
        {
            Schild(c, text, new Vector2((_teil is null ? _innenLinks.Size.X : 0) + 16, GetViewport().GetVisibleRect().Size.Y - 32 - (_teil is null ? _innenKamera.Size.Y + 8 : 60 * Skalierung())),
                d.Passt == false ? new Color(0x7F / 255f, 0x1D / 255f, 0x1D / 255f, 0.9f) : new Color(Dunkel, 0.8f));
        }
    }
}
