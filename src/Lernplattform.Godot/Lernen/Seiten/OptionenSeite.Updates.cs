using Godot;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Texte;
using Lernplattform.Programm;
using Update = Lernplattform.Aktualisierung.Aktualisierung;

namespace Lernplattform.GodotLernen.Seiten;

/// <summary>
/// U6 (EE-W34): Karte "Updates" wie <c>Updates()</c> der App (Abstand 10): [Nach Updates suchen] mit Ergebniszeile daneben (Klein,
/// text_dim, rot bei Fehler, gruen "neueste", accent bei neuer Version), Schalter "Beim Start automatisch nach Updates suchen" (Text 13
/// text_dim rechts daneben). Die Suche ist die der App (<see cref="UpdateDienst"/>, Kern UpdateAblauf); eine gefundene Version steht
/// auch ohne Aufklappen in der Kurzzeile der Karte.
/// </summary>
internal sealed partial class OptionenSeite
{
    /// <summary>Knopf "Nach Updates suchen", sobald gebaut (Proben).</summary>
    public Button? UpdateKnopf { get; private set; }

    /// <summary>Zeile fuer das Ergebnis der Suche (Proben).</summary>
    internal Label? UpdateErgebnis { get; private set; }

    private Control UpdatesKarte()
    {
        var zeile = AppStil.Text("", AppStil.Klein, false, AppStil.F(_p, "text_dim"));
        zeile.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        zeile.Visible = false;
        var knopf = LernTeile.Knopf(Optionen.UpdatesSuchen, true, _p);
        knopf.Pressed += async () =>
        {
            knopf.Disabled = true;
            UpdateZeile(zeile, UpdateTexte.Suche, "text_dim");
            var ergebnis = await UpdateDienst.VonHandAsync();
            knopf.Disabled = false;
            switch (ergebnis)
            {
                case null:
                    zeile.Visible = false;    // eine Suche laeuft schon (automatisch beim Start)
                    break;
                case { Fehler: { } fehler }:
                    UpdateZeile(zeile, fehler, "red");
                    break;
                case { Angebot: null }:
                    UpdateZeile(zeile, Beschriftungen.Einsetzen(UpdateTexte.Neueste, Update.Anzeige), "green");
                    break;
                case { Angebot: { } angebot }:
                    UpdateZeile(zeile, Beschriftungen.Einsetzen(UpdateTexte.Verfuegbar, angebot.Version), "accent");
                    break;
            }
        };
        UpdateKnopf = knopf;
        UpdateErgebnis = zeile;
        var reihe = AppStil.Umbruch(16, 6);
        reihe.AddChild(knopf);
        reihe.AddChild(zeile);
        // wie _switch am Handy (A 0.12.2): Schalter links, Text (13 text_dim) rechts daneben (Spalte 10 plus Leerraum des ToggleSwitch der App: 21)
        var ohneKopf = new Control { Visible = false };
        var schalter = new Schalter(_p, ohneKopf, Optionen.UpdatesAutomatisch,
            Zustand.Werte[Einstellungen.AutoCheckSchluessel]?.GetValueKind() is System.Text.Json.JsonValueKind.True);
        schalter.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        var schalterText = new LernText(Optionen.UpdatesAutomatisch, 13, false, AppStil.F(_p, "text_dim"))
        {
            SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ShrinkCenter,
        };
        var schalterZeile = new HBoxContainer();
        schalterZeile.AddThemeConstantOverride("separation", 21);
        schalterZeile.AddChild(schalter);
        schalterZeile.AddChild(schalterText);
        schalter.Geschaltet += an =>
        {
            if (_setzen)
            {
                return;
            }
            if (!Ergebnis(Zustand.Setze(Einstellungen.AutoCheckSchluessel, an)))
            {
                _setzen = true;
                schalter.An = !an;
                _setzen = false;
            }
        };
        var panel = AppStil.Stapel(10);
        panel.AddChild(reihe);
        panel.AddChild(schalterZeile);
        return panel;
    }

    private void UpdateZeile(Label zeile, string text, string farbe)
    {
        zeile.Text = text;
        zeile.Visible = true;
        zeile.AddThemeColorOverride("font_color", AppStil.F(_p, farbe));
    }

    /// <summary>Eine Suche (beim Start oder von Hand) hat eine neue Version gefunden: Kurzzeile der Karte (auch zugeklappt).</summary>
    private void UpdatesAnbinden()
    {
        void Gefunden(string version) => Callable.From(() =>
        {
            if (IsInstanceValid(this))
            {
                UpdateVerfuegbar(version);
            }
        }).CallDeferred();
        UpdateDienst.Gefunden += Gefunden;
        TreeExiting += () => UpdateDienst.Gefunden -= Gefunden;
        TreeEntered += () =>
        {
            UpdateDienst.Gefunden -= Gefunden;
            UpdateDienst.Gefunden += Gefunden;
        };
        if (UpdateDienst.Verfuegbar is { } verfuegbar)
        {
            UpdateVerfuegbar(verfuegbar);
        }
    }
}
