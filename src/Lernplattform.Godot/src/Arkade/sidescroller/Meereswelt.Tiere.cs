using Godot;

namespace Lernplattform.GodotSpiel.Arkade.SideScroller;

/// <summary>
/// Bild der 15 Tiere (Weisung ARK-62, Plan SS-18 Abschnitt 4): je Art eine <see cref="Schar"/> (ein Zeichenaufruf fuer alle gleichen Stuecke, keiner,
/// solange keins im Bild ist). Die Modelle schauen nach -x (dem Boot entgegen), die Seite zur Kamera ist +z. Jeder Zustand ist sichtbar: Warnung
/// (oranges Warnlicht, Silberblitzen, Blasenspur), Angriff (vorschnellen, aufblaehen, Faeden herab, aus der Spalte steigen), vertrieben (zieht ab).
/// Farbregel 4a: Orange/Rot = Gefahr, gelber Griffring = greifen.
/// </summary>
public sealed partial class Meereswelt
{
    /// <summary>Groesse der Modelle im Spiel (dieselben Massstaebe wie die von Chat angenommenen Vorschlagsbilder SS-18a).</summary>
    private const float MuraeneGross = 1.5f, FelsGross = 1.4f, BarrakudaGross = 1.35f, RobbeGross = 1.35f, GlutaalGross = 1.6f, SchneckeGross = 1.4f,
        SpuckGross = 1.6f, ViperGross = 1.4f, SchleimaalGross = 2.0f, StaatsGross = 1.3f, MuellGross = 2.0f, KormoranGross = 2f, WollGross = 1.4f;

    /// <summary>Halbmesser des aufgeblaehten Kugelfisch-Modells (Kugel 0,8 m).</summary>
    private const float KugelModell = 0.8f;

    /// <summary>So weit liegt der Kopf des Groenlandhais (Modell) vor seinem Ursprung; die Regeln treffen bei X - 0,9.</summary>
    private const float HaiKopf = 1.55f;

    private void Tier(string name, float x, float y, float z, float drehZ, float gross, Color? farbe = null, bool gespiegelt = false)
    {
        var basis = new Basis(Vector3.Back, drehZ);
        if (gespiegelt)
        {
            // schwimmt nach rechts davon: um y gedreht, damit die helle Seite zur Kamera bleibt
            basis *= new Basis(Vector3.Up, Mathf.Pi);
        }
        _scharen[name].Dazu(new Transform3D(basis.Scaled(Vector3.One * gross), new Vector3(x, y, z)), farbe ?? Colors.White);
    }

    /// <summary>Kleines leuchtendes Warnlicht (oranger Schein an Auge oder Maul), pulsiert, solange das Tier warnt.</summary>
    private void Warnlicht(float x, float y, float z, float uhr, float gross = 0.16f)
    {
        var puls = 0.6f + (0.4f * Mathf.Sin(uhr * 18f));
        _scharen["blase"].Dazu(new Transform3D(Basis.FromScale(Vector3.One * gross * (0.8f + (0.4f * puls))), new Vector3(x, y, z)), new Color(Warnorange, Warnorange.A * puls));
    }

    /// <summary>Drehung um z, damit ein Modell mit Kopf bei -x in Richtung (dx, dy) schaut.</summary>
    private static float Blick(float dx, float dy) => Mathf.Atan2(-dy, -dx);

    /// <summary>
    /// Nur was ins Bild reicht, kommt in die Schar: ein Tier weit hinter dem Boot (oder seine Hoehle) kostet sonst einen Zeichenaufruf, obwohl man es
    /// nicht sieht (die Scharen werden nie nach ihrem Kasten weggeblendet). Gerechnet wird mit Kopf, Heim und der ganzen Reihe der Barrakudas.
    /// </summary>
    private static bool ImBild(Regeln r, Tier t)
    {
        var reihe = t.Sorte switch { "barrakuda" => Regeln.Barrakudas * Regeln.BarrakudaAbstand, "wollkrabbe" => Regeln.Wollkrabben * Regeln.WollAbstand, _ => 0f };
        var links = MathF.Min(t.X, t.Meter) - 4f;
        var rechts = MathF.Max(t.X, t.Meter) + reihe + 4f;
        return rechts >= r.Links && links <= r.Rechts;
    }

