using System.Globalization;
using Godot;
using Lernplattform.Core.Hilfe;
using Lernplattform.GodotLernen.Seiten;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotLernen;

/// <summary>
/// Eine Engine U6 (Teil GU, Plan EE-12): Layoutpruefung (Regeln 1 bis 14, <see cref="LayoutRegeln"/>) und Messpunkte (400 ms) auf dem
/// Godot-Baum, gleich streng wie der Start-Test der App (<c>AutoMessung.LayoutAsync</c>: jede Seite in den Fenstergroessen schmal
/// 384 x 832, Grenze ceil(720 x Schriftfaktor) x 880 und PC 1360 x 880; die Schriftstufe waehlt <c>--schrift</c>, je Stufe ein Lauf,
/// Skript <c>werkzeuge/godot/layoutprobe.sh</c>). Schalter <c>--layoutprobe</c>: Start, Fragen-Lernen (Frage und Antwort), zurueck,
/// Arkade-Liste (wenn die Karte da ist), Lernen noch einmal; dann Ende. Zeilen <c>LERNPROBE layout &lt;seite&gt; &lt;groesse&gt; frei</c>,
/// <c>LERNPROBE messpunkt &lt;name&gt; &lt;ms&gt; ms</c>, Funde als <c>LERNPROBE FEHLER ...</c>.
/// Gegenprobe <c>--layout-gegenprobe</c>: legt auf dem Startbildschirm eine Karte mit einem zu langen Wort, einem zu breiten Knopf
/// ohne Namen und einem Nur-Lese-Feld in den echten Baum; die Pruefung muss dort (1), (2), (11) und (12) finden (Skript prueft das).
/// </summary>
public partial class LernStart
{
    /// <summary>Grenze je Messpunkt wie im Start-Test der App (Messpunkte 400 ms).</summary>
    public const double MesspunktGrenzeMs = 400;

    private bool LayoutProbe => _args.Contains("--layoutprobe");

    private int _layoutFunde;

    private static (string Name, int B, int H)[] LayoutGroessen() =>
    [
        ("schmal", 384, 832),
        ("grenze", (int)Math.Ceiling(720 * AppStil.Faktor), 880),
        ("pc", 1360, 880),
    ];

    private async Task LayoutPruefen(string seite, Control? wurzel)
    {
        if (!LayoutProbe)
        {
            return;
        }
        if (wurzel is null || !wurzel.IsVisibleInTree())
        {
            GD.Print($"LERNPROBE FEHLER layout {seite}: Seite nicht sichtbar");
            _layoutFunde++;
            return;
        }
        var fenster = GetWindow();
        var vorher = fenster.Size;
        foreach (var (name, b, h) in LayoutGroessen())
        {
            fenster.Size = new Vector2I(b, h);
            await Bild();
            await Bild();
            var sicht = GetViewport().GetVisibleRect().Size;
            var ist = $"{name} {sicht.X:0}x{sicht.Y:0}";
            // wie die App (Sammelliste 196): die verlangte Groesse muss wirklich erreicht sein, sonst prueft sie still eine kleinere
            if (sicht.X < b - LayoutRegeln.Toleranz || sicht.Y < h - LayoutRegeln.Toleranz)
            {
                GD.Print($"LERNPROBE FEHLER layout {seite} {ist}: Groesse {b}x{h} nicht erreicht (Bildschirm zu klein)");
                _layoutFunde++;
            }
            var teile = LayoutSammler.Sammeln(wurzel);
            var funde = LayoutRegeln.Pruefe(teile, sicht.X);
            foreach (var f in funde)
            {
                GD.Print($"LERNPROBE FEHLER layout {seite} {ist} {_messung["schrift"]}: {f}");
            }
            _layoutFunde += funde.Count;
            if (funde.Count == 0)
            {
                GD.Print($"LERNPROBE layout {seite} {ist} {_messung["schrift"]} frei ({teile.Count} Teile)");
            }
        }
        fenster.Size = vorher;
        await Bild();
        await Bild();
    }

