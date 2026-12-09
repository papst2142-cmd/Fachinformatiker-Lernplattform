package io.github.papst2142cmd.lernplattform.spiel;

import android.os.Bundle;
import android.os.Handler;
import android.os.Looper;
import android.os.Process;
import android.util.Log;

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
            if (!zu) {
                handler.postDelayed(this, 100);
            }
        }
    };

    @Override
    public void onCreate(Bundle savedInstanceState) {
        String[] params = getIntent() != null ? getIntent().getStringArrayExtra("command_line_params") : null;
        if (params != null) {
            for (int i = 0; i + 1 < params.length; i++) {
                if ("--austausch".equals(params[i])) {
                    ordner = new File(params[i + 1]);
                    ende = new File(ordner, "ende.txt");
                }
            }
        }
        Log.i(TAG, "spiel_start pid=" + Process.myPid() + " ende=" + ende);
        super.onCreate(savedInstanceState);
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
