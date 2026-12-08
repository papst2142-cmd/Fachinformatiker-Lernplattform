package io.github.papst2142cmd.lernplattform.spiel;

import android.os.Bundle;
import android.os.Handler;
import android.os.Looper;
import android.os.Process;
import android.util.Log;

import org.godotengine.godot.GodotActivity;

import java.io.File;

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
    private boolean zu;
    private File ende;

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
                    ende = new File(params[i + 1], "ende.txt");
                }
            }
        }
        Log.i(TAG, "spiel_start pid=" + Process.myPid() + " ende=" + ende);
        super.onCreate(savedInstanceState);
        handler.postDelayed(pruefen, 100);
    }

    private void schliessen(String grund) {
        zu = true;
        Log.i(TAG, "spiel_ende grund=" + grund + " ms=" + System.currentTimeMillis());
        finish();
        handler.postDelayed(() -> Process.killProcess(Process.myPid()), 400);
    }
}
