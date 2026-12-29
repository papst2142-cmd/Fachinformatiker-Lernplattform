using Godot;

namespace Lernplattform.GodotLernen.Seiten;

/// <summary>Breite, die ein Kind von sich aus will (umbrechende Texte: Breite des Textes in einer Zeile wie DesiredSize der App).</summary>
internal static class Wunschbreite
{
    public static float Von(Control c)
    {
        if (c is Label { AutowrapMode: not TextServer.AutowrapMode.Off } l)
        {
            var schrift = l.GetThemeFont("font");
            var groesse = l.GetThemeFontSize("font_size");
            var breite = 0f;
            foreach (var zeile in l.Text.Split('\n'))
            {
                breite = Mathf.Max(breite, schrift.GetStringSize(zeile, HorizontalAlignment.Left, -1, groesse).X);
            }
            return Mathf.Ceil(breite);
        }
        if (c is Container { } k && k.GetChildCount() > 0 && k is BoxContainer { Vertical: true })
        {
            var b = 0f;
            foreach (var kind in k.GetChildren())
            {
                if (kind is Control { Visible: true } ck)
                {
                    b = Mathf.Max(b, Von(ck));
                }
            }
            return Mathf.Max(b, c.GetCombinedMinimumSize().X);
        }
        return c.GetCombinedMinimumSize().X;
    }
}

/// <summary>
/// NebenOderUnter der App (KlausurTeil.cs): rechts daneben, solange links mindestens <c>mindestens</c> x Schriftfaktor bleiben,
/// sonst untereinander (8 Abstand), das rechte Element links buendig in seiner Wunschbreite. Kind 0 links, Kind 1 rechts.
/// </summary>
internal sealed partial class NebenOderUnter(float mindestens, float abstand = 10) : Container
{
    public NebenOderUnter() : this(260)
    {
    }

    private Control? Kind(int i) => GetChildCount() > i ? GetChild(i) as Control : null;

    private bool Nebeneinander(float breite, float rechts) => breite - rechts - abstand >= mindestens * (float)AppStil.Faktor;

    public override Vector2 _GetMinimumSize()
    {
        if (Kind(0) is not { } l || Kind(1) is not { } r)
        {
            return Vector2.Zero;
        }
        var rb = Wunschbreite.Von(r);
        return Nebeneinander(Size.X, rb)
            ? new Vector2(0, Mathf.Max(l.GetCombinedMinimumSize().Y, r.GetCombinedMinimumSize().Y))
            : new Vector2(0, l.GetCombinedMinimumSize().Y + 8 + r.GetCombinedMinimumSize().Y);
    }

    public override void _Notification(int what)
    {
        if (what == NotificationResized)
        {
            UpdateMinimumSize();
        }
        if (what != NotificationSortChildren || Kind(0) is not { } l || Kind(1) is not { } r)
        {
            return;
        }
        var rb = Wunschbreite.Von(r);
        var rh = r.GetCombinedMinimumSize().Y;
        if (Nebeneinander(Size.X, rb))
        {
            FitChildInRect(l, new Rect2(0, 0, Mathf.Max(0, Size.X - rb - abstand), Size.Y));
            FitChildInRect(r, new Rect2(Size.X - rb, Mathf.Max(0, (Size.Y - rh) / 2), rb, rh));
        }
        else
        {
            var oben = l.GetCombinedMinimumSize().Y;
            FitChildInRect(l, new Rect2(0, 0, Size.X, oben));
            FitChildInRect(r, new Rect2(0, oben + 8, Mathf.Min(Size.X, rb), rh));
        }
        UpdateMinimumSize();
    }
}

/// <summary>
/// SpaltenZeile der App (KlausurTeil.cs, F-K4-1): Spalten fester Grundbreite (x Schriftfaktor), keine breiter als die Zeile; passt die
/// naechste nicht mehr daneben, beginnt sie eine neue Zeile. Breite 0 = Wunschbreite des Kindes.
/// </summary>
internal sealed partial class SpaltenZeile(params float[] breiten) : Container
{
    private readonly List<Rect2> _plaetze = [];

    public SpaltenZeile() : this([])
    {
    }

    private bool Fest(int i) => i < breiten.Length && breiten[i] > 0;

    private float Spalte(int i, float verfuegbar) => Fest(i) ? Mathf.Min(breiten[i] * (float)AppStil.Faktor, verfuegbar) : verfuegbar;

    private float Legen(float breite)
    {
        _plaetze.Clear();
        float x = 0, y = 0, zeile = 0;
        var kinder = GetChildren().OfType<Control>().ToList();
        for (var i = 0; i < kinder.Count; i++)
        {
            var kind = kinder[i];
            var platz = Fest(i) ? Spalte(i, breite) : Mathf.Min(Wunschbreite.Von(kind), breite);
            if (x > 0 && x + platz > breite + 0.5f)
            {
                y += zeile;
                x = 0;
                zeile = 0;
            }
            var w = Mathf.Min(platz, breite);
            var h = HoeheBei(kind, w);
            _plaetze.Add(new Rect2(x, y, w, h));
            x += platz;
            zeile = Mathf.Max(zeile, h);
        }
        return y + zeile;
    }

    /// <summary>Hoehe eines Kindes bei der Breite <paramref name="w"/> (umbrechende Texte ueber die Schrift gerechnet).</summary>
    private static float HoeheBei(Control kind, float w)
    {
        if (kind is Label { AutowrapMode: not TextServer.AutowrapMode.Off } l && w > 0)
        {
            var schrift = l.GetThemeFont("font");
            var groesse = l.GetThemeFontSize("font_size");
            var zeilen = schrift.GetMultilineStringSize(l.Text, HorizontalAlignment.Left, w, groesse, -1,
                TextServer.LineBreakFlag.WordBound | TextServer.LineBreakFlag.Adaptive | TextServer.LineBreakFlag.Mandatory);
            return Mathf.Max(kind.GetCombinedMinimumSize().Y, Mathf.Ceil(zeilen.Y));
        }
        return kind.GetCombinedMinimumSize().Y;
    }

    public override Vector2 _GetMinimumSize() => Size.X <= 0 ? Vector2.Zero : new Vector2(0, Legen(Size.X));

    public override void _Notification(int what)
    {
        if (what == NotificationResized)
        {
            UpdateMinimumSize();
        }
        if (what != NotificationSortChildren)
        {
            return;
        }
        Legen(Size.X);
        var kinder = GetChildren().OfType<Control>().ToList();
        for (var i = 0; i < kinder.Count && i < _plaetze.Count; i++)
        {
            FitChildInRect(kinder[i], _plaetze[i]);
        }
        UpdateMinimumSize();
    }
}