    private void TiereZeigen(Regeln r)
    {
        foreach (var t in r.Tiere)
        {
            if (t.Zustand == TierZustand.Wartet || !ImBild(r, t))
            {
                continue;
            }
            switch (t.Sorte)
            {
                case "muraene": MuraeneZeigen(r, t); break;
                case "viperfisch": ViperZeigen(r, t); break;
                case "kugelfisch": KugelZeigen(t); break;
                case "barrakuda": BarrakudasZeigen(r, t); break;
                case "robbe": Tier("g_robbe", t.X, t.Y, 0.3f, t.Zustand == TierZustand.Weg ? -0.3f : -0.12f, RobbeGross, gespiegelt: t.Zustand is TierZustand.Zurueck or TierZustand.Weg); break;
                case "hai": HaiZeigen(r, t); break;
                case "maehne": MaehneZeigen(r, t); break;
                case "glutaal": GlutaalZeigen(r, t); break;
                case "eisenschnecke": Tier("g_eisenschnecke", t.X, t.Y - 0.45f, 0.7f, 0, SchneckeGross, gespiegelt: t.Zustand == TierZustand.Weg); break;
                case "spuckfisch": SpuckZeigen(r, t); break;
                case "schleimaal": SchleimaalZeigen(r, t); break;
                case "staatsqualle": StaatsZeigen(r, t); break;
                case "muell": MuellZeigen(r, t); break;
                case "kormoran": KormoranZeigen(r, t); break;
                case "wollkrabbe": WollZeigen(r, t); break;
                case "krebs": KrebsZeigen(r, t); break;
                case "feuerfisch": FeuerfischZeigen(t); break;
                case "rochen": RochenZeigen(t); break;
            }
        }
    }

    /// <summary>Muraene: Kopf vor dem Felsloch, der Leib fuehrt schraeg hinein; beim Warnen leuchten die Augen, beim Angriff schnellt sie vor.</summary>
    private void MuraeneZeigen(Regeln r, Tier t)
    {
        var (hx, hy) = r.TierHeim(t);
        Tier("g_muraenenfels", hx + 2.2f, hy - 0.28f, 0.4f, 0, FelsGross);
        var (kx, ky) = r.KopfOrt(t);
        // der Kopf liegt ruhig im Loch, vorgeschnellt weiter vorn; der Leib zeigt immer zur Hoehle zurueck (in die Tiefe hinein)
        var zurHoehle = Mathf.Atan2(hy - ky, (hx + 2.2f) - kx);
        var basis = new Basis(Vector3.Back, zurHoehle) * new Basis(Vector3.Up, Mathf.DegToRad(55f * (1f - t.Offen)));
        basis = basis.Rotated(Vector3.Back, Mathf.DegToRad(6f * Mathf.Sin(_zeit * 3f)));
        _scharen["g_muraene"].Dazu(new Transform3D(basis.Scaled(Vector3.One * MuraeneGross), new Vector3(kx - 0.2f, ky, 2.4f - (2.0f * t.Offen))), Colors.White);
        if (t.Zustand == TierZustand.Warnt)
        {
            Warnlicht(kx - 0.1f, ky + 0.3f, 2.9f - (2.0f * t.Offen), t.Uhr);
        }
    }

    /// <summary>Viperfisch: schwarz, nur im Licht des Bootes gut zu sehen; zielt mit dem Kopf auf das Boot, rotes Auge glimmt beim Warnen.</summary>
    private void ViperZeigen(Regeln r, Tier t)
    {
        var (hx, hy) = r.TierHeim(t);
        var (kx, ky) = r.KopfOrt(t);
        var blick = t.Zustand is TierZustand.Warnt or TierZustand.Greift ? Blick(t.ZielX - hx, t.ZielY - hy) : Mathf.Sin(_zeit * 0.8f) * 0.08f;
        var hell = Hell(r, kx, ky);
        Tier("g_viperfisch", kx, ky, 0.4f, blick, ViperGross, hell * hell, gespiegelt: t.Zustand == TierZustand.Weg);
        if (t.Zustand == TierZustand.Warnt)
        {
            Warnlicht(kx - 0.35f, ky + 0.12f, 0.8f, t.Uhr, 0.12f);
        }
    }

