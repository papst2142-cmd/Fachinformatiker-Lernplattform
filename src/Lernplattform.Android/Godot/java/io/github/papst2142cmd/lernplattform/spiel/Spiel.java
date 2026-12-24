package io.github.papst2142cmd.lernplattform.spiel;

import android.os.Build;
import android.os.Bundle;
import android.os.Handler;
import android.os.Looper;
import android.os.Process;
import android.util.Log;
import android.view.View;
import android.view.Window;
import android.view.WindowInsets;
import android.view.WindowInsetsController;
import android.view.WindowManager;

import org.godotengine.godot.GodotActivity;

import java.io.File;
import java.io.FileOutputStream;
import java.nio.charset.StandardCharsets;
import java.io.ByteArrayOutputStream;
import java.io.FileInputStream;
import java.util.regex.Matcher;
import java.util.regex.Pattern;

/**
 * Phase 1 (Weisung GP-31 B, Plan GP-14 Schritt 6): das Spiel in Godot als Activity "Spiel" der Lernplattform im eigenen
 * Prozess ":spiel" (erprobt als Huelle Variante A in der Godot-Probe). Die App startet sie mit dem Intent-Zusatz
 * "command_line_params" = ["--austausch", ordner]. Rueckweg: der Godot-Teil schreibt beim Beenden ende.txt in den
 * Austausch-Ordner; diese Activity sieht die Datei, schliesst sich und beendet den Spiel-Prozess. Die Zurueck-Taste geht an
 * Godot (schreibt Rueckgabe und ende.txt, dann Ende).
 */
public class Spiel extends GodotActivity {
    private static final String TAG = "LPSPIEL";

    static {
        try {
            System.loadLibrary("System.Security.Cryptography.Native.Android");
        } catch (UnsatisfiedLinkError e) {
            Log.e(TAG, "krypto_bibliothek_fehlt " + e);
        }
    }

    private final Handler handler = new Handler(Looper.getMainLooper());
    private volatile boolean zu;
    private File ende;
    private File ordner;

    /**
     * GP-56 Fund 1 (Nico S24/Lenovo 09.12.2026: untere Android-Leiste sichtbar, auch im Startbild): nur fuer die Emulator-Probe
     * ("--leisten-gegenprobe" in command_line_params) bleiben die Systemleisten an; die Probe muss diese Runde als sichtbar
     * erkennen, sonst misst sie nichts.
     */
    private boolean leistenGegenprobe;

    /**
     * A 1.67.6 (Weisung EE-W8 A3, Lern-Probe aus den Optionen; die App setzt den Schalter "--leisten-wie-app"): die Zurueck-Geste
     * muss wie in der App wirken. Bei ausgeblendeten Leisten zeigt der erste Wisch vom Rand die Leisten kurz (Android,
     * BEHAVIOR_SHOW_TRANSIENT_BARS_BY_SWIPE), erst der zweite ist "Zurueck". Die Schleife oben blendete die gezeigten Leisten nach
     * 100 ms wieder aus, also war jeder Wisch wieder der erste: die Geste kam nie an (Emulator-Probe lernprobe_emulator.sh,
     * Runde "geste_gegenprobe"). Darum blendet sie in der Lern-Probe nur noch aus, bis die Probe ihr erstes Bild gezeigt hat
     * (sie schreibt dann godot_start.log): danach zeigt nur noch der Finger die Leisten, und Android blendet sie selbst wieder aus.
     */
    private boolean leistenWieApp;
    private final long startMs = System.currentTimeMillis();
    private boolean lernProbeBereitGemeldet;

    private boolean lernProbeBereit() {
        if (!leistenWieApp || ordner == null) {
            return false;
        }
        File log = new File(ordner, "godot_start.log");
        boolean bereit = log.exists() && log.lastModified() >= startMs - 1000;
        if (bereit && !lernProbeBereitGemeldet) {
            lernProbeBereitGemeldet = true;
            Log.i(TAG, "LEISTEN wie_app=ja ab jetzt (Lern-Probe bereit) pid=" + Process.myPid());
        }
        return bereit;
    }
    private Boolean leistenVorher;

