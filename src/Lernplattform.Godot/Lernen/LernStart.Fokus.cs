using Godot;

namespace Lernplattform.GodotLernen;

/// <summary>
/// A 1.69.1 (Weisung EE-W62k): die ganze App mit dem Controller (und der Tastatur) bedienen, an EINER Stelle fuer alle Seiten, mit
/// Godots eigener Fokus-Fuehrung (<c>ui_up/down/left/right/accept/cancel</c>, aus der Belegung gefuellt). Godot sucht den naechsten
/// Fokus nur im sichtbaren Teil einer Bildlauf-Liste (Fund Funktionsprobe: Dashboard "Vorheriger Monat" unter dem Rand war mit dem
/// Steuerkreuz nie erreichbar). Darum hier: (1) kommt "hoch"/"runter" unbehandelt an, geht der Fokus auf das naechste Feld in
/// dieser Richtung in derselben Liste (auch unter dem Rand), sonst rollt die Liste um eine halbe Hoehe; (2) wechselt der Fokus nach Controller oder Tastatur,
/// rollt die Liste ihn ganz ins Bild (Godots <c>follow_focus</c> taete das auch nach einem Mausklick; Maus und Finger bleiben wie
/// bisher). Der Fokusring zeigt sich nur nach Controller oder Tastatur (Godot-Vorgabe <c>gui/common/show_focus_state_on_pointer_event</c>
/// = 1: nach Zeiger nur bei Feldern mit Texteingabe). Gegenprobe <c>--eingabeprobe-ohne-loesung</c>: alles das aus.
/// </summary>
public partial class LernStart
{
    /// <summary>Kam die letzte Eingabe von Maus oder Finger (dann rollt ein Fokuswechsel nichts)?</summary>
    private static bool _zeigerZuletzt = true;

    private static void FokusEingabe(InputEvent e)
    {
        switch (e)
        {
            case InputEventMouseButton { Pressed: true } or InputEventScreenTouch { Pressed: true }:
                _zeigerZuletzt = true;
                break;
            case InputEventKey { Pressed: true } or InputEventJoypadButton { Pressed: true }:
            case InputEventJoypadMotion m when Math.Abs(m.AxisValue) > 0.5f:
                _zeigerZuletzt = false;
                break;
        }
    }

    private void FokusFuehrungAnmelden()
    {
        if (GodotSpiel.Haupt.EingabeOhneLoesung)
        {
            return;
        }
        // Ring fuer Felder ohne eigenen Fokusring (FokusRahmen.cs), ueber allen Ebenen (Fenster 50, Rundgang 40); nie ueber einem
        // laufenden Arkade-Spiel
        var ebene = new CanvasLayer { Layer = 120, Name = "FokusRahmen" };
        ebene.AddChild(new FokusRahmen(() => _palette, () => !_zeigerZuletzt && _arkadeLaeuft is null && IsVisibleInTree()));
        AddChild(ebene);
        GetViewport().GuiFocusChanged += c =>
        {
            if (_zeigerZuletzt || !IsInstanceValid(c))
            {
                return;
            }
            for (var n = c.GetParent(); n is not null; n = n.GetParent())
            {
                if (n is ScrollContainer s)
                {
                    s.EnsureControlVisible(c);
                }
            }
        };
    }

    /// <summary>
    /// Fenster (Dialoge, Ebene 50) und Rundgang (Ebene 40) liegen ueber der Seite; Maus und Finger haelt dort eine dunkle Flaeche ab,
    /// den Fokus nichts (Fund Controller-Probe: mit offenem Fenster erreichte das Steuerkreuz die Seitenleiste darunter, und A loeste
    /// dort aus). Godot-Mittel <see cref="Control.FocusBehaviorRecursive"/>: solange eins offen ist, nimmt nichts unter dem Lern-Start
    /// den Fokus.
    /// </summary>
    private void FokusSperre()
    {
        var gesperrt = !GodotSpiel.Haupt.EingabeOhneLoesung && (Seiten.Dialoge.Offen > 0 || RundgangEbene.Offen is not null);
        var soll = gesperrt ? FocusBehaviorRecursiveEnum.Disabled : FocusBehaviorRecursiveEnum.Inherited;
        if (FocusBehaviorRecursive != soll)
        {
            FocusBehaviorRecursive = soll;
        }
    }

    /// <summary>Oberste Ebene mit Feldern (Fenster, Rundgang), sonst null: dort beginnt das Steuerkreuz ohne Fokus.</summary>
    private Control? ErstesFeldOben()
    {
        foreach (var schicht in GetTree().Root.GetChildren().OfType<CanvasLayer>().Where(c => c.Visible).OrderByDescending(c => c.Layer))
        {
            if (Felder(schicht).FirstOrDefault(f => f.IsVisibleInTree()) is { } feld)
            {
                return feld;
            }
        }
        return null;
    }

