using System.Text.Json.Nodes;
using Godot;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Texte;
using Lernplattform.Programm;

namespace Lernplattform.GodotLernen.Seiten;

/// <summary>
/// U4 (EE-W33): Karte "Abgleich PC und Handy" wie AbgleichTeil der App: Repository und Zugangsschluessel (verdeckt), je Feld so breit
/// wie der Platz, hoechstens 520; "Jetzt abgleichen" (speichert die Felder, dann <see cref="AbgleichDienst.Jetzt"/>), Zeile zum Stand
/// (Farbe nach Ergebnis), Mischbetrieb-Hinweis, Schalter "Automatisch" und Hinweis. Am Ergebnis des Dienstes haengt die Karte nur,
/// solange sie im Baum haengt (wie SeitenSicht.Beobachten der App), und holt beim Einhaengen nach, was inzwischen geschah.
/// </summary>
internal sealed partial class OptionenSeite
{
    private LineEdit? _abgleichRepo;
    private LineEdit? _abgleichToken;
    private Button? _abgleichKnopf;
    private Label? _abgleichStatus;
    private Label? _abgleichMisch;
    private Schalter? _abgleichAuto;

    private Control AbgleichKarte()
    {
        var werte = Zustand.Werte;
        _abgleichRepo = AbgleichFeld(AbgleichText(werte, Abgleich.RepoSchluessel), AbgleichTexte.Repository);
        _abgleichToken = AbgleichFeld(AbgleichText(werte, Abgleich.TokenSchluessel), AbgleichTexte.Token);
        _abgleichToken.Secret = true;
        _abgleichToken.SecretCharacter = "•";
        _abgleichKnopf = LernTeile.Knopf(AbgleichTexte.Knopf, true, _p);
        _abgleichKnopf.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        _abgleichKnopf.Pressed += JetztAbgleichen;
        _abgleichStatus = AppStil.Text("", AppStil.Normal, false, AppStil.F(_p, "text_dim"));
        _abgleichMisch = AppStil.Text("", AppStil.Normal, false, AppStil.F(_p, "text_dim"));
        _abgleichAuto = SchalterBauen(AbgleichTexte.Automatisch, AbgleichAutoWert(werte));
        _abgleichAuto.Geschaltet += AbgleichAutoGeaendert;
        var panel = AppStil.Stapel(6);
        panel.AddChild(AppStil.Text(AbgleichTexte.Repository, AppStil.Normal, false, AppStil.F(_p, "text_dim")));
        panel.AddChild(new Begrenzer(_abgleichRepo, () => 520));
        panel.AddChild(AppStil.Text(AbgleichTexte.Token, AppStil.Normal, false, AppStil.F(_p, "text_dim")));
        panel.AddChild(new Begrenzer(_abgleichToken, () => 520));
        panel.AddChild(MitAbstand(_abgleichKnopf, 6));
        panel.AddChild(_abgleichStatus);
        panel.AddChild(_abgleichMisch);
        panel.AddChild(_abgleichAuto);
        panel.AddChild(AppStil.Text(AbgleichTexte.Hinweis + " " + AbgleichTexte.Zugangsschluessel, AppStil.Klein, false, AppStil.F(_p, "muted")));
        panel.TreeEntered += () =>
        {
            AbgleichDienst.Fertig += AbgleichZeigen;
            AbgleichStand();   // was inzwischen (ohne Anzeige) geschah
        };
        panel.TreeExiting += () => AbgleichDienst.Fertig -= AbgleichZeigen;
        AbgleichStand();
        return panel;
    }

    private LineEdit AbgleichFeld(string wert, string name)
    {
        var feld = LernTeile.Feld(_p, "", 0, 520, begrenzt: true);   // Breite gibt der Begrenzer (Platz, hoechstens 520)
        feld.Text = wert;
        feld.AccessibilityName = name;
        feld.CustomMinimumSize = new Vector2(0, 32);
        return feld;
    }

    private static string AbgleichText(JsonObject werte, string schluessel) =>
        werte[schluessel] is JsonValue v && v.TryGetValue<string>(out var text) ? text : "";

