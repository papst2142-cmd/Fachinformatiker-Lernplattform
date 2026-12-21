using Godot;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel;

/// <summary>
/// Phase 2, Teil P2-B1 (Weisung GP-59, Kurzplan GP-44 B1): Kamera wie im bisherigen Spiel. Sobald der Spielkern spielt, fuehrt
/// <see cref="KameraFuehrung"/> (Regeln der Engine und des Kerns, ohne Godot) die Kamera; diese Datei gibt nur die Godot-Eingaben
/// in Punkten weiter und setzt die Godot-Kamera genau auf die Lage der Engine (Auge, Achsen, Sichtfeld, naechste Ebene, Versatz).
/// Maus: rechte Taste drehen/neigen, Rad zoomen, Klick = Antippen (genauer Bodenpunkt bzw. Haus wie die App). Tasten nach der
/// Tastenbelegung der Optionen (Q/E drehen, R/G neigen, +/- zoomen, I Ich-Sicht, Enter hinein). Handy: Sticks (links gehen, rechts
/// umsehen), zwei Finger zoomen/drehen/neigen, Tipp = Antippen. Ohne Spielkern (nur ansehen, Messlauf) bleibt die Kamera der Probe.
/// </summary>
public partial class Haupt
{
    private KameraFuehrung? _kameraFuehrung;
    private float _punktFaktor = 1f;

    /// <summary>
    /// Ursprung des Innenraums in der Godot-Welt (Teil P2-D legt den Raum dorthin; die Kamera rechnet drinnen in Raum-Koordinaten
    /// wie die Engine und verschiebt nur um diesen Punkt). Ohne Angabe liegt der Raum im Ursprung.
    /// </summary>
    private Vector3 KameraInnenUrsprung { get; set; }

    /// <summary>Verdeckte Hoehe oben (Kopfzeile) und unten (Tafel) in Bildpunkten; setzt die Tafel (Teil P2-C).</summary>
    private (float Oben, float Unten) KameraFreiBildpunkte { get; set; }

    /// <summary>Die Kameraregeln des Spiels (null ohne spielenden Kern).</summary>
    private KameraFuehrung? KameraJetzt()
    {
        if (_kameraFuehrung is null && _kern?.Spiel is { } spiel)
        {
            EinstellungenDerKameraLesen(_kern);
            _kameraFuehrung = new KameraFuehrung(spiel);
            // Umstieg Godot (GU-02, L5): Ich-Sicht an/aus und Blickrichtung an den Bildschirmleser wie die App (IchAnsage)
            _kameraFuehrung.IchAnsage += (_, text) => HudVorlesen(text);
            // Punkte wie Tafel und HUD (TafelMassstab, P2-C/P2-C2): Finger, Sticks, freier Bereich und Schilder in denselben Punkten
            _punktFaktor = TafelMassstab;
            GD.Print($"KAMERA wie im Spiel, Punktfaktor {_punktFaktor:0.00}");
        }
        return _kameraFuehrung;
    }

