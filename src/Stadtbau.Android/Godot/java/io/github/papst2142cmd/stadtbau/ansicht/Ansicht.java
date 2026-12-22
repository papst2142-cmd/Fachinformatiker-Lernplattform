package io.github.papst2142cmd.stadtbau.ansicht;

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

/**
 * S 0.84.0 (Weisung P12-1008): die 3D-Ansicht des Werkzeugs in Godot als Activity "Ansicht" der Werkzeug-APK im eigenen Prozess
 * ":ansicht" (Vorbild: Spiel.java der Lernplattform). Die App startet sie mit dem Intent-Zusatz "command_line_params" (Befehlszeile
 * des Godot-Werkzeugs wie am PC, dazu "--austausch" ordner). Rueckweg: das Godot-Werkzeug schreibt beim Beenden (Zurueck-Taste)
 * ende.txt in den Austausch-Ordner; diese Activity sieht die Datei, schliesst sich und beendet den Prozess ":ansicht".
 */
public class Ansicht extends GodotActivity {
    private static final String TAG = "STADTBAU_ANSICHT";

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
                    ende = new File(new File(params[i + 1]), "ende.txt");
                }
            }
        }
        Log.i(TAG, "ansicht_start pid=" + Process.myPid() + " ende=" + ende);
        super.onCreate(savedInstanceState);
        // erst nach super.onCreate (vorher kein DecorView, godot_spiel Lauf 48289208887)
        leistenAus();
        handler.postDelayed(pruefen, 100);
    }

    @Override
    public void onResume() {
        super.onResume();
        leistenAus();
    }

    @Override
    public void onWindowFocusChanged(boolean hasFocus) {
        super.onWindowFocusChanged(hasFocus);
        if (hasFocus) {
            leistenAus();
        }
    }

    /** Systemleisten aus wie im Werkzeug (WerkzeugVollbild) und im Godot-Spiel: nach Wischen vom Rand kurz sichtbar. */
    private void leistenAus() {
        Window w = getWindow();
        if (w == null || w.peekDecorView() == null) {
            return;
        }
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
    }

    private void schliessen(String grund) {
        if (zu) {
            return;
        }
        zu = true;
        Log.i(TAG, "ansicht_ende grund=" + grund + " ms=" + System.currentTimeMillis());
        finish();
        handler.postDelayed(() -> Process.killProcess(Process.myPid()), 400);
    }
}
