using System.Globalization;
using Lernplattform.Core.Design;
using Lernplattform.Core.Pruefung.Echt;
using Lernplattform.Core.Texte;
using GD = Godot;

namespace Lernplattform.GodotLernen.Seiten.Zeichnen;

// U3 (GU 73): TabelleBild, SequenzBild, AchsenBild, ProjektnetzBild, SkizzenFlaeche, EchtBilder2026 und SinnbildListe der App (Views/EchtBilder2026.cs) fast wortgleich uebernommen: dieselbe Rechnung (Masse, Abstaende, Schriftgroessen,
// Reihenfolge), gezeichnet ueber den Nachbau der Avalonia-Zeichentypen in Zeichnen.cs. Kein "using Godot" (Namen Point/Rect/Color
// waeren doppelt), Godot nur ueber GD.

/// <summary>
/// Pruefung 2026 (Format 7, Teil-Thread L-A): Tabelle als Bild (Datenbank-Anlage, SQL-Ergebnis). Kopf fett, Primaerschluessel
/// unterstrichen, Fremdschluessel mit Pfeil auf die Tabelle darunter klein; Spalten so breit wie ihr laengster Eintrag, sonst
/// wird seitlich gewischt (keine Festbreitenschrift, Sammelliste 521).
/// </summary>
internal sealed partial class TabelleBild : EchtBild
{
    private readonly string _titel;
    private readonly IReadOnlyList<string> _kopf;
    private readonly IReadOnlyList<bool> _pk;
    private readonly IReadOnlyList<string> _fk;
    private readonly IReadOnlyList<IReadOnlyList<string>> _zeilen;
    private double[] _breiten = [];
    private double _zeile;
    private double _kopfHoehe;

    public TabelleBild(string titel, IReadOnlyList<string> kopf, IReadOnlyList<bool> pk, IReadOnlyList<string> fk, IReadOnlyList<IReadOnlyList<string>> zeilen)
    {
        (_titel, _kopf, _pk, _fk, _zeilen) = (titel, kopf, pk, fk, zeilen);
        // Name fuer den Screenreader (Start-Test "Bild ohne Namen"): Titel oder "Ergebnistabelle", Spalten und Zahl der Zeilen
        AccessibilityName = ((titel.Length > 0 ? "Tabelle " + titel : "Ergebnistabelle") + ", Spalten "
            + string.Join(", ", kopf) + ", " + zeilen.Count.ToString(CultureInfo.InvariantCulture) + (zeilen.Count == 1 ? " Zeile" : " Zeilen"));
    }

    public static TabelleBild Aus(EchtDbTabelle t, bool mitDaten) => new(t.Name, t.Spalten.Select(s => s.Name).ToList(),
        t.Spalten.Select(s => s.Pk).ToList(), t.Spalten.Select(s => s.Fk.Length > 0 ? "→ " + s.Fk.Split('.')[0] : "").ToList(),
        mitDaten ? t.Zeilen.Select(z => (IReadOnlyList<string>)z.Select((w, i) => EchtSql.Anzeige(w, t.Spalten[i].Geld)).ToList()).ToList() : []);

    public static TabelleBild Aus(EchtSqlErgebnis e) => new("", e.Spalten, e.Spalten.Select(_ => false).ToList(), e.Spalten.Select(_ => "").ToList(),
        e.Zeilen.Select(z => (IReadOnlyList<string>)z.Select(Wert).ToList()).ToList());

    /// <summary>Wert wie in der Pruefung: Zahlen mit Komma, leer = NULL (<see cref="EchtSql.Anzeige"/>, ohne Geldspalte).</summary>
    public static string Wert(object? w) => EchtSql.Anzeige(w);

    private double Rand => 0.6 * F;

    protected override (double Mindest, double Bequem) Breiten()
    {
        var b = Enumerable.Range(0, _kopf.Count).Select(i => Math.Max(Math.Max(Text(_kopf[i], Linie, 1, fett: true).Width, Text(_fk[i], Leise, 0.8).Width),
            _zeilen.Select(z => Text(z[i], Linie).Width).DefaultIfEmpty(0).Max()) + 2 * Rand).ToArray();
        _breiten = b;
        var summe = b.Sum() + 2;
        return (Math.Max(summe, Text(_titel, Linie, 1, fett: true).Width), Math.Max(summe, Text(_titel, Linie, 1, fett: true).Width));
    }

    protected override Size Planen(double breite)
    {
        Breiten();
        _zeile = Text("Ag", Linie).Height + 0.5 * F;
        _kopfHoehe = _zeile + (_fk.Any(f => f.Length > 0) ? Text("→", Leise, 0.8).Height : 0);
        var titel = _titel.Length > 0 ? Text(_titel, Linie, 1, fett: true).Height + 0.3 * F : 0;
        return new Size(Math.Max(breite, _breiten.Sum() + 2), titel + _kopfHoehe + _zeilen.Count * _zeile + 2);
    }

    public override void Render(DrawingContext dc)
    {
        var y = 0.0;
        if (_titel.Length > 0)
        {
            var t = Text(_titel, Linie, 1, fett: true);
            dc.DrawText(t, new Point(0, 0));
            y = t.Height + 0.3 * F;
        }
        var breite = _breiten.Sum();
        dc.DrawRectangle(Flaeche, null, new Rect(0.5, y + 0.5, breite, _kopfHoehe));
        var x = 0.5;
        for (var i = 0; i < _kopf.Count; i++)
        {
            var k = Text(_kopf[i], Linie, 1, fett: true);
            dc.DrawText(k, new Point(x + Rand, y + 0.25 * F));
            if (_pk[i])
            {
                var u = y + 0.25 * F + k.Height - 0.05 * F;
                dc.DrawLine(Stift(1.1), new Point(x + Rand, u), new Point(x + Rand + k.Width, u));
            }
            if (_fk[i].Length > 0)
            {
                dc.DrawText(Text(_fk[i], Leise, 0.8), new Point(x + Rand, y + 0.25 * F + k.Height));
            }
            x += _breiten[i];
        }
        var gitter = new Pen(Raster, 1);
        var oben = y + 0.5;
        var unten = oben + _kopfHoehe + _zeilen.Count * _zeile;
        dc.DrawRectangle(null, Stift(1.1), new Rect(0.5, oben, breite, unten - oben));
        dc.DrawLine(Stift(1.1), new Point(0.5, oben + _kopfHoehe), new Point(0.5 + breite, oben + _kopfHoehe));
        x = 0.5;
        for (var i = 0; i < _kopf.Count - 1; i++)
        {
            x += _breiten[i];
            dc.DrawLine(gitter, new Point(x, oben), new Point(x, unten));
        }
        for (var z = 0; z < _zeilen.Count; z++)
        {
            var zy = oben + _kopfHoehe + z * _zeile;
            if (z > 0)
            {
                dc.DrawLine(gitter, new Point(0.5, zy), new Point(0.5 + breite, zy));
            }
            x = 0.5;
            for (var i = 0; i < _kopf.Count; i++)
            {
                var w = Text(_zeilen[z][i], _zeilen[z][i] == "NULL" ? Leise : Linie);
                dc.DrawText(w, new Point(x + Rand, zy + 0.25 * F));
                x += _breiten[i];
            }
        }
    }
}

/// <summary>
/// Pruefung 2026 (Format 7): Sequenzdiagramm. Teilnehmer oben (Akteur als Figur, Objekt als Kasten mit unterstrichenem Namen),
/// Lebenslinien gestrichelt, Nachrichten von oben nach unten: synchron mit gefuellter Spitze, asynchron mit offener Spitze,
/// Antwort gestrichelt mit offener Spitze, Erzeugen gestrichelt. Kombinierte Fragmente (alt, opt, loop) als Rahmen mit Reiter.
/// </summary>
internal sealed partial class SequenzBild : EchtBild
{
    private EchtSequenz _s;
    private double _spalte;
    private double _kopf;
    private double[] _y = [];
    private double _hoehe;