    /// <summary>
    /// Muell: treibt im Wasser oder haengt in der Schraube. Losgemacht steigt er auf; gibt es ueber dem Abschnitt eine Wasseroberflaeche (Sturm, Krake),
    /// dann legt er sich dort auf die Seite und schwimmt mit den Wellen weiter, bis er hinten aus dem Bild ist (ARK-108).
    /// </summary>
    private void MuellZeigen(Regeln r, Tier t)
    {
        if (t.Haengt && t.Zustand != TierZustand.Weg)
        {
            Tier("g_muell", t.X, t.Y, 0.9f, _zeit * 1.5f, MuellGross * 0.65f);
            return;
        }
        const float Tiefe = 0.6f, Liegt = 1.25f, TiefImWasser = 1.15f;
        var (y, dreh) = (t.Y, 0.14f);
        if (t.Zustand == TierZustand.Weg && _wellenDa)
        {
            var schwimmt = WellenHoehe(r, t.X, Tiefe) - TiefImWasser;
            y = Mathf.Min(t.Y, schwimmt);
            // auf den letzten Metern legt er sich um, oben schaukelt er mit der Welle
            var oben = Mathf.SmoothStep(-2.5f, 0.5f, t.Y - schwimmt);
            dreh += oben * (Liegt + (0.6f * (WellenHoehe(r, t.X + 0.8f, Tiefe) - WellenHoehe(r, t.X - 0.8f, Tiefe))));
        }
        Tier("g_muell", t.X, y, Tiefe, dreh, MuellGross);
    }

    /// <summary>Kugelfisch: klein und harmlos, nahe am Boot blaeht er sich auf (Stacheln stehen).</summary>
    private void KugelZeigen(Tier t)
    {
        var atmet = 1f + (0.03f * Mathf.Sin(_zeit * 4f));
        Tier("g_kugelfisch", t.X, t.Y, 0.2f, Mathf.Sin(_zeit * 1.1f) * 0.1f, Regeln.KugelRadius(t) / KugelModell * atmet);
    }

    /// <summary>Barrakudas: erst blitzt es silbern am rechten Rand (Warnung), dann schiesst die Reihe aus sieben quer durchs Bild.</summary>
    private void BarrakudasZeigen(Regeln r, Tier t)
    {
        if (t.Zustand == TierZustand.Warnt)
        {
            // Silberblitzen: ein Schwarm Lichtpunkte in Hoehe der kommenden Reihe
            for (var i = 0; i < 5; i++)
            {
                var a = (t.Uhr * 9f) + (i * 1.7f);
                var hell = Mathf.Max(0f, Mathf.Sin(a));
                _scharen["blase"].Dazu(new Transform3D(Basis.FromScale(new Vector3(0.35f, 0.06f, 0.06f) * (0.6f + hell)), new Vector3(t.X - (0.2f * i), t.Y + (Mathf.Sin(i * 2.3f) * 0.3f), 0.5f)),
                    new Color(1.1f, 1.15f, 1.2f, 0.4f + hell));
            }
            return;
        }
        if (t.Zustand != TierZustand.Greift)
        {
            return;
        }
        for (var i = 0; i < Regeln.Barrakudas; i++)
        {
            var (x, y) = r.BarrakudaOrt(t, i);
            Tier("g_barrakuda", x, y, 0.5f - (i * 0.08f), Mathf.Sin((i * 0.9f) + (_zeit * 6f)) * 0.06f, BarrakudaGross);
        }
    }

    /// <summary>Groenlandhai: kommt langsam aus dem Dunkel, man sieht zuerst die hellen Augen; vertrieben dreht er nach vorn ab.</summary>
    private void HaiZeigen(Regeln r, Tier t)
    {
        var fort = t.Zustand is TierZustand.Zurueck or TierZustand.Weg;
        var schwimmt = Mathf.Sin(_zeit * 1.4f) * 0.04f;
        Tier("g_hai", fort ? t.X - HaiKopf : t.X + HaiKopf - 0.9f, t.Y, -0.2f, schwimmt, 1f, gespiegelt: fort);
        if (t.Zustand == TierZustand.Greift)
        {
            // er ist nah: die Augen leuchten auf
            Warnlicht(t.X - 0.85f, t.Y + 0.2f, 0.25f, t.Uhr, 0.12f);
        }
    }

