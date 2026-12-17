using Godot;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Texte;

namespace Lernplattform.GodotSpiel;

/// <summary>
/// Umstieg Godot (Weisung GU-02, Luecke L8): kurzes Schild mit dem Namen des Stadtteils wie im alten Spiel der App
/// (<c>SpielSeite.Stadtteil.cs</c>, Welle A 0.83.0): sobald die Figur draussen einen anderen benannten Stadtteil betritt
/// (<see cref="StadtteilSchild"/>, Core), oben in der Mitte unter Kopfzeile und Hinweis, <see cref="StadtteilSchild.Sekunden"/>
/// Sekunden, dann ausblenden (350 ms). Gleiche Karte (Kopf „Stadtteil“ klein, Name gross und fett, hoechstens 420 Punkte breit);
/// ist das Vorlesen an, sagt es den Satz <see cref="KarteTexte.SchildVorlesen"/>. Nur Darstellung, kein Spielstand.
/// </summary>
public partial class Haupt
{
    private PanelContainer? _stadtteilSchild;
    private Label? _stadtteilName;
    private StadtteilSchild? _stadtteilLogik;
    private StadtSpiel? _stadtteilSpiel;
    private double _stadtteilRest;

    /// <summary>Name auf dem Schild beim letzten Zeigen (Pruefung), null = noch nie gezeigt.</summary>
    internal string? StadtteilSchildText { get; private set; }

    /// <summary>Wie oft das Schild gezeigt wurde (Pruefung; ohne Stadtteil-Namen 0).</summary>
    internal int StadtteilSchildMal { get; private set; }

    private const double StadtteilAusblendenS = 0.35;

    /// <summary>Satz fuer den Bildschirmleser (wie <c>Ansage.Sagen</c> der App); umgesetzt mit Luecke L5 (Vorlesen), bis dahin ohne
    /// Wirkung.</summary>
    partial void HudVorlesen(string text);

    /// <summary>Je Bild aus <see cref="HudTakt"/>: neuen Stadtteil zeigen, stehen lassen, ausblenden.</summary>
    private void StadtteilSchildTakt(double dt, StadtSpiel spiel, float obenFrei)
    {
        if (_hudWurzel is null)
        {
            return;
        }
        if (!ReferenceEquals(spiel, _stadtteilSpiel))
        {
            // neues Spiel (oder neu geladen): von vorn, das erste Bild zeigt den Stadtteil, in dem die Figur steht
            _stadtteilSpiel = spiel;
            _stadtteilLogik = new StadtteilSchild();
        }
        if (_stadtteilLogik!.Takt(spiel) is { } name)
        {
            StadtteilSchildZeigen(name);
        }
        if (_stadtteilSchild is not { Visible: true } schild)
        {
            return;
        }
        _stadtteilRest -= dt;
        var deck = _stadtteilRest >= 0 ? 1.0 : Math.Clamp(1.0 + (_stadtteilRest / StadtteilAusblendenS), 0.0, 1.0);
        schild.Modulate = new Color(1f, 1f, 1f, (float)deck);
        schild.Visible = deck > 0;
        var bild = GetViewport().GetVisibleRect().Size;
        var gross = schild.GetCombinedMinimumSize();
        schild.Size = gross;
        schild.Position = new Vector2((bild.X - gross.X) / 2, obenFrei + HudP(12));
    }

    private void StadtteilSchildZeigen(string name)
    {
        if (_stadtteilSchild is null)
        {
            _stadtteilName = HudLabel("", "Gross", fett: true);
            _stadtteilName.HorizontalAlignment = HorizontalAlignment.Center;
            _stadtteilName.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            _stadtteilName.CustomMinimumSize = new Vector2(0, 0);
            var kopf = HudLabel(KarteTexte.SchildKopf, "Klein", fett: true, farbe: "muted");
            kopf.HorizontalAlignment = HorizontalAlignment.Center;
            var spalte = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
            spalte.AddThemeConstantOverride("separation", (int)HudP(2));
            spalte.AddChild(kopf);
            spalte.AddChild(_stadtteilName);
            _stadtteilSchild = HudKarte(spalte, 22, 10, 10);
            _stadtteilSchild.MouseFilter = Control.MouseFilterEnum.Ignore;
            _stadtteilSchild.Visible = false;
            _hudWurzel!.AddChild(_stadtteilSchild);
        }
        _stadtteilName!.Text = name;
        // wie MaxWidth 420 der App: breiter Name bricht um
        var breit = _stadtteilName.GetCombinedMinimumSize().X > HudP(420 - 44);
        _stadtteilName.AutowrapMode = breit ? TextServer.AutowrapMode.WordSmart : TextServer.AutowrapMode.Off;
        _stadtteilName.CustomMinimumSize = breit ? new Vector2(HudP(420 - 44), 0) : Vector2.Zero;
        StadtteilSchildText = name;
        StadtteilSchildMal++;
        _stadtteilRest = StadtteilSchild.Sekunden;
        _stadtteilSchild.Visible = true;
        GD.Print("STADTTEIL_SCHILD " + name);
        HudVorlesen(string.Format(System.Globalization.CultureInfo.CurrentCulture, KarteTexte.SchildVorlesen, name));
    }
}