    public SequenzBild(EchtSequenz sequenz) => _s = sequenz;

    public EchtSequenz Daten
    {
        get => _s;
        set
        {
            _s = value;
            InvalidateMeasure();
            InvalidateVisual();
        }
    }

    private int Spalte(string id) => Math.Max(0, _s.Teilnehmer.ToList().FindIndex(t => t.Id == id));

    // ---- Eingabe im Bild (Nico L-24 Frage 1 b) ----------------------------------------------------------------------

    /// <summary>Platz unter der letzten Nachricht zum Anfuegen (nur in der Eingabe).</summary>
    public bool Frei { get; set; }

    /// <summary>Gewaehlte Nachricht (Nummer ab 0) bzw. gewaehlte Lebenslinie: farbig hinterlegt.</summary>
    public int? Markiert { get; set; }

    public string? MarkiertTeilnehmer { get; set; }

    /// <summary>Pfeil, der gerade gezogen wird, und Bereich eines Fragments, das gerade aufgezogen wird.</summary>
    public (Point Von, Point Bis)? Band { get; set; }

    public (double Oben, double Unten)? FragmentBand { get; set; }

    /// <summary>Hoehe der Koepfe (darueber: Lebenslinie antippen).</summary>
    public double KopfHoehe => _kopf;

    /// <summary>Naechste Lebenslinie zu x.</summary>
    public string TeilnehmerBei(double x) => _s.Teilnehmer.Count == 0 ? ""
        : _s.Teilnehmer[Math.Clamp((int)Math.Floor((x - 0.6 * F) / Math.Max(1, _spalte)), 0, _s.Teilnehmer.Count - 1)].Id;

    /// <summary>Nachricht nahe y (Nummer ab 0), sonst null.</summary>
    public int? NachrichtBei(double y)
    {
        int? beste = null;
        var abstand = 1.3 * F;
        for (var i = 0; i < _y.Length; i++)
        {
            if (Math.Abs(_y[i] - y) < abstand)
            {
                (beste, abstand) = (i, Math.Abs(_y[i] - y));
            }
        }
        return beste;
    }

    /// <summary>Nachricht fuer ein Fragment: die naechste zu y (Nummer ab 0), -1 ohne Nachrichten.</summary>
    public int NaechsteNachricht(double y) => _y.Length == 0 ? -1 : Enumerable.Range(0, _y.Length).MinBy(i => Math.Abs(_y[i] - y));

    public double LinieX(string id) => X(Spalte(id));

    public double NachrichtY(int i) => i >= 0 && i < _y.Length ? _y[i] : _kopf + 2 * F;

    /// <summary>Hoehe fuer eine neue Nachricht unter der letzten.</summary>
    public double NeueY => (_y.Length > 0 ? _y[^1] : _kopf) + 2.2 * F;

    private double SpalteMin()
    {
        var kopf = _s.Teilnehmer.Select(t => Text(t.Text, Linie, 1, fett: t.Typ == "objekt").Width + 2.0 * F).DefaultIfEmpty(8 * F).Max();
        var nachricht = _s.Nachrichten.Select(n => (Text(n.Text, Linie, 0.9).Width + 1.6 * F) / Math.Max(1, Math.Abs(Spalte(n.Von) - Spalte(n.Nach))))
            .DefaultIfEmpty(0).Max();
        return Math.Max(8 * F, Math.Max(kopf, nachricht));
    }

    protected override (double Mindest, double Bequem) Breiten()
    {
        var n = Math.Max(1, _s.Teilnehmer.Count);
        var min = SpalteMin();
        return (n * min + 1.2 * F, n * Math.Max(min, 13 * F) + 1.2 * F);
    }

    protected override Size Planen(double breite)
    {
        var n = Math.Max(1, _s.Teilnehmer.Count);
        _spalte = Math.Max(SpalteMin(), (breite - 1.2 * F) / n);
        _kopf = 4.2 * F;
        var y = _kopf + 1.2 * F;
        _y = new double[_s.Nachrichten.Count];
        for (var i = 0; i < _s.Nachrichten.Count; i++)
        {
            if (_s.Fragmente.Any(f => f.Von == i))
            {
                y += 1.8 * F;   // Platz fuer den Reiter des Fragments
            }
            if (_s.Fragmente.Any(f => f.SonstAb == i))
            {
                y += 1.4 * F;   // Platz fuer die Bedingung des Sonst-Teils
            }
            y += Text("Ag", Linie, 0.9).Height + 0.6 * F;
            _y[i] = y;
            y += 0.8 * F + (_s.Nachrichten[i].Von == _s.Nachrichten[i].Nach ? 1.2 * F : 0);
            if (_s.Fragmente.Any(f => f.Bis == i))
            {
                y += 0.8 * F;
            }
        }
        _hoehe = y + 1.0 * F + (Frei ? 3.5 * F : 0);
        return new Size(Math.Max(breite, n * _spalte + 1.2 * F), _hoehe);
    }

    private double X(int spalte) => 0.6 * F + (spalte + 0.5) * _spalte;

    public override void Render(DrawingContext dc)
    {
        var lebenslinie = new Pen(Leise, Math.Max(1, F / 12), new DashStyle([4, 4], 0));
        var markierung = Akzent is ISolidColorBrush ak ? new SolidColorBrush(ak.Color, 0.18) : null;
        if (Markiert is { } m && m < _y.Length && _s.Nachrichten.Count > m)
        {
            var n = _s.Nachrichten[m];
            var a = Math.Min(X(Spalte(n.Von)), X(Spalte(n.Nach))) - 0.6 * F;
            var b = Math.Max(X(Spalte(n.Von)), X(Spalte(n.Nach))) + (n.Von == n.Nach ? 2.4 * F : 0.6 * F);
            var zeile = Text("Ag", Linie, 0.9).Height;
            dc.DrawRectangle(markierung, new Pen(Akzent, 2.0), new Rect(a, _y[m] - zeile - 0.4 * F, b - a, zeile + 1.0 * F + (n.Von == n.Nach ? 1.2 * F : 0)), 0.3 * F, 0.3 * F);
        }
        if (MarkiertTeilnehmer is { } mt && _s.Teilnehmer.Any(t => t.Id == mt))
        {
            var x = X(Spalte(mt));
            dc.DrawRectangle(markierung, new Pen(Akzent, 2.0), new Rect(x - _spalte / 2 + 0.2 * F, 0.2 * F, _spalte - 0.4 * F, _hoehe - 0.4 * F), 0.3 * F, 0.3 * F);
        }
        if (FragmentBand is { } fb)
        {
            dc.DrawRectangle(markierung, new Pen(Akzent, 2.0, new DashStyle([5, 3], 0)), new Rect(0.3 * F, fb.Oben, Bounds.Width - 0.6 * F, Math.Max(0.5 * F, fb.Unten - fb.Oben)));
        }
        for (var i = 0; i < _s.Teilnehmer.Count; i++)
        {
            var t = _s.Teilnehmer[i];
            var x = X(i);
            if (t.Typ == "akteur")
            {
                var name = Text(t.Text, Linie, 0.95);
                var stift = Stift(1.5);
                var kopf = 0.4 * F;
                dc.DrawEllipse(Grund, stift, new Point(x, 0.5 * F + kopf), kopf, kopf);
                var hals = 0.5 * F + 2 * kopf;
                dc.DrawLine(stift, new Point(x, hals), new Point(x, hals + 1.0 * F));
                dc.DrawLine(stift, new Point(x - 0.7 * F, hals + 0.4 * F), new Point(x + 0.7 * F, hals + 0.4 * F));
                dc.DrawLine(stift, new Point(x, hals + 1.0 * F), new Point(x - 0.5 * F, hals + 1.7 * F));
                dc.DrawLine(stift, new Point(x, hals + 1.0 * F), new Point(x + 0.5 * F, hals + 1.7 * F));
                Mitte(dc, name, x, _kopf - name.Height / 2 - 0.1 * F);
            }
            else
            {
                var name = Text(t.Text, Linie, 1, fett: true);
                var b = Math.Min(_spalte - 0.8 * F, name.Width + 1.6 * F);
                var kasten = new Rect(x - b / 2, 0.8 * F, b, _kopf - 0.8 * F);
                dc.DrawRectangle(Flaeche, Stift(1.4), kasten);
                Mitte(dc, name, x, kasten.Center.Y);
                var u = kasten.Center.Y + name.Height / 2 - 0.05 * F;
                dc.DrawLine(Stift(1.0), new Point(x - name.Width / 2, u), new Point(x + name.Width / 2, u));
            }
            dc.DrawLine(lebenslinie, new Point(x, _kopf + 0.1 * F), new Point(x, _hoehe - 0.3 * F));
        }
        foreach (var f in _s.Fragmente)
        {
            Fragment(dc, f);
        }
        for (var i = 0; i < _s.Nachrichten.Count; i++)
        {
            Nachricht(dc, _s.Nachrichten[i], _y[i]);
        }
        if (Band is { } band)
        {
            dc.DrawLine(new Pen(Akzent, 3.0, new DashStyle([5, 3], 0)), band.Von, band.Bis);
            dc.DrawEllipse(null, new Pen(Akzent, 2.5), band.Bis, 0.9 * F, 0.9 * F);
        }
    }

