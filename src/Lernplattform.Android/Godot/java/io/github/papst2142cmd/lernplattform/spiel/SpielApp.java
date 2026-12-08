package io.github.papst2142cmd.lernplattform.spiel;

/**
 * Phase 1 (Huelle Variante A der Godot-Probe, Lauf 18/19): Application der Lernplattform, die im Prozess ":spiel" .NET
 * nicht startet (dort laeuft nur Godot mit seiner eigenen Laufzeit). Die Java-Huelle der .NET-Klasse
 * Lernplattform.Android.Application heisst crc64272efab7de660d22.Application; Godot.targets prueft vor dem Java-Bau, dass es
 * sie gibt (sonst klarer Baufehler statt Absturz).
 */
public class SpielApp extends crc64272efab7de660d22.Application {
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
            android.util.Log.i("LPSPIEL", "app_im_spielprozess_ohne_dotnet");
            return;
        }
        super.onCreate();
    }
}
