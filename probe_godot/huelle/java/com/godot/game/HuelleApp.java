package com.godot.game;

/**
 * Huelle Variante A (Lauf 18/19): Application der Lernplattform, die im Prozess ":spiel" .NET nicht startet.
 * Die Java-Huelle der .NET-Klasse Lernplattform.Android.Application heisst crc64272efab7de660d22.Application
 * (gleicher Namensraum und gleiche Baugruppe wie MainActivity, siehe Startzeile im Emulator-Protokoll).
 * Lauf 19: die zur Bauzeit erzeugte Fassung kam nicht in die APK (ClassNotFoundException), daher fest.
 */
public class HuelleApp extends crc64272efab7de660d22.Application {
    static boolean imSpiel() {
        try (java.io.FileInputStream f = new java.io.FileInputStream("/proc/self/cmdline")) {
            byte[] b = new byte[256];
            int n = f.read(b);
            String s = n > 0 ? new String(b, 0, n) : "";
            int null0 = s.indexOf(0);
            if (null0 >= 0) s = s.substring(0, null0);
            return s.trim().endsWith(":spiel");
        } catch (Exception e) {
            return false;
        }
    }

    @Override
    public void onCreate() {
        if (imSpiel()) {
            android.util.Log.i("GPWECHSEL", "huelle_app_spiel_ohne_dotnet");
            return;
        }
        super.onCreate();
    }
}