    /// <summary>
    /// Vor Godots Richtungssuche (aus _Input): steht der Fokus in einer Bildlauf-Liste und fuehrt Godots Nachbar "hoch"/"runter"
    /// aus der Liste hinaus (oder gibt es keinen), obwohl in der Liste dahinter noch ein Feld kommt (unter dem Rand, Godot sucht nur im
    /// sichtbaren Teil), bekommt dieses Feld den Fokus (Fund Controller-Probe: "Mein Projekt" unten in der Seitenleiste war nie
    /// erreichbar, "runter" sprang von "Testprojekte" zu "Hilfe"). true = behandelt.
    /// </summary>
    private bool ListeZuerst(InputEvent e)
    {
        if (GodotSpiel.Haupt.EingabeOhneLoesung || e is InputEventMouse || e is InputEventScreenTouch || e is InputEventScreenDrag)
        {
            return false;
        }
        if (InDerReihe(e))
        {
            return true;
        }
        var runter = e.IsActionPressed("ui_down", true);
        // Felder, die hoch/runter selbst brauchen (Text, Listen, senkrechte Regler), behalten die Taste (BrauchtSelbst)
        if ((!runter && !e.IsActionPressed("ui_up", true)) || GetViewport().GuiGetFocusOwner() is not { } feld
            || BrauchtSelbst(feld, e, senkrecht: true))
        {
            return false;
        }
        for (var n = feld.GetParent(); n is not null; n = n.GetParent())
        {
            if (n is not ScrollContainer { VerticalScrollMode: not ScrollContainer.ScrollMode.Disabled } s)
            {
                continue;
            }
            var godot = feld.FindValidFocusNeighbor(runter ? Side.Bottom : Side.Top);
            if (godot is not null && s.IsAncestorOf(godot))
            {
                return false;
            }
            if (Naechstes(s, feld, runter) is not { } ziel)
            {
                return false;
            }
            ziel.GrabFocus();
            s.EnsureControlVisible(ziel);
            return true;
        }
        return false;
    }

    /// <summary>
    /// Braucht das Feld diese Richtung selbst (dann fuehrt nicht diese Stelle den Fokus weiter)? Listen beide Richtungen, Textfelder
    /// nur die Tastatur (siehe unten);
    /// ein waagerechter Regler (Godot <see cref="HSlider"/>, <see cref="Seiten.FarbRegler"/>) nur links/rechts, ein senkrechter nur
    /// hoch/runter (Fund Funktionsprobe Controller, Optionen: von "Gesamt" oder "Blickfeld Ich-Sicht" am oberen Rand sprang "hoch" in
    /// die Kopfleiste, alles darueber war mit dem Steuerkreuz nicht mehr erreichbar). Der Farbregler nimmt wie in der App auch die
    /// Pfeile hoch/runter der Tastatur; hoch/runter am Controller fuehrt weiter.
    /// </summary>
    private static bool BrauchtSelbst(Control feld, InputEvent e, bool senkrecht)
    {
        if (feld is ItemList or Tree)
        {
            return true;
        }
        // Textfelder brauchen die Pfeile nur von der Tastatur (Schreibmarke), ein einzeiliges auch dort nicht hoch/runter; das
        // Steuerkreuz fuehrt weiter (Funde: "Repository" oben am Rand sprang mit "hoch" in die Kopfleiste, aus dem Ergebnisfeld der
        // Sicherungspruefung, hoeher als die Liste, ging es gar nicht mehr hinaus)
        if (feld is TextEdit)
        {
            return e is InputEventKey;
        }
        if (feld is LineEdit)
        {
            return !senkrecht && e is InputEventKey;
        }
        if (feld is Seiten.FarbRegler)
        {
            return !senkrecht || e is InputEventKey;
        }
        if (feld is Godot.Range)
        {
            return senkrecht ? feld is not HSlider : feld is not VSlider;
        }
        return false;
    }

    /// <summary>
    /// "Links"/"rechts" bleibt in der Reihe: liegt in dieser Richtung ein Feld auf derselben Hoehe (in derselben Bildlauf-Liste, sonst
    /// auf derselben Seite), Godots Nachbar aber nicht in dieser Reihe, bekommt das naechste Feld der Reihe den Fokus (Fund
    /// Controller-Probe: unter der Projektliste sprang "rechts" vom Pfeil "←" in die Liste, der Pfeil "→" war nie erreichbar).
    /// </summary>
    private bool InDerReihe(InputEvent e)
    {
        var rechts = e.IsActionPressed("ui_right", true);
        if ((!rechts && !e.IsActionPressed("ui_left", true)) || GetViewport().GuiGetFocusOwner() is not { } feld
            || BrauchtSelbst(feld, e, senkrecht: false))
        {
            return false;
        }
        Node? wurzel = null;
        for (var n = feld.GetParent(); n is not null && wurzel is null; n = n.GetParent())
        {
            if (n is ScrollContainer)
            {
                wurzel = n;
            }
        }
        wurzel ??= ArkadeSichtbar ? _arkadeSeite : LernenSichtbar ? _lernSeite : _start is { Visible: true } ? _start : null;
        if (wurzel is null || !wurzel.IsAncestorOf(feld))
        {
            return false;
        }
        var a = feld.GetGlobalRect();
        var reihe = Felder(wurzel).Where(c => c != feld && c.GetGlobalRect() is var r && r.Position.Y < a.End.Y - 1 && r.End.Y > a.Position.Y + 1
            && (rechts ? r.Position.X >= a.End.X - 1 : r.End.X <= a.Position.X + 1)).ToList();
        if (reihe.Count == 0)
        {
            return false;
        }
        var godot = feld.FindValidFocusNeighbor(rechts ? Side.Right : Side.Left);
        if (godot is not null && reihe.Contains(godot))
        {
            return false;
        }
        var ziel = reihe.OrderBy(c => rechts ? c.GetGlobalRect().Position.X - a.End.X : a.Position.X - c.GetGlobalRect().End.X).First();
        ziel.GrabFocus();
        return true;
    }

