using Godot;
using Lernplattform.Core.Design;
using Lernplattform.Core.Diagnose;
using Lernplattform.Core.Texte;

namespace Lernplattform.GodotLernen.Seiten;

/// <summary>
/// BEFRISTET bis 1.0 (Weisung P11-29): Rueckfrage und Versand eines Berichts wie BerichtSenden.Rueckfrage der App (Satz, Beschriftung,
/// freies Feld 96 bis 260 hoch, Hinweis; Warten; Rueckmeldung). A 1.68.4 (EE-W56e): aus <c>OptionenSeite.SendenAsync</c> herausgeloest,
/// damit der heutige Bericht (Lern-App und Spiel) und der Arkade-Bericht denselben Weg gehen; nur Titel, Satz und Inhalt unterscheiden sich.
/// </summary>
internal static class BerichtSendenDialog
{
    /// <summary><paramref name="senden"/> bekommt die freie Beschreibung und sendet (laeuft im Hintergrund).</summary>
    public static async Task Zeigen(Node wirt, Palette p, string titel, string rueckfrage, Func<string, VersandErgebnis> senden)
    {
        try
        {
            if (!BerichtVersand.Verfuegbar)
            {
                await Dialoge.Zeigen(wirt, p, titel, BerichtSendenTexte.NichtVerfuegbar, [Dialoge.Ok]);
                return;
            }
            var feld = new TextEdit
            {
                WrapMode = TextEdit.LineWrappingMode.Boundary, CustomMinimumSize = new Vector2(0, AppStil.M(96)), ScrollFitContentHeight = true,
                SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, AccessibilityName = BerichtSendenTexte.Feld,
            };
            AppStil.Schrift(feld, AppStil.Normal, false);
            feld.AddThemeColorOverride("font_color", AppStil.F(p, "text"));
            var feldFlaeche = AppStil.Kasten(AppStil.F(p, "card_alt"), p.Hell ? new Color(0, 0, 0, 0.6f) : new Color(1, 1, 1, 0.6f), 1, 4, 10, 6);
            feld.AddThemeStyleboxOverride("normal", feldFlaeche);
            feld.AddThemeStyleboxOverride("focus", feldFlaeche);
            feld.TextChanged += () =>
            {
                if (feld.Text.Length > BerichtSendenTexte.FeldHoechst)
                {
                    feld.Text = feld.Text[..BerichtSendenTexte.FeldHoechst];
                    feld.SetCaretLine(feld.GetLineCount() - 1);
                    feld.SetCaretColumn(feld.GetLine(feld.GetLineCount() - 1).Length);
                }
                feld.CustomMinimumSize = new Vector2(0, Math.Min(AppStil.M(260), Math.Max(AppStil.M(96), feld.GetLineCount() * feld.GetLineHeight() + 12)));
                feld.ScrollFitContentHeight = feld.CustomMinimumSize.Y < AppStil.M(260);
            };
            var inhalt = AppStil.Stapel(8);
            inhalt.AddChild(new LernText(rueckfrage, AppStil.Normal, false, AppStil.F(p, "text")));
            inhalt.AddChild(AppStil.Text(BerichtSendenTexte.Feld, AppStil.Normal, true, AppStil.F(p, "text")));
            inhalt.AddChild(feld);
            inhalt.AddChild(new LernText(BerichtSendenTexte.FeldHinweis, AppStil.Klein, false, AppStil.F(p, "muted")));
            if (await Dialoge.Zeigen(wirt, p, titel, inhalt, [BerichtSendenTexte.Senden, BerichtSendenTexte.Abbrechen]) != 0)
            {
                return;
            }
            var beschreibung = feld.Text;
            VersandErgebnis ergebnis;
            using (Dialoge.Warten(wirt, p, BerichtSendenTexte.Sendet))
            {
                ergebnis = await Task.Run(() => senden(beschreibung));
            }
            var (rTitel, text) = BerichtVersand.Rueckmeldung(ergebnis);
            GD.Print("LERNPROBE bericht gesendet titel=" + titel + " art=" + ergebnis.Art + " datei=" + ergebnis.Datei);
            await Dialoge.Zeigen(wirt, p, rTitel, text, [Dialoge.Ok]);
        }
        catch (Exception fehler)
        {
            Fehlerprotokoll.Schreiben(fehler);
        }
    }
}
