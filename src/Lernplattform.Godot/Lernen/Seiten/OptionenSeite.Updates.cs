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
            // A 1.69.1 (Funktionsprobe Lauf 53222447574): Seite waehrend der Suche verlassen = Knopf und Zeile freigegeben, nichts mehr zeigen
            if (!IsInstanceValid(knopf) || !IsInstanceValid(zeile))
            {
                return;
            }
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
        panel.AddChild(VerknuepfungsReihe());
        return panel;
    }

    /// <summary>Knopf "Verknüpfung anlegen" (Proben).</summary>
    internal Button? VerknuepfungKnopf { get; private set; }

    /// <summary>Zeile neben "Verknüpfung anlegen" (Proben).</summary>
    internal Label? VerknuepfungZeile { get; private set; }

    /// <summary>
    /// Phase 6 W2 (VE5, app_gui 7206) wie die App: "Verknüpfung anlegen" mit Zeile (Klein, text_dim), nur unter Linux im installierten
    /// AppImage; das Anlegen laeuft im Hintergrund, solange ist der Knopf gesperrt. Nach "Ja" in der Rueckfrage beim Start und beim
    /// Einhaengen der Seite liest die Zeile den Stand neu (SeitenSicht der App).
    /// </summary>
    private Control VerknuepfungsReihe()
    {
        var unterstuetzt = VerknuepfungDienst.Unterstuetzt;
        var knopf = LernTeile.Knopf(VerknuepfungTexte.Anlegen, true, _p);
        var stand = AppStil.Text(unterstuetzt ? VerknuepfungDienst.StatusText() : VerknuepfungTexte.Keine, AppStil.Klein, false,
            AppStil.F(_p, "text_dim"));
        stand.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        knopf.Pressed += async () =>
        {
            knopf.Disabled = true;
            try
            {
                stand.Text = await VerknuepfungDienst.AnlegenUndMeldenAsync();
            }
            finally
            {
                knopf.Disabled = false;
            }
        };
        var reihe = AppStil.Umbruch(16, 6);
        reihe.Visible = unterstuetzt;
        reihe.AddChild(knopf);
        reihe.AddChild(stand);
        if (unterstuetzt)
        {
            void Neu() => Callable.From(() =>
            {
                if (IsInstanceValid(stand))
                {
                    stand.Text = VerknuepfungDienst.StatusText();
                }
            }).CallDeferred();
            VerknuepfungDienst.Geaendert += Neu;
            reihe.TreeExiting += () => VerknuepfungDienst.Geaendert -= Neu;
            reihe.TreeEntered += () =>
            {
                VerknuepfungDienst.Geaendert -= Neu;
                VerknuepfungDienst.Geaendert += Neu;
                Neu();
            };
        }
        VerknuepfungKnopf = knopf;
        VerknuepfungZeile = stand;
        return reihe;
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
