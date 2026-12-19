using Godot;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel;

/// <summary>
/// Umstieg Godot (Weisung GU-02, Luecke L9): Umbau-Hinweis „Karton“ in der eigenen Wohnung wie das alte Spiel der App
/// (<c>SpielSeite.Umbau.cs</c>): Karte mit orangem Rand (Titel fett, Satz klein, hoechstens 280 Punkte breit) ueber dem
/// Kartonstapel (Mitte des Stapels in 1,6 m Hoehe), ist er nicht im Bild oben in der Mitte; ein Tipp schliesst ihn, beim Verlassen
/// der Wohnung verschwindet er. Die Regel steht in <see cref="UmbauHinweis"/>; den gezeigten Umbau merkt die App nach der Runde
/// (<c>Rueckgabe.UmbauGesehen</c>).
/// </summary>
public partial class Haupt
{
    private readonly UmbauHinweis _umbau = new();
    private PanelContainer? _umbauBlase;
    private Label? _umbauSatz;

    /// <summary>Steht der Umbau-Hinweis gerade da (Proben)?</summary>
    internal bool UmbauHinweisSichtbar => _umbauBlase is { Visible: true };

    /// <summary>Je Bild aus <see cref="HudTakt"/>.</summary>
    private void UmbauHinweisTakt(StadtSpiel spiel, (float Oben, float Unten) frei)
    {
        if (_hudWurzel is null)
        {
            return;
        }
        var zuhause = spiel.ImInnenraum && spiel.Innen?.Ansicht == SpielDaten.OrtZuhause;
        switch (_umbau.Takt(zuhause, spiel.Ablauf.Stand, EinstellungWerte))
        {
            case UmbauHinweis.Schritt.Zeigen:
                UmbauBlaseZeigen();
                break;
            case UmbauHinweis.Schritt.Weg when _umbauBlase is not null:
                _umbauBlase.Visible = false;
                break;
        }
        if (_umbauBlase is { Visible: true } blase)
        {
            UmbauBlaseSetzen(blase, spiel.Ablauf.Stand, frei);
        }
    }

    /// <summary>einstellungen.json (nur gelesen; ohne Datenordner, etwa im Spieltest, leer = Vorgaben: Umbau-Hinweis offen, Anpassung an).</summary>
    private System.Text.Json.Nodes.JsonObject EinstellungWerte() =>
        _tafelSitzung?.Werte ?? (Datenordner() is { } ordner ? new Einstellungen(ordner).Laden() : []);

    private void UmbauBlaseZeigen()
    {
        if (_umbauBlase is null)
        {
            var titel = HudLabel(Wohnung.UmbauTitel, "Klein", fett: true);
            _umbauSatz = HudLabel("", "Klein");
            _umbauSatz.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            var spalte = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
            spalte.AddThemeConstantOverride("separation", (int)HudP(2));
            spalte.AddChild(titel);
            spalte.AddChild(_umbauSatz);
            _umbauBlase = HudKarte(spalte, 12, 8, 10);
            // wie die App: Rand 2 in Orange
            if (_umbauBlase.GetThemeStylebox("panel") is StyleBoxFlat stil)
            {
                var r = Math.Max(1, (int)HudP(2));
                stil.BorderColor = HudFarbe("orange");
                (stil.BorderWidthLeft, stil.BorderWidthRight, stil.BorderWidthTop, stil.BorderWidthBottom) = (r, r, r, r);
            }
            _umbauBlase.MouseFilter = Control.MouseFilterEnum.Stop;
            _umbauBlase.GuiInput += e =>
            {
                if (e is InputEventMouseButton { Pressed: true } or InputEventScreenTouch { Pressed: true })
                {
                    _umbauBlase.Visible = false;
                    _umbauBlase.AcceptEvent();
                }
            };
            _hudWurzel!.AddChild(_umbauBlase);
        }
        _umbauSatz!.Text = _umbau.Text;
        // wie MaxWidth 280 der App (Innenabstand 12 links und rechts, Rand 2): der Satz bricht um
        _umbauSatz.CustomMinimumSize = new Vector2(Math.Min(_umbauSatz.GetThemeFont("font").GetStringSize(_umbau.Text, HorizontalAlignment.Left, -1,
            _umbauSatz.GetThemeFontSize("font_size")).X, HudP(280 - 28)), 0);
        _umbauBlase.Visible = true;
        GD.Print("UMBAU_HINWEIS " + Wohnung.UmbauTitel + " " + _umbau.Text);
        HudVorlesen(Wohnung.UmbauTitel + " " + _umbau.Text);
    }

    /// <summary>Hoehe des Kartonstapels (zwei Lagen, Innenraum.Deko.Kartons: 0,5 + 0,4 Meter des Innenraums).</summary>
    private const float KartonHoehe = 0.9f * Innenraum.Meter;

    /// <summary>
    /// Weisung GU-07 (Nico): neben den Kartonstapel, nie auf ihn (<see cref="UmbauLage"/>). Umriss des Stapels im Bild = Rechteck um die
    /// acht Ecken seines Kastens (Grundflaeche aus "kartons", Hoehe <see cref="KartonHoehe"/>); Ecken hinter der Kamera zaehlen nicht.
    /// </summary>
    private void UmbauBlaseSetzen(PanelContainer blase, Spielstand stand, (float Oben, float Unten) frei)
    {
        var bild = GetViewport().GetVisibleRect().Size;
        blase.Size = Vector2.Zero;
        var gross = blase.GetCombinedMinimumSize();
        blase.Size = gross;
        BildRechteck? stapel = null;
        if (Wohnung.Bleibe(stand.Wohnung, stand.Inhalt) is { } bleibe && SpielDaten.Get(bleibe, "kartons") is List<object?> { Count: 4 } k)
        {
            // der Raum liegt senkrecht unter der Stadt (InnenAnsicht.Tiefe), Boden auf dieser Hoehe
            var (x0, z0) = ((float)Py.F(k[0]), (float)Py.F(k[1]));
            var (x1, z1) = (x0 + (float)Py.F(k[2]), z0 + (float)Py.F(k[3]));
            var ecken = new List<(double, double)>();
            foreach (var x in (float[])[x0, x1])
            {
                foreach (var z in (float[])[z0, z1])
                {
                    foreach (var y in (float[])[InnenAnsicht.Tiefe, InnenAnsicht.Tiefe + KartonHoehe])
                    {
                        var punkt = new Vector3(x, y, z);
                        if (!_kamera.IsPositionBehind(punkt))
                        {
                            var p = _kamera.UnprojectPosition(punkt);
                            ecken.Add((p.X, p.Y));
                        }
                    }
                }
            }
            stapel = BildRechteck.Um(ecken);
        }
        var (links, oben) = UmbauLage.Lage(bild.X, bild.Y, frei.Oben, frei.Unten, (gross.X, gross.Y), stapel, HudP(1));
        blase.Position = new Vector2((float)links, (float)oben);
        UmbauStapelZuletzt = stapel;
    }

    /// <summary>Umriss des Stapels beim letzten Setzen (Proben).</summary>
    internal BildRechteck? UmbauStapelZuletzt { get; private set; }
}