    /// <summary>
    /// "Hoch"/"runter" ohne Ziel im sichtbaren Teil: das naechste Feld in dieser Richtung in derselben Bildlauf-Liste (auch unter dem
    /// Rand) bekommt den Fokus und wird ins Bild gerollt; gibt es keins mehr, rollt die Liste um eine halbe Hoehe (langer Text ohne
    /// Knopf). true = behandelt.
    /// </summary>
    private bool WeiterRollen(InputEvent e)
    {
        var runter = e.IsAction("ui_down");
        if ((!runter && !e.IsAction("ui_up")) || GetViewport().GuiGetFocusOwner() is not { } feld)
        {
            return false;
        }
        for (var n = feld.GetParent(); n is not null; n = n.GetParent())
        {
            if (n is not ScrollContainer { VerticalScrollMode: not ScrollContainer.ScrollMode.Disabled } s)
            {
                continue;
            }
            // naechstes Feld: zuerst der kleinste senkrechte Abstand, dann der kleinste waagerechte (wie Godots Richtungssuche)
            var ziel = Naechstes(s, feld, runter);
            if (ziel is not null)
            {
                ziel.GrabFocus();
                s.EnsureControlVisible(ziel);
                return true;
            }
            var leiste = s.GetVScrollBar();
            var vorher = s.ScrollVertical;
            s.ScrollVertical = (int)Math.Clamp(vorher + (runter ? 1 : -1) * Math.Max(40, s.Size.Y / 2), leiste.MinValue, Math.Max(0, leiste.MaxValue - leiste.Page));
            if (s.ScrollVertical != vorher)
            {
                return true;
            }
            // diese Liste ist am Ende: die aeussere versuchen
        }
        // ausserhalb jeder Liste (Fund Controller-Probe: "Programm beenden" unter den Startkarten war nie erreichbar): das naechste Feld
        // der sichtbaren Seite in dieser Richtung
        var seite = ArkadeSichtbar ? _arkadeSeite : LernenSichtbar ? _lernSeite : _start is { Visible: true } ? _start : null;
        if (seite is not null && seite.IsAncestorOf(feld) && Naechstes(seite, feld, runter) is { } weiter)
        {
            weiter.GrabFocus();
            return true;
        }
        return false;
    }

    /// <summary>Naechstes Feld unter <paramref name="wurzel"/> unter (oder ueber) <paramref name="feld"/>: kleinster senkrechter, dann waagerechter Abstand.</summary>
    private static Control? Naechstes(Node wurzel, Control feld, bool runter)
    {
        var hier = feld.GetGlobalRect();
        Control? ziel = null;
        var bestes = (float.MaxValue, float.MaxValue);
        foreach (var c in Felder(wurzel))
        {
            var r = c.GetGlobalRect();
            var abstand = runter ? r.Position.Y - hier.End.Y : hier.Position.Y - r.End.Y;
            if (c == feld || abstand < -1)
            {
                continue;
            }
            var wert = (Math.Max(0, abstand), Math.Abs(r.GetCenter().X - hier.GetCenter().X));
            if (wert.Item1 < bestes.Item1 - 0.5f || (Math.Abs(wert.Item1 - bestes.Item1) <= 0.5f && wert.Item2 < bestes.Item2))
            {
                (ziel, bestes) = (c, wert);
            }
        }
        return ziel;
    }

    /// <summary>Sichtbare Felder mit vollem Fokus unter <paramref name="wurzel"/> (ohne gesperrte Knoepfe, wie Godots Fokus-Suche).</summary>
    private static IEnumerable<Control> Felder(Node wurzel)
    {
        foreach (var k in wurzel.GetChildren())
        {
            if (k is not Control { Visible: true } c)
            {
                continue;
            }
            if (c.FocusMode == Control.FocusModeEnum.All && c is not BaseButton { Disabled: true })
            {
                yield return c;
            }
            foreach (var t in Felder(c))
            {
                yield return t;
            }
        }
    }
}
