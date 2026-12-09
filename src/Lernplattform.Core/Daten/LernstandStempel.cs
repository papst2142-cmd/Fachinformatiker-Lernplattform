using System.Buffers.Binary;

namespace Lernplattform.Core.Daten;

/// <summary>
/// Stempel des Lernstands (Weisung L-46 Frage 3a): sagt billig, ob sich die Datei seit dem letzten Blick
/// geaendert hat, ohne sie zu lesen. Notizblock und Fortschritt rechnen beim erneuten Zeigen nur neu,
/// wenn sich der Stempel geaendert hat.
/// <para>
/// Bestandteile: der Aenderungszaehler im Kopf der SQLite-Datei (Byte 24-27, SQLite erhoeht ihn bei jedem
/// Speichern im Journal-Betrieb des Lernstands), Laenge und Aenderungszeit der Datei und, falls vorhanden,
/// der Begleitdateien "-wal" und "-journal". Kann die Datei nicht gelesen werden, ist jeder Stempel neu
/// (<see cref="Unbekannt"/> ist nie gleich einem anderen), es wird also lieber einmal zu oft gerechnet.
/// Liest nur, schreibt nie.
/// </para>
/// </summary>
public readonly record struct LernstandStempel(long Zaehler, long Laenge, long Zeit, long WalLaenge, long WalZeit, long JournalZeit)
{
    private static long _unbekannt;

    /// <summary>Stempel, der keinem anderen gleicht (Datei fehlt oder ist nicht lesbar).</summary>
    public static LernstandStempel Unbekannt() => new(-1, -1, Interlocked.Increment(ref _unbekannt), -1, -1, -1);

    /// <summary>Stempel der Datei <paramref name="pfad"/> (lernplattform.db).</summary>
    public static LernstandStempel Lesen(string pfad)
    {
        try
        {
            var datei = new FileInfo(pfad);
            if (!datei.Exists)
            {
                return Unbekannt();
            }
            long zaehler;
            using (var strom = new FileStream(pfad, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            {
                Span<byte> kopf = stackalloc byte[28];
                if (strom.ReadAtLeast(kopf, 28, throwOnEndOfStream: false) < 28)
                {
                    return Unbekannt();
                }
                zaehler = BinaryPrimitives.ReadUInt32BigEndian(kopf[24..]);
            }
            var wal = new FileInfo(pfad + "-wal");
            var journal = new FileInfo(pfad + "-journal");
            return new LernstandStempel(zaehler, datei.Length, datei.LastWriteTimeUtc.Ticks,
                wal.Exists ? wal.Length : -1, wal.Exists ? wal.LastWriteTimeUtc.Ticks : -1,
                journal.Exists ? journal.LastWriteTimeUtc.Ticks : -1);
        }
        catch (Exception fehler) when (fehler is IOException or UnauthorizedAccessException)
        {
            return Unbekannt();
        }
    }
}
