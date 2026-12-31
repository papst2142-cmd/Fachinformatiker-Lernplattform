using System;
using System.Collections.Generic;
using Godot;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel.Arkade.Wacht;

/// <summary>Bestenlisten der Laternenwacht (Weisung ARK-39); die Tabelle selbst ist die der Arkade-Grundlage (<see cref="ArkadeBestenTafel"/>).</summary>
public sealed partial class WachtTafel
{
    /// <summary>Breite der Tabelle in der 1080er Skizze: fest, damit das Fenster bei jedem Dungeon gleich gross ist (Weisung ARK-59).</summary>
    private const float Tabellenbreite = 640;

    private Control Tabelle(ArkadeBestenliste liste, int neu, float schrift)
    {
        var t = new ArkadeBestenTafel { CustomMinimumSize = new Vector2(G(Tabellenbreite), 0), SizeFlagsHorizontal = SizeFlags.ShrinkCenter, Theme = new Theme { DefaultFont = _schrift.Text } };
        t.Fuellen(liste, G(schrift), neu);
        return t;
    }

    /// <summary>Nach der Treppe hinab: Zeit, Bestzeit und Platz, darunter die Liste dieses Dungeons (nach dem letzten die des ganzen Durchlaufs).</summary>
    public void Geschafft(string titel, string zeile, ArkadeBestenliste liste, int platz, params (string Text, Action Tun)[] knoepfe)
    {
        _neu = () =>
        {
            var v = Rahmen(0);
            Titel(v, titel);
            var z = Text(zeile, _schrift.Text, 26, Gold);
            (z.HorizontalAlignment, z.CustomMinimumSize) = (HorizontalAlignment.Center, new Vector2(G(860), 0));
            v.AddChild(z);
            v.AddChild(Tabelle(liste, platz, 25));
            var h = Abstand(new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center }, "separation", G(48));
            for (var i = 0; i < knoepfe.Length; i++) { h.AddChild(Knopf(knoepfe[i].Text, knoepfe[i].Tun, i == 0)); }
            v.AddChild(h);
            Erster?.GrabFocus();
        };
        _neu();
    }

    /// <summary>Aus der Pause: links waehlt man Durchlauf oder einen der dreissig Dungeons, rechts steht seine Liste. Das Fenster behaelt seine Groesse.</summary>
    public void Bestenlisten(string titel, string durchlauf, IReadOnlyList<(string Abschnitt, IReadOnlyList<string> Schluessel)> dungeons, Func<string, ArkadeBestenliste> liste, Func<string, string> name, string zurueck, Action tun)
    {
        _neu = () =>
        {
            var v = Rahmen(0);
            Titel(v, titel);
            var h = Abstand(new HBoxContainer(), "separation", G(48));
            v.AddChild(h);
            var links = Abstand(new VBoxContainer(), "separation", G(10));
            h.AddChild(links);
            var rechts = Abstand(new VBoxContainer { CustomMinimumSize = new Vector2(G(Tabellenbreite), G(470)) }, "separation", G(10));
            h.AddChild(rechts);
            void Zeigen(string schluessel)
            {
                foreach (var k in rechts.GetChildren()) { rechts.RemoveChild(k); k.QueueFree(); }
                rechts.AddChild(Text(name(schluessel), _schrift.Titel, 30, Knochen));
                var l = liste(schluessel);
                rechts.AddChild(Tabelle(l, 0, 25));
                rechts.AddChild(Text(l.EigenerBestwert > 0 ? string.Format(System.Globalization.CultureInfo.InvariantCulture, _t("deine_bestzeit"), ArkadeBestenliste.Text(l.EigenerBestwert, l.Wertung)) : _t("keine_bestzeit"), _schrift.Text, 22, Gold));
            }
            Button Wahl(string text, string schluessel, float groesse, float breite)
            {
                var k = Knopf(text, () => Zeigen(schluessel), false);
                k.AddThemeFontSizeOverride("font_size", G(groesse));
                k.CustomMinimumSize = new Vector2(G(breite), G(44));
                k.FocusEntered += () => Zeigen(schluessel);
                return k;
            }
            links.AddChild(Wahl(durchlauf, ArkadeBestenstand.DurchlaufSchluessel, 32, 0));
            foreach (var (abschnitt, schluessel) in dungeons)
            {
                links.AddChild(Text(abschnitt, _schrift.Text, 20, Matt));
                var g = Abstand(Abstand(new GridContainer { Columns = 5 }, "h_separation", G(8)), "v_separation", G(2));
                for (var i = 0; i < schluessel.Count; i++)
                {
                    var k = Wahl((i + 1).ToString(System.Globalization.CultureInfo.InvariantCulture), schluessel[i], 28, 62);
                    k.Alignment = HorizontalAlignment.Center;
                    g.AddChild(k);
                }
                links.AddChild(g);
            }
            var z = Knopf(zurueck, tun, true);
            z.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
            v.AddChild(z);
            Erster?.GrabFocus();
        };
        _neu();
    }
}