    private void Nachricht(DrawingContext dc, EchtNachricht n, double y)
    {
        var x1 = X(Spalte(n.Von));
        var x2 = X(Spalte(n.Nach));
        var gestrichelt = n.Typ is "antwort" or "erzeugen";
        var stift = gestrichelt ? new Pen(Linie, Math.Max(1, 1.3 * F / 12), new DashStyle([5, 4], 0)) : Stift(1.4);
        var text = Text(n.Text, Linie, 0.9);
        if (Math.Abs(x1 - x2) < 1)
        {
            // Nachricht an sich selbst: Schleife nach rechts
            var r = 1.6 * F;
            dc.DrawLine(stift, new Point(x1, y), new Point(x1 + r, y));
            dc.DrawLine(stift, new Point(x1 + r, y), new Point(x1 + r, y + 1.2 * F));
            dc.DrawLine(stift, new Point(x1 + r, y + 1.2 * F), new Point(x1 + 0.1 * F, y + 1.2 * F));
            Spitze(dc, n.Typ, new Point(x1 + r, y + 1.2 * F), new Point(x1, y + 1.2 * F));
            dc.DrawText(text, new Point(x1 + r + 0.3 * F, y - text.Height / 2));
            return;
        }
        dc.DrawLine(stift, new Point(x1, y), new Point(x2, y));
        Spitze(dc, n.Typ, new Point(x1, y), new Point(x2, y));
        dc.DrawText(text, new Point((x1 + x2) / 2 - text.Width / 2, y - text.Height - 0.1 * F));
    }

    private void Spitze(DrawingContext dc, string typ, Point von, Point bis)
    {
        if (typ == "synchron")
        {
            Pfeil(dc, von, bis);
            return;
        }
        var dx = bis.X - von.X;
        var ux = Math.Sign(dx == 0 ? 1 : dx);
        var l = 0.7 * F;
        var b = 0.35 * F;
        dc.DrawLine(Stift(1.3), bis, new Point(bis.X - ux * l, bis.Y - b));
        dc.DrawLine(Stift(1.3), bis, new Point(bis.X - ux * l, bis.Y + b));
    }

    private void Fragment(DrawingContext dc, EchtFragment f)
    {
        if (f.Von >= _y.Length || f.Bis >= _y.Length)
        {
            return;
        }
        var beteiligt = _s.Nachrichten.Skip(f.Von).Take(f.Bis - f.Von + 1).SelectMany(n => new[] { Spalte(n.Von), Spalte(n.Nach) }).ToList();
        var links = X(beteiligt.Min()) - _spalte * 0.42;
        var rechts = X(beteiligt.Max()) + _spalte * 0.42;
        var zeile = Text("Ag", Linie, 0.9).Height + 0.6 * F;
        var oben = _y[f.Von] - zeile - 1.6 * F - (f.SonstAb == f.Von ? 1.4 * F : 0);
        var unten = _y[f.Bis] + 0.8 * F + (_s.Nachrichten[f.Bis].Von == _s.Nachrichten[f.Bis].Nach ? 1.2 * F : 0) + 0.3 * F;
        var rahmen = new Rect(links, oben, rechts - links, unten - oben);
        dc.DrawRectangle(null, Stift(1.2, Leise), rahmen);
        var art = Text(f.Typ, Linie, 0.9, fett: true);
        var reiter = new StreamGeometry();
        var rb = art.Width + 1.2 * F;
        var rh = art.Height + 0.3 * F;
        using (var c = reiter.Open())
        {
            c.BeginFigure(new Point(links, oben), true);
            c.LineTo(new Point(links + rb, oben));
            c.LineTo(new Point(links + rb, oben + rh - 0.4 * F));
            c.LineTo(new Point(links + rb - 0.4 * F, oben + rh));
            c.LineTo(new Point(links, oben + rh));
            c.EndFigure(true);
        }
        dc.DrawGeometry(Flaeche, Stift(1.2, Leise), reiter);
        dc.DrawText(art, new Point(links + 0.4 * F, oben + 0.15 * F));
        if (f.Bedingung.Length > 0)
        {
            dc.DrawText(Text(f.Bedingung, Linie, 0.85), new Point(links + rb + 0.4 * F, oben + 0.2 * F));
        }
        if (f.SonstAb is { } ab && ab < _y.Length)
        {
            var sy = _y[ab] - zeile - 1.4 * F + 0.2 * F;
            dc.DrawLine(new Pen(Leise, Math.Max(1, F / 12), new DashStyle([5, 4], 0)), new Point(links, sy), new Point(rechts, sy));
            if (f.SonstBedingung.Length > 0)
            {
                dc.DrawText(Text(f.SonstBedingung, Linie, 0.85), new Point(links + 0.4 * F, sy + 0.15 * F));
            }
        }
    }

    /// <summary>Textfassung fuer den Screenreader und kleine Bildschirme.</summary>
    public static IReadOnlyList<string> Textfassung(EchtSequenz s)
    {
        string Name(string id) => s.Teilnehmer.FirstOrDefault(t => t.Id == id)?.Text ?? id;
        var zeilen = new List<string> { "Teilnehmer von links nach rechts: " + string.Join(", ", s.Teilnehmer.Select(t => t.Text + (t.Typ == "akteur" ? " (Akteur)" : ""))) + "." };
        for (var i = 0; i < s.Nachrichten.Count; i++)
        {
            foreach (var f in s.Fragmente.Where(f => f.Von == i))
            {
                zeilen.Add("Beginn Fragment " + f.Typ + " " + f.Bedingung);
            }
            foreach (var f in s.Fragmente.Where(f => f.SonstAb == i))
            {
                zeilen.Add("sonst " + f.SonstBedingung);
            }
            var n = s.Nachrichten[i];
            var art = n.Typ switch { "antwort" => "Antwort", "asynchron" => "asynchrone Nachricht", "erzeugen" => "erzeugt", _ => "Nachricht" };
            zeilen.Add((i + 1).ToString(CultureInfo.InvariantCulture) + ". " + Name(n.Von) + " an " + Name(n.Nach) + ": " + n.Text + " (" + art + ")");
            foreach (var f in s.Fragmente.Where(f => f.Bis == i))
            {
                zeilen.Add("Ende Fragment " + f.Typ);
            }
        }
        return zeilen;
    }
}

