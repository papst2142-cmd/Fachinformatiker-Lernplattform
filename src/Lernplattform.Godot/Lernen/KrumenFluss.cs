using Godot;

namespace Lernplattform.GodotLernen;

/// <summary>
/// A 1.68.3 (Weisung EE-W50 Punkt 3): die Brotkrumen wie das WrapPanel der App (ItemSpacing 7, LineSpacing 1) mit umbrechenden
/// TextBlocks. Godots HFlowContainer kennt nur Mindestbreiten: ein Teil wie "ABSCHLUSSPRÜFUNG FISI" stand als eine Zeile und
/// passte neben Logo, Hilfe, Lupe und X nicht; darum rutschten die Brotkrumen in die Zeile darunter (alt: neben dem Logo
/// umgebrochen). Hier wie Avalonia: jeder Teil bekommt seine natuerliche Breite; ist er breiter als die Zeile, bricht er an
/// Wortgrenzen um und ist so breit wie seine breiteste Zeile (TextBlock: "ABSCHLUSSPRÜFUNG" / "FISI", das "/" steht daneben). Ein
/// Teil, der nicht mehr neben den vorigen passt, beginnt eine neue Zeile. Mindestbreite = laengstes Wort.
/// </summary>
internal sealed partial class KrumenFluss : Container
{
    private readonly int _abstand;
    private readonly int _zeilenAbstand;
    private float _hoehe;

    public KrumenFluss(int abstand = 7, int zeilenAbstand = 1)
    {
        (_abstand, _zeilenAbstand) = (abstand, zeilenAbstand);
        MouseFilter = MouseFilterEnum.Ignore;
    }

    /// <summary>Trennstellen wie Schrift.LaengstesWort der App (das geschuetzte Leerzeichen trennt nicht).</summary>
    private static readonly char[] Trenner = [' ', '-', '/', '\u200B'];

    /// <summary>Breite des laengsten Worts eines Teils in seiner Schrift (Schrift.LaengstesWort der App).</summary>
    public static float LaengstesWort(Label teil)
    {
        if (string.IsNullOrEmpty(teil.Text))
        {
            return 0;
        }
        var schrift = teil.GetThemeFont("font");
        var groesse = teil.GetThemeFontSize("font_size");
        return teil.Text.Split(Trenner, StringSplitOptions.RemoveEmptyEntries)
            .Select(w => schrift.GetStringSize(w, HorizontalAlignment.Left, -1, groesse).X).DefaultIfEmpty(0).Max();
    }

    /// <summary>Breite eines Teils in einer Zeile (ohne Umbruch).</summary>
    private static float Natuerlich(Control c) => c is Label l
        ? l.GetThemeFont("font").GetStringSize(l.Text, HorizontalAlignment.Left, -1, l.GetThemeFontSize("font_size")).X
        : c.GetCombinedMinimumSize().X;

    private IEnumerable<Control> Teile() => GetChildren().OfType<Control>().Where(c => c.Visible);

    public override Vector2 _GetMinimumSize()
    {
        var breite = Teile().Select(c => c is Label l ? Math.Min(LaengstesWort(l), Natuerlich(l)) : c.GetCombinedMinimumSize().X)
            .DefaultIfEmpty(0).Max();
        return new Vector2(MathF.Ceiling(breite), _hoehe);
    }

    public override void _Notification(int what)
    {
        if (what == NotificationSortChildren)
        {
            Anordnen();
        }
    }

    private void Anordnen()
    {
        var zeile = Math.Max(Size.X, 1);
        float x = 0, y = 0, hoeheZeile = 0;
        var leer = true;
        foreach (var c in Teile())
        {
            var breite = Natuerlich(c);
            float hoehe;
            if (c is Label l && breite > zeile)
            {
                // breiter als die Zeile: ganze Breite, Umbruch an Wortgrenzen (TextBlock mit TextWrapping.Wrap)
                l.AutowrapMode = TextServer.AutowrapMode.WordSmart;
                var schrift = l.GetThemeFont("font");
                breite = MathF.Ceiling(schrift.GetMultilineStringSize(l.Text, HorizontalAlignment.Left, zeile, l.GetThemeFontSize("font_size"), -1,
                    TextServer.LineBreakFlag.Mandatory | TextServer.LineBreakFlag.WordBound | TextServer.LineBreakFlag.Adaptive).X);
                breite = Math.Min(breite, zeile);
                l.Size = new Vector2(breite, l.Size.Y);
                hoehe = l.GetMinimumSize().Y;
            }
            else
            {
                if (c is Label k)
                {
                    k.AutowrapMode = TextServer.AutowrapMode.Off;
                }
                breite = MathF.Ceiling(breite);
                hoehe = c.GetCombinedMinimumSize().Y;
            }
            if (!leer && x + _abstand + breite > zeile + 0.01f)
            {
                y += hoeheZeile + _zeilenAbstand;
                x = 0;
                hoeheZeile = 0;
                leer = true;
            }
            if (!leer)
            {
                x += _abstand;
            }
            FitChildInRect(c, new Rect2(x, y, breite, hoehe));
            x += breite;
            hoeheZeile = Math.Max(hoeheZeile, hoehe);
            leer = false;
        }
        var gesamt = y + hoeheZeile;
        if (Math.Abs(gesamt - _hoehe) > 0.01f)
        {
            _hoehe = gesamt;
            UpdateMinimumSize();
        }
    }
}
