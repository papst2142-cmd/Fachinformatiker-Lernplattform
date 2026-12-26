using System.Collections;
using System.Collections.Concurrent;
using System.Globalization;
using System.Reflection;
using System.Text;
using M = Lernplattform.GodotTeil.TafelModell;

namespace Lernplattform.GodotTeil;

/// <summary>
/// A 1.67.10 (Weisung GU-45bv Punkt 9, Lenovo-Bericht 25.12. 23:52: Bilder 110-212 ms beim Auf- und Zuklappen des Spiel-Handys):
/// "Stand" eines Teils des Handys als Text. Bis A 1.67.9 baute das Spiel das ganze Handy bei jedem Oeffnen neu (Reiter Uebersicht
/// 161 Knoten, Karte 81 Knoten mit allen Strassen als Linienzug) und loeschte es beim Schliessen wieder ganz; im Container kostete
/// das Oeffnen bis 296 ms (Uebersicht) und das Schliessen der Karte bis 35 ms mehr CPU Zeichnen. Jetzt bleibt das Handy gebaut;
/// ein Teil wird nur neu gebaut, wenn sein Stand sich geaendert hat (gleicher Stand = gleiches Bild).
/// <para>
/// Der Stand enthaelt alle sichtbaren Eigenschaften eines Bausteins (alle oeffentlichen Eigenschaften ausser Verweisen auf Kinder
/// und Aktionen) und seine Kinder in Klammern. Ein Baustein mit Zustand ausserhalb seiner Eigenschaften (etwa
/// <see cref="M.Avatar"/> mit dem Aussehen im Konstruktor) bekommt jedes Mal einen neuen, nie gleichen Stand: er wird immer neu
/// gebaut (lieber einmal zu viel bauen als ein altes Bild zeigen).
/// </para>
/// </summary>
public static class HandyStand
{
    private static long _nieGleich;

    private static long _nummer;

    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<object, object> Nummern = new();

    private static readonly ConcurrentDictionary<Type, (PropertyInfo[] Werte, bool Verborgen)> Typen = new();

    private static readonly HashSet<string> Uebersprungen = new(StringComparer.Ordinal)
    {
        nameof(M.Control.Parent), nameof(M.Control.Kinder), nameof(M.Panel.Children), nameof(M.Border.Child), nameof(M.ContentControl.Content),
        nameof(M.Karte.Aktion),
    };

    /// <summary>
    /// Deckkraft, unter der Godot ein CanvasItem samt Kindern gar nicht zeichnet (Godot 4.8 <c>RendererCanvasCull::_cull_canvas_item</c>:
    /// <c>if (modulate.a &lt; 0.007) return;</c>).
    /// </summary>
    public const float GodotZeichnetNichtUnter = 0.007f;

    /// <summary>
    /// A 1.67.10 (Fund Teil 59/60): ob der Vorbau das Spiel-Handy in seinen unsichtbaren Bildern voll deckend zeichnen darf. Nur
    /// dann zeichnet Godot es wirklich (Schriftzeichen, Kartenbild, Zeichenwege beim ersten Mal); durchsichtig (Deckkraft unter
    /// <see cref="GodotZeichnetNichtUnter"/>) legt Godot nur Seiten und Texte an. Voll deckend nur, solange eine deckende Ebene davor
    /// liegt (Startbild, schwarzes Bild des Zugwechsels), sonst saehe man das Handy kurz aufblitzen.
    /// </summary>
    public static bool VorbauDeckend(bool startbildVorn, bool zugDeckeSichtbar, bool gegenprobeDurchsichtig) =>
        !gegenprobeDurchsichtig && (startbildVorn || zugDeckeSichtbar);

    /// <summary>Stand eines Bausteins mit allen Kindern.</summary>
    public static string Von(M.Control c)
    {
        var sb = new StringBuilder(256);
        Schreiben(sb, c);
        return sb.ToString();
    }

    /// <summary>Ein Stand, der keinem anderen gleicht (Teil wird immer neu gebaut).</summary>
    public static string NieGleich() => "#neu" + Interlocked.Increment(ref _nieGleich).ToString(CultureInfo.InvariantCulture);

    /// <summary>
    /// A 1.67.10 (Weisung GU-45cb, E1): feste Nummer eines unveraenderlichen Objekts (etwa der <c>StadtSzene</c>), solange es lebt;
    /// ein anderes Objekt bekommt nie dieselbe Nummer. So vergleicht der Stand die Eingabe selbst, ohne ihren Inhalt als Text zu bauen
    /// (wie der Merker der Wege zu Fuss: neue Szene = neuer Merker).
    /// </summary>
    public static long Nummer(object o) =>
        (long)Nummern.GetValue(o, _ => Interlocked.Increment(ref _nummer));

