package com.godot.game;

import android.os.Handler;
import android.os.Looper;
import android.util.Log;

import org.godotengine.godot.Godot;

/**
 * Wechselprobe (Weisung GP-03): das Spiel als eigene Activity im Prozess ":spiel" (siehe AndroidManifest.xml der
 * Probe). Verhalten wie GodotApp der Godot-Vorlage, nur eigener Name, damit das von Godot erzeugte Manifest fuer
 * GodotApp unberuehrt bleibt. Beim Beenden des Spiels (Quit) nur diese Activity schliessen und den Spiel-Prozess
 * beenden: Godots eigenes Beenden schloss im CI-Emulator (Lauf 5) die ganze Aufgabe samt Menue.
 */
public class Spiel extends GodotApp {
    @Override
    public void onGodotForceQuit(Godot instance) {
        runOnUiThread(() -> {
            Log.i("GPWECHSEL", "spiel_activity_ende");
            finish();
            new Handler(Looper.getMainLooper()).postDelayed(
                () -> android.os.Process.killProcess(android.os.Process.myPid()), 400);
        });
    }
}