    /// <summary>Gegenprobe: eine Karte mit drei absichtlichen Fehlern in den echten Startbildschirm.</summary>
    private void LayoutGegenprobeEinbauen(Control start)
    {
        if (!_args.Contains("--layout-gegenprobe"))
        {
            return;
        }
        var karte = new PanelContainer { Name = "LayoutGegenprobe", CustomMinimumSize = new Vector2(120, 0), SizeFlagsHorizontal = SizeFlags.ShrinkBegin };
        karte.AddThemeStyleboxOverride("panel", LernThema.Kasten(AppStil.F(_palette, "card"), AppStil.F(_palette, "border"), 1, 8, 8));
        var spalte = new VBoxContainer();
        karte.AddChild(spalte);
        var text = AppStil.Text("Donaudampfschifffahrtsgesellschaftskapitaensmuetzenhalterung", AppStil.Normal, false, AppStil.F(_palette, "text"));
        text.CustomMinimumSize = new Vector2(100, 0);
        spalte.AddChild(text);
        // ein Knopf, der breiter ist als die Karte (feste Lage ausserhalb des Containers) und keinen Namen hat
        var huelle = new Control { CustomMinimumSize = new Vector2(100, 40) };
        huelle.AddChild(new Button { Size = new Vector2(400, 40), Position = new Vector2(0, 0), FocusMode = FocusModeEnum.All, Icon = null, AccessibilityName = "" });
        spalte.AddChild(huelle);
        spalte.AddChild(new LineEdit { Text = "nur lesen", Editable = false, CustomMinimumSize = new Vector2(100, 30), AccessibilityName = "Probe" });
        karte.Position = new Vector2(20, 120);
        start.AddChild(karte);
        GD.Print("LERNPROBE layout gegenprobe eingebaut");
    }

    private double Messpunkt(string name, double ms)
    {
        var text = ms.ToString("0.0", CultureInfo.InvariantCulture);
        if (ms > MesspunktGrenzeMs)
        {
            GD.Print($"LERNPROBE FEHLER messpunkt {name} {text} ms (Grenze {MesspunktGrenzeMs:0} ms)");
            _layoutFunde++;
        }
        else
        {
            GD.Print($"LERNPROBE messpunkt {name} {text} ms");
        }
        return ms;
    }

    /// <summary>
    /// U6 (GU 69, Schalter <c>--layoutprobe --seiten</c>): der Lernteil der einen App ueber die Seitenwahl (wie <c>MainView.Zeige</c>):
    /// Dashboard im Rahmen, dann jede Seite der Kopfleiste (<c>Navigation.KopfPc</c>, ohne das Spiel und seine Orte) ueber denselben Weg wie ein
    /// Antippen. Je Seite Messpunkt <c>seite_&lt;id&gt;</c> (bis zum ersten Bild) und Layoutpruefung in allen drei Groessen, nachdem die
    /// Seite ihre Werte geladen hat. Seiten, die der Godot-Teil noch nicht hat, stehen in der Zeile <c>LERNPROBE seiten offen</c>
    /// (U2 baut sie; mit der Umstellung der Hauptszene muss die Zeile leer sein).
    /// </summary>
    private async Task SeitenLayoutLauf()
    {
        // A 1.69.1 (Weisung EE-W62n, Nico 02.01.2027 15:43 Karte A): seite_dashboard misst wie die echte App. Dort steht zuerst der
        // Startbildschirm "Lernen | Spielen", das Programm laedt im Hintergrund, erst der Tipp auf "Lernen" baut das Dashboard
        // (HauptwegZeigen). Der alte Messweg (Dashboard im ersten Augenblick ohne Startbildschirm) laeuft mit --kaltstart als eigener
        // Lauf von layoutprobe.sh und zeigt seinen Wert nur an (Zeile "kaltstart", ohne Urteil, Sammelliste 656).
        var kaltstart = _args.Contains("--kaltstart");
        Control? start = null;
        if (!kaltstart)
        {
            start = StartBildschirm(out _, out _);
            AddChild(start);
            await Bild();
            var t = SeitStart;
            await LernProgramm.LernstandOffen;
            await Lernplattform.Programm.Zustand.Inhalte;
            await Lernplattform.Programm.Zustand.DashboardInhalte;
            await Bild();
            GD.Print($"LERNPROBE seiten nach startbildschirm: start gezeigt, laden fertig nach {(SeitStart - t).ToString("0.0", CultureInfo.InvariantCulture)} ms");
        }
        var wahl = new Seitenwahl(_palette);
        var t0 = SeitStart;
        var rahmen = wahl.Rahmen("dashboard", () => GodotEnde.Beenden(GetTree()));
        if (rahmen is null)
        {
            GD.Print("LERNPROBE FEHLER seiten: Dashboard baut nicht");
            GD.Print("LERNPROBE layout fertig funde=1");
            GodotEnde.Beenden(GetTree());
            return;
        }
        AddChild(rahmen);
        if (start is not null)
        {
            start.Visible = false;   // wie SeiteZeigen(lernen: true) nach dem Tipp auf "Lernen"
        }
        await Bild();
        if (kaltstart)
        {
            GD.Print($"LERNPROBE kaltstart seite_dashboard {(SeitStart - t0).ToString("0.0", CultureInfo.InvariantCulture)} ms (Kaltstart ohne Startbildschirm, nur Anzeige, Sammelliste 656)");
            GD.Print("LERNPROBE layout fertig funde=0");
            GodotEnde.Beenden(GetTree());
            return;
        }
        Messpunkt("seite_dashboard", SeitStart - t0);
        await SeitenGeladen(wahl);
        await LayoutPruefen("dashboard", rahmen);
        var offen = new List<string>();
        var geprueft = 1;
        // ohne das Spiel und seine Orte (Bereich SPIEL: Brotkrumen der Stadt, keine Seiten des Lernteils)
        foreach (var id in Core.Texte.Navigation.KopfPc.Where(k => k.Bereich != "SPIEL").Select(k => k.Id)
                     .Where(id => id is not "dashboard" and not SpielTeil.Seite).Distinct())
        {
            t0 = SeitStart;
            wahl.Zeige(id);
            await Bild();
            if (wahl.Aktuell != id)
            {
                offen.Add(id);
                continue;
            }
            Messpunkt("seite_" + id, SeitStart - t0);
            await SeitenGeladen(wahl);
            await LayoutPruefen(id, rahmen);
            geprueft++;
        }
        // U2 (GU 70): Rundgang (alle fuenf Seiten) wie "Rundgang starten" der Hilfe, als Probe (speichert nichts)
        t0 = SeitStart;
        if (RundgangEbene.Probe(this, _palette) is { } rundgang)
        {
            await Bild();
            Messpunkt("rundgang_zeigen", SeitStart - t0);
            for (var i = 0; i < RundgangAblauf.Anzahl; i++)
            {
                rundgang.Springen(i);
                await Bild();
                await LayoutPruefen("rundgang_" + (i + 1), rundgang.Karte);
            }
            rundgang.Ueberspringen();
            geprueft++;
        }
        else
        {
            offen.Add("rundgang");
        }
        GD.Print($"LERNPROBE seiten geprueft={geprueft} offen={offen.Count} {string.Join(",", offen)}");
        GD.Print($"LERNPROBE layout fertig funde={_layoutFunde}");
        GodotEnde.Beenden(GetTree());
    }