    /// <summary>Loewenmaehne: Schirm unter der Decke, der Vorhang aus Nesselfaeden waechst herab; ein Schallring zieht ihn kurz hoch.</summary>
    private void MaehneZeigen(Regeln r, Tier t)
    {
        var glocke = r.MaehneGlocke;
        var pumpt = 1f + (0.06f * Mathf.Sin(_zeit * 2.2f));
        _scharen["g_maehne"].Dazu(new Transform3D(Basis.FromScale(new Vector3(pumpt, 1f / pumpt, pumpt)), new Vector3(t.X, glocke, -0.2f)), Colors.White);
        var lang = Mathf.Max(0.25f, glocke - r.MaehneSpitze(t));
        var wehen = Mathf.Sin(_zeit * 0.9f) * 0.05f;
        _scharen["g_maehne_faeden"].Dazu(new Transform3D(new Basis(Vector3.Back, wehen).Scaled(new Vector3(1f, lang, 1f)), new Vector3(t.X, glocke - 0.1f, -0.2f)), Colors.White);
    }

    /// <summary>Glutaal: die Spalte glueht auf (Warnung), dann steigt er heraus und schwingt; vertrieben taucht er zurueck.</summary>
    private void GlutaalZeigen(Regeln r, Tier t)
    {
        var hx = t.Meter;
        var hy = _abschnitt.KabelHoehe(hx) + 0.15f;
        var hoch = r.GlutHoch(t);
        // Glut aus der Spalte: ruhig schwach, beim Warnen pulsierend
        var glut = t.Zustand == TierZustand.Warnt ? 0.7f + (0.3f * Mathf.Sin(t.Uhr * 14f)) : 0.25f;
        _scharen["blase"].Dazu(new Transform3D(Basis.FromScale(new Vector3(0.55f, 0.08f, 0.25f)), new Vector3(hx, hy - 0.05f, 0.6f)), new Color(Glutfarbe, glut * 1.6f));
        if (hoch < 0.05f)
        {
            return;
        }
        // Leib von der Spalte bis zum Kopf, gestreckt auf die jetzige Hoehe; der Kopf schwingt zur Seite
        var kopf = new Vector3(hx + r.GlutSchwung(t, 1f), hy + hoch, 0.6f);
        var fuss = new Vector3(hx, hy - 0.2f, 0.6f);
        var richtung = fuss - kopf;
        var basis = new Basis(Vector3.Back, Mathf.Atan2(richtung.Y, richtung.X)).Scaled(new Vector3(richtung.Length() / 2.4f, GlutaalGross * 0.8f, GlutaalGross * 0.8f));
        _scharen["g_glutaal"].Dazu(new Transform3D(basis, kopf), Colors.White);
    }

    /// <summary>Spuckfisch mit seinen Glutblasen im Bogen; die Backen gluehen, bevor er spuckt.</summary>
    private void SpuckZeigen(Regeln r, Tier t)
    {
        Tier("g_spuckfisch", t.X, t.Y, 0.4f, -0.12f + (Mathf.Sin(_zeit * 1.1f) * 0.05f), SpuckGross);
        var bald = r.Werte.SpuckTakt - t.Uhr;
        if (bald < 0.8f && t.X < r.Rechts - 1f)
        {
            Warnlicht(t.X - 0.55f, t.Y - 0.05f, 0.95f, t.Uhr, 0.14f);
        }
        foreach (var b in t.Blasen)
        {
            if (b.Weg)
            {
                continue;
            }
            var (x, y) = r.BlasenOrt(b);
            Tier("g_glutblase", x, y, 0.3f, 0, 1f + (0.12f * Mathf.Sin((_zeit * 12f) + x)));
        }
    }