    /// <summary>Stand der Formen einer Karte (alle Werte, Punkte auf 0,01 genau).</summary>
    public static string Von(IEnumerable<KarteModell.Form> formen)
    {
        var sb = new StringBuilder(4096);
        foreach (var f in formen)
        {
            sb.Append(f.Art).Append('|').Append(f.Fuellung).Append('|').Append(f.Rand).Append('|')
                .Append(Zahl(f.Breite)).Append('|').Append(Zahl(f.Radius)).Append('|').Append(Zahl(f.Rund)).Append('|')
                .Append(f.Text).Append('|').Append(Zahl(f.Groesse)).Append('|').Append(f.Fett).Append(':');
            foreach (var p in f.Punkte)
            {
                sb.Append(Zahl(p.X)).Append(',').Append(Zahl(p.Y)).Append(';');
            }
            sb.Append('\n');
        }
        return sb.ToString();
    }

    private static string Zahl(double d) => d.ToString("0.##", CultureInfo.InvariantCulture);

    private static void Schreiben(StringBuilder sb, M.Control c)
    {
        var typ = c.GetType();
        var (werte, verborgen) = Typen.GetOrAdd(typ, Lesen);
        if (verborgen)
        {
            sb.Append(NieGleich());
            return;
        }
        sb.Append(typ.Name).Append('{');
        foreach (var p in werte)
        {
            sb.Append(p.Name).Append('=');
            Wert(sb, p.GetValue(c));
            sb.Append(';');
        }
        // Platz im Raster (Grid.SetColumn usw.) steht nicht in Eigenschaften
        sb.Append(c.Spalte).Append(',').Append(c.Reihe).Append(',').Append(c.SpaltenSpanne).Append(',').Append(c.ReihenSpanne);
        sb.Append('(');
        foreach (var k in c.Kinder)
        {
            Schreiben(sb, k);
            sb.Append(',');
        }
        sb.Append(")}");
    }

    private static void Wert(StringBuilder sb, object? v)
    {
        switch (v)
        {
            case null:
                sb.Append('~');
                break;
            case string s:
                sb.Append('"').Append(s.Replace("\"", "\\\"", StringComparison.Ordinal)).Append('"');
                break;
            case M.Control k:
                // Baustein in einer Eigenschaft, die kein Kind ist (etwa InnerRightContent): mit Stand
                Schreiben(sb, k);
                break;
            case bool b:
                sb.Append(b ? '1' : '0');
                break;
            case IFormattable f when v.GetType().IsPrimitive || v.GetType().IsEnum || v is decimal:
                sb.Append(f.ToString(null, CultureInfo.InvariantCulture));
                break;
            case IEnumerable e:
                sb.Append('[');
                foreach (var x in e)
                {
                    Wert(sb, x);
                    sb.Append(',');
                }
                sb.Append(']');
                break;
            default:
                var typ = v.GetType();
                if (typ.IsGenericType && typ.GetGenericTypeDefinition() == typeof(KeyValuePair<,>))
                {
                    // Eintrag eines Python-Objekts (etwa das Aussehen der Figur): Schluessel und Wert
                    Wert(sb, typ.GetProperty("Key")!.GetValue(v));
                    sb.Append(':');
                    Wert(sb, typ.GetProperty("Value")!.GetValue(v));
                }
                else if (typ.Namespace == typeof(M.Control).Namespace)
                {
                    // eigener Wert-Typ der Bausteine (etwa Run, Thickness): alle oeffentlichen Eigenschaften
                    sb.Append(typ.Name).Append('{');
                    foreach (var p in typ.GetProperties(BindingFlags.Public | BindingFlags.Instance).Where(p => p.GetIndexParameters().Length == 0)
                                 .OrderBy(p => p.Name, StringComparer.Ordinal))
                    {
                        sb.Append(p.Name).Append('=');
                        Wert(sb, p.GetValue(v));
                        sb.Append(';');
                    }
                    sb.Append('}');
                }
                else
                {
                    // unbekannter Typ: sein Inhalt laesst sich nicht sicher vergleichen, also nie gleich (wird neu gebaut)
                    sb.Append(NieGleich());
                }
                break;
        }
    }

    /// <summary>
    /// Eigenschaften eines Typs; <c>Verborgen</c> = der Typ (oder eine Basis) hat Felder, die keine Eigenschaft zeigt (etwa
    /// Parameter eines Primaer-Konstruktors), dann ist der Stand nie gleich.
    /// </summary>
    private static (PropertyInfo[] Werte, bool Verborgen) Lesen(Type typ)
    {
        var werte = typ.GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => p.CanRead && p.GetIndexParameters().Length == 0 && !Uebersprungen.Contains(p.Name)
                && !typeof(Delegate).IsAssignableFrom(p.PropertyType))
            .OrderBy(p => p.Name, StringComparer.Ordinal)
            .ToArray();
        var verborgen = false;
        for (var t = typ; t is not null && t != typeof(object); t = t.BaseType)
        {
            foreach (var f in t.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
            {
                var name = f.Name;
                var eigenschaft = name.EndsWith(">k__BackingField", StringComparison.Ordinal);
                var raster = t == typeof(M.Control) && name is nameof(M.Control.Spalte) or nameof(M.Control.Reihe)
                    or nameof(M.Control.SpaltenSpanne) or nameof(M.Control.ReihenSpanne);
                if (!eigenschaft && !raster && !typeof(Delegate).IsAssignableFrom(f.FieldType))
                {
                    verborgen = true;
                }
            }
        }
        return (werte, verborgen);
    }
}
