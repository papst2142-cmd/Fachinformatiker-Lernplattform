using Godot;

namespace Lernplattform.GodotSpiel.Arkade.Jumprun;

/// <summary>Anfangs- und Schlussbilder ueber den ganzen Bildschirm und das Dunkel vor dem Neustart.</summary>
internal sealed partial class Anzeige
{
    private ColorRect? _schwarz;
    private Control? _seite;
    private TextureRect _seitenbild = null!;
    private Label _satz = null!;
    private ArkadeFenster _satzTafel = null!;
    private Button _umblaettern = null!, _ueberspringen = null!;
    private IReadOnlyList<(Texture2D Bild, string Satz)> _seiten = [];
    private int _seitenNr;
    private Action _danach = () => { };

    /// <summary>0 = nichts, 1 = alles schwarz, auch die Anzeige.</summary>
    public void Dunkel(float wie)
    {
        if (_schwarz is null)
        {
            _schwarz = new ColorRect { Color = Colors.Black, MouseFilter = Control.MouseFilterEnum.Ignore };
            _schwarz.SetAnchorsPreset(Control.LayoutPreset.FullRect);
            AddChild(_schwarz);
        }
        (_schwarz.Visible, _schwarz.Color) = (wie > 0, new(0, 0, 0, Math.Clamp(wie, 0, 1)));
    }

    /// <summary>Zeigt die Bilder nacheinander; „Weiter“ blaettert, „Überspringen“ beendet sie sofort. Danach geht es mit <paramref name="danach"/> weiter.</summary>
    public void Bilder(IReadOnlyList<(Texture2D, string)> seiten, Action danach)
    {
        if (_seite is null)
        {
            _seite = new Control { MouseFilter = Control.MouseFilterEnum.Stop };
            _seite.SetAnchorsPreset(Control.LayoutPreset.FullRect);
            AddChild(_seite);
            var grund = new ColorRect { Color = Colors.Black, MouseFilter = Control.MouseFilterEnum.Ignore };
            grund.SetAnchorsPreset(Control.LayoutPreset.FullRect);
            _seite.AddChild(grund);
            _seitenbild = new TextureRect { ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered, MouseFilter = Control.MouseFilterEnum.Ignore };
            _seitenbild.SetAnchorsPreset(Control.LayoutPreset.FullRect);
            _seite.AddChild(_seitenbild);
            _satzTafel = Tafelrahmen();
            _satzTafel.Reparent(_seite);
            _satz = new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart, HorizontalAlignment = HorizontalAlignment.Center };
            _satzTafel.AddChild(_satz);
            _ueberspringen = _satzTafel.Knopf(_seite, BilderEnde);
            _ueberspringen.Text = "Überspringen";
            _umblaettern = _satzTafel.Knopf(_seite, Umblaettern);
            _umblaettern.Text = "Weiter";
        }
        (_seiten, _seitenNr, _danach) = (seiten, 0, danach);
        Tafel(Welche.Bilder);
        _tafel.Visible = false;
        _seite.Visible = true;
        Seite();
        _umblaettern.GrabFocus();
    }

    public void Umblaettern()
    {
        if (++_seitenNr >= _seiten.Count)
        {
            BilderEnde();
        }
        else
        {
            Seite();
            Callable.From(Anordnen).CallDeferred();
        }
    }

    private void Seite() => (_seitenbild.Texture, _satz.Text) = _seiten[_seitenNr];

    private void BilderEnde()
    {
        _seite!.Visible = false;
        Tafel(Welche.Keine);
        _danach();
    }

    private void BilderSetzen(Vector2 g)
    {
        if (_seite is not { Visible: true })
        {
            return;
        }
        var breit = Math.Min(980 * _mass, g.X * 0.9f);
        Umbruch(_satz, breit);
        _satz.AddThemeFontSizeOverride("font_size", Groesse(26));
        _satzTafel.Size = new(breit, 0);
        foreach (var b in new[] { _umblaettern, _ueberspringen })
        {
            b.AddThemeFontSizeOverride("font_size", Groesse(22));
            b.Size = new(210 * _mass, 0);
        }
        var y = g.Y - _umblaettern.Size.Y - (22 * _mass);
        _umblaettern.Position = new((g.X / 2) + (12 * _mass), y);
        _ueberspringen.Position = new((g.X / 2) - (222 * _mass), y);
        _satzTafel.Position = new((g.X - breit) / 2, y - _satzTafel.Size.Y - (16 * _mass));
    }
}
