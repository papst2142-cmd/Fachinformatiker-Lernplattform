namespace Lernplattform.Tests;

/// <summary>
/// Weisung L-80 G6 (Laeufe 1598 macos-15 640 Byte, 1602 windows 8088 Byte in "JeBild_KeineNeuenObjekte_UndMesswerte", ohne
/// eine Zeile, die anlegt): <see cref="GC.GetAllocatedBytesForCurrentThread"/> zaehlt den noch freien Rest des
/// Anlege-Bereichs dieses Fadens (bis etwa 8 KB) als angelegt, wenn waehrend der Messung eine Speicherbereinigung eines
/// ANDEREN Fadens (parallele Tests, Hintergrund-Bereinigung) diesen Bereich abschliesst. Lokal nachgestellt: mit einem
/// Faden, der nebenher anlegt, zeigten 9 von 90 Messungen 1 120 bis 7 952 Byte, obwohl die Schleife nichts anlegt.
/// Darum vor dem Start einmal ganz bereinigen: danach hat der Faden keinen offenen Rest mehr, die Messung zaehlt nur noch,
/// was die Schleife wirklich anlegt (dieselbe Probe 90 von 90 mit 0 Byte). Grenzen der Tests bleiben unveraendert.
/// </summary>
internal static class SpeicherZaehler
{
    /// <summary>Zaehlerstand fuer den Beginn einer Messung "je Bild keine neuen Objekte" (vorher ganz bereinigt).</summary>
    public static long Start()
    {
        GC.Collect();
        return GC.GetAllocatedBytesForCurrentThread();
    }
}