    /** GP-36 Punkt 4: so lange ohne Fortschritt waehrend einer Messung = Haenger (gleich Waechter.Grenze, nicht lockern). */
    static final long GRENZE_MS = 20_000;
    private static final Pattern MESS_BEGINN = Pattern.compile("\"mess_beginn\"\\s*:\\s*true");
    private static final Pattern LAEUFT = Pattern.compile("\"laeuft\"\\s*:\\s*\"([a-z]+)\"");

    private final Runnable pruefen = new Runnable() {
        @Override
        public void run() {
            if (!zu && ende != null && ende.exists()) {
                schliessen("ende.txt");
                return;
            }
            // GP-56 Fund 1: zeigt Android die Leisten wieder (z. B. Godot beim Aufbau seines Fensters), sofort wieder aus
            Boolean sichtbar = zu ? null : leistenSichtbar();
            if (sichtbar != null && !sichtbar.equals(leistenVorher)) {
                Log.i(TAG, "LEISTEN wechsel sichtbar=" + (sichtbar ? "ja" : "nein") + " pid=" + Process.myPid());
                leistenVorher = sichtbar;
                if (sichtbar && !leistenGegenprobe && !lernProbeBereit()) {
                    leistenAus("wieder");
                }
            }
            if (!zu) {
                handler.postDelayed(this, 100);
            }
        }
    };

    @Override
    public void onCreate(Bundle savedInstanceState) {
        String[] params = getIntent() != null ? getIntent().getStringArrayExtra("command_line_params") : null;
        if (params != null) {
            for (int i = 0; i < params.length; i++) {
                // Schalter ohne Wert: auch als letzter Eintrag (godot_spiel Lauf 48296658105: Gegenprobe nie erkannt)
                if ("--leisten-gegenprobe".equals(params[i])) {
                    leistenGegenprobe = true;
                }
                if ("--leisten-wie-app".equals(params[i])) {
                    leistenWieApp = true;
                }
                if ("--austausch".equals(params[i]) && i + 1 < params.length) {
                    ordner = new File(params[i + 1]);
                    ende = new File(ordner, "ende.txt");
                }
            }
        }
        Log.i(TAG, "spiel_start pid=" + Process.myPid() + " ende=" + ende);
        super.onCreate(savedInstanceState);
        // sobald Godot sein Fenster hat (noch in onCreate, vor dem ersten Bild des Startbilds) ausblenden. Nicht vor
        // super.onCreate: dort gibt es noch kein DecorView, getInsetsController() warf eine NullPointerException (godot_spiel
        // Lauf 48289208887, Emulator: Spiel stuerzte beim Start ab)
        leistenAus("start");
        handler.postDelayed(pruefen, 100);
        waechterStarten();
    }

