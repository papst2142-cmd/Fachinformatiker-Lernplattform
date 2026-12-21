using Godot;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel;

/// <summary>
/// A 1.67.0 (Weisung GU-45h Punkt 2, Nico 21.12.2026 18:37 MEZ: "Einfach eine Anzeige moechte ich dann im Bild haben ... Diese
/// Anzeige kommt natuerlich beim naechsten Patch wieder raus"): Anzeige der Mess-Fassung der Durchsicht oben im Bild
/// (<see cref="DurchWege.Anzeige"/>): Durchsicht AN/AUS, Weg mit Namen, aktuelle Bildrate. Nur wenn die Wege wechseln (echtes Spiel;
/// Start-Test und Bilderprobe haben einen festen Weg und keine Anzeige). Neu gesetzt nur bei einem Wechsel und hoechstens alle
/// <see cref="DurchAnzeigeTaktS"/> s fuer die Bildrate (das Spiel wird nicht langsamer). NUR A 1.67.0: Datei und Aufruf kommen im
/// naechsten Patch wieder raus (Test <c>GodotDurchWegeTests.Anzeige_NurInA167</c> wird ab A 1.68.0 rot, Sammelliste 615).
/// </summary>
public partial class Haupt
{
    private const double DurchAnzeigeTaktS = 0.5;

    private Label? _durchAnzeige;
    private double _durchAnzeigeZeit;

    private void DurchAnzeigeTakt(DurchWege w, bool wechsel)
    {
        if (!w.Wechselnd)
        {
            return;
        }
        if (_durchAnzeige is null)
        {
            _durchAnzeige = new Label
            {
                Name = "DurchsichtMessung",
                MouseFilter = Control.MouseFilterEnum.Ignore,
                HorizontalAlignment = HorizontalAlignment.Center,
                AnchorLeft = 0,
                AnchorRight = 1,
                OffsetTop = 4 * _punktFaktor,
            };
            _durchAnzeige.AddThemeFontSizeOverride("font_size", Math.Max(1, (int)MathF.Round(15 * _punktFaktor)));
            _durchAnzeige.AddThemeColorOverride("font_color", new Color(1f, 0.95f, 0.4f));
            _durchAnzeige.AddThemeColorOverride("font_outline_color", new Color(0f, 0f, 0f));
            _durchAnzeige.AddThemeConstantOverride("outline_size", Math.Max(1, (int)MathF.Round(4 * _punktFaktor)));
            var ebene = new CanvasLayer { Name = "DurchsichtMessungEbene", Layer = 50 };
            AddChild(ebene);
            ebene.AddChild(_durchAnzeige);
            wechsel = true;
        }
        var jetzt = Time.GetTicksMsec() / 1000.0;
        if (!wechsel && jetzt - _durchAnzeigeZeit < DurchAnzeigeTaktS)
        {
            return;
        }
        _durchAnzeigeZeit = jetzt;
        _durchAnzeige.Text = w.Anzeige(Engine.GetFramesPerSecond());
    }
}
