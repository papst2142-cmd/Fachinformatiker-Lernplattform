using Godot;
using Lernplattform.Core.Design;

namespace Lernplattform.GodotLernen.Seiten;

/// <summary>
/// U3 (EE-W34/GU-45cn): Bausteine der Pruefungsseiten (Abschlussprojekt, Pruefungsteile), die die App aus Avalonia nimmt und die der
/// Godot-Teil noch nicht hatte: Kaestchen (Fluent-CheckBox), mehrzeiliges Feld, das mitwaechst, und die Formzeile.
/// </summary>
internal static class PruefTeile
{
    /// <summary>
    /// CheckBox der App (Fluent): Kaestchen 20 x 20, Ecken 3, Rand 1 in 60 % Schwarz (dunkel 60 % Weiss), angehakt Flaeche Akzent mit
    /// weissem Haken; Text daneben (Abstand 8, umbrechend), mindestens 32 hoch. Groesse und Farbe des Texts wie Schrift.Text der App.
    /// </summary>
    public static CheckBox Haken(Palette p, string text, int groesse, string farbe, bool an)
    {
        var k = new CheckBox
        {
            Text = text, AccessibilityName = text, ButtonPressed = an, AutowrapMode = TextServer.AutowrapMode.WordSmart,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(0, 32),
        };
        AppStil.Flaechen(k, new StyleBoxEmpty());
        AppStil.SchriftFarbe(k, AppStil.F(p, farbe));
        AppStil.Schrift(k, groesse, false);
        k.AddThemeConstantOverride("h_separation", 8);
        var rand = p.Hell ? "000000" : "ffffff";
        var akzent = AppStil.Akzent().ToHtml(false);
        var aus = $"<svg xmlns='http://www.w3.org/2000/svg' width='20' height='20' viewBox='0 0 20 20'><rect x='0.5' y='0.5' width='19' height='19' rx='3' fill='none' stroke='#{rand}' stroke-opacity='0.6' stroke-width='1'/></svg>";
        var ein = $"<svg xmlns='http://www.w3.org/2000/svg' width='20' height='20' viewBox='0 0 20 20'><rect x='0' y='0' width='20' height='20' rx='3' fill='#{akzent}'/>"
            + "<path d='M5.5 10.2 L8.6 13.3 L14.6 7' fill='none' stroke='#ffffff' stroke-width='1.6' stroke-linecap='round' stroke-linejoin='round'/></svg>";
        var bildAus = LernSymbol.AusSvg(aus, "kaestchen_aus" + rand);
        var bildEin = LernSymbol.AusSvg(ein, "kaestchen_ein" + akzent);
        foreach (var (n, bild) in (ReadOnlySpan<(string, Texture2D)>)[("unchecked", bildAus), ("checked", bildEin), ("unchecked_disabled", bildAus), ("checked_disabled", bildEin)])
        {
            k.AddThemeIconOverride(n, bild);
        }
        return k;
    }

    /// <summary>
    /// Mehrzeilige TextBox der App (AcceptsReturn, Wrap) mit MinHeight und MaxHeight: waechst mit dem Text von <paramref name="min"/> bis
    /// <paramref name="max"/> Bildpunkten, darueber rollt das Feld selbst.
    /// </summary>
    public static TextEdit Mitwachsend(Palette p, string name, string text, float min, float max)
    {
        var e = LernTeile.Eingabe(p, name, (int)Math.Ceiling(min));
        e.Text = text;
        e.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        void Hoehe()
        {
            var inhalt = e.GetTotalVisibleLineCount() * e.GetLineHeight() + 12 + 2;
            var h = Mathf.Clamp(inhalt, min, max);
            if (!Mathf.IsEqualApprox(h, e.CustomMinimumSize.Y))
            {
                e.CustomMinimumSize = new Vector2(0, h);
            }
        }
        e.TextChanged += Hoehe;
        e.Resized += Hoehe;
        return e;
    }
}

/// <summary>
/// Formzeile der App (_form_row mit FlowRow): Beschriftung links mit fester Breite (x Schriftfaktor), Feld daneben (rechts: am rechten
/// Rand); reicht die Breite nicht fuer Beschriftung und Feld, steht das Feld 4 darunter. Erstes Kind Beschriftung, zweites Feld.
/// </summary>
internal sealed partial class Formzeile(float beschriftung, float feld, bool rechts = false, float abstand = 10) : Container
{
    public Formzeile() : this(340, 140)
    {
    }

    private Control? Kind(int i) => GetChildCount() > i ? GetChild(i) as Control : null;

    /// <summary>Wie Avalonia: ein Feld mit Stretch und ein umbrechender Text (links buendig) bekommen den ganzen Platz, sonst ihre Breite.</summary>
    private static bool Fuellt(Control c) => c.SizeFlagsHorizontal.HasFlag(SizeFlags.Expand) || c is Label { AutowrapMode: not TextServer.AutowrapMode.Off };

    private bool Nebeneinander(float breite) => GetChildCount() < 2 || breite >= (beschriftung + feld) * (float)AppStil.Faktor + abstand;

    public override Vector2 _GetMinimumSize()
    {
        if (Kind(0) is not { } links)
        {
            return Vector2.Zero;
        }
        if (Kind(1) is not { } rechtsKind)
        {
            return new Vector2(0, links.GetCombinedMinimumSize().Y);
        }
        var l = links.GetCombinedMinimumSize().Y;
        var f = rechtsKind.GetCombinedMinimumSize().Y;
        return Nebeneinander(Size.X) ? new Vector2(0, Mathf.Max(l, f)) : new Vector2(0, l + 4 + f);
    }

    public override void _Notification(int what)
    {
        if (what == NotificationResized)
        {
            UpdateMinimumSize();
        }
        if (what != NotificationSortChildren || Kind(0) is not { } links)
        {
            return;
        }
        if (Kind(1) is not { } f)
        {
            FitChildInRect(links, new Rect2(0, 0, Size.X, links.GetCombinedMinimumSize().Y));
            return;
        }
        if (Nebeneinander(Size.X))
        {
            var lb = beschriftung * (float)AppStil.Faktor;
            if (rechts)
            {
                var w = f.GetCombinedMinimumSize().X;
                FitChildInRect(links, new Rect2(0, 0, Mathf.Max(0, Size.X - w - abstand), links.GetCombinedMinimumSize().Y));
                FitChildInRect(f, new Rect2(Size.X - w, 0, w, f.GetCombinedMinimumSize().Y));
            }
            else
            {
                FitChildInRect(links, new Rect2(0, 0, lb, links.GetCombinedMinimumSize().Y));
                var rest = Mathf.Max(0, Size.X - lb - abstand);
                var breite = Fuellt(f) ? rest : Mathf.Min(rest, f.GetCombinedMinimumSize().X);
                FitChildInRect(f, new Rect2(lb + abstand, 0, breite, f.GetCombinedMinimumSize().Y));
            }
        }
        else
        {
            var oben = links.GetCombinedMinimumSize().Y;
            FitChildInRect(links, new Rect2(0, 0, Size.X, oben));
            var breite = Fuellt(f) ? Size.X : Mathf.Min(Size.X, f.GetCombinedMinimumSize().X);
            FitChildInRect(f, new Rect2(0, oben + 4, breite, f.GetCombinedMinimumSize().Y));
        }
        UpdateMinimumSize();
    }
}