    /// <summary>Schleimaal am Kabel, darum blasse Schleimwolken; gegriffen wird er abgezogen und steigt davon.</summary>
    private void SchleimaalZeigen(Regeln r, Tier t)
    {
        var y = t.Zustand == TierZustand.Weg ? t.Y : _abschnitt.KabelHoehe(t.X) + 0.45f;
        Tier("g_schleimaal", t.X - 0.6f, y, 1.0f, Mathf.Sin(_zeit * 2.6f) * 0.05f, SchleimaalGross);
        if (t.Zustand == TierZustand.Weg)
        {
            return;
        }
        for (var i = 0; i < 4; i++)
        {
            var w = (_zeit * 0.5f) + (i * 1.6f);
            _scharen["g_schleim"].Dazu(new Transform3D(Basis.FromScale(Vector3.One * (0.28f + (i * 0.04f) + (0.03f * Mathf.Sin(w)))),
                new Vector3(t.X + (i * 0.5f) - 0.4f, y + 0.45f + (i % 2 * 0.3f) + (0.1f * Mathf.Sin(w)), 0.4f)), new Color(1, 1, 1, 0.55f));
        }
    }

    /// <summary>Staatsqualle: Kette aus 18 Gliedern von oben bis zum Kabel, mit einer wandernden Luecke und dem Riss eines Schallrings.</summary>
    private void StaatsZeigen(Regeln r, Tier t)
    {
        var (oben, unten) = r.StaatsKette(t);
        var schritt = (oben - unten) / (Regeln.StaatsGlieder - 1);
        for (var i = 0; i < Regeln.StaatsGlieder; i++)
        {
            var y = oben - (i * schritt);
            if (!r.StaatsGlied(t, y))
            {
                continue;
            }
            Tier("g_staatsglied", t.X + (0.25f * Mathf.Sin((i * 0.5f) + (_zeit * 0.6f))), y, 0.2f, 0, StaatsGross);
        }
    }

    /// <summary>Kormoran: erst eine Blasenspur von der Oberflaeche zum Ziel (Warnung), dann stoesst er schraeg herab und steigt wieder auf.</summary>
    private void KormoranZeigen(Regeln r, Tier t)
    {
        switch (t.Zustand)
        {
            case TierZustand.Warnt:
                // Blasen perlen von oben her die Bahn entlang, auf der er kommt
                var von = new Vector3(t.X, r.Decke, 0.4f);
                var nach = new Vector3(t.ZielX, t.ZielY, 0.4f);
                var fertig = Mathf.Min(1f, t.Uhr / r.Werte.KormoranWarnung);
                for (var i = 0; i < 10; i++)
                {
                    var s = i / 10f * fertig * 0.7f;
                    _scharen["g_blase"].Dazu(new Transform3D(Basis.FromScale(Vector3.One * (0.8f + (0.4f * Mathf.Sin((_zeit * 7f) + i)))), von.Lerp(nach, s) + new Vector3(Mathf.Sin(i * 2.1f) * 0.15f, 0, 0)), Colors.White);
                }
                break;
            case TierZustand.Greift:
                Tier("g_kormoran", t.X, t.Y, 0.4f, Blick(t.ZielX, t.ZielY), KormoranGross);
                break;
            case TierZustand.Weg:
                // steigt wieder zur Oberflaeche
                Tier("g_kormoran", t.X, t.Y, 0.4f, Blick(0.3f, 1f), KormoranGross);
                break;
        }
    }

    /// <summary>Wollhandkrabben: ein Zug aus fuenf am Kabel; wo sie graben, wirbelt Sand auf, kurz bevor sie das Kabel durchreissen.</summary>
    private void WollZeigen(Regeln r, Tier t)
    {
        for (var i = 0; i < Regeln.Wollkrabben; i++)
        {
            var (x, y) = r.WollOrt(t, i);
            Tier("g_wollkrabbe", x, y - 0.2f, 0.6f, Mathf.Sin((_zeit * 8f) + i) * 0.06f, WollGross, gespiegelt: t.Zustand == TierZustand.Weg);
        }
        if (t.Zustand == TierZustand.Weg)
        {
            return;
        }
        var bald = r.Werte.WollReisst - t.Graben;
        if (bald < 1f)
        {
            for (var i = 0; i < 4; i++)
            {
                var a = ((1f - bald) * 1.2f) + (i * 0.3f);
                _scharen["blase"].Dazu(new Transform3D(Basis.FromScale(Vector3.One * (0.08f + (0.06f * a))), new Vector3(t.X + Mathf.Sin(i * 2.4f) * 0.4f, t.Y + (a * 0.5f), 0.7f)), new Color(0.78f, 0.72f, 0.6f, 1f - (a * 0.4f)));
            }
        }
    }
}