/// <summary>
/// Pruefung 2026 (Format 7): Achsen-Diagramm (Saeulen, Linie, Balken) aus Kategorien und Reihen; fehlende Werte (Eingabe noch
/// leer) bleiben frei. Skala von 0 bis zu einem runden Hoechstwert, Gitterlinien gestrichelt, Achsentitel.
/// </summary>
internal sealed partial class AchsenBild : EchtBild
{
    private string _art;
    private string _xTitel;
    private string _yTitel;
    private IReadOnlyList<string> _kategorien;
    private IReadOnlyList<(string Name, IReadOnlyList<double?> Werte)> _reihen;
    private double _breite;
    private double _hoehe;

    public AchsenBild(string art, string xTitel, string yTitel, IReadOnlyList<string> kategorien, IReadOnlyList<(string Name, IReadOnlyList<double?> Werte)> reihen)
    {
        (_art, _xTitel, _yTitel, _kategorien, _reihen) = (art, xTitel, yTitel, kategorien, reihen);
    }

    public static AchsenBild Aus(EchtAchsenDiagramm m) => new(m.Art, m.XTitel, m.YTitel + (m.Einheit.Length > 0 && m.Einheit != m.YTitel ? " (" + m.Einheit + ")" : ""),
        m.Kategorien, m.Reihen.Select(r => (r.Name, (IReadOnlyList<double?>)r.Werte.Select(w => (double?)w).ToList())).ToList());

    public void Setzen(string art, string xTitel, string yTitel, IReadOnlyList<(string Name, IReadOnlyList<double?> Werte)> reihen)
    {
        (_art, _xTitel, _yTitel, _reihen) = (art, xTitel, yTitel, reihen);
        InvalidateMeasure();
        InvalidateVisual();
    }

    protected override (double Mindest, double Bequem) Breiten()
    {
        var kat = _kategorien.Select(k => Text(k, Linie, 0.85).Width + 1.0 * F).DefaultIfEmpty(3 * F).Max();
        var min = 5 * F + _kategorien.Count * Math.Max(kat, 2.4 * F * Math.Max(1, _reihen.Count));
        return (Math.Max(min, 20 * F), Math.Max(min, 34 * F));
    }

    protected override Size Planen(double breite)
    {
        _breite = breite;
        _hoehe = 17 * F;
        return new Size(breite, _hoehe);
    }

    private static double Rund(double max)
    {
        if (max <= 0)
        {
            return 1;
        }
        var stufe = Math.Pow(10, Math.Floor(Math.Log10(max)));
        foreach (var f in new[] { 1.0, 2, 2.5, 4, 5, 10 })
        {
            if (f * stufe >= max)
            {
                return f * stufe;
            }
        }
        return 10 * stufe;
    }

    private IBrush? Farbe(int r) => r switch { 0 => Akzent, 1 => Leise, _ => Linie };

    public override void Render(DrawingContext dc)
    {
        var balken = _art == "balken";
        var max = Rund(_reihen.SelectMany(r => r.Werte).Where(w => w is not null).Select(w => w!.Value).DefaultIfEmpty(0).Max());
        var yt = Text(_yTitel, Linie, 0.9, fett: true);
        var xt = Text(_xTitel, Linie, 0.9, fett: true);
        var skalaBreite = Enumerable.Range(0, 5).Select(i => Text(Zahl(max * i / 4), Leise, 0.85).Width).Max();
        var katBreite = balken ? _kategorien.Select(k => Text(k, Linie, 0.85).Width).DefaultIfEmpty(0).Max() : 0;
        var links = 0.6 * F + Math.Max(skalaBreite, katBreite) + 0.6 * F;
        var oben = yt.Height + 0.8 * F;
        var legende = _reihen.Count > 1 ? Text("Ag", Linie, 0.85).Height + 0.4 * F : 0;
        var unten = _hoehe - xt.Height - Text("Ag", Linie, 0.85).Height - 1.0 * F - legende;
        var rechts = _breite - 1.0 * F;
        dc.DrawText(yt, new Point(0.4 * F, 0));
        dc.DrawText(xt, new Point(rechts - xt.Width, _hoehe - xt.Height - legende - 0.2 * F));
        var gitter = new Pen(Raster, 1, new DashStyle([2, 4], 0));
        for (var i = 0; i <= 4; i++)
        {
            var w = Text(Zahl(max * i / 4), Leise, 0.85);
            if (balken)
            {
                var x = links + (rechts - links) * i / 4;
                if (i > 0)
                {
                    dc.DrawLine(gitter, new Point(x, oben), new Point(x, unten));
                }
                dc.DrawText(w, new Point(x - w.Width / 2, unten + 0.2 * F));
            }
            else
            {
                var y = unten - (unten - oben) * i / 4;
                if (i > 0)
                {
                    dc.DrawLine(gitter, new Point(links, y), new Point(rechts, y));
                }
                dc.DrawText(w, new Point(links - 0.4 * F - w.Width, y - w.Height / 2));
            }
        }
        dc.DrawLine(Stift(1.4), new Point(links, oben - 0.4 * F), new Point(links, unten));
        dc.DrawLine(Stift(1.4), new Point(links, unten), new Point(rechts + 0.4 * F, unten));
        Pfeil(dc, new Point(links, unten), new Point(links, oben - 0.6 * F));
        Pfeil(dc, new Point(links, unten), new Point(rechts + 0.6 * F, unten));
        var n = Math.Max(1, _kategorien.Count);
        var r = Math.Max(1, _reihen.Count);
        var feld = ((balken ? unten - oben : rechts - links)) / n;
        var dicke = feld * 0.7 / r;
        for (var k = 0; k < _kategorien.Count; k++)
        {
            var kt = Text(_kategorien[k], Linie, 0.85);
            if (balken)
            {
                var ky = oben + (k + 0.5) * feld;
                dc.DrawText(kt, new Point(links - 0.4 * F - kt.Width, ky - kt.Height / 2));
            }
            else
            {
                var kx = links + (k + 0.5) * feld;
                dc.DrawText(kt, new Point(kx - kt.Width / 2, unten + 0.3 * F));
            }
        }
        for (var ri = 0; ri < _reihen.Count; ri++)
        {
            var werte = _reihen[ri].Werte;
            Point? vorher = null;
            for (var k = 0; k < _kategorien.Count && k < werte.Count; k++)
            {
                if (werte[k] is not { } w)
                {
                    vorher = null;
                    continue;
                }
                var anteil = Math.Clamp(w / max, 0, 1);
                switch (_art)
                {
                    case "balken":
                        var by = oben + k * feld + feld * 0.15 + ri * dicke;
                        dc.DrawRectangle(Farbe(ri), Stift(1.0), new Rect(links, by, (rechts - links) * anteil, dicke));
                        break;
                    case "linie":
                        var p = new Point(links + (k + 0.5) * feld, unten - (unten - oben) * anteil);
                        if (vorher is { } v)
                        {
                            dc.DrawLine(Stift(2, Farbe(ri)), v, p);
                        }
                        dc.DrawEllipse(Farbe(ri), null, p, 0.25 * F, 0.25 * F);
                        vorher = p;
                        break;
                    default:
                        var bx = links + k * feld + feld * 0.15 + ri * dicke;
                        var hoehe = (unten - oben) * anteil;
                        dc.DrawRectangle(Farbe(ri), Stift(1.0), new Rect(bx, unten - hoehe, dicke, hoehe));
                        break;
                }
            }
        }
        if (_reihen.Count > 1)
        {
            var x = links;
            for (var ri = 0; ri < _reihen.Count; ri++)
            {
                var name = Text(_reihen[ri].Name, Linie, 0.85);
                var y = _hoehe - name.Height - 0.1 * F;
                dc.DrawRectangle(Farbe(ri), null, new Rect(x, y + name.Height * 0.2, 0.8 * F, name.Height * 0.6));
                dc.DrawText(name, new Point(x + 1.1 * F, y));
                x += name.Width + 2.4 * F;
            }
        }
    }

