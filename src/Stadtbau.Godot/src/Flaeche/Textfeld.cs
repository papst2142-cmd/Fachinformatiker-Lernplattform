using Godot;
using B = Stadtbau.Bausteine;

namespace Stadtbau.GodotWerkzeug.Flaeche;

/// <summary>
/// Das Textfeld, in dem gerade geschrieben wird, ist ein echtes Godot-Feld genau ueber dem Feld der Flaeche: Schreibmarke,
/// Markieren mit Maus und Finger, Kopieren und Einfuegen, Rueckgaengig, Umlaute, Eingabehilfen und die Bildschirmtastatur kommen
/// damit von Godot. Alle anderen Felder zeichnet die Flaeche selbst.
/// </summary>
internal sealed partial class Textfeld : Control
{
    private readonly B.Wurzel _wurzel;
    private readonly Schriften _schriften;
    private readonly LineEdit _zeile = new() { Visible = false, EmojiMenuEnabled = false, CaretBlink = true };
    private readonly TextEdit _mehrere = new() { Visible = false, EmojiMenuEnabled = false, CaretBlink = true, WrapMode = TextEdit.LineWrappingMode.Boundary };
    private B.TextBox? _feld;

    public Textfeld(B.Wurzel wurzel, Schriften schriften)
    {
        (_wurzel, _schriften) = (wurzel, schriften);
        ClipContents = true;
        MouseFilter = MouseFilterEnum.Ignore;
        AddChild(_zeile);
        AddChild(_mehrere);
        _zeile.TextChanged += _ => Uebernehmen(_zeile.Text);
        _mehrere.TextChanged += () => Uebernehmen(_mehrere.Text);
        foreach (var f in new Control[] { _zeile, _mehrere })
        {
            foreach (var form in new[] { "normal", "focus", "read_only" })
            {
                f.AddThemeStyleboxOverride(form, new StyleBoxEmpty());
            }
        }
        _mehrere.AddThemeConstantOverride("line_spacing", 0);
        Uebersetzen();
    }

    /// <summary>Das Feld der Flaeche, in dem geschrieben wird.</summary>
    public B.TextBox? Feld => _feld;

    private bool Mehrzeilig => _feld is { } f && (f.AcceptsReturn || f.TextWrapping == B.TextWrapping.Wrap);

    /// <summary>Liegt der Ort (Bildpunkte) auf dem sichtbaren Teil des Feldes?</summary>
    public bool Trifft(Vector2 ort) => _feld is not null && GetGlobalRect().HasPoint(ort);

    /// <summary>Menue des Feldes auf Deutsch (Godot bringt die Uebersetzungen im fertigen Programm nicht mit).</summary>
    private static void Uebersetzen()
    {
        var t = new Translation { Locale = "de" };
        foreach (var (von, nach) in new[]
        {
            ("Cut", "Ausschneiden"), ("Copy", "Kopieren"), ("Paste", "Einfügen"), ("Select All", "Alles markieren"), ("Clear", "Leeren"),
            ("Undo", "Rückgängig"), ("Redo", "Wiederholen"),
        })
        {
            t.AddMessage(von, nach);
        }
        TranslationServer.AddTranslation(t);
        TranslationServer.SetLocale("de");
    }

    private void Uebernehmen(string text)
    {
        if (_feld is not { } f || f.Text == text)
        {
            return;
        }
        f.Text = text;
        // das Feld kann den Text gekuerzt haben
        TextSetzen();
    }

    private void TextSetzen()
    {
        var text = (_feld?.Text ?? "").Replace("\r\n", "\n", StringComparison.Ordinal);
        if (Mehrzeilig)
        {
            if (_mehrere.Text != text)
            {
                var (zeile, spalte) = (_mehrere.GetCaretLine(), _mehrere.GetCaretColumn());
                _mehrere.Text = text;
                _mehrere.SetCaretLine(Math.Min(zeile, _mehrere.GetLineCount() - 1));
                _mehrere.SetCaretColumn(spalte);
            }
        }
        else if (_zeile.Text != text)
        {
            var marke = _zeile.CaretColumn;
            _zeile.Text = text;
            _zeile.CaretColumn = Math.Min(marke, text.Length);
        }
    }

