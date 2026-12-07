package com.godot.game;

import android.os.Bundle;
import android.os.Handler;
import android.os.Looper;
import android.os.Process;
import android.util.Log;

import org.godotengine.godot.GodotActivity;

import java.io.File;

/**
 * Huellen-Beweis (Weisung GP-04): Godot als Activity der echten Lernplattform-App, im eigenen Prozess ":spiel".
 * Wie GodotApp der Godot-Vorlage (laedt die Krypto-Bibliothek von .NET), ohne Splash. Rueckweg wie in der Wechselprobe:
 * das Spiel schreibt ende.txt, diese Activity schliesst sich und beendet den Spiel-Prozess; Zurueck-Taste ebenso.
 */
public class Spiel extends GodotActivity {
    static {
        try {
            System.loadLibrary("System.Security.Cryptography.Native.Android");
        } catch (UnsatisfiedLinkError e) {
            Log.e("GPWECHSEL", "krypto_bibliothek_fehlt " + e);
        }
    }

    private final Handler handler = new Handler(Looper.getMainLooper());
    private boolean zu;

    private final Runnable pruefen = new Runnable() {
        @Override
        public void run() {
            if (!zu && new File(getFilesDir(), "ende.txt").exists()) {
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
        Log.i("GPWECHSEL", "huelle_spiel_start pid=" + Process.myPid() + " ms=" + System.currentTimeMillis());
        super.onCreate(savedInstanceState);
        handler.postDelayed(pruefen, 100);
    }

    private void schliessen(String grund) {
        zu = true;
        Log.i("GPWECHSEL", "spiel_activity_ende grund=" + grund + " ms=" + System.currentTimeMillis());
        finish();
        handler.postDelayed(() -> Process.killProcess(Process.myPid()), 400);
    }

    @Override
    public void onBackPressed() {
        schliessen("zurueck");
    }
}