    /**
     * Weisung GP-36 Punkt 4 (E2), Lauf 10 von godot_spiel: haengt Vulkan im Treiber, stehen im Spiel-Prozess alle Faeden der
     * .NET-Laufzeit (auch der Waechter im Godot-Teil), und die App selbst friert Android ein, solange das Spiel vorn ist. Darum
     * wacht dieser Java-Faden: er liest alle 250 ms grafikweg.json und lebt.txt (beide schreibt der Godot-Teil). Ist eine
     * Messung offen und aendert sich der Zaehler 20 s lang nicht, schreibt er den Grund nach waechter.txt (gleicher Text wie
     * Waechter.Grund) und beendet den Spiel-Prozess. Beim naechsten Start traegt der Godot-Teil den Weg mit diesem Grund als
     * "nicht verfuegbar" ein und spielt mit OpenGL weiter.
     */
    private void waechterStarten() {
        if (ordner == null) {
            return;
        }
        Thread t = new Thread(() -> {
            String messung = "";
            String zaehler = null;
            long seit = android.os.SystemClock.elapsedRealtime();
            long letzterBlick = seit;
            while (!zu) {
                try {
                    Thread.sleep(250);
                } catch (InterruptedException e) {
                    return;
                }
                long jetzt = android.os.SystemClock.elapsedRealtime();
                String stand = lesen(new File(ordner, "grafikweg.json"));
                String lebt = lesen(new File(ordner, "lebt.txt"));
                String weg = "";
                if (stand != null && MESS_BEGINN.matcher(stand).find()) {
                    Matcher m = LAEUFT.matcher(stand);
                    if (m.find()) {
                        weg = m.group(1);
                    }
                }
                if (jetzt - letzterBlick >= 5000) {
                    letzterBlick = jetzt;
                    Log.i(TAG, "waechter_java_blick weg=" + weg + " zaehler=" + (lebt == null ? "-" : lebt.trim()) + " still_ms=" + (jetzt - seit));
                }
                if (weg.isEmpty() || !weg.equals(messung) || !gleich(lebt, zaehler)) {
                    messung = weg;
                    zaehler = lebt;
                    seit = jetzt;
                    continue;
                }
                if (jetzt - seit < GRENZE_MS) {
                    continue;
                }
                String name = "vulkan".equals(weg) ? "Vulkan" : "OpenGL";
                String grund = "Haenger: " + name + " kam waehrend der Messung 20 s lang nicht weiter (Waechter der App)";
                schreiben(new File(ordner, "waechter.txt"), grund);
                Log.e(TAG, "waechter_java weg=" + weg + " grund=" + grund);
                // Wie das normale Ende (ende.txt): Activity schliessen, dann Prozess beenden. So kommt Android sicher zur App
                // zurueck (Lauf 11: nach blossem killProcess kam die App nicht mehr nach vorn und wurde spaeter beendet).
                // Der Haupt-Faden haengt nicht mit (Godot zeichnet in einem eigenen Faden); tut er es doch, nach 3 s hart.
                handler.post(() -> schliessen("waechter"));
                try {
                    Thread.sleep(3000);
                } catch (InterruptedException e) {
                    // weiter zum harten Ende
                }
                Log.e(TAG, "waechter_java_hart");
                Process.killProcess(Process.myPid());
                return;
            }
        }, "LP-Waechter");
        t.setDaemon(true);
        t.start();
    }

    @Override
    public void onResume() {
        super.onResume();
        leistenAus("resume");
    }

    @Override
    public void onWindowFocusChanged(boolean hasFocus) {
        super.onWindowFocusChanged(hasFocus);
        if (hasFocus) {
            // nach Benachrichtigungen, Dialogen, Rueckkehr aus dem Hintergrund oder Wischen vom Rand: wieder ausblenden
            leistenAus("fokus");
        }
    }

    /**
     * GP-56 Fund 1: Systemleisten (Status- und Navigationsleiste) aus, wie die App im Spiel (MainActivity, Vollbild.Geraet):
     * ab Android 11 ueber den WindowInsetsController mit "nach Wischen kurz zeigen", darunter mit IMMERSIVE_STICKY; bis an den
     * Rand neben der Kamera-Aussparung (ab Android 9). Das Theme "Fullscreen" allein blendet nur die Statusleiste aus.
     * Danach (500 ms) prueft eine Zeile "LEISTEN nach=<Anlass> sichtbar=ja|nein", ob Android die Navigationsleiste zeigt
     * (Emulator-Probe werkzeuge/godot/emulator.sh).
     */
    private void leistenAus(String anlass) {
        Window w = getWindow();
        if (w == null || w.peekDecorView() == null) {
            return;
        }
        if (!leistenGegenprobe) {
            if (Build.VERSION.SDK_INT >= 28) {
                WindowManager.LayoutParams lage = w.getAttributes();
                lage.layoutInDisplayCutoutMode = WindowManager.LayoutParams.LAYOUT_IN_DISPLAY_CUTOUT_MODE_SHORT_EDGES;
                w.setAttributes(lage);
            }
            if (Build.VERSION.SDK_INT >= 30) {
                WindowInsetsController steuerung = w.getInsetsController();
                if (steuerung != null) {
                    steuerung.setSystemBarsBehavior(WindowInsetsController.BEHAVIOR_SHOW_TRANSIENT_BARS_BY_SWIPE);
                    steuerung.hide(WindowInsets.Type.systemBars());
                }
            } else {
                w.getDecorView().setSystemUiVisibility(View.SYSTEM_UI_FLAG_IMMERSIVE_STICKY | View.SYSTEM_UI_FLAG_HIDE_NAVIGATION
                        | View.SYSTEM_UI_FLAG_FULLSCREEN | View.SYSTEM_UI_FLAG_LAYOUT_STABLE
                        | View.SYSTEM_UI_FLAG_LAYOUT_HIDE_NAVIGATION | View.SYSTEM_UI_FLAG_LAYOUT_FULLSCREEN);
            }
        } else {
            // Gegenprobe: Leisten ausdruecklich zeigen (Godot blendet sie im Vollbild-Fenstermodus sonst selbst aus,
            // godot_spiel Lauf 48300892676: Gegenprobe zeigte "nein"); die Probe muss sie als sichtbar erkennen
            if (Build.VERSION.SDK_INT >= 30) {
                WindowInsetsController steuerung = w.getInsetsController();
                if (steuerung != null) {
                    steuerung.setSystemBarsBehavior(WindowInsetsController.BEHAVIOR_DEFAULT);
                    steuerung.show(WindowInsets.Type.systemBars());
                }
            } else {
                w.getDecorView().setSystemUiVisibility(View.SYSTEM_UI_FLAG_VISIBLE);
            }
        }
        handler.postDelayed(() -> leistenPruefen(anlass), 500);
    }

