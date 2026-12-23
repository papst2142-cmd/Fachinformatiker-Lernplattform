package io.github.papst2142cmd.stadtbau.ansicht;

/**
 * S 0.84.0 (Weisung P12-1008): Application des Werkzeugs, die im Prozess ":ansicht" .NET nicht startet (dort laeuft nur Godot
 * mit seiner eigenen Laufzeit), wie SpielApp der Lernplattform. Die Java-Huelle der .NET-Klasse Stadtbau.Android.Application heisst
 * crc64bf3dfbb94ba4d85e.Application; Godot.targets prueft vor dem Java-Bau, dass es sie gibt.
 */
public class AnsichtApp extends crc64bf3dfbb94ba4d85e.Application {
    static boolean inAnsicht() {
        try (java.io.FileInputStream f = new java.io.FileInputStream("/proc/self/cmdline")) {
            byte[] b = new byte[256];
            int n = f.read(b);
            String s = n > 0 ? new String(b, 0, n) : "";
            int null0 = s.indexOf(0);
            if (null0 >= 0) s = s.substring(0, null0);
            s = s.trim();
            // ":phoenix": Godots eigener Neustart (ProcessPhoenix) laeuft in einem eigenen Prozess
            return s.endsWith(":ansicht") || s.endsWith(":phoenix");
        } catch (Exception e) {
            return false;
        }
    }

    @Override
    public void onCreate() {
        if (inAnsicht()) {
            android.util.Log.i("STADTBAU_ANSICHT", "app_im_ansichtprozess_ohne_dotnet");
            return;
        }
        super.onCreate();
    }
}