    private static string Zahl(double w) => w.ToString("0.##", CultureInfo.GetCultureInfo("de-DE"));
}

/// <summary>
/// Pruefung 2026 (Format 7): Netzplan der Projektplanung mit Vorgangsknoten (oben FAZ | Dauer | FEZ, Mitte Kennung und Name,
/// unten SAZ | GP | FP | SEZ). Spalten nach der Stufe im Netz (laengster Weg vom Anfang), Pfeile vom Vorgaenger zum Nachfolger,
/// kritischer Pfad dick in der Akzentfarbe.
/// </summary>
internal sealed partial class ProjektnetzBild : EchtBild
{
    private readonly IReadOnlyList<EchtVorgang> _vorgaenge;
    private readonly Func<string, string> _wert;
    private readonly IReadOnlyCollection<(string Von, string Nach)> _pfeile;
    private readonly IReadOnlySet<string> _kritisch;
    private readonly Dictionary<string, (int Spalte, int Zeile)> _ort = new(StringComparer.Ordinal);
    private int _spalten;
    private int _zeilen;
    private double _knoten;
    private double _abstand;

    /// <param name="wert">Wert eines Felds ("A.faz"), leer = offen.</param>
    /// <param name="ort">Feste Stelle je Vorgang (Spalte, Zeile) aus der Eingabe (Nico L-24 Frage 2 b); null = nach Vorgaengern.</param>
    public ProjektnetzBild(IReadOnlyList<EchtVorgang> vorgaenge, Func<string, string> wert, IReadOnlyCollection<(string Von, string Nach)> pfeile,
        IReadOnlySet<string> kritisch, IReadOnlyDictionary<string, (int Spalte, int Zeile)>? ort = null)
    {
        (_vorgaenge, _wert, _pfeile, _kritisch) = (vorgaenge, wert, pfeile, kritisch);
        if (ort is not null && vorgaenge.All(v => ort.ContainsKey(v.Id)))
        {
            foreach (var v in vorgaenge)
            {
                _ort[v.Id] = ort[v.Id];
            }
            Freie = 1;
            _spalten = _ort.Values.Select(o => o.Spalte).DefaultIfEmpty(0).Max() + 1;
            _zeilen = _ort.Values.Select(o => o.Zeile).DefaultIfEmpty(0).Max() + 1;
            return;
        }
        var stufe = new Dictionary<string, int>(StringComparer.Ordinal);
        int Stufe(EchtVorgang v) => stufe.TryGetValue(v.Id, out var s) ? s
            : stufe[v.Id] = v.Vor.Select(x => _vorgaenge.FirstOrDefault(z => z.Id == x)).Where(z => z is not null).Select(z => Stufe(z!) + 1).DefaultIfEmpty(0).Max();
        foreach (var gruppe in _vorgaenge.GroupBy(Stufe))
        {
            var i = 0;
            foreach (var v in gruppe)
            {
                _ort[v.Id] = (gruppe.Key, i++);
            }
        }
        _spalten = _ort.Values.Select(o => o.Spalte).DefaultIfEmpty(0).Max() + 1;
        _zeilen = _ort.Values.Select(o => o.Zeile).DefaultIfEmpty(0).Max() + 1;
    }

    /// <summary>Freie Zeilen unter den Knoten (Platz zum Verschieben in der Eingabe).</summary>
    public int Freie { get; set; }

    /// <summary>Gewaehlter Vorgang (dicker Rahmen), Anfang eines Pfeils und Gummiband beim Ziehen.</summary>
    public string? Gewaehlt { get; set; }

    public string? PfeilAnfang { get; set; }

    public (Point Von, Point Bis)? Band { get; set; }

    /// <summary>Zielzelle beim Verschieben (gestrichelter Rahmen).</summary>
    public (int Spalte, int Zeile)? Ziel2 { get; set; }

    public IReadOnlyDictionary<string, (int Spalte, int Zeile)> Orte => _ort;

    /// <summary>Vorgang an eine andere Stelle des Rasters setzen (Eingabe, Nico L-24 Frage 2 b).</summary>
    public void Verschieben(string id, (int Spalte, int Zeile) ort)
    {
        _ort[id] = ort;
        InvalidateMeasure();
        InvalidateVisual();
    }

    /// <summary>Vorgang unter einem Punkt (mit etwas Rand fuer Finger), sonst null.</summary>
    public string? KnotenBei(Point p) => _ort.Keys.FirstOrDefault(id => Rahmen(id).Inflate(0.3 * F).Contains(p));

    /// <summary>Zelle des Rasters unter einem Punkt (nie negativ).</summary>
    public (int Spalte, int Zeile) ZelleBei(Point p) => (Math.Max(0, (int)Math.Floor((p.X - 0.4 * F + _abstand / 2) / (_knoten + _abstand))),
        Math.Max(0, (int)Math.Floor((p.Y - 0.4 * F + F) / (KnotenHoehe + 2.0 * F))));

    public Point Mitte(string id) => Rahmen(id).Center;

    private double KnotenMin => Math.Max(9.5 * F, _vorgaenge.Select(v => Text(v.Id + " " + v.Name, Linie, 0.9, fett: true).Width + 1.0 * F).DefaultIfEmpty(0).Max());

    // L-27 F-B3: bequem = so breit wie die Spalte (Knoten wachsen bis 16 F mit), damit das Bild die Karte fuellt
    protected override (double Mindest, double Bequem) Breiten() => (_spalten * (KnotenMin + 2.4 * F), _spalten * (Math.Max(KnotenMin, 16 * F) + 5 * F));

    protected override Size Planen(double breite)
    {
        _knoten = Math.Clamp(breite / _spalten - 3.5 * F, KnotenMin, Math.Max(KnotenMin, 16 * F));
        _abstand = Math.Max(2.4 * F, Math.Min(5 * F, breite / _spalten - _knoten));
        _spalten = _ort.Values.Select(o => o.Spalte).DefaultIfEmpty(0).Max() + 1;
        _zeilen = _ort.Values.Select(o => o.Zeile).DefaultIfEmpty(0).Max() + 1;
        return new Size(Math.Max(breite, _spalten * (_knoten + _abstand)), (_zeilen + 0.6 * Freie) * (KnotenHoehe + 2.0 * F) + 0.4 * F);
    }

    private double Zeile => Text("Ag", Linie, 0.9).Height + 0.3 * F;

    private double KnotenHoehe => 3 * Zeile;

    private Rect Rahmen(string id) => Rahmen(_ort[id]);

    private Rect Rahmen((int Spalte, int Zeile) o) =>
        new(0.4 * F + o.Spalte * (_knoten + _abstand), 0.4 * F + o.Zeile * (KnotenHoehe + 2.0 * F), _knoten, KnotenHoehe);