    /// <summary>Wie die App beim Start: Tastenbelegung, Antippen, Umsehen umkehren, Blickfeld, Empfindlichkeiten aus den Optionen.</summary>
    private static void EinstellungenDerKameraLesen(SpielAnbindung kern)
    {
        try
        {
            var ordner = Path.GetDirectoryName(kern.Schreiber.Lernstand.Pfad)!;
            var werte = new Einstellungen(ordner).Laden();
            Tastenbelegung.Aktuell = Tastenbelegung.Lesen(werte);
            Gehbedienung.AntippenAn = Gehbedienung.Lesen(werte);
            Umsehbedienung.Uebernehmen(werte);
            Ichwackeln.Uebernehmen(werte);
            Blickfeldbedienung.Uebernehmen(werte);
            Empfindlichkeit.AlleUebernehmen(werte);
            // Luecke L4: eigene Anordnung, ausgeblendete Knoepfe und Raster aus den Optionen „Knöpfe anordnen“ (wie App.axaml.cs)
            KnopfAnordnung.Uebernehmen(werte);
        }
        catch (Exception f) when (f is IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
        {
            GD.PrintErr("KAMERA_OPTIONEN_FEHLER " + f.Message);
        }
    }

    partial void KameraFuehren(float dt, ref bool erledigt)
    {
        if (_messlauf || KameraJetzt() is not { } f)
        {
            return;
        }
        var groesse = GetViewport().GetVisibleRect().Size;
        f.Breite = groesse.X / _punktFaktor;
        f.Hoehe = groesse.Y / _punktFaktor;
        // S 0.82.0 (P12-959): im Bildvergleich "nur die Stadt" sind Kopfzeile und Tafel ausgeblendet, nichts verdeckt das Bild
        // (kein Versatz; das Werkzeug hat keinen Spiel-HUD)
        f.Frei = BilderprobeNurStadt ? (0, 0) : (KameraFreiBildpunkte.Oben / _punktFaktor, KameraFreiBildpunkte.Unten / _punktFaktor);
        f.Takt(dt);
        // linker Stick fuer das Gehen des naechsten Bilds (Haupt.Bewegen: vor = -Y), Drehung fuer die Gehrichtung
        var (vor, seit) = f.StickGehen(dt);
        _stick = new Vector2((float)seit, (float)-vor);
        _drehung = f.Aktuell.Drehung;
        // A 1.58.1 (Sammelliste 575): Auge der Ich-Sicht nie in einem Fahrzeug (Haupt.KameraSchutz.cs)
        KameraSchutz(f);
        KameraAnwenden(f.LageJetzt(), f.Spiel.ImInnenraum ? KameraInnenUrsprung : Vector3.Zero);
        // A 1.67.0 (Weisung GU-45a): nur im Start-Test-Schritt "Durchsicht Abstand" die Kamera in festem Abstand vor dem Haus
        DurchsichtAbstandKamera();
        // S 0.82.0 (P12-959): im Bildvergleich "nur die Stadt" keine Durchsicht (sie haengt an der Figur) und keine Namensschilder
        // (Bedienelemente des Spiels)
        if (!BilderprobeNurStadt)
        {
            DurchsichtNachKamera(f);
            SchilderNachKamera(f);
        }
        EinrichtenNachKamera(f);
        erledigt = true;
    }

    /// <summary>Teil P2-B2: nach der Kamera die durchsichtigen Haeuser setzen (Haupt.Durchsicht.cs, Entwurf bis zum Bild-OK).</summary>
    partial void DurchsichtNachKamera(KameraFuehrung f);

    /// <summary>Teil P2-B (GP-64): nach der Kamera die Namensschilder ueber den Haeusern setzen (Haupt.KameraSchilder.cs, bis zum Bild-OK lokal).</summary>
    partial void SchilderNachKamera(KameraFuehrung f);

    /// <summary>Je Bild nach der Kamera: Markierung beim Einrichten (Vorschau, Auswahl; Haupt.KameraEinrichten.cs).</summary>
    partial void EinrichtenNachKamera(KameraFuehrung f);

    /// <summary>Kamera der Fuehrung, wenn sie nah in der Ich-Sicht ist (ab <see cref="IchSicht.NahAb"/>), sonst null.</summary>
    private Kamera? IchFigurNah() =>
        _kameraFuehrung?.Aktuell is { } k && k.IchAnteil >= IchSicht.NahAb ? k : null;

    /// <summary>Godot-Kamera genau auf die Lage der Engine setzen.</summary>
    private void KameraAnwenden(KameraFuehrung.Lage l, Vector3 ursprung)
    {
        var basis = new Basis(Gd3(l.Rechts), Gd3(l.Hoch), Gd3(l.Zurueck));
        // A 1.63.0 (Weisung P12-902 Punkt 1): nah in der Ich-Sicht sitzt das Auge vor den Augen der gezeigten Figur (sie dreht
        // in den Blick, Haupt.Spielfigur.cs), nicht an der Stelle der alten Figur der Engine (dort lag es beim Umsehen im Stehen
        // im Hinterkopf der neuen Figur: Haare im Bild). Blickrichtung, Sichtfeld und naechste Ebene bleiben die der Engine.
        var auge = IchFigurNah() is not null && _spielfigur?.Auge is { } a ? a : Gd3(l.Auge) + ursprung;
        _kamera.GlobalTransform = new Transform3D(basis, auge);
        if (l.Versatz == 0f)
        {
            _kamera.Projection = Camera3D.ProjectionType.Perspective;
            _kamera.KeepAspect = Camera3D.KeepAspectEnum.Height;
            _kamera.Fov = l.Sichtfeld;
            _kamera.Near = l.Nah;
        }
        else
        {
            var (groesse, versatzY) = KameraFuehrung.Frustum(l);
            _kamera.KeepAspect = Camera3D.KeepAspectEnum.Height;
            _kamera.SetFrustum(groesse, new Vector2(0, versatzY), l.Nah, _kamera.Far);
        }
    }

    private static Vector3 Gd3(System.Numerics.Vector3 v) => new(v.X, v.Y, v.Z);

    partial void KameraSzeneGewechselt(bool drinnen)
    {
        // neue Flaeche: Finger und Sticks los (wie die App beim Wechsel des Spiels); die Innenkamera legt die Fuehrung selbst an
        _kameraFuehrung?.FingerAlleLos();
        _stick = Vector2.Zero;
    }

    partial void EingabeVorherKarte(InputEvent e, ref bool verbraucht)
    {
        if (_messlauf || KameraJetzt() is not { } f)
        {
            return;
        }
        var handy = OS.GetName() == "Android";
        var p = _punktFaktor;
        switch (e)
        {
            // Android meldet einen Finger zusaetzlich als Maus: dort nur die Finger, die Maus-Abbilder werden geschluckt
            case InputEventMouse when handy:
                verbraucht = true;
                break;
            case InputEventMouseButton { ButtonIndex: MouseButton.WheelUp or MouseButton.WheelDown } rad:
                if (rad.Pressed)
                {
                    // eine Raste wie die App (Delta 1 je Raste); Godot meldet bei feinen Raedern den Anteil in Factor
                    var anteil = rad.Factor > 0 ? rad.Factor : 1f;
                    f.Mausrad((rad.ButtonIndex == MouseButton.WheelUp ? 1 : -1) * anteil);
                }
                verbraucht = true;
                break;
            case InputEventMouseButton { ButtonIndex: MouseButton.Left or MouseButton.Right } m:
                if (m.Pressed)
                {
                    f.MausDruecken(m.ButtonIndex == MouseButton.Right, m.Position.X / p, m.Position.Y / p);
                }
                else
                {
                    f.MausLos(m.ButtonIndex == MouseButton.Right, m.Position.X / p, m.Position.Y / p);
                }
                verbraucht = true;
                break;
            case InputEventMouseMotion mm:
                f.MausBewegen(mm.Position.X / p, mm.Position.Y / p);
                verbraucht = true;
                break;
            case InputEventScreenTouch t:
                if (t.Pressed)
                {
                    f.FingerAuf(t.Index, t.Position.X / p, t.Position.Y / p);
                }
                else if (t.Canceled)
                {
                    f.FingerAlleLos();
                }
                else
                {
                    f.FingerAb(t.Index, t.Position.X / p, t.Position.Y / p);
                }
                verbraucht = true;
                break;
            case InputEventScreenDrag d:
                f.FingerBewegt(d.Index, d.Position.X / p, d.Position.Y / p);
                verbraucht = true;
                break;
            case InputEventKey { Pressed: true } k when TastenName(k) is { } name:
                verbraucht = f.Taste(name);
                break;
        }
    }

    /// <summary>Godot-Taste als Name der Avalonia-Taste (so heissen die Tasten in der Tastenbelegung der Optionen).</summary>
    private static string? TastenName(InputEventKey k) => KameraTasten.Name(OS.GetKeycodeString(k.Keycode));
}