    /** true, wenn Android die Navigationsleiste gerade zeigt (null: noch kein Fenster). */
    private Boolean leistenSichtbar() {
        Window w = getWindow();
        View v = w != null ? w.peekDecorView() : null;
        if (v == null) {
            return null;
        }
        if (Build.VERSION.SDK_INT >= 30) {
            WindowInsets e = v.getRootWindowInsets();
            return e == null ? null : e.isVisible(WindowInsets.Type.navigationBars());
        }
        return (v.getSystemUiVisibility() & View.SYSTEM_UI_FLAG_HIDE_NAVIGATION) == 0;
    }

    private void leistenPruefen(String anlass) {
        if (zu) {
            return;
        }
        Boolean sichtbar = leistenSichtbar();
        if (sichtbar == null) {
            return;
        }
        Log.i(TAG, "LEISTEN nach=" + anlass + " sichtbar=" + (sichtbar ? "ja" : "nein")
                + (leistenGegenprobe ? " gegenprobe=ja" : "") + " pid=" + Process.myPid());
    }

    private static boolean gleich(String a, String b) {
        return a == null ? b == null : a.equals(b);
    }

    private static String lesen(File f) {
        // Ohne java.nio.file (erst ab Android 8; die App laeuft ab Android 7).
        if (!f.exists()) {
            return null;
        }
        try (FileInputStream i = new FileInputStream(f)) {
            ByteArrayOutputStream b = new ByteArrayOutputStream();
            byte[] puffer = new byte[4096];
            int n;
            while ((n = i.read(puffer)) > 0) {
                b.write(puffer, 0, n);
            }
            return new String(b.toByteArray(), StandardCharsets.UTF_8);
        } catch (Exception e) {
            return null;
        }
    }

    private static void schreiben(File f, String inhalt) {
        File neu = new File(f.getPath() + ".neu");
        try (FileOutputStream o = new FileOutputStream(neu)) {
            o.write(inhalt.getBytes(StandardCharsets.UTF_8));
            o.getFD().sync();
        } catch (Exception e) {
            Log.e(TAG, "waechter_schreiben " + e);
            return;
        }
        if (!neu.renameTo(f)) {
            Log.e(TAG, "waechter_umbenennen_fehlgeschlagen");
        }
    }

    private void schliessen(String grund) {
        if (zu) {
            return;
        }
        zu = true;
        Log.i(TAG, "spiel_ende grund=" + grund + " ms=" + System.currentTimeMillis());
        finish();
        handler.postDelayed(() -> Process.killProcess(Process.myPid()), 400);
    }
}
