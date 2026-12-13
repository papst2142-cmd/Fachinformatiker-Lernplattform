using Godot;

namespace Lernplattform.GodotEngine;

/// <summary>
/// Weisung GP-41/42 (Nico 08.12.2026 21:29/21:30 MEZ): farbig fuellender Fortschrittsring wie in der App (VerlaufRing:
/// Ladeanzeige beim Nachladen einer Fachrichtung und Logo). Grauer Kreis (ring_bg), darauf ein Bogen ab 12 Uhr im
/// Uhrzeigersinn mit runden Enden und Farbverlauf von accent nach accent2 (Standard-Farbwelt Cyan/Pink auf Violett).
/// Prozent in der Mitte. Zeichnet nur neu, wenn sich die Prozentzahl oder die Groesse aendert (je Bild kein Speicher).
/// </summary>
public partial class Ring : Control
{
    public static readonly Color StandardGrund = Color.FromHtml("#2C1A4D");
    public static readonly Color StandardA = Color.FromHtml("#22D3EE");
    public static readonly Color StandardB = Color.FromHtml("#F472B6");
    public static readonly Color Schrift = Color.FromHtml("#ECE6F8");

    /// <summary>Farben (GP-44 Frage 1 = b: die Farbwelt der App; ohne Angabe die Standard-Farbwelt).</summary>
    public Color Grund { get; set; } = StandardGrund;
    public Color FarbeA { get; set; } = StandardA;
    public Color FarbeB { get; set; } = StandardB;

    private float _drehung;
    // je Bild kein neuer Speicher (Mono auf Android, Lehre GP): Felder nur neu, wenn sich die Prozentzahl aendert
    private Vector2[] _punkte = [];
    private Color[] _farben = [];
    private string _text = "";
    private int _textZu = -1;

    /// <summary>GP-45: Anfang des Bogens in Bogenmass ab 12 Uhr (im Uhrzeigersinn); waechst mit der Zeit = der Ring dreht sich.</summary>
    public float Drehung
    {
        get => _drehung;
        set
        {
            if (Math.Abs(value - _drehung) > 1e-4f)
            {
                _drehung = value;
                QueueRedraw();
            }
        }
    }

    private int _prozent = -1;
    private static FontVariation? _fett;

    /// <summary>Dicke als Anteil des Durchmessers (App: Ring 74 zu 7).</summary>
    public float DickeAnteil { get; set; } = 0.095f;

    /// <summary>Prozent in der Mitte zeigen.</summary>
    public bool MitZahl { get; set; } = true;

    public int Prozent
    {
        get => _prozent;
        set
        {
            var v = Math.Clamp(value, 0, 100);
            if (v != _prozent)
            {
                _prozent = v;
                QueueRedraw();
            }
        }
    }

    public override void _Notification(int what)
    {
        if (what == NotificationResized)
        {
            QueueRedraw();
        }
    }

    public override void _Draw()
    {
        var d = Math.Min(Size.X, Size.Y);
        var dicke = Math.Max(2f, d * DickeAnteil);
        if (d <= dicke)
        {
            return;
        }
        var mitte = Size / 2f;
        var r = (d - dicke) / 2f;
        DrawArc(mitte, r, 0, Mathf.Tau, 128, Grund, dicke, true);
        var anteil = Math.Max(0, _prozent) / 100f;
        if (anteil > 0)
        {
            var winkel = Math.Max(0.02f, anteil) * Mathf.Tau;
            var n = Math.Max(8, (int)(winkel / Mathf.Tau * 160));
            if (_punkte.Length != n + 1)
            {
                _punkte = new Vector2[n + 1];
                _farben = new Color[n + 1];
            }
            var punkte = _punkte;
            var farben = _farben;
            for (var i = 0; i <= n; i++)
            {
                var f = (float)i / n;
                var w = _drehung + (f * winkel) - (Mathf.Pi / 2f);   // 0 = 12 Uhr, im Uhrzeigersinn
                punkte[i] = mitte + (new Vector2(Mathf.Cos(w), Mathf.Sin(w)) * r);
                farben[i] = FarbeA.Lerp(FarbeB, f);
            }
            DrawPolylineColors(punkte, farben, dicke, true);
            // runde Enden wie in der App
            DrawCircle(punkte[0], dicke / 2f, FarbeA, true, -1, true);
            DrawCircle(punkte[n], dicke / 2f, FarbeB, true, -1, true);
        }
        if (MitZahl && _prozent >= 0)
        {
            var schrift = _fett ??= new FontVariation { BaseFont = ThemeDB.FallbackFont, VariationEmbolden = 0.6f };
            var groesse = Math.Max(8, (int)(d * 0.24f));
            if (_textZu != _prozent)
            {
                _textZu = _prozent;
                _text = _prozent + " %";
            }
            var text = _text;
            var breite = schrift.GetStringSize(text, HorizontalAlignment.Left, -1, groesse).X;
            var hoch = schrift.GetAscent(groesse) - schrift.GetDescent(groesse);
            DrawString(schrift, new Vector2(mitte.X - (breite / 2f), mitte.Y + (hoch / 2f)), text, HorizontalAlignment.Left, -1, groesse, Schrift);
        }
    }
}
