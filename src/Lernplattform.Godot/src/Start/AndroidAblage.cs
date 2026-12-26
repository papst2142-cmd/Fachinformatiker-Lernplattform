using System.Runtime.CompilerServices;
using Godot;
using Lernplattform.Core.Daten;

namespace Lernplattform.GodotSpiel.Start;

/// <summary>
/// Eine Engine U1 (Fund M2, Meldung EE-14): als eigene APK kennt .NET im Godot-Programm den App-Ordner nicht (HOME leer). Der
/// Modul-Start meldet deshalb Godots App-Ordner bei <see cref="Ablage"/> an; Godot gibt unter Android
/// <c>Context.getFilesDir()</c> zurueck (GodotIO.getDataDir), denselben Ordner, den die .NET-Android-App nutzt. Gefragt wird
/// Godot erst beim ersten <see cref="Ablage.Datenordner"/>, nie schon beim Laden. Auf anderen Systemen geschieht nichts.
/// </summary>
internal static class AndroidAblage
{
#pragma warning disable CA2255 // Modul-Start ist hier gewollt: vor jedem Zugriff auf den Datenordner
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Anmelden()
    {
        if (OperatingSystem.IsAndroid())
        {
            // nie weiterwerfen (Lehre Lauf eine_engine_u1 Nr. 3); die Quelle selbst laeuft erst spaeter
            Ablage.AppOrdnerQuelle(() => OS.GetUserDataDir());
        }
    }
}