    /// <summary>Punkt am Rand von <paramref name="r"/> in Richtung <paramref name="ziel"/>.</summary>
    private static Point Rand(Rect r, Point ziel)
    {
        var d = ziel - r.Center;
        if (Math.Abs(d.X) < 0.01 && Math.Abs(d.Y) < 0.01)
        {
            return r.Center;
        }
        var k = Math.Min(Math.Abs(d.X) > 0.01 ? r.Width / 2 / Math.Abs(d.X) : double.MaxValue, Math.Abs(d.Y) > 0.01 ? r.Height / 2 / Math.Abs(d.Y) : double.MaxValue);
        return r.Center + d * k;
    }

    public override void Render(DrawingContext dc)
    {
        foreach (var (von, nach) in _pfeile)
        {
            if (!_ort.ContainsKey(von) || !_ort.ContainsKey(nach))
            {
                continue;
            }
            var a = Rahmen(von);
            var b = Rahmen(nach);
            var kritisch = _kritisch.Contains(von) && _kritisch.Contains(nach);
            // gleiche Zeile, Ziel rechts: wie auf Papier von Seite zu Seite; sonst auf dem kuerzesten Weg zwischen den Raendern
            var waagerecht = Math.Abs(a.Center.Y - b.Center.Y) < 0.5 && b.Left > a.Right;
            var p1 = waagerecht ? new Point(a.Right, a.Center.Y) : Rand(a, b.Center);
            var p2 = waagerecht ? new Point(b.Left, b.Center.Y) : Rand(b, a.Center);
            dc.DrawLine(kritisch ? Stift(2.6, Akzent) : Stift(1.4), p1, p2);
            Pfeil(dc, p1, p2);
        }
        if (Ziel2 is { } zz)
        {
            dc.DrawRectangle(null, new Pen(Akzent, 1.6, new DashStyle([4, 3], 0)), Rahmen(zz).Deflate(1));
        }
        foreach (var v in _vorgaenge)
        {
            var r = Rahmen(v.Id);
            var kritisch = _kritisch.Contains(v.Id);
            // gewaehlt: Rahmen in Schriftfarbe mit Abstand (die Akzentfarbe gehoert dem kritischen Pfad); Pfeilanfang: gestrichelt
            if (v.Id == Gewaehlt)
            {
                dc.DrawRectangle(null, new Pen(Linie, 2.5), r.Inflate(0.4 * F), 0.3 * F, 0.3 * F);
            }
            if (v.Id == PfeilAnfang)
            {
                dc.DrawRectangle(null, new Pen(Akzent, 3.0, new DashStyle([5, 3], 0)), r.Inflate(0.4 * F), 0.3 * F, 0.3 * F);
            }
            var stift = kritisch ? Stift(2.6, Akzent) : Stift(1.4);
            dc.DrawRectangle(Grund, stift, r);
            var z = Zeile;
            var duenn = Stift(1.0);
            dc.DrawLine(duenn, new Point(r.Left, r.Top + z), new Point(r.Right, r.Top + z));
            dc.DrawLine(duenn, new Point(r.Left, r.Top + 2 * z), new Point(r.Right, r.Top + 2 * z));
            Zellen(dc, r, r.Top, [v.Id + ".faz", "#" + v.Dauer.ToString(CultureInfo.InvariantCulture), v.Id + ".fez"], duenn);
            var name = Text(v.Id + " " + v.Name, Linie, 0.9, fett: true);
            dc.DrawText(name, new Point(r.Center.X - name.Width / 2, r.Top + z + 0.15 * F));
            Zellen(dc, r, r.Top + 2 * z, [v.Id + ".saz", v.Id + ".gp", v.Id + ".fp", v.Id + ".sez"], duenn);
        }
        BandZeichnen(dc);
    }

    private void BandZeichnen(DrawingContext dc)
    {
        if (Band is { } band)
        {
            dc.DrawLine(new Pen(Akzent, 3.0, new DashStyle([5, 3], 0)), band.Von, band.Bis);
            dc.DrawEllipse(null, new Pen(Akzent, 2.5), band.Bis, 0.9 * F, 0.9 * F);
        }
    }

    private void Zellen(DrawingContext dc, Rect r, double oben, IReadOnlyList<string> felder, Pen duenn)
    {
        var b = r.Width / felder.Count;
        for (var i = 0; i < felder.Count; i++)
        {
            if (i > 0)
            {
                dc.DrawLine(duenn, new Point(r.Left + i * b, oben), new Point(r.Left + i * b, oben + Zeile));
            }
            var f = felder[i];
            var fest = f.StartsWith('#');
            var wert = fest ? f[1..] : _wert(f);
            var name = fest ? "D" : f.Split('.')[1].ToUpperInvariant();
            var t = wert.Length > 0 ? Text(wert, fest ? Leise : Linie, 0.9, fett: !fest) : Text(name, Leise, 0.9);   // L-27 F-B2: Feldname lesbar wie die Dauer
            dc.DrawText(t, new Point(r.Left + i * b + b / 2 - t.Width / 2, oben + Zeile / 2 - t.Height / 2));
        }
    }
}

/// <summary>
/// Pruefung 2026 (Format 7): Skizzenflaeche. Freies Zeichnen mit Maus, Stift oder Finger auf leerem Grund oder Kaestchen;
/// Striche in Koordinaten 0 bis 1000 (Breite) gespeichert, damit PC und Handy dieselbe Skizze zeigen. Seitenverhaeltnis fest 5:3.
/// </summary>
internal sealed partial class SkizzenFlaeche : EchtBild
{
    private readonly bool _kaestchen;
    private readonly List<List<Point>> _striche;
    private List<Point>? _jetzt;
    private double _breite;

    public SkizzenFlaeche(bool kaestchen, IReadOnlyList<IReadOnlyList<Point>> striche, bool bearbeitbar)
    {
        _kaestchen = kaestchen;
        _striche = striche.Select(s => s.ToList()).ToList();
        if (bearbeitbar)
        {
            // Godot: Maus und Finger (Godot macht aus dem Finger Mausereignisse) ueber GuiInput statt der Pointer-Ereignisse der App;
            // ein gedrueckter Knopf haelt die Ereignisse bei diesem Control (wie Pointer.Capture), AcceptEvent statt Handled und
            // PreventGestureRecognition (Finger: zeichnen statt Seite wischen)
            MouseDefaultCursorShape = CursorShape.Cross;
            MouseFilter = MouseFilterEnum.Stop;
            FingerWischen.Halten(this);   // EE-W52: Zeichenflaeche, der Finger zeichnet (nicht die Seite)
            GuiInput += e =>
            {
                switch (e)
                {
                    case GD.InputEventMouseButton { ButtonIndex: GD.MouseButton.Left, Pressed: true } druck:
                        _jetzt = [Normal(new Point(druck.Position.X, druck.Position.Y))];
                        _striche.Add(_jetzt);
                        AcceptEvent();
                        InvalidateVisual();
                        break;
                    case GD.InputEventMouseMotion zug when _jetzt is not null:
                        _jetzt.Add(Normal(new Point(zug.Position.X, zug.Position.Y)));
                        AcceptEvent();
                        InvalidateVisual();
                        break;
                    case GD.InputEventMouseButton { ButtonIndex: GD.MouseButton.Left, Pressed: false } when _jetzt is not null:
                        _jetzt = null;
                        AcceptEvent();
                        Geaendert?.Invoke();
                        break;
                }
            };
        }
    }

    public event Action? Geaendert;

    public IReadOnlyList<IReadOnlyList<Point>> Striche => _striche;

    public void Rueckgaengig()
    {
        if (_striche.Count > 0)
        {
            _striche.RemoveAt(_striche.Count - 1);
            InvalidateVisual();
            Geaendert?.Invoke();
        }
    }

    public void Leeren()
    {
        _striche.Clear();
        InvalidateVisual();
        Geaendert?.Invoke();
    }