    private static bool AbgleichAutoWert(JsonObject werte)
    {
        var mitToken = new JsonObject { [Abgleich.RepoSchluessel] = "a/b", [Abgleich.TokenSchluessel] = "x" };
        if (werte.TryGetPropertyValue(Abgleich.AutoSchluessel, out var wert))
        {
            mitToken[Abgleich.AutoSchluessel] = wert?.DeepClone();
        }
        return Abgleich.AutoAn(mitToken);
    }

    private void AbgleichStand()
    {
        if (AbgleichDienst.Laeuft)
        {
            _abgleichKnopf!.Disabled = true;
            AbgleichStatus(AbgleichTexte.GleicheAb, "text_dim");
        }
        else
        {
            AbgleichZeigen(AbgleichDienst.Letztes?.Ergebnis, AbgleichDienst.Letztes?.Fehler);
        }
    }

    private void AbgleichStatus(string text, string farbe)
    {
        _abgleichStatus!.Text = text;
        _abgleichStatus.AddThemeColorOverride("font_color", AppStil.F(_p, farbe));
    }

    private void JetztAbgleichen()
    {
        var repo = _abgleichRepo!.Text.Trim();
        var token = _abgleichToken!.Text.Trim();
        if (!Zustand.Aendere(w =>
        {
            w[Abgleich.RepoSchluessel] = repo;
            w[Abgleich.TokenSchluessel] = token;
        }))
        {
            // nicht mit dem alten Repository abgleichen (B-G-04)
            AbgleichStatus(Optionen.SpeichernFehlgeschlagen, "red");
            return;
        }
        if (!Abgleich.Eingerichtet(Zustand.Werte))
        {
            AbgleichStatus(AbgleichTexte.BitteEintragen, "yellow");
            return;
        }
        _abgleichKnopf!.Disabled = true;
        AbgleichStatus(AbgleichTexte.GleicheAb, "text_dim");
        AbgleichDienst.Jetzt();
    }

    private void AbgleichAutoGeaendert(bool an)
    {
        if (_setzen)
        {
            return;
        }
        if (!Zustand.Setze(Abgleich.AutoSchluessel, an))
        {
            _setzen = true;
            _abgleichAuto!.An = !an;
            _setzen = false;
            _ = Dialoge.Zeigen(this, _p, Optionen.SpeichernFehlgeschlagenTitel, Optionen.SpeichernFehlgeschlagen, [Dialoge.Ok]);
        }
    }

    private void AbgleichZeigen(AbgleichErgebnis? ergebnis, AbgleichAusnahme? fehler)
    {
        if (_abgleichKnopf is null || !IsInstanceValid(_abgleichKnopf))
        {
            return;
        }
        _abgleichKnopf.Disabled = false;
        var werte = Zustand.Werte;
        var eingerichtet = Abgleich.Eingerichtet(werte);
        var zuletzt = AbgleichText(werte, Abgleich.ZuletztSchluessel);
        var misch = AbgleichTexte.Mischbetrieb(eingerichtet, zuletzt, MischWert(), Uhr.System);
        _abgleichMisch!.Text = misch;
        _abgleichMisch.Visible = misch.Length > 0;
        if (fehler is not null)
        {
            AbgleichStatus(AbgleichTexte.Fehler(fehler, AbgleichText(werte, Abgleich.RepoSchluessel).Trim().Trim('/')), "red");
            return;
        }
        if (!eingerichtet)
        {
            AbgleichStatus(AbgleichTexte.NichtEingerichtet, "muted");
        }
        else if (ergebnis is not null)
        {
            AbgleichStatus(AbgleichTexte.Ergebnis(ergebnis), "green");
        }
        else
        {
            AbgleichStatus(AbgleichTexte.Status(true, zuletzt), zuletzt.Length > 0 ? "text_dim" : "muted");
        }
    }

    private static object? MischWert() =>
        Zustand.Lernstand.Abfragen("SELECT value FROM sync_meta WHERE key = $k", ("$k", Loeschmarken.MischbetriebSchluessel)) is [var zeile, ..]
            ? zeile[0] : null;
}
