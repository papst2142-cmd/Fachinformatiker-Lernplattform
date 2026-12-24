using Godot;
using Lernplattform.GodotSpiel.Figuren;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel.Arkade;

/// <summary>
/// Weisung ARK-2: vertritt beim Testen den Automaten der App. Startet ein Spiel aus einem Paket-Ordner (<c>--paket</c>) oder, wenn das
/// Spiel im selben Projekt liegt, direkt. Wird nie ausgeliefert. Aufruf nach <c>--</c>: <c>--kennung arkade_x [--paket ordner] [--touch]
/// [--grafik niedrig|mittel|hoch] [--stumm] [--kleidung alltag] [--app 1.67.3] [--nur-pruefen]</c>. Andere Angaben darf das Spiel selbst lesen.
/// </summary>
public partial class Wirt : Control
{
    private string[] _angaben = [];
    private string _kennung = "";
    private Label _text = null!;
    private Button _knopf = null!;

    public override void _Ready()
    {
        _angaben = OS.GetCmdlineUserArgs();
        _kennung = Wert("--kennung") ?? ErsteKennung() ?? "";
        SetAnchorsPreset(LayoutPreset.FullRect);
        var mitte = new CenterContainer();
        mitte.SetAnchorsPreset(LayoutPreset.FullRect);
        AddChild(mitte);
        var kasten = new VBoxContainer { CustomMinimumSize = new(560, 0) };
        kasten.AddThemeConstantOverride("separation", 24);
        mitte.AddChild(kasten);
        _text = new Label { HorizontalAlignment = HorizontalAlignment.Center, AutowrapMode = TextServer.AutowrapMode.WordSmart };
        _text.AddThemeFontSizeOverride("font_size", 26);
        kasten.AddChild(_text);
        _knopf = new Button { Text = "Noch einmal spielen", CustomMinimumSize = new(0, 64), Visible = false };
        _knopf.AddThemeFontSizeOverride("font_size", 24);
        _knopf.Pressed += Starten;
        kasten.AddChild(_knopf);
        Starten();
    }

    private void Starten()
    {
        var szene = $"res://arkade/{_kennung}/start.tscn";
        if (Wert("--paket") is { } ordner)
        {
            var befund = ArkadeLader.Laden(ordner, _kennung, Wert("--app") ?? "1.67.3");
            GD.Print($"WIRT Paket {befund.Status}: {befund.Grund}");
            if (befund.Status != ArkadeStatus.Bereit)
            {
                Zeigen(befund.Text, false);
                return;
            }
            szene = befund.Kopf!.Startszene;
        }
        if (Hat("--nur-pruefen"))
        {
            GetTree().Quit();
            return;
        }
        var grafik = Enum.TryParse<ArkadeGrafik>(Wert("--grafik"), true, out var stufe) ? stufe : ArkadeGrafik.Mittel;
        var kontext = new ArkadeKontext
        {
            Kennung = _kennung,
            Speicherort = $"user://arkade/{_kennung}/",
            Touch = Hat("--touch") || DisplayServer.IsTouchscreenAvailable(),
            Ton = Hat("--stumm") ? 0 : 1,
            Musik = Hat("--stumm") ? 0 : 1,
            Grafik = grafik,
            Figur = () => Stadtfigur(Wert("--kleidung") ?? "alltag", grafik == ArkadeGrafik.Niedrig),
        };
        var spiel = ArkadeLader.Starten(this, szene, kontext, s =>
        {
            s.ErfolgErreicht += e => GD.Print("WIRT Erfolg " + e);
            // erst nach dem laufenden Bild: ein Spiel darf sich auch schon beim Starten beenden
            s.Beendet += p => Callable.From(() => Fertig(s, p)).CallDeferred();
        });
        _knopf.Visible = false;
        _text.Text = "";
        if (spiel is null)
        {
            GD.Print("WIRT Startszene fehlt: " + szene);
            Zeigen("Das Spiel lässt sich nicht starten (Startszene fehlt).", false);
        }
    }

    /// <summary>Der Mann aus der Stadt in Spielgroesse, Teile unveraendert; bei Grafik niedrig die Fernfassung. In der App baut sie das Spiel.</summary>
    private static Node3D Stadtfigur(string kleidung, bool fern)
    {
        var f = FigurModell.Bauen("mann", kleidung, "kurz", false, fern);
        f.Wurzel.Scale = Vector3.One * f.Skala;
        // Haar und Brauen sind grau gemalt und werden wie in der Stadt eingefaerbt (hier braun)
        foreach (var netz in f.Haar.Concat(f.Haut))
        {
            for (var i = 0; i < netz.Mesh.GetSurfaceCount(); i++)
            {
                if (netz.Mesh.SurfaceGetMaterial(i) is StandardMaterial3D m && m.ResourceName.Contains("Hair", StringComparison.Ordinal))
                {
                    var braun = (StandardMaterial3D)m.Duplicate();
                    braun.AlbedoColor = new Color("6b4a33") / (141f / 255f);
                    netz.SetSurfaceOverrideMaterial(i, braun);
                }
            }
        }
        return f.Wurzel;
    }

    private void Fertig(ArkadeSpiel spiel, int punkte)
    {
        GD.Print("WIRT Beendet " + punkte);
        spiel.QueueFree();
        Zeigen($"Spiel beendet. Punkte: {punkte}", true);
    }

    private void Zeigen(string text, bool nochmal)
    {
        _text.Text = text;
        _knopf.Visible = nochmal;
        if (nochmal)
        {
            _knopf.GrabFocus();
        }
        if (Hat("--nur-pruefen"))
        {
            GetTree().Quit();
        }
    }

    private bool Hat(string name) => _angaben.Contains(name);

    private string? Wert(string name)
    {
        var i = Array.IndexOf(_angaben, name);
        return i >= 0 && i + 1 < _angaben.Length ? _angaben[i + 1] : null;
    }

    private static string? ErsteKennung() =>
        DirAccess.Open("res://arkade")?.GetDirectories().FirstOrDefault(d => ResourceLoader.Exists($"res://arkade/{d}/start.tscn"));
}