    private Point Normal(Point p) => _breite <= 0 ? p : new Point(Math.Clamp(p.X / _breite * 1000, 0, 1000), Math.Clamp(p.Y / _breite * 1000, 0, 600));

    protected override (double Mindest, double Bequem) Breiten() => (18 * F, 60 * F);

    protected override Size Planen(double breite)
    {
        _breite = breite;
        return new Size(breite, breite * 0.6);
    }

    public override void Render(DrawingContext dc)
    {
        var hoehe = _breite * 0.6;
        dc.DrawRectangle(Grund, Stift(1.2, Raster), new Rect(0.5, 0.5, _breite - 1, hoehe - 1), 0.4 * F, 0.4 * F);
        if (_kaestchen)
        {
            var schritt = _breite / 40;
            var stift = new Pen(Raster, 0.6);
            for (var x = schritt; x < _breite - 1; x += schritt)
            {
                dc.DrawLine(stift, new Point(x, 1), new Point(x, hoehe - 1));
            }
            for (var y = schritt; y < hoehe - 1; y += schritt)
            {
                dc.DrawLine(stift, new Point(1, y), new Point(_breite - 1, y));
            }
        }
        var f = _breite / 1000;
        var linie = new Pen(Linie, Math.Max(1.5, 0.16 * F), lineCap: PenLineCap.Round, lineJoin: PenLineJoin.Round);
        foreach (var s in _striche)
        {
            if (s.Count == 1)
            {
                dc.DrawEllipse(Linie, null, new Point(s[0].X * f, s[0].Y * f), linie.Thickness / 2, linie.Thickness / 2);
                continue;
            }
            for (var i = 1; i < s.Count; i++)
            {
                dc.DrawLine(linie, new Point(s[i - 1].X * f, s[i - 1].Y * f), new Point(s[i].X * f, s[i].Y * f));
            }
        }
    }

    /// <summary>Striche als JSON (je Strich eine Liste x, y, x, y ... auf ganze Zahlen gerundet).</summary>
    public string Json => _striche.Count == 0 ? "" : "{\"striche\":[" + string.Join(",", _striche.Select(s => "["
        + string.Join(",", s.SelectMany(p => new[] { (int)Math.Round(p.X), (int)Math.Round(p.Y) }).Select(i => i.ToString(CultureInfo.InvariantCulture))) + "]")) + "]}";

    public static IReadOnlyList<IReadOnlyList<Point>> Lesen(string json)
    {
        if (json.Length == 0)
        {
            return [];
        }
        try
        {
            var k = System.Text.Json.Nodes.JsonNode.Parse(json)?["striche"]?.AsArray();
            return k is null ? [] : k.Select(s => (IReadOnlyList<Point>)s!.AsArray().Select(x => x!.GetValue<double>()).Chunk(2)
                .Where(c => c.Length == 2).Select(c => new Point(c[0], c[1])).ToList()).ToList();
        }
        catch (Exception e) when (e is System.Text.Json.JsonException or InvalidOperationException or FormatException)
        {
            return [];
        }
    }
}

/// <summary>Pruefung 2026 (Format 7): Bilder der neuen Anlagen und Antwortformen samt Textfassung.</summary>
internal static class EchtBilder2026
{
    public static GD.VBoxContainer Sequenz(Palette p, EchtSequenz s, string titel, bool alsText = false)
    {
        EchtBild.Farbwelt = p;
        return EchtBilder.MitText(p, new SequenzBild(s), titel, [], SequenzBild.Textfassung(s), [], alsText);
    }

    public static GD.VBoxContainer Achsen(Palette p, EchtAchsenDiagramm m, string titel, bool alsText = false)
    {
        EchtBild.Farbwelt = p;
        return EchtBilder.MitText(p, AchsenBild.Aus(m), titel, [], new[] { m.XTitel + " / " + m.YTitel + ":" }
            .Concat(m.Reihen.SelectMany(r => m.Kategorien.Select((k, i) => (m.Reihen.Count > 1 ? r.Name + ", " : "") + k + ": "
                + r.Werte[i].ToString("0.##", CultureInfo.GetCultureInfo("de-DE"))))).ToList(), [], alsText);
    }

    public static GD.VBoxContainer Projektnetz(Palette p, EchtProjektnetz netz, string titel, bool alsText = false)
    {
        EchtBild.Farbwelt = p;
        var z = netz.Zeiten;
        var kritisch = z.Where(x => x.Value.Kritisch).Select(x => x.Key).ToHashSet(StringComparer.Ordinal);
        var pfeile = netz.Vorgaenge.SelectMany(v => v.Vor.Select(x => (x, v.Id))).ToList();
        string Wert(string f) => z[f.Split('.')[0]].Wert(f.Split('.')[1]).ToString(CultureInfo.InvariantCulture);
        var text = netz.Vorgaenge.Select(v => v.Id + " " + v.Name + " (" + v.Dauer.ToString(CultureInfo.InvariantCulture) + " " + netz.Einheit + "): "
            + string.Join(", ", EchtProjektnetzRechnung.AlleFelder.Select(f => f.ToUpperInvariant() + " " + Wert(v.Id + "." + f)))
            + (v.Vor.Count > 0 ? "; nach " + string.Join(", ", v.Vor) : "")).Append("Kritischer Pfad: " + string.Join(" – ",
            netz.Vorgaenge.Where(v => kritisch.Contains(v.Id)).Select(v => v.Id))).ToList();
        return EchtBilder.MitText(p, new ProjektnetzBild(netz.Vorgaenge, Wert, pfeile, kritisch), titel, [], text, [], alsText);
    }

    /// <summary>Datenbank-Anlage: je Tabelle das Modell (Kopf mit Schluesseln), mit Daten, wenn die Anlage sie zeigt.</summary>
    public static GD.VBoxContainer Datenbank(Palette p, EchtDatenbank db)
    {
        EchtBild.Farbwelt = p;
        var teil = AppStil.Stapel(12);
        var daten = db.Zeigen != "modell";
        foreach (var t in db.Tabellen)
        {
            teil.AddChild(new Bildkasten(p, TabelleBild.Aus(t, daten)));
        }
        teil.AddChild(new LernText("Unterstrichen = Primärschlüssel, → = Fremdschlüssel auf die Tabelle. Heute ist der "
            + DateTime.ParseExact(db.Heute, "yyyy-MM-dd", CultureInfo.InvariantCulture).ToString("dd.MM.yyyy", CultureInfo.InvariantCulture)
            + " (CURRENT_DATE).", AppStil.Klein, false, AppStil.F(p, "muted")));
        return teil;
    }

    /// <summary>
    /// Sinnbilder der eEPK als Anlage: jedes Sinnbild einzeln gezeichnet, untereinander mit Namen daneben (Nico L-24 Frage 4 b:
    /// kein seitliches Wischen, auch am Handy), dazu Kontrollfluss und Zuordnung.
    /// </summary>
    public static GD.VBoxContainer SinnbilderEpk(Palette p, bool alsText)
    {
        EchtBild.Farbwelt = p;
        var liste = new SinnbildListe();
        foreach (var (typ, text, name) in new (string Typ, string Text, string Name)[]
        {
            ("ereignis", "Ereignis", "Ereignis"), ("funktion", "Funktion", "Funktion"), ("org", "Org.-Einheit", "Organisationseinheit"),
            ("info", "Informations­objekt", "Informationsobjekt"), ("wegweiser", "Prozess­wegweiser", "Prozesswegweiser"),
            ("und", "", "UND-Konnektor (∧)"), ("oder", "", "ODER-Konnektor (∨)"), ("xor", "", "XOR-Konnektor (exklusives ODER)"),
        })
        {
            var bild = new DiagrammBild(new EchtDiagramm(EchtZeichnung.Epk, [new EchtElement("s", typ, text, 0, 0, false)], []))
            {
                AccessibilityName = "Sinnbild " + name,
            };
            liste.AddChild(bild);
            liste.AddChild(new LernText(name, AppStil.Normal, false, AppStil.F(p, "text")));
        }
        return EchtBilder.MitText(p, liste, [],
            ["Ereignis: Sechseck", "Funktion: Rechteck mit runden Ecken", "Organisationseinheit: Ellipse mit Strich", "Informationsobjekt: Rechteck",
             "Prozesswegweiser: Funktion vor Sechseck", "Konnektoren: Kreis mit ∧ (UND), ∨ (ODER), XOR (exklusives ODER)"],
            ["Kontrollfluss: Pfeil. Zuordnung: Linie (zum Informationsobjekt mit Pfeil in Richtung der Daten)."],
            alsText);
    }
}

