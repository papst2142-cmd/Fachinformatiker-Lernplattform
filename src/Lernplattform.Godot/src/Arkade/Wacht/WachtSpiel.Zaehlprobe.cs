using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Lernplattform.GodotTeil.Arkade.Wacht;

namespace Lernplattform.GodotSpiel.Arkade.Wacht;

/// <summary>
/// Zaehlprobe <c>--wacht-zaehlprobe datei --wacht-knopfgeraet maus|controller|finger</c>: was das GANZE Bild kostet, also die Halle mit allen Figuren und
/// Schatten und dazu Leiste, Ortstafel, Karte, Zahlen, Tafeln, Zeiger und Bildschirmknoepfe. Dieselbe Zaehlung in jedem Raum macht die
/// <see cref="Raumprobe"/>. Mit <c>--wacht-zaehlbilder ordner</c> je Zeile ein Bild.
/// </summary>
public sealed partial class WachtSpiel
{
    /// <summary>Aufrufe und Dreiecke aller Bilder, die Godot gerade zeichnet, getrennt nach Welt (sichtbar und Schatten) und Flaeche (alles Gezeichnete darueber).</summary>
    private (int Welt, int Flaeche, int Dreiecke, int FlaecheDreiecke) GanzesBild()
    {
        var (welt, flaeche, dreiecke, flach) = (_fenster.RenderTargetUpdateMode == SubViewport.UpdateMode.Disabled ? 0 : _bild.LaternenAufrufe, 0, 0, 0);
        foreach (var v in GetTree().Root.FindChildren("*", "SubViewport", true, false).OfType<Viewport>().Append(GetTree().Root))
        {
            // eine Flaeche, die Godot nicht mehr zeichnet, behaelt ihre letzten Zahlen
            if (v is SubViewport { RenderTargetUpdateMode: SubViewport.UpdateMode.Disabled }) { continue; }
            int Info(Viewport.RenderInfoType art, Viewport.RenderInfo was) => v.GetRenderInfo(art, was);
            welt += Info(Viewport.RenderInfoType.Visible, Viewport.RenderInfo.DrawCallsInFrame) + Info(Viewport.RenderInfoType.Shadow, Viewport.RenderInfo.DrawCallsInFrame);
            dreiecke += Info(Viewport.RenderInfoType.Visible, Viewport.RenderInfo.PrimitivesInFrame) + Info(Viewport.RenderInfoType.Shadow, Viewport.RenderInfo.PrimitivesInFrame);
            flaeche += Info(Viewport.RenderInfoType.Canvas, Viewport.RenderInfo.DrawCallsInFrame);
            flach += Info(Viewport.RenderInfoType.Canvas, Viewport.RenderInfo.PrimitivesInFrame);
        }
        return (welt, flaeche, dreiecke, flach);
    }

    /// <summary>Die Anzeige ueber dem Kampf mit allem, was gleichzeitig zu sehen sein kann.</summary>
    private void Anzeigen(bool titel, bool zahlen, bool karte, bool balken)
    {
        for (var i = 0; i < (titel ? 0 : 5); i++) { _anzeige.Zeigen(1); }
        if (titel) { _anzeige.Titel(); _anzeige.Zeigen(0.8f); }
        if (zahlen) { foreach (var g in _welt.Gegner) { _anzeige.Ereignis(new WachtEreignis(WachtArt.Treffer, g.Ort, 12)); } }
        _anzeige.Karte = karte;
        _laeuft = false;
        (_sticks.An, _knoepfe.An) = (Finger, Finger);
        _anzeige.KarteMitte = Finger;
        _anzeige.Gegner = balken && _welt.Gegner.Count > 0 ? _welt.Gegner[0].Nr : 0;
        _anzeige.QueueRedraw();
    }

