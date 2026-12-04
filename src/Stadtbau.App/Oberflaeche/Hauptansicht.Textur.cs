using Avalonia.Controls;
using Avalonia.Layout;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Design;
using Lernplattform.Views;
using Stadtbau.Core;
using Texte = Stadtbau.Core.Texte;

namespace Stadtbau.Oberflaeche;

/// <summary>
/// S 0.77.0 (Welle G5a, Weisung P12-576 c): Knopf „Textur“ unter „Ausgewähltes Stück“ an jedem Gebaeude, neben „Farbe“.
/// Er klappt zwei Listen auf: Wand (Vorgabe, keine Textur oder eine der 9 Wandtexturen) und Dach (Vorgabe oder einer der
/// 6 Dachziegel fuer schraege Dachflaechen). Jede Wahl ist ein Schritt im Verlauf; 2D-Vorschau und 3D folgen sofort, das Spiel
/// zeigt dasselbe (<see cref="Texturen.HausWahl"/>).
/// </summary>
public sealed partial class Hauptansicht
{
    private bool _texturOffen;

    /// <summary>Start-Test: Knopf „Textur“ (null = kein Gebaeude gewaehlt).</summary>
    internal Button? TexturKnopf { get; private set; }

    /// <summary>Start-Test: die Listen Wand und Dach (leer = zu).</summary>
    internal List<ComboBox> TexturListen { get; } = [];

    private void TexturTeil(AussenStelle s)
    {
        TexturKnopf = null;
        TexturListen.Clear();
        if (_projekt is null || AussenBearbeitung.FarbKennung(_projekt.AussenStand, s) is not { } kennung)
        {
            return;
        }
        var k = Schrift.Knopf(_texturOffen ? Texte.TexturZu : Texte.TexturKnopf, betont: _texturOffen).Vorlese(_texturOffen ? Texte.TexturZu : Texte.TexturKnopf).Mit(Texte.TexturKnopfTipp);
        k.Click += (_, _) =>
        {
            _texturOffen = !_texturOffen;
            AussenAuswahlZeigen();
        };
        TexturKnopf = k;
        _aussenAuswahl.Children.Add(k);
        if (!_texturOffen || _projekt.NurLesen)
        {
            return;
        }
        // Vorgabe wie im Spiel (Texturen.FuerHaus): nach der Kennung des Hauses
        var vorgabeWand = Texturen.Alle[Texturen.WandSchicht(kennung)].Kennung;
        foreach (var teil in Texturen.HausTeile)
        {
            var liste = new ComboBox { HorizontalAlignment = HorizontalAlignment.Stretch };
            liste.Items.Add(new ComboBoxItem { Content = teil == "wand" ? Texte.TexturVorgabe(Texturen.Name(vorgabeWand)) : Texte.TexturDachKeine, Tag = "" });
            if (teil == "wand")
            {
                liste.Items.Add(new ComboBoxItem { Content = Texte.TexturFarbe, Tag = Texturen.WandFarbe });
            }
            foreach (var t in Texturen.VonArt(Texturen.ArtVon(teil)))
            {
                liste.Items.Add(new ComboBoxItem { Content = Texturen.Name(t), Tag = t });
            }
            var jetzt = AussenBearbeitung.TexturVon(_projekt.AussenStand, kennung, teil) ?? "";
            liste.SelectedItem = liste.Items.OfType<ComboBoxItem>().FirstOrDefault(i => (string)i.Tag! == jetzt);
            var teilName = teil == "wand" ? Texte.TexturWand : Texte.TexturDach;
            liste.Vorlese(teilName);
            liste.SelectionChanged += (_, _) =>
            {
                if (liste.SelectedItem is ComboBoxItem { Tag: string wert } && wert != (AussenBearbeitung.TexturVon(_projekt.AussenStand, kennung, teil) ?? ""))
                {
                    TexturSetzen(kennung, teil, wert.Length == 0 ? null : wert);
                }
            };
            TexturListen.Add(liste);
            _aussenAuswahl.Children.Add(Zeilen((teilName, liste)));
        }
        _aussenAuswahl.Children.Add(Schrift.Text(Texte.TexturHinweis, "Klein", farbe: "Pinsel.muted"));
    }

    /// <summary>Textur eines Teils setzen (ein Schritt; auch fuer den Start-Test).</summary>
    public void TexturSetzen(string kennung, string teil, string? wert)
    {
        if (_projekt is null || _projekt.NurLesen)
        {
            return;
        }
        var gewaehlt = Karte.Auswahl;
        _projekt.AussenAendern(Texte.TexturSchritt(teil == "wand" ? Texte.TexturWand : Texte.TexturDach), aa => AussenBearbeitung.TexturSetzen(aa, kennung, teil, wert));
        if (gewaehlt is not null && AussenBearbeitung.Gueltig(_projekt.AussenStand, gewaehlt))
        {
            Karte.Waehlen(gewaehlt);
        }
    }
}