    /// <summary>Fokus, Lage, Aussehen und Text angleichen (je Bild und gleich nach jedem Druck).</summary>
    public void Abgleichen()
    {
        var jetzt = _wurzel.Fokus as B.TextBox;
        if (jetzt is { IsEffectivelyVisible: false })
        {
            jetzt = null;
        }
        if (!ReferenceEquals(jetzt, _feld))
        {
            Wechseln(jetzt);
        }
        if (_feld is not { } f)
        {
            return;
        }
        Control sicht = Mehrzeilig ? _mehrere : _zeile;
        var skala = _wurzel.RenderScaling;
        var rand = f.BorderThickness + f.Padding;
        var innen = new B.Rect(f.ImFenster, f.Bounds.Size).Deflate(rand);
        var sichtbar = new B.Rect(f.ImFenster, f.Bounds.Size).Deflate(f.BorderThickness);
        for (var c = f.Parent; c is not null; c = c.Parent)
        {
            if (c.ClipToBounds)
            {
                sichtbar = sichtbar.Intersect(new B.Rect(c.ImFenster, c.Bounds.Size));
            }
        }
        Position = Px(sichtbar.TopLeft);
        Size = new Vector2((float)Math.Max(0, sichtbar.Width * skala), (float)Math.Max(0, sichtbar.Height * skala));
        sicht.Position = Px(innen.TopLeft) - Position;
        sicht.Size = new Vector2((float)(innen.Width * skala), (float)(innen.Height * skala));
        TextSetzen();

        Vector2 Px(B.Point p) => new(Mathf.Round((float)(p.X * skala)), Mathf.Round((float)(p.Y * skala)));
    }

    private void Wechseln(B.TextBox? neu)
    {
        if (_feld is { } alt)
        {
            alt.Ueberdeckt = false;
            alt.InvalidateVisual();
        }
        _feld = neu;
        _zeile.Visible = neu is not null && !Mehrzeilig;
        _mehrere.Visible = neu is not null && Mehrzeilig;
        Visible = neu is not null;
        if (neu is null)
        {
            _zeile.ReleaseFocus();
            _mehrere.ReleaseFocus();
            return;
        }
        neu.Ueberdeckt = true;
        neu.InvalidateVisual();
        Aussehen(neu);
        TextSetzen();
        var alles = neu.SelectionEnd > neu.SelectionStart || _wurzel.FokusSichtbar;
        if (Mehrzeilig)
        {
            _mehrere.Editable = !neu.IsReadOnly;
            _mehrere.PlaceholderText = neu.PlaceholderText ?? "";
            _mehrere.ClearUndoHistory();
            _mehrere.GrabFocus();
            if (alles)
            {
                _mehrere.SelectAll();
            }
            return;
        }
        _zeile.Editable = !neu.IsReadOnly;
        _zeile.PlaceholderText = neu.PlaceholderText ?? "";
        _zeile.MaxLength = neu.MaxLength;
        _zeile.GrabFocus();
        _zeile.Edit();
        _zeile.CaretColumn = neu.CaretIndex;
        if (alles)
        {
            _zeile.SelectAll();
        }
    }

    private void Aussehen(B.TextBox f)
    {
        var text = Farbe(f.Foreground);
        foreach (var c in new Control[] { _zeile, _mehrere })
        {
            c.AddThemeFontOverride("font", _schriften.Datei(new B.Typeface(f.FontFamily, B.FontStyle.Normal, f.FontWeight)));
            c.AddThemeFontSizeOverride("font_size", Schriften.Px(f.FontSize, _wurzel.RenderScaling));
            c.AddThemeColorOverride("font_color", text);
            c.AddThemeColorOverride("font_uneditable_color", text);
            c.AddThemeColorOverride("font_readonly_color", text);
            c.AddThemeColorOverride("font_selected_color", text);
            c.AddThemeColorOverride("caret_color", text);
            c.AddThemeColorOverride("font_placeholder_color", Farbe(B.Ressourcen.Holen("Pinsel.muted") as B.IBrush));
            c.AddThemeColorOverride("selection_color", Farbe(B.Ressourcen.Holen("Pinsel.border_hi") as B.IBrush));
        }
        _mehrere.AddThemeColorOverride("background_color", Colors.Transparent);
    }

    private static Color Farbe(B.IBrush? p) => p is B.SolidColorBrush { Color: var c } ? new Color(c.R / 255f, c.G / 255f, c.B / 255f, c.A / 255f) : Colors.Black;

    /// <summary>Tasten, die dem Schreiben gehoeren; alle anderen gehen an die Flaeche (Tab, Esc, Eingabe, Tastenkuerzel).</summary>
    public bool Schreibt(InputEventKey k)
    {
        if (_feld is null)
        {
            return false;
        }
        var befehl = k.CtrlPressed || k.MetaPressed;
        return k.Keycode switch
        {
            Key.Tab or Key.Backtab or Key.Escape or (>= Key.F1 and <= Key.F12) => false,
            Key.Enter or Key.KpEnter => _feld.AcceptsReturn,
            Key.Up or Key.Down or Key.Pageup or Key.Pagedown => Mehrzeilig,
            _ when !befehl || k.AltPressed => !k.AltPressed || k.CtrlPressed || k.Unicode >= 32,
            Key.A or Key.C or Key.V or Key.X or Key.Z or Key.Y or Key.Left or Key.Right or Key.Home or Key.End or Key.Backspace or Key.Delete or Key.Insert => true,
            _ => false,
        };
    }
}
