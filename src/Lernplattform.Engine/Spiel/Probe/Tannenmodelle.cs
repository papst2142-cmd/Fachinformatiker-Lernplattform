namespace Lernplattform.Core.Spiel.Probe;

/// <summary>
/// A 1.50.0 (Weisung P12-606 Punkt 4, Sollwert-Aenderung Nr. 36): die EINE Tabelle, welches Modell fuer eine Tanne gezeichnet
/// wird. Die vier Tannen des Graveyard Kit haben eine reparierte Fassung „&lt;Name&gt;-r“, hinten an modelle.bin angehaengt
/// (Erzeuger <c>wandle_modelle.py</c>, Regel <c>reparieren_tanne</c>): das doppelte Netz der Original-Datei steht nur einmal
/// darin, und die braune Unterseite jeder Nadelschicht liegt knapp unter der gruenen Oberseite statt in derselben Ebene
/// (sonst flackern beide als Gittermuster gegeneinander). Die Szene behaelt den Namen der Tanne (<c>gy-pine</c> usw.);
/// nur wer das Modell zum Zeichnen oder Zaehlen sucht, nimmt <see cref="Zeichnen"/>. Wie <see cref="Fahrzeugmodelle"/>.
/// Nur Darstellung: kein Spielstand, keine Ereignisart, Fingerabdruecke unveraendert.
/// </summary>
public static class Tannenmodelle
{
    /// <summary>Zusatz am Namen der reparierten Fassung.</summary>
    public const string Zusatz = "-r";

    /// <summary>Tannen mit reparierter Fassung (alle vier, auch die Herbst-Modelle).</summary>
    public static readonly string[] Repariert = ["gy-pine", "gy-pine-crooked", "gy-pine-fall", "gy-pine-fall-crooked"];

    private static readonly string[] RepariertGezeichnet = [.. Repariert.Select(g => g + Zusatz)];

    /// <summary>Name des Modells, das fuer eine Tanne (Name schon in der Jahreszeit, <see cref="StadtSzene.TanneIn"/>) gezeichnet wird.</summary>
    public static string Zeichnen(string modell) =>
        !Alt.Value && Array.IndexOf(Repariert, modell) is >= 0 and var i ? RepariertGezeichnet[i] : modell;

    /// <summary>Nur Gegenproben: die alten Tannen wie bis A 1.49.0 zeichnen (gilt im laufenden Ablauf, AsyncLocal).</summary>
    public static bool AltFuerTests { get => Alt.Value; set => Alt.Value = value; }

    private static readonly AsyncLocal<bool> Alt = new();
}