    private async void Zaehlprobe(string datei, string? bilder)
    {
        _probeAus = new StreamWriter(datei) { AutoFlush = true };
        _mit = Angabe("--wacht-knopfgeraet") ?? "maus";
        ArkadeEingabe.EchtesGamepadFuerProbe = d => d == 0;
        _probeAus.WriteLine("geraet;lage;welt;flaeche;ganz;dreiecke;flaeche_dreiecke;godot_gesamt");
        var nr = 0;
        async Task Zaehlen(string lage)
        {
            var (w, f, d, fd, g) = (0, 0, 0, 0, 0ul);
            for (var b = 0; b < 8; b++)
            {
                await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
                if (b < 4) { continue; }
                var z = GanzesBild();
                (w, f, d, fd, g) = (Math.Max(w, z.Welt), Math.Max(f, z.Flaeche), Math.Max(d, z.Dreiecke), Math.Max(fd, z.FlaecheDreiecke), Math.Max(g, RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame)));
            }
            _probeAus.WriteLine(string.Create(CultureInfo.InvariantCulture, $"{_mit};{lage};{w};{f};{w + f};{d};{fd};{g}"));
            if (bilder is not null) { GetViewport().GetTexture().GetImage().SavePng($"{bilder}/{_mit}_{nr++:00}_{lage.Replace(' ', '_').Replace(',', '_')}.png"); }
        }
        try
        {
            await Bilderlang(3);
            Frisch();
            await Geraetwahl();
            // ein Kampf wie im Spiel: der Raum mit den meisten Gegnern des ersten Dungeons, alle dicht um den Helden
            void Kampf(bool titel, bool zahlen, bool karte, bool balken)
            {
                Frisch();
                var raum = Enumerable.Range(0, _dungeon.Raeume.Count).MaxBy(r => _dungeon.Raeume[r].Dinge.Count(x => x.Art is "aschling" or "fresser"));
                if (raum != _raumNr || karte) { RaumBetreten(raum, 0); }
                for (var r = 0; karte && r < _dungeon.Raeume.Count; r++) { _besucht.Add(r); }
                _welt = new WachtWelt(_zahlen, _raum, _wege, _startzahl + raum, false, null, _dungeon.Schwierigkeit, _besitz);
                Umzingeln(false);
                BildNeu();
                _anzeige.Runde(_welt);
                LageZeigen();
                Anzeigen(titel, zahlen, karte, balken);
            }
            async Task Lage(string name, bool titel, bool zahlen, bool karte, bool balken)
            {
                Kampf(titel, zahlen, karte, balken);
                _zaehlt = true;
                await Zaehlen(name);
                _zaehlt = false;
            }
            _anzeige.Visible = false;
            await Lage("Kampf ohne Anzeige", false, false, false, false);
            _anzeige.Visible = true;
            await Lage("Kampf", false, false, false, false);
            await Lage("Kampf, Balken und Zahlen", false, true, false, true);
            await Lage("Kampf, Titeltafel", true, false, false, false);
            await Lage("Kampf, Karte", false, false, true, false);
            await Lage("Kampf, alles", true, true, true, true);
            foreach (var m in Menues())
            {
                m.Auf();
                await Bilderlang(4);
                await Zaehlen(m.Name);
            }
            foreach (var (name, bauen) in Fuellungen().Where(f => f.Name is "leer" or "hoechste Staerkung"))
            {
                Frisch();
                _besitz = bauen();
                Tasche(true);
                await Bilderlang(4);
                await Zaehlen("Tasche " + name);
            }
            // echte neue Fenstergroesse bei offener Tasche, Bild fuer Bild: jede Flaeche darf in jedem Bild nur einmal gezeichnet werden (Halle hoechstens wie vorher allein,
            // Tafel hoechstens wie in Ruhe), sonst laege beim Neuaufbau die alte Tafel noch unter der neuen
            Kampf(false, false, false, false);
            await Zaehlen("Halle vor neuer Groesse");
            var halle = GanzesBild().Welt;
            _laeuft = true;
            Tasche(true);
            await Bilderlang(8);
            var ruhe = GanzesBild();
            var fenster = GetWindow();
            var gross = fenster.Size;
            foreach (var g in new[] { gross * 3 / 4, gross })
            {
                fenster.Size = g;
                var (hoechst, mitHalle, doppelt) = (0, 0, 0);
                for (var b = 0; b < 40; b++)
                {
                    await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
                    var z = GanzesBild();
                    hoechst = Math.Max(hoechst, z.Welt + z.Flaeche);
                    if (z.Welt > 0) { mitHalle++; }
                    if (z.Welt > halle || z.Flaeche > ruhe.Flaeche + 1) { doppelt++; }
                    if (z.Welt > 0 || z.Flaeche != ruhe.Flaeche) { _probeAus.WriteLine(string.Create(CultureInfo.InvariantCulture, $"{_mit};neue Groesse {g.X}x{g.Y} Bild {b};{z.Welt};{z.Flaeche};{z.Welt + z.Flaeche};{z.Dreiecke};{z.FlaecheDreiecke};0")); }
                }
                Belegt(string.Create(CultureInfo.InvariantCulture, $"neue Groesse {g.X}x{g.Y} mit offener Tasche: hoechstens {hoechst} Aufrufe, Halle allein {halle}, Tafel in Ruhe {ruhe.Flaeche}, {mitHalle} Bilder mit Halle, {doppelt} mit doppelter Flaeche"), hoechst <= 32 && mitHalle > 0 && doppelt == 0);
            }
        }
        catch (Exception e) { Belegt("Abbruch: " + e, false); }
        ProbeFertig();
    }

    /// <summary>Die Zaehlprobe haelt das Spiel an, will die Bildschirmknoepfe aber sehen.</summary>
    private bool _zaehlt;
}