    /// <summary>Wartet, bis jede gebaute Seite ihre Werte geladen hat (Dashboard, Karteikarten), dann zwei Bilder.</summary>
    private async Task SeitenGeladen(Seitenwahl wahl)
    {
        foreach (var seite in wahl.Gebaut)
        {
            // jede Seite mit Hintergrund-Laden meldet es ueber ISeiteGeladen (EE: keine Liste je Seite mehr noetig)
            await (seite is ISeiteGeladen g ? g.Geladen : Task.CompletedTask);
        }
        await Bild();
        await Bild();
    }

    /// <summary>Ablauf nach der ersten Frage: Antwort, naechste Frage, zurueck, Arkade, Lernen noch einmal; dann Ende.</summary>
    private async Task LayoutLauf(FragenLernen seite, double ersteFrageMs)
    {
        Messpunkt("lernen_oeffnen", ersteFrageMs);
        await LayoutPruefen("frage", _lernSeite);
        var t0 = SeitStart;
        seite.ErsteOptionWaehlenUndEinreichen();
        await Bild();
        Messpunkt("antwort_zeigen", SeitStart - t0);
        await LayoutPruefen("antwort", _lernSeite);
        t0 = SeitStart;
        seite.Weiter();
        await Bild();
        Messpunkt("naechste_frage", SeitStart - t0);
        t0 = SeitStart;
        EineSeiteZurueck();
        await Bild();
        Messpunkt("zurueck_zum_start", SeitStart - t0);
        if (_arkadeKarte && _start is not null)
        {
            t0 = SeitStart;
            ArkadeZeigen();
            await Bild();
            Messpunkt("arkade_oeffnen", SeitStart - t0);
            await LayoutPruefen("arkade", _arkadeSeite);
            t0 = SeitStart;
            EineSeiteZurueck();
            await Bild();
            Messpunkt("arkade_zurueck", SeitStart - t0);
        }
        if (_lernenKnopf is { } lernen)
        {
            t0 = SeitStart;
            lernen.EmitSignal(BaseButton.SignalName.Pressed);
            await Bild();
            Messpunkt("lernen_wieder", SeitStart - t0);
        }
        GD.Print($"LERNPROBE layout fertig funde={_layoutFunde}");
        GodotEnde.Beenden(GetTree());
    }
}
