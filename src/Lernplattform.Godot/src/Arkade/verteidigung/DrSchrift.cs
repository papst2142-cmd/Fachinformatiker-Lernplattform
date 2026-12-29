using Godot;

namespace Lernplattform.GodotSpiel.Arkade.Verteidigung;

/// <summary>
/// Schrift und Symbole in EINER Textur. Grund: Godot haelt je Schriftgroesse eine eigene Textur, und jeder Wechsel der Textur kostet einen der 32
/// Zeichenaufrufe; eine Tafel mit zehn Groessen kam so auf ueber 40. Hier wandert jeder Buchstabe beim ersten Gebrauch aus Godots Schrift in das
/// gemeinsame Bild, in genau der Groesse, in der er zu sehen ist (kein Skalieren, also scharf).
/// </summary>
public sealed class DrSchrift
{
    private const int Rand = 2;

    private readonly record struct Zeichen(Rect2 Quelle, Vector2 Versatz, float Weiter);

    private readonly FontFile[] _schnitte;
    private readonly Image _symbole;
    private readonly Dictionary<(int Zeichen, int Groesse, bool Fett), Zeichen> _alle = [];
    private Image? _bild;
    private Vector2I _stift;
    private int _zeile;
    private bool _neu;

    public DrSchrift(Image symbole)
    {
        _symbole = symbole;
        _schnitte = [.. new[] { 0f, 0.7f }.Select(dick =>
        {
            var f = (FontFile)ThemeDB.FallbackFont.Duplicate();
            f.SubpixelPositioning = TextServer.SubpixelPositioning.Disabled;
            f.SetEmbolden(0, dick);
            return f;
        })];
        Leeren();
        Textur = ArkadeFesthalten.Halten(ImageTexture.CreateFromImage(ArkadeFesthalten.Halten(_bild!)));
    }

    /// <summary>Symbole oben links an derselben Stelle wie in <c>symbole.png</c>, darunter die Buchstaben.</summary>
    public ImageTexture Textur { get; }

    private void Leeren()
    {
        _alle.Clear();
        _bild?.Dispose();
        _bild = Image.CreateEmpty(2048, 2048, false, Image.Format.Rgba8);
        _bild.BlitRect(_symbole, new Rect2I(Vector2I.Zero, _symbole.GetSize()), Vector2I.Zero);
        (_stift, _zeile, _neu) = (new Vector2I(0, _symbole.GetHeight() + Rand), 0, true);
    }

    private Zeichen Holen(int zeichen, int groesse, bool fett)
    {
        if (_alle.TryGetValue((zeichen, groesse, fett), out var z))
        {
            return z;
        }
        var f = _schnitte[fett ? 1 : 0];
        var gross = new Vector2I(groesse, 0);
        var nr = f.GetGlyphIndex(groesse, zeichen, 0);
        f.RenderGlyph(0, gross, nr);
        var (teil, weiter) = ((Rect2I)f.GetGlyphUVRect(0, gross, nr), f.GetGlyphAdvance(0, groesse, nr).X);
        if (teil.Size.X <= 0 || teil.Size.Y <= 0)
        {
            return _alle[(zeichen, groesse, fett)] = new(default, default, weiter);
        }
        if (_stift.X + teil.Size.X + Rand > _bild!.GetWidth())
        {
            _stift = new Vector2I(0, _stift.Y + _zeile + Rand);
            _zeile = 0;
        }
        if (_stift.Y + teil.Size.Y + Rand > _bild.GetHeight())
        {
            Leeren();   // z. B. nach vielen Fenstergroessen: von vorn, was gebraucht wird, kommt sofort wieder
        }
        // Bilder gleich freigeben: die Speicherbereinigung kennt ihre Groesse nicht, sonst liefen hunderte MB auf
        using var quelle = f.GetTextureImage(0, gross, (int)f.GetGlyphTextureIdx(0, gross, nr));
        quelle.Convert(Image.Format.Rgba8);
        _bild.BlitRect(quelle, teil, _stift);
        z = new(new Rect2(_stift, teil.Size), f.GetGlyphOffset(0, gross, nr), weiter);
        _stift.X += teil.Size.X + Rand;
        _zeile = Math.Max(_zeile, teil.Size.Y);
        _neu = true;
        return _alle[(zeichen, groesse, fett)] = z;
    }

    /// <summary>Breite in Bildpunkten.</summary>
    public float Breite(string text, int groesse, bool fett) => text.EnumerateRunes().Sum(r => Holen(r.Value, groesse, fett).Weiter);

    /// <summary>Vor dem Zeichnen: neue Buchstaben auf die Grafikkarte bringen.</summary>
    public void Bereit(IEnumerable<(string Text, int Groesse, bool Fett)> texte)
    {
        foreach (var (text, groesse, fett) in texte)
        {
            Breite(text, groesse, fett);
        }
        if (_neu)
        {
            _neu = false;
            using var mit = (Image)_bild!.Duplicate();
            mit.GenerateMipmaps();   // die Symbole werden verkleinert gezeigt
            Textur.SetImage(mit);
        }
    }

    public void Malen(CanvasItem wohin, Vector2 grundlinie, string text, int groesse, bool fett, Color farbe)
    {
        var ort = grundlinie.Round();
        var rid = Textur.GetRid();
        foreach (var r in text.EnumerateRunes())
        {
            var z = Holen(r.Value, groesse, fett);
            if (z.Quelle.Size.X > 0)
            {
                RenderingServer.CanvasItemAddTextureRectRegion(wohin.GetCanvasItem(), new Rect2((ort + z.Versatz).Round(), z.Quelle.Size), rid, z.Quelle, farbe);
            }
            ort.X += z.Weiter;
        }
    }
}