/// <summary>
/// Sinnbilder der eEPK (Nico L-24 Frage 4 b): Kinder paarweise (Sinnbild, Name). Untereinander, der Name rechts neben dem Sinnbild,
/// alle Namen buendig; reicht die Breite dafuer nicht (Handy mit grosser Schrift), steht der Name unter seinem Sinnbild, damit kein
/// Wort getrennt wird. Nie seitlich wischen. Godot: Container statt Panel der App; MeasureOverride wird zu Planen (bei jeder neuen
/// Breite, Mindestgroesse = Hoehe fuer diese Breite), ArrangeOverride zu SortChildren. Rechnung wie die App.
/// </summary>
internal sealed partial class SinnbildListe : GD.Container
{
    private const double Luecke = 12;
    private const double Zeilenabstand = 6;
    private bool _nebeneinander;
    private double _links;
    private Size _groesse;
    private float _geplant = -1;

    public SinnbildListe()
    {
        SizeFlagsHorizontal = SizeFlags.ExpandFill;
        MouseFilter = MouseFilterEnum.Pass;
        Resized += () =>
        {
            if (Math.Abs(Size.X - _geplant) > 0.5)
            {
                Planen(Size.X);
                UpdateMinimumSize();
                QueueSort();
            }
        };
    }

    private List<GD.Control[]> Paare() => GetChildren().OfType<GD.Control>().Chunk(2).Where(p => p.Length == 2).ToList();

    /// <summary>Schrift und Groesse eines Namens (Label der Lernseiten).</summary>
    private static (GD.Font Schrift, int Groesse) Schrift(GD.Control name) => (name.GetThemeFont("font"), name.GetThemeFontSize("font_size"));

    /// <summary>Breite des laengsten Worts des Namens (der Name darf nur an Leerzeichen umbrechen).</summary>
    private static double LaengstesWort(GD.Control name)
    {
        if (name is not GD.Label t)
        {
            return name.GetCombinedMinimumSize().X;
        }
        var (schrift, groesse) = Schrift(t);
        return t.Text.Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Select(w => (double)schrift.GetStringSize(w, GD.HorizontalAlignment.Left, -1, groesse).X).DefaultIfEmpty(0).Max() + 1;
    }

    /// <summary>DesiredSize der App: Sinnbild in bequemer Breite, Name mit Hoechstbreite umbrochen.</summary>
    private static Size Messen(GD.Control c, double breite)
    {
        if (c is EchtBild bild)
        {
            bild.Ziel = double.PositiveInfinity;
            return bild.Messen();
        }
        if (c is GD.Label t)
        {
            var (schrift, groesse) = Schrift(t);
            var g = schrift.GetMultilineStringSize(t.Text, GD.HorizontalAlignment.Left, double.IsInfinity(breite) ? -1 : (float)breite, groesse,
                -1, GD.TextServer.LineBreakFlag.Mandatory | GD.TextServer.LineBreakFlag.WordBound);
            return new Size(Math.Ceiling(g.X), Math.Ceiling(g.Y));
        }
        var m = c.GetCombinedMinimumSize();
        return new Size(m.X, m.Y);
    }

    private void Planen(double verfuegbar)
    {
        _geplant = (float)verfuegbar;
        if (verfuegbar <= 0)
        {
            verfuegbar = double.PositiveInfinity;
        }
        var paare = Paare();
        _links = paare.Select(p => Messen(p[0], double.PositiveInfinity).Width).DefaultIfEmpty(0).Max();
        // nebeneinander, solange jedes Wort jedes Namens neben das breiteste Sinnbild passt (lange Namen brechen an Leerzeichen um)
        _nebeneinander = double.IsInfinity(verfuegbar)
            || _links + Luecke + paare.Select(p => LaengstesWort(p[1])).DefaultIfEmpty(0).Max() <= verfuegbar;
        var rechts = double.IsInfinity(verfuegbar) ? double.PositiveInfinity : Math.Max(0, verfuegbar - _links - Luecke);
        var breite = 0.0;
        var hoehe = 0.0;
        foreach (var p in paare)
        {
            var bild = Messen(p[0], double.PositiveInfinity);
            if (_nebeneinander)
            {
                var name = Messen(p[1], rechts);
                breite = Math.Max(breite, _links + Luecke + name.Width);
                hoehe += Math.Max(bild.Height, name.Height) + Zeilenabstand;
            }
            else
            {
                var name = Messen(p[1], verfuegbar);
                breite = Math.Max(breite, Math.Max(bild.Width, name.Width));
                hoehe += bild.Height + Zeilenabstand + name.Height + (2 * Zeilenabstand);
            }
        }
        _groesse = new Size(breite, Math.Max(0, hoehe - (_nebeneinander ? Zeilenabstand : 2 * Zeilenabstand)));
    }

    /// <summary>
    /// Mindestgroesse: breit wie das breiteste Sinnbild (die App gibt ihre Wunschbreite an die Spalte ab, die nie breiter wird),
    /// hoch wie die Liste bei der jetzigen Breite.
    /// </summary>
    public override GD.Vector2 _GetMinimumSize()
    {
        if (_geplant < 0)
        {
            Planen(Size.X);
        }
        return new GD.Vector2((float)Math.Ceiling(_links), (float)Math.Ceiling(_groesse.Height));
    }

    public override void _Notification(int what)
    {
        if (what != NotificationSortChildren)
        {
            return;
        }
        var breiteJetzt = (double)Size.X;
        var y = 0.0;
        var rechts = Math.Max(0, breiteJetzt - _links - Luecke);
        foreach (var p in Paare())
        {
            var (bild, name) = (p[0], p[1]);
            var b = Messen(bild, double.PositiveInfinity);
            if (_nebeneinander)
            {
                var n = Messen(name, rechts);
                var h = Math.Max(b.Height, n.Height);
                Setzen(bild, new Rect(0, y + ((h - b.Height) / 2), b.Width, b.Height));
                Setzen(name, new Rect(_links + Luecke, y + ((h - n.Height) / 2), rechts, n.Height));
                y += h + Zeilenabstand;
            }
            else
            {
                var n = Messen(name, breiteJetzt);
                Setzen(bild, new Rect(0, y, b.Width, b.Height));
                y += b.Height + Zeilenabstand;
                Setzen(name, new Rect(0, y, breiteJetzt, n.Height));
                y += n.Height + (2 * Zeilenabstand);
            }
        }
    }

    private void Setzen(GD.Control c, Rect r) => FitChildInRect(c, new GD.Rect2((float)r.X, (float)r.Y, (float)r.Width, (float)r.Height));

    /// <summary>Fuer den Start-Test: steht der Name neben dem Sinnbild (sonst darunter)?</summary>
    public bool Nebeneinander => _nebeneinander;
}
