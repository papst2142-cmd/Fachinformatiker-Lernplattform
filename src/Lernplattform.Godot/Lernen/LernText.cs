using Godot;

namespace Lernplattform.GodotLernen;

/// <summary>
/// Text der Lernseiten mit sehr langen Woertern wie Views/LernText.cs der App: passt das laengste Wort in der eingestellten
/// Schriftstufe nicht in die Zeile, wird nur dieser Text so weit verkleinert, dass das Wort ganz bleibt, nie unter die Stufe Normal.
/// Regel in <see cref="GodotTeil.LernTextGroesse"/>. Gemessen wird mit derselben Schrift wie <see cref="AppStil.Schrift(int, bool)"/>, je Text und
/// Breite einmal.
/// </summary>
internal sealed partial class LernText : Label
{
    private readonly int _grund;
    private readonly bool _fett;
    private (string Text, float Breite)? _gemessen;

    public LernText(string text, int grundgroesse, bool fett, Color farbe)
    {
        _grund = grundgroesse;
        _fett = fett;
        Text = text;
        AutowrapMode = TextServer.AutowrapMode.WordSmart;
        VerticalAlignment = VerticalAlignment.Center;
        AddThemeColorOverride("font_color", farbe);
        Setzen(AppStil.G(grundgroesse));
        Resized += Anpassen;
    }

    public void Neu(string text)
    {
        Text = text;
        Anpassen();
    }

    private void Anpassen()
    {
        if (Size.X <= 0 || _gemessen is { } m && m.Text == Text && Mathf.IsEqualApprox(m.Breite, Size.X))
        {
            return;
        }
        _gemessen = (Text, Size.X);
        Setzen(GodotTeil.LernTextGroesse.Groesse(Text, Size.X, AppStil.G(_grund), _grund,
            (w, g) => AppStil.Schrift(g, _fett).GetStringSize(w, HorizontalAlignment.Left, -1, g).X));
    }

    private void Setzen(int groesse)
    {
        AddThemeFontOverride("font", AppStil.Schrift(groesse, _fett));
        AddThemeFontSizeOverride("font_size", groesse);
        AddThemeConstantOverride("line_spacing", AppStil.MehrzeilenAusgleich(groesse));
    }
}
