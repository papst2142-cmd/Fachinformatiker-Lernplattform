package com.godot.game;

import android.os.Bundle;
import android.os.Handler;
import android.os.Looper;
import android.util.Log;

import java.io.File;

/**
 * Wechselprobe (Weisung GP-03): das Spiel als eigene Activity im Prozess ":spiel" (siehe AndroidManifest.xml der
 * Probe). Verhalten wie GodotApp der Godot-Vorlage, nur eigener Name, damit das von Godot erzeugte Manifest fuer
 * GodotApp unberuehrt bleibt. Rueckweg zum Menue: das Spiel schreibt beim Beenden ende.txt; diese Activity sieht die
 * Datei, schliesst sich und beendet den Spiel-Prozess. (Lauf 5/7: Godots eigenes Beenden liess die Activity offen.)
 */
public class Spiel extends GodotApp {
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
        // altes ende.txt einer frueheren Runde nie als Ende dieser Runde lesen (das Menue loescht es auch vor dem Start)
        new File(getFilesDir(), "ende.txt").delete();
        super.onCreate(savedInstanceState);
        handler.postDelayed(pruefen, 100);
    }

    private void schliessen(String grund) {
        zu = true;
        Log.i("GPWECHSEL", "spiel_activity_ende grund=" + grund + " ms=" + System.currentTimeMillis());
        finish();
        handler.postDelayed(() -> android.os.Process.killProcess(android.os.Process.myPid()), 400);
    }

    // Lauf 16: Lebenslauf der Activity ins Protokoll (laeuft das Spiel im Vordergrund weiter?)
    @Override
    public void onResume() {
        super.onResume();
        Log.i("GPWECHSEL", "spiel_activity_resume ms=" + System.currentTimeMillis());
    }

    @Override
    public void onPause() {
        Log.i("GPWECHSEL", "spiel_activity_pause ms=" + System.currentTimeMillis());
        super.onPause();
    }

    @Override
    public void onStop() {
        Log.i("GPWECHSEL", "spiel_activity_stop ms=" + System.currentTimeMillis());
        super.onStop();
    }

    @Override
    public void onBackPressed() {
        schliessen("zurueck");
    }
}
